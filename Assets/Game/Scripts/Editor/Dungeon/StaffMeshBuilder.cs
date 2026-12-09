using System.Collections.Generic;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The magic staff's mesh, put together of two Tripo models (Assets/Game/Models/Weapons/Staff): the head with a length of
    /// its gnarled shaft, and the grip, a leather wrap between two iron bands. Both are scaled so that the shaft is one
    /// thickness. The grip's bare wood beyond the bands is cut off (another generation, its wood does not match the head's);
    /// the wrap sits under the fist and the head's shaft comes out of its upper band. The models have no lower part: below
    /// the wrap the head's own shaft is repeated down to the butt in pairs of lengths, each pair mirrored at its middle, so
    /// the lengths meet without a seam and carry the head's wood; the pairs are of unequal length, so the knots do not come
    /// at one step. Built in the models' frame (+Y the length), then turned into the weapon's (+Z the head, the fist at the
    /// origin).
    internal static class StaffMeshBuilder
    {
        private const string Folder = "Assets/Game/Models/Weapons/Staff";
        private const float HeadScale = 0.45f;
        /// The butt and the top of the wrap along the staff, metres from the fist.
        private const float Butt = -1.2f;
        private const float WrapTop = 0.06f;
        /// Head model: the knot-free ring of the shaft the wrap ends at and the mean radius of the shaft.
        private const float HeadCut = 0.2f;
        private const float ShaftRadius = 0.036f;
        /// Grip model: the outer edges of the iron bands, the radius of the bare wood beyond them.
        private const float GripFrom = 0.162f;
        private const float GripTo = 0.848f;
        private const float GripWood = 0.056f;
        /// How deep the shaft goes into the wrap past its ends.
        private const float Inset = 0.008f;
        private const int CapSides = 16;

        /// Head model: where the pairs of the shaft below the wrap are mirrored, from the wrap down; each pair runs from the
        /// shaft's lower end to the cut and back. All but the first cut lie between the knots.
        private static readonly float[] s_shaftCuts = { 0.41f, 0.115f, 0.355f, 0.21f, 0.12f };

        private struct Corner
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector4 Tangent;
            public Vector2 Uv;

            public static Corner Lerp(Corner a, Corner b, float t)
            {
                return new Corner
                {
                    Position = Vector3.Lerp(a.Position, b.Position, t), Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized,
                    Tangent = Vector4.Lerp(a.Tangent, b.Tangent, t), Uv = Vector2.Lerp(a.Uv, b.Uv, t)
                };
            }
        }

        public static Mesh Build(string assetName, out Material[] materials)
        {
            float gripScale = HeadScale * ShaftRadius / GripWood;
            float wrapBottom = WrapTop - (GripTo - GripFrom) * gripScale;
            List<Corner> head = Read("StaffHead", HeadScale);
            List<Corner> wood = new(head);
            Move(wood, WrapTop - HeadCut * HeadScale);
            Clip(wood, WrapTop - Inset, 1f);

            // The pairs of the shaft below the wrap, the first one starting inside it.
            float top = Butt;

            foreach (float cut in s_shaftCuts)
                top += cut * HeadScale * 2f;

            for (int i = 0; i < s_shaftCuts.Length; i++)
            {
                float half = s_shaftCuts[i] * HeadScale;
                List<Corner> lower = new(head);
                Clip(lower, half, -1f);
                List<Corner> upper = new(lower);
                Mirror(upper, top);
                Move(lower, top - half * 2f);

                if (i == 0)
                    Clip(upper, wrapBottom + Inset, -1f);

                wood.AddRange(upper);
                wood.AddRange(lower);
                top -= half * 2f;
            }

            List<Corner> grip = Read("StaffGrip", gripScale);
            Clip(grip, GripFrom * gripScale, 1f);
            Clip(grip, GripTo * gripScale, -1f);
            Corner rim = grip[0];

            foreach (Corner corner in grip)
            {
                if (corner.Position.y < rim.Position.y)
                    rim = corner;
            }

            // The bands' holes are shut: the shaft is not round and would leave slits.
            Cap(grip, GripFrom * gripScale + 0.002f, -1f, GripWood * gripScale, rim.Uv);
            Cap(grip, GripTo * gripScale - 0.002f, 1f, GripWood * gripScale, rim.Uv);
            Move(grip, wrapBottom - GripFrom * gripScale);
            materials = new[] { AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/StaffHead.mat"), AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/StaffGrip.mat") };

            return Bake(assetName, wood, grip);
        }

        /// A model's triangles in its imported frame, scaled.
        private static List<Corner> Read(string model, float scale)
        {
            MeshFilter filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{model}.fbx").GetComponentInChildren<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 matrix = filter.transform.localToWorldMatrix;
            Quaternion turn = filter.transform.rotation;
            Vector3[] positions = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] uvs = mesh.uv;
            List<Corner> corners = new();

            foreach (int index in mesh.triangles)
            {
                Vector3 tangent = turn * tangents[index];
                corners.Add(new Corner
                {
                    Position = matrix.MultiplyPoint3x4(positions[index]) * scale, Normal = turn * normals[index],
                    Tangent = new Vector4(tangent.x, tangent.y, tangent.z, tangents[index].w), Uv = uvs[index]
                });
            }

            return corners;
        }

        private static void Move(List<Corner> corners, float y)
        {
            for (int i = 0; i < corners.Count; i++)
            {
                Corner corner = corners[i];
                corner.Position.y += y;
                corners[i] = corner;
            }
        }

        /// Turned upside down about its own y = 0, which is put at the given height.
        private static void Mirror(List<Corner> corners, float y)
        {
            for (int i = 0; i < corners.Count; i++)
            {
                Corner corner = corners[i];
                corner.Position.y = y - corner.Position.y;
                corner.Normal.y = -corner.Normal.y;
                corner.Tangent = new Vector4(corner.Tangent.x, -corner.Tangent.y, corner.Tangent.z, -corner.Tangent.w);
                corners[i] = corner;
            }

            for (int i = 0; i < corners.Count; i += 3)
                (corners[i + 1], corners[i + 2]) = (corners[i + 2], corners[i + 1]);
        }

        /// Keeps what lies above the height (side 1) or below it (side -1), cutting the triangles across it.
        private static void Clip(List<Corner> corners, float y, float side)
        {
            List<Corner> result = new();
            Corner[] polygon = new Corner[4];

            for (int i = 0; i < corners.Count; i += 3)
            {
                int count = 0;

                for (int j = 0; j < 3; j++)
                {
                    Corner a = corners[i + j];
                    Corner b = corners[i + (j + 1) % 3];
                    float da = side * (a.Position.y - y);
                    float db = side * (b.Position.y - y);

                    if (da >= 0f)
                        polygon[count++] = a;

                    if (da >= 0f != db >= 0f)
                        polygon[count++] = Corner.Lerp(a, b, da / (da - db));
                }

                for (int j = 2; j < count; j++)
                {
                    result.Add(polygon[0]);
                    result.Add(polygon[j - 1]);
                    result.Add(polygon[j]);
                }
            }

            corners.Clear();
            corners.AddRange(result);
        }

        private static void Cap(List<Corner> corners, float y, float side, float radius, Vector2 uv)
        {
            Corner At(int index)
            {
                float angle = index * Mathf.PI * 2f / CapSides * side;

                return new Corner { Position = new Vector3(Mathf.Cos(angle) * radius, y, -Mathf.Sin(angle) * radius), Normal = Vector3.up * side, Tangent = new Vector4(1f, 0f, 0f, 1f), Uv = uv };
            }

            for (int i = 1; i < CapSides - 1; i++)
            {
                corners.Add(At(0));
                corners.Add(At(i));
                corners.Add(At(i + 1));
            }
        }

        private static Mesh Bake(string assetName, params List<Corner>[] parts)
        {
            Quaternion turn = BattleWeaponPrefabBuilder.TripoRod;
            List<Vector3> positions = new();
            List<Vector3> normals = new();
            List<Vector4> tangents = new();
            List<Vector2> uvs = new();
            List<int>[] indices = new List<int>[parts.Length];

            for (int part = 0; part < parts.Length; part++)
            {
                Dictionary<(Vector3, Vector3, Vector2), int> welded = new();
                indices[part] = new List<int>();

                foreach (Corner corner in parts[part])
                {
                    (Vector3, Vector3, Vector2) key = (corner.Position, corner.Normal, corner.Uv);

                    if (!welded.TryGetValue(key, out int index))
                    {
                        Vector3 tangent = turn * corner.Tangent;
                        index = positions.Count;
                        welded[key] = index;
                        positions.Add(turn * corner.Position);
                        normals.Add(turn * corner.Normal);
                        tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, corner.Tangent.w));
                        uvs.Add(corner.Uv);
                    }

                    indices[part].Add(index);
                }
            }

            BattleEditorUtility.EnsureFolder(WeaponMesh.Folder);
            string path = $"{WeaponMesh.Folder}/{assetName}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;

            if (isNew)
                mesh = new Mesh { name = assetName };
            else
                mesh.Clear();

            mesh.indexFormat = positions.Count > ushort.MaxValue ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = parts.Length;

            for (int i = 0; i < parts.Length; i++)
                mesh.SetTriangles(indices[i], i);

            mesh.RecalculateBounds();

            if (isNew)
                AssetDatabase.CreateAsset(mesh, path);
            else
                EditorUtility.SetDirty(mesh);

            return mesh;
        }
    }
}
