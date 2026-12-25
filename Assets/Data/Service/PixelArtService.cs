using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Shows the camera as pixel art. The interface is drawn later, so it keeps the resolution of the screen.
    /// The world is drawn by a second camera, with one real pixel for each big pixel, because
    /// drawing all the pixels of the screen just to throw most of them away is too slow on simple video cards
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PixelArtService : MonoBehaviour
    {
        [SerializeField] private Material _material;

        [Tooltip("How many big pixels fit on the height of the screen")]
        [SerializeField, Min(1)] private int _rows = 270;

        private Camera _camera;
        private Camera _worldCamera;
        private RenderTexture _image;
        private int _cullingMask;

        public Material Material => _material;

        /// <summary>
        /// The world with one real pixel for each big pixel
        /// </summary>
        public RenderTexture Image => _image;

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();

            _worldCamera = new GameObject("World Camera", typeof(Camera)).GetComponent<Camera>();
            _worldCamera.transform.SetParent(transform, false);
            _worldCamera.CopyFrom(_camera);
            _worldCamera.allowHDR = false;
            _worldCamera.allowMSAA = false;
            _worldCamera.gameObject.AddComponent<PixelArtFilter>().Create(_material);
            // It only draws when this service asks
            _worldCamera.enabled = false;

            // This camera still answers where the mouse is, but only shows the image of the other one
            _cullingMask = _camera.cullingMask;
            _camera.cullingMask = 0;
        }

        private void OnDisable()
        {
            _camera.cullingMask = _cullingMask;
            if (_worldCamera != null) Destroy(_worldCamera.gameObject);
            ReleaseImage();
        }

        // After OnPreCull, where the shake of the combat moves the camera
        private void OnPreRender()
        {
            var pixelSize = GetPixelSize(_camera.pixelHeight, _rows);
            var size = GetImageSize(_camera.pixelWidth, _camera.pixelHeight, pixelSize);

            if (_image == null || _image.width != size.x || _image.height != size.y)
            {
                ReleaseImage();
                _image = new RenderTexture(size.x, size.y, 24) { filterMode = FilterMode.Point };
                _worldCamera.targetTexture = _image;
            }

            // The image can be a little bigger than the screen, so what it shows grows together
            _worldCamera.aspect = (float)size.x / size.y;
            _worldCamera.orthographicSize = _camera.orthographicSize * size.y * pixelSize / _camera.pixelHeight;
            _worldCamera.Render();
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            var pixelSize = GetPixelSize(_camera.pixelHeight, _rows);
            var scale = new Vector2(
                (float)_camera.pixelWidth / (_image.width * pixelSize),
                (float)_camera.pixelHeight / (_image.height * pixelSize));

            // What is left over is cut equally on both sides, so the center stays on the center
            Graphics.Blit(_image, destination, scale, (Vector2.one - scale) / 2);
        }

        private void ReleaseImage()
        {
            if (_image == null) return;

            if (_worldCamera != null) _worldCamera.targetTexture = null;
            _image.Release();
            Destroy(_image);
            _image = null;
        }

        /// <summary>
        /// Always a whole number, so all the big pixels have the same size
        /// </summary>
        public static int GetPixelSize(int height, int rows)
        {
            return Mathf.Max(1, Mathf.RoundToInt((float)height / rows));
        }

        /// <summary>
        /// How many big pixels are needed to cover the whole screen
        /// </summary>
        public static Vector2Int GetImageSize(int width, int height, int pixelSize)
        {
            return new Vector2Int((width + pixelSize - 1) / pixelSize, (height + pixelSize - 1) / pixelSize);
        }
    }
}
