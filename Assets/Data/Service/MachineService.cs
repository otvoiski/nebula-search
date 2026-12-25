using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Service
{
    public class MachineService : MonoBehaviour
    {
        public const float CONNECTION_MACHINES = 1.5f;
        public const float CONNECTION_PIPES = 1.5f;

        public MachineModel Type;

        public float ProcessTime;
        public int Buffer;
        public int Amount;

        private StatusLightService[] _lights;

        private bool _isNecessaryEnergy;
        private bool _isNecessaryOxygen;

        private float _oneSecondProcessTimerRunner;
        private float _maxProcessTimeRunner;

        // Other machines can change the lights before the Start of this one
        private void Awake()
        {
            _lights = GetComponentsInChildren<StatusLightService>(true);
        }

        public void Start()
        {
            name = Type.Title;
            Buffer = 0;
            _isNecessaryEnergy = Type.Inputs.Any(x => x.Material == Material.Energy);
            _isNecessaryOxygen = Type.Inputs.Any(x => x.Material == Material.Oxygen);
        }

        private void FixedUpdate()
        {
            if (Buffer < 0) Buffer = 0;
            if (Buffer > Type.MaxBuffer) Buffer = Type.MaxBuffer;

            switch (Type.Category)
            {
                case CategoryItemEnum.Generator:
                    GeneratorProcessor();
                    SetLights(Amount > 0 || ProcessTime > 0 || Buffer >= Type.Power);
                    break;

                case CategoryItemEnum.Machine:
                    MachineProcessor();
                    SetLights(Buffer >= Type.Power);
                    break;

                case CategoryItemEnum.Wire:
                    break;

                case CategoryItemEnum.Gas:
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void GeneratorProcessor()
        {
            if (TimerRun.Run(1f, ref _oneSecondProcessTimerRunner))
            {
                Consume();
                Powered();
            }
        }

        private void MachineProcessor()
        {
            if (TimerRun.Run(1f, ref _oneSecondProcessTimerRunner))
            {
                if (Buffer >= Type.Power)
                    ProcessTime++;

                if (_isNecessaryEnergy)
                {
                    ConnectionToPipe(CategoryItemEnum.Wire, Material.Energy);
                }

                if (_isNecessaryOxygen)
                {
                    ConnectionToPipe(CategoryItemEnum.Gas, Material.Oxygen);
                }
            }

            if (TimerRun.Run(Type.MaxProcessTime, ref _maxProcessTimeRunner) && Buffer >= Type.Power)
            {
                Buffer -= Type.Power;
                ProcessTime = 0;
            }
        }

        public void SetLights(bool isOn)
        {
            foreach (var item in _lights)
                item.SetOn(isOn);
        }

        /// <summary>
        /// Pull the material from every generator reached by the pipes around this machine
        /// </summary>
        private void ConnectionToPipe(CategoryItemEnum category, Material material)
        {
            var visited = new HashSet<MachineService>();
            foreach (var pipe in GetItemsAround(this, category))
            {
                if (visited.Contains(pipe)) continue;

                var network = GetNetwork(pipe, category, visited);
                var generators = network
                    .SelectMany(x => GetItemsAround(x, CategoryItemEnum.Generator))
                    .Where(x => x.Type.Outputs.Any(output => output.Material == material))
                    .Distinct()
                    .ToList();

                foreach (var generator in generators)
                {
                    if (Buffer < Type.MaxBuffer)
                        Buffer += generator.GetBufferFromPowerConsume(Type.Power);
                }

                foreach (var item in network)
                    item.SetLights(generators.Count != 0);
            }
        }

        /// <summary>
        /// All pipes of same category connected to the first one
        /// </summary>
        private static List<MachineService> GetNetwork(MachineService first, CategoryItemEnum category, HashSet<MachineService> visited)
        {
            var network = new List<MachineService> { first };
            visited.Add(first);

            for (var i = 0; i < network.Count; i++)
            {
                foreach (var next in GetItemsAround(network[i], category))
                {
                    if (visited.Add(next))
                        network.Add(next);
                }
            }

            return network;
        }

        private static IEnumerable<MachineService> GetItemsAround(MachineService item, CategoryItemEnum category)
        {
            return Utilities.GetItemsFromRayCast<MachineService>(item.transform, CONNECTION_PIPES)
                .Where(x => x.Type.Category == category);
        }

        public int GetBufferFromPowerConsume(int powerConsume)
        {
            if (Buffer - powerConsume >= 0)
            {
                Buffer -= powerConsume;
                return powerConsume;
            }
            else return 0;
        }

        private void Powered()
        {
            if (ProcessTime > 0 && Buffer < Type.MaxBuffer)
            {
                ProcessTime--;

                Buffer += Type.Power;
                if (Buffer >= Type.MaxBuffer)
                    Buffer = Type.MaxBuffer;
            }
        }

        private void Consume()
        {
            if (ProcessTime == 0 && Amount != 0)
            {
                Amount--;
                ProcessTime = 1 * Type.MaxProcessTime;
            }
        }
    }
}