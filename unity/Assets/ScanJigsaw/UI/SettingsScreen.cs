using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Controls screen: a Mouse / Touchpad preset switch and one row per key action. Click an
    /// action's key, then press the new key (or the middle mouse button); Esc cancels. Opens on
    /// top of whatever screen is showing.
    /// </summary>
    public sealed class SettingsScreen : MonoBehaviour
    {
        static readonly GameAction[] Actions = (GameAction[])System.Enum.GetValues(typeof(GameAction));

        Text[] _keyLabels;
        Image _mousePreset, _touchPreset;
        int _capturing = -1;
        int _captureFrame;

        public bool Capturing => _capturing >= 0;

        public static SettingsScreen Build(Transform canvas)
        {
            var panel = UiFactory.Panel(canvas, UiFactory.PanelColor, "Settings");
            float height = 250f + Actions.Length * 64f;
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, height));
            var s = panel.gameObject.AddComponent<SettingsScreen>();
            var top = new Vector2(0.5f, 1f);

            var title = UiFactory.Ribbon(panel.transform, "Controls", 34);
            UiFactory.Place(title.rectTransform, top, new Vector2(0f, 26f), new Vector2(420f, 80f));

            var mouse = UiFactory.Button(panel.transform, "Mouse", () => s.UsePreset(KeyBindings.Preset.Mouse), 24);
            UiFactory.Place((RectTransform)mouse.transform, top, new Vector2(-95f, -76f), new Vector2(170f, 52f));
            Tooltip.Attach(mouse.gameObject, () => "Middle mouse button switches the axis");
            s._mousePreset = mouse.GetComponent<Image>();
            var touch = UiFactory.Button(panel.transform, "Touchpad", () => s.UsePreset(KeyBindings.Preset.Touchpad), 24);
            UiFactory.Place((RectTransform)touch.transform, top, new Vector2(95f, -76f), new Vector2(170f, 52f));
            Tooltip.Attach(touch.gameObject, () => "Tab switches the axis, so you never need a middle button");
            s._touchPreset = touch.GetComponent<Image>();

            s._keyLabels = new Text[Actions.Length];
            for (int i = 0; i < Actions.Length; i++)
            {
                int index = i;
                float y = -150f - i * 64f;
                var label = UiFactory.Label(panel.transform, KeyBindings.Label(Actions[i]), 24, TextAnchor.MiddleLeft);
                UiFactory.Place(label.rectTransform, top, new Vector2(-105f, y), new Vector2(230f, 52f));
                var key = UiFactory.Button(panel.transform, "", () => s.BeginCapture(index), 22);
                UiFactory.Place((RectTransform)key.transform, top, new Vector2(125f, y), new Vector2(200f, 52f));
                Tooltip.Attach(key.gameObject, () => "Click, then press the new key");
                s._keyLabels[i] = key.GetComponentInChildren<Text>();
            }

            var close = UiFactory.Button(panel.transform, "Close", () => s.gameObject.SetActive(false), 26);
            UiFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(180f, 56f));

            s.Refresh();
            panel.gameObject.SetActive(false);
            return s;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _capturing = -1;
            Refresh();
        }

        void UsePreset(KeyBindings.Preset preset)
        {
            KeyBindings.ApplyPreset(preset);
            _capturing = -1;
            Refresh();
        }

        void BeginCapture(int index)
        {
            _capturing = index;
            _captureFrame = Time.frameCount;
            Refresh();
        }

        void Update()
        {
            if (_capturing < 0 || Time.frameCount == _captureFrame) return;
            var pressed = KeyBindings.PressedThisFrame();
            if (pressed == null) return;
            if (pressed != "Key/escape") KeyBindings.Set(Actions[_capturing], pressed);
            _capturing = -1;
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < Actions.Length; i++)
                _keyLabels[i].text = i == _capturing ? "Press a key…" : KeyBindings.Describe(Actions[i]);
            var preset = KeyBindings.MatchingPreset();
            _mousePreset.color = preset == KeyBindings.Preset.Mouse ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
            _touchPreset.color = preset == KeyBindings.Preset.Touchpad ? UiFactory.ButtonSelected : UiFactory.ButtonColor;
        }
    }
}
