using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The Great Scales: the beam rocks, the pans stay level under it.
    public sealed class HubScalesComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private Transform[] _pans;

        private void Update()
        {
            float time = _life.Clock;
            float tilt = 0.05f * Mathf.Sin(time * 0.8f) + 0.03f * Mathf.Sin(time * 0.37f) + _life.Sway * Mathf.Sin(time * 3f);
            transform.localRotation = HubLifeComponent.Turn(0f, 0f, tilt);

            foreach (Transform pan in _pans)
                pan.localRotation = HubLifeComponent.Turn(0.03f * Mathf.Sin(time * 1.4f + pan.localPosition.x), 0f, -tilt);
        }
    }
}
