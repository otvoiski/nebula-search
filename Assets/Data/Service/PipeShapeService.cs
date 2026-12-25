using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using System.Linq;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Service
{
    /// <summary>
    /// Show only the arms of the pipe that reach something to connect
    /// </summary>
    public class PipeShapeService : MonoBehaviour
    {
        private const float REFRESH_TIME = .25f;

        private static readonly Material[] _gases = { Material.Hydrogen, Material.Oxygen, Material.Carbon };

        [SerializeField] private Transform[] _arms;

        private void Start()
        {
            InvokeRepeating(nameof(Refresh), 0, REFRESH_TIME);
        }

        private void Refresh()
        {
            var category = GetComponent<MachineService>().Type.Category;
            var neighbors = Utilities.GetItemsFromRayCast<MachineService>(transform, MachineService.CONNECTION_PIPES)
                .Where(x => CanConnect(category, x.Type))
                .ToList();

            // Each arm looks to the cell that it reaches
            foreach (var arm in _arms)
            {
                var cell = transform.position + arm.forward;
                arm.gameObject.SetActive(neighbors.Any(x => Vector3.Distance(x.transform.position, cell) < .5f));
            }
        }

        private static bool CanConnect(CategoryItemEnum category, MachineModel other)
        {
            if (other.Category == category) return true;

            return other.Inputs.Concat(other.Outputs).Any(x => category == CategoryItemEnum.Wire
                ? x.Material == Material.Energy
                : _gases.Contains(x.Material));
        }
    }
}
