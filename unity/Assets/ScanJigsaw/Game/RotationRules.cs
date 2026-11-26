using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>How many axes a held piece can turn around. Set on the setup screen.</summary>
    public enum RotationLevel { Easy = 1, Medium = 2, Hard = 3 }

    /// <summary>
    /// Stepped rotation: pieces turn in 15° steps around world axes, and the difficulty sets
    /// which axes. Scattered pieces start on the same grid, so the slot rotation is reachable.
    /// </summary>
    public static class RotationRules
    {
        public const float StepDegrees = 15f;

        static readonly Vector3[] EasyAxes = { Vector3.up };
        static readonly Vector3[] MediumAxes = { Vector3.up, Vector3.right };
        static readonly Vector3[] HardAxes = { Vector3.up, Vector3.right, Vector3.forward };

        /// <summary>World axes the level allows, in the order the middle mouse button cycles them.</summary>
        public static Vector3[] Axes(RotationLevel level) => level switch
        {
            RotationLevel.Medium => MediumAxes,
            RotationLevel.Hard => HardAxes,
            _ => EasyAxes,
        };

        public static int NextAxis(RotationLevel level, int current) => (current + 1) % Axes(level).Length;

        /// <summary>Whole steps contained in a drag; the leftover pixels stay in <paramref name="accumulatedPixels"/>.</summary>
        public static int TakeSteps(ref float accumulatedPixels, float pixelsPerStep)
        {
            int steps = (int)(accumulatedPixels / pixelsPerStep); // truncates toward zero
            accumulatedPixels -= steps * pixelsPerStep;
            return steps;
        }

        /// <summary>A random start rotation: multiples of 15° around the level's axes only (Z, then X, then Y).</summary>
        public static Quaternion ScatterRotation(RotationLevel level, System.Random rng)
        {
            float Step() => rng.Next(24) * StepDegrees;
            var q = Quaternion.AngleAxis(Step(), Vector3.up);
            if (level >= RotationLevel.Medium) q *= Quaternion.AngleAxis(Step(), Vector3.right);
            if (level >= RotationLevel.Hard) q *= Quaternion.AngleAxis(Step(), Vector3.forward);
            return q;
        }

        /// <summary>Whether the ghost model is available at all: not on Hard, and not with 100 pieces.</summary>
        public static bool GhostAllowed(RotationLevel level, int pieceCount) => level != RotationLevel.Hard && pieceCount < 100;

        /// <summary>The ghost shows from the start only on Easy (when allowed); Medium reveals it with the ghost button.</summary>
        public static bool GhostAtStart(RotationLevel level, int pieceCount) => level == RotationLevel.Easy && GhostAllowed(level, pieceCount);

        /// <summary>The axes a level allows, as shown on the setup screen.</summary>
        public static string AxesLabel(RotationLevel level) => level switch
        {
            RotationLevel.Easy => "1 axis (Y)",
            RotationLevel.Medium => "X and Y axes",
            _ => "X, Y and Z axes",
        };
    }
}
