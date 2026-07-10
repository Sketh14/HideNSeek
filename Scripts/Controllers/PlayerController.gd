@warning_ignore_start("UNUSED_PRIVATE_CLASS_VARIABLE")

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

#               SHOOTING
var _currShootTime: float

#               PREFAB
var _bulletPrefab: Resource

#               REFERENCES
var _inputManager: InputManager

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
	_inputManager = get_child(0) as InputManager

	print("PlayerController | Ready Called | Name: ", name)
	_bulletPrefab = load(UniversalConstants.BULLET_PREFAB_PATH)
	_currShootTime = 0.0

	_syncPos = transform.origin

	if (GlobalConfig.TestOnlyPlayer):
		TestOnlyPlayer()
	else:
		SetUpMultiplayer()

	# SIGNALS
	_playerDetectionArea.connect(BODY_ENTERED, OnAreaEnterDetected)

func TestOnlyPlayer():
	PInfo = UniversalConstants.PlayerInfo.new()
	PInfo.Id = 0
	_multUID = 0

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

	# _gunHolder.look_at(get_viewport().get_mouse_position())
	_gunHolder.look_at(_inputManager.LookVec)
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

	# linear_velocity = _moveSpeed * _walkDirection * MOVE_SPEED_MULT
	linear_velocity = _moveSpeed * _inputManager.MoveVec * MOVE_SPEED_MULT
	_syncPos = transform.origin

# TEST
@rpc("any_peer", "call_local")
func SpawnBullet():
	var currBullet: TestBullet = _bulletPrefab.instantiate()
	currBullet.global_position = _shootPoint.global_position
	currBullet.InputStats(_gunHolder.transform.x)
	get_tree().root.add_child(currBullet)

func OnAreaEnterDetected(node: Node2D):
	print("Area Detected | name: ", node.name)
