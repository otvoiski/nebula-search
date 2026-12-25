using Assets.Data.Combat;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Rocket that goes up, falls on the enemy and explodes
    /// </summary>
    public class RocketService : MonoBehaviour
    {
        private const float SPEED = 9f;
        private const float HEIGHT = 2.5f;

        private HealthService _target;
        private Vector3 _start;
        private Vector3 _end;
        private float _damage;
        private float _radius;
        private float _time;
        private float _smokeTime;

        public static void Launch(Vector3 origin, HealthService target, float damage, float radius)
        {
            var rocket = CombatArt.Create(CombatHandler.Root, "Rocket", CombatArt.GetCube("red")).AddComponent<RocketService>();
            rocket.transform.position = origin;
            rocket.transform.localScale = new Vector3(.13f, .13f, .36f);
            rocket._start = origin;
            rocket._target = target;
            rocket._end = target.Center;
            rocket._damage = damage;
            rocket._radius = radius;
        }

        private void Update()
        {
            // It follows the enemy, and falls on its last place when it dies before
            if (_target != null && !_target.IsDead) _end = _target.Center;

            _time += Time.deltaTime * SPEED / Mathf.Max(Vector3.Distance(_start, _end), 1);
            if (_time >= 1)
            {
                CombatService.Explode(_end, _radius, _damage, TeamEnum.Base);
                Destroy(gameObject);
                return;
            }

            var position = Vector3.Lerp(_start, _end, _time) + Vector3.up * (Mathf.Sin(_time * Mathf.PI) * HEIGHT);
            if (position != transform.position)
                transform.forward = position - transform.position;
            transform.position = position;

            _smokeTime -= Time.deltaTime;
            if (_smokeTime > 0) return;
            _smokeTime = .04f;
            EffectService.Smoke(position, .16f);
            EffectService.Fire(position, Vector3.zero, .14f, .2f);
        }
    }
}
