namespace ScanJigsaw.Game
{
    public enum InteractionState { Idle, Panning, Orbiting, Dragging, Carrying, RotatingHeld }

    public enum PressTarget { Nothing, Surface, LoosePiece }

    /// <summary>
    /// Mouse modes, kept free of Unity input so they can be tested.
    /// Left button: press on a piece and drag it, or click it quickly to carry it until the next
    /// click; press elsewhere to pan. Right button: rotate the held piece, or orbit the camera.
    /// A held piece is dropped when the machine goes back to Idle from a holding state.
    /// </summary>
    public sealed class InteractionStateMachine
    {
        public const float ClickSeconds = 0.2f;
        public const float ClickPixels = 6f;

        public InteractionState State { get; private set; } = InteractionState.Idle;

        /// <summary>True when the piece is carried after a click (no button held).</summary>
        public bool HeldByCarry { get; private set; }

        public bool IsHolding => State is InteractionState.Dragging or InteractionState.Carrying or InteractionState.RotatingHeld;

        bool _leftReleasedWhileRotating;

        public static bool IsClick(float heldSeconds, float movedPixels) => heldSeconds < ClickSeconds && movedPixels < ClickPixels;

        public InteractionState LeftDown(PressTarget target)
        {
            switch (State)
            {
                case InteractionState.Idle:
                    if (target == PressTarget.LoosePiece)
                    {
                        HeldByCarry = false;
                        State = InteractionState.Dragging;
                    }
                    else State = InteractionState.Panning;
                    break;
                case InteractionState.Carrying:
                    State = InteractionState.Idle; // the click drops (or snaps) the carried piece
                    break;
            }
            return State;
        }

        public InteractionState LeftUp(float heldSeconds, float movedPixels)
        {
            switch (State)
            {
                case InteractionState.Dragging:
                    if (IsClick(heldSeconds, movedPixels))
                    {
                        HeldByCarry = true;
                        State = InteractionState.Carrying;
                    }
                    else State = InteractionState.Idle;
                    break;
                case InteractionState.Panning:
                    State = InteractionState.Idle;
                    break;
                case InteractionState.RotatingHeld:
                    if (!HeldByCarry) _leftReleasedWhileRotating = true;
                    break;
            }
            return State;
        }

        public InteractionState RightDown()
        {
            switch (State)
            {
                case InteractionState.Idle:
                    State = InteractionState.Orbiting;
                    break;
                case InteractionState.Dragging:
                case InteractionState.Carrying:
                    _leftReleasedWhileRotating = false;
                    State = InteractionState.RotatingHeld;
                    break;
            }
            return State;
        }

        public InteractionState RightUp()
        {
            switch (State)
            {
                case InteractionState.RotatingHeld:
                    if (HeldByCarry) State = InteractionState.Carrying;
                    else State = _leftReleasedWhileRotating ? InteractionState.Idle : InteractionState.Dragging;
                    break;
                case InteractionState.Orbiting:
                    State = InteractionState.Idle;
                    break;
            }
            return State;
        }

        public InteractionState Escape()
        {
            State = InteractionState.Idle;
            HeldByCarry = false;
            _leftReleasedWhileRotating = false;
            return State;
        }
    }
}
