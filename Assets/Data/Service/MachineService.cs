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

        private SpriteRenderer _sprite;

        private bool _isNecessaryEnergy;
        private bool _isNecessaryOxygen;

        private float _oneSecondProcessTimerRunner;
        private float _maxProcessTimeRunner;
        private ViewHandler _viewHandler;
        private InputMaster _input;

        private void Awake()
        {
            _input = new InputMaster();
            _input.MachineScreen.ClickMachine.performed += _ => MachineInterface();

            _viewHandler = GameObject.Find("VIEW HANDLER")
                .GetComponent<ViewHandler>();
        }

        private void OnEnable()
        {
            _input.MachineScreen.Enable();
        }

        private void OnDisable()
        {
            _input.MachineScreen.Disable();
        }

        public void Start()
        {
            _sprite = GetComponentInChildren<SpriteRenderer>();

            name = Type.Title;
            Buffer = 0;
            _isNecessaryEnergy = Type.Inputs.Any(x => x.Material == Material.Energy);
            _isNecessaryOxygen = Type.Inputs.Any(x => x.Material == Material.Oxygen);
        }

        public void Update()
        {
            if (_viewHandler.WindowsMachineService.Selected == this)
                _viewHandler.WindowsMachineService.UpdateInterfaceMachine(new WindowsMachineItemModel
                {
                    buffer = Buffer,
                    maxBuffer = Type.MaxBuffer,
                    Power = Type.Power,
                    processTime = (int)ProcessTime,
                    maxProcessTime = Type.MaxProcessTime,
                    title = name,
                    InputAmount = Type.Inputs.Count,
                    OutputAmount = Type.Outputs.Count
                });
        }

        private void FixedUpdate()
        {
            if (Buffer < 0) Buffer = 0;
            if (Buffer > Type.MaxBuffer) Buffer = Type.MaxBuffer;

            switch (Type.Category)
            {
                case CategoryItemEnum.Generator:
                    GeneratorProcessor();
                    SpriteColor(Buffer > Type.Power);
                    break;

                case CategoryItemEnum.Machine:
                    MachineProcessor();
                    SpriteColor(Buffer > Type.Power);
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

        private void MachineInterface()
        {
            if (Type.Category != CategoryItemEnum.Generator && Type.Category != CategoryItemEnum.Machine) return;

            var ray = Utilities.GetMousePositionInRaycastHit();
            if (ray.HasValue && ray.Value.collider.GetComponentInParent<MachineService>() == this)
                _viewHandler.OpenInterfaceMachine(this);
        }

        public void SpriteColor(bool active)
        {
            if (_sprite != null)
                _sprite.color = active ? new Color(0, 1, 0, .200f) : new Color(1, 0, 0, .200f);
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
                    item.SpriteColor(generators.Count != 0);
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