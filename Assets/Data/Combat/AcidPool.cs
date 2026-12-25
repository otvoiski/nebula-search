using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Acid on the floor, that burns who stands on it
    /// </summary>
    public class AcidPool : MonoBehaviour
    {
        private const float Life = 4f;
        private const float HitTime = .5f;
        private const float DamageAmount = 4f;

        private float _age;
        private float _hit;
        private float _radius;
        private TeamEnum _from;

        public static void Create(Vector3 point, float radius, TeamEnum from)
        {
            var pool = new GameObject("Acid").AddComponent<AcidPool>();
            pool.transform.SetParent(CombatHandler.Root, false);
            pool.transform.position = point;
            pool._radius = radius;
            pool._from = from;
            GoreService.Pool(point, radius, "acid");
        }

        private void Update()
        {
            _age += Time.deltaTime;
            _hit += Time.deltaTime;

            if (Random.value < Time.deltaTime * 5)
            {
                var side = Random.insideUnitCircle * _radius;
                GoreService.Spray(transform.position + new Vector3(side.x, .05f, side.y), Vector3.up, 1, .4f, "acid");
            }

            if (_hit >= HitTime)
            {
                _hit = 0;
                foreach (var health in CombatService.FindHostiles(_from, transform.position, _radius))
                    health.Hit(new Damage(DamageAmount, DamageType.Acid, _from, health.Center, Vector3.up, .5f));
            }

            if (_age >= Life) Destroy(gameObject);
        }
    }
}
