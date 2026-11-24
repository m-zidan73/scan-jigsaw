using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Shows the loaded scan turning on the stand, with rotate-90° buttons (for scans that
    /// aren't Y-up), the piece count, the ghost toggle, and Play / Back.
    /// </summary>
    public sealed class DifficultyScreen : MonoBehaviour
    {
        static readonly int[] Counts = { 25, 50, 100 };

        GameFlow _flow;
        Image[] _countButtons;
        Text _ghostLabel;
        Text _message;
        Button _play;

        public int PieceCount { get; private set; } = 25;
        public bool GhostVisible { get; private set; } = true;

        public static DifficultyScreen Build(Transform canvas, GameFlow flow)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Difficulty");
            UiFactory.Place(panel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(520f, 720f));
            var s = panel.gameObject.AddComponent<DifficultyScreen>();
            s._flow = flow;

            var title = UiFactory.Label(panel.transform, "Set up the puzzle", 40);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(480f, 60f));

            var orient = UiFactory.Label(panel.transform, "Scan upside down or lying on its side?", 22);
            UiFactory.Place(orient.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(480f, 34f));
            var rx = UiFactory.Button(panel.transform, "Rotate X 90°", () => flow.RotateScan(0), 24);
            UiFactory.Place((RectTransform)rx.transform, new Vector2(0.5f, 1f), new Vector2(-115f, -145f), new Vector2(210f, 54f));
            var rz = UiFactory.Button(panel.transform, "Rotate Z 90°", () => flow.RotateScan(2), 24);
            UiFactory.Place((RectTransform)rz.transform, new Vector2(0.5f, 1f), new Vector2(115f, -145f), new Vector2(210f, 54f));

            var pieces = UiFactory.Label(panel.transform, "Number of pieces", 26);
            UiFactory.Place(pieces.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(480f, 40f));
            s._countButtons = new Image[Counts.Length];
            for (int i = 0; i < Counts.Length; i++)
            {
                int count = Counts[i];
                var b = UiFactory.Button(panel.transform, count.ToString(), () => s.SelectCount(count), 32);
                UiFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2((i - 1) * 140f, -290f), new Vector2(120f, 70f));
                s._countButtons[i] = b.GetComponent<Image>();
            }

            var ghost = UiFactory.Button(panel.transform, "", () => s.ToggleGhost(), 24);
            UiFactory.Place((RectTransform)ghost.transform, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(440f, 56f));
            s._ghostLabel = ghost.GetComponentInChildren<Text>();

            s._message = UiFactory.Label(panel.transform, "", 22);
            UiFactory.Place(s._message.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -480f), new Vector2(480f, 100f));

            s._play = UiFactory.Button(panel.transform, "Play", () => flow.PlayFromDifficulty(s.PieceCount, s.GhostVisible), 40);
            UiFactory.Place((RectTransform)s._play.transform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(300f, 80f));
            var back = UiFactory.Button(panel.transform, "Back", flow.BackToMenu, 26);
            UiFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(200f, 56f));

            s.SelectCount(25);
            s.RefreshGhost();
            return s;
        }

        /// <summary>Shows a load error (or clears it) and enables Play only when a scan is ready.</summary>
        public void SetMessage(string text, bool canPlay)
        {
            _message.text = text;
            _play.interactable = canPlay;
        }

        void SelectCount(int count)
        {
            PieceCount = count;
            for (int i = 0; i < Counts.Length; i++)
                _countButtons[i].color = Counts[i] == count ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
        }

        void ToggleGhost()
        {
            GhostVisible = !GhostVisible;
            RefreshGhost();
        }

        void RefreshGhost() => _ghostLabel.text = GhostVisible ? "Ghost model: on (easier)" : "Ghost model: off (harder)";
    }
}
