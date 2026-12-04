namespace Game.Scripts.Editor.Battle
{
    /// The misericorde's three thrusts and its riposte, authored from footage of Dark and Darker's rondel dagger
    /// (D:\GameDevelopment\weapons_animations_refs\rondel). The animation build ends by writing the clips from here; the rest, the
    /// block and taking it out stay as the pose library has them.
    internal static class MisericordeAttacks
    {
        public static SwordSpec Spec => s_spec;

        /// Footage frames (60 Hz, played at the game's pace), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Misericorde attack keys. Footage frames (60 Hz; the clips play at the game's pace), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame>] [from <clip suffix>] thrust frames <n> windup <f> active <f> peak <f> title <Name>
# key <frame> grip(x y z) blade(x y z) | aim <frame> grip(x y z) -> the strike point on the crosshair | idle <frame>
# to <bow> <turn right> <lean right> (chest, degrees) | lh <left hand x y z> | reach <share of the arm's length> | stop
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The paths are the third-person footage's; at the peaks the fist sits where
# the first-person footage has it (lower and nearer the middle), the thrust's way out and back shifted with it.

# Attack 1: a wide windup, the fist out to the right and back past the shoulder, the elbow out at shoulder height, the spike dropping from
# upright to level; a thrust ahead and inward onto the crosshair, the chest turning with it. Back along the same line, low, then up.
motion attack1 thrust frames 79 windup 20 active 22 peak 31 title Attack_1
idle 0
key 4  0.365 1.397 0.290  -0.30 0.94 0.15  to 1 8 0 lh -0.18 1.16 0.37
key 8  0.520 1.390 0.060  -0.34 0.77 0.54  to 2 15 0 lh -0.18 1.12 0.38
key 12  0.510 1.440 -0.080  -0.24 0.50 0.83  to 4 22 0 lh -0.18 1.08 0.37
key 16  0.490 1.480 -0.170  -0.16 0.22 0.96  to 6 28 0 lh -0.25 1.06 0.27
key 19  0.470 1.490 -0.110  -0.13 0.14 0.98  to 7 28 0 lh -0.28 1.05 0.20
key 22  0.470 1.490 0.040  -0.23 0.15 0.96  to 8 12 0 lh -0.31 1.05 0.14
key 25  0.450 1.520 0.220  -0.38 0.17 0.91  to 10 -2 0 lh -0.35 1.04 0.05
key 28  0.264 1.572 0.520  -0.47 0.23 0.85  to 12 -22 0 lh -0.36 1.05 -0.06
aim 31  0.120 1.610 0.710  to 12 -38 0 lh -0.38 1.06 -0.15 reach 0.97
key 35  0.209 1.585 0.630  -0.48 0.24 0.84  to 12 -37 0 lh -0.37 1.07 -0.14
key 38  0.308 1.554 0.490  -0.46 0.24 0.85  to 12 -29 0 lh -0.37 1.07 -0.13
key 41  0.387 1.513 0.350  -0.43 0.27 0.86  to 10 -16 0 lh -0.38 1.07 -0.11
key 44  0.429 1.459 0.260  -0.37 0.33 0.87  to 9 -12 0 lh -0.37 1.08 -0.06
key 47  0.440 1.390 0.190  -0.29 0.44 0.85  to 8 -7 0 lh -0.35 1.08 -0.02
key 52  0.410 1.350 0.090  -0.20 0.58 0.79  to 8 -4 0 lh -0.33 1.09 0.04
key 58  0.350 1.330 0.190  -0.17 0.68 0.72  to 7 0 0 lh -0.30 1.12 0.14
key 64  0.292 1.356 0.310  -0.25 0.78 0.57  to 4 1 0 lh -0.26 1.14 0.24
key 70  0.247 1.403 0.350  -0.25 0.89 0.38  to 2 1 0 lh -0.24 1.16 0.30
idle 79

# Attack 2: a straight jab down the middle: the fist folds to the breastbone, the forearm upright, and straightens ahead and up.
motion attack2 after attack1 45 thrust frames 72 windup 17 active 6 peak 20 title Attack_2
idle 0
key 5  0.220 1.410 0.220  -0.16 0.39 0.91  to 8 -8 0 lh -0.38 1.15 0.13
key 9  0.100 1.460 0.220  -0.08 0.20 0.98  to 9 -8 0 lh -0.42 1.12 0.06
key 13  0.060 1.490 0.220  -0.07 0.21 0.97  to 8 -13 0 lh -0.46 1.08 0.01
key 15  0.050 1.510 0.240  -0.07 0.23 0.97  to 8 -16 0 lh -0.45 1.07 -0.03
key 17  0.040 1.543 0.440  -0.08 0.24 0.97  to 9 -29 0 lh -0.44 1.06 -0.08
key 18  0.040 1.574 0.580  -0.09 0.24 0.97  to 8 -32 0 lh -0.43 1.05 -0.09
aim 20  0.030 1.587 0.680  to 8 -38 0 lh -0.42 1.05 -0.12 reach 0.97
key 22  0.040 1.579 0.660  -0.09 0.23 0.97  to 8 -34 0 lh -0.42 1.05 -0.12
key 25  0.050 1.565 0.500  -0.09 0.23 0.97  to 8 -27 0 lh -0.42 1.05 -0.12
key 29  0.080 1.566 0.290  -0.10 0.18 0.98  to 9 -18 0 lh -0.41 1.06 -0.12
key 34  0.080 1.520 0.220  -0.08 0.17 0.98  to 9 -16 0 lh -0.40 1.07 -0.11
key 40  0.150 1.410 0.220  -0.14 0.25 0.96  to 8 -7 0 lh -0.37 1.10 -0.02
key 46  0.200 1.350 0.220  -0.18 0.43 0.88  to 5 -4 0 lh -0.34 1.10 0.09
key 52  0.190 1.350 0.240  -0.13 0.80 0.59  to 3 0 0 lh -0.30 1.11 0.20
key 60  0.220 1.410 0.350  -0.13 0.98 0.18  to 0 1 0 lh -0.26 1.14 0.29
idle 72

# Attack 3: the first thrust again from a shallow windup ahead and to the right (the fist stays in view), held out at the end.
motion attack3 after attack2 34 thrust frames 75 windup 24 active 11 peak 30 title Attack_3
idle 0
key 4  0.200 1.460 0.220  -0.13 0.15 0.98  to 9 -13 0 lh -0.38 1.07 0.01
key 8  0.280 1.450 0.192  -0.20 0.16 0.97  to 8 7 0 lh -0.36 1.07 0.11
key 12  0.360 1.450 0.117  -0.15 0.14 0.98  to 7 22 0 lh -0.33 1.08 0.21
key 16  0.390 1.480 0.090  -0.24 0.17 0.96  to 7 29 0 lh -0.34 1.07 0.19
key 20  0.440 1.480 0.100  -0.28 0.18 0.94  to 8 17 0 lh -0.32 1.06 0.16
key 22  0.460 1.500 0.160  -0.37 0.19 0.91  to 8 4 0 lh -0.32 1.06 0.14
key 25  0.429 1.530 0.260  -0.43 0.18 0.89  to 10 -12 0 lh -0.34 1.06 0.04
key 28  0.326 1.568 0.520  -0.46 0.21 0.86  to 12 -26 0 lh -0.36 1.06 -0.05
aim 30  0.140 1.600 0.670  to 12 -37 0 lh -0.38 1.06 -0.15 reach 0.97
key 32  0.140 1.600 0.700  -0.51 0.25 0.82  to 12 -37 0 lh -0.38 1.06 -0.15 reach 0.97 stop
key 34  0.177 1.614 0.620  -0.42 0.21 0.88  to 12 -35 0 lh -0.37 1.07 -0.13
key 37  0.273 1.587 0.550  -0.48 0.25 0.84  to 12 -33 0 lh -0.36 1.07 -0.10
key 42  0.392 1.516 0.340  -0.38 0.35 0.85  to 10 -17 0 lh -0.36 1.08 -0.05
key 47  0.430 1.390 0.210  -0.29 0.46 0.84  to 8 -7 0 lh -0.35 1.09 0.01
key 52  0.400 1.350 0.160  -0.17 0.55 0.82  to 8 -4 0 lh -0.32 1.12 0.05
key 58  0.360 1.320 0.210  -0.17 0.64 0.75  to 6 0 0 lh -0.29 1.14 0.13
key 64  0.250 1.365 0.360  -0.22 0.81 0.54  to 4 1 0 lh -0.26 1.16 0.22
key 70  0.218 1.404 0.380  -0.19 0.94 0.28  to 1 1 0 lh -0.22 1.18 0.30
idle 75

# Riposte: from the block the fist drops to the ribs on the right and shoots out, the fastest thrust of the four, held out, then home.
motion riposte from _Block thrust frames 44 windup 12 active 8 peak 16 title Riposte
idle 0
key 6  0.440 1.370 -0.080  -0.23 0.16 0.96  to 0 40 0 lh -0.33 1.07 0.36
key 9  0.430 1.370 -0.100  -0.40 0.19 0.90  to 1 27 0 lh -0.29 0.98 0.34
key 11  0.400 1.410 -0.040  -0.46 0.25 0.85  to 5 16 0 lh -0.31 1.03 0.21
key 13  0.400 1.450 0.100  -0.52 0.24 0.82  to 8 10 0 lh -0.34 1.05 0.09
key 14  0.330 1.500 0.250  -0.50 0.22 0.84  to 10 -5 0 lh -0.35 1.05 0.03
key 15  0.210 1.560 0.460  -0.44 0.18 0.88  to 11 -18 0 lh -0.36 1.05 -0.04
aim 16  0.100 1.621 0.660  to 12 -30 0 lh -0.38 1.05 -0.13 reach 0.97
key 17  0.100 1.621 0.690  -0.36 0.18 0.91  to 12 -30 0 lh -0.38 1.05 -0.13 reach 0.97 stop
key 21  0.090 1.632 0.670  -0.33 0.11 0.94  to 10 -35 0 lh -0.38 1.06 -0.09
key 25  0.130 1.623 0.660  -0.36 0.13 0.92  to 8 -35 0 lh -0.39 1.06 -0.06
key 30  0.180 1.549 0.570  -0.41 0.19 0.89  to 8 -25 0 lh -0.40 1.06 -0.05
key 36  0.340 1.340 0.136  -0.35 0.39 0.85  to 7 5 0 lh -0.32 1.03 0.10
key 40  0.280 1.390 0.250  -0.26 0.86 0.43  to 4 4 0 lh -0.26 1.11 0.22
idle 44";

        /// The strike point is the pose library's (65 % of the blade from the guard). In a thrust the spike lies along the forearm:
        /// the grip lies far over in the palm.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Misericorde", Base = "Misericorde", Strike = 0.275f, BladeBase = 0.08f, BladeTip = 0.38f, MaxLean = 60f, LeanEase = 0.6f, Keys = Keys,
            Pace = Dungeon.DungeonWeaponLibrary.FootagePace
        };

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes Misericorde_Attack0-2 and Misericorde_AttackRiposte from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the attacks (keys: a text file while tuning, empty = the keys in the code) and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
