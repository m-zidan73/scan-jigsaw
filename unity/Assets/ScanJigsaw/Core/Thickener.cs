using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Turns a surface patch into a piece. With thickness 0 (the default) the piece is the
    /// surface alone. With a thickness it becomes a solid: the scan surface on top, an inner copy pushed
    /// inward by the thickness, and a wall along every border (including scan holes). Wall
    /// normals blend toward the surface normal at the top, which reads as a softened edge, and
    /// the piece shrinks slightly toward its pivot so assembled pieces show a thin seam.
    /// The wall drops straight from the cut to the inner surface, so it can't fold over the
    /// fine triangles a cut produces.
    /// </summary>
    public static class Thickener
    {
        public static PieceMesh Build(Patch p, int id, int scanSubmeshCount, float thickness, float seam)
        {
            var src = p.Mesh;
            int card = scanSubmeshCount;

            // Topology by exact position (UV seams are duplicate vertices at the same place).
            var weldOf = new int[src.Positions.Count];
            var idOfPos = new Dictionary<Vector3, int>(src.Positions.Count, PositionComparer.Instance);
            var wpos = new List<Vector3>();
            for (int i = 0; i < src.Positions.Count; i++)
            {
                if (!idOfPos.TryGetValue(src.Positions[i], out int w))
                {
                    w = wpos.Count;
                    idOfPos[src.Positions[i]] = w;
                    wpos.Add(src.Positions[i]);
                }
                weldOf[i] = w;
            }
            int wc = wpos.Count;

            var smooth = new Vector3[wc];
            var edgeUse = new Dictionary<long, int>(src.Triangles.Count, EdgeIdComparer.Instance);
            var directed = new Dictionary<long, (int a, int b, int tri)>(src.Triangles.Count, EdgeIdComparer.Instance);
            for (int t = 0; t < src.TriangleCount; t++)
            {
                int a = weldOf[src.Triangles[t * 3]], b = weldOf[src.Triangles[t * 3 + 1]], c = weldOf[src.Triangles[t * 3 + 2]];
                var fn = Vector3.Cross(wpos[b] - wpos[a], wpos[c] - wpos[a]);
                smooth[a] += fn; smooth[b] += fn; smooth[c] += fn;
                CountEdge(a, b, t); CountEdge(b, c, t); CountEdge(c, a, t);
            }
            void CountEdge(int a, int b, int t)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                edgeUse.TryGetValue(key, out int n);
                edgeUse[key] = n + 1;
                directed[key] = (a, b, t);
            }
            for (int i = 0; i < wc; i++) smooth[i] = smooth[i].sqrMagnitude > 0f ? smooth[i].normalized : Vector3.up;

            var offsetDir = SmoothedOffsetDirections(smooth, edgeUse.Keys, wc);

            // Border edges, kept in the direction their triangle walks them.
            var border = new List<(int a, int b)>();
            var inward = new Vector3[wc];
            var isBorder = new bool[wc];
            foreach (var kv in edgeUse)
            {
                if (kv.Value != 1) continue;
                var (a, b, _) = directed[kv.Key];
                border.Add((a, b));
                isBorder[a] = isBorder[b] = true;
                // With the edge walked in its triangle's winding, cross(normal, edge) points into
                // the patch. This uses only orientation, so thin sliver triangles from the cut
                // can't flip it (a centroid test can).
                var n = (smooth[a] + smooth[b]).normalized;
                var d = Vector3.Cross(n, wpos[b] - wpos[a]);
                if (d.sqrMagnitude < 1e-20f) continue;
                d = d.normalized;
                inward[a] += d; inward[b] += d;
            }

            // Per border vertex: the outward direction in the surface, and where the wall ends.
            var outward = new Vector3[wc];
            var bottom = new Vector3[wc];
            for (int w = 0; w < wc; w++)
            {
                if (!isBorder[w]) continue;
                var n = smooth[w];
                var tan = Vector3.ProjectOnPlane(inward[w], n);
                outward[w] = tan.sqrMagnitude > 1e-12f ? -tan.normalized : Vector3.zero;
                bottom[w] = wpos[w] - offsetDir[w] * thickness;
            }

            var m = new MeshData { SubmeshCount = scanSubmeshCount + 1 };
            bool uvs = src.HasUvs, colors = src.HasColors;
            var white = new Color32(255, 255, 255, 255);
            int AddVertex(Vector3 pos, Vector3 normal, Vector2 uv, Color32 col)
            {
                m.Positions.Add(pos);
                m.Normals.Add(normal);
                if (uvs) m.Uvs.Add(uv);
                if (colors) m.Colors.Add(col);
                return m.Positions.Count - 1;
            }

            // Outer surface: the scan's own triangles.
            int outerBase = 0;
            for (int i = 0; i < src.Positions.Count; i++)
                AddVertex(wpos[weldOf[i]], src.Normals[i], uvs ? src.Uvs[i] : default, colors ? src.Colors[i] : white);
            for (int t = 0; t < src.TriangleCount; t++)
            {
                m.Triangles.Add(outerBase + src.Triangles[t * 3]);
                m.Triangles.Add(outerBase + src.Triangles[t * 3 + 1]);
                m.Triangles.Add(outerBase + src.Triangles[t * 3 + 2]);
                m.TriangleSubmesh.Add(src.TriangleSubmesh[t]);
            }

            // Surface-only pieces (thickness 0) stop here; the card submesh stays empty.
            if (thickness > 0f) AddInnerAndWalls();
            void AddInnerAndWalls()
            {
                // Inner surface: pushed inward, reversed winding, card material.
                int innerBase = m.Positions.Count;
                for (int i = 0; i < src.Positions.Count; i++)
                {
                    int w = weldOf[i];
                    AddVertex(wpos[w] - offsetDir[w] * thickness, -offsetDir[w], default, white);
                }
                for (int t = 0; t < src.TriangleCount; t++)
                {
                    m.Triangles.Add(innerBase + src.Triangles[t * 3]);
                    m.Triangles.Add(innerBase + src.Triangles[t * 3 + 2]);
                    m.Triangles.Add(innerBase + src.Triangles[t * 3 + 1]);
                    m.TriangleSubmesh.Add(card);
                }

                // One wall quad per border edge, walked opposite to the outer triangle so the solid stays closed.
                foreach (var (a, b) in border)
                {
                    var topA = (outward[a] + smooth[a]).normalized;
                    var topB = (outward[b] + smooth[b]).normalized;
                    int i0 = AddVertex(wpos[b], topB, default, white), i1 = AddVertex(wpos[a], topA, default, white);
                    int i2 = AddVertex(bottom[a], outward[a], default, white), i3 = AddVertex(bottom[b], outward[b], default, white);
                    m.Triangles.Add(i0); m.Triangles.Add(i1); m.Triangles.Add(i2);
                    m.Triangles.Add(i0); m.Triangles.Add(i2); m.Triangles.Add(i3);
                    m.TriangleSubmesh.Add(card);
                    m.TriangleSubmesh.Add(card);
                }
            }

            RepairNormals(m);

            var (centroidPos, _) = CentroidAndRadius(m, scanSubmeshCount);
            float radius = 0f;
            for (int i = 0; i < m.Positions.Count; i++)
            {
                m.Positions[i] -= centroidPos;
                radius = Mathf.Max(radius, m.Positions[i].magnitude);
            }
            // Shrink a little toward the pivot: neighbours then leave a thin seam between them.
            float shrink = radius > 0f ? Mathf.Clamp01(1f - seam / radius) : 1f;
            for (int i = 0; i < m.Positions.Count; i++) m.Positions[i] *= shrink;
            radius *= shrink;
            return new PieceMesh { Id = id, Mesh = m, Centroid = centroidPos, Radius = radius };
        }

        /// <summary>
        /// Directions to push the inner surface along: the surface normals, averaged with their
        /// neighbours many times over. Raw normals swing wildly over small detail (hair, folds),
        /// and pushing along them makes the inner surface cross itself; the smoothed field keeps
        /// the overall curve of the piece but ignores detail smaller than the piece.
        /// </summary>
        static Vector3[] SmoothedOffsetDirections(Vector3[] normals, IEnumerable<long> edges, int count)
        {
            var degree = new int[count];
            foreach (long e in edges) { degree[(int)(e >> 32)]++; degree[(int)(e & 0xFFFFFFFF)]++; }
            var start = new int[count + 1];
            for (int i = 0; i < count; i++) start[i + 1] = start[i] + degree[i];
            var adj = new int[start[count]];
            var fill = new int[count];
            foreach (long e in edges)
            {
                int a = (int)(e >> 32), b = (int)(e & 0xFFFFFFFF);
                adj[start[a] + fill[a]++] = b;
                adj[start[b] + fill[b]++] = a;
            }
            int iterations = Mathf.Clamp(Mathf.RoundToInt(0.5f * Mathf.Sqrt(count)), 4, MaxOffsetSmoothing);
            var cur = (Vector3[])normals.Clone();
            var next = new Vector3[count];
            for (int it = 0; it < iterations; it++)
            {
                for (int v = 0; v < count; v++)
                {
                    var sum = cur[v];
                    for (int k = start[v]; k < start[v + 1]; k++) sum += cur[adj[k]];
                    next[v] = sum;
                }
                for (int v = 0; v < count; v++) cur[v] = next[v].sqrMagnitude > 0f ? next[v].normalized : normals[v];
            }
            // Never push against the surface: keep the direction on the surface's inner side.
            for (int v = 0; v < count; v++)
                if (Vector3.Dot(cur[v], normals[v]) < 0.2f) cur[v] = Vector3.Lerp(cur[v], normals[v], 0.5f).normalized;
            return cur;
        }

        const int MaxOffsetSmoothing = 60;

        /// <summary>
        /// Replaces zero-length or non-finite normals (opposite normals averaged on a cut, a wall
        /// with no outward direction) with the summed face normal of the vertex's triangles.
        /// The shader normalises every normal, and a zero one turns into NaN pixels that bloom
        /// smears across the whole screen.
        /// </summary>
        static void RepairNormals(MeshData m)
        {
            Vector3[] faceSum = null;
            for (int i = 0; i < m.Normals.Count; i++)
            {
                if (IsUsable(m.Normals[i])) continue;
                if (faceSum == null)
                {
                    faceSum = new Vector3[m.Positions.Count];
                    for (int t = 0; t < m.TriangleCount; t++)
                    {
                        int a = m.Triangles[t * 3], b = m.Triangles[t * 3 + 1], c = m.Triangles[t * 3 + 2];
                        var fn = Vector3.Cross(m.Positions[b] - m.Positions[a], m.Positions[c] - m.Positions[a]);
                        faceSum[a] += fn; faceSum[b] += fn; faceSum[c] += fn;
                    }
                }
                var f = faceSum[i];
                m.Normals[i] = IsUsable(f) && f.magnitude > 1e-12f ? (f / f.magnitude) : Vector3.up;
            }
        }

        static bool IsUsable(Vector3 n) =>
            float.IsFinite(n.x) && float.IsFinite(n.y) && float.IsFinite(n.z) && n.sqrMagnitude > 1e-8f;

        /// <summary>
        /// Area-weighted centroid of the triangles in submeshes below <paramref name="scanSubmeshCount"/>
        /// (all triangles when it is 0 or less), and the largest vertex distance from it.
        /// </summary>
        public static (Vector3 centroid, float radius) CentroidAndRadius(MeshData m, int scanSubmeshCount)
        {
            var sum = Vector3.zero;
            float area = 0f;
            for (int t = 0; t < m.TriangleCount; t++)
            {
                if (scanSubmeshCount > 0 && m.TriangleSubmesh[t] >= scanSubmeshCount) continue;
                var a = m.Positions[m.Triangles[t * 3]];
                var b = m.Positions[m.Triangles[t * 3 + 1]];
                var c = m.Positions[m.Triangles[t * 3 + 2]];
                float ar = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                sum += (a + b + c) / 3f * ar;
                area += ar;
            }
            var centroid = area > 0f ? sum / area : Vector3.zero;
            float radius = 0f;
            foreach (var p in m.Positions) radius = Mathf.Max(radius, (p - centroid).magnitude);
            return (centroid, radius);
        }
    }
}
