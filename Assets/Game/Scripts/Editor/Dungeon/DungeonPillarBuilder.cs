using System.Linq;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The ready StonePillar with LODs, whole and broken: stumps and fallen shafts cut from it by Tools/PillarGen/pillar.py. A piece stands on
    /// its pivot, a fallen one lies along Z. Rooms take them for the mockup blocks marked with a model.
    internal static class DungeonPillarBuilder
    {
        public const string PrefabsFolder = DungeonPropBuilder.PrefabsFolder + "/Pillars";

        private const string ModelsFolder = "Assets/Game/Models/Environment/Catacomb/PillarPieces";
        private const string MaterialPath = "Assets/Game/Models/Environment/Catacomb/StonePillar/StonePillar.mat";
        private const string Fallen = "PillarFallen";
        /// The shaft without its base and capital.
        private const float Shaft = 1.12f;

        private static readonly float[] s_lodHeights = { 0.6f, 0.22f, 0.012f };

        [MenuItem("Tools/Game/Art/Build Dungeon Pillars")]
        public static void Build()
        {
            BattleEditorUtility.EnsureFolder(PrefabsFolder);
            string[] pieces = AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder }).Select(guid => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

            foreach (string piece in pieces)
                BuildPiece(piece);

            AssetDatabase.SaveAssets();
            Debug.Log($"Dungeon pillars built: {pieces.Length}");
        }

        /// The piece in place of a block of the size standing on the point: stretched along its length only.
        public static GameObject Fill(Transform parent, string piece, Vector3 bottom, Vector3 size, float yaw)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{piece}.prefab");

            if (prefab == null)
                throw new System.ArgumentException($"Pillar piece '{piece}' not found");

            bool isFallen = piece.StartsWith(Fallen);
            float length = isFallen ? prefab.GetComponent<BoxCollider>().size.z : prefab.GetComponent<BoxCollider>().size.y;
            Transform pillar = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            pillar.localPosition = bottom;
            pillar.localRotation = Quaternion.Euler(0f, yaw, 0f);
            pillar.localScale = isFallen ? new Vector3(1f, 1f, size.z / length) : new Vector3(1f, size.y / length, 1f);

            return pillar.gameObject;
        }

        private static void BuildPiece(string piece)
        {
            string path = $"{ModelsFolder}/{piece}.fbx";
            ModelImporter model = (ModelImporter)AssetImporter.GetAtPath(path);
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.isReadable = false;
            model.SaveAndReimport();

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().OrderBy(mesh => mesh.name).ToArray();
            bool isFallen = piece.StartsWith(Fallen);
            float height = meshes[0].bounds.size.y;
            GameObject root = new GameObject(piece);
            // Laid down on its shaft: base and capital sink into the floor.
            Quaternion turn = isFallen ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            Vector3 shift = isFallen ? new Vector3(0f, Shaft * 0.5f, -height * 0.5f) : Vector3.zero;
            LOD[] lods = meshes.Select((mesh, i) => new LOD(s_lodHeights[i], new Renderer[] { AddLod(root.transform, i, mesh, material, shift, turn) })).ToArray();
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.size = isFallen ? new Vector3(Shaft, Shaft, height) : new Vector3(Shaft, height, Shaft);
            box.center = Vector3.up * box.size.y * 0.5f;
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{piece}.prefab");
            Object.DestroyImmediate(root);
        }

        private static MeshRenderer AddLod(Transform parent, int index, Mesh mesh, Material material, Vector3 position, Quaternion rotation)
        {
            GameObject lod = new GameObject($"LOD{index}");
            lod.transform.SetParent(parent, false);
            lod.transform.SetLocalPositionAndRotation(position, rotation);
            lod.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = lod.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            return renderer;
        }
    }
}
