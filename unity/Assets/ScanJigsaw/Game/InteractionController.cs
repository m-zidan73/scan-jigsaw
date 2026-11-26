using System;
using System.Collections.Generic;
using ScanJigsaw.FX;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Turns mouse and keyboard input into camera moves and piece handling.
    /// LMB on a piece: drag it (or click to carry it); LMB elsewhere: pan.
    /// RMB: turn the held piece in 15° steps around the active axis, or orbit around the point under the cursor.
    /// MMB: switch the active axis (the difficulty sets how many there are). Q/E: one step either way.
    /// Scroll: glide toward the point under the cursor.
    /// A held piece rides on whatever is under the cursor (ghost, placed pieces, table).
    /// </summary>
    public sealed class InteractionController : MonoBehaviour
    {
        public CameraRig Rig;
        /// <summary>Drag distance for one 15° step.</summary>
        public float PixelsPerStep = 40f;
        /// <summary>How long a step takes to ease in.</summary>
        public float StepSeconds = 0.08f;
        /// <summary>Cursor travel over which a picked piece eases from where it lay onto the cursor.</summary>
        public float GrabBlendPixels = 120f;
        public float FollowSharpness = 18f;

        PuzzleSession _session;

        public PuzzleSession Session
        {
            get => _session;
            set
            {
                if (_session == value) return;
                _session = value;
                _vertexCache.Clear();
                _glides.Clear();
                _hovered = null;
            }
        }
        public PieceView Held { get; private set; }
        public InteractionState State => _sm.State;

        public RotationLevel Level => Session != null ? Session.Rotation : RotationLevel.Easy;

        /// <summary>Index into <see cref="RotationRules.Axes"/> of the axis the held piece turns around.</summary>
        public int ActiveAxis { get; private set; }

        /// <summary>Degrees turned around the active axis since the turn began (for the guide).</summary>
        public float TurnedDegrees { get; private set; }

        /// <summary>True while turning, or within a second of the last step (shows the guide's arc and label).</summary>
        public bool RecentlyTurned => Held != null && (_sm.State == InteractionState.RotatingHeld || Time.time - _lastStepTime < 1f);

        /// <summary>Where the held piece is heading this frame (before any magnet pull).</summary>
        public Vector3 HeldTarget { get; private set; }

        public event Action<PieceView> PickedUp;
        public event Action<PieceView, bool> Released;

        /// <summary>The held piece was turned by this many 15° steps (either sign).</summary>
        public event Action<int> Turned;

        /// <summary>The player switched the axis the held piece turns around (new axis index).</summary>
        public event Action<int> AxisChanged;

        /// <summary>True while a piece follows the cursor after a quick click (no button held).</summary>
        public bool IsCarrying => _sm.State == InteractionState.Carrying;

        /// <summary>Set by the snap system: returns true if it took the piece into its slot.</summary>
        public Func<PieceView, bool> TryReleaseIntoSlot;

        /// <summary>Set by the snap system while it pulls the held piece toward its slot.</summary>
        public bool MagnetActive { get; set; }

        readonly InteractionStateMachine _sm = new();
        readonly Dictionary<PieceView, Vector3[]> _vertexCache = new();
        readonly List<Glide> _glides = new();
        float _pressTime;
        Vector2 _pressPos;
        Vector2 _rotateCursor;
        float _dragPixels;
        Vector3 _grabOffset;
        Vector2 _grabScreen;
        float _grabTravel;
        float _lastStepTime = -10f;
        bool _turning;
        Quaternion _turnFrom, _turnTo;
        float _turnStart;
        PieceView _hovered;
        LineRenderer _dropLine;

        struct Glide
        {
            public Transform T;
            public Vector3 FromPos, ToPos;
            public Quaternion FromRot, ToRot;
            public float Start, Duration;
            public Action Done;
        }

        Camera Cam => Rig != null ? Rig.Camera : Camera.main;
        bool PuzzleActive => Session != null && !Session.Paused && !Session.Completed;

        void Awake()
        {
            // Pieces are open surfaces: rays must hit them from behind too.
            Physics.queriesHitBackfaces = true;
            _dropLine = MakeLine("Drop Line", 2);
            gameObject.AddComponent<RotationGuide>().Interaction = this;
            gameObject.AddComponent<DropShadow>().Interaction = this;
            gameObject.AddComponent<WrongSpotFeedback>().Interaction = this;
            gameObject.AddComponent<SnapCombo>().Interaction = this;
            gameObject.AddComponent<SoundPlayer>();
            SceneDressing.ApplyToScene(Cam, this); // sky, wood grain, key light as sun, fill light that follows the pieces' fronts
        }

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            UpdateGlides();
            UpdateTurn();
            if (Held != null) Held.HoldSeconds += Time.deltaTime;
            if (mouse == null || Cam == null) return;

            var pos = mouse.position.ReadValue();
            var delta = mouse.delta.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f && !overUi) Rig.ZoomAt(PointUnderCursor(pos), Mathf.Sign(scroll));

            if (mouse.leftButton.wasPressedThisFrame && !overUi) OnLeftDown(pos);
            if (mouse.leftButton.wasReleasedThisFrame) OnLeftUp(pos);
            if (mouse.rightButton.wasPressedThisFrame && !overUi) OnRightDown(pos);
            if (mouse.rightButton.wasReleasedThisFrame) OnRightUp();
            if (KeyBindings.WasPressed(GameAction.DropPiece) && _sm.IsHolding) Transition(_sm.Escape());
            if (KeyBindings.WasPressed(GameAction.SwitchAxis) && Held != null) SelectAxis(RotationRules.NextAxis(Level, ActiveAxis));

            switch (_sm.State)
            {
                case InteractionState.Panning: Rig.Pan(delta); break;
                case InteractionState.Orbiting: Rig.Orbit(delta); break;
                case InteractionState.RotatingHeld: RotateHeld(delta); break;
                case InteractionState.Dragging:
                case InteractionState.Carrying: MoveHeld(pos); break;
            }

            if (Held != null && kb != null)
            {
                if (KeyBindings.WasPressed(GameAction.TurnLeft)) Step(-1);
                if (KeyBindings.WasPressed(GameAction.TurnRight)) Step(1);
            }
            if (KeyBindings.WasPressed(GameAction.FrameAll)) FrameAll();

            UpdateHover(pos, overUi);
            UpdateDropGuide();
        }

        // ---- input events ------------------------------------------------------------------

        void OnLeftDown(Vector2 pos)
        {
            _pressTime = Time.unscaledTime;
            _pressPos = pos;
            var ray = Cam.ScreenPointToRay(pos);
            PressTarget target = PressTarget.Nothing;
            PieceView piece = null;
            if (PuzzleActive && Physics.Raycast(ray, out var pickHit, 100f, Layers.PickMask))
            {
                piece = pickHit.collider.GetComponent<PieceView>();
                if (piece != null && !piece.Placed && !IsGliding(piece.transform)) target = PressTarget.LoosePiece;
            }
            float panDepth = Vector3.Distance(Cam.transform.position, Rig.Pivot);
            if (target != PressTarget.LoosePiece && Physics.Raycast(ray, out var hit, 100f, Layers.RideMask | Layers.PickMask))
            {
                target = PressTarget.Surface;
                panDepth = hit.distance;
            }

            var before = _sm.State;
            var after = _sm.LeftDown(target);
            if (after == InteractionState.Dragging) PickUp(piece, pos);
            else if (after == InteractionState.Panning) Rig.BeginPan(panDepth);
            Transition(after, before);
        }

        void OnLeftUp(Vector2 pos)
        {
            var before = _sm.State;
            Transition(_sm.LeftUp(Time.unscaledTime - _pressTime, (pos - _pressPos).magnitude), before);
        }

        void OnRightDown(Vector2 pos)
        {
            var before = _sm.State;
            var after = _sm.RightDown();
            if (after == InteractionState.Orbiting) Rig.BeginOrbit(ChooseOrbitPivot(pos));
            else if (after == InteractionState.RotatingHeld && before != InteractionState.RotatingHeld)
            {
                _rotateCursor = pos;
                _dragPixels = 0f;
                TurnedDegrees = 0f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void OnRightUp()
        {
            var before = _sm.State;
            var after = _sm.RightUp();
            if (before == InteractionState.Orbiting) Rig.EndOrbit();
            Transition(after, before);
        }

        /// <summary>Reacts to a state change: restores the cursor after rotating and drops the piece when holding ends.</summary>
        void Transition(InteractionState after, InteractionState? beforeOpt = null)
        {
            var before = beforeOpt ?? InteractionState.RotatingHeld;
            if (before == InteractionState.RotatingHeld && after != InteractionState.RotatingHeld && Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Mouse.current?.WarpCursorPosition(_rotateCursor);
            }
            if (Held != null && after == InteractionState.Idle) Release();
            if (Rig != null && after != InteractionState.Orbiting) Rig.EndOrbit();
        }

        // ---- holding -----------------------------------------------------------------------

        void PickUp(PieceView p) => PickUp(p, Cam != null ? (Vector2)Cam.WorldToScreenPoint(p.transform.position) : Vector2.zero);

        void PickUp(PieceView p, Vector2 screen)
        {
            Held = p;
            p.gameObject.layer = Layers.Held;
            HeldTarget = p.transform.position + Vector3.up * 0.03f;
            if (p.FirstPickTime < 0f) p.FirstPickTime = Time.time;
            // Lift in place: remember how far the piece is from the surface point under the cursor,
            // and fade that offset out as the cursor moves (otherwise the piece jumps to the
            // table or ghost behind it the moment it is pressed).
            _grabScreen = screen;
            _grabTravel = 0f;
            _grabOffset = Vector3.zero;
            if (RideTarget(screen, out var under)) _grabOffset = HeldTarget - under;
            if (ActiveAxis >= RotationRules.Axes(Level).Length) ActiveAxis = 0;
            TurnedDegrees = 0f;
            _turning = false;
            GlowDriver.SetGlow(p.Renderer, 0.6f);
            SoundHooks.Play(SoundCue.Pick);
            PickedUp?.Invoke(p);
        }

        void MoveHeld(Vector2 pos)
        {
            if (Held == null) return;
            if (RideTarget(pos, out var target))
            {
                _grabTravel = Mathf.Max(_grabTravel, (pos - _grabScreen).magnitude);
                HeldTarget = target + _grabOffset * SurfaceRide.GrabBlend(_grabTravel, GrabBlendPixels);
            }
            if (!MagnetActive)
                Held.transform.position = CameraMath.Damp(Held.transform.position, HeldTarget, FollowSharpness, Time.deltaTime);
        }

        /// <summary>Where the held piece would ride for the cursor at <paramref name="pos"/>: on the surface under it, else the table plane.</summary>
        bool RideTarget(Vector2 pos, out Vector3 target)
        {
            target = default;
            if (Held == null || Cam == null) return false;
            var ray = Cam.ScreenPointToRay(pos);
            var verts = Vertices(Held);
            var rot = Held.transform.rotation;
            if (Physics.Raycast(ray, out var hit, 100f, Layers.RideMask))
            {
                target = SurfaceRide.Target(hit.point, hit.normal,
                    SurfaceRide.Clearance(hit.collider.gameObject.layer, SurfaceRide.ExtentAlong(verts, rot, hit.normal)), SurfaceRide.Hover);
                return true;
            }
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float enter))
            {
                target = SurfaceRide.Target(ray.GetPoint(enter), Vector3.up, SurfaceRide.ExtentAlong(verts, rot, Vector3.up), SurfaceRide.Hover);
                return true;
            }
            return false;
        }

        /// <summary>Right-drag: horizontal drag turns around Y and Z, vertical drag tips around X.</summary>
        void RotateHeld(Vector2 delta)
        {
            if (Held == null) return;
            var axis = RotationRules.Axes(Level)[ActiveAxis];
            _dragPixels += axis == Vector3.right ? -delta.y : delta.x;
            int steps = RotationRules.TakeSteps(ref _dragPixels, PixelsPerStep);
            if (steps != 0) Step(steps);
        }

        public void SelectAxis(int index)
        {
            int before = ActiveAxis;
            ActiveAxis = Mathf.Clamp(index, 0, RotationRules.Axes(Level).Length - 1);
            TurnedDegrees = 0f;
            _dragPixels = 0f;
            if (ActiveAxis != before) AxisChanged?.Invoke(ActiveAxis);
        }

        /// <summary>Turns the held piece by whole 15° steps around the active axis, eased over <see cref="StepSeconds"/>.</summary>
        public void Step(int steps)
        {
            if (Held == null || steps == 0) return;
            var t = Held.transform;
            var axis = RotationRules.Axes(Level)[ActiveAxis];
            float degrees = steps * RotationRules.StepDegrees;
            _turnTo = Quaternion.AngleAxis(degrees, axis) * (_turning ? _turnTo : t.rotation);
            _turnFrom = t.rotation;
            _turnStart = Time.time;
            _turning = true;
            _lastStepTime = Time.time;
            TurnedDegrees += degrees;
            Turned?.Invoke(steps);
        }

        void UpdateTurn()
        {
            if (!_turning) return;
            if (Held == null) { _turning = false; return; }
            float k = StepSeconds > 0f ? Mathf.Clamp01((Time.time - _turnStart) / StepSeconds) : 1f;
            Held.transform.rotation = Quaternion.Slerp(_turnFrom, _turnTo, 1f - (1f - k) * (1f - k));
            if (k >= 1f) _turning = false;
        }

        /// <summary>Lets go of the held piece: into its slot if the snap system takes it, else right where it is.</summary>
        void Release()
        {
            var p = Held;
            Held = null;
            MagnetActive = false;
            GlowDriver.SetGlow(p.Renderer, 0f);
            if (TryReleaseIntoSlot != null && TryReleaseIntoSlot(p))
            {
                Released?.Invoke(p, true);
                return;
            }
            p.gameObject.layer = Layers.Loose;
            SoundHooks.Play(SoundCue.Drop);
            Released?.Invoke(p, false);
        }

        /// <summary>Picks up a loose piece as if it were pressed on (used by tests and automation).</summary>
        public void BeginHold(PieceView p)
        {
            if (p == null || p.Placed || _sm.IsHolding) return;
            var before = _sm.State;
            var after = _sm.LeftDown(PressTarget.LoosePiece);
            if (after == InteractionState.Dragging) PickUp(p);
            Transition(after, before);
        }

        /// <summary>Picks up <paramref name="p"/> as if pressed at <paramref name="screen"/> (tests and automation).</summary>
        public void BeginHold(PieceView p, Vector2 screen)
        {
            if (p == null || p.Placed || _sm.IsHolding) return;
            var before = _sm.State;
            var after = _sm.LeftDown(PressTarget.LoosePiece);
            if (after == InteractionState.Dragging) PickUp(p, screen);
            Transition(after, before);
        }

        /// <summary>Moves the held piece as if the cursor were at <paramref name="screen"/> (tests and automation).</summary>
        public void DragTo(Vector2 screen) => MoveHeld(screen);

        /// <summary>Lets go of the held piece right now (the snap system calls this at the lock distance).</summary>
        public void DropHeld()
        {
            if (_sm.IsHolding) Transition(_sm.Escape());
        }

        public void FrameAll()
        {
            if (Session == null) return;
            var b = Session.ModelBounds;
            foreach (var p in Session.Pieces) b.Encapsulate(p.Renderer.bounds);
            Rig.Frame(b);
        }

        // ---- helpers -------------------------------------------------------------------------

        Vector3 PointUnderCursor(Vector2 pos)
        {
            var ray = Cam.ScreenPointToRay(pos);
            if (Physics.Raycast(ray, out var hit, 100f, Layers.RideMask | Layers.PickMask)) return hit.point;
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float enter) && enter < 50f) return ray.GetPoint(enter);
            return Rig.Pivot;
        }

        Vector3 ChooseOrbitPivot(Vector2 pos)
        {
            var ray = Cam.ScreenPointToRay(pos);
            bool hit = Physics.Raycast(ray, out var h, 100f, Layers.RideMask | Layers.PickMask);
            bool modelOnScreen = false;
            Vector3 modelCenter = Vector3.zero, nearest = Vector3.zero;
            bool hasNearest = false;
            if (Session != null)
            {
                modelCenter = Session.ModelBounds.center;
                var vp = Cam.WorldToViewportPoint(modelCenter);
                modelOnScreen = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                float best = float.MaxValue;
                foreach (var p in Session.Pieces)
                {
                    if (p.Placed) continue;
                    var v = Cam.WorldToViewportPoint(p.transform.position);
                    if (v.z <= 0f) continue;
                    float d = (new Vector2(v.x, v.y) - new Vector2(0.5f, 0.5f)).sqrMagnitude;
                    if (d < best) { best = d; nearest = p.transform.position; hasNearest = true; }
                }
            }
            return CameraMath.ChoosePivot(hit, hit ? h.point : Vector3.zero, modelOnScreen, modelCenter, hasNearest, nearest, Rig.Pivot);
        }

        void UpdateHover(Vector2 pos, bool overUi)
        {
            PieceView now = null;
            if (_sm.State == InteractionState.Idle && PuzzleActive && !overUi
                && Physics.Raycast(Cam.ScreenPointToRay(pos), out var hit, 100f, Layers.PickMask))
                now = hit.collider.GetComponent<PieceView>();
            if (now == _hovered) return;
            if (_hovered != null && _hovered != Held) GlowDriver.SetGlow(_hovered.Renderer, 0f);
            _hovered = now;
            if (_hovered != null) GlowDriver.SetGlow(_hovered.Renderer, 0.25f);
        }

        void UpdateDropGuide()
        {
            bool show = Held != null;
            _dropLine.enabled = show;
            if (!show) return;
            var p = Held.transform.position;
            float floor = 0f;
            if (Physics.Raycast(p, Vector3.down, out var hit, 5f, Layers.RideMask)) floor = hit.point.y;
            _dropLine.SetPosition(0, p);
            _dropLine.SetPosition(1, new Vector3(p.x, floor + 0.002f, p.z));
        }

        Vector3[] Vertices(PieceView p)
        {
            if (!_vertexCache.TryGetValue(p, out var v))
                _vertexCache[p] = v = p.GetComponent<MeshFilter>().sharedMesh.vertices;
            return v;
        }

        public float Footprint(PieceView p)
        {
            float r = 0f;
            foreach (var v in Vertices(p)) r = Mathf.Max(r, new Vector2(v.x, v.z).magnitude);
            return r;
        }

        /// <summary>Glides a transform to a pose. A running glide that has a completion (a snap) is never replaced.</summary>
        public bool StartGlide(Transform t, Vector3 toPos, Quaternion toRot, float duration, Action done)
        {
            if (_glides.Exists(g => g.T == t && g.Done != null)) return false;
            _glides.RemoveAll(g => g.T == t);
            _glides.Add(new Glide { T = t, FromPos = t.position, ToPos = toPos, FromRot = t.rotation, ToRot = toRot, Start = Time.time, Duration = duration, Done = done });
            return true;
        }

        bool IsGliding(Transform t) => _glides.Exists(g => g.T == t);

        void UpdateGlides()
        {
            for (int i = _glides.Count - 1; i >= 0; i--)
            {
                var g = _glides[i];
                if (g.T == null) { _glides.RemoveAt(i); continue; }
                float k = g.Duration > 0f ? Mathf.Clamp01((Time.time - g.Start) / g.Duration) : 1f;
                float e = 1f - Mathf.Pow(1f - k, 3f); // ease-out cubic
                g.T.SetPositionAndRotation(Vector3.LerpUnclamped(g.FromPos, g.ToPos, e), Quaternion.SlerpUnclamped(g.FromRot, g.ToRot, e));
                if (k >= 1f)
                {
                    _glides.RemoveAt(i);
                    g.Done?.Invoke();
                }
            }
        }

        LineRenderer MakeLine(string name, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = points;
            lr.widthMultiplier = 0.004f;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null) lr.sharedMaterial = new Material(shader);
            lr.startColor = lr.endColor = new Color(1f, 0.85f, 0.55f, 0.8f);
            lr.enabled = false;
            return lr;
        }
    }
}
