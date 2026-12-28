using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The pitchfork is held and taken out as the spear (SpearMotions.Keys). Its block is its own, the
    /// arms stretched out ahead, the shaft in the middle of the view; its attacks and riposte come from Docs/Tasks/WeaponAnimations/pitchfork (FootageMocap.Bake).
    internal static class PitchforkMotions
    {
        public static SwordSpec Spec => s_spec;

        /// From the right fist to the points of the tines, 1.76 m from the butt (Tools/WeaponGen/pitchfork.py).
        private const float Tip = 1.61f;

        private const string Block = @"# Block: the shaft stands upright at arm's length, the left fist over the right.
motion block thrust frames 14 title Block
idle 0
key 7   0.17 1.07 0.29   -0.34 0.87 0.36   to 1 3 0
key 14  0 1.08 0.43   0 1 0.03   to 2 0 0

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 8   0.15 1.07 0.31   -0.32 0.89 0.33   to 1 3 0
idle 20";

        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Pitchfork", Base = "ArmingSword", Strike = 1.45f, BladeBase = 0.8f, BladeTip = Tip, OffHand = -NewWeaponMeshes.SpearOffHand, MaxLean = 60f, LeanEase = 0.6f,
            Keys = RestAndEquip + Block, Model = "Pitchfork", Pace = DungeonWeaponLibrary.FootagePace, Mock = SpearMotions.Spec.Mock
        };

        private static string RestAndEquip => SpearMotions.Keys.Substring(0, SpearMotions.Keys.IndexOf("# Block"));

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);
    }
}
