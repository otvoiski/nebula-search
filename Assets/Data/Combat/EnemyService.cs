using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Life of one enemy: finds the player or the base, goes there, attacks, loses parts and is torn apart
    /// </summary>
    public class EnemyService : MonoBehaviour
    {
        private const float TargetTime = .4f;
        private const float ProbeTime = .12f;
        private const float ProbeDistance = .55f;
        private const float LeapTime = .55f;
        private const float BurnDamage = 9f;
        private const float RottenTime = .25f;

        // Each time this part of the health is lost, a piece of the body goes with it
        private const float LoosePart = .2f;
        private const float ArmorProtection = .55f;
        private const int MaxLarvas = 14;

        // The ones of the map only see until here, and give up far from their place
        private const float Sight = 8.5f;
        private const float AngrySight = 18f;
        private const float AngryTime = 8f;
        private const float DenDistance = 2.5f;

        private static readonly List<EnemyService> _all = new List<EnemyService>();

        public static IReadOnlyList<EnemyService> All => _all;

        /// <summary>
        /// Enemy and the last hit
        /// </summary>
        public static event Action<EnemyService, Damage> Killed;

        private HealthService _target;
        private HealthService _blocker;
        private float _targetTimer;
        private float _probeTimer;
        private float _side = 1;
        private Vector3 _way;
        private Vector3 _push;

        private float _cooldown;
        private float _windup;
        private EnemyAttackEnum _attack;
        private Vector3 _aim;

        private float _leap;
        private Vector3 _leapStart;

        private float _burning;
        private float _burnTimer;
        private float _lost;
        private int _turn;
        private float _angry;

        public EnemyModel Type { get; private set; }
        public HealthService Health { get; private set; }
        public EnemyBody Body { get; private set; }
        /// <summary>
        /// Place that it guards. Without one, it goes to the player and the base from anywhere
        /// </summary>
        public Vector3? Den { get; set; }

        public bool IsBurning => _burning > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            _all.Clear();
            Killed = null;
        }

        /// <summary>
        /// Put an enemy on the map. The strength multiplies its health, and the elite ones are bigger and red
        /// </summary>
        public static EnemyService Create(string id, Vector3 position, float strength = 1f, bool isElite = false)
        {
            var type = EnemyModel.Get(id);
            if (isElite) type = type.CreateElite();
            position.y = CombatService.FloorHeight;

            var item = new GameObject(id);
            item.transform.SetParent(CombatHandler.Root, false);
            item.transform.position = position;

            var enemy = item.AddComponent<EnemyService>();
            enemy.Type = type;
            enemy.Body = EnemyBody.Create(item.transform, id, type.Scale, isElite);
            enemy.Body.transform.localPosition = Vector3.up * type.Flight;
            enemy._cooldown = Random.Range(.2f, 1f);

            // Taller than the small ones, because the shots go straight at the height of the weapon
            var capsule = item.AddComponent<CapsuleCollider>();
            capsule.radius = type.Radius;
            capsule.height = Mathf.Max(type.Height + type.Flight, .95f);
            capsule.center = Vector3.up * (capsule.height / 2);

            enemy.Health = HealthService.Add(item, type.Health * strength, TeamEnum.Enemy);
            enemy.Health.Radius = type.Radius;
            enemy.Health.CenterHeight = type.Flight + type.Height * .5f;
            enemy.Health.Damaged += enemy.OnDamaged;
            enemy.Health.Died += enemy.OnDied;
            enemy.UpdateArmor();
            return enemy;
        }

        private void OnEnable()
        {
            _all.Add(this);
        }

        private void OnDisable()
        {
            _all.Remove(this);
        }

        private void Update()
        {
            var delta = Time.deltaTime;

            Burn(delta);
            if (Health.IsDead) return;

            _angry -= delta;
            FindTarget(delta);
            _cooldown -= delta;
            _push = Vector3.MoveTowards(_push, Vector3.zero, delta * 16);

            if (_leap > 0) Leap(delta);
            else if (_windup > 0) WindUp(delta);
            else if (CanAttack()) StartAttack();
            else Walk(delta);

            MoveAway(delta);
            Place();
        }

        #region Movement

        private void FindTarget(float delta)
        {
            _targetTimer -= delta;
            if (_targetTimer > 0 && _target != null && !_target.IsDead) return;
            _targetTimer = TargetTime * Random.Range(.8f, 1.2f);

            var sight = Den == null ? float.MaxValue : _angry > 0 ? AngrySight : Sight;
            _target = CombatService.FindClosestHostile(TeamEnum.Enemy, transform.position, sight, x => x.IsTarget);

            // The player tastes better than the machines
            var player = PlayerCombatService.Instance;
            if (player != null && !player.Health.IsDead && _target != null &&
                GetDistance(player.Health) < GetDistance(_target) * 1.6f + 1.5f)
                _target = player.Health;
        }

        private float GetDistance(HealthService target)
        {
            return Mathf.Max(0, CombatService.GetDistance(transform.position, target) - Type.Radius);
        }

        private void Walk(float delta)
        {
            var speed = Type.Speed * Mathf.Lerp(.35f, 1, Body.Legs);
            if (_burning > 0) speed *= 1.3f;
            if (Type.IsBoss && IsFurious) speed *= 1.5f;

            var direction = GetDirection();
            if (Type.Flight <= 0) direction = AvoidObstacles(direction, delta);
            direction.y = 0;
            direction = Vector3.ClampMagnitude(direction, 1);

            var step = direction * speed + _push;
            transform.position += step * delta;
            Body.Speed = direction.magnitude * speed;
            Body.Attack = Mathf.MoveTowards(Body.Attack, 0, delta * 5);
            Turn(direction.sqrMagnitude > .05f ? direction : GetAim(), delta);
        }

        /// <summary>
        /// The ones that shoot stay far, and the others go to the target
        /// </summary>
        private Vector3 GetDirection()
        {
            if (_target == null) return Den == null ? Vector3.zero : Guard(Den.Value);

            // On fire there is no plan
            if (_burning > 0 && !Type.IsBoss) return Quaternion.Euler(0, Mathf.Sin(Time.time * 3 + _side * 7) * 80, 0) * GetAim();

            var distance = GetDistance(_target);
            var aim = GetAim();
            switch (Type.Attack)
            {
                case EnemyAttackEnum.Spit when CanSpit:
                case EnemyAttackEnum.Birth:
                    if (distance < Type.Range * .5f) return -aim * .8f;
                    return distance < Type.Range * .85f ? Vector3.Cross(Vector3.up, aim) * (_side * .4f) : aim;

                case EnemyAttackEnum.Sting:
                    if (distance < Type.Range * .45f) return -aim;
                    return distance < Type.Range * .9f ? Vector3.Cross(Vector3.up, aim) * (_side * .8f) : aim;

                default:
                    return distance < Type.Radius * .3f ? Vector3.zero : aim;
            }
        }

        /// <summary>
        /// Walk slowly around the place
        /// </summary>
        private Vector3 Guard(Vector3 den)
        {
            var offset = den - transform.position;
            offset.y = 0;
            if (offset.magnitude > DenDistance) return offset.normalized * .7f;

            var turn = Time.time * .25f + _side * 3 + Type.Radius * 40 + den.x;
            return Mathf.Sin(turn * 2.3f) > 0 ? new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * .3f : Vector3.zero;
        }

        private Vector3 GetAim()
        {
            if (_target == null) return transform.forward;
            var aim = _target.transform.position - transform.position;
            aim.y = 0;
            return aim.sqrMagnitude > .0001f ? aim.normalized : transform.forward;
        }

        /// <summary>
        /// Walk beside what is on the way, or attack it when it's of the base
        /// </summary>
        private Vector3 AvoidObstacles(Vector3 direction, float delta)
        {
            if (direction == Vector3.zero) return direction;

            _probeTimer -= delta;
            if (_probeTimer > 0) return _way == Vector3.zero ? direction : _way;
            _probeTimer = ProbeTime * Random.Range(.8f, 1.2f);

            _blocker = null;
            _way = Vector3.zero;
            if (!IsBlocked(direction, out var blocker)) return direction;

            if (blocker != null && HealthService.IsHostile(TeamEnum.Enemy, blocker.Team)) _blocker = blocker;
            foreach (var angle in new[] { 50, -50, 90, -90, 130, -130 })
            {
                var way = Quaternion.Euler(0, angle * _side, 0) * direction;
                if (IsBlocked(way, out _)) continue;

                // Keep the same side, or it would stay going and coming back
                _side = Mathf.Sign(angle * _side);
                return _way = way;
            }
            return _way = -direction * .5f;
        }

        private bool IsBlocked(Vector3 direction, out HealthService blocker)
        {
            blocker = null;
            var origin = transform.position + Vector3.up * .45f;
            foreach (var hit in Physics.SphereCastAll(origin, Type.Radius * .7f, direction, ProbeDistance + Type.Radius * .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > .7f && hit.distance > 0) continue;

                var health = hit.collider.GetComponentInParent<HealthService>();
                if (health != null && (health.Team == TeamEnum.Enemy || health == _target)) continue;
                if (health == null && hit.collider.bounds.max.y < CombatService.FloorHeight + .25f) continue;

                blocker = health;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Nobody stays inside of another one nor of the player. The small ones give way
        /// </summary>
        private void MoveAway(float delta)
        {
            if (_leap > 0) return;

            var away = Vector3.zero;
            foreach (var other in _all)
            {
                if (other == this || other._leap > 0 || (other.Type.Flight > 0) != (Type.Flight > 0)) continue;

                var part = other.Type.Weight / (other.Type.Weight + Type.Weight);
                away += GetOverlap(other.transform.position, Type.Radius + other.Type.Radius + .05f) * part;
            }

            var player = PlayerCombatService.Instance;
            if (player != null && !player.Health.IsDead && Type.Flight <= 0)
                away += GetOverlap(player.transform.position, Type.Radius + player.Health.Radius);

            transform.position += Vector3.ClampMagnitude(away, delta * 7);
        }

        private Vector3 GetOverlap(Vector3 other, float space)
        {
            var offset = transform.position - other;
            offset.y = 0;
            var distance = offset.magnitude;
            if (distance >= space) return Vector3.zero;

            var side = distance > .01f ? offset / distance : new Vector3(Random.value - .5f, 0, Random.value - .5f).normalized;
            return side * (space - distance);
        }

        private void Turn(Vector3 direction, float delta)
        {
            if (direction.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), delta * (Type.IsBoss ? 160 : 420));
        }

        private void Place()
        {
            var position = transform.position;
            position.y = CombatService.FloorHeight + (_leap > 0 ? Mathf.Sin((1 - _leap / LeapTime) * Mathf.PI) * 1.1f : 0);
            transform.position = position;

            if (Type.Flight > 0)
                Body.transform.localPosition = Vector3.up * (Type.Flight + Mathf.Sin(Time.time * 3 + _side) * .08f);
        }

        #endregion Movement

        #region Attack

        private bool CanSpit => Body.Has("Sac");
        private bool IsFurious => Health.Current < Health.Max * .45f;

        private bool CanAttack()
        {
            if (_cooldown > 0) return false;

            // Something of the base is closing the way
            if (_blocker != null && !_blocker.IsDead && Type.Attack != EnemyAttackEnum.Burst && GetDistance(_blocker) < .5f)
            {
                _target = _blocker;
                return true;
            }

            if (_target == null) return false;
            var distance = GetDistance(_target);
            if (Type.IsBoss) return distance < 9;
            if (Type.Attack == EnemyAttackEnum.Spit && !CanSpit) return distance < .5f;
            return distance < Type.Range;
        }

        private void StartAttack()
        {
            _attack = GetAttack();
            _windup = Type.Windup;
            _aim = _target.transform.position;
            if (Type.IsBoss && IsFurious) _windup *= .6f;

            if (_attack == EnemyAttackEnum.Burst) Body.Flash(.1f);
            if (_attack != EnemyAttackEnum.Bite) CombatSound.Play(Type.Weight > 3 ? "roar" : "growl", transform.position, .6f);
        }

        private EnemyAttackEnum GetAttack()
        {
            var distance = GetDistance(_target);
            if (Type.Attack == EnemyAttackEnum.Leap && distance < .5f) return EnemyAttackEnum.Bite;
            if (Type.Attack == EnemyAttackEnum.Spit && !CanSpit) return EnemyAttackEnum.Bite;
            if (!Type.IsBoss) return Type.Attack;

            // The boss changes the attack each time
            if (distance < Type.Range) return EnemyAttackEnum.Slam;
            return _turn++ % 3 == 2 ? EnemyAttackEnum.Birth : CanSpit ? EnemyAttackEnum.Spit : EnemyAttackEnum.Leap;
        }

        private void WindUp(float delta)
        {
            _windup -= delta;
            var part = 1 - Mathf.Clamp01(_windup / Type.Windup);

            // The arms go up before the hit
            Body.Speed = 0;
            Body.Attack = part;
            transform.position += _push * delta;
            Turn(GetAim(), delta);

            if (_attack == EnemyAttackEnum.Burst)
            {
                Body.Swelling = part;
                if (Mathf.Repeat(_windup, .18f) < .09f) Body.Flash(.06f);
            }

            if (_windup > 0) return;
            _cooldown = Type.Cooldown * Random.Range(.8f, 1.2f) * (Type.IsBoss && IsFurious ? .55f : 1);
            if (_target != null) Attack();
        }

        private void Attack()
        {
            var origin = transform.position + Vector3.up * (Type.Flight + Type.Height * .7f) + transform.forward * Type.Radius;
            switch (_attack)
            {
                case EnemyAttackEnum.Bite:
                    if (GetDistance(_target) < .6f) Hit(_target, Type.Damage);
                    CombatSound.Play("bite", transform.position, .5f);
                    break;

                case EnemyAttackEnum.Leap:
                    _leap = LeapTime;
                    _leapStart = transform.position;

                    // Falls on the player, and not after
                    var offset = _aim - _leapStart;
                    offset.y = 0;
                    _aim = _leapStart + Vector3.ClampMagnitude(offset, 5.5f);
                    break;

                case EnemyAttackEnum.Spit:
                    Spit(origin);
                    break;

                case EnemyAttackEnum.Burst:
                    Health.Hit(new Damage(Health.Max * 10, DamageType.Acid, TeamEnum.Player, Health.Center, Vector3.up, 3));
                    break;

                case EnemyAttackEnum.Sting:
                    ProjectileService.Shoot("Sting", origin, _target.Center - origin, 8.5f, CreateDamage(origin, Type.Damage, DamageType.Bullet));
                    CombatSound.Play("sting", transform.position, .5f);
                    break;

                case EnemyAttackEnum.Slam:
                    var point = transform.position + transform.forward * (Type.Radius + .5f);
                    CombatService.Explode(point + Vector3.up * .1f, Type.IsBoss ? 2.3f : 1.5f, Type.Damage, TeamEnum.Enemy, DamageType.Melee, 6);
                    break;

                case EnemyAttackEnum.Birth:
                    if (Type.IsNest) GiveBirth("Crawler", 2);
                    else GiveBirth(Type.IsBoss ? "Crawler" : "Larva", Type.IsBoss ? 4 : 3);
                    break;
            }
        }

        private void Spit(Vector3 origin)
        {
            var shots = Type.IsBoss ? IsFurious ? 9 : 6 : 1;
            for (var i = 0; i < shots; i++)
            {
                var side = Random.insideUnitCircle * (shots > 1 ? 2.4f : .3f);
                var target = _target.transform.position + new Vector3(side.x, 0, side.y);
                target.y = CombatService.FloorHeight;
                var damage = CreateDamage(origin, Type.IsBoss ? 12 : Type.Damage, DamageType.Acid);
                ProjectileService.Lob("Glob", origin, target, .75f + Random.Range(0, shots * .04f), damage, .55f, true);
            }
            CombatSound.Play("spit", transform.position, .7f);
        }

        private void GiveBirth(string id, int amount)
        {
            if (_all.Count(x => x.Type.Id == id) >= MaxLarvas) return;

            var origin = transform.position - transform.forward * (Type.Radius + .3f);
            for (var i = 0; i < amount; i++)
            {
                var side = Random.insideUnitCircle * .5f;
                Create(id, origin + new Vector3(side.x, 0, side.y)).Den = Den;
            }
            GoreService.Spray(origin + Vector3.up * .4f, -transform.forward, 26, 3);
            GoreService.Pool(origin, .5f, "blood");
            CombatSound.Play("burst", origin, .6f);
        }

        private void Leap(float delta)
        {
            _leap -= delta;
            var part = 1 - Mathf.Clamp01(_leap / LeapTime);
            var position = Vector3.Lerp(_leapStart, _aim, part);
            position.y = transform.position.y;
            transform.position = position;
            Body.Attack = 1 - part;

            if (_leap > 0) return;
            foreach (var health in CombatService.FindHostiles(TeamEnum.Enemy, transform.position, Type.Radius + .35f))
                Hit(health, Type.Damage);
            if (Type.IsBoss) CombatService.Explode(transform.position, 2f, Type.Damage, TeamEnum.Enemy, DamageType.Melee, 6);
            CombatSound.Play("bite", transform.position, .6f);
        }

        private void Hit(HealthService target, float amount)
        {
            target.Hit(CreateDamage(target.Center, amount, DamageType.Melee));
        }

        private Damage CreateDamage(Vector3 point, float amount, DamageType type)
        {
            return new Damage(amount, type, TeamEnum.Enemy, point, GetAim(), 2);
        }

        #endregion Attack

        #region Damage

        public void SetOnFire(float time)
        {
            _burning = Mathf.Max(_burning, time);
        }

        private void Burn(float delta)
        {
            if (_burning <= 0) return;
            _burning -= delta;

            if (Random.value < delta * 24)
            {
                var side = Random.insideUnitCircle * Type.Radius;
                EffectService.Fire(transform.position + new Vector3(side.x, Type.Flight + Random.value * Type.Height, side.y), Vector3.up, .16f + Type.Radius * .2f);
            }

            _burnTimer += delta;
            if (_burnTimer < RottenTime) return;
            _burnTimer = 0;
            Health.Hit(new Damage(BurnDamage * RottenTime, DamageType.Fire, TeamEnum.Player, Health.Center, Vector3.up, .3f));
        }

        private void UpdateArmor()
        {
            Health.DamageTaken = Body.Has("Armor") ? ArmorProtection : 1;
        }

        private void OnDamaged(Damage damage)
        {
            if (damage.Type == DamageType.Fire)
            {
                if (_burning <= 0) SetOnFire(2.5f);
            }
            else
            {
                Body.Flash();
                _push += new Vector3(damage.Direction.x, 0, damage.Direction.z) * (damage.Force * 1.1f / Type.Weight);
                _push = Vector3.ClampMagnitude(_push, 9);
                GoreService.Spray(damage.Point, damage.Direction, Mathf.Clamp(Mathf.RoundToInt(damage.Amount * .35f), 2, 16), 2 + damage.Force, Type.Blood);
                CombatSound.Play("hit", transform.position, .4f);
            }

            _angry = AngryTime;
            _targetTimer = Mathf.Min(_targetTimer, .1f);

            _lost += damage.Amount;
            if (Health.IsDead) return;

            // A strong hit can take more than one piece
            var part = Health.Max * (Type.IsBoss ? .07f : LoosePart);
            for (var i = 0; i < 3 && _lost >= part; i++)
            {
                _lost -= part;
                LosePart(damage);
            }
        }

        private void LosePart(Damage damage)
        {
            var part = Body.TakeLoose(out var moves);
            if (part == null) return;

            var velocity = damage.Direction * (2 + damage.Force) + Random.insideUnitSphere * 2;
            velocity.y = Random.Range(3f, 5.5f);
            var isArmor = moves == "Armor";
            GoreService.Throw(part, velocity, .06f * Type.Scale, isArmor ? 0 : 3, Type.Blood);

            if (isArmor)
            {
                EffectService.Sparks(part.position, damage.Direction, 14);
                CombatSound.Play("metal", part.position, .7f);
                UpdateArmor();
                return;
            }

            GoreService.Spray(part.position, damage.Direction + Vector3.up, 16, 3, moves == "Sac" ? "acid" : Type.Blood);
            CombatSound.Play("gib", part.position, .6f);

            if (moves == "Sac") AcidPool.Create(transform.position, .7f, TeamEnum.Player);
        }

        private void OnDied(Damage damage)
        {
            var center = Health.Center;
            _all.Remove(this);

            GoreService.TearApart(Body, damage, Type.Chunks, Type.Blood);
            CombatSound.Play("gib", center, 1);
            CombatSound.Play("scream", center, Type.Weight > 3 ? .9f : .4f);
            CombatCamera.Shake(center, .015f * Type.Chunks);

            // First out of the list and without collider, or the explosion would find it again
            GetComponent<Collider>().enabled = false;
            switch (Type.Attack)
            {
                case EnemyAttackEnum.Burst:
                    CombatService.ExplodeAll(center, 2.1f, Type.Damage, DamageType.Acid, 5);
                    AcidPool.Create(transform.position, 1.1f, TeamEnum.Enemy);
                    break;

                case EnemyAttackEnum.Birth:
                    CombatService.ExplodeAll(center, 1.6f, 15, DamageType.Acid, 3);
                    GiveBirth("Larva", 6);
                    break;

                case EnemyAttackEnum.Boss:
                    CombatService.ExplodeAll(center, 4f, 60, DamageType.Explosion, 8);
                    GoreService.Pool(center, 2.4f, "blood");
                    break;
            }

            Killed?.Invoke(this, damage);
            Destroy(gameObject);
        }

        #endregion Damage
    }
}
