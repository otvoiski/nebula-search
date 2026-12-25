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

        [SerializeField] private Material _material;

        [Tooltip("How many big pixels fit on the height of the screen")]
        [SerializeField, Min(1)] private int _rows = 270;

        public Material Material => _material;

        private void OnEnable()
        {
            GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            _material.SetFloat(_pixelSizeId, GetPixelSize(source.height, _rows));
            Graphics.Blit(source, destination, _material);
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
