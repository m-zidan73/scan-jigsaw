using ScanJigsaw.Core;
using UnityEngine;

namespace ScanJigsaw.Import
{
    /// <summary>A loaded, normalised scan: one combined mesh and one material per submesh.</summary>
    public sealed class ScanModel
    {
        public MeshData Mesh;
        public Material[] Materials;
        public string Name;

        /// <summary>The glTF import that owns this scan's textures (null for OBJ).</summary>
        public System.IDisposable Source;

        /// <summary>True when the textures were created by the loader (OBJ) and must be destroyed with the scan.</summary>
        public bool OwnsTextures;

        /// <summary>Frees the materials, textures and import. Call when the scan is no longer used.</summary>
        public void Release()
        {
            if (Materials != null)
                foreach (var m in Materials)
                {
                    if (m == null) continue;
                    if (OwnsTextures && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) Object.Destroy(m.GetTexture("_BaseMap"));
                    Object.Destroy(m);
                }
            Materials = null;
            Source?.Dispose();
            Source = null;
        }
    }
}
