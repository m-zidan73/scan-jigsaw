using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>Places one knob on every long enough border between two regions.</summary>
    public static class KnobPlanner
    {
        const int MinCrossingEdges = 3;
        const float MinBorderInEdges = 2f;

        // Knob shape as fractions of the border length L: a round head on a narrow neck,
        // big enough to read clearly in the piece outline.
        const float NeckHalfWidth = 0.12f, HeadRadius = 0.24f, HeadOffset = 0.36f;
        const float Reach = HeadOffset + HeadRadius; // how far the knob reaches into the neighbour
        const int AcrossSampleEdges = 5;

        public static List<Knob> Plan(MeshGraph g, int[] labels, CutSettings s, System.Random rng)
        {
            // Crossing edges per label pair, stored as (vertex in the lower label, vertex in the higher label).
            var pairs = new SortedDictionary<long, List<(int lo, int hi)>>();
            double edgeSum = 0;
            int edgeCount = 0;
            for (int v = 0; v < g.VertexCount; v++)
                foreach (int u in g.Neighbors[v])
                {
                    if (u <= v) continue;
                    edgeSum += (g.Positions[u] - g.Positions[v]).magnitude;
                    edgeCount++;
                    int a = labels[v], b = labels[u];
                    if (a == b) continue;
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (!pairs.TryGetValue(key, out var list)) pairs[key] = list = new List<(int, int)>();
                    list.Add(a < b ? (v, u) : (u, v));
                }
            float meanEdge = edgeCount > 0 ? (float)(edgeSum / edgeCount) : 0f;
            var regionRadius = RegionRadii(g, labels);

            var knobs = new List<Knob>();
            foreach (var kv in pairs)
            {
                var edges = kv.Value;
                if (edges.Count < MinCrossingEdges) continue;
                int labelLo = (int)(kv.Key >> 32), labelHi = (int)(kv.Key & 0xFFFFFFFF);

                // Two crossing edges per triangle along the border, so the border is about half their summed length.
                float length = 0f;
                var mids = new Vector3[edges.Count];
                var mean = Vector3.zero;
                for (int i = 0; i < edges.Count; i++)
                {
                    var a = g.Positions[edges[i].lo];
                    var b = g.Positions[edges[i].hi];
                    length += (b - a).magnitude;
                    mids[i] = (a + b) * 0.5f;
                    mean += mids[i];
                }
                length *= 0.5f;
                mean /= edges.Count;
                if (length < MinBorderInEdges * meanEdge) continue;

                bool lowOwns = rng.NextDouble() < 0.5;
                float shift = ((float)rng.NextDouble() * 2f - 1f) * 0.15f * length;
                float sizeFactor = (1f + ((float)rng.NextDouble() * 2f - 1f) * 0.2f) * s.KnobScale;
                // Never let a knob swallow a small neighbour.
                int other = lowOwns ? labelHi : labelLo;
                sizeFactor = Mathf.Min(sizeFactor, 0.45f * regionRadius[other] / (Reach * length));

                // Rough direction along the border: between its two far ends.
                var end1 = Farthest(mids, mean);
                var end2 = Farthest(mids, end1);
                var alongBorder = (end2 - end1).sqrMagnitude > 1e-12f ? (end2 - end1).normalized : Vector3.right;
                int centerIdx = Nearest(mids, mean + alongBorder * shift);

                var (cLo, cHi) = edges[centerIdx];
                var normal = (g.Normals[cLo] + g.Normals[cHi]).normalized;

                // Across: average owner-to-other direction over the crossing edges nearest the centre.
                var across = Vector3.zero;
                foreach (int i in NearestIndices(mids, mids[centerIdx], AcrossSampleEdges))
                {
                    var d = g.Positions[edges[i].hi] - g.Positions[edges[i].lo];
                    across += lowOwns ? d : -d;
                }
                across = Vector3.ProjectOnPlane(across, normal);
                if (across.sqrMagnitude < 1e-12f) continue;
                across.Normalize();
                var along = Vector3.Cross(normal, across).normalized;

                knobs.Add(new Knob(
                    lowOwns ? labelLo : labelHi,
                    lowOwns ? labelHi : labelLo,
                    mids[centerIdx], normal, along, across,
                    NeckHalfWidth * length * sizeFactor,
                    HeadRadius * length * sizeFactor,
                    HeadOffset * length * sizeFactor,
                    0.5f * length));
            }
            return knobs;
        }

        /// <summary>Per region: the largest distance from its centroid to one of its vertices.</summary>
        static float[] RegionRadii(MeshGraph g, int[] labels)
        {
            int n = 0;
            foreach (int l in labels) n = Mathf.Max(n, l + 1);
            var sum = new Vector3[n];
            var count = new int[n];
            for (int v = 0; v < g.VertexCount; v++) { sum[labels[v]] += g.Positions[v]; count[labels[v]]++; }
            var radius = new float[n];
            for (int v = 0; v < g.VertexCount; v++)
            {
                int l = labels[v];
                float d = (g.Positions[v] - sum[l] / Mathf.Max(count[l], 1)).magnitude;
                if (d > radius[l]) radius[l] = d;
            }
            return radius;
        }

        static Vector3 Farthest(Vector3[] pts, Vector3 from)
        {
            int best = 0;
            float bestD = -1f;
            for (int i = 0; i < pts.Length; i++)
            {
                float d = (pts[i] - from).sqrMagnitude;
                if (d > bestD) { bestD = d; best = i; }
            }
            return pts[best];
        }

        static int Nearest(Vector3[] pts, Vector3 to)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < pts.Length; i++)
            {
                float d = (pts[i] - to).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        static IEnumerable<int> NearestIndices(Vector3[] pts, Vector3 to, int k)
        {
            var idx = new List<int>(pts.Length);
            for (int i = 0; i < pts.Length; i++) idx.Add(i);
            idx.Sort((a, b) => (pts[a] - to).sqrMagnitude.CompareTo((pts[b] - to).sqrMagnitude));
            return idx.GetRange(0, Mathf.Min(k, idx.Count));
        }
    }
}
