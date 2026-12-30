using System;
using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    internal static class BattleAnimationBuilder
    {
        public const float FrameRate = 60f;

        public const int BodyMuscleCount = 55;
        private const float FingerCurl = -0.8f;
        private const float FingerOpen = 0.4f;
        private const float MaxStrideScale = 2f;
        private const float SprintSpeed = 1.44f;
        /// Ground speed the Mixamo run is authored at: what its planted foot travels back under the hips, in m/s.
        private const float RunPace = 2.3f;
        /// Its own seat: how far below the standing height its hips ride on average.
        private const float RunDrop = 0.06f;
        private const float BandageCycle = 0.9f;
        private const float IdleDrop = FighterAnimComponent.IdleDrop;
        private const float IdleTime = 2.5f;
        private const float FootworkStride = 0.5f;
        private const float FootworkBob = 0.25f;
        /// A cut whose grip ends less than this far to the side of where it was raised comes down from above.
        private const float OverheadSide = 0.3f;
        private const float LibraryFrame = 1f / 30f;
        private const string UpperLayerName = "Upper";
        private const string HitLayerName = "Hit";

        private static readonly string[] s_rootCurves = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
        /// Weapon socket poses (model space, per frame and socket) the solve held for every clip recorded with hands, for BakeSockets.
        private static readonly Dictionary<AnimationClip, Pose[,]> s_held = new();
        /// The right and the left hand (model space, per frame) as the recorded muscles put them, for BakeSockets.
        private static readonly Dictionary<AnimationClip, Pose[,]> s_hands = new();
        private static readonly int[] s_armMuscles = Enumerable.Range(0, BodyMuscleCount)
            .Where(i => HumanTrait.MuscleName[i].Contains(" Arm ") || HumanTrait.MuscleName[i].Contains(" Forearm ") || HumanTrait.MuscleName[i].Contains(" Hand "))
            .ToArray();

        private static readonly string[] s_firstPersonStates =
        {
            FighterAnimComponent.CastFirstPersonState, FighterAnimComponent.CastReleaseFirstPersonState, FighterAnimComponent.UseFirstPersonState,
            FighterAnimComponent.HoldState, FighterAnimComponent.HoldTorchState, FighterAnimComponent.HoldDrawState, FighterAnimComponent.HoldTorchDrawState, FighterAnimComponent.BandageFirstPersonState, FighterAnimComponent.InteractFirstPersonState,
            FighterAnimComponent.InjectFirstPersonState, FighterAnimComponent.InjectReleaseState, FighterAnimComponent.AbilityFirstPersonState, FighterAnimComponent.TorchAimState, FighterAnimComponent.TorchThrowState,
            FighterAnimComponent.ThrowAimState, FighterAnimComponent.ThrowReleaseState
        };

        private static readonly string[] s_socketCurves =
        {
            "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w"
        };

        // Curves of the arm a shield is carried on: its muscles, and its fingers as clips name them.
        private static readonly string[] s_shieldArm = { "Left Shoulder", "Left Arm", "Left Forearm", "Left Hand", "LeftHand." };

        [MenuItem("Tools/Game/Battle/Build Animations")]
        public static void Build()
        {
            Build(Game.Scripts.Editor.Dungeon.DungeonWeaponLibrary.CreateAll());
        }

        /// Only the generated first-person busy states, onto the controller as it is: seconds instead of the minutes of a
        /// full build while one of them is being authored. Hand edits of these clips are not re-applied.
        [MenuItem("Tools/Game/Battle/Rebuild First Person Actions")]
        public static void RebuildFirstPerson()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            AnimatorStateMachine upper = controller.layers[1].stateMachine;

            foreach (ChildAnimatorState child in upper.states.Where(child => s_firstPersonStates.Contains(child.state.name) || IsWeaponCast(child.state.name)).ToArray())
                upper.RemoveState(child.state);

            using BattlePoseRig rig = new BattlePoseRig();
            s_held.Clear();
            BuildFirstPerson(rig, upper);
            BuildPickUp(rig, controller);
            BuildArms(controller);

            WeaponDefinition[] weapons = Game.Scripts.Editor.Dungeon.DungeonWeaponLibrary.CreateAll();

            foreach (WeaponDefinition weapon in weapons)
                BuildCast(rig, upper, weapon);
            BakeSockets(controller);
            BakeLeftHanded(controller, weapons, true);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ReloadUsers();
        }

        public static void Build(WeaponDefinition[] weapons)
        {
            BattleEditorUtility.EnsureFolder(BattleEditorUtility.AnimationsFolder);
            BattleCharacterBuilder.Build();
            weapons = weapons.Where(weapon => !weapon.IsWholeBody).ToArray();

            using BattlePoseRig rig = new BattlePoseRig();

            AnimatorController controller = CreateController();
            BuildLocomotion(rig, controller, weapons);
            AnimatorStateMachine upper = controller.layers[1].stateMachine;

            System.Collections.Generic.HashSet<string> built = new();

            foreach (WeaponDefinition weapon in weapons)
            {
                if (built.Add(weapon.Prefix))
                    BuildWeapon(rig, upper, controller.layers[0].stateMachine, weapon);
            }

            BuildActions(upper);
            rig.SetPalm(0f, 0f);
            BuildFirstPerson(rig, upper);
            BuildPickUp(rig, controller);
            BuildArms(controller);
            BuildHitReactions(controller.layers[2].stateMachine);
            BakeSockets(controller);
            BakeLeftHanded(controller, weapons, false);
            BakeEdits();
            // Authored outside the pose library: written last, on the idle's finished grip (the content build samples its traces).
            ArmingSwordAttacks.Bake(false);
            MorningStarAttacks.Bake();
            ZweihanderMotions.Bake();
            ClubMotions.Bake();
            FlangedMaceMotions.Bake();
            StaffAttacks.Bake();
            MisericordeAttacks.Bake();
            PoniardAttacks.Bake();
            WarMaulMotions.Bake();
            SpearMotions.Bake();
            PitchforkMotions.Bake();
            QuarterstaffMotions.Bake();
            FalchionMotions.Bake();
            HalberdMotions.Bake();
            BakeShieldSwings(weapons);
            // Weapons captured whole-body from the footage (Docs/Tasks/WeaponAnimations/<weapon>/weapon.json "game"): their swings,
            // footwork and deflect, the shield pairs' too, over whatever was made of them above.
            FootageMocap.BakeAll(weapons);
            // Over all of them: how the shield is carried through the pairs' swings.
            Debug.Log($"[{nameof(FootageMocap)}] {FootageMocap.BakeShields(weapons)}");
            StoreMarkers(weapons);
            Dungeon.SkeletonClipBuilder.Build();

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ReloadUsers();
            Debug.Log($"[{nameof(BattleAnimationBuilder)}] Animations built in {BattleEditorUtility.AnimationsFolder}");
        }

        /// A loaded prefab goes on pointing at the controller that was deleted. Those no builder saves anew are loaded again.
        private static void ReloadUsers()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (Array.IndexOf(AssetDatabase.GetDependencies(path, false), BattleEditorUtility.ControllerPath) >= 0)
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        /// The clips of left-handed weapons (named from the prefix) turn into their mirror images; only the casts when only
        /// those were recorded anew, or the rest would flip back.
        private static void BakeLeftHanded(AnimatorController controller, IEnumerable<WeaponDefinition> weapons, bool isCastOnly)
        {
            string[] prefixes = weapons.Where(weapon => weapon.IsLeftHanded).Select(weapon => weapon.Prefix).ToArray();

            if (prefixes.Length == 0)
                return;

            GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            Animator animator = model.GetComponent<Animator>();
            string[] sockets = BattlePoseRig.CreateSockets(animator).Select(socket => AnimationUtility.CalculateTransformPath(socket, animator.transform)).ToArray();
            UnityEngine.Object.DestroyImmediate(model);

            foreach (AnimationClip clip in controller.animationClips.Distinct().Where(clip => prefixes.Any(clip.name.StartsWith) && (!isCastOnly || IsWeaponCast(clip.name)) &&
                         AssetDatabase.GetAssetPath(clip).StartsWith(BattleEditorUtility.AnimationsFolder)))
                ClipMirror.Apply(clip, sockets);
        }

        /// The frames of every swing's keys, marked on the animation editor's timeline: the poses to set by hand are there.
        public static void StoreMarkers(WeaponDefinition[] weapons)
        {
            AnimationEditConfig edits = AssetDatabase.LoadAssetAtPath<AnimationEditConfig>(AnimationEditBaker.ConfigPath);
            HashSet<string> stored = new();

            if (edits == null)
                return;

            foreach (WeaponDefinition weapon in weapons.Where(weapon => stored.Add(weapon.Prefix)))
            {
                AttackDefinition[] attacks = weapon.Riposte == null ? weapon.Attacks : weapon.Attacks.Append(weapon.Riposte).ToArray();

                for (int i = 0; i < attacks.Length; i++)
                {
                    string name = weapon.Prefix + (i < weapon.Attacks.Length ? FighterAnimComponent.AttackSuffix + i : FighterAnimComponent.RiposteSuffix);
                    AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{name}.anim");
                    int last = Mathf.RoundToInt(attacks[i].Duration * FrameRate);

                    if (clip != null)
                        edits.SetMarkers(clip, BattleAnimationLibrary.AttackKeys(weapon, attacks[i])
                            .Select(key => Mathf.Clamp(Mathf.RoundToInt(key.Time * FrameRate), 0, last)).Distinct().ToList());
                }
            }

            EditorUtility.SetDirty(edits);
            AssetDatabase.SaveAssets();
        }

        /// Hand edits made in the animation test scene go back onto the freshly generated clips.
        private static void BakeEdits(Func<AnimationClip, bool> filter = null)
        {
            AnimationEditConfig edits = AssetDatabase.LoadAssetAtPath<AnimationEditConfig>(AnimationEditBaker.ConfigPath);

            if (edits == null || edits.Clips.Count == 0)
                return;

            GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            Animator animator = model.GetComponent<Animator>();
            BattlePoseRig.CreateSockets(animator);
            AnimationEditBaker.BakeAll(edits, animator, filter);
            UnityEngine.Object.DestroyImmediate(model);
        }

        /// A weapon swung beside a shield is the weapon's own finished swing, hand edits and all: the pair's clip takes it
        /// whole and keeps only its shield arm. A hand edit of the pair's clip goes on top of that. The riposte stays the
        /// pair's own: it starts from the shield's block, not from the weapon's guard.
        public static void BakeShieldSwings(WeaponDefinition[] weapons)
        {
            AnimationEditConfig edits = AssetDatabase.LoadAssetAtPath<AnimationEditConfig>(AnimationEditBaker.ConfigPath);
            GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            Animator animator = model.GetComponent<Animator>();
            Transform shoulder = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            HashSet<string> shieldPaths = new(BattlePoseRig.CreateSockets(animator).Where(socket => socket.IsChildOf(shoulder))
                .Select(socket => AnimationUtility.CalculateTransformPath(socket, animator.transform)));

            foreach ((string weapon, Func<WeaponDefinition> _, string[] withShield) in Game.Scripts.Editor.Dungeon.DungeonWeaponLibrary.ShieldPairs)
            {
                foreach (WeaponDefinition pair in weapons.Where(definition => withShield.Contains(definition.Prefix)))
                {
                    for (int i = 0; i < pair.Attacks.Length; i++)
                    {
                        string suffix = FighterAnimComponent.AttackSuffix + i;
                        AnimationClip swing = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{weapon}{suffix}.anim");
                        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{pair.Prefix}{suffix}.anim");

                        if (swing == null || clip == null)
                            continue;

                        ClipEdit edit = edits != null ? edits.Find(clip) : null;
                        CarryShield(swing, edit != null ? edit.Source : clip, shieldPaths);

                        if (edit != null)
                            AnimationEditBaker.Bake(edit, animator);
                    }
                }
            }

            UnityEngine.Object.DestroyImmediate(model);
            AssetDatabase.SaveAssets();
        }

        /// 'clip' becomes 'swing' with the shield arm it had: the left arm's muscles and the sockets on it.
        internal static void CarryShield(AnimationClip swing, AnimationClip clip, HashSet<string> shieldPaths)
        {
            bool IsShieldArm(EditorCurveBinding binding) => binding.type == typeof(Animator) ? s_shieldArm.Any(binding.propertyName.StartsWith) : shieldPaths.Contains(binding.path);

            EditorCurveBinding[] taken = AnimationUtility.GetCurveBindings(swing).Where(binding => !IsShieldArm(binding)).ToArray();
            // In the clip's own order: a pair whose weapon swings as generated stays as it was, curve for curve.
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip).Where(binding => IsShieldArm(binding) || taken.Contains(binding)).Union(taken).ToArray();
            AnimationCurve[] curves = Array.ConvertAll(bindings, binding => AnimationUtility.GetEditorCurve(IsShieldArm(binding) ? clip : swing, binding));

            clip.ClearCurves();
            clip.frameRate = swing.frameRate;
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(swing));
            EditorUtility.SetDirty(clip);
        }

        private static AnimatorController CreateController()
        {
            AssetDatabase.DeleteAsset(BattleEditorUtility.ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(BattleEditorUtility.ControllerPath);

            controller.AddParameter(FighterAnimComponent.MoveXParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(FighterAnimComponent.MoveYParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(FighterAnimComponent.CrouchParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(FighterAnimComponent.MirrorParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter
                { name = FighterAnimComponent.FlipParam, type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter(FighterAnimComponent.ActionSpeedParam, AnimatorControllerParameterType.Float);
            controller.AddLayer(UpperLayerName);
            controller.AddLayer(HitLayerName);

            AnimatorControllerLayer[] layers = controller.layers;
            layers[1].defaultWeight = 1f;
            layers[1].avatarMask = CreateMask("UpperBody", AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm,
                AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers);
            layers[2].defaultWeight = 0f;
            layers[2].avatarMask = CreateMask("Torso", AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head);
            controller.layers = layers;

            return controller;
        }

        private static AvatarMask CreateMask(string name, params AvatarMaskBodyPart[] parts)
        {
            string path = $"{BattleEditorUtility.AnimationsFolder}/{name}.mask";
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);

            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, path);
            }

            for (AvatarMaskBodyPart part = 0; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, Array.IndexOf(parts, part) >= 0);

            EditorUtility.SetDirty(mask);

            return mask;
        }

        /// Legs follow the animation library where it has a matching clip; strafes stay procedural, backpedal is the forward clip reversed.
        private static void BuildLocomotion(BattlePoseRig rig, AnimatorController controller, WeaponDefinition[] weapons)
        {
            const float crouch = BattleAnimationLibrary.CrouchDrop;

            MovementConfig movement = BattleEditorUtility.LoadOrCreate<MovementConfig>($"{BattleEditorUtility.ConfigsFolder}/Movement.asset");
            float runSpeed = movement.RunSpeed;
            float walkSpeed = runSpeed * movement.WalkMultiplier;
            float crouchSpeed = walkSpeed * movement.CrouchMultiplier;
            float backpedal = movement.BackpedalMultiplier;

            AnimationClip idle = Record(rig, "Idle", IdleTime, true, _ => BattleAnimationLibrary.Stand(IdleDrop));
            AnimationClip walkForward = RecordLegs(rig, "WalkForward", "Walk_Loop", 0.08f, walkSpeed);
            AnimationClip walkBack = RecordLegs(rig, "WalkBack", "Walk_Loop", 0.08f, -walkSpeed * backpedal);
            AnimationClip walkLeft = RecordWalk(rig, "WalkLeft", 0.4f, Vector2.left, 0.34f, 0.1f, 0.06f);
            AnimationClip walkRight = RecordWalk(rig, "WalkRight", 0.4f, Vector2.right, 0.34f, 0.1f, 0.06f);
            AnimationClip run = RecordLegs(rig, "Run", BattleCharacterBuilder.RunClip, RunDrop, runSpeed, 8f, pace: RunPace);
            AnimationClip sprint = RecordLegs(rig, "Sprint", "Sprint_Loop", 0.1f, runSpeed * SprintSpeed, 8f);
            AnimationClip crouchIdle = RecordLegs(rig, "CrouchIdle", "Crouch_Idle_Loop", crouch);
            AnimationClip crouchForward = RecordLegs(rig, "CrouchForward", "Crouch_Fwd_Loop", crouch, crouchSpeed);
            AnimationClip crouchBack = RecordLegs(rig, "CrouchBack", "Crouch_Fwd_Loop", crouch, -crouchSpeed * backpedal);
            AnimationClip crouchLeft = RecordWalk(rig, "CrouchLeft", 0.44f, Vector2.left, 0.26f, 0.08f, crouch);
            AnimationClip crouchRight = RecordWalk(rig, "CrouchRight", 0.44f, Vector2.right, 0.26f, 0.08f, crouch);
            // Starts as the crouched idle, edited apart from it: the legs tucked in a crouch jump.
            AnimationClip airTuck = RecordLegs(rig, "AirTuck", "Crouch_Idle_Loop", crouch);
            (AnimationClip jump, AnimationClip air, AnimationClip land) = RecordJump(rig);
            AnimationClip rest = Record(rig, "Rest", 1f, true, _ => BattleAnimationLibrary.Sit(crouch * FighterMoveComponent.SitCrouch));

            AnimatorState locomotion = controller.CreateBlendTreeInController(FighterAnimComponent.LocomotionState, out BlendTree root, 0);
            root.blendType = BlendTreeType.Simple1D;
            root.blendParameter = FighterAnimComponent.CrouchParam;
            root.useAutomaticThresholds = false;

            BlendTree stand = CreateMoveTree(root, "Stand", 0f);
            stand.AddChild(AddStances(rig, controller, idle, weapons), Vector2.zero);
            stand.AddChild(walkForward, new Vector2(0f, 1f));
            stand.AddChild(walkBack, new Vector2(0f, -0.7f));
            stand.AddChild(walkLeft, new Vector2(-0.85f, 0f));
            stand.AddChild(walkRight, new Vector2(0.85f, 0f));
            stand.AddChild(run, new Vector2(0f, 2.5f));
            stand.AddChild(sprint, new Vector2(0f, 2.5f * SprintSpeed));

            BlendTree crouched = CreateMoveTree(root, "Crouch", 1f);
            crouched.AddChild(crouchIdle, Vector2.zero);
            crouched.AddChild(crouchForward, new Vector2(0f, 0.53f));
            crouched.AddChild(crouchBack, new Vector2(0f, -0.37f));
            crouched.AddChild(crouchLeft, new Vector2(-0.45f, 0f));
            crouched.AddChild(crouchRight, new Vector2(0.45f, 0f));

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            stateMachine.defaultState = locomotion;
            AddTuckedState(controller, FighterAnimComponent.AirState, air, airTuck);
            AddTuckedState(controller, FighterAnimComponent.JumpState, jump, airTuck);
            AddTuckedState(controller, FighterAnimComponent.LandState, land, airTuck);
            stateMachine.AddState(FighterAnimComponent.RestState).motion = rest;
            stateMachine.AddState(FighterAnimComponent.DeathState).motion = BattleEditorUtility.LoadLibraryClip("Death01");
        }

        /// The standing idle under the stances of the weapons that have their own. Each stance is a blend over everything
        /// before it, driven by a parameter of its own, so any two of them fade straight into each other.
        private static Motion AddStances(BattlePoseRig rig, AnimatorController controller, AnimationClip idle, WeaponDefinition[] weapons)
        {
            Motion motion = idle;

            foreach (WeaponDefinition weapon in weapons.Where(weapon => weapon.Stance.HasValue).GroupBy(weapon => weapon.Prefix).Select(group => group.First()))
            {
                string name = weapon.Prefix + FighterAnimComponent.StanceSuffix;
                BodyPose stance = weapon.Stance.Value;
                BlendTree tree = new BlendTree
                {
                    name = name, blendType = BlendTreeType.Simple1D, blendParameter = name, useAutomaticThresholds = false,
                    hideFlags = HideFlags.HideInHierarchy
                };

                controller.AddParameter(name, AnimatorControllerParameterType.Float);
                AssetDatabase.AddObjectToAsset(tree, controller);
                tree.AddChild(motion, 0f);
                tree.AddChild(Record(rig, name, idle.length, true, _ => stance), 1f);
                motion = tree;
            }

            return motion;
        }

        /// The legs are tucked up a little by the top of the jump, come down under the body on the way to the ground (and hang there
        /// through a longer fall), and give softly on landing.
        private static (AnimationClip jump, AnimationClip air, AnimationClip land) RecordJump(BattlePoseRig rig)
        {
            const float hang = 0.15f, dip = 0.08f;
            BodyPose Legs(float tuck, float drop = 0f) => BattleAnimationLibrary.Tuck(tuck, IdleDrop + drop);

            return (Record(rig, FighterAnimComponent.JumpState, 0.35f, false, time => Legs(Mathf.SmoothStep(0f, 1f, time / 0.3f))),
                Record(rig, FighterAnimComponent.AirState, 0.4f, false, time => Legs(Mathf.SmoothStep(1f, hang, (time - 0.05f) / 0.3f))),
                Record(rig, FighterAnimComponent.LandState, FighterAnimComponent.LandTime, false, time => Legs(Mathf.SmoothStep(hang, 0f, time / 0.08f),
                    dip * (time < 0.1f ? Mathf.SmoothStep(0f, 1f, time / 0.1f) : Mathf.SmoothStep(1f, 0f, (time - 0.1f) / 0.25f)))));
        }

        /// Only the jump, onto the clips as they are.
        public static void RebuildJump()
        {
            using BattlePoseRig rig = new BattlePoseRig();
            RecordJump(rig);
            AssetDatabase.SaveAssets();
        }

        /// Only the blocks of these weapons (raise, hit, lowering), onto the controller as it is: seconds instead of a full build.
        /// Weapons with a block from the pose library only (no SwordFootage block, not left-handed); hand edits are not re-applied.
        public static void RebuildBlocks(params string[] prefixes)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            AnimatorStateMachine upper = controller.layers[1].stateMachine;
            using BattlePoseRig rig = new BattlePoseRig();
            s_held.Clear();
            s_hands.Clear();

            foreach (WeaponDefinition weapon in Game.Scripts.Editor.Dungeon.DungeonWeaponLibrary.CreateAll().Where(weapon => prefixes.Contains(weapon.Prefix)))
            {
                string[] names = { weapon.Prefix + FighterAnimComponent.BlockSuffix, weapon.Prefix + FighterAnimComponent.BlockImpactSuffix, weapon.Prefix + FighterAnimComponent.BlockLowerSuffix };

                foreach (ChildAnimatorState child in upper.states.Where(child => names.Contains(child.state.name)).ToArray())
                    upper.RemoveState(child.state);

                Settle(rig, weapon);
                BuildBlock(rig, upper, weapon);
            }

            BakeSockets(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ReloadUsers();
        }

        /// These weapons whole from the pose library, hand edits on top, onto the controller as it is. What is written outside the library
        /// comes after this, as in Build: the keyed or captured swings, then the shield pairs (SwordFootage.BakeShieldSwings, FootageMocap.BakeShields).
        public static void RebuildWeapons(WeaponDefinition[] weapons, params string[] prefixes)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            AnimatorStateMachine upper = controller.layers[1].stateMachine, legs = controller.layers[0].stateMachine;
            bool IsOurs(string name) => prefixes.Any(prefix => name.StartsWith(prefix + "_"));
            using BattlePoseRig rig = new BattlePoseRig();
            s_held.Clear();
            s_hands.Clear();

            foreach (AnimatorStateMachine layer in new[] { upper, legs })
            {
                foreach (ChildAnimatorState child in layer.states.Where(child => IsOurs(child.state.name)).ToArray())
                    layer.RemoveState(child.state);
            }

            foreach (WeaponDefinition weapon in weapons.Where(weapon => prefixes.Contains(weapon.Prefix)))
                BuildWeapon(rig, upper, legs, weapon);

            BakeSockets(controller);
            BakeEdits(clip => IsOurs(clip.name));
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ReloadUsers();
        }

        /// Only how these weapons are held and taken out, onto the controller as it is: seconds instead of a full build. A weapon with a
        /// shield gets its rest and its block too; a weapon alone keeps those (they may come from its own motions or hand edits). The
        /// swings start from the rest: FootageMocap.Bake after this. Hand edits are not re-applied.
        public static void RebuildHeld(WeaponDefinition[] weapons, params string[] prefixes)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            AnimatorStateMachine upper = controller.layers[1].stateMachine;
            string[] pairs = Game.Scripts.Editor.Dungeon.DungeonWeaponLibrary.ShieldPairs.SelectMany(pair => pair.withShield).ToArray();
            string[] held = { FighterAnimComponent.IdleSuffix, FighterAnimComponent.BlockSuffix, FighterAnimComponent.BlockImpactSuffix, FighterAnimComponent.BlockLowerSuffix };
            string[] taken = { FighterAnimComponent.EquipSuffix, FighterAnimComponent.UnequipSuffix };
            using BattlePoseRig rig = new BattlePoseRig();
            s_held.Clear();
            s_hands.Clear();

            foreach (WeaponDefinition weapon in weapons.Where(weapon => prefixes.Contains(weapon.Prefix)))
            {
                bool isPair = pairs.Contains(weapon.Prefix);
                string[] names = (isPair ? taken.Concat(held) : taken).Select(suffix => weapon.Prefix + suffix).ToArray();

                foreach (ChildAnimatorState child in upper.states.Where(child => names.Contains(child.state.name)).ToArray())
                    upper.RemoveState(child.state);

                Settle(rig, weapon);

                if (isPair)
                {
                    BuildIdle(rig, upper, weapon);
                    BuildBlock(rig, upper, weapon);
                }

                BuildCast(rig, upper, weapon);
            }

            BakeSockets(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ReloadUsers();
        }

        /// Only the rests of these weapons from the pose library, onto the controller as it is. Hand edits are not re-applied.
        public static void RebuildIdles(params string[] prefixes)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            AnimatorStateMachine upper = controller.layers[1].stateMachine;
            using BattlePoseRig rig = new BattlePoseRig();
            s_held.Clear();
            s_hands.Clear();

            foreach (WeaponDefinition weapon in Game.Scripts.Editor.Dungeon.DungeonWeaponLibrary.CreateAll().Where(weapon => prefixes.Contains(weapon.Prefix)))
            {
                foreach (ChildAnimatorState child in upper.states.Where(child => child.state.name == weapon.Prefix + FighterAnimComponent.IdleSuffix).ToArray())
                    upper.RemoveState(child.state);

                Settle(rig, weapon);
                BuildIdle(rig, upper, weapon);
            }

            BakeSockets(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ReloadUsers();
        }

        /// A crouch in the air lifts the feet (FighterMoveComponent), not the held hips: the legs blend into the crouched pose.
        private static void AddTuckedState(AnimatorController controller, string name, Motion motion, Motion tucked)
        {
            controller.CreateBlendTreeInController(name, out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = FighterAnimComponent.CrouchParam;
            tree.useAutomaticThresholds = false;
            tree.AddChild(motion, 0f);
            tree.AddChild(tucked, 1f);
        }

        /// Puts the legs of a library clip on the simulation body. The feet keep their place relative to the hips, while the
        /// hips stay where the combat model has them (only the vertical bob is taken over): the upper body, the hitboxes and
        /// the weapon traces are the same whatever the legs do. A non-zero speed retimes the cycle so the stride covers that
        /// ground speed (negative = played backwards). The bob is measured from the average height of the hips, or from
        /// their height at the anchor moment (a share of the clip) for clips that start or end standing. A take whose feet
        /// leave the ground covers more than they swing: it gives the pace it was authored at instead.
        private static AnimationClip RecordLegs(BattlePoseRig rig, string name, string library, float drop, float speed = 0f, float lean = 0f,
            float anchor = -1f, float pace = 0f)
        {
            const int samples = 24;
            AnimationClip source = BattleEditorUtility.LoadLibraryClip(library);
            float height = 0f;
            float min = float.MaxValue;
            float max = float.MinValue;

            for (int i = 0; i < samples; i++)
            {
                BodyPose pose = rig.SampleLegs(source, source.length * i / samples);
                height += pose.Hips.y / samples;
                min = Mathf.Min(min, pose.LeftFoot.z);
                max = Mathf.Max(max, pose.LeftFoot.z);
            }

            if (anchor >= 0f)
                height = rig.SampleLegs(source, source.length * anchor).Hips.y;

            // Two steps per loop: the cycle is as long as its stride needs at the given speed.
            float stride = pace > 0f ? pace * source.length : (max - min) * 2f;
            float duration = speed == 0f ? source.length : Mathf.Clamp(stride / Mathf.Abs(speed), source.length / MaxStrideScale, source.length);

            return Record(rig, name, duration, source.isLooping, time =>
            {
                float phase = time / duration;
                BodyPose pose = rig.SampleLegs(source, source.length * (speed < 0f ? 1f - phase : phase));
                pose.Hips = new Vector3(0f, pose.Hips.y - height - drop, 0f);
                pose.HipsEuler = new Vector3(lean, 0f, 0f);

                return pose;
            });
        }

        /// The feet under the swing of a fighter who stands still, from the strike of the library that goes the same way.
        /// Its stride is retimed to land at the peak and shortened to what the legs reach from hips that stay where the
        /// combat model has them; of its crouch only a share is taken over.
        private static AnimationClip RecordAttackLegs(BattlePoseRig rig, string name, WeaponDefinition weapon, AttackDefinition attack, int index)
        {
            const int samples = 24;
            (string strike, string recovery, float blow) = Footwork(weapon, attack, index);
            AnimationClip first = BattleEditorUtility.LoadLibraryClip(strike);
            AnimationClip second = recovery == null ? first : BattleEditorUtility.LoadLibraryClip(recovery);
            float length = recovery == null ? first.length : first.length + second.length;
            float peak = BattleAnimationLibrary.PeakTime(attack);
            float height = float.MinValue;

            BodyPose Legs(float time) => recovery == null || time < first.length ? rig.SampleLegs(first, time) : rig.SampleLegs(second, time - first.length);

            for (int i = 0; i <= samples; i++)
                height = Mathf.Max(height, Legs(length * i / samples).Hips.y);

            return Record(rig, name, attack.Duration, false, time =>
            {
                BodyPose pose = Legs(time < peak ? blow * time / peak : Mathf.Lerp(blow, length, (time - peak) / (attack.Duration - peak)));
                pose.Hips = new Vector3(0f, (pose.Hips.y - height) * FootworkBob - IdleDrop, 0f);
                pose.LeftFoot *= FootworkStride;
                pose.RightFoot *= FootworkStride;

                return pose;
            });
        }

        /// The strike of the library whose feet go with an attack, the take it recovers with when that is a clip of its
        /// own, and the moment its feet are set for the blow.
        private static (string strike, string recovery, float blow) Footwork(WeaponDefinition weapon, AttackDefinition attack, int index)
        {
            float side = attack.WindupPose.Main.Position.x - attack.EndPose.Main.Position.x;

            if (weapon.IsUnarmed)
                return index % 2 == 0 ? ("Punch_Jab", null, 5f * LibraryFrame) : ("Punch_Cross", null, 7f * LibraryFrame);

            if (!BattleAnimationLibrary.IsCut(weapon, attack))
                return ("Melee_Hook", "Melee_Hook_Rec", 8f * LibraryFrame);

            if (Mathf.Abs(side) < OverheadSide)
                return ("Sword_Attack", null, 14f * LibraryFrame);

            return side > 0f ? ("Sword_Regular_A", "Sword_Regular_A_Rec", 8f * LibraryFrame) : ("Sword_Regular_B", "Sword_Regular_B_Rec", 8f * LibraryFrame);
        }

        /// Busy actions come from the library as is: levers with the off hand, throws with the main hand. Casting, drinking and
        /// bandaging play the generated in-view poses for everyone (FighterAnimComponent); their library states are only
        /// kept for the animation test scene.
        private static void BuildActions(AnimatorStateMachine stateMachine)
        {
            AnimatorState cast = AddState(stateMachine, FighterAnimComponent.CastState, BattleEditorUtility.LoadLibraryClip("Spell_Simple_Enter"));
            AnimatorState castLoop = AddState(stateMachine, FighterAnimComponent.CastState + "Loop", BattleEditorUtility.LoadLibraryClip("Spell_Simple_Idle_Loop"));
            AnimatorStateTransition transition = cast.AddTransition(castLoop);
            transition.hasExitTime = true;
            transition.exitTime = 0.9f;
            transition.duration = 0.1f;

            AddState(stateMachine, FighterAnimComponent.CastReleaseState, BattleEditorUtility.LoadLibraryClip("Spell_Simple_Shoot"));
            AddState(stateMachine, FighterAnimComponent.BandageState, BattleEditorUtility.LoadLibraryClip("Bandage_Loop"));
            AddState(stateMachine, FighterAnimComponent.InteractState, BattleEditorUtility.LoadLibraryClip("Interact_Loop"));
            AddState(stateMachine, FighterAnimComponent.OpenState, BattleEditorUtility.LoadLibraryClip("Chest_Open"));
            AddState(stateMachine, FighterAnimComponent.ThrowState, BattleEditorUtility.LoadLibraryClip("Throw"));
            AddState(stateMachine, FighterAnimComponent.PickUpState, BattleEditorUtility.LoadLibraryClip("PickUp_Table"));

            // The belt item sits in the right hand while the library drinks with the left: the state is flipped for good.
            // Mirroring a looped clip starts it half a cycle later, which the offset takes back.
            AnimatorState use = AddState(stateMachine, FighterAnimComponent.UseState, BattleEditorUtility.LoadLibraryClip("Consume_Loop"));
            Flip(use);
            use.cycleOffset = 0.5f;
        }

        /// The reactions leave what they do not animate to the layers below: written defaults would pull the weapon sockets back
        /// to rest for as long as a reaction plays.
        private static void BuildHitReactions(AnimatorStateMachine stateMachine)
        {
            AddReaction(stateMachine, FighterAnimComponent.HitChestState, "Hit_Chest");
            AddReaction(stateMachine, FighterAnimComponent.HitHeadState, "Hit_Head");
            AddReaction(stateMachine, FighterAnimComponent.HitStaggerState, "Idle_Shield_Break");
        }

        private static void AddReaction(AnimatorStateMachine stateMachine, string name, string library)
        {
            AnimatorState state = stateMachine.AddState(name);
            state.motion = BattleEditorUtility.LoadLibraryClip(library);
            state.writeDefaultValues = false;
        }

        private static BlendTree CreateMoveTree(BlendTree parent, string name, float threshold)
        {
            BlendTree tree = parent.CreateBlendTreeChild(threshold);
            tree.name = name;
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = FighterAnimComponent.MoveXParam;
            tree.blendParameterY = FighterAnimComponent.MoveYParam;

            return tree;
        }

        private static void BuildWeapon(BattlePoseRig rig, AnimatorStateMachine stateMachine, AnimatorStateMachine legs, WeaponDefinition weapon)
        {
            string prefix = weapon.Prefix;

            Settle(rig, weapon);
            BuildIdle(rig, stateMachine, weapon);

            for (int i = 0; i < weapon.Attacks.Length; i++)
                BuildSwing(rig, stateMachine, legs, weapon, weapon.Attacks[i], i,
                    prefix + FighterAnimComponent.AttackSuffix + i, prefix + FighterAnimComponent.AttackLegsSuffix + i);

            if (weapon.Riposte != null)
                BuildSwing(rig, stateMachine, legs, weapon, weapon.Riposte, weapon.Attacks.Length,
                    prefix + FighterAnimComponent.RiposteSuffix, prefix + FighterAnimComponent.RiposteLegsSuffix);

            if (weapon.CanBlock)
                BuildBlock(rig, stateMachine, weapon);

            if (weapon.Attacks.Length > 0)
            {
                AddKeyed(rig, stateMachine, prefix + FighterAnimComponent.DeflectSuffix, weapon.DeflectDuration,
                    BattleAnimationLibrary.DeflectKeys(weapon));
            }

            BuildCast(rig, stateMachine, weapon);

            if (weapon.Kind == WeaponKind.Ranged)
            {
                float drawTime = weapon.DrawTime > 0f ? weapon.DrawTime : BattleAnimationLibrary.FullDrawTime;
                float reloadTime = weapon.ReloadTime > 0f ? weapon.ReloadTime : BattleAnimationLibrary.ReloadTime;
                AddKeyed(rig, stateMachine, prefix + FighterAnimComponent.DrawSuffix, drawTime + 0.1f,
                    BattleAnimationLibrary.DrawKeys(weapon, drawTime));
                List<PoseKey> release = weapon.ReleaseVia.Count > 0 ? SettleRoll(rig, weapon.ReleaseVia) : BattleAnimationLibrary.ReleaseKeys(weapon, reloadTime);
                AddKeyed(rig, stateMachine, prefix + FighterAnimComponent.ReleaseSuffix, release[^1].Time, release);

                if (weapon.ReloadVia.Count > 0)
                    AddKeyed(rig, stateMachine, prefix + FighterAnimComponent.ReloadSuffix, weapon.ReloadVia[^1].Time, SettleRoll(rig, weapon.ReloadVia));
            }
        }

        private static void BuildIdle(BattlePoseRig rig, AnimatorStateMachine stateMachine, WeaponDefinition weapon)
        {
            List<PoseKey> idle = BattleAnimationLibrary.IdleKeys(weapon);
            string name = weapon.Prefix + FighterAnimComponent.IdleSuffix;
            AddState(stateMachine, name, Record(rig, name, idle[^1].Time, true, time => BattleAnimationLibrary.Sample(idle, time)));
        }

        private static void BuildBlock(BattlePoseRig rig, AnimatorStateMachine stateMachine, WeaponDefinition weapon)
        {
            SetBlockPalm(rig, weapon);
            AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.BlockSuffix, weapon.BlockRaise + 0.1f, BattleAnimationLibrary.BlockKeys(weapon));
            AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.BlockImpactSuffix, weapon.BlockImpact + weapon.BlockRecovery,
                BattleAnimationLibrary.BlockImpactKeys(weapon));

            if (weapon.BlockLower > 0f)
                AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.BlockLowerSuffix, weapon.BlockLower, BattleAnimationLibrary.BlockLowerKeys(weapon));

            rig.SetPalm(weapon.PalmLean, weapon.PalmDepth);
        }

        private static void SetBlockPalm(BattlePoseRig rig, WeaponDefinition weapon)
        {
            if (weapon.BlockPalm > 0f)
                rig.SetPalm(weapon.PalmLean, weapon.BlockPalm, true);
        }

        /// The weapon's own first-person actions: its cast, taking it out and putting it away.
        private static void BuildCast(BattlePoseRig rig, AnimatorStateMachine stateMachine, WeaponDefinition weapon)
        {
            SetBlockPalm(rig, weapon);

            if (weapon.EquipVia.Count > 0)
                AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.EquipSuffix, weapon.EquipVia[^1].Time, SettleRoll(rig, weapon.EquipVia));

            if (weapon.UnequipVia.Count > 0)
                AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.UnequipSuffix, weapon.UnequipVia[^1].Time, SettleRoll(rig, weapon.UnequipVia));

            rig.SetPalm(weapon.PalmLean, weapon.PalmDepth);

            if (weapon.CastVia.Count == 0)
                return;

            AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.CastFirstPersonState, weapon.CastVia[^1].Time, SettleRoll(rig, weapon.CastVia));
            AddKeyed(rig, stateMachine, weapon.Prefix + FighterAnimComponent.CastReleaseFirstPersonState, weapon.CastReleaseVia[^1].Time,
                SettleRoll(rig, weapon.CastReleaseVia));
        }

        private static bool IsWeaponCast(string name)
        {
            return name.EndsWith(FighterAnimComponent.CastFirstPersonState) || name.EndsWith(FighterAnimComponent.CastReleaseFirstPersonState) ||
                   name.EndsWith(FighterAnimComponent.EquipSuffix) || name.EndsWith(FighterAnimComponent.UnequipSuffix);
        }

        private static void BuildSwing(BattlePoseRig rig, AnimatorStateMachine stateMachine, AnimatorStateMachine legs, WeaponDefinition weapon,
            AttackDefinition attack, int index, string name, string legsName)
        {
            AnimatorState swing = AddKeyed(rig, stateMachine, name, attack.Duration, BattleAnimationLibrary.AttackKeys(weapon, attack));
            AnimatorState footwork = AddState(legs, legsName, RecordAttackLegs(rig, legsName, weapon, attack, index));

            if (!attack.IsOffHand)
                return;

            Flip(swing);
            Flip(footwork);
        }

        /// The authored poses take the roll the arm solve gives them, and between them the weapon turns from key to key:
        /// a roll solved anew on every frame flips over whenever the blade passes the line of the forearm. So do the
        /// poses a swing passes on its way up and back.
        public static void Settle(BattlePoseRig rig, WeaponDefinition weapon)
        {
            rig.SetPalm(weapon.PalmLean, weapon.PalmDepth);
            SettleRoll(rig, ref weapon.Idle);
            SettleRoll(rig, ref weapon.IdleBreath);
            SettleRoll(rig, ref weapon.DeflectPose);
            SettleRoll(rig, ref weapon.DrawPose);
            SettleRoll(rig, ref weapon.ReleasePose);

            foreach (AttackDefinition attack in weapon.Riposte == null ? weapon.Attacks : weapon.Attacks.Append(weapon.Riposte))
            {
                SettleRoll(rig, attack.Raise);
                SettleRoll(rig, attack.Return);
            }

            SettleRoll(rig, weapon.DrawVia);
            SetBlockPalm(rig, weapon);
            SettleRoll(rig, ref weapon.Block);
            SettleRoll(rig, ref weapon.BlockHit);
            SettleRoll(rig, ref weapon.BlockLowered);
            SettleRoll(rig, weapon.BlockVia);
            SettleRoll(rig, weapon.BlockLowerVia);
            rig.SetPalm(weapon.PalmLean, weapon.PalmDepth);
        }

        private static void SettleRoll(BattlePoseRig rig, ref BodyPose pose)
        {
            if (pose.HasHands)
                rig.SolveEdge(ref pose);
        }

        private static List<PoseKey> SettleRoll(BattlePoseRig rig, List<PoseKey> keys)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                PoseKey key = keys[i];
                SettleRoll(rig, ref key.Pose);
                keys[i] = key;
            }

            return keys;
        }

        private static AnimatorState AddKeyed(BattlePoseRig rig, AnimatorStateMachine stateMachine, string name, float duration, List<PoseKey> keys)
        {
            return AddState(stateMachine, name, Record(rig, name, duration, false, time => BattleAnimationLibrary.Sample(keys, time)));
        }

        private static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, AnimationClip clip)
        {
            AnimatorState state = stateMachine.AddState(name);
            state.motion = clip;
            state.mirrorParameterActive = true;
            state.mirrorParameter = FighterAnimComponent.MirrorParam;
            state.speedParameterActive = true;
            state.speedParameter = FighterAnimComponent.ActionSpeedParam;

            return state;
        }

        /// How far the fingers of a hand are curled over a clip: a single value while the hand keeps its grip.
        private static AnimationCurve Curl(BodyPose[] poses, float duration, bool isOff)
        {
            AnimationCurve curve = new AnimationCurve();

            for (int frame = 0; frame < poses.Length; frame++)
                curve.AddKey(Mathf.Min(frame / FrameRate, duration), Mathf.LerpUnclamped(FingerCurl, FingerOpen, isOff ? poses[frame].OffOpen : poses[frame].MainOpen));

            return Array.TrueForAll(curve.keys, key => key.value == curve[0].value) ? AnimationCurve.Constant(0f, duration, curve[0].value) : curve;
        }

        /// The state plays its clip mirrored whichever hand the weapon is in, unless the animation editor turns the flip off.
        private static void Flip(AnimatorState state)
        {
            state.mirrorParameter = FighterAnimComponent.FlipParam;
        }

        private static AnimationClip RecordWalk(BattlePoseRig rig, string name, float cycle, Vector2 direction, float stride,
            float lift, float drop, float lean = 0f)
        {
            return Record(rig, name, cycle, true,
                time => BattleAnimationLibrary.Walk(time / cycle, direction, stride, lift, drop, lean));
        }

        /// The busy states made of generated poses that stay in the first-person view; list a new one in s_firstPersonStates too.
        private static void BuildFirstPerson(BattlePoseRig rig, AnimatorStateMachine upper)
        {
            AddKeyed(rig, upper, FighterAnimComponent.CastFirstPersonState, BattleAnimationLibrary.CastChargeTime, SettleRoll(rig, BattleAnimationLibrary.CastKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.CastReleaseFirstPersonState, BattleAnimationLibrary.CastReleaseTime, SettleRoll(rig, BattleAnimationLibrary.CastReleaseKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.AbilityFirstPersonState, BattleAnimationLibrary.AbilityTime, SettleRoll(rig, BattleAnimationLibrary.AbilityKeys()));
            List<PoseKey> use = SettleRoll(rig, BattleAnimationLibrary.UseKeys());
            AddKeyed(rig, upper, FighterAnimComponent.UseFirstPersonState, BattleAnimationLibrary.DrinkTime, use);
            AddState(upper, FighterAnimComponent.HoldState, Record(rig, FighterAnimComponent.HoldState, 1f, true, _ => use[0].Pose));
            AddState(upper, FighterAnimComponent.HoldTorchState, Record(rig, FighterAnimComponent.HoldTorchState, 1f, true, _ => BattleAnimationLibrary.HoldTorch()));
            AddKeyed(rig, upper, FighterAnimComponent.HoldDrawState, BattleAnimationLibrary.HoldDrawTime, SettleRoll(rig, BattleAnimationLibrary.HoldDrawKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.HoldTorchDrawState, BattleAnimationLibrary.HoldDrawTime, SettleRoll(rig, BattleAnimationLibrary.HoldTorchDrawKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.TorchAimState, BattleAnimationLibrary.TorchRaiseTime, SettleRoll(rig, BattleAnimationLibrary.TorchAimKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.TorchThrowState, FighterAnimComponent.TorchThrowTime, SettleRoll(rig, BattleAnimationLibrary.TorchThrowKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.ThrowAimState, BattleAnimationLibrary.ThrowRaiseTime, SettleRoll(rig, BattleAnimationLibrary.ThrowAimKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.ThrowReleaseState, FighterAnimComponent.ThrowReleaseTime, SettleRoll(rig, BattleAnimationLibrary.ThrowReleaseKeys()));
            AddState(upper, FighterAnimComponent.BandageFirstPersonState, Record(rig, FighterAnimComponent.BandageFirstPersonState, BandageCycle, true,
                time => BattleAnimationLibrary.Bandage(time / BandageCycle)));
            AddKeyed(rig, upper, FighterAnimComponent.InjectFirstPersonState, BattleAnimationLibrary.InjectTime, SettleRoll(rig, BattleAnimationLibrary.InjectKeys()));
            AddKeyed(rig, upper, FighterAnimComponent.InjectReleaseState, BattleAnimationLibrary.InjectReleaseTime, SettleRoll(rig, BattleAnimationLibrary.InjectReleaseKeys()));
            AddState(upper, FighterAnimComponent.InteractFirstPersonState, Record(rig, FighterAnimComponent.InteractFirstPersonState,
                BattleAnimationLibrary.InteractCycle, true, time => BattleAnimationLibrary.Interact(time / BattleAnimationLibrary.InteractCycle)));
        }

        /// The pick-up on a left-arm layer of its own above the rest (added to a controller that lacks it), so it plays over any
        /// weapon. Never mirrored, and it leaves the weapon sockets to the layers below.
        private static void BuildPickUp(BattlePoseRig rig, AnimatorController controller)
        {
            if (controller.layers.All(layer => layer.name != FighterAnimComponent.PickUpLayerName))
            {
                controller.AddLayer(FighterAnimComponent.PickUpLayerName);
                AnimatorControllerLayer[] layers = controller.layers;
                layers[^1].defaultWeight = 0f;
                layers[^1].avatarMask = CreateMask("LeftArm", AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.LeftFingers);
                controller.layers = layers;
            }

            AnimatorStateMachine stateMachine = controller.layers.First(layer => layer.name == FighterAnimComponent.PickUpLayerName).stateMachine;

            foreach (ChildAnimatorState child in stateMachine.states)
                stateMachine.RemoveState(child.state);

            List<PoseKey> keys = SettleRoll(rig, BattleAnimationLibrary.PickUpKeys());
            AnimatorState state = stateMachine.AddState(FighterAnimComponent.PickUpFirstPersonState);
            state.motion = Record(rig, FighterAnimComponent.PickUpFirstPersonState, FighterAnimComponent.PickUpTime, false, time => BattleAnimationLibrary.Sample(keys, time));
            state.writeDefaultValues = false;
        }

        /// Two weapons in two hands: the hand that does not strike holds its own weapon's idle on an arm layer over the swing
        /// of the other (arm muscles ride on the chest, so it turns with the torso). The off hand's layer holds the swings as
        /// well: it plays the off weapon's own swing, so the arm and the grip never blend through the main weapon's clip.
        /// Each layer carries its own hand's sockets only; FighterAnimComponent weights them.
        private static void BuildArms(AnimatorController controller)
        {
            GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath));
            Animator animator = model.GetComponent<Animator>();
            Transform[] sockets = BattlePoseRig.CreateSockets(animator).ToArray();
            string[] paths = sockets.Select(socket => AnimationUtility.CalculateTransformPath(socket, animator.transform)).ToArray();
            bool[] isLeft = sockets.Select(socket => socket.IsChildOf(animator.GetBoneTransform(HumanBodyBones.LeftHand))).ToArray();
            UnityEngine.Object.DestroyImmediate(model);

            AnimatorState[] states = controller.layers[1].stateMachine.states.Select(child => child.state).Where(state => state.motion != null).ToArray();
            AnimatorState[] idles = states.Where(state => state.name.EndsWith(FighterAnimComponent.IdleSuffix)).ToArray();
            AnimatorState[] swings = states.Where(state => state.name.Contains(FighterAnimComponent.AttackSuffix)).ToArray();

            foreach ((string name, bool left) in new[] { (FighterAnimComponent.OffArmLayerName, true), (FighterAnimComponent.MainArmLayerName, false) })
            {
                if (controller.layers.All(layer => layer.name != name))
                {
                    controller.AddLayer(name);
                    AnimatorControllerLayer[] layers = controller.layers;
                    AvatarMask mask = left ? CreateMask("OffArm", AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.LeftFingers)
                        : CreateMask("MainArm", AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.RightFingers);
                    mask.transformCount = paths.Length;

                    for (int i = 0; i < paths.Length; i++)
                    {
                        mask.SetTransformPath(i, paths[i]);
                        mask.SetTransformActive(i, isLeft[i] == left);
                    }

                    layers[^1].defaultWeight = 0f;
                    layers[^1].avatarMask = mask;
                    controller.layers = layers;
                }

                AnimatorStateMachine stateMachine = controller.layers.First(layer => layer.name == name).stateMachine;

                foreach (ChildAnimatorState child in stateMachine.states)
                    stateMachine.RemoveState(child.state);

                foreach (AnimatorState source in left ? idles.Concat(swings) : idles)
                {
                    AnimatorState state = stateMachine.AddState(source.name);
                    state.motion = source.motion;
                    state.writeDefaultValues = false;
                    // A swing keeps the pace of the one on the upper body.
                    state.speedParameterActive = !source.name.EndsWith(FighterAnimComponent.IdleSuffix);
                    state.speedParameter = FighterAnimComponent.ActionSpeedParam;
                }
            }
        }

        private static AnimationClip Record(BattlePoseRig rig, string name, float duration, bool isLoop, Func<float, BodyPose> evaluate)
        {
            int frames = Mathf.Max(1, Mathf.CeilToInt(duration * FrameRate));
            float[,] muscles = new float[frames + 1, BodyMuscleCount];
            AnimationCurve[] root = new AnimationCurve[s_rootCurves.Length];

            for (int i = 0; i < root.Length; i++)
                root[i] = new AnimationCurve();

            Quaternion previousRotation = Quaternion.identity;
            BodyPose[] poses = new BodyPose[frames + 1];
            Transform[] sockets = rig.Sockets;
            Pose[,] held = new Pose[frames + 1, sockets.Length];
            Pose[] bodies = new Pose[frames + 1];

            // Keys sit on the simulation's 60 Hz grid, so the trace sampler and tick-aligned playback read authored poses, not blends.
            for (int frame = 0; frame <= frames; frame++)
                poses[frame] = evaluate(isLoop && frame == frames ? 0f : Mathf.Min(frame / FrameRate, duration));

            rig.Plan(poses, isLoop);
            bool hasHands = poses[0].HasHands;

            for (int frame = 0; frame <= frames; frame++)
            {
                float time = Mathf.Min(frame / FrameRate, duration);
                rig.Apply(poses[frame], frame);

                // In the model's own space: sampling library legs moves the rig's root around.
                Transform model = rig.Animator.transform;

                for (int i = 0; i < sockets.Length; i++)
                    held[frame, i] = new Pose(model.InverseTransformPoint(sockets[i].position), Quaternion.Inverse(model.rotation) * sockets[i].rotation);

                // Anatomy first: no joint goes past the human range of the avatar, even when the hand then falls short of the
                // weapon. The weapon keeps the solved path: BakeSockets moves its socket off the palm by as much as the hand was held back.
                HumanPose pose = rig.CaptureWithinLimits(BodyMuscleCount);

                Quaternion rotation = pose.bodyRotation;

                if (frame > 0 && Quaternion.Dot(previousRotation, rotation) < 0f)
                    rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);

                previousRotation = rotation;
                bodies[frame] = new Pose(pose.bodyPosition, rotation);

                for (int i = 0; i < BodyMuscleCount; i++)
                    muscles[frame, i] = pose.muscles[i];

                root[0].AddKey(time, pose.bodyPosition.x);
                root[1].AddKey(time, pose.bodyPosition.y);
                root[2].AddKey(time, pose.bodyPosition.z);
                root[3].AddKey(time, rotation.x);
                root[4].AddKey(time, rotation.y);
                root[5].AddKey(time, rotation.z);
                root[6].AddKey(time, rotation.w);
            }

            AnimationClip clip = GetClip(name);
            clip.ClearCurves();
            clip.frameRate = FrameRate;

            if (hasHands)
                Steady(rig, muscles, bodies, held, poses);

            for (int i = 0; i < BodyMuscleCount; i++)
            {
                AnimationCurve curve = new AnimationCurve();

                for (int frame = 0; frame <= frames; frame++)
                    curve.AddKey(Mathf.Min(frame / FrameRate, duration), muscles[frame, i]);

                SetCurve(clip, HumanTrait.MuscleName[i], curve);
            }

            // Hands that hold something close into a grip, free ones open as far as the poses say; the spread muscles stay neutral.
            AnimationCurve[] curls = { Curl(poses, duration, false), Curl(poses, duration, true) };

            for (int i = BodyMuscleCount; i < HumanTrait.MuscleCount && poses[0].HasHands; i++)
            {
                string[] muscle = HumanTrait.MuscleName[i].Split(' ');

                if (muscle[^1] != "Stretched")
                    continue;

                // The curve of a finger is named after its hand: 'Left Index 1 Stretched' is 'LeftHand.Index.1 Stretched'.
                SetCurve(clip, $"{muscle[0]}Hand.{muscle[1]}.{muscle[2]} {muscle[3]}", curls[muscle[0] == "Left" ? 1 : 0]);
            }

            for (int i = 0; i < root.Length; i++)
                SetCurve(clip, s_rootCurves[i], root[i]);

            if (hasHands)
            {
                s_held[clip] = held;
                s_hands[clip] = Hands(rig, muscles, bodies);
            }
            else
            {
                s_held.Remove(clip);
                s_hands.Remove(clip);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = isLoop;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            settings.stopTime = duration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            return clip;
        }

        /// The arms may not snap: a twist or a wrist the solve flips across its range within a frame turns over several frames
        /// instead (BakeSockets keeps the weapon on its path meanwhile). Forward and backward rate limits are averaged, so the
        /// motion is not delayed.
        private static void Steady(BattlePoseRig rig, float[,] muscles, Pose[] bodies, Pose[,] held, BodyPose[] poses)
        {
            Steady(muscles);
            Transform model = rig.Animator.transform;
            bool isSliding = Array.Exists(poses, pose => pose.Slide != 0f);

            // The steadied wrists and twists moved the hands: the shoulders and elbows take the grips back where they can.
            for (int frame = 0; frame < bodies.Length; frame++)
            {
                HumanPose pose = new HumanPose { bodyPosition = bodies[frame].position, bodyRotation = bodies[frame].rotation, muscles = new float[HumanTrait.MuscleCount] };

                for (int i = 0; i < BodyMuscleCount; i++)
                    pose.muscles[i] = muscles[frame, i];

                WeaponSocket off = poses[frame].OffSocket;

                if (isSliding)
                    rig.SlideGrip(poses[frame]);

                pose = rig.ReachGrips(pose, model.TransformPoint(held[frame, (int)WeaponSocket.RightHand].position), model.TransformPoint(held[frame, (int)off].position), off,
                    BodyMuscleCount);

                for (int i = 0; i < BodyMuscleCount; i++)
                    muscles[frame, i] = pose.muscles[i];
            }

            // Where a grip is out of reach the elbow may swing across: once more, so nothing snaps.
            Steady(muscles);
        }

        private static Pose[,] Hands(BattlePoseRig rig, float[,] muscles, Pose[] bodies)
        {
            Pose[,] hands = new Pose[bodies.Length, 2];

            for (int frame = 0; frame < bodies.Length; frame++)
            {
                HumanPose pose = new HumanPose { bodyPosition = bodies[frame].position, bodyRotation = bodies[frame].rotation, muscles = new float[HumanTrait.MuscleCount] };

                for (int i = 0; i < BodyMuscleCount; i++)
                    pose.muscles[i] = muscles[frame, i];

                Pose[] both = rig.GetHands(pose);
                hands[frame, 0] = both[0];
                hands[frame, 1] = both[1];
            }

            return hands;
        }

        private static void Steady(float[,] muscles)
        {
            int frames = muscles.GetLength(0);
            float[] forward = new float[frames];
            float[] backward = new float[frames];

            for (int m = 0; m < BodyMuscleCount; m++)
            {
                float step = MaxMuscleStep(HumanTrait.MuscleName[m]);

                if (step <= 0f)
                    continue;

                forward[0] = muscles[0, m];
                backward[frames - 1] = muscles[frames - 1, m];

                for (int i = 1; i < frames; i++)
                    forward[i] = Mathf.Clamp(muscles[i, m], forward[i - 1] - step, forward[i - 1] + step);

                for (int i = frames - 2; i >= 0; i--)
                    backward[i] = Mathf.Clamp(muscles[i, m], backward[i + 1] - step, backward[i + 1] + step);

                for (int i = 0; i < frames; i++)
                    muscles[i, m] = (forward[i] + backward[i]) * 0.5f;
            }
        }

        /// Largest change of an arm muscle within a 60 Hz frame; 0 = free.
        private static float MaxMuscleStep(string muscle)
        {
            if (muscle.Contains(" Leg ") || muscle.Contains(" Foot ") || muscle.Contains(" Toes "))
                return 0f;

            if (muscle.Contains(" Twist ") && (muscle.Contains(" Arm ") || muscle.Contains(" Forearm ")))
                return 0.15f;

            if (muscle.Contains(" Hand "))
                return 0.2f;

            return muscle.Contains(" Shoulder ") || muscle.Contains(" Arm ") || muscle.Contains(" Forearm ") ? 0.3f : 0f;
        }

        private static void Play(Animator animator, AnimatorState state, float normalizedTime)
        {
            // Twice: the first evaluation after switching states still shows the state before.
            for (int pass = 0; pass < 2; pass++)
            {
                animator.Play(state.nameHash, 1, normalizedTime);
                animator.Update(0f);
            }
        }

        /// Rewrites the arm muscles of a clip so that, played through the controller, the hands are where the recorded muscles
        /// put them on the rig, within the avatar's range.
        private static void BakeArms(Animator animator, HumanPoseHandler handler, AnimatorState state, AnimationClip clip, Pose[,] hands)
        {
            Transform[][] arms =
            {
                new[] { animator.GetBoneTransform(HumanBodyBones.RightUpperArm), animator.GetBoneTransform(HumanBodyBones.RightLowerArm), animator.GetBoneTransform(HumanBodyBones.RightHand) },
                new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), animator.GetBoneTransform(HumanBodyBones.LeftHand) }
            };
            AnimationCurve[] curves = Array.ConvertAll(s_armMuscles, _ => new AnimationCurve());
            HumanPose pose = new HumanPose();
            Transform model = animator.transform;

            for (int frame = 0; frame < hands.GetLength(0); frame++)
            {
                float time = Mathf.Min(frame / FrameRate, clip.length);
                Play(animator, state, Mathf.Min(time / clip.length, 0.9999f));

                for (int side = 0; side < arms.Length; side++)
                {
                    TwoBoneIk.Solve(arms[side][0], arms[side][1], arms[side][2], model.TransformPoint(hands[frame, side].position));
                    arms[side][2].rotation = model.rotation * hands[frame, side].rotation;
                }

                handler.GetHumanPose(ref pose);
                Game.Scripts.Battle.JointLimits.ClampBody(pose.muscles, BodyMuscleCount);

                for (int i = 0; i < s_armMuscles.Length; i++)
                    curves[i].AddKey(time, pose.muscles[s_armMuscles[i]]);
            }

            for (int i = 0; i < s_armMuscles.Length; i++)
                SetCurve(clip, HumanTrait.MuscleName[s_armMuscles[i]], curves[i]);
        }

        private static AnimationClip GetClip(string name)
        {
            string path = $"{BattleEditorUtility.AnimationsFolder}/{name}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

            if (clip != null)
                return clip;

            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);

            return clip;
        }

        private static void SetCurve(AnimationClip clip, string property, AnimationCurve curve)
        {
            SetCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), property), curve);
        }

        private static void SetCurve(AnimationClip clip, EditorCurveBinding binding, AnimationCurve curve)
        {
            for (int i = 0; i < curve.length; i++)
                curve.SmoothTangents(i, 0f);

            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        /// Plays every upper state recorded with hands through the finished controller (layers and masks as at runtime, unmirrored)
        /// and gives each weapon socket the local pose under the hand that puts it where the solve held it. The legs layer turns the
        /// hips the upper layer builds on, so the arms are first brought back onto the recorded hands: the weapon stays in the fist.
        /// The clamped arm falls short of the weapon; the socket keeps the weapon's path as it was. Mirrored states swap the curves
        /// at runtime (SocketMirror).
        private static void BakeSockets(AnimatorController controller)
        {
            AnimatorStateMachine upper = controller.layers[1].stateMachine;
            // Off-hand states play mirrored by a parameter the editor-time animator does not honour: unmirrored for the bake.
            List<AnimatorState> flipped = upper.states.Select(child => child.state).Where(state => state.mirrorParameterActive).ToList();

            foreach (AnimatorState state in flipped)
                state.mirrorParameterActive = false;

            AssetDatabase.SaveAssets();
            GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
            Animator animator = model.GetComponent<Animator>();
            Transform[] sockets = BattlePoseRig.CreateSockets(animator).ToArray();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.SetFloat(FighterAnimComponent.ActionSpeedParam, 1f);
            HumanPoseHandler handler = new HumanPoseHandler(animator.avatar, animator.transform);

            foreach (ChildAnimatorState child in upper.states)
            {
                if (child.state.motion is AnimationClip clip && s_hands.TryGetValue(clip, out Pose[,] hands))
                    BakeArms(animator, handler, child.state, clip, hands);
            }

            handler.Dispose();
            animator.Rebind();
            animator.SetFloat(FighterAnimComponent.ActionSpeedParam, 1f);

            foreach (ChildAnimatorState child in upper.states)
            {
                if (child.state.motion is not AnimationClip clip || !s_held.TryGetValue(clip, out Pose[,] held))
                    continue;

                int frames = held.GetLength(0);
                AnimationCurve[,] curves = new AnimationCurve[sockets.Length, s_socketCurves.Length];
                Quaternion[] previous = new Quaternion[sockets.Length];

                for (int i = 0; i < sockets.Length; i++)
                {
                    for (int j = 0; j < s_socketCurves.Length; j++)
                        curves[i, j] = new AnimationCurve();
                }

                for (int frame = 0; frame < frames; frame++)
                {
                    float time = Mathf.Min(frame / FrameRate, clip.length);
                    Play(animator, child.state, Mathf.Min(time / clip.length, 0.9999f));

                    for (int i = 0; i < sockets.Length; i++)
                    {
                        Transform hand = sockets[i].parent;
                        Vector3 position = hand.InverseTransformPoint(held[frame, i].position);
                        Quaternion rotation = Quaternion.Inverse(hand.rotation) * held[frame, i].rotation;

                        // The same hemisphere as the frame before, or the weapon spins the long way round between the keys.
                        if (frame > 0 && Quaternion.Dot(previous[i], rotation) < 0f)
                            rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);

                        previous[i] = rotation;
                        float[] values = { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, rotation.w };

                        for (int j = 0; j < values.Length; j++)
                            curves[i, j].AddKey(time, values[j]);
                    }
                }

                for (int i = 0; i < sockets.Length; i++)
                {
                    string path = AnimationUtility.CalculateTransformPath(sockets[i], animator.transform);

                    for (int j = 0; j < s_socketCurves.Length; j++)
                        SetCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), s_socketCurves[j]), curves[i, j]);
                }

                EditorUtility.SetDirty(clip);
            }

            UnityEngine.Object.DestroyImmediate(model);
            s_held.Clear();
            s_hands.Clear();

            foreach (AnimatorState state in flipped)
                state.mirrorParameterActive = true;
        }
    }
}
