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

        /// <summary>Piece thickness as a fraction of the model size (1 m).</summary>
        public float ThicknessFraction = 0.025f;

        /// <summary>Half-gap between assembled pieces, in metres.</summary>
        public float SeamWidth = 0.004f;

        /// <summary>Chamfer size on the top edge, in metres.</summary>
        public float BevelWidth = 0.006f;

        /// <summary>The mesh is subdivided until it has at least this many triangles per piece.</summary>
        public const int MinTrianglesPerPiece = 60;
    }
}
