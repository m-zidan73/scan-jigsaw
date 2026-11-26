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
        const float NudgeRadians = 0.03f;

        /// <param name="reserved">Circles (centre, radius) already taken, e.g. the starter row; pieces are kept clear of them.</param>
        public static List<Vector2> Positions(IReadOnlyList<float> radii, float standRadius, int seed,
            IReadOnlyList<(Vector2 centre, float radius)> reserved = null)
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

            bool Blocked(Vector2 p, float r)
            {
                if (reserved == null) return false;
                foreach (var (c, rr) in reserved)
                    if ((p - c).sqrMagnitude < (r + rr + Gap) * (r + rr + Gap)) return true;
                return false;
            }

            float ring = standRadius + maxR + RingGap;
            float ringBase = startAngle;
            float angle = 0f;
            float prevR = -1f;
            float firstR = 0f;
            float Closing(float r) => 2f * Mathf.Asin(Mathf.Min(1f, (r + firstR + Gap) / (2f * ring))) * 1.02f;
            void NewRing()
            {
                ring += 2f * maxR + RingGap;
                angle = 0f;
                prevR = -1f;
                ringBase = startAngle;
            }
            foreach (int idx in order)
            {
                float r = radii[idx];
                if (prevR >= 0f)
                {
                    // Chord ≥ the two radii plus a gap; arcs are a little longer than chords, hence the margin.
                    float step = 2f * Mathf.Asin(Mathf.Min(1f, (prevR + r + Gap) / (2f * ring))) * 1.02f;
                    if (angle + step + Closing(r) > Mathf.PI * 2f) NewRing();
                    else angle += step;
                }
                if (prevR < 0f) firstR = r;
                // Step past reserved spots: the first piece of a ring moves the whole ring's start,
                // later ones move along the ring (onto a new ring when it is full).
                for (int guard = 0; guard < 2000 && Blocked(At(ring, ringBase + angle), r); guard++)
                {
                    if (prevR < 0f) ringBase += NudgeRadians;
                    else if (angle + NudgeRadians + Closing(r) > Mathf.PI * 2f) { NewRing(); firstR = r; }
                    else angle += NudgeRadians;
                }
                result[idx] = At(ring, ringBase + angle);
                prevR = r;
            }
            return result;
        }

        /// <summary>
        /// Spots for the starter pieces: side by side on the first ring around the stand, centred
        /// on <paramref name="front"/> (the direction toward the camera, seen from above).
        /// </summary>
        public static List<Vector2> FrontRow(IReadOnlyList<float> radii, float standRadius, Vector2 front)
        {
            var result = new List<Vector2>(radii.Count);
            if (radii.Count == 0) return result;
            float maxR = 0f;
            foreach (var r in radii) maxR = Mathf.Max(maxR, r);
            float ring = standRadius + maxR + RingGap;
            var angles = new float[radii.Count];
            for (int i = 1; i < radii.Count; i++)
                angles[i] = angles[i - 1] + 2f * Mathf.Asin(Mathf.Min(1f, (radii[i - 1] + radii[i] + Gap) / (2f * ring))) * 1.02f;
            var dir = front.sqrMagnitude > 1e-8f ? front.normalized : Vector2.down;
            float centre = Mathf.Atan2(dir.y, dir.x) - angles[radii.Count - 1] * 0.5f;
            for (int i = 0; i < radii.Count; i++) result.Add(At(ring, centre + angles[i]));
            return result;
        }

        static Vector2 At(float ring, float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring;
    }
}
