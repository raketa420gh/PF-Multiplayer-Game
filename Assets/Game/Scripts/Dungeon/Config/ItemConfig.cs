using System;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    public enum ItemKind : byte
    {
        Weapon,
        Armor,
        Consumable,
        Utility,
        Treasure,
        Pouch,
        Map
    }

    public enum ItemRarity : byte
    {
        Poor,
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary,
        Unique
    }

    public enum EquipSlot : byte
    {
        Head,
        Chest,
        Hands,
        Legs,
        Feet,
        Back,
        Necklace,
        Ring1,
        Ring2,
        Weapon1Main,
        Weapon1Off,
        Weapon2Main,
        Weapon2Off,
        Utility1,
        Utility2,
        Utility3,
        Utility4,
        Utility5,
        Utility6,
        /// Belt pouches: each opens its cells in a row of their own under the bag.
        Pouch1,
        Pouch2,
        /// Rings 3 and 4 came after the pouches, so saved slot indices of the older slots stay valid.
        Ring3,
        Ring4,
        /// The adventurer's map: always there, never moved; see MapItemConfig.
        Map,
        Count
    }

    public enum ArmorType : byte
    {
        Cloth,
        Leather,
        Plate
    }

    public enum WeaponClass : byte
    {
        Sword,
        Axe,
        Mace,
        Dagger,
        Spear,
        Bow,
        Crossbow,
        Staff,
        Shield,
        Torch,
        Spellbook,
        CrystalBall,
        Instrument
    }

    public enum StatType : byte
    {
        Strength,
        Vitality,
        Spirit,
        Knowledge,
        Agility,
        Dexterity,
        MaxHealth,
        ArmorRating,
        MagicResistance,
        MoveSpeed,
        PhysicalPower,
        MagicalPower,
        ActionSpeed,
        PhysicalDamageBonus,
        MagicalDamageBonus,
        CooldownRecovery,
        /// Arrows, bolts and thrown weapons: fraction of extra damage.
        RangedDamageBonus,
        /// Percent faster reloads of bows and crossbows.
        ReloadSpeed,
        /// Fraction of extra damage of ranged hits on the head.
        HeadshotDamage,
        /// Fraction of damage taken from hits on the head that helmets absorb.
        HeadshotReduction,
        /// Fraction of damage taken from arrows, bolts and thrown weapons that is removed.
        ProjectileReduction,
        /// Fraction longer buffs and war cries of the adventurer's own skills.
        BuffDuration,
        /// Fraction shorter harmful effects on the adventurer.
        DebuffReduction,
        /// Points of damage taken off every hit after the percent reductions.
        FlatReduction,
        /// Health added to every healing prayer cast, before Magical Healing multiplies it; heals over time get it once per 5 s.
        BonusHealing,
        /// Percent faster draws of bows.
        DrawSpeed,
        Count
    }

    [Serializable]
    public struct StatModifier
    {
        public StatType Stat;
        public float Value;

        public StatModifier(StatType stat, float value)
        {
            Stat = stat;
            Value = value;
        }
    }

    public abstract class ItemConfig : ScriptableObject
    {
        public short Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public abstract ItemKind Kind { get; }
        public ItemRarity BaseRarity => _baseRarity;
        public int Width => _width;
        public int Height => _height;
        public int MaxStack => _maxStack;
        public int Value => _value;
        public Color IconColor => _iconColor;
        public string IconGlyph => _iconGlyph;
        public StatModifier[] Modifiers => _modifiers;
        /// The stat the item is made for, at Common; NativeAt scales it with the rarity (DD-042). Zero = none.
        public StatModifier Native => _native;
        public bool CanRollRarity => _canRollRarity;
        public Sprite Icon => _icon;
        public GameObject WorldModel => _worldModel;
        /// Handling sounds of the item: weapons take them from their combat config, the rest from their material's set.
        public virtual WeaponSoundConfig Sounds => _sounds;
        /// Held in hand it is drawn back and let go at the crosshair: the HUD shows the aim bars (AimCrosshairView).
        public virtual bool IsAimed => false;

        [SerializeField]
        private short _id;

        [SerializeField]
        private string _displayName;

        [SerializeField, TextArea]
        private string _description;

        [SerializeField]
        private ItemRarity _baseRarity = ItemRarity.Common;

        [SerializeField]
        private int _width = 1;

        [SerializeField]
        private int _height = 1;

        [SerializeField]
        private int _maxStack = 1;

        [SerializeField]
        private int _value = 10;

        [SerializeField]
        private Color _iconColor = Color.white;

        [SerializeField]
        private string _iconGlyph = "?";

        [SerializeField]
        private StatModifier[] _modifiers = Array.Empty<StatModifier>();

        [SerializeField]
        private StatModifier _native;

        [SerializeField]
        private bool _canRollRarity;

        [SerializeField]
        private Sprite _icon;

        [SerializeField]
        private GameObject _worldModel;

        [SerializeField]
        private WeaponSoundConfig _sounds;

        private static readonly float[] s_nativeScale = { 1f, 1f, 1f, 2f, 3f, 3f, 3f };

        public virtual bool CanEquip(EquipSlot slot) => false;

        public StatModifier NativeAt(int rarity) => new(_native.Stat, _native.Value * s_nativeScale[Mathf.Clamp(rarity, 0, s_nativeScale.Length - 1)]);

        public AudioClip PickSound(ItemSound sound) => WeaponSoundConfig.Pick(Sounds, sound);

        /// The kind of healing as tooltips name it: physical (bandages, serums, a caught breath) grows with Physical Healing, magical (potions, prayers) with Magical Healing.
        public static string Healing(bool isPhysical) => isPhysical ? "Physical Healing" : "Magical Healing";
    }

    /// Rigid pieces on bones first; outfit looks go last, set by set in slot order (head, chest, hands, legs, feet): the item library counts on it.
    /// Looks added later go at the very end: the values are saved in configs and prefabs.
    public enum ArmorVisual : byte
    {
        None,
        Skull,
        Ribcage,
        Cervelliere,
        GreatBascinet,
        PeasantHead,
        PeasantChest,
        PeasantHands,
        PeasantLegs,
        PeasantFeet,
        PlateHarness,
        PauperChest,
        PauperHands,
        PauperLegs,
        PauperFeet,
        LeatherCoif,
        CompanyHead, CompanyChest, CompanyHands, CompanyLegs, CompanyFeet,
        HewerHead, HewerChest, HewerHands, HewerLegs, HewerFeet,
        CollegeHead, CollegeChest, CollegeHands, CollegeLegs, CollegeFeet,
        VaultHead, VaultChest, VaultHands, VaultLegs, VaultFeet,
        DistillerHead, DistillerChest, DistillerHands, DistillerLegs, DistillerFeet,
        FumerHead, FumerChest, FumerHands, FumerLegs, FumerFeet,
        BurierHead, BurierChest, BurierHands, BurierLegs, BurierFeet,
        PenitentHead, PenitentChest, PenitentHands, PenitentLegs, PenitentFeet,
        DeadwoodHead, DeadwoodChest, DeadwoodHands, DeadwoodLegs, DeadwoodFeet,
        BeastskinHead, BeastskinChest, BeastskinHands, BeastskinLegs, BeastskinFeet,
        GravediggerHead, GravediggerChest, GravediggerHands, GravediggerLegs, GravediggerFeet,
        ShroudHead, ShroudChest, ShroudHands, ShroudLegs, ShroudFeet,
        SoldierCloak, ScholarCloak, ForesterCloak, MournerCloak, WaxedCloak
    }

    public enum ConsumableEffect : byte
    {
        HealOverTime,
        HealInstant,
        Protection,
        Haste,
        Invisibility,
        Light
    }

    public enum UtilityKind : byte
    {
        ThrowingWeapon,
        Campfire,
        Lockpick
    }
}
