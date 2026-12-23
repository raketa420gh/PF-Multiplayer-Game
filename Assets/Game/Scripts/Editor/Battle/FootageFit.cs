using System;
using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// One arm brought to where its hand has to be by its muscles themselves, inside their ranges: from the pose of the frame
    /// before, by least squares. A joint near its limit gives way to the others, so the arm does not flip over to the far end of
    /// a range the way an arm solved by its bones and clamped afterwards does.
    internal static partial class FootageMocap
    {
        private const int FitPasses = 8;
        /// The change of a muscle its effect is measured by, and the largest it may make in one pass.
        private const float FitProbe = 0.004f;
        private const float FitStride = 0.25f;
        /// Past this share of a range a muscle is pushed back, by this much.
        private const float FitLimit = 0.88f;
        private const float FitPush = 12f;
        private const float FitDamping = 0.02f;
        /// What makes the cost of one: metres of the fist, radians of the haft's slant in it and of its turn about the haft.
        private const float FistMiss = 0.004f;
        private const float SlantMiss = 0.12f;
        private const float EdgeMiss = 0.35f;
        /// Clip frames over which the edge takes the say from the fist and gives it back.
        private const float EdgeFade = 12f;
        /// Clip frames the turn of the weapon about its haft is evened over.
        private const float TurnBell = 3f;
        /// The pull to the captured arm and to the frame before, per muscle range.
        private const float FitAnchor = 0.7f;
        private const float FitPrevious = 1.5f;
        private const float FitEnds = 60f;
        /// Clip frames the solved arm is evened over before it is brought back onto the weapon.
        private const float FitBell = 1.5f;
        private const float FitEven = 6f;
        /// What a jump of one muscle range costs where the runs from both ends meet.
        private const float JoinPrice = 400f;

        private static int[] ArmMuscles(string side)
        {
            return Enumerable.Range(0, BattleAnimationBuilder.BodyMuscleCount).Where(muscle => HumanTrait.MuscleName[muscle].StartsWith(side) && (IsArm(muscle) || HumanTrait.MuscleName[muscle].Contains(" Shoulder "))).ToArray();
        }

        /// `target` adds what is still wrong with the pose on the rig, each in units of its own tolerance; `anchors` are the
        /// poses the muscles are drawn to and how strongly.
        private static float[] Fit(BattlePoseRig rig, Sample pelvis, int[] arm, float[] pose, Action<List<float>> target, params (float[] pose, float weight)[] anchors)
        {
            pose = (float[])pose.Clone();
            int size = arm.Length;

            foreach (int muscle in arm)
                pose[muscle] = Mathf.Clamp(pose[muscle], -1f, 1f);

            List<float> Misses()
            {
                Lay(rig, pose, pelvis);
                List<float> misses = new();
                target(misses);

                foreach (int muscle in arm)
                    misses.Add(Mathf.Sign(pose[muscle]) * Mathf.Max(0f, Mathf.Abs(pose[muscle]) - FitLimit) * FitPush);

                foreach ((float[] anchor, float weight) in anchors)
                {
                    foreach (int muscle in arm)
                        misses.Add((pose[muscle] - anchor[muscle]) * weight);
                }

                return misses;
            }

            for (int pass = 0; pass < FitPasses; pass++)
            {
                List<float> now = Misses();
                float[][] slopes = new float[size][];

                for (int m = 0; m < size; m++)
                {
                    float value = pose[arm[m]];
                    pose[arm[m]] = value + FitProbe;
                    slopes[m] = Misses().Select((miss, k) => (miss - now[k]) / FitProbe).ToArray();
                    pose[arm[m]] = value;
                }

                double[,] system = new double[size, size + 1];

                for (int a = 0; a < size; a++)
                {
                    for (int b = 0; b < size; b++)
                    {
                        for (int k = 0; k < now.Count; k++)
                            system[a, b] += slopes[a][k] * (double)slopes[b][k];
                    }

                    system[a, a] += FitDamping;

                    for (int k = 0; k < now.Count; k++)
                        system[a, size] -= slopes[a][k] * (double)now[k];
                }

                float[] step = Solve(system, size);
                float largest = step.Max(Mathf.Abs), share = largest > FitStride ? FitStride / largest : 1f;

                for (int m = 0; m < size; m++)
                    pose[arm[m]] = Mathf.Clamp(pose[arm[m]] + step[m] * share, -1f, 1f);

                if (largest < 1e-3f)
                    break;
            }

            Lay(rig, pose, pelvis);

            return pose;
        }

        /// A symmetric positive system by elimination; the right side is the last column.
        private static float[] Solve(double[,] system, int size)
        {
            for (int row = 0; row < size; row++)
            {
                for (int below = row + 1; below < size; below++)
                {
                    double factor = system[below, row] / system[row, row];

                    for (int column = row; column <= size; column++)
                        system[below, column] -= factor * system[row, column];
                }
            }

            float[] found = new float[size];

            for (int row = size - 1; row >= 0; row--)
            {
                double value = system[row, size];

                for (int column = row + 1; column < size; column++)
                    value -= system[row, column] * found[column];

                found[row] = (float)(value / system[row, row]);
            }

            return found;
        }

        /// An arm through a whole clip: fitted frame by frame, evened out, and fitted again close to the even motion.
        private static float[][] FitTrack(BattlePoseRig rig, Sample pelvis, int[] arm, float[][] track, Action<int, List<float>> target, Func<int, float> anchor)
        {
            int count = track.Length;

            float[][] Run(bool isBack)
            {
                float[][] run = new float[count][];

                for (int k = 0; k < count; k++)
                {
                    int i = isBack ? count - 1 - k : k, before = isBack ? i + 1 : i - 1;
                    float[] seed = (float[])track[i].Clone();

                    foreach (int muscle in arm)
                        seed[muscle] = k > 0 ? run[before][muscle] : seed[muscle];

                    run[i] = Fit(rig, pelvis, arm, seed, misses => target(i, misses), (track[i], anchor(i)), (seed, k > 0 ? FitPrevious : 0f));
                }

                return run;
            }

            float Price(int i, float[] pose)
            {
                List<float> misses = new();
                Lay(rig, pose, pelvis);
                target(i, misses);

                return misses.Sum(miss => miss * miss) + arm.Sum(muscle => Square((pose[muscle] - track[i][muscle]) * anchor(i)));
            }

            // From both ends, each keeping to the way its own end has the arm; one takes over from the other where that costs least.
            float[][] ahead = Run(false), behind = Run(true), found = new float[count][];
            float[] left = Enumerable.Range(0, count).Select(i => Price(i, ahead[i])).ToArray(), right = Enumerable.Range(0, count).Select(i => Price(i, behind[i])).ToArray();
            float Joint(int at) => left.Take(at).Sum() + right.Skip(at).Sum() + (at > 0 && at < count ? arm.Sum(muscle => Square(ahead[at - 1][muscle] - behind[at][muscle])) * JoinPrice : 0f);
            int join = Enumerable.Range(0, count + 1).OrderBy(Joint).First();

            for (int i = 0; i < count; i++)
                found[i] = i < join ? ahead[i] : behind[i];

            float[][] even = Array.ConvertAll(found, pose => (float[])pose.Clone());

            foreach (int muscle in arm)
            {
                float[] values = Bell(Array.ConvertAll(found, pose => pose[muscle]), FitBell);

                for (int i = 0; i < count; i++)
                    even[i][muscle] = values[i];
            }

            for (int i = 0; i < count; i++)
            {
                int frame = i;
                found[i] = Fit(rig, pelvis, arm, even[i], misses => target(frame, misses), (track[i], anchor(i)), (even[i], FitEven));
            }

            return found;
        }

        /// The one hand of a one-handed weapon on the way of its haft. The fist is on its place and the haft lies in it as the
        /// capture has it. The weapon turns about its haft with the fist; while the blow lands an edge or a face of a head leads it,
        /// and the fist follows (`led`, given a `hit`).
        private static Sample[] FitMain(BattlePoseRig rig, MocapFile file, Haft[] way, Vector3[] ups, float[] led, (int from, int to)? hit, Sample[] track, float[][] bodies, Quaternion[] grips, Vector3[] palms, Func<int, float> weight, Func<int, float> free, Sample pelvis, out string report)
        {
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand], hand = rig.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            float[][] poses = Enumerable.Range(0, way.Length).Select(i => Array.ConvertAll(bodies, body => body[i])).ToArray();

            Vector3 Miss(int i) => way[i].Butt + way[i].Forward * way[i].Right - hand.position - hand.rotation * palms[i];

            // How far the edge has the say: whole while the blow lands, none a little before and after.
            float Edge(int i) => hit == null ? 0f : Mathf.SmoothStep(1f, 0f, (Mathf.Max(hit.Value.from - i, i - hit.Value.to) - LeadMargin) / EdgeFade);
            Vector3 Led(int i) => Quaternion.AngleAxis(led[i], way[i].Forward) * ups[i];

            void Target(int i, List<float> misses)
            {
                void Add(Vector3 miss, float unit)
                {
                    for (int axis = 0; axis < 3; axis++)
                        misses.Add(miss[axis] / unit);
                }

                Quaternion held = hand.rotation * grips[i];
                Add(Miss(i), FistMiss);
                Add(held * Vector3.forward - way[i].Forward, SlantMiss);

                if (Edge(i) > 0f)
                    Add((held * Vector3.up - Led(i)) * Edge(i), EdgeMiss);
            }

            float[][] fitted = FitTrack(rig, pelvis, ArmMuscles("Right"), poses, Target, i => FitAnchor + FitEnds * Square(1f - weight(i)));
            Sample[] result = (Sample[])track.Clone();
            Quaternion Held(int i)
            {
                Lay(rig, fitted[i], pelvis);

                return hand.rotation * grips[i];
            }

            float Turn(int i, Quaternion held) => Vector3.SignedAngle(ups[i], Quaternion.FromToRotation(held * Vector3.forward, way[i].Forward) * held * Vector3.up, way[i].Forward);

            // The turn of the fist about the haft; a flick of the wrist does not spin the weapon, the haft gives in the palm.
            float[] fists = Followed(Enumerable.Range(0, way.Length).Select(i => Turn(i, Held(i))).ToArray());
            float[] turns = Bell(fists, TurnBell).Select((angle, i) => Mathf.Lerp(fists[i], angle, Mathf.Min(i, way.Length - 1 - i) / 4f)).ToArray();
            (float value, int at) off = default, slant = default, edge = default, step = default;
            string name = "";

            for (int i = 0; i < way.Length; i++)
            {
                Quaternion held = Held(i);
                float turn = turns[i] + (Edge(i) > 0f ? Mathf.DeltaAngle(turns[i], led[i]) * Edge(i) : 0f);
                Quaternion weapon = Quaternion.AngleAxis(turn, way[i].Forward) * Quaternion.LookRotation(way[i].Forward, ups[i]);
                off = Miss(i).magnitude > off.value ? (Miss(i).magnitude, i) : off;
                slant = Vector3.Angle(held * Vector3.forward, way[i].Forward) > slant.value ? (Vector3.Angle(held * Vector3.forward, way[i].Forward), i) : slant;
                edge = Vector3.Angle(held * Vector3.up, weapon * Vector3.up) > edge.value ? (Vector3.Angle(held * Vector3.up, weapon * Vector3.up), i) : edge;
                // Where the arm falls short the weapon stays in the fist, but for the peak.
                socket.SetPositionAndRotation(way[i].Butt + way[i].Forward * file.grip - Miss(i) * free(i), weapon);
                result[i].Upper = fitted[i];
                result[i].Socket = socket.localPosition;
                result[i].Grip = socket.localRotation;

                for (int m = 0; i > 0 && m < BattleAnimationBuilder.BodyMuscleCount; m++)
                {
                    float change = Mathf.Abs(fitted[i][m] - fitted[i - 1][m]);

                    if (change <= step.value)
                        continue;

                    step = (change, i);
                    name = HumanTrait.MuscleName[m];
                }
            }

            report = FormattableString.Invariant($"rail: fist off {off.value * 100f:F1} cm @{off.at}, slanted {slant.value:F0} deg @{slant.at}, turned in the fist {edge.value:F0} deg @{edge.at}, step {step.value:F2} @{step.at} ({name})");

            return Continuous(result);
        }
    }
}
