using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    /// <summary>
    /// Scales the interface only by whole numbers, so its pixels and letters are always sharp
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public class PixelCanvasService : MonoBehaviour
    {
        /// <summary>
        /// All the screens need to fit in this space
        /// </summary>
        public const int MinWidth = 720;
        public const int MinHeight = 532;

        private Canvas _canvas;
        private CanvasScaler _scaler;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _scaler = GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            UpdateScale();
        }

        private void Update()
        {
            UpdateScale();
        }

        private void UpdateScale()
        {
            _scaler.scaleFactor = GetScale(_canvas.pixelRect.size);
        }

        /// <summary>
        /// Windows smaller than the minimum need a fraction, or the screens would be cut
        /// </summary>
        public static float GetScale(Vector2 screen)
        {
            var scale = Mathf.Min(screen.x / MinWidth, screen.y / MinHeight);
            return scale >= 1 ? Mathf.Floor(scale) : Mathf.Max(scale, .1f);
        }
    }
}
