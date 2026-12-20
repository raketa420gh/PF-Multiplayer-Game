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
            public bool IsRiposte;
            public MocapMotion Motion;
            public float[][] Upper;
            public Vector3[] SocketPositions;
            public Quaternion[] SocketRotations;
            public float[][] Legs;
            public Vector3[] Roots;
            public Quaternion[] RootRotations;

            public int Last => Frames - 1;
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
            MocapFile file = JsonUtility.FromJson<MocapFile>(File.ReadAllText($"{folder}/mocap.json"));
            float pace = DungeonWeaponLibrary.FootagePace / FrameRate;
            List<AttackDefinition> attacks = new();
            AttackDefinition riposte = null;

            foreach (Take take in Takes(folder, file))
            {
                BodyPose Rough(int frame) => RoughPose(file, take.Motion, frame, weapon.Idle);

                AttackDefinition attack = new AttackDefinition
                {
                    Windup = (take.Lead + take.HitFrom) * pace, Active = (take.HitTo - take.HitFrom) * pace, Recovery = (take.Last - take.HitTo) * pace,
                    Damage = take.IsRiposte ? riposteDamage : damage[Mathf.Min(attacks.Count, damage.Length - 1)], MoveMultiplier = move, Launch = 1f,
                    WindupPose = Rough(take.HitFrom), MidPose = Rough((take.HitFrom + take.HitTo) / 2), EndPose = Rough(take.HitTo),
                    After = take.Previous != null ? attacks[^1] : null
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
            MocapFile file = JsonUtility.FromJson<MocapFile>(File.ReadAllText($"{folder}/mocap.json"));
            string prefix = JsonUtility.FromJson<WeaponFile>(File.ReadAllText($"{folder}/weapon.json")).game;
            WeaponDefinition weapon = Array.Find(weapons, definition => definition.Prefix == prefix) ?? throw new ArgumentException($"No weapon '{prefix}'");
            string[] pairs = Array.Find(DungeonWeaponLibrary.ShieldPairs, pair => pair.weapon == prefix).withShield ?? Array.Empty<string>();
            List<Take> takes = Takes(folder, file);
            StringBuilder report = new StringBuilder($"{prefix} ({folder}):\n");

            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            model.hideFlags = HideFlags.HideAndDontSave;
            Animator animator = model.GetComponent<Animator>();
            Transform[] sockets = BattlePoseRig.CreateSockets(animator);
            string[] socketPaths = Array.ConvertAll(sockets, socket => AnimationUtility.CalculateTransformPath(socket, animator.transform));
            Transform shoulder = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            HashSet<string> shieldPaths = new(sockets.Where(socket => socket.IsChildOf(shoulder)).Select(socket => AnimationUtility.CalculateTransformPath(socket, animator.transform)));
            Object.DestroyImmediate(model);

            try
            {
                AnimationClip legsIdle = Clip("Idle");
                Solve(file, takes, legsIdle);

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

                    foreach (Take take in takes)
                    {
                        string upper = name + (take.IsRiposte ? FighterAnimComponent.RiposteSuffix : FighterAnimComponent.AttackSuffix + attack);
                        string legs = name + (take.IsRiposte ? FighterAnimComponent.RiposteLegsSuffix : FighterAnimComponent.AttackLegsSuffix + attack);
                        attack += take.IsRiposte ? 0 : 1;
                        Sample start = take.IsRiposte ? guard : rest;
                        float duration = (take.Lead + take.Last) * DungeonWeaponLibrary.FootagePace / FrameRate;
                        Sample[] track = tracks[take] = Track(take, duration, start, rest, stance);
                        // A chained attack takes over at the previous one's end of the hit (CombatComponent): that frame of its clip.
                        Sample from = take.Previous != null ? tracks[take.Previous][Mathf.RoundToInt((take.Previous.Lead + take.Previous.HitTo) * DungeonWeaponLibrary.FootagePace)] : start;
                        WriteUpper(upper, track, duration, idle, socketPaths, isPair ? shieldPaths : null);
                        WriteLegs(legs, track, duration);
                        report.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0}: {1:F2} s, from {2} {3:F2}, into the rest {4:F2}, {5}",
                            upper, duration, take.Previous != null ? take.Previous.Id + "@" + (take.Previous.HitTo + take.Lead).ToString("F1", CultureInfo.InvariantCulture) : take.IsRiposte ? "guard" : "rest",
                            Mathf.Max(Gap(track[0].Upper, from.Upper), Gap(track[0].Legs, from.Legs)), Mathf.Max(Gap(track[^1].Upper, rest.Upper), Gap(track[^1].Legs, rest.Legs)), Steps(track)));
                    }

                    Take first = takes.First(take => !take.IsRiposte);
                    float deflect = definition.DeflectDuration;
                    Sample[] bounce = Bounce(deflect, At(first, first.Lead + first.HitFrom + 2f), At(first, first.Lead + Mathf.Max(first.HitFrom - 12f, 0f)), rest);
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
            List<Take> takes = new();
            Take previous = null;

            foreach (MotionEntry entry in entries.Where(item => Regex.IsMatch(item.id, @"^a\d+$")).OrderBy(item => int.Parse(item.id.Substring(1))).Concat(entries.Where(item => item.id == "rip")))
            {
                bool isRiposte = entry.id == "rip";
                Take take = new Take
                {
                    Id = entry.id, Frames = entry.frames, HitFrom = entry.hit[0], HitTo = entry.hit[1], IsRiposte = isRiposte,
                    Motion = Array.Find(file.motions, motion => motion.id == entry.id) ?? throw new ArgumentException($"{folder}/mocap.json has no motion '{entry.id}'")
                };
                float chain = isRiposte || previous == null ? float.NaN : Chain(folder, file, previous, take);

                if (!float.IsNaN(chain))
                {
                    take.Previous = previous;
                    take.Lead = Mathf.Max(chain - previous.HitTo, 0f);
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

        /// Every frame of every motion on the model as the game's two layers take it.
        private static void Solve(MocapFile file, List<Take> takes, AnimationClip legsIdle)
        {
            using BattlePoseRig rig = new BattlePoseRig();
            Bind bind = Read(rig.Animator);
            BodyPose stance = rig.SampleLegs(legsIdle, 0f);
            // The pelvis of the game's stance (square, at the stance's height), which the upper clip is laid over.
            file.Pelvis = Quaternion.Euler(stance.HipsEuler);
            file.HipsOffset = stance.Hips;
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];

            foreach (Take take in takes)
            {
                Plan plan = PlanHand(file, take.Motion);
                take.Upper = new float[take.Frames][];
                take.SocketPositions = new Vector3[take.Frames];
                take.SocketRotations = new Quaternion[take.Frames];
                take.Legs = new float[take.Frames][];
                take.Roots = new Vector3[take.Frames];
                take.RootRotations = new Quaternion[take.Frames];

                for (int frame = 0; frame < take.Frames; frame++)
                {
                    HumanPose upper = Pose(rig, bind, file, take.Motion, frame, plan, out _);
                    take.Upper[frame] = (float[])upper.muscles.Clone();
                    take.SocketPositions[frame] = socket.localPosition;
                    take.SocketRotations[frame] = frame > 0 && Quaternion.Dot(take.SocketRotations[frame - 1], socket.localRotation) < 0f
                        ? new Quaternion(-socket.localRotation.x, -socket.localRotation.y, -socket.localRotation.z, -socket.localRotation.w) : socket.localRotation;

                    rig.Apply(Legs(bind, file, take.Motion, frame, stance, file.Pelvis.Value));
                    HumanPose legs = rig.Capture();
                    Game.Scripts.Battle.JointLimits.ClampBody(legs.muscles, BattleAnimationBuilder.BodyMuscleCount);
                    take.Legs[frame] = legs.muscles.Take(BattleAnimationBuilder.BodyMuscleCount).ToArray();
                    take.Roots[frame] = legs.bodyPosition;
                    take.RootRotations[frame] = frame > 0 && Quaternion.Dot(take.RootRotations[frame - 1], legs.bodyRotation) < 0f
                        ? new Quaternion(-legs.bodyRotation.x, -legs.bodyRotation.y, -legs.bodyRotation.z, -legs.bodyRotation.w) : legs.bodyRotation;
                }
            }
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
        private static Sample[] Track(Take take, float duration, Sample start, Sample rest, Sample stance)
        {
            int count = Mathf.CeilToInt(duration * FrameRate - 1e-3f) + 1;
            Sample[] track = new Sample[count];
            float blendIn = Mathf.Min(BlendIn, take.HitFrom * BlendInShare);
            float outFrom = take.HitTo + (take.Last - take.HitTo) * (1f - BlendOutShare);

            for (int i = 0; i < count; i++)
            {
                float at = Mathf.Min(i / FrameRate, duration) * FrameRate / DungeonWeaponLibrary.FootagePace;
                Sample sample = At(take, at);
                float own = at - take.Lead;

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
                return Own(take, at);

            float join = Mathf.SmoothStep(0f, 1f, (at - take.Lead + Join) / (2f * Join));
            Sample before = Own(take.Previous, take.Previous.HitTo + at), after = Own(take, at - take.Lead);

            return join <= 0f ? before : join >= 1f ? after : Mix(before, after, join, after);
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
                track[i] = time < 0.12f ? Mix(hit, back, Mathf.SmoothStep(0f, 1f, time / 0.12f), rest) : Mix(back, rest, Mathf.SmoothStep(0f, 1f, (time - 0.12f) / (duration - 0.12f)), rest);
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

        /// The largest step of a body muscle from one frame of the track to the next, in the upper clip and in the legs, and where.
        private static string Steps(Sample[] track)
        {
            (float step, int at) upper = default, legs = default;

            for (int i = 1; i < track.Length; i++)
            {
                float up = Gap(track[i].Upper, track[i - 1].Upper), down = Gap(track[i].Legs, track[i - 1].Legs);
                upper = up > upper.step ? (up, i) : upper;
                legs = down > legs.step ? (down, i) : legs;
            }

            return string.Format(CultureInfo.InvariantCulture, "step upper {0:F2} @{1}, legs {2:F2} @{3}", upper.step, upper.at, legs.step, legs.at);
        }
    }
}
