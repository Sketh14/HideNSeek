class_name PlayerController
extends RigidBody2D

#               INPUT
@export var _moveSpeed: float = 1.0

#               NODES
@export var _gunHolder: Node2D
@export var _shootPoint: Node2D

#               STATE
var _playerState: int # UniversalConstants.PlayerState

#               INPUT
var _playerInputState: int # UniversalConstants.PlayerInputState
var _walkDirection: Vector2
var _lookDirection: Vector2

#               PREFAB
var _bulletPrefab: Resource

const MOVE_SPEED_MULT: float = 4.0

#               INPUT-ACTIONS
const INPUT_FORWARD: String = "Forward"
const INPUT_BACK: String = "Back"
const INPUT_LEFT: String = "Left"
const INPUT_RIGHT: String = "Right"
const INPUT_SHOOT: String = "Shoot"

func _ready():
	# TEST
	_bulletPrefab = load(UniversalConstants.BULLET_PATH)

func _process(_delta):
	_gunHolder.look_at(get_viewport().get_mouse_position())

func _physics_process(_delta: float) -> void:
	linear_velocity = _moveSpeed * _walkDirection * MOVE_SPEED_MULT

func _input(event: InputEvent) -> void:
	if (event.is_action_pressed(INPUT_LEFT)):
		_playerInputState |= UniversalConstants.PlayerInputState.LEFT
		_walkDirection.x = -1
	elif (event.is_action_released(INPUT_LEFT)):
		_playerInputState &= ~UniversalConstants.PlayerInputState.LEFT
		if ((_playerInputState & UniversalConstants.PlayerInputState.RIGHT) != 0): _walkDirection.x = 1
		else: _walkDirection.x = 0

	elif (event.is_action_pressed(INPUT_RIGHT)):
		_playerInputState |= UniversalConstants.PlayerInputState.RIGHT
		_walkDirection.x = 1
	elif (event.is_action_released(INPUT_RIGHT)):
		_playerInputState &= ~UniversalConstants.PlayerInputState.RIGHT
		if ((_playerInputState & UniversalConstants.PlayerInputState.LEFT) != 0): _walkDirection.x = -1
		else: _walkDirection.x = 0

	if (event.is_action_pressed(INPUT_FORWARD)):
		_playerInputState |= UniversalConstants.PlayerInputState.FORWARD
		_walkDirection.y = -1
	elif (event.is_action_released(INPUT_FORWARD)):
		_playerInputState &= ~UniversalConstants.PlayerInputState.FORWARD
		if ((_playerInputState & UniversalConstants.PlayerInputState.BACKWARD) != 0): _walkDirection.y = 1
		else: _walkDirection.y = 0

	elif (event.is_action_pressed(INPUT_BACK)):
		_playerInputState |= UniversalConstants.PlayerInputState.BACKWARD
		_walkDirection.y = 1
	elif (event.is_action_released(INPUT_BACK)):
		_playerInputState &= ~UniversalConstants.PlayerInputState.BACKWARD
		if ((_playerInputState & UniversalConstants.PlayerInputState.FORWARD) != 0): _walkDirection.y = -1
		else: _walkDirection.y = 0

	if (event.is_action_pressed(INPUT_SHOOT)):
		_playerInputState |= UniversalConstants.PlayerInputState.SHOOT
		SpawnBullet()
	elif (event.is_action_released(INPUT_SHOOT)):
		_playerInputState &= ~UniversalConstants.PlayerInputState.SHOOT

func _unhandled_input(event: InputEvent) -> void:
	if (event is InputEventMouseMotion):
		_lookDirection = event.relative

# TEST
func SpawnBullet():
	var currBullet: TestBullet = _bulletPrefab.instantiate()
	currBullet.global_position = _shootPoint.global_position
	currBullet.InputStats(_gunHolder.transform.x)
	get_tree().root.add_child(currBullet)
