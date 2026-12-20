using System.Linq;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The Tangled Catacombs, the floor runs start on. The Great Hall (CatacombRoomBuilder.BuildHall), the shaft of Mornheim, two cells
    /// long, from its mockup, is the key room in the middle of a 7x7 grid whose other rooms (CatacombRoomBuilder)
    /// CatacombGenerator lays out anew every run; two doorways on each side lead on. The escape portals open at random spots.
    internal static class DungeonMapBuilder
    {
        /// Wall to wall in ten seconds at 300 move speed (run speed 3.36 m/s).
        public const float RoomSize = 33.6f;
        /// Side of the hall's own map.
        public const float WorldSize = RoomSize + 2f;
        public const float Height = 6f;
        /// A module's own square: the room and half a wall on each side (its floor and rock reach this far).
        public const float CellSize = RoomSize + DungeonPropBuilder.WallThickness;
        /// Space between two modules, filled by the side and the connector corridors through it.
        public const float Gap = 1.8f;
        /// The side between two cells: a wall through the whole gap.
        public const float SideThickness = DungeonPropBuilder.WallThickness + Gap;
        /// Distance between neighbouring cells of the catacombs: a module and the gap.
        public const float Pitch = CellSize + Gap;
        public const int CatacombGrid = 7;
        public const float CatacombSize = Pitch * CatacombGrid;
        /// Depth of the catacombs below the scene origin.
        public const float FloorDrop = -60f;
        public const float AgentRadius = 0.3f;

        public static readonly float[] FloorSizes = { CatacombSize };
        public static readonly int[] FloorGrids = { CatacombGrid };
        /// How much of each floor the minimap window shows.
        public static readonly float[] WindowSizes = { 70f };

        private const string FloorTitle = "Tangled Catacombs";
        private const float WallThickness = DungeonPropBuilder.WallThickness;
        private const float Half = RoomSize * 0.5f;
        private const float DoorOffset = 8.4f;

        public static Transform Build(DungeonDirector director, out Texture2D[] floorMaps)
        {
            BuildPieces();
            CatacombRoomBuilder.Result rooms = CatacombRoomBuilder.Build();
            Transform root = new GameObject("[Dungeon]").transform;
            Transform floor = BattleEditorUtility.CreateChild("Floor1", root, Vector3.up * FloorDrop).transform;
            Transform spawns = new GameObject("[Spawns]").transform;
            CatacombRoomComponent hall = CatacombRoomBuilder.BuildHall();

            // Fallback starts in the hall for a layout whose rooms bring none.
            Transform[] arrivals =
            {
                BattleEditorUtility.CreateChild("Arrival North", spawns, floor.TransformPoint(new Vector3(-DoorOffset, 0f, Half - 1.6f))).transform,
                BattleEditorUtility.CreateChild("Arrival South", spawns, floor.TransformPoint(new Vector3(DoorOffset, 0f, 1.6f - Half))).transform
            };
            arrivals[0].rotation = Quaternion.Euler(0f, 180f, 0f);

            // Parked out of the way and invisible until they open one by one; the director then moves each to a random free spot.
            PortalComponent[] portals = new PortalComponent[4];

            for (int i = 0; i < portals.Length; i++)
                portals[i] = Place(Load("EscapePortal"), floor, new Vector3(i * 2.5f - 3.75f, 0f, -Half * 0.5f), 0f, false).GetComponent<PortalComponent>();

            // The catacombs get their NavMesh at runtime, once the rooms of the run are laid out.
            CatacombGenerator catacombs = BuildCatacombs(floor, rooms, hall, out Texture2D catacombMap);

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("_floors").arraySize = 1;
            const string layout = "_floors.Array.data[0].";
            BattleEditorUtility.Set(so, layout + "Title", FloorTitle);
            BattleEditorUtility.Set(so, layout + "PlayerSpawns", new Transform[0]);
            BattleEditorUtility.Set(so, layout + "SpawnHouses", new Transform[0]);
            BattleEditorUtility.Set(so, layout + "MonsterSpawns", new Transform[0]);
            SetMonsters(so, layout, new DungeonDirector.MonsterPlacement[0]);
            BattleEditorUtility.Set(so, layout + "Containers", new ContainerComponent[0]);
            BattleEditorUtility.Set(so, layout + "EscapePortals", portals);
            BattleEditorUtility.Set(so, layout + "EscapeArea", CatacombSize * 0.5f - 3f);
            BattleEditorUtility.Set(so, layout + "DescendPortals", new PortalComponent[0]);
            BattleEditorUtility.Set(so, layout + "Arrivals", arrivals);
            BattleEditorUtility.Set(so, layout + "Center", Vector3.up * FloorDrop);
            BattleEditorUtility.Set(so, layout + "Radius", CatacombSize * 0.75f);
            BattleEditorUtility.Set(so, "_catacombs", catacombs);
            so.ApplyModifiedPropertiesWithoutUndo();
            floorMaps = new[] { catacombMap };

            return root;
        }

        /// The generator of the catacombs on the hall's floor, with the rooms, the key room and, for the menus, the map of one
        /// sample layout.
        private static CatacombGenerator BuildCatacombs(Transform floor, CatacombRoomBuilder.Result rooms, CatacombRoomComponent hall, out Texture2D sampleMap)
        {
            CatacombGenerator generator = floor.gameObject.AddComponent<CatacombGenerator>();
            SerializedObject so = new SerializedObject(generator);
            BattleEditorUtility.Set(so, "_floor", MatchComponent.EntryFloor);
            BattleEditorUtility.Set(so, "_grid", CatacombGrid);
            BattleEditorUtility.Set(so, "_pitch", Pitch);
            BattleEditorUtility.Set(so, "_keyRoom", hall);
            BattleEditorUtility.Set(so, "_isKeyRoomLong", true);
            BattleEditorUtility.Set(so, "_sides", rooms.Sides);
            BattleEditorUtility.Set(so, "_post", rooms.Post);
            BattleEditorUtility.Set(so, "_door", DungeonSceneBuilder.LoadNetworkObject("CatacombDoor"));
            BattleEditorUtility.Set(so, "_doorWidth", CatacombRoomBuilder.TunnelWidth);
            BattleEditorUtility.Set(so, "_sideThickness", SideThickness);
            BattleEditorUtility.Set(so, "_doorOffset", CatacombRoomBuilder.DoorOffset);
            BattleEditorUtility.Set(so, "_cellPixels", CatacombRoomBuilder.MapPixels);
            BattleEditorUtility.Set(so, "_agentRadius", AgentRadius);
            SetKinds(so, rooms.Kinds);
            so.ApplyModifiedPropertiesWithoutUndo();
            Texture2D sample = generator.Paint(generator.Lay(1));
            sampleMap = DungeonMinimapBuilder.Save(sample, $"Floor{MatchComponent.EntryFloor}");
            Object.DestroyImmediate(sample);

            return generator;
        }

        /// The rooms of the generator in DungeonScene, without rebuilding the scene.
        public static void SetRoomPool(System.Func<CatacombRoomBuilder.Kind[]> rooms)
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene(DungeonSceneBuilder.ScenePath);
            CatacombGenerator generator = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<CatacombGenerator>(true)).First(found => found != null);
            SerializedObject so = new SerializedObject(generator);
            SetKinds(so, rooms());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetKinds(SerializedObject so, CatacombRoomBuilder.Kind[] rooms)
        {
            SerializedProperty kinds = so.FindProperty("_kinds");
            kinds.arraySize = rooms.Length;

            for (int i = 0; i < rooms.Length; i++)
            {
                SerializedProperty kind = kinds.GetArrayElementAtIndex(i);
                kind.FindPropertyRelative("Prefab").objectReferenceValue = rooms[i].Prefab;
                kind.FindPropertyRelative("Weight").floatValue = rooms[i].Weight;
            }
        }

        private static void SetMonsters(SerializedObject so, string layout, DungeonDirector.MonsterPlacement[] monsters)
        {
            SerializedProperty placements = so.FindProperty(layout + "Monsters");
            placements.arraySize = monsters.Length;

            for (int i = 0; i < monsters.Length; i++)
            {
                placements.GetArrayElementAtIndex(i).FindPropertyRelative("Point").objectReferenceValue = monsters[i].Point;
                placements.GetArrayElementAtIndex(i).FindPropertyRelative("Prefab").objectReferenceValue = monsters[i].Prefab;
            }
        }

        internal static GameObject Place(GameObject prefab, Transform parent, Vector3 localPosition, float yaw, bool isStatic = true)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            if (isStatic)
            {
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                    child.gameObject.isStatic = true;
            }

            return instance;
        }

        internal static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(DungeonContentBuilder.Prefab(name));
        }

        /// Props saved as prefabs that scenes place by name.
        private static void BuildPieces()
        {
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Pillar(), "Pillar");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Brazier(), "Brazier");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.WallTorch(), "WallTorch");
            DungeonPropBuilder.SavePrefab(Sconce("HallTorch", "Torch"), "HallTorch");
            DungeonPropBuilder.SavePrefab(Sconce("SanctumTorch", "Ornated Torch"), "SanctumTorch");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Table(), "Table");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.SkullPile(), "SkullPile");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.CandleCluster(), "CandleCluster");
        }

        /// A pack torch leaning out of the wall in an iron bracket: plate on the wall, an arm and a collar the shaft passes through.
        private static GameObject Sconce(string name, string torch)
        {
            Vector3 collar = new Vector3(0f, -0.08f, 0.25f);
            Mesh bracket = new DungeonMeshBuilder(1f)
                .Box(new Vector3(0f, 0f, 0.03f), new Vector3(0.16f, 0.32f, 0.06f))
                .Box(new Vector3(0f, collar.y, 0.14f), new Vector3(0.05f, 0.05f, 0.2f))
                .Box(collar, new Vector3(0.14f, 0.04f, 0.14f))
                .Save("SconceBracket");
            GameObject root = new GameObject(name);
            DungeonPropBuilder.MeshObject("Bracket", root.transform, bracket, DungeonPropBuilder.RustyMetal, default, default, false, false);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(DungeonMedievalBuilder.Load(torch), root.transform);
            instance.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            instance.transform.localPosition = collar - instance.transform.localRotation * Vector3.up * 0.3f;

            return root;
        }
    }
}
