using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Something that hangs or breathes about its pivot: chandeliers, chains, the censer, the lid of the bellows.
    public sealed class HubSwayComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField, Tooltip("Middle of the swing, radians")]
        private Vector3 _rest;

        [SerializeField, Tooltip("Swing of its own, radians")]
        private Vector3 _amplitude;

        [SerializeField, Tooltip("Share of the hub's sway added to the swing")]
        private Vector3 _share;

        [SerializeField, Tooltip("Radians a second")]
        private Vector3 _frequency;

        [SerializeField]
        private Vector3 _phase;

        private void Update()
        {
            Vector3 angle = default;

            for (int axis = 0; axis < 3; axis++)
                angle[axis] = _rest[axis] + (_amplitude[axis] + _share[axis] * _life.Sway) * Mathf.Sin(_life.Clock * _frequency[axis] + _phase[axis]);

            transform.localRotation = HubLifeComponent.Turn(angle.x, angle.y, angle.z);
        }
    }
}
