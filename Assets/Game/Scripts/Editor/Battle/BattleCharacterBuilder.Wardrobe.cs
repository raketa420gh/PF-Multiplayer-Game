using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Dungeon;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// Class sets and cloaks (DungeonWardrobe), generated and skinned on the male body by Tools/ClothGen: one FBX and one atlas per set, one
    /// renderer for both bodies. The rings come from the same generator as static models ten times life size.
    internal static partial class BattleCharacterBuilder
    {
        private const string WardrobeOutfit = "Wardrobe";
        private const string ArmorModels = PacksFolder + "/Armor/";
        /// Rings lie on the floor about twice life size, or nobody would see them.
        private const float RingScale = 0.2f;
        private const int WardrobeMaskSize = 1024;

        /// Adds the sets to the built character prefab without rebuilding the bodies and the other parts.
        public static void BuildWardrobe()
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

                    if (outfit != WardrobeOutfit)
                        continue;

                    Transform old = outfitRoot.Find(name);

                    if (old != null)
                        Object.DestroyImmediate(old.gameObject);

                    Renderer part = CreateGarment(outfitRoot, bones, name);
                    Element(so, "_maleParts", index).objectReferenceValue = part;
                    Element(so, "_femaleParts", index).objectReferenceValue = part;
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

            WardrobeCloth(DungeonWardrobe.Rings, 1f);
        }

        /// Static model of a ring lying flat, for its icon and the floor.
        public static GameObject CreateRing(string name)
        {
            string path = $"{ArmorModels}{DungeonWardrobe.Rings}/{DungeonWardrobe.Rings}.fbx";
            SetupModel(path, false);
            GameObject root = new GameObject(name);
            GameObject child = BattleEditorUtility.CreateChild(name, root.transform);
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().First(entry => entry.name == name);
            child.transform.localScale = Vector3.one * RingScale;
            child.transform.localPosition = Vector3.down * (mesh.bounds.min.y * RingScale);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = LoadMaterial("Outfit" + DungeonWardrobe.Rings);

            return root;
        }

        private static Renderer CreateGarment(Transform parent, Transform[] bones, string name)
        {
            string set = DungeonWardrobe.Garments.First(garment => garment.Mesh == name).Set;
            Renderer renderer = CreateRenderer(name, parent, CreatePauperMesh($"{ArmorModels}{set}/{set}.fbx", name, bones), bones, new[] { WardrobeCloth(set, 0f) });
            renderer.gameObject.SetActive(false);

            return renderer;
        }

        /// The material of a set from its maps. The mask holds metal in R, occlusion in G and smoothness in A; metallic is the value icons fall
        /// back on, the mask overrides it.
        private static Material WardrobeCloth(string set, float metallic)
        {
            string textures = $"{ArmorModels}{set}/Textures/{set}_";
            SetupMap(textures + "Normal.jpg", TextureImporterType.NormalMap, 2048);
            SetupMap(textures + "MetallicOcclusionSmoothness.png", TextureImporterType.Default, WardrobeMaskSize);
            Material material = BattleEditorUtility.GetMaterial("Outfit" + set, Color.white, metallic, 1f);
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "MetallicOcclusionSmoothness.png");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Color.jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Normal.jpg"));
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);

            foreach (string keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" })
                material.EnableKeyword(keyword);

            EditorUtility.SetDirty(material);

            return material;
        }

        private static void SetupMap(string path, TextureImporterType type, int size)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

            if (importer.textureType == type && !importer.sRGBTexture && importer.maxTextureSize == size)
                return;

            importer.textureType = type;
            importer.sRGBTexture = false;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
        }
    }
}
