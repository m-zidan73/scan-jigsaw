using System.Collections;
using System.IO;
using NUnit.Framework;
using ScanJigsaw.Game;
using ScanJigsaw.Import;
using ScanJigsaw.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ScanJigsaw.Tests
{
    /// <summary>The whole game in one pass: load the scene, start a puzzle, snap, hint, tidy, solve, win.</summary>
    public class SmokeTest
    {
        static readonly int[] Counts = { 25, 50, 100 };

        [UnityTest, Timeout(180000)]
        public IEnumerator Smoke_LoadCutSolve_Wins([ValueSource(nameof(Counts))] int pieces)
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var flow = Object.FindFirstObjectByType<GameFlow>();
            Assert.IsNotNull(flow, "GameFlow in Main.unity");
            Assert.AreEqual(FlowState.ScanSelect, flow.State);

            var samples = ScanLibrary.ListSamples();
            var task = flow.StartPuzzle(samples[samples.Count - 1], pieces, true);
            float start = Time.realtimeSinceStartup;
            while (flow.State != FlowState.Playing && Time.realtimeSinceStartup - start < 90f)
            {
                if (task.IsFaulted) Assert.Fail(task.Exception.GetBaseException().ToString());
                yield return null;
            }
            Assert.AreEqual(FlowState.Playing, flow.State, "the puzzle started");
            var session = flow.Session;
            Assert.AreEqual(pieces, session.Total);
            foreach (var p in session.Pieces)
            {
                var pos = p.transform.position;
                var mb = p.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.IsTrue(float.IsFinite(pos.x) && float.IsFinite(pos.y) && float.IsFinite(pos.z) && pos.magnitude < 20f,
                    $"piece {p.Id} position {pos} rotation {p.transform.rotation} mesh bounds {mb} slot {p.SlotPosition}");
                Assert.IsTrue(mb.extents.magnitude < 5f, $"piece {p.Id} mesh bounds {mb}");
            }
            Assert.That(session.Clues.Length, Is.InRange(3, 5));
            Assert.AreEqual(session.Clues.Length, session.ClueTitles.Length);
            int completedCount = 0;
            session.CompletedEvent += () => completedCount++;
            yield return new WaitForSeconds(0.5f);
            Shoot($"smoke_{pieces}_playing.png");

            // One piece through the real snap path (glide, MarkPlaced, outline, ripple).
            var snap = Object.FindFirstObjectByType<SnapController>();
            var piece = session.Pieces[0];
            piece.transform.position = piece.SlotPosition + Vector3.up * piece.Radius * 0.2f;
            snap.Snap(piece);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(piece.Placed, "snapped piece is placed");
            Assert.AreEqual(1, session.PlacedCount);

            flow.Hint();
            flow.Tidy();
            yield return new WaitForSeconds(0.6f);
            foreach (var p in session.Pieces)
                if (!p.Placed) Assert.GreaterOrEqual(new Vector2(p.transform.position.x, p.transform.position.z).magnitude, session.StandRadius, "tidied pieces stay off the stand");

            DevShortcuts.PlaceAllBut(session, 0);
            start = Time.realtimeSinceStartup;
            while (flow.State != FlowState.Won && Time.realtimeSinceStartup - start < 5f) yield return null;
            Assert.AreEqual(FlowState.Won, flow.State);
            Assert.AreEqual(1, completedCount, "completed fires once");
            Shoot($"smoke_{pieces}_won.png");

            flow.BackToMenu();
            yield return null;
            Assert.AreEqual(FlowState.ScanSelect, flow.State);
            Assert.IsNull(flow.Session);
        }

        static void Shoot(string file)
        {
            var cam = Camera.main;
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".preview"));
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(rt);
        }
    }
}
