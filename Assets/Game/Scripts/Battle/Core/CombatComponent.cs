using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public enum CombatState : byte
    {
        Idle,
        Equip,
        Attack,
        Deflected,
        BlockRaise,
        Block,
        BlockImpact,
        Draw,
        Reload,
        Stagger,
        Busy,
        /// The kick of a shot from a weapon loaded by hand, before it is back at rest.
        Recoil,
        /// A bow's hip quiver refilled from the one on the back.
        Restock
    }

    public enum AttackPhase : byte
    {
        None,
        Windup,
        Active,
        Recovery
    }

    /// Stats that scale combat: implemented by the adventurer (class + gear) and by monsters.
    public interface ICombatStats
    {
        float GetDamageMultiplier(DamageType type);
        float ActionSpeed { get; }
        float HandlingSpeed { get; }
        float MoveSpeedMultiplier { get; }
    }

    /// One released shot of a ranged weapon; the shooter's class may change it before it flies.
    public struct ShotRequest
    {
        public int Damage;
        public float Speed;
        public float Gravity;
        public int Count;
        public float Spread;
        public float ReloadTime;
        public byte Effect;
        public float EffectMagnitude;
        public float EffectDuration;
        public ProjectileFlags Flags;
        /// Ammunition item left where the shot stops, 0 for none; of a volley only the middle one is real.
        public short Item;
        public byte ItemRarity;
        /// Damage of a second projectile flying beside the shot, 0 for none; it carries no effects and leaves no item.
        public int TwinDamage;
    }

    public sealed class CombatComponent : NetworkBehaviour, DamageReceiverComponent.IOwner
    {
        /// Optional: class perks and buffs of the shooter on every released shot, reload pace and the bolts of weapons loaded by hand.
        public interface IShotModifier
        {
            float ReloadSpeed { get; }
            float DrawSpeed { get; }

            void ModifyShot(ref ShotRequest shot);
            int CountAmmo(int slot);
            void ConsumeAmmo(int slot);
        }

        public const byte NoWeapon = 255;
        /// Seconds a weapon loaded by hand kicks after a shot; its release clip is as long.
        public const float RecoilTime = 0.25f;

        public event Action<Vector3, Vector3, ImpactSurface> OnWorldHit;

        /// Every weapon the prefab knows about; slots map onto this catalog.
        public WeaponConfig[] Catalog => _loadout;
        public int SlotCount => _slotCount;
        /// While a weapon is put away it stays the one in the hand, though its slot may hold the empty hands already;
        /// once it is away the chosen one is in the hand, before the tick that commits WeaponSlot.
        public int WeaponIndex => State != CombatState.Equip ? GetWeaponIndex(WeaponSlot)
            : IsUnequipping ? _unequipWeapon : GetWeaponIndex(_pendingSlot);
        public WeaponConfig Weapon => _loadout[WeaponIndex];
        /// The weapon in the off hand next to the main one (a dagger beside a sword): it strikes with the right button
        /// instead of a block. NoWeapon when the off hand is empty or part of the main entry (a shield).
        public int OffWeaponIndex => GetOffWeaponIndex(HandSlot);
        /// The slot whose weapon is in the hand: the chosen one once the previous weapon is put away.
        public int HandSlot => State == CombatState.Equip && !IsUnequipping ? _pendingSlot : WeaponSlot;
        public WeaponConfig OffWeapon => OffWeaponIndex != NoWeapon ? _loadout[OffWeaponIndex] : null;
        /// The weapon of the attack under way: the off hand's during its own series.
        public WeaponConfig AttackWeapon => IsOffAttack && OffWeapon != null ? OffWeapon : Weapon;
        public MeleeAttackConfig Attack => IsRiposte ? AttackWeapon.Riposte : AttackWeapon.Attacks[Mathf.Min(AttackIndex, AttackWeapon.Attacks.Length - 1)];
        public float StateTime => Runner.SecondsSince(StateTick) * TimeScale;
        public float EquipTime => _config.EquipTime;
        /// The first part of an Equip: the weapon in the hand is being put away, the chosen one is taken out after it.
        public bool IsUnequipping => State == CombatState.Equip && StateTime < _stateDuration;
        /// Seconds into the clip of the part of an Equip under way.
        public float EquipClipTime => IsUnequipping ? StateTime : StateTime - _stateDuration + (IsRisingEmpty ? Weapon.EquipShown : 0f);
        /// The hands have just put a weapon away along its clip and are down already: they skip the sink of their own take-out.
        public bool IsRisingEmpty => State == CombatState.Equip && _stateDuration > 0f && !IsUnequipping && _loadout[_unequipWeapon].UnequipTime > 0f;
        /// The weapon is in the hand, not yet taken out or already put away.
        public bool IsWeaponOut => State != CombatState.Equip || (IsUnequipping
            ? Weapon.UnequipTime <= 0f || StateTime < Weapon.UnequipHidden
            : Weapon.EquipTime <= 0f || EquipClipTime >= Weapon.EquipShown);
        public bool IsComboWindowOpen => State == CombatState.Attack && Attack.IsComboWindow(StateTime);
        public bool IsComboQueued => _comboQueued;
        public bool IsSeriesReady => Runner.Tick >= _seriesReadyTick;
        public bool IsOffSeriesReady => Runner.Tick >= _offSeriesReadyTick;
        public float DrawPower => State == CombatState.Draw ? Weapon.Ranged.GetPower(StateTime) : 0f;
        public float BusyProgress => State == CombatState.Busy && _stateDuration > 0f ? Mathf.Clamp01(StateTime / _stateDuration) : 0f;
        public float BusyTimeLeft => State == CombatState.Busy ? Mathf.Max(0f, _stateDuration - StateTime) : 0f;
        public byte BusyKind => _busyKind;
        public float ReloadProgress => State == CombatState.Reload && _stateDuration > 0f ? Mathf.Clamp01(StateTime / _stateDuration) : 0f;
        public float TimeScale => State switch
        {
            CombatState.BlockRaise => ActionSpeed * _blockRaiseSpeed,
            CombatState.Attack => ActionSpeed,
            CombatState.Draw => ActionSpeed * (_shotModifier?.DrawSpeed ?? 1f),
            CombatState.Equip or CombatState.Reload or CombatState.Restock => _stats?.HandlingSpeed ?? 1f,
            CombatState.Busy => _busySpeed,
            _ => 1f
        };
        public float ActionSpeed => (_stats?.ActionSpeed ?? 1f) * _config.BaseActionSpeed;
        public Hitbox[] BlockHitboxes => _blockHitboxes;
        public DamageReceiverComponent Receiver => _receiver;
        public ProjectileComponent Projectiles => _projectiles;
        public FighterBodyComponent Body => _body;
        public bool IsBlocking => State == CombatState.Block;
        /// As in DaD the guard stops blows from the moment it starts to rise: what the weapon covers on its way is covered.
        public bool IsGuarding => State is CombatState.BlockRaise or CombatState.Block;
        /// Real seconds the bounce under way lasts: longer off a guard than off a wall.
        public float DeflectTime => State == CombatState.Deflected ? _stateDuration : 0f;
        public bool IsPeaceful => _isPeaceful;
        /// A weapon loaded by hand has a bolt on the string.
        public bool IsLoaded => (_loadedSlots & (1 << WeaponSlot)) != 0;
        /// Arrows left at the hip of a bow with a quiver, no more than the bag still has; a weapon without one never runs out.
        public int QuiverArrows => Weapon.IsRanged && Weapon.Ranged.QuiverSize > 0 ? Mathf.Min(Weapon.Ranged.QuiverSize - _spentArrows[WeaponSlot], CountAmmo()) : int.MaxValue;

        public AttackPhase Phase
        {
            get
            {
                if (State != CombatState.Attack)
                    return AttackPhase.None;

                float time = StateTime;
                MeleeAttackConfig attack = Attack;

                return time < attack.ActiveStart ? AttackPhase.Windup
                    : time < attack.ActiveEnd ? AttackPhase.Active
                    : AttackPhase.Recovery;
            }
        }

        public float MoveMultiplier
        {
            get
            {
                return State switch
                {
                    CombatState.Attack => Mathf.Lerp(Attack.MoveMultiplier, 1f, _attackSlowRelief),
                    CombatState.BlockRaise or CombatState.Block => Mathf.Lerp(Weapon.Block.MoveMultiplier, 1f, _blockSlowRelief),
                    CombatState.BlockImpact => Mathf.Lerp(Weapon.Block.ReactionMoveMultiplier, 1f, _blockSlowRelief),
                    CombatState.Draw => Weapon.Ranged.DrawMoveMultiplier,
                    CombatState.Deflected => _config.DeflectedMoveMultiplier,
                    // Taken damage does not slow: only a stun does.
                    CombatState.Stagger => IsHitStagger ? 1f : _config.StaggerMoveMultiplier,
                    // Taking a weapon out does not slow: the pace changes once, to the new weapon's.
                    CombatState.Busy => _config.BusyMoveMultiplier,
                    _ => 1f
                };
            }
        }

        [Networked]
        public CombatState State { get; private set; }

        [Networked]
        public int StateTick { get; private set; }

        [Networked]
        public byte AttackIndex { get; private set; }

        /// The attack under way is the riposte of the weapon, not a swing of its series.
        [Networked]
        public NetworkBool IsRiposte { get; private set; }

        /// How the guard took the blow of the BlockImpact under way; its length is the riposte window.
        [Networked]
        public BlockReaction Reaction { get; private set; }

        [Networked]
        public byte WeaponSlot { get; private set; }

        /// The attack under way is a swing of the off-hand weapon's series.
        [Networked]
        public NetworkBool IsOffAttack { get; private set; }

        /// The stagger under way comes from a taken hit, not a stun.
        [Networked]
        private NetworkBool IsHitStagger { get; set; }

        [SerializeField]
        private CombatConfig _config;

        [SerializeField]
        private FighterBodyComponent _body;

        [SerializeField]
        private ProjectileComponent _projectiles;

        [SerializeField]
        private DamageReceiverComponent _receiver;

        [SerializeField]
        private HitboxRoot _hitboxRoot;

        [SerializeField]
        private WeaponConfig[] _loadout;

        [SerializeField]
        private Hitbox[] _blockHitboxes;

        [SerializeField]
        private LayerMask _hitMask;

        [SerializeField]
        private int _slotCount = 4;

        [SerializeField]
        private bool _drawTraces;

        /// Metres between the two arrows of a double shot.
        private const float TwinGap = 0.12f;
        private const int TracePoints = 5;
        /// Metres the tip travels between two parts of a tick, and the most parts: a fast tip covers 40 cm a tick, so a guard
        /// and the body behind it would be met at once and a thin guard passed over.
        private const float TraceStep = 0.05f;
        private const int MaxTraceSteps = 10;
        private const int MaxSlots = 4;

        [Networked]
        private byte _pendingSlot { get; set; }

        [Networked]
        private byte _unequipWeapon { get; set; }

        [Networked]
        private NetworkBool _comboQueued { get; set; }

        /// Tick from which a new series may start after the last one was swung through to its end.
        [Networked]
        private int _seriesReadyTick { get; set; }

        [Networked]
        private int _offSeriesReadyTick { get; set; }

        [Networked]
        private float _stateDuration { get; set; }

        [Networked]
        private byte _busyKind { get; set; }

        [Networked]
        private float _busySpeed { get; set; }

        [Networked]
        private int _worldHitCount { get; set; }

        [Networked]
        private Vector3 _worldHitPoint { get; set; }

        [Networked]
        private Vector3 _worldHitNormal { get; set; }

        [Networked]
        private ImpactSurface _worldHitSurface { get; set; }

        [Networked, Capacity(MaxSlots)]
        private NetworkArray<byte> _slotWeapons => default;

        /// Catalog index + 1 of the off-hand weapon per slot; 0 = none.
        [Networked, Capacity(MaxSlots)]
        private NetworkArray<byte> _slotOffWeapons => default;

        [Networked]
        private NetworkBool _slotsInitialized { get; set; }

        [Networked]
        private byte _loadedSlots { get; set; }

        [Networked, Capacity(MaxSlots)]
        private NetworkArray<byte> _spentArrows => default;

        /// The block button went down while blocking was not allowed (a belt item in hand): it counts again only once let go.
        [Networked]
        private NetworkBool _isBlockButtonSpent { get; set; }

        private struct Tally
        {
            public HitboxRoot Root;
            public int BodyRays;
            public int BlockRays;
            /// The guard was met in an earlier part of the tick than the body: the blade stops there.
            public bool IsStopped;
            public HitZone Zone;
            public Vector3 Point;
            public Vector3 Normal;
            /// Farthest point along the trace, from the grip (0) to the tip (1), where a ray met the body.
            public float Reach;
        }

        private static readonly List<LagCompensatedHit> s_hits = new(32);
        private static readonly List<HitboxRoot> s_rayRoots = new(8);
        private static readonly List<Tally> s_tallies = new(8);
        private readonly List<HitboxRoot> _hitRoots = new(8);
        private ICombatStats _stats;
        private IShotModifier _shotModifier;
        private bool _isBlockHeld;
        private bool _isBlockSuppressed;
        private float _blockSlowRelief;
        private float _attackSlowRelief;
        private float _blockRaiseSpeed = 1f;
        private bool _isGuardSteady;
        private bool _isAttackSuppressed;
        private bool _isPeaceful;
        private int _seriesStart;
        private int _renderedWorldHits;
        private bool _hasWorldHit;
        private LagCompensatedHit _worldHit;
        private float _worldHitReach;

        public override void Spawned()
        {
            _receiver.SetOwner(this);
            _renderedWorldHits = _worldHitCount;

            if (HasStateAuthority && !_slotsInitialized)
            {
                for (int i = 0; i < MaxSlots; i++)
                    _slotWeapons.Set(i, (byte)(i < _loadout.Length ? i : 0));

                _slotsInitialized = true;
            }
        }

        public override void Render()
        {
            if (_renderedWorldHits != _worldHitCount)
                OnWorldHit?.Invoke(_worldHitPoint, _worldHitNormal, _worldHitSurface);

            _renderedWorldHits = _worldHitCount;
        }

        public void SetStats(ICombatStats stats)
        {
            _stats = stats;
        }

        public void SetShotModifier(IShotModifier modifier)
        {
            _shotModifier = modifier;
        }

        /// While a spell is readied the secondary button casts instead of blocking.
        public void SetBlockSuppressed(bool isSuppressed)
        {
            _isBlockSuppressed = isSuppressed;
        }

        /// Share of the raised block's move slow taken off: 1 keeps the full pace (a class perk or skill).
        public void SetBlockSlowRelief(float share)
        {
            _blockSlowRelief = Mathf.Clamp01(share);
        }

        /// Share of an attack's move slow taken off (a class perk).
        public void SetAttackSlowRelief(float share)
        {
            _attackSlowRelief = Mathf.Clamp01(share);
        }

        /// The swing the next series opens with: a monster whose attacks each start from the rest picks one of them.
        public void SetSeriesStart(int index)
        {
            _seriesStart = index;
        }

        /// The guard goes up this many times faster (a class perk).
        public void SetBlockRaiseSpeed(float speed)
        {
            _blockRaiseSpeed = speed;
        }

        /// Every blow meets the raised block as a weak one (a class skill).
        public void SetGuardSteady(bool isSteady)
        {
            _isGuardSteady = isSteady;
        }

        /// While a belt item is in hand the primary button uses it instead of attacking.
        public void SetAttackSuppressed(bool isSuppressed)
        {
            _isAttackSuppressed = isSuppressed;
        }

        /// Hub outside the fencing hall: no swing, shot, cast or throw starts; blocking still works.
        public void SetPeaceful(bool isPeaceful)
        {
            _isPeaceful = isPeaceful;
        }

        public int GetWeaponIndex(int slot)
        {
            int index = _slotWeapons[Mathf.Clamp(slot, 0, MaxSlots - 1)];

            return index < _loadout.Length ? index : 0;
        }

        public int GetOffWeaponIndex(int slot)
        {
            int index = _slotOffWeapons[Mathf.Clamp(slot, 0, MaxSlots - 1)] - 1;

            return index >= 0 && index < _loadout.Length ? index : NoWeapon;
        }

        /// Where a shot of the weapon leaves: its muzzle, if it has one, else the eye.
        public Vector3 GetShotOrigin(RangedConfig ranged)
        {
            return ranged.Muzzle != Vector3.zero ? _body.UpperToWorld(ranged.Muzzle) : _body.EyePosition;
        }

        public int FindCatalogIndex(WeaponConfig config)
        {
            return Array.IndexOf(_loadout, config);
        }

        /// Assigns which catalog weapon a weapon slot holds. State authority only.
        /// isPutAway: the hands are emptied on purpose, so the weapon leaving them is put away along its clip.
        /// offIndex: catalog index of a weapon in the off hand that fights on its own; negative = none.
        public void SetSlotWeapon(int slot, int catalogIndex, bool isPutAway = false, int offIndex = -1)
        {
            byte index = (byte)Mathf.Clamp(catalogIndex, 0, _loadout.Length - 1);
            // Kept one up, so the zero every slot starts with means none.
            byte off = offIndex >= 0 && offIndex < _loadout.Length ? (byte)(offIndex + 1) : (byte)0;
            int previous = GetWeaponIndex(slot);
            bool isInitialized = _slotsInitialized;
            bool isChanged = !isInitialized || _slotWeapons[slot] != index || _slotOffWeapons[slot] != off;
            _slotWeapons.Set(slot, index);
            _slotOffWeapons.Set(slot, off);
            _slotsInitialized = true;

            // The slot being taken out, not the one still committed: a set key pressed this tick is not overridden.
            if (isChanged && slot == _pendingSlot && State != CombatState.Busy)
                StartEquip(slot, previous, isPutAway && isInitialized);
        }

        /// Switches sets as if the player pressed the slot key.
        public void RequestSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 0, _slotCount - 1);

            if (slot == WeaponSlot || State != CombatState.Idle)
                return;

            StartEquip(slot, WeaponIndex, true);
        }

        public void SetInitialSlot(int slot)
        {
            WeaponSlot = (byte)Mathf.Clamp(slot, 0, _slotCount - 1);
            _pendingSlot = WeaponSlot;
        }

        public void ResetState()
        {
            SetState(CombatState.Idle);
            UpdateBlockHitboxes();
        }

        /// Interrupts combat for a cast, a consumable or an interaction. Duration is in seconds, speed only sets the animation pace.
        public bool StartBusy(float duration, byte kind, float speed = 1f)
        {
            if (State is CombatState.Attack or CombatState.Stagger or CombatState.Busy)
                return false;

            SetState(CombatState.Busy, duration * speed);
            _busyKind = kind;
            _busySpeed = speed;
            UpdateBlockHitboxes();

            return true;
        }

        /// The same slot's weapon taken out again (another belt item into the empty hands): its take-out alone, no put-away.
        public void Retake()
        {
            if (State is CombatState.Idle or CombatState.Equip)
                StartEquip(_pendingSlot, WeaponIndex, false);
        }

        public void CancelBusy()
        {
            if (State == CombatState.Busy)
                SetState(CombatState.Idle);
        }

        public void Stagger(float duration)
        {
            SetState(CombatState.Stagger, duration);
            UpdateBlockHitboxes();
        }

        public void Simulate(NetworkButtons buttons, NetworkButtons previous)
        {
            WeaponConfig weapon = Weapon;
            // Two weapons: each hand strikes with its own button and neither blocks.
            bool hasOff = OffWeapon != null && !weapon.IsRanged && !_isPeaceful;
            bool canAttack = !_isAttackSuppressed && !_isPeaceful;
            bool isAttackHeld = buttons.IsSet(weapon.AttackButton) && canAttack;
            bool isAttackPressed = buttons.WasPressed(previous, weapon.AttackButton) && canAttack;
            // RMB that put a belt item away is no block: the button has to be let go and pressed again.
            _isBlockButtonSpent = buttons.IsSet(weapon.BlockButton) && (_isBlockButtonSpent || _isBlockSuppressed);
            bool isBlockFree = !_isBlockSuppressed && !_isBlockButtonSpent;
            bool isOffHeld = hasOff && buttons.IsSet(weapon.BlockButton) && isBlockFree;
            bool isOffPressed = hasOff && buttons.WasPressed(previous, weapon.BlockButton) && isBlockFree;
            bool isBlockHeld = !hasOff && buttons.IsSet(weapon.BlockButton) && weapon.Block.CanBlock && isBlockFree;
            bool isBlockPressed = !hasOff && buttons.WasPressed(previous, weapon.BlockButton) && isBlockFree;
            bool isReloadPressed = buttons.WasPressed(previous, PlayerInputButtons.Reload);
            int requestedSlot = GetRequestedSlot(buttons, previous);

            // A set key is never lost: it also takes over an equip under way or a raised block.
            if (requestedSlot >= 0 && requestedSlot != _pendingSlot && State is CombatState.Equip or CombatState.BlockRaise or CombatState.Block)
                StartEquip(requestedSlot, WeaponIndex, true);

            float time = StateTime;
            _isBlockHeld = isBlockHeld;

            switch (State)
            {
                case CombatState.Idle:
                    if (isOffPressed && IsOffSeriesReady)
                        StartAttack(0, true);
                    else
                        SimulateIdle(weapon, buttons, previous, isAttackHeld, isAttackPressed, isBlockHeld, isReloadPressed);
                    break;

                case CombatState.Equip:
                    if (time < _stateDuration)
                        break;

                    WeaponSlot = _pendingSlot;

                    if (EquipClipTime >= GetEquipTime(Weapon.EquipTime))
                        SetState(CombatState.Idle);
                    break;

                case CombatState.Attack:
                    SimulateAttack(AttackWeapon, time, IsOffAttack ? isOffHeld : isAttackHeld);
                    break;

                case CombatState.Reload:
                    if (time < _stateDuration)
                        break;

                    if (weapon.Ranged.IsManualReload)
                        LoadBolt();

                    SetState(CombatState.Idle);
                    break;

                case CombatState.Restock:
                    if (isBlockPressed)
                    {
                        SetState(CombatState.Idle);
                    }
                    else if (time >= _stateDuration)
                    {
                        Restock();
                        SetState(CombatState.Idle);
                    }
                    break;

                case CombatState.Deflected:
                case CombatState.Stagger:
                case CombatState.Busy:
                case CombatState.Recoil:
                    if (time >= _stateDuration)
                        SetState(CombatState.Idle);
                    break;

                case CombatState.BlockRaise:
                case CombatState.Block:
                    // No blow leaves a guard still on its way up: one asked for then waits for it to stand, or to be let go.
                    if (isAttackPressed && IsSeriesReady)
                        _comboQueued = true;

                    if (_comboQueued && (State == CombatState.Block || time >= weapon.Block.RaiseTime || !isBlockHeld))
                        StartAttack(0);
                    else if (!isBlockHeld)
                        SetState(CombatState.Idle);
                    else if (State == CombatState.BlockRaise && time >= weapon.Block.RaiseTime)
                        SetState(CombatState.Block);
                    break;

                case CombatState.BlockImpact:
                    // The block button pressed once more strikes back while the guard is still driven away, so a heavy blow leaves
                    // more time for it than a light one; only a block taken on the weapon itself opens the riposte, not a shield's.
                    if (isBlockPressed && weapon.HasRiposte && !weapon.HasShield)
                        StartRiposte();
                    else if (time >= _stateDuration)
                        SetState(isBlockHeld ? CombatState.Block : CombatState.Idle);
                    break;

                case CombatState.Draw:
                    if (isBlockPressed || _isPeaceful)
                        SetState(CombatState.Idle);
                    else if (!isAttackHeld)
                        ReleaseDraw(weapon.Ranged, time);
                    break;
            }

            UpdateBlockHitboxes();
        }

        private void SimulateIdle(WeaponConfig weapon, NetworkButtons buttons, NetworkButtons previous,
            bool isAttackHeld, bool isAttackPressed, bool isBlockHeld, bool isReloadPressed)
        {
            int slot = GetRequestedSlot(buttons, previous);

            if (slot >= 0 && slot != WeaponSlot)
            {
                StartEquip(slot, WeaponIndex, true);
            }
            else if (weapon.IsRanged && isBlockHeld && weapon.Block.CanBlock)
            {
                SetState(CombatState.BlockRaise);
            }
            else if (weapon.IsRanged && weapon.Ranged.IsManualReload)
            {
                if (isAttackPressed && IsLoaded)
                    Shoot(weapon.Ranged, 1f);
                else if (isReloadPressed && !IsLoaded && HasAmmo())
                    SetState(CombatState.Reload, GetReloadTime(weapon.Ranged));
            }
            else if (weapon.IsRanged)
            {
                if (isAttackHeld && QuiverArrows > 0)
                    SetState(CombatState.Draw);
                else if (isReloadPressed && QuiverArrows < Mathf.Min(weapon.Ranged.QuiverSize, CountAmmo()))
                    SetState(CombatState.Restock, weapon.Ranged.RestockTime / (_shotModifier?.ReloadSpeed ?? 1f));
            }
            else if (isAttackPressed && IsSeriesReady)
            {
                StartAttack(Mathf.Min(_seriesStart, weapon.Attacks.Length - 1));
            }
            else if (isBlockHeld)
            {
                SetState(CombatState.BlockRaise);
            }
        }

        /// Holding the attack button keeps queueing the next swing up to the last of the series; once that one is over
        /// a new series waits out the weapon's combo cooldown.
        private void SimulateAttack(WeaponConfig weapon, float time, bool isAttackHeld)
        {
            MeleeAttackConfig attack = Attack;
            bool isLast = !IsRiposte && AttackIndex == weapon.Attacks.Length - 1;

            if (isAttackHeld && !isLast && attack.IsComboWindow(time))
                _comboQueued = true;

            if (HasStateAuthority)
                Trace(weapon, attack, time);

            if (State != CombatState.Attack)
                return;

            if (_comboQueued && time >= Mathf.Min(attack.ActiveEnd + attack.ChainDelay, attack.Duration))
                StartAttack(IsRiposte ? 0 : AttackIndex + 1, IsOffAttack);
            else if (_isBlockHeld && weapon.Block.CanBlock && time >= attack.ActiveEnd + attack.RecoveryTime * weapon.Block.AttackRecovery)
                EndAttack(weapon, isLast, CombatState.BlockRaise);
            else if (time >= attack.Duration)
                EndAttack(weapon, isLast, CombatState.Idle);
        }

        private void EndAttack(WeaponConfig weapon, bool isLast, CombatState state)
        {
            if (isLast && IsOffAttack)
                _offSeriesReadyTick = Runner.Tick + Mathf.CeilToInt(weapon.ComboCooldown / Runner.DeltaTime);
            else if (isLast)
                _seriesReadyTick = Runner.Tick + Mathf.CeilToInt(weapon.ComboCooldown / Runner.DeltaTime);

            SetState(state);
        }

        private void StartAttack(int index, bool isOff = false)
        {
            if ((isOff ? OffWeapon : Weapon).Attacks.Length == 0)
                return;

            _hitRoots.Clear();
            SetState(CombatState.Attack);
            AttackIndex = (byte)index;
            IsOffAttack = isOff;
        }

        /// A hit has just been blocked: the weapon strikes back from the block.
        private void StartRiposte()
        {
            _hitRoots.Clear();
            SetState(CombatState.Attack);
            IsRiposte = true;
        }

        private void ReleaseDraw(RangedConfig ranged, float time)
        {
            if (time < ranged.MinDrawTime || QuiverArrows <= 0)
            {
                SetState(CombatState.Idle);

                return;
            }

            Shoot(ranged, ranged.GetPower(time));
        }

        /// A drawn bow goes on to its reload; a weapon loaded by hand is empty until the reload key loads it again.
        private void Shoot(RangedConfig ranged, float power)
        {
            ShotRequest shot = new ShotRequest
            {
                Damage = ScaleDamage(ranged.GetDamage(power), Weapon.DamageType), Speed = ranged.GetSpeed(power), Gravity = ranged.Gravity, Count = 1,
                ReloadTime = GetReloadTime(ranged)
            };
            _shotModifier?.ModifyShot(ref shot);

            // Extra projectiles of a volley fan out evenly to both sides of the crosshair.
            for (int i = 0; i < shot.Count; i++)
            {
                float yaw = shot.Count > 1 ? Mathf.Lerp(-shot.Spread, shot.Spread, i / (shot.Count - 1f)) : 0f;
                Vector3 direction = _body.AimRotation * Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                _projectiles.Fire(GetShotOrigin(ranged), direction * shot.Speed, shot.Gravity, shot.Damage, ranged.StaggerDuration, Weapon.DamageType,
                    ProjectileKind.Arrow, effect: shot.Effect, effectMagnitude: shot.EffectMagnitude, effectDuration: shot.EffectDuration, impact: Weapon.Impact, flags: shot.Flags,
                    item: i == shot.Count / 2 ? shot.Item : (short)0, itemRarity: shot.ItemRarity, sound: Weapon.Sounds != null ? Weapon.Sounds.Id : (byte)0);
            }

            if (shot.TwinDamage > 0)
                _projectiles.Fire(GetShotOrigin(ranged) + _body.AimRotation * Vector3.right * TwinGap, _body.AimDirection * shot.Speed, shot.Gravity, shot.TwinDamage,
                    ranged.StaggerDuration, Weapon.DamageType, impact: Weapon.Impact, sound: Weapon.Sounds != null ? Weapon.Sounds.Id : (byte)0);

            if (ranged.IsManualReload)
            {
                _loadedSlots &= (byte)~(1 << WeaponSlot);
                SetState(CombatState.Recoil, RecoilTime);

                return;
            }

            if (ranged.QuiverSize > 0)
            {
                _spentArrows.Set(WeaponSlot, (byte)(_spentArrows[WeaponSlot] + 1));

                if (HasStateAuthority)
                    _shotModifier?.ConsumeAmmo(WeaponSlot);
            }

            SetState(CombatState.Reload, shot.ReloadTime);
        }

        /// The reload is over: a bolt is taken from the bag and put on the string.
        private void LoadBolt()
        {
            if (!HasAmmo())
                return;

            if (HasStateAuthority)
                _shotModifier?.ConsumeAmmo(WeaponSlot);

            _loadedSlots |= (byte)(1 << WeaponSlot);
        }

        /// Arrows from the bag fill the hip, as many as the bag still has; each one leaves the bag only when it is shot.
        private void Restock()
        {
            int size = Weapon.Ranged.QuiverSize;
            _spentArrows.Set(WeaponSlot, (byte)(size - Mathf.Min(size, CountAmmo())));
        }

        private bool HasAmmo()
        {
            return CountAmmo() > 0;
        }

        private int CountAmmo()
        {
            return _shotModifier?.CountAmmo(WeaponSlot) ?? int.MaxValue;
        }

        private float GetReloadTime(RangedConfig ranged)
        {
            return ranged.ReloadTime / (_shotModifier?.ReloadSpeed ?? 1f);
        }

        public int ScaleDamage(int baseDamage, DamageType type)
        {
            float multiplier = _stats?.GetDamageMultiplier(type) ?? 1f;

            return Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
        }

        private void SetState(CombatState state, float duration = 0f)
        {
            State = state;
            StateTick = Runner.Tick;
            AttackIndex = 0;
            IsRiposte = false;
            IsOffAttack = false;
            _comboQueued = false;
            IsHitStagger = false;
            Reaction = BlockReaction.None;
            _stateDuration = duration;
        }

        /// Another weapon or item is taken out straight away; only when the hands are left empty is the one in them
        /// put away first, along its own clip until it leaves them or in half the plain equip time.
        private void StartEquip(int slot, int previousWeapon, bool canPutAway)
        {
            WeaponConfig previous = _loadout[previousWeapon];
            bool isPutAway = canPutAway && _loadout[GetWeaponIndex(slot)].IsBareHands && !previous.IsBareHands;
            _pendingSlot = (byte)slot;
            _unequipWeapon = (byte)previousWeapon;
            SetState(CombatState.Equip, isPutAway ? GetEquipTime(previous.UnequipTime > 0f ? previous.UnequipHidden : 0f) : 0f);
        }

        private float GetEquipTime(float clipTime)
        {
            return clipTime > 0f ? clipTime : _config.EquipTime * 0.5f;
        }

        private int GetRequestedSlot(NetworkButtons buttons, NetworkButtons previous)
        {
            for (int i = 0; i < _slotCount; i++)
            {
                if (buttons.WasPressed(previous, PlayerInputButtons.Weapon1 + i))
                    return i;
            }

            return -1;
        }

        private void UpdateBlockHitboxes()
        {
            // Weapons with the same guard (every pair with one shield) share its hitbox.
            Hitbox guard = IsGuarding ? _blockHitboxes[WeaponIndex] : null;

            foreach (Hitbox hitbox in _blockHitboxes)
            {
                if (hitbox != null && IsRegistered(hitbox))
                    _hitboxRoot.SetHitboxActive(hitbox, hitbox == guard);
            }
        }

        /// The root assigns hitbox indices when it starts; until then activation changes must wait.
        private bool IsRegistered(Hitbox hitbox)
        {
            int index = hitbox.HitboxIndex;

            return index >= 0 && index < _hitboxRoot.Hitboxes.Length && _hitboxRoot.Hitboxes[index] == hitbox;
        }

        private void Trace(WeaponConfig weapon, MeleeAttackConfig attack, float time)
        {
            float from = Mathf.Max(time - Runner.DeltaTime * ActionSpeed, attack.ActiveStart);
            float to = Mathf.Min(time, attack.ActiveEnd);
            bool isMirrored = weapon.IsMirrored;

            if (to <= from ||
                !attack.EvaluateTrace(from, isMirrored, out Vector3 baseFrom, out Vector3 tipFrom) ||
                !attack.EvaluateTrace(to, isMirrored, out Vector3 _, out Vector3 tipEnd))
                return;

            s_tallies.Clear();
            _hasWorldHit = false;
            _worldHitReach = 0f;

            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(tipFrom, tipEnd) / TraceStep), 1, MaxTraceSteps);

            for (int step = 1; step <= steps; step++)
            {
                attack.EvaluateTrace(Mathf.Lerp(from, to, step / (float)steps), isMirrored, out Vector3 baseTo, out Vector3 tipTo);

                for (int i = 0; i < TracePoints; i++)
                {
                    float alpha = i / (TracePoints - 1f);
                    CastRay(Vector3.Lerp(baseFrom, tipFrom, alpha), Vector3.Lerp(baseTo, tipTo, alpha), alpha);
                }

                CastRay(baseTo, tipTo, -1f);
                StopAtGuards();
                baseFrom = baseTo;
                tipFrom = tipTo;
            }

            ResolveTallies(weapon, attack);
        }

        /// Alpha is where along the weapon the ray sweeps; a negative one means the ray runs along the weapon itself.
        private void CastRay(Vector3 bindFrom, Vector3 bindTo, float alpha)
        {
            Vector3 from = _body.UpperToWorld(bindFrom);
            Vector3 to = _body.UpperToWorld(bindTo);

            if (_drawTraces || BattleDebugSettings.IsEnabled)
                Debug.DrawLine(from, to, Color.red, 1f);

            Runner.RaycastAllSorted(from, to, Object.InputAuthority, s_hits, _hitMask,
                HitOptions.SubtickAccuracy | HitOptions.IncludePhysX);
            s_rayRoots.Clear();

            foreach (LagCompensatedHit hit in s_hits)
            {
                // How far along the weapon the contact is: the sweeping rays know their place, the ray along the weapon measures it.
                float reach = alpha >= 0f ? alpha : hit.Distance / Mathf.Max(Vector3.Distance(from, to), 0.001f);

                if (hit.Hitbox == null)
                {
                    _hasWorldHit = true;
                    _worldHit = hit;
                    _worldHitReach = Mathf.Max(_worldHitReach, reach);

                    break;
                }

                HitboxRoot root = hit.Hitbox.Root;

                if (root == _hitboxRoot || _hitRoots.Contains(root) || s_rayRoots.Contains(root) || !ZoneHitbox.IsInsideShape(Runner, hit, Object.InputAuthority))
                    continue;

                s_rayRoots.Add(root);
                AddToTally(root, hit, reach);
            }
        }

        private static void StopAtGuards()
        {
            for (int i = 0; i < s_tallies.Count; i++)
            {
                Tally tally = s_tallies[i];
                tally.IsStopped = tally.BlockRays > 0 && tally.BodyRays == 0;
                s_tallies[i] = tally;
            }
        }

        private static void AddToTally(HitboxRoot root, in LagCompensatedHit hit, float reach)
        {
            int index = FindTally(root);
            Tally tally = index >= 0 ? s_tallies[index] : new Tally { Root = root, Zone = HitZone.Legs };
            HitZone zone = hit.Hitbox is ZoneHitbox zoneHitbox ? zoneHitbox.Zone : HitZone.Torso;

            if (tally.IsStopped)
                return;

            if (zone == HitZone.Block)
            {
                tally.BlockRays++;

                if (tally.BodyRays == 0)
                    SetContact(ref tally, hit);
            }
            else
            {
                if (tally.BodyRays == 0 || GetPriority(zone) > GetPriority(tally.Zone))
                {
                    tally.Zone = zone;
                    SetContact(ref tally, hit);
                }

                tally.BodyRays++;
                tally.Reach = Mathf.Max(tally.Reach, reach);
            }

            if (index >= 0)
                s_tallies[index] = tally;
            else
                s_tallies.Add(tally);
        }

        private static int FindTally(HitboxRoot root)
        {
            for (int i = 0; i < s_tallies.Count; i++)
            {
                if (s_tallies[i].Root == root)
                    return i;
            }

            return -1;
        }

        private static void SetContact(ref Tally tally, in LagCompensatedHit hit)
        {
            tally.Point = hit.Point;
            tally.Normal = hit.Normal;
        }

        private static int GetPriority(HitZone zone)
        {
            return zone switch
            {
                HitZone.Head => 2,
                HitZone.Torso => 1,
                _ => 0
            };
        }

        private void ResolveTallies(WeaponConfig weapon, MeleeAttackConfig attack)
        {
            float bounce = 0f;
            int damage = ScaleDamage(attack.Damage, weapon.DamageType);

            foreach (Tally tally in s_tallies)
            {
                _hitRoots.Add(tally.Root);

                if (!tally.Root.TryGetComponent(out DamageReceiverComponent receiver) || !receiver.CanBeHitBy(_receiver))
                    continue;

                HitResult result = receiver.ApplyHit(new HitRequest
                {
                    BaseDamage = damage,
                    BodyRays = tally.BodyRays,
                    BlockRays = tally.BlockRays,
                    Zone = tally.Zone,
                    Point = tally.Point,
                    Normal = tally.Normal,
                    AttackerPosition = transform.position,
                    StaggerDuration = attack.StaggerDuration,
                    Impact = IsRiposte ? WeaponConfig.RiposteImpact : weapon.Impact,
                    DamageType = weapon.DamageType,
                    Attacker = _receiver,
                    Sound = weapon.SoundId,
                    IsHandle = weapon.Sounds != null && tally.Reach < weapon.Sounds.HandleShare,
                    Tag = DamageTag.Melee
                }, out BlockReaction reaction);

                // A blow heavier than the guard drives it away and swings on, so the series goes on too.
                if (result == HitResult.Blocked && reaction != BlockReaction.Heavy)
                    bounce = weapon.BlockedDuration;
                else if (receiver.IsRigid && weapon.IsStoppedByWorld)
                    bounce = Mathf.Max(bounce, weapon.DeflectDuration);
            }

            if (_hasWorldHit && weapon.IsStoppedByWorld)
            {
                _worldHitPoint = _worldHit.Point;
                _worldHitNormal = _worldHit.Normal;
                _worldHitSurface = WorldSurface.Of(_worldHit.GameObject, _worldHit.Point);
                _worldHitCount++;
                bounce = Mathf.Max(bounce, weapon.DeflectDuration);

                if (HasStateAuthority && _worldHit.GameObject.GetComponentInParent<IWorldHitReceiver>() is { } struck)
                    struck.OnWorldHit(weapon, weapon.Sounds != null && _worldHitReach < weapon.Sounds.HandleShare);
            }

            if (bounce > 0f)
                SetState(CombatState.Deflected, bounce);
        }

        BlockReaction DamageReceiverComponent.IOwner.GetBlockReaction(int impact)
        {
            return _isGuardSteady ? BlockReaction.Weak : Weapon.Block.GetReaction(impact);
        }

        void DamageReceiverComponent.IOwner.OnHitReceived(BlockReaction reaction, float staggerDuration)
        {
            if (reaction != BlockReaction.None)
            {
                SetState(CombatState.BlockImpact, Weapon.Block.GetReactionTime(reaction));
                Reaction = reaction;
            }
            // A hit does not cut a swing short: the attack plays out, as in Dark and Darker. Nor does it free one thrown back by
            // a guard sooner: the riposte would.
            else if (staggerDuration > 0f && State is not (CombatState.Attack or CombatState.Deflected))
            {
                SetState(CombatState.Stagger, staggerDuration);
                IsHitStagger = true;
            }

            UpdateBlockHitboxes();
        }
    }
}
