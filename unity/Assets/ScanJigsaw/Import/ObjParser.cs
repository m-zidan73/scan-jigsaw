using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Import
{
    public sealed class ObjMaterial
    {
        public string Name;
        public Color Diffuse = Color.white;

        /// <summary>Absolute path of the diffuse texture, or null when none is set or the file is missing.</summary>
        public string DiffuseTexturePath;
    }

    public sealed class ObjResult
    {
        public MeshData Mesh;
        public List<ObjMaterial> Materials;
    }

    /// <summary>
    /// Parses Wavefront OBJ text (v, vt, vn, f, usemtl, mtllib) into <see cref="MeshData"/>.
    /// Polygons are fan-triangulated. One output vertex per unique (v, vt, vn) triple.
    /// </summary>
    public static class ObjParser
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static ObjResult Parse(string objText, string baseDirectory, Func<string, string> readFile)
        {
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            var nrm = new List<Vector3>();
            var mesh = new MeshData();
            var materials = new List<ObjMaterial>();
            var materialIndex = new Dictionary<string, int>();
            var library = new Dictionary<string, ObjMaterial>();
            var vertexMap = new Dictionary<(int, int, int), int>();
            bool anyUv = false, anyNormal = false;
            int current = -1;

            int MaterialFor(string name)
            {
                if (materialIndex.TryGetValue(name, out int i)) return i;
                var mat = library.TryGetValue(name, out var found) ? found : new ObjMaterial { Name = name };
                materials.Add(mat);
                materialIndex[name] = materials.Count - 1;
                return materials.Count - 1;
            }

            using var reader = new StringReader(objText);
            string line;
            var face = new List<int>(8);
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "v":
                        pos.Add(new Vector3(F(parts[1]), F(parts[2]), F(parts[3])));
                        break;
                    case "vt":
                        uv.Add(new Vector2(F(parts[1]), parts.Length > 2 ? F(parts[2]) : 0f));
                        break;
                    case "vn":
                        nrm.Add(new Vector3(F(parts[1]), F(parts[2]), F(parts[3])));
                        break;
                    case "mtllib":
                        var mtlName = line.Substring(line.IndexOf(' ') + 1).Trim();
                        ParseMtl(readFile(Path.Combine(baseDirectory, mtlName)), baseDirectory, library);
                        break;
                    case "usemtl":
                        current = MaterialFor(parts.Length > 1 ? parts[1] : "default");
                        break;
                    case "f":
                        if (current < 0) current = MaterialFor("default");
                        face.Clear();
                        for (int k = 1; k < parts.Length; k++)
                        {
                            var idx = parts[k].Split('/');
                            int vi = Resolve(idx[0], pos.Count);
                            int ti = idx.Length > 1 && idx[1].Length > 0 ? Resolve(idx[1], uv.Count) : -1;
                            int ni = idx.Length > 2 && idx[2].Length > 0 ? Resolve(idx[2], nrm.Count) : -1;
                            // Exporters sometimes reference uvs or normals they never wrote; ignore those.
                            if (ti >= uv.Count) ti = -1;
                            if (ni >= nrm.Count) ni = -1;
                            anyUv |= ti >= 0;
                            anyNormal |= ni >= 0;
                            if (!vertexMap.TryGetValue((vi, ti, ni), out int outIndex))
                            {
                                outIndex = mesh.Positions.Count;
                                vertexMap[(vi, ti, ni)] = outIndex;
                                mesh.Positions.Add(pos[vi]);
                                mesh.Uvs.Add(ti >= 0 ? uv[ti] : Vector2.zero);
                                mesh.Normals.Add(ni >= 0 ? nrm[ni] : Vector3.zero);
                            }
                            face.Add(outIndex);
                        }
                        for (int k = 1; k + 1 < face.Count; k++)
                        {
                            mesh.Triangles.Add(face[0]);
                            mesh.Triangles.Add(face[k]);
                            mesh.Triangles.Add(face[k + 1]);
                            mesh.TriangleSubmesh.Add(current);
                        }
                        break;
                }
            }

            if (!anyUv) mesh.Uvs.Clear();
            if (!anyNormal) mesh.Normals.Clear();
            MeshOps.RecalculateNormalsIfMissing(mesh);
            if (materials.Count == 0) materials.Add(new ObjMaterial { Name = "default" });
            mesh.SubmeshCount = materials.Count;
            return new ObjResult { Mesh = mesh, Materials = materials };
        }

        static void ParseMtl(string text, string baseDirectory, Dictionary<string, ObjMaterial> library)
        {
            if (string.IsNullOrEmpty(text)) return;
            ObjMaterial mat = null;
            using var reader = new StringReader(text);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "newmtl":
                        mat = new ObjMaterial { Name = parts.Length > 1 ? parts[1] : "default" };
                        library[mat.Name] = mat;
                        break;
                    case "Kd" when mat != null && parts.Length >= 4:
                        mat.Diffuse = new Color(F(parts[1]), F(parts[2]), F(parts[3]));
                        break;
                    case "map_Kd" when mat != null:
                        // The file name is the last token; options like -s 1 1 1 may come before it.
                        var file = parts[parts.Length - 1];
                        var full = Path.GetFullPath(Path.Combine(baseDirectory, file));
                        mat.DiffuseTexturePath = File.Exists(full) ? full : null;
                        break;
                }
            }
        }

        static int Resolve(string token, int count)
        {
            int i = int.Parse(token, Inv);
            return i < 0 ? count + i : i - 1;
        }

        static float F(string s) => float.Parse(s, NumberStyles.Float, Inv);
    }
}
