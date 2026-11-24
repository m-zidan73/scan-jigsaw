using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Multi-source Dijkstra over the welded graph. Each vertex takes the label of the seed
    /// it is geodesically closest to, so every region is one connected patch. Noise on the
    /// edge weights makes the borders wander instead of following straight bisectors.
    /// </summary>
    public static class RegionGrower
    {
        public static int[] Grow(MeshGraph g, int[] seeds, NoiseField noise, float amplitude)
        {
            return Grow(g, seeds, noise, amplitude, out _);
        }

        /// <summary>The noisy edge length the regions grow along; the cutter reuses it to place cut points.</summary>
        public static float EdgeWeight(Vector3 a, Vector3 b, NoiseField noise, float amplitude)
        {
            float len = (a - b).magnitude;
            float w = len * (1f + amplitude * noise.Sample((a + b) * 0.5f));
            return w < 0.05f * len ? 0.05f * len : w;
        }

        /// <summary>Also returns each vertex's noisy geodesic distance to its own seed.</summary>
        public static int[] Grow(MeshGraph g, int[] seeds, NoiseField noise, float amplitude, out float[] distances)
        {
            int n = g.VertexCount;
            var dist = new float[n];
            distances = dist;
            var label = new int[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; label[i] = -1; }

            var heap = new MinHeap(n);
            for (int s = 0; s < seeds.Length; s++)
            {
                dist[seeds[s]] = 0f;
                label[seeds[s]] = s;
                heap.Push(seeds[s], 0f);
            }

            while (heap.Count > 0)
            {
                var (v, d) = heap.Pop();
                if (d > dist[v]) continue;
                var pv = g.Positions[v];
                foreach (int u in g.Neighbors[v])
                {
                    float nd = d + EdgeWeight(pv, g.Positions[u], noise, amplitude);
                    if (nd < dist[u])
                    {
                        dist[u] = nd;
                        label[u] = label[v];
                        heap.Push(u, nd);
                    }
                }
            }
            // A component without a seed can't be reached; give its vertices label 0.
            for (int i = 0; i < n; i++) if (label[i] < 0) label[i] = 0;
            return label;
        }

        /// <summary>Binary heap of (vertex, priority) with lazy deletion.</summary>
        sealed class MinHeap
        {
            readonly List<(int v, float p)> _items;
            public MinHeap(int capacity) { _items = new List<(int, float)>(capacity); }
            public int Count => _items.Count;

            public void Push(int v, float p)
            {
                _items.Add((v, p));
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) >> 1;
                    if (_items[parent].p <= p) break;
                    _items[i] = _items[parent];
                    i = parent;
                }
                _items[i] = (v, p);
            }

            public (int v, float p) Pop()
            {
                var top = _items[0];
                var last = _items[_items.Count - 1];
                _items.RemoveAt(_items.Count - 1);
                int n = _items.Count;
                if (n > 0)
                {
                    int i = 0;
                    while (true)
                    {
                        int l = 2 * i + 1;
                        if (l >= n) break;
                        int r = l + 1;
                        int c = r < n && _items[r].p < _items[l].p ? r : l;
                        if (_items[c].p >= last.p) break;
                        _items[i] = _items[c];
                        i = c;
                    }
                    _items[i] = last;
                }
                return top;
            }
        }
    }
}
