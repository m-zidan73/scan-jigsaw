using NUnit.Framework;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class TutorialTests
    {
        static TutorialProgress At(TutorialStep step)
        {
            var t = new TutorialProgress();
            while (t.Step != step) t.Debug_Advance();
            return t;
        }

        [Test]
        public void Steps_RunInOrder_AndEndInDone()
        {
            var t = new TutorialProgress();
            Assert.AreEqual(TutorialStep.Orbit, t.Step);
            Assert.AreEqual(1, t.Number);
            Assert.AreEqual(TutorialProgress.StepCount, 10);
            for (int i = 0; i < TutorialProgress.StepCount; i++) t.Debug_Advance();
            Assert.AreEqual(TutorialStep.Done, t.Step);
            Assert.IsTrue(t.Finished);
        }

        [Test]
        public void Next_SkipsAStep_AndBack_ReturnsToThePreviousOne()
        {
            var t = new TutorialProgress();
            Assert.IsFalse(t.CanGoBack, "nothing before the first step");
            t.Report(TutorialEvent.Orbit, 30f);
            t.Next();
            Assert.AreEqual(TutorialStep.Pan, t.Step);
            Assert.IsTrue(t.CanGoBack);
            t.Back();
            Assert.AreEqual(TutorialStep.Orbit, t.Step);
            Assert.IsFalse(t.Report(TutorialEvent.Orbit, 30f), "going back starts the step afresh, earlier progress doesn't count");
            Assert.IsTrue(t.Report(TutorialEvent.Orbit, 10f));
            t.Back();
            t.Back();
            Assert.AreEqual(TutorialStep.Orbit, t.Step, "never before the first step");

            var z = At(TutorialStep.Zoom);
            z.Report(TutorialEvent.Zoom, 1f);
            z.Back();
            z.Next();
            Assert.IsFalse(z.Report(TutorialEvent.Zoom, -1f), "a zoom from before doesn't carry over");

            var f = At(TutorialStep.Finish);
            f.Next();
            Assert.IsTrue(f.Finished, "skipping the last step ends the tutorial");
            f.Back();
            Assert.IsTrue(f.Finished, "no going back from the end card");
        }

        [Test]
        public void Orbit_NeedsFortyDegrees()
        {
            var t = new TutorialProgress();
            Assert.IsFalse(t.Report(TutorialEvent.Orbit, 39f));
            Assert.IsFalse(t.Report(TutorialEvent.Pan, 5f), "other steps' events don't count");
            Assert.IsTrue(t.Report(TutorialEvent.Orbit, 2f));
            Assert.AreEqual(TutorialStep.Pan, t.Step);
        }

        [Test]
        public void EventsForLaterSteps_DoNotCountEarly()
        {
            var t = new TutorialProgress();
            t.Report(TutorialEvent.Frame, 0f);
            t.Report(TutorialEvent.Snap, 0f);
            Assert.AreEqual(TutorialStep.Orbit, t.Step);
        }

        [Test]
        public void Pan_NeedsDistance()
        {
            var t = At(TutorialStep.Pan);
            Assert.IsFalse(t.Report(TutorialEvent.Pan, 0.1f));
            Assert.IsTrue(t.Report(TutorialEvent.Pan, 0.06f));
        }

        [Test]
        public void Zoom_NeedsInAndOut()
        {
            var t = At(TutorialStep.Zoom);
            Assert.IsFalse(t.Report(TutorialEvent.Zoom, 1f));
            Assert.IsFalse(t.Report(TutorialEvent.Zoom, 1f), "same direction again");
            Assert.IsTrue(t.Report(TutorialEvent.Zoom, -1f));
            Assert.AreEqual(TutorialStep.Frame, t.Step);
        }

        [Test]
        public void PieceSteps_FollowTheirEvents()
        {
            var t = At(TutorialStep.Frame);
            Assert.IsTrue(t.Report(TutorialEvent.Frame, 0f));
            Assert.IsTrue(t.Report(TutorialEvent.PickUp, 0f));
            Assert.IsFalse(t.Report(TutorialEvent.PickUp, 0f), "a dragged pick-up isn't a carry");
            Assert.IsTrue(t.Report(TutorialEvent.CarryDrop, 0f));
            Assert.AreEqual(TutorialStep.Turn, t.Step);
            Assert.IsFalse(t.Report(TutorialEvent.Turn, 1f));
            Assert.IsTrue(t.Report(TutorialEvent.Turn, -1f), "two steps either way");
            Assert.IsFalse(t.Report(TutorialEvent.Turn, 1f), "a turn before switching axis");
            Assert.IsFalse(t.Report(TutorialEvent.AxisSwitch, 0f));
            Assert.IsTrue(t.Report(TutorialEvent.Turn, 1f), "then a turn on the new axis");
            Assert.IsTrue(t.Report(TutorialEvent.Snap, 0f));
            Assert.AreEqual(TutorialStep.Finish, t.Step);
            Assert.IsTrue(t.Report(TutorialEvent.Complete, 0f));
            Assert.IsTrue(t.Finished);
        }

        [Test]
        public void CompletingThePuzzle_EndsTheTutorialFromAnyStep()
        {
            var t = At(TutorialStep.Turn);
            Assert.IsTrue(t.Report(TutorialEvent.Complete, 0f));
            Assert.IsTrue(t.Finished);
        }

        [Test]
        public void Cards_NameTheCurrentKeys()
        {
            var saved = KeyBindings.Serialize();
            try
            {
                KeyBindings.ApplyPreset(KeyBindings.Preset.Touchpad, save: false);
                StringAssert.Contains(KeyBindings.Describe(GameAction.SwitchAxis), TutorialProgress.Card(TutorialStep.AxisSwitch).input);
                KeyBindings.ApplyPreset(KeyBindings.Preset.Mouse, save: false);
                StringAssert.Contains(KeyBindings.Describe(GameAction.SwitchAxis), TutorialProgress.Card(TutorialStep.AxisSwitch).input);
                StringAssert.Contains(KeyBindings.Describe(GameAction.FrameAll), TutorialProgress.Card(TutorialStep.Frame).input);
                foreach (TutorialStep s in System.Enum.GetValues(typeof(TutorialStep)))
                    Assert.IsNotEmpty(TutorialProgress.Card(s).title, $"{s} has a title");
            }
            finally { KeyBindings.Deserialize(saved); }
        }

        [Test]
        public void FirstLaunchOffer_ShowsOnceUntilAnswered()
        {
            int had = PlayerPrefs.GetInt(TutorialProgress.SeenKey, -1); // shared with the real game: put it back afterwards
            PlayerPrefs.DeleteKey(TutorialProgress.SeenKey);
            try
            {
                Assert.IsTrue(TutorialProgress.ShouldOffer);
                TutorialProgress.MarkSeen();
                Assert.IsFalse(TutorialProgress.ShouldOffer);
            }
            finally
            {
                if (had >= 0) PlayerPrefs.SetInt(TutorialProgress.SeenKey, had);
                else PlayerPrefs.DeleteKey(TutorialProgress.SeenKey);
            }
        }
    }
}
