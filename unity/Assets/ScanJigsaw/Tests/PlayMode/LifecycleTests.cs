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
    /// <summary>Restart, Tidy and menu loops: no stuck pieces, no stale clues, no growing pile of meshes.</summary>
    public class LifecycleTests
    {
        GameFlow _flow;

        IEnumerator StartPuzzle(int pieces)
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            _flow = Object.FindFirstObjectByType<GameFlow>();
            var samples = ScanLibrary.ListSamples();
            var task = _flow.StartPuzzle(samples[samples.Count - 1], pieces, true);
            float start = Time.realtimeSinceStartup;
            while (_flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, _flow.State);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Tidy_DuringSnapGlide_PieceStillPlaces()
        {
            yield return StartPuzzle(25);
            var piece = _flow.Session.Pieces[3];
            Object.FindFirstObjectByType<SnapController>().Snap(piece);
            _flow.Tidy(); // inside the 0.25 s glide home
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(piece.Placed, "the snapped piece still lands in its slot");
            Assert.AreEqual(piece.SlotPosition, piece.transform.position);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Restart_ReusesTheCluePhotos()
        {
            yield return StartPuzzle(25);
            var before = _flow.Session.Clues;
            _flow.Restart();
            yield return null;
            CollectionAssert.AreEqual(before, _flow.Session.Clues, "same finished-model photos, not a re-render with old pieces around");
            Assert.IsTrue(before[0] != null, "the photos survive the restart");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RestartAndMenu_DoNotPileUpMeshes()
        {
            yield return StartPuzzle(25);
            yield return null;
            int afterFirst = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            for (int i = 0; i < 3; i++)
            {
                _flow.Restart();
                yield return null;
                yield return null;
            }
            int afterRestarts = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            Assert.LessOrEqual(afterRestarts, afterFirst + 5, "restarts free the previous pieces' meshes");

            _flow.BackToMenu();
            yield return null;
            yield return null;
            int afterMenu = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            Assert.Less(afterMenu, afterFirst - 40, "leaving the puzzle frees its 50 piece and ghost meshes");
        }
    }
}
