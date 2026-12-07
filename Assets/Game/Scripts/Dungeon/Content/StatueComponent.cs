using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A living statue (DD-032): while any adventurer looks at it, it freezes in whatever pose it is in - no step, no turn, a swing under way
    /// is dropped unstruck. Unwatched it walks at its target grinding stone on stone. The host decides who looks; every client freezes the
    /// animator and plays the grinding from that one flag.
    public sealed class StatueComponent : NetworkBehaviour
    {
        /// Somebody looks at it: it stands still. Set by the host.
        [Networked]
        public NetworkBool IsWatched { get; private set; }

        [SerializeField]
        private MonsterComponent _monster;

        [SerializeField]
        private Animator _animator;

        [SerializeField, Tooltip("Half-angle of the cone round an adventurer's aim that counts as looking at the statue")]
        private float _viewAngle = 40f;

        [SerializeField, Tooltip("No one farther than this watches it")]
        private float _viewRange = 40f;

        [SerializeField, Tooltip("Heights on the statue checked for a clear line of sight: any one seen counts")]
        private float[] _sightHeights = { 0.4f, 1.1f, 1.7f };

        [SerializeField]
        private LayerMask _sightMask = 1;

        private const float MoveSpeed = 0.3f;
        private const float LoopVolume = 0.9f;
        private const float LoopFade = 0.08f;

        private AudioSource _loop;

        public override void Spawned()
        {
            _loop = gameObject.AddComponent<AudioSource>();
            _loop.loop = true;
            _loop.playOnAwake = false;
            _loop.spatialBlend = 1f;
            _loop.rolloffMode = AudioRolloffMode.Linear;
            _loop.minDistance = 2f;
            _loop.maxDistance = 30f;
            _loop.dopplerLevel = 0f;
            _loop.volume = 0f;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            FighterComponent fighter = _monster.Fighter;
            IsWatched = fighter.Health.IsAlive && IsSeen();

            if (IsWatched && fighter.Combat.State == CombatState.Attack)
                fighter.Combat.ResetState();
        }

        public override void Render()
        {
            bool isAlive = _monster.Fighter.Health.IsAlive;
            _animator.speed = IsWatched && isAlive ? 0f : 1f;
            Vector3 velocity = _monster.Fighter.Move.Velocity;
            velocity.y = 0f;
            bool isGrinding = isAlive && !IsWatched && velocity.magnitude > MoveSpeed;

            if (isGrinding && !_loop.isPlaying)
                StartLoop();

            _loop.volume = Mathf.MoveTowards(_loop.volume, isGrinding ? LoopVolume : 0f, Time.deltaTime / LoopFade);

            if (!isGrinding && _loop.volume <= 0f && _loop.isPlaying)
                _loop.Stop();
        }

        private void StartLoop()
        {
            AudioClip clip = MonsterSoundConfig.Pick(_monster.Config.Sounds?.MoveLoop);

            if (clip == null)
                return;

            _loop.clip = clip;
            _loop.pitch = Random.Range(0.95f, 1.05f);
            _loop.time = Random.Range(0f, clip.length * 0.8f);
            _loop.Play();
        }

        private bool IsSeen()
        {
            foreach (FighterComponent fighter in FighterComponent.All)
            {
                if (fighter.IsBot || fighter.Health.IsDead || !fighter.TryGetComponent(out AdventurerComponent adventurer) || adventurer.State != AdventurerState.Alive)
                    continue;

                if (IsSeenBy(fighter.Body))
                    return true;
            }

            return false;
        }

        private bool IsSeenBy(FighterBodyComponent body)
        {
            Vector3 eye = body.EyePosition;

            foreach (float height in _sightHeights)
            {
                Vector3 delta = transform.position + Vector3.up * height - eye;

                if (delta.sqrMagnitude > _viewRange * _viewRange || Vector3.Angle(body.AimDirection, delta) > _viewAngle)
                    continue;

                if (!Runner.GetPhysicsScene().Raycast(eye, delta.normalized, delta.magnitude, _sightMask, QueryTriggerInteraction.Ignore))
                    return true;
            }

            return false;
        }
    }
}
