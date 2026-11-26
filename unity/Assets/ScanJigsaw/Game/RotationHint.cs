using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// The rotation hint on the guide ring (Easy only): how far the held piece must turn around the
    /// active axis to match its slot. Sign convention: a positive result means turning the way
    /// <c>InteractionController.Step(+n)</c> turns, that is <c>Quaternion.AngleAxis(+degrees, axis) * current</c>.
    /// </summary>
    public static class RotationHint
    {
        /// <summary>How close (in degrees) a turn must bring the piece to its slot rotation to count.</summary>
        public const float ToleranceDegrees = 1f;

        /// <summary>The hint is shown on Easy only. Medium and Hard players work out the turn themselves.</summary>
        public static bool Enabled(RotationLevel level) => level == RotationLevel.Easy;

        /// <summary>Seconds a piece has to be held (in total) before its rotation hint appears.</summary>
        public const float DelaySeconds = 12f;

        /// <summary>
        /// Show the hint only when the player seems stuck on this piece: held for
        /// <see cref="DelaySeconds"/> in total, or dropped by its slot at the wrong angle. Easy only.
        /// </summary>
        public static bool ShouldShow(RotationLevel level, float holdSeconds, int wrongDrops) =>
            Enabled(level) && (holdSeconds >= DelaySeconds || wrongDrops > 0);

        /// <summary>
        /// Signed degrees in (-180, 180] to turn <paramref name="current"/> around <paramref name="axis"/>
        /// so it matches <paramref name="slot"/>, or null when no turn around that axis gets within
        /// <see cref="ToleranceDegrees"/> (the slot needs a turn around another axis too).
        /// </summary>
        public static float? TurnDegrees(Quaternion current, Quaternion slot, Vector3 axis)
        {
            axis = axis.normalized;
            var delta = slot * Quaternion.Inverse(current);
            // The twist of delta around the axis: keep only the part of its vector along the axis.
            float along = Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), axis);
            float degrees = 2f * Mathf.Atan2(along, delta.w) * Mathf.Rad2Deg;
            degrees = Mathf.Repeat(degrees + 180f, 360f) - 180f; // into [-180, 180)
            if (degrees <= -180f + 1e-3f) degrees = 180f;        // a half turn counts as +180
            var turned = Quaternion.AngleAxis(degrees, axis) * current;
            return Quaternion.Angle(turned, slot) <= ToleranceDegrees ? degrees : (float?)null;
        }

        /// <summary>
        /// Whole 15° steps (-11..12, the shorter way; a half turn is +12) that bring the piece to its
        /// slot, or null when no number of steps around <paramref name="axis"/> gets within 1°.
        /// </summary>
        public static int? StepsToSlot(Quaternion current, Quaternion slot, Vector3 axis)
        {
            var degrees = TurnDegrees(current, slot, axis);
            if (degrees == null) return null;
            int steps = Mathf.RoundToInt(degrees.Value / RotationRules.StepDegrees);
            if (Mathf.Abs(degrees.Value - steps * RotationRules.StepDegrees) > ToleranceDegrees) return null;
            return steps == -12 ? 12 : steps;
        }

        /// <summary>
        /// The piece's "facing" on the ring: its forward vector projected onto the ring plane
        /// (the plane at right angles to <paramref name="axis"/>). If the forward points almost
        /// along the axis, its up vector is used instead. The direction turns with the piece, so it
        /// marks where the piece points now.
        /// </summary>
        public static Vector3 ReferenceDirection(Quaternion current, Vector3 axis)
        {
            axis = axis.normalized;
            var dir = Vector3.ProjectOnPlane(current * Vector3.forward, axis);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.ProjectOnPlane(current * Vector3.up, axis);
            return dir.normalized;
        }

        /// <summary>
        /// Where on the ring the hint tick goes: the reference direction turned by the remaining
        /// turn. Turning the piece moves its facing onto this spot. Null when there is no solution.
        /// </summary>
        public static Vector3? HintDirection(Quaternion current, Quaternion slot, Vector3 axis)
        {
            var degrees = TurnDegrees(current, slot, axis);
            if (degrees == null) return null;
            return Quaternion.AngleAxis(degrees.Value, axis.normalized) * ReferenceDirection(current, axis);
        }
    }
}
