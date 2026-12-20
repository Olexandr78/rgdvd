extends Node3D

var player: RGDVDVehicle
var speed_label: Label
var gear_label: Label

func _ready() -> void:
	_build_environment()
	_build_city()
	_build_player()
	_build_hud()

func _process(_delta: float) -> void:
	if is_instance_valid(player):
		speed_label.text = "%03d" % roundi(player.speed_kmh)
		gear_label.text = "KM/H     GEAR %d" % player.gear

func _build_environment() -> void:
	var world := WorldEnvironment.new()
	var environment := Environment.new()
	environment.background_mode = Environment.BG_SKY
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.11, 0.14, 0.23)
	environment.ambient_light_energy = 0.48
	environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	environment.fog_enabled = true
	environment.fog_light_color = Color(0.025, 0.04, 0.075)
	environment.fog_density = 0.006
	world.environment = environment
	add_child(world)
	var moon := DirectionalLight3D.new()
	moon.rotation_degrees = Vector3(-38, -28, 0)
	moon.light_color = Color(0.48, 0.58, 0.88)
	moon.light_energy = 0.55
	add_child(moon)

func _build_city() -> void:
	_add_box(self, "City ground", Vector3(0, -0.8, 0), Vector3(560, 1, 560), Color(0.035, 0.045, 0.065))
	var asphalt := Color(0.045, 0.052, 0.066)
	var sidewalk := Color(0.19, 0.2, 0.23)
	for i in range(-4, 5):
		var offset := float(i) * 62.0
		_add_box(self, "Cross street", Vector3(0, -0.12, offset), Vector3(560, 0.22, 17), asphalt)
		_add_box(self, "Main street", Vector3(offset, -0.12, 0), Vector3(17, 0.22, 560), asphalt)
		_add_box(self, "Sidewalk north", Vector3(0, 0.03, offset + 10.5), Vector3(560, 0.3, 3.5), sidewalk)
		_add_box(self, "Sidewalk south", Vector3(0, 0.03, offset - 10.5), Vector3(560, 0.3, 3.5), sidewalk)
	var rng := RandomNumberGenerator.new()
	rng.seed = 78241
	for x in range(-4, 5):
		for z in range(-4, 5):
			if abs(x) <= 1 and abs(z) <= 1:
				continue
			var center := Vector3(x * 62.0 + 29.0, 0, z * 62.0 + 29.0)
			var width := rng.randf_range(22.0, 34.0)
			var depth := rng.randf_range(22.0, 34.0)
			var height := rng.randf_range(13.0, 48.0)
			var facade := Color(rng.randf_range(0.055, 0.19), rng.randf_range(0.07, 0.21), rng.randf_range(0.11, 0.28))
			_add_box(self, "Night city building", center + Vector3.UP * height * 0.5, Vector3(width, height, depth), facade)
			for floor in range(2, int(height / 4.0)):
				for side in [-1, 1]:
					if rng.randf() < 0.3:
						continue
					var window_color := Color(0.04, 0.55, 0.9) if rng.randf() > 0.55 else Color(0.95, 0.56, 0.2)
					var window_mat := StandardMaterial3D.new()
					window_mat.albedo_color = window_color
					window_mat.emission_enabled = true
					window_mat.emission = window_color
					window_mat.emission_energy_multiplier = 1.4
					_add_box(self, "Illuminated windows", center + Vector3(side * (width * 0.5 + 0.03), floor * 3.1, 0), Vector3(0.04, 1.15, 1.55), window_color, window_mat)

func _build_player() -> void:
	player = RGDVDVehicle.new()
	player.name = "Player car"
	player.position = Vector3(0, 1.4, -18)
	add_child(player)
	var camera_rig := RGDVChaseCamera.new()
	camera_rig.name = "Chase camera"
	camera_rig.target = player
	add_child(camera_rig)
	var camera := Camera3D.new()
	camera.name = "Camera3D"
	camera.current = true
	camera_rig.add_child(camera)
	camera.position = Vector3(0, 0.3, 8.5)
	camera_rig.spring_length = 8.5

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var panel := PanelContainer.new()
	panel.position = Vector2(24, 24)
	panel.custom_minimum_size = Vector2(300, 76)
	layer.add_child(panel)
	var title := Label.new()
	title.text = "RGDVD  /  NIGHT RUN"
	title.add_theme_font_size_override("font_size", 22)
	panel.add_child(title)
	var speed_panel := PanelContainer.new()
	speed_panel.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
	speed_panel.position = Vector2(-250, -142)
	speed_panel.custom_minimum_size = Vector2(220, 112)
	layer.add_child(speed_panel)
	var column := VBoxContainer.new()
	speed_panel.add_child(column)
	speed_label = Label.new()
	speed_label.text = "000"
	speed_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	speed_label.add_theme_font_size_override("font_size", 42)
	column.add_child(speed_label)
	gear_label = Label.new()
	gear_label.text = "KM/H     GEAR 1"
	gear_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	column.add_child(gear_label)

func _add_box(parent: Node3D, label: String, at: Vector3, size: Vector3, color: Color, override: Material = null) -> void:
	var body := StaticBody3D.new()
	body.name = label
	body.position = at
	var mesh := BoxMesh.new()
	mesh.size = size
	var visual := MeshInstance3D.new()
	visual.mesh = mesh
	var mat := override
	if mat == null:
		mat = StandardMaterial3D.new()
		mat.albedo_color = color
	visual.material_override = mat
	body.add_child(visual)
	var collider := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	collider.shape = shape
	body.add_child(collider)
	parent.add_child(body)
