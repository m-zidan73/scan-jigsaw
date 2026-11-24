using System.Collections.Generic;
using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class ScatterLayoutTests
    {
        static List<float> Radii(int n, int seed)
        {
            var rng = new System.Random(seed);
            var r = new List<float>();
            for (int i = 0; i < n; i++) r.Add(0.05f + (float)rng.NextDouble() * 0.1f);
            return r;
        }

        [TestCase(25)]
        [TestCase(100)]
        public void Positions_AllOutsideStand(int n)
        {
            var radii = Radii(n, 1);
            var pos = ScatterLayout.Positions(radii, 0.7f, 3);
            Assert.AreEqual(n, pos.Count);
            for (int i = 0; i < n; i++)
                Assert.GreaterOrEqual(pos[i].magnitude, 0.7f + radii[i] - 1e-4f, $"piece {i}");
        }

        [TestCase(25)]
        [TestCase(100)]
        public void Positions_NoOverlaps(int n)
        {
            var radii = Radii(n, 2);
            var pos = ScatterLayout.Positions(radii, 0.7f, 4);
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    Assert.GreaterOrEqual((pos[i] - pos[j]).magnitude, radii[i] + radii[j] - 1e-4f, $"pieces {i} and {j}");
        }

        [Test]
        public void Positions_Deterministic()
        {
            var radii = Radii(50, 5);
            CollectionAssert.AreEqual(ScatterLayout.Positions(radii, 0.7f, 9), ScatterLayout.Positions(radii, 0.7f, 9));
        }
    }
}
