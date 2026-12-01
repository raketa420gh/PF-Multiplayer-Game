using System.Collections.Generic;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Scripts.Editor.Dungeon
{
    /// Daylight through a crack in a vault (mockup `shaft` + `crack`): the kit's spot aimed at the mockup's point, a glowing column of
    /// crossed planes along it and the sky glowing under the cap of the crack's well.
    internal static partial class CatacombRoomBuilder
    {
        private const string BeamMaterial = DungeonPropBuilder.MaterialsFolder + "/CatacombShaftBeam.mat";
        private const int BeamPlanes = 4;
        private const int BeamColumns = 7;
        private const int BeamRows = 10;
        private const float BeamTop = 2.2f;
        private const float BeamLength = 1.4f;
        /// Widening of the column per metre: about the crack seen from below, not the whole cone of the spot.
        private const float BeamSpread = 0.35f;
        private const float BeamAlpha = 0.35f;
        private const float SkyGlow = 2.5f;

        private static void AimShaft(Transform root, Light light, HallItem item)
        {
            Vector3 target = new Vector3(item.at[0], item.at[1], item.at[2]);
            Vector3 axis = (target - item.Position).normalized;
            light.transform.rotation = root.rotation * Quaternion.LookRotation(axis);
            light.spotAngle = item.a;
            light.innerSpotAngle = item.a * 0.7f;
            light.shadows = LightShadows.Soft;

            float length = Vector3.Distance(item.Position, target) * BeamLength;
            float bottom = BeamTop + length * BeamSpread;
            GameObject beam = DungeonPropBuilder.MeshObject("Shaft Beam", root, BeamMesh(root.name, length, bottom, light.color), Beam(), item.Position, default, false, false);
            beam.transform.localRotation = Quaternion.FromToRotation(Vector3.down, axis);
            beam.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// The sky seen through the crack: an unlit-bright plate facing down under the cap of the well.
        private static void BuildSky(Transform root, HallItem item)
        {
            Material sky = DungeonPropBuilder.Emissive("CatacombSky", new Color(0.82f, 0.88f, 1f), SkyGlow);
            Mesh plate = new DungeonMeshBuilder(1f).Quad(Vector3.zero, Vector3.down, Vector3.right * item.Size.x * 0.5f, Vector3.forward * item.Size.z * 0.5f)
                .Save($"CatacombSky_{item.Size.x:0.##}x{item.Size.z:0.##}".Replace(',', '.'));
            DungeonPropBuilder.MeshObject("Sky", root, plate, sky, item.Position, default, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// Crossed planes hanging down the local −Y: bright along the middle and under the crack, fading out to the sides and the far end.
        private static Mesh BeamMesh(string room, float length, float bottom, Color color)
        {
            List<Vector3> vertices = new();
            List<Color> colors = new();
            List<int> triangles = new();

            for (int k = 0; k < BeamPlanes; k++)
            {
                Vector3 side = Quaternion.Euler(0f, k * 180f / BeamPlanes, 0f) * Vector3.right;
                int start = vertices.Count;

                for (int row = 0; row < BeamRows; row++)
                {
                    float v = row / (BeamRows - 1f);

                    for (int column = 0; column < BeamColumns; column++)
                    {
                        float u = column / (BeamColumns - 1f) * 2f - 1f;
                        vertices.Add(side * u * Mathf.Lerp(BeamTop, bottom, v) * 0.5f + Vector3.down * v * length);
                        Color tint = color;
                        tint.a = BeamAlpha * Mathf.Exp(-u * u * 3f) * Mathf.Min(1f, v / 0.08f) * Mathf.Pow(1f - v, 1.6f);
                        colors.Add(tint);
                    }
                }

                for (int row = 0; row < BeamRows - 1; row++)
                {
                    for (int column = 0; column < BeamColumns - 1; column++)
                    {
                        int a = start + row * BeamColumns + column;
                        triangles.AddRange(new[] { a, a + BeamColumns, a + 1, a + 1, a + BeamColumns, a + BeamColumns + 1 });
                    }
                }
            }

            BattleEditorUtility.EnsureFolder(DungeonMeshBuilder.Folder);
            string path = $"{DungeonMeshBuilder.Folder}/CatacombShaftBeam_{room}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.name = $"CatacombShaftBeam_{room}";
            EditorUtility.SetDirty(mesh);

            return mesh;
        }

        /// Additive, two-sided, tinted and faded by the vertex colours.
        private static Material Beam()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(BeamMaterial);

            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, BeamMaterial);
            }

            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);

            return material;
        }
    }
}
