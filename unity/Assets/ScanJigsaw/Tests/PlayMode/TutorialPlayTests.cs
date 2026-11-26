using System.Collections;
using NUnit.Framework;
using ScanJigsaw.Game;
using ScanJigsaw.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ScanJigsaw.Tests
{
    /// <summary>The practice puzzle: the setup, every step done by real input calls, the end card, and no save.</summary>
    public class TutorialPlayTests
    {
        GameFlow _flow;

        IEnumerator StartTutorial()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            _flow = Object.FindFirstObjectByType<GameFlow>();
            var task = _flow.StartTutorialAsync();
            float start = Time.realtimeSinceStartup;
            while (!task.IsCompleted && Time.realtimeSinceStartup - start < 90f) yield return null;
            if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
            Assert.AreEqual(FlowState.Playing, _flow.State);
        }

        IEnumerator ExpectStep(TutorialStep step)
        {
            yield return new WaitForSecondsRealtime(0.8f); // the green flash, then the next card
            Assert.AreEqual(step, _flow.Tutorial.Progress.Step);
            Assert.AreEqual(TutorialProgress.Card(step).title, _flow.Tutorial.Title);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Tutorial_WalksThroughEveryStep_WithoutSaving()
        {
            SaveStore.Delete(); // other tests may leave one
            yield return StartTutorial();
            var session = _flow.Session;
            Assert.IsTrue(session.Tutorial);
            Assert.AreEqual(GameFlow.TutorialPieces, session.Total);
            Assert.AreEqual(RotationLevel.Medium, session.Rotation);
            Assert.IsTrue(session.GhostVisible);
            Assert.IsTrue(_flow.Tutorial.Active);
            Assert.AreEqual(TutorialStep.Orbit, _flow.Tutorial.Progress.Step);

            var rig = Object.FindFirstObjectByType<CameraRig>();
            var interaction = Object.FindFirstObjectByType<InteractionController>();

            // Next skips a step, Back returns to it.
            _flow.Tutorial.GoNext();
            Assert.AreEqual(TutorialStep.Pan, _flow.Tutorial.Progress.Step);
            Assert.AreEqual(TutorialProgress.Card(TutorialStep.Pan).title, _flow.Tutorial.Title);
            _flow.Tutorial.GoBack();
            Assert.AreEqual(TutorialStep.Orbit, _flow.Tutorial.Progress.Step);
            Assert.AreEqual(TutorialProgress.Card(TutorialStep.Orbit).title, _flow.Tutorial.Title);

            rig.BeginOrbit(session.ModelBounds.center);
            for (int i = 0; i < 30; i++) rig.Orbit(new Vector2(10f, 0f)); // 0.2 deg per pixel: 60 deg
            rig.EndOrbit();
            yield return ExpectStep(TutorialStep.Pan);

            rig.BeginPan(2f);
            for (int i = 0; i < 20; i++) rig.Pan(new Vector2(20f, 0f));
            yield return ExpectStep(TutorialStep.Zoom);

            rig.ZoomAt(session.ModelBounds.center, 1f);
            rig.ZoomAt(session.ModelBounds.center, -1f);
            yield return ExpectStep(TutorialStep.Frame);

            interaction.FrameAll();
            yield return ExpectStep(TutorialStep.PickUp);
            Assert.IsNotNull(_flow.Tutorial.Focus, "a piece glows to show what to pick up");

            var piece = _flow.Tutorial.Focus;
            interaction.BeginHold(piece);
            yield return ExpectStep(TutorialStep.Carry);
            interaction.DropHeld();
            yield return null;
            Assert.AreEqual(TutorialStep.Carry, _flow.Tutorial.Progress.Step, "a dragged pick-up isn't a carry");

            _flow.Tutorial.Report(TutorialEvent.CarryDrop, 0f); // a real carry needs mouse clicks; the click path is covered by InteractionTests
            yield return ExpectStep(TutorialStep.Turn);

            interaction.BeginHold(piece);
            interaction.Step(1);
            interaction.Step(1);
            yield return ExpectStep(TutorialStep.AxisSwitch);
            interaction.SelectAxis(RotationRules.NextAxis(session.Rotation, interaction.ActiveAxis));
            interaction.Step(-1);
            yield return ExpectStep(TutorialStep.Snap);
            interaction.DropHeld();

            Object.FindFirstObjectByType<SnapController>().Snap(piece);
            yield return new WaitForSeconds(0.4f); // Snapped fires when the 0.25 s glide home ends
            yield return ExpectStep(TutorialStep.Finish);

            DevShortcuts.PlaceAllBut(session, 0);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.IsTrue(_flow.Tutorial.ShowingEnd, "the you're-ready card");
            Assert.AreNotEqual(FlowState.Won, _flow.State, "no win screen for the practice");
            Assert.IsFalse(SaveStore.Exists, "the practice puzzle never takes the save slot");

            _flow.EndTutorial();
            yield return null;
            Assert.AreEqual(FlowState.ScanSelect, _flow.State);
            Assert.IsFalse(_flow.Tutorial.Active);
            Assert.IsFalse(_flow.IsTutorial);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Skip_ReturnsToTheStartScreen_AndKeepsTheSave()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            SaveStore.Write(new SaveData { ScanPath = "C:/scans/x.glb", PieceCount = 25 });
            yield return StartTutorial();
            _flow.SaveNow();
            _flow.EndTutorial(); // Skip
            yield return null;
            Assert.AreEqual(FlowState.ScanSelect, _flow.State);
            Assert.AreEqual("C:/scans/x.glb", SaveStore.Read().ScanPath, "the player's saved puzzle is untouched");
            SaveStore.Delete();
        }
    }
}
