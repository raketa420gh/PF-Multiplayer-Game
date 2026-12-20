using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The Flanged Mace's keyed motions: the rest pose, taking it out and the block up and down. Its attacks and riposte are
    /// captured whole-body from the footage (Docs/Tasks/WeaponAnimations/flanged_mace, FootageMocap.Bake). The right hand
    /// swings it alone; the left one hangs free.
    internal static class FlangedMaceMotions
    {
        public static SwordSpec Spec => s_spec;

        /// The cut butt behind the fist, the flanges and the finial's end ahead of it.
        public const float Back = -0.13f;
        public const float HeadFrom = 0.57f;
        public const float HeadTo = 0.71f;
        public const float Tip = 0.74f;

        /// Footage frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Flanged mace keys. Footage frames (60 Hz), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame|end>] [thrust] frames <n> [windup <f> active <f> peak <f>] [shown <f>] title <Name>
# key <frame> grip(x y z) mace(x y z) | aim <frame> grip(x y z) -> strike point on the crosshair | idle <frame>
# to <bow> <turn right> <lean right> | el <right elbow x y z> | lh <left hand, off the mace, x y z> | hard <w> | stop
# reach <share>: the fist that share of the arm's full length from the shoulder (1 = the elbow all but straight), the grip only says which way
# tw <-1..1>: the arm's turn about itself
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The right fist holds the haft 13 cm from its butt; every motion is a 'thrust': a round
# head has no edge to lead. The footage's fighter leans and pushes the hips into every blow (head 13-15 cm ahead); here the body stands,
# so the keys are what the eyes see and the arm's length is given by 'reach'.

# Rest: the mace upright before the right shoulder, its head by the top right of the view; the left arm hangs.
motion idle thrust frames 1 title Idle
key 0  0.25 1.25 0.50  -0.04 0.98 0.18    to 0 8 0   lh -0.26 0.94 0.08
key 1  0.25 1.25 0.50  -0.04 0.98 0.18    to 0 8 0   lh -0.26 0.94 0.08

# Taking it out: from the right hip the head comes up ahead and over to the rest.
motion equip thrust frames 28 shown 6 title Equip
key 0   0.32 0.98 0.18   0.15 -0.75 0.64   to 0 4 0   lh -0.26 0.94 0.08
key 7   0.34 1.06 0.32   0.05 0.10 0.99    to 0 6 0   lh -0.26 0.94 0.08
key 13  0.34 1.20 0.44  -0.30 0.70 0.65    to 0 8 0   lh -0.26 0.94 0.08
key 20  0.28 1.24 0.49  -0.12 0.94 0.32    to 0 8 0   lh -0.26 0.94 0.08
idle 28

# Block: the fist by the right temple, the forearm across the brow, the mace across before the face with its head ahead to the left and down.
motion block thrust frames 12 title Block
idle 0
key 4   0.30 1.46 0.36  -0.45 0.80 0.40   to 0 8 0    lh -0.26 0.95 0.08
key 8   0.28 1.60 0.22  -0.72 0.30 0.62   to 0 10 0   lh -0.26 0.96 0.08
key 12  0.25 1.68 0.12  -0.77 -0.33 0.55  to 0 11 0   lh -0.26 0.97 0.08

motion blockLower after block end thrust frames 12 title Block_Lower
idle 0
key 4   0.28 1.60 0.22  -0.72 0.30 0.62   to 0 10 0   lh -0.26 0.96 0.08
key 8   0.30 1.46 0.36  -0.45 0.80 0.40   to 0 8 0    lh -0.26 0.95 0.08
idle 12";

        private static readonly Color s_iron = new Color(0.3f, 0.3f, 0.32f);
        private static readonly Color s_wood = new Color(0.3f, 0.2f, 0.14f);

        /// 0.87 m from the butt to the finial, 74 cm of it ahead of the fist; the head is 14 cm long and 13 cm across at its widest,
        /// 66 cm from the fist. At full reach the haft lies over in the palm, in line with the forearm, and in a swing the fist is free
        /// on the round haft: it lies over early, slides a little and rolls round it. The left hand is never on the haft: OffHand only
        /// lets the left arm be keyed.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "FlangedMace", Base = "ArmingSword", Strike = 0.66f, BladeBase = 0.12f, BladeTip = Tip, OffHand = 0.14f, MaxLean = 55f, LeanEase = 0.6f, MaxSlide = 0.05f, Keys = Keys,
            Model = "FlangedMace", Pace = Dungeon.DungeonWeaponLibrary.FootagePace,
            Mock = new[]
            {
                (new Vector3(0f, 0f, (Back + HeadFrom) * 0.5f), new Vector3(0.036f, 0.036f, HeadFrom - Back), s_wood),
                (new Vector3(0f, 0f, (HeadFrom + HeadTo) * 0.5f), new Vector3(0.12f, 0.12f, HeadTo - HeadFrom), s_iron)
            }
        };

        /// The motions as keyed: the weapon's definition takes its rest, taking out and block from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the motions (keys: a text file while tuning, empty = the keys in the code) and writes data.js of a review page.
        public static string Build(string keys, string folder) => SwordFootage.Build(s_spec, keys, folder);

        /// Solves the motions and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
