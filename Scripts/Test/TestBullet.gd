class_name TestBullet
extends Node2D

var _direction: Vector2
var _startPos: Vector2

const SPEED_MULT: float = 200.0
const DESPAWN_DIFF: float = 800.0

func InputStats(direction: Vector2):
    _direction = direction
    _startPos = transform.origin

func _process(delta):
    var finalPos: Vector2 = transform.origin
    finalPos += _direction * delta * SPEED_MULT
    transform.origin = finalPos

func _physics_process(_delta):
    if (transform.origin.distance_squared_to(_startPos) >= DESPAWN_DIFF * DESPAWN_DIFF):
        queue_free()