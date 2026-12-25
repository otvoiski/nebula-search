using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Snow, embers and spores around the player, that change with the region
    /// </summary>
    public class AirParticles : MonoBehaviour
    {
        private const int Amount = 46;
        private const int StarAmount = 240;
        private const float Side = 9;
        private const float Height = 4;

        // The stars pass below the ship and the planet, so they need to be far on the direction of the camera
        private const float StarSide = 16;
        private const float StarDepth = 45;
        private const float StarSpeed = 5;

        private readonly Transform[] _items = new Transform[StarAmount];
        private readonly float[] _phases = new float[StarAmount];
        private string _model;
        private float _speed;
        private int _next;
        private bool _wasInOrbit;

        private void Start()
        {
            var parent = new GameObject("Air").transform;
            parent.SetParent(transform, false);
            for (var i = 0; i < StarAmount; i++)
            {
                _items[i] = WorldModels.Create("Mote", parent).transform;
                _items[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _phases[i] = Random.value * 10;
                _items[i].position = GetCenter() + new Vector3(Random.Range(-Side, Side), Random.Range(0, Height), Random.Range(-Side, Side));
                _items[i].gameObject.SetActive(i < Amount);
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
            var isInOrbit = ShipService.Instance.IsInOrbit;
            if (isInOrbit != _wasInOrbit) ChangeAll(isInOrbit);
            if (isInOrbit)
            {
                MoveStars();
                return;
            }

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

        private void ChangeAll(bool isInOrbit)
        {
            _wasInOrbit = isInOrbit;
            var model = WorldModels.GetMesh(isInOrbit ? "Star" : RegionInfo.Get(WorldService.Instance.Region).Particle);
            for (var i = 0; i < StarAmount; i++)
            {
                _items[i].GetComponent<MeshFilter>().sharedMesh = model;
                _items[i].localScale = Vector3.one * (isInOrbit ? .9f + _phases[i] * .17f : 1);
                _items[i].gameObject.SetActive(isInOrbit || i < Amount);
            }
        }

        /// <summary>
        /// The ship goes to -x, so the stars go to the other side. The big ones are closer and faster
        /// </summary>
        private void MoveStars()
        {
            var center = GetCenter() + Camera.main.transform.forward * StarDepth;
            for (var i = 0; i < StarAmount; i++)
            {
                var position = _items[i].position - center;
                position.x += StarSpeed * (.3f + _phases[i] * .12f) * Time.deltaTime;
                position.x = Mathf.Repeat(position.x + StarSide, StarSide * 2) - StarSide;
                position.z = Mathf.Repeat(position.z + StarSide, StarSide * 2) - StarSide;
                position.y = 0;
                _items[i].position = position + center;
            }
        }
    }
}
