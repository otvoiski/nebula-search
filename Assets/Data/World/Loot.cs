using System.Collections.Generic;
using Assets.Data.Enum;

namespace Assets.Data.World
{
    /// <summary>
    /// What is inside of the crates. The dangerous regions have better ones
    /// </summary>
    public static class Loot
    {
        private static readonly (Material Material, int Min, int Max)[][] _tables =
        {
            new[] { (Material.Cable, 6, 12), (Material.Copper, 5, 10), (Material.Coal, 6, 12), (Material.EletronicParts, 2, 4), (Material.Iron, 4, 9), (Material.Pipe, 3, 6), (Material.Soup, 1, 2) },
            new[] { (Material.Steel, 4, 8), (Material.EletronicParts, 3, 6), (Material.Titanium, 3, 6), (Material.Sulfur, 4, 8), (Material.Ammo, 15, 30), (Material.Cable, 8, 16), (Material.Stew, 1, 2) },
            new[] { (Material.Gold, 3, 7), (Material.Titanium, 5, 9), (Material.EletronicParts, 5, 9), (Material.Uranium, 2, 5), (Material.Ammo, 25, 50), (Material.Diamond, 1, 3) },
            new[] { (Material.NebulaCrystal, 2, 5), (Material.Diamond, 2, 5), (Material.Uranium, 4, 8), (Material.Gold, 6, 12), (Material.Ammo, 40, 80), (Material.Titanium, 8, 14) }
        };

        public static List<KeyValuePair<Material, int>> Get(int seed, int danger)
        {
            var dice = new Dice(seed);
            var table = _tables[danger <= 1 ? 0 : danger <= 2 ? 1 : danger <= 3 ? 2 : 3];
            var items = new List<KeyValuePair<Material, int>>();
            var first = dice.Range(0, table.Length);
            for (var i = 0; i < 3; i++)
            {
                // Steps of 1 or more never repeat the same item in three draws
                var item = table[(first + i * 2) % table.Length];
                items.Add(new KeyValuePair<Material, int>(item.Material, dice.Range(item.Min, item.Max + 1)));
            }

            return items;
        }
    }
}
