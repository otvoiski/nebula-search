using System.Collections.Generic;
using System.Linq;
using Assets.Data.Combat;
using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.World
{
    /// <summary>
    /// Controls of the ship: hull, fuel, take off and, in orbit, where to land
    /// </summary>
    public class ShipScreen : WorldScreen
    {
        private const float LeftWidth = 262;
        private const float RightLeft = Side + LeftWidth + 18;
        private const float RightWidth = 372;
        private const float SiteHeight = 34;
        private const float SiteSpace = 3;
        private const int SiteMaterials = 4;

        private readonly List<(ShipSite Site, Image Image)> _buttons = new List<(ShipSite, Image)>();
        private PixelBar _hull, _fuel, _alert;
        private Text _hullText, _fuelText, _alertText, _turrets, _food, _info;
        private Button _repair, _refuel, _launch, _land;
        private Text _repairText, _launchText;
        private RectTransform _ground, _orbit;
        private Image _fade;
        private ShipSite _selected;

        // Opened by the console of the ship
        protected override string Key => null;
        protected override Vector2 Size => new Vector2(690, 500);

        protected override void Build()
        {
            var locale = Locale.Translate["Ship"];
            Title.text = locale["Title"].ToUpper();

            (_hull, _hullText) = AddBar("Hull", locale["Hull"], "BarGreen", 0);
            _repair = AddButton(Window, "Repair", "", Side, Top + 50, LeftWidth, 34);
            _repairText = _repair.GetComponentInChildren<Text>();
            _repair.onClick.AddListener(() => ShipService.Instance.Repair());

            (_fuel, _fuelText) = AddBar("Fuel", locale["Fuel"], "BarBlue", 100);
            _refuel = AddButton(Window, "Refuel", locale["Refuel"], Side, Top + 150, LeftWidth, 34);
            _refuel.onClick.AddListener(() => ShipService.Instance.Refuel());
            AddText(Window, "Fuels", locale["Fuels"], PixelUi.MutedColor, Side, Top + 188, LeftWidth, 56, TextAnchor.UpperLeft);

            (_alert, _alertText) = AddBar("Alert", locale["Alert"], "BarRed", 256);
            _turrets = AddText(Window, "Turrets", "", Color.white, Side, Top + 312, LeftWidth, 20);
            _food = AddText(Window, "Food", "", Color.white, Side, Top + 336, LeftWidth, 20);

            CreateGround();
            CreateOrbit();

            _fade = PixelUi.CreateIcon(transform, "Fade", null);
            _fade.color = Color.clear;
            _fade.transform.SetAsFirstSibling();

            InteractionService.Instance.ConsoleUsed += Open;
            ShipService.Instance.Moved += () => _selected = null;
        }

        private (PixelBar, Text) AddBar(string itemName, string text, string sprite, float y)
        {
            AddText(Window, $"{itemName}Title", text, PixelUi.SubtitleColor, Side, Top + y, 150, 20);
            var amount = AddText(Window, $"{itemName}Amount", "", Color.white, Side + 150, Top + y, LeftWidth - 150, 20, TextAnchor.MiddleRight);
            return (PixelUi.Place(PixelBar.Create(Window, itemName, sprite), Side, Top + y + 24, LeftWidth, PixelBar.Height), amount);
        }

        private void CreateGround()
        {
            var locale = Locale.Translate["Ship"];
            _ground = PixelUi.Place(PixelUi.Create(Window, "Ground"), RightLeft, Top, RightWidth, 400);
            AddText(_ground, "LaunchTitle", locale["LaunchTitle"], PixelUi.SubtitleColor, 0, 0, RightWidth, 20);
            AddText(_ground, "LaunchHelp", locale["LaunchHelp"], Color.white, 0, 28, RightWidth, 190, TextAnchor.UpperLeft);
            _info = AddText(_ground, "Info", "", PixelUi.BadColor, 0, 322, RightWidth, 20, TextAnchor.MiddleCenter);
            _launch = AddButton(_ground, "Launch", "", 0, 350, RightWidth, 44);
            _launchText = _launch.GetComponentInChildren<Text>();
            _launch.onClick.AddListener(ToggleEngines);
        }

        private void CreateOrbit()
        {
            var locale = Locale.Translate["Ship"];
            _orbit = PixelUi.Place(PixelUi.Create(Window, "Orbit"), RightLeft, Top, RightWidth, 400);
            _land = AddButton(_orbit, "Land", locale["Land"].ToUpper(), 0, 350, RightWidth, 44);
            _land.onClick.AddListener(LandOnSelected);
        }

        /// <summary>
        /// Only when it opens the first time, because finding the places takes some time
        /// </summary>
        private void CreateSites()
        {
            var locale = Locale.Translate["Ship"];
            var sites = ShipService.Instance.Sites;
            for (var i = 0; i < sites.Count; i++)
            {
                var site = sites[i];
                var info = RegionInfo.Get(site.Region);
                var button = PixelUi.Place(PixelUi.CreateButton(_orbit, $"Site {site.Region}"), 0, i * (SiteHeight + SiteSpace), RightWidth, SiteHeight);
                button.onClick.AddListener(() => _selected = site);
                _buttons.Add((site, button.GetComponent<Image>()));

                AddText(button.transform, "Name", Locale.Translate["Region"][$"{site.Region}"], Color.white, 10, 0, 156, SiteHeight);
                var color = info.Danger >= 4 ? PixelUi.BadColor : info.Danger >= 2 ? PixelUi.TitleColor : PixelUi.GoodColor;
                AddText(button.transform, "Danger", string.Format(locale["Danger"], info.Danger), color, 166, 0, 70, SiteHeight);

                var materials = info.Materials.OrderByDescending(x => x.Value).Take(SiteMaterials).ToList();
                for (var j = 0; j < materials.Count; j++)
                    PixelUi.Place(PixelUi.CreateIcon(button.transform, $"{materials[j].Item}", PixelUi.GetIcon(materials[j].Item)),
                        RightWidth - 8 - (SiteMaterials - j) * PixelUi.IconSize, 1, PixelUi.IconSize, PixelUi.IconSize);
            }
        }

        private void ToggleEngines()
        {
            var ship = ShipService.Instance;
            if (ship.State == ShipState.Launching)
            {
                ship.StopEngines();
                return;
            }

            Close();
            ship.Launch();
        }

        private void LandOnSelected()
        {
            var site = _selected;
            if (site == null) return;
            Close();
            ShipService.Instance.Land(site);
        }

        private void Update()
        {
            if (_fade == null) return;
            _fade.color = new Color(0, 0, 0, ShipService.Instance.Fade);

            if (!IsShown) return;
            if (ShipService.Instance.State == ShipState.Flying) Close();
            else Refresh();
        }

        protected override void Refresh()
        {
            var ship = ShipService.Instance;
            var locale = Locale.Translate["Ship"];
            var alert = AlertService.Instance;

            var hull = ship.Hull.IsDead ? 0 : ship.Hull.Current;
            _hull.Show(hull, ship.Hull.Max);
            _hullText.text = $"{Mathf.FloorToInt(hull / ship.Hull.Max * 100)}%";
            _repair.interactable = hull < ship.Hull.Max && GameHandler.Inventory.Has(new[] { ship.RepairCost });
            _repairText.text = string.Format(locale["Repair"], InteractionService.GetText(new[] { ship.RepairCost }));

            _fuel.Show(ship.Fuel, ShipService.MaxFuel);
            _fuelText.text = $"{Mathf.FloorToInt(ship.Fuel)}/{ShipService.MaxFuel}";
            _refuel.interactable = ship.Fuel < ShipService.MaxFuel;

            _alert.Show(alert.Level, 1);
            _alertText.text = $"{Mathf.FloorToInt(alert.Level * 100)}%";
            _turrets.text = string.Format(locale["Turrets"], ship.Turrets, ShipService.MaxTurrets);
            _food.text = string.Format(locale["Food"], FoodService.Instance.GetMinutesOnBoard());

            Subtitle.text = locale[ship.IsInOrbit ? "ChooseSite" : "Subtitle"];
            _ground.gameObject.SetActive(!ship.IsInOrbit);
            _orbit.gameObject.SetActive(ship.IsInOrbit);

            if (ship.IsInOrbit)
            {
                if (_buttons.Count == 0) CreateSites();
                foreach (var (site, image) in _buttons)
                    image.sprite = PixelUi.GetSprite(site == _selected ? "ButtonSelected" : "Button");
                _land.interactable = _selected != null;
                return;
            }

            var isLaunching = ship.State == ShipState.Launching;
            var reason = isLaunching ? null : ship.GetReasonToStay();
            _info.text = reason == null ? "" : locale[reason];
            _launch.interactable = reason == null;
            _launchText.text = locale[isLaunching ? "StopEngines" : "Launch"].ToUpper();
        }
    }
}
