using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// A wood-grain texture made in code: four planks with wavy grain lines and dark seams,
    /// periodic in both directions so it tiles without a visible edge.
    /// </summary>
    public static class WoodGrain
    {
        static readonly Color Dark = new Color32(0x5A, 0x35, 0x20, 255);
        static readonly Color Light = new Color32(0xA8, 0x70, 0x3F, 255);
        static readonly Color Seam = new Color32(0x2E, 0x1B, 0x11, 255);

        /// <summary>Grain brightness 0..1 at (u, v) in 0..1, periodic in both. Shared with the UI wood panels.</summary>
        public static float Value(float u, float v, int seed, int planks = 4, int lines = 22)
        {
            float plankF = v * planks;
            int plank = ((Mathf.FloorToInt(plankF) % planks) + planks) % planks;
            float inPlank = plankF - Mathf.Floor(plankF);
            float s = seed * 1.37f + plank * 2.11f;
            const float Tau = Mathf.PI * 2f;
            // Waviness: integer frequencies in u keep it periodic.
            float warp = 0.35f * Mathf.Sin(Tau * (u + s)) + 0.18f * Mathf.Sin(Tau * (3f * u + 1.7f * s)) + 0.08f * Mathf.Sin(Tau * (7f * u + 0.3f * s));
            // Two sets of grain lines at different spacings (integers keep it periodic), so it
            // reads as wood rather than a regular stripe pattern.
            float a = 0.5f + 0.5f * Mathf.Sin(Tau * (v * lines + warp));
            float b = 0.5f + 0.5f * Mathf.Sin(Tau * (v * 9f + 0.6f * warp + 0.3f * s));
            float grain = 0.65f * Mathf.Pow(a, 6f) + 0.35f * Mathf.Pow(b, 2f); // thin dark lines on mostly light wood
            float tint = 0.85f + 0.15f * Mathf.Sin(s * 12.9898f); // each plank a little different
            float value = Mathf.Clamp01((0.6f + 0.38f * (1f - grain)) * tint);
            // Dark seam at the plank edges.
            float edge = Mathf.Min(inPlank, 1f - inPlank) * planks;
            if (edge < 0.04f) value *= 0.35f;
            return value;
        }

        public static Color ColorAt(float u, float v, int seed)
        {
            float g = Value(u, v, seed);
            return g < 0.2f ? Color.Lerp(Seam, Dark, g / 0.2f) : Color.Lerp(Dark, Light, (g - 0.2f) / 0.8f);
        }

        public static Texture2D Generate(int size, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Wood Grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var c = ColorAt((float)x / size, (float)y / size, seed);
                // Fine fibre noise, small enough not to break the tiling.
                float n = (Mathf.PerlinNoise(x * 0.9f, y * 0.07f) - 0.5f) * 0.05f;
                px[y * size + x] = new Color(c.r + n, c.g + n, c.b + n, 1f);
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
