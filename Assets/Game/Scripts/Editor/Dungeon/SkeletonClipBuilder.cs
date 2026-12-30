using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Battle;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Dungeon
{
    /// The motions of the skeleton monsters: CC0 clips the user picked in the catalogue (Docs/Tasks/SkeletonAnimations, picks.json), already carried
    /// over to our skeleton there (Tools/SkeletonRetarget). Each becomes a humanoid clip of the whole body, and every monster gets a controller of
    /// its own with the state names FighterAnimComponent plays. The weapon sits still in the hand: no clip of these moves a socket.
    internal static class SkeletonClipBuilder
    {
        private const string Folder = "Assets/Game/Animations/Skeleton";
        private const string CatalogFolder = "Docs/Tasks/SkeletonAnimations/data";
        private const string ModelPath = "Assets/Game/Models/Monsters/Skeleton/Skeleton.fbx";
        private const string VariantParam = FighterAnimComponent.VariantParam;
        private const float FistCurl = -0.8f;
        /// How far a clip may stray from its take to do with fewer keys: a share of a muscle's range, and metres or quaternion parts of the root.
        private const float MuscleTolerance = 0.004f;
        private const float RootTolerance = 0.0008f;
        /// Clip seconds per real second of an attack at action speed 1 (CombatConfig.BaseActionSpeed).
        private const float Pace = 0.525f;
        /// MoveY of a monster at the ground speed the walks are authored at: 0.85 and 2.19 m/s over the 1.344 m/s of a walk.
        private const float CalmStep = 0.7f;
        private const float WalkStep = 1.63f;
        private const float DeflectTime = 0.6f;
        /// The share of its lunge a stab keeps: the capsule stays where it is, the body may not leave it.
        private const float StabTravel = 0.5f;

        private static readonly string[] s_spine = { "Spine", "Chest", "UpperChest" };
        private static readonly string[] s_rootCurves = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };

        /// A blow of the catalogue: where its hit window lies in the take, how long its windup, the window and the rest last in the game,
        /// the share of its lunge it keeps and the turn that brings the blade onto the middle of a target straight ahead.
        private static readonly (string Id, float From, float To, Vector3 Seconds, float Travel, float Yaw)[] s_blows =
        {
            ("ual1-sword-attack", 0.36f, 0.5f, new Vector3(0.65f, 0.14f, 1.03f), 1f, 0f),
            ("kkl-1h-stab", 0.62f, 0.8f, new Vector3(0.85f, 0.18f, 0.7f), StabTravel, -10f)
        };

        private struct Body
        {
            /// Turn of every bone from the T-pose, in the model's space.
            public Quaternion[] Turns;
            public Vector3 Hips;
        }

        /// The attacks of the skeleton's sword, with a shield or without.
        public static AttackDefinition[] Attacks(int damage)
        {
            return Array.ConvertAll(s_blows, blow => new AttackDefinition
            {
                Windup = blow.Seconds.x * Pace, Active = blow.Seconds.y * Pace, Recovery = blow.Seconds.z * Pace, Damage = damage, MoveMultiplier = 0.7f
            });
        }

        public static void Build()
        {
            BattleEditorUtility.EnsureFolder(Folder);

            using Sampler rig = new Sampler();
            AnimationClip Loop(string name, string id, bool right = true, bool left = false, bool isReversed = false)
            {
                Func<float, Body> take = rig.Take(id, out float length);

                return rig.Record(name, length, true, time => take(isReversed ? length - time : time), right, left);
            }

            Func<float, Body> walk = rig.Take("out-walk00", out float walkLength);
            Func<float, Body> strafeLeft = rig.Project("WalkLeft", out float strafeLength);
            Func<float, Body> strafeRight = rig.Project("WalkRight", out _);

            // Walks of a guard that has to stay on the target: the legs of a walk under the upper body of a stance.
            AnimationClip[] Guard(string name, Func<float, Body> stance, bool right, bool left) => new[]
            {
                rig.Record(name + "_Walk", walkLength, true, time => rig.Mix(walk(time), stance(0f)), right, left),
                rig.Record(name + "_WalkBack", walkLength, true, time => rig.Mix(walk(walkLength - time), stance(0f)), right, left),
                rig.Record(name + "_StrafeLeft", strafeLength, true, time => rig.Mix(strafeLeft(time), stance(0f)), right, left),
                rig.Record(name + "_StrafeRight", strafeLength, true, time => rig.Mix(strafeRight(time), stance(0f)), right, left)
            };

            AnimationClip[] calm = { Loop("Calm_Idle0", "ual2-zombie-idle-loop"), Loop("Calm_Idle1", "m2m-zombie-idle-2"), Loop("Calm_Idle2", "out-idle00") };
            AnimationClip[] calmWalk = { Loop("Calm_Walk0", "ual2-zombie-walk-fwd-loop"), Loop("Calm_Walk1", "m2m-zombie-walk-2") };
            AnimationClip shake = Loop("Calm_Shake", "m2m-idle-shakeoff");
            AnimationClip step = Loop("Walk", "out-walk00");
            AnimationClip hit = rig.Record("Hit", 0.433f, false, rig.Take("ual1-hit-head", out _), true, false);

            void Controller(string monster, string prefix, AnimationClip idle, AnimationClip[] moves, params (string Suffix, AnimationClip[] Clips, AnimationClip Next)[] actions) =>
                BuildController(monster, prefix, idle, moves, calm, new[] { calmWalk[0], calmWalk[1], calmWalk[0] }, shake, step, hit, actions);

            // Swordsman.
            Func<float, Body> swordStance = rig.Take("ual1-sword-idle", out _);
            AnimationClip swordIdle = Loop("Sword_Idle", "ual1-sword-idle");
            AnimationClip[] sword = Guard("Sword", swordStance, true, false);
            sword[0] = step;
            Controller("SkeletonSwordsman", DungeonWeaponLibrary.SkeletonSword, swordIdle, sword, Blows(rig, "Sword", swordStance, null));

            // Shield skeleton: it stands behind the shield all the time, so its block is the same stance held.
            Func<float, Body> shieldStance = rig.Take("ual2-idle-shield-loop", out _);
            AnimationClip shieldIdle = Loop("Shield_Idle", "ual2-idle-shield-loop", true, true);
            AnimationClip[] guard = { shieldIdle };
            Controller("SkeletonWarrior", DungeonWeaponLibrary.SkeletonSwordEcu, shieldIdle, Guard("Shield", shieldStance, true, true),
                Blows(rig, "Shield", shieldStance, shieldStance).Concat(new[]
                {
                    (FighterAnimComponent.BlockSuffix, guard, (AnimationClip)null), (FighterAnimComponent.BlockImpactSuffix, guard, null), (FighterAnimComponent.BlockLowerSuffix, guard, null)
                }).ToArray());

            // Archer: draws, holds the aim for as long as it takes, lets go in one of two ways.
            Func<float, Body> bowStance = rig.Take("kk-bow-idle", out _);
            Func<float, Body> draw = rig.Take("kk-bow-draw", out float drawLength);
            Func<float, Body> aim = rig.Take("kk-bow-aiming-idle", out _);
            Func<float, Body> loose = rig.Take("m2m-bow-release", out float looseLength);
            const float drawTime = BattleAnimationLibrary.FullDrawTime;
            Controller("SkeletonArcher", DungeonWeaponLibrary.Bow, Loop("Bow_Idle", "kk-bow-idle", false, true), Guard("Bow", bowStance, false, true),
                (FighterAnimComponent.DrawSuffix, new[] { rig.Record("Bow_Draw", drawTime, false, time => draw(time / drawTime * drawLength), false, true) }, Loop("Bow_Aim", "kk-bow-aiming-idle", false, true)),
                (FighterAnimComponent.ReleaseSuffix, new[]
                {
                    rig.Record("Bow_Release0", 1.333f, false, rig.Take("kk-bow-release", out _), false, true),
                    rig.Record("Bow_Release1", looseLength, false, time => rig.Mix(aim(0f), loose(time)), false, true)
                }, null));

            // Crossbowman: no stance was picked for it, it keeps its own; the reload is new.
            Func<float, Body> crossbowStance = rig.Project("SkeletonCrossbow_Idle", out _);
            Func<float, Body> reload = rig.Take("kk-2h-reload", out float reloadLength);
            float reloadTime = DungeonWeaponLibrary.Find(DungeonWeaponLibrary.CreateAll(), DungeonWeaponLibrary.SkeletonCrossbow).ReloadTime;
            AnimationClip crossbowIdle = rig.Record("Crossbow_Idle", 1f, true, crossbowStance, true, true);
            Controller("SkeletonCrossbowman", DungeonWeaponLibrary.SkeletonCrossbow, crossbowIdle, Guard("Crossbow", crossbowStance, true, true),
                (FighterAnimComponent.DrawSuffix, new[] { crossbowIdle }, null),
                (FighterAnimComponent.ReleaseSuffix, new[] { rig.Record("Crossbow_Release", 0.3f, false, rig.Project("SkeletonCrossbow_Release", out _), true, true) }, null),
                (FighterAnimComponent.ReloadSuffix, new[] { rig.Record("Crossbow_Reload", reloadTime, false, time => reload(time / reloadTime * reloadLength), true, false) }, null));

            // Mage: chants, then raises the staff and holds it up for as long as the beam lasts.
            Func<float, Body> staffStance = rig.Project("SkeletonStaff_Idle", out _);
            Controller("SkeletonMage", DungeonWeaponLibrary.SkeletonStaff, rig.Record("Staff_Idle", 1f, true, staffStance, true, false), Guard("Staff", staffStance, true, false),
                (FighterAnimComponent.CastFirstPersonState, new[] { Loop("Staff_Cast", "kk-magic-spellcasting") }, null),
                (FighterAnimComponent.CastReleaseFirstPersonState, new[] { rig.Record("Staff_Raise", 1.2f, false, rig.Take("kk-magic-raise", out _), true, false) }, null));

            AssetDatabase.SaveAssets();
        }

        /// Hands a monster's rig over to its controller: the weapon seated in the fists, the clips carrying the whole body.
        public static void Attach(GameObject root, Animator rig, string monster)
        {
            rig.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath(monster));
            Seat(BattlePoseRig.CreateSockets(rig), monster == "SkeletonCrossbowman");
            BattleEditorUtility.Set(root.GetComponent<FighterAnimComponent>(), "_isWholeBody", true);
        }

        /// Poses a fighter with a moment of a blow of the skeleton's sword, for its trace.
        public static void Pose(Animator animator, Transform[] sockets, WeaponDefinition weapon, int attack, float time)
        {
            string set = weapon.Prefix == DungeonWeaponLibrary.SkeletonSwordEcu ? "Shield" : "Sword";
            BattleEditorUtility.SampleClip(animator, Load($"{set}_Attack{attack}"), time);
            Seat(sockets, false);
        }

        /// Where the grips lie in the closed fists: as in the player's rest with a sword and an écu.
        private static void Seat(Transform[] sockets, bool isCrossbow)
        {
            if (!isCrossbow)
                sockets[(int)WeaponSocket.RightHand].SetLocalPositionAndRotation(new Vector3(0.09f, -0.029f, -0.017f), new Quaternion(0f, 0f, 0.796f, -0.605f).normalized);

            sockets[(int)WeaponSocket.LeftShield].SetLocalPositionAndRotation(new Vector3(-0.02f, 0.07f, 0f), new Quaternion(-0.033f, -0.771f, -0.634f, 0.049f).normalized);
        }

        private static (string, AnimationClip[], AnimationClip)[] Blows(Sampler rig, string name, Func<float, Body> stance, Func<float, Body> shield)
        {
            List<(string, AnimationClip[], AnimationClip)> actions = new();

            for (int i = 0; i < s_blows.Length; i++)
            {
                (string id, float from, float to, Vector3 seconds, float travel, float yaw) = s_blows[i];
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                Func<float, Body> take = rig.Take(id, out float length);
                float windup = seconds.x * Pace, end = windup + seconds.y * Pace, duration = end + seconds.z * Pace;
                Body At(float moment)
                {
                    Body body = take(moment);
                    body.Hips = turn * new Vector3(body.Hips.x * travel, body.Hips.y, body.Hips.z * travel);
                    body.Turns = Array.ConvertAll(body.Turns, bone => turn * bone);

                    return shield == null ? body : rig.CarryShield(body, shield(0f));
                }

                AnimationClip blow = rig.Record($"{name}_Attack{i}", duration, false, time => At(time < windup ? time / windup * from
                    : time < end ? Mathf.Lerp(from, to, (time - windup) / (end - windup)) : Mathf.Lerp(to, length, (time - end) / (duration - end))), true, shield != null);
                actions.Add((FighterAnimComponent.AttackSuffix + i, new[] { blow }, null));

                if (i > 0)
                    continue;

                // A blow a wall or a weapon stops: the blade springs back the way it came, then the body comes to rest.
                float peak = (from + to) * 0.5f;
                AnimationClip deflect = rig.Record(name + "_Deflect", DeflectTime, false, time => rig.Blend(At(Mathf.Lerp(peak, from * 0.8f, Mathf.Sqrt(Mathf.Clamp01(time / 0.2f)))),
                    stance(0f), Mathf.SmoothStep(0f, 1f, (time - 0.2f) / (DeflectTime - 0.2f))), true, shield != null);
                actions.Add((FighterAnimComponent.DeflectSuffix, new[] { deflect }, null));
            }

            return actions.ToArray();
        }

        private static string ControllerPath(string monster) => $"{Folder}/{monster}.controller";

        private static AnimationClip Load(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Folder}/{name}.anim");

        private static void BuildController(string monster, string prefix, AnimationClip idle, AnimationClip[] moves, AnimationClip[] calm, AnimationClip[] calmWalk,
            AnimationClip shake, AnimationClip step, AnimationClip hit, (string Suffix, AnimationClip[] Clips, AnimationClip Next)[] actions)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath(monster));

            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath(monster));
            }
            else
            {
                // Emptied, not deleted: the prefab of the monster refers to this very file.
                foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(ControllerPath(monster)).Where(part => part != null && part != controller))
                    Object.DestroyImmediate(part, true);

                controller.layers = Array.Empty<AnimatorControllerLayer>();
                controller.parameters = Array.Empty<AnimatorControllerParameter>();
                controller.AddLayer("Base Layer");
            }

            foreach (string name in new[] { FighterAnimComponent.MoveXParam, FighterAnimComponent.MoveYParam, FighterAnimComponent.CrouchParam, FighterAnimComponent.ActionSpeedParam, VariantParam })
                controller.AddParameter(name, AnimatorControllerParameterType.Float);

            controller.AddParameter(FighterAnimComponent.MirrorParam, AnimatorControllerParameterType.Bool);
            controller.AddLayer("Upper");
            controller.AddLayer("Hit");
            AnimatorControllerLayer[] layers = controller.layers;
            layers[1].avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>($"{BattleEditorUtility.AnimationsFolder}/UpperBody.mask");
            layers[2].avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>($"{BattleEditorUtility.AnimationsFolder}/Torso.mask");
            controller.layers = layers;
            AnimatorStateMachine legs = controller.layers[0].stateMachine, upper = controller.layers[1].stateMachine;

            AnimatorState locomotion = controller.CreateBlendTreeInController(FighterAnimComponent.LocomotionState, out BlendTree tree, 0);
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = FighterAnimComponent.MoveXParam;
            tree.blendParameterY = FighterAnimComponent.MoveYParam;
            tree.AddChild(idle, Vector2.zero);
            tree.AddChild(moves[0], new Vector2(0f, CalmStep));
            tree.AddChild(moves[0], new Vector2(0f, WalkStep));
            tree.AddChild(moves[1], new Vector2(0f, -CalmStep));
            tree.AddChild(moves[2], new Vector2(-0.85f, 0f));
            tree.AddChild(moves[3], new Vector2(0.85f, 0f));
            ChildMotion[] children = tree.children;
            children[1].timeScale = children[3].timeScale = CalmStep / WalkStep;
            tree.children = children;
            legs.defaultState = locomotion;

            controller.CreateBlendTreeInController(FighterAnimComponent.CalmState, out BlendTree variants, 0);
            variants.blendType = BlendTreeType.Simple1D;
            variants.blendParameter = VariantParam;
            variants.useAutomaticThresholds = false;

            for (int i = 0; i < calm.Length; i++)
            {
                BlendTree variant = variants.CreateBlendTreeChild(i);
                variant.name = "Calm" + i;
                variant.blendType = BlendTreeType.Simple1D;
                variant.blendParameter = FighterAnimComponent.MoveYParam;
                variant.useAutomaticThresholds = false;
                variant.AddChild(calm[i], 0f);
                variant.AddChild(calmWalk[i], CalmStep);
                variant.AddChild(step, WalkStep);
            }

            legs.AddState(FighterAnimComponent.CalmShakeState).motion = shake;

            // A skeleton neither jumps nor sits: off a ledge it hangs in its stance, and its death is a heap or a burst of bones.
            foreach (string name in new[] { FighterAnimComponent.AirState, FighterAnimComponent.JumpState, FighterAnimComponent.LandState, FighterAnimComponent.RestState })
                legs.AddState(name).motion = idle;

            legs.AddState(FighterAnimComponent.DeathState).motion = BattleEditorUtility.LoadLibraryClip("Death01");
            upper.defaultState = upper.AddState(prefix + FighterAnimComponent.IdleSuffix);
            upper.defaultState.motion = idle;

            // On both layers: standing, the whole body plays an action; on the move only the upper one does.
            foreach (AnimatorStateMachine layer in new[] { legs, upper })
            {
                foreach ((string suffix, AnimationClip[] clips, AnimationClip next) in actions)
                {
                    AnimatorState state = AddAction(controller, layer, prefix + suffix, clips);

                    if (next == null)
                        continue;

                    AnimatorStateTransition transition = state.AddTransition(AddAction(controller, layer, prefix + suffix + "Hold", new[] { next }));
                    transition.hasExitTime = true;
                    transition.exitTime = 0.95f;
                    transition.duration = 0.05f;
                }
            }

            AnimatorState stagger = controller.layers[2].stateMachine.AddState(FighterAnimComponent.HitStaggerState);
            stagger.motion = hit;
            stagger.writeDefaultValues = false;
            EditorUtility.SetDirty(controller);
        }

        private static AnimatorState AddAction(AnimatorController controller, AnimatorStateMachine layer, string name, AnimationClip[] clips)
        {
            AnimatorState state = layer.AddState(name);
            state.speedParameterActive = true;
            state.speedParameter = FighterAnimComponent.ActionSpeedParam;

            if (clips.Length == 1)
            {
                state.motion = clips[0];

                return state;
            }

            BlendTree tree = new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = VariantParam, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, controller);

            for (int i = 0; i < FighterAnimComponent.VariantCount; i++)
                tree.AddChild(clips[i % clips.Length], i);

            state.motion = tree;

            return state;
        }

        /// Poses our skeleton with a moment of a take and reads it off as humanoid muscles.
        private sealed class Sampler : IDisposable
        {
            private readonly GameObject _model;
            private readonly GameObject _fighter;
            private readonly Animator _fighterAnimator;
            private readonly HumanPoseHandler _handler;
            private readonly HumanPoseHandler _fighterHandler;
            private readonly Dictionary<string, JObject> _takes = new();
            private readonly string[] _names;
            private readonly int[] _parents;
            private readonly Transform[] _bones;
            private readonly Quaternion[] _rests;
            private readonly Vector3 _hipsRest;
            private readonly float _scale;
            private HumanPose _pose;

            public Sampler()
            {
                string skeleton = File.ReadAllText($"{CatalogFolder}/skeleton.js");
                JObject data = JObject.Parse(skeleton.Substring(skeleton.IndexOf('{')).TrimEnd().TrimEnd(';'));
                _names = data["bones"].ToObject<string[]>();
                _parents = data["parent"].ToObject<int[]>();
                Vector3 hips = Mirror(data["rest"][0].ToObject<float[]>());

                foreach (string file in Directory.GetFiles(CatalogFolder, "clips-*.js"))
                {
                    string text = File.ReadAllText(file);

                    foreach (JProperty take in JObject.Parse(text.Substring(text.IndexOf(",{", StringComparison.Ordinal) + 1).TrimEnd().TrimEnd(';').TrimEnd(')')).Properties())
                        _takes[take.Name] = (JObject)take.Value;
                }

                _model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), Vector3.zero, Quaternion.identity);
                Dictionary<string, Transform> bones = new();

                foreach (Transform bone in _model.GetComponentsInChildren<Transform>())
                    bones[bone.name] = bone;

                _bones = Array.ConvertAll(_names, name => bones[name]);
                _rests = Array.ConvertAll(_bones, bone => bone.rotation);
                _hipsRest = _bones[0].position;
                _scale = _hipsRest.y / hips.y;
                _handler = new HumanPoseHandler(AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().First(), _model.transform);
                _fighter = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
                _fighterAnimator = _fighter.GetComponent<Animator>();
                _fighterAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _fighterHandler = new HumanPoseHandler(_fighterAnimator.avatar, _fighter.transform);
            }

            public void Dispose()
            {
                _handler.Dispose();
                _fighterHandler.Dispose();
                Object.DestroyImmediate(_model);
                Object.DestroyImmediate(_fighter);
            }

            /// A take of the catalogue: bones turned from an identity rest, right-handed.
            public Func<float, Body> Take(string id, out float length)
            {
                JObject take = _takes[id];
                int count = take.Value<int>("n");
                float duration = length = take.Value<float>("dur");
                int[] animated = take["an"].ToObject<int[]>();
                byte[] turns = Convert.FromBase64String(take.Value<string>("q")), hips = Convert.FromBase64String(take.Value<string>("p"));
                Dictionary<int, float[]> still = take["st"].ToObject<Dictionary<int, float[]>>();

                return time =>
                {
                    float at = Mathf.Clamp01(time / duration) * (count - 1);
                    int from = Mathf.Min((int)at, count - 1), to = Mathf.Min(from + 1, count - 1);
                    Quaternion[] local = Enumerable.Repeat(Quaternion.identity, _names.Length).ToArray();

                    foreach ((int bone, float[] turn) in still)
                        local[bone] = new Quaternion(turn[0], -turn[1], -turn[2], turn[3]).normalized;

                    for (int i = 0; i < animated.Length; i++)
                        local[animated[i]] = Quaternion.Slerp(Turn(from * animated.Length + i), Turn(to * animated.Length + i), at - from);

                    // Parents come before their children.
                    for (int i = 0; i < local.Length; i++)
                        local[i] = _parents[i] < 0 ? local[i] : local[_parents[i]] * local[i];

                    return new Body { Turns = local, Hips = Vector3.Lerp(Place(from), Place(to), at - from) * _scale };
                };

                Quaternion Turn(int index)
                {
                    float Read(int axis) => BitConverter.ToInt16(turns, (index * 4 + axis) * 2) / 32767f;

                    return new Quaternion(Read(0), -Read(1), -Read(2), Read(3)).normalized;
                }

                Vector3 Place(int frame) => Mirror(new[] { BitConverter.ToSingle(hips, frame * 12), BitConverter.ToSingle(hips, frame * 12 + 4), BitConverter.ToSingle(hips, frame * 12 + 8) });
            }

            /// A clip of the fighters.
            public Func<float, Body> Project(string name, out float length)
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{name}.anim");
                length = clip.length;

                return time =>
                {
                    BattleEditorUtility.SampleClip(_fighterAnimator, clip, time);
                    _fighterHandler.GetHumanPose(ref _pose);
                    _handler.SetHumanPose(ref _pose);

                    return new Body { Turns = _bones.Select((bone, i) => bone.rotation * Quaternion.Inverse(_rests[i])).ToArray(), Hips = _bones[0].position };
                };
            }

            /// The hips and the legs of one body under the chest, the arms and the head of another; the spine makes up the turn between them.
            public Body Mix(Body legs, Body upper)
            {
                Quaternion[] turns = (Quaternion[])legs.Turns.Clone();

                for (int i = 0; i < turns.Length; i++)
                {
                    int spine = Array.IndexOf(s_spine, _names[i]);

                    if (spine >= 0)
                        turns[i] = Quaternion.Slerp(legs.Turns[i], upper.Turns[i], (spine + 1f) / s_spine.Length);
                    else if (IsUnder(i, s_spine[^1]))
                        turns[i] = upper.Turns[i];
                }

                return new Body { Turns = turns, Hips = legs.Hips };
            }

            /// The left arm keeps to the chest the way it does behind the shield.
            public Body CarryShield(Body body, Body stance)
            {
                int chest = Array.IndexOf(_names, s_spine[^1]);
                Quaternion turn = body.Turns[chest] * Quaternion.Inverse(stance.Turns[chest]);
                body.Turns = body.Turns.Select((own, i) => IsUnder(i, "Left_Shoulder") ? turn * stance.Turns[i] : own).ToArray();

                return body;
            }

            public Body Blend(Body a, Body b, float share)
            {
                return new Body { Turns = a.Turns.Select((turn, i) => Quaternion.Slerp(turn, b.Turns[i], share)).ToArray(), Hips = Vector3.Lerp(a.Hips, b.Hips, share) };
            }

            /// Writes the clip; a hand that holds something is closed on it.
            public AnimationClip Record(string name, float duration, bool isLoop, Func<float, Body> evaluate, bool isRightFist, bool isLeftFist)
            {
                int frames = Mathf.Max(1, Mathf.CeilToInt(duration * BattleAnimationBuilder.FrameRate));
                AnimationCurve[] muscles = Array.ConvertAll(HumanTrait.MuscleName, _ => new AnimationCurve());
                AnimationCurve[] root = Array.ConvertAll(s_rootCurves, _ => new AnimationCurve());
                Quaternion previous = Quaternion.identity;

                for (int frame = 0; frame <= frames; frame++)
                {
                    float time = Mathf.Min(frame / BattleAnimationBuilder.FrameRate, duration);
                    Body body = evaluate(isLoop && frame == frames ? 0f : time);

                    // Children keep their own turns: a parent set later would carry them along.
                    for (int i = 0; i < _bones.Length; i++)
                        _bones[i].rotation = body.Turns[i] * _rests[i];

                    _bones[0].position = body.Hips;
                    _handler.GetHumanPose(ref _pose);
                    Quaternion turn = _pose.bodyRotation;

                    if (frame > 0 && Quaternion.Dot(previous, turn) < 0f)
                        turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);

                    previous = turn;
                    float[] values = { _pose.bodyPosition.x, _pose.bodyPosition.y, _pose.bodyPosition.z, turn.x, turn.y, turn.z, turn.w };

                    for (int i = 0; i < values.Length; i++)
                        root[i].AddKey(time, values[i]);

                    for (int i = 0; i < muscles.Length; i++)
                        muscles[i].AddKey(time, _pose.muscles[i]);
                }

                string path = $"{Folder}/{name}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, path);
                }

                clip.ClearCurves();
                clip.frameRate = BattleAnimationBuilder.FrameRate;
                List<EditorCurveBinding> bindings = new();
                List<AnimationCurve> curves = new();

                for (int i = 0; i < muscles.Length; i++)
                {
                    string[] words = HumanTrait.MuscleName[i].Split(' ');
                    bool isFinger = i >= BattleAnimationBuilder.BodyMuscleCount;
                    bool isFist = isFinger && words[^1] == "Stretched" && (words[0] == "Left" ? isLeftFist : isRightFist);
                    // The curve of a finger is named after its hand: 'Left Index 1 Stretched' is 'LeftHand.Index.1 Stretched'.
                    string property = isFinger ? $"{words[0]}Hand.{words[1]}.{string.Join(" ", words.Skip(2))}" : HumanTrait.MuscleName[i];
                    bindings.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), property));
                    curves.Add(isFist ? AnimationCurve.Constant(0f, duration, FistCurl) : Thin(muscles[i], MuscleTolerance));
                }

                bindings.AddRange(s_rootCurves.Select(property => EditorCurveBinding.FloatCurve("", typeof(Animator), property)));
                curves.AddRange(root.Select(curve => Thin(curve, RootTolerance)));
                AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());

                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = isLoop;
                settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
                settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
                settings.stopTime = duration;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);

                return clip;
            }

            /// Keeps only the keys straight lines between which stay within the tolerance of all the others.
            private static AnimationCurve Thin(AnimationCurve curve, float tolerance)
            {
                Keyframe[] keys = curve.keys;
                List<int> kept = new() { 0 };
                Split(0, keys.Length - 1);
                Keyframe[] thin = kept.Select(i => new Keyframe(keys[i].time, keys[i].value)).ToArray();

                for (int i = 1; i < thin.Length; i++)
                    thin[i - 1].outTangent = thin[i].inTangent = (thin[i].value - thin[i - 1].value) / (thin[i].time - thin[i - 1].time);

                return new AnimationCurve(thin);

                void Split(int from, int to)
                {
                    int worst = -1;
                    float error = tolerance;

                    for (int i = from + 1; i < to; i++)
                    {
                        float stray = Mathf.Abs(keys[i].value - Mathf.Lerp(keys[from].value, keys[to].value, Mathf.InverseLerp(keys[from].time, keys[to].time, keys[i].time)));

                        if (stray <= error)
                            continue;

                        error = stray;
                        worst = i;
                    }

                    if (worst >= 0)
                    {
                        Split(from, worst);
                        Split(worst, to);

                        return;
                    }

                    kept.Add(to);
                }
            }

            private bool IsUnder(int bone, string ancestor)
            {
                for (int i = bone; i >= 0; i = _parents[i])
                {
                    if (_names[i] == ancestor)
                        return true;
                }

                return false;
            }

            private static Vector3 Mirror(float[] point) => new(-point[0], point[1], point[2]);
        }
    }
}
