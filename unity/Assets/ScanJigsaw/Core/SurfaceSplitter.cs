using System.Collections.Generic;

namespace ScanJigsaw.Core
{
    /// <summary>One piece's surface, still in model space.</summary>
    public sealed class Patch
    {
        public int Label;
        public MeshData Mesh;
    }

    /// <summary>
    /// Cuts the mesh along the borders a <see cref="LabelField"/> defines. Triangles inside one
    /// piece are copied; triangles spanning two or three pieces are split at the cut points.
    /// </summary>
    public static class SurfaceSplitter
    {
        public static List<Patch> Split(MeshData m, int[] weld, LabelField field, int labelCount)
        {
            // All vertices, original and new, live in one shared mesh so border vertices are shared exactly.
            var all = new MeshData { SubmeshCount = m.SubmeshCount };
            for (int i = 0; i < m.Positions.Count; i++) all.CopyVertexFrom(m, i);

            var label = new int[m.Positions.Count];
            for (int i = 0; i < label.Length; i++) label[i] = field.FinalLabel(weld[i]);

            var tris = new List<int>[labelCount];
            var subs = new List<int>[labelCount];
            for (int l = 0; l < labelCount; l++) { tris[l] = new List<int>(); subs[l] = new List<int>(); }

            var cutCache = new Dictionary<long, int>();
            int CutVertex(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cutCache.TryGetValue(key, out int idx)) return idx;
                var (pos, t) = field.Cut(weld[a], weld[b]);
                idx = all.LerpVertexFrom(m, a, b, t);
                all.Positions[idx] = pos;
                cutCache[key] = idx;
                return idx;
            }

            void Emit(int l, int s, params int[] poly)
            {
                for (int k = 1; k + 1 < poly.Length; k++)
                {
                    tris[l].Add(poly[0]); tris[l].Add(poly[k]); tris[l].Add(poly[k + 1]);
                    subs[l].Add(s);
                }
            }

            for (int t = 0; t < m.TriangleCount; t++)
            {
                int a = m.Triangles[t * 3], b = m.Triangles[t * 3 + 1], c = m.Triangles[t * 3 + 2];
                int la = label[a], lb = label[b], lc = label[c];
                int s = m.TriangleSubmesh[t];

                if (la == lb && lb == lc)
                {
                    Emit(la, s, a, b, c);
                }
                else if (la != lb && lb != lc && lc != la)
                {
                    int pab = CutVertex(a, b), pbc = CutVertex(b, c), pca = CutVertex(c, a);
                    int q = all.CenterVertexFrom(m, a, b, c);
                    all.Positions[q] = (all.Positions[pab] + all.Positions[pbc] + all.Positions[pca]) / 3f;
                    Emit(la, s, a, pab, q, pca);
                    Emit(lb, s, b, pbc, q, pab);
                    Emit(lc, s, c, pca, q, pbc);
                }
                else
                {
                    // Rotate so x and y share a label and z is the odd one, keeping the winding.
                    int x, y, z;
                    if (la == lb) { x = a; y = b; z = c; }
                    else if (lb == lc) { x = b; y = c; z = a; }
                    else { x = c; y = a; z = b; }
                    int pyz = CutVertex(y, z), pzx = CutVertex(z, x);
                    Emit(label[x], s, x, y, pyz, pzx);
                    Emit(label[z], s, pyz, z, pzx);
                }
            }

            var patches = new List<Patch>(labelCount);
            for (int l = 0; l < labelCount; l++)
                patches.Add(new Patch { Label = l, Mesh = Extract(all, tris[l], subs[l]) });
            return patches;
        }

        static MeshData Extract(MeshData all, List<int> tris, List<int> subs)
        {
            var r = new MeshData { SubmeshCount = all.SubmeshCount };
            var map = new Dictionary<int, int>();
            foreach (int src in tris)
            {
                if (!map.TryGetValue(src, out int dst)) map[src] = dst = r.CopyVertexFrom(all, src);
                r.Triangles.Add(dst);
            }
            r.TriangleSubmesh.AddRange(subs);
            return r;
        }
    }
}
