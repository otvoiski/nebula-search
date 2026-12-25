using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Util
{
    /// <summary>
    /// Creates the parts of the interface, all with the same pixel art style.
    /// The images come from Tools/UI/build_ui.py
    /// </summary>
    public static class PixelUi
    {
        // The font has one pixel for each unit on these sizes
        public const int SmallText = 16;
        public const int BigText = 32;

        public const float IconSize = 32f;
        public const float ItemIconSize = 64f;

        public static readonly Color TitleColor = new Color32(0xE8, 0xB9, 0x3A, 0xFF);
        public static readonly Color SubtitleColor = new Color32(0x8F, 0xB4, 0xFF, 0xFF);
        public static readonly Color MutedColor = new Color32(0x9A, 0xA3, 0xBA, 0xFF);
        public static readonly Color GoodColor = new Color32(0x6B, 0xE8, 0x95, 0xFF);
        public static readonly Color BadColor = new Color32(0xFF, 0x7A, 0x70, 0xFF);
        public static readonly Color KeyColor = new Color32(0x17, 0x1A, 0x26, 0xFF);

        private static Font _font;

        public static Sprite GetSprite(string name)
        {
            return Resources.Load<Sprite>($"UI/{name}");
        }

        public static Sprite GetIcon(Enum.Material material)
        {
            return GetSprite($"Materials/{material}");
        }

        public static string GetName(Enum.Material material)
        {
            return Locale.Translate["Material"][$"{material}"];
        }

        public static RectTransform Create(Transform parent, string name)
        {
            var item = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            item.SetParent(parent, false);
            return Stretch(item);
        }

        /// <summary>
        /// Fill the parent, with a margin
        /// </summary>
        public static RectTransform Stretch(RectTransform item, float margin = 0)
        {
            item.anchorMin = Vector2.zero;
            item.anchorMax = Vector2.one;
            item.offsetMin = new Vector2(margin, margin);
            item.offsetMax = new Vector2(-margin, -margin);
            return item;
        }

        /// <summary>
        /// Position from the top left corner of the parent
        /// </summary>
        public static T Place<T>(T item, float x, float y, float width, float height) where T : Component
        {
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return item;
        }

        /// <summary>
        /// Position from any point of the parent: (0, 0) is the bottom left and (1, 1) is the top right
        /// </summary>
        public static T Anchor<T>(T item, Vector2 anchor, Vector2 position, Vector2 size) where T : Component
        {
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return item;
        }

        public static Text CreateText(Transform parent, string name, int size = SmallText, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            if (_font == null) _font = Resources.Load<Font>("Font/NebulaPixel");

            var text = Create(parent, name).gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Text that is over the world and not over a window
        /// </summary>
        public static Text AddShadow(Text text)
        {
            var shadow = text.gameObject.AddComponent<Outline>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(1, -1);
            return text;
        }

        public static Image CreateFrame(Transform parent, string name, string sprite)
        {
            var image = Create(parent, name).gameObject.AddComponent<Image>();
            image.sprite = GetSprite(sprite);
            image.type = Image.Type.Sliced;
            return image;
        }

        public static Image CreateIcon(Transform parent, string name, Sprite sprite)
        {
            var image = Create(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// Window with a title and a line below it
        /// </summary>
        public static RectTransform CreateWindow(Transform parent, string name, out Text title, out Text subtitle)
        {
            var window = CreateFrame(parent, name, "Window").rectTransform;

            title = CreateText(window, "Title", BigText);
            title.color = TitleColor;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(title, 16, 10, 0, 34);

            subtitle = CreateText(window, "Subtitle");
            subtitle.color = SubtitleColor;
            subtitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(subtitle, 16, 44, 0, 18);

            return window;
        }

        public static Button CreateButton(Transform parent, string name)
        {
            var image = CreateFrame(parent, name, "Button");
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = GetSprite("ButtonHover"),
                pressedSprite = GetSprite("ButtonSelected"),
                disabledSprite = GetSprite("ButtonDisabled")
            };

            // The keys of the game shouldn't press the buttons
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        /// <summary>
        /// Remove the children now, because Destroy only does it at the end of the frame
        /// </summary>
        public static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.SetParent(null, false);
                Object.Destroy(child.gameObject);
            }
        }
    }
}
