using System;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    public enum CastFocus : byte
    {
        Magic,
        Instrument,
        BareHands
    }

    /// The six attributes of the hexagram, in ring order: each one neighbours the next and the last neighbours the first.
    [Serializable]
    public struct ClassStats
    {
        public int Strength;
        public int Vitality;
        public int Spirit;
        public int Knowledge;
        public int Agility;
        public int Dexterity;

        public ClassStats(int strength, int vitality, int spirit, int knowledge, int agility, int dexterity)
        {
            Strength = strength;
            Vitality = vitality;
            Spirit = spirit;
            Knowledge = knowledge;
            Agility = agility;
            Dexterity = dexterity;
        }

        public int Get(StatType stat)
        {
            return stat switch
            {
                StatType.Strength => Strength,
                StatType.Vitality => Vitality,
                StatType.Spirit => Spirit,
                StatType.Knowledge => Knowledge,
                StatType.Agility => Agility,
                StatType.Dexterity => Dexterity,
                _ => 0
            };
        }
    }

    /// Events that earn stacks of a subclass resource.
    [Flags]
    public enum ResourceSource
    {
        None = 0,
        /// A weapon hit lands on a body.
        WeaponHit = 1,
        /// A riposte lands.
        Riposte = 2,
        /// The weapon struck a raised block.
        HitOnBlock = 4,
        /// Own block stops a hit.
        BlockedHit = 8,
        /// An unblocked hit is taken.
        DamageTaken = 16,
        /// A spell or a magical skill deals damage.
        SpellHit = 32,
        /// A heal, a shield or a blessing is given.
        Support = 64,
        /// An arrow, a bolt or a thrown weapon lands on a body.
        RangedHit = 128,
        /// An arrow, a bolt or a thrown weapon lands on a head.
        Headshot = 256
    }

    /// Specialisation of a class: its own skills, perks and spells on top of the shared ones, and a resource of stacks that
    /// its play earns and its skills spend.
    [Serializable]
    public sealed class SubclassDefinition
    {
        public string Name => _name;
        public string Description => _description;
        public Color Color => _color;
        public string ResourceName => _resourceName;
        public int ResourceMax => _resourceMax;
        public ResourceSource ResourceSources => _resourceSources;
        public float ResourceDecay => _resourceDecay;
        public Sprite Icon => _icon;

        [SerializeField]
        private string _name;

        [SerializeField, TextArea]
        private string _description;

        [SerializeField]
        private Color _color = Color.white;

        [SerializeField]
        private string _resourceName;

        [SerializeField]
        private int _resourceMax = 3;

        [SerializeField]
        private ResourceSource _resourceSources;

        [SerializeField, Tooltip("Seconds without a new stack before all of them are lost")]
        private float _resourceDecay = 8f;

        [SerializeField]
        private Sprite _icon;
    }

    /// What a perk does beyond its stat modifiers; the meaning of its value is told per entry.
    public enum PerkEffect : byte
    {
        None,
        /// Share of the armor move penalty taken off.
        HeavyArmorTraining,
        /// Share more healing from bandages.
        BandageHealing,
        /// Share of the raised block's move slow taken off.
        SteadyBlock,
        /// The block goes up this share faster.
        ShieldTraining,
        /// Percent faster attacks for a moment after a blocked hit.
        Retaliation,
        /// Nothing throws the body back.
        KnockbackImmune,
        /// Every weapon can be equipped.
        AnyWeapon,
        /// Move speed rating added while no plate is worn.
        LightStep,
        /// Percent faster attacks per hit in a row on one body.
        Onslaught,
        /// Allies around: flat armor.
        BannerAura,
        /// Allies around: percent move speed.
        ExampleAura,
        /// Allies around: percent damage.
        FormationAura,
        /// Share wider war cries and auras.
        Voice,
        /// Share longer potions.
        PotionDuration,
        /// More potions in a stack.
        PotionStack,
        /// Share less poison damage.
        PoisonResistance,
        /// Allies around: Vitality.
        VitalityAura,
        /// Share of a drunk healing potion that heals the allies around.
        GenerousFlask,
        /// Allies around: percent faster drinking and bandaging.
        CalmHandsAura,
        /// Every heal of his cleanses poison.
        PureBlood,
        /// Percent more damage taken by the ones his flasks hit.
        CausticMix,
        /// Share more flask damage.
        StrongCharge,
        /// Share wider flasks and pools.
        WideSpread,
        /// Share less damage from his own flasks and fire.
        BlastHabit,
        /// Share shorter side effects.
        Accustomed,
        /// Share longer mixture buffs.
        DoubleDose,
        /// Share less damage while a mixture works.
        Buzz,
        /// Share more damage to monsters.
        BeastHabit,
        /// Share more ranged damage at 20 m and beyond.
        LongShot,
        /// Share more damage to bodies below 30% health.
        FinishOff,
        /// Share farther torch light.
        CatEye,
        /// Share less damage from traps.
        TrapSense,
        /// Share faster searching of chests and bodies.
        VeinExpert,
        /// Percent more damage the marked body takes.
        HuntersMark,
        /// Seconds longer trap hold.
        HeavyJaws,
        /// Seconds of poison from a trap.
        PoisonTeeth,
        /// More traps at once.
        IronStock,
        /// Share more damage to rooted and slowed bodies.
        SnaredPrey,
        /// Chance not to spend a charge.
        FrugalWord,
        /// Share more fire damage.
        FireMastery,
        /// Seconds longer burning.
        LongSmoulder,
        /// Damage of the blaze a body killed by his fire bursts into.
        FuneralHeat,
        /// Share stronger slows.
        DeepCold,
        /// Percent more damage taken by bodies he slowed.
        Brittle,
        /// More charges of frost spells.
        WinterMemory,
        /// Share more lightning damage.
        DryAir,
        /// Share more lightning damage to plate.
        IronCalls,
        /// More chain jumps.
        LongChain,
        /// Share faster lightning casting.
        QuickWord,
        /// Share less damage taken from the undead.
        Requiem,
        /// Share of the spellbook and staff walking penalty taken off.
        Pilgrim,
        /// Share of his bonus healing the healer gets back from every healing of an ally.
        SharedLight,
        /// More charges of healing prayers.
        Patience,
        /// Bonus healing added on allies below 30% health.
        LastRites,
        /// Share more damage of blunt weapons.
        HeavyHand,
        /// Percent more damage of the next attack after a hit taken.
        RighteousWrath,
        /// Share more physical weapon damage to the undead.
        BoneBreaker,
        /// Share longer curses.
        LingeringCurse,
        /// Share more prayer damage below half health.
        DarkVoice,
        /// Percent points of physical and magical damage reduction the ones he cursed lose.
        Rot,
        /// Metres within which a curse jumps from a dying body to the nearest foe.
        Contagion,
        /// Share faster searching of bodies.
        GraveSense,
        /// Share more damage of the first hit on a body at full health.
        FirstBlood,
        /// Share more dagger damage.
        ShortBlade,
        /// Share more damage of hits on the head.
        Throat,
        /// Seconds off the skill cooldowns per kill.
        CleanWork,
        /// Seconds longer poison.
        ThickVenom,
        /// Share more poison damage.
        CausticVenom,
        /// Percent less damage dealt by the ones he poisoned.
        Weakness,
        /// Percent less healing for the ones he poisoned.
        RotBlood,
        /// More throwing weapons in a stack.
        KnifeBundle,
        /// Share more thrown damage.
        TrueThrow,
        /// Share faster throws.
        QuickThrow,
        /// The venom on the blade goes on thrown weapons too.
        OiledBlades,
        /// Share more armor rating.
        FrostSkin,
        /// Plate can be worn whatever the piece's class list says.
        PlateWear,
        /// More charges of fire spells.
        FireMemory,
        /// More charges of holy prayers.
        Litany,
        /// Share more damage of staff blows.
        StaffTraining,
        /// Share more sword damage.
        SwordTraining,
        /// Share more spear damage.
        SpearTraining,
        /// Percent of health more that Second Wind heals.
        DeepBreath,
        /// Melee attackers get frostbite (a short slow).
        IceSkin,
        /// Chance of a melee weapon hit to open a bleed.
        Bloodletting,
        /// Bleed damage of a sprung trap.
        BarbedTeeth,
        /// Share of the walking slow of spear attacks taken off.
        SureFooting,
        /// Percent more damage of the first spear hit after a backstep.
        CounterThrust,
        /// Seconds off the backstep cooldown per spear hit.
        NimbleFeet,
        /// Share of the armor reduction spear hits pass through.
        ThroughAndThrough,
        /// Share faster arrows and bolts.
        FlatShot,
        /// Share faster bandaging.
        FieldDressing,
        /// Share less damage from falls.
        SoftLanding,
        /// Share farther hearing of the steps and shots of foes and of doors.
        KeenEar,
        /// Percent more damage of the first shot or blow out of a still crouch.
        Ambush,
        Count
    }

    [Serializable]
    public sealed class PerkDefinition
    {
        public string Name => _name;
        public string Description => _description;
        public StatModifier[] Modifiers => _modifiers;
        public Sprite Icon => _icon;
        /// Subclass the perk belongs to, -1 for the whole class.
        public int Subclass => _subclass;
        /// The modifiers count once per stack of the subclass resource.
        public bool IsPerStack => _isPerStack;
        public PerkEffect Effect => _effect;
        public float Value => _value;
        /// A perk that does two things: the second one, None when there is none.
        public PerkEffect SecondEffect => _secondEffect;
        public float SecondValue => _secondValue;

        [SerializeField]
        private string _name;

        [SerializeField]
        private string _description;

        [SerializeField]
        private StatModifier[] _modifiers = Array.Empty<StatModifier>();

        [SerializeField]
        private Sprite _icon;

        [SerializeField]
        private int _subclass = -1;

        [SerializeField]
        private bool _isPerStack;

        [SerializeField]
        private PerkEffect _effect;

        [SerializeField]
        private float _value;

        [SerializeField]
        private PerkEffect _secondEffect;

        [SerializeField]
        private float _secondValue;
    }

    public enum TreeNodeKind : byte
    {
        /// Mastery of weapon classes or of magical items: Entry is a mask of WeaponClass bits and ClassConfig.MagicBit.
        Weapon,
        Perk,
        Skill,
        Spell,
        /// Shown in the tree but not learnable yet: its mechanics are not in the game.
        Pending
    }

    /// A node of the class tree (Docs/02_Gameplay/ClassTree/trees.js). Roots (no parent, tier 0) are learned from level 1 for free;
    /// every other rank takes one point, and a point comes every level.
    [Serializable]
    public sealed class ClassTreeNode
    {
        public TreeNodeKind Kind => _kind;
        /// Index of the perk, skill or spell; the weapon mask for a weapon node.
        public int Entry => _entry;
        public int X => _x;
        public int Tier => _tier;
        /// Node to learn first, -1 for a root.
        public int Parent => _parent;
        /// Branch in ClassConfig.Branches, -1 for a root.
        public int Branch => _branch;
        public int Ranks => _ranks;
        /// One of the first picks: nothing but the gate opens until every gate node is learned.
        public bool IsGate => _isGate;
        /// Name, text and icon of weapon and pending nodes; the others show their entry.
        public string Name => _name;
        public string Description => _description;
        public Sprite Icon => _icon;
        public bool IsRoot => _parent < 0 && _tier == 0;

        [SerializeField]
        private TreeNodeKind _kind;

        [SerializeField]
        private int _entry;

        [SerializeField]
        private int _x;

        [SerializeField]
        private int _tier;

        [SerializeField]
        private int _parent = -1;

        [SerializeField]
        private int _branch = -1;

        [SerializeField]
        private int _ranks = 1;

        [SerializeField]
        private bool _isGate;

        [SerializeField]
        private string _name;

        [SerializeField, TextArea]
        private string _description;

        [SerializeField]
        private Sprite _icon;
    }

    [Serializable]
    public sealed class TreeBranch
    {
        public string Name => _name;
        /// What a player who went mostly this way is called (empty for the neutral group).
        public string Title => _title;
        public Color Color => _color;

        [SerializeField]
        private string _name;

        [SerializeField]
        private string _title;

        [SerializeField]
        private Color _color = Color.white;
    }

    [Serializable]
    public sealed class StartingItem
    {
        public ItemConfig Item => _item;
        public EquipSlot Slot => _slot;
        public int Count => _count;
        public bool IsEquipped => _isEquipped;

        [SerializeField]
        private ItemConfig _item;

        [SerializeField]
        private EquipSlot _slot;

        [SerializeField]
        private int _count = 1;

        [SerializeField]
        private bool _isEquipped;
    }

    [CreateAssetMenu(menuName = "Game/Dungeon/Class Config")]
    public sealed class ClassConfig : ScriptableObject
    {
        public byte Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public ClassStats BaseStats => _baseStats;
        public Color Color => _color;
        public Color BodyColor => _bodyColor;
        public Sprite Icon => _icon;
        public AbilityConfig[] Skills => _skills;
        public AbilityConfig[] Spells => _spells;
        public PerkDefinition[] Perks => _perks;
        public SubclassDefinition[] Subclasses => _subclasses;
        public StartingItem[] StartingKit => _startingKit;
        public WeaponClass[] AllowedWeapons => _allowedWeapons;
        public ClassTreeNode[] Tree => _tree;
        public TreeBranch[] Branches => _branches;
        /// Character level that opens each tier (row) of the tree.
        public int[] TierLevels => _tierLevels;
        public bool HasTree => _tree.Length > 0;
        /// Weapon mask bit of items with the magical trait (spellbooks, magic staffs), whatever their weapon class.
        public const int MagicBit = 1 << 30;
        /// Bit of the weapon mask that opens light plate helmets.
        public const int LightHelmetBit = 1 << 29;
        /// Ranks of the tree nodes are kept in one byte each, so many nodes at most.
        public const int TreeCapacity = 64;
        /// Ranks of entries packed RankBits per entry into a long: 32 perks, skills or spells at most.
        public const int RankBits = 2;
        public const int SpellWheelSize = 5;
        /// The old saved spell mask kept a wheel in each half: bit i is spell i in wheel I, bit WheelBits + i is spell i in wheel II.
        public const int WheelBits = 16;
        public const int WheelCount = 2;
        public const int SlotCount = WheelCount * SpellWheelSize;
        /// The spell layout keeps SlotBits per wheel slot, wheel I first, clockwise from the top: 0 is a free slot, n is spell n - 1.
        public const int SlotBits = 5;
        /// The first five spells in wheel I, the next five in wheel II.
        public static readonly long DefaultSpellLayout = DefaultLayout();
        /// Subclasses are replaced by the class tree (2026-12-19): one tree per class, the way through it is the specialisation.
        public static readonly bool AreSubclassesEnabled = false;
        /// No subclass chosen yet: only the shared perks, skills and spells.
        public const byte NoSubclass = byte.MaxValue;
        /// Owner of an entry taken out of the game: no subclass has it, yet it keeps its index for the saved builds.
        public const int Retired = 100;

        private static readonly int[] s_perkSlotLevels = { 1, 5, 15, 20 };
        private static readonly int[] s_skillSlotLevels = { 1, 10 };
        private static readonly int[] s_subclassLevels = { 30, 40, 50 };

        public bool CanCastBareHanded => _castFocus == CastFocus.BareHands;
        public CastFocus Focus => _castFocus;
        /// Only playable classes can be created and taken into the game.
        public bool IsPlayable => _isPlayable;

        [SerializeField]
        private byte _id;

        [SerializeField]
        private bool _isPlayable = true;

        [SerializeField]
        private string _displayName;

        [SerializeField, TextArea]
        private string _description;

        [SerializeField]
        private ClassStats _baseStats = new(10, 10, 10, 10, 10, 10);

        [SerializeField]
        private Color _color = Color.white;

        [SerializeField]
        private Color _bodyColor = new(0.62f, 0.66f, 0.72f);

        [SerializeField]
        private Sprite _icon;

        [SerializeField]
        private AbilityConfig[] _skills = Array.Empty<AbilityConfig>();

        [SerializeField]
        private AbilityConfig[] _spells = Array.Empty<AbilityConfig>();

        [SerializeField]
        private PerkDefinition[] _perks = Array.Empty<PerkDefinition>();

        [SerializeField]
        private SubclassDefinition[] _subclasses = Array.Empty<SubclassDefinition>();

        [SerializeField]
        private StartingItem[] _startingKit = Array.Empty<StartingItem>();

        [SerializeField]
        private WeaponClass[] _allowedWeapons = Array.Empty<WeaponClass>();

        [SerializeField]
        private CastFocus _castFocus;

        [SerializeField]
        private ClassTreeNode[] _tree = Array.Empty<ClassTreeNode>();

        [SerializeField]
        private TreeBranch[] _branches = Array.Empty<TreeBranch>();

        [SerializeField]
        private int[] _tierLevels = { 1, 2, 5, 10, 15, 20, 30 };

        /// The equipped items of the starting kit, by EquipSlot.
        public ItemConfig[] StartingEquipment()
        {
            ItemConfig[] equipment = new ItemConfig[InventoryComponent.EquipmentCapacity];

            foreach (StartingItem entry in _startingKit)
            {
                if (entry.IsEquipped && entry.Item != null)
                    equipment[(int)entry.Slot] = entry.Item;
            }

            return equipment;
        }

        public static int WheelBit(int wheel, int spell)
        {
            return 1 << (wheel * WheelBits + spell);
        }

        /// Spell in the slot of the layout, -1 for a free slot.
        public static int GetSlotSpell(long layout, int slot)
        {
            return (int)((layout >> (slot * SlotBits)) & ((1 << SlotBits) - 1)) - 1;
        }

        public static long SetSlotSpell(long layout, int slot, int spell)
        {
            long mask = ((1L << SlotBits) - 1) << (slot * SlotBits);

            return (layout & ~mask) | ((long)(spell + 1) << (slot * SlotBits));
        }

        /// First slot from `first` on holding the spell (-1: a free slot), -1 when none does.
        public static int FindSlot(long layout, int spell, int first = 0, int count = SlotCount)
        {
            for (int slot = first; slot < first + count; slot++)
            {
                if (GetSlotSpell(layout, slot) == spell)
                    return slot;
            }

            return -1;
        }

        public static bool IsInWheel(long layout, int wheel, int spell)
        {
            return FindSlot(layout, spell, wheel * SpellWheelSize, SpellWheelSize) >= 0;
        }

        /// The wheels of a class are opened by its spell memory skill, from the skill slot (Q: wheel I, E: wheel II) it is put in.
        public bool HasSpellWheels => Array.Exists(_skills, skill => skill.Kind == AbilityKind.SpellMemory);

        private static long DefaultLayout()
        {
            long layout = 0;

            for (int slot = 0; slot < SlotCount; slot++)
                layout = SetSlotSpell(layout, slot, slot);

            return layout;
        }

        public SubclassDefinition GetSubclass(int subclass)
        {
            return AreSubclassesEnabled && subclass >= 0 && subclass < _subclasses.Length ? _subclasses[subclass] : null;
        }

        /// Rank 1 of every entry: a class without a tree offers all it has.
        public const long AllRanks = 0x5555555555555555L;

        /// Rank of an entry in ranks packed by EntryRanks, 0 for an entry not learned.
        public static int RankOf(long ranks, int index)
        {
            return index >= 0 && index < 64 / RankBits ? (int)((ranks >> (index * RankBits)) & ((1 << RankBits) - 1)) : 0;
        }

        public bool IsSkillAvailable(int index, long skillRanks)
        {
            return index < _skills.Length && RankOf(skillRanks, index) > 0;
        }

        public bool IsSpellAvailable(int index, long spellRanks)
        {
            return index >= 0 && index < _spells.Length && RankOf(spellRanks, index) > 0;
        }

        public int AvailablePerkMask(long perkRanks)
        {
            int mask = 0;

            for (int i = 0; i < _perks.Length; i++)
            {
                if (RankOf(perkRanks, i) > 0)
                    mask |= 1 << i;
            }

            return mask;
        }

        /// Share of the perk's full value its rank gives: every rank adds an equal step, the last one gives all of it.
        public float PerkScale(int perk, long perkRanks)
        {
            int node = FindNode(TreeNodeKind.Perk, perk);

            return node < 0 ? 1f : Mathf.Clamp01((float)RankOf(perkRanks, perk) / Mathf.Max(1, _tree[node].Ranks));
        }

        /// The second rank of a skill shortens its cooldown by a quarter.
        public static float SkillCooldownScale(long skillRanks, int skill)
        {
            return RankOf(skillRanks, skill) > 1 ? 0.75f : 1f;
        }

        /// The second rank of a spell adds a charge.
        public static int SpellRankCharges(long spellRanks, int spell)
        {
            return Mathf.Max(0, RankOf(spellRanks, spell) - 1);
        }

        /// Summed values of the equipped perks, scaled by their ranks, indexed by PerkEffect.
        public void SumPerkEffects(int perkMask, long perkRanks, float[] values)
        {
            Array.Clear(values, 0, values.Length);

            for (int i = 0; i < _perks.Length; i++)
            {
                if ((perkMask & (1 << i)) == 0)
                    continue;

                float scale = PerkScale(i, perkRanks);
                values[(int)_perks[i].Effect] += _perks[i].Value * scale;
                values[(int)_perks[i].SecondEffect] += _perks[i].SecondValue * scale;
            }
        }

        public bool HasPerkEffect(int perkMask, PerkEffect effect)
        {
            for (int i = 0; i < _perks.Length; i++)
            {
                if ((perkMask & (1 << i)) != 0 && (_perks[i].Effect == effect || _perks[i].SecondEffect == effect))
                    return true;
            }

            return false;
        }

        /// Index of the tree node that teaches the entry, -1 when no node does.
        public int FindNode(TreeNodeKind kind, int entry)
        {
            for (int i = 0; i < _tree.Length; i++)
            {
                if (_tree[i].Kind == kind && _tree[i].Entry == entry)
                    return i;
            }

            return -1;
        }

        public static int TreePoints(int level)
        {
            return Mathf.Max(0, level - 1);
        }

        public int NodeRank(byte[] ranks, int node)
        {
            return _tree[node].IsRoot ? 1 : node < ranks.Length ? ranks[node] : 0;
        }

        public int SpentPoints(byte[] ranks)
        {
            int spent = 0;

            for (int i = 0; i < _tree.Length; i++)
                spent += _tree[i].IsRoot ? 0 : NodeRank(ranks, i);

            return spent;
        }

        public bool IsTierOpen(int tier, int level)
        {
            return tier >= 0 && tier < _tierLevels.Length && level >= _tierLevels[tier];
        }

        public bool IsGateOpen(byte[] ranks)
        {
            for (int i = 0; i < _tree.Length; i++)
            {
                if (_tree[i].IsGate && _tree[i].Kind != TreeNodeKind.Pending && NodeRank(ranks, i) == 0)
                    return false;
            }

            return true;
        }

        /// Closed by the gate: while the first picks are not all learned, only their first ranks are open.
        public bool IsGated(byte[] ranks, int node)
        {
            ClassTreeNode n = _tree[node];

            return !n.IsRoot && !IsGateOpen(ranks) && !(n.IsGate && NodeRank(ranks, node) == 0);
        }

        public bool CanLearn(byte[] ranks, int node, int level)
        {
            ClassTreeNode n = _tree[node];

            return n.Kind != TreeNodeKind.Pending && !n.IsRoot && NodeRank(ranks, node) < n.Ranks && IsTierOpen(n.Tier, level)
                && IsParentLearned(ranks, node) && !IsGated(ranks, node) && SpentPoints(ranks) < TreePoints(level);
        }

        /// The node to learn first is learned; a pending node (not in the game yet) does not block the way: its own parent counts.
        public bool IsParentLearned(byte[] ranks, int node)
        {
            int parent = _tree[node].Parent;

            return parent < 0 || NodeRank(ranks, parent) > 0 || (_tree[parent].Kind == TreeNodeKind.Pending && IsParentLearned(ranks, parent));
        }

        /// A rank goes back while nothing leans on it: the last rank of a node stays while a child is learned, and a gate node stays
        /// while anything past the gate is learned.
        public bool CanForget(byte[] ranks, int node)
        {
            ClassTreeNode n = _tree[node];
            int rank = NodeRank(ranks, node);

            if (n.IsRoot || rank == 0)
                return false;

            if (rank > 1)
                return true;

            ranks[node]--;
            bool isFree = true;

            for (int i = 0; i < _tree.Length && isFree; i++)
                isFree = NodeRank(ranks, i) == 0 || _tree[i].IsRoot || (IsParentLearned(ranks, i) && !(n.IsGate && !_tree[i].IsGate));

            ranks[node]++;

            return isFree;
        }

        /// A loaded tree that breaks a rule (another class, an older tree, a lower level) starts over empty.
        public void FitTree(byte[] ranks, int level)
        {
            bool isGateOpen = IsGateOpen(ranks);
            bool isValid = SpentPoints(ranks) <= TreePoints(level);

            for (int i = 0; i < ranks.Length && isValid; i++)
            {
                if (i >= _tree.Length)
                {
                    isValid = ranks[i] == 0;

                    continue;
                }

                ClassTreeNode n = _tree[i];

                if (n.IsRoot || ranks[i] == 0)
                    continue;

                isValid = n.Kind != TreeNodeKind.Pending && ranks[i] <= n.Ranks && IsTierOpen(n.Tier, level) && IsParentLearned(ranks, i)
                    && (isGateOpen || (n.IsGate && ranks[i] == 1));
            }

            if (!isValid)
                Array.Clear(ranks, 0, ranks.Length);

            for (int i = 0; i < _tree.Length && i < ranks.Length; i++)
            {
                if (_tree[i].IsRoot)
                    ranks[i] = 1;
            }
        }

        /// Ranks of the perks, skills or spells the tree teaches, packed RankBits per entry index.
        public long EntryRanks(byte[] ranks, TreeNodeKind kind)
        {
            if (!HasTree)
                return AllRanks;

            long packed = 0;

            for (int i = 0; i < _tree.Length; i++)
            {
                int entry = _tree[i].Entry;

                if (_tree[i].Kind == kind && entry >= 0 && entry < 64 / RankBits)
                    packed |= (long)Mathf.Min(NodeRank(ranks, i), (1 << RankBits) - 1) << (entry * RankBits);
            }

            return packed;
        }

        /// WeaponClass bits the class may use: the always allowed ones and those of the learned weapon nodes; MagicBit for magical items.
        public int WeaponMask(byte[] ranks)
        {
            int mask = 0;

            foreach (WeaponClass weaponClass in _allowedWeapons)
                mask |= 1 << (int)weaponClass;

            for (int i = 0; i < _tree.Length; i++)
            {
                if (_tree[i].Kind == TreeNodeKind.Weapon && NodeRank(ranks, i) > 0)
                    mask |= _tree[i].Entry;
            }

            return mask;
        }

        /// The branch with the most learned ranks gives its title, once it leads the others by a margin.
        public string TreeTitle(byte[] ranks)
        {
            int[] sums = new int[_branches.Length];

            for (int i = 0; i < _tree.Length; i++)
            {
                if (_tree[i].Branch >= 0 && _tree[i].Branch < sums.Length)
                    sums[_tree[i].Branch] += NodeRank(ranks, i);
            }

            int best = -1;
            int second = 0;

            for (int b = 0; b < sums.Length; b++)
            {
                if (string.IsNullOrEmpty(_branches[b].Title))
                    continue;

                if (best < 0 || sums[b] > sums[best])
                {
                    second = best < 0 ? second : Mathf.Max(second, sums[best]);
                    best = b;
                }
                else
                {
                    second = Mathf.Max(second, sums[b]);
                }
            }

            return best >= 0 && sums[best] >= 6 && sums[best] >= second + 3 ? _branches[best].Title : string.Empty;
        }

        /// Progression.md: perk slots open at levels 1, 5, 15, 20.
        public static int PerkCountForLevel(int level)
        {
            return CountOpened(s_perkSlotLevels, level);
        }

        public static int PerkSlotLevel(int slot)
        {
            return s_perkSlotLevels[Mathf.Clamp(slot, 0, s_perkSlotLevels.Length - 1)];
        }

        /// The E skill slot opens at level 10.
        public static int SkillSlotCountForLevel(int level)
        {
            return CountOpened(s_skillSlotLevels, level);
        }

        public static int SkillSlotLevel(int slot)
        {
            return s_skillSlotLevels[Mathf.Clamp(slot, 0, s_skillSlotLevels.Length - 1)];
        }

        /// Subclasses are chosen one by one at levels 30, 40, 50; before the first only the shared entries are there.
        public static int SubclassCountForLevel(int level)
        {
            return CountOpened(s_subclassLevels, level);
        }

        public static int SubclassLevel(int index)
        {
            return s_subclassLevels[Mathf.Clamp(index, 0, s_subclassLevels.Length - 1)];
        }

        private static int CountOpened(int[] levels, int level)
        {
            int count = 0;

            while (count < levels.Length && level >= levels[count])
                count++;

            return count;
        }
    }
}
