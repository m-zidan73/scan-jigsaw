using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Counts snaps in a row. A snap within <see cref="WindowSeconds"/> of the previous one adds to
    /// the streak; a longer gap starts a new one. A release that doesn't snap ends it.
    /// Pure logic (times are passed in), so it is easy to test.
    /// </summary>
    public sealed class ComboStreak
    {
        /// <summary>Most seconds allowed between two snaps for the streak to go on.</summary>
        public const float WindowSeconds = 8f;
        /// <summary>The streak length at which effects stop getting stronger.</summary>
        public const int MaxBoostCount = 5;
        /// <summary>Effect strength at ×5 and above (a single snap is 1).</summary>
        public const float MaxIntensity = 1.6f;

        public float Window = WindowSeconds;
        public int Count { get; private set; }
        public int Best { get; private set; }

        float _lastSnap;

        /// <summary>Records a snap at <paramref name="time"/> and returns the streak length.</summary>
        public int OnSnap(float time)
        {
            Count = Count > 0 && time - _lastSnap <= Window ? Count + 1 : 1;
            _lastSnap = time;
            if (Count > Best) Best = Count;
            return Count;
        }

        /// <summary>A release that didn't snap: the streak ends.</summary>
        public void OnMiss() => Count = 0;

        /// <summary>Ends the streak if the window has run out. Returns true when it ended just now.</summary>
        public bool Expire(float time)
        {
            if (Count == 0 || time - _lastSnap <= Window) return false;
            Count = 0;
            return true;
        }

        /// <summary>Forgets the streak and the best (new puzzle).</summary>
        public void Reset() => Count = Best = 0;

        /// <summary>
        /// Effect strength for a streak length: 1 for a lone snap, rising evenly to
        /// <see cref="MaxIntensity"/> at ×<see cref="MaxBoostCount"/>, then capped.
        /// </summary>
        public static float Intensity(int count) =>
            1f + (MaxIntensity - 1f) * Mathf.Clamp01((count - 1) / (float)(MaxBoostCount - 1));
    }
}
