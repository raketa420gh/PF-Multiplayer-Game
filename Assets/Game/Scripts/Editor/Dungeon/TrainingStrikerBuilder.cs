using Fusion;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The two striking stands of the fencing hall (TrainingStrikerComponent): wooden frames with a sack for a body, a weapon of the
    /// game on a turning arm and a lever within reach of the spot the blow falls on. The player stands in front, along local +Z.
    internal static class TrainingStrikerBuilder
    {
        public const string Overhead = "StrikerOverhead";
        public const string Side = "StrikerSide";
        [MenuItem("Tools/Game/Dungeon/Hub/Build Training Strikers")]
        public static void Build()
        {
            BuildOverhead();
            BuildSide();
            AssetDatabase.SaveAssets();
            Fusion.Editor.NetworkProjectConfigUtilities.RebuildPrefabTable();
        }

        /// The arm comes down between two posts. The axle is low, so the weapon falls onto a raised guard before the head behind it.
        private static void BuildOverhead()
        {
            const float axle = 1f;
            GameObject root = new GameObject(Overhead);
            DungeonMeshBuilder frame = new DungeonMeshBuilder(1f)
                .Box(new Vector3(-0.32f, 0.8f, 0f), new Vector3(0.1f, 1.6f, 0.12f))
                .Box(new Vector3(0.32f, 0.8f, 0f), new Vector3(0.1f, 1.6f, 0.12f))
                .Box(new Vector3(-0.32f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.9f))
                .Box(new Vector3(0.32f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.9f))
                .Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.1f, 0.1f))
                .Box(new Vector3(0f, axle, 0f), new Vector3(0.8f, 0.06f, 0.06f));
            DungeonPropBuilder.MeshObject("Sack", root.transform, new DungeonMeshBuilder(1f).Cylinder(new Vector3(0f, 0.58f, 0f), 0.19f, 0.6f, 12, 0.16f).Save("StrikerOverheadSack"),
                Linen(), default, default, false, false);
            Finish(root, frame, "Zweihander", new Vector3(0f, axle, 0f), 0.4f, 1.8f, 1.2f, false, new Vector3(-0.95f, 0f, 0.3f), so =>
            {
                BattleEditorUtility.Set(so, "_axis", Vector3.right);
                BattleEditorUtility.Set(so, "_angles", new Vector2(-110f, 25f));
                BattleEditorUtility.Set(so, "_isReturning", true);
            }, (hitboxes, hitboxRoot, layer) =>
                BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Torso", HitZone.Torso, new Vector3(0f, 0.8f, 0f), new Vector3(0.36f, 0.8f, 0.18f), layer));
        }

        /// The arm turns on top of the post at the height of a head, where a guard is held, from one side to the other and back on the next pull.
        private static void BuildSide()
        {
            const float axle = 1.72f;
            GameObject root = new GameObject(Side);
            DungeonMeshBuilder frame = new DungeonMeshBuilder(1f)
                .Box(new Vector3(0f, 0.9f, 0f), new Vector3(0.1f, 1.8f, 0.1f))
                .Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.9f))
                .Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.1f, 0.12f));
            Mesh sack = new DungeonMeshBuilder(1f).Cylinder(new Vector3(0f, 1.1f, 0f), 0.17f, 0.8f, 12, 0.22f).Save("StrikerSideSack");
            DungeonPropBuilder.MeshObject("Sack", root.transform, sack, Linen(), default, default, false, false);
            Finish(root, frame, "ArmingSword", new Vector3(0f, axle, 0f), 0.85f, 1.64f, 1.35f, true, new Vector3(-2.1f, 0f, 0.5f), so =>
            {
                BattleEditorUtility.Set(so, "_axis", Vector3.up);
                BattleEditorUtility.Set(so, "_angles", new Vector2(-95f, 95f));
                BattleEditorUtility.Set(so, "_isReturning", false);
            }, (hitboxes, hitboxRoot, layer) =>
            {
                BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Torso", HitZone.Torso, new Vector3(0f, 1.16f, 0f), new Vector3(0.22f, 0.56f, 0.2f), layer);
                BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Legs", HitZone.Legs, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.3f, 0.12f), layer);
            });
        }

        /// The grip of the weapon sits this far from the axle on a wooden arm. A board on the floor marks how far in front the blow is meant to
        /// be met. A flat weapon turns with its edge sideways.
        private static void Finish(GameObject root, DungeonMeshBuilder frame, string weaponName, Vector3 axle, float grip, float tip, float distance, bool isFlat, Vector3 leverPlace,
            System.Action<SerializedObject> setup, System.Action<Transform, HitboxRoot, int> addHitboxes)
        {
            WeaponConfig weapon = AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{BattleEditorUtility.ConfigsFolder}/{weaponName}.asset");
            DungeonPropBuilder.MeshObject("Frame", root.transform, frame.Save($"{root.name}Frame"), DungeonPropBuilder.WoodPlanks, default, default, false, false);
            Mesh board = new DungeonMeshBuilder(1f).Box(new Vector3(0f, 0.01f, distance), new Vector3(0.7f, 0.02f, 0.4f)).Save($"{root.name}Board");
            DungeonPropBuilder.MeshObject("Board", root.transform, board, DungeonPropBuilder.WoodPlanks, default, default, false, false);

            Transform arm = BattleEditorUtility.CreateChild("Arm", root.transform, axle).transform;
            Mesh beam = new DungeonMeshBuilder(1f).Box(new Vector3(0f, 0f, grip * 0.5f), new Vector3(0.07f, 0.07f, grip + 0.14f)).Save($"{root.name}Beam");
            DungeonPropBuilder.MeshObject("Beam", arm, beam, DungeonPropBuilder.WoodPlanks, default, default, false, false);
            Transform blade = ((GameObject)PrefabUtility.InstantiatePrefab(weapon.Attachments[0].Prefab, arm)).transform;
            blade.SetLocalPositionAndRotation(Vector3.forward * grip, Quaternion.Euler(0f, 0f, isFlat ? 90f : 0f));

            GameObject lever = DungeonPropBuilder.Lever(out Transform handle);
            lever.transform.SetParent(root.transform, false);
            lever.transform.localPosition = leverPlace;
            DungeonContentBuilder.AddInteractCollider(lever, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 1.6f, 0.6f));

            DamageReceiverComponent receiver = DungeonContentBuilder.MakeTrainingTarget(root, addHitboxes);
            SerializedObject so = new SerializedObject(root.AddComponent<TrainingStrikerComponent>());
            BattleEditorUtility.Set(so, "_holdTime", 0.3f);
            BattleEditorUtility.Set(so, "_receiver", receiver);
            BattleEditorUtility.Set(so, "_weapon", weapon);
            BattleEditorUtility.Set(so, "_arm", arm);
            BattleEditorUtility.Set(so, "_handle", handle);
            BattleEditorUtility.Set(so, "_hitMask", (LayerMask)(1 << LayerMask.NameToLayer(BattleEditorUtility.HitboxLayer)));
            BattleEditorUtility.Set(so, "_reach", new Vector2(0.35f, tip));
            setup(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, DungeonContentBuilder.Prefab(root.name));
        }

        private static Material Linen()
        {
            return BattleEditorUtility.GetMaterial("Mannequin", new Color(0.78f, 0.7f, 0.56f), 0f, 0.15f);
        }
    }
}
