// #define POINTER_DEBUG_ENABLED
// #define DEBUG_INPUT_PRINT

// #define USE_JOYSTICK

using System;
using Godot;

using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    public enum InputEventEnum
    {
        FORWARD = 0, BACK = 1, LEFT = 2, RIGHT = 3,
        SPRINT = 4, INTERACT = 5, SHOOT = 6, PAUSE = 7, TOGGLE_POINTER_DEBUG = 8,
        SPRINT_PRESSED, SPRINT_RELEASED, INTERACT_PRESSED, INTERACT_RELEASED, INTERACT_FOCUSED, INTERACT_UNFOCUSED,
        MOVEMENT, ROTATION,
        NONE
    }

    public partial class InputManagerCS : Node
    {
        [Export]
        public Vector2 MoveVec, LookVec;

        [Export]
        private bool _disableInput, _disableLookInput;
        private bool _playerWalkingThreshold;

        private int _inputState;

        //      SIGNALS
        [Signal] public delegate void OnInputActionEventHandler(int inputState);

        //      REFERENCE SCIPTS
        // private VirtualJoystickCS _virtualJoystick;

        private bool _debugMouseModeToggle;

        private const float WALKING_THRESHOLD = 0.4f;

        private const string BUTTON_UP = "button_up", BUTTON_DOWN = "button_down", GUI_INPUT = "gui_input";

        private static readonly string[] INPUT_EVENT = new string[]
        {
            "Forward", "Back", "Left", "Right",
            "Sprint", "Interact", "Shoot", "Pause", "TogglePointerDebug"
        };


        internal enum InputState : int
        {
            IDLE = 0, MOVING = (1 << 0), SHOOTING = (1 << 1),
            FORWARD = (1 << 2), BACK = (1 << 3), LEFT = (1 << 4), RIGHT = (1 << 5),
            SPRINT = (1 << 6), INTERACTING = (1 << 7), INTERACTED = (1 << 8),
            SPRINTING_START = (1 << 9), SPRINTING_END = (1 << 10),
            PAUSED = (1 << 11),
        }

        public override void _Ready()
        {
            // _disableInput = true;
            // _disableLookInput = true;
        }

        public override void _Input(InputEvent @event)
        {
#if POINTER_DEBUG_ENABLED
            if (@event.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.TOGGLE_POINTER_DEBUG]))
            {
                _debugMouseModeToggle = !_debugMouseModeToggle;

                if (!_debugMouseModeToggle)
                    Input.MouseMode = Input.MouseModeEnum.Visible;
                else
                    Input.MouseMode = Input.MouseModeEnum.Captured;
            }
#endif

            if (_disableInput) return;

            if (@event != null && ((@event is InputEventKey inputKey && inputKey.Keycode == Key.Back)
                || @event.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.PAUSE])))
            {
                EmitSignal(SignalName.OnInputAction, (int)InputState.PAUSED);
            }

            if (@event.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.INTERACT]) && (_inputState & (int)InputState.INTERACTING) == 0)
            {
                // # print("Input detected | INTERACTING ");
                _inputState |= (int)InputState.INTERACTING;
                EmitSignal(SignalName.OnInputAction, (int)InputState.INTERACTING);

                return;
            }
            else if (@event.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.INTERACT]))
            {
                // # print("Input detected | INTERACTED ");
                _inputState &= ~(int)InputState.INTERACTING;
                EmitSignal(SignalName.OnInputAction, (int)InputState.INTERACTED);

                return;
            }

            // _isSprinting = false;
            if (@event.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.SPRINT]))
            {
                _inputState |= (int)InputState.SPRINT;
                EmitSignal(SignalName.OnInputAction, (int)InputState.SPRINTING_START);

                return;
            }
            else if (@event.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.SPRINT]))
            {
                _inputState &= ~(int)InputState.SPRINT;
                EmitSignal(SignalName.OnInputAction, (int)InputState.SPRINTING_END);

                return;
            }

#if USE_JOYSTICK
            HandleJoyStickInput(@event);
#else

            HandleKeyBoardInput(@event);
#endif

            if (!_disableLookInput && @event is InputEventMouseMotion mouseMotion)
            {
                LookVec = mouseMotion.Relative;
                // GameEventsCS.OnInputMovementCS?.Invoke(InputEventEnum.ROTATION, MoveVec);
#if DEBUG_INPUT_PRINT
                GD.Print($"Look Direction: {LookVec}");
#endif
            }
        }

        // public override void _UnhandledInput(InputEvent @event)        {        }

