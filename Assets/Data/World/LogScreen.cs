using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.World
{
    /// <summary>
    /// Stories found on the black boxes, and the end of the game
    /// </summary>
    public class LogScreen : WorldScreen
    {
        private const float Width = 520;

        private Text _text;
        private string _title;
        private string _subtitle;
        private string _message;

        protected override string Key => null;
        protected override Vector2 Size => new Vector2(Width, 300);

        protected override void Start()
        {
            base.Start();
            InteractionService.Instance.LogFound += ShowLog;
            InteractionService.Instance.SignalSent += ShowEnd;
        }

        protected override void Build()
        {
            _text = AddText(Window, "Text", "", Color.white, Side, Top + 6, Width - Side * 2 - 4, 152, TextAnchor.UpperLeft);
            var close = AddButton(Window, "Close", $"{Locale.Translate["WindowsMachine"]["Close"]}  (Esc)", Side, 244, Width - Side * 2 - 4, 36);
            close.onClick.AddListener(Close);
        }

        protected override void Refresh()
        {
            Title.text = _title;
            Subtitle.text = _subtitle;
            _text.text = _message;
        }

        public void ShowLog(int number)
        {
            var locale = Locale.Translate["Log"];
            Show(locale[$"Title{number}"].ToUpper(), string.Format(locale["Number"], number, WorldMap.LogCount), locale[$"Text{number}"]);
        }

        private void ShowEnd()
        {
            var locale = Locale.Translate["Log"];
            Show(locale["EndTitle"].ToUpper(), locale["EndSubtitle"], locale["EndText"]);
        }

        private void Show(string title, string subtitle, string message)
        {
            _title = title;
            _subtitle = subtitle;
            _message = message;
            Open();
        }
    }
}
