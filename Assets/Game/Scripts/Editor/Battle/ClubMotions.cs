using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// The Club's keyed motions: taking it out, the rest pose and the block up and down. Its attacks and riposte are captured
    /// whole-body from the footage (Docs/Tasks/WeaponAnimations/club, FootageMocap.Bake). The right hand swings it alone; the
    /// left one is free and braces the head in the block.
    internal static class ClubMotions
    {
        public static SwordSpec Spec => s_spec;

        public const float Back = -0.1f;
        public const float Tip = 0.635f;

        /// Clip frames (60 Hz), model space metres: +Z ahead, +X right. See SwordFootage.Parse for the words.
        private const string Keys = @"# Club keys. Clip frames (60 Hz), model space metres: +Z ahead, +X right.
# motion <id> [after <id> <frame|end>] [thrust] frames <n> [windup <f> active <f> peak <f>] [shown <f>] title <Name>
# key <frame> grip(x y z) club(x y z) | aim <frame> grip(x y z) -> strike point on the crosshair | idle <frame>
# to <bow> <turn right> <lean right> | el <right elbow x y z> | ed <where the knuckles face x y z> | lh <left hand, off the club, x y z> | hard <w> | stop
# reach <share>: the fist that share of the arm's full length from the shoulder (1 = the elbow all but straight), the grip only says which way
# tw <-1..1>: the arm's turn about itself, so the palm rolls round the haft through the swing (palm up in a forehand, over as the club runs out)
# body <frame> [h dx dy dz yaw [pitch]] [lf dx dz [yaw [heel]]] [rf dx dz [yaw [heel]]]: the hips off the stance (metres) and the pelvis
#   turned right / pitched forward (degrees), each foot off its stance, turned right, its heel raised. From the third-person footage;
#   the keys above stay as the eyes see them, the eyes ride with the body.
# Shoulders ~ (+-0.17, 1.46, 0.0), eye (0, 1.67, 0.115). The right fist holds the grip; every motion is a 'thrust': a round club has no edge to lead.

# Rest: the club upright before the right side of the chest, leaning ahead; the left hand open by the ribs.
motion idle thrust frames 1 title Idle
key 0  0.21 1.20 0.42  -0.07 0.90 0.43   to 0 16 0   lh -0.16 1.20 0.32
key 1  0.21 1.20 0.42  -0.07 0.90 0.43   to 0 16 0   lh -0.16 1.20 0.32

# Taking it out: from the right hip the head comes up ahead and over to the rest.
motion equip thrust frames 28 shown 6 title Equip
key 0   0.30 0.96 0.16   0.15 -0.75 0.64   to 0 4 0    lh -0.22 1.06 0.22
key 7   0.33 1.02 0.30   0.05 0.10 0.99    to 0 8 0    lh -0.22 1.08 0.24
key 13  0.34 1.14 0.40  -0.32 0.66 0.68    to 0 12 0   lh -0.20 1.14 0.28
key 20  0.26 1.19 0.42  -0.16 0.86 0.48    to 0 15 0   lh -0.17 1.19 0.31
idle 28

# Block: the right fist goes up by the right temple, the head comes down ahead to the left onto the open left palm.
motion block thrust frames 12 title Block
idle 0
key 4   0.22 1.42 0.42  -0.50 0.80 0.33   to 0 14 0   lh -0.18 1.32 0.40
key 8   0.20 1.62 0.39  -0.85 0.20 0.49   to 0 12 0   lh -0.30 1.44 0.50
key 12  0.19 1.74 0.37  -0.75 -0.30 0.59  to 0 10 0   lh -0.24 1.53 0.62

motion blockLower after block end thrust frames 12 title Block_Lower
idle 0
key 4   0.20 1.62 0.39  -0.85 0.20 0.49   to 0 12 0   lh -0.30 1.42 0.48
key 8   0.22 1.42 0.42  -0.50 0.80 0.33   to 0 14 0   lh -0.20 1.30 0.40
idle 12";

        private static readonly Color s_wood = new Color(0.3f, 0.2f, 0.14f);
        private static readonly Color s_leather = new Color(0.22f, 0.1f, 0.08f);

        /// 0.79 m from the butt to the head's end (DaD's mesh), 63.5 cm of it ahead of the fist; the head is 10.5 cm thick, the hitbox ends at the tip. At full reach the haft lies over in the palm, in line with the forearm, and in a swing
        /// the fist is free on the round haft: it lies over early, slides a little and rolls round it. The left hand is never on the grip: OffHand only lets the left arm be keyed.
        private static readonly SwordSpec s_spec = new SwordSpec
        {
            Prefix = "Club", Base = "ArmingSword", Strike = 0.62f, BladeBase = 0.12f, BladeTip = Tip, OffHand = 0.14f, MaxLean = 55f, LeanEase = 0.6f, MaxSlide = 0.05f, Keys = Keys, Model = "Club", Pace = Dungeon.DungeonWeaponLibrary.FootagePace,
            Mock = new[]
            {
                (new Vector3(0f, 0f, (Back + 0.1f) * 0.5f), new Vector3(0.04f, 0.04f, 0.1f - Back), s_leather),
                (new Vector3(0f, 0f, 0.3f), new Vector3(0.055f, 0.055f, 0.4f), s_wood),
                (new Vector3(0f, 0f, (0.5f + Tip) * 0.5f), new Vector3(0.09f, 0.09f, Tip - 0.5f), s_wood)
            }
        };

        /// The motions as keyed: the weapon's definition takes its rest, taking out and block from them.
        public static SwordMotion[] Read() => SwordFootage.Read(s_spec);

        /// Writes the weapon's game clips from the keys (see SwordFootage.Bake).
        public static string Bake() => SwordFootage.Bake(s_spec, false);

        /// Solves the motions (keys: a text file while tuning, empty = the keys in the code) and writes data.js of the review page.
        public static string Build(string keys, string folder) => SwordFootage.Build(s_spec, keys, folder);

        /// Solves the motions and renders frames of them, see SwordFootage.Run.
        public static string Run(string keys, string folder, string shots, string views, int size) => SwordFootage.Run(s_spec, keys, folder, shots, views, size);
    }
}
