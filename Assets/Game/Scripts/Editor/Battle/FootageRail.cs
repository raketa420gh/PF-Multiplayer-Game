using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Scripts.Battle;
using UnityEditor;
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
            /// The fists' places are the footage's own (fp_rail.json "grips"): they are taken as they are, the capture's are not looked at.
            public bool given;
            /// The footage frame (from the start of the clip) the hands are at on each clip frame, where a blow has its own run of speed.
            public float[] clock;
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
            /// The point of the haft in the off hand, its own space.
            public Vector3 OffPalm;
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
        /// A fist closed round the haft (MocapFile.Wrap) lets it lie this much aslant at most, for a cost of its own.
        private const float WrapLean = 20f;
        private const int WrapLeans = 5;
        private const float WrapLeanCost = 0.6f;
        /// The fist does not flick on the haft: what a step between two priced frames costs.
        private const float WrapInertia = 1.5f;
        /// A palm further than this from the haft does not hold it, metres.
        private const float WrapReach = 0.05f;
        /// What a joint past its very end costs (the clamp would turn the hand off the haft), and how far the off arm is stretched at most.
        private const float WrapOverCost = 600f;
        private const float WrapOffReach = 0.52f;
        /// The hold stays as it was over these footage frames, while the clip fades in, and takes this many longer to leave it.
        private const float WrapWait = 4f;
        private const float WrapLate = 8f;
        /// Polish: how many times the arms are gone over, the step a muscle is tried by, and what counts as one unit of cost: the
        /// palm off the haft and off its place along it (metres; the off hand is free to slide a little), the haft aslant in the fist
        /// past WrapSlant (degrees), a muscle apart from the frames around it, off the first solve and past its range.
        private const int PolishRounds = 40;
        private const float PolishStep = 0.02f;
        private const float PolishMiss = 0.003f;
        private const float PolishSlide = 0.01f;
        private const float PolishOffSlide = 0.04f;
        /// The same of both hands where the hold is still (fp_rail.json "still"): there they do not slide at all.
        private const float PolishStill = 0.004f;
        private const float WrapSlant = 25f;
        private const float PolishSlant = 8f;
        private const float PolishApart = 0.035f;
        private const float PolishStay = 0.6f;
        private const float PolishOver = 0.02f;
        private const float PolishLimit = 0.97f;
        /// A still off hand is carried into a thrust by the shoulder where its arm is too short: how much of its length the arm is
        /// stretched to, how far the muscles of LeanIn go, how much the back bends, the steps they are tried by and the clip frames they are held either side.
        private const float LeanStretch = 0.94f;
        private const float LeanMuscle = 0.9f;
        private const float LeanBend = 0.25f;
        private const int LeanSteps = 20;
        private const int LeanHold = 3;
        /// Half a finger's thickness, metres; how open a finger starts, how closed it may end and the step it closes by.
        private const float FingerHalf = 0.0085f;
        private const float FingerOpen = 0.4f;
        private const float FingerClosed = -1f;
        private const float FingerStep = 0.1f;
        private const int FingerJoints = 3;
        /// The quarter of a finger's first bone from which on it may lie on the haft (tight fists).
        private const int FingerFar = 3;
        /// How close together the fingers lie on the haft (the muscle that spreads them).
        private const float FingerSpread = -0.6f;
        /// The thumb is laid on the haft by trying its muscles by these steps: how far off the haft (metres) costs one unit,
        /// what a muscle costs for being off the middle (ThumbBent) and off the frame before (ThumbApart).
        private static readonly float[] s_thumbSteps = { 0.3f, 0.15f, 0.07f, 0.03f };
        private const int ThumbSweeps = 6;
        private const float ThumbMiss = 0.004f;
        /// Its tip (metres from the last joint) comes to the last joint of this finger of the hand, this near for nothing, this much further for a unit.
        private const float ThumbTip = 0.025f;
        private const int ThumbMeets = 2;
        private const float ThumbNear = 0.02f;
        private const float ThumbFar = 0.01f;
        private const float ThumbBent = 0.3f;
        private const float ThumbApart = 1f;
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
        private static Sample[] OnRail(MocapFile file, Haft[] way, Sample[] track, Sample[] raw, Sample start, Sample rest, float[] into, float[] outOf, Sample pelvis, bool isStill, bool isHeld, (int from, int to)? hit, int peak, out string report, bool isGiven = false)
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
            way = Meet(way, from.Haft(file.grip), to.Haft(file.grip), into, outOf, isGiven);
            way = Settle(way, holds, file.length, isStill, Enumerable.Range(0, count).Select(i => into[i] * (1f - outOf[i]) * Free(i)).ToArray(), file.Wrap > 0f ? WrapOffReach : MaxOffReach, file.SlideLimit, file.OffBehind);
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
            // A still hold is one through the whole clip as well, and so is that of the blow it goes over into; the fingers stay as they are.
            bool isWrapped = (file.Wrap > 0f || isHeld) && !isOneHanded;

            if (isWrapped)
            {
                grips = Array.ConvertAll(grips, _ => to.Grip);
                offs = Array.ConvertAll(offs, _ => to.Off);
            }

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

            if (isWrapped)
                palms = Array.ConvertAll(palms, _ => to.Palm);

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

                return (weapon, main, off, way[i].Butt + along * way[i].Right - main * Mix(from.Palm, palms[i], to.Palm), way[i].Butt + along * way[i].Left - off * (isWrapped ? to.OffPalm : rig.OffPalm),
                    Mix(from.Elbow, elbows[i], to.Elbow), Mix(from.OffElbow, offElbows[i], to.OffElbow));
            }

            void Reach(int i, Vector3 ease, Vector3 offEase, Vector3 shift, Vector3 offShift)
            {
                (_, Quaternion main, Quaternion off, Vector3 wrist, Vector3 offWrist, Vector3 elbow, Vector3 offElbow) = Aimed(i, ease, offEase);
                Vector3 shoulder = rig.GetShoulderPosition(true), offShoulder = rig.GetShoulderPosition(false);
                SolveArm(rig.Animator, bind, 1, wrist + shift, shoulder + Quaternion.AngleAxis(ease.y, wrist - shoulder) * elbow, main);
                SolveArm(rig.Animator, bind, 0, offWrist + offShift, offShoulder + Quaternion.AngleAxis(offEase.y, offWrist - offShoulder) * offElbow, off);
            }

            if (isStill)
                LeanIn(rig, bodies, i => Aimed(i, Vector3.zero, Vector3.zero).offWrist, (bind.UpperArm + bind.Forearm) * LeanStretch, pelvis);

            // The body leaves the lean of the still blow before as the weapon does.
            if (isHeld && !isStill && !isOneHanded)
                bodies = bodies.Select((body, muscle) => body.Select((value, i) => value + (start.Upper[muscle] - body[0]) * (1f - into[i])).ToArray()).ToArray();

            Ease(rig, bind, count, i => Lay(rig, Array.ConvertAll(bodies, body => body[i]), pelvis), (i, ease, offEase) =>
            {
                Reach(i, ease, offEase, Vector3.zero, Vector3.zero);
                (_, _, _, Vector3 wrist, Vector3 offWrist, _, _) = Aimed(i, ease, offEase);

                return (Vector3.Distance(wrist, rig.GetShoulderPosition(true)), Vector3.Distance(offWrist, rig.GetShoulderPosition(false)));
            }, i => into[i] * (1f - outOf[i]), eased, isWrapped);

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

                    // A wrist held back by its limit turns the palm off the haft: it is the palm that has to lie on it.
                    if (isWrapped)
                    {
                        miss = way[i].Butt + way[i].Forward * way[i].Right - hand.position - hand.rotation * Vector3.Lerp(Vector3.Lerp(from.Palm, to.Palm, into[i]), to.Palm, outOf[i]);
                        offMiss = way[i].Butt + way[i].Forward * way[i].Left - offHand.position - offHand.rotation * to.OffPalm;
                    }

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

            if (isWrapped)
            {
                // A bounce begins in the middle of the blow, not in the pose it is given to start from.
                result[0].Upper = into[0] <= 0f ? (float[])start.Upper.Clone() : result[0].Upper;
                result[^1].Upper = (float[])rest.Upper.Clone();
                Polish(rig, result, way, from, to, into, outOf, pelvis, isStill, file.Fist);

                for (int i = 0; i < count; i++)
                {
                    if (file.Wrap > 0f)
                        Wrap(rig, result[i].Upper, pelvis, new Ray(way[i].Butt, way[i].Forward), file.Wrap, file.Fist is { Length: 2 }, i > 0 ? result[i - 1].Upper : null);

                    Lay(rig, result[i].Upper, pelvis);
                    socket.SetPositionAndRotation(way[i].Butt + way[i].Forward * file.grip, Aimed(i, eased[i].main, eased[i].off).weapon);
                    result[i].Socket = socket.localPosition;
                    result[i].Grip = socket.localRotation;
                }

                if (file.Wrap > 0f)
                    EvenFingers(result, start, rest, into, outOf);
            }

            report = string.Format(CultureInfo.InvariantCulture, "rail: main fist off {0:F1} cm @{1}, off fist {2:F1} cm @{3}, muscle {4:F2} @{5} ({6}), step {7:F2} @{8} ({9})",
                worstMain.value * 100f, worstMain.at, worstOff.value * 100f, worstOff.at, worstMuscle.value, worstMuscle.at, muscleName, worstStep.value, worstStep.at, stepName);
            report += $", turned along the sight up to {way.Select((haft, i) => Vector3.Angle(haft.Forward, given[i].Forward)).Max():F0} deg, fists {way.Min(haft => haft.Right):F2}-{way.Max(haft => haft.Right):F2} / {way.Min(haft => haft.Left):F2}-{way.Max(haft => haft.Left):F2}";

            return Continuous(result);
        }

        /// Finds for each arm the smoothest way through the motion on which its joints stay inside their ranges: every roll of the
        /// fist with every swing of the elbow is priced on every frame, the cheapest path is taken and evened out. It is held to
        /// nothing at the ends, which are given poses (weight 0).
        private static void Ease(BattlePoseRig rig, Bind bind, int count, Action<int> lay, Func<int, Vector3, Vector3, (float main, float off)> reach, Func<int, float> weight, (Vector3 main, Vector3 off)[] eases, bool isWrapped = false)
        {
            int leans = isWrapped ? WrapLeans : EaseLeans;
            float leanStep = isWrapped ? WrapLean : EaseLean;
            Vector3[] states = (from roll in Enumerable.Range(0, EaseRolls) from swing in Enumerable.Range(0, EaseSwings) from lean in Enumerable.Range(0, leans)
                select new Vector3((roll - EaseRolls / 2) * EaseRoll, (swing - EaseSwings / 2) * EaseSwing, (lean - leans / 2) * leanStep)).ToArray();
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
                        float over = Mathf.Max(0f, (side == 0 ? main : off) - length) * 20f, anchor = EaseAnchor * Mathf.Pow(1f - weight(frame), isWrapped ? 1f : 2f);
                        float cost = over * over + states[s].sqrMagnitude / 3600f * (0.4f + anchor) + (isWrapped ? Square(states[s].z / WrapLean) * WrapLeanCost : 0f);

                        foreach (int muscle in s_armMuscles[side])
                        {
                            float past = Mathf.Max(0f, Mathf.Abs(muscles[muscle]) - EaseLimit);
                            cost += past * past * 60f + muscles[muscle] * muscles[muscle] * 0.4f + (isWrapped ? Square(Mathf.Max(0f, Mathf.Abs(muscles[muscle]) - 1f)) * WrapOverCost : 0f);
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

                    return (Square(step.x / EaseRoll) + Square(step.y / EaseSwing) + Square(step.z / leanStep)) * (isWrapped ? WrapInertia : 0.4f);
                });
                Vector3[] way = Bell(Enumerable.Range(0, count).Select(i => Vector3.Lerp(states[path[i / EaseStride]], states[path[i / EaseStride + 1]], i % EaseStride / (float)EaseStride)).ToArray(), HoldBell);

                for (int i = 0; i < count; i++)
                    eases[i] = side == 0 ? (way[i], Vector3.zero) : (eases[i].main, way[i]);
            }
        }

        /// Closes the fingers of both hands round the haft: joint by joint from the knuckle on, each until its bone lies on it.
        /// Tight: the fingers close together, the thumb laid over them. `before`: the muscles of the frame before, the thumbs stay near them.
        private static void Wrap(BattlePoseRig rig, float[] muscles, Sample pelvis, Ray haft, float radius, bool isTight, float[] before)
        {
            const int fingers = 10;
            int first = BattleAnimationBuilder.BodyMuscleCount;
            Transform Bone(int finger, int joint) => rig.Animator.GetBoneTransform(HumanBodyBones.LeftThumbProximal + finger * FingerJoints + joint);
            // Of a finger's four muscles the second spreads it.
            int Muscle(int finger, int joint) => first + finger * 4 + (joint == 0 ? 0 : joint + 1);

            float Gap(int finger, int joint)
            {
                Vector3 from = Bone(finger, joint).position;
                Vector3 to = joint < FingerJoints - 1 ? Bone(finger, joint + 1).position : from + (from - Bone(finger, joint - 1).position).normalized * 0.018f;
                float least = float.MaxValue;

                // The haft may lie right by the knuckle: what counts is the far part of the bone, or the finger would stay out straight.
                for (int i = !isTight ? 1 : joint == 0 ? FingerFar : 2; i <= 4; i++)
                    least = Mathf.Min(least, Vector3.Cross(Vector3.Lerp(from, to, i * 0.25f) - haft.origin, haft.direction).magnitude);

                return least - radius - FingerHalf;
            }

            for (int finger = 0; finger < fingers; finger++)
            {
                for (int joint = 0; joint < FingerJoints; joint++)
                    muscles[Muscle(finger, joint)] = FingerOpen;

                if (isTight && finger % (fingers / 2) != 0)
                    muscles[first + finger * 4 + 1] = FingerSpread;
            }

            for (int joint = 0; joint < FingerJoints; joint++)
            {
                bool[] isClosed = new bool[fingers];
                float[] gaps = new float[fingers];
                Lay(rig, muscles, pelvis);

                for (int finger = 0; finger < fingers; finger++)
                    gaps[finger] = Gap(finger, joint);

                for (float value = FingerOpen - FingerStep; value > FingerClosed - 1e-3f && isClosed.Contains(false); value -= FingerStep)
                {
                    for (int finger = 0; finger < fingers; finger++)
                        muscles[Muscle(finger, joint)] = isClosed[finger] ? muscles[Muscle(finger, joint)] : value;

                    Lay(rig, muscles, pelvis);

                    for (int finger = 0; finger < fingers; finger++)
                    {
                        if (isClosed[finger])
                            continue;

                        float gap = Gap(finger, joint);
                        // On the haft, or already on it and pressed further in: it stays where it touched.
                        isClosed[finger] = gap <= 0f && gap < gaps[finger];

                        if (isClosed[finger])
                            muscles[Muscle(finger, joint)] = value + FingerStep * (gaps[finger] <= 0f ? 1f : Mathf.InverseLerp(0f, gaps[finger] - gap, -gap));

                        gaps[finger] = gap;
                    }
                }
            }

            if (!isTight)
                return;

            int[] thumbs = { 0, fingers / 2 };

            float Cost(int thumb)
            {
                float cost = 0f;

                for (int joint = 1; joint < FingerJoints; joint++)
                    cost += Square(Gap(thumb, joint) / ThumbMiss);

                Vector3 tip = Bone(thumb, 2).position + (Bone(thumb, 2).position - Bone(thumb, 1).position).normalized * ThumbTip;
                cost += Square(Mathf.Max(0f, Vector3.Distance(tip, Bone(thumb + ThumbMeets, 2).position) - ThumbNear) / ThumbFar);

                for (int k = 0; k < 4; k++)
                {
                    int muscle = first + thumb * 4 + k;
                    cost += Square(muscles[muscle] * ThumbBent) + (before != null ? Square((muscles[muscle] - before[muscle]) / ThumbApart) : 0f);
                }

                return cost;
            }

            foreach (int thumb in thumbs)
            {
                for (int k = 0; k < 4; k++)
                    muscles[first + thumb * 4 + k] = before != null ? before[first + thumb * 4 + k] : muscles[first + thumb * 4 + k];
            }

            Lay(rig, muscles, pelvis);
            float[] least = Array.ConvertAll(thumbs, Cost);

            foreach (float step in s_thumbSteps)
            {
                for (int sweep = 0; sweep < ThumbSweeps; sweep++)
                {
                    bool isBetter = false;

                    for (int k = 0; k < 8; k++)
                    {
                        float[] kept = Array.ConvertAll(thumbs, thumb => muscles[first + thumb * 4 + k / 2]);

                        for (int side = 0; side < 2; side++)
                            muscles[first + thumbs[side] * 4 + k / 2] = Mathf.Clamp(kept[side] + (k % 2 == 0 ? step : -step), -1f, 1f);

                        Lay(rig, muscles, pelvis);

                        for (int side = 0; side < 2; side++)
                        {
                            float cost = Cost(thumbs[side]);
                            bool isLess = cost < least[side] - 1e-4f;
                            least[side] = isLess ? cost : least[side];
                            isBetter |= isLess;
                            muscles[first + thumbs[side] * 4 + k / 2] = isLess ? muscles[first + thumbs[side] * 4 + k / 2] : kept[side];
                        }
                    }

                    if (!isBetter)
                        break;
                }
            }
        }

        /// Turns and bends the chest and brings the off shoulder forward on the frames where its arm would not reach its place on the haft.
        private static void LeanIn(BattlePoseRig rig, float[][] bodies, Func<int, Vector3> wrist, float reach, Sample pelvis)
        {
            int[] muscles = Array.ConvertAll(new[] { "Left Shoulder Front-Back", "Chest Twist Left-Right", "UpperChest Twist Left-Right", "Spine Front-Back", "Chest Front-Back" }, name => Array.IndexOf(HumanTrait.MuscleName, name));
            int count = bodies[0].Length;

            float Gap(int i, float[] by)
            {
                float[] pose = Array.ConvertAll(bodies, body => body[i]);

                for (int k = 0; k < muscles.Length; k++)
                    pose[muscles[k]] = Mathf.Clamp(pose[muscles[k]] + by[k], -LeanMuscle, LeanMuscle);

                Lay(rig, pose, pelvis);

                return Vector3.Distance(wrist(i), rig.GetShoulderPosition(false)) - reach;
            }

            int far = Enumerable.Range(0, count).OrderByDescending(i => Gap(i, new float[muscles.Length])).First();
            float[] way = muscles.Select((_, k) => Mathf.Sign(Gap(far, muscles.Select((_, n) => n == k ? -PolishStep : 0f).ToArray()) - Gap(far, new float[muscles.Length])) * (HumanTrait.MuscleName[muscles[k]].Contains("Twist") || k == 0 ? 1f : LeanBend)).ToArray();
            float[] shares = Enumerable.Range(0, count).Select(i => Enumerable.Range(0, LeanSteps).Select(step => step / (float)LeanSteps).Append(1f)
                .First(share => share >= 1f || Gap(i, Array.ConvertAll(way, sign => sign * share)) <= 0f)).ToArray();
            shares = Bell(shares.Select((_, i) => shares.Skip(i - LeanHold).Take(Mathf.Min(i, LeanHold) + LeanHold + 1).Max()).ToArray(), HoldBell);

            for (int i = 0; i < count; i++)
            {
                for (int k = 0; k < muscles.Length; k++)
                    bodies[muscles[k]][i] = Mathf.Clamp(bodies[muscles[k]][i] + way[k] * shares[i], -LeanMuscle, LeanMuscle);
            }
        }

        /// Goes over the arms muscle by muscle until both palms lie on the haft, it lies across the fists and nothing jumps from frame
        /// to frame: the solve frame by frame loses the palm wherever a joint comes to its end. The first and the last frame are given.
        private static void Polish(BattlePoseRig rig, Sample[] track, Haft[] way, Hold from, Hold to, float[] into, float[] outOf, Sample pelvis, bool isStill, float[] fist)
        {
            (float free, float unit) slant = fist is { Length: 2 } ? (fist[0], fist[1]) : (WrapSlant, PolishSlant);
            Transform[] hands = { rig.Animator.GetBoneTransform(HumanBodyBones.RightHand), rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand) };
            int[][] arms = Array.ConvertAll(new[] { "Right", "Left" }, side => Enumerable.Range(0, BattleAnimationBuilder.BodyMuscleCount).Where(muscle => IsArm(muscle) && HumanTrait.MuscleName[muscle].StartsWith(side)).ToArray());
            int size = arms[0].Length;
            const int misses = 4;
            float[][] first = Array.ConvertAll(track, sample => (float[])sample.Upper.Clone());

            // What is off on a hand: across the haft, along it, and the slant.
            void Read(int side, int i, float[] values)
            {
                Vector3 Held(Vector3 a, Vector3 b) => Vector3.Lerp(Vector3.Lerp(a, b, into[i]), b, outOf[i]);
                Vector3 along = way[i].Forward, side1 = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.forward).normalized, side2 = Vector3.Cross(along, side1);
                Vector3 palm = side == 0 ? Held(from.Palm, to.Palm) : Held(from.OffPalm, to.OffPalm), axis = side == 0 ? to.Grip * Vector3.forward : Quaternion.Inverse(to.Off) * Vector3.forward;
                Vector3 miss = hands[side].position + hands[side].rotation * palm - way[i].Butt - along * (side == 0 ? way[i].Right : way[i].Left);
                values[0] = Vector3.Dot(miss, side1) / PolishMiss;
                values[1] = Vector3.Dot(miss, side2) / PolishMiss;
                values[2] = Vector3.Dot(miss, along) / (isStill ? PolishStill : side == 0 ? PolishSlide : PolishOffSlide);
                values[3] = Mathf.Max(0f, Vector3.Angle(hands[side].rotation * axis, along) - slant.free) / slant.unit;
            }

            float[][] at = { new float[misses], new float[misses] };
            float[][,] slopes = { new float[misses, size], new float[misses, size] };
            float[] tried = new float[misses];

            for (int round = 0; round < PolishRounds; round++)
            {
                for (int n = 1; n < track.Length - 1; n++)
                {
                    int i = round % 2 == 0 ? n : track.Length - 1 - n;
                    float[] muscles = (float[])track[i].Upper.Clone();
                    Lay(rig, muscles, pelvis);

                    for (int side = 0; side < 2; side++)
                        Read(side, i, at[side]);

                    // The arms do not touch each other: both are tried at once.
                    for (int k = 0; k < size; k++)
                    {
                        for (int side = 0; side < 2; side++)
                            muscles[arms[side][k]] += PolishStep;

                        Lay(rig, muscles, pelvis);

                        for (int side = 0; side < 2; side++)
                        {
                            Read(side, i, tried);
                            muscles[arms[side][k]] -= PolishStep;

                            for (int m = 0; m < misses; m++)
                                slopes[side][m, k] = (tried[m] - at[side][m]) / PolishStep;
                        }
                    }

                    for (int side = 0; side < 2; side++)
                    {
                        float[,] normal = new float[size, size];
                        float[] pull = new float[size];

                        for (int k = 0; k < size; k++)
                        {
                            int muscle = arms[side][k];
                            float value = track[i].Upper[muscle], even = (track[i - 1].Upper[muscle] + track[i + 1].Upper[muscle]) * 0.5f;
                            float apart = 1f / Square(PolishApart), stay = 1f / Square(PolishStay), over = Mathf.Abs(value) > PolishLimit ? 1f / Square(PolishOver) : 0f;
                            normal[k, k] = apart + stay + over;
                            pull[k] = (even - value) * apart + (first[i][muscle] - value) * stay + (Mathf.Clamp(value, -PolishLimit, PolishLimit) - value) * over;

                            for (int m = 0; m < misses; m++)
                            {
                                pull[k] -= slopes[side][m, k] * at[side][m];

                                for (int j = 0; j < size; j++)
                                    normal[k, j] += slopes[side][m, k] * slopes[side][m, j];
                            }
                        }

                        float[] step = Solved(normal, pull);

                        for (int k = 0; k < size; k++)
                            track[i].Upper[arms[side][k]] = Mathf.Clamp(track[i].Upper[arms[side][k]] + Mathf.Clamp(step[k], -0.15f, 0.15f), -1f, 1f);
                    }
                }
            }
        }

        /// Solves a small symmetric positive system in place.
        private static float[] Solved(float[,] matrix, float[] right)
        {
            int size = right.Length;

            for (int k = 0; k < size; k++)
            {
                for (int row = k + 1; row < size; row++)
                {
                    float share = matrix[row, k] / matrix[k, k];
                    right[row] -= right[k] * share;

                    for (int column = k; column < size; column++)
                        matrix[row, column] -= matrix[k, column] * share;
                }
            }

            for (int k = size - 1; k >= 0; k--)
            {
                for (int column = k + 1; column < size; column++)
                    right[k] -= matrix[k, column] * right[column];

                right[k] /= matrix[k, k];
            }

            return right;
        }

        /// The fingers of the keyed clips of the weapon closed round its haft too: what the attacks set off from and come back into.
        private static void WrapClips(string prefix, float radius, bool isTight, string socketPath, Sample pelvis)
        {
            using BattlePoseRig rig = new BattlePoseRig();
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
            HumanBodyBones[] hands = { HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
            HumanBodyBones[] knuckles = { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal };

            foreach (string suffix in new[] { FighterAnimComponent.IdleSuffix, FighterAnimComponent.EquipSuffix, FighterAnimComponent.BlockSuffix, FighterAnimComponent.BlockImpactSuffix, FighterAnimComponent.BlockLowerSuffix })
            {
                AnimationClip clip = Clip(prefix + suffix);

                if (clip == null)
                    continue;

                int count = Mathf.RoundToInt(clip.length * FrameRate) + 1;
                float[][] track = new float[count][];
                float[] before = null;

                for (int i = 0; i < count; i++)
                {
                    Sample sample = Read(clip, Mathf.Min(i / FrameRate, clip.length), socketPath);
                    Lay(rig, sample.Upper, pelvis);
                    socket.SetLocalPositionAndRotation(sample.Socket, sample.Grip);
                    Ray haft = new Ray(socket.position, socket.forward);
                    float[] own = (float[])sample.Upper.Clone();
                    bool[] isHeld = hands.Select((hand, side) => Vector3.Cross(Vector3.Lerp(rig.Animator.GetBoneTransform(hand).position, rig.Animator.GetBoneTransform(knuckles[side]).position, 0.8f) - haft.origin, haft.direction).magnitude < WrapReach).ToArray();
                    Wrap(rig, sample.Upper, pelvis, haft, radius, isTight, before);
                    before = sample.Upper;
                    int first = BattleAnimationBuilder.BodyMuscleCount, half = (HumanTrait.MuscleCount - first) / 2;
                    track[i] = Enumerable.Range(first, half * 2).Select(muscle => isHeld[(muscle - first) / half] ? sample.Upper[muscle] : own[muscle]).ToArray();
                }

                for (int m = 0; m < track[0].Length; m++)
                {
                    float[] even = Bell(Array.ConvertAll(track, values => values[m]), 1f);
                    AnimationCurve curve = new AnimationCurve(even.Select((value, i) => new Keyframe(Mathf.Min(i / FrameRate, clip.length), value)).ToArray());

                    for (int i = 0; i < curve.length; i++)
                        curve.SmoothTangents(i, 0f);

                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), MuscleProperty(BattleAnimationBuilder.BodyMuscleCount + m)), curve);
                }

                EditorUtility.SetDirty(clip);
            }
        }

        /// The closed fingers evened over the frames and led out of the pose the clip starts from and into the rest.
        private static void EvenFingers(Sample[] track, Sample start, Sample rest, float[] into, float[] outOf)
        {
            for (int muscle = BattleAnimationBuilder.BodyMuscleCount; muscle < HumanTrait.MuscleCount; muscle++)
            {
                float[] even = Bell(Array.ConvertAll(track, sample => sample.Upper[muscle]), BodyBell);

                for (int i = 0; i < track.Length; i++)
                    track[i].Upper[muscle] = Mathf.Lerp(Mathf.Lerp(start.Upper[muscle], even[i], into[i]), rest.Upper[muscle], outOf[i]);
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

            Transform off = rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Vector3 offFist = off.TransformPoint(rig.OffPalm), haft = socket.position + Vector3.Project(offFist - socket.position, socket.forward);

            return new Hold
            {
                OffPalm = Quaternion.Inverse(off.rotation) * (haft - off.position),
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
        private static Haft[] Meet(Haft[] way, Haft start, Haft end, float[] into, float[] outOf, bool isGiven)
        {
            Vector3 shift = start.Butt - way[0].Butt, last = end.Butt - way[^1].Butt;
            Quaternion turn = Quaternion.FromToRotation(way[0].Forward, start.Forward), lastTurn = Quaternion.FromToRotation(way[^1].Forward, end.Forward);

            return way.Select((haft, i) =>
            {
                Vector3 butt = haft.Butt + shift * (1f - into[i]) + last * outOf[i];
                Vector3 forward = Quaternion.Slerp(Quaternion.identity, turn, 1f - into[i]) * Quaternion.Slerp(Quaternion.identity, lastTurn, outOf[i]) * haft.Forward;

                // Places of its own only meet those of the poses at its ends.
                float Place(float own, float first, float final, float from, float to) => isGiven ? own + (from - first) * (1f - into[i]) + (to - final) * outOf[i] : Mathf.Lerp(from, to, outOf[i]);

                return new Haft(butt, butt + forward, Place(haft.Right, way[0].Right, way[^1].Right, start.Right, end.Right), Place(haft.Left, way[0].Left, way[^1].Left, start.Left, end.Left));
            }).ToArray();
        }

        /// The way brought to the arms of the model. The player sees on which line the haft lies and where its tip is, not how
        /// steeply it goes away from the eye: it is turned about its tip along the line of sight to pass by the captured fist, and
        /// the fists take the places on it nearest to where the capture has them.
        private static Haft[] Settle(Haft[] way, Hold[] holds, float length, bool isStill, float[] weights, float reach, float maxSlide, float offBehind)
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
                rights[i] = Mathf.Clamp(Vector3.Dot(holds[i].Fist - haft.Butt, haft.Forward), MinSlide, maxSlide);
                float left = Vector3.Dot(holds[i].OffFist - haft.Butt, haft.Forward);
                lefts[i] = Mathf.Max(order > 0 ? Mathf.Max(left, rights[i] + MinSpread) : order < 0 ? Mathf.Min(left, rights[i] - MinUnder) : left, MinSlide);
                // Not further than the off arm goes.
                Vector3 off = haft.Butt - holds[i].OffShoulder;
                float along = -Vector3.Dot(off, haft.Forward), aside = (off + haft.Forward * along).magnitude;
                lefts[i] = Mathf.Min(lefts[i], along + Mathf.Sqrt(Mathf.Max(0f, reach * reach - aside * aside)));
                // Nor, slid past the main one, so near its shoulder that the elbow has nowhere to go.
                float near = Mathf.Sqrt(Mathf.Max(0f, MinOffReach * MinOffReach - aside * aside));
                lefts[i] = order == 0 && lefts[i] > rights[i] && lefts[i] > along - near && lefts[i] < along + near ? Mathf.Max(along - near, MinSlide) : lefts[i];
                // Nor further behind its shoulder than the arm bends back: there it stays nearer to the main one.
                float behind = holds[i].OffShoulder.z - offBehind, fist = haft.Butt.z + haft.Forward.z * lefts[i];
                lefts[i] = offBehind > 0f && fist < behind && haft.Forward.z < -0.3f && lefts[i] > rights[i] ? Mathf.Max((behind - haft.Butt.z) / haft.Forward.z, rights[i] + MinSpread) : lefts[i];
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

        private static Quaternion[] Bell(Quaternion[] values, float sigma = HoldBell)
        {
            Vector4[] near = Array.ConvertAll(values, q => new Vector4(q.x, q.y, q.z, q.w));

            for (int i = 1; i < near.Length; i++)
                near[i] = Vector4.Dot(near[i], near[i - 1]) < 0f ? -near[i] : near[i];

            float[][] axes = Enumerable.Range(0, 4).Select(axis => Bell(Array.ConvertAll(near, value => value[axis]), sigma)).ToArray();

            return Enumerable.Range(0, values.Length).Select(i => new Quaternion(axes[0][i], axes[1][i], axes[2][i], axes[3][i]).normalized).ToArray();
        }

        /// The blends of a clip (Track): how far it has left the pose it starts from and how far it is back in the rest.
        private static (float[] into, float[] outOf) Blends(Take take, int count, float duration, bool isWrapped)
        {
            float blendIn = Mathf.Min(BlendIn, take.HitFrom * BlendInShare), outFrom = take.HitTo + (take.Last - take.HitTo) * (1f - BlendOutShare);
            blendIn = take.Previous == null ? blendIn : ChainIn;
            float start = (take.Previous == null ? 0f : take.Lead) - (isWrapped ? WrapWait : 0f);
            blendIn += isWrapped ? WrapLate : 0f;
            float[] own = Enumerable.Range(0, count).Select(i => Mathf.Min(i / FrameRate, duration) * FrameRate / Dungeon.DungeonWeaponLibrary.FootagePace - take.Lead).ToArray();

            return (Array.ConvertAll(own, at => blendIn > 0f ? Mathf.SmoothStep(0f, 1f, (at + start) / blendIn) : 1f), Array.ConvertAll(own, at => Mathf.SmoothStep(0f, 1f, (at - outFrom) / (take.Last - outFrom))));
        }

        private static bool IsOneHanded(MocapFile file)
        {
            return file.motions.All(motion => motion.hands?.l?.on == null || motion.hands.l.on.Length == 0);
        }

        /// The bounce off a wall on a way of its own: back along the first attack's way, then into the rest.
        private static Sample[] BounceOnRail(MocapFile file, float duration, Take first, Sample[] swing, Haft[] way, Sample rest, Sample pelvis, bool isStill, out string report)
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

            return OnRail(file, path, track, raw, rest, rest, into, outOf, pelvis, isStill, isStill, null, -1, out report);
        }
    }
}
