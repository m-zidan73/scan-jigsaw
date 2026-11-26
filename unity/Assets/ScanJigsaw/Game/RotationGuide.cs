using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Rings around the held piece, one per axis the difficulty allows (X red, Y green, Z blue).
    /// The active ring is vivid and thicker, with a tick every 15°. While turning, an arc fills
    /// from the start angle to the current one and a label shows the angle (for example "Y +45°").
    /// Everything is drawn over the scene (Overlay shader), and the active ring and arc sit on a
    /// dark halo, so they read clearly over the stand, the table and the scan.
    /// </summary>
    public sealed class RotationGuide : MonoBehaviour
    {
        public InteractionController Interaction;

        const int RingPoints = 73;
        const int Ticks = 24;
        const float ThinWidth = 0.0025f, ThickWidth = 0.006f, HaloExtra = 0.005f;
        static readonly Color HaloColor = new Color(0f, 0f, 0f, 0.6f);

        static readonly Color[] AxisColors =
        {
            new Color(0.35f, 1f, 0.4f),  // Y
            new Color(1f, 0.3f, 0.25f),  // X
            new Color(0.35f, 0.55f, 1f), // Z
        };
        static readonly string[] AxisNames = { "Y", "X", "Z" };

        LineRenderer[] _rings;
        LineRenderer[] _ticks;
        LineRenderer _arc, _ringHalo, _arcHalo;
        TextMesh _label;
        Material _lineMaterial, _labelMaterial;

        void Awake()
        {
            var shader = Shader.Find("ScanJigsaw/Overlay");
            if (shader != null) _lineMaterial = new Material(shader);
            _ringHalo = Line("Ring Halo", RingPoints, 0);
            _arcHalo = Line("Arc Halo", RingPoints, 0);
            _rings = new LineRenderer[3];
            for (int i = 0; i < 3; i++) _rings[i] = Line("Ring " + AxisNames[i], RingPoints, 1);
            _ticks = new LineRenderer[Ticks];
            for (int i = 0; i < Ticks; i++) _ticks[i] = Line("Tick " + i, 2, 1);
            _arc = Line("Turn Arc", RingPoints, 2);
            BuildHint();

            var labelGo = new GameObject("Turn Label");
            labelGo.transform.SetParent(transform, false);
            _label = labelGo.AddComponent<TextMesh>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 64;
            _label.characterSize = 0.004f;
            _label.anchor = TextAnchor.LowerCenter;
            _label.alignment = TextAlignment.Center;
            var labelRenderer = labelGo.GetComponent<MeshRenderer>();
            if (shader != null)
            {
                _labelMaterial = new Material(shader) { mainTexture = _label.font.material.mainTexture };
                labelRenderer.sharedMaterial = _labelMaterial;
            }
            else labelRenderer.sharedMaterial = _label.font.material;
            labelRenderer.sortingOrder = 3;
            labelRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            labelGo.SetActive(false);
        }

        void LateUpdate()
        {
            var held = Interaction != null ? Interaction.Held : null;
            var axes = held != null ? RotationRules.Axes(Interaction.Level) : null;
            for (int i = 0; i < 3; i++) _rings[i].enabled = held != null && i < axes.Length;
            if (held == null)
            {
                foreach (var t in _ticks) t.enabled = false;
                _arc.enabled = _ringHalo.enabled = _arcHalo.enabled = false;
                _label.gameObject.SetActive(false);
                HideHint();
                return;
            }

            var center = held.transform.position;
            float r = Mathf.Max(held.Radius * 1.25f, 0.04f);
            int active = Interaction.ActiveAxis;

            for (int i = 0; i < axes.Length; i++)
            {
                bool on = i == active;
                var color = on ? AxisColors[i] * 2.2f : Color.Lerp(AxisColors[i], Color.gray, 0.5f);
                color.a = on ? 1f : 0.3f;
                SetColor(_rings[i], color, on ? ThickWidth : ThinWidth);
                Basis(axes[i], out var u, out var v);
                for (int k = 0; k < RingPoints; k++)
                {
                    float a = k / (float)(RingPoints - 1) * Mathf.PI * 2f;
                    _rings[i].SetPosition(k, center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r);
                }
                if (on) CopyAsHalo(_rings[i], _ringHalo, ThickWidth);
            }

            // Ticks every 15° on the active ring; every 90° a longer one.
            Basis(axes[active], out var au, out var av);
            var tickColor = AxisColors[active] * 2.2f;
            for (int k = 0; k < Ticks; k++)
            {
                float a = k * RotationRules.StepDegrees * Mathf.Deg2Rad;
                var dir = au * Mathf.Cos(a) + av * Mathf.Sin(a);
                float len = k % 6 == 0 ? 0.22f : 0.1f;
                _ticks[k].enabled = true;
                SetColor(_ticks[k], tickColor, ThinWidth * 1.4f);
                _ticks[k].SetPosition(0, center + dir * r);
                _ticks[k].SetPosition(1, center + dir * r * (1f + len));
            }

            UpdateHint(held, center, r, axes[active]);

            // Arc and label while turning.
            bool turning = Interaction.RecentlyTurned && Mathf.Abs(Interaction.TurnedDegrees) > 0.01f;
            _arc.enabled = _arcHalo.enabled = turning;
            _label.gameObject.SetActive(Interaction.RecentlyTurned);
            if (turning)
            {
                var fill = AxisColors[active] * 1.6f;
                fill.a = 0.9f;
                SetColor(_arc, fill, ThickWidth * 1.6f);
                float total = Interaction.TurnedDegrees * Mathf.Deg2Rad;
                for (int k = 0; k < RingPoints; k++)
                {
                    float a = total * k / (RingPoints - 1);
                    _arc.SetPosition(k, center + (au * Mathf.Cos(a) + av * Mathf.Sin(a)) * r * 0.88f);
                }
                CopyAsHalo(_arc, _arcHalo, ThickWidth * 1.6f);
            }
            if (Interaction.RecentlyTurned)
            {
                var cam = Camera.main;
                _label.text = $"{AxisNames[active]} {Interaction.TurnedDegrees:+0;-0;0}°";
                _label.color = AxisColors[active];
                _label.transform.position = center + Vector3.up * (r * 1.35f);
                if (cam != null) _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - cam.transform.position, cam.transform.up);
            }
        }

        /// <summary>Two unit vectors spanning the plane the ring for <paramref name="axis"/> lies in.</summary>
        static void Basis(Vector3 axis, out Vector3 u, out Vector3 v)
        {
            u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            v = Vector3.Cross(axis, u);
        }

        /// <summary>Puts a wider dark line under <paramref name="src"/>, along the same points.</summary>
        static void CopyAsHalo(LineRenderer src, LineRenderer halo, float width)
        {
            halo.enabled = true;
            for (int k = 0; k < src.positionCount; k++) halo.SetPosition(k, src.GetPosition(k));
            SetColor(halo, HaloColor, width + HaloExtra);
        }

        static void SetColor(LineRenderer lr, Color c, float width)
        {
            lr.startColor = lr.endColor = c;
            lr.widthMultiplier = width;
        }

        LineRenderer Line(string name, int points, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = points;
            lr.useWorldSpace = true;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (_lineMaterial != null) lr.sharedMaterial = _lineMaterial;
            lr.sortingOrder = order;
            lr.enabled = false;
            return lr;
        }

        // ---- Rotation hint (Easy only) ----
        // A faint pale "ghost tick" with a dot on the active ring at the angle where the piece would
        // match its slot. Angle 0 is the piece's current facing: its forward vector projected onto the
        // ring plane (RotationHint.ReferenceDirection), marked by a short faint "now" stub inside the
        // ring. The hint tick sits at that facing turned by the remaining turn, so turning the piece
        // swings the "now" stub onto the hint tick. At 0 steps the tick flashes bright for a moment, then hides.

        const float HintAlpha = 0.45f, HintFlashSeconds = 0.6f;
        static readonly Color HintColor = new Color(0.92f, 0.95f, 1f);
        LineRenderer _hintTick, _hintDot, _nowStub;
        int? _hintSteps;
        float _hintMatchedAt = -10f;

        /// <summary>The ghost tick (exposed for tests).</summary>
        public LineRenderer HintTick => _hintTick;

        /// <summary>Whole steps the hint currently shows (null when hidden or no solution).</summary>
        public int? HintSteps => _hintSteps;

        void BuildHint()
        {
            _hintTick = Line("Hint Tick", 2, 1);
            _hintDot = Line("Hint Dot", 2, 1);
            _nowStub = Line("Now Stub", 2, 1);
        }

        void HideHint()
        {
            _hintTick.enabled = _hintDot.enabled = _nowStub.enabled = false;
            _hintSteps = null;
        }

        void UpdateHint(PieceView held, Vector3 center, float r, Vector3 axis)
        {
            if (!RotationHint.ShouldShow(Interaction.Level, held.HoldSeconds, held.WrongDrops)) { HideHint(); return; }
            var rot = held.transform.rotation;
            var hintDir = RotationHint.HintDirection(rot, held.SlotRotation, axis);
            int? steps = RotationHint.StepsToSlot(rot, held.SlotRotation, axis);
            if (steps == 0 && _hintSteps != 0) _hintMatchedAt = Time.time;
            _hintSteps = steps;
            if (hintDir == null) { HideHint(); return; }

            float sinceMatch = Time.time - _hintMatchedAt;
            bool matched = steps == 0;
            if (matched && sinceMatch > HintFlashSeconds) { HideHint(); _hintSteps = 0; return; }

            var color = HintColor;
            color.a = matched ? Mathf.Lerp(1f, 0f, sinceMatch / HintFlashSeconds) : HintAlpha;
            if (matched) color *= 2f;
            var dir = hintDir.Value;
            _hintTick.enabled = _hintDot.enabled = true;
            SetColor(_hintTick, color, ThinWidth * 1.2f);
            _hintTick.SetPosition(0, center + dir * r);
            _hintTick.SetPosition(1, center + dir * r * 1.3f);
            // A dot: a very short, wide line at the outer end of the tick.
            SetColor(_hintDot, color, ThinWidth * 3.5f);
            _hintDot.SetPosition(0, center + dir * r * 1.33f);
            _hintDot.SetPosition(1, center + dir * r * 1.335f);

            var now = RotationHint.ReferenceDirection(rot, axis);
            var nowColor = HintColor;
            nowColor.a = HintAlpha * 0.7f;
            _nowStub.enabled = !matched;
            SetColor(_nowStub, nowColor, ThinWidth * 1.2f);
            _nowStub.SetPosition(0, center + now * r * 0.8f);
            _nowStub.SetPosition(1, center + now * r * 0.95f);
        }

        void OnDestroy()
        {
            if (_lineMaterial != null) Destroy(_lineMaterial);
            if (_labelMaterial != null) Destroy(_labelMaterial);
        }
    }
}
