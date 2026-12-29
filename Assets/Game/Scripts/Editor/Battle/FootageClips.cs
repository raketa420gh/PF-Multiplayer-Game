using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Dungeon;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// The game's swings of a weapon captured whole-body from the footage (wiki pipelines/weapon-animations, "Внедрение в игру").
    /// A folder Docs/Tasks/WeaponAnimations/<weapon> whose weapon.json names the weapon's prefix in "game" gives it: mocap.json
    /// (the captured skeleton), motions.json (motions a1..aN and rip, their frames and the footage's hitbox frames), fp_cam.json
    /// or handoff.json (where each attack of the series sets off in the previous one). Nothing of a pose is authored here.
    /// The upper body plays the capture over a pelvis that faces ahead (the legs layer turns it, FighterAnimComponent.HoldChest
    /// takes the turn back up the spine), the legs layer plays the capture's feet and pelvis turn from the game's own stance:
    /// the hips stay where the combat model has them, so the traces, the eye and the hits are the upper body's alone.
    internal static partial class FootageMocap
    {
        [Serializable]
        private sealed class WeaponFile
        {
            /// The prefix of the weapon in the game (WeaponDefinition.Prefix); empty while the capture is not in the game.
            public string game;
            /// Footage frames after the hit of each attack at which the game lets the next one take over (DungeonWeaponLibrary.Chain
            /// at the footage's pace): the next clip sets off from there. None: from the end of the hit.
            public float[] handover;
            /// How much faster than in the footage the weapon arm goes through the peak (0.7 = 1.7 times), and the footage frames either
            /// side of it over which that is made up for: it hangs back behind the chest before the blow and runs on past it. 0 = as captured.
            public float whip;
            public float whipSpan;
        }

        [Serializable]
        private sealed class MotionList
        {
            public MotionEntry[] items;
        }

        [Serializable]
        private sealed class MotionEntry
        {
            public string id;
            public int frames;
            /// The footage frames the hitbox is on: the first and the one after the last.
            public int[] hit;
        }

        /// A motion of the capture as the game plays it.
        private sealed class Take
        {
            public string Id;
            public int Frames;
            public int HitFrom;
            public int HitTo;
            /// The attack this one is chained to, and how many footage frames of it after its hit the clip plays first: the
            /// footage sets off into the next blow that late, so the series keeps its pace (the card's "Combo") and its poses.
            public Take Previous;
            public float Lead;
            /// Footage frames after the hit of the attack before at which this clip begins (weapon.json "handover").
            public float Cut;
            public float Whip;
            public float WhipSpan;
            /// With a whip: the frame of the capture the weapon hand is at on each frame (WhipClock).
            public float[] Clock;
            public bool IsRiposte;
            public MocapMotion Motion;
            public float[][] Upper;
            public Vector3[] SocketPositions;
            public Quaternion[] SocketRotations;
            public float[][] Legs;
            public Vector3[] Roots;
            public Quaternion[] RootRotations;
            /// The clip frame (60 Hz) of the peak: inside the hit window, where the blade comes closest to the crosshair ray.
            public int Peak;
            /// How far the blade passes the crosshair ray at the peak without the aim trim and with it, metres.
            public float MissBefore;
            public float MissAfter;
            /// The trim the miss asked for, degrees (pitch, yaw), before it is capped at MaxAim.
            public Vector2 Wanted;

            public int Last => Frames - 1;
            public float HitStart => (Lead + HitFrom) * DungeonWeaponLibrary.FootagePace;
            public float HitEnd => (Lead + HitTo) * DungeonWeaponLibrary.FootagePace;
        }

        [Serializable]
        private sealed class PeakList
        {
            public PeakEntry[] items;
        }

        /// What the bake found of a motion's aim (peaks.json in the capture folder, which Apply reads).
        [Serializable]
        private sealed class PeakEntry
        {
            public string id;
            /// The clip frame (60 Hz) of the peak.
            public int frame;
            public float missBefore;
            public float missAfter;
            public float pitch;
            public float yaw;
            public float wanted;
        }

        /// One frame of a clip: every muscle of the upper clip, the weapon in the fist, the legs and where the body is.
        private struct Sample
        {
            public float[] Upper;
            public Vector3 Socket;
            public Quaternion Grip;
            public float[] Legs;
            public Vector3 Root;
            public Quaternion RootRotation;
        }

        public const string CaptureRoot = "Docs/Tasks/WeaponAnimations";
        private const float FrameRate = 60f;
        /// Footage frames over which a swing that starts from the rest or the guard leaves the game's own pose for the capture,
        /// at most, and the share of its recovery over which it goes back into the rest.
        private const float BlendIn = 15f;
        private const float BlendInShare = 0.4f;
        private const float BlendOutShare = 0.6f;
        /// Footage frames on either side of the cut between two attacks of a series over which one take fades into the other.
        private const float Join = 5f;
        /// Footage frames past the lead over which a clip with a handover leaves the way back of the attack before.
        private const float HandoverBlend = 12f;
        /// How much of the whip the shoulder and the upper arm have; the forearm and the hand have all of it.
        private const float WhipShoulder = 0.7f;
        /// Footage frames the speed of a whipped weapon is smoothed over, each pass.
        private const float EvenBell = 1.8f;
        private const int EvenPasses = 3;
        private const float WhipBell = 1f;
        private const int WhipPasses = 3;
        /// The aim trim: at most this many degrees of the upper body (weapon.json "maxAim" gives a weapon its own), and no trim at all for a blade that passes this close.
        /// What the player aims at is what the swing hits (BattleContentBuilder.CheckPeak allows 1 cm).
        private const float MaxAim = 6f;
        /// A thrust meets the crosshair with what is past this part of the blade.
        private const float ThrustPart = 0.8f;
        /// How far short of its full stretch, metres, a thrust may be at its peak.
        private const float ThrustSlack = 0.2f;
        private const float AimMiss = 0.003f;
        /// Seconds a swing bounced off a wall goes back for, before it settles into the rest.
        private const float BounceBack = 0.12f;
        private const string PeaksFile = "peaks.json";
        /// A muscle step between two frames past which a run of up to MaxSpike frames counts as lost by the solve (Despike).
        private const float SpikeStep = 0.6f;
        private const int MaxSpike = 3;

        /// The weapon arm from the shoulder to the elbow, from the elbow to the hand.
        private static readonly int[][] s_whipMuscles =
        {
            Muscles("Right Shoulder Down-Up", "Right Shoulder Front-Back", "Right Arm Down-Up", "Right Arm Front-Back", "Right Arm Twist In-Out"),
            Muscles("Right Forearm Stretch", "Right Forearm Twist In-Out", "Right Hand Down-Up", "Right Hand In-Out")
        };
        private static readonly string[] s_rootCurves = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
        private static readonly string[] s_socketCurves = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };

        /// The capture folder of the weapon with this prefix, null when it has none in the game.
        public static string Folder(string prefix)
        {
            if (!Directory.Exists(CaptureRoot))
                return null;

            foreach (string folder in Directory.GetDirectories(CaptureRoot))
            {
                string weapon = System.IO.Path.Combine(folder, "weapon.json");

                if (File.Exists(weapon) && File.Exists(System.IO.Path.Combine(folder, "mocap.json")) && JsonUtility.FromJson<WeaponFile>(File.ReadAllText(weapon)).game == prefix)
                    return folder.Replace('\\', '/');
            }

            return null;
        }

        /// Gives the weapon its attacks and riposte from the capture: the footage's timings at the game's pace
        /// (DungeonWeaponLibrary.FootagePace), the hit windows where the footage has the hitbox on, rough poses for what the
        /// generator still makes of them (the timeline marks, the clips this bake writes over). Damage by attack, the riposte's.
        public static void Apply(WeaponDefinition weapon, int[] damage, int riposteDamage, float move)
        {
            string folder = Folder(weapon.Prefix) ?? throw new ArgumentException($"No capture with \"game\": \"{weapon.Prefix}\" in {CaptureRoot}");
            MocapFile file = Load($"{folder}/mocap.json");
            float pace = DungeonWeaponLibrary.FootagePace / FrameRate;
            List<AttackDefinition> attacks = new();
            AttackDefinition riposte = null;
            string peaks = $"{folder}/{PeaksFile}";
            PeakEntry[] found = File.Exists(peaks) ? JsonUtility.FromJson<PeakList>(File.ReadAllText(peaks)).items : Array.Empty<PeakEntry>();

            foreach (Take take in Takes(folder, file))
            {
                BodyPose Rough(int frame) => RoughPose(file, take.Motion, frame, weapon.Idle);
                PeakEntry peak = Array.Find(found, entry => entry.id == take.Id);

                AttackDefinition attack = new AttackDefinition
                {
                    Windup = (take.Lead + take.HitFrom) * pace, Active = (take.HitTo - take.HitFrom) * pace, Recovery = (take.Last - take.HitTo) * pace,
                    Damage = take.IsRiposte ? riposteDamage : damage[Mathf.Min(attacks.Count, damage.Length - 1)], MoveMultiplier = move, Launch = 1f,
                    WindupPose = Rough(take.HitFrom), MidPose = Rough((take.HitFrom + take.HitTo) / 2), EndPose = Rough(take.HitTo),
                    After = take.Previous != null ? attacks[^1] : null, PeakAt = peak != null ? peak.frame / FrameRate : 0f,
                    IsBack = take.Motion.IsBack
                };
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;

                if (take.IsRiposte)
                    riposte = attack;
                else
                    attacks.Add(attack);
            }

            weapon.Attacks = attacks.ToArray();
            weapon.Riposte = riposte;
            weapon.DeflectPose = attacks[0].WindupPose;
        }

        /// Bakes every captured weapon that is in the game (see Bake).
        public static string BakeAll(WeaponDefinition[] weapons)
        {
            StringBuilder report = new StringBuilder();

            foreach (WeaponDefinition weapon in weapons)
            {
                if (Folder(weapon.Prefix) is string folder)
                    report.Append(Bake(folder, weapons));
            }

            if (report.Length > 0)
                Debug.Log($"[{nameof(FootageMocap)}] {report}");

            return report.ToString();
        }

        /// Writes the weapon's swings (<Prefix>_Attack0..N, _AttackRiposte), their footwork (_AttackLegs0..N, _AttackLegsRiposte)
        /// and the bounce off a wall (_Deflect) from the capture into the clips the build made, and the same for each of its
        /// shield pairs, whose shield arm stays as the build made it. Returns the numbers: how far each clip starts and ends off
        /// the pose it is played from and into, and its largest muscle step from frame to frame.
        public static string Bake(string folder, WeaponDefinition[] weapons)
        {
            MocapFile file = Load($"{folder}/mocap.json");
            string prefix = JsonUtility.FromJson<WeaponFile>(File.ReadAllText($"{folder}/weapon.json")).game;
            WeaponDefinition weapon = Array.Find(weapons, definition => definition.Prefix == prefix) ?? throw new ArgumentException($"No weapon '{prefix}'");
            string[] pairs = Array.Find(DungeonWeaponLibrary.ShieldPairs, pair => pair.weapon == prefix).withShield ?? Array.Empty<string>();
            List<Take> takes = Takes(folder, file);
            PathFile rail = Rail(folder);
            StringBuilder report = new StringBuilder($"{prefix} ({folder}):\n");

            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            model.hideFlags = HideFlags.HideAndDontSave;
            Animator animator = model.GetComponent<Animator>();
            Transform[] sockets = BattlePoseRig.CreateSockets(animator);
            string[] socketPaths = Array.ConvertAll(sockets, socket => AnimationUtility.CalculateTransformPath(socket, animator.transform));
            Transform shoulder = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            HashSet<string> shieldPaths = new(sockets.Where(socket => socket.IsChildOf(shoulder)).Select(socket => AnimationUtility.CalculateTransformPath(socket, animator.transform)));
            Object.DestroyImmediate(model);
            using TraceProbe trace = new TraceProbe();

            try
            {
                AnimationClip legsIdle = Clip("Idle");
                // The traces are sampled with the upper clip over the legs layer, which places the body.
                Sample pelvis = trace.Hips(prefix + FighterAnimComponent.IdleSuffix);

                if (file.Wrap > 0f)
                    WrapClips(prefix, file.Wrap, file.Fist is { Length: 2 }, socketPaths[(int)WeaponSocket.RightHand], pelvis);

                Solve(file, takes, legsIdle, weapon, pelvis, rail);
                WritePeaks(folder, takes, weapons, pairs.Prepend(prefix), report);

                foreach (string name in pairs.Prepend(prefix))
                {
                    WeaponDefinition definition = Array.Find(weapons, item => item.Prefix == name);
                    AnimationClip idle = Clip(name + FighterAnimComponent.IdleSuffix);
                    AnimationClip block = Clip(name + FighterAnimComponent.BlockSuffix);
                    // The legs of the rest and the guard are the stance's: the legs layer plays the idle under both.
                    Sample stance = Read(legsIdle, 0f, socketPaths[(int)WeaponSocket.RightHand]);
                    Sample rest = Legs(Read(idle, 0f, socketPaths[(int)WeaponSocket.RightHand]), stance);
                    Sample guard = block != null ? Legs(Read(block, block.length, socketPaths[(int)WeaponSocket.RightHand]), stance) : rest;
                    bool isPair = name != prefix;
                    int attack = 0;
                    Dictionary<Take, Sample[]> tracks = new();
                    Dictionary<Take, Haft[]> ways = new();

                    foreach (Take take in takes)
                    {
                        string upper = name + (take.IsRiposte ? FighterAnimComponent.RiposteSuffix : FighterAnimComponent.AttackSuffix + attack);
                        string legs = name + (take.IsRiposte ? FighterAnimComponent.RiposteLegsSuffix : FighterAnimComponent.AttackLegsSuffix + attack);
                        attack += take.IsRiposte ? 0 : 1;
                        Sample start = take.IsRiposte ? guard : rest;
                        float duration = (take.Lead + take.Last) * DungeonWeaponLibrary.FootagePace / FrameRate;
                        // Without a way of its own a clip that takes over in the middle of the way back goes on from the one before.
                        Sample[] before = rail == null && take.Previous != null && take.Cut > 0f ? tracks[take.Previous] : null;
                        Sample[] track = Track(take, duration, start, rest, stance, before);

                        if (rail != null)
                        {
                            PathClip path = Array.Find(rail.clips, clip => clip.id == take.Id);
                            Sample[] raw = track.Select((_, i) => At(take, path.clock != null && i < path.clock.Length ? path.clock[i] : Mathf.Min(i / FrameRate, duration) * FrameRate / DungeonWeaponLibrary.FootagePace)).ToArray();
                            (float[] into, float[] outOf) = Blends(take, track.Length, duration, file.Wrap > 0f);
                            ways[take] = Hafts(path);
                            track = OnRail(file, ways[take], track, raw, take.Previous != null ? tracks[take.Previous][CutFrame(take)] : start, rest, into, outOf, pelvis, path.still, path.still || take.Previous != null && Array.Find(rail.clips, clip => clip.id == take.Previous.Id).still,
                                (file.IsEdged || file.Faces > 1) && !take.Motion.IsThrust ? (Mathf.CeilToInt(take.HitStart), Mathf.FloorToInt(take.HitEnd)) : null, path.peak, out string laid, path.given);
                            report.AppendLine($"  {upper} {laid}");
                        }

                        tracks[take] = track;

                        // A chained attack takes over at the previous one's end of the hit (CombatComponent): that frame of its clip.
                        Sample from = take.Previous != null ? tracks[take.Previous][CutFrame(take)] : start;
                        WriteUpper(upper, track, duration, idle, socketPaths, isPair ? shieldPaths : null);
                        WriteLegs(legs, track, duration);
                        report.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0}: {1:F2} s, from {2} {3:F2}, into the rest {4:F2}, {5}, trace miss at the peak {6:F1} cm",
                            upper, duration, take.Previous != null ? take.Previous.Id + "@" + (take.Previous.HitTo + take.Cut + take.Lead).ToString("F1", CultureInfo.InvariantCulture) : take.IsRiposte ? "guard" : "rest",
                            Mathf.Max(Gap(track[0].Upper, from.Upper), Gap(track[0].Legs, from.Legs)), Mathf.Max(Gap(track[^1].Upper, rest.Upper), Gap(track[^1].Legs, rest.Legs)), Steps(track), trace.Miss(upper, duration, take.Peak, definition, take.Motion.IsBack) * 100f));
                    }

                    Take first = takes.First(take => !take.IsRiposte);
                    float deflect = definition.DeflectDuration;
                    Sample[] bounce = rail != null
                        ? BounceOnRail(file, deflect, first, tracks[first], ways[first], rest, pelvis, Array.Find(rail.clips, clip => clip.id == first.Id).still, out _)
                        : Bounce(deflect, At(first, first.Lead + first.HitFrom + 2f), At(first, first.Lead + Mathf.Max(first.HitFrom - 12f, 0f)), rest);
                    WriteUpper(name + FighterAnimComponent.DeflectSuffix, bounce, deflect, idle, socketPaths, isPair ? shieldPaths : null);
                }
            }
            finally
            {
                file.Pelvis = null;
            }

            AssetDatabase.SaveAssets();

            return report.ToString();
        }

        /// The motions in the order the game has them: a1, a2... (each chained to the one before where the footage says so),
        /// then rip.
        private static List<Take> Takes(string folder, MocapFile file)
        {
            MotionEntry[] entries = JsonUtility.FromJson<MotionList>("{\"items\":" + File.ReadAllText($"{folder}/motions.json") + "}").items;
            WeaponFile settings = JsonUtility.FromJson<WeaponFile>(File.ReadAllText($"{folder}/weapon.json"));
            float[] handover = settings.handover;
            List<Take> takes = new();
            Take previous = null;

            foreach (MotionEntry entry in entries.Where(item => Regex.IsMatch(item.id, @"^a\d+$")).OrderBy(item => int.Parse(item.id.Substring(1))).Concat(entries.Where(item => item.id == "rip")))
            {
                bool isRiposte = entry.id == "rip";
                Take take = new Take
                {
                    Id = entry.id, Frames = entry.frames, HitFrom = entry.hit[0], HitTo = entry.hit[1], IsRiposte = isRiposte, Whip = settings.whip, WhipSpan = settings.whipSpan,
                    Motion = Array.Find(file.motions, motion => motion.id == entry.id) ?? throw new ArgumentException($"{folder}/mocap.json has no motion '{entry.id}'")
                };
                float chain = isRiposte || previous == null ? float.NaN : Chain(folder, file, previous, take);

                if (!float.IsNaN(chain))
                {
                    take.Previous = previous;
                    take.Cut = handover != null && takes.Count <= handover.Length ? handover[takes.Count - 1] : 0f;
                    take.Lead = Mathf.Max(chain - previous.HitTo - take.Cut, 0f);
                }

                takes.Add(take);
                previous = isRiposte ? previous : take;
            }

            return takes;
        }

        /// The frame of the previous attack at which the next one sets off: handoff.json "chain": {"a2": 60, ...} if it says
        /// (negative = not chained, the attack starts from the rest), else the frame after the previous hit whose skeleton is
        /// nearest the next motion's first: the footage cuts the series there.
        private static float Chain(string folder, MocapFile file, Take previous, Take next)
        {
            string handoff = $"{folder}/handoff.json";
            Match match = File.Exists(handoff) ? Regex.Match(File.ReadAllText(handoff), $"\"chain\"\\s*:\\s*\\{{[^}}]*\"{next.Id}\"\\s*:\\s*(-?[0-9.]+)") : Match.Empty;

            if (match.Success)
            {
                float chain = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);

                return chain < 0f ? float.NaN : chain;
            }

            float Distance(int frame) => file.joints.Sum(joint => (Point(file, previous.Motion, frame, joint) - Point(file, next.Motion, 0, joint)).sqrMagnitude);

            return Enumerable.Range(previous.HitTo, previous.Frames - previous.HitTo).OrderBy(Distance).First();
        }

        /// The frame of the clip before at which this chained one takes over.
        private static int CutFrame(Take take) => Mathf.RoundToInt(take.Previous.HitEnd + take.Cut * DungeonWeaponLibrary.FootagePace);

        /// Every frame of every motion on the model as the game's two layers take it, each motion's upper body trimmed to put
        /// the weapon on the crosshair at its peak (Aim).
        private static void Solve(MocapFile file, List<Take> takes, AnimationClip legsIdle, WeaponDefinition weapon, Sample body, PathFile rail)
        {
            using BattlePoseRig rig = new BattlePoseRig();
            using BattlePoseRig probe = new BattlePoseRig();
            Bind bind = Read(rig.Animator);
            BodyPose stance = rig.SampleLegs(legsIdle, 0f);
            // The pelvis of the game's stance (square, at the stance's height), which the upper clip is laid over.
            file.Pelvis = Quaternion.Euler(stance.HipsEuler);
            file.HipsOffset = stance.Hips;

            foreach (Take take in takes)
            {
                take.Motion.Aim = Vector2.zero;
                Plan plan = PlanHand(file, take.Motion);
                take.Upper = new float[take.Frames][];
                take.SocketPositions = new Vector3[take.Frames];
                take.SocketRotations = new Quaternion[take.Frames];
                take.Legs = new float[take.Frames][];
                take.Roots = new Vector3[take.Frames];
                take.RootRotations = new Quaternion[take.Frames];

                for (int frame = 0; frame < take.Frames; frame++)
                {
                    SolveUpper(rig, bind, file, take, frame, plan);
                    rig.Apply(Legs(bind, file, take.Motion, frame, stance, file.Pelvis.Value));
                    HumanPose legs = rig.Capture();
                    Game.Scripts.Battle.JointLimits.ClampBody(legs.muscles, BattleAnimationBuilder.BodyMuscleCount);
                    take.Legs[frame] = legs.muscles.Take(BattleAnimationBuilder.BodyMuscleCount).ToArray();
                    take.Roots[frame] = legs.bodyPosition;
                    take.RootRotations[frame] = frame > 0 && Quaternion.Dot(take.RootRotations[frame - 1], legs.bodyRotation) < 0f
                        ? new Quaternion(-legs.bodyRotation.x, -legs.bodyRotation.y, -legs.bodyRotation.z, -legs.bodyRotation.w) : legs.bodyRotation;
                }

                // A weapon on a way of its own meets the crosshair by it.
                if (rail != null)
                    take.Peak = Array.Find(rail.clips, clip => clip.id == take.Id).peak;
                else
                    Aim(rig, probe, bind, file, take, plan, weapon, body);

                Despike(take);

                if (take.Whip > 0f)
                    WhipClock(probe, take, weapon, body);
            }
        }

        /// Frames the arm solve lost: a run of up to MaxSpike frames that steps away from both its neighbours by more than
        /// SpikeStep and back (an upper arm's twist past its range's end wraps round, the clamp snaps the elbow over) while the
        /// neighbours themselves agree. They are put back between the neighbours.
        private static void Despike(Take take)
        {
            for (int span = 1; span <= MaxSpike; span++)
            {
                for (int first = 1; first + span < take.Frames; first++)
                {
                    int before = first - 1, after = first + span;
                    float bridge = Gap(take.Upper[before], take.Upper[after]);

                    if (Gap(take.Upper[before], take.Upper[first]) < SpikeStep || Gap(take.Upper[after - 1], take.Upper[after]) < SpikeStep || bridge > SpikeStep * (span + 1) * 0.5f)
                        continue;

                    for (int frame = first; frame < after; frame++)
                    {
                        float t = (frame - before) / (float)(span + 1);
                        take.Upper[frame] = Lerp(take.Upper[before], take.Upper[after], t);
                        take.SocketPositions[frame] = Vector3.Lerp(take.SocketPositions[before], take.SocketPositions[after], t);
                        take.SocketRotations[frame] = Quaternion.Slerp(take.SocketRotations[before], take.SocketRotations[after], t);
                    }
                }
            }
        }

        /// The upper body of a frame of the take with the motion's aim trim, into the take's tracks.
        private static void SolveUpper(BattlePoseRig rig, Bind bind, MocapFile file, Take take, int frame, Plan plan)
        {
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
            HumanPose upper = Pose(rig, bind, file, take.Motion, frame, plan, out _);
            take.Upper[frame] = (float[])upper.muscles.Clone();
            take.SocketPositions[frame] = socket.localPosition;
            take.SocketRotations[frame] = frame > 0 && Quaternion.Dot(take.SocketRotations[frame - 1], socket.localRotation) < 0f
                ? new Quaternion(-socket.localRotation.x, -socket.localRotation.y, -socket.localRotation.z, -socket.localRotation.w) : socket.localRotation;
        }

        /// The peak of the take and its aim trim. The peak is the clip frame inside the hit window where the blade comes
        /// closest to the crosshair ray, as BattleContentBuilder.CheckPeak measures it; what miss is left there is taken out
        /// by turning the whole captured upper body about the pelvis by a small constant pitch and yaw (the path keeps its
        /// shape; the clip's own blends ease it in from the rest and out into it), at most MaxAim degrees.
        private static void Aim(BattlePoseRig rig, BattlePoseRig probe, Bind bind, MocapFile file, Take take, Plan plan, WeaponDefinition weapon, Sample body)
        {
            int[] window = Enumerable.Range(Mathf.CeilToInt(take.HitStart - 1e-3f), Mathf.Max(1, Mathf.FloorToInt(take.HitEnd - 1e-3f) - Mathf.CeilToInt(take.HitStart - 1e-3f) + 1)).ToArray();
            float Footage(int clipFrame) => clipFrame / DungeonWeaponLibrary.FootagePace - take.Lead;
            Vector2 Off(int clipFrame) => Miss(probe, Own(take, Footage(clipFrame)), weapon, body, take.Motion.IsThrust, take.Motion.IsBack, out _);

            // A thrust peaks at full stretch: the frames where the point is still on its way do not count.
            if (take.Motion.IsThrust)
            {
                float Reach(int clipFrame)
                {
                    Miss(probe, Own(take, Footage(clipFrame)), weapon, body, true, take.Motion.IsBack, out float reach);

                    return reach;
                }

                float furthest = window.Max(Reach);
                window = window.Where(frame => Reach(frame) > furthest - ThrustSlack).ToArray();
            }

            int Closest() => window.OrderBy(frame => Off(frame).magnitude).First();

            take.Peak = Closest();
            take.MissBefore = take.MissAfter = Off(take.Peak).magnitude;
            take.Wanted = Vector2.zero;

            if (take.MissBefore <= AimMiss)
                return;

            Plan straight = plan;
            float best = float.MaxValue;
            Vector2 aim = Vector2.zero;
            float[][] upper = (float[][])take.Upper.Clone();
            Vector3[] positions = (Vector3[])take.SocketPositions.Clone();
            Quaternion[] rotations = (Quaternion[])take.SocketRotations.Clone();

            // The trim each frame of the window asks for: the smallest one is taken.
            foreach (int frame in window.Where(frame => Off(frame).magnitude < take.MissBefore + 0.15f).ToArray())
            {
                float own = Mathf.Clamp(Footage(frame), 0f, take.Last);
                int from = Mathf.Min((int)own, take.Last), to = Mathf.Min(from + 1, take.Last);

                Vector2 Trial(Vector2 angles)
                {
                    take.Motion.Aim = angles;
                    Plan turned = Turned(straight, angles);
                    SolveUpper(rig, bind, file, take, from, turned);
                    SolveUpper(rig, bind, file, take, to, turned);

                    return Off(frame);
                }

                Vector2 angles = Vector2.zero;

                // Gauss-Newton on the miss, damped: along the blade the miss does not change, the smallest turn is kept.
                for (int pass = 0; pass < 6; pass++)
                {
                    Vector2 miss = Trial(angles);

                    if (miss.magnitude < 0.001f)
                        break;

                    const float step = 0.5f;
                    Vector2 pitch = (Trial(angles + new Vector2(step, 0f)) - miss) / step, yaw = (Trial(angles + new Vector2(0f, step)) - miss) / step;
                    float a = Vector2.Dot(pitch, pitch), b = Vector2.Dot(pitch, yaw), c = Vector2.Dot(yaw, yaw), damping = (a + c) * 1e-3f + 1e-9f;
                    float ga = -Vector2.Dot(pitch, miss), gb = -Vector2.Dot(yaw, miss), det = (a + damping) * (c + damping) - b * b;
                    angles = Vector2.ClampMagnitude(angles + new Vector2((c + damping) * ga - b * gb, (a + damping) * gb - b * ga) / det, MaxAim * 3f);
                }

                // The trials leave their frames turned: back to the capture as it is.
                foreach (int index in new[] { from, to })
                {
                    take.Upper[index] = upper[index];
                    take.SocketPositions[index] = positions[index];
                    take.SocketRotations[index] = rotations[index];
                }

                if (angles.magnitude >= best)
                    continue;

                best = angles.magnitude;
                aim = angles;
            }

            take.Wanted = aim;
            take.Motion.Aim = Vector2.ClampMagnitude(aim, file.AimLimit);
            Plan final = Turned(straight, take.Motion.Aim);

            for (int frame = 0; frame < take.Frames; frame++)
                SolveUpper(rig, bind, file, take, frame, final);

            take.Peak = Closest();
            take.MissAfter = Off(take.Peak).magnitude;
        }

        /// The model as BattleContentBuilder samples the traces: the controller's upper layer over its legs layer, which
        /// places the body (the upper layer's mask leaves the root out).
        private sealed class TraceProbe : IDisposable
        {
            private readonly GameObject _model;
            private readonly Animator _animator;
            private readonly Transform _socket;
            private readonly HumanPoseHandler _handler;

            public TraceProbe()
            {
                _model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
                _model.hideFlags = HideFlags.HideAndDontSave;
                _animator = _model.GetComponent<Animator>();
                _socket = BattlePoseRig.CreateSockets(_animator)[(int)WeaponSocket.RightHand];
                _animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(BattleEditorUtility.ControllerPath);
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.Rebind();
                _handler = new HumanPoseHandler(_animator.avatar, _model.transform);
            }

            public void Dispose()
            {
                _handler.Dispose();
                Object.DestroyImmediate(_model);
            }

            /// Where the legs layer puts the pelvis under any swing (Root, RootRotation: the hips bone in the model's space).
            public Sample Hips(string state)
            {
                Play(state, 1f, 0);
                Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);

                return new Sample { Root = hips.position, RootRotation = hips.rotation };
            }

            /// How far the blade of a written clip passes the crosshair ray at a frame, metres: the check of Miss.
            public float Miss(string state, float duration, int frame, WeaponDefinition weapon, bool isBack)
            {
                Play(state, duration, frame);

                return Off(_socket.TransformPoint(0f, 0f, weapon.BaseOf(isBack)), _socket.TransformPoint(0f, 0f, weapon.TipOf(isBack))).magnitude;
            }

            private void Play(string state, float duration, int frame)
            {
                // The controller holds on to what the clips were when it was bound: the bake has written them since.
                _animator.Rebind();
                _animator.SetFloat(FighterAnimComponent.ActionSpeedParam, 1f);
                _animator.Play(state, 1, Mathf.Clamp(frame / FrameRate / duration, 0f, 0.999f));
                _animator.Update(0f);
            }
        }

        /// From the eye to the nearest point of the blade in this socket, across the crosshair ray (BattleContentBuilder.CheckPeak).
        private static Vector2 Off(Vector2 start, Vector2 tip)
        {
            Vector2 eye = BattleAnimationLibrary.Eye;
            Vector2 blade = tip - start;
            float along = Mathf.Clamp01(Vector2.Dot(eye - start, blade) / Mathf.Max(blade.sqrMagnitude, 1e-6f));

            return start + blade * along - eye;
        }

        /// The hand's plan with the knuckles turned as the aim trim turns the upper body.
        private static Plan Turned(Plan plan, Vector2 aim)
        {
            Quaternion turn = Quaternion.Euler(aim.x, aim.y, 0f);

            return new Plan
            {
                Knuckles = Array.ConvertAll(plan.Knuckles, knuckles => turn * knuckles), Leans = plan.Leans,
                OffKnuckles = Array.ConvertAll(plan.OffKnuckles, knuckles => turn * knuckles), OffLeans = plan.OffLeans, OffSwings = plan.OffSwings
            };
        }

        /// Where the blade passes the crosshair ray in this sample of the upper clip, as the game's trace sees it (the body
        /// where the legs layer has the pelvis, the weapon in its socket): from the eye to the nearest point of the blade,
        /// across the ray. A humanoid pose places the body by its middle, which the muscles move: the pelvis is put back after.
        private static Vector2 Miss(BattlePoseRig probe, Sample sample, WeaponDefinition weapon, Sample pelvis, bool isThrust, bool isBack, out float reach)
        {
            Func<float, Vector3> place = Placed(probe, sample, pelvis);
            float start = weapon.BaseOf(isBack), tip = weapon.TipOf(isBack);
            reach = place(tip).z;

            return Off(place(isThrust ? Mathf.Lerp(start, tip, ThrustPart) : start), place(tip));
        }

        /// Lays the sample on the probe: where a point of the weapon, that far along it, is then.
        private static Func<float, Vector3> Placed(BattlePoseRig probe, Sample sample, Sample pelvis)
        {
            probe.GetHands(new HumanPose { bodyPosition = pelvis.Root, bodyRotation = Quaternion.identity, muscles = sample.Upper });
            Transform socket = probe.Sockets[(int)WeaponSocket.RightHand];
            Transform hips = probe.Animator.GetBoneTransform(HumanBodyBones.Hips);
            socket.SetLocalPositionAndRotation(sample.Socket, sample.Grip);
            Quaternion turn = pelvis.RootRotation * Quaternion.Inverse(hips.rotation);

            return along => pelvis.Root + turn * (socket.TransformPoint(0f, 0f, along) - hips.position);
        }

        /// peaks.json for Apply (the peak of every motion: AttackDefinition.PeakAt), the same on the definitions at hand, and
        /// the numbers into the report.
        private static void WritePeaks(string folder, List<Take> takes, WeaponDefinition[] weapons, IEnumerable<string> names, StringBuilder report)
        {
            PeakEntry[] entries = takes.Select(take => new PeakEntry
            {
                id = take.Id, frame = take.Peak, missBefore = Round(take.MissBefore, 4), missAfter = Round(take.MissAfter, 4),
                pitch = Round(take.Motion.Aim.x, 2), yaw = Round(take.Motion.Aim.y, 2), wanted = Round(take.Wanted.magnitude, 2)
            }).ToArray();
            File.WriteAllText($"{folder}/{PeaksFile}", JsonUtility.ToJson(new PeakList { items = entries }, true) + "\n");

            foreach (WeaponDefinition definition in names.Select(name => Array.Find(weapons, item => item.Prefix == name)).Where(item => item != null))
            {
                for (int i = 0, attack = 0; i < takes.Count; i++)
                {
                    AttackDefinition swing = takes[i].IsRiposte ? definition.Riposte : attack < definition.Attacks.Length ? definition.Attacks[attack++] : null;

                    if (swing != null)
                        swing.PeakAt = takes[i].Peak / FrameRate;
                }
            }

            foreach (Take take in takes)
            {
                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0}: peak clip frame {1} (footage {2:F1}, window {3:F1}-{4:F1}), miss {5:F1} -> {6:F1} cm, trim pitch {7:F1} yaw {8:F1} deg{9}",
                    take.Id, take.Peak, take.Peak / DungeonWeaponLibrary.FootagePace - take.Lead, take.HitStart, take.HitEnd, take.MissBefore * 100f, take.MissAfter * 100f,
                    take.Motion.Aim.x, take.Motion.Aim.y, take.Wanted.magnitude > take.Motion.Aim.magnitude + 0.01f ? $" (wanted {take.Wanted.magnitude:F1}, capped)" : ""));
            }
        }

        private static float Round(float value, int digits)
        {
            return (float)Math.Round(value, digits);
        }

        /// The legs of a frame for the legs layer: the game's stance, with the feet moved and turned by as much as the footage's
        /// have moved and turned since its rest (the first frame of the first motion) and the pelvis turned with the footage's.
        /// The hips stay over the stance: the footage's lunge stays out, a planted foot stays planted.
        private static BodyPose Legs(Bind bind, MocapFile file, MocapMotion motion, int frame, BodyPose stance, Quaternion pelvis)
        {
            MocapMotion first = file.motions[0];
            Vector3 Joint(string name) => Point(file, motion, frame, name);
            Vector3 Rest(string name) => Point(file, first, 0, name);

            Vector3 Step(string ankle)
            {
                Vector3 now = Joint(ankle), rest = Rest(ankle);

                return new Vector3(now.x - rest.x, Mathf.Max(now.y - AnkleHeight, 0f) - Mathf.Max(rest.y - AnkleHeight, 0f), now.z - rest.z);
            }

            Quaternion Turn(string toe, string ankle, int side) => Quaternion.Euler(FootTurn(Joint(toe) - Joint(ankle), bind.FootYaws[side])) *
                                                                  Quaternion.Inverse(Quaternion.Euler(FootTurn(Rest(toe) - Rest(ankle), bind.FootYaws[side])));

            float yaw = Mathf.DeltaAngle(Yaw(Vector3.Cross(Rest("rhip") - Rest("lhip"), Vector3.up)), Yaw(Vector3.Cross(Joint("rhip") - Joint("lhip"), Vector3.up)));
            BodyPose pose = stance;
            pose.HipsEuler = (Quaternion.Euler(0f, yaw, 0f) * pelvis).eulerAngles;
            pose.LeftFoot += Step("lan");
            pose.RightFoot += Step("ran");
            pose.LeftFootEuler = (Turn("ltoe", "lan", 0) * Quaternion.Euler(stance.LeftFootEuler)).eulerAngles;
            pose.RightFootEuler = (Turn("rtoe", "ran", 1) * Quaternion.Euler(stance.RightFootEuler)).eulerAngles;
            pose.LeftKnee = Vector3.ProjectOnPlane(Joint("lkn") - Joint("lhip"), Joint("lan") - Joint("lhip"));
            pose.RightKnee = Vector3.ProjectOnPlane(Joint("rkn") - Joint("rhip"), Joint("ran") - Joint("rhip"));

            return pose;
        }

        /// The weapon in the fist at a frame, the rest of the pose the weapon's rest: what the generator is told of a swing.
        private static BodyPose RoughPose(MocapFile file, MocapMotion motion, int frame, BodyPose idle)
        {
            Vector3 haft = (Point(file, motion, frame, "wt") - Point(file, motion, frame, "wb")).normalized;
            BodyPose pose = idle;
            pose.Main = new HandPose(Point(file, motion, frame, "wb") + haft * file.grip, haft);
            pose.Edge = Vector3.zero;

            return pose;
        }

        /// The clip on the 60 Hz grid: footage frames at the game's pace, the lead of a chained attack first; one that starts
        /// from the rest or the guard sets off from the game's own pose, and every one ends in the game's rest.
        private static Sample[] Track(Take take, float duration, Sample start, Sample rest, Sample stance, Sample[] before = null)
        {
            int count = Mathf.CeilToInt(duration * FrameRate - 1e-3f) + 1;
            Sample[] track = new Sample[count];
            float blendIn = Mathf.Min(BlendIn, take.HitFrom * BlendInShare);
            float outFrom = take.HitTo + (take.Last - take.HitTo) * (1f - BlendOutShare);

            for (int i = 0; i < count; i++)
            {
                float at = Mathf.Min(i / FrameRate, duration) * FrameRate / DungeonWeaponLibrary.FootagePace;
                float own = at - take.Lead;
                Sample sample = before == null ? At(take, at)
                    : Mix(before[Mathf.Min(CutFrame(take) + i, before.Length - 1)], Whipped(take, own), Mathf.SmoothStep(0f, 1f, at / (take.Lead + HandoverBlend)), stance);

                if (take.Previous == null && blendIn > 0f)
                    sample = Mix(start, sample, Mathf.SmoothStep(0f, 1f, own / blendIn), stance);

                track[i] = Mix(sample, rest, Mathf.SmoothStep(0f, 1f, (own - outFrom) / (take.Last - outFrom)), stance);
            }

            return Continuous(track);
        }

        /// The capture at a footage frame from the start of the clip (the chained attack's lead in the attack before). The two
        /// takes of a series do not meet exactly: they are crossfaded over a few frames about the cut.
        private static Sample At(Take take, float at)
        {
            if (take.Previous == null)
                return Whipped(take, at);

            float join = Mathf.SmoothStep(0f, 1f, (at - take.Lead + Join) / (2f * Join));
            Sample before = Own(take.Previous, take.Previous.HitTo + take.Cut + at), after = Whipped(take, at - take.Lead);

            return join <= 0f ? before : join >= 1f ? after : Mix(before, after, join, after);
        }

        /// The clock of the weapon hand: behind the chest until the peak, through it faster and ahead of it after. At the peak it stands on
        /// the peak's frame.
        private static void WhipClock(BattlePoseRig probe, Take take, WeaponDefinition weapon, Sample pelvis)
        {
            float peak = take.Peak / DungeonWeaponLibrary.FootagePace - take.Lead;
            take.Clock = Enumerable.Range(0, take.Frames).Select(frame => (float)frame).ToArray();
            EvenClock(probe, take, weapon, pelvis, peak, EvenBell, EvenPasses);

            float[] steady = take.Clock;
            take.Clock = Enumerable.Range(0, take.Frames).Select(frame =>
                Along(steady, frame + take.Whip * (frame - peak) * Mathf.Exp(-0.5f * (frame - peak) * (frame - peak) / (take.WhipSpan * take.WhipSpan)))).ToArray();
            // The shoulder and the hand are now at different frames of the capture, each with its own error.
            EvenClock(probe, take, weapon, pelvis, peak, WhipBell, WhipPasses);
        }

        /// The capture is off by up to half a frame between its cameras, so the point of the weapon spurts in the middle of a blow: the
        /// clock takes that out, the weapon goes the same way with its speed smoothed. The chest keeps its own time, so what the arm has to
        /// make up for is found again on the pose that comes out of each pass.
        private static void EvenClock(BattlePoseRig probe, Take take, WeaponDefinition weapon, Sample pelvis, float peak, float bell, int passes)
        {
            // Never quite still, or a frame of a pause could not be told from the next.
            const float creep = 0.005f;

            for (int pass = 0; pass < passes; pass++)
            {
                Vector3[] tips = Enumerable.Range(0, take.Frames).Select(frame => Placed(probe, Whipped(take, frame), pelvis)(weapon.TipOf(take.Motion.IsBack))).ToArray();
                float[] steps = Enumerable.Range(0, take.Frames).Select(frame => (tips[Mathf.Max(frame, 1)] - tips[Mathf.Max(frame, 1) - 1]).magnitude + creep).ToArray();
                float[] way = Summed(steps), even = Summed(Bell(steps, bell)), clock = new float[take.Frames];
                float offset = Along(way, peak) - Along(even, peak);

                for (int frame = 0, at = 0; frame < take.Frames; frame++)
                {
                    float target = Mathf.Clamp(even[frame] + offset, way[0], way[^1]);

                    while (at < take.Last - 1 && way[at + 1] < target)
                        at++;

                    clock[frame] = Along(take.Clock, at + Mathf.InverseLerp(way[at], way[at + 1], target));
                }

                take.Clock = clock;
            }
        }

        private static float Along(float[] values, float at)
        {
            at = Mathf.Clamp(at, 0f, values.Length - 1);
            int from = Mathf.Min((int)at, values.Length - 2);

            return Mathf.Lerp(values[from], values[from + 1], at - from);
        }

        private static float[] Summed(float[] steps)
        {
            float[] sums = new float[steps.Length];

            for (int i = 1; i < steps.Length; i++)
                sums[i] = sums[i - 1] + steps[i];

            return sums;
        }

        /// The capture with the weapon arm on its own clock (WhipClock), the hand more than the shoulder. At the peak every joint is where
        /// the capture has it, so the aim stays.
        private static Sample Whipped(Take take, float frame)
        {
            Sample body = Own(take, frame);

            if (take.Clock == null)
                return body;

            float shift = Along(take.Clock, frame) - Mathf.Clamp(frame, 0f, take.Last);
            Sample hand = Own(take, frame + shift), shoulder = Own(take, frame + shift * WhipShoulder);
            body.Upper = (float[])body.Upper.Clone();

            for (int i = 0; i < s_whipMuscles.Length; i++)
            {
                foreach (int muscle in s_whipMuscles[i])
                    body.Upper[muscle] = (i == 0 ? shoulder : hand).Upper[muscle];
            }

            body.Socket = hand.Socket;
            body.Grip = hand.Grip;

            return body;
        }

        /// The capture at a frame of the motion itself.
        private static Sample Own(Take take, float frame)
        {
            frame = Mathf.Clamp(frame, 0f, take.Last);
            int from = Mathf.Min((int)frame, take.Last), to = Mathf.Min(from + 1, take.Last);
            float t = frame - from;

            return new Sample
            {
                Upper = Lerp(take.Upper[from], take.Upper[to], t), Socket = Vector3.Lerp(take.SocketPositions[from], take.SocketPositions[to], t),
                Grip = Quaternion.Slerp(take.SocketRotations[from], take.SocketRotations[to], t), Legs = Lerp(take.Legs[from], take.Legs[to], t),
                Root = Vector3.Lerp(take.Roots[from], take.Roots[to], t), RootRotation = Quaternion.Slerp(take.RootRotations[from], take.RootRotations[to], t)
            };
        }

        private static int[] Muscles(params string[] names) => Array.ConvertAll(names, name => Array.IndexOf(HumanTrait.MuscleName, name));

        /// From a toward b by t; legs a pose has none of (a clip of the upper body) come from the stance.
        private static Sample Mix(Sample a, Sample b, float t, Sample stance)
        {
            if (t <= 0f)
                return a;

            Sample from = a.Legs == null ? Legs(a, stance) : a, to = b.Legs == null ? Legs(b, stance) : b;

            return new Sample
            {
                Upper = Lerp(a.Upper, b.Upper, t), Socket = Vector3.Lerp(a.Socket, b.Socket, t), Grip = Quaternion.Slerp(a.Grip, b.Grip, t),
                Legs = Lerp(from.Legs, to.Legs, t), Root = Vector3.Lerp(from.Root, to.Root, t), RootRotation = Quaternion.Slerp(from.RootRotation, to.RootRotation, t)
            };
        }

        private static Sample Legs(Sample upper, Sample stance)
        {
            upper.Legs = stance.Legs;
            upper.Root = stance.Root;
            upper.RootRotation = stance.RootRotation;

            return upper;
        }

        /// The bounce off a wall: from just past the first attack's windup back over its last frames before the hit, into the rest.
        private static Sample[] Bounce(float duration, Sample hit, Sample back, Sample rest)
        {
            int count = Mathf.CeilToInt(duration * FrameRate - 1e-3f) + 1;
            Sample[] track = new Sample[count];

            for (int i = 0; i < count; i++)
            {
                float time = Mathf.Min(i / FrameRate, duration);
                track[i] = time < BounceBack ? Mix(hit, back, Mathf.SmoothStep(0f, 1f, time / BounceBack), rest) : Mix(back, rest, Mathf.SmoothStep(0f, 1f, (time - BounceBack) / (duration - BounceBack)), rest);
            }

            return Continuous(track);
        }

        /// Keeps each rotation on the side of the one before: q and -q are the same turn, but their curves are not.
        private static Sample[] Continuous(Sample[] track)
        {
            Quaternion Near(Quaternion q, Quaternion previous) => Quaternion.Dot(q, previous) < 0f ? new Quaternion(-q.x, -q.y, -q.z, -q.w) : q;

            for (int i = 1; i < track.Length; i++)
            {
                track[i].Grip = Near(track[i].Grip, track[i - 1].Grip);
                track[i].RootRotation = Near(track[i].RootRotation, track[i - 1].RootRotation);
            }

            return track;
        }

        private static float[] Lerp(float[] a, float[] b, float t)
        {
            float[] result = new float[a.Length];

            for (int i = 0; i < a.Length; i++)
                result[i] = Mathf.Lerp(a[i], b[i], t);

            return result;
        }

        private static AnimationClip Clip(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{name}.anim");
        }

        /// A clip's pose at a time: every muscle, the right hand socket, the body (Sample.Legs = the body muscles).
        private static Sample Read(AnimationClip clip, float time, string socketPath)
        {
            float Value(string path, Type type, string property, float fallback) => AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property))?.Evaluate(time) ?? fallback;

            float[] muscles = new float[HumanTrait.MuscleCount];

            for (int i = 0; i < muscles.Length; i++)
                muscles[i] = Value(string.Empty, typeof(Animator), MuscleProperty(i), 0f);

            float[] socket = Array.ConvertAll(s_socketCurves, property => Value(socketPath, typeof(Transform), property, float.NaN));
            float[] root = Array.ConvertAll(s_rootCurves, property => Value(string.Empty, typeof(Animator), property, 0f));

            return new Sample
            {
                Upper = muscles, Legs = muscles.Take(BattleAnimationBuilder.BodyMuscleCount).ToArray(),
                Socket = new Vector3(socket[0], socket[1], socket[2]), Grip = new Quaternion(socket[3], socket[4], socket[5], socket[6]).normalized,
                Root = new Vector3(root[0], root[1], root[2]), RootRotation = new Quaternion(root[3], root[4], root[5], root[6]).normalized
            };
        }

        private static string MuscleProperty(int muscle)
        {
            string[] parts = HumanTrait.MuscleName[muscle].Split(' ');

            // The curve of a finger is named after its hand: 'Left Index 1 Stretched' is 'LeftHand.Index.1 Stretched'.
            return muscle < BattleAnimationBuilder.BodyMuscleCount ? HumanTrait.MuscleName[muscle] : $"{parts[0]}Hand.{parts[1]}.{string.Join(" ", parts.Skip(2))}";
        }

        /// The upper-body clip: every muscle and the weapon's socket from the track, the body and the other sockets as the rest
        /// has them. A shield pair keeps the shield arm the clip had (BattleAnimationBuilder.CarryShield).
        private static void WriteUpper(string name, Sample[] track, float duration, AnimationClip idle, string[] socketPaths, HashSet<string> shieldPaths)
        {
            AnimationClip clip = Clip(name) ?? throw new ArgumentException($"No clip '{name}'");
            List<(EditorCurveBinding, Func<int, float>)> curves = new();
            Sample rest = Read(idle, 0f, socketPaths[(int)WeaponSocket.RightHand]);

            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                int muscle = i;
                curves.Add((EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), MuscleProperty(i)), frame => track[frame].Upper[muscle]));
            }

            for (int i = 0; i < s_rootCurves.Length; i++)
            {
                int axis = i;
                curves.Add((EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), s_rootCurves[i]), _ => axis < 3 ? rest.Root[axis] : rest.RootRotation[axis - 3]));
            }

            for (int s = 0; s < socketPaths.Length; s++)
            {
                bool isWeapon = s == (int)WeaponSocket.RightHand;

                for (int i = 0; i < s_socketCurves.Length; i++)
                {
                    int axis = i;
                    EditorCurveBinding binding = EditorCurveBinding.FloatCurve(socketPaths[s], typeof(Transform), s_socketCurves[i]);
                    AnimationCurve carried = AnimationUtility.GetEditorCurve(idle, binding);

                    if (isWeapon)
                        curves.Add((binding, frame => axis < 3 ? track[frame].Socket[axis] : track[frame].Grip[axis - 3]));
                    else if (carried != null)
                        curves.Add((binding, _ => carried.Evaluate(0f)));
                }
            }

            if (shieldPaths == null)
            {
                Write(clip, curves, track.Length, duration);

                return;
            }

            AnimationClip swing = new AnimationClip { hideFlags = HideFlags.HideAndDontSave };
            Write(swing, curves, track.Length, duration);
            BattleAnimationBuilder.CarryShield(swing, clip, shieldPaths);
            Object.DestroyImmediate(swing);
        }

        /// The legs layer's clip: the body muscles and where the body is.
        private static void WriteLegs(string name, Sample[] track, float duration)
        {
            AnimationClip clip = Clip(name) ?? throw new ArgumentException($"No clip '{name}'");
            List<(EditorCurveBinding, Func<int, float>)> curves = new();

            for (int i = 0; i < BattleAnimationBuilder.BodyMuscleCount; i++)
            {
                int muscle = i;
                curves.Add((EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), MuscleProperty(i)), frame => track[frame].Legs[muscle]));
            }

            for (int i = 0; i < s_rootCurves.Length; i++)
            {
                int axis = i;
                curves.Add((EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), s_rootCurves[i]), frame => axis < 3 ? track[frame].Root[axis] : track[frame].RootRotation[axis - 3]));
            }

            Write(clip, curves, track.Length, duration);
        }

        /// Keys on the simulation's 60 Hz grid, as every generated clip has them.
        private static void Write(AnimationClip clip, List<(EditorCurveBinding Binding, Func<int, float> Value)> curves, int count, float duration)
        {
            AnimationCurve[] written = new AnimationCurve[curves.Count];

            for (int c = 0; c < curves.Count; c++)
            {
                written[c] = new AnimationCurve();

                for (int frame = 0; frame < count; frame++)
                    written[c].AddKey(Mathf.Min(frame / FrameRate, duration), curves[c].Value(frame));

                for (int i = 0; i < written[c].length; i++)
                    written[c].SmoothTangents(i, 0f);
            }

            clip.ClearCurves();
            clip.frameRate = FrameRate;
            AnimationUtility.SetEditorCurves(clip, curves.Select(curve => curve.Binding).ToArray(), written);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            settings.stopTime = duration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        /// The largest difference of a body muscle between two poses.
        private static float Gap(float[] a, float[] b)
        {
            float gap = 0f;

            for (int i = 0; i < BattleAnimationBuilder.BodyMuscleCount; i++)
                gap = Mathf.Max(gap, Mathf.Abs(a[i] - b[i]));

            return gap;
        }

        /// The largest step of a body muscle from one frame of the track to the next, in the upper clip and in the legs, where and which.
        private static string Steps(Sample[] track)
        {
            (float step, int at, int muscle) upper = default, legs = default;

            for (int i = 1; i < track.Length; i++)
            {
                for (int m = 0; m < BattleAnimationBuilder.BodyMuscleCount; m++)
                {
                    float up = Mathf.Abs(track[i].Upper[m] - track[i - 1].Upper[m]), down = Mathf.Abs(track[i].Legs[m] - track[i - 1].Legs[m]);
                    upper = up > upper.step ? (up, i, m) : upper;
                    legs = down > legs.step ? (down, i, m) : legs;
                }
            }

            return string.Format(CultureInfo.InvariantCulture, "step upper {0:F2} @{1} ({2}), legs {3:F2} @{4} ({5})", upper.step, upper.at, HumanTrait.MuscleName[upper.muscle], legs.step, legs.at, HumanTrait.MuscleName[legs.muscle]);
        }
    }
}
