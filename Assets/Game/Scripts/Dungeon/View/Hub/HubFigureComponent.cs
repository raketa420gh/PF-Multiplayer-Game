using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A dweller of the hub built of primitives: breathes, shifts and turns the head to the nearest player.
    public sealed class HubFigureComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private Transform _body;

        [SerializeField]
        private Transform _head;

        [SerializeField]
        private Transform[] _arms;

        [SerializeField, Tooltip("At work: the arms belong to it and the head stays down")]
        private bool _isBusy;

        private const float LookDistance = 6f;
        private const float LookLimit = 1.1f;

        private float _phase;
        private float _yaw;
        private float _lean;

        private void Awake()
        {
            _phase = transform.position.x * 1.7f - transform.position.z;
        }

        private void Update()
        {
            float time = _life.Clock;
            _body.localScale = new Vector3(1f, 1f + 0.008f * Mathf.Sin(time * 1.5f + _phase), 1f);
            _body.localRotation = HubLifeComponent.Turn(_lean, 0.05f * Mathf.Sin(time * 0.31f + _phase), 0.02f * Mathf.Sin(time * 0.5f + _phase));
            _yaw = Mathf.Lerp(_yaw, GetLook(time), 1f - Mathf.Exp(-3.6f * Time.deltaTime));
            _head.localRotation = HubLifeComponent.Turn(_isBusy ? 0.3f : 0f, _yaw, 0f);

            if (_isBusy)
                return;

            for (int i = 0; i < _arms.Length; i++)
                _arms[i].localRotation = HubLifeComponent.Turn(-0.12f + 0.05f * Mathf.Sin(time * 0.7f + _phase + i), 0f, 0f);
        }

        /// Bow of the body over the work, radians.
        public void SetLean(float lean)
        {
            _lean = lean;
        }

        private float GetLook(float time)
        {
            float nearest = LookDistance * LookDistance;
            float look = 0.35f * Mathf.Sin(time * 0.23f + _phase) * HubLifeComponent.Smooth(-0.2f, 0.5f, Mathf.Sin(time * 0.17f + _phase));

            if (_isBusy)
                return look;

            foreach (FighterComponent fighter in FighterComponent.All)
            {
                Vector3 offset = transform.InverseTransformPoint(fighter.transform.position);

                if (offset.sqrMagnitude > nearest)
                    continue;

                nearest = offset.sqrMagnitude;
                // The face of a figure looks along -z.
                look = Mathf.Clamp(Mathf.Atan2(offset.x, -offset.z), -LookLimit, LookLimit);
            }

            return look;
        }
    }
}
