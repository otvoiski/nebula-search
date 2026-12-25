using Assets.Data.Util;
using Assets.Data.World;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// How much the planet knows about the player. It grows with the noise and with the time on the same place,
    /// and when it's full a horde comes, always with a warning before
    /// </summary>
    public class AlertService : MonoBehaviour
    {
        public const float FirstWarning = 60;
        public const float Warning = 45;

        // Each second on the ground, and the most silent place takes eight minutes
        private const float Base = 1 / 480f;
        private const float FirstLanding = .6f;
        private const float ByDanger = .2f;
        private const float ByNight = 1.25f;
        private const float ByEngines = 3f;
        private const float DrillNoise = .0008f;
        private const float MachineNoise = .0002f;
        private const float ExplosionNoise = .006f;
        private const float AfterHorde = .3f;
        private const float MachineInterval = 1;

        private float _machines;
        private float _machineTimer;
        private float _side;

        public static AlertService Instance { get; private set; }

        /// <summary>
        /// From 0 to 1
        /// </summary>
        public float Level { get; private set; }

        /// <summary>
        /// A horde is on its way
        /// </summary>
        public bool IsComing { get; private set; }

        /// <summary>
        /// Seconds until the horde arrives
        /// </summary>
        public float Timer { get; private set; }

        /// <summary>
        /// Hordes on this place. Each one is stronger, so it's better to leave
        /// </summary>
        public int Hordes { get; private set; }

        /// <summary>
        /// Where the horde comes from
        /// </summary>
        public Vector3 Side => Quaternion.Euler(0, _side, 0) * Vector3.forward;

        /// <summary>
        /// One of the eight directions of the compass, from the north and clockwise. The north is -z and the east is -x
        /// </summary>
        public int Compass => Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(-Side.x, -Side.z) * Mathf.Rad2Deg, 360) / 45) % 8;

        private static ShipService Ship => ShipService.Instance;

        private static int Trips => Ship == null ? 0 : Ship.Trips;

        private static bool IsOnGround => Ship == null || Ship.IsOnGround;

        public int Strength => 1 + Trips + Hordes;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            WaveService.Instance.Finished += OnFinished;
            CombatService.Exploded += OnExploded;
        }

        private void OnDestroy()
        {
            CombatService.Exploded -= OnExploded;
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Something loud happened. A full level takes 1
        /// </summary>
        public static void Noise(float amount)
        {
            if (Instance != null && Instance.IsListening) Instance.Level = Mathf.Min(1, Instance.Level + amount);
        }

        private bool IsListening => IsOnGround && !IsComing && !WaveService.Instance.IsFighting && !WaveService.Instance.IsPaused;

        private void OnExploded(Vector3 point, float radius, Damage damage) => Noise(ExplosionNoise);

        private void OnFinished(int wave)
        {
            Hordes++;
            Level = AfterHorde;
        }

        private void Update()
        {
            if (!IsOnGround || WaveService.Instance.IsFighting) return;

            // Who is ready doesn't need to wait
            if (!ViewHandler.IsOpen && Input.GetKeyDown(KeyCode.N))
            {
                Attack();
                return;
            }

            if (WaveService.Instance.IsPaused) return;

            if (IsComing)
            {
                Timer -= Time.deltaTime;
                if (Timer <= 0) Attack();
                return;
            }

            Level = Mathf.Min(1, Level + GetSpeed() * Time.deltaTime);
            if (Level >= 1) Warn();
        }

        /// <summary>
        /// How much it grows on each second
        /// </summary>
        public float GetSpeed()
        {
            _machineTimer -= Time.deltaTime;
            if (_machineTimer <= 0)
            {
                _machineTimer = MachineInterval;
                _machines = 0;
                foreach (var machine in MachineGrid.Machines)
                    if (machine.IsWorking && machine.Type.Category == Enum.CategoryItemEnum.Machine)
                        _machines += machine.Type.Mines ? DrillNoise : MachineNoise;
            }

            var speed = Base;
            if (Trips == 0 && Hordes == 0) speed *= FirstLanding;
            if (WorldService.Instance != null) speed *= 1 + RegionInfo.Get(WorldService.Instance.Region).Danger * ByDanger;
            if (DayService.Instance != null && DayService.Instance.IsNight) speed *= ByNight;
            speed += _machines;
            return Ship != null && Ship.State == ShipState.Launching ? speed * ByEngines : speed;
        }

        /// <summary>
        /// The horde was found by the radar, and there is still time to go back or to leave
        /// </summary>
        public void Warn()
        {
            IsComing = true;
            Level = 1;
            Timer = Trips == 0 && Hordes == 0 ? FirstWarning : Warning;
            _side = Random.value * 360;

            var locale = Locale.Translate["Alert"];
            CombatHudService.Announce(locale["Detected"], string.Format(locale["DetectedText"], locale[$"Side{Compass}"]));
            CombatSound.Play("horn", .6f);
        }

        /// <summary>
        /// The horde arrives now
        /// </summary>
        public void Attack(int extra = 0)
        {
            if (!IsOnGround || WaveService.Instance.IsFighting) return;
            if (!IsComing) _side = Random.value * 360;

            IsComing = false;
            Level = 1;
            WaveService.Instance.StartWave(Strength + extra, _side);
        }

        /// <summary>
        /// Nobody knows about the player on a new place
        /// </summary>
        public void Reset()
        {
            Restore(0, 0, 0);
        }

        /// <summary>
        /// Continue a saved game. Without a timer there is no horde on the way
        /// </summary>
        public void Restore(float level, int hordes, float timer)
        {
            Level = level;
            Hordes = hordes;
            Timer = timer;
            IsComing = timer > 0;
        }
    }
}
