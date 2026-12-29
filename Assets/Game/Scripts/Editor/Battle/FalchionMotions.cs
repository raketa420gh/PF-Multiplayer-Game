using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The Falchion's keyed motions: the rest pose and the block up and down. Its attacks and riposte are captured whole-body from
    /// the footage (Docs/Tasks/WeaponAnimations/falchion, FootageMocap.Bake); it is taken out from below the view like every
    /// one-hander (DungeonWeaponLibrary.LiftFromBelow). The right hand swings it alone; the left one hangs free.
    internal static class FalchionMotions
    {
        public static SwordSpec Spec => s_spec;

        /// Footage frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Falchion keys: key <frame> grip(x y z) blade(x y z), ed = where the edge looks, lh = the free left hand.
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115).

# Rest, as the footage has it: the blade upright at the right of the view, the hilt under its lower edge.
motion idle thrust frames 1 title Idle
key 0  0.25 1.25 0.48  -0.08 0.975 0.20   to 0 8 0   ed -0.35 0 0.94   lh -0.26 0.94 0.08
key 1  0.25 1.25 0.48  -0.08 0.975 0.20   to 0 8 0   ed -0.35 0 0.94   lh -0.26 0.94 0.08

# Block: the arm straight out ahead, the elbow under the fist and not out to the side, the blade across at the brow, its point to the
# left and a little down.
motion block thrust frames 12 title Block
idle 0
key 4   0.26 1.42 0.49  -0.50 0.82 0.28   to 0 8 0    el 0.25 1.26 0.25   lh -0.26 0.96 0.08
key 8   0.25 1.61 0.49  -0.86 0.40 0.30   to 0 6 0    el 0.24 1.38 0.26   lh -0.26 1.00 0.10
key 12  0.24 1.72 0.48  -0.94 -0.24 0.24  to 0 4 0    el 0.24 1.46 0.27   ed 0 1 0.2   lh -0.26 1.04 0.12

motion blockLower after block end thrust frames 12 title Block_Lower
idle 0
key 4   0.25 1.61 0.49  -0.86 0.40 0.30   to 0 6 0    el 0.24 1.38 0.26   lh -0.26 1.00 0.10
key 8   0.26 1.42 0.49  -0.50 0.82 0.28   to 0 8 0    el 0.25 1.26 0.25   lh -0.26 0.96 0.08
idle 12";

        private static readonly Color s_steel = new Color(0.62f, 0.64f, 0.68f);
        private static readonly Color s_iron = new Color(0.3f, 0.3f, 0.32f);

        /// 0.99 m from the pommel to the point, 87 cm of it ahead of the fist. The left hand is never on the hilt: OffHand only lets
        /// the left arm be keyed.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Falchion", Base = "ArmingSword", Strike = 0.62f, BladeBase = NewWeaponMeshes.FalchionGuard + 0.02f, BladeTip = NewWeaponMeshes.FalchionTip, OffHand = 0.14f, MaxLean = 55f, LeanEase = 0.6f,
            MaxSlide = 0.05f, Keys = Keys, Model = "Falchion", Pace = DungeonWeaponLibrary.FootagePace,
            Mock = new[]
            {
                (new Vector3(0f, 0f, -0.017f), new Vector3(0.03f, 0.034f, 0.2f), s_iron),
                (new Vector3(0f, -0.012f, (NewWeaponMeshes.FalchionGuard + NewWeaponMeshes.FalchionTip) * 0.5f), new Vector3(0.006f, 0.06f, NewWeaponMeshes.FalchionTip - NewWeaponMeshes.FalchionGuard), s_steel)
            }
        };

        /// The motions as keyed: the weapon's definition takes its rest and block from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the motions (keys: a text file while tuning, empty = the keys in the code) and writes data.js of a review page.
        public static string Build(string keys, string folder) => SwordFootage.Build(s_spec, keys, folder);

        /// Solves the motions and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
