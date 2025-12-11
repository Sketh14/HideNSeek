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

#			SCRIPT-REFERENCES
# var _mainGameplayManager: MainGameplayManager

const PRESSED: String = "pressed"
const TEXT_SUBMITTED: String = "text_submitted"

const SERVER_ID: int = 1
const PLAYER: String = "Player_"
const SERVER_ARGUMENT: String = "--server"

func _init():
	GlobalManager.CurrPlayerInfo = UniversalConstants.PlayerInfo.new()

func _ready():
	# _mainGameplayManager = get_tree().root.get_node(UniversalConstants.MAIN_GAMEPLAY_MANAGER_PATH) as MainGameplayManager
	multiplayer.peer_connected.connect(PeerConnected)
	multiplayer.peer_disconnected.connect(PeerDisConnected)
	multiplayer.connected_to_server.connect(ConnectedToServer)
	multiplayer.connection_failed.connect(ConnectionFailed)

	# UI Connection
	_hostBt.connect(PRESSED, HostGameRequested)
	_joinBt.connect(PRESSED, JoinGame)
	_startBt.connect(PRESSED, StartGameRequested)

	_nameLE.connect(TEXT_SUBMITTED, NameEntered) # , Callable(self, NameEntered).bind(_nameLE.text))

	if (OS.get_cmdline_args().has(SERVER_ARGUMENT)):
		print("Game Hosted | Waiting for players")
		HostGame()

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
	var listSize = GlobalManager.PlayerList.size()
	for i in listSize:
		if (GlobalManager.PlayerList[i].Id == id):
			GlobalManager.PlayerList.remove_at(i)
			GlobalManager.OnPlayerDisconnected.emit(i)

##
## Runs when the connection is successful and only runs on the hosts
##
func ConnectedToServer() -> void:
	print("Connected To Server")
	SendPlayerInformation.rpc_id(SERVER_ID, _nameLE.text, multiplayer.get_unique_id())

##
## Runs when the connection fails and only runs on the hosts
##
func ConnectionFailed() -> void:
	print("Connection FAILED")

func HostGameRequested() -> void:
	HostGame()
	print("Game Hosted | Waiting for players")

	if (_nameLE.text.is_empty()):
		_nameLE.text = PLAYER + str(SERVER_ID)

	SendPlayerInformation(_nameLE.text, 1)

func HostGame() -> void:
	_multiplayerPeer = ENetMultiplayerPeer.new()
	var serverStatus = _multiplayerPeer.create_server(_port, _maxClients)

	if (serverStatus != OK):
		print("Server cannot be created! | Err: ", serverStatus)
		return

	_multiplayerPeer.host.compress(ENetConnection.COMPRESS_RANGE_CODER)
	multiplayer.multiplayer_peer = _multiplayerPeer

func JoinGame() -> void:
	_multiplayerPeer = ENetMultiplayerPeer.new()

	_multiplayerPeer.create_client(_address, _port)
	_multiplayerPeer.host.compress(ENetConnection.COMPRESS_RANGE_CODER)
	multiplayer.multiplayer_peer = _multiplayerPeer

	if (_nameLE.text.is_empty()):
		# var playerCount = GlobalManager.PlayerList.size()
		# _nameLE.text = PLAYER + "00" + char(playerCount)
		_nameLE.text = PLAYER + str(multiplayer.get_unique_id())

	print("Joining Game | playerCount: ", GlobalManager.PlayerList.size())

func StartGameRequested() -> void:
	print(" ----------------------- List of Players: -----------------------")
	for player in GlobalManager.PlayerList:
		print("Player[", player.Name, "] | Id: ", player.Id)

	StartGame.rpc()

@rpc("any_peer", "call_local", "reliable", 0)
func StartGame():
	if (_gameStarted): return

	const LOAD_CHECK_TIME: float = 0.5

	var loadStatus
	var loadProgress: Array[float]

	ResourceLoader.load_threaded_request(UniversalConstants.MAIN_GAMEPLAY_SCENE_PATH)
	print("Loading Main Gameplay")

	while (true):
		await get_tree().create_timer(LOAD_CHECK_TIME).timeout

		loadStatus = ResourceLoader.load_threaded_get_status(UniversalConstants.MAIN_GAMEPLAY_SCENE_PATH, loadProgress)

		if (loadStatus == ResourceLoader.THREAD_LOAD_LOADED):
			var loadedScene = ResourceLoader.load_threaded_get(UniversalConstants.MAIN_GAMEPLAY_SCENE_PATH)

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

@rpc("any_peer")
func SendPlayerInformation(plName: String, plId: int):
	var playerInfo: UniversalConstants.PlayerInfo = UniversalConstants.PlayerInfo.new()
	playerInfo.Name = plName
	playerInfo.Id = plId
	playerInfo.Score = 0

	var playerCount: int = GlobalManager.PlayerList.size()
	var alreadyExists: bool = false
	for pIndex in playerCount:
		if (GlobalManager.PlayerList[pIndex].Id == plId):
			alreadyExists = true
			print("Player Already Exists! | Id: ", plId, " | name: ", plName)
			break

	if (!alreadyExists):
		GlobalManager.PlayerList.append(playerInfo)

	# Broadcast all the players info so everyone knows about it
	if (multiplayer.is_server()):
		for player in GlobalManager.PlayerList:
			SendPlayerInformation.rpc(player.Name, player.Id)


func NameEntered(textVal: String) -> void:
	# print("Line Edit | Name Changed : ", textVal)
	GlobalManager.CurrPlayerInfo.Name = textVal
