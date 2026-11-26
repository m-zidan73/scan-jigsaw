using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// Builds the uGUI from code in the cartoon wood style (see <see cref="UiTheme"/>): wood-plank
    /// panels in a stone frame, chunky red buttons (green when selected), cream text with a soft
    /// shadow, and yellow ribbons for titles.
    /// </summary>
    public static class UiFactory
    {
        /// <summary>Panels built with this colour get the wood-plank sprite.</summary>
        public static readonly Color PanelColor = new Color32(0x4A, 0x33, 0x26, 255);
        public static readonly Color ButtonColor = new Color32(0xE2, 0x53, 0x3F, 255);
        public static readonly Color ButtonSelected = new Color32(0x7B, 0xB1, 0x3A, 255);
        public static readonly Color TextColor = new Color32(0xFF, 0xF6, 0xE6, 255);
        /// <summary>Brown inset bars (like a score strip) for read-only lines.</summary>
        public static readonly Color InsetColor = new Color32(0x7A, 0x52, 0x36, 255);
        static readonly Color ShadowColor = new Color(0.12f, 0.06f, 0.03f, 0.7f);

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
            if (color == PanelColor)
            {
                img.sprite = UiTheme.WoodPanel;
                img.type = Image.Type.Tiled; // frame stays crisp, planks repeat
                img.color = Color.white;
            }
            else img.color = color;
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
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ShadowColor;
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        /// <summary>A yellow ribbon with a brown title on it, for the top of a panel.</summary>
        public static Image Ribbon(Transform parent, string text, int fontSize = 36)
        {
            var img = Rect(parent, text + " Ribbon").gameObject.AddComponent<Image>();
            img.sprite = UiTheme.Ribbon;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var label = Label(img.transform, text, fontSize);
            label.fontStyle = FontStyle.Bold;
            label.color = UiTheme.RibbonText;
            label.GetComponent<Shadow>().effectColor = new Color(1f, 0.95f, 0.75f, 0.6f);
            Stretch(label.rectTransform).offsetMin = new Vector2(0f, 8f);
            return img;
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
            img.sprite = UiTheme.ButtonShape;
            img.type = Image.Type.Sliced;
            var button = img.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            button.colors = colors;
            var text = Label(img.transform, label, fontSize);
            text.fontStyle = FontStyle.Bold;
            Stretch(text.rectTransform).offsetMin = new Vector2(0f, 6f); // sit on the face, above the lip
            button.onClick.AddListener(() =>
            {
                ScanJigsaw.Game.SoundHooks.Play(ScanJigsaw.Game.SoundCue.UiClick);
                onClick?.Invoke();
            });
            return button;
        }
    }
}
