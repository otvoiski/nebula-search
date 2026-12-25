using System.Linq;
using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Util;
using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Uses energy to repair the buildings around it, and to heal the player
    /// </summary>
    public class RepairService : MonoBehaviour
    {
        private static readonly Color _color = new Color(.4f, 1f, .5f);

        [SerializeField] private float _range = 7f;
        [SerializeField, Tooltip("Health for each second")] private float _heal = 10f;
        [SerializeField] private Vector3 _origin = new Vector3(0, .8f, 0);

        private MachineService _machine;
        private float _time;

        private void Awake()
        {
            _machine = GetComponent<MachineService>();
        }

        private void FixedUpdate()
        {
            if (!_machine.enabled || !TimerRun.Run(1f, ref _time)) return;

            // The most hurt first
            var target = HealthService.All
                .Where(x => x.Team != TeamEnum.Enemy && !x.IsDead && x.Current < x.Max)
                .Where(x => CombatService.GetDistance(transform.position, x) <= _range)
                .OrderBy(x => x.Current / x.Max)
                .FirstOrDefault();

            _machine.IsWorking = target != null && _machine.TryAttack();
            if (!_machine.IsWorking) return;

            target.Heal(_heal);
            BeamEffectService.Line(transform.position + _origin, target.Center, _color, .08f, .4f);
        }
    }
}
