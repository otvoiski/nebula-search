using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Fire thrown to the front
    /// </summary>
    public static class FlameEffectService
    {
        private const float DURATION = .4f;

        public static void Play(Vector3 origin, Vector3 forward, float range)
        {
            for (var i = 0; i < 3; i++)
            {
                var direction = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-18f, 18f), 0) * forward;
                PuffEffectService.Play(origin, direction * (range / DURATION * Random.Range(.7f, 1f)),
                    new Color(1f, .9f, .35f), new Color(.9f, .15f, .05f), .12f, .5f, DURATION);
            }
        }
    }
}
