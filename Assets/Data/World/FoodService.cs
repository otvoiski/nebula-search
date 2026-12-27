using System;
using System.Linq;
using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    /// <summary>
    /// Hunger of the player. It never kills: with hunger the health doesn't come back, and without any food the player is slow.
    /// The F key eats what is on the inventory
    /// </summary>
    public class FoodService : MonoBehaviour, ISaveable
    {
        public const float Max = 100;
        public const float HungryLevel = 25;

        private const float FullTime = 900;
        private const float FedLevel = 70;
        private const float FedHealing = 2;
        private const float WeakSpeed = .75f;

        /// <summary>
        /// Above this nobody eats, to not waste the food
        /// </summary>
        private const float FullLevel = 95;

        /// <summary>
        /// A new body doesn't come hungry
        /// </summary>
        private const float RespawnLevel = 50;

        /// <summary>
        /// What can be eaten, the best ones first
        /// </summary>
        private static readonly (Material Material, float Value, float Health)[] _foods =
        {
            (Material.Stew, 60, 30), (Material.Soup, 40, 0), (Material.Vegetable, 10, 0)
        };

        private PlayerHandler _player;
        private PlayerCombatService _combat;

        public static FoodService Instance { get; private set; }

        public float Current { get; private set; } = Max;

        public bool IsHungry => Current <= HungryLevel;

        public bool IsWeak => Current <= 0;

        /// <summary>
        /// Multiplies the health that comes back by itself
        /// </summary>
        public float Healing => IsHungry ? 0 : Current >= FedLevel ? FedHealing : 1;

        private void Awake()
        {
            Instance = this;
            _player = GetComponent<PlayerHandler>();
            _combat = GetComponent<PlayerCombatService>();
            _combat.Health.Died += OnDied;
        }

        private void Start()
        {
            SaveService.Register(this);
        }

        private void OnDestroy()
        {
            SaveService.Unregister(this);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_combat.Health.IsDead) return;

            Spend(Max / FullTime * Time.deltaTime);
            if (!ViewHandler.IsOpen && Input.GetKeyDown(KeyCode.F)) Eat();
        }

        /// <summary>
        /// Get hungrier, and warn when it starts to matter
        /// </summary>
        public void Spend(float amount)
        {
            var wasHungry = IsHungry;
            var wasWeak = IsWeak;
            Set(Current - amount);

            var locale = Locale.Translate["Food"];
            if (IsWeak && !wasWeak) CombatHudService.Announce(locale["Weak"], locale["WeakText"]);
            else if (IsHungry && !wasHungry)
                Toast.ShowToast(ToastType.Warning, locale["Hungry"], locale[_foods.Any(HasIt) ? "HungryEat" : "HungryNoFood"]);
        }

        /// <summary>
        /// Eat the best food that isn't wasted, or the smallest one
        /// </summary>
        public bool Eat()
        {
            var foods = _foods.Where(HasIt).ToList();
            if (_combat.Health.IsDead) return false;
            if (Current > FullLevel || foods.Count == 0)
            {
                Toast.ShowToast(ToastType.Info, Locale.Translate["Food"]["Title"], Locale.Translate["Food"][foods.Count == 0 ? "NoFood" : "Full"]);
                return false;
            }

            var index = foods.FindIndex(x => x.Value <= Max - Current);
            var food = foods[index < 0 ? foods.Count - 1 : index];
            GameHandler.Inventory.TryConsume(new[] { new MachineModel.ResourcesToBuildObject { Material = food.Material, Amount = 1 } });
            Set(Current + food.Value);
            _combat.Health.Heal(food.Health);
            Chips.Create($"Chip{Material.Biomass}", transform.position + Vector3.up * .5f, 3);
            CombatSound.Play("bite", .6f);
            return true;
        }

        /// <summary>
        /// Minutes until the player is empty, eating everything ready that is carried or stored on the ship
        /// </summary>
        public int GetMinutesOnBoard()
        {
            var ship = ShipService.Instance;
            var machines = MachineGrid.Machines.Where(x => ship.IsOnDeck(x.transform.position)).ToList();
            var total = Current + _foods.Sum(x => x.Value * (GameHandler.Inventory.GetAmount(x.Material) + machines.Sum(y => y.GetStored(x.Material))));
            return Mathf.FloorToInt(total * FullTime / Max / 60);
        }

        private static bool HasIt((Material Material, float Value, float Health) food) => GameHandler.Inventory.GetAmount(food.Material) > 0;

        private void Set(float value)
        {
            Current = Mathf.Clamp(value, 0, Max);
            _player.SpeedPart = IsWeak ? WeakSpeed : 1;
        }

        private void OnDied(Damage damage)
        {
            Set(Mathf.Max(Current, RespawnLevel));
        }

        #region Save

        [Serializable]
        private class Saved
        {
            public float Current;
        }

        public string SaveKey => "food";

        public string Save() => JsonUtility.ToJson(new Saved { Current = Current });

        public void Load(string json) => Set(JsonUtility.FromJson<Saved>(json).Current);

        #endregion Save
    }
}
