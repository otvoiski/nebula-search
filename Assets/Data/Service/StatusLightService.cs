using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Light of a model: green when there is energy, red when there isn't
    /// </summary>
    public class StatusLightService : MonoBehaviour
    {
        private static readonly int _colorId = Shader.PropertyToID("_Color");
        private static readonly int _emissionId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color _onColor = new Color(.2f, .9f, .35f);
        private static readonly Color _offColor = new Color(.9f, .12f, .1f);

        private const float EMISSION = .8f;

        public bool IsOn { get; private set; }

        // The material starts with the off color
        public void SetOn(bool isOn)
        {
            if (IsOn == isOn) return;
            IsOn = isOn;

            // Change only this object, the material is shared by all lights
            var color = isOn ? _onColor : _offColor;
            var block = new MaterialPropertyBlock();
            block.SetColor(_colorId, color);
            block.SetColor(_emissionId, color * EMISSION);
            GetComponent<Renderer>().SetPropertyBlock(block);
        }
    }
}
