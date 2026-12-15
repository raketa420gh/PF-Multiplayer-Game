using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Scripts.Battle;
using Game.Scripts.Editor.Dungeon;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Battle
{
    /// TEMP (idle from footage): poses the rig from a text file or from a weapon's idle + stance, reports the joints and
    /// renders it from the footage cameras.
    public static class IdlePoseCheck
    {
        private static readonly HumanBodyBones[] s_bones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftLittleProximal, HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes
        };

        /// 'source' is a pose file, or "weapon:Prefix" (optionally "weapon:Prefix:breath").
        public static string Run(string source, string camsPath, string outFolder, int width, int height)
        {
            string[] held = source.Split('|');
            source = held[0];
            _held = held.Length > 1 ? held[1] : "";
            BodyPose pose = source.StartsWith("weapon:") ? FromWeapon(source.Split(':')) : FromFile(source);
            StringBuilder report = new StringBuilder();
            bool asyncCompile = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            List<GameObject> temp = new List<GameObject>();

            using BattlePoseRig rig = new BattlePoseRig();

            try
            {
                rig.SetPalm(0f, 0f);
                rig.SolveEdge(ref pose);
                rig.Apply(pose);
                HumanPose human = rig.CaptureWithinLimits(BattleAnimationBuilder.BodyMuscleCount);

                for (int i = BattleAnimationBuilder.BodyMuscleCount; i < HumanTrait.MuscleCount; i++)
                {
                    string[] muscle = HumanTrait.MuscleName[i].Split(' ');

                    if (muscle[^1] == "Stretched")
                        human.muscles[i] = Mathf.LerpUnclamped(-0.8f, 0.4f, muscle[0] == "Left" ? pose.OffOpen : pose.MainOpen);
                }

                rig.GetHands(human);

                if (_held.Length > 0)
                    Hold(rig, pose);

                report.Append(Shoot(rig.Animator, human.muscles, camsPath, outFolder, width, height));
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncCompile;
            }

            return report.ToString();
        }

        private static string _held = "";
        public static GameObject _weapon;

        /// Off hand sweep over a pose file: thumb and knuckle directions -> raw twist muscles and the wrist bend.
        public static string Sweep(string path, string grid)
        {
            StringBuilder report = new StringBuilder();

            using BattlePoseRig rig = new BattlePoseRig();

            foreach (string row in grid.Split(';'))
            {
                float[] v = row.Split(',').Select(Parse).ToArray();
                BodyPose pose = FromFile(path);
                pose.Off = new HandPose(pose.Off.Position + new Vector3(v[6], v[7], v[8]), new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]))
                    { Elbow = pose.Off.Elbow + new Vector3(v[9], v[10], v[11]), ElbowWeight = 1f };
                rig.SetPalm(0f, 0f);
                rig.SolveEdge(ref pose);
                rig.Apply(pose);
                HumanPose human = rig.Capture();
                report.Append(row + " ->");

                for (int i = 0; i < BattleAnimationBuilder.BodyMuscleCount; i++)
                    if (Mathf.Abs(human.muscles[i]) > 0.9f)
                        report.Append(" " + HumanTrait.MuscleName[i] + "=" + human.muscles[i].ToString("F2", CultureInfo.InvariantCulture));

                report.AppendLine();
            }

            return report.ToString();
        }

        private static void Hold(BattlePoseRig rig, in BodyPose pose)
        {
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
            GameObject item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(_held), socket, false);
            item.transform.SetPositionAndRotation(pose.Main.Position, Quaternion.LookRotation(pose.Main.Forward, pose.Edge));
        }

        private static string Shoot(Animator animator, float[] muscles, string camsPath, string outFolder, int width, int height)
        {
            StringBuilder report = new StringBuilder();
            List<GameObject> temp = new List<GameObject>();
            bool asyncCompile = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;

            try
            {
                Vector3 start = animator.transform.position;
                animator.transform.position = Vector3.zero;
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                report.AppendLine("Eye " + F(head.TransformPoint(new Vector3(0f, 0.04f, 0.14f))));

                foreach (HumanBodyBones bone in s_bones)
                    report.AppendLine(bone + " " + F(animator.GetBoneTransform(bone).position));

                for (int i = 0; muscles != null && i < BattleAnimationBuilder.BodyMuscleCount; i++)
                    if (Mathf.Abs(muscles[i]) > 0.9f)
                        report.AppendLine("LIMIT " + HumanTrait.MuscleName[i] + " " + muscles[i].ToString("F2", CultureInfo.InvariantCulture));

                Vector3 origin = new Vector3(0f, 300f, 0f);
                animator.transform.position = origin;
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.position = origin + Vector3.down * 0.05f;
                floor.transform.localScale = new Vector3(6f, 0.1f, 6f);
                temp.Add(floor);

                for (int i = 0; i < 2; i++)
                {
                    GameObject lightObject = new GameObject("PreviewLight");
                    Light light = lightObject.AddComponent<Light>();
                    light.type = LightType.Directional;
                    light.intensity = 0.9f;
                    light.transform.rotation = Quaternion.Euler(40f, 30f + i * 180f, 0f);
                    temp.Add(lightObject);
                }

                GameObject cameraObject = new GameObject("PreviewCamera");
                temp.Add(cameraObject);
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.nearClipPlane = 0.05f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.12f, 0.12f, 0.12f);
                Directory.CreateDirectory(outFolder);

                foreach (string line in File.ReadAllLines(camsPath))
                {
                    float[] v = line.Split(' ').Skip(1).Select(Parse).ToArray();

                    if (line.StartsWith("fov"))
                    {
                        camera.fieldOfView = v[0];

                        continue;
                    }

                    if (v.Length < 9)
                        continue;

                    string label = line.Split(' ')[0];
                    float fieldOfView = camera.fieldOfView;

                    if (v.Length > 9)
                        camera.fieldOfView = v[9];

                    if (label == "fp")
                        head.localScale = Vector3.zero;

                    camera.transform.position = origin + new Vector3(v[0], v[1], v[2] - (label == "fp" ? 0f : 0.026f));
                    camera.transform.rotation = Quaternion.LookRotation(new Vector3(v[3], v[4], v[5]), new Vector3(v[6], v[7], v[8]));
                    RenderTexture texture = RenderTexture.GetTemporary(width, height, 24);
                    camera.targetTexture = texture;
                    camera.Render();
                    RenderTexture.active = texture;
                    Texture2D frame = new Texture2D(width, height, TextureFormat.RGB24, false);
                    frame.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                    RenderTexture.active = null;
                    camera.targetTexture = null;
                    RenderTexture.ReleaseTemporary(texture);
                    File.WriteAllBytes($"{outFolder}/r_{line.Split(' ')[0]}.png", frame.EncodeToPNG());
                    Object.DestroyImmediate(frame);
                    camera.fieldOfView = fieldOfView;
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncCompile;

                foreach (GameObject item in temp)
                    Object.DestroyImmediate(item);
            }

            File.WriteAllText($"{outFolder}/report.txt", report.ToString());

            return report.ToString();
        }

        /// Re-records the idle and the stance clips of a weapon in place and puts the stance into the controller as it is.
        public static string Bake(string prefix)
        {
            System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            System.Reflection.MethodInfo record = typeof(BattleAnimationBuilder).GetMethod("Record", flags);
            WeaponDefinition[] weapons = DungeonWeaponLibrary.CreateAll();
            WeaponDefinition weapon = DungeonWeaponLibrary.Find(weapons, prefix);
            UnityEditor.Animations.AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(BattleEditorUtility.ControllerPath);

            using BattlePoseRig rig = new BattlePoseRig();

            BattleAnimationBuilder.Settle(rig, weapon);
            List<PoseKey> idle = BattleAnimationLibrary.IdleKeys(weapon);
            System.Func<float, BodyPose> sample = time => BattleAnimationLibrary.Sample(idle, time);
            record.Invoke(null, new object[] { rig, prefix + FighterAnimComponent.IdleSuffix, idle[^1].Time, true, sample });

            UnityEditor.Animations.BlendTree root = (UnityEditor.Animations.BlendTree)controller.layers[0].stateMachine.states
                .First(child => child.state.name == FighterAnimComponent.LocomotionState).state.motion;
            UnityEditor.Animations.BlendTree stand = (UnityEditor.Animations.BlendTree)root.children[0].motion;
            UnityEditor.Animations.ChildMotion[] children = stand.children;
            int index = System.Array.FindIndex(children, child => child.position == Vector2.zero);
            string result;

            if (children[index].motion is AnimationClip clip)
            {
                children[index].motion = (Motion)typeof(BattleAnimationBuilder).GetMethod("AddStances", flags)
                    .Invoke(null, new object[] { rig, controller, clip, weapons });
                stand.children = children;
                result = "stance tree added";
            }
            else
            {
                BodyPose stance = weapon.Stance.Value;
                System.Func<float, BodyPose> still = _ => stance;
                Motion shared = ((UnityEditor.Animations.BlendTree)children[index].motion).children[0].motion;
                record.Invoke(null, new object[] { rig, prefix + FighterAnimComponent.StanceSuffix, ((AnimationClip)shared).length, true, still });
                result = "stance clip re-recorded";
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            return result;
        }

        /// The built clips as the animator plays them: the stance under the idle of the weapon, at a moment of the idle.
        public static string RunClips(string prefix, float normalizedTime, float stance, bool isHeld, string camsPath, string outFolder, int width, int height)
        {
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Battle/Fighter.prefab").GetComponentInChildren<Animator>().gameObject, new Vector3(0f, 300f, 0f), Quaternion.identity);
            model.hideFlags = HideFlags.HideAndDontSave;

            try
            {
                Animator animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BattleEditorUtility.ControllerPath);
                animator.Rebind();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Quaternion rest = hips.rotation;
                Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                float held = spine.position.y - FighterAnimComponent.IdleDrop;
                string[] state = prefix.Split('_');
                animator.SetFloat(state[0] + FighterAnimComponent.StanceSuffix, stance);
                animator.Play(state.Length > 1 ? prefix : prefix + FighterAnimComponent.IdleSuffix, 1, normalizedTime);
                animator.Update(0f);

                if (_weapon != null)
                    Object.Instantiate(_weapon, animator.GetBoneTransform(HumanBodyBones.RightHand).Find("RightHandSocket"), false);

                if (isHeld)
                    FighterAnimComponent.HoldChest(model.transform, hips, rest, new[] { spine, animator.GetBoneTransform(HumanBodyBones.Chest),
                        animator.GetBoneTransform(HumanBodyBones.UpperChest) }, 1f);

                // As FighterAnimComponent.HoldUpperBody has it in the game (the feet are not planted back here).
                if (isHeld)
                    animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.up * (held - spine.position.y);

                return Shoot(animator, null, camsPath, outFolder, width, height);
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        private static BodyPose FromWeapon(string[] parts)
        {
            WeaponDefinition weapon = DungeonWeaponLibrary.Find(DungeonWeaponLibrary.CreateAll(), parts[1]);
            BodyPose pose = parts.Length > 2 ? weapon.IdleBreath : weapon.Idle;

            if (!weapon.Stance.HasValue)
                return pose;

            BodyPose stance = weapon.Stance.Value;
            pose.Hips = stance.Hips;
            pose.HipsEuler = stance.HipsEuler;
            pose.LeftFoot = stance.LeftFoot;
            pose.RightFoot = stance.RightFoot;
            pose.LeftFootEuler = stance.LeftFootEuler;
            pose.RightFootEuler = stance.RightFootEuler;
            pose.LeftKnee = stance.LeftKnee;
            pose.RightKnee = stance.RightKnee;

            return pose;
        }

        private static BodyPose FromFile(string path)
        {
            Dictionary<string, float[]> values = File.ReadAllLines(path).Where(line => line.Trim().Length > 0 && !line.StartsWith("#"))
                .ToDictionary(line => line.Split(' ')[0], line => line.Split(' ').Skip(1).Where(part => part.Length > 0).Select(Parse).ToArray());

            Vector3 V(string key) => values.TryGetValue(key, out float[] v) ? new Vector3(v[0], v[1], v[2]) : Vector3.zero;
            float S(string key) => values.TryGetValue(key, out float[] v) ? v[0] : 0f;

            BodyPose pose = new BodyPose
            {
                Hips = V("hips"), HipsEuler = V("hipsEuler"), Spine = V("spine"), Head = V("head"),
                LeftFoot = V("leftFoot"), RightFoot = V("rightFoot"), LeftFootEuler = V("leftFootEuler"), RightFootEuler = V("rightFootEuler"),
                LeftKnee = V("leftKnee"), RightKnee = V("rightKnee"),
                HasHands = true, OffSocket = WeaponSocket.LeftHand, MainOpen = S("mainOpen"), OffOpen = S("offOpen"), Edge = V("edge"), Lean = S("lean")
            };
            pose.Main = new HandPose(V("main"), V("mainForward"), V("mainUp")) { Elbow = V("mainElbow"), ElbowWeight = values.ContainsKey("mainElbow") ? 1f : 0f };
            if (values.ContainsKey("thumb"))
                BattlePoseRig.TurnGrip(ref pose, V("thumb"), V("knuckles"));

            pose.Off = new HandPose(V("off"), V("offForward"), V("offUp")) { Elbow = V("offElbow"), ElbowWeight = values.ContainsKey("offElbow") ? 1f : 0f };

            return pose;
        }

        private static float Parse(string text)
        {
            return float.Parse(text, CultureInfo.InvariantCulture);
        }

        private static string F(Vector3 v)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:F3} {1:F3} {2:F3}", v.x, v.y, v.z);
        }
    }
}
