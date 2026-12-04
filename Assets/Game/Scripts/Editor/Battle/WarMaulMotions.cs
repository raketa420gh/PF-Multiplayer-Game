using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The War Maul's motions, authored from footage of Dark and Darker's war maul (D:\GameDevelopment\weapons_animations_refs\warmaul):
    /// the rest pose and the three attacks of the series; the riposte is the footage's second right-click blow (from above into the
    /// floor), started from the block. Dark and Darker's maul has no block and the footage no taking out: the block (the haft upright
    /// before the face), lowering it and taking the maul out are made to the rest pose. Both hands hold the haft through every motion.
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

# Attack 1: the maul stands up over the right shoulder, its head goes round behind the neck and lies level behind the back, the fists by
# the right shoulder; then a level blow round from the right to the left at the height of the eyes, the head rising a little through the
# crosshair; it runs out round the left side, stands up by the left shoulder and comes back to the rest.
motion attack1 frames 146 windup 61 active 18 peak 70 title Attack_1
idle 0
key 8  0.379 1.717 0.230  0.39 0.77 -0.50  to -1 37 0
key 16  0.360 1.744 0.123  -0.10 0.64 -0.77  to -1 45 0
key 24  0.340 1.731 -0.167  -0.40 0.51 -0.77  to -1 66 0
key 32  0.317 1.663 -0.320  -0.63 0.33 -0.70  to -1 67 0
key 40  0.356 1.573 -0.401  -0.54 0.23 -0.81  to -0 67 0
key 48  0.415 1.418 -0.379  -0.45 0.08 -0.89  to 0 67 0
key 54  0.559 1.357 0.021  0.09 -0.09 -0.99  to 1 56 0
key 58  0.582 1.326 0.253  0.62 -0.12 -0.77  to 1 40 0
key 60  0.522 1.311 0.364  0.82 -0.13 -0.56  to 2 31 0
key 62  0.387 1.331 0.498  0.97 -0.09 -0.22  to 3 18 0
key 64  0.258 1.386 0.590  0.98 -0.04 0.20  to 5 6 0
key 66  0.111 1.444 0.669  0.81 0.04 0.59  to 6 -3 0
key 68  -0.065 1.490 0.693  0.55 0.10 0.83  to 6 -14 0
aim 70  -0.204 1.523 0.666  to 6 -22 0
key 72  -0.307 1.547 0.643  -0.09 0.17 0.98  to 6 -30 0
key 74  -0.381 1.560 0.559  -0.41 0.20 0.89  to 5 -37 0
key 76  -0.448 1.541 0.423  -0.66 0.21 0.73  to 4 -47 0
key 78  -0.486 1.510 0.262  -0.83 0.20 0.52  to 4 -59 0
key 80  -0.510 1.490 0.162  -0.93 0.20 0.32  to 4 -67 0
key 84  -0.535 1.482 0.036  -0.97 0.24 0.06  to 4 -67 0
key 92  -0.50 1.44 0.02  -0.90 0.22 -0.37  to 4 -62 0
key 100  -0.42 1.38 0.06  -0.80 0.40 -0.45  to 4 -54 0
key 108  -0.34 1.36 0.14  -0.55 0.75 -0.36  to 4 -44 0
key 120  -0.191 1.388 0.252  -0.11 0.98 -0.18  to 4 -29 0
key 132  -0.019 1.457 0.155  0.61 0.57 0.55  to 3 -29 0
idle 146

# Attack 2: from the first blow's end the head goes up and falls behind the back on the left to the height of the hip, the fists by the
# left of the chest; a backhand from the left to the right, rising through the crosshair, and out up and round the right side.
motion attack2 after attack1 84 frames 145 windup 49 active 20 peak 59 title Attack_2
idle 0
key 8  -0.522 1.583 -0.217  -0.52 0.63 -0.57  to 4 -67 0
key 16  -0.229 1.483 -0.267  0.11 0.23 -0.97  to 3 -63 0
key 24  -0.267 1.321 -0.315  0.23 -0.19 -0.95  to 2 -65 0
key 32  -0.291 1.268 -0.233  0.19 -0.32 -0.93  to 1 -65 0
key 40  -0.296 1.239 -0.135  0.04 -0.31 -0.95  to 1 -64 0
key 47  -0.427 1.390 0.124  -0.37 -0.36 -0.86  to 2 -42 0
key 51  -0.490 1.397 0.352  -0.90 -0.23 -0.38  to 4 -30 0
key 53  -0.329 1.457 0.510  -0.99 -0.13 0.10  to 5 -14 0
key 55  -0.176 1.487 0.580  -0.86 -0.03 0.50  to 7 -2 0
key 57  0.021 1.516 0.600  -0.59 0.06 0.80  to 7 12 0
aim 59  0.195 1.533 0.584  to 7 25 0
key 61  0.327 1.557 0.571  0.08 0.17 0.98  to 6 37 0
key 63  0.439 1.557 0.539  0.43 0.17 0.89  to 5 43 0
key 65  0.530 1.567 0.435  0.64 0.17 0.75  to 3 52 0
key 67  0.567 1.558 0.287  0.80 0.18 0.57  to 2 61 0
key 69  0.571 1.532 0.156  0.91 0.22 0.36  to 2 68 0
key 71  0.568 1.525 0.040  0.95 0.25 0.20  to 2 68 0
key 74  0.544 1.555 -0.130  0.92 0.38 0.00  to 3 67 0
key 78  0.499 1.585 -0.314  0.82 0.52 -0.24  to 5 67 0
key 86  0.365 1.525 -0.489  0.39 0.55 -0.74  to 7 65 0
key 94  0.325 1.420 -0.414  0.13 0.30 -0.94  to 6 65 0
key 110  0.357 1.530 0.059  0.38 0.40 -0.84  to 2 54 0
key 126  0.057 1.394 0.412  0.77 0.64 -0.08  to 0 -5 0
idle 145

