class_name MainGameplayManager
extends Node

#               PLAYER
@export var _spawnPoints: Array[Node2D]
@export var _playerHolder: Node

#               PLAYER
var _playerPrefab: Resource

#               SCRIPT REFERENCES
var _gameplayNetManager

const PLAYER: String = "Player_"

func _ready():
	_playerPrefab = load(UniversalConstants.PLAYER_N1_PREFAB_PATH)
	_gameplayNetManager = get_node(UniversalConstants.GAMEPLAY_NET_MANAGER_CS_PATH)

	_gameplayNetManager.OnInitialized.connect(InstantiatePlayerN1)

	MultiplayerManager.OnPlayerDisconnected.connect(RemovePlayerFromTree)

func InstantiatePlayersOld():
	var spawnIndex = 0
	# Instantiate players
	for player in MultiplayerManager.PlayerList:
		var currPlayer = _playerPrefab.instantiate() as Node2D
		currPlayer.name = PLAYER + str(player.Id)
		(currPlayer as PlayerController).PInfo = player
		_playerHolder.add_child(currPlayer)

		currPlayer.transform.origin = _spawnPoints[spawnIndex].transform.origin
		spawnIndex += 1

		# print("Instantiating Player | Name: ", currPlayer.name)
	
func InstantiatePlayerN1():
	# var clientInfoList = _gameplayNetManager.ClientInfoList
	# var clientInfoList = _gameplayNetManager.get("ClientInfoList")
	var spawnIndex = 0

	var clientIds = _gameplayNetManager.GetClientIDs()
	var idCount = clientIds.size()

	# Instantiate players
	for i in idCount:
		var currPlayer = _playerPrefab.instantiate() as Node2D
		currPlayer.name = PLAYER + str(clientIds[i])

		var pInfo = UniversalConstants.PlayerInfo.new()
		pInfo.Id = clientIds[i]
		(currPlayer as PlayerControllerN1).PInfo = pInfo
		if (i == 0):
			(currPlayer as PlayerControllerN1).MultUID = clientIds[i]

		_playerHolder.add_child(currPlayer)

		currPlayer.transform.origin = _spawnPoints[spawnIndex].transform.origin
		spawnIndex += 1

func RemovePlayerFromTree(childIndex: int):
	_playerHolder.get_child(childIndex).queue_free()
