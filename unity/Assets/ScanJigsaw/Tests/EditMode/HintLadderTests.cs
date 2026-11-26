using NUnit.Framework;
using ScanJigsaw.Game;

namespace ScanJigsaw.Tests
{
    public class HintLadderTests
    {
        [Test]
        public void Press_SameTarget_Climbs1To3ThenStaysAt3()
        {
            var ladder = new HintLadder();
            Assert.AreEqual(0, ladder.Level, "no hint yet");
            Assert.AreEqual(1, ladder.Press(false, 0f), "first press has no target yet");
            Assert.AreEqual(2, ladder.Press(true, 3f));
            Assert.AreEqual(3, ladder.Press(true, 3f));
            Assert.AreEqual(3, ladder.Press(true, 3f), "after level 3 it replays level 3");
            Assert.AreEqual(3, ladder.Level);
        }

        [Test]
        public void Press_AfterTargetPlaced_ResetsTo1()
        {
            var ladder = new HintLadder();
            ladder.Press(false, 0f);
            ladder.Press(true, 1f);
            Assert.AreEqual(1, ladder.Press(false, 1f), "the target was placed, so a new target starts at level 1");
            Assert.AreEqual(2, ladder.Press(true, 1f));
        }

        [Test]
        public void Press_After20SecondsIdle_ResetsTo1()
        {
            var ladder = new HintLadder();
            ladder.Press(false, 0f);
            ladder.Press(true, 1f);
            Assert.AreEqual(3, ladder.Press(true, HintLadder.ResetSeconds - 0.1f), "just under the limit still climbs");
            Assert.AreEqual(1, ladder.Press(true, HintLadder.ResetSeconds), "20 s without a press starts over");
        }

        [Test]
        public void Reset_StartsOver()
        {
            var ladder = new HintLadder();
            ladder.Press(false, 0f);
            ladder.Press(true, 1f);
            ladder.Reset();
            Assert.AreEqual(0, ladder.Level);
            Assert.AreEqual(1, ladder.Press(true, 1f));
        }

        [Test]
        public void Penalty_PerLevel()
        {
            Assert.AreEqual(0f, HintLadder.Penalty(0));
            Assert.AreEqual(10f, HintLadder.Penalty(1));
            Assert.AreEqual(20f, HintLadder.Penalty(2));
            Assert.AreEqual(30f, HintLadder.Penalty(3));
            Assert.AreEqual(30f, HintLadder.Penalty(4), "replays of level 3 cost the same as level 3");
        }

        [Test]
        public void Label_ShowsLevel()
        {
            Assert.AreEqual("Hint", HintLadder.Label(0));
            Assert.AreEqual("Hint 2/3", HintLadder.Label(2));
        }
    }
}
