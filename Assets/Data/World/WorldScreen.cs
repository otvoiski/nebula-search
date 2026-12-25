using Assets.Data.Util;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Data.World
{
    /// <summary>
    /// Window that opens with one key and closes with the same key or Esc
    /// </summary>
    public abstract class WorldScreen : MonoBehaviour
    {
        protected const float Side = 16;
        protected const float Top = 74;

        private InputAction _key;
        private InputAction _escape;

        protected RectTransform Window { get; private set; }
        protected Text Title { get; private set; }
        protected Text Subtitle { get; private set; }

        public bool IsShown => Window != null && Window.gameObject.activeSelf;

        /// <summary>
        /// Path of the key, or null when something else opens the window
        /// </summary>
        protected abstract string Key { get; }

        protected abstract Vector2 Size { get; }

        /// <summary>
        /// Create what is always on the window
        /// </summary>
        protected abstract void Build();

        /// <summary>
        /// Show the values of now
        /// </summary>
        protected abstract void Refresh();

        protected virtual void Awake()
        {
            if (Key != null)
            {
                _key = new InputAction(name, InputActionType.Button, Key);
                _key.performed += _ => Toggle();
            }

            _escape = new InputAction($"{name} Escape", InputActionType.Button, "<Keyboard>/escape");
            _escape.performed += _ => Close();
        }

        private void OnEnable()
        {
            _key?.Enable();
            _escape.Enable();
        }

        private void OnDisable()
        {
            _key?.Disable();
            _escape.Disable();
        }

        private void OnDestroy()
        {
            _key?.Dispose();
            _escape.Dispose();
        }

        protected virtual void Start()
        {
            Window = PixelUi.CreateWindow(transform, "Window", out var title, out var subtitle);
            Title = title;
            Subtitle = subtitle;
            PixelUi.Anchor(Window, new Vector2(.5f, .5f), Vector2.zero, Size);
            Build();
            Window.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsShown) Close();
            else Open();
        }

        public void Open()
        {
            if (ViewHandler.IsOpen) return;
            ViewHandler.IsOpen = true;
            Window.gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!IsShown) return;
            Window.gameObject.SetActive(false);
            ViewHandler.IsOpen = false;
        }

        protected Text AddText(Transform parent, string name, string value, Color color, float x, float y, float width, float height,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = PixelUi.CreateText(parent, name, alignment: alignment);
            text.text = value;
            text.color = color;
            return PixelUi.Place(text, x, y, width, height);
        }

        protected Button AddButton(Transform parent, string name, string value, float x, float y, float width, float height)
        {
            var button = PixelUi.Place(PixelUi.CreateButton(parent, name), x, y, width, height);
            PixelUi.CreateText(button.transform, "Text", alignment: TextAnchor.MiddleCenter).text = value;
            return button;
        }
    }
}
