using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class RotationRulesTests
    {
        [Test]
        public void Axes_PerLevel()
        {
            CollectionAssert.AreEqual(new[] { Vector3.up }, RotationRules.Axes(RotationLevel.Easy));
            CollectionAssert.AreEqual(new[] { Vector3.up, Vector3.right }, RotationRules.Axes(RotationLevel.Medium));
            CollectionAssert.AreEqual(new[] { Vector3.up, Vector3.right, Vector3.forward }, RotationRules.Axes(RotationLevel.Hard));
        }

        [Test]
        public void NextAxis_Cycles()
        {
            Assert.AreEqual(0, RotationRules.NextAxis(RotationLevel.Easy, 0));
            Assert.AreEqual(1, RotationRules.NextAxis(RotationLevel.Medium, 0));
            Assert.AreEqual(0, RotationRules.NextAxis(RotationLevel.Medium, 1));
            Assert.AreEqual(2, RotationRules.NextAxis(RotationLevel.Hard, 1));
            Assert.AreEqual(0, RotationRules.NextAxis(RotationLevel.Hard, 2));
        }

        [Test]
        public void TakeSteps_40pxPerStep_KeepsRemainder()
        {
            float acc = 95f;
            Assert.AreEqual(2, RotationRules.TakeSteps(ref acc, 40f));
            Assert.AreEqual(15f, acc, 1e-4f);
            acc = -50f;
            Assert.AreEqual(-1, RotationRules.TakeSteps(ref acc, 40f));
            Assert.AreEqual(-10f, acc, 1e-4f);
            acc = 39f;
            Assert.AreEqual(0, RotationRules.TakeSteps(ref acc, 40f));
            Assert.AreEqual(39f, acc, 1e-4f);
        }

        [Test]
        public void ScatterRotation_Easy_KeepsUp()
        {
            var rng = new System.Random(4);
            for (int i = 0; i < 50; i++)
            {
                var q = RotationRules.ScatterRotation(RotationLevel.Easy, rng);
                Assert.Less(Vector3.Angle(Vector3.up, q * Vector3.up), 0.01f);
            }
        }

        [Test]
        public void ScatterRotation_Medium_NeverRollsAroundZ()
        {
            // A turn about X, then about Y: the piece's right axis always stays horizontal.
            var rng = new System.Random(8);
            for (int i = 0; i < 50; i++)
            {
                var q = RotationRules.ScatterRotation(RotationLevel.Medium, rng);
                Assert.AreEqual(0f, (q * Vector3.right).y, 1e-4f);
            }
        }

        /// <summary>True if q is a whole number of 15° steps around Y alone or around X alone.</summary>
        static bool SingleAxis(Quaternion q)
        {
            foreach (var axis in new[] { Vector3.up, Vector3.right })
                for (int k = 0; k < 24; k++)
                    if (Quaternion.Angle(q, Quaternion.AngleAxis(k * RotationRules.StepDegrees, axis)) < 0.01f) return true;
            return false;
        }

        [Test]
        public void Medium_EveryPieceIsUndoneByOneAxis()
        {
            // Play-test finding: a Y-then-X scatter needed the turns undone in one hidden order, so
            // players went back and forth between the axes. Each Medium piece now turns about one axis only.
            var rng = new System.Random(21);
            bool sawY = false, sawX = false;
            for (int i = 0; i < 200; i++)
            {
                var q = RotationRules.ScatterRotation(RotationLevel.Medium, rng);
                Assert.IsTrue(SingleAxis(q), $"scatter {q.eulerAngles} is one axis only");
                if (Quaternion.Angle(q, Quaternion.identity) > 0.01f)
                {
                    if (Mathf.Abs((q * Vector3.up).y - 1f) < 1e-4f) sawY = true;
                    else sawX = true;
                }
            }
            Assert.IsTrue(sawY && sawX, "both axes get used");

            var front = new Vector3(0.3f, 0.2f, -0.9f).normalized;
            for (int i = 0; i < 40; i++)
            {
                var q = RotationRules.FacingScatterRotation(RotationLevel.Medium, new System.Random(i), Quaternion.identity, front, Vector3.back);
                Assert.IsTrue(SingleAxis(q), $"facing scatter {q.eulerAngles} is one axis only");
            }
        }

        [Test]
        public void ScatterRotation_OnFifteenDegreeGrid()
        {
            var rng = new System.Random(11);
            foreach (var level in new[] { RotationLevel.Easy, RotationLevel.Medium, RotationLevel.Hard })
                for (int i = 0; i < 30; i++)
                {
                    var q = RotationRules.ScatterRotation(level, rng);
                    Assert.IsTrue(OnGrid(q, level), $"{level}: {q.eulerAngles}");
                }
        }

        /// <summary>True if q = Y(a) * X(b) * Z(c) for multiples of 15°, using only the level's axes.</summary>
        static bool OnGrid(Quaternion q, RotationLevel level)
        {
            int nx = level >= RotationLevel.Medium ? 24 : 1, nz = level >= RotationLevel.Hard ? 24 : 1;
            for (int a = 0; a < 24; a++)
            for (int b = 0; b < nx; b++)
            for (int c = 0; c < nz; c++)
            {
                var g = Quaternion.AngleAxis(a * 15f, Vector3.up) * Quaternion.AngleAxis(b * 15f, Vector3.right) * Quaternion.AngleAxis(c * 15f, Vector3.forward);
                if (Quaternion.Angle(g, q) < 0.05f) return true;
            }
            return false;
        }
    }
}
