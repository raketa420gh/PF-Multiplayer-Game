namespace Game.Scripts.Editor.Battle
{
    /// The poniard's three stabs and its riposte, authored from footage of Dark and Darker's stiletto dagger
    /// (D:\GameDevelopment\weapons_animations_refs\stiletto). The animation build ends by writing the clips from here; the rest, the
    /// block and taking it out stay as the pose library has them.
    internal static class PoniardAttacks
    {
        public static SwordSpec Spec => s_spec;

        /// Footage frames (60 Hz, played at the game's pace), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Poniard attack keys. Footage frames (60 Hz; the clips play at the game's pace), model space metres: +Z ahead, +X right.
# The poniard is held reverse in the LEFT hand; the keys are the footage mirrored into the right hand (the clips are written mirrored back).
# motion <id> [after <id> <frame>] [from <clip suffix>] thrust frames <n> windup <f> active <f> peak <f> title <Name>
# key <frame> grip(x y z) thumb(x y z): the way the pommel points, the needle runs the other way | aim <frame> grip(x y z) -> the point on the crosshair
# to <bow> <turn right> <lean right> (chest, degrees) | idle <frame>
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The fist holds 32 cm behind the point that strikes; DaD's stiletto is 12 cm longer,
# so the fist goes that much further along the needle and the point keeps the footage's path. Where the first-person footage and the
# third-person one disagree (the second stab is 13 cm lower in the first-person view) the first-person view is followed.

# Attack 1: the fist goes up beside the head, the needle turning from down to ahead, and hangs there with the point in the corner of the
# view; then a stab ahead, inward and down along the needle's own line onto the crosshair, the forearm upright under the fist.
motion attack1 thrust frames 86 windup 24 active 8 peak 28 title Attack_1
idle 0
key 5  0.240 1.660 0.360  0.14 0.80 -0.59  to 0 -1 0
key 9  0.260 1.780 0.300  0.22 0.45 -0.86  to 2 1 0
key 13  0.260 1.830 0.270  0.31 0.16 -0.94  to 2 3 0
key 22  0.250 1.840 0.260  0.33 0.13 -0.94  to 4 6 0 stop
key 24  0.250 1.860 0.360  0.38 0.24 -0.89  to 6 -4 0
key 26  0.220 1.850 0.500  0.69 0.56 -0.46  to 7 -13 0
aim 28  0.185 1.840 0.610  to 8 -22 0
key 30  0.167 1.832 0.670  0.52 0.51 -0.69  to 9 -27 0
key 32  0.170 1.835 0.650  0.53 0.52 -0.67  to 10 -25 0
key 35  0.190 1.850 0.520  0.36 0.30 -0.88  to 10 -21 0
key 38  0.220 1.860 0.420  0.33 0.20 -0.92  to 8 -18 0
key 43  0.250 1.840 0.300  0.30 0.12 -0.95  to 5 -10 0
key 50  0.260 1.790 0.260  0.32 0.15 -0.94  to 2 0 0
key 58  0.270 1.700 0.300  0.27 0.50 -0.82  to 1 -1 0
key 66  0.250 1.600 0.360  0.18 0.82 -0.54  to 0 -1 0
idle 78
idle 86

# Attack 2: from the first stab's way back the fist goes out past the edge of the view at eye height, the needle level and pointing in;
# a level stab in from the side, the back of the hand to the eye.
motion attack2 after attack1 40 thrust frames 81 windup 21 active 9 peak 26 title Attack_2
idle 0
key 4  0.270 1.800 0.260  0.30 0.10 -0.95  to 1 4 0
key 9  0.280 1.720 0.230  0.33 0.05 -0.94  to 1 11 0
key 18  0.270 1.710 0.240  0.34 0.05 -0.94  to 4 13 0 stop
key 21  0.260 1.700 0.360  0.38 0.08 -0.92  to 6 5 0
key 23  0.220 1.680 0.520  0.69 0.03 -0.73  to 7 -9 0
key 25  0.180 1.655 0.660  0.56 -0.05 -0.83  to 8 -23 0
aim 26  0.164 1.647 0.700  to 9 -30 0
key 28  0.170 1.650 0.680  0.53 -0.06 -0.84  to 9 -28 0
key 30  0.190 1.660 0.610  0.59 -0.03 -0.80  to 11 -25 0
key 33  0.210 1.680 0.500  0.40 0.10 -0.91  to 11 -18 0
key 36  0.250 1.700 0.400  0.40 0.10 -0.91  to 9 -13 0
key 41  0.280 1.700 0.280  0.40 0.10 -0.91  to 6 -7 0
key 47  0.280 1.660 0.280  0.38 0.30 -0.87  to 3 -4 0
key 54  0.260 1.600 0.340  0.30 0.70 -0.65  to 1 -3 0
idle 68
idle 81

# Attack 3: the fist comes down past the face and across to the other collarbone, the forearm level along the bottom of the view, the
# needle ahead and up; a stab ahead and up into the crosshair, held there, then back across low and up into the rest.
motion attack3 after attack2 41 thrust frames 83 windup 23 active 13 peak 29 title Attack_3
idle 0
key 4  0.200 1.660 0.340  0.20 0.08 -0.98  to 3 -6 0
key 8  0.060 1.600 0.400  0.00 -0.00 -1.00  to 2 -7 0
key 12  -0.060 1.570 0.380  -0.18 -0.12 -0.98  to 2 -11 0
key 16  -0.090 1.560 0.340  -0.20 -0.24 -0.95  to 4 -18 0
key 21  -0.090 1.560 0.330  -0.22 -0.26 -0.94  to 8 -25 0 stop
key 23  -0.080 1.580 0.440  -0.25 -0.28 -0.93  to 9 -26 0
key 25  -0.070 1.600 0.560  -0.22 -0.22 -0.95  to 9 -27 0
key 27  -0.065 1.605 0.660  -0.20 -0.20 -0.96  to 10 -28 0
aim 29  -0.064 1.605 0.690  to 10 -29 0
key 32  -0.064 1.605 0.690  -0.20 -0.20 -0.96  to 11 -28 0 stop
key 35  -0.070 1.600 0.630  -0.22 -0.22 -0.95  to 11 -22 0
key 39  -0.110 1.580 0.470  -0.20 -0.34 -0.92  to 10 -14 0
key 43  -0.130 1.520 0.360  -0.05 -0.40 -0.91  to 8 -9 0
key 48  -0.110 1.460 0.300  -0.10 -0.10 -0.99  to 4 -7 0
key 54  0.030 1.400 0.280  -0.05 0.50 -0.86  to 2 -5 0
key 61  0.170 1.400 0.320  0.10 0.90 -0.42  to 0 -2 0
idle 74
idle 83

# Riposte: the third stab from the block: the fist drops from before the eye across to the collarbone, the needle turning from across
# the face to ahead, and stabs up into the crosshair.
motion riposte from _Block thrust frames 77 windup 20 active 10 peak 25 title Riposte
idle 0
key 6  0.040 1.660 0.340  0.65 0.70 -0.28  to 0 -2 0
key 10  -0.040 1.600 0.340  0.36 0.60 -0.72  to 1 -6 0
key 14  -0.090 1.560 0.330  -0.05 -0.00 -1.00  to 3 -14 0
key 18  -0.090 1.560 0.330  -0.22 -0.24 -0.94  to 6 -22 0 stop
key 20  -0.080 1.580 0.460  -0.25 -0.28 -0.93  to 7 -23 0
key 22  -0.070 1.600 0.580  -0.22 -0.22 -0.95  to 8 -26 0
key 24  -0.065 1.605 0.670  -0.20 -0.20 -0.96  to 8 -28 0
aim 25  -0.064 1.605 0.690  to 9 -28 0
key 28  -0.064 1.605 0.690  -0.20 -0.20 -0.96  to 9 -27 0 stop
key 31  -0.070 1.600 0.620  -0.22 -0.22 -0.95  to 10 -21 0
key 35  -0.110 1.580 0.460  -0.20 -0.34 -0.92  to 10 -14 0
key 39  -0.130 1.520 0.360  -0.05 -0.40 -0.91  to 8 -9 0
key 44  -0.110 1.460 0.300  -0.10 -0.10 -0.99  to 4 -7 0
key 50  0.030 1.400 0.280  -0.05 0.50 -0.86  to 1 -4 0
key 57  0.170 1.400 0.320  0.10 0.90 -0.42  to 0 -2 0
idle 69
idle 77";

        /// Held reverse in the left hand: authored in the right one from the footage mirrored, the clips are written mirrored. The
        /// socket's way ahead is the thumb's, to the pommel; the needle runs the other way, so the blade and the strike point are negative.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Poniard", Base = "Poniard", Strike = -0.32f, BladeBase = -0.07f, BladeTip = -0.35f, IsLeftHanded = true, Keys = Keys,
            Pace = Dungeon.DungeonWeaponLibrary.FootagePace
        };

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes Poniard_Attack0-2 and Poniard_AttackRiposte from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the attacks (keys: a text file while tuning, empty = the keys in the code) and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
