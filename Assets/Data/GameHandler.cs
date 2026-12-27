using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.DeveloperConsole;
using Assets.Data.World;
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
            new MachineModel.ResourcesToBuildObject { Material = Material.Cable, Amount = 30 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Iron, Amount = 20 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Pipe, Amount = 10 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Stone, Amount = 10 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Soup, Amount = 3 }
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
            gameObject.AddComponent<CombatHandler>();
        }

        private static void LoadItems()
        {
            Items = new Dictionary<string, IList<MachineModel>>();

            var items = Resources.LoadAll<MachineModel>("Items");

            // The cheap ones come first
            foreach (CategoryItemEnum category in System.Enum.GetValues(typeof(CategoryItemEnum)))
            {
                var list = items
                    .Where(x => x.Category == category)
                    .OrderBy(x => x.Order)
                    .ToList();
                if (list.Count > 0) Items.Add($"{category}", list);
            }

            if (!Items.Any()) ConsoleCommand.PrintOnConsole("Game Items can't loaded!", Color.red);
        }
    }
}