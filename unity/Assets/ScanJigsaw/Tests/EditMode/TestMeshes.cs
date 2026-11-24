using System.Collections.Generic;
using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Tests
{
    /// <summary>Small procedural meshes for the cutter and mesh-op tests.</summary>
    public static class TestMeshes
    {
        /// <summary>Indexed icosphere around <paramref name="offset"/>, one submesh.</summary>
        public static MeshData Icosphere(int subdivisions, float radius = 0.5f, Vector3 offset = default)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            var tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int idx)) return idx;
                    verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                    cache[key] = verts.Count - 1;
                    return verts.Count - 1;
                }
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }
            var m = new MeshData();
            foreach (var v in verts)
            {
                m.Positions.Add(v * radius + offset);
                m.Normals.Add(v);
                m.Uvs.Add(new Vector2(Mathf.Atan2(v.z, v.x) / (2 * Mathf.PI) + 0.5f, v.y * 0.5f + 0.5f));
            }
            m.Triangles.AddRange(tris);
            for (int i = 0; i < tris.Count / 3; i++) m.TriangleSubmesh.Add(0);
            m.SubmeshCount = 1;
            return m;
        }

        /// <summary>
        /// Icosphere with bumps (about 2 cm high, 10 cm apart) that curve more tightly than a
        /// piece is thick, like hair or folds on a real scan.
        /// </summary>
        public static MeshData BumpySphere(int subdivisions)
        {
            var m = Icosphere(subdivisions);
            for (int i = 0; i < m.Positions.Count; i++)
            {
                var n = m.Normals[i];
                float bump = 0.02f * Mathf.Sin(n.x * 30f) * Mathf.Sin(n.y * 30f) * Mathf.Sin(n.z * 30f);
                m.Positions[i] = n * (0.5f + bump);
            }
            m.Normals.Clear();
            MeshOps.RecalculateNormalsIfMissing(m);
            return m;
        }

        /// <summary>Top half (triangle centroid y ≥ 0) of an icosphere: an open surface with one hole.</summary>
        public static MeshData OpenHemisphere(int subdivisions)
        {
            return Filter(Icosphere(subdivisions), c => c.y >= 0f);
        }

        /// <summary>Icosphere whose triangles with centroid z &gt; 0 use submesh 0, the rest submesh 1.</summary>
        public static MeshData TwoMaterialIcosphere(int subdivisions)
        {
            var m = Icosphere(subdivisions);
            for (int t = 0; t < m.TriangleCount; t++)
                m.TriangleSubmesh[t] = Centroid(m, t).z > 0f ? 0 : 1;
            m.SubmeshCount = 2;
            return m;
        }

        /// <summary>Flat n×n grid of quads in the XZ plane, 1 m square, normal up.</summary>
        public static MeshData Grid(int n)
        {
            var m = new MeshData();
            for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
            {
                m.Positions.Add(new Vector3((float)x / n - 0.5f, 0f, (float)z / n - 0.5f));
                m.Normals.Add(Vector3.up);
                m.Uvs.Add(new Vector2((float)x / n, (float)z / n));
            }
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * (n + 1) + x;
                m.Triangles.AddRange(new[] { i, i + n + 1, i + 1, i + 1, i + n + 1, i + n + 2 });
                m.TriangleSubmesh.Add(0);
                m.TriangleSubmesh.Add(0);
            }
            m.SubmeshCount = 1;
            return m;
        }

        /// <summary>A big sphere plus a tiny far-away sphere holding about 0.5% of the total area.</summary>
        public static MeshData TwoIslands(out int bigTriangleCount)
        {
            var big = Icosphere(3);
            bigTriangleCount = big.TriangleCount;
            var tiny = Icosphere(1, 0.5f * Mathf.Sqrt(0.005f), new Vector3(3f, 0f, 0f));
            Append(big, tiny);
            return big;
        }

        /// <summary>Unit cube with 24 vertices (4 per face), as most tools export it.</summary>
        public static MeshData Cube24()
        {
            var m = new MeshData();
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var normal in normals)
            {
                var u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up);
                var v = Vector3.Cross(normal, u);
                int b = m.Positions.Count;
                m.Positions.Add((normal - u - v) * 0.5f); m.Positions.Add((normal + u - v) * 0.5f);
                m.Positions.Add((normal + u + v) * 0.5f); m.Positions.Add((normal - u + v) * 0.5f);
                for (int k = 0; k < 4; k++) { m.Normals.Add(normal); m.Uvs.Add(Vector2.zero); }
                m.Triangles.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                m.TriangleSubmesh.Add(0); m.TriangleSubmesh.Add(0);
            }
            m.SubmeshCount = 1;
            return m;
        }

        public static Vector3 Centroid(MeshData m, int tri)
        {
            return (m.Positions[m.Triangles[tri * 3]] + m.Positions[m.Triangles[tri * 3 + 1]] + m.Positions[m.Triangles[tri * 3 + 2]]) / 3f;
        }

        static MeshData Filter(MeshData m, System.Func<Vector3, bool> keep)
        {
            var r = new MeshData { SubmeshCount = m.SubmeshCount };
            var map = new Dictionary<int, int>();
            for (int t = 0; t < m.TriangleCount; t++)
            {
                if (!keep(Centroid(m, t))) continue;
                for (int k = 0; k < 3; k++)
                {
                    int src = m.Triangles[t * 3 + k];
                    if (!map.TryGetValue(src, out int dst))
                    {
                        dst = r.Positions.Count;
                        map[src] = dst;
                        r.Positions.Add(m.Positions[src]); r.Normals.Add(m.Normals[src]); r.Uvs.Add(m.Uvs[src]);
                    }
                    r.Triangles.Add(dst);
                }
                r.TriangleSubmesh.Add(m.TriangleSubmesh[t]);
            }
            return r;
        }

        static void Append(MeshData into, MeshData other)
        {
            int b = into.Positions.Count;
            into.Positions.AddRange(other.Positions); into.Normals.AddRange(other.Normals); into.Uvs.AddRange(other.Uvs);
            foreach (var i in other.Triangles) into.Triangles.Add(i + b);
            into.TriangleSubmesh.AddRange(other.TriangleSubmesh);
        }
    }
}
