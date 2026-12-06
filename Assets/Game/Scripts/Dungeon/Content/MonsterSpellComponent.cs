using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    public enum SpellPhase : byte
    {
        None,
        Cast,
        Channel
    }

    /// A monster's channelled beam (MonsterConfig.Spell): the cast and the channel are busy states of its combat, so a stagger breaks
    /// them like any busy action. The brain starts and stops them; while the channel holds, the state authority hurts the target
    /// every tick. Clients read the phase and the target to draw and voice it (MonsterSpellVisualComponent).
    public sealed class MonsterSpellComponent : NetworkBehaviour
    {
        /// Busy kinds the spell plays as: the staff's own cast, then its cast release with the staff held up.
        public const byte CastBusy = 0;
        public const byte ChannelBusy = 7;

        public Transform Tip => _tip;

        public SpellPhase Phase
        {
            get
            {
                CombatComponent combat = _monster.Fighter.Combat;

                if (combat.State != CombatState.Busy)
                    return SpellPhase.None;

                return combat.BusyKind switch
                {
                    CastBusy => SpellPhase.Cast,
                    ChannelBusy => SpellPhase.Channel,
                    _ => SpellPhase.None
                };
            }
        }

        public AdventurerComponent Target
        {
            get
            {
                if (_targetId != _cachedId)
                {
                    _cachedId = _targetId;
                    _cached = _targetId.IsValid && Runner.TryFindObject(_targetId, out NetworkObject target) ? target.GetComponent<AdventurerComponent>() : null;
                }

                return _cached;
            }
        }

        [SerializeField]
        private MonsterComponent _monster;

        [SerializeField, Tooltip("Where the magic leaves the staff: the beam starts here")]
        private Transform _tip;

        /// Long enough never to run out: the brain breaks the channel.
        private const float ChannelTime = 600f;

        [Networked]
        private NetworkId _targetId { get; set; }

        [Networked]
        private TickTimer _tickTimer { get; set; }

        private NetworkId _cachedId;
        private AdventurerComponent _cached;

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || Phase == SpellPhase.None)
                return;

            // The brain stops thinking at death: the spell dies with the caster.
            if (_monster.Fighter.Health.IsDead)
            {
                Stop();

                return;
            }

            if (Phase != SpellPhase.Channel || !_tickTimer.Expired(Runner))
                return;

            MonsterSpell spell = _monster.Config.Spell;
            _tickTimer = TickTimer.CreateFromSeconds(Runner, spell.TickInterval);
            AdventurerComponent target = Target;

            if (target == null || target.State != AdventurerState.Alive || !target.Fighter.Receiver.CanBeHitBy(_monster.Fighter.Receiver))
                return;

            Vector3 point = target.Fighter.Body.ChestPosition;
            target.Fighter.Receiver.ApplyHit(new HitRequest
            {
                BaseDamage = Mathf.Max(1, Mathf.RoundToInt(spell.TickDamage * _monster.GetDamageMultiplier(DamageType.Magical))), BodyRays = 1, Zone = HitZone.Torso,
                Point = point, Normal = (_tip.position - point).normalized, AttackerPosition = transform.position, DamageType = DamageType.Magical,
                Attacker = _monster.Fighter.Receiver, Tag = DamageTag.Spell | DamageTag.Dark
            });
        }

        /// State authority: starts the cast at the target; false while the combat is busy with something else.
        public bool StartCast(AdventurerComponent target)
        {
            if (!_monster.Fighter.Combat.StartBusy(_monster.Config.Spell.CastTime, CastBusy))
                return false;

            _targetId = target.Object.Id;

            return true;
        }

        /// State authority: the cast is over, the staff goes up and the beam holds; the first tick comes one interval later.
        public void Channel()
        {
            CombatComponent combat = _monster.Fighter.Combat;
            combat.CancelBusy();
            combat.StartBusy(ChannelTime, ChannelBusy);
            _tickTimer = TickTimer.CreateFromSeconds(Runner, _monster.Config.Spell.TickInterval);
        }

        /// State authority: breaks the cast or the beam off.
        public void Stop()
        {
            if (Phase != SpellPhase.None)
                _monster.Fighter.Combat.CancelBusy();

            _targetId = default;
        }
    }
}
