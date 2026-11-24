using System.Collections.Generic;

namespace ScanJigsaw.Game
{
    /// <summary>Development helpers (F9 in the Editor, and the smoke test).</summary>
    public static class DevShortcuts
    {
        /// <summary>Places every loose piece except the last <paramref name="remaining"/>, without animation.</summary>
        public static void PlaceAllBut(PuzzleSession s, int remaining)
        {
            var loose = new List<PieceView>();
            foreach (var p in s.Pieces) if (!p.Placed) loose.Add(p);
            for (int i = 0; i < loose.Count - remaining; i++) s.MarkPlaced(loose[i], loose[i].SlotPosition);
        }
    }
}
