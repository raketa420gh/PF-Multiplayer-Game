using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public enum HitResult : byte
    {
        Hit,
        Blocked
    }

    /// What dealt a hit: class perks and status effects tell sources apart by it.
    [Flags]
    public enum DamageTag : ushort
    {
        None = 0,
        Melee = 1,
        Ranged = 2,
        Thrown = 4,
        Spell = 8,
        Fire = 16,
        Frost = 32,
        Lightning = 64,
        Holy = 128,
        Poison = 256,
        Flask = 512,
        Trap = 1024,
        Dark = 2048,
        /// A spear or a pitchfork thrown out of the hands: the spear perks follow it.
        Spear = 4096
    }

    public struct HitRequest
    {
        public int BaseDamage;
        public int BodyRays;
        public int BlockRays;
        public HitZone Zone;
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 AttackerPosition;
        public float StaggerDuration;
        public int Impact;
        public DamageType DamageType;
        public DamageReceiverComponent Attacker;

        /// Sound set of the striking weapon, see WeaponSoundConfig.Id.
        public byte Sound;
        /// Only the haft of the weapon met the body, see WeaponSoundConfig.HandleShare.
        public bool IsHandle;
        public DamageTag Tag;
        /// The victim's armor and resistances do not reduce the hit.
        public bool IgnoreArmor;
        /// Share of the victim's armor and resistance reduction the hit passes through, 0..1.
        public float ArmorPenetration;

        /// What is left of a reduction after the penetration; a negative one (a weakness) stays whole.
        public readonly float Pierce(float reduction) => IgnoreArmor ? 0f : reduction > 0f ? reduction * (1f - ArmorPenetration) : reduction;
    }

    public struct HitEventData : INetworkStruct
    {
        public Vector3 Point;
        public Vector3 Normal;
        /// Flat unit direction the blow drove the victim (from the attacker through the hit point), zero when unknown.
        public Vector3 Push;
        public HitResult Result;
        /// How the guard took a blocked blow; None for a hit.
        public BlockReaction Reaction;
        public HitZone Zone;
        public short Damage;
        public byte Sound;
        public NetworkBool IsHandle;
        public DamageType Type;
    }

    public sealed class DamageReceiverComponent : NetworkBehaviour
    {
        public interface IOwner
        {
            BlockConfig ActiveBlock { get; }
            Vector3 BlockDirection { get; }
            BlockReaction GetBlockReaction(int impact);
            void OnHitReceived(BlockReaction reaction, float staggerDuration);
        }

        /// Optional second interface: outgoing hit bonuses and incoming armor and resistances of the receiver.
        public interface IHitModifier
        {
            /// Attacker side, before the victim's reductions: the striker's bonuses may change the damage and the request.
            void ModifyOutgoingHit(DamageReceiverComponent victim, ref HitRequest request);
            int ModifyIncomingDamage(int damage, in HitRequest request);
        }

        /// Everything that can be hit: fighters, monsters and dummies.
        public static IReadOnlyList<DamageReceiverComponent> All => s_all;

        public event Action<HitEventData> OnHitEvent;

        /// State authority only: this receiver's owner landed a hit on another receiver.
        public event Action<DamageReceiverComponent, HitResult, int, HitRequest> OnHitDealt;

        /// State authority only: this receiver was hit; the damage is what went through.
        public event Action<HitResult, int, HitRequest> OnHitTaken;

        public HitboxRoot HitboxRoot => _hitboxRoot;
        public bool IsAlive => _health.IsAlive;
        public int Team => _team;
        public DamageReceiverComponent LastAttacker => _lastAttacker;
        public HealthComponent Health => _health;
        /// State authority: where the last hit landed, which way it drove (flat, unit or zero) and on which tick.
        public Vector3 LastHitPoint => _lastHitPoint;
        public Vector3 LastHitPush => _lastHitPush;
        public int LastHitTick => _lastHitTick;
        /// A hard thing (a clay pot, a crate): a blade that strikes it bounces off as off a wall.
        public bool IsRigid => _isRigid;

        [SerializeField]
        private HealthComponent _health;

        [SerializeField]
        private bool _isRigid;

        [SerializeField]
        private HitboxRoot _hitboxRoot;

        [SerializeField]
        private HitZoneConfig _zoneConfig;

        private const int EventCapacity = 8;

        [Networked, Capacity(EventCapacity)]
        private NetworkArray<HitEventData> _events => default;

        [Networked]
        private int _eventCount { get; set; }

        private const int NoTeam = 0;

        private static readonly List<DamageReceiverComponent> s_all = new();
        private IOwner _owner;
        private IHitModifier _modifier;
        private DamageReceiverComponent _lastAttacker;
        private int _renderedEvents;
        private int _team = NoTeam;
        private bool _isSparring;
        private Vector3 _lastHitPoint;
        private Vector3 _lastHitPush;
        private int _lastHitTick = int.MinValue / 2;

        public override void Spawned()
        {
            s_all.Add(this);
            _renderedEvents = _eventCount;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
        }

        public override void Render()
        {
            for (int i = Mathf.Max(_renderedEvents, _eventCount - EventCapacity); i < _eventCount; i++)
                OnHitEvent?.Invoke(_events[i % EventCapacity]);

            _renderedEvents = _eventCount;
        }

        public void SetOwner(IOwner owner)
        {
            _owner = owner;
        }

        public void SetModifier(IHitModifier modifier)
        {
            _modifier = modifier;
        }

        public void SetTeam(int team)
        {
            _team = team;
        }

        /// Teammates who both spar hit each other like strangers.
        public void SetSparring(bool isSparring)
        {
            _isSparring = isSparring;
        }

        public bool CanBeHitBy(DamageReceiverComponent attacker)
        {
            return IsAlive && (attacker == null || _team == NoTeam || _team != attacker.Team || (_isSparring && attacker._isSparring));
        }

        public HitResult ApplyHit(in HitRequest request)
        {
            return ApplyHit(request, out _);
        }

        public HitResult ApplyHit(in HitRequest request, out BlockReaction reaction)
        {
            HitRequest hit = request;
            BlockConfig block = _owner?.ActiveBlock;
            int blockRays = hit.BlockRays;
            int bodyRays = hit.BodyRays;

            if (blockRays > 0 && !IsBlockValid(block, hit.AttackerPosition))
            {
                bodyRays += blockRays;
                blockRays = 0;
            }

            // As in DaD: a blade stopped by a valid block deals nothing; one that also reached the body is a full hit.
            HitResult result = bodyRays == 0 && blockRays > 0 ? HitResult.Blocked : HitResult.Hit;

            if (hit.Attacker != null && hit.Attacker._modifier != null)
                hit.Attacker._modifier.ModifyOutgoingHit(this, ref hit);

            reaction = result == HitResult.Blocked ? _owner.GetBlockReaction(hit.Impact) : BlockReaction.None;
            int damage = result == HitResult.Blocked ? 0 : Mathf.RoundToInt(hit.BaseDamage * _zoneConfig.GetMultiplier(hit.Zone));

            if (_modifier != null && damage > 0)
                damage = Mathf.Max(0, _modifier.ModifyIncomingDamage(damage, hit));

            if (hit.Attacker != null)
                _lastAttacker = hit.Attacker;

            _lastHitPoint = hit.Point;
            _lastHitPush = hit.AttackerPosition == Vector3.zero ? Vector3.zero : Vector3.ProjectOnPlane(hit.Point - hit.AttackerPosition, Vector3.up).normalized;
            _lastHitTick = Runner.Tick;
            _health.TakeDamage(damage);

            _events.Set(_eventCount % EventCapacity, new HitEventData
            {
                Point = hit.Point,
                Normal = hit.Normal,
                Push = _lastHitPush,
                Result = result,
                Reaction = reaction,
                Zone = result == HitResult.Blocked ? HitZone.Block : hit.Zone,
                Damage = (short)damage,
                Sound = hit.Sound,
                IsHandle = hit.IsHandle && result == HitResult.Hit,
                Type = hit.DamageType
            });
            _eventCount++;

            _owner?.OnHitReceived(reaction, hit.StaggerDuration);
            OnHitTaken?.Invoke(result, damage, hit);

            if (hit.Attacker != null)
                hit.Attacker.OnHitDealt?.Invoke(this, result, damage, hit);

            return result;
        }

        private bool IsBlockValid(BlockConfig block, Vector3 attackerPosition)
        {
            if (block == null)
                return false;

            Vector3 toAttacker = attackerPosition - transform.position;
            toAttacker.y = 0f;
            Vector3 blockDirection = _owner.BlockDirection;
            blockDirection.y = 0f;

            return Vector3.Angle(blockDirection, toAttacker) <= block.AngleTolerance;
        }
    }
}
