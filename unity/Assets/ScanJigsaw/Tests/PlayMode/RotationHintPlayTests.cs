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
    /// <summary>The ghost tick on the guide ring shows on Easy while holding, and never on Medium.</summary>
    public class RotationHintPlayTests
    {
        GameFlow _flow;

        IEnumerator StartPuzzle(RotationLevel rotation)
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            _flow = Object.FindFirstObjectByType<GameFlow>();
            var samples = ScanLibrary.ListSamples();
            var task = _flow.StartPuzzle(samples[samples.Count - 1], 25, true, rotation);
            float start = Time.realtimeSinceStartup;
            while (_flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, _flow.State);
        }

        IEnumerator HoldTurnedFromSlot(PieceView piece, InteractionController interaction)
        {
            interaction.BeginHold(piece);
            piece.transform.rotation = Quaternion.AngleAxis(-45f, Vector3.up) * piece.SlotRotation;
            yield return null;
            yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Easy_Holding_HintTickShowsThreeSteps()
        {
            yield return StartPuzzle(RotationLevel.Easy);
            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var guide = interaction.GetComponent<RotationGuide>();
            var piece = _flow.Session.Pieces[1];
            yield return HoldTurnedFromSlot(piece, interaction);
            Assert.IsFalse(guide.HintTick.enabled, "no hint the moment a piece is picked up");
            piece.HoldSeconds = RotationHint.DelaySeconds; // as if the player has been stuck on it a while
            yield return null;
            Assert.IsTrue(guide.HintTick.enabled, "the ghost tick shows on Easy once the player is stuck");
            Assert.AreEqual(3, guide.HintSteps, "three steps forward to the slot");
            interaction.DropHeld();
            yield return null;
            Assert.IsFalse(guide.HintTick.enabled, "and hides when the piece is let go");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Medium_Holding_NoHintTick()
        {
            yield return StartPuzzle(RotationLevel.Medium);
            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var guide = interaction.GetComponent<RotationGuide>();
            var piece = _flow.Session.Pieces[1];
            yield return HoldTurnedFromSlot(piece, interaction);
            piece.HoldSeconds = 60f; // even when stuck, Medium shows no hint
            yield return null;
            Assert.IsFalse(guide.HintTick.enabled, "no hint on Medium");
            interaction.DropHeld();
        }
    }
}
