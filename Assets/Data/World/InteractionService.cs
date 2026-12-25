using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;
using UnityEngine.InputSystem;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    /// <summary>
    /// The E key: collects the resources, and opens, turns on or reads what is close to the player
    /// </summary>
    public class InteractionService : MonoBehaviour
    {
        private const float Reach = 1.5f;
        private const float CollectTime = .55f;
        private const int CrateXp = 15;
        private const int LogXp = 25;
        private const int BeaconXp = 60;
        private const int MonolithXp = 500;

        /// <summary>
        /// Level and experience of the resources that aren't common
        /// </summary>
        private static readonly Dictionary<Material, (int Level, int Xp)> _resources = new Dictionary<Material, (int, int)>
        {
            [Material.Copper] = (1, 2), [Material.Iron] = (1, 2), [Material.Sulfur] = (1, 2), [Material.Scrap] = (1, 2),
            [Material.Steel] = (1, 3), [Material.EletronicParts] = (1, 3),
            [Material.Gold] = (3, 4), [Material.Titanium] = (3, 4),
            [Material.Diamond] = (5, 8), [Material.Uranium] = (5, 8),
            [Material.NebulaCrystal] = (6, 10)
        };

        public static readonly MachineModel.ResourcesToBuildObject[] BeaconCost =
        {
            new MachineModel.ResourcesToBuildObject { Material = Material.Copper, Amount = 8 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Cable, Amount = 4 },
            new MachineModel.ResourcesToBuildObject { Material = Material.EletronicParts, Amount = 2 }
        };

        public static readonly MachineModel.ResourcesToBuildObject[] MonolithCost =
        {
            new MachineModel.ResourcesToBuildObject { Material = Material.NebulaCrystal, Amount = 20 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Uranium, Amount = 10 },
            new MachineModel.ResourcesToBuildObject { Material = Material.Titanium, Amount = 20 }
        };

        private InputAction _use;
        private float _timer;

        public static InteractionService Instance { get; private set; }

        /// <summary>
        /// What the key would use now, or null
        /// </summary>
        public WorldObject Target { get; private set; }

        /// <summary>
        /// From 0 to 1, while the key is pressed on a resource
        /// </summary>
        public float Collecting => Mathf.Clamp01(_timer * GameHandler.Progress.CollectSpeed / CollectTime);

        /// <summary>
        /// Something went to the inventory
        /// </summary>
        public event Action<Material, int> Collected;

        /// <summary>
        /// The player found a story to read
        /// </summary>
        public event Action<int> LogFound;

        /// <summary>
        /// The signal was sent, that is the end of the story
        /// </summary>
        public event Action SignalSent;

        /// <summary>
        /// The player is on the controls of the ship
        /// </summary>
        public event Action ConsoleUsed;

        private void Awake()
        {
            Instance = this;
            _use = new InputAction("Use", InputActionType.Button, "<Keyboard>/e");
            _use.performed += _ => UseTarget();
        }

        private void OnEnable() => _use.Enable();

        private void OnDisable() => _use.Disable();

        private void OnDestroy()
        {
            _use.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            Target = ViewHandler.IsOpen ? null : FindTarget();

            if (Target?.Node == null || !_use.IsPressed() || Time.timeScale <= 0)
            {
                _timer = 0;
                return;
            }

            _timer += Time.deltaTime;
            if (Collecting < 1) return;
            _timer = 0;
            Collect(Target);
        }

        private static WorldObject FindTarget()
        {
            var world = WorldService.Instance;
            if (world.Player == null) return null;

            WorldObject target = null;
            var best = float.MaxValue;
            foreach (var item in world.Map.GetObjects(world.Player.position, Reach + 1.5f).Append(ShipService.Instance.Console))
            {
                if (!CanUse(item)) continue;

                var offset = item.Position - world.Player.position;
                offset.y = 0;
                var distance = offset.magnitude - item.Radius;
                if (distance > Reach) continue;

                // In front of the player comes first
                if (Vector3.Dot(offset.normalized, world.Player.forward) > .5f) distance -= .6f;
                if (distance >= best) continue;
                best = distance;
                target = item;
            }

            return target;
        }

        private static bool CanUse(WorldObject item)
        {
            if (item.Kind == WorldObjectKind.Decor) return false;
            return item.Node != null ? item.Node.Amount > 0 : !item.IsUsed;
        }

        public static int GetLevel(Material material) => _resources.TryGetValue(material, out var item) ? item.Level : 1;

        public static int GetXp(Material material) => _resources.TryGetValue(material, out var item) ? item.Xp : 1;

        /// <summary>
        /// Take from the resource to the inventory
        /// </summary>
        public bool Collect(WorldObject item)
        {
            var material = item.Node.Material;
            var progress = GameHandler.Progress;
            if (progress.Level < GetLevel(material))
            {
                Warn(string.Format(Locale.Translate["World"]["NeedsLevel"], GetLevel(material), PixelUi.GetName(material)));
                return false;
            }

            var view = WorldService.Instance.GetView(item);
            var amount = item.Node.Extract(progress.CollectAmount);
            if (amount == 0) return false;

            if (view != null) view.Shake();
            Chips.Create($"Chip{material}", item.Position + Vector3.up * .5f, 4);
            Give(material, amount);
            progress.AddXp(amount * GetXp(material));

            // The wrecks also have some useful parts
            if (material == Material.Scrap && UnityEngine.Random.value < .2f)
                Give(UnityEngine.Random.value < .5f ? Material.Cable : Material.EletronicParts, 1);
            return true;
        }

        private void Give(Material material, int amount)
        {
            GameHandler.Inventory.Add(material, amount);
            ObjectiveService.Report("collect", $"{material}", amount);
            Collected?.Invoke(material, amount);
        }

        private void UseTarget()
        {
            if (ViewHandler.IsOpen || Target == null || Target.Node != null) return;
            Use(Target);
        }

        public bool Use(WorldObject item)
        {
            if (item.IsUsed) return false;

            switch (item.Kind)
            {
                case WorldObjectKind.Crate:
                    WorldService.Instance.Use(item);
                    Chips.Create("ChipWood", item.Position + Vector3.up * .5f, 6);
                    foreach (var loot in Loot.Get(item.Id, item.Value)) Give(loot.Key, loot.Value);
                    ObjectiveService.Report("open", "Crate", 1);
                    GameHandler.Progress.AddXp(CrateXp * Mathf.Max(1, item.Value));
                    return true;

                case WorldObjectKind.Log:
                    WorldService.Instance.Use(item);
                    ObjectiveService.Report("log", $"{item.Value}", 1);
                    GameHandler.Progress.AddXp(LogXp);
                    LogFound?.Invoke(item.Value);
                    return true;

                case WorldObjectKind.Beacon:
                    if (!Pay(BeaconCost)) return false;
                    WorldService.Instance.Use(item);
                    WorldService.Instance.Discovery.Discover(item.Position, 46);
                    ObjectiveService.Report("beacon", $"{WorldService.Instance.GetRegion(item.Position)}", 1);
                    GameHandler.Progress.AddXp(BeaconXp);
                    Toast.ShowToast(ToastType.Success, Locale.Translate["World"]["BeaconTitle"], Locale.Translate["World"]["BeaconOn"]);
                    return true;

                case WorldObjectKind.Monolith:
                    var missing = WorldService.Instance.Map.Beacons.Count(x => !x.IsUsed);
                    if (missing > 0)
                    {
                        Warn(string.Format(Locale.Translate["World"]["NeedsBeacons"], missing));
                        return false;
                    }

                    if (!Pay(MonolithCost)) return false;
                    WorldService.Instance.Use(item);
                    ObjectiveService.Report("signal", "Monolith", 1);
                    GameHandler.Progress.AddXp(MonolithXp);
                    SignalSent?.Invoke();
                    return true;

                case WorldObjectKind.ShipConsole:
                    ConsoleUsed?.Invoke();
                    return true;

                default:
                    return false;
            }
        }

        private static bool Pay(MachineModel.ResourcesToBuildObject[] cost)
        {
            if (GameHandler.Inventory.TryConsume(cost)) return true;

            Warn($"{Locale.Translate["World"]["Needs"]} {GetText(cost)}");
            return false;
        }

        public static string GetText(IEnumerable<MachineModel.ResourcesToBuildObject> cost)
        {
            return string.Join(", ", cost.Select(x => $"{x.Amount} {PixelUi.GetName(x.Material)}"));
        }

        private static void Warn(string message)
        {
            Toast.ShowToast(ToastType.Warning, Locale.Translate["World"]["CannotUse"], message);
        }
    }
}
