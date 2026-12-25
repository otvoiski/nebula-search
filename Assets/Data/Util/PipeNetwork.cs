using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Service;
using UnityEngine;

namespace Assets.Data.Util
{
    /// <summary>
    /// Pipes of the same type that touch each other, and the machines connected by them
    /// </summary>
    public class PipeNetwork
    {
        public List<MachineService> Pipes { get; }

        /// <summary>
        /// The ones that make materials come before the ones that only store them
        /// </summary>
        public List<MachineService> Machines { get; }

        public PipeNetwork(MachineService first)
        {
            var category = first.Type.Category;
            var visited = new HashSet<MachineService> { first };
            var machines = new HashSet<MachineService>();
            Pipes = new List<MachineService> { first };

            for (var i = 0; i < Pipes.Count; i++)
            {
                foreach (var next in MachineGrid.GetNeighbors(Pipes[i]))
                {
                    if (next.Type.Category != category)
                        machines.Add(next);
                    else if (visited.Add(next))
                        Pipes.Add(next);
                }
            }

            Machines = machines.OrderBy(x => x.Type.Category == CategoryItemEnum.Storage).ToList();
        }

        /// <summary>
        /// Shortest way between two machines, by the pipes
        /// </summary>
        public List<Vector3> FindPath(MachineService from, MachineService to)
        {
            var pipes = new HashSet<MachineService>(Pipes);
            var previous = new Dictionary<MachineService, MachineService> { [from] = null };
            var queue = new Queue<MachineService>();
            queue.Enqueue(from);

            while (queue.Count > 0 && !previous.ContainsKey(to))
            {
                var item = queue.Dequeue();
                foreach (var next in MachineGrid.GetNeighbors(item))
                {
                    // Between two machines there is always a pipe
                    var isPath = pipes.Contains(next) || next == to && item != from;
                    if (!isPath || previous.ContainsKey(next)) continue;

                    previous[next] = item;
                    queue.Enqueue(next);
                }
            }

            var path = new List<Vector3>();
            if (!previous.ContainsKey(to)) return path;

            for (var item = to; item != null; item = previous[item])
                path.Insert(0, item.transform.position);
            return path;
        }
    }
}
