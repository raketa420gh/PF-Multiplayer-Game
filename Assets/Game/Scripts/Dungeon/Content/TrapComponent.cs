using System.Collections.Generic;
using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    public enum TrapKind : byte
    {
        Spikes,
        SwingingBlade,
        Caltrops,
        /// Breathes out for ActiveTime every Period, hurting each Tick while it does; vents are out of step by where they stand.
        Vent
    }

    /// Floor spikes trigger on contact with a cooldown; the blade swings on a cycle. Damage is applied by the host.
    public sealed class TrapComponent : NetworkBehaviour
    {
        public TrapKind Kind => _kind;

        [Networked]
        public NetworkBool IsArmed { get; private set; }

        [Networked]
        public int TriggerTick { get; private set; }

        [SerializeField]
        private TrapKind _kind;

        [SerializeField]
        private int _damage = 30;

        [SerializeField]
        private float _period = 3f;

        [SerializeField]
        private float _activeTime = 0.6f;

        [SerializeField]
        private Vector3 _halfExtents = new(0.9f, 0.8f, 0.9f);

        [SerializeField]
        private Vector3 _center = new(0f, 0.8f, 0f);

        [SerializeField]
        private LayerMask _victimMask;

        [SerializeField]
        private Transform _moving;

        [SerializeField]
        private Vector3 _restPosition;

        [SerializeField]
        private Vector3 _activePosition;

        [SerializeField]
        private Vector3 _swingEuler = new(0f, 0f, 70f);

        [SerializeField]
        private float _lifetime;

        [SerializeField]
        private float _slowMagnitude;

        [SerializeField]
        private float _slowDuration = 2f;

        [SerializeField, Tooltip("Vent: seconds between hits while it breathes")]
        private float _tick = 0.5f;

        [SerializeField, Tooltip("Vent: plays while it breathes")]
        private ParticleSystem _effect;

        [SerializeField, Tooltip("Snaps shut once and is gone; a trap set by a player never catches that player")]
        private bool _isSingleUse;

        [Networked]
        private TickTimer _lifetimeTimer { get; set; }

        /// The trapper who set it: his perks decide how long it holds and whether it poisons.
        [Networked]
        private NetworkBehaviourId _owner { get; set; }

        [Networked]
        private TickTimer _cooldown { get; set; }

        private static readonly Collider[] s_colliders = new Collider[16];
        private readonly HashSet<DamageReceiverComponent> _hitThisCycle = new();

        public override void Spawned()
        {
            if (!HasStateAuthority)
                return;

            IsArmed = true;

            if (_lifetime > 0f)
                _lifetimeTimer = TickTimer.CreateFromSeconds(Runner, _lifetime);
        }

        public override void Render()
        {
            if (_effect != null)
            {
                bool isBreathing = IsArmed && IsBreathing(Runner.Tick * Runner.DeltaTime);

                if (isBreathing != _effect.isEmitting)
                {
                    if (isBreathing)
                        _effect.Play();
                    else
                        _effect.Stop();
                }
            }

            if (_moving == null)
                return;

            if (_kind == TrapKind.SwingingBlade)
            {
                float phase = IsArmed ? Mathf.Sin((Runner.Tick + Runner.LocalAlpha) * Runner.DeltaTime * Mathf.PI * 2f / _period) : 0f;
                _moving.localRotation = Quaternion.Euler(_swingEuler * phase);
            }
            else
            {
                float time = TriggerTick > 0 ? Runner.SecondsSince(TriggerTick) : 99f;
                float up = time < _activeTime ? 1f : Mathf.Clamp01(1f - (time - _activeTime) * 2f);
                _moving.localPosition = Vector3.Lerp(_restPosition, _activePosition, up);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsArmed)
                return;

            if (_lifetimeTimer.Expired(Runner))
            {
                Runner.Despawn(Object);

                return;
            }

            bool isActive;

            if (_kind == TrapKind.Caltrops)
            {
                isActive = true;

                if (_cooldown.Expired(Runner) || !_cooldown.IsRunning)
                {
                    _hitThisCycle.Clear();
                    _cooldown = TickTimer.CreateFromSeconds(Runner, _period);
                }
            }
            else if (_kind == TrapKind.Vent)
            {
                isActive = IsBreathing(Runner.SimulationTime);

                if (!isActive || _cooldown.ExpiredOrNotRunning(Runner))
                {
                    _hitThisCycle.Clear();
                    _cooldown = TickTimer.CreateFromSeconds(Runner, _tick);
                }
            }
            else if (_kind == TrapKind.SwingingBlade)
            {
                float phase = Mathf.Sin(Runner.SimulationTime * Mathf.PI * 2f / _period);
                isActive = Mathf.Abs(phase) < 0.45f;

                if (!isActive)
                    _hitThisCycle.Clear();
            }
            else
            {
                isActive = TriggerTick > 0 && Runner.SecondsSince(TriggerTick) < _activeTime;

                if (_isSingleUse && TriggerTick > 0 && !isActive)
                {
                    Runner.Despawn(Object);

                    return;
                }

                if (!isActive && _cooldown.ExpiredOrNotRunning(Runner) && Overlap(out _))
                {
                    TriggerTick = Runner.Tick;
                    _cooldown = TickTimer.CreateFromSeconds(Runner, _period);
                    _hitThisCycle.Clear();
                    isActive = true;
                }
            }

            if (!isActive || !Overlap(out int count))
                return;

            for (int i = 0; i < count; i++)
            {
                DamageReceiverComponent receiver = s_colliders[i].GetComponentInParent<DamageReceiverComponent>();

                if (receiver == null || !receiver.IsAlive || !_hitThisCycle.Add(receiver))
                    continue;

                if (receiver.TryGetComponent(out StatusEffectComponent effects))
                    Catch(effects);

                receiver.ApplyHit(new HitRequest
                {
                    BaseDamage = _damage,
                    BodyRays = 1,
                    Zone = HitZone.Legs,
                    Point = s_colliders[i].bounds.center,
                    Normal = Vector3.up,
                    AttackerPosition = transform.position,
                    StaggerDuration = 0.3f,
                    DamageType = DamageType.True,
                    Tag = DamageTag.Trap
                });
            }
        }

        /// Called before spawning a trap set by an adventurer.
        public void SetOwner(AdventurerComponent owner)
        {
            _owner = owner.Id;
        }

        public void Disarm()
        {
            IsArmed = false;
        }

        /// A trapper's jaws hold the body in place and may poison it; any other trap only slows.
        private void Catch(StatusEffectComponent effects)
        {
            if (Runner.TryFindBehaviour(_owner, out NetworkBehaviour behaviour) && behaviour is AdventurerComponent owner)
            {
                owner.ApplyEffectTo(effects, StatusEffectKind.Root, 1f, _slowDuration + owner.Perk(PerkEffect.HeavyJaws));

                // Barbed Teeth: the jaws open a bleed (a burn, as Rupture's), 2 damage a second.
                if (owner.Perk(PerkEffect.BarbedTeeth) > 0f)
                    owner.ApplyEffectTo(effects, StatusEffectKind.Burn, owner.Perk(PerkEffect.BarbedTeeth), owner.Perk(PerkEffect.BarbedTeeth) / 2f);

                if (owner.Perk(PerkEffect.PoisonTeeth) > 0f)
                    owner.ApplyEffectTo(effects, StatusEffectKind.Poison, owner.Perk(PerkEffect.PoisonTeeth) * 3f, owner.Perk(PerkEffect.PoisonTeeth));

                return;
            }

            if (_slowMagnitude > 0f)
                effects.Add(StatusEffectKind.Slow, _slowMagnitude, _slowDuration);
        }

        private bool IsBreathing(float time)
        {
            float offset = Mathf.Abs(transform.position.x * 7.3f + transform.position.z * 3.1f) % _period;

            return (time + offset) % _period < _activeTime;
        }

        /// Bodies inside the trap, its owner left out.
        private bool Overlap(out int count)
        {
            count = Runner.GetPhysicsScene().OverlapBox(transform.TransformPoint(_center), _halfExtents, s_colliders,
                transform.rotation, _victimMask, QueryTriggerInteraction.Ignore);

            for (int i = count - 1; i >= 0; i--)
            {
                if (IsOwner(s_colliders[i].GetComponentInParent<DamageReceiverComponent>()))
                    s_colliders[i] = s_colliders[--count];
            }

            return count > 0;
        }

        private bool IsOwner(DamageReceiverComponent receiver)
        {
            return receiver != null && Object.InputAuthority != PlayerRef.None && receiver.Object.InputAuthority == Object.InputAuthority;
        }
    }
}
