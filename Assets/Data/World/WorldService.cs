using System;
using System.Collections.Generic;
using Assets.Data.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Data.World
{
    /// <summary>
    /// Shows the part of the map around the player
    /// </summary>
    public class WorldService : MonoBehaviour
    {
        public const string NAME = "World";
        public const int DefaultSeed = 2026;

        /// <summary>
        /// How far the chunks appear, and how far they are removed
        /// </summary>
        private const float ShowDistance = 15;
        private const float HideDistance = 26;
        private const float WallHeight = 6;

        private readonly Dictionary<Vector2Int, WorldChunk> _chunks = new Dictionary<Vector2Int, WorldChunk>();
        private Transform _ground;
        private readonly List<Vector2Int> _hidden = new List<Vector2Int>();

        public static WorldService Instance { get; private set; }

        public WorldMap Map { get; private set; }

        public Transform Player { get; private set; }

        /// <summary>
        /// Parts of the map that the player saw
        /// </summary>
        public WorldDiscovery Discovery { get; } = new WorldDiscovery();

        public IReadOnlyList<EnemySpawnPoint> EnemySpawns => Map.EnemySpawns;

        /// <summary>
        /// Where the player starts, and comes back after dying
        /// </summary>
        public Vector3 SpawnPosition { get; set; }

        /// <summary>
        /// The ship is in orbit, so there is no ground to draw
        /// </summary>
        public bool IsHidden { get; set; }

        /// <summary>
        /// How far the ground is below its place, while the ship goes up
        /// </summary>
        public float Depth
        {
            get => -_ground.localPosition.y;
            set
            {
                _ground.localPosition = Vector3.down * value;
                GoreService.SetDepth(value);
            }
        }

        /// <summary>
        /// Region where the player is
        /// </summary>
        public Region Region { get; private set; }

        public event Action<Region> RegionChanged;

        /// <summary>
        /// Something was turned on, opened or read
        /// </summary>
        public event Action<WorldObject> Used;

        /// <summary>
        /// Create the map and all the services of it on the opened scene
        /// </summary>
        public static WorldService Create(Scene scene, int seed = DefaultSeed)
        {
            var item = new GameObject(NAME);
            SceneManager.MoveGameObjectToScene(item, scene);
            var world = item.AddComponent<WorldService>();
            world.Map = new WorldMap(seed);
            item.AddComponent<DayService>();
            item.AddComponent<WorldEventService>();
            item.AddComponent<ObjectiveService>();
            item.AddComponent<InteractionService>();
            item.AddComponent<HazardService>();
            item.AddComponent<AirParticles>();
            item.AddComponent<SaveService>();
            item.AddComponent<ShipService>().Create(world);
            return world;
        }

        private void Awake()
        {
            Instance = this;
            _ground = new GameObject("Ground").transform;
            _ground.SetParent(transform, false);
        }

        private void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                Player = player.transform;
                SpawnPosition = Player.position;
            }

            // The chunks have their own ground, and the old one stays only to find the mouse
            var floor = GameObject.Find("Floor");
            if (floor != null) floor.GetComponent<Renderer>().enabled = false;

            CreateWalls();
            DayService.Instance.DayChanged += Map.Grow;

            UpdateChunks(int.MaxValue);
            UpdateRegion();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            UpdateChunks(1);
            UpdateRegion();
        }

        public Region GetRegion(Vector3 position) => Map.GetRegion(position);

        /// <summary>
        /// From 0 (safe) to 5
        /// </summary>
        public int GetDanger(Vector3 position) => RegionInfo.Get(GetRegion(position)).Danger;

        public bool IsFree(Vector3 position, float radius = .5f) => Map.IsFree(position, radius);

        /// <summary>
        /// Put the player on another place of the map
        /// </summary>
        public void MovePlayer(Vector3 position)
        {
            // The controller would take the player back
            var controller = Player.GetComponent<CharacterController>();
            var isEnabled = controller.enabled;
            controller.enabled = false;
            Player.position = new Vector3(position.x, SpawnPosition.y, position.z);
            controller.enabled = isEnabled;

            UpdateChunks(int.MaxValue);
            UpdateRegion();
        }

        public void Use(WorldObject item)
        {
            item.IsUsed = true;
            Refresh(item);
            Used?.Invoke(item);
        }

        /// <summary>
        /// Draw the object again after it changed
        /// </summary>
        public void Refresh(WorldObject item)
        {
            GetView(item)?.Refresh();
        }

        public WorldObjectView GetView(WorldObject item)
        {
            return _chunks.TryGetValue(WorldMap.GetChunk(item.Position), out var chunk) ? chunk.GetView(item) : null;
        }

        /// <summary>
        /// Add something to the map while playing
        /// </summary>
        public WorldObjectView AddObject(WorldObject item)
        {
            Map.Add(item);
            return ShowObject(item);
        }

        /// <summary>
        /// Draw something that was put on the map after its chunk
        /// </summary>
        public WorldObjectView ShowObject(WorldObject item)
        {
            return _chunks.TryGetValue(WorldMap.GetChunk(item.Position), out var chunk) ? chunk.AddView(item) : null;
        }

        /// <summary>
        /// Draw everything again, after the state of the map was loaded
        /// </summary>
        public void Reload()
        {
            foreach (var chunk in _chunks.Values) Destroy(chunk.gameObject);
            _chunks.Clear();
            UpdateChunks(int.MaxValue);
        }

        private void UpdateRegion()
        {
            if (Player == null || IsHidden) return;
            Discovery.Discover(Player.position, 13);

            var region = GetRegion(Player.position);
            if (region == Region || region == Region.Edge) return;
            Region = region;
            RegionChanged?.Invoke(region);
        }

        /// <summary>
        /// Only some chunks are created on each frame, so the game doesn't stop
        /// </summary>
        private void UpdateChunks(int limit)
        {
            var center = Player != null ? Player.position : Vector3.zero;

            _hidden.Clear();
            foreach (var chunk in _chunks)
                if (IsHidden || GetDistance(chunk.Key, center) > HideDistance) _hidden.Add(chunk.Key);
            foreach (var chunk in _hidden)
            {
                Destroy(_chunks[chunk].gameObject);
                _chunks.Remove(chunk);
            }
            if (IsHidden) return;

            var first = WorldMap.GetChunk(center - new Vector3(ShowDistance, 0, ShowDistance));
            var last = WorldMap.GetChunk(center + new Vector3(ShowDistance, 0, ShowDistance));
            for (var x = first.x; x <= last.x; x++)
            for (var y = first.y; y <= last.y; y++)
            {
                var chunk = new Vector2Int(x, y);
                if (_chunks.ContainsKey(chunk) || GetDistance(chunk, center) > ShowDistance) continue;
                if (limit-- <= 0) return;
                _chunks[chunk] = WorldChunk.Create(Map, chunk, _ground);
            }
        }

        /// <summary>
        /// Distance to the closest border of the chunk
        /// </summary>
        private static float GetDistance(Vector2Int chunk, Vector3 position)
        {
            var left = chunk.x * WorldMap.ChunkSize;
            var bottom = chunk.y * WorldMap.ChunkSize;
            var x = Mathf.Max(left - position.x, position.x - left - WorldMap.ChunkSize, 0);
            var z = Mathf.Max(bottom - position.z, position.z - bottom - WorldMap.ChunkSize, 0);
            return Mathf.Max(x, z);
        }

        /// <summary>
        /// Stop the player on the end of the map, even between the rocks
        /// </summary>
        private void CreateWalls()
        {
            var walls = new GameObject("Walls") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            walls.transform.SetParent(transform, false);
            foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var wall = walls.AddComponent<BoxCollider>();
                wall.center = side * (WorldMap.Size + .5f) + Vector3.up * WallHeight / 2;
                wall.size = new Vector3(side.x != 0 ? 1 : WorldMap.Size * 2, WallHeight, side.z != 0 ? 1 : WorldMap.Size * 2);
            }
        }
    }
}
