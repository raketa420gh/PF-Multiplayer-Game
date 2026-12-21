using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Clock of everything that lives in the hub and the tremor of the Ridge: once in a minute and a half the Shaft flares, dust falls
    /// from the vault and all that hangs starts to swing. Purely visual, every peer runs its own.
    [DefaultExecutionOrder(-50)]
    public sealed class HubLifeComponent : MonoBehaviour
    {
        public float Clock => _clock;
        /// Strength of the tremor, 0..1.
        public float Quake => _quake;
        /// Radians a hanging thing swings by: the draught of the Shaft, much more after a tremor.
        public float Sway => _sway;

        [SerializeField]
        private float _firstQuake = 45f;

        [SerializeField, Tooltip("Seconds between tremors, from and to")]
        private Vector2 _quakeInterval = new(80f, 105f);

        [SerializeField]
        private AudioClip _quakeClip;

        [SerializeField]
        private AudioClip _creakClip;

        private const float QuakeLength = 9f;
        private const float CreakDelay = 0.9f;
        private const float Draught = 0.012f;
        private static readonly int s_time = Shader.PropertyToID("_HubTime");
        private static readonly int s_quakeId = Shader.PropertyToID("_HubQuake");
        private static readonly int s_strike = Shader.PropertyToID("_HubStrike");

        private float _clock;
        private float _quake;
        private float _sway = Draught;
        private float _quakeAt = -100f;
        private float _nextQuake;
        private bool _isCreakDue;

        private void Awake()
        {
            _nextQuake = _firstQuake;
            Shader.SetGlobalFloat(s_strike, -100f);
        }

        private void Update()
        {
            _clock += Time.deltaTime;

            if (_clock > _nextQuake)
                Shake();

            float age = _clock - _quakeAt;
            _quake = age > QuakeLength ? 0f : Smooth(0f, 0.7f, age) * (1f - Smooth(3f, 7.5f, age));
            _sway += (Draught + 0.11f * _quake - _sway) * Mathf.Min(1f, Time.deltaTime * (_quake > 0.1f ? 1.2f : 0.16f));

            if (_isCreakDue && age > CreakDelay)
            {
                _isCreakDue = false;
                DungeonAudioComponent.Play(_creakClip, transform.TransformPoint(-6f, 9f, 0f), 1f, 0.8f);
            }

            Shader.SetGlobalFloat(s_time, _clock);
            Shader.SetGlobalFloat(s_quakeId, _quake);
        }

        public void Shake()
        {
            _quakeAt = _clock;
            _nextQuake = _clock + Random.Range(_quakeInterval.x, _quakeInterval.y);
            _isCreakDue = true;
            DungeonAudioComponent.Play(_quakeClip, transform.TransformPoint(0f, 1f, 0f), 1f);
        }

        /// Sparks fly off the anvil from now on.
        public void Strike()
        {
            Shader.SetGlobalFloat(s_strike, _clock);
        }

        public static float Smooth(float from, float to, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
        }

        /// Euler angles of the mockup (radians, right-handed, order XYZ) as a rotation of the game.
        public static Quaternion Turn(float x, float y, float z)
        {
            return Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
        }
    }
}
