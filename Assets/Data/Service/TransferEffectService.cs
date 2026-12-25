using System.Collections.Generic;
using Assets.Data.Util;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Service
{
    /// <summary>
    /// Icon of a material that travels by the tubes
    /// </summary>
    public class TransferEffectService : MonoBehaviour
    {
        private const float SPEED = 5f;
        private const float HEIGHT = .55f;
        private const float SCALE = .7f;

        private List<Vector3> _path;
        private float _position;

        public static void Play(Material material, List<Vector3> path)
        {
            if (path.Count < 2) return;

            var effect = new GameObject($"{material} on the way").AddComponent<TransferEffectService>();
            effect._path = path;
            effect.transform.localScale = Vector3.one * SCALE;
            effect.gameObject.AddComponent<SpriteRenderer>().sprite = PixelUi.GetIcon(material);
            effect.Move();
        }

        private void Update()
        {
            _position += Time.deltaTime * SPEED;
            if (_position >= _path.Count - 1)
                Destroy(gameObject);
            else
                Move();
        }

        private void Move()
        {
            var index = Mathf.FloorToInt(_position);
            transform.position = Vector3.Lerp(_path[index], _path[index + 1], _position - index) + Vector3.up * HEIGHT;

            if (Camera.main != null)
                transform.rotation = Camera.main.transform.rotation;
        }
    }
}
