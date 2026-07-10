extends Node
class_name InputManager


var MoveVec: Vector2
var LookVec: Vector2

var DisableInput: bool
var DisableLookInput: bool
var PlayerWalkingThreshold: bool

var _inputState: int
var _interactionInputAction: InputEventAction
# var _moveState: int

# 		SIGNALS
signal OnInputAction(inputState: int)

# 		REFERENCE-SCRIPTS
# var _mainGameplayManager: MainGameplayManager          #TODO: Replace
var _virtualJoyStick: VirtualJoystick # TODO: Replace

# 		TEST VARIABLES
@export var _useJoyStick: bool = false
var _debugMouseModeToggle: bool

const WALKING_THRESHOLD: float = 0.4

const BUTTON_UP = "button_up"
const BUTTON_DOWN = "button_down"
const GUI_INPUT = "gui_input"

const HANDLE_INPUT = "HandleInput"
const HANDLE_OTHER_INPUT = "HandleOtherInput"

const INPUT_EVENT: Array[StringName] = [&"Forward", &"Back", &"Left", &"Right", &"Sprint", &"Interact", &"Shoot", &"Pause", &"TogglePointerDebug"]
enum InputEventEnum {
	FORWARD = 0, BACK = 1, LEFT = 2, RIGHT = 3, SPRINT = 4, INTERACT = 5, SHOOT = 6, PAUSE = 7, TOGGLE_POINTER_DEBUG = 8,
	SPRINT_PRESSED, SPRINT_RELEASED, INTERACT_PRESSED, INTERACT_RELEASED, INTERACT_FOCUSED, INTERACT_UNFOCUSED,
	NONE
	} # Didn't want to put these in separate enum

enum InputState {IDLE = 0, MOVING = (1 << 0), SHOOTING = (1 << 1),
				FORWARD = (1 << 2), BACK = (1 << 3),
				LEFT = (1 << 4), RIGHT = (1 << 5), SPRINT = (1 << 6),
				INTERACTING = (1 << 7), INTERACTED = (1 << 8),
                SPRINTING_START = (1 << 9), SPRINTING_END = (1 << 10),
				PAUSED = (1 << 11), }

func _ready():
	# _mainGameplayManager = get_tree().get_root().get_node(UniversalConstant.MAIN_GAMEPLAY_CONTROLLER_PATH) as MainGameplayManager          #TODO: Replace
	# _virtualJoyStick = get_tree().get_root().get_node(UniversalConstant.VIRTUAL_JOYSTICK_PATH) as VirtualJoystick          #TODO: Replace
	#
	DisableInput = false
	_interactionInputAction = InputEventAction.new()

"""
func UpdateJoyStick(action: VirtualJoystick.JSActionEnum):
	match (action):
		VirtualJoystick.JSActionEnum.RELEASED:
			MoveVec = Vector2.ZERO
"""

func _input(event: InputEvent) -> void:
	# """
	if (GlobalConfig.PointerDebugEnabled && event.is_action_pressed(INPUT_EVENT[InputEventEnum.TOGGLE_POINTER_DEBUG])):
		_debugMouseModeToggle = !_debugMouseModeToggle

		if (!_debugMouseModeToggle):
			Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
		else:
			Input.set_mouse_mode(Input.MOUSE_MODE_CAPTURED)
	# """

	if (DisableInput): return
	
	if (event && ((event is InputEventKey && event.keycode == KEY_BACK)
		|| (event.is_action_pressed(INPUT_EVENT[InputEventEnum.PAUSE])))):
		OnInputAction.emit(InputState.PAUSED)
		# _mainGameplayManager.OnUIRequest.emit(UniversalConstant.UIUpdate.SHOW_PAUSE, 0.0)           #TODO: Replace

	# HandleOtherInput(event, InputEventEnum.NONE)

	if (event.is_action_pressed(INPUT_EVENT[InputEventEnum.INTERACT]) && (_inputState & InputState.INTERACTING) == 0):
		# print("Input detected | INTERACTING ")
		_inputState |= InputState.INTERACTING
		OnInputAction.emit(InputState.INTERACTING)
		return
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.INTERACT])):
		# print("Input detected | INTERACTED ")
		_inputState &= ~InputState.INTERACTING
		OnInputAction.emit(InputState.INTERACTED)
		return

	# Player is dead or disabled at the END-SEQUENCE
	# if ((_playerState & (UniversalConstant.PlayerState.DEAD | UniversalConstant.PlayerState.DISABLED)) != 0): return

	# _isSprinting = false
	if (event.is_action_pressed(INPUT_EVENT[InputEventEnum.SPRINT])):
		_inputState |= InputState.SPRINT
		OnInputAction.emit(InputState.SPRINTING_START)
		return
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.SPRINT])):
		_inputState &= ~InputState.SPRINT
		OnInputAction.emit(InputState.SPRINTING_END)
		return

