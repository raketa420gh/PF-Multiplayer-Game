using Fusion;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public sealed class FighterMoveComponent : NetworkBehaviour
    {
        public const float MaxPitch = 90f;

        public MovementConfig Config => _config;
        public Vector3 Velocity => _controller.Velocity;
        public bool IsGrounded => _controller.Grounded;
        public CapsuleCollider Blocker => _blocker;
        /// Share of the run speed the body may move at right now: the stats, the stance, the direction, the water and what the fighter is doing.
        public float SpeedShare => _speedShare;

        [Networked]
        public float Pitch { get; private set; }

        [Networked]
        public float CrouchAmount { get; private set; }

        /// Stood still on a floor that does not move at the last simulated tick. Now and then it is false for a tick, so that a body
        /// left unsimulated notices the floor going from under it.
        public bool IsAtRest => _isAtRest && (Runner.Tick + (int)Object.Id.Raw) % RestCheckTicks != 0;
        public bool IsDashing => !_dashTimer.ExpiredOrNotRunning(Runner);
        /// Crouch amount of one sitting on the ground: the eyes come down to about a metre.
        public const float SitCrouch = 1.65f;
        public const float SitTime = 2f;

        [SerializeField]
        private MovementConfig _config;

        [SerializeField]
        private NetworkCharacterController _controller;

        [SerializeField]
        private CharacterController _collider;

        [SerializeField, Tooltip("Body-wide capsule on its own layer: it only stops the controllers of other characters, attacks never see it")]
        private CapsuleCollider _blocker;

        [SerializeField]
        private LayerMask _groundMask = 1;

        [SerializeField, Tooltip("Trigger volumes of standing water, on the Ignore Raycast layer so shots and the NavMesh never see them")]
        private LayerMask _waterMask = 1 << 2;

        [SerializeField, Range(0.1f, 1f)]
        private float _waterMultiplier = 0.6f;

        [Networked]
        private TickTimer _dashTimer { get; set; }

        [Networked]
        private Vector3 _dashVelocity { get; set; }

        /// Highest point of the body since its feet left the ground.
        [Networked]
        private float _airborneTop { get; set; }

        private const float SnapDistance = 0.35f;
        private const float WaterProbe = 0.2f;
        private const float RestSpeed = 0.1f;
        private const int RestCheckTicks = 32;

        private static readonly Collider[] s_water = new Collider[1];
        private float _fall;
        private float _speedShare = 1f;
        private bool _isSettled;
        private bool _isAtRest;
        private bool _isOnPlatform;
        private BodyConfig _body;

        public override void Spawned()
        {
            _body = GetComponent<FighterBodyComponent>().Config;

            if (_blocker != null)
                Physics.IgnoreCollision(_collider, _blocker);

            ApplyConfig();
            _controller.rotationSpeed = 0f;

            if (HasStateAuthority)
                _airborneTop = transform.position.y;
        }

        /// Sitting on the ground lowers the body past a full crouch, sitting down and getting up take SitTime.
        public void Simulate(Vector2 move, Vector2 look, bool isWalk, bool isCrouch, bool isJump, float speedMultiplier, bool isSeated = false, bool isInSeat = false)
        {
            _isSettled = false;
            _isAtRest = false;
            _isOnPlatform = false;
            ApplyConfig();
            SetBodyActive(true);
            Pitch = Mathf.Clamp(look.x, -MaxPitch, MaxPitch);
            transform.rotation = Quaternion.Euler(0f, look.y, 0f);

            float crouchTarget = isSeated ? SitCrouch : isCrouch ? 1f : 0f;
            float crouch = CrouchAmount;
            CrouchAmount = Mathf.MoveTowards(CrouchAmount, crouchTarget, Runner.DeltaTime * (isInSeat ? SitCrouch / SitTime : 1f / _config.CrouchTransitionTime));
            UpdateCollider(CrouchAmount - crouch);

            if (IsDashing)
            {
                SimulateDash();

                return;
            }

            if (isJump && CrouchAmount < 0.5f)
                _controller.Jump();

            bool wasGrounded = _controller.Grounded;

            if (wasGrounded)
                Ride();

            float riseSpeed = _controller.Velocity.y;
            _controller.maxSpeed = GetSpeed(move, isWalk) * speedMultiplier * (IsWading() ? _waterMultiplier : 1f);
            _speedShare = _controller.maxSpeed / _config.RunSpeed;
            _controller.Move(transform.rotation * new Vector3(move.x, 0f, move.y));

            // The controller derives velocity from displacement: a step-up or a push out of another capsule would
            // become a launch speed, so upward motion that was not a jump or an impulse is dropped.
            if (wasGrounded && riseSpeed <= 0f && _controller.Velocity.y > 0f)
                _controller.Velocity = Vector3.Scale(_controller.Velocity, new Vector3(1f, 0f, 1f));

            if (wasGrounded && riseSpeed <= 0f && !_controller.Grounded)
                SnapToGround();

            TrackFall(wasGrounded);
            _isAtRest = _controller.Grounded && !_isOnPlatform && move == Vector2.zero && _controller.Velocity.sqrMagnitude < RestSpeed * RestSpeed;
        }

        /// A dead body falls to the ground, then leaves physics for good: nobody pushes it or bumps into it.
        /// The network controller switches the collider back on before every tick, so a settled body is put away again each time.
        public void SimulateDead(Vector2 look)
        {
            if (!_isSettled)
            {
                Simulate(Vector2.zero, look, false, false, false, 0f);
                _isSettled = _controller.Grounded;
            }

            SetBodyActive(!_isSettled);
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _controller.Velocity = Vector3.zero;
            _controller.Teleport(position, Quaternion.Euler(0f, yaw, 0f));
            _airborneTop = position.y;
            _isAtRest = false;
        }

        /// Height of the last fall that ended on the ground, once; 0 when the body has not landed since the last call.
        public float TakeFall()
        {
            float fall = _fall;
            _fall = 0f;

            return fall;
        }

        /// Moves the body at a fixed velocity for a moment, ignoring input; the first wall or body in the way ends it.
        public void Dash(Vector3 velocity, float duration)
        {
            _dashVelocity = velocity;
            _dashTimer = TickTimer.CreateFromSeconds(Runner, duration);
        }

        public void SetBlocking(bool isBlocking)
        {
            if (_blocker != null)
                _blocker.enabled = isBlocking;
        }

        /// Off: the controller collides with nothing, so it stops no one even while the network controller has it enabled.
        public void SetBodyActive(bool isActive)
        {
            _collider.enabled = isActive;
            _collider.excludeLayers = isActive ? 0 : ~0;
        }

        public void AddImpulse(Vector3 impulse)
        {
            _controller.Velocity += impulse;
            _isAtRest = false;
        }

        /// Every tick: the config may be tuned while the game runs.
        private void ApplyConfig()
        {
            _controller.acceleration = _config.Acceleration;
            _controller.braking = _config.Braking;
            _controller.gravity = _config.Gravity;
            _controller.jumpImpulse = _config.JumpImpulse;
        }

        private void SimulateDash()
        {
            _controller.Velocity = Vector3.zero;

            if ((_collider.Move(_dashVelocity * Runner.DeltaTime) & CollisionFlags.Sides) != 0)
                _dashTimer = TickTimer.None;

            SnapToGround();
        }

        /// Walking down stairs and ramps the capsule would leave the ground on every tick; this keeps the feet on it.
        private void SnapToGround()
        {
            float radius = _collider.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (_collider.radius + 0.05f);

            if (!Runner.GetPhysicsScene().SphereCast(origin, radius, Vector3.down, out RaycastHit hit, SnapDistance, _groundMask, QueryTriggerInteraction.Ignore))
                return;

            _collider.Move(Vector3.down * hit.distance);
            _controller.Grounded = true;
        }

        /// A body standing on a moving floor goes along with it; the controller is off for the move, so the floor that has
        /// already risen this tick does not push it back.
        private void Ride()
        {
            Vector3 origin = transform.position + Vector3.up * (_collider.radius + 0.05f);

            if (!Runner.GetPhysicsScene().SphereCast(origin, _collider.radius * 0.9f, Vector3.down, out RaycastHit hit, SnapDistance, _groundMask, QueryTriggerInteraction.Ignore)
                || hit.collider.GetComponentInParent<IMovingPlatform>() is not { } platform)
                return;

            _isOnPlatform = true;
            Vector3 step = platform.GetStep(Runner.Tick);

            if (step == Vector3.zero)
                return;

            _collider.enabled = false;
            transform.position += step;
            _collider.enabled = true;
            _airborneTop = transform.position.y;
        }

        private void TrackFall(bool wasGrounded)
        {
            float y = transform.position.y;

            if (!_controller.Grounded)
                _airborneTop = wasGrounded ? y : Mathf.Max(_airborneTop, y);
            else if (!wasGrounded)
                _fall = Mathf.Max(_fall, _airborneTop - y);
        }

        private bool IsWading()
        {
            return Runner.GetPhysicsScene().OverlapSphere(transform.position + Vector3.up * WaterProbe, WaterProbe, s_water, _waterMask, QueryTriggerInteraction.Collide) > 0;
        }

        private float GetSpeed(Vector2 move, bool isWalk)
        {
            float speed = _config.RunSpeed;

            if (isWalk)
                speed *= _config.WalkMultiplier;

            speed = Mathf.Lerp(speed, speed * _config.CrouchMultiplier, CrouchAmount);

            if (move.y < -0.1f)
                speed *= _config.BackpedalMultiplier;
            else if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                speed *= _config.StrafeMultiplier;

            return speed;
        }

        /// In the air a crouch tucks the legs instead of lowering the body: the feet come up by as much as the body model
        /// drops, so the head and the eye stay where they were and the capsule shrinks from below.
        private void UpdateCollider(float change)
        {
            float lift = _controller.Grounded ? 0f : change * _body.CrouchDrop;

            if (lift < 0f)
                _collider.Move(Vector3.up * lift);

            float height = Mathf.Lerp(_config.StandHeight, _config.CrouchHeight, CrouchAmount);
            _collider.height = height;
            _collider.center = new Vector3(0f, height * 0.5f, 0f);

            if (lift > 0f)
                _collider.Move(Vector3.up * lift);
        }
    }
}
