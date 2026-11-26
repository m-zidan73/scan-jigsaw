using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// In-game bar: Menu, "placed / total" with a progress bar, and the timer at the top;
    /// Clues, Tidy and Restart (with a confirm) at the bottom. Clues opens a small menu with
    /// every kind of help in one place: the photos, Hint, Edges (the floor's edge when the scan
    /// stands on scanned ground) and the ghost. The ghost item lights up while the ghost shows
    /// and is left out on Hard and with 100 pieces, where there is no ghost. Also hosts the clue
    /// cards and a short message line under the top bar.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        Text _count, _timer, _toast, _edgesLabel;
        RectTransform _fill;
        GameObject _confirm;
        Image _ghostButton, _photosButton, _cluesButton;
        Button _edgesButton;
        float _toastUntil, _toastSeconds;
        public ClueTray Clues { get; private set; }
        public PuzzleSession Session { get; set; }

        /// <summary>The menu the Clues button opens.</summary>
        public GameObject ClueMenu { get; private set; }

        /// <summary>The message line's current text ("" when nothing shows).</summary>
        public string ToastText => _toast != null && _toast.gameObject.activeSelf ? _toast.text : "";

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

            hud._toast = UiFactory.Label(root, "", 26, TextAnchor.MiddleCenter, "Message");
            UiFactory.Place(hud._toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(1100f, 44f));
            hud._toast.gameObject.SetActive(false);

            // Bottom bar: Clues (opens the help menu), Tidy, Restart.
            var bottom = UiFactory.Panel(root, UiFactory.PanelColor, "Bottom Bar");
            UiFactory.Place(bottom.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(502f, 84f));
            string[] labels = { "Clues", "Tidy", "Restart" };
            System.Action[] actions = { hud.ToggleClueMenu, flow.Tidy, () => hud._confirm.SetActive(true) };
            System.Func<string>[] tips =
            {
                () => "Help: photos, hints, edges and the ghost",
                () => "Spread the loose pieces out, fronts facing you",
                () => "Start over with a freshly cut puzzle",
            };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = UiFactory.Button(bottom.transform, labels[i], actions[i], 28);
                UiFactory.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(16f + i * 162f, 0f), new Vector2(150f, 60f));
                Tooltip.Attach(b.gameObject, tips[i], TooltipSide.Above);
                if (i == 0) hud._cluesButton = b.GetComponent<Image>();
            }

            // The Clues menu, a column above the Clues button.
            var clueMenu = UiFactory.Panel(bottom.transform, UiFactory.PanelColor, "Clue Menu");
            var menuRt = clueMenu.rectTransform;
            menuRt.anchorMin = menuRt.anchorMax = new Vector2(0f, 1f);
            menuRt.pivot = new Vector2(0f, 0f);
            menuRt.anchoredPosition = new Vector2(0f, 8f);
            menuRt.sizeDelta = new Vector2(262f, 4 * 64f + 24f);
            hud.ClueMenu = clueMenu.gameObject;
            Button Item(int row, string label, System.Action action, System.Func<string> tip)
            {
                var b = UiFactory.Button(clueMenu.transform, label, action, 26);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -12f - row * 64f);
                rt.sizeDelta = new Vector2(230f, 56f);
                Tooltip.Attach(b.gameObject, tip, TooltipSide.Left);
                return b;
            }
            hud._photosButton = Item(0, "Photos", () => hud.Clues.Toggle(), () => "Photos of the finished model").GetComponent<Image>();
            var hint = Item(1, "Hint", flow.Hint, () => "Press again for more help: the piece, then its slot, then its rotation. Each hint adds time.");
            hud.HintLabel = hint.GetComponentInChildren<Text>();
            hud._edgesButton = Item(2, "Edges", flow.ShowEdges, () => hud.EdgesTip());
            hud._edgesLabel = hud._edgesButton.GetComponentInChildren<Text>();
            var ghost = Item(3, "     Ghost", () => { if (hud.Session != null) hud.Session.GhostVisible = !hud.Session.GhostVisible; },
                () => "Show or hide the ghost model");
            ghost.gameObject.name = "Ghost Button";
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
            icon.transform.SetParent(ghost.transform, false);
            var raw = icon.GetComponent<RawImage>();
            raw.texture = UiFactory.GhostIcon();
            raw.raycastTarget = false;
            UiFactory.Place((RectTransform)icon.transform, new Vector2(0f, 0.5f), new Vector2(30f, 3f), new Vector2(36f, 36f));
            hud._ghostButton = ghost.GetComponent<Image>();
            clueMenu.gameObject.SetActive(false);

            var confirm = UiFactory.Panel(root, UiFactory.PanelColor, "Restart Confirm");
            UiFactory.Place(confirm.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 220f));
            var q = UiFactory.Label(confirm.transform, "Restart with a new cut? Every piece goes back to the table.", 26);
            UiFactory.Place(q.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(480f, 90f));
            var yes = UiFactory.Button(confirm.transform, "Restart", () => { hud._confirm.SetActive(false); flow.Restart(); }, 26);
            UiFactory.Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(-110f, 24f), new Vector2(190f, 58f));
            var no = UiFactory.Button(confirm.transform, "Keep going", () => hud._confirm.SetActive(false), 26);
            UiFactory.Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(110f, 24f), new Vector2(190f, 58f));
            hud._confirm = confirm.gameObject;
            confirm.gameObject.SetActive(false);
            return hud;
        }

        /// <summary>Opens or closes the Clues menu.</summary>
        public void ToggleClueMenu()
        {
            ClueMenu.SetActive(!ClueMenu.activeSelf);
            Tooltip.Hide();
        }

        /// <summary>Shows <paramref name="text"/> under the top bar for a few seconds, fading out at the end.</summary>
        public void Toast(string text, float seconds)
        {
            _toast.text = text;
            _toast.gameObject.SetActive(true);
            _toastSeconds = seconds;
            _toastUntil = Time.unscaledTime + seconds;
        }

        string EdgesTip()
        {
            if (Session == null || Session.EdgeHintIds.Count == 0) return "This scan has no open edge";
            return Session.HasFloor ? "Light up some of the pieces on the edge of the floor" : "Light up some of the pieces on the scan's open edge";
        }

        void Update()
        {
            if (_toast.gameObject.activeSelf)
            {
                float left = _toastUntil - Time.unscaledTime;
                if (left <= 0f) _toast.gameObject.SetActive(false);
                else _toast.color = new Color(UiFactory.TextColor.r, UiFactory.TextColor.g, UiFactory.TextColor.b, Mathf.Clamp01(left / Mathf.Min(1f, _toastSeconds)));
            }
            if (Session == null) return;
            _count.text = $"{Session.PlacedCount} / {Session.Total}";
            _fill.anchorMax = new Vector2(Session.Total > 0 ? (float)Session.PlacedCount / Session.Total : 0f, 1f);
            _timer.text = Session.Tutorial ? "Practice" : FormatTime(Session.ElapsedSeconds);
            bool ghostAllowed = RotationRules.GhostAllowed(Session.Rotation, Session.Total);
            if (_ghostButton.gameObject.activeSelf != ghostAllowed) _ghostButton.gameObject.SetActive(ghostAllowed);
            _ghostButton.color = Session.GhostVisible ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            _photosButton.color = Clues.Visible ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            _cluesButton.color = ClueMenu.activeSelf ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            _edgesButton.interactable = Session.EdgeHintIds.Count > 0;
            _edgesLabel.text = Session.HasFloor ? "Floor edge" : "Edges";
            var menuRt = (RectTransform)ClueMenu.transform;
            float height = (ghostAllowed ? 4 : 3) * 64f + 24f;
            if (!Mathf.Approximately(menuRt.sizeDelta.y, height)) menuRt.sizeDelta = new Vector2(menuRt.sizeDelta.x, height);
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
