using System.Collections.Generic;
using UnityEngine;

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
    /// The cut points are then smoothed along the border, each one sliding only along its own
    /// edge, which removes triangle-scale zigzag while both neighbours keep sharing every
    /// border vertex exactly.
    /// </summary>
    public static class SurfaceSplitter
    {
        public const int SmoothingIterations = 4;
        const float MinT = 0.02f, MaxT = 0.98f;

        /// <summary>A cut on one welded edge; several mesh vertices may sit on it (UV seams).</summary>
        sealed class Cut
        {
            public int Lo, Hi;           // welded ids, Lo < Hi
            public float T;              // parameter from Lo to Hi
            public readonly List<(int vertex, int a, int b)> Vertices = new(2);
            public readonly List<Cut> Neighbors = new(2);
            public readonly List<int> Centers = new(1);
        }

        public static List<Patch> Split(MeshData m, int[] weld, LabelField field, int labelCount, int smoothingIterations = SmoothingIterations)
        {
            // All vertices, original and new, live in one shared mesh so border vertices are shared exactly.
            var all = new MeshData { SubmeshCount = m.SubmeshCount };
            for (int i = 0; i < m.Positions.Count; i++) all.CopyVertexFrom(m, i);

            var label = new int[m.Positions.Count];
            for (int i = 0; i < label.Length; i++) label[i] = field.FinalLabel(weld[i]);

            var tris = new List<int>[labelCount];
            var subs = new List<int>[labelCount];
            for (int l = 0; l < labelCount; l++) { tris[l] = new List<int>(); subs[l] = new List<int>(); }

            var cuts = new Dictionary<long, Cut>(EdgeIdComparer.Instance);
            var meshCutVertex = new Dictionary<long, int>(EdgeIdComparer.Instance);
            var centers = new List<(int vertex, Cut c0, Cut c1, Cut c2)>();

            Cut CutOf(int a, int b)
            {
                int wa = weld[a], wb = weld[b];
                int lo = wa < wb ? wa : wb, hi = wa < wb ? wb : wa;
                long key = ((long)lo << 32) | (uint)hi;
                if (!cuts.TryGetValue(key, out var c))
                {
                    var (_, tFromLo) = field.Cut(lo, hi);
                    cuts[key] = c = new Cut { Lo = lo, Hi = hi, T = tFromLo };
                }
                return c;
            }

            int CutVertex(int a, int b, out Cut cut)
            {
                cut = CutOf(a, b);
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (meshCutVertex.TryGetValue(key, out int idx)) return idx;
                idx = all.LerpVertexFrom(m, a, b, 0.5f); // attributes and position are set after smoothing
                cut.Vertices.Add((idx, a, b));
                meshCutVertex[key] = idx;
                return idx;
            }

            void Link(Cut x, Cut y)
            {
                if (x == y) return;
                if (!x.Neighbors.Contains(y)) x.Neighbors.Add(y);
                if (!y.Neighbors.Contains(x)) y.Neighbors.Add(x);
            }

            void Emit(int l, int s, int p0, int p1, int p2, int p3 = -1)
            {
                tris[l].Add(p0); tris[l].Add(p1); tris[l].Add(p2);
                subs[l].Add(s);
                if (p3 < 0) return;
                tris[l].Add(p0); tris[l].Add(p2); tris[l].Add(p3);
                subs[l].Add(s);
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
                    int pab = CutVertex(a, b, out var cab), pbc = CutVertex(b, c, out var cbc), pca = CutVertex(c, a, out var cca);
                    int q = all.CenterVertexFrom(m, a, b, c);
                    centers.Add((q, cab, cbc, cca));
                    cab.Centers.Add(q); cbc.Centers.Add(q); cca.Centers.Add(q);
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
                    int pyz = CutVertex(y, z, out var cyz), pzx = CutVertex(z, x, out var czx);
                    Link(cyz, czx);
                    Emit(label[x], s, x, y, pyz, pzx);
                    Emit(label[z], s, pyz, z, pzx);
                }
            }

            Smooth(cuts.Values, field, all, centers, smoothingIterations);
            var cutList = new List<Cut>(cuts.Values);
            foreach (var cut in cutList)
            {
                var pos = Vector3.LerpUnclamped(field.Position(cut.Lo), field.Position(cut.Hi), cut.T);
                foreach (var (v, a, b) in cut.Vertices)
                {
                    float tFromA = weld[a] == cut.Lo ? cut.T : 1f - cut.T;
                    SetLerp(all, v, m, a, b, tFromA);
                    all.Positions[v] = pos;
                }
            }
            foreach (var (q, c0, c1, c2) in centers)
                all.Positions[q] = (CutPosition(c0, field) + CutPosition(c1, field) + CutPosition(c2, field)) / 3f;

            var patches = new List<Patch>(labelCount);
            for (int l = 0; l < labelCount; l++)
                patches.Add(new Patch { Label = l, Mesh = Extract(all, tris[l], subs[l]) });
            return patches;
        }

        static Vector3 CutPosition(Cut c, LabelField f) => Vector3.LerpUnclamped(f.Position(c.Lo), f.Position(c.Hi), c.T);

        /// <summary>Jacobi smoothing: each cut moves toward its border neighbours, projected back onto its edge.</summary>
        static void Smooth(IEnumerable<Cut> cutsEnum, LabelField f, MeshData all, List<(int vertex, Cut c0, Cut c1, Cut c2)> centers, int iterations)
        {
            var cuts = new List<Cut>(cutsEnum);
            var next = new float[cuts.Count];
            var centerPos = new Dictionary<int, Vector3>();
            for (int it = 0; it < iterations; it++)
            {
                centerPos.Clear();
                foreach (var (q, c0, c1, c2) in centers)
                    centerPos[q] = (CutPosition(c0, f) + CutPosition(c1, f) + CutPosition(c2, f)) / 3f;
                for (int i = 0; i < cuts.Count; i++)
                {
                    var c = cuts[i];
                    int n = c.Neighbors.Count + c.Centers.Count;
                    next[i] = c.T;
                    // Border ends (one neighbour) stay put so open borders keep their length.
                    if (n < 2) continue;
                    var target = Vector3.zero;
                    foreach (var nb in c.Neighbors) target += CutPosition(nb, f);
                    foreach (var q in c.Centers) target += centerPos[q];
                    target /= n;
                    var a = f.Position(c.Lo);
                    var d = f.Position(c.Hi) - a;
                    float len2 = d.sqrMagnitude;
                    if (len2 <= 0f) continue;
                    next[i] = Mathf.Clamp(Vector3.Dot(target - a, d) / len2, MinT, MaxT);
                }
                for (int i = 0; i < cuts.Count; i++) cuts[i].T = next[i];
            }
        }

        static void SetLerp(MeshData dst, int i, MeshData src, int a, int b, float t)
        {
            dst.Normals[i] = Vector3.LerpUnclamped(src.Normals[a], src.Normals[b], t).normalized;
            if (src.HasUvs) dst.Uvs[i] = Vector2.LerpUnclamped(src.Uvs[a], src.Uvs[b], t);
            if (src.HasColors) dst.Colors[i] = Color32.LerpUnclamped(src.Colors[a], src.Colors[b], t);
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
