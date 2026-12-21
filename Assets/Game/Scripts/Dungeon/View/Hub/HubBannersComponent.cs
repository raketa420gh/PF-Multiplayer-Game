using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Banners in the draught of the Shaft: a few cloths wave, every banner on the walls shows one of them.
    public sealed class HubBannersComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField, Tooltip("The hanging cloth at rest, its top edge at zero")]
        private Mesh _cloth;

        [SerializeField]
        private MeshFilter[] _banners;

        [SerializeField, Tooltip("Which cloth each banner shows")]
        private int[] _phases;

        private const int Cloths = 3;

        private readonly Mesh[] _meshes = new Mesh[Cloths];
        private Vector3[] _rest;
        private Vector3[] _vertices;

        private void Awake()
        {
            _rest = _cloth.vertices;
            _vertices = new Vector3[_rest.Length];
            float height = _cloth.bounds.size.y;

            for (int i = 0; i < Cloths; i++)
            {
                _meshes[i] = Instantiate(_cloth);
                _meshes[i].MarkDynamic();
                _meshes[i].bounds = new Bounds(_cloth.bounds.center, new Vector3(_cloth.bounds.size.x, height, height));
            }

            for (int i = 0; i < _banners.Length; i++)
                _banners[i].sharedMesh = _meshes[_phases[i]];
        }

        private void Update()
        {
            for (int i = 0; i < Cloths; i++)
                Wave(_meshes[i], i);
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes)
                Destroy(mesh);
        }

        private void Wave(Mesh mesh, int phase)
        {
            float time = _life.Clock;
            float lift = (0.12f + _life.Sway * 4f) * (0.5f + 0.5f * Mathf.Sin(time * 0.37f + phase * 2.1f));

            for (int i = 0; i < _rest.Length; i++)
            {
                Vector3 vertex = _rest[i];
                float share = -vertex.y / 4f;
                float wave = 0.1f * Mathf.Sin(time * 0.9f + vertex.y * 1.4f + phase * 2f + vertex.x) + 0.05f * Mathf.Sin(time * 2.1f + vertex.x * 4f + phase);
                vertex.z = -share * (wave + lift);
                _vertices[i] = vertex;
            }

            mesh.SetVertices(_vertices, 0, _vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            mesh.RecalculateNormals(UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }
    }
}
