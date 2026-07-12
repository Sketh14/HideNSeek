class_name UniversalConstants

const GRAVITY: float = 980.0
const GRAVITY_VEC: Vector2 = Vector2(0.0, 1.0)

enum PlayerInputState {
	IDLE = 0,
	LEFT = (1 << 0),
	RIGHT = (1 << 1),
	FORWARD = (1 << 2),
	BACKWARD = (1 << 3),
	JUMP = (1 << 4),
	ROLL = (1 << 5),
	INTERACT = (1 << 6),
	SHOOT = (1 << 7),
}

enum PlayerState {
	IDLE = 0,
	MOVING = (1 << 0),
	INTERACTING = (1 << 1),
	INTERACTED = (1 << 2),
}

enum MultiplayerStatus {
	NONE = 0,
	HOST_GAME = 1,
	JOIN_GAME_REQUESTED = 2,
	JOIN_GAME_ACCEPTED = 3,
	START_GAME = 4,
	EXIT_GAME = 5,
}

const MAIN_GAMEPLAY_SCENE_PATH = "res://Scenes/MainGameplay.tscn"
const MAIN_GAMEPLAY_N1_SCENE_PATH = "res://Scenes/MainGameplayN1.tscn"
const MAIN_GAMEPLAY_MANAGER_PATH = "MainGameplay/MainGameplayManager"

const BULLET_PREFAB_PATH = "res://Prefab/Bullet_Prefab.tscn"
const PLAYER_PREFAB_PATH = "res://Prefab/Player_Prefab.tscn"

const LOBBY_SCENE_PATH = ""

class PlayerInfo:
	var Name: String
	var Id: int
	var Score: int

const LOBBY_MANAGER_CS_PATH = "/root/Lobby/LobbyManagerCS"
const INPUT_MANAGER_CS_PATH = "/root/MainGameplay/InputManagerCS"
const GAMEPLAY_NET_MANAGER_CS_PATH = "/root/MainGameplay/GameplayNetManagerCS"

const PLAYER_N1_PREFAB_PATH = "res://Prefab/Player_PrefabN1.tscn"

# 			TEST
const TEST_INPUT_MANAGER_PREFAB_PATH = "res://Prefab/Test/input_manager_cs.tscn"
