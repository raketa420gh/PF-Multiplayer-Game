using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A held beam between a staff's tip and a fighter's chest (AbilityVfx.SpellRay): it shoots out, then writhes and throbs while
    /// it holds. Ends are read after the animation each frame, so the beam stays on the tip and the chest. No networking.
    public sealed class SpellRayView : MonoBehaviour
    {
        private const int Points = 28;
        private const float ShootTime = 0.12f;
        /// Sideways writhe of the core at the middle of a 10 m beam; the ends stay put.
        private const float Writhe = 0.09f;

        private Transform _from;
        private FighterBodyComponent _to;
        private LineRenderer _core;
        private LineRenderer _glow;
        private Transform _flare;
        private Transform _impact;
        private float _coreWidth;
        private float _glowWidth;
        private float _shot;
        private float _seed;

        private void LateUpdate()
        {
            if (_from == null || _to == null || !_core.enabled)
                return;

            Vector3 start = _from.position;
            _shot = Mathf.MoveTowards(_shot, 1f, Time.deltaTime / ShootTime);
            Vector3 end = Vector3.Lerp(start, _to.ChestPosition, _shot);
            Vector3 delta = end - start;
            float length = delta.magnitude;

            if (length < 0.01f)
                return;

            Vector3 along = delta / length;
            Vector3 side = Vector3.Cross(along, Vector3.up).sqrMagnitude > 0.01f ? Vector3.Cross(along, Vector3.up).normalized : Vector3.right;
            Vector3 up = Vector3.Cross(side, along);
            float time = Time.time;
            float amplitude = Writhe * Mathf.Clamp(length / 10f, 0.3f, 1.5f);

            for (int i = 0; i < Points; i++)
            {
                float share = i / (Points - 1f);
                float envelope = Mathf.Sin(share * Mathf.PI);
                float x = Mathf.PerlinNoise(share * 4f - time * 7f, _seed) - 0.5f;
                float y = Mathf.PerlinNoise(_seed + 3.7f, share * 4f - time * 6f) - 0.5f;
                Vector3 offset = (side * x + up * y) * (2f * amplitude * envelope);
                Vector3 point = start + delta * share;
                _core.SetPosition(i, point + offset);
                _glow.SetPosition(i, point + offset * 0.5f);
            }

            float throb = 1f + 0.22f * Mathf.Sin(time * 23f) + 0.12f * Mathf.Sin(time * 9.3f + _seed);
            _core.widthMultiplier = _coreWidth * throb;
            _glow.widthMultiplier = _glowWidth * (2f - throb * 0.8f);
            _flare.position = start;
            _impact.SetPositionAndRotation(end, Quaternion.LookRotation(-along));
        }

        public void Setup(Transform from, FighterBodyComponent to, LineRenderer core, LineRenderer glow, Transform flare, Transform impact)
        {
            _from = from;
            _to = to;
            _core = core;
            _glow = glow;
            _flare = flare;
            _impact = impact;
            _coreWidth = core.widthMultiplier;
            _glowWidth = glow.widthMultiplier;
            _seed = Random.value * 100f;
            _core.positionCount = Points;
            _glow.positionCount = Points;
            LateUpdate();
        }
    }
}
