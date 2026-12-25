using Assets.Data.Enum;

namespace Assets.Data.World
{
    /// <summary>
    /// Something to do, that is counted by the ProgressModel
    /// </summary>
    public class Objective
    {
        /// <summary>
        /// Name of the texts on the locale
        /// </summary>
        public string Id;

        public string Action;

        /// <summary>
        /// Empty accepts any target
        /// </summary>
        public string Target = "";

        public int Amount;
        public int Xp;
        public (Material Material, int Amount)[] Rewards = { };

        /// <summary>
        /// Count before this objective, on the ones that start from zero
        /// </summary>
        public int Start;

        public static Objective[] CreateStory()
        {
            return new[]
            {
                New("Stone", "collect", "Stone", 6, 15, (Material.Cable, 10)),
                New("Copper", "collect", "Copper", 10, 20, (Material.EletronicParts, 4)),
                New("Build", "build", "", 1, 20, (Material.Coal, 15)),
                New("Iron", "collect", "Iron", 10, 25, (Material.Steel, 5)),
                New("Crates", "open", "", 2, 30, (Material.Copper, 15), (Material.Cable, 15)),
                New("Kill", "kill", "", 5, 40, (Material.Ammo, 40)),
                New("Frost", "explore", "Frost", 1, 40, (Material.EletronicParts, 6)),
                New("Beacon", "beacon", "", 1, 50, (Material.Titanium, 6)),
                New("Night", "night", "", 1, 60, (Material.Ammo, 60), (Material.Steel, 8)),
                New("Logs", "log", "", 3, 60, (Material.Circuit, 5)),
                New("Titanium", "collect", "Titanium", 12, 80, (Material.Gold, 6)),
                New("Regions", "explore", "", 6, 100, (Material.BatteryCell, 4)),
                New("Beacons", "beacon", "", 4, 120, (Material.Diamond, 4), (Material.Circuit, 8)),
                New("Hunter", "kill", "", 60, 150, (Material.Explosive, 10), (Material.Ammo, 120)),
                New("Uranium", "collect", "Uranium", 10, 150, (Material.NuclearFuel, 2)),
                New("Crystal", "collect", "NebulaCrystal", 20, 200, (Material.Diamond, 8)),
                New("AllBeacons", "beacon", "", 7, 250, (Material.Uranium, 10), (Material.Titanium, 20)),
                New("Signal", "signal", "", 1, 500, (Material.NebulaCrystal, 30))
            };
        }

        private static Objective New(string id, string action, string target, int amount, int xp, params (Material, int)[] rewards)
        {
            return new Objective { Id = id, Action = action, Target = target, Amount = amount, Xp = xp, Rewards = rewards };
        }

        private static readonly Material[] _contractMaterials =
        {
            Material.Stone, Material.Coal, Material.Copper, Material.Iron, Material.Ice, Material.Wood, Material.Biomass,
            Material.Scrap, Material.Sulfur, Material.Titanium, Material.Gold, Material.Uranium, Material.NebulaCrystal
        };

        /// <summary>
        /// Job of the station, that never ends. The number says which one it is
        /// </summary>
        public static Objective CreateContract(int number, int level, ProgressModel progress)
        {
            var dice = new Dice(number, level, 5);
            var reward = dice.Pick(new[] { Material.Circuit, Material.Steel, Material.EletronicParts, Material.Cable, Material.Ammo, Material.Plastic });
            var size = 1 + level / 3;
            var contract = new Objective { Id = "Contract", Rewards = new[] { (reward, (reward == Material.Ammo || reward == Material.Cable ? 12 : 4) + size * 2) } };

            switch (number % 3)
            {
                case 0:
                    // Only what the player can already collect
                    Material material;
                    do material = dice.Pick(_contractMaterials);
                    while (InteractionService.GetLevel(material) > level);
                    contract.Action = "collect";
                    contract.Target = $"{material}";
                    contract.Amount = 8 + size * 4;
                    contract.Xp = contract.Amount * InteractionService.GetXp(material) + 10;
                    break;

                case 1:
                    contract.Action = "kill";
                    contract.Amount = 6 + size * 4;
                    contract.Xp = contract.Amount * 5;
                    break;

                default:
                    contract.Action = "open";
                    contract.Amount = 1 + dice.Range(0, 2);
                    contract.Xp = 30 * contract.Amount;
                    break;
            }

            contract.Start = progress.GetTotal(contract.Action, contract.Target);
            return contract;
        }
    }
}
