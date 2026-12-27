using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;
using Material = Assets.Data.Enum.Material;
using Random = UnityEngine.Random;

namespace Assets.Data.World
{
    public enum ShipState
    {
        Landed,

        /// <summary>
        /// The engines are warming up, and everybody hears it
        /// </summary>
        Launching,

        /// <summary>
        /// Between the ground and the orbit
        /// </summary>
        Flying,

        Orbit
    }

    /// <summary>
    /// Base of the player: the machines are built on its deck, and it flies with them from one place to another
    /// </summary>
    public class ShipService : MonoBehaviour, ISaveable
    {
        public const int HalfLength = 6;
        public const int HalfWidth = 4;
        public const int MaxTurrets = 4;
        public const float MaxFuel = 100;
        public const float FlightFuel = 40;
        public const float WarmTime = 40;

        private const float StartFuel = 20;
        private const float FuelStep = 10;
        private const float MaxHull = 900;
        private const float RepairPart = .2f;
        private const int FlightXp = 60;
        private const float FlightFood = 10;
        private const float RiseTime = 3.2f;
        private const float RiseHeight = 9;
        private const float BlastRadius = 14;
        private const float BlastDamage = 400;
        private const float FlightZoom = 1.65f;
        private const float OrbitZoom = 1.7f;
        private const float FadeTime = .5f;

        // The whole ship, with the nose and the engines
        private const float NoseLength = 10.6f;
        private const float TailLength = 9.8f;
        private const float WingWidth = 7.4f;

        private const float PlanetSize = 4.8f;
        private const float PlanetDepth = 26;
        private const float PlanetSpin = 4;
        private static readonly Vector2 _planetPlace = new Vector2(7.5f, -3.2f);

        private static readonly Vector3 _start = new Vector3(5, WorldMap.FloorHeight, 1);

        // Far from the map, where nothing is drawn
        private static readonly Vector3 _orbit = new Vector3(5, WorldMap.FloorHeight, 2001);
        private static readonly Vector3 _consolePlace = new Vector3(-HalfLength, 0, 0);
        private static readonly Vector3 _reactorPlace = new Vector3(8, 0, 0);

        /// <summary>
        /// What burns on the engines, the common ones first. Every region has at least one of them
        /// </summary>
        private static readonly (Material Material, float Value)[] _fuels =
        {
            (Material.Coal, 4), (Material.Wood, 3), (Material.Ice, 3), (Material.Scrap, 2), (Material.Biomass, 5),
            (Material.Sulfur, 5), (Material.NebulaCrystal, 15), (Material.Uranium, 25)
        };

        /// <summary>
        /// What repairs the ship, and it takes the first that the player has
        /// </summary>
        private static readonly MachineModel.ResourcesToBuildObject[] _repairs =
        {
            new MachineModel.ResourcesToBuildObject { Material = Material.Iron, Amount = 4 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Scrap, Amount = 6 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Steel, Amount = 3 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Titanium, Amount = 3 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Stone, Amount = 12 }
        };

        private WorldService _world;
        private Transform _body;
        private Transform _planet;
        private GameObject _floor;
        private GameObject _walls;
        private Vector3 _spawnOffset;
        private List<ShipSite> _sites;
        private float _effect;
        private bool _wasLoaded;

        public static ShipService Instance { get; private set; }

        public ShipState State { get; private set; }

        /// <summary>
        /// Center of the deck, on the floor
        /// </summary>
        public Vector3 Center { get; private set; }

        public HealthService Hull { get; private set; }

        /// <summary>
        /// Where the ship is controlled. It isn't on the map, because it goes with the ship
        /// </summary>
        public WorldObject Console { get; private set; }

        public float Fuel { get; private set; } = StartFuel;

        /// <summary>
        /// From 0 to 1, while the engines warm up
        /// </summary>
        public float Engine { get; private set; }

        /// <summary>
        /// How many times it left the ground
        /// </summary>
        public int Trips { get; private set; }

