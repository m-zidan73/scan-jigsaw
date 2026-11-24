using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace ScanJigsaw.Import
{
    /// <summary>Reads an OBJ (+MTL, + textures) from disk. Missing textures fall back to the plain colour.</summary>
    public static class ObjLoader
    {
        public static async Task<ScanModel> LoadAsync(string path, Shader shader)
        {
            if (!File.Exists(path)) throw new ScanLoadException($"Can't find \"{path}\".");
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            var text = await Task.Run(() => File.ReadAllText(path));
            var result = await Task.Run(() => ObjParser.Parse(text, dir, f => File.Exists(f) ? File.ReadAllText(f) : null));

            var materials = new Material[result.Materials.Count];
            for (int i = 0; i < materials.Length; i++)
            {
                var src = result.Materials[i];
                Texture2D tex = null;
                if (src.DiffuseTexturePath != null)
                {
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = Path.GetFileName(src.DiffuseTexturePath) };
                    if (!tex.LoadImage(File.ReadAllBytes(src.DiffuseTexturePath)))
                    {
                        Object.DestroyImmediate(tex);
                        tex = null;
                    }
                }
                // With a texture the Kd tint is usually a grey placeholder, so keep the texture's own colours.
                materials[i] = ScanLoader.MakeMaterial(shader, src.Name, tex != null ? Color.white : src.Diffuse, tex);
            }
            return new ScanModel { Mesh = result.Mesh, Materials = materials, OwnsTextures = true };
        }
    }
}
