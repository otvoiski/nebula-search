using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Story and contracts of the player
    /// </summary>
    public class ObjectiveService : MonoBehaviour
    {
        public const int ContractCount = 3;

        private readonly Objective[] _story = Objective.CreateStory();
        private readonly List<Objective> _contracts = new List<Objective>();
        private int _nextContract;
        private bool _isChecking;

        public static ObjectiveService Instance { get; private set; }

        /// <summary>
        /// How many objectives of the story were done
        /// </summary>
        public int StoryIndex { get; private set; }

        public int StoryCount => _story.Length;

        /// <summary>
        /// Current one of the story, or null at the end of it
        /// </summary>
        public Objective Current => StoryIndex < _story.Length ? _story[StoryIndex] : null;

        public IReadOnlyList<Objective> Contracts => _contracts;

        public event Action<Objective> Completed;
        public event Action Changed;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            WorldService.Instance.RegionChanged += OnRegionChanged;
            DayService.Instance.NightChanged += OnNightChanged;
            GameHandler.Progress.LevelUp += OnLevelUp;
            FillContracts();
            Changed?.Invoke();
        }

        private void OnDestroy()
        {
            GameHandler.Progress.LevelUp -= OnLevelUp;
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Count something that was done, like ("kill", "Crawler", 1) or ("build", "Wire", 1)
        /// </summary>
        public static void Report(string action, string target, int amount)
        {
            GameHandler.Progress.Count(action, target, amount);
            if (Instance != null) Instance.Check();
        }

        public int GetAmount(Objective objective)
        {
            var total = GameHandler.Progress.GetTotal(objective.Action, objective.Target) - objective.Start;
            return Mathf.Clamp(total, 0, objective.Amount);
        }

        public string GetTitle(Objective objective)
        {
            var locale = Locale.Translate["Objective"];
            if (objective.Id != "Contract") return locale[objective.Id];

            var target = objective.Action == "collect"
                ? PixelUi.GetName((Enum.Material)System.Enum.Parse(typeof(Enum.Material), objective.Target))
                : "";
            return string.Format(locale[$"Contract-{objective.Action}"], target);
        }

        /// <summary>
        /// Give the rewards of what is done
        /// </summary>
        private void Check()
        {
            // The rewards also count, and would start this again
            if (_isChecking) return;
            _isChecking = true;

            while (Current != null && IsDone(Current))
            {
                var done = Current;
                StoryIndex++;
                Complete(done);
            }

            foreach (var contract in _contracts.Where(IsDone).ToList())
            {
                _contracts.Remove(contract);
                Complete(contract);
                GameHandler.Progress.Count("contract", "", 1);
            }

            _isChecking = false;
            FillContracts();
            Changed?.Invoke();
        }

        private bool IsDone(Objective objective) => GetAmount(objective) >= objective.Amount;

        private void Complete(Objective objective)
        {
            foreach (var reward in objective.Rewards) GameHandler.Inventory.Add(reward.Material, reward.Amount);
            GameHandler.Progress.AddXp(objective.Xp);
            Toast.ShowToast(ToastType.Success, Locale.Translate["Objective"]["Completed"], GetTitle(objective));
            Completed?.Invoke(objective);
        }

        private void FillContracts()
        {
            while (_contracts.Count < ContractCount)
                _contracts.Add(Objective.CreateContract(_nextContract++, GameHandler.Progress.Level, GameHandler.Progress));
        }

        private static void OnRegionChanged(Region region)
        {
            // Each region counts only once
            if (region != Region.Crater && GameHandler.Progress.GetTotal("explore", $"{region}") == 0)
                Report("explore", $"{region}", 1);
        }

        private static void OnNightChanged(bool isNight)
        {
            if (!isNight && DayService.Instance.Day > 1) Report("night", "", 1);
        }

        private static void OnLevelUp(int level)
        {
            Toast.ShowToast(ToastType.Info,
                string.Format(Locale.Translate["World"]["LevelUp"], level),
                Locale.Translate["World"][GetUnlock(level)]);
        }

        private static string GetUnlock(int level)
        {
            switch (level)
            {
                case 3: return "Unlock3";
                case 5: return "Unlock5";
                case 6: return "Unlock6";
                default: return level % 4 == 0 ? "UnlockAmount" : "UnlockSpeed";
            }
        }

        #region Save

        [Serializable]
        public class SavedContract
        {
            public string Action;
            public string Target;
            public int Amount;
            public int Xp;
            public int Start;
            public string Reward;
            public int RewardAmount;
        }

        [Serializable]
        public class Saved
        {
            public int Story;
            public int NextContract;
            public List<SavedContract> Contracts = new List<SavedContract>();
        }

        public Saved Save()
        {
            return new Saved
            {
                Story = StoryIndex,
                NextContract = _nextContract,
                Contracts = _contracts.Select(x => new SavedContract
                {
                    Action = x.Action,
                    Target = x.Target,
                    Amount = x.Amount,
                    Xp = x.Xp,
                    Start = x.Start,
                    Reward = $"{x.Rewards[0].Material}",
                    RewardAmount = x.Rewards[0].Amount
                }).ToList()
            };
        }

        public void Load(Saved saved)
        {
            StoryIndex = Mathf.Clamp(saved.Story, 0, _story.Length);
            _nextContract = saved.NextContract;
            _contracts.Clear();
            foreach (var item in saved.Contracts)
            {
                if (!System.Enum.TryParse<Enum.Material>(item.Reward, out var reward)) continue;
                _contracts.Add(new Objective
                {
                    Id = "Contract",
                    Action = item.Action,
                    Target = item.Target,
                    Amount = item.Amount,
                    Xp = item.Xp,
                    Start = item.Start,
                    Rewards = new[] { (reward, item.RewardAmount) }
                });
            }

            FillContracts();
            Changed?.Invoke();
        }

        #endregion Save
    }
}