        /// <summary>
        /// How dark is the screen during the flight, from 0 to 1
        /// </summary>
        public float Fade { get; private set; }

        public bool IsOnGround => State == ShipState.Landed || State == ShipState.Launching;

        public bool IsInOrbit { get; private set; }

        /// <summary>
        /// The player isn't on board, and the engines are ready
        /// </summary>
        public bool IsWaiting => State == ShipState.Launching && Engine >= 1;

        public IReadOnlyList<ShipSite> Sites => _sites ??= CreateSites();

        public int Turrets => MachineGrid.Machines.Count(x => IsOnDeck(x.transform.position) && x.GetComponent<TurretService>() != null);

        /// <summary>
        /// It arrived on another place
        /// </summary>
        public event Action Moved;

        #region Create

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>
        /// Draw the ship and clean the ground under it, before the map is drawn
        /// </summary>
        public void Create(WorldService world)
        {
            _world = world;
            _body = new GameObject("Ship").transform;
            _body.SetParent(transform, false);

            foreach (var model in new[] { "Deck", "Cockpit", "Thrusters" }) WorldModels.Create(model, _body);
            AddCollider(_body, new Vector3(-7, .2f, 0), new Vector3(.9f, .9f, 9.6f));
            AddCollider(_body, new Vector3(-8.8f, .3f, 0), new Vector3(2.8f, 1, 6));
            AddCollider(_body, new Vector3(7.2f, .2f, 0), new Vector3(1.1f, .9f, 9.6f));
            foreach (var side in new[] { -1, 1 })
                AddCollider(_body, new Vector3(8.5f, .4f, side * 3.05f), new Vector3(1.8f, 1.6f, 1.7f));

            var reactor = WorldModels.Create("Reactor", _body);
            reactor.transform.localPosition = _reactorPlace;
            AddCollider(reactor.transform, new Vector3(0, .4f, 0), new Vector3(2, .9f, 2.4f));
            Hull = HealthService.Add(reactor, MaxHull, TeamEnum.Base);
            Hull.Radius = 1.2f;
            Hull.CenterHeight = .5f;
            Hull.Damaged += OnHurt;
            Hull.Died += OnBroken;

            var console = WorldModels.Create("ShipConsole", _body);
            console.transform.localPosition = _consolePlace;
            AddCollider(console.transform, new Vector3(0, .35f, 0), new Vector3(.5f, .7f, 1));
            Console = new WorldObject { Id = -1, Kind = WorldObjectKind.ShipConsole, Model = "ShipConsole" };

            CreateFlightColliders();
            CreatePlanet();
            Place(_start);
            Clean();
        }

