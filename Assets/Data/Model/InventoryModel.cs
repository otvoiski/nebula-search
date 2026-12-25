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

        public int GetAmount(Material material)
        {
            return _items.TryGetValue(material, out var amount) ? amount : 0;
        }

        public void Add(Material material, int amount)
        {
            if (amount <= 0) return;

            _items[material] = GetAmount(material) + amount;
        }

        /// <summary>
        /// Remove all materials of the cost, or nothing when any of them is missing
        /// </summary>
        public bool TryConsume(IEnumerable<MachineModel.ResourcesToBuildObject> cost)
        {
            var total = cost
                .Where(x => x.Amount > 0)
                .GroupBy(x => x.Material)
                .ToDictionary(x => x.Key, x => x.Sum(item => item.Amount));

            if (total.Any(x => GetAmount(x.Key) < x.Value)) return false;

            foreach (var item in total)
            {
                _items[item.Key] -= item.Value;
                if (_items[item.Key] == 0)
                    _items.Remove(item.Key);
            }

            return true;
        }
    }
}
