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

        IEnumerator StartPuzzle(int pieces, RotationLevel rotation = RotationLevel.Easy)
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            _flow = Object.FindFirstObjectByType<GameFlow>();
            var samples = ScanLibrary.ListSamples();
            var task = _flow.StartPuzzle(samples[samples.Count - 1], pieces, true, rotation);
            float start = Time.realtimeSinceStartup;
            while (_flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, _flow.State);
        }

        IEnumerator Restart()
        {
            var task = _flow.RestartAsync();
            float start = Time.realtimeSinceStartup;
            while (!task.IsCompleted && Time.realtimeSinceStartup - start < 90f) yield return null;
            if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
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
        public IEnumerator PickUp_WithoutMovingTheCursor_PieceStaysUnderIt()
        {
            yield return StartPuzzle(25);
            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var cam = Object.FindFirstObjectByType<CameraRig>().Camera;
            yield return new WaitForSeconds(2f); // let the opening camera glide finish
            // The biggest loose piece: the one whose pivot sits furthest from the table behind it.
            PieceView piece = null;
            foreach (var p in _flow.Session.Pieces)
                if (piece == null || p.Radius > piece.Radius) piece = p;
            var start = piece.transform.position;
            Vector2 screen = cam.WorldToScreenPoint(start);
            interaction.BeginHold(piece, screen);
            for (int i = 0; i < 20; i++)
            {
                interaction.DragTo(screen);
                yield return null;
            }
            Assert.Less(Vector3.Distance(start, piece.transform.position), 0.04f,
                $"pressing on a piece lifts it in place instead of jumping to the surface behind the cursor");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Scatter_ShowsEveryPiecesFrontToTheOpeningCamera()
        {
            yield return StartPuzzle(25, RotationLevel.Medium);
            var rig = Object.FindFirstObjectByType<CameraRig>();
            var toCamera = -rig.TargetForward;
            foreach (var p in _flow.Session.Pieces)
            {
                Assert.AreNotEqual(Vector3.zero, p.FrontNormal, $"piece {p.Id} knows its front");
                float facing = Vector3.Dot(p.transform.rotation * p.FrontNormal, toCamera);
                Assert.Greater(facing, 0.6f, $"piece {p.Id} shows its front to the camera");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SaveAndContinue_PutsEveryPieceBack()
        {
            yield return StartPuzzle(25, RotationLevel.Medium);
            var session = _flow.Session;
            for (int i = 0; i < 3; i++) session.MarkPlaced(session.Pieces[i], session.Pieces[i].SlotPosition);
            var loose = session.Pieces[10];
            var pose = (pos: loose.transform.position + new Vector3(0.2f, 0f, 0.1f), rot: Quaternion.Euler(0f, 30f, 0f) * loose.transform.rotation);
            loose.transform.SetPositionAndRotation(pose.pos, pose.rot);
            session.AddHint(20f);
            float elapsed = session.ElapsedSeconds;

            _flow.BackToMenu(); // saves
            yield return null;
            Assert.IsTrue(SaveStore.Exists, "leaving to the menu saves the puzzle");

            var task = _flow.ContinueSavedAsync();
            float start = Time.realtimeSinceStartup;
            while (!task.IsCompleted && Time.realtimeSinceStartup - start < 120f) yield return null;
            if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
            Assert.AreEqual(FlowState.Playing, _flow.State);

            var back = _flow.Session;
            Assert.AreEqual(RotationLevel.Medium, back.Rotation);
            Assert.AreEqual(3, back.PlacedCount);
            for (int i = 0; i < 3; i++) Assert.IsTrue(back.Pieces[i].Placed);
            Assert.Less(Vector3.Distance(pose.pos, back.Pieces[10].transform.position), 1e-4f, "loose pieces are where they were left");
            Assert.Less(Quaternion.Angle(pose.rot, back.Pieces[10].transform.rotation), 0.01f);
            Assert.AreEqual(1, back.HintsUsed);
            Assert.GreaterOrEqual(back.ElapsedSeconds, elapsed - 0.01f, "the timer carries on from where it was");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Edges_LightUpAboutAThirdOfTheEdgePieces()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            _flow = Object.FindFirstObjectByType<GameFlow>();
            string statue = null;
            foreach (var s in ScanLibrary.ListSamples()) if (s.Contains("gothic")) statue = s;
            Assume.That(statue, Is.Not.Null, "needs the statue sample, which has an open edge");
            var task = _flow.StartPuzzle(statue, 25, true);
            float start = Time.realtimeSinceStartup;
            while (_flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f) yield return null;
            var edges = _flow.Session.EdgeHintIds;
            Assert.Greater(edges.Count, 0);
            _flow.ShowEdges();
            yield return null;
            int shown = _flow.ShownEdges.Count;
            Assert.Greater(shown, 0);
            Assert.LessOrEqual(shown, Mathf.CeilToInt(edges.Count * 0.4f), "only part of the edge is revealed");
            foreach (var p in _flow.ShownEdges) Assert.IsTrue(edges.Contains(p.Id));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StarterPieces_LieInFront_WithTheirSlotsOutlined()
        {
            yield return StartPuzzle(25);
            var session = _flow.Session;
            Assert.That(session.StarterIds.Count, Is.InRange(1, StarterPieces.Max));
            var front = new Vector2(session.ToCamera.x, session.ToCamera.z).normalized;
            foreach (var p in session.Pieces)
            {
                if (!session.StarterIds.Contains(p.Id)) continue;
                var at = new Vector2(p.transform.position.x, p.transform.position.z);
                Assert.Greater(Vector2.Dot(at.normalized, front), 0.6f, $"starter {p.Id} lies at the front of the table"); // five pieces span about ±45° of the first ring
            }
            var marks = session.GetComponent<StarterMarks>();
            Assert.IsNotNull(marks);
            Assert.AreEqual(session.StarterIds.Count, marks.Pieces.Count, "each starter slot is outlined on the stand");
            Assert.IsTrue(marks.Glowing, "the start-here glow is on");

            var first = marks.Pieces[0];
            session.MarkPlaced(first, first.SlotPosition);
            yield return null;
            int hidden = 0;
            foreach (var lr in session.GetComponentsInChildren<LineRenderer>(true))
                if (lr.name == StarterMarks.MarkName && !lr.enabled) hidden++;
            Assert.AreEqual(1, hidden, "placing a starter hides its outline, and only its own");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Tidy_LinesTheLoosePiecesUpInFrontOfTheCamera()
        {
            yield return StartPuzzle(25);
            var session = _flow.Session;
            for (int i = 0; i < 15; i++) session.MarkPlaced(session.Pieces[i], session.Pieces[i].SlotPosition, notify: false);
            var rig = Object.FindFirstObjectByType<CameraRig>();
            rig.Orbit(new Vector2(400f, 0f)); // look from another side first
            yield return new WaitForSeconds(1.5f);
            _flow.Tidy();
            yield return new WaitForSeconds(0.8f);
            var front = new Vector2(-rig.TargetForward.x, -rig.TargetForward.z);
            foreach (var p in session.Pieces)
            {
                if (p.Placed) continue;
                var at = new Vector2(p.transform.position.x, p.transform.position.z);
                Assert.LessOrEqual(Vector2.Angle(at, front), ScatterLayout.FrontHalfAngle + 1f, $"piece {p.Id} is on the camera's side");
                var v = rig.Camera.WorldToViewportPoint(p.transform.position);
                Assert.IsTrue(v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f, $"piece {p.Id} is in view ({v})");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Tidy_TurnsLoosePiecesToFaceTheCamera()
        {
            yield return StartPuzzle(25, RotationLevel.Hard);
            var rig = Object.FindFirstObjectByType<CameraRig>();
            foreach (var p in _flow.Session.Pieces) p.transform.rotation = Quaternion.Euler(180f, 0f, 0f) * p.transform.rotation; // turn them all over
            _flow.Tidy();
            yield return new WaitForSeconds(0.6f);
            var toCamera = -rig.TargetForward;
            foreach (var p in _flow.Session.Pieces)
                Assert.Greater(Vector3.Dot(p.transform.rotation * p.FrontNormal, toCamera), 0.6f, $"piece {p.Id} faces the camera after Tidy");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Release_AwayFromSlot_PieceStaysPut()
        {
            yield return StartPuzzle(25);
            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var piece = _flow.Session.Pieces[2];
            interaction.BeginHold(piece);
            // Above the stand, well away from its own slot.
            var spot = piece.SlotPosition + Vector3.up * (piece.Radius * 4f + 0.2f);
            piece.transform.position = spot;
            interaction.DropHeld();
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(piece.Placed);
            Assert.Less(Vector3.Distance(spot, piece.transform.position), 1e-4f, "the piece stays where it was let go");
            Assert.AreEqual(Layers.Loose, piece.gameObject.layer, "it can be picked up again");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Step_Medium_TurnsAroundTheSelectedAxisIn15DegreeSteps()
        {
            yield return StartPuzzle(25, RotationLevel.Medium);
            var interaction = Object.FindFirstObjectByType<InteractionController>();
            var piece = _flow.Session.Pieces[1];
            interaction.BeginHold(piece);
            var start = piece.transform.rotation;
            interaction.Step(2);
            yield return new WaitForSeconds(0.2f);
            Assert.Less(Quaternion.Angle(Quaternion.AngleAxis(30f, Vector3.up) * start, piece.transform.rotation), 0.01f, "two steps around Y");

            interaction.SelectAxis(1);
            var mid = piece.transform.rotation;
            interaction.Step(-1);
            yield return new WaitForSeconds(0.2f);
            Assert.Less(Quaternion.Angle(Quaternion.AngleAxis(-15f, Vector3.right) * mid, piece.transform.rotation), 0.01f, "one step back around X");
            Assert.AreEqual(-15f, interaction.TurnedDegrees, 1e-4f);
            interaction.DropHeld();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Restart_ReusesTheCluePhotos()
        {
            yield return StartPuzzle(25);
            var before = _flow.Session.Clues;
            int seed = _flow.Seed;
            yield return Restart();
            CollectionAssert.AreEqual(before, _flow.Session.Clues, "same finished-model photos, not a re-render with old pieces around");
            Assert.IsTrue(before[0] != null, "the photos survive the restart");
            Assert.AreNotEqual(seed, _flow.Seed, "a restart cuts the scan anew");
            Assert.AreEqual(25, _flow.Session.Total);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator RestartAndMenu_DoNotPileUpMeshes()
        {
            yield return StartPuzzle(25);
            yield return null;
            int afterFirst = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            for (int i = 0; i < 3; i++)
            {
                yield return Restart();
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
