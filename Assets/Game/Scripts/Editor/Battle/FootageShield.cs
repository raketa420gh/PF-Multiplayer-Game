using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Dungeon;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The shield arm of a one-handed weapon's swings. Nothing is captured for it: the shield goes a little down from where it
    /// rests, stays there while the weapon works and comes back up. It is kept before the body in the model's space, so a turn
    /// of the chest does not swing it behind the back.
    internal static partial class FootageMocap
    {
        /// How far the hand goes down, aside and back from its rest, metres, and how far the board's top tips ahead, degrees.
        private static readonly Vector3 s_shieldDrop = new(-0.03f, -0.13f, -0.04f);
        private const float ShieldTip = 10f;
        /// The share of the chest's turn from the rest the shield goes along with.
        private const float ShieldFollow = 0.45f;
        /// Clip frames the shield takes to go down.
        private const float ShieldDown = 14f;
        /// The recovery's shares between which it comes back up.
        private const float ShieldUpFrom = 0.4f;
        private const float ShieldUpTo = 0.95f;
        /// Metres and radians the hand may miss by at the cost of one, and the pull to how the arm is at rest.
        private const float ShieldMiss = 0.02f;
        private const float ShieldTurn = 0.15f;
        private const float ShieldAnchor = 0.6f;

        private static readonly string[] s_shieldArm = { "Left Shoulder", "Left Arm", "Left Forearm", "Left Hand", "Left Thumb", "Left Index", "Left Middle", "Left Ring", "Left Little" };

        /// Lays the shield arm of every weapon-and-shield pair into its swings, riposte and deflect. Run last: the clips are finished.
        public static string BakeShields(WeaponDefinition[] weapons)
        {
            StringBuilder report = new StringBuilder();
            using TraceProbe probe = new TraceProbe();
            using BattlePoseRig rig = new BattlePoseRig();

            foreach (string prefix in DungeonWeaponLibrary.ShieldPairs.SelectMany(pair => pair.withShield))
            {
                WeaponDefinition weapon = Array.Find(weapons, definition => definition.Prefix == prefix);

                if (weapon == null)
                    continue;

                Sample pelvis = probe.Hips(prefix + FighterAnimComponent.IdleSuffix);

                for (int i = 0; i < weapon.Attacks.Length; i++)
                    report.AppendLine(BakeShield(rig, prefix, FighterAnimComponent.AttackSuffix + i, pelvis, weapon.Attacks[i].Windup + weapon.Attacks[i].Active, weapon.Attacks[i].After != null, false));

                if (weapon.Riposte != null)
                    report.AppendLine(BakeShield(rig, prefix, FighterAnimComponent.RiposteSuffix, pelvis, weapon.Riposte.Windup + weapon.Riposte.Active, false, true));

                report.AppendLine(BakeShield(rig, prefix, FighterAnimComponent.DeflectSuffix, pelvis, BounceBack, false, false));
            }

            AssetDatabase.SaveAssets();

            return report.ToString();
        }

        /// `hitEnd`: seconds to the end of the hit. A chained swing starts with the shield down already, a riposte from the guard.
        private static string BakeShield(BattlePoseRig rig, string prefix, string suffix, Sample pelvis, float hitEnd, bool isChained, bool isRiposte)
        {
            AnimationClip clip = Clip(prefix + suffix);
            AnimationClip idle = Clip(prefix + FighterAnimComponent.IdleSuffix), block = Clip(prefix + FighterAnimComponent.BlockSuffix);

            if (clip == null)
                return $"{prefix}{suffix}: no clip";

            float duration = clip.length;
            int count = Mathf.CeilToInt(duration * FrameRate - 1e-3f) + 1;
            float[][] track = Muscles(clip, Enumerable.Range(0, count).Select(i => Mathf.Min(i / FrameRate, duration)).ToArray());
            float[] rest = Muscles(idle, new[] { 0f })[0], start = isRiposte && block != null ? Muscles(block, new[] { block.length })[0] : rest;
            int[] arm = Enumerable.Range(0, HumanTrait.MuscleCount).Where(muscle => s_shieldArm.Any(HumanTrait.MuscleName[muscle].StartsWith)).ToArray();
            Transform hand = rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand), chest = rig.Animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? rig.Animator.GetBoneTransform(HumanBodyBones.Chest);

            (Vector3 hand, Quaternion turn, Quaternion chest) Hold(float[] muscles)
            {
                Lay(rig, muscles, pelvis);

                return (hand.position, hand.rotation, chest.rotation);
            }

            (Vector3 hand, Quaternion turn, Quaternion chest) up = Hold(rest), from = Hold(start);
            Vector3 low = up.hand + s_shieldDrop;
            Quaternion lowTurn = Quaternion.Euler(ShieldTip, 0f, 0f) * up.turn;
            Vector3[] wrists = new Vector3[count];
            Quaternion[] palms = new Quaternion[count];
            float[] down = new float[count], back = new float[count];
            (float value, int at) worst = default, tilt = default;

            for (int i = 0; i < count; i++)
            {
                float time = Mathf.Min(i / FrameRate, duration), recovery = duration - hitEnd;
                down[i] = isChained ? 1f : Mathf.SmoothStep(0f, 1f, i / ShieldDown);
                back[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hitEnd + recovery * ShieldUpFrom, hitEnd + recovery * ShieldUpTo, time));

                foreach (int muscle in arm)
                    track[i][muscle] = Mathf.Lerp(Mathf.Lerp(start[muscle], rest[muscle], down[i]), rest[muscle], back[i]);

                Lay(rig, track[i], pelvis);
                float yaw = Mathf.DeltaAngle(0f, (chest.rotation * Quaternion.Inverse(up.chest)).eulerAngles.y) * ShieldFollow * down[i] * (1f - back[i]);
                Quaternion turned = Quaternion.Euler(0f, yaw, 0f);
                wrists[i] = Vector3.Lerp(Vector3.Lerp(from.hand, turned * low, down[i]), up.hand, back[i]);
                palms[i] = Quaternion.Slerp(Quaternion.Slerp(from.turn, turned * lowTurn, down[i]), up.turn, back[i]);
            }

            float[][] found = FitTrack(rig, pelvis, ArmMuscles("Left"), track, (i, misses) =>
            {
                Vector3 miss = (wrists[i] - hand.position) / ShieldMiss, across = (hand.rotation * Vector3.forward - palms[i] * Vector3.forward) / ShieldTurn, up = (hand.rotation * Vector3.up - palms[i] * Vector3.up) / ShieldTurn;

                for (int axis = 0; axis < 3; axis++)
                {
                    misses.Add(miss[axis]);
                    misses.Add(across[axis]);
                    misses.Add(up[axis]);
                }
            }, _ => ShieldAnchor);

            for (int i = 0; i < count; i++)
            {
                Lay(rig, track[i] = found[i], pelvis);
                worst = Vector3.Distance(wrists[i], hand.position) > worst.value ? (Vector3.Distance(wrists[i], hand.position), i) : worst;
                tilt = Quaternion.Angle(palms[i], hand.rotation) > tilt.value ? (Quaternion.Angle(palms[i], hand.rotation), i) : tilt;
            }

            // Exactly the given poses at the ends: the solve brings those back only to a fraction of a degree.
            foreach (int muscle in arm)
            {
                for (int i = 0; i < count; i++)
                    track[i][muscle] = Mathf.Lerp(isChained ? track[i][muscle] : Mathf.Lerp(start[muscle], track[i][muscle], Mathf.Clamp01(i / 4f)), rest[muscle], Mathf.Clamp01((i - count + 5) / 4f));
            }

            List<EditorCurveBinding> bindings = new();
            List<AnimationCurve> curves = new();
            (float value, int at, string name) step = default;

            void Add(EditorCurveBinding binding, Func<int, float> value)
            {
                AnimationCurve curve = new AnimationCurve(Enumerable.Range(0, count).Select(i => new Keyframe(Mathf.Min(i / FrameRate, duration), value(i))).ToArray());

                for (int i = 0; i < curve.length; i++)
                    curve.SmoothTangents(i, 0f);

                bindings.Add(binding);
                curves.Add(curve);
            }

            foreach (int muscle in arm)
            {
                Add(EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), MuscleProperty(muscle)), i => track[i][muscle]);

                for (int i = 1; i < count; i++)
                    step = Mathf.Abs(track[i][muscle] - track[i - 1][muscle]) > step.value ? (Mathf.Abs(track[i][muscle] - track[i - 1][muscle]), i, HumanTrait.MuscleName[muscle]) : step;
            }

            // The shield sits in the hand as the rest has it (a riposte: as the guard has it, at first).
            foreach (Transform socket in rig.Sockets.Where(socket => socket.IsChildOf(hand)))
            {
                string path = AnimationUtility.CalculateTransformPath(socket, rig.Animator.transform);

                foreach (string property in s_socketCurves)
                {
                    EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
                    float? at = AnimationUtility.GetEditorCurve(idle, binding)?.Evaluate(0f);

                    if (at == null)
                        continue;

                    float first = isRiposte && block != null ? AnimationUtility.GetEditorCurve(block, binding)?.Evaluate(block.length) ?? at.Value : at.Value;
                    Add(binding, i => Mathf.Lerp(first, at.Value, down[i]));
                }
            }

            AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
            EditorUtility.SetDirty(clip);

            return string.Format(CultureInfo.InvariantCulture, "{0}{1}: shield hand off {2:F1} cm @{3}, {7:F0} deg @{8}, step {4:F2} @{5} ({6})", prefix, suffix, worst.value * 100f, worst.at, step.value, step.at, step.name, tilt.value, tilt.at);
        }

        private static float[][] Muscles(AnimationClip clip, float[] times)
        {
            AnimationCurve[] curves = Enumerable.Range(0, HumanTrait.MuscleCount)
                .Select(muscle => AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), MuscleProperty(muscle)))).ToArray();

            return Array.ConvertAll(times, time => Array.ConvertAll(curves, curve => curve?.Evaluate(time) ?? 0f));
        }
    }
}
