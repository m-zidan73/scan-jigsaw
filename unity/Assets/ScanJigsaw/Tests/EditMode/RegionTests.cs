using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    public class RegionTests
    {
        static (MeshData m, int[] weld, MeshGraph g) Build(MeshData m)
        {
            var weld = MeshOps.Weld(m, 1e-5f);
            return (m, weld, new MeshGraph(m, weld));
        }

        [Test]
        public void Pick_ReturnsExactCountDistinct()
        {
            var (m, weld, g) = Build(TestMeshes.Icosphere(5));
            var seeds = SeedPicker.Pick(g, m, weld, 50, new System.Random(1));
            Assert.AreEqual(50, seeds.Length);
            Assert.AreEqual(50, seeds.Distinct().Count());
        }

        [Test]
        public void Pick_TwoComponents_AtLeastOneSeedEach()
        {
            var m = TestMeshes.TwoIslands(out _);
            var (_, weld, g) = Build(m);
            Assert.AreEqual(2, g.ComponentCount);
            var seeds = SeedPicker.Pick(g, m, weld, 10, new System.Random(2));
            Assert.AreEqual(10, seeds.Length);
            Assert.AreEqual(2, seeds.Select(s => g.ComponentOf[s]).Distinct().Count());
        }

        [Test]
        public void Grow_EveryVertexLabelled_AllLabelsUsed()
        {
            var (m, weld, g) = Build(TestMeshes.Icosphere(4));
            var seeds = SeedPicker.Pick(g, m, weld, 25, new System.Random(3));
            var labels = RegionGrower.Grow(g, seeds, new NoiseField(3, 6f), 0.35f);
            Assert.AreEqual(g.VertexCount, labels.Length);
            Assert.IsTrue(labels.All(l => l >= 0 && l < 25));
            Assert.AreEqual(25, labels.Distinct().Count());
        }

        [Test]
        public void Grow_EachLabelIsConnected()
        {
            var (m, weld, g) = Build(TestMeshes.Icosphere(4));
            var seeds = SeedPicker.Pick(g, m, weld, 25, new System.Random(4));
            var labels = RegionGrower.Grow(g, seeds, new NoiseField(4, 6f), 0.35f);
            for (int l = 0; l < 25; l++)
            {
                int start = System.Array.IndexOf(labels, l);
                var seen = new HashSet<int> { start };
                var stack = new Stack<int>();
                stack.Push(start);
                while (stack.Count > 0)
                    foreach (int n in g.Neighbors[stack.Pop()])
                        if (labels[n] == l && seen.Add(n)) stack.Push(n);
                Assert.AreEqual(labels.Count(x => x == l), seen.Count, $"label {l}");
            }
        }

        [Test]
        public void Grow_SameSeed_SameLabels()
        {
            var (m, weld, g) = Build(TestMeshes.Icosphere(4));
            int[] Run()
            {
                var seeds = SeedPicker.Pick(g, m, weld, 25, new System.Random(5));
                return RegionGrower.Grow(g, seeds, new NoiseField(5, 6f), 0.35f);
            }
            CollectionAssert.AreEqual(Run(), Run());
        }

        [Test]
        public void Noise_RangeAndDeterminism()
        {
            var a = new NoiseField(7, 6f);
            var b = new NoiseField(7, 6f);
            var rng = new System.Random(9);
            for (int i = 0; i < 2000; i++)
            {
                var p = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * 3f - Vector3.one;
                float v = a.Sample(p);
                Assert.That(v, Is.InRange(-1f, 1f));
                Assert.AreEqual(v, b.Sample(p));
            }
            Assert.AreNotEqual(new NoiseField(8, 6f).Sample(new Vector3(0.3f, 0.2f, 0.1f)), a.Sample(new Vector3(0.3f, 0.2f, 0.1f)));
        }
    }
}
