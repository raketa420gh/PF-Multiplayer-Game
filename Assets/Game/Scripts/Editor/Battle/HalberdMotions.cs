using Game.Scripts.Editor.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The halberd's keyed motions: the rest pose (as the first-person footage has it), taking it out and the block up and down (the
    /// guard the footage's riposte sets off from). Its attacks and riposte are captured whole-body from the footage
    /// (Docs/Tasks/WeaponAnimations/halberd, FootageMocap.Bake).
    internal static class HalberdMotions
    {
        public static SwordSpec Spec => s_spec;

        /// Footage frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Halberd keys. Footage frames (60 Hz; the clips play at the game's pace), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame|end>] [thrust] [back] frames <n> [windup <f> active <f> peak <f>] [shown <f>] title <Name>
# key <frame> grip(x y z) haft(x y z), from the butt to the spike | ed where the axe's edge looks | idle <frame>
# to <bow> <turn right> <lean right> | lh <left hand off the haft, x y z>
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The right fist holds the haft 22 cm from its butt, the left one 72 cm ahead of it.

# Rest, as the footage has it: the right fist by the right hip, the left one before the chest, the head up, ahead and to the left.
motion idle thrust frames 1 title Idle
key 0  0.28 1.04 0.05  -0.45 0.57 0.687   to 0 6 0   ed 0.75 0.1 0.4
key 1  0.28 1.04 0.05  -0.45 0.57 0.687   to 0 6 0   ed 0.75 0.1 0.4

# Taking it out (not in the footage): it comes up from below the view, the head ahead, and swings up into the rest.
motion equip thrust frames 54 shown 22 title Equip
key 0   0.27 1.02 0.12  -0.16 -0.10 0.98  to 0 0 0   ed 0.75 0.1 0.2   lh -0.24 1.08 0.22
key 14  0.28 0.98 0.04  0.02 -0.41 0.91   to 3 4 0   ed 0.75 0.1 0.2   lh -0.22 1.06 0.24
key 22  0.28 0.98 0.02  0.02 -0.41 0.91   to 3 7 0   ed 0.75 0.1 0.2   lh -0.18 1.08 0.30
key 32  0.28 1.00 0.03  -0.16 0.06 0.98   to 2 7 0   ed 0.75 0.1 0.3   lh -0.10 1.20 0.40
key 42  0.28 1.03 0.04  -0.36 0.42 0.83   to 1 6 0   ed 0.75 0.1 0.4
idle 54

# Block (the guard before the footage's riposte): the haft slants across before the body, the right fist low at the right, the left
# one up at the left of the head.
motion block thrust frames 14 title Block
idle 0
key 7   0.32 1.10 0.20   -0.60 0.70 0.38   to 0 4 0   ed 0.6 0.4 0.6
key 14  0.36 1.16 0.32   -0.66 0.74 0.08   to 0 2 0   ed 0.3 0.3 0.9

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 8   0.33 1.11 0.22   -0.61 0.71 0.34   to 0 3 0   ed 0.6 0.4 0.6
idle 20";

        private static readonly Color s_iron = new Color(0.3f, 0.3f, 0.32f);
        private static readonly Color s_wood = new Color(0.3f, 0.2f, 0.14f);

        /// 1.87 m from the butt to the spike's point, 1.65 m of it ahead of the right fist; the strike point is the axe on the haft.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Halberd", Base = "ArmingSword", Strike = 1.26f, BladeBase = 0.75f, BladeTip = NewWeaponMeshes.HalberdTip, OffHand = -NewWeaponMeshes.HalberdOffHand, MaxLean = 60f, LeanEase = 0.6f,
            Keys = Keys, Model = "Halberd", Pace = DungeonWeaponLibrary.FootagePace,
            Mock = new[]
            {
                (new Vector3(0f, 0f, (NewWeaponMeshes.HalberdButt + NewWeaponMeshes.HalberdBlade) * 0.5f), new Vector3(0.032f, 0.032f, NewWeaponMeshes.HalberdBlade - NewWeaponMeshes.HalberdButt), s_wood),
                (new Vector3(0f, 0.04f, (NewWeaponMeshes.HalberdBlade + NewWeaponMeshes.HalberdBladeTop) * 0.5f), new Vector3(0.012f, 0.3f, NewWeaponMeshes.HalberdBladeTop - NewWeaponMeshes.HalberdBlade), s_iron),
                (new Vector3(0f, 0f, (NewWeaponMeshes.HalberdBladeTop + NewWeaponMeshes.HalberdTip) * 0.5f), new Vector3(0.015f, 0.02f, NewWeaponMeshes.HalberdTip - NewWeaponMeshes.HalberdBladeTop), s_iron)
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
