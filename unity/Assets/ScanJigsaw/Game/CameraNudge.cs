using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// The shape of the small camera push on a snap: a quick ease in toward the piece, then a
    /// softer ease back. Position only, never rotation, and it always ends at exactly zero.
    /// </summary>
    public static class CameraNudge
    {
        public const float InSeconds = 0.25f;
        public const float OutSeconds = 0.35f;
        public const float TotalSeconds = InSeconds + OutSeconds;

        /// <summary>Push amount (0..1) at <paramref name="t"/> seconds after the snap.</summary>
        public static float Curve(float t)
        {
            if (t <= 0f || t >= TotalSeconds) return 0f;
            if (t < InSeconds)
            {
                float k = t / InSeconds;
                return 1f - (1f - k) * (1f - k); // ease out: quick start, gentle arrival
            }
            float b = (t - InSeconds) / OutSeconds;
            return 1f - b * b * (3f - 2f * b); // smoothstep back to rest
        }

        /// <summary>
        /// Offset for a camera at <paramref name="camera"/> pushing toward <paramref name="point"/>:
        /// <paramref name="strength"/> is the share of the distance at the peak (0.025 = 2.5%).
        /// </summary>
        public static Vector3 Offset(Vector3 camera, Vector3 point, float strength, float t)
        {
            var to = point - camera;
            if (to.sqrMagnitude < 1e-10f) return Vector3.zero;
            return to * (strength * Curve(t));
        }
    }
}
