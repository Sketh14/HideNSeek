class_name MainGameplayManager
extends Node

#               PLAYER
@export var _spawnPoints: Array[Node2D]
@export var _playerHolder: Node

#               PLAYER
var _playerPrefab: Resource

const PLAYER: String = "Player_"

func _ready():
	_playerPrefab = load(UniversalConstants.PLAYER_PREFAB_PATH)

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

	MultiplayerManager.OnPlayerDisconnected.connect(RemovePlayerFromTree)

func RemovePlayerFromTree(childIndex: int):
	_playerHolder.get_child(childIndex).queue_free()
