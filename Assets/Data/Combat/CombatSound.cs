using System.Collections.Generic;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Plays the sounds made by Tools/Audio/build_sounds.py
    /// </summary>
    public class CombatSound : MonoBehaviour
    {
        private const int Voices = 20;
        private const float MaxDistance = 16f;
        private const float RepeatTime = .045f;

        private static CombatSound _instance;

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastTime = new Dictionary<string, float>();
        private AudioSource[] _voices;
        private int _next;

        private void Awake()
        {
            _instance = this;
            _voices = new AudioSource[Voices];
            for (var i = 0; i < Voices; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }

            // Reading one in the middle of a fight stops the game for a moment
            foreach (var clip in Resources.LoadAll<AudioClip>("Combat/Sounds")) _clips[clip.name] = clip;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static void Play(string sound, Vector3 point, float volume = 1f)
        {
            if (_instance == null) return;

            var player = PlayerCombatService.Instance;
            var distance = player == null ? 0 : Vector3.Distance(player.transform.position, point);
            _instance.PlayClip(sound, volume * Mathf.Clamp01(1 - distance / MaxDistance));
        }

        public static void Play(string sound, float volume = 1f)
        {
            if (_instance != null) _instance.PlayClip(sound, volume);
        }

        private void PlayClip(string sound, float volume)
        {
            if (volume <= .02f) return;

            // The same sound many times on the same moment is only louder
            if (_lastTime.TryGetValue(sound, out var last) && Mathf.Abs(Time.unscaledTime - last) < RepeatTime) return;
            _lastTime[sound] = Time.unscaledTime;

            if (!_clips.TryGetValue(sound, out var clip))
                _clips[sound] = clip = Resources.Load<AudioClip>($"Combat/Sounds/{sound}");
            if (clip == null) return;

            var voice = _voices[_next = (_next + 1) % Voices];
            voice.clip = clip;
            voice.volume = volume * .6f;
            voice.pitch = Random.Range(.88f, 1.12f);
            voice.Play();
        }
    }
}
