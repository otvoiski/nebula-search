using System.Collections.Generic;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Small pieces that jump from something and disappear
    /// </summary>
    public class Chips : MonoBehaviour
    {
        private const float Life = .7f;
        private const float Gravity = 9;

        private readonly List<Vector3> _speeds = new List<Vector3>();
        private float _age;

        public static void Create(string model, Vector3 position, int amount, float power = 1)
        {
            var chips = new GameObject("Chips").AddComponent<Chips>();
            chips.transform.position = position;
            for (var i = 0; i < amount; i++)
            {
                var chip = WorldModels.Create(model, chips.transform);
                chip.transform.localRotation = Random.rotation;
                chip.transform.localScale = Vector3.one * Random.Range(.7f, 1.4f) * Mathf.Sqrt(power);
                var side = Random.insideUnitCircle * 2.2f * power;
                chips._speeds.Add(new Vector3(side.x, Random.Range(1.8f, 3.4f) * Mathf.Sqrt(power), side.y));
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age > Life)
            {
                Destroy(gameObject);
                return;
            }

            for (var i = 0; i < _speeds.Count; i++)
            {
                _speeds[i] += Vector3.down * Gravity * Time.deltaTime;
                var chip = transform.GetChild(i);
                chip.position += _speeds[i] * Time.deltaTime;
                chip.Rotate(_speeds[i] * 200 * Time.deltaTime);
            }
        }
    }
}
