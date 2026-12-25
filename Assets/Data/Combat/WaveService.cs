using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Util;
using Assets.Data.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Attacks to the base, each one stronger. Between them there is time to build
    /// </summary>
    public class WaveService : MonoBehaviour
    {
        public const float FirstDelay = 90f;
        public const float Delay = 150f;
        public const int BossWave = 5;

        private const int MaxAlive = 42;
        private const float SpawnDistance = 11f;
        private const float SpawnTime = .35f;
        private const int HeavyCost = 10;
        private const int EliteWave = 4;
        private const float EliteChance = .07f;
        private const float NightPower = 1.35f;

        // Farther than this from the buildings, the attack is on them and not on the player
        private const float BaseDistance = 28f;

        public static WaveService Instance { get; private set; }

        private readonly Queue<string> _waiting = new Queue<string>();
        private readonly List<EnemyService> _alive = new List<EnemyService>();
        private float _spawn;
        private float[] _sides = { 0 };
        private Vector3? _attacked;

        /// <summary>
        /// Number of the last wave that started
        /// </summary>
        public int Wave { get; private set; }

        /// <summary>
        /// Seconds until the next one
        /// </summary>
        public float Timer { get; private set; } = FirstDelay;

        public bool IsFighting { get; private set; }

        public int Left => _waiting.Count + _alive.Count;

        /// <summary>
        /// Stops the clock of the next wave
        /// </summary>
        public bool IsPaused { get; set; }

        public event Action<int> Started;

        public event Action<int> Finished;

        private void Awake()
        {
            Instance = this;
            EnemyService.Killed += OnKilled;
        }

        private void OnDestroy()
        {
            EnemyService.Killed -= OnKilled;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (IsFighting)
            {
                Spawn();
                return;
            }

            if (!ViewHandler.IsOpen && Input.GetKeyDown(KeyCode.N)) StartWave(Wave + 1);
            else if (!IsPaused)
            {
                Timer -= Time.deltaTime;
                if (Timer <= 0) StartWave(Wave + 1);
            }
        }

        /// <summary>
        /// Continue a saved game: the next one is after this wave
        /// </summary>
        public void Restore(int wave, float timer = Delay)
        {
            Wave = wave;
            Timer = timer;
            IsFighting = false;
            CombatCamera.IsFighting = false;
            _waiting.Clear();
            _alive.Clear();
        }

        public void StartWave(int wave)
        {
            Wave = wave;
            IsFighting = true;
            _waiting.Clear();
            var isNight = DayService.Instance != null && DayService.Instance.IsNight;
            foreach (var enemy in GetEnemies(wave, isNight ? NightPower : 1)) _waiting.Enqueue(enemy);

            // They come from one side at the start, and later from everywhere
            _sides = Enumerable.Range(0, Mathf.Clamp(1 + wave / 3, 1, 4)).Select(_ => Random.value * 360).ToArray();

            _attacked = FindFarBase();
            CombatCamera.IsFighting = _attacked == null;
            CombatHudService.Announce(
                $"{Locale.Translate["Combat"]["Wave"]} {wave}",
                Locale.Translate["Combat"][wave % BossWave == 0 ? "BossComing" : _attacked != null ? "BaseAttack" : isNight ? "NightWave" : "WaveComing"]);
            CombatSound.Play("horn", .9f);
            Started?.Invoke(wave);
        }

        /// <summary>
        /// Enemies of a wave: always one of what is new on it, and the others by luck until the budget is over
        /// </summary>
        public static List<string> GetEnemies(int wave, float power = 1f)
        {
            var budget = Mathf.RoundToInt((8 + wave * 6) * power);
            var enemies = new List<string>();
            var types = EnemyModel.All.Where(x => !x.IsBoss && x.FirstWave <= wave).ToList();

            foreach (var type in types.Where(x => x.FirstWave == wave))
            {
                enemies.Add(type.Id);
                budget -= type.Cost;
            }

            Fill(enemies, types, budget, 1 + wave / 4);
            enemies = enemies.OrderBy(_ => Random.value).ToList();
            if (wave % BossWave == 0) enemies.Insert(enemies.Count / 3, "Devourer");
            return enemies;
        }

        /// <summary>
        /// Add enemies by luck until the budget is over. Too many big ones would only close the way
        /// </summary>
        public static void Fill(List<string> enemies, List<EnemyModel> types, int budget, int maxHeavy)
        {
            while (budget > 0)
            {
                var type = types[Random.Range(0, types.Count)];
                if (type.Cost > budget) type = types.OrderBy(x => x.Cost).First();
                if (type.Cost >= HeavyCost && enemies.Count(x => EnemyModel.Get(x).Cost >= HeavyCost) >= maxHeavy) continue;

                enemies.Add(type.Id);
                budget -= type.Cost;
            }
        }

        /// <summary>
        /// A building, when the player is far from all of them
        /// </summary>
        private static Vector3? FindFarBase()
        {
            var player = PlayerCombatService.Instance;
            var buildings = HealthService.All.Where(x => x.Team == TeamEnum.Base && x.IsTarget).ToList();
            if (player == null || buildings.Count == 0) return null;
            if (buildings.Any(x => (x.transform.position - player.transform.position).magnitude < BaseDistance)) return null;
            return buildings[Random.Range(0, buildings.Count)].transform.position;
        }

        private void Spawn()
        {
            _alive.RemoveAll(x => x == null || x.Health.IsDead);
            if (Left == 0)
            {
                Finish();
                return;
            }

            _spawn -= Time.deltaTime;
            if (_spawn > 0 || _waiting.Count == 0 || EnemyService.All.Count >= MaxAlive) return;

            _spawn = SpawnTime * Random.Range(.5f, 1.5f);
            var id = _waiting.Dequeue();
            var isElite = Wave >= EliteWave && !EnemyModel.Get(id).IsBoss && Random.value < EliteChance;
            _alive.Add(EnemyService.Create(id, GetSpawnPoint(), 1 + (Wave - 1) * .06f, isElite));
        }

        /// <summary>
        /// Out of the screen, around the player or the building that is attacked
        /// </summary>
        private Vector3 GetSpawnPoint()
        {
            var player = PlayerCombatService.Instance;
            var center = _attacked ?? (player == null ? Vector3.zero : player.transform.position);
            for (var i = 0; i < 12; i++)
            {
                var angle = _sides[Random.Range(0, _sides.Length)] + Random.Range(-22f, 22f) + i * 15;
                var point = center + Quaternion.Euler(0, angle, 0) * Vector3.forward * (SpawnDistance + Random.Range(0f, 3f));
                point.y = CombatService.FloorHeight;

                // The map also knows what is far and wasn't created yet
                var world = WorldService.Instance;
                if ((world == null || world.IsFree(point)) && !Physics.CheckSphere(point + Vector3.up * .7f, .5f)) return point;
            }
            return center + Vector3.forward * SpawnDistance;
        }

        private void Finish()
        {
            IsFighting = false;
            Timer = Delay;
            CombatCamera.IsFighting = false;

            GiveReward();
            CombatSound.Play("victory", .8f);
            Finished?.Invoke(Wave);
        }

        private void GiveReward()
        {
            var player = PlayerCombatService.Instance;
            if (player == null) return;

            CombatHudService.Announce(Locale.Translate["Combat"]["WaveOver"], Locale.Translate["Combat"]["WaveOverHint"]);
            var point = player.transform.position + player.transform.forward;
            PickupService.DropAmmo(point);
            PickupService.DropHealth(point);
            PickupService.DropMaterial(point, Enum.Material.Ammo, 2 + Wave);

            foreach (var weapon in WeaponModel.All.Where(x => x.Wave > 0 && x.Wave <= Wave && !player.Weapon.Has(x.Id)))
                PickupService.DropWeapon(point, weapon.Id);
        }

        private static void OnKilled(EnemyService enemy, Damage damage)
        {
            PickupService.DropFrom(enemy.Type, enemy.transform.position);
        }
    }
}
