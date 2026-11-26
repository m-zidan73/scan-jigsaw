using System;
using System.Collections;
using System.Threading.Tasks;
using ScanJigsaw.Core;
using ScanJigsaw.FX;
using ScanJigsaw.Game;
using ScanJigsaw.Import;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScanJigsaw.UI
{
    public enum FlowState { ScanSelect, Difficulty, Loading, Playing, Won }

    /// <summary>
    /// The game loop: pick a scan, set it up (orientation, piece count, ghost), cut it, play,
    /// win. Owns the one canvas; each screen is a child panel switched on by state.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        public InteractionController Interaction;
        public CameraRig Rig;
        public FxMaterials Fx;
        public Transform StandTop;
        public float StandRadius = 0.7f;
        public int Seed = 1;

        public FlowState State { get; private set; }
        public PuzzleSession Session { get; private set; }

        ScanSelectScreen _select;
        DifficultyScreen _difficulty;
        LoadingScreen _loading;
        Hud _hud;
        WinPanel _win;

        ScanModel _scan;
        CutResult _cut;
        bool _ghost = true;
        RotationLevel _rotation = RotationLevel.Easy;
        int _tidySeed = 100;
        GameObject _preview;

        void Awake()
        {
            var canvas = UiFactory.CreateCanvas("UI", 10).transform;
            _select = ScanSelectScreen.Build(canvas, this);
            _difficulty = DifficultyScreen.Build(canvas, this);
            _loading = LoadingScreen.Build(canvas);
            _hud = Hud.Build(canvas, this);
            _win = WinPanel.Build(canvas, this);
            SetState(FlowState.ScanSelect);
        }

        void Start() => FrameStand();

        void SetState(FlowState s)
        {
            State = s;
            _select.gameObject.SetActive(s == FlowState.ScanSelect);
            _difficulty.gameObject.SetActive(s == FlowState.Difficulty);
            _loading.gameObject.SetActive(s == FlowState.Loading);
            _hud.gameObject.SetActive(s == FlowState.Playing || s == FlowState.Won);
            _win.gameObject.SetActive(false);
        }

        // ---- scan choice and setup -------------------------------------------------------

        public void ChooseScan(string path) => _ = ChooseScanAsync(path);

        async Task ChooseScanAsync(string path)
        {
            _select.SetStatus("Loading scan…");
            try
            {
                await LoadScan(path);
                SetState(FlowState.Difficulty);
                _difficulty.SetMessage("", true);
                ShowPreview();
            }
            catch (Exception e)
            {
                SetState(FlowState.Difficulty);
                _difficulty.SetMessage(e is ScanLoadException ? e.Message : "Couldn't load this scan: " + e.Message, false);
                if (!(e is ScanLoadException)) Debug.LogException(e);
            }
            _select.SetStatus("");
        }

        async Task LoadScan(string path)
        {
            var scan = await ScanLoader.LoadAsync(path, Fx.PieceShader);
            ReleaseScan();
            _scan = scan;
        }

        void ReleaseScan()
        {
            _scan?.Release();
            _scan = null;
            _cut = null;
        }

        public void RotateScan(int axis)
        {
            if (_scan == null) return;
            _scan.Mesh = MeshOps.Rotate90(_scan.Mesh, axis);
            ShowPreview();
        }

        /// <summary>Starts from the setup screen. The ghost shows from the start only on Easy, and never on Hard or with 100 pieces.</summary>
        public void PlayFromDifficulty(int pieceCount, RotationLevel rotation)
        {
            _rotation = rotation;
            _ = StartWithScan(pieceCount, RotationRules.GhostAtStart(rotation, pieceCount));
        }

        /// <summary>Loads a scan from disk and starts a puzzle with it (used by tests and automation).</summary>
        public async Task StartPuzzle(string scanPath, int pieceCount, bool ghostVisible, RotationLevel rotation = RotationLevel.Easy)
        {
            _rotation = rotation;
            await LoadScan(scanPath);
            await StartWithScan(pieceCount, ghostVisible);
        }

        async Task StartWithScan(int pieceCount, bool ghostVisible)
        {
            if (_scan == null) return;
            _ghost = ghostVisible;
            SetState(FlowState.Loading);
            _loading.Set("Cutting pieces…", 0f);
            var settings = new CutSettings { PieceCount = pieceCount, Seed = Seed };
            var progress = new Progress<float>(v => { if (_loading != null) _loading.Set("Cutting pieces…", v); });
            var mesh = _scan.Mesh;
            try
            {
                _cut = await Task.Run(() => PuzzleCutter.Cut(mesh, settings, progress));
                Debug.Log($"[GameFlow] cut {pieceCount} pieces: {_cut.Timings}");
                BuildSession();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                SetState(FlowState.Difficulty);
                _difficulty.SetMessage("Cutting failed: " + e.Message, true);
                ShowPreview();
            }
        }

        void BuildSession(Texture2D[] reuseClues = null, string[] reuseTitles = null)
        {
            if (reuseClues != null && Session != null) Session.OwnsClues = false;
            ClearSession();
            HidePreview();
            Session = PuzzleBuilder.Build(_scan, _cut, null, StandTop, StandRadius, Fx, Seed, captureClues: reuseClues == null, rotation: _rotation,
                toCamera: Rig != null ? -Rig.TargetForward : (Vector3?)null);
            if (reuseClues != null) { Session.Clues = reuseClues; Session.ClueTitles = reuseTitles; }
            Session.GhostVisible = _ghost;
            Session.CompletedEvent += OnCompleted;
            Interaction.Session = Session;
            _hud.Session = Session;
            _hud.Clues.Init(Session.Clues, Session.ClueTitles);
            SetState(FlowState.Playing);
            Interaction.FrameAll();
        }

        // ---- in game ---------------------------------------------------------------------

        public void Restart()
        {
            if (_cut == null) return;
            // Same cut and seed: the same pieces back on the table, and the same clue photos
            // (re-capturing now would also catch the old pieces, which are destroyed only at frame end).
            BuildSession(Session != null ? Session.Clues : null, Session != null ? Session.ClueTitles : null);
        }

        /// <summary>
        /// Gives a hint that gets stronger when pressed again for the same piece (see <see cref="HintLadder"/>):
        /// 1 = the piece glows, 2 = its slot flashes too, 3 = a see-through copy shows the right way
        /// round, sinking into the slot. Each hint adds a time penalty to the timer.
        /// </summary>
        public void Hint()
        {
            if (Session == null || State != FlowState.Playing) return;
            if (_hintSession != Session) { _hints.Reset(); _hintTarget = null; _hintSession = Session; }
            bool targetValid = _hintTarget != null && !_hintTarget.Placed;
            int level = _hints.Press(targetValid, Time.time - _lastHintTime);
            if (level == 1) _hintTarget = PickHintTarget();
            if (_hintTarget == null) { _hints.Reset(); return; }
            _lastHintTime = Time.time;
            Session.AddHint(HintLadder.Penalty(level));
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            EndHintVisual();
            _hintRoutine = StartCoroutine(HintRoutine(_hintTarget, level));
        }

        /// <summary>The held piece if there is one, else a random loose piece.</summary>
        PieceView PickHintTarget()
        {
            var held = Interaction.Held;
            if (held != null && !held.Placed) return held;
            PieceView pick = null;
            int seen = 0;
            foreach (var p in Session.Pieces)
                if (!p.Placed && p != held && UnityEngine.Random.Range(0, ++seen) == 0) pick = p;
            return pick;
        }

        IEnumerator HintRoutine(PieceView p, int level)
        {
            _hintShown = p;
            _hintShownLevel = level;
            if (_hud.HintLabel != null) _hud.HintLabel.text = HintLadder.Label(level);
            if (level >= 3) CreateRotationCopy(p);
            float lift = p.Radius * 2.5f;
            for (float t = 0f; t < HintLadder.ShowSeconds && p != null && !p.Placed; t += Time.deltaTime)
            {
                GlowDriver.SetGlow(p.Renderer, 0.6f + 0.6f * Mathf.Sin(t * 10f));
                if (level >= 2) SlotHighlighter.Set(p, SnapLevel.VeryClose);
                if (_hintCopy != null)
                {
                    // Sinks from above the slot into it over the first 70%, then rests there.
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (HintLadder.ShowSeconds * 0.7f)));
                    _hintCopy.transform.SetPositionAndRotation(p.SlotPosition + Vector3.up * lift * (1f - k), p.SlotRotation);
                }
                yield return null;
            }
            EndHintVisual();
            _hintRoutine = null;
        }

        public void Tidy()
        {
            if (Session == null || State != FlowState.Playing) return;
            foreach (var (piece, pos, rot) in PuzzleBuilder.ScatterPoses(Session, ++_tidySeed, keepRotation: true))
                if (piece != Interaction.Held) Interaction.StartGlide(piece.transform, pos, rot, 0.4f, null);
        }

        void OnCompleted() => StartCoroutine(WinRoutine());

        IEnumerator WinRoutine()
        {
            yield return new WaitForSeconds(1.2f);
            if (Session == null) yield break;
            SetState(FlowState.Won);
            _win.Show(Session.ElapsedSeconds, Session.Total);
            Rig.BeginOrbit(Session.ModelBounds.center);
            Rig.EndOrbit(); // keep the centre, hide the marker
        }

        public void PlayAgain()
        {
            ClearSession();
            SetState(FlowState.Difficulty);
            _difficulty.SetMessage("", _scan != null);
            ShowPreview();
        }

        public void BackToMenu()
        {
            ClearSession();
            HidePreview();
            ReleaseScan();
            SetState(FlowState.ScanSelect);
            FrameStand();
        }

        void ClearSession()
        {
            if (Interaction != null)
            {
                Interaction.DropHeld();
                Interaction.Session = null;
            }
            if (Session != null)
            {
                Session.CompletedEvent -= OnCompleted;
                Destroy(Session.gameObject);
                Session = null;
            }
            if (_hud != null) _hud.Session = null;
        }

        void Update()
        {
            if (State == FlowState.Difficulty && _preview != null)
                _preview.transform.Rotate(0f, 72f * Time.deltaTime, 0f, Space.World); // 0.2 turns per second
            if (State == FlowState.Won)
                Rig.Orbit(new Vector2(10f * Time.deltaTime / Mathf.Max(Rig.Sensitivity, 1e-3f), 0f));
#if UNITY_EDITOR
            var kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame && State == FlowState.Playing && Session != null)
                DevShortcuts.PlaceAllBut(Session, 5);
