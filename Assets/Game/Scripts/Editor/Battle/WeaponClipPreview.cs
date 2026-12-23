using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Scripts.Battle;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Battle
{
    /// Renders built clips of a weapon with everything it carries (the shield too), through the game's controller, from the
    /// player's eyes and from outside in one sheet: every weapon motion is looked at in both views. Called from outside the
    /// editor while motions are being made.
    internal static class WeaponClipPreview
    {
        private const int Layer = 31;
        private const float FrameRate = 60f;
        private const float FirstPersonFov = 75f;

        private static readonly Dictionary<string, (Vector3 from, Vector3 at, float fov)> s_views = new()
        {
            ["front"] = (new Vector3(0f, 1.63f, 3.46f), new Vector3(0f, 1.09f, 0f), 45f),
            ["side"] = (new Vector3(2.76f, 1.57f, 0.57f), new Vector3(-0.21f, 1.08f, 0.49f), 50f),
            ["left"] = (new Vector3(-2.6f, 1.6f, -0.9f), new Vector3(0f, 1.15f, 0.2f), 45f),
            ["back"] = (new Vector3(-0.9f, 1.9f, -2.4f), new Vector3(0f, 1.2f, 0.2f), 45f),
            ["grip"] = (new Vector3(-0.15f, 1.62f, -0.12f), new Vector3(-0.28f, 1.3f, 0.45f), 60f)
        };

        /// Suffixes: "_Attack0,_Idle". Frames: clip frames (60 Hz) "0,10,20" or "*7" for every seventh. Views: "fp" (the player's
        /// eyes) and the names above. Writes {folder}/{prefix}{suffix}.png, a row per view and a column per frame.
        public static string Run(string prefix, string suffixes, string frames, string views, string folder, int height)
        {
            Directory.CreateDirectory(folder);
            WeaponConfig weapon = AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{BattleEditorUtility.ConfigsFolder}/{prefix}.asset");
            string[] rows = views.Split(',');
            GameObject[] stage = { new GameObject("Camera"), SwingPreview.CreateLight(1.3f, 160f), SwingPreview.CreateLight(0.9f, -20f) };
            bool asyncCompile = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            string written = string.Empty;

            try
            {
                foreach (GameObject item in stage)
                    item.hideFlags = HideFlags.HideAndDontSave;

                Camera camera = stage[0].AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.32f, 0.36f, 0.42f);
                camera.cullingMask = 1 << Layer;
                camera.nearClipPlane = 0.04f;

                foreach (string suffix in suffixes.Split(','))
                {
                    AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{BattleEditorUtility.AnimationsFolder}/{prefix}{suffix}.anim")
                                         ?? throw new ArgumentException($"No clip '{prefix}{suffix}'");
                    int[] shots = Shots(frames, Mathf.RoundToInt(clip.length * FrameRate));
                    int width = height * 4 / 3;
                    Texture2D sheet = new Texture2D(width * shots.Length, height * rows.Length, TextureFormat.RGB24, false);

                    for (int column = 0; column < shots.Length; column++)
                    {
                        for (int row = 0; row < rows.Length; row++)
                            Shoot(camera, weapon, prefix + suffix, shots[column] / FrameRate / clip.length, rows[row], width, height, sheet, column * width, (rows.Length - 1 - row) * height);
                    }

                    string path = $"{folder}/{prefix}{suffix}.png";
                    File.WriteAllBytes(path, sheet.EncodeToPNG());
                    Object.DestroyImmediate(sheet);
                    written += $"{path} frames {string.Join(" ", shots)}\n";
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncCompile;

                foreach (GameObject item in stage)
                    Object.DestroyImmediate(item);
            }

            return written;
        }

        private static int[] Shots(string frames, int last)
        {
            if (!frames.StartsWith("*"))
                return Array.ConvertAll(frames.Split(','), frame => Mathf.Min(int.Parse(frame, CultureInfo.InvariantCulture), last));

            int step = int.Parse(frames.Substring(1), CultureInfo.InvariantCulture);
            int[] shots = new int[last / step + 1];

            for (int i = 0; i < shots.Length; i++)
                shots[i] = i * step;

            return shots;
        }

        /// Skinning is evaluated once per editor frame, so every picture gets a model of its own.
        private static void Shoot(Camera camera, WeaponConfig weapon, string state, float time, string view, int width, int height, Texture2D sheet, int x, int y)
        {
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BattleEditorUtility.ModelPath), Vector3.zero, Quaternion.identity);
            model.hideFlags = HideFlags.HideAndDontSave;
            Animator animator = model.GetComponent<Animator>();
            Transform[] sockets = BattlePoseRig.CreateSockets(animator);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BattleEditorUtility.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.SetFloat(FighterAnimComponent.ActionSpeedParam, 1f);
            animator.Play(state, 1, Mathf.Clamp(time, 0f, 0.999f));
            animator.Update(0f);
            bool isEye = view == "fp";

            foreach (WeaponAttachment attachment in weapon.Attachments)
                Object.Instantiate(attachment.Prefab, sockets[(int)attachment.Socket], false);

            foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = Layer;

            if (isEye)
            {
                animator.GetBoneTransform(HumanBodyBones.Head).localScale = Vector3.zero;
                camera.fieldOfView = FirstPersonFov;
                camera.transform.SetPositionAndRotation(BattleAnimationLibrary.Eye, Quaternion.identity);
            }
            else
            {
                (Vector3 from, Vector3 at, float fov) = s_views[view];
                camera.fieldOfView = fov;
                camera.transform.position = from;
                camera.transform.LookAt(at);
            }

            RenderTexture texture = RenderTexture.GetTemporary(width, height, 24);
            camera.targetTexture = texture;
            // The first render of an editor session comes out empty.
            camera.Render();
            camera.Render();
            RenderTexture.active = texture;
            sheet.ReadPixels(new Rect(0f, 0f, width, height), x, y);
            RenderTexture.active = null;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(texture);
            Object.DestroyImmediate(model);
        }
    }
}
