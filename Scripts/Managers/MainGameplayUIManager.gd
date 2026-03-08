extends Control

class_name MainGameplayUIManager

# 			GAMEPLAY-BUTTONS
@export var _sprintBt: Button
@export var _interactBt: Button

var _interactionInputAction: InputEventAction

func _ready():
	# _mainGameplayManager = get_tree().get_root().get_node(UniversalConstant.MAIN_GAMEPLAY_CONTROLLER_PATH) as MainGameplayManager          #TODO: Replace
	#
	# _sprintBt.connect(BUTTON_DOWN, Callable(self , HANDLE_INPUT).bind(InputEventEnum.SPRINT_PRESSED))			# TODO: Check if really needed
	# _sprintBt.connect(BUTTON_UP, Callable(self , HANDLE_INPUT).bind(InputEventEnum.SPRINT_RELEASED))			# TODO: Check if really needed
	# _interactBt.connect(BUTTON_DOWN, Callable(self , HANDLE_INPUT).bind(InputEventEnum.INTERACT_PRESSED))			# TODO: Check if really needed
	# _interactBt.connect(BUTTON_UP, Callable(self , HANDLE_INPUT).bind(InputEventEnum.INTERACT_RELEASED))			# TODO: Check if really needed
	#
	# To detect Multi-touch
	_sprintBt.gui_input.connect(HandleMultiTouchInput.bind(InputManager.InputEventEnum.SPRINT))
	_interactBt.gui_input.connect(HandleMultiTouchInput.bind(InputManager.InputEventEnum.INTERACT))
	# _sprintBt.connect("focus_entered", func():
	# 	print("Sprint | Focus Entered"); )

func HandleMultiTouchInput(event: InputEvent, inputState: InputManager.InputEventEnum):
	if (event is not InputEventScreenTouch): return
		
	match (inputState):
		InputManager.InputEventEnum.SPRINT:
			if (event.is_pressed()):
				# HandleInput(InputEventEnum.SPRINT_PRESSED)
				_interactionInputAction.action = InputManager.INPUT_EVENT[InputManager.InputEventEnum.SPRINT]
				_interactionInputAction.pressed = true
			else:
				# HandleInput(InputEventEnum.SPRINT_RELEASED)
				_sprintBt.release_focus()
				_interactionInputAction.action = InputManager.INPUT_EVENT[InputManager.InputEventEnum.SPRINT]
				_interactionInputAction.pressed = false

		InputManager.InputEventEnum.INTERACT:
			if (event.is_pressed()):
				# HandleInput(InputEventEnum.INTERACT_PRESSED)
				_interactionInputAction.action = InputManager.INPUT_EVENT[InputManager.InputEventEnum.INTERACT]
				_interactionInputAction.pressed = true
			else:
				# HandleInput(InputEventEnum.INTERACT_RELEASED)
				_interactBt.release_focus()
				_interactionInputAction.action = InputManager.INPUT_EVENT[InputManager.InputEventEnum.INTERACT]
				_interactionInputAction.pressed = false

	Input.parse_input_event(_interactionInputAction)

func HandleInteraction(playerState: int):
	match (playerState):
		InputManager.InputEventEnum.INTERACT_FOCUSED:
			_interactBt.grab_focus()

		InputManager.InputEventEnum.INTERACT_UNFOCUSED:
			_interactBt.release_focus()