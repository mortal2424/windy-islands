extends Node3D

const GRASS := Color("#87b75c")
const STONE := Color("#ac8275")
const GOLD := Color("#ffc95c")
const TEAL := Color("#287e84")

var hero := CharacterBody3D.new()
var raccoon := Node3D.new()
var wing: Node3D
var camera := Camera3D.new()
var ui: CanvasLayer
var status: Label
var goal: Label
var controls: Control
var beacon: MeshInstance3D
var compass: Node3D
var feathers: Array[Node3D] = []
const WARDROBE_SCRIPT := preload("res://wardrobe.gd")
const SAVE_PATH := "user://wardrobe.cfg"

var wardrobe: PanelContainer
var wardrobe_open := false
var appearance := ConfigFile.new()
var raccoon_model := Node3D.new()
var capybara_model := Node3D.new()
var clothing: Node3D
var jump_requested := false
var glide_requested := false
var glider := false
var feather_count := 0
var checkpoint := Vector3(0, 0.2, 8.3)
var camera_heading := 0.0
var elapsed := 0.0
var finished := false
var found_compass := false
var update_button: Button
var update_url := ""

func _ready() -> void:
	build_world()
	build_hero()
	build_hud()
	add_child(camera)
	camera.fov = 61
	camera.position = hero.position + Vector3(0, 5, 8)
	camera.look_at(hero.position + Vector3.UP)
	add_child(update_button_request())
	$ReleaseCheck.check()

func material(color: Color, glow := false) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = 0.86
	m.emission_enabled = glow
	m.emission = color
	return m

func mesh(parent: Node3D, shape: Mesh, location: Vector3, color: Color, glow := false) -> MeshInstance3D:
	var instance := MeshInstance3D.new()
	instance.mesh = shape
	instance.material_override = material(color, glow)
	parent.add_child(instance)
	instance.position = location
	return instance

func block(parent: Node3D, location: Vector3, size: Vector3, color: Color, solid := false) -> MeshInstance3D:
	var shape := BoxMesh.new()
	shape.size = size
	var instance := mesh(parent, shape, location, color)
	if solid:
		var body := StaticBody3D.new()
		var collider := CollisionShape3D.new()
		var box := BoxShape3D.new()
		box.size = size
		collider.shape = box
		body.add_child(collider)
		instance.add_child(body)
	return instance

