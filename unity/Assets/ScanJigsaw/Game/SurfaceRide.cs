using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>Where a held piece sits on the surface under the cursor.</summary>
    public static class SurfaceRide
    {
        public const float Hover = 0.01f;

        /// <summary>Pivot position that rests the piece on the hit surface, lifted by <paramref name="hover"/>.</summary>
        public static Vector3 Target(Vector3 hitPoint, Vector3 hitNormal, float extentAlongNormal, float hover)
        {
            return hitPoint + hitNormal * (extentAlongNormal + hover);
        }

        /// <summary>How far the rotated piece reaches past its pivot against <paramref name="direction"/> (toward the surface).</summary>
        public static float ExtentAlong(Vector3[] localVertices, Quaternion rotation, Vector3 direction)
        {
            var down = Quaternion.Inverse(rotation) * -direction;
            float max = 0f;
            foreach (var v in localVertices)
            {
                float d = Vector3.Dot(v, down);
                if (d > max) max = d;
            }
            return max;
        }
    }
}
