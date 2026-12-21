using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The live anchor's crystal: floats and turns, its shards circle round it.
    public sealed class HubCrystalComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private Transform _core;

        [SerializeField]
        private Transform[] _shards;

        private Vector3 _place;

        private void Awake()
        {
            _place = transform.localPosition;
        }

        private void Update()
        {
            float time = _life.Clock;
            transform.localPosition = _place + Vector3.up * (0.08f * Mathf.Sin(time * 0.9f));
            _core.localRotation = HubLifeComponent.Turn(0f, time * 0.5f, 0f);

            for (int i = 0; i < _shards.Length; i++)
            {
                float angle = time * (0.35f + 0.05f * (i % 3)) + i * 0.7f;
                float radius = 0.85f + 0.2f * Mathf.Sin(time * 0.6f + i);
                Vector3 position = new Vector3(radius * Mathf.Cos(angle), 0.5f * Mathf.Sin(time * 0.7f + i * 1.7f), -radius * Mathf.Sin(angle));
                _shards[i].SetLocalPositionAndRotation(position, HubLifeComponent.Turn(0f, angle * 2f, 0f));
            }
        }
    }
}