func oval(parent: Node3D, location: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var shape := SphereMesh.new()
	shape.radial_segments = 14
	shape.rings = 7
	var instance := mesh(parent, shape, location, color)
	instance.scale = size
	return instance

func cylinder(parent: Node3D, location: Vector3, top: float, bottom: float, height: float, color: Color, sides := 12) -> MeshInstance3D:
	var shape := CylinderMesh.new()
	shape.top_radius = top
	shape.bottom_radius = bottom
	shape.height = height
	shape.radial_segments = sides
	shape.rings = 0
	return mesh(parent, shape, location, color)

func island(center: Vector3, width: float, depth: float) -> void:
	block(self, center + Vector3.DOWN * 0.7, Vector3(width, 1.4, depth), GRASS, true)
	cylinder(self, center + Vector3.DOWN * 1.28, 0.66, 0.66, 0.36, Color("#617942"), 8).scale = Vector3(width * 0.76, 1, depth * 0.76)
	var rock := cylinder(self, center + Vector3.DOWN * 3.4, 0.68, 0.19, 5, STONE, 8)
	rock.scale = Vector3(width * 0.72, 1, depth * 0.72)

func tree(at: Vector3) -> void:
	cylinder(self, at + Vector3.UP * 0.8, 0.14, 0.27, 1.6, Color("#976350"), 7)
	oval(self, at + Vector3(0, 1.95, 0), Vector3(1.8, 2, 1.65), Color("#4b9266"))
	oval(self, at + Vector3(-0.55, 1.65, 0.05), Vector3(1.25, 1.2, 1.4), Color("#69a765"))

func house(at: Vector3, color: Color) -> void:
	block(self, at + Vector3.UP, Vector3(2.35, 2, 2.3), color, true)
	var roof := cylinder(self, at + Vector3.UP * 2.38, 0.02, 1.94, 0.9, Color("#c66448"), 4)
	roof.rotation.y = PI / 4
	block(self, at + Vector3(0, 0.52, 1.16), Vector3(0.48, 1.05, 0.05), Color("#6b5150"))
	for x in [-0.77, 0.77]:
		block(self, at + Vector3(x, 1.2, 1.17), Vector3(0.38, 0.43, 0.08), GOLD)

func build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = Sky.new()
	var sky := ProceduralSkyMaterial.new()
	sky.sky_top_color = Color("#3e98d2")
	sky.sky_horizon_color = Color("#b7e7ee")
	sky.ground_horizon_color = Color("#c0e6ea")
	sky.ground_bottom_color = Color("#82b3d8")
	env.sky.sky_material = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("#d7eaff")
	env.ambient_light_energy = 0.52
	var world := WorldEnvironment.new()
	world.environment = env
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-46, -32, 0)
	sun.light_color = Color("#fff2d2")
	sun.light_energy = 0.81
	sun.shadow_enabled = true
	add_child(sun)
	island(Vector3.ZERO, 21, 22)
	island(Vector3(0, 0, -24), 12, 12)
	island(Vector3(12.5, -0.35, -10), 7, 6)
	for i in range(9):
		block(self, Vector3(0, -0.1, -11.4 - i * 0.76), Vector3(2.7, 0.33, 0.74), Color("#ae7554"), true)
		for x in [-1.28, 1.28]:
			if i % 2 == 0:
				block(self, Vector3(x, 0.37, -11.4 - i * 0.76), Vector3(0.12, 0.85, 0.12), Color("#805749"))
	for i in range(8):
		block(self, Vector3(0, 0.016, 7.5 - i * 2.4), Vector3(2.45, 0.032, 2.38), Color("#ddbe88"))
	house(Vector3(-4, 0, -2), Color("#f3d8a5"))
	house(Vector3(4.3, 0, -4), Color("#f5e2b2"))
	house(Vector3(-5.3, 0, -7), Color("#e6b68b"))
	for at in [Vector3(-7,0,5), Vector3(8,0,4), Vector3(8,0,-7), Vector3(-8,0,-9), Vector3(4,0,-24), Vector3(-4,0,-22)]:
		tree(at)
	var rng := RandomNumberGenerator.new()
	rng.seed = 811
	for i in range(32):
		var x := rng.randf_range(-36, 36)
		var z := rng.randf_range(-43, 12)
		oval(self, Vector3(x, rng.randf_range(-6, -3.5), z), Vector3(rng.randf_range(3,7), 0.85, 2.4), Color("#eaf6f7"))
	for i in range(35):
		var x := rng.randf_range(2.2, 9.8) * (1 if i % 2 == 0 else -1)
		var z := rng.randf_range(-9, 9)
		oval(self, Vector3(x, 0.12, z), Vector3(0.18, 0.24, 0.18), Color("#f9cc6b") if i % 3 == 0 else Color("#ae84c9"))
	oval(self, Vector3(-5, 3.45, 7.5), Vector3(5.5, 2.6, 3), TEAL)
	oval(self, Vector3(-5, 1.0, 7.5), Vector3(3.4, 1.05, 1.8), Color("#b87353"))
	for x in [-6, -4]:
		cylinder(self, Vector3(x, 2.1, 7.5), 0.043, 0.043, 2, GOLD)
	for at in [Vector3(-8, 0, 7), Vector3(7, 0, 1), Vector3(-7, 0, -3), Vector3(5, 0, -10)]:
		for i in range(5):
			var clump := oval(self, at + Vector3(rng.randf_range(-0.75, 0.75), 0.22, rng.randf_range(-0.75, 0.75)), Vector3(0.16, 0.65, 0.16), Color("#62945c"))
			clump.rotation.z = rng.randf_range(-0.54, 0.54)
	for i in range(5):
		cylinder(self, Vector3(0, 0.43 + i * 0.83, -25.7), 0.85 - i * 0.055, 0.90 - i * 0.055, 0.85, Color("#f0dbc0") if i % 2 == 0 else Color("#bf695c"))
	beacon = cylinder(self, Vector3(0, 4.3, -25.7), 0.66, 0.66, 0.64, Color("#70656a"))
	cylinder(self, Vector3(0, 4.85, -25.7), 0.08, 0.94, 0.65, TEAL)
	block(self, Vector3(11.2, 1.0, -12.15), Vector3(5.2, 2.7, 0.9), STONE, true)
	block(self, Vector3(10, 2.9, -11.35), Vector3(0.52, 5.8, 0.33), Color("#65cde8"))
	for i in range(8):
		var wind := TorusMesh.new()
		wind.inner_radius = 1.71
		wind.outer_radius = 1.78
		var ring := mesh(self, wind, Vector3(7, 0.65 + i * 0.54, -8), Color("#8dddff"), true)
		ring.scale.x = 0.88 + i * 0.045
	for at in [Vector3(0,0.85,1), Vector3(-3,0.85,-5.5), Vector3(4.3,0.92,-7), Vector3(7,2.8,-8), Vector3(0,0.9,-20)]:
		var token := oval(self, at, Vector3(0.32, 0.56, 0.18), GOLD)
		token.material_override = material(GOLD, true)
		feathers.append(token)
	compass = oval(self, Vector3(13,0.8,-11.2), Vector3(0.72,0.72,0.28), GOLD)
	compass.add_child(make_compass_ring())

