using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Topology of a mesh over its welded vertices: positions, smooth normals, neighbours
    /// and connected components. UV seams don't split it.
    /// </summary>
    public sealed class MeshGraph
    {
        public readonly int VertexCount;
        public readonly Vector3[] Positions;
        public readonly Vector3[] Normals;
        public readonly int[][] Neighbors;
        public readonly int[] ComponentOf;
        public readonly int ComponentCount;
        public readonly float[] ComponentArea;

        public MeshGraph(MeshData m, int[] weld)
        {
            int n = 0;
            foreach (int w in weld) if (w + 1 > n) n = w + 1;
            VertexCount = n;
            Positions = new Vector3[n];
            Normals = new Vector3[n];
            var seen = new bool[n];
            for (int i = 0; i < weld.Length; i++)
                if (!seen[weld[i]]) { seen[weld[i]] = true; Positions[weld[i]] = m.Positions[i]; }

            var sets = new HashSet<int>[n];
            for (int i = 0; i < n; i++) sets[i] = new HashSet<int>();
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }

            for (int t = 0; t < m.TriangleCount; t++)
            {
                int a = weld[m.Triangles[t * 3]], b = weld[m.Triangles[t * 3 + 1]], c = weld[m.Triangles[t * 3 + 2]];
                var fn = Vector3.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]);
                Normals[a] += fn; Normals[b] += fn; Normals[c] += fn;
                if (a != b) { sets[a].Add(b); sets[b].Add(a); }
                if (b != c) { sets[b].Add(c); sets[c].Add(b); }
                if (c != a) { sets[c].Add(a); sets[a].Add(c); }
                parent[Find(b)] = Find(a);
                parent[Find(c)] = Find(a);
            }

            Neighbors = new int[n][];
            for (int i = 0; i < n; i++)
            {
                Neighbors[i] = new int[sets[i].Count];
                sets[i].CopyTo(Neighbors[i]);
                System.Array.Sort(Neighbors[i]); // deterministic order
                Normals[i] = Normals[i].sqrMagnitude > 0f ? Normals[i].normalized : Vector3.up;
            }

            ComponentOf = new int[n];
            var rootToComponent = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                int r = Find(i);
                if (!rootToComponent.TryGetValue(r, out int c)) rootToComponent[r] = c = rootToComponent.Count;
                ComponentOf[i] = c;
            }
            ComponentCount = rootToComponent.Count;
            ComponentArea = new float[ComponentCount];
            for (int t = 0; t < m.TriangleCount; t++)
                ComponentArea[ComponentOf[weld[m.Triangles[t * 3]]]] += MeshOps.TriangleArea(m, t);
        }
    }
}
