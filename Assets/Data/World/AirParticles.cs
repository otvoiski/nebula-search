using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Snow, embers and spores around the player, that change with the region
    /// </summary>
    public class AirParticles : MonoBehaviour
    {
        private const int Amount = 46;
        private const float Side = 9;
        private const float Height = 4;

        private readonly Transform[] _items = new Transform[Amount];
        private readonly float[] _phases = new float[Amount];
        private string _model;
        private float _speed;
        private int _next;

        private void Start()
        {
            var parent = new GameObject("Air").transform;
            parent.SetParent(transform, false);
            for (var i = 0; i < Amount; i++)
            {
                _items[i] = WorldModels.Create("Mote", parent).transform;
                _items[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _phases[i] = Random.value * 10;
                _items[i].position = GetCenter() + new Vector3(Random.Range(-Side, Side), Random.Range(0, Height), Random.Range(-Side, Side));
            }
        }

        private static Vector3 GetCenter()
        {
            var player = WorldService.Instance.Player;
            var position = player != null ? player.position : Vector3.zero;
            position.y = WorldMap.FloorHeight;
            return position;
        }

        private void Update()
        {
            var info = RegionInfo.Get(WorldService.Instance.Region);
            _model = info.Particle;
            _speed = info.ParticleSpeed;

            // One by one, so the change of region is smooth
            _next = (_next + 1) % Amount;
            _items[_next].GetComponent<MeshFilter>().sharedMesh = WorldModels.GetMesh(_model);

            var center = GetCenter();
            for (var i = 0; i < Amount; i++)
            {
                var phase = _phases[i] + Time.time;
                var wind = new Vector3(Mathf.Sin(phase * .7f) * .35f + .25f, _speed * (.7f + _phases[i] * .06f), Mathf.Cos(phase * .5f) * .35f);
                var position = _items[i].position + wind * Time.deltaTime - center;

                // Who leaves by one side comes back by the other
                position.x = Mathf.Repeat(position.x + Side, Side * 2) - Side;
                position.z = Mathf.Repeat(position.z + Side, Side * 2) - Side;
                position.y = Mathf.Repeat(position.y, Height);
                _items[i].position = position + center;
            }
        }
    }
}
