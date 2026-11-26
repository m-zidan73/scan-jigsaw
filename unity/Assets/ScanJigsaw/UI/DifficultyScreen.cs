using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Shows the loaded scan turning on the stand, with rotate-90° buttons (for scans that aren't
    /// Y-up), three difficulty cards (Easy / Medium / Hard, each saying what it means), an
    /// Advanced section for picking the piece count and axes separately, and Play / Back.
    /// </summary>
    public sealed class DifficultyScreen : MonoBehaviour
    {
        static readonly int[] Counts = { 25, 50, 100 };
        static readonly (RotationLevel level, string label)[] AxisChoices =
            { (RotationLevel.Easy, "Y"), (RotationLevel.Medium, "X + Y"), (RotationLevel.Hard, "X + Y + Z") };

        GameFlow _flow;
        Image[] _presetCards;
        Text[] _presetTexts;
        Image[] _countButtons;
        Image[] _axisButtons;
        GameObject _advanced;
        Text _advancedLabel;
        Text _summary;
        Text _message;
        Button _play;

        public int PieceCount { get; private set; } = 25;
        public RotationLevel Rotation { get; private set; } = RotationLevel.Easy;

        public static DifficultyScreen Build(Transform canvas, GameFlow flow)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Difficulty");
            UiFactory.Place(panel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(520f, 1010f));
            var s = panel.gameObject.AddComponent<DifficultyScreen>();
            s._flow = flow;
            var top = new Vector2(0.5f, 1f);

            var title = UiFactory.Ribbon(panel.transform, "Set up the puzzle", 34);
            UiFactory.Place(title.rectTransform, top, new Vector2(0f, 26f), new Vector2(500f, 80f));

            var orient = UiFactory.Label(panel.transform, "Scan upside down or lying on its side?", 20);
            UiFactory.Place(orient.rectTransform, top, new Vector2(0f, -84f), new Vector2(480f, 30f));
            var rx = UiFactory.Button(panel.transform, "Rotate X 90°", () => flow.RotateScan(0), 22);
            UiFactory.Place((RectTransform)rx.transform, top, new Vector2(-115f, -118f), new Vector2(210f, 48f));
            var rz = UiFactory.Button(panel.transform, "Rotate Z 90°", () => flow.RotateScan(2), 22);
            UiFactory.Place((RectTransform)rz.transform, top, new Vector2(115f, -118f), new Vector2(210f, 48f));

            var heading = UiFactory.Label(panel.transform, "Difficulty", 28);
            UiFactory.Place(heading.rectTransform, top, new Vector2(0f, -190f), new Vector2(480f, 40f));

            // One card per preset: the name, then what it means.
            s._presetCards = new Image[Difficulty.Presets.Length];
            s._presetTexts = new Text[Difficulty.Presets.Length];
            for (int i = 0; i < Difficulty.Presets.Length; i++)
            {
                var p = Difficulty.Presets[i];
                var card = UiFactory.Button(panel.transform, "", () => s.Select(p.Pieces, p.Axes));
                UiFactory.Place((RectTransform)card.transform, top, new Vector2(0f, -236f - i * 92f), new Vector2(460f, 82f));
                var text = card.GetComponentInChildren<Text>();
                text.supportRichText = true;
                text.fontSize = 20;
                text.text = $"<size=30><b>{p.Name}</b></size>\n{Difficulty.Describe(p.Pieces, p.Axes)}";
                s._presetCards[i] = card.GetComponent<Image>();
                s._presetTexts[i] = text;
            }

            var adv = UiFactory.Button(panel.transform, "", s.ToggleAdvanced, 22);
            UiFactory.Place((RectTransform)adv.transform, top, new Vector2(0f, -526f), new Vector2(240f, 44f));
            s._advancedLabel = adv.GetComponentInChildren<Text>();

            // Advanced: piece count and axes chosen separately.
            var advanced = UiFactory.Rect(panel.transform, "Advanced");
            UiFactory.Stretch(advanced);
            s._advanced = advanced.gameObject;

            var pieces = UiFactory.Label(advanced, "Pieces", 22, TextAnchor.MiddleLeft);
            UiFactory.Place(pieces.rectTransform, top, new Vector2(-175f, -592f), new Vector2(110f, 56f));
            s._countButtons = new Image[Counts.Length];
            for (int i = 0; i < Counts.Length; i++)
            {
                int count = Counts[i];
                var b = UiFactory.Button(advanced, count.ToString(), () => s.Select(count, s.Rotation), 26);
                UiFactory.Place((RectTransform)b.transform, top, new Vector2(-40f + i * 112f, -592f), new Vector2(102f, 56f));
                s._countButtons[i] = b.GetComponent<Image>();
            }

            var axes = UiFactory.Label(advanced, "Axes", 22, TextAnchor.MiddleLeft);
            UiFactory.Place(axes.rectTransform, top, new Vector2(-175f, -660f), new Vector2(110f, 56f));
            s._axisButtons = new Image[AxisChoices.Length];
            for (int i = 0; i < AxisChoices.Length; i++)
            {
                var level = AxisChoices[i].level;
                var b = UiFactory.Button(advanced, AxisChoices[i].label, () => s.Select(s.PieceCount, level), 22);
                UiFactory.Place((RectTransform)b.transform, top, new Vector2(-40f + i * 112f, -660f), new Vector2(102f, 56f));
                s._axisButtons[i] = b.GetComponent<Image>();
            }

            // What you'll play, always visible (says "Custom" for a mix that isn't a preset).
            var inset = UiFactory.Panel(panel.transform, UiFactory.InsetColor, "Summary Strip");
            inset.sprite = UiTheme.ButtonShape; // rounded ends
            inset.type = Image.Type.Sliced;
            UiFactory.Place(inset.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 232f), new Vector2(470f, 50f));
            s._summary = UiFactory.Label(inset.transform, "", 20);
            s._summary.supportRichText = true;
            UiFactory.Stretch(s._summary.rectTransform).offsetMin = new Vector2(0f, 6f);

            s._message = UiFactory.Label(panel.transform, "", 20);
            UiFactory.Place(s._message.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(480f, 44f));

            s._play = UiFactory.Button(panel.transform, "Play", () => flow.PlayFromDifficulty(s.PieceCount, s.Rotation), 40);
            UiFactory.Place((RectTransform)s._play.transform, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(300f, 76f));
            var back = UiFactory.Button(panel.transform, "Back", flow.BackToMenu, 26);
            UiFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(200f, 56f));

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
            {
                _presetCards[i].color = i == preset ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
                _presetTexts[i].color = UiFactory.TextColor;
            }
            for (int i = 0; i < Counts.Length; i++)
                _countButtons[i].color = Counts[i] == pieces ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            for (int i = 0; i < AxisChoices.Length; i++)
                _axisButtons[i].color = AxisChoices[i].level == axes ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            string name = preset >= 0 ? Difficulty.Presets[preset].Name : "Custom";
            _summary.text = $"<b>{name}:</b> {Difficulty.Describe(pieces, axes)}";
        }

        void ToggleAdvanced() => SetAdvanced(!_advanced.activeSelf);

        void SetAdvanced(bool open)
        {
            _advanced.SetActive(open);
            _advancedLabel.text = open ? "Advanced ▲" : "Advanced ▼";
        }
    }
}
