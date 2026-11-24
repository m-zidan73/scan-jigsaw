using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScanJigsaw.Core
{
    /// <summary>Converts <see cref="MeshData"/> to a Unity <see cref="Mesh"/>. Main thread only.</summary>
    public static class MeshDataUnity
    {
        public static Mesh ToMesh(this MeshData d, string name = "piece")
        {
            var mesh = new Mesh { name = name };
            if (d.Positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(d.Positions);
            if (d.Normals.Count == d.Positions.Count) mesh.SetNormals(d.Normals);
            if (d.HasUvs) mesh.SetUVs(0, d.Uvs);
            if (d.HasColors) mesh.SetColors(d.Colors);
            var perSub = new List<int>[d.SubmeshCount];
            for (int s = 0; s < d.SubmeshCount; s++) perSub[s] = new List<int>();
            for (int t = 0; t < d.TriangleCount; t++)
            {
                var list = perSub[Mathf.Clamp(d.TriangleSubmesh[t], 0, d.SubmeshCount - 1)];
                list.Add(d.Triangles[t * 3]);
                list.Add(d.Triangles[t * 3 + 1]);
                list.Add(d.Triangles[t * 3 + 2]);
            }
            mesh.subMeshCount = d.SubmeshCount;
            for (int s = 0; s < d.SubmeshCount; s++) mesh.SetTriangles(perSub[s], s, false);
            mesh.RecalculateBounds();
            if (d.Normals.Count != d.Positions.Count) mesh.RecalculateNormals();
            return mesh;
        }
    }
}
