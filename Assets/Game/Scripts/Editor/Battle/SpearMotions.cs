using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The spear's keyed motions: the rest pose (as the first-person footage has it), taking it out and the block up and down
    /// (not the footage's: the arms stretched out ahead, the shaft in the middle of the view). Its attacks and riposte are captured whole-body from the footage
    /// (Docs/Tasks/WeaponAnimations/spear, FootageMocap.Bake).
    internal static class SpearMotions
    {
        public static SwordSpec Spec => s_spec;

        /// Footage frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        internal const string Keys = @"# Spear keys. Footage frames (60 Hz; the clips play at the game's pace), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame|end>] [thrust] [back] frames <n> [windup <f> active <f> peak <f>] [shown <f>] title <Name>
# key <frame> grip(x y z) haft(x y z), from the butt to the point | idle <frame>
# to <bow> <turn right> <lean right> | lh <left hand off the haft, x y z>
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The right fist holds the shaft 15 cm from its butt, the left one 63 cm ahead of it.

# Rest, as the footage has it: the right fist by the right hip, the left one before the chest, the point up, ahead and to the left;
# the left elbow drawn in to the body, the right one out to the side. The pitchfork has all of these keys too (PitchforkMotions).
motion idle thrust frames 1 title Idle
key 0  0.255 1.08 0.13  -0.63 0.58 0.54   to 0 4 0   el 0.45 1.355 -0.02   le -0.18 1.23 0.17
key 1  0.255 1.08 0.13  -0.63 0.58 0.54   to 0 4 0   el 0.45 1.355 -0.02   le -0.18 1.23 0.17

# Taking it out (not in the footage): it comes up from below the view, the point ahead, and swings up into the rest.
motion equip thrust frames 54 shown 22 title Equip
key 0   0.26 1.04 0.18  -0.20 -0.10 0.97  to 0 0 0   lh -0.24 1.08 0.22
key 14  0.27 0.98 0.08  0.02 -0.46 0.89   to 3 4 0   lh -0.22 1.06 0.24
key 22  0.27 0.98 0.06  0.02 -0.46 0.89   to 3 6 0   lh -0.18 1.08 0.30
key 32  0.27 1.02 0.08  -0.24 0.05 0.97   to 2 6 0   lh -0.12 1.20 0.38
key 42  0.26 1.06 0.11  -0.52 0.44 0.73   to 1 5 0
idle 54

# Block: the shaft stands upright at arm's length, the left fist over the right.
motion block thrust frames 14 title Block
idle 0
key 7   0.17 1.07 0.29   -0.34 0.87 0.36   to 1 3 0
key 14  0 1.08 0.43   0 1 0.03   to 2 0 0

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 8   0.15 1.07 0.31   -0.32 0.89 0.33   to 1 3 0
idle 20";

        private static readonly Color s_iron = new Color(0.3f, 0.3f, 0.32f);
        private static readonly Color s_wood = new Color(0.3f, 0.2f, 0.14f);

        /// 1.76 m from the butt to the point as the pitchfork (2.35 m in the footage), 1.61 m of it ahead of the right fist; the strike point is the middle of the leaf.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Spear", Base = "ArmingSword", Strike = 1.41f, BladeBase = 0.8f, BladeTip = NewWeaponMeshes.SpearTip, OffHand = -NewWeaponMeshes.SpearOffHand, MaxLean = 60f, LeanEase = 0.6f,
            Keys = Keys, Model = "Spear", Pace = DungeonWeaponLibrary.FootagePace,
            Mock = new[]
            {
                (new Vector3(0f, 0f, (NewWeaponMeshes.SpearButt + NewWeaponMeshes.SpearLugs) * 0.5f), new Vector3(0.03f, 0.03f, NewWeaponMeshes.SpearLugs - NewWeaponMeshes.SpearButt), s_wood),
                (new Vector3(0f, 0f, (NewWeaponMeshes.SpearLugs + NewWeaponMeshes.SpearTip) * 0.5f), new Vector3(0.01f, 0.06f, NewWeaponMeshes.SpearTip - NewWeaponMeshes.SpearLugs), s_iron)
            }
        };

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the motions (keys: a text file while tuning, empty = the keys in the code) and writes data.js of a review page.
        public static string Build(string keys, string folder) => SwordFootage.Build(s_spec, keys, folder);

        /// Solves the motions and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
