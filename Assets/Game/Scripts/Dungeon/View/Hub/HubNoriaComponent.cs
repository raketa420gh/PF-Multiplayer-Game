using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Scripts.Dungeon
{
    /// The bucket chain over the great wheel: up from the depth, half a turn over the rim and down again. Buckets carry glowing dust
    /// until they tip. Drawn instanced, nothing of it is an object.
    public sealed class HubNoriaComponent : MonoBehaviour
    {
        [Serializable]
        private sealed class Part
        {
            public Mesh Mesh;
            public Material Material;
        }

        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private Part[] _buckets;

        [SerializeField]
        private Part[] _links;

        [SerializeField, Tooltip("Glowing dust in a bucket that is on its way up")]
        private Part _dust;

        [SerializeField]
        private AudioClip[] _clanks;

        [SerializeField, Tooltip("Height of the wheel's axle")]
        private float _axle = 9.8f;

        [SerializeField, Tooltip("Height at which the chain turns back in the dark")]
        private float _depth = -13f;

        [SerializeField]
        private float _radius = 3.58f;

        [SerializeField, Tooltip("Turn of the wheel, radians a second")]
        private float _speed = 0.16535f;

        [SerializeField]
        private float _linkStep = 0.36f;

        [SerializeField]
        private int _bucketCount = 22;

        /// Angle over the rim at which a bucket spills.
        private const float TipAngle = 1.5f;

        private Matrix4x4[] _bucketPoses;
        private Matrix4x4[] _linkPoses;
        private Matrix4x4[] _dustPoses;
        private float _rise;
        private float _arc;
        private float _length;
        private int _step = -1;

        private void Awake()
        {
            _rise = _axle - _depth;
            _arc = Mathf.PI * _radius;
            _length = 2f * _rise + _arc;
            _bucketPoses = new Matrix4x4[_bucketCount];
            _dustPoses = new Matrix4x4[_bucketCount];
            _linkPoses = new Matrix4x4[2 * Mathf.RoundToInt(_length / _linkStep / 2f)];
        }

        private void Update()
        {
            float travel = _speed * _radius * _life.Clock;
            int full = 0;

            for (int i = 0; i < _bucketCount; i++)
            {
                _bucketPoses[i] = GetPose(travel + i * _length / _bucketCount, out float angle);

                if (angle < TipAngle)
                    _dustPoses[full++] = _bucketPoses[i];
            }

            for (int i = 0; i < _linkPoses.Length; i++)
                _linkPoses[i] = GetPose(travel + i * _length / _linkPoses.Length, out _);

            foreach (Part part in _buckets)
                Draw(part, _bucketPoses, _bucketCount, ShadowCastingMode.On);

            foreach (Part part in _links)
                Draw(part, _linkPoses, _linkPoses.Length, ShadowCastingMode.Off);

            if (full > 0)
                Draw(_dust, _dustPoses, full, ShadowCastingMode.Off);

            Clank(travel);
        }

        /// Where the chain is `distance` along its loop: rising on one side, over the wheel, falling on the other.
        private Matrix4x4 GetPose(float distance, out float angle)
        {
            distance = Mathf.Repeat(distance, _length);
            Vector3 position;

            if (distance < _rise)
            {
                angle = 0f;
                position = new Vector3(0f, _depth + distance, -_radius);
            }
            else if (distance < _rise + _arc)
            {
                angle = (distance - _rise) / _radius;
                position = new Vector3(0f, _axle + _radius * Mathf.Sin(angle), -_radius * Mathf.Cos(angle));
            }
            else
            {
                angle = Mathf.PI;
                position = new Vector3(0f, _axle - (distance - _rise - _arc), _radius);
            }

            return transform.localToWorldMatrix * Matrix4x4.TRS(position, HubLifeComponent.Turn(-angle, 0f, 0f), Vector3.one);
        }

        private void Draw(Part part, Matrix4x4[] poses, int count, ShadowCastingMode shadows)
        {
            RenderParams parameters = new RenderParams(part.Material)
            {
                layer = gameObject.layer,
                shadowCastingMode = shadows,
                receiveShadows = true,
                renderingLayerMask = DungeonLightLayers.Default,
                worldBounds = new Bounds(transform.position, new Vector3(10f, 60f, 10f))
            };
            Graphics.RenderMeshInstanced(parameters, part.Mesh, 0, poses, count);
        }

        /// A bucket goes over the top of the wheel.
        private void Clank(float travel)
        {
            int step = Mathf.FloorToInt((travel - _rise - _arc * 0.5f) / (_length / _bucketCount));

            if (step == _step)
                return;

            if (_step != -1)
                DungeonAudioComponent.Play(_clanks[UnityEngine.Random.Range(0, _clanks.Length)], transform.TransformPoint(0f, _axle + _radius, 0f), 0.5f, UnityEngine.Random.Range(0.85f, 1f));

            _step = step;
        }
    }
}
