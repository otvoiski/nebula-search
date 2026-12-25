using System.Linq;
using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    /// <summary>
    /// Materials and keys of the player on the corners, hidden while a window is open
    /// </summary>
    public class HudService : MonoBehaviour
    {
        private const float Margin = 8f;
        private const float Padding = 10f;
        private const float KeyHeight = 26f;
        private const float MaterialWidth = 66f;
        private const int MaterialLines = 3;

        /// <summary>
        /// With less than this, the materials would cover the waves on the middle
        /// </summary>
        public const float WideScreen = 950f;

        private RectTransform _bar;
        private RectTransform _materials;
        private int _columns;

        private void Start()
        {
            _bar = PixelUi.Create(transform, "Bar");
            _materials = PixelUi.CreateFrame(_bar, "Materials", "Window").rectTransform;

            var locale = Locale.Translate["Hud"];
            var x = -Margin;
            x = AddKey("Tab", locale["Inventory"], x);
            x = AddKey("B", locale["Build"], x);
            x = AddKey("M", locale["Map"], x);
            AddKey("J", locale["Objectives"], x);

            GameHandler.Inventory.Changed += ShowMaterials;
            ShowMaterials();
        }

        private void OnDestroy()
        {
            GameHandler.Inventory.Changed -= ShowMaterials;
        }

        private void Update()
        {
            if (_bar.gameObject.activeSelf == ViewHandler.IsOpen)
                _bar.gameObject.SetActive(!ViewHandler.IsOpen);

            // The size of the window can change at any moment
            if (_columns != GetColumns()) ShowMaterials();
        }

        /// <summary>
        /// Add the key to the left of the last one, and return where the next one ends
        /// </summary>
        private float AddKey(string key, string action, float right)
        {
            var corner = Vector2.right;

            var label = PixelUi.AddShadow(PixelUi.CreateText(_bar, $"{key} Label"));
            label.text = action;
            var width = Mathf.Ceil(label.preferredWidth) + 2;
            PixelUi.Anchor(label, corner, new Vector2(right, Margin), new Vector2(width, KeyHeight));
            right -= width + 6;

            var chip = PixelUi.CreateFrame(_bar, key, "Key");
            var text = PixelUi.CreateText(chip.transform, "Text", alignment: TextAnchor.MiddleCenter);
            text.text = key;
            text.color = PixelUi.KeyColor;
            width = Mathf.Max(KeyHeight, Mathf.Ceil(text.preferredWidth) + 14);
            PixelUi.Anchor(chip, corner, new Vector2(right, Margin), new Vector2(width, KeyHeight));

            return right - width - 16;
        }

        private int GetColumns() => _bar.rect.width >= WideScreen ? 5 : 3;

        private void ShowMaterials()
        {
            _columns = GetColumns();
            PixelUi.Clear(_materials);

            // The inventory shows all of them, here are only the biggest amounts
            var materials = GameHandler.Inventory.Items
                .OrderByDescending(x => x.Value)
                .Take(_columns * MaterialLines)
                .OrderBy(x => x.Key)
                .ToList();
            for (var i = 0; i < materials.Count; i++)
            {
                var item = PixelUi.Place(PixelUi.Create(_materials, $"{materials[i].Key}"),
                    Padding + i % _columns * MaterialWidth, 8 + i / _columns * PixelUi.IconSize,
                    MaterialWidth, PixelUi.IconSize);

                PixelUi.Place(PixelUi.CreateIcon(item, "Image", PixelUi.GetIcon(materials[i].Key)), 0, 0, PixelUi.IconSize, PixelUi.IconSize);
                var amount = PixelUi.CreateText(item, "Amount");
                amount.text = $"{materials[i].Value}";
                PixelUi.Place(amount, PixelUi.IconSize + 4, 0, MaterialWidth - PixelUi.IconSize - 4, PixelUi.IconSize);
            }

            var columns = Mathf.Min(materials.Count, _columns);
            var lines = Mathf.CeilToInt((float)materials.Count / _columns);
            PixelUi.Place(_materials, Margin, Margin, columns * MaterialWidth + Padding * 2, lines * PixelUi.IconSize + 20);
            _materials.gameObject.SetActive(materials.Count > 0);
        }
    }
}
