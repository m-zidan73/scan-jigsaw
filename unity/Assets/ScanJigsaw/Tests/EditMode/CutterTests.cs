using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using ScanJigsaw.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ScanJigsaw.Tests
{
    public class CutterTests
    {
        static CutResult Cut(MeshData m, int pieces, int seed = 3) =>
            PuzzleCutter.Cut(m, new CutSettings { PieceCount = pieces, Seed = seed }, null);

        /// <summary>Solid pieces (inner surface and walls), the optional thick mode.</summary>
        static CutResult CutSolid(MeshData m, int pieces, int seed = 3) =>
            PuzzleCutter.Cut(m, new CutSettings { PieceCount = pieces, Seed = seed, ThicknessFraction = 0.015f }, null);

        [Test]
        public void Thicken_ZeroThickness_KeepsOnlyTheSurface()
        {
            var hemi = TestMeshes.OpenHemisphere(3);
            var piece = Thickener.Build(new Patch { Label = 0, Mesh = hemi }, 0, 1, 0f, 0.004f);
            Assert.AreEqual(hemi.TriangleCount, piece.Mesh.TriangleCount);
            Assert.AreEqual(2, piece.Mesh.SubmeshCount, "the card submesh stays, empty, so materials still line up");
            Assert.IsFalse(piece.Mesh.TriangleSubmesh.Contains(1));
        }

        [Test]
        public void Cut_Default_IsSurfaceOnly()
        {
            var sphere = TestMeshes.Icosphere(4);
            var r = Cut(sphere, 25);
            foreach (var p in r.Pieces) Assert.IsFalse(p.Mesh.TriangleSubmesh.Contains(1), $"piece {p.Id} has walls");
        }

        [TestCase(25)]
        [TestCase(50)]
        [TestCase(100)]
        public void Cut_ExactPieceCount(int pieces)
        {
            var r = Cut(TestMeshes.Icosphere(5), pieces);
            Assert.AreEqual(pieces, r.Pieces.Count);
            Assert.IsTrue(r.Pieces.All(p => p.Mesh.TriangleCount > 0));
            CollectionAssert.AreEqual(Enumerable.Range(0, pieces), r.Pieces.Select(p => p.Id));
        }

        [Test]
        public void Cut_LowPolyMesh_StillGivesExactCount()
        {
            var r = Cut(TestMeshes.Icosphere(2), 100);
            Assert.AreEqual(100, r.Pieces.Count);
        }

        [Test]
        public void Cut_SameSeed_SameResult()
        {
            var a = Cut(TestMeshes.Icosphere(4), 25, 9);
            var b = Cut(TestMeshes.Icosphere(4), 25, 9);
            CollectionAssert.AreEqual(a.Pieces.Select(p => p.Mesh.Positions.Count), b.Pieces.Select(p => p.Mesh.Positions.Count));
            Assert.AreEqual(a.Pieces[0].Centroid, b.Pieces[0].Centroid);
        }

        [Test]
        public void Plan_LongBorder_KnobIsBigAndHasANeck()
        {
            // Two 1 x 2 halves of a flat sheet, sharing a 1 m border along x.
            var m = TestMeshes.Grid(40);
            for (int i = 0; i < m.Positions.Count; i++) m.Positions[i] = Vector3.Scale(m.Positions[i], new Vector3(1f, 1f, 4f));
            var weld = MeshOps.Weld(m, 1e-6f);
            var g = new MeshGraph(m, weld);
            var labels = new int[g.VertexCount];
            for (int v = 0; v < g.VertexCount; v++) labels[v] = g.Positions[v].z < 0f ? 0 : 1;
            var knobs = KnobPlanner.Plan(g, labels, new CutSettings(), new System.Random(5));
            Assert.AreEqual(1, knobs.Count);
            var k = knobs[0];
            Assert.GreaterOrEqual(k.HeadRadius, 0.18f, "the head reads clearly against a 1 m border");
            Assert.LessOrEqual(k.NeckHalfWidth, 0.55f * k.HeadRadius, "a neck clearly narrower than the head");
            Assert.Greater(k.HeadOffset, k.HeadRadius, "the head sits out past the border, on a neck");
        }

        [Test]
        public void Cut_KnobsExist()
        {
            Assert.Greater(Cut(TestMeshes.Icosphere(5), 25).KnobCount, 0);
        }

        [Test]
        public void Thicken_OpenHemisphere_HasWallOnEveryBoundaryEdge()
        {
            var hemi = TestMeshes.OpenHemisphere(3);
            int boundaryEdges = FragmentMerger.BoundaryEdges(hemi, null).Count;
            Assert.Greater(boundaryEdges, 0);
            var piece = Thickener.Build(new Patch { Label = 0, Mesh = hemi }, 0, 1, 0.02f, 0.004f);
            int card = piece.Mesh.TriangleSubmesh.Count(s => s == 1);
            int scan = piece.Mesh.TriangleSubmesh.Count(s => s == 0);
            Assert.AreEqual(hemi.TriangleCount, scan);
            Assert.AreEqual(hemi.TriangleCount + 2 * boundaryEdges, card); // inner surface + one wall quad per edge
            // A closed solid: every edge is shared by exactly two triangles.
            Assert.AreEqual(0, FragmentMerger.BoundaryEdges(piece.Mesh, null).Count);
        }

        [Test]
        public void Thicken_BumpySurface_CardTrianglesFaceTheirNormals()
        {
            AssertCardFacing(CutSolid(MeshOps.Subdivide(TestMeshes.BumpySphere(5)), 25));
        }

        [Test]
        public void Thicken_CardTrianglesFaceTheirNormals()
        {
            AssertCardFacing(CutSolid(MeshOps.Subdivide(TestMeshes.Icosphere(5)), 25));
        }

        static void AssertCardFacing(CutResult r)
        {
            int bad = 0, total = 0;
            foreach (var p in r.Pieces)
            {
                var m = p.Mesh;
                for (int t = 0; t < m.TriangleCount; t++)
                {
                    if (m.TriangleSubmesh[t] != 1) continue;
                    int a = m.Triangles[t * 3], b = m.Triangles[t * 3 + 1], c = m.Triangles[t * 3 + 2];
                    var face = Vector3.Cross(m.Positions[b] - m.Positions[a], m.Positions[c] - m.Positions[a]);
                    if (face.sqrMagnitude < 1e-14f) continue;
                    total++;
                    if (Vector3.Dot(face, m.Normals[a] + m.Normals[b] + m.Normals[c]) <= 0f) bad++;
                }
            }
            Assert.Less((float)bad / total, 0.01f, $"{bad} of {total} card triangles face away from their normals");
        }

        [Test]
        public void Thicken_KeepsScanSubmeshesAndAddsCard()
        {
            var r = CutSolid(TestMeshes.TwoMaterialIcosphere(4), 25);
            foreach (var p in r.Pieces)
            {
                Assert.AreEqual(3, p.Mesh.SubmeshCount);
                Assert.IsTrue(p.Mesh.TriangleSubmesh.Contains(2));
            }
            Assert.IsTrue(r.Pieces.Any(p => p.Mesh.TriangleSubmesh.Contains(0)));
            Assert.IsTrue(r.Pieces.Any(p => p.Mesh.TriangleSubmesh.Contains(1)));
        }

        [Test]
        public void Thicken_CentroidAtOrigin()
        {
            var r = Cut(TestMeshes.Icosphere(4), 25);
            foreach (var p in r.Pieces)
            {
                var (c, _) = Thickener.CentroidAndRadius(p.Mesh, 1); // outer (scan) surface only
                Assert.Less(c.magnitude, 1e-3f);
                Assert.Greater(p.Radius, 0f);
                Assert.Greater(p.Centroid.magnitude, 0.3f); // pieces of a 0.5 m sphere sit near its surface
            }
        }

        [Test, Category("Slow")]
        public void Cut_150kTriangles_100Pieces_Under10s()
        {
            var m = TestMeshes.Grid(274); // 150,152 triangles
            var sw = Stopwatch.StartNew();
            var r = Cut(m, 100);
            sw.Stop();
            Debug.Log($"[Timing] {m.TriangleCount} triangles into 100 pieces: {sw.ElapsedMilliseconds} ms");
            Assert.AreEqual(100, r.Pieces.Count);
            Assert.Less(sw.Elapsed.TotalSeconds, 10.0);
        }
    }
}