        private static void AddCollider(Transform parent, Vector3 center, Vector3 size)
        {
            var box = parent.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>
        /// In space there is no other ground for the player and for the mouse, and nobody falls from the deck
        /// </summary>
        private void CreateFlightColliders()
        {
            _floor = new GameObject("Flight floor") { layer = LayerMask.NameToLayer(Utilities.GRID_LAYER) };
            _floor.transform.SetParent(_body, false);
            AddCollider(_floor.transform, Vector3.down * .1f, new Vector3(80, .2f, 80));
            _floor.SetActive(false);

            _walls = new GameObject("Flight walls") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            _walls.transform.SetParent(_body, false);
            foreach (var side in new[] { -1, 1 })
            {
                AddCollider(_walls.transform, new Vector3(side * (HalfLength + 1), 2, 0), new Vector3(1, 4, HalfWidth * 2 + 3));
                AddCollider(_walls.transform, new Vector3(0, 2, side * (HalfWidth + 1)), new Vector3(HalfLength * 2 + 3, 4, 1));
            }
            _walls.SetActive(false);
        }

        /// <summary>
        /// The world below, that is far on the direction of the camera
        /// </summary>
        private void CreatePlanet()
        {
            _planet = WorldModels.Create("Planet", _body).transform;
            _planet.localScale = Vector3.one * PlanetSize;
            _planet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _planet.gameObject.SetActive(false);
        }

        private void MovePlanet()
        {
            var view = Camera.main.transform;
            _planet.position = Center + view.forward * PlanetDepth + view.right * _planetPlace.x + view.up * _planetPlace.y;
            _planet.Rotate(Vector3.up, PlanetSpin * Time.deltaTime, Space.Self);
        }

        private void Start()
        {
            _spawnOffset = _world.SpawnPosition - Center;
            SaveService.Register(this);
            SaveService.Instance.Loaded += OnLoaded;
        }

        private void OnDestroy()
        {
            SaveService.Unregister(this);
            if (Instance == this) Instance = null;
        }

        #endregion Create

        #region Places

        private static bool IsInside(Vector3 offset, float x, float z) => Mathf.Abs(offset.x) <= x && Mathf.Abs(offset.z) <= z;

        /// <summary>
        /// Over one of the cells where the player builds
        /// </summary>
        public bool IsOnDeck(Vector3 position) => IsInside(position - Center, HalfLength + .6f, HalfWidth + .6f);

        /// <summary>
        /// Ground covered by the whole ship
        /// </summary>
        public static Rect GetArea(Vector3 center)
        {
            return Rect.MinMaxRect(center.x - NoseLength, center.z - WingWidth, center.x + TailLength, center.z + WingWidth);
        }

        /// <summary>
        /// Key of the text that says why the item can't be there, or null when it can.
        /// The space of the ship is small, and outside there is only what digs, connects or protects for a while
        /// </summary>
        public string GetReasonToNotBuild(MachineModel machine, Vector3 position)
        {
            if (!IsOnDeck(position)) return IsOnGround && IsFieldItem(machine) ? null : "OnlyOnDeck";
            if (MachineGrid.GetCell(position) == MachineGrid.GetCell(Center + _consolePlace)) return "CannotConstruct";
            if (machine.Prefab.GetComponent<TurretService>() != null && Turrets >= MaxTurrets) return "TurretLimit";
            return null;
        }

        public static bool IsFieldItem(MachineModel machine)
        {
            return machine.Mines || machine.Category == CategoryItemEnum.Wire || machine.Category == CategoryItemEnum.Gas ||
                machine.Category == CategoryItemEnum.Transport || machine.Prefab != null && machine.Prefab.GetComponent<LandMineService>() != null;
        }

        private List<ShipSite> CreateSites()
        {
            var sites = new List<ShipSite> { new ShipSite { Region = Region.Crater, Position = _start } };
            foreach (var region in RegionInfo.All.Where(x => x.Key != Region.Crater && x.Key != Region.Edge).OrderBy(x => x.Value.Danger).Select(x => x.Key))
            {
                var position = _world.Map.FindLanding(region, GetArea(Vector3.zero));
                if (position != null) sites.Add(new ShipSite { Region = region, Position = position.Value });
            }
            return sites;
        }

        /// <summary>
        /// Only the ship itself, without the player and the machines
        /// </summary>
        private void Place(Vector3 center)
        {
            Center = center;
            _body.position = center;
            Console.Position = center + _consolePlace;
        }

        private void Clean()
        {
            _world.Map.Ship = GetArea(Center);
            _world.Map.Clear(GetArea(Center));
        }

        /// <summary>
        /// Take the ship to another place with everything that is on it
        /// </summary>
        private void Move(Vector3 center)
        {
            var way = center - Center;
            var machines = MachineGrid.Machines.Where(x => IsOnDeck(x.transform.position)).ToList();
            var player = _world.Player.position;
            if (!IsOnDeck(player)) player = Center + _spawnOffset;

            foreach (var machine in machines) MachineGrid.Remove(machine);
            foreach (var machine in machines) machine.transform.position += way;
            foreach (var machine in machines) MachineGrid.Add(machine);

            Place(center);
            SetOrbit(center == _orbit);
            _world.SpawnPosition = center + _spawnOffset;
            _world.MovePlayer(player + way);

            // Without crossing the whole map
            Camera.main.transform.position += way;
            Moved?.Invoke();
        }

        private void SetOrbit(bool isInOrbit)
        {
            IsInOrbit = isInOrbit;
            _world.Depth = 0;
            _planet.gameObject.SetActive(isInOrbit);
            _floor.SetActive(isInOrbit);
            _walls.SetActive(isInOrbit);
            if (isInOrbit) _world.Map.Ship = null;
            else Clean();
            _world.IsHidden = isInOrbit;

            // Nothing falls from the sky out there
            if (isInOrbit) WorldEventService.Instance.End();
            WorldEventService.Instance.enabled = !isInOrbit;
        }

        #endregion Places

        #region Fuel and hull

        /// <summary>
        /// Burn a little of the first fuel that the player has
        /// </summary>
        public bool Refuel()
        {
            if (Fuel >= MaxFuel) return false;

            var fuel = _fuels.FirstOrDefault(x => GameHandler.Inventory.GetAmount(x.Material) > 0);
            if (fuel.Value <= 0) return false;

            var amount = Mathf.Min(GameHandler.Inventory.GetAmount(fuel.Material), Mathf.CeilToInt(Mathf.Min(FuelStep, MaxFuel - Fuel) / fuel.Value));
            if (!GameHandler.Inventory.TryConsume(new[] { new MachineModel.ResourcesToBuildObject { Material = fuel.Material, Amount = amount } })) return false;

            Fuel = Mathf.Min(MaxFuel, Fuel + amount * fuel.Value);
            CombatSound.Play("pickup", .5f);
            return true;
        }

        /// <summary>
        /// What the next repair takes: something that the player has, or iron
        /// </summary>
        public MachineModel.ResourcesToBuildObject RepairCost => _repairs.FirstOrDefault(x => GameHandler.Inventory.Has(new[] { x })) ?? _repairs[0];

        public bool Repair()
        {
            if (Hull.Current >= Hull.Max || !GameHandler.Inventory.TryConsume(new[] { RepairCost })) return false;

            Hull.Restore((Hull.IsDead ? 0 : Hull.Current / Hull.Max) + RepairPart);
            CombatSound.Play("pickup", .5f);
            return true;
        }

        private void OnHurt(Damage damage)
        {
            EffectService.Sparks(Hull.Center, -damage.Direction, 6);
        }

        /// <summary>
        /// The game isn't over, but the ship only flies after the repair
        /// </summary>
        private void OnBroken(Damage damage)
        {
            EffectService.Explosion(Hull.Center, 2.4f);
            CombatCamera.Shake(Hull.Center, .4f);
            CombatSound.Play("explosion", .9f);
            if (State == ShipState.Launching) StopEngines();
            Announce("Broken", "BrokenText");
        }

        #endregion Fuel and hull

        #region Flight

        /// <summary>
        /// Key of the text that says why it can't leave now, or null when it can
        /// </summary>
        public string GetReasonToStay()
        {
            if (Hull.IsDead) return "NeedsRepair";
            return Fuel < FlightFuel ? "NeedsFuel" : null;
        }

        /// <summary>
        /// Turn on the engines. The noise calls the last horde of the place
        /// </summary>
        public bool Launch()
        {
            if (State != ShipState.Landed || GetReasonToStay() != null) return false;

            State = ShipState.Launching;
            Engine = 0;
            Announce("Launching", "LaunchingText");
            if (AlertService.Instance != null) AlertService.Instance.Attack(1);
            return true;
        }

        public void StopEngines()
        {
            if (State != ShipState.Launching) return;
            State = ShipState.Landed;
            Engine = 0;
        }

        private void Update()
        {
            CombatCamera.Zoom = State == ShipState.Flying ? FlightZoom : IsInOrbit ? OrbitZoom : 1;
            if (IsInOrbit) MovePlanet();
            if (State != ShipState.Launching) return;

            Engine = Mathf.Min(1, Engine + Time.deltaTime / WarmTime);
            Burn(Engine * .8f);

            var player = PlayerCombatService.Instance;
            if (Engine >= 1 && player != null && !player.Health.IsDead && IsOnDeck(player.transform.position)) StartCoroutine(TakeOff());
        }

        /// <summary>
        /// Fire and smoke of the engines, with a power from 0 to 1
        /// </summary>
        private void Burn(float power)
        {
            _effect -= Time.deltaTime;
            if (_effect > 0) return;
            _effect = Mathf.Lerp(.16f, .025f, power);

            foreach (var side in new[] { -1, 1 })
            {
                var point = Center + new Vector3(TailLength - .3f, .35f, side * 3.05f);
                EffectService.Fire(point, Vector3.right * Mathf.Lerp(1.5f, 7, power), Mathf.Lerp(.3f, .8f, power));
                if (Random.value < .5f) EffectService.Smoke(point + Vector3.right * Random.Range(.5f, 2.5f), Mathf.Lerp(.25f, .6f, power));
            }
            if (!IsInOrbit) RaiseDust(power > .4f ? 2 : 1);
            CombatCamera.Shake(_world.Player.position, .05f * power);
        }

        /// <summary>
        /// Dust of the ground around the whole ship
        /// </summary>
        private void RaiseDust(int amount)
        {
            for (var i = 0; i < amount; i++)
            {
                var side = Random.value < .5f ? -1 : 1;
                var point = Center + new Vector3(Random.Range(-NoseLength, TailLength), .1f, side * Random.Range(HalfWidth + .5f, WingWidth + .5f));
                EffectService.Smoke(point, Random.Range(.3f, .7f));
            }
        }

        /// <summary>
        /// Fire that comes out from below the deck and pushes the ship up
        /// </summary>
        private void Lift()
        {
            foreach (var side in new[] { -1, 1 })
            {
                var point = Center + new Vector3(Random.Range(-HalfLength, HalfLength + 1f), -.1f, side * (HalfWidth + .6f));
                EffectService.Fire(point, new Vector3(0, -3, side * 3.5f), Random.Range(.4f, .8f), .35f);
            }
        }

        private IEnumerator TakeOff()
        {
            State = ShipState.Flying;
            _walls.SetActive(true);
            _floor.SetActive(true);
            WaveService.Instance.Stop();
            CombatCamera.IsFighting = true;
            Announce("TakeOff", "TakeOffText");
            CombatSound.Play("explosion", .8f);
            CollectField();
            Blast();

            for (var time = 0f; time < RiseTime; time += Time.deltaTime)
            {
                Burn(1);
                RaiseDust(2);
                Lift();
                _world.Depth = RiseHeight * Mathf.Pow(time / RiseTime, 2.5f);
                Fade = Mathf.InverseLerp(RiseTime - FadeTime, RiseTime, time);
                yield return null;
            }

            Fade = 1;
            RemoveEnemies();
            Move(_orbit);
            Fuel -= FlightFuel;
            FoodService.Instance.Spend(FlightFood);
            Trips++;
            GameHandler.Progress.AddXp(FlightXp);
            ObjectiveService.Report("flight", "", 1);
            State = ShipState.Orbit;
            AlertService.Instance.Reset();
            CombatCamera.IsFighting = false;
            Announce("Orbit", "OrbitText");
            yield return FadeIn();
        }

        /// <summary>
        /// What was built outside comes back to the inventory
        /// </summary>
        private void CollectField()
        {
            var machines = MachineGrid.Machines.Where(x => !IsOnDeck(x.transform.position)).ToList();
            foreach (var machine in machines) machine.Dismantle();
            if (machines.Count > 0)
                Toast.ShowToast(ToastType.Info, Locale.Translate["Ship"]["Title"], string.Format(Locale.Translate["Ship"]["Collected"], machines.Count));
        }

        /// <summary>
        /// The fire of the engines takes who is still around the ship
        /// </summary>
        private void Blast()
        {
            foreach (var side in new[] { -1, 1 })
                EffectService.Explosion(Center + new Vector3(TailLength + 1, .3f, side * 3.05f), 2.2f);

            foreach (var enemy in EnemyService.All.ToList())
            {
                var way = enemy.transform.position - Center;
                if (way.magnitude > BlastRadius || enemy.Health.IsDead) continue;
                enemy.Health.Hit(new Damage(BlastDamage, DamageType.Explosion, TeamEnum.Player, enemy.transform.position, way.normalized));
            }
        }

        private static void RemoveEnemies()
        {
            foreach (var enemy in EnemyService.All.ToList()) Destroy(enemy.gameObject);
        }

        /// <summary>
        /// Go down from the orbit to one of the places
        /// </summary>
        public bool Land(ShipSite site)
        {
            if (State != ShipState.Orbit) return false;
            StartCoroutine(GoDown(site));
            return true;
        }

        private IEnumerator GoDown(ShipSite site)
        {
            State = ShipState.Flying;
            for (var time = 0f; time < FadeTime * 2; time += Time.deltaTime)
            {
                Burn(.6f);
                Fade = time / (FadeTime * 2);
                yield return null;
            }

            Fade = 1;
            Move(site.Position);
            AlertService.Instance.Reset();

            // Some frames for the camera and the map
            for (var i = 0; i < 4; i++) yield return null;

            State = ShipState.Landed;
            RaiseDust(70);
            CombatCamera.Shake(_world.Player.position, .4f);
            CombatSound.Play("explosion", .7f);
            yield return FadeIn();
        }

        private IEnumerator FadeIn()
        {
            for (var time = 0f; time < FadeTime; time += Time.deltaTime)
            {
                Fade = 1 - time / FadeTime;
                yield return null;
            }
            Fade = 0;
        }

        private static void Announce(string title, string text)
        {
            CombatHudService.Announce(Locale.Translate["Ship"][title], Locale.Translate["Ship"][text]);
        }

        #endregion Flight

        #region Save

        [Serializable]
        private class Saved
        {
            public bool IsInOrbit;
            public Vector3 Center;
            public float Fuel;
            public float Hull;
            public int Trips;
        }

        public string SaveKey => "ship";

        public string Save()
        {
            return JsonUtility.ToJson(new Saved
            {
                IsInOrbit = IsInOrbit, Center = Center, Fuel = Fuel, Trips = Trips, Hull = Hull.IsDead ? 0 : Hull.Current / Hull.Max
            });
        }

        /// <summary>
        /// The player and the machines were already put on their places
        /// </summary>
        public void Load(string json)
        {
            _wasLoaded = true;
            Restore(JsonUtility.FromJson<Saved>(json));
        }

        private void Restore(Saved saved)
        {
            StopAllCoroutines();
            Fade = 0;
            Engine = 0;
            Fuel = saved.Fuel;
            Trips = saved.Trips;
            Hull.Restore(saved.Hull);
            if (saved.Hull <= 0) Hull.Hit(new Damage(MaxHull, DamageType.Melee, TeamEnum.Enemy, Hull.Center, Vector3.right));

            Place(saved.Center);
            SetOrbit(saved.IsInOrbit);
            State = saved.IsInOrbit ? ShipState.Orbit : ShipState.Landed;
            _world.SpawnPosition = Center + _spawnOffset;
            _world.Reload();
        }

        /// <summary>
        /// The games saved before the ship start with it on the first place
        /// </summary>
        private void OnLoaded()
        {
            if (!_wasLoaded) Restore(new Saved { Center = _start, Fuel = StartFuel, Hull = 1 });
            _wasLoaded = false;
        }

        #endregion Save
    }
}
