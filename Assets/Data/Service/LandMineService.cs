using Assets.Data.Combat;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Explodes when an enemy steps on it
    /// </summary>
    public class LandMineService : MonoBehaviour
    {
        [SerializeField] private float _distance = .5f;
        [SerializeField] private float _radius = 2.5f;
        [SerializeField] private float _damage = 140f;

        private MachineService _machine;

        private void Awake()
        {
            _machine = GetComponent<MachineService>();
        }

        private void FixedUpdate()
        {
            if (!_machine.enabled || CombatService.FindClosestHostile(TeamEnum.Base, transform.position, _distance) == null) return;

            // Not twice, because it's only destroyed at the end of the frame
            enabled = false;
            CombatService.Explode(transform.position, _radius, _damage, TeamEnum.Base);
            PuffEffectService.Burst(transform.position, _radius);
            Destroy(gameObject);
        }
    }
}