func make_compass_ring() -> MeshInstance3D:
	var ring := TorusMesh.new()
	ring.inner_radius = 0.5
	ring.outer_radius = 0.63
	var instance := MeshInstance3D.new()
	instance.mesh = ring
	instance.material_override = material(TEAL, true)
	instance.rotation.x = PI / 2
	return instance

func build_hero() -> void:
	add_child(hero)
	hero.position = checkpoint
	hero.floor_snap_length = 0.22
	var collider := CollisionShape3D.new()
	var shape := CapsuleShape3D.new()
	shape.radius = 0.31
	shape.height = 1.22
	collider.shape = shape
	collider.position.y = 0.61
	hero.add_child(collider)
	hero.add_child(raccoon)
	raccoon.add_child(raccoon_model)
	raccoon.add_child(capybara_model)
	var fur := Color("#827877")
	var dark := Color("#393345")
	var cream := Color("#f1d7ae")
	oval(raccoon_model, Vector3(0,0.51,0), Vector3(0.68,0.74,0.56), fur)
	oval(raccoon_model, Vector3(0,0.92,-0.05), Vector3(0.85,0.67,0.7), fur)
	oval(raccoon_model, Vector3(0,0.82,-0.29), Vector3(0.6,0.3,0.34), cream)
	oval(raccoon_model, Vector3(0,0.87,-0.47), Vector3(0.16,0.12,0.13), dark)
	for x in [-1, 1]:
		oval(raccoon_model, Vector3(x*0.31,1.19,0), Vector3(0.24,0.29,0.19), dark)
		oval(raccoon_model, Vector3(x*0.21,0.98,-0.32), Vector3(0.29,0.21,0.16), dark)
		oval(raccoon_model, Vector3(x*0.19,1.01,-0.397), Vector3(0.083,0.099,0.056), cream)
		oval(raccoon_model, Vector3(x*0.18,0.15,-0.04), Vector3(0.26,0.26,0.4), dark)
		oval(raccoon_model, Vector3(x*0.35,0.52,-0.04), Vector3(0.22,0.45,0.23), fur)
	for i in range(5):
		oval(raccoon_model, Vector3(-0.13-i*0.048,0.34+i*0.035,0.3+i*0.123), Vector3(0.34-i*0.032,0.27-i*0.026,0.27), dark if i%2 == 0 else cream)
	build_capybara()
	clothing = Node3D.new()
	raccoon.add_child(clothing)
	wing = Node3D.new()
	raccoon.add_child(wing)
	for side in [-1, 1]:
		var sail := ImmediateMesh.new()
		var fabric := material(Color("#e8864e"))
		fabric.cull_mode = BaseMaterial3D.CULL_DISABLED
		sail.surface_begin(Mesh.PRIMITIVE_TRIANGLES, fabric)
		for vertex in [Vector3(0,1.63,-0.72), Vector3(side*1.89,1.49,0.46), Vector3(0,1.69,0.29)]:
			sail.surface_set_normal(Vector3.UP)
			sail.surface_add_vertex(vertex)
		sail.surface_end()
		mesh(wing, sail, Vector3.ZERO, Color("#e8864e")).material_override = fabric
		var spar := block(wing, Vector3(side*0.89,1.56,-0.13), Vector3(2.12,0.045,0.055), Color("#f1bb78"))
		spar.rotation.y = side * -0.55
		var wire := block(wing, Vector3(side*0.31,1.33,0), Vector3(0.045,0.55,0.045), Color("#745047"))
		wire.rotation.z = -side * 0.18
	wing.hide()

