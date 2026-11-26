using System.IO;
using ScanJigsaw.Import;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>Title and scan choice: one button per bundled sample, plus "Import scan…" (Editor file picker).</summary>
    public sealed class ScanSelectScreen : MonoBehaviour
    {
        Text _status;

        public static ScanSelectScreen Build(Transform canvas, GameFlow flow)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Scan Select");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 640f));
            var screen = panel.gameObject.AddComponent<ScanSelectScreen>();

            var title = UiFactory.Ribbon(panel.transform, "Scan Jigsaw", 56);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 34f), new Vector2(620f, 104f));
            var sub = UiFactory.Label(panel.transform, "Turn a 3D scan into a jigsaw. Pick a scan:", 26);
            UiFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(680f, 40f));

            float y = -190f;
            foreach (var path in ScanLibrary.ListSamples())
            {
                var p = path;
                var name = Path.GetFileName(Path.GetDirectoryName(p));
                if (string.IsNullOrEmpty(name) || name == "Scans") name = Path.GetFileNameWithoutExtension(p);
                var b = UiFactory.Button(panel.transform, Pretty(name), () => flow.ChooseScan(p));
                UiFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(460f, 64f));
                y -= 80f;
            }
#if UNITY_EDITOR
            var import = UiFactory.Button(panel.transform, "Import scan…", () =>
            {
                var path = UnityEditor.EditorUtility.OpenFilePanelWithFilters("Import scan", "", new[] { "Scans", "glb,gltf,obj" });
                if (!string.IsNullOrEmpty(path)) flow.ChooseScan(path);
            });
            UiFactory.Place((RectTransform)import.transform, new Vector2(0.5f, 1f), new Vector2(0f, y - 10f), new Vector2(460f, 64f));
#endif
            screen._status = UiFactory.Label(panel.transform, "", 24);
            UiFactory.Place(screen._status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(680f, 40f));
            return screen;
        }

        public void SetStatus(string text) => _status.text = text;

        static string Pretty(string folder)
        {
            var s = folder.Replace('_', ' ').Replace("2k", "").Trim();
            return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : folder;
        }
    }
}
