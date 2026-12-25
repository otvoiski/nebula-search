using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Data;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using Assets.Data.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Material = Assets.Data.Enum.Material;
using Object = UnityEngine.Object;

namespace Assets.Tests
{
    /// <summary>
    /// The map of the prototype scene: exploring, collecting, objectives and the saved game
    /// </summary>
    public class WorldTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const string File = "test.json";

        private GameObject _viewHandler;
        private GameObject _gameHandler;
        private WorldService _world;
        private InteractionService _interaction;
        private string _folder;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "NebulaTests");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            SaveService.Folder = _folder;

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            _viewHandler = GameObject.Find(ViewHandler.NAME);
            _gameHandler = GameObject.Find("GAME HANDLER");
            _world = WorldService.Instance;
            _interaction = InteractionService.Instance;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            SaveService.Folder = null;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);

            // They survive the scene, so the next test would have two of each
            Object.Destroy(_viewHandler);
            Object.Destroy(_gameHandler);
            yield return null;
        }

        #region Map

        [Test]
        public void SameSeedMakesTheSameMap()
        {
            string Describe(WorldMap map) => string.Join("|", map.GetAllObjects().Select(x => $"{x.Id} {x.Model} {x.Position} {x.Node?.Amount}"));

            var first = Describe(new WorldMap(5));
            Assert.AreEqual(first, Describe(new WorldMap(5)));
            Assert.AreNotEqual(first, Describe(new WorldMap(6)));
        }

        [Test]
        public void MapHasEverythingThatTheStoryNeeds([Values(WorldService.DefaultSeed, 1, 2, 3)] int seed)
        {
            var map = new WorldMap(seed);
            var objects = map.GetAllObjects().ToList();

            Assert.AreEqual(objects.Count, objects.Select(x => x.Id).Distinct().Count());
            Assert.AreEqual(7, map.Beacons.Select(x => map.GetRegion(x.Position)).Distinct().Count());
            Assert.AreEqual(1, objects.Count(x => x.Kind == WorldObjectKind.Monolith));
            CollectionAssert.AreEquivalent(
                Enumerable.Range(1, WorldMap.LogCount),
                objects.Where(x => x.Kind == WorldObjectKind.Log).Select(x => x.Value));
            Assert.Greater(objects.Count(x => x.Kind == WorldObjectKind.Crate), 40);

            // Every resource of the regions exists
            foreach (var material in RegionInfo.All.Values.SelectMany(x => x.Materials).Select(x => x.Item).Distinct())
                Assert.Greater(objects.Where(x => x.Node?.Material == material).Sum(x => x.Node.Amount), 40, $"{material}");
        }

        [Test]
        public void StartOfThePlayerIsClean()
        {
            foreach (var item in _world.Map.GetObjects(Vector3.zero, WorldMap.SafeRadius))
                if (new Vector2(item.Position.x, item.Position.z).magnitude < 12)
                    Assert.Fail($"{item.Model} at {item.Position}");
            Assert.AreEqual(Region.Crater, _world.GetRegion(_world.SpawnPosition));
            Assert.AreEqual(0, _world.GetDanger(_world.SpawnPosition));
        }

        [Test]
        public void EnemiesAppearOnFreePlacesFarFromTheStart()
        {
            CollectionAssert.IsNotEmpty(_world.EnemySpawns);
            foreach (EnemySpawnKind kind in System.Enum.GetValues(typeof(EnemySpawnKind)))
                Assert.IsTrue(_world.EnemySpawns.Any(x => x.Kind == kind), $"{kind}");

            foreach (var spawn in _world.EnemySpawns)
            {
                Assert.Greater(spawn.Position.magnitude, WorldMap.SafeRadius);
                Assert.That(spawn.Danger, Is.InRange(1, 5));
            }
            Assert.Greater(_world.EnemySpawns.Count(x => _world.IsFree(x.Position)), _world.EnemySpawns.Count * .95f);
        }

        [Test]
        public void EverythingHasModelTextAndIcon()
        {
            foreach (var model in _world.Map.GetAllObjects().Select(x => x.Model).Distinct()
                .Concat(WorldModels.Solid)
                .Concat(new[] { "CrateOpen", "BeaconOn", "BlackBoxOff", "ImpactMark" })
                .Concat(RegionInfo.All.Values.Select(x => x.Particle)))
                Assert.IsNotNull(WorldModels.GetMesh(model), model);

            Assert.IsNotNull(WorldModels.Palette);
            foreach (Ground ground in System.Enum.GetValues(typeof(Ground)))
                Assert.IsNotNull(WorldModels.GetGround(ground), $"{ground}");

            foreach (var material in _world.Map.GetAllObjects().Where(x => x.Node != null).Select(x => x.Node.Material).Distinct())
                Assert.IsNotNull(WorldModels.GetMesh($"Chip{material}"), $"{material}");

            foreach (var icon in new[] { "MapPlayer", "MapBeacon", "MapBeaconOn", "MapSupply", "MapNest", "MapWreck", "MapMonolith", "MapOre", "MapPoint", "Sun", "Moon" })
                Assert.IsNotNull(PixelUi.GetSprite($"World/{icon}"), icon);
        }

        [Test]
        public void EveryTextExistsOnAllLanguages([Values(Language.BR, Language.EN)] Language language)
        {
            Locale.LoadLocate(language);
            try
            {
                void Check(string section, string key) => Assert.IsFalse(string.IsNullOrEmpty(Locale.Translate[section][key]), $"{language} {section} {key}");

                foreach (Region region in System.Enum.GetValues(typeof(Region))) Check("Region", $"{region}");
                foreach (var kind in System.Enum.GetValues(typeof(WorldEventKind)).Cast<WorldEventKind>().Skip(1))
                {
                    Check("Event", $"{kind}");
                    Check("Event", $"{kind}Text");
                }

                foreach (var objective in Objective.CreateStory())
                {
                    Check("Objective", objective.Id);
                    Check("Objective", $"{objective.Id}Text");
                }

                for (var i = 1; i <= WorldMap.LogCount; i++)
                {
                    Check("Log", $"Title{i}");
                    Check("Log", $"Text{i}");
                }
            }
            finally
            {
                Locale.LoadLocate(Language.BR);
            }
        }

        [UnityTest]
        public IEnumerator ChunksFollowThePlayer()
        {
            _world.MovePlayer(new Vector3(-100, 0, 40));
            yield return null;

            var chunks = _world.GetComponentsInChildren<WorldChunk>();
            Assert.Less(chunks.Length, 20);
            CollectionAssert.IsNotEmpty(_world.GetComponentsInChildren<WorldObjectView>());
            Assert.IsTrue(_world.Discovery.IsSeen(-100, 40));
            Assert.IsFalse(_world.Discovery.IsSeen(100, -40));
            Assert.AreEqual(Region.Graveyard, _world.Region);
        }

        [UnityTest]
        public IEnumerator PlayerCannotLeaveTheMap()
        {
            _world.MovePlayer(new Vector3(WorldMap.Size - 6, 0, 0));
            yield return null;

            var controller = _world.Player.GetComponent<CharacterController>();
            for (var i = 0; i < 60; i++)
            {
                controller.Move(new Vector3(.4f, -.05f, 0));
                yield return null;
            }

            Assert.Less(_world.Player.position.x, WorldMap.Size + .5f);
        }

        #endregion Map

        #region Resources

        [UnityTest]
        public IEnumerator CollectingMovesTheResourceToTheInventory()
        {
            var item = FindResource(Material.Iron);
            _world.MovePlayer(item.Position + Vector3.right);
            yield return null;

            var before = GameHandler.Inventory.GetAmount(Material.Iron);
            var amount = item.Node.Amount;
            Assert.IsTrue(_interaction.Collect(item));

            Assert.AreEqual(amount - 1, item.Node.Amount);
            Assert.AreEqual(before + 1, GameHandler.Inventory.GetAmount(Material.Iron));
            Assert.AreEqual(2, GameHandler.Progress.Xp);
            Assert.AreEqual(1, GameHandler.Progress.GetTotal("collect", "Iron"));

            while (item.Node.Amount > 0) _interaction.Collect(item);
            yield return null;
            Assert.IsFalse(_world.GetView(item).gameObject.activeSelf);
            Assert.AreNotEqual(item.Node, ResourceNode.FindNearest(item.Position, 5));
        }

        [UnityTest]
        public IEnumerator RareResourcesNeedLevel()
        {
            var item = FindResource(Material.Uranium);
            _world.MovePlayer(item.Position + Vector3.right);
            yield return null;

            Assert.IsFalse(_interaction.Collect(item));
            Assert.AreEqual(0, GameHandler.Inventory.GetAmount(Material.Uranium));

            GameHandler.Progress.AddXp(ProgressModel.GetXp(5));
            Assert.IsTrue(_interaction.Collect(item));
            Assert.Greater(GameHandler.Inventory.GetAmount(Material.Uranium), 0);
        }

        [Test]
        public void MachinesExtractFromFarAndItGrowsAgain()
        {
            var item = FindResource(Material.Copper);
            var node = ResourceNode.FindNearest(item.Position, 1);
            Assert.AreEqual(item.Node, node);

            var amount = node.Amount;
            Assert.AreEqual(amount, node.Extract(1000));
            Assert.AreEqual(0, node.Extract(1));

            _world.Map.Grow(node.DepletedDay + ResourceNode.DaysToGrow - 1);
            Assert.AreEqual(0, node.Amount);
            _world.Map.Grow(node.DepletedDay + ResourceNode.DaysToGrow);
            Assert.AreEqual(amount, node.Amount);
        }

        [UnityTest]
        public IEnumerator CratesOpenOnce()
        {
            var crate = _world.Map.PointObjects.First(x => x.Kind == WorldObjectKind.Crate);
            _world.MovePlayer(_world.Map.FindFree(crate.Position, .5f));
            yield return null;
            Assert.IsNotNull(_interaction.Target);

            var before = GameHandler.Inventory.Items.Sum(x => x.Value);
            Assert.IsTrue(_interaction.Use(crate));
            Assert.Greater(GameHandler.Inventory.Items.Sum(x => x.Value), before);
            Assert.IsFalse(_interaction.Use(crate));
        }

        #endregion Resources

        #region Progress

        [Test]
        public void LevelFollowsTheFormula()
        {
            Assert.AreEqual(64, ProgressModel.GetXp(2));
            Assert.AreEqual(1, ProgressModel.GetLevel(63));
            Assert.AreEqual(2, ProgressModel.GetLevel(64));
            Assert.AreEqual(10, ProgressModel.GetLevel(1600));

            var progress = new ProgressModel();
            var levels = new List<int>();
            progress.LevelUp += levels.Add;
            progress.AddXp(70);
            CollectionAssert.AreEqual(new[] { 2 }, levels);
            Assert.AreEqual(6, progress.LevelXp);
            Assert.AreEqual(80, progress.LevelSize);
        }

        [UnityTest]
        public IEnumerator StoryCanBeFinished()
        {
            var service = ObjectiveService.Instance;
            while (service.Current != null)
            {
                var objective = service.Current;
                if (objective.Action == "signal") break;
                ObjectiveService.Report(objective.Action, objective.Target, objective.Amount);
                Assert.AreNotEqual(objective, service.Current, objective.Id);
            }

            Assert.AreEqual("Signal", service.Current.Id);
            Assert.AreEqual(ObjectiveService.ContractCount, service.Contracts.Count);

            // The monolith needs all beacons and the resources
            var monolith = _world.Map.PointObjects.Single(x => x.Kind == WorldObjectKind.Monolith);
            Assert.IsFalse(_interaction.Use(monolith));
            foreach (var beacon in _world.Map.Beacons.ToList())
            {
                foreach (var cost in InteractionService.BeaconCost) GameHandler.Inventory.Add(cost.Material, cost.Amount);
                Assert.IsTrue(_interaction.Use(beacon));
            }

            foreach (var cost in InteractionService.MonolithCost) GameHandler.Inventory.Add(cost.Material, cost.Amount);
            Assert.IsTrue(_interaction.Use(monolith));
            Assert.IsNull(service.Current);
            yield return null;
            Assert.IsTrue(_viewHandler.GetComponentInChildren<LogScreen>().IsShown);
        }

        [UnityTest]
        public IEnumerator BuildingCountsForTheObjectives()
        {
            var wire = Resources.LoadAll<MachineModel>("Items").Single(x => x.Title == "Wire");
            var build = _viewHandler.transform.Find("BuildScreen");
            build.SendMessage("ToggleBuildScreen");
            yield return null;
            build.Find("Window/List").GetComponentsInChildren<Button>().Single(x => x.GetComponentInChildren<Text>().text == wire.Name).onClick.Invoke();
            build.Find("Window/Info/BuildButton").GetComponent<Button>().onClick.Invoke();
            _gameHandler.GetComponentInChildren<MachineService>().transform.position = new Vector3(3, -.5f, 5);
            build.SendMessage("ClickToConstruct");

            Assert.AreEqual(1, GameHandler.Progress.GetTotal("build", "Wire"));
        }

        #endregion Progress

        #region Time and events

        [UnityTest]
        public IEnumerator NightComesAndEnds()
        {
            var day = DayService.Instance;
            var changes = new List<bool>();
            day.NightChanged += changes.Add;
            Assert.IsFalse(day.IsNight);
            Assert.AreEqual(1, day.SunLight, .01f);

            day.Advance(.6f);
            Assert.IsTrue(day.IsNight);
            Assert.AreEqual(0, day.SunLight, .01f);
            day.Advance(.4f);
            Assert.IsFalse(day.IsNight);
            Assert.AreEqual(2, day.Day);
            CollectionAssert.AreEqual(new[] { true, false }, changes);
            yield return null;
            Assert.AreEqual(1, GameHandler.Progress.GetTotal("night"));
        }

        [UnityTest]
        public IEnumerator EveryEventStartsAndEnds()
        {
            var service = WorldEventService.Instance;
            Time.timeScale = 10;
            foreach (var kind in System.Enum.GetValues(typeof(WorldEventKind)).Cast<WorldEventKind>().Skip(1))
            {
                service.Begin(kind);
                Assert.AreEqual(kind, service.Current);
                if (kind == WorldEventKind.Eclipse) Assert.IsTrue(DayService.Instance.IsNight);
                if (kind == WorldEventKind.SolarStorm) Assert.Greater(DayService.Instance.SunLight, 1);
                if (kind == WorldEventKind.MeteorShower) service.DropMeteor(_world.Player.position + Vector3.right * 5);
                yield return new WaitForSeconds(3);
                service.End();
                Assert.AreEqual(WorldEventKind.None, service.Current);
            }

            Assert.IsFalse(DayService.Instance.IsNight);
            Assert.AreEqual(1, GameHandler.Progress.XpBonus);

            // The crate that fell can be opened
            Assert.IsTrue(_interaction.Use(service.Supply));
        }

        #endregion Time and events

        #region Save

        private class Saveable : ISaveable
        {
            public string Value = "life 40";
            public string SaveKey => "test";
            public string Save() => Value;
            public void Load(string json) => Value = json;
        }

        [UnityTest]
        public IEnumerator LoadingGivesEverythingBack()
        {
            var extra = new Saveable();
            SaveService.Register(extra);

            // Play a little
            var item = FindResource(Material.Iron);
            _world.MovePlayer(item.Position + Vector3.right);
            _interaction.Collect(item);
            _interaction.Collect(item);
            var crate = _world.Map.PointObjects.First(x => x.Kind == WorldObjectKind.Crate);
            _interaction.Use(crate);
            DayService.Instance.Set(3, .4f);
            var generator = GetMachines().Single(x => x.Type.Category == CategoryItemEnum.Generator);
            generator.Buffer = 123;
            generator.Amount = 7;

            var position = _world.Player.position;
            var inventory = GetInventory();
            var amount = item.Node.Amount;
            var xp = GameHandler.Progress.Xp;
            var machines = GetMachines().Select(Describe).ToList();
            Assert.IsTrue(SaveService.Instance.SaveGame(File));

            // Change everything
            _interaction.Collect(item);
            GameHandler.Inventory.Add(Material.Gold, 50);
            GameHandler.Progress.AddXp(500);
            DayService.Instance.Set(9, .9f);
            extra.Value = "other";
            foreach (var machine in GetMachines().Take(5)) Object.Destroy(machine.gameObject);
            _world.MovePlayer(Vector3.zero);
            yield return null;

            Assert.IsTrue(SaveService.Instance.LoadGame(File));
            while (SaveService.Instance.IsLoading) yield return null;

            Assert.AreEqual(inventory, GetInventory());
            Assert.AreEqual(amount, item.Node.Amount);
            Assert.AreEqual(xp, GameHandler.Progress.Xp);
            Assert.AreEqual(3, DayService.Instance.Day);
            Assert.IsTrue(crate.IsUsed);
            Assert.AreEqual("life 40", extra.Value);
            Assert.Less(Vector3.Distance(position, _world.Player.position), .5f);
            CollectionAssert.AreEquivalent(machines, GetMachines().Select(Describe));

            generator = GetMachines().Single(x => x.Type.Category == CategoryItemEnum.Generator);
            Assert.That(generator.Buffer, Is.InRange(100, 160));
            Assert.That(generator.Amount, Is.InRange(6, 7));
            SaveService.Unregister(extra);
        }

        [UnityTest]
        public IEnumerator MachinesWorkAfterLoading()
        {
            Assert.IsTrue(SaveService.Instance.SaveGame(File));
            Assert.IsTrue(SaveService.Instance.LoadGame(File));
            yield return null;
            yield return null;

            Time.timeScale = 10;
            var machines = GetMachines().Where(x => x.Type.Category == CategoryItemEnum.Machine).ToList();
            Assert.AreEqual(4, machines.Count);
            for (var second = 0; second < 60 && machines.Any(x => x.Buffer == 0); second++) yield return new WaitForSeconds(1);
            Assert.IsTrue(machines.All(x => x.Buffer > 0));
        }

        [Test]
        public void LoadingWithoutAFileChangesNothing()
        {
            Assert.IsFalse(SaveService.HasSave);
            Assert.IsFalse(SaveService.Instance.LoadGame());
        }

        #endregion Save

        #region Screens

        [UnityTest]
        public IEnumerator WindowsOpenOneAtATime()
        {
            var map = _viewHandler.GetComponentInChildren<MapScreen>();
            var objectives = _viewHandler.GetComponentInChildren<ObjectiveScreen>();
            map.Open();
            objectives.Open();
            yield return null;
            Assert.IsTrue(map.IsShown);
            Assert.IsFalse(objectives.IsShown);

            map.Close();
            Assert.IsFalse(ViewHandler.IsOpen);
            objectives.Open();
            Assert.IsTrue(objectives.IsShown);
        }

        [UnityTest]
        public IEnumerator OnlyTheNewestMessagesAreShown()
        {
            var toasts = _viewHandler.GetComponent<ViewHandler>().MainScreen.Toast;
            var map = _viewHandler.GetComponentInChildren<MapScreen>();
            map.Open();
            Toast.ShowToast(ToastType.Info, "First", "");
            Toast.ShowToast(ToastType.Info, "Second", "");
            Toast.ShowToast(ToastType.Info, "Third", "");
            yield return null;
            Assert.AreEqual(1, toasts.Cast<Transform>().Count(x => x.gameObject.activeSelf));

            map.Close();
            yield return null;
            Assert.AreEqual(2, toasts.Cast<Transform>().Count(x => x.gameObject.activeSelf));
        }

        [UnityTest]
        public IEnumerator PlayerIsOnTheMapEvenOnTheBorder()
        {
            _world.MovePlayer(new Vector3(WorldMap.Size - 2, 0, 0));
            var map = _viewHandler.GetComponentInChildren<MapScreen>();
            map.Open();
            yield return null;
            Assert.IsTrue(map.transform.Find("Window/Slot/MapView/Player").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator BeaconsAreUsedToTravel()
        {
            var beacon = _world.Map.Beacons.First();
            var map = _viewHandler.GetComponentInChildren<MapScreen>();
            map.Travel(beacon);
            Assert.Less(_world.Player.position.magnitude, WorldMap.SafeRadius);

            _interaction.Use(beacon);
            map.Travel(beacon);
            yield return null;
            Assert.Less(Vector3.Distance(beacon.Position, _world.Player.position), 8);
        }

        #endregion Screens

        /// <summary>
        /// The closest one to the start
        /// </summary>
        private WorldObject FindResource(Material material)
        {
            return _world.Map.GetAllObjects().Where(x => x.Node?.Material == material).OrderBy(x => x.Position.sqrMagnitude).First();
        }

        private static string GetInventory() => string.Join(", ", GameHandler.Inventory.Items.Select(x => $"{x.Key} {x.Value}"));

        private static string Describe(MachineService machine)
        {
            var position = machine.transform.position;
            return $"{machine.Type.name} {position.x:0.0} {position.y:0.0} {position.z:0.0}";
        }

        private static MachineService[] GetMachines()
        {
            return SceneManager.GetActiveScene().GetRootGameObjects().Single(x => x.name == "Map")
                .GetComponentsInChildren<MachineService>();
        }
    }
}
