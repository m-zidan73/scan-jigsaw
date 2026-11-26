using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>The practice puzzle's steps, in order. Each one is done by actually doing it.</summary>
    public enum TutorialStep { Orbit, Pan, Zoom, Frame, PickUp, Carry, Turn, AxisSwitch, Snap, Finish, Done }

    /// <summary>What the player did, as reported to <see cref="TutorialProgress"/>.</summary>
    public enum TutorialEvent { Orbit, Pan, Zoom, Frame, PickUp, CarryDrop, Turn, AxisSwitch, Snap, Complete }

    /// <summary>
    /// The onboarding rules: which step the player is on, what counts as doing it, and the card
    /// text (naming the player's current keys). Events for any other step are ignored, so the
    /// order is fixed; finishing the practice puzzle ends it from any step.
    /// </summary>
    public sealed class TutorialProgress
    {
        public const int StepCount = 10;
        public const float OrbitDegrees = 40f;
        public const float PanMetres = 0.15f;
        public const int TurnSteps = 2;
        public const string SeenKey = "ScanJigsaw.TutorialSeen";

        public TutorialStep Step { get; private set; } = TutorialStep.Orbit;
        public int Number => Mathf.Min((int)Step + 1, StepCount);
        public bool Finished => Step == TutorialStep.Done;

        float _orbit, _pan;
        bool _zoomIn, _zoomOut, _switched;
        int _turns;

        /// <summary>Counts what the player did; true when that finished the current step.</summary>
        public bool Report(TutorialEvent e, float amount)
        {
            if (Finished) return false;
            if (e == TutorialEvent.Complete) { Step = TutorialStep.Done; return true; }
            bool done = (Step, e) switch
            {
                (TutorialStep.Orbit, TutorialEvent.Orbit) => (_orbit += Mathf.Abs(amount)) >= OrbitDegrees,
                (TutorialStep.Pan, TutorialEvent.Pan) => (_pan += Mathf.Abs(amount)) >= PanMetres,
                (TutorialStep.Zoom, TutorialEvent.Zoom) => ZoomSeen(amount),
                (TutorialStep.Frame, TutorialEvent.Frame) => true,
                (TutorialStep.PickUp, TutorialEvent.PickUp) => true,
                (TutorialStep.Carry, TutorialEvent.CarryDrop) => true,
                (TutorialStep.Turn, TutorialEvent.Turn) => (_turns += Mathf.Abs(Mathf.RoundToInt(amount))) >= TurnSteps,
                (TutorialStep.AxisSwitch, TutorialEvent.AxisSwitch) => Switched(),
                (TutorialStep.AxisSwitch, TutorialEvent.Turn) => _switched,
                (TutorialStep.Snap, TutorialEvent.Snap) => true,
                _ => false,
            };
            if (done) Go(Step + 1);
            return done;
        }

        /// <summary>An axis switch alone isn't enough: the step ends with a turn on the new axis.</summary>
        bool Switched()
        {
            _switched = true;
            return false;
        }

        bool ZoomSeen(float sign)
        {
            if (sign > 0f) _zoomIn = true;
            if (sign < 0f) _zoomOut = true;
            return _zoomIn && _zoomOut;
        }

        /// <summary>True when there is a step before this one to go back to (not from the end card).</summary>
        public bool CanGoBack => Step > TutorialStep.Orbit && !Finished;

        /// <summary>Skips ahead to the next step without doing this one (from the last step, ends the tutorial).</summary>
        public void Next()
        {
            if (!Finished) Go(Step + 1);
        }

        /// <summary>Goes back to the previous step, to do it again from the start.</summary>
        public void Back()
        {
            if (CanGoBack) Go(Step - 1);
        }

        /// <summary>Moves to the next step without doing it (tests).</summary>
        public void Debug_Advance() => Next();

        /// <summary>Every step starts from scratch, also when it is revisited.</summary>
        void Go(TutorialStep step)
        {
            Step = step;
            _orbit = _pan = 0f;
            _zoomIn = _zoomOut = _switched = false;
            _turns = 0;
        }

        /// <summary>The card for a step: a short title and the input that does it, in the player's current keys.</summary>
        public static (string title, string input) Card(TutorialStep step) => step switch
        {
            TutorialStep.Orbit => ("Look around", "Hold the right mouse button on the model and drag to orbit around that point"),
            TutorialStep.Pan => ("Move the view", "Hold the left mouse button on the empty table and drag"),
            TutorialStep.Zoom => ("Zoom", "Scroll in toward a spot, then scroll back out"),
            TutorialStep.Frame => ("See everything", $"Press {KeyBindings.Describe(GameAction.FrameAll)} to frame the whole table"),
            TutorialStep.PickUp => ("Pick up a piece", "Drag the glowing piece with the left mouse button"),
            TutorialStep.Carry => ("Carry a piece", "Click a piece once: it follows the cursor. Click again to put it down"),
            TutorialStep.Turn => ("Turn it", $"While holding a piece, press {KeyBindings.Describe(GameAction.TurnLeft)} / {KeyBindings.Describe(GameAction.TurnRight)}, or drag with the right mouse button. It turns in 15° steps"),
            TutorialStep.AxisSwitch => ("Turn the other way", $"While holding a piece, press {KeyBindings.Describe(GameAction.SwitchAxis)} to switch axis, then turn it again"),
            TutorialStep.Snap => ("Place it", "Move a piece onto its spot on the ghost. It glows when close; let go and it snaps in"),
            TutorialStep.Finish => ("Finish the puzzle", "Place the rest of the pieces"),
            _ => ("You're ready", "Stuck in a real game? Clues has photos, hints, edges and the ghost. Tidy lines the pieces up in front of you."),
        };

        /// <summary>True until the player has answered the first-launch offer (or played the tutorial).</summary>
        public static bool ShouldOffer => PlayerPrefs.GetInt(SeenKey, 0) == 0;

        public static void MarkSeen()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }
    }
}
