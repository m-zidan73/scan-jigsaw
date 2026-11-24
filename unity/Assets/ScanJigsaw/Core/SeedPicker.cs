using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Picks well-spread seed vertices: seeds are shared between components by area
    /// (at least one each), then farthest-point sampling runs over area-weighted samples.
    /// </summary>
    public static class SeedPicker
    {
        const int SamplesPerSeed = 20;

        public static int[] Pick(MeshGraph g, MeshData m, int[] weld, int count, System.Random rng)
        {
            var perComponent = ShareByArea(g.ComponentArea, count);

            // Triangles grouped by component.
            var trisOf = new List<int>[g.ComponentCount];
            for (int c = 0; c < g.ComponentCount; c++) trisOf[c] = new List<int>();
            for (int t = 0; t < m.TriangleCount; t++) trisOf[g.ComponentOf[weld[m.Triangles[t * 3]]]].Add(t);

            var result = new List<int>(count);
            for (int c = 0; c < g.ComponentCount; c++)
            {
                int k = perComponent[c];
                if (k == 0) continue;
                result.AddRange(PickInComponent(g, m, weld, trisOf[c], k, rng));
            }
            return result.ToArray();
        }

        /// <summary>Largest-remainder split of <paramref name="count"/> by area, with at least 1 per component while seeds last.</summary>
        static int[] ShareByArea(float[] areas, int count)
        {
            int n = areas.Length;
            var share = new int[n];
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            Array.Sort(order, (a, b) => areas[b].CompareTo(areas[a]));
            int left = count;
            foreach (int c in order) if (left > 0) { share[c] = 1; left--; }
            float total = 0f;
            foreach (var a in areas) total += a;
            var remainders = new List<(float rem, int c)>();
            int given = 0;
            float extraTotal = left;
            for (int i = 0; i < n; i++)
            {
                float exact = total > 0f ? areas[i] / total * extraTotal : 0f;
                int whole = Mathf.FloorToInt(exact);
                share[i] += whole;
                given += whole;
                remainders.Add((exact - whole, i));
            }
            remainders.Sort((a, b) => b.rem != a.rem ? b.rem.CompareTo(a.rem) : a.c.CompareTo(b.c));
            for (int i = 0; given < left; i++, given++) share[remainders[i % n].c]++;
            return share;
        }

        static IEnumerable<int> PickInComponent(MeshGraph g, MeshData m, int[] weld, List<int> tris, int k, System.Random rng)
        {
            var cumulative = new float[tris.Count];
            float acc = 0f;
            for (int i = 0; i < tris.Count; i++) { acc += MeshOps.TriangleArea(m, tris[i]); cumulative[i] = acc; }

            int sampleCount = Mathf.Max(SamplesPerSeed * k, k);
            var sampleVertex = new List<int>(sampleCount);
            var sampleSet = new HashSet<int>();
            for (int s = 0; s < sampleCount; s++)
            {
                float r = (float)rng.NextDouble() * acc;
                int idx = Array.BinarySearch(cumulative, r);
                if (idx < 0) idx = ~idx;
                idx = Mathf.Min(idx, tris.Count - 1);
                int t = tris[idx];
                // Random barycentric point, snapped to the nearest corner.
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                int corner = u > v ? (u > 1f - u - v ? 1 : 0) : (v > 1f - u - v ? 2 : 0);
                int w = weld[m.Triangles[t * 3 + corner]];
                if (sampleSet.Add(w)) sampleVertex.Add(w);
            }
            // Make sure there are enough distinct candidates (tiny components).
            if (sampleVertex.Count < k)
                foreach (int t in tris)
                    for (int c = 0; c < 3 && sampleVertex.Count < k; c++)
                    {
                        int w = weld[m.Triangles[t * 3 + c]];
                        if (sampleSet.Add(w)) sampleVertex.Add(w);
                    }

            int n = sampleVertex.Count;
            var minDist = new float[n];
            for (int i = 0; i < n; i++) minDist[i] = float.MaxValue;
            var picked = new List<int>(k);
            int current = rng.Next(n);
            for (int p = 0; p < k && p < n; p++)
            {
                picked.Add(sampleVertex[current]);
                var cp = g.Positions[sampleVertex[current]];
                minDist[current] = -1f;
                int best = -1;
                float bestD = -1f;
                for (int i = 0; i < n; i++)
                {
                    if (minDist[i] < 0f) continue;
                    float d = (g.Positions[sampleVertex[i]] - cp).sqrMagnitude;
                    if (d < minDist[i]) minDist[i] = d;
                    if (minDist[i] > bestD) { bestD = minDist[i]; best = i; }
                }
                if (best < 0) break;
                current = best;
            }
            return picked;
        }
    }
}