func build_capybara() -> void:
	var fur := Color("#ac7753")
	var muzzle := Color("#d4a979")
	var dark := Color("#49352f")
	oval(capybara_model, Vector3(0,0.42,0.12), Vector3(0.79,0.68,0.76), fur)
	oval(capybara_model, Vector3(0,0.87,-0.13), Vector3(0.71,0.67,0.65), fur)
	oval(capybara_model, Vector3(0,0.76,-0.38), Vector3(0.65,0.45,0.64), muzzle)
	for side in [-1, 1]:
		oval(capybara_model, Vector3(side*0.26,1.18,0.04), Vector3(0.22,0.24,0.16), dark)
		oval(capybara_model, Vector3(side*0.24,1.18,-0.025), Vector3(0.115,0.14,0.095), muzzle)
		oval(capybara_model, Vector3(side*0.278,0.97,-0.32), Vector3(0.11,0.11,0.115), dark)
		oval(capybara_model, Vector3(side*0.11,0.81,-0.681), Vector3(0.07,0.047,0.03), dark)
		oval(capybara_model, Vector3(side*0.2,0.15,0.03), Vector3(0.27,0.27,0.35), dark)
		oval(capybara_model, Vector3(side*0.34,0.44,-0.09), Vector3(0.24,0.43,0.25), fur)

