namespace ScanJigsaw.Game
{
    /// <summary>
    /// The setup screen's presets (Easy / Medium / Hard) and the one-line description of any
    /// piece count and axes combination, including whether the ghost model is available.
    /// </summary>
    public static class Difficulty
    {
        public readonly struct Preset
        {
            public readonly string Name;
            public readonly int Pieces;
            public readonly RotationLevel Axes;

            public Preset(string name, int pieces, RotationLevel axes)
            {
                Name = name; Pieces = pieces; Axes = axes;
            }
        }

        public static readonly Preset[] Presets =
        {
            new Preset("Easy", 25, RotationLevel.Easy),
            new Preset("Medium", 50, RotationLevel.Medium),
            new Preset("Hard", 100, RotationLevel.Hard),
        };

        /// <summary>Index of the preset with exactly these settings, or -1 for a custom mix.</summary>
        public static int Match(int pieces, RotationLevel axes)
        {
            for (int i = 0; i < Presets.Length; i++)
                if (Presets[i].Pieces == pieces && Presets[i].Axes == axes) return i;
            return -1;
        }

        public static string GhostLabel(int pieces, RotationLevel axes) =>
            !RotationRules.GhostAllowed(axes, pieces) ? "no ghost"
            : RotationRules.GhostAtStart(axes, pieces) ? "ghost shown" : "ghost on request";

        /// <summary>For example "25 pieces · 1 axis (Y) · ghost shown".</summary>
        public static string Describe(int pieces, RotationLevel axes) =>
            $"{pieces} pieces · {RotationRules.AxesLabel(axes)} · {GhostLabel(pieces, axes)}";
    }
}
