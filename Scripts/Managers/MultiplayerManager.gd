# PlayerList can be shifted here as this should manage it

extends Node

#			MULTIPLAYER
@export var _port: int = 8910
@export var _address: String = "127.0.0.1"
@export var _maxClients: int = 2

#			MULTIPLAYER
var _multiplayerPeer: ENetMultiplayerPeer
var PlayerList: Array[UniversalConstants.PlayerInfo]

#               SIGNALS
signal OnPlayerDisconnected(int)
## int -> UniversalConstants.MultiplayerRequest 
signal OnMultiplayerRequest(MultiplayerRequest)

#               SIGNALS
var CurrPlayerInfo: UniversalConstants.PlayerInfo

const SERVER_ID: int = 1
const SERVER_ARGUMENT: String = "--server"

func _init():
	CurrPlayerInfo = UniversalConstants.PlayerInfo.new()

func _ready():
	multiplayer.peer_connected.connect(PeerConnected)
	multiplayer.peer_disconnected.connect(PeerDisConnected)
	multiplayer.connected_to_server.connect(ConnectedToServer)
	multiplayer.connection_failed.connect(ConnectionFailed)

	OnMultiplayerRequest.connect(HandleMultiplayerRequest)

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
	var listSize = PlayerList.size()
	for i in listSize:
		if (PlayerList[i].Id == id):
			PlayerList.remove_at(i)
			OnPlayerDisconnected.emit(i)

##
## Runs when the connection is successful and only runs on the hosts
##
func ConnectedToServer() -> void:
	print("Connected To Server")
	CurrPlayerInfo.Id = multiplayer.get_unique_id()
	SendPlayerInformation.rpc_id(SERVER_ID, CurrPlayerInfo.Name, CurrPlayerInfo.Id)
	
	OnMultiplayerRequest.emit(UniversalConstants.MultiplayerStatus.JOIN_GAME_ACCEPTED)

##
## Runs when the connection fails and only runs on the hosts
##
func ConnectionFailed() -> void:
	print("Connection FAILED")

func HandleMultiplayerRequest(request: UniversalConstants.MultiplayerStatus) -> void:
	print("Multiplayer request received: ", request, " | playerInfo | Name: ", CurrPlayerInfo.Name, " | ID: ", CurrPlayerInfo.Id)
	match request:
		UniversalConstants.MultiplayerStatus.NONE:
			pass

		UniversalConstants.MultiplayerStatus.HOST_GAME:
			HostGame()
			SendPlayerInformation(CurrPlayerInfo.Name, CurrPlayerInfo.Id)

		UniversalConstants.MultiplayerStatus.JOIN_GAME_REQUESTED:
			JoinGame()

		UniversalConstants.MultiplayerStatus.START_GAME:
			pass

		UniversalConstants.MultiplayerStatus.EXIT_GAME:
			pass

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

	print("Joining Game | playerCount: ", PlayerList.size())

@rpc("any_peer")
func SendPlayerInformation(plName: String, plId: int):
	var playerInfo: UniversalConstants.PlayerInfo = UniversalConstants.PlayerInfo.new()
	playerInfo.Name = plName
	playerInfo.Id = plId
	playerInfo.Score = 0

	var playerCount: int = PlayerList.size()
	var alreadyExists: bool = false
	for pIndex in playerCount:
		if (PlayerList[pIndex].Id == plId):
			alreadyExists = true
			print("Player Already Exists! | Id: ", plId, " | name: ", plName)
			break

	if (!alreadyExists):
		PlayerList.append(playerInfo)

	# Broadcast all the players info so everyone knows about it
	if (multiplayer.is_server()):
		for player in PlayerList:
			SendPlayerInformation.rpc(player.Name, player.Id)
