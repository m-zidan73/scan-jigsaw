using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Builds the placeholder uGUI from code: dark maroon panels, warm orange buttons, built-in
    /// font. Milestone 2 replaces the look; the layout and wiring stay.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color PanelColor = new Color32(0x4A, 0x14, 0x20, 235);
        public static readonly Color ButtonColor = new Color32(0xD9, 0x77, 0x2B, 255);
        public static readonly Color ButtonSelected = new Color32(0xF2, 0xB0, 0x4C, 255);
        public static readonly Color TextColor = new Color32(0xFF, 0xF1, 0xDC, 255);

        static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchors and sizes a rect: anchor in 0..1 of the parent, position and size in reference pixels.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, TextAnchor align = TextAnchor.MiddleCenter, string name = "Label")
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>A button showing <paramref name="icon"/> instead of text.</summary>
        public static Button IconButton(Transform parent, Texture2D icon, string name, Action onClick)
        {
            var button = Button(parent, "", onClick);
            button.gameObject.name = name + " Button";
            var go = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(button.transform, false);
            var raw = go.GetComponent<RawImage>();
            raw.texture = icon;
            raw.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(44f, 44f);
            return button;
        }

        static Texture2D _ghostIcon;

        /// <summary>A small white ghost (round head, wavy hem, two eyes) drawn once in code.</summary>
        public static Texture2D GhostIcon()
        {
            if (_ghostIcon != null) return _ghostIcon;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Ghost Icon", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f; // -1..1, v up
                bool head = u * u + (v - 0.15f) * (v - 0.15f) < 0.62f * 0.62f && v >= 0.15f;
                float hem = -0.78f + 0.12f * Mathf.Cos(u * Mathf.PI * 3f);
                bool body = Mathf.Abs(u) < 0.62f && v < 0.15f && v > hem;
                bool eye = (u + 0.22f) * (u + 0.22f) + (v - 0.2f) * (v - 0.2f) < 0.012f
                        || (u - 0.22f) * (u - 0.22f) + (v - 0.2f) * (v - 0.2f) < 0.012f;
                px[y * n + x] = (head || body) && !eye ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return _ghostIcon = tex;
        }

        public static Button Button(Transform parent, string label, Action onClick, int fontSize = 30)
        {
            var img = Panel(parent, ButtonColor, label + " Button");
            var button = img.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            button.colors = colors;
            var text = Label(img.transform, label, fontSize);
            Stretch(text.rectTransform);
            button.onClick.AddListener(() =>
            {
                ScanJigsaw.Game.SoundHooks.Play(ScanJigsaw.Game.SoundCue.UiClick);
                onClick?.Invoke();
            });
            return button;
        }
    }
}
