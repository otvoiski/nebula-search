using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Trail of a shot, ray of light or electricity, that gets thinner until it disappears
    /// </summary>
    public class BeamEffectService : MonoBehaviour
    {
        private const int LIGHTNING_POINTS = 7;

        private LineRenderer _line;
        private float _width;
        private float _duration;
        private float _time;

        public static void Line(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            Create(color, width, duration, from, to);
        }

        public static void Lightning(Vector3 from, Vector3 to, Color color)
        {
            var points = new Vector3[LIGHTNING_POINTS];
            for (var i = 0; i < LIGHTNING_POINTS; i++)
            {
                points[i] = Vector3.Lerp(from, to, i / (LIGHTNING_POINTS - 1f));
                if (i > 0 && i < LIGHTNING_POINTS - 1) points[i] += Random.insideUnitSphere * .3f;
            }

            Create(color, .09f, .18f, points);
        }

        private static void Create(Color color, float width, float duration, params Vector3[] points)
        {
            var beam = new GameObject("Beam").AddComponent<BeamEffectService>();
            beam._width = width;
            beam._duration = duration;

            beam._line = beam.gameObject.AddComponent<LineRenderer>();
            beam._line.sharedMaterial = PuffEffectService.Material;
            beam._line.startColor = beam._line.endColor = color;
            beam._line.widthMultiplier = width;
            beam._line.positionCount = points.Length;
            beam._line.SetPositions(points);
        }

        private void Update()
        {
            _time += Time.deltaTime / _duration;
            _line.widthMultiplier = _width * Mathf.Clamp01(1 - _time);
            if (_time >= 1) Destroy(gameObject);
        }
    }
}