# ------------------------------- JOYSTICK CONTROLS ------------------------------- 

	if (_useJoyStick): # TODO: Replace
	# if (GlobalConfig.MobileControls):
		# if event is InputEventScreenTouch: print("InputManager | Event made")
		_virtualJoyStick.HandleInput(event)

		if event is InputEventScreenDrag && event.index != _virtualJoyStick.TouchIndex:
			# print("Screen Drag")
			LookVec = event.screen_relative

		MoveVec = _virtualJoyStick.output

		if ((MoveVec.x * MoveVec.x) <= WALKING_THRESHOLD && (MoveVec.y * MoveVec.y) <= WALKING_THRESHOLD):
			PlayerWalkingThreshold = false
		else:
			PlayerWalkingThreshold = true

		return
	elif event is InputEventMouseMotion:
		LookVec = event.position
		
# ------------------------------- KEYBOARD CONTROLS ------------------------------- 
	# _walkDirection = Vector3.ZERO
	if (event.is_action_pressed(INPUT_EVENT[InputEventEnum.FORWARD])):
		_inputState |= InputState.FORWARD
		MoveVec.y = -1.0
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.FORWARD])):
		_inputState &= ~InputState.FORWARD
		if ((_inputState & InputState.BACK) != 0): MoveVec.y = 1.0 # Dont like this
		else: MoveVec.y = 0

	elif (event.is_action_pressed(INPUT_EVENT[InputEventEnum.BACK])):
		_inputState |= InputState.BACK
		MoveVec.y = 1.0
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.BACK])):
		_inputState &= ~InputState.BACK
		if ((_inputState & InputState.FORWARD) != 0): MoveVec.y = -1.0 # Dont like this
		else: MoveVec.y = 0

	if (event.is_action_pressed(INPUT_EVENT[InputEventEnum.LEFT])):
		_inputState |= InputState.LEFT
		MoveVec.x = -1.0
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.LEFT])):
		_inputState &= ~InputState.LEFT
		if ((_inputState & InputState.RIGHT) > 0): MoveVec.x = 1.0 # Dont like this
		else: MoveVec.x = 0

	elif (event.is_action_pressed(INPUT_EVENT[InputEventEnum.RIGHT])):
		_inputState |= InputState.RIGHT
		MoveVec.x = 1.0
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.RIGHT])):
		_inputState &= ~InputState.RIGHT
		if ((_inputState & InputState.LEFT) > 0): MoveVec.x = -1.0 # Dont like this
		else: MoveVec.x = 0

	const MOVEMENT_FLAGS_TO_CHECK = (InputState.FORWARD | InputState.BACK
			| InputState.LEFT | InputState.RIGHT)

	if ((_inputState & MOVEMENT_FLAGS_TO_CHECK) == 0):
		_inputState &= ~InputState.MOVING
	else:
		_inputState |= InputState.MOVING
		
	if (event.is_action_pressed(INPUT_EVENT[InputEventEnum.SHOOT])):
		_inputState |= InputState.SHOOTING
		# SpawnBullet.rpc()
	elif (event.is_action_released(INPUT_EVENT[InputEventEnum.SHOOT])):
		_inputState &= ~InputState.SHOOTING


func old_unhandled_input(event):
	if (!DisableLookInput && event is InputEventMouseMotion):
		LookVec = event.relative
		# print("Look Direfction : ", LookVec)
