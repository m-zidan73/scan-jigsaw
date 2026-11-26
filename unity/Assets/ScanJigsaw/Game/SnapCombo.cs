using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Snap-time feedback, driven by <see cref="SnapController.Snapped"/>:
    /// a small camera push toward the snapped piece, and a combo streak. Each snap in a streak
    /// sets a stronger outline flash, ripple and snap sound (through
    /// <see cref="SnapController.SnapIntensity"/>), and shows a "Combo ×N" label that pops and
    /// fades above the piece. A release that doesn't snap, or a gap longer than
    /// <see cref="ComboStreak.WindowSeconds"/>, ends the streak.
    /// </summary>
    public sealed class SnapCombo : MonoBehaviour
    {
        public InteractionController Interaction;

        /// <summary>Camera push at the peak, as a share of the camera's distance to the piece.</summary>
        public float LabelSeconds = 1.2f;

        public ComboStreak Streak { get; } = new();

        static readonly Color LabelColor = new Color(1f, 0.82f, 0.35f);

        SnapController _snap;
        PuzzleSession _session;
        TextMesh _label;
        Material _labelMaterial;
        float _labelStart = -10f;
        Vector3 _labelAnchor;

        void Start()
        {
            _snap = GetComponent<SnapController>();
            if (_snap != null) _snap.Snapped += OnSnapped;
            if (Interaction != null) Interaction.Released += OnReleased;
            _label = MakeLabel();
        }

        void OnDestroy()
        {
            if (_snap != null) _snap.Snapped -= OnSnapped;
            if (Interaction != null) Interaction.Released -= OnReleased;
            if (_labelMaterial != null) Destroy(_labelMaterial);
        }

        void OnSnapped(PieceView p)
        {
            WatchSession();
            int count = Streak.OnSnap(Time.time);
            float intensity = ComboStreak.Intensity(count);
            if (_snap != null) _snap.SnapIntensity = intensity;
            if (_session != null && count > _session.BestStreak) _session.BestStreak = count;

            var rig = Interaction != null ? Interaction.Rig : null;
            // Harder-won pieces land harder; a combo adds a little on top.
            float effort = p.FirstPickTime >= 0f ? Time.time - p.FirstPickTime : 0f;
            if (rig != null) rig.Nudge(p.SlotPosition, CameraNudge.StrengthFor(effort) * Mathf.Lerp(1f, 1.3f, (intensity - 1f) / (ComboStreak.MaxIntensity - 1f)));

            if (count >= 2) ShowLabel(p, count);
        }

        void OnReleased(PieceView p, bool snapped)
        {
            if (snapped) return;
            Streak.OnMiss();
            if (_snap != null) _snap.SnapIntensity = 1f;
        }

        void Update()
        {
            WatchSession();
            if (Streak.Expire(Time.time) && _snap != null) _snap.SnapIntensity = 1f;
            AnimateLabel();
        }

        /// <summary>A new puzzle starts a fresh streak.</summary>
        void WatchSession()
        {
            var s = Interaction != null ? Interaction.Session : null;
            if (s == _session) return;
            _session = s;
            Streak.Reset();
            if (_snap != null) _snap.SnapIntensity = 1f;
            _labelStart = -10f;
        }

        void ShowLabel(PieceView p, int count)
        {
            if (_label == null) return;
            _label.text = $"Combo ×{count}";
            _labelAnchor = p.SlotPosition + Vector3.up * Mathf.Max(p.Radius * 1.6f, 0.05f);
            _labelStart = Time.time;
        }

        void AnimateLabel()
        {
            if (_label == null) return;
            float t = Time.time - _labelStart;
            bool on = t >= 0f && t < LabelSeconds;
            if (_label.gameObject.activeSelf != on) _label.gameObject.SetActive(on);
            if (!on) return;
            // Pop: overshoot to 1.35x, settle to 1x in 0.15 s; then rise a little and fade.
            float pop = t < 0.15f ? Mathf.Lerp(1.35f, 1f, t / 0.15f) : 1f;
            float fade = t < LabelSeconds * 0.5f ? 1f : 1f - (t - LabelSeconds * 0.5f) / (LabelSeconds * 0.5f);
            var c = LabelColor * (1f + 0.6f * (ComboStreak.Intensity(Streak.Count) - 1f));
            c.a = fade;
            _label.color = c;
            var lt = _label.transform;
            lt.localScale = Vector3.one * pop;
            lt.position = _labelAnchor + Vector3.up * (0.03f * t);
            var cam = Interaction != null && Interaction.Rig != null ? Interaction.Rig.Camera : Camera.main;
            if (cam != null) lt.rotation = Quaternion.LookRotation(lt.position - cam.transform.position, cam.transform.up);
        }

        TextMesh MakeLabel()
        {
            var go = new GameObject("Combo Label");
            go.transform.SetParent(transform, false);
            var label = go.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 64;
            label.characterSize = 0.005f;
            label.anchor = TextAnchor.LowerCenter;
            label.alignment = TextAlignment.Center;
            var r = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("ScanJigsaw/Overlay"); // drawn on top of everything
            if (shader != null)
            {
                _labelMaterial = new Material(shader) { mainTexture = label.font.material.mainTexture };
                r.sharedMaterial = _labelMaterial;
            }
            else r.sharedMaterial = label.font.material;
            r.sortingOrder = 3;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return label;
        }
    }
}
