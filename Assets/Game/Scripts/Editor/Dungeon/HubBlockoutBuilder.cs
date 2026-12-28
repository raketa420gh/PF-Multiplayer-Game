using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Scripts.Editor.Dungeon
{
    /// Builds the hub blockout from the mockup export (Docs/02_Gameplay/HubMockup/export/hub.json, written by tools/export.js):
    /// one prefab with a group per element ID of the mockup, every piece a primitive (cube, cylinder, sphere) or a raw mesh in a
    /// kit surface or a flat colour, fires as point lights, plus the stations of the UI with their models, the arrival points, the dummy
    /// spots, the fencing hall and the spot of the mirror. The hub is the winding tower over the Shaft: a closed hall, no sky.
    /// The scene build takes the prefab as it is, so its pieces can be swapped for models by hand; only Apply Mockup rebuilds it.
    internal static class HubBlockoutBuilder
    {
        [Serializable]
        private sealed class Export
        {
            public Piece[] meshes;
            public Geometry[] geos;
            public Paint[] mats;
            public Fire[] lights;
            public Marker[] markers;
            public Marker[] spawns;
            public Hall hall;
            public Marker mirror;
        }

        [Serializable]
        private sealed class Piece
        {
            public string t;
            public string m;
            public string k;
            public float[] p;
            public float[] q;
            public float[] s;
            public int g;
            /// Seen but not felt: the spandrels of an arch would catch a head in a narrow doorway.
            public int nc;
            /// Felt but not seen: the look covers it (earth strips under the paving).
            public int hid;
        }

        [Serializable]
        private sealed class Geometry
        {
            public float[] v;
            public int[] i;
            public int flat;
        }

        [Serializable]
        private sealed class Paint
        {
            public string n;
            public float[] c;
            public int glow;
            public float metal;
            public float rough;
            public float a;
            public int ds;
        }

        [Serializable]
        private sealed class Fire
        {
            public string t;
            public float[] p;
            public float[] c;
            public float i;
            public float d;
            /// A flame flickers, the glow of ossarite does not.
            public int f;
        }

        [Serializable]
        private sealed class Marker
        {
            public string id;
            public string n;
            public float[] p;
            public float yaw;
        }

        [Serializable]
        private sealed class Hall
        {
            public float[] p;
            public float yaw;
            public float[] s;
        }

        public const string PrefabPath = "Assets/Game/Prefabs/Dungeon/Hub/HubBlockout.prefab";
        public const string StationLayer = "Interactable";
        public const string Stations = "Stations";
        public const string Spawns = "Spawns";
        public const string Dummies = "Dummies";
        public const string FencingHall = "FencingHall";
        public const string Mirror = "Mirror";
        private const string JsonPath = "Docs/02_Gameplay/HubMockup/export/hub.json";
        /// The mockup's look (look.js pieces), written by the same export.
        private const string LookName = "Hub";
        private const string MeshesPath = DungeonMeshBuilder.Folder + "/HubBlockout.asset";
        private const string MaterialsFolder = "Assets/Game/Materials/Hub";
        /// Pieces smaller than this neither stop a body nor cast a shadow.
        private const float ClutterSize = 0.3f;
        /// Structural paints of the mockup → surface of CatacombDetailBuilder (world-mapped, Poly Haven); the rest stays a flat colour.
        private static readonly Dictionary<string, string> s_surfaces = new()
        {
            { "stone", "stone" }, { "ceil", "stone" }, { "flag", "slab" }, { "rock", "rock" }, { "wood", "wood" }, { "timber", "timber" }, { "planks", "planks" }
        };
        /// A light of the mockup (1 = its wall torch, reach 13 m) to a URP point light: the wall torch of the dungeon. The mockup's
        /// lights fade linearly and URP's by the square, so a light of a longer reach is brighter in step with the reach.
        private const float TorchIntensity = 3.5f;
        private const float TorchRange = 13f;
        private const string Signs = "Signs";
        /// Merchant signs: width, the band over the head where a front wall carries one, how far the customer stands, gap over the window.
        private const float SignWidth = 1.4f;
        private const float SignLowest = 2.1f;
        private const float SignHighest = 3.2f;
        private const float SignReach = 2.8f;
        private const float SignGap = 0.08f;
        private const float SignLip = 0.1f;

        /// Marker of the mockup → what pressing F there opens, and the elements of the mockup that are its model: the crosshair
        /// on any piece of them finds the station. A merchant behind a window or a counter is the figure and the counter.
        /// A grille is mostly gaps: with the fill one box over the whole model catches the look between the bars.
        private static readonly (string id, HubStation station, int index, string title, string prompt, string[] models, bool fill)[] s_stations =
        {
            ("A3", HubStation.Descent, 0, "Book of Descents", "Open the Book of Descents", new[] { "A3" }, false),
            ("B2", HubStation.Party, 0, "Party Board", "Read the party board", new[] { "B2" }, false),
            ("E6", HubStation.Skills, 0, "Skill Rack", "Change perks, skills and spells", new[] { "E6" }, false),
            ("E7", HubStation.Stash, 0, "Weapon Rack · Stash", "Open the stash", new[] { "E7" }, false),
            ("F2", HubStation.Stash, 0, "Veinworker's Chest", "Open the stash", new[] { "F2" }, false),
            ("F3", HubStation.SharedStash, 0, "Shared Chest", "Open the shared chest", new[] { "F3" }, false),
            ("F6", HubStation.Character, 0, "Kit", "Look over the kit", new[] { "F6" }, false),
            ("G1", HubStation.Road, 0, string.Empty, "Leave for the character select", new[] { "G1" }, true),
            ("C4.1", HubStation.Merchant, 0, "Halvard Rik · Quartermaster", "Trade with Halvard Rik", new[] { "M1", "C4.1" }, false),
            ("M2", HubStation.Merchant, 1, "Jutta Kolb · Weaponsmith", "Trade with Jutta Kolb", new[] { "M2" }, false),
            ("C3.4", HubStation.Merchant, 2, "Oswin Tarn · Armourer", "Trade with Oswin Tarn", new[] { "M3", "C3.4" }, false),
            ("M4", HubStation.Merchant, 3, "Sister Agneta · Cathedral of Repose", "Trade with Sister Agneta", new[] { "M4" }, false),
            ("C1.1", HubStation.Appraiser, 0, "Cassian Veit · Appraiser", "Sell to Cassian Veit", new[] { "M5", "C1.1" }, false)
        };

        /// Figures of the mockup that have a model (MerchantFigureBuilder): its prefab stands in place of their primitives.
        internal static readonly Dictionary<string, string> s_figures = new() { { "M1", "QuartermasterHalvard" } };

        /// Arrival points by the marker they stand at, named after HubArrival (and the gate of the guests).
        private static readonly (string id, string name)[] s_spawns = { ("F1", "Home"), ("A4", "Anchor"), ("D2", "Infirmary"), ("G2", "Gate") };
        /// Static dummies of the mockup: the game spawns networked ones on their spots.
        private static readonly string[] s_dummies = { "E2", "E3" };

        public static GameObject Load()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            return prefab != null ? prefab : Build();
        }

        [MenuItem("Tools/Game/Dungeon/Hub/Apply Mockup")]
        public static GameObject Build()
        {
            Export data = JsonUtility.FromJson<Export>(File.ReadAllText(JsonPath));
            BattleEditorUtility.EnsureFolder(MaterialsFolder);
            BattleEditorUtility.EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            BattleEditorUtility.EnsureFolder(DungeonMeshBuilder.Folder);
            Dictionary<string, Material> materials = data.mats.ToDictionary(paint => paint.n, CreateMaterial);
            Mesh[] meshes = CreateMeshes(data.geos);

            GameObject root = new GameObject("HubBlockout");
            Transform geometry = BattleEditorUtility.CreateChild("Geometry", root.transform).transform;
            Dictionary<string, Marker> markers = data.markers.ToDictionary(marker => marker.id);
            Dictionary<string, Transform> groups = new();
            // The model of a station lies under the station itself: whatever is put there in its place is found the same way.
            Dictionary<string, Transform> models = new();
            Transform stations = BattleEditorUtility.CreateChild(Stations, root.transform).transform;

            foreach ((string id, HubStation station, int index, string title, string prompt, string[] tags, bool _) in s_stations)
            {
                GameObject go = BattleEditorUtility.CreateChild(id, stations, ToVector(markers[id].p));
                SerializedObject so = new SerializedObject(go.AddComponent<HubStationComponent>());
                so.FindProperty("_station").enumValueIndex = (int)station;
                BattleEditorUtility.Set(so, "_index", index);
                BattleEditorUtility.Set(so, "_title", title);
                BattleEditorUtility.Set(so, "_prompt", prompt);
                so.ApplyModifiedPropertiesWithoutUndo();

                foreach (string tag in tags)
                    models.Add(tag, go.transform);
            }

            Transform Group(string tag)
            {
                if (groups.TryGetValue(tag, out Transform group))
                    return group;

                groups[tag] = group = BattleEditorUtility.CreateChild(tag, models.GetValueOrDefault(tag, geometry)).transform;
                group.position = Vector3.zero;

                return group;
            }

            foreach (Piece piece in data.meshes.Where(piece => !s_dummies.Contains(piece.t) && !s_figures.ContainsKey(piece.t)))
                CreatePiece(piece, Group(piece.t), materials[piece.m], meshes, models.ContainsKey(piece.t));

            PlaceFigures(root.transform, markers);

            foreach ((string id, HubStation _, int _, string _, string _, string[] _, bool fill) in s_stations)
            {
                Transform station = stations.Find(id);

                if (fill)
                    Fill(station);

                if (station.GetComponentInChildren<Collider>() == null)
                    Debug.LogError($"[{nameof(HubBlockoutBuilder)}] Station {id} has no model in the export: nothing to aim at");
            }

            foreach (Fire fire in data.lights)
                DungeonPropBuilder.PointLight(Group(fire.t), ToVector(fire.p), new Color(fire.c[0], fire.c[1], fire.c[2]), fire.d, fire.i * TorchIntensity * fire.d / TorchRange, fire.f != 0);

            Transform markerRoot = BattleEditorUtility.CreateChild("Markers", root.transform).transform;

            foreach (Marker marker in data.markers)
                BattleEditorUtility.CreateChild($"{marker.id} {marker.n}", markerRoot, ToVector(marker.p));

            Dictionary<string, Marker> arrivals = data.spawns.ToDictionary(spawn => spawn.id);
            Transform spawns = BattleEditorUtility.CreateChild(Spawns, root.transform).transform;

            foreach ((string id, string name) in s_spawns)
                BattleEditorUtility.CreateChild(name, spawns, ToVector(arrivals[id].p)).transform.localRotation = Quaternion.Euler(0f, arrivals[id].yaw, 0f);

            // Dummies stand at the far wall of the hall and look down its length.
            Transform dummies = BattleEditorUtility.CreateChild(Dummies, root.transform).transform;

            foreach (string id in s_dummies)
                BattleEditorUtility.CreateChild(id, dummies, ToVector(markers[id].p)).transform.localRotation = Quaternion.Euler(0f, data.hall.yaw + 180f, 0f);

            string lookPath = $"{CatacombDetailBuilder.MeshesFolder}/{LookName}.{CatacombDetailImporter.Extension}";

            if (File.Exists(lookPath))
                CatacombDetailBuilder.Build(LookName, root.transform, File.ReadAllBytes(lookPath));

            GameObject hall = BattleEditorUtility.CreateChild(FencingHall, root.transform, ToVector(data.hall.p));
            hall.transform.localRotation = Quaternion.Euler(0f, data.hall.yaw, 0f);
            // Only the box is read (HubDirector.IsInHall). Switched off: a live trigger on the Ignore Raycast layer is standing water to a body and slows it.
            BoxCollider area = hall.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.enabled = false;
            area.size = ToVector(data.hall.s);
            area.center = Vector3.up * data.hall.s[1] * 0.5f;

            // The mirror itself is a part of the scene (HubSceneBuilder): the blockout only keeps where it hangs, glass along the forward.
            BattleEditorUtility.CreateChild(Mirror, root.transform, ToVector(data.mirror.p)).transform.localRotation = Quaternion.Euler(0f, data.mirror.yaw, 0f);
            HubLifeBuilder.Apply(root.transform, data.markers.ToDictionary(marker => marker.id, marker => ToVector(marker.p)));
            Physics.SyncTransforms();
            HangSigns(root.transform, markers);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{nameof(HubBlockoutBuilder)}] Blockout built: {data.meshes.Length} pieces, {data.lights.Length} lights, {s_stations.Length} stations");

            return prefab;
        }

        /// Lays the living layer of the mockup (live.js) over the prefab as it is, keeping hand edits of the rest.
        [MenuItem("Tools/Game/Dungeon/Hub/Apply Life")]
        public static void ApplyLife()
        {
            EditPrefab((root, markers) =>
            {
                HubLifeBuilder.Apply(root, markers.ToDictionary(pair => pair.Key, pair => ToVector(pair.Value.p)));
                Physics.SyncTransforms();
                HangSigns(root, markers);
            });
        }

        /// Hangs the merchant signs on the prefab as it is, keeping hand edits of the rest.
        [MenuItem("Tools/Game/Dungeon/Hub/Hang Merchant Signs")]
        public static void HangSigns()
        {
            EditPrefab(HangSigns);
        }

        /// Puts the merchants that have a model at their stations on the prefab as it is, keeping hand edits of the rest.
        [MenuItem("Tools/Game/Dungeon/Hub/Place Merchant Figures")]
        public static void PlaceFigures()
        {
            EditPrefab(PlaceFigures);
        }

        private static void EditPrefab(Action<Transform, Dictionary<string, Marker>> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            Export data = JsonUtility.FromJson<Export>(File.ReadAllText(JsonPath));
            edit(root.transform, data.markers.ToDictionary(marker => marker.id));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void PlaceFigures(Transform root, Dictionary<string, Marker> markers)
        {
            foreach ((string id, HubStation _, int _, string _, string _, string[] tags, bool _) in s_stations)
            {
                foreach (string tag in tags.Where(s_figures.ContainsKey))
                {
                    Transform station = root.Find($"{Stations}/{id}");
                    Transform old = station.Find(tag);

                    if (old != null)
                        UnityEngine.Object.DestroyImmediate(old.gameObject);

                    Transform group = BattleEditorUtility.CreateChild(tag, station).transform;
                    group.SetPositionAndRotation(ToVector(markers[tag].p), Quaternion.Euler(0f, markers[tag].yaw, 0f));
                    PrefabUtility.InstantiatePrefab(MerchantFigureBuilder.Build(s_figures[tag]), group);
                }
            }
        }

        /// A signboard with the merchant's trade over each window or counter: on the front wall over the window when the merchant
        /// stands behind one, else on the wall behind the merchant, face to the customer.
        private static void HangSigns(Transform root, Dictionary<string, Marker> markers)
        {
            Transform old = root.Find(Signs);

            if (old != null)
                UnityEngine.Object.DestroyImmediate(old.gameObject);

            Transform signs = BattleEditorUtility.CreateChild(Signs, root).transform;
            Mesh mesh = MerchantSignBuilder.Build();
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MerchantSignBuilder.MaterialPath);
            PhysicsScene physics = root.gameObject.scene.GetPhysicsScene();

            foreach ((string _, HubStation station, int _, string title, string _, string[] tags, bool _) in s_stations)
            {
                if (station is not (HubStation.Merchant or HubStation.Appraiser))
                    continue;

                Marker figure = markers[tags[0]];
                Vector3 feet = ToVector(figure.p);
                Quaternion facing = Quaternion.Euler(0f, figure.yaw, 0f);
                Vector3 forward = facing * Vector3.forward;
                List<(Vector3 point, Vector3 normal)> places = new();

                // The front wall: the lowest height over the head where a ray from the customer's side stops before the merchant.
                for (float y = SignLowest; y < SignHighest && places.Count == 0; y += 0.05f)
                {
                    if (FrontWall(y) is not { } hit)
                        continue;

                    // The very edge may belong to the wall behind a portal: what stands a palm higher carries the sign.
                    Vector3 face = FrontWall(y + SignLip)?.point ?? hit.point;
                    places.Add((new Vector3(face.x, hit.point.y + SignGap, face.z), hit.normal));
                }

                RaycastHit? FrontWall(float y)
                {
                    return Cast(physics, root, feet + forward * SignReach + Vector3.up * y, -forward, SignReach);
                }

                // The back wall, straight behind or a step aside, where nothing stands before it.
                foreach (float y in new[] { SignLowest, SignHighest - SignWidth * 0.4f })
                {
                    foreach (float aside in new[] { 0f, -0.8f, 0.8f, -1.6f, 1.6f })
                    {
                        if (Cast(physics, root, feet + facing * new Vector3(aside, y, 0f), -forward, 10f) is { } back)
                            places.Add((back.point, back.normal));
                    }
                }

                int found = places.FindIndex(place => IsInView(physics, root, place.point, place.normal, mesh.bounds.size * SignWidth));

                if (found < 0)
                {
                    Debug.LogError($"[{nameof(HubBlockoutBuilder)}] No wall for the sign of {title}");

                    continue;
                }

                (Vector3 point, Vector3 normal) = places[found];
                string trade = title.Substring(title.IndexOf('·') + 1).Trim();
                GameObject sign = BattleEditorUtility.CreateChild("Sign " + trade, signs, point);
                sign.transform.rotation = Quaternion.LookRotation(new Vector3(normal.x, 0f, normal.z));
                sign.transform.localScale = Vector3.one * SignWidth;
                sign.AddComponent<MeshFilter>().sharedMesh = mesh;
                sign.AddComponent<MeshRenderer>().sharedMaterial = material;

                // Letters burnt into the planks, readable from the front (+Z).
                GameObject letters = BattleEditorUtility.CreateChild("Trade", sign.transform, new Vector3(0f, mesh.bounds.center.y, mesh.bounds.max.z + 0.002f));
                letters.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                TMPro.TextMeshPro text = letters.AddComponent<TMPro.TextMeshPro>();
                text.rectTransform.sizeDelta = new Vector2(0.86f, mesh.bounds.size.y * 0.7f);
                text.text = trade.ToUpperInvariant();
                text.enableAutoSizing = true;
                text.fontSizeMin = 0.2f;
                text.fontSizeMax = 1.6f;
                text.alignment = TMPro.TextAlignmentOptions.Center;
                text.characterSpacing = 8f;
                text.color = new Color(0.09f, 0.05f, 0.03f);
            }
        }

        /// A sign of `size` hung at `point` (bottom middle) on a wall of `normal`: every corner has the wall behind it and nothing before it.
        private static bool IsInView(PhysicsScene physics, Transform root, Vector3 point, Vector3 normal, Vector3 size)
        {
            Vector3 right = Vector3.Cross(Vector3.up, normal).normalized;

            foreach (Vector2 corner in new[] { new Vector2(-0.45f, 0.05f), new Vector2(0.45f, 0.05f), new Vector2(-0.45f, 0.95f), new Vector2(0.45f, 0.95f) })
            {
                Vector3 face = point + right * corner.x * size.x + Vector3.up * corner.y * size.y + normal * size.z;

                if (Cast(physics, root, face, -normal, size.z + 0.1f) == null || Cast(physics, root, face + normal * SignReach, -normal, SignReach - 0.01f) != null)
                    return false;
            }

            return true;
        }

        /// The nearest solid of the blockout along the ray, not a trigger and not a scene object outside it.
        private static RaycastHit? Cast(PhysicsScene physics, Transform root, Vector3 origin, Vector3 direction, float distance)
        {
            RaycastHit[] hits = new RaycastHit[16];
            int count = physics.Raycast(origin, direction, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            return hits.Take(count).Where(hit => hit.transform.IsChildOf(root)).OrderBy(hit => hit.distance).Cast<RaycastHit?>().FirstOrDefault();
        }

        private static void CreatePiece(Piece piece, Transform parent, Material material, Mesh[] meshes, bool isStation)
        {
            bool isRaw = piece.k == "raw";
            GameObject go = isRaw ? new GameObject() : GameObject.CreatePrimitive(piece.k == "box" ? PrimitiveType.Cube : piece.k == "cyl" ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            go.name = isRaw ? "Mesh" : go.name;
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(ToVector(piece.p), new Quaternion(piece.q[0], piece.q[1], piece.q[2], piece.q[3]));
            go.transform.localScale = ToVector(piece.s);
            go.isStatic = true;

            // The rim of a station is drawn renderer by renderer: its pieces stay out of the static batch.
            if (isStation)
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) & ~StaticEditorFlags.BatchingStatic);

            if (isRaw)
            {
                go.AddComponent<MeshFilter>().sharedMesh = meshes[piece.g];
                go.AddComponent<MeshRenderer>();
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.enabled = piece.hid == 0;

            // Vaults and ceilings face inwards: the day outside must not shine through their backs.
            if (piece.nc != 0)
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;

            Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Vector3 size = Vector3.Scale(mesh.bounds.size, go.transform.localScale);
            bool isClutter = Mathf.Max(size.x, size.y, size.z) < ClutterSize || material.IsKeywordEnabled("_EMISSION");

            if (isClutter)
                renderer.shadowCastingMode = ShadowCastingMode.Off;

            // A capsule would round the ends of a post or a drum: cylinders collide as what they are.
            if ((isClutter && !isStation) || piece.k == "cyl")
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());

            bool isSolid = !isClutter && piece.nc == 0;

            if (!isSolid && !isStation)
                return;

            if (isRaw || piece.k == "cyl")
            {
                MeshCollider hull = go.AddComponent<MeshCollider>();
                hull.sharedMesh = mesh;
                hull.convex = !isRaw || !isSolid;
            }

            if (isSolid)
                return;

            // Too small to stop a body, but still a part of what the crosshair rests on.
            go.GetComponent<Collider>().isTrigger = true;
            go.layer = LayerMask.NameToLayer(StationLayer);
        }

        /// One trigger box over the whole model of a station, turned as its first box is.
        private static void Fill(Transform station)
        {
            Quaternion rotation = station.GetComponentInChildren<BoxCollider>().transform.rotation;
            Quaternion inverse = Quaternion.Inverse(rotation);
            Bounds bounds = default;
            bool isEmpty = true;

            foreach (MeshFilter filter in station.GetComponentsInChildren<MeshFilter>())
            {
                Bounds local = filter.sharedMesh.bounds;

                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 sign = new Vector3((corner & 1) * 2 - 1, (corner >> 1 & 1) * 2 - 1, (corner >> 2 & 1) * 2 - 1);
                    Vector3 point = inverse * filter.transform.TransformPoint(local.center + Vector3.Scale(local.extents, sign));

                    if (isEmpty)
                        bounds = new Bounds(point, Vector3.zero);
                    else
                        bounds.Encapsulate(point);

                    isEmpty = false;
                }
            }

            GameObject go = BattleEditorUtility.CreateChild("Fill", station);
            go.layer = LayerMask.NameToLayer(StationLayer);
            go.transform.SetPositionAndRotation(rotation * bounds.center, rotation);
            BoxCollider volume = go.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.size = bounds.size;
        }

        private static Mesh[] CreateMeshes(Geometry[] geometries)
        {
            Mesh[] meshes = new Mesh[geometries.Length];
            AssetDatabase.DeleteAsset(MeshesPath);

            for (int index = 0; index < geometries.Length; index++)
            {
                Geometry geometry = geometries[index];
                Vector3[] vertices = new Vector3[geometry.v.Length / 3];

                for (int i = 0; i < vertices.Length; i++)
                    vertices[i] = new Vector3(geometry.v[i * 3], geometry.v[i * 3 + 1], geometry.v[i * 3 + 2]);

                int[] triangles = geometry.i;

                // Flat shading: every triangle gets its own corners.
                if (geometry.flat != 0)
                {
                    vertices = triangles.Select(i => vertices[i]).ToArray();
                    triangles = Enumerable.Range(0, vertices.Length).ToArray();
                }

                Mesh mesh = new Mesh { name = $"Hub{index}", indexFormat = vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                meshes[index] = mesh;

                if (index == 0)
                    AssetDatabase.CreateAsset(mesh, MeshesPath);
                else
                    AssetDatabase.AddObjectToAsset(mesh, MeshesPath);
            }

            return meshes;
        }

        private static Material CreateMaterial(Paint paint)
        {
            Material surface = s_surfaces.TryGetValue(paint.n, out string key) ? CatacombDetailBuilder.Block(key) : null;

            if (surface != null)
                return surface;

            Color color = new Color(paint.c[0], paint.c[1], paint.c[2], paint.a);

            if (paint.a < 1f)
                return DungeonPropBuilder.TransparentUnlit($"Hub_{paint.n}", color);

            string path = $"{MaterialsFolder}/Hub_{paint.n}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", paint.metal);
            material.SetFloat("_Smoothness", Mathf.Min(0.6f, 1f - paint.rough));
            material.SetFloat("_Cull", paint.ds != 0 ? (float)CullMode.Off : (float)CullMode.Back);

            if (paint.glow != 0)
            {
                material.SetColor("_EmissionColor", color * 2.5f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(material);

            return material;
        }

        private static Vector3 ToVector(float[] values)
        {
            return new Vector3(values[0], values[1], values[2]);
        }
    }
}
