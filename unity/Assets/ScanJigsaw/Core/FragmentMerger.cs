using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// A piece has to be one connected chunk. Any part of a patch that is cut off from its
    /// main part (by a knob, or by noise) moves to the neighbour sharing the longest border.
    /// </summary>
    public static class FragmentMerger
    {
        /// <summary>
        /// Moves every detached part of a patch to its best neighbour. Parts smaller than
        /// <paramref name="minFragmentFraction"/> of the main part are expected; larger detached
        /// parts move too, because a physical piece can't be in two places.
        /// </summary>
        public static List<Patch> Merge(List<Patch> patches, float minFragmentFraction)
        {
            // Border edge -> patches that have it.
            var edgeOwners = new Dictionary<(Vector3, Vector3), List<int>>();
            for (int p = 0; p < patches.Count; p++)
                foreach (var e in BoundaryEdges(patches[p].Mesh, null))
                {
                    if (!edgeOwners.TryGetValue(e, out var list)) edgeOwners[e] = list = new List<int>(2);
                    list.Add(p);
                }

            var keep = new List<List<int>>();         // per patch: triangles it keeps
            var incoming = new List<List<(int from, List<int> tris)>>();
            for (int p = 0; p < patches.Count; p++) incoming.Add(new List<(int, List<int>)>());

            for (int p = 0; p < patches.Count; p++)
            {
                var mesh = patches[p].Mesh;
                var comps = Components(mesh);
                if (comps.Count <= 1) { keep.Add(comps.Count == 1 ? comps[0] : new List<int>()); continue; }
                int main = 0;
                float mainArea = -1f;
                var areas = new float[comps.Count];
                for (int c = 0; c < comps.Count; c++)
                {
                    foreach (int t in comps[c]) areas[c] += MeshOps.TriangleArea(mesh, t);
                    if (areas[c] > mainArea) { mainArea = areas[c]; main = c; }
                }
                var kept = new List<int>(comps[main]);
                for (int c = 0; c < comps.Count; c++)
                {
                    if (c == main) continue;
                    int target = BestNeighbour(mesh, comps[c], p, edgeOwners);
                    if (target < 0) kept.AddRange(comps[c]);
                    else incoming[target].Add((p, comps[c]));
                }
                keep.Add(kept);
            }

            var result = new List<Patch>(patches.Count);
            for (int p = 0; p < patches.Count; p++)
            {
                var src = patches[p].Mesh;
                var r = new MeshData { SubmeshCount = src.SubmeshCount };
                Append(r, src, keep[p]);
                foreach (var (from, tris) in incoming[p]) Append(r, patches[from].Mesh, tris);
                result.Add(new Patch { Label = patches[p].Label, Mesh = r });
            }
            return result;
        }

        /// <summary>Connected parts of a mesh, as lists of triangle indices. Vertices at identical positions connect.</summary>
        public static List<List<int>> Components(MeshData m)
        {
            int n = m.TriangleCount;
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            var firstTriAt = new Dictionary<Vector3, int>();
            for (int t = 0; t < n; t++)
                for (int k = 0; k < 3; k++)
                {
                    var p = m.Positions[m.Triangles[t * 3 + k]];
                    if (firstTriAt.TryGetValue(p, out int other)) parent[Find(t)] = Find(other);
                    else firstTriAt[p] = t;
                }
            var byRoot = new Dictionary<int, List<int>>();
            var result = new List<List<int>>();
            for (int t = 0; t < n; t++)
            {
                int r = Find(t);
                if (!byRoot.TryGetValue(r, out var list)) { byRoot[r] = list = new List<int>(); result.Add(list); }
                list.Add(t);
            }
            return result;
        }

        static int BestNeighbour(MeshData m, List<int> tris, int self, Dictionary<(Vector3, Vector3), List<int>> edgeOwners)
        {
            var shared = new Dictionary<int, float>();
            foreach (var e in BoundaryEdges(m, tris))
            {
                if (!edgeOwners.TryGetValue(e, out var owners)) continue;
                foreach (int o in owners)
                {
                    if (o == self) continue;
                    shared.TryGetValue(o, out float len);
                    shared[o] = len + (e.Item1 - e.Item2).magnitude;
                }
            }
            int best = -1;
            float bestLen = 0f;
            foreach (var kv in shared)
                if (kv.Value > bestLen || (kv.Value == bestLen && kv.Key < best)) { bestLen = kv.Value; best = kv.Key; }
            return best;
        }

        /// <summary>Edges used by one triangle only (within <paramref name="subset"/>, or the whole mesh when null).</summary>
        public static List<(Vector3, Vector3)> BoundaryEdges(MeshData m, List<int> subset)
        {
            var count = new Dictionary<(Vector3, Vector3), int>();
            void Visit(int t)
            {
                for (int k = 0; k < 3; k++)
                {
                    var key = EdgeKey(m.Positions[m.Triangles[t * 3 + k]], m.Positions[m.Triangles[t * 3 + (k + 1) % 3]]);
                    count.TryGetValue(key, out int c);
                    count[key] = c + 1;
                }
            }
            if (subset == null) for (int t = 0; t < m.TriangleCount; t++) Visit(t);
            else foreach (int t in subset) Visit(t);
            var result = new List<(Vector3, Vector3)>();
            foreach (var kv in count) if (kv.Value == 1) result.Add(kv.Key);
            return result;
        }

        public static (Vector3, Vector3) EdgeKey(Vector3 a, Vector3 b)
        {
            bool less = a.x < b.x || (a.x == b.x && (a.y < b.y || (a.y == b.y && a.z < b.z)));
            return less ? (a, b) : (b, a);
        }

        static void Append(MeshData into, MeshData src, List<int> tris)
        {
            var map = new Dictionary<int, int>();
            foreach (int t in tris)
            {
                for (int k = 0; k < 3; k++)
                {
                    int v = src.Triangles[t * 3 + k];
                    if (!map.TryGetValue(v, out int d)) map[v] = d = into.CopyVertexFrom(src, v);
                    into.Triangles.Add(d);
                }
                into.TriangleSubmesh.Add(src.TriangleSubmesh[t]);
            }
        }
    }
}
