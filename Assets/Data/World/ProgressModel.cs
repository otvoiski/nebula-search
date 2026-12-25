using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Experience of the player and everything that was done
    /// </summary>
    public class ProgressModel
    {
        private const int Factor = 4;

        private readonly Dictionary<string, int> _totals = new Dictionary<string, int>();

        public int Xp { get; private set; }

        /// <summary>
        /// Multiplies the experience that comes, changed by the events
        /// </summary>
        public int XpBonus { get; set; } = 1;

        public IReadOnlyDictionary<string, int> Totals => _totals;

        public int Level => GetLevel(Xp);

        /// <summary>
        /// Experience since the start of this level, and how much the level has
        /// </summary>
        public int LevelXp => Xp - (Level == 1 ? 0 : GetXp(Level));
        public int LevelSize => GetXp(Level + 1) - (Level == 1 ? 0 : GetXp(Level));

        /// <summary>
        /// Each level collects 8% faster
        /// </summary>
        public float CollectSpeed => 1 + (Level - 1) * .08f;

        /// <summary>
        /// One more unit each 4 levels
        /// </summary>
        public int CollectAmount => 1 + Level / 4;

        public event Action<int> LevelUp;
        public event Action Changed;

        /// <summary>
        /// Total of experience to have the level. This is the formula of the issue 2, where the level is the current one:
        /// Math.pow((Level + 1) * factor, 2)
        /// </summary>
        public static int GetXp(int level) => level * Factor * (level * Factor);

        public static int GetLevel(int xp)
        {
            var level = 1;
            while (xp >= GetXp(level + 1)) level++;
            return level;
        }

        public void AddXp(int amount)
        {
            if (amount <= 0) return;

            var before = Level;
            Xp += amount * XpBonus;
            Changed?.Invoke();
            if (Level > before) LevelUp?.Invoke(Level);
        }

        /// <summary>
        /// Count something that was done, like ("collect", "Copper", 2)
        /// </summary>
        public void Count(string action, string target, int amount)
        {
            if (!string.IsNullOrEmpty(target)) AddTotal($"{action}:{target}", amount);
            AddTotal($"{action}:", amount);
            Changed?.Invoke();
        }

        /// <summary>
        /// How many times it was done. An empty target is the total of all of them
        /// </summary>
        public int GetTotal(string action, string target = "")
        {
            return _totals.TryGetValue($"{action}:{target}", out var total) ? total : 0;
        }

        public void Set(int xp, IEnumerable<KeyValuePair<string, int>> totals)
        {
            Xp = Mathf.Max(0, xp);
            _totals.Clear();
            foreach (var total in totals) _totals[total.Key] = total.Value;
            Changed?.Invoke();
        }

        private void AddTotal(string key, int amount)
        {
            _totals.TryGetValue(key, out var total);
            _totals[key] = total + amount;
        }
    }
}
