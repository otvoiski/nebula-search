using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.DeveloperConsole;
using Assets.Data.World;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data
{
    public class GameHandler : MonoBehaviour
    {
        public static IDictionary<string, IList<MachineModel>> Items;

        public static InventoryModel Inventory { get; private set; }

        public static ProgressModel Progress { get; private set; }

        // Enough to build something before exploring the map
        [SerializeField]
        private List<MachineModel.ResourcesToBuildObject> _startingItems = new List<MachineModel.ResourcesToBuildObject>
        {
            new MachineModel.ResourcesToBuildObject { Material = Material.Coal, Amount = 20 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Copper, Amount = 15 },
            new MachineModel.ResourcesToBuildObject { Material = Material.EletronicParts, Amount = 10 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Cable, Amount = 30 }
        };

        private void Awake()
        {
            Locale.LoadLocate(Language.BR);

            Inventory = new InventoryModel();
            foreach (var item in _startingItems)
                Inventory.Add(item.Material, item.Amount);

            Progress = new ProgressModel();
            WorldService.Create(gameObject.scene);
        }

        private void Start()
        {
            LoadItems();

            DontDestroyOnLoad(gameObject);
        }

        private static void LoadItems()
        {
            Items = new Dictionary<string, IList<MachineModel>>();

            var items = Resources.LoadAll<MachineModel>("Items");

            var generators = new List<MachineModel>();
            var machines = new List<MachineModel>();
            var wires = new List<MachineModel>();
            var gases = new List<MachineModel>();

            foreach (var machine in items)
            {
                if (machine != null)
                {
                    switch (machine.Category)
                    {
                        case CategoryItemEnum.Generator:
                            generators.Add(machine);
                            break;

                        case CategoryItemEnum.Machine:
                            machines.Add(machine);
                            break;

                        case CategoryItemEnum.Wire:
                            wires.Add(machine);
                            break;

                        case CategoryItemEnum.Gas:
                            gases.Add(machine);
                            break;

                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
            }

            Items.Add($"{CategoryItemEnum.Generator}", generators);
            Items.Add($"{CategoryItemEnum.Machine}", machines);
            Items.Add($"{CategoryItemEnum.Wire}", wires);
            Items.Add($"{CategoryItemEnum.Gas}", gases);

            if (!Items.Any()) ConsoleCommand.PrintOnConsole("Game Items can't loaded!", Color.red);
        }
    }
}