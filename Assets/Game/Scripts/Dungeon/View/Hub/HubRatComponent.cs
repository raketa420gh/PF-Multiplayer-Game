using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A rat along a wall: runs a stretch, freezes, runs on and comes back.
    public sealed class HubRatComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private Vector3 _from;

        [SerializeField]
        private Vector3 _to;

        [SerializeField]
        private float _phase;

        private const float Round = 17f;

        private void Update()
        {
            float time = (_life.Clock + _phase) % Round;
            bool isAway = time < Round * 0.5f;
            float share = isAway ? Leg(2f, 3.6f) * 0.55f + Leg(5f, 6.2f) * 0.45f : 1f - Leg(10f, 11.4f) * 0.4f - Leg(14f, 15.6f) * 0.6f;
            Vector3 way = isAway ? _to - _from : _from - _to;
            Vector3 hop = Vector3.up * (0.008f * Mathf.Abs(Mathf.Sin(_life.Clock * 40f)));
            // The snout of the model points along -z.
            transform.SetLocalPositionAndRotation(Vector3.Lerp(_from, _to, share) + hop, Quaternion.LookRotation(-way));

            float Leg(float start, float end)
            {
                return HubLifeComponent.Smooth(start, end, time);
            }
        }
    }
}
