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
    /// <summary>Wrong-spot wobble in the real scene: a turned piece dropped on its slot wobbles, stays loose and is counted.</summary>
    public class WrongSpotPlayTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator Release_OnSlotTurned90AroundX_WobblesAndStaysPut()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var flow = Object.FindFirstObjectByType<GameFlow>();
            var samples = ScanLibrary.ListSamples();
            var task = flow.StartPuzzle(samples[samples.Count - 1], 25, true, RotationLevel.Medium);
            float start = Time.realtimeSinceStartup;
            while (flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, flow.State);

            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var feedback = Object.FindFirstObjectByType<WrongSpotFeedback>();
            Assert.IsNotNull(feedback, "added by the interaction controller");
            var piece = flow.Session.Pieces[2];
            interaction.BeginHold(piece);
            var pos = piece.SlotPosition + Vector3.up * (piece.Radius * 0.2f);
            var rot = Quaternion.AngleAxis(90f, Vector3.right) * piece.SlotRotation;
            piece.transform.SetPositionAndRotation(pos, rot);
            interaction.DropHeld();

            Assert.IsFalse(piece.Placed, "a piece turned 90° does not snap");
            Assert.AreEqual(1, flow.Session.WrongDrops);
            Assert.AreEqual(piece, feedback.Wobbling);
            Assert.AreEqual("Turn around X", feedback.LabelText);

            yield return new WaitForSeconds(0.1f);
            Assert.Greater(Quaternion.Angle(rot, piece.transform.rotation), 0.1f, "it wobbles");

            yield return new WaitForSeconds(0.5f);
            Assert.IsNull(feedback.Wobbling, "the wobble is over");
            Assert.IsFalse(piece.Placed);
            Assert.Less(Vector3.Distance(pos, piece.transform.position), 1e-4f, "same place");
            Assert.Less(Quaternion.Angle(rot, piece.transform.rotation), 0.01f, "settles back to the dropped pose");
            Assert.AreEqual(Layers.Loose, piece.gameObject.layer, "it can be picked up again");
            Assert.AreEqual(1, flow.Session.WrongDrops);

            // A drop far from the slot is not a wrong drop.
            interaction.BeginHold(piece);
            piece.transform.position = piece.SlotPosition + Vector3.up * (piece.Radius * 4f + 0.2f);
            interaction.DropHeld();
            Assert.AreEqual(1, flow.Session.WrongDrops);
            Assert.IsNull(feedback.Wobbling);
        }
    }
}
