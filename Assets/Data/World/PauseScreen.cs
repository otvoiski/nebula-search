using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.World
{
    /// <summary>
    /// What is inside of the menu of the Esc key. The ViewHandler opens and closes it
    /// </summary>
    public class PauseScreen : MonoBehaviour
    {
        private const float Width = 320;
        private const float Line = 44;

        private float _timeScale = 1;

        public static PauseScreen Create(Transform menu)
        {
            PixelUi.Clear(menu);
            PixelUi.Stretch((RectTransform)menu);
            if (menu.GetComponent<GraphicRaycaster>() == null) menu.gameObject.AddComponent<GraphicRaycaster>();

            var screen = menu.gameObject.AddComponent<PauseScreen>();
            var locale = Locale.Translate["Save"];
            var window = PixelUi.CreateWindow(menu, "Window", out var title, out var subtitle);
            PixelUi.Anchor(window, new Vector2(.5f, .5f), Vector2.zero, new Vector2(Width, 356));
            title.text = locale["Pause"].ToUpper();
            subtitle.text = locale["PauseText"];

            screen.Add(window, "Continue", $"{locale["Continue"]}  (Esc)", 0, null);
            screen.Add(window, "Save", $"{locale["Save"]}  (F5)", 1, () => SaveService.Instance.SaveGame());
            screen.Add(window, "Load", $"{locale["Load"]}  (F9)", 2, () => SaveService.Instance.LoadGame(SaveService.ManualFile));
            screen.Add(window, "LoadAuto", locale["LoadAuto"], 3, () => SaveService.Instance.LoadGame(SaveService.AutoFile));
            screen.Add(window, "Quit", locale["Quit"], 4, Quit);

            var hint = PixelUi.CreateText(window, "Keys", alignment: TextAnchor.UpperLeft);
            hint.text = locale["Keys"];
            hint.color = PixelUi.MutedColor;
            PixelUi.Place(hint, 16, 74 + Line * 5 + 4, Width - 36, 38);
            return screen;
        }

        private void Add(Transform window, string itemName, string text, int line, System.Action action)
        {
            var button = PixelUi.Place(PixelUi.CreateButton(window, itemName), 16, 74 + line * Line, Width - 36, 38);
            PixelUi.CreateText(button.transform, "Text", alignment: TextAnchor.MiddleCenter).text = text;
            button.onClick.AddListener(() =>
            {
                // The time needs to run again to load
                Close();
                action?.Invoke();
            });
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            // The editor ignores Application.Quit
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            ViewHandler.IsOpen = true;
            _timeScale = Time.timeScale;
            Time.timeScale = 0;
        }

        private void OnDisable()
        {
            ViewHandler.IsOpen = false;
            Time.timeScale = _timeScale;
        }
    }
}
