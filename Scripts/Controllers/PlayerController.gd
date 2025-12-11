class_name PlayerController
extends RigidBody2D

#               INPUT
@export var _moveSpeed: float = 1.0

#               NODES
@export var _gunHolder: Node2D
@export var _shootPoint: Node2D
@export var _multiplayerSyncronizer: MultiplayerSynchronizer
@export var _nameLabel: Label
@export var _playerDetectionArea: Area2D

#               SHOOTING
@export var _shootRate: float = 0.5
@export var _shootRateMult: float = 2.0

#               STATE
var _playerState: int # UniversalConstants.PlayerState

#               INPUT
var _playerInputState: int # UniversalConstants.PlayerInputState
var _walkDirection: Vector2
var _lookDirection: Vector2

#               SHOOTING
var _currShootTime: float

#               PREFAB
var _bulletPrefab: Resource

#               MULTI_PLAYER
var PInfo: UniversalConstants.PlayerInfo
var _multUID: int
var _syncPos: Vector2
var _syncRot: float

const MOVE_SPEED_MULT: float = 4.0

#               INPUT-ACTIONS
const INPUT_FORWARD: String = "Forward"
const INPUT_BACK: String = "Back"
const INPUT_LEFT: String = "Left"
const INPUT_RIGHT: String = "Right"
const INPUT_SHOOT: String = "Shoot"

#               MULTIPLAYER
const MP_SETUP_DELAY: float = 0.5
const MP_POSITION_LERP: float = 0.1
const MP_ROTATION_LERP: float = 0.1

#               SIGNALS
const AREA_ENTERED: String = "area_entered"
const BODY_ENTERED: String = "body_entered"

func _ready():
	print("PlayerController | Ready Called | Name: ", name)
	_bulletPrefab = load(UniversalConstants.BULLET_PREFAB_PATH)
	_currShootTime = 0.0

	_syncPos = transform.origin

	SetUpMultiplayer()

	# SIGNALS
	_playerDetectionArea.connect(BODY_ENTERED, OnAreaEnterDetected)

func SetUpMultiplayer():
	# Wait for the MainGameplayManager to set up PlayerInfo
	await get_tree().create_timer(MP_SETUP_DELAY).timeout
	# print("PlayerController | Name: ", name, " | PInfo Null: ", (PInfo == null))

	_multiplayerSyncronizer.set_multiplayer_authority(PInfo.Id)
	_multUID = multiplayer.get_unique_id()
	# _multUID = PInfo.Id

	_nameLabel.text = PInfo.Name

func _process(_delta):
	# Same player check
	if (_multUID != PInfo.Id):
		# Lerp to received position
		var finalPos: Vector2 = transform.origin
		var finalRot: float = _gunHolder.rotation
		transform.origin = finalPos.lerp(_syncPos, MP_POSITION_LERP)
		_gunHolder.rotation = lerp_angle(finalRot, _syncRot, MP_ROTATION_LERP)
		return

	_gunHolder.look_at(get_viewport().get_mouse_position())
	_syncRot = _gunHolder.rotation

	"""
	if ((_playerInputState & UniversalConstants.PlayerInputState.SHOOT) != 0):
		_currShootTime -= _delta * _shootRateMult

		if (_currShootTime <= 0):
			_currShootTime = _shootRate
			SpawnBullet.rpc()
	# """

func _physics_process(_delta: float) -> void:
	# Same player check
	if (_multUID != PInfo.Id): return

	linear_velocity = _moveSpeed * _walkDirection * MOVE_SPEED_MULT
	_syncPos = transform.origin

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

	const FLAGS_TO_CHECK = (UniversalConstants.PlayerInputState.FORWARD | UniversalConstants.PlayerInputState.BACKWARD
			| UniversalConstants.PlayerInputState.LEFT | UniversalConstants.PlayerInputState.RIGHT)
	if ((_playerInputState & FLAGS_TO_CHECK) == FLAGS_TO_CHECK):
		_playerState |= UniversalConstants.PlayerState.MOVING
	else:
		_playerState &= ~UniversalConstants.PlayerState.MOVING

	if (event.is_action_pressed(INPUT_SHOOT)):
		_playerInputState |= UniversalConstants.PlayerInputState.SHOOT
		# SpawnBullet.rpc()
	elif (event.is_action_released(INPUT_SHOOT)):
		_playerInputState &= ~UniversalConstants.PlayerInputState.SHOOT

func _unhandled_input(event: InputEvent) -> void:
	if (event is InputEventMouseMotion):
		_lookDirection = event.relative

# TEST
@rpc("any_peer", "call_local")
func SpawnBullet():
	var currBullet: TestBullet = _bulletPrefab.instantiate()
	currBullet.global_position = _shootPoint.global_position
	currBullet.InputStats(_gunHolder.transform.x)
	get_tree().root.add_child(currBullet)

func OnAreaEnterDetected(node: Node2D):
	print("Area Detected | name: ", node.name)
