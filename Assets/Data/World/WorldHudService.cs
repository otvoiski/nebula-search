using System.Collections.Generic;
using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    /// <summary>
    /// Small map, time, level and objective on the right, and what the E key does on the bottom
    /// </summary>
    public class WorldHudService : MonoBehaviour
    {
        /// <summary>
        /// Space of the right side used by the small map
        /// </summary>
        private const float PanelWidth = 172;

        private const float Margin = 8;
        private const float MapSize = 148;
        private const float MapRange = 74;
        private const float PanelHeight = 252;
        private const float WideScreen = 950;

        /// <summary>
        /// Leaves space for the messages on the right
        /// </summary>
        private const float PromptLeft = -52;
        private const float ObjectiveWidth = 232;
        private const float ObjectiveHeight = 74;
        private const float GainTime = 2.2f;
        private const float RegionTime = 2.6f;
        private const int GainCount = 4;

        private RectTransform _bar;
        private MapView _map;
        private Text _region, _clock, _level;
        private Image _clockIcon;
        private PixelBar _levelBar, _collectBar, _objectiveBar;
        private Text _objective, _objectiveAmount;
        private RectTransform _objectivePanel;
        private RectTransform _prompt;
        private Text _promptText, _promptDetail;
        private Text _title, _titleDetail;
        private float _titleTime;
        private readonly List<(Material Material, int Amount, float Time)> _gains = new List<(Material, int, float)>();
        private readonly List<(RectTransform Item, Image Icon, Text Text)> _gainItems = new List<(RectTransform, Image, Text)>();

        /// <summary>
        /// Image shared with the screen of the map
        /// </summary>
        public static MapTexture Map { get; private set; }

        private void Start()
        {
            var world = WorldService.Instance;
            Map = new MapTexture(world.Map, world.Discovery);

            _bar = PixelUi.Create(transform, "WorldBar");
            CreatePanel();
            CreateObjective();
            CreatePrompt();
            CreateTitle();

            world.RegionChanged += ShowRegion;
            InteractionService.Instance.Collected += AddGain;
            ObjectiveService.Instance.Changed += ShowObjective;
            GameHandler.Progress.Changed += ShowLevel;
            ShowObjective();
            ShowLevel();
        }

        private void OnDestroy()
        {
            GameHandler.Progress.Changed -= ShowLevel;
            Map?.Destroy();
            Map = null;
        }

        #region Create

        private void CreatePanel()
        {
            var panel = PixelUi.CreateFrame(_bar, "Panel", "Window").rectTransform;
            PixelUi.Anchor(panel, Vector2.one, new Vector2(-Margin, -Margin), new Vector2(PanelWidth, PanelHeight));

            _map = PixelUi.Place(MapView.Create(panel, "Minimap", MapSize, MapRange), 10, 10, MapSize, MapSize);

            _region = AddText(panel, "Region", PixelUi.SubtitleColor, 10, 162, MapSize, 20, TextAnchor.MiddleCenter);
            _clockIcon = PixelUi.Place(PixelUi.CreateIcon(panel, "ClockIcon", PixelUi.GetSprite("World/Sun")), 10, 183, 24, 24);
            _clock = AddText(panel, "Clock", Color.white, 40, 184, MapSize - 30, 20);
            _level = AddText(panel, "Level", PixelUi.TitleColor, 10, 206, MapSize, 18);
            _levelBar = PixelUi.Place(PixelBar.Create(panel, "LevelBar", "BarBlue"), 10, 226, MapSize, PixelBar.Height);
        }

        private void CreateObjective()
        {
            _objectivePanel = PixelUi.CreateFrame(_bar, "Objective", "Window").rectTransform;
            PixelUi.Anchor(_objectivePanel, Vector2.one, new Vector2(-Margin, -Margin * 2 - PanelHeight), new Vector2(ObjectiveWidth, ObjectiveHeight));
            _objective = AddText(_objectivePanel, "Title", Color.white, 10, 6, ObjectiveWidth - 26, 36, TextAnchor.MiddleLeft);
            _objectiveAmount = AddText(_objectivePanel, "Amount", PixelUi.GoodColor, ObjectiveWidth - 74, 45, 58, 18, TextAnchor.MiddleRight);
            _objectiveBar = PixelUi.Place(PixelBar.Create(_objectivePanel, "Bar", "BarGreen"), 10, 46, ObjectiveWidth - 90, PixelBar.Height);
        }

        private void CreatePrompt()
        {
            _prompt = PixelUi.CreateFrame(_bar, "Prompt", "Window").rectTransform;
            PixelUi.Anchor(_prompt, new Vector2(.5f, 0), new Vector2(0, 52), new Vector2(300, 62));

            var key = PixelUi.Place(PixelUi.CreateFrame(_prompt, "Key", "Key"), 10, 9, 26, 26);
            var letter = PixelUi.CreateText(key.transform, "Text", alignment: TextAnchor.MiddleCenter);
            letter.text = "E";
            letter.color = PixelUi.KeyColor;
            _promptText = AddText(_prompt, "Text", Color.white, 44, 5, 240, 20);
            _promptDetail = AddText(_prompt, "Detail", PixelUi.MutedColor, 44, 24, 240, 18);
            _collectBar = PixelUi.Place(PixelBar.Create(_prompt, "Bar", "BarGreen"), 44, 42, 236, PixelBar.Height);
            _prompt.gameObject.SetActive(false);

            for (var i = 0; i < GainCount; i++)
            {
                var item = PixelUi.Create(_bar, $"Gain {i}");
                PixelUi.Anchor(item, new Vector2(.5f, 0), new Vector2(0, 120 + i * 28), new Vector2(220, 32));
                var icon = PixelUi.Place(PixelUi.CreateIcon(item, "Icon", null), 0, 0, 32, 32);
                var text = PixelUi.AddShadow(AddText(item, "Text", Color.white, 38, 0, 180, 32));
                item.gameObject.SetActive(false);
                _gainItems.Add((item, icon, text));
            }
        }

        /// <summary>
        /// Big name of the region that the player just entered
        /// </summary>
        private void CreateTitle()
        {
            _title = PixelUi.AddShadow(PixelUi.CreateText(_bar, "RegionTitle", PixelUi.BigText, TextAnchor.MiddleCenter));
            _title.color = PixelUi.TitleColor;
            PixelUi.Anchor(_title, new Vector2(.5f, 1), new Vector2(-40, -128), new Vector2(420, 36));
            _titleDetail = PixelUi.AddShadow(PixelUi.CreateText(_bar, "RegionDetail", alignment: TextAnchor.MiddleCenter));
            PixelUi.Anchor(_titleDetail, new Vector2(.5f, 1), new Vector2(-40, -164), new Vector2(420, 20));
            _title.gameObject.SetActive(false);
            _titleDetail.gameObject.SetActive(false);
        }

        private static Text AddText(Transform parent, string name, Color color, float x, float y, float width, float height,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = PixelUi.CreateText(parent, name, alignment: alignment);
            text.color = color;
            return PixelUi.Place(text, x, y, width, height);
        }

        #endregion Create

        private void Update()
        {
            if (_bar.gameObject.activeSelf == ViewHandler.IsOpen) _bar.gameObject.SetActive(!ViewHandler.IsOpen);
            if (ViewHandler.IsOpen) return;

            var world = WorldService.Instance;
            var day = DayService.Instance;
            var player = world.Player != null ? world.Player.position : Vector3.zero;
            _map.Show(Map, player);

            var kind = WorldEventService.Instance.Current;
            _region.text = kind == WorldEventKind.None
                ? Locale.Translate["Region"][$"{world.Region}"]
                : Locale.Translate["Event"][$"{kind}"];
            _region.color = kind == WorldEventKind.None ? PixelUi.SubtitleColor : PixelUi.TitleColor;
            _clock.text = $"{string.Format(Locale.Translate["World"]["Day"], day.Day)}   {day.Clock}";
            _clockIcon.sprite = PixelUi.GetSprite(day.IsNight ? "World/Moon" : "World/Sun");

            PlaceCenter();
            ShowPrompt();
            ShowGains();
            ShowTitle();
        }

        /// <summary>
        /// The size of the window can change at any moment
        /// </summary>
        private void PlaceCenter()
        {
            var x = _bar.rect.width >= WideScreen ? PromptLeft : 0;
            _prompt.anchoredPosition = new Vector2(x, _prompt.anchoredPosition.y);
            foreach (var (item, _, _) in _gainItems) item.anchoredPosition = new Vector2(x, item.anchoredPosition.y);
        }

        private void ShowLevel()
        {
            var progress = GameHandler.Progress;
            _level.text = $"{string.Format(Locale.Translate["World"]["Level"], progress.Level)}   {progress.LevelXp}/{progress.LevelSize}";
            _levelBar.Show(progress.LevelXp, progress.LevelSize);
        }

        private void ShowObjective()
        {
            // At the end of the story there is always a contract
            var service = ObjectiveService.Instance;
            var objective = service.Current ?? (service.Contracts.Count > 0 ? service.Contracts[0] : null);
            _objectivePanel.gameObject.SetActive(objective != null);
            if (objective == null) return;

            var amount = service.GetAmount(objective);
            _objective.text = service.GetTitle(objective);
            _objectiveAmount.text = $"{amount}/{objective.Amount}";
            _objectiveBar.Show(amount, objective.Amount);
        }

        private void ShowPrompt()
        {
            var target = InteractionService.Instance.Target;
            _prompt.gameObject.SetActive(target != null);
            if (target == null) return;

            var locale = Locale.Translate["World"];
            var isResource = target.Node != null;
            _collectBar.gameObject.SetActive(isResource);
            _promptDetail.gameObject.SetActive(!isResource);
            if (isResource)
            {
                var material = target.Node.Material;
                var level = InteractionService.GetLevel(material);
                var canCollect = GameHandler.Progress.Level >= level;
                _promptText.text = canCollect
                    ? $"{string.Format(locale["Collect"], PixelUi.GetName(material))} ({target.Node.Amount})"
                    : string.Format(locale["NeedsLevel"], level, PixelUi.GetName(material));
                _promptText.color = canCollect ? Color.white : PixelUi.BadColor;
                _collectBar.Show(InteractionService.Instance.Collecting, 1);
                return;
            }

            _promptText.color = Color.white;
            _promptText.text = locale[$"Use{target.Kind}"];
            _promptDetail.text = locale[$"Use{target.Kind}Text"];
        }

        private void AddGain(Material material, int amount)
        {
            // The same material only grows
            var index = _gains.FindIndex(x => x.Material == material);
            if (index >= 0)
            {
                _gains[index] = (material, _gains[index].Amount + amount, GainTime);
                return;
            }

            if (_gains.Count == GainCount) _gains.RemoveAt(0);
            _gains.Add((material, amount, GainTime));
        }

        private void ShowGains()
        {
            for (var i = _gains.Count - 1; i >= 0; i--)
            {
                _gains[i] = (_gains[i].Material, _gains[i].Amount, _gains[i].Time - Time.deltaTime);
                if (_gains[i].Time <= 0) _gains.RemoveAt(i);
            }

            for (var i = 0; i < GainCount; i++)
            {
                var (item, icon, text) = _gainItems[i];
                item.gameObject.SetActive(i < _gains.Count);
                if (i >= _gains.Count) continue;
                icon.sprite = PixelUi.GetIcon(_gains[i].Material);
                text.text = $"+{_gains[i].Amount} {PixelUi.GetName(_gains[i].Material)}";
            }
        }

        private void ShowRegion(Region region)
        {
            _title.text = Locale.Translate["Region"][$"{region}"].ToUpper();
            var danger = RegionInfo.Get(region).Danger;
            _titleDetail.text = danger == 0
                ? Locale.Translate["World"]["Safe"]
                : string.Format(Locale.Translate["World"]["Danger"], danger);
            _titleDetail.color = danger >= 4 ? PixelUi.BadColor : danger >= 2 ? PixelUi.TitleColor : PixelUi.GoodColor;
            _titleTime = RegionTime;
        }

        private void ShowTitle()
        {
            _titleTime -= Time.deltaTime;
            if (_titleTime > 0)
            {
                // Between the materials and the small map, or below them when there is no space
                var hasSpace = _bar.rect.width >= WideScreen;
                var x = hasSpace ? 88 : 0;
                var y = hasSpace ? -56 : -126;
                _title.rectTransform.anchoredPosition = new Vector2(x, y);
                _titleDetail.rectTransform.anchoredPosition = new Vector2(x, y - 36);
            }

            _title.gameObject.SetActive(_titleTime > 0);
            _titleDetail.gameObject.SetActive(_titleTime > 0);
        }
    }
}
