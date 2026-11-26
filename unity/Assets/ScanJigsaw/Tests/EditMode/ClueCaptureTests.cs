using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class ClueCaptureTests
    {
        [Test]
        public void Capture_FiveDistinctViewsWithTheModelCentred()
        {
            // An L-shaped model so each side looks different.
            var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            a.layer = b.layer = Layers.Loose;
            a.transform.position = new Vector3(0f, 0.5f, 0f);
            b.transform.position = new Vector3(0.8f, 0.25f, 0f);
            b.transform.localScale = new Vector3(0.6f, 0.5f, 0.3f);
            try
            {
                var bounds = new Bounds(new Vector3(0.3f, 0.5f, 0f), new Vector3(1.6f, 1f, 1f));
                var clues = ClueCapture.Capture(bounds, 1 << Layers.Loose, ClueCapture.Views(200000, 0f), 64);
                Assert.AreEqual(5, clues.Length);
                foreach (var t in clues)
                {
                    Assert.AreEqual(64, t.width);
                    var centre = t.GetPixel(32, 32);
                    Assert.AreNotEqual((Color32)ClueCapture.Background, (Color32)centre, "the model fills the middle");
                }
                Assert.AreNotEqual(clues[1].GetPixels32(), clues[3].GetPixels32());
                int differing = 0;
                var right = clues[1].GetPixels32();
                var left = clues[3].GetPixels32();
                for (int i = 0; i < right.Length; i++)
                    if (!right[i].Equals(left[i])) differing++;
                Assert.Greater(differing, 100, "the right and left views differ");
                foreach (var t in clues) Object.DestroyImmediate(t);
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }
    }
}
