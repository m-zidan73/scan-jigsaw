using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Wrong-spot wobble. When the player lets go of a piece right by its own slot but turned the
    /// wrong way (so it does not snap), the piece wobbles gently in place for a moment and settles
    /// back to exactly the pose it was dropped in. A short-lived label above it, in the axis colour
    /// (X red, Y green, Z blue), says which allowed axis to turn it around, for example
    /// "Turn around X". Each such drop counts in <see cref="PuzzleSession.WrongDrops"/>.
    /// </summary>
    public sealed class WrongSpotFeedback : MonoBehaviour
    {
        public InteractionController Interaction;
        /// <summary>How long the label stays up (it fades out over the last part).</summary>
        public float LabelSeconds = 1.6f;

        PieceView _piece;           // the piece wobbling now, or null
        Quaternion _rest;           // the pose it was dropped in
        Vector3 _wobbleAxis;
        float _wobbleStart;
        PieceView _labelPiece;
        float _labelStart = -10f;
        Color _labelColor;
        TextMesh _label;
        Material _labelMaterial;
        InteractionController _subscribed;

        /// <summary>The piece wobbling right now (null when none). For tests.</summary>
        public PieceView Wobbling => _piece;
        /// <summary>The label text while it is shown, else null. For tests.</summary>
        public string LabelText => _label != null && _label.gameObject.activeSelf ? _label.text : null;

        void Awake()
        {
            var go = new GameObject("Wrong Spot Label");
            go.transform.SetParent(transform, false);
            _label = go.AddComponent<TextMesh>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 64;
            _label.characterSize = 0.0035f;
            _label.anchor = TextAnchor.LowerCenter;
            _label.alignment = TextAlignment.Center;
            var renderer = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("ScanJigsaw/Overlay"); // drawn on top, like the rotation guide
            if (shader != null)
            {
                _labelMaterial = new Material(shader) { mainTexture = _label.font.material.mainTexture };
                renderer.sharedMaterial = _labelMaterial;
            }
            else renderer.sharedMaterial = _label.font.material;
            renderer.sortingOrder = 3;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
        }

        // Interaction is set just after AddComponent, so hook up the events lazily.
        void Start() => Subscribe();

        void Subscribe()
        {
            if (Interaction == _subscribed) return;
            if (_subscribed != null)
            {
                _subscribed.Released -= OnReleased;
                _subscribed.PickedUp -= OnPickedUp;
            }
            _subscribed = Interaction;
            if (_subscribed != null)
            {
                _subscribed.Released += OnReleased;
                _subscribed.PickedUp += OnPickedUp;
            }
        }

        void OnReleased(PieceView p, bool snapped)
        {
            if (snapped || p == null || p.Placed) return;
            var t = p.transform;
            float distance = Vector3.Distance(t.position, p.SlotPosition);
            float angle = Quaternion.Angle(t.rotation, p.SlotRotation);
            if (!WrongSpot.IsWrongAngle(distance, p.Radius, angle)) return;

            var session = Interaction.Session;
            if (session != null) session.WrongDrops++;
            p.WrongDrops++;

            Settle();
            var axes = RotationRules.Axes(Interaction.Level);
            int off = WrongSpot.OffAxis(t.rotation, p.SlotRotation, axes);
            _piece = p;
            _rest = t.rotation;
            _wobbleStart = Time.time;
            // Wobble around the axis to turn, as a hint; else around the view direction.
            var cam = Camera.main;
            _wobbleAxis = off >= 0 ? axes[off] : cam != null ? cam.transform.forward : Vector3.up;

            if (off >= 0)
            {
                _labelPiece = p;
                _labelStart = Time.time;
                _labelColor = WrongSpot.AxisColor(axes[off]);
                _label.text = WrongSpot.Label(axes[off]);
                _label.gameObject.SetActive(true);
            }
        }

        void OnPickedUp(PieceView p)
        {
            if (p == _piece) Settle(); // back to the dropped pose before the player turns it
        }

        /// <summary>Ends the wobble now, putting the piece back exactly as it was dropped.</summary>
        void Settle()
        {
            if (_piece != null && !_piece.Placed) _piece.transform.rotation = _rest;
            _piece = null;
        }

        void LateUpdate()
        {
            Subscribe();
            if (_piece != null)
            {
                if (_piece.Placed || (Interaction != null && Interaction.Held == _piece)) _piece = null;
                else
                {
                    float k = WrongSpot.WobbleSeconds > 0f ? (Time.time - _wobbleStart) / WrongSpot.WobbleSeconds : 1f;
                    if (k >= 1f) Settle();
                    else _piece.transform.rotation = Quaternion.AngleAxis(WrongSpot.WobbleDegrees(k), _wobbleAxis) * _rest;
                }
            }
            UpdateLabel();
        }

        void UpdateLabel()
        {
            if (!_label.gameObject.activeSelf) return;
            float age = Time.time - _labelStart;
            if (_labelPiece == null || _labelPiece.Placed || age >= LabelSeconds)
            {
                _label.gameObject.SetActive(false);
                _labelPiece = null;
                return;
            }
            var color = _labelColor;
            color.a = Mathf.Clamp01((LabelSeconds - age) / (LabelSeconds * 0.4f)); // fade over the last 40%
            _label.color = color;
            // Higher than the rotation guide's turn label, so the two never overlap.
            float r = Mathf.Max(_labelPiece.Radius * 1.25f, 0.04f);
            _label.transform.position = _labelPiece.transform.position + Vector3.up * (r * 1.9f);
            var cam = Camera.main;
            if (cam != null)
                _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - cam.transform.position, cam.transform.up);
        }

        void OnDestroy()
        {
            if (_subscribed != null)
            {
                _subscribed.Released -= OnReleased;
                _subscribed.PickedUp -= OnPickedUp;
            }
            if (_labelMaterial != null) Destroy(_labelMaterial);
        }
    }
}
