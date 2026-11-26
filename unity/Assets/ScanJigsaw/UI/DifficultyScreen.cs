using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Shows the loaded scan turning on the stand, with a short menu: rotate-90° buttons (for
    /// scans that aren't Y-up), Easy / Medium / Hard, an Advanced section for picking the piece
    /// count and axes separately, and Play / Back. Buttons carry only a word or two; what each
    /// one means shows in a tooltip on hover.
    /// </summary>
    public sealed class DifficultyScreen : MonoBehaviour
    {
        static readonly int[] Counts = { 25, 50, 100 };
        static readonly (RotationLevel level, string label)[] AxisChoices =
            { (RotationLevel.Easy, "Y"), (RotationLevel.Medium, "X + Y"), (RotationLevel.Hard, "X + Y + Z") };

        GameFlow _flow;
        Image[] _presetCards;
        Image[] _countButtons;
        Image[] _axisButtons;
        GameObject _advanced;
        RectTransform _panel;
        const float ClosedHeight = 700f, OpenHeight = 780f;
        Text _advancedLabel;
        Text _message;
        Button _play;

        public int PieceCount { get; private set; } = 25;
        public RotationLevel Rotation { get; private set; } = RotationLevel.Easy;

        /// <summary>What the current choice means, e.g. "Easy: 25 pieces · 1 axis (Y) · ghost shown".</summary>
        public string Summary
        {
            get
            {
                int preset = Difficulty.Match(PieceCount, Rotation);
                string name = preset >= 0 ? Difficulty.Presets[preset].Name : "Custom";
                return $"{name}: {Difficulty.Describe(PieceCount, Rotation)}";
            }
        }

        public static DifficultyScreen Build(Transform canvas, GameFlow flow)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Difficulty");
            UiFactory.Place(panel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(460f, 780f));
            var s = panel.gameObject.AddComponent<DifficultyScreen>();
            s._flow = flow;
            s._panel = panel.rectTransform;
            var top = new Vector2(0.5f, 1f);

            var title = UiFactory.Ribbon(panel.transform, "Set up the puzzle", 34);
            UiFactory.Place(title.rectTransform, top, new Vector2(0f, 26f), new Vector2(460f, 80f));

            const string orientTip = "Scan upside down or lying on its side? Turn it until it stands upright.";
            var rx = UiFactory.Button(panel.transform, "Rotate X", () => flow.RotateScan(0), 22);
            UiFactory.Place((RectTransform)rx.transform, top, new Vector2(-100f, -76f), new Vector2(180f, 48f));
            Tooltip.Attach(rx.gameObject, () => orientTip);
            var rz = UiFactory.Button(panel.transform, "Rotate Z", () => flow.RotateScan(2), 22);
            UiFactory.Place((RectTransform)rz.transform, top, new Vector2(100f, -76f), new Vector2(180f, 48f));
            Tooltip.Attach(rz.gameObject, () => orientTip);

            // One button per preset, just its name; the details are in the tooltip.
            s._presetCards = new Image[Difficulty.Presets.Length];
            for (int i = 0; i < Difficulty.Presets.Length; i++)
            {
                var p = Difficulty.Presets[i];
                var card = UiFactory.Button(panel.transform, p.Name, () => s.Select(p.Pieces, p.Axes), 34);
                UiFactory.Place((RectTransform)card.transform, top, new Vector2(0f, -156f - i * 84f), new Vector2(380f, 72f));
                Tooltip.Attach(card.gameObject, () => Difficulty.Describe(p.Pieces, p.Axes));
                s._presetCards[i] = card.GetComponent<Image>();
            }

            var adv = UiFactory.Button(panel.transform, "", s.ToggleAdvanced, 22);
            UiFactory.Place((RectTransform)adv.transform, top, new Vector2(0f, -420f), new Vector2(220f, 44f));
            s._advancedLabel = adv.GetComponentInChildren<Text>();
            Tooltip.Attach(adv.gameObject, () => "Pick pieces and axes yourself.\nNow: " + s.Summary);

            // Advanced: piece count and axes chosen separately.
            var advanced = UiFactory.Rect(panel.transform, "Advanced");
            UiFactory.Stretch(advanced);
            s._advanced = advanced.gameObject;

            var pieces = UiFactory.Label(advanced, "Pieces", 22, TextAnchor.MiddleLeft);
            UiFactory.Place(pieces.rectTransform, top, new Vector2(-160f, -480f), new Vector2(100f, 52f));
            s._countButtons = new Image[Counts.Length];
            for (int i = 0; i < Counts.Length; i++)
            {
                int count = Counts[i];
                var b = UiFactory.Button(advanced, count.ToString(), () => s.Select(count, s.Rotation), 26);
                UiFactory.Place((RectTransform)b.transform, top, new Vector2(-40f + i * 100f, -480f), new Vector2(92f, 52f));
                s._countButtons[i] = b.GetComponent<Image>();
            }

            var axes = UiFactory.Label(advanced, "Axes", 22, TextAnchor.MiddleLeft);
            UiFactory.Place(axes.rectTransform, top, new Vector2(-160f, -542f), new Vector2(100f, 52f));
            s._axisButtons = new Image[AxisChoices.Length];
            for (int i = 0; i < AxisChoices.Length; i++)
            {
                var level = AxisChoices[i].level;
                var b = UiFactory.Button(advanced, AxisChoices[i].label, () => s.Select(s.PieceCount, level), 20);
                UiFactory.Place((RectTransform)b.transform, top, new Vector2(-40f + i * 100f, -542f), new Vector2(92f, 52f));
                Tooltip.Attach(b.gameObject, () => "A held piece turns around " + RotationRules.AxesLabel(level));
                s._axisButtons[i] = b.GetComponent<Image>();
            }

            s._message = UiFactory.Label(panel.transform, "", 20);
            UiFactory.Place(s._message.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 172f), new Vector2(420f, 30f));

            s._play = UiFactory.Button(panel.transform, "Play", () => flow.PlayFromDifficulty(s.PieceCount, s.Rotation), 40);
            UiFactory.Place((RectTransform)s._play.transform, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(280f, 76f));
            Tooltip.Attach(s._play.gameObject, () => s.Summary);
            var back = UiFactory.Button(panel.transform, "Back", flow.BackToMenu, 26);
            UiFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(180f, 56f));

            s.SetAdvanced(false);
            s.Select(Difficulty.Presets[0].Pieces, Difficulty.Presets[0].Axes);
            return s;
        }

        /// <summary>Shows a load error (or clears it) and enables Play only when a scan is ready.</summary>
        public void SetMessage(string text, bool canPlay)
        {
            _message.text = text;
            _play.interactable = canPlay;
        }

        void Select(int pieces, RotationLevel axes)
        {
            PieceCount = pieces;
            Rotation = axes;
            int preset = Difficulty.Match(pieces, axes);
            for (int i = 0; i < _presetCards.Length; i++)
                _presetCards[i].color = i == preset ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            for (int i = 0; i < Counts.Length; i++)
                _countButtons[i].color = Counts[i] == pieces ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            for (int i = 0; i < AxisChoices.Length; i++)
                _axisButtons[i].color = AxisChoices[i].level == axes ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
        }

        void ToggleAdvanced() => SetAdvanced(!_advanced.activeSelf);

        void SetAdvanced(bool open)
        {
            _advanced.SetActive(open);
            _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, open ? OpenHeight : ClosedHeight); // no empty gap when closed
            _advancedLabel.text = open ? "Advanced ▲" : "Advanced ▼";
        }
    }
}
