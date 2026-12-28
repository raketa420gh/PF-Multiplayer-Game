using System;
using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Battle;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// Full weapon catalog for the dungeon. The first four entries keep the battle scene's slot layout intact.
    internal static class DungeonWeaponLibrary
    {
        public const string Fists = "Fists";
        public const string SwordShield = "SwordShield";
        public const string Bow = "Bow";
        public const string SwordShieldLeft = "SwordShieldLeft";
        public const string ArmingSword = "ArmingSword";
        public const string BattleAxe = "BattleAxe";
        public const string Crossbow = "Crossbow";
        public const string Staff = "Staff";
        public const string MaceShield = "MaceShield";
        public const string Spellbook = "Spellbook";
        public const string RatBite = "RatBite";
        public const string MorningStar = "MorningStar";
        public const string SwordEcu = "SwordEcu";
        public const string MaceEcu = "MaceEcu";
        public const string VikingSword = "VikingSword";
        public const string VikingShield = "VikingShield";
        public const string VikingEcu = "VikingEcu";
        public const string Torch = "Torch";
        public const string Misericorde = "Misericorde";
        public const string MisericordeShield = "MisericordeShield";
        public const string MisericordeEcu = "MisericordeEcu";
        public const string Poniard = "Poniard";
        public const string FistsShield = "FistsShield";
        public const string FistsEcu = "FistsEcu";
        public const string Zweihander = "Zweihander";
        public const string Club = "Club";
        public const string ClubShield = "ClubShield";
        public const string ClubEcu = "ClubEcu";
        /// Monster weapon: the arming sword as a skeleton swings it (SkeletonSwordMotions).
        public const string SkeletonSword = "SkeletonSword";
        public const string FlangedMace = "FlangedMace";
        public const string FlangedMaceShield = "FlangedMaceShield";
        public const string FlangedMaceEcu = "FlangedMaceEcu";
        public const string WarMaul = "WarMaul";
        /// Monster weapon: the crossbow held low at the belly.
        public const string SkeletonCrossbow = "SkeletonCrossbow";
        /// Monster weapon: the magic staff of the skeleton mage, held out through its cast and raised overhead while its beam holds.
        public const string SkeletonStaff = "SkeletonStaff";
        public const string Spear = "Spear";
        public const string Falchion = "Falchion";
        public const string FalchionShield = "FalchionShield";
        public const string FalchionEcu = "FalchionEcu";
        public const string Halberd = "Halberd";
        public const string Pitchfork = "Pitchfork";
        public const string Quarterstaff = "Quarterstaff";
        /// How much lower than a player a skeleton holds its crossbow.
        private const float SkeletonCrossbowDrop = 0.3f;
        /// The bolt's tip at the front of the tiller groove, in the crossbow's own space (DungeonWeaponPrefabBuilder.BuildCrossbow).
        private static readonly Vector3 s_crossbowMuzzle = new(0f, 0.012f, 0.56f);

        /// Seconds of clip per second of Dark and Darker footage, see Footage.
        public const float FootagePace = 0.75f;
        /// Arming sword strike point from the grip: where the swings were solved before the blade was cut to real size.
        public const float ArmingStrike = 0.627f;
        private const float AxeHead = 0.8f;
        /// A long axe is held at the butt with the off hand, this far down the haft from the main hand.
        private const float AxeGrip = -0.42f;
        private const float Frame = 1f / BattleAnimationBuilder.FrameRate;
        /// A frame of 60 fps footage of Dark and Darker. A fight there runs at full pace and ours at the base action
        /// speed of the fighters, so a clip is that much shorter than what it is copied from.
        private const float Footage = FootagePace * Frame;
        /// How much lower on the screen than in the footage the raised bare fists of the block are held.
        private const float RaisedFistDrop = 0.27f;
        private const float StaffHands = -0.55f;
        private const float StaffReach = -0.62f;
        private const float StaffBlockHands = -0.5f;
        /// The fingers' stretch muscles at their limit, -1, past the closed fist of every grip (BattleAnimationBuilder.FingerCurl).
        private const float StaffClench = -1f / 6f;
        private const float StaffLean = 65f;
        private const float StaffButt = -0.9f;
        private const float StaffButtEnd = -1.2f;
        /// From the spine of the shut book to its fore-edge: one hand holds each.
        private const float BookWidth = 0.17f;
        /// The book taken out shut opens on the palm at frame 24 of the footage (D:\spellbook_show_hide_animation.mp4, 156-200),
        /// the one put away is shut by frame 13 of its 36 (440-476) and gone below the view at 33.
        public const float BookEquipOpen = 24f * Frame;
        public const float BookUnequipShut = 13f * Frame;
        /// A weapon taken out from over the shoulder is in the hand there by this time; the whole draw takes DrawTime.
        private const float DrawReach = 13f * Frame;
        private const float DrawTime = 36f * Frame;
        /// The right arm of a draw over the shoulder: elbow, hand and the haft's elevation (over 90 = leant back). The shield
        /// arm does the same mirrored.
        private static readonly (float time, Vector3 elbow, Vector3 hand, float elevation, float slope)[] s_overShoulder =
        {
            (6f * Frame, Cm(40f, 1.3f, -15f), Cm(32f, 1.55f, 5f), 85f, 1f),
            (10f * Frame, Cm(45f, 1.55f, -12f), Cm(30f, 1.85f, -22f), 160f, 1f),
            // The elbow up by the shoulder, the forearm back over it, the fist behind the shoulder thumb down, as a hand
            // closes on a haft there: thumb up wrung the forearm past its limit. The head hangs behind the back.
            (DrawReach, Cm(38f, 1.7f, -5f), Cm(18f, 1.78f, -30f), -89f, 0.5f),
            // Forward past the side of the head, the head swung up behind it.
            (18f * Frame, Cm(50f, 1.55f, -20f), Cm(25f, 1.75f, -5f), 130f, 1f),
            (26f * Frame, Cm(35f, 1.3f, -8f), Cm(25f, 1.5f, 25f), 95f, 1f)
        };

        /// Catalog order = combat catalog index. Battle prefab slots 1-4 map to the first four entries; monsters find their
        /// weapon by name.
        public static readonly string[] CatalogOrder =
        {
            SwordShield, Bow, SwordShieldLeft, Fists, ArmingSword, BattleAxe, Crossbow, Staff, MaceShield, Spellbook, RatBite, MorningStar, SwordEcu, MaceEcu, VikingSword, VikingShield, VikingEcu, Torch, Misericorde, MisericordeShield, MisericordeEcu, Poniard,
            FistsShield, FistsEcu, Zweihander, Club, ClubShield, ClubEcu, SkeletonSword, FlangedMace, FlangedMaceShield, FlangedMaceEcu, SkeletonCrossbow, WarMaul, SkeletonStaff, Spear, Falchion, FalchionShield, FalchionEcu, Halberd, Pitchfork, Quarterstaff
        };

        private static readonly string[] s_drawnOverShoulder = { ArmingSword, BattleAxe, Staff, VikingSword, Misericorde, Poniard };

        /// How deep in the fist the swings have a haft, metres from the wrist (palmDepth of the captures' weapon.json).
        private const float SwingPalm = 0.085f;

        /// One-handed weapons that still come from over the shoulder, with a shield too (the user, 2026-12-26).
        private static readonly string[] s_keptOverShoulder = { MorningStar, MaceShield, MaceEcu, FlangedMace, FlangedMaceShield, FlangedMaceEcu };

        /// The entry whose shield is the model of a shield item, by its ShieldIndex: the round shield, the écu.
        public static readonly string[] ShieldModels = { SwordShield, SwordEcu };

        /// Shield items by ShieldIndex: their names and the entries their block, rest and carry come from.
        private static readonly (string name, Func<WeaponDefinition> create)[] s_shields =
        {
            ("Round Shield", BattleAnimationLibrary.CreateSwordShield),
            ("Écu", CreateEcu)
        };

        /// Every one-handed weapon and its entries with each shield in the off hand, by ShieldIndex. A pair swings and
        /// ripostes as the weapon does alone and blocks as the shield does (see WithShield): a new one-handed weapon only
        /// needs a line here.
        public static readonly (string weapon, Func<WeaponDefinition> create, string[] withShield)[] ShieldPairs =
        {
            (ArmingSword, CreateArmingSword, new[] { SwordShield, SwordEcu }),
            (MorningStar, CreateMorningStar, new[] { MaceShield, MaceEcu }),
            (VikingSword, CreateVikingSword, new[] { VikingShield, VikingEcu }),
            (Misericorde, CreateMisericorde, new[] { MisericordeShield, MisericordeEcu }),
            (Club, CreateClub, new[] { ClubShield, ClubEcu }),
            (FlangedMace, CreateFlangedMace, new[] { FlangedMaceShield, FlangedMaceEcu }),
            (Falchion, CreateFalchion, new[] { FalchionShield, FalchionEcu }),
            // A shield with the main hand empty (DaD): the right hook alone and the shield's block.
            (Fists, CreateFists, new[] { FistsShield, FistsEcu })
        };

        /// Catalog entries that play another entry's clips (its prefix) with a model, reach and damage of their own.
        /// Their definitions keep the timings of the source, otherwise the shared clips would not match, and their blade
        /// has to cover the strike point of the source, which is what the clips bring to the crosshair.
        private static readonly (string name, string source, string displayName)[] s_variants =
        {
            (RatBite, Fists, "Rat Bite")
        };

        /// DaD's Impact Power of the weapon's blows and Impact Resistance of its guard (Weapons wiki, patch 6.13): a blow lighter than the
        /// guard, as heavy or heavier gives a weak, mid or heavy block reaction. Props are broken by the same power:
        /// hits to break = ceil(endurance / (power - resistance)).
        private static readonly Dictionary<string, (int impact, int stability)> s_force = new()
        {
            ["Bare Hands"] = (1, 1), ["Spellbook"] = (1, 3), ["Rat Bite"] = (1, 1), ["Arming Sword"] = (3, 3), ["Morning Star"] = (5, 3), ["Magic Staff"] = (4, 3),
            ["Round Shield"] = (1, 4), ["Écu"] = (1, 5), ["Battle Axe"] = (4, 4), ["Bow"] = (3, 3), ["Crossbow"] = (4, 4),
            ["Viking Sword"] = (3, 3), ["Torch"] = (2, 1), ["Misericorde"] = (2, 3), ["Poniard"] = (2, 3), ["Zweihander"] = (4, 4), ["Club"] = (4, 3),
            ["Skeleton Sword"] = (3, 3), ["Flanged Mace"] = (4, 3), ["Skeleton Crossbow"] = (4, 4), ["War Maul"] = (6, 4), ["Skeleton Staff"] = (4, 3),
            ["Spear"] = (4, 4), ["Falchion"] = (4, 3), ["Halberd"] = (5, 4), ["Pitchfork"] = (4, 3), ["Quarterstaff"] = (4, 4)
        };

        /// Our swings run the clips of Dark and Darker at this share of their length, so its gaps between events are cut the same way.
        private const float ClipShare = 0.75f;
        /// The index of the riposte in the chain table.
        public const int RiposteChain = -1;

        /// Seconds of the DaD montages from the end of the hit window to Attack.Transition, when the next swing takes over, and to
        /// ComboWindow.Close. The last swing of a series has none; weapons DaD does not have take the nearest one's.
        private static readonly Dictionary<string, (float transition, float close)[]> s_chains = new()
        {
            ["Arming Sword"] = new[] { (0.234f, 0.527f), (0.376f, 0.703f) },
            ["Viking Sword"] = new[] { (0.234f, 0.527f), (0.376f, 0.703f) },
            ["Falchion"] = new[] { (0.384f, 0.791f), (0.404f, 0.764f) },
            ["Flanged Mace"] = new[] { (0.140f, 0.492f), (0.146f, 0.519f) },
            ["Club"] = new[] { (0.237f, 0.560f), (0.262f, 0.649f) },
            ["Morning Star"] = new[] { (0.200f, 0.482f), (0.200f, 0.482f) },
            ["Halberd"] = new[] { (0.179f, 0.616f), (0.267f, 0.687f) },
            ["Battle Axe"] = new[] { (0.293f, 0.743f), (0.293f, 0.743f) },
            ["Zweihander"] = new[] { (0.334f, 0.768f), (0.567f, 0.840f) },
            ["War Maul"] = new[] { (0.034f, 0.484f), (0.267f, 0.717f) },
            ["Spear"] = new[] { (0.278f, 0.486f), (0.319f, 0.727f) },
            ["Pitchfork"] = new[] { (0.278f, 0.486f) },
            ["Quarterstaff"] = new[] { (0.271f, 0.561f), (0.357f, 0.673f), (0.358f, 0.673f) },
            ["Misericorde"] = new[] { (0.115f, 0.322f), (0.230f, 0.450f) },
            ["Poniard"] = new[] { (0.115f, 0.322f), (0.230f, 0.450f) },
            ["Magic Staff"] = new[] { (0.286f, 0.600f) }
        };

        private static readonly Dictionary<string, (float transition, float close)> s_riposteChains = new()
        {
            ["Spear"] = (0.355f, 0.697f), ["Quarterstaff"] = (0.363f, 0.639f), ["Magic Staff"] = (0.465f, 0.573f), ["Misericorde"] = (0.077f, 0.294f), ["Poniard"] = (0.077f, 0.294f)
        };

        /// Clip seconds after the hit window before a queued swing takes over and until the button no longer queues it; close 0 = as authored.
        /// A riposte DaD chains nothing to goes on like the first swing.
        public static (float delay, float close) Chain(string displayName, int index)
        {
            string weapon = displayName.Split(" & ")[0];

            if (!s_chains.TryGetValue(weapon, out (float transition, float close)[] chains) || index >= chains.Length)
                return default;

            (float transition, float close) = index != RiposteChain ? chains[index]
                : s_riposteChains.TryGetValue(weapon, out (float, float) riposte) ? riposte : chains[0];

            return (transition * ClipShare, close * ClipShare);
        }

        /// Real seconds of the weak, mid and heavy block reactions of DaD: a round shield recovers a little sooner than the rest.
        public static Vector3 BlockReactions(string displayName)
        {
            return displayName.EndsWith("Round Shield") ? new Vector3(0.4f, 0.8f, 1.2f) : new Vector3(0.45f, 0.9f, 1.3f);
        }

        /// A weapon with a shield hits with the weapon's Impact and blocks with the shield's Stability.
        public static (int impact, int stability) Force(string displayName)
        {
            string[] parts = displayName.Split(" & ");
            (int impact, int stability) force = s_force.TryGetValue(parts[0], out (int, int) found) ? found : (3, 3);

            return parts.Length > 1 ? (force.impact, s_force[parts[1]].stability) : force;
        }

        /// The entries a one-handed weapon is fought with per shield in the off hand, by ShieldIndex; null for the rest.
        public static string[] WithShield(string weapon)
        {
            foreach ((string name, Func<WeaponDefinition> _, string[] withShield) in ShieldPairs)
            {
                if (name == weapon)
                    return withShield;
            }

            return null;
        }

        public static string SharedPrefix(string name)
        {
            if (name == SwordShieldLeft)
                return SwordShield;

            foreach ((string variant, string source, string _) in s_variants)
            {
                if (variant == name)
                    return source;
            }

            return name;
        }

        /// Display name of the definition a variant entry is built from; null for entries with clips of their own.
        public static string VariantName(string name)
        {
            foreach ((string variant, string _, string displayName) in s_variants)
            {
                if (variant == name)
                    return displayName;
            }

            return null;
        }

        public static bool IsVariant(WeaponDefinition definition)
        {
            foreach ((string _, string _, string displayName) in s_variants)
            {
                if (displayName == definition.DisplayName)
                    return true;
            }

            return false;
        }

        public static WeaponDefinition[] CreateAll()
        {
            List<WeaponDefinition> all = new()
            {
                CreateBow(),
                CreateFists(),
                CreateArmingSword(),
                CreateBattleAxe(),
                CreateCrossbow(),
                CreateStaff(),
                CreateSpellbook(),
                CreateRatBite(),
                CreateMorningStar(),
                CreateVikingSword(),
                CreateTorch(),
                CreateMisericorde(),
                CreatePoniard(),
                CreateZweihander(),
                CreateClub(),
                CreateSkeletonSword(),
                CreateFlangedMace(),
                CreateCrossbow(SkeletonCrossbow, "Skeleton Crossbow", SkeletonCrossbowDrop),
                CreateWarMaul(),
                CreateSkeletonStaff(),
                CreateSpear(),
                CreateFalchion(),
                CreateHalberd(),
                CreatePitchfork(),
                CreateQuarterstaff()
            };

            // Every weapon of the hands without a draw of its own is taken out from over the shoulder; belt items come up from the
            // hip (BattleAnimationLibrary.HoldDrawKeys).
            foreach (WeaponDefinition weapon in all)
            {
                if (weapon.EquipVia.Count > 0 || Array.IndexOf(s_drawnOverShoulder, weapon.Prefix) < 0)
                    continue;

                weapon.EquipVia = OverShoulder(weapon.Idle);
                weapon.EquipShown = DrawReach;
            }

            // Every pair is built from a definition of its own: WithShield changes the poses it is given.
            foreach ((string _, Func<WeaponDefinition> create, string[] withShield) in ShieldPairs)
            {
                for (int i = 0; i < withShield.Length; i++)
                    all.Add(WithShield(create(), s_shields[i].create(), withShield[i], s_shields[i].name));
            }

            // What a fighter carries rocks with the run and breathes at rest; monsters have idles of their own.
            foreach (WeaponDefinition weapon in all.Where(weapon => weapon.IdleSway == 0f && weapon.Prefix != RatBite && !weapon.Prefix.StartsWith("Skeleton")))
                weapon.IdleSway = weapon.Kind == WeaponKind.Ranged ? 1.5f : 2.5f;

            // Every take-out lasts FighterAnimComponent.EquipDuration (the user, 2026-12-07). A one-handed weapon comes straight up
            // from below the view instead of over the shoulder, but for the maces; the rest keep their draw, retimed. The book keeps its
            // own: its opening is timed to its clip.
            foreach (WeaponDefinition weapon in all.Where(weapon => !weapon.IsHeldAcross))
            {
                bool isKept = Array.IndexOf(s_keptOverShoulder, weapon.Prefix) >= 0;

                if (weapon.Kind == WeaponKind.OneHanded && !isKept)
                {
                    LiftFromBelow(weapon);

                    continue;
                }

                if (isKept)
                    PutBack(weapon);

                Retime(weapon, FighterAnimComponent.EquipDuration);
            }

            return all.ToArray();
        }

        /// Put away the way it is taken out over the shoulder, backwards.
        private static void PutBack(WeaponDefinition weapon)
        {
            float drawn = weapon.EquipVia[^1].Time;
            weapon.UnequipVia = weapon.EquipVia.Select(key => PoseKey.Flow(drawn - key.Time, key.Pose, 1f)).Reverse().ToList();
            weapon.UnequipHidden = drawn - weapon.EquipShown;
            weapon.IsEquipKeyed = true;
        }

        /// Taken out from below the view: the hands sink out of sight, the weapon points ahead and down from the hip, it is in
        /// them by FighterAnimComponent.HoldShown and they come straight up into the rest; put away the same way backwards.
        private static void LiftFromBelow(WeaponDefinition weapon)
        {
            const float drop = 0.42f, back = 0.12f;
            BodyPose idle = weapon.Idle;
            BodyPose low = idle;
            Vector3 shift = new(0f, -drop, -back);
            // Bare hands only come up; a weapon is pointed ahead and down, its tip well under the view.
            Quaternion turn = weapon.IsUnarmed ? Quaternion.identity : Quaternion.FromToRotation(idle.Main.Forward, new Vector3(0.1f, -0.55f, 0.83f).normalized);
            low.Main.Position += shift;
            low.Main.Elbow += idle.Main.ElbowWeight > 0f ? shift : Vector3.zero;
            low.Main.Forward = turn * idle.Main.Forward;
            low.Main.Up = turn * idle.Main.Up;
            low.Edge = turn * idle.Edge;
            low.Off.Position += shift;
            low.Off.Elbow += idle.Off.ElbowWeight > 0f ? shift : Vector3.zero;
            BodyPose start = Between(idle, low, 0.6f);
            float end = FighterAnimComponent.EquipDuration, shown = FighterAnimComponent.HoldShown;
            weapon.EquipVia = new() { new(0f, start), new(shown, low, Ease.Out), new(end, idle) };
            weapon.EquipShown = shown;
            weapon.UnequipVia = new() { new(0f, idle), new(end - shown, low, Ease.In), new(end, low) };
            weapon.UnequipHidden = end - shown;
            weapon.IsEquipKeyed = true;
        }

        /// The idle and the low pose of a lift mixed: positions and elbows lerped, the hand turned part of the way.
        private static BodyPose Between(BodyPose a, BodyPose b, float t)
        {
            BodyPose pose = a;
            pose.Main.Position = Vector3.Lerp(a.Main.Position, b.Main.Position, t);
            pose.Main.Elbow = Vector3.Lerp(a.Main.Elbow, b.Main.Elbow, t);
            pose.Main.Forward = Vector3.Slerp(a.Main.Forward, b.Main.Forward, t);
            pose.Main.Up = a.Main.IsAutoRoll ? Vector3.zero : Vector3.Slerp(a.Main.Up, b.Main.Up, t);
            pose.Edge = a.Edge == Vector3.zero ? Vector3.zero : Vector3.Slerp(a.Edge, b.Edge, t);
            pose.Off.Position = Vector3.Lerp(a.Off.Position, b.Off.Position, t);
            pose.Off.Elbow = Vector3.Lerp(a.Off.Elbow, b.Off.Elbow, t);

            return pose;
        }

        /// Stretches a draw and its put-away to the given length, the moments the weapon shows and goes with them.
        private static void Retime(WeaponDefinition weapon, float duration)
        {
            if (weapon.EquipVia.Count > 0)
            {
                float scale = duration / weapon.EquipVia[^1].Time;
                weapon.EquipVia = weapon.EquipVia.Select(key => { key.Time *= scale; return key; }).ToList();
                weapon.EquipShown *= scale;
            }

            if (weapon.UnequipVia.Count > 0)
            {
                float scale = duration / weapon.UnequipVia[^1].Time;
                weapon.UnequipVia = weapon.UnequipVia.Select(key => { key.Time *= scale; return key; }).ToList();
                weapon.UnequipHidden *= scale;
            }
        }

        /// The morning star of Dark and Darker, swung in the right hand with the left one hanging free. It is carried
        /// upright at the right side. The first and the third swing lay it level over the head, turn it round to the back
        /// and bring it down from the right: the first almost straight, the third on a wider slant. Between them comes a
        /// backhand, laid back over the left shoulder and whipped flat to the front. A blocked hit is answered with the
        /// widest slant, straight from the guard before the forehead. Every swing stops dead ahead with the arm long and
        /// the haft laid along it, sinks to the belly and comes back up into rest elbow first; the free arm is thrown
        /// back behind the hip by it.
        /// The zweihander of Dark and Darker in both hands: the rest, taking out and block keyed (ZweihanderMotions), the series
        /// (two level cuts round at the neck, right to left and back, then a thrust) and the riposte (a cut down from over the
        /// head) captured whole-body from the footage (FootageMocap); the block is the hilt by the right temple, the point ahead.
        private static WeaponDefinition CreateZweihander()
        {
            WeaponDefinition sword = FromFootage(ZweihanderMotions.Read(), ZweihanderMotions.Spec, null, 0, 0f);
            sword.Prefix = Zweihander;
            FootageMocap.Apply(sword, new[] { 42, 42, 46 }, 63, 0.45f);
            sword.DisplayName = "Zweihander";
            sword.Kind = WeaponKind.TwoHanded;
            sword.Reach = 2f;
            sword.DeflectDuration = 0.9f;
            sword.Attacks[2].Stagger = 0.3f;
            sword.Riposte.Stagger = 0.45f;
            sword.BlockImpact = 0.3f;
            sword.BlockRecovery = 0.45f;
            sword.BlockMove = 0.5f;

            return sword;
        }

        /// The club of Dark and Darker, swung by the right hand alone: the rest, taking out and block keyed (ClubMotions), the
        /// series and the riposte captured whole-body from the footage (FootageMocap); the left palm braces the head in the block.
        private static WeaponDefinition CreateClub()
        {
            WeaponDefinition club = FromFootage(ClubMotions.Read(), ClubMotions.Spec, null, 0, 0f);
            club.Prefix = Club;
            FootageMocap.Apply(club, new[] { 26, 26, 28 }, 39, 0.7f);
            club.DisplayName = "Club";
            club.Kind = WeaponKind.OneHanded;
            club.IsRound = true;
            club.Reach = 1.45f;
            club.DeflectDuration = 0.6f;
            club.BlockImpact = 0.28f;
            club.BlockRecovery = 0.4f;
            club.BlockMove = 0.6f;

            return club;
        }

        /// The flanged mace of Dark and Darker, swung by the right hand alone: the rest and taking out keyed (FlangedMaceMotions),
        /// the series and the riposte captured whole-body from the footage (FootageMocap); the third blow of the series staggers.
        private static WeaponDefinition CreateFlangedMace()
        {
            WeaponDefinition mace = FromFootage(FlangedMaceMotions.Read(), FlangedMaceMotions.Spec, null, 0, 0f);
            mace.Prefix = FlangedMace;
            FootageMocap.Apply(mace, new[] { 32, 34, 35 }, 48, 0.7f);
            mace.DisplayName = "Flanged Mace";
            mace.Kind = WeaponKind.OneHanded;
            mace.IsRound = true;
            mace.Reach = 1.3f;
            mace.DeflectDuration = 0.6f;
            mace.Attacks[^1].Stagger = 0.35f;
            mace.EquipVia = OverShoulder(mace.Idle);
            mace.EquipShown = DrawReach;
            HaftGuard(mace, 0.15f, 0.44f);

            return mace;
        }

        /// The war maul of Dark and Darker in both hands, the slowest and heaviest blows of all: the rest and taking out
        /// keyed (WarMaulMotions), the series and the riposte (the overhead smash) captured whole-body from the footage
        /// (FootageMocap); the second and the third blow stagger.
        private static WeaponDefinition CreateWarMaul()
        {
            WeaponDefinition maul = FromFootage(WarMaulMotions.Read(), WarMaulMotions.Spec, null, 0, 0f);
            maul.Prefix = WarMaul;
            FootageMocap.Apply(maul, new[] { 56, 64, 64 }, 84, 0.6f);
            maul.DisplayName = "War Maul";
            maul.Kind = WeaponKind.TwoHanded;
            maul.IsRound = true;
            maul.Reach = 1.55f;
            maul.DeflectDuration = 0.9f;
            maul.Attacks[1].Stagger = 0.35f;
            maul.Attacks[2].Stagger = 0.4f;
            maul.Riposte.Stagger = 0.5f;
            MaulGuard(maul);

            return maul;
        }

        /// The spear of Dark and Darker in both hands, thrust three times through the fists: the rest, taking out and block keyed
        /// (SpearMotions), the series and the riposte captured whole-body from the footage (FootageMocap); the third blow and
        /// the riposte stagger. The block is the shaft held upright, not the head.
        private static WeaponDefinition CreateSpear()
        {
            WeaponDefinition spear = FromFootage(SpearMotions.Read(), SpearMotions.Spec, null, 0, 0f);
            spear.Prefix = Spear;
            FootageMocap.Apply(spear, new[] { 37, 41, 44 }, 56, 0.65f);
            spear.DisplayName = "Spear";
            spear.Kind = WeaponKind.TwoHanded;
            spear.IsRound = true;
            spear.Reach = 2.77f;
            spear.DeflectDuration = 0.9f;
            spear.Attacks[^1].Stagger = 0.3f;
            spear.Riposte.Stagger = 0.4f;
            spear.BlockImpact = 0.3f;
            spear.BlockRecovery = 0.45f;
            spear.BlockMove = 0.65f;
            spear.BlockBoxCenter = new Vector3(0f, 0f, 0.55f);
            spear.BlockBoxExtents = new Vector3(0.08f, 0.08f, 0.6f);

            return spear;
        }

        /// The pitchfork, a quarter shorter than the spear, fights as it does (the same rest and taking out, its first two thrusts), but has no third blow and
        /// ripostes with a thrust, not a sweep (Docs/Tasks/WeaponAnimations/tools/pitchfork.py).
        private static WeaponDefinition CreatePitchfork()
        {
            WeaponDefinition pitchfork = FromFootage(PitchforkMotions.Read(), PitchforkMotions.Spec, null, 0, 0f);
            pitchfork.Prefix = Pitchfork;
            FootageMocap.Apply(pitchfork, new[] { 33, 37 }, 50, 0.65f);
            pitchfork.DisplayName = "Pitchfork";
            pitchfork.Kind = WeaponKind.TwoHanded;
            pitchfork.IsRound = true;
            pitchfork.Reach = 2.18f;
            // The clips of the series are cut where the game chains them (weapon.json "handover").
            pitchfork.SwingFade = 0.1f;
            pitchfork.DeflectDuration = 0.9f;
            pitchfork.Riposte.Stagger = 0.4f;
            pitchfork.BlockImpact = 0.3f;
            pitchfork.BlockRecovery = 0.45f;
            pitchfork.BlockMove = 0.65f;
            pitchfork.BlockBoxCenter = new Vector3(0f, 0f, 0.5f);
            pitchfork.BlockBoxExtents = new Vector3(0.08f, 0.08f, 0.6f);

            return pitchfork;
        }

        /// The quarterstaff of Dark and Darker: four quick blows in a row, the first and the third with the front end, the others and
        /// the riposte with the back one, the hands sliding along the pole (Docs/Tasks/WeaponAnimations/quarterstaff). No magic in it.
        private static WeaponDefinition CreateQuarterstaff()
        {
            WeaponDefinition staff = FromFootage(QuarterstaffMotions.Read(), QuarterstaffMotions.Spec, null, 0, 0f);
            staff.Prefix = Quarterstaff;
            FootageMocap.Apply(staff, new[] { 32, 35, 35, 35 }, 48, 0.7f);
            staff.DisplayName = "Quarterstaff";
            staff.Kind = WeaponKind.TwoHanded;
            staff.IsRound = true;
            staff.Reach = 1.75f;
            staff.BackBase = 0.57f;
            staff.BackTip = -QuarterstaffMotions.Butt;
            // The clips of the series are cut where the game chains them (weapon.json "handover").
            staff.SwingFade = 0.1f;
            staff.DeflectDuration = 0.9f;

            foreach (AttackDefinition attack in staff.Attacks)
                attack.Stagger = 0.25f;

            staff.Riposte.Stagger = 0.4f;
            staff.BlockImpact = 0.3f;
            staff.BlockRecovery = 0.45f;
            staff.BlockMove = 0.65f;
            staff.BlockBoxCenter = new Vector3(0f, 0f, 0.45f);
            staff.BlockBoxExtents = new Vector3(0.08f, 0.08f, 0.6f);

            return staff;
        }

        /// The falchion of Dark and Darker, a heavy one-handed cutter: the rest and the block keyed (FalchionMotions), the series and
        /// the riposte captured whole-body from the footage (FootageMocap); the third blow and the riposte stagger.
        private static WeaponDefinition CreateFalchion()
        {
            WeaponDefinition falchion = FromFootage(FalchionMotions.Read(), FalchionMotions.Spec, null, 0, 0f);
            falchion.Prefix = Falchion;
            FootageMocap.Apply(falchion, new[] { 34, 36, 37 }, 51, 0.7f);
            falchion.DisplayName = "Falchion";
            falchion.Kind = WeaponKind.OneHanded;
            falchion.Reach = 1.44f;
            falchion.DeflectDuration = 0.6f;
            falchion.Attacks[^1].Stagger = 0.2f;
            falchion.Riposte.Stagger = 0.4f;
            falchion.BlockImpact = 0.28f;
            falchion.BlockRecovery = 0.4f;
            falchion.BlockMove = 0.6f;

            return falchion;
        }

        /// The halberd of Dark and Darker in both hands: the rest, taking out and block keyed (HalberdMotions), the chop, the thrust,
        /// the chop with the hands changed over and the sweeping riposte captured whole-body from the footage (FootageMocap).
        private static WeaponDefinition CreateHalberd()
        {
            WeaponDefinition halberd = FromFootage(HalberdMotions.Read(), HalberdMotions.Spec, null, 0, 0f);
            halberd.Prefix = Halberd;
            FootageMocap.Apply(halberd, new[] { 49, 54, 59 }, 61, 0.65f);
            halberd.DisplayName = "Halberd";
            halberd.Kind = WeaponKind.TwoHanded;
            halberd.Reach = 2.85f;
            halberd.DeflectDuration = 0.9f;
            halberd.Attacks[0].Stagger = 0.3f;
            halberd.Attacks[1].Stagger = 0.3f;
            halberd.Attacks[2].Stagger = 0.45f;
            halberd.Riposte.Stagger = 0.45f;
            halberd.BlockImpact = 0.3f;
            halberd.BlockRecovery = 0.45f;
            halberd.BlockMove = 0.5f;
            halberd.BlockBoxCenter = new Vector3(0f, 0f, 0.55f);
            halberd.BlockBoxExtents = new Vector3(0.08f, 0.08f, 0.6f);

            return halberd;
        }

        /// A weapon whose clips are all written from footage (SwordFootage.Bake) over the generated ones. Its definition gives
        /// the combat model the timings of the keys (at the game's pace), and the generator rough poses from the keys for what
        /// it still makes of them: the swings beside a shield, the footwork, the timeline marks.
        private static WeaponDefinition FromFootage(SwordMotion[] motions, SwordSpec spec, int[] damage, int riposteDamage, float move)
        {
            // A frame of the keys in seconds of the clip.
            float pace = spec.Pace * Frame;
            SwordMotion Get(string id) => Array.Find(motions, motion => motion.Id == id);
            BodyPose idle = FootagePose(spec, Get("idle").Keys[0], default);
            BodyPose PoseOf(SwordKey key) => FootagePose(spec, key, idle);
            List<PoseKey> Between(SwordMotion motion, float from, float to) => FootageKeys(spec, idle, motion, from, to);
            (AttackDefinition[] attacks, AttackDefinition answer) = FootageAttacks(motions, spec, idle, damage, riposteDamage, move);

            WeaponDefinition weapon = new WeaponDefinition
            {
                BladeBase = spec.BladeBase,
                BladeTip = spec.BladeTip,
                Strike = spec.Strike,
                Idle = idle,
                Attacks = attacks,
                Riposte = answer,
                // A weapon whose swings are captured (FootageMocap.Apply) has none keyed here.
                DeflectPose = attacks.Length > 0 ? attacks[0].WindupPose : idle
            };

            if (Get("equip") is SwordMotion equip)
            {
                List<PoseKey> draw = Between(equip, -1f, equip.Frames);
                draw.Add(PoseKey.Flow(equip.Frames * pace, idle, 1f));
                float drawn = draw[^1].Time;
                weapon.EquipVia = draw;
                weapon.EquipShown = equip.Shown * pace;
                weapon.UnequipVia = draw.Select(key => PoseKey.Flow(drawn - key.Time, key.Pose, 1f)).Reverse().ToList();
                weapon.UnequipHidden = drawn - equip.Shown * pace;
            }

            if (Get("block") is SwordMotion block && Get("blockLower") is SwordMotion lower)
            {
                BodyPose guard = PoseOf(block.Keys[^1]);
                weapon.CanBlock = true;
                weapon.BlockRaise = block.Frames * pace;
                weapon.BlockVia = Between(block, 0f, block.Frames);
                weapon.BlockLower = lower.Frames * pace;
                weapon.BlockLowerVia = Between(lower, 0f, lower.Frames);
                weapon.Block = guard;
                weapon.BlockHit = Shifted(guard, new Vector3(0f, -0.03f, 0f));
                weapon.BlockLowered = Shifted(guard, new Vector3(0f, -0.02f, 0f));
                weapon.BlockAngle = 80f;
                weapon.BlockSocket = WeaponSocket.RightHand;
                weapon.BlockBoxCenter = new Vector3(0f, 0f, (spec.BladeBase + spec.BladeTip) * 0.5f);
                weapon.BlockBoxExtents = new Vector3(0.08f, 0.08f, (spec.BladeTip - spec.BladeBase) * 0.5f);
            }

            return weapon;
        }

        /// The keys of a footage motion between two of its frames as generated poses, at the game's pace.
        private static List<PoseKey> FootageKeys(SwordSpec spec, BodyPose idle, SwordMotion motion, float from, float to)
        {
            return motion.Keys.Where(key => key.Frame > from && key.Frame < to).Select(key => PoseKey.Flow(key.Frame * spec.Pace * Frame, FootagePose(spec, key, idle), 1f)).ToList();
        }

        /// The series (attack1, attack2...) and the riposte (null where the keys have none) of a weapon whose swings are written from
        /// footage: the timings of the keys at the game's pace and rough poses from them. A weapon that keeps its rest, block and
        /// taking out from the pose library takes only these.
        private static (AttackDefinition[] attacks, AttackDefinition riposte) FootageAttacks(SwordMotion[] motions, SwordSpec spec, BodyPose idle, int[] damage, int riposteDamage, float move)
        {
            float pace = spec.Pace * Frame;
            SwordMotion Get(string id) => Array.Find(motions, motion => motion.Id == id);
            BodyPose Near(SwordMotion motion, float frame) => FootagePose(spec, motion.Keys.Where(key => !key.IsIdle).OrderBy(key => Mathf.Abs(key.Frame - frame)).First(), idle);

            AttackDefinition Attack(SwordMotion motion, int hit, AttackDefinition after)
            {
                // The combat model has the peak at the middle of the active time: the windup ends half of it before the keyed peak.
                float active = motion.ActiveEnd - motion.Windup, windup = motion.Peak - active * 0.5f;
                AttackDefinition attack = new AttackDefinition
                {
                    Windup = windup * pace, Active = active * pace, Recovery = (motion.Frames - windup - active) * pace, Damage = hit, MoveMultiplier = move, Launch = 1f,
                    Raise = FootageKeys(spec, idle, motion, 0f, windup - 1f), WindupPose = Near(motion, windup), MidPose = Near(motion, motion.Peak),
                    EndPose = Near(motion, windup + active), Return = FootageKeys(spec, idle, motion, windup + active + 1f, motion.Frames), After = after,
                    // A blade held reverse strikes behind the fist: the weapon's own strike point cannot say so, each attack does.
                    Strike = motion.Strike != 0f ? motion.Strike : Mathf.Min(spec.Strike, 0f)
                };
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;

                return attack;
            }

            // attack1, attack2...: one chained from the swing before starts where that one ends, the others from the rest.
            AttackDefinition[] attacks = new AttackDefinition[motions.Count(motion => motion.Id.StartsWith("attack"))];

            for (int i = 0; i < attacks.Length; i++)
            {
                SwordMotion swing = Get("attack" + (i + 1));
                attacks[i] = Attack(swing, damage[i], swing.AfterId != null ? attacks[i - 1] : null);
            }

            return (attacks, Get("riposte") is SwordMotion riposte ? Attack(riposte, riposteDamage, null) : null);
        }

        /// The arming sword in a skeleton's hand (Dark and Darker's Skeleton Footman, SkeletonSwordMotions): hunched over the
        /// point dragged on the floor, it either cuts down the slant from over the right shoulder or straight down from over
        /// the head. Each cut starts from the rest (MonsterConfig.PicksAttack); there is no block and no riposte.
        private static WeaponDefinition CreateSkeletonSword()
        {
            WeaponDefinition sword = FromFootage(SkeletonSwordMotions.Read(), SkeletonSwordMotions.Spec, new[] { 27, 27 }, 0, 0.7f);
            sword.Prefix = SkeletonSword;
            sword.DisplayName = "Skeleton Sword";
            sword.Kind = WeaponKind.OneHanded;
            sword.Reach = 1.4f;
            sword.DeflectDuration = 0.6f;

            return sword;
        }

        /// The magic staff in a skeleton mage's hand (MonsterSpellComponent); it never strikes with it. Its cast (3 s, MonsterSpell.CastTime)
        /// holds the staff out at the target, head forward, the left palm pushed out at it and pulsing with the chant; its cast release
        /// thrusts the staff up overhead and holds it there, the palm still out, for as long as the beam lasts.
        private static WeaponDefinition CreateSkeletonStaff()
        {
            WeaponDefinition staff = CreateStaff();
            Vector3 thumb = new(0.97f, -0.05f, -0.1f);

            BodyPose Chant(float push, float rise, float open)
            {
                BodyPose pose = Pose(new(0.2f, 1.33f + rise, 0.44f + push * 0.5f), Quaternion.Euler(-48f - rise * 100f, -6f, 0f) * Vector3.forward, 0f, 6f,
                    new(0.27f, 1.12f, 0.14f), new(-0.17f, 1.44f + rise, 0.46f + push), 0f);

                return Casting(pose, new(-0.17f, 1.44f + rise, 0.46f + push), thumb, new(0.05f, 0.85f, 0.45f), open);
            }

            BodyPose raised = Casting(Pose(new(0.16f, 1.86f, 0.24f), Quaternion.Euler(-86f, 0f, 0f) * Vector3.forward, 0f, 3f, new(0.3f, 1.62f, 0.06f),
                new(-0.18f, 1.47f, 0.52f), 0f), new(-0.18f, 1.47f, 0.52f), thumb, new(0.05f, 0.8f, 0.55f), 1f);
            BodyPose ready = Chant(0.04f, 0.02f, 0.95f);

            staff.Prefix = SkeletonStaff;
            staff.DisplayName = "Skeleton Staff";
            // The mage carries it as a walking stick, low at its side, and casts by its own clock (MonsterSpellComponent).
            staff.Idle = PoseAt(new(0.25f, 1.18f, 0.38f), 0f, 80f, elbow: new(0.2f, 1f, 0.05f));
            staff.IdleSway = 0f;
            staff.PalmDepth = 0f;
            staff.CastEmit = 0f;
            staff.BlockVia = new();
            staff.BlockLower = 0f;
            staff.BlockLowerVia = new();
            staff.CastVia = new()
            {
                new(0f, staff.Idle),
                new(0.4f, Chant(0f, 0f, 0.6f), Ease.Out),
                new(0.9f, Chant(0.05f, 0.02f, 1f)),
                new(1.4f, Chant(0f, -0.01f, 0.7f)),
                new(1.9f, Chant(0.06f, 0.03f, 1f)),
                new(2.4f, Chant(0.01f, 0f, 0.75f)),
                new(3f, ready, Ease.Out)
            };
            staff.CastReleaseVia = new()
            {
                new(0f, ready),
                new(0.1f, Chant(-0.04f, 0.06f, 0.8f), Ease.In),
                new(0.28f, raised, Ease.Out),
                new(0.5f, raised)
            };

            return staff;
        }

        /// A footage key as a generated pose: the grip, the blade, the chest's turn and bow; both fists on a two-handed hilt,
        /// or the left hand where the key has it off. An idle key is the rest pose.
        private static BodyPose FootagePose(SwordSpec spec, SwordKey key, BodyPose idle)
        {
            if (key.IsIdle)
                return idle;

            BodyPose pose = spec.OffHand != 0f && !key.IsLeftFree
                ? BattleAnimationLibrary.Elbows(BattleAnimationLibrary.TwoHanded(key.Grip, key.Blade, -spec.OffHand, key.Torso.y, key.Torso.x), key.Elbow)
                : Pose(key.Grip, key.Blade, key.Torso.y, key.Torso.x, key.Elbow, key.LeftHand, 0f);
            pose.Edge = key.Edge;

            return pose;
        }

        /// The morning star of Dark and Darker, swung by the right hand alone: a chop over the head, a backhand from behind the left
        /// shoulder and the chop again on a slant; the third blow and the riposte stagger. Keyed (MorningStarAttacks writes the clips),
        /// not captured: the user liked these better than the footage capture (2026-12-26).
        private static WeaponDefinition CreateMorningStar()
        {
            // The middle of the ball.
            const float head = 0.55f;
            const int damage = 34;
            // How far the haft is laid over in the hand along a long arm.
            const float along = 70f;
            // How far the haft stands up from the arm at the stop, turned about the ball: a fist cannot hold it along the forearm.
            const float lift = 30f;

            // The pose with the ball where it is and the haft raised about it: the hand and its elbow go down.
            BodyPose Lift(float raise, Vector3 grip, float yaw, float elevation, float torso, float pitch, Vector3 elbow, Vector3 offHand, float lean)
            {
                Vector3 drop = Quaternion.Euler(-elevation, yaw, 0f) * Vector3.forward * head - Quaternion.Euler(-elevation - raise, yaw, 0f) * Vector3.forward * head;

                return At(grip + drop, yaw, elevation + raise, torso, pitch, elbow + drop, offHand, lean);
            }

            BodyPose idle = At(Cm(22f, 1.2f, 35f), 0f, 82f, 0f, 0f, Cm(30f, 1f, 5f), Cm(-30f, 1f, 15f));
            // Level over the head pointing left, the elbow out at shoulder height: the overhead swings turn it back from here.
            BodyPose over = At(Cm(20f, 1.9f, 10f), -90f, 5f, 10f, 0f, Cm(40f, 1.5f, 5f), Cm(-40f, 0.95f, 0f), 15f);
            // Where a swing sinks to after its stop, the arm still long.
            BodyPose sunk = Lift(lift, Cm(5f, 1.23f, 46f), -8f, -3f, -30f, 15f, Cm(26f, 1.17f, 20f), Cm(-38f, 0.95f, -25f), along);
            BodyPose sunkLeft = Lift(lift, Cm(-2f, 1.23f, 46f), -12f, -5f, -30f, 15f, Cm(22f, 1.16f, 18f), Cm(-38f, 0.95f, -25f), along);
            // The way back to rest: the elbow goes out to the right, then the head comes up.
            BodyPose elbowOut = Lift(15f, Cm(12f, 1.18f, 40f), -20f, 22f, -15f, 8f, Cm(38f, 1.1f, 15f), Cm(-38f, 1f, -8f), 40f);
            BodyPose rising = At(Cm(20f, 1.18f, 35f), -20f, 55f, -5f, 0f, Cm(32f, 1.02f, 8f), Cm(-33f, 1f, 10f), 15f);

            // Over the head to the left, round to the back, then down past the right of the head, 15 degrees off upright.
            AttackDefinition chop = new AttackDefinition
            {
                Windup = 43 * Footage, Active = 10 * Footage, Recovery = 37 * Footage, Damage = damage, MoveMultiplier = 0.7f, Launch = 1f,
                Raise = new()
                {
                    Via(5, At(Cm(22f, 1.4f, 25f), -90f, 50f, 5f, 0f, Cm(38f, 1.15f, 5f), Cm(-35f, 0.95f, 10f), 25f)),
                    Via(15, over),
                    Via(25, At(Cm(18f, 1.95f, 10f), -115f, 0f, 15f, -5f, Cm(40f, 1.5f, 5f), Cm(-40f, 0.95f, 0f))),
                    Via(35, At(Cm(15f, 1.95f, 10f), -160f, 0f, 15f, -5f, Cm(40f, 1.55f, 0f), Cm(-40f, 0.95f, 0f))),
                    Via(40, At(Cm(12f, 1.95f, 20f), 165f, 20f, 5f, 0f, Cm(35f, 1.6f, 15f), Cm(-36f, 0.93f, -15f), 15f))
                },
                // The elbow comes forward under the hand first, the forearm upright.
                WindupPose = At(Cm(10f, 1.78f, 40f), 135f, 80f, -15f, 10f, Cm(20f, 1.45f, 30f), Cm(-33f, 0.92f, -30f), 50f),
                MidPose = Peak(Cm(2f, 1.28f, 55f), -38f, 20f, Cm(12f, 1.15f, 25f), Cm(-35f, 0.9f, -42f), 50f),
                EndPose = Lift(lift, Cm(0f, 1.28f, 56f), -6f, -4f, -45f, 22f, Cm(4f, 1.3f, 26f), Cm(-35f, 0.9f, -45f), along),
                Return = new() { Via(63, sunk, 0.5f), Via(72, elbowOut), Via(82, rising) }
            };
            // The forearm folds across the throat to the left temple, the head hangs behind the left shoulder; the hand
            // goes out ahead first and the head whips round after it, level, to stop dead ahead.
            AttackDefinition backhand = new AttackDefinition
            {
                Windup = 48 * Footage, Active = 7 * Footage, Recovery = 35 * Footage, Damage = Mathf.RoundToInt(damage * 1.05f), MoveMultiplier = 0.7f, Launch = 1f,
                Raise = new()
                {
                    Via(5, Lift(lift, Cm(0f, 1.22f, 40f), -25f, 0f, -28f, 10f, Cm(28f, 1.2f, 18f), Cm(-38f, 0.95f, -15f), along)),
                    Via(12, Lift(25f, Cm(-3f, 1.3f, 35f), -50f, 8f, -12f, 5f, Cm(28f, 1.28f, 15f), Cm(-36f, 0.95f, -10f), 55f)),
                    Via(18, Lift(25f, Cm(-15f, 1.42f, 28f), -100f, 5f, -15f, 0f, Cm(18f, 1.4f, 25f), Cm(-33f, 0.95f, -20f), 45f)),
                    Via(24, At(Cm(-19f, 1.56f, 24f), -150f, -12f, -20f, 0f, Cm(10f, 1.45f, 30f), Cm(-32f, 0.93f, -30f), 30f)),
                    Via(31, At(Cm(-20f, 1.69f, 18f), -160f, -25f, -20f, 0f, Cm(10f, 1.42f, 35f), Cm(-32f, 0.92f, -38f), 25f), 0.4f),
                    Via(40, At(Cm(-19f, 1.7f, 20f), -156f, -20f, -20f, 2f, Cm(10f, 1.42f, 35f), Cm(-32f, 0.92f, -38f), 25f), 0.5f),
                    Via(43, At(Cm(-12f, 1.66f, 28f), -135f, 0f, -21f, 5f, Cm(10f, 1.42f, 35f), Cm(-32f, 0.92f, -38f), 25f)),
                    Via(46, At(Cm(0f, 1.6f, 42f), -95f, 25f, -25f, 8f, Cm(12f, 1.45f, 33f), Cm(-33f, 0.91f, -40f), 15f))
                },
                WindupPose = At(Cm(12f, 1.52f, 53f), -88f, 30f, -30f, 10f, Cm(12f, 1.43f, 28f), Cm(-34f, 0.9f, -42f), 5f),
                MidPose = Peak(Cm(16f, 1.29f, 52f), -38f, 17f, Cm(18f, 1.15f, 22f), Cm(-35f, 0.9f, -45f), 55f),
                EndPose = Lift(lift, Cm(20f, 1.41f, 50f), 1f, 4f, -40f, 18f, Cm(20f, 1.37f, 20f), Cm(-35f, 0.9f, -45f), along),
                Return = new()
                {
                    Via(66, Lift(lift, Cm(20f, 1.28f, 42f), 0f, -3f, -30f, 12f, Cm(30f, 1.2f, 18f), Cm(-38f, 0.95f, -25f), along), 0.5f),
                    Via(76, Lift(15f, Cm(20f, 1.2f, 40f), -10f, 30f, -10f, 5f, Cm(32f, 1.05f, 10f), Cm(-35f, 1f, -5f), 25f)),
                    Via(84, At(Cm(21f, 1.2f, 37f), -5f, 62f, -3f, 0f, Cm(31f, 1.02f, 7f), Cm(-31f, 1f, 12f), 10f))
                },
                After = chop
            };
            // The chop again out of the backhand's stop, coming out wider round the right: 30 degrees off upright.
            AttackDefinition slant = new AttackDefinition
            {
                Windup = 46 * Footage, Active = 10 * Footage, Recovery = 34 * Footage, Damage = Mathf.RoundToInt(damage * 1.1f), MoveMultiplier = 0.6f, Stagger = 0.35f, Launch = 1f,
                Raise = new()
                {
                    Via(7, Lift(35f, Cm(20f, 1.46f, 35f), -45f, 30f, -10f, 5f, Cm(38f, 1.2f, 10f), Cm(-37f, 0.95f, -15f), 50f)),
                    Via(12, At(Cm(22f, 1.72f, 25f), -75f, 20f, 0f, 0f, Cm(40f, 1.38f, 5f), Cm(-39f, 0.95f, -5f), 40f)),
                    Via(17, over),
                    Via(27, At(Cm(18f, 1.95f, 10f), -120f, 0f, 15f, -5f, Cm(40f, 1.5f, 5f), Cm(-40f, 0.95f, 0f))),
                    Via(37, At(Cm(15f, 1.95f, 10f), -170f, 0f, 15f, -5f, Cm(40f, 1.55f, 0f), Cm(-40f, 0.95f, 0f))),
                    Via(42, At(Cm(15f, 1.95f, 15f), 175f, 10f, 10f, 0f, Cm(38f, 1.6f, 10f), Cm(-37f, 0.94f, -12f))),
                    Via(44, At(Cm(15f, 1.9f, 25f), 140f, 45f, 5f, 5f, Cm(32f, 1.55f, 20f), Cm(-35f, 0.93f, -22f), 15f))
                },
                WindupPose = At(Cm(15f, 1.8f, 37f), 100f, 65f, -10f, 10f, Cm(25f, 1.48f, 28f), Cm(-33f, 0.92f, -30f), 30f),
                MidPose = Peak(Cm(0f, 1.28f, 56f), -35f, 20f, Cm(12f, 1.15f, 25f), Cm(-35f, 0.9f, -42f), 50f),
                EndPose = Lift(lift, Cm(-8f, 1.3f, 55f), -10f, -7f, -45f, 22f, Cm(4f, 1.3f, 26f), Cm(-35f, 0.9f, -45f), along),
                Return = new() { Via(64, sunkLeft, 0.5f), Via(74, elbowOut), Via(83, rising) },
                After = backhand
            };
            // From the guard the head goes on up and round the back without a pause and comes down on the widest slant.
            AttackDefinition riposte = new AttackDefinition
            {
                Windup = 30 * Footage, Active = 10 * Footage, Recovery = 32 * Footage, Damage = Mathf.RoundToInt(damage * 1.5f), MoveMultiplier = 0.5f, Stagger = 0.4f, Launch = 1f,
                Raise = new()
                {
                    Via(4, At(Cm(18f, 1.8f, 22f), -60f, -12f, 5f, 0f, Cm(40f, 1.6f, 5f), Cm(-30f, 1f, 10f), 30f)),
                    Via(8, At(Cm(20f, 1.88f, 15f), -80f, -8f, 10f, 0f, Cm(40f, 1.55f, 5f), Cm(-35f, 0.95f, 5f), 15f)),
                    Via(12, At(Cm(20f, 1.93f, 10f), -95f, -5f, 10f, 0f, Cm(40f, 1.55f, 5f), Cm(-38f, 0.95f, 0f), 5f)),
                    Via(20, At(Cm(18f, 1.95f, 10f), -155f, 0f, 15f, -5f, Cm(40f, 1.55f, 0f), Cm(-40f, 0.95f, 0f))),
                    Via(24, At(Cm(15f, 1.95f, 15f), 175f, 5f, 10f, 0f, Cm(38f, 1.6f, 10f), Cm(-38f, 0.95f, -8f))),
                    Via(28, At(Cm(15f, 1.88f, 30f), 135f, 40f, 5f, 5f, Cm(32f, 1.55f, 20f), Cm(-35f, 0.93f, -22f), 20f))
                },
                // The hand stays high while the head comes round it, then the arm drops and straightens.
                WindupPose = At(Cm(15f, 1.82f, 40f), 95f, 40f, -10f, 10f, Cm(25f, 1.5f, 28f), Cm(-33f, 0.92f, -30f), 35f),
                MidPose = Peak(Cm(0f, 1.29f, 56f), -35f, 20f, Cm(12f, 1.15f, 25f), Cm(-35f, 0.9f, -42f), 50f),
                EndPose = Lift(lift, Cm(-8f, 1.28f, 55f), -15f, -7f, -45f, 22f, Cm(4f, 1.3f, 26f), Cm(-35f, 0.9f, -45f), along),
                Return = new() { Via(48, sunkLeft, 0.5f), Via(56, elbowOut), Via(64, rising) }
            };

            foreach (AttackDefinition attack in new[] { chop, backhand, slant, riposte })
            {
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;
            }

            WeaponDefinition star = new WeaponDefinition
            {
                Prefix = MorningStar,
                DisplayName = "Morning Star",
                Kind = WeaponKind.OneHanded,
                IsRound = true,
                PalmLean = 25f,
                PalmDepth = SwingPalm,
                Reach = 1.2f,
                DeflectDuration = 0.6f,
                BladeBase = 0.1f,
                BladeTip = 0.65f,
                Strike = head,
                Idle = idle,
                EquipVia = OverShoulder(idle),
                EquipShown = DrawReach,
                Attacks = new[] { chop, backhand, slant },
                Riposte = riposte,
                DeflectPose = At(Cm(34f, 1.62f, 10f), 45f, 63f, 12f, -6f, Cm(42f, 1.35f, 0f), Cm(-30f, 1f, 5f), 50f),
                BlockBoxCenter = new Vector3(0f, 0f, 0.3f),
                BlockBoxExtents = new Vector3(0.08f, 0.08f, 0.35f)
            };
            HaftGuard(star, 0.2f, 0.39f);

            return star;
        }

        /// The block of a one-handed mace, from the first-person footage (morgenstern_block.mp4, 60 fps: up at 54-66, down at
        /// 148-164): the head tips over to the left as the fist goes up to the top right of the view, the open left hand comes up from
        /// below and takes the haft under the head, `offHand` metres from the fist. Let go, the left hand opens and drops while the
        /// head swings ahead and up into the rest.
        private static void HaftGuard(WeaponDefinition weapon, float raise, float offHand)
        {
            Vector3 thumb = new(0.91f, 0.39f, -0.15f), fingers = new(0.35f, 0.75f, 0.5f);

            BodyPose Haft(Vector3 fist, Vector3 haft, Vector3 elbow, Vector3 left, float open)
            {
                BodyPose pose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.Upper(0f, 0f), elbow, left + new Vector3(-0.16f, -0.24f, -0.17f));
                pose.Main.Position = fist;
                pose.Main.Forward = haft.normalized;
                pose.Off.Position = left;
                pose.Off.Forward = thumb.normalized;
                pose.Off.Up = Vector3.ProjectOnPlane(fingers, thumb).normalized;
                pose.OffSocket = WeaponSocket.LeftHand;
                pose.OffOpen = open;

                return pose;
            }

            BodyPose Held(Vector3 fist, Vector3 haft) => Haft(fist, haft, fist + new Vector3(0.2f, -0.2f, -0.21f), fist + haft.normalized * offHand, 0f);

            float lower = 16 * Footage;
            PoseKey Up(float share, BodyPose pose) => PoseKey.Flow(raise * share, pose, 1f);
            PoseKey Down(float share, BodyPose pose) => PoseKey.Flow(lower * share, pose, 1f);

            SetGuard(weapon, raise, Held(new(0.2f, 1.78f, 0.415f), new(-0.909f, -0.393f, 0.147f)), lower);
            weapon.BlockImpact = 0.28f;
            weapon.BlockRecovery = 0.4f;
            weapon.BlockMove = 0.6f;
            weapon.BlockVia = new()
            {
                Up(0.33f, Haft(new(0.24f, 1.36f, 0.4f), new(-0.55f, 0.8f, 0.2f), new(0.36f, 1.16f, 0.12f), new(-0.24f, 1.26f, 0.34f), 0.8f)),
                Up(0.5f, Haft(new(0.24f, 1.5f, 0.42f), new(-0.85f, 0.42f, 0.3f), new(0.38f, 1.28f, 0.16f), new(-0.2f, 1.38f, 0.42f), 1f)),
                Up(0.67f, Haft(new(0.23f, 1.63f, 0.43f), new(-0.96f, -0.02f, 0.28f), new(0.4f, 1.42f, 0.19f), new(-0.19f, 1.5f, 0.47f), 1f)),
                Up(0.85f, Held(new(0.21f, 1.74f, 0.42f), new(-0.95f, -0.27f, 0.18f)))
            };
            weapon.BlockLowerVia = new()
            {
                Down(0.13f, Held(new(0.21f, 1.71f, 0.42f), new(-0.97f, -0.14f, 0.2f))),
                Down(0.26f, Haft(new(0.24f, 1.58f, 0.42f), new(-0.9f, 0.18f, 0.4f), new(0.36f, 1.28f, 0.2f), new(-0.13f, 1.53f, 0.46f), 1f)),
                Down(0.38f, Haft(new(0.24f, 1.45f, 0.41f), new(-0.78f, 0.48f, 0.4f), new(0.34f, 1.18f, 0.17f), new(-0.17f, 1.41f, 0.44f), 1f)),
                Down(0.5f, Haft(new(0.235f, 1.34f, 0.4f), new(-0.56f, 0.7f, 0.42f), new(0.31f, 1.13f, 0.13f), new(-0.2f, 1.27f, 0.38f), 0.9f)),
                Down(0.65f, Haft(new(0.23f, 1.26f, 0.38f), new(-0.28f, 0.88f, 0.36f), new(0.28f, 1.12f, 0.1f), new(-0.24f, 1.13f, 0.28f), 0.7f))
            };
        }

        /// The block of the war maul, from the first-person footage (warmaul_block.mp4, 60 fps: up at 39-54, down at 156-174): the
        /// right fist slides up under the head as the haft comes up across the view, from the left fist at the lower left to the head
        /// at the top right; let go, it slides back down to its place.
        private static void MaulGuard(WeaponDefinition weapon)
        {
            // The right fist, the haft toward the head, how far up it the fist has slid; the left fist's place on the haft; the elbows.
            BodyPose Haft(Vector3 fist, Vector3 haft, float slide, float left, Vector3 elbow, Vector3 offElbow)
            {
                haft.Normalize();
                BodyPose pose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.TwoHanded(fist - haft * slide, haft, left), elbow, offElbow);
                pose.Slide = slide;

                return pose;
            }

            float raise = 14 * Footage, lower = 20 * Footage;
            PoseKey Up(float share, BodyPose pose) => PoseKey.Flow(raise * share, pose, 1f);
            PoseKey Down(float share, BodyPose pose) => PoseKey.Flow(lower * share, pose, 1f);

            // The elbows as the finished idle has them: the block starts and ends there.
            weapon.Idle = BattleAnimationLibrary.Elbows(weapon.Idle, new(0.174f, 1.3f, 0.213f), new(-0.091f, 1.203f, 0.085f));
            SetGuard(weapon, raise, Haft(new(0.22f, 1.785f, 0.46f), new(0.93f, 0.366f, 0f), 0.58f, -0.06f, new(0.27f, 1.45f, 0.26f), new(-0.37f, 1.3f, 0.15f)), lower);
            weapon.BlockImpact = 0.3f;
            weapon.BlockRecovery = 0.45f;
            weapon.BlockMove = 0.5f;
            weapon.BlockVia = new()
            {
                Up(0.3f, Haft(new(0.17f, 1.55f, 0.49f), new(0.75f, 0.42f, 0.5f), 0.14f, -0.21f, new(0.2f, 1.33f, 0.22f), new(-0.17f, 1.21f, 0.1f))),
                Up(0.6f, Haft(new(0.21f, 1.68f, 0.47f), new(0.85f, 0.46f, 0.25f), 0.42f, -0.13f, new(0.24f, 1.39f, 0.24f), new(-0.28f, 1.25f, 0.13f)))
            };
            weapon.BlockLowerVia = new()
            {
                Down(0.3f, Haft(new(0.215f, 1.7f, 0.465f), new(0.92f, 0.36f, 0.14f), 0.47f, -0.12f, new(0.25f, 1.4f, 0.25f), new(-0.3f, 1.26f, 0.13f))),
                Down(0.6f, Haft(new(0.19f, 1.57f, 0.49f), new(0.82f, 0.36f, 0.42f), 0.2f, -0.2f, new(0.21f, 1.34f, 0.23f), new(-0.18f, 1.21f, 0.1f)))
            };
        }

        /// What the two blocks with both hands on the haft share: the blow drives the guard back toward the face and down.
        private static void SetGuard(WeaponDefinition weapon, float raise, BodyPose guard, float lower)
        {
            weapon.CanBlock = true;
            weapon.BlockAngle = 80f;
            weapon.BlockSocket = WeaponSocket.RightHand;
            weapon.BlockPalm = 0.085f;
            weapon.BlockRaise = raise;
            weapon.BlockLower = lower;
            weapon.Block = guard;
            weapon.BlockHit = Shifted(guard, new(0f, -0.03f, -0.04f));
            weapon.BlockLowered = Shifted(guard, new(0f, -0.03f, -0.01f));

            if (weapon.BlockBoxExtents != Vector3.zero)
                return;

            weapon.BlockBoxCenter = new Vector3(0f, 0f, (weapon.BladeBase + weapon.BladeTip) * 0.5f);
            weapon.BlockBoxExtents = new Vector3(0.08f, 0.08f, (weapon.BladeTip - weapon.BladeBase) * 0.5f);
        }

        /// A burning torch from the belt, struck with LMB in the left hand that carries it (RMB throws it): two short vertical
        /// blows, the first coming down a little right of the middle, the second a little left. Both are authored in the right hand
        /// and played mirrored (IsOffHand); the idle is the torch hold of the belt, so the rest pose here is its mirror image. The
        /// model is the belt item in the hand: no attachment, no block.
        private static WeaponDefinition CreateTorch()
        {
            const int damage = 14;

            BodyPose idle = At(Cm(29f, 1.43f, 51.5f), -122f, 85f, 0f, 0f, Cm(36.5f, 1.3f, 26f), Cm(-12f, 1.5f, 35f));
            AttackDefinition right = new AttackDefinition
            {
                Windup = 30 * Footage, Active = 8 * Footage, Recovery = 30 * Footage, Damage = damage, MoveMultiplier = 0.85f, Launch = 1f, IsOffHand = true,
                Raise = new() { Via(12, At(Cm(26f, 1.7f, 30f), 10f, 70f, 5f, 0f, Cm(34f, 1.45f, 12f), Cm(-12f, 1.35f, 32f))) },
                WindupPose = At(Cm(20f, 1.86f, 22f), 10f, 105f, 10f, -5f, Cm(30f, 1.6f, 5f), Cm(-12f, 1.3f, 30f)),
                MidPose = Peak(Cm(8f, 1.5f, 50f), -8f, 10f, Cm(18f, 1.35f, 25f), Cm(-15f, 1.25f, 30f), 20f),
                EndPose = At(Cm(4f, 1.3f, 52f), -5f, -40f, -12f, 15f, Cm(15f, 1.25f, 25f), Cm(-15f, 1.2f, 28f), 30f),
                Return = new() { Via(52, At(Cm(18f, 1.3f, 45f), -60f, 30f, -5f, 8f, Cm(28f, 1.2f, 22f), Cm(-12f, 1.35f, 32f))) }
            };
            AttackDefinition left = new AttackDefinition
            {
                Windup = 30 * Footage, Active = 8 * Footage, Recovery = 30 * Footage, Damage = damage, MoveMultiplier = 0.85f, Launch = 1f, IsOffHand = true,
                Raise = new() { Via(12, At(Cm(8f, 1.62f, 42f), -10f, 60f, 5f, 0f, Cm(20f, 1.42f, 20f), Cm(-12f, 1.3f, 30f))) },
                WindupPose = At(Cm(-4f, 1.86f, 25f), -15f, 105f, 15f, -5f, Cm(12f, 1.6f, 8f), Cm(-14f, 1.3f, 30f)),
                MidPose = Peak(Cm(-2f, 1.5f, 50f), 10f, 10f, Cm(10f, 1.35f, 25f), Cm(-16f, 1.25f, 30f), 20f),
                EndPose = At(Cm(-7f, 1.3f, 52f), 5f, -40f, 10f, 15f, Cm(8f, 1.25f, 25f), Cm(-16f, 1.2f, 28f), 30f),
                Return = new() { Via(52, At(Cm(18f, 1.3f, 45f), -60f, 30f, -5f, 8f, Cm(28f, 1.2f, 22f), Cm(-12f, 1.35f, 32f))) },
                After = right
            };

            foreach (AttackDefinition attack in new[] { right, left })
            {
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;
            }

            return new WeaponDefinition
            {
                Prefix = Torch,
                DisplayName = "Torch",
                Kind = WeaponKind.OneHanded,
                IsRound = true,
                Reach = 1.05f,
                DeflectDuration = 0.5f,
                BladeBase = 0.05f,
                BladeTip = 0.42f,
                Strike = 0.35f,
                Idle = idle,
                Attacks = new[] { right, left }
            };
        }

        /// The rondel dagger of Dark and Darker: carried point up at the right of the view, the fist under the bottom edge, the free
        /// fist raised at the lower left. Its three thrusts and the riposte are authored from footage (MisericordeAttacks): a wide
        /// thrust from behind the right shoulder, a straight jab from the breastbone, the first thrust again from a shallow windup;
        /// the riposte shoots out from the ribs. The rest and the block (the blade across the face, point left) are the pose library's.
        private static WeaponDefinition CreateMisericorde()
        {
            const int damage = 20;
            const float bladeBase = 0.08f;
            const float bladeTip = 0.38f;
            // From the hand to the disc guard and on to the point.
            const float toGuard = 0.06f;
            const float toTip = 0.32f;
            Vector3 lowElbow = new(0.32f, 1.2f, 0.12f);
            Vector3 blockElbow = new(0.45f, 1.55f, 0.32f);
            const float blockLean = 30f;
            Vector3 offRaised = OnScreen(0.35f, 0.82f, 0.36f);
            Vector3 offLow = Cm(-25f, 1f, 5f);

            BodyPose Dagger(float u, float v, float depth, float tipU, float tipV, Vector3 elbow, Vector3 offHand, float lean = 0f, float torso = 0f)
            {
                BodyPose pose = Sword(u, v, depth, tipU, tipV, 0f, torso, elbow, offHand, toTip, toGuard);
                // A square spike: the knuckles ahead and a little down whichever way it points, so the roll never flips.
                pose.Edge = Vector3.ProjectOnPlane(new Vector3(0f, -0.3f, 1f), pose.Main.Forward).normalized;
                pose.Lean = lean;

                // The free fist raised at rest or on its way there: thumb on top, the knuckles up and the curled fingers toward the middle.
                if (offHand != offLow)
                    pose.Off.Forward = Vector3.ProjectOnPlane(new Vector3(0.4f, 1f, 0.2f), pose.Off.Up).normalized;

                return pose;
            }

            // Across the face: the knuckles ahead, nearly level.
            BodyPose Across(BodyPose pose)
            {
                pose.Edge = Vector3.ProjectOnPlane(new Vector3(0f, -0.1f, 1f), pose.Main.Forward).normalized;

                return pose;
            }

            BodyPose idle = Dagger(0.71f, 0.87f, 0.26f, 0.63f, 0.17f, lowElbow, offRaised);
            // The three thrusts and the riposte: timings and rough poses of the footage keys, the clips are written from them.
            (AttackDefinition[] attacks, AttackDefinition riposte) = FootageAttacks(MisericordeAttacks.Read(), MisericordeAttacks.Spec, idle, new[] { damage, damage + 1, damage + 1 },
                Mathf.RoundToInt(damage * 1.5f), 0.85f);
            riposte.MoveMultiplier = 0.6f;
            riposte.Stagger = 0.3f;

            // The footage's hold: the blade across the face just under the crosshair, the point left and a little low, the fist
            // above the right of the view, the forearm level from the right edge.
            BodyPose block = Across(Dagger(0.605f, 0.43f, 0.4f, 0.375f, 0.595f, blockElbow, offLow, blockLean, -12f));

            return new WeaponDefinition
            {
                Prefix = Misericorde,
                DisplayName = "Misericorde",
                Kind = WeaponKind.OneHanded,
                // A square spike of a blade: no edge leads.
                IsRound = true,
                // The short grip in the middle of the fist, as the morning star's haft is held, not at the fingertips.
                PalmDepth = 0.08f,
                Reach = 1f,
                DeflectDuration = 0.5f,
                BladeBase = bladeBase,
                BladeTip = bladeTip,
                Idle = idle,
                Attacks = attacks,
                Riposte = riposte,
                CanBlock = true,
                // Tipped left and swung up out of the bottom right, the point sweeping over the upper left down to level.
                BlockRaise = 17 * Footage,
                BlockVia = new()
                {
                    PoseKey.Flow(6 * Footage, Dagger(0.72f, 0.85f, 0.28f, 0.63f, 0.3f, lowElbow, offLow), 1f),
                    PoseKey.Flow(8 * Footage, Dagger(0.725f, 0.8f, 0.3f, 0.56f, 0.13f, lowElbow, offLow), 1f),
                    PoseKey.Flow(10 * Footage, Dagger(0.7f, 0.69f, 0.33f, 0.475f, 0.2f, Cm(40f, 1.3f, 10f), offLow), 1f),
                    PoseKey.Flow(12 * Footage, Dagger(0.69f, 0.6f, 0.36f, 0.4f, 0.31f, Cm(42f, 1.4f, 12f), offLow, 0f, -6f), 1f),
                    PoseKey.Flow(14 * Footage, Across(Dagger(0.635f, 0.45f, 0.39f, 0.41f, 0.49f, blockElbow, offLow, blockLean, -12f)), 0.7f)
                },
                BlockLower = 13 * Footage,
                BlockLowerVia = new()
                {
                    PoseKey.Flow(2 * Footage, Dagger(0.72f, 0.62f, 0.38f, 0.5f, 0.6f, blockElbow, offLow), 1f),
                    PoseKey.Flow(5 * Footage, Dagger(0.82f, 0.86f, 0.34f, 0.55f, 0.38f, Cm(40f, 1.3f, 10f), offLow), 1f),
                    PoseKey.Flow(7 * Footage, Dagger(0.8f, 0.92f, 0.32f, 0.625f, 0.27f, lowElbow, offLow), 1f),
                    PoseKey.Flow(9 * Footage, Dagger(0.75f, 0.9f, 0.3f, 0.65f, 0.29f, lowElbow, Vector3.Lerp(offLow, offRaised, 0.5f)), 0.6f)
                },
                BlockImpact = 0.25f,
                BlockRecovery = 0.35f,
                BlockAngle = 70f,
                BlockMove = 0.7f,
                Block = block,
                BlockHit = Across(Dagger(0.605f, 0.46f, 0.4f, 0.375f, 0.625f, blockElbow, offLow, blockLean, -12f)),
                BlockLowered = Across(Dagger(0.605f, 0.45f, 0.4f, 0.375f, 0.615f, blockElbow, offLow, blockLean, -12f)),
                DeflectPose = Dagger(0.8f, 0.6f, 0.36f, 0.75f, 0.1f, Cm(40f, 1.35f, 5f), offLow),
                BlockSocket = WeaponSocket.RightHand,
                BlockBoxCenter = new Vector3(0f, 0f, (bladeBase + bladeTip) * 0.5f),
                BlockBoxExtents = new Vector3(0.05f, 0.05f, (bladeTip - bladeBase) * 0.5f)
            };
        }

        /// The stiletto dagger of Dark and Darker, in the left hand: authored in the right hand from the footage mirrored and baked
        /// mirrored (IsLeftHanded). Held reverse, point down out of the little finger, the pommel up past the thumb: at rest the fist
        /// stands low at the left of the view, the blade running down out of it; the other hand is never in the view. Its three stabs
        /// and the riposte are authored from footage (PoniardAttacks): down from beside the head, level in from the side, and from
        /// the other collarbone up into the crosshair; the riposte is the third stab from the block. The rest and the block (the fist
        /// straight up over the face, the blade across the view just above the crosshair) are the pose library's.
        private static WeaponDefinition CreatePoniard()
        {
            int[] damage = { 17, 17, 19 };
            const float bladeBase = -0.07f;
            const float bladeTip = -0.35f;
            // From the fist to the point.
            const float toPoint = 0.34f;

            Vector3 offLow = Cm(-25f, 1f, 5f);
            Vector3 lowElbow = Cm(30f, 1.2f, 12f);

            // The fist at (u, v) of the footage that far ahead of the eye, the point on the ray through (pointU, pointV). The
            // pose's blade is the thumb's way, to the pommel: the other way from the point.
            BodyPose At(float u, float v, float depth, float pointU, float pointV, Vector3 elbow, float torso = 0f, bool isSquare = true)
            {
                return Toward(OnScreen(1f - u, v, depth), pointU, pointV, elbow, torso, isSquare);
            }

            BodyPose Toward(Vector3 fist, float pointU, float pointV, Vector3 elbow, float torso = 0f, bool isSquare = true)
            {
                Vector3 eye = BattleAnimationLibrary.Eye;
                Vector3 ray = OnScreen(1f - pointU, pointV, 1f) - eye;
                Vector3 toEye = eye - fist;
                float b = Vector3.Dot(toEye, ray);
                float t = (-b + Mathf.Sqrt(Mathf.Max(b * b - ray.sqrMagnitude * (toEye.sqrMagnitude - toPoint * toPoint), 0f))) / ray.sqrMagnitude;

                return isSquare ? Square(fist, eye + ray * t - fist, elbow, torso) : Fist(fist, eye + ray * t - fist, elbow, torso);
            }

            // The blade as near that way as a wrist held straight lets it: square to the forearm, which comes from the elbow the
            // arm bends to toward the hint.
            BodyPose Square(Vector3 fist, Vector3 blade, Vector3 elbowHint, float torso = 0f)
            {
                const float upperArm = 0.3f;
                const float forearm = 0.43f;
                Vector3 shoulder = new(0.17f, 1.47f, -0.06f);
                Vector3 reach = fist - shoulder;
                float length = Mathf.Min(reach.magnitude, upperArm + forearm - 0.01f);
                float near = (upperArm * upperArm - forearm * forearm + length * length) / (2f * length);
                Vector3 bend = Vector3.ProjectOnPlane(elbowHint - shoulder, reach).normalized;
                Vector3 elbow = shoulder + reach.normalized * near + bend * Mathf.Sqrt(Mathf.Max(upperArm * upperArm - near * near, 0f));

                return Fist(fist, Vector3.ProjectOnPlane(blade, fist - elbow), elbow, torso);
            }

            // The fist in root space, the blade that way from it.
            BodyPose Fist(Vector3 fist, Vector3 blade, Vector3 elbow, float torso = 0f)
            {
                Vector3 thumb = -blade.normalized;
                BodyPose pose = Pose(fist, thumb, torso, 5f, elbow, offLow, 0f);
                pose.Edge = Vector3.ProjectOnPlane(fist - elbow, thumb).normalized;

                return pose;
            }

            BodyPose idle = At(0.32f, 0.82f, 0.3f, 0.45f, 1.15f, lowElbow);
            BodyPose breath = At(0.32f, 0.83f, 0.3f, 0.45f, 1.16f, lowElbow);

            // The three stabs and the riposte: timings and rough poses of the footage keys, the clips are written from them.
            (AttackDefinition[] attacks, AttackDefinition riposte) = FootageAttacks(PoniardAttacks.Read(), PoniardAttacks.Spec, idle, damage, Mathf.RoundToInt(damage[0] * 1.5f), 0.85f);
            attacks[^1].MoveMultiplier = 0.8f;
            riposte.MoveMultiplier = 0.6f;
            riposte.Stagger = 0.3f;
            riposte.Launch = 0.5f;

            // Straight up the view, the pommel leading, to the hold over the face: the fist high at the left, the palm to the
            // eye, the blade across the view down to the right, passing just above the crosshair.
            Vector3 blockElbow = Cm(25f, 1.38f, 25f);
            BodyPose block = At(0.265f, 0.2f, 0.35f, 0.65f, 0.64f, blockElbow, -12f, false);

            return new WeaponDefinition
            {
                Prefix = Poniard,
                DisplayName = "Poniard",
                Kind = WeaponKind.OneHanded,
                IsLeftHanded = true,
                // A square needle: no edge leads.
                IsRound = true,
                // The grip in the middle of the fist, the fingers closed round it, as the misericorde's.
                PalmDepth = 0.08f,
                Reach = 1f,
                DeflectDuration = 0.5f,
                BladeBase = bladeBase,
                BladeTip = bladeTip,
                Idle = idle,
                IdleBreath = breath,
                IdleCycle = 160 * Footage,
                Attacks = attacks,
                Riposte = riposte,
                CanBlock = true,
                BlockRaise = 12 * Footage,
                BlockVia = new()
                {
                    PoseKey.Flow(2 * Footage, At(0.3f, 0.6f, 0.32f, 0.5f, 0.98f, Cm(30f, 1.3f, 15f)), 1f),
                    PoseKey.Flow(4 * Footage, At(0.3f, 0.45f, 0.33f, 0.55f, 0.85f, Cm(28f, 1.35f, 20f)), 1f),
                    PoseKey.Flow(6 * Footage, At(0.3f, 0.3f, 0.34f, 0.6f, 0.74f, blockElbow, -12f), 1f),
                    PoseKey.Flow(10 * Footage, At(0.3f, 0.12f, 0.35f, 0.66f, 0.58f, blockElbow, -12f, false), 0.7f)
                },
                BlockLower = 10 * Footage,
                BlockLowerVia = new()
                {
                    PoseKey.Flow(2 * Footage, At(0.29f, 0.3f, 0.34f, 0.6f, 0.75f, blockElbow, -12f), 1.2f),
                    PoseKey.Flow(4 * Footage, At(0.35f, 0.45f, 0.33f, 0.55f, 0.85f, Cm(28f, 1.35f, 20f)), 1.2f),
                    PoseKey.Flow(6 * Footage, At(0.32f, 0.75f, 0.31f, 0.46f, 1.08f, lowElbow), 0.8f)
                },
                BlockImpact = 0.25f,
                BlockRecovery = 0.35f,
                BlockAngle = 70f,
                BlockMove = 0.7f,
                Block = block,
                BlockHit = At(0.27f, 0.23f, 0.34f, 0.65f, 0.67f, blockElbow, -12f, false),
                BlockLowered = At(0.265f, 0.21f, 0.35f, 0.65f, 0.65f, blockElbow, -12f, false),
                DeflectPose = At(0.2f, 0.3f, 0.32f, 0.55f, 0.75f, Cm(32f, 1.4f, 15f)),
                BlockSocket = WeaponSocket.RightHand,
                BlockBoxCenter = new Vector3(0f, 0f, (bladeBase + bladeTip) * 0.5f),
                BlockBoxExtents = new Vector3(0.04f, 0.04f, (bladeBase - bladeTip) * 0.5f)
            };
        }

        /// The spellbook of Dark and Darker, authored in the right hand and baked mirrored (IsLeftHanded): in the game it is
        /// the left hand's. At rest it lies open on the palm, low in the view, its spine running ahead and the pages up. To block,
        /// the other hand folds it shut and both stand it up before the eyes, pinching its sides, the forearms rising from
        /// the bottom corners of the view. It never strikes: the book only blocks and casts.
        private static WeaponDefinition CreateSpellbook()
        {
            Vector3 across = Vector3.left;
            // Open on the palm of the book hand raised before the chest, the spine steep and the pages to the eye, its head
            // just under the crosshair; the other hand rests low in the far corner of the view. The book breathes by a centimetre.
            BodyPose idle = OpenBook(new(0.085f, 1.54f, 0.47f), -3f, 40f, -2f, new(0.24f, 1.2f, 0.22f), new(-0.2f, 1.45f, 0.46f));
            BodyPose breath = OpenBook(new(0.085f, 1.55f, 0.47f), -3f, 42f, -2f, new(0.24f, 1.21f, 0.22f), new(-0.2f, 1.46f, 0.47f));
            BodyPose block = ShutBook(new(0.085f, 1.7f, 0.445f), across, Vector3.up, 0f);
            // Casting as in the footage: the book sinks to the bottom corner of the view while the free hand comes up from
            // the other one and holds the spell in its clawed fingers, palm forward; the release pulls the spell back low,
            // throws it forward with the hand open and lets the hand fall as the book comes back up.
            BodyPose lowered = OpenBook(new(0.1f, 1.3f, 0.42f), -3f, 25f, -2f, new(0.26f, 0.98f, 0.18f), Vector3.zero);
            BodyPose sinking = OpenBook(new(0.09f, 1.42f, 0.45f), -3f, 32f, -2f, new(0.25f, 1.1f, 0.2f), Vector3.zero);
            BodyPose charged = Casting(lowered, new(-0.22f, 1.67f, 0.44f), new(0.97f, -0.05f, -0.1f), new(0.05f, 0.9f, 0.4f), 0.6f);

            // The shut book between both hands, its head leant back by 'lean' and over to the book hand's other side by 'roll',
            // the fore-edge turned away from the eye by 'yaw'.
            BodyPose Shut(Vector3 hand, float lean, float roll, float yaw = 0f)
            {
                Quaternion turn = Quaternion.Euler(-lean, yaw, roll);

                return ShutBook(hand, turn * across, turn * Vector3.up, 0f);
            }

            return new WeaponDefinition
            {
                Prefix = Spellbook,
                DisplayName = "Spellbook",
                IsLeftHanded = true,
                Kind = WeaponKind.TwoHanded,
                Reach = 1f,
                DeflectDuration = 0.4f,
                BladeBase = 0f,
                BladeTip = BookWidth,
                Strike = BookWidth * 0.5f,
                IsHeldAcross = true,
                // A book has no edge to lead a cut with: it keeps the turn of the footage.
                IsRound = true,
                Idle = idle,
                IdleBreath = breath,
                IdleCycle = 160 * Footage,
                // As in the footage (mirrored, the book hand is the left one there): the book comes up shut from below the view
                // past the middle, stands up before the chest between both hands, opens on the palm and settles into the idle.
                EquipVia = new()
                {
                    new(0f, Shut(new(-0.06f, 1.18f, 0.32f), 10f, 25f)),
                    PoseKey.Flow(12 * Frame, Shut(new(0.055f, 1.505f, 0.42f), 5f, 8f, 20f), 1f),
                    PoseKey.Flow(18 * Frame, Shut(new(0.085f, 1.54f, 0.43f), 12f, 0f, 25f), 0.7f),
                    PoseKey.Flow(30 * Frame, OpenBook(new(0.11f, 1.52f, 0.46f), -3f, 50f, -2f, new(0.24f, 1.2f, 0.22f), new(-0.2f, 1.4f, 0.44f)), 1f),
                    new(44 * Frame, idle)
                },
                // Back the same way: lifted a little, folded shut by the other hand, stood up and laid over sideways down
                // into the far bottom corner and out of the view.
                UnequipVia = new()
                {
                    new(0f, idle),
                    PoseKey.Flow(6 * Frame, OpenBook(new(0.09f, 1.57f, 0.47f), -3f, 46f, -2f, new(0.24f, 1.22f, 0.22f), new(-0.16f, 1.5f, 0.48f)), 1f),
                    PoseKey.Flow(14 * Frame, Shut(new(0.1f, 1.55f, 0.43f), 10f, 0f, 20f), 1f),
                    PoseKey.Flow(20 * Frame, Shut(new(0.11f, 1.58f, 0.42f), 5f, 10f, 15f), 1f),
                    PoseKey.Flow(28 * Frame, Shut(new(0f, 1.53f, 0.4f), 5f, 40f, 0f), 1.2f),
                    new(36 * Frame, Shut(new(0f, 1.22f, 0.32f), 10f, 55f), Ease.Out)
                },
                UnequipHidden = 33 * Frame,
                CastVia = new()
                {
                    new(0f, idle),
                    new(16 * Frame, Casting(sinking, new(-0.29f, 1.42f, 0.42f), new(0.9f, -0.3f, 0.3f), new(0.3f, 0.85f, 0.4f), 0.4f)),
                    new(28 * Frame, Casting(lowered, new(-0.25f, 1.58f, 0.44f), new(0.95f, -0.2f, 0.1f), new(0.2f, 0.9f, 0.35f), 0.55f)),
                    new(48 * Frame, charged, Ease.Out)
                },
                CastReleaseVia = new()
                {
                    new(0f, charged),
                    new(8 * Frame, Casting(sinking, new(-0.18f, 1.62f, 0.4f), new(0f, 1f, -0.2f), new(0.2f, 0.2f, 0.95f), 0.35f)),
                    new(21 * Frame, Casting(sinking, new(-0.15f, 1.69f, 0.62f), new(1f, 0f, -0.15f), new(0.1f, 0.8f, 0.6f), 1f), Ease.Out),
                    new(34 * Frame, Casting(idle, new(-0.2f, 1.6f, 0.56f), new(1f, 0f, -0.12f), new(0.1f, 0.6f, 0.8f), 0.9f)),
                    new(47 * Frame, Casting(idle, new(-0.25f, 1.35f, 0.42f), new(1f, 0f, 0f), new(0f, 0.5f, 0.85f), 0.6f)),
                    new(58 * Frame, idle)
                },
                CanBlock = true,
                BlockRaise = 16 * Footage,
                BlockVia = new()
                {
                    // Folded shut low before the chest, then straight up past the hold, a little over it, and settled.
                    new(5 * Footage, ShutBook(new(0.148f, 1.6f, 0.445f), across, Vector3.up, 0f), Ease.Linear),
                    new(8 * Footage, ShutBook(new(0.12f, 1.665f, 0.445f), across, Vector3.up, 0f), Ease.Linear),
                    new(11 * Footage, ShutBook(new(0.09f, 1.725f, 0.43f), across, Vector3.up, 0f), Ease.Out)
                },
                BlockLower = 18 * Footage,
                BlockImpact = 0.25f,
                BlockRecovery = 0.3f,
                BlockAngle = 80f,
                BlockMove = 0.6f,
                Block = block,
                BlockHit = ShutBook(new(0.085f, 1.72f, 0.405f), across, new(0f, 1f, -0.12f), -4f),
                BlockLowered = ShutBook(new(0.085f, 1.68f, 0.435f), across, Vector3.up, 0f),
                DeflectPose = ShutBook(new(0.085f, 1.54f, 0.395f), across, new(0f, 1f, -0.2f), -4f),
                BlockSocket = WeaponSocket.RightHand,
                BlockBoxCenter = new Vector3(0f, -0.03f, BookWidth * 0.5f),
                BlockBoxExtents = new Vector3(0.04f, 0.13f, BookWidth * 0.5f)
            };
        }

        /// Taken out from over the right shoulder: the hand goes up on a bent elbow behind the shoulder, closes on the grip
        /// there (the weapon appears at DrawReach), brings it forward past the head, the head up, and down into the idle.
        /// The haft stands as upright as it can square to the forearm and the knuckles go on along it: an upright haft
        /// left to the solve bent the wrist and twisted the arm round.
        private static List<PoseKey> OverShoulder(BodyPose idle)
        {
            List<PoseKey> keys = new() { new(0f, idle) };

            foreach ((float time, Vector3 elbow, Vector3 hand, float elevation, float slope) in s_overShoulder)
            {
                Vector3 forearm = hand - elbow;
                Vector3 haft = Vector3.ProjectOnPlane(Quaternion.Euler(-elevation, 0f, 0f) * Vector3.forward, forearm);
                BodyPose pose = Pose(hand, haft, 0f, 0f, elbow, idle.Off.Position, 0f);
                pose.Main.Up = forearm;
                keys.Add(PoseKey.Flow(time, pose, slope));
            }

            keys.Add(new PoseKey(DrawTime, idle));

            return keys;
        }

        /// The shield arm of a draw over the shoulders, at the keys of OverShoulder: the forearm with the shield on it
        /// carried as one piece from its rest to run from 'elbow' to 'hand', the mirror of the weapon arm, the fist turned
        /// about it as the weapon hand's is (its thumb upright at rest goes where the haft would).
        private static BodyPose ShieldOverShoulder(BodyPose rest, Vector3 elbow, Vector3 hand, float elevation)
        {
            Vector3 restElbow = rest.Off.ElbowWeight > 0f ? rest.Off.Elbow : new Vector3(-0.29f, 1.16f, -0.03f);
            HandPose off = rest.Off;
            Vector3 restForearm = off.Position - restElbow;
            Vector3 forearm = hand - elbow;
            Vector3 thumb = Vector3.ProjectOnPlane(Quaternion.Euler(-elevation, 0f, 0f) * Vector3.forward, forearm);
            Quaternion turn = Quaternion.LookRotation(forearm, thumb) * Quaternion.Inverse(Quaternion.LookRotation(restForearm,
                Vector3.ProjectOnPlane(Vector3.up, restForearm)));
            off.Position = elbow + turn * (off.Position - restElbow);
            off.Forward = turn * off.Forward;
            off.Up = turn * off.Up;
            off.Elbow = elbow;
            off.ElbowWeight = 1f;
            rest.Off = off;

            return rest;
        }

        /// The book open on the palm of the book hand: the spine along the fingers at that yaw and elevation, the pages
        /// facing up and back, rolled about the spine toward the outer board. The other hand is a loose fist, thumb up.
        private static BodyPose OpenBook(Vector3 hand, float yaw, float elevation, float roll, Vector3 elbow, Vector3 offHand)
        {
            Quaternion turn = Quaternion.Euler(-elevation, yaw, roll);
            Vector3 fingers = turn * Vector3.forward;
            BodyPose pose = Pose(hand, Vector3.Cross(turn * Vector3.up, fingers), 0f, 0f, elbow, offHand, 0f);
            pose.Edge = fingers;
            pose.Off.Forward = Vector3.ProjectOnPlane(Vector3.up, pose.Off.Up);
            pose.OffOpen = 0.3f;

            return pose;
        }

        /// The book pose with the free hand somewhere else: thumb and fingers as straightened fingers would point, 'open' 0 = a fist.
        private static BodyPose Casting(BodyPose book, Vector3 hand, Vector3 thumb, Vector3 fingers, float open)
        {
            book.Off = new HandPose(hand, thumb, fingers);
            book.OffOpen = open;

            return book;
        }

        /// The shut book between both hands pinching its sides, the book hand on the spine and the other one on the
        /// fore-edge 'across' from it, the head of the book toward 'top': thumbs on the front cover slanting up and in, the
        /// fingers round the back one, so a hand's knuckles point where the back cover faces.
        private static BodyPose ShutBook(Vector3 hand, Vector3 across, Vector3 top, float pitch)
        {
            Vector3 back = Vector3.Cross(top, across).normalized;
            Vector3 side = across.normalized * Mathf.Cos(DungeonWeaponPrefabBuilder.BookThumb * Mathf.Deg2Rad);
            Vector3 up = top.normalized * Mathf.Sin(DungeonWeaponPrefabBuilder.BookThumb * Mathf.Deg2Rad);
            Vector3 offHand = hand + across.normalized * BookWidth;
            // The forearms run on behind the knuckles, a little out and down, as the footage has them rise from the bottom
            // corners of the view: an elbow out to the side bent the wrists past 85 degrees.
            Vector3 drop = new Vector3(0f, -0.12f, 0f) - back * 0.24f - across.normalized * 0.1f;
            BodyPose pose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.TwoHanded(hand, side + up, 0f, 0f, pitch), hand + drop,
                offHand + Vector3.Reflect(drop, across.normalized));
            pose.Edge = back;
            pose.Main.Up = back;
            pose.Off.Position = offHand;
            pose.Off.Forward = up - side;
            pose.Off.Up = back;

            return pose;
        }

        private static WeaponDefinition CreateRatBite()
        {
            WeaponDefinition definition = CreateFists();
            definition.DisplayName = "Rat Bite";
            definition.Attacks[0].Damage = 2;
            definition.Attacks[1].Damage = 2;
            definition.CanBlock = false;

            return definition;
        }

        public static WeaponDefinition Find(IEnumerable<WeaponDefinition> definitions, string prefix)
        {
            foreach (WeaponDefinition definition in definitions)
            {
                if (definition.Prefix == prefix)
                    return definition;
            }

            return null;
        }

        /// Bare hands of Dark and Darker. Open hands wait low in the view; a hook comes round from the right, then one
        /// from the left, each while the other hand reaches out at the target; the block shuts both forearms before
        /// the face. A fist is a short blade that runs across it, from the palm to the thumb.
        private static WeaponDefinition CreateFists()
        {
            // The guard of D:\GameDevelopment\idle_anim_ref.mp4 (the lobby: the character turns under a still camera, its joints
            // are triangulated off the turn). He stands upright, the chest a little to the right and the head on the target;
            // the right hand is a fist, the left one half open and a hand further out, both upright before the shoulders
            // with the palms facing each other, the elbows low and wide. The hands are 8-10 cm above the footage: that is
            // where the first-person view still shows them (the user's pick, 2026-12-14).
            // It breathes: the hands sink and draw back 1.5 cm with the chest once every 94 video frames, at their own pace.
            BodyPose idle = BattleAnimationLibrary.Elbows(
                BattleAnimationLibrary.Guard(new(0.204f, 1.531f, 0.372f), new(-0.12f, 0.64f, -0.76f), new(-0.37f, 0.68f, 0.63f), 0f, -2.5f),
                new(0.318f, 1.191f, 0.114f), new(-0.331f, 1.165f, 0.108f));
            idle.Off = new HandPose(new(-0.185f, 1.51f, 0.421f), new(0.17f, 0.76f, -0.63f), new(0.36f, 0.55f, 0.76f)) { Elbow = idle.Off.Elbow, ElbowWeight = 1f };
            idle.OffOpen = 0.45f;
            idle.Spine.y = 7.5f;
            idle.Head = new Vector3(7.5f, -7.5f, 0f);
            // The block of D:are_hands_start_block_hold_end.mp4: fists shut low, swing up to vertical fists (thumbs up, knuckles at
            // the enemy) before the forehead, the forearms two columns from the bottom edge; let go, they drop and open on the way down.
            Vector3 upThumb = new Vector3(1f, 0.05f, -0.1f);
            Vector3 upFingers = new Vector3(0f, 1f, 0.1f);
            BodyPose hold = Fists2(0.535f, 0.05f, 0.455f, 0.09f, upThumb, upFingers, 0f, 0.23f);
            BodyPose breath = idle;
            breath.Main.Position += new Vector3(0f, -0.014f, -0.015f);
            breath.Off.Position += new Vector3(0f, -0.014f, -0.015f);
            breath.Spine.x -= 1f;

            return new WeaponDefinition
            {
                Prefix = Fists,
                DisplayName = "Bare Hands",
                Kind = WeaponKind.OneHanded,
                Reach = 0.9f,
                DeflectDuration = 0.4f,
                BladeBase = 0f,
                BladeTip = 0.12f,
                IsUnarmed = true,
                Idle = idle,
                IdleBreath = breath,
                IdleCycle = 94 * Frame,
                // The left hook is authored as a right one and played mirrored, so its screen positions are mirrored too.
                Attacks = new[]
                {
                    // Falls through the low left corner; the left one stays level and leaves through the right edge.
                    Hook(false, 26, 51, 12, new(0.065f, 1.58f, 0.52f), new(0.33f, 1.7f, 0.42f), new(-0.4f, 1.58f, 0.4f),
                        new(-0.1f, 1.56f, 0.36f), 35f, -65f),
                    Hook(true, 14, 26, 14, new(-0.03f, 1.55f, 0.52f), new(0.35f, 1.67f, 0.42f), new(-0.45f, 1.64f, 0.42f),
                        new(-0.11f, 1.58f, 0.36f), 35f, -75f)
                },
                CanBlock = true,
                BlockRaise = 16 * Footage,
                BlockVia = new()
                {
                    new(2 * Footage, Fists2(0.63f, 0.84f, 0.38f, 0.84f, new(-1f, 0f, 0f), new(0f, 0.5f, 0.85f), 0f, 0.3f), Ease.Linear),
                    new(4 * Footage, Fists2(0.6f, 0.7f, 0.37f, 0.72f, new(-0.2f, 0.5f, -0.85f), new(0f, 0.85f, 0.5f), 0f, 0.27f), Ease.Linear),
                    new(6 * Footage, Fists2(0.57f, 0.31f, 0.4f, 0.3f, new(0.6f, 0.2f, -0.75f), upFingers, 0f, 0.22f), Ease.Linear),
                    new(8 * Footage, Fists2(0.55f, 0.07f, 0.43f, 0.08f, new(0.85f, 0.1f, -0.5f), upFingers, 0f, 0.235f), Ease.Linear),
                    new(10 * Footage, Fists2(0.54f, 0.04f, 0.45f, 0.06f, upThumb, upFingers, 0f, 0.23f), Ease.Linear),
                    new(13 * Footage, Fists2(0.535f, 0.01f, 0.455f, 0.04f, upThumb, upFingers, 0f, 0.23f), Ease.Out)
                },
                BlockLower = 16 * Footage,
                BlockLowerVia = new()
                {
                    new(4 * Footage, Fists2(0.56f, 0.34f, 0.4f, 0.34f, upThumb, upFingers, 0.1f, 0.21f), Ease.Linear),
                    new(6 * Footage, Fists2(0.59f, 0.6f, 0.37f, 0.57f, new(-0.7f, 0.4f, -0.6f), new(0f, 0.8f, 0.6f), 0.2f, 0.25f), Ease.Linear),
                    new(8 * Footage, Fists2(0.6f, 0.72f, 0.37f, 0.7f, new(-0.9f, 0.3f, -0.3f), new(0f, 0.6f, 0.8f), 0.3f, 0.28f), Ease.Linear),
                    new(10 * Footage, Fists2(0.62f, 0.85f, 0.37f, 0.82f, new(-0.9f, 0.3f, -0.3f), new(-0.1f, 0.5f, 0.85f), 0.3f, 0.3f), Ease.Linear)
                },
                BlockImpact = 0.25f,
                BlockRecovery = 0.3f,
                BlockAngle = 80f,
                BlockMove = 0.7f,
                Block = hold,
                BlockHit = Shifted(hold, new(0f, 0f, -0.05f)),
                BlockLowered = Shifted(hold, new(0f, 0f, -0.02f)),
                DeflectPose = idle,
                BlockSocket = WeaponSocket.LeftHand,
                BlockBoxCenter = Vector3.zero,
                BlockBoxExtents = new Vector3(0.14f, 0.14f, 0.08f)
            };
        }

        /// Both fists placed by their screen centres (u right, v down) that far before the eye; the grip sits 0.1 m past the
        /// fist's centre along the fingers. The left hand mirrors the right one's hold.
        private static BodyPose Fists2(float rightU, float rightV, float leftU, float leftV, Vector3 thumb, Vector3 fingers, float open, float depth)
        {
            // The game's view shows raised hands higher than the rig's eye: drop them, or the fists leave the top edge.
            float drop = rightV < 0.5f ? RaisedFistDrop : 0f;
            rightV += drop;
            leftV += drop;
            BodyPose pose = BattleAnimationLibrary.Guard(OnScreen(rightU, rightV, depth) + fingers.normalized * 0.1f, thumb, fingers, open);
            pose.Off.Position = OnScreen(leftU, leftV, depth) + Vector3.Scale(fingers.normalized, new Vector3(-1f, 1f, 1f)) * 0.1f;
            pose.Main.Up = fingers.normalized;

            // Raised, the forearms close together up to the elbows; on the way up the elbows come in from the sides. An elbow hint level
            // with the shoulder (0.36 m under the fist since Eye is 1.67) flips the solve to straight arms.
            float side = Mathf.Lerp(0.03f, 0.15f, Mathf.InverseLerp(0.45f, 0.6f, rightV));

            return rightV < 0.5f
                ? BattleAnimationLibrary.Elbows(pose, pose.Main.Position + new Vector3(side, -0.3f, -0.14f), pose.Off.Position + new Vector3(-side, -0.3f, -0.14f))
                : pose;
        }

        private static Vector3 OnScreen(float u, float v, float depth)
        {
            Vector3 eye = BattleAnimationLibrary.Eye;

            return new Vector3(eye.x + (2f * u - 1f) * 1.364f * depth, eye.y - (2f * v - 1f) * 0.767f * depth, eye.z + depth);
        }

        /// A one-handed sword read off the screen: the crossguard at (u, v) that far ahead of the eye, the tip on the ray through
        /// (tipU, tipV), the edge turned from square to the view (the flat to the camera, 0) to along it (edge on, 1),
        /// and on past the edge to the other flat (-1).
        private static BodyPose Sword(float u, float v, float depth, float tipU, float tipV, float edgeOn, float torso, Vector3 elbow, Vector3 offHand,
            float guardToTip = 0.8f, float gripToGuard = 0.1f)
        {
            Vector3 eye = BattleAnimationLibrary.Eye;
            Vector3 guard = OnScreen(u, v, depth);
            Vector3 ray = OnScreen(tipU, tipV, 1f) - eye;
            Vector3 toEye = eye - guard;
            float b = Vector3.Dot(toEye, ray);
            float t = (-b + Mathf.Sqrt(b * b - ray.sqrMagnitude * (toEye.sqrMagnitude - guardToTip * guardToTip))) / ray.sqrMagnitude;
            Vector3 blade = (eye + ray * t - guard).normalized;
            Vector3 view = guard - eye;
            BodyPose pose = Pose(guard - blade * gripToGuard, blade, torso, 5f, elbow, offHand, 0f);
            pose.Edge = Vector3.Slerp(Vector3.Cross(view, blade).normalized * (edgeOn < 0f ? -1f : 1f), Vector3.ProjectOnPlane(view, blade).normalized, edgeOn < 0f ? 1f + edgeOn : edgeOn);

            return pose;
        }

        private static BodyPose Shifted(BodyPose pose, Vector3 offset)
        {
            pose.Main.Position += offset;
            pose.Off.Position += offset;

            return pose;
        }

        /// A haymaker. The free hand reaches out open at the target while the fist swings out of view low on its side; the
        /// free hand sinks away and the fist comes in from the edge of the view, palm down with the forearm level and the
        /// elbow out at its height, the chest turning with it. Past the crosshair the fist rolls over, palm under, the
        /// elbow above it, and leaves past the other edge. Times in video frames of D:\bare_hands_attack_1_2.mp4
        /// (attack 1 at 46, attack 2 at 136).
        private static AttackDefinition Hook(bool isOffHand, int reachAt, int windup, int active, Vector3 reach, Vector3 enter, Vector3 exit,
            Vector3 exitElbow, float exitRoll, float turn)
        {
            const float recovery = 40 * Footage;
            Vector3 low = new Vector3(-0.2f, 1.3f, 0.3f);
            Vector3 fingers = new Vector3(0.35f, 0.45f, 0.8f);
            float windupTime = windup * Footage;
            float activeTime = active * Footage;

            // The fist at the end of the forearm from 'elbow', knuckles along it or along 'knuckles'; 'roll' 0 = palm down,
            // 90 = thumb up.
            BodyPose Fist(Vector3 fist, Vector3 elbow, float roll, float yaw, Vector3 knuckles = default)
            {
                Vector3 forearm = (fist - elbow).normalized;
                Vector3 flat = Vector3.Cross(forearm, Vector3.up).normalized;
                BodyPose pose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.Punch(fist, low, fingers, 0.3f, yaw, 8f), elbow, Vector3.zero);
                pose.Main.Forward = flat * Mathf.Cos(roll * Mathf.Deg2Rad) + Vector3.Cross(flat, forearm) * Mathf.Sin(roll * Mathf.Deg2Rad);
                pose.Edge = knuckles == Vector3.zero ? forearm : knuckles.normalized;

                return pose;
            }

            return new AttackDefinition
            {
                Windup = windupTime, Active = activeTime, Recovery = recovery,
                ComboStart = windupTime + activeTime * 0.5f, ComboEnd = windupTime + activeTime + recovery * 0.65f,
                Damage = 8, MoveMultiplier = 0.8f, IsOffHand = isOffHand, Launch = 1f,
                Raise = new()
                {
                    Via(reachAt, BattleAnimationLibrary.Punch(new(0.36f, 1.34f, 0.1f), reach, fingers, 1f, 15f), 0.5f),
                    Via(windup - 6, Fist(new(0.45f, 1.52f, 0.12f), new(0.45f, 1.42f, -0.16f), 30f, 30f))
                },
                WindupPose = Fist(enter, new(0.44f, 1.6f, 0.05f), 0f, 35f),
                // The knuckles lead level, not up along the rising forearm.
                MidPose = Fist(new(0.12f, 1.72f, 0.5f), new(0.25f, 1.6f, 0.25f), 0f, -15f, new(-0.4f, 0f, 0.9f)),
                EndPose = Fist(exit, exitElbow, exitRoll, turn),
                Return = new() { Via(windup + active + 6, Fist(new(-0.35f, 1.25f, 0.3f), new(-0.05f, 1.3f, 0.15f), exitRoll, turn + 10f), 0.6f) }
            };
        }

        /// The arming sword of Dark and Darker, carried upright before the right hip with the left hand hanging free. The
        /// series is a forehand from behind the head over the right shoulder to the left hip, a backhand from beside the
        /// face over the left shoulder down to the right, and a thrust from the arm held out to the right. A blocked hit is
        /// answered from the low guard with an overhead cut from behind the head down the right side. Keyed here, not
        /// captured: the user kept these over the footage capture (2026-12-21, again 2026-12-26).
        private static WeaponDefinition CreateArmingSword()
        {
            const int damage = 27;
            // Real proportions (0.93 m long, 0.69 m blade, 21 cm guard); the strike point stays where the clips were solved for.
            WeaponDefinition sword = CreateArmingSword("Arming Sword", ArmingSword, 0.105f, 0.79f, 1.4f);
            sword.Strike = ArmingStrike;
            BodyPose upright = At(Cm(20f, 1.1f, 35f), 0f, 78f, 0f, 5f, Cm(25f, 1f, 10f), Cm(-25f, 1f, 5f), 10f);
            BodyPose levelLow = At(Cm(20f, 1f, 30f), 0f, 0f, 5f, 5f, Cm(25f, 1f, 5f), Cm(-25f, 1f, 5f), 30f);
            // The arm hangs out to the right and back after a cut down the right side.
            BodyPose outBack = At(Cm(48f, 1f, -25f), 115f, -15f, 30f, 10f, Cm(34f, 1.22f, -24f), Cm(-40f, 1f, 10f), 55f);
            BodyPose lowForward = At(Cm(28f, 0.95f, 15f), 35f, -15f, 15f, 5f, Cm(28f, 1f, 0f), Cm(-30f, 1f, 5f), 30f);

            // Cocked behind the head, round over the right shoulder and down across the body to the left hip.
            AttackDefinition forehand = new AttackDefinition
            {
                Windup = 25 * Footage, Active = 11 * Footage, Recovery = 60 * Footage, Damage = damage, MoveMultiplier = 0.7f, Launch = 1f,
                Raise = new()
                {
                    Via(6, At(Cm(25f, 1.45f, 25f), -150f, 45f, 10f, 0f, Cm(40f, 1.2f, 10f), Cm(-35f, 1f, 5f))),
                    Via(12, At(Cm(28f, 1.83f, 12f), -130f, 5f, 25f, -5f, Cm(45f, 1.5f, 0f), Cm(-40f, 1f, 10f)), 0.5f),
                    Via(22, At(Cm(25f, 1.83f, 15f), 180f, 15f, 25f, -5f, Cm(45f, 1.5f, 0f), Cm(-40f, 1f, 10f)), 0.5f)
                },
                WindupPose = At(Cm(22f, 1.8f, 25f), 160f, 50f, 15f, 0f, Cm(38f, 1.5f, 10f), Cm(-35f, 1.05f, 0f)),
                MidPose = Peak(Cm(10f, 1.44f, 45f), -25f, 10f, Cm(20f, 1.35f, 25f), Cm(-35f, 1.05f, -45f), 50f),
                EndPose = At(Cm(-10f, 1f, 50f), -45f, -40f, -45f, 15f, Cm(5f, 1.15f, 25f), Cm(-38f, 1f, -35f), 60f),
                Return = new()
                {
                    Via(42, At(Cm(-25f, 0.95f, 25f), -115f, -30f, -50f, 15f, Cm(-5f, 1.1f, 18f), Cm(-38f, 1f, -32f), 50f), 0.5f),
                    Via(56, At(Cm(-25f, 0.97f, 25f), -120f, 45f, -45f, 10f, Cm(-5f, 1.1f, 15f), Cm(-30f, 1.05f, -10f), 20f)),
                    Via(66, At(Cm(0f, 1f, 35f), -60f, 75f, -15f, 5f, Cm(10f, 1f, 15f), Cm(-25f, 1f, 0f))),
                    Via(78, upright)
                }
            };
            // Up the left side to beside the face, the blade level behind the head, then over the left shoulder down to the right.
            AttackDefinition backhand = new AttackDefinition
            {
                Windup = 30 * Footage, Active = 8 * Footage, Recovery = 56 * Footage, Damage = damage, MoveMultiplier = 0.7f, Launch = 1f,
                Raise = new()
                {
                    Via(6, At(Cm(-22f, 0.95f, 25f), -90f, -20f, -40f, 10f, Cm(0f, 1.1f, 15f), Cm(-35f, 0.95f, -30f), 30f)),
                    Via(10, At(Cm(-15f, 1.2f, 30f), -120f, 60f, -45f, 5f, Cm(0f, 1.1f, 20f), Cm(-35f, 1f, 0f))),
                    Via(16, At(Cm(-20f, 1.55f, 25f), 180f, 5f, -70f, -5f, Cm(-5f, 1.38f, 18f), Cm(-50f, 0.95f, 5f)), 0.5f),
                    Via(28, At(Cm(-20f, 1.57f, 25f), 180f, 10f, -70f, -5f, Cm(-5f, 1.38f, 18f), Cm(-50f, 0.95f, 5f)), 0.5f)
                },
                WindupPose = At(Cm(-15f, 1.57f, 25f), -160f, 15f, -65f, 0f, Cm(-5f, 1.38f, 18f), Cm(-50f, 0.95f, 5f)),
                MidPose = Peak(Cm(12f, 1.44f, 45f), -15f, 5f, Cm(15f, 1.4f, 25f), Cm(-50f, 1f, 10f), 50f),
                EndPose = At(Cm(30f, 1.05f, 35f), 60f, -45f, 20f, 10f, Cm(27f, 1.22f, 15f), Cm(-50f, 1f, 10f), 55f),
                Return = new()
                {
                    Via(40, At(Cm(42f, 0.97f, 0f), 90f, -45f, 25f, 10f, Cm(34f, 1.2f, -10f), Cm(-48f, 1f, 10f), 65f), 0.5f),
                    Via(56, outBack, 0.5f),
                    Via(74, lowForward),
                    Via(80, levelLow),
                    Via(87, upright)
                },
                After = forehand
            };
            // From the backhand's end the blade swings in level to point ahead, the fist drawn back beside the right shoulder,
            // hangs aimed, then a straight punch along the blade into the crosshair, held, and the tip rises back to upright.
            // The thumb-up roll the thrust carries from the backhand's end: the keys either side of the strike keep it, or the
            // arm solve gives them a roll of their own and the blade turns about its axis just before and after the hit.
            BodyPose Edged(BodyPose pose)
            {
                pose.Edge = new Vector3(0.53f, -0.78f, 0.33f);

                return pose;
            }

            AttackDefinition thrust = new AttackDefinition
            {
                Windup = 35 * Footage, Active = 9 * Footage, Recovery = 48 * Footage, Damage = Mathf.RoundToInt(damage * 1.1f), MoveMultiplier = 0.6f, Stagger = 0.2f, Launch = 1f,
                Raise = new()
                {
                    Via(8, At(Cm(45f, 1.38f, -15f), 65f, 0f, 40f, 0f, Cm(35f, 1.35f, -35f), Cm(-25f, 1f, 5f), 50f)),
                    Via(14, At(Cm(42f, 1.42f, -20f), 25f, 3f, 40f, 0f, Cm(32f, 1.38f, -40f), Cm(-25f, 1f, 5f), 55f)),
                    Via(20, Edged(At(Cm(38f, 1.43f, -20f), -18f, 8f, 35f, 0f, Cm(30f, 1.4f, -42f), Cm(-25f, 1f, 5f), 65f)), 0.5f),
                    Via(30, Edged(At(Cm(37f, 1.43f, -16f), -18f, 8f, 30f, 0f, Cm(30f, 1.4f, -40f), Cm(-25f, 1f, 5f), 65f)), 0.5f)
                },
                WindupPose = At(Cm(34f, 1.44f, -8f), -17f, 9f, 25f, 0f, Cm(32f, 1.4f, -32f), Cm(-25f, 1f, 5f), 65f),
                MidPose = Peak(Cm(16f, 1.51f, 38f), 0f, 6f, Cm(37f, 1.32f, 12f), Cm(-25f, 1f, 10f), 95f),
                EndPose = At(Cm(15f, 1.52f, 41f), -14f, 14f, -3f, 6f, Cm(37f, 1.32f, 12f), Cm(-25f, 1f, 10f), 95f),
                Return = new()
                {
                    Via(56, Edged(At(Cm(15f, 1.51f, 40f), -14f, 15f, -3f, 6f, Cm(37f, 1.31f, 12f), Cm(-25f, 1f, 10f), 95f)), 0.5f),
                    Via(70, At(Cm(20f, 1.38f, 45f), -5f, 35f, -5f, 5f, Cm(33f, 1.25f, 12f), Cm(-25f, 1f, 5f), 70f)),
                    Via(84, At(Cm(25f, 1.22f, 32f), 0f, 70f, 0f, 5f, Cm(30f, 1.05f, 2f), Cm(-25f, 1f, 5f), 15f))
                },
                After = backhand
            };

            // From the low guard up past the left of the face to behind the head, then over the top steeply down the right.
            AttackDefinition riposte = new AttackDefinition
            {
                Windup = 25 * Footage, Active = 8 * Footage, Recovery = 56 * Footage, Damage = Mathf.RoundToInt(damage * 1.5f), MoveMultiplier = 0.5f, Stagger = 0.4f, Launch = 1f,
                Raise = new()
                {
                    Via(6, At(Cm(0f, 1.3f, 35f), -90f, 70f, -25f, 5f, Cm(15f, 1.1f, 15f), Cm(-20f, 1f, 5f))),
                    Via(12, At(Cm(-10f, 1.6f, 30f), -160f, 40f, -40f, 0f, Cm(10f, 1.4f, 20f), Cm(-30f, 0.95f, 0f))),
                    Via(18, At(Cm(-20f, 1.9f, 15f), -170f, 15f, -60f, -5f, Cm(10f, 1.62f, 5f), Cm(-30f, 0.95f, 0f)), 0.5f),
                    Via(22, At(Cm(-18f, 1.9f, 18f), 180f, 20f, -55f, -5f, Cm(10f, 1.62f, 5f), Cm(-30f, 0.95f, 0f)), 0.5f)
                },
                WindupPose = At(Cm(0f, 1.75f, 28f), -130f, 55f, -40f, 0f, Cm(20f, 1.5f, 12f), Cm(-30f, 0.95f, 0f), 40f),
                MidPose = Peak(Cm(12f, 1.44f, 45f), 0f, 10f, Cm(20f, 1.38f, 25f), Cm(-35f, 1f, 5f), 50f),
                EndPose = At(Cm(25f, 1f, 35f), 30f, -70f, 20f, 15f, Cm(25f, 1.15f, 15f), Cm(-35f, 1f, 5f), 65f),
                Return = new()
                {
                    Via(38, At(Cm(28f, 0.95f, 5f), 85f, -55f, 25f, 15f, Cm(26f, 1.18f, -10f), Cm(-40f, 1f, 5f), 65f), 0.5f),
                    Via(50, outBack, 0.5f),
                    Via(66, lowForward),
                    Via(72, levelLow),
                    Via(80, upright)
                }
            };

            foreach (AttackDefinition attack in new[] { forehand, backhand, thrust, riposte })
            {
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;
            }

            sword.Attacks = new[] { forehand, backhand, thrust };
            sword.Riposte = riposte;
            sword.DeflectPose = At(Cm(34f, 1.62f, 10f), 45f, 63f, 12f, -6f, Cm(42f, 1.35f, 0f), Cm(-25f, 1f, 5f));

            return sword;
        }

        /// A one-handed sword: its rest, taking out and block keyed here; its swings are set by the caller.
        private static WeaponDefinition CreateArmingSword(string name, string prefix, float bladeBase, float bladeTip, float reach)
        {
            Vector3 offHand = Cm(-25f, 1f, 5f);
            Vector3 lowElbow = new(0.55f, 1.3f, 0.35f);
            Vector3 blockElbow = new(0.4f, 1.3f, 0.3f);
            // The footage's first frame: the blade upright at the right of the view, flat to the camera, the fist under the bottom edge.
            BodyPose idle = Sword(0.72f, 0.8f, 0.45f, 0.72f, -0.3f, 0.3f, 0f, lowElbow, offHand);

            WeaponDefinition sword = new WeaponDefinition
            {
                Prefix = prefix,
                DisplayName = name,
                Kind = WeaponKind.OneHanded,
                Reach = reach,
                DeflectDuration = 0.6f,
                BladeBase = bladeBase,
                BladeTip = bladeTip,
                Idle = idle,
                CanBlock = true,
                BlockRaise = 14 * Footage,
                // The fist rises out of the bottom right while the blade sweeps like a clock hand from 12 to 9 through the upper
                // left, its tip above the guard until it lies level; the fist turns its knuckles up on the way, so the blade rolls
                // over its edge from one flat to the other and holds with the crossguard upright.
                BlockVia = new()
                {
                    PoseKey.Flow(2 * Footage, Sword(0.76f, 0.8f, 0.45f, 0.68f, -0.3f, 0.6f, 0f, lowElbow, offHand), 1f),
                    PoseKey.Flow(4 * Footage, Sword(0.74f, 0.71f, 0.45f, 0.56f, -0.2f, 0.9f, -3f, lowElbow, offHand), 1f),
                    PoseKey.Flow(7 * Footage, Sword(0.72f, 0.61f, 0.46f, 0.29f, 0.25f, -0.5f, -6f, new(0.45f, 1.3f, 0.2f), offHand), 1f),
                    PoseKey.Flow(9 * Footage, Sword(0.74f, 0.5f, 0.45f, 0.2f, 0.38f, -1f, -10f, blockElbow, offHand), 1f),
                    PoseKey.Flow(11 * Footage, Sword(0.76f, 0.45f, 0.45f, 0.27f, 0.49f, -1f, -10f, blockElbow, offHand), 0.6f)
                },
                BlockLower = 16 * Footage,
                // The raise in reverse: the flat blade swings back up through the upper left to upright as the fist drops.
                BlockLowerVia = new()
                {
                    PoseKey.Flow(3 * Footage, Sword(0.74f, 0.5f, 0.45f, 0.2f, 0.38f, -1f, -10f, blockElbow, offHand), 1f),
                    PoseKey.Flow(6 * Footage, Sword(0.72f, 0.61f, 0.46f, 0.29f, 0.25f, -0.5f, -6f, new(0.45f, 1.3f, 0.2f), offHand), 1f),
                    PoseKey.Flow(9 * Footage, Sword(0.74f, 0.71f, 0.45f, 0.56f, -0.2f, 0.9f, -3f, lowElbow, offHand), 1f),
                    PoseKey.Flow(12 * Footage, Sword(0.76f, 0.78f, 0.45f, 0.68f, -0.3f, 0.6f, 0f, lowElbow, offHand), 1f),
                    PoseKey.Flow(14 * Footage, Sword(0.73f, 0.8f, 0.45f, 0.71f, -0.3f, 0.3f, 0f, lowElbow, offHand), 0.6f)
                },
                BlockImpact = 0.28f,
                BlockRecovery = 0.4f,
                BlockAngle = 80f,
                BlockMove = 0.6f,
                // The footage's hold: the blade level across the view at eye height, its flat to the eye with the crossguard
                // upright, the tip left of the crosshair.
                Block = Sword(0.765f, 0.46f, 0.45f, 0.29f, 0.505f, -1f, -10f, blockElbow, offHand),
                BlockHit = Sword(0.765f, 0.49f, 0.45f, 0.29f, 0.535f, -1f, -10f, blockElbow, offHand),
                BlockLowered = Sword(0.765f, 0.48f, 0.45f, 0.29f, 0.525f, -1f, -10f, blockElbow, offHand),
                BlockSocket = WeaponSocket.RightHand,
                BlockBoxCenter = new Vector3(0f, 0f, (bladeBase + bladeTip) * 0.5f),
                BlockBoxExtents = new Vector3(0.08f, 0.08f, (bladeTip - bladeBase) * 0.5f)
            };
            return sword;
        }

        /// The viking sword of Dark and Darker: carried and blocked like the arming sword, its series (three cuts) and riposte
        /// captured whole-body from the footage (FootageMocap).
        private static WeaponDefinition CreateVikingSword()
        {
            const int damage = 31;

            WeaponDefinition sword = CreateArmingSword("Viking Sword", VikingSword, 0.11f, 0.88f, 1.4f);
            FootageMocap.Apply(sword, new[] { damage, damage, damage }, Mathf.RoundToInt(damage * 1.5f), 0.7f);
            sword.Riposte.MoveMultiplier = 0.5f;
            sword.Riposte.Stagger = 0.4f;

            return sword;
        }

        private static BodyPose At(Vector3 grip, float yaw, float elevation, float torso, float pitch, Vector3 elbow, Vector3 offHand, float lean = 0f)
        {
            return Pose(grip, Quaternion.Euler(-elevation, yaw, 0f) * Vector3.forward, torso, pitch, elbow, offHand, lean);
        }

        private static BodyPose Peak(Vector3 grip, float torso, float pitch, Vector3 elbow, Vector3 offHand, float lean)
        {
            return Pose(grip, Vector3.forward, torso, pitch, elbow, offHand, lean);
        }

        // The empty hand swings free where the footage has it: half open, the thumb ahead, square to its forearm,
        // which comes from an elbow that hangs out behind the left shoulder as it turns with the torso.
        private static BodyPose Pose(Vector3 grip, Vector3 blade, float torso, float pitch, Vector3 elbow, Vector3 offHand, float lean)
        {
            const float upperArm = 0.3f;
            const float forearm = 0.4f;

            Vector3 shoulder = new Vector3(0f, 1.05f, 0f) + Quaternion.Euler(pitch, torso, 0f) * new Vector3(-0.17f, 0.42f, -0.06f);
            Vector3 reach = offHand - shoulder;
            float length = Mathf.Min(reach.magnitude, upperArm + forearm);
            float near = (upperArm * upperArm - forearm * forearm + length * length) / (2f * length);
            Vector3 bend = Vector3.ProjectOnPlane(new Vector3(-0.2f, -0.5f, -0.3f), reach).normalized;
            Vector3 offElbow = shoulder + reach.normalized * near + bend * Mathf.Sqrt(Mathf.Max(upperArm * upperArm - near * near, 0f));

            BodyPose pose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.OneHanded(grip, blade, torso, pitch), elbow);
            pose.Off = new HandPose(offHand, Vector3.ProjectOnPlane(new Vector3(0.2f, 0f, 1f), offHand - offElbow), offHand - offElbow);
            pose.OffOpen = 0.5f;
            pose.Lean = lean;

            return pose;
        }

        /// A one-handed weapon with a shield on the other arm. The swings and the riposte are the weapon's own; the shield
        /// arm keeps the shield where the shield entry carries it through a swing, turned with the torso, and at rest where
        /// it rests. The block is the shield's, the weapon hand where the shield entry has it, back to the weapon's own rest.
        private static WeaponDefinition WithShield(WeaponDefinition weapon, WeaponDefinition shield, string prefix, string shieldName)
        {
            BodyPose carry = shield.Attacks[0].MidPose;
            // Bare hands keep the right hook only: the left arm carries the shield.
            if (weapon.IsUnarmed)
                weapon.Attacks = new[] { weapon.Attacks[0] };

            List<AttackDefinition> attacks = new(weapon.Attacks);
            // Both are taken out at once, the weapon over the right shoulder and the shield over the left.
            List<PoseKey> draw = weapon.EquipVia.Count > 0 ? weapon.EquipVia : OverShoulder(weapon.Idle);
            Vector3 mirror = new(-1f, 1f, 1f);

            for (int i = 0; i < draw.Count; i++)
            {
                PoseKey key = draw[i];
                bool isRest = i == 0 || i == draw.Count - 1;
                key.Pose = Carry(key.Pose, isRest ? shield.Idle : ShieldOverShoulder(shield.Idle, Vector3.Scale(s_overShoulder[i - 1].elbow, mirror),
                    Vector3.Scale(s_overShoulder[i - 1].hand, mirror), s_overShoulder[i - 1].elevation));
                draw[i] = key;
            }

            weapon.EquipVia = draw;
            weapon.EquipShown = DrawReach;

            if (weapon.Riposte != null)
                attacks.Add(weapon.Riposte);

            foreach (AttackDefinition attack in attacks)
            {
                attack.WindupPose = Carry(attack.WindupPose, carry);
                attack.MidPose = Carry(attack.MidPose, carry);
                attack.EndPose = Carry(attack.EndPose, carry);
                CarryKeys(attack.Raise, carry);
                CarryKeys(attack.Return, carry);
            }

            weapon.Prefix = prefix;
            // At rest and in the shield's block the haft is as deep in the fist as the swings have it, or it slides on the way.
            weapon.PalmDepth = weapon.PalmDepth > 0f || weapon.IsUnarmed ? weapon.PalmDepth : SwingPalm;
            weapon.DisplayName = $"{weapon.DisplayName} & {shieldName}";
            weapon.Idle = Carry(weapon.Idle, shield.Idle);
            weapon.IdleBreath = Carry(weapon.IdleBreath, shield.Idle);
            weapon.DeflectPose = Carry(weapon.DeflectPose, shield.Idle);
            weapon.CanBlock = shield.CanBlock;
            weapon.BlockRaise = shield.BlockRaise;
            weapon.BlockImpact = shield.BlockImpact;
            weapon.BlockRecovery = shield.BlockRecovery;
            weapon.BlockAngle = shield.BlockAngle;
            weapon.BlockMove = shield.BlockMove;
            weapon.Block = shield.Block;
            weapon.BlockVia = shield.BlockVia;
            weapon.BlockLower = shield.BlockLower;
            weapon.BlockLowerVia = shield.BlockLowerVia;
            weapon.BlockHit = shield.BlockHit;
            weapon.BlockLowered = shield.BlockLowered;
            weapon.BlockSocket = shield.BlockSocket;
            weapon.BlockBoxCenter = shield.BlockBoxCenter;
            weapon.BlockBoxExtents = shield.BlockBoxExtents;

            // Let go, the weapon comes back up into its own rest once the shield is on its way down.
            for (int i = 1; i < weapon.BlockLowerVia.Count; i++)
            {
                PoseKey key = weapon.BlockLowerVia[i];
                key.Pose.Main = weapon.Idle.Main;
                key.Pose.Edge = weapon.Idle.Edge;
                key.Pose.Lean = weapon.Idle.Lean;
                weapon.BlockLowerVia[i] = key;
            }

            return weapon;
        }

        private static void CarryKeys(List<PoseKey> keys, BodyPose shield)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                PoseKey key = keys[i];
                key.Pose = Carry(key.Pose, shield);
                keys[i] = key;
            }
        }

        /// The weapon pose with the shield arm of 'shield', turned about the spine from the torso of 'shield' to its own.
        private static BodyPose Carry(BodyPose pose, BodyPose shield)
        {
            if (!pose.HasHands)
                return pose;

            Vector3 spine = new(0f, 1.05f, 0f);
            Quaternion turn = Quaternion.Euler(pose.Spine) * Quaternion.Inverse(Quaternion.Euler(shield.Spine));
            HandPose off = shield.Off;
            off.Position = spine + turn * (off.Position - spine);
            off.Forward = turn * off.Forward;
            off.Up = turn * off.Up;
            off.Elbow = off.ElbowWeight > 0f ? spine + turn * (off.Elbow - spine) : off.Elbow;
            pose.Off = off;
            pose.OffSocket = shield.OffSocket;
            pose.OffOpen = shield.OffOpen;

            return pose;
        }

        /// The écu of Dark and Darker: its rest and its block; through a swing it rides on the arm like the round shield,
        /// behind the arm and out of the view.
        /// The footage carries a mace: at rest it stands upright before the right chest with the écu low at the left, its
        /// top just in the corner of the view. The block lifts the écu in a straight line to cover the face up to the eyes,
        /// face ahead and point down, while the weapon drops out of the view by the right hip; let go, it comes down the
        /// same way, slower, sinks a little below rest and settles.
        private static WeaponDefinition CreateEcu()
        {
            Vector3 restShield = new(-0.3f, 1.33f, 0.52f);
            Vector3 restNormal = new(-0.14f, 0f, 0.99f);
            Vector3 restTop = new(-0.09f, 1f, 0f);
            Vector3 rightElbow = new(0.25f, 1.15f, 0.1f);
            Vector3 dropped = new(0.26f, 1f, 0.12f);
            Vector3 droppedBlade = new(0.1f, 0.97f, 0.12f);
            Vector3 face = new(0f, 0.09f, 1f);
            Vector3 top = new(0f, 1f, -0.09f);

            WeaponDefinition definition = BattleAnimationLibrary.CreateSwordShield();
            definition.Idle = EcuPose(new(0.12f, 1.38f, 0.42f), new(0.06f, 0.99f, 0.15f), restShield, restNormal, restTop, rightElbow);
            definition.BlockRaise = 12 * Footage;
            definition.BlockVia = new()
            {
                new(2 * Footage, EcuPose(new(0.2f, 1.25f, 0.36f), new(0.1f, 0.95f, 0.3f), new(-0.21f, 1.4f, 0.53f), face, top, rightElbow), Ease.Linear),
                new(4 * Footage, EcuPose(new(0.23f, 1.12f, 0.27f), new(0f, 0.9f, 0.43f), new(-0.15f, 1.44f, 0.53f), face, top, new(0.27f, 1.12f, 0.03f)), Ease.Linear),
                new(6 * Footage, EcuPose(dropped, droppedBlade, new(-0.07f, 1.46f, 0.53f), face, top, new(0.28f, 1.15f, 0f)), Ease.Linear)
            };
            definition.Block = EcuPose(dropped, droppedBlade, new(0.02f, 1.49f, 0.56f), face, top, new(0.28f, 1.15f, 0f));
            definition.BlockHit = EcuPose(dropped, droppedBlade, new(0.02f, 1.48f, 0.52f), new(0f, 0.2f, 1f), new(0f, 1f, -0.2f), new(0.28f, 1.15f, 0f));
            definition.BlockLowered = EcuPose(dropped, droppedBlade, new(0.02f, 1.46f, 0.54f), face, top, new(0.28f, 1.15f, 0f));
            definition.BlockLower = 30 * Footage;
            definition.BlockLowerVia = new()
            {
                new(9 * Footage, EcuPose(new(0.18f, 1.2f, 0.3f), new(-0.26f, 0.95f, 0.2f), new(-0.21f, 1.36f, 0.53f), face, top, rightElbow), Ease.Linear),
                new(14 * Footage, EcuPose(new(0.14f, 1.33f, 0.4f), new(-0.2f, 0.96f, 0.15f), new(-0.3f, 1.31f, 0.52f), restNormal, restTop, rightElbow)),
                new(20 * Footage, EcuPose(new(0.13f, 1.36f, 0.41f), new(-0.05f, 0.99f, 0.15f), new(-0.27f, 1.35f, 0.52f), restNormal, restTop, rightElbow))
            };

            return definition;
        }

        /// The off hand on the écu's grip with its board's middle at 'shield', the face toward 'normal' and its top toward
        /// 'top'. The straps set the forearm, so the elbow is where they put it.
        private static BodyPose EcuPose(Vector3 grip, Vector3 blade, Vector3 shield, Vector3 normal, Vector3 top, Vector3 elbow)
        {
            const float forearm = 0.3f;
            const float backOfHand = 0.07f;
            Quaternion board = Quaternion.LookRotation(normal, top);
            Quaternion socket = board * Quaternion.Inverse(DungeonWeaponPrefabBuilder.EcuTurn);
            Vector3 fist = shield + board * DungeonWeaponPrefabBuilder.EcuFist;
            BodyPose pose = BattleAnimationLibrary.SwordShield(grip, blade, shield, normal);
            pose = BattleAnimationLibrary.Elbows(pose, elbow, fist - socket * (Vector3.forward * backOfHand + Vector3.right * forearm));
            pose.Off.Position = fist;
            pose.Off.Forward = socket * Vector3.forward;
            pose.Off.Up = socket * Vector3.up;

            return pose;
        }

        /// The double axe of Dark and Darker. It is carried upright by the right shoulder, bits across the view, and
        /// swung in a series of three: a cut down from the right shoulder, a level cut back from the left and a chop
        /// over the head. Before each of them the axe is laid back over a shoulder, and each sets off from where the
        /// one before runs out to; a swing that is not followed up lifts the axe upright again on its way to rest.
        /// A blocked hit is answered with a chop that goes up over the head straight from the block. The off hand
        /// slides up the haft to the main one as the axe goes out to a side.
        private static WeaponDefinition CreateBattleAxe()
        {
            // Port arms: the haft across the chest, the head up past the right shoulder, the elbows hanging at the sides.
            BodyPose idle = PoseAt(new(0.05f, 1.25f, 0.3f), 70f, 50f, offHand: AxeGrip, elbow: new(0.2f, 1f, 0.05f), offElbow: new(-0.2f, 1.05f, 0.05f));
            idle.Edge = Vector3.left;
            // The haft upright on the left, the right forearm level across the chest.
            BodyPose upright = PoseAt(new(-0.25f, 1.3f, 0.3f), -30f, 85f, -25f, offHand: -0.3f, elbow: new(0.15f, 1.3f, 0.05f), offElbow: new(-0.25f, 1f, 0.05f));
            // Where a cut to the left stops: both arms straight down across to the left hip.
            BodyPose left = PoseAt(new(-0.25f, 1f, 0.4f), -90f, -10f, -45f, offHand: -0.25f, elbow: new(-0.03f, 1f, 0.3f), offElbow: new(-0.3f, 0.95f, 0f));
            BodyPose leftLow = PoseAt(new(-0.1f, 1f, 0.38f), -40f, -45f, -25f, 25f, -0.25f, new(0.05f, 1f, 0.3f), new(-0.25f, 0.95f, 0.05f));
            BodyPose right = PoseAt(new(0.28f, 1.05f, 0.28f), 120f, 0f, 45f, offHand: -0.22f, elbow: new(0.3f, 1.05f, 0.05f), offElbow: new(0.05f, 1.1f, 0.3f));

            // Each windup bunches the hands near the butt by the right ear, the right elbow out to the side below them.
            AttackDefinition cut = new AttackDefinition
            {
                Windup = 60 * Footage, Active = 9 * Footage, Recovery = 78 * Footage, Damage = 43, MoveMultiplier = 0.5f, Stagger = 0.3f, Launch = 1f,
                Raise = new()
                {
                    Via(6, PoseAt(new(0.15f, 1.35f, 0.35f), 90f, 30f, 15f, offHand: -0.35f, elbow: new(0.25f, 1.1f, 0.1f), offElbow: new(-0.1f, 1.15f, 0.25f))),
                    Via(12, PoseAt(new(0.15f, 1.4f, 0.35f), 90f, 0f, 20f, offHand: -0.35f, elbow: new(0.25f, 1.25f, 0.1f), offElbow: new(-0.05f, 1.2f, 0.3f))),
                    Via(18, PoseAt(new(0.3f, 1.55f, 0.05f), 160f, 20f, 30f, offHand: -0.15f, elbow: new(0.4f, 1.3f, 0.1f), offElbow: new(0f, 1.3f, 0.3f))),
                    Via(40, PoseAt(new(0.3f, 1.6f, 0f), 170f, 15f, 35f, offHand: -0.12f, elbow: new(0.4f, 1.3f, 0.1f), offElbow: new(0.05f, 1.3f, 0.3f)), 0.4f),
                    Via(54, PoseAt(new(0.3f, 1.62f, 0f), 170f, 25f, 38f, offHand: -0.12f, elbow: new(0.4f, 1.3f, 0.1f), offElbow: new(0.05f, 1.3f, 0.3f)), 0.5f),
                    Via(57, PoseAt(new(0.25f, 1.65f, 0.03f), 170f, 50f, 36f, offHand: -0.15f, elbow: new(0.4f, 1.38f, 0.08f), offElbow: new(0.05f, 1.35f, 0.25f)))
                },
                WindupPose = E(Axe(new(0.05f, 1.4f, 0.35f), new(0.82f, 0.52f, -0.22f), 10f, 0f, -0.25f), new(0.2f, 1.3f, 0.3f), new(-0.15f, 1.2f, 0.25f)),
                MidPose = E(Axe(new(-0.1f, 1.2f, 0.45f), Vector3.forward, -20f, 0f, -0.25f), new(0.05f, 1.1f, 0.3f), new(-0.25f, 1.05f, 0.2f)),
                EndPose = E(Axe(new(-0.22f, 1.03f, 0.42f), new(-0.8f, -0.05f, 0.6f), -40f, 8f, -0.25f), new(-0.03f, 1f, 0.3f), new(-0.3f, 0.95f, 0f)),
                Return = new()
                {
                    Via(78, left, 0.5f),
                    Via(90, PoseAt(new(-0.25f, 1.1f, 0.35f), -60f, 50f, -35f, offHand: -0.3f, elbow: new(0.05f, 1.2f, 0.3f), offElbow: new(-0.25f, 0.95f, 0.1f))),
                    Via(110, upright, 0.6f)
                }
            };
            AttackDefinition back = new AttackDefinition
            {
                Windup = 62 * Footage, Active = 9 * Footage, Recovery = 72 * Footage, Damage = 43, MoveMultiplier = 0.5f, Stagger = 0.3f, Launch = 1f,
                Raise = new()
                {
                    Via(12, PoseAt(new(-0.25f, 1.2f, 0.35f), -45f, 50f, -30f, offHand: -0.25f, elbow: new(0.1f, 1.2f, 0.3f), offElbow: new(-0.25f, 1f, 0.05f))),
                    Via(21, PoseAt(new(-0.25f, 1.35f, 0.3f), -20f, 80f, -25f, offHand: -0.25f, elbow: new(0.15f, 1.3f, 0.05f), offElbow: new(-0.25f, 1.05f, 0.05f))),
                    Via(36, PoseAt(new(-0.2f, 1.45f, 0.25f), -150f, 30f, -35f, offHand: -0.15f, elbow: new(0.35f, 1.4f, 0.15f), offElbow: new(-0.3f, 1.15f, -0.1f))),
                    Via(48, PoseAt(new(-0.05f, 1.45f, 0.3f), -120f, 0f, -40f, offHand: -0.15f, elbow: new(0.2f, 1.3f, 0.1f), offElbow: new(-0.3f, 1.25f, -0.1f)), 0.4f),
                    Via(58, PoseAt(new(-0.05f, 1.46f, 0.3f), -115f, 0f, -40f, offHand: -0.15f, elbow: new(0.2f, 1.3f, 0.1f), offElbow: new(-0.3f, 1.25f, -0.1f)), 0.5f)
                },
                WindupPose = E(Axe(new(0.05f, 1.45f, 0.45f), new(-0.99f, 0.05f, 0.08f), -15f, 0f, -0.15f), new(0.2f, 1.3f, 0.3f), new(-0.15f, 1.3f, 0.3f)),
                MidPose = E(Axe(new(0.15f, 1.45f, 0.5f), Vector3.forward, 10f, 0f, -0.15f), new(0.25f, 1.38f, 0.3f), new(-0.05f, 1.35f, 0.3f)),
                EndPose = E(Axe(new(0.3f, 1.4f, 0.32f), new(0.99f, 0.1f, 0.09f), 40f, 0f, -0.2f), new(0.35f, 1.3f, 0.3f), new(0.05f, 1.3f, 0.3f)),
                Return = new()
                {
                    Via(77, right, 0.5f),
                    Via(99, PoseAt(new(0.25f, 1.1f, 0.3f), 75f, 60f, 20f, offHand: -0.35f, elbow: new(0.25f, 1.05f, 0.05f), offElbow: new(-0.1f, 1f, 0.3f)), 0.6f)
                },
                After = cut
            };
            AttackDefinition chop = new AttackDefinition
            {
                Windup = 67 * Footage, Active = 9 * Footage, Recovery = 70 * Footage, Damage = 50, MoveMultiplier = 0.4f, Stagger = 0.45f, Launch = 1f,
                Raise = new()
                {
                    Via(4, PoseAt(new(0.3f, 1.05f, 0.25f), 110f, 20f, 35f, offHand: -0.24f, elbow: new(0.3f, 1.05f, 0.05f), offElbow: new(-0.05f, 1.05f, 0.3f)), 0.6f),
                    Via(15, PoseAt(new(0.25f, 1.2f, 0.3f), 80f, 60f, 20f, offHand: -0.3f, elbow: new(0.25f, 1.1f, 0.05f), offElbow: new(-0.05f, 1.1f, 0.3f))),
                    Via(30, PoseAt(new(0.2f, 1.55f, 0.15f), 160f, 30f, 25f, offHand: -0.15f, elbow: new(0.3f, 1.3f, 0.05f), offElbow: new(0f, 1.3f, 0.3f))),
                    Via(44, PoseAt(new(0.25f, 1.85f, 0f), 179f, 5f, 20f, offHand: -0.15f, elbow: new(0.4f, 1.5f, 0f), offElbow: new(0.05f, 1.45f, 0.3f)), 0.4f),
                    Via(60, PoseAt(new(0.25f, 1.85f, 0f), 179f, 10f, 20f, offHand: -0.15f, elbow: new(0.4f, 1.5f, 0f), offElbow: new(0.05f, 1.45f, 0.3f)), 0.5f),
                    Via(65, PoseAt(new(0.1f, 1.85f, 0.2f), 179f, 75f, 15f, offHand: -0.2f, elbow: new(0.25f, 1.55f, 0.15f), offElbow: new(0f, 1.5f, 0.35f)))
                },
                WindupPose = PoseAt(new(0.1f, 1.6f, 0.4f), 0f, 80f, 10f, offHand: -0.25f, elbow: new(0.2f, 1.4f, 0.3f), offElbow: new(-0.1f, 1.35f, 0.35f)),
                MidPose = E(Axe(new(0.05f, 1.3f, 0.5f), Vector3.forward, 0f, 0f, -0.25f), new(0.15f, 1.3f, 0.3f), new(-0.15f, 1.15f, 0.3f)),
                EndPose = PoseAt(new(0f, 1.02f, 0.38f), -30f, -50f, -20f, 25f, -0.25f, new(0.1f, 1f, 0.3f), new(-0.2f, 1f, 0.05f)),
                Return = new() { Via(88, leftLow, 0.5f), Via(112, upright, 0.6f), Via(136, idle, 0.6f) },
                After = back
            };
            // From the haft held level across the shoulders, up behind the head, then straight down the middle.
            AttackDefinition riposte = new AttackDefinition
            {
                Windup = 50 * Footage, Active = 7 * Footage, Recovery = 62 * Footage, Damage = 65, MoveMultiplier = 0.4f, Stagger = 0.45f, Launch = 1f,
                Raise = new()
                {
                    Via(10, PoseAt(new(0.3f, 1.55f, 0.2f), 90f, 10f, 10f, offHand: -0.6f, elbow: new(0.35f, 1.3f, 0.05f), offElbow: new(-0.35f, 1.15f, 0.05f)), 0.8f),
                    Via(18, PoseAt(new(0.28f, 1.7f, 0.05f), 120f, 30f, 10f, offHand: -0.5f, elbow: new(0.35f, 1.38f, 0.05f), offElbow: new(-0.3f, 1.3f, 0.05f))),
                    Via(30, PoseAt(new(0.2f, 1.8f, -0.05f), 160f, 30f, 15f, offHand: -0.3f, elbow: new(0.4f, 1.6f, -0.05f), offElbow: new(-0.35f, 1.55f, -0.1f)), 0.4f),
                    Via(44, PoseAt(new(0.2f, 1.8f, -0.05f), 160f, 30f, 15f, offHand: -0.3f, elbow: new(0.4f, 1.6f, -0.05f), offElbow: new(-0.35f, 1.55f, -0.1f)), 0.5f),
                    Via(48, PoseAt(new(0.05f, 1.9f, 0.15f), 0f, 89f, 0f, offHand: -0.25f, elbow: new(0.4f, 1.65f, 0.05f), offElbow: new(-0.15f, 1.4f, 0.3f)))
                },
                WindupPose = PoseAt(new(0.03f, 1.7f, 0.35f), 0f, 60f, offHand: -0.25f, elbow: new(0.2f, 1.3f, 0.3f), offElbow: new(-0.15f, 1.3f, 0.3f)),
                MidPose = E(Axe(new(0f, 1.4f, 0.5f), Vector3.forward, 0f, 0f, -0.25f), new(0.2f, 1.3f, 0.3f), new(-0.15f, 1.25f, 0.3f)),
                EndPose = PoseAt(new(0f, 1.05f, 0.42f), 0f, -45f, 0f, 28f, -0.25f, new(0.15f, 1.1f, 0.3f), new(-0.15f, 1.05f, 0.3f)),
                Return = new()
                {
                    Via(64, PoseAt(new(0f, 1f, 0.36f), 0f, -60f, 0f, 30f, -0.25f, new(0.1f, 1f, 0.3f), new(-0.15f, 0.95f, 0.3f)), 0.5f),
                    Via(80, PoseAt(new(-0.15f, 0.95f, 0.38f), -45f, -30f, -20f, 20f, -0.25f, new(0.1f, 1f, 0.3f), new(-0.25f, 0.95f, 0.05f)), 0.6f),
                    Via(95, upright, 0.6f)
                }
            };
            foreach (AttackDefinition attack in new[] { cut, back, chop, riposte })
            {
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;
            }

            return new WeaponDefinition
            {
                Prefix = BattleAxe,
                DisplayName = "Battle Axe",
                Kind = WeaponKind.TwoHanded,
                Reach = 1.65f,
                DeflectDuration = 0.9f,
                BladeBase = 0.66f,
                BladeTip = 0.94f,
                Strike = AxeHead,
                Idle = idle,
                Attacks = new[] { cut, back, chop },
                Riposte = riposte,
                CanBlock = true,
                BlockRaise = 0.25f,
                BlockImpact = 0.3f,
                BlockRecovery = 0.45f,
                BlockAngle = 80f,
                BlockMove = 0.5f,
                // The haft held level across the shoulders, hands wide, the head to the right: where the riposte sets off.
                Block = PoseAt(new(0.3f, 1.55f, 0.25f), 90f, 10f, 10f, offHand: -0.6f, elbow: new(0.35f, 1.3f, 0.05f), offElbow: new(-0.35f, 1.15f, 0.05f)),
                BlockHit = PoseAt(new(0.28f, 1.5f, 0.2f), 90f, 10f, 10f, -5f, -0.6f, new(0.35f, 1.27f, 0.03f), new(-0.35f, 1.12f, 0.03f)),
                BlockLowered = PoseAt(new(0.28f, 1.45f, 0.22f), 90f, 8f, 10f, offHand: -0.6f, elbow: new(0.35f, 1.25f, 0.03f), offElbow: new(-0.35f, 1.1f, 0.03f)),
                DeflectPose = Axe(new(0.24f, 1.62f, 0.22f), new(0.35f, 0.9f, 0.1f), 15f, -8f),
                BlockSocket = WeaponSocket.RightHand,
                BlockBoxCenter = new Vector3(0f, 0f, 0.25f),
                BlockBoxExtents = new Vector3(0.08f, 0.08f, 0.7f)
            };
        }

        /// A point of the footage in metres: centimetres to the right of the body line, height, centimetres ahead of the body.
        private static Vector3 Cm(float side, float height, float depth)
        {
            return new Vector3(side * 0.01f, height, 0.1f + depth * 0.01f);
        }

        /// A pose a swing passes at a frame of the footage.
        private static PoseKey Via(float frame, BodyPose pose, float slope = 1f)
        {
            return PoseKey.Flow(frame * Footage, pose, slope);
        }

        private static BodyPose E(BodyPose pose, Vector3 elbow, Vector3 offElbow)
        {
            return BattleAnimationLibrary.Elbows(pose, elbow, offElbow);
        }

        private static BodyPose Axe(Vector3 grip, Vector3 blade, float yaw = 0f, float pitch = 0f, float offHand = AxeGrip)
        {
            return BattleAnimationLibrary.TwoHanded(grip, blade, offHand, yaw, pitch);
        }

        private static WeaponDefinition CreateStaff()
        {
            // Held upright before the right shoulder, a third of the way down from the head, as the footage has it
            // (magic_stuff_*.mp4): the fist at the bottom edge of the view, the head above the crosshair's height right of it.
            // Only the block and the riposte take it in both hands.
            BodyPose idle = PoseAt(new(0.16f, 1.43f, 0.475f), 0f, 85f, elbow: new(0.28f, 1.2f, 0.25f));
            // The round haft slides obliquely in the fist where it points along the forearm.
            BodyPose Leaned(BodyPose pose, float lean)
            {
                pose.Lean = lean;

                return pose;
            }

            // Both fists shut on the haft in the block: the closed fist of every grip stays wider than the staff's.
            BodyPose Clenched(BodyPose pose)
            {
                pose.MainOpen = StaffClench;
                pose.OffOpen = StaffClench;

                return pose;
            }

            // Across the view just under the crosshair, the head out past its right edge and a little up, the right forearm
            // upright under its fist.
            BodyPose parry = Clenched(PoseAt(new(0.245f, 1.715f, 0.415f), 90f, 11.5f, offHand: StaffBlockHands, elbow: new(0.23f, 1.34f, 0.25f), offElbow: new(-0.34f, 1.34f, 0.19f)));
            // A spell gathers with the staff tipped forward and to the left, its head low before the chest, the left hand
            // clawed beside the head with the palm to it.
            Vector3 clawThumb = new(0.1f, 0.7f, -0.6f);
            Vector3 clawFingers = new(0.3f, 0.6f, 0.7f);
            BodyPose charged = Casting(Leaned(PoseAt(new(0.22f, 1.3f, 0.42f), -22f, 32f, elbow: new(0.3f, 1.14f, 0.12f)), StaffLean), new(-0.1f, 1.52f, 0.6f), clawThumb, clawFingers, 0.6f);
            // The cast: the head still on the target as the spell leaves it.
            BodyPose thrown = Leaned(PoseAt(new(0.24f, 1.36f, 0.56f), -17f, 22f, 6f, elbow: new(0.3f, 1.2f, 0.3f)), StaffLean);

            AttackDefinition backhand = new AttackDefinition
            {
                Windup = 34 * Footage, Active = 7 * Footage, Recovery = 55 * Footage, Damage = 29, MoveMultiplier = 0.5f, Stagger = 0.25f, Launch = 1f,
                Raise = new()
                {
                    Via(8, PoseAt(new(0.02f, 1.32f, 0.3f), -40f, 72f, -10f, elbow: new(0.15f, 1.1f, 0.1f))),
                    Via(13, PoseAt(new(-0.04f, 1.47f, 0.33f), -60f, 65f, -20f, elbow: new(0.12f, 1.35f, 0.2f))),
                    Via(26, Leaned(PoseAt(new(-0.25f, 1.6f, 0.1f), -160f, 60f, -35f, elbow: new(0f, 1.4f, 0.25f)), StaffLean), 0.4f),
                    Via(32, Leaned(PoseAt(new(-0.25f, 1.62f, 0.08f), -160f, 62f, -35f, elbow: new(0f, 1.42f, 0.25f)), StaffLean), 0.5f)
                },
                WindupPose = Leaned(PoseAt(new(-0.1f, 1.55f, 0.22f), -110f, 58f, -25f, elbow: new(0.05f, 1.3f, 0.25f)), StaffLean * 0.5f),
                MidPose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.OneHanded(new(0.1f, 1.44f, 0.6f), Vector3.forward, 10f), new(0.15f, 1.45f, 0.3f)),
                EndPose = Leaned(PoseAt(new(0.38f, 1.42f, 0.52f), -10f, 15f, 15f, elbow: new(0.35f, 1.45f, 0.25f)), StaffLean),
                Return = new()
                {
                    Via(44, Leaned(PoseAt(new(0.4f, 1.43f, 0.52f), 0f, 10f, 15f, elbow: new(0.35f, 1.45f, 0.25f)), StaffLean), 0.5f), Via(70, Leaned(PoseAt(new(0.4f, 1.43f, 0.5f), 0f, 12f, 10f, elbow: new(0.35f, 1.45f, 0.25f)), StaffLean), 0.5f),
                    Via(80, PoseAt(new(0.38f, 1.3f, 0.48f), 0f, 20f, 8f, elbow: new(0.28f, 1.1f, 0.1f))), Via(88, PoseAt(new(0.36f, 1.24f, 0.42f), 0f, 55f, 5f, elbow: new(0.24f, 1.03f, 0.06f)))
                }
            };
            AttackDefinition chop = new AttackDefinition
            {
                Windup = 55 * Footage, Active = 9 * Footage, Recovery = 58 * Footage, Damage = 32, MoveMultiplier = 0.5f, Stagger = 0.25f, Launch = 1f,
                Raise = new()
                {
                    // The hand rises in front of the right side of the crown with the head hanging forward-left, then the
                    // head swings up and over to lie behind the head.
                    Via(8, Leaned(PoseAt(new(0.33f, 1.56f, 0.42f), -10f, 0f, 5f, elbow: new(0.3f, 1.38f, 0.2f)), StaffLean)),
                    Via(14, Leaned(PoseAt(new(0.27f, 1.7f, 0.36f), -25f, -8f, elbow: new(0.3f, 1.42f, 0.2f)), StaffLean)),
                    Via(20, PoseAt(new(0.24f, 1.78f, 0.37f), -40f, -12f, elbow: new(0.32f, 1.45f, 0.18f))),
                    Via(28, PoseAt(new(0.23f, 1.79f, 0.37f), -46f, -15f, elbow: new(0.32f, 1.45f, 0.18f)), 0.4f),
                    Via(41, PoseAt(new(0.14f, 1.88f, 0.24f), -55f, 0f, elbow: new(0.42f, 1.6f, 0.15f))),
                    Via(46, PoseAt(new(0.1f, 1.88f, 0f), -70f, 10f, elbow: new(0.45f, 1.68f, 0.2f)), 0.4f),
                    Via(49, PoseAt(new(0.12f, 1.88f, 0.02f), -68f, 8f, elbow: new(0.45f, 1.68f, 0.2f)), 0.5f),
                    Via(52.5f, PoseAt(new(0.2f, 1.98f, 0.12f), -75f, 30f, elbow: new(0.42f, 1.65f, 0.2f))), Via(54, PoseAt(new(0.2f, 1.85f, 0.25f), -50f, 70f, elbow: new(0.3f, 1.75f, 0.1f)))
                },
                WindupPose = PoseAt(new(0.22f, 1.7f, 0.4f), 0f, 80f, elbow: new(0.25f, 1.78f, 0.05f)),
                MidPose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.OneHanded(new(0.12f, 1.44f, 0.5f), Vector3.forward), new(0.15f, 1.32f, 0.25f)),
                EndPose = Leaned(PoseAt(new(0f, 1.38f, 0.53f), -10f, 20f, elbow: new(0.1f, 1.25f, 0.25f)), StaffLean),
                Return = new()
                {
                    Via(68, Leaned(PoseAt(new(0f, 1.37f, 0.53f), -12f, 18f, elbow: new(0.1f, 1.24f, 0.25f)), StaffLean), 0.5f), Via(92, Leaned(PoseAt(new(0.02f, 1.28f, 0.52f), -15f, 5f, elbow: new(0.1f, 1.15f, 0.25f)), StaffLean), 0.5f),
                    Via(108, PoseAt(new(0.25f, 1.2f, 0.38f), 0f, 60f, elbow: new(0.15f, 1f, 0.05f)))
                },
                After = backhand
            };
            // The butt sweeps from the left through the crosshair to the right, driven by the torso turning to the right.
            AttackDefinition riposte = new AttackDefinition
            {
                Windup = 22 * Footage, Active = 12 * Footage, Recovery = 47 * Footage, Damage = 44, MoveMultiplier = 0.4f, Stagger = 0.4f, Launch = 1f,
                Strike = StaffButt,
                Raise = new()
                {
                    Via(8, PoseAt(new(0.22f, 1.42f, 0.38f), 80f, 15f, -10f, offHand: StaffHands, elbow: new(0.25f, 1.2f, 0.05f), offElbow: new(-0.2f, 1.1f, 0.05f))),
                    Via(16, PoseAt(new(0.2f, 1.55f, 0.38f), 90f, 0f, -20f, offHand: StaffHands, elbow: new(0.25f, 1.25f, 0.05f), offElbow: new(-0.2f, 1.25f, 0.05f)), 0.4f)
                },
                WindupPose = PoseAt(new(0.18f, 1.48f, 0.38f), 100f, -5f, -5f, offHand: StaffHands, elbow: new(0.25f, 1.05f, 0f), offElbow: new(-0.15f, 1.1f, 0.1f)),
                MidPose = BattleAnimationLibrary.Elbows(BattleAnimationLibrary.TwoHanded(new(0.12f, 1.05f, 0.15f), Vector3.back, StaffHands, 50f), new(0.25f, 1f, -0.1f), new(-0.1f, 1.05f, 0.25f)),
                EndPose = PoseAt(new(0.1f, 0.98f, -0.04f), -155f, -10f, 70f, offHand: StaffReach, elbow: new(0.15f, 1f, -0.2f), offElbow: new(-0.08f, 1.05f, 0.15f)),
                Return = new()
                {
                    Via(38, PoseAt(new(0.1f, 0.98f, -0.05f), -165f, -5f, 75f, offHand: StaffReach, elbow: new(0.15f, 1f, -0.22f), offElbow: new(-0.08f, 1.05f, 0.15f)), 0.5f),
                    Via(44, PoseAt(new(0.1f, 0.98f, -0.05f), -170f, -5f, 70f, offHand: StaffReach, elbow: new(0.15f, 1f, -0.22f), offElbow: new(-0.08f, 1.05f, 0.15f)), 0.5f),
                    Via(52, PoseAt(new(0.12f, 1.1f, 0.25f), 150f, 30f, 45f, elbow: new(0.25f, 1f, 0.05f))),
                    Via(64, PoseAt(new(0.18f, 1.15f, 0.33f), 160f, 50f, 30f, elbow: new(0.22f, 1.02f, 0.05f))), Via(72, PoseAt(new(0.25f, 1.2f, 0.38f), 20f, 75f, 10f, elbow: new(0.22f, 1.02f, 0.05f)))
                }
            };
            foreach (AttackDefinition attack in new[] { backhand, chop, riposte })
            {
                attack.ComboStart = attack.Windup + attack.Active * 0.5f;
                attack.ComboEnd = attack.Windup + attack.Active + attack.Recovery * 0.65f;
            }

            return new WeaponDefinition
            {
                Prefix = Staff,
                DisplayName = "Magic Staff",
                Kind = WeaponKind.TwoHanded,
                IsRound = true,
                // The haft in the middle of the fist, the fingers closed round it: at the fingertips they hung off it as hooks,
                // at 0.08 the fist stood wider than the haft.
                PalmDepth = 0.095f,
                Reach = 1.3f,
                DeflectDuration = 0.8f,
                BladeBase = StaffButtEnd,
                BladeTip = 0.4f,
                Strike = 0.3f,
                Idle = idle,
                IdleSway = 2.5f,
                Attacks = new[] { backhand, chop },
                Riposte = riposte,
                // The staff tips forward as the right hand sinks, then the left hand comes up beside its head.
                CastVia = new()
                {
                    new(0f, idle),
                    new(7 * Frame, PoseAt(new(0.19f, 1.4f, 0.45f), -18f, 62f, elbow: new(0.28f, 1.18f, 0.22f))),
                    new(15 * Frame, Casting(Leaned(PoseAt(new(0.21f, 1.34f, 0.43f), -22f, 47f, elbow: new(0.29f, 1.14f, 0.16f)), StaffLean * 0.6f), new(-0.2f, 1.25f, 0.4f), clawThumb, clawFingers, 0.3f)),
                    new(32 * Frame, charged, Ease.Out)
                },
                // The staff is raised, laid back over the right shoulder, the butt forward, and whipped down onto the target;
                // the spell leaves its head as the head comes to rest there (CastEmit), then the staff goes back upright.
                CastReleaseVia = new()
                {
                    new(0f, charged),
                    new(5 * Frame, Casting(PoseAt(new(0.26f, 1.45f, 0.47f), -60f, 72f, elbow: new(0.32f, 1.22f, 0.22f)), new(-0.15f, 1.3f, 0.45f), clawThumb, clawFingers, 0.4f), Ease.Out),
                    PoseKey.Flow(9 * Frame, PoseAt(new(0.23f, 1.64f, 0.315f), 0f, 100f, 8f, elbow: new(0.4f, 1.4f, 0.2f)), 1f),
                    new(17 * Frame, PoseAt(new(0.3f, 1.68f, 0.04f), -167f, 23f, 18f, elbow: new(0.34f, 1.28f, 0.02f)), Ease.Out),
                    PoseKey.Flow(23 * Frame, PoseAt(new(0.17f, 1.67f, 0.365f), 0f, 88f, 8f, elbow: new(0.38f, 1.42f, 0.2f)), 1.3f),
                    PoseKey.Flow(27 * Frame, Leaned(PoseAt(new(0.24f, 1.5f, 0.55f), -20f, 40f, 6f, elbow: new(0.32f, 1.3f, 0.3f)), StaffLean * 0.6f), 1f),
                    new(33 * Frame, thrown, Ease.Out),
                    new(40 * Frame, thrown),
                    new(60 * Frame, PoseAt(new(0.18f, 1.4f, 0.5f), -8f, 70f, elbow: new(0.28f, 1.18f, 0.25f))),
                    new(72 * Frame, idle, Ease.Out)
                },
                CastEmit = 35 * Frame,
                CastTip = DungeonWeaponPrefabBuilder.StaffCrystal,
                CanBlock = true,
                BlockRaise = 0.25f,
                // The head swings off to the right as the fist rises, the left hand coming up under the haft from the left;
                // let go, the left hand drops off and the head swings back up.
                BlockVia = new()
                {
                    PoseKey.Flow(0.1f, PoseAt(new(0.155f, 1.59f, 0.445f), 90f, 59f, elbow: new(0.3f, 1.32f, 0.25f)), 1f),
                    PoseKey.Flow(0.2f, Clenched(PoseAt(new(0.24f, 1.71f, 0.415f), 90f, 25f, offHand: StaffBlockHands, elbow: new(0.3f, 1.44f, 0.27f), offElbow: new(-0.33f, 1.25f, 0.2f))), 0.7f)
                },
                BlockLower = 20 * Footage,
                BlockLowerVia = new()
                {
                    PoseKey.Flow(6 * Footage, Clenched(PoseAt(new(0.23f, 1.7f, 0.42f), 90f, 26f, offHand: StaffBlockHands, elbow: new(0.3f, 1.44f, 0.27f), offElbow: new(-0.33f, 1.25f, 0.2f))), 1f),
                    PoseKey.Flow(14 * Footage, PoseAt(new(0.2f, 1.57f, 0.455f), 90f, 55f, elbow: new(0.3f, 1.32f, 0.25f)), 1f)
                },
                BlockImpact = 0.3f,
                BlockRecovery = 0.45f,
                BlockAngle = 80f,
                BlockMove = 0.5f,
                // The parry hold the riposte sets off from: across the chest, head up to the right.
                Block = parry,
                BlockHit = Clenched(PoseAt(new(0.235f, 1.685f, 0.365f), 90f, 13.5f, pitch: -5f, offHand: StaffBlockHands, elbow: new(0.22f, 1.31f, 0.2f), offElbow: new(-0.34f, 1.31f, 0.14f))),
                BlockLowered = Clenched(PoseAt(new(0.245f, 1.645f, 0.415f), 90f, 6.5f, offHand: StaffBlockHands, elbow: new(0.23f, 1.27f, 0.25f), offElbow: new(-0.34f, 1.27f, 0.19f))),
                DeflectPose = PoseAt(new(0.3f, 1.55f, 0.15f), 20f, 75f, 15f, -8f),
                BlockSocket = WeaponSocket.RightHand,
                BlockBoxCenter = new Vector3(0f, 0f, (StaffButtEnd + 0.4f) * 0.5f),
                BlockBoxExtents = new Vector3(0.05f, 0.05f, (0.4f - StaffButtEnd) * 0.5f)
            };
        }

        /// The weapon's head direction as yaw (+ to the right) and elevation in degrees; no off hand keeps it one-handed.
        private static BodyPose PoseAt(Vector3 grip, float yaw, float elevation, float torso = 0f, float pitch = 0f, float offHand = 0f,
            Vector3 elbow = default, Vector3 offElbow = default)
        {
            Vector3 blade = Quaternion.Euler(-elevation, yaw, 0f) * Vector3.forward;
            BodyPose pose = offHand == 0f
                ? BattleAnimationLibrary.OneHanded(grip, blade, torso, pitch)
                : BattleAnimationLibrary.TwoHanded(grip, blade, offHand, torso, pitch);

            return BattleAnimationLibrary.Elbows(pose, elbow, offElbow);
        }

        /// The recurve bow of D:\recurvebow_*.mp4, first person (Docs/Tasks/BowAnimations.md). Carried low in the left fist, the upper
        /// limb leaning right up through the view, the right hand off it. Taken up from the hip on the quiver side and swung up into
        /// the idle; blocked flat across the chest, the right fist round the upper limb by the tip. A draw lowers and flattens the bow
        /// to nock, then pulls it up canted to the anchor; a shot keeps the bow still a moment and lowers it back to the idle.
        private static WeaponDefinition CreateBow()
        {
            float draw = BattleAnimationLibrary.FullDrawTime / 56f;
            float release = BattleAnimationLibrary.ReloadTime / 44f;
            Vector3 rest = new(0.2f, 1.05f, 0.15f);
            Vector3 anchor = new(0.2f, 1.37f, -0.12f);
            Vector3 low = new(-0.35f, 1.25f, 0.25f);
            Vector3 drawElbow = new(0.32f, 1.55f, -0.15f);
            Vector3 bowElbow = new(-0.3f, 1.45f, 0.3f);
            Vector3 pullElbow = new(-0.34f, 1.4f, 0.28f);
            Vector3 blockElbow = new(0.42f, 1.66f, 0.25f);
            Vector3 blockOffElbow = new(-0.38f, 1.35f, 0.28f);
            Vector3 quiverElbow = new(0.42f, 1.35f, 0.2f);
            Vector3 reachElbow = new(0.4f, 1.5f, 0.2f);
            Vector3 hipElbow = new(-0.42f, 1.25f, 0.05f);
            BodyPose idle = BowPose(OnScreen(0.468f, 0.869f, 0.396f), 43.5f, 15f, rest, default, low);
            // Full draw as DaD shows it: the fist under the crosshair, the arrow from below right of the eye, its head just past the stave.
            BodyPose drawn = BowPose(OnScreen(0.491f, 0.618f, 0.46f), 42f, 0f, anchor, new(0.3f, 1.6f, -0.4f), bowElbow);
            BodyPose loosed = BowPose(OnScreen(0.486f, 0.628f, 0.46f), 39f, 0f, new(0.24f, 1.36f, -0.16f), default, bowElbow, open: 0.8f);

            WeaponDefinition definition = BattleAnimationLibrary.CreateBow();
            definition.Idle = idle;
            definition.EquipShown = Footage;
            definition.EquipVia = new()
            {
                new(0f, BowPose(new(0.05f, 1f, 0.35f), 70f, 30f, rest, default, low)),
                PoseKey.Flow(2 * Footage, BowPose(OnScreen(0.45f, 1.19f, 0.42f), 55f, 15f, rest, default, low), 1f),
                PoseKey.Flow(8 * Footage, BowPose(OnScreen(0.31f, 1.19f, 0.366f), 54f, 15f, rest, default, low), 1f),
                PoseKey.Flow(12 * Footage, BowPose(OnScreen(0.464f, 0.956f, 0.417f), 51f, 15f, rest, default, low), 1f),
                PoseKey.Flow(16 * Footage, BowPose(OnScreen(0.47f, 0.871f, 0.417f), 48f, 15f, rest, default, low), 0.8f),
                PoseKey.Flow(22 * Footage, BowPose(OnScreen(0.465f, 0.837f, 0.418f), 51f, 15f, rest, default, low), 0.5f),
                new(32 * Footage, idle)
            };
            definition.CanBlock = true;
            definition.BlockRaise = 20 * Footage;
            definition.BlockLower = 26 * Footage;
            definition.BlockImpact = 0.3f;
            definition.BlockRecovery = 0.4f;
            definition.BlockAngle = 70f;
            definition.BlockMove = 0.5f;
            definition.Block = BowPose(OnScreen(0.255f, 0.669f, 0.32f), 61f, 14f, default, blockElbow, blockOffElbow, 0.5f);
            definition.BlockHit = BowPose(OnScreen(0.255f, 0.69f, 0.3f), 61f, 14f, default, blockElbow, blockOffElbow, 0.5f);
            definition.BlockLowered = BowPose(OnScreen(0.26f, 0.7f, 0.31f), 61f, 14f, default, blockElbow, blockOffElbow, 0.5f);
            // The bow pivots round the left fist, which dips and goes left-up, before the right hand closes on the limb.
            definition.BlockVia = new()
            {
                PoseKey.Flow(6 * Footage, BowPose(OnScreen(0.422f, 0.863f, 0.322f), 42f, 18f, new(0.32f, 1.35f, 0.25f), default, pullElbow), 1f),
                PoseKey.Flow(12 * Footage, BowPose(OnScreen(0.279f, 0.751f, 0.314f), 60f, 14f, default, blockElbow, blockOffElbow, 0.5f), 1f)
            };
            definition.BlockLowerVia = new()
            {
                PoseKey.Flow(4 * Footage, BowPose(OnScreen(0.353f, 0.766f, 0.292f), 48f, 17.5f, new(0.3f, 1.62f, 0.4f), default, bowElbow, open: 0.8f), 1f),
                PoseKey.Flow(10 * Footage, BowPose(OnScreen(0.459f, 0.861f, 0.43f), 24.5f, 15f, rest, default, low), 1f),
                PoseKey.Flow(18 * Footage, BowPose(OnScreen(0.447f, 0.866f, 0.377f), 45f, 16f, rest, default, low), 0.5f)
            };
            definition.BlockSocket = WeaponSocket.LeftHand;
            definition.BlockBoxCenter = new Vector3(0f, -0.05f, 0.2f);
            definition.BlockBoxExtents = new Vector3(0.15f, 0.15f, 0.5f);
            definition.DrawPose = drawn;
            definition.ReleasePose = loosed;
            definition.DrawVia = new()
            {
                PoseKey.Flow(6 * draw, BowPose(OnScreen(0.47f, 1f, 0.36f), 62f, 15f, new(0.2f, 1.35f, 0.3f), default, low), 1f),
                PoseKey.Flow(12 * draw, BowPose(OnScreen(0.45f, 1.1f, 0.36f), 72f, 12f, OnScreen(0.64f, 0.41f, 0.3f), default, low), 1f),
                PoseKey.Flow(20 * draw, BowPose(OnScreen(0.51f, 0.81f, 0.38f), 65f, 15f, OnScreen(0.59f, 0.58f, 0.3f), default, new(-0.33f, 1.36f, 0.28f)), 1f),
                PoseKey.Flow(30 * draw, BowPose(OnScreen(0.49f, 0.69f, 0.38f), 60f, 8f, new(0.14f, 1.5f, 0.28f), drawElbow, pullElbow), 1f),
                PoseKey.Flow(40 * draw, BowPose(OnScreen(0.51f, 0.65f, 0.42f), 48f, 3f, new(0.09f, 1.5f, 0.15f), drawElbow, pullElbow), 0.8f)
            };
            definition.ReleaseVia = new()
            {
                new(0f, drawn),
                new(4 * release, loosed, Ease.Out),
                new(10 * release, loosed),
                PoseKey.Flow(14 * release, BowPose(OnScreen(0.5f, 0.6f, 0.381f), 48f, 15f, rest, default, low), 1f),
                PoseKey.Flow(28 * release, BowPose(OnScreen(0.507f, 0.778f, 0.45f), 36f, 15f, rest, default, low), 0.6f),
                new(44 * release, idle)
            };
            // D:\bow_reload.mp4 from frame 26: the bow drops low and upright, the right hand reaches over the shoulder into the back
            // quiver, pulls a fistful of arrows out past the right of the view and lowers them down to the hip; the bow swings back up.
            BodyPose Lowered(Vector3 right, Vector3 elbow = default) => BowPose(new(-0.46f, 1.11f, 0.35f), 36f, 30f, right, elbow, hipElbow);
            // The raised fist points back at the quiver, square to the upright forearm.
            BodyPose Reach(BodyPose pose)
            {
                pose.Main.Forward = new Vector3(0f, 0.3f, -1f);

                return pose;
            }

            // The footage played 1.3 times slower: its restock read too quick in play.
            float restock = Footage * 1.3f;

            definition.QuiverSize = 10;
            definition.ReloadVia = new()
            {
                new(0f, idle),
                PoseKey.Flow(4 * restock, BowPose(OnScreen(0.44f, 0.93f, 0.4f), 38f, 15f, rest, default, low), 1f),
                PoseKey.Flow(10 * restock, BowPose(new(-0.45f, 1.17f, 0.35f), 36f, 25f, new(0.32f, 1.45f, 0.2f), default, hipElbow), 1f),
                PoseKey.Flow(18 * restock, BowPose(new(-0.48f, 1.12f, 0.35f), 38f, 32f, new(0.33f, 1.5f, 0.38f), quiverElbow, hipElbow), 1f),
                PoseKey.Flow(24 * restock, Reach(Lowered(new(0.26f, 1.78f, 0.05f), reachElbow)), 1f),
                PoseKey.Flow(27 * restock, Lowered(OnScreen(0.7f, 0.3f, 0.25f), new(0.32f, 1.52f, 0.4f)), 1f),
                PoseKey.Flow(32 * restock, Lowered(OnScreen(0.72f, 0.65f, 0.3f), quiverElbow), 1f),
                PoseKey.Flow(36 * restock, Lowered(OnScreen(0.72f, 0.95f, 0.3f), quiverElbow), 0.6f),
                PoseKey.Flow(60 * restock, Lowered(new(0.25f, 1.05f, 0.2f)), 0.6f),
                PoseKey.Flow(100 * restock, Lowered(rest), 0.5f),
                PoseKey.Flow(128 * restock, Lowered(rest), 0.5f),
                PoseKey.Flow(148 * restock, BowPose(OnScreen(0.38f, 0.95f, 0.4f), 40f, 15f, rest, default, low), 1f),
                new(159 * restock, idle)
            };

            return definition;
        }

        /// A bow pose: the left fist on the grip, the stave leaned ahead by lean and rolled by roll, + the top to the right, the
        /// string toward the eye. The right hand at the given point, or with hold > 0 round the upper limb at that length from the
        /// grip, the bow then lying with its string down.
        private static BodyPose BowPose(Vector3 grip, float roll, float lean, Vector3 right, Vector3 elbow = default, Vector3 offElbow = default,
            float hold = 0f, float open = 0.3f)
        {
            Vector3 stave = Quaternion.AngleAxis(-roll, Vector3.forward) * Quaternion.AngleAxis(lean, Vector3.right) * Vector3.up;
            Vector3 face = hold > 0f ? new Vector3(0f, 0.6f, 1f) : Vector3.forward;
            BodyPose pose = BattleAnimationLibrary.Bow(grip, stave, Vector3.ProjectOnPlane(face, stave).normalized, hold > 0f ? grip + stave * hold : right);

            if (hold > 0f)
                pose.Main.Forward = -stave;

            pose.MainOpen = hold > 0f ? 0f : open;

            return BattleAnimationLibrary.Elbows(pose, elbow, offElbow);
        }

        /// The crossbow of D:\crossbow_*.mp4, first person. Carried level low in the right hand, the prod across the bottom of
        /// the view and the left hand off it: that carry is the skeleton's now, the player's is shouldered (Shoulder).
        /// Taken up from the lower right rolled over and levelled down into the idle;
        /// blocked with the prod stood on end at the left of the view, the left hand on the fore-stock. A shot kicks it back
        /// a little; the reload tips the muzzle down, the left hand draws the string from the prod back to the nut and lays
        /// a bolt in the groove. In the footage the right hand cocks it, here it keeps the grip the weapon hangs on.
        private static WeaponDefinition CreateCrossbow(string prefix = Crossbow, string displayName = "Crossbow", float drop = 0f)
        {
            Vector3 down = Vector3.down * drop;
            BodyPose P(Vector3 grip, float yaw, float elevation, float roll, float offHand = 0f, Vector3 elbow = default, Vector3 offElbow = default) =>
                CrossbowPose(grip + down, yaw, elevation, roll, offHand, elbow == default ? default : elbow + down, offElbow == default ? default : offElbow + down);
            float reload = 1.8f / 139f;
            BodyPose idle = P(new(0.07f, 1.42f, 0.33f), -2f, 2f, 0f);
            Vector3 rightElbow = new(0.25f, 1.25f, 0.1f);
            Vector3 leftElbow = new(-0.2f, 1.25f, 0.3f);
            BodyPose Cocking(float along) => P(new(0.04f, 1.52f, 0.25f), -8f, -20f, 12f, along, rightElbow, leftElbow);

            WeaponDefinition definition = BattleAnimationLibrary.CreateBow();
            definition.Prefix = prefix;
            definition.DisplayName = displayName;
            definition.Idle = idle;
            definition.DrawPose = idle;
            definition.ReleasePose = idle;
            definition.EquipShown = 10 * Footage;
            definition.EquipVia = new()
            {
                new(0f, P(new(0.25f, 1.05f, 0.2f), -10f, -25f, 40f)),
                PoseKey.Flow(10 * Footage, P(new(0.28f, 1.18f, 0.22f), -10f, 15f, 65f), 1f),
                PoseKey.Flow(22 * Footage, P(new(0.22f, 1.42f, 0.3f), -10f, 35f, 65f), 1f),
                PoseKey.Flow(30 * Footage, P(new(0.14f, 1.45f, 0.33f), -5f, 15f, 40f), 1f),
                PoseKey.Flow(40 * Footage, P(new(0.09f, 1.44f, 0.33f), -3f, 4f, 12f), 0.8f),
                PoseKey.Flow(48 * Footage, P(new(0.07f, 1.42f, 0.33f), -2f, 1f, 3f), 0.6f),
                new(59 * Footage, idle)
            };
            definition.CanBlock = true;
            definition.BlockRaise = 18 * Footage;
            definition.BlockLower = 18 * Footage;
            definition.BlockImpact = 0.3f;
            definition.BlockRecovery = 0.4f;
            definition.BlockAngle = 70f;
            definition.BlockMove = 0.5f;
            definition.Block = P(new(0.15f, 1.52f, 0.37f), -78f, 22f, -90f, 0.42f, default, new(-0.25f, 1.45f, 0.35f));
            definition.BlockHit = P(new(0.15f, 1.48f, 0.33f), -78f, 20f, -90f, 0.42f, default, new(-0.25f, 1.42f, 0.32f));
            definition.BlockLowered = P(new(0.15f, 1.45f, 0.35f), -78f, 18f, -90f, 0.42f, default, new(-0.25f, 1.4f, 0.33f));
            // On the way up the left hand turns its knuckles from the floor to the front before it closes on the stock.
            BodyPose rising = P(new(0.11f, 1.47f, 0.36f), -40f, 12f, -45f, 0.3f, default, new(-0.25f, 1.3f, 0.3f));
            rising.Off.Up = Vector3.ProjectOnPlane(new Vector3(0f, 0.3f, 1f), rising.Off.Forward).normalized;
            definition.BlockVia = new() { PoseKey.Flow(8 * Footage, rising, 1.2f) };
            definition.BlockSocket = WeaponSocket.RightHand;
            definition.BlockBoxCenter = new Vector3(0f, 0.175f, -0.1f);
            definition.BlockBoxExtents = new Vector3(0.25f, 0.3f, 0.25f);
            definition.ReleaseVia = new()
            {
                new(0f, idle),
                new(2 * Frame, P(new(0.07f, 1.45f, 0.33f), -2f, 4f, 0f), Ease.Out),
                new(6 * Frame, P(new(0.07f, 1.425f, 0.3f), -2f, 1f, 0f)),
                new(CombatComponent.RecoilTime, idle)
            };
            definition.ReloadVia = new()
            {
                new(0f, idle),
                PoseKey.Flow(14 * reload, Cocking(0.3f), 0.6f),
                PoseKey.Flow(24 * reload, Cocking(0.34f), 0.6f),
                PoseKey.Flow(40 * reload, Cocking(0.25f), 1f),
                PoseKey.Flow(60 * reload, Cocking(0.12f), 1f),
                PoseKey.Flow(77 * reload, Cocking(0.08f), 0.5f),
                PoseKey.Flow(89 * reload, WithBolt(P(new(0.09f, 1.47f, 0.3f), -4f, -10f, 0f), new Vector3(-0.08f, 1.28f, 0.3f) + down), 1f),
                PoseKey.Flow(112 * reload, WithBolt(P(new(0.08f, 1.46f, 0.31f), -3f, -8f, 0f), new Vector3(0f, 1.47f, 0.42f) + down), 0.6f),
                PoseKey.Flow(126 * reload, WithBolt(P(new(0.07f, 1.45f, 0.32f), -2f, -2f, 0f), new Vector3(0.03f, 1.49f, 0.52f) + down), 0.6f),
                new(139 * reload, idle)
            };
            definition.DrawTime = 0.3f;
            definition.ReloadTime = 139 * reload;
            definition.IsManualReload = true;
            // A player shoots from the crosshair; a skeleton's crossbow, held low, looses the bolt from its muzzle.
            definition.Muzzle = drop > 0f ? DungeonWeaponPrefabBuilder.CrossbowInHand.MultiplyPoint(s_crossbowMuzzle) : Vector3.zero;
            definition.ArrowMinSpeed = 36f;
            definition.ArrowMaxSpeed = 40f;
            definition.ArrowMinDamage = 30;
            definition.ArrowMaxDamage = 39;

            if (drop == 0f)
                Shoulder(definition);

            return definition;
        }

        /// The player's crossbow at rest, off D:\GameDevelopment\animations_refs\crossbow_idle_anim_ref.mp4 (the lobby: the
        /// character turns under a still camera, its joints and the crossbow are triangulated off the turn). Shouldered and level
        /// on the target, the body bladed 36-38 degrees to the right with the left foot ahead; the right hand wraps the wrist of
        /// the stock from its side with the elbow out, the left one carries the fore-stock from below. It breathes once every 94
        /// video frames: the muzzle sinks 14 mm, the butt 4 mm. The take-out, the kick and the reload come back to this pose.
        private static void Shoulder(WeaponDefinition definition)
        {
            float reload = definition.ReloadTime / 139f;
            BodyPose idle = Shouldered(Vector3.zero, 0f);

            definition.Idle = idle;
            definition.IdleBreath = Shouldered(new(0f, -0.007f, 0f), -0.8f);
            definition.IdleCycle = 94 * Frame;
            definition.DrawPose = idle;
            definition.ReleasePose = idle;
            definition.Stance = new BodyPose
            {
                Hips = new Vector3(0f, -0.03f, 0f), HipsEuler = new Vector3(0f, 36f, 0f), ArmDrop = 70f,
                LeftFoot = new Vector3(-0.115f, 0f, 0.295f), LeftFootEuler = new Vector3(0f, 22f, 0f),
                RightFoot = new Vector3(0.005f, 0f, -0.14f), RightFootEuler = new Vector3(0f, 70f, 0f)
            };

            // Let go, the left hand turns back under the fore-stock the way it came up.
            definition.BlockLowerVia = new() { PoseKey.Flow(definition.BlockLower - definition.BlockVia[0].Time, definition.BlockVia[0].Pose, 1.2f) };

            BodyPose Rising(Vector3 grip, float yaw, float elevation, float roll, float turn) => Turned(CrossbowPose(grip, yaw, elevation, roll), turn);

            definition.EquipVia = new()
            {
                new(0f, Rising(new(0.25f, 1.05f, 0.2f), -10f, -25f, 40f, 10f)),
                PoseKey.Flow(10 * Footage, Rising(new(0.28f, 1.18f, 0.22f), -10f, 15f, 65f, 15f), 1f),
                PoseKey.Flow(22 * Footage, Rising(new(0.22f, 1.4f, 0.27f), -10f, 30f, 60f, 25f), 1f),
                PoseKey.Flow(34 * Footage, Reaching(Rising(new(0.14f, 1.46f, 0.23f), -5f, 12f, 30f, 34f), new(-0.02f, 1.32f, 0.44f)), 1f),
                PoseKey.Flow(46 * Footage, Shouldered(new(0.008f, 0.008f, 0.008f), 2.5f), 0.6f),
                new(59 * Footage, idle)
            };
            definition.ReleaseVia = new()
            {
                new(0f, idle),
                new(2 * Frame, Shouldered(new(0f, 0.012f, -0.016f), 2.5f), Ease.Out),
                new(6 * Frame, Shouldered(new(0f, 0.005f, -0.024f), 1f)),
                new(CombatComponent.RecoilTime, idle)
            };

            for (int i = 1; i < definition.ReloadVia.Count - 1; i++)
            {
                PoseKey key = definition.ReloadVia[i];
                key.Pose = Turned(key.Pose, 22f);
                definition.ReloadVia[i] = key;
            }

            definition.ReloadVia[0] = new(0f, idle);
            PoseKey bolt = definition.ReloadVia[^2];
            bolt.Time = 120 * reload;
            definition.ReloadVia[^2] = bolt;
            definition.ReloadVia[^1] = PoseKey.Flow(130 * reload, Reaching(Shouldered(new(-0.01f, 0f, 0.035f), -1f), new(-0.02f, 1.4f, 0.48f)), 0.8f);
            definition.ReloadVia.Add(new(139 * reload, idle));
        }

        private static BodyPose Shouldered(Vector3 offset, float elevation)
        {
            Vector3 grip = new Vector3(0.097f, 1.449f, 0.193f) + offset;
            BodyPose pose = Turned(CrossbowPose(grip, 0f, elevation, 0f, 0f, new(0.345f, 1.33f, -0.02f)), 38f);
            BattlePoseRig.TurnGrip(ref pose, new Vector3(-0.5f, 0.8f, 0.1f), new Vector3(-0.6f, -0.4f, 0.6f));
            pose.MainOpen = 0.1f;

            return Supported(pose, grip + Quaternion.Euler(-elevation, 0f, 0f) * new Vector3(0.018f, -0.044f, 0.352f), new(-0.3f, 0.4f, 0.85f), new(0.7f, 0.3f, 0.5f));
        }

        /// The left hand on its way to the fore-stock: the palm already faces it, the thumb up.
        private static BodyPose Reaching(BodyPose pose, Vector3 hand)
        {
            return Supported(pose, hand, new(-0.1f, 0.9f, -0.2f), new(0.25f, 0.25f, 0.95f));
        }

        private static BodyPose Supported(BodyPose pose, Vector3 hand, Vector3 thumb, Vector3 knuckles)
        {
            pose.Off = new HandPose(hand, thumb, knuckles) { Elbow = new Vector3(-0.113f, 1.263f, 0.321f), ElbowWeight = 1f };
            pose.OffOpen = 0.15f;

            return pose;
        }

        /// The chest bladed to the right behind the crossbow, a little back off it, the head still on the target.
        private static BodyPose Turned(BodyPose pose, float turn)
        {
            pose.Spine = new Vector3(-0.125f * turn, turn, -0.07f * turn);
            pose.Head = new Vector3(0.04f * turn, -turn, 0.07f * turn);

            return pose;
        }

        /// A crossbow pose from its stock: the grip point, the muzzle as yaw and elevation, and roll about the stock, + raising
        /// the right tip of the prod (the top then faces left). The fist holds the grip as DungeonWeaponPrefabBuilder.CrossbowInHand
        /// has it; its forearm comes up from an elbow below and behind it. An off hand that far up the fore-stock wraps it from
        /// above, the thumb toward the butt.
        private static BodyPose CrossbowPose(Vector3 grip, float yaw, float elevation, float roll, float offHand = 0f, Vector3 elbow = default,
            Vector3 offElbow = default)
        {
            Vector3 stock = Quaternion.Euler(-elevation, yaw, 0f) * Vector3.forward;
            Vector3 top = Quaternion.AngleAxis(roll, stock) * Vector3.ProjectOnPlane(Vector3.up, stock).normalized;
            float angle = DungeonWeaponPrefabBuilder.CrossbowGrip * Mathf.Deg2Rad;
            Vector3 fist = grip - top * 0.035f;
            BodyPose pose = BattleAnimationLibrary.OneHanded(fist, -Mathf.Sin(angle) * stock + Mathf.Cos(angle) * top, 0f, 0f);
            pose.Edge = Mathf.Cos(angle) * stock + Mathf.Sin(angle) * top;

            pose.Off = offHand > 0f
                ? new HandPose(grip + stock * offHand + top * 0.03f, -stock, Vector3.ProjectOnPlane(Vector3.up, stock).normalized)
                : new HandPose(pose.Off.Position, new Vector3(0.15f, 0f, 1f), new Vector3(0f, -1f, 0.15f));

            return BattleAnimationLibrary.Elbows(pose, elbow == default ? fist + new Vector3(0.13f, -0.24f, -0.23f) : elbow, offElbow);
        }

        /// The free left hand pinching a bolt at the given point, palm down, the fingers forward.
        private static BodyPose WithBolt(BodyPose pose, Vector3 hand)
        {
            pose.Off = new HandPose(hand, new Vector3(0.95f, 0f, -0.33f), new Vector3(0.3f, 0.4f, 0.85f));
            pose.OffOpen = 0.3f;

            return pose;
        }
    }
}
