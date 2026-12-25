using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Something that flies until it touches the other side or the floor
    /// </summary>
    public class ProjectileService : MonoBehaviour
    {
        private const float Gravity = 9f;
        private const float MaxLife = 5f;

        private Vector3 _velocity;
        private float _gravity;
        private float _age;
        private float _fuse;
        private float _radius;
        private Damage _damage;
        private bool _isAcid;
        private bool _bounces;

        /// <summary>
        /// Straight shot that hurts who it touches
        /// </summary>
        public static ProjectileService Shoot(string mesh, Vector3 origin, Vector3 direction, float speed, Damage damage)
        {
            var projectile = Create(mesh, origin, damage);
            projectile._velocity = direction.normalized * speed;
            projectile.Turn();
            return projectile;
        }

        /// <summary>
        /// Falls on the target after some time. With a radius, it hurts everyone around
        /// </summary>
        public static ProjectileService Lob(string mesh, Vector3 origin, Vector3 target, float time, Damage damage, float radius, bool isAcid = false)
        {
            var projectile = Create(mesh, origin, damage);
            projectile._radius = radius;
            projectile._isAcid = isAcid;
            projectile._gravity = Gravity;
            projectile._velocity = (target - origin) / time + Vector3.up * (Gravity * time / 2);
            projectile.Turn();
            return projectile;
        }

        /// <summary>
        /// Bounces on the floor and explodes when the time is over
        /// </summary>
        public ProjectileService WithFuse(float time)
        {
            _bounces = true;
            _fuse = time;
            return this;
        }

        private static ProjectileService Create(string mesh, Vector3 origin, Damage damage)
        {
            var parent = CombatHandler.Root;
            var projectile = CombatArt.Create(parent, mesh, CombatArt.GetMesh(mesh), false).AddComponent<ProjectileService>();
            projectile.transform.position = origin;
            projectile._damage = damage;
            return projectile;
        }

        private void Turn()
        {
            if (_velocity.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(_velocity);
        }

        private void Update()
        {
            var delta = Time.deltaTime;
            _age += delta;
            _velocity.y -= _gravity * delta;

            var step = _velocity * delta;
            var target = FindTouched(step);
            transform.position += step;
            Turn();

            if (_isAcid && Random.value < delta * 22) GoreService.Spray(transform.position, -_velocity, 1, .5f, "acid");
            if (_bounces && Random.value < delta * 30) EffectService.Smoke(transform.position, .08f);

            if (target != null)
            {
                End(target);
                return;
            }

            if (transform.position.y <= CombatService.FloorHeight + .05f)
            {
                if (!_bounces)
                {
                    End(null);
                    return;
                }

                var position = transform.position;
                position.y = CombatService.FloorHeight + .06f;
                transform.position = position;
                _velocity = new Vector3(_velocity.x * .55f, Mathf.Abs(_velocity.y) * .4f, _velocity.z * .55f);
            }

            if (_bounces && _age >= _fuse || _age > MaxLife) End(null);
        }

        private HealthService FindTouched(Vector3 step)
        {
            foreach (var hit in Physics.SphereCastAll(transform.position, .1f, step, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var health = hit.collider.GetComponentInParent<HealthService>();
                if (health != null && !health.IsDead && HealthService.IsHostile(_damage.From, health.Team)) return health;
            }
            return null;
        }

        private void End(HealthService target)
        {
            enabled = false;
            var point = transform.position;

            if (_isAcid)
            {
                foreach (var health in CombatService.FindHostiles(_damage.From, point, _radius))
                    Hit(health);
                GoreService.Spray(point, Vector3.up, 14, 2.2f, "acid");
                AcidPool.Create(point, _radius, _damage.From);
                CombatSound.Play("splat", point, .7f);
            }
            else if (_radius > 0)
            {
                CombatService.Explode(point, _radius, _damage.Amount, _damage.From, _damage.Type, _damage.Force);
            }
            else if (target != null)
            {
                Hit(target);
            }

            Destroy(gameObject);
        }

        private void Hit(HealthService health)
        {
            health.Hit(new Damage(_damage.Amount, _damage.Type, _damage.From, transform.position, _velocity, _damage.Force));
        }
    }
}
