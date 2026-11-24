using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class SplitTests
    {
        sealed class Run
        {
            public MeshData Mesh;
            public MeshGraph Graph;
            public int[] Labels;
            public List<Knob> Knobs;
            public List<Patch> Patches;
        }

        static Run Cut(MeshData m, int pieces, int seed, bool merge = false, int smoothing = SurfaceSplitter.SmoothingIterations)
        {
            var s = new CutSettings { PieceCount = pieces, Seed = seed };
            var weld = MeshOps.Weld(m, 1e-5f);
            var g = new MeshGraph(m, weld);
            var rng = new System.Random(seed);
            var noise = new NoiseField(seed, s.NoiseFrequency);
            var seeds = SeedPicker.Pick(g, m, weld, pieces, rng);
            var labels = RegionGrower.Grow(g, seeds, noise, s.NoiseAmplitude, out var dist);
            var knobs = KnobPlanner.Plan(g, labels, s, rng);
            var field = new LabelField(g, labels, dist, knobs, noise, s.NoiseAmplitude, pieces);
            var patches = SurfaceSplitter.Split(m, weld, field, pieces, smoothing);
            if (merge) patches = FragmentMerger.Merge(patches, s.MinFragmentFraction);
            return new Run { Mesh = m, Graph = g, Labels = labels, Knobs = knobs, Patches = patches };
        }

        static IEnumerable<(Vector3, Vector3)> BoundaryEdges(MeshData m)
        {
            var count = new Dictionary<(Vector3, Vector3), int>();
            for (int t = 0; t < m.TriangleCount; t++)
                for (int k = 0; k < 3; k++)
                {
                    var a = m.Positions[m.Triangles[t * 3 + k]];
                    var b = m.Positions[m.Triangles[t * 3 + (k + 1) % 3]];
                    var key = Key(a, b);
                    count.TryGetValue(key, out int c);
                    count[key] = c + 1;
                }
            return count.Where(kv => kv.Value == 1).Select(kv => kv.Key);
        }

        static (Vector3, Vector3) Key(Vector3 a, Vector3 b)
        {
            bool less = a.x < b.x || (a.x == b.x && (a.y < b.y || (a.y == b.y && a.z < b.z)));
            return less ? (a, b) : (b, a);
        }

        [Test]
        public void Plan_CreatesKnobsForLongBorders()
        {
            var r = Cut(TestMeshes.Icosphere(5), 25, 11);
            var pairs = new HashSet<(int, int)>();
            for (int v = 0; v < r.Graph.VertexCount; v++)
                foreach (int u in r.Graph.Neighbors[v])
                    if (r.Labels[u] != r.Labels[v]) pairs.Add((Mathf.Min(r.Labels[u], r.Labels[v]), Mathf.Max(r.Labels[u], r.Labels[v])));
            Assert.GreaterOrEqual(r.Knobs.Count, pairs.Count / 2);
            Assert.IsTrue(r.Knobs.All(k => k.Owner != k.Other));
        }

        [Test]
        public void KnobContains_HeadAndNeckInside_FarOutside()
        {
            var k = new Knob(0, 1, Vector3.zero, Vector3.up, Vector3.right, Vector3.forward, 0.05f, 0.1f, 0.2f, 0.5f);
            Assert.IsTrue(k.Contains(new Vector3(0f, 0f, 0.2f)), "head centre");
            Assert.IsTrue(k.Contains(new Vector3(0f, 0f, 0.1f)), "neck");
            Assert.IsTrue(k.Contains(new Vector3(0.04f, 0f, 0.05f)), "neck side");
            Assert.IsTrue(k.Contains(new Vector3(0.08f, 0f, 0.25f)), "head side");
            Assert.IsFalse(k.Contains(new Vector3(0.08f, 0f, 0.05f)), "beside the neck");
            Assert.IsFalse(k.Contains(new Vector3(0f, 0f, 0.35f)), "past the head");
            Assert.IsFalse(k.Contains(new Vector3(0f, 0.6f, 0.2f)), "beyond depth limit");
        }

        [Test]
        public void Split_TotalAreaPreserved()
        {
            var r = Cut(TestMeshes.Icosphere(5), 25, 12);
            float area = r.Patches.Sum(p => MeshOps.Area(p.Mesh));
            Assert.AreEqual(MeshOps.Area(r.Mesh), area, MeshOps.Area(r.Mesh) * 0.005f);
        }

        [Test]
        public void Split_ReturnsOnePatchPerLabel()
        {
            var r = Cut(TestMeshes.Icosphere(5), 25, 13);
            Assert.AreEqual(25, r.Patches.Count);
            Assert.AreEqual(25, r.Patches.Select(p => p.Label).Distinct().Count());
            Assert.IsTrue(r.Patches.All(p => p.Mesh.TriangleCount > 0));
        }

        [Test]
        public void Split_NeighboursShareBorderPositions()
        {
            var r = Cut(TestMeshes.Icosphere(5), 25, 14);
            var edgeOwners = new Dictionary<(Vector3, Vector3), int>();
            var perPatch = r.Patches.Select(p => BoundaryEdges(p.Mesh).ToList()).ToList();
            for (int i = 0; i < perPatch.Count; i++)
                foreach (var e in perPatch[i])
                {
                    edgeOwners.TryGetValue(e, out int c);
                    edgeOwners[e] = c + 1;
                }
            // A closed sphere has no original boundary, so every patch border edge must appear exactly twice.
            int unmatched = edgeOwners.Count(kv => kv.Value != 2);
            Assert.AreEqual(0, unmatched);
        }

        [Test]
        public void Split_PreservesSubmeshPerTriangle()
        {
            var r = Cut(TestMeshes.TwoMaterialIcosphere(5), 25, 15);
            int checkedCount = 0;
            foreach (var p in r.Patches)
            {
                Assert.AreEqual(2, p.Mesh.SubmeshCount);
                for (int t = 0; t < p.Mesh.TriangleCount; t++)
                {
                    var c = TestMeshes.Centroid(p.Mesh, t);
                    if (Mathf.Abs(c.z) < 0.05f) continue;
                    Assert.AreEqual(c.z > 0f ? 0 : 1, p.Mesh.TriangleSubmesh[t]);
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount, 1000);
        }

        /// <summary>Fraction of border vertices where the border turns by more than <paramref name="degrees"/>.</summary>
        static float SharpTurnFraction(Run r, float degrees)
        {
            int sharp = 0, total = 0;
            foreach (var p in r.Patches)
            {
                var next = new Dictionary<Vector3, List<Vector3>>();
                foreach (var (a, b) in BoundaryEdges(p.Mesh))
                {
                    if (!next.TryGetValue(a, out var la)) next[a] = la = new List<Vector3>();
                    if (!next.TryGetValue(b, out var lb)) next[b] = lb = new List<Vector3>();
                    la.Add(b); lb.Add(a);
                }
                foreach (var kv in next)
                {
                    if (kv.Value.Count != 2) continue;
                    var d1 = (kv.Key - kv.Value[0]).normalized;
                    var d2 = (kv.Value[1] - kv.Key).normalized;
                    total++;
                    if (Vector3.Angle(d1, d2) > degrees) sharp++;
                }
            }
            return total > 0 ? (float)sharp / total : 0f;
        }

        [Test]
        public void Split_BordersHaveFewSharpTurns()
        {
            var r = Cut(MeshOps.Subdivide(MeshOps.Subdivide(TestMeshes.Icosphere(5))), 25, 18);
            float sharp = SharpTurnFraction(r, 60f);
            Assert.Less(sharp, 0.05f, $"{sharp:P1} of border vertices turn more than 60°");
        }

        [Test]
        public void Split_SmoothingShortensTheBorders()
        {
            float BorderLength(Run r) => r.Patches.Sum(p => BoundaryEdges(p.Mesh).Sum(e => (e.Item1 - e.Item2).magnitude));
            float raw = BorderLength(Cut(TestMeshes.Icosphere(5), 25, 17, smoothing: 0));
            float smooth = BorderLength(Cut(TestMeshes.Icosphere(5), 25, 17));
            Assert.Less(smooth, raw * 0.95f);
        }

        [Test]
        public void Merge_EveryPatchIsOneComponent()
        {
            var r = Cut(TestMeshes.Icosphere(5), 50, 16, merge: true);
            Assert.AreEqual(50, r.Patches.Count);
            foreach (var p in r.Patches)
                Assert.AreEqual(1, FragmentMerger.Components(p.Mesh).Count, $"patch {p.Label}");
        }
    }
}
