using System.Collections.Generic;
using NUnit.Framework;
using ScanJigsaw.Core;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    /// <summary>Play-test 5: a fresh cut per game, the floor's edge hint and the starter pieces.</summary>
    public class FloorAndStarterTests
    {
        // ---- test cuts ----

        /// <summary>One quad piece per cell of an n x n grid, stored relative to its centre like the cutter does.</summary>
        static void AddGrid(List<PieceMesh> pieces, int n, System.Func<float, float, Vector3> map)
        {
            for (int gy = 0; gy < n; gy++)
            for (int gx = 0; gx < n; gx++)
            {
                var corners = new[] { map(gx, gy), map(gx, gy + 1), map(gx + 1, gy + 1), map(gx + 1, gy) };
                var c = (corners[0] + corners[1] + corners[2] + corners[3]) / 4f;
                var m = new MeshData();
                foreach (var p in corners) { m.Positions.Add(p - c); m.Normals.Add(Vector3.up); }
                m.Triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
                m.TriangleSubmesh.AddRange(new[] { 0, 0 });
                m.SubmeshCount = 2;
                pieces.Add(new PieceMesh { Id = pieces.Count, Mesh = m, Centroid = c, Radius = 0.71f });
            }
        }

        /// <summary>A 4 x 4 floor (pieces 0-15, facing up at y = 0) with a 2 x 2 wall (16-19) standing on it.</summary>
        static CutResult FloorWithWall()
        {
            var pieces = new List<PieceMesh>();
            AddGrid(pieces, 4, (x, z) => new Vector3(x, 0f, z));
            AddGrid(pieces, 2, (x, y) => new Vector3(1f + x, y, 2f)); // vertical, facing -Z
            return new CutResult { Pieces = pieces, ModelSize = 4f };
        }

        /// <summary>The same wall alone: nothing to stand on.</summary>
        static CutResult WallOnly()
        {
            var pieces = new List<PieceMesh>();
            AddGrid(pieces, 3, (x, y) => new Vector3(x, y, 0f));
            return new CutResult { Pieces = pieces, ModelSize = 3f };
        }

        [Test]
        public void FloorFinder_FindsTheScannedGround_AndItsOuterRim()
        {
            var floor = FloorFinder.Find(FloorWithWall());
            Assert.IsTrue(floor.HasFloor);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }, floor.FloorPieceIds);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 7, 8, 11, 12, 13, 14, 15 }, floor.RimPieceIds, "the floor's outer ring");
        }

        [Test]
        public void FloorFinder_NoGround_NoFloor()
        {
            var floor = FloorFinder.Find(WallOnly());
            Assert.IsFalse(floor.HasFloor);
            Assert.IsEmpty(floor.FloorPieceIds);
            Assert.IsEmpty(floor.RimPieceIds);
        }

        [Test]
        public void CutSeeds_GiveADifferentCutEachTime()
        {
            var rng = new System.Random(5);
            var seen = new HashSet<int>();
            int prev = 1;
            for (int i = 0; i < 50; i++)
            {
                int s = CutSeeds.Next(rng, prev);
                Assert.AreNotEqual(prev, s, "never the same cut twice in a row");
                Assert.Greater(s, 0);
                seen.Add(s);
                prev = s;
            }
            Assert.Greater(seen.Count, 45);
        }

        [Test]
        public void StarterPieces_AreNeighbouringBasePieces_NearestTheCamera()
        {
            // Bottoms (lowest slot point) and XZ centres of 8 pieces; the model bottom is y = 0.
            var bottoms = new[] { 0f, 0f, 0f, 0f, 0.5f, 0.6f, 0f, 0f };
            var centres = new[]
            {
                new Vector2(0f, -1f), new Vector2(0.4f, -0.9f), new Vector2(-0.4f, -0.9f), new Vector2(0f, 1f),
                new Vector2(0f, -1f), new Vector2(0f, 0f), new Vector2(0.9f, 0.4f), new Vector2(-0.9f, 0.4f),
            };
            var ids = StarterPieces.Choose(bottoms, centres, toCamera: new Vector2(0f, -1f), modelSize: 2f, max: 3);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, ids, "the three base pieces on the camera side, side by side");
            Assert.AreEqual(0, ids[0], "the one nearest the camera first");
            Assert.IsEmpty(StarterPieces.Choose(new float[0], new Vector2[0], Vector2.down, 1f));
            Assert.AreEqual(StarterPieces.Max, StarterPieces.Choose(new float[9], new Vector2[9], Vector2.down, 1f).Count, "at most five");
        }

        [Test]
        public void FrontArc_TidiesEveryPieceOntoTheCamerasSide()
        {
            var front = new Vector2(0.6f, -0.8f);
            var radii = new List<float>();
            for (int i = 0; i < 12; i++) radii.Add(0.08f + 0.01f * (i % 3));
            var spots = ScatterLayout.FrontArc(radii, 0.7f, front);
            Assert.IsNotNull(spots);
            Assert.AreEqual(radii.Count, spots.Count);
            for (int i = 0; i < spots.Count; i++)
            {
                Assert.LessOrEqual(Vector2.Angle(spots[i], front), ScatterLayout.FrontHalfAngle + 0.5f, $"piece {i} is in front, not behind the stand");
                Assert.Greater(spots[i].magnitude, 0.7f + radii[i], "off the stand");
                for (int j = i + 1; j < spots.Count; j++)
                    Assert.GreaterOrEqual((spots[i] - spots[j]).magnitude, radii[i] + radii[j], $"pieces {i} and {j} don't overlap");
            }
            Assert.Less(Vector2.Angle(spots[0], front), 1f, "the first piece (a starter) sits straight ahead");

            var many = new List<float>();
            for (int i = 0; i < 200; i++) many.Add(0.1f);
            Assert.IsNull(ScatterLayout.FrontArc(many, 0.7f, front), "too many to fit in front: the caller spreads them all around instead");
        }

        [Test]
        public void StarterMarks_OutlineTheSlotsFootprint()
        {
            var pts = new List<Vector2> { new(0, 0), new(1, 0), new(1, 1), new(0, 1), new(0.5f, 0.5f), new(0.2f, 0.7f) };
            var hull = StarterMarks.Hull(pts);
            CollectionAssert.AreEquivalent(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, hull, "the outline, not the inside points");
        }

        [Test]
        public void StarterRow_SitsInFrontOfTheStand_AndTheRestKeepsClear()
        {
            var front = new Vector2(0f, -1f);
            var row = ScatterLayout.FrontRow(new[] { 0.1f, 0.1f, 0.1f }, 0.7f, front);
            Assert.AreEqual(3, row.Count);
            foreach (var p in row)
            {
                Assert.Greater(Vector2.Dot(p.normalized, front), 0.9f, "in front, toward the camera");
                Assert.Greater(p.magnitude, 0.7f + 0.1f, "off the stand");
            }
            for (int i = 0; i < row.Count; i++)
            for (int j = i + 1; j < row.Count; j++)
                Assert.GreaterOrEqual((row[i] - row[j]).magnitude, 0.2f, "no overlap in the row");

            var radii = new List<float>();
            for (int i = 0; i < 30; i++) radii.Add(0.1f);
            var reserved = new List<(Vector2, float)>();
            foreach (var p in row) reserved.Add((p, 0.1f));
            var rest = ScatterLayout.Positions(radii, 0.7f, 3, reserved);
            foreach (var p in rest)
            foreach (var (c, r) in reserved)
                Assert.GreaterOrEqual((p - c).magnitude, 0.1f + r, "loose pieces leave the starter row free");
        }
    }
}
