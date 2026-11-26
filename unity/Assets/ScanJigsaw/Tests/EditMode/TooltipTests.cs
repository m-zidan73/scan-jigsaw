using NUnit.Framework;
using ScanJigsaw.UI;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class TooltipTests
    {
        [Test]
        public void Hover_ShowsTheText_AndLeavingHidesIt()
        {
            var canvas = UiFactory.CreateCanvas("Tooltip Test", 0);
            try
            {
                var button = UiFactory.Button(canvas.transform, "Medium", null);
                var trigger = Tooltip.Attach(button.gameObject, () => "50 pieces");
                trigger.OnPointerEnter(null);
                Assert.IsTrue(Tooltip.Visible);
                Assert.AreEqual("50 pieces", Tooltip.Text);
                trigger.OnPointerExit(null);
                Assert.IsFalse(Tooltip.Visible);
            }
            finally { Object.DestroyImmediate(canvas.gameObject); }
        }

        [Test]
        public void Text_IsReadWhenHovered_SoItCanChange()
        {
            var canvas = UiFactory.CreateCanvas("Tooltip Test", 0);
            try
            {
                string now = "first";
                var trigger = Tooltip.Attach(UiFactory.Button(canvas.transform, "X", null).gameObject, () => now);
                now = "second";
                trigger.OnPointerEnter(null);
                Assert.AreEqual("second", Tooltip.Text);
            }
            finally { Object.DestroyImmediate(canvas.gameObject); }
        }
    }
}
