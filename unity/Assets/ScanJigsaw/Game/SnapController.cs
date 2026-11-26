using System;
using ScanJigsaw.FX;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Watches the held piece against its own slot: lights the slot when near, pulls the piece in
    /// when very close, and snaps it home with a glide, an outline flash and a ripple.
    /// </summary>
    public sealed class SnapController : MonoBehaviour
    {
        public InteractionController Interaction;
        public Material OutlineMaterial;
        public float GlideSeconds = 0.25f;
        public float OutlineSeconds = 0.6f;

        public event Action<PieceView> Snapped;

        PieceView _tracked;
        SnapLevel _level;
        LineRenderer _thread;
        PuzzleSession _session;

        void Awake()
        {
            _thread = new GameObject("Snap Thread").AddComponent<LineRenderer>();
            _thread.transform.SetParent(transform, false);
            _thread.positionCount = 2;
            _thread.widthMultiplier = 0.003f;
            _thread.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null) _thread.sharedMaterial = new Material(shader);
            _thread.startColor = _thread.endColor = new Color(2.2f, 1.5f, 0.5f, 1f);
            _thread.enabled = false;
        }

        void OnEnable()
        {
            if (Interaction != null) Interaction.TryReleaseIntoSlot = TryRelease;
        }

        void LateUpdate()
        {
            if (Interaction == null) return;
            if (Interaction.TryReleaseIntoSlot == null) Interaction.TryReleaseIntoSlot = TryRelease;
            WatchSession();

            var held = Interaction.Held;
            if (held != _tracked)
            {
                SetLevel(_tracked, SnapLevel.None);
                _tracked = held;
                _level = SnapLevel.None;
            }
            if (held == null)
            {
                _thread.enabled = false;
                Interaction.MagnetActive = false;
                return;
            }

            var (d, angle) = Measure(held);
            var level = SnapMath.Evaluate(d, angle, held.Radius);
            SetLevel(held, level);

            bool magnet = level >= SnapLevel.VeryClose;
            Interaction.MagnetActive = magnet;
            _thread.enabled = magnet;
            if (magnet)
            {
                float pull = SnapMath.PullStrength(d, held.Radius);
                var target = Vector3.Lerp(Interaction.HeldTarget, held.SlotPosition, 0.3f + 0.7f * pull);
                var t = held.transform;
                t.position = CameraMath.Damp(t.position, target, 10f + 20f * pull, Time.deltaTime);
                if (Interaction.State != InteractionState.RotatingHeld)
                    t.rotation = Quaternion.Slerp(t.rotation, held.SlotRotation, 1f - Mathf.Exp(-(4f + 10f * pull) * Time.deltaTime));
                _thread.SetPosition(0, t.position);
                _thread.SetPosition(1, held.SlotPosition);
            }
            if (level == SnapLevel.Lock) Interaction.DropHeld();
        }

        (float distance, float angle) Measure(PieceView p) =>
            (Vector3.Distance(p.transform.position, p.SlotPosition), Quaternion.Angle(p.transform.rotation, p.SlotRotation));

        void SetLevel(PieceView p, SnapLevel level)
        {
            if (p == null) return;
            if (p == _tracked && level != _level)
            {
                if (level == SnapLevel.Near && _level == SnapLevel.None) SoundHooks.Play(SoundCue.Near);
                if (level >= SnapLevel.VeryClose && _level < SnapLevel.VeryClose) SoundHooks.Play(SoundCue.VeryClose);
                _level = level;
            }
            SlotHighlighter.Set(p, level);
        }

        /// <summary>Called when the player lets go: snaps if the piece is very close and roughly aligned.</summary>
        bool TryRelease(PieceView p)
        {
            var (d, angle) = Measure(p);
            if (SnapMath.Evaluate(d, angle, p.Radius) < SnapLevel.VeryClose) return false;
            Snap(p);
            return true;
        }

        public void Snap(PieceView p)
        {
            p.gameObject.layer = Layers.Placed; // can't be picked up while gliding home
            SlotHighlighter.Set(p, SnapLevel.None);
            _thread.enabled = false;
            Interaction.StartGlide(p.transform, p.SlotPosition, p.SlotRotation, GlideSeconds, () =>
            {
                var session = Interaction.Session;
                session.MarkPlaced(p, p.SlotPosition);
                Snapped?.Invoke(p); // before the effects, so listeners can set SnapIntensity
                GlowDriver.FlashOutline(this, p.Renderer, OutlineMaterial, OutlineSeconds, SnapIntensity);
                RippleDriver.Trigger(p.SlotPosition, 1f, SnapIntensity);
                SoundHooks.Play(SoundCue.Snap, SnapIntensity);
            });
        }

        void WatchSession()
        {
            if (Interaction.Session == _session) return;
            if (_session != null) _session.CompletedEvent -= OnCompleted;
            _session = Interaction.Session;
            if (_session != null) _session.CompletedEvent += OnCompleted;
        }

        void OnCompleted()
        {
            RippleDriver.Trigger(_session.ModelBounds.center, 0.6f, 1.4f);
            SoundHooks.Play(SoundCue.Win);
        }

        // Snap combo: strength of the snap outline, ripple and sound (1 = normal, up to 1.6).
        // SnapCombo sets it from its Snapped handler, which runs just before those effects.
        public float SnapIntensity = 1f;
    }
}
