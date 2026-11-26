using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// The cartoon wood look, drawn in code (no image files): dark wood-plank panels in a grey
    /// stone frame, chunky rounded buttons with a darker lower lip (white, tinted by the
    /// Image colour), and a yellow ribbon for titles.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color RibbonText = new Color32(0xB0, 0x5E, 0x26, 255);

        static Sprite _wood, _button, _ribbon;

        // Wood panel: 128 px, a 10 px stone frame; the 100 px middle tiles (4 planks of 25 px).
        const int PanelSize = 128, Frame = 10, PanelBorder = 14, PanelRadius = 14;

        public static Sprite WoodPanel => _wood != null ? _wood : (_wood = MakeWoodPanel());
        public static Sprite ButtonShape => _button != null ? _button : (_button = MakeButton());
        public static Sprite Ribbon => _ribbon != null ? _ribbon : (_ribbon = MakeRibbon());

        static readonly Color Stone = new Color32(0x6E, 0x6C, 0x70, 255);
        static readonly Color StoneLight = new Color32(0x92, 0x90, 0x94, 255);
        static readonly Color Outline = new Color32(0x2C, 0x26, 0x26, 255);
        static readonly Color WoodDark = new Color32(0x3A, 0x26, 0x1C, 255);
        static readonly Color WoodLight = new Color32(0x5A, 0x3C, 0x2B, 255);

        /// <summary>Signed distance from (x, y) to a rounded rectangle [0, w] x [0, h] with corner radius r (negative inside).</summary>
        static float RoundedRect(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r);
            float qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static Texture2D NewTexture(int w, int h, string name) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        static Sprite MakeWoodPanel()
        {
            var tex = NewTexture(PanelSize, PanelSize, "Wood Panel");
            var px = new Color[PanelSize * PanelSize];
            for (int y = 0; y < PanelSize; y++)
            for (int x = 0; x < PanelSize; x++)
            {
                float d = RoundedRect(x + 0.5f, y + 0.5f, PanelSize, PanelSize, PanelRadius);
                Color c;
                if (d > 0f) c = Color.clear;
                else if (d > -2f) c = Outline;
                else if (d > -Frame)
                {
                    // Stone frame, lighter toward its top-left edge.
                    float lit = (x + y) / (2f * PanelSize);
                    c = Color.Lerp(Stone, StoneLight, d > -4f ? 0.6f * lit + 0.2f : 0.3f * lit);
                }
                else if (d > -Frame - 2f) c = Outline;
                else
                {
                    // Wood planks, periodic over the 100 px middle so the tiled centre meets cleanly.
                    float u = Mathf.Repeat(x - PanelBorder, 100) / 100f, v = Mathf.Repeat(y - PanelBorder, 100) / 100f;
                    c = Color.Lerp(WoodDark, WoodLight, WoodGrain.Value(u, v, 5));
                }
                px[y * PanelSize + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            var b = PanelBorder;
            return Sprite.Create(tex, new Rect(0, 0, PanelSize, PanelSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeButton()
        {
            const int W = 64, H = 64, R = 14, Lip = 7;
            var tex = NewTexture(W, H, "Button");
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = RoundedRect(x + 0.5f, y + 0.5f, W, H, R);
                Color c;
                if (d > 0f) c = Color.clear;
                else if (d > -1.5f) c = new Color(0.35f, 0.3f, 0.3f, 1f); // dark outline (tinted by the colour)
                else
                {
                    // Face on top, darker lip along the bottom, a highlight band near the top.
                    float face = RoundedRect(x + 0.5f, y + 0.5f - Lip, W, H - Lip, R);
                    float shade = face <= -1.5f ? (y > H - 9 ? 1f : 0.93f) : 0.7f;
                    c = new Color(shade, shade, shade, 1f);
                }
                if (d > -1f && d <= 0f) c.a = Mathf.Clamp01(-d); // soft edge
                px[y * W + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16, 22, 16, 16));
        }

        static Sprite MakeRibbon()
        {
            const int W = 256, H = 64, Tail = 40, Band = 10;
            var tex = NewTexture(W, H, "Ribbon");
            var px = new Color[W * H];
            var yellow = new Color32(0xF8, 0xD5, 0x5E, 255);
            var yellowLight = new Color32(0xFC, 0xE8, 0x8C, 255);
            var orange = new Color32(0xE8, 0x95, 0x2E, 255);
            var orangeDark = new Color32(0xC4, 0x72, 0x22, 255);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int ex = Mathf.Min(x, W - 1 - x); // distance from the nearer end
                Color c = Color.clear;
                if (ex < Tail)
                {
                    // Tails: lower than the band, with a V notch cut into the outer end.
                    bool inTail = y >= 2 && y < H - Band - 2;
                    float notch = Mathf.Abs(y - (H - Band) * 0.5f) * 0.6f;
                    if (inTail && ex >= 14 - notch * 0.9f + 2f) c = ex > Tail - 6 ? orangeDark : orange;
                }
                if (ex >= Tail - 10 && y >= Band && y < H - 2)
                {
                    // Main band with a light top edge and a darker bottom edge.
                    c = y > H - 10 ? (Color)yellowLight : y < Band + 5 ? (Color)orange : (Color)yellow;
                }
                px[y * W + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(56, 0, 56, 0));
        }
    }
}
