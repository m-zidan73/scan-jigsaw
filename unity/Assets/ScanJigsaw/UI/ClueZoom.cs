using UnityEngine;

namespace ScanJigsaw.UI
{
    /// <summary>Scroll-wheel zoom on a clue photo: which part of the photo (a UV rect) is shown.</summary>
    public static class ClueZoom
    {
        public const float MinZoom = 1f, MaxZoom = 4f;

        public static float ClampZoom(float zoom) => Mathf.Clamp(zoom, MinZoom, MaxZoom);

        /// <summary>
        /// The UV rect for <paramref name="zoom"/> (1 = whole photo) that keeps the photo point under
        /// the cursor in place. <paramref name="cursor01"/> is the cursor inside the photo frame,
        /// 0..1 from the bottom-left. The rect never leaves the photo.
        /// </summary>
        public static Rect Zoom(Rect current, float zoom, Vector2 cursor01)
        {
            float size = 1f / ClampZoom(zoom);
            var focus = current.position + Vector2.Scale(cursor01, current.size);
            var min = focus - cursor01 * size;
            min.x = Mathf.Clamp(min.x, 0f, 1f - size);
            min.y = Mathf.Clamp(min.y, 0f, 1f - size);
            return new Rect(min, new Vector2(size, size));
        }
    }
}
