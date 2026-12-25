using System.Collections.Generic;
using System.Linq;
using Assets.Data.Combat;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Tower that attacks the closest enemy, with the energy and the ammo of its machine
    /// </summary>
    public class TurretService : MonoBehaviour
    {
        private const float SEARCH_TIME = .2f;
        private const float NOISE = .003f;
        private const float TURN_SPEED = 400f;
        private const float AIM_ANGLE = 6f;
        private const float FIRE_ANGLE = 28f;
        private const float SOUND_VOLUME = .35f;
        private const int FLAMES = 4;
        private const float FLAME_SPEED = 3.2f;
        private const int CHAIN_TARGETS = 4;
        private const float CHAIN_DISTANCE = 3f;
        private const float EXPLOSION_RADIUS = 2.2f;

        // One for each type of attack
        private static readonly string[] _sounds = { "shredder", "lance", "pulsar", "forge", "boomer" };

        [SerializeField] private AttackEnum _attack;
        [SerializeField] private float _range = 8f;
        [SerializeField] private float _damage = 10f;
        [SerializeField, Tooltip("Seconds between two attacks")] private float _reload = .3f;
        [SerializeField, Tooltip("Part that turns to the enemy, the Tesla coil has none")] private Transform _head;
        [SerializeField, Tooltip("Where the attack comes from, inside of the head")] private Vector3 _muzzle;

        private MachineService _machine;
        private HealthService _target;
        private float _searchTime;
        private float _reloadTime;

        public float Range => _range;

        private void Awake()
        {
            _machine = GetComponent<MachineService>();
        }

        private void Update()
        {
            // The preview of the build screen doesn't attack
            if (!_machine.enabled) return;

            _reloadTime -= Time.deltaTime;
            _searchTime -= Time.deltaTime;
            if (_searchTime <= 0 || _target == null || _target.IsDead)
            {
                _searchTime = SEARCH_TIME;
                _target = CombatService.FindClosestHostile(TeamEnum.Base, transform.position, _range);
            }

            if (_target == null || !_machine.CanAttack || !Aim() || _reloadTime > 0) return;

            _reloadTime = _reload;
            if (!_machine.TryAttack()) return;
            AlertService.Noise(NOISE * _reload);
            Attack();
        }

        /// <summary>
        /// Turn to the enemy. Returns if it's already there
        /// </summary>
        private bool Aim()
        {
            if (_head == null) return true;

            var direction = _target.Center - _head.position;
            direction.y = 0;
            if (direction == Vector3.zero) return true;

            var look = Quaternion.LookRotation(direction);
            _head.rotation = Quaternion.RotateTowards(_head.rotation, look, TURN_SPEED * Time.deltaTime);
            return Quaternion.Angle(_head.rotation, look) < AIM_ANGLE;
        }

        private void Attack()
        {
            var part = _head == null ? transform : _head;
            var origin = part.TransformPoint(_muzzle);
            var direction = _target.Center - origin;
            CombatSound.Play(_sounds[(int)_attack], transform.position, SOUND_VOLUME);

            switch (_attack)
            {
                case AttackEnum.Bullet:
                    EffectService.Muzzle(origin, direction);
                    EffectService.Tracer(origin, Shoot(origin, direction, DamageType.Bullet, 2f));
                    break;

                case AttackEnum.Laser:
                    EffectService.Tracer(origin, Shoot(origin, direction, DamageType.Fire, .5f), "eye_red", .12f, .18f);
                    break;

                case AttackEnum.Electric:
                    Chain(origin);
                    break;

                case AttackEnum.Fire:
                    Burn(origin, part.forward);
                    break;

                case AttackEnum.Rocket:
                    RocketService.Launch(origin, _target, _damage, EXPLOSION_RADIUS);
                    break;
            }
        }

        private Vector3 Shoot(Vector3 origin, Vector3 direction, DamageType type, float force)
        {
            return CombatService.Shoot(origin, direction, _range + 1, _damage, TeamEnum.Base, out _, type, force);
        }

        /// <summary>
        /// The ray jumps from an enemy to the next one, and gets weaker
        /// </summary>
        private void Chain(Vector3 origin)
        {
            var hurt = new List<HealthService>();
            var damage = _damage;
            for (var next = _target; next != null && hurt.Count < CHAIN_TARGETS; damage *= .75f)
            {
                var center = next.Center;
                EffectService.Bolt(origin, center);
                hurt.Add(next);
                next.Hit(new Damage(damage, DamageType.Electric, TeamEnum.Base, center, center - origin, 1.5f));

                origin = center;
                next = CombatService.FindClosestHostile(TeamEnum.Base, center, CHAIN_DISTANCE, x => !hurt.Contains(x));
            }
        }

        /// <summary>
        /// Everything in front of it burns
        /// </summary>
        private void Burn(Vector3 origin, Vector3 forward)
        {
            for (var i = 0; i < FLAMES; i++)
                EffectService.Fire(origin, Quaternion.Euler(0, Random.Range(-FIRE_ANGLE, FIRE_ANGLE) / 2, 0) * forward * (_range * FLAME_SPEED), .3f);

            var targets = CombatService.FindHostiles(TeamEnum.Base, transform.position, _range)
                .Where(x => Vector3.Angle(forward, Vector3.ProjectOnPlane(x.Center - origin, Vector3.up)) < FIRE_ANGLE);
            foreach (var target in targets.ToList())
                target.Hit(new Damage(_damage, DamageType.Fire, TeamEnum.Base, target.Center, forward, .5f));
        }
    }
}
