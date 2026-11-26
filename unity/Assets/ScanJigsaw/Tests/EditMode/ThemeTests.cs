using NUnit.Framework;
using ScanJigsaw.Game;
using ScanJigsaw.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.Tests
{
    public class ThemeTests
    {
        static float Lum(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        [Test]
        public void WoodGrain_Tiles_AndHasVisibleGrain()
        {
            var tex = WoodGrain.Generate(256, 7);
            try
            {
                Assert.AreEqual(256, tex.width);
                Assert.AreEqual(TextureWrapMode.Repeat, tex.wrapMode);
                var px = tex.GetPixels();
                double edge = 0, mean = 0, sq = 0;
                for (int y = 0; y < 256; y++)
                    edge += Mathf.Abs(Lum(px[y * 256]) - Lum(px[y * 256 + 255]));
                foreach (var c in px) { float l = Lum(c); mean += l; sq += l * l; }
                mean /= px.Length;
                double sd = System.Math.Sqrt(sq / px.Length - mean * mean);
                Assert.Greater(sd, 0.03, "grain must be visible");
                Assert.Less(edge / 256, sd, "left and right edges meet without a seam");
            }
            finally { Object.DestroyImmediate(tex); }
        }

        [Test]
        public void Sky_ShaderExists()
        {
            Assert.IsNotNull(Shader.Find(SceneDressing.SkyShaderName));
        }

        [Test]
        public void Panels_AreWood_AndButtonsAreChunky()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                var panel = UiFactory.Panel(root.transform, UiFactory.PanelColor);
                Assert.AreEqual(UiTheme.WoodPanel, panel.sprite);
                Assert.AreEqual(Image.Type.Tiled, panel.type, "planks tile instead of stretching");
                Assert.Greater(UiTheme.WoodPanel.border.x, 0f);

                var plain = UiFactory.Panel(root.transform, Color.black);
                Assert.IsNull(plain.sprite, "bars and fills stay plain");

                var button = UiFactory.Button(root.transform, "Go", null).GetComponent<Image>();
                Assert.AreEqual(UiTheme.ButtonShape, button.sprite);
                Assert.AreEqual(Image.Type.Sliced, button.type);
                Assert.AreEqual(UiFactory.ButtonColor, button.color);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Palette_RedButtons_GreenSelected()
        {
            Assert.Greater(UiFactory.ButtonColor.r, UiFactory.ButtonColor.g + 0.3f, "red");
            Assert.Greater(UiFactory.ButtonSelected.g, UiFactory.ButtonSelected.r, "green");
        }
    }
}
