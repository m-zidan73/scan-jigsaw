using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// The Edges button's rule: reveal only part of the scan's edge (about a third of the edge
    /// pieces, at least one), so the player gets a foothold but still solves most of the edge.
    /// The same pieces are chosen every time within one puzzle.
    /// </summary>
    public static class EdgeHelp
    {
        public const float Fraction = 0.35f;
        public const float ShowSeconds = 5f;

        public static List<int> Choose(List<int> edgeIds, int seed)
        {
            var pool = new List<int>(edgeIds);
            if (pool.Count == 0) return pool;
            int n = Mathf.Clamp(Mathf.RoundToInt(pool.Count * Fraction), 1, pool.Count);
            var rng = new System.Random(seed * 31 + 17);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var chosen = pool.GetRange(0, n);
            chosen.Sort();
            return chosen;
        }
    }
}
