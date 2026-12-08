using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The fallen one waiting for an altar of resurrection watches a living ally from behind; without one the camera stays
    /// where the death cam left it, over the body.
    public sealed class SpectatorCameraView : MonoBehaviour
    {
        private const int LevelMask = 1;

        [SerializeField]
        private DungeonContext _context;

        [SerializeField]
        private float _distance = 3f;

        [SerializeField]
        private float _height = 1.7f;

        [SerializeField]
        private float _pitch = 12f;

        private void LateUpdate()
        {
            PlayerSessionComponent session = _context.LocalSession;

            if (session == null || session.Object == null || !session.Object.IsValid || session.State != SessionState.Dead || CorpseComponent.IsDeathCamActive)
                return;

            AdventurerComponent ally = session.FindLivingAlly();

            if (ally == null)
                return;

            Vector3 pivot = ally.transform.position + Vector3.up * _height;
            Quaternion rotation = Quaternion.Euler(_pitch, ally.transform.eulerAngles.y, 0f);
            Vector3 back = rotation * Vector3.back;
            float distance = Physics.SphereCast(pivot, 0.2f, back, out RaycastHit hit, _distance, LevelMask, QueryTriggerInteraction.Ignore) ? hit.distance : _distance;
            _context.Battle.Camera.transform.SetPositionAndRotation(pivot + back * distance, rotation);
        }
    }
}
