using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Pure maths for the wrong-spot wobble: a piece let go right by its own slot but turned the
    /// wrong way does not snap. It wobbles instead, and a label says which axis to turn it around.
    /// </summary>
    public static class WrongSpot
    {
        /// <summary>
        /// How close (× piece radius) a drop must be to count as "right place, wrong turn".
        /// A little more than the very-close distance (0.6), because the magnet does not pull
        /// a turned piece in, so players tend to let go slightly off the slot.
        /// </summary>
        public const float DistanceFactor = 0.9f;

        /// <summary>Wobble length in seconds, peak tilt in degrees and number of swings.</summary>
        public const float WobbleSeconds = 0.4f, WobbleAmplitude = 7.5f, WobbleSwings = 3f;

        /// <summary>True when the piece is close to its slot but turned too far to snap.</summary>
        public static bool IsWrongAngle(float distance, float radius, float angleDeg) =>
            distance < DistanceFactor * radius && angleDeg >= SnapMath.MaxAngleDeg;

        /// <summary>
        /// Which of <paramref name="axes"/> to turn around: for each axis, the best whole 15° turn
        /// is tried, and the axis that leaves the smallest angle to the slot wins.
        /// Returns -1 when no allowed turn brings the piece closer.
        /// </summary>
        public static int OffAxis(Quaternion current, Quaternion slot, Vector3[] axes)
        {
            float now = Quaternion.Angle(current, slot);
            int best = -1;
            float bestAngle = now - 0.5f; // must actually help
            int steps = Mathf.RoundToInt(360f / RotationRules.StepDegrees);
            for (int i = 0; i < axes.Length; i++)
            {
                for (int k = 1; k < steps; k++)
                {
                    var turned = Quaternion.AngleAxis(k * RotationRules.StepDegrees, axes[i]) * current;
                    float a = Quaternion.Angle(turned, slot);
                    if (a < bestAngle) { bestAngle = a; best = i; }
                }
            }
            return best;
        }

        /// <summary>
        /// Wobble tilt in degrees at <paramref name="t"/> (0 to 1 over the wobble): a few swings
        /// that fade out, exactly 0 at the start and at the end.
        /// </summary>
        public static float WobbleDegrees(float t)
        {
            if (t <= 0f || t >= 1f) return 0f;
            return WobbleAmplitude * (1f - t) * Mathf.Sin(t * WobbleSwings * 2f * Mathf.PI);
        }

        public static string AxisName(Vector3 axis)
        {
            var a = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            if (a.x >= a.y && a.x >= a.z) return "X";
            return a.y >= a.z ? "Y" : "Z";
        }

        public static string Label(Vector3 axis) => "Turn around " + AxisName(axis);

        /// <summary>The same axis colours as the rotation guide: X red, Y green, Z blue.</summary>
        public static Color AxisColor(Vector3 axis) => AxisName(axis) switch
        {
            "X" => new Color(1f, 0.3f, 0.25f),
            "Y" => new Color(0.35f, 1f, 0.4f),
            _ => new Color(0.35f, 0.55f, 1f),
        };
    }
}
