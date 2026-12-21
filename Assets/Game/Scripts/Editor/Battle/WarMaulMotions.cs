using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The War Maul's keyed motions: the rest pose (as the first-person footage has it), taking it out and the block up and down
    /// (Dark and Darker's maul has no block, the footage no taking out). Its attacks and riposte are captured whole-body from the
    /// footage (Docs/Tasks/WeaponAnimations/war_maul, FootageMocap.Bake).
    internal static class WarMaulMotions
    {
        public static SwordSpec Spec => s_spec;

        /// The butt behind the right fist, the head and the haft's end ahead of it.
        public const float Back = -0.4f;
        public const float HeadFrom = 0.75f;
        public const float HeadTo = 0.92f;
        public const float Tip = 0.96f;
        /// From the haft's axis to each striking face.
        public const float Face = 0.185f;
        /// The left fist's place on the haft behind the right one.
        public const float Hands = 0.26f;

        /// Footage frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# War maul keys. Footage frames (60 Hz; the clips play at the game's pace), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame|end>] [thrust] [back] frames <n> [windup <f> active <f> peak <f>] [shown <f>] title <Name>
# key <frame> grip(x y z) haft(x y z), from the butt to the head | aim <frame> grip(x y z) -> the head on the crosshair | idle <frame>
# to <bow> <turn right> <lean right> | lh <left hand off the haft, x y z> | reach <share of the arm's length> | stop
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The right fist holds the haft 40 cm from its butt, the left one 26 cm behind it;
# the head's middle is 83 cm ahead of the right fist. The footage's fighter lets both hands slide to the butt in a swing and
# apart at rest; here they hold their places.

# Rest, as the first-person footage has it: the fists before the chest, the head up, ahead and to the right, in the right of the view.
motion idle thrust frames 1 title Idle
key 0  0.136 1.49 0.515  0.68 0.30 0.67   to 0 1 0
key 1  0.136 1.49 0.515  0.68 0.30 0.67   to 0 1 0

# Taking it out (not in the footage): the right hand goes over the right shoulder for the haft and swings the head up and over to the
# front; the left hand meets the haft as it comes down into the rest.
motion equip thrust frames 54 shown 13 title Equip
key 0   0.26 1.10 0.22   0.20 0.90 0.30    to 0 0 0     lh -0.24 1.08 0.22
key 6   0.34 1.45 0.10   0.30 0.80 -0.50   to -2 12 0   lh -0.24 1.08 0.24
key 12  0.28 1.72 -0.08  0.10 0.50 -0.86   to -4 22 0   lh -0.24 1.10 0.26
key 18  0.24 1.74 0.26   0.30 0.62 -0.72   to -2 16 0   lh -0.20 1.15 0.30
key 23  0.22 1.66 0.40   0.50 0.72 -0.48   to 0 10 0    lh -0.12 1.24 0.34
key 27  0.20 1.61 0.45   0.56 0.83 -0.02   to 0 6 0     lh -0.07 1.33 0.36
key 32  0.15 1.52 0.50   0.66 0.45 0.60    to 0 2 0
key 40  0.14 1.48 0.52   0.68 0.27 0.68    to 0 1 0
idle 54

# Block (not in the footage): the haft stands up before the face, the fists before the chest, the head over the view.
motion block thrust frames 14 title Block
idle 0
key 7   0.06 1.45 0.47   0.52 0.70 0.49    to 0 1 0
key 14  -0.02 1.40 0.42  0.30 0.92 0.25    to 0 0 0

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 8   0.05 1.44 0.46   0.50 0.72 0.48    to 0 1 0
idle 20";

        private static readonly Color s_iron = new Color(0.3f, 0.3f, 0.32f);
        private static readonly Color s_wood = new Color(0.3f, 0.2f, 0.14f);

        /// 1.36 m from the butt to the haft's end, 96 cm of it ahead of the right fist; the head is 37 cm from face to face and 17 cm thick,
        /// its middle 83 cm from the fist.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "WarMaul", Base = "ArmingSword", Strike = (HeadFrom + HeadTo) * 0.5f, BladeBase = 0.1f, BladeTip = Tip, OffHand = Hands, MaxLean = 60f, LeanEase = 0.6f, Keys = Keys,
            Model = "WarMaul", Pace = Dungeon.DungeonWeaponLibrary.FootagePace,
            Mock = new[]
            {
                (new Vector3(0f, 0f, (Back + Tip) * 0.5f), new Vector3(0.04f, 0.04f, Tip - Back), s_wood),
                (new Vector3(0f, 0f, (HeadFrom + HeadTo) * 0.5f), new Vector3(0.16f, Face * 2f, HeadTo - HeadFrom), s_iron)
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
