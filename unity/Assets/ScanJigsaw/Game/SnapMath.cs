using UnityEngine;

namespace ScanJigsaw.Game
{
    public enum SnapLevel { None, Near, VeryClose, Lock }

    /// <summary>
    /// How close a held piece is to its own slot. All distances scale with the piece's radius,
    /// so big and small pieces feel the same.
    /// </summary>
    public static class SnapMath
    {
        public const float NearFactor = 1.5f, VeryCloseFactor = 0.6f, LockFactor = 0.25f, MaxAngleDeg = 30f;

        public static SnapLevel Evaluate(float distance, float angleDeg, float radius)
        {
            bool aligned = angleDeg < MaxAngleDeg;
            if (aligned && distance < LockFactor * radius) return SnapLevel.Lock;
            if (aligned && distance < VeryCloseFactor * radius) return SnapLevel.VeryClose;
            if (distance < NearFactor * radius) return SnapLevel.Near;
            return SnapLevel.None;
        }

        /// <summary>Magnet strength: 0 at the edge of "very close", 1 at the lock distance (smoothstep).</summary>
        public static float PullStrength(float distance, float radius)
        {
            float t = Mathf.InverseLerp(VeryCloseFactor * radius, LockFactor * radius, distance);
            return t * t * (3f - 2f * t);
        }
    }
}
