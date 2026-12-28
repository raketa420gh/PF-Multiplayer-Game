using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Scripts.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// Whole-body motions measured off footage: the skeleton of every frame, solved from the marks on the calibrated camera
    /// views of the reference videos (wiki page pipelines/weapon-animations), goes onto the model as hips, spine, head, feet,
    /// knees, elbows and hands. Nothing of a pose is authored here.
    internal static partial class FootageMocap
    {
        [Serializable]
        private sealed class MocapFile
        {
            public string prefab;
            /// "none": the main fist slides along the haft too, MocapMotion.hands.r says where it is (MainAt); else it holds the grip.
            public string hand;
            /// How far the fist is from the butt of the weapon, metres.
            public float grip;
            /// The length of the weapon in the footage, butt to tip: its model here may be another length.
            public float length;
            /// How deep in the palm the haft sits, metres from the wrist (WeaponDefinition.PalmDepth), and how far the fingers stay open around it.
            public float palmDepth;
            public float open;
            /// Degrees the footage character's line from the pelvis to the neck is turned forward to stand as the model's.
            public float lean;
            public string[] joints;
            public MocapMotion[] motions;
            /// Set for the game's clips: the pelvis is turned this way off the model's axes and stands that far off its bind
            /// place, whatever the footage's does (the legs layer has it so), and the spine takes the rest of the chest's turn.
            [NonSerialized]
            public Quaternion? Pelvis;
            [NonSerialized]
            public Vector3 HipsOffset;
            /// The weapon has an edge (weapon.json "edged"): the hand turns about the haft so that it leads the cut.
            [NonSerialized]
            public bool IsEdged;
            /// How many faces of the head may lead the blow (weapon.json "faces": 2 for a hammer): only a weapon on a way of its own
            /// (FootageRail) is turned by it.
            [NonSerialized]
            public int Faces;
            /// The fists keep the grip of the rest on the haft and the fingers close round it (weapon.json "wrap": the radius of
            /// the haft, metres; 0 = the hold is the capture's): only for a weapon on a way of its own (FootageRail).
            [NonSerialized]
            public float Wrap;
            /// The haft is held square in tight fists (weapon.json "fist"): how much it may lie aslant for nothing and how much more costs
            /// one unit, degrees; the fingers lie close together, the thumb over them. Null = Polish's own numbers and the fingers as they close.
            public float[] Fist;
            /// The cap of the aim trim, degrees (weapon.json "maxAim", else MaxAim of FootageClips).
            [NonSerialized]
            public float AimLimit;
            /// How far from the butt the main fist may slide (weapon.json "maxSlide", else MaxSlide of FootageRail), metres.
            [NonSerialized]
            public float SlideLimit;
            /// How far behind its shoulder the off fist may hold the haft (weapon.json "offBehind"; 0 = as captured), metres.
            [NonSerialized]
            public float OffBehind;
        }

        [Serializable]
        private sealed class EdgeFile
        {
            public bool edged;
            public int faces;
            public Lunge[] lunge;
            public float maxAim;
            public float wrap;
            public float[] fist;
            public float maxSlide;
            public float offBehind;
            /// The length of the model where it is not the footage's, metres.
            public float modelLength;
            /// Ids of the motions that strike with the point: the crosshair is met by the end of the weapon, not by any part of it.
            public string[] thrusts;
            /// Ids of the motions that strike with the back end.
            public string[] back;
        }

        /// weapon.json "lunge": [{"id": "rip", "deg": 18}] - the trunk of that motion leans this much further forward over its
        /// hit, where the footage's strike lands closer than the game's reach (the pelvis of the game's clips stays put).
        [Serializable]
        private sealed class Lunge
        {
            public string id;
            public float deg;
        }

        /// A hand that is on the haft on some frames (build.py "onhaft"): how far on, 0..1, and where the middle of its fist is,
        /// metres from the butt.
        [Serializable]
        private sealed class HandTrack
        {
            public float[] on;
            public float[] at;
        }

        [Serializable]
        private sealed class Hands
        {
            public HandTrack l;
            public HandTrack r;
        }

        [Serializable]
        private sealed class MocapMotion
        {
            public string id;
            public int frames;
            /// Frames x joints x (x, y, z): the model's space, metres.
            public float[] data;
            public Hands hands;
            /// Degrees (pitch, yaw) the whole upper body of the motion is turned about the pelvis to put the weapon on the
            /// crosshair at the peak (FootageClips: the aim trim); the legs stay.
            [NonSerialized]
            public Vector2 Aim;
            /// The motion strikes with the point (weapon.json "thrusts").
            [NonSerialized]
            public bool IsThrust;
            /// The blow lands with the back end of the weapon (weapon.json "back"): a staff turned over in the hands.
            [NonSerialized]
            public bool IsBack;
            /// The elbow swing of the frame last posed (Swing), which the next frame starts its search from.
            [NonSerialized]
            public Vector2 Swing;
            [NonSerialized]
            public int SwingFrame = -2;
            [NonSerialized]
            public Vector2 Twist;
            /// The footage frames the hitbox is on (motions.json): the first and the one after the last; null when not known.
            [NonSerialized]
            public int[] Hit;
            /// Extra forward lean of the trunk at the hit, degrees (weapon.json "lunge").
            [NonSerialized]
            public float Lunge;
        }

        private sealed class Bind
        {
            public Vector3 Hips;
            public Vector3 Thighs;
            public Vector3 Neck;
            public Vector3 Skull;
            public float UpperArm;
            public float Forearm;
            public Vector3[] Feet;
            public float[] FootYaws;
            /// World rotations of the upper arm, the forearm and the hand in the bind pose: left, right.
            public Quaternion[][] Arms;
            /// Local rotations of the collar bones in the bind pose: left, right.
            public Quaternion[] Collars;
        }

        /// How the main hand sits on the haft through a motion: where its knuckles face around the haft, and how far the
        /// haft is laid over in the fist. The haft is round, so the footage does not say; the wrist and the forearm do.
        private sealed class Plan
        {
            public Vector3[] Knuckles;
            public float[] Leans;
            /// The same for the off hand on the frames it is on the haft (zero knuckles: it is free).
            public Vector3[] OffKnuckles;
            public float[] OffLeans;
            /// How far its elbow is swung off the footage's (Swing).
            public float[] OffSwings;
        }

        private const int Layer = 31;
        /// The ankle of a planted foot and how far its toe tip points under the level, as the solved skeleton has them (fit.py).
        private const float AnkleHeight = 0.09f;
        private const float PlantedPitch = -29f;
        private const float FreeHandOpen = 0.55f;
        /// The fist is put back on the haft while it is further off than this, at most this many times.
        private const float GripMiss = 0.003f;
        private const int GripPasses = 3;
        /// How much of the trunk's lean the pelvis takes, and how far the chest goes past it: the spine bends on the way up.
        private const float HipsShare = 0.35f;
        private const float ChestShare = 1.25f;
        /// A raised arm lifts its shoulder joint: only this part of the shoulder line's tilt is the chest rolling.
        private const float ShrugShare = 0.5f;
        /// How much of the chest's turn the head takes: the face stays on the target.
        private const float HeadFollow = 0.25f;
        /// The rig turns a collar toward the hand further than the collar's muscles go: this much of the turn is kept.
        private const float CollarShare = 0.5f;
        private const int RollSamples = 36;
        private const float RollInertia = 2f;
        /// What laying the haft over by one step of s_leans between two frames costs: the wrist does not flick.
        private const float LeanInertia = 1.5f;
        /// What turning the forearm about itself costs against bending the wrist. A forearm wrung far shows as a twist at the
        /// elbow (the user, 2026-12-20, mace attack 1 frame 42 in first person): the fist rolls round the haft instead.
        private const float ForearmTwistCost = 4f;
        private const float RestLean = 15f;
        /// Elbow swings tried (Swing), degrees, and how far past the arm's range is let be.
        private const float SwingStep = 5f;
        private const float MaxSwing = 120f;
        private const float SwingSlack = 0.02f;
        /// A step of the upper arm's twist muscle between two frames past which Swing looks for an elbow that keeps it.
        private const float MaxTwistStep = 0.3f;
        /// How far an off elbow on the haft swings off the footage's for a cost of 1 (its square counts).
        private const float OffSwingCost = 45f;
        /// Where along the blade from the fist the strike point of an edge check sits, and how fast (of the fastest frame)
        /// the blade must go for its edge to count (BattleContentBuilder.CheckSwing).
        private const float StrikeShare = 0.75f;
        private const float EdgeUnderWay = 0.4f;
        /// What a knuckle line (the edge) square to where the blade cuts costs against the forearm and the wrist (PlanHand), and
        /// how far the strike point has to go over two frames for the edge to be priced: a slow windup may turn the hand as it likes.
        private const float EdgeCost = 200f;
        private const float EdgeTravel = 0.05f;
        private const int EdgeMargin = 2;
        /// What the off hand's knuckles facing away from where the footage has them cost, per (1 - cos) of the angle.
        private const float SeenCost = 6f;

        private static readonly float[] s_leans = { 0f, 12f, 24f, 36f, 48f, 60f };
        /// The off hand on a haft lays it over either way: its fist does not hold the weapon at a set slant.
        private static readonly float[] s_offLeans = { -60f, -30f, 0f, 30f, 60f };
        private static readonly float[] s_offSwings = { -90f, -60f, -30f, 0f, 30f, 60f, 90f };
        /// The muscles of an arm whose range an elbow swing keeps (Swing): right, left.
        private static readonly int[][] s_armMuscles = Array.ConvertAll(new[] { "Right", "Left" }, side => Array.ConvertAll(
            new[] { " Arm Twist In-Out", " Arm Down-Up", " Arm Front-Back", " Forearm Twist In-Out", " Hand Down-Up", " Hand In-Out" }, name => Array.IndexOf(HumanTrait.MuscleName, side + name)));
        /// The joints of the pelvis and the legs: an aim trim does not turn them.
        private static readonly string[] s_legJoints = { "pel", "rhip", "lhip", "rkn", "lkn", "ran", "lan", "rtoe", "ltoe" };
        private static readonly string[] s_handMuscles = { "Right Forearm Twist In-Out", "Right Hand Down-Up", "Right Hand In-Out", "Right Arm Twist In-Out", "Left Forearm Twist In-Out", "Left Hand Down-Up", "Left Hand In-Out", "Left Arm Twist In-Out" };

        /// Renders frames of the motions from the cameras of the footage: shots "a1:0,10,43|rip:27" ("a1:*" = every frame),
        /// views "front=c_0_1.63_3.46_0_1.09_0_54.2,side=c_...,fp=fp_58.7" (c = position, look-at, fov; fp = the player's eyes,
        /// fov, in a call without other views; "fp_58.7_dx_dy_dz_pitch_yaw" = the eyes of the footage instead: that far from the
        /// middle of the skull, looking that far down and aside). Files {folder}/{motion}_{view}_{frame}.png.
        public static string Render(string path, string folder, string shots, string views, int size)
        {
            MocapFile file = Load(path);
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
                    Plan plan = PlanHand(file, motion);

                    for (int frame = 0; frame < motion.frames; frame++)
                    {
                        if (list != "*" && Array.IndexOf(list.Split(','), frame.ToString()) < 0)
                            continue;

                        // Skinning is evaluated once per editor frame, so every moment gets a rig of its own.
                        using BattlePoseRig rig = new BattlePoseRig();
                        Transform head = rig.Animator.GetBoneTransform(HumanBodyBones.Head);
                        Bind bind = Read(rig.Animator);
                        Vector3 eye = head.InverseTransformPoint(BattleAnimationLibrary.Eye);
                        Vector3 skull = head.InverseTransformPoint(bind.Skull);
                        Pose(rig, bind, file, motion, frame, plan, out _);
                        Vector3 eyes = head.TransformPoint(eye);
                        Vector3 middle = head.TransformPoint(skull);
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
                            camera.fieldOfView = isEye ? v[0] : v[^1];

                            if (isEye && v.Length > 1)
                                camera.transform.SetPositionAndRotation(middle + new Vector3(v[1], v[2], v[3]), Quaternion.Euler(v[4], v[5], 0f));
                            else if (isEye)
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

        /// Writes what the body does on every frame of every motion to {folder}/measure_{motion}.txt and returns the worst of it:
        /// muscles past their range before they are clamped (a joint bent or turned further than a person's), the grip off its
        /// place after, jumps from frame to frame.
        public static string Measure(string path, string folder)
        {
            MocapFile file = Load(path);
            Directory.CreateDirectory(folder);
            StringBuilder summary = new StringBuilder();
            int[] hand = Array.ConvertAll(s_handMuscles, name => Array.IndexOf(HumanTrait.MuscleName, name));
            int[] offArm = Enumerable.Range(0, BattleAnimationBuilder.BodyMuscleCount).Where(i => new[] { "Left Shoulder", "Left Arm", "Left Forearm", "Left Hand" }.Any(HumanTrait.MuscleName[i].StartsWith)).ToArray();

            foreach (MocapMotion motion in file.motions)
            {
                Plan plan = PlanHand(file, motion);
                using BattlePoseRig rig = new BattlePoseRig();
                Bind bind = Read(rig.Animator);
                Animator animator = rig.Animator;
                StringBuilder table = new StringBuilder("frame lean twist wristUp wristIn armTwist elbowR elbowL kneeR kneeL gripMiss trunk maxMuscle muscle step stepMuscle elbowTwist offOn offMiss elbowTwistL offLean twistL wristUpL wristInL armTwistL swingR swingL\n");
                float[] previous = null, offPrevious = null;
                // The off fist off the haft (where the hand is on it in full), the elbows' twist steps (right, left), the off
                // arm's muscles and their steps while its hand is on the haft.
                float[] worst = new float[8];
                int[] at = new int[8];
                Vector2 twists = Vector2.zero;
                bool isOnHaft = false;
                string[] names = new string[8];
                Vector3[] strikes = new Vector3[motion.frames];
                Quaternion[] turns = new Quaternion[motion.frames];

                for (int frame = 0; frame < motion.frames; frame++)
                {
                    BodyPose pose = Body(rig, bind, file, motion, frame, plan.Leans[frame], out Vector3 grip);
                    (Vector3, float, float) off = (plan.OffKnuckles[frame], plan.OffLeans[frame], plan.OffSwings[frame]);
                    Vector2 swing = Swing(rig, bind, file, motion, frame, pose, grip, plan.Knuckles[frame], off);
                    Arms(rig, bind, file, motion, frame, pose, grip, plan.Knuckles[frame], swing, off);
                    HumanPose raw = rig.Capture();
                    float[] muscles = (float[])raw.muscles.Clone();
                    Pose(rig, bind, file, motion, frame, plan, out grip);
                    Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
                    strikes[frame] = socket.TransformPoint(0f, 0f, (file.length - file.grip) * StrikeShare);
                    turns[frame] = socket.rotation;
                    Vector3 Position(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
                    float Bend(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c) => 180f - Vector3.Angle(Position(a) - Position(b), Position(c) - Position(b));
                    int muscle = 0;
                    int stepMuscle = 0;
                    float step = 0f;

                    for (int i = 1; i < BattleAnimationBuilder.BodyMuscleCount; i++)
                    {
                        if (Mathf.Abs(muscles[i]) > Mathf.Abs(muscles[muscle]))
                            muscle = i;

                        if (previous == null || Mathf.Abs(muscles[i] - previous[i]) <= step)
                            continue;

                        step = Mathf.Abs(muscles[i] - previous[i]);
                        stepMuscle = i;
                    }

                    previous = muscles;
                    float[] values = { Mathf.Abs(muscles[muscle]), Vector3.Distance(rig.Sockets[(int)WeaponSocket.RightHand].position, grip), step };
                    int[] which = { muscle, muscle, stepMuscle };

                    for (int i = 0; i < values.Length; i++)
                    {
                        if (values[i] <= worst[i])
                            continue;

                        worst[i] = values[i];
                        at[i] = frame;
                        names[i] = HumanTrait.MuscleName[which[i]];
                    }

                    Vector3 trunk = Position(HumanBodyBones.Neck) - Position(HumanBodyBones.Hips);
                    float on = OffOn(motion, frame);
                    float offMiss = on > 0f ? OffMiss(file, motion, frame, socket.position + socket.forward * (MainAt(file, motion, frame) - file.grip), socket.forward, rig.Sockets[(int)WeaponSocket.LeftHand].position).magnitude : 0f;
                    Vector2 elbows = new Vector2(ElbowTwist(animator, bind, 1), ElbowTwist(animator, bind, 0));
                    int offMuscle = offArm.OrderByDescending(i => Mathf.Abs(muscles[i])).First();
                    int offStep = offArm.OrderByDescending(i => frame > 0 ? Mathf.Abs(muscles[i] - offPrevious[i]) : 0f).First();
                    float[] offs = { on >= 0.99f ? offMiss : 0f, frame > 0 ? Mathf.Abs(Mathf.DeltaAngle(twists.x, elbows.x)) : 0f, frame > 0 ? Mathf.Abs(Mathf.DeltaAngle(twists.y, elbows.y)) : 0f,
                        on > 0f ? Mathf.Abs(muscles[offMuscle]) : 0f, on > 0f && frame > 0 ? Mathf.Abs(muscles[offStep] - offPrevious[offStep]) : 0f };
                    int[] offWhich = { 0, 0, 0, offMuscle, offStep };
                    isOnHaft |= on > 0f;
                    twists = elbows;
                    offPrevious = muscles;

                    for (int i = 0; i < offs.Length; i++)
                    {
                        if (offs[i] <= worst[3 + i])
                            continue;

                        worst[3 + i] = offs[i];
                        at[3 + i] = frame;
                        names[3 + i] = HumanTrait.MuscleName[offWhich[i]];
                    }

                    table.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1:F0} {2:F2} {3:F2} {4:F2} {5:F2} {6:F0} {7:F0} {8:F0} {9:F0} {10:F3} {11:F1} {12:F2} {13} {14:F2} {15} {16:F1} {17:F2} {18:F3} {19:F1} {20:F0} {21:F2} {22:F2} {23:F2} {24:F2} {25:F0} {26:F0}", frame, plan.Leans[frame],
                        muscles[hand[0]], muscles[hand[1]], muscles[hand[2]], muscles[hand[3]],
                        Bend(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand), Bend(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                        Bend(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot), Bend(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                        values[1], Mathf.Atan2(trunk.z, trunk.y) * Mathf.Rad2Deg, values[0], HumanTrait.MuscleName[muscle].Replace(' ', '_'), step, HumanTrait.MuscleName[stepMuscle].Replace(' ', '_'), elbows.x,
                        on, offMiss, elbows.y, plan.OffLeans[frame], muscles[hand[4]], muscles[hand[5]], muscles[hand[6]], muscles[hand[7]], swing.x, swing.y));
                }

                float[] edges = EdgeLeans(strikes, turns);
                int edgeAt = Array.IndexOf(edges, edges.Max());
                File.WriteAllText($"{folder}/measure_{motion.id}.txt", table.ToString());
                File.WriteAllText($"{folder}/edge_{motion.id}.txt", string.Join("\n", edges.Select((edge, frame) => string.Format(CultureInfo.InvariantCulture, "{0} {1:F0}", frame, edge))));
                summary.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}: muscle {1:F2} ({2}) @{3} | grip off {4:F3} m @{5} | muscle step {6:F2} ({7}) @{8} | edge off the cut {9:F0} deg @{10}",
                    motion.id, worst[0], names[0], at[0], worst[1], at[1], worst[2], names[2], at[2], edges[edgeAt], edgeAt));

                if (isOnHaft)
                    summary.Insert(summary.Length - Environment.NewLine.Length, string.Format(CultureInfo.InvariantCulture, " | off fist {0:F1} mm @{1} | elbow twist step R {2:F0} deg @{3}, L {4:F0} deg @{5} | off arm muscle {6:F2} ({7}) @{8}, step {9:F2} ({10}) @{11}",
                        worst[3] * 1000f, at[3], worst[4], at[4], worst[5], at[5], worst[6], names[6], at[6], worst[7], names[7], at[7]));
            }

            return summary.ToString();
        }

        /// The capture with the weapon's own file beside it: whether the weapon has an edge.
        private static MocapFile Load(string path)
        {
            MocapFile file = JsonUtility.FromJson<MocapFile>(File.ReadAllText(path));
            string weapon = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path) ?? "", "weapon.json");
            string list = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path) ?? "", "motions.json");
            EdgeFile own = File.Exists(weapon) ? JsonUtility.FromJson<EdgeFile>(File.ReadAllText(weapon)) : new EdgeFile();
            file.IsEdged = own.edged;
            file.Faces = own.faces;
            file.Wrap = own.wrap;
            file.Fist = own.fist;
            file.SlideLimit = own.maxSlide > 0f ? own.maxSlide : MaxSlide;
            file.OffBehind = own.offBehind;
            file.length = own.modelLength > 0f ? own.modelLength : file.length;
            file.AimLimit = own.maxAim > 0f ? own.maxAim : MaxAim;
            MotionEntry[] entries = File.Exists(list) ? JsonUtility.FromJson<MotionList>("{\"items\":" + File.ReadAllText(list) + "}").items : Array.Empty<MotionEntry>();

            foreach (MocapMotion motion in file.motions)
            {
                motion.Hit = Array.Find(entries, entry => entry.id == motion.id)?.hit;
                motion.Lunge = Array.Find(own.lunge ?? Array.Empty<Lunge>(), lunge => lunge.id == motion.id)?.deg ?? 0f;
                motion.IsThrust = Array.IndexOf(own.thrusts ?? Array.Empty<string>(), motion.id) >= 0;
                motion.IsBack = Array.IndexOf(own.back ?? Array.Empty<string>(), motion.id) >= 0;
            }

            return file;
        }

        /// Degrees the edge of a blade (the socket's up, the side the knuckles face) is off where the cut carries it, on every
        /// frame on which it travels fast and across itself, as BattleContentBuilder.CheckSwing counts it; 0 on the rest.
        private static float[] EdgeLeans(Vector3[] strikes, Quaternion[] turns)
        {
            float[] leans = new float[strikes.Length];
            float fastest = 0f;

            for (int i = 1; i < strikes.Length - 1; i++)
                fastest = Mathf.Max(fastest, (strikes[i + 1] - strikes[i - 1]).magnitude);

            for (int i = 1; i < strikes.Length - 1; i++)
            {
                Vector3 travel = strikes[i + 1] - strikes[i - 1];
                Vector3 across = Vector3.ProjectOnPlane(travel, turns[i] * Vector3.forward);

                if (travel.magnitude > fastest * EdgeUnderWay && across.magnitude > travel.magnitude * 0.5f)
                    leans[i] = Vector3.Angle(turns[i] * Vector3.up, across);
            }

            return leans;
        }

        /// Degrees a forearm (side 1 right, 0 left) is turned about itself against the upper arm, off how the two lie in the
        /// bind pose: the skin of the elbow wrings by as much.
        private static float ElbowTwist(Animator animator, Bind bind, int side)
        {
            // The humanoid bones of an arm go left, right: the right one is the next.
            Transform upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm + side), lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm + side);
            Quaternion turn = Quaternion.Inverse(Quaternion.Inverse(bind.Arms[side][0]) * bind.Arms[side][1]) * (Quaternion.Inverse(upper.rotation) * lower.rotation);
            Vector3 axis = animator.GetBoneTransform(HumanBodyBones.LeftHand + side).localPosition.normalized;

            return Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), axis), turn.w) * Mathf.Rad2Deg);
        }

        /// Finds how the main hand turns around the haft through the motion: on every frame each way the knuckles can face, at
        /// each lean of the haft in the palm, is tried on the model and priced by what the forearm and the wrist have to do for
        /// it; the path that is easy all the way and neither turns nor lays the haft over in a jump is taken.
        private static Plan PlanHand(MocapFile file, MocapMotion motion)
        {
            using BattlePoseRig rig = new BattlePoseRig();
            Bind bind = Read(rig.Animator);
            Plan plan = new Plan { Knuckles = new Vector3[motion.frames], Leans = new float[motion.frames], OffKnuckles = new Vector3[motion.frames], OffLeans = new float[motion.frames], OffSwings = new float[motion.frames] };
            PlanSide(rig, bind, file, motion, plan, false);

            // The off hand on the haft goes the same way, the main hand as planned: it costs by as much as the hand is on.
            if (Enumerable.Range(0, motion.frames).Any(frame => OffOn(motion, frame) > 0f))
                PlanSide(rig, bind, file, motion, plan, true);

            return plan;
        }

        private static void PlanSide(BattlePoseRig rig, Bind bind, MocapFile file, MocapMotion motion, Plan plan, bool isOff)
        {
            int[] hand = Array.ConvertAll(new[] { " Forearm Twist In-Out", " Hand Down-Up", " Hand In-Out", " Arm Twist In-Out", " Arm Down-Up", " Arm Front-Back" },
                name => Array.IndexOf(HumanTrait.MuscleName, (isOff ? "Left" : "Right") + name));
            float[] steps = isOff ? s_offLeans : s_leans;
            // The off hand's elbow is planned with its grip (Swing would wring the wrist round a grip planned without it).
            float[] swings = isOff ? s_offSwings : new[] { 0f };
            int poses = steps.Length * swings.Length;
            int states = poses * RollSamples;
            float[][] costs = new float[motion.frames][];
            Vector3[] hafts = new Vector3[motion.frames];
            Vector3[] zeros = new Vector3[motion.frames];
            // The off hand's knuckles face from where the footage has its wrist to its fist on the haft.
            Vector3[] cuts = isOff ? Array.ConvertAll(Enumerable.Range(0, motion.frames).ToArray(), frame => Seen(file, motion, frame)) : file.IsEdged ? Cuts(file, motion) : null;

            for (int frame = 0; frame < motion.frames; frame++)
            {
                hafts[frame] = (Point(file, motion, frame, "wt") - Point(file, motion, frame, "wb")).normalized;
                // The direction the turn is counted from is carried along with the haft without turning about it.
                zeros[frame] = frame == 0
                    ? Vector3.ProjectOnPlane(Mathf.Abs(hafts[0].y) < 0.9f ? Vector3.up : Vector3.forward, hafts[0]).normalized
                    : Vector3.ProjectOnPlane(Quaternion.FromToRotation(hafts[frame - 1], hafts[frame]) * zeros[frame - 1], hafts[frame]).normalized;
                costs[frame] = new float[states];
                float weight = isOff ? OffOn(motion, frame) : 1f;

                BodyPose pose = default;
                Vector3 grip = Vector3.zero;

                for (int p = 0; p < poses && weight > 0f; p++)
                {
                    float lean = steps[p / swings.Length], swing = swings[p % swings.Length];

                    if (!isOff || p == 0)
                        pose = Body(rig, bind, file, motion, frame, isOff ? plan.Leans[frame] : lean, out grip);

                    for (int i = 0; i < RollSamples; i++)
                    {
                        Vector3 knuckles = Quaternion.AngleAxis(i * 360f / RollSamples, hafts[frame]) * zeros[frame];

                        if (isOff)
                            Arms(rig, bind, file, motion, frame, pose, grip, plan.Knuckles[frame], new Vector2(0f, swing), (knuckles, lean, swing));
                        else
                            Arms(rig, bind, file, motion, frame, pose, grip, knuckles);

                        HumanPose human = rig.Capture();
                        float twist = human.muscles[hand[0]];
                        float up = human.muscles[hand[1]];
                        float side = human.muscles[hand[2]];
                        float over = Mathf.Max(0f, Mathf.Abs(twist) - 0.8f) + Mathf.Max(0f, Mathf.Abs(up) - 0.7f) + Mathf.Max(0f, Mathf.Abs(side) - 0.8f);
                        float rest = (lean - RestLean) / 30f;
                        float edge = cuts != null ? (cuts[frame].magnitude - Vector3.Dot(knuckles, cuts[frame])) * (isOff ? SeenCost : EdgeCost) : 0f;
                        // The off arm near the end of a range (the clamp would take the fist off the haft), and the elbow off
                        // where the footage has it.
                        float arm = isOff ? hand.Sum(muscle => Mathf.Max(0f, Mathf.Abs(human.muscles[muscle]) - 0.9f)) : 0f;
                        float swung = swing / OffSwingCost;
                        costs[frame][p * RollSamples + i] = (twist * twist * ForearmTwistCost + up * up * 1.5f + side * side * 0.7f + over * over * 40f + rest * rest * 0.6f + edge + arm * arm * 200f + swung * swung) * weight;
                    }
                }
            }

            int[] path = Path(costs, (from, to) =>
            {
                int lean = to / RollSamples / swings.Length - from / RollSamples / swings.Length, swing = to / RollSamples % swings.Length - from / RollSamples % swings.Length;

                return (1f - Mathf.Cos((to % RollSamples - from % RollSamples) * Mathf.PI * 2f / RollSamples)) * RollInertia * RollSamples + lean * lean * LeanInertia + swing * swing * LeanInertia;
            });
            float[] rolls = new float[motion.frames];
            float[] leans = isOff ? plan.OffLeans : plan.Leans;
            Vector3[] faces = isOff ? plan.OffKnuckles : plan.Knuckles;

            for (int frame = 0; frame < motion.frames; frame++)
            {
                rolls[frame] = path[frame] % RollSamples * 360f / RollSamples;
                leans[frame] = steps[path[frame] / RollSamples / swings.Length];
                plan.OffSwings[frame] = isOff ? swings[path[frame] / RollSamples % swings.Length] : 0f;
            }

            for (int frame = 1; frame < motion.frames; frame++)
                rolls[frame] = rolls[frame - 1] + Mathf.DeltaAngle(rolls[frame - 1], rolls[frame]);

            // The path runs from sample to sample: smoothed, it turns evenly.
            for (int pass = 0; pass < 6; pass++)
            {
                Smooth(rolls);
                Smooth(leans);
                Smooth(plan.OffSwings);
            }

            for (int frame = 0; frame < motion.frames; frame++)
                faces[frame] = Quaternion.AngleAxis(rolls[frame], hafts[frame]) * zeros[frame];
        }

        /// The way from the footage's off wrist to the middle of its fist on the haft, square to the haft.
        private static Vector3 Seen(MocapFile file, MocapMotion motion, int frame)
        {
            Vector3 butt = Point(file, motion, frame, "wb"), haft = (Point(file, motion, frame, "wt") - butt).normalized;

            return Vector3.ProjectOnPlane(OffFist(file, motion, frame, butt + haft * MainAt(file, motion, frame), haft) - Point(file, motion, frame, "lwr"), haft).normalized;
        }

        /// How far the off hand is on the haft on a frame, 0 (free) .. 1.
        private static float OffOn(MocapMotion motion, int frame)
        {
            float[] on = motion.hands?.l?.on;

            return on != null && on.Length > 0 ? on[Mathf.Clamp(frame, 0, on.Length - 1)] : 0f;
        }

        /// Where the middle of the off fist is on the haft held in the main fist at this point, along it: the weapon is
        /// rigid in the fist, so the way along it is the weapon's own metres, not the arm's.
        private static Vector3 OffFist(MocapFile file, MocapMotion motion, int frame, Vector3 grip, Vector3 haft)
        {
            return grip + haft * (motion.hands.l.at[Mathf.Clamp(frame, 0, motion.hands.l.at.Length - 1)] - MainAt(file, motion, frame));
        }

        /// From the off fist to its place on the haft; through sliding hands the haft runs freely, so only the way across it counts.
        private static Vector3 OffMiss(MocapFile file, MocapMotion motion, int frame, Vector3 grip, Vector3 haft, Vector3 fist)
        {
            Vector3 miss = OffFist(file, motion, frame, grip, haft) - fist;

            return file.hand == "none" ? Vector3.ProjectOnPlane(miss, haft) : miss;
        }

        /// Where the middle of the main fist is on the haft, metres from the butt: the weapon's grip point, or where the fist
        /// has slid to when neither hand keeps its place (a spear is thrust through the hands).
        private static float MainAt(MocapFile file, MocapMotion motion, int frame)
        {
            float[] at = file.hand == "none" ? motion.hands?.r?.at : null;

            return at != null && at.Length > 0 ? at[Mathf.Clamp(frame, 0, at.Length - 1)] : file.grip;
        }

        /// Where the blade of an edged weapon cuts on each frame while its hitbox is on (and EdgeMargin frames either side): the
        /// strike point's way across the blade, as long as the weight of the edge check (EdgeLeans); zero where the blade is
        /// slow or goes along itself (a thrust), and outside the hit.
        private static Vector3[] Cuts(MocapFile file, MocapMotion motion)
        {
            Vector3 Strike(int frame)
            {
                Vector3 butt = Point(file, motion, frame, "wb");

                return butt + (Point(file, motion, frame, "wt") - butt).normalized * (file.grip + (file.length - file.grip) * StrikeShare);
            }

            Vector3[] cuts = new Vector3[motion.frames];
            float fastest = 0f;

            int from = Mathf.Max(motion.Hit != null ? motion.Hit[0] - EdgeMargin : 1, 1), to = Mathf.Min(motion.Hit != null ? motion.Hit[1] + EdgeMargin : motion.frames, motion.frames - 1);

            for (int i = from; i < to; i++)
                fastest = Mathf.Max(fastest, (Strike(i + 1) - Strike(i - 1)).magnitude);

            for (int i = from; i < to; i++)
            {
                Vector3 travel = Strike(i + 1) - Strike(i - 1);
                Vector3 across = Vector3.ProjectOnPlane(travel, Point(file, motion, i, "wt") - Point(file, motion, i, "wb"));
                float weight = Mathf.Clamp01((travel.magnitude / fastest - EdgeUnderWay * 0.5f) / (EdgeUnderWay * 0.5f)) * Mathf.Clamp01((travel.magnitude - EdgeTravel * 0.5f) / (EdgeTravel * 0.5f));

                if (across.magnitude > travel.magnitude * 0.5f)
                    cuts[i] = across.normalized * weight;
            }

            return cuts;
        }

        /// The cheapest way through the states of every frame: each state's own cost plus what stepping between states costs.
        private static int[] Path(float[][] costs, Func<int, int, float> step)
        {
            int frames = costs.Length, states = costs[0].Length;
            float[,] steps = new float[states, states];

            for (int from = 0; from < states; from++)
            {
                for (int to = 0; to < states; to++)
                    steps[from, to] = step(from, to);
            }

            float[] total = (float[])costs[0].Clone();
            int[][] back = new int[frames][];

            for (int frame = 1; frame < frames; frame++)
            {
                float[] next = new float[states];
                back[frame] = new int[states];

                for (int to = 0; to < states; to++)
                {
                    next[to] = float.MaxValue;

                    for (int from = 0; from < states; from++)
                    {
                        float cost = total[from] + steps[from, to];

                        if (cost >= next[to])
                            continue;

                        next[to] = cost;
                        back[frame][to] = from;
                    }

                    next[to] += costs[frame][to];
                }

                total = next;
            }

            int[] path = new int[frames];
            path[frames - 1] = Array.IndexOf(total, Mathf.Min(total));

            for (int frame = frames - 1; frame > 0; frame--)
                path[frame - 1] = back[frame][path[frame]];

            return path;
        }

        private static void Smooth(float[] values)
        {
            float previous = values[0];

            for (int i = 1; i < values.Length - 1; i++)
            {
                float current = values[i];
                values[i] = (previous + current * 2f + values[i + 1]) * 0.25f;
                previous = current;
            }
        }

        /// Puts a frame on the rig and returns it as the humanoid pose a clip would hold: every muscle inside its range.
        private static HumanPose Pose(BattlePoseRig rig, Bind bind, MocapFile file, MocapMotion motion, int frame, Plan plan, out Vector3 grip)
        {
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
            Transform offSocket = rig.Sockets[(int)WeaponSocket.LeftHand];
            Vector3 shift = Vector3.zero, offShift = Vector3.zero;
            HumanPose human = default;
            grip = Vector3.zero;
            Vector2 swing = Vector2.zero;
            (Vector3, float, float) off = (plan.OffKnuckles[frame], plan.OffLeans[frame], plan.OffSwings[frame]);

            // A wrist held back by its limit takes the fist off the haft: the arm reaches again by as much as it missed. The
            // off fist goes back onto the haft where the main fist has it.
            for (int pass = 0; pass < GripPasses; pass++)
            {
                BodyPose pose = Body(rig, bind, file, motion, frame, plan.Leans[frame], out grip);
                swing = pass == 0 ? Swing(rig, bind, file, motion, frame, pose, grip, plan.Knuckles[frame], off) : swing;
                Arms(rig, bind, file, motion, frame, pose, grip + shift, plan.Knuckles[frame], swing, off, offShift);
                human = rig.Capture();
                Game.Scripts.Battle.JointLimits.ClampBody(human.muscles, BattleAnimationBuilder.BodyMuscleCount);

                for (int i = 0; i < human.muscles.Length; i++)
                {
                    if (HumanTrait.MuscleName[i].EndsWith("Stretched"))
                        human.muscles[i] = Mathf.LerpUnclamped(-0.8f, 0.4f, HumanTrait.MuscleName[i].StartsWith("Left") ? pose.OffOpen : pose.MainOpen);
                }

                // What is seen is what a clip can hold: the pose goes through the muscles.
                rig.GetHands(human);
                Vector3 miss = grip - socket.position;
                Vector3 offMiss = OffOn(motion, frame) >= 0.99f ? OffMiss(file, motion, frame, socket.position, socket.forward, offSocket.position) : Vector3.zero;

                if (miss.magnitude < GripMiss && offMiss.magnitude < GripMiss)
                    break;

                shift += miss;
                offShift += offMiss;
            }

            // The socket is the weapon's grip point: a fist further up the haft has it behind.
            Vector3 slide = socket.forward * (file.grip - MainAt(file, motion, frame));
            socket.position += slide;
            grip += slide;

            return human;
        }

        /// The motion's extra lean on a frame: in over the wind-up, held through the hit, out over the recovery.
        private static float LungeAt(MocapMotion motion, int frame)
        {
            if (motion.Lunge == 0f || motion.Hit == null)
            {
                return 0f;
            }

            return motion.Lunge * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, motion.Hit[0], frame)) *
                   (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(motion.Hit[1], motion.frames - 1, frame)));
        }

        /// The trunk, the head and the legs of a frame, and the collars turned toward where the hands go. The footage character
        /// is another build than the model: the legs and the trunk go by where its joints are, an arm by where its hand is from
        /// its shoulder, in the measure of the model's own arm, so the bend of the elbow is the footage's.
        private static BodyPose Body(BattlePoseRig rig, Bind bind, MocapFile file, MocapMotion motion, int frame, float lean, out Vector3 grip)
        {
            Vector3 Joint(string name) => Point(file, motion, frame, name);

            Vector3 across = Joint("rhip") - Joint("lhip");
            // The line from the pelvis to the neck of the footage character is not the model's: file.lean sets them level.
            Vector3 trunk = Quaternion.AngleAxis(file.lean + LungeAt(motion, frame), new Vector3(across.x, 0f, across.z).normalized) * (Joint("neck") - Joint("pel")).normalized;
            Quaternion hips = file.Pelvis ?? Frame(across, Vector3.Slerp(Vector3.up, trunk, HipsShare));
            Quaternion chest = Frame(Vector3.Scale(Joint("rsh") - Joint("lsh"), new Vector3(1f, ShrugShare, 1f)), Vector3.SlerpUnclamped(Vector3.up, trunk, ChestShare));
            Quaternion look = Quaternion.FromToRotation(bind.Skull - bind.Neck, Joint("head") - Joint("neck")) *
                              Quaternion.Euler(0f, Mathf.DeltaAngle(0f, Yaw(chest * Vector3.forward)) * HeadFollow, 0f);
            Vector3 haft = (Joint("wt") - Joint("wb")).normalized;

            BodyPose pose = new BodyPose
            {
                Hips = file.Pelvis.HasValue ? file.HipsOffset : Joint("pel") + hips * (bind.Hips - bind.Thighs) - bind.Hips,
                HipsEuler = hips.eulerAngles,
                Spine = Split(chest * Quaternion.Inverse(hips), 3),
                Head = Split(look * Quaternion.Inverse(chest), 2),
                LeftFoot = Foot(Joint("lan"), bind.Feet[0]),
                RightFoot = Foot(Joint("ran"), bind.Feet[1]),
                LeftFootEuler = FootTurn(Joint("ltoe") - Joint("lan"), bind.FootYaws[0]),
                RightFootEuler = FootTurn(Joint("rtoe") - Joint("ran"), bind.FootYaws[1]),
                LeftKnee = Vector3.ProjectOnPlane(Joint("lkn") - Joint("lhip"), Joint("lan") - Joint("lhip")),
                RightKnee = Vector3.ProjectOnPlane(Joint("rkn") - Joint("rhip"), Joint("ran") - Joint("rhip")),
                OffSocket = WeaponSocket.LeftHand,
                Lean = lean,
                MainOpen = file.open,
                OffOpen = Mathf.Lerp(FreeHandOpen, file.open, OffOn(motion, frame))
            };

            rig.SetPalm(0f, file.palmDepth);
            rig.Apply(pose);
            pose.HasHands = true;
            float scale = (bind.UpperArm + bind.Forearm) / (Vector3.Distance(Joint("rsh"), Joint("rel")) + Vector3.Distance(Joint("rel"), Joint("rwr")));
            grip = Vector3.zero;

            // The collar turns toward the hand, which moves the shoulder the hand is counted from: a few passes settle it.
            for (int pass = 0; pass < 3; pass++)
            {
                grip = rig.GetShoulderPosition(true) + (Joint("wb") + haft * MainAt(file, motion, frame) - Joint("rsh")) * scale;
                // The arms themselves are solved in Arms: here the hands only say where the collars turn to.
                pose.Main = new HandPose(grip, haft, Mathf.Abs(haft.y) < 0.9f ? Vector3.up : Vector3.forward);
                Vector3 free = rig.GetShoulderPosition(false) + (Joint("lwr") - Joint("lsh")) * scale;
                pose.Off = new HandPose(OffOn(motion, frame) > 0f ? Vector3.Lerp(free, OffFist(file, motion, frame, grip, haft), OffOn(motion, frame)) : free, Vector3.forward, Vector3.up);
                rig.Apply(pose);

                for (int side = 0; side < 2; side++)
                {
                    Transform collar = rig.Animator.GetBoneTransform(side == 1 ? HumanBodyBones.RightShoulder : HumanBodyBones.LeftShoulder);
                    collar.localRotation = Quaternion.Slerp(bind.Collars[side], collar.localRotation, CollarShare);
                }
            }

            return pose;
        }

        /// Both arms of a frame on a rig that has its body: the main hand on the haft with its knuckles this way, the free
        /// hand in line with its forearm, or, as far as it is on the haft (hands.l), its fist round the haft with its knuckles
        /// and lean as planned (none planned: knuckles away from its shoulder) and that much further on.
        private static void Arms(BattlePoseRig rig, Bind bind, MocapFile file, MocapMotion motion, int frame, in BodyPose pose, Vector3 grip, Vector3 knuckles, Vector2 swing = default,
            (Vector3 knuckles, float lean, float swing) off = default, Vector3 offShift = default)
        {
            Vector3 Joint(string name) => Point(file, motion, frame, name);

            Animator animator = rig.Animator;
            Transform socket = rig.Sockets[(int)WeaponSocket.RightHand];
            float scale = (bind.UpperArm + bind.Forearm) / (Vector3.Distance(Joint("rsh"), Joint("rel")) + Vector3.Distance(Joint("rel"), Joint("rwr")));
            Quaternion hand = Quaternion.LookRotation(pose.Main.Forward, knuckles) * Quaternion.Inverse(socket.localRotation);
            Vector3 shoulder = rig.GetShoulderPosition(true);
            Vector3 offShoulder = rig.GetShoulderPosition(false);

            Vector3 wrist = grip - hand * socket.localPosition, offWrist = offShoulder + (Joint("lwr") - Joint("lsh")) * scale;
            // The elbow swung about the line from the shoulder to the wrist (Swing): the hand stays where it is.
            Vector3 Elbow(Vector3 from, Vector3 to, Vector3 elbow, float angle) => from + Quaternion.AngleAxis(angle, to - from) * (elbow - from);
            float on = OffOn(motion, frame);
            Quaternion? offHand = null;
            Vector3 offElbow = offShoulder + (Joint("lel") - Joint("lsh")) * scale;

            if (on > 0f)
            {
                // The fist on the haft puts the wrist elsewhere than the footage's: the elbow keeps the side of the arm it is
                // bent to, not a place that may lie on the line to the new wrist (where the side of the bend flips).
                offElbow = offShoulder + Vector3.ProjectOnPlane(Joint("lel") - Joint("lsh"), Joint("lwr") - Joint("lsh"));
                // The socket of the off hand sits as deep in its palm as the main one, the haft laid over in it the same way.
                Transform offSocket = rig.Sockets[(int)WeaponSocket.LeftHand];
                Vector3 haft = pose.Main.Forward, fist = OffFist(file, motion, frame, grip, haft) + offShift;
                offSocket.SetLocalPositionAndRotation(rig.OffPalm, rig.GetSocketRotation(WeaponSocket.LeftHand, off.lean));
                offHand = Quaternion.LookRotation(haft, off.knuckles != Vector3.zero ? off.knuckles : Vector3.ProjectOnPlane(fist - offShoulder, haft)) * Quaternion.Inverse(offSocket.localRotation);
                offWrist = Vector3.Lerp(offWrist, fist - offHand.Value * offSocket.localPosition, on);
            }

            SolveArm(animator, bind, 1, wrist, Elbow(shoulder, wrist, shoulder + (Joint("rel") - Joint("rsh")) * scale, swing.x), hand);
            SolveArm(animator, bind, 0, offWrist, Elbow(offShoulder, offWrist, offElbow, swing.y), offHand, on);
        }

        /// How far each elbow (right, left) is swung about the line from its shoulder to its wrist, degrees, so that the arm's
        /// joints stay inside their range: an elbow marked where the arm would have to roll past its limit (the footage is
        /// read to a few centimetres, a fast swing to half a frame) would have the clamp take the fist off the haft or snap the
        /// free arm over. The smallest swing that keeps the arm in range is taken; none while it is in range.
        private static Vector2 Swing(BattlePoseRig rig, Bind bind, MocapFile file, MocapMotion motion, int frame, BodyPose pose, Vector3 grip, Vector3 knuckles, (Vector3 knuckles, float lean, float swing) off)
        {
            if (frame == motion.SwingFrame)
                return motion.Swing;

            // Per side: how far the arm's muscles go past their range, and the upper arm's twist.
            (float over, float twist)[] Try(Vector2 swing)
            {
                Arms(rig, bind, file, motion, frame, pose, grip, knuckles, swing, off);
                float[] muscles = rig.Capture().muscles;
                (float over, float twist)[] tried = new (float, float)[2];

                for (int side = 0; side < 2; side++)
                {
                    tried[side].twist = muscles[s_armMuscles[side][0]];

                    foreach (int muscle in s_armMuscles[side])
                        tried[side].over += Mathf.Max(0f, Mathf.Abs(muscles[muscle]) - 1f);
                }

                return tried;
            }

            (float over, float twist)[] straight = Try(Vector2.zero);
            Vector2 result = Vector2.zero, twists = new Vector2(straight[0].twist, straight[1].twist);
            // Frame after frame the elbow keeps the side it was swung to and the upper arm its twist: a swing that flips over,
            // or a twist that crosses its range's end, would snap the arm round.
            bool isNext = frame == motion.SwingFrame + 1;
            Vector2 from = isNext ? motion.Swing : Vector2.zero;
            int steps = Mathf.RoundToInt(MaxSwing / SwingStep);

            for (int side = 0; side < 2; side++)
            {
                float jump = isNext ? Mathf.Abs(straight[side].twist - motion.Twist[side]) : 0f;

                // A hand on the haft has its elbow planned with its grip (PlanSide).
                if (side == 1 && OffOn(motion, frame) > 0f)
                {
                    result[1] = off.swing;
                    twists[1] = Try(new Vector2(0f, off.swing))[1].twist;

                    continue;
                }

                if (straight[side].over <= SwingSlack && from[side] == 0f && jump < MaxTwistStep)
                    continue;

                float best = float.MaxValue;

                foreach (float angle in Enumerable.Range(-steps, 2 * steps + 1).Select(step => step * SwingStep))
                {
                    (float over, float twist) tried = Try(side == 0 ? new Vector2(angle, 0f) : new Vector2(0f, angle))[side];
                    float cost = tried.over * 10f + (isNext ? Mathf.Abs(tried.twist - motion.Twist[side]) : 0f) + Mathf.Abs(angle - from[side]) * 0.002f;

                    if (cost >= best)
                        continue;

                    best = cost;
                    result[side] = angle;
                    twists[side] = tried.twist;
                }
            }

            motion.SwingFrame = frame;
            motion.Swing = result;
            motion.Twist = twists;

            return result;
        }

        /// The arm from its shoulder joint to this wrist with the elbow on the side of the hint, bent about the elbow's own
        /// axis. The rig's solve bends the straight bind arm about whatever axis the hint gives, which leaves the upper arm
        /// rolled on the shoulder when the elbow is not where a swing of the game has it; here the roll is the anatomy's.
        /// Without a hand rotation the hand stays in line with the forearm, and it takes the rotation only that far (handWeight).
        private static void SolveArm(Animator animator, Bind bind, int side, Vector3 wrist, Vector3 hint, Quaternion? hand, float handWeight = 1f)
        {
            bool isRight = side == 1;
            Transform upper = animator.GetBoneTransform(isRight ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            Transform lower = animator.GetBoneTransform(isRight ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            Transform tip = animator.GetBoneTransform(isRight ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Vector3 shoulder = upper.position;
            Vector3 reach = wrist - shoulder;
            float a = bind.UpperArm;
            float b = bind.Forearm;
            float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.999f);
            Vector3 axis = reach.normalized;
            float along = (a * a - b * b + distance * distance) / (2f * distance);
            Vector3 away = Vector3.ProjectOnPlane(hint - shoulder, axis).normalized;
            Vector3 elbow = shoulder + axis * along + away * Mathf.Sqrt(Mathf.Max(a * a - along * along, 0f));
            // In the bind pose the arm lies along the shoulders' line and its elbow bends forward, palm down.
            Vector3 bindArm = isRight ? Vector3.right : Vector3.left;
            Quaternion rest = Quaternion.Inverse(Quaternion.LookRotation(bindArm, Vector3.Cross(Vector3.back, bindArm)));
            Vector3 bend = Vector3.Cross(away, axis);
            Quaternion forearm = Quaternion.LookRotation(shoulder + axis * distance - elbow, bend) * rest;

            upper.rotation = Quaternion.LookRotation(elbow - shoulder, bend) * rest * bind.Arms[side][0];
            lower.rotation = forearm * bind.Arms[side][1];
            tip.rotation = hand.HasValue && handWeight < 1f ? Quaternion.Slerp(forearm * bind.Arms[side][2], hand.Value, handWeight) : hand ?? forearm * bind.Arms[side][2];
        }

        private static Bind Read(Animator animator)
        {
            Vector3 Position(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
            Quaternion Rotation(HumanBodyBones bone) => animator.GetBoneTransform(bone).rotation;

            return new Bind
            {
                Hips = Position(HumanBodyBones.Hips),
                Thighs = (Position(HumanBodyBones.LeftUpperLeg) + Position(HumanBodyBones.RightUpperLeg)) * 0.5f,
                Neck = Position(HumanBodyBones.Neck),
                Skull = Position(HumanBodyBones.Head) + new Vector3(0f, 0.09f, 0.03f),
                UpperArm = Vector3.Distance(Position(HumanBodyBones.RightUpperArm), Position(HumanBodyBones.RightLowerArm)),
                Forearm = Vector3.Distance(Position(HumanBodyBones.RightLowerArm), Position(HumanBodyBones.RightHand)),
                Feet = new[] { Position(HumanBodyBones.LeftFoot), Position(HumanBodyBones.RightFoot) },
                FootYaws = new[]
                {
                    Yaw(Position(HumanBodyBones.LeftToes) - Position(HumanBodyBones.LeftFoot)),
                    Yaw(Position(HumanBodyBones.RightToes) - Position(HumanBodyBones.RightFoot))
                },
                Collars = new[] { animator.GetBoneTransform(HumanBodyBones.LeftShoulder).localRotation, animator.GetBoneTransform(HumanBodyBones.RightShoulder).localRotation },
                Arms = new[]
                {
                    new[] { Rotation(HumanBodyBones.LeftUpperArm), Rotation(HumanBodyBones.LeftLowerArm), Rotation(HumanBodyBones.LeftHand) },
                    new[] { Rotation(HumanBodyBones.RightUpperArm), Rotation(HumanBodyBones.RightLowerArm), Rotation(HumanBodyBones.RightHand) }
                }
            };
        }

        private static Vector3 Point(MocapFile file, MocapMotion motion, int frame, string name)
        {
            int index = (Mathf.Clamp(frame, 0, motion.frames - 1) * file.joints.Length + Array.IndexOf(file.joints, name)) * 3;
            Vector3 point = new Vector3(motion.data[index], motion.data[index + 1], motion.data[index + 2]);

            if (motion.Aim == Vector2.zero || Array.IndexOf(s_legJoints, name) >= 0)
                return point;

            Vector3 pelvis = Point(file, motion, frame, "pel");

            return pelvis + Quaternion.Euler(motion.Aim.x, motion.Aim.y, 0f) * (point - pelvis);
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
