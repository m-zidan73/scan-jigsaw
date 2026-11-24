using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>"Cutting pieces…" with a progress bar fed by the cutter.</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        RectTransform _fill;
        Text _label;

        public static LoadingScreen Build(Transform canvas)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Loading");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 200f));
            var s = panel.gameObject.AddComponent<LoadingScreen>();
            s._label = UiFactory.Label(panel.transform, "Cutting pieces…", 36);
            UiFactory.Place(s._label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 60f));
            var track = UiFactory.Panel(panel.transform, new Color(0f, 0f, 0f, 0.35f), "Track");
            UiFactory.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(560f, 30f));
            var fill = UiFactory.Panel(track.transform, UiFactory.ButtonColor, "Fill");
            s._fill = fill.rectTransform;
            s._fill.anchorMin = Vector2.zero;
            s._fill.anchorMax = new Vector2(0f, 1f);
            s._fill.offsetMin = s._fill.offsetMax = Vector2.zero;
            return s;
        }

        public void Set(string label, float progress)
        {
            _label.text = label;
            _fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        }
    }
}
