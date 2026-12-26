using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The universal rock (mesh and maps from Tools/RockGen/rock.py, shader Game/DungeonRock) and formations put together from its
    /// copies only: every piece is a nested DungeonRock turned to another side and scaled, so a new mesh or material reaches them all.
    internal static class DungeonRockBuilder
    {
        public const string PrefabsFolder = DungeonPropBuilder.PrefabsFolder + "/Rocks";

        private const string Name = "DungeonRock";
        private const string ShardName = "DungeonRockShard";
        /// Narrower stones are shards.
        private const float ShardWidth = 1.5f;
        /// A rock is no box: it is laid this much larger than the block it replaces, so that neighbours close up as the blocks did.
        private const float Swell = 1.12f;
        /// Its ends are domed: it goes this share of its width, and never less than the least, into what is under and over it.
        private const float SinkShare = 0.14f;
        private const float MinSink = 0.22f;
        private const float Tilt = 4f;
        /// How much more a turn may stretch the rock than the best one, for the sake of variety.
        private const float StretchTolerance = 1.4f;
        private const string ModelFolder = "Assets/Game/Models/Environment/Rocks/" + Name;
        private const string ScansFolder = "Assets/Game/Textures/PolyHaven";

        private readonly struct Piece
        {
            /// X and Z of the middle, Y of the lowest point.
            public readonly Vector3 Position;
            public readonly Vector3 Rotation;
            public readonly Vector3 Scale;

            public Piece(float x, float bottom, float z, float turnX, float turnY, float turnZ, float scaleX, float scaleY, float scaleZ)
            {
                Position = new Vector3(x, bottom, z);
                Rotation = new Vector3(turnX, turnY, turnZ);
                Scale = new Vector3(scaleX, scaleY, scaleZ);
            }

            public Piece(float x, float bottom, float z, float turnX, float turnY, float turnZ, float scale) : this(x, bottom, z, turnX, turnY, turnZ, scale, scale, scale)
            {
            }
        }

        /// Outcrop against a wall: back at z = 0, front along +Z, 6 x 4 m.
        private static readonly Piece[] s_cliff =
        {
            new(-1.9f, -0.35f, 0.55f, 0f, 12f, 4f, 1.45f, 2.1f, 1.2f),
            new(0.35f, -0.4f, 0.35f, 90f, 0f, 8f, 1.3f, 1.2f, 2.5f),
            new(2.15f, -0.3f, 0.5f, 0f, 170f, -5f, 1.25f, 1.7f, 1.25f),
            new(-0.95f, 1.75f, 0.3f, 180f, 25f, 6f, 1.35f, 1.35f, 1.1f),
            new(1.75f, 1.6f, 0.25f, 0f, 75f, 10f, 1.0f, 1.3f, 1.3f),
            new(-2.55f, 1.95f, 0.2f, 90f, 200f, 0f, 0.8f, 1.0f, 0.95f),
            new(1.05f, -0.15f, 1.25f, 0f, 215f, 3f, 0.95f, 0.5f, 0.8f),
            new(-0.6f, -0.12f, 1.45f, 180f, 130f, -6f, 0.5f)
        };

        /// Ceiling come down: closes a 4 m passage, about 2.6 m high, can be climbed over by nobody.
        private static readonly Piece[] s_rockfall =
        {
            new(-0.75f, -0.25f, 0f, 0f, 35f, 14f, 1.25f),
            new(1.0f, -0.3f, 0.1f, 90f, 60f, 20f, 1.3f),
            new(0.15f, 0.95f, -0.1f, 200f, 110f, 18f, 1.05f),
            new(-1.75f, -0.2f, 0.25f, 180f, 250f, -10f, 0.85f),
            new(1.95f, -0.15f, -0.35f, 0f, 300f, 24f, 0.75f),
            new(-0.95f, 1.1f, 0.1f, 80f, 15f, 50f, 0.7f),
            new(0.95f, 1.2f, 0.05f, 0f, 200f, 100f, 0.6f),
            new(-0.1f, -0.1f, 1.15f, 0f, 80f, 200f, 0.62f),
            new(0.2f, -0.1f, -1.2f, 90f, 140f, 0f, 0.6f),
            new(-1.35f, -0.06f, 1.2f, 30f, 10f, 80f, 0.36f),
            new(1.5f, -0.06f, 1.15f, 180f, 60f, 15f, 0.42f, 0.24f, 0.4f),
            new(0.75f, -0.03f, 1.75f, 100f, 0f, 40f, 0.2f),
            new(-0.7f, -0.03f, 1.85f, 0f, 45f, 90f, 0.16f),
            new(-1.4f, -0.05f, -1.05f, 270f, 90f, 0f, 0.4f),
            new(1.25f, -0.03f, -1.35f, 10f, 160f, 0f, 0.24f)
        };

        /// Natural gate: 2 m wide, 2.5 m high passage along Z.
        private static readonly Piece[] s_arch =
        {
            new(-1.95f, -0.3f, 0f, 0f, 20f, 86f, 1.7f, 1.0f, 1.05f),
            new(1.95f, -0.3f, 0.05f, 180f, -35f, 94f, 1.65f, 1.05f, 1.0f),
            new(0.05f, 2.55f, 0f, 0f, 4f, -3f, 2.2f, 0.8f, 0.95f),
            new(-1.7f, 2.2f, 0.1f, 90f, 30f, 10f, 0.8f),
            new(1.75f, 2.25f, -0.1f, 180f, 100f, 0f, 0.75f),
            new(-2.5f, -0.15f, 0.65f, 0f, 120f, 10f, 0.65f),
            new(2.55f, -0.12f, 0.6f, 90f, 40f, 0f, 0.5f),
            new(2.35f, -0.12f, -0.75f, 180f, 200f, 12f, 0.6f),
            new(-1.55f, -0.04f, 1.05f, 0f, 60f, 95f, 0.24f)
        };

        [MenuItem("Tools/Game/Art/Build Dungeon Rock")]
        public static void Build()
        {
            BattleEditorUtility.EnsureFolder(PrefabsFolder);
            ImportModel();
            GameObject rock = BuildRock(BuildMaterial());
            BuildShard(rock);
            Compose("RockCliff", rock, s_cliff);
            Compose("RockFall", rock, s_rockfall);
            Compose("RockArch", rock, s_arch);
            AssetDatabase.SaveAssets();
            Debug.Log("Dungeon rock built");
        }

        /// A rock filling a block that stands on the point: one of its 24 square turns that stretch it least, picked by the seed.
        public static GameObject Fill(Transform parent, Vector3 bottom, Vector3 size, float yaw, int seed)
        {
            System.Random random = new System.Random(seed);
            string name = Mathf.Max(size.x, size.z) < ShardWidth ? ShardName : Name;
            Transform rock = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{name}.prefab"), parent)).transform;
            Bounds bounds = LoadMesh("LOD1").bounds;
            float sink = Mathf.Max(MinSink, Mathf.Min(size.x, size.z) * SinkShare);
            Vector3 swollen = new Vector3(size.x * Swell, size.y + sink * 2f, size.z * Swell);
            List<(Quaternion Turn, Vector3 Scale, float Stretch)> turns = SquareTurns().Select(turn => (turn, FitScale(turn, swollen, bounds.size))).Select(fit => (fit.turn, fit.Item2, Stretch(fit.Item2))).ToList();
            float limit = turns.Min(turn => turn.Stretch) * StretchTolerance;
            List<(Quaternion Turn, Vector3 Scale, float Stretch)> fitting = turns.Where(turn => turn.Stretch <= limit).ToList();
            (Quaternion pick, Vector3 scale, float _) = fitting[random.Next(fitting.Count)];
            Quaternion tilt = Quaternion.Euler((float)(random.NextDouble() * 2.0 - 1.0) * Tilt, yaw, (float)(random.NextDouble() * 2.0 - 1.0) * Tilt);
            rock.localRotation = tilt * pick;
            rock.localScale = scale;
            rock.localPosition = bottom + Vector3.up * (size.y * 0.5f) - rock.localRotation * Vector3.Scale(scale, bounds.center);

            return rock.gameObject;
        }

        private static IEnumerable<Quaternion> SquareTurns()
        {
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                    yield return Quaternion.Euler(x * 90f, y * 90f, 0f);

                yield return Quaternion.Euler(0f, y * 90f, 90f);
                yield return Quaternion.Euler(0f, y * 90f, 270f);
            }
        }

        private static Vector3 FitScale(Quaternion turn, Vector3 size, Vector3 rock)
        {
            Vector3 local = Quaternion.Inverse(turn) * size;

            return new Vector3(Mathf.Abs(local.x) / rock.x, Mathf.Abs(local.y) / rock.y, Mathf.Abs(local.z) / rock.z);
        }

        private static float Stretch(Vector3 scale)
        {
            return Mathf.Max(scale.x, scale.y, scale.z) / Mathf.Min(scale.x, scale.y, scale.z);
        }

        private static void ImportModel()
        {
            ModelImporter model = (ModelImporter)AssetImporter.GetAtPath($"{ModelFolder}/{Name}.fbx");
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.generateSecondaryUV = true;
            // The runtime NavMesh reads collider meshes.
            model.isReadable = true;
            model.SaveAndReimport();

            ImportMap("Normal", TextureImporterType.NormalMap);
            ImportMap("Mask", TextureImporterType.Default);
        }

        private static void ImportMap(string map, TextureImporterType type)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath($"{ModelFolder}/Textures/{Name}_{map}.png");
            importer.textureType = type;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static Material BuildMaterial()
        {
            string path = $"{ModelFolder}/{Name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            // An existing material keeps its tuning.
            if (material != null)
                return material;

            material = new Material(Shader.Find("Game/DungeonRock"));
            material.SetTexture("_BumpMap", Map("Normal"));
            material.SetTexture("_MaskMap", Map("Mask"));
            SetScan(material, "_RockA", "_RockANormal", "mossy_rock");
            SetScan(material, "_RockB", "_RockBNormal", "rock_wall_02");
            SetScan(material, "_DepositMap", "_DepositNormal", "brown_mud");
            material.SetColor("_TintA", new Color(0.46f, 0.49f, 0.53f));
            material.SetColor("_TintB", new Color(0.68f, 0.68f, 0.68f));
            material.SetColor("_TintDeposit", new Color(0.60f, 0.57f, 0.52f));
            material.SetFloat("_SaturationA", 0.15f);
            material.SetFloat("_SaturationB", 0.4f);
            AssetDatabase.CreateAsset(material, path);

            return material;
        }

        private static void SetScan(Material material, string albedo, string normal, string scan)
        {
            material.SetTexture(albedo, AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScansFolder}/{scan}/{scan}_Color.jpg"));
            material.SetTexture(normal, AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScansFolder}/{scan}/{scan}_Normal.jpg"));
        }

        private static GameObject BuildRock(Material material)
        {
            GameObject root = new GameObject(Name);
            LOD[] lods = new[] { 0.75f, 0.28f, 0.02f }.Select((height, i) => new LOD(height, new Renderer[] { AddLod(root.transform, i, material) })).ToArray();
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            MeshCollider collider = root.AddComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = LoadMesh("Collider");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{Name}.prefab");
            Object.DestroyImmediate(root);

            return prefab;
        }

        /// Tall and thin, so it passes for large on the screen: the same rock with its lighter meshes brought closer.
        private static void BuildShard(GameObject rock)
        {
            GameObject shard = (GameObject)PrefabUtility.InstantiatePrefab(rock);
            LODGroup group = shard.GetComponent<LODGroup>();
            LOD[] lods = group.GetLODs();
            lods[0].screenRelativeTransitionHeight = 0.99f;
            lods[1].screenRelativeTransitionHeight = 0.45f;
            group.SetLODs(lods);
            PrefabUtility.SaveAsPrefabAsset(shard, $"{PrefabsFolder}/{ShardName}.prefab");
            Object.DestroyImmediate(shard);
        }

        private static MeshRenderer AddLod(Transform parent, int index, Material material)
        {
            GameObject lod = new GameObject($"LOD{index}");
            lod.transform.SetParent(parent, false);
            lod.AddComponent<MeshFilter>().sharedMesh = LoadMesh($"LOD{index}");
            MeshRenderer renderer = lod.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            return renderer;
        }

        private static void Compose(string name, GameObject rock, Piece[] pieces)
        {
            GameObject root = new GameObject(name);
            Vector3[] vertices = LoadMesh("LOD1").vertices;

            foreach (Piece piece in pieces)
            {
                Transform copy = ((GameObject)PrefabUtility.InstantiatePrefab(rock, root.transform)).transform;
                copy.localRotation = Quaternion.Euler(piece.Rotation);
                copy.localScale = piece.Scale;
                Matrix4x4 matrix = Matrix4x4.TRS(Vector3.zero, copy.localRotation, piece.Scale);
                Bounds bounds = GeometryUtility.CalculateBounds(vertices, matrix);
                copy.localPosition = piece.Position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static Texture2D Map(string map) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{ModelFolder}/Textures/{Name}_{map}.png");

        private static Mesh LoadMesh(string part) => AssetDatabase.LoadAllAssetsAtPath($"{ModelFolder}/{Name}.fbx").OfType<Mesh>().First(mesh => mesh.name == $"{Name}_{part}");
    }
}
