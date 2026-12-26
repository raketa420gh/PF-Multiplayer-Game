using System.Collections.Generic;
using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Fresh Trail of the huntsman, seen only by him: the footprints foes left on the floor glow within the effect's range, the
    /// fresh ones brighter. Every client keeps the prints of all bodies, so the trail is older than the skill's use.
    public sealed class TrackingViewComponent : MonoBehaviour
    {
        private const float PrintLifetime = 15f;
        /// A step leaves its print this far to the side of the body's middle, this high over the floor.
        private const float FootOffset = 0.1f;
        private const float FloorGap = 0.01f;
        private const float FloorProbe = 0.6f;
        private const int WorldMask = 1;
        private const int SoleSegments = 12;

        [SerializeField]
        private AdventurerComponent _adventurer;

        [SerializeField]
        private Material _material;

        private struct Print
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Time;
            /// Party of the one who left it, NoTeam for a monster.
            public int Team;
        }

        private static readonly int s_color = Shader.PropertyToID("_Color");
        /// Oldest first.
        private static readonly Queue<Print> s_prints = new();
        private static Mesh s_sole;
        private MaterialPropertyBlock _block;
        private NetworkObject _object;

        private void Awake()
        {
            _object = GetComponent<NetworkObject>();
            _block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_material == null || _object == null || !_object.IsValid || !_object.HasInputAuthority)
                return;

            float range = _adventurer.Effects.GetMagnitude(StatusEffectKind.Tracking);

            if (range <= 0f)
                return;

            s_sole = s_sole != null ? s_sole : BuildSole();
            RenderParams parameters = new RenderParams(_material) { matProps = _block };
            Color color = _material.GetColor(s_color);

            foreach (Print print in s_prints)
            {
                float freshness = 1f - (Time.time - print.Time) / PrintLifetime;

                if (freshness <= 0f || print.Team == _adventurer.Team || (print.Position - transform.position).sqrMagnitude > range * range)
                    continue;

                _block.SetColor(s_color, new Color(color.r, color.g, color.b, color.a * freshness));
                Graphics.RenderMesh(parameters, s_sole, 0, Matrix4x4.TRS(print.Position, print.Rotation, Vector3.one));
            }
        }

        /// A step of any body, told by its footsteps.
        public static void LeavePrint(FighterComponent fighter, bool isLeft)
        {
            while (s_prints.Count > 0 && (Time.time - s_prints.Peek().Time > PrintLifetime || s_prints.Peek().Time > Time.time))
                s_prints.Dequeue();

            Transform body = fighter.transform;
            Vector3 foot = body.position + body.right * (isLeft ? -FootOffset : FootOffset);

            if (!Physics.Raycast(foot + Vector3.up * FloorProbe * 0.5f, Vector3.down, out RaycastHit hit, FloorProbe, WorldMask, QueryTriggerInteraction.Ignore))
                return;

            s_prints.Enqueue(new Print
            {
                Position = hit.point + hit.normal * FloorGap,
                Rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(body.forward, hit.normal), hit.normal),
                Time = Time.time,
                Team = fighter.TryGetComponent(out AdventurerComponent adventurer) ? adventurer.Team : AdventurerComponent.NoTeam
            });
        }

        /// The ball of the foot and the heel: two ovals lying in the floor plane.
        private static Mesh BuildSole()
        {
            List<Vector3> vertices = new();
            List<int> triangles = new();
            AddOval(new Vector3(0f, 0f, 0.05f), 0.048f, 0.09f);
            AddOval(new Vector3(0f, 0f, -0.1f), 0.036f, 0.045f);
            Mesh mesh = new Mesh { name = "Footprint" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);

            return mesh;

            void AddOval(Vector3 center, float width, float length)
            {
                int first = vertices.Count;
                vertices.Add(center);

                for (int i = 0; i < SoleSegments; i++)
                {
                    float angle = i * 2f * Mathf.PI / SoleSegments;
                    vertices.Add(center + new Vector3(Mathf.Sin(angle) * width, 0f, Mathf.Cos(angle) * length));
                    triangles.AddRange(new[] { first, first + 1 + i, first + 1 + (i + 1) % SoleSegments });
                }
            }
        }
    }
}
