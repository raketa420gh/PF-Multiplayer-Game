using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Scripts.Dungeon
{
    /// Host-side orchestration: sessions on join, adventurer spawns, dungeon population, portals and match reset.
    /// A session holds one floor (DungeonAdmission.Floor): players arrive from the hub on the first one and from the
    /// floor above on deeper ones, and enter as soon as their kit is loaded. The floor is populated and its clock starts
    /// when the first adventurer reaches it; its ways down hand adventurers over to the next floor's session.
    public sealed class DungeonDirector : MonoBehaviour
    {
        [Serializable]
        public sealed class FloorLayout
        {
            public string Title;
            public Transform[] PlayerSpawns;
            /// Houses adventurers start in, their children are the spots: every team gets a house of its own.
            public Transform[] SpawnHouses;
            public Transform[] MonsterSpawns;
            /// Monsters that always stand at their points, unlike the random ones of MonsterSpawns.
            public MonsterPlacement[] Monsters;
            public ContainerComponent[] Containers;
            public PortalComponent[] EscapePortals;
            /// Escape portals show up one by one at DungeonConfig.EscapePortalTimes.
            /// Half side of the square around Center where escape portals open at random; 0 keeps them in place.
            public float EscapeArea;
            /// Ways down, opened halfway through the floor's clock; they hand adventurers over to the next floor's session.
            public PortalComponent[] DescendPortals;
            /// Where adventurers coming down from the floor above appear (the spawns of a deeper floor's session).
            public Transform[] Arrivals;
            public Transform BossSpawn;
            public Vector3 Center;
            public float Radius = 30f;
        }

        [Serializable]
        public sealed class MonsterPlacement
        {
            public Transform Point;
            public NetworkObject Prefab;
        }

        [Serializable]
        private sealed class MonsterKind
        {
            public NetworkObject Prefab;
            public float Weight = 1f;
        }

        public MatchComponent Match => _match;
        public IReadOnlyList<FloorLayout> Floors => _floors;
        /// Dungeon Test: monsters an adventurer may call in, the floor's ones, the room-only ones and the boss.
        public IReadOnlyList<NetworkObject> TestMonsters => _testMonsters ??= Array.ConvertAll(_monsters, kind => kind.Prefab).Concat(_testExtras ?? Array.Empty<NetworkObject>()).Append(_bossPrefab).Where(prefab => prefab != null).ToArray();

        private const int AltarAttempts = 60;
        /// Metres the floor around an altar may differ in height.
        private const float AltarFloorTolerance = 0.05f;
        /// The level's own colliders.
        private const int WorldMask = 1;

        [SerializeField]
        private NetworkEvents _networkEvents;

        [SerializeField]
        private DungeonAdmission _admission;

        [SerializeField]
        private NetworkObject _sessionPrefab;

        [SerializeField]
        private NetworkObject _adventurerPrefab;

        [SerializeField]
        private NetworkObject _matchPrefab;

        [SerializeField]
        private DungeonConfig _config;

        [SerializeField]
        private FloorLayout[] _floors = new FloorLayout[MatchComponent.FloorCount];

        [SerializeField, Tooltip("Lays out its floor anew for every run; its rooms bring the starts, monsters, containers and traps")]
        private CatacombGenerator _catacombs;

        [SerializeField]
        private MonsterKind[] _monsters;

        [SerializeField]
        private NetworkObject _bossPrefab;

        [SerializeField, Tooltip("Dungeon Test: monsters placed only by rooms or props (no random pick), callable from the F2 panel too")]
        private NetworkObject[] _testExtras;

        [SerializeField, Range(0f, 1f)]
        private float _monsterSpawnChance = 0.8f;

        [SerializeField, Tooltip("Dungeon Test: a called monster appears this far ahead of the adventurer")]
        private float _testSpawnDistance = 5f;

        [SerializeField, Tooltip("Dungeon Test: one of each stands in a row in the first room, to test loot")]
        private NetworkObject[] _testChests;

        [SerializeField, Tooltip("Dungeon Test: the middle of the chest row in room space (the Colossus Works north wall, behind the start) and the step between chests")]
        private Vector3 _testChestRow = new(12.4f, 0f, 16.2f);

        [SerializeField]
        private float _testChestGap = 1.45f;

        [SerializeField, Tooltip("Altar of resurrection: a few stand on a generated floor, in Dungeon Test one by the start")]
        private NetworkObject _altarPrefab;

        [SerializeField]
        private int _altarCount = 4;

        [SerializeField, Tooltip("Altars of one floor stand at least this far from each other")]
        private float _altarSpacing = 70f;

        [SerializeField, Tooltip("Free floor an altar wants around itself: off the walls, the chests and the props")]
        private float _altarClearance = 1.6f;

        [SerializeField, Tooltip("Dungeon Test: the altar stands this far from the start spots")]
        private float _testAltarDistance = 5f;

        [SerializeField]
        private float _resetDelay = 8f;

        [SerializeField, Tooltip("Distance from walls and obstacles a randomly placed escape portal keeps")]
        private float _portalClearance = 1.2f;

        [SerializeField]
        private int _portalAttempts = 60;

        [SerializeField, Tooltip("Vertical reach when snapping a random escape portal point to the NavMesh; floors may be hilly")]
        private float _portalSnap = 6f;

        [SerializeField, Tooltip("A spawn point closer than this to an adventurer counts as taken")]
        private float _spawnSpacing = 12f;

        [SerializeField, Tooltip("Spawn spots inside furnished houses snap to the nearest walkable point within this distance")]
        private float _spawnSnap = 1.5f;

        [SerializeField, Tooltip("Teams start in houses at least this far apart while there are such houses left")]
        private float _houseSpacing = 45f;

        [SerializeField, Tooltip("No monster stands closer than this to an adventurer spawn spot, so nobody is aggroed while still loading in")]
        private float _spawnSafety = 18f;

        [SerializeField, Tooltip("How many houses (catacomb start rooms) are kept monster-free for team starts; one per team at most")]
        private int _safeStarts = 12;

        private readonly List<NetworkObject> _spawned = new();
        private readonly List<Vector3> _spawnSpots = new();
        private readonly List<Transform> _safeHouses = new();
        private readonly List<PlayerSessionComponent> _sessions = new();
        private readonly Dictionary<int, Transform> _teamHouses = new();
        private readonly Dictionary<int, int> _teamSpawns = new();
        private readonly bool[] _populated = new bool[MatchComponent.FloorCount];
        private readonly int[] _escapeOpened = new int[MatchComponent.FloorCount];
        private readonly bool[] _descendOpened = new bool[MatchComponent.FloorCount];
        private NetworkObject[] _testMonsters;
        private NetworkRunner _runner;
        private MatchComponent _match;
        private float _finishedAt = -1f;
        private int _seed;

        private void OnEnable()
        {
            _networkEvents.PlayerJoined.AddListener(OnPlayerJoined);
            _networkEvents.PlayerLeft.AddListener(OnPlayerLeft);
            _networkEvents.OnShutdown.AddListener(OnShutdown);
        }

        private void OnDisable()
        {
            _networkEvents.PlayerJoined.RemoveListener(OnPlayerJoined);
            _networkEvents.PlayerLeft.RemoveListener(OnPlayerLeft);
            _networkEvents.OnShutdown.RemoveListener(OnShutdown);
        }

        private void Update()
        {
            if (_runner == null || !_runner.IsServer || _match == null)
                return;

            foreach (PlayerSessionComponent session in _sessions)
            {
                if (session.State == SessionState.Lobby && session.HasLoadedKit)
                    SpawnAdventurer(session);
            }

            if (_match.State == MatchState.Running)
                UpdateRunning();
            else if (_match.State == MatchState.Finished && Time.time - _finishedAt > _resetDelay)
                ResetDungeon();
        }

        /// Host, Dungeon Test: a monster of TestMonsters a few steps ahead of the adventurer, facing them; an index past the list
        /// takes every monster away.
        public void SpawnTestMonster(int index, AdventurerComponent adventurer)
        {
            if (_match == null || !_match.IsTest || adventurer == null)
                return;

            if (index >= TestMonsters.Count)
            {
                _spawned.RemoveAll(obj =>
                {
                    bool isMonster = obj != null && obj.IsValid && obj.TryGetComponent(out MonsterComponent _);

                    if (isMonster)
                        _runner.Despawn(obj);

                    return isMonster;
                });

                return;
            }

            Transform body = adventurer.transform;
            Vector3 point = body.position + body.forward * _testSpawnDistance;
            Vector3 position = NavMesh.SamplePosition(point, out NavMeshHit hit, _testSpawnDistance, NavMesh.AllAreas) ? hit.position : point;
            Quaternion rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-body.forward, Vector3.up), Vector3.up);
            _spawned.Add(_runner.Spawn(TestMonsters[index], position, rotation, PlayerRef.None, (_, obj) => obj.GetComponent<MonsterComponent>().Setup(adventurer.Floor)));
        }

        /// Host: an altar of resurrection raises the fallen at the point, bare (the gear stays in the body) and with a share of
        /// the health; the run's kills and experience go on.
        public void Revive(PlayerSessionComponent session, Vector3 position, Quaternion rotation, float healthShare)
        {
            if (session.State != SessionState.Dead)
                return;

            byte floor = (byte)Mathf.Clamp(_admission != null ? _admission.Floor : MatchComponent.EntryFloor, 1, _floors.Length);
            AdventurerComponent adventurer = _runner.Spawn(_adventurerPrefab, position, rotation, session.Object.InputAuthority,
                (_, obj) => obj.GetComponent<AdventurerComponent>().Setup(session.ClassId, session, floor, session.Team)).GetComponent<AdventurerComponent>();
            int health = Mathf.Max(1, Mathf.RoundToInt(adventurer.Fighter.Health.MaxHealth * healthShare));
            adventurer.Arrive(new FloorTransfer.Carry(floor, health, session.LastRunKills, session.LastRunExperience, Array.Empty<byte>()));
            session.OnAdventurerSpawned(adventurer);
        }

        /// What an adventurer leaves behind for the whole run (the body, a soul heart on the floor) is gone with the dungeon.
        public void Track(NetworkObject spawned)
        {
            _spawned.Add(spawned);
        }

        private void SpawnAdventurer(PlayerSessionComponent session)
        {
            if (_match.State == MatchState.Finished)
                ResetDungeon();

            int floor = Mathf.Clamp(_admission != null ? _admission.Floor : MatchComponent.EntryFloor, 1, _floors.Length);

            if (!_populated[floor - 1])
            {
                _seed = Environment.TickCount;

                for (int i = 0; i < _floors.Length; i++)
                {
                    CloseEscapePortals(i);
                    SetDescendPortal(i, false);
                }

                if (IsGenerated(floor - 1))
                {
                    bool isTest = _admission != null && _admission.Mode == QueueMode.Test;
                    _match.SetSeed(_seed | 1, isTest);
                    _catacombs.Generate(_seed | 1, isTest);
                    _catacombs.BakeNavMesh();
                }

                Populate(floor - 1);
            }

            if (_match.State != MatchState.Running)
                StartMatch(floor);

            session.EnsureKit();

            PlayerRef player = session.Object.InputAuthority;
            Transform point = TakeSpawn(floor - 1, _admission != null ? _admission.TeamOf(player) : -1 - player.PlayerId);
            FloorTransfer.Carry arrival = session.Arrival != null && session.Arrival.Floor == floor ? session.Arrival : null;

            Vector3 position = NavMesh.SamplePosition(point.position, out NavMeshHit hit, _spawnSnap, NavMesh.AllAreas) ? hit.position : point.position;

            NetworkObject adventurer = _runner.Spawn(_adventurerPrefab, position, point.rotation, player, (_, obj) =>
            {
                AdventurerComponent component = obj.GetComponent<AdventurerComponent>();
                component.Setup(session.ClassId, session, (byte)floor, _admission != null ? _admission.TeamOf(player) : AdventurerComponent.NoTeam);
                component.Inventory.CopyFrom(session.Kit);

                if (arrival != null)
                    component.Arrive(arrival);
            });

            session.OnAdventurerSpawned(adventurer.GetComponent<AdventurerComponent>());
        }

        /// Teammates share a house, every team gets its own one away from the others.
        private Transform TakeSpawn(int floorIndex, int team)
        {
            if (_safeHouses.Count == 0)
                return TakeSpawn(_floors[floorIndex]);

            if (!_teamHouses.TryGetValue(team, out Transform house))
            {
                List<Transform> free = new();
                List<Transform> far = new();

                foreach (Transform candidate in _safeHouses)
                {
                    if (_teamHouses.ContainsValue(candidate))
                        continue;

                    free.Add(candidate);

                    if (IsFarFrom(_teamHouses.Values, candidate.position))
                        far.Add(candidate);
                }

                List<Transform> pool = far.Count > 0 ? far : free.Count > 0 ? free : _safeHouses;
                house = pool[UnityEngine.Random.Range(0, pool.Count)];
                _teamHouses[team] = house;
            }

            _teamSpawns.TryGetValue(team, out int index);
            _teamSpawns[team] = index + 1;

            return house.childCount > 0 ? house.GetChild(index % house.childCount) : house;
        }

        private bool IsFarFrom(IEnumerable<Transform> houses, Vector3 position)
        {
            foreach (Transform taken in houses)
            {
                if ((taken.position - position).sqrMagnitude < _houseSpacing * _houseSpacing)
                    return false;
            }

            return true;
        }

        /// A random spawn point of the floor (its arrivals on a deeper floor) that no adventurer stands near yet; any if all are taken.
        private Transform TakeSpawn(FloorLayout floor)
        {
            Transform[] points = floor.PlayerSpawns.Length > 0 ? floor.PlayerSpawns : floor.Arrivals;
            List<Transform> free = new();

            foreach (Transform point in points)
            {
                if (!IsTaken(point.position))
                    free.Add(point);
            }

            if (free.Count == 0)
                free.AddRange(points);

            return free[UnityEngine.Random.Range(0, free.Count)];
        }

        private bool IsTaken(Vector3 point)
        {
            foreach (PlayerSessionComponent session in _sessions)
            {
                if (session != null && session.Adventurer != null && (session.Adventurer.transform.position - point).sqrMagnitude < _spawnSpacing * _spawnSpacing)
                    return true;
            }

            return false;
        }

        private void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            _runner = runner;

            if (!runner.IsServer)
                return;

            if (_match == null)
                _match = runner.Spawn(_matchPrefab).GetComponent<MatchComponent>();

            NetworkObject session = runner.Spawn(_sessionPrefab, Vector3.zero, Quaternion.identity, player);
            runner.SetPlayerObject(player, session);
            _sessions.Add(session.GetComponent<PlayerSessionComponent>());
        }

        private void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer || !runner.TryGetPlayerObject(player, out NetworkObject session))
                return;

            PlayerSessionComponent component = session.GetComponent<PlayerSessionComponent>();
            AdventurerComponent adventurer = component.Adventurer;

            if (adventurer != null)
                runner.Despawn(adventurer.Object);

            _sessions.Remove(component);
            runner.Despawn(session);
        }

        /// The server or host left: the run is over for everyone, back to the hub with the kit the player came in with.
        private void OnShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            if (reason != ShutdownReason.Ok && _runner != null && !GameServer.IsDedicated)
                SceneTravel.Load(runner, SceneTravel.HubScene, SceneTravel.HubTitle);
        }

        private void StartMatch(int firstFloor)
        {
            Array.Clear(_escapeOpened, 0, _escapeOpened.Length);
            Array.Clear(_descendOpened, 0, _descendOpened.Length);
            Vector3[] centers = new Vector3[MatchComponent.FloorCount];
            float[] radii = new float[MatchComponent.FloorCount];
            Vector3[] finals = new Vector3[MatchComponent.FloorCount];
            System.Random random = new System.Random(_seed);

            for (int i = 0; i < MatchComponent.FloorCount; i++)
            {
                FloorLayout floor = _floors[i];
                centers[i] = floor.Center;
                radii[i] = floor.Radius;
                Vector2 offset = new Vector2((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * floor.Radius * 0.8f;
                // Dungeon Test: the swarm closes on the one room in the middle.
                finals[i] = floor.Center + (_match.IsTest ? Vector3.zero : new Vector3(offset.x, 0f, offset.y));
            }

            _match.Begin(centers, radii, finals, firstFloor);
        }

        private void UpdateRunning()
        {
            for (int i = 0; i < _floors.Length; i++)
            {
                // A deeper floor is a new dungeon: fresh loot, monsters and a full swarm timer from the first arrival.
                if (!_populated[i] && AnyAdventurerOnFloor(i + 1))
                {
                    Populate(i);
                    _match.BeginFloor(i + 1);
                }

                float elapsed = _match.GetElapsed(i + 1);

                if (!_descendOpened[i] && elapsed >= _config.DescendPortalTime)
                {
                    _descendOpened[i] = true;
                    SetDescendPortal(i, true);
                }

                float[] times = _config.EscapePortalTimes;

                while (_escapeOpened[i] < _floors[i].EscapePortals.Length && elapsed >= times[Mathf.Min(_escapeOpened[i], times.Length - 1)])
                    OpenEscapePortal(i, _escapeOpened[i]++);
            }

            // A run ends as soon as nobody is left inside, so the next arrival gets a fresh dungeon and a full swarm timer.
            if (_match.Elapsed > 5f && !AnyAdventurerAlive())
            {
                _match.Finish();
                _finishedAt = Time.time;
            }
        }

        private bool AnyAdventurerOnFloor(int floor)
        {
            foreach (PlayerSessionComponent session in _sessions)
            {
                if (session != null && session.State == SessionState.InDungeon && session.Adventurer != null && session.Adventurer.Floor == floor)
                    return true;
            }

            return false;
        }

        private bool AnyAdventurerAlive()
        {
            foreach (PlayerSessionComponent session in _sessions)
            {
                if (session != null && session.State == SessionState.InDungeon)
                    return true;
            }

            return false;
        }

        private void Populate(int floorIndex)
        {
            _populated[floorIndex] = true;
            System.Random random = new System.Random(_seed + floorIndex);
            FloorLayout floor = _floors[floorIndex];
            byte level = (byte)(floorIndex + 1);
            CollectSpawnSpots(floorIndex);

            foreach (ContainerComponent container in floor.Containers)
            {
                if (container == null)
                    continue;

                container.ResetContainer();
                container.Fill(container.LootTable, random.Next());
            }

            if (floor.BossSpawn != null && _bossPrefab != null && _config.IsMonstersEnabled && !_match.IsTest)
            {
                NetworkObject boss = _runner.Spawn(_bossPrefab, floor.BossSpawn.position, floor.BossSpawn.rotation, PlayerRef.None,
                    (_, obj) => obj.GetComponent<MonsterComponent>().Setup(level));
                _spawned.Add(boss);
            }

            foreach (Transform point in floor.MonsterSpawns)
            {
                if (random.NextDouble() <= _monsterSpawnChance)
                    SpawnMonster(Pick(_monsters, random, m => m.Weight).Prefab, point, level);
            }

            foreach (MonsterPlacement placement in floor.Monsters)
                SpawnMonster(placement.Prefab, placement.Point, level);

            if (!IsGenerated(floorIndex))
                return;

            if (_catacombs.Door != null)
            {
                foreach (Pose doorway in _catacombs.Doorways)
                    _spawned.Add(_runner.Spawn(_catacombs.Door, doorway.position, doorway.rotation));
            }

            foreach (CatacombRoomComponent room in _catacombs.Rooms)
            {
                foreach (MonsterPlacement placement in room.Containers)
                    SpawnContainer(placement.Prefab, placement.Point.position, placement.Point.rotation, random);

                for (int i = 0; _match.IsTest && room == _catacombs.Rooms[0] && i < _testChests.Length; i++)
                {
                    Vector3 local = _testChestRow + Vector3.right * ((i - (_testChests.Length - 1) * 0.5f) * _testChestGap);
                    SpawnContainer(_testChests[i], room.transform.TransformPoint(local), room.transform.rotation, random);
                }

                // Trap markers also place what is spawned as is, a spider nest among them: it learns its floor.
                foreach (MonsterPlacement placement in room.Traps)
                {
                    _spawned.Add(_runner.Spawn(placement.Prefab, placement.Point.position, placement.Point.rotation, PlayerRef.None, (_, obj) =>
                    {
                        if (obj.TryGetComponent(out SpiderNestComponent nest))
                            nest.Setup(level);
                    }));
                }

                // Dungeon Test: every monster the test rooms are laid out with, so a run plays the same each time.
                foreach (MonsterPlacement placement in room.Monsters)
                {
                    if (_match.IsTest || random.NextDouble() <= _monsterSpawnChance)
                        SpawnMonster(placement.Prefab != null ? placement.Prefab : Pick(_monsters, random, m => m.Weight).Prefab, placement.Point, level);
                }
            }

            SpawnAltars(random);
        }

        /// Altars of resurrection of a generated floor: a few in rooms far from each other and from the starts, the same ones
        /// for a seed; in Dungeon Test one by the start of the first room, at the same spot every run.
        private void SpawnAltars(System.Random random)
        {
            if (_altarPrefab == null)
                return;

            List<Vector3> altars = new();

            if (_match.IsTest)
            {
                CatacombRoomComponent room = _catacombs.Rooms[0];
                Transform start = room.StartSpots != null ? room.StartSpots : room.transform;
                TrySpawnAltar(start.position, _testAltarDistance, _testAltarDistance * 1.5f, new System.Random(0), altars);

                return;
            }

            List<CatacombRoomComponent> rooms = new(_catacombs.Rooms);

            while (rooms.Count > 0 && altars.Count < _altarCount)
            {
                int pick = random.Next(rooms.Count);
                TrySpawnAltar(rooms[pick].transform.position, 0f, _catacombs.Pitch * 0.4f, random, altars);
                rooms.RemoveAt(pick);
            }
        }

        /// Tries points of the ring around the centre until one will do; the altar faces the centre.
        private void TrySpawnAltar(Vector3 center, float minRadius, float maxRadius, System.Random random, List<Vector3> altars)
        {
            for (int i = 0; i < AltarAttempts; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                Vector3 point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Mathf.Lerp(minRadius, maxRadius, (float)random.NextDouble());

                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1f, NavMesh.AllAreas) || !IsAltarSpot(hit.position, altars) || !IsLevelFloor(hit.position, out Vector3 floor))
                    continue;

                Vector3 facing = Vector3.ProjectOnPlane(center - floor, Vector3.up);
                _spawned.Add(_runner.Spawn(_altarPrefab, floor, facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Quaternion.identity));
                altars.Add(floor);

                return;
            }
        }

        /// The floor under a NavMesh point (the mesh floats a little over it), if it is level and bare all around: no step, no
        /// edge of a dais, no rubble, nothing overhead.
        private bool IsLevelFloor(Vector3 position, out Vector3 floor)
        {
            floor = position;

            if (!Physics.Raycast(position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1f, WorldMask, QueryTriggerInteraction.Ignore))
                return false;

            floor = hit.point;

            for (int i = 0; i < 8; i++)
            {
                Vector3 around = floor + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * _altarClearance;

                if (!Physics.Raycast(around + Vector3.up * 0.5f, Vector3.down, out hit, 1f, WorldMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - floor.y) > AltarFloorTolerance)
                    return false;
            }

            return !Physics.CheckBox(floor + Vector3.up * 1.5f, new Vector3(_altarClearance, 1.35f, _altarClearance), Quaternion.identity, WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// Off the walls and whatever is spawned already, away from the other altars and (in a run) from the starts, and on the
        /// walkable surface the doorways are on, not on an island of it.
        private bool IsAltarSpot(Vector3 position, List<Vector3> altars)
        {
            if (!NavMesh.FindClosestEdge(position, out NavMeshHit edge, NavMesh.AllAreas) || edge.distance < _altarClearance || (!_match.IsTest && IsNearSpawn(position)))
                return false;

            foreach (Vector3 altar in altars)
            {
                if ((altar - position).sqrMagnitude < _altarSpacing * _altarSpacing)
                    return false;
            }

            foreach (NetworkObject spawned in _spawned)
            {
                if (spawned != null && (spawned.transform.position - position).sqrMagnitude < _altarClearance * _altarClearance * 4f)
                    return false;
            }

            Vector3 doorway = position;
            float nearest = float.MaxValue;

            foreach (Pose pose in _catacombs.Doorways)
            {
                float distance = (pose.position - position).sqrMagnitude;

                if (distance >= nearest)
                    continue;

                nearest = distance;
                doorway = pose.position;
            }

            NavMeshPath path = new();

            return NavMesh.SamplePosition(doorway, out NavMeshHit door, 2f, NavMesh.AllAreas) && NavMesh.CalculatePath(position, door.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        private bool IsGenerated(int floorIndex)
        {
            return _catacombs != null && _catacombs.Floor == floorIndex + 1;
        }

        private void SpawnContainer(NetworkObject prefab, Vector3 position, Quaternion rotation, System.Random random)
        {
            NetworkObject spawned = _runner.Spawn(prefab, position, rotation);
            ContainerComponent container = spawned.GetComponent<ContainerComponent>();
            container.Fill(container.LootTable, random.Next());
            _spawned.Add(spawned);
        }

        /// Teams start in the key room (the Great Hall) or a room next to it; in Dungeon Test in its first room.
        private Transform[] Starts()
        {
            List<Transform> starts = new();

            foreach (CatacombRoomComponent room in _catacombs.Rooms)
            {
                if (room.StartSpots != null && (_match.IsTest ? room == _catacombs.Rooms[0] : _catacombs.IsNearKeyRoom(room.transform.position)))
                    starts.Add(room.StartSpots);
            }

            return starts.ToArray();
        }

        /// Reserves the houses teams may start in, spread apart, and every place an adventurer may appear: monsters keep clear of them.
        private void CollectSpawnSpots(int floorIndex)
        {
            FloorLayout floor = _floors[floorIndex];
            List<Transform> pool = new(IsGenerated(floorIndex) ? Starts() : floor.SpawnHouses ?? Array.Empty<Transform>());
            pool.RemoveAll(house => house == null);
            _safeHouses.Clear();

            while (_safeHouses.Count < _safeStarts && pool.Count > 0)
            {
                List<Transform> far = pool.FindAll(house => IsFarFrom(_safeHouses, house.position));
                List<Transform> from = far.Count > 0 ? far : pool;
                Transform pick = from[UnityEngine.Random.Range(0, from.Count)];
                _safeHouses.Add(pick);
                pool.Remove(pick);
            }

            _spawnSpots.Clear();
            AddSpawnSpots(_safeHouses.ToArray());

            // Dungeon Test: everyone starts in the first room, nobody comes down from a floor above.
            if (_match.IsTest)
                return;

            AddSpawnSpots(floor.PlayerSpawns);
            AddSpawnSpots(floor.Arrivals);
        }

        private void AddSpawnSpots(Transform[] points)
        {
            if (points == null)
                return;

            foreach (Transform point in points)
            {
                if (point == null)
                    continue;

                _spawnSpots.Add(point.position);

                foreach (Transform spot in point)
                    _spawnSpots.Add(spot.position);
            }
        }

        private bool IsNearSpawn(Vector3 position)
        {
            foreach (Vector3 spot in _spawnSpots)
            {
                if ((spot - position).sqrMagnitude < _spawnSafety * _spawnSafety)
                    return true;
            }

            return false;
        }

        private void SpawnMonster(NetworkObject prefab, Transform point, byte level)
        {
            if (!_config.IsMonstersEnabled && !_match.IsTest || IsNearSpawn(point.position))
                return;

            _spawned.Add(_runner.Spawn(prefab, point.position, point.rotation, PlayerRef.None, (_, obj) => obj.GetComponent<MonsterComponent>().Setup(level)));
        }

        private void SetDescendPortal(int floorIndex, bool isActive)
        {
            if (floorIndex + 1 >= _floors.Length)
                return;

            foreach (PortalComponent portal in _floors[floorIndex].DescendPortals)
            {
                if (portal == null)
                    continue;

                if (isActive)
                    portal.Activate();
                else
                    portal.Deactivate();
            }
        }

        private void CloseEscapePortals(int floorIndex)
        {
            foreach (PortalComponent portal in _floors[floorIndex].EscapePortals)
            {
                if (portal != null)
                    portal.Deactivate();
            }
        }

        private void OpenEscapePortal(int floorIndex, int index)
        {
            FloorLayout floor = _floors[floorIndex];
            PortalComponent portal = floor.EscapePortals[index];

            if (portal == null)
                return;

            if (floor.EscapeArea > 0f)
                portal.GetComponent<NetworkTransform>().Teleport(RandomPortalPoint(floor, portal.transform.position), Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));

            portal.Activate();
        }

        /// Random walkable point of the floor square that keeps clear of walls and props.
        private Vector3 RandomPortalPoint(FloorLayout floor, Vector3 fallback)
        {
            for (int i = 0; i < _portalAttempts; i++)
            {
                Vector3 point = floor.Center + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)) * floor.EscapeArea;

                if (NavMesh.SamplePosition(point, out NavMeshHit hit, _portalSnap, NavMesh.AllAreas) && Mathf.Abs(hit.position.x - point.x) + Mathf.Abs(hit.position.z - point.z) < 1f
                    && NavMesh.FindClosestEdge(hit.position, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance >= _portalClearance)
                    return hit.position;
            }

            return fallback;
        }

        private void ResetDungeon()
        {
            foreach (NetworkObject obj in _spawned)
            {
                if (obj != null && obj.IsValid)
                    _runner.Despawn(obj);
            }

            _spawned.Clear();
            _teamHouses.Clear();
            _teamSpawns.Clear();
            Array.Clear(_populated, 0, _populated.Length);
            _match.ResetMatch();
        }

        private static T Pick<T>(T[] options, System.Random random, Func<T, float> weight) where T : class
        {
            float total = 0f;

            foreach (T option in options)
                total += weight(option);

            float roll = (float)random.NextDouble() * total;

            foreach (T option in options)
            {
                roll -= weight(option);

                if (roll <= 0f)
                    return option;
            }

            return options[^1];
        }
    }
}
