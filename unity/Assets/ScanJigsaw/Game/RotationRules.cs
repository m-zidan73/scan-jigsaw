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

        /// <summary>
        /// A random start rotation in multiples of 15° around the level's axes. Easy: Y only.
        /// Medium: Y <i>or</i> X, one axis per piece, so every piece is undone with a single axis.
        /// (A Y-then-X scatter around world axes can only be undone in one order, Y first, which
        /// nothing on screen shows; play-testers went back and forth between the axes.) Hard: Y, X
        /// and Z combined.
        /// </summary>
        public static Quaternion ScatterRotation(RotationLevel level, System.Random rng)
        {
            float Step() => rng.Next(24) * StepDegrees;
            if (level == RotationLevel.Medium)
                return Quaternion.AngleAxis(Step(), rng.Next(2) == 0 ? Vector3.up : Vector3.right);
            var q = Quaternion.AngleAxis(Step(), Vector3.up);
            if (level >= RotationLevel.Medium) q *= Quaternion.AngleAxis(Step(), Vector3.right);
            if (level >= RotationLevel.Hard) q *= Quaternion.AngleAxis(Step(), Vector3.forward);
            return q;
        }

        /// <summary>
        /// Like <see cref="ScatterRotation"/>, but picks among the turns whose result shows the
        /// piece's textured front (<paramref name="localFront"/>, in piece space) to the camera:
        /// the front must point within about 50° of <paramref name="toCamera"/>. A random turn is
        /// chosen among those; if none qualifies (Easy, front pointing straight down), the turn
        /// that faces the camera best. Turns stay on the same 15° grid and allowed axes, so the
        /// slot rotation is always reachable.
        /// </summary>
        public static Quaternion FacingScatterRotation(RotationLevel level, System.Random rng, Quaternion slotRotation, Vector3 localFront, Vector3 toCamera, float minDot = 0.64f)
        {
            var front = slotRotation * localFront;
            if (front.sqrMagnitude < 1e-8f) return ScatterRotation(level, rng);
            front.Normalize();
            toCamera.Normalize();
            int nb = level >= RotationLevel.Medium ? 24 : 1, nc = level >= RotationLevel.Hard ? 24 : 1;
            var good = new System.Collections.Generic.List<Quaternion>();
            var best = Quaternion.identity;
            float bestDot = float.NegativeInfinity;
            void Consider(Quaternion q)
            {
                float dot = Vector3.Dot(q * front, toCamera);
                if (dot >= minDot) good.Add(q);
                if (dot > bestDot) { bestDot = dot; best = q; }
            }
            if (level == RotationLevel.Medium)
            {
                // One axis per piece (see ScatterRotation): turns around Y alone, then X alone.
                for (int a = 0; a < 24; a++) Consider(Quaternion.AngleAxis(a * StepDegrees, Vector3.up));
                for (int b = 1; b < 24; b++) Consider(Quaternion.AngleAxis(b * StepDegrees, Vector3.right));
            }
            else
            for (int a = 0; a < 24; a++)
            for (int b = 0; b < nb; b++)
            for (int c = 0; c < nc; c++)
                Consider(Quaternion.AngleAxis(a * StepDegrees, Vector3.up)
                       * Quaternion.AngleAxis(b * StepDegrees, Vector3.right)
                       * Quaternion.AngleAxis(c * StepDegrees, Vector3.forward));
            return good.Count > 0 ? good[rng.Next(good.Count)] : best;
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
