using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using ScanJigsaw.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ScanJigsaw.Import
{
    /// <summary>
    /// Loads GLB/glTF with glTFast, then bakes every mesh's world transform into one
    /// <see cref="MeshData"/>, with one submesh per source material.
    /// </summary>
    public static class GltfScanLoader
    {
        static readonly string[] TextureProps = { "baseColorTexture", "_BaseMap", "_MainTex", "baseColorTexture_texture" };
        static readonly string[] ColorProps = { "baseColorFactor", "_BaseColor", "_Color" };

        public static async Task<ScanModel> LoadAsync(string path, Shader shader)
        {
            if (!File.Exists(path)) throw new ScanLoadException($"Can't find \"{path}\".");
            // The import owns the textures we hand on; ScanModel.Release disposes it.
            // The default defer agent spawns a DontDestroyOnLoad object, which fails outside Play mode.
            var import = new GltfImport(deferAgent: new UninterruptedDeferAgent());
            bool ok = await import.Load(new Uri(Path.GetFullPath(path)));
            if (!ok) throw new ScanLoadException($"\"{Path.GetFileName(path)}\" couldn't be read as glTF.");

            var root = new GameObject("gltf-temp") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (!await import.InstantiateMainSceneAsync(root.transform))
                    throw new ScanLoadException($"\"{Path.GetFileName(path)}\" has no scene to load.");
                var model = Bake(root, shader);
                model.Source = import;
                return model;
            }
            finally
            {
                if (Application.isPlaying) Object.Destroy(root); else Object.DestroyImmediate(root);
            }
        }

        static ScanModel Bake(GameObject root, Shader shader)
        {
            var mesh = new MeshData();
            var materials = new List<Material>();
            var materialIndex = new Dictionary<Material, int>();
            bool anyColors = false;

            var parts = new List<(Mesh mesh, Material[] mats, Matrix4x4 matrix)>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh != null && mr != null) parts.Add((mf.sharedMesh, mr.sharedMaterials, mf.transform.localToWorldMatrix));
            }
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) parts.Add((smr.sharedMesh, smr.sharedMaterials, smr.transform.localToWorldMatrix));
            foreach (var p in parts) anyColors |= p.mesh.colors32.Length > 0;

            foreach (var (src, mats, matrix) in parts)
            {
                if (!src.isReadable) throw new ScanLoadException("A mesh in this scan isn't readable.");
                var verts = src.vertices;
                var normals = src.normals;
                var uvs = src.uv;
                var colors = src.colors32;
                int baseIndex = mesh.Positions.Count;
                var normalMatrix = matrix.inverse.transpose;
                for (int i = 0; i < verts.Length; i++)
                {
                    mesh.Positions.Add(matrix.MultiplyPoint3x4(verts[i]));
                    mesh.Normals.Add(normals.Length == verts.Length ? normalMatrix.MultiplyVector(normals[i]).normalized : Vector3.zero);
                    mesh.Uvs.Add(uvs.Length == verts.Length ? uvs[i] : Vector2.zero);
                    if (anyColors) mesh.Colors.Add(colors.Length == verts.Length ? colors[i] : new Color32(255, 255, 255, 255));
                }
                bool flip = matrix.determinant < 0f;
                for (int s = 0; s < src.subMeshCount; s++)
                {
                    var mat = s < mats.Length ? mats[s] : null;
                    int matIdx;
                    if (mat == null || !materialIndex.TryGetValue(mat, out matIdx))
                    {
                        matIdx = materials.Count;
                        materials.Add(mat);
                        if (mat != null) materialIndex[mat] = matIdx;
                    }
                    var tris = src.GetTriangles(s);
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        mesh.Triangles.Add(baseIndex + tris[t]);
                        mesh.Triangles.Add(baseIndex + (flip ? tris[t + 2] : tris[t + 1]));
                        mesh.Triangles.Add(baseIndex + (flip ? tris[t + 1] : tris[t + 2]));
                        mesh.TriangleSubmesh.Add(matIdx);
                    }
                }
            }

            if (mesh.Normals.Exists(n => n == Vector3.zero)) mesh.Normals.Clear();
            mesh.SubmeshCount = Mathf.Max(1, materials.Count);
            var outMats = new Material[mesh.SubmeshCount];
            for (int i = 0; i < outMats.Length; i++)
            {
                var src = i < materials.Count ? materials[i] : null;
                outMats[i] = ScanLoader.MakeMaterial(shader, src != null ? src.name : "scan", ReadColor(src), ReadTexture(src));
            }
            return new ScanModel { Mesh = mesh, Materials = outMats };
        }

        static Texture ReadTexture(Material m)
        {
            if (m == null) return null;
            foreach (var p in TextureProps)
                if (m.HasProperty(p) && m.GetTexture(p) != null) return m.GetTexture(p);
            return null;
        }

        static Color ReadColor(Material m)
        {
            if (m == null) return Color.white;
            foreach (var p in ColorProps)
                if (m.HasProperty(p)) return m.GetColor(p);
            return Color.white;
        }
    }
}
