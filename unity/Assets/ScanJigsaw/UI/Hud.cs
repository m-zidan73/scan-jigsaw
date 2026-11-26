using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// In-game bar: Menu, "placed / total" with a progress bar, and the timer at the top;
    /// Clues, Hint, Tidy, Restart (with a confirm) and the ghost button at the bottom. Also hosts
    /// the clue cards. The ghost button shows or hides the ghost model and lights up while it is
    /// shown; it is hidden on Hard and with 100 pieces, where there is no ghost.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        Text _count, _timer;
        RectTransform _fill;
        GameObject _confirm;
        Image _ghostButton;
        Button _edgesButton;
        public ClueTray Clues { get; private set; }
        public PuzzleSession Session { get; set; }

        public static Hud Build(Transform canvas, GameFlow flow)
        {
            var root = UiFactory.Stretch(UiFactory.Rect(canvas, "HUD"));
            var hud = root.gameObject.AddComponent<Hud>();

            var clueLayer = UiFactory.Stretch(UiFactory.Rect(root, "Clue Cards"));
            hud.Clues = clueLayer.gameObject.AddComponent<ClueTray>();

            var top = UiFactory.Panel(root, UiFactory.PanelColor, "Top Bar");
            UiFactory.Place(top.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(900f, 70f));
            var menu = UiFactory.Button(top.transform, "Menu", flow.BackToMenu, 26);
            UiFactory.Place((RectTransform)menu.transform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(130f, 52f));
            Tooltip.Attach(menu.gameObject, () => "Back to the scans (your puzzle is saved)");
            var keys = UiFactory.Button(top.transform, "Keys", flow.OpenSettings, 24);
            UiFactory.Place((RectTransform)keys.transform, new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(96f, 52f));
            Tooltip.Attach(keys.gameObject, () => "Change keys, or pick the touchpad preset");
            hud._count = UiFactory.Label(top.transform, "0 / 0", 30);
            UiFactory.Place(hud._count.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-110f, 0f), new Vector2(170f, 50f));
            var track = UiFactory.Panel(top.transform, new Color(0f, 0f, 0f, 0.35f), "Track");
            UiFactory.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(110f, 0f), new Vector2(260f, 22f));
            var fill = UiFactory.Panel(track.transform, UiFactory.ButtonSelected, "Fill");
            hud._fill = fill.rectTransform;
            hud._fill.anchorMin = Vector2.zero;
            hud._fill.anchorMax = new Vector2(0f, 1f);
            hud._fill.offsetMin = hud._fill.offsetMax = Vector2.zero;
            hud._timer = UiFactory.Label(top.transform, "00:00", 30, TextAnchor.MiddleRight);
            UiFactory.Place(hud._timer.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(130f, 50f));

            var bottom = UiFactory.Panel(root, UiFactory.PanelColor, "Bottom Bar");
            UiFactory.Place(bottom.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(914f, 84f));
            string[] labels = { "Clues", "Hint", "Tidy", "Edges", "Restart" };
            System.Action[] actions = { () => hud.Clues.Toggle(), flow.Hint, flow.Tidy, flow.ShowEdges, () => hud._confirm.SetActive(true) };
            System.Func<string>[] tips =
            {
                () => "Photos of the finished model",
                () => "Press again for more help: the piece, then its slot, then its rotation. Each hint adds time.",
                () => "Spread the loose pieces out, fronts facing you",
                () => hud.Session != null && hud.Session.EdgePieceIds.Count > 0
                    ? "Light up some of the pieces on the scan's open edge"
                    : "This scan has no open edge",
                () => "Start this puzzle over",
            };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = UiFactory.Button(bottom.transform, labels[i], actions[i], 28);
                UiFactory.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(16f + i * 162f, 0f), new Vector2(150f, 60f));
                Tooltip.Attach(b.gameObject, tips[i], TooltipSide.Above);
                if (i == 1) hud.HintLabel = b.GetComponentInChildren<Text>();
                if (i == 3) hud._edgesButton = b;
            }
            var ghost = UiFactory.IconButton(bottom.transform, UiFactory.GhostIcon(), "Ghost",
                () => { if (hud.Session != null) hud.Session.GhostVisible = !hud.Session.GhostVisible; });
            UiFactory.Place((RectTransform)ghost.transform, new Vector2(0f, 0.5f), new Vector2(16f + 5 * 162f, 0f), new Vector2(72f, 60f));
            hud._ghostButton = ghost.GetComponent<Image>();
            Tooltip.Attach(ghost.gameObject, () => "Show or hide the ghost model", TooltipSide.Above);

            var confirm = UiFactory.Panel(root, UiFactory.PanelColor, "Restart Confirm");
            UiFactory.Place(confirm.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 220f));
            var q = UiFactory.Label(confirm.transform, "Restart this puzzle? Placed pieces go back to the table.", 26);
            UiFactory.Place(q.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(480f, 90f));
            var yes = UiFactory.Button(confirm.transform, "Restart", () => { hud._confirm.SetActive(false); flow.Restart(); }, 26);
            UiFactory.Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(-110f, 24f), new Vector2(190f, 58f));
            var no = UiFactory.Button(confirm.transform, "Keep going", () => hud._confirm.SetActive(false), 26);
            UiFactory.Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(110f, 24f), new Vector2(190f, 58f));
            hud._confirm = confirm.gameObject;
            confirm.gameObject.SetActive(false);
            return hud;
        }

        void Update()
        {
            if (Session == null) return;
            _count.text = $"{Session.PlacedCount} / {Session.Total}";
            _fill.anchorMax = new Vector2(Session.Total > 0 ? (float)Session.PlacedCount / Session.Total : 0f, 1f);
            _timer.text = FormatTime(Session.ElapsedSeconds);
            bool ghostAllowed = RotationRules.GhostAllowed(Session.Rotation, Session.Total);
            if (_ghostButton.gameObject.activeSelf != ghostAllowed) _ghostButton.gameObject.SetActive(ghostAllowed);
            _ghostButton.color = Session.GhostVisible ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            _edgesButton.interactable = Session.EdgePieceIds.Count > 0;
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60:00}:{s % 60:00}";
        }

        // ---- Hint levels: GameFlow writes "Hint 2/3" here while a hint shows ----
        public Text HintLabel { get; private set; }
    }
}
