using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ScanJigsaw.Core;
using ScanJigsaw.Game;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class EdgeFinderTests
    {
        /// <summary>A 3 x 3 grid of unit squares, one piece per square, stored relative to each centre like the cutter does.</summary>
        static CutResult Grid()
        {
            var pieces = new List<PieceMesh>();
            for (int gy = 0; gy < 3; gy++)
            for (int gx = 0; gx < 3; gx++)
            {
                var c = new Vector3(gx + 0.5f, 0f, gy + 0.5f);
                var m = new MeshData();
                foreach (var p in new[] { new Vector3(gx, 0, gy), new Vector3(gx, 0, gy + 1), new Vector3(gx + 1, 0, gy + 1), new Vector3(gx + 1, 0, gy) })
                {
                    m.Positions.Add(p - c);
                    m.Normals.Add(Vector3.up);
                }
                m.Triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
                m.TriangleSubmesh.AddRange(new[] { 0, 0 });
                m.SubmeshCount = 2; // scan + empty card, like a surface-only cut
                pieces.Add(new PieceMesh { Id = gy * 3 + gx, Mesh = m, Centroid = c, Radius = 0.71f });
            }
            return new CutResult { Pieces = pieces, ModelSize = 3f };
        }

        [Test]
        public void OpenBorderShare_CountsOnlyBordersNoOtherPieceShares()
        {
            var share = EdgeFinder.OpenBorderShare(Grid());
            Assert.AreEqual(0.5f, share[0], 1e-4f, "corner: two of four sides are open");
            Assert.AreEqual(0.25f, share[1], 1e-4f, "side: one of four");
            Assert.AreEqual(0f, share[4], 1e-4f, "centre: closed in by neighbours");
        }

        [Test]
        public void EdgePieces_AreTheOuterRing()
        {
            var edges = EdgeFinder.EdgePieces(Grid());
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 5, 6, 7, 8 }, edges);
        }

        [Test]
        public void EdgeHelp_RevealsAboutAThirdOfTheEdge_NotAllOfIt()
        {
            var edges = Enumerable.Range(0, 20).ToList();
            var shown = EdgeHelp.Choose(edges, 7);
            Assert.That(shown.Count, Is.InRange(6, 8), "30-40% of 20");
            CollectionAssert.IsSubsetOf(shown, edges);
            CollectionAssert.AreEqual(shown, EdgeHelp.Choose(edges, 7), "the same pieces each time for one puzzle");
            Assert.AreEqual(1, EdgeHelp.Choose(new List<int> { 4, 9 }, 1).Count, "at least one");
            Assert.IsEmpty(EdgeHelp.Choose(new List<int>(), 1));
        }
    }
}