func dress(which_hero: int, outfit: int) -> void:
	raccoon_model.visible = which_hero == 0
	capybara_model.visible = which_hero == 1
	for item in clothing.get_children():
		clothing.remove_child(item)
		item.queue_free()
	match outfit:
		0:
			oval(clothing, Vector3(0,0.69,0), Vector3(0.76,0.22,0.69), GOLD)
			oval(clothing, Vector3(0.29,0.66,0.28), Vector3(0.23,0.13,0.72), GOLD)
			oval(clothing, Vector3(0,0.49,0.37), Vector3(0.4,0.46,0.31), TEAL)
			for side in [-1,1]:
				oval(clothing, Vector3(side*0.16,1.19,-0.18), Vector3(0.28,0.21,0.16), Color("#b46d3e"))
				oval(clothing, Vector3(side*0.16,1.2,-0.245), Vector3(0.2,0.15,0.065), Color("#7cc4d2"))
		1:
			oval(clothing, Vector3(0,0.46,0.1), Vector3(0.85,0.62,0.82), Color("#d98b36"))
			cylinder(clothing, Vector3(0,1.245,-0.08), 0.48, 0.5, 0.056, GOLD)
			oval(clothing, Vector3(0,1.29,-0.08), Vector3(0.67,0.29,0.62), GOLD)
			for side in [-1,1]:
				oval(clothing, Vector3(side*0.2,0.13,-0.04), Vector3(0.3,0.24,0.42), Color("#c6614a"))
		2:
			oval(clothing, Vector3(0,0.48,0.08), Vector3(0.89,0.69,0.82), Color("#a58bc6"))
			oval(clothing, Vector3(0,0.72,0), Vector3(0.82,0.18,0.75), Color("#e9dbb9"))
			oval(clothing, Vector3(0,0.48,0.44), Vector3(0.56,0.5,0.36), Color("#eadccb"))
			var antenna := cylinder(clothing, Vector3(0.23,1.29,0.04), 0.032, 0.039, 0.37, Color("#e5dbd2"))
			antenna.rotation.z = -0.22
			oval(clothing, Vector3(0.27,1.48,0.04), Vector3(0.18,0.18,0.18), Color("#ffca78"))

func build_hud() -> void:
	ui = CanvasLayer.new()
	add_child(ui)
	controls = preload("res://touch_controls.gd").new()
	ui.add_child(controls)
	controls.jump.connect(request_jump)
	controls.glide.connect(toggle_glider)
	controls.turn.connect(turn_camera)

	var top := MarginContainer.new()
	top.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	top.add_theme_constant_override("margin_left", 18)
	top.add_theme_constant_override("margin_right", 18)
	top.add_theme_constant_override("margin_top", 12)
	top.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(top)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 9)
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	top.add_child(row)
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", WARDROBE_SCRIPT.surface(Color("#17394fdc"), 17, Color("#b8d9d077")))
	card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	row.add_child(card)
	var text_row := VBoxContainer.new()
	text_row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	card.add_child(text_row)
	goal = hud_label(19)
	status = hud_label(13)
	status.modulate = Color("#f9d892")
	text_row.add_child(goal)
	text_row.add_child(status)
	var spacer := Control.new()
	spacer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	spacer.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(spacer)
	var wardrobe_button := Button.new()
	wardrobe_button.text = "Герои"
	WARDROBE_SCRIPT.style_button(wardrobe_button, true)
	wardrobe_button.focus_mode = Control.FOCUS_NONE
	wardrobe_button.pressed.connect(open_wardrobe)
	row.add_child(wardrobe_button)
	update_button = Button.new()
	update_button.text = "Обновления"
	WARDROBE_SCRIPT.style_button(update_button)
	update_button.focus_mode = Control.FOCUS_NONE
	update_button.pressed.connect(on_update_pressed)
	row.add_child(update_button)

	wardrobe = WARDROBE_SCRIPT.new()
	ui.add_child(wardrobe)
	wardrobe.set_anchors_and_offsets_preset(Control.PRESET_CENTER_RIGHT)
	wardrobe.offset_left = -290
	wardrobe.offset_right = -18
	wardrobe.offset_top = -120
	wardrobe.offset_bottom = 122
	wardrobe.dismissed.connect(close_wardrobe)
	wardrobe.chosen.connect(save_appearance)
	appearance.load(SAVE_PATH)
	wardrobe.hero_index = clampi(int(appearance.get_value("style", "hero", 0)), 0, 1)
	for i in range(2):
		wardrobe.outfit_indices[i] = clampi(int(appearance.get_value("style", "outfit_%d" % i, 0)), 0, 2)
	wardrobe.update_labels()
	dress(wardrobe.hero_index, wardrobe.outfit_indices[wardrobe.hero_index])
	wardrobe.hide()
	refresh_hud()

func save_appearance(which_hero: int, outfit: int) -> void:
	dress(which_hero, outfit)
	appearance.set_value("style", "hero", which_hero)
	appearance.set_value("style", "outfit_%d" % which_hero, outfit)
	appearance.save(SAVE_PATH)

