using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Photographs the finished model from four sides (front, right, back, left) at 30°
    /// elevation, once, before the pieces are scattered. These are the clue cards.
    /// </summary>
    public static class ClueCapture
    {
        public static readonly Color Background = new Color32(0x2B, 0x1A, 0x14, 255);
        public const float Elevation = 30f;

        public static Texture2D[] Capture(Bounds modelBounds, int layerMask, int size = 512)
        {
            var go = new GameObject("Clue Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.cullingMask = layerMask;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 50f;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;

            float radius = Mathf.Max(modelBounds.extents.magnitude, 0.01f);
            float distance = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            var result = new Texture2D[4];
            var prev = RenderTexture.active;
            for (int i = 0; i < 4; i++)
            {
                var rot = Quaternion.Euler(Elevation, i * 90f, 0f);
                go.transform.SetPositionAndRotation(modelBounds.center - rot * Vector3.forward * distance, rot);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(size, size, TextureFormat.RGB24, false) { name = "Clue " + i };
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                result[i] = tex;
            }
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            return result;
        }
    }
}
