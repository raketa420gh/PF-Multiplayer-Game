using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// A weapon whose way is given frame by frame (fp_path.json, made by tools/fp_path.py from the first-person footage): the
    /// weapon goes exactly there and the arms are laid onto it. How the hands sit on the haft and where the elbows point still
    /// comes from the capture, as smooth tracks; a swing leaves the rest and comes back into it by these, not by muscles, so
    /// the haft neither flies off the view nor leaves the off hand on the way.
    internal static partial class FootageMocap
    {
        [Serializable]
        private sealed class PathFile
        {
            public PathClip[] clips;
        }

        [Serializable]
        private sealed class PathClip
        {
            public string id;
            public int frames;
            public int peak;
            /// Clip frames x (x, y, z), the model's space.
            public float[] butt;
            public float[] tip;
            /// Where the fists are on the haft, metres from the butt.
            public float[] right;
            public float[] left;
            /// The fists keep the places the clip starts and ends with, whatever the capture's do.
            public bool still;
        }

        /// The arms on the weapon in one pose: what a swing is blended by.
        private struct Hold
        {
            public Quaternion Weapon;
            /// The main hand's socket: its turn in the hand and the middle of the fist.
            public Quaternion Grip;
            public Vector3 Palm;
            /// The off hand against the weapon.
            public Quaternion Off;
            public Vector3 Elbow;
            public Vector3 OffElbow;
            /// The middles of the fists, the model's space.
            public Vector3 Fist;
            public Vector3 OffFist;
            public Vector3 OffShoulder;
            /// The grip point of the weapon.
            public Vector3 Socket;

            /// The haft as this pose holds it.
            public Haft Haft(float grip)
            {
                Vector3 forward = Weapon * Vector3.forward, butt = Socket - forward * grip;

                return new Haft(butt, butt + forward, Vector3.Dot(Fist - butt, forward), Vector3.Dot(OffFist - butt, forward));
            }
        }

        /// Where the haft is on a frame of a clip.
        private readonly struct Haft
        {
            public readonly Vector3 Butt;
            public readonly Vector3 Forward;
            public readonly float Right;
            public readonly float Left;

            public Haft(Vector3 butt, Vector3 tip, float right, float left)
            {
                Butt = butt;
                Forward = (tip - butt).normalized;
                Right = right;
                Left = left;
            }

            public static Haft Lerp(in Haft a, in Haft b, float t)
            {
                Vector3 butt = Vector3.Lerp(a.Butt, b.Butt, t);

                return new Haft(butt, butt + Vector3.Slerp(a.Forward, b.Forward, t), Mathf.Lerp(a.Right, b.Right, t), Mathf.Lerp(a.Left, b.Left, t));
            }
        }

        /// Clip frames either side of the peak over which a one-handed weapon comes onto its exact way.
        private const float PeakHold = 5f;
        private const string PathName = "fp_path.json";
        /// How smooth the tracks of the hold and of the trunk are kept, clip frames (the sigma of a bell).
        private const float HoldBell = 3f;
        private const float BodyBell = 2f;
        private const int RailPasses = 6;
        /// Footage frames a chained attack takes to leave the pose the one before hands over.
        private const float ChainIn = 10f;
        /// What is tried on top of the captured hold: the fist turned round the haft, the elbow swung about the line from the
        /// shoulder to the wrist, the haft laid over in the palm, degrees; and the share of a muscle's range past which it costs.
        private const float EaseRoll = 25f;
        private const int EaseRolls = 13;
        private const float EaseSwing = 40f;
        private const int EaseSwings = 5;
        private const float EaseLean = 30f;
        private const int EaseLeans = 3;
        /// Every so many frames are priced: the path between them is even anyway.
        private const int EaseStride = 2;
        private const float EaseLimit = 0.8f;
        private const float EaseAnchor = 40f;
        /// How far the haft may be turned along the line of sight (degrees), and where on it the fists may be: from the butt and from
        /// each other (a take on which they pass each other is let be), metres.
        private const float MaxSettle = 14f;
        private const float MinSlide = 0.06f;
        /// Seen under more than this the haft goes by the eye itself: there is no line of sight to turn it along any more, degrees.
        private const float SightFade = 110f;
        private const float SightLost = 160f;
        private const float MaxSlide = 0.6f;
        private const float MinSpread = 0.35f;
        private const float MinUnder = 0.13f;
        /// From the off shoulder to the middle of its fist at most and at least.
        private const float MaxOffReach = 0.6f;
        private const float MinOffReach = 0.3f;
        /// Clip frames either side of the hit on which the leading face already looks where the blow goes.
        private const int LeadMargin = 3;
        private const float LeadBell = 2f;

        private static PathFile Rail(string folder)
        {
            string path = $"{folder}/{PathName}";

            return File.Exists(path) ? JsonUtility.FromJson<PathFile>(File.ReadAllText(path)) : null;
        }

        private static Haft[] Hafts(PathClip clip)
        {
            Vector3 At(float[] values, int i) => new Vector3(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]);

            return Enumerable.Range(0, clip.frames).Select(i => new Haft(At(clip.butt, i), At(clip.tip, i), clip.right[i], clip.left[i])).ToArray();
        }

        /// The track with the weapon on its way. `raw` is the capture on the clip's grid without the blends; `start` and `rest`
        /// are the poses it is blended from and into, by `into` and `outOf` (0..1 on every frame).
        private static Sample[] OnRail(MocapFile file, Haft[] way, Sample[] track, Sample[] raw, Sample start, Sample rest, float[] into, float[] outOf, Sample pelvis, bool isStill, (int from, int to)? hit, int peak, out string report)
        {
            using BattlePoseRig rig = new BattlePoseRig();
            Bind bind = Read(rig.Animator);
            rig.SetPalm(0f, file.palmDepth);
            int count = track.Length;

            if (way.Length != count)
                throw new ArgumentException($"{PathName} has {way.Length} frames, the clip {count}: run tools/fp_path.py again");

            Hold from = ReadHold(rig, start, pelvis), to = ReadHold(rig, rest, pelvis);
            Hold[] holds = Array.ConvertAll(raw, sample => ReadHold(rig, sample, pelvis));
            Haft[] given = way;
            // The empty hand of a one-handed weapon is on no haft: that arm stays as the capture has it.
            bool isOneHanded = IsOneHanded(file);
            // At the peak the haft is exactly on its way: nothing done for the arm's sake moves it there.
            float Free(int i) => isOneHanded && peak >= 0 ? Mathf.SmoothStep(0f, 1f, (Mathf.Abs(i - peak) - 1f) / PeakHold) : 1f;
            way = Meet(way, from.Haft(file.grip), to.Haft(file.grip), into, outOf);
            way = Settle(way, holds, file.length, isStill, Enumerable.Range(0, count).Select(i => into[i] * (1f - outOf[i]) * Free(i)).ToArray());
            Vector3[] ups = Ups(way);

            // The haft is round: the footage does not say how the fists are turned about it. They keep the turn they start with,
            // carried along with the haft, and Ease turns them from there where the arms ask for it.
            float Angle(Quaternion weapon, int i) => Vector3.SignedAngle(ups[i], Quaternion.FromToRotation(weapon * Vector3.forward, way[i].Forward) * weapon * Vector3.up, way[i].Forward);
            float kept = Angle(from.Weapon, 0), back = Mathf.DeltaAngle(kept, Angle(to.Weapon, count - 1));
            float[] turned = Array.ConvertAll(outOf, share => kept + back * share);

            // An axe and a hammer's head are not round: they lead the blow, and the haft turns in the fists for it.
            // They are swung round the body: the turn the fists start with would wring the arms, the capture's planned one does not.
            bool isRound = !file.IsEdged && file.Faces < 2;
            float[] led = turned;

            if (!isRound)
            {
                float[] followed = Followed(holds.Select((hold, i) => Angle(hold.Weapon, i)).ToArray());
                turned = Bell(followed.Select((angle, i) => Mathf.LerpUnclamped(kept + Mathf.Round((followed[0] - kept) / 360f) * 360f, angle, into[i]))
                    .Select((angle, i) => angle + Mathf.DeltaAngle(angle, kept + back) * outOf[i]).ToArray(), hit != null ? HoldBell : 0.01f);
                led = hit != null ? Lead(file, way, ups, kept, kept + back, hit.Value) : turned;
            }

            Quaternion Unturned(Quaternion off)
            {
                // The turn about the haft (z) that brings the hand nearest to how it holds at the start: what is left is its slant.
                Quaternion apart = off * Quaternion.Inverse(from.Off);

                return Quaternion.AngleAxis(-2f * Mathf.Atan2(apart.z, apart.w) * Mathf.Rad2Deg, Vector3.forward) * off;
            }

            Quaternion[] grips = Bell(Array.ConvertAll(holds, hold => hold.Grip)), offs = Bell(Array.ConvertAll(holds, hold => isRound ? Unturned(hold.Off) : hold.Off));
            Vector3[] palms = Bell(Array.ConvertAll(holds, hold => hold.Palm), HoldBell), elbows = Bell(Array.ConvertAll(holds, hold => hold.Elbow), HoldBell), offElbows = Bell(Array.ConvertAll(holds, hold => hold.OffElbow), HoldBell);
            float[][] bodies = Enumerable.Range(0, HumanTrait.MuscleCount).Select(muscle => Bell(Array.ConvertAll(track, sample => sample.Upper[muscle]), BodyBell)).ToArray();

            if (isOneHanded)
            {
                Quaternion[] held = grips.Select((grip, i) => Quaternion.Slerp(Quaternion.Slerp(from.Grip, grip, into[i]), to.Grip, outOf[i])).ToArray();
                Vector3[] fists = palms.Select((palm, i) => Vector3.Lerp(Vector3.Lerp(from.Palm, palm, into[i]), to.Palm, outOf[i])).ToArray();

                // The capture's body leaves the pose the clip starts from as the weapon does.
                float[] first = Array.ConvertAll(bodies, body => body[0]);

                for (int muscle = 0; muscle < bodies.Length; muscle++)
                    bodies[muscle] = bodies[muscle].Select((value, i) => value + (start.Upper[muscle] - first[muscle]) * (1f - into[i])).ToArray();

                return FitMain(rig, file, way, ups, led, hit, track, bodies, held, fists, i => into[i] * (1f - outOf[i]), Free, pelvis, out report);
            }

            (Vector3 main, Vector3 off)[] eased = new (Vector3, Vector3)[count];
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand], hand = rig.Animator.GetBoneTransform(HumanBodyBones.RightHand), offHand = rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Sample[] result = (Sample[])track.Clone();
            (float value, int at) worstMain = default, worstOff = default, worstMuscle = default, worstStep = default;
            string muscleName = "", stepName = "";

            // Both hands and the ways of the elbows on a frame: the capture's, further by this much (the roll of the fist,
            // the swing of the elbow, the lean of the haft in the palm).
            Quaternion offRest = rig.GetSocketRotation(WeaponSocket.LeftHand, 0f);

            (Quaternion weapon, Quaternion main, Quaternion off, Vector3 wrist, Vector3 offWrist, Vector3 elbow, Vector3 offElbow) Aimed(int i, Vector3 ease, Vector3 offEase)
            {
                Vector3 Mix(Vector3 a, Vector3 b, Vector3 c) => Vector3.Lerp(Vector3.Lerp(a, b, into[i]), c, outOf[i]);
                Quaternion Turn(Quaternion a, Quaternion b, Quaternion c) => Quaternion.Slerp(Quaternion.Slerp(a, b, into[i]), c, outOf[i]);

                Vector3 along = way[i].Forward;
                Quaternion held = Quaternion.AngleAxis(turned[i], along) * Quaternion.LookRotation(along, ups[i]), fist = Quaternion.AngleAxis(ease.x, along) * held;
                Quaternion weapon = led == turned ? fist : Quaternion.AngleAxis(led[i], along) * Quaternion.LookRotation(along, ups[i]);
                Quaternion main = fist * Quaternion.Inverse(Turn(from.Grip, grips[i], to.Grip) * Quaternion.AngleAxis(-ease.z, Vector3.right));
                Quaternion off = Quaternion.AngleAxis(offEase.x, along) * held * Turn(from.Off, offs[i], to.Off) * offRest * Quaternion.AngleAxis(offEase.z, Vector3.right) * Quaternion.Inverse(offRest);

                return (weapon, main, off, way[i].Butt + along * way[i].Right - main * Mix(from.Palm, palms[i], to.Palm), way[i].Butt + along * way[i].Left - off * rig.OffPalm,
                    Mix(from.Elbow, elbows[i], to.Elbow), Mix(from.OffElbow, offElbows[i], to.OffElbow));
            }

            void Reach(int i, Vector3 ease, Vector3 offEase, Vector3 shift, Vector3 offShift)
            {
                (_, Quaternion main, Quaternion off, Vector3 wrist, Vector3 offWrist, Vector3 elbow, Vector3 offElbow) = Aimed(i, ease, offEase);
                Vector3 shoulder = rig.GetShoulderPosition(true), offShoulder = rig.GetShoulderPosition(false);
                SolveArm(rig.Animator, bind, 1, wrist + shift, shoulder + Quaternion.AngleAxis(ease.y, wrist - shoulder) * elbow, main);
                SolveArm(rig.Animator, bind, 0, offWrist + offShift, offShoulder + Quaternion.AngleAxis(offEase.y, offWrist - offShoulder) * offElbow, off);
            }

            Ease(rig, bind, count, i => Lay(rig, Array.ConvertAll(bodies, body => body[i]), pelvis), (i, ease, offEase) =>
            {
                Reach(i, ease, offEase, Vector3.zero, Vector3.zero);
                (_, _, _, Vector3 wrist, Vector3 offWrist, _, _) = Aimed(i, ease, offEase);

                return (Vector3.Distance(wrist, rig.GetShoulderPosition(true)), Vector3.Distance(offWrist, rig.GetShoulderPosition(false)));
            }, i => into[i] * (1f - outOf[i]), eased);

            for (int i = 0; i < count; i++)
            {
                (Quaternion weapon, _, _, Vector3 wrist, Vector3 offWrist, _, _) = Aimed(i, eased[i].main, eased[i].off);
                Vector3 shift = Vector3.zero, offShift = Vector3.zero;
                float[] muscles = Array.ConvertAll(bodies, body => body[i]);
                float[] best = null;
                float least = float.MaxValue;
                (float main, float off) misses = default;

                // A joint held back by its limit takes a fist off the haft: the arm reaches again by as much as it missed.
                for (int pass = 0; pass < RailPasses; pass++)
                {
                    Lay(rig, muscles, pelvis);
                    Reach(i, eased[i].main, eased[i].off, shift, offShift);
                    HumanPose human = rig.Capture();

                    if (pass == 0)
                    {
                        for (int m = 0; m < BattleAnimationBuilder.BodyMuscleCount; m++)
                        {
                            if (Mathf.Abs(human.muscles[m]) <= worstMuscle.value || !IsArm(m))
                                continue;

                            worstMuscle = (Mathf.Abs(human.muscles[m]), i);
                            muscleName = HumanTrait.MuscleName[m];
                        }
                    }

                    Game.Scripts.Battle.JointLimits.ClampBody(human.muscles, BattleAnimationBuilder.BodyMuscleCount);

                    for (int m = 0; m < muscles.Length; m++)
                        human.muscles[m] = m < BattleAnimationBuilder.BodyMuscleCount && IsArm(m) ? human.muscles[m] : muscles[m];

                    Lay(rig, human.muscles, pelvis);
                    Vector3 miss = wrist - hand.position, offMiss = offWrist - offHand.position;

                    if (miss.magnitude + offMiss.magnitude < least)
                    {
                        least = miss.magnitude + offMiss.magnitude;
                        misses = (miss.magnitude, offMiss.magnitude);
                        best = (float[])human.muscles.Clone();
                    }

                    if (miss.magnitude < GripMiss && offMiss.magnitude < GripMiss)
                        break;

                    shift += miss;
                    offShift += offMiss;
                }

                worstMain = misses.main > worstMain.value ? (misses.main, i) : worstMain;
                worstOff = misses.off > worstOff.value ? (misses.off, i) : worstOff;
                Lay(rig, best, pelvis);
                socket.SetPositionAndRotation(way[i].Butt + way[i].Forward * file.grip, weapon);
                result[i].Upper = best;
                result[i].Socket = socket.localPosition;
                result[i].Grip = socket.localRotation;

                for (int m = 0; i > 0 && m < BattleAnimationBuilder.BodyMuscleCount; m++)
                {
                    float step = Mathf.Abs(result[i].Upper[m] - result[i - 1].Upper[m]);

                    if (step <= worstStep.value)
                        continue;

                    worstStep = (step, i);
                    stepName = HumanTrait.MuscleName[m];
                }
            }

            report = string.Format(CultureInfo.InvariantCulture, "rail: main fist off {0:F1} cm @{1}, off fist {2:F1} cm @{3}, muscle {4:F2} @{5} ({6}), step {7:F2} @{8} ({9})",
                worstMain.value * 100f, worstMain.at, worstOff.value * 100f, worstOff.at, worstMuscle.value, worstMuscle.at, muscleName, worstStep.value, worstStep.at, stepName);
            report += $", turned along the sight up to {way.Select((haft, i) => Vector3.Angle(haft.Forward, given[i].Forward)).Max():F0} deg, fists {way.Min(haft => haft.Right):F2}-{way.Max(haft => haft.Right):F2} / {way.Min(haft => haft.Left):F2}-{way.Max(haft => haft.Left):F2}";

            return Continuous(result);
        }

        /// Finds for each arm the smoothest way through the motion on which its joints stay inside their ranges: every roll of the
        /// fist with every swing of the elbow is priced on every frame, the cheapest path is taken and evened out. It is held to
        /// nothing at the ends, which are given poses (weight 0).
        private static void Ease(BattlePoseRig rig, Bind bind, int count, Action<int> lay, Func<int, Vector3, Vector3, (float main, float off)> reach, Func<int, float> weight, (Vector3 main, Vector3 off)[] eases)
        {
            Vector3[] states = (from roll in Enumerable.Range(0, EaseRolls) from swing in Enumerable.Range(0, EaseSwings) from lean in Enumerable.Range(0, EaseLeans)
                select new Vector3((roll - EaseRolls / 2) * EaseRoll, (swing - EaseSwings / 2) * EaseSwing, (lean - EaseLeans / 2) * EaseLean)).ToArray();
            int steps = (count - 1) / EaseStride + 2;
            float[][][] costs = { new float[steps][], new float[steps][] };
            float length = (bind.UpperArm + bind.Forearm) * 0.99f;

            for (int i = 0; i < steps; i++)
            {
                int frame = Mathf.Min(i * EaseStride, count - 1);
                costs[0][i] = new float[states.Length];
                costs[1][i] = new float[states.Length];
                lay(frame);

                for (int s = 0; s < states.Length; s++)
                {
                    (float main, float off) = reach(frame, states[s], states[s]);
                    float[] muscles = rig.Capture().muscles;

                    for (int side = 0; side < 2; side++)
                    {
                        float over = Mathf.Max(0f, (side == 0 ? main : off) - length) * 20f, anchor = EaseAnchor * Mathf.Pow(1f - weight(frame), 2f);
                        float cost = over * over + states[s].sqrMagnitude / 3600f * (0.4f + anchor);

                        foreach (int muscle in s_armMuscles[side])
                        {
                            float past = Mathf.Max(0f, Mathf.Abs(muscles[muscle]) - EaseLimit);
                            cost += past * past * 60f + muscles[muscle] * muscles[muscle] * 0.4f;
                        }

                        costs[side][i][s] = cost;
                    }
                }
            }

            for (int side = 0; side < 2; side++)
            {
                int[] path = Path(costs[side], (a, b) =>
                {
                    Vector3 step = states[b] - states[a];

                    return (Square(step.x / EaseRoll) + Square(step.y / EaseSwing) + Square(step.z / EaseLean)) * 0.4f;
                });
                Vector3[] way = Bell(Enumerable.Range(0, count).Select(i => Vector3.Lerp(states[path[i / EaseStride]], states[path[i / EaseStride + 1]], i % EaseStride / (float)EaseStride)).ToArray(), HoldBell);

                for (int i = 0; i < count; i++)
                    eases[i] = side == 0 ? (way[i], Vector3.zero) : (eases[i].main, way[i]);
            }
        }

        /// The turn of the weapon about its haft (degrees from `ups`) that puts its leading face across the haft where the strike point
        /// goes while the blow lands, and takes it there from the turn it starts with and on into the one it ends with.
        private static float[] Lead(MocapFile file, Haft[] way, Vector3[] ups, float start, float end, (int from, int to) hit)
        {
            Vector3 Strike(int i) => way[i].Butt + way[i].Forward * (file.grip + (file.length - file.grip) * StrikeShare);

            int from = Mathf.Max(hit.from - LeadMargin, 1), to = Mathf.Min(hit.to + LeadMargin, way.Length - 2);
            float[] speeds = Enumerable.Range(from, to - from + 1).Select(i => Vector3.ProjectOnPlane(Strike(i + 1) - Strike(i - 1), way[i].Forward).magnitude).ToArray();
            float fastest = speeds.Max();

            // Where the weapon only gathers way or has spent it, it goes nowhere in particular: those frames are the way there and back.
            while (speeds[from - Mathf.Max(hit.from - LeadMargin, 1)] < fastest * EdgeUnderWay)
                from++;

            while (speeds[to - Mathf.Max(hit.from - LeadMargin, 1)] < fastest * EdgeUnderWay)
                to--;

            float[] wanted = new float[to - from + 1];
            float before = start;

            for (int i = from; i <= to; i++)
            {
                float angle = Vector3.SignedAngle(ups[i], Vector3.ProjectOnPlane(Strike(i + 1) - Strike(i - 1), way[i].Forward), way[i].Forward);
                // Either face of a two-faced head may lead: the nearer one does.
                float whole = i == from && file.Faces > 1 ? 360f / file.Faces : 360f;
                before = wanted[i - from] = angle + Mathf.Round((before - angle) / whole) * whole;
            }

            wanted = Bell(wanted, LeadBell);
            end += Mathf.Round((wanted[^1] - end) / 360f) * 360f;

            return Bell(Enumerable.Range(0, way.Length).Select(i => i < from ? Mathf.Lerp(start, wanted[0], Mathf.SmoothStep(0f, 1f, i / (float)from))
                : i > to ? Mathf.Lerp(wanted[^1], end, Mathf.SmoothStep(0f, 1f, (i - to) / (float)(way.Length - 1 - to))) : wanted[i - from]).ToArray(), LeadBell);
        }

        /// The turn about the haft as the poses have it, without jumps over the full circle.
        private static float[] Followed(float[] angles)
        {
            for (int i = 1; i < angles.Length; i++)
                angles[i] = angles[i - 1] + Mathf.DeltaAngle(angles[i - 1], angles[i]);

            return angles;
        }

        private static float Square(float value) => value * value;

        private static bool IsArm(int muscle)
        {
            string name = HumanTrait.MuscleName[muscle];

            return (name.StartsWith("Left") || name.StartsWith("Right")) && (name.Contains(" Arm ") || name.Contains(" Forearm ") || name.Contains(" Hand "));
        }

        /// The upper clip's pose over the pelvis of the legs layer, in the model's space.
        private static void Lay(BattlePoseRig rig, float[] muscles, Sample pelvis)
        {
            rig.GetHands(new HumanPose { bodyPosition = pelvis.Root, bodyRotation = Quaternion.identity, muscles = muscles });
            rig.Animator.GetBoneTransform(HumanBodyBones.Hips).SetPositionAndRotation(pelvis.Root, pelvis.RootRotation);
        }

        private static Hold ReadHold(BattlePoseRig rig, Sample sample, Sample pelvis)
        {
            Lay(rig, sample.Upper, pelvis);
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
            socket.SetLocalPositionAndRotation(sample.Socket, sample.Grip);
            Vector3 along = sample.Grip * Vector3.forward;

            // From the shoulder: a direction square to the arm would spin as the fist passes close by the shoulder.
            Vector3 Elbow(HumanBodyBones upper, HumanBodyBones lower) => rig.Animator.GetBoneTransform(lower).position - rig.Animator.GetBoneTransform(upper).position;

            Vector3 palm = sample.Socket - along * Vector3.Dot(sample.Socket - rig.MainPalm, along);

            return new Hold
            {
                Fist = rig.Animator.GetBoneTransform(HumanBodyBones.RightHand).TransformPoint(palm), OffFist = rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand).TransformPoint(rig.OffPalm),
                Weapon = socket.rotation, Grip = sample.Grip,
                // The socket may be slid along the haft from the fist: the fist is where the palm is.
                Palm = palm, Socket = socket.position, OffShoulder = rig.GetShoulderPosition(false),
                Off = Quaternion.Inverse(socket.rotation) * rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand).rotation,
                Elbow = Elbow(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm),
                OffElbow = Elbow(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm)
            };
        }

        /// The way led out of the haft of the pose it starts from and into the haft of the one it ends in.
        private static Haft[] Meet(Haft[] way, Haft start, Haft end, float[] into, float[] outOf)
        {
            Vector3 shift = start.Butt - way[0].Butt, last = end.Butt - way[^1].Butt;
            Quaternion turn = Quaternion.FromToRotation(way[0].Forward, start.Forward), lastTurn = Quaternion.FromToRotation(way[^1].Forward, end.Forward);

            return way.Select((haft, i) =>
            {
                Vector3 butt = haft.Butt + shift * (1f - into[i]) + last * outOf[i];
                Vector3 forward = Quaternion.Slerp(Quaternion.identity, turn, 1f - into[i]) * Quaternion.Slerp(Quaternion.identity, lastTurn, outOf[i]) * haft.Forward;

                return new Haft(butt, butt + forward, Mathf.Lerp(start.Right, end.Right, outOf[i]), Mathf.Lerp(start.Left, end.Left, outOf[i]));
            }).ToArray();
        }

        /// The way brought to the arms of the model. The player sees on which line the haft lies and where its tip is, not how
        /// steeply it goes away from the eye: it is turned about its tip along the line of sight to pass by the captured fist, and
        /// the fists take the places on it nearest to where the capture has them.
        private static Haft[] Settle(Haft[] way, Hold[] holds, float length, bool isStill, float[] weights)
        {
            float[] turns = new float[way.Length], rights = new float[way.Length], lefts = new float[way.Length];
            Vector3 Tip(Haft haft) => haft.Butt + haft.Forward * length;
            Vector3 Normal(Haft haft) => Vector3.Cross(Tip(haft) - BattleAnimationLibrary.Eye, haft.Butt - BattleAnimationLibrary.Eye).normalized;
            float Seen(Haft haft) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SightLost, SightFade, Vector3.Angle(Tip(haft) - BattleAnimationLibrary.Eye, haft.Butt - BattleAnimationLibrary.Eye)));
            Haft Turned(int i, float angle) => new Haft(Tip(way[i]) - Quaternion.AngleAxis(angle, Normal(way[i])) * way[i].Forward * length, Tip(way[i]), way[i].Right, way[i].Left);

            // Which fist is further up the haft; 0 where they change places on the way.
            float[] apart = holds.Select((hold, i) => Vector3.Dot(hold.OffFist - hold.Fist, way[i].Forward)).ToArray();
            int order = apart.All(gap => gap > 0f) ? 1 : apart.All(gap => gap < 0f) ? -1 : 0;

            for (int i = 0; i < way.Length; i++)
                turns[i] = Mathf.Clamp(Vector3.SignedAngle(way[i].Forward, Vector3.ProjectOnPlane(Tip(way[i]) - holds[i].Fist, Normal(way[i])), Normal(way[i])), -MaxSettle, MaxSettle) * weights[i] * Seen(way[i]);

            // Evened as directions: a haft swung past the eye turns the square to the sight over, and the turn with it.
            turns = Bell(turns.Select((turn, i) => Normal(way[i]) * turn).ToArray(), HoldBell).Select((turn, i) => Vector3.Dot(turn, Normal(way[i]))).ToArray();

            for (int i = 0; i < way.Length; i++)
            {
                Haft haft = Turned(i, turns[i] * weights[i]);
                rights[i] = Mathf.Clamp(Vector3.Dot(holds[i].Fist - haft.Butt, haft.Forward), MinSlide, MaxSlide);
                float left = Vector3.Dot(holds[i].OffFist - haft.Butt, haft.Forward);
                lefts[i] = Mathf.Max(order > 0 ? Mathf.Max(left, rights[i] + MinSpread) : order < 0 ? Mathf.Min(left, rights[i] - MinUnder) : left, MinSlide);
                // Not further than the off arm goes.
                Vector3 off = haft.Butt - holds[i].OffShoulder;
                float along = -Vector3.Dot(off, haft.Forward), aside = (off + haft.Forward * along).magnitude;
                lefts[i] = Mathf.Min(lefts[i], along + Mathf.Sqrt(Mathf.Max(0f, MaxOffReach * MaxOffReach - aside * aside)));
                // Nor, slid past the main one, so near its shoulder that the elbow has nowhere to go.
                float near = Mathf.Sqrt(Mathf.Max(0f, MinOffReach * MinOffReach - aside * aside));
                lefts[i] = order == 0 && lefts[i] > rights[i] && lefts[i] > along - near && lefts[i] < along + near ? Mathf.Max(along - near, MinSlide) : lefts[i];
            }

            if (isStill)
            {
                rights = Array.ConvertAll(way, haft => haft.Right);
                lefts = Array.ConvertAll(way, haft => haft.Left);
            }

            rights = Bell(rights, HoldBell);
            lefts = Bell(lefts, HoldBell);

            return Enumerable.Range(0, way.Length).Select(i =>
            {
                Haft haft = Turned(i, turns[i] * weights[i]);

                return new Haft(haft.Butt, Tip(haft), Mathf.Lerp(way[i].Right, rights[i], weights[i]), Mathf.Lerp(way[i].Left, lefts[i], weights[i]));
            }).ToArray();
        }

        /// A direction square to the haft that goes along with it without turning about it.
        private static Vector3[] Ups(Haft[] way)
        {
            Vector3[] ups = new Vector3[way.Length];
            ups[0] = Vector3.ProjectOnPlane(Mathf.Abs(way[0].Forward.y) < 0.9f ? Vector3.up : Vector3.forward, way[0].Forward).normalized;

            for (int i = 1; i < way.Length; i++)
                ups[i] = Vector3.ProjectOnPlane(Quaternion.FromToRotation(way[i - 1].Forward, way[i].Forward) * ups[i - 1], way[i].Forward).normalized;

            return ups;
        }

        private static float[] Bell(float[] values, float sigma)
        {
            int reach = Mathf.CeilToInt(sigma * 3f);

            return Enumerable.Range(0, values.Length).Select(i =>
            {
                float sum = 0f, weights = 0f;

                for (int k = -reach; k <= reach; k++)
                {
                    float weight = Mathf.Exp(-0.5f * k * k / (sigma * sigma));
                    sum += values[Mathf.Clamp(i + k, 0, values.Length - 1)] * weight;
                    weights += weight;
                }

                return sum / weights;
            }).ToArray();
        }

        private static Vector3[] Bell(Vector3[] values, float sigma)
        {
            float[][] axes = Enumerable.Range(0, 3).Select(axis => Bell(Array.ConvertAll(values, value => value[axis]), sigma)).ToArray();

            return Enumerable.Range(0, values.Length).Select(i => new Vector3(axes[0][i], axes[1][i], axes[2][i])).ToArray();
        }

        private static Quaternion[] Bell(Quaternion[] values)
        {
            Vector4[] near = Array.ConvertAll(values, q => new Vector4(q.x, q.y, q.z, q.w));

            for (int i = 1; i < near.Length; i++)
                near[i] = Vector4.Dot(near[i], near[i - 1]) < 0f ? -near[i] : near[i];

            float[][] axes = Enumerable.Range(0, 4).Select(axis => Bell(Array.ConvertAll(near, value => value[axis]), HoldBell)).ToArray();

            return Enumerable.Range(0, values.Length).Select(i => new Quaternion(axes[0][i], axes[1][i], axes[2][i], axes[3][i]).normalized).ToArray();
        }

        /// The blends of a clip (Track): how far it has left the pose it starts from and how far it is back in the rest.
        private static (float[] into, float[] outOf) Blends(Take take, int count, float duration)
        {
            float blendIn = Mathf.Min(BlendIn, take.HitFrom * BlendInShare), outFrom = take.HitTo + (take.Last - take.HitTo) * (1f - BlendOutShare);
            blendIn = take.Previous == null ? blendIn : ChainIn;
            float start = take.Previous == null ? 0f : take.Lead;
            float[] own = Enumerable.Range(0, count).Select(i => Mathf.Min(i / FrameRate, duration) * FrameRate / Dungeon.DungeonWeaponLibrary.FootagePace - take.Lead).ToArray();

            return (Array.ConvertAll(own, at => blendIn > 0f ? Mathf.SmoothStep(0f, 1f, (at + start) / blendIn) : 1f), Array.ConvertAll(own, at => Mathf.SmoothStep(0f, 1f, (at - outFrom) / (take.Last - outFrom))));
        }

        private static bool IsOneHanded(MocapFile file)
        {
            return file.motions.All(motion => motion.hands?.l?.on == null || motion.hands.l.on.Length == 0);
        }

        /// The bounce off a wall on a way of its own: back along the first attack's way, then into the rest.
        private static Sample[] BounceOnRail(MocapFile file, float duration, Take first, Sample[] swing, Haft[] way, Sample rest, Sample pelvis, out string report)
        {
            int hit = Mathf.Min(Mathf.CeilToInt(first.HitStart) + 2, swing.Length - 1), back = Mathf.Max(hit - 11, 0);
            Sample[] track = Bounce(duration, swing[hit], swing[back], rest), raw = new Sample[track.Length];
            report = string.Empty;

            // One arm is on its way in the swing already: laid onto it anew the fist slid along the haft.
            if (IsOneHanded(file))
                return track;

            Haft[] path = new Haft[track.Length];
            float[] into = new float[track.Length], outOf = new float[track.Length];

            for (int i = 0; i < track.Length; i++)
            {
                float time = Mathf.Min(i / FrameRate, duration);
                float recoil = Mathf.SmoothStep(0f, 1f, time / BounceBack);
                outOf[i] = Mathf.SmoothStep(0f, 1f, (time - BounceBack) / (duration - BounceBack));
                into[i] = 1f;
                float at = Mathf.Lerp(hit, back, recoil);
                int frame = Mathf.Min((int)at, way.Length - 2);
                raw[i] = swing[Mathf.RoundToInt(at)];
                path[i] = Haft.Lerp(Haft.Lerp(way[frame], way[frame + 1], at - frame), way[^1], outOf[i]);
            }

            return OnRail(file, path, track, raw, rest, rest, into, outOf, pelvis, false, null, -1, out report);
        }
    }
}
