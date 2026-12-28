using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    internal sealed class ItemDef
    {
        public string Name;
        public ItemKind Kind;
        public int Width = 1;
        public int Height = 1;
        public int Stack = 1;
        public int Value = 10;
        public Color Color = Color.white;
        public string Glyph = "?";
        public ItemRarity Rarity = ItemRarity.Common;
        public bool RollsRarity;
        public string Description = string.Empty;
        /// Material whose handling sounds the item plays (CombatSoundBuilder.LoadItemSet); null = none or the weapon's own.
        public string Sounds;
        public List<StatModifier> Modifiers = new();
        /// Its own stat at Common, scaled by the rarity (DD-042).
        public StatModifier Native;

        public string WeaponPrefix;
        /// Main weapons: the catalog entry fought with per shield in the off hand, by ShieldIndex. Shields: which one they are.
        public string[] ShieldPrefixes;
        public int ShieldIndex;
        public WeaponClass WeaponClass;
        public bool TwoHanded;
        public bool OffHand;
        public float MovePenalty;
        public float LightRange;
        public bool IsFocus;
        public string[] Ammo;

        public EquipSlot Slot;
        public ArmorType ArmorType;
        public float Armor;
        public float MagicResist;
        public ArmorVisual Visual;
        /// A plate helmet the Iron Cap node opens to a class that wears no plate.
        public bool LightHelmet;
        /// Outfit pieces: the skinned parts of the character model they show, the cloth material and the set. Outfit pieces
        /// and weapons: the classes that may use them (null = everyone).
        public OutfitPart[] Parts;
        public string Material;
        public string Set;
        /// The mesh of a wardrobe piece in the FBX of its set.
        public string Mesh;
        public string[] Classes;
        /// Classes that wield a weapon without mastery of its weapon class.
        public string[] OpenTo;

        public ConsumableEffect Effect;
        public float Magnitude;
        public float Duration;
        public float UseTime = 1f;

        public UtilityKind Utility;
        public int Damage;

        /// Belt pouches: bag cells they add.
        public int Cells;
        /// Coin purses: coins they hold.
        public int CoinCapacity;
    }

    internal sealed class AbilityDef
    {
        public string Name;
        public string Description;
        public AbilityKind Kind;
        public bool IsSpell;
        public int Charges = 1;
        public float Cooldown = 20f;
        public float CastTime;
        public float Magnitude;
        public float Duration;
        public float Radius;
        public StatusEffectKind Effect;
        public DamageType DamageType = DamageType.Magical;
        public float Speed = 26f;
        public float Gravity;
        public int Count = 1;
        public float Spread;
        public ProjectileKind Projectile = ProjectileKind.Magic;
        public StatusEffectKind HitEffect;
        public float HitMagnitude;
        public float HitDuration;
        public Color Color = Color.white;
        public string Glyph = "*";
        /// Symbol of DungeonAbilityIconBuilder; null picks one by the ability kind.
        public string Icon;
        public int HealthCost;
        public float LifeSteal;
        public string SpawnPrefab;
        public float Stagger;
        /// Owning subclass, -1 for the whole class.
        public int Subclass = -1;
        public int ResourceCost;
        public float StackBonus;
        public bool OnAlly;
        public float Cone;
        public float Push;
        public float Range = 20f;
        public float AuraTime;
        public bool Ground;
        public StatusEffectKind SecondEffect;
        public float SecondMagnitude;
        public float SecondDuration;
        public bool PercentHealth;
        public AbilityFlags Flags;
        public ZoneKind Zone;
        public float ZoneRadius;
        public float ZoneDuration;
        public float ZoneDelay;
        public float ZoneTick;
        public float Channel;
        public float HealthCostPercent;
        /// Item name for GiveItem.
        public string Item;
        public VfxStyle Vfx;
        /// What the icon shows, for the icon generator.
        public string Art;
    }

    internal sealed class PerkDef
    {
        public string Name;
        public string Description;
        public StatModifier[] Modifiers;
        /// Symbol of DungeonAbilityIconBuilder; null picks one by the first modifier.
        public string Icon;
        /// Icon colour; the class colour when not set.
        public Color? Color;
        /// Owning subclass, -1 for the whole class.
        public int Subclass = -1;
        /// The modifiers count once per stack of the subclass resource.
        public bool PerStack;
        public PerkEffect Effect;
        public float Value;
        public PerkEffect SecondEffect;
        public float SecondValue;
        /// What the icon shows, for the icon generator.
        public string Art;

        public PerkDef(string name, string description, params StatModifier[] modifiers)
        {
            Name = name;
            Description = description;
            Modifiers = modifiers;
        }
    }

    internal sealed class SubclassDef
    {
        public string Name;
        public string Description;
        public Color Color;
        public string Resource;
        public int ResourceMax;
        public ResourceSource Sources;
        public float Decay = 8f;
        public string Art;
    }

    /// A node of the class tree: Kind and Entry (the name of the perk, skill or spell) say what it teaches; a weapon node opens
    /// WeaponMask, a pending one shows Name and Text in the shape of Shape. Parent is the Id of the node to learn first (null for a root).
    internal sealed class TreeNodeDef
    {
        public string Id;
        public TreeNodeKind Kind;
        public string Entry;
        public int WeaponMask;
        public TreeNodeKind Shape;
        public int X;
        public int Tier;
        public string Parent;
        public int Branch = -1;
        public int Ranks = 1;
        public string Name;
        public string Text;
        /// Painted icon name of a weapon or pending node (an item name for a weapon node).
        public string Icon;
    }

    internal sealed class ClassDef
    {
        /// The class tree (Docs/02_Gameplay/ClassTree/trees.js); empty for a class without one.
        public TreeNodeDef[] Tree = System.Array.Empty<TreeNodeDef>();
        public (string name, string title, Color color)[] Branches = System.Array.Empty<(string, string, Color)>();
        /// Ids of the first picks that open the rest of the tree.
        public string[] Gate = System.Array.Empty<string>();

        public byte Id;
        public string Name;
        public string Description;
        public ClassStats Stats;
        public Color Color;
        public Color Body;
        public AbilityDef[] Skills;
        public AbilityDef[] Spells = System.Array.Empty<AbilityDef>();
        public PerkDef[] Perks;
        public SubclassDef[] Subclasses = System.Array.Empty<SubclassDef>();
        public (string item, EquipSlot slot, int count, bool equipped)[] Kit;
        public WeaponClass[] Weapons;
        public CastFocus Focus = CastFocus.Magic;
        /// For now only the Mercenary and the Confessor can be created and played.
        public bool IsPlayable;
    }

    /// Items, classes, abilities and perks of the prototype.
    internal static class DungeonItemLibrary
    {
        /// Every drink takes as long as its animation.
        private const float DrinkTime = BattleAnimationLibrary.DrinkTime;

        private const string Mercenary = "Mercenary";
        private const string Archivist = "Archivist";
        private const string Confessor = "Confessor";
        private const string Huntsman = "Huntsman";
        private const string Bolts = "Crossbow Bolts";
        private const string Arrows = "Arrows";
        private const string Quiver = "Quiver";
        public const string SoulHeart = "Soul Heart";
        public const string Map = "Map";

        private static readonly Color s_steel = new(0.8f, 0.82f, 0.88f);
        private static readonly Color s_wood = new(0.65f, 0.45f, 0.25f);
        private static readonly Color s_potion = new(0.9f, 0.25f, 0.3f);
        private static readonly Color s_gold = new(1f, 0.82f, 0.3f);
        private static readonly Color s_silver = new(0.85f, 0.86f, 0.9f);
        private static readonly Color s_leather = new(0.55f, 0.36f, 0.2f);
        private static readonly Color s_linen = new(0.85f, 0.8f, 0.68f);
        private static readonly Color s_iron = new(0.55f, 0.56f, 0.58f);

        public static List<ItemDef> CreateItems()
        {
            List<ItemDef> items = new()
            {
                Weapon("Arming Sword", DungeonWeaponLibrary.ArmingSword, WeaponClass.Sword, 1, 3, 20f, "Sw", s_steel, 25, "A reliable one-handed sword. Pairs with a shield."),
                Weapon("Battle Axe", DungeonWeaponLibrary.BattleAxe, WeaponClass.Axe, 2, 4, 30f, "Ax", s_steel, 50, "Two-handed double axe. A cut, a backswing and an overhead chop.", twoHanded: true),
                Weapon("Crossbow", DungeonWeaponLibrary.Crossbow, WeaponClass.Crossbow, 2, 3, 50f, "Xb", s_wood, 55, "Hard-hitting bolt. Press R to load a bolt from the bag.", twoHanded: true, ammo: new[] { Bolts }),
                Weapon("Magic Staff", DungeonWeaponLibrary.Staff, WeaponClass.Staff, 1, 4, 20f, "St", new Color(0.5f, 0.7f, 1f), 50, "Caster focus. Also a decent club.", twoHanded: true, focus: true, modifiers: new[] { new StatModifier(StatType.MagicalPower, 4f) }, classes: new[] { Archivist, Confessor }),
                Weapon("Round Shield", null, WeaponClass.Shield, 2, 3, 13f, "Sh", s_wood, 30, "Blocks. With the main hand empty, that hand punches.", offHand: true, modifiers: new[] { new StatModifier(StatType.ArmorRating, 20f) }),
                Weapon("Spellbook", DungeonWeaponLibrary.Spellbook, WeaponClass.Spellbook, 2, 2, 10f, "Bk", new Color(0.55f, 0.35f, 0.75f), 40, "Magical focus. Hold it to cast readied spells or block with it; it cannot strike.", twoHanded: true, focus: true, modifiers: new[] { new StatModifier(StatType.MagicalPower, 2f) }),

                Consumable("Bandage", ConsumableEffect.HealInstant, 15f, 0f, 4f, 3, "+", new Color(0.9f, 0.9f, 0.85f), 5, "Wrap a wound. Heals after a few seconds.", sounds: "bandage"),
                Consumable("Potion of Healing", ConsumableEffect.HealOverTime, 20f, 20f, DrinkTime, 3, "Po", s_potion, 12, "Restores health over time.", sounds: "potion"),
                Consumable("Potion of Protection", ConsumableEffect.Protection, 10f, 24f, DrinkTime, 3, "Po", new Color(0.3f, 0.5f, 1f), 14, "A shield that absorbs physical damage.", sounds: "potion"),
                Consumable("Marrow Serum", ConsumableEffect.HealInstant, 100f, 0f, 12f, 1, "+", new Color(0.7f, 0.2f, 0.2f), 30, "Full heal after a long, vulnerable injection.", 2, 2, "serum"),
                Consumable("Ale", ConsumableEffect.Haste, 6f, 15f, DrinkTime, 2, "Al", new Color(0.85f, 0.6f, 0.2f), 8, "Liquid courage. Quickens the step.", sounds: "ale"),

                Utility("Francisca Axe", UtilityKind.ThrowingWeapon, 18, 0.5f, 2, 1, 2, "Ax", s_steel, 12, "Thrown axe.", "francisca"),
                Utility("Throwing Knife", UtilityKind.ThrowingWeapon, 14, 0.4f, 2, 1, 2, "Dg", s_steel, 10, "Thrown knife.", "throwknife"),
                Utility("Campfire Kit", UtilityKind.Campfire, 0, 4f, 1, 2, 2, "Cf", new Color(1f, 0.6f, 0.3f), 20, "Place a campfire and rest by it to heal.", "campfire"),
                Utility("Lockpick", UtilityKind.Lockpick, 0, 0f, 3, 1, 1, "Lp", s_steel, 6, "Opens one locked door or chest.", "lockpick"),

                Treasure("Gold Coins", 1, 1, 25, 1, "$", s_gold),
                Treasure("Gold Coin Purse", 1, 1, 1, 100, "$$", s_gold),
                Treasure("Gold Coin Bag", 2, 2, 1, 500, "$$$", s_gold),
                Treasure("Ruby", 1, 1, 3, 12, "Gm", new Color(0.95f, 0.2f, 0.25f), true, "gem"),
                Treasure("Emerald", 1, 1, 3, 12, "Gm", new Color(0.2f, 0.85f, 0.35f), true, "gem"),
                Treasure("Sapphire", 1, 1, 3, 12, "Gm", new Color(0.25f, 0.4f, 0.95f), true, "gem"),
                Treasure("Diamond", 1, 1, 3, 25, "Dm", new Color(0.9f, 0.95f, 1f), true, "gem"),
                Treasure("Gold Goblet", 1, 1, 1, 35, "Gb", s_gold, sounds: "treasure_s"),
                Treasure("Gold Candlestick", 1, 1, 1, 50, "Cs", s_gold, sounds: "treasure_s"),
                Treasure("Ancient Scroll", 1, 1, 3, 60, "Sc", new Color(0.85f, 0.75f, 0.5f), true),

                // Second wave of Dark and Darker gear.
                Weapon("Morning Star", DungeonWeaponLibrary.MorningStar, WeaponClass.Mace, 1, 3, 23f, "Mc", s_steel, 36, "Spiked mace head. Staggers on the third hit."),

                Consumable("Troll's Blood", ConsumableEffect.HealOverTime, 45f, 30f, DrinkTime, 1, "Tb", new Color(0.35f, 0.75f, 0.3f), 40, "Thick green blood. Slowly knits even grave wounds.", sounds: "potion"),
                Consumable("Potion of Invisibility", ConsumableEffect.Invisibility, 0f, 8f, DrinkTime, 2, "Po", new Color(0.8f, 0.85f, 0.95f), 30, "Monsters and players lose sight of you for a few seconds.", sounds: "potion"),

                Treasure("Silver Chalice", 1, 1, 1, 28, "Ch", s_silver, sounds: "treasure_s"),
                Treasure("Gold Crown", 2, 2, 1, 220, "Cr", s_gold),
                Treasure("Gold Ingot", 1, 1, 3, 90, "In", s_gold, sounds: "ore"),
                Treasure("Silver Ingot", 1, 1, 3, 50, "In", s_silver, sounds: "ore"),
                Treasure("Pearl Necklace", 1, 1, 1, 80, "Pn", new Color(0.95f, 0.93f, 0.88f), true, "necklace"),
                Treasure("Gold Ore", 1, 1, 5, 18, "Or", new Color(0.8f, 0.65f, 0.3f), sounds: "ore")
            };

            // New items go to the end: item ids are list positions and saved stashes refer to them.
            // The House of Scales issues it to every new veinworker, whatever the class. Plain cloth, a rigid piece on the head bone like a helmet.
            ItemDef hood = Piece("Veinworker Hood", null, 12f, 0f, 8);
            (hood.Set, hood.ArmorType, hood.Slot, hood.Visual, hood.Glyph, hood.Color, hood.Height) =
                ("Veinworker", ArmorType.Cloth, EquipSlot.Head, ArmorVisual.PeasantHead, "Hd", new Color(0.75f, 0.7f, 0.6f), 2);
            items.Add(hood);

            ItemDef bolts = Treasure(Bolts, 1, 1, 20, 1, "Bo", s_wood);
            bolts.Description = "Crossbow ammunition: every reload takes one bolt from the bag.";
            items.Add(bolts);
            // The heater shield of Dark and Darker: wider cover above, a point below, a sturdier block than the round one.
            items.Add(Weapon("Écu", null, WeaponClass.Shield, 2, 3, 16f, "Ec", s_steel, 45, "Heater shield. Blocks. With the main hand empty, that hand punches.",
                offHand: true, modifiers: new[] { new StatModifier(StatType.ArmorRating, 25f) }, shieldIndex: 1));
            // Dark and Darker's viking sword: base damage 31, move speed -20, for the barbarian and the warrior.
            items.Add(Weapon("Viking Sword", DungeonWeaponLibrary.VikingSword, WeaponClass.Sword, 1, 3, 20f, "Vk", s_steel, 40, "A broad-bladed sword with a lobed pommel. Three cuts in a row.",
                classes: new[] { Mercenary }));
            // Darkness is the catacombs' danger: a torch from the belt lights 5 m around the left hand for 60 s of fuel.
            items.Add(Consumable("Torch", ConsumableEffect.Light, 5f, 60f, 0f, 1, "To", new Color(1f, 0.6f, 0.25f), 3,
                "Hold it in the left hand to light the dark around you. Throw it down to light a spot: it burns until the fuel runs out.",
                1, 2, "torch"));
            // The recurve bow: 10 arrows at the hip, R restocks them from the arrows in the bag.
            items.Add(Weapon("Recurve Bow", DungeonWeaponLibrary.Bow, WeaponClass.Bow, 2, 4, 30f, "Bw", s_wood, 50,
                "Draw, hold and loose. Every shot spends an arrow from the bag; ten ride at the hip, press R to restock them.", twoHanded: true,
                ammo: new[] { Arrows, Quiver }));
            // Valuables and raw materials looted from the catacombs; only sold for now.
            items.AddRange(new[]
            {
                Treasure("Gold Chalice", 1, 1, 1, 40, "Ch", s_gold, sounds: "treasure_s"),
                Treasure("Silver Candlestick", 1, 1, 1, 30, "Cs", s_silver, sounds: "treasure_s"),
                Treasure("Gold Candelabrum", 2, 2, 1, 90, "Cb", s_gold, sounds: "treasure_l"),
                Treasure("Silver Candelabrum", 2, 2, 1, 55, "Cb", s_silver, sounds: "treasure_l"),
                Treasure("Gold Jug", 1, 2, 1, 70, "Jg", s_gold, sounds: "treasure_l"),
                Treasure("Silver Jug", 1, 2, 1, 42, "Jg", s_silver, sounds: "treasure_l"),
                Treasure("Gold Fork", 1, 1, 1, 15, "Fk", s_gold, sounds: "treasure_s"),
                Treasure("Silver Fork", 1, 1, 1, 9, "Fk", s_silver, sounds: "treasure_s"),
                Treasure("Gold Spoon", 1, 1, 1, 14, "Sp", s_gold, sounds: "treasure_s"),
                Treasure("Silver Spoon", 1, 1, 1, 8, "Sp", s_silver, sounds: "treasure_s"),
                Treasure("Tiger's Eye", 1, 1, 3, 10, "Te", new Color(0.75f, 0.5f, 0.15f), true, "gem"),
                Treasure("Gold Chain", 1, 1, 1, 45, "Cn", s_gold, sounds: "necklace"),
                Treasure("Silver Chain", 1, 1, 1, 26, "Cn", s_silver, sounds: "necklace"),
                Treasure("Gold Bracelet", 1, 1, 1, 40, "Br", s_gold, sounds: "necklace"),
                Treasure("Silver Bracelet", 1, 1, 1, 22, "Br", s_silver, sounds: "necklace"),
                Treasure("Agate", 1, 1, 3, 8, "Ag", new Color(0.55f, 0.6f, 0.7f), true, "gem"),
                Treasure("Leather Scraps", 1, 1, 5, 2, "Ls", s_leather, sounds: "leather"),
                Treasure("Simple Leather", 1, 1, 5, 5, "Le", s_leather, sounds: "leather"),
                Treasure("Thick Leather", 1, 2, 1, 14, "Tl", new Color(0.4f, 0.25f, 0.13f), sounds: "leather"),
                Treasure("Cloth Scraps", 1, 1, 5, 2, "Cl", s_linen, sounds: "fabric"),
                Treasure("Simple Cloth", 1, 1, 5, 4, "Cl", s_linen, sounds: "fabric"),
                Treasure("Sturdy Cloth", 1, 2, 1, 12, "Sc", new Color(0.55f, 0.5f, 0.38f), sounds: "fabric"),
                Treasure("Metal Scraps", 1, 1, 5, 3, "Ms", s_iron, sounds: "ore"),
                Treasure("Metal Ingot", 1, 1, 1, 20, "In", s_iron, sounds: "ore"),
                Treasure("Empty Bottle", 1, 1, 1, 2, "Bt", new Color(0.45f, 0.6f, 0.45f), sounds: "potion")
            });
            // Bow ammunition: loose arrows are spent first, then the quiver; an empty quiver is gone.
            ItemDef arrows = Treasure(Arrows, 1, 3, 20, 1, "Ar", s_wood);
            arrows.Description = "Bow ammunition: every shot takes one arrow from the bag.";
            ItemDef quiver = Treasure(Quiver, 1, 3, 50, 1, "Qv", s_leather);
            quiver.Description = "Fifty arrows packed tight. The bow draws from it once the loose arrows run out.";
            items.Add(arrows);
            items.Add(quiver);
            items.Add(new ItemDef
            {
                Name = "Tattered Pouch", Kind = ItemKind.Pouch, Width = 1, Height = 1, Value = 15, Glyph = "Pc", Color = s_leather, Sounds = "leather", Cells = 4,
                Description = "A worn belt pouch. Worn in a pouch slot, it adds 4 bag cells."
            });
            // Dark and Darker's rondel dagger: a stiff spike of a blade between two discs, quick thrusts at the gaps of armour.
            items.Add(Weapon("Misericorde", DungeonWeaponLibrary.Misericorde, WeaponClass.Dagger, 1, 2, 8f, "Rd", s_steel, 25,
                "A narrow stabbing dagger between a disc guard and a disc pommel. Quick thrusts; pairs with a shield."));
            // Plate helmets on the head bone: the lightest and the heaviest one in the game.
            ItemDef cervelliere = Helmet("Cervelliere", ArmorVisual.Cervelliere, 30f, 8f, 30, 0.1f, "A round steel skullcap over a padded coif. Keeps the crown whole and the face free.",
                new[] { Mercenary }, new StatModifier(StatType.Agility, 2f));
            cervelliere.LightHelmet = true;
            items.Add(cervelliere);
            items.Add(Helmet("Great Bascinet", ArmorVisual.GreatBascinet, 45f, 16f, 80, 0.25f, "A closed bascinet strapped to the shoulders. Nothing gets in, the head does not turn.",
                new[] { Mercenary }, new StatModifier(StatType.Vitality, 1f), new StatModifier(StatType.Strength, 1f)));
            // Dark and Darker's stiletto dagger: an off-hand needle, three quick stabs and a breath before the next three.
            items.Add(Weapon("Poniard", DungeonWeaponLibrary.Poniard, WeaponClass.Dagger, 1, 2, 6f, "Pd", s_steel, 30,
                "A slim needle of a blade for the left hand. Three quick stabs in a row. Beside a main-hand weapon it stabs on the right button (no block); alone it parries.", offHand: true));
            // Dark and Darker's two-handed great sword and wooden club, their motions taken from footage.
            items.Add(Weapon("Zweihander", DungeonWeaponLibrary.Zweihander, WeaponClass.Sword, 2, 5, 35f, "Zw", s_steel, 70,
                "A great two-handed sword. Two wide cuts at the neck and a thrust; a heavy riposte from the guard.", twoHanded: true));
            items.Add(Weapon("Club", DungeonWeaponLibrary.Club, WeaponClass.Mace, 1, 3, 15f, "Cb", s_wood, 12,
                "A plain wooden club for one hand. Pairs with a shield; without one, the left palm braces it in the block."));
            // Dark and Darker's flanged mace, its motions taken from footage.
            items.Add(Weapon("Flanged Mace", DungeonWeaponLibrary.FlangedMace, WeaponClass.Mace, 1, 3, 25f, "Fm", s_steel, 40,
                "A mace on a wooden haft, its steel head a ring of flanges. Blows that dent plate; the third staggers. Pairs with a shield."));
            // Dark and Darker's war maul: model, sounds and motions made from footage.
            items.Add(Weapon("War Maul", DungeonWeaponLibrary.WarMaul, WeaponClass.Mace, 2, 5, 55f, "Wm", s_steel, 80,
                "Two blocks of iron on a hewn haft as long as a man's leg. Slow to raise; what it lands on stays down.", twoHanded: true));
            // Coin purses: coins dropped on one go inside, Ctrl-drag takes a stack out; the sack and the chest come only from a pile of gold.
            items.Add(Purse("Small Coin Pouch", 1, 2, 250, 10, "Cp", "coinpurse", "A drawstring pouch of soft leather."));
            items.Add(Purse("Coin Sack", 2, 2, 2500, 40, "Cs", "coinpurse", "A heavy sack sewn twice over, a moneylender's."));
            items.Add(Purse("Coin Chest", 3, 2, 25000, 150, "Cc", "coinchest", "An iron-bound strongbox of a Mornheim treasurer."));
            // Dark and Darker's soul heart (DD-037): left in the body of a fallen adventurer, an ally carries it to an altar of
            // resurrection. It is in no loot table and no shop; its modifiers count in the bag (AdventurerStats).
            items.Add(new ItemDef
            {
                Name = SoulHeart, Kind = ItemKind.Treasure, Width = 2, Height = 2, Value = 0, Glyph = "Sh", Color = new Color(0.85f, 0.93f, 1f), Rarity = ItemRarity.Unique,
                Modifiers = new List<StatModifier> { new(StatType.MoveSpeed, -10f) },
                Description = "What is left of a fallen adventurer. Their party may carry it to an Altar of Resurrection and raise them; it weighs on the one who carries it and does not leave the dungeon."
            });
            // The map of every adventurer (DD-038): it lies in its own slot for good, is charted during a run and can only be
            // stolen from the body of the fallen. It is in no loot table and no shop.
            items.Add(new ItemDef
            {
                Name = Map, Kind = ItemKind.Map, Width = 1, Height = 2, Value = 0, Glyph = "Mp", Color = new Color(0.86f, 0.78f, 0.6f), Sounds = "fabric",
                Description = "Charts the dungeon as its bearer walks it and never leaves its slot. The map of a fallen adventurer can be taken from the body: the paths it showed are added to your own."
            });
            // The pauper set: the clothes of those who came to the Mouth without a coin, the weakest in the game; no hood and no cloak.
            // Four Tripo garments fitted and skinned in Blender, each one part of the character model with a material of its own.
            items.Add(Pauper("Pauper's Shirt", OutfitPart.PauperShirt, EquipSlot.Chest, ArmorVisual.PauperChest, 5f, 3f, 3, "Ch", "fabric",
                "It was last washed, most likely, when Mornheim still stood."));
            items.Add(Pauper("Pauper's Breeches", OutfitPart.PauperBreeches, EquipSlot.Legs, ArmorVisual.PauperLegs, 4f, 3f, 3, "Lg", "fabric",
                "The knees wore through before he reached the Mouth."));
            items.Add(Pauper("Rawhide Bracers", OutfitPart.RawhideBracers, EquipSlot.Hands, ArmorVisual.PauperHands, 3f, 2f, 2, "Gl", "leather",
                "The palm must feel the hilt, not the hide."));
            // Shoes count as boots: instead of a penalty they add speed.
            items.Add(Pauper("Bast Shoes", OutfitPart.BastShoes, EquipSlot.Feet, ArmorVisual.PauperFeet, 2f, -5f, 2, "Bt", "fabric",
                "They tread quietly. Not for long."));
            // A Tripo leather coif on the head bone like a helmet; its loose chin straps are cloth (DungeonContentBuilder.BuildCoif).
            ItemDef coif = Helmet("Leather Coif", ArmorVisual.LeatherCoif, 12f, 2f, 12, 0.05f, "Stitched hide over the skull and the ears, the chin straps never tied.",
                null);
            coif.ArmorType = ArmorType.Leather;
            coif.Color = s_leather;
            coif.Sounds = "leather";
            items.Add(coif);
            // Dark and Darker's spear: model and motions made from footage.
            items.Add(Weapon("Spear", DungeonWeaponLibrary.Spear, WeaponClass.Spear, 1, 5, 40f, "Sp", s_steel, 45,
                "A long ash spear with a leaf-shaped head. Three quick thrusts that keep the enemy at the length of the shaft.", twoHanded: true));
            items.Add(Weapon("Falchion", DungeonWeaponLibrary.Falchion, WeaponClass.Sword, 1, 3, 25f, "Fc", s_steel, 35,
                "A broad single-edged blade that widens toward the point. Heavy cuts in a row; pairs with a shield."));
            items.Add(Weapon("Halberd", DungeonWeaponLibrary.Halberd, WeaponClass.Spear, 2, 5, 50f, "Hb", s_steel, 70,
                "An axe, a hook and a spike on a long haft. A chop, a thrust and a chop from the other side; slow and heavy.", twoHanded: true,
                classes: new[] { Mercenary, "Alchemist", "Knave" }));
            // A farm tool: whoever has held a fork needs no training. The Huntsman takes it with the spears.
            ItemDef pitchfork = Weapon("Pitchfork", DungeonWeaponLibrary.Pitchfork, WeaponClass.Spear, 1, 5, 40f, "Pf", s_steel, 20,
                "Three rusty tines on a hazel pole. Two straight thrusts, and anyone who ever pitched hay knows them.", twoHanded: true);
            pitchfork.OpenTo = new[] { Mercenary, Confessor };
            items.Add(pitchfork);
            items.Add(Weapon("Quarterstaff", DungeonWeaponLibrary.Quarterstaff, WeaponClass.Staff, 1, 5, 30f, "Qs", s_wood, 15,
                "A plain pole of hard wood, held in both hands. Four quick blows in a row; no magic in it.", twoHanded: true));
            // Two sets for each class, the cloaks and the rings.
            items.AddRange(DungeonWardrobe.Garments.Select(DungeonWardrobe.Item));

            return items;
        }

        private static ItemDef Piece(string name, OutfitPart[] parts, float armor, float movePenalty, int value, float magicResist = 0f,
            params StatModifier[] modifiers)
        {
            return new ItemDef
            {
                Name = name, Kind = ItemKind.Armor, Parts = parts, Armor = armor, MovePenalty = movePenalty, Value = value, MagicResist = magicResist,
                Width = 2, RollsRarity = true, Modifiers = new List<StatModifier>(modifiers)
            };
        }

        private static ItemDef Pauper(string name, OutfitPart part, EquipSlot slot, ArmorVisual visual, float armor, float movePenalty, int value, string glyph,
            string sounds, string description)
        {
            ItemDef piece = Piece(name, new[] { part }, armor, movePenalty, value);
            piece.Set = BattleCharacterBuilder.PauperOutfit;
            piece.ArmorType = ArmorType.Cloth;
            piece.Slot = slot;
            piece.Visual = visual;
            piece.Material = BattleCharacterBuilder.PauperMaterial(part);
            piece.Height = slot == EquipSlot.Chest ? 3 : 2;
            piece.Glyph = glyph;
            piece.Color = s_linen;
            piece.Sounds = sounds;
            piece.Description = description;

            return piece;
        }

        private static ItemDef Helmet(string name, ArmorVisual visual, float armor, float movePenalty, int value, float headshotReduction, string description,
            string[] classes, params StatModifier[] modifiers)
        {
            ItemDef helmet = Piece(name, null, armor, movePenalty, value, 0f, modifiers);
            helmet.Modifiers.Add(new StatModifier(StatType.HeadshotReduction, headshotReduction));
            helmet.Slot = EquipSlot.Head;
            helmet.ArmorType = ArmorType.Plate;
            helmet.Visual = visual;
            helmet.Classes = classes;
            helmet.Height = 2;
            helmet.Glyph = "Hd";
            helmet.Color = s_steel;
            helmet.Sounds = "treasure_l";
            helmet.Description = description;

            return helmet;
        }

        private static ItemDef Purse(string name, int width, int height, int capacity, int value, string glyph, string sounds, string description)
        {
            ItemDef purse = Treasure(name, width, height, 1, value, glyph, s_gold, sounds: sounds);
            purse.CoinCapacity = capacity;
            purse.Description = $"{description} Holds {capacity} coins: drop coins on it to put them in, Ctrl-drag it to take a stack out. Paying takes coins from it too.";

            return purse;
        }

        private static ItemDef Weapon(string name, string prefix, WeaponClass weaponClass, int width, int height, float movePenalty, string glyph,
            Color color, int value, string description, bool twoHanded = false, bool offHand = false, float light = 0f,
            StatModifier[] modifiers = null, string[] classes = null, bool focus = false, string[] ammo = null, int shieldIndex = 0)
        {
            return new ItemDef
            {
                Name = name, Kind = ItemKind.Weapon, Classes = classes, WeaponPrefix = prefix, ShieldPrefixes = DungeonWeaponLibrary.WithShield(prefix), ShieldIndex = shieldIndex, WeaponClass = weaponClass, Width = width, Height = height,
                MovePenalty = movePenalty, Glyph = glyph, Color = color, Value = value, Description = description, TwoHanded = twoHanded, OffHand = offHand,
                LightRange = light, IsFocus = focus, Ammo = ammo, RollsRarity = true, Modifiers = modifiers != null ? new List<StatModifier>(modifiers) : new List<StatModifier>()
            };
        }

        private static ItemDef Consumable(string name, ConsumableEffect effect, float magnitude, float duration, float useTime, int stack, string glyph,
            Color color, int value, string description, int width = 1, int height = 1, string sounds = null)
        {
            return new ItemDef
            {
                Name = name, Kind = ItemKind.Consumable, Effect = effect, Magnitude = magnitude, Duration = duration, UseTime = useTime, Stack = stack,
                Glyph = glyph, Color = color, Value = value, Description = description, Width = width, Height = height, RollsRarity = true, Sounds = sounds
            };
        }

        private static ItemDef Utility(string name, UtilityKind kind, int damage, float useTime, int stack, int width, int height, string glyph, Color color,
            int value, string description, string sounds = null)
        {
            return new ItemDef
            {
                Name = name, Kind = ItemKind.Utility, Utility = kind, Damage = damage, UseTime = useTime, Stack = stack, Width = width, Height = height,
                Glyph = glyph, Color = color, Value = value, Description = description, Sounds = sounds
            };
        }

        private static ItemDef Treasure(string name, int width, int height, int stack, int value, string glyph, Color color, bool rolls = false,
            string sounds = null)
        {
            return new ItemDef
            {
                Name = name, Kind = ItemKind.Treasure, Width = width, Height = height, Stack = stack, Value = value, Glyph = glyph, Color = color,
                RollsRarity = rolls, Sounds = sounds, Description = "Sells for gold back in town."
            };
        }
    }
}
