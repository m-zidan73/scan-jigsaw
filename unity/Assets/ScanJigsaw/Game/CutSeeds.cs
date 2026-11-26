namespace ScanJigsaw.Game
{
    /// <summary>
    /// Seeds for the cutter. Every new game and every restart draws a fresh one, so the same
    /// scan comes apart along different lines each time; a saved puzzle keeps its seed.
    /// </summary>
    public static class CutSeeds
    {
        static readonly System.Random Shared = new();

        /// <summary>A positive seed that differs from <paramref name="previous"/>.</summary>
        public static int Next(System.Random rng, int previous)
        {
            int s;
            do s = rng.Next(1, 1 << 30);
            while (s == previous);
            return s;
        }

        public static int Next(int previous) => Next(Shared, previous);
    }
}
