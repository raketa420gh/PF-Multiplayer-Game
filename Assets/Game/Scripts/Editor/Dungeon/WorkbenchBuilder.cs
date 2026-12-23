using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Scripts.Editor.Dungeon
{
    /// Assets of the workbench (F2): the tuning asset with every weapon of the catalog and the panel it is drawn on.
    internal static class WorkbenchBuilder
    {
        private const string FeelPath = BattleEditorUtility.ConfigsFolder + "/GameFeel.asset";
        private const string UiFolder = "Assets/Game/UI/Workbench";

        /// Refreshes the weapon list; the tuning saved in the asset stays.
        [MenuItem("Tools/Game/Dungeon/Refresh Workbench")]
        public static GameFeelConfig BuildFeel()
        {
            GameFeelConfig feel = BattleEditorUtility.LoadOrCreate<GameFeelConfig>(FeelPath);
            SerializedObject so = new SerializedObject(feel);
            BattleEditorUtility.Set(so, "_combat", BattleEditorUtility.LoadOrCreate<CombatConfig>($"{BattleEditorUtility.ConfigsFolder}/Combat.asset"));
            BattleEditorUtility.Set(so, "_movement", AssetDatabase.LoadAssetAtPath<MovementConfig>($"{BattleEditorUtility.ConfigsFolder}/Movement.asset"));
            BattleEditorUtility.Set(so, "_weapons", AssetDatabase.LoadAssetAtPath<GameObject>(DungeonContentBuilder.Prefab("Adventurer")).GetComponent<CombatComponent>().Catalog);
            so.ApplyModifiedPropertiesWithoutUndo();

            return feel;
        }

        public static WorkbenchView Build(Transform root, DungeonContext context)
        {
            BattleEditorUtility.Set(context, "_feel", BuildFeel());
            WorkbenchView view = BattleEditorUtility.CreateChild("Workbench", root).AddComponent<WorkbenchView>();
            BattleEditorUtility.Set(view, "_context", context);
            BattleEditorUtility.Set(view, "_panel", BuildPanel());

            return view;
        }

        public static PanelSettings BuildPanel()
        {
            PanelSettings panel = BattleEditorUtility.LoadOrCreate<PanelSettings>($"{UiFolder}/WorkbenchPanel.asset");
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{UiFolder}/Workbench.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f;
            panel.sortingOrder = 100f;
            EditorUtility.SetDirty(panel);

            return panel;
        }
    }
}
