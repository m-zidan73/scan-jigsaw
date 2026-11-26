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

        /// <summary>Half the width of the arc Tidy fills in front of the stand (degrees either side of the camera direction).</summary>
        public const float FrontHalfAngle = 70f;

        /// <summary>Tidy never uses more rings than this in front; beyond it the pieces need the whole table.</summary>
        public const int MaxFrontRings = 3;

        /// <summary>
        /// Tidy's layout: the pieces in rows on the camera's side of the stand, within
        /// <see cref="FrontHalfAngle"/> of <paramref name="front"/>, filling the ring nearest the
        /// stand first. Each row is centred on the camera direction with the earliest pieces in
        /// the middle, so the first piece sits straight ahead. Null when they don't fit in
        /// <see cref="MaxFrontRings"/> rows.
        /// </summary>
        public static List<Vector2> FrontArc(IReadOnlyList<float> radii, float standRadius, Vector2 front)
        {
            var result = new List<Vector2>(new Vector2[radii.Count]);
            if (radii.Count == 0) return result;
            float maxR = 0f;
            foreach (var r in radii) maxR = Mathf.Max(maxR, r);
            var dir = front.sqrMagnitude > 1e-8f ? front.normalized : Vector2.down;
            float centre = Mathf.Atan2(dir.y, dir.x);
            float maxArc = 2f * FrontHalfAngle * Mathf.Deg2Rad;
            float ring = standRadius + maxR + RingGap;
            int next = 0;
            for (int row = 0; row < MaxFrontRings && next < radii.Count; row++, ring += 2f * maxR + RingGap)
            {
                // As many pieces as fit in the arc, counted at the largest size so any seating order fits.
                float widest = Step(maxR, maxR, ring), edges = 2f * Mathf.Asin(Mathf.Min(1f, maxR / ring));
                int fit = Mathf.Max(1, 1 + Mathf.FloorToInt((maxArc - edges) / widest));
                var members = new List<int>();
                for (int i = next; i < radii.Count && members.Count < fit; i++) members.Add(i);
                next += members.Count;
                // Earliest in the middle: ..., 3, 1, 0, 2, 4, ...
                var seats = new List<int>();
                for (int k = members.Count % 2 == 0 ? members.Count - 1 : members.Count - 2; k >= 1; k -= 2) seats.Add(members[k]);
                for (int k = 0; k < members.Count; k += 2) seats.Add(members[k]);
                var angles = new float[seats.Count];
                for (int k = 1; k < seats.Count; k++) angles[k] = angles[k - 1] + Step(radii[seats[k - 1]], radii[seats[k]], ring);
                int middle = seats.IndexOf(members[0]);
                for (int k = 0; k < seats.Count; k++) result[seats[k]] = At(ring, centre + angles[k] - angles[middle]);
            }
            return next < radii.Count ? null : result;
        }

        static float Step(float a, float b, float ring) => 2f * Mathf.Asin(Mathf.Min(1f, (a + b + Gap) / (2f * ring))) * 1.02f;

        static Vector2 At(float ring, float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring;
    }
}
