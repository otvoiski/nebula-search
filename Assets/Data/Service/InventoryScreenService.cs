using Assets.Data.Util;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    /// <summary>
    /// Window with the materials of the player
    /// </summary>
    public class InventoryScreenService : MonoBehaviour
    {
        private const int Columns = 3;
        private const int MinLines = 5;
        private const float SlotWidth = 218f;
        private const float SlotHeight = 34f;
        private const float Space = 2f;
        private const float Top = 70f;
        private const float Side = 16f;

        private RectTransform _list;
        private Text _title;
        private Text _subtitle;

        /// <summary>
        /// Create the window, closed, inside of main screen
        /// </summary>
        public static InventoryScreenService Create(Transform mainScreen)
        {
            var screen = PixelUi.CreateWindow(mainScreen, "InventoryScreen", out var title, out var subtitle);
            screen.gameObject.SetActive(false);

            var service = screen.gameObject.AddComponent<InventoryScreenService>();
            service._title = title;
            service._subtitle = subtitle;
            service._list = PixelUi.Create(screen, "List");

            return service;
        }

        public void Open()
        {
            PixelUi.Clear(_list);

            var locale = Locale.Translate["Inventory"];
            var inventory = GameHandler.Inventory.Items.ToList();
            _title.text = locale["Title"].ToUpper();
            _subtitle.text = locale[inventory.Count == 0 ? "Empty" : "Subtitle"];

            // The window grows with the materials, and the empty slots are also shown
            var lines = Mathf.Max(MinLines, Mathf.CeilToInt((float)inventory.Count / Columns));
            var size = new Vector2(Columns * (SlotWidth + Space) - Space, lines * (SlotHeight + Space) - Space);
            PixelUi.Anchor(this, Vector2.one / 2, Vector2.zero, size + new Vector2(Side * 2 + 4, Top + Side + 4));
            PixelUi.Place(_list, Side, Top, size.x, size.y);

            for (var i = 0; i < Columns * lines; i++)
            {
                var slot = PixelUi.CreateFrame(_list, "Slot", "Slot");
                PixelUi.Place(slot, i % Columns * (SlotWidth + Space), i / Columns * (SlotHeight + Space), SlotWidth, SlotHeight);
                if (i >= inventory.Count) continue;

                var material = inventory[i];
                slot.name = $"{material.Key}";
                PixelUi.Place(PixelUi.CreateIcon(slot.transform, "Image", PixelUi.GetIcon(material.Key)), 6, 1, PixelUi.IconSize, PixelUi.IconSize);

                var title = PixelUi.CreateText(slot.transform, "Text");
                title.text = PixelUi.GetName(material.Key);
                PixelUi.Place(title, 42, 0, 126, SlotHeight);

                var amount = PixelUi.CreateText(slot.transform, "Amount", alignment: TextAnchor.MiddleRight);
                amount.text = $"{material.Value}";
                amount.color = PixelUi.TitleColor;
                PixelUi.Place(amount, 168, 0, SlotWidth - 178, SlotHeight);
            }

            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }
    }
}
