using System;
using Assets.Data.Enum;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;
using Material = Assets.Data.Enum.Material;
using Random = UnityEngine.Random;

namespace Assets.Data.World
{
    public enum WorldEventKind
    {
        None,

        /// <summary>
        /// Rocks fall around the player, and leave rare resources
        /// </summary>
        MeteorShower,

        /// <summary>
        /// The solar panels work twice as much
        /// </summary>
        SolarStorm,

        /// <summary>
        /// It's night in the middle of the day
        /// </summary>
        Eclipse,

        /// <summary>
        /// The experience is doubled
        /// </summary>
        Aurora,

        /// <summary>
        /// A crate with good things falls from the sky
        /// </summary>
        SupplyDrop
    }

    /// <summary>
    /// Things that happen on the planet from time to time
    /// </summary>
    public class WorldEventService : MonoBehaviour
    {
        private const float MinWait = 150;
        private const float MaxWait = 270;
        private const float MeteorInterval = 1.6f;
        private const int FirstId = 2000000;

        private static readonly WorldEventKind[] _kinds =
        {
            WorldEventKind.SupplyDrop, WorldEventKind.MeteorShower, WorldEventKind.Aurora, WorldEventKind.SolarStorm, WorldEventKind.Eclipse
        };

        private float _wait;
        private float _meteorTimer;
        private int _nextId = FirstId;

        public static WorldEventService Instance { get; private set; }

        public WorldEventKind Current { get; private set; }

        public float TimeLeft { get; private set; }

        /// <summary>
        /// Last crate that fell and wasn't opened, to show it on the map
        /// </summary>
        public WorldObject Supply { get; private set; }

        /// <summary>
        /// The event that started, or None when it ends
        /// </summary>
        public event Action<WorldEventKind> Changed;

        private void Awake()
        {
            Instance = this;
            _wait = Random.Range(MinWait, MaxWait);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Current == WorldEventKind.None)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0) Begin(_kinds[Random.Range(0, _kinds.Length)]);
                return;
            }

            if (Current == WorldEventKind.MeteorShower) UpdateMeteors();

            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0) End();
        }

        public void Begin(WorldEventKind kind)
        {
            End();
            if (kind == WorldEventKind.None) return;

            Current = kind;
            switch (kind)
            {
                case WorldEventKind.MeteorShower:
                    TimeLeft = 26;
                    _meteorTimer = -3;
                    break;

                case WorldEventKind.SolarStorm:
                    TimeLeft = 60;
                    DayService.Instance.SunPower = 2;
                    break;

                case WorldEventKind.Eclipse:
                    TimeLeft = 50;
                    DayService.Instance.SunPower = 0;
                    break;

                case WorldEventKind.Aurora:
                    TimeLeft = 75;
                    GameHandler.Progress.XpBonus = 2;
                    break;

                case WorldEventKind.SupplyDrop:
                    TimeLeft = 8;
                    DropSupply();
                    break;
            }

            var locale = Locale.Translate["Event"];
            Toast.ShowToast(kind == WorldEventKind.MeteorShower ? ToastType.Warning : ToastType.Info, locale[$"{kind}"], locale[$"{kind}Text"]);
            Changed?.Invoke(kind);
        }

        public void End()
        {
            _wait = Random.Range(MinWait, MaxWait);
            if (Current == WorldEventKind.None) return;

            Current = WorldEventKind.None;
            TimeLeft = 0;
            DayService.Instance.SunPower = 1;
            GameHandler.Progress.XpBonus = 1;
            Changed?.Invoke(Current);
        }

        private void UpdateMeteors()
        {
            _meteorTimer += Time.deltaTime;
            if (_meteorTimer < MeteorInterval) return;
            _meteorTimer = Random.Range(-.8f, .4f);

            var player = WorldService.Instance.Player;
            if (player == null) return;
            var side = Random.insideUnitCircle * 8;
            DropMeteor(player.position + new Vector3(side.x, 0, side.y));
        }

        public void DropMeteor(Vector3 position)
        {
            position.y = WorldMap.FloorHeight;
            FallingObject.Create("Meteor", .55f, position, () =>
            {
                WorldDamage.Explode(position, 1.8f, 30);
                Chips.Create("Ember", position + Vector3.up * .3f, 12, 1.8f);
                Chips.Create("ChipStone", position + Vector3.up * .3f, 8, 1.6f);

                // Machines can't be covered by the resource
                if (Random.value > .55f || !CanLeave(position)) return;
                var material = Random.value < .6f ? Material.Iron : Random.value < .75f ? Material.Titanium : Material.NebulaCrystal;
                var item = WorldService.Instance.Map.AddResource(_nextId++, material, position, Random.Range(3, 8));
                WorldService.Instance.ShowObject(item);
            });
        }

        private void DropSupply()
        {
            var world = WorldService.Instance;
            var center = world.Player != null ? world.Player.position : Vector3.zero;
            var side = Random.insideUnitCircle.normalized * Random.Range(9f, 24f);
            var position = world.Map.FindFree(center + new Vector3(side.x, 0, side.y), 1);
            position.y = WorldMap.FloorHeight;
            var item = new WorldObject
            {
                Id = _nextId++,
                Kind = WorldObjectKind.Crate,
                Model = "Crate",
                Position = position,
                Value = Mathf.Min(5, Mathf.Max(2, 1 + GameHandler.Progress.Level / 2))
            };
            Supply = item;
            FallingObject.Create("Crate", 1, position, () =>
            {
                Chips.Create("ChipStone", position + Vector3.up * .2f, 8, 1.4f);
                world.AddObject(item);
            });
        }

        private static bool CanLeave(Vector3 position)
        {
            if (!WorldService.Instance.IsFree(position, .7f)) return false;
            foreach (var item in Physics.OverlapSphere(position + Vector3.up * .5f, 1))
                if (item.GetComponentInParent<Service.MachineService>() != null || item.CompareTag("Player")) return false;
            return true;
        }
    }
}
