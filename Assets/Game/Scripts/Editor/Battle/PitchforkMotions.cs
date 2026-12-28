using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The pitchfork is held, taken out and blocks as the spear (SpearMotions.Keys); its attacks and riposte come from
    /// Docs/Tasks/WeaponAnimations/pitchfork (FootageMocap.Bake).
    internal static class PitchforkMotions
    {
        public static SwordSpec Spec => s_spec;

        /// From the right fist to the points of the tines, 1.76 m from the butt (Tools/WeaponGen/pitchfork.py).
        private const float Tip = 1.61f;

        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Pitchfork", Base = "ArmingSword", Strike = 1.45f, BladeBase = 0.8f, BladeTip = Tip, OffHand = -NewWeaponMeshes.SpearOffHand, MaxLean = 60f, LeanEase = 0.6f,
            Keys = SpearMotions.Keys, Model = "Pitchfork", Pace = DungeonWeaponLibrary.FootagePace, Mock = SpearMotions.Spec.Mock
        };

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);
    }
}
