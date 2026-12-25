using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Shows the camera as pixel art. The interface is drawn later, so it keeps the resolution of the screen
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PixelArtService : MonoBehaviour
    {
        private static readonly int _pixelSizeId = Shader.PropertyToID("_PixelSize");
        private static readonly int _depthRangeId = Shader.PropertyToID("_DepthRange");

        [SerializeField] private Material _material;

        [Tooltip("How many big pixels fit on the height of the screen")]
        [SerializeField, Min(1)] private int _rows = 270;

        private Camera _camera;
        private Material _runtimeMaterial;

        public Material Material => _material;

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            _camera.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;

            // A copy, because values set on the asset would be saved on the project
            _runtimeMaterial = new Material(_material);
        }

        private void OnDisable()
        {
            Destroy(_runtimeMaterial);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            _runtimeMaterial.SetFloat(_pixelSizeId, GetPixelSize(source.height, _rows));
            _runtimeMaterial.SetVector(_depthRangeId, new Vector4(_camera.nearClipPlane, _camera.farClipPlane, _camera.orthographic ? 1 : 0));
            Graphics.Blit(source, destination, _runtimeMaterial);
        }

        /// <summary>
        /// Always a whole number, so all the big pixels have the same size
        /// </summary>
        public static int GetPixelSize(int height, int rows)
        {
            return Mathf.Max(1, Mathf.RoundToInt((float)height / rows));
        }
    }
}
