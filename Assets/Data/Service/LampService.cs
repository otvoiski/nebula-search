using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Lights the map around it while there is energy
    /// </summary>
    public class LampService : MonoBehaviour
    {
        [SerializeField] private float _range = 9f;
        [SerializeField] private float _intensity = 1.6f;
        [SerializeField] private Vector3 _position = new Vector3(0, 2f, 0);

        private MachineService _machine;
        private Light _light;

        private void Awake()
        {
            _machine = GetComponent<MachineService>();

            _light = new GameObject("Lamp").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            _light.transform.localPosition = _position;
            _light.type = LightType.Point;
            _light.range = _range;
            _light.intensity = _intensity;
            _light.color = new Color(1f, .93f, .75f);
            _light.enabled = false;
        }

        private void Update()
        {
            _light.enabled = _machine.enabled && _machine.IsWorking;
        }
    }
}
