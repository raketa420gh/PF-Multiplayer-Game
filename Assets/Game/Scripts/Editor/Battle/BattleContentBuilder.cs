using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Dungeon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    internal static class BattleContentBuilder
    {
        public const string FighterPath = BattleEditorUtility.PrefabsFolder + "/Fighter.prefab";
        public const string BotPath = BattleEditorUtility.PrefabsFolder + "/BotFighter.prefab";

        internal sealed class Loadout
        {
            public string Name;
            public WeaponConfig Config;
        }

        /// Everything the fighter prefab is made of, so other builders can add components before saving.
        internal sealed class FighterParts
        {
            public GameObject Root;
            public Animator Animator;
            public CharacterModelComponent Model;
            public HealthComponent Health;
            public FighterMoveComponent Move;
            public FighterBodyComponent Body;
            public CombatComponent Combat;
            public DamageReceiverComponent Receiver;
            public ProjectileComponent Projectiles;
            public FighterComponent Fighter;
            public HitboxRoot HitboxRoot;
            public Transform[] Sockets;
        }

        [MenuItem("Tools/Game/Battle/Build Content")]
        public static void Build()
        {
            Loadout[] loadouts = BuildWeapons(out GameObject arrow, out GameObject orb);

            FighterParts parts = CreateFighter(loadouts, arrow, orb, 4, "Fighter");
            WidenPlayer(parts);
            GameObject fighter = SavePrefab(parts.Root, FighterPath);
            BuildBot(fighter);

            AssetDatabase.SaveAssets();
            Debug.Log($"[{nameof(BattleContentBuilder)}] Content built: {fighter.name}");
        }

        /// Builds weapon visuals and configs for the full catalog, in DungeonWeaponLibrary.CatalogOrder.
        internal static Loadout[] BuildWeapons(out GameObject arrow, out GameObject magicOrb)
        {
            BattleEditorUtility.EnsureFolder(BattleEditorUtility.ConfigsFolder);
            BattleEditorUtility.EnsureFolder(BattleEditorUtility.PrefabsFolder);
            BattleEditorUtility.EnsureFolder(BattleEditorUtility.MaterialsFolder);
            BattleEditorUtility.EnsureLayer(BattleEditorUtility.HitboxLayer);

            // The Tripo arming sword cut to a real one (DaD's length to width): 0.93 m long, the guard 21 cm wide and 9 cm ahead of
            // the fist, the tip at 79 cm, the grip 3.6 cm thick, the edge leading.
            GameObject sword = BattleWeaponPrefabBuilder.BuildTripo("Sword", "ArmingSword", BattleWeaponPrefabBuilder.TripoRod, new Vector3(0.7f, 0.95f, 0.7f),
                new Vector3(0f, 0.239f, 0f), new Vector3(0f, 0f, 0.088f));
            GameObject axe = DungeonWeaponPrefabBuilder.BuildAxe("BattleAxe", 0.92f, 0.3f, AxeStyle.Battle);
            GameObject staff = DungeonWeaponPrefabBuilder.BuildStaff();
            GameObject crossbow = DungeonWeaponPrefabBuilder.BuildCrossbow();
            GameObject shield = BattleWeaponPrefabBuilder.BuildTripo("Shield", "RoundShield", Quaternion.Euler(0f, 0f, 90f), 0.695f, new Vector3(0f, 0.489f, -0.0875f), new Vector3(0f, 0f, 0.012f));
            GameObject bow = BattleWeaponPrefabBuilder.BuildBow();
            GameObject book = DungeonWeaponPrefabBuilder.BuildBook();
            GameObject morningStar = DungeonWeaponPrefabBuilder.BuildMorningStar();
            GameObject ecu = DungeonWeaponPrefabBuilder.BuildEcu();
            GameObject vikingSword = BattleWeaponPrefabBuilder.BuildSword("VikingSword", 0.11f, 0.88f, 0.058f, 0.16f, 0.09f, SwordStyle.Viking);
            // Tripo daggers at the generated ones' size: the guard (imported y 0.30 / 0.345) 6 / 5 cm ahead of the fist, the tip at 38 / 35 cm;
            // the poniard is turned about its edge for the reverse grip, the blade to -Z.
            GameObject misericorde = BattleWeaponPrefabBuilder.BuildTripo("Misericorde", "Misericorde", BattleWeaponPrefabBuilder.TripoRod, 0.47f,
                new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0f, 0.06f));
            GameObject poniard = BattleWeaponPrefabBuilder.BuildTripo("Poniard", "Poniard", Quaternion.Euler(0f, 180f, 0f) * BattleWeaponPrefabBuilder.TripoRod, 0.48f,
                new Vector3(0f, 0.345f, 0f), new Vector3(0f, 0f, -0.05f));
            // 1.8 m from the pommel to the point as the footage's: a 33 cm grip, the guard 42 cm wide, the lugs above the ricasso.
            GameObject zweihander = BattleWeaponPrefabBuilder.BuildSword(DungeonWeaponLibrary.Zweihander, 0.09f, 1.43f, 0.044f, 0.42f, 0.33f, SwordStyle.Greatsword);
            GameObject club = DungeonWeaponPrefabBuilder.BuildClub();
            GameObject flangedMace = DungeonWeaponPrefabBuilder.BuildFlangedMace();
            GameObject warMaul = DungeonWeaponPrefabBuilder.BuildWarMaul();
            GameObject spear = DungeonWeaponPrefabBuilder.BuildSpear();
            GameObject falchion = DungeonWeaponPrefabBuilder.BuildFalchion();
            GameObject halberd = DungeonWeaponPrefabBuilder.BuildHalberd();
            GameObject pitchfork = DungeonWeaponPrefabBuilder.BuildPitchfork();
            GameObject quarterstaff = DungeonWeaponPrefabBuilder.BuildQuarterstaff();
            arrow = BattleWeaponPrefabBuilder.BuildArrow();
            magicOrb = DungeonWeaponPrefabBuilder.BuildMagicOrb();

            WeaponDefinition[] definitions = DungeonWeaponLibrary.CreateAll();
            Dictionary<string, (GameObject prefab, WeaponSocket socket)[]> attachments = new()
            {
                [DungeonWeaponLibrary.Bow] = new[] { (bow, WeaponSocket.LeftHand) },
                [DungeonWeaponLibrary.SwordShieldLeft] = new[] { (sword, WeaponSocket.LeftHand), (shield, WeaponSocket.RightShield) },
                [DungeonWeaponLibrary.Fists] = Array.Empty<(GameObject, WeaponSocket)>(),
                [DungeonWeaponLibrary.ArmingSword] = new[] { (sword, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.BattleAxe] = new[] { (axe, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Crossbow] = new[] { (crossbow, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.SkeletonCrossbow] = new[] { (crossbow, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Staff] = new[] { (staff, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Spellbook] = new[] { (book, WeaponSocket.LeftHand) },
                [DungeonWeaponLibrary.RatBite] = Array.Empty<(GameObject, WeaponSocket)>(),
                [DungeonWeaponLibrary.MorningStar] = new[] { (morningStar, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.VikingSword] = new[] { (vikingSword, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Misericorde] = new[] { (misericorde, WeaponSocket.RightHand) },
                // Held in the left hand: its clips are baked mirrored (IsLeftHanded).
                [DungeonWeaponLibrary.Poniard] = new[] { (poniard, WeaponSocket.LeftHand) },
                [DungeonWeaponLibrary.Zweihander] = new[] { (zweihander, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Club] = new[] { (club, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.FlangedMace] = new[] { (flangedMace, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.WarMaul] = new[] { (warMaul, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Spear] = new[] { (spear, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Falchion] = new[] { (falchion, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Halberd] = new[] { (halberd, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Pitchfork] = new[] { (pitchfork, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.Quarterstaff] = new[] { (quarterstaff, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.SkeletonSword] = new[] { (sword, WeaponSocket.RightHand) },
                [DungeonWeaponLibrary.SkeletonSwordEcu] = new[] { (sword, WeaponSocket.RightHand), (ecu, WeaponSocket.LeftShield) },
                [DungeonWeaponLibrary.SkeletonStaff] = new[] { (staff, WeaponSocket.RightHand) },
                // The torch is the belt item in the hand.
                [DungeonWeaponLibrary.Torch] = Array.Empty<(GameObject, WeaponSocket)>()
            };
            GameObject[] shields = { shield, ecu };

            foreach ((string weapon, Func<WeaponDefinition> _, string[] withShield) in DungeonWeaponLibrary.ShieldPairs)
            {
                for (int i = 0; i < withShield.Length; i++)
                    attachments[withShield[i]] = attachments[weapon].Append((shields[i], WeaponSocket.LeftShield)).ToArray();
            }

            string[] order = DungeonWeaponLibrary.CatalogOrder;
            Loadout[] loadouts = new Loadout[order.Length];

            using (TraceSampler sampler = new TraceSampler())
            {
                for (int i = 0; i < order.Length; i++)
                {
                    string name = order[i];
                    WeaponDefinition definition = FindDefinition(definitions, name);
                    loadouts[i] = CreateWeapon(sampler, name, definition, name == DungeonWeaponLibrary.SwordShieldLeft ? HandSide.Left : HandSide.Right, attachments[name]);
                }
            }

            MovementConfig movement = BattleEditorUtility.LoadOrCreate<MovementConfig>($"{BattleEditorUtility.ConfigsFolder}/Movement.asset");
            SerializedObject so = new SerializedObject(movement);
            BattleEditorUtility.Set(so, "_runSpeed", 3.36f);
            BattleEditorUtility.Set(so, "_walkMultiplier", 0.4f);
            BattleEditorUtility.Set(so, "_crouchMultiplier", 0.65f);
            BattleEditorUtility.Set(so, "_backpedalMultiplier", 0.6f);
            BattleEditorUtility.Set(so, "_crouchHeight", 1.4f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return loadouts;
        }

        /// Definitions are matched by display identity: entries sharing clips keep their own damage through a dedicated definition.
        private static WeaponDefinition FindDefinition(WeaponDefinition[] definitions, string name)
        {
            string prefix = DungeonWeaponLibrary.SharedPrefix(name);
            string displayName = DungeonWeaponLibrary.VariantName(name);

            foreach (WeaponDefinition definition in definitions)
            {
                if (definition.Prefix == prefix && (displayName == null ? !DungeonWeaponLibrary.IsVariant(definition) : definition.DisplayName == displayName))
                    return definition;
            }

            return DungeonWeaponLibrary.Find(definitions, prefix);
        }

        private static Loadout CreateWeapon(TraceSampler sampler, string assetName, WeaponDefinition definition, HandSide mainHand,
            params (GameObject prefab, WeaponSocket socket)[] attachments)
        {
            WeaponConfig config = BattleEditorUtility.LoadOrCreate<WeaponConfig>($"{BattleEditorUtility.ConfigsFolder}/{assetName}.asset");
            SerializedObject so = new SerializedObject(config);

            BattleEditorUtility.Set(so, "_displayName", assetName == DungeonWeaponLibrary.SwordShieldLeft ? definition.DisplayName + " (left hand)" : definition.DisplayName);
            BattleEditorUtility.Set(so, "_kind", definition.Kind);
            BattleEditorUtility.Set(so, "_mainHand", mainHand);
            BattleEditorUtility.Set(so, "_animationPrefix", definition.Prefix);
            BattleEditorUtility.Set(so, "_deflectDuration", definition.DeflectDuration);
            // A shield on the arm of an empty hand is not put away like bare hands.
            BattleEditorUtility.Set(so, "_isBareHands", definition.IsUnarmed && attachments.Length == 0);
            BattleEditorUtility.Set(so, "_equipTime", definition.EquipVia.Count > 0 ? definition.EquipVia[^1].Time : 0f);
            BattleEditorUtility.Set(so, "_equipShown", definition.EquipShown);
            BattleEditorUtility.Set(so, "_unequipTime", definition.UnequipVia.Count > 0 ? definition.UnequipVia[^1].Time : 0f);
            BattleEditorUtility.Set(so, "_unequipHidden", definition.UnequipHidden);
            BattleEditorUtility.Set(so, "_reach", definition.Reach);
            BattleEditorUtility.Set(so, "_damageType", DamageType.Physical);
            (int impact, int stability) = DungeonWeaponLibrary.Force(definition.DisplayName);
            BattleEditorUtility.Set(so, "_impact", impact);
            BattleEditorUtility.Set(so, "_block._stability", stability);
            Vector3 reactions = DungeonWeaponLibrary.BlockReactions(definition.DisplayName);
            BattleEditorUtility.Set(so, "_block._weakReaction", reactions.x);
            BattleEditorUtility.Set(so, "_block._midReaction", reactions.y);
            BattleEditorUtility.Set(so, "_block._heavyReaction", reactions.z);

            SetGuardMove(so, definition.DisplayName);

            so.FindProperty("_attachments").arraySize = attachments.Length;

            for (int i = 0; i < attachments.Length; i++)
            {
                BattleEditorUtility.Set(so, $"_attachments.Array.data[{i}]._prefab", attachments[i].prefab);
                BattleEditorUtility.Set(so, $"_attachments.Array.data[{i}]._socket", attachments[i].socket);
            }

            so.FindProperty("_attacks").arraySize = definition.Attacks.Length;

            for (int i = 0; i < definition.Attacks.Length; i++)
                SetAttack(sampler, so, $"_attacks.Array.data[{i}].", assetName, definition, definition.Attacks[i], FighterAnimComponent.AttackSuffix + i, i);

            BattleEditorUtility.Set(so, "_hasRiposte", definition.Riposte != null);

            if (definition.Riposte != null)
                SetAttack(sampler, so, "_riposte.", assetName, definition, definition.Riposte, FighterAnimComponent.RiposteSuffix, DungeonWeaponLibrary.RiposteChain);

            BattleEditorUtility.Set(so, "_riposte._moveMultiplier", DungeonWeaponLibrary.RiposteMove);
            BattleEditorUtility.Set(so, "_block._canBlock", definition.CanBlock);

            if (definition.CanBlock)
            {
                BattleEditorUtility.Set(so, "_block._raiseTime", definition.BlockRaise);
                BattleEditorUtility.Set(so, "_block._impactDuration", definition.BlockImpact);
                BattleEditorUtility.Set(so, "_block._recoveryDuration", definition.BlockRecovery);
                BattleEditorUtility.Set(so, "_block._lowerTime", definition.BlockLower);
                BattleEditorUtility.Set(so, "_block._attackRecovery", definition.BlockAfter);
            }

            BattleEditorUtility.Set(so, "_ranged._fullDrawTime", definition.DrawTime > 0f ? definition.DrawTime : BattleAnimationLibrary.FullDrawTime);
            BattleEditorUtility.Set(so, "_ranged._reloadTime", definition.ReloadTime > 0f ? definition.ReloadTime : BattleAnimationLibrary.ReloadTime);
            BattleEditorUtility.Set(so, "_ranged._isManualReload", definition.IsManualReload);
            BattleEditorUtility.Set(so, "_ranged._muzzle", sampler.SampleMuzzle(definition));
            BattleEditorUtility.Set(so, "_castEmit", definition.CastEmit);
            BattleEditorUtility.Set(so, "_castReleaseTime", definition.CastEmit > 0f ? definition.CastReleaseVia[^1].Time : 0f);
            BattleEditorUtility.Set(so, "_castMuzzle", sampler.SampleCastMuzzle(definition));
            BattleEditorUtility.Set(so, "_idleSway", definition.IdleSway);
            BattleEditorUtility.Set(so, "_swingFade", definition.SwingFade);
            BattleEditorUtility.Set(so, "_ranged._quiverSize", definition.QuiverSize);

            if (definition.QuiverSize > 0)
                BattleEditorUtility.Set(so, "_ranged._restockTime", definition.ReloadVia[^1].Time);
            BattleEditorUtility.Set(so, "_ranged._minSpeed", definition.ArrowMinSpeed > 0f ? definition.ArrowMinSpeed : BattleAnimationLibrary.ArrowMinSpeed);
            BattleEditorUtility.Set(so, "_ranged._maxSpeed", definition.ArrowMaxSpeed > 0f ? definition.ArrowMaxSpeed : BattleAnimationLibrary.ArrowMaxSpeed);
            BattleEditorUtility.Set(so, "_ranged._minDamage", definition.ArrowMinDamage > 0 ? definition.ArrowMinDamage : 14);
            BattleEditorUtility.Set(so, "_ranged._maxDamage", definition.ArrowMaxDamage > 0 ? definition.ArrowMaxDamage : 31);
            BattleEditorUtility.Set(so, "_ranged._gravity", BattleAnimationLibrary.ArrowGravity);
            so.ApplyModifiedPropertiesWithoutUndo();

            return new Loadout
            {
                Name = assetName,
                Config = config
            };
        }

        private static void SetAttack(TraceSampler sampler, SerializedObject so, string path, string assetName, WeaponDefinition definition,
            AttackDefinition attack, string suffix, int index)
        {
            sampler.SampleTrace(definition, attack, definition.Prefix + suffix, out List<Vector3> traceBase, out List<Vector3> traceTip);

            // The crosshair is the player's: a monster's blow goes where its clip takes it.
            if (!definition.IsWholeBody)
                CheckPeak(assetName + suffix, attack, traceBase, traceTip);

            BattleEditorUtility.Set(so, path + "_windupTime", attack.Windup);
            BattleEditorUtility.Set(so, path + "_activeTime", attack.Active);
            BattleEditorUtility.Set(so, path + "_recoveryTime", attack.Recovery);
            BattleEditorUtility.Set(so, path + "_comboWindowStart", attack.ComboStart);
            (float delay, float close) = DungeonWeaponLibrary.Chain(definition.DisplayName, index);
            float end = attack.Windup + attack.Active;
            BattleEditorUtility.Set(so, path + "_comboWindowEnd", close > 0f ? Mathf.Min(end + close, end + attack.Recovery) : attack.ComboEnd);
            BattleEditorUtility.Set(so, path + "_chainDelay", delay);
            BattleEditorUtility.Set(so, path + "_damage", attack.Damage);
            BattleEditorUtility.Set(so, path + "_moveMultiplier", attack.MoveMultiplier);
            BattleEditorUtility.Set(so, path + "_staggerDuration", attack.Stagger);
            BattleEditorUtility.Set(so, path + "_traceSampleRate", BattleAnimationBuilder.FrameRate);
            BattleEditorUtility.Set(so, path + "_traceBase", traceBase);
            BattleEditorUtility.Set(so, path + "_traceTip", traceTip);
        }

        /// The baked blade must cross the crosshair ray at the peak of the swing, or aimed hits would not register.
        private static void CheckPeak(string swing, AttackDefinition attack, List<Vector3> traceBase, List<Vector3> traceTip)
        {
            const float tolerance = 0.01f;
            int sample = Mathf.RoundToInt(BattleAnimationLibrary.PeakTime(attack) * BattleAnimationBuilder.FrameRate);
            Vector2 eye = BattleAnimationLibrary.Eye;
            Vector2 start = traceBase[sample];
            Vector2 end = traceTip[sample];
            Vector2 blade = end - start;
            float along = Mathf.Clamp01(Vector2.Dot(eye - start, blade) / Mathf.Max(blade.sqrMagnitude, 1e-6f));
            float miss = Vector2.Distance(eye, start + blade * along);

            if (miss > tolerance)
                Debug.LogError($"[{nameof(BattleContentBuilder)}] {swing}: the peak misses the crosshair by {miss:0.000} m");
        }

        /// The simulation body is authored data, not measured on the model: swapping the character must not move the
        /// hitbox pivots or the eye. The character builder scales the model to this body instead.
        private static BodyConfig CreateBodyConfig()
        {
            BodyConfig config = BattleEditorUtility.LoadOrCreate<BodyConfig>($"{BattleEditorUtility.ConfigsFolder}/Body.asset");
            SerializedObject so = new SerializedObject(config);
            BattleEditorUtility.Set(so, "_spinePivots", new[] { new Vector3(0f, 1.1f, -0.02f), new Vector3(0f, 1.225f, -0.03f), new Vector3(0f, 1.36f, -0.045f) });
            BattleEditorUtility.Set(so, "_eyePoint", BattleAnimationLibrary.Eye);
            BattleEditorUtility.Set(so, "_crouchDrop", BattleAnimationLibrary.CrouchDrop);
            so.ApplyModifiedPropertiesWithoutUndo();

            return config;
        }

        /// Assembles an unsaved fighter with the whole weapon catalog, hitboxes, animation, camera and views.
        /// Players are a fifth wider than monsters of their size: two of them shoulder to shoulder keep some room between them.
        /// The capsule that keeps others off is a tenth wider still: nobody stands nose to nose in a melee.
        internal static void WidenPlayer(FighterParts parts)
        {
            const float scale = 1.2f;
            const float blockerScale = 1.1f;
            parts.Root.GetComponent<CharacterController>().radius *= scale;
            parts.Move.Blocker.radius *= scale * blockerScale;
        }

        internal static FighterParts CreateFighter(Loadout[] loadouts, GameObject arrow, GameObject magicOrb, int slotCount, string name)
        {
            BodyConfig bodyConfig = CreateBodyConfig();
            MovementConfig movement = BattleEditorUtility.LoadOrCreate<MovementConfig>($"{BattleEditorUtility.ConfigsFolder}/Movement.asset");
            HitZoneConfig zones = BattleEditorUtility.LoadOrCreate<HitZoneConfig>($"{BattleEditorUtility.ConfigsFolder}/HitZones.asset");
            int hitboxLayer = LayerMask.NameToLayer(BattleEditorUtility.HitboxLayer);
            GameObject root = new GameObject(name) { layer = LayerMask.NameToLayer(BattleEditorUtility.CharacterLayer) };

            CharacterController collider = root.AddComponent<CharacterController>();
            collider.height = 1.85f;
            collider.radius = 0.3f;
            collider.center = new Vector3(0f, 0.925f, 0f);
            collider.stepOffset = 0.3f;
            collider.skinWidth = 0.03f;
            CapsuleCollider blocker = BattleEditorUtility.CreateBlocker(root.transform, BattleEditorUtility.BlockerRadius, collider.height);

            root.AddComponent<NetworkObject>();
            NetworkCharacterController controller = root.AddComponent<NetworkCharacterController>();
            HealthComponent health = root.AddComponent<HealthComponent>();
            FighterMoveComponent move = root.AddComponent<FighterMoveComponent>();
            FighterBodyComponent body = root.AddComponent<FighterBodyComponent>();
            HitboxRoot hitboxRoot = root.AddComponent<HitboxRoot>();
            DamageReceiverComponent receiver = root.AddComponent<DamageReceiverComponent>();
            ProjectileComponent projectiles = root.AddComponent<ProjectileComponent>();
            CombatComponent combat = root.AddComponent<CombatComponent>();
            FighterComponent fighter = root.AddComponent<FighterComponent>();

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), root.transform);
            model.name = "Model";
            BattleEditorUtility.SetLayerRecursively(model, root.layer);

            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Transform[] sockets = BattlePoseRig.CreateSockets(animator);

            Transform hitboxes = BattleEditorUtility.CreateChild("Hitboxes", root.transform).transform;
            List<Transform> upper = new List<Transform>
            {
                CreateSphereHitbox(hitboxes, hitboxRoot, "Head", HitZone.Head, new Vector3(0f, 1.74f, 0f), 0.14f, hitboxLayer).transform,
                CreateBoxHitbox(hitboxes, hitboxRoot, "Chest", HitZone.Torso, new Vector3(0f, 1.38f, -0.02f), new Vector3(0.22f, 0.2f, 0.14f), hitboxLayer).transform
            };
            Transform[] lower =
            {
                CreateBoxHitbox(hitboxes, hitboxRoot, "Abdomen", HitZone.Torso, new Vector3(0f, 1.08f, -0.01f), new Vector3(0.18f, 0.12f, 0.12f), hitboxLayer).transform,
                CreateBoxHitbox(hitboxes, hitboxRoot, "Thighs", HitZone.Legs, new Vector3(0f, 0.7f, 0f), new Vector3(0.19f, 0.25f, 0.13f), hitboxLayer).transform
            };
            CreateBoxHitbox(hitboxes, hitboxRoot, "Shins", HitZone.Legs, new Vector3(0f, 0.24f, 0.02f), new Vector3(0.17f, 0.24f, 0.13f), hitboxLayer);

            WeaponConfig[] configs = Array.ConvertAll(loadouts, loadout => loadout.Config);
            Hitbox[] blockHitboxes = CreateBlockHitboxes(hitboxRoot, configs, sockets, hitboxLayer);
            hitboxRoot.BroadRadius = 2.2f;
            hitboxRoot.Offset = new Vector3(0f, 1f, 0f);

            SerializedObject so = new SerializedObject(move);
            BattleEditorUtility.Set(so, "_config", movement);
            BattleEditorUtility.Set(so, "_controller", controller);
            BattleEditorUtility.Set(so, "_collider", collider);
            BattleEditorUtility.Set(so, "_blocker", blocker);
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(body);
            BattleEditorUtility.Set(so, "_config", bodyConfig);
            BattleEditorUtility.Set(so, "_move", move);
            BattleEditorUtility.Set(so, "_upperHitboxes", upper);
            BattleEditorUtility.Set(so, "_lowerHitboxes", lower);
            so.ApplyModifiedPropertiesWithoutUndo();

            SetupReceiver(receiver, health, hitboxRoot, zones);

            so = new SerializedObject(projectiles);
            BattleEditorUtility.Set(so, "_ownReceiver", receiver);
            BattleEditorUtility.Set(so, "_hitMask", (LayerMask)((1 << hitboxLayer) | 1));
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(combat);
            BattleEditorUtility.Set(so, "_config", BattleEditorUtility.LoadOrCreate<CombatConfig>($"{BattleEditorUtility.ConfigsFolder}/Combat.asset"));
            BattleEditorUtility.Set(so, "_body", body);
            BattleEditorUtility.Set(so, "_projectiles", projectiles);
            BattleEditorUtility.Set(so, "_receiver", receiver);
            BattleEditorUtility.Set(so, "_hitboxRoot", hitboxRoot);
            BattleEditorUtility.Set(so, "_loadout", configs);
            BattleEditorUtility.Set(so, "_blockHitboxes", blockHitboxes);
            BattleEditorUtility.Set(so, "_hitMask", (LayerMask)((1 << hitboxLayer) | 1));
            BattleEditorUtility.Set(so, "_slotCount", slotCount);
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(fighter);
            BattleEditorUtility.Set(so, "_health", health);
            BattleEditorUtility.Set(so, "_move", move);
            BattleEditorUtility.Set(so, "_body", body);
            BattleEditorUtility.Set(so, "_combat", combat);
            BattleEditorUtility.Set(so, "_receiver", receiver);
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(root.AddComponent<FighterAnimComponent>());
            BattleEditorUtility.Set(so, "_fighter", fighter);
            BattleEditorUtility.Set(so, "_animator", animator);
            BattleEditorUtility.Set(so, "_spineBones", new[]
            {
                animator.GetBoneTransform(HumanBodyBones.Spine),
                animator.GetBoneTransform(HumanBodyBones.Chest),
                animator.GetBoneTransform(HumanBodyBones.UpperChest)
            });
            BattleEditorUtility.Set(so, "_headBone", animator.GetBoneTransform(HumanBodyBones.Head));
            so.ApplyModifiedPropertiesWithoutUndo();

            BattleEditorUtility.Set(root.AddComponent<FighterCameraComponent>(), "_fighter", fighter);

            so = new SerializedObject(root.AddComponent<WeaponViewComponent>());
            BattleEditorUtility.Set(so, "_combat", combat);
            BattleEditorUtility.Set(so, "_sockets", sockets);
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(root.AddComponent<ProjectileViewComponent>());
            BattleEditorUtility.Set(so, "_projectiles", projectiles);
            BattleEditorUtility.Set(so, "_arrowPrefab", arrow);
            BattleEditorUtility.Set(so, "_magicPrefab", magicOrb);
            BattleEditorUtility.Set(so, "_vfx", AbilityVfxBuilder.Load());
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(root.AddComponent<HitFeedbackComponent>());
            BattleEditorUtility.Set(so, "_receiver", receiver);
            BattleEditorUtility.Set(so, "_combat", combat);
            so.ApplyModifiedPropertiesWithoutUndo();

            return new FighterParts
            {
                Root = root,
                Animator = animator,
                Model = model.GetComponent<CharacterModelComponent>(),
                Health = health,
                Move = move,
                Body = body,
                Combat = combat,
                Receiver = receiver,
                Projectiles = projectiles,
                Fighter = fighter,
                HitboxRoot = hitboxRoot,
                Sockets = sockets
            };
        }

        /// The guard of every weapon: a box around the model held in the block (the shield, else the weapon itself), as its physics
        /// asset is in DaD, riding on the socket. Weapons with the same guard share a hitbox: Fusion takes no more than
        /// MAX_HITBOXES under one root and drops the rest without a word.
        private static Hitbox[] CreateBlockHitboxes(HitboxRoot root, WeaponConfig[] configs, Transform[] sockets, int layer)
        {
            Dictionary<(GameObject, WeaponSocket), Hitbox> shared = new();
            Hitbox[] hitboxes = new Hitbox[configs.Length];

            for (int i = 0; i < configs.Length; i++)
            {
                WeaponAttachment held = Array.Find(configs[i].Attachments, attachment => attachment.Socket is WeaponSocket.LeftShield or WeaponSocket.RightShield)
                    ?? (configs[i].Attachments.Length > 0 ? configs[i].Attachments[0] : null);

                if (!configs[i].Block.CanBlock || held == null)
                    continue;

                if (!shared.TryGetValue((held.Prefab, held.Socket), out Hitbox hitbox))
                {
                    Bounds bounds = GetGuardBounds(held.Prefab, out Quaternion rotation);
                    ZoneHitbox box = CreateBoxHitbox(sockets[(int)held.Socket], root, "Block" + held.Prefab.name, HitZone.Block, rotation * bounds.center,
                        Vector3.Max(bounds.extents, Vector3.one * 0.02f), layer);
                    box.transform.localRotation = rotation;
                    // A round shield is as wide as it is high about the axis of its socket.
                    BattleEditorUtility.Set(box, "_isRound", configs[i].HasShield && Mathf.Abs(bounds.extents.x - bounds.extents.y) < 0.01f);
                    shared[(held.Prefab, held.Socket)] = hitbox = box;
                }

                hitboxes[i] = hitbox;
            }

            root.InitHitboxes();
            int count = root.GetComponentsInChildren<Hitbox>(true).Length;

            if (count > HitboxRoot.MAX_HITBOXES)
                Debug.LogError($"[{nameof(BattleContentBuilder)}] {root.name}: {count} hitboxes, Fusion registers only {HitboxRoot.MAX_HITBOXES}: the rest never block");

            return hitboxes;
        }

        /// The bounds of the model (of the shut book) along the axes of the socket, or along the model's own where it is held at an
        /// angle and the socket's would leave air around it.
        private static Bounds GetGuardBounds(GameObject prefab, out Quaternion rotation)
        {
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            MeshFilter shut = Array.Find(filters, filter => filter.name == "Closed");
            filters = shut != null ? new[] { shut } : filters;
            Quaternion tilted = Quaternion.Inverse(prefab.transform.rotation) * filters[0].transform.rotation;
            Bounds straight = GetBounds(prefab, filters, Quaternion.identity);
            Bounds own = GetBounds(prefab, filters, tilted);
            bool isTilted = own.size.x * own.size.y * own.size.z < straight.size.x * straight.size.y * straight.size.z * 0.8f;
            rotation = isTilted ? tilted : Quaternion.identity;

            return isTilted ? own : straight;
        }

        private static Bounds GetBounds(GameObject prefab, MeshFilter[] filters, Quaternion axes)
        {
            Bounds bounds = default;
            bool hasBounds = false;

            foreach (MeshFilter filter in filters)
            {
                Matrix4x4 matrix = Matrix4x4.Rotate(Quaternion.Inverse(axes)) * prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Bounds local = filter.sharedMesh.bounds;

                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));

                    if (!hasBounds)
                        bounds = new Bounds(corner, Vector3.zero);
                    else
                        bounds.Encapsulate(corner);

                    hasBounds = true;
                }
            }

            return bounds;
        }

        private static void SetGuardMove(SerializedObject so, string displayName)
        {
            (float guard, float reaction) = DungeonWeaponLibrary.GuardMove(displayName);
            BattleEditorUtility.Set(so, "_block._moveMultiplier", guard);
            BattleEditorUtility.Set(so, "_block._reactionMoveMultiplier", reaction);
            BattleEditorUtility.Set(so, "_blockedDuration", DungeonWeaponLibrary.BlockedTime(displayName));
        }

        /// Guards alone, in seconds: the hitboxes of the players' prefabs and the block and riposte numbers of the weapons, without
        /// the clips, traces and models a full build makes again.
        [MenuItem("Tools/Game/Battle/Refit Guards")]
        public static void RefitGuards()
        {
            WeaponDefinition[] definitions = DungeonWeaponLibrary.CreateAll();

            foreach (string path in new[] { FighterPath, BattleEditorUtility.PrefabsFolder.Replace("Battle", "Dungeon") + "/Adventurer.prefab" })
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                CombatComponent combat = root.GetComponent<CombatComponent>();
                HitboxRoot hitboxRoot = root.GetComponent<HitboxRoot>();
                SerializedProperty sockets = new SerializedObject(root.GetComponent<WeaponViewComponent>()).FindProperty("_sockets");
                Transform[] sources = new Transform[sockets.arraySize];

                for (int i = 0; i < sources.Length; i++)
                    sources[i] = (Transform)sockets.GetArrayElementAtIndex(i).objectReferenceValue;

                foreach (ZoneHitbox hitbox in root.GetComponentsInChildren<ZoneHitbox>(true))
                {
                    if (hitbox.Zone == HitZone.Block)
                        Object.DestroyImmediate(hitbox.gameObject);
                }

                BattleEditorUtility.Set(combat, "_blockHitboxes", CreateBlockHitboxes(hitboxRoot, combat.Catalog, sources, LayerMask.NameToLayer(BattleEditorUtility.HitboxLayer)));
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            foreach (string name in DungeonWeaponLibrary.CatalogOrder)
            {
                WeaponDefinition definition = FindDefinition(definitions, name);
                WeaponConfig config = AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{BattleEditorUtility.ConfigsFolder}/{name}.asset");
                SerializedObject so = new SerializedObject(config);
                SetGuardMove(so, definition.DisplayName);

                if (definition.Riposte != null)
                {
                    BattleEditorUtility.Set(so, "_riposte._moveMultiplier", DungeonWeaponLibrary.RiposteMove);
                    BattleEditorUtility.Set(so, "_riposte._damage", definition.Riposte.Damage);
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(config);
            }
        }

        private static void BuildBot(GameObject fighterPrefab)
        {
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(fighterPrefab);
            root.name = "BotFighter";
            CharacterModelComponent model = root.GetComponentInChildren<CharacterModelComponent>();
            model.SetFemale(true);

            for (OutfitPart part = OutfitPart.RangerBody; part <= OutfitPart.RangerBoots; part++)
                model.Show(part, null, Color.white);

            BattleEditorUtility.Set(root.AddComponent<BotBrainComponent>(), "_fighter", root.GetComponent<FighterComponent>());

            SavePrefab(root, BotPath);
        }

        internal static void SetupReceiver(DamageReceiverComponent receiver, HealthComponent health, HitboxRoot hitboxRoot, HitZoneConfig zones)
        {
            SerializedObject so = new SerializedObject(receiver);
            BattleEditorUtility.Set(so, "_health", health);
            BattleEditorUtility.Set(so, "_hitboxRoot", hitboxRoot);
            BattleEditorUtility.Set(so, "_zoneConfig", zones);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static ZoneHitbox CreateBoxHitbox(Transform parent, HitboxRoot root, string name, HitZone zone, Vector3 position,
            Vector3 extents, int layer)
        {
            ZoneHitbox hitbox = CreateHitbox(parent, root, name, zone, position, layer);
            hitbox.Type = HitboxTypes.Box;
            hitbox.BoxExtents = extents;

            return hitbox;
        }

        internal static ZoneHitbox CreateSphereHitbox(Transform parent, HitboxRoot root, string name, HitZone zone, Vector3 position,
            float radius, int layer)
        {
            ZoneHitbox hitbox = CreateHitbox(parent, root, name, zone, position, layer);
            hitbox.Type = HitboxTypes.Sphere;
            hitbox.SphereRadius = radius;

            return hitbox;
        }

        private static ZoneHitbox CreateHitbox(Transform parent, HitboxRoot root, string name, HitZone zone, Vector3 position, int layer)
        {
            GameObject go = BattleEditorUtility.CreateChild(name, parent, position);
            go.layer = layer;
            ZoneHitbox hitbox = go.AddComponent<ZoneHitbox>();
            hitbox.Root = root;
            BattleEditorUtility.Set(hitbox, "_zone", zone);

            return hitbox;
        }

        internal static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            return prefab;
        }

        /// Plays the built controller on a model instance to read weapon socket poses exactly as they appear at runtime.
        private sealed class TraceSampler : IDisposable
        {
            private readonly GameObject _root;
            private readonly Animator _animator;
            private readonly Transform[] _sockets;

            public TraceSampler()
            {
                _root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
                _animator = _root.GetComponent<Animator>();
                _sockets = BattlePoseRig.CreateSockets(_animator);
                _animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.Rebind();
            }

            public void Dispose()
            {
                Object.DestroyImmediate(_root);
            }

            public void SampleTrace(WeaponDefinition weapon, AttackDefinition attack, string state, out List<Vector3> traceBase, out List<Vector3> traceTip)
            {
                int samples = Mathf.CeilToInt(attack.Duration * BattleAnimationBuilder.FrameRate);
                Transform socket = _sockets[(int)(attack.IsOffHand || weapon.IsLeftHanded ? WeaponSocket.LeftHand : WeaponSocket.RightHand)];

                traceBase = new List<Vector3>(samples + 1);
                traceTip = new List<Vector3>(samples + 1);
                Vector3[] strike = new Vector3[samples + 1];
                Quaternion[] rotations = new Quaternion[samples + 1];

                for (int i = 0; i <= samples; i++)
                {
                    float time = Mathf.Min(i / BattleAnimationBuilder.FrameRate, attack.Duration);

                    if (weapon.IsWholeBody)
                        SkeletonClipBuilder.Pose(_animator, _sockets, weapon, Array.IndexOf(weapon.Attacks, attack), time);
                    else
                        Play(state, time / attack.Duration);

                    // An off-hand swing plays flipped, its socket curves follow it the way the fighter mirrors them.
                    if (attack.IsOffHand)
                        SocketMirror.Apply(_sockets);

                    traceBase.Add(socket.TransformPoint(0f, 0f, weapon.BaseOf(attack.IsBack)));
                    traceTip.Add(socket.TransformPoint(0f, 0f, weapon.TipOf(attack.IsBack)));
                    strike[i] = socket.TransformPoint(0f, 0f, weapon.StrikeOf(attack));
                    rotations[i] = socket.rotation;
                }

                if (weapon.IsWholeBody)
                    return;

                CheckSwing(state, attack, BattleAnimationLibrary.IsCut(weapon, attack) && !weapon.IsUnarmed && !weapon.IsRound, !weapon.IsHeldAcross, strike,
                    rotations, weapon.IsEdgeBack ? Vector3.down : Vector3.up);
            }

            /// The weapon must not spin about its own axis between two frames, and while a cut is active and under way its
            /// leading edge must face where the strike point travels.
            private static void CheckSwing(string state, AttackDefinition attack, bool isCut, bool isRollChecked, Vector3[] strike, Quaternion[] rotations, Vector3 edge)
            {
                const float maxRoll = 25f;
                const float maxLean = 15f;
                const float underWay = 0.4f;
                float roll = 0f;
                float lean = 0f;
                float fastest = 0f;

                for (int i = 1; i < strike.Length - 1; i++)
                    fastest = Mathf.Max(fastest, IsActive(attack, i) ? (strike[i + 1] - strike[i - 1]).magnitude : 0f);

                for (int i = 1; i < strike.Length - 1; i++)
                {
                    Vector3 blade = rotations[i] * Vector3.forward;
                    (rotations[i + 1] * Quaternion.Inverse(rotations[i])).ToAngleAxis(out float angle, out Vector3 axis);
                    roll = Mathf.Max(roll, Mathf.Abs(Mathf.DeltaAngle(0f, angle) * Vector3.Dot(axis, blade)));

                    Vector3 travel = strike[i + 1] - strike[i - 1];
                    Vector3 across = Vector3.ProjectOnPlane(travel, blade);

                    if (isCut && IsActive(attack, i) && travel.magnitude > fastest * underWay && across.magnitude > travel.magnitude * 0.5f)
                        lean = Mathf.Max(lean, Vector3.Angle(rotations[i] * edge, across));
                }

                if (isRollChecked && roll > maxRoll)
                    Debug.LogError($"[{nameof(BattleContentBuilder)}] {state}: the weapon spins {roll:0} degrees about its axis within a frame");

                if (lean > maxLean)
                    Debug.LogError($"[{nameof(BattleContentBuilder)}] {state}: the edge is {lean:0} degrees off the path of the cut");
            }

            private static bool IsActive(AttackDefinition attack, int sample)
            {
                float time = sample / BattleAnimationBuilder.FrameRate;

                return time >= attack.Windup && time <= attack.Windup + attack.Active;
            }

            /// The muzzle (right hand socket space) where the idle clip holds it, in the body's bind space; zero stays zero (the eye).
            public Vector3 SampleMuzzle(WeaponDefinition weapon)
            {
                if (weapon.Muzzle == Vector3.zero)
                    return Vector3.zero;

                Play(weapon.Prefix + FighterAnimComponent.IdleSuffix, 0f);

                return _sockets[(int)WeaponSocket.RightHand].TransformPoint(weapon.Muzzle);
            }

            /// The head of a caster's weapon where its cast release clip has it as the spell leaves, in the body's bind space; zero = no such clip.
            public Vector3 SampleCastMuzzle(WeaponDefinition weapon)
            {
                if (weapon.CastEmit <= 0f)
                    return Vector3.zero;

                Play(weapon.Prefix + FighterAnimComponent.CastReleaseFirstPersonState, weapon.CastEmit / weapon.CastReleaseVia[^1].Time);

                return _sockets[(int)(weapon.IsLeftHanded ? WeaponSocket.LeftHand : WeaponSocket.RightHand)].TransformPoint(0f, 0f, weapon.CastTip);
            }

            private void Play(string state, float normalizedTime)
            {
                _animator.SetFloat(FighterAnimComponent.ActionSpeedParam, 1f);
                _animator.Play(state, 1, Mathf.Clamp(normalizedTime, 0f, 0.999f));
                _animator.Update(0f);
            }
        }
    }
}
