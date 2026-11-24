using System;
using System.IO;
using System.Threading.Tasks;
using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Import
{
    /// <summary>A load problem worded for the player; the UI shows <see cref="Exception.Message"/> as is.</summary>
    public class ScanLoadException : Exception
    {
        public ScanLoadException(string userMessage) : base(userMessage) { }
    }

    /// <summary>Loads GLB, glTF or OBJ scans into a cleaned, normalised <see cref="ScanModel"/>.</summary>
    public static class ScanLoader
    {
        public const int MaxTriangles = 300_000;
        public const float TargetSize = 1f;
        const float MinIslandFraction = 0.01f;

        public static async Task<ScanModel> LoadAsync(string path, Shader litShader)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            ScanModel model;
            switch (ext)
            {
                case ".glb":
                case ".gltf":
                    model = await GltfScanLoader.LoadAsync(path, litShader);
                    break;
                case ".obj":
                    model = await ObjLoader.LoadAsync(path, litShader);
                    break;
                default:
                    throw new ScanLoadException($"\"{Path.GetFileName(path)}\" isn't a supported scan. Use a .glb, .gltf or .obj file.");
            }

            if (model.Mesh.TriangleCount == 0)
                throw new ScanLoadException($"\"{Path.GetFileName(path)}\" has no triangles to cut.");
            EnforceLimit(model.Mesh.TriangleCount);

            MeshOps.RecalculateNormalsIfMissing(model.Mesh);
            var cleaned = MeshOps.RemoveSmallIslands(model.Mesh, MinIslandFraction);
            model.Mesh = MeshOps.Normalize(cleaned, TargetSize);
            model.Name = Path.GetFileNameWithoutExtension(path);
            return model;
        }

        public static void EnforceLimit(int triangleCount)
        {
            if (triangleCount > MaxTriangles)
                throw new ScanLoadException(
                    $"This scan has {triangleCount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} triangles. Please export it at a lower detail (under 300,000).");
        }

        /// <summary>Makes a material for one submesh from a base colour and an optional texture.</summary>
        internal static Material MakeMaterial(Shader shader, string name, Color color, Texture texture)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (texture != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            return mat;
        }
    }
}
