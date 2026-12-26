using System;
using System.Linq;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Dressing of one face of a doorway between modules. The surround fits any room; its columns with the cornice come in several
    /// heights, tallest first: the first the room leaves space for stands, none where furniture, a lamp or a low ceiling is in the way.
    /// The same on every peer: only the generated layout is asked.
    public sealed class DoorwayPortalComponent : MonoBehaviour
    {
        [SerializeField, Tooltip("Columns with their cornice, tallest first; their box colliders are the space they need")]
        private GameObject[] _orders = Array.Empty<GameObject>();

        /// Steps and walkways up to this high may run into the plinths.
        private const float FloorSlack = 0.3f;
        private const float Skin = 0.03f;
        private const float LampReach = 0.15f;
        /// A body must still pass in front of a column: furniture nearer than this would make it a dead end.
        private const float Passage = 1.1f;
        private const float BodyHeight = 2f;

        public void SetOrders(GameObject[] orders)
        {
            _orders = orders;
        }

        /// Fits every portal under the site to what stands on it (isAlone: to everything in the scene).
        public static void FitAll(Transform site, bool isAlone = false)
        {
            DoorwayPortalComponent[] portals = site.GetComponentsInChildren<DoorwayPortalComponent>();
            Vector3[] lamps = site.GetComponentsInChildren<Light>(true).Select(lamp => lamp.transform.position).ToArray();

            foreach (GameObject order in portals.SelectMany(portal => portal._orders))
                order.SetActive(false);

            Physics.SyncTransforms();

            foreach (DoorwayPortalComponent portal in portals)
            {
                GameObject fitting = portal._orders.FirstOrDefault(order => order.GetComponentsInChildren<BoxCollider>(true).All(box => IsClear(box, isAlone ? null : site, lamps)));

                if (fitting != null)
                    fitting.SetActive(true);
            }
        }

        private static bool IsClear(BoxCollider box, Transform site, Vector3[] lamps)
        {
            Transform place = box.transform;
            float floor = place.GetComponentInParent<DoorwayPortalComponent>(true).transform.position.y;
            float middle = place.position.y + box.center.y;
            float bottom = Mathf.Max(middle - box.size.y * 0.5f + Skin, floor + FloorSlack);
            float top = middle + box.size.y * 0.5f - Skin;
            Vector3 center = place.TransformPoint(box.center);
            center.y = (bottom + top) * 0.5f;
            Vector3 half = new Vector3(box.size.x * 0.5f - Skin, (top - bottom) * 0.5f, box.size.z * 0.5f - Skin);

            foreach (Vector3 lamp in lamps)
            {
                Vector3 local = Quaternion.Inverse(place.rotation) * (lamp - center);

                if (Mathf.Abs(local.x) < half.x + LampReach && Mathf.Abs(local.y) < half.y && Mathf.Abs(local.z) < half.z + LampReach)
                    return false;
            }

            if (IsTaken(center, half, place, site))
                return false;

            // Only columns stand on the floor, the cornice is over the heads.
            if (middle - box.size.y * 0.5f > floor + FloorSlack)
                return true;

            Vector3 front = center + place.forward * (half.z + Passage * 0.5f);
            front.y = floor + (FloorSlack + BodyHeight) * 0.5f;

            return !IsTaken(front, new Vector3(half.x, (BodyHeight - FloorSlack) * 0.5f, Passage * 0.5f), place, site);
        }

        private static bool IsTaken(Vector3 center, Vector3 half, Transform place, Transform site)
        {
            return Physics.OverlapBox(center, half, place.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore).Any(hit => site == null || hit.transform.IsChildOf(site));
        }
    }
}
