using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Dungeon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Scripts.Editor.Battle
{
    /// Animation test ground: the bare character with the fighter controller and every weapon a player can hold, no network session.
    internal static class BattleAnimationTestSceneBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/AnimationEditor.unity";

        [MenuItem("Tools/Game/Battle/Build Animation Test Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Light light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            Volume volume = new GameObject("[Volume]").AddComponent<Volume>();
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{DungeonContentBuilder.ConfigsFolder}/SandboxVolume.asset");

            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Ground", null, new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(12f, 1f, 12f),
                AssetDatabase.LoadAssetAtPath<Material>($"{BattleEditorUtility.MaterialsFolder}/Ground.mat"));

            GameObject camera = new GameObject("[Camera]") { tag = "MainCamera" };
            camera.AddComponent<Camera>().nearClipPlane = 0.04f;
            camera.AddComponent<AudioListener>();
            camera.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            animator.applyRootMotion = false;

            GameObject system = new GameObject("[System]");
            AnimationTestView test = system.AddComponent<AnimationTestView>();
            SerializedObject so = new SerializedObject(test);
            BattleEditorUtility.Set(so, "_animator", animator);
            BattleEditorUtility.Set(so, "_camera", camera.GetComponent<Camera>());
            BattleEditorUtility.Set(so, "_body", AssetDatabase.LoadAssetAtPath<BodyConfig>($"{BattleEditorUtility.ConfigsFolder}/Body.asset"));
            BattleEditorUtility.Set(so, "_sockets", BattlePoseRig.CreateSockets(animator));
            // Bare hands and the combat configs of the weapon items in the game, with and without a shield.
            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DungeonContentBuilder.DatabasePath);
            WeaponItemConfig[] weaponItems = database.Items.OfType<WeaponItemConfig>().ToArray();
            BattleEditorUtility.Set(so, "_weapons", weaponItems.Select(item => item.Weapon).Concat(weaponItems.SelectMany(item => item.WeaponsWithShield))
                .Prepend(AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{BattleEditorUtility.ConfigsFolder}/{DungeonWeaponLibrary.Fists}.asset"))
                .Where(weapon => weapon != null)
                .Distinct()
                .ToArray());

            // Belt items the fighter carries in the hand instead of a weapon: drinks, bandages, throwables and tools.
            ItemConfig[] items = database.Items.Where(item => item.WorldModel != null && item.CanEquip(EquipSlot.Utility1)).ToArray();
            so.FindProperty("_items").arraySize = items.Length;

            for (int i = 0; i < items.Length; i++)
            {
                BattleEditorUtility.Set(so, $"_items.Array.data[{i}]._prefab", items[i].WorldModel);
                BattleEditorUtility.Set(so, $"_items.Array.data[{i}]._isDrink", items[i] is ConsumableItemConfig { IsDrink: true });
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject editor = new SerializedObject(system.AddComponent<AnimationEditorView>());
            BattleEditorUtility.Set(editor, "_test", test);
            BattleEditorUtility.Set(editor, "_animator", animator);
            BattleEditorUtility.Set(editor, "_camera", camera.GetComponent<Camera>());
            BattleEditorUtility.Set(editor, "_config", BattleEditorUtility.LoadOrCreate<AnimationEditConfig>(AnimationEditBaker.ConfigPath));
            editor.ApplyModifiedPropertiesWithoutUndo();
            AddSections(system, animator, camera.GetComponent<Camera>());

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[{nameof(BattleAnimationTestSceneBuilder)}] Scene built: {ScenePath}");
        }

        /// The start menu over the sections: the animation browser and editor on [System], the equipment fit editor; both hidden at start.
        public static void AddSections(GameObject system, Animator animator, Camera camera)
        {
            GameObject fit = new GameObject("[EquipmentFit]");
            SerializedObject so = new SerializedObject(fit.AddComponent<EquipmentFitView>());
            BattleEditorUtility.Set(so, "_animator", animator);
            BattleEditorUtility.Set(so, "_camera", camera);
            BattleEditorUtility.Set(so, "_pieces", AssetDatabase.LoadAssetAtPath<ArmorPieceSetConfig>($"{DungeonContentBuilder.ConfigsFolder}/ArmorPieces.asset"));
            ArmorVisual[] visuals = DungeonContentBuilder.FittedVisuals.Append(ArmorVisual.PeasantHead).ToArray();
            so.FindProperty("_visuals").arraySize = visuals.Length;

            for (int i = 0; i < visuals.Length; i++)
                so.FindProperty($"_visuals.Array.data[{i}]").enumValueFlag = (int)visuals[i];

            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(new GameObject("[Menu]").AddComponent<EditorMenuView>());
            (string Name, DisplayableView View)[] sections = { ("Animation Editor", system.AddComponent<EditorSectionView>()), ("Equipment Fit", fit.GetComponent<EquipmentFitView>()) };
            so.FindProperty("_sections").arraySize = sections.Length;

            for (int i = 0; i < sections.Length; i++)
            {
                BattleEditorUtility.Set(so, $"_sections.Array.data[{i}].Name", sections[i].Name);
                BattleEditorUtility.Set(so, $"_sections.Array.data[{i}].View", sections[i].View);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            system.SetActive(false);
            fit.SetActive(false);
        }
    }
}
