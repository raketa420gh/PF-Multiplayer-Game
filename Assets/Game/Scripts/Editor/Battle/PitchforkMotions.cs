using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The pitchfork's keyed motions are the spear's (SpearMotions.Keys): it is as long and held in the same places. Its attacks and
    /// riposte come from Docs/Tasks/WeaponAnimations/pitchfork (FootageMocap.Bake).
    internal static class PitchforkMotions
    {
        public static SwordSpec Spec => s_spec;

        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Pitchfork", Base = "ArmingSword", Strike = 2f, BladeBase = 1.08f, BladeTip = NewWeaponMeshes.SpearTip, OffHand = -NewWeaponMeshes.SpearOffHand, MaxLean = 60f, LeanEase = 0.6f,
            Keys = SpearMotions.Keys, Model = "Pitchfork", Pace = DungeonWeaponLibrary.FootagePace, Mock = SpearMotions.Spec.Mock
        };

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);
    }
}
