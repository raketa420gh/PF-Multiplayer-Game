using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// The male body of Character.prefab for fitting clothes in Blender: the body renderers baked as the prefab stands, the
    /// skeleton and the weights, as Docs/ArtSource/Blender/body.json (read by Tools/ClothesFit/lib.py). Outfits, hair and beards
    /// are left out. Runs in batch mode too: -executeMethod Game.Scripts.Editor.Battle.BodyBlenderExport.Run.
    public static class BodyBlenderExport
    {
        private const string OutputPath = "Docs/ArtSource/Blender/body.json";
        private static readonly string[] s_skipped = { "Peasant", "Ranger", "PlateHarness", "Pauper", "Rawhide", "Bast", "Chin_", "Mustache", "Short_", "Soul_", "Stubble" };

        [MenuItem("Tools/Game/Art/Export Body For Blender")]
        public static void Run()
        {
            GameObject instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform[] all = instance.GetComponentsInChildren<Transform>(true);
            Dictionary<Transform, int> index = new();
            StringBuilder json = new StringBuilder("{\"transforms\":[");

            for (int i = 0; i < all.Length; i++)
            {
                index[all[i]] = i;
                json.Append(i > 0 ? "," : "").Append("{\"name\":\"").Append(all[i].name).Append("\",\"parent\":")
                    .Append(all[i].parent != null && index.TryGetValue(all[i].parent, out int parent) ? parent : -1).Append(",\"p\":[");
                Append(json, all[i].position).Append("]}");
            }

            json.Append("],\"meshes\":[");
            bool first = true;

            foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string name = renderer.name;

                if (renderer.sharedMesh == null || !name.StartsWith("Male_") || Array.Exists(s_skipped, name.Contains))
                    continue;

                Mesh source = renderer.sharedMesh;
                Mesh baked = new Mesh();
                renderer.BakeMesh(baked, true);
                Matrix4x4 toWorld = renderer.transform.localToWorldMatrix;
                Vector3[] vertices = baked.vertices;
                Vector2[] uv = source.uv;
                BoneWeight[] weights = source.boneWeights;
                Transform[] bones = renderer.bones;
                json.Append(first ? "" : ",").Append("{\"name\":\"").Append(name).Append("\",\"v\":[");
                first = false;

                for (int i = 0; i < vertices.Length; i++)
                    Append(json.Append(i > 0 ? "," : ""), toWorld.MultiplyPoint3x4(vertices[i]));

                json.Append("],\"uv\":[");

                for (int i = 0; i < uv.Length; i++)
                    json.Append(i > 0 ? "," : "").Append(F(uv[i].x)).Append(',').Append(F(uv[i].y));

                json.Append("],\"w\":[");

                for (int i = 0; i < weights.Length; i++)
                {
                    BoneWeight w = weights[i];
                    json.Append(i > 0 ? "," : "").Append(index[bones[w.boneIndex0]]).Append(',').Append(F(w.weight0)).Append(',').Append(index[bones[w.boneIndex1]]).Append(',')
                        .Append(F(w.weight1)).Append(',').Append(index[bones[w.boneIndex2]]).Append(',').Append(F(w.weight2)).Append(',').Append(index[bones[w.boneIndex3]])
                        .Append(',').Append(F(w.weight3));
                }

                json.Append("],\"subs\":[");
                Material[] materials = renderer.sharedMaterials;

                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    Material material = sub < materials.Length ? materials[sub] : null;
                    Texture texture = material != null && material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                    Color color = material != null && material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                    json.Append(sub > 0 ? "," : "").Append("{\"material\":\"").Append(material != null ? material.name : "").Append("\",\"texture\":\"")
                        .Append(texture != null ? AssetDatabase.GetAssetPath(texture) : "").Append("\",\"color\":[").Append(F(color.r)).Append(',').Append(F(color.g)).Append(',')
                        .Append(F(color.b)).Append("],\"t\":[").Append(string.Join(",", source.GetTriangles(sub))).Append("]}");
                }

                json.Append("]}");
                Object.DestroyImmediate(baked);
            }

            json.Append("]}");
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllText(OutputPath, json.ToString());
            Object.DestroyImmediate(instance);
            Debug.Log($"Body for Blender: {OutputPath}");
        }

        private static StringBuilder Append(StringBuilder json, Vector3 value)
        {
            return json.Append(F(value.x)).Append(',').Append(F(value.y)).Append(',').Append(F(value.z));
        }

        private static string F(float value)
        {
            return value.ToString("0.#####", CultureInfo.InvariantCulture);
        }
    }
}
