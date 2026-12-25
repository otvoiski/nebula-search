using Assets.Data.Util;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Story, contracts and level of the player (J)
    /// </summary>
    public class ObjectiveScreen : WorldScreen
    {
        private const float Width = 600;
        private const float ContentWidth = Width - Side * 2 - 4;
        private const float LineHeight = 58;

        private RectTransform _content;

        protected override string Key => "<Keyboard>/j";
        protected override Vector2 Size => new Vector2(Width, 494);

        protected override void Build()
        {
            var locale = Locale.Translate["Objective"];
            Title.text = locale["Title"].ToUpper();
            Subtitle.text = locale["Subtitle"];
            _content = PixelUi.Place(PixelUi.Create(Window, "Content"), Side, Top, ContentWidth, 400);
        }

        protected override void Refresh()
        {
            PixelUi.Clear(_content);

            var locale = Locale.Translate["Objective"];
            var service = ObjectiveService.Instance;
            var progress = GameHandler.Progress;

            AddText(_content, "StoryTitle", string.Format(locale["Story"], service.StoryIndex, service.StoryCount), PixelUi.SubtitleColor, 0, 0, ContentWidth, 20);
            if (service.Current != null)
            {
                AddObjective(service.Current, 24);
                AddText(_content, "Text", locale[$"{service.Current.Id}Text"], PixelUi.MutedColor, 0, 26 + LineHeight, ContentWidth, 38, TextAnchor.UpperLeft);
            }
            else
            {
                AddText(_content, "Text", locale["End"], PixelUi.GoodColor, 0, 26, ContentWidth, 38, TextAnchor.UpperLeft);
            }

            AddText(_content, "ContractsTitle", locale["Contracts"], PixelUi.SubtitleColor, 0, 128, ContentWidth, 20);
            for (var i = 0; i < service.Contracts.Count; i++)
                AddObjective(service.Contracts[i], 152 + i * (LineHeight + 4));

            var level = string.Format(Locale.Translate["World"]["Level"], progress.Level);
            AddText(_content, "Level", $"{level}   {progress.LevelXp}/{progress.LevelSize} XP", PixelUi.TitleColor, 0, 344, 250, 20);
            AddText(_content, "Totals", string.Format(locale["Totals"],
                    progress.GetTotal("collect"), progress.GetTotal("open"), progress.GetTotal("kill"), progress.GetTotal("log"), WorldMap.LogCount),
                Color.white, 0, 368, ContentWidth, 20);
        }

        private void AddObjective(Objective objective, float y)
        {
            var service = ObjectiveService.Instance;
            var item = PixelUi.Place(PixelUi.CreateFrame(_content, objective.Id, "Slot"), 0, y, ContentWidth, LineHeight);

            AddText(item.transform, "Title", service.GetTitle(objective), Color.white, 10, 6, 300, 20);
            AddText(item.transform, "Amount", $"{service.GetAmount(objective)}/{objective.Amount}", PixelUi.GoodColor, 312, 6, 60, 20, TextAnchor.MiddleRight);

            var bar = PixelUi.Place(PixelBar.Create(item.transform, "Bar", "BarGreen"), 10, 32, 362, PixelBar.Height);
            bar.Show(service.GetAmount(objective), objective.Amount);

            var x = 386f;
            foreach (var reward in objective.Rewards)
            {
                PixelUi.Place(PixelUi.CreateIcon(item.transform, "Reward", PixelUi.GetIcon(reward.Material)), x, 2, 32, 32);
                AddText(item.transform, "RewardAmount", $"{reward.Amount}", Color.white, x + 36, 2, 40, 32);
                x += 80;
            }

            AddText(item.transform, "Xp", $"+{objective.Xp} XP", PixelUi.TitleColor, 390, 34, 150, 18);
        }
    }
}
