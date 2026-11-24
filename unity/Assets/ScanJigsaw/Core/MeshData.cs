using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Core
{
    /// <summary>
    /// Plain mesh data the cutter works on. It holds no Unity objects, so it can be
    /// processed on a worker thread. Uvs and Colors may be empty; when present they
    /// have one entry per position.
    /// </summary>
    public sealed class MeshData
    {
        public List<Vector3> Positions = new();
        public List<Vector3> Normals = new();
        public List<Vector2> Uvs = new();
        public List<Color32> Colors = new();

        /// <summary>Three vertex indices per triangle.</summary>
        public List<int> Triangles = new();

        /// <summary>Which submesh (material) each triangle belongs to.</summary>
        public List<int> TriangleSubmesh = new();

        public int SubmeshCount = 1;

        public int TriangleCount => Triangles.Count / 3;

        public bool HasUvs => Uvs.Count == Positions.Count && Uvs.Count > 0;
        public bool HasColors => Colors.Count == Positions.Count && Colors.Count > 0;

        public MeshData Clone()
        {
            return new MeshData
            {
                Positions = new List<Vector3>(Positions),
                Normals = new List<Vector3>(Normals),
                Uvs = new List<Vector2>(Uvs),
                Colors = new List<Color32>(Colors),
                Triangles = new List<int>(Triangles),
                TriangleSubmesh = new List<int>(TriangleSubmesh),
                SubmeshCount = SubmeshCount,
            };
        }

        /// <summary>Appends one vertex copied from <paramref name="src"/> at index <paramref name="i"/>.</summary>
        public int CopyVertexFrom(MeshData src, int i)
        {
            Positions.Add(src.Positions[i]);
            Normals.Add(src.Normals.Count > i ? src.Normals[i] : Vector3.up);
            if (src.HasUvs) Uvs.Add(src.Uvs[i]);
            if (src.HasColors) Colors.Add(src.Colors[i]);
            return Positions.Count - 1;
        }

        /// <summary>Appends a vertex with the averaged attributes of three vertices of <paramref name="src"/>.</summary>
        public int CenterVertexFrom(MeshData src, int a, int b, int c)
        {
            const float third = 1f / 3f;
            Positions.Add((src.Positions[a] + src.Positions[b] + src.Positions[c]) * third);
            Normals.Add((src.Normals[a] + src.Normals[b] + src.Normals[c]).normalized);
            if (src.HasUvs) Uvs.Add((src.Uvs[a] + src.Uvs[b] + src.Uvs[c]) * third);
            if (src.HasColors)
            {
                Color ca = src.Colors[a], cb = src.Colors[b], cc = src.Colors[c];
                Colors.Add((Color32)((ca + cb + cc) * third));
            }
            return Positions.Count - 1;
        }

        /// <summary>Appends a vertex interpolated between two vertices of <paramref name="src"/>.</summary>
        public int LerpVertexFrom(MeshData src, int a, int b, float t)
        {
            Positions.Add(Vector3.LerpUnclamped(src.Positions[a], src.Positions[b], t));
            Normals.Add(Vector3.LerpUnclamped(src.Normals[a], src.Normals[b], t).normalized);
            if (src.HasUvs) Uvs.Add(Vector2.LerpUnclamped(src.Uvs[a], src.Uvs[b], t));
            if (src.HasColors) Colors.Add(Color32.LerpUnclamped(src.Colors[a], src.Colors[b], t));
            return Positions.Count - 1;
        }
    }
}
