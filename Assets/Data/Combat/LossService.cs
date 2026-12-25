using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Tells the player which buildings were destroyed, many of them in only one message
    /// </summary>
    public class LossService : MonoBehaviour
    {
        // Waits a little, because an explosion destroys more than one
        private const float Wait = 1f;
        private const float Interval = 6f;

        private readonly List<string> _lost = new List<string>();
        private float _timer;

        private void Start()
        {
            HealthService.AnyDied += OnDied;
        }

        private void OnDestroy()
        {
            HealthService.AnyDied -= OnDied;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_lost.Count == 0 || _timer > 0) return;

            Toast.ShowToast(ToastType.Warning, Locale.Translate["Combat"]["Destroyed"], GetMessage(_lost));
            _lost.Clear();
            _timer = Interval;
        }

        /// <summary>
        /// Like "Wire x3, Lamp", with only the first ones to fit
        /// </summary>
        public static string GetMessage(IEnumerable<string> names)
        {
            var groups = names
                .GroupBy(x => x)
                .OrderByDescending(x => x.Count())
                .Select(x => x.Count() > 1 ? $"{x.Key} x{x.Count()}" : x.Key)
                .ToList();
            return string.Join(", ", groups.Take(2)) + (groups.Count > 2 ? "..." : "");
        }

        private void OnDied(HealthService health, Damage damage)
        {
            var machine = health.GetComponent<MachineService>();
            if (machine == null) return;

            if (_lost.Count == 0) _timer = Mathf.Max(_timer, Wait);
            _lost.Add(machine.Type.Name);
        }
    }
}
