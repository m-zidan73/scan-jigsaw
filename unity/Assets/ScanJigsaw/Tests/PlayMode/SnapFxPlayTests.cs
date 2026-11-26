using System.Collections;
using NUnit.Framework;
using ScanJigsaw.Game;
using ScanJigsaw.Import;
using ScanJigsaw.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ScanJigsaw.Tests
{
    /// <summary>Snap camera nudge and combo streak in the real scene.</summary>
    public class SnapFxPlayTests
    {
        GameFlow _flow;

        IEnumerator StartPuzzle()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            _flow = Object.FindFirstObjectByType<GameFlow>();
            var samples = ScanLibrary.ListSamples();
            var task = _flow.StartPuzzle(samples[samples.Count - 1], 25, true);
            float start = Time.realtimeSinceStartup;
            while (_flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, _flow.State);
            yield return new WaitForSeconds(2f); // let the opening camera glide settle
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TwoQuickSnaps_BuildAStreakOfTwo_AndAMissEndsIt()
        {
            yield return StartPuzzle();
            var snap = Object.FindFirstObjectByType<SnapController>();
            var combo = Object.FindFirstObjectByType<SnapCombo>();
            Assert.IsNotNull(combo, "SnapCombo is added at runtime");
            var session = _flow.Session;

            snap.Snap(session.Pieces[0]);
            yield return new WaitForSeconds(0.4f);
            snap.Snap(session.Pieces[1]);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, combo.Streak.Count);
            Assert.AreEqual(2, session.BestStreak);
            Assert.Greater(snap.SnapIntensity, 1f, "the second snap in a row is stronger");

            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var piece = session.Pieces[2];
            interaction.BeginHold(piece);
            piece.transform.position = piece.SlotPosition + Vector3.up * (piece.Radius * 4f + 0.2f);
            interaction.DropHeld();
            yield return null;
            Assert.AreEqual(0, combo.Streak.Count, "a release that doesn't snap ends the streak");
            Assert.AreEqual(2, session.BestStreak, "the best streak is kept");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Nudge_MovesTheCamera_ThenReturnsItExactly()
        {
            yield return StartPuzzle();
            var rig = Object.FindFirstObjectByType<CameraRig>();
            var before = rig.transform.position;
            var rotBefore = rig.transform.rotation;
            var point = _flow.Session.ModelBounds.center;
            rig.Nudge(point, 0.025f);
            yield return new WaitForSecondsRealtime(CameraNudge.InSeconds);
            float moved = Vector3.Distance(before, rig.transform.position);
            Assert.Greater(moved, 0.01f * Vector3.Distance(before, point), "the camera pushes in");
            Assert.Less(Quaternion.Angle(rotBefore, rig.transform.rotation), 0.01f, "no rotation change");
            yield return new WaitForSecondsRealtime(CameraNudge.TotalSeconds);
            Assert.Less(Vector3.Distance(before, rig.transform.position), 1e-4f, "and comes back to where it was");
        }
    }
}
