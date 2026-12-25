using System;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Time of the planet and its light
    /// </summary>
    public class DayService : MonoBehaviour
    {
        /// <summary>
        /// Real seconds of one day
        /// </summary>
        public const float DayLength = 600;

        private const float Sunrise = .2f;
        private const float Sunset = .8f;
        private const float Twilight = .06f;
        private const float NightLight = .5f;
        private const float NightAmbient = .8f;

        private static readonly Color _nightColor = new Color(.55f, .65f, 1f);
        private static readonly Color _twilightColor = new Color(1f, .62f, .42f);

        private Light _sun;
        private Light _lamp;
        private float _sunIntensity;
        private Color _sunColor;
        private Color _sky, _equator, _ground;
        private Color _regionLight = Color.white;
        private bool _wasNight;

        public static DayService Instance { get; private set; }

        /// <summary>
        /// From 0 (midnight) to 1. The game starts on the morning
        /// </summary>
        public float Time { get; private set; } = .3f;

        /// <summary>
        /// The first day is 1
        /// </summary>
        public int Day { get; private set; } = 1;

        /// <summary>
        /// Changed by the events: 0 on an eclipse and 2 on a solar storm
        /// </summary>
        public float SunPower { get; set; } = 1;

        /// <summary>
        /// Light that reaches the solar panels, from 0 to 1. It's 2 on a solar storm
        /// </summary>
        public float SunLight => GetDayLight(Time) * SunPower;

        public bool IsNight => GetDayLight(Time) < .5f || SunPower < .5f;

        public string Clock => $"{(int)(Time * 24):00}:{(int)(Time * 24 % 1 * 6) * 10:00}";

        /// <summary>
        /// True when the night starts, and false when it ends
        /// </summary>
        public event Action<bool> NightChanged;

        public event Action<int> DayChanged;

        private void Awake()
        {
            Instance = this;
        }

        // The light settings of the scene are only ready after the Awake
        private void Start()
        {
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;

            _sun = RenderSettings.sun;
            if (_sun == null) return;
            _sunIntensity = _sun.intensity;
            _sunColor = _sun.color;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            Advance(UnityEngine.Time.deltaTime / DayLength);
            UpdateLight(UnityEngine.Time.deltaTime);
        }

        /// <summary>
        /// Pass the time, where 1 is a whole day
        /// </summary>
        public void Advance(float days)
        {
            Time += days;
            while (Time >= 1)
            {
                Time -= 1;
                Day++;
                DayChanged?.Invoke(Day);
            }

            if (IsNight == _wasNight) return;
            _wasNight = IsNight;
            NightChanged?.Invoke(_wasNight);
        }

        public void Set(int day, float time)
        {
            Day = Mathf.Max(1, day);
            Time = Mathf.Repeat(time, 1);
            Advance(0);
        }

        /// <summary>
        /// 0 on the night and 1 on the day, with a smooth change between them
        /// </summary>
        public static float GetDayLight(float time)
        {
            var rise = Mathf.InverseLerp(Sunrise - Twilight, Sunrise + Twilight, time);
            var set = Mathf.InverseLerp(Sunset + Twilight, Sunset - Twilight, time);
            return Mathf.SmoothStep(0, 1, Mathf.Min(rise, set));
        }

        private void UpdateLight(float deltaTime)
        {
            var world = WorldService.Instance;
            if (world != null && world.Player != null)
            {
                var color = RegionInfo.Get(world.GetRegion(world.Player.position)).Light;
                _regionLight = Color.Lerp(_regionLight, color, 1 - Mathf.Exp(-deltaTime * 1.5f));
                UpdateLamp(world.Player);
            }

            var light = Mathf.Clamp01(SunLight);
            var level = Mathf.Lerp(NightLight, 1, light) * (SunPower > 1 ? 1.25f : 1);
            var twilight = 1 - Mathf.Abs(light * 2 - 1);
            var tone = Color.Lerp(Color.Lerp(_nightColor, Color.white, light), _twilightColor, twilight * .6f);
            var ambient = tone * _regionLight * Mathf.Lerp(NightAmbient, 1, light);
            RenderSettings.ambientSkyColor = _sky * ambient;
            RenderSettings.ambientEquatorColor = _equator * ambient;
            RenderSettings.ambientGroundColor = _ground * ambient;

            if (_sun == null) return;
            var sun = Color.Lerp(Color.Lerp(_nightColor, _sunColor, light), _twilightColor, twilight * .7f);
            _sun.intensity = _sunIntensity * level;
            _sun.color = SunPower > 1 ? Color.Lerp(sun, _twilightColor, .6f) : sun;
        }

        /// <summary>
        /// Lamp of the suit, that turns on alone when it's dark
        /// </summary>
        private void UpdateLamp(Transform player)
        {
            if (_lamp == null)
            {
                _lamp = new GameObject("Lamp").AddComponent<Light>();
                _lamp.transform.SetParent(transform, false);
                _lamp.type = LightType.Point;
                _lamp.range = 8;
                _lamp.color = new Color(1f, .9f, .7f);
                _lamp.shadows = LightShadows.None;
            }

            _lamp.transform.position = player.position + player.forward * 1.2f + Vector3.up * 1.6f;
            _lamp.intensity = Mathf.Lerp(1.5f, 0, SunLight * 1.5f);
            _lamp.enabled = _lamp.intensity > .01f;
        }
    }
}
