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

        /// <summary>
        /// How far the piece is pushed off a surface on <paramref name="layer"/>. Placed pieces and
        /// the table are shelves, so the piece rests on top. The ghost is where the pieces belong,
        /// so the piece sits in it instead of floating above its own slot.
        /// </summary>
        public static float Clearance(int layer, float extentAlongNormal) => layer == Layers.Ghost ? 0f : extentAlongNormal;

        /// <summary>
        /// How much of the grab offset (piece position minus the surface point under the cursor at
        /// pick-up) is still applied after the cursor has travelled <paramref name="travelledPixels"/>.
        /// 1 at the press, so the piece lifts in place; eases to 0, so it then rides the cursor.
        /// </summary>
        public static float GrabBlend(float travelledPixels, float blendPixels)
        {
            if (blendPixels <= 0f) return 0f;
            float t = Mathf.Clamp01(travelledPixels / blendPixels);
            return 1f - t * t * (3f - 2f * t);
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
