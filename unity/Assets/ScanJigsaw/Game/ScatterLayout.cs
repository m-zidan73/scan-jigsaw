using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Spreads loose pieces on the table in rings around the stand, without overlaps.
    /// Positions are on the table plane (x, z) in the same order as the radii given.
    /// </summary>
    public static class ScatterLayout
    {
        const float Gap = 0.03f;
        const float RingGap = 0.05f;

        public static List<Vector2> Positions(IReadOnlyList<float> radii, float standRadius, int seed)
        {
            int n = radii.Count;
            var result = new List<Vector2>(new Vector2[n]);
            if (n == 0) return result;
            float maxR = 0f;
            foreach (var r in radii) maxR = Mathf.Max(maxR, r);

            // Shuffle the placement order so pieces from one part of the model don't cluster.
            var order = new List<int>(n);
            for (int i = 0; i < n; i++) order.Add(i);
            var rng = new System.Random(seed);
            for (int i = n - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            float startAngle = (float)rng.NextDouble() * Mathf.PI * 2f;

            float ring = standRadius + maxR + RingGap;
            float angle = 0f;
            float prevR = -1f;
            float firstR = 0f;
            foreach (int idx in order)
            {
                float r = radii[idx];
                if (prevR >= 0f)
                {
                    // Chord ≥ the two radii plus a gap; arcs are a little longer than chords, hence the margin.
                    float step = 2f * Mathf.Asin(Mathf.Min(1f, (prevR + r + Gap) / (2f * ring))) * 1.02f;
                    float closing = 2f * Mathf.Asin(Mathf.Min(1f, (r + firstR + Gap) / (2f * ring))) * 1.02f;
                    if (angle + step + closing > Mathf.PI * 2f)
                    {
                        ring += 2f * maxR + RingGap;
                        angle = 0f;
                        prevR = -1f;
                    }
                    else angle += step;
                }
                if (prevR < 0f) firstR = r;
                float a = startAngle + angle;
                result[idx] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring;
                prevR = r;
            }
            return result;
        }
    }
}
