using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Scripts.Dungeon
{
    /// The Tangled Catacombs: a square grid of rooms laid out anew from the match seed, the same on every peer. The key room
    /// (the Great Hall) keeps the middle cell and, when it is long, the neighbour its turn points
    /// to (its local +Z); the four corners get corner rooms turned so their blind
    /// sides face out, every other cell a random room turned a random quarter. Every side has two doorways; a random maze with a
    /// few loops decides which of them open into the neighbours. The host bakes the NavMesh of the result.
    public sealed class CatacombGenerator : MonoBehaviour
    {
        [Serializable]
        private sealed class RoomKind
        {
            public CatacombRoomComponent Prefab;
            public float Weight = 1f;
        }

        /// Room prefab (null = the key room or rock), quarter turns and open doorways of every cell, row by row from the south-west corner.
        public sealed class Plan
        {
            public CatacombRoomComponent[] Rooms;
            public int[] Turns;
            /// Doorways from a cell to its east / north neighbour: bit 0 the one nearer the south-west corner, bit 1 the other.
            public int[] East;
            public int[] North;
            /// Quarter turns of the key room and the cells it covers, the middle one first.
            public int KeyTurns;
            public int[] KeyCells;
        }

        public int Floor => _floor;
        public int Grid => _grid;
        public float Pitch => _pitch;
        public float Size => _grid * _pitch;
        public Texture2D Map => _map;
        /// Grows with every new layout, so views know to redraw.
        public int Version => _version;
        public IReadOnlyList<CatacombRoomComponent> Rooms => _rooms;
        /// The key room of the layout and the cells it covers; null before the first layout.
        public CatacombRoomComponent KeyRoom => _hall;
        public int[] KeyCells => _keyCells;
        /// Parent of every generated room, side and post; null before the first layout.
        public Transform Content => _content;
        /// Every open doorway of the layout, the key room's too: the host hangs a door in each.
        public IReadOnlyList<Pose> Doorways => _doorways;
        public NetworkObject Door => _door;

        [SerializeField]
        private int _floor = MatchComponent.EntryFloor;

        [SerializeField]
        private int _grid = 7;

        [SerializeField, Tooltip("Distance between neighbouring cell centres: the room plus one shared wall")]
        private float _pitch = 34.2f;

        [SerializeField]
        private RoomKind[] _kinds;

        [SerializeField, Tooltip("Key room prefab, laid out like any room: an instance in the scene would be batched where it was built and could not turn")]
        private CatacombRoomComponent _keyRoom;

        [SerializeField, Tooltip("The key room covers the middle cell and the next one along its local +Z; its map is twice as tall")]
        private bool _isKeyRoomLong;

        [SerializeField, Tooltip("Dungeon Test lays these rooms of the pool, by prefab name, in rows of three east from the middle cell, the next row north of it; none = a random room of the pool. The key room's name puts it into the middle cell, the rows start east of it")]
        private string[] _testRooms = { "Arena", "MinersRow", "Aqueduct", "SleepersWarren", "ColossusWorks", "Chapel", "GreatHallShaft" };

        [SerializeField, Tooltip("Side between two cells by its open doorways (bit 0 at local -X, bit 1 at +X); length runs along local X")]
        private GameObject[] _sides = new GameObject[4];

        [SerializeField, Tooltip("Stands on every grid corner")]
        private GameObject _post;

        [SerializeField, Tooltip("Hangs in every open doorway; its length runs along local X like a side's")]
        private NetworkObject _door;

        [SerializeField, Range(0f, 1f), Tooltip("Chance of the second doorway of a passage, and of a wall of the maze to open anyway, giving loops")]
        private float _loops = 0.25f;

        [SerializeField]
        private float _doorWidth = 3f;

        [SerializeField, Tooltip("The two doorways of a side sit this far either side of its middle")]
        private float _doorOffset = 8.4f;

        [SerializeField]
        private int _cellPixels = 144;

        [SerializeField]
        private Color _parchment = new(0.82f, 0.74f, 0.55f);

        [SerializeField]
        private Color _ink = new(0.2f, 0.13f, 0.07f);

        [SerializeField]
        private float _voxelSize = 0.15f;

        [SerializeField]
        private float _agentRadius = 0.3f;

        [SerializeField, Tooltip("A body's height: doorways are only a little higher, walkways raise the floor under some of them")]
        private float _agentHeight = 1.8f;

        private const int NotWalkable = 1;
        private const int BothDoorways = 3;
        private const int TestColumns = 3;
        private const string KeyRoomSide = "Wall Doorways";
        public const string UpperWall = "Wall Upper";

        private static readonly Vector2Int[] s_steps = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        private readonly List<CatacombRoomComponent> _rooms = new();
        private readonly List<Pose> _doorways = new();
        private string[] _titles = Array.Empty<string>();
        private Transform _content;
        private CatacombRoomComponent _hall;
        private int[] _keyCells;
        private Texture2D _map;
        private NavMeshDataInstance _navMesh;
        private int _seed;
        private int _version;

        private void Update()
        {
            MatchComponent match = DungeonContext.Instance != null ? DungeonContext.Instance.Match : null;

            if (match != null && match.Object != null && match.Object.IsValid && match.Seed != 0 && match.Seed != _seed)
                Generate(match.Seed, match.IsTest);
        }

        private void OnDestroy()
        {
            if (_navMesh.valid)
                NavMesh.RemoveNavMeshData(_navMesh);
        }

        /// Lays the rooms of the seed out (Dungeon Test: its few rooms, the first of them first in Rooms); the old layout is gone at once.
        public void Generate(int seed, bool isTest = false)
        {
            _seed = seed;
            _version++;
            _rooms.Clear();

            if (_content != null)
            {
                foreach (MeshFilter filter in _content.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh != null && filter.sharedMesh.name.StartsWith("Combined Mesh"))
                        Destroy(filter.sharedMesh);
                }

                _content.gameObject.SetActive(false);
                Destroy(_content.gameObject);
            }

            _content = new GameObject("[Generated]").transform;
            _content.SetParent(transform, false);
            Plan plan = isTest ? LayTest(seed) : Lay(seed);
            _titles = new string[plan.Rooms.Length];
            _keyCells = plan.KeyCells;
            _hall = plan.KeyCells.Length > 0 ? Instantiate(_keyRoom, CellCenter(KeyCell), Quaternion.Euler(0f, plan.KeyTurns * 90f, 0f), _content) : null;
            CatacombRoomComponent[] placed = new CatacombRoomComponent[plan.Rooms.Length];

            foreach (int cell in plan.KeyCells)
                _titles[cell] = _keyRoom.Title;

            for (int cell = 0; cell < plan.Rooms.Length; cell++)
            {
                if (plan.Rooms[cell] == null)
                    continue;

                CatacombRoomComponent room = Instantiate(plan.Rooms[cell], CellCenter(cell), Quaternion.Euler(0f, plan.Turns[cell] * 90f, 0f), _content);
                _titles[cell] = room.Title;
                _rooms.Add(room);
                placed[cell] = room;
                PlaceSides(plan, cell);
            }

            for (int cell = 0; cell < placed.Length; cell++)
                ShareUpperWalls(plan, placed, cell);

            if (_hall != null)
            {
                _rooms.Add(_hall);
                WallKeyRoom(plan);
            }

            for (int z = 0; z <= _grid; z++)
            {
                for (int x = 0; x <= _grid; x++)
                {
                    if (IsFilled(plan, x - 1, z - 1) || IsFilled(plan, x, z - 1) || IsFilled(plan, x - 1, z) || IsFilled(plan, x, z))
                        Instantiate(_post, Corner(x, z), Quaternion.identity, _content);
                }
            }

            StaticBatchingUtility.Combine(StaticParts(), _content.gameObject);

            if (_map != null)
                Destroy(_map);

            _map = Paint(plan);
            CollectDoorways(plan);
        }

        /// Host only: the walkable surface of the whole floor, the key room included.
        public void BakeNavMesh()
        {
            if (_navMesh.valid)
                NavMesh.RemoveNavMeshData(_navMesh);

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = _agentRadius;
            settings.agentHeight = _agentHeight;
            settings.overrideVoxelSize = true;
            settings.voxelSize = _voxelSize;
            List<NavMeshBuildMarkup> markups = new();
            List<NavMeshBuildSource> sources = new();

            foreach (NavMeshModifier modifier in GetComponentsInChildren<NavMeshModifier>())
                markups.Add(new NavMeshBuildMarkup { root = modifier.transform, overrideArea = modifier.overrideArea, area = modifier.area, ignoreFromBuild = modifier.ignoreFromBuild });

            // Tops of walls, solid rock and ceilings are no floor: nothing may stand or open a portal up there.
            foreach (Transform child in GetComponentsInChildren<Transform>())
            {
                if (child.name.StartsWith("Wall") || child.name.StartsWith("Ceiling") || child.name.StartsWith("Catacomb"))
                    markups.Add(new NavMeshBuildMarkup { root = child, overrideArea = true, area = NotWalkable });
            }

            NavMeshBuilder.CollectSources(transform, 1, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
            // Down to the floors of the pits, but not of the chasms: nothing walks down there.
            // Up to the head of the colossus, 44 m high, and down to the deepest storeys of the rooms, 10 m under the floor.
            Bounds bounds = new Bounds(transform.position + Vector3.up * 17.5f, new Vector3(Size + 2f, 57f, Size + 2f));
            _navMesh = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity));
        }

        public string GetTitle(Vector3 position)
        {
            return GetTitle(GetCell(position));
        }

        /// The cell under a point, row by row from the south-west corner; points outside fall to the nearest border cell.
        public int GetCell(Vector3 position)
        {
            Vector3 local = position - transform.position;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / _pitch + _grid * 0.5f), 0, _grid - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(local.z / _pitch + _grid * 0.5f), 0, _grid - 1);

            return z * _grid + x;
        }

        /// In a cell of the key room or next to one.
        public bool IsNearKeyRoom(Vector3 position)
        {
            return Vector3.Distance(position, CellCenter(KeyCell)) < _pitch * 1.2f
                || _isKeyRoomLong && _hall != null && Vector3.Distance(position, _hall.transform.TransformPoint(Vector3.forward * _pitch)) < _pitch * 1.2f;
        }

        public string GetTitle(int cell)
        {
            return cell < _titles.Length ? _titles[cell] : string.Empty;
        }

        /// The maze: a random spanning tree grown from the key room opens one doorway of a passage, sometimes both; a share of
        /// the remaining walls get a doorway anyway for loops. The key room opens both doorways on all four sides. Corner cells
        /// draw from the corner rooms, the rest from the others, by weight within their limits.
        public Plan Lay(int seed)
        {
            System.Random random = new System.Random(seed);
            int count = _grid * _grid;
            int key = KeyCell;
            Plan plan = NewPlan();
            plan.KeyTurns = _isKeyRoomLong ? random.Next(4) : 0;
            // Turn 0 points the room north, 1 east, 2 south, 3 west.
            plan.KeyCells = _isKeyRoomLong ? new[] { key, Neighbour(key, s_steps[(5 - plan.KeyTurns) % 4]) } : new[] { key };
            bool[] visited = new bool[count];
            Stack<int> stack = new();
            List<int> next = new();

            foreach (int cell in plan.KeyCells)
            {
                visited[cell] = true;
                stack.Push(cell);
            }

            while (stack.Count > 0)
            {
                int cell = stack.Peek();
                next.Clear();

                foreach (Vector2Int step in s_steps)
                {
                    int neighbour = Neighbour(cell, step);

                    if (neighbour >= 0 && !visited[neighbour])
                        next.Add(neighbour);
                }

                if (next.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                int chosen = next[random.Next(next.Count)];
                Open(plan, cell, chosen, 1 << random.Next(2) | (random.NextDouble() < _loops ? BothDoorways : 0));
                visited[chosen] = true;
                stack.Push(chosen);
            }

            for (int cell = 0; cell < count; cell++)
            {
                if (cell % _grid < _grid - 1 && random.NextDouble() < _loops)
                    plan.East[cell] |= 1 << random.Next(2);

                if (cell / _grid < _grid - 1 && random.NextDouble() < _loops)
                    plan.North[cell] |= 1 << random.Next(2);
            }

            foreach (int cell in plan.KeyCells)
            {
                foreach (Vector2Int step in s_steps)
                {
                    int neighbour = Neighbour(cell, step);

                    if (!IsKey(plan, neighbour))
                        Open(plan, cell, neighbour, BothDoorways);
                    else if (neighbour == cell + 1)
                        plan.East[cell] = 0;
                    else if (neighbour == cell + _grid)
                        plan.North[cell] = 0;
                }
            }

            int[] used = new int[_kinds.Length];

            for (int cell = 0; cell < count; cell++)
            {
                int corner = CornerTurns(cell);
                plan.Rooms[cell] = IsKey(plan, cell) ? null : _kinds[PickKind(random, used, corner >= 0)].Prefab;
                plan.Turns[cell] = corner >= 0 ? corner : random.Next(4);
            }

            return plan;
        }

        /// Dungeon Test: the test rooms (else a random room of the pool, one with a team start if any has it) in rows of three east
        /// from the middle cell, the next row north of it, both doorways open between neighbours, rock all around. The key room, when
        /// it is one of the test rooms, keeps the middle cell (and the one north of it), the rows start east of it.
        public Plan LayTest(int seed)
        {
            System.Random random = new System.Random(seed);
            Plan plan = NewPlan();
            bool hasKeyRoom = _keyRoom != null && Array.IndexOf(_testRooms, _keyRoom.name) >= 0;
            plan.KeyCells = !hasKeyRoom ? Array.Empty<int>() : _isKeyRoomLong ? new[] { KeyCell, KeyCell + _grid } : new[] { KeyCell };
            RoomKind[] pool = _kinds.Where(kind => kind.Prefab.StartSpots != null).ToArray();
            pool = pool.Length > 0 ? pool : _kinds;
            CatacombRoomComponent[] rooms = _kinds.Select(kind => kind.Prefab).Where(room => Array.IndexOf(_testRooms, room.name) >= 0)
                .OrderBy(room => Array.IndexOf(_testRooms, room.name)).Take(TestColumns * (_grid / 2 + 1)).ToArray();
            rooms = rooms.Length > 0 ? rooms : new[] { pool[random.Next(pool.Length)].Prefab };

            for (int i = 0; i < rooms.Length; i++)
            {
                int cell = KeyCell + (hasKeyRoom ? 1 : 0) + i % TestColumns + i / TestColumns * _grid;
                plan.Rooms[cell] = rooms[i];
                plan.Turns[cell] = random.Next(4);
                plan.East[cell] = i % TestColumns < TestColumns - 1 && i + 1 < rooms.Length ? BothDoorways : 0;
                plan.North[cell] = i + TestColumns < rooms.Length ? BothDoorways : 0;
            }

            foreach (int cell in plan.KeyCells)
                plan.East[cell] = plan.Rooms[cell + 1] != null ? BothDoorways : 0;

            return plan;
        }

        /// Parchment map of a layout: the cell maps turned with their rooms, then the walls of the grid inked over them.
        public Texture2D Paint(Plan plan)
        {
            int n = _cellPixels;
            int size = n * _grid;
            Color32[] pixels = new Color32[size * size];

            for (int cell = 0; cell < plan.Rooms.Length; cell++)
            {
                int part = Array.IndexOf(plan.KeyCells, cell);
                Color32[] source = part >= 0 ? KeyMapPart(part) : plan.Rooms[cell] != null && plan.Rooms[cell].Map != null ? plan.Rooms[cell].Map.GetPixels32() : null;
                Color32 fill = IsFilled(plan, cell % _grid, cell / _grid) ? _parchment : _ink;
                Blit(pixels, size, cell % _grid * n, cell / _grid * n, source, n, part >= 0 ? plan.KeyTurns : plan.Turns[cell], fill);
            }

            for (int cell = 0; cell < plan.Rooms.Length; cell++)
            {
                int x = cell % _grid;
                int z = cell / _grid;

                if ((IsFilled(plan, x, z) || IsFilled(plan, x + 1, z)) && !(x < _grid - 1 && IsKey(plan, cell) && IsKey(plan, cell + 1)))
                    Line(pixels, size, x * n, z * n, true, x < _grid - 1 ? plan.East[cell] : 0);

                if ((IsFilled(plan, x, z) || IsFilled(plan, x, z + 1)) && !(IsKey(plan, cell) && IsKey(plan, cell + _grid)))
                    Line(pixels, size, x * n, z * n, false, z < _grid - 1 ? plan.North[cell] : 0);

                if (x == 0 && IsFilled(plan, x, z))
                    Line(pixels, size, x * n - n, z * n, true, 0);

                if (z == 0 && IsFilled(plan, x, z))
                    Line(pixels, size, x * n, z * n - n, false, 0);
            }

            Texture2D map = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Catacombs" };
            map.SetPixels32(pixels);
            map.Apply();

            return map;
        }

        /// Quarter turns that put the blind south and west sides of a corner room outwards in a corner cell; -1 elsewhere.
        private int CornerTurns(int cell)
        {
            int last = _grid - 1;
            int x = cell % _grid;
            int z = cell / _grid;

            if (x != 0 && x != last || z != 0 && z != last)
                return -1;

            return x == 0 ? (z == 0 ? 0 : 1) : (z == 0 ? 3 : 2);
        }

        /// No room twice on a floor; a pool smaller than the floor starts a new round only once every room of it has been laid.
        private int PickKind(System.Random random, int[] used, bool isCorner)
        {
            int round = Enumerable.Range(0, _kinds.Length).Where(i => Fits(i, isCorner)).Min(i => used[i]);
            float total = 0f;

            if (round > 0)
                Debug.LogError($"Catacombs: too few {(isCorner ? "corner" : "ordinary")} rooms for the floor, repeating them");

            for (int i = 0; i < _kinds.Length; i++)
                total += IsFree(i, used, isCorner, round) ? _kinds[i].Weight : 0f;

            float roll = (float)random.NextDouble() * total;
            int kind = 0;

            for (int i = 0; i < _kinds.Length; i++)
            {
                if (!IsFree(i, used, isCorner, round))
                    continue;

                kind = i;
                roll -= _kinds[i].Weight;

                if (roll <= 0f)
                    break;
            }

            used[kind]++;

            return kind;
        }

        private bool IsFree(int kind, int[] used, bool isCorner, int round)
        {
            return Fits(kind, isCorner) && used[kind] == round;
        }

        private bool Fits(int kind, bool isCorner)
        {
            // Without rooms of the right shape any room will do.
            return _kinds[kind].Prefab.IsCorner == isCorner || !Array.Exists(_kinds, k => k.Prefab.IsCorner == isCorner);
        }

        private int Neighbour(int cell, Vector2Int step)
        {
            int x = cell % _grid + step.x;
            int z = cell / _grid + step.y;

            return x >= 0 && x < _grid && z >= 0 && z < _grid ? z * _grid + x : -1;
        }

        private void Open(Plan plan, int a, int b, int doorways)
        {
            int low = Mathf.Min(a, b);

            if (Mathf.Abs(a - b) == 1)
                plan.East[low] |= doorways;
            else
                plan.North[low] |= doorways;
        }

        private int KeyCell => _grid * _grid / 2;

        private bool IsKey(Plan plan, int cell)
        {
            return cell >= 0 && Array.IndexOf(plan.KeyCells, cell) >= 0;
        }

        /// The key room's map holds one cell square per cell it covers, the middle cell's at the bottom.
        private Color32[] KeyMapPart(int part)
        {
            int n = _cellPixels;

            if (_keyRoom.Map == null || _keyRoom.Map.width != n || _keyRoom.Map.height < n * (part + 1))
                return null;

            return _keyRoom.Map.GetPixels(0, part * n, n, n).Select(color => (Color32)color).ToArray();
        }

        private Plan NewPlan()
        {
            int count = _grid * _grid;

            return new Plan { Rooms = new CatacombRoomComponent[count], Turns = new int[count], East = new int[count], North = new int[count] };
        }

        /// A room or the key room stands in the cell; outside the grid and rock are empty.
        private bool IsFilled(Plan plan, int x, int z)
        {
            int cell = z * _grid + x;

            return x >= 0 && x < _grid && z >= 0 && z < _grid && (IsKey(plan, cell) || plan.Rooms[cell] != null);
        }

        /// The east and north sides of a cell, the west and south ones towards the border or rock; sides of the key room are its
        /// own walls. East and west sides turn -90°, so local +X runs north and bit 1 is always the doorway farther from the south-west.
        private void PlaceSides(Plan plan, int cell)
        {
            int x = cell % _grid;
            int z = cell / _grid;
            Vector3 center = CellCenter(cell);
            float half = _pitch * 0.5f;

            if (!(x < _grid - 1 && IsKey(plan, cell + 1)))
                Side(center + Vector3.right * half, -90f, x < _grid - 1 ? plan.East[cell] : 0);

            if (!IsKey(plan, cell + _grid))
                Side(center + Vector3.forward * half, 0f, z < _grid - 1 ? plan.North[cell] : 0);

            if (!IsFilled(plan, x - 1, z))
                Side(center + Vector3.left * half, -90f, 0);

            if (!IsFilled(plan, x, z - 1))
                Side(center + Vector3.back * half, 0f, 0);
        }

        /// Both sides of a border raise their wall in one place, which would flicker: the lower cell keeps its upper wall, and
        /// the key room's walls, that go on up there, replace any.
        private void ShareUpperWalls(Plan plan, CatacombRoomComponent[] placed, int cell)
        {
            if (placed[cell] == null)
                return;

            Transform room = placed[cell].transform;

            foreach (Transform part in room)
            {
                if (part.name != UpperWall)
                    continue;

                Vector3 outward = part.position - room.position;
                outward.y = 0f;
                int other = GetCell(room.position + outward.normalized * _pitch);

                if (other != cell && (IsKey(plan, other) || other < cell && placed[other] != null && placed[other].transform.Find(UpperWall) != null))
                    part.gameObject.SetActive(false);
            }
        }

        /// The key room's own doorway sides that face rock give way to blind sides.
        private void WallKeyRoom(Plan plan)
        {
            foreach (Transform side in _hall.transform)
            {
                if (side.name != KeyRoomSide)
                    continue;

                int ahead = GetCell(side.position + side.forward);
                int outside = IsKey(plan, ahead) ? GetCell(side.position - side.forward) : ahead;
                bool isOpen = IsFilled(plan, outside % _grid, outside / _grid);
                side.gameObject.SetActive(isOpen);

                if (!isOpen)
                    Instantiate(_sides[0], side.position, side.rotation, _content);
            }
        }

        private void Side(Vector3 position, float yaw, int doorways)
        {
            Instantiate(_sides[doorways], position, Quaternion.Euler(0f, yaw, 0f), _content);
        }

        /// The doorways of every east and north side between two cells, placed as the sides place them.
        private void CollectDoorways(Plan plan)
        {
            _doorways.Clear();
            float half = _pitch * 0.5f;

            for (int cell = 0; cell < plan.Rooms.Length; cell++)
            {
                if (cell % _grid < _grid - 1)
                    AddDoorways(CellCenter(cell) + Vector3.right * half, Quaternion.Euler(0f, -90f, 0f), plan.East[cell]);

                if (cell / _grid < _grid - 1)
                    AddDoorways(CellCenter(cell) + Vector3.forward * half, Quaternion.identity, plan.North[cell]);
            }
        }

        private void AddDoorways(Vector3 side, Quaternion rotation, int doorways)
        {
            for (int i = 0; i < 2; i++)
            {
                if ((doorways & 1 << i) != 0)
                    _doorways.Add(new Pose(side + rotation * Vector3.right * ((i * 2 - 1) * _doorOffset), rotation));
            }
        }

        /// Readable meshes of the layout that never move or change: nothing networked, physical, animated or flickering above them.
        private GameObject[] StaticParts()
        {
            List<GameObject> parts = new();

            foreach (MeshRenderer renderer in _content.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && filter.sharedMesh.isReadable && IsStatic(renderer.transform))
                    parts.Add(renderer.gameObject);
            }

            return parts.ToArray();
        }

        private bool IsStatic(Transform part)
        {
            for (; part != _content; part = part.parent)
            {
                if (part.TryGetComponent(out NetworkObject _) || part.TryGetComponent(out Rigidbody _) || part.TryGetComponent(out Animator _)
                    || part.TryGetComponent(out Animation _) || part.TryGetComponent(out FlickerLightComponent _))
                    return false;
            }

            return true;
        }

        private Vector3 CellCenter(int cell)
        {
            float offset = (_grid - 1) * 0.5f;

            return transform.position + new Vector3((cell % _grid - offset) * _pitch, 0f, (cell / _grid - offset) * _pitch);
        }

        private Vector3 Corner(int x, int z)
        {
            return transform.position + new Vector3((x - _grid * 0.5f) * _pitch, 0f, (z - _grid * 0.5f) * _pitch);
        }

        /// Copies a cell map turned by quarter turns (clockwise seen from above, as a room turned by +90° yaw).
        private void Blit(Color32[] target, int size, int left, int bottom, Color32[] source, int n, int turns, Color32 fill)
        {
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    (int si, int sj) = turns switch
                    {
                        1 => (n - 1 - j, i),
                        2 => (n - 1 - i, n - 1 - j),
                        3 => (j, n - 1 - i),
                        _ => (i, j)
                    };

                    target[(bottom + j) * size + left + i] = source != null && source.Length == n * n ? source[sj * n + si] : fill;
                }
            }
        }

        /// The east (or north) side of the cell at left/bottom as an ink stroke; open doorways leave their stretch out.
        private void Line(Color32[] target, int size, int left, int bottom, bool isEast, int doorways)
        {
            int n = _cellPixels;
            int gap = Mathf.RoundToInt(_doorWidth / _pitch * n * 0.5f);
            int offset = Mathf.RoundToInt(_doorOffset / _pitch * n);
            int across = (isEast ? left : bottom) + n;

            for (int t = 0; t < n; t++)
            {
                int along = (isEast ? bottom : left) + t;
                bool isDoorway = (doorways & 1) != 0 && Mathf.Abs(t - n / 2 + offset) < gap || (doorways & 2) != 0 && Mathf.Abs(t - n / 2 - offset) < gap;

                if (isDoorway || along < 0 || along >= size)
                    continue;

                for (int c = Mathf.Max(0, across - 2); c <= Mathf.Min(size - 1, across + 1); c++)
                    target[isEast ? along * size + c : c * size + along] = _ink;
            }
        }
    }
}
