using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>"Puzzle complete" with the time and piece count, Play again and Main menu.</summary>
    public sealed class WinPanel : MonoBehaviour
    {
        Text _stats;

        public static WinPanel Build(Transform canvas, GameFlow flow)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Win");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(640f, 260f));
            var w = panel.gameObject.AddComponent<WinPanel>();
            var title = UiFactory.Label(panel.transform, "Puzzle complete", 52);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(600f, 70f));
            w._stats = UiFactory.Label(panel.transform, "", 30);
            UiFactory.Place(w._stats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(600f, 44f));
            var again = UiFactory.Button(panel.transform, "Play again", flow.PlayAgain, 28);
            UiFactory.Place((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(-130f, 26f), new Vector2(230f, 62f));
            var menu = UiFactory.Button(panel.transform, "Main menu", flow.BackToMenu, 28);
            UiFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(130f, 26f), new Vector2(230f, 62f));
            return w;
        }

        public void Show(float seconds, int pieces)
        {
            _stats.text = $"{pieces} pieces in {Hud.FormatTime(seconds)}";
            gameObject.SetActive(true);
        }
    }
}
