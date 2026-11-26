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

        /// <summary>Draw a fresh cut seed for every new game and restart (off keeps <see cref="Seed"/>, for tests).</summary>
        public bool RandomCuts = true;

        public FlowState State { get; private set; }
        public PuzzleSession Session { get; private set; }

        ScanSelectScreen _select;
        DifficultyScreen _difficulty;
        LoadingScreen _loading;
        Hud _hud;
        WinPanel _win;
        SettingsScreen _settings;
        TutorialOverlay _tutorial;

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
            _settings = SettingsScreen.Build(canvas);
            _tutorial = TutorialOverlay.Build(canvas, this);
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
            if (s != FlowState.Playing && s != FlowState.Loading && _tutorial != null && !IsTutorial) _tutorial.Hide();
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
            _scanPath = path;
            _orientation.Clear();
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
            _orientation.Add(axis);
            ShowPreview();
        }

        /// <summary>Starts from the setup screen. The ghost shows from the start only on Easy, and never on Hard or with 100 pieces.</summary>
        public void PlayFromDifficulty(int pieceCount, RotationLevel rotation)
        {
            _rotation = rotation;
            if (RandomCuts) Seed = CutSeeds.Next(Seed);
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
            Session.Tutorial = IsTutorial;
            Debug.Log($"[GameFlow] seed {Seed}: {Session.EdgePieceIds.Count} open-edge pieces, floor {(Session.HasFloor ? Session.FloorRimIds.Count + " rim pieces" : "none")}, starters [{string.Join(", ", Session.StarterIds)}]");
            Session.CompletedEvent += OnCompleted;
            Session.PiecePlaced += OnPiecePlacedSave;
            Interaction.Session = Session;
            _hud.Session = Session;
            _hud.Clues.Init(Session.Clues, Session.ClueTitles);
            SetState(FlowState.Playing);
            Interaction.FrameAll();
            if (IsTutorial) _tutorial.Begin(Session, Interaction, Rig);
            else if (Session.StarterIds.Count > 0) _hud.Toast("Start here: the glowing pieces at the front go at the bottom", StarterMarks.GlowSeconds);
        }

        // ---- in game ---------------------------------------------------------------------

        public void Restart() => _ = RestartAsync();

        /// <summary>
        /// Starts the puzzle over with a fresh cut (new seed), so the same scan comes apart along
        /// new lines. The clue photos are kept: the finished model looks the same, and
        /// re-capturing now would also catch the old pieces, which are destroyed only at frame end.
        /// </summary>
        public async Task RestartAsync()
        {
            if (_cut == null || _scan == null) return;
            var clues = Session != null ? Session.Clues : null;
            var titles = Session != null ? Session.ClueTitles : null;
            if (!RandomCuts || IsTutorial)
            {
                BuildSession(clues, titles);
                return;
            }
            if (Interaction != null) { Interaction.DropHeld(); Interaction.Session = null; } // nothing to pick up while cutting
            int pieceCount = Session != null ? Session.Total : _cut.Pieces.Count;
            int seed = CutSeeds.Next(Seed);
            SetState(FlowState.Loading);
            _loading.Set("Cutting new pieces…", 0f);
            var settings = new CutSettings { PieceCount = pieceCount, Seed = seed };
            var progress = new Progress<float>(v => { if (_loading != null) _loading.Set("Cutting new pieces…", v); });
            var mesh = _scan.Mesh;
            try
            {
                var cut = await Task.Run(() => PuzzleCutter.Cut(mesh, settings, progress));
                if (this == null) return;
                _cut = cut;
                Seed = seed;
                BuildSession(clues, titles);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Interaction != null) Interaction.Session = Session;
                SetState(FlowState.Playing); // keep the puzzle that was there
            }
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

        /// <summary>
        /// Lines the loose pieces up in rows in front of the stand, on the camera's side, so all of
        /// them are in view, and turns each one so its textured front faces the current view (still
        /// on the 15° grid of the allowed axes). Too many to fit in front: spread all round instead.
        /// </summary>
        public void Tidy()
        {
            if (Session == null || State != FlowState.Playing) return;
            if (Rig != null) Session.ToCamera = -Rig.TargetForward;
            foreach (var (piece, pos, rot) in PuzzleBuilder.ScatterPoses(Session, ++_tidySeed, keepRotation: false, inFront: true))
                if (piece != Interaction.Held) Interaction.StartGlide(piece.transform, pos, rot, 0.4f, null);
        }

        /// <summary>
        /// Edges button: the same third or so of the scan's edge pieces (see <see cref="EdgeHelp"/>)
        /// glow for a few seconds, if they're still loose. The rest of the edge is up to the player.
        /// </summary>
        public void ShowEdges()
        {
            if (Session == null || State != FlowState.Playing || Session.EdgeHintIds.Count == 0) return;
            var chosen = EdgeHelp.Choose(Session.EdgeHintIds, Seed);
            var pieces = new System.Collections.Generic.List<PieceView>();
            foreach (var p in Session.Pieces)
                if (!p.Placed && chosen.Contains(p.Id)) pieces.Add(p);
            if (_edgeRoutine != null) StopCoroutine(_edgeRoutine);
            _edgeRoutine = StartCoroutine(EdgeRoutine(pieces));
        }

        /// <summary>Pieces the Edges button is lighting up right now (for tests).</summary>
        public System.Collections.Generic.IReadOnlyList<PieceView> ShownEdges => _shownEdges;

        System.Collections.Generic.List<PieceView> _shownEdges = new();
        Coroutine _edgeRoutine;

        IEnumerator EdgeRoutine(System.Collections.Generic.List<PieceView> pieces)
        {
            _shownEdges = pieces;
            for (float t = 0f; t < EdgeHelp.ShowSeconds; t += Time.deltaTime)
            {
                foreach (var p in pieces)
                    if (p != null && !p.Placed && p != Interaction.Held) GlowDriver.SetGlow(p.Renderer, 0.5f + 0.5f * Mathf.Sin(t * 6f));
                yield return null;
            }
            foreach (var p in pieces)
                if (p != null && !p.Placed && p != Interaction.Held) GlowDriver.SetGlow(p.Renderer, 0f);
            _shownEdges = new System.Collections.Generic.List<PieceView>();
            _edgeRoutine = null;
        }

        void OnCompleted()
        {
            if (IsTutorial) return; // the overlay shows its own end card; the real save stays
            SaveStore.Delete(); // a finished puzzle has nothing to resume
            StartCoroutine(WinRoutine());
        }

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
            SaveNow();
            IsTutorial = false;
            if (_tutorial != null) _tutorial.Hide();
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
                Session.PiecePlaced -= OnPiecePlacedSave;
                Destroy(Session.gameObject);
                Session = null;
            }
            if (_hud != null) _hud.Session = null;
        }

        void Update()
        {
            if (State == FlowState.Difficulty && _preview != null)
                _preview.transform.Rotate(0f, 72f * Time.deltaTime, 0f, Space.World); // 0.2 turns per second
            if (State == FlowState.Playing && Time.unscaledTime >= _nextAutosave)
            {
                _nextAutosave = Time.unscaledTime + AutosaveSeconds;
                SaveNow();
            }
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

        void OnDestroy()
        {
            SaveNow(); // leaving Play mode keeps the puzzle
            EndHintVisual();
        }

        void OnApplicationQuit() => SaveNow();

        // ---- tutorial ---------------------------------------------------------------------------

        public const int TutorialPieces = 8;
        public const int TutorialSeed = 7;

        /// <summary>True while the practice puzzle runs.</summary>
        public bool IsTutorial { get; private set; }

        /// <summary>The overlay that walks the player through the practice puzzle.</summary>
        public TutorialOverlay Tutorial => _tutorial;

        /// <summary>
        /// The practice puzzle: the marble bust in 8 pieces, the same cut every time, X and Y axes
        /// (so switching axis can be taught), ghost on. Not saved; the player's saved puzzle stays.
        /// </summary>
        public void StartTutorial() => _ = StartTutorialAsync();

        public async Task StartTutorialAsync()
        {
            TutorialProgress.MarkSeen();
            string path = null;
            foreach (var s in ScanLibrary.ListSamples())
                if (path == null || s.Contains("marble")) path = s;
            if (path == null) { _select.SetStatus("No practice scan found."); return; }
            SaveNow();
            _select.SetStatus("Loading the practice puzzle…");
            try
            {
                IsTutorial = true;
                Seed = TutorialSeed;
                _rotation = RotationLevel.Medium;
                await LoadScan(path);
                HidePreview();
                await StartWithScan(TutorialPieces, ghostVisible: true);
                if (Session == null) IsTutorial = false;
            }
            catch (Exception e)
            {
                IsTutorial = false;
                Debug.LogException(e);
                SetState(FlowState.ScanSelect);
                _select.SetStatus("Couldn't start the tutorial: " + e.Message);
                return;
            }
            _select.SetStatus("");
        }

        /// <summary>Leaves the practice puzzle (Skip, or done) for the scan list.</summary>
        public void EndTutorial() => BackToMenu();

        // ---- controls and save / resume ------------------------------------------------------

        public void OpenSettings() => _settings.Open();

        const float AutosaveSeconds = 10f;
        float _nextAutosave;
        string _scanPath;
        readonly System.Collections.Generic.List<int> _orientation = new();

        void OnPiecePlacedSave(PieceView p, Vector3 contact) => SaveNow();

        /// <summary>Writes the puzzle in progress to the save slot (nothing when no puzzle is being played).</summary>
        public void SaveNow()
        {
            if (Session == null || State != FlowState.Playing || Session.Completed || Session.Tutorial || IsTutorial || string.IsNullOrEmpty(_scanPath)) return;
            try { SaveStore.Write(Snapshot()); }
            catch (Exception e) { Debug.LogWarning("[Save] couldn't write the save: " + e.Message); } // e.g. pieces already gone while Play mode ends
        }

        SaveData Snapshot()
        {
            var data = new SaveData
            {
                ScanPath = _scanPath,
                Rotations = new System.Collections.Generic.List<int>(_orientation),
                PieceCount = Session.Total,
                Level = (int)Session.Rotation,
                Seed = Seed,
                ElapsedSeconds = Session.ElapsedSeconds,
                HintsUsed = Session.HintsUsed,
                HintPenaltySeconds = Session.HintPenaltySeconds,
                WrongDrops = Session.WrongDrops,
                BestStreak = Session.BestStreak,
                GhostVisible = Session.GhostVisible,
            };
            foreach (var p in Session.Pieces)
            {
                if (p.Placed) data.PlacedIds.Add(p.Id);
                else data.Loose.Add(new SaveData.PiecePose { Id = p.Id, Position = p.transform.position, Rotation = p.transform.rotation });
            }
            return data;
        }

        /// <summary>Continue button: rebuilds the saved puzzle (same scan, turn, cut and seed) and puts every piece back.</summary>
        public void ContinueSaved() => _ = ContinueSavedAsync();

        public async Task ContinueSavedAsync()
        {
            var data = SaveStore.Read();
            if (data == null) return;
            if (!System.IO.File.Exists(data.ScanPath))
            {
                _select.SetStatus("The saved scan can't be found any more.");
                SaveStore.Delete();
                _select.Refresh();
                return;
            }
            _select.SetStatus("Loading your puzzle…");
            try
            {
                await LoadScan(data.ScanPath);
                foreach (int axis in data.Rotations) RotateScan(axis);
                HidePreview();
                Seed = data.Seed;
                _rotation = (RotationLevel)data.Level;
                await StartWithScan(data.PieceCount, data.GhostVisible);
                if (Session != null) ApplySave(data);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                SetState(FlowState.ScanSelect);
                _select.SetStatus("Couldn't load the saved puzzle: " + e.Message);
            }
            _select.SetStatus("");
        }

        void ApplySave(SaveData data)
        {
            var poses = new System.Collections.Generic.Dictionary<int, SaveData.PiecePose>();
            foreach (var pose in data.Loose) poses[pose.Id] = pose;
            foreach (var p in Session.Pieces)
            {
                if (data.PlacedIds.Contains(p.Id)) Session.MarkPlaced(p, p.SlotPosition, notify: false);
                else if (poses.TryGetValue(p.Id, out var pose)) p.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            }
            Session.Restore(data.ElapsedSeconds, data.HintsUsed, data.HintPenaltySeconds, data.WrongDrops, data.BestStreak);
            Interaction.FrameAll();
        }
    }
}
