using System.Linq;
using NUnit.Framework;
using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class MeshOpsTests
    {
        [Test]
        public void Weld_MergesDuplicatePositions()
        {
            var weld = MeshOps.Weld(TestMeshes.Cube24(), 1e-5f);
            Assert.AreEqual(24, weld.Length);
            Assert.AreEqual(8, weld.Distinct().Count());
        }

        [Test]
        public void RemoveSmallIslands_DropsDebris()
        {
            var m = TestMeshes.TwoIslands(out int bigCount);
            var cleaned = MeshOps.RemoveSmallIslands(m, 0.01f);
            Assert.AreEqual(bigCount, cleaned.TriangleCount);
            Assert.AreEqual(cleaned.TriangleCount, cleaned.TriangleSubmesh.Count);
        }

        [Test]
        public void Subdivide_QuadruplesTrianglesKeepsArea()
        {
            var m = TestMeshes.Icosphere(1);
            var s = MeshOps.Subdivide(m);
            Assert.AreEqual(m.TriangleCount * 4, s.TriangleCount);
            Assert.AreEqual(MeshOps.Area(m), MeshOps.Area(s), 1e-4f);
            Assert.AreEqual(s.Positions.Count, s.Uvs.Count);
        }

        [Test]
        public void Normalize_FitsOneMetreOnStand()
        {
            var m = TestMeshes.Icosphere(2, 3.7f, new Vector3(10f, -4f, 2f));
            var n = MeshOps.Normalize(m, 1f);
            var b = MeshOps.Bounds(n);
            Assert.AreEqual(1f, Mathf.Max(b.size.x, b.size.y, b.size.z), 1e-4f);
            Assert.AreEqual(0f, b.min.y, 1e-4f);
            Assert.AreEqual(0f, b.center.x, 1e-4f);
            Assert.AreEqual(0f, b.center.z, 1e-4f);
        }

        [Test]
        public void Rotate90_X_SwapsYAndZExtents()
        {
            var m = TestMeshes.Grid(4); // 1 m in X and Z, flat in Y
            var r = MeshOps.Rotate90(m, 0);
            var b = MeshOps.Bounds(r);
            Assert.AreEqual(1f, b.size.y, 1e-4f);
            Assert.AreEqual(0f, b.size.z, 1e-4f);
            Assert.AreEqual(0f, b.min.y, 1e-4f);
        }
    }
}