#endif
        }

        // ---- preview on the stand -----------------------------------------------------------

        void ShowPreview()
        {
            HidePreview();
            if (_scan == null) return;
            _preview = new GameObject("Scan Preview");
            _preview.transform.position = StandTop.position;
            _preview.AddComponent<MeshFilter>().sharedMesh = _scan.Mesh.ToMesh("scan preview");
            _preview.AddComponent<MeshRenderer>().sharedMaterials = _scan.Materials;
            FrameStand();
        }

        void HidePreview()
        {
            if (_preview != null)
            {
                Destroy(_preview.GetComponent<MeshFilter>().sharedMesh);
                Destroy(_preview);
            }
            _preview = null;
        }

        void FrameStand()
        {
            if (Rig == null || StandTop == null) return;
            Rig.Frame(new Bounds(StandTop.position + Vector3.up * 0.45f, new Vector3(1.4f, 1.1f, 1.4f)));
        }

        // ---- Hint levels: state, the level-3 rotation copy and its clean-up ----------------

        /// <summary>Name of the temporary see-through copy shown by a level-3 hint.</summary>
        public const string RotationHintName = "Hint Rotation Copy";

        /// <summary>Current hint level (0 before the first hint of this puzzle).</summary>
        public int HintLevel => _hints.Level;
        /// <summary>The piece the hints are about.</summary>
        public PieceView HintTarget => _hintTarget;

        static readonly int VisibleId = Shader.PropertyToID("_Visible");
        static readonly int HighlightId = Shader.PropertyToID("_Highlight");

        readonly HintLadder _hints = new();
        PuzzleSession _hintSession;
        PieceView _hintTarget, _hintShown;
        int _hintShownLevel;
        float _lastHintTime;
        Coroutine _hintRoutine;
        GameObject _hintCopy;
        Material _hintCopyMaterial;

        /// <summary>A see-through, glowing copy of the piece in its correct rotation (uses the ghost look).</summary>
        void CreateRotationCopy(PieceView p)
        {
            if (Session == null || Session.GhostMaterial == null) return;
            var source = p.GhostRenderer != null ? p.GhostRenderer.GetComponent<MeshFilter>() : p.GetComponent<MeshFilter>();
            if (source == null || source.sharedMesh == null) return;
            _hintCopy = new GameObject(RotationHintName) { layer = 2 }; // Ignore Raycast; it has no collider anyway
            _hintCopy.transform.SetParent(Session.transform, true);
            _hintCopy.transform.SetPositionAndRotation(p.SlotPosition + Vector3.up * p.Radius * 2.5f, p.SlotRotation);
            _hintCopy.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh; // shared, so not destroyed here
            var mr = _hintCopy.AddComponent<MeshRenderer>();
            _hintCopyMaterial = new Material(Session.GhostMaterial) { name = "Hint Copy" };
            _hintCopyMaterial.SetFloat(VisibleId, 1f); // shows even when the ghost model is hidden
            _hintCopyMaterial.SetFloat(HighlightId, 2f);
            mr.sharedMaterial = _hintCopyMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>Turns off the glow and slot flash and destroys the rotation copy and its material.</summary>
        void EndHintVisual()
        {
            var p = _hintShown;
            if (p != null)
            {
                bool held = Interaction != null && p == Interaction.Held;
                GlowDriver.SetGlow(p.Renderer, held ? 0.6f : 0f); // a held piece keeps its pick-up glow
                if (_hintShownLevel >= 2 && !held && !p.Placed) SlotHighlighter.Set(p, SnapLevel.None);
            }
            _hintShown = null;
            if (_hintCopy != null) Destroy(_hintCopy);
            if (_hintCopyMaterial != null) Destroy(_hintCopyMaterial);
            _hintCopy = null;
            _hintCopyMaterial = null;
            if (_hud != null && _hud.HintLabel != null) _hud.HintLabel.text = HintLadder.Label(0);
        }

        void OnDestroy() => EndHintVisual();
    }
}
