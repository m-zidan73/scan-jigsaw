using System.Linq;
using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class PlaytestTwoTests
    {
        [TestCase(10000, 3)]
        [TestCase(60000, 4)]
        [TestCase(200000, 5)]
        public void ClueViews_CountFollowsModelDetail(int triangles, int expected)
        {
            Assert.AreEqual(expected, ClueCapture.Views(triangles, 0f).Length);
        }

        [TestCase(10000)]
        [TestCase(200000)]
        public void ClueViews_MixAnglesAndDistances(int triangles)
        {
            const float front = 230f;
            var v = ClueCapture.Views(triangles, front);
            Assert.AreEqual(v.Length, v.Select(x => x.Yaw).Distinct().Count(), "each view from its own side");
            Assert.GreaterOrEqual(v.Max(x => x.Elevation) - v.Min(x => x.Elevation), 30f, "low and high viewpoints");
            Assert.IsTrue(v.Any(x => x.Distance < 0.8f), "at least one close-up");
            Assert.IsTrue(v.Any(x => x.Distance >= 1f), "at least one whole-model view");
            Assert.IsTrue(v.All(x => !string.IsNullOrEmpty(x.Title)));
            Assert.IsTrue(v.All(x => Mathf.Abs(Mathf.DeltaAngle(x.Yaw, front)) <= 60f), "front views only, where the main texture is");
        }

        static Color32[] Image(int size, System.Func<int, int, Color32> paint)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = paint(x, y);
            return px;
        }

        [Test]
        public void SymmetryScore_IsOneForAMirroredShape_AndLowerForALopsidedOne()
        {
            var bg = (Color32)ClueCapture.Background;
            var grey = new Color32(150, 140, 130, 255);
            var symmetric = Image(32, (x, y) => x >= 10 && x < 22 && y >= 4 && y < 28 ? grey : bg);
            var lopsided = Image(32, (x, y) => (x >= 10 && x < 22 && y >= 4 && y < 28) || (x >= 22 && x < 30 && y >= 16 && y < 24) ? grey : bg);
            Assert.AreEqual(1f, ClueCapture.SymmetryScore(symmetric, 32), 1e-5f);
            Assert.Less(ClueCapture.SymmetryScore(lopsided, 32), 0.85f);
        }

        [Test]
        public void FrontSearch_NeverLooksFromBehind()
        {
            foreach (var yaw in ClueCapture.FrontCandidates())
                Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(yaw, ClueCapture.ConventionFrontYaw)), 90f);
        }

        [Test]
        public void GrabBlend_StartsFull_AndFadesOutWithCursorTravel()
        {
            Assert.AreEqual(1f, SurfaceRide.GrabBlend(0f, 120f), 1e-5f);
            Assert.AreEqual(0f, SurfaceRide.GrabBlend(120f, 120f), 1e-5f);
            Assert.AreEqual(0f, SurfaceRide.GrabBlend(500f, 120f), 1e-5f);
            float mid = SurfaceRide.GrabBlend(60f, 120f);
            Assert.That(mid, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.Greater(SurfaceRide.GrabBlend(30f, 120f), mid);
        }

        [Test]
        public void Ghost_ShownAtStartOnlyOnEasy()
        {
            Assert.IsTrue(RotationRules.GhostAtStart(RotationLevel.Easy, 25));
            Assert.IsTrue(RotationRules.GhostAtStart(RotationLevel.Easy, 50));
            Assert.IsFalse(RotationRules.GhostAtStart(RotationLevel.Medium, 25));
            Assert.IsFalse(RotationRules.GhostAtStart(RotationLevel.Hard, 25));
            Assert.IsFalse(RotationRules.GhostAtStart(RotationLevel.Easy, 100), "no ghost at all with 100 pieces");
        }

        [Test]
        public void Ghost_NotAvailableAt100PiecesOrOnHard()
        {
            Assert.IsTrue(RotationRules.GhostAllowed(RotationLevel.Easy, 25));
            Assert.IsTrue(RotationRules.GhostAllowed(RotationLevel.Medium, 50));
            Assert.IsFalse(RotationRules.GhostAllowed(RotationLevel.Hard, 25));
            Assert.IsFalse(RotationRules.GhostAllowed(RotationLevel.Easy, 100));
            Assert.IsFalse(RotationRules.GhostAllowed(RotationLevel.Medium, 100));
        }

        [Test]
        public void LevelLabels_NameTheAxes()
        {
            Assert.AreEqual("1 axis (Y)", RotationRules.AxesLabel(RotationLevel.Easy));
            Assert.AreEqual("X and Y axes", RotationRules.AxesLabel(RotationLevel.Medium));
            Assert.AreEqual("X, Y and Z axes", RotationRules.AxesLabel(RotationLevel.Hard));
        }
    }
}