func open_wardrobe() -> void:
	if wardrobe_open:
		return
	wardrobe_open = true
	jump_requested = false
	glide_requested = false
	controls.reset_input()
	controls.hide()
	wardrobe.show()
	wardrobe.hero_value.grab_focus()

func close_wardrobe() -> void:
	wardrobe_open = false
	wardrobe.hide()
	controls.show()

func hud_label(font_size: int) -> Label:
	var label := Label.new()
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_outline_color", Color("#233448"))
	label.add_theme_constant_override("outline_size", 2)
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return label

func refresh_hud() -> void:
	if finished:
		goal.text = "Маяк зажжён!"
		status.text = "Найди компас за водопадом" if not found_compass else "Маяк зажжён, тайник найден"
	elif feather_count < 3:
		goal.text = "Собери 3 ветропёрышка   %s/3" % feather_count
		status.text = "Планер взлетает с земли · X / B"
	else:
		goal.text = "Дойди до маяка через мост"
		status.text = "Можешь слетать за водопад и поискать тайник"

func update_button_request() -> Node:
	var updater := preload("res://release_check.gd").new()
	updater.name = "ReleaseCheck"
	updater.available.connect(func(url: String, version: String) -> void:
		update_url = url
		update_button.text = "Скачать " + version
	)
	updater.completed.connect(func() -> void:
		if update_url.is_empty():
			update_button.text = "Обновления"
	)
	return updater

func on_update_pressed() -> void:
	if not update_url.is_empty():
		OS.shell_open(update_url)
	else:
		update_button.text = "Проверка…"
		$ReleaseCheck.check()

func request_jump() -> void:
	jump_requested = true

func toggle_glider() -> void:
	glide_requested = true

func turn_camera(amount: float) -> void:
	camera_heading = wrapf(camera_heading + amount, -PI, PI)

func _input(event: InputEvent) -> void:
	if wardrobe_open:
		if (event is InputEventJoypadButton and event.pressed and event.button_index in [JOY_BUTTON_B, JOY_BUTTON_BACK]) or (event is InputEventKey and event.pressed and event.physical_keycode == KEY_ESCAPE):
			close_wardrobe()
			get_viewport().set_input_as_handled()
		return
	if event is InputEventJoypadButton and event.pressed:
		match event.button_index:
			JOY_BUTTON_A: request_jump()
			JOY_BUTTON_X, JOY_BUTTON_B: toggle_glider()
			JOY_BUTTON_START: open_wardrobe()
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_SPACE: request_jump()
			KEY_E: toggle_glider()
			KEY_TAB: open_wardrobe()

func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_APPLICATION_PAUSED:
		jump_requested = false
		glide_requested = false
		if is_instance_valid(controls):
			controls.reset_input()

func movement_input(delta: float) -> Vector2:
	var move: Vector2 = controls.movement
	if Input.is_physical_key_pressed(KEY_W) or Input.is_physical_key_pressed(KEY_UP):
		move.y -= 1
	if Input.is_physical_key_pressed(KEY_S) or Input.is_physical_key_pressed(KEY_DOWN):
		move.y += 1
	if Input.is_physical_key_pressed(KEY_A) or Input.is_physical_key_pressed(KEY_LEFT):
		move.x -= 1
	if Input.is_physical_key_pressed(KEY_D) or Input.is_physical_key_pressed(KEY_RIGHT):
		move.x += 1
	for device in Input.get_connected_joypads():
		var stick := Vector2(Input.get_joy_axis(device, JOY_AXIS_LEFT_X), Input.get_joy_axis(device, JOY_AXIS_LEFT_Y))
		if stick.length() > 0.18:
			move += stick
		move.x += int(Input.is_joy_button_pressed(device, JOY_BUTTON_DPAD_RIGHT)) - int(Input.is_joy_button_pressed(device, JOY_BUTTON_DPAD_LEFT))
		move.y += int(Input.is_joy_button_pressed(device, JOY_BUTTON_DPAD_DOWN)) - int(Input.is_joy_button_pressed(device, JOY_BUTTON_DPAD_UP))
		var look := Input.get_joy_axis(device, JOY_AXIS_RIGHT_X)
		if absf(look) > 0.18:
			turn_camera(-look * delta * 2.0)
	return move.limit_length()

