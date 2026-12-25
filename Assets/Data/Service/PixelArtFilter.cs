using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Draws the outline and the few tones over the small image of the world
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PixelArtFilter : MonoBehaviour
    {
        private static readonly int _pixelSizeId = Shader.PropertyToID("_PixelSize");
        private static readonly int _depthRangeId = Shader.PropertyToID("_DepthRange");

        private Camera _camera;
        private Material _material;

        public void Create(Material material)
        {
            _camera = GetComponent<Camera>();
            _camera.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;

            // A copy, because values set on the asset would be saved on the project
            _material = new Material(material);
        }

        private void OnDestroy()
        {
            Destroy(_material);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            // The image already has one pixel for each big pixel
            _material.SetFloat(_pixelSizeId, 1);
            _material.SetVector(_depthRangeId, new Vector4(_camera.nearClipPlane, _camera.farClipPlane, _camera.orthographic ? 1 : 0));
            Graphics.Blit(source, destination, _material);
        }
    }
}
