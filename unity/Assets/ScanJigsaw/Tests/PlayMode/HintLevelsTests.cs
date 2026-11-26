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
    /// <summary>Hint levels in the real scene: three presses climb to level 3, count three hints and add the time penalty.</summary>
    public class HintLevelsTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator ThreeHints_ClimbLevels_CountAndAddPenalty()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var flow = Object.FindFirstObjectByType<GameFlow>();
            var samples = ScanLibrary.ListSamples();
            var task = flow.StartPuzzle(samples[samples.Count - 1], 25, true);
            float start = Time.realtimeSinceStartup;
            while (flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, flow.State);
            var session = flow.Session;
            session.Paused = true; // keep the clock still so only the penalty moves it
            float before = session.ElapsedSeconds;

            flow.Hint();
            Assert.AreEqual(1, flow.HintLevel);
            var target = flow.HintTarget;
            Assert.IsNotNull(target);
            yield return null;
            flow.Hint();
            Assert.AreEqual(2, flow.HintLevel);
            Assert.AreSame(target, flow.HintTarget, "the same piece stays the target");
            yield return null;
            flow.Hint();
            Assert.AreEqual(3, flow.HintLevel);
            yield return null;

            Assert.AreEqual(3, session.HintsUsed);
            float penalty = HintLadder.Penalty(1) + HintLadder.Penalty(2) + HintLadder.Penalty(3);
            Assert.AreEqual(before + penalty, session.ElapsedSeconds, 1e-3f);
            Assert.AreEqual(penalty, session.HintPenaltySeconds, 1e-3f);
            Assert.IsNotNull(GameObject.Find(GameFlow.RotationHintName), "level 3 shows the rotation copy");

            yield return new WaitForSeconds(HintLadder.ShowSeconds + 0.5f);
            Assert.IsNull(GameObject.Find(GameFlow.RotationHintName), "the rotation copy cleans up after itself");

            // Placing the target starts over with a new target.
            session.MarkPlaced(target, target.SlotPosition);
            flow.Hint();
            Assert.AreEqual(1, flow.HintLevel);
            Assert.AreNotSame(target, flow.HintTarget);
            Assert.AreEqual(4, session.HintsUsed);
        }
    }
}
