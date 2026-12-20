extends RigidBody3D
class_name RGDVDVehicle

@export var engine_force := 12500.0
@export var brake_force := 18000.0
@export var max_speed_kmh := 245.0
@export var steering_angle := 0.48
@export var suspension_rest := 0.42
@export var suspension_stiffness := 36000.0
@export var suspension_damping := 4800.0
@export var tire_grip := 8.5
@export var handbrake_grip := 2.0

var steer_input := 0.0
var throttle_input := 0.0
var brake_input := 0.0
var handbrake_input := false
var wheel_nodes: Array[MeshInstance3D] = []
var wheel_spin := 0.0
var speed_kmh: float:
	get: return linear_velocity.length() * 3.6
var gear: int:
	get: return clampi(int(speed_kmh / 42.0) + 1, 1, 6)

const WHEEL_OFFSETS := [
	Vector3(-0.88, 0.0, -1.38), Vector3(0.88, 0.0, -1.38),
	Vector3(-0.88, 0.0, 1.38), Vector3(0.88, 0.0, 1.38)
]

func _ready() -> void:
	mass = 1420.0
	linear_damp = 0.08
	angular_damp = 1.8
	continuous_cd = true
	can_sleep = false
	_build_visuals()

func _physics_process(delta: float) -> void:
	throttle_input = Input.get_action_strength("accelerate")
	brake_input = Input.get_action_strength("brake")
	steer_input = Input.get_action_strength("steer_right") - Input.get_action_strength("steer_left")
	handbrake_input = Input.is_action_pressed("handbrake")
	var forward := -global_basis.z
	var speed := linear_velocity.length()
	if throttle_input > 0.0 and speed_kmh < max_speed_kmh:
		apply_central_force(forward * engine_force * throttle_input)
	if brake_input > 0.0:
		if linear_velocity.dot(forward) > 1.2:
			apply_central_force(-forward * brake_force * brake_input)
		else:
			apply_central_force(forward * engine_force * 0.42 * brake_input)
	_apply_suspension_and_tires(delta)
	var steer_factor := clampf(speed / 5.0, 0.0, 1.0)
	var yaw := -steer_input * steering_angle * steer_factor
	apply_torque(Vector3.UP * yaw * mass * 5.0)
	linear_velocity *= 1.0 - minf(delta * (0.025 if not handbrake_input else 0.012), 0.08)
	wheel_spin += speed * delta * 2.2
	for i in wheel_nodes.size():
		var wheel := wheel_nodes[i]
		wheel.rotation.x = wheel_spin
		if i < 2:
			wheel.rotation.y = -steer_input * 0.42
	_update_body_pitch_roll()

func _apply_suspension_and_tires(_delta: float) -> void:
	var space := get_world_3d().direct_space_state
	for i in WHEEL_OFFSETS.size():
		var origin := global_transform * (WHEEL_OFFSETS[i] + Vector3.UP * 0.15)
		var target := origin - global_basis.y * (suspension_rest + 0.9)
		var query := PhysicsRayQueryParameters3D.create(origin, target)
		query.exclude = [get_rid()]
		var hit := space.intersect_ray(query)
		if hit.is_empty():
			continue
		var distance := origin.distance_to(hit.position)
		var compression := suspension_rest + 0.39 - distance
		var point_velocity := linear_velocity + angular_velocity.cross(hit.position - global_position)
		var spring_force := maxf(0.0, compression * suspension_stiffness - point_velocity.dot(global_basis.y) * suspension_damping)
		apply_force(global_basis.y * spring_force, hit.position - global_position)
		var local_velocity := global_basis.inverse() * point_velocity
		var grip := handbrake_grip if handbrake_input and i >= 2 else tire_grip
		var lateral_force := -global_basis.x * local_velocity.x * mass * grip * 0.25
		apply_force(lateral_force, hit.position - global_position)

func _build_visuals() -> void:
	var body_mat := _material(Color(0.42, 0.025, 0.018), 0.72, 0.42)
	var glass_mat := _material(Color(0.025, 0.075, 0.12), 0.45, 0.82)
	var tire_mat := _material(Color(0.012, 0.014, 0.018), 0.0, 0.12)
	_add_box("Lower body", Vector3(0, 0.68, 0), Vector3(1.9, 0.58, 4.35), body_mat)
	_add_box("Cabin", Vector3(0, 1.22, -0.22), Vector3(1.58, 0.62, 2.1), body_mat)
	_add_box("Windshield", Vector3(0, 1.25, 0.84), Vector3(1.48, 0.48, 0.045), glass_mat)
	_add_box("Rear glass", Vector3(0, 1.25, -1.28), Vector3(1.48, 0.48, 0.045), glass_mat)
	var wheel_mesh := CylinderMesh.new()
	wheel_mesh.top_radius = 0.39
	wheel_mesh.bottom_radius = 0.39
	wheel_mesh.height = 0.24
	for offset in WHEEL_OFFSETS:
		var wheel := MeshInstance3D.new()
		wheel.mesh = wheel_mesh
		wheel.material_override = tire_mat
		wheel.position = offset + Vector3.UP * -0.15
		wheel.rotation.z = PI * 0.5
		add_child(wheel)
		wheel_nodes.append(wheel)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(1.9, 1.1, 4.35)
	collision.shape = shape
	collision.position = Vector3(0, 0.75, 0)
	add_child(collision)

func _add_box(label: String, at: Vector3, size: Vector3, mat: Material) -> void:
	var mesh := BoxMesh.new()
	mesh.size = size
	var instance := MeshInstance3D.new()
	instance.name = label
	instance.mesh = mesh
	instance.material_override = mat
	instance.position = at
	add_child(instance)

func _material(color: Color, metallic: float, roughness: float) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.metallic = metallic
	mat.roughness = roughness
	return mat

func _update_body_pitch_roll() -> void:
	var local_velocity := global_basis.inverse() * linear_velocity
	var target_roll := clampf(-steer_input * speed_kmh / 245.0 * 0.11, -0.11, 0.11)
	var target_pitch := clampf(-local_velocity.z / 90.0, -0.06, 0.06)
	# Visual body lean is intentionally subtle; chassis physics stays on the rigid body.
