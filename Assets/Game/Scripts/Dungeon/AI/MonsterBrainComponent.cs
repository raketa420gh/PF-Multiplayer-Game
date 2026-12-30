using Fusion;
using Game.Scripts.Battle;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Scripts.Dungeon
{
    /// Dungeon monster AI: idle at post, aggro on nearby adventurers, path with the NavMesh, fight with the weapon it carries.
    public sealed class MonsterBrainComponent : NetworkBehaviour, FighterComponent.IInputSource
    {
        private enum Mode : byte
        {
            Idle,
            Chase,
            Fight,
            Return
        }

        [SerializeField]
        private FighterComponent _fighter;

        [SerializeField]
        private MonsterComponent _monster;

        [SerializeField, Tooltip("A caster's beam; empty for the rest")]
        private MonsterSpellComponent _spell;

        [SerializeField, Tooltip("A living statue's gaze check; empty for the rest")]
        private StatueComponent _statue;

        [SerializeField]
        private float _turnSpeed = 240f;

        [SerializeField]
        private float _repathInterval = 0.4f;

        [SerializeField]
        private float _loseSightTime = 6f;

        [SerializeField]
        private float _attackRange = 11f;

        [SerializeField]
        private LayerMask _sightMask = 1;

        [SerializeField]
        private LayerMask _doorMask;

        private const float HomeRadius = 0.8f;
        private const float WaypointRadius = 0.5f;
        private const int ReachSamples = 24;
        /// How close the blade has to pass the target's eyes or chest to count as reaching it.
        private const float BlowRadius = 0.18f;
        /// A caster that lost its target walks back in this much nearer than its beam reaches before it starts again.
        private const float CastRangeMargin = 1.5f;
        /// Seconds a patrolling monster lingers at each point, and gives up on one it cannot reach.
        private static readonly Vector2 s_patrolPause = new(1.5f, 4f);
        private const float PatrolGiveUp = 15f;
        /// A folded monster looks for someone to wake for once in this many ticks.
        private const int DormantLookTicks = 8;

        private NavMeshPath _path;
        private Vector3 _home;
        private float _homeYaw;
        private Vector2 _look;
        private Mode _mode;
        private AdventurerComponent _target;
        private float _nextRepath;
        private float _lastSeen;
        private float _nextAttackTime;
        private float _strafe;
        private float _nextStrafeTime;
        private float _releaseTime;
        private int _plannedChain;
        private int _nextAttack;
        private int _reactedAttackTick;
        private bool _isReactionBlock;
        private bool _wasAttackDown;
        private bool _hasLunged;
        private bool _isApproaching;
        private Vector3 _chargePoint;
        private int _corner;
        private Vector3 _patrolPoint;
        private float _nextPatrolTime;
        private float _patrolGiveUpTime;

        public override void Spawned()
        {
            _path = new NavMeshPath();
            _fighter.SetInputSource(this, 2);
            _home = transform.position;
            _homeYaw = transform.eulerAngles.y;
            _look = new Vector2(0f, _homeYaw);
            _patrolPoint = _home;
        }

        public PlayerInputData GetInput()
        {
            PlayerInputData input = default;

            if (_fighter.Health.IsDead)
            {
                input.LookRotation = _look;

                return input;
            }

            MonsterConfig config = _monster.Config;
            input.LookRotation = _look;

            if (_monster.IsDormant && (Runner.Tick + (int)Object.Id.Raw) % DormantLookTicks == 0 && FindTarget(config.AggroRange) != null)
                _monster.Wake();

            // Folded on the floor or getting up: it neither turns nor walks nor strikes.
            if (!_monster.IsRisen)
                return input;

            // A statue someone looks at holds still where it is, its target kept for when the gaze leaves it.
            if (_statue != null && _statue.IsWatched)
                return input;

            float time = Runner.SimulationTime;
            UpdateTarget(config, time);
            _monster.SetAlerted(_target != null);

            // Out of the fight the spell breaks: the caster chases or goes home.
            if (_spell != null && _mode != Mode.Fight)
                _spell.Stop();

            switch (_mode)
            {
                case Mode.Idle when config.PatrolRadius > 0f:
                    Patrol(config, ref input, time);
                    break;
                case Mode.Idle:
                    AimYaw(_homeYaw, 0f);
                    break;
                case Mode.Return:
                    FollowPath(_home, ref input, time);

                    if (Flat(_home - transform.position).magnitude < HomeRadius)
                    {
                        _mode = Mode.Idle;
                        _fighter.Health.Restore(_fighter.Health.MaxHealth);
                    }
                    break;
                case Mode.Chase:
                    FollowPath(_target.transform.position, ref input, time);
                    break;
                case Mode.Fight:
                    Fight(config, ref input, time);
                    break;
            }

            input.LookRotation = _look;

            return input;
        }

        private void UpdateTarget(MonsterConfig config, float time)
        {
            if (_target != null && (_target.Object == null || !_target.Object.IsValid || _target.Fighter.Health.IsDead || _target.State != AdventurerState.Alive))
                _target = null;

            float sqrLeash = config.LeashRange * config.LeashRange;

            if (_target == null)
                _target = FindTarget(config.AggroRange);

            if (_target == null)
            {
                if (_mode is Mode.Chase or Mode.Fight)
                    _mode = Mode.Return;

                return;
            }

            Vector3 toTarget = Flat(_target.transform.position - transform.position);
            float distance = toTarget.magnitude;
            bool canSee = CanSee(_target);

            if (canSee)
                _lastSeen = time;

            if ((transform.position - _home).sqrMagnitude > sqrLeash || time - _lastSeen > _loseSightTime)
            {
                _target = null;
                _mode = Mode.Return;

                return;
            }

            float fightRange = _spell != null ? config.Spell.Range - (_spell.Phase == SpellPhase.None ? CastRangeMargin : 0f)
                : config.IsRanged ? _attackRange + 2f : _fighter.Combat.Weapon.Reach + 1.2f;
            // A charger is committed to its ram: it must not start chasing mid-attack.
            bool isCommitted = config.IsCharger && _fighter.Combat.State == CombatState.Attack;
            _mode = isCommitted || (distance <= fightRange && canSee) ? Mode.Fight : Mode.Chase;
        }

        private AdventurerComponent FindTarget(float range)
        {
            AdventurerComponent best = null;
            float bestDistance = range * range;

            foreach (FighterComponent fighter in FighterComponent.All)
            {
                if (fighter.IsBot || fighter.Health.IsDead || !fighter.TryGetComponent(out AdventurerComponent adventurer))
                    continue;

                if (adventurer.State != AdventurerState.Alive || adventurer.IsInvisible || adventurer.IsLoadingIn)
                    continue;

                float distance = (fighter.transform.position - transform.position).sqrMagnitude;
                float crouchPenalty = fighter.Move.CrouchAmount > 0.5f ? 0.25f : 1f;

                if (adventurer.Effects.Has(StatusEffectKind.Taunt))
                    distance *= 0.1f;

                if (distance < bestDistance * crouchPenalty && CanSee(adventurer))
                {
                    best = adventurer;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private bool CanSee(AdventurerComponent target)
        {
            Vector3 from = _fighter.Body.EyePosition;
            Vector3 to = target.Fighter.Body.ChestPosition;
            Vector3 delta = to - from;

            return !Runner.GetPhysicsScene().Raycast(from, delta.normalized, delta.magnitude, _sightMask, QueryTriggerInteraction.Ignore);
        }

        private void FollowPath(Vector3 destination, ref PlayerInputData input, float time)
        {
            if (time >= _nextRepath)
            {
                _nextRepath = time + _repathInterval;
                _corner = 1;

                if (!NavMesh.CalculatePath(transform.position, destination, NavMesh.AllAreas, _path) || _path.corners.Length < 2)
                    _path.ClearCorners();
            }

            Vector3 waypoint = destination;

            if (_path.corners.Length >= 2)
            {
                while (_corner < _path.corners.Length - 1 && Flat(_path.corners[_corner] - transform.position).magnitude < WaypointRadius)
                    _corner++;

                waypoint = _path.corners[Mathf.Min(_corner, _path.corners.Length - 1)];
            }

            Vector3 direction = Flat(waypoint - transform.position);

            if (direction.sqrMagnitude < 0.01f)
                return;

            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            AimYaw(yaw, 0f);
            Vector3 local = Quaternion.Euler(0f, -_look.y, 0f) * direction.normalized;
            input.MoveDirection = new Vector2(local.x, local.z);
            OpenDoorAhead(direction.normalized);
        }

        private void OpenDoorAhead(Vector3 direction)
        {
            if (!Runner.GetPhysicsScene().Raycast(transform.position + Vector3.up, direction, out RaycastHit hit, 1.6f, _doorMask, QueryTriggerInteraction.Collide))
                return;

            DoorComponent door = hit.collider.GetComponentInParent<DoorComponent>();

            if (door != null && !door.IsOpen)
                door.ForceOpen(transform.position);
        }

        /// Calm, it walks from one random point near its post to another and lingers at each.
        private void Patrol(MonsterConfig config, ref PlayerInputData input, float time)
        {
            if (time < _nextPatrolTime)
                return;

            if (Flat(_patrolPoint - transform.position).magnitude < WaypointRadius || time > _patrolGiveUpTime)
            {
                Vector2 offset = Random.insideUnitCircle * config.PatrolRadius;
                _patrolPoint = NavMesh.SamplePosition(_home + new Vector3(offset.x, 0f, offset.y), out NavMeshHit hit, 1f, NavMesh.AllAreas) ? hit.position : _home;
                _nextPatrolTime = time + Random.Range(s_patrolPause.x, s_patrolPause.y);
                _patrolGiveUpTime = _nextPatrolTime + PatrolGiveUp;

                return;
            }

            FollowPath(_patrolPoint, ref input, time);
            input.Buttons.Set(PlayerInputButtons.Sprint, true);
        }

        private void Fight(MonsterConfig config, ref PlayerInputData input, float time)
        {
            if (_spell != null)
            {
                FightCast(config.Spell);

                return;
            }

            CombatComponent combat = _fighter.Combat;
            WeaponConfig weapon = combat.Weapon;
            Vector3 toTarget = Flat(_target.transform.position - transform.position);
            float distance = toTarget.magnitude;
            bool isAttackDown = false;
            bool isBlockDown = false;

            if (weapon.IsRanged)
                FightRanged(weapon.Ranged, distance, ref input, ref isAttackDown, time);
            else if (config.IsCharger)
                FightCharge(config, combat, weapon, distance, ref input, ref isAttackDown, time);
            else
                FightMelee(config, combat, weapon, distance, ref input, ref isAttackDown, ref isBlockDown, time);

            input.Buttons.Set(weapon.AttackButton, isAttackDown);
            input.Buttons.Set(weapon.BlockButton, isBlockDown);
            _wasAttackDown = isAttackDown;
        }

        private void FightMelee(MonsterConfig config, CombatComponent combat, WeaponConfig weapon, float distance,
            ref PlayerInputData input, ref bool isAttackDown, ref bool isBlockDown, float time)
        {
            float reach = weapon.Reach;

            if (combat.State == CombatState.Attack)
            {
                if (combat.Phase == AttackPhase.Windup && config.LungeImpulse > 0f && !_hasLunged && distance > reach * 0.6f)
                {
                    _hasLunged = true;
                    _fighter.Move.AddImpulse(transform.forward * config.LungeImpulse);
                }

                bool wantsCombo = combat.AttackIndex + 1 < _plannedChain && combat.IsComboWindowOpen && !combat.IsComboQueued;
                isAttackDown = wantsCombo && !_wasAttackDown;
                _nextAttackTime = time + Random.Range(config.AttackPauseMin, config.AttackPauseMax);

                return;
            }

            _hasLunged = false;
            // Footage swings are cut at a head straight ahead: aiming lower would tilt their arcs under it.
            AimAt(config.PicksAttack ? _target.Fighter.Body.EyePosition : _target.Fighter.Body.ChestPosition);
            UpdateStrafe(time);
            int attack = config.PicksAttack ? _nextAttack % weapon.Attacks.Length : 0;
            // Up close it swings anyway: a crouched target's head may be under every arc.
            bool isInReach = config.LungeImpulse > 0f ? distance <= reach * 1.6f
                : distance <= reach * 0.5f || ReachesBody(weapon, weapon.Attacks[attack], distance <= reach);

            // Out of reach it walks straight at the target: strafing on the way in only circles it.
            if (!isInReach)
                input.MoveDirection = Vector2.up;
            else if (distance < reach * 0.4f)
                input.MoveDirection = new Vector2(_strafe * 0.5f, -0.6f);
            else
                input.MoveDirection = new Vector2(_strafe * 0.6f, 0f);

            if (config.CanBlock && ShouldBlock(combat, distance))
            {
                isBlockDown = true;

                return;
            }

            if (isInReach && time >= _nextAttackTime && !_wasAttackDown && combat.State == CombatState.Idle)
            {
                isAttackDown = true;
                _plannedChain = config.PicksAttack ? 1 : config.IsBoss ? weapon.Attacks.Length : Random.Range(1, weapon.Attacks.Length + 1);
                combat.SetSeriesStart(attack);
                _nextAttack = Random.Range(0, weapon.Attacks.Length);
            }
        }

        /// Turns to the target and casts, then holds the beam on it, turning after it slowly; behind its back the spell breaks and
        /// it has to turn and cast again. It stands still the whole time.
        private void FightCast(MonsterSpell spell)
        {
            Vector3 chest = _target.Fighter.Body.ChestPosition;
            Vector3 toTarget = Flat(chest - transform.position);
            float bearing = Mathf.Abs(Mathf.DeltaAngle(_look.y, Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg));
            SpellPhase phase = _spell.Phase;

            if (phase != SpellPhase.None && (bearing > spell.BackAngle || _spell.Target != _target))
            {
                _spell.Stop();

                return;
            }

            if (phase == SpellPhase.None)
            {
                AimAt(chest);

                if (bearing <= spell.StartAngle && _fighter.Combat.State == CombatState.Idle)
                    _spell.StartCast(_target);

                return;
            }

            AimAt(chest, spell.TrackSpeed);

            if (phase == SpellPhase.Cast && _fighter.Combat.BusyTimeLeft <= Runner.DeltaTime * 1.5f)
                _spell.Channel();
        }

        /// Whether the blade of this swing, as it would sweep from where the monster stands now, passes through the target's head or chest;
        /// a weapon without baked traces falls back to its nominal reach.
        private bool ReachesBody(WeaponConfig weapon, MeleeAttackConfig attack, bool fallback)
        {
            if (!attack.EvaluateTrace(0f, weapon.IsMirrored, out _, out _))
                return fallback;

            Vector3 head = _target.Fighter.Body.EyePosition;
            Vector3 chest = _target.Fighter.Body.ChestPosition;
            FighterBodyComponent body = _fighter.Body;

            for (int i = 0; i <= ReachSamples; i++)
            {
                attack.EvaluateTrace(Mathf.Lerp(attack.ActiveStart, attack.ActiveEnd, i / (float)ReachSamples), weapon.IsMirrored, out Vector3 basePoint, out Vector3 tipPoint);
                Vector3 from = body.UpperToWorld(basePoint);
                Vector3 to = body.UpperToWorld(tipPoint);

                if (IsNear(head, from, to) || IsNear(chest, from, to))
                    return true;
            }

            return false;
        }

        private static bool IsNear(Vector3 point, Vector3 from, Vector3 to)
        {
            float along = Mathf.Clamp01(Vector3.Dot(point - from, to - from) / Mathf.Max((to - from).sqrMagnitude, 1e-6f));

            return (Vector3.Lerp(from, to, along) - point).sqrMagnitude <= BlowRadius * BlowRadius;
        }

        /// Flying heads screech through the windup, then ram the spot where the target stood when the screech began.
        private void FightCharge(MonsterConfig config, CombatComponent combat, WeaponConfig weapon, float distance,
            ref PlayerInputData input, ref bool isAttackDown, float time)
        {
            if (combat.State == CombatState.Attack)
            {
                Vector3 toPoint = Flat(_chargePoint - transform.position);

                if (combat.Phase == AttackPhase.Windup)
                    AimAt(_chargePoint);
                else if (combat.Phase == AttackPhase.Active && Vector3.Dot(toPoint, transform.forward) > -0.5f)
                    Ram(config, ref input);

                _nextAttackTime = time + Random.Range(config.AttackPauseMin, config.AttackPauseMax);

                return;
            }

            _hasLunged = false;
            AimAt(_target.Fighter.Body.ChestPosition);
            UpdateStrafe(time);

            float range = weapon.Reach;
            float forward = distance > range * 0.9f ? 1f : distance < range * 0.45f ? -0.7f : 0f;
            input.MoveDirection = new Vector2(_strafe * 0.6f, forward);

            if (distance <= range && time >= _nextAttackTime && !_wasAttackDown && combat.State == CombatState.Idle)
            {
                isAttackDown = true;
                _chargePoint = _target.Fighter.Body.ChestPosition;
            }
        }

        private void Ram(MonsterConfig config, ref PlayerInputData input)
        {
            input.MoveDirection = Vector2.up;

            if (_hasLunged)
                return;

            _hasLunged = true;
            _fighter.Move.AddImpulse(transform.forward * (_fighter.Move.Config.RunSpeed * config.ChargeSpeed / DungeonFormulas.BaseMoveSpeed));
        }

        private bool ShouldBlock(CombatComponent combat, float distance)
        {
            CombatComponent targetCombat = _target.Fighter.Combat;
            bool isThreat = targetCombat.State == CombatState.Attack && targetCombat.Phase != AttackPhase.Recovery &&
                            distance <= targetCombat.Weapon.Reach + 1f;

            if (!isThreat || !combat.Weapon.Block.CanBlock || combat.State == CombatState.Attack)
                return false;

            if (_reactedAttackTick != targetCombat.StateTick)
            {
                _reactedAttackTick = targetCombat.StateTick;
                _isReactionBlock = Random.value < 0.5f;
            }

            return _isReactionBlock;
        }

        private void FightRanged(RangedConfig ranged, float distance, ref PlayerInputData input, ref bool isAttackDown, float time)
        {
            CombatComponent combat = _fighter.Combat;
            float flightTime = distance / ranged.MaxSpeed;
            Vector3 aimPoint = _target.Fighter.Body.ChestPosition;
            aimPoint.y += 0.5f * -ranged.Gravity * flightTime * flightTime;
            // The shot leaves from the muzzle along the eye's aim: aim the eye as the muzzle has to point.
            AimAt(aimPoint + _fighter.Body.EyePosition - combat.GetShotOrigin(ranged));

            // Archers plant their feet to aim and only turn; they walk again once the target is out of range.
            if (distance > _attackRange)
                _isApproaching = true;
            else if (distance < _attackRange - 2f)
                _isApproaching = false;

            if (_isApproaching)
            {
                input.MoveDirection = Vector2.up;

                return;
            }

            // A crossbow is cocked by hand when idle and shot with one press once loaded.
            if (ranged.IsManualReload)
            {
                bool isReady = combat.State == CombatState.Idle;
                input.Buttons.Set(PlayerInputButtons.Reload, isReady && !combat.IsLoaded);
                isAttackDown = isReady && combat.IsLoaded && !_wasAttackDown && time >= _nextAttackTime;

                if (isAttackDown)
                    _nextAttackTime = time + Random.Range(_monster.Config.AttackPauseMin, _monster.Config.AttackPauseMax);

                return;
            }

            if (combat.State == CombatState.Draw)
            {
                if (combat.DrawPower < 1f)
                    _releaseTime = time + Random.Range(0.1f, 0.4f);

                isAttackDown = time < _releaseTime;
                _nextAttackTime = time + Random.Range(_monster.Config.AttackPauseMin, _monster.Config.AttackPauseMax);
            }
            else if (combat.State == CombatState.Idle && time >= _nextAttackTime)
            {
                isAttackDown = true;
                _releaseTime = float.MaxValue;
            }
        }

        private void UpdateStrafe(float time)
        {
            if (time < _nextStrafeTime)
                return;

            _strafe = _monster.Config.IsDirect ? 0 : Random.Range(-1, 2);
            _nextStrafeTime = time + Random.Range(0.8f, 2f);
        }

        private void AimAt(Vector3 point, float turnSpeed = 0f)
        {
            Vector3 direction = point - _fighter.Body.EyePosition;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            AimYaw(yaw, pitch, turnSpeed);
        }

        /// Turns the look at the brain's turn speed, or the given one.
        private void AimYaw(float yaw, float pitch, float turnSpeed = 0f)
        {
            float step = (turnSpeed > 0f ? turnSpeed : _turnSpeed) * Runner.DeltaTime;
            _look.y = Mathf.MoveTowardsAngle(_look.y, yaw, step);
            _look.x = Mathf.MoveTowards(_look.x, pitch, step);
        }

        private static Vector3 Flat(Vector3 vector)
        {
            vector.y = 0f;

            return vector;
        }
    }
}
