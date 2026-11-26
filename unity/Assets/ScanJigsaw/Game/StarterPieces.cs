using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// The starting point: a few base pieces (slots at the very bottom of the model, touching
    /// the stand) that sit side by side, picked on the camera's side of the model. They are laid
    /// in a row at the front of the table and their slots are outlined on the stand.
    /// </summary>
    public static class StarterPieces
    {
        public const int Max = 5;

        /// <summary>A slot is a base slot when its lowest point is within this share of the model size of the bottom.</summary>
        public const float BaseBand = 0.03f;

        /// <param name="bottoms">Lowest slot point (y, model space) of each piece, by index.</param>
        /// <param name="centres">Slot centre of each piece seen from above (x, z).</param>
        /// <param name="toCamera">Direction from the stand toward the camera, seen from above.</param>
        /// <returns>Indexes of the starter pieces, the one nearest the camera first.</returns>
        public static List<int> Choose(IReadOnlyList<float> bottoms, IReadOnlyList<Vector2> centres, Vector2 toCamera, float modelSize, int max = Max)
        {
            var result = new List<int>();
            if (bottoms.Count == 0 || max <= 0) return result;
            float lowest = float.MaxValue;
            foreach (var b in bottoms) lowest = Mathf.Min(lowest, b);
            var candidates = new List<int>();
            for (int i = 0; i < bottoms.Count; i++)
                if (bottoms[i] <= lowest + BaseBand * modelSize) candidates.Add(i);

            var dir = toCamera.sqrMagnitude > 1e-8f ? toCamera.normalized : Vector2.down;
            int first = candidates[0];
            foreach (int i in candidates)
                if (Vector2.Dot(centres[i], dir) > Vector2.Dot(centres[first], dir)) first = i;

            // Its nearest base neighbours, so the starters fit together.
            candidates.Remove(first);
            candidates.Sort((a, b) => (centres[a] - centres[first]).sqrMagnitude.CompareTo((centres[b] - centres[first]).sqrMagnitude));
            result.Add(first);
            for (int i = 0; i < candidates.Count && result.Count < max; i++) result.Add(candidates[i]);
            return result;
        }
    }
}
