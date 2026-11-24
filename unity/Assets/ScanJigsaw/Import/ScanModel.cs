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
    }
}
