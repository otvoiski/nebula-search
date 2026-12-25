using System;
using System.Collections;
using System.IO;
using System.Linq;
using Assets.Data;
using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Material = Assets.Data.Enum.Material;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Assets.Tests
{
    /// <summary>
    /// The ship, the alert and the flights. Set NEBULA_SCREENSHOTS with a folder to also save what was drawn
    /// </summary>
    public class ShipTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const string SaveFile = "test.json";

        private ShipService _ship;
        private AlertService _alert;
        private WaveService _waves;
        private WorldService _world;
        private RenderTexture _screen;
        private string _folder;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Random.InitState(5);
            _folder = Path.Combine(Application.temporaryCachePath, "NebulaShipTests");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            SaveService.Folder = _folder;

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            Time.captureDeltaTime = .05f;
            yield return null;
            yield return null;

            _ship = ShipService.Instance;
            _alert = AlertService.Instance;
            _waves = WaveService.Instance;
            _world = WorldService.Instance;
            RoamService.Instance.IsPaused = true;
            PlayerCombatService.Instance.Health.DamageTaken = 0;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0;
            SaveService.Folder = null;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            foreach (var camera in Camera.allCameras) camera.targetTexture = null;
            if (_screen != null) _screen.Release();

            // They survive the scene, so the next test would have two of each
            Object.Destroy(GameObject.Find(ViewHandler.NAME));
            Object.Destroy(GameObject.Find("GAME HANDLER"));
            yield return null;
        }

        #region Deck

        [Test]
        public void MachinesOnlyFitOnTheDeck()
        {
            var free = _ship.Center + new Vector3(0, 0, ShipService.HalfWidth);
            var outside = _ship.Center + new Vector3(0, 0, ShipService.HalfWidth + 6);
            Assert.IsNull(_ship.GetReasonToNotBuild(GetItem("Furnace"), free));
            Assert.AreEqual("OnlyOnDeck", _ship.GetReasonToNotBuild(GetItem("Furnace"), outside));
            Assert.AreEqual("OnlyOnDeck", _ship.GetReasonToNotBuild(GetItem("Gun Turret"), outside));
            Assert.AreEqual("CannotConstruct", _ship.GetReasonToNotBuild(GetItem("Wire"), _ship.Console.Position));
            foreach (var item in new[] { "Mining Drill", "Wire", "Item Tube", "Land Mine" })
                Assert.IsNull(_ship.GetReasonToNotBuild(GetItem(item), outside), item);
        }

        [UnityTest]
        public IEnumerator DeckHasFewTurrets()
        {
            var place = _ship.Center + new Vector3(-4, 0, ShipService.HalfWidth);
            for (var i = 0; i < ShipService.MaxTurrets; i++)
            {
                Assert.IsNull(_ship.GetReasonToNotBuild(GetItem("Gun Turret"), place + Vector3.right * i));
                Build("Gun Turret", place + Vector3.right * i);
                yield return null;
            }

            Assert.AreEqual("TurretLimit", _ship.GetReasonToNotBuild(GetItem("Laser Turret"), place + Vector3.right * 6));
            Assert.IsNull(_ship.GetReasonToNotBuild(GetItem("Furnace"), place + Vector3.right * 6));
        }

        [Test]
        public void SceneMachinesStartOnTheDeck()
        {
            foreach (var machine in GetMachines()) Assert.IsTrue(_ship.IsOnDeck(machine.transform.position), machine.name);
            Assert.IsTrue(_ship.IsOnDeck(_world.Player.position));
        }

        [Test]
        public void EveryRegionHasAPlaceToLand([Values(WorldService.DefaultSeed, 1, 2, 3)] int seed)
        {
            var map = new WorldMap(seed);
            var missing = 0;
            foreach (var region in RegionInfo.All.Keys.Where(x => x != Region.Crater && x != Region.Edge))
            {
                var place = map.FindLanding(region, ShipService.GetArea(Vector3.zero));
                if (place == null)
                {
                    missing++;
                    continue;
                }
                Assert.AreEqual(region, map.GetRegion(place.Value));

                // The machines are always on whole numbers
                Assert.AreEqual(Mathf.Round(place.Value.x), place.Value.x);
                Assert.AreEqual(Mathf.Round(place.Value.z), place.Value.z);
            }

            // On other maps the lava can take all the space of one region
            Assert.LessOrEqual(missing, seed == WorldService.DefaultSeed ? 0 : 1);
        }

        #endregion Deck

        #region Alert

        [UnityTest]
        public IEnumerator HordeAlwaysGivesAWarning()
        {
            _alert.Restore(.9999f, 0, 0);
            yield return Wait(1);
            Assert.IsTrue(_alert.IsComing);
            Assert.IsFalse(_waves.IsFighting);
            Assert.Greater(_alert.Timer, AlertService.Warning);

            _alert.Restore(1, 0, .2f);
            yield return Wait(1);
            Assert.IsTrue(_waves.IsFighting);
            Assert.AreEqual(1, _waves.Wave);

            while (_waves.IsFighting)
            {
                foreach (var enemy in EnemyService.All.ToList()) Kill(enemy.Health);
                yield return null;
            }
            Assert.AreEqual(1, _alert.Hordes);
            Assert.AreEqual(2, _alert.Strength);
            Assert.Less(_alert.Level, .5f);
        }

        [UnityTest]
        public IEnumerator FirstMinutesAreQuiet()
        {
            yield return Wait(120);
            Assert.IsFalse(_alert.IsComing);
            Assert.That(_alert.Level, Is.InRange(.05f, .4f));
        }

        [Test]
        public void NoiseMakesTheAlertGrow()
        {
            var level = _alert.Level;
            CombatService.Explode(new Vector3(30, 0, 30), 1, 1, TeamEnum.Player);
            Assert.Greater(_alert.Level, level);
        }

        #endregion Alert

        #region Flight

        [UnityTest]
        public IEnumerator ShipFliesWithItsMachinesAndLands()
        {
            // Without fuel nothing happens
            Assert.IsFalse(_ship.Launch());
            Refuel();

            var generator = GetMachines().Single(x => x.Type.Category == CategoryItemEnum.Generator);
            generator.Amount = 5;
            var offsets = GetOffsets();
            var wires = GameHandler.Inventory.GetAmount(Material.Cable);
            Build("Wire", _ship.Center + new Vector3(0, 0, 9));
            yield return null;

            yield return Launch();
            Assert.IsTrue(_ship.IsInOrbit);
            Assert.AreEqual(1, _ship.Trips);
            Assert.AreEqual(ShipService.MaxFuel - ShipService.FlightFuel, _ship.Fuel, .1f);
            Assert.IsEmpty(EnemyService.All);
            Assert.IsFalse(_waves.IsFighting);
            CollectionAssert.AreEquivalent(offsets, GetOffsets());
            Assert.Greater(GameHandler.Inventory.GetAmount(Material.Cable), wires);
            Assert.IsTrue(_ship.IsOnDeck(_world.Player.position));

            // It's safe, and the machines still work
            var consumer = GetMachines().First(x => x.Type.Title == "Electrolyte");
            consumer.Buffer = 0;
            generator.Buffer = generator.Type.MaxBuffer;
            yield return Wait(20);
            Assert.AreEqual(0, _alert.Level);
            Assert.IsEmpty(EnemyService.All);
            Assert.Greater(consumer.Buffer, 0);

            // The player can't fall
            var controller = _world.Player.GetComponent<CharacterController>();
            for (var i = 0; i < 100; i++) controller.Move(new Vector3(.3f, -.05f, .3f));
            Assert.IsTrue(_ship.IsOnDeck(_world.Player.position));
            Assert.Greater(_world.Player.position.y, -1);

            var frost = _ship.Sites.Single(x => x.Region == Region.Frost);
            Assert.IsTrue(_ship.Land(frost));
            yield return Wait(3);
            Assert.AreEqual(ShipState.Landed, _ship.State);
            Assert.AreEqual(0, _ship.Fade);
            Assert.AreEqual(Region.Frost, _world.Region);
            Assert.AreEqual(frost.Position, _ship.Center);
            CollectionAssert.AreEquivalent(offsets, GetOffsets());
            Assert.IsTrue(_ship.IsOnDeck(_world.Player.position));
            Assert.IsTrue(_ship.IsOnDeck(_world.SpawnPosition));
            Assert.AreEqual(2, _alert.Strength);
        }

        [UnityTest]
        public IEnumerator ShipWaitsForThePlayer()
        {
            Refuel();
            _world.MovePlayer(new Vector3(5, 0, 14));
            Assert.IsTrue(_ship.Launch());
            Assert.IsTrue(_waves.IsFighting);
            yield return Wait(ShipService.WarmTime + 2);
            Assert.IsTrue(_ship.IsWaiting);

            _ship.StopEngines();
            Assert.AreEqual(ShipState.Landed, _ship.State);
        }

        [UnityTest]
        public IEnumerator BrokenShipNeedsARepair()
        {
            Refuel();
            Kill(_ship.Hull, TeamEnum.Enemy);
            Assert.AreEqual("NeedsRepair", _ship.GetReasonToStay());
            Assert.IsFalse(_ship.Launch());

            GameHandler.Inventory.Add(Material.Iron, 100);
            Assert.IsTrue(_ship.Repair());
            Assert.IsFalse(_ship.Hull.IsDead);
            Assert.IsNull(_ship.GetReasonToStay());
            while (_ship.Repair()) yield return null;
            Assert.AreEqual(_ship.Hull.Max, _ship.Hull.Current);
        }

        [UnityTest]
        public IEnumerator SavedGameKeepsTheOrbit()
        {
            Refuel();
            yield return Launch();
            var offsets = GetOffsets();
            Assert.IsTrue(SaveService.Instance.SaveGame(SaveFile));

            _ship.Land(_ship.Sites.Single(x => x.Region == Region.Dust));
            yield return Wait(3);
            Assert.IsTrue(SaveService.Instance.LoadGame(SaveFile));
            while (SaveService.Instance.IsLoading) yield return null;
            yield return null;

            Assert.IsTrue(_ship.IsInOrbit);
            Assert.AreEqual(ShipState.Orbit, _ship.State);
            CollectionAssert.AreEquivalent(offsets, GetOffsets());
            Assert.IsTrue(_ship.IsOnDeck(_world.Player.position));

            Assert.IsTrue(_ship.Land(_ship.Sites[0]));
            yield return Wait(3);
            Assert.AreEqual(Region.Crater, _world.GetRegion(_world.Player.position));
        }

        #endregion Flight

        /// <summary>
        /// The whole trip, from the camera of the player
        /// </summary>
        [UnityTest]
        public IEnumerator DrawTheTrip()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS"))) Assert.Ignore("There is no folder for the pictures");

            _screen = new RenderTexture(1920, 1080, 24);
            foreach (var camera in Camera.allCameras) camera.targetTexture = _screen;
            var screen = Object.FindFirstObjectByType<ShipScreen>();
            GameHandler.Inventory.Add(Material.Coal, 60);
            foreach (var x in new[] { -4, 4 })
            foreach (var z in new[] { -4, 4 })
                Build(x < 0 ? "Gun Turret" : "Tesla Coil", _ship.Center + new Vector3(x, 0, z));
            Build("Greenhouse", _ship.Center + new Vector3(-2, 0, -4));
            Build("Furnace", _ship.Center + new Vector3(-3, 0, 1));
            Build("Warehouse", _ship.Center + new Vector3(0, 0, 3));

            _alert.Restore(.35f, 0, 0);
            yield return Wait(3);
            Save("1 landed");
            yield return SaveWhole("2 whole ship");

            _alert.Warn();
            yield return Wait(1);
            Save("3 radar");
            screen.Open();
            yield return Wait(.2f);
            Save("4 console");
            screen.Close();

            Refuel();
            _ship.Launch();
            for (var i = 0; i < 6; i++)
            {
                foreach (var machine in GetMachines().Where(x => x.Type.Category == CategoryItemEnum.Defense))
                {
                    machine.Buffer = machine.Type.MaxBuffer;
                    machine.SetStored(Material.Ammo, machine.GetCapacity(Material.Ammo));
                }
                yield return Wait(5);
                Save($"5 engines {i}");
            }
            for (var time = 0f; time < 60 && _ship.State != ShipState.Flying; time += .05f) yield return null;
            yield return Wait(1.4f);
            Save("6 take off");
            yield return Wait(1.2f);
            Save("6 take off end");
            for (var time = 0f; time < 60 && _ship.State != ShipState.Orbit; time += .05f) yield return null;
            yield return Wait(5);
            Save("7 orbit");
            yield return SaveWhole("8 orbit whole ship");
            screen.Open();
            yield return Wait(.2f);
            screen.GetComponentsInChildren<UnityEngine.UI.Button>().Single(x => x.name == "Site Frost").onClick.Invoke();
            yield return Wait(.2f);
            Save("9 choose");
            screen.Close();

            foreach (var region in new[] { Region.Frost })
            {
                _ship.Land(_ship.Sites.Single(x => x.Region == region));
                yield return Wait(4);
                Save($"10 {region}");
                yield return SaveWhole($"11 {region} whole ship");
            }
        }

        #region Help

        private static MachineModel GetItem(string title) => GameHandler.Items.SelectMany(x => x.Value).Single(x => x.Title == title);

        private static Transform Map => SceneManager.GetActiveScene().GetRootGameObjects().Single(x => x.name == "Map").transform;

        private static MachineService[] GetMachines() => Map.GetComponentsInChildren<MachineService>();

        private string[] GetOffsets()
        {
            return GetMachines().Select(x => $"{x.Type.name} {x.transform.position.x - _ship.Center.x:0.0} {x.transform.position.z - _ship.Center.z:0.0}").ToArray();
        }

        private static void Build(string title, Vector3 position) => Object.Instantiate(GetItem(title).Prefab, position, Quaternion.identity, Map);

        private void Refuel()
        {
            GameHandler.Inventory.Add(Material.Coal, 100);
            for (var i = 0; i < 30; i++) _ship.Refuel();
            Assert.AreEqual(ShipService.MaxFuel, _ship.Fuel);
        }

        private IEnumerator Launch()
        {
            Assert.IsTrue(_ship.Launch());
            _world.MovePlayer(_world.SpawnPosition);
            for (var time = 0f; time < ShipService.WarmTime + 20 && _ship.State != ShipState.Orbit; time += .05f)
            {
                // Nobody takes the player from the deck
                if (_ship.State == ShipState.Launching)
                    foreach (var enemy in EnemyService.All.ToList()) Kill(enemy.Health);
                yield return null;
            }
            Assert.AreEqual(ShipState.Orbit, _ship.State);
            yield return Wait(1);
        }

        private static void Kill(HealthService health, TeamEnum from = TeamEnum.Player)
        {
            health.Hit(new Damage(health.Max * 20, DamageType.Bullet, from, health.Center, Vector3.forward));
        }

        /// <summary>
        /// The time of each frame is fixed, so it doesn't depend on the computer
        /// </summary>
        private static IEnumerator Wait(float seconds)
        {
            for (var time = 0f; time < seconds; time += Time.captureDeltaTime) yield return null;
        }

        private IEnumerator SaveWhole(string name)
        {
            var camera = Camera.main;
            var size = camera.orthographicSize;
            var handler = _world.Player.GetComponent<PlayerHandler>();
            handler.enabled = false;
            camera.GetComponent<CombatCamera>().enabled = false;
            camera.orthographicSize = 8.5f;
            camera.transform.position += _ship.Center - _world.Player.position;
            yield return null;
            yield return null;
            Save(name);
            camera.transform.position -= _ship.Center - _world.Player.position;
            camera.orthographicSize = size;
            camera.GetComponent<CombatCamera>().enabled = true;
            handler.enabled = true;
            yield return Wait(1);
        }

        private void Save(string name)
        {
            foreach (var camera in Camera.allCameras.OrderBy(x => x.depth)) camera.Render();

            RenderTexture.active = _screen;
            var image = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0);
            RenderTexture.active = null;

            var folder = Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"ship {name}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        #endregion Help
    }
}
