class_name LobbyManager
extends Control

#			UI-NODES
@export var _hostBt: Button
@export var _joinBt: Button
@export var _startBt: Button

@export var _nameLE: LineEdit

#			MULTIPLAYER
@export var _port: int = 8910
@export var _address: String = "127.0.0.1"
@export var _maxClients: int = 2

#			MULTIPLAYER
var _multiplayerPeer: ENetMultiplayerPeer

var _gameStarted: bool

const PRESSED = "pressed"
const TEXT_SUBMITTED = "text_submitted"

func _init():
	GlobalConfig.CurrPlayerInfo = UniversalConstants.PlayerInfo.new()

func _ready():
	multiplayer.peer_connected.connect(PeerConnected)
	multiplayer.peer_disconnected.connect(PeerDisConnected)
	multiplayer.connected_to_server.connect(ConnectedToServer)
	multiplayer.connection_failed.connect(ConnectionFailed)

	# UI Connection
	_hostBt.connect(PRESSED, HostGame)
	_joinBt.connect(PRESSED, JoinGame)
	_startBt.connect(PRESSED, StartGameRequested)

	_nameLE.connect(TEXT_SUBMITTED, NameEntered) # , Callable(self, NameEntered).bind(_nameLE.text))
	
func HostGame() -> void:
	_multiplayerPeer = ENetMultiplayerPeer.new()
	var serverStatus = _multiplayerPeer.create_server(_port, _maxClients)

	if (serverStatus != OK):
		print("Server cannot be created! | Err: ", serverStatus)
		return

	_multiplayerPeer.host.compress(ENetConnection.COMPRESS_RANGE_CODER)
	multiplayer.multiplayer_peer = _multiplayerPeer

	print("Waiting for players")

func JoinGame() -> void:
	_multiplayerPeer = ENetMultiplayerPeer.new()

	_multiplayerPeer.create_client(_address, _port)
	_multiplayerPeer.host.compress(ENetConnection.COMPRESS_RANGE_CODER)
	multiplayer.multiplayer_peer = _multiplayerPeer

	print("Joining Game")

func StartGameRequested() -> void:
	StartGame.rpc()

@rpc("any_peer", "call_local", "reliable", 0)
func StartGame():
	if (_gameStarted): return

	const LOAD_CHECK_TIME: float = 0.5

	var loadStatus
	var loadProgress: Array[float]

	ResourceLoader.load_threaded_request(UniversalConstants.MAIN_GAMEPLAY_PATH)
	print("Loading Main Gameplay")

	while (true):
		await get_tree().create_timer(LOAD_CHECK_TIME).timeout

		loadStatus = ResourceLoader.load_threaded_get_status(UniversalConstants.MAIN_GAMEPLAY_PATH, loadProgress)

		if (loadStatus == ResourceLoader.THREAD_LOAD_LOADED):
			var loadedScene = ResourceLoader.load_threaded_get(UniversalConstants.MAIN_GAMEPLAY_PATH)

			if (loadedScene != null):
				var mainGameplayInstance = loadedScene.instantiate()
				get_tree().root.add_child(mainGameplayInstance)
				hide()
				# get_tree().current_scene.queue_free()
				# get_tree().current_scene = mainGameplayInstance

				_gameStarted = true
			else:
				print("Failed to load Main Gameplay")
		elif (loadStatus == ResourceLoader.THREAD_LOAD_IN_PROGRESS):
			print("Loading progress: ", loadProgress[0] * 100.0)
			pass
		elif (loadStatus == ResourceLoader.THREAD_LOAD_FAILED):
			print("Main Gameplay Loading Failed")
		
##
## Runs when a player connects and runs on all peers [br]
## id -> id of the player that connected
##
func PeerConnected(id: int) -> void:
	print("Player Connected | ID: ", id)

##
## Runs when a player disconnects and runs on all peers [br]
## id -> id of the player that disconnected
##
func PeerDisConnected(id: int) -> void:
	print("Player DisConnected | ID: ", id)

##
## Runs when the connection is successful and only runs on the clients
##
func ConnectedToServer() -> void:
	print("Connected To Server")

##
## Runs when the connection fails and only runs on the clients
##
func ConnectionFailed() -> void:
	print("Connection FAILED")

func NameEntered(textVal: String) -> void:
	# print("Line Edit | Name Changed : ", textVal)
	GlobalConfig.CurrPlayerInfo.Name = textVal