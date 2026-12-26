using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// Dressed stone of the sides between modules (meshes and maps from Tools/PortalGen/portal.py, shader Game/DungeonRock): surround,
    /// columns and cornice on both faces of every doorway, the frame of its door, a skirting along the walls. One prefab per element.
    internal static class DungeonPortalBuilder
    {
        /// Object of a side that holds its dressing: no block of the level, the mockups leave it out.
        public const string Dressing = "Wall Dressing";
        public const string PrefabsFolder = DungeonPropBuilder.PrefabsFolder + "/Portal";
        public const string Portal = "DoorwayPortal";
        public const string DoorFrame = "PortalDoorFrame";

        private const string ModelsFolder = "Assets/Game/Models/Environment/Portal";
        private const string ScansFolder = "Assets/Game/Textures/PolyHaven";
        private const string Frame = "PortalFrame";
        private const string Cornice = "PortalCornice";
        private const float FaceOffset = DungeonMapBuilder.SideThickness * 0.5f;
        private const float ColumnOffset = 1.93f;
        /// The skirting starts inside the surround's plinth.
        private const float SkirtingGap = 1.5f;
        private const float SkirtingLength = 3.55f;

        private static readonly string[] s_skirtings = { "FloorCorniceA", "FloorCorniceB" };
        /// Column and the height its cornice's top reaches: under a 6 m and a 4.4 m ceiling.
        private static readonly (string Column, float Top)[] s_orders = { ("PortalPilasterTall", 6f), ("PortalPilasterLow", 4.4f) };

        [MenuItem("Tools/Game/Art/Build Doorway Portal")]
        public static void Build()
        {
            BattleEditorUtility.EnsureFolder(PrefabsFolder);
            Material stone = BuildMaterial("PortalStone", "rock_surface", "rock_wall_02", new Color(0.44f, 0.44f, 0.43f), new Color(0.53f, 0.52f, 0.50f), new Dictionary<string, float>
            {
                ["_SaturationA"] = 0.3f, ["_SaturationB"] = 0.3f, ["_TileA"] = 1.1f, ["_TileB"] = 1.4f, ["_Deposit"] = 0.35f, ["_Streaks"] = 0.55f,
                ["_BumpScale"] = 1.3f, ["_DetailNormal"] = 1.6f, ["_Crevice"] = 0.8f, ["_EdgeWear"] = 0.55f
            });
            Material iron = BuildMaterial("PortalIron", "rusty_metal_04", "rust_coarse_01", new Color(0.33f, 0.33f, 0.33f), new Color(0.27f, 0.25f, 0.24f), new Dictionary<string, float>
            {
                ["_SaturationA"] = 0.3f, ["_SaturationB"] = 0.6f, ["_TileA"] = 0.7f, ["_TileB"] = 0.7f, ["_Deposit"] = 0.15f, ["_Metallic"] = 0.7f,
                ["_Smoothness"] = 0.5f, ["_BlendSharpness"] = 1.8f, ["_BlendBias"] = -0.05f, ["_EdgeWear"] = 0.8f
            });

            foreach (string element in s_orders.Select(order => order.Column).Concat(s_skirtings).Concat(new[] { Frame, Cornice, DoorFrame }))
                BuildElement(element, stone, iron);

            BuildPortal();
            AssetDatabase.SaveAssets();
            Debug.Log("Doorway portal built");
        }

        /// Portals on both faces of the open doorways of a side, frames of their doors, skirting along the walls between them.
        public static void Dress(Transform side, int doorways, float end)
        {
            Transform dressing = BattleEditorUtility.CreateChild(Dressing, side, Vector3.zero).transform;
            float from = -end;

            for (int i = 0; i < 2; i++)
            {
                if ((doorways & 1 << i) == 0)
                    continue;

                float middle = (i * 2 - 1) * CatacombRoomBuilder.DoorOffset;
                Place(Portal, dressing, new Vector3(middle, 0f, FaceOffset), 0f);
                Place(Portal, dressing, new Vector3(middle, 0f, -FaceOffset), 180f);
                Place(DoorFrame, dressing, Vector3.right * middle, 0f);
                Skirting(dressing, from, middle - SkirtingGap);
                from = middle + SkirtingGap;
            }

            Skirting(dressing, from, end);
        }

        private static void Skirting(Transform dressing, float from, float to)
        {
            int count = Mathf.RoundToInt((to - from) / SkirtingLength);
            float length = (to - from) / count;

            for (int i = 0; i < count; i++)
            {
                float middle = from + (i + 0.5f) * length;

                foreach (float face in new[] { 1f, -1f })
                {
                    string piece = s_skirtings[(i + (face > 0f ? 0 : 1)) % s_skirtings.Length];
                    Place(piece, dressing, new Vector3(middle, 0f, face * FaceOffset), face > 0f ? 0f : 180f).localScale = new Vector3(length / SkirtingLength, 1f, 1f);
                }
            }
        }

        private static Transform Place(string prefab, Transform parent, Vector3 position, float yaw)
        {
            Transform copy = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{prefab}.prefab"), parent)).transform;
            copy.localPosition = position;
            copy.localRotation = Quaternion.Euler(0f, yaw, 0f);

            return copy;
        }

        private static void BuildPortal()
        {
            GameObject root = new GameObject(Portal);
            Place(Frame, root.transform, Vector3.zero, 0f);

            foreach (float sign in new[] { -1f, 1f })
                Solid(root, new Vector3(sign * 1.215f, 1.5f, 0.12f), new Vector3(0.63f, 3f, 0.24f));

            Solid(root, new Vector3(0f, 3.2f, 0.155f), new Vector3(3.14f, 0.45f, 0.31f));
            List<GameObject> orders = new();

            foreach ((string column, float top) in s_orders)
            {
                GameObject order = new GameObject($"Order {top}");
                order.transform.SetParent(root.transform, false);
                float height = top - 0.18f;

                foreach (float sign in new[] { -1f, 1f })
                {
                    Place(column, order.transform, Vector3.right * sign * ColumnOffset, 0f);
                    Solid(order, new Vector3(sign * ColumnOffset, height * 0.5f, 0.17f), new Vector3(0.72f, height, 0.34f));
                }

                Place(Cornice, order.transform, Vector3.up * top, 0f);
                Solid(order, new Vector3(0f, top - 0.32f, 0.2f), new Vector3(4.9f, 0.64f, 0.4f));
                order.SetActive(orders.Count == 0);
                orders.Add(order);
            }

            root.AddComponent<DoorwayPortalComponent>().SetOrders(orders.ToArray());
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{Portal}.prefab");
            Object.DestroyImmediate(root);
        }

        private static void Solid(GameObject root, Vector3 center, Vector3 size)
        {
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// Root with the model's three LODs, turned so that the face looks along +Z.
        private static void BuildElement(string element, Material stone, Material iron)
        {
            string folder = $"{ModelsFolder}/{element}";
            ModelImporter model = (ModelImporter)AssetImporter.GetAtPath($"{folder}/{element}.fbx");
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            // Not readable: the generator batches readable meshes into copies, these are instanced.
            model.isReadable = false;
            model.SaveAndReimport();
            ImportMap($"{folder}/Textures/{element}_Normal.png", TextureImporterType.NormalMap);
            ImportMap($"{folder}/Textures/{element}_Mask.png", TextureImporterType.Default);
            Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath($"{folder}/{element}.fbx").OfType<Mesh>().OrderBy(mesh => mesh.name).ToArray();
            Material[] materials = new[] { stone, iron }.Take(meshes[0].subMeshCount).Select(source => Variant(source, folder, element)).ToArray();
            float yaw = meshes[0].bounds.center.z < -0.01f ? 180f : 0f;
            GameObject root = new GameObject(element);
            LOD[] lods = meshes.Select((mesh, i) => new LOD(new[] { 0.5f, 0.17f, 0.012f }[i], new Renderer[] { AddLod(root.transform, i, mesh, materials, yaw) })).ToArray();
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{element}.prefab");
            Object.DestroyImmediate(root);
        }

        private static MeshRenderer AddLod(Transform parent, int index, Mesh mesh, Material[] materials, float yaw)
        {
            GameObject lod = new GameObject($"LOD{index}");
            lod.transform.SetParent(parent, false);
            lod.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            lod.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = lod.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;

            return renderer;
        }

        private static void ImportMap(string path, TextureImporterType type)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

            // Compressing takes long: maps already set up are left alone.
            if (importer.textureType == type && !importer.sRGBTexture && importer.textureCompression == TextureImporterCompression.CompressedHQ)
                return;

            importer.textureType = type;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        /// The element's own baked maps over the shared look: tuning PortalStone or PortalIron reaches every element.
        private static Material Variant(Material source, string folder, string element)
        {
            string path = $"{folder}/{element}_{source.name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(source.shader) { parent = source };
                material.RevertAllPropertyOverrides();
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Textures/{element}_Normal.png"));
            material.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Textures/{element}_Mask.png"));

            return material;
        }

        private static Material BuildMaterial(string name, string scanA, string scanB, Color tintA, Color tintB, Dictionary<string, float> values)
        {
            string path = $"{ModelsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            // An existing material keeps its tuning.
            if (material != null)
                return material;

            material = new Material(Shader.Find("Game/DungeonRock"));
            SetScan(material, "_RockA", scanA);
            SetScan(material, "_RockB", scanB);
            SetScan(material, "_Deposit", "brown_mud", "_DepositMap");
            material.SetColor("_TintA", tintA);
            material.SetColor("_TintB", tintB);
            material.SetColor("_TintDeposit", new Color(0.5f, 0.47f, 0.43f));

            foreach ((string property, float value) in values)
                material.SetFloat(property, value);

            AssetDatabase.CreateAsset(material, path);

            return material;
        }

        private static void SetScan(Material material, string slot, string scan, string albedo = null)
        {
            material.SetTexture(albedo ?? slot, AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScansFolder}/{scan}/{scan}_Color.jpg"));
            material.SetTexture(slot + "Normal", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScansFolder}/{scan}/{scan}_Normal.jpg"));
        }
    }
}
