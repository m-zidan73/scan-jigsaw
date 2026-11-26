using System.Collections.Generic;
using System.IO;
using ScanJigsaw.Game;
using ScanJigsaw.Import;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Title and scan choice: Continue (when a saved puzzle exists), one button per bundled
    /// sample, "Import scan…" (Editor file picker), and Controls.
    /// </summary>
    public sealed class ScanSelectScreen : MonoBehaviour
    {
        const float BaseHeight = 490f, ContinueRow = 84f;

        Text _status;
        RectTransform _panel;
        Button _continue;
        readonly List<(RectTransform rt, float y)> _shiftable = new();

        public static ScanSelectScreen Build(Transform canvas, GameFlow flow)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Scan Select");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, BaseHeight));
            var screen = panel.gameObject.AddComponent<ScanSelectScreen>();
            screen._panel = panel.rectTransform;
            var top = new Vector2(0.5f, 1f);

            var title = UiFactory.Ribbon(panel.transform, "Scan Jigsaw", 56);
            UiFactory.Place(title.rectTransform, top, new Vector2(0f, 34f), new Vector2(620f, 104f));

            screen._continue = UiFactory.Button(panel.transform, "Continue", flow.ContinueSaved, 30);
            UiFactory.Place((RectTransform)screen._continue.transform, top, new Vector2(0f, -110f), new Vector2(460f, 64f));
            screen._continue.GetComponent<Image>().color = UiFactory.ButtonSelected;
            Tooltip.Attach(screen._continue.gameObject, () => SaveStore.Read()?.Summary() ?? "");

            float y = -110f;
            foreach (var path in ScanLibrary.ListSamples())
            {
                var p = path;
                var name = Path.GetFileName(Path.GetDirectoryName(p));
                if (string.IsNullOrEmpty(name) || name == "Scans") name = Path.GetFileNameWithoutExtension(p);
                var b = UiFactory.Button(panel.transform, Pretty(name), () => flow.ChooseScan(p));
                screen.AddShiftable((RectTransform)b.transform, y, 460f);
                Tooltip.Attach(b.gameObject, () => "Cut this scan into a jigsaw");
                y -= 80f;
            }
#if UNITY_EDITOR
            var import = UiFactory.Button(panel.transform, "Import scan…", () =>
            {
                var path = UnityEditor.EditorUtility.OpenFilePanelWithFilters("Import scan", "", new[] { "Scans", "glb,gltf,obj" });
                if (!string.IsNullOrEmpty(path)) flow.ChooseScan(path);
            });
            screen.AddShiftable((RectTransform)import.transform, y - 10f, 460f);
            Tooltip.Attach(import.gameObject, () => "Load your own scan (.glb, .gltf or .obj)");
#endif
            var controls = UiFactory.Button(panel.transform, "Controls", flow.OpenSettings, 24);
            UiFactory.Place((RectTransform)controls.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(200f, 52f));
            Tooltip.Attach(controls.gameObject, () => "Change keys, or pick the touchpad preset");

            screen._status = UiFactory.Label(panel.transform, "", 22);
            UiFactory.Place(screen._status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(580f, 32f));
            screen.Refresh();
            return screen;
        }

        void AddShiftable(RectTransform rt, float y, float width)
        {
            UiFactory.Place(rt, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(width, 64f));
            _shiftable.Add((rt, y));
        }

        /// <summary>Shows Continue only when a saved puzzle exists, and fits the panel around it.</summary>
        public void Refresh()
        {
            bool hasSave = SaveStore.Exists;
            _continue.gameObject.SetActive(hasSave);
            float shift = hasSave ? ContinueRow : 0f;
            foreach (var (rt, y) in _shiftable) rt.anchoredPosition = new Vector2(0f, y - shift);
            _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, BaseHeight + shift);
        }

        void OnEnable()
        {
            if (_panel != null) Refresh();
        }

        public void SetStatus(string text) => _status.text = text;

        static string Pretty(string folder)
        {
            var s = folder.Replace('_', ' ').Replace("2k", "").Trim();
            return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : folder;
        }
    }
}
