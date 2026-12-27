using System.Collections;
using System.Linq;
using Assets.Data;
using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Material = Assets.Data.Enum.Material;

namespace Assets.Tests
{
    /// <summary>
    /// Builds small factories away from the ones of the prototype scene
    /// </summary>
    public class MachineTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const float GameSpeed = 10f;

        private GameObject _viewHandler;
        private GameObject _gameHandler;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            _viewHandler = GameObject.Find(ViewHandler.NAME);
            _gameHandler = GameObject.Find("GAME HANDLER");
            Time.timeScale = GameSpeed;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;

            // They survive the scene, so the next test would have two of each
            Object.Destroy(_viewHandler);
            Object.Destroy(_gameHandler);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryItemIsComplete()
        {
            yield return null;

            Assert.Greater(GameHandler.Items.Sum(x => x.Value.Count), 35);
            foreach (var item in GameHandler.Items.SelectMany(x => x.Value))
            {
                Assert.IsNotNull(item.Icon, item.Title);
                CollectionAssert.IsNotEmpty(item.ResourcesToBuild, item.Title);
                Assert.LessOrEqual(item.ResourcesToBuild.Count, 4, $"{item.Title} doesn't fit on the build screen");
                Assert.IsNotEmpty(Locale.Translate["Item"][item.Title] ?? "", item.Title);
                Assert.IsNotEmpty(Locale.Translate["ItemDescription"][item.Title] ?? "", item.Title);

                foreach (var recipe in item.GetRecipes())
                {
                    Assert.LessOrEqual(recipe.Inputs.Count, 4, item.Title);
                    Assert.LessOrEqual(recipe.Outputs.Count, 4, item.Title);
                }
            }
        }

