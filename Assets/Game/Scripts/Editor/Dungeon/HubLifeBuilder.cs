using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Scripts.Editor.Dungeon
{
    /// Lays the living layer of the mockup over the hub blockout: decor, the mechanism of the Shaft, people, fires, dust, lights and sounds
    /// (Docs/02_Gameplay/HubMockup/live.js → export/live.json.gz, written by tools/export.js). Everything goes under one child of the prefab,
    /// but the merchants: those stand under their stations. Pieces of the blockout the layer replaces are removed, the rest is left alone.
    internal static class HubLifeBuilder
    {
        [Serializable]
        private sealed class Export
        {
            public Rig rig;
            public Node[] nodes;
            public Geometry[] geos;
            public Paint[] mats;
            public Banner[] banners;
            public Picture[] bannerTex;
            public Box[] cols;
            public Dropped[] drop;
            public Dust particles;
            public Fire[] lights;
            public Rat[] rats;
        }

        /// The mechanism: height of the axle, radii of the wheel and of the lantern gear, buckets of the noria.
        [Serializable]
        private sealed class Rig
        {
            public float axle;
            public float wheel;
            public float gear;
            public int buckets;
        }

        [Serializable]
        private sealed class Node
        {
            public string n;
            public int parent;
            public float[] p;
            public float[] q;
            public float[] s;
            public Part[] meshes;
            /// Six numbers a flame: place, width, height, brightness.
            public float[] flames;
        }

        [Serializable]
        private sealed class Part
        {
            public string m;
            public int g;
            public string n;
        }

        [Serializable]
        private sealed class Geometry
        {
            public string v;
            public string i;
        }

        [Serializable]
        private sealed class Paint
        {
            public string n;
            /// lit, glow or a kind of the HubLife shader.
            public string kind;
            public float[] c;
            public float rough;
            public float metal;
            public string tex;
            public float tile;
            public float oy;
            public float k;
            public float r;
            public float w;
        }

        [Serializable]
        private sealed class Banner
        {
            public float[] p;
            public float[] q;
            public float len;
            public string kind;
            public int phase;
        }

        [Serializable]
        private sealed class Picture
        {
            public string n;
            public string png;
        }

        [Serializable]
        private sealed class Box
        {
            public float[] p;
            public float[] q;
            public float[] s;
            public int wood;
        }

        [Serializable]
        private sealed class Dropped
        {
            public string t;
            public float[] p;
        }

        [Serializable]
        private sealed class Dust
        {
            public float[] o;
            public float[] v;
            public float[] p;
            public float[] c;
        }

        [Serializable]
        private sealed class Fire
        {
            public float[] p;
            /// The spot of the Shaft and the daylight: what they look at.
            public int sun;
            public float[] to;
            public float[] c;
            public float i;
            public float d;
            public float fl;
            public float angle;
        }

        [Serializable]
        private sealed class Rat
        {
            public float[] from;
            public float[] to;
            public float phase;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public uint Normal;
            public uint Tangent;
            public Vector2 Uv;
        }

        public const string Life = "Life";
        private const string JsonPath = "Docs/02_Gameplay/HubMockup/export/live.json.gz";
        private const string MeshesPath = DungeonMeshBuilder.Folder + "/HubLife.asset";
        private const string MaterialsFolder = "Assets/Game/Materials/Hub";
        private const string TexturesFolder = "Assets/Game/Textures/Hub";
        private const string KitFolder = "Assets/Game/Textures/PolyHaven";
        private const string SoundsFolder = "Assets/Game/Audio/Hub";
        private const string PortalStonePath = "Assets/Game/Models/Environment/Portal/PortalStone.mat";
        /// Radians a second of the great wheel.
        private const float WheelSpeed = 2f * Mathf.PI / 38f;
        /// The chain runs over the pins of the rim.
        private const float ChainGap = 0.18f;
        /// The mockup's lamps are candelas over a surface that divides by pi; URP's surface does not.
        private const float LightScale = 1f / Mathf.PI;
        /// The kit's stone is darker than the mockup's: the beams over the vault need more light to read.
        private const float ShaftBoost = 2.2f;
        /// Every lamp that reaches a pixel costs: ranges of the mockup cut to what still shows (2 ms of the frame on a GTX 1660).
        private const float LampRange = 10f;
        private const float WideRange = 16f;
        private const float WideReach = 18f;
        /// The daylight is a spot far outside: its cone covers the hall, inverse square makes up for the distance.
        private const float SunRadius = 24f;
        private const float SunRange = 140f;
        /// The beams of the windows are thinner than the mockup's: from inside one the hall must stay clear.
        private const float DaylightHaze = 0.6f;
        private const float FigureHeight = 1.8f;
        private const float FigureRadius = 0.33f;
        private static readonly Dictionary<string, string> s_textures = new()
        {
            { "wall", "large_sandstone_blocks" }, { "floor", "monastery_stone_floor" }, { "carve", "rock_surface" }, { "rock", "rock_wall_02" }, { "wood", "rough_wood" }, { "rust", "rust_coarse_01" }
        };

        public static void Apply(Transform root, Dictionary<string, Vector3> markers)
        {
            Export data = Read();
            Transform old = root.Find(Life);

            if (old != null)
                UnityEngine.Object.DestroyImmediate(old.gameObject);

            Clear(root, data.drop);
            BattleEditorUtility.EnsureFolder(MaterialsFolder);
            BattleEditorUtility.EnsureFolder(TexturesFolder);
            AssetDatabase.DeleteAsset(MeshesPath);
            Mesh[] meshes = data.geos.Select(CreateMesh).ToArray();

            for (int i = 0; i < meshes.Length; i++)
                Save(meshes[i], $"Life{i}");

            Dictionary<string, Material> materials = data.mats.ToDictionary(paint => paint.n, CreateMaterial);
            HubLifeComponent life = BattleEditorUtility.CreateChild(Life, root).AddComponent<HubLifeComponent>();
            Transform home = life.transform;
            BattleEditorUtility.Set(life, "_quakeClip", Clip("quake"));
            BattleEditorUtility.Set(life, "_creakClip", Clip("creak"));

            Transform[] nodes = new Transform[data.nodes.Length];
            Material fire = Effect("HubFlame", "Flame");

            for (int i = 0; i < nodes.Length; i++)
            {
                Node node = data.nodes[i];

                if (IsNoria(node.n))
                    continue;

                Transform parent = node.parent < 0 ? home : nodes[node.parent];

                if (node.n.Length == 2 && node.n[0] == 'M' && (parent = FindFigure(root, node.n)) == null)
                    continue;

                // Parts of a figure that is not built (it has a model of its own) go with it.
                if (parent == null)
                    continue;

                Transform child = BattleEditorUtility.CreateChild(node.n, parent).transform;
                child.SetLocalPositionAndRotation(ToVector(node.p), ToRotation(node.q));
                child.localScale = ToVector(node.s);
                nodes[i] = child;

                foreach (Part part in node.meshes)
                    AddMesh(child, part.n, meshes[part.g], materials[part.m]);

                if (node.flames.Length > 0)
                    AddMesh(child, "Flames", Save(CreateFlames(node.flames), $"Flames {node.n}"), fire).shadowCastingMode = ShadowCastingMode.Off;
            }

            Transform Find(string name)
            {
                int index = Array.FindIndex(data.nodes, node => node.n == name);

                return index < 0 || nodes[index] == null ? throw new InvalidOperationException($"No node '{name}' in {JsonPath}") : nodes[index];
            }

            Animate(life, data, Find);
            BuildNoria(life, data, meshes, materials);
            BuildFigures(life, data, nodes, markers["C2.2"]);
            BuildBanners(life, data);
            BuildLights(life, data.lights);
            BuildColliders(home, data.cols);
            BuildSounds(home, markers);
            AddMesh(home, "Particles", Save(CreateParticles(data.particles), "Particles"), Effect("HubParticles", "Particles")).shadowCastingMode = ShadowCastingMode.Off;
            Debug.Log($"[{nameof(HubLifeBuilder)}] Life built: {data.nodes.Length} nodes, {meshes.Length} meshes, {data.lights.Length} lights, {data.cols.Length} colliders");
        }

        private static Export Read()
        {
            using StreamReader reader = new(new GZipStream(File.OpenRead(JsonPath), CompressionMode.Decompress));

            return JsonUtility.FromJson<Export>(reader.ReadToEnd());
        }

        /// Takes out of the blockout what the layer draws instead: the old wheel, the flames of balls, the discs of the Shaft, the
        /// figures without a model and every lamp.
        private static void Clear(Transform root, Dropped[] dropped)
        {
            foreach (Transform group in root.Cast<Transform>().Where(group => group.name is "Geometry" or HubBlockoutBuilder.Stations).SelectMany(group => group.GetComponentsInChildren<Transform>()).ToArray())
            {
                if (group == null)
                    continue;

                foreach (Dropped piece in dropped.Where(piece => piece.t == group.name))
                {
                    foreach (Transform child in group.Cast<Transform>().Where(child => child.TryGetComponent(out MeshRenderer _) && (child.localPosition - ToVector(piece.p)).sqrMagnitude < 0.0001f).ToArray())
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            foreach (Light light in root.GetComponentsInChildren<Light>(true))
                UnityEngine.Object.DestroyImmediate(light.gameObject);
        }

        /// The group of a merchant under the station, emptied; null when a model stands there.
        private static Transform FindFigure(Transform root, string figure)
        {
            if (HubBlockoutBuilder.s_figures.ContainsKey(figure))
                return null;

            Transform group = root.Find(HubBlockoutBuilder.Stations).Cast<Transform>().Select(station => station.Find(figure)).First(found => found != null);

            foreach (Transform child in group.Cast<Transform>().ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);

            return group;
        }

        private static void Animate(HubLifeComponent life, Export data, Func<string, Transform> find)
        {
            Spin("A5", new Vector3(-WheelSpeed, 0f, 0f));
            Spin("A5.1", new Vector3(0f, WheelSpeed * data.rig.wheel / data.rig.gear, 0f));

            for (int i = 0; i < 4; i++)
                Sway($"B10.{i}", default, default, new Vector3(1f, 0f, 0.8f), new Vector3(1.25f, 0f, 1.13f), new Vector3(1.7f, 0f, 2.3f) * i);

            for (int i = 0; i < 3; i++)
                Sway($"A11.{i}", default, new Vector3(0.02f, 0f, 0.025f), new Vector3(1f, 0f, 1.6f), new Vector3(1.1f + 0.15f * i, 0f, 1.3f + 0.2f * i), new Vector3(2f, 0f, 1f) * i);

            Sway("C2.4", Vector3.right * 0.16f, Vector3.right * 0.16f, default, Vector3.right * 1.7f, default);
            Sway("D11", default, Vector3.right * 0.13f, Vector3.right, Vector3.right * 1.53f, default);

            Add<HubStrollComponent>(life, find("N5.s"));
            BattleEditorUtility.Set(Add<HubScalesComponent>(life, find("B1")), "_pans", new[] { find("pan0"), find("pan1") });

            HubCrystalComponent crystal = Add<HubCrystalComponent>(life, find("A4"));
            Transform[] stones = crystal.transform.Cast<Transform>().Where(child => child.name == "crystal").ToArray();
            BattleEditorUtility.Set(crystal, "_core", stones[0]);
            BattleEditorUtility.Set(crystal, "_shards", stones.Skip(1).ToArray());

            for (int i = 0; i < data.rats.Length; i++)
            {
                HubRatComponent rat = Add<HubRatComponent>(life, find($"B17.{i}"));
                BattleEditorUtility.Set(rat, "_from", new Vector3(data.rats[i].from[0], 0f, data.rats[i].from[1]));
                BattleEditorUtility.Set(rat, "_to", new Vector3(data.rats[i].to[0], 0f, data.rats[i].to[1]));
                BattleEditorUtility.Set(rat, "_phase", data.rats[i].phase);
            }

            void Spin(string name, Vector3 speed)
            {
                BattleEditorUtility.Set(Add<HubSpinComponent>(life, find(name)), "_speed", speed);
            }

            void Sway(string name, Vector3 rest, Vector3 amplitude, Vector3 share, Vector3 frequency, Vector3 phase)
            {
                HubSwayComponent sway = Add<HubSwayComponent>(life, find(name));
                BattleEditorUtility.Set(sway, "_rest", rest);
                BattleEditorUtility.Set(sway, "_amplitude", amplitude);
                BattleEditorUtility.Set(sway, "_share", share);
                BattleEditorUtility.Set(sway, "_frequency", frequency);
                BattleEditorUtility.Set(sway, "_phase", phase);
            }
        }

        private static bool IsNoria(string node)
        {
            return node is "bucket" or "link" or "dust";
        }

        private static void BuildNoria(HubLifeComponent life, Export data, Mesh[] meshes, Dictionary<string, Material> materials)
        {
            SerializedObject so = new(Add<HubNoriaComponent>(life, BattleEditorUtility.CreateChild("A5.3", life.transform).transform));
            Fill("_buckets", "bucket");
            Fill("_links", "link");
            SetPart(so.FindProperty("_dust"), data.nodes.First(node => node.n == "dust").meshes[0]);
            SetArray(so.FindProperty("_clanks"), Clip("clank1"), Clip("clank2"), Clip("clank3"));
            BattleEditorUtility.Set(so, "_speed", WheelSpeed);
            BattleEditorUtility.Set(so, "_axle", data.rig.axle);
            BattleEditorUtility.Set(so, "_radius", data.rig.wheel + ChainGap);
            BattleEditorUtility.Set(so, "_bucketCount", data.rig.buckets);
            so.ApplyModifiedPropertiesWithoutUndo();

            void Fill(string path, string name)
            {
                Part[] parts = data.nodes.Where(node => node.n == name).SelectMany(node => node.meshes).ToArray();
                SerializedProperty list = so.FindProperty(path);
                list.arraySize = parts.Length;

                for (int i = 0; i < parts.Length; i++)
                    SetPart(list.GetArrayElementAtIndex(i), parts[i]);
            }

            void SetPart(SerializedProperty property, Part part)
            {
                materials[part.m].enableInstancing = true;
                property.FindPropertyRelative("Mesh").objectReferenceValue = meshes[part.g];
                property.FindPropertyRelative("Material").objectReferenceValue = materials[part.m];
            }
        }

        private static void BuildFigures(HubLifeComponent life, Export data, Transform[] nodes, Vector3 anvil)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null || nodes[i].Find("Body") is not { } body)
                    continue;

                HubFigureComponent figure = Add<HubFigureComponent>(life, nodes[i]);
                Transform[] arms = { body.Find("ArmL"), body.Find("ArmR") };
                bool isSmith = data.nodes[i].n == "C2.3";
                BattleEditorUtility.Set(figure, "_body", body);
                BattleEditorUtility.Set(figure, "_head", body.Find("Head"));
                BattleEditorUtility.Set(figure, "_arms", arms);
                BattleEditorUtility.Set(figure, "_isBusy", isSmith);
                CapsuleCollider capsule = nodes[i].gameObject.AddComponent<CapsuleCollider>();
                capsule.height = FigureHeight;
                capsule.radius = FigureRadius;
                capsule.center = Vector3.up * FigureHeight * 0.5f;

                if (!isSmith)
                    continue;

                SerializedObject so = new(Add<HubSmithComponent>(life, nodes[i]));
                BattleEditorUtility.Set(so, "_figure", figure);
                BattleEditorUtility.Set(so, "_hammerArm", arms[0]);
                BattleEditorUtility.Set(so, "_otherArm", arms[1]);
                BattleEditorUtility.Set(so, "_anvil", BattleEditorUtility.CreateChild("Anvil Top", life.transform, anvil + Vector3.up).transform);
                SetArray(so.FindProperty("_strikes"), Clip("hammer1"), Clip("hammer2"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildBanners(HubLifeComponent life, Export data)
        {
            Dictionary<string, Material> cloths = data.bannerTex.ToDictionary(picture => picture.n, BannerMaterial);
            Transform home = BattleEditorUtility.CreateChild("B9", life.transform).transform;
            Mesh cloth = Save(CreateCloth(data.banners[0].len), "Banner");
            MeshFilter[] filters = new MeshFilter[data.banners.Length];

            for (int i = 0; i < filters.Length; i++)
            {
                Banner banner = data.banners[i];
                MeshRenderer renderer = AddMesh(home, $"Banner {banner.kind}", cloth, cloths[banner.kind]);
                renderer.transform.SetLocalPositionAndRotation(ToVector(banner.p), ToRotation(banner.q));
                filters[i] = renderer.GetComponent<MeshFilter>();
            }

            SerializedObject so = new(Add<HubBannersComponent>(life, home));
            BattleEditorUtility.Set(so, "_cloth", cloth);
            SetArray(so.FindProperty("_banners"), filters);
            SerializedProperty phases = so.FindProperty("_phases");
            phases.arraySize = filters.Length;

            for (int i = 0; i < filters.Length; i++)
                phases.GetArrayElementAtIndex(i).intValue = data.banners[i].phase;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Two lights cast shadows: the Shaft's own (the blades of the fan cut it into beams over the vault) and the day in the windows.
        private static void BuildLights(HubLifeComponent life, Fire[] fires)
        {
            Transform home = BattleEditorUtility.CreateChild("Lights", life.transform).transform;
            SerializedObject so = new(Add<HubLightsComponent>(life, home));
            SerializedProperty sources = so.FindProperty("_sources");
            sources.arraySize = fires.Length;

            for (int i = 0; i < fires.Length; i++)
            {
                Fire fire = fires[i];
                bool isShaft = fire.angle > 0f;
                Color color = new Color(fire.c[0], fire.c[1], fire.c[2]).gamma;
                Light light = DungeonPropBuilder.PointLight(home, ToVector(fire.p), color, isShaft ? fire.d : Mathf.Min(fire.d, fire.d >= WideReach ? WideRange : LampRange), fire.i * LightScale * (isShaft ? ShaftBoost : 1f), false, isShaft);

                if (isShaft)
                {
                    light.name = "Shaft";
                    light.type = LightType.Spot;
                    light.spotAngle = 2f * fire.angle * Mathf.Rad2Deg;
                    light.innerSpotAngle = light.spotAngle * 0.65f;
                    light.shadowStrength = 1f;
                    light.shadowNearPlane = 0.5f;
                    light.transform.rotation = Quaternion.LookRotation(ToVector(fire.to) - ToVector(fire.p), Vector3.forward);
                    BattleEditorUtility.Set(light.GetUniversalAdditionalLightData(), "m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
                }

                if (fire.sun != 0)
                {
                    Vector3 way = ToVector(fire.to) - ToVector(fire.p);
                    light.name = "Daylight";
                    light.type = LightType.Spot;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 1f;
                    light.shadowNearPlane = way.magnitude - SunRadius * 1.5f;
                    light.range = SunRange;
                    light.intensity = fire.i * LightScale * way.sqrMagnitude;
                    light.spotAngle = 2f * Mathf.Atan(SunRadius / way.magnitude) * Mathf.Rad2Deg;
                    light.innerSpotAngle = light.spotAngle * 0.95f;
                    light.transform.rotation = Quaternion.LookRotation(way);
                    BattleEditorUtility.Set(light.GetUniversalAdditionalLightData(), "m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
                }

                SerializedProperty source = sources.GetArrayElementAtIndex(i);
                source.FindPropertyRelative("Light").objectReferenceValue = light;
                source.FindPropertyRelative("Intensity").floatValue = light.intensity;
                source.FindPropertyRelative("Flicker").floatValue = fire.fl;
                source.FindPropertyRelative("IsShaft").boolValue = isShaft;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildColliders(Transform life, Box[] boxes)
        {
            Transform stone = BattleEditorUtility.CreateChild("Colliders", life).transform;
            Transform wood = BattleEditorUtility.CreateChild("Colliders Wood", life).transform;
            DungeonPropBuilder.TagSurface(wood.gameObject, FootstepSurface.Wood);

            foreach (Box box in boxes)
            {
                GameObject go = BattleEditorUtility.CreateChild("Box", box.wood != 0 ? wood : stone, ToVector(box.p));
                go.transform.localRotation = ToRotation(box.q);
                go.AddComponent<BoxCollider>().size = ToVector(box.s);
            }
        }

        private static void BuildSounds(Transform life, Dictionary<string, Vector3> markers)
        {
            Transform home = BattleEditorUtility.CreateChild("Sounds", life).transform;
            List<AudioSource> loops = new();
            Loop("ambient", default, 0f, 0.2f, 0.9f);
            Loop("ambient", new Vector3(0f, -6f, 0f), 6f, 0.5f, 0.55f);
            Loop("mech", new Vector3(0f, 16f, 0f), 9f, 0.4f, 1f);
            Loop("mech", new Vector3(1.4f, -2f, 0f), 3f, 0.25f, 0.7f);
            Loop("fire", markers["B3"] + Vector3.up, 1.6f, 0.55f, 1f);
            Loop("fire", markers["C2.1"] + Vector3.up, 1.6f, 0.6f, 0.8f);
            Loop("anchor", markers["A4"] + Vector3.up * 2f, 1.3f, 0.3f, 1f);
            Loop("hum", markers["D1"] + Vector3.up * 2f, 1.6f, 0.22f, 0.8f);
            Loop("drips", new Vector3(8f, 6f, 8f), 4f, 0.4f, 1f);

            for (int i = 1; i < 8; i += 2)
                Loop("fire", markers[$"B5.{i}"] + Vector3.up * 2.2f, 0.8f, 0.25f, 1.15f);

            SerializedObject so = new(home.gameObject.AddComponent<HubSoundsComponent>());
            SetArray(so.FindProperty("_loops"), loops.ToArray());
            so.FindProperty("_chances").arraySize = 2;
            SetChance(0, markers["B1"] + new Vector3(1.5f, 1.2f, -2.5f), 5f, 0.4f, 0.35f, new Vector2(0.95f, 1.05f), Clip("coins1"), Clip("coins2"), Clip("coins3"));
            SetChance(1, new Vector3(5f, 17f, 0f), 13f, 0.35f, 0.5f, new Vector2(0.7f, 0.95f), Clip("creak"));
            so.ApplyModifiedPropertiesWithoutUndo();

            void Loop(string clip, Vector3 position, float near, float volume, float pitch)
            {
                AudioSource source = BattleEditorUtility.CreateChild(clip, home, position).AddComponent<AudioSource>();
                source.clip = Clip(clip);
                source.playOnAwake = false;
                source.loop = true;
                source.volume = volume;
                source.pitch = pitch;
                source.dopplerLevel = 0f;
                source.spatialBlend = near > 0f ? 1f : 0f;
                source.reverbZoneMix = near > 0f ? 1f : 0f;
                source.minDistance = Mathf.Max(0.5f, near);
                source.maxDistance = 45f;
                loops.Add(source);
            }

            void SetChance(int index, Vector3 position, float interval, float probability, float volume, Vector2 pitch, params AudioClip[] clips)
            {
                SerializedProperty chance = so.FindProperty("_chances").GetArrayElementAtIndex(index);
                SetArray(chance.FindPropertyRelative("Clips"), clips);
                chance.FindPropertyRelative("Point").objectReferenceValue = BattleEditorUtility.CreateChild(clips[0].name, home, position).transform;
                chance.FindPropertyRelative("Interval").floatValue = interval;
                chance.FindPropertyRelative("Probability").floatValue = probability;
                chance.FindPropertyRelative("Volume").floatValue = volume;
                chance.FindPropertyRelative("Pitch").vector2Value = pitch;
            }
        }

        private static T Add<T>(HubLifeComponent life, Transform target) where T : MonoBehaviour
        {
            T component = target.gameObject.AddComponent<T>();
            BattleEditorUtility.Set(component, "_life", life);

            return component;
        }

        private static MeshRenderer AddMesh(Transform parent, string name, Mesh mesh, Material material)
        {
            GameObject go = BattleEditorUtility.CreateChild(string.IsNullOrEmpty(name) ? material.name : name, parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = LightProbeUsage.Off;

            if (material.shader.name != "Universal Render Pipeline/Lit")
                renderer.shadowCastingMode = ShadowCastingMode.Off;

            return renderer;
        }

        /// Eight floats a vertex (place, normal, uv in metres) packed: the asset is text, every byte of it counts twice.
        private static Mesh CreateMesh(Geometry geometry)
        {
            float[] source = Decode<float>(geometry.v);
            int[] triangles = Decode<int>(geometry.i);
            int count = source.Length / 8;
            Vector3[] positions = new Vector3[count];
            Vector3[] normals = new Vector3[count];
            Vector2[] uvs = new Vector2[count];

            for (int i = 0, at = 0; i < count; i++, at += 8)
            {
                positions[i] = new Vector3(source[at], source[at + 1], source[at + 2]);
                normals[i] = new Vector3(source[at + 3], source[at + 4], source[at + 5]).normalized;
                uvs[i] = new Vector2(source[at + 6], source[at + 7]);
            }

            Mesh mesh = new() { indexFormat = count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = positions, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateTangents();
            Vector4[] tangents = mesh.tangents;
            Vertex[] vertices = new Vertex[count];

            // Stone drawn by world axes has no uv: any tangent will do, but it must be one.
            for (int i = 0; i < count; i++)
            {
                if (((Vector3)tangents[i]).sqrMagnitude < 0.5f || uvs[i] == default)
                    tangents[i] = (Vector4)Vector3.Cross(normals[i], Mathf.Abs(normals[i].y) > 0.9f ? Vector3.right : Vector3.up).normalized + new Vector4(0f, 0f, 0f, 1f);
            }

            for (int i = 0; i < count; i++)
                vertices[i] = new Vertex { Position = positions[i], Normal = Pack(normals[i]), Tangent = Pack(tangents[i]), Uv = uvs[i] };

            mesh.Clear();
            mesh.indexFormat = count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertexBufferParams(count, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(vertices, 0, 0, count);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        private static uint Pack(Vector4 value)
        {
            uint packed = 0;

            for (int i = 0; i < 4; i++)
                packed |= (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(value[i], -1f, 1f) * 127f) << (8 * i);

            return packed;
        }

        private static T[] Decode<T>(string text) where T : struct
        {
            byte[] bytes = Convert.FromBase64String(text);
            T[] values = new T[bytes.Length / 4];
            Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);

            return values;
        }

        /// Quads the shader stands up and turns to the camera: the corner in uv, the size, the seed and the brightness beside it.
        private static Mesh CreateFlames(float[] flames)
        {
            int count = flames.Length / 6;
            Vector3[] places = new Vector3[count];
            Vector4[] sizes = new Vector4[count];

            for (int i = 0, at = 0; i < count; i++, at += 6)
            {
                places[i] = new Vector3(flames[at], flames[at + 1], flames[at + 2]);
                sizes[i] = new Vector4(flames[at + 3], flames[at + 4], i * 7.31f % 50f, flames[at + 5]);
            }

            Mesh mesh = CreateQuads(places, sizes);
            Bounds bounds = mesh.bounds;
            bounds.Expand(2f * sizes.Max(size => size.y));
            mesh.bounds = bounds;

            return mesh;
        }

        private static Mesh CreateParticles(Dust dust)
        {
            int count = dust.o.Length / 3;
            Mesh mesh = CreateQuads(Enumerable.Range(0, count).Select(i => new Vector3(dust.o[i * 3], dust.o[i * 3 + 1], dust.o[i * 3 + 2])).ToArray(), Four(dust.v), Four(dust.p), Four(dust.c));
            mesh.bounds = new Bounds(new Vector3(0f, 6f, 0f), new Vector3(60f, 40f, 60f));

            return mesh;

            static Vector4[] Four(float[] values)
            {
                return Enumerable.Range(0, values.Length / 4).Select(i => new Vector4(values[i * 4], values[i * 4 + 1], values[i * 4 + 2], values[i * 4 + 3])).ToArray();
            }
        }

        private static Mesh CreateQuads(Vector3[] places, params Vector4[][] channels)
        {
            Vector2[] corners = { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            Mesh mesh = new() { indexFormat = places.Length * 4 > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(places.SelectMany(place => Enumerable.Repeat(place, 4)).ToArray());
            mesh.SetUVs(0, places.SelectMany(_ => corners).ToArray());

            for (int i = 0; i < channels.Length; i++)
                mesh.SetUVs(i + 1, channels[i].SelectMany(value => Enumerable.Repeat(value, 4)).ToArray());

            mesh.SetTriangles(Enumerable.Range(0, places.Length).SelectMany(i => new[] { 0, 1, 2, 0, 2, 3 }.Select(corner => i * 4 + corner)).ToArray(), 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        private static Mesh CreateCloth(float height)
        {
            const int columns = 6, rows = 14;
            const float width = 1.35f;
            List<Vector3> vertices = new();
            List<Vector2> uvs = new();
            List<int> triangles = new();

            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    Vector2 uv = new((float)column / columns, 1f - (float)row / rows);
                    uvs.Add(uv);
                    vertices.Add(new Vector3((uv.x - 0.5f) * width, (uv.y - 1f) * height, 0f));

                    if (row == rows || column == columns)
                        continue;

                    int at = row * (columns + 1) + column, below = at + columns + 1;
                    triangles.AddRange(new[] { at, at + 1, below, at + 1, below + 1, below });
                }
            }

            Mesh mesh = new();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private static Mesh Save(Mesh mesh, string name)
        {
            mesh.name = name;

            if (AssetDatabase.LoadMainAssetAtPath(MeshesPath) == null)
                AssetDatabase.CreateAsset(mesh, MeshesPath);
            else
                AssetDatabase.AddObjectToAsset(mesh, MeshesPath);

            return mesh;
        }

        private static Material CreateMaterial(Paint paint)
        {
            Color color = new Color(paint.c[0], paint.c[1], paint.c[2]);

            if (paint.kind is not ("lit" or "glow"))
            {
                Material effect = Effect($"Life_{paint.n}", char.ToUpperInvariant(paint.kind[0]) + paint.kind.Substring(1));
                effect.SetColor("_Color", color);
                effect.SetFloat("_Strength", paint.kind == "crystal" ? 1f : paint.kind == "shaft" ? paint.k * DaylightHaze : paint.k);
                effect.SetFloat("_Radius", paint.r);
                effect.SetFloat("_Speed", paint.w);

                return effect;
            }

            // Hewn blocks are the stone of the module portals: tuning PortalStone and a rebuild reach the hub too.
            if (paint.n.StartsWith("hew", StringComparison.Ordinal) || paint.n == "mortar")
            {
                Material stone = Load($"Life_{paint.n}", "Game/DungeonRock");
                stone.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(PortalStonePath));
                // No baked mask here: its grey stand-in would halve the ambient light.
                stone.SetFloat("_OcclusionStrength", 0f);
                stone.SetColor("_BaseColor", Color.white * paint.c[1]);

                return stone;
            }

            Material material = Load($"Life_{paint.n}", paint.kind == "lit" ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color.gamma);

            if (paint.kind == "glow")
                return material;

            material.SetFloat("_Metallic", paint.metal);
            material.SetFloat("_Smoothness", 1f - paint.rough);

            // Open shells: the pans of the scales are seen from above.
            if (paint.n == "brass")
                material.SetFloat("_Cull", (float)CullMode.Off);

            if (string.IsNullOrEmpty(paint.tex))
                return material;

            string set = s_textures[paint.tex];
            material.SetTexture("_BaseMap", Texture(set, "Color"));
            material.SetTexture("_BumpMap", Texture(set, "Normal"));
            material.EnableKeyword("_NORMALMAP");
            material.SetTextureScale("_BaseMap", Vector2.one / paint.tile);
            material.SetTextureOffset("_BaseMap", new Vector2(0f, paint.oy));

            return material;
        }

        private static Material Effect(string name, string kind)
        {
            Material material = Load(name, "Game/HubLife");
            string[] kinds = { "Flame", "Particles", "Smoke", "Mist", "Rays", "Crystal", "Shaft" };

            foreach (string other in kinds)
                CoreUtils.SetKeyword(material, $"_KIND_{other.ToUpperInvariant()}", other == kind);

            bool isSolid = kind == "Crystal";
            material.SetFloat("_Kind", Array.IndexOf(kinds, kind));
            material.SetFloat("_SrcBlend", (float)(isSolid ? BlendMode.One : BlendMode.SrcAlpha));
            material.SetFloat("_DstBlend", (float)(isSolid ? BlendMode.Zero : BlendMode.One));
            material.SetFloat("_ZWrite", isSolid ? 1f : 0f);
            material.renderQueue = isSolid ? (int)RenderQueue.Geometry : (int)RenderQueue.Transparent;

            return material;
        }

        private static Material BannerMaterial(Picture picture)
        {
            string path = $"{TexturesFolder}/Banner_{picture.n}.png";
            byte[] png = Convert.FromBase64String(picture.png);

            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path);
            }

            Material material = Load($"Life_banner_{picture.n}", "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetFloat("_Smoothness", 0.05f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;

            return material;
        }

        private static Material Load(string name, string shader)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            EditorUtility.SetDirty(material);

            return material;
        }

        private static Texture2D Texture(string set, string kind)
        {
            return new[] { "jpg", "png" }.Select(extension => AssetDatabase.LoadAssetAtPath<Texture2D>($"{KitFolder}/{set}/{set}_{kind}.{extension}")).First(texture => texture != null);
        }

        private static AudioClip Clip(string name)
        {
            string path = $"{SoundsFolder}/{name}.ogg";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);

            return clip != null ? clip : throw new FileNotFoundException(path);
        }

        private static void SetArray(SerializedProperty property, params UnityEngine.Object[] values)
        {
            property.arraySize = values.Length;

            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static Vector3 ToVector(float[] values)
        {
            return new Vector3(values[0], values[1], values[2]);
        }

        private static Quaternion ToRotation(float[] values)
        {
            return new Quaternion(values[0], values[1], values[2], values[3]).normalized;
        }
    }
}
