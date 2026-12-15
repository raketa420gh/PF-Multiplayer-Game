using System.Collections.Generic;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The merchant's signboard: the front planks of the Tripo sign crate cut off as a board. Its back is the front mirrored,
    /// its edges are strips along the cut; it stands on y = 0 with its back on z = 0, face to +Z.
    internal static class MerchantSignBuilder
    {
        public const string MeshPath = Folder + "/MerchantSign.asset";
        public const string MaterialPath = "Assets/Game/Models/Environment/Signs/SignCrate/SignCrate.mat";

        private const string Folder = "Assets/Game/Models/Environment/Signs/MerchantSign";
        private const string CratePath = "Assets/Game/Models/Environment/Signs/SignCrate/SignCrate.fbx";
        /// Depth of the front planks with their iron bands, from the crate's front; the board keeps this share of it.
        private const float FrontDepth = 0.05f;
        private const float Flatten = 0.45f;
        private const float BackGap = 0.012f;

        [MenuItem("Tools/Game/Art/Build Merchant Sign")]
        public static Mesh Build()
        {
            Mesh crate = AssetDatabase.LoadAssetAtPath<GameObject>(CratePath).GetComponentInChildren<MeshFilter>().sharedMesh;
            Vector3[] vertices = crate.vertices;
            Vector3[] normals = crate.normals;
            Vector2[] uvs = crate.uv;
            int[] triangles = crate.triangles;
            float front = float.MinValue;

            foreach (Vector3 vertex in vertices)
                front = Mathf.Max(front, vertex.z);

            List<int> face = new();

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];

                if (Vector3.Cross(b - a, c - a).normalized.z > 0.2f && front - (a.z + b.z + c.z) / 3f < FrontDepth)
                    face.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
            }

            // The board's back sits just behind its deepest front point.
            float back = front - FrontDepth * Flatten - BackGap;
            List<Vector3> positions = new();
            List<Vector3> normalList = new();
            List<Vector2> uvList = new();
            List<int> indices = new();
            Dictionary<int, int> frontIndex = new(), backIndex = new();

            Vector3 Front(int i) => new(vertices[i].x, vertices[i].y, back + BackGap + (vertices[i].z - front + FrontDepth) * Flatten);
            Vector3 Back(int i) => new(vertices[i].x, vertices[i].y, back);

            int Add(Dictionary<int, int> map, int i, bool isBack)
            {
                if (map.TryGetValue(i, out int index))
                    return index;

                map[i] = positions.Count;
                positions.Add(isBack ? Back(i) : Front(i));
                normalList.Add(isBack ? Vector3.back : normals[i]);
                uvList.Add(uvs[i]);

                return positions.Count - 1;
            }

            for (int i = 0; i < face.Count; i += 3)
            {
                indices.AddRange(new[] { Add(frontIndex, face[i], false), Add(frontIndex, face[i + 1], false), Add(frontIndex, face[i + 2], false) });
                indices.AddRange(new[] { Add(backIndex, face[i], true), Add(backIndex, face[i + 2], true), Add(backIndex, face[i + 1], true) });
            }

            // Edges of the cut, found by position (Tripo splits vertices along UV seams): each gets a strip from front to back.
            Dictionary<(Vector3Int, Vector3Int), (int a, int b)> edges = new();
            Vector3Int Key(int i) => Vector3Int.RoundToInt(vertices[i] * 10000f);

            for (int i = 0; i < face.Count; i += 3)
            {
                for (int e = 0; e < 3; e++)
                {
                    int a = face[i + e], b = face[i + (e + 1) % 3];

                    if (!edges.Remove((Key(b), Key(a))))
                        edges[(Key(a), Key(b))] = (a, b);
                }
            }

            foreach ((int a, int b) in edges.Values)
            {
                Vector3 fa = Front(a), fb = Front(b), ba = Back(a), bb = Back(b);
                Vector3 normal = Vector3.Cross(fa - fb, ba - fb).normalized;
                int start = positions.Count;
                positions.AddRange(new[] { fb, fa, ba, bb });
                normalList.AddRange(new[] { normal, normal, normal, normal });
                uvList.AddRange(new[] { uvs[b], uvs[a], uvs[a], uvs[b] });
                indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            // Stand it on y = 0, centred in x, back on z = 0.
            float bottom = float.MaxValue, left = float.MaxValue, right = float.MinValue;

            foreach (Vector3 position in positions)
            {
                bottom = Mathf.Min(bottom, position.y);
                left = Mathf.Min(left, position.x);
                right = Mathf.Max(right, position.x);
            }

            Vector3 shift = new(-(left + right) * 0.5f, -bottom, -back);

            for (int i = 0; i < positions.Count; i++)
                positions[i] += shift;

            BattleEditorUtility.EnsureFolder(Folder);
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);

            if (mesh == null)
            {
                mesh = new Mesh { name = "MerchantSign" };
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }

            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetNormals(normalList);
            mesh.SetUVs(0, uvList);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();

            return mesh;
        }
    }
}
