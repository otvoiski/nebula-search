using System.Collections;
using System.Linq;
using System.Reflection;
using Assets.Data;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.Util;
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
    /// Plays the prototype scene: 1 generator with 2 coals and 4 electrolytes connected by wires
    /// </summary>
    public class PrototypeSceneTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const float GameSpeed = 10f;

        private static readonly Vector3 GeneratorPosition = new Vector3(1, -.5f, 0);
        private static readonly Vector3 FirstWirePosition = new Vector3(2, -.5f, 0);
        private static readonly Vector3 EmptyPosition = new Vector3(3, -.5f, 5);

        private GameObject _viewHandler;
        private GameObject _gameHandler;
        private Transform _buildScreen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            _viewHandler = GameObject.Find(ViewHandler.NAME);
            _gameHandler = GameObject.Find("GAME HANDLER");
            _buildScreen = _viewHandler.transform.Find("BuildScreen");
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
        public IEnumerator EnergyReachesAllMachines()
        {
            var machines = GetItems(CategoryItemEnum.Machine);
            Assert.AreEqual(4, machines.Length);

            Time.timeScale = GameSpeed;
            for (var second = 0; second < 60 && machines.Any(x => x.Buffer == 0); second++)
                yield return new WaitForSeconds(1);

            foreach (var machine in machines)
                Assert.Greater(machine.Buffer, 0, $"No energy at {machine.transform.position}");
        }

        [UnityTest]
        public IEnumerator WiresTurnGreenWithEnergy()
        {
            var lights = GetItems(CategoryItemEnum.Wire)
                .SelectMany(x => x.GetComponentsInChildren<StatusLightService>(true))
                .ToArray();
            CollectionAssert.IsNotEmpty(lights);
            Assert.IsFalse(lights.Any(x => x.IsOn));

            Time.timeScale = GameSpeed;
            yield return new WaitForSeconds(5);

            Assert.IsTrue(lights.All(x => x.IsOn));
        }

        [UnityTest]
        public IEnumerator GeneratorLightNeedsCoal()
        {
            var generator = GetItemAt(GeneratorPosition);
            var lights = generator.GetComponentInChildren<StatusLightService>();

            Time.timeScale = GameSpeed;
            yield return new WaitForSeconds(5);
            Assert.IsTrue(lights.IsOn);

            generator.Amount = 0;
            generator.ProcessTime = 0;
            generator.Buffer = 0;
            yield return new WaitForSeconds(5);
            Assert.IsFalse(lights.IsOn);
        }

        [UnityTest]
        public IEnumerator WiresReachOnlyTheirNeighbors()
        {
            yield return new WaitForSeconds(1);

            // Generator on the west, wires on the east and on the south
            CollectionAssert.AreEquivalent(new[] { "West", "East", "South" }, GetArms(FirstWirePosition));
            CollectionAssert.AreEquivalent(new[] { "West", "East" }, GetArms(new Vector3(4, -.5f, 0)));
            // Electrolyte on the south
            CollectionAssert.AreEquivalent(new[] { "North", "South" }, GetArms(new Vector3(2, -.5f, -2)));

            Object.Destroy(GetItemAt(GeneratorPosition).gameObject);
            yield return new WaitForSeconds(1);

            CollectionAssert.AreEquivalent(new[] { "East", "South" }, GetArms(FirstWirePosition));
        }

        [UnityTest]
        public IEnumerator AllItemsHaveModels()
        {
            yield return null;

            foreach (var item in GameHandler.Items.SelectMany(x => x.Value))
            {
                Assert.IsNotNull(item.Prefab, $"{item.Title} has no prefab");
                foreach (var mesh in item.Prefab.GetComponentsInChildren<MeshFilter>(true))
                    Assert.IsNotNull(mesh.sharedMesh, $"{item.Title}/{mesh.name} has no mesh");
            }

            var player = GameObject.FindGameObjectWithTag("Player");
            Assert.IsNotNull(player.GetComponentInChildren<MeshFilter>().sharedMesh);
        }

        [UnityTest]
        public IEnumerator EnergyNeedsTheWires()
        {
            Object.Destroy(GetItemAt(FirstWirePosition).gameObject);

            Time.timeScale = GameSpeed;
            yield return new WaitForSeconds(10);

            Assert.Greater(GetItemAt(GeneratorPosition).Buffer, 0);
            foreach (var machine in GetItems(CategoryItemEnum.Machine))
                Assert.AreEqual(0, machine.Buffer);
        }

        [UnityTest]
        public IEnumerator GeneratorBurnsOneCoalAtATime()
        {
            var generator = GetItemAt(GeneratorPosition);
            Assert.AreEqual(2, generator.Amount);

            Time.timeScale = GameSpeed;
            yield return new WaitForSeconds(5);
            Assert.AreEqual(1, generator.Amount);

            yield return new WaitForSeconds(generator.Type.MaxProcessTime);
            Assert.AreEqual(0, generator.Amount);
        }

        [UnityTest]
        public IEnumerator GeneratorWithoutCoalMakesNoEnergy()
        {
            var generator = GetItemAt(GeneratorPosition);
            generator.Amount = 0;

            Time.timeScale = GameSpeed;
            yield return new WaitForSeconds(5);

            Assert.AreEqual(0, generator.Buffer);
        }

        [UnityTest]
        public IEnumerator FuelButtonMovesCoalToTheGenerator()
        {
            var generator = GetItemAt(GeneratorPosition);
            var coal = GameHandler.Inventory.GetAmount(Material.Coal);

            // The screen finds the machine under the mouse, that a test doesn't control
            var screen = _viewHandler.GetComponentInChildren<MachineScreenService>();
            typeof(MachineScreenService)
                .GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(screen, generator);
            yield return null;

            var before = generator.Amount;
            screen.transform.Find("Panel/Fuel").GetComponent<Button>().onClick.Invoke();

            Assert.AreEqual(before + 1, generator.Amount);
            Assert.AreEqual(coal - 1, GameHandler.Inventory.GetAmount(Material.Coal));
        }

        [UnityTest]
        public IEnumerator InventoryShowsTheMaterials()
        {
            var view = _viewHandler.GetComponent<ViewHandler>();
            view.ToggleInventory();
            yield return null;

            var texts = view.InventoryScreenService.GetComponentsInChildren<Text>().Select(x => x.text).ToList();
            foreach (var item in GameHandler.Inventory.Items)
            {
                CollectionAssert.Contains(texts, PixelUi.GetName(item.Key));
                CollectionAssert.Contains(texts, $"{item.Value}");
            }

            view.ToggleInventory();
            Assert.IsFalse(view.InventoryScreenService.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator BuildMenuHasOneIconForEachCategory()
        {
            _buildScreen.SendMessage("ToggleBuildScreen");
            yield return null;

            var icons = _buildScreen.Find("Window/Menu").GetComponentsInChildren<Button>()
                .Select(x => x.transform.Find("Image").GetComponent<Image>().sprite)
                .ToList();

            Assert.AreEqual(GameHandler.Items.Count + 1, icons.Count);
            CollectionAssert.AllItemsAreNotNull(icons);
            CollectionAssert.AllItemsAreUnique(icons.Select(x => x.name));
        }

        [UnityTest]
        public IEnumerator BuildScreenShowsTheWholeCost()
        {
            yield return OpenInfo("Coal Generator");

            var resources = _buildScreen.Find("Window/Info/Resources").Cast<Transform>();

            CollectionAssert.AreEquivalent(
                new[] { "Copper 15/3", "Cable 30/3", "EletronicParts 10/2" },
                resources.Select(x => $"{x.name} {x.Find("Amount").GetComponent<Text>().text}"));
        }

        [UnityTest]
        public IEnumerator BuildingSpendsTheResources()
        {
            var cables = GameHandler.Inventory.GetAmount(Material.Cable);

            yield return ChooseItem("Wire");
            ConstructAt(EmptyPosition);

            var wire = GetItemAt(EmptyPosition);
            Assert.IsNotNull(wire);
            Assert.IsTrue(wire.enabled);
            Assert.AreEqual(GetItemAt(GeneratorPosition).transform.parent, wire.transform.parent);
            Assert.AreEqual(cables - 1, GameHandler.Inventory.GetAmount(Material.Cable));
        }

        [UnityTest]
        public IEnumerator CannotBuildOverAnotherItem()
        {
            var cables = GameHandler.Inventory.GetAmount(Material.Cable);
            var items = GetItems(CategoryItemEnum.Wire).Length;

            yield return ChooseItem("Wire");
            ConstructAt(GeneratorPosition);

            Assert.AreEqual(items, GetItems(CategoryItemEnum.Wire).Length);
            Assert.AreEqual(cables, GameHandler.Inventory.GetAmount(Material.Cable));
        }

        [UnityTest]
        public IEnumerator CannotBuildWithoutResources()
        {
            GameHandler.Inventory.TryConsume(new[]
            {
                new MachineModel.ResourcesToBuildObject
                {
                    Material = Material.Cable,
                    Amount = GameHandler.Inventory.GetAmount(Material.Cable)
                }
            });

            yield return ChooseItem("Wire");
            ConstructAt(EmptyPosition);

            Assert.IsNull(GetItemAt(EmptyPosition));
        }

        [UnityTest]
        public IEnumerator BuildScreenOpensWithAllItems()
        {
            _buildScreen.SendMessage("ToggleBuildScreen");
            yield return null;

            Assert.AreEqual(
                GameHandler.Items.Sum(x => x.Value.Count),
                _buildScreen.Find("Window/List").GetComponentsInChildren<Button>().Length);
        }

        [UnityTest]
        public IEnumerator BuildButtonIsOnlyEnabledWithResources()
        {
            yield return OpenInfo("Coal Generator");
            var button = _buildScreen.Find("Window/Info/BuildButton").GetComponent<Button>();
            Assert.IsTrue(button.interactable);

            GameHandler.Inventory.TryConsume(new[]
            {
                new MachineModel.ResourcesToBuildObject { Material = Material.Copper, Amount = 13 }
            });
            _buildScreen.SendMessage("CloseBuildScreen");
            yield return OpenInfo("Coal Generator");
            Assert.IsFalse(button.interactable);
        }

        [UnityTest]
        public IEnumerator KeepsBuildingUntilEscape()
        {
            yield return ChooseItem("Wire");
            ConstructAt(EmptyPosition);
            yield return null;
            ConstructAt(EmptyPosition + Vector3.right);
            yield return null;

            Assert.IsNotNull(GetItemAt(EmptyPosition));
            Assert.IsNotNull(GetItemAt(EmptyPosition + Vector3.right));

            _buildScreen.SendMessage("EscapeBuildScreen");
            yield return null;
            Assert.IsNull(_gameHandler.GetComponentInChildren<MachineService>());
            Assert.IsTrue(_buildScreen.Find("Window").gameObject.activeSelf);

            _buildScreen.SendMessage("EscapeBuildScreen");
            Assert.IsFalse(ViewHandler.IsOpen);
        }

        [UnityTest]
        public IEnumerator HudFollowsTheInventory()
        {
            // The amounts are created again on each change
            string GetCables() => _viewHandler.transform.Find("MainScreen/HUD/Bar/Materials/Cable/Amount").GetComponent<Text>().text;
            Assert.AreEqual("30", GetCables());

            yield return ChooseItem("Wire");
            ConstructAt(EmptyPosition);

            Assert.AreEqual("29", GetCables());
        }

        [Test]
        public void InterfaceScalesByWholeNumbers()
        {
            Assert.AreEqual(1, PixelCanvasService.GetScale(new Vector2(1280, 720)));
            Assert.AreEqual(1, PixelCanvasService.GetScale(new Vector2(1137, 533)));
            Assert.AreEqual(2, PixelCanvasService.GetScale(new Vector2(1920, 1080)));
            Assert.AreEqual(.5f, PixelCanvasService.GetScale(new Vector2(360, 640)));
        }

        [Test]
        public void EveryMaterialHasIconAndName()
        {
            foreach (Material material in System.Enum.GetValues(typeof(Material)))
            {
                Assert.IsNotNull(PixelUi.GetIcon(material), $"{material}");
                Assert.IsNotEmpty(PixelUi.GetName(material), $"{material}");
            }
        }

        [UnityTest]
        public IEnumerator CameraShowsPixelArt()
        {
            yield return null;

            var pixelArt = Camera.main.GetComponent<PixelArtService>();
            Assert.IsTrue(pixelArt.isActiveAndEnabled);
            Assert.IsTrue(pixelArt.Material.shader.isSupported);

            Assert.AreEqual(4, PixelArtService.GetPixelSize(1080, 270));
            Assert.AreEqual(3, PixelArtService.GetPixelSize(720, 270));
            Assert.AreEqual(1, PixelArtService.GetPixelSize(100, 270));

            Assert.AreEqual(new Vector2Int(480, 270), PixelArtService.GetImageSize(1920, 1080, 4));
            Assert.AreEqual(new Vector2Int(569, 267), PixelArtService.GetImageSize(1137, 533, 2));
        }

        [UnityTest]
        public IEnumerator WorldIsDrawnWithOnePixelForEachBigPixel()
        {
            var camera = Camera.main;
            var screen = new RenderTexture(1137, 533, 24);
            camera.targetTexture = screen;
            yield return null;
            camera.Render();

            // The player stays on the same place of the screen, or the mouse would miss
            var image = camera.GetComponent<PixelArtService>().Image;
            var world = camera.transform.Find("World Camera").GetComponent<Camera>();
            var player = GameObject.FindGameObjectWithTag("Player").transform.position + new Vector3(2, 0, 1);
            var onScreen = camera.WorldToViewportPoint(player) - new Vector3(.5f, .5f);
            var onImage = world.WorldToViewportPoint(player) - new Vector3(.5f, .5f);

            Assert.AreEqual(new Vector2Int(569, 267), new Vector2Int(image.width, image.height));
            Assert.AreEqual(onScreen.x * 1137, onImage.x * 569 * 2, .1f);
            Assert.AreEqual(onScreen.y * 533, onImage.y * 267 * 2, .1f);

            RenderTexture.active = screen;
            var copy = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
            RenderTexture.active = null;
            Assert.Greater(copy.GetPixels32().Distinct().Count(), 20, "The world isn't on the screen");

            camera.targetTexture = null;
            Object.Destroy(copy);
            screen.Release();
        }

        /// <summary>
        /// Open the build screen and select the item on the list
        /// </summary>
        private IEnumerator OpenInfo(string title)
        {
            _buildScreen.SendMessage("ToggleBuildScreen");
            yield return null;

            _buildScreen.Find("Window/Menu").GetComponentsInChildren<Button>().First().onClick.Invoke();
            yield return null;

            _buildScreen.Find("Window/List").GetComponentsInChildren<Button>()
                .Single(x => x.name == title)
                .onClick.Invoke();
            yield return null;
        }

        /// <summary>
        /// Press the build button, then the item follows the mouse
        /// </summary>
        private IEnumerator ChooseItem(string title)
        {
            yield return OpenInfo(title);

            _buildScreen.Find("Window/Info/BuildButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }

        /// <summary>
        /// Construct on the same frame, before the item goes back to the mouse
        /// </summary>
        private void ConstructAt(Vector3 position)
        {
            _gameHandler.GetComponentInChildren<MachineService>().transform.position = position;
            _buildScreen.SendMessage("ClickToConstruct");
        }

        /// <summary>
        /// Items of the map, without the preview of the build screen
        /// </summary>
        private static MachineService[] GetItems(CategoryItemEnum category)
        {
            return GetMap().GetComponentsInChildren<MachineService>()
                .Where(x => x.Type.Category == category)
                .ToArray();
        }

        private static MachineService GetItemAt(Vector3 position)
        {
            return GetMap().GetComponentsInChildren<MachineService>()
                .SingleOrDefault(x => Vector3.Distance(x.transform.position, position) < .1f);
        }

        /// <summary>
        /// Names of the visible arms of the wire
        /// </summary>
        private static string[] GetArms(Vector3 position)
        {
            return GetItemAt(position).transform.Cast<Transform>()
                .Where(x => x.gameObject.activeSelf && x.name != "Node" && x.name != "Light")
                .Select(x => x.name)
                .ToArray();
        }

        // There is another Map inside of the interface
        private static Transform GetMap()
        {
            return SceneManager.GetActiveScene().GetRootGameObjects().Single(x => x.name == "Map").transform;
        }
    }
}
