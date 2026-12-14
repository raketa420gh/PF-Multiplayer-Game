using System;
using Game.Scripts.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// Pauper set: four Tripo garments fitted on the male body and skinned in Blender (Docs/ArtSource/Blender/PauperSet.blend, exported by
    /// Tools/ClothesFit/export_fbx.py). The file carries the game skeleton under the game's bone names in its rest pose; each mesh is
    /// taken as it stands there and bound to the character's own bones. The player's braies (Docs/ArtSource/Blender/PlayerBraies.blend) come
    /// the same way: the male body's underwear, shown by CharacterModelComponent while the thighs are bare.
    internal static partial class BattleCharacterBuilder
    {
        public const string PauperOutfit = "Pauper";

        private const string PauperFolder = PacksFolder + "/Armor/" + PauperOutfit;
        private const string PauperModelPath = PauperFolder + "/PauperSet.fbx";
        private const string BraiesName = "PlayerBraies";
        private const string BraiesFolder = PacksFolder + "/Armor/" + BraiesName;
        // The rest pose of the file must be the character's: a bone further off than this means the body was rebuilt since the fit.
        private const float PauperBoneTolerance = 0.002f;

        // Mean smoothness of Tripo's masks, by part name. The masks themselves are left out: they call the shirt a quarter metal.
        private static readonly (string name, float smoothness)[] s_pauperSmoothness =
        {
            ("PauperShirt", 0.12f), ("PauperBreeches", 0.08f), ("RawhideBracers", 0.3f), ("BastShoes", 0.05f), (BraiesName, 0.08f)
        };

        public static string PauperMaterial(OutfitPart part) => "Outfit" + s_parts[(int)part].male;

        /// Adds the set to the built character prefab without rebuilding the bodies and the other parts.
        [MenuItem("Tools/Game/Battle/Build Pauper Set")]
        public static void BuildPauper()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BattleEditorUtility.ModelPath);

            try
            {
                SerializedObject so = new SerializedObject(root.GetComponent<CharacterModelComponent>());
                Transform outfitRoot = root.transform.Find("Outfit");
                Transform[] bones = ((SkinnedMeshRenderer)so.FindProperty("_maleBody").GetArrayElementAtIndex(0).objectReferenceValue).bones;

                for (int index = 0; index < s_parts.Length; index++)
                {
                    (string outfit, string name, string _, BodyRegion covers) = s_parts[index];

                    if (outfit != PauperOutfit)
                        continue;

                    foreach (string prefix in new[] { "Male_", "Female_" })
                    {
                        Transform old = outfitRoot.Find(prefix + name);

                        if (old != null)
                            Object.DestroyImmediate(old.gameObject);
                    }

                    Renderer[] part = CreatePauper(outfitRoot, bones, name);
                    Element(so, "_maleParts", index).objectReferenceValue = part[0];
                    Element(so, "_femaleParts", index).objectReferenceValue = part[1];
                    Element(so, "_covers", index).intValue = (int)covers;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                PrefabUtility.SaveAsPrefabAsset(root, BattleEditorUtility.ModelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// Puts the braies on the built character prefab in place of the old ones (and of the black boxers of older builds).
        public static void BuildBraies()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BattleEditorUtility.ModelPath);

            try
            {
                SerializedObject so = new SerializedObject(root.GetComponent<CharacterModelComponent>());
                Transform[] bones = ((SkinnedMeshRenderer)so.FindProperty("_maleBody").GetArrayElementAtIndex(0).objectReferenceValue).bones;

                foreach (Transform old in root.GetComponentsInChildren<Transform>(true))
                {
                    if (old.name is "Male_Boxers" or "Male_" + BraiesName)
                        Object.DestroyImmediate(old.gameObject);
                }

                so.FindProperty("_underwear").objectReferenceValue = CreateBraies(root.transform.Find("Outfit"), bones);
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                PrefabUtility.SaveAsPrefabAsset(root, BattleEditorUtility.ModelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Renderer CreateBraies(Transform parent, Transform[] bones)
        {
            return CreateRenderer("Male_" + BraiesName, parent, CreatePauperMesh(BraiesFolder + "/" + BraiesName + ".fbx", BraiesName, bones), bones,
                new[] { PauperCloth(BraiesFolder, BraiesName) });
        }

        /// One mesh for both bodies (fitted on the male one): male first, female second.
        private static Renderer[] CreatePauper(Transform parent, Transform[] bones, string name)
        {
            Mesh mesh = CreatePauperMesh(PauperModelPath, name, bones);
            Material[] materials = { PauperCloth(PauperFolder, name) };

            return Array.ConvertAll(new[] { "Male_", "Female_" }, prefix =>
            {
                Renderer renderer = CreateRenderer(prefix + name, parent, mesh, bones, materials);
                renderer.gameObject.SetActive(false);

                return renderer;
            });
        }

        private static Mesh CreatePauperMesh(string modelPath, string name, Transform[] bones)
        {
            SetupModel(modelPath, false);
            // A Blender body that faces the front view comes into Unity facing -Z.
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), Vector3.zero, Quaternion.Euler(0f, 180f, 0f));

            try
            {
                SkinnedMeshRenderer source = Array.Find(model.GetComponentsInChildren<SkinnedMeshRenderer>(), renderer => renderer.name == name);

                if (source == null)
                    throw new InvalidOperationException($"{modelPath} has no skinned mesh {name}");

                Mesh sourceMesh = source.sharedMesh;
                Transform[] sourceBones = source.bones;
                Matrix4x4[] rest = new Matrix4x4[sourceBones.Length];
                int[] map = new int[sourceBones.Length];

                for (int i = 0; i < sourceBones.Length; i++)
                {
                    // The file lists every bone of the rig, its root included; only the ones that hold vertices must be the character's.
                    map[i] = Array.FindIndex(bones, bone => bone.name == sourceBones[i].name);
                    rest[i] = sourceBones[i].localToWorldMatrix * sourceMesh.bindposes[i];
                    float offset = map[i] < 0 ? 0f : (bones[map[i]].position - sourceBones[i].position).magnitude;

                    if (offset > PauperBoneTolerance)
                        throw new InvalidOperationException($"{name}: bone {sourceBones[i].name} is {offset:F4} m off the character's, refit the set (pipelines/clothes-fit)");
                }

                int Bone(int index, float weight)
                {
                    if (map[index] < 0 && weight > 0f)
                        throw new InvalidOperationException($"{name}: the character has no bone {sourceBones[index].name}");

                    return Mathf.Max(map[index], 0);
                }

                Vector3[] vertices = sourceMesh.vertices;
                Vector3[] normals = sourceMesh.normals;
                BoneWeight[] weights = sourceMesh.boneWeights;

                for (int i = 0; i < vertices.Length; i++)
                {
                    BoneWeight weight = weights[i];
                    Matrix4x4 skin = Blend(rest, weight);
                    vertices[i] = skin.MultiplyPoint3x4(vertices[i]);
                    normals[i] = skin.MultiplyVector(normals[i]).normalized;
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = Bone(weight.boneIndex0, weight.weight0), weight0 = weight.weight0, boneIndex1 = Bone(weight.boneIndex1, weight.weight1), weight1 = weight.weight1,
                        boneIndex2 = Bone(weight.boneIndex2, weight.weight2), weight2 = weight.weight2, boneIndex3 = Bone(weight.boneIndex3, weight.weight3), weight3 = weight.weight3
                    };
                }

                Mesh mesh = GetMesh("Male_" + name);
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, sourceMesh.uv);
                mesh.SetTriangles(sourceMesh.triangles, 0);
                mesh.RecalculateTangents();
                mesh.boneWeights = weights;
                mesh.bindposes = Array.ConvertAll(bones, bone => bone.worldToLocalMatrix);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                Debug.Log($"[{nameof(BattleCharacterBuilder)}] {name}: {vertices.Length} vertices, {sourceMesh.triangles.Length / 3} triangles, bounds {mesh.bounds.min:F3} .. {mesh.bounds.max:F3}");

                return mesh;
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        private static Matrix4x4 Blend(Matrix4x4[] matrices, BoneWeight weight)
        {
            Matrix4x4 result = default;

            for (int cell = 0; cell < 16; cell++)
            {
                result[cell] = matrices[weight.boneIndex0][cell] * weight.weight0 + matrices[weight.boneIndex1][cell] * weight.weight1
                    + matrices[weight.boneIndex2][cell] * weight.weight2 + matrices[weight.boneIndex3][cell] * weight.weight3;
            }

            return result;
        }

        private static Material PauperCloth(string folder, string name)
        {
            string textures = $"{folder}/Textures/{name}";
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_Normal.jpg");
            Material material = BattleEditorUtility.GetMaterial("Outfit" + name, Color.white, 0f, Array.Find(s_pauperSmoothness, entry => entry.name == name).smoothness);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_Color.jpg"));
            material.SetTexture("_BumpMap", normal);

            if (normal != null)
                material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);

            return material;
        }
    }
}
