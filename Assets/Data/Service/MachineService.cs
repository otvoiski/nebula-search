using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.World;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Service
{
    /// <summary>
    /// Anything that the player builds. Each second it takes what it needs from the pipes around it and works.
    /// </summary>
    public class MachineService : MonoBehaviour, ISaveable
    {
        private const int MIN_CHARGE = 32;
        private const int FLUID_PER_SECOND = 20;
        private const int SOLID_PER_SECOND = 5;
        private const int MAX_FUEL = 5;
        private const int CYCLES_STORED = 3;
        private const float EXPLOSION_DAMAGE = 150f;
        private const float DEPOSIT_DISTANCE = 4f;
        private const int DEPOSIT_SPEED = 4;

        public MachineModel Type;

        public float ProcessTime;
        public int Buffer;

        /// <summary>
        /// Fuel of the generators, each one lasts the whole process time
        /// </summary>
        public int Amount;

        public int RecipeIndex;

        private readonly SortedDictionary<Material, int> _stored = new SortedDictionary<Material, int>();

        private StatusLightService[] _lights;
        private float _timer;

        /// <summary>
        /// Working now, and not only connected
        /// </summary>
        public bool IsWorking { get; set; }

        public IReadOnlyDictionary<Material, int> Stored => _stored;

        public HealthService Health { get; private set; }

        public RecipeModel Recipe
        {
            get
            {
                var recipes = Type.GetRecipes();
                return recipes[Mathf.Clamp(RecipeIndex, 0, recipes.Count - 1)];
            }
        }

        private bool IsStorage => Type.Category == CategoryItemEnum.Storage;

        // Other machines can change the lights before the Start of this one
        private void Awake()
        {
            _lights = GetComponentsInChildren<StatusLightService>(true);
        }

        private void OnEnable()
        {
            MachineGrid.Add(this);
        }

        private void OnDisable()
        {
            MachineGrid.Remove(this);
        }

        public void Start()
        {
            name = Type.Title;

            // It may have moved after it was created
            MachineGrid.Add(this);

            // Only here, because the preview of the build screen has no life
            Health = HealthService.Add(gameObject, Type.Health, TeamEnum.Base);
            Health.IsTarget = Type.IsTarget;
            Health.Died += _ => Explode();

            if (Type.Mines) ChooseOre();
        }

        /// <summary>
        /// Destroyed by the enemies, so nothing goes back to the player
        /// </summary>
        private void Explode()
        {
            // It hurts both sides
            if (Type.ExplosionRadius > 0)
            {
                CombatService.Explode(transform.position, Type.ExplosionRadius, EXPLOSION_DAMAGE, TeamEnum.Base);
                CombatService.Explode(transform.position, Type.ExplosionRadius, EXPLOSION_DAMAGE, TeamEnum.Enemy);
            }

            Destroy(gameObject);
        }

        private void FixedUpdate()
        {
            Buffer = Mathf.Clamp(Buffer, 0, Type.MaxBuffer);

            if (TimerRun.Run(1f, ref _timer))
                Work();
        }

        /// <summary>
        /// One second of work
        /// </summary>
        private void Work()
        {
            switch (Type.Category)
            {
                case CategoryItemEnum.Generator:
                    if (Type.Inputs.Count == 0)
                        CollectEnergy();
                    else
                        BurnFuel();
                    SetLights(IsWorking || Buffer >= Type.Power);
                    break;

                case CategoryItemEnum.Machine:
                    Charge();
                    Process();
                    SetLights(Buffer >= Type.Power);
                    break;

                case CategoryItemEnum.Defense:
                    // It's spent by each shot, and not by the time
                    if (Type.MaxBuffer > 0) Charge();
                    foreach (var item in Recipe.Inputs)
                        Take(item.Material, GetCapacity(item.Material));
                    SetLights(CanAttack);
                    break;

                case CategoryItemEnum.Storage:
                    Store();
                    SetLights(Buffer > 0 || _stored.Count > 0);
                    break;

                default:
                    SetLights(MachineGrid.GetNetwork(this).Machines.Any(x => x.HasSomethingFor(Type.Category)));
                    break;
            }
        }

        public void SetLights(bool isOn)
        {
            foreach (var item in _lights)
                item.SetOn(isOn);
        }

        #region Generator

        /// <summary>
        /// Energy without fuel
        /// </summary>
        private void CollectEnergy()
        {
            var power = Mathf.RoundToInt(Type.Power * (Type.NeedsSun ? GetSunLight() : 1));
            IsWorking = power > 0;
            Buffer = Mathf.Min(Buffer + power, Type.MaxBuffer);
        }

        private void BurnFuel()
        {
            if (Amount < MAX_FUEL)
            {
                foreach (var item in Type.Inputs)
                    Take(item.Material, item.Amount);

                if (HasAll(Type.Inputs))
                {
                    RemoveAll(Type.Inputs);
                    Amount++;
                }
            }

            if (ProcessTime <= 0 && Amount > 0)
            {
                Amount--;
                ProcessTime = Type.MaxProcessTime;

                // Water that is left by the hydrogen, for example
                foreach (var item in Recipe.Outputs)
                    SetStored(item.Material, Mathf.Min(GetStored(item.Material) + item.Amount, GetCapacity(item.Material)));
            }

            // The fuel isn't wasted while there is no place for the energy
            IsWorking = ProcessTime > 0 && Buffer < Type.MaxBuffer;
            if (!IsWorking) return;

            ProcessTime--;
            Buffer = Mathf.Min(Buffer + Type.Power, Type.MaxBuffer);
        }

        private static float GetSunLight()
        {
            return DayService.Instance == null ? 1 : DayService.Instance.SunLight;
        }

        #endregion Generator

        #region Machine

        /// <summary>
        /// Take the inputs, and make the outputs after the time of the recipe
        /// </summary>
        private void Process()
        {
            var recipe = Recipe;
            foreach (var item in recipe.Inputs)
                Take(item.Material, item.Amount * CYCLES_STORED);

            // There is nothing to dig in space
            var isInSpace = Type.Mines && ShipService.Instance != null && ShipService.Instance.IsInOrbit;
            IsWorking = !isInSpace && Buffer >= Type.Power && HasAll(recipe.Inputs) && recipe.Outputs.All(HasPlace);
            if (!IsWorking) return;

            Buffer -= Type.Power;
            var deposit = Type.Mines ? FindDeposit(recipe) : null;
            ProcessTime += deposit == null ? 1 : DEPOSIT_SPEED;
            if (ProcessTime < recipe.Time) return;

            ProcessTime = 0;
            RemoveAll(recipe.Inputs);
            foreach (var item in recipe.Outputs)
            {
                SetStored(item.Material, GetStored(item.Material) + item.Amount);
                deposit?.Extract(item.Amount);

                ObjectiveService.Report("produce", $"{item.Material}", item.Amount);
            }
            GameHandler.Progress.AddXp(1);
        }

        private ResourceNode FindDeposit(RecipeModel recipe)
        {
            return ResourceNode.FindNearest(transform.position, DEPOSIT_DISTANCE, recipe.Outputs[0].Material);
        }

        /// <summary>
        /// Start with the ore of the closest deposit
        /// </summary>
        private void ChooseOre()
        {
            var deposit = ResourceNode.FindNearest(transform.position, DEPOSIT_DISTANCE);
            if (deposit == null) return;

            var recipes = Type.GetRecipes();
            for (var i = 0; i < recipes.Count; i++)
                if (recipes[i].Outputs[0].Material == deposit.Material) RecipeIndex = i;
        }

        /// <summary>
        /// Change what the machine makes. What was inside goes to the player
        /// </summary>
        public void SetRecipe(int index)
        {
            var count = Type.GetRecipes().Count;
            RecipeIndex = (index + count) % count;
            ProcessTime = 0;

            foreach (var item in _stored.Keys.ToList())
                MoveToInventory(item, int.MaxValue);
        }

        /// <summary>
        /// Fill the energy from the generators and, when they aren't enough, from the batteries
        /// </summary>
        private void Charge()
        {
            var amount = Mathf.Max(Type.Power * 2, MIN_CHARGE);
            foreach (var network in MachineGrid.GetNetworks(this, CategoryItemEnum.Wire))
            {
                foreach (var machine in network.Machines)
                {
                    if (machine == this || !machine.GivesEnergy || IsStorage && machine.IsStorage) continue;

                    var energy = Mathf.Min(amount, machine.Buffer, Type.MaxBuffer - Buffer);
                    machine.Buffer -= energy;
                    Buffer += energy;
                }
            }
        }

        private bool GivesEnergy => Type.Category == CategoryItemEnum.Generator || IsStorage && Type.MaxBuffer > 0;

        #endregion Machine

        #region Defense

        public bool CanAttack => Buffer >= Type.Power && HasAll(Recipe.Inputs);

        /// <summary>
        /// Spend the energy and the ammo of one attack, or nothing when any of them is missing
        /// </summary>
        public bool TryAttack()
        {
            if (!CanAttack) return false;

            Buffer -= Type.Power;
            RemoveAll(Recipe.Inputs);
            return true;
        }

        #endregion Defense

        #region Storage

        private void Store()
        {
            IsWorking = false;

            if (Type.MaxBuffer > 0) Charge();

            foreach (var item in Type.Inputs.Where(x => x.Material != Material.Energy))
                Take(item.Material, GetCapacity(item.Material));

            if (!Type.StoresSolids) return;

            var materials = MachineGrid.GetNetworks(this, CategoryItemEnum.Transport)
                .SelectMany(x => x.Machines)
                .Where(x => !x.IsStorage)
                .SelectMany(x => x._stored.Keys.Where(y => !y.IsFluid() && x.GetAvailable(y) > 0))
                .Distinct()
                .ToList();
            foreach (var material in materials)
                Take(material, GetCapacity(material));
        }

        #endregion Storage

        #region Materials

        public int GetStored(Material material)
        {
            return _stored.TryGetValue(material, out var amount) ? amount : 0;
        }

        public void SetStored(Material material, int amount)
        {
            if (amount > 0)
                _stored[material] = amount;
            else
                _stored.Remove(material);
        }

        /// <summary>
        /// How much of the material fits, that is nothing when the machine doesn't use it
        /// </summary>
        public int GetCapacity(Material material)
        {
            if (material == Material.Energy) return 0;

            if (IsStorage)
                return Type.StoresSolids && !material.IsFluid() || Type.Inputs.Any(x => x.Material == material) ? Type.Capacity : 0;

            var amount = Recipe.Inputs.Concat(Recipe.Outputs)
                .Where(x => x.Material == material)
                .Sum(x => x.Amount);
            return amount == 0 ? 0 : Mathf.Max(amount * CYCLES_STORED, Type.Capacity);
        }

        private bool HasPlace(MachineModel.ResourcesToBuildObject item)
        {
            return GetStored(item.Material) + item.Amount <= GetCapacity(item.Material);
        }

        private bool HasAll(IEnumerable<MachineModel.ResourcesToBuildObject> items)
        {
            return items.All(x => GetStored(x.Material) >= x.Amount);
        }

        private void RemoveAll(IEnumerable<MachineModel.ResourcesToBuildObject> items)
        {
            foreach (var item in items)
                SetStored(item.Material, GetStored(item.Material) - item.Amount);
        }

        /// <summary>
        /// How much other machines can take: what was made here or stored here, and never what this one still needs
        /// </summary>
        public int GetAvailable(Material material)
        {
            if (IsStorage) return GetStored(material);
            if (Recipe.Outputs.All(x => x.Material != material)) return 0;

            var needed = Recipe.Inputs.Where(x => x.Material == material).Sum(x => x.Amount);
            return Mathf.Max(GetStored(material) - needed, 0);
        }

        private bool HasSomethingFor(CategoryItemEnum pipe)
        {
            if (pipe == CategoryItemEnum.Wire)
                return GivesEnergy && (Buffer > 0 || IsWorking);

            return _stored.Keys.Any(x => x.GetPipe() == pipe && GetAvailable(x) > 0);
        }

        /// <summary>
        /// Take the material from the pipes until there is this total
        /// </summary>
        private void Take(Material material, int total)
        {
            var missing = Mathf.Min(total - GetStored(material), material.IsFluid() ? FLUID_PER_SECOND : SOLID_PER_SECOND);
            if (missing <= 0) return;

            foreach (var network in MachineGrid.GetNetworks(this, material.GetPipe()))
            {
                foreach (var machine in network.Machines)
                {
                    if (machine == this || IsStorage && machine.IsStorage) continue;

                    var amount = Mathf.Min(missing, machine.GetAvailable(material));
                    if (amount <= 0) continue;

                    machine.SetStored(material, machine.GetStored(material) - amount);
                    SetStored(material, GetStored(material) + amount);

                    if (!material.IsFluid())
                        TransferEffectService.Play(material, network.FindPath(machine, this));

                    missing -= amount;
                    if (missing <= 0) return;
                }
            }
        }

        public int MoveToInventory(Material material, int max)
        {
            var amount = Mathf.Min(GetStored(material), max);
            SetStored(material, GetStored(material) - amount);
            GameHandler.Inventory.Add(material, amount);
            return amount;
        }

        public int MoveFromInventory(Material material, int max)
        {
            var amount = Mathf.Min(max, GameHandler.Inventory.GetAmount(material), GetCapacity(material) - GetStored(material));
            if (amount <= 0) return 0;

            GameHandler.Inventory.TryConsume(new[] { new MachineModel.ResourcesToBuildObject { Material = material, Amount = amount } });
            SetStored(material, GetStored(material) + amount);
            return amount;
        }

        /// <summary>
        /// Remove it from the map, and give back to the player its cost and what was inside
        /// </summary>
        public void Dismantle()
        {
            foreach (var item in Type.ResourcesToBuild)
                GameHandler.Inventory.Add(item.Material, item.Amount);

            foreach (var item in Type.Inputs.Where(x => x.Material != Material.Energy))
                GameHandler.Inventory.Add(item.Material, item.Amount * Amount);

            foreach (var item in _stored.Keys.ToList())
                MoveToInventory(item, int.MaxValue);

            Destroy(gameObject);
        }

        #endregion Materials

        #region Save

        public string SaveKey => "machine";

        public string Save()
        {
            return JsonUtility.ToJson(new SaveData
            {
                Recipe = RecipeIndex,
                Health = Health == null ? 1 : Health.Current / Health.Max,
                Stored = _stored.Select(x => new MachineModel.ResourcesToBuildObject { Material = x.Key, Amount = x.Value }).ToList()
            });
        }

        public void Load(string json)
        {
            var data = JsonUtility.FromJson<SaveData>(json);
            RecipeIndex = data.Recipe;
            Health.Restore(data.Health);

            _stored.Clear();
            foreach (var item in data.Stored)
                SetStored(item.Material, item.Amount);
        }

        [Serializable]
        private class SaveData
        {
            public int Recipe;
            public float Health;
            public List<MachineModel.ResourcesToBuildObject> Stored;
        }

        #endregion Save
    }
}
