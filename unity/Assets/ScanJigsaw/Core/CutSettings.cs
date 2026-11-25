namespace ScanJigsaw.Core
{
    /// <summary>Knobs for the cutter. Defaults assume a model normalised to 1 m.</summary>
    public sealed class CutSettings
    {
        public int PieceCount = 25;
        public int Seed = 1;

        /// <summary>How strongly noise bends the borders (edge-weight multiplier strength).</summary>
        public float NoiseAmplitude = 0.35f;

        /// <summary>Noise features per metre.</summary>
        public float NoiseFrequency = 6f;

        public float KnobScale = 1f;

        /// <summary>Fragments smaller than this fraction of their patch's main area are merged away.</summary>
        public float MinFragmentFraction = 0.15f;

        /// <summary>Piece thickness as a fraction of the model size (1 m). 0 keeps pieces as the bare scan surface.</summary>
        public float ThicknessFraction = 0f;

        /// <summary>Each piece shrinks by this much at its edge (metres), leaving a thin seam between neighbours.</summary>
        public float SeamWidth = 0.0025f;


        /// <summary>The mesh is subdivided toward this many triangles per piece, so knob curves stay smooth.</summary>
        public const int MinTrianglesPerPiece = 3000;

        /// <summary>Subdivision stops before the mesh would pass this many triangles.</summary>
        public const int MaxSubdividedTriangles = 400_000;

        /// <summary>Thickness is also capped at this fraction of the piece radius.</summary>
        public const float MaxThicknessOfRadius = 0.2f;
    }
}
