using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.World
{
    /// <summary>
    /// The whole map (M), where the player travels between the beacons
    /// </summary>
    public class MapScreen : WorldScreen
    {
        private const float MapSize = 400;
        private const float ListLeft = Side + MapSize + 14;
        private const float ListWidth = 226;
        private const float TravelDistance = 7;
        private const float ShipDistance = 14;

        private readonly List<(Button Button, Text Text, WorldObject Beacon)> _buttons = new List<(Button, Text, WorldObject)>();
        private MapView _map;
        private Text _seen;
        private Text _hint;

        protected override string Key => "<Keyboard>/m";
        protected override Vector2 Size => new Vector2(690, 500);

        protected override void Build()
        {
            var locale = Locale.Translate["Map"];
            Title.text = locale["Title"].ToUpper();
            Subtitle.text = locale["Subtitle"];

            var slot = PixelUi.Place(PixelUi.CreateFrame(Window, "Slot", "Slot"), Side, Top, MapSize + 8, MapSize + 8);
            _map = MapView.Create(slot.transform, "MapView", MapSize, WorldMap.Size * 2);
            PixelUi.Stretch((RectTransform)_map.transform, 4);

            AddText(Window, "Beacons", locale["Beacons"], PixelUi.SubtitleColor, ListLeft, Top, ListWidth, 20);

            // The ship is always there
            AddDestination(null, 0);
            var beacons = WorldService.Instance.Map.Beacons.ToList();
            for (var i = 0; i < beacons.Count; i++) AddDestination(beacons[i], i + 1);

            _hint = AddText(Window, "Hint", "", PixelUi.MutedColor, ListLeft, Top + 318, ListWidth, 56, TextAnchor.UpperLeft);
            _seen = AddText(Window, "Seen", "", PixelUi.TitleColor, ListLeft, Top + 384, ListWidth, 20);
        }

        private void AddDestination(WorldObject beacon, int index)
        {
            var region = beacon == null ? Region.Crater : WorldService.Instance.GetRegion(beacon.Position);
            var button = AddButton(Window, $"Travel {region}", beacon == null ? Locale.Translate["Ship"]["Title"] : Locale.Translate["Region"][$"{region}"], ListLeft, Top + 26 + index * 36, ListWidth, 32);
            button.onClick.AddListener(() => Travel(beacon));
            _buttons.Add((button, button.GetComponentInChildren<Text>(), beacon));
        }

        protected override void Refresh()
        {
            var world = WorldService.Instance;
            _map.Show(WorldHudService.Map, Vector3.zero);
            _seen.text = string.Format(Locale.Translate["Map"]["Seen"], Mathf.RoundToInt(world.Discovery.Percent * 100));

            var canTravel = CanTravel();
            _hint.text = Locale.Translate["Map"][canTravel ? "Travel" : "TravelFar"];
            foreach (var (button, text, beacon) in _buttons)
            {
                var isOn = beacon == null || beacon.IsUsed;
                button.interactable = isOn && canTravel;
                text.color = isOn ? PixelUi.GoodColor : PixelUi.MutedColor;
            }
        }

        /// <summary>
        /// The travel starts on the ship or close to a beacon that is on
        /// </summary>
        public static bool CanTravel()
        {
            var world = WorldService.Instance;
            if (world.Player == null) return false;
            if (!ShipService.Instance.IsOnGround) return false;
            return Vector3.Distance(ShipService.Instance.Center, world.Player.position) < ShipDistance ||
                world.Map.Beacons.Any(x => x.IsUsed && Vector3.Distance(x.Position, world.Player.position) < TravelDistance);
        }

        public void Travel(WorldObject beacon)
        {
            if (!CanTravel() || beacon != null && !beacon.IsUsed) return;

            var world = WorldService.Instance;
            Close();
            world.MovePlayer(beacon == null ? world.SpawnPosition : world.Map.FindFree(beacon.Position + Vector3.forward * 1.8f, .5f));
            Toast.ShowToast(ToastType.Info, Locale.Translate["Map"]["Arrived"], Locale.Translate["Region"][$"{world.Region}"]);
        }
    }
}
