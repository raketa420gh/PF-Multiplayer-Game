using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Scripts.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// Renders built clips on the character as the player sees them, fingers included (SwingPreview poses the rig and
    /// leaves the fingers flat): the shots to set beside first-person footage. Called from outside the editor while
    /// first-person clips are being authored.
    internal static class ClipPreview
    {
        private const int Layer = 31;
        private const int Width = 960;
        private const int Height = 540;

        /// Clips: names in the animations folder. Phases: moments as fractions of each clip, 0..1. Writes
        /// c_{clip}_{index}.png into the folder and returns the paths. A held item (a world model) sits in the hand as in the game: upright as a drink, or lying on the hand as anything else.
        public static string Run(string clips, string phases, string folder, GameObject held = null, bool isTorch = false, bool isDrink = true)
        {
            Directory.CreateDirectory(folder);
            StringBuilder written = new StringBuilder();
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
            List<GameObject> stage = new List<GameObject> { model, new GameObject("Camera"), SwingPreview.CreateLight(1.3f, 160f), SwingPreview.CreateLight(0.7f, -40f) };
            Animator animator = model.GetComponentInChildren<Animator>();

            if (held != null)
            {
                BattlePoseRig.CreateSockets(animator);

                foreach (Transform part in HandItem.Create(held, animator, isDrink, isTorch).GetComponentsInChildren<Transform>())
                    part.gameObject.layer = Layer;
            }

            foreach (GameObject item in stage)
                item.hideFlags = HideFlags.HideAndDontSave;

            Camera camera = stage[1].AddComponent<Camera>();
            camera.fieldOfView = 75f;
            camera.nearClipPlane = 0.04f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.32f, 0.36f, 0.42f);
            camera.cullingMask = 1 << Layer;
            stage[2].layer = Layer;
            stage[3].layer = Layer;
            AnimationMode.StartAnimationMode();

            try
            {
                foreach (string name in Split(clips))
                {
                    AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{name}.anim")
                                         ?? throw new ArgumentException($"No clip '{name}'");
                    string[] moments = Split(phases);

                    for (int i = 0; i < moments.Length; i++)
                    {
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(animator.gameObject, clip, float.Parse(moments[i], System.Globalization.CultureInfo.InvariantCulture) * clip.length);
                        AnimationMode.EndSampling();
                        animator.GetBoneTransform(HumanBodyBones.Head).localScale = Vector3.zero;
                        camera.transform.SetPositionAndRotation(animator.transform.TransformPoint(BattleAnimationLibrary.Eye), animator.transform.rotation);

                        // Skinning runs once per editor frame: the pose is baked into plain meshes to be seen right away.
                        List<GameObject> baked = Bake(model);
                        string path = $"{folder}/c_{name}_{i}.png";
                        SwingPreview.Render(camera, Width, Height, path);
                        written.AppendLine(path);

                        foreach (GameObject item in baked)
                        {
                            Object.DestroyImmediate(item.GetComponent<MeshFilter>().sharedMesh);
                            Object.DestroyImmediate(item);
                        }
                    }
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();

                foreach (GameObject item in stage)
                    Object.DestroyImmediate(item);
            }

            return written.ToString();
        }

        /// A held item seen close from four sides (front, right, front-left, top) at one moment of a clip, or the whole upper body
        /// with `isWide`: one sheet to check how a belt item sits in the fist.
        public static string Sides(string clip, float phase, string path, GameObject held, bool isWide = false)
        {
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
            List<GameObject> stage = new List<GameObject> { model, new GameObject("Camera"), SwingPreview.CreateLight(1.3f, 160f), SwingPreview.CreateLight(0.7f, -40f) };
            Animator animator = model.GetComponentInChildren<Animator>();
            BattlePoseRig.CreateSockets(animator);

            foreach (Transform part in HandItem.Create(held, animator, false).GetComponentsInChildren<Transform>())
                part.gameObject.layer = Layer;

            foreach (GameObject item in stage)
                item.hideFlags = HideFlags.HideAndDontSave;

            Camera camera = stage[1].AddComponent<Camera>();
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 0.02f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.32f, 0.36f, 0.42f);
            camera.cullingMask = 1 << Layer;
            stage[2].layer = Layer;
            stage[3].layer = Layer;
            AnimationMode.StartAnimationMode();
            List<GameObject> baked = null;

            try
            {
                AnimationClip source = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{clip}.anim") ?? throw new ArgumentException($"No clip '{clip}'");
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(animator.gameObject, source, phase * source.length);
                AnimationMode.EndSampling();
                baked = Bake(model);
                Vector3 focus = isWide ? animator.transform.TransformPoint(new Vector3(0f, 1.35f, 0.1f)) : animator.GetBoneTransform(HumanBodyBones.RightHand).position;
                Vector3[] sides = { new(0.3f, 0.2f, 1f), new(1f, 0.3f, 0.1f), new(-0.6f, 0.5f, 0.8f), new(0.2f, 1f, 0.3f) };
                Texture2D sheet = new Texture2D(Height * sides.Length / 2, Height / 2);
                RenderTexture target = RenderTexture.GetTemporary(Height / 2, Height / 2, 24);

                for (int i = 0; i < sides.Length; i++)
                {
                    camera.transform.position = focus + animator.transform.TransformDirection(sides[i].normalized) * (isWide ? 1.6f : 0.45f);
                    camera.transform.LookAt(focus);
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, target.width, target.height), i * target.width, 0);
                }

                RenderTexture.active = null;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            finally
            {
                AnimationMode.StopAnimationMode();

                foreach (GameObject item in stage)
                    Object.DestroyImmediate(item);

                foreach (GameObject item in baked ?? new List<GameObject>())
                {
                    Object.DestroyImmediate(item.GetComponent<MeshFilter>().sharedMesh);
                    Object.DestroyImmediate(item);
                }
            }

            return path;
        }

        private static string[] Split(string list)
        {
            return list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static List<GameObject> Bake(GameObject model)
        {
            List<GameObject> baked = new List<GameObject>();

            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh mesh = new Mesh();
                skin.BakeMesh(mesh);
                GameObject item = new GameObject("Baked") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                item.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                item.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                baked.Add(item);
            }

            return baked;
        }
    }
}