#if USE_JOYSTICK
        // ------------------------------- JOYSTICK CONTROLS ------------------------------- 
        private void HandleJoyStickInput(InputEvent inputEvent)
        {
            if (GlobalConfig.MobileControls)
            {
                // if (inputEvent is InputEventScreenTouch) GD.Print("InputManager | Event made");
                // _virtualJoyStick.HandleInput(inputEvent);

                if ((inputEvent is InputEventScreenDrag inputScreenDrag) && (inputScreenDrag.Index != _virtualJoyStick.TouchIndex))
                {
                    GD.Print("Screen Drag");
                    LookVec = inputScreenDrag.ScreenRelative;
                }

                MoveVec = _virtualJoyStick.output;

                if ((MoveVec.X * MoveVec.X) <= WALKING_THRESHOLD && (MoveVec.Y * MoveVec.Y) <= WALKING_THRESHOLD)
                    _playerWalkingThreshold = false;
                else
                {
                    _playerWalkingThreshold = true;
                    return;
                }
            }
            else if (inputEvent is InputEventMouseMotion mouseMotion)
                LookVec = mouseMotion.Position;
        }
#endif

        //  ------------------------------- KEYBOARD CONTROLS ------------------------------- 
        private void HandleKeyBoardInput(InputEvent inputEvent)
        {
            bool actionTaken = false;

            //  _walkDirection = Vector3.ZERO
            if (inputEvent.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.FORWARD]))
            {
                actionTaken = true;
                _inputState |= (int)InputState.FORWARD;
                MoveVec.Y = -1.0f;
            }
            else if (inputEvent.IsActionReleased(INPUT_EVENT[(int)InputEventEnum.FORWARD]))
            {
                actionTaken = true;
                _inputState &= ~(int)InputState.FORWARD;
                if ((_inputState & (int)InputState.BACK) != 0) MoveVec.Y = 1.0f; //Dont like this;
                else MoveVec.Y = 0;
            }

            else if (inputEvent.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.BACK]))
            {
                actionTaken = true;
                _inputState |= (int)InputState.BACK;
                MoveVec.Y = 1.0f;
            }
            else if (inputEvent.IsActionReleased(INPUT_EVENT[(int)InputEventEnum.BACK]))
            {
                actionTaken = true;
                _inputState &= ~(int)InputState.BACK;
                if ((_inputState & (int)InputState.FORWARD) != 0) MoveVec.Y = -1.0f; //Dont like this;
                else MoveVec.Y = 0;
            }

            if (inputEvent.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.LEFT]))
            {
                actionTaken = true;
                _inputState |= (int)InputState.LEFT;
                MoveVec.X = -1.0f;
            }
            else if (inputEvent.IsActionReleased(INPUT_EVENT[(int)InputEventEnum.LEFT]))
            {
                actionTaken = true;
                _inputState &= ~(int)InputState.LEFT;
                if ((_inputState & (int)InputState.RIGHT) > 0) MoveVec.X = 1.0f; //Dont like this;
                else MoveVec.X = 0;
            }

            else if (inputEvent.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.RIGHT]))
            {
                actionTaken = true;
                _inputState |= (int)InputState.RIGHT;
                MoveVec.X = 1.0f;
            }
            else if (inputEvent.IsActionReleased(INPUT_EVENT[(int)InputEventEnum.RIGHT]))
            {
                actionTaken = true;
                _inputState &= ~(int)InputState.RIGHT;
                if ((_inputState & (int)InputState.LEFT) > 0) MoveVec.X = -1.0f; // Dont like this;
                else MoveVec.X = 0;
            }

            const int MOVEMENT_FLAGS_TO_CHECK = (int)InputState.FORWARD | (int)InputState.BACK
                    | (int)InputState.LEFT | (int)InputState.RIGHT;

            if (actionTaken)
            {
                if ((_inputState & MOVEMENT_FLAGS_TO_CHECK) == 0)
                {
                    _inputState &= ~(int)InputState.MOVING;
                    GameEventsCS.OnInputMovementCS?.Invoke(InputEventEnum.MOVEMENT, MoveVec);
#if DEBUG_INPUT_PRINT
                    GD.Print($"Movement flags UNSET | {_inputState}");
#endif
                }
                else
                {
                    _inputState |= (int)InputState.MOVING;
                    GameEventsCS.OnInputMovementCS?.Invoke(InputEventEnum.MOVEMENT, MoveVec);
#if DEBUG_INPUT_PRINT
                    GD.Print($"Movement flags SET | {_inputState}");
#endif
                }
            }

            if (inputEvent.IsActionPressed(INPUT_EVENT[(int)InputEventEnum.SHOOT]))
            {
                _inputState |= (int)InputState.SHOOTING;
                // SpawnBullet.rpc();
            }
            else if (inputEvent.IsActionReleased(INPUT_EVENT[(int)InputEventEnum.SHOOT]))
                _inputState &= ~(int)InputState.SHOOTING;
        }
    }
}