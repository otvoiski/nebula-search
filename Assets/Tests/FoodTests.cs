using System;
using System.Collections;
using System.IO;
using System.Linq;
using Assets.Data;
using Assets.Data.Combat;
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
    /// Hunger, garden and kitchen. Set NEBULA_SCREENSHOTS with a folder to also save what was drawn
    /// </summary>
    public class FoodTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const string SaveFile = "test.json";

        private FoodService _food;
        private HealthService _health;
        private RenderTexture _screen;
        private string _folder;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "NebulaFoodTests");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            SaveService.Folder = _folder;

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            Time.captureDeltaTime = .05f;
            yield return null;
            yield return null;

            _food = FoodService.Instance;
            _health = PlayerCombatService.Instance.Health;
            RoamService.Instance.IsPaused = true;
            GameHandler.Inventory.Set(Enumerable.Empty<System.Collections.Generic.KeyValuePair<Material, int>>());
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

        [UnityTest]
        public IEnumerator HungerComesSlowly()
        {
            var before = _food.Current;
            yield return Wait(9);
            Assert.AreEqual(before - 1, _food.Current, .1f);
        }

        [Test]
        public void EatsTheBestFoodThatIsNotWasted()
        {
            Assert.IsFalse(_food.Eat());
            GameHandler.Inventory.Add(Material.Stew, 1);
            GameHandler.Inventory.Add(Material.Soup, 1);
            GameHandler.Inventory.Add(Material.Vegetable, 1);
            GameHandler.Inventory.Add(Material.AlienMeat, 1);
            Assert.IsFalse(_food.Eat(), "It was full");

            SetFood(55);
            Assert.IsTrue(_food.Eat());
            Assert.AreEqual(95, _food.Current, .1f);
            Assert.AreEqual(0, GameHandler.Inventory.GetAmount(Material.Soup));

            // The smallest one, when all of them are too much
            SetFood(94);
            Assert.IsTrue(_food.Eat());
            Assert.AreEqual(FoodService.Max, _food.Current);
            Assert.AreEqual(0, GameHandler.Inventory.GetAmount(Material.Vegetable));

            // The stew also heals, and the raw meat isn't food
            _health.Restore(.5f);
            SetFood(10);
            Assert.IsTrue(_food.Eat());
            Assert.AreEqual(70, _food.Current, .1f);
            Assert.AreEqual(80, _health.Current, .1f);
            Assert.IsFalse(_food.Eat());
            Assert.AreEqual(1, GameHandler.Inventory.GetAmount(Material.AlienMeat));
        }

        [UnityTest]
        public IEnumerator HungerStopsTheHealingButNeverKills()
        {
            var player = _food.GetComponent<PlayerHandler>();
            _health.Restore(.5f);
            SetFood(0);
            yield return Wait(12);
            Assert.AreEqual(50, _health.Current, .1f);
            Assert.Less(player.SpeedPart, 1);

            SetFood(50);
            Assert.AreEqual(1, player.SpeedPart);
            yield return Wait(4);
            var normal = _health.Current - 50;
            Assert.Greater(normal, 5);

            SetFood(100);
            _health.Restore(.5f);
            yield return Wait(4);
            Assert.AreEqual(normal * 2, _health.Current - 50, 1);
        }

        [UnityTest]
        public IEnumerator NewBodyIsNotHungry()
        {
            SetFood(0);
            _health.DamageTaken = 1;
            _health.Hit(new Damage(9999, DamageType.Melee, TeamEnum.Enemy, _health.Center, Vector3.forward));
            Assert.IsTrue(_health.IsDead);
            yield return Wait(PlayerCombatService.RespawnTime + 1);
            Assert.IsFalse(_health.IsDead);
            Assert.IsFalse(_food.IsHungry);
        }

        [UnityTest]
        public IEnumerator GardenAndKitchenMakeTheStew()
        {
            var ship = ShipService.Instance;
            var garden = Build("Garden", ship.Center + new Vector3(-2, 0, -4));
            Build("Item Tube", ship.Center + new Vector3(-1, 0, -4));
            var kitchen = Build("Kitchen", ship.Center + new Vector3(0, 0, -4));
            Assert.AreEqual("OnlyOnDeck", ship.GetReasonToNotBuild(garden.Type, ship.Center + Vector3.forward * 12));
            yield return null;

            // By hand, without any pipe of water
            var before = _food.GetMinutesOnBoard();
            GameHandler.Inventory.Add(Material.Ice, 5);
            Assert.Greater(garden.MoveFromInventory(Material.Ice, 5), 0);
            kitchen.SetRecipe(1);
            kitchen.SetStored(Material.AlienMeat, 1);

            for (var time = 0f; time < 120 && kitchen.GetStored(Material.Stew) == 0; time += Time.captureDeltaTime)
            {
                garden.Buffer = garden.Type.MaxBuffer;
                kitchen.Buffer = kitchen.Type.MaxBuffer;
                yield return null;
            }

            Assert.AreEqual(1, kitchen.GetStored(Material.Stew));
            SetFood(FoodService.Max);
            Assert.Greater(_food.GetMinutesOnBoard(), before);
        }

        [UnityTest]
        public IEnumerator MessagesFit([Values] Language language)
        {
            Locale.LoadLocate(language);
            var place = Object.FindFirstObjectByType<ToastPlace>().transform;
            foreach (var key in new[] { "HungryEat", "HungryNoFood", "NoFood", "Full" })
            {
                Toast.ShowToast(ToastType.Info, Locale.Translate["Food"]["Title"], Locale.Translate["Food"][key]);
                yield return null;
                yield return null;
                foreach (var text in place.GetChild(place.childCount - 1).GetComponentsInChildren<Text>())
                    Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 1, text.text);
            }
            Locale.LoadLocate(Language.BR);
        }

        [UnityTest]
        public IEnumerator SavedGameKeepsTheHunger()
        {
            SetFood(42);
            Assert.IsTrue(SaveService.Instance.SaveGame(SaveFile));
            SetFood(90);
            Assert.IsTrue(SaveService.Instance.LoadGame(SaveFile));
            while (SaveService.Instance.IsLoading) yield return null;
            Assert.AreEqual(42, _food.Current, .5f);
        }

        /// <summary>
        /// The garden and the kitchen working on the deck, and the screens that show the food
        /// </summary>
        [UnityTest]
        public IEnumerator DrawTheFood()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS"))) Assert.Ignore("There is no folder for the pictures");

            _screen = new RenderTexture(1920, 1080, 24);
            foreach (var camera in Camera.allCameras) camera.targetTexture = _screen;
            foreach (var material in new[] { Material.Vegetable, Material.Soup, Material.Stew, Material.AlienMeat, Material.Ice })
                GameHandler.Inventory.Add(material, 6);

            var center = ShipService.Instance.Center;
            var machines = new[]
            {
                Build("Garden", center + new Vector3(-3, 0, 2)), Build("Garden", center + new Vector3(-1, 0, 2)), Build("Kitchen", center + new Vector3(1, 0, 2))
            };
            WorldService.Instance.MovePlayer(center + new Vector3(-1, .3f, 0));
            yield return null;
            foreach (var machine in machines)
            {
                machine.Buffer = machine.Type.MaxBuffer;
                foreach (var input in machine.Recipe.Inputs) machine.SetStored(input.Material, 3);
            }
            SetFood(60);
            yield return Wait(3);
            Save("1 deck");

            SetFood(26);
            _food.Spend(2);
            yield return Wait(.5f);
            Save("2 hungry");

            var kitchen = Object.FindFirstObjectByType<MachineScreenService>();
            kitchen.Open(machines[2]);
            yield return Wait(.2f);
            Save("3 kitchen");
            kitchen.SendMessage("CloseScreen");

            var ship = Object.FindFirstObjectByType<ShipScreen>();
            ship.Open();
            yield return Wait(.2f);
            Save("4 ship");
            ship.Close();
        }

        private void SetFood(float value) => _food.Load($"{{\"Current\":{value}}}");

        private static MachineService Build(string title, Vector3 position)
        {
            MachineModel type = GameHandler.Items.SelectMany(x => x.Value).Single(x => x.Title == title);
            var map = SceneManager.GetActiveScene().GetRootGameObjects().Single(x => x.name == "Map").transform;
            return Object.Instantiate(type.Prefab, position, Quaternion.identity, map).GetComponent<MachineService>();
        }

        private static IEnumerator Wait(float seconds)
        {
            for (var time = 0f; time < seconds; time += Time.captureDeltaTime) yield return null;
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
            File.WriteAllBytes(Path.Combine(folder, $"food {name}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
