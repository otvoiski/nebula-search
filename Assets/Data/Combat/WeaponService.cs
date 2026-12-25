using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Weapons carried by the player, their ammo and their shots
    /// </summary>
    public class WeaponService : MonoBehaviour
    {
        /// <summary>
        /// The shots go straight on this height above the floor
        /// </summary>
        public const float ShotHeight = .42f;

        /// <summary>
        /// What one second of shots makes the alert grow. The saw is silent
        /// </summary>
        private const float Noise = .006f;

        private const float GrenadeRadius = 2.1f;
        private const float BurnTime = 3.5f;
        private const float ReloadPart = .25f;

        private readonly Dictionary<string, int> _ammo = new Dictionary<string, int>();
        private Transform _hand;
        private MeshFilter _model;
        private float _delay;
        private float _recoil;

        public event Action Changed;

        public WeaponModel Current { get; private set; }

        /// <summary>
        /// The ones that the player already has, in the order of the keys
        /// </summary>
        public IEnumerable<WeaponModel> Weapons => WeaponModel.All.Where(x => _ammo.ContainsKey(x.Id));

        private void Awake()
        {
            // The model of the player has its size, and the root doesn't have the same one
            _hand = new GameObject("Hand").transform;
            _hand.SetParent(transform, false);
            _hand.localPosition = new Vector3(.52f, -.06f, .30f);
            _hand.localScale = Vector3.one * 2.1f;
            _model = CombatArt.Create(_hand, "Weapon", null).GetComponent<MeshFilter>();

            foreach (var weapon in WeaponModel.All.Where(x => x.Wave == 0))
                _ammo[weapon.Id] = weapon.MaxAmmo;
            Select(WeaponModel.All[0].Id);
        }

        private void Update()
        {
            _delay -= Time.deltaTime;
            _recoil = Mathf.MoveTowards(_recoil, 0, Time.deltaTime * 5);
            _model.transform.localPosition = Vector3.back * (_recoil * .12f);
        }

        public bool Has(string id)
        {
            return _ammo.ContainsKey(id);
        }

        public int GetAmmo(string id)
        {
            return _ammo.TryGetValue(id, out var amount) ? amount : 0;
        }

        /// <summary>
        /// Used by the saved game too
        /// </summary>
        public void SetAmmo(string id, int amount)
        {
            _ammo[id] = Mathf.Clamp(amount, 0, WeaponModel.Get(id).MaxAmmo);
            Changed?.Invoke();
        }

        /// <summary>
        /// Forget the weapons, before the ones of a saved game
        /// </summary>
        public void Clear()
        {
            _ammo.Clear();
        }

        /// <summary>
        /// Receive a weapon with all its ammo
        /// </summary>
        public void Unlock(string id)
        {
            SetAmmo(id, WeaponModel.Get(id).MaxAmmo);
        }

        public bool Select(string id)
        {
            if (!Has(id)) return false;

            Current = WeaponModel.Get(id);
            _model.sharedMesh = CombatArt.GetMesh(id);
            _delay = Mathf.Max(_delay, .1f);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Next or previous weapon
        /// </summary>
        public void SelectNext(int side)
        {
            var weapons = Weapons.ToList();
            var index = weapons.IndexOf(Current) + side;
            Select(weapons[(index + weapons.Count) % weapons.Count].Id);
        }

        /// <summary>
        /// Give this part of the ammo to all weapons
        /// </summary>
        public void AddAmmo(float part)
        {
            foreach (var weapon in Weapons.Where(x => x.MaxAmmo > 0).ToList())
                SetAmmo(weapon.Id, GetAmmo(weapon.Id) + Mathf.CeilToInt(weapon.MaxAmmo * part));
        }

        /// <summary>
        /// Change one ammo of the inventory for shots of this weapon
        /// </summary>
        public bool Reload()
        {
            if (Current.MaxAmmo == 0 || GetAmmo(Current.Id) >= Current.MaxAmmo || GameHandler.Inventory == null) return false;

            var cost = new[] { new Model.MachineModel.ResourcesToBuildObject { Material = Enum.Material.Ammo, Amount = 1 } };
            if (!GameHandler.Inventory.TryConsume(cost)) return false;

            SetAmmo(Current.Id, GetAmmo(Current.Id) + Mathf.CeilToInt(Current.MaxAmmo * ReloadPart));
            CombatSound.Play("pickup", .7f);
            return true;
        }

        /// <summary>
        /// Shoot to the target. Returns false while waiting for the next shot or without ammo
        /// </summary>
        public bool Shoot(Vector3 target)
        {
            if (_delay > 0) return false;

            if (Current.MaxAmmo > 0 && GetAmmo(Current.Id) <= 0)
            {
                _delay = .35f;
                CombatSound.Play("empty", .7f);
                return false;
            }

            var origin = transform.position;
            origin.y = CombatService.FloorHeight + ShotHeight;
            var direction = target - origin;
            direction.y = 0;
            direction = direction.sqrMagnitude > .01f ? direction.normalized : transform.forward;
            var muzzle = origin + direction * .5f + Vector3.Cross(Vector3.up, direction) * .2f;

            _delay = Current.Delay;
            _recoil = 1;
            if (Current.Shot != WeaponShotEnum.Blade) AlertService.Noise(Noise * Current.Delay);
            if (Current.MaxAmmo > 0) SetAmmo(Current.Id, GetAmmo(Current.Id) - 1);

            switch (Current.Shot)
            {
                case WeaponShotEnum.Bullet:
                    ShootBullets(origin, muzzle, direction);
                    break;

                case WeaponShotEnum.Pierce:
                    Pierce(origin, muzzle, direction);
                    break;

                case WeaponShotEnum.Grenade:
                    var damage = new Damage(Current.Damage, Current.Type, TeamEnum.Player, muzzle, direction, Current.Force);
                    var distance = Mathf.Clamp(Vector3.Distance(origin, target), 1.2f, Current.Range);
                    var end = origin + direction * distance;
                    end.y = CombatService.FloorHeight;
                    ProjectileService.Lob("Grenade", muzzle, end, .25f + distance * .055f, damage, GrenadeRadius).WithFuse(.5f + distance * .06f);
                    EffectService.Muzzle(muzzle, direction, .3f);
                    break;

                case WeaponShotEnum.Flame:
                    Burn(origin, muzzle, direction);
                    break;

                case WeaponShotEnum.Blade:
                    Cut(origin, muzzle, direction);
                    break;
            }

            CombatSound.Play(Current.Id.ToLower(), Current.Shot == WeaponShotEnum.Flame || Current.Shot == WeaponShotEnum.Blade ? .45f : .8f);
            CombatCamera.Shake(transform.position, Current.Shake);
            return true;
        }

        private void ShootBullets(Vector3 origin, Vector3 muzzle, Vector3 direction)
        {
            for (var i = 0; i < Current.Pellets; i++)
            {
                var way = Quaternion.Euler(0, Random.Range(-Current.Spread, Current.Spread), 0) * direction;
                var range = Current.Range * Random.Range(.9f, 1);
                var end = CombatService.Shoot(origin, way, range, Current.Damage, TeamEnum.Player, out var target, Current.Type, Current.Force);

                EffectService.Tracer(muzzle, end, Current.Color, Current.Pellets > 1 ? .035f : .055f);
                if (target == null && (end - origin).magnitude < range - .1f) EffectService.Sparks(end, -way, 5, Current.Color == "plasma");
            }

            EffectService.Muzzle(muzzle, direction, Current.Pellets > 1 ? .4f : .22f, Current.Color == "plasma");
            if (Current.MaxAmmo > 0) EffectService.Shell(muzzle - direction * .3f, Vector3.Cross(Vector3.up, direction));
        }

        /// <summary>
        /// Goes through everyone on the line
        /// </summary>
        private void Pierce(Vector3 origin, Vector3 muzzle, Vector3 direction)
        {
            foreach (var health in CombatService.FindHostiles(TeamEnum.Player, origin, Current.Range))
            {
                var offset = health.transform.position - origin;
                offset.y = 0;
                var along = Vector3.Dot(offset, direction);
                if (along < 0 || (offset - direction * along).magnitude > health.Radius + .2f) continue;

                health.Hit(new Damage(Current.Damage, Current.Type, TeamEnum.Player, health.Center, direction, Current.Force));
            }

            var end = muzzle + direction * Current.Range;
            EffectService.Tracer(muzzle, end, "plasma_light", .14f, .22f);
            EffectService.Bolt(muzzle, end);
            EffectService.Bolt(muzzle, end);
            EffectService.Muzzle(muzzle, direction, .5f, true);
        }

        private void Burn(Vector3 origin, Vector3 muzzle, Vector3 direction)
        {
            for (var i = 0; i < 3; i++)
            {
                var way = Quaternion.Euler(0, Random.Range(-Current.Spread, Current.Spread) * .6f, 0) * direction;
                EffectService.Fire(muzzle + direction * .1f, way * Random.Range(7f, 10f), .3f, .5f);
            }
            if (Random.value < .3f) EffectService.Light(muzzle + direction, new Color(1, .55f, .2f), 4, 2.5f, .15f);

            foreach (var health in FindInFront(origin, direction, Current.Range, Current.Spread + 8))
            {
                health.Hit(new Damage(Current.Damage, Current.Type, TeamEnum.Player, health.Center, direction, Current.Force));
                if (!health.IsDead && health.TryGetComponent<EnemyService>(out var enemy)) enemy.SetOnFire(BurnTime);
            }
        }

        private void Cut(Vector3 origin, Vector3 muzzle, Vector3 direction)
        {
            foreach (var health in FindInFront(origin, direction, Current.Range, 55))
            {
                health.Hit(new Damage(Current.Damage, Current.Type, TeamEnum.Player, health.Center, direction, Current.Force));

                // The blood of the saw also goes back to the player
                GoreService.Spray(health.Center, -direction + Vector3.up, 4, 3);
                EffectService.Sparks(muzzle + direction * .4f, -direction, 2);
            }
        }

        private static IEnumerable<HealthService> FindInFront(Vector3 origin, Vector3 direction, float range, float angle)
        {
            return CombatService.FindHostiles(TeamEnum.Player, origin, range).Where(x =>
            {
                var offset = x.transform.position - origin;
                offset.y = 0;
                return offset.magnitude < x.Radius + .4f || Vector3.Angle(direction, offset) < angle;
            });
        }
    }
}
