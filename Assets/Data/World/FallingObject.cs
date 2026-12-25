using System;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Comes from the sky, with a mark on the ground where it will hit
    /// </summary>
    public class FallingObject : MonoBehaviour
    {
        private const float FallTime = 1.9f;

        private static readonly Vector3 _origin = new Vector3(5, 13, -4);

        private Transform _model;
        private Transform _mark;
        private Action _hit;
        private float _age;

        public static void Create(string model, float scale, Vector3 position, Action hit)
        {
            var item = new GameObject($"Falling {model}").AddComponent<FallingObject>();
            item.transform.position = position;
            item._hit = hit;
            item._model = WorldModels.Create(model, item.transform).transform;
            item._model.localScale = Vector3.one * scale;
            item._mark = WorldModels.Create("ImpactMark", item.transform).transform;
            item.Update();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            var progress = Mathf.Clamp01(_age / FallTime);
            _model.localPosition = _origin * (1 - progress);
            _model.Rotate(140 * Time.deltaTime, 90 * Time.deltaTime, 0);
            _mark.localScale = new Vector3(1, 0, 1) * Mathf.Lerp(.9f, 1.7f, progress) + Vector3.up;
            if (progress < 1) return;

            Destroy(gameObject);
            _hit();
        }
    }
}
