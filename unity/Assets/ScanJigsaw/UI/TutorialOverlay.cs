using ScanJigsaw.FX;
using ScanJigsaw.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// The practice puzzle's guide: a card under the top bar with the step, the input that does
    /// it (in the player's own keys) and "Step n of 10", plus Skip. It listens to the camera and
    /// the interaction, feeds <see cref="TutorialProgress"/>, flashes green when a step is done,
    /// and makes the piece to use glow. At the end a card points to the help tools.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        const float NextDelay = 0.6f;
        static readonly Color CardColor = Color.white; // the wood panel's own colours

        GameFlow _flow;
        Image _card;
        Text _title, _input, _counter;
        Button _back, _next;
        GameObject _done;
        Text _doneText;

        PuzzleSession _session;
        InteractionController _interaction;
        CameraRig _rig;
        bool _sawCarry;
        float _flashUntil;
        PieceView _focus;

        public TutorialProgress Progress { get; private set; }
        public bool Active => gameObject.activeSelf;
        public bool ShowingEnd => _done != null && _done.activeSelf;
        public string Title => _title != null ? _title.text : "";

        public static TutorialOverlay Build(Transform canvas, GameFlow flow)
        {
            var root = UiFactory.Stretch(UiFactory.Rect(canvas, "Tutorial"));
            var overlay = root.gameObject.AddComponent<TutorialOverlay>();
            overlay._flow = flow;

            var card = UiFactory.Panel(root, UiFactory.PanelColor, "Tutorial Card");
            UiFactory.Place(card.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(900f, 170f));
            overlay._card = card;
            overlay._title = UiFactory.Label(card.transform, "", 34, TextAnchor.MiddleLeft, "Title");
            overlay._title.fontStyle = FontStyle.Bold;
            UiFactory.Place(overlay._title.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -14f), new Vector2(560f, 48f));
            overlay._title.rectTransform.pivot = new Vector2(0f, 1f);
            overlay._counter = UiFactory.Label(card.transform, "", 22, TextAnchor.MiddleRight, "Counter");
            UiFactory.Place(overlay._counter.rectTransform, new Vector2(1f, 1f), new Vector2(-170f, -18f), new Vector2(170f, 40f));
            overlay._counter.rectTransform.pivot = new Vector2(1f, 1f);
            overlay._input = UiFactory.Label(card.transform, "", 25, TextAnchor.UpperLeft, "Input");
            UiFactory.Place(overlay._input.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -66f), new Vector2(570f, 96f)); // clear of the buttons on the right
            overlay._input.rectTransform.pivot = new Vector2(0f, 1f);
            var skip = UiFactory.Button(card.transform, "Skip", flow.EndTutorial, 22);
            UiFactory.Place((RectTransform)skip.transform, new Vector2(1f, 1f), new Vector2(-16f, -14f), new Vector2(130f, 46f));
            ((RectTransform)skip.transform).pivot = new Vector2(1f, 1f);
            Tooltip.Attach(skip.gameObject, () => "Leave the tutorial (you can start it again from the start screen)");
            overlay._back = UiFactory.Button(card.transform, "Back", overlay.GoBack, 22);
            UiFactory.Place((RectTransform)overlay._back.transform, new Vector2(1f, 0f), new Vector2(-154f, 14f), new Vector2(130f, 46f));
            Tooltip.Attach(overlay._back.gameObject, () => "Go back to the previous step", TooltipSide.Above);
            overlay._next = UiFactory.Button(card.transform, "Next", overlay.GoNext, 22);
            UiFactory.Place((RectTransform)overlay._next.transform, new Vector2(1f, 0f), new Vector2(-16f, 14f), new Vector2(130f, 46f));
            Tooltip.Attach(overlay._next.gameObject, () => "Skip this step", TooltipSide.Above);

            var done = UiFactory.Panel(root, UiFactory.PanelColor, "Tutorial Done");
            UiFactory.Place(done.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 320f));
            var ribbon = UiFactory.Ribbon(done.transform, "You're ready", 44);
            UiFactory.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 30f), new Vector2(520f, 90f));
            overlay._doneText = UiFactory.Label(done.transform, TutorialProgress.Card(TutorialStep.Done).input, 26);
            UiFactory.Place(overlay._doneText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(560f, 120f));
            var play = UiFactory.Button(done.transform, "Choose a scan", flow.EndTutorial, 28);
            UiFactory.Place((RectTransform)play.transform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(300f, 62f));
            play.GetComponent<Image>().color = UiFactory.ButtonSelected;
            overlay._done = done.gameObject;
            done.gameObject.SetActive(false);

            root.gameObject.SetActive(false);
            return overlay;
        }

        /// <summary>Starts the steps on a fresh practice session.</summary>
        public void Begin(PuzzleSession session, InteractionController interaction, CameraRig rig)
        {
            Unhook();
            _session = session;
            _interaction = interaction;
            _rig = rig;
            Progress = new TutorialProgress();
            _sawCarry = false;
            _flashUntil = 0f;
            if (_rig != null) _rig.Moved += OnCamera;
            if (_interaction != null)
            {
                _interaction.PickedUp += OnPickedUp;
                _interaction.Released += OnReleased;
                _interaction.Turned += OnTurned;
                _interaction.AxisChanged += OnAxis;
            }
            var snap = FindAnyObjectByType<SnapController>();
            if (snap != null) snap.Snapped += OnSnapped;
            _session.CompletedEvent += OnCompleted;
            _done.SetActive(false);
            _card.gameObject.SetActive(true);
            gameObject.SetActive(true);
            ShowCard();
        }

        /// <summary>Hides the overlay and stops listening.</summary>
        public void Hide()
        {
            Unhook();
            SetFocus(null);
            gameObject.SetActive(false);
        }

        void Unhook()
        {
            if (_rig != null) _rig.Moved -= OnCamera;
            if (_interaction != null)
            {
                _interaction.PickedUp -= OnPickedUp;
                _interaction.Released -= OnReleased;
                _interaction.Turned -= OnTurned;
                _interaction.AxisChanged -= OnAxis;
            }
            var snap = FindAnyObjectByType<SnapController>();
            if (snap != null) snap.Snapped -= OnSnapped;
            if (_session != null) _session.CompletedEvent -= OnCompleted;
        }

        void OnDestroy() => Unhook();

        // ---- events into progress ----

        void OnCamera(CameraMove move, float amount) => Report(move switch
        {
            CameraMove.Orbit => TutorialEvent.Orbit,
            CameraMove.Pan => TutorialEvent.Pan,
            CameraMove.Zoom => TutorialEvent.Zoom,
            _ => TutorialEvent.Frame,
        }, amount);

        void OnPickedUp(PieceView p) => Report(TutorialEvent.PickUp, 0f);
        void OnTurned(int steps) => Report(TutorialEvent.Turn, steps);
        void OnAxis(int axis) => Report(TutorialEvent.AxisSwitch, 0f);
        void OnSnapped(PieceView p) => Report(TutorialEvent.Snap, 0f);
        void OnCompleted() => Report(TutorialEvent.Complete, 0f);

        void OnReleased(PieceView p, bool intoSlot)
        {
            if (_sawCarry) Report(TutorialEvent.CarryDrop, 0f);
            _sawCarry = false;
        }

        /// <summary>Feeds one event to the steps (also used by tests).</summary>
        public void Report(TutorialEvent e, float amount)
        {
            if (Progress == null || Progress.Finished || !Active) return;
            if (!Progress.Report(e, amount)) return;
            if (e != TutorialEvent.Snap) SoundHooks.Play(SoundCue.UiClick); // the snap makes its own sound
            _flashUntil = Time.unscaledTime + NextDelay;
            _card.color = new Color(0.75f, 1.25f, 0.6f); // tint the wood green for a moment
            _counter.text = "Done!";
        }

        void ShowCard()
        {
            _card.color = CardColor;
            var (title, input) = TutorialProgress.Card(Progress.Step);
            _title.text = title;
            _input.text = input;
            _counter.text = $"Step {Progress.Number} of {TutorialProgress.StepCount}";
            if (_back != null) _back.interactable = Progress.CanGoBack;
        }

        /// <summary>Back button: the previous step, from the start.</summary>
        public void GoBack()
        {
            if (Progress == null || !Progress.CanGoBack) return;
            _flashUntil = 0f;
            Progress.Back();
            ShowCard();
        }

        /// <summary>Next button: skip this step (the last one leads to the end card).</summary>
        public void GoNext()
        {
            if (Progress == null || Progress.Finished) return;
            _flashUntil = 0f;
            Progress.Next();
            if (Progress.Finished) ShowEnd();
            else ShowCard();
        }

        void Update()
        {
            if (Progress == null) return;
            if (_interaction != null && _interaction.IsCarrying) _sawCarry = true;
            if (_flashUntil > 0f && Time.unscaledTime >= _flashUntil)
            {
                _flashUntil = 0f;
                if (Progress.Finished) ShowEnd();
                else ShowCard();
            }
            UpdateFocus();
        }

        void ShowEnd()
        {
            SetFocus(null);
            _card.gameObject.SetActive(false);
            _done.SetActive(true);
        }

        // ---- the glowing piece to use ----

        bool NeedsPiece => Progress.Step >= TutorialStep.PickUp && Progress.Step <= TutorialStep.Snap;

        void UpdateFocus()
        {
            if (_session == null || Progress.Finished || !NeedsPiece || (_interaction != null && _interaction.Held != null))
            {
                SetFocus(null);
                return;
            }
            if (_focus == null || _focus.Placed)
            {
                PieceView pick = null;
                foreach (var p in _session.Pieces)
                {
                    if (p.Placed) continue;
                    if (pick == null || (_session.StarterIds.Contains(p.Id) && !_session.StarterIds.Contains(pick.Id))) pick = p;
                }
                SetFocus(pick);
            }
            if (_focus != null) GlowDriver.SetGlow(_focus.Renderer, 0.5f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        void SetFocus(PieceView p)
        {
            if (_focus == p) return;
            bool held = _interaction != null && _focus != null && _interaction.Held == _focus;
            if (_focus != null && !_focus.Placed && !held) GlowDriver.SetGlow(_focus.Renderer, 0f);
            _focus = p;
        }

        /// <summary>Shows one step's card (or the end card) without a session, for preview renders.</summary>
        public void ShowStatic(TutorialStep step)
        {
            Progress = new TutorialProgress();
            while (Progress.Step != step) Progress.Debug_Advance();
            gameObject.SetActive(true);
            if (step == TutorialStep.Done) ShowEnd();
            else
            {
                _done.SetActive(false);
                _card.gameObject.SetActive(true);
                ShowCard();
            }
        }

        /// <summary>The piece the tutorial is pointing at (tests).</summary>
        public PieceView Focus => _focus;
    }
}
