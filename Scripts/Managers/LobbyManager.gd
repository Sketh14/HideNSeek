class_name LobbyManager
extends Control

#			UI-NODES
@export var _hostBt: Button
@export var _joinBt: Button
@export var _startBt: Button

@export var _nameLE: LineEdit

#			MULTIPLAYER
var _multiplayerPeer: ENetMultiplayerPeer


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
	_startBt.connect(PRESSED, StartGame)

	_nameLE.connect(TEXT_SUBMITTED, NameEntered) # , Callable(self, NameEntered).bind(_nameLE.text))
	
func HostGame() -> void:
	_multiplayerPeer = ENetMultiplayerPeer.new()
	pass

func JoinGame() -> void:
	pass

func StartGame() -> void:
	pass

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