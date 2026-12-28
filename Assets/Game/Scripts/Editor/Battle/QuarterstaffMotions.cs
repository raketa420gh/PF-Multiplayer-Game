using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The quarterstaff is held and taken out much as the spear (SpearMotions.Keys), the hands closer together. Its block lies across
    /// the view at arm's length; its four blows and the riposte come from Docs/Tasks/WeaponAnimations/quarterstaff (FootageMocap.Bake).
    internal static class QuarterstaffMotions
    {
        public static SwordSpec Spec => s_spec;

        /// How far behind the right fist the pole goes; 1.83 m in all (Tools/WeaponGen/quarterstaff.py).
        public const float Butt = 0.3f;

        private const float Tip = 1.53f;
        private const float OffHand = -0.52f;

        private const string Rest = @"# Rest, as the footage has it: the right fist by the hip, the left one before the chest, the end up, ahead and to the left.
motion idle thrust frames 1 title Idle
key 0  0.255 1.08 0.13  -0.53 0.51 0.677   to 0 4 0   el 0.40 1.275 -0.105   le -0.18 1.23 0.17
key 1  0.255 1.08 0.13  -0.53 0.51 0.677   to 0 4 0   el 0.40 1.275 -0.105   le -0.18 1.23 0.17

";

        private const string Block = @"# Block: the pole lies across the view, from the lower right to the upper left, the arms out ahead.
motion block thrust frames 14 title Block
idle 0
key 7   0.27 1.27 0.29   -0.72 0.56 0.41   to 1 2 0
key 14  0.26 1.50 0.44   -0.85 0.52 0.02   to 2 0 0

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 8   0.27 1.25 0.29   -0.71 0.56 0.42   to 1 2 0
idle 20";

        private static readonly Color s_wood = new Color(0.3f, 0.2f, 0.14f);

        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Quarterstaff", Base = "ArmingSword", Strike = 1.33f, BladeBase = 0.66f, BladeTip = Tip, OffHand = OffHand, MaxLean = 60f, LeanEase = 0.6f,
            Keys = Rest + Equip + Block, Model = "Quarterstaff", Pace = DungeonWeaponLibrary.FootagePace,
            Mock = new[] { (new Vector3(0f, 0f, (Tip - Butt) * 0.5f), new Vector3(0.037f, 0.037f, Tip + Butt), s_wood) }
        };

        private static string Equip => SpearMotions.Keys.Substring(SpearMotions.Keys.IndexOf("# Taking"), SpearMotions.Keys.IndexOf("# Block") - SpearMotions.Keys.IndexOf("# Taking"));

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);
    }
}
