using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A wheel or a shaft of the hub's mechanism: turns evenly about its own axis.
    public sealed class HubSpinComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField, Tooltip("Radians a second about each axis, as in the mockup")]
        private Vector3 _speed;

        private void Update()
        {
            Vector3 angle = _speed * _life.Clock;
            transform.localRotation = HubLifeComponent.Turn(angle.x, angle.y, angle.z);
        }
    }
}
