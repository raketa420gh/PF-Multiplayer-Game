using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The Zweihander's keyed motions: taking it out, the rest pose and the block up and down. Its attacks and riposte are
    /// captured whole-body from the footage (Docs/Tasks/WeaponAnimations/zweihander, FootageMocap.Bake).
    internal static class ZweihanderMotions
    {
        public static SwordSpec Spec => s_spec;

        private const float Guard = 0.07f;
        private const float Tip = 1.43f;

        /// Clip frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Zweihander keys. Clip frames (60 Hz), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame|end>] [thrust] [back] frames <n> [windup <f> active <f> peak <f>] [shown <f>] title <Name>
# key <frame> grip(x y z) blade(x y z) | aim <frame> grip(x y z) -> strike point on the crosshair | idle <frame>
# to <bow> <turn right> <lean right> | el/le <right/left elbow x y z> | ed <edge x y z> | lh <left hand off the hilt, x y z> | hard <w> | stop
# reach <share>: the right fist that share of the arm's full length from the shoulder (1 = the elbow all but straight), the grip only says which way
# body <frame> [h dx dy dz yaw [pitch]] [lf dx dz [yaw [heel]]] [rf dx dz [yaw [heel]]]: the hips off the stance (metres) and the pelvis
#   turned right / pitched forward (degrees), each foot off its stance, turned right, its heel raised. From the third-person footage;
#   the keys above stay as the eyes see them, the eyes ride with the body.
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The right fist is under the guard, the left one 22 cm behind it.

# Rest: the fists before the chin, the blade laid back over the right shoulder, its flat to the view.
motion idle thrust frames 1 title Idle
key 0  0.055 1.485 0.43   0.105 0.86 -0.495   to 0 22 0   ed -1 0.12 0  el 0.36 1.28 0.20  le -0.30 1.15 0.25
key 1  0.055 1.485 0.43   0.105 0.86 -0.495   to 0 22 0   ed -1 0.12 0  el 0.36 1.28 0.20  le -0.30 1.15 0.25

# Taking it out: the right hand goes over the right shoulder for the hilt, draws the sword forward, the left hand meets it.
motion equip thrust frames 54 shown 13 title Equip
key 0   0.26 1.10 0.22   0.20 0.90 0.30    to 0 0 0     lh -0.24 1.08 0.22
key 6   0.34 1.45 0.10   0.30 0.80 -0.50   to -2 12 0   lh -0.24 1.08 0.24
key 12  0.28 1.72 -0.08  0.10 0.50 -0.86   to -4 22 0   lh -0.24 1.10 0.26
key 18  0.20 1.75 0.33   0.25 0.55 -0.80   to -2 22 0   lh -0.20 1.15 0.30
key 22  0.19 1.66 0.36   0.35 0.65 -0.68   to 0 22 0    lh -0.10 1.22 0.36
key 26  0.12 1.60 0.38   0.50 0.75 -0.40   to 0 22 0    lh 0.02 1.34 0.44
key 31  0.08 1.52 0.41   0.40 0.85 -0.35   to 0 22 0
key 38  0.06 1.49 0.43   0.25 0.90 -0.36   to 0 22 0
idle 54

# Block: the hilt goes up by the right temple, the point ahead and a little left and down across the view.
motion block thrust frames 14 title Block
idle 0
key 4   0.08 1.50 0.42  -0.25 0.95 -0.10   to 0 18 0
key 8   0.12 1.60 0.40  -0.75 0.50 0.35    to 0 12 0
key 11  0.15 1.73 0.38  -0.60 0.00 0.80    to 0 8 0
key 14  0.15 1.78 0.37  -0.25 -0.16 0.955  to 0 6 0    ed 0.2 0.95 0.2

motion blockLower after block end thrust frames 20 title Block_Lower
idle 0
key 6   0.16 1.66 0.39  -0.90 0.00 0.40    to 0 10 0
key 10  0.12 1.53 0.41  -0.80 0.50 0.20    to 0 15 0
key 14  0.08 1.49 0.42  -0.30 0.93 -0.10   to 0 19 0
idle 20";

        private static readonly Color s_steel = new Color(0.62f, 0.64f, 0.68f);
        private static readonly Color s_iron = new Color(0.3f, 0.3f, 0.32f);
        private static readonly Color s_leather = new Color(0.2f, 0.13f, 0.09f);

        /// 1.8 m from the pommel to the point, 1.36 m of it the blade; the parrying lugs end the ricasso.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Zweihander", Base = "ArmingSword", Strike = 1.15f, BladeBase = Guard + 0.02f, BladeTip = Tip, OffHand = 0.22f, MaxLean = 42f, Keys = Keys, Pace = Dungeon.DungeonWeaponLibrary.FootagePace, Model = "Zweihander",
            Mock = new[]
            {
                (new Vector3(0f, 0f, -0.13f), new Vector3(0.03f, 0.034f, 0.4f), s_leather),
                (new Vector3(0f, 0f, -0.35f), new Vector3(0.05f, 0.05f, 0.05f), s_iron),
                (new Vector3(0f, 0f, Guard), new Vector3(0.014f, 0.42f, 0.014f), s_iron),
                (new Vector3(0f, 0f, Guard + 0.005f), new Vector3(0.1f, 0.04f, 0.01f), s_iron),
                (new Vector3(0f, 0f, Guard + 0.085f), new Vector3(0.008f, 0.032f, 0.17f), s_steel),
                (new Vector3(0f, 0f, Guard + 0.17f), new Vector3(0.008f, 0.15f, 0.025f), s_steel),
                (new Vector3(0f, 0f, (Guard + 0.17f + Tip - 0.06f) * 0.5f), new Vector3(0.006f, 0.044f, Tip - 0.06f - Guard - 0.17f), s_steel),
                (new Vector3(0f, 0f, Tip - 0.03f), new Vector3(0.005f, 0.026f, 0.06f), s_steel)
            }
        };

        /// The motions as keyed: the weapon's definition takes its timings and rough poses from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the motions (keys: a text file while tuning, empty = the keys in the code) and writes data.js of the review page.
        public static string Build(string keys, string folder) => SwordFootage.Build(s_spec, keys, folder);

        /// Solves the motions and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
