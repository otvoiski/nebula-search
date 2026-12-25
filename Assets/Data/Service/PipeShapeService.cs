using Assets.Data.Util;
using System.Linq;
using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Show only the arms of the pipe that reach something to connect
    /// </summary>
    public class PipeShapeService : MonoBehaviour
    {
        private const float REFRESH_TIME = .25f;

        [SerializeField] private Transform[] _arms;

        private void Start()
        {
            InvokeRepeating(nameof(Refresh), 0, REFRESH_TIME);
        }

        private void Refresh()
        {
            var category = GetComponent<MachineService>().Type.Category;
            var cells = MachineGrid.GetNeighbors(GetComponent<MachineService>())
                .Where(x => x.Type.Uses(category))
                .Select(x => MachineGrid.GetCell(x.transform.position))
                .ToList();

            // Each arm looks to the cell that it reaches
            foreach (var arm in _arms)
                arm.gameObject.SetActive(cells.Contains(MachineGrid.GetCell(transform.position + arm.forward)));
        }
    }
}
