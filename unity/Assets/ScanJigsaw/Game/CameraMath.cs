using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>The camera orbit's sums, kept apart from input so they can be tested.</summary>
    public static class CameraMath
    {
        public const float PitchLimitDeg = 85f;

        const float ZoomInFactor = 0.9f;
        const float ZoomOutFactor = 1.1f;

        public static Vector3 Position(Vector3 target, float yawDeg, float pitchDeg, float distance)
        {
            return target + Quaternion.Euler(pitchDeg, yawDeg, 0f) * (Vector3.back * distance);
        }

        public static (float yawDeg, float pitchDeg) Rotate(float yawDeg, float pitchDeg, Vector2 mouseDelta, float sensitivity)
        {
            return (
                yawDeg + mouseDelta.x * sensitivity,
                Mathf.Clamp(pitchDeg - mouseDelta.y * sensitivity, -PitchLimitDeg, PitchLimitDeg));
        }

        /// <summary>
        /// Moves the orbit point across the view. One pixel of mouse movement covers the same
        /// on-screen distance at any zoom, so the part being dragged stays under the cursor.
        /// </summary>
        public static Vector3 Pan(Vector3 target, Quaternion rotation, Vector2 mouseDelta, float distance, float fieldOfViewDeg, float screenHeightPixels)
        {
            var metresPerPixel = 2f * distance * Mathf.Tan(fieldOfViewDeg * 0.5f * Mathf.Deg2Rad) / Mathf.Max(screenHeightPixels, 1f);
            return target - rotation * new Vector3(mouseDelta.x, mouseDelta.y, 0f) * metresPerPixel;
        }

        /// <summary>
        /// Glide toward (scroll &gt; 0) or away from a point. Each notch covers <paramref name="step"/>
        /// of the distance; zooming out by one notch exactly undoes zooming in by one.
        /// </summary>
        public static Vector3 ZoomToward(Vector3 cameraPos, Vector3 point, float scrollSign, float step, float minDistance, float maxDistance)
        {
            if (scrollSign == 0f) return cameraPos;
            var offset = cameraPos - point;
            float distance = offset.magnitude;
            if (distance < 1e-6f) return cameraPos;
            float next = scrollSign > 0f ? distance * (1f - step) : distance / (1f - step);
            // Never push the camera the "wrong" way when it's already outside the limits.
            next = Mathf.Clamp(next, Mathf.Min(minDistance, distance), Mathf.Max(maxDistance, distance));
            return point + offset / distance * next;
        }

        /// <summary>Exponential smoothing that behaves the same at any frame rate.</summary>
        public static Vector3 Damp(Vector3 current, Vector3 target, float sharpness, float deltaTime)
        {
            return current + (target - current) * (1f - Mathf.Exp(-sharpness * deltaTime));
        }

        public static float DampAngle(float current, float target, float sharpness, float deltaTime)
        {
            return current + Mathf.DeltaAngle(current, target) * (1f - Mathf.Exp(-sharpness * deltaTime));
        }

        /// <summary>
        /// The orbit centre for a right-click: the point under the cursor; else the built model
        /// if it's on screen; else the loose piece nearest the screen centre; else the last centre.
        /// </summary>
        public static Vector3 ChoosePivot(bool hit, Vector3 hitPoint, bool modelOnScreen, Vector3 modelCenter, bool hasNearestPiece, Vector3 nearestPiece, Vector3 previous)
        {
            if (hit) return hitPoint;
            if (modelOnScreen) return modelCenter;
            if (hasNearestPiece) return nearestPiece;
            return previous;
        }

        /// <summary>
        /// New camera position after turning from (yaw, pitch) to (newYaw, newPitch) around
        /// <paramref name="pivot"/>, keeping the pivot at the same place on screen.
        /// </summary>
        public static Vector3 OrbitAround(Vector3 cameraPos, float yawDeg, float pitchDeg, Vector3 pivot, float newYawDeg, float newPitchDeg)
        {
            var before = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            var after = Quaternion.Euler(newPitchDeg, newYawDeg, 0f);
            var local = Quaternion.Inverse(before) * (pivot - cameraPos);
            return pivot - after * local;
        }

        /// <summary>Uses only the sign of the scroll, because scroll units differ between setups.</summary>
        public static float Zoom(float distance, float scrollY, float minDistance, float maxDistance)
        {
            if (scrollY == 0f) return distance;
            var factor = scrollY > 0f ? ZoomInFactor : ZoomOutFactor;
            return Mathf.Clamp(distance * factor, minDistance, maxDistance);
        }
    }
}
