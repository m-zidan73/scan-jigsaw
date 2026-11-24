using NUnit.Framework;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    public class SnapMathTests
    {
        [TestCase(0.14f, 90f, SnapLevel.Near)]
        [TestCase(0.16f, 0f, SnapLevel.None)]
        [TestCase(0.05f, 20f, SnapLevel.VeryClose)]
        [TestCase(0.05f, 35f, SnapLevel.Near)]
        [TestCase(0.02f, 10f, SnapLevel.Lock)]
        [TestCase(0.02f, 40f, SnapLevel.Near)]
        public void Evaluate_Levels(float distance, float angle, SnapLevel expected)
        {
            Assert.AreEqual(expected, SnapMath.Evaluate(distance, angle, 0.1f));
        }

        [Test]
        public void PullStrength_ZeroAtVeryCloseEdge_OneAtLock()
        {
            Assert.AreEqual(0f, SnapMath.PullStrength(0.06f, 0.1f), 1e-5f);
            Assert.AreEqual(1f, SnapMath.PullStrength(0.025f, 0.1f), 1e-5f);
            float mid = SnapMath.PullStrength(0.0425f, 0.1f);
            Assert.That(mid, Is.InRange(0.3f, 0.7f));
        }
    }
}
