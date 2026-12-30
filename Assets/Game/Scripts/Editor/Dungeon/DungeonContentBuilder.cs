using System.Collections.Generic;
using System.Linq;
using Fusion;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Scripts.Editor.Dungeon
{
    /// Builds every dungeon config (items, classes, abilities, monsters, loot) and every networked prefab.
    internal static class DungeonContentBuilder
    {
        public const string ConfigsFolder = "Assets/Game/Configs/Dungeon";
        public const string ItemsFolder = ConfigsFolder + "/Items";
        public const string AbilitiesFolder = ConfigsFolder + "/Abilities";
        public const string ClassesFolder = ConfigsFolder + "/Classes";
        public const string AbilitySoundsFolder = "Assets/Game/Audio/Dungeon/Abilities";
        public const string ElementSoundsFolder = "Assets/Game/Audio/Dungeon/Elements";
        public const string PortalSoundsFolder = "Assets/Game/Audio/Dungeon/Portal";
        public const string AltarSoundsFolder = "Assets/Game/Audio/Dungeon/Altar";
        private const string SpiderPotModel = "Assets/Game/Models/Environment/TerracottaPot/TerracottaPot.fbx";
        private const string PotteryShardsPrefab = "Assets/Game/Prefabs/Dungeon/Tripo/PotteryShards.prefab";
        /// The bone spider model is a metre across; DaD spider mummies are smaller.
        private const float SpiderScale = 0.6f;
        private const string CatacombDoorModel = "Assets/Game/Models/Environment/Catacomb/CatacombDoorLeaf/CatacombDoorLeaf";
        private static ItemDatabase s_database;
        public const string LootFolder = ConfigsFolder + "/Loot";
        public const string MonstersFolder = ConfigsFolder + "/Monsters";
        public const string MerchantsFolder = ConfigsFolder + "/Merchants";
        public const string ArmorFolder = DungeonPropBuilder.PrefabsFolder + "/Armor";
        public const string DatabasePath = ConfigsFolder + "/ItemDatabase.asset";
        /// The bag of an adventurer, of the kit it is packed from and of the body it is left on: five rows take the longest weapons upright.
        private const int BagWidth = 10;
        private const int BagHeight = 5;
        public const string DungeonConfigPath = ConfigsFolder + "/Dungeon.asset";
        public const string InteractableLayer = "Interactable";
        private const string HelmetModelsFolder = "Assets/Game/Models/Armor";

        /// Items kept in the library for stable ids but out of the game for now: no loot, no merchant.
        private static readonly string[] s_shelved = { "Battle Axe", "Viking Sword" };

        /// Helmet offsets from the head bone and scales of the Tripo models; the cervelliere's dome is squashed so its rim sits on the brows.
        private static readonly (ArmorVisual Visual, Vector3 Position, Vector3 Scale)[] s_helmets =
        {
            (ArmorVisual.Cervelliere, new Vector3(0f, -0.015f, -0.01f), new Vector3(0.27f, 0.224f, 0.31f)),
            (ArmorVisual.GreatBascinet, new Vector3(0f, -0.21f, 0.025f), Vector3.one * 0.44f)
        };

        /// Rigid pieces whose prefab root a rebuild keeps: the ones the equipment fit editor offers.
        public static ArmorVisual[] FittedVisuals => s_helmets.Select(helmet => helmet.Visual).Append(ArmorVisual.PeasantHead).Append(ArmorVisual.LeatherCoif).ToArray();

        /// Where the coif's chin straps start, in units of the Tripo model (0.98 tall, Z up): below it the cloth hangs, above it the cap.
        private const float CoifStrapTop = 0.33f;

        public static string Prefab(string name) => $"{DungeonPropBuilder.PrefabsFolder}/{name}.prefab";

        private static int Catalog(string weapon) => System.Array.IndexOf(DungeonWeaponLibrary.CatalogOrder, weapon);

        public static void Build()
        {
            foreach (string folder in new[] { ConfigsFolder, ItemsFolder, AbilitiesFolder, ClassesFolder, LootFolder, MonstersFolder, MerchantsFolder, DungeonPropBuilder.PrefabsFolder, ArmorFolder })
                BattleEditorUtility.EnsureFolder(folder);

            BattleEditorUtility.EnsureLayer(InteractableLayer);
            DungeonMedievalBuilder.Build();
            BattleContentBuilder.Loadout[] loadouts = BattleContentBuilder.BuildWeapons(out GameObject arrow, out GameObject orb);
            Dictionary<string, WeaponConfig> weapons = new();

            foreach (BattleContentBuilder.Loadout loadout in loadouts)
                weapons[loadout.Name] = loadout.Config;

            ItemDatabase database = BuildItems(weapons);
            DungeonConfig config = BattleEditorUtility.LoadOrCreate<DungeonConfig>(DungeonConfigPath);
            BuildSwarmStages(config);
            BuildCaltrops();
            BuildHuntingTrap();
            BuildSmokePot();
            AbilityVfxConfig vfx = AbilityVfxBuilder.Build();
            AbilityZoneComponent zone = BuildAbilityZone();
            ClassConfig[] classes = BuildClasses(database);
            Dictionary<string, LootTableConfig> loot = BuildLootTables(database);
            GameObject worldItem = BuildWorldItem(database, arrow);
            GameObject campfire = BuildCampfire();
            ArmorPieceSetConfig pieceSet = BuildArmorPieceSet();
            GameObject corpse = BuildCorpse(database, classes, pieceSet);
            BattleEditorUtility.EnsureLayer(DungeonUiBuilder.PreviewLayer);
            BuildPreviewRig(pieceSet);

            BuildAdventurer(loadouts, arrow, orb, database, classes, config, weapons, worldItem, corpse, campfire, pieceSet, zone, vfx);
            BuildSkeletons(loadouts, arrow, orb, database, loot, pieceSet);
            // Living statue (DD-032): a guardian statue of the decor that walks while nobody looks at it and punches fast and light.
            BuildStatue(new MonsterDef { Name = "LivingStatue", DisplayName = "Living Statue", Health = 150, Damage = 1f, MoveSpeed = 250f, ActionSpeed = 1.2f, Aggro = 12f,
                WeaponIndex = Catalog(DungeonWeaponLibrary.Fists), Experience = 40, Scale = 1f, IsDirect = true, Armor = 0.3f, Pause = new Vector2(0.15f, 0.45f) },
                loadouts, arrow, orb, database, pieceSet);
            BuildFlyingHead(new MonsterDef { Name = "FlyingHead", DisplayName = "Flying Head", Health = 60, Damage = 1f, MoveSpeed = 230f, ActionSpeed = 1f, Aggro = 12f, Experience = 30, Loot = loot["Monster"], Scale = 1f,
                Voice = DungeonSound.Screech, Charge = 900f }, arrow, orb, database);
            BuildSpider(new MonsterDef { Name = "BoneSpider", DisplayName = "Bone Spider", Health = 25, Damage = 1f, MoveSpeed = 250f, ActionSpeed = 1f, Aggro = 10f, Experience = 5,
                Scale = SpiderScale, HitSlow = 15f, IsDirect = true }, arrow, orb, database);
            BuildSpiderPot();

            BuildFigures();
            BuildSession(database, classes, config, BuildMerchants(database));
            BuildMatch(config);
            BuildContainer("SmallOakChest", "Small Oak Chest", loot["ChestCommon"], "Small Chest", 0.37f);
            BuildContainer("LargeOakChest", "Large Oak Chest", loot["ChestLarge"], "Big Chest", 0.6f);
            BuildContainer("GoldenChest", "Golden Chest", loot["ChestOrnate"], "Treasure Chest", 0f);
            BuildCoffin(loot["Coffin"]);
            BuildHangedCorpse("HangedCorpse", false, loot["Coffin"]);
            BuildHangedCorpse("HangedCorpseB", true, loot["Coffin"]);
            BuildBarrel(loot["Barrel"]);
            BuildCrate(loot["Barrel"]);
            BuildBookshelf(loot["Bookshelf"]);
            BuildDoor("Door", DungeonPropBuilder.DoorLeaf());
            BuildDoor("CellDoor", DungeonMedievalBuilder.CellDoorLeaf(), endurance: 0);
            BuildCatacombDoor();
            BuildPortal("EscapePortal", PortalKind.Escape, DungeonPropBuilder.PortalBlue, true);
            BuildPortal("DescendPortal", PortalKind.Descend, DungeonPropBuilder.PortalRed, false);
            BuildShrine(ShrineKind.Health, 100f, 0f);
            BuildShrine(ShrineKind.Protection, 30f, 60f);
            BuildShrine(ShrineKind.Power, 15f, 60f);
            BuildShrine(ShrineKind.Speed, 10f, 60f);
            BuildAltar();
            BuildLever();
            BuildBridgeLever();
            BuildAcidMoat();
            BuildSpikeTrap();
            BuildBladeTrap();
            GreatHallContentBuilder.Build(loot["Treasury"]);

            AssetDatabase.SaveAssets();
            Debug.Log($"[{nameof(DungeonContentBuilder)}] Dungeon content built");
        }

        /// How a weapon is carried on the back (CarriedGear). ground: the turn that lays a shield face up, its top to -z -
        /// carried, the face looks behind and the top is up. The crossbow is built in the fist's frame: carried, its own z is
        /// the length and its top lies on the back. Anything else lies along z already; its thinner side is brought to x.
        public static void SetCarry(SerializedObject so, GameObject model, Quaternion? ground, bool isCrossbow)
        {
            Quaternion turn = ground != null ? Quaternion.LookRotation(Vector3.down, Vector3.back) * ground.Value
                : isCrossbow ? Quaternion.Euler(0f, 0f, -90f) * Quaternion.Inverse(DungeonWeaponPrefabBuilder.CrossbowInHand.rotation)
                : Quaternion.identity;
            Bounds bounds = CarryBounds(model, turn);

            if (ground == null && bounds.size.y < bounds.size.x)
            {
                turn = Quaternion.Euler(0f, 0f, 90f) * turn;
                bounds = CarryBounds(model, turn);
            }

            // A book's mesh is turned in the palm: shut on the belt it hangs square, at the roll its outline is smallest.
            bool isBook = model != null && model.TryGetComponent(out WeaponVisual visual) &&
                          new SerializedObject(visual).FindProperty("_bookClosed").objectReferenceValue != null;

            for (int roll = -45; isBook && roll <= 45; roll += 3)
            {
                Quaternion rolled = Quaternion.Euler(roll, 0f, 0f) * Quaternion.Euler(0f, 0f, 90f);
                Bounds outline = CarryBounds(model, rolled);

                if (outline.size.y * outline.size.z >= bounds.size.y * bounds.size.z - 0.0001f)
                    continue;

                turn = rolled;
                bounds = outline;
            }

            BattleEditorUtility.Set(so, "_carryEuler", turn.eulerAngles);
            BattleEditorUtility.Set(so, "_carryCenter", bounds.center);
            BattleEditorUtility.Set(so, "_carrySize", bounds.size);
        }

        /// Bounds of the model as it is carried (the book shut, no arrow on the bow) in the frame the turn brings it to.
        private static Bounds CarryBounds(GameObject model, Quaternion turn)
        {
            Bounds bounds = default;

            if (model == null)
                return bounds;

            GameObject instance = Object.Instantiate(model);
            bool isStarted = false;

            if (instance.TryGetComponent(out WeaponVisual visual))
                visual.SetCarried();

            foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 matrix = Matrix4x4.Rotate(turn) * instance.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;

                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    if (isStarted)
                        bounds.Encapsulate(matrix.MultiplyPoint3x4(vertex));
                    else
                        bounds = new Bounds(matrix.MultiplyPoint3x4(vertex), Vector3.zero);

                    isStarted = true;
                }
            }

            Object.DestroyImmediate(instance);

            return bounds;
        }

        private static ItemDatabase BuildItems(Dictionary<string, WeaponConfig> weapons)
        {
            List<ItemDef> defs = DungeonItemLibrary.CreateItems();
            ItemConfig[] configs = new ItemConfig[defs.Count];
            Dictionary<ArmorVisual, GameObject> outfitModels = BuildOutfitModels(defs);

            for (int i = 0; i < defs.Count; i++)
                configs[i] = BuildItem(defs, i, configs, weapons, outfitModels);

            // Ammunition may come later in the list than its weapon.
            for (int i = 0; i < defs.Count; i++)
            {
                if (configs[i] is WeaponItemConfig)
                    BattleEditorUtility.Set(configs[i], "_ammo", (defs[i].Ammo ?? new string[0]).Select(name => configs[defs.FindIndex(def => def.Name == name)]).ToArray());
            }

            ItemDatabase database = BattleEditorUtility.LoadOrCreate<ItemDatabase>(DatabasePath);
            BattleEditorUtility.Set(database, "_items", configs);
            BattleEditorUtility.Set(database, "_soulHeart", configs[defs.FindIndex(def => def.Name == DungeonItemLibrary.SoulHeart)]);
            BattleEditorUtility.Set(database, "_map", configs[defs.FindIndex(def => def.Name == DungeonItemLibrary.Map)]);

            return database;
        }

        /// The soul heart and the altar of resurrection alone (DD-037), without the full build.
        public static void BuildResurrection()
        {
            BattleEditorUtility.Set(BuildLateItem(DungeonItemLibrary.SoulHeart, out ItemConfig heart), "_soulHeart", heart);
            BuildAltar();
            AssetDatabase.SaveAssets();
        }

        /// The classes alone, without the full build: their skills, spells, perks, subclasses and starting kits with the icons.
        public static void BuildClasses()
        {
            BuildClasses(AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath));
            AssetDatabase.SaveAssets();
        }

        /// The map item alone (DD-038), without the full build.
        public static void BuildMap()
        {
            BattleEditorUtility.Set(BuildLateItem(DungeonItemLibrary.Map, out ItemConfig map), "_map", map);
            AssetDatabase.SaveAssets();
        }

        /// The player's braies on the character model, and their layer in the prefabs that nest the character.
        public static void BuildBraies()
        {
            BattleCharacterBuilder.BuildBraies();
            LayerOutfitParts();
            MatchBraies();
            AssetDatabase.SaveAssets();
        }

        /// The braies in the prefabs that nest the character follow its thighs, as built: off on the skeletons (their rig is hidden) and under
        /// the statue's legs. A full build sets them through CharacterModelComponent.
        private static void MatchBraies()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (path == BattleEditorUtility.ModelPath || System.Array.IndexOf(AssetDatabase.GetDependencies(path, true), BattleEditorUtility.ModelPath) < 0)
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                string before = Describe(root);

                foreach (CharacterModelComponent model in root.GetComponentsInChildren<CharacterModelComponent>(true))
                {
                    Renderer thighs = model.transform.Find("Body/Male_Thighs").GetComponent<Renderer>();
                    Renderer braies = model.transform.Find("Outfit/Male_PlayerBraies").GetComponent<Renderer>();
                    braies.enabled = thighs.enabled;

                    // A body painted over (the statue's stone) paints the braies too.
                    if (!thighs.sharedMaterial.name.StartsWith("ManSkin"))
                        braies.sharedMaterial = thighs.sharedMaterial;

                    braies.gameObject.SetActive(thighs.gameObject.activeSelf && !model.transform.Find("Outfit/Male_PauperBreeches").gameObject.activeSelf);
                }

                if (Describe(root) != before)
                    PrefabUtility.SaveAsPrefabAsset(root, path);

                PrefabUtility.UnloadPrefabContents(root);
            }

            static string Describe(GameObject root) => string.Concat(root.GetComponentsInChildren<CharacterModelComponent>(true).Select(model =>
            {
                Renderer braies = model.transform.Find("Outfit/Male_PlayerBraies").GetComponent<Renderer>();

                return $"{braies.enabled}{braies.gameObject.activeSelf}{braies.sharedMaterial.name};";
            }));
        }

        /// The pauper set alone, without the full build: its parts of the character model, the items with their icons, the looks of
        /// the armor piece set, the armourer's wares, the loot tables and the layers of the new parts in the prefabs that nest the character.
        public static void BuildPauper()
        {
            BattleCharacterBuilder.BuildPauper();
            Dictionary<ArmorVisual, GameObject> models = new();
            ItemDatabase database = null;

            foreach (ItemDef def in DungeonItemLibrary.CreateItems().Where(def => def.Set == BattleCharacterBuilder.PauperOutfit))
            {
                models[def.Visual] = BuildOutfitModel(def);
                database = BuildLateItem(def.Name, out ItemConfig _, models);
            }

            SerializedObject so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ArmorPieceSetConfig>($"{ConfigsFolder}/ArmorPieces.asset"));
            SetOutfits(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            BuildMerchants(database);
            BuildLootTables(database);
            LayerOutfitParts();
            AssetDatabase.SaveAssets();
        }

        /// The class sets, the cloaks and the rings alone, without the full build, as BuildPauper does it.
        public static void BuildWardrobe()
        {
            BattleCharacterBuilder.BuildWardrobe();
            ItemDatabase database = null;

            foreach (DungeonWardrobe.Garment garment in DungeonWardrobe.Garments)
                database = BuildLateItem(garment.Name, out ItemConfig _);

            SerializedObject so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ArmorPieceSetConfig>($"{ConfigsFolder}/ArmorPieces.asset"));
            SetOutfits(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            BuildMerchants(database);
            BuildLootTables(database);
            LayerOutfitParts();
            AssetDatabase.SaveAssets();
        }

        /// The figure of a garment for its icon and how it is framed: sleeves are cropped, of a pair of gloves one is shown, a cloak is seen from behind.
        private static GameObject WardrobeModel(ItemDef def, out float zoom, out Vector3 euler, out Vector3 shift)
        {
            GameObject figure = def.Parts == null ? BattleCharacterBuilder.CreateRing(def.Mesh)
                : BattleCharacterBuilder.CreateOutfitModel("Armor_" + def.Visual, BattleCharacterBuilder.LoadMaterial(def.Material), def.Parts);
            Vector3 size = figure.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(figure, $"{ArmorFolder}/{(def.Parts == null ? def.Mesh : figure.name)}.prefab");
            Object.DestroyImmediate(figure);
            // The renderer frames the whole spread of the arms.
            zoom = def.Slot switch
            {
                EquipSlot.Hands => 5.2f,
                EquipSlot.Chest => size.x * def.Height / def.Width / Mathf.Max(size.y, 0.75f * def.Height / def.Width) * 0.97f,
                _ => 1f
            };
            euler = def.Slot switch
            {
                EquipSlot.Head => new Vector3(0f, 25f, 0f),
                EquipSlot.Back => new Vector3(0f, 180f, 0f),
                // Fingers down, the back of the hand to the viewer.
                EquipSlot.Hands => (Quaternion.Euler(0f, 0f, -90f) * Quaternion.Euler(90f, 0f, 0f)).eulerAngles,
                EquipSlot.Feet => new Vector3(0f, 30f, 0f),
                EquipSlot.Ring1 => new Vector3(126f, 28f, 0f),
                _ => Vector3.zero
            };
            shift = def.Slot == EquipSlot.Hands ? Vector3.down * 0.76f : Vector3.zero;

            return prefab;
        }

        /// The leather coif alone, without the full build: its prefab and look in the armor piece set, the item with its icon, the
        /// armourer's wares and the loot tables.
        public static void BuildLeatherCoif()
        {
            GameObject prefab = BuildCoif();
            ArmorPieceSetConfig pieceSet = AssetDatabase.LoadAssetAtPath<ArmorPieceSetConfig>($"{ConfigsFolder}/ArmorPieces.asset");
            SerializedObject so = new SerializedObject(pieceSet);
            SerializedProperty entries = so.FindProperty("_entries");

            if (pieceSet.Entries.All(entry => entry.Visual != ArmorVisual.LeatherCoif))
            {
                SerializedProperty element = entries.GetArrayElementAtIndex(entries.arraySize++);
                element.FindPropertyRelative("Visual").intValue = (int)ArmorVisual.LeatherCoif;
                element.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
                element.FindPropertyRelative("Bone").intValue = (int)HumanBodyBones.Head;
                element.FindPropertyRelative("IsMirrored").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            ItemDatabase database = BuildLateItem("Leather Coif", out ItemConfig _, new Dictionary<ArmorVisual, GameObject> { [ArmorVisual.LeatherCoif] = prefab });
            BuildMerchants(database);
            BuildLootTables(database);
            AssetDatabase.SaveAssets();
        }

        /// Parts added to the character prefab later come into the prefabs that nest it on the default layer: they take the layer of
        /// the parts beside them.
        private static void LayerOutfitParts()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (path == BattleEditorUtility.ModelPath || System.Array.IndexOf(AssetDatabase.GetDependencies(path, false), BattleEditorUtility.ModelPath) < 0)
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                bool isChanged = false;

                foreach (CharacterModelComponent model in root.GetComponentsInChildren<CharacterModelComponent>(true))
                {
                    Transform outfit = model.transform.Find("Outfit");

                    foreach (Transform part in outfit)
                    {
                        isChanged |= part.gameObject.layer != outfit.GetChild(0).gameObject.layer;
                        part.gameObject.layer = outfit.GetChild(0).gameObject.layer;
                    }
                }

                if (isChanged)
                    PrefabUtility.SaveAsPrefabAsset(root, path);

                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// One item of the tail of the list built into the database, which gets it appended when it is new; the items before
        /// it must be there already.
        private static ItemDatabase BuildLateItem(string name, out ItemConfig config, Dictionary<ArmorVisual, GameObject> outfitModels = null)
        {
            List<ItemDef> defs = DungeonItemLibrary.CreateItems();
            int index = defs.FindIndex(def => def.Name == name);
            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            ItemConfig[] configs = database.Items.ToArray();

            if (configs.Length < index)
                throw new System.InvalidOperationException($"The items before {name} are not built: run Build Content");

            if (configs.Length == index)
                System.Array.Resize(ref configs, index + 1);

            config = configs[index] = BuildItem(defs, index, configs, null, outfitModels);
            BattleEditorUtility.Set(database, "_items", configs);

            return database;
        }

        private static ItemConfig BuildItem(List<ItemDef> defs, int i, ItemConfig[] configs, Dictionary<string, WeaponConfig> weapons, Dictionary<ArmorVisual, GameObject> outfitModels)
        {
            {
                ItemDef def = defs[i];
                string path = $"{ItemsFolder}/{Sanitize(def.Name)}.asset";
                ItemConfig config = def.Kind switch
                {
                    ItemKind.Weapon => BattleEditorUtility.LoadOrCreate<WeaponItemConfig>(path),
                    ItemKind.Armor => BattleEditorUtility.LoadOrCreate<ArmorItemConfig>(path),
                    ItemKind.Consumable => BattleEditorUtility.LoadOrCreate<ConsumableItemConfig>(path),
                    ItemKind.Utility => BattleEditorUtility.LoadOrCreate<UtilityItemConfig>(path),
                    ItemKind.Pouch => BattleEditorUtility.LoadOrCreate<PouchItemConfig>(path),
                    ItemKind.Map => BattleEditorUtility.LoadOrCreate<MapItemConfig>(path),
                    _ => BattleEditorUtility.LoadOrCreate<TreasureItemConfig>(path)
                };

                SerializedObject so = new SerializedObject(config);
                BattleEditorUtility.Set(so, "_id", i + 1);
                BattleEditorUtility.Set(so, "_displayName", def.Name);
                BattleEditorUtility.Set(so, "_description", def.Description);
                BattleEditorUtility.Set(so, "_baseRarity", def.Rarity);
                BattleEditorUtility.Set(so, "_width", def.Width);
                BattleEditorUtility.Set(so, "_height", def.Height);
                BattleEditorUtility.Set(so, "_maxStack", def.Stack);
                BattleEditorUtility.Set(so, "_value", def.Value);
                BattleEditorUtility.Set(so, "_iconColor", def.Color);
                BattleEditorUtility.Set(so, "_iconGlyph", def.Glyph);
                BattleEditorUtility.Set(so, "_canRollRarity", def.RollsRarity);
                SetModifiers(so, "_modifiers", def.Modifiers);
                so.FindProperty("_native.Stat").intValue = (int)def.Native.Stat;
                so.FindProperty("_native.Value").floatValue = def.Native.Value;
                GameObject model = ResolveModel(def, weapons, outfitModels, out float zoom, out Vector3 euler, out Vector3 shift);
                BattleEditorUtility.Set(so, "_worldModel", def.Kind == ItemKind.Armor && def.Set != DungeonWardrobe.Rings ? null : model);
                BattleEditorUtility.Set(so, "_sounds", def.Sounds != null ? CombatSoundBuilder.LoadItemSet(def.Sounds) : null);
                BattleEditorUtility.Set(so, "_icon", model != null ? DungeonIconBuilder.Render(model, Sanitize(def.Name), def.Width, def.Height, zoom, euler, shift,
                    def.Kind == ItemKind.Armor || def.WeaponPrefix == DungeonWeaponLibrary.Spellbook || def.Name == DungeonItemLibrary.SoulHeart,
                    def.Kind == ItemKind.Armor && (def.Parts == null || def.Mesh != null)) : null);

                switch (def.Kind)
                {
                    case ItemKind.Weapon:
                        BattleEditorUtility.Set(so, "_weapon", def.WeaponPrefix != null ? weapons[def.WeaponPrefix] : null);
                        BattleEditorUtility.Set(so, "_weaponsWithShield", (def.ShieldPrefixes ?? System.Array.Empty<string>()).Select(prefix => weapons[prefix]).ToArray());
                        BattleEditorUtility.Set(so, "_shieldIndex", def.ShieldIndex);
                        BattleEditorUtility.Set(so, "_weaponClass", def.WeaponClass);
                        BattleEditorUtility.Set(so, "_isTwoHanded", def.TwoHanded);
                        BattleEditorUtility.Set(so, "_isOffHand", def.OffHand);
                        BattleEditorUtility.Set(so, "_moveSpeedPenalty", def.MovePenalty);
                        BattleEditorUtility.Set(so, "_damageType", DamageType.Physical);
                        BattleEditorUtility.Set(so, "_lightRange", def.LightRange);
                        BattleEditorUtility.Set(so, "_isFocus", def.IsFocus);
                        BattleEditorUtility.Set(so, "_classes", LoadClasses(def.Classes));
                        BattleEditorUtility.Set(so, "_openTo", LoadClasses(def.OpenTo));
                        // Shields lie face up; the écu is built in its socket frame, so its turn is undone first.
                        bool isShield = def.WeaponClass == WeaponClass.Shield;
                        bool isEcu = isShield && DungeonWeaponLibrary.ShieldModels[def.ShieldIndex] == DungeonWeaponLibrary.SwordEcu;
                        Quaternion ground = isShield ? Quaternion.Euler(-90f, 0f, 0f) * (isEcu ? Quaternion.Inverse(DungeonWeaponPrefabBuilder.EcuTurn) : Quaternion.identity) : Quaternion.identity;
                        BattleEditorUtility.Set(so, "_groundEuler", ground.eulerAngles);
                        BattleEditorUtility.Set(so, "_groundOffset", isShield && model != null ? GroundOffset(model, ground) : Vector3.zero);
                        SetCarry(so, model, isShield ? ground : (Quaternion?)null, def.WeaponPrefix == DungeonWeaponLibrary.Crossbow);
                        break;
                    case ItemKind.Armor:
                        BattleEditorUtility.Set(so, "_slot", def.Slot);
                        BattleEditorUtility.Set(so, "_armorType", def.ArmorType);
                        BattleEditorUtility.Set(so, "_armorRating", def.Armor);
                        BattleEditorUtility.Set(so, "_magicResistance", def.MagicResist);
                        BattleEditorUtility.Set(so, "_moveSpeedPenalty", -def.MovePenalty);
                        BattleEditorUtility.Set(so, "_visual", def.Visual);
                        BattleEditorUtility.Set(so, "_visualColor", Color.white);
                        BattleEditorUtility.Set(so, "_classes", LoadClasses(def.Classes));
                        BattleEditorUtility.Set(so, "_isLightHelmet", def.LightHelmet);
                        break;
                    case ItemKind.Consumable:
                        BattleEditorUtility.Set(so, "_effect", def.Effect);
                        BattleEditorUtility.Set(so, "_magnitude", def.Magnitude);
                        BattleEditorUtility.Set(so, "_duration", def.Duration);
                        BattleEditorUtility.Set(so, "_useTime", def.UseTime);
                        break;
                    case ItemKind.Utility:
                        BattleEditorUtility.Set(so, "_utilityKind", def.Utility);
                        BattleEditorUtility.Set(so, "_isBlade", def.Name == "Throwing Knife");
                        BattleEditorUtility.Set(so, "_damage", def.Damage);
                        BattleEditorUtility.Set(so, "_useTime", def.UseTime);
                        break;
                    case ItemKind.Pouch:
                        BattleEditorUtility.Set(so, "_cells", def.Cells);
                        break;
                    case ItemKind.Treasure:
                        BattleEditorUtility.Set(so, "_coinCapacity", def.CoinCapacity);
                        BattleEditorUtility.Set(so, "_coin", def.CoinCapacity > 0 ? configs[defs.FindIndex(coin => coin.Name == "Gold Coins")] : null);
                        break;
                }

                so.ApplyModifiedPropertiesWithoutUndo();

                return config;
            }
        }

        /// Picks the 3D representation of an item: weapon attachments, outfit parts or a dedicated small model.
        private static ClassConfig[] LoadClasses(string[] names)
        {
            return System.Array.ConvertAll(names ?? new string[0], name => BattleEditorUtility.LoadOrCreate<ClassConfig>($"{ClassesFolder}/{name}.asset"));
        }

        private static GameObject ResolveModel(ItemDef def, Dictionary<string, WeaponConfig> weapons, Dictionary<ArmorVisual, GameObject> outfitModels,
            out float zoom, out Vector3 euler, out Vector3 shift)
        {
            zoom = 1f;
            euler = Vector3.zero;
            shift = Vector3.zero;

            switch (def.Kind)
            {
                case ItemKind.Weapon:
                    string prefix = def.WeaponPrefix ?? (def.WeaponClass == WeaponClass.Shield ? DungeonWeaponLibrary.ShieldModels[def.ShieldIndex] : null);

                    if (prefix == null || !weapons.TryGetValue(prefix, out WeaponConfig weapon))
                        return null;

                    // The icon shows the book shut (DungeonIconBuilder), standing upright with its front cover to the eye.
                    if (prefix == DungeonWeaponLibrary.Spellbook)
                    {
                        euler = (Quaternion.LookRotation(Vector3.left, Vector3.back) * Quaternion.Euler(0f, DungeonWeaponPrefabBuilder.BookThumb, 0f)).eulerAngles;
                        zoom = 1.2f;
                    }

                    foreach (WeaponAttachment attachment in weapon.Attachments)
                    {
                        bool isShield = attachment.Socket is WeaponSocket.LeftShield or WeaponSocket.RightShield;

                        if (def.WeaponClass == WeaponClass.Shield == isShield)
                            return attachment.Prefab;
                    }

                    return null;
                case ItemKind.Armor when def.Mesh != null:
                    return WardrobeModel(def, out zoom, out euler, out shift);
                case ItemKind.Armor:
                    // The figure stands with its arms spread: sleeves are cropped to the body, of a pair of bracers one is shown.
                    bool hasSleeves = def.Parts != null && System.Array.Exists(def.Parts,
                        part => part is OutfitPart.PeasantArms or OutfitPart.RangerArms or OutfitPart.PlateHarness or OutfitPart.PauperShirt);
                    zoom = def.Slot == EquipSlot.Hands ? 7f : hasSleeves ? 2.4f : 1.1f;
                    shift = def.Slot == EquipSlot.Hands ? Vector3.left * 0.8f : Vector3.zero;
                    // Helmets are seen three-quarters from the front.
                    euler = def.Parts == null ? new Vector3(0f, 30f, 0f) : Vector3.zero;

                    return outfitModels.GetValueOrDefault(def.Visual);
                default:
                    zoom = 1.05f;

                    return DungeonItemModelBuilder.Build(def);
            }
        }

        private static void SetModifiers(SerializedObject so, string property, IList<StatModifier> modifiers)
        {
            SerializedProperty array = so.FindProperty(property);
            array.arraySize = modifiers.Count;

            for (int i = 0; i < modifiers.Count; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Stat").intValue = (int)modifiers[i].Stat;
                element.FindPropertyRelative("Value").floatValue = modifiers[i].Value;
            }
        }

        private static AbilityConfig BuildAbility(AbilityDef def)
        {
            AbilityConfig config = BattleEditorUtility.LoadOrCreate<AbilityConfig>($"{AbilitiesFolder}/{Sanitize(def.Name)}.asset");
            SerializedObject so = new SerializedObject(config);
            BattleEditorUtility.Set(so, "_displayName", def.Name);
            BattleEditorUtility.Set(so, "_description", def.Description);
            BattleEditorUtility.Set(so, "_kind", def.Kind);
            BattleEditorUtility.Set(so, "_isSpell", def.IsSpell);
            BattleEditorUtility.Set(so, "_charges", def.Charges);
            BattleEditorUtility.Set(so, "_cooldown", def.Cooldown);
            BattleEditorUtility.Set(so, "_castTime", def.CastTime);
            BattleEditorUtility.Set(so, "_magnitude", def.Magnitude);
            BattleEditorUtility.Set(so, "_duration", def.Duration);
            BattleEditorUtility.Set(so, "_radius", def.Radius);
            BattleEditorUtility.Set(so, "_effect", def.Effect);
            BattleEditorUtility.Set(so, "_damageType", def.DamageType);
            BattleEditorUtility.Set(so, "_projectileSpeed", def.Speed);
            BattleEditorUtility.Set(so, "_projectileGravity", def.Gravity);
            BattleEditorUtility.Set(so, "_projectileCount", def.Count);
            BattleEditorUtility.Set(so, "_projectileSpread", def.Spread);
            BattleEditorUtility.Set(so, "_projectileKind", def.Projectile);
            BattleEditorUtility.Set(so, "_effectMagnitude", def.HitMagnitude);
            BattleEditorUtility.Set(so, "_effectDuration", def.HitDuration);
            BattleEditorUtility.Set(so, "_color", def.Color);
            BattleEditorUtility.Set(so, "_glyph", def.Glyph);
            BattleEditorUtility.Set(so, "_icon", DungeonAbilityIconBuilder.BuildOrPainted(Sanitize(def.Name), def.Icon ?? DungeonAbilityIconBuilder.SymbolFor(def.Kind), def.Color));

            if (def.Kind is AbilityKind.Projectile or AbilityKind.AreaDamage or AbilityKind.Blink or AbilityKind.Dash or AbilityKind.Zone or AbilityKind.Throw or AbilityKind.TargetEffect or AbilityKind.Taunt
                && def.HitEffect != StatusEffectKind.None)
                BattleEditorUtility.Set(so, "_effect", def.HitEffect);

            BattleEditorUtility.Set(so, "_secondEffect", def.SecondEffect);
            BattleEditorUtility.Set(so, "_secondMagnitude", def.SecondMagnitude);
            BattleEditorUtility.Set(so, "_secondDuration", def.SecondDuration);
            BattleEditorUtility.Set(so, "_isPercentHealth", def.PercentHealth);
            BattleEditorUtility.Set(so, "_flags", (int)def.Flags);
            BattleEditorUtility.Set(so, "_zone", def.Zone);
            BattleEditorUtility.Set(so, "_zoneRadius", def.ZoneRadius);
            BattleEditorUtility.Set(so, "_zoneDuration", def.ZoneDuration);
            BattleEditorUtility.Set(so, "_zoneDelay", def.ZoneDelay);
            BattleEditorUtility.Set(so, "_zoneTick", def.ZoneTick);
            BattleEditorUtility.Set(so, "_channel", def.Channel);
            BattleEditorUtility.Set(so, "_healthCostPercent", def.HealthCostPercent);
            BattleEditorUtility.Set(so, "_item", def.Item != null ? s_database.Find(def.Item) : null);
            BattleEditorUtility.Set(so, "_castSound", AbilitySound(def.Name, "cast"));
            BattleEditorUtility.Set(so, "_impactSound", AbilitySound(def.Name, "impact"));
            BattleEditorUtility.Set(so, "_vfx", def.Vfx);
            BattleEditorUtility.Set(so, "_element", def.IsSpell ? SpellElement(def.Vfx) : null);

            BattleEditorUtility.Set(so, "_subclass", def.Subclass);
            BattleEditorUtility.Set(so, "_resourceCost", def.ResourceCost);
            BattleEditorUtility.Set(so, "_stackBonus", def.StackBonus);
            BattleEditorUtility.Set(so, "_isOnAlly", def.OnAlly);
            BattleEditorUtility.Set(so, "_coneAngle", def.Cone);
            BattleEditorUtility.Set(so, "_push", def.Push);
            BattleEditorUtility.Set(so, "_range", def.Range);
            BattleEditorUtility.Set(so, "_auraTime", def.AuraTime);
            BattleEditorUtility.Set(so, "_isGround", def.Ground);

            BattleEditorUtility.Set(so, "_healthCost", def.HealthCost);
            BattleEditorUtility.Set(so, "_lifeSteal", def.LifeSteal);
            BattleEditorUtility.Set(so, "_staggerDuration", def.Stagger);
            BattleEditorUtility.Set(so, "_spawnPrefab", def.SpawnPrefab != null ? AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(def.SpawnPrefab)).GetComponent<NetworkObject>() : null);
            so.ApplyModifiedPropertiesWithoutUndo();

            return config;
        }

        /// Glowing footprints only the tracker sees.
        private static Material FootprintMaterial()
        {
            const string path = "Assets/Game/Materials/Vfx/Footprint.mat";
            BattleEditorUtility.EnsureFolder("Assets/Game/Materials/Vfx");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(Shader.Find("Game/Footprint"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_Color", new Color(0.6f, 0.9f, 0.85f, 0.7f));
            EditorUtility.SetDirty(material);

            return material;
        }

        /// Recorded sound of an ability, null until one is made for it.
        private static AudioClip AbilitySound(string name, string kind)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AbilitySoundsFolder}/{System.Text.RegularExpressions.Regex.Replace(name, "[^A-Za-z0-9]", string.Empty)}_{kind}.wav");
        }

        /// The sound set every spell of the element shares, from the takes in Audio/Dungeon/Elements/<Element>
        /// (Start_NN, Loop_01, Release_NN, Impact_NN); an element with no takes of its own sounds as its kin, and one with no kin
        /// leaves the spell its own sounds.
        private static SpellElementConfig SpellElement(VfxStyle style)
        {
            VfxStyle kin = style switch
            {
                VfxStyle.Heal or VfxStyle.Light => VfxStyle.Holy,
                VfxStyle.Blood or VfxStyle.Poison or VfxStyle.Smoke => VfxStyle.Dark,
                _ => style
            };
            string folder = $"{ElementSoundsFolder}/{kin}";

            if (!System.IO.Directory.Exists(folder))
                return null;

            AudioClip[] Takes(string category) => System.IO.Directory.GetFiles(folder, category + "_*.wav").OrderBy(file => file)
                .Select(file => AssetDatabase.LoadAssetAtPath<AudioClip>(file.Replace('\\', '/'))).Where(clip => clip != null).ToArray();

            BattleEditorUtility.EnsureFolder($"{ConfigsFolder}/Elements");
            SpellElementConfig config = BattleEditorUtility.LoadOrCreate<SpellElementConfig>($"{ConfigsFolder}/Elements/{kin}.asset");
            SerializedObject so = new SerializedObject(config);
            BattleEditorUtility.Set(so, "_style", kin);
            BattleEditorUtility.Set(so, "_start", Takes("Start"));
            BattleEditorUtility.Set(so, "_loop", Takes("Loop").FirstOrDefault());
            BattleEditorUtility.Set(so, "_release", Takes("Release"));
            BattleEditorUtility.Set(so, "_impact", Takes("Impact"));
            so.ApplyModifiedPropertiesWithoutUndo();

            return config;
        }

        /// The networked zone every lasting ability leaves; its loops are picked per kind.
        private static AbilityZoneComponent BuildAbilityZone()
        {
            GameObject root = new GameObject("AbilityZone");
            root.AddComponent<NetworkObject>();
            AbilityZoneComponent zone = root.AddComponent<AbilityZoneComponent>();
            AudioClip[] loops = new AudioClip[(int)ZoneKind.HolyLight + 1];
            AudioClip fire = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AbilitySoundsFolder}/Zone_FireLoop.wav");
            loops[(int)ZoneKind.FirePool] = fire;
            loops[(int)ZoneKind.FireWall] = fire;
            loops[(int)ZoneKind.Flare] = fire;
            loops[(int)ZoneKind.PoisonCloud] = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AbilitySoundsFolder}/Zone_GasLoop.wav");
            loops[(int)ZoneKind.Sanctuary] = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AbilitySoundsFolder}/Zone_HolyLoop.wav");
            loops[(int)ZoneKind.HealPool] = loops[(int)ZoneKind.Sanctuary];
            loops[(int)ZoneKind.Whisper] = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AbilitySoundsFolder}/Zone_WhisperLoop.wav");
            loops[(int)ZoneKind.Frost] = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AbilitySoundsFolder}/Zone_FrostLoop.wav");
            SerializedObject so = new SerializedObject(zone);
            BattleEditorUtility.Set(so, "_loops", loops);
            BattleEditorUtility.Set(so, "_strikeSound", AbilitySound("Thunderstorm", "impact"));
            BattleEditorUtility.Set(so, "_eruptSound", AbilitySound("Funeral Pyre", "impact"));
            so.ApplyModifiedPropertiesWithoutUndo();

            return BattleContentBuilder.SavePrefab(root, Prefab("AbilityZone")).GetComponent<AbilityZoneComponent>();
        }

        private static ClassConfig[] BuildClasses(ItemDatabase database)
        {
            s_database = database;
            ClassDef[] defs = DungeonClassLibrary.CreateClasses();
            ClassConfig[] configs = new ClassConfig[defs.Length];

            for (int i = 0; i < defs.Length; i++)
            {
                ClassDef def = defs[i];
                ClassConfig config = BattleEditorUtility.LoadOrCreate<ClassConfig>($"{ClassesFolder}/{def.Name}.asset");
                SerializedObject so = new SerializedObject(config);
                BattleEditorUtility.Set(so, "_id", def.Id);
                BattleEditorUtility.Set(so, "_isPlayable", def.IsPlayable);
                BattleEditorUtility.Set(so, "_displayName", def.Name);
                BattleEditorUtility.Set(so, "_description", def.Description);
                BattleEditorUtility.Set(so, "_color", def.Color);
                BattleEditorUtility.Set(so, "_bodyColor", def.Body);
                BattleEditorUtility.Set(so, "_icon", DungeonAbilityIconBuilder.BuildOrPainted("Class_" + Sanitize(def.Name), "Chevrons", def.Color));
                SerializedProperty stats = so.FindProperty("_baseStats");
                stats.FindPropertyRelative("Strength").intValue = def.Stats.Strength;
                stats.FindPropertyRelative("Vitality").intValue = def.Stats.Vitality;
                stats.FindPropertyRelative("Spirit").intValue = def.Stats.Spirit;
                stats.FindPropertyRelative("Knowledge").intValue = def.Stats.Knowledge;
                stats.FindPropertyRelative("Agility").intValue = def.Stats.Agility;
                stats.FindPropertyRelative("Dexterity").intValue = def.Stats.Dexterity;

                List<AbilityConfig> skills = new();
                List<AbilityConfig> spells = new();

                foreach (AbilityDef skill in def.Skills)
                    skills.Add(BuildAbility(skill));

                foreach (AbilityDef spell in def.Spells)
                    spells.Add(BuildAbility(spell));

                BattleEditorUtility.Set(so, "_skills", skills);
                BattleEditorUtility.Set(so, "_spells", spells);

                SerializedProperty perks = so.FindProperty("_perks");
                perks.arraySize = def.Perks.Length;

                for (int p = 0; p < def.Perks.Length; p++)
                {
                    SerializedProperty perk = perks.GetArrayElementAtIndex(p);
                    perk.FindPropertyRelative("_name").stringValue = def.Perks[p].Name;
                    perk.FindPropertyRelative("_description").stringValue = def.Perks[p].Description;
                    perk.FindPropertyRelative("_subclass").intValue = def.Perks[p].Subclass;
                    perk.FindPropertyRelative("_isPerStack").boolValue = def.Perks[p].PerStack;
                    perk.FindPropertyRelative("_effect").intValue = (int)def.Perks[p].Effect;
                    perk.FindPropertyRelative("_value").floatValue = def.Perks[p].Value;
                    perk.FindPropertyRelative("_secondEffect").intValue = (int)def.Perks[p].SecondEffect;
                    perk.FindPropertyRelative("_secondValue").floatValue = def.Perks[p].SecondValue;
                    string symbol = def.Perks[p].Icon ?? (def.Perks[p].Modifiers.Length > 0 ? DungeonAbilityIconBuilder.SymbolFor(def.Perks[p].Modifiers[0].Stat) : "Chevrons");
                    int owner = def.Perks[p].Subclass;
                    Color perkColor = def.Perks[p].Color ?? (owner >= 0 && owner < def.Subclasses.Length ? def.Subclasses[owner].Color : def.Color);
                    perk.FindPropertyRelative("_icon").objectReferenceValue = DungeonAbilityIconBuilder.BuildOrPainted(Sanitize(def.Perks[p].Name), symbol, perkColor);
                    SerializedProperty modifiers = perk.FindPropertyRelative("_modifiers");
                    modifiers.arraySize = def.Perks[p].Modifiers.Length;

                    for (int m = 0; m < def.Perks[p].Modifiers.Length; m++)
                    {
                        SerializedProperty element = modifiers.GetArrayElementAtIndex(m);
                        element.FindPropertyRelative("Stat").intValue = (int)def.Perks[p].Modifiers[m].Stat;
                        element.FindPropertyRelative("Value").floatValue = def.Perks[p].Modifiers[m].Value;
                    }
                }

                SerializedProperty subclasses = so.FindProperty("_subclasses");
                subclasses.arraySize = def.Subclasses.Length;

                for (int s = 0; s < def.Subclasses.Length; s++)
                {
                    SubclassDef sub = def.Subclasses[s];
                    SerializedProperty entry = subclasses.GetArrayElementAtIndex(s);
                    entry.FindPropertyRelative("_name").stringValue = sub.Name;
                    entry.FindPropertyRelative("_description").stringValue = sub.Description;
                    entry.FindPropertyRelative("_color").colorValue = sub.Color;
                    entry.FindPropertyRelative("_resourceName").stringValue = sub.Resource;
                    entry.FindPropertyRelative("_resourceMax").intValue = sub.ResourceMax;
                    entry.FindPropertyRelative("_resourceSources").intValue = (int)sub.Sources;
                    entry.FindPropertyRelative("_resourceDecay").floatValue = sub.Decay;
                    entry.FindPropertyRelative("_icon").objectReferenceValue = DungeonAbilityIconBuilder.BuildOrPainted("Subclass_" + Sanitize(sub.Name), "Chevrons", sub.Color);
                }

                (string item, EquipSlot slot, int count, bool equipped)[] items = def.Kit.Concat(DungeonClassLibrary.StartingClothes).ToArray();
                SerializedProperty kit = so.FindProperty("_startingKit");
                kit.arraySize = items.Length;

                for (int k = 0; k < items.Length; k++)
                {
                    SerializedProperty entry = kit.GetArrayElementAtIndex(k);
                    entry.FindPropertyRelative("_item").objectReferenceValue = database.Find(items[k].item);
                    entry.FindPropertyRelative("_slot").intValue = (int)items[k].slot;
                    entry.FindPropertyRelative("_count").intValue = items[k].count;
                    entry.FindPropertyRelative("_isEquipped").boolValue = items[k].equipped;
                }

                SerializedProperty weapons = so.FindProperty("_allowedWeapons");
                weapons.arraySize = def.Weapons.Length;

                for (int w = 0; w < def.Weapons.Length; w++)
                    weapons.GetArrayElementAtIndex(w).intValue = (int)def.Weapons[w];

                BattleEditorUtility.Set(so, "_castFocus", def.Focus);
                WriteTree(so, def, database);
                so.ApplyModifiedPropertiesWithoutUndo();
                configs[i] = config;
            }

            return configs;
        }

        /// Nodes name their entries and parents; the asset keeps indices. A weapon node shows the icon of its item, a pending one a painted
        /// icon by name (or a drawn one).
        private static void WriteTree(SerializedObject so, ClassDef def, ItemDatabase database)
        {
            SerializedProperty tree = so.FindProperty("_tree");
            tree.arraySize = def.Tree.Length;

            for (int n = 0; n < def.Tree.Length; n++)
            {
                TreeNodeDef node = def.Tree[n];
                int entry = node.Kind switch
                {
                    TreeNodeKind.Perk => System.Array.FindIndex(def.Perks, perk => perk.Name == node.Entry),
                    TreeNodeKind.Skill => System.Array.FindIndex(def.Skills, skill => skill.Name == node.Entry),
                    TreeNodeKind.Spell => System.Array.FindIndex(def.Spells, spell => spell.Name == node.Entry),
                    TreeNodeKind.Weapon => node.WeaponMask,
                    _ => (int)node.Shape
                };
                int parent = node.Parent == null ? -1 : System.Array.FindIndex(def.Tree, other => other.Id == node.Parent);

                if (entry < 0 || (node.Parent != null && parent < 0))
                    throw new System.InvalidOperationException($"{def.Name} tree: node {node.Id} names a missing entry {node.Entry} or parent {node.Parent}");

                Sprite icon = node.Kind == TreeNodeKind.Weapon ? (node.Icon != null ? database.Find(node.Icon)?.Icon : null)
                    : node.Kind == TreeNodeKind.Pending ? DungeonAbilityIconBuilder.BuildOrPainted(node.Icon ?? Sanitize(node.Name), "Chevrons", def.Color) : null;
                SerializedProperty element = tree.GetArrayElementAtIndex(n);
                element.FindPropertyRelative("_kind").intValue = (int)node.Kind;
                element.FindPropertyRelative("_entry").intValue = entry;
                element.FindPropertyRelative("_x").intValue = node.X;
                element.FindPropertyRelative("_tier").intValue = node.Tier;
                element.FindPropertyRelative("_parent").intValue = parent;
                element.FindPropertyRelative("_branch").intValue = node.Branch;
                element.FindPropertyRelative("_ranks").intValue = node.Ranks;
                element.FindPropertyRelative("_isGate").boolValue = System.Array.IndexOf(def.Gate, node.Id) >= 0;
                element.FindPropertyRelative("_name").stringValue = node.Name ?? string.Empty;
                element.FindPropertyRelative("_description").stringValue = node.Text ?? string.Empty;
                element.FindPropertyRelative("_icon").objectReferenceValue = icon;
            }

            SerializedProperty branches = so.FindProperty("_branches");
            branches.arraySize = def.Branches.Length;

            for (int b = 0; b < def.Branches.Length; b++)
            {
                SerializedProperty element = branches.GetArrayElementAtIndex(b);
                element.FindPropertyRelative("_name").stringValue = def.Branches[b].name;
                element.FindPropertyRelative("_title").stringValue = def.Branches[b].title;
                element.FindPropertyRelative("_color").colorValue = def.Branches[b].color;
            }
        }

        private static Dictionary<string, LootTableConfig> BuildLootTables(ItemDatabase database)
        {
            List<ItemDef> defs = DungeonItemLibrary.CreateItems();

            // Every piece of the given outfits at one weight.
            IEnumerable<(string, float, int, int)> Pieces(float weight, params string[] sets)
            {
                return defs.Where(def => System.Array.IndexOf(sets, def.Set) >= 0).Select(def => (def.Name, weight, 1, 1));
            }

            (string name, float weight, int min, int max)[] common = new (string, float, int, int)[]
            {
                ("Gold Coins", 8f, 3, 14), ("Bandage", 4f, 1, 3), ("Torch", 2f, 1, 1), ("Potion of Healing", 3f, 1, 2), ("Potion of Protection", 1.5f, 1, 1), ("Lockpick", 1.5f, 1, 2),
                ("Ale", 1f, 1, 1), ("Throwing Knife", 1f, 1, 2), ("Francisca Axe", 0.8f, 1, 2), ("Campfire Kit", 0.6f, 1, 1),
                ("Arming Sword", 1f, 1, 1), ("Falchion", 0.5f, 1, 1), ("Zweihander", 0.3f, 1, 1), ("Club", 0.8f, 1, 1), ("Flanged Mace", 0.6f, 1, 1), ("War Maul", 0.3f, 1, 1), ("Spear", 0.5f, 1, 1), ("Pitchfork", 0.8f, 1, 1), ("Quarterstaff", 0.8f, 1, 1), ("Halberd", 0.3f, 1, 1), ("Recurve Bow", 0.4f, 1, 1), ("Misericorde", 0.8f, 1, 1), ("Poniard", 0.6f, 1, 1), ("Morning Star", 0.8f, 1, 1), ("Round Shield", 0.8f, 1, 1), ("Écu", 0.4f, 1, 1),
                ("Crossbow", 0.4f, 1, 1), ("Crossbow Bolts", 1.2f, 4, 12), ("Arrows", 1.2f, 5, 20),("Magic Staff", 0.5f, 1, 1),
                ("Ruby", 0.5f, 1, 1), ("Emerald", 0.5f, 1, 1), ("Sapphire", 0.5f, 1, 1), ("Gold Goblet", 0.5f, 1, 1),
                ("Potion of Invisibility", 0.6f, 1, 1), ("Silver Chalice", 0.6f, 1, 1), ("Gold Ore", 0.8f, 1, 3), ("Silver Ingot", 0.3f, 1, 1),
                ("Gold Chalice", 0.3f, 1, 1), ("Silver Candlestick", 0.4f, 1, 1), ("Gold Candelabrum", 0.15f, 1, 1), ("Silver Candelabrum", 0.15f, 1, 1),
                ("Gold Jug", 0.15f, 1, 1), ("Silver Jug", 0.3f, 1, 1), ("Gold Fork", 0.3f, 1, 1), ("Silver Fork", 0.6f, 1, 1), ("Gold Spoon", 0.3f, 1, 1),
                ("Silver Spoon", 0.6f, 1, 1), ("Tiger's Eye", 0.5f, 1, 1), ("Agate", 0.6f, 1, 1), ("Gold Chain", 0.2f, 1, 1), ("Silver Chain", 0.4f, 1, 1),
                ("Gold Bracelet", 0.2f, 1, 1), ("Silver Bracelet", 0.4f, 1, 1), ("Leather Scraps", 1.2f, 1, 3), ("Simple Leather", 0.6f, 1, 2),
                ("Thick Leather", 0.3f, 1, 1), ("Cloth Scraps", 1.2f, 1, 3), ("Simple Cloth", 0.6f, 1, 2), ("Sturdy Cloth", 0.3f, 1, 1),
                ("Metal Scraps", 1.2f, 1, 3), ("Metal Ingot", 0.3f, 1, 1), ("Empty Bottle", 0.8f, 1, 1), ("Cervelliere", 0.6f, 1, 1), ("Great Bascinet", 0.3f, 1, 1), ("Small Coin Pouch", 0.4f, 1, 1),
                ("Leather Coif", 0.8f, 1, 1)
            }.Concat(Pieces(0.9f, "Veinworker", BattleCharacterBuilder.PauperOutfit)).Concat(Pieces(0.1f, "Class")).Concat(Pieces(0.2f, DungeonWardrobe.Cloaks)).Concat(Pieces(0.12f, DungeonWardrobe.Rings)).ToArray();
            (string name, float weight, int min, int max)[] ornate = new (string, float, int, int)[]
            {
                ("Gold Coin Purse", 4f, 1, 2), ("Gold Coin Bag", 1f, 1, 1), ("Gold Coins", 3f, 10, 25), ("Diamond", 1.5f, 1, 2), ("Ruby", 2f, 1, 3), ("Emerald", 2f, 1, 3), ("Sapphire", 2f, 1, 3),
                ("Gold Candlestick", 2f, 1, 1), ("Gold Goblet", 2f, 1, 1), ("Ancient Scroll", 1.5f, 1, 1),
                ("Crossbow", 0.8f, 1, 1), ("Magic Staff", 0.8f, 1, 1), ("Marrow Serum", 1.5f, 1, 1),
                ("Morning Star", 0.8f, 1, 1), ("Arming Sword", 0.6f, 1, 1), ("Falchion", 0.6f, 1, 1), ("Zweihander", 0.6f, 1, 1), ("Flanged Mace", 0.6f, 1, 1), ("War Maul", 0.5f, 1, 1), ("Spear", 0.5f, 1, 1), ("Pitchfork", 0.4f, 1, 1), ("Quarterstaff", 0.4f, 1, 1), ("Halberd", 0.5f, 1, 1), ("Recurve Bow", 0.6f, 1, 1), ("Misericorde", 0.5f, 1, 1), ("Poniard", 0.5f, 1, 1), ("Round Shield", 0.6f, 1, 1), ("Écu", 0.6f, 1, 1),
                ("Troll's Blood", 1f, 1, 1), ("Potion of Invisibility", 1f, 1, 2), ("Gold Crown", 0.5f, 1, 1), ("Gold Ingot", 1f, 1, 2), ("Pearl Necklace", 1f, 1, 1),
                ("Gold Chalice", 1.5f, 1, 1), ("Silver Candlestick", 1f, 1, 1), ("Gold Candelabrum", 1f, 1, 1), ("Silver Candelabrum", 1f, 1, 1), ("Gold Jug", 1f, 1, 1),
                ("Silver Jug", 1f, 1, 1), ("Gold Fork", 0.8f, 1, 1), ("Silver Fork", 0.6f, 1, 1), ("Gold Spoon", 0.8f, 1, 1), ("Silver Spoon", 0.6f, 1, 1),
                ("Tiger's Eye", 1.5f, 1, 3), ("Agate", 1.5f, 1, 3), ("Gold Chain", 1f, 1, 1), ("Silver Chain", 1f, 1, 1), ("Gold Bracelet", 1f, 1, 1), ("Silver Bracelet", 1f, 1, 1),
                ("Cervelliere", 0.6f, 1, 1), ("Great Bascinet", 0.5f, 1, 1), ("Small Coin Pouch", 0.8f, 1, 1)
            }.Concat(Pieces(0.6f, "Veinworker")).Concat(Pieces(0.15f, "Class")).Concat(Pieces(0.4f, DungeonWardrobe.Cloaks)).Concat(Pieces(0.4f, DungeonWardrobe.Rings)).ToArray();
            (string name, float weight, int min, int max)[] coffin = new (string, float, int, int)[]
            {
                ("Gold Coins", 5f, 2, 10), ("Ruby", 1f, 1, 1), ("Sapphire", 1f, 1, 1), ("Ancient Scroll", 1f, 1, 1),
                ("Arming Sword", 0.8f, 1, 1), ("Veinworker Hood", 0.8f, 1, 1), ("Bandage", 2f, 1, 2), ("Gold Goblet", 1f, 1, 1),
                ("Silver Chalice", 1f, 1, 1), ("Pearl Necklace", 0.5f, 1, 1), ("Troll's Blood", 0.4f, 1, 1),
                ("Gold Chain", 0.5f, 1, 1), ("Silver Chain", 0.5f, 1, 1), ("Gold Bracelet", 0.5f, 1, 1), ("Silver Bracelet", 0.5f, 1, 1), ("Gold Chalice", 0.4f, 1, 1),
                ("Agate", 0.5f, 1, 1), ("Cloth Scraps", 1f, 1, 3), ("Sturdy Cloth", 0.4f, 1, 1), ("Leather Scraps", 0.6f, 1, 2),
                ("Leather Coif", 0.6f, 1, 1)
            }.Concat(Pieces(0.8f, BattleCharacterBuilder.PauperOutfit)).Concat(Pieces(0.04f, "Class")).Concat(Pieces(0.1f, DungeonWardrobe.Cloaks)).Concat(Pieces(0.25f, DungeonWardrobe.Rings)).ToArray();
            (string name, float weight, int min, int max)[] barrel = new (string, float, int, int)[]
            {
                ("Gold Coins", 4f, 1, 6), ("Bandage", 3f, 1, 2), ("Torch", 2f, 1, 1), ("Potion of Healing", 2f, 1, 1), ("Ale", 2f, 1, 2), ("Throwing Knife", 1f, 1, 2), ("Lockpick", 1f, 1, 1),
                ("Crossbow Bolts", 1.5f, 4, 10), ("Arrows", 1.5f, 5, 15),("Empty Bottle", 2f, 1, 1), ("Cloth Scraps", 1.5f, 1, 3), ("Leather Scraps", 1f, 1, 3), ("Metal Scraps", 1.5f, 1, 3),
                ("Simple Cloth", 0.6f, 1, 2), ("Simple Leather", 0.6f, 1, 2), ("Metal Ingot", 0.2f, 1, 1), ("Silver Fork", 0.4f, 1, 1), ("Silver Spoon", 0.4f, 1, 1)
            }.Concat(Pieces(0.6f, BattleCharacterBuilder.PauperOutfit)).ToArray();
            (string name, float weight, int min, int max)[] bookshelf = new (string, float, int, int)[]
            {
                ("Ancient Scroll", 4f, 1, 2), ("Potion of Protection", 2f, 1, 1), ("Potion of Healing", 2f, 1, 1), ("Gold Coins", 2f, 2, 8), ("Magic Staff", 0.5f, 1, 1), ("Sapphire", 1f, 1, 1),
                ("Potion of Invisibility", 1.5f, 1, 1), ("Silver Candlestick", 0.6f, 1, 1), ("Empty Bottle", 0.8f, 1, 1), ("Simple Cloth", 0.4f, 1, 1), ("Agate", 0.4f, 1, 1)
            };
            (string name, float weight, int min, int max)[] monster = new (string, float, int, int)[]
            {
                ("Gold Coins", 5f, 1, 6), ("Bandage", 2f, 1, 1), ("Ruby", 0.5f, 1, 1), ("Potion of Healing", 1f, 1, 1),
                ("Gold Ore", 0.6f, 1, 2), ("Silver Chalice", 0.3f, 1, 1), ("Leather Scraps", 1f, 1, 2), ("Cloth Scraps", 1f, 1, 2), ("Metal Scraps", 0.8f, 1, 2),
                ("Tiger's Eye", 0.3f, 1, 1), ("Agate", 0.4f, 1, 1), ("Silver Chain", 0.2f, 1, 1), ("Empty Bottle", 0.4f, 1, 1)
            }.Concat(Pieces(0.4f, "Veinworker")).ToArray();
            // The mage's own lore loot on top of what any monster carries (DD-016): staves and spellbooks.
            (string name, float weight, int min, int max)[] mage = monster.Concat(new (string, float, int, int)[]
            {
                ("Magic Staff", 1.2f, 1, 1), ("Spellbook", 1f, 1, 1), ("Ancient Scroll", 1f, 1, 1)
            }).ToArray();
            (string name, float weight, int min, int max)[] treasury =
            {
                ("Gold Coins", 6f, 15, 25), ("Gold Coin Purse", 5f, 1, 2), ("Gold Coin Bag", 2f, 1, 1), ("Gold Ingot", 3f, 1, 3), ("Gold Ore", 2f, 2, 5),
                ("Gold Crown", 0.6f, 1, 1), ("Gold Candelabrum", 1f, 1, 1), ("Gold Goblet", 1.5f, 1, 1), ("Gold Chalice", 1.5f, 1, 1), ("Gold Chain", 1f, 1, 1)
            };
            // The warrior's own gear on top of what any monster carries (DD-016).
            (string name, float weight, int min, int max)[] warrior = monster.Concat(new (string, float, int, int)[]
            {
                ("Arming Sword", 1.5f, 1, 1), ("Écu", 1f, 1, 1), ("Round Shield", 0.8f, 1, 1)
            }).ToArray();

            return new Dictionary<string, LootTableConfig>
            {
                ["ChestCommon"] = BuildLootTable(database, "ChestCommon", common, 2, 4, new[] { 15f, 45f, 25f, 10f, 4f, 0.9f, 0.1f }, 0f),
                ["ChestLarge"] = BuildLootTable(database, "ChestLarge", common, 3, 6, new[] { 8f, 40f, 30f, 14f, 6f, 1.7f, 0.3f }, 0f),
                ["ChestOrnate"] = BuildLootTable(database, "ChestOrnate", ornate, 3, 6, new[] { 0f, 0f, 35f, 35f, 20f, 8f, 2f }, 0f),
                ["Coffin"] = BuildLootTable(database, "Coffin", coffin, 1, 3, new[] { 15f, 45f, 25f, 10f, 4f, 0.9f, 0.1f }, 0.15f),
                ["Barrel"] = BuildLootTable(database, "Barrel", barrel, 1, 2, new[] { 30f, 55f, 12f, 3f, 0f, 0f, 0f }, 0.3f),
                ["Bookshelf"] = BuildLootTable(database, "Bookshelf", bookshelf, 1, 3, new[] { 10f, 45f, 30f, 10f, 4f, 1f, 0f }, 0.2f),
                // Corpses are searched like chests: a common monster carries a thing or two, the boss a golden chest's worth.
                ["Monster"] = BuildLootTable(database, "Monster", monster, 1, 2, new[] { 25f, 55f, 15f, 4f, 1f, 0f, 0f }, 0.3f),
                ["Warrior"] = BuildLootTable(database, "Warrior", warrior, 1, 3, new[] { 20f, 55f, 18f, 5f, 2f, 0f, 0f }, 0.15f),
                ["Mage"] = BuildLootTable(database, "Mage", mage, 1, 3, new[] { 20f, 55f, 18f, 5f, 2f, 0f, 0f }, 0.15f),
                ["Boss"] = BuildLootTable(database, "Boss", ornate, 3, 4, new[] { 0f, 0f, 30f, 35f, 22f, 10f, 3f }, 0f),
                // The piles of the Great Hall's treasury, the reward of its three seals.
                ["Treasury"] = BuildLootTable(database, "Treasury", treasury, 3, 5, new[] { 0f, 10f, 35f, 30f, 17f, 6f, 2f }, 0f,
                    new[] { ("Coin Sack", 0.005f), ("Coin Chest", 0.001f) })
            };
        }

        private static LootTableConfig BuildLootTable(ItemDatabase database, string name, (string name, float weight, int min, int max)[] entries,
            int minRolls, int maxRolls, float[] rarityWeights, float emptyChance, (string name, float chance)[] rare = null)
        {
            LootTableConfig table = BattleEditorUtility.LoadOrCreate<LootTableConfig>($"{LootFolder}/{name}.asset");
            SerializedObject so = new SerializedObject(table);
            SerializedProperty array = so.FindProperty("_entries");
            array.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                ItemConfig item = database.Find(entries[i].name);

                if (item == null)
                    Debug.LogWarning($"Loot table {name}: unknown item {entries[i].name}");

                element.FindPropertyRelative("_item").objectReferenceValue = item;
                element.FindPropertyRelative("_weight").floatValue = entries[i].weight;
                element.FindPropertyRelative("_minCount").intValue = entries[i].min;
                element.FindPropertyRelative("_maxCount").intValue = entries[i].max;
            }

            BattleEditorUtility.Set(so, "_minRolls", minRolls);
            BattleEditorUtility.Set(so, "_maxRolls", maxRolls);
            BattleEditorUtility.Set(so, "_rarityWeights", rarityWeights);
            BattleEditorUtility.Set(so, "_emptyChance", emptyChance);
            rare ??= System.Array.Empty<(string, float)>();
            SerializedProperty rares = so.FindProperty("_rare");
            rares.arraySize = rare.Length;

            for (int i = 0; i < rare.Length; i++)
            {
                rares.GetArrayElementAtIndex(i).FindPropertyRelative("_item").objectReferenceValue = database.Find(rare[i].name);
                rares.GetArrayElementAtIndex(i).FindPropertyRelative("_chance").floatValue = rare[i].chance;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            return table;
        }

        private static InventoryComponent AddInventory(GameObject root, ItemDatabase database, int width, int height, bool hasEquipment, string name)
        {
            GameObject holder = BattleEditorUtility.CreateChild(name, root.transform);
            InventoryComponent inventory = holder.AddComponent<InventoryComponent>();
            SerializedObject so = new SerializedObject(inventory);
            BattleEditorUtility.Set(so, "_database", database);
            BattleEditorUtility.Set(so, "_width", width);
            BattleEditorUtility.Set(so, "_height", height);
            BattleEditorUtility.Set(so, "_hasEquipment", hasEquipment);
            so.ApplyModifiedPropertiesWithoutUndo();

            return inventory;
        }

        internal static BoxCollider AddInteractCollider(GameObject root, Vector3 center, Vector3 size)
        {
            GameObject trigger = BattleEditorUtility.CreateChild("Interact", root.transform);
            trigger.layer = LayerMask.NameToLayer(InteractableLayer);
            BoxCollider collider = trigger.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = center;
            collider.size = size;

            return collider;
        }

        private static void BuildAdventurer(BattleContentBuilder.Loadout[] loadouts, GameObject arrow, GameObject orb, ItemDatabase database,
            ClassConfig[] classes, DungeonConfig config, Dictionary<string, WeaponConfig> weapons, GameObject worldItem, GameObject corpse, GameObject campfire,
            ArmorPieceSetConfig pieceSet, AbilityZoneComponent zone, AbilityVfxConfig vfx)
        {
            BattleContentBuilder.FighterParts parts = BattleContentBuilder.CreateFighter(loadouts, arrow, orb, 2, "Adventurer");
            BattleContentBuilder.WidenPlayer(parts);
            GameObject root = parts.Root;
            BattleEditorUtility.Set(parts.Fighter, "_respawnDelay", 0f);

            InventoryComponent inventory = AddInventory(root, database, BagWidth, BagHeight, true, "Inventory");
            InventoryActionsComponent actions = root.AddComponent<InventoryActionsComponent>();
            BattleEditorUtility.Set(actions, "_inventory", inventory);
            StatusEffectComponent effects = root.AddComponent<StatusEffectComponent>();
            BattleEditorUtility.Set(effects, "_health", parts.Health);

            AdventurerComponent adventurer = root.AddComponent<AdventurerComponent>();
            SerializedObject so = new SerializedObject(adventurer);
            BattleEditorUtility.Set(so, "_fighter", parts.Fighter);
            BattleEditorUtility.Set(so, "_inventory", inventory);
            BattleEditorUtility.Set(so, "_actions", actions);
            BattleEditorUtility.Set(so, "_effects", effects);
            BattleEditorUtility.Set(so, "_database", database);
            BattleEditorUtility.Set(so, "_classes", classes);
            BattleEditorUtility.Set(so, "_config", config);
            BattleEditorUtility.Set(so, "_interactMask", (LayerMask)(1 << LayerMask.NameToLayer(InteractableLayer)));
            BattleEditorUtility.Set(so, "_worldItemPrefab", worldItem.GetComponent<NetworkObject>());
            BattleEditorUtility.Set(so, "_corpsePrefab", corpse.GetComponent<NetworkObject>());
            BattleEditorUtility.Set(so, "_campfirePrefab", campfire.GetComponent<NetworkObject>());
            BattleEditorUtility.Set(so, "_zonePrefab", zone);
            BattleEditorUtility.Set(so, "_fistsWeapon", weapons[DungeonWeaponLibrary.Fists]);
            BattleEditorUtility.Set(so, "_fistsWithShield", DungeonWeaponLibrary.WithShield(DungeonWeaponLibrary.Fists).Select(prefix => weapons[prefix]).ToArray());
            BattleEditorUtility.Set(so, "_torchWeapon", weapons[DungeonWeaponLibrary.Torch]);
            BattleEditorUtility.Set(so, "_formWeapons", new[] { weapons[DungeonWeaponLibrary.RatBite] });
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform rightHand = parts.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            Light torchLight = DungeonPropBuilder.PointLight(rightHand, new Vector3(0.14f, 0.08f, 0.5f), new Color(1f, 0.65f, 0.3f), 9f, 2.6f, false, true);
            torchLight.shadows = LightShadows.Hard;
            BattleEditorUtility.Set(torchLight.GetUniversalAdditionalLightData(),"m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
            torchLight.enabled = false;
            Transform leftHand = parts.Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Light handGlow = DungeonPropBuilder.PointLight(leftHand, new Vector3(-0.1f, 0f, 0.02f), new Color(0.6f, 0.6f, 1f), 3f, 1.2f, false);
            handGlow.enabled = false;

            AdventurerVisualComponent visual = root.AddComponent<AdventurerVisualComponent>();
            so = new SerializedObject(visual);
            BattleEditorUtility.Set(so, "_adventurer", adventurer);
            BattleEditorUtility.Set(so, "_animator", parts.Animator);
            BattleEditorUtility.Set(so, "_model", parts.Model);
            BattleEditorUtility.Set(so, "_torchLight", torchLight);
            BattleEditorUtility.Set(so, "_handGlow", handGlow);
            BattleEditorUtility.Set(so, "_pieceSet", pieceSet);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleEditorUtility.Set(root.AddComponent<FootstepComponent>(), "_fighter", parts.Fighter);
            BattleEditorUtility.Set(root.AddComponent<AdventurerSoundComponent>(), "_adventurer", adventurer);
            AddSpellCharge(root, adventurer, parts.Animator);
            AbilityVfxBuilder.Attach(root, effects, vfx);
            TrackingViewComponent tracking = root.AddComponent<TrackingViewComponent>();
            BattleEditorUtility.Set(tracking, "_adventurer", adventurer);
            BattleEditorUtility.Set(tracking, "_material", FootprintMaterial());
            BattleContentBuilder.SavePrefab(root, Prefab("Adventurer"));
        }

        /// A glowing core and sparks round it, tinted with the spell at run time.
        private static void AddSpellCharge(GameObject root, AdventurerComponent adventurer, Animator animator)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_BLENDMODE_ADD");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, $"{DungeonPropBuilder.MaterialsFolder}/SpellGlow.mat");

            Transform ball = new GameObject("SpellCharge").transform;
            ball.SetParent(root.transform, false);
            ParticleSystem core = SpellParticles(ball, "Core", material, ParticleSystemSimulationSpace.Local, 90f, 0.25f, 0.16f, 0.02f, 0.02f);
            ParticleSystem sparks = SpellParticles(ball, "Sparks", material, ParticleSystemSimulationSpace.World, 35f, 0.45f, 0.018f, 0.35f, 0.04f);
            ParticleSystem.NoiseModule noise = sparks.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 3f;
            Light light = DungeonPropBuilder.PointLight(ball, Vector3.zero, Color.white, 2.5f, 0.8f, false);

            SpellChargeComponent charge = root.AddComponent<SpellChargeComponent>();
            SerializedObject so = new SerializedObject(charge);
            BattleEditorUtility.Set(so, "_adventurer", adventurer);
            BattleEditorUtility.Set(so, "_animator", animator);
            BattleEditorUtility.Set(so, "_weapons", root.GetComponentInChildren<WeaponViewComponent>());
            BattleEditorUtility.Set(so, "_ball", ball);
            BattleEditorUtility.Set(so, "_particles", new[] { core, sparks });
            BattleEditorUtility.Set(so, "_light", light);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ParticleSystem SpellParticles(Transform parent, string name, Material material, ParticleSystemSimulationSpace space, float rate,
            float life, float size, float speed, float radius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.simulationSpace = space;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 100;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return particles;
        }

        public static GameObject BuildPreviewRig(ArmorPieceSetConfig pieceSet)
        {
            GameObject root = new GameObject("PreviewRig");
            int layer = LayerMask.NameToLayer(DungeonUiBuilder.PreviewLayer);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), root.transform);
            model.name = "Model";
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            BattlePoseRig.CreateSockets(animator);
            BattleEditorUtility.SetLayerRecursively(root, layer);

            return BattleContentBuilder.SavePrefab(root, Prefab("PreviewRig"));
        }

        private static ArmorPieceSetConfig BuildArmorPieceSet()
        {
            GameObject[] armorPieces = BuildArmorPieces();
            ArmorPieceSetConfig config = BattleEditorUtility.LoadOrCreate<ArmorPieceSetConfig>($"{ConfigsFolder}/ArmorPieces.asset");
            SerializedObject so = new SerializedObject(config);
            SerializedProperty entries = so.FindProperty("_entries");
            (ArmorVisual visual, int prefab, HumanBodyBones bone, bool mirrored)[] mapping = ArmorMapping();
            entries.arraySize = mapping.Length;

            for (int i = 0; i < mapping.Length; i++)
            {
                SerializedProperty element = entries.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Visual").intValue = (int)mapping[i].visual;
                element.FindPropertyRelative("Prefab").objectReferenceValue = armorPieces[mapping[i].prefab];
                element.FindPropertyRelative("Bone").intValue = (int)mapping[i].bone;
                element.FindPropertyRelative("IsMirrored").boolValue = mapping[i].mirrored;
            }

            SetOutfits(so);
            so.ApplyModifiedPropertiesWithoutUndo();

            return config;
        }

        /// The looks of the outfit pieces: which parts of the character model each shows, in which material.
        private static void SetOutfits(SerializedObject pieceSet)
        {
            SerializedProperty outfits = pieceSet.FindProperty("_outfits");
            outfits.arraySize = 0;

            foreach (ItemDef def in Outfits(DungeonItemLibrary.CreateItems()))
            {
                foreach (OutfitPart part in def.Parts)
                {
                    SerializedProperty element = outfits.GetArrayElementAtIndex(outfits.arraySize++);
                    element.FindPropertyRelative("Visual").intValue = (int)def.Visual;
                    element.FindPropertyRelative("Part").intValue = (int)part;
                    element.FindPropertyRelative("Material").objectReferenceValue = BattleCharacterBuilder.LoadMaterial(def.Material);
                }
            }
        }

        /// Clothes are skinned parts of the character model.
        private static IEnumerable<ItemDef> Outfits(List<ItemDef> defs)
        {
            return defs.Where(def => def.Parts != null);
        }

        /// Static T-pose figures of every outfit piece, used to render the item icons.
        private static Dictionary<ArmorVisual, GameObject> BuildOutfitModels(List<ItemDef> defs)
        {
            Dictionary<ArmorVisual, GameObject> models = new();

            foreach (ItemDef def in Outfits(defs).Where(def => def.Mesh == null))
                models[def.Visual] = BuildOutfitModel(def);

            foreach ((ArmorVisual visual, Vector3 _, Vector3 _) in s_helmets)
                models[visual] = BuildHelmet(visual);

            models[ArmorVisual.PeasantHead] = BuildHood();
            models[ArmorVisual.LeatherCoif] = BuildCoif();

            return models;
        }

        private static GameObject BuildOutfitModel(ItemDef def)
        {
            GameObject root = BattleCharacterBuilder.CreateOutfitModel("Armor_" + def.Visual, BattleCharacterBuilder.LoadMaterial(def.Material), def.Parts);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ArmorFolder}/{root.name}.prefab");
            Object.DestroyImmediate(root);

            return prefab;
        }

        /// The outfit of the guardian statues of the decor, which the living statue wears too.
        private static readonly OutfitPart[] s_guardianOutfit =
        {
            OutfitPart.RangerBody, OutfitPart.RangerArms, OutfitPart.RangerBracers, OutfitPart.RangerBelt1, OutfitPart.RangerBelt2,
            OutfitPart.RangerPauldron, OutfitPart.RangerHood, OutfitPart.RangerLegs, OutfitPart.RangerBoots
        };

        private sealed class MonsterDef
        {
            public string Name;
            public string DisplayName;
            public int Health;
            public float Damage;
            public float MoveSpeed;
            public float ActionSpeed;
            public float Aggro;
            public bool IsRanged;
            public bool CanBlock;
            public bool PicksAttack;
            public bool IsDirect;
            public bool IsDormant;
            /// Falls apart into flying bones when it dies (BoneBurstComponent) instead of folding into a heap: every bare skeleton, a robe would be torn.
            public bool IsBursting;
            /// Its Tripo body: Models/Monsters/{Model}.
            public string Model = "Skeleton";
            /// How badly the model limps on its right leg, 0..1 (RetargetedModelComponent).
            public float Limp;
            public int WeaponIndex;
            public int Experience;
            public LootTableConfig Loot;
            public Material Body;
            public float Scale;
            public bool IsBoss;
            public float Lunge;
            public float Charge;
            public float HitSlow;
            /// Radius of its calm walk round the post; 0 = stands there.
            public float Patrol;
            /// A beam caster (the skeleton mage) when its range is set.
            public MonsterSpell Spell;
            /// Seconds between its attacks; zero = the common pause.
            public Vector2 Pause;
            public DungeonSound Voice = DungeonSound.Rattle;
            public float Armor = -0.22f;
            public (ArmorVisual, Color)[] Attachments = System.Array.Empty<(ArmorVisual, Color)>();
        }

        private static (ArmorVisual, int, HumanBodyBones, bool)[] ArmorMapping()
        {
            return new[]
            {
                (ArmorVisual.Skull, 0, HumanBodyBones.Head, false), (ArmorVisual.Ribcage, 1, HumanBodyBones.Spine, false),
                (ArmorVisual.Cervelliere, 2, HumanBodyBones.Head, false), (ArmorVisual.GreatBascinet, 3, HumanBodyBones.Head, false),
                (ArmorVisual.PeasantHead, 4, HumanBodyBones.Head, false), (ArmorVisual.LeatherCoif, 5, HumanBodyBones.Head, false)
            };
        }

        /// A Tripo helmet (0.98 m tall, face to +Z) fitted on the head bone of the Character Creator man. A prefab that exists keeps
        /// its root: the fit editor (AnimationEditor scene, Equipment Fit) saves the fit there.
        private static GameObject BuildHelmet(ArmorVisual visual)
        {
            (ArmorVisual _, Vector3 position, Vector3 scale) = s_helmets.First(helmet => helmet.Visual == visual);
            string path = $"{ArmorFolder}/Armor_{visual}.prefab";
            Transform fitted = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.transform;
            GameObject root = new GameObject("Armor_" + visual);
            root.transform.SetLocalPositionAndRotation(fitted != null ? fitted.localPosition : position, fitted != null ? fitted.localRotation : Quaternion.identity);
            root.transform.localScale = fitted != null ? fitted.localScale : scale;
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{HelmetModelsFolder}/{visual}/{visual}.fbx"), root.transform);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            return prefab;
        }

        /// What shows a monster's bones through its body, parented to bones: index order matches ArmorMapping.
        private static GameObject[] BuildArmorPieces()
        {
            Material dark = BattleEditorUtility.GetMaterial("ArmorDark", new Color(0.12f, 0.1f, 0.08f), 0.1f, 0.3f);
            const PrimitiveType sphere = PrimitiveType.Sphere;
            const PrimitiveType cube = PrimitiveType.Cube;

            return new[]
            {
                Composite("Armor_Skull", root =>
                {
                    Part(root, sphere, new Vector3(0.045f, 0.1f, 0.1f), new Vector3(0.06f, 0.05f, 0.04f), dark, default, true);
                    Part(root, sphere, new Vector3(-0.045f, 0.1f, 0.1f), new Vector3(0.06f, 0.05f, 0.04f), dark, default, true);
                    Part(root, cube, new Vector3(0f, 0.0f, 0.09f), new Vector3(0.1f, 0.03f, 0.05f), dark, default, true);
                    Part(root, cube, new Vector3(0f, 0.045f, 0.1f), new Vector3(0.08f, 0.01f, 0.03f), dark, default, true);
                }),
                Composite("Armor_Ribcage", root =>
                {
                    for (int i = 0; i < 4; i++)
                        Part(root, cube, new Vector3(0f, 0.28f - i * 0.055f, 0.14f), new Vector3(0.3f - i * 0.02f, 0.015f, 0.03f), dark, default, true);

                    Part(root, cube, new Vector3(0f, 0.2f, 0.15f), new Vector3(0.03f, 0.3f, 0.02f), dark, default, true);
                }),
                BuildHelmet(ArmorVisual.Cervelliere),
                BuildHelmet(ArmorVisual.GreatBascinet),
                BuildHood(),
                BuildCoif()
            };
        }

        /// The leather coif: the Tripo model cut at the rim. The cap is a plain mesh; the chin straps below CoifStrapTop are a cloth
        /// held at the top and swinging more the lower it hangs. A prefab that exists keeps its root (the fit editor saves the fit there).
        private static GameObject BuildCoif()
        {
            const ArmorVisual visual = ArmorVisual.LeatherCoif;
            string path = $"{ArmorFolder}/Armor_{visual}.prefab";
            Transform fitted = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.transform;
            Transform node = AssetDatabase.LoadAssetAtPath<GameObject>($"{HelmetModelsFolder}/{visual}/{visual}.fbx").GetComponentInChildren<MeshFilter>().transform;
            Mesh source = node.GetComponent<MeshFilter>().sharedMesh;
            Material material = AssetDatabase.LoadAssetAtPath<Material>($"{HelmetModelsFolder}/{visual}/{visual}.mat");
            Vector3[] vertices = source.vertices;
            int[] triangles = source.triangles;
            List<int> cap = new();
            List<int> straps = new();

            for (int i = 0; i < triangles.Length; i += 3)
            {
                bool isStrap = Mathf.Min(vertices[triangles[i]].z, vertices[triangles[i + 1]].z, vertices[triangles[i + 2]].z) < CoifStrapTop;
                (isStrap ? straps : cap).AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
            }

            GameObject root = new GameObject("Armor_" + visual);
            root.transform.SetLocalPositionAndRotation(fitted != null ? fitted.localPosition : new Vector3(0f, -0.09f, 0f), fitted != null ? fitted.localRotation : Quaternion.identity);
            root.transform.localScale = fitted != null ? fitted.localScale : Vector3.one * 0.3f;

            GameObject capPart = BattleEditorUtility.CreateChild("Cap", root.transform);
            capPart.transform.SetLocalPositionAndRotation(node.localPosition, node.localRotation);
            capPart.AddComponent<MeshFilter>().sharedMesh = CoifPart(source, cap, $"{ArmorFolder}/Armor_{visual}_Cap.asset");
            capPart.AddComponent<MeshRenderer>().sharedMaterial = material;

            GameObject strapPart = BattleEditorUtility.CreateChild("Straps", root.transform);
            strapPart.transform.SetLocalPositionAndRotation(node.localPosition, node.localRotation);
            SkinnedMeshRenderer renderer = strapPart.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = CoifPart(source, straps, $"{ArmorFolder}/Armor_{visual}_Straps.asset");
            renderer.sharedMaterial = material;
            renderer.updateWhenOffscreen = true;
            Cloth cloth = strapPart.AddComponent<Cloth>();
            cloth.stretchingStiffness = 1f;
            cloth.bendingStiffness = 0.7f;
            cloth.damping = 0.4f;
            cloth.friction = 0.5f;
            cloth.worldVelocityScale = 0.6f;
            cloth.worldAccelerationScale = 0.8f;
            // The top of each strap is sewn to the cap; lower down it may stray further from the rest pose. Cloth vertices come in mesh
            // axes times the scale (model Z is the root's Y); the distance is in metres.
            float scale = root.transform.localScale.y;
            cloth.coefficients = cloth.vertices.Select(vertex => new ClothSkinningCoefficient
            {
                maxDistance = Mathf.Max(0f, CoifStrapTop - 0.03f - vertex.z / scale) * scale * 0.6f,
                collisionSphereDistance = float.MaxValue
            }).ToArray();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            return prefab;
        }

        /// The triangles of a mesh as a mesh of their own (only the vertices they use), saved at the path.
        private static Mesh CoifPart(Mesh source, List<int> triangles, string path)
        {
            Dictionary<int, int> map = new();
            int[] remapped = triangles.Select(index => map.TryGetValue(index, out int mapped) ? mapped : map[index] = map.Count).ToArray();
            int[] used = map.OrderBy(pair => pair.Value).Select(pair => pair.Key).ToArray();
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            Vector2[] uvs = source.uv;
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (mesh == null)
                AssetDatabase.CreateAsset(mesh = new Mesh(), path);

            mesh.Clear();
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(used.Select(i => vertices[i]).ToArray());
            mesh.SetNormals(used.Select(i => normals[i]).ToArray());
            mesh.SetTangents(used.Select(i => tangents[i]).ToArray());
            mesh.SetUVs(0, used.Select(i => uvs[i]).ToArray());
            mesh.SetTriangles(remapped, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            return mesh;
        }

        /// The veinworker hood: the skinned male cut baked in the rest pose into a plain mesh in head bone space, fitted on the head bone
        /// like a helmet. A prefab that exists keeps its root (the fit editor saves the fit there).
        private static GameObject BuildHood()
        {
            const string name = "Armor_" + nameof(ArmorVisual.PeasantHead);
            string path = $"{ArmorFolder}/{name}.prefab";
            Transform fitted = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.transform;
            GameObject character = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            SkinnedMeshRenderer source = character.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(renderer => renderer.name == "Male_Ranger_Head_Hood");
            Matrix4x4 toHead = character.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).worldToLocalMatrix * source.transform.localToWorldMatrix;
            Mesh skinned = new Mesh();
            source.BakeMesh(skinned);
            string meshPath = $"{ArmorFolder}/{name}_Mesh.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

            if (mesh == null)
                AssetDatabase.CreateAsset(mesh = new Mesh(), meshPath);

            mesh.Clear();
            mesh.CombineMeshes(Enumerable.Range(0, skinned.subMeshCount).Select(sub => new CombineInstance { mesh = skinned, subMeshIndex = sub, transform = toHead }).ToArray(), false, true);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Material[] materials = source.sharedMaterials;
            materials[0] = BattleCharacterBuilder.LoadMaterial(BattleCharacterBuilder.RangerAltMaterial);
            Object.DestroyImmediate(character);
            Object.DestroyImmediate(skinned);

            GameObject root = new GameObject(name);
            root.transform.SetLocalPositionAndRotation(fitted != null ? fitted.localPosition : Vector3.zero, fitted != null ? fitted.localRotation : Quaternion.identity);
            root.transform.localScale = fitted != null ? fitted.localScale : Vector3.one;
            GameObject hood = BattleEditorUtility.CreateChild("Hood", root.transform);
            hood.AddComponent<MeshFilter>().sharedMesh = mesh;
            hood.AddComponent<MeshRenderer>().sharedMaterials = materials;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            return prefab;
        }

        private static GameObject Composite(string name, System.Action<Transform> build)
        {
            GameObject root = new GameObject(name);
            build(root.transform);

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ArmorFolder}/{name}.prefab");
            Object.DestroyImmediate(root);

            return prefab;
        }

        private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default, bool isFixed = false)
        {
            BattleEditorUtility.CreatePrimitive(type, isFixed ? "Fixed" : "Part", parent, position, euler, scale, material);
        }

        private static MonsterConfig BuildMonsterConfig(MonsterDef def)
        {
            MonsterConfig config = BattleEditorUtility.LoadOrCreate<MonsterConfig>($"{MonstersFolder}/{def.Name}.asset");
            SerializedObject so = new SerializedObject(config);
            BattleEditorUtility.Set(so, "_displayName", def.DisplayName);
            BattleEditorUtility.Set(so, "_maxHealth", def.Health);
            BattleEditorUtility.Set(so, "_damageMultiplier", def.Damage);
            BattleEditorUtility.Set(so, "_moveSpeed", def.MoveSpeed);
            BattleEditorUtility.Set(so, "_actionSpeed", def.ActionSpeed);
            BattleEditorUtility.Set(so, "_aggroRange", def.Aggro);
            BattleEditorUtility.Set(so, "_leashRange", def.IsBoss ? 16f : 24f);
            BattleEditorUtility.Set(so, "_armorReduction", def.IsBoss ? 0.1f : def.Armor);
            BattleEditorUtility.Set(so, "_magicReduction", def.IsBoss ? 0.1f : -0.17f);
            BattleEditorUtility.Set(so, "_weaponIndex", def.WeaponIndex);
            BattleEditorUtility.Set(so, "_experience", def.Experience);
            BattleEditorUtility.Set(so, "_lootTable", def.Loot);
            BattleEditorUtility.Set(so, "_isRanged", def.IsRanged);
            BattleEditorUtility.Set(so, "_canBlock", def.CanBlock);
            BattleEditorUtility.Set(so, "_picksAttack", def.PicksAttack);
            BattleEditorUtility.Set(so, "_isDirect", def.IsDirect);
            BattleEditorUtility.Set(so, "_isDormant", def.IsDormant);
            BattleEditorUtility.Set(so, "_bodyMaterial", def.Body);
            BattleEditorUtility.Set(so, "_scale", def.Scale);
            BattleEditorUtility.Set(so, "_isBoss", def.IsBoss);
            BattleEditorUtility.Set(so, "_lungeImpulse", def.Lunge);
            BattleEditorUtility.Set(so, "_chargeSpeed", def.Charge);
            BattleEditorUtility.Set(so, "_hitSlow", def.HitSlow);
            // A crossbowman shoots once in five seconds, its reload inside the pause.
            BattleEditorUtility.Set(so, "_attackPause", def.Pause != Vector2.zero ? def.Pause : def.IsBoss ? new Vector2(0.4f, 0.9f) : def.Name == "SkeletonCrossbowman" ? new Vector2(5f, 5f) : new Vector2(0.7f, 1.6f));
            BattleEditorUtility.Set(so, "_voice", def.Voice);
            BattleEditorUtility.Set(so, "_patrolRadius", def.Patrol);
            SerializedProperty spell = so.FindProperty("_spell");
            spell.FindPropertyRelative(nameof(MonsterSpell.Range)).floatValue = def.Spell.Range;
            spell.FindPropertyRelative(nameof(MonsterSpell.CastTime)).floatValue = def.Spell.CastTime;
            spell.FindPropertyRelative(nameof(MonsterSpell.TickInterval)).floatValue = def.Spell.TickInterval;
            spell.FindPropertyRelative(nameof(MonsterSpell.TickDamage)).intValue = def.Spell.TickDamage;
            spell.FindPropertyRelative(nameof(MonsterSpell.StartAngle)).floatValue = def.Spell.StartAngle;
            spell.FindPropertyRelative(nameof(MonsterSpell.BackAngle)).floatValue = def.Spell.BackAngle;
            spell.FindPropertyRelative(nameof(MonsterSpell.TrackSpeed)).floatValue = def.Spell.TrackSpeed;
            SerializedProperty attachments = so.FindProperty("_attachments");
            attachments.arraySize = def.Attachments.Length;

            for (int i = 0; i < def.Attachments.Length; i++)
            {
                attachments.GetArrayElementAtIndex(i).FindPropertyRelative("Visual").intValue = (int)def.Attachments[i].Item1;
                attachments.GetArrayElementAtIndex(i).FindPropertyRelative("Color").colorValue = def.Attachments[i].Item2;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            return config;
        }

        /// The skeleton monsters alone, without the full build: their clips, controllers, weapons and prefabs.
        public static void RebuildSkeletons()
        {
            SkeletonClipBuilder.Build();
            BattleContentBuilder.Loadout[] loadouts = BattleContentBuilder.BuildWeapons(out GameObject arrow, out GameObject orb);
            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            BuildSkeletons(loadouts, arrow, orb, database, BuildLootTables(database), AssetDatabase.LoadAssetAtPath<ArmorPieceSetConfig>($"{ConfigsFolder}/ArmorPieces.asset"));
            CombatSoundBuilder.Build();
            AssetDatabase.SaveAssets();
        }

        private static void BuildSkeletons(BattleContentBuilder.Loadout[] loadouts, GameObject arrow, GameObject orb, ItemDatabase database,
            Dictionary<string, LootTableConfig> loot, ArmorPieceSetConfig pieceSet)
        {
            BuildMonster(new MonsterDef { Name = "SkeletonSwordsman", IsDormant = true, DisplayName = "Skeleton Swordsman", Health = 117, Damage = 1.5f, MoveSpeed = 220f, ActionSpeed = 1f, Aggro = 10f, PicksAttack = true, WeaponIndex = Catalog(DungeonWeaponLibrary.SkeletonSword), Experience = 25, Scale = 1f, IsBursting = true, IsDirect = true, Patrol = 3.5f },
                loadouts, arrow, orb, database, pieceSet);
            BuildMonster(new MonsterDef { Name = "SkeletonArcher", IsDormant = true, Patrol = 3.5f, DisplayName = "Skeleton Archer", Health = 70, Damage = 1f, MoveSpeed = 210f, ActionSpeed = 0.85f, Aggro = 14f, IsRanged = true, WeaponIndex = Catalog(DungeonWeaponLibrary.Bow), Experience = 25, Loot = loot["Monster"], Scale = 1f, IsBursting = true },
                loadouts, arrow, orb, database, pieceSet);
            BuildMonster(new MonsterDef { Name = "SkeletonCrossbowman", IsDormant = true, Patrol = 3.5f, DisplayName = "Skeleton Crossbowman", Health = 80, Damage = 1f, MoveSpeed = 200f, ActionSpeed = 0.8f, Aggro = 15f, IsRanged = true, WeaponIndex = Catalog(DungeonWeaponLibrary.SkeletonCrossbow), Experience = 30, Loot = loot["Monster"], Scale = 1f, IsBursting = true },
                loadouts, arrow, orb, database, pieceSet);
            BuildMonster(new MonsterDef { Name = "SkeletonWarrior", IsDormant = true, Patrol = 3.5f, PicksAttack = true, DisplayName = "Skeleton Warrior", Health = 165, Damage = 1.3f, MoveSpeed = 200f, ActionSpeed = 0.85f, Aggro = 10f, CanBlock = true, WeaponIndex = Catalog(DungeonWeaponLibrary.SkeletonSwordEcu), Experience = 40, Loot = loot["Warrior"], Scale = 1f,
                Armor = 0.15f, IsBursting = true }, loadouts, arrow, orb, database, pieceSet);
            // Caster: patrols a small area at a walk, turns to the target, casts for 3 s, then holds a dark beam on its chest (MonsterSpellComponent).
            BuildMonster(new MonsterDef { Name = "SkeletonMage", Model = "SkeletonMage", DisplayName = "Skeleton Mage", Health = 80, Damage = 1f, MoveSpeed = 200f, ActionSpeed = 1f, Aggro = 13f,
                WeaponIndex = Catalog(DungeonWeaponLibrary.SkeletonStaff), Experience = 35, Loot = loot["Mage"], Scale = 1f, IsDirect = true, Patrol = 3.5f,
                Spell = new MonsterSpell { Range = 12f, CastTime = 3f, TickInterval = 0.5f, TickDamage = 5, StartAngle = 10f, BackAngle = 100f, TrackSpeed = 45f } },
                loadouts, arrow, orb, database, pieceSet);
        }

        private static void BuildMonster(MonsterDef def, BattleContentBuilder.Loadout[] loadouts, GameObject arrow, GameObject orb, ItemDatabase database,
            ArmorPieceSetConfig pieceSet)
        {
            MonsterConfig config = BuildMonsterConfig(def);
            BattleContentBuilder.FighterParts parts = BattleContentBuilder.CreateFighter(loadouts, arrow, orb, 1, def.Name);
            GameObject root = parts.Root;
            BattleEditorUtility.Set(parts.Fighter, "_respawnDelay", 0f);
            parts.Animator.transform.localScale = Vector3.one * def.Scale;
            DungeonSkeletonBuilder.Attach(root, parts.Animator, def.Model, def.Limp);
            SkeletonClipBuilder.Attach(root, parts.Animator, def.Name);

            root.GetComponent<CharacterController>().radius = 0.3f * def.Scale;
            root.GetComponent<CharacterController>().height = 1.85f * def.Scale;
            root.GetComponent<CharacterController>().center = new Vector3(0f, 0.925f * def.Scale, 0f);
            parts.Move.Blocker.radius *= def.Scale;
            parts.Move.Blocker.height *= def.Scale;
            parts.Move.Blocker.center *= def.Scale;

            // Block boxes ride the scaled skeleton; Fusion hitboxes ignore transform scale, so their extents follow by hand.
            foreach (ZoneHitbox hitbox in root.GetComponentsInChildren<ZoneHitbox>(true))
            {
                if (hitbox.Zone == HitZone.Block)
                    hitbox.BoxExtents *= def.Scale;
            }

            // The dead skeleton is a heap at its feet: the loot trigger covers the heap.
            MonsterComponent monster = AddMonsterLogic(parts, def, config, database, pieceSet, new Vector3(0f, 0.4f, 0f) * def.Scale, new Vector3(1.4f, 0.8f, 1.6f) * def.Scale);

            SerializedObject calm = new SerializedObject(root.AddComponent<MonsterCalmComponent>());
            BattleEditorUtility.Set(calm, "_monster", monster);
            BattleEditorUtility.Set(calm, "_anim", root.GetComponent<FighterAnimComponent>());
            calm.ApplyModifiedPropertiesWithoutUndo();

            if (def.IsDormant)
                DungeonSkeletonBuilder.AddFold(root, parts.Animator, monster);

            if (def.IsBursting)
                DungeonSkeletonBuilder.AddBurst(root, parts.Animator, monster);

            if (def.Spell.Range > 0f)
                AddSpell(root, parts.Animator, monster);

            BattleEditorUtility.Set(root.AddComponent<FootstepComponent>(), "_fighter", parts.Fighter);
            BattleContentBuilder.SavePrefab(root, Prefab(def.Name));
        }

        /// A living statue: the adventurer rig itself in the guardian statues' outfit, every surface stone, so it passes for decor; fists.
        private static void BuildStatue(MonsterDef def, BattleContentBuilder.Loadout[] loadouts, GameObject arrow, GameObject orb, ItemDatabase database,
            ArmorPieceSetConfig pieceSet)
        {
            MonsterConfig config = BuildMonsterConfig(def);
            BattleContentBuilder.FighterParts parts = BattleContentBuilder.CreateFighter(loadouts, arrow, orb, 1, def.Name);
            GameObject root = parts.Root;
            BattleEditorUtility.Set(parts.Fighter, "_respawnDelay", 0f);
            CharacterModelComponent model = parts.Animator.GetComponent<CharacterModelComponent>();
            model.SetFemale(false);

            foreach (OutfitPart part in s_guardianOutfit)
                model.Show(part, null, Color.white);

            Material stone = DungeonPropBuilder.StoneWall;

            foreach (Renderer renderer in parts.Animator.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = System.Array.ConvertAll(renderer.sharedMaterials, _ => stone);

            MonsterComponent monster = AddMonsterLogic(parts, def, config, database, pieceSet, Vector3.zero, Vector3.one);
            StatueComponent statue = root.AddComponent<StatueComponent>();
            SerializedObject so = new SerializedObject(statue);
            BattleEditorUtility.Set(so, "_monster", monster);
            BattleEditorUtility.Set(so, "_animator", parts.Animator);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleEditorUtility.Set(root.GetComponent<MonsterBrainComponent>(), "_statue", statue);
            BattleEditorUtility.Set(root.AddComponent<FootstepComponent>(), "_fighter", parts.Fighter);
            BattleContentBuilder.SavePrefab(root, Prefab(def.Name));
        }

        /// The beam of a caster: its logic and look, and the point it leaves the staff from - the crystal of the staff in the rig's right hand.
        private static void AddSpell(GameObject root, Animator rig, MonsterComponent monster)
        {
            Transform socket = rig.GetBoneTransform(HumanBodyBones.RightHand).Find("RightHandSocket");
            Transform tip = BattleEditorUtility.CreateChild("SpellTip", socket, new Vector3(0f, 0f, DungeonWeaponPrefabBuilder.StaffCrystal)).transform;
            MonsterSpellComponent spell = root.AddComponent<MonsterSpellComponent>();
            SerializedObject so = new SerializedObject(spell);
            BattleEditorUtility.Set(so, "_monster", monster);
            BattleEditorUtility.Set(so, "_tip", tip);
            so.ApplyModifiedPropertiesWithoutUndo();
            so = new SerializedObject(root.AddComponent<MonsterSpellVisualComponent>());
            BattleEditorUtility.Set(so, "_spell", spell);
            BattleEditorUtility.Set(so, "_monster", monster);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleEditorUtility.Set(root.GetComponent<MonsterBrainComponent>(), "_spell", spell);
        }

        /// A head without a body: the fighter stack keeps its simulation, the humanoid model and its views go away.
        private static void BuildFlyingHead(MonsterDef def, GameObject arrow, GameObject orb, ItemDatabase database)
        {
            const float height = 1.55f;
            const float SkullScale = 0.5f;
            MonsterConfig config = BuildMonsterConfig(def);
            BattleContentBuilder.FighterParts parts = BattleContentBuilder.CreateFighter(new[] { BuildRam(height) }, arrow, orb, 1, def.Name);
            GameObject root = parts.Root;
            BattleEditorUtility.Set(parts.Fighter, "_respawnDelay", 0f);
            Object.DestroyImmediate(root.GetComponent<FighterAnimComponent>());
            Object.DestroyImmediate(root.GetComponent<WeaponViewComponent>());
            Object.DestroyImmediate(parts.Animator.gameObject);
            parts.Animator = null;
            root.GetComponent<CharacterController>().radius = 0.25f;
            parts.Move.Blocker.radius = 0.35f;

            ZoneHitbox skull = null;

            foreach (ZoneHitbox hitbox in root.GetComponentsInChildren<ZoneHitbox>(true))
            {
                if (hitbox.Zone == HitZone.Head)
                    skull = hitbox;
                else
                    Object.DestroyImmediate(hitbox.gameObject);
            }

            skull.transform.localPosition = new Vector3(0f, height, 0f);
            skull.SphereRadius = 0.54f * SkullScale;
            BattleEditorUtility.Set(skull, "_zone", HitZone.Torso);
            parts.HitboxRoot.InitHitboxes();
            SerializedObject so = new SerializedObject(parts.Body);
            BattleEditorUtility.Set(so, "_upperHitboxes", new[] { skull.transform });
            BattleEditorUtility.Set(so, "_lowerHitboxes", new Transform[0]);
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform head = BattleEditorUtility.CreateChild("Head", root.transform, new Vector3(0f, height, 0f)).transform;
            Transform model = BattleEditorUtility.CreateChild("Model", head).transform;
            // The Tripo skull is about 1 m tall, jaw at the bottom, face along +Z.
            model.localScale = Vector3.one * SkullScale;
            model.localPosition = new Vector3(0f, -0.5f, 0f) * SkullScale;
            GameObject skullModel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSkeletonBuilder.SkullPath), model);
            PrefabUtility.UnpackPrefabInstance(skullModel, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            skullModel.name = "Skull";
            Material bone = DungeonSkeletonBuilder.SkullMaterial;

            foreach (Renderer renderer in skullModel.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = bone;

            Material eye = DungeonPropBuilder.Emissive("HeadEye", new Color(0.45f, 1f, 0.6f), 6f);

            foreach (float side in new[] { -1f, 1f })
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Eye", model, new Vector3(side * 0.15f, 0.52f, 0.25f), Vector3.zero, Vector3.one * 0.09f, eye);
            BattleEditorUtility.SetLayerRecursively(head.gameObject, root.layer);
            Light glow = DungeonPropBuilder.PointLight(head, new Vector3(0f, -0.05f, 0.6f), new Color(0.45f, 1f, 0.6f), 3.5f, 0.5f, false);

            FlyingHeadVisualComponent visual = root.AddComponent<FlyingHeadVisualComponent>();
            so = new SerializedObject(visual);
            BattleEditorUtility.Set(so, "_monster", AddMonsterLogic(parts, def, config, database, null, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.9f)));
            BattleEditorUtility.Set(so, "_head", head);
            BattleEditorUtility.Set(so, "_glow", glow);
            BattleEditorUtility.Set(so, "_hoverHeight", height);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab(def.Name));
        }

        /// A small spider on its own animator (rig and clips from DungeonSpiderBuilder): hitboxes on its bones, a bite that sweeps from the feet to the
        /// knees a metre ahead. Its body config has no spine: the look pitch must not swing the bite about a man's chest.
        private static void BuildSpider(MonsterDef def, GameObject arrow, GameObject orb, ItemDatabase database)
        {
            float scale = def.Scale;
            MonsterConfig config = BuildMonsterConfig(def);
            // The spider stops 0.9 m from its target's axis and the sweep goes half a metre past it: a bite at a target that stands still always lands.
            BattleContentBuilder.Loadout bite = BuildFixedAttack("SpiderBite", "Bite", 1.1f, new Vector3(0f, 0.2f, 0.25f), new Vector3(0f, 0.45f, 1.4f),
                0.5f, 0.15f, 0.6f, 15, 0.25f, new Vector3(0f, 0.4f, 0f));
            // Its sweep grazes the floor: that is no wall to bounce off.
            BattleEditorUtility.Set(bite.Config, "_ignoresWorld", true);
            BattleContentBuilder.FighterParts parts = BattleContentBuilder.CreateFighter(new[] { bite }, arrow, orb, 1, def.Name);
            GameObject root = parts.Root;
            Transform rig = parts.Animator.transform;
            BattleEditorUtility.Set(parts.Fighter, "_respawnDelay", 0f);
            Animator animator = DungeonSpiderBuilder.Attach(rig.parent, rig.gameObject.layer, scale);
            Object.DestroyImmediate(root.GetComponent<FighterAnimComponent>());
            Object.DestroyImmediate(root.GetComponent<WeaponViewComponent>());
            Object.DestroyImmediate(rig.gameObject);
            parts.Animator = null;
            int hitboxLayer = 0;

            foreach (ZoneHitbox hitbox in root.GetComponentsInChildren<ZoneHitbox>(true))
            {
                hitboxLayer = hitbox.gameObject.layer;
                Object.DestroyImmediate(hitbox.gameObject);
            }

            DungeonSpiderBuilder.AddHitboxes(animator, parts.HitboxRoot, hitboxLayer, scale);
            parts.HitboxRoot.InitHitboxes();
            BodyConfig bodyConfig = BattleEditorUtility.LoadOrCreate<BodyConfig>($"{ConfigsFolder}/SpiderBody.asset");
            BattleEditorUtility.Set(bodyConfig, "_spinePivots", new Vector3[0]);
            BattleEditorUtility.Set(bodyConfig, "_eyePoint", new Vector3(0f, 0.5f, 0.4f) * scale);
            BattleEditorUtility.Set(bodyConfig, "_crouchDrop", 0f);
            SerializedObject so = new SerializedObject(parts.Body);
            BattleEditorUtility.Set(so, "_config", bodyConfig);
            BattleEditorUtility.Set(so, "_chestPoint", new Vector3(0f, 0.425f, 0.175f) * scale);
            BattleEditorUtility.Set(so, "_upperHitboxes", new Transform[0]);
            BattleEditorUtility.Set(so, "_lowerHitboxes", new Transform[0]);
            so.ApplyModifiedPropertiesWithoutUndo();

            // The blocker is a column as tall as a man: no spider climbs another, no adventurer steps onto one. Its radius keeps a player's
            // blocker (r 0.528) off the spider's controller (r 0.18) while the player's controller (r 0.36) rests on it: 0.36 + 0.348 = 0.528 + 0.18,
            // so a player walking into a spider stops dead and never pushes it, as in DaD.
            CharacterController controller = root.GetComponent<CharacterController>();
            controller.radius = 0.3f * scale;
            controller.height = 0.65f * scale;
            controller.center = new Vector3(0f, 0.33f * scale, 0f);
            parts.Move.Blocker.radius = 0.58f * scale;
            parts.Move.Blocker.height = 1.85f;
            parts.Move.Blocker.center = new Vector3(0f, 0.925f, 0f);

            so = new SerializedObject(root.AddComponent<CreatureAnimComponent>());
            BattleEditorUtility.Set(so, "_fighter", parts.Fighter);
            BattleEditorUtility.Set(so, "_animator", animator);
            BattleEditorUtility.Set(so, "_attackImpact", DungeonSpiderBuilder.AttackImpact);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddMonsterLogic(parts, def, config, database, null, new Vector3(0f, 0.2f, 0f), new Vector3(0.9f, 0.5f, 0.9f));
            FootstepComponent steps = root.AddComponent<FootstepComponent>();
            BattleEditorUtility.Set(steps, "_fighter", parts.Fighter);
            BattleEditorUtility.Set(steps, "_stride", DungeonSpiderBuilder.StepStride * scale);
            BattleContentBuilder.SavePrefab(root, Prefab(def.Name));
        }

        /// The spider nest stand-in: the clay pot on its side, mouth to +Z; spiders come out of the mouth, the pot shatters into a heap of shards.
        private static void BuildSpiderPot()
        {
            const float scale = 0.7f;
            const float radius = 0.46f * scale;
            GameObject root = new GameObject("SpiderPot");
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            HealthComponent health = root.AddComponent<HealthComponent>();
            HitboxRoot hitboxRoot = root.AddComponent<HitboxRoot>();
            DamageReceiverComponent receiver = root.AddComponent<DamageReceiverComponent>();

            GameObject whole = BattleEditorUtility.CreateChild("Whole", root.transform);
            GameObject pot = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SpiderPotModel), whole.transform);
            PrefabUtility.UnpackPrefabInstance(pot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // The model stands on its base with the mouth up: laid down, the mouth faces +Z and the belly rests on the floor.
            pot.transform.SetLocalPositionAndRotation(new Vector3(0f, radius, -0.5f * scale), Quaternion.Euler(90f, 0f, 0f) * pot.transform.localRotation);
            pot.transform.localScale = Vector3.one * scale;
            // Stops bodies (and can be stood on, as in DaD), not blades: the character layer is outside the weapons' hit mask.
            CapsuleCollider shell = whole.AddComponent<CapsuleCollider>();
            shell.direction = 2;
            shell.center = new Vector3(0f, radius, 0f);
            shell.radius = radius;
            shell.height = scale;
            whole.layer = LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer);

            GameObject shards = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PotteryShardsPrefab), root.transform);
            PrefabUtility.UnpackPrefabInstance(shards, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            shards.name = "Shards";
            shards.transform.localScale = Vector3.one * 1.3f;

            foreach (Collider collider in shards.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);

            shards.SetActive(false);
            Transform mouth = BattleEditorUtility.CreateChild("Mouth", root.transform, new Vector3(0f, 0f, 0.5f * scale + 0.3f)).transform;

            int hitboxLayer = LayerMask.NameToLayer(BattleEditorUtility.HitboxLayer);
            Transform hitboxes = BattleEditorUtility.CreateChild("Hitboxes", root.transform).transform;
            BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Pot", HitZone.Torso, new Vector3(0f, radius, 0f), new Vector3(radius, radius, 0.5f * scale), hitboxLayer);
            hitboxRoot.InitHitboxes();
            hitboxRoot.BroadRadius = 1f;
            hitboxRoot.Offset = Vector3.up * radius;
            BattleContentBuilder.SetupReceiver(receiver, health, hitboxRoot, AssetDatabase.LoadAssetAtPath<HitZoneConfig>($"{BattleEditorUtility.ConfigsFolder}/HitZones.asset"));
            // Fired clay: a blade bounces off it as off a wall, as in DaD.
            BattleEditorUtility.Set(receiver, "_isRigid", true);

            AudioSource audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 2f;
            audio.maxDistance = 25f;

            SerializedObject so = new SerializedObject(root.AddComponent<SpiderNestComponent>());
            BattleEditorUtility.Set(so, "_health", health);
            BattleEditorUtility.Set(so, "_receiver", receiver);
            BattleEditorUtility.Set(so, "_spider", AssetDatabase.LoadAssetAtPath<NetworkObject>(Prefab("BoneSpider")));
            BattleEditorUtility.Set(so, "_mouth", mouth);
            BattleEditorUtility.Set(so, "_whole", whole);
            BattleEditorUtility.Set(so, "_shards", shards);
            BattleEditorUtility.Set(so, "_audio", audio);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab("SpiderPot"));
        }

        /// The ram is not a swing of an animated weapon: its trace is a short ray ahead of the head, authored here.
        private static BattleContentBuilder.Loadout BuildRam(float height)
        {
            BattleContentBuilder.Loadout ram = BuildFixedAttack("HeadRam", "Ram", 6f, new Vector3(0f, height, 0.1f), new Vector3(0f, height, 0.8f), 0.7f, 0.4f, 0.8f, 24, 0.3f);
            BattleEditorUtility.Set(ram.Config, "_ignoresWorld", true);

            return ram;
        }

        private static BattleContentBuilder.Loadout BuildFixedAttack(string name, string displayName, float reach, Vector3 from, Vector3 to, float windup, float active,
            float recovery, int damage, float stagger, Vector3 sweep = default)
        {
            const string attack = "_attacks.Array.data[0].";
            // A sweep moves the tip from to - sweep to to + sweep over the active time: the rays fan over the area between.
            int samples = sweep == Vector3.zero ? 2 : Mathf.CeilToInt((windup + active) * BattleAnimationBuilder.FrameRate) + 1;
            Vector3[] tips = Enumerable.Range(0, samples)
                .Select(i => to + sweep * (2f * Mathf.Clamp01((i / BattleAnimationBuilder.FrameRate - windup) / active) - 1f)).ToArray();
            WeaponConfig config = BattleEditorUtility.LoadOrCreate<WeaponConfig>($"{ConfigsFolder}/{name}.asset");
            SerializedObject so = new SerializedObject(config);
            BattleEditorUtility.Set(so, "_displayName", displayName);
            BattleEditorUtility.Set(so, "_animationPrefix", name);
            BattleEditorUtility.Set(so, "_deflectDuration", 1.2f);
            BattleEditorUtility.Set(so, "_reach", reach);
            BattleEditorUtility.Set(so, "_impact", 4);
            so.FindProperty("_attacks").arraySize = 1;
            BattleEditorUtility.Set(so, attack + "_windupTime", windup);
            BattleEditorUtility.Set(so, attack + "_activeTime", active);
            BattleEditorUtility.Set(so, attack + "_recoveryTime", recovery);
            BattleEditorUtility.Set(so, attack + "_comboWindowStart", 10f);
            BattleEditorUtility.Set(so, attack + "_comboWindowEnd", 10f);
            BattleEditorUtility.Set(so, attack + "_damage", damage);
            BattleEditorUtility.Set(so, attack + "_moveMultiplier", 1f);
            BattleEditorUtility.Set(so, attack + "_staggerDuration", stagger);
            BattleEditorUtility.Set(so, attack + "_traceSampleRate", BattleAnimationBuilder.FrameRate);
            BattleEditorUtility.Set(so, attack + "_traceBase", Enumerable.Repeat(from, samples).ToArray());
            BattleEditorUtility.Set(so, attack + "_traceTip", tips);
            BattleEditorUtility.Set(so, "_block._canBlock", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            return new BattleContentBuilder.Loadout { Name = name, Config = config };
        }

        /// The dead body is the loot container: its trigger covers what is left on the floor and wakes up on death.
        private static MonsterComponent AddMonsterLogic(BattleContentBuilder.FighterParts parts, MonsterDef def, MonsterConfig config, ItemDatabase database,
            ArmorPieceSetConfig pieceSet, Vector3 triggerCenter, Vector3 triggerSize)
        {
            GameObject root = parts.Root;
            ContainerComponent corpse = null;
            SerializedObject so;

            // A monster without a loot table leaves a body nobody can search: no container, no interaction trigger, no outline.
            if (def.Loot != null)
            {
                InventoryComponent loot = AddInventory(root, database, 6, 4, false, "Loot");
                BoxCollider trigger = AddInteractCollider(root, triggerCenter, triggerSize);
                trigger.enabled = false;
                corpse = root.AddComponent<ContainerComponent>();
                so = new SerializedObject(corpse);
                BattleEditorUtility.Set(so, "_inventory", loot);
                BattleEditorUtility.Set(so, "_displayName", def.DisplayName);
                BattleEditorUtility.Set(so, "_openVerb", "Loot");
                BattleEditorUtility.Set(so, "_body", parts.Health);
                BattleEditorUtility.Set(so, "_trigger", trigger);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            StatusEffectComponent effects = root.AddComponent<StatusEffectComponent>();
            BattleEditorUtility.Set(effects, "_health", parts.Health);
            AbilityVfxBuilder.Attach(root, effects, AbilityVfxBuilder.Load());

            MonsterComponent monster = root.AddComponent<MonsterComponent>();
            so = new SerializedObject(monster);
            BattleEditorUtility.Set(so, "_config", config);
            BattleEditorUtility.Set(so, "_fighter", parts.Fighter);
            BattleEditorUtility.Set(so, "_corpse", corpse);
            BattleEditorUtility.Set(so, "_effects", effects);
            so.ApplyModifiedPropertiesWithoutUndo();

            MonsterBrainComponent brain = root.AddComponent<MonsterBrainComponent>();
            so = new SerializedObject(brain);
            BattleEditorUtility.Set(so, "_fighter", parts.Fighter);
            BattleEditorUtility.Set(so, "_monster", monster);
            BattleEditorUtility.Set(so, "_sightMask", (LayerMask)1);
            BattleEditorUtility.Set(so, "_doorMask", (LayerMask)(1 << LayerMask.NameToLayer(InteractableLayer)));
            so.ApplyModifiedPropertiesWithoutUndo();

            MonsterVisualComponent visual = root.AddComponent<MonsterVisualComponent>();
            so = new SerializedObject(visual);
            BattleEditorUtility.Set(so, "_monster", monster);
            BattleEditorUtility.Set(so, "_animator", parts.Animator);
            BattleEditorUtility.Set(so, "_pieceSet", pieceSet);
            so.ApplyModifiedPropertiesWithoutUndo();

            return monster;
        }

        /// Decor made of the character packs: outfits on armour stands, stone statues and fallen adventurers.
        private static void BuildFigures()
        {
            OutfitPart[] peasant = { OutfitPart.PeasantBody, OutfitPart.PeasantArms, OutfitPart.PeasantLegs, OutfitPart.PeasantFeet };
            OutfitPart[] ranger = s_guardianOutfit;
            OutfitPart[] mage = { OutfitPart.PeasantBody, OutfitPart.PeasantArms, OutfitPart.PeasantLegs, OutfitPart.PeasantFeet, OutfitPart.RangerHood };
            OutfitPart[] rags = { OutfitPart.PeasantBody, OutfitPart.PeasantLegs, OutfitPart.PeasantFeet };

            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.ArmorStand("StandPeasantMale", false, "Idle_Loop", 0f, peasant), "StandPeasantMale");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.ArmorStand("StandPeasantFemale", true, "Idle_Talking_Loop", 1.2f, peasant), "StandPeasantFemale");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.ArmorStand("StandRangerMale", false, "Sword_Idle", 0f, ranger), "StandRangerMale");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.ArmorStand("StandRangerFemale", true, "Idle_FoldArms_Loop", 1f, ranger), "StandRangerFemale");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Statue("StatueGuardian", false, "Idle_Shield_Loop", 0f, ranger), "StatueGuardian");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Statue("StatueMage", true, "Spell_Simple_Idle_Loop", 0f, mage), "StatueMage");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Statue("StatuePilgrim", false, "Idle_Lantern_Loop", 0f, mage), "StatuePilgrim");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Fallen("FallenPeasant", false, rags), "FallenPeasant");
            DungeonPropBuilder.SavePrefab(DungeonPropBuilder.Fallen("FallenRanger", true, ranger), "FallenRanger");
        }

        private static GameObject BuildCorpse(ItemDatabase database, ClassConfig[] classes, ArmorPieceSetConfig pieceSet)
        {
            GameObject root = new GameObject("Corpse");
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), root.transform);
            model.name = "Model";
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            InventoryComponent inventory = AddInventory(root, database, BagWidth, BagHeight, true, "Inventory");
            ContainerComponent container = root.AddComponent<ContainerComponent>();
            SerializedObject so = new SerializedObject(container);
            BattleEditorUtility.Set(so, "_inventory", inventory);
            BattleEditorUtility.Set(so, "_displayName", "Dead Adventurer");
            BattleEditorUtility.Set(so, "_openVerb", "Loot");
            so.ApplyModifiedPropertiesWithoutUndo();

            // Looted by looking at any bone of the body at rest, no box at the feet.
            CorpseComponent corpse = root.AddComponent<CorpseComponent>();
            BattleEditorUtility.Set(container, "_corpse", corpse);
            so = new SerializedObject(corpse);
            BattleEditorUtility.Set(so, "_container", container);
            BattleEditorUtility.Set(so, "_inventory", inventory);
            BattleEditorUtility.Set(so, "_animator", animator);
            BattleEditorUtility.Set(so, "_ragdoll", BattleRagdollBuilder.Build(animator, LayerMask.NameToLayer(InteractableLayer)));
            BattleEditorUtility.Set(so, "_model", model.GetComponent<CharacterModelComponent>());
            BattleEditorUtility.Set(so, "_pieceSet", pieceSet);
            BattleEditorUtility.Set(so, "_classes", classes);
            so.ApplyModifiedPropertiesWithoutUndo();

            return BattleContentBuilder.SavePrefab(root, Prefab("Corpse"));
        }

        /// A floor's clock runs 15 minutes; blue portals show up at 7:00, 10:00, 12:00 and 14:30. Swarm stages shrink to fixed
        /// shares of each floor's radius, so they follow the map size, in the second half of the clock; the swarm is off for now.
        private static void BuildSwarmStages(DungeonConfig config)
        {
            (float start, float share)[] stages = { (0.5f, 0.82f), (0.625f, 0.48f), (0.75f, 0.22f), (0.875f, 0f) };
            const float duration = 900f;
            SerializedObject so = new SerializedObject(config);
            BattleEditorUtility.Set(so, "_matchDuration", duration);
            BattleEditorUtility.Set(so, "_isSwarmEnabled", false);
            BattleEditorUtility.Set(so, "_isMonstersEnabled", false);
            BattleEditorUtility.Set(so, "_escapePortalTimes", new[] { 420f, 600f, 720f, 870f });
            so.FindProperty("_swarmStages").arraySize = stages.Length;

            for (int i = 0; i < stages.Length; i++)
            {
                string path = $"_swarmStages.Array.data[{i}].";
                BattleEditorUtility.Set(so, path + "StartTime", stages[i].start * duration);
                BattleEditorUtility.Set(so, path + "Duration", 60f);
                BattleEditorUtility.Set(so, path + "Share", stages[i].share);
            }

            // The ways down open halfway through a floor's clock.
            BattleEditorUtility.Set(so, "_descendPortalTime", duration * 0.5f);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Merchants of the hub, in the order of their stations (HubBlockoutBuilder): every one sells its own kind of things, the
        /// quartermaster the rest. Developer prices for now: common quality, a single coin apiece.
        private static MerchantConfig[] BuildMerchants(ItemDatabase database)
        {
            MerchantConfig Merchant(string asset, string name, string description, Color color, System.Func<ItemConfig, bool> sells)
            {
                MerchantConfig merchant = BattleEditorUtility.LoadOrCreate<MerchantConfig>($"{MerchantsFolder}/{asset}.asset");
                SerializedObject so = new SerializedObject(merchant);
                BattleEditorUtility.Set(so, "_displayName", name);
                BattleEditorUtility.Set(so, "_description", description);
                BattleEditorUtility.Set(so, "_color", color);
                BattleEditorUtility.Set(so, "_wares", database.Items.Where(sells).ToArray());
                BattleEditorUtility.Set(so, "_rarity", ItemRarity.Common);
                BattleEditorUtility.Set(so, "_price", 1);
                so.ApplyModifiedPropertiesWithoutUndo();

                return merchant;
            }

            Color scales = new Color(0.79f, 0.64f, 0.29f);

            return new[]
            {
                Merchant("Quartermaster", "Halvard Rik · Quartermaster", "House of Scales issue: tools, pouches and whatever the other counters do not carry. A single coin apiece.", scales,
                    item => item is not (WeaponItemConfig or ArmorItemConfig or ConsumableItemConfig or MapItemConfig) && item != database.SoulHeart),
                Merchant("Weaponsmith", "Jutta Kolb · Weaponsmith", "Blades, shields, arrows and bolts, quenched on ossarite. A single coin apiece.", new Color(0.88f, 0.54f, 0.24f),
                    item => item is WeaponItemConfig && !s_shelved.Contains(item.DisplayName)),
                Merchant("Armourer", "Oswin Tarn · Armourer", "Armour and clothes, fitted to the wearer. A single coin apiece.", new Color(0.68f, 0.71f, 0.74f),
                    item => item is ArmorItemConfig),
                Merchant("Sister", "Sister Agneta · Cathedral of Repose", "Potions and bandages: the wound first, the price after. A single coin apiece.", new Color(0.85f, 0.82f, 0.74f),
                    item => item is ConsumableItemConfig)
            };
        }

        /// What the hub needs of the content without a full rebuild: the merchants, the session with its stash pages and the dummy.
        internal static void BuildHubContent()
        {
            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            BuildSession(database, DungeonSceneBuilder.LoadClasses(), AssetDatabase.LoadAssetAtPath<DungeonConfig>(DungeonConfigPath), BuildMerchants(database));
            BuildTrainingDummy();
            TrainingStrikerBuilder.Build();
        }

        private static void BuildSession(ItemDatabase database, ClassConfig[] classes, DungeonConfig config, MerchantConfig[] merchants)
        {
            GameObject root = new GameObject("PlayerSession");
            root.AddComponent<NetworkObject>();
            InventoryComponent kit = AddInventory(root, database, BagWidth, BagHeight, true, "Kit");
            InventoryComponent[] stashes = new InventoryComponent[PlayerSessionComponent.StashPages];

            for (int i = 0; i < stashes.Length; i++)
                stashes[i] = AddInventory(root, database, 10, 10, false, i == 0 ? "Stash" : "Stash" + (i + 1));

            InventoryActionsComponent actions = root.AddComponent<InventoryActionsComponent>();
            BattleEditorUtility.Set(actions, "_inventory", kit);

            PlayerSessionComponent session = root.AddComponent<PlayerSessionComponent>();
            SerializedObject so = new SerializedObject(session);
            BattleEditorUtility.Set(so, "_kit", kit);
            BattleEditorUtility.Set(so, "_stashes", stashes);
            BattleEditorUtility.Set(so, "_actions", actions);
            BattleEditorUtility.Set(so, "_classes", classes);
            BattleEditorUtility.Set(so, "_config", config);
            BattleEditorUtility.Set(so, "_merchants", merchants);
            BattleEditorUtility.Set(so, "_currency", database.Find("Gold Coins"));
            so.ApplyModifiedPropertiesWithoutUndo();

            BattleContentBuilder.SavePrefab(root, Prefab("PlayerSession"));
        }

        private static void BuildMatch(DungeonConfig config)
        {
            GameObject root = new GameObject("Match");
            root.AddComponent<NetworkObject>();
            BattleEditorUtility.Set(root.AddComponent<MatchComponent>(), "_config", config);
            BattleContentBuilder.SavePrefab(root, Prefab("Match"));
        }

        private static GameObject BuildWorldItem(ItemDatabase database, GameObject arrow)
        {
            GameObject root = DungeonPropBuilder.LootSack();
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            WorldItemComponent item = root.AddComponent<WorldItemComponent>();
            Transform modelRoot = BattleEditorUtility.CreateChild("ModelRoot", root.transform, new Vector3(0f, 0.02f, 0f)).transform;
            SerializedObject so = new SerializedObject(item);
            BattleEditorUtility.Set(so, "_database", database);
            BattleEditorUtility.Set(so, "_renderer", root.GetComponentInChildren<MeshRenderer>());
            BattleEditorUtility.Set(so, "_modelRoot", modelRoot);
            BattleEditorUtility.Set(so, "_arrowPrefab", arrow);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddInteractCollider(root, new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.5f, 0.6f));

            return BattleContentBuilder.SavePrefab(root, Prefab("WorldItem"));
        }

        private static GameObject BuildCampfire()
        {
            GameObject root = DungeonPropBuilder.Campfire();
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            CampfireComponent campfire = root.AddComponent<CampfireComponent>();
            BattleEditorUtility.Set(campfire, "_light", root.GetComponentInChildren<Light>());
            // A solid object on the floor: nothing to interact with, rest beside it with G.
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.2f, 0f);
            collider.size = new Vector3(0.9f, 0.4f, 0.9f);

            return BattleContentBuilder.SavePrefab(root, Prefab("Campfire"));
        }

        internal static void SetupContainer(GameObject root, string displayName, LootTableConfig table, Transform lid, Vector3 lidOpen, bool removeWhenEmpty, int width, int height)
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            InventoryComponent inventory = AddInventory(root, database, width, height, false, "Inventory");
            ContainerComponent container = root.AddComponent<ContainerComponent>();
            SerializedObject so = new SerializedObject(container);
            BattleEditorUtility.Set(so, "_inventory", inventory);
            BattleEditorUtility.Set(so, "_displayName", displayName);
            BattleEditorUtility.Set(so, "_lootTable", table);
            BattleEditorUtility.Set(so, "_lid", lid);
            BattleEditorUtility.Set(so, "_lidOpenEuler", lidOpen);
            BattleEditorUtility.Set(so, "_isRemovedWhenEmpty", removeWhenEmpty);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleEditorUtility.Set(root.AddComponent<InteractableSoundComponent>(), "_container", container);
        }

        private static void BuildContainer(string name, string displayName, LootTableConfig table, string model, float seam)
        {
            GameObject root = DungeonMedievalBuilder.Chest(name, model, seam, out Transform lid);
            BoxCollider body = root.GetComponent<BoxCollider>();
            SetupContainer(root, displayName, table, lid, new Vector3(-110f, 0f, 0f), false, 6, 4);
            AddInteractCollider(root, body.center, body.size + new Vector3(0.2f, 0.1f, 0.2f));
            BattleContentBuilder.SavePrefab(root, Prefab(name));
        }

        /// A body on a rope from the hanging tree. The root sits at the branch; the swing pivot carries the rope and the baked poses
        /// (limp first, then convulsion frames). Hitboxes and the search trigger stay round the resting body.
        private static void BuildHangedCorpse(string name, bool isFemale, LootTableConfig table)
        {
            const float rope = 1f;
            const float neck = 1.5f;
            const float feet = -rope - neck;
            GameObject root = new GameObject(name);
            SetupContainer(root, "Hanged Man", table, null, Vector3.zero, false, 5, 3);
            HealthComponent health = root.AddComponent<HealthComponent>();
            HitboxRoot hitboxRoot = root.AddComponent<HitboxRoot>();
            DamageReceiverComponent receiver = root.AddComponent<DamageReceiverComponent>();
            HangedCorpseComponent hanged = root.AddComponent<HangedCorpseComponent>();

            Transform swing = BattleEditorUtility.CreateChild("Swing", root.transform).transform;
            Material hemp = BattleEditorUtility.GetMaterial("Rope", new Color(0.42f, 0.35f, 0.22f), 0f, 0.1f);
            DungeonStructureBuilder.Block(swing, "Rope", new Vector3(0f, -rope * 0.5f, 0f), new Vector3(0.045f, rope, 0.045f), hemp, 0f, false);
            DungeonStructureBuilder.Block(swing, "Noose", new Vector3(0f, -rope - 0.02f, 0.02f), new Vector3(0.2f, 0.08f, 0.2f), hemp, 0f, false);
            Material flesh = BattleEditorUtility.GetMaterial("RottenFlesh", new Color(0.4f, 0.43f, 0.32f), 0f, 0.45f);
            (string clip, float at)[] poses = { ("Idle_Loop", 0f), ("Swim_Idle_Loop", 0.2f), ("Swim_Idle_Loop", 0.65f), ("Zombie_Scratch", 0.45f), ("Hit_Chest", 0.2f) };
            GameObject[] figures = new GameObject[poses.Length];

            for (int i = 0; i < poses.Length; i++)
            {
                AnimationClip clip = BattleEditorUtility.LoadLibraryClip(poses[i].clip);
                figures[i] = BattleCharacterBuilder.CreateFigure($"{name}{i}", isFemale, clip, clip.length * poses[i].at, flesh, null,
                    i == 0 ? (System.Action<Animator>)HangLimp : HangNeck, OutfitPart.PeasantBody, OutfitPart.PeasantLegs);
                figures[i].transform.SetParent(swing, false);
                figures[i].transform.localPosition = new Vector3(0f, feet, 0f);
                figures[i].SetActive(i == 0);
            }

            int hitboxLayer = LayerMask.NameToLayer(BattleEditorUtility.HitboxLayer);
            Transform hitboxes = BattleEditorUtility.CreateChild("Hitboxes", root.transform).transform;
            BattleContentBuilder.CreateSphereHitbox(hitboxes, hitboxRoot, "Head", HitZone.Head, new Vector3(0f, feet + 1.66f, 0.06f), 0.14f, hitboxLayer);
            BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Torso", HitZone.Torso, new Vector3(0f, feet + 1.22f, 0f), new Vector3(0.22f, 0.3f, 0.15f), hitboxLayer);
            BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Legs", HitZone.Legs, new Vector3(0f, feet + 0.48f, 0f), new Vector3(0.15f, 0.47f, 0.15f), hitboxLayer);
            hitboxRoot.InitHitboxes();
            hitboxRoot.BroadRadius = 1.5f;
            hitboxRoot.Offset = new Vector3(0f, feet + 1f, 0f);
            BattleContentBuilder.SetupReceiver(receiver, health, hitboxRoot, AssetDatabase.LoadAssetAtPath<HitZoneConfig>($"{BattleEditorUtility.ConfigsFolder}/HitZones.asset"));
            BattleEditorUtility.Set(root.AddComponent<HitFeedbackComponent>(), "_receiver", receiver);
            BoxCollider trigger = AddInteractCollider(root, new Vector3(0f, feet + 1f, 0f), new Vector3(0.9f, 2.1f, 0.9f));

            AudioSource voice = root.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 4f;
            voice.maxDistance = 75f;
            voice.dopplerLevel = 0f;

            SerializedObject so = new SerializedObject(hanged);
            BattleEditorUtility.Set(so, "_health", health);
            BattleEditorUtility.Set(so, "_swing", swing);
            BattleEditorUtility.Set(so, "_poses", figures);
            BattleEditorUtility.Set(so, "_voice", voice);
            BattleEditorUtility.Set(so, "_screams", DungeonAudioBuilder.Load("Scream"));
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(root.GetComponent<ContainerComponent>());
            BattleEditorUtility.Set(so, "_openVerb", "Loot");
            BattleEditorUtility.Set(so, "_trigger", trigger);
            BattleEditorUtility.Set(so, "_hanged", hanged);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab(name));
        }

        /// A linen mannequin standing like an adventurer, with an adventurer's hitboxes and flesh under the blade; it never dies.
        internal static GameObject BuildTrainingDummy()
        {
            GameObject root = new GameObject("TrainingDummy");
            Material linen = BattleEditorUtility.GetMaterial("Mannequin", new Color(0.78f, 0.7f, 0.56f), 0f, 0.15f);
            AnimationClip clip = BattleEditorUtility.LoadLibraryClip("Idle_Loop");
            BattleCharacterBuilder.CreateFigure("TrainingDummy", false, clip, 0f, linen, linen).transform.SetParent(root.transform, false);
            MakeTrainingTarget(root, (hitboxes, hitboxRoot, layer) =>
            {
                BattleContentBuilder.CreateSphereHitbox(hitboxes, hitboxRoot, "Head", HitZone.Head, new Vector3(0f, 1.66f, 0.06f), 0.14f, layer);
                BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Torso", HitZone.Torso, new Vector3(0f, 1.22f, 0f), new Vector3(0.22f, 0.3f, 0.15f), layer);
                BattleContentBuilder.CreateBoxHitbox(hitboxes, hitboxRoot, "Legs", HitZone.Legs, new Vector3(0f, 0.48f, 0f), new Vector3(0.15f, 0.47f, 0.15f), layer);
            });

            return BattleContentBuilder.SavePrefab(root, Prefab("TrainingDummy"));
        }

        /// Everything that makes an object a training target: it takes blows, shows their numbers and dots, never dies and stops bodies.
        internal static DamageReceiverComponent MakeTrainingTarget(GameObject root, System.Action<Transform, HitboxRoot, int> addHitboxes)
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            HealthComponent health = root.AddComponent<HealthComponent>();
            HitboxRoot hitboxRoot = root.AddComponent<HitboxRoot>();
            DamageReceiverComponent receiver = root.AddComponent<DamageReceiverComponent>();
            SerializedObject dummy = new SerializedObject(root.AddComponent<TrainingDummyComponent>());
            BattleEditorUtility.Set(dummy, "_health", health);
            BattleEditorUtility.Set(dummy, "_receiver", receiver);
            // The dot a blow leaves where it touched: bright and unlit, seen in the dark hall too.
            GameObject mark = BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Mark", root.transform, Vector3.zero, Vector3.zero, Vector3.one * 0.035f,
                BattleEditorUtility.GetUnlitMaterial("HitMark", new Color(1f, 0.16f, 0.1f)));
            mark.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mark.SetActive(false);
            BattleEditorUtility.Set(dummy, "_markTemplate", mark);
            dummy.ApplyModifiedPropertiesWithoutUndo();

            int hitboxLayer = LayerMask.NameToLayer(BattleEditorUtility.HitboxLayer);
            Transform hitboxes = BattleEditorUtility.CreateChild("Hitboxes", root.transform).transform;
            addHitboxes(hitboxes, hitboxRoot, hitboxLayer);
            hitboxRoot.InitHitboxes();
            hitboxRoot.BroadRadius = 1.5f;
            hitboxRoot.Offset = Vector3.up;
            BattleContentBuilder.SetupReceiver(receiver, health, hitboxRoot, AssetDatabase.LoadAssetAtPath<HitZoneConfig>($"{BattleEditorUtility.ConfigsFolder}/HitZones.asset"));
            BattleEditorUtility.Set(root.AddComponent<HitFeedbackComponent>(), "_receiver", receiver);

            // Stops bodies, not blades: the character layer is outside the weapons' hit mask.
            CapsuleCollider body = root.AddComponent<CapsuleCollider>();
            body.center = Vector3.up * 0.9f;
            body.height = 1.8f;
            body.radius = 0.3f;
            root.layer = LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer);

            return receiver;
        }

        /// The noose breaks the neck to one side and drops the head forward.
        private static void HangNeck(Animator animator)
        {
            Transform root = animator.transform;
            Bend(animator, HumanBodyBones.Neck, root.forward, 20f);
            Bend(animator, HumanBodyBones.Head, root.forward, 16f);
            Bend(animator, HumanBodyBones.Head, root.right, 24f);
        }

        /// Dead weight: arms slack at the sides, knees softly bent, toes pointing at the ground.
        private static void HangLimp(Animator animator)
        {
            Transform root = animator.transform;
            HangNeck(animator);
            Bend(animator, HumanBodyBones.LeftUpperArm, root.forward, 6f);
            Bend(animator, HumanBodyBones.RightUpperArm, root.forward, -6f);
            Bend(animator, HumanBodyBones.LeftLowerLeg, root.right, 12f);
            Bend(animator, HumanBodyBones.RightLowerLeg, root.right, 7f);
            Bend(animator, HumanBodyBones.LeftFoot, root.right, 45f);
            Bend(animator, HumanBodyBones.RightFoot, root.right, 40f);
        }

        private static void Bend(Animator animator, HumanBodyBones bone, Vector3 axis, float angle)
        {
            Transform transform = animator.GetBoneTransform(bone);
            transform.rotation = Quaternion.AngleAxis(angle, axis) * transform.rotation;
        }

        private static void BuildCoffin(LootTableConfig table)
        {
            GameObject root = DungeonPropBuilder.Coffin(out Transform lid);
            SetupContainer(root, "Coffin", table, lid, new Vector3(0f, 0f, 75f), false, 5, 3);
            AddInteractCollider(root, new Vector3(0f, 0.4f, 0f), new Vector3(1.1f, 0.9f, 2.4f));
            BattleContentBuilder.SavePrefab(root, Prefab("Coffin"));
        }

        private static void BuildBarrel(LootTableConfig table)
        {
            GameObject root = DungeonMedievalBuilder.Solid("Barrel", "WoodBarrel", 1f);
            SetupContainer(root, "Barrel", table, null, Vector3.zero, false, 4, 2);
            AddInteractCollider(root, new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1.1f, 1f));
            BattleContentBuilder.SavePrefab(root, Prefab("Barrel"));
        }

        private static void BuildCrate(LootTableConfig table)
        {
            GameObject root = DungeonMedievalBuilder.Solid("Crate", "SupplyCrate", 1f);
            SetupContainer(root, "Crate", table, null, Vector3.zero, false, 4, 2);
            AddInteractCollider(root, new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.9f, 1f));
            BattleContentBuilder.SavePrefab(root, Prefab("Crate"));
        }

        private static void BuildBookshelf(LootTableConfig table)
        {
            GameObject root = DungeonMedievalBuilder.Solid("Bookshelf", "Large Bookcase", 1f);
            SetupContainer(root, "Bookshelf", table, null, Vector3.zero, false, 5, 2);
            AddInteractCollider(root, new Vector3(0f, 0.9f, 0.1f), new Vector3(1.4f, 1.9f, 0.8f));
            BattleContentBuilder.SavePrefab(root, Prefab("Bookshelf"));
        }

        /// The door of every catacomb doorway: the Tripo leaf, scaled to the doorway's height and its plank panel stretched to 1 cm short of the jambs; the hinge straps reach into the jamb.
        public static void BuildCatacombDoor()
        {
            const float width = CatacombRoomBuilder.DoorWidth - 0.02f;
            GameObject leaf = new GameObject("Leaf");
            Transform fit = BattleEditorUtility.CreateChild("Fit", leaf.transform, Vector3.zero).transform;
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CatacombDoorModel + ".fbx"), fit);
            model.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(CatacombDoorModel + ".mat");
            // The model's hinge pins are on its +X edge: turned round they come to the hinge at the origin.
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            model.transform.localScale *= (CatacombRoomBuilder.DoorHeight - 0.04f) / DungeonPropBuilder.Bounds(model).size.y;
            fit.localScale = new Vector3(width / (DungeonPropBuilder.Bounds(model).max.x - PanelEdge(model)), 1f, 1f);
            Bounds bounds = DungeonPropBuilder.Bounds(model);
            fit.localPosition = new Vector3(-PanelEdge(model), -bounds.min.y, -bounds.center.z);
            BoxCollider collider = leaf.AddComponent<BoxCollider>();
            collider.center = new Vector3(width * 0.5f, bounds.size.y * 0.5f, 0f);
            collider.size = new Vector3(width, bounds.size.y, bounds.size.z);
            BuildDoor("CatacombDoor", leaf, -width * 0.5f, CatacombRoomBuilder.DoorWidth, true, hingeDepth: bounds.size.z * 0.5f);
        }

        /// The hinge-side edge of the plank panel: the straps stick out past it only at some heights, so the innermost of the per-height edges.
        private static float PanelEdge(GameObject model)
        {
            MeshFilter filter = model.GetComponent<MeshFilter>();
            Bounds bounds = DungeonPropBuilder.Bounds(model);
            float[] edges = Enumerable.Repeat(float.MaxValue, 20).ToArray();

            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                Vector3 point = filter.transform.TransformPoint(vertex);
                int band = Mathf.Clamp((int)((point.y - bounds.min.y) / bounds.size.y * edges.Length), 0, edges.Length - 1);
                edges[band] = Mathf.Min(edges[band], point.x);
            }

            return edges.Where(edge => edge < float.MaxValue).Max();
        }

        /// Endurance and resistance are DaD's single wooden door (Id_PropsEffect_WoodenDoorWithLock): prop power 4 breaks it in 5 blows, 5 in 3, 6 in 2,
        /// 3 and less never. An iron door has no endurance: nothing breaks it.
        private static void BuildDoor(string name, GameObject leaf, float hingeX = -1.05f, float width = 2.2f, bool isSpawned = false, int endurance = 5, float hingeDepth = 0f)
        {
            GameObject root = new GameObject(name);
            root.AddComponent<NetworkObject>();

            // Spawned at runtime in the generated catacombs: clients need the doorway it stands in.
            if (isSpawned)
                root.AddComponent<NetworkTransform>();

            // A closed leaf would cut the NavMesh in two; monsters shove doors open on their way instead.
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            GameObject hinge = BattleEditorUtility.CreateChild("Hinge", root.transform, new Vector3(hingeX, 0f, 0f));
            leaf.transform.SetParent(hinge.transform, false);
            leaf.isStatic = false;

            DoorComponent door = root.AddComponent<DoorComponent>();
            SerializedObject so = new SerializedObject(door);
            BattleEditorUtility.Set(so, "_leaf", hinge.transform);
            BattleEditorUtility.Set(so, "_hingeDepth", hingeDepth);
            BattleEditorUtility.Set(so, "_blocker", leaf.GetComponent<Collider>());
            BattleEditorUtility.Set(so, "_endurance", endurance);
            BattleEditorUtility.Set(so, "_resistance", 3);
            BattleEditorUtility.Set(so, "_trigger", AddInteractCollider(root, new Vector3(0f, 1.5f, 0f), new Vector3(width, 3f, 0.6f)));
            BattleEditorUtility.Set(so, "_debrisLayer", BattleEditorUtility.EnsureLayer(BattleRagdollBuilder.RagdollLayer));
            so.ApplyModifiedPropertiesWithoutUndo();
            AudioSource creak = root.AddComponent<AudioSource>();
            creak.playOnAwake = false;
            creak.spatialBlend = 1f;
            creak.rolloffMode = AudioRolloffMode.Linear;
            creak.minDistance = 1.5f;
            creak.maxDistance = 24f;
            creak.dopplerLevel = 0f;
            creak.volume = 0.55f;
            so = new SerializedObject(root.AddComponent<InteractableSoundComponent>());
            BattleEditorUtility.Set(so, "_door", door);
            BattleEditorUtility.Set(so, "_creak", creak);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab(name));
        }

        private static void BuildPortal(string name, PortalKind kind, Material material, bool singleUse)
        {
            bool isEscape = kind == PortalKind.Escape;
            GameObject root = DungeonPropBuilder.Portal(material, !isEscape);
            root.name = name;
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            PortalComponent portal = root.AddComponent<PortalComponent>();
            Transform visual = root.transform.Find("Visual");
            SerializedObject so = new SerializedObject(portal);
            BattleEditorUtility.Set(so, "_kind", kind);
            BattleEditorUtility.Set(so, "_activationTime", 3f);
            BattleEditorUtility.Set(so, "_visual", visual.gameObject);
            BattleEditorUtility.Set(so, "_zoneCenter", visual.localPosition);

            if (isEscape)
            {
                // The pedestal stands beside the ring, sunk into the ground until the portal shows up.
                GameObject pedestal = DungeonPropBuilder.PortalPedestal(material, new Vector3(1.6f, 0f, 0f));
                pedestal.transform.SetParent(root.transform, false);
                AddInteractCollider(pedestal, new Vector3(1.6f, 0.75f, 0f), new Vector3(1.1f, 1.5f, 1.1f));
                BattleEditorUtility.Set(so, "_pedestal", pedestal.transform);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            AudioSource hum = root.AddComponent<AudioSource>();
            hum.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PortalSoundsFolder + "/Loop.wav");
            hum.loop = true;
            hum.playOnAwake = false;
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 2f;
            hum.maxDistance = 18f;
            hum.volume = 0.5f;
            InteractableSoundComponent sound = root.AddComponent<InteractableSoundComponent>();
            so = new SerializedObject(sound);
            BattleEditorUtility.Set(so, "_portal", portal);
            BattleEditorUtility.Set(so, "_loop", hum);
            // DaD-alike takes layered from CC0 recordings (dad-sound-alike recipes portal_*.json).
            BattleEditorUtility.Set(so, "_portalAppear", BattleAudioBuilder.Load("Appear", PortalSoundsFolder));
            BattleEditorUtility.Set(so, "_portalOpen", BattleAudioBuilder.Load("Open", PortalSoundsFolder));
            BattleEditorUtility.Set(so, "_portalClose", BattleAudioBuilder.Load("Close", PortalSoundsFolder));
            BattleEditorUtility.Set(so, "_portalEnter", BattleAudioBuilder.Load("Enter", PortalSoundsFolder));
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab(name));
        }

        private static void BuildShrine(ShrineKind kind, float magnitude, float duration)
        {
            GameObject root = DungeonPropBuilder.Altar(DungeonPropBuilder.ShrineGlow);
            root.name = "Shrine" + kind;
            root.AddComponent<NetworkObject>();
            ShrineComponent shrine = root.AddComponent<ShrineComponent>();
            SerializedObject so = new SerializedObject(shrine);
            BattleEditorUtility.Set(so, "_kind", kind);
            BattleEditorUtility.Set(so, "_magnitude", magnitude);
            BattleEditorUtility.Set(so, "_duration", duration);
            BattleEditorUtility.Set(so, "_glow", root.transform.Find("Glow").gameObject);
            BattleEditorUtility.Set(so, "_prompt", "Pray");
            BattleEditorUtility.Set(so, "_holdTime", 2f);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddInteractCollider(root, new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 1.8f, 1.2f));
            BattleContentBuilder.SavePrefab(root, Prefab(root.name));
        }

        /// Altar of resurrection (DD-037): hums quietly all the time, chants while the ritual is held, flashes as the fallen rises.
        /// The ritual is as long as DaD's Altar of Sacrifice.
        private static void BuildAltar()
        {
            GameObject root = DungeonPropBuilder.ResurrectionAltar(out Transform orb, out Light light);
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            // Spawned after the floor's NavMesh is baked: it carves its own hole, so monsters walk round it.
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            UnityEngine.AI.NavMeshObstacle obstacle = root.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 1f, 0f);
            obstacle.size = new Vector3(1.8f, 2f, 1.5f);
            obstacle.carving = true;
            ResurrectionAltarComponent altar = root.AddComponent<ResurrectionAltarComponent>();
            SerializedObject so = new SerializedObject(altar);
            BattleEditorUtility.Set(so, "_holdTime", 20f);
            BattleEditorUtility.Set(so, "_orb", orb);
            BattleEditorUtility.Set(so, "_light", light);
            // One burst of sparks out of the orb, in the additive glow of the spell charge.
            ParticleSystem flash = SpellParticles(root.transform, "Flash", AssetDatabase.LoadAssetAtPath<Material>($"{DungeonPropBuilder.MaterialsFolder}/SpellGlow.mat"),
                ParticleSystemSimulationSpace.World, 0f, 1.2f, 0.12f, 2.5f, 0.2f);
            flash.transform.localPosition = orb.localPosition;
            ParticleSystem.MainModule main = flash.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startColor = light.color;
            ParticleSystem.EmissionModule emission = flash.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            BattleEditorUtility.Set(so, "_flash", flash);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddInteractCollider(root, new Vector3(0f, 0.9f, 0.2f), new Vector3(1.9f, 1.8f, 1.6f));

            AudioSource Source(float volume, float maxDistance, string clip, bool isPlaying)
            {
                AudioSource source = root.AddComponent<AudioSource>();
                source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AltarSoundsFolder}/{clip}.wav");
                source.loop = true;
                source.playOnAwake = isPlaying;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = maxDistance;
                source.dopplerLevel = 0f;
                source.volume = volume;

                return source;
            }

            Source(0.3f, 14f, "Hum", true);
            so = new SerializedObject(root.AddComponent<InteractableSoundComponent>());
            BattleEditorUtility.Set(so, "_altar", altar);
            BattleEditorUtility.Set(so, "_loop", Source(0.6f, 22f, "Channel", false));
            // Layered from CC0 recordings (dad-sound-alike recipes altar_*.json).
            BattleEditorUtility.Set(so, "_altarRevive", BattleAudioBuilder.Load("Revive", AltarSoundsFolder));
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab("ResurrectionAltar"));
        }

        private static void BuildLever()
        {
            GameObject root = DungeonPropBuilder.Lever(out Transform handle);
            root.AddComponent<NetworkObject>();
            LeverComponent lever = root.AddComponent<LeverComponent>();
            SerializedObject so = new SerializedObject(lever);
            BattleEditorUtility.Set(so, "_handle", handle);
            BattleEditorUtility.Set(so, "_holdTime", 0.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddInteractCollider(root, new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 1.6f, 0.8f));
            BattleEditorUtility.Set(root.AddComponent<InteractableSoundComponent>(), "_lever", lever);
            BattleContentBuilder.SavePrefab(root, Prefab("Lever"));
        }

        /// A plank hinged at the root along local +Z, raised until the lever behind the hinge lowers it (Alchemy Lab).
        private static void BuildBridgeLever()
        {
            const float length = 5f;
            GameObject root = new GameObject("BridgeLever");
            root.AddComponent<NetworkObject>();
            Transform bridge = BattleEditorUtility.CreateChild("Bridge", root.transform).transform;
            Vector3 size = new Vector3(1.6f, 0.25f, length + 0.3f);
            Vector3 center = new Vector3(0f, -size.y * 0.5f, length * 0.5f - 0.15f);
            DungeonPropBuilder.MeshObject("Planks", bridge, new DungeonMeshBuilder(0.5f).Box(center, size).Save("BridgePlanks"), DungeonPropBuilder.WoodPlanks, default, default, false, false);
            BoxCollider deck = bridge.gameObject.AddComponent<BoxCollider>();
            deck.center = center;
            deck.size = size;
            DungeonPropBuilder.TagSurface(bridge.gameObject, FootstepSurface.Wood);
            GameObject lever = DungeonPropBuilder.Lever(out Transform handle);
            lever.transform.SetParent(root.transform, false);
            lever.transform.localPosition = new Vector3(0f, 0f, -2.4f);
            BridgeLeverComponent component = lever.AddComponent<BridgeLeverComponent>();
            SerializedObject so = new SerializedObject(component);
            BattleEditorUtility.Set(so, "_bridge", bridge);
            BattleEditorUtility.Set(so, "_handle", handle);
            BattleEditorUtility.Set(so, "_holdTime", 0.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddInteractCollider(lever, new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 1.6f, 0.8f));
            BattleContentBuilder.SavePrefab(root, Prefab("BridgeLever"));
        }

        /// Burns whoever stands in the moat ring (out to ±10.5 m) sunk a quarter metre around the Alchemy Lab; bodies on the
        /// walkways, the lab and wing floors above it stay clear. The room draws the acid itself.
        private static void BuildAcidMoat()
        {
            GameObject root = new GameObject("AcidMoat");
            root.AddComponent<NetworkObject>();
            SerializedObject so = new SerializedObject(root.AddComponent<TrapComponent>());
            BattleEditorUtility.Set(so, "_kind", TrapKind.Caltrops);
            BattleEditorUtility.Set(so, "_damage", 8);
            BattleEditorUtility.Set(so, "_period", 0.5f);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(10.5f, 0.2f, 10.5f));
            BattleEditorUtility.Set(so, "_center", new Vector3(0f, -0.22f, 0f));
            BattleEditorUtility.Set(so, "_victimMask", (LayerMask)(1 << LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer)));
            BattleEditorUtility.Set(so, "_slowMagnitude", 30f);
            BattleEditorUtility.Set(so, "_slowDuration", 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab("AcidMoat"));
        }

        private static void BuildCaltrops()
        {
            Material steel = DungeonPropBuilder.RustyMetal;
            GameObject root = new GameObject("Caltrops");
            System.Random random = new System.Random(5);

            for (int i = 0; i < 7; i++)
            {
                Vector3 position = new Vector3(((float)random.NextDouble() - 0.5f) * 1.6f, 0.08f, ((float)random.NextDouble() - 0.5f) * 1.6f);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Spike" + i, root.transform, position, new Vector3(45f, random.Next(0, 90), 45f), new Vector3(0.04f, 0.18f, 0.04f), steel);
            }

            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            TrapComponent trap = root.AddComponent<TrapComponent>();
            SerializedObject so = new SerializedObject(trap);
            BattleEditorUtility.Set(so, "_kind", TrapKind.Caltrops);
            BattleEditorUtility.Set(so, "_damage", 6);
            BattleEditorUtility.Set(so, "_period", 1f);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(1f, 0.5f, 1f));
            BattleEditorUtility.Set(so, "_center", new Vector3(0f, 0.4f, 0f));
            BattleEditorUtility.Set(so, "_victimMask", (LayerMask)(1 << LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer)));
            BattleEditorUtility.Set(so, "_lifetime", 30f);
            BattleEditorUtility.Set(so, "_slowMagnitude", 40f);
            BattleEditorUtility.Set(so, "_slowDuration", 2f);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab("Caltrops"));
        }

        /// Iron jaws on a plate: the teeth stand up when they snap shut on the first body that steps in. Skills set it 0.2 m
        /// above the ground, so the model sits that much lower.
        private static void BuildHuntingTrap()
        {
            Material steel = DungeonPropBuilder.RustyMetal;
            GameObject root = new GameObject(DungeonClassLibrary.HuntingTrap);
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Cylinder, "Plate", root.transform, new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(0.55f, 0.02f, 0.55f), steel);
            Transform jaws = BattleEditorUtility.CreateChild("Jaws", root.transform).transform;

            for (int i = 0; i < 10; i++)
            {
                float angle = i * 36f;
                Vector3 position = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0.08f, 0.24f);
                BattleEditorUtility.CreatePrimitive(PrimitiveType.Cube, "Tooth" + i, jaws, position, new Vector3(-20f, angle, 0f), new Vector3(0.05f, 0.16f, 0.02f), steel);
            }

            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            TrapComponent trap = root.AddComponent<TrapComponent>();
            SerializedObject so = new SerializedObject(trap);
            BattleEditorUtility.Set(so, "_kind", TrapKind.Spikes);
            BattleEditorUtility.Set(so, "_damage", 15);
            BattleEditorUtility.Set(so, "_activeTime", 1.2f);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(0.35f, 0.5f, 0.35f));
            BattleEditorUtility.Set(so, "_center", new Vector3(0f, 0.2f, 0f));
            BattleEditorUtility.Set(so, "_victimMask", (LayerMask)(1 << LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer)));
            BattleEditorUtility.Set(so, "_moving", jaws);
            BattleEditorUtility.Set(so, "_restPosition", new Vector3(0f, -0.27f, 0f));
            BattleEditorUtility.Set(so, "_activePosition", new Vector3(0f, -0.2f, 0f));
            BattleEditorUtility.Set(so, "_lifetime", 60f);
            BattleEditorUtility.Set(so, "_slowMagnitude", 70f);
            BattleEditorUtility.Set(so, "_slowDuration", 2f);
            BattleEditorUtility.Set(so, "_isSingleUse", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab(DungeonClassLibrary.HuntingTrap));
        }

        private static void BuildSmokePot()
        {
            GameObject root = new GameObject("SmokePot");
            ParticleSystem smoke = BattleEditorUtility.CreateChild("Smoke", root.transform).AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.35f, 0.38f, 0.7f), new Color(0.2f, 0.2f, 0.22f, 0.6f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = 30f;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.5f;
            ParticleSystemRenderer renderer = smoke.GetComponent<ParticleSystemRenderer>();
            Material material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{DungeonTextureBuilder.Folder}/Flame.png"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, $"{DungeonPropBuilder.MaterialsFolder}/Smoke.mat");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            root.AddComponent<SmokeCloudComponent>();
            BattleContentBuilder.SavePrefab(root, Prefab("SmokePot"));
        }

        private static void BuildSpikeTrap()
        {
            GameObject root = DungeonPropBuilder.SpikeTrap(out Transform spikes);
            root.AddComponent<NetworkObject>();
            // Spawned at runtime in the generated catacombs: clients need the spot it stands on.
            root.AddComponent<NetworkTransform>();
            TrapComponent trap = root.AddComponent<TrapComponent>();
            SerializedObject so = new SerializedObject(trap);
            BattleEditorUtility.Set(so, "_kind", TrapKind.Spikes);
            BattleEditorUtility.Set(so, "_damage", 20);
            BattleEditorUtility.Set(so, "_period", 3f);
            BattleEditorUtility.Set(so, "_activeTime", 0.5f);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(1f, 0.6f, 1f));
            BattleEditorUtility.Set(so, "_center", new Vector3(0f, 0.6f, 0f));
            BattleEditorUtility.Set(so, "_victimMask", (LayerMask)(1 << LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer)));
            BattleEditorUtility.Set(so, "_moving", spikes);
            BattleEditorUtility.Set(so, "_restPosition", new Vector3(0f, -0.7f, 0f));
            BattleEditorUtility.Set(so, "_activePosition", new Vector3(0f, 0.05f, 0f));
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab("SpikeTrap"));
        }

        private static void BuildBladeTrap()
        {
            GameObject root = DungeonPropBuilder.BladeTrap(out Transform pivot);
            root.AddComponent<NetworkObject>();
            // Spawned at runtime in the generated catacombs: clients need the spot it stands on.
            root.AddComponent<NetworkTransform>();
            TrapComponent trap = root.AddComponent<TrapComponent>();
            SerializedObject so = new SerializedObject(trap);
            BattleEditorUtility.Set(so, "_kind", TrapKind.SwingingBlade);
            BattleEditorUtility.Set(so, "_damage", 25);
            BattleEditorUtility.Set(so, "_period", 2.6f);
            BattleEditorUtility.Set(so, "_halfExtents", new Vector3(0.9f, 1.1f, 0.4f));
            BattleEditorUtility.Set(so, "_center", new Vector3(0f, 1.1f, 0f));
            BattleEditorUtility.Set(so, "_victimMask", (LayerMask)(1 << LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer)));
            BattleEditorUtility.Set(so, "_moving", pivot);
            BattleEditorUtility.Set(so, "_swingEuler", new Vector3(0f, 0f, 70f));
            so.ApplyModifiedPropertiesWithoutUndo();
            BattleContentBuilder.SavePrefab(root, Prefab("BladeTrap"));
        }

        /// Shift that sets the turned model on the ground, centered over the item's pivot.
        private static Vector3 GroundOffset(GameObject model, Quaternion turn)
        {
            Vector3 min = Vector3.positiveInfinity;
            Vector3 max = Vector3.negativeInfinity;

            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Matrix4x4 matrix = Matrix4x4.Rotate(turn) * model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;

                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 point = matrix.MultiplyPoint3x4(vertex);
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                }
            }

            Vector3 center = (min + max) * 0.5f;

            return new Vector3(-center.x, -min.y, -center.z);
        }

        private static string Sanitize(string name)
        {
            return name.Replace(" ", string.Empty).Replace("'", string.Empty).Replace("É", "E");
        }
    }
}
