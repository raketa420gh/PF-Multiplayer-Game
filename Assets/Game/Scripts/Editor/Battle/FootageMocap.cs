using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Scripts.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// Whole-body motions measured off footage: the joints of every frame, triangulated from the calibrated camera views
    /// of the reference videos (wiki page pipelines/weapon-animations), go onto the model as hips, spine, head, feet,
    /// knees, elbows and hands. Nothing of a pose is authored here.
    internal static class FootageMocap
    {
        [Serializable]
        private sealed class MocapFile
        {
            public string prefab;
            /// How far the fist is from the butt of the weapon, metres.
            public float grip;
            /// The length of the weapon in the footage, butt to tip: its model here may be another length.
            public float length;
            public string[] joints;
            public MocapMotion[] motions;
        }

        [Serializable]
        private sealed class MocapMotion
        {
            public string id;
            public int frames;
            /// Frames x joints x (x, y, z): the model's space, metres.
            public float[] data;
        }

        private sealed class Bind
        {
            public Vector3 Hips;
            public Vector3 Thighs;
            public Vector3 Skull;
            public Vector3[] Feet;
            public float[] FootYaws;
        }

        private const int Layer = 31;
        /// The ankle of a planted foot and how far its toe tip points under the level, as the footage marks have them.
        private const float AnkleHeight = 0.09f;
        private const float PlantedPitch = -19f;
        private const float PalmOffset = 0.14f;
        private const float FreeHandOpen = 0.55f;

        /// Renders frames of the motions from the cameras of the footage: shots "a1:0,10,43|rip:27" ("a1:*" = every frame),
        /// views "front=c_0_1.63_3.46_0_1.09_0_54.2,side=c_...,fp=fp_58.7" (c = position, look-at, fov; fp = the player's eyes,
        /// fov, in a call without other views). Files {folder}/{motion}_{view}_{frame}.png.
        public static string Render(string path, string folder, string shots, string views, int size)
        {
            MocapFile file = JsonUtility.FromJson<MocapFile>(File.ReadAllText(path));
            Directory.CreateDirectory(folder);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BattleEditorUtility.PrefabsFolder}/{file.prefab}.prefab");
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.02f, 0f);
            floor.transform.localScale = new Vector3(3f, 0.04f, 3f);
            List<GameObject> stage = new List<GameObject> { floor, new GameObject("Camera"), SwingPreview.CreateLight(1.3f, 160f), SwingPreview.CreateLight(0.7f, -40f) };
            bool asyncCompile = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            int count = 0;

            try
            {
                foreach (GameObject item in stage)
                {
                    item.hideFlags = HideFlags.HideAndDontSave;
                    item.layer = Layer;
                }

                Camera camera = stage[1].AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.32f, 0.36f, 0.42f);
                camera.cullingMask = 1 << Layer;
                camera.nearClipPlane = 0.04f;

                foreach (string shot in shots.Split('|'))
                {
                    MocapMotion motion = Array.Find(file.motions, item => item.id == shot.Split(':')[0]);
                    string list = shot.Split(':')[1];

                    for (int frame = 0; frame < motion.frames; frame++)
                    {
                        if (list != "*" && Array.IndexOf(list.Split(','), frame.ToString()) < 0)
                            continue;

                        // Skinning is evaluated once per editor frame, so every moment gets a rig of its own.
                        using BattlePoseRig rig = new BattlePoseRig();
                        Transform head = rig.Animator.GetBoneTransform(HumanBodyBones.Head);
                        Vector3 eye = head.InverseTransformPoint(BattleAnimationLibrary.Eye);
                        Pose(rig, file, motion, frame);
                        Vector3 eyes = head.TransformPoint(eye);
                        // Skinned once: eye views hide the head, so they go in a call of their own.
                        head.localScale = views.Contains("=fp_") ? Vector3.zero : Vector3.one;
                        Object.Instantiate(prefab, rig.Sockets[(int)WeaponSocket.RightHand], false).hideFlags = HideFlags.HideAndDontSave;

                        foreach (Transform child in rig.Animator.GetComponentsInChildren<Transform>(true))
                            child.gameObject.layer = Layer;

                        foreach (string view in views.Split(','))
                        {
                            string[] parts = view.Split('=')[1].Split('_');
                            float[] v = Array.ConvertAll(parts[1..], s => float.Parse(s, CultureInfo.InvariantCulture));
                            // "fp_58.7": the eyes of the player, which ride with the head and look where the player looks.
                            bool isEye = parts[0] == "fp";
                            camera.fieldOfView = v[^1];

                            if (isEye)
                                camera.transform.SetPositionAndRotation(eyes, Quaternion.identity);
                            else
                            {
                                camera.transform.position = new Vector3(v[0], v[1], v[2]);
                                camera.transform.LookAt(new Vector3(v[3], v[4], v[5]));
                            }

                            // The first render of an editor session comes out empty.
                            for (int pass = count > 0 ? 1 : 0; pass < 2; pass++)
                                SwingPreview.Render(camera, isEye ? size * 16 / 9 : size, size, $"{folder}/{motion.id}_{view.Split('=')[0]}_{frame}.png");

                            count++;
                        }
                    }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncCompile;

                foreach (GameObject item in stage)
                    Object.DestroyImmediate(item);
            }

            return $"{count} renders";
        }

        /// Puts a frame on the rig and returns it as the humanoid pose a clip would hold.
        private static HumanPose Pose(BattlePoseRig rig, MocapFile file, MocapMotion motion, int frame)
        {
            Animator animator = rig.Animator;
            Bind bind = Read(animator);
            Vector3 Joint(string name) => Point(file, motion, frame, name);

            Vector3 trunk = (Joint("neck") - Joint("pel")).normalized;
            Quaternion hips = Frame(Joint("rhip") - Joint("lhip"), Vector3.Slerp(Vector3.up, trunk, 0.5f));
            Quaternion chest = Frame(Joint("rsh") - Joint("lsh"), Vector3.SlerpUnclamped(Vector3.up, trunk, 1.5f));
            Quaternion head = Quaternion.FromToRotation(chest * (bind.Skull - animator.GetBoneTransform(HumanBodyBones.Neck).position), Joint("head") - Joint("neck"));
            Vector3 haft = (Joint("wt") - Joint("wb")).normalized;
            Vector3 forearm = (Joint("rwr") - Joint("rel")).normalized;
            Vector3 offForearm = (Joint("lwr") - Joint("lel")).normalized;
            // A hand that holds nothing keeps its forearm unturned: the thumb is on the side of the upper arm.
            Vector3 thumb = Vector3.ProjectOnPlane(Joint("lsh") - Joint("lel") + chest * Vector3.forward * 0.3f, offForearm).normalized;

            BodyPose pose = new BodyPose
            {
                Hips = Joint("pel") + hips * (bind.Hips - bind.Thighs) - bind.Hips,
                HipsEuler = hips.eulerAngles,
                Spine = Split(chest * Quaternion.Inverse(hips), 3),
                Head = Split(head, 2),
                LeftFoot = Foot(Joint("lan"), bind.Feet[0]),
                RightFoot = Foot(Joint("ran"), bind.Feet[1]),
                LeftFootEuler = FootTurn(Joint("ltoe") - Joint("lan"), bind.FootYaws[0]),
                RightFootEuler = FootTurn(Joint("rtoe") - Joint("ran"), bind.FootYaws[1]),
                LeftKnee = Vector3.ProjectOnPlane(Joint("lkn") - Joint("lhip"), Joint("lan") - Joint("lhip")),
                RightKnee = Vector3.ProjectOnPlane(Joint("rkn") - Joint("rhip"), Joint("ran") - Joint("rhip")),
                HasHands = true,
                Main = new HandPose(Joint("wb") + haft * file.grip, haft, forearm) { Elbow = Joint("rel"), ElbowWeight = 1f },
                Off = new HandPose(Joint("lwr") + offForearm * PalmOffset, thumb, offForearm) { Elbow = Joint("lel"), ElbowWeight = 1f },
                OffSocket = WeaponSocket.LeftHand,
                // The wrist gives half of what the haft stands off square to the forearm, the palm lets it lie over for the rest.
                Lean = Mathf.Clamp((90f - Vector3.Angle(haft, forearm)) * 0.5f, -15f, 40f),
                OffOpen = FreeHandOpen
            };

            rig.SetPalm(0f, 0f);
            rig.Apply(pose);
            HumanPose human = rig.Capture();

            for (int i = 0; i < human.muscles.Length; i++)
            {
                if (HumanTrait.MuscleName[i].EndsWith("Stretched"))
                    human.muscles[i] = Mathf.LerpUnclamped(-0.8f, 0.4f, HumanTrait.MuscleName[i].StartsWith("Left") ? pose.OffOpen : pose.MainOpen);
            }

            // What is seen is what a clip can hold: the pose goes through the muscles.
            rig.GetHands(human);

            return human;
        }

        private static Bind Read(Animator animator)
        {
            Vector3 Position(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;

            return new Bind
            {
                Hips = Position(HumanBodyBones.Hips),
                Thighs = (Position(HumanBodyBones.LeftUpperLeg) + Position(HumanBodyBones.RightUpperLeg)) * 0.5f,
                Skull = Position(HumanBodyBones.Head) + new Vector3(0f, 0.09f, 0.03f),
                Feet = new[] { Position(HumanBodyBones.LeftFoot), Position(HumanBodyBones.RightFoot) },
                FootYaws = new[]
                {
                    Yaw(Position(HumanBodyBones.LeftToes) - Position(HumanBodyBones.LeftFoot)),
                    Yaw(Position(HumanBodyBones.RightToes) - Position(HumanBodyBones.RightFoot))
                }
            };
        }

        private static Vector3 Point(MocapFile file, MocapMotion motion, int frame, string name)
        {
            int index = (Mathf.Clamp(frame, 0, motion.frames - 1) * file.joints.Length + Array.IndexOf(file.joints, name)) * 3;

            return new Vector3(motion.data[index], motion.data[index + 1], motion.data[index + 2]);
        }

        /// The turn from the model's own axes to ones with this right side and this way up.
        private static Quaternion Frame(Vector3 right, Vector3 up)
        {
            Vector3 forward = Vector3.Cross(right, up).normalized;

            return Quaternion.LookRotation(forward, Vector3.Cross(forward, right));
        }

        /// Euler angles that the rig cuts into this many equal steps: together the steps make the whole turn.
        private static Vector3 Split(Quaternion turn, int steps)
        {
            Vector3 euler = Quaternion.Slerp(Quaternion.identity, turn, 1f / steps).eulerAngles;

            return new Vector3(Mathf.DeltaAngle(0f, euler.x), Mathf.DeltaAngle(0f, euler.y), Mathf.DeltaAngle(0f, euler.z)) * steps;
        }

        private static Vector3 Foot(Vector3 ankle, Vector3 bind)
        {
            return new Vector3(ankle.x - bind.x, Mathf.Max(ankle.y - AnkleHeight, 0f), ankle.z - bind.z);
        }

        private static Vector3 FootTurn(Vector3 toe, float bindYaw)
        {
            float pitch = Mathf.Asin(toe.normalized.y) * Mathf.Rad2Deg - PlantedPitch;

            return (Quaternion.Euler(0f, Yaw(toe), 0f) * Quaternion.Euler(-pitch, 0f, 0f) * Quaternion.Euler(0f, -bindYaw, 0f)).eulerAngles;
        }

        private static float Yaw(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }
    }
}
