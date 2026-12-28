using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// Playable classes of the "Ashen Vein" lore (Docs/03_World/Lore.md): base attributes, three subclasses each, shared and
    /// subclass perks, skills and spells, starting kits. A build is 4 perks and 2 skills; a spell memory takes a skill slot. Shared
    /// skills come first in every pool, so the default build (skills 0 and 1) fits any subclass. No subclass keeps stacks.
    internal static class DungeonClassLibrary
    {
        /// Prefab the Trapper's trap skill sets, built by DungeonContentBuilder.
        public const string HuntingTrap = "HuntingTrap";

        /// Every class starts in the pauper set but the bracers, on top of its own kit.
        public static readonly (string item, EquipSlot slot, int count, bool equipped)[] StartingClothes =
        {
            ("Pauper's Shirt", EquipSlot.Chest, 1, true), ("Pauper's Breeches", EquipSlot.Legs, 1, true), ("Bast Shoes", EquipSlot.Feet, 1, true)
        };

        public static ClassDef[] CreateClasses()
        {
            return new[]
            {
                CreateMercenary(),
                CreateArchivist(),
                CreateAlchemist(),
                CreateConfessor(),
                CreateHuntsman(),
                CreateKnave()
            };
        }

        /// A free blade of a disbanded army: plain steel, loyal to no one.
        private static ClassDef CreateMercenary()
        {
            Color steel = new Color(0.72f, 0.74f, 0.78f);
            Color shield = new Color(0.62f, 0.72f, 0.86f);
            Color hewer = new Color(0.9f, 0.42f, 0.28f);
            Color captain = new Color(0.95f, 0.75f, 0.35f);

            return new ClassDef
            {
                Id = 0, Name = "Mercenary", IsPlayable = true,Description = "A free blade: a soldier of a disbanded army gone below for the coin. Loyal to no one, trusts no ossarite: plain steel, and ossarite is only pay.",
                Stats = new ClassStats(12, 12, 5, 3, 10, 8), Color = steel, Body = Color.white,
                Subclasses = new[]
                {
                    Subclass("Shieldbearer", "Hardest to kill, deals less. Shield only. Held the passes for the guild convoys.", shield, "a battered round shield with a steel boss braced against a storm of arrows"),
                    Subclass("Hewer", "Fast and less sturdy; fights with any weapon. Takes a share of the loot, not a wage.", hewer, "a notched broad blade mid-swing trailing blood droplets"),
                    Subclass("Captain", "Holds the squad together; middling at everything himself. Led a free company that is no more.", captain, "a torn company war banner on a pole above a shield wall")
                },
                Skills = new[]
                {
                    new AbilityDef
                    {
                        Name = "Second Wind", Description = Text("Restore 40% of your health over 12s. One use: rest by a campfire for 15s to get it back.", "Breathe. Again."), Kind = AbilityKind.Heal,
                        Magnitude = 40f, Duration = 12f, PercentHealth = true, DamageType = DamageType.Physical, Flags = AbilityFlags.Campfire, Cooldown = 15f, CastTime = 0.3f, Glyph = "SW", Color = new Color(0.9f, 0.35f, 0.3f), Vfx = VfxStyle.Heal,
                        Art = "a weary soldier catching his breath, steam of breath in cold air, hand on his chest"
                    },
                    new AbilityDef
                    {
                        Name = "Grit Your Teeth", Description = Text("+15 physical damage reduction for 6s.", "Hurts. Later."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.PhysicalReduction,
                        Magnitude = 15f, Duration = 6f, Cooldown = 60f, CastTime = 0.2f, Glyph = "GT", Color = steel, Vfx = VfxStyle.Physical,
                        Art = "a clenched jaw of a scarred mercenary, blood on the teeth, steel gorget"
                    },
                    new AbilityDef
                    {
                        Name = "Shield Bash", Description = Text("Strike with your shield where you stand: 8 physical damage to everyone in front and a short knockback. Needs a shield.", "Down."),
                        Kind = AbilityKind.AreaDamage, Magnitude = 8f, Radius = 2.2f, Cone = 40f, Stagger = 0.3f, Push = 3f, DamageType = DamageType.Physical, Flags = AbilityFlags.RequiresShield,
                        Cooldown = 16f, CastTime = 0.15f, Glyph = "SB", Color = shield, Subclass = 0, Vfx = VfxStyle.Physical,
                        Art = "a round shield boss slamming into a skeleton's skull, bone shards flying"
                    },
                    new AbilityDef
                    {
                        Name = "Brace", Description = Text("For 6s any blow barely shakes your block and blocking does not slow you; every melee hit you block throws the attacker back. Needs a shield.", "Not one step."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.Brace, Magnitude = 4f, Duration = 6f, Flags = AbilityFlags.RequiresShield, Cooldown = 30f, CastTime = 0.15f, Glyph = "Br", Color = shield, Subclass = 0, Vfx = VfxStyle.Holy,
                        Art = "a lone shieldbearer planted in a narrow stone corridor, arrows broken against his raised shield"
                    },
                    new AbilityDef
                    {
                        Name = "Shoulder Blow", Description = Text("Your next weapon hit within 10s gets +40% physical damage bonus.", "All the weight. All of it."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.HeavyBlow, Magnitude = 40f, Duration = 10f, Cooldown = 20f, CastTime = 0.15f, Glyph = "SB", Color = hewer, Subclass = 1, Vfx = VfxStyle.Blood,
                        Art = "a heavy axe raised high over the shoulder, muscles straining, about to fall"
                    },
                    new AbilityDef
                    {
                        Name = "Fury", Description = Text("For 8s attack 20% faster and move 5% faster, but lose 10 physical damage reduction.", "Red. Everything red."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.Fury,
                        Magnitude = 20f, Duration = 8f, SecondEffect = StatusEffectKind.Haste, SecondMagnitude = 5f, SecondDuration = 8f, Cooldown = 45f, CastTime = 0.2f,
                        Glyph = "Fu", Color = hewer, Subclass = 1, Vfx = VfxStyle.Blood, Art = "a roaring blood-spattered warrior with wild eyes, red haze around him"
                    },
                    new AbilityDef
                    {
                        Name = "Hold the Line!", Description = Text("You and your allies within 8m get +15 physical and +15 magical damage reduction for 8s.", "Shields together!"), Kind = AbilityKind.AreaBuff,
                        Effect = StatusEffectKind.PhysicalReduction, Magnitude = 15f, SecondEffect = StatusEffectKind.MagicalReduction, SecondMagnitude = 15f, Duration = 8f, Radius = 8f, Flags = AbilityFlags.Shout, Cooldown = 40f, CastTime = 0.3f,
                        Glyph = "HL", Color = captain, Subclass = 2, Vfx = VfxStyle.Shout, Art = "a row of overlapping battered shields, a captain shouting behind them"
                    },
                    new AbilityDef
                    {
                        Name = "Charge!", Description = Text("You and your allies within 8m attack 10% faster for 8s.", "At them!"), Kind = AbilityKind.AreaBuff,
                        Effect = StatusEffectKind.ActionSpeed, Magnitude = 10f, Duration = 8f, Radius = 8f, Flags = AbilityFlags.Shout, Cooldown = 40f, CastTime = 0.3f,
                        Glyph = "Ch", Color = captain, Subclass = 2, Vfx = VfxStyle.Shout, Art = "a captain pointing his sword forward, mouth open in a battle cry, soldiers surging past"
                    },
                    new AbilityDef
                    {
                        Name = "Banner", Description = Text("Plant your banner for 20s: allies within 5m of it get +3 to every attribute.", "Here we stand."), Kind = AbilityKind.Zone,
                        Zone = ZoneKind.Banner, ZoneRadius = 5f, ZoneDuration = 20f, Effect = StatusEffectKind.AllAttributes, Magnitude = 3f, Cooldown = 60f, CastTime = 0.6f,
                        Glyph = "Bn", Color = captain, Subclass = 2, Vfx = VfxStyle.Holy, Art = "a war banner driven into a crypt floor, its torn cloth glowing faintly gold"
                    },
                    new AbilityDef
                    {
                        Name = "Over Here!", Description = Text("Monsters within 8m go for you for 4s; every enemy within 8m deals 10% less physical damage for 6s.", "Me. Look at me."), Kind = AbilityKind.Taunt,
                        Magnitude = 1f, Duration = 4f, Radius = 8f, HitEffect = StatusEffectKind.PhysicalWeakness, HitMagnitude = 10f, HitDuration = 6f, Flags = AbilityFlags.Shout, Cooldown = 30f, CastTime = 0.3f,
                        Glyph = "OH", Color = steel, Vfx = VfxStyle.Shout, Art = "a scarred mercenary bellowing with arms spread wide, sword banging on a shield, ghouls turning toward him"
                    },
                    // Class tree (2026-12-19).
                    new AbilityDef
                    {
                        Name = "Forced March", Description = Text("For 5s move 20% faster; slows fall off you and new ones do not hold.", "Walk. Then walk more."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.Haste, Magnitude = 20f, Duration = 5f, SecondEffect = StatusEffectKind.Splint, SecondMagnitude = 1f, SecondDuration = 5f, Cooldown = 40f, CastTime = 0.15f,
                        Glyph = "FM", Color = steel, Vfx = VfxStyle.Physical, Art = "a mercenary striding fast through mud, cloak flying"
                    }
                },
                Perks = new[]
                {
                    Stats("Hardened", "+4% max health per rank (up to +12%).", "So many scars there is no room for new ones.", "a scarred forearm wrapped in old leather straps", -1, new StatModifier(StatType.MaxHealth, 12f)),
                    Perk("Plate Habit", "Heavy armor slows you 25% less per rank (up to half as much).", "Twenty years in iron.", PerkEffect.HeavyArmorTraining, 0.5f, "a dented steel breastplate with straps, worn smooth"),
                    // Out of the game for now (2026-12-10); the entry keeps its place, since saved builds keep perks by bit index.
                    Perk("Used to Wounds", "Bandages heal 30% more.", "Bind it tight. Walk on.", PerkEffect.BandageHealing, 0.3f, "bloody linen bandage tied around a sword arm", ClassConfig.Retired),
                    Stats("Head Down", "+10% projectile damage reduction per rank (up to +20%): arrows, bolts and thrown weapons.", "The ones who looked up stayed in the field.", "a soldier hunched behind a raised pauldron, arrows glancing off the steel", -1, new StatModifier(StatType.ProjectileReduction, 0.2f)),
                    Stats("Long Breath", "+12.5% buff duration per rank (up to +25%): the buffs and war cries of your skills last longer; Second Wind heals the same over a longer time.", "Shout once. Make it last.", "a veteran with a deep chest drawing a long breath before a shout, veins on his neck", -1, new StatModifier(StatType.BuffDuration, 0.25f)),
                    Perk("Steady Stance", "Your block slows you 25% less and goes up 10% faster per rank (up to half as much and 20% faster).", "Feet first, then the shield.", PerkEffect.SteadyBlock, 0.5f, "armored boots planted firmly in mud behind a shield", 0, PerkEffect.ShieldTraining, 0.2f),
                    Stats("Ready Again", "+5% cooldown recovery per rank (up to +15%): your skills come back sooner.", "Breathe out. Shield up.", "a mercenary shaking out his shield arm, shield already rising again", 0, new StatModifier(StatType.CooldownRecovery, 15f)),
                    Perk("Counterblow", "After a blocked hit your attacks are 12.5% faster per rank (up to 25%) for 2s.", "Your turn is over.", PerkEffect.Retaliation, 25f, "a sword thrusting out from behind a raised shield", 0),
                    Perk("Heavy Bones", "Nothing can knock you back.", "Push. I will wait.", PerkEffect.KnockbackImmune, 1f, "a broad-shouldered warrior standing firm against a wave of dust", 0),
                    Perk("Anything Sharp", "You can wield any weapon.", "A weapon is a weapon.", PerkEffect.AnyWeapon, 1f, "a pile of mismatched weapons: axe, mace, sword, spear", 1),
                    Perk("Light Step", "+5 move speed per rank (up to +15) while you wear no plate.", "Iron is for the dead.", PerkEffect.LightStep, 15f, "a leather boot mid-stride kicking up dust", 1),
                    Perk("Onslaught", "Each hit in a row on the same foe makes your attacks 2.5% faster per rank (5% at rank 2), up to 25% in all.", "Don't let him breathe.", PerkEffect.Onslaught, 5f, "a flurry of blade arcs striking one shield again and again", 1),
                    Stats("Quick Hands", "+2% action speed per rank (up to +6%).", "Faster than the other side.", "calloused hands spinning a short sword", 1, new StatModifier(StatType.ActionSpeed, 6f)),
                    Perk("Under the Banner", "Allies within 6m get +5 armor per rank (up to +15).", "Stay in sight of the colours.", PerkEffect.BannerAura, 15f, "soldiers huddled under a tattered banner, shields up", 2),
                    Perk("Set the Example", "You and allies within 6m move 1.25% faster per rank (up to 2.5%).", "Follow me.", PerkEffect.ExampleAura, 2.5f, "a captain striding ahead of his men through a dark tunnel", 2),
                    Perk("Battle Order", "Allies within 6m get +2.5 physical and +2.5 magical power per rank (up to +5).", "Each one to his place.", PerkEffect.FormationAura, 5f, "a hand drawing battle lines on a map with a dagger", 2),
                    Perk("Voice", "Your war cries reach 25% farther per rank (up to 50%).", "Heard over any steel.", PerkEffect.Voice, 0.5f, "a war horn of black horn with silver bands", 2),
                    // Class tree (2026-12-19).
                    Perk("Sword Training", "+5% sword damage per rank (up to +15%).", "A sword is a trade like any other.", PerkEffect.SwordTraining, 0.15f, "a worn arming sword on a whetstone"),
                    Stats("Strong Back", "+1 Strength per rank (up to +3).", "Carried more than the mule.", "a broad back under a heavy pack of iron", -1, new StatModifier(StatType.Strength, 3f)),
                    Stats("Old Scars", "+1 Vitality per rank (up to +3).", "Each one taught something.", "a forearm criss-crossed with old white scars", -1, new StatModifier(StatType.Vitality, 3f)),
                    Perk("Finisher", "Weapon hits on foes below 30% health deal 7.5% more damage per rank (up to +15%).", "Finish it. Don't play.", PerkEffect.FinishOff, 0.15f, "a blade raised over a fallen foe"),
                    Perk("Bloodletting", "A melee weapon hit has a 10% chance per rank (up to 20%) to open a bleed: 3 damage a second for 3s.", "Let it run.", PerkEffect.Bloodletting, 0.2f, "a notched blade dripping blood"),
                    Perk("Deep Breath", "Second Wind heals 5% more health per rank (up to 55% instead of 40%).", "All the way down.", PerkEffect.DeepBreath, 15f, "a soldier filling his lungs, eyes closed")
                },
                Kit = new[] { ("Arming Sword", EquipSlot.Weapon1Main, 1, true), ("Écu", EquipSlot.Weapon1Off, 1, true), ("Torch", EquipSlot.Utility1, 1, true) },
                Tree = new[]
                {
                    Arms("shield", 5, 0, null, -1, "Shields", "Mastery of shields: Écu, Round Shield.", "Écu", Mask(WeaponClass.Shield)),
                    Arms("sword", 6, 0, null, -1, "Swords", "Mastery of swords: Arming Sword, Falchion, Zweihander.", "Arming Sword", Mask(WeaponClass.Sword)),
                    Node("secondwind", TreeNodeKind.Skill, "Second Wind", 7, 0, null, -1, 1),
                    Node("hardened", TreeNodeKind.Perk, "Hardened", 1, 1, "shield", 0, 3),
                    Node("steady", TreeNodeKind.Perk, "Steady Stance", 1, 2, "hardened", 0, 2),
                    Node("bash", TreeNodeKind.Skill, "Shield Bash", 1, 3, "steady", 0, 2),
                    Node("headdown", TreeNodeKind.Perk, "Head Down", 0, 4, "bash", 0, 2),
                    Node("counter", TreeNodeKind.Perk, "Counterblow", 2, 4, "bash", 0, 2),
                    Node("brace", TreeNodeKind.Skill, "Brace", 1, 5, "bash", 0, 1),
                    Soon("irongrip", TreeNodeKind.Perk, 0, 5, "headdown", 0, 2, "Iron Grip", "A shield block absorbs 5% more damage per rank (up to +10%).", "Accustomed"),
                    Soon("shieldrush", TreeNodeKind.Skill, 2, 5, "counter", 0, 2, "Shield Rush", "Rush 4m with the shield up: the first one in the way is thrown back and slowed by 30% for 1.5s. Needs a shield. Cooldown 25s.", "StrongCharge"),
                    Node("heavybones", TreeNodeKind.Perk, "Heavy Bones", 1, 6, "brace", 0, 1),
                    Node("quick", TreeNodeKind.Perk, "Quick Hands", 6, 1, "sword", 1, 3),
                    Node("onslaught", TreeNodeKind.Perk, "Onslaught", 6, 2, "quick", 1, 2),
                    Node("swordtraining", TreeNodeKind.Perk, "Sword Training", 7, 2, "quick", 1, 3),
                    Node("shoulder", TreeNodeKind.Skill, "Shoulder Blow", 6, 3, "onslaught", 1, 2),
                    Node("lightstep", TreeNodeKind.Perk, "Light Step", 5, 4, "shoulder", 1, 3),
                    Node("bleed", TreeNodeKind.Perk, "Bloodletting", 7, 4, "shoulder", 1, 2),
                    Node("finisher", TreeNodeKind.Perk, "Finisher", 5, 5, "lightstep", 1, 2),
                    Node("fury", TreeNodeKind.Skill, "Fury", 6, 5, "shoulder", 1, 2),
                    Node("anysharp", TreeNodeKind.Perk, "Anything Sharp", 6, 6, "fury", 1, 1),
                    Node("underbanner", TreeNodeKind.Perk, "Under the Banner", 11, 1, "secondwind", 2, 3),
                    Node("deepbreath", TreeNodeKind.Perk, "Deep Breath", 11, 2, "underbanner", 2, 3),
                    Node("overhere", TreeNodeKind.Skill, "Over Here!", 11, 3, "deepbreath", 2, 2),
                    Node("example", TreeNodeKind.Perk, "Set the Example", 10, 4, "overhere", 2, 2),
                    Node("longbreath", TreeNodeKind.Perk, "Long Breath", 11, 4, "overhere", 2, 2),
                    Node("voice", TreeNodeKind.Perk, "Voice", 12, 4, "overhere", 2, 2),
                    Node("order", TreeNodeKind.Perk, "Battle Order", 10, 5, "example", 2, 2),
                    Node("hold", TreeNodeKind.Skill, "Hold the Line!", 11, 5, "longbreath", 2, 2),
                    Node("charge", TreeNodeKind.Skill, "Charge!", 12, 5, "voice", 2, 2),
                    Node("banner", TreeNodeKind.Skill, "Banner", 11, 6, "hold", 2, 1),
                    Arms("crossbow", 3, 2, "sword", 3, "Crossbows", "Mastery of crossbows. Ranged fighting is an addition to melee: no ranged boosts of its own.", "Crossbow", Mask(WeaponClass.Crossbow)),
                    Node("oldscars", TreeNodeKind.Perk, "Old Scars", 4, 2, "sword", 3, 3),
                    Node("platehabit", TreeNodeKind.Perk, "Plate Habit", 4, 3, "oldscars", 3, 2),
                    Node("grit", TreeNodeKind.Skill, "Grit Your Teeth", 4, 5, "platehabit", 3, 2),
                    Node("strongback", TreeNodeKind.Perk, "Strong Back", 8, 2, "sword", 3, 3),
                    Node("readyagain", TreeNodeKind.Perk, "Ready Again", 8, 3, "strongback", 3, 3),
                    Node("forcedmarch", TreeNodeKind.Skill, "Forced March", 8, 5, "readyagain", 3, 2),
                    Arms("mbow", 9, 2, "sword", 3, "Bows", "Mastery of bows: Recurve Bow. Ranged fighting is an addition to melee: no ranged boosts of its own.", "Recurve Bow", Mask(WeaponClass.Bow))
                },
                Branches = new[] { ("Shield", "Shieldbearer", new Color(0.42f, 0.76f, 0.9f)), ("Blade", "Hewer", new Color(0.88f, 0.45f, 0.23f)), ("Banner", "Captain", new Color(0.56f, 0.81f, 0.48f)), ("Craft", "", new Color(0.8f, 0.75f, 0.59f)) },
                Gate = new[] { "hardened", "quick", "underbanner" },
                Weapons = new[] { WeaponClass.Torch }
            };
        }

        /// An outcast archivist: spell wheels of five, charges back only by a campfire. Spirit is damage, Knowledge is casting pace and charges.
        private static ClassDef CreateArchivist()
        {
            Color arcane = new Color(0.62f, 0.5f, 0.95f);
            Color fire = new Color(1f, 0.45f, 0.12f);
            Color frost = new Color(0.55f, 0.85f, 1f);
            Color storm = new Color(0.72f, 0.78f, 1f);

            return new ClassDef
            {
                Id = 1, Name = "Archivist", IsPlayable = true,Description = "An outcast archivist: he kept the College archive above, read the forbidden books of Mornheim from its own vault and was thrown out. Wheels of spells that come back only by a campfire. Fragile in melee.",
                Stats = new ClassStats(5, 5, 10, 12, 10, 8), Color = arcane, Body = Color.white,
                Subclasses = new[]
                {
                    Subclass("Flamer", "Area damage and burning. Copied the funeral books of Mornheim: whom the vein would not take, the empire burned.", fire, "an open burning funeral book, flames rising from its pages"),
                    Subclass("Frostbinder", "Control: slows and binds. Found the ice formulas the bone-scholars froze the dead with.", frost, "a frost-covered skull in a block of blue ice with runes"),
                    Subclass("Stormcaller", "Single targets and armor. Learned to call the sparks that crackle in the deep shafts before a Crumble.", storm, "a lightning bolt splitting a dark cave ceiling")
                },
                Skills = new[]
                {
                    Memory("Spell Memory I", "Hold to open the first spell wheel and ready a spell; hold RMB with a staff or a spellbook in hand and release to cast. The centre of the wheel returns RMB to the weapon.",
                        "S1", arcane, "an old grimoire with a glowing wheel of five sigils over its pages", 1),
                    new AbilityDef
                    {
                        Name = "Reread", Description = Text("Stand still leafing through the book for 5s, then every spell gets one charge back.", "Where was it... ah, here."), Kind = AbilityKind.RestoreCharges,
                        Magnitude = 1f, Channel = 5f, Cooldown = 120f, Glyph = "Rr", Color = arcane, Vfx = VfxStyle.Arcane, Art = "a candle-lit hand turning yellowed pages covered in arcane script"
                    },
                    new AbilityDef
                    {
                        Name = "Concentration", Description = Text("Cast spells 20% faster for 10s.", "Quiet. I am counting syllables."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.CastSpeed,
                        Magnitude = 20f, Duration = 10f, Cooldown = 60f, CastTime = 0.2f, Glyph = "Co", Color = arcane, Vfx = VfxStyle.Arcane, Art = "a wizard's eye wide open with arcane runes reflected in it"
                    },
                    // Appended 2026-12-10: saved builds keep skills by index.
                    Memory("Spell Memory II", "Hold to open the second spell wheel and ready a spell; hold RMB with a staff or a spellbook in hand and release to cast. The centre of the wheel returns RMB to the weapon.",
                        "S2", arcane, "a second old grimoire with a glowing wheel of five sigils over its pages, two ribbon bookmarks", 2)
                },
                Spells = new[]
                {
                    new AbilityDef
                    {
                        Name = "Lantern", Description = Text("Set a ghostly lantern in front of you: for 60s it stands where you put it and lights the place around with magic light, like a torch.", "A torch is for those with nothing to hold a book with."),
                        Kind = AbilityKind.Zone, IsSpell = true, Ground = true, Charges = 3, Cooldown = 1f, CastTime = 0.6f, Range = 3f, Zone = ZoneKind.HolyLight, ZoneRadius = 1f, ZoneDuration = 60f,
                        Glyph = "Ln", Color = new Color(1f, 0.92f, 0.7f), Vfx = VfxStyle.Light, Art = "a small floating orb of warm light above an open palm in a dark crypt"
                    },
                    new AbilityDef
                    {
                        Name = "Prickly Word", Description = Text("A bolt of raw force: 18 magical damage.", "The first line every outcast learns."), Kind = AbilityKind.Projectile, IsSpell = true, Charges = 6,
                        Cooldown = 1f, CastTime = 0.6f, Magnitude = 18f, Speed = 34f, Projectile = ProjectileKind.Magic, Stagger = 0.1f, Glyph = "PW", Color = arcane, Vfx = VfxStyle.Arcane,
                        Art = "a sharp violet shard of force flying from a pointing finger"
                    },
                    new AbilityDef
                    {
                        Name = "Fireball", Description = Text("Explodes within 2m: 26 magical damage and burning for 3s.", "A simple word. A loud one."), Kind = AbilityKind.Projectile, IsSpell = true, Charges = 4,
                        Cooldown = 1f, CastTime = 1f, Magnitude = 26f, Speed = 22f, Projectile = ProjectileKind.Fire, Radius = 2f, HitEffect = StatusEffectKind.Burn, HitMagnitude = 9f, HitDuration = 3f,
                        Stagger = 0.3f, Flags = AbilityFlags.Fire, Glyph = "FB", Color = fire, Subclass = 0, Vfx = VfxStyle.Fire, Art = "a roaring fireball hurtling through a dark stone hall"
                    },
                    new AbilityDef
                    {
                        Name = "Wall of Fire", Description = Text("A 4m strip of fire on the marked spot for 6s: 10 magical damage a second and burning to whoever crosses it.", "No farther."),
                        Kind = AbilityKind.Zone, IsSpell = true, Ground = true, Charges = 2, Cooldown = 1f, CastTime = 1.2f, Zone = ZoneKind.FireWall, ZoneRadius = 4f, ZoneDuration = 6f, ZoneTick = 10f,
                        HitEffect = StatusEffectKind.Burn, HitMagnitude = 6f, HitDuration = 2f, Flags = AbilityFlags.Fire, Glyph = "WF", Color = fire, Subclass = 0, Vfx = VfxStyle.Fire,
                        Art = "a wall of roaring flames blocking a dungeon corridor"
                    },
                    new AbilityDef
                    {
                        Name = "Funeral Pyre", Description = Text("Marks 3m under the crosshair; after 1.5s a pillar of fire strikes it for 50 magical damage.", "A short rite. The dead don't complain."),
                        Kind = AbilityKind.Zone, IsSpell = true, Ground = true, Charges = 1, Cooldown = 1f, CastTime = 1.4f, Zone = ZoneKind.Pyre, ZoneRadius = 3f, ZoneDuration = 2.2f, ZoneDelay = 1.5f,
                        Magnitude = 50f, HitEffect = StatusEffectKind.Burn, HitMagnitude = 10f, HitDuration = 3f, Stagger = 0.6f, Flags = AbilityFlags.Fire, Glyph = "FP", Color = fire, Subclass = 0,
                        Vfx = VfxStyle.Fire, Art = "a towering pillar of fire erupting from a funeral pyre of bones"
                    },
                    new AbilityDef
                    {
                        Name = "Ice Shard", Description = Text("A shard of ice: 18 magical damage and a 30% slow for 2s.", "Sharp. Cold. Enough."), Kind = AbilityKind.Projectile, IsSpell = true, Charges = 6,
                        Cooldown = 1f, CastTime = 0.6f, Magnitude = 18f, Speed = 32f, Projectile = ProjectileKind.Ice, HitEffect = StatusEffectKind.Slow, HitMagnitude = 30f, HitDuration = 2f,
                        Flags = AbilityFlags.Frost, Glyph = "IS", Color = frost, Subclass = 1, Vfx = VfxStyle.Frost, Art = "a jagged shard of blue ice flying, trailing frost mist"
                    },
                    new AbilityDef
                    {
                        Name = "Rime", Description = Text("3m of frost under the crosshair for 6s: everyone in it is slowed by 40%.", "Someone will lie down here."), Kind = AbilityKind.Zone, IsSpell = true, Ground = true,
                        Charges = 2, Cooldown = 1f, CastTime = 1f, Zone = ZoneKind.Frost, ZoneRadius = 3f, ZoneDuration = 6f, HitEffect = StatusEffectKind.Slow, HitMagnitude = 40f, HitDuration = 0.6f,
                        Flags = AbilityFlags.Frost, Glyph = "Ri", Color = frost, Subclass = 1, Vfx = VfxStyle.Frost, Art = "a crypt floor covered in spreading hoarfrost and ice crystals"
                    },
                    new AbilityDef
                    {
                        Name = "Frozen Shackles", Description = Text("The one under the crosshair cannot move for 1.5s.", "That is how they were kept. For centuries."), Kind = AbilityKind.TargetEffect, IsSpell = true,
                        Charges = 2, Cooldown = 1f, CastTime = 0.8f, HitEffect = StatusEffectKind.Root, HitMagnitude = 1f, HitDuration = 1.5f, Flags = AbilityFlags.Frost, Glyph = "FS", Color = frost,
                        Subclass = 1, Vfx = VfxStyle.Frost, Art = "ice chains clamping around a skeleton's ankles"
                    },
                    new AbilityDef
                    {
                        Name = "Lightning", Description = Text("An instant bolt up to 15m: 24 magical damage.", "Stone sparks before a fall. I spark before a blow."), Kind = AbilityKind.ChainLightning,
                        IsSpell = true, Charges = 5, Cooldown = 1f, CastTime = 0.8f, Magnitude = 24f, Range = 15f, Count = 0, Stagger = 0.15f, Flags = AbilityFlags.Lightning, Glyph = "Li", Color = storm,
                        Subclass = 2, Vfx = VfxStyle.Lightning, Art = "a jagged white-blue lightning bolt leaping from fingertips"
                    },
                    new AbilityDef
                    {
                        Name = "Chain Lightning", Description = Text("Strikes the target and leaps to the 2 nearest bodies within 5m, allies too: 20 magical damage, weaker each leap.", "Step away from him. No, farther."),
                        Kind = AbilityKind.ChainLightning, IsSpell = true, Charges = 3, Cooldown = 1f, CastTime = 1f, Magnitude = 20f, Radius = 5f, Count = 2, Range = 15f, Stagger = 0.15f,
                        Flags = AbilityFlags.Lightning, Glyph = "CL", Color = storm, Subclass = 2, Vfx = VfxStyle.Lightning, Art = "lightning arcing between three armored figures in a dark hall"
                    },
                    new AbilityDef
                    {
                        Name = "Thunderstorm", Description = Text("4m under the crosshair: for 4s four bolts strike random spots, 22 magical damage each.", "That is how the vein sounds before a Crumble."),
                        Kind = AbilityKind.Zone, IsSpell = true, Ground = true, Charges = 1, Cooldown = 1f, CastTime = 1.5f, Zone = ZoneKind.Storm, ZoneRadius = 4f, ZoneDuration = 4.2f, Magnitude = 22f,
                        Count = 4, Stagger = 0.4f, Flags = AbilityFlags.Lightning, Glyph = "TS", Color = storm, Subclass = 2, Vfx = VfxStyle.Lightning,
                        Art = "a storm of lightning bolts striking down inside an underground cavern"
                    },
                    // Shared, appended 2026-12-10: the wheel layout keeps spells by index.
                    new AbilityDef
                    {
                        Name = "Warding Word", Description = Text("A ward on the ally under the crosshair, or on you when the aim misses: it absorbs 25 damage for 12s.", "Written in the margin: do not touch."),
                        Kind = AbilityKind.Shield, IsSpell = true, Charges = 3, Cooldown = 1f, CastTime = 0.6f, Magnitude = 25f, Duration = 12f, Glyph = "WW", Color = arcane, Vfx = VfxStyle.Arcane,
                        Art = "a translucent violet ward of written lines curved around a robed figure"
                    },
                    new AbilityDef
                    {
                        Name = "Short Step", Description = Text("An instant step of 6m along your view; it stops at the first obstacle.", "A page skipped. Nobody noticed."), Kind = AbilityKind.Blink, IsSpell = true,
                        Charges = 2, Cooldown = 1f, CastTime = 0.4f, Magnitude = 6f, Duration = 0.15f, Glyph = "SS", Color = arcane, Vfx = VfxStyle.Arcane,
                        Art = "a robed figure dissolving into violet streaks and reappearing a few steps ahead"
                    },
                    new AbilityDef
                    {
                        Name = "Shoving Word", Description = Text("A burst of force around you: 8 magical damage to everyone within 3m, and it throws them back.", "Silence in the reading room."),
                        Kind = AbilityKind.AreaDamage, IsSpell = true, Charges = 3, Cooldown = 1f, CastTime = 0.5f, Magnitude = 8f, Radius = 3f, Push = 4f, Stagger = 0.3f, Glyph = "SW", Color = arcane,
                        Vfx = VfxStyle.Arcane, Art = "a violet shockwave ring bursting outward from an open book, figures thrown back"
                    }
                },
                Perks = new[]
                {
                    Stats("Well-Read", "+1 Knowledge per rank (up to +3).", "Copied it by hand, so I remember it.", "a stack of worn leather tomes with a quill", -1, new StatModifier(StatType.Knowledge, 3f)),
                    Stats("Firm Word", "+1 Spirit per rank (up to +3).", "A word weighs what you put in it.", "glowing letters burned into a stone tablet", -1, new StatModifier(StatType.Spirit, 3f)),
                    Perk("Frugal Word", "5% chance per rank (up to 10%) that a spell does not spend its charge.", "Ink is dear. So is strength.", PerkEffect.FrugalWord, 0.1f, "a nearly empty inkwell with a single drop of glowing ink"),
                    Perk("Night Copyist", "Your torch lights 30% farther.", "Copied by one candle. Saw by less.", PerkEffect.CatEye, 0.3f, "a candle stub guttering over an open manuscript at night"),
                    // Out of the game (2026-12-10), a replacement is not picked yet; the entry keeps its place, since saved builds keep perks by bit index.
                    Stats("Long Hours", "+3 Vitality.", "The stool was harder than any dungeon.", "a hunched scholar asleep over a desk of books at dawn", ClassConfig.Retired, new StatModifier(StatType.Vitality, 3f)),
                    Perk("Hot Flame", "+5% fire damage per rank (up to +15%).", "Mornheim burned its dead to ash. I learned from the best.", PerkEffect.FireMastery, 0.15f, "white-hot flames in a cupped hand", 0),
                    Perk("Long Smoulder", "Your burning lasts 1s longer per rank (up to +2s).", "Embers remember longer than people.", PerkEffect.LongSmoulder, 2f, "glowing embers smouldering in charred bones", 0),
                    Perk("Burnt Hands", "Your own fire hurts you 25% less per rank (up to 50%).", "I burned the first hundred pages with my fingers.", PerkEffect.BlastHabit, 0.5f, "scarred burnt hands holding a flame", 0),
                    Perk("Funeral Heat", "A foe killed by your fire bursts into flame: 8 magical damage to everyone within 2m.", "One pyre lights another.", PerkEffect.FuneralHeat, 8f, "a burning skeleton collapsing and spraying fire", 0),
                    Perk("Piercing Cold", "Your slows are 5% stronger per rank (up to 15%).", "Cold does not strike. Cold waits.", PerkEffect.DeepCold, 0.15f, "frost creeping up a stone pillar", 1),
                    Perk("Brittleness", "Foes you slow take 5% more damage from everyone per rank (up to 10%).", "Frozen bone breaks like glass.", PerkEffect.Brittle, 10f, "a frozen bone shattering into icy shards", 1),
                    new PerkDef("Ice Skin", Text("+10 armor rating per rank (up to +20). Whoever strikes you in melee gets frostbite: slowed by 30% for 0.5s.", "I am not cold. I have not been cold for a long time."),
                        new StatModifier(StatType.ArmorRating, 20f)) { Effect = PerkEffect.IceSkin, Value = 1f, Art = "a pale hand covered in frost patterns", Subclass = 1 },
                    Perk("Winter Memory", "+1 charge to every frost spell.", "The bone-scholars wrote small. There was room in the margins.", PerkEffect.WinterMemory, 1f, "a frost-rimed page with tiny blue script in the margins", 1),
                    Perk("Dry Air", "+5% lightning damage per rank (up to +15%).", "No storms underground. So all of it is mine.", PerkEffect.DryAir, 0.15f, "crackling static sparks between stone walls", 2),
                    Perk("Iron Calls", "+10% lightning damage to foes in plate per rank (up to +20%).", "Plate is the best lightning rod.", PerkEffect.IronCalls, 0.2f, "lightning striking a knight's steel helmet", 2),
                    Perk("Long Chain", "Chain lightning leaps to one more body.", "Let it find them itself.", PerkEffect.LongChain, 1f, "a long branching chain of lightning", 2),
                    Perk("Quick Word", "Lightning spells are cast 5% faster per rank (up to 15%).", "Thunder does not wait. Nor do I.", PerkEffect.QuickWord, 0.15f, "a mouth speaking a word that crackles with sparks", 2),
                    // Class tree (2026-12-19).
                    Perk("Fire Memory", "+1 charge to every fire spell.", "The funeral books were long. I remember every page.", PerkEffect.FireMemory, 1f, "a charred page with glowing orange script in the margins"),
                    Perk("Staff Training", "+5% damage of staff blows per rank (up to +15%).", "A staff is also a stick.", PerkEffect.StaffTraining, 0.15f, "a worn wooden staff swung like a club")
                },
                Kit = new[] { ("Spellbook", EquipSlot.Weapon1Main, 1, true), ("Magic Staff", EquipSlot.Weapon2Main, 1, true), ("Veinworker Hood", EquipSlot.Head, 1, true),
                    ("Campfire Kit", EquipSlot.Utility1, 1, true), ("Torch", EquipSlot.Utility2, 1, true) },
                Tree = new[]
                {
                    Arms("magic", 5, 0, null, -1, "Magic Implements", "Mastery of magical items: spellbooks and magic staffs. Magical is a trait of the item, not a weapon class: a battle staff without magic is not one.", "Spellbook", ClassConfig.MagicBit),
                    Node("sm1", TreeNodeKind.Skill, "Spell Memory I", 6, 0, null, -1, 1),
                    Node("prickly", TreeNodeKind.Spell, "Prickly Word", 7, 0, null, -1, 1),
                    Node("fireball", TreeNodeKind.Spell, "Fireball", 1, 1, "sm1", 0, 2),
                    Node("hotflame", TreeNodeKind.Perk, "Hot Flame", 1, 2, "fireball", 0, 3),
                    Node("wall", TreeNodeKind.Spell, "Wall of Fire", 1, 3, "hotflame", 0, 2),
                    Node("burnt", TreeNodeKind.Perk, "Burnt Hands", 0, 4, "wall", 0, 2),
                    Node("smoulder", TreeNodeKind.Perk, "Long Smoulder", 2, 4, "wall", 0, 2),
                    Node("pyre", TreeNodeKind.Spell, "Funeral Pyre", 1, 5, "wall", 0, 1),
                    Node("fheat", TreeNodeKind.Perk, "Funeral Heat", 2, 5, "smoulder", 0, 1),
                    Node("firemem", TreeNodeKind.Perk, "Fire Memory", 1, 6, "pyre", 0, 1),
                    Node("lightning", TreeNodeKind.Spell, "Lightning", 6, 1, "sm1", 1, 2),
                    Node("dryair", TreeNodeKind.Perk, "Dry Air", 6, 2, "lightning", 1, 3),
                    Node("chain", TreeNodeKind.Spell, "Chain Lightning", 6, 3, "dryair", 1, 2),
                    Node("ironcalls", TreeNodeKind.Perk, "Iron Calls", 5, 4, "chain", 1, 2),
                    Node("quickword", TreeNodeKind.Perk, "Quick Word", 7, 4, "chain", 1, 3),
                    Node("thunder", TreeNodeKind.Spell, "Thunderstorm", 6, 5, "chain", 1, 1),
                    Node("longchain", TreeNodeKind.Perk, "Long Chain", 6, 6, "thunder", 1, 1),
                    Node("iceshard", TreeNodeKind.Spell, "Ice Shard", 11, 1, "sm1", 2, 2),
                    Node("piercing", TreeNodeKind.Perk, "Piercing Cold", 11, 2, "iceshard", 2, 3),
                    Node("rime", TreeNodeKind.Spell, "Rime", 11, 3, "piercing", 2, 2),
                    Node("rimeskin", TreeNodeKind.Perk, "Ice Skin", 10, 4, "rime", 2, 2),
                    Node("brittle", TreeNodeKind.Perk, "Brittleness", 12, 4, "rime", 2, 2),
                    Soon("icewall", TreeNodeKind.Spell, 10, 5, "rimeskin", 2, 2, "Ice Wall", "A wall of ice 4 x 2.5 x 0.6m rises under the crosshair: it stands 10s and lets no one through until it melts. Cast 1s. 2 charges.", "IceWall"),
                    Node("shackles", TreeNodeKind.Spell, "Frozen Shackles", 11, 5, "rime", 2, 1),
                    Node("winter", TreeNodeKind.Perk, "Winter Memory", 11, 6, "shackles", 2, 1),
                    Node("lantern", TreeNodeKind.Spell, "Lantern", 3, 2, "magic", 3, 2),
                    Soon("copyist", TreeNodeKind.Perk, 3, 3, "lantern", 3, 2, "Night Copyist", "While you stand in the light of your own Lantern you cast 5% faster per rank (up to 10%).", "NightCopyist"),
                    Node("firmword", TreeNodeKind.Perk, "Firm Word", 4, 2, "sm1", 3, 3),
                    Node("shoving", TreeNodeKind.Spell, "Shoving Word", 4, 3, "firmword", 3, 2),
                    Node("warding", TreeNodeKind.Spell, "Warding Word", 4, 4, "shoving", 3, 2),
                    Node("sm2", TreeNodeKind.Skill, "Spell Memory II", 4, 5, "warding", 3, 1),
                    Node("stafftraining", TreeNodeKind.Perk, "Staff Training", 5, 2, "magic", 3, 3),
                    Node("wellread", TreeNodeKind.Perk, "Well-Read", 8, 2, "sm1", 3, 3),
                    Node("frugal", TreeNodeKind.Perk, "Frugal Word", 8, 3, "wellread", 3, 2),
                    Soon("meditation", TreeNodeKind.Skill, 8, 5, "frugal", 3, 1, "Meditation", "Spread your arms, raise your head and stand still: while you meditate you cannot move, and spell charges come back twice as fast as by a campfire. Ends on F or once every charge is back. No item in hand needed. Cooldown 180s.", "Meditation"),
                    Node("concentration", TreeNodeKind.Skill, "Concentration", 9, 3, "magic", 3, 1),
                    Node("shortstep", TreeNodeKind.Spell, "Short Step", 9, 4, "concentration", 3, 2),
                    Arms("battlestaff", 3, 1, "magic", 3, "Battle Staff", "Mastery of the quarterstaff: a plain pole for both hands. It has no magic in it, so no spell is read with it.", "Quarterstaff", Mask(WeaponClass.Staff))
                },
                Branches = new[] { ("Fire", "Flamer", new Color(0.88f, 0.45f, 0.23f)), ("Storm", "Stormcaller", new Color(0.65f, 0.55f, 0.94f)), ("Frost", "Frostbinder", new Color(0.42f, 0.76f, 0.9f)), ("Canon", "", new Color(0.8f, 0.75f, 0.59f)) },
                Gate = new[] { "fireball", "lightning", "iceshard" },
                Weapons = new[] { WeaponClass.Torch },
                Focus = CastFocus.Magic
            };
        }

        /// A guild alchemist's apprentice thrown out: brews and flasks instead of reagents he can't afford.
        private static ClassDef CreateAlchemist()
        {
            Color amber = new Color(0.85f, 0.62f, 0.25f);
            Color physician = new Color(0.55f, 0.95f, 0.55f);
            Color bomber = new Color(1f, 0.5f, 0.15f);
            Color tester = new Color(0.75f, 0.45f, 0.9f);

            return new ClassDef
            {
                Id = 2, Name = "Alchemist", IsPlayable = false,Description = "A guild alchemist's apprentice thrown out on the street. No money for dear reagents, so he went into the vein for ossarite: above, it buys everything else.",
                Stats = new ClassStats(8, 9, 7, 10, 8, 8), Color = amber, Body = Color.white,
                Subclasses = new[]
                {
                    Subclass("Physician", "Support: heals the squad. Thrown out for treating convicts for free.", physician, "a physician's leather satchel with green glowing vials"),
                    Subclass("Bombardier", "Area damage with thrown flasks. Thrown out after he blew up his master's workshop.", bomber, "an exploding glass flask with fire and shards"),
                    Subclass("Mutagenist", "Fights himself, hardened by mixtures with side effects. Thrown out for experiments on himself.", tester, "a bubbling purple vial held by a trembling veined hand")
                },
                Skills = new[]
                {
                    new AbilityDef
                    {
                        Name = "Healing Brew", Description = Text("From your own flask: restore 20% of your health over 4s, walking slower while you drink. Not a potion.", "Bitter. So it works."),
                        Kind = AbilityKind.Heal, Magnitude = 20f, Duration = 4f, PercentHealth = true, DamageType = DamageType.Physical, SecondEffect = StatusEffectKind.Slow, SecondMagnitude = 30f,
                        SecondDuration = 4f, Cooldown = 60f, CastTime = 0.3f, Glyph = "HB", Color = physician, Vfx = VfxStyle.Heal, Art = "a dented tin hip flask with a dark green brew steaming"
                    },
                    new AbilityDef
                    {
                        Name = "Invigorating Brew", Description = Text("+3 Agility and +3 Dexterity for 20s; drunk on the move.", "Sleep when you're up top."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.Agility, Magnitude = 3f, Duration = 20f, SecondEffect = StatusEffectKind.Dexterity, SecondMagnitude = 3f, SecondDuration = 20f,
                        Cooldown = 75f, CastTime = 0.2f, Glyph = "IB", Color = amber, Vfx = VfxStyle.Alchemy, Art = "a small vial of fizzing amber liquid with rising bubbles"
                    },
                    new AbilityDef
                    {
                        Name = "Splash of Life", Description = Text("Throw a flask in an arc: a healing pool 3m wide for 5s where you and your allies heal 4% of health a second; foes do not.", "Whoever gets it is lucky."),
                        Kind = AbilityKind.Throw, Projectile = ProjectileKind.Flask, Speed = 14f, Gravity = -9.81f, Zone = ZoneKind.HealPool, ZoneRadius = 3f, ZoneDuration = 5f, ZoneTick = 4f,
                        Flags = AbilityFlags.Flask, Cooldown = 45f, CastTime = 0.2f, Glyph = "SL", Color = physician, Subclass = 0, Vfx = VfxStyle.Heal,
                        Art = "a green glass flask shattering on stone, healing light splashing out"
                    },
                    new AbilityDef
                    {
                        Name = "Fortifying Mix", Description = Text("The ally under the crosshair within 2m (you when there is none): +3 Vitality and +15% armor for 20s.", "Drink. You'll need it below."),
                        Kind = AbilityKind.Buff, OnAlly = true, Range = 2.5f, Effect = StatusEffectKind.Vitality, Magnitude = 3f, Duration = 20f, SecondEffect = StatusEffectKind.ArmorPercent,
                        SecondMagnitude = 15f, SecondDuration = 20f, Cooldown = 60f, CastTime = 0.4f, Glyph = "FM", Color = physician, Subclass = 0, Vfx = VfxStyle.Alchemy,
                        Art = "a hand offering a thick red tonic in a stoppered vial"
                    },
                    new AbilityDef
                    {
                        Name = "Blasting Flask", Description = Text("Throw a flask that bursts on impact: 30 damage within 2.5m and everyone thrown away from the centre. Hits you and allies too.", "The recipe is in the ruins of the workshop."),
                        Kind = AbilityKind.Throw, Projectile = ProjectileKind.Flask, Speed = 15f, Gravity = -9.81f, Magnitude = 30f, Radius = 2.5f, Push = 7f, Stagger = 0.4f, DamageType = DamageType.Physical,
                        Flags = AbilityFlags.Flask, Cooldown = 30f, CastTime = 0.2f, Glyph = "BF", Color = bomber, Subclass = 1, Vfx = VfxStyle.Alchemy,
                        Art = "a black powder flask exploding in a burst of fire, smoke and glass"
                    },
                    new AbilityDef
                    {
                        Name = "Fire Flask", Description = Text("Throw a flask: a burning pool 2.5m wide for 5s that sets everyone in it ablaze and lights the place like a torch.", "The dead burn better than the living."),
                        Kind = AbilityKind.Throw, Projectile = ProjectileKind.Flask, Speed = 15f, Gravity = -9.81f, Zone = ZoneKind.FirePool, ZoneRadius = 2.5f, ZoneDuration = 5f, ZoneTick = 8f,
                        HitEffect = StatusEffectKind.Burn, HitMagnitude = 4f, HitDuration = 2f, DamageType = DamageType.Magical, Flags = AbilityFlags.Flask | AbilityFlags.Fire, Cooldown = 40f, CastTime = 0.2f,
                        Glyph = "FF", Color = bomber, Subclass = 1, Vfx = VfxStyle.Fire, Art = "a flask of rendered corpse oil shattering into a pool of flames"
                    },
                    new AbilityDef
                    {
                        Name = "Bull's Blood", Description = Text("+7 Strength for 15s, then -5 Agility for 10s.", "Strength first. The bill later."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.BullBlood,
                        Magnitude = 7f, Duration = 15f, SecondEffect = StatusEffectKind.Sluggish, SecondMagnitude = 5f, SecondDuration = 10f, Flags = AbilityFlags.Mixture, Cooldown = 60f, CastTime = 0.2f,
                        Glyph = "BB", Color = new Color(0.85f, 0.2f, 0.2f), Subclass = 2, Vfx = VfxStyle.Blood, Art = "a vial of thick dark red blood with a bull's horn stopper"
                    },
                    new AbilityDef
                    {
                        Name = "Quicksilver Mix", Description = Text("+15% action speed for 10s; you lose 1 health a second meanwhile (never below 1).", "Faster. Faster still. Until the heart stops."),
                        Kind = AbilityKind.Buff, Effect = StatusEffectKind.Mercury, Magnitude = 15f, Duration = 10f, SecondEffect = StatusEffectKind.Drain, SecondMagnitude = 1f, SecondDuration = 10f,
                        Flags = AbilityFlags.Mixture, Cooldown = 45f, CastTime = 0.2f, Glyph = "QM", Color = new Color(0.8f, 0.85f, 0.9f), Subclass = 2, Vfx = VfxStyle.Alchemy,
                        Art = "liquid mercury swirling inside a glass vial, silver and gleaming"
                    }
                },
                Perks = new[]
                {
                    Perk("Potion Lore", "Potions last 30% longer.", "The guild threw out the apprentice but kept the training.", PerkEffect.PotionDuration, 0.3f, "a rack of labeled potion bottles on a dusty shelf"),
                    Perk("Provident", "+1 potion in every stack.", "Vials packed in straw do not break.", PerkEffect.PotionStack, 1f, "potion bottles nestled in straw inside a wooden crate"),
                    Perk("Iron Stomach", "Poison hurts you 50% less.", "The master called it spoiled reagents. He called it breakfast.", PerkEffect.PoisonResistance, 0.5f, "a hand raising a cup of green bubbling liquid"),
                    Perk("Reagent Sense", "Search chests and bodies 25% faster.", "Ossarite has a smell. So does gold.", PerkEffect.VeinExpert, 0.25f, "a gloved hand sifting glittering bone dust out of an open chest"),
                    Stats("Steady Pour", "+3 Dexterity.", "Not one drop past the mark.", "a steady hand pouring glowing liquid into a narrow vial", -1, new StatModifier(StatType.Dexterity, 3f)),
                    Perk("Healthy Spirit", "Allies within 6m get +3 Vitality.", "Gave the convicts a strong infusion before every shift.", PerkEffect.VitalityAura, 3f, "a steaming cauldron of herbal infusion with ladle", 0),
                    Perk("Generous Flask", "A healing potion you drink heals allies within 4m for half its effect.", "One flask for everyone.", PerkEffect.GenerousFlask, 0.5f, "a healing potion's glow spreading to several hands", 0),
                    Perk("Calm Hands", "Allies within 6m drink and bandage 20% faster.", "Don't hurry. You'll make it.", PerkEffect.CalmHandsAura, 20f, "steady hands wrapping a bandage around a wound", 0),
                    Perk("Pure Blood", "Every heal of yours, on you or allies, cures poison.", "Drive the poison out first, then patch.", PerkEffect.PureBlood, 1f, "a drop of clean red blood in a clear vial", 0),
                    Perk("Caustic Mix", "Foes caught in your blast take 10% more damage from everyone for 4s.", "Steel takes a blow. Not acid.", PerkEffect.CausticMix, 10f, "acid eating through a steel plate with green smoke", 1),
                    Perk("Strong Charge", "+20% damage of your flasks, blast and fire.", "A pinch is for cowards.", PerkEffect.StrongCharge, 0.2f, "a hand pouring black powder into a flask", 1),
                    Perk("Wide Spread", "Your blasts and pools are 25% wider.", "Ground glass in the flask: the splinters fly farther.", PerkEffect.WideSpread, 0.25f, "glass shards spraying outward from an explosion", 1),
                    Perk("Used to the Roar", "Your own blasts and fire hurt you 50% less (allies get no discount).", "What? Speak up.", PerkEffect.BlastHabit, 0.5f, "a soot-covered face with singed eyebrows and ringing ears", 1),
                    Perk("Accustomed", "Side effects of your mixtures last half as long.", "Poison is a dose. A dose is a habit.", PerkEffect.Accustomed, 0.5f, "veins glowing faintly purple under pale skin", 2),
                    Perk("Double Dose", "Buffs of your mixtures last 50% longer.", "One to try. The second for real.", PerkEffect.DoubleDose, 0.5f, "two vials clinking together in a toast", 2),
                    Stats("Sinewy", "+3 Strength.", "Lean is not weak.", "a lean sinewy forearm with bulging veins gripping a mace", 2, new StatModifier(StatType.Strength, 3f)),
                    Perk("Buzz", "While any of your mixtures works you take 15% less damage.", "Pain is duller in a daze.", PerkEffect.Buzz, 0.15f, "dilated eyes swirling with violet haze", 2)
                },
                Kit = new[] { ("Arming Sword", EquipSlot.Weapon1Main, 1, true), ("Potion of Healing", EquipSlot.Utility1, 2, true), ("Bandage", EquipSlot.Utility2, 2, true), ("Torch", EquipSlot.Utility3, 1, true) },
                Weapons = new[] { WeaponClass.Sword, WeaponClass.Mace, WeaponClass.Dagger, WeaponClass.Staff, WeaponClass.Spear, WeaponClass.Torch }
            };
        }

        /// A burier of the Cathedral of Repose: one wheel of prayers. Spirit is their strength, Knowledge their pace and charges.
        private static ClassDef CreateConfessor()
        {
            Color light = new Color(1f, 0.9f, 0.55f);
            Color mending = new Color(0.6f, 1f, 0.65f);
            Color zeal = new Color(0.95f, 0.65f, 0.3f);
            Color godless = new Color(0.6f, 0.3f, 0.75f);

            return new ClassDef
            {
                Id = 3, Name = "Confessor", IsPlayable = true,Description = "A burier of the Cathedral of Repose: sang the dead of the vein to rest so they would not rise, and gathered the tithe. Came down himself to atone for Mornheim's \"payment of the dead\". One wheel of prayers.",
                Stats = new ClassStats(8, 10, 10, 7, 7, 8), Color = light, Body = Color.white,
                Subclasses = new[]
                {
                    Subclass("Infirmarian", "Heals and shelters the squad. Served the Cathedral's infirmary at the entrance; came down to bury fewer.", mending, "gentle hands glowing with warm light over a wounded chest"),
                    Subclass("Smiter", "A mace against the undead. A temple brother of the graveyard guard, sent down first when the seal broke.", zeal, "a holy mace wreathed in golden light smashing bone"),
                    Subclass("Apostate", "Curses, power paid with his own health. Heard the vein breathe and went to the Sleepers; his prayers are answered, but not by the Cathedral.", godless, "a cracked holy symbol oozing black ichor and violet light")
                },
                Skills = new[]
                {
                    Memory("Prayer Memory", "Hold to open the prayer wheel and ready a prayer; hold RMB with a spellbook or a staff in hand and release to cast. The centre of the wheel returns RMB to the weapon.",
                        "PM", light, "a prayer book with a ring of five golden glowing sigils"),
                    new AbilityDef
                    {
                        Name = "Psalm by Heart", Description = Text("Your next prayer within 10s is read at once.", "This one I know without the book."), Kind = AbilityKind.QuickCast,
                        Duration = 10f, Cooldown = 45f, CastTime = 0.2f, Glyph = "PH", Color = light, Vfx = VfxStyle.Holy, Art = "a priest's lips whispering a psalm with eyes closed, a shut prayer book under the arm"
                    },
                    new AbilityDef
                    {
                        Name = "Absolution", Description = Text("Lift slow, burn, poison and curse off yourself and allies within 3m.", "Whatever it was, it is forgiven."), Kind = AbilityKind.Cleanse,
                        Radius = 3f, Cooldown = 45f, CastTime = 0.4f, Glyph = "Ab", Color = light, Vfx = VfxStyle.Holy,
                        Art = "a silver aspergillum sprinkling glowing droplets of holy water over a bowed head, dark smoke leaving the body"
                    },
                    new AbilityDef
                    {
                        Name = "Hallowed Weapon", Description = Text("For 7s your weapon hits deal 6 more magical damage of light, twice that to the undead.", "Bless the steel. I'll do the rest."),
                        Kind = AbilityKind.WeaponEnchant, Duration = 7f, Cooldown = 28f, CastTime = 0.3f, Magnitude = 6f, Effect = StatusEffectKind.HolyWeapon,
                        Flags = AbilityFlags.Holy, Glyph = "HW", Color = zeal, Subclass = 1, Vfx = VfxStyle.Holy, Art = "a flanged mace blazing with golden holy light"
                    }
                },
                Spells = new[]
                {
                    new AbilityDef
                    {
                        Name = "Minor Healing", Description = Text("The ally under the crosshair within 10m (or you): 15 health at once.", "Hold on."), Kind = AbilityKind.Heal, IsSpell = true, Charges = 4,
                        Cooldown = 1f, CastTime = 0.5f, Magnitude = 15f, Range = 10f, Flags = AbilityFlags.Healing, Glyph = "MH", Color = mending,
                        Vfx = VfxStyle.Heal, Art = "a small warm glow cupped between two hands"
                    },
                    new AbilityDef
                    {
                        Name = "Rest", Description = Text("A strike of light at the one under the crosshair within 15m: 11 magical damage, double to the undead.", "Lie where you lay."), Kind = AbilityKind.TargetEffect,
                        IsSpell = true, Charges = 5, Cooldown = 1f, CastTime = 0.8f, Magnitude = 22f, Range = 15f, Stagger = 0.2f, Flags = AbilityFlags.Holy | AbilityFlags.HalfVsLiving,
                        Glyph = "Re", Color = light, Vfx = VfxStyle.Holy, Art = "a shaft of golden light striking a rising skeleton back into its grave"
                    },
                    new AbilityDef
                    {
                        Name = "Healing Touch", Description = Text("Hold: lay hands on the ally under the crosshair within 1.5m and heal him 2% of health a second for as long as you hold, standing still. Breaks if he steps away.", "Stand up. It's not time yet."), Kind = AbilityKind.HealingTouch, IsSpell = true,
                        Charges = 2, Cooldown = 1f, CastTime = 1f, Magnitude = 2f, PercentHealth = true, Range = 1.5f, Flags = AbilityFlags.Healing, Glyph = "He", Color = mending, Subclass = 0,
                        Vfx = VfxStyle.Heal, Art = "a radiant hand laid on a fallen warrior's forehead, wounds closing"
                    },
                    new AbilityDef
                    {
                        Name = "Circle of Intercession", Description = Text("A 3m circle around you for 6s: allies in it heal 4 health a second.", "Closer. Everyone closer."), Kind = AbilityKind.Zone, IsSpell = true,
                        Charges = 2, Cooldown = 1f, CastTime = 1.2f, Zone = ZoneKind.Sanctuary, ZoneRadius = 3f, ZoneDuration = 6f, ZoneTick = 4f, Flags = AbilityFlags.Healing, Glyph = "CI",
                        Color = mending, Subclass = 0, Vfx = VfxStyle.Heal, Art = "a glowing golden circle of runes on a crypt floor with kneeling figures"
                    },
                    new AbilityDef
                    {
                        Name = "Blessing", Description = Text("The ally under the crosshair (or you): +2 to every attribute for 30s.", "Go. He is watching."), Kind = AbilityKind.Buff, IsSpell = true, Charges = 2,
                        Cooldown = 1f, CastTime = 0.8f, Effect = StatusEffectKind.AllAttributes, Magnitude = 2f, Duration = 30f, Range = 15f, Glyph = "Bl", Color = light, Subclass = 0, Vfx = VfxStyle.Holy,
                        Art = "a priest's hand raised in benediction over a bowed armored head"
                    },
                    new AbilityDef
                    {
                        Name = "Sentence", Description = Text("Your next weapon hit within 10s stuns for 1s.", "In the name of the Cathedral."), Kind = AbilityKind.Buff, IsSpell = true, Charges = 3, Cooldown = 1f,
                        CastTime = 0.5f, Effect = StatusEffectKind.Judgement, Magnitude = 1f, Duration = 10f, Range = 0f, Glyph = "Se", Color = zeal, Subclass = 1, Vfx = VfxStyle.Holy,
                        Art = "a judge's gavel of iron crackling with holy light"
                    },
                    new AbilityDef
                    {
                        Name = "Light of the Cathedral", Description = Text("A flash 3m around you: everyone in it takes 18 magical damage of light; the undead take double and are slowed by 20% for 2s.", "Look. It's the last thing you'll see."),
                        Kind = AbilityKind.AreaDamage, IsSpell = true, Charges = 2, Cooldown = 1f, CastTime = 0.8f, Magnitude = 36f, Radius = 3f, Stagger = 0.3f, HitEffect = StatusEffectKind.Slow,
                        HitMagnitude = 20f, HitDuration = 2f, Flags = AbilityFlags.Holy | AbilityFlags.HalfVsLiving | AbilityFlags.UndeadHitEffect, Glyph = "LC", Color = light, Subclass = 1, Vfx = VfxStyle.Holy,
                        Art = "a blinding burst of cathedral light through stained glass, skeletons recoiling"
                    },
                    new AbilityDef
                    {
                        Name = "Wither", Description = Text("The one under the crosshair within 15m loses 24 health over 6s; you heal for half of it.", "Yours is mine now."), Kind = AbilityKind.TargetEffect,
                        IsSpell = true, Charges = 3, Cooldown = 1f, CastTime = 1.2f, Magnitude = 24f, Duration = 6f, LifeSteal = 0.5f, Range = 15f, Flags = AbilityFlags.Dark, Glyph = "Wi",
                        Color = godless, Subclass = 2, Vfx = VfxStyle.Dark, Art = "a dark red tendril draining life from a withering hand"
                    },
                    new AbilityDef
                    {
                        Name = "Curse", Description = Text("The one under the crosshair: -3 to every attribute for 10s, and cursed.", "May the Sleeper remember your name."), Kind = AbilityKind.TargetEffect, IsSpell = true,
                        Charges = 2, Cooldown = 1f, CastTime = 0.8f, HitEffect = StatusEffectKind.Cursed, HitMagnitude = 3f, HitDuration = 10f, Range = 20f, Flags = AbilityFlags.Dark | AbilityFlags.Curse,
                        Glyph = "Cu", Color = godless, Subclass = 2, Vfx = VfxStyle.Dark, Art = "a violet curse sigil burning on a victim's forehead"
                    },
                    new AbilityDef
                    {
                        Name = "Dark Bolt", Description = Text("A bolt of darkness: 18 magical damage, half as much again to the cursed.", "He doesn't sleep. He reaches."), Kind = AbilityKind.Projectile, IsSpell = true,
                        Charges = 3, Cooldown = 1f, CastTime = 0.8f, Magnitude = 18f, Speed = 25f, Projectile = ProjectileKind.Dark, Stagger = 0.1f, Flags = AbilityFlags.Dark | AbilityFlags.CursedBonus,
                        Glyph = "DB", Color = godless, Subclass = 2, Vfx = VfxStyle.Dark, Art = "a bolt of violet darkness flying from an open black prayer book, whispering faces in its trail"
                    },
                    // Shared prayers added 2026-11-17: appended, since saved wheels keep spells by index.
                    new AbilityDef
                    {
                        Name = "Holy Light", Description = Text("A warm orb of light hangs over the spot under the crosshair within 15m for 60s.", "Let them see where they lie."), Kind = AbilityKind.Zone,
                        IsSpell = true, Ground = true, Charges = 2, Cooldown = 1f, CastTime = 0.6f, Range = 15f, Zone = ZoneKind.HolyLight, ZoneRadius = 1f, ZoneDuration = 60f, Flags = AbilityFlags.Holy,
                        Glyph = "HL", Color = light, Vfx = VfxStyle.Light, Art = "a floating orb of golden light hanging over a dark crypt corridor"
                    },
                    new AbilityDef
                    {
                        Name = "Bind", Description = Text("The one under the crosshair within 15m cannot take a step for 1.5s.", "Stay. The ground has a claim on you."), Kind = AbilityKind.TargetEffect, IsSpell = true,
                        Charges = 2, Cooldown = 1f, CastTime = 0.8f, HitEffect = StatusEffectKind.Root, HitMagnitude = 1f, HitDuration = 1.5f, Range = 15f, Flags = AbilityFlags.Holy, Glyph = "Bi",
                        Color = light, Vfx = VfxStyle.Holy, Art = "golden chains of light rising from the floor around a skeleton's ankles"
                    },
                    new AbilityDef
                    {
                        Name = "Holy Bolt", Description = Text("A bolt of light: 15 magical damage; it throws the undead back.", "Back where you came from."), Kind = AbilityKind.Projectile, IsSpell = true, Charges = 4,
                        Cooldown = 1f, CastTime = 0.6f, Magnitude = 15f, Speed = 30f, Projectile = ProjectileKind.Holy, Push = 4f, Stagger = 0.1f, Flags = AbilityFlags.Holy, Glyph = "HB", Color = light,
                        Vfx = VfxStyle.Holy, Art = "a bolt of golden light flying from a raised prayer book, a skeleton thrown backwards"
                    },
                    // Infirmarian prayers added 2026-11-17: appended, since saved wheels keep spells by index.
                    new AbilityDef
                    {
                        Name = "Transfusion", Description = Text("The ally under the crosshair within 10m gets 30 health; you give 15 of your own. Nothing happens without an ally.", "Take mine. I have enough."),
                        Kind = AbilityKind.Transfusion, IsSpell = true, Charges = 3, Cooldown = 1f, CastTime = 0.8f, Magnitude = 30f, Range = 10f, Flags = AbilityFlags.Healing, Glyph = "Tr",
                        Color = mending, Subclass = 0, Vfx = VfxStyle.Heal, Art = "a thread of red light flowing from a priest's open palm into a wounded ally's chest"
                    },
                    new AbilityDef
                    {
                        Name = "Splint", Description = Text("The ally under the crosshair within 15m (or you): slows and roots fall off and cannot hold him for 8s.", "Walk. The bone will hold."),
                        Kind = AbilityKind.Buff, IsSpell = true, Charges = 2, Cooldown = 1f, CastTime = 0.6f, Effect = StatusEffectKind.Splint, Magnitude = 1f, Duration = 8f, Range = 15f, Glyph = "Sp",
                        Color = mending, Subclass = 0, Vfx = VfxStyle.Heal, Art = "a wooden splint bound with glowing linen around a warrior's shin"
                    }
                },
                Perks = new[]
                {
                    Stats("Firm Faith", "+5 Spirit, -2 Strength.", "The words are the same. The voice is mine.", "a worn holy symbol on a leather cord", -1, new StatModifier(StatType.Spirit, 5f), new StatModifier(StatType.Strength, -2f)),
                    Perk("Requiem", "The undead deal you 12.5% less damage per rank (up to 25%).", "Sleep. You've been sung to rest.", PerkEffect.Requiem, 0.25f, "a candle burning on a skull in a crypt niche"),
                    Perk("Pilgrim", "A spellbook or a staff in hand slows your walk 25% less per rank (up to half as much).", "From the Cathedral to the vein on foot. The book never got heavier.", PerkEffect.Pilgrim, 0.5f,
                        "a lone pilgrim in a dusty cassock walking a mountain road, a heavy prayer book under the arm"),
                    Stats("Scourge", "You take 1 less damage per rank (up to 3) from any source, but never less than 1; a burn or a poison loses as much of its whole damage.", "After the scourge a blade is almost a mercy.",
                        "a knotted leather scourge on a stone floor, a priest's bare back with old scourge marks", -1, new StatModifier(StatType.FlatReduction, 3f)),
                    Stats("Clean Conscience", "+10% debuff reduction per rank (up to +20%): slows, burns, poisons, curses and other harmful effects on you end sooner.", "Nothing sticks to a clean conscience.", "a calm priest with closed eyes, dark smoke sliding off his shoulders like water", -1, new StatModifier(StatType.DebuffReduction, 0.2f)),
                    Stats("Warm Hands", "+2 bonus healing of every healing prayer per rank (up to +6).", "Everything is cold down here. Except the hands.", "hands glowing warm orange over a cold stone slab", 0, new StatModifier(StatType.BonusHealing, 6f)),
                    Perk("Shared Light", "Healing an ally heals you for your bonus healing too.", "What I give comes back to me.", PerkEffect.SharedLight, 1f,
                        "two hands clasped, one giving golden light, the same light flowing back along the arm", 0),
                    Perk("Patience", "+1 charge to healing prayers.", "Pray longer than it hurts.", PerkEffect.Patience, 1f, "an hourglass with glowing golden sand beside a prayer book", 0),
                    Perk("Last Rites", "+5 bonus healing on targets below 25% health.", "Not today. I'm not ready to bury you.", PerkEffect.LastRites, 5f, "a priest holding a dying soldier's hand, light between them", 0),
                    Perk("Heavy Hand", "+5% damage with blunt weapons per rank (up to +15%).", "Bone is not cut. Bone is crushed.", PerkEffect.HeavyHand, 0.15f, "a heavy iron flanged mace resting on a broken skull", 1),
                    Stats("Strength of Faith", "+5 Strength, -2 Knowledge.", "Prayed with a mace in hand. Holds better.", "a muscular arm gripping a mace with a rosary wrapped on the haft", 1,
                        new StatModifier(StatType.Strength, 5f), new StatModifier(StatType.Knowledge, -2f)),
                    Perk("Righteous Wrath", "After you take physical damage your next weapon attack deals 7.5% more physical damage per rank (up to 15%), at most once in 12s.", "You struck. Here's my answer.", PerkEffect.RighteousWrath, 15f, "a priest's furious eyes glowing gold behind a raised mace", 1),
                    Perk("Bone Breaker", "Your weapon hits deal 7.5% more physical damage to the undead per rank (up to 15%).", "They've had their rest. Now they get the mace.", PerkEffect.BoneBreaker, 0.15f, "a flanged mace shattering a skeleton's ribcage into bone shards", 1),
                    Perk("Lingering Curse", "Your curses last 25% longer per rank (up to 50%).", "He forgets nothing.", PerkEffect.LingeringCurse, 0.5f, "a violet curse sigil slowly burning down like a long candle", 2),
                    Perk("Louder in the Dark", "While below half health your prayers deal 7.5% more damage per rank (up to 15%).", "The less life in me, the louder He is.", PerkEffect.DarkVoice, 0.15f, "a gaunt figure screaming prayers with violet light from the mouth", 2),
                    Perk("Rot", "Foes you curse lose 5% physical and 5% magical damage reduction per rank (up to 10%).", "Rot does not choose.", PerkEffect.Rot, 10f, "rotting flesh with violet mould spreading", 2),
                    Perk("Contagion", "When you kill a cursed foe, the curse jumps with the time it had left to the nearest foe within 6m.", "It does not end with you.", PerkEffect.Contagion, 6f,
                        "a violet wisp of a curse leaping from a corpse to a living man's chest", 2),
                    // Appended 2026-11-17: saved builds keep perks by bit index.
                    Perk("Iron Vestments", "You can wear plate armor.", "The Cathedral armed its brothers before it taught them to read.", PerkEffect.PlateWear, 1f,
                        "a priest's white surcoat with a golden sun worn over a steel breastplate"),
                    // Class tree (2026-12-19).
                    Perk("Litany", "+1 charge to every holy prayer.", "Said so often the words wore smooth.", PerkEffect.Litany, 1f, "a long scroll of prayers unrolled down cathedral steps")
                },
                Kit = new[] { ("Morning Star", EquipSlot.Weapon1Main, 1, true), ("Round Shield", EquipSlot.Weapon1Off, 1, true), ("Spellbook", EquipSlot.Weapon2Main, 1, true),
                    ("Campfire Kit", EquipSlot.Utility1, 1, true),
                    ("Bandage", EquipSlot.Utility2, 2, true), ("Torch", EquipSlot.Utility3, 1, true) },
                Tree = new[]
                {
                    Node("minor", TreeNodeKind.Spell, "Minor Healing", 4, 0, null, -1, 1),
                    Node("pmem", TreeNodeKind.Skill, "Prayer Memory", 5, 0, null, -1, 1),
                    Arms("cshield", 6, 0, null, -1, "Shields", "Mastery of shields: Round Shield.", "Round Shield", Mask(WeaponClass.Shield)),
                    Arms("cmace", 7, 0, null, -1, "Blunt Weapons", "Mastery of blunt weapons: Club, Morning Star, Flanged Mace, War Maul.", "Morning Star", Mask(WeaponClass.Mace)),
                    Arms("cmagic", 8, 0, null, -1, "Magic Implements", "Spellbooks and magic staffs: no prayer is read without one. Magical is a trait of the item, not a weapon class.", "Spellbook", ClassConfig.MagicBit),
                    Node("htouch", TreeNodeKind.Spell, "Healing Touch", 1, 1, "pmem", 0, 2),
                    Node("warm", TreeNodeKind.Perk, "Warm Hands", 1, 2, "htouch", 0, 3),
                    Node("transf", TreeNodeKind.Spell, "Transfusion", 1, 3, "warm", 0, 2),
                    Node("shared", TreeNodeKind.Perk, "Shared Light", 0, 4, "transf", 0, 1),
                    Node("blessing", TreeNodeKind.Spell, "Blessing", 2, 4, "transf", 0, 2),
                    Node("lastrites", TreeNodeKind.Perk, "Last Rites", 0, 5, "shared", 0, 1),
                    Node("circle", TreeNodeKind.Spell, "Circle of Intercession", 1, 5, "transf", 0, 1),
                    Node("splint", TreeNodeKind.Spell, "Splint", 2, 5, "blessing", 0, 2),
                    Node("patience", TreeNodeKind.Perk, "Patience", 1, 6, "circle", 0, 1),
                    Node("rest", TreeNodeKind.Spell, "Rest", 6, 1, "pmem", 1, 2),
                    Node("holylight", TreeNodeKind.Spell, "Holy Light", 6, 2, "rest", 1, 2),
                    Node("holybolt", TreeNodeKind.Spell, "Holy Bolt", 6, 3, "holylight", 1, 2),
                    Node("requiem", TreeNodeKind.Perk, "Requiem", 5, 4, "holybolt", 1, 2),
                    Node("bind", TreeNodeKind.Spell, "Bind", 7, 4, "holybolt", 1, 2),
                    Node("bonebreaker", TreeNodeKind.Perk, "Bone Breaker", 5, 5, "requiem", 1, 2),
                    Node("lightcath", TreeNodeKind.Spell, "Light of the Cathedral", 6, 5, "holybolt", 1, 1),
                    Node("litany", TreeNodeKind.Perk, "Litany", 6, 6, "lightcath", 1, 1),
                    Node("curse", TreeNodeKind.Spell, "Curse", 11, 1, "pmem", 2, 2),
                    Node("lingering", TreeNodeKind.Perk, "Lingering Curse", 11, 2, "curse", 2, 2),
                    Node("darkbolt", TreeNodeKind.Spell, "Dark Bolt", 11, 3, "lingering", 2, 2),
                    Node("louder", TreeNodeKind.Perk, "Louder in the Dark", 10, 4, "darkbolt", 2, 2),
                    Node("rot", TreeNodeKind.Perk, "Rot", 12, 4, "darkbolt", 2, 2),
                    Node("wither", TreeNodeKind.Spell, "Wither", 11, 5, "darkbolt", 2, 1),
                    Node("contagion", TreeNodeKind.Perk, "Contagion", 11, 6, "wither", 2, 1),
                    Node("vest", TreeNodeKind.Perk, "Iron Vestments", 3, 2, "cshield", 3, 1),
                    Node("scourge", TreeNodeKind.Perk, "Scourge", 3, 3, "vest", 3, 3),
                    Node("wrath", TreeNodeKind.Perk, "Righteous Wrath", 3, 4, "scourge", 3, 2),
                    Node("strength", TreeNodeKind.Perk, "Strength of Faith", 4, 2, "pmem", 3, 1),
                    Node("heavyhand", TreeNodeKind.Perk, "Heavy Hand", 4, 3, "strength", 3, 3),
                    Node("hallowed", TreeNodeKind.Skill, "Hallowed Weapon", 4, 4, "heavyhand", 3, 2),
                    Node("sentence", TreeNodeKind.Spell, "Sentence", 4, 5, "hallowed", 3, 2),
                    Node("firmfaith", TreeNodeKind.Perk, "Firm Faith", 8, 2, "pmem", 3, 1),
                    Node("pilgrim", TreeNodeKind.Perk, "Pilgrim", 8, 3, "firmfaith", 3, 2),
                    Node("psalm", TreeNodeKind.Skill, "Psalm by Heart", 8, 5, "pilgrim", 3, 2),
                    Node("cleanc", TreeNodeKind.Perk, "Clean Conscience", 9, 2, "cmagic", 3, 2),
                    Node("absol", TreeNodeKind.Skill, "Absolution", 9, 3, "cleanc", 3, 1)
                },
                Branches = new[] { ("Infirmary", "Infirmarian", new Color(0.56f, 0.81f, 0.48f)), ("Judgement", "Smiter", new Color(0.9f, 0.77f, 0.35f)), ("Darkness", "Apostate", new Color(0.65f, 0.55f, 0.94f)), ("Rule", "", new Color(0.8f, 0.75f, 0.59f)) },
                Gate = new[] { "htouch", "rest", "curse" },
                Weapons = new[] { WeaponClass.Torch },
                Focus = CastFocus.Magic
            };
        }

        /// A hunter of the dead forests: the vein's creatures are his game now.
        private static ClassDef CreateHuntsman()
        {
            Color hunt = new Color(0.45f, 0.72f, 0.35f);
            Color marksman = new Color(0.95f, 0.85f, 0.45f);
            Color tracker = new Color(0.55f, 0.85f, 0.9f);
            Color trapper = new Color(0.75f, 0.55f, 0.35f);

            return new ClassDef
            {
                Id = 4, Name = "Huntsman", IsPlayable = true,Description = "A hunter from the dead forests: dust from the spoil heaps poisoned the woods above and the game left. Now his game is the creatures of the vein, and the House of Scales buys the trophies.",
                Stats = new ClassStats(7, 7, 4, 8, 12, 12), Color = hunt, Body = Color.white,
                Subclasses = new[]
                {
                    Subclass("Marksman", "Damage from afar. The last hunter of his village.", marksman, "a longbow at full draw aimed into darkness"),
                    Subclass("Tracker", "Scouting and support, walks first. Led hunts for the lords while there was anything to hunt.", tracker, "fresh footprints in dust lit by a burning arrow"),
                    Subclass("Trapper", "Control. Set snares for wolves; now traps for the dead.", trapper, "a rusted iron bear trap with jagged teeth")
                },
                Skills = new[]
                {
                    new AbilityDef
                    {
                        Name = "Exhale", Description = Text("Your next shot within 10s deals 30% more damage.", "Breathe out. Then let go."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.Exhale, Magnitude = 30f,
                        Duration = 10f, Cooldown = 30f, CastTime = 0.15f, Glyph = "Ex", Color = hunt, Vfx = VfxStyle.Nature, Art = "a hunter's breath misting in cold air as he aims a bow"
                    },
                    new AbilityDef
                    {
                        Name = "Full Quiver", Description = Text("Draw bows and reload crossbows 30% faster for 8s.", "While they stand, shoot."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.QuickReload,
                        Magnitude = 30f, Duration = 8f, Cooldown = 60f, CastTime = 0.15f, Glyph = "FQ", Color = hunt, Vfx = VfxStyle.Nature, Art = "a leather quiver stuffed with fletched arrows"
                    },
                    new AbilityDef
                    {
                        Name = "Armor-Piercing", Description = Text("For 8s your physical attacks have +30% armor penetration.", "Plate is the same hide, just louder."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.ArmorPenetration,
                        Magnitude = 30f, Duration = 8f, Cooldown = 40f, CastTime = 0.15f, Glyph = "AP", Color = marksman, Subclass = 0, Vfx = VfxStyle.Physical,
                        Art = "a bodkin arrowhead punching through a steel breastplate"
                    },
                    new AbilityDef
                    {
                        Name = "Pin Down", Description = Text("Your next shot within 10s slows the target by 40% for 3s.", "The legs. Then take your time."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.PinningShot,
                        Magnitude = 40f, Duration = 10f, Cooldown = 30f, CastTime = 0.15f, Glyph = "PD", Color = marksman, Subclass = 0, Vfx = VfxStyle.Physical,
                        Art = "an arrow pinning a fleeing leg to the ground"
                    },
                    new AbilityDef
                    {
                        Name = "Fire Arrow", Description = Text("Your next shot within 10s is a fire arrow: a body it hits takes 5 magical damage of fire at once and burns for 3s; where it lands it burns and lights the place for 15s.", "Let's see who's breathing there."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.FlareShot, Magnitude = 1f, Duration = 10f, Cooldown = 30f, CastTime = 0.15f, Glyph = "FA", Color = tracker, Subclass = 1, Vfx = VfxStyle.Fire,
                        Art = "a burning arrow stuck in a crypt wall lighting the darkness"
                    },
                    new AbilityDef
                    {
                        Name = "Fresh Trail", Description = Text("For 10s you see on the floor the footprints foes left within 30m over the last 15s, the fresh ones brighter. Not through walls: only where you look.", "Dust doesn't lie."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.Tracking,
                        Magnitude = 30f, Duration = 10f, Cooldown = 45f, CastTime = 0.3f, Glyph = "FT", Color = tracker, Subclass = 1, Vfx = VfxStyle.Nature,
                        Art = "glowing footprints leading across a dusty stone floor"
                    },
                    new AbilityDef
                    {
                        Name = "Hunting Trap", Description = Text("Set a trap at your feet: the first to step in (not you; allies too) takes 15 damage and cannot move for 2s. Up to 2 at once.", "Watch your step. I warned you."),
                        Kind = AbilityKind.Spawn, SpawnPrefab = HuntingTrap, Radius = 0.9f, Cooldown = 20f, CastTime = 0.8f, Glyph = "HT", Color = trapper, Subclass = 2, Vfx = VfxStyle.Physical,
                        Art = "an iron leg-hold trap snapped shut on a skeletal foot"
                    },
                    new AbilityDef
                    {
                        Name = "Hunting Net", Description = Text("Throw a weighted net: the one it hits is slowed by 50% for 3s.", "Won't kill. Won't let go either."), Kind = AbilityKind.Throw,
                        Projectile = ProjectileKind.Net, Speed = 18f, Gravity = -6f, Magnitude = 2f, DamageType = DamageType.Physical, HitEffect = StatusEffectKind.Slow, HitMagnitude = 50f, HitDuration = 3f,
                        Cooldown = 40f, CastTime = 0.2f, Glyph = "HN", Color = trapper, Subclass = 2, Vfx = VfxStyle.Physical, Art = "a weighted rope net flying through the air"
                    },
                    // Class tree (2026-12-19).
                    new AbilityDef
                    {
                        Name = "Trail Ration", Description = Text("Chew on the move: 20 health over 5s, at a walk (slowed by 40%).", "Dried meat. Again."), Kind = AbilityKind.Heal, Magnitude = 20f, Duration = 5f,
                        DamageType = DamageType.Physical, SecondEffect = StatusEffectKind.Slow, SecondMagnitude = 40f, SecondDuration = 5f, Cooldown = 60f, CastTime = 0.3f, Glyph = "TR", Color = hunt,
                        Vfx = VfxStyle.Nature, Art = "a strip of dried meat and a leather water flask"
                    },
                    new AbilityDef
                    {
                        Name = "Caltrops", Description = Text("Scatter spikes on a 2m patch for 10s: whoever walks on them is slowed by 30% and loses 2 health a second.", "Mind your feet."), Kind = AbilityKind.Zone,
                        Ground = true, Range = 4f, Zone = ZoneKind.Frost, ZoneRadius = 2f, ZoneDuration = 10f, ZoneTick = 2f, HitEffect = StatusEffectKind.Slow, HitMagnitude = 30f, HitDuration = 0.6f,
                        DamageType = DamageType.Physical, Cooldown = 30f, CastTime = 0.4f, Glyph = "Ca", Color = trapper, Vfx = VfxStyle.Physical, Art = "iron caltrops scattered over a stone floor"
                    },
                    // The spear branch (2026-12-26).
                    new AbilityDef
                    {
                        Name = "Backstep", Description = Text("Hop 3.5m straight back, facing the foe. No armor against the blow: be gone before it lands.", "Let him cut the air."), Kind = AbilityKind.Dash,
                        Magnitude = 3.5f, Duration = 0.22f, Flags = AbilityFlags.Instant, Cooldown = 14f, Glyph = "BS", Color = trapper, Vfx = VfxStyle.Physical, Art = "a boot kicking off the stone floor backwards"
                    },
                    new AbilityDef
                    {
                        Name = "Spear Throw", Description = Text("Throw the spear or pitchfork out of your hands: a hit deals 20% more damage than an ordinary blow. The weapon stays where it lands, pick it up.", "Now go and fetch it."),
                        Kind = AbilityKind.WeaponThrow, Magnitude = 20f, Flags = AbilityFlags.RequiresSpear, Cooldown = 30f, CastTime = 0.15f, Glyph = "ST", Color = trapper, Vfx = VfxStyle.Physical,
                        Art = "a boar spear flying through the dark"
                    },
                    new AbilityDef
                    {
                        Name = "Double Shot", Description = Text("Your next shot within 10s looses two arrows or bolts side by side; the second deals half damage. Spends one.", "One for the eye, one for luck."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.DoubleShot, Magnitude = 50f, Duration = 10f, Cooldown = 35f, CastTime = 0.15f, Glyph = "DS", Color = marksman, Vfx = VfxStyle.Physical, Art = "two arrows flying side by side"
                    }
                },
                Perks = new[]
                {
                    Perk("Beast Habit", "+5% damage to monsters (not to players) per rank (up to +15%).", "A beast is a beast, however much stone grows in it.", PerkEffect.BeastHabit, 0.15f, "a hunter's skinning knife beside a spider's crystal-grown leg"),
                    Stats("Knack", "Reload crossbows and nock arrows 5% faster per rank (up to 10%).", "The hand remembers. The head may sleep.", "fingers nocking an arrow in one fluid motion", -1, new StatModifier(StatType.ReloadSpeed, 10f)),
                    Stats("Forest Hardened", "+1 Agility per rank (up to +3).", "Thirty winters after deer through windfall.", "a hunter leaping over a fallen dead tree", -1, new StatModifier(StatType.Agility, 3f)),
                    Stats("Lean Winters", "+1 Vitality per rank (up to +3).", "Ate bark one year. Still here.", "a lean hunter by a small fire in the snow", -1, new StatModifier(StatType.Vitality, 3f)),
                    Stats("Clean Kill", "+5% damage of ranged hits on the head per rank (up to +10%).", "One hole. The hide stays whole.", "an arrow lodged in the eye socket of a skull target", -1, new StatModifier(StatType.HeadshotDamage, 0.1f)),
                    Stats("Taut String", "+5% damage of ranged weapons per rank (up to +15%).", "Grandfather's bow. My string.", "a bowstring pulled taut, creaking", 0, new StatModifier(StatType.RangedDamageBonus, 0.15f)),
                    Perk("Long Shot", "Shots hit harder with distance: up to +10% per rank (up to +20%) at 20m and beyond.", "Closer is for butchers.", PerkEffect.LongShot, 0.2f, "a distant target seen down the shaft of an arrow", 0),
                    Perk("Flat Shot", "Your arrows and bolts fly 15% faster: less lead, less drop at range. The damage stays the same.", "No arc. No time to duck.", PerkEffect.FlatShot, 0.15f, "an arrow flying flat and fast", 0),
                    Stats("Steady Hand", "+1 Dexterity per rank (up to +3).", "Don't shake. He doesn't.", "a perfectly still hand on a crossbow trigger", 0, new StatModifier(StatType.Dexterity, 3f)),
                    Perk("Cat's Eye", "Your torch lights 50% farther.", "Nights are darker in the woods. Used to it.", PerkEffect.CatEye, 0.5f, "a glowing feline eye reflecting torchlight in darkness", 1),
                    Perk("Trap Sense", "Traps hurt you 25% less per rank (up to 50%).", "The same snare, only of stone.", PerkEffect.TrapSense, 0.5f, "a hand carefully lifting a tripwire in a dungeon corridor", 1),
                    Perk("Vein Expert", "Search chests and bodies 15% faster per rank (up to 30%).", "Skin it quick, before they come.", PerkEffect.VeinExpert, 0.3f, "hands rummaging through an opened ironbound chest", 1),
                    Perk("Hunter's Mark", "Your hits mark the target for 5s: everyone deals 5% more damage to it.", "That one. The lame one.", PerkEffect.HuntersMark, 5f, "a red hunter's sigil painted on a target", 1),
                    Perk("Heavy Jaws", "Your trap holds 0.5s longer per rank (up to 1s).", "The wolf chewed off its paw. These won't.", PerkEffect.HeavyJaws, 1f, "massive iron jaws of a trap with thick springs", 2),
                    Perk("Poisoned Teeth", "Whoever steps into your trap is poisoned for 4s.", "Wolfsbane. The dead don't care, the living have enough.", PerkEffect.PoisonTeeth, 4f, "trap teeth smeared with dark green poison", 2),
                    Perk("Iron Stock", "+1 trap on the ground at once.", "Carries half a pood of iron on his back.", PerkEffect.IronStock, 1f, "a pack loaded with chains and iron traps", 2),
                    Perk("Prey in the Snare", "+5% damage to rooted and slowed targets per rank (up to +15%).", "Caught? Don't struggle.", PerkEffect.SnaredPrey, 0.15f, "a creature tangled in a net struggling", 2),
                    // Class tree (2026-12-19).
                    new PerkDef("Spear Training", Text("+2% action speed and +2% spear damage per rank (up to +6% and +6%).", "Keep them at the length of the shaft."),
                        new StatModifier(StatType.ActionSpeed, 6f)) { Effect = PerkEffect.SpearTraining, Value = 0.06f, Art = "a hunting spear with a crossbar braced against the ground" },
                    Perk("Skinner", "+5% dagger damage per rank (up to +15%).", "Skin it quick.", PerkEffect.ShortBlade, 0.15f, "a short skinning knife on a stretched hide"),
                    Perk("Field Dressing", "You bandage 25% faster per rank (up to 50%).", "Tight, twice round, on you go.", PerkEffect.FieldDressing, 0.5f, "a rolled linen bandage"),
                    Perk("Barbed Teeth", "Your trap opens a bleed: 2 damage a second for 3s per rank (up to 6s).", "The teeth are filed backwards.", PerkEffect.BarbedTeeth, 12f, "barbed iron teeth of a trap, dark with blood"),
                    // Class tree, second pass (2026-12-26): Knack split in two. New perks go last: saved builds keep perk numbers.
                    Stats("Quick Draw", "Draw bows 5% faster per rank (up to 10%).", "Back to the ear before he turns.", "a hand pulling a bowstring back to the ear", -1, new StatModifier(StatType.DrawSpeed, 10f)),
                    // The spear branch (2026-12-26).
                    Perk("Sure Footing", "Spear and pitchfork attacks slow you 20% less per rank (up to 40%).", "Strike on the move, or be moved.", PerkEffect.SureFooting, 0.4f, "a boot planted firmly on wet stone"),
                    Perk("Counter-Thrust", "For 2s after a Backstep your first spear or pitchfork hit deals 10% more damage per rank (up to +20%).", "He missed. You won't.", PerkEffect.CounterThrust, 20f, "a spear thrust past a missed blade"),
                    Perk("Nimble Feet", "A spear or pitchfork hit takes 1s per rank (up to 2s) off the running cooldown of Backstep.", "In, out, in again.", PerkEffect.NimbleFeet, 2f, "light boots stepping back"),
                    Perk("Through and Through", "Your spear and pitchfork hits have +20% armor penetration.", "In at the chest, out at the back.", PerkEffect.ThroughAndThrough, 0.2f, "a spearhead driven through a plate"),
                    // Class tree, the rest of the mockup (2026-12-26).
                    Perk("Soft Landing", "Falls hurt you 20% less per rank (up to 40%). A chasm still kills.", "Knees, then shoulder.", PerkEffect.SoftLanding, 0.4f, "a hunter landing on bent knees"),
                    Perk("Keen Ear", "You hear the steps and shots of foes and the doors 15% farther per rank (up to +30%).", "Two of them. One limps.", PerkEffect.KeenEar, 0.3f, "an ear turned to a sound in the dark"),
                    Perk("Ambush", "After 1s crouching still, your first shot or blow deals 10% more damage per rank (up to +20%).", "Wait for it to drink.", PerkEffect.Ambush, 20f, "eyes watching from behind a stone")
                },
                Kit = new[] { ("Crossbow", EquipSlot.Weapon1Main, 1, true), ("Poniard", EquipSlot.Weapon2Main, 1, true), ("Veinworker Hood", EquipSlot.Head, 1, true),
                    ("Throwing Knife", EquipSlot.Utility1, 2, true), ("Bandage", EquipSlot.Utility2, 2, true), ("Torch", EquipSlot.Utility3, 1, true), ("Crossbow Bolts", EquipSlot.Head, 20, false) },
                Tree = new[]
                {
                    Arms("bow", 4, 0, null, -1, "Bows", "Mastery of bows: Recurve Bow.", "Recurve Bow", Mask(WeaponClass.Bow)),
                    Arms("xbow", 5, 0, null, -1, "Crossbows", "Mastery of crossbows.", "Crossbow", Mask(WeaponClass.Crossbow)),
                    Node("exhale", TreeNodeKind.Skill, "Exhale", 6, 0, null, -1, 1),
                    Arms("hdagger", 7, 0, null, -1, "Daggers", "Mastery of daggers: Misericorde, Poniard, for when it comes to that.", "Poniard", Mask(WeaponClass.Dagger)),
                    Node("knack", TreeNodeKind.Perk, "Knack", 1, 1, "xbow", 0, 2),
                    Node("taut", TreeNodeKind.Perk, "Taut String", 1, 2, "knack", 0, 3),
                    Node("ap", TreeNodeKind.Skill, "Armor-Piercing", 1, 3, "taut", 0, 2),
                    Node("longshot", TreeNodeKind.Perk, "Long Shot", 0, 4, "ap", 0, 2),
                    Node("cleankill", TreeNodeKind.Perk, "Clean Kill", 2, 4, "ap", 0, 2),
                    Node("pindown", TreeNodeKind.Skill, "Pin Down", 1, 5, "ap", 0, 2),
                    Node("doubleshot", TreeNodeKind.Skill, "Double Shot", 2, 5, "cleankill", 0, 2),
                    Node("flatshot", TreeNodeKind.Perk, "Flat Shot", 1, 6, "pindown", 0, 1),
                    Node("keenear", TreeNodeKind.Perk, "Keen Ear", 6, 1, "exhale", 1, 2),
                    Node("beast", TreeNodeKind.Perk, "Beast Habit", 6, 2, "keenear", 1, 3),
                    Node("firearrow", TreeNodeKind.Skill, "Fire Arrow", 6, 3, "beast", 1, 2),
                    Node("trapsense", TreeNodeKind.Perk, "Trap Sense", 5, 4, "firearrow", 1, 2),
                    Node("vein", TreeNodeKind.Perk, "Vein Expert", 7, 4, "firearrow", 1, 2),
                    Node("freshtrail", TreeNodeKind.Skill, "Fresh Trail", 6, 5, "firearrow", 1, 2),
                    Node("softlanding", TreeNodeKind.Perk, "Soft Landing", 5, 5, "trapsense", 1, 2),
                    Node("ambush", TreeNodeKind.Perk, "Ambush", 7, 5, "vein", 1, 2),
                    Node("mark", TreeNodeKind.Perk, "Hunter's Mark", 6, 6, "freshtrail", 1, 1),
                    Node("prey", TreeNodeKind.Perk, "Prey in the Snare", 12, 4, "backstep", 2, 3),
                    Node("lean", TreeNodeKind.Perk, "Lean Winters", 10, 2, "spear", 2, 3),
                    Arms("ironcap", 12, 2, "spear", 2, "Iron Cap", "You can wear light plate helmets, such as the Cervelliere. Heavy closed helmets stay out of reach.", "Cervelliere", ClassConfig.LightHelmetBit),
                    Node("trap", TreeNodeKind.Skill, "Hunting Trap", 9, 3, "hdagger", 3, 2),
                    Node("surefoot", TreeNodeKind.Perk, "Sure Footing", 10, 3, "lean", 2, 2),
                    Node("counterthrust", TreeNodeKind.Perk, "Counter-Thrust", 10, 4, "backstep", 2, 2),
                    Node("nimblefeet", TreeNodeKind.Perk, "Nimble Feet", 10, 5, "counterthrust", 2, 2),
                    Node("spearthrow", TreeNodeKind.Skill, "Spear Throw", 11, 5, "backstep", 2, 2),
                    Node("net", TreeNodeKind.Skill, "Hunting Net", 12, 5, "prey", 2, 2),
                    Node("through", TreeNodeKind.Perk, "Through and Through", 11, 6, "spearthrow", 2, 1),
                    Node("forest", TreeNodeKind.Perk, "Forest Hardened", 4, 2, "exhale", 3, 3),
                    Node("quiver", TreeNodeKind.Skill, "Full Quiver", 4, 3, "forest", 3, 2),
                    Node("steadyhand", TreeNodeKind.Perk, "Steady Hand", 8, 2, "exhale", 3, 3),
                    Node("ration", TreeNodeKind.Skill, "Trail Ration", 8, 4, "steadyhand", 3, 2),
                    Arms("spear", 11, 1, "hdagger", 2, "Spears and Forks", "Mastery of spears and pitchforks. The halberd and other heavy polearms stay out of reach.", "Spear", Mask(WeaponClass.Spear)),
                    Node("speartraining", TreeNodeKind.Perk, "Spear Training", 11, 2, "spear", 2, 3),
                    Node("skinner", TreeNodeKind.Perk, "Skinner", 3, 2, "hdagger", 3, 3),
                    Node("fielddressing", TreeNodeKind.Perk, "Field Dressing", 3, 3, "skinner", 3, 2),
                    Node("quickdraw", TreeNodeKind.Perk, "Quick Draw", 2, 1, "bow", 0, 2),
                    // Last on purpose: builds saved with the trap branch hold Prey in the Snare without it and start over (FitTree).
                    Node("backstep", TreeNodeKind.Skill, "Backstep", 11, 3, "speartraining", 2, 2)
                },
                Branches = new[] { ("Shot", "Marksman", new Color(0.88f, 0.45f, 0.23f)), ("Trail", "Tracker", new Color(0.56f, 0.81f, 0.48f)), ("Spear", "Spearman", new Color(0.42f, 0.76f, 0.9f)), ("Trade", "", new Color(0.8f, 0.75f, 0.59f)) },
                Gate = new[] { "knack", "keenear", "spear" },
                Weapons = new[] { WeaponClass.Torch }
            };
        }

        /// A grave robber: the Cathedral chased him off every churchyard; in the vein the same work pays. No stealth in the game.
        private static ClassDef CreateKnave()
        {
            Color shade = new Color(0.55f, 0.6f, 0.55f);
            Color assassin = new Color(0.85f, 0.25f, 0.3f);
            Color venom = new Color(0.5f, 0.85f, 0.3f);
            Color thrower = new Color(0.8f, 0.8f, 0.85f);

            return new ClassDef
            {
                Id = 5, Name = "Knave", IsPlayable = false,Description = "A grave robber: the Cathedral chased him off every churchyard and threatened the stake. The vein is the biggest graveyard in the world, and here the same work pays. Takes what the dead wear.",
                Stats = new ClassStats(6, 6, 4, 8, 13, 13), Color = shade, Body = Color.white,
                Subclasses = new[]
                {
                    Subclass("Assassin", "One target: open it fast, finish it fast. Cut churchyard watchmen at night.", assassin, "a thin stiletto dripping blood in moonlight"),
                    Subclass("Poisoner", "Lingering damage and weakness with poison. Poisoned rats in the crypts, then rival grave robbers.", venom, "a skull-stoppered vial of green poison"),
                    Subclass("Thrower", "Damage with belt knives and axes. Hit the watchdogs with knives over the churchyard fence.", thrower, "a fan of throwing knives in flight")
                },
                Skills = new[]
                {
                    new AbilityDef
                    {
                        Name = "Blade Venom", Description = Text("For 20s your weapon hits poison the target for 3s.", "Rat poison from the watch hut. Enough for people too."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.VenomBlade, Magnitude = 3f, Duration = 20f, Cooldown = 50f, CastTime = 0.3f, Glyph = "BV", Color = venom, Vfx = VfxStyle.Poison,
                        Art = "green venom dripping along a dagger's edge"
                    },
                    new AbilityDef
                    {
                        Name = "Take to Your Heels", Description = Text("+20% move speed for 6s.", "The watchman woke. Run."), Kind = AbilityKind.Buff, Effect = StatusEffectKind.Haste, Magnitude = 20f,
                        Duration = 6f, Cooldown = 45f, CastTime = 0.1f, Glyph = "TH", Color = shade, Vfx = VfxStyle.Smoke, Art = "a cloaked figure sprinting away past gravestones, dust trailing"
                    },
                    new AbilityDef
                    {
                        Name = "Open Up", Description = Text("Your next weapon hit within 10s ignores armor and deals 30% more damage.", "Between the plates. Like a coffin lid."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.Expose, Magnitude = 30f, Duration = 10f, Cooldown = 40f, CastTime = 0.15f, Glyph = "OU", Color = assassin, Subclass = 0, Vfx = VfxStyle.Blood,
                        Art = "a stiletto sliding between two plates of armor"
                    },
                    new AbilityDef
                    {
                        Name = "Finish Him", Description = Text("Within 10s your next weapon hit on a foe below 40% health deals double damage.", "Don't torment. Finish."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.Execute, Magnitude = 2f, Duration = 10f, Cooldown = 30f, CastTime = 0.15f, Glyph = "FH", Color = assassin, Subclass = 0, Vfx = VfxStyle.Blood,
                        Art = "a dagger poised over the throat of a fallen wounded enemy"
                    },
                    new AbilityDef
                    {
                        Name = "Venom Bubble", Description = Text("Throw a flask that breaks on impact: a poison cloud 3m wide for 5s poisons everyone in it, allies too.", "Don't breathe. Free advice."),
                        Kind = AbilityKind.Throw, Projectile = ProjectileKind.Poison, Speed = 15f, Gravity = -9.81f, Zone = ZoneKind.PoisonCloud, ZoneRadius = 3f, ZoneDuration = 5f,
                        HitEffect = StatusEffectKind.Poison, HitMagnitude = 4f, HitDuration = 2f, Flags = AbilityFlags.Poison, Cooldown = 40f, CastTime = 0.2f, Glyph = "VB", Color = venom,
                        Subclass = 1, Vfx = VfxStyle.Poison, Art = "a glass bubble of green gas bursting into a toxic cloud"
                    },
                    new AbilityDef
                    {
                        Name = "Dead Root", Description = Text("Your next weapon hit within 10s poisons hard: 18 damage over 6s and a 20% slow.", "Grows on graves. Guess what it feeds on."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.DeadRoot, Magnitude = 18f, Duration = 10f, Flags = AbilityFlags.Poison, Cooldown = 30f, CastTime = 0.2f, Glyph = "DR", Color = venom, Subclass = 1,
                        Vfx = VfxStyle.Poison, Art = "a black gnarled root growing from a grave, oozing poison"
                    },
                    new AbilityDef
                    {
                        Name = "Spare Knife", Description = Text("+2 Throwing Knives into your belt (not over the stack).", "There's always another. In the boot."), Kind = AbilityKind.GiveItem, Item = "Throwing Knife",
                        Magnitude = 2f, Cooldown = 60f, CastTime = 0.3f, Glyph = "SK", Color = thrower, Subclass = 2, Vfx = VfxStyle.Physical, Art = "a throwing knife pulled from a boot sheath"
                    },
                    new AbilityDef
                    {
                        Name = "Knife Fan", Description = Text("Your next knife throw within 10s flies as a fan of 3 knives (one is spent).", "One of them will find it."), Kind = AbilityKind.Buff,
                        Effect = StatusEffectKind.KnifeFan, Magnitude = 3f, Duration = 10f, Cooldown = 30f, CastTime = 0.15f, Glyph = "KF", Color = thrower, Subclass = 2, Vfx = VfxStyle.Physical,
                        Art = "three throwing knives fanned out between fingers"
                    }
                },
                Perks = new[]
                {
                    Perk("Knows Where to Look", "Search bodies 50% faster (not chests).", "Rings on the fingers. Coins in the mouth.", PerkEffect.GraveSense, 0.5f, "a hand pulling a ring off a skeletal finger"),
                    Stats("Light-Footed", "+5% move speed.", "With a shovel, at a run. Without, faster still.", "a soft leather boot stepping silently on a gravestone", -1, new StatModifier(StatType.MoveSpeed, 15f)),
                    Stats("Nimble Fingers", "+3 Dexterity.", "Take the ring without waking the widow.", "nimble fingers picking a lock", -1, new StatModifier(StatType.Dexterity, 3f)),
                    Perk("Graveyard Feet", "Traps hurt you 30% less.", "Every churchyard has a spring-gun.", PerkEffect.TrapSense, 0.3f, "a soft boot stepping carefully over a tripwire between graves"),
                    Stats("Gallows Luck", "+3 Vitality.", "The rope broke. Twice.", "a frayed noose rope snapped in half", -1, new StatModifier(StatType.Vitality, 3f)),
                    Perk("First Blood", "+40% damage of the first hit on a foe at full health.", "The first is the one that matters. The second is to be sure.", PerkEffect.FirstBlood, 0.4f, "a single drop of blood falling from a blade tip", 0),
                    Perk("Short Blade", "+15% damage with daggers and throwing knives.", "Long ones are for duels. Short ones for work.", PerkEffect.ShortBlade, 0.15f, "a short curved dagger with a worn grip", 0),
                    Perk("For the Throat", "+20% damage of hits on the head.", "A watchman screams once. If he gets to.", PerkEffect.Throat, 0.2f, "a blade at an exposed throat", 0),
                    Perk("Clean Work", "A kill cuts the current cooldowns of your skills by 5s.", "One less. Next.", PerkEffect.CleanWork, 5f, "a dagger wiped clean on a cloth", 0),
                    Perk("Thick Venom", "Your poison lasts 2s longer.", "Brew slowly. Kill slowly too.", PerkEffect.ThickVenom, 2f, "thick green venom stretching between two fingers", 1),
                    Perk("Caustic Venom", "+25% damage of your poison.", "Rats die at once. People slower. Fixed that.", PerkEffect.CausticVenom, 0.25f, "a vial of bubbling acid-green poison", 1),
                    Perk("Weakness", "Foes you poison deal 10% less damage.", "The hand still holds the knife. Not firmly.", PerkEffect.Weakness, 10f, "a trembling hand dropping a sword", 1),
                    Perk("Rotten Blood", "Foes you poison heal half as well.", "Bandage it. Won't help.", PerkEffect.RotBlood, 50f, "dark rotten blood seeping through a bandage", 1),
                    Perk("Bundle of Knives", "+2 throwing weapons in every belt stack.", "One for the dog. The rest for the master.", PerkEffect.KnifeBundle, 2f, "a leather bandolier full of throwing knives", 2),
                    Perk("True Throw", "+15% damage of throwing weapons.", "Over the fence, in the dark, in the eye.", PerkEffect.TrueThrow, 0.15f, "a throwing axe embedded in a skull", 2),
                    Perk("Quick Hand", "Throwing weapons are thrown 25% faster.", "While you aim, I've already thrown.", PerkEffect.QuickThrow, 0.25f, "a blurred hand releasing a knife", 2),
                    Perk("Oiled Blades", "Blade Venom poisons with throwing weapons too.", "A scratch is enough.", PerkEffect.OiledBlades, 1f, "throwing knives coated in green poison oil", 2)
                },
                Kit = new[] { ("Arming Sword", EquipSlot.Weapon1Main, 1, true), ("Veinworker Hood", EquipSlot.Head, 1, true), ("Throwing Knife", EquipSlot.Utility1, 2, true), ("Lockpick", EquipSlot.Utility2, 1, true),
                    ("Bandage", EquipSlot.Utility3, 2, true), ("Torch", EquipSlot.Utility4, 1, true) },
                Weapons = new[] { WeaponClass.Sword, WeaponClass.Dagger, WeaponClass.Crossbow, WeaponClass.Bow, WeaponClass.Spear, WeaponClass.Torch }
            };
        }

        /// Effect line and the flavor quote under it.
        private static string Text(string effect, string flavor)
        {
            return $"{effect}\n<i><color=#a89f8a>\"{flavor}\"</color></i>";
        }

        private static SubclassDef Subclass(string name, string description, Color color, string art)
        {
            return new SubclassDef { Name = name, Description = description, Color = color, Art = art };
        }

        private static int Mask(params WeaponClass[] classes)
        {
            int mask = 0;

            foreach (WeaponClass weaponClass in classes)
                mask |= 1 << (int)weaponClass;

            return mask;
        }

        private static TreeNodeDef Node(string id, TreeNodeKind kind, string entry, int x, int tier, string parent, int branch, int ranks)
        {
            return new TreeNodeDef { Id = id, Kind = kind, Entry = entry, X = x, Tier = tier, Parent = parent, Branch = branch, Ranks = ranks };
        }

        /// Weapon mastery node: opens the weapon classes of the mask; the icon is the item's.
        private static TreeNodeDef Arms(string id, int x, int tier, string parent, int branch, string name, string text, string item, int mask)
        {
            return new TreeNodeDef { Id = id, Kind = TreeNodeKind.Weapon, WeaponMask = mask, X = x, Tier = tier, Parent = parent, Branch = branch, Name = name, Text = text, Icon = item };
        }

        /// A node whose mechanics are not in the game yet: shown in the tree, not learnable, its children reachable through it.
        private static TreeNodeDef Soon(string id, TreeNodeKind shape, int x, int tier, string parent, int branch, int ranks, string name, string text, string icon)
        {
            return new TreeNodeDef { Id = id, Kind = TreeNodeKind.Pending, Shape = shape, X = x, Tier = tier, Parent = parent, Branch = branch, Ranks = ranks, Name = name, Text = text, Icon = icon };
        }

        private static PerkDef Perk(string name, string effect, string flavor, PerkEffect perk, float value, string art, int subclass = -1, PerkEffect second = PerkEffect.None, float secondValue = 0f)
        {
            return new PerkDef(name, Text(effect, flavor)) { Effect = perk, Value = value, Art = art, Subclass = subclass, SecondEffect = second, SecondValue = secondValue };
        }

        private static PerkDef Stats(string name, string effect, string flavor, string art, int subclass, params StatModifier[] modifiers)
        {
            return new PerkDef(name, Text(effect, flavor), modifiers) { Art = art, Subclass = subclass };
        }

        /// A spell memory opens the wheel it names (1 or 2); with none named it opens the wheel of the skill slot it sits in and fits both slots.
        private static AbilityDef Memory(string name, string description, string glyph, Color color, string art, int wheel = 0)
        {
            return new AbilityDef { Name = name, Description = description, Kind = AbilityKind.SpellMemory, Magnitude = wheel, Cooldown = 0f, Glyph = glyph, Color = color, Art = art };
        }
    }
}