# Attack 3: from the backhand's end the head goes over behind the neck and out to the right; the first blow again, back sooner.
motion attack3 after attack2 86 frames 129 windup 46 active 22 peak 57 title Attack_3
idle 0
key 6  0.420 1.565 -0.376  0.00 0.75 -0.66  to 3 67 0 tw 0.06
key 12  0.289 1.604 -0.367  -0.51 0.64 -0.57  to 1 66 0
key 18  0.252 1.564 -0.375  -0.68 0.34 -0.65  to 0 66 0
key 24  0.258 1.546 -0.367  -0.62 0.16 -0.77  to 0 66 0
key 32  0.314 1.476 -0.323  -0.36 0.06 -0.93  to 0 66 0
key 40  0.487 1.405 0.034  0.27 -0.08 -0.96  to 1 52 0
key 46  0.523 1.348 0.353  0.73 -0.13 -0.67  to 1 32 0
key 48.5  0.368 1.343 0.521  0.98 -0.07 -0.19  to 2 15 0
key 50.5  0.268 1.396 0.608  0.98 -0.04 0.18  to 4 7 0
key 52.5  0.121 1.444 0.689  0.81 0.04 0.59  to 5 -2 0
key 54.5  -0.054 1.489 0.692  0.56 0.09 0.82  to 6 -12 0
key 56.5  -0.150 1.513 0.654  0.30 0.13 0.94  to 6 -19 0
aim 57  -0.179 1.520 0.636  to 6 -20 0
key 57.5  -0.202 1.527 0.623  0.12 0.17 0.98  to 6 -22 0
key 59.5  -0.340 1.549 0.604  -0.28 0.19 0.94  to 6 -32 0
key 61.5  -0.422 1.540 0.492  -0.54 0.20 0.82  to 5 -43 0
key 63.5  -0.463 1.521 0.324  -0.74 0.21 0.64  to 5 -55 0
key 65.5  -0.492 1.489 0.182  -0.89 0.19 0.42  to 5 -66 0
key 67.5  -0.500 1.458 0.095  -0.97 0.18 0.15  to 5 -67 0
key 69.5  -0.515 1.459 0.008  -0.98 0.19 -0.02  to 5 -67 0
key 71.5  -0.513 1.448 -0.051  -0.96 0.21 -0.21  to 5 -67 0
key 75.5  -0.484 1.411 -0.153  -0.81 0.26 -0.53  to 5 -67 0
key 88  -0.287 1.318 -0.260  -0.31 0.28 -0.91  to 5 -63 0
key 102  -0.270 1.400 0.132  -0.28 0.80 -0.53  to 4 -42 0
key 114  -0.079 1.375 0.294  0.41 0.85 0.34  to 3 -18 0
idle 129

# Block (not in the footage): the haft stands up before the face, the fists before the chest, the head over the view.
motion block thrust frames 14 title Block
idle 0
key 7   0.06 1.45 0.47   0.52 0.70 0.49    to 0 1 0
key 14  -0.02 1.40 0.42  0.30 0.92 0.25    to 0 0 0

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 8   0.05 1.44 0.46   0.50 0.72 0.48    to 0 1 0
idle 20

# Riposte: the footage's blow from above (its second right-button blow), from the block: the fists go up over the forehead and the head
# falls back level behind; then straight down the middle, the head through the crosshair with the arms long; it stops over the floor and
# is lifted back to the rest.
motion riposte after block end frames 84 windup 24 active 11 peak 30 title Riposte
idle 0
key 6   0.02 1.58 0.34   0.12 0.92 -0.37   to -1 2 0
key 12  0.04 1.78 0.20   -0.02 0.48 -0.88  to -3 3 0
key 18  0.04 1.86 0.10   -0.08 -0.08 -0.99 to -4 3 0   stop
key 22  0.04 1.86 0.14   -0.08 0.26 -0.96  to -3 2 0
key 24  0.035 1.855 0.20 -0.08 0.50 -0.86  to -2 2 0
key 25  0.03 1.84 0.26   -0.08 0.67 -0.74  to -1 1 0
key 26  0.025 1.82 0.33  -0.07 0.88 -0.47  to 0 1 0
key 27  0.02 1.78 0.41   -0.06 1.00 -0.05  to 2 0 0    reach 0.88
key 28  0.01 1.71 0.49   -0.04 0.91 0.41   to 4 -1 0   reach 0.92
key 29  0.00 1.62 0.56   -0.02 0.62 0.79   to 6 -2 0   reach 0.95
aim 30  0.00 1.52 0.60                     to 8 -2 0   reach 0.97
key 31  0.00 1.43 0.60   0.00 -0.21 0.98   to 10 -2 0  reach 0.97
key 32  0.00 1.35 0.59   0.00 -0.50 0.87   to 11 -2 0
key 33  0.00 1.28 0.57   0.01 -0.68 0.73   to 12 -2 0
key 34  0.00 1.23 0.55   0.02 -0.78 0.63   to 13 -2 0
key 35  0.00 1.20 0.53   0.03 -0.82 0.57   to 14 -2 0
key 36  0.00 1.19 0.52   0.03 -0.84 0.54   to 14 -2 0  stop
key 48  0.00 1.19 0.52   0.03 -0.84 0.54   to 13 -2 0  stop
key 62  0.06 1.28 0.50   0.40 0.20 0.89    to 6 0 0
key 74  0.12 1.43 0.51   0.64 0.32 0.70    to 1 1 0
idle 84";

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
