using System;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Rules for the Hint button's three levels, kept free of scene objects so they are easy to test.
    /// Pressing Hint again for the same piece climbs a level: 1 = the piece glows, 2 = its slot
    /// flashes too, 3 = a see-through copy also shows the right way round above the slot. After
    /// level 3 another press replays level 3. If the target piece has been placed, or nobody
    /// pressed Hint for <see cref="ResetSeconds"/>, the next press starts again at level 1
    /// with a new target.
    /// </summary>
    public sealed class HintLadder
    {
        public const int MaxLevel = 3;
        /// <summary>Seconds without a press after which the ladder starts over.</summary>
        public const float ResetSeconds = 20f;
        /// <summary>How long each hint shows, in seconds.</summary>
        public const float ShowSeconds = 2.5f;

        /// <summary>Current level: 0 before the first press, then 1 to 3.</summary>
        public int Level { get; private set; }

        /// <summary>
        /// Registers a press and returns the new level. <paramref name="targetStillValid"/> is false
        /// when there is no target yet or it has been placed. A result of 1 means "pick a new target".
        /// </summary>
        public int Press(bool targetStillValid, float secondsSinceLastPress)
        {
            if (Level == 0 || !targetStillValid || secondsSinceLastPress >= ResetSeconds) Level = 1;
            else Level = Math.Min(Level + 1, MaxLevel);
            return Level;
        }

        public void Reset() => Level = 0;

        /// <summary>Seconds added to the puzzle timer for a hint of this level: 10, 20 or 30 s.</summary>
        public static float Penalty(int level) => level <= 0 ? 0f : 10f * Math.Min(level, MaxLevel);

        /// <summary>Hint button text: "Hint" when idle, "Hint 2/3" while a level-2 hint shows.</summary>
        public static string Label(int level) => level <= 0 ? "Hint" : $"Hint {Math.Min(level, MaxLevel)}/{MaxLevel}";
    }
}
