using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Assets.Data;
using Assets.Data.Enum;
using Assets.Data.Service;
using Assets.Data.Util.Toast;
using Assets.Data.World;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Assets.Tests
{
    /// <summary>
    /// Opens each screen on windows of different proportions and checks that nothing is cut.
    /// Set NEBULA_SCREENSHOTS with a folder to also save what was drawn.
    /// </summary>
    public class ScreenFitTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const float Tolerance = 1f;

        private GameObject _viewHandler;
        private GameObject _gameHandler;
        private RenderTexture _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            _viewHandler = GameObject.Find(ViewHandler.NAME);
            _gameHandler = GameObject.Find("GAME HANDLER");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var camera in Camera.allCameras)
                camera.targetTexture = null;
            if (_screen != null) _screen.Release();

            // They survive the scene, so the next test would have two of each
            Object.Destroy(_viewHandler);
            Object.Destroy(_gameHandler);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryScreenFits(
            [Values("1280x720", "1137x533", "1920x1080", "2560x1080", "1024x768", "1280x1024", "720x1280")] string size)
        {
            var sides = size.Split('x').Select(int.Parse).ToArray();
            _screen = new RenderTexture(sides[0], sides[1], 24);
            foreach (var camera in Camera.allCameras)
                camera.targetTexture = _screen;

            var view = _viewHandler.GetComponent<ViewHandler>();
            var build = _viewHandler.transform.Find("BuildScreen");

            Toast.ShowToast(ToastType.Info, "Toast", "Message");
            yield return Check("HUD", size);

            // The key of the resources and what was collected
            var resource = WorldService.Instance.Map.GetAllObjects().First(x => x.Node?.Material == Data.Enum.Material.NebulaCrystal);
            WorldService.Instance.MovePlayer(resource.Position + Vector3.right);
            GameHandler.Progress.AddXp(ProgressModel.GetXp(12));
            foreach (Data.Enum.Material material in System.Enum.GetValues(typeof(Data.Enum.Material)))
                GameHandler.Inventory.Add(material, 1234);
            yield return null;
            InteractionService.Instance.Collect(resource);
            yield return Check("HUD full", size);

            foreach (var screen in _viewHandler.GetComponentsInChildren<WorldScreen>())
            {
                if (screen is LogScreen log) log.ShowLog(9);
                else screen.Open();
                yield return Check(screen.name, size);
                screen.Close();
            }

            view.MainScreen.MenuScreen.gameObject.SetActive(true);
            yield return Check("Pause", size);
            view.MainScreen.MenuScreen.gameObject.SetActive(false);

            view.ToggleInventory();
            yield return Check("Inventory", size);
            view.ToggleInventory();

            yield return OpenMachine();
            yield return Check("Machine", size);
            _viewHandler.GetComponentInChildren<MachineScreenService>().SendMessage("CloseScreen");

            build.SendMessage("ToggleBuildScreen");
            yield return null;
            build.Find("Window/List").GetComponentsInChildren<Button>().First().onClick.Invoke();
            yield return Check("Build", size);

            build.Find("Window/Info/BuildButton").GetComponent<Button>().onClick.Invoke();
            yield return Check("Build place", size);
        }

        [UnityTest]
        public IEnumerator InventoryFitsAllMaterials([Values("1137x533", "1920x1080")] string size)
        {
            var sides = size.Split('x').Select(int.Parse).ToArray();
            _screen = new RenderTexture(sides[0], sides[1], 24);
            foreach (var camera in Camera.allCameras)
                camera.targetTexture = _screen;

            foreach (Assets.Data.Enum.Material material in System.Enum.GetValues(typeof(Assets.Data.Enum.Material)))
                GameHandler.Inventory.Add(material, 1000);

            _viewHandler.GetComponent<ViewHandler>().ToggleInventory();
            yield return Check("Inventory full", size);
        }

        private IEnumerator OpenMachine()
        {
            // The screen finds the machine under the mouse, that a test doesn't control
            var screen = _viewHandler.GetComponentInChildren<MachineScreenService>();
            var generator = Object.FindObjectsByType<MachineService>(FindObjectsSortMode.None)
                .First(x => x.Type.Category == CategoryItemEnum.Generator);

            typeof(MachineScreenService)
                .GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(screen, generator);
            screen.transform.Find("Panel").gameObject.SetActive(true);
            ViewHandler.IsOpen = true;
            yield return null;
        }

        private IEnumerator Check(string name, string size)
        {
            // The canvas follows the size of the camera on the next frame
            yield return null;
            yield return null;

            Save($"{size} {name}");

            foreach (var graphic in _viewHandler.GetComponentsInChildren<Graphic>().Where(x => x.color.a > 0))
            {
                var canvas = (RectTransform)graphic.canvas.rootCanvas.transform;
                var corners = new Vector3[4];
                graphic.rectTransform.GetWorldCorners(corners);

                // A list that scrolls hides what is out of it, and then only the list needs to fit
                var isScrolled = graphic.GetComponentInParent<RectMask2D>() != null;

                foreach (var corner in isScrolled ? Enumerable.Empty<Vector3>() : corners.Select(canvas.InverseTransformPoint))
                {
                    Assert.That(corner.x, Is.InRange(canvas.rect.xMin - Tolerance, canvas.rect.xMax + Tolerance), $"{name}: {GetPath(graphic)}");
                    Assert.That(corner.y, Is.InRange(canvas.rect.yMin - Tolerance, canvas.rect.yMax + Tolerance), $"{name}: {GetPath(graphic)}");
                }

                if (graphic is TMP_Text text)
                    Assert.IsFalse(text.isTextOverflowing, $"{name}: {GetPath(graphic)} doesn't fit \"{text.text}\"");

                if (graphic is Text label && !string.IsNullOrEmpty(label.text))
                {
                    var fits = label.preferredHeight <= label.rectTransform.rect.height + Tolerance &&
                        (label.horizontalOverflow == HorizontalWrapMode.Overflow || label.text.Contains(" ") || label.preferredWidth <= label.rectTransform.rect.width + Tolerance);
                    Assert.IsTrue(fits, $"{name}: {GetPath(graphic)} doesn't fit \"{label.text}\"");
                }
            }

            CheckClicks(name);
        }

        /// <summary>
        /// Something invisible over a button would receive its clicks
        /// </summary>
        private void CheckClicks(string name)
        {
            foreach (var button in _viewHandler.GetComponentsInChildren<Button>())
            {
                var rect = (RectTransform)button.transform;
                var camera = button.image.canvas.rootCanvas.worldCamera;
                var position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));

                // The list scrolls until the button
                var mask = button.GetComponentInParent<RectMask2D>();
                if (mask != null && !RectTransformUtility.RectangleContainsScreenPoint(mask.rectTransform, position, camera)) continue;

                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
                Assert.IsNotEmpty(hits, $"{name}: {GetPath(button)} doesn't receive clicks");
                Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(rect), $"{name}: {GetPath(hits[0].gameObject.transform)} is over {GetPath(button)}");
            }
        }

        private void Save(string name)
        {
            var folder = Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) return;

            foreach (var camera in Camera.allCameras.OrderBy(x => x.depth))
                camera.Render();

            RenderTexture.active = _screen;
            var image = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0);
            RenderTexture.active = null;

            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"{name}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        private static string GetPath(Component item)
        {
            return string.Join("/", item.GetComponentsInParent<Transform>().Reverse().Select(x => x.name));
        }
    }
}
