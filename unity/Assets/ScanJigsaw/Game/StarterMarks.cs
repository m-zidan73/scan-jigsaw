using System.Collections.Generic;
using ScanJigsaw.FX;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Shows the starting point: a faint outline on the stand around each starter piece's slot
    /// (visible with or without the ghost, gone once that piece is placed), and a "start here"
    /// glow on the starter pieces until the first piece is picked up.
    /// </summary>
    public sealed class StarterMarks : MonoBehaviour
    {
        public const float GlowSeconds = 6f;
        public const string MarkName = "Starter Slot Mark";
        static readonly Color MarkColor = new(1f, 0.86f, 0.55f, 0.55f);

        readonly List<(PieceView piece, LineRenderer line)> _marks = new();
        PuzzleSession _session;
        Material _material;
        float _start;
        bool _glowing = true;

        public IReadOnlyList<PieceView> Pieces => _marks.ConvertAll(m => m.piece);

        public static StarterMarks Create(PuzzleSession session)
        {
            var marks = session.gameObject.AddComponent<StarterMarks>();
            marks._session = session;
            marks._start = Time.time;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null) marks._material = new Material(shader) { name = "Starter Mark" };
            foreach (var p in session.Pieces)
                if (session.StarterIds.Contains(p.Id)) marks.AddMark(p);
            return marks;
        }

        void AddMark(PieceView p)
        {
            var mesh = p.GetComponent<MeshFilter>().sharedMesh;
            var bottom = new List<Vector2>();
            float minY = float.MaxValue;
            var verts = mesh.vertices;
            foreach (var v in verts) minY = Mathf.Min(minY, (p.SlotRotation * v).y);
            float band = Mathf.Max(p.Radius * 0.25f, 0.005f);
            foreach (var v in verts)
            {
                var w = p.SlotRotation * v;
                if (w.y <= minY + band) bottom.Add(new Vector2(w.x, w.z));
            }
            var hull = Hull(bottom);
            if (hull.Count < 3) return;
            var go = new GameObject(MarkName) { layer = 2 }; // Ignore Raycast
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.widthMultiplier = 0.004f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (_material != null) lr.sharedMaterial = _material;
            lr.startColor = lr.endColor = MarkColor;
            float y = (_session.StandTop != null ? _session.StandTop.position.y : p.SlotPosition.y + minY) + 0.003f;
            lr.positionCount = hull.Count;
            for (int i = 0; i < hull.Count; i++)
                lr.SetPosition(i, new Vector3(p.SlotPosition.x + hull[i].x, y, p.SlotPosition.z + hull[i].y));
            _marks.Add((p, lr));
        }

        void Update()
        {
            float t = Time.time - _start;
            float pulse = 0.65f + 0.35f * Mathf.Sin(t * 3f);
            foreach (var (piece, line) in _marks)
            {
                if (line == null) continue;
                bool show = piece != null && !piece.Placed;
                if (line.enabled != show) line.enabled = show;
                if (show) line.startColor = line.endColor = new Color(MarkColor.r, MarkColor.g, MarkColor.b, MarkColor.a * pulse);
            }
            if (!_glowing) return;
            bool anyPicked = false;
            foreach (var p in _session.Pieces) if (p.FirstPickTime >= 0f) { anyPicked = true; break; }
            bool done = anyPicked || t >= GlowSeconds;
            foreach (var (piece, _) in _marks)
            {
                if (piece == null || piece.Placed || piece.FirstPickTime >= 0f) continue; // a held piece keeps its own glow
                GlowDriver.SetGlow(piece.Renderer, done ? 0f : 0.45f + 0.35f * Mathf.Sin(t * 5f));
            }
            if (done) _glowing = false;
        }

        /// <summary>Whether the start-here glow is still on.</summary>
        public bool Glowing => _glowing;

        void OnDestroy()
        {
            if (_material == null) return;
            if (Application.isPlaying) Destroy(_material);
            else DestroyImmediate(_material);
        }

        /// <summary>Convex hull (counter-clockwise, monotone chain) of points in the plane.</summary>
        public static List<Vector2> Hull(List<Vector2> points)
        {
            var pts = new List<Vector2>(points);
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var hull = new List<Vector2>();
            if (pts.Count < 3) return pts;
            static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            foreach (var p in pts)
            {
                while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            int lower = hull.Count + 1;
            for (int i = pts.Count - 2; i >= 0; i--)
            {
                var p = pts[i];
                while (hull.Count >= lower && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            hull.RemoveAt(hull.Count - 1);
            return hull;
        }
    }
}
