namespace ScanJigsaw.Game
{
    /// <summary>Layer indices set in TagManager.asset, and the masks the raycasts use.</summary>
    public static class Layers
    {
        public const int Table = 6;
        public const int Ghost = 7;
        public const int Placed = 8;
        public const int Loose = 9;
        public const int Held = 10;

        /// <summary>Surfaces a held piece can ride on.</summary>
        public const int RideMask = (1 << Table) | (1 << Ghost) | (1 << Placed);

        /// <summary>Pieces that can be picked up.</summary>
        public const int PickMask = 1 << Loose;
    }
}
