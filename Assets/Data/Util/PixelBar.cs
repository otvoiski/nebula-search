using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Util
{
    /// <summary>
    /// Bar filled by whole segments
    /// </summary>
    public class PixelBar : MonoBehaviour
    {
        public const float Height = 20f;

        private const float Border = 4f;
        private const float Segment = 8f;

        private RectTransform _fill;

        public int Segments { get; private set; }

        public static PixelBar Create(Transform parent, string name, string sprite)
        {
            var bar = PixelUi.CreateFrame(parent, name, "Slot").gameObject.AddComponent<PixelBar>();

            var fill = PixelUi.CreateFrame(bar.transform, "Fill", sprite);
            fill.type = Image.Type.Tiled;
            bar._fill = PixelUi.Place(fill, Border, Border, 0, Height - Border * 2).rectTransform;
            return bar;
        }

        public void Show(float value, float max)
        {
            var width = ((RectTransform)transform).rect.width - Border * 2;
            var total = Mathf.FloorToInt(width / Segment);

            Segments = max > 0 ? Mathf.CeilToInt(Mathf.Clamp01(value / max) * total) : 0;
            _fill.gameObject.SetActive(Segments > 0);
            _fill.sizeDelta = new Vector2(Segments * Segment, _fill.sizeDelta.y);
        }
    }
}
