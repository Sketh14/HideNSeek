class_name LobbyManager
extends Control

#			UI-NODES
@export var _hostBt: Button
@export var _joinBt: Button
@export var _startBt: Button

@export var _nameLE: LineEdit

#			MULTIPLAYER
@warning_ignore_start("UNUSED_PRIVATE_CLASS_VARIABLE")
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

const DISABLE_SCRIPT: bool = true

func _ready():
	#Disable this script entirely
	if (DISABLE_SCRIPT): return

	# _mainGameplayManager = get_tree().root.get_node(UniversalConstants.MAIN_GAMEPLAY_MANAGER_PATH) as MainGameplayManager
	# UI Connection
	_hostBt.connect(PRESSED, HostGameRequested)
	_joinBt.connect(PRESSED, JoinGame)
	_startBt.connect(PRESSED, StartGameRequested)

	_nameLE.connect(TEXT_SUBMITTED, NameEntered) # , Callable(self, NameEntered).bind(_nameLE.text))

	MultiplayerManager.OnMultiplayerRequest.connect(HandleMultiplayerRequest)

func HandleMultiplayerRequest(request: UniversalConstants.MultiplayerStatus):
	match request:
		UniversalConstants.MultiplayerStatus.JOIN_GAME_ACCEPTED:
			if (_nameLE.text.is_empty()):
				# var playerCount = MultiplayerManager.PlayerList.size()
				# _nameLE.text = PLAYER + "00" + char(playerCount)
				_nameLE.text = PLAYER + str(MultiplayerManager.CurrPlayerInfo.Id)

func HostGameRequested() -> void:
	if (_nameLE.text.is_empty()):
		_nameLE.text = PLAYER + str(SERVER_ID)

	MultiplayerManager.CurrPlayerInfo.Name = _nameLE.text
	MultiplayerManager.CurrPlayerInfo.Id = 1
	MultiplayerManager.OnMultiplayerRequest.emit(UniversalConstants.MultiplayerStatus.HOST_GAME)
	print("Game Hosted | Waiting for players")

	# SendPlayerInformation(_nameLE.text, 1)

func JoinGame() -> void:
	MultiplayerManager.CurrPlayerInfo.Name = _nameLE.text
	MultiplayerManager.OnMultiplayerRequest.emit(UniversalConstants.MultiplayerStatus.JOIN_GAME_REQUESTED)
	print("Joining Game | playerCount: ", MultiplayerManager.PlayerList.size())

func StartGameRequested() -> void:
	print(" ----------------------- List of Players: -----------------------")
	for player in MultiplayerManager.PlayerList:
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

	var playerCount: int = MultiplayerManager.PlayerList.size()
	var alreadyExists: bool = false
	for pIndex in playerCount:
		if (MultiplayerManager.PlayerList[pIndex].Id == plId):
			alreadyExists = true
			print("Player Already Exists! | Id: ", plId, " | name: ", plName)
			break

	if (!alreadyExists):
		MultiplayerManager.PlayerList.append(playerInfo)

	# Broadcast all the players info so everyone knows about it
	if (multiplayer.is_server()):
		for player in MultiplayerManager.PlayerList:
			SendPlayerInformation.rpc(player.Name, player.Id)


func NameEntered(textVal: String) -> void:
	# print("Line Edit | Name Changed : ", textVal)
	MultiplayerManager.CurrPlayerInfo.Name = textVal
