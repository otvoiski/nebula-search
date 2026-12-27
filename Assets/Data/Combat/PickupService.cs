using System.Collections.Generic;
using System.Linq;
using Assets.Data.Util;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Something left by the enemies, that flies to the player when it's close
    /// </summary>
    public class PickupService : MonoBehaviour
    {
        private const float Life = 60f;
        private const float MagnetDistance = 2.4f;
        private const float TakeDistance = .45f;
        private const float HealthAmount = 25f;
        private const float AmmoPart = .2f;
        private const int Max = 60;

        private static readonly List<PickupService> _all = new List<PickupService>();

        private string _kind;
        private Material _material;
        private int _amount;
        private string _weapon;
        private float _age;
        private float _speed;
        private Vector3 _velocity;

        public static IReadOnlyList<PickupService> All => _all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            _all.Clear();
        }

        public static void DropHealth(Vector3 point)
        {
            Create("Health", point);
        }

        public static void DropAmmo(Vector3 point)
        {
            Create("Ammo", point);
        }

        public static void DropMaterial(Vector3 point, Material material, int amount)
        {
            var pickup = Create("Material", point);
            pickup._material = material;
            pickup._amount = amount;
        }

        public static void DropWeapon(Vector3 point, string id)
        {
            Create("Weapon", point)._weapon = id;
        }

        /// <summary>
        /// What an enemy leaves when it dies
        /// </summary>
        public static void DropFrom(EnemyModel enemy, Vector3 point)
        {
            var luck = Mathf.Clamp01(.1f + enemy.Cost * .035f);
            if (Random.value < luck) DropAmmo(point);
            if (Random.value < luck * .55f) DropHealth(point);
            if (Random.value < luck * 1.6f) DropMaterial(point, Material.Biomass, Mathf.Max(1, enemy.Cost / 3));
            if (!enemy.IsNest && Random.value < luck) DropMaterial(point, Material.AlienMeat, Mathf.Max(1, enemy.Cost / 4));
            if (Random.value < luck * .4f) DropMaterial(point, Material.EletronicParts, Random.Range(1, 3));

            if (enemy.IsElite) DropAmmo(point);
            if (enemy.IsNest)
            {
                DropAmmo(point);
                DropHealth(point);
                DropMaterial(point, Material.Uranium, 4);
                DropMaterial(point, Material.Ammo, 8);
            }

            if (!enemy.IsBoss) return;
            for (var i = 0; i < 4; i++) DropAmmo(point);
            for (var i = 0; i < 3; i++) DropHealth(point);
            DropMaterial(point, Material.Titanium, 10);
            DropMaterial(point, Material.Gold, 10);
        }

        private static PickupService Create(string kind, Vector3 point)
        {
            var pickup = CombatArt.Create(CombatHandler.Root, $"Pickup{kind}", CombatArt.GetMesh($"Pickup{kind}")).AddComponent<PickupService>();
            pickup._kind = kind;
            point.y = Mathf.Max(point.y, CombatService.FloorHeight + .2f);
            pickup.transform.position = point;

            var side = Random.insideUnitCircle * 2.2f;
            pickup._velocity = new Vector3(side.x, Random.Range(2.5f, 4.5f), side.y);
            if (_all.Count > Max) Destroy(_all.First(x => x._kind != "Weapon").gameObject);
            return pickup;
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
            _age += delta;
            transform.Rotate(0, 90 * delta, 0);

            var player = PlayerCombatService.Instance;
            var isFalling = _velocity != Vector3.zero;
            if (isFalling) Fall(delta);
            else if (player != null && !player.Health.IsDead) Follow(player, delta);

            // Shows that it's about to disappear. The weapons wait for the player
            if (_kind == "Weapon") return;
            if (_age > Life - 6) GetComponent<Renderer>().enabled = Mathf.Repeat(_age, .3f) < .2f;
            if (_age > Life) Destroy(gameObject);
        }

        private void Fall(float delta)
        {
            _velocity.y -= 12 * delta;
            var position = transform.position + _velocity * delta;
            if (position.y <= CombatService.FloorHeight)
            {
                position.y = CombatService.FloorHeight;
                _velocity = Vector3.zero;
            }
            transform.position = position;
        }

        private void Follow(PlayerCombatService player, float delta)
        {
            var target = player.transform.position;
            target.y = transform.position.y;
            var distance = Vector3.Distance(transform.position, target);

            if (distance < TakeDistance && Take(player))
            {
                Destroy(gameObject);
                return;
            }

            // What isn't needed stays on the floor
            _speed = distance < MagnetDistance && CanTake(player) ? _speed + delta * 25 : 0;
            transform.position = Vector3.MoveTowards(transform.position, target, _speed * delta);
        }

        private bool CanTake(PlayerCombatService player)
        {
            return _kind switch
            {
                "Health" => player.Health.Current < player.Health.Max,
                "Ammo" => player.Weapon.Weapons.Any(x => player.Weapon.GetAmmo(x.Id) < x.MaxAmmo),
                _ => true
            };
        }

        private bool Take(PlayerCombatService player)
        {
            if (!CanTake(player)) return false;

            switch (_kind)
            {
                case "Health":
                    player.Health.Heal(HealthAmount);
                    break;

                case "Ammo":
                    player.Weapon.AddAmmo(AmmoPart);
                    break;

                case "Material":
                    GameHandler.Inventory.Add(_material, _amount);
                    break;

                case "Weapon":
                    player.Weapon.Unlock(_weapon);
                    player.Weapon.Select(_weapon);
                    CombatHudService.Announce(Locale.Translate["Weapon"][_weapon].ToUpper(), Locale.Translate["Combat"]["NewWeapon"]);
                    CombatSound.Play("unlock");
                    return true;
            }

            CombatSound.Play("pickup", .6f);
            return true;
        }
    }
}
