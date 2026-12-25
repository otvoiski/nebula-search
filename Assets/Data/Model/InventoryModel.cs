using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;

namespace Assets.Data.Model
{
    /// <summary>
    /// Materials carried by the player
    /// </summary>
    public class InventoryModel
    {
        private readonly SortedDictionary<Material, int> _items = new SortedDictionary<Material, int>();

        public IEnumerable<KeyValuePair<Material, int>> Items => _items;

        public event Action Changed;

        public int GetAmount(Material material)
        {
            return _items.TryGetValue(material, out var amount) ? amount : 0;
        }

        public void Add(Material material, int amount)
        {
            if (amount <= 0) return;

            _items[material] = GetAmount(material) + amount;
            Changed?.Invoke();
        }

        /// <summary>
        /// Change everything, when a game is loaded
        /// </summary>
        public void Set(IEnumerable<KeyValuePair<Material, int>> items)
        {
            _items.Clear();
            foreach (var item in items.Where(x => x.Value > 0))
                _items[item.Key] = item.Value;
            Changed?.Invoke();
        }

        /// <summary>
        /// Check if there is enough of all materials of the cost
        /// </summary>
        public bool Has(IEnumerable<MachineModel.ResourcesToBuildObject> cost)
        {
            return GetTotal(cost).All(x => GetAmount(x.Key) >= x.Value);
        }

        /// <summary>
        /// Remove all materials of the cost, or nothing when any of them is missing
        /// </summary>
        public bool TryConsume(IEnumerable<MachineModel.ResourcesToBuildObject> cost)
        {
            if (!Has(cost)) return false;

            foreach (var item in GetTotal(cost))
            {
                _items[item.Key] -= item.Value;
                if (_items[item.Key] == 0)
                    _items.Remove(item.Key);
            }

            Changed?.Invoke();
            return true;
        }

        private static Dictionary<Material, int> GetTotal(IEnumerable<MachineModel.ResourcesToBuildObject> cost)
        {
            return cost
                .Where(x => x.Amount > 0)
                .GroupBy(x => x.Material)
                .ToDictionary(x => x.Key, x => x.Sum(item => item.Amount));
        }
    }
}
