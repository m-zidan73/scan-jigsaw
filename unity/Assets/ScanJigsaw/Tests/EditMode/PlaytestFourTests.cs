using NUnit.Framework;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    public class PlaytestFourTests
    {
        [Test]
        public void Nudge_GrowsWithTheTimeThePieceTook_AndIsStrongerThanBefore()
        {
            float quick = CameraNudge.StrengthFor(2f), medium = CameraNudge.StrengthFor(25f), slow = CameraNudge.StrengthFor(90f);
            Assert.GreaterOrEqual(quick, 0.045f, "even a quick placement is about twice the old 2.2% push");
            Assert.Greater(medium, quick);
            Assert.Greater(slow, medium);
            Assert.GreaterOrEqual(slow, 3f * quick, "a hard-won piece lands much harder");
            Assert.AreEqual(slow, CameraNudge.StrengthFor(600f), 1e-5f, "capped");
        }

        [Test]
        public void Wobble_Is25PercentWider()
        {
            Assert.AreEqual(7.5f, WrongSpot.WobbleAmplitude, 1e-5f);
        }

        [Test]
        public void RotationHint_WaitsUntilThePlayerIsStuck_AndOnlyOnEasy()
        {
            Assert.IsFalse(RotationHint.ShouldShow(RotationLevel.Easy, 3f, 0), "not straight away");
            Assert.IsTrue(RotationHint.ShouldShow(RotationLevel.Easy, RotationHint.DelaySeconds, 0), "after holding it a while");
            Assert.IsTrue(RotationHint.ShouldShow(RotationLevel.Easy, 1f, 1), "or after a wrong-angle drop");
            Assert.IsFalse(RotationHint.ShouldShow(RotationLevel.Medium, 60f, 3));
        }
    }
}
