using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The Tripo skeleton as the body of skeleton monsters: a humanoid model over the fighter rig that copies the rig's pose.
    internal static class DungeonSkeletonBuilder
    {
        public const string SkullPath = SkullFolder + "/FlyingSkull.fbx";

        private const string MaterialsFolder = DungeonPropBuilder.MaterialsFolder + "/Skeleton";
        private const string BodyFolder = "Assets/Game/Models/Monsters/Skeleton";
        private const string BodyPath = BodyFolder + "/Skeleton.fbx";
        private const string SkullFolder = "Assets/Game/Models/Monsters/FlyingSkull";
        private const string CloakFolder = "Assets/Game/Models/Monsters/SkeletonMage";
        /// Columns of a cloth shell round its rings.
        private const int ClothColumns = 30;
        // Tripo exports the body about 1 m tall: scaled to the fighter rig's height.
        private const float BodyScale = 1.75f;

        /// The heap a dormant skeleton lies in: on its knees, doubled over them, the skull on the floor, the arms limp along the body.
        /// Muscles by their HumanTrait names; the rest are 0.
        private static readonly (string, float)[] s_folded =
        {
            ("Spine Front-Back", -1f), ("Chest Front-Back", -1f), ("UpperChest Front-Back", -0.8f), ("Neck Nod Down-Up", -0.6f), ("Head Nod Down-Up", -0.4f),
            ("Spine Left-Right", 0.25f), ("Chest Twist Left-Right", 0.25f), ("Head Tilt Left-Right", 0.4f), ("Head Turn Left-Right", -0.7f),
            ("Left Upper Leg Front-Back", -1f), ("Right Upper Leg Front-Back", -0.9f), ("Left Upper Leg In-Out", 0.35f), ("Right Upper Leg In-Out", 0.15f),
            ("Left Lower Leg Stretch", -1f), ("Right Lower Leg Stretch", -1f), ("Left Foot Up-Down", -1f), ("Right Foot Up-Down", -1f),
            ("Left Arm Down-Up", -1f), ("Right Arm Down-Up", -0.75f), ("Left Arm Front-Back", -0.2f), ("Left Forearm Stretch", -0.3f), ("Right Forearm Stretch", 0.1f)
        };

        private static readonly Vector3 s_foldedEuler = new(72f, 12f, 6f);

        /// The Tripo skull of the flying head.
        public static Material SkullMaterial => TripoMaterial("FlyingSkull", SkullFolder + "/Textures/FlyingSkull_");

        /// The Tripo skeleton, rigged humanoid out of the box, as the body of every skeleton monster; weapons and hitboxes keep riding the rig.
        /// Limp (0..1) makes the model limp on its right leg.
        public static Transform Attach(GameObject root, Animator rig, float limp = 0f)
        {
            Avatar avatar = Import(BodyPath, BodyScale);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BodyPath), rig.transform.parent);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<Animator>());
            model.name = "Skeleton";
            Material material = TripoMaterial("Skeleton", BodyFolder + "/Textures/Skeleton_");

            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }

            Retarget(root, rig, model, avatar, limp);

            return model.transform;
        }

        /// Makes the skeleton lie folded until it wakes and fold back when it dies (FoldedBodyComponent): bakes the folded pose into the component,
        /// its lowest bone 5 cm over the floor.
        public static void AddFold(GameObject root, Animator rig, MonsterComponent monster)
        {
            Transform[] bones = rig.GetComponentsInChildren<Transform>(true);
            (Vector3, Quaternion)[] rest = bones.Select(bone => (bone.localPosition, bone.localRotation)).ToArray();
            HumanPoseHandler handler = new HumanPoseHandler(rig.avatar, rig.transform);
            HumanPose pose = default;
            handler.GetHumanPose(ref pose);
            System.Array.Clear(pose.muscles, 0, pose.muscles.Length);

            foreach ((string muscle, float value) in s_folded)
                pose.muscles[System.Array.IndexOf(HumanTrait.MuscleName, muscle)] = value;

            pose.bodyRotation = Quaternion.Euler(s_foldedEuler);
            pose.bodyPosition = Vector3.up;
            handler.SetHumanPose(ref pose);
            float lowest = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(bone => rig.GetBoneTransform((HumanBodyBones)bone))
                .Where(bone => bone != null).Min(bone => bone.position.y) - rig.transform.position.y;
            handler.Dispose();

            // The prefab keeps the rig at rest: the fighter measures its body on it.
            for (int i = 0; i < bones.Length; i++)
                bones[i].SetLocalPositionAndRotation(rest[i].Item1, rest[i].Item2);

            SerializedObject so = new SerializedObject(root.AddComponent<FoldedBodyComponent>());
            BattleEditorUtility.Set(so, "_monster", monster);
            BattleEditorUtility.Set(so, "_anim", root.GetComponent<Game.Scripts.Battle.FighterAnimComponent>());
            BattleEditorUtility.Set(so, "_rig", rig);
            BattleEditorUtility.Set(so, "_muscles", pose.muscles);
            BattleEditorUtility.Set(so, "_bodyPosition", Vector3.up * (1f - (lowest - 0.05f) / rig.humanScale));
            so.FindProperty("_bodyRotation").quaternionValue = pose.bodyRotation;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Places a humanoid model where the rig is, hides the rig's own body and makes the model copy the rig's pose.
        public static void Retarget(GameObject root, Animator rig, GameObject model, Avatar avatar, float limp = 0f)
        {
            model.transform.SetParent(rig.transform.parent, false);
            model.transform.localPosition = rig.transform.localPosition;
            model.transform.localRotation = rig.transform.localRotation;
            model.transform.localScale = rig.transform.localScale;
            BattleEditorUtility.SetLayerRecursively(model, rig.gameObject.layer);

            foreach (Renderer renderer in rig.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;

            SerializedObject so = new SerializedObject(root.AddComponent<RetargetedModelComponent>());
            BattleEditorUtility.Set(so, "_source", rig);
            BattleEditorUtility.Set(so, "_avatar", avatar);
            BattleEditorUtility.Set(so, "_model", model.transform);
            BattleEditorUtility.Set(so, "_limp", limp);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Makes the skeleton fall apart into flying bones when it dies (BoneBurstComponent); call after Attach.
        public static void AddBurst(GameObject root, Animator rig, MonsterComponent monster)
        {
            SerializedObject model = new SerializedObject(root.GetComponent<RetargetedModelComponent>());
            SerializedObject so = new SerializedObject(root.AddComponent<BoneBurstComponent>());
            BattleEditorUtility.Set(so, "_monster", monster);
            BattleEditorUtility.Set(so, "_model", model.FindProperty("_model").objectReferenceValue);
            BattleEditorUtility.Set(so, "_avatar", model.FindProperty("_avatar").objectReferenceValue);
            BattleEditorUtility.Set(so, "_rig", rig.transform);
            BattleEditorUtility.Set(so, "_material", AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(BattleRagdollBuilder.MaterialPath));
            BattleEditorUtility.Set(so, "_layer", BattleEditorUtility.EnsureLayer(BattleRagdollBuilder.RagdollLayer));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// The mage's torn robe as blockout pieces riding the model's bones (a Tripo model replaces it later): a pointed hood on the
        /// head open at the face, a mantle over the shoulders to the middle of the back open at the chest, a skirt of tatters from
        /// the hips to the shins slit in front. Sizes are measured off the model's own bones and the top of its skull. Call after Attach.
        public static void AddMageCloak(GameObject root)
        {
            SerializedObject retarget = new SerializedObject(root.GetComponent<RetargetedModelComponent>());
            Transform model = (Transform)retarget.FindProperty("_model").objectReferenceValue;
            HumanBone[] human = ((Avatar)retarget.FindProperty("_avatar").objectReferenceValue).humanDescription.human;
            Transform[] all = model.GetComponentsInChildren<Transform>(true);

            Transform Bone(HumanBodyBones bone)
            {
                string boneName = human.FirstOrDefault(entry => entry.humanName == HumanTrait.BoneName[(int)bone]).boneName;

                return all.FirstOrDefault(transform => transform.name == boneName);
            }

            Transform head = Bone(HumanBodyBones.Head);
            Transform chest = Bone(HumanBodyBones.UpperChest) ?? Bone(HumanBodyBones.Chest);
            Transform hips = Bone(HumanBodyBones.Hips);
            float top = model.GetComponentsInChildren<Renderer>().Max(renderer => renderer.bounds.max.y);
            float skull = top - head.position.y;
            float neck = Bone(HumanBodyBones.Neck).position.y;
            float shoulder = Bone(HumanBodyBones.RightUpperArm).position.y;
            float shoulderHalf = Mathf.Abs(Bone(HumanBodyBones.RightUpperArm).position.x - Bone(HumanBodyBones.LeftUpperArm).position.x) * 0.5f;
            float knee = Bone(HumanBodyBones.RightLowerLeg).position.y;
            Material cloth = BattleEditorUtility.GetMaterial("MageCloth", new Color(0.16f, 0.11f, 0.18f), 0f, 0.12f);
            BattleEditorUtility.EnsureFolder(CloakFolder);

            ClothPiece("Hood", head, cloth, 120f, 0.07f, 3, new (float, Vector2, float)[]
            {
                (top + skull * 0.45f, new Vector2(0.01f, 0.01f), -0.1f), (top - skull * 0.05f, new Vector2(0.1f, 0.11f), -0.035f),
                (head.position.y + skull * 0.5f, new Vector2(0.125f, 0.135f), -0.015f), (head.position.y + skull * 0.05f, new Vector2(0.13f, 0.14f), -0.015f),
                (neck - 0.02f, new Vector2(0.15f, 0.15f), -0.025f)
            });
            ClothPiece("Mantle", chest, cloth, 80f, 0.16f, 5, new (float, Vector2, float)[]
            {
                (neck + 0.03f, new Vector2(0.1f, 0.085f), -0.01f), (shoulder + 0.04f, new Vector2(shoulderHalf + 0.05f, 0.13f), -0.015f),
                (shoulder - 0.1f, new Vector2(shoulderHalf + 0.08f, 0.16f), -0.02f), (chest.position.y - 0.18f, new Vector2(shoulderHalf + 0.06f, 0.17f), -0.03f)
            });
            ClothPiece("Skirt", hips, cloth, 50f, 0.22f, 7, new (float, Vector2, float)[]
            {
                (hips.position.y + 0.1f, new Vector2(0.17f, 0.13f), -0.01f), (hips.position.y - 0.12f, new Vector2(0.22f, 0.17f), -0.015f),
                (knee + 0.05f, new Vector2(0.27f, 0.21f), -0.03f), (knee - 0.16f, new Vector2(0.3f, 0.24f), -0.04f)
            });
            BattleEditorUtility.SetLayerRecursively(model.gameObject, model.gameObject.layer);
        }

        /// One piece of torn cloth on a bone: a shell through the rings (height, half widths across and along, shift ahead), round
        /// the body but for a gap in front, the hem torn to tatters up to 'tatter' long. Both faces are drawn.
        private static void ClothPiece(string name, Transform bone, Material material, float gap, float tatter, int seed, (float Height, Vector2 Radius, float Ahead)[] rings)
        {
            Random.State state = Random.state;
            Random.InitState(seed);
            List<Vector3> vertices = new();
            List<Vector2> uvs = new();
            int columns = ClothColumns + 1;

            for (int ring = 0; ring <= rings.Length; ring++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float share = column / (float)ClothColumns;
                    float angle = Mathf.Lerp(gap * 0.5f, 360f - gap * 0.5f, share) * Mathf.Deg2Rad;
                    // The hem below the last ring: every other column hangs a long tatter, the rest a short one.
                    (float height, Vector2 radius, float ahead) = rings[Mathf.Min(ring, rings.Length - 1)];
                    float fold = 1f + 0.05f * Mathf.Sin(angle * 9f + seed) * Mathf.Min(ring, 1);

                    if (ring == rings.Length)
                    {
                        height -= tatter * (column % 2 == 0 ? Random.Range(0.55f, 1f) : Random.Range(0f, 0.25f));
                        fold *= 1.06f;
                    }

                    vertices.Add(new Vector3(Mathf.Sin(angle) * radius.x * fold, height, Mathf.Cos(angle) * radius.y * fold + ahead));
                    uvs.Add(new Vector2(share, ring / (float)rings.Length));
                }
            }

            List<int> front = new();

            for (int ring = 0; ring < rings.Length; ring++)
            {
                for (int column = 0; column < ClothColumns; column++)
                {
                    int a = ring * columns + column;
                    int b = a + columns;
                    front.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            }

            // The back face: the same points again, wound the other way.
            int count = vertices.Count;
            vertices.AddRange(vertices.ToArray());
            uvs.AddRange(uvs.ToArray());
            List<int> triangles = new(front);

            for (int i = 0; i < front.Count; i += 3)
                triangles.AddRange(new[] { front[i] + count, front[i + 2] + count, front[i + 1] + count });

            string path = $"{CloakFolder}/Mage{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (mesh == null)
                AssetDatabase.CreateAsset(mesh = new Mesh(), path);

            mesh.Clear();
            mesh.name = "Mage" + name;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Random.state = state;

            // Built round the bone where the body stands at rest (heights from the floor), then carried by the bone.
            GameObject piece = new GameObject("Mage" + name);
            piece.transform.SetParent(bone, false);
            piece.transform.SetPositionAndRotation(new Vector3(bone.position.x, bone.root.position.y, bone.position.z), bone.root.rotation);
            piece.transform.localScale = Vector3.one / bone.lossyScale.x;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        }

        /// Tripo ships generic rigs; the pose copy needs them humanoid.
        private static Avatar Import(string path, float scale)
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);

            if (importer.animationType != ModelImporterAnimationType.Human || !Mathf.Approximately(importer.globalScale, scale)
                || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.globalScale = scale;
                importer.SaveAndReimport();
            }

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First();

            if (!avatar.isValid || !avatar.isHuman)
                throw new System.InvalidOperationException($"Skeleton avatar of {path} is not a valid humanoid");

            return avatar;
        }

        private static Material TripoMaterial(string name, string textures)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                BattleEditorUtility.EnsureFolder(MaterialsFolder);
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Color.jpg"));
            material.SetTexture("_BumpMap", DungeonKitBuilder.Normal(textures + "Normal.png"));
            material.SetTexture("_MetallicGlossMap", Linear(textures + "MetallicSmoothness.png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);

            return material;
        }

        private static Texture2D Linear(string path)
        {
            BattleCharacterBuilder.SetLinear(path);

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
