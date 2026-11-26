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
            Session = PuzzleBuilder.Build(_scan, _cut, null, StandTop, StandRadius, Fx, Seed, captureClues: reuseClues == null, rotation: _rotation);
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

        public void Hint()
        {
            if (Session == null || State != FlowState.Playing) return;
            PieceView pick = null;
            int seen = 0;
            foreach (var p in Session.Pieces)
                if (!p.Placed && p != Interaction.Held && UnityEngine.Random.Range(0, ++seen) == 0) pick = p;
            if (pick != null) StartCoroutine(HintRoutine(pick));
        }

        IEnumerator HintRoutine(PieceView p)
        {
            for (float t = 0f; t < 2f && p != null && !p.Placed; t += Time.deltaTime)
            {
                if (p != Interaction.Held) GlowDriver.SetGlow(p.Renderer, 0.6f + 0.6f * Mathf.Sin(t * 10f));
                SlotHighlighter.Set(p, SnapLevel.VeryClose);
                yield return null;
            }
            if (p != null && p != Interaction.Held)
            {
                GlowDriver.SetGlow(p.Renderer, 0f);
                SlotHighlighter.Set(p, SnapLevel.None);
            }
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
    }
}
