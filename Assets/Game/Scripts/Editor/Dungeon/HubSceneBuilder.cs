using System;
using System.Linq;
using Fusion;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Scripts.Editor.Dungeon
{
    /// Assembles HubScene, the winding tower over the Shaft the player walks between runs: the blockout prefab of the mockup, a closed
    /// hall lit by its fires, the Fusion bootstrap of a single-player session (a party plan replaces it), the director that gives every player a
    /// session and a body, and the UI whose pages open from the stations of the blockout.
    internal static class HubSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/HubScene.unity";
        public const string Title = SceneTravel.HubTitle;
        /// Share of physical and magical damage each dummy of the fencing hall ignores, by its spot in the blockout.
        private static readonly (string id, float reduction)[] s_dummies = { ("E2", 0f), ("E3", 0.5f) };

        /// Striking stands along the left wall of the fencing hall, facing the mirror: metres along the hall from its middle.
        private static readonly (string prefab, float along)[] s_strikers = { (TrainingStrikerBuilder.Side, -2.7f), (TrainingStrikerBuilder.Overhead, 1.1f) };

        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Camera camera = BuildAtmosphere();
            GameObject system = new GameObject("[System]");
            NetworkEvents events = system.AddComponent<NetworkEvents>();
            SerializedObject so = new SerializedObject(system.AddComponent<BattleBootstrapper>());
            BattleEditorUtility.Set(so, "_gameMode", GameMode.Single);
            BattleEditorUtility.Set(so, "_sessionName", "Hub");
            BattleEditorUtility.Set(so, "_playerCount", 1);
            so.ApplyModifiedPropertiesWithoutUndo();

            BattleInputPolling input = system.AddComponent<BattleInputPolling>();
            BattleEditorUtility.Set(input, "_networkEvents", events);
            BattleContext battle = system.AddComponent<BattleContext>();
            so = new SerializedObject(battle);
            BattleEditorUtility.Set(so, "_camera", camera);
            BattleEditorUtility.Set(so, "_input", input);
            BattleEditorUtility.Set(so, "_feedback", DungeonSceneBuilder.BuildFeedback(system.transform));
            so.ApplyModifiedPropertiesWithoutUndo();

            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DungeonContentBuilder.DatabasePath);
            DungeonContext context = system.AddComponent<DungeonContext>();
            so = new SerializedObject(context);
            BattleEditorUtility.Set(so, "_battle", battle);
            BattleEditorUtility.Set(so, "_items", database);
            BattleEditorUtility.Set(so, "_classes", DungeonSceneBuilder.LoadClasses());
            BattleEditorUtility.Set(so, "_config", AssetDatabase.LoadAssetAtPath<DungeonConfig>(DungeonContentBuilder.DungeonConfigPath));
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform blockout = ((GameObject)PrefabUtility.InstantiatePrefab(HubBlockoutBuilder.Load())).transform;
            Transform spawns = Child(blockout, HubBlockoutBuilder.Spawns);
            Transform dummies = Child(blockout, HubBlockoutBuilder.Dummies);
            Transform cell = Child(blockout, HubBlockoutBuilder.Mirror);
            BuildMirror("[Mirror]", cell.position, cell.rotation, new Vector2(0.9f, 1.9f), 0.15f, 8f);
            BuildHallMirror(Child(blockout, HubBlockoutBuilder.FencingHall).GetComponent<BoxCollider>());

            so = new SerializedObject(system.AddComponent<HubDirector>());
            BattleEditorUtility.Set(so, "_networkEvents", events);
            BattleEditorUtility.Set(so, "_sessionPrefab", DungeonSceneBuilder.LoadNetworkObject("PlayerSession"));
            BattleEditorUtility.Set(so, "_adventurerPrefab", DungeonSceneBuilder.LoadNetworkObject("Adventurer"));
            BattleEditorUtility.Set(so, "_dummyPrefab", DungeonSceneBuilder.LoadNetworkObject("TrainingDummy"));
            BattleEditorUtility.Set(so, "_arrivals", Enum.GetNames(typeof(HubArrival)).Select(name => Child(spawns, name)).ToArray());
            BattleEditorUtility.Set(so, "_gate", Child(spawns, "Gate"));
            BattleEditorUtility.Set(so, "_hall", Child(blockout, HubBlockoutBuilder.FencingHall).GetComponent<BoxCollider>());
            SerializedProperty dummyList = so.FindProperty("_dummies");
            dummyList.arraySize = s_dummies.Length;

            for (int i = 0; i < s_dummies.Length; i++)
            {
                dummyList.GetArrayElementAtIndex(i).FindPropertyRelative("Point").objectReferenceValue = Child(dummies, s_dummies[i].id);
                dummyList.GetArrayElementAtIndex(i).FindPropertyRelative("Reduction").floatValue = s_dummies[i].reduction;
            }

            PlaceStrikers(so.FindProperty("_strikers"), Child(blockout, HubBlockoutBuilder.FencingHall).GetComponent<BoxCollider>());
            so.ApplyModifiedPropertiesWithoutUndo();

            DungeonUiBuilder.BuildHubScene(new DungeonUiBuilder.Inputs
            {
                Context = context,
                Database = database,
                Camera = camera,
                PreviewRig = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonContentBuilder.Prefab("PreviewRig")),
                PieceSet = AssetDatabase.LoadAssetAtPath<ArmorPieceSetConfig>($"{DungeonContentBuilder.ConfigsFolder}/ArmorPieces.asset"),
                FloorMaps = new[] { AssetDatabase.LoadAssetAtPath<Texture2D>($"{DungeonMinimapBuilder.Folder}/Floor{MatchComponent.EntryFloor}.png") },
                ModuleNames = new string[0],
                Title = Title
            });
            DungeonSceneBuilder.BuildAudio(system, context);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            CharacterSelectSceneBuilder.OrderBuildSettings();
            Debug.Log($"[{nameof(HubSceneBuilder)}] Scene built: {ScenePath}");
        }

        /// No window and no sky: a dim cold fill, so the fires and the light of the Shaft (HubLifeBuilder) model the hall, and a denser
        /// grade than the dungeon's.
        private static Camera BuildAtmosphere()
        {
            Light fill = DungeonSceneBuilder.SetupLighting(1f, 0.012f);
            fill.intensity = 0.1f;
            RenderSettings.ambientSkyColor = new Color(0.15f, 0.18f, 0.25f);
            RenderSettings.ambientEquatorColor = new Color(0.13f, 0.15f, 0.21f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.14f, 0.2f);
            RenderSettings.fogColor = new Color(0.02f, 0.028f, 0.045f);
            RenderSettings.reflectionIntensity = 0.3f;
            string path = $"{DungeonContentBuilder.ConfigsFolder}/HubVolume.asset";
            DungeonSceneBuilder.BuildVolume(path, 0.75f);
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);

            if (profile.TryGet(out ColorAdjustments color))
            {
                color.contrast.value = 14f;
                color.saturation.value = 12f;
            }

            if (profile.TryGet(out Bloom bloom))
            {
                bloom.threshold.value = 0.9f;
                bloom.intensity.value = 0.6f;
            }

            EditorUtility.SetDirty(profile);

            return DungeonSceneBuilder.BuildCamera();
        }

        private static void PlaceStrikers(SerializedProperty list, BoxCollider hall)
        {
            const float wall = 0.9f;
            Transform root = new GameObject("[Strikers]").transform;
            list.arraySize = s_strikers.Length;

            for (int i = 0; i < s_strikers.Length; i++)
            {
                Transform point = BattleEditorUtility.CreateChild(s_strikers[i].prefab, root).transform;
                point.SetPositionAndRotation(hall.transform.TransformPoint(new Vector3(wall - hall.size.x * 0.5f, 0f, s_strikers[i].along)), hall.transform.rotation * Quaternion.Euler(0f, 90f, 0f));
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Point").objectReferenceValue = point;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Prefab").objectReferenceValue = DungeonSceneBuilder.LoadNetworkObject(s_strikers[i].prefab);
            }
        }

        /// A mirror over half of the fencing hall's right wall, to see one's own swings from the side. The hall's box runs to the
        /// middle of its walls.
        private static void BuildHallMirror(BoxCollider hall)
        {
            const float wall = 0.29f, height = 3f, bottom = 0.1f;
            Transform spot = hall.transform;
            Vector3 position = spot.TransformPoint(hall.center + new Vector3(hall.size.x * 0.5f - wall, -hall.size.y * 0.5f, 0f));
            BuildMirror("[Hall Mirror]", position, spot.rotation * Quaternion.Euler(0f, -90f, 0f), new Vector2(hall.size.z * 0.5f, height), bottom, 14f);
        }

        /// A mirror standing at this spot, facing along the rotation's forward: the one in the lodger's cell (F) hangs where the
        /// mockup has it (F5). Glass = MirrorComponent's quad (visible side along the root's forward), wooden frame around it.
        private static void BuildMirror(string name, Vector3 position, Quaternion rotation, Vector2 size, float bottom, float headDistance)
        {
            const float bar = 0.08f, depth = 0.06f;
            float width = size.x, height = size.y;
            Transform root = new GameObject(name).transform;
            root.SetPositionAndRotation(position, rotation);
            Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Dungeon/Catacomb/CatacombWood.mat");
            float middle = bottom + height * 0.5f;
            Frame("Bottom", new Vector3(0f, bottom - bar * 0.5f, 0f), new Vector3(width + 2f * bar, bar, depth));
            Frame("Top", new Vector3(0f, bottom + height + bar * 0.5f, 0f), new Vector3(width + 2f * bar, bar, depth));
            Frame("Left", new Vector3(-(width + bar) * 0.5f, middle, 0f), new Vector3(bar, height, depth));
            Frame("Right", new Vector3((width + bar) * 0.5f, middle, 0f), new Vector3(bar, height, depth));

            GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name = "Glass";
            UnityEngine.Object.DestroyImmediate(glass.GetComponent<Collider>());
            glass.transform.SetParent(root, false);
            glass.transform.SetLocalPositionAndRotation(new Vector3(0f, middle, depth * 0.5f - 0.01f), Quaternion.Euler(0f, 180f, 0f));
            glass.transform.localScale = new Vector3(width, height, 1f);
            Renderer surface = glass.GetComponent<Renderer>();
            surface.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Mirror.mat");
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorComponent mirror = root.gameObject.AddComponent<MirrorComponent>();
            BattleEditorUtility.Set(mirror, "_surface", surface);
            BattleEditorUtility.Set(mirror, "_headDistance", headDistance);

            void Frame(string part, Vector3 place, Vector3 scale)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Frame " + part;
                piece.transform.SetParent(root, false);
                piece.transform.localPosition = place + Vector3.forward * (depth * 0.5f);
                piece.transform.localScale = scale;
                piece.GetComponent<Renderer>().sharedMaterial = wood;
            }
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);

            return child != null ? child : throw new InvalidOperationException($"{parent.name} has no '{name}': rebuild the blockout (Tools/Game/Dungeon/Hub/Apply Mockup) or restore the child");
        }
    }
}
