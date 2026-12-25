using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Service;
using UnityEngine;

namespace Assets.Data.Util
{
    /// <summary>
    /// Which machine is on each cell of the map, and the networks made by the pipes
    /// </summary>
    public static class MachineGrid
    {
        private static readonly Vector2Int[] _sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private static readonly Dictionary<Vector2Int, MachineService> _cells = new Dictionary<Vector2Int, MachineService>();
        private static readonly Dictionary<MachineService, Vector2Int> _machines = new Dictionary<MachineService, Vector2Int>();

        // Made again after any change on the map
        private static readonly Dictionary<MachineService, PipeNetwork> _networks = new Dictionary<MachineService, PipeNetwork>();

        public static IEnumerable<MachineService> Machines => _machines.Keys;

        public static Vector2Int GetCell(Vector3 position)
        {
            return new Vector2Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.z));
        }

        public static void Add(MachineService machine)
        {
            Remove(machine);

            var cell = GetCell(machine.transform.position);
            if (_cells.ContainsKey(cell)) return;

            _cells[cell] = machine;
            _machines[machine] = cell;
            _networks.Clear();
        }

        public static void Remove(MachineService machine)
        {
            if (!_machines.TryGetValue(machine, out var cell)) return;

            _machines.Remove(machine);
            _cells.Remove(cell);
            _networks.Clear();
        }

        public static MachineService Get(Vector2Int cell)
        {
            return _cells.TryGetValue(cell, out var machine) ? machine : null;
        }

        public static IEnumerable<MachineService> GetNeighbors(MachineService machine)
        {
            var cell = GetCell(machine.transform.position);
            return _sides.Select(x => Get(cell + x)).Where(x => x != null && x != machine);
        }

        /// <summary>
        /// Networks of this type of pipe that touch the machine
        /// </summary>
        public static List<PipeNetwork> GetNetworks(MachineService machine, CategoryItemEnum category)
        {
            return GetNeighbors(machine)
                .Where(x => x.Type.Category == category)
                .Select(GetNetwork)
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Network that the pipe is part of
        /// </summary>
        public static PipeNetwork GetNetwork(MachineService pipe)
        {
            if (_networks.TryGetValue(pipe, out var network)) return network;

            network = new PipeNetwork(pipe);
            foreach (var item in network.Pipes)
                _networks[item] = network;

            return network;
        }
    }
}
