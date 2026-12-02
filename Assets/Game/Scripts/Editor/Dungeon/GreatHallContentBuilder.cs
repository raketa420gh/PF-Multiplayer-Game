using Fusion;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// Networked pieces first made for the Great Hall, spawned by the host at the rooms' markers: dust vents, collapsing slabs
    /// and the treasury's pile of gold.
    internal static class GreatHallContentBuilder
    {
        public const string Vent = "DustVent";
        public const string Collapse = "CollapsingSlab";
        public const string GoldPile = "GoldPile";

        public static void Build(LootTableConfig treasury)
        {
            BuildVent();
            BuildCollapse();
            BuildGoldPile(treasury);
        }

        private static LayerMask Victims => 1 << LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer);

        /// An iron grate breathing out the vein's ash: a burn of 4 every half second and a slowing cough while it does.
        private static void BuildVent()
        {
            GameObject root = new GameObject(Vent);
            DungeonMeshBuilder grate = new DungeonMeshBuilder(1f).Box(new Vector3(0f, 0.02f, 0f), new Vector3(1.4f, 0.04f, 1.4f));

            for (int i = 0; i < 5; i++)
                grate.Box(new Vector3(-0.56f + i * 0.28f, 0.07f, 0f), new Vector3(0.06f, 0.08f, 1.4f));

            DungeonPropBuilder.MeshObject("Grate", root.transform, grate.Save("DustVentGrate"), DungeonPropBuilder.RustyMetal, default, default, false, false);
            ParticleSystem dust = BattleEditorUtility.CreateChild("Dust", root.transform, Vector3.up * 0.1f).AddComponent<ParticleSystem>();
            dust.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.5f, 0.42f, 0.65f), new Color(0.4f, 0.36f, 0.3f, 0.5f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTime = 45f;
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.5f;
            ParticleSystemRenderer renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{DungeonPropBuilder.MaterialsFolder}/Smoke.mat");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            SerializedObject so = new SerializedObject(root.AddComponent<TrapComponent>());
            BattleEditorUtility.Set(so, "_kind", TrapKind.Vent);
            BattleEditorUtility.Set(so, "_damage", 4);
            BattleEditorUtility.Set(so, "_period", 8f);
            BattleEditorUtility.Set(so, "_activeTime", 1.5f);
            BattleEditorUtility.Set(so, "_tick", 0.5f);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(0.9f, 1.2f, 0.9f));
            BattleEditorUtility.Set(so, "_center", new Vector3(0f, 1.2f, 0f));
            BattleEditorUtility.Set(so, "_victimMask", Victims);
            BattleEditorUtility.Set(so, "_slowMagnitude", 20f);
            BattleEditorUtility.Set(so, "_slowDuration", 1f);
            BattleEditorUtility.Set(so, "_effect", dust);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, DungeonContentBuilder.Prefab(Vent));
        }

        /// A 4 × 2 m floor slab, its top at the root, that falls away under whoever steps on it.
        private static void BuildCollapse()
        {
            GameObject root = new GameObject(Collapse);
            Transform slab = BattleEditorUtility.CreateChild("Slab", root.transform).transform;
            Vector3 center = new Vector3(0f, -0.25f, 0f);
            Vector3 size = new Vector3(4f, 0.5f, 2f);
            DungeonPropBuilder.MeshObject("Floor", slab, new DungeonMeshBuilder(0.5f).Box(center, size).Save("CollapsingSlab"), DungeonPropBuilder.Flagstone, default, default, false, false);
            BoxCollider collider = slab.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
            DungeonPropBuilder.TagSurface(slab.gameObject, FootstepSurface.Rubble);

            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            SerializedObject so = new SerializedObject(root.AddComponent<CollapsingFloorComponent>());
            BattleEditorUtility.Set(so, "_slab", slab);
            BattleEditorUtility.Set(so, "_collider", collider);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(2f, 0.6f, 1f));
            BattleEditorUtility.Set(so, "_victimMask", Victims);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, DungeonContentBuilder.Prefab(Collapse));
        }

        /// A heap of coins and bars searched like a chest.
        private static void BuildGoldPile(LootTableConfig table)
        {
            GameObject root = new GameObject(GoldPile);
            DungeonMeshBuilder heap = new DungeonMeshBuilder(1f).Cylinder(new Vector3(0f, 0.3f, 0f), 0.8f, 0.6f, 18, 0.12f);
            System.Random random = new System.Random(7);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                heap.Box(new Vector3(Mathf.Sin(angle) * 0.75f, 0.05f, Mathf.Cos(angle) * 0.75f), new Vector3(0.3f, 0.1f, 0.14f + (float)random.NextDouble() * 0.05f));
            }

            DungeonPropBuilder.MeshObject("Gold", root.transform, heap.Save("GoldPile"), DungeonPropBuilder.Gold, default, default, false, false);
            BoxCollider body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.3f, 0f);
            body.size = new Vector3(1.6f, 0.6f, 1.6f);
            DungeonContentBuilder.SetupContainer(root, "Pile of Gold", table, null, default, false, 6, 4);
            DungeonContentBuilder.AddInteractCollider(root, body.center, body.size + new Vector3(0.2f, 0.2f, 0.2f));
            BattleContentBuilder.SavePrefab(root, DungeonContentBuilder.Prefab(GoldPile));
        }
    }
}
