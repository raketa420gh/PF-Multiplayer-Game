using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Scripts.Editor.Dungeon
{
    /// Small 3D models for consumables, utilities and treasures: used on the floor and rendered into inventory icons.
    internal static class DungeonItemModelBuilder
    {
        public const string Folder = DungeonPropBuilder.PrefabsFolder + "/Items";

        private const string MeshesFolder = "Assets/Game/Meshes/Dungeon/Items";

        private const float HandTorchLength = 0.6f;
        private const float HandTorchSlim = 0.6f;
        private const float TorchLightLift = 0.25f;
        private const string ModelsFolder = "Assets/Game/Models/Items";
        /// Syringe length, and on its normalized model: barrel radius, height of its axis and where along it the fist closes.
        private const float SerumLength = 0.24f;
        private const float SerumBarrel = 0.07f;
        private const float SerumAxis = 0.14f;
        private const float SerumGrip = 0.05f;
        private const float BandageLength = 0.12f;
        private const float BandageRadius = 0.25f;
        private const float FranciscaLength = 0.45f;
        private const float ThrowingKnifeLength = 0.3f;
        private const float CampfireKitLength = 0.32f;
        /// The francisca's haft comes as thick as a wrist: its share kept, and its middle on the model.
        private const float FranciscaSlim = 0.55f;
        private const float FranciscaHaft = -0.225f;

        public static GameObject Build(ItemDef def)
        {
            BattleEditorUtility.EnsureFolder(Folder);
            GameObject root = new GameObject("Item_" + Sanitize(def.Name));
            Transform parent = root.transform;

            switch (def.Kind)
            {
                case ItemKind.Consumable:
                    BuildConsumable(def, parent);
                    break;
                case ItemKind.Utility:
                    BuildUtility(def, parent);
                    break;
                case ItemKind.Treasure:
                    BuildTreasure(def, parent);
                    break;
                case ItemKind.Pouch:
                    BuildPouch(parent);
                    break;
                case ItemKind.Map:
                    BuildMap(parent);
                    break;
                default:
                    Object.DestroyImmediate(root);

                    return null;
            }

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{root.name}.prefab");
            Object.DestroyImmediate(root);

            return prefab;
        }

        private static void BuildConsumable(ItemDef def, Transform parent)
        {
            Material glass = Glass("Potion" + Sanitize(def.Name), def.Color);
            Material cork = BattleEditorUtility.GetMaterial("Cork", new Color(0.5f, 0.38f, 0.22f), 0f, 0.3f);
            Material cloth = BattleEditorUtility.GetMaterial("Linen", new Color(0.88f, 0.86f, 0.78f), 0f, 0.1f);

            switch (def.Effect)
            {
                // A brass-bound syringe lying flat (Tripo model: needle to +Z, finger rings across X): the fist closes round the
                // barrel, rings on top by the thumb, needle out of the little-finger side.
                case ConsumableEffect.HealInstant when def.Magnitude >= 100f:
                    Seat(HandItem.GripName, ModelOnFloor("MarrowSerum", parent, SerumLength, Vector3.zero), new Vector3(0f, SerumAxis - SerumBarrel, SerumGrip), Vector3.back, Vector3.right);
                    break;
                // A linen roll lying on its side (Tripo model: roll axis along Y), held upright in the fist, its end out by the thumb.
                case ConsumableEffect.HealInstant:
                    Seat(HandItem.GripName, ModelOnFloor("Bandage", parent, BandageLength, new Vector3(0f, 0f, 90f)), new Vector3(BandageRadius, 0.35f, 0.07f), Vector3.up, Vector3.forward);
                    break;
                case ConsumableEffect.Haste:
                    // A tankard held by its handle, the fingers between the handle and the mug.
                    Material wood = BattleEditorUtility.GetMaterial("DarkWood", new Color(0.22f, 0.14f, 0.08f));
                    Transform tankard = BattleEditorUtility.CreateChild("Model", parent, Vector3.zero).transform;
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Mug", tankard, new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(0.09f, 0.07f, 0.09f), wood);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Foam", tankard, new Vector3(0f, 0.142f, 0f), Vector3.zero, new Vector3(0.082f, 0.007f, 0.082f), cloth);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Handle", tankard, new Vector3(0.083f, 0.07f, 0f), Vector3.zero, new Vector3(0.018f, 0.066f, 0.018f), wood);

                    foreach (float y in new[] { 0.01f, 0.13f })
                        BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "HandleArm", tankard, new Vector3(0.06f, y, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.014f, 0.023f, 0.014f), wood);

                    Seat(HandItem.GripName, tankard, new Vector3(0.091f, 0.07f, 0.009f), Vector3.up, Vector3.left);
                    break;
                case ConsumableEffect.Light:
                    // The wall torch cut to a hand length and slimmed, sunk so the hand grips its lower third; it carries its own
                    // light, so the flame lights the dark in the hand and on the floor alike.
                    Transform slim = BattleEditorUtility.CreateChild("Slim", parent, Vector3.zero).transform;
                    slim.localScale = new Vector3(HandTorchSlim, 1f, HandTorchSlim);
                    Transform torch = DungeonMedievalBuilder.Model("Torch", slim).transform;
                    Bounds bounds = DungeonPropBuilder.Bounds(torch.gameObject);
                    float scale = HandTorchLength / bounds.size.y;
                    torch.localScale *= scale;
                    torch.localPosition = new Vector3(-bounds.center.x, -bounds.min.y - HandTorchLength * 0.3f / scale, -bounds.center.z) * scale;

                    // The head would shade its own shaft from the light above it.
                    foreach (Renderer renderer in torch.GetComponentsInChildren<Renderer>())
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                    Vector3 flame = Vector3.up * HandTorchLength * 0.68f;
                    DungeonPropBuilder.Flame(parent, flame, 0.5f);
                    // Well above the flame: right by it the torch head burns out white.
                    Light light = DungeonPropBuilder.PointLight(parent, flame + Vector3.up * TorchLightLift, new Color(1f, 0.65f, 0.3f), def.Magnitude, 3f, true, true);
                    light.shadows = LightShadows.Hard;
                    BattleEditorUtility.Set(light.GetUniversalAdditionalLightData(), "m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
                    break;
                default:
                    // The round body fills the fist, the neck comes out between the thumb and the forefinger.
                    Transform flask = BattleEditorUtility.CreateChild("Model", parent, Vector3.zero).transform;
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Flask", flask, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one * 0.08f, glass);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Neck", flask, new Vector3(0f, 0.094f, 0f), Vector3.zero, new Vector3(0.03f, 0.022f, 0.03f), glass);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Lip", flask, new Vector3(0f, 0.114f, 0f), Vector3.zero, new Vector3(0.037f, 0.004f, 0.037f), glass);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Cork", flask, new Vector3(0f, 0.124f, 0f), Vector3.zero, new Vector3(0.025f, 0.009f, 0.025f), cork);
                    Seat(HandItem.GripName, flask, new Vector3(0.036f, 0.045f, 0.01f), Vector3.up, Vector3.forward);
                    break;
            }
        }

        private static void BuildUtility(ItemDef def, Transform parent)
        {
            Material steel = BattleEditorUtility.GetMaterial("Steel", new Color(0.75f, 0.77f, 0.8f), 0.9f, 0.7f);
            Transform model;

            // Tripo models stand along +Y with their flat in XY: laid flat, head to +Z. Held by the end of the haft (knife: the
            // wrapped grip), head out of the thumb side, edge to the knuckles; the Tip goes into what the throw hits.
            switch (def.Utility)
            {
                // Francisca: haft at x -0.225, bit to +X with its edge at x 0.3 between y 0.45 and 0.95.
                case UtilityKind.ThrowingWeapon when def.Name.Contains("Axe"):
                    model = ModelOnFloor("Francisca", parent, FranciscaLength, new Vector3(90f, 0f, 0f));
                    model.GetComponentInChildren<MeshFilter>().sharedMesh = SlimFrancisca();
                    Seat(HandItem.GripName, model, new Vector3(FranciscaHaft, 0.2f, -0.035f), Vector3.up, Vector3.right);
                    Seat(WorldItemComponent.TipName, model, new Vector3(0.3f, 0.72f, 0f), Vector3.right, Vector3.up);
                    break;
                // Throwing knife: ring pommel at y 0, wrapped grip y 0.1–0.45, double-edged leaf blade to the point at y 1.
                case UtilityKind.ThrowingWeapon:
                    model = ModelOnFloor("ThrowingKnife", parent, ThrowingKnifeLength, new Vector3(90f, 0f, 0f));
                    Seat(HandItem.GripName, model, new Vector3(-0.03f, 0.28f, -0.025f), Vector3.up, Vector3.right);
                    Seat(WorldItemComponent.TipName, model, new Vector3(0f, 1f, 0f), Vector3.up, Vector3.right);
                    break;
                // A bundle of sticks tied round the middle (Tripo model: along Z), held by the waist above the rope.
                case UtilityKind.Campfire:
                    model = ModelOnFloor("CampfireKit", parent, CampfireKitLength, Vector3.zero);
                    Seat(HandItem.GripName, model, new Vector3(0.06f, 0.33f, 0.05f), Vector3.forward, Vector3.right);
                    break;
                case UtilityKind.Lockpick:
                    model = BattleEditorUtility.CreateChild("Model", parent, new Vector3(0f, 0.003f, 0f)).transform;
                    model.localRotation = Quaternion.Euler(0f, 30f, 0f);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Pick", model, Vector3.zero, Vector3.zero, new Vector3(0.005f, 0.005f, 0.16f), steel);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Hook", model, new Vector3(0.01f, 0f, 0.0775f), Vector3.zero, new Vector3(0.02f, 0.005f, 0.005f), steel);
                    Seat(HandItem.GripName, model, new Vector3(-0.016f, -0.01f, -0.03f), Vector3.forward, Vector3.up);
                    break;
            }
        }

        /// An item model from Models/Items/{name}: scaled to `length` on its longest side, turned by `euler` and set on the floor.
        private static Transform ModelOnFloor(string name, Transform parent, float length, Vector3 euler)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsFolder}/{name}/{name}.fbx");
            Transform model = ((GameObject)PrefabUtility.InstantiatePrefab(source, parent)).transform;
            Vector3 size = source.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
            model.localRotation = Quaternion.Euler(euler);
            model.localScale = Vector3.one * length / Mathf.Max(size.x, size.y, size.z);
            Bounds bounds = DungeonPropBuilder.Bounds(model.gameObject);
            model.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

            return model;
        }

        /// The francisca's mesh with a haft a hand closes round: slim up to the bit, easing into the eye of the head.
        private static Mesh SlimFrancisca()
        {
            MeshFilter filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsFolder}/Francisca/Francisca.fbx").GetComponentInChildren<MeshFilter>();

            return BattleWeaponPrefabBuilder.Reshape(filter, MeshesFolder, "Francisca", point =>
            {
                float factor = point.x < -0.13f ? Mathf.Lerp(FranciscaSlim, 1f, Mathf.InverseLerp(0.4f, 0.58f, point.y)) : 1f;

                return new Vector3(FranciscaHaft + (point.x - FranciscaHaft) * factor, point.y, point.z * factor);
            });
        }

        /// A child of the item beside its model at `point` on the model, its z and y along the model's `forward` and `up`: the Grip
        /// (see HandItem; forward = thumb, up = knuckles) or the Tip of a thrown weapon (see WorldItemComponent).
        private static void Seat(string name, Transform model, Vector3 point, Vector3 forward, Vector3 up)
        {
            Transform seat = BattleEditorUtility.CreateChild(name, model.parent, model.parent.InverseTransformPoint(model.TransformPoint(point))).transform;
            seat.rotation = model.rotation * Quaternion.LookRotation(forward, up);
        }

        /// Worn leather belt pouch: a flat body, a flap over its top and a strap loop behind.
        private static void BuildPouch(Transform parent)
        {
            Material leather = BattleEditorUtility.GetMaterial("WornLeather", new Color(0.36f, 0.24f, 0.13f), 0f, 0.2f);
            Material dark = BattleEditorUtility.GetMaterial("Leather", new Color(0.25f, 0.15f, 0.08f));
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Body", parent, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.14f, 0.12f, 0.06f), leather);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Flap", parent, new Vector3(0f, 0.105f, 0.032f), new Vector3(-12f, 0f, 0f), new Vector3(0.145f, 0.06f, 0.012f), dark);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Strap", parent, new Vector3(0f, 0.08f, -0.034f), Vector3.zero, new Vector3(0.05f, 0.1f, 0.008f), dark);
        }

        /// A sheet of parchment between its two rolled ends, inked with a few passages, rooms and a red cross. It faces +Z,
        /// the side the icon is rendered from; a map never lies on the floor.
        private static void BuildMap(Transform parent)
        {
            Material sheet = BattleEditorUtility.GetMaterial("MapSheet", new Color(0.86f, 0.78f, 0.6f), 0f, 0.1f);
            Material roll = BattleEditorUtility.GetMaterial("MapRoll", new Color(0.72f, 0.62f, 0.44f), 0f, 0.1f);
            Material wood = BattleEditorUtility.GetMaterial("DarkWood", new Color(0.22f, 0.14f, 0.08f));
            Material ink = BattleEditorUtility.GetMaterial("MapInk", new Color(0.2f, 0.14f, 0.1f), 0f, 0.1f);
            Material mark = BattleEditorUtility.GetMaterial("MapMark", new Color(0.7f, 0.12f, 0.1f), 0f, 0.1f);
            const float face = 0.004f;
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Sheet", parent, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(0.15f, 0.22f, 0.004f), sheet);

            foreach (float y in new[] { 0.035f, 0.265f })
            {
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Roll", parent, new Vector3(0f, y, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.03f, 0.082f, 0.03f), roll);

                foreach (float x in new[] { -0.09f, 0.09f })
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Knob", parent, new Vector3(x, y, 0f), Vector3.zero, Vector3.one * 0.024f, wood);
            }

            // Passages (lines) and rooms (blocks), as on the floor map.
            foreach ((float x, float y, float width, float height) in new[]
                     {
                         (-0.035f, 0.15f, 0.007f, 0.13f), (0.005f, 0.2f, 0.08f, 0.007f), (0.01f, 0.105f, 0.09f, 0.007f),
                         (0.04f, 0.2f, 0.034f, 0.034f), (-0.035f, 0.085f, 0.04f, 0.034f), (-0.035f, 0.215f, 0.03f, 0.026f)
                     })
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Ink", parent, new Vector3(x, y, face), Vector3.zero, new Vector3(width, height, 0.002f), ink);

            foreach (float turn in new[] { -45f, 45f })
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Cross", parent, new Vector3(0.042f, 0.135f, face), new Vector3(0f, 0f, turn), new Vector3(0.036f, 0.008f, 0.003f), mark);
        }

        /// A drawstring pouch, a tied sack with coins spilt at its foot, an iron-bound strongbox with a round lid.
        private static void BuildPurse(ItemDef def, Transform parent, Material gold)
        {
            Material cord = BattleEditorUtility.GetMaterial("Cord", new Color(0.5f, 0.42f, 0.3f), 0f, 0.15f);

            if (def.Width >= 3)
            {
                Material wood = BattleEditorUtility.GetMaterial("DarkWood", new Color(0.22f, 0.14f, 0.08f));
                Material iron = BattleEditorUtility.GetMaterial("Iron", new Color(0.3f, 0.3f, 0.32f), 0.85f, 0.45f);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Box", parent, new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(0.34f, 0.14f, 0.2f), wood);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Lid", parent, new Vector3(0f, 0.14f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.2f, 0.17f, 0.2f), wood);

                foreach (float x in new[] { -0.12f, 0.12f })
                {
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Band", parent, new Vector3(x, 0.07f, 0f), Vector3.zero, new Vector3(0.025f, 0.142f, 0.206f), iron);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "LidBand", parent, new Vector3(x, 0.14f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.206f, 0.0125f, 0.206f), iron);
                }

                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Lock", parent, new Vector3(0f, 0.12f, 0.104f), Vector3.zero, new Vector3(0.05f, 0.06f, 0.012f), gold);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Keyhole", parent, new Vector3(0f, 0.115f, 0.111f), Vector3.zero, new Vector3(0.008f, 0.02f, 0.004f), iron);

                return;
            }

            bool isSack = def.Width >= 2;
            float size = isSack ? 0.22f : 0.1f;
            Material leather = isSack ? BattleEditorUtility.GetMaterial("SackCloth", new Color(0.46f, 0.36f, 0.24f), 0f, 0.1f)
                : BattleEditorUtility.GetMaterial("Leather", new Color(0.25f, 0.15f, 0.08f));
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Body", parent, new Vector3(0f, size * 0.5f, 0f), Vector3.zero, new Vector3(size, size * 1.05f, size * 0.92f), leather);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Neck", parent, new Vector3(0f, size * 1.08f, 0f), Vector3.zero, new Vector3(size * 0.36f, size * 0.1f, size * 0.36f), leather);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Ruffle", parent, new Vector3(0f, size * 1.25f, 0f), Vector3.zero, new Vector3(size * 0.55f, size * 0.24f, size * 0.55f), leather);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Tie", parent, new Vector3(0f, size * 1.1f, 0f), Vector3.zero, new Vector3(size * 0.42f, size * 0.03f, size * 0.42f), cord);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "TieEnd", parent, new Vector3(size * 0.2f, size * 0.95f, size * 0.18f), new Vector3(0f, 30f, 25f), new Vector3(size * 0.03f, size * 0.3f, size * 0.03f), cord);

            if (!isSack)
                return;

            System.Random random = new System.Random(5);

            for (int i = 0; i < 6; i++)
            {
                Vector3 position = new Vector3(((float)random.NextDouble() - 0.5f) * 0.2f, 0.004f + (i % 2) * 0.005f, 0.1f + (float)random.NextDouble() * 0.06f);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Coin" + i, parent, position, new Vector3((float)random.NextDouble() * 20f, random.Next(0, 90), 0f), new Vector3(0.05f, 0.004f, 0.05f), gold);
            }
        }

        private static void BuildTreasure(ItemDef def, Transform parent)
        {
            Material gold = BattleEditorUtility.GetMaterial("GoldMetal", new Color(1f, 0.8f, 0.3f), 1f, 0.85f);
            Material silver = BattleEditorUtility.GetMaterial("SilverMetal", new Color(0.85f, 0.86f, 0.9f), 1f, 0.85f);
            Material metal = def.Name.Contains("Silver") ? silver : gold;

            if (def.CoinCapacity > 0)
            {
                BuildPurse(def, parent, gold);

                return;
            }

            if (BuildValuable(def, parent, metal))
                return;

            // A heart of pale glowing crystal: a square on its corner and a lobe on each of its upper sides. It glows weaker
            // than the altar's orb, or the icon would be a flat white patch.
            if (def.Name == DungeonItemLibrary.SoulHeart)
            {
                const float side = 0.12f;
                float lobe = side / (2f * Mathf.Sqrt(2f));
                Material glow = DungeonPropBuilder.Emissive("SoulHeart", new Color(0.6f, 0.78f, 1f), 0.4f);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Point", parent, new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0f, 45f), new Vector3(side, side, 0.08f), glow);

                foreach (float x in new[] { -lobe, lobe })
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Lobe", parent, new Vector3(x, 0.1f + lobe, 0f), Vector3.zero, new Vector3(side, side, 0.09f), glow);

                return;
            }

            if (def.Name.Contains("Coin"))
            {
                int count = def.Name.Contains("Chest") ? 0 : def.Name.Contains("Bag") ? 0 : 7;

                if (def.Name.Contains("Purse") || def.Name.Contains("Bag"))
                {
                    float size = def.Name.Contains("Bag") ? 0.22f : 0.14f;
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Sack", parent, new Vector3(0f, size * 0.5f, 0f), Vector3.zero, new Vector3(size, size * 0.9f, size), BattleEditorUtility.GetMaterial("Leather", new Color(0.25f, 0.15f, 0.08f)));
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Tie", parent, new Vector3(0f, size * 0.95f, 0f), Vector3.zero, new Vector3(size * 0.35f, 0.01f, size * 0.35f), gold);

                    return;
                }

                System.Random random = new System.Random(3);

                for (int i = 0; i < count; i++)
                {
                    Vector3 position = new Vector3(((float)random.NextDouble() - 0.5f) * 0.12f, 0.008f + i * 0.006f, ((float)random.NextDouble() - 0.5f) * 0.12f);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Coin" + i, parent, position, new Vector3(0f, random.Next(0, 90), 0f), new Vector3(0.05f, 0.004f, 0.05f), gold);
                }

                return;
            }

            if (def.Name.Contains("Crown"))
            {
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Band", parent, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(0.2f, 0.03f, 0.2f), metal);

                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f * Mathf.Deg2Rad;
                    Vector3 position = new Vector3(Mathf.Cos(angle) * 0.09f, 0.09f, Mathf.Sin(angle) * 0.09f);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Point" + i, parent, position, new Vector3(0f, -i * 60f, 45f), new Vector3(0.035f, 0.035f, 0.012f), metal);
                }

                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Jewel", parent, new Vector3(0.1f, 0.035f, 0f), new Vector3(45f, 0f, 45f), Vector3.one * 0.03f, Glass("GemRuby", new Color(0.95f, 0.2f, 0.25f)));

                return;
            }

            if (def.Name.Contains("Ore"))
            {
                Material rock = BattleEditorUtility.GetMaterial("OreRock", new Color(0.32f, 0.3f, 0.28f), 0f, 0.2f);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Rock", parent, new Vector3(0f, 0.06f, 0f), new Vector3(20f, 35f, 10f), new Vector3(0.14f, 0.11f, 0.12f), rock);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Chip", parent, new Vector3(0.06f, 0.035f, 0.05f), new Vector3(-15f, 60f, 25f), new Vector3(0.07f, 0.06f, 0.06f), rock);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "VeinA", parent, new Vector3(-0.02f, 0.1f, 0.02f), new Vector3(20f, 35f, 10f), new Vector3(0.06f, 0.05f, 0.05f), metal);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "VeinB", parent, new Vector3(0.05f, 0.07f, -0.03f), new Vector3(40f, 10f, 30f), new Vector3(0.04f, 0.04f, 0.04f), metal);

                return;
            }

            if (def.Name.Contains("Necklace"))
            {
                Material pearl = BattleEditorUtility.GetMaterial("Pearl", new Color(0.95f, 0.93f, 0.88f), 0.1f, 0.85f);

                for (int i = 0; i < 12; i++)
                {
                    float angle = i * 30f * Mathf.Deg2Rad;
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Pearl" + i, parent, new Vector3(Mathf.Cos(angle) * 0.08f, 0.015f, Mathf.Sin(angle) * 0.1f), Vector3.zero, Vector3.one * 0.03f, pearl);
                }

                return;
            }

            if (def.Name.Contains("Bolt"))
            {
                Material wood = BattleEditorUtility.GetMaterial("BowWood", new Color(0.4f, 0.26f, 0.13f));
                Material steel = BattleEditorUtility.GetMaterial("Steel", new Color(0.75f, 0.77f, 0.8f), 0.9f, 0.7f);

                for (int i = 0; i < 4; i++)
                {
                    Vector3 position = new Vector3((i - 1.5f) * 0.025f, 0.012f, 0f);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Shaft" + i, parent, position, new Vector3(90f, 0f, 0f), new Vector3(0.012f, 0.1f, 0.012f), wood);
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Head" + i, parent, position + new Vector3(0f, 0f, 0.11f), new Vector3(0f, 45f, 0f), new Vector3(0.018f, 0.012f, 0.018f), steel);
                }

                return;
            }

            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Scroll", parent, new Vector3(0f, 0.03f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.12f, 0.05f), BattleEditorUtility.GetMaterial("Parchment", new Color(0.85f, 0.75f, 0.5f), 0f, 0.15f));
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Ribbon", parent, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(0.055f, 0.055f, 0.03f), BattleEditorUtility.GetMaterial("ClothRibbon", new Color(0.6f, 0.1f, 0.1f), 0f, 0.2f));
        }

        /// Tableware, gems, jewelry and raw materials; false when the item is none of them.
        private static bool BuildValuable(ItemDef def, Transform parent, Material metal)
        {
            Material wax = BattleEditorUtility.GetMaterial("Linen", new Color(0.88f, 0.86f, 0.78f), 0f, 0.1f);
            Material iron = BattleEditorUtility.GetMaterial("IronMetal", new Color(0.42f, 0.43f, 0.45f), 0.85f, 0.45f);
            string name = def.Name;

            if (name is "Ruby" or "Emerald" or "Sapphire" or "Diamond")
            {
                // A brilliant cut: pavilion point down, girdle, crown and table.
                GameObject gem = Lathe("ItemGemCut" + (name == "Diamond" ? 12 : 8), parent, Vector3.zero, Vector3.zero, Glass("Gem" + name, def.Color), name == "Diamond" ? 12 : 8, true,
                    new(0f, 0f), new(0.03f, 0.026f), new(0.03f, 0.03f), new(0.019f, 0.042f), new(0f, 0.042f));
                gem.transform.localScale = name == "Emerald" ? new Vector3(1f, 1f, 0.7f) : Vector3.one;

                return true;
            }

            if (name is "Tiger's Eye" or "Agate")
            {
                Material stone = BattleEditorUtility.GetMaterial("Gem" + Sanitize(name), def.Color, 0.05f, 0.85f);
                Lathe("ItemCabochon", parent, Vector3.zero, Vector3.zero, stone, 20, false,
                    new(0f, 0f), new(0.026f, 0f), new(0.028f, 0.004f), new(0.025f, 0.012f), new(0.017f, 0.019f), new(0f, 0.022f)).transform.localScale = new Vector3(1f, 1f, 0.75f);

                return true;
            }

            if (name.Contains("Goblet"))
            {
                Lathe("ItemGoblet", parent, Vector3.zero, Vector3.zero, metal, 24, false,
                    new(0f, 0f), new(0.04f, 0f), new(0.04f, 0.008f), new(0.012f, 0.02f), new(0.01f, 0.05f), new(0.03f, 0.07f), new(0.045f, 0.1f), new(0.05f, 0.14f),
                    new(0.046f, 0.14f), new(0.042f, 0.105f), new(0.026f, 0.08f), new(0f, 0.075f));

                return true;
            }

            if (name.Contains("Chalice"))
            {
                Lathe("ItemChalice", parent, Vector3.zero, Vector3.zero, metal, 24, false,
                    new(0f, 0f), new(0.045f, 0f), new(0.045f, 0.006f), new(0.03f, 0.012f), new(0.012f, 0.03f), new(0.009f, 0.05f), new(0.016f, 0.06f), new(0.009f, 0.07f),
                    new(0.01f, 0.085f), new(0.035f, 0.1f), new(0.05f, 0.13f), new(0.052f, 0.17f), new(0.047f, 0.17f), new(0.044f, 0.135f), new(0.025f, 0.11f), new(0f, 0.105f));

                return true;
            }

            if (name.Contains("Candelabrum"))
            {
                Lathe("ItemCandelabrumStem", parent, Vector3.zero, Vector3.zero, metal, 24, false,
                    new(0f, 0f), new(0.07f, 0f), new(0.07f, 0.01f), new(0.045f, 0.02f), new(0.015f, 0.035f), new(0.011f, 0.12f), new(0.018f, 0.13f), new(0.011f, 0.14f),
                    new(0.011f, 0.2f), new(0f, 0.2f));

                foreach (float side in new[] { -1f, 1f })
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Arm", parent, new Vector3(side * 0.05f, 0.17f, 0f), new Vector3(0f, 0f, -side * 68f), new Vector3(0.016f, 0.054f, 0.016f), metal);

                foreach (Vector3 cup in new[] { new Vector3(0f, 0.2f, 0f), new Vector3(-0.1f, 0.19f, 0f), new Vector3(0.1f, 0.19f, 0f) })
                    Candle(parent, cup, metal, wax);

                return true;
            }

            if (name.Contains("Candlestick"))
            {
                Lathe("ItemCandlestick", parent, Vector3.zero, Vector3.zero, metal, 24, false,
                    new(0f, 0f), new(0.05f, 0f), new(0.05f, 0.008f), new(0.035f, 0.016f), new(0.012f, 0.025f), new(0.01f, 0.09f), new(0.016f, 0.1f), new(0.01f, 0.11f),
                    new(0.01f, 0.13f), new(0f, 0.13f));
                Candle(parent, new Vector3(0f, 0.13f, 0f), metal, wax);

                return true;
            }

            if (name.Contains("Jug"))
            {
                Lathe("ItemJug", parent, Vector3.zero, Vector3.zero, metal, 24, false,
                    new(0f, 0f), new(0.045f, 0f), new(0.05f, 0.01f), new(0.065f, 0.05f), new(0.066f, 0.08f), new(0.055f, 0.12f), new(0.03f, 0.15f), new(0.026f, 0.17f),
                    new(0.034f, 0.2f), new(0.03f, 0.2f), new(0.022f, 0.17f), new(0f, 0.165f));
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Spout", parent, new Vector3(0.034f, 0.195f, 0f), new Vector3(0f, 0f, -30f), new Vector3(0.03f, 0.006f, 0.022f), metal);
                Ring("ItemJugHandle", parent, new Vector3(-0.058f, 0.13f, 0f), new Vector3(90f, 0f, 0f), metal, 0.04f, 0.007f).transform.localScale = new Vector3(0.75f, 1f, 1.3f);

                return true;
            }

            if (name.Contains("Fork") || name.Contains("Spoon"))
            {
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Handle", parent, new Vector3(0f, 0.002f, -0.04f), Vector3.zero, new Vector3(0.014f, 0.004f, 0.11f), metal);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "HandleEnd", parent, new Vector3(0f, 0.002f, -0.095f), Vector3.zero, new Vector3(0.026f, 0.002f, 0.03f), metal);

                if (name.Contains("Spoon"))
                {
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Bowl", parent, new Vector3(0f, 0.006f, 0.045f), Vector3.zero, new Vector3(0.04f, 0.012f, 0.055f), metal);

                    return true;
                }

                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Neck", parent, new Vector3(0f, 0.002f, 0.025f), Vector3.zero, new Vector3(0.026f, 0.004f, 0.025f), metal);

                for (int i = -1; i <= 1; i++)
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Tine", parent, new Vector3(i * 0.009f, 0.002f, 0.058f), Vector3.zero, new Vector3(0.005f, 0.004f, 0.045f), metal);

                return true;
            }

            if (name.Contains("Chain"))
            {
                // Links laid in a loop, every other one standing on its edge.
                const int Links = 18;

                for (int i = 0; i < Links; i++)
                {
                    float angle = i * 360f / Links;
                    Vector3 position = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 0.06f, 0.004f, Mathf.Sin(angle * Mathf.Deg2Rad) * 0.06f);
                    Ring("ItemChainLink", parent, position, new Vector3(i % 2 * 90f, -(angle + 90f), 0f), metal, 0.007f, 0.0018f).transform.localScale = new Vector3(1.6f, 1f, 1f);
                }

                return true;
            }

            if (name.Contains("Bracelet"))
            {
                Ring("ItemBracelet", parent, new Vector3(0f, 0.007f, 0f), Vector3.zero, metal, 0.038f, 0.007f);

                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f * Mathf.Deg2Rad;
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Bead", parent, new Vector3(Mathf.Cos(angle) * 0.044f, 0.007f, Mathf.Sin(angle) * 0.044f), Vector3.zero, Vector3.one * 0.011f, metal);
                }

                return true;
            }

            if (name.Contains("Ingot"))
            {
                Material bar = name.Contains("Metal") ? iron : metal;
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Bar", parent, new Vector3(0f, 0.025f, 0f), Vector3.zero, new Vector3(0.1f, 0.05f, 0.22f), bar);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Top", parent, new Vector3(0f, 0.055f, 0f), Vector3.zero, new Vector3(0.07f, 0.012f, 0.19f), bar);

                return true;
            }

            if (name.Contains("Leather") || name.Contains("Cloth"))
            {
                bool isLeather = name.Contains("Leather");
                Material sheet = BattleEditorUtility.GetMaterial(Sanitize(name), def.Color, 0f, isLeather ? 0.35f : 0.05f);
                Material tie = BattleEditorUtility.GetMaterial("Cord", new Color(0.3f, 0.22f, 0.14f), 0f, 0.1f);

                if (name.Contains("Scraps"))
                {
                    // Torn offcuts in a loose heap.
                    for (int i = 0; i < 3; i++)
                        BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Scrap" + i, parent, new Vector3((i - 1) * 0.025f, 0.004f + i * 0.005f, (i % 2) * 0.02f), new Vector3(i * 4f, i * 55f + 10f, -i * 3f),
                            new Vector3(0.07f - i * 0.01f, isLeather ? 0.005f : 0.003f, 0.05f + i * 0.008f), sheet);

                    return true;
                }

                if (name.Contains("Simple"))
                {
                    // A hide rolled up, or a cloth folded in a stack, tied with a cord.
                    if (isLeather)
                        BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Roll", parent, new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.07f, 0.06f), sheet);
                    else
                    {
                        for (int i = 0; i < 3; i++)
                            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Fold" + i, parent, new Vector3(0f, 0.007f + i * 0.013f, 0f), new Vector3(0f, i * 4f - 4f, 0f), new Vector3(0.12f, 0.012f, 0.09f), sheet);
                    }

                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Cord", parent, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(0.012f, 0.064f, isLeather ? 0.064f : 0.094f), tie);

                    return true;
                }

                // Thick hides folded in a heavy stack; sturdy cloth wound on a bolt.
                if (isLeather)
                {
                    for (int i = 0; i < 3; i++)
                        BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Hide" + i, parent, new Vector3(0f, 0.01f + i * 0.02f, 0f), new Vector3(0f, i * 5f - 5f, 0f), new Vector3(0.12f, 0.019f, 0.2f), sheet);

                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Cord", parent, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(0.124f, 0.064f, 0.012f), tie);

                    return true;
                }

                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Bolt", parent, new Vector3(0f, 0.04f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.08f, 0.1f, 0.08f), sheet);

                foreach (float z in new[] { -0.06f, 0.06f })
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Band", parent, new Vector3(0f, 0.04f, z), new Vector3(90f, 0f, 0f), new Vector3(0.083f, 0.006f, 0.083f), tie);

                return true;
            }

            if (name.Contains("Metal Scraps"))
            {
                // Bent offcuts, a broken rivet plate and a nail.
                (Vector3 position, Vector3 euler, Vector3 scale)[] pieces =
                {
                    (new Vector3(-0.02f, 0.006f, 0f), new Vector3(0f, 20f, 8f), new Vector3(0.07f, 0.008f, 0.04f)),
                    (new Vector3(0.025f, 0.012f, 0.015f), new Vector3(25f, -35f, 0f), new Vector3(0.05f, 0.006f, 0.03f)),
                    (new Vector3(0.005f, 0.016f, -0.025f), new Vector3(-10f, 70f, 30f), new Vector3(0.04f, 0.01f, 0.025f)),
                    (new Vector3(0.03f, 0.004f, -0.03f), new Vector3(0f, 50f, 90f), new Vector3(0.006f, 0.06f, 0.006f))
                };

                foreach ((Vector3 position, Vector3 euler, Vector3 scale) in pieces)
                    BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Scrap", parent, position, euler, scale, iron);

                return true;
            }

            if (name.Contains("Bottle"))
            {
                Lathe("ItemBottle", parent, Vector3.zero, Vector3.zero, Glass("BottleGlass", def.Color), 20, false,
                    new(0f, 0f), new(0.035f, 0f), new(0.038f, 0.008f), new(0.038f, 0.09f), new(0.03f, 0.11f), new(0.012f, 0.13f), new(0.011f, 0.17f), new(0.014f, 0.175f),
                    new(0.014f, 0.18f), new(0.009f, 0.18f), new(0.009f, 0.13f), new(0.032f, 0.1f), new(0.033f, 0.012f), new(0f, 0.012f));

                return true;
            }

            return false;
        }

        /// Drip pan and a candle standing in it, from the cup's bottom up.
        private static void Candle(Transform parent, Vector3 bottom, Material metal, Material wax)
        {
            Lathe("ItemCandleCup", parent, bottom, Vector3.zero, metal, 20, false,
                new(0f, 0f), new(0.012f, 0f), new(0.01f, 0.012f), new(0.028f, 0.022f), new(0.028f, 0.028f), new(0f, 0.028f));
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Candle", parent, bottom + new Vector3(0f, 0.065f, 0f), Vector3.zero, new Vector3(0.022f, 0.038f, 0.022f), wax);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Wick", parent, bottom + new Vector3(0f, 0.107f, 0f), Vector3.zero, new Vector3(0.002f, 0.004f, 0.002f),
                BattleEditorUtility.GetMaterial("Wick", new Color(0.08f, 0.07f, 0.06f), 0f, 0.1f));
        }

        /// Torus lying in the XZ plane: a circle of the tube turned around Y.
        private static GameObject Ring(string mesh, Transform parent, Vector3 position, Vector3 euler, Material material, float radius, float tube)
        {
            const int Sides = 8;
            Vector2[] profile = new Vector2[Sides + 1];

            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * Mathf.PI * 2f / Sides;
                profile[i] = new Vector2(radius + Mathf.Cos(angle) * tube, Mathf.Sin(angle) * tube);
            }

            return Lathe(mesh, parent, position, euler, material, 16, false, profile);
        }

        /// Surface of revolution around Y from a (radius, height) profile running bottom up; faceted ones get flat faces.
        private static GameObject Lathe(string mesh, Transform parent, Vector3 position, Vector3 euler, Material material, int segments, bool faceted, params Vector2[] profile)
        {
            List<Vector3> vertices = new();
            List<int> triangles = new();
            int row = segments + 1;

            foreach (Vector2 point in profile)
            {
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x));
                }
            }

            for (int i = 0; i < profile.Length - 1; i++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = i * row + s;
                    triangles.AddRange(new[] { a, a + row, a + row + 1, a, a + row + 1, a + 1 });
                }
            }

            if (faceted)
            {
                vertices = triangles.ConvertAll(index => vertices[index]);
                triangles = Enumerable.Range(0, vertices.Count).ToList();
            }

            BattleEditorUtility.EnsureFolder(MeshesFolder);
            string path = $"{MeshesFolder}/{mesh}.asset";
            Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (asset == null)
            {
                asset = new Mesh { name = mesh };
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Clear();
            asset.SetVertices(vertices);
            asset.SetTriangles(triangles, 0);
            asset.RecalculateNormals();
            asset.RecalculateBounds();
            EditorUtility.SetDirty(asset);

            GameObject go = BattleEditorUtility.CreateChild(mesh, parent, position);
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = asset;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;

            return go;
        }

        private static string Sanitize(string name)
        {
            return name.Replace(" ", string.Empty).Replace("'", string.Empty);
        }

        private static Material Glass(string name, Color color)
        {
            Material material = BattleEditorUtility.GetMaterial(name, new Color(color.r, color.g, color.b, 1f), 0.15f, 0.92f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            material.SetFloat("_ZWrite", 1f);
            material.SetOverrideTag("RenderType", "Opaque");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = -1;
            EditorUtility.SetDirty(material);

            return material;
        }
    }
}
