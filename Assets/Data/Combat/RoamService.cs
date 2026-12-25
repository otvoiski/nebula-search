using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Util;
using Assets.Data.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Enemies that live on the map. They appear when the player comes close, stronger where there is more danger,
    /// and a place that was cleaned stays empty for some days
    /// </summary>
    public class RoamService : MonoBehaviour
    {
        /// <summary>
        /// Days until a cleaned place has enemies again
        /// </summary>
        public const int EmptyDays = 2;

        private const float Interval = .4f;
        private const float ShowDistance = 21f;
        private const float HideDistance = 38f;

        // Closer than this the player would see them appearing
        private const float MinDistance = 9f;
        private const int MaxAlive = 30;
        private const float EliteChance = .06f;

        [Serializable]
        public class SavedPlace
        {
            public int Index;
            public int Day;
        }

        private class Place
        {
            public int Index;
            public EnemySpawnPoint Point;
            public List<EnemyService> Alive;

            /// <summary>
            /// When the enemies come back
            /// </summary>
            public int Day;
        }

        private readonly List<Place> _places = new List<Place>();
        private float _timer;

        public static RoamService Instance { get; private set; }

        public bool IsPaused { get; set; }

        private static int Today => DayService.Instance == null ? 1 : DayService.Instance.Day;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (WorldService.Instance == null) return;
            foreach (var point in WorldService.Instance.EnemySpawns)
                _places.Add(new Place { Index = _places.Count, Point = point });
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var player = PlayerCombatService.Instance;
            _timer -= Time.deltaTime;
            if (IsPaused || _timer > 0 || player == null || player.Health.IsDead) return;
            _timer = Interval;

            // The ones born from a nest aren't on its list
            foreach (var enemy in EnemyService.All.Where(x => x.Den != null).ToList())
                if ((enemy.transform.position - player.transform.position).magnitude > HideDistance + 8) Destroy(enemy.gameObject);

            foreach (var place in _places)
            {
                var offset = place.Point.Position - player.transform.position;
                offset.y = 0;
                var distance = offset.magnitude;

                if (place.Alive != null) Check(place, distance);
                else if (distance < ShowDistance && distance > MinDistance && Today >= place.Day && EnemyService.All.Count < MaxAlive && !IsUnderShip(place.Point.Position))
                    Show(place);
            }
        }

        /// <summary>
        /// Nobody is born on the deck
        /// </summary>
        private static bool IsUnderShip(Vector3 position)
        {
            var ship = WorldService.Instance.Map.Ship;
            return ship != null && ship.Value.Contains(new Vector2(position.x, position.z));
        }

        private void Check(Place place, float distance)
        {
            place.Alive.RemoveAll(x => x == null || x.Health.IsDead);
            if (place.Alive.Count == 0)
            {
                place.Alive = null;
                place.Day = Today + EmptyDays;
                if (place.Point.Kind == EnemySpawnKind.Nest)
                    CombatHudService.Announce(Locale.Translate["Combat"]["NestDestroyed"], Locale.Translate["Combat"]["NestReward"]);
            }
            else if (distance > HideDistance) Hide(place);
        }

        private static void Hide(Place place)
        {
            if (place.Alive == null) return;
            foreach (var enemy in EnemyService.All.Where(x => x.Den == place.Point.Position).ToList()) Destroy(enemy.gameObject);
            place.Alive = null;
        }

        private static void Show(Place place)
        {
            place.Alive = new List<EnemyService>();
            var isNight = DayService.Instance != null && DayService.Instance.IsNight;
            var enemies = GetEnemies(place.Point.Kind, place.Point.Danger, isNight);
            for (var i = 0; i < enemies.Count; i++)
            {
                // Each wreck has a leader
                var isElite = place.Point.Kind == EnemySpawnKind.Wreck && i == 0 || enemies[i] != "Nest" && Random.value < EliteChance;
                var enemy = EnemyService.Create(enemies[i], FindPosition(place.Point.Position, i), 1 + (place.Point.Danger - 1) * .15f, isElite);
                enemy.Den = place.Point.Position;
                enemy.transform.rotation = Quaternion.Euler(0, Random.value * 360, 0);
                place.Alive.Add(enemy);
            }
        }

        /// <summary>
        /// Who lives on a place. The nest itself is always the first one
        /// </summary>
        public static List<string> GetEnemies(EnemySpawnKind kind, int danger, bool isNight)
        {
            danger = Mathf.Max(1, danger);
            var types = EnemyModel.All.Where(x => !x.IsBoss && x.FirstWave <= danger + 1).ToList();
            var budget = (kind == EnemySpawnKind.Ambient ? 2 : 4) + danger * 3;
            var enemies = new List<string>();
            WaveService.Fill(enemies, types, isNight ? budget * 3 / 2 : budget, 1);

            // The strong ones first: the first one of a wreck is its leader
            enemies = enemies.OrderByDescending(x => EnemyModel.Get(x).Cost).ToList();
            if (kind == EnemySpawnKind.Nest) enemies.Insert(0, "Nest");
            return enemies;
        }

        private static Vector3 FindPosition(Vector3 center, int index)
        {
            if (index == 0) return center;
            for (var i = 0; i < 8; i++)
            {
                var side = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(1.4f, 3f);
                if (WorldService.Instance.IsFree(center + side)) return center + side;
            }
            return center;
        }

        #region Save

        public List<SavedPlace> Save()
        {
            return _places.Where(x => x.Day > Today).Select(x => new SavedPlace { Index = x.Index, Day = x.Day }).ToList();
        }

        public void Load(List<SavedPlace> saved)
        {
            foreach (var place in _places)
            {
                Hide(place);
                place.Day = saved.FirstOrDefault(x => x.Index == place.Index)?.Day ?? 0;
            }
        }

        #endregion Save
    }
}
