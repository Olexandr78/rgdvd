extends SpringArm3D
class_name RGDVChaseCamera

@export var target: Node3D
@export var follow_speed := 5.5
@export var look_ahead := 4.0
@onready var camera: Camera3D = $Camera3D

func _ready() -> void:
	spring_length = 8.5
	position = Vector3(0, 3.1, 0)
	if target:
		global_position = target.global_position + Vector3(0, 3.1, 8.5)

func _process(delta: float) -> void:
	if not is_instance_valid(target):
		return
	var desired := target.global_position + Vector3.UP * 2.9
	global_position = global_position.lerp(desired, 1.0 - exp(-follow_speed * delta))
	var velocity := Vector3.ZERO
	if target is RigidBody3D:
		velocity = target.linear_velocity
	var look_point := target.global_position - target.global_basis.z * look_ahead + Vector3.UP * 1.1
	look_at(look_point, Vector3.UP)
	if camera:
		camera.fov = lerpf(68.0, 82.0, clampf(velocity.length() / 48.0, 0.0, 1.0))
