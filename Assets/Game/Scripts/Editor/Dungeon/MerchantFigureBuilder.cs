using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Scripts.Editor.Dungeon
{
    /// Merchants of the hub with a body of their own: a humanoid model (Models/Characters/{name}, rigged by Tools/NpcRig) breathing in
    /// place, a capsule for the body and the look ray. HubBlockoutBuilder puts them at their stations.
    internal static class MerchantFigureBuilder
    {
        private const string ModelsFolder = "Assets/Game/Models/Characters";
        private const string PrefabsFolder = "Assets/Game/Prefabs/Dungeon/Hub";
        private const string MaterialsFolder = "Assets/Game/Materials/Hub";
        private const string ControllerPath = "Assets/Game/Animations/Dungeon/MerchantIdle.controller";
        /// The calm stand of Unreal's mannequin: the idles of the library are a fighter's, fist closed.
        private const string IdlePath = "Assets/Game/Models/Monsters/IronJuggernaut/Animations/MM_Idle.FBX";
        private const float Height = 1.86f;
        private const float Radius = 0.35f;

        /// The model has two materials, the body first, the head second: Textures/{name}_Body_Color and _Head_Color.
        public static GameObject Build(string name)
        {
            string folder = $"{ModelsFolder}/{name}";
            string path = $"{folder}/{name}.fbx";
            Import(path);
            GameObject root = new GameObject(name);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = Controller();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            SkinnedMeshRenderer renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.sharedMaterials = new[] { "Body", "Head" }.Select(part => Skin(name, part, $"{folder}/Textures/{name}_{part}_Color.jpg")).ToArray();
            renderer.lightProbeUsage = LightProbeUsage.Off;
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = Height;
            capsule.center = Vector3.up * Height * 0.5f;
            capsule.radius = Radius;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{name}.prefab");
            Object.DestroyImmediate(root);

            return prefab;
        }

        private static void Import(string path)
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);

            if (importer.animationType != ModelImporterAnimationType.Human || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.SaveAndReimport();
                MapBones(importer);
            }

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();

            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new System.InvalidOperationException($"Avatar of {path} is not a valid humanoid");
        }

        /// The rig is named after the humanoid bones. Unity's own mapping passes over bones without a vertex, and the missing
        /// forearm of a one-armed body is one: the avatar is not valid without it.
        private static void MapBones(ModelImporter importer)
        {
            HashSet<string> bones = AssetDatabase.LoadAssetAtPath<GameObject>(importer.assetPath).GetComponentsInChildren<Transform>().Select(bone => bone.name).ToHashSet();
            HumanDescription description = importer.humanDescription;
            description.human = HumanTrait.BoneName.Where(bone => bones.Contains(bone.Replace(" ", "")))
                .Select(bone => new HumanBone { humanName = bone, boneName = bone.Replace(" ", ""), limit = new HumanLimit { useDefaultValues = true } }).ToArray();
            importer.humanDescription = description;
            importer.SaveAndReimport();
        }

        private static AnimatorController Controller()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

            return controller != null ? controller : AnimatorController.CreateAnimatorControllerAtPathWithClip(ControllerPath, AssetDatabase.LoadAllAssetsAtPath(IdlePath).OfType<AnimationClip>().First(clip => clip.isLooping));
        }

        private static Material Skin(string name, string part, string texture)
        {
            string path = $"{MaterialsFolder}/{name}_{part}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetFloat("_Smoothness", 0.2f);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            EditorUtility.SetDirty(material);

            return material;
        }
    }
}
