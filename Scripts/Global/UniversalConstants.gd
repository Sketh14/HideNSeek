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

const MAIN_GAMEPLAY_PATH = "res://Scenes/MainGameplay.tscn"

# ------------------------------------------------------ TEST ------------------------------------------------------ 
const BULLET_PATH = "res://Prefab/Bullet_Prefab.tscn"
# ------------------------------------------------------ TEST ------------------------------------------------------ 

class PlayerInfo:
    var Name: String
    var Id: int