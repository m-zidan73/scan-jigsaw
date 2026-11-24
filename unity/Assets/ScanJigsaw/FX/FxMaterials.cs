using UnityEngine;

namespace ScanJigsaw.FX
{
    /// <summary>The shared materials and shaders the puzzle uses. Asset: Assets/ScanJigsaw/FX/FxMaterials.asset.</summary>
    [CreateAssetMenu(menuName = "Scan Jigsaw/FX Materials")]
    public sealed class FxMaterials : ScriptableObject
    {
        [Tooltip("ScanJigsaw/Piece; scan materials are created with it at load time.")]
        public Shader PieceShader;

        [Tooltip("Plain warm colour for the inner surface and walls of every piece (two-sided).")]
        public Material Card;

        [Tooltip("See-through slot ghost (ScanJigsaw/Ghost).")]
        public Material Ghost;

        [Tooltip("Inverted-hull snap outline (ScanJigsaw/Outline).")]
        public Material Outline;
    }
}
