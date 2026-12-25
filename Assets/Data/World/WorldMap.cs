using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    /// <summary>
    /// The whole map, made from a seed. The north is -z, where the W key goes
    /// </summary>
    public class WorldMap
    {
        public const int Size = 160;
        public const int ChunkSize = 16;
        public const float FloorHeight = -.5f;
        public const float SafeRadius = 18;
        public const int LogCount = 12;

        private const float DustRadius = 60;
        private const float FarRadius = 84;
        private const int Border = Size + ChunkSize;
        private const int PointAttempts = 900;
        private const float PointSpace = 25;

        /// <summary>
        /// The regions around the center, from the north and clockwise on the screen
        /// </summary>
        private static readonly Region[] _sectors =
        {
            Region.Frost, Region.Crystal, Region.Graveyard, Region.Hive, Region.Ash, Region.Toxic, Region.Spore
        };

        private static readonly Material[] _wreckMaterials = { Material.Scrap, Material.Scrap, Material.Steel, Material.EletronicParts };

        private readonly Dictionary<Vector2Int, List<WorldObject>> _chunks = new Dictionary<Vector2Int, List<WorldObject>>();
        private readonly List<WorldObject> _pointObjects = new List<WorldObject>();

        public int Seed { get; }
        public List<WorldPoint> Points { get; } = new List<WorldPoint>();
        public List<EnemySpawnPoint> EnemySpawns { get; } = new List<EnemySpawnPoint>();
        public IEnumerable<WorldObject> Beacons => _pointObjects.Where(x => x.Kind == WorldObjectKind.Beacon);
        public IReadOnlyList<WorldObject> PointObjects => _pointObjects;

        /// <summary>
        /// Ground covered by the ship of the player
        /// </summary>
        public Rect? Ship { get; set; }

        public WorldMap(int seed)
        {
            Seed = seed;
            CreatePoints();
            CreateLogs();
            CreateEnemySpawns();
        }

        #region Regions

        public Region GetRegion(Vector3 position) => GetRegion(position.x, position.z);

        public Region GetRegion(float x, float z)
        {
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) >= Size) return Region.Edge;

            // The noise bends the borders
            var bend = 26f;
            var bx = x + (Noise.Get(Seed, x, z, 34) - .5f) * bend + (Noise.Get(Seed + 2, x, z, 9) - .5f) * 7;
            var bz = z + (Noise.Get(Seed + 1, x, z, 34) - .5f) * bend + (Noise.Get(Seed + 3, x, z, 9) - .5f) * 7;
            var distance = Mathf.Sqrt(bx * bx + bz * bz);

            // The center doesn't bend, because the player starts there
            if (x * x + z * z < SafeRadius * SafeRadius) return Region.Crater;
            if (distance < DustRadius) return Region.Dust;

            var region = _sectors[GetSector(bx, bz)];
            return RegionInfo.Get(region).Danger >= 4 && distance < FarRadius ? Region.Dust : region;
        }

        private static int GetSector(float x, float z)
        {
            // On the screen the north (-z) is up and -x is right
            var angle = Mathf.Atan2(-x, -z) / (2 * Mathf.PI) + .5f / _sectors.Length;
            return Mathf.FloorToInt(Mathf.Repeat(angle, 1) * _sectors.Length) % _sectors.Length;
        }

        private static Vector3 GetSectorCenter(int sector, float distance)
        {
            var angle = (float)sector / _sectors.Length * 2 * Mathf.PI;
            return new Vector3(-Mathf.Sin(angle) * distance, FloorHeight, -Mathf.Cos(angle) * distance);
        }

        public Ground GetGround(float x, float z)
        {
            var region = GetRegion(x, z);
            var pool = Noise.Get(Seed + 7, x, z, 11) * .75f + Noise.Get(Seed + 8, x, z, 4) * .25f;

            switch (region)
            {
                case Region.Frost when pool > .70f: return Ground.Ice;
                case Region.Ash when pool > .72f && !IsOnPoint(x, z): return Ground.Lava;
                case Region.Toxic when pool > .72f && !IsOnPoint(x, z): return Ground.Acid;
                default: return (Ground)(int)region;
            }
        }

        public static bool IsDangerous(Ground ground) => ground == Ground.Lava || ground == Ground.Acid;

        private bool IsOnPoint(float x, float z)
        {
            foreach (var point in Points)
            {
                var dx = point.Position.x - x;
                var dz = point.Position.z - z;
                if (dx * dx + dz * dz < point.Radius * point.Radius) return true;
            }

            return false;
        }

        #endregion Regions

        #region Points

        private void CreatePoints()
        {
            for (var i = 0; i < _sectors.Length; i++)
            {
                // The crystals also have the monolith, at the end of the map
                AddPoint(PointKind.Beacon, _sectors[i], GetSectorCenter(i, 112), 5);
                if (_sectors[i] == Region.Crystal)
                    AddPoint(PointKind.Monolith, _sectors[i], GetSectorCenter(i, 146), 7);
            }

            var dice = new Dice(Seed + 11);
            var used = new Dictionary<Region, int>();
            for (var i = 0; i < PointAttempts; i++)
            {
                var position = new Vector3(dice.Range(-Size + 12f, Size - 12f), FloorHeight, dice.Range(-Size + 12f, Size - 12f));
                if (position.x * position.x + position.z * position.z < 32 * 32) continue;
                if (Points.Any(x => (x.Position - position).sqrMagnitude < PointSpace * PointSpace)) continue;

                // One of each kind on every region before repeating
                var region = GetRegion(position);
                var kinds = RegionInfo.Get(region).Points;
                if (kinds.Length == 0) continue;

                used.TryGetValue(region, out var count);
                used[region] = count + 1;
                AddPoint(kinds[count % kinds.Length], region, position, 7);
            }
        }

        private void AddPoint(PointKind kind, Region region, Vector3 position, float radius)
        {
            position = new Vector3(Mathf.Round(position.x), FloorHeight, Mathf.Round(position.z));
            var point = new WorldPoint { Kind = kind, Region = region, Position = position, Radius = radius };
            var index = Points.Count;
            Points.Add(point);

            var dice = new Dice(Seed, index, 77);
            var turn = dice.Range(0f, 360f);
            var danger = RegionInfo.Get(region).Danger;

            WorldObject Add(string model, float x, float z, float angle = 0, float scale = 1, WorldObjectKind type = WorldObjectKind.Decor)
            {
                var item = new WorldObject
                {
                    Id = 1000000 + index * 100 + point.Objects.Count,
                    Kind = type,
                    Model = model,
                    Position = position + Turn(x, z, turn),
                    Angle = turn + angle,
                    Scale = scale,
                    Value = danger
                };
                point.Objects.Add(item);
                _pointObjects.Add(item);
                return item;
            }

            void AddNode(Material material, float x, float z, int amount)
            {
                var item = Add(WorldModels.GetOre(material), x, z, dice.Range(0f, 360f), dice.Range(.95f, 1.2f), WorldObjectKind.Resource);
                item.Node = new ResourceNode(item.Id, material, item.Position, amount);
            }

            void AddCrate(float x, float z) => Add("Crate", x, z, dice.Range(-25f, 25f), 1, WorldObjectKind.Crate);

            void AddLog(float x, float z) => Add("BlackBox", x, z, dice.Range(0f, 360f), 1, WorldObjectKind.Log);

            // Objects in a circle, that call the action with the position of each one
            void Circle(int amount, float distance, System.Action<float, float, float> action)
            {
                for (var i = 0; i < amount; i++)
                {
                    var angle = 360f / amount * i + dice.Range(-8f, 8f);
                    var radians = angle * Mathf.Deg2Rad;
                    action(Mathf.Sin(radians) * distance, Mathf.Cos(radians) * distance, angle);
                }
            }

            switch (kind)
            {
                case PointKind.Beacon:
                    Add("Beacon", 0, 0, 0, 1, WorldObjectKind.Beacon);
                    Circle(4, 3.4f, (x, z, angle) => Add("RuinPillar", x, z, angle, dice.Range(.7f, 1.1f)));
                    AddCrate(1.9f, -1.6f);
                    break;

                case PointKind.Monolith:
                    Add("Monolith", 0, 0, 0, 1.2f, WorldObjectKind.Monolith);
                    Circle(6, 4.2f, (x, z, angle) => Add("CrystalSpire", x, z, angle, dice.Range(.8f, 1.2f)));
                    Circle(3, 6f, (x, z, angle) => AddNode(Material.NebulaCrystal, x, z, 12));
                    break;

                case PointKind.Camp:
                    Add("Tent", 0, 1.6f, 180);
                    Add("Barrel", 1.7f, 1.2f);
                    Add("Barrel", 2f, .6f, 40, .9f);
                    Add("Debris", -1.9f, -.6f);
                    AddCrate(-1.5f, .9f);
                    if (dice.Next() < .6f) AddCrate(1.2f, -1.4f);
                    AddLog(-.4f, -.6f);
                    break;

                case PointKind.SmallWreck:
                    Add("DropPod", 0, 0, 0, 1.1f);
                    Add("HullPanel", 2.1f, .8f, 50);
                    Add("HullPanel", -1.9f, -1.3f, 200);
                    Circle(3, 3f, (x, z, angle) => Add("Debris", x, z, angle));
                    Circle(3, 2.6f, (x, z, angle) => AddNode(dice.Pick(_wreckMaterials), x + .4f, z - .4f, dice.Range(5, 9)));
                    AddCrate(.3f, 1.8f);
                    if (dice.Next() < .5f) AddLog(-1.2f, 1.2f);
                    break;

                case PointKind.BigWreck:
                    Add("ShipNose", 0, 4.6f);
                    Add("ShipBody", 0, 1.6f, dice.Range(-6f, 6f));
                    Add("ShipTail", .7f, -2.4f, dice.Range(8f, 20f));
                    Add("ShipWing", 3f, 1.2f, 0);
                    Add("ShipWing", -3.2f, .2f, 180);
                    Add("Engine", 2f, -4.6f, 30);
                    Add("Engine", -1.6f, -5f, 200);
                    Circle(6, 5.6f, (x, z, angle) => Add("Debris", x, z, angle));
                    Circle(5, 5f, (x, z, angle) => AddNode(dice.Pick(_wreckMaterials), x, z, dice.Range(7, 13)));
                    AddCrate(1.9f, 3.4f);
                    AddCrate(-1.9f, 3f);
                    AddCrate(-1.6f, -2.2f);
                    AddLog(0, 6.4f);
                    break;

                case PointKind.Ruins:
                    for (var i = -2; i <= 2; i++)
                    {
                        if (dice.Next() < .8f) Add("RuinWall", i, 2.9f);
                        if (dice.Next() < .5f) Add("RuinWall", i, -2.9f, 180);
                        if (i != 0 && dice.Next() < .7f) Add("RuinWall", 2.9f, i, 90);
                        if (i != 0 && dice.Next() < .6f) Add("RuinWall", -2.9f, i, 270);
                    }

                    foreach (var x in new[] { -2.9f, 2.9f })
                    foreach (var z in new[] { -2.9f, 2.9f })
                        Add("RuinPillar", x, z);
                    AddCrate(1.5f, 1.6f);
                    if (danger >= 3) AddCrate(-1.6f, -1.4f);
                    AddLog(-1.4f, 1.5f);
                    Add(danger >= 4 ? "ToxicBarrel" : "Barrel", 1.7f, -1.7f);
                    break;

                case PointKind.Skeleton:
                    Add("Skull", 0, 4f);
                    for (var i = 0; i < 4; i++)
                    {
                        Add("Rib", 1.1f, 1.8f - i * 1.4f, 90, 1.1f - i * .12f);
                        Add("Rib", -1.1f, 1.8f - i * 1.4f, 270, 1.1f - i * .12f);
                    }

                    Circle(3, 4.6f, (x, z, angle) => Add("Bones", x, z, angle));
                    AddNode(Material.Biomass, 0, -.4f, 10);
                    AddCrate(0, 1.7f);
                    break;

                case PointKind.Meteor:
                    Add("Meteor", 0, 0, 0, 1.2f);
                    var rare = danger >= 4 ? Material.NebulaCrystal : danger >= 3 ? Material.Gold : Material.Titanium;
                    Circle(3, 2.2f, (x, z, angle) => AddNode(rare, x, z, dice.Range(6, 11)));
                    Circle(4, 3.6f, (x, z, angle) => AddNode(Material.Iron, x, z, dice.Range(6, 11)));
                    break;

                case PointKind.MushroomRing:
                    Circle(9, 4.4f, (x, z, angle) => Add("MushroomBig", x, z, angle, dice.Range(.8f, 1.3f)));
                    Circle(4, 2.2f, (x, z, angle) => AddNode(Material.Biomass, x, z, dice.Range(6, 11)));
                    AddLog(0, 0);
                    AddCrate(.9f, .6f);
                    break;

                case PointKind.CrystalGarden:
                    Circle(7, 5f, (x, z, angle) => Add("CrystalSpire", x, z, angle, dice.Range(.7f, 1.3f)));
                    Circle(3, 2.4f, (x, z, angle) => AddNode(Material.NebulaCrystal, x, z, dice.Range(6, 11)));
                    Circle(2, 3.6f, (x, z, angle) => AddNode(Material.Diamond, x, z, dice.Range(4, 8)));
                    AddCrate(0, 0);
                    break;

                case PointKind.Nest:
                    Add("Nest", 0, 0);
                    Circle(6, 2.8f, (x, z, angle) => Add(dice.Next() < .6f ? "HiveEgg" : "HiveGrowth", x, z, angle, dice.Range(.7f, 1.2f)));
                    Circle(2, 4.2f, (x, z, angle) => AddNode(Material.Biomass, x, z, dice.Range(6, 11)));
                    AddCrate(0, -4.4f);
                    break;
            }
        }

        /// <summary>
        /// Only some of the black boxes have a story, the others are taken from the map
        /// </summary>
        private void CreateLogs()
        {
            var dice = new Dice(Seed + 13);
            var logs = _pointObjects.Where(x => x.Kind == WorldObjectKind.Log).OrderBy(_ => dice.Next()).ToList();

            // Around the map, so all of them aren't on the same place
            var byRegion = logs.GroupBy(GetRegionOf).Select(x => new Queue<WorldObject>(x)).ToList();
            var chosen = new List<WorldObject>();
            while (chosen.Count < LogCount && byRegion.Any(x => x.Count > 0))
                foreach (var queue in byRegion.Where(x => x.Count > 0))
                    if (chosen.Count < LogCount) chosen.Add(queue.Dequeue());

            // The story follows the distance to the center
            var number = 1;
            foreach (var log in chosen.OrderBy(x => x.Position.x * x.Position.x + x.Position.z * x.Position.z))
                log.Value = number++;

            foreach (var log in logs.Except(chosen).ToList())
            {
                _pointObjects.Remove(log);
                foreach (var point in Points) point.Objects.Remove(log);
            }
        }

        private Region GetRegionOf(WorldObject item) => GetRegion(item.Position);

        #endregion Points

        private void CreateEnemySpawns()
        {
            foreach (var point in Points)
            {
                if (point.Kind != PointKind.Nest && point.Kind != PointKind.SmallWreck && point.Kind != PointKind.BigWreck) continue;
                AddSpawn(point.Kind == PointKind.Nest ? EnemySpawnKind.Nest : EnemySpawnKind.Wreck, FindFree(point.Position, 1.2f));
            }

            var dice = new Dice(Seed + 17);
            for (var x = -Size + 10; x < Size; x += 20)
            for (var z = -Size + 10; z < Size; z += 20)
            {
                var position = new Vector3(x + dice.Range(-6f, 6f), FloorHeight, z + dice.Range(-6f, 6f));
                if (position.magnitude < SafeRadius + 8) continue;
                AddSpawn(EnemySpawnKind.Ambient, FindFree(position, .8f));
            }
        }

        private void AddSpawn(EnemySpawnKind kind, Vector3 position)
        {
            var region = GetRegion(position);
            EnemySpawns.Add(new EnemySpawnPoint
            {
                Kind = kind,
                Position = position,
                Region = region,
                Danger = Mathf.Max(1, RegionInfo.Get(region).Danger)
            });
        }

        /// <summary>
        /// The closest place without anything on it
        /// </summary>
        public Vector3 FindFree(Vector3 position, float radius)
        {
            for (var distance = 0f; distance < 14; distance += .8f)
            for (var i = 0; i < 12; i++)
            {
                var place = position + Turn(0, distance, i * 30);
                if (IsFree(place, radius)) return place;
            }

            return position;
        }

        /// <summary>
        /// There is no solid object, lava or acid on the place
        /// </summary>
        public bool IsFree(Vector3 position, float radius)
        {
            if (Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.z)) > Size - 2) return false;
            if (IsDangerous(GetGround(position.x, position.z))) return false;
            if (Ship != null && Ship.Value.Contains(new Vector2(position.x, position.z))) return false;

            foreach (var item in GetObjects(position, radius + 3))
            {
                if (item.Radius <= 0 || item.Node != null && item.Node.Amount == 0) continue;
                var space = item.Radius + radius;
                var dx = item.Position.x - position.x;
                var dz = item.Position.z - position.z;
                if (dx * dx + dz * dz < space * space) return false;
            }

            return true;
        }

        #region Landing

        private const float LandingDistance = 98;
        private const float DustLanding = 42;
        private const float LandingStep = 2;
        private const float LandingSpace = 3;

        /// <summary>
        /// Flat place for the ship on the region, as close as possible to the middle of it, or null.
        /// The area is the one of the ship when it's on the center of the map
        /// </summary>
        public Vector3? FindLanding(Region region, Rect area)
        {
            var middle = region == Region.Dust
                ? GetSectorCenter(1, DustLanding)
                : GetSectorCenter(System.Array.IndexOf(_sectors, region), LandingDistance);
            middle = new Vector3(Mathf.Round(middle.x), FloorHeight, Mathf.Round(middle.z));

            var places = new List<Vector3>();
            for (var x = -24; x <= 24; x++)
            for (var z = -24; z <= 24; z++)
                places.Add(middle + new Vector3(x, 0, z) * LandingStep);

            foreach (var place in places.OrderBy(x => (x - middle).sqrMagnitude))
                if (CanLand(region, new Rect(area.position + new Vector2(place.x, place.z), area.size))) return place;
            return null;
        }

        private bool CanLand(Region region, Rect area)
        {
            if (Mathf.Max(-area.xMin, area.xMax, Mathf.Max(-area.yMin, area.yMax)) > Size - LandingSpace) return false;
            if (Points.Any(x => GetDistance(area, x.Position) < x.Radius + LandingSpace)) return false;
            if (EnemySpawns.Any(x => x.Kind != EnemySpawnKind.Ambient && GetDistance(area, x.Position) < LandingSpace * 2)) return false;

            for (var x = area.xMin; x <= area.xMax; x += 1.4f)
            for (var z = area.yMin; z <= area.yMax; z += 1.4f)
                if (GetRegion(x, z) != region || IsDangerous(GetGround(x, z))) return false;
            return true;
        }

        private static float GetDistance(Rect area, Vector3 position)
        {
            var x = Mathf.Max(area.xMin - position.x, position.x - area.xMax, 0);
            var z = Mathf.Max(area.yMin - position.z, position.z - area.yMax, 0);
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>
        /// Remove the rocks, plants and resources of the area. They come back when the game is opened again
        /// </summary>
        public void Clear(Rect area)
        {
            const float ClearSpace = .8f;
            var center = new Vector3(area.center.x, FloorHeight, area.center.y);
            foreach (var item in GetObjects(center, Mathf.Max(area.width, area.height) / 2 + ClearSpace).ToList())
            {
                if (item.Kind != WorldObjectKind.Decor && item.Kind != WorldObjectKind.Resource || _pointObjects.Contains(item)) continue;
                if (GetDistance(area, item.Position) <= item.Radius + ClearSpace) _chunks[GetChunk(item.Position)].Remove(item);
            }
        }

        #endregion Landing

        #region Chunks

        public static Vector2Int GetChunk(Vector3 position)
        {
            return new Vector2Int(Mathf.FloorToInt(position.x / ChunkSize), Mathf.FloorToInt(position.z / ChunkSize));
        }

        /// <summary>
        /// The chunk as only one number, to be saved
        /// </summary>
        public static int GetChunkNumber(Vector3 position)
        {
            var chunk = GetChunk(position);
            return (chunk.x + 100) * 200 + chunk.y + 100;
        }

        public static Vector2Int GetChunk(int number) => new Vector2Int(number / 200 - 100, number % 200 - 100);

        /// <summary>
        /// Everything of the chunks that already exist, that are the only ones that can have changed
        /// </summary>
        public IEnumerable<WorldObject> GetCreatedObjects() => _chunks.Values.SelectMany(x => x);

        /// <summary>
        /// Everything around the position, with some more of the chunks
        /// </summary>
        public IEnumerable<WorldObject> GetObjects(Vector3 position, float radius)
        {
            var first = GetChunk(position - new Vector3(radius, 0, radius));
            var last = GetChunk(position + new Vector3(radius, 0, radius));
            for (var x = first.x; x <= last.x; x++)
            for (var y = first.y; y <= last.y; y++)
                foreach (var item in GetObjects(new Vector2Int(x, y)))
                    yield return item;
        }

        public IReadOnlyList<WorldObject> GetObjects(Vector2Int chunk)
        {
            if (!_chunks.TryGetValue(chunk, out var objects))
                _chunks[chunk] = objects = CreateChunk(chunk);
            return objects;
        }

        /// <summary>
        /// Everything of the map, that creates the chunks that nobody saw yet
        /// </summary>
        public IEnumerable<WorldObject> GetAllObjects()
        {
            for (var x = -Border / ChunkSize; x < Border / ChunkSize; x++)
            for (var y = -Border / ChunkSize; y < Border / ChunkSize; y++)
                foreach (var item in GetObjects(new Vector2Int(x, y)))
                    yield return item;
        }

        private List<WorldObject> CreateChunk(Vector2Int chunk)
        {
            var objects = _pointObjects.Where(x => GetChunk(x.Position) == chunk).ToList();
            var side = Border / ChunkSize;
            if (chunk.x < -side || chunk.y < -side || chunk.x >= side || chunk.y >= side) return objects;

            var dice = new Dice(Seed, chunk.x, chunk.y);
            var id = ((chunk.x + side) * side * 2 + chunk.y + side) * 1000;

            for (var x = 0; x < ChunkSize; x++)
            for (var z = 0; z < ChunkSize; z++)
            {
                var chance = dice.Next();
                var position = new Vector3(
                    chunk.x * ChunkSize + x + .5f + dice.Range(-.3f, .3f),
                    FloorHeight,
                    chunk.y * ChunkSize + z + .5f + dice.Range(-.3f, .3f));
                var angle = dice.Range(0f, 360f);
                var choice = dice.Next();
                var size = dice.Next();
                id++;

                var region = GetRegion(position);
                if (region == Region.Edge)
                {
                    AddCliff(objects, id, chunk.x * ChunkSize + x, chunk.y * ChunkSize + z, angle, size);
                    continue;
                }

                // The start of the player and the machines of the scene stay clean
                var distance = Mathf.Sqrt(position.x * position.x + position.z * position.z);
                if (distance < SafeRadius - 5 || IsOnPoint(position.x, position.z)) continue;
                if (IsDangerous(GetGround(position.x, position.z))) continue;

                var info = RegionInfo.Get(region);

                // The resources come in groups
                var vein = Noise.Get(Seed + 21, position.x, position.z, 9);
                var resource = info.Resource * (vein > .62f ? 4.2f : .45f);
                if (chance < resource)
                {
                    // One group has mostly the same material
                    var kind = Noise.Get(Seed + 22, position.x, position.z, 13);
                    var material = Choose(info.Materials, choice < .7f ? Mathf.Clamp01((kind - .2f) / .6f) : size);
                    var item = new WorldObject
                    {
                        Id = id,
                        Kind = WorldObjectKind.Resource,
                        Model = WorldModels.GetOre(material),
                        Position = position,
                        Angle = angle,
                        Scale = .9f + size * .35f
                    };
                    item.Node = new ResourceNode(id, material, position, 4 + (int)(size * 7));
                    objects.Add(item);
                }
                else if (chance > 1 - info.Decor)
                {
                    objects.Add(new WorldObject
                    {
                        Id = id,
                        Model = Choose(info.Models, choice),
                        Position = position,
                        Angle = angle,
                        Scale = .75f + size * .6f
                    });
                }
            }

            return objects;
        }

        /// <summary>
        /// Wall of rocks at the end of the map
        /// </summary>
        private static void AddCliff(List<WorldObject> objects, int id, int x, int z, float angle, float size)
        {
            if (x % 3 != 0 || z % 3 != 0) return;

            // From the first line of the edge to where the camera sees
            var depth = Mathf.Max(Mathf.Abs(x + .5f), Mathf.Abs(z + .5f)) - Size;
            if (depth > 11) return;

            objects.Add(new WorldObject
            {
                Id = id,
                Model = "Cliff",
                Position = new Vector3(x + Mathf.Sign(x) * 1.5f, FloorHeight, z + Mathf.Sign(z) * 1.5f),
                Angle = angle,
                Scale = .8f + size * .3f + depth * .02f
            });
        }

        private static T Choose<T>(RegionInfo.Weight<T>[] items, float value)
        {
            value *= items.Sum(x => x.Value);
            foreach (var item in items)
            {
                value -= item.Value;
                if (value < 0) return item.Item;
            }

            return items[items.Length - 1].Item;
        }

        #endregion Chunks

        /// <summary>
        /// The point after turning around the vertical axis, like a transform does
        /// </summary>
        private static Vector3 Turn(float x, float z, float degrees)
        {
            var sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            var cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            return new Vector3(x * cos + z * sin, 0, z * cos - x * sin);
        }

        public ResourceNode FindNearest(Vector3 position, float radius, Material? material = null)
        {
            ResourceNode nearest = null;
            var best = radius * radius;
            foreach (var item in GetObjects(position, radius))
            {
                if (item.Node == null || item.Node.Amount == 0 || material != null && item.Node.Material != material) continue;
                var dx = item.Position.x - position.x;
                var dz = item.Position.z - position.z;
                var distance = dx * dx + dz * dz;
                if (distance > best) continue;
                best = distance;
                nearest = item.Node;
            }

            return nearest;
        }

        /// <summary>
        /// Resources created while playing, like the ones of a meteor. They aren't saved
        /// </summary>
        public WorldObject AddResource(int id, Material material, Vector3 position, int amount)
        {
            var item = new WorldObject
            {
                Id = id,
                Kind = WorldObjectKind.Resource,
                Model = WorldModels.GetOre(material),
                Position = position,
                Angle = id * 37 % 360,
                Node = new ResourceNode(id, material, position, amount) { IsTemporary = true }
            };
            return Add(item);
        }

        public WorldObject Add(WorldObject item)
        {
            GetObjects(GetChunk(item.Position));
            _chunks[GetChunk(item.Position)].Add(item);
            return item;
        }

        /// <summary>
        /// The resources taken some days ago appear again
        /// </summary>
        public void Grow(int day)
        {
            foreach (var node in _chunks.Values.SelectMany(x => x).Where(x => x.Node != null).Select(x => x.Node))
            {
                if (!node.IsTemporary && node.Amount < node.MaxAmount && day - node.DepletedDay >= ResourceNode.DaysToGrow)
                    node.Set(node.MaxAmount, day);
            }
        }
    }
}
