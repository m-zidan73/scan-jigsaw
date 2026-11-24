using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>Whole-mesh operations used by import and by the cutter.</summary>
    public static class MeshOps
    {
        /// <summary>
        /// Maps each vertex to a welded id: vertices closer than <paramref name="epsilon"/> share an id.
        /// UV seams stay separate vertices in the mesh but share topology through the id.
        /// </summary>
        public static int[] Weld(MeshData m, float epsilon)
        {
            var result = new int[m.Positions.Count];
            var cells = new Dictionary<(int, int, int), List<int>>();
            float inv = 1f / Mathf.Max(epsilon, 1e-12f);
            float eps2 = epsilon * epsilon;
            int next = 0;
            var reps = new List<Vector3>();
            for (int i = 0; i < m.Positions.Count; i++)
            {
                var p = m.Positions[i];
                int cx = Mathf.FloorToInt(p.x * inv), cy = Mathf.FloorToInt(p.y * inv), cz = Mathf.FloorToInt(p.z * inv);
                int found = -1;
                for (int dx = -1; dx <= 1 && found < 0; dx++)
                for (int dy = -1; dy <= 1 && found < 0; dy++)
                for (int dz = -1; dz <= 1 && found < 0; dz++)
                {
                    if (!cells.TryGetValue((cx + dx, cy + dy, cz + dz), out var list)) continue;
                    foreach (int id in list)
                        if ((reps[id] - p).sqrMagnitude <= eps2) { found = id; break; }
                }
                if (found < 0)
                {
                    found = next++;
                    reps.Add(p);
                    if (!cells.TryGetValue((cx, cy, cz), out var list)) cells[(cx, cy, cz)] = list = new List<int>();
                    list.Add(found);
                }
                result[i] = found;
            }
            return result;
        }

        public static float TriangleArea(MeshData m, int t)
        {
            var a = m.Positions[m.Triangles[t * 3]];
            var b = m.Positions[m.Triangles[t * 3 + 1]];
            var c = m.Positions[m.Triangles[t * 3 + 2]];
            return Vector3.Cross(b - a, c - a).magnitude * 0.5f;
        }

        public static float Area(MeshData m)
        {
            float sum = 0f;
            for (int t = 0; t < m.TriangleCount; t++) sum += TriangleArea(m, t);
            return sum;
        }

        public static Bounds Bounds(MeshData m)
        {
            if (m.Positions.Count == 0) return new Bounds();
            var b = new Bounds(m.Positions[0], Vector3.zero);
            foreach (var p in m.Positions) b.Encapsulate(p);
            return b;
        }

        /// <summary>Drops connected islands (by welded topology) whose area is below the given fraction of the total.</summary>
        public static MeshData RemoveSmallIslands(MeshData m, float minAreaFraction)
        {
            var weld = Weld(m, 1e-5f * Mathf.Max(Bounds(m).size.magnitude, 1e-6f));
            int ids = 0;
            foreach (int w in weld) ids = Mathf.Max(ids, w + 1);
            var parent = new int[ids];
            for (int i = 0; i < ids; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            for (int t = 0; t < m.TriangleCount; t++)
            {
                int a = Find(weld[m.Triangles[t * 3]]);
                parent[Find(weld[m.Triangles[t * 3 + 1]])] = a;
                parent[Find(weld[m.Triangles[t * 3 + 2]])] = a;
            }
            var islandArea = new Dictionary<int, float>();
            float total = 0f;
            for (int t = 0; t < m.TriangleCount; t++)
            {
                int root = Find(weld[m.Triangles[t * 3]]);
                float area = TriangleArea(m, t);
                islandArea.TryGetValue(root, out float s);
                islandArea[root] = s + area;
                total += area;
            }
            float min = total * minAreaFraction;
            return KeepTriangles(m, t => islandArea[Find(weld[m.Triangles[t * 3]])] >= min);
        }

        /// <summary>Splits every triangle into four at its edge midpoints; attributes are interpolated.</summary>
        public static MeshData Subdivide(MeshData m)
        {
            var r = new MeshData { SubmeshCount = m.SubmeshCount };
            int expected = m.Positions.Count + m.TriangleCount * 2;
            r.Positions.Capacity = expected; r.Normals.Capacity = expected;
            if (m.HasUvs) r.Uvs.Capacity = expected;
            r.Triangles.Capacity = m.Triangles.Count * 4; r.TriangleSubmesh.Capacity = m.TriangleCount * 4;
            for (int i = 0; i < m.Positions.Count; i++) r.CopyVertexFrom(m, i);
            var cache = new Dictionary<long, int>(m.TriangleCount * 2, EdgeIdComparer.Instance);
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (!cache.TryGetValue(key, out int v)) cache[key] = v = r.LerpVertexFrom(m, a, b, 0.5f);
                return v;
            }
            for (int t = 0; t < m.TriangleCount; t++)
            {
                int a = m.Triangles[t * 3], b = m.Triangles[t * 3 + 1], c = m.Triangles[t * 3 + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                r.Triangles.Add(a); r.Triangles.Add(ab); r.Triangles.Add(ca);
                r.Triangles.Add(b); r.Triangles.Add(bc); r.Triangles.Add(ab);
                r.Triangles.Add(c); r.Triangles.Add(ca); r.Triangles.Add(bc);
                r.Triangles.Add(ab); r.Triangles.Add(bc); r.Triangles.Add(ca);
                int s = m.TriangleSubmesh[t];
                for (int k = 0; k < 4; k++) r.TriangleSubmesh.Add(s);
            }
            return r;
        }

        /// <summary>Centres the mesh on X/Z, rests it on y = 0 and scales its largest extent to <paramref name="targetSize"/>.</summary>
        public static MeshData Normalize(MeshData m, float targetSize)
        {
            var r = m.Clone();
            var b = Bounds(m);
            float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float scale = largest > 0f ? targetSize / largest : 1f;
            var offset = new Vector3(b.center.x, b.min.y, b.center.z);
            for (int i = 0; i < r.Positions.Count; i++) r.Positions[i] = (r.Positions[i] - offset) * scale;
            return r;
        }

        /// <summary>Rotates 90° about the X (axis 0) or Z (axis 2) axis, then normalises again to the same size.</summary>
        public static MeshData Rotate90(MeshData m, int axis)
        {
            if (axis != 0 && axis != 2) throw new ArgumentOutOfRangeException(nameof(axis));
            var b = Bounds(m);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            var q = Quaternion.AngleAxis(90f, axis == 0 ? Vector3.right : Vector3.forward);
            var r = m.Clone();
            for (int i = 0; i < r.Positions.Count; i++) r.Positions[i] = q * r.Positions[i];
            for (int i = 0; i < r.Normals.Count; i++) r.Normals[i] = q * r.Normals[i];
            return Normalize(r, size);
        }

        /// <summary>Fills Normals with area-weighted smooth normals when they are missing or the wrong length.</summary>
        public static void RecalculateNormalsIfMissing(MeshData m)
        {
            if (m.Normals.Count == m.Positions.Count) return;
            var weld = Weld(m, 1e-6f * Mathf.Max(Bounds(m).size.magnitude, 1e-6f));
            int ids = 0;
            foreach (int w in weld) ids = Mathf.Max(ids, w + 1);
            var acc = new Vector3[ids];
            for (int t = 0; t < m.TriangleCount; t++)
            {
                int a = m.Triangles[t * 3], b = m.Triangles[t * 3 + 1], c = m.Triangles[t * 3 + 2];
                var n = Vector3.Cross(m.Positions[b] - m.Positions[a], m.Positions[c] - m.Positions[a]);
                acc[weld[a]] += n; acc[weld[b]] += n; acc[weld[c]] += n;
            }
            m.Normals = new List<Vector3>(m.Positions.Count);
            for (int i = 0; i < m.Positions.Count; i++)
            {
                var n = acc[weld[i]];
                m.Normals.Add(n.sqrMagnitude > 0f ? n.normalized : Vector3.up);
            }
        }

        /// <summary>Copies only the triangles that pass <paramref name="keep"/>, compacting the vertices.</summary>
        public static MeshData KeepTriangles(MeshData m, Func<int, bool> keep)
        {
            var r = new MeshData { SubmeshCount = m.SubmeshCount };
            var map = new int[m.Positions.Count];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            for (int t = 0; t < m.TriangleCount; t++)
            {
                if (!keep(t)) continue;
                for (int k = 0; k < 3; k++)
                {
                    int src = m.Triangles[t * 3 + k];
                    if (map[src] < 0) map[src] = r.CopyVertexFrom(m, src);
                    r.Triangles.Add(map[src]);
                }
                r.TriangleSubmesh.Add(m.TriangleSubmesh[t]);
            }
            return r;
        }
    }
}
