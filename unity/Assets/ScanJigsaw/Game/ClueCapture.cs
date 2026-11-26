using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>One clue photo: where the camera stands around the model and what the card says.</summary>
    public readonly struct ClueView
    {
        /// <summary>Degrees around the model (0 = front).</summary>
        public readonly float Yaw;
        /// <summary>Degrees above the horizon.</summary>
        public readonly float Elevation;
        /// <summary>1 frames the whole model; smaller values are close-ups on the middle.</summary>
        public readonly float Distance;
        public readonly string Title;

        public ClueView(float yaw, float elevation, float distance, string title)
        {
            Yaw = yaw; Elevation = elevation; Distance = distance; Title = title;
        }
    }

    /// <summary>
    /// Photographs the finished model once, before the pieces are scattered: 3 to 5 views of its
    /// front from different angles, heights and distances, more for more detailed scans. These
    /// are the clue cards. Scans don't reliably say which way they face, so the front is found by
    /// small test renders within 90° of the glTF "+Z is front" convention: the most left-right
    /// symmetric view wins, since statues, busts and faces are most symmetric head-on.
    /// </summary>
    public static class ClueCapture
    {
        public static readonly Color Background = new Color32(0x2B, 0x1A, 0x14, 255);

        const int SearchSize = 128;
        const float SearchElevation = 10f;

        // Offsets from the detected front: different heights and distances, never the back.
        static readonly ClueView[] Offsets =
        {
            new ClueView(0f, 15f, 1f, "Front"),
            new ClueView(-30f, 35f, 1f, "Front, from above"),
            new ClueView(25f, 5f, 0.6f, "Front close-up, low"),
            new ClueView(-10f, 50f, 1.05f, "Front, high"),
            new ClueView(12f, 20f, 0.5f, "Front close-up"),
        };

        /// <summary>
        /// The views for a scan with <paramref name="triangleCount"/> triangles facing the camera
        /// yaw <paramref name="frontYaw"/>: 3 below 30k, 4 below 120k, else 5, all within 30° of the front.
        /// </summary>
        public static ClueView[] Views(int triangleCount, float frontYaw)
        {
            int n = triangleCount < 30000 ? 3 : triangleCount < 120000 ? 4 : 5;
            var v = new ClueView[n];
            for (int i = 0; i < n; i++)
                v[i] = new ClueView(Mathf.Repeat(frontYaw + Offsets[i].Yaw, 360f), Offsets[i].Elevation, Offsets[i].Distance, Offsets[i].Title);
            return v;
        }

        /// <summary>
        /// The glTF convention: a scan faces +Z, so the camera stands on +Z looking back (yaw 180).
        /// Not every scan follows it exactly, so it only bounds the search for the real front.
        /// </summary>
        public const float ConventionFrontYaw = 180f;

        /// <summary>Yaws tried when looking for the front: every 15° within 90° of the convention, never the back.</summary>
        public static float[] FrontCandidates()
        {
            var yaws = new float[13];
            for (int i = 0; i < yaws.Length; i++) yaws[i] = ConventionFrontYaw - 90f + i * 15f;
            return yaws;
        }

        /// <summary>
        /// How alike the model's silhouette and its left-right mirror image (around the silhouette's
        /// centre) are, as intersection over union: 1 = perfectly symmetric. Statues, busts and faces are most symmetric head-on.
        /// </summary>
        public static float SymmetryScore(Color32[] pixels, int size)
        {
            var bg = (Color32)Background;
            bool Model(int x, int y)
            {
                var c = pixels[y * size + x];
                return Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b) >= 12;
            }
            // Mirror around the silhouette's own centre: a scan's bounding box isn't always centred
            // on its symmetry line.
            double sumX = 0;
            int count = 0;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (Model(x, y)) { sumX += x; count++; }
            if (count == 0) return 0f;
            float twiceCentre = (float)(2.0 * sumX / count);
            int both = 0, either = 0;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int mx = Mathf.RoundToInt(twiceCentre - x);
                bool a = Model(x, y), b = mx >= 0 && mx < size && Model(mx, y);
                if (a && b) both++;
                if (a || b) either++;
            }
            return either > 0 ? (float)both / either : 0f;
        }

        /// <summary>Renders the model from each <see cref="FrontCandidates"/> yaw and returns the most symmetric one.</summary>
        public static float FindFrontYaw(Bounds modelBounds, int layerMask)
        {
            var yaws = FrontCandidates();
            var views = new ClueView[yaws.Length];
            for (int i = 0; i < yaws.Length; i++) views[i] = new ClueView(yaws[i], SearchElevation, 1f, "");
            var shots = Capture(modelBounds, layerMask, views, SearchSize);
            float best = ConventionFrontYaw, bestScore = -1f;
            for (int i = 0; i < shots.Length; i++)
            {
                float score = SymmetryScore(shots[i].GetPixels32(), SearchSize);
                // Ties go to the view nearer the convention.
                score -= 0.0001f * Mathf.Abs(Mathf.DeltaAngle(yaws[i], ConventionFrontYaw));
                if (score > bestScore) { bestScore = score; best = yaws[i]; }
                Object.DestroyImmediate(shots[i]);
            }
            return best;
        }

        public static Texture2D[] Capture(Bounds modelBounds, int layerMask, ClueView[] views, int size = 512)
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
            var result = new Texture2D[views.Length];
            var prev = RenderTexture.active;
            for (int i = 0; i < views.Length; i++)
            {
                var rot = Quaternion.Euler(views[i].Elevation, views[i].Yaw, 0f);
                go.transform.SetPositionAndRotation(modelBounds.center - rot * Vector3.forward * (distance * views[i].Distance), rot);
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
