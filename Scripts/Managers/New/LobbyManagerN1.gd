class_name LobbyManagerN1
extends Node

var _lobbyManagerCS = Node			# LobbyManagerCS

var _gameStarted: bool
var _currentScene: Node

func _ready() -> void:
	_lobbyManagerCS = get_node(UniversalConstants.LOBBY_MANAGER_CS_PATH)
	_lobbyManagerCS.OnGameStatusChange.connect(StartGame)

	_currentScene = get_node("/root/Lobby")


func StartGame():
	print("Start Game Bt clicked")

	if (_gameStarted): return

	const LOAD_CHECK_TIME: float = 0.5

	var loadStatus
	var loadProgress: Array[float]

	ResourceLoader.load_threaded_request(UniversalConstants.MAIN_GAMEPLAY_N1_SCENE_PATH)
	print("Loading Main Gameplay")

	while (true):
		await get_tree().create_timer(LOAD_CHECK_TIME).timeout

		loadStatus = ResourceLoader.load_threaded_get_status(UniversalConstants.MAIN_GAMEPLAY_N1_SCENE_PATH, loadProgress)

		if (loadStatus == ResourceLoader.THREAD_LOAD_LOADED):
			var loadedScene = ResourceLoader.load_threaded_get(UniversalConstants.MAIN_GAMEPLAY_N1_SCENE_PATH)

			if (loadedScene != null):
				var mainGameplayInstance = loadedScene.instantiate()
				get_tree().root.add_child(mainGameplayInstance)

				# get_tree().current_scene.queue_free()
				# get_tree().current_scene = mainGameplayInstance

				_gameStarted = true
				print("Loaded Main Gameplay")
				
				_currentScene.queue_free()

			else:
				print("Failed to load Main Gameplay")
		elif (loadStatus == ResourceLoader.THREAD_LOAD_IN_PROGRESS):
			print("Loading progress: ", loadProgress[0] * 100.0)
			pass
		elif (loadStatus == ResourceLoader.THREAD_LOAD_FAILED):
			print("Main Gameplay Loading Failed")