        /// <summary>
        /// Each material can be found on the map, or made from others that can
        /// </summary>
        [UnityTest]
        public IEnumerator EveryItemCanBeBuilt()
        {
            yield return null;

            var found = new[]
            {
                Material.Energy, Material.Stone, Material.Ice, Material.Wood, Material.Coal, Material.Copper, Material.Iron,
                Material.Gold, Material.Diamond, Material.Titanium, Material.Uranium, Material.Sulfur, Material.NebulaCrystal,
                Material.Scrap, Material.Biomass, Material.EletronicParts, Material.Steel, Material.Cable, Material.Pipe,
                Material.AlienMeat
            }.ToHashSet();
            var items = GameHandler.Items.SelectMany(x => x.Value).ToList();

            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var recipe in items
                    .Where(x => x.Category != CategoryItemEnum.Storage && x.ResourcesToBuild.All(y => found.Contains(y.Material)))
                    .SelectMany(x => x.GetRecipes())
                    .Where(x => x.Inputs.All(y => found.Contains(y.Material))))
                    changed |= recipe.Outputs.Count(x => found.Add(x.Material)) > 0;
            }

            foreach (var item in items)
                foreach (var material in item.ResourcesToBuild.Concat(item.Inputs).Concat(item.GetRecipes().SelectMany(x => x.Inputs)))
                    Assert.IsTrue(found.Contains(material.Material), $"{item.Title} needs {material.Material}, that can't be made");
        }

        [UnityTest]
        public IEnumerator DrillFeedsTheCrusherByTheTubes()
        {
            var drill = Build("Mining Drill", 0, 20);
            BuildLine("Item Tube", 1, 3, 20);
            var crusher = Build("Crusher", 4, 20);
            GiveEnergy(drill, crusher);
            yield return null;

            // It starts with the ore of the closest deposit
            drill.SetRecipe(drill.Type.GetRecipes().ToList().FindIndex(x => x.Outputs[0].Material == Material.Stone));

            yield return WaitUntil(() => crusher.GetStored(Material.Sand) > 0, 60);

            Assert.Greater(crusher.GetStored(Material.Sand), 0);
        }

        [UnityTest]
        public IEnumerator WaterBecomesEnergy()
        {
            var extractor = Build("Water Extractor", 0, 20);
            Build("Gas Pipe", 1, 20);
            var electrolyte = Build("Electrolyte", 2, 20);
            Build("Gas Pipe", 3, 20);
            var generator = Build("Hydrogen Generator", 4, 20);
            GiveEnergy(extractor, electrolyte);

            yield return WaitUntil(() => generator.Buffer > 0, 90);

            Assert.Greater(generator.Buffer, 0);
        }

        [UnityTest]
        public IEnumerator BatteryKeepsTheEnergyForLater()
        {
            var generator = Build("Coal Generator", 0, 20);
            Build("Wire", 1, 20);
            var battery = Build("Battery", 2, 20);
            Build("Wire", 3, 20);
            var lamp = Build("Floodlight", 4, 20);
            generator.Amount = 1;

            yield return WaitUntil(() => battery.Buffer > 100, 30);
            Assert.Greater(battery.Buffer, 100);

            Object.Destroy(generator.gameObject);
            lamp.Buffer = 0;
            yield return new WaitForSeconds(3);
            Assert.Greater(lamp.Buffer, 0);
            Assert.IsTrue(lamp.GetComponentInChildren<Light>().enabled);
        }

        [UnityTest]
        public IEnumerator WarehouseStoresAndGives()
        {
            var warehouse = Build("Warehouse", 0, 20);
            BuildLine("Item Tube", 1, 2, 20);
            var generator = Build("Coal Generator", 3, 20);
            var before = GameHandler.Inventory.GetAmount(Material.Coal);
            Assert.AreEqual(5, warehouse.MoveFromInventory(Material.Coal, 5));
            Assert.AreEqual(before - 5, GameHandler.Inventory.GetAmount(Material.Coal));

            yield return WaitUntil(() => generator.Buffer > 0, 10);

            Assert.Greater(generator.Buffer, 0);
            Assert.Less(warehouse.GetStored(Material.Coal), 5);
        }

        [UnityTest]
        public IEnumerator TanksOnlyKeepTheirGas()
        {
            var tank = Build("Water Tank", 0, 20);
            yield return null;

            Assert.AreEqual(1000, tank.GetCapacity(Material.Water));
            Assert.AreEqual(0, tank.GetCapacity(Material.Hydrogen));
            Assert.AreEqual(0, tank.GetCapacity(Material.Coal));
        }

        [UnityTest]
        public IEnumerator MachineStopsWithoutInputs()
        {
            var furnace = Build("Furnace", 0, 20);
            GiveEnergy(furnace);
            yield return new WaitForSeconds(20);

            Assert.IsFalse(furnace.IsWorking);
            Assert.AreEqual(furnace.Type.MaxBuffer, furnace.Buffer);
            Assert.AreEqual(0, furnace.GetStored(Material.Steel));
        }

        [UnityTest]
        public IEnumerator ChangingTheRecipeGivesBackTheMaterials()
        {
            var furnace = Build("Furnace", 0, 20);
            yield return null;
            var iron = GameHandler.Inventory.GetAmount(Material.Iron);
            Assert.AreEqual(4, furnace.MoveFromInventory(Material.Iron, 4));

            furnace.SetRecipe(furnace.RecipeIndex - 1);

            Assert.AreEqual(furnace.Type.GetRecipes().Count - 1, furnace.RecipeIndex);
            Assert.AreEqual(iron, GameHandler.Inventory.GetAmount(Material.Iron));
        }

        [UnityTest]
        public IEnumerator DismantleGivesBackTheCost()
        {
            var warehouse = Build("Warehouse", 0, 20);
            var iron = GameHandler.Inventory.GetAmount(Material.Iron);
            warehouse.SetStored(Material.Gold, 7);

            warehouse.Dismantle();
            yield return null;

            Assert.IsTrue(warehouse == null);
            Assert.IsNull(MachineGrid.Get(new Vector2Int(0, 20)));
            Assert.AreEqual(iron + 8, GameHandler.Inventory.GetAmount(Material.Iron));
            Assert.AreEqual(7, GameHandler.Inventory.GetAmount(Material.Gold));
        }

        [UnityTest]
        public IEnumerator SavedMachineKeepsItsState()
        {
            var furnace = Build("Furnace", 0, 20);
            var other = Build("Furnace", 2, 20);
            yield return null;
            furnace.SetRecipe(2);
            furnace.SetStored(Material.Sand, 6);
            furnace.Health.Hit(new Damage(50, DamageType.Melee, TeamEnum.Enemy, Vector3.zero, Vector3.up));

            other.Load(furnace.Save());

            Assert.AreEqual(2, other.RecipeIndex);
            Assert.AreEqual(6, other.GetStored(Material.Sand));
            Assert.AreEqual(furnace.Health.Current, other.Health.Current, .1f);
        }

        [UnityTest]
        public IEnumerator DrillIsFasterOnADeposit()
        {
            var node = WorldService.Instance.Map.AddResource(-77, Material.Gold, new Vector3(1, -.5f, 21), 10).Node;
            var drill = Build("Mining Drill", 0, 20);
            GiveEnergy(drill);
            yield return null;
            var before = node.Amount;
            Assert.AreEqual(Material.Gold, drill.Recipe.Outputs[0].Material);

            yield return WaitUntil(() => drill.GetStored(Material.Gold) > 0, 12);

            Assert.Greater(drill.GetStored(Material.Gold), 0);
            Assert.Less(node.Amount, before);
        }

        [UnityTest]
        public IEnumerator EveryMachineOpensItsScreen()
        {
            Time.timeScale = 1;
            var screen = _viewHandler.GetComponentInChildren<MachineScreenService>();
            var x = 0;
            foreach (var item in GameHandler.Items.SelectMany(y => y.Value))
            {
                var machine = Build(item.Title, x++, 20);
                yield return null;

                screen.Open(machine);
                yield return null;
                yield return null;

                foreach (var text in screen.GetComponentsInChildren<Text>().Where(y => !string.IsNullOrEmpty(y.text)))
                    Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 1, $"{item.Title}: {text.text}");

                screen.SendMessage("CloseScreen");
            }
        }

        [UnityTest]
        public IEnumerator TurretsDestroyTheEnemy([Values("Gun Turret", "Laser Turret", "Tesla Coil", "Flame Turret", "Rocket Turret")] string title)
        {
            var turret = Build(title, 0, 20);
            GiveEnergy(turret);
            foreach (var input in turret.Type.Inputs)
                turret.SetStored(input.Material, 20);
            var enemy = CreateEnemy(new Vector3(3, -.5f, 21), 60);

            yield return WaitUntil(() => enemy.IsDead, 30);

            Assert.IsTrue(enemy.IsDead);
        }

        [UnityTest]
        public IEnumerator TurretNeedsAmmo()
        {
            var turret = Build("Gun Turret", 0, 20);
            GiveEnergy(turret);
            var enemy = CreateEnemy(new Vector3(3, -.5f, 21), 60);

            yield return new WaitForSeconds(10);

            Assert.AreEqual(60, enemy.Current);
        }

        [UnityTest]
        public IEnumerator LandMineExplodesOnlyWithEnemies()
        {
            var mine = Build("Land Mine", 0, 20);
            yield return new WaitForSeconds(3);
            Assert.IsTrue(mine != null);

            var enemy = CreateEnemy(new Vector3(.2f, -.5f, 20), 60);
            yield return new WaitForSeconds(1);

            Assert.IsTrue(mine == null);
            Assert.IsTrue(enemy.IsDead);
        }

        [UnityTest]
        public IEnumerator RepairStationHealsTheBase()
        {
            var station = Build("Repair Station", 0, 20);
            var wall = Build("Steel Wall", 2, 20);
            GiveEnergy(station);
            yield return null;
            wall.Health.Hit(new Damage(30, DamageType.Melee, TeamEnum.Enemy, Vector3.zero, Vector3.up));

            yield return WaitUntil(() => wall.Health.Current >= wall.Health.Max, 20);

            Assert.AreEqual(wall.Health.Max, wall.Health.Current);
        }

        [UnityTest]
        public IEnumerator DestroyedReactorHurtsWhatIsAround()
        {
            var reactor = Build("Nuclear Reactor", 0, 20);
            var wall = Build("Steel Wall", 2, 20);
            yield return null;

            reactor.Health.Hit(new Damage(9999, DamageType.Melee, TeamEnum.Enemy, Vector3.zero, Vector3.up));
            yield return null;

            Assert.IsTrue(reactor == null);
            Assert.Less(wall.Health.Current, wall.Health.Max);
        }

        /// <summary>
        /// Draws all items working. Only with NEBULA_SCREENSHOTS, that says the folder
        /// </summary>
        [UnityTest]
        public IEnumerator DrawEverything()
        {
            var folder = System.Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("There is no folder for the pictures");

            Time.timeScale = 1;
            var i = 0;
            foreach (var item in GameHandler.Items.SelectMany(x => x.Value))
            {
                var machine = Build(item.Title, i % 9 * 2 - 8, 20 - i / 9 * 2);
                machine.Buffer = item.MaxBuffer;
                machine.Amount = 5;
                foreach (var input in machine.Recipe.Inputs)
                    machine.SetStored(input.Material, machine.GetCapacity(input.Material));
                i++;
            }
            for (var x = 0; x < 6; x++)
                CreateEnemy(new Vector3(x * 2 - 5, -.5f, 11 - x % 2), 100000);

            // The floor only exists around the player
            WorldService.Instance.MovePlayer(new Vector3(0, -.2f, 14));
            GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerHandler>().enabled = false;
            var camera = Camera.main;
            camera.transform.position += new Vector3(0, -.5f, 16) - new Vector3(0, camera.transform.position.y - 14, camera.transform.position.z - 11);
            camera.transform.LookAt(new Vector3(0, -.5f, 16));
            if (camera.orthographic) camera.orthographicSize = 6.5f;

            var screen = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = screen;
            for (var shot = 0; shot < 3; shot++)
            {
                yield return new WaitForSeconds(3);
                camera.Render();
                RenderTexture.active = screen;
                var image = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
                RenderTexture.active = null;
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"Machines {shot}.png"), image.EncodeToPNG());
                Object.Destroy(image);
            }

            camera.targetTexture = null;
            screen.Release();
        }

        /// <summary>
        /// A small base that fights, from the camera of the player, by day and by night
        /// </summary>
        [UnityTest]
        public IEnumerator DrawBaseUnderAttack()
        {
            var folder = System.Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("There is no folder for the pictures");

            Time.timeScale = 1;
            Random.InitState(7);
            WaveService.Instance.IsPaused = true;

            var player = GameObject.FindGameObjectWithTag("Player");
            WorldService.Instance.MovePlayer(new Vector3(0, -.2f, 13));

            // It also takes the camera to the player
            yield return new WaitForSeconds(2);
            player.GetComponent<PlayerHandler>().enabled = false;

            var defenses = new[]
            {
                Build("Coal Generator", -3, 10), Build("Solar Panel", -1, 10), Build("Hydrogen Tank", 1, 10), Build("Repair Station", 3, 10),
                Build("Gun Turret", -4, 14), Build("Tesla Coil", -2, 14), Build("Laser Turret", 0, 15), Build("Flame Turret", 2, 14), Build("Rocket Turret", 4, 13)
            };
            for (var x = -5; x <= 5; x++)
                Build(x % 2 == 0 ? "Concrete Wall" : "Steel Wall", x, 17);

            var screen = new RenderTexture(1920, 1080, 24);
            foreach (var camera in Camera.allCameras) camera.targetTexture = screen;
            System.IO.Directory.CreateDirectory(folder);

            var enemies = new[] { "Larva", "Crawler", "Leaper", "Spitter", "Bloater", "Wasp", "Brute" };
            foreach (var light in new[] { "day", "night" })
            {
                DayService.Instance.Set(1, light == "day" ? .4f : .95f);
                for (var shot = 0; shot < 3; shot++)
                {
                    for (var i = 0; i < 9; i++)
                        EnemyService.Create(enemies[(i + shot) % enemies.Length], new Vector3(i * 1.4f - 5.6f, 0, 19 + i % 3), 2);
                    foreach (var machine in defenses)
                    {
                        machine.Buffer = machine.Type.MaxBuffer;
                        foreach (var input in machine.Recipe.Inputs)
                            machine.SetStored(input.Material, machine.GetCapacity(input.Material));
                    }

                    yield return new WaitForSeconds(1.6f);
                    foreach (var camera in Camera.allCameras.OrderBy(x => x.depth)) camera.Render();
                    RenderTexture.active = screen;
                    var image = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"Base {light} {shot}.png"), image.EncodeToPNG());
                    Object.Destroy(image);
                }
            }

            foreach (var camera in Camera.allCameras) camera.targetTexture = null;
            screen.Release();
        }

        private static MachineService Build(string title, int x, int z)
        {
            var type = GameHandler.Items.SelectMany(y => y.Value).Single(y => y.Title == title);
            var map = SceneManager.GetActiveScene().GetRootGameObjects().Single(y => y.name == "Map").transform;
            return Object.Instantiate(type.Prefab, new Vector3(x, -.5f, z), Quaternion.identity, map).GetComponent<MachineService>();
        }

        private static void BuildLine(string title, int from, int to, int z)
        {
            for (var x = from; x <= to; x++)
                Build(title, x, z);
        }

        private static void GiveEnergy(params MachineService[] machines)
        {
            foreach (var machine in machines)
                machine.Buffer = machine.Type.MaxBuffer;
        }

        private static HealthService CreateEnemy(Vector3 position, float health)
        {
            var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.transform.position = position + Vector3.up * .4f;
            enemy.transform.localScale = Vector3.one * .6f;
            var service = HealthService.Add(enemy, health, TeamEnum.Enemy);
            service.CenterHeight = 0;
            return service;
        }

        /// <summary>
        /// Wait for the seconds of the game, or less when it already happened
        /// </summary>
        private static IEnumerator WaitUntil(System.Func<bool> isDone, float seconds)
        {
            for (var end = Time.time + seconds; Time.time < end && !isDone();)
                yield return null;
        }
    }
}
