using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A silhouette behind a lit window: someone paces the room and turns at its ends.
    public sealed class HubStrollComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField, Tooltip("Half the way, m")]
        private float _reach = 0.19f;

        [SerializeField, Tooltip("Radians a second")]
        private float _speed = 0.55f;

        private Vector3 _place;

        private void Awake()
        {
            _place = transform.localPosition;
        }

        private void Update()
        {
            float phase = _life.Clock * _speed;
            transform.localPosition = _place + Vector3.right * (_reach * Mathf.Sin(phase));
            transform.localScale = new Vector3(0.8f + 0.2f * Mathf.Abs(Mathf.Cos(phase)), 1f, 1f);
        }
    }
}
