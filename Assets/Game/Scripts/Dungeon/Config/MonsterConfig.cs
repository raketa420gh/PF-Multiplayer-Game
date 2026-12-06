using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    [System.Serializable]
    public struct MonsterAttachment
    {
        public ArmorVisual Visual;
        public Color Color;
    }

    /// A channelled beam spell (the skeleton mage): turn to the target, cast, then hold a beam on its chest that hurts every tick.
    [System.Serializable]
    public struct MonsterSpell
    {
        [Tooltip("Metres the beam reaches; 0 = the monster casts nothing")]
        public float Range;

        [Tooltip("Seconds of the cast before the staff goes up and the beam starts")]
        public float CastTime;

        [Tooltip("Seconds between two ticks of the beam's damage")]
        public float TickInterval;

        [Tooltip("Magical damage of one tick")]
        public int TickDamage;

        [Tooltip("Degrees off its facing the target may stand at to start the cast")]
        public float StartAngle;

        [Tooltip("Degrees off its facing past which the target counts as behind its back: the spell breaks")]
        public float BackAngle;

        [Tooltip("Degrees per second the caster turns after the target while casting and channelling")]
        public float TrackSpeed;
    }

    public enum MonsterTier : byte
    {
        Common,
        Elite,
        Nightmare
    }

    [CreateAssetMenu(menuName = "Game/Dungeon/Monster Config")]
    public sealed class MonsterConfig : ScriptableObject
    {
        public string DisplayName => _displayName;
        public MonsterTier Tier => _tier;
        public int MaxHealth => _maxHealth;
        public float DamageMultiplier => _damageMultiplier;
        public float MoveSpeed => _moveSpeed;
        public float ActionSpeed => _actionSpeed;
        public float AggroRange => _aggroRange;
        public float LeashRange => _leashRange;
        public float ArmorReduction => _armorReduction;
        public float MagicReduction => _magicReduction;
        public int WeaponIndex => _weaponIndex;
        public int Experience => _experience;
        public LootTableConfig LootTable => _lootTable;
        public bool IsRanged => _isRanged;
        public bool CanBlock => _canBlock;
        public bool PicksAttack => _picksAttack;
        public bool IsDirect => _isDirect;
        public bool IsDormant => _isDormant;
        public float AttackPauseMin => _attackPause.x;
        public float AttackPauseMax => _attackPause.y;
        public Material BodyMaterial => _bodyMaterial;
        public float Scale => _scale;
        public bool IsUndead => _isUndead;
        public bool IsBoss => _isBoss;
        public float LungeImpulse => _lungeImpulse;
        public float ChargeSpeed => _chargeSpeed;
        public bool IsCharger => _chargeSpeed > 0f;
        public float HitSlow => _hitSlow;
        public MonsterAttachment[] Attachments => _attachments;
        public DungeonSound Voice => _voice;
        public MonsterSoundConfig Sounds => _sounds;
        public float PatrolRadius => _patrolRadius;
        public MonsterSpell Spell => _spell;
        public bool IsCaster => _spell.Range > 0f;

        [SerializeField]
        private string _displayName = "Skeleton";

        [SerializeField]
        private MonsterTier _tier;

        [SerializeField]
        private int _maxHealth = 100;

        [SerializeField]
        private float _damageMultiplier = 1f;

        [SerializeField]
        private float _moveSpeed = 270f;

        [SerializeField]
        private float _actionSpeed = 1f;

        [SerializeField]
        private float _aggroRange = 9f;

        [SerializeField]
        private float _leashRange = 22f;

        [SerializeField, Range(-0.5f, 0.65f)]
        private float _armorReduction;

        [SerializeField, Range(-0.5f, 0.65f)]
        private float _magicReduction;

        [SerializeField]
        private int _weaponIndex;

        [SerializeField]
        private int _experience = 25;

        [SerializeField]
        private LootTableConfig _lootTable;

        [SerializeField]
        private bool _isRanged;

        [SerializeField]
        private bool _canBlock;

        [SerializeField, Tooltip("Every attack of the weapon starts from the rest: one is picked at random instead of chaining them as a series")]
        private bool _picksAttack;

        [SerializeField, Tooltip("Walks straight up to the target and strikes: no sidestepping around it in a fight")]
        private bool _isDirect;

        [SerializeField, Tooltip("Lies folded on the floor until an adventurer comes into the aggro range, then gets up; folds back down when it dies")]
        private bool _isDormant;

        [SerializeField]
        private Vector2 _attackPause = new(0.6f, 1.5f);

        [SerializeField]
        private Material _bodyMaterial;

        [SerializeField]
        private float _scale = 1f;

        [SerializeField]
        private bool _isUndead = true;

        [SerializeField]
        private bool _isBoss;

        [SerializeField]
        private float _lungeImpulse;

        [SerializeField, Tooltip("Move speed rating of the ram through the active phase of the attack; 0 = fights on the spot")]
        private float _chargeSpeed;

        [SerializeField, Tooltip("Move speed % a landed blow takes off the victim for 7 s, stacking up to 5 times (DaD spider Paralyze); 0 = none")]
        private float _hitSlow;

        [SerializeField]
        private MonsterAttachment[] _attachments = System.Array.Empty<MonsterAttachment>();

        [SerializeField]
        private DungeonSound _voice = DungeonSound.Rattle;

        [SerializeField, Tooltip("Recorded sounds of this monster kind; without them the synthesized voice plays")]
        private MonsterSoundConfig _sounds;

        [SerializeField, Tooltip("Walks between random points this far from its post while calm; 0 = stands at the post")]
        private float _patrolRadius;

        [SerializeField]
        private MonsterSpell _spell;
    }
}
