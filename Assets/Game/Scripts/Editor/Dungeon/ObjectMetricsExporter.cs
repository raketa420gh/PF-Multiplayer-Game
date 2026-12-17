using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Scripts.Editor.Dungeon
{
    /// Writes the sizes and simplified models of the key game objects for the wiki page "Метрики объектов"
    /// (Docs/02_Gameplay/ObjectMetrics): data/objects.js holds the exact sizes, colliders and game constants, data/models.js the geometry.
    /// Weapons, consumables and valuables are taken from the item configs, everything else from s_world.
    internal static class ObjectMetricsExporter
    {
        private const string Output = "Docs/02_Gameplay/ObjectMetrics/data";
        private const string Prefabs = "Assets/Game/Prefabs/";
        private const string ItemConfigs = "Assets/Game/Configs/Dungeon/Items";
        private const string IdleClip = "Idle_Loop";
        /// Figures outside the fighter rig (the juggernaut, the merchants) stand in the idle of their own controller.
        private const string OwnIdleClip = "MM_Idle";
        private const int Triangles = 4000;
        private const int FigureTriangles = 12000;
        private const int TextureSize = 256;
        private const int FigureTextureSize = 512;

        /// Blades and shafts run along Z in the hand: on the page they stand upright, the guard across.
        private static readonly Quaternion s_upright = Quaternion.Euler(-90f, 90f, 0f);
        /// What is held at a slant or flat: the turn that stands it straight.
        private static readonly Dictionary<string, Quaternion> s_turns = new()
        {
            { "Crossbow", Quaternion.Euler(36f, 0f, 0f) },
            { "Ecu", Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Inverse(Quaternion.Euler(28f, 52f, 90f)) },
            { "RoundShield", Quaternion.identity },
            { "Spellbook", Quaternion.Euler(0f, 90f, 0f) }
        };
        /// Light and smoke around an object: drawn, but not a part of its size.
        private static readonly string[] s_glowMaterials = { "SpellGlow", "Fire", "Smoke" };
        /// Valuables by kind that the player nevertheless spends.
        private static readonly string[] s_spent = { "Arrows", "Quiver", "CrossbowBolts", "SoulHeart", "EmptyBottle" };

        private static readonly Entry[] s_world =
        {
            new("player", "figures", "Игрок", "Dungeon/Adventurer", true),
            new("halvard", "figures", "Халвард, каптёр", "Dungeon/Hub/QuartermasterHalvard", true),
            new("dummy", "figures", "Тренировочный манекен", "Dungeon/TrainingDummy"),
            new("skeleton", "monsters", "Скелет (все четыре бойца)", "Dungeon/SkeletonSwordsman", true),
            new("skeletonMage", "monsters", "Скелет-маг", "Dungeon/SkeletonMage", true),
            new("statue", "monsters", "Живая статуя", "Dungeon/LivingStatue", true),
            new("juggernaut", "monsters", "Джаггернаут", "Dungeon/Juggernaut", true),
            new("flyingHead", "monsters", "Летающая голова", "Dungeon/FlyingHead"),
            new("boneSpider", "monsters", "Костяной паук", "Dungeon/BoneSpider"),
            new("doorway", "doors", "Дверной проём", "Dungeon/Catacombs/CatacombSide3", partAt: CatacombRoomBuilder.DoorOffset),
            new("door", "doors", "Дверь катакомб", "Dungeon/CatacombDoor"),
            new("cellDoor", "doors", "Дверь камеры", "Dungeon/CellDoor"),
            new("cellarGrate", "doors", "Решётка подвала", "Dungeon/CellarGrate"),
            new("stairs", "doors", "Лестница (модуль кита)", "Dungeon/Catacombs/Kit/Structure/Stairs"),
            new("column", "doors", "Колонна (модуль кита)", "Dungeon/Catacombs/Kit/Structure/Wall Column"),
            new("smallChest", "containers", "Малый дубовый сундук", "Dungeon/SmallOakChest"),
            new("largeChest", "containers", "Большой дубовый сундук", "Dungeon/LargeOakChest"),
            new("goldenChest", "containers", "Золотой сундук", "Dungeon/GoldenChest"),
            new("coffin", "containers", "Гроб", "Dungeon/Coffin"),
            new("barrel", "containers", "Бочка", "Dungeon/Barrel"),
            new("crate", "containers", "Ящик", "Dungeon/Crate"),
            new("bookshelf", "containers", "Книжный шкаф", "Dungeon/Bookshelf"),
            new("goldPile", "containers", "Куча золота", "Dungeon/GoldPile"),
            new("spiderPot", "containers", "Горшок с пауком", "Dungeon/SpiderPot"),
            new("escapePortal", "altars", "Портал выхода", "Dungeon/EscapePortal"),
            new("descendPortal", "altars", "Портал спуска", "Dungeon/DescendPortal"),
            new("resurrectionAltar", "altars", "Алтарь воскрешения", "Dungeon/ResurrectionAltar"),
            new("shrine", "altars", "Святилище (все четыре)", "Dungeon/ShrineHealth"),
            new("altarProp", "altars", "Алтарь (болванка)", "Dungeon/Catacombs/Kit/Props/Wall Prop Алтарь"),
            new("sacrificeProp", "altars", "Жертвенник (болванка)", "Dungeon/Catacombs/Kit/Props/Wall Prop Жертвенник"),
            new("lever", "mechanisms", "Рычаг", "Dungeon/Lever"),
            new("spikeTrap", "mechanisms", "Шипы", "Dungeon/SpikeTrap"),
            new("bladeTrap", "mechanisms", "Маятник с лезвием", "Dungeon/BladeTrap"),
            new("huntingTrap", "mechanisms", "Охотничий капкан", "Dungeon/HuntingTrap"),
            new("caltrops", "mechanisms", "Чеснок", "Dungeon/Caltrops"),
            new("wallTorch", "props", "Настенный факел", "Dungeon/Catacombs/Kit/Lights/Light Torch"),
            new("brazier", "props", "Жаровня", "Dungeon/Brazier"),
            new("campfire", "props", "Костёр", "Dungeon/Campfire"),
            new("candles", "props", "Свечи", "Dungeon/CandleCluster"),
            new("table", "props", "Стол", "Dungeon/Catacombs/Kit/Props/Wall Prop Стол"),
            new("stool", "props", "Табурет", "Dungeon/Catacombs/Kit/Props/Wall Prop Табурет"),
            new("bench", "props", "Лавка", "Dungeon/Catacombs/Kit/Props/Wall Prop Лавка"),
            new("bed", "props", "Койка", "Dungeon/Catacombs/Kit/Props/Wall Prop Койка"),
            new("weaponRack", "props", "Стойка с оружием", "Dungeon/Catacombs/Kit/Props/Wall Prop Стойка с оружием"),
            new("parapet", "props", "Парапет (болванка)", "Dungeon/Catacombs/Kit/Props/Wall Prop Парапет"),
            new("cover", "props", "Укрытие (болванка)", "Dungeon/Catacombs/Kit/Props/Wall Prop Укрытие"),
            new("stoneWell", "props", "Каменный колодец", "Dungeon/Tripo/StoneWell"),
            new("stonePillar", "props", "Каменный столб", "Dungeon/Tripo/StonePillar")
        };

        [MenuItem("Tools/Game/Docs/Export Object Metrics")]
        public static void Export()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            StringBuilder objects = new();
            Models models = new();

            try
            {
                foreach (Entry entry in s_world.Concat(Items()))
                    objects.Append(Write(entry, scene, models)).Append(",\n");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            Directory.CreateDirectory(Output);
            File.WriteAllText($"{Output}/objects.js", $"window.METRICS = {{\n\"date\": \"{DateTime.Now:yyyy-MM-dd}\",\n\"game\": {Game()},\n\"objects\": [\n{objects.ToString().TrimEnd(',', '\n')}\n]}};\n");
            File.WriteAllText($"{Output}/models.js", models.ToString());
        }

        private static IEnumerable<Entry> Items()
        {
            return AssetDatabase.FindAssets("t:ItemConfig", new[] { ItemConfigs })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemConfig>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(item => item.WorldModel != null && item.Kind != ItemKind.Armor && !item.name.StartsWith("Silver"))
                .OrderBy(item => item.Id)
                .Select(item => new Entry(item, Group(item), item.Kind != ItemKind.Weapon ? Quaternion.identity : s_turns.GetValueOrDefault(item.name, s_upright)));
        }

        private static string Group(ItemConfig item)
        {
            return item.Kind == ItemKind.Weapon ? "weapons" : item.Kind == ItemKind.Treasure && !s_spent.Contains(item.name) ? "valuables" : "consumables";
        }

        private static string Game()
        {
            MovementConfig movement = AssetDatabase.LoadAssetAtPath<MovementConfig>($"{BattleEditorUtility.ConfigsFolder}/Movement.asset");
            BodyConfig body = AssetDatabase.LoadAssetAtPath<BodyConfig>($"{BattleEditorUtility.ConfigsFolder}/Body.asset");

            return $"{{\"stand\": {N(movement.StandHeight)}, \"crouch\": {N(movement.CrouchHeight)}, \"eye\": {N(body.EyePoint.y)}, \"eyeForward\": {N(body.EyePoint.z)}, "
                + $"\"crouchEye\": {N(body.EyePoint.y - body.CrouchDrop)}, \"run\": {N(movement.RunSpeed)}, "
                + $"\"jump\": {N(movement.JumpImpulse * movement.JumpImpulse / (-2f * movement.Gravity))}, \"airTime\": {N(-2f * movement.JumpImpulse / movement.Gravity)}, "
                + $"\"interact\": {N(AdventurerComponent.InteractRange)}, \"doorWidth\": {N(CatacombRoomBuilder.DoorWidth)}, \"doorHeight\": {N(CatacombRoomBuilder.DoorHeight)}, "
                + $"\"ceiling\": {N(DungeonMapBuilder.Height)}, \"room\": {N(DungeonMapBuilder.RoomSize)}, \"wall\": {N(DungeonPropBuilder.WallThickness)}}}";
        }

        private static string Write(Entry entry, Scene scene, Models models)
        {
            GameObject prefab = entry.Item != null ? entry.Item.WorldModel : AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}{entry.Path}.prefab");

            if (prefab == null)
                throw new FileNotFoundException($"Object metrics: no prefab for '{entry.Id}' ({entry.Path})");

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            root.transform.SetPositionAndRotation(Vector3.zero, entry.Turn);

            try
            {
                if (entry.IsPosed)
                    Pose(root);

                Dictionary<Material, List<CombineInstance>> groups = new();
                Bounds bounds = default;
                bool isEmpty = true;
                int triangles = 0;

                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || !entry.Takes(renderer) || MeshOf(renderer) is not { } mesh)
                        continue;

                    Matrix4x4 matrix = renderer.transform.localToWorldMatrix;

                    for (int i = 0; i < mesh.subMeshCount; i++)
                    {
                        Material material = renderer.sharedMaterials[Mathf.Min(i, renderer.sharedMaterials.Length - 1)];

                        if (material == null || mesh.GetTopology(i) != MeshTopology.Triangles || mesh.GetSubMesh(i).indexCount == 0)
                            continue;

                        if (!groups.TryGetValue(material, out List<CombineInstance> group))
                            groups[material] = group = new List<CombineInstance>();

                        group.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = matrix });
                        triangles += (int)mesh.GetIndexCount(i) / 3;

                        if (IsGlow(material))
                            continue;

                        Vector3[] vertices = mesh.vertices;

                        foreach (int index in mesh.GetIndices(i))
                        {
                            Vector3 point = matrix.MultiplyPoint3x4(vertices[index]);

                            if (isEmpty)
                                bounds = new Bounds(point, Vector3.zero);

                            isEmpty = false;
                            bounds.Encapsulate(point);
                        }
                    }
                }

                models.Add(entry, groups, triangles);

                return Describe(entry, root, prefab, bounds, triangles);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static string Describe(Entry entry, GameObject root, GameObject prefab, Bounds bounds, int triangles)
        {
            StringBuilder text = new();
            text.Append($"{{\"id\": \"{entry.Id}\", \"group\": \"{entry.Group}\", \"title\": \"{entry.Title}\", \"prefab\": \"{AssetDatabase.GetAssetPath(prefab).Replace("Assets/Game/", "")}\", ");
            text.Append($"\"size\": {V(bounds.size)}, \"min\": {V(bounds.min)}, \"tris\": {triangles}");

            if (entry.Item != null)
                text.Append($", \"cells\": [{entry.Item.Width}, {entry.Item.Height}]");

            if (entry.Item is WeaponItemConfig { Weapon: { } weapon } && weapon.Reach > 0f)
                text.Append($", \"reach\": {N(weapon.Reach)}");

            if (entry.Item is WeaponItemConfig { Weapon: { Attacks: { Length: > 0 } } armed } && TipReach(armed) is > 0f and float tip)
                text.Append($", \"tip\": {N(tip)}");

            string[] colliders = root.GetComponentsInChildren<Collider>().Where(collider => collider.enabled && entry.TakesAt(collider.bounds.center.x)).Select(Describe).ToArray();

            if (colliders.Length > 0)
                text.Append($", \"colliders\": [{string.Join(", ", colliders)}]");

            return text.Append('}').ToString();
        }

        /// How far from the middle of the body the tip gets in the blows of the series: that, not Reach, is what hits.
        private static float TipReach(WeaponConfig weapon)
        {
            SerializedProperty attacks = new SerializedObject(weapon).FindProperty("_attacks");
            float reach = 0f;

            for (int i = 0; i < attacks.arraySize; i++)
            {
                SerializedProperty tips = attacks.GetArrayElementAtIndex(i).FindPropertyRelative("_traceTip");

                for (int j = 0; j < tips.arraySize; j++)
                {
                    Vector3 tip = tips.GetArrayElementAtIndex(j).vector3Value;
                    reach = Mathf.Max(reach, new Vector2(tip.x, tip.z).magnitude);
                }
            }

            return reach;
        }

        private static string Describe(Collider collider)
        {
            Transform transform = collider.transform;
            Vector3 scale = transform.lossyScale;
            string text = $"{{\"name\": \"{collider.name}\", \"trigger\": {(collider.isTrigger ? "true" : "false")}, \"q\": {Q(transform.rotation)}, ";

            return text + collider switch
            {
                CharacterController body => $"\"kind\": \"body\", \"c\": {V(transform.TransformPoint(body.center))}, \"r\": {N(body.radius)}, \"h\": {N(body.height)}, \"step\": {N(body.stepOffset)}}}",
                CapsuleCollider capsule => $"\"kind\": \"capsule\", \"c\": {V(transform.TransformPoint(capsule.center))}, \"r\": {N(capsule.radius * scale.x)}, \"h\": {N(capsule.height * scale.y)}, \"axis\": {capsule.direction}}}",
                SphereCollider sphere => $"\"kind\": \"sphere\", \"c\": {V(transform.TransformPoint(sphere.center))}, \"r\": {N(sphere.radius * scale.x)}}}",
                BoxCollider box => $"\"kind\": \"box\", \"c\": {V(transform.TransformPoint(box.center))}, \"s\": {V(Vector3.Scale(box.size, scale))}}}",
                _ => $"\"kind\": \"mesh\", \"c\": {V(collider.bounds.center)}, \"s\": {V(collider.bounds.size)}}}"
            };
        }

        private static void Pose(GameObject root)
        {
            Animator animator = root.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            AnimationClip own = animator.runtimeAnimatorController.animationClips.FirstOrDefault(clip => clip.name == OwnIdleClip);
            BattleEditorUtility.SampleClip(animator, own != null ? own : BattleEditorUtility.LoadLibraryClip(IdleClip), 0f);
            RetargetedModelComponent retarget = root.GetComponentInChildren<RetargetedModelComponent>();

            if (retarget == null)
                return;

            SerializedObject fields = new(retarget);
            Animator source = (Animator)fields.FindProperty("_source").objectReferenceValue;
            using HumanPoseHandler from = new(source.avatar, source.transform);
            using HumanPoseHandler to = new((Avatar)fields.FindProperty("_avatar").objectReferenceValue, (Transform)fields.FindProperty("_model").objectReferenceValue);
            HumanPose pose = new();
            from.GetHumanPose(ref pose);
            to.SetHumanPose(ref pose);
        }

        private static Mesh MeshOf(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer { sharedMesh: not null } skinned)
            {
                Mesh mesh = new();
                skinned.BakeMesh(mesh, true);

                return mesh;
            }

            return renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null ? filter.sharedMesh : null;
        }

        private static bool IsGlow(Material material)
        {
            return s_glowMaterials.Contains(material.name);
        }

        private static string N(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static string V(Vector3 value)
        {
            return $"[{N(value.x)}, {N(value.y)}, {N(value.z)}]";
        }

        private static string Q(Quaternion value)
        {
            return $"[{N(value.x)}, {N(value.y)}, {N(value.z)}, {N(value.w)}]";
        }

        private readonly struct Entry
        {
            private const float PartHalf = 1.2f;

            public readonly string Id;
            public readonly string Group;
            public readonly string Title;
            public readonly string Path;
            public readonly bool IsPosed;
            public readonly ItemConfig Item;
            public readonly Quaternion Turn;
            private readonly float _partAt;

            /// partAt: only the pieces around this x are taken (one doorway out of a whole side of a room).
            public Entry(string id, string group, string title, string path, bool isPosed = false, float partAt = float.NaN)
            {
                (Id, Group, Title, Path, IsPosed, Item, Turn, _partAt) = (id, group, title, path, isPosed, null, Quaternion.identity, partAt);
            }

            public Entry(ItemConfig item, string group, Quaternion turn)
            {
                (Id, Group, Title, Path, IsPosed, Item, Turn, _partAt) = (item.name, group, item.DisplayName, null, false, item, turn, float.NaN);
            }

            /// The nocked arrow is not a part of the bow.
            public bool Takes(Renderer renderer)
            {
                return TakesAt(renderer.bounds.center.x) && !(Item is WeaponItemConfig && renderer.transform.parent != null && renderer.transform.parent.name == "Arrow");
            }

            public bool TakesAt(float x)
            {
                return float.IsNaN(_partAt) || Mathf.Abs(x - _partAt) < PartHalf;
            }
        }

        /// Geometry of the page: quantized vertices and indices in base64, materials and pictures shared by all objects.
        private sealed class Models
        {
            private readonly StringBuilder _models = new();
            private readonly List<string> _materials = new();
            private readonly List<string> _textures = new();
            private readonly Dictionary<Material, int> _materialIds = new();
            private readonly Dictionary<Texture, int> _textureIds = new();

            public void Add(Entry entry, Dictionary<Material, List<CombineInstance>> groups, int triangles)
            {
                bool isFigure = entry.Group is "figures" or "monsters";
                float share = Mathf.Min(1f, (isFigure ? FigureTriangles : Triangles) / (float)Mathf.Max(triangles, 1));
                _models.Append($"\"{entry.Id}\": [\n");

                foreach ((Material material, List<CombineInstance> group) in groups)
                {
                    Mesh mesh = new() { indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(group.ToArray(), true, true);

                    if (mesh.normals.Length == 0)
                        mesh.RecalculateNormals();

                    Part(mesh, MaterialId(material, isFigure ? FigureTextureSize : TextureSize), material, share);
                    Object.DestroyImmediate(mesh);
                }

                _models.Append("],\n");
            }

            public override string ToString()
            {
                return $"window.MODELS = {{\n{_models}\"materials\": [{string.Join(",\n", _materials)}],\n\"textures\": [{string.Join(",\n", _textures)}]\n}};\n";
            }

            private void Part(Mesh mesh, int material, Material source, float share)
            {
                int target = Mathf.CeilToInt(mesh.GetIndexCount(0) * share);

                if (share < 1f)
                    MeshLodUtility.GenerateMeshLods(mesh, -1);

                int lod = 0;

                while (lod < mesh.lodCount - 1 && mesh.GetLod(0, lod).indexCount > target)
                    lod++;

                List<int> indices = Indices(mesh, lod);

                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;
                Vector2[] uv = source.shader.name == "Game/WorldStone" ? WorldUv(vertices, normals) : mesh.uv;
                Color[] colors = source.shader.name.Contains("Particles") ? mesh.colors : Array.Empty<Color>();
                Vector2 scale = source.HasProperty("_BaseMap") ? source.GetTextureScale("_BaseMap") : Vector2.one;
                Vector2 offset = source.HasProperty("_BaseMap") ? source.GetTextureOffset("_BaseMap") : Vector2.zero;

                Dictionary<int, int> map = new();
                List<int> used = new();

                for (int i = 0; i < indices.Count; i++)
                {
                    if (!map.TryGetValue(indices[i], out int index))
                    {
                        map[indices[i]] = index = used.Count;
                        used.Add(indices[i]);
                    }

                    indices[i] = index;
                }

                Bounds box = new(vertices[used[0]], Vector3.zero);
                used.ForEach(index => box.Encapsulate(vertices[index]));

                string positions = Pack(writer => used.ForEach(index =>
                {
                    for (int axis = 0; axis < 3; axis++)
                        writer.Write((ushort)Mathf.RoundToInt(Mathf.InverseLerp(box.min[axis], box.max[axis], vertices[index][axis]) * ushort.MaxValue));
                }));
                string directions = Pack(writer => used.ForEach(index =>
                {
                    for (int axis = 0; axis < 3; axis++)
                        writer.Write((sbyte)Mathf.RoundToInt(normals[index][axis] * sbyte.MaxValue));
                }));
                string triangles = Pack(writer => indices.ForEach(index =>
                {
                    if (used.Count > ushort.MaxValue)
                        writer.Write(index);
                    else
                        writer.Write((ushort)index);
                }));
                string map2 = uv.Length == 0 ? "" : Pack(writer => used.ForEach(index =>
                {
                    Vector2 point = Vector2.Scale(uv[index], scale) + offset;
                    writer.Write(Mathf.FloatToHalf(point.x));
                    writer.Write(Mathf.FloatToHalf(point.y));
                }));
                string tints = colors.Length == 0 ? "" : Pack(writer => used.ForEach(index =>
                {
                    Color32 color = colors[index];
                    writer.Write(color.r);
                    writer.Write(color.g);
                    writer.Write(color.b);
                }));

                _models.Append($"{{\"m\": {material}, \"n\": {used.Count}, \"lo\": {V(box.min)}, \"hi\": {V(box.max)}, \"p\": \"{positions}\", \"d\": \"{directions}\", \"i\": \"{triangles}\"");
                _models.Append(map2 == "" ? "" : $", \"u\": \"{map2}\"").Append(tints == "" ? "" : $", \"c\": \"{tints}\"").Append("},\n");
            }

            /// Read through the mesh data: Mesh.GetIndices with a LOD overruns its list in Unity 6000.5 and brings the editor down.
            private static List<int> Indices(Mesh mesh, int lod)
            {
                using Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(mesh);
                SubMeshDescriptor part = mesh.GetSubMesh(0);
                (int start, int count) = mesh.lodCount > 1 ? (part.indexStart + (int)mesh.GetLod(0, lod).indexStart, (int)mesh.GetLod(0, lod).indexCount) : (part.indexStart, part.indexCount);

                return data[0].GetIndexData<int>().GetSubArray(start, count).Select(index => index + part.baseVertex).ToList();
            }

            private int MaterialId(Material material, int size)
            {
                if (_materialIds.TryGetValue(material, out int id))
                    return id;

                Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                Texture texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : material.mainTexture;
                bool isCut = material.IsKeywordEnabled("_ALPHATEST_ON");
                Color glow = material.IsKeywordEnabled("_EMISSION") && material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor") : Color.black;
                string kind = IsGlow(material) ? "glow" : isCut ? "cut" : "";
                _materials.Add($"{{\"name\": \"{material.name}\", \"c\": [{N(color.r)}, {N(color.g)}, {N(color.b)}], \"t\": {(texture == null ? -1 : TextureId(texture, size, isCut))}, "
                    + $"\"e\": [{N(Mathf.Min(glow.r, 1f))}, {N(Mathf.Min(glow.g, 1f))}, {N(Mathf.Min(glow.b, 1f))}], \"kind\": \"{kind}\"}}");

                return _materialIds[material] = _materials.Count - 1;
            }

            private int TextureId(Texture texture, int size, bool isCut)
            {
                if (_textureIds.TryGetValue(texture, out int id))
                    return id;

                RenderTexture target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture previous = RenderTexture.active;
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                Texture2D picture = new(size, size, TextureFormat.RGBA32, false);
                picture.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                byte[] bytes = isCut ? picture.EncodeToPNG() : picture.EncodeToJPG(80);
                Object.DestroyImmediate(picture);
                _textures.Add($"\"data:image/{(isCut ? "png" : "jpeg")};base64,{Convert.ToBase64String(bytes)}\"");

                return _textureIds[texture] = _textures.Count - 1;
            }

            /// The box mapping of WorldStone.hlsl.
            private static Vector2[] WorldUv(Vector3[] vertices, Vector3[] normals)
            {
                Vector2[] uv = new Vector2[vertices.Length];

                for (int i = 0; i < uv.Length; i++)
                {
                    Vector3 point = vertices[i];
                    Vector3 side = new(Mathf.Abs(normals[i].x), Mathf.Abs(normals[i].y), Mathf.Abs(normals[i].z));
                    uv[i] = side.y > side.x && side.y > side.z ? new Vector2(point.x, point.z) : side.x > side.z ? new Vector2(point.z, point.y) : new Vector2(point.x, point.y);
                }

                return uv;
            }

            private static string Pack(Action<BinaryWriter> write)
            {
                using MemoryStream stream = new();
                using BinaryWriter writer = new(stream);
                write(writer);
                writer.Flush();

                return Convert.ToBase64String(stream.ToArray());
            }
        }
    }
}