func _physics_process(delta: float) -> void:
	if wardrobe_open:
		var preview := hero.position + Vector3(0.9,1.3,-2.55).rotated(Vector3.UP, raccoon.rotation.y)
		camera.position = camera.position.lerp(preview, minf(1, delta * 12))
		camera.look_at(hero.position + Vector3(-0.58,0.72,0).rotated(Vector3.UP, raccoon.rotation.y))
		return
	elapsed += delta
	var move := movement_input(delta)
	var direction := Vector3(move.x, 0, move.y).rotated(Vector3.UP, camera_heading)
	var grounded := hero.is_on_floor()
	if grounded:
		glider = glide_requested
		if jump_requested or glide_requested:
			hero.velocity.y = 6.6
	else:
		if glide_requested:
			glider = not glider
		hero.velocity.y -= (6.0 if glider else 18.0) * delta
		if glider:
			hero.velocity.y = maxf(hero.velocity.y, -1.45)
			if Vector2(hero.position.x-7, hero.position.z+8).length() < 2.15 and hero.position.y < 5.8:
				hero.velocity.y = move_toward(hero.velocity.y, 3.75, 14 * delta)
	jump_requested = false
	glide_requested = false
	if glider and move.length() < 0.14:
		direction = -raccoon.basis.z * 0.61
	var speed := 7.4 if glider else 4.8
	hero.velocity.x = move_toward(hero.velocity.x, direction.x * speed, delta * 24)
	hero.velocity.z = move_toward(hero.velocity.z, direction.z * speed, delta * 24)
	if direction.length() > 0.1:
		raccoon.rotation.y = lerp_angle(raccoon.rotation.y, atan2(-direction.x, -direction.z), minf(1, delta*13))
	hero.move_and_slide()
	if hero.is_on_floor():
		glider = false
	wing.visible = glider
	controls.set_glider_open(glider)
	raccoon.position.y = absf(sin(elapsed * 14)) * 0.07 * move.length() if hero.is_on_floor() else 0.0
	if hero.position.y < -9:
		hero.position = checkpoint
		hero.velocity = Vector3.ZERO
		glider = false
	var desired := hero.position + Vector3(0,3.2,5.9).rotated(Vector3.UP, camera_heading)
	camera.position = camera.position.lerp(desired, minf(1, delta * 8))
	camera.look_at(hero.position + Vector3.UP * 0.95)
	update_objectives(delta)

func update_objectives(delta: float) -> void:
	for i in range(feathers.size() - 1, -1, -1):
		var token := feathers[i]
		token.rotate_y(delta * 2)
		if token.position.distance_to(hero.position + Vector3.UP * 0.65) < 0.92:
			feathers.remove_at(i)
			token.queue_free()
			feather_count += 1
			refresh_hud()
	if not found_compass:
		compass.rotate_y(delta * 1.55)
		if compass.position.distance_to(hero.position + Vector3.UP * 0.55) < 1.1:
			found_compass = true
			compass.hide()
			refresh_hud()
	if not finished and feather_count >= 3 and hero.position.distance_to(Vector3(0,0,-25.7)) < 2.15:
		finished = true
		checkpoint = Vector3(0,0.5,-23.5)
		beacon.material_override = material(GOLD, true)
		var light := OmniLight3D.new()
		light.light_color = GOLD
		light.light_energy = 3
		light.omni_range = 12
		add_child(light)
		light.position = beacon.position
		refresh_hud()
