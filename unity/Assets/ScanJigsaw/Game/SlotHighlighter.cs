using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Lights up a piece's slot ghost: soft slow pulse when near, bright fast pulse when very close.
    /// With the ghost turned off, the highlight still shows, so the slot appears only while near.
    /// </summary>
    public static class SlotHighlighter
    {
        static readonly int HighlightId = Shader.PropertyToID("_Highlight");
        static MaterialPropertyBlock _block;

        public static void Set(PieceView p, SnapLevel level)
        {
            if (p == null || p.GhostRenderer == null) return;
            _block ??= new MaterialPropertyBlock();
            p.GhostRenderer.GetPropertyBlock(_block);
            _block.SetFloat(HighlightId, level == SnapLevel.None ? 0f : level == SnapLevel.Near ? 1f : 2f);
            p.GhostRenderer.SetPropertyBlock(_block);
        }
    }
}
