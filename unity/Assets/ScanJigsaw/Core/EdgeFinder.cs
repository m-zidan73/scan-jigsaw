using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Finds the "edge pieces" of a cut: pieces that lie on the scan's own open border (where
    /// the scan surface simply ends, like the cut-off bottom of a bust), as opposed to borders
    /// next to a neighbouring piece. Neighbours are separated only by a thin seam gap, so a
    /// boundary edge with no other piece's boundary within <see cref="GapFraction"/> of the
    /// model size is open scan border.
    /// </summary>
    public static class EdgeFinder
    {
        /// <summary>Widest seam gap between neighbours, as a share of the model size (the seams measure ~1-10 mm on a 1 m model).</summary>
        public const float GapFraction = 0.015f;

        /// <summary>Share (0..1) of each piece's boundary length that is open scan border, indexed like <c>cut.Pieces</c>.</summary>
        public static float[] OpenBorderShare(CutResult cut)
        {
            float size = Mathf.Max(cut.ModelSize, 1e-3f);
            float weld = size * 1e-5f, gap = size * GapFraction;

            // Boundary edges of every piece in model space (welded within the piece, so UV seams
            // don't count as borders), and a spatial hash of their sample points by piece.
            var edges = new List<List<(Vector3 a, Vector3 b)>>();
            var hash = new Dictionary<(int, int, int), List<(Vector3 p, int piece)>>();
            (int, int, int) Cell(Vector3 p) => (Mathf.FloorToInt(p.x / gap), Mathf.FloorToInt(p.y / gap), Mathf.FloorToInt(p.z / gap));
            void Add(Vector3 p, int piece)
            {
                var c = Cell(p);
                if (!hash.TryGetValue(c, out var list)) hash[c] = list = new List<(Vector3, int)>();
                list.Add((p, piece));
            }

            for (int pi = 0; pi < cut.Pieces.Count; pi++)
            {
                var piece = cut.Pieces[pi];
                var m = piece.Mesh;
                int card = m.SubmeshCount - 1;
                var world = new Vector3[m.Positions.Count];
                var keys = new (long, long, long)[world.Length];
                for (int i = 0; i < world.Length; i++)
                {
                    world[i] = piece.Centroid + m.Positions[i];
                    keys[i] = ((long)System.Math.Round(world[i].x / weld), (long)System.Math.Round(world[i].y / weld), (long)System.Math.Round(world[i].z / weld));
                }
                var uses = new Dictionary<((long, long, long), (long, long, long)), (int count, int a, int b)>();
                for (int t = 0; t < m.TriangleCount; t++)
                {
                    if (m.SubmeshCount > 1 && t < m.TriangleSubmesh.Count && m.TriangleSubmesh[t] == card) continue; // card walls aren't scan surface
                    for (int e = 0; e < 3; e++)
                    {
                        int a = m.Triangles[t * 3 + e], b = m.Triangles[t * 3 + (e + 1) % 3];
                        if (keys[a].Equals(keys[b])) continue;
                        var key = Less(keys[a], keys[b]) ? (keys[a], keys[b]) : (keys[b], keys[a]);
                        uses.TryGetValue(key, out var u);
                        uses[key] = (u.count + 1, a, b);
                    }
                }
                var boundary = new List<(Vector3, Vector3)>();
                foreach (var u in uses.Values)
                {
                    if (u.count != 1) continue;
                    var a = world[u.a];
                    var b = world[u.b];
                    boundary.Add((a, b));
                    Add(a, pi);
                    Add((a + b) * 0.5f, pi);
                }
                edges.Add(boundary);
            }

            bool OtherPieceNear(Vector3 p, int self)
            {
                var c = Cell(p);
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!hash.TryGetValue((c.Item1 + dx, c.Item2 + dy, c.Item3 + dz), out var list)) continue;
                    foreach (var (q, piece) in list)
                        if (piece != self && (q - p).sqrMagnitude <= gap * gap) return true;
                }
                return false;
            }

            var share = new float[cut.Pieces.Count];
            for (int i = 0; i < share.Length; i++)
            {
                float total = 0f, open = 0f;
                foreach (var (a, b) in edges[i])
                {
                    float length = (a - b).magnitude;
                    total += length;
                    if (!OtherPieceNear((a + b) * 0.5f, i)) open += length;
                }
                share[i] = total > 0f ? open / total : 0f;
            }
            return share;
        }

        /// <summary>Ids of the pieces with at least <paramref name="minShare"/> of their boundary on the scan's open border.</summary>
        public static List<int> EdgePieces(CutResult cut, float minShare = 0.15f)
        {
            var share = OpenBorderShare(cut);
            var ids = new List<int>();
            for (int i = 0; i < share.Length; i++)
                if (share[i] >= minShare) ids.Add(cut.Pieces[i].Id);
            return ids;
        }

        static bool Less((long, long, long) a, (long, long, long) b) =>
            a.Item1 != b.Item1 ? a.Item1 < b.Item1 : a.Item2 != b.Item2 ? a.Item2 < b.Item2 : a.Item3 < b.Item3;
    }
}
