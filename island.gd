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
const SETTINGS_PATH := "user://settings.cfg"
const WARDROBE_DETAIL := preload("res://wardrobe_detail.gd")
const HERO_SKIN := preload("res://hero_skin.gd")
const PORTRAITS := ["res://art/portrait-raccoon.jpg","res://art/portrait-capybara.jpg"]
const COMPANION_ROUTE := preload("res://companion_route.gd")
const TOTAL_BELLS := 6
const VILLAGE := preload("res://village.gd")
const HARBOR := preload("res://harbor.gd")
const MENU := preload("res://game_menu.gd")
const REQUIRED_FEATHERS := 6
const LIGHTHOUSE := Vector3(0,0,-30.3)
const WIND_COLUMNS := [Vector2(13,-8.8),Vector2(-12.8,-4.7)]
var menu: Control
var settings := ConfigFile.new()
var started := false
var music := AudioStreamPlayer.new()
var chime := AudioStreamPlayer.new()
var sun: DirectionalLight3D
var portrait_light := OmniLight3D.new()
var camera_speed := 1.0
var sails: Node3D
var wind_rings: Array[Node3D] = []
var bells: Array[Node3D] = []
var bell_count := 0

var wardrobe: PanelContainer
var clothing_finish: RefCounted
var wardrobe_open := false
var appearance := ConfigFile.new()
var raccoon_model := Node3D.new()
var capybara_model := Node3D.new()
var clothing: Node3D
var jump_requested := false
var glide_requested := false
var glider := false
var feather_count := 0
var checkpoint := Vector3(0, 0.2, 11)
var camera_heading := 0.0
var elapsed := 0.0
var reaction_until := 0.0
var finished := false
var found_compass := false
var update_button: Button
var game_hud: MarginContainer
var companion := Node3D.new()
var companion_models: Array[Node3D] = []
var companion_clothing := Node3D.new()
var companion_wing: Node3D
var companion_velocity := Vector3.ZERO
var companion_route := COMPANION_ROUTE.new()
var companion_offset := 0.0
var hero_icons: Array[Button] = []
var companion_side := 1.0
var visited_districts: Dictionary = {}
var swapped_this_frame := false
var update_url := ""

func _ready() -> void:
	build_world()
	build_hero()
	clothing_finish = WARDROBE_DETAIL.new(self)
	build_hud()
	add_child(camera)
	camera.fov = 61
	add_child(portrait_light)
	portrait_light.light_color = Color("#ffe0ac")
	portrait_light.light_energy = 0.90
	portrait_light.omni_range = 4.1
	portrait_light.hide()
	camera.position = hero.position + Vector3(0, 5, 8)
	camera.look_at(hero.position + Vector3.UP)
	add_child(update_button_request())
	build_menu()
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
	shape.radial_segments = 20 if size.length() < 1.65 else 16
	shape.rings = 11 if size.length() < 1.65 else 8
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

func build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = Sky.new()
	var sky := ShaderMaterial.new()
	sky.shader = preload("res://sky.gdshader")
	sky.set_shader_parameter("cloud_panorama",preload("res://art/cloud-panorama.jpg"))
	env.sky.sky_material = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("#c6d6ec")
	env.ambient_light_energy = 0.48
	var world := WorldEnvironment.new()
	world.environment = env
	add_child(world)
	env.tonemap_mode = Environment.TONE_MAPPER_LINEAR
	env.tonemap_exposure = 0.96
	env.fog_enabled = true
	env.fog_sky_affect = 0.0
	env.fog_light_color = Color("#94b8d3")
	env.fog_density = 0.035
	env.fog_mode = Environment.FOG_MODE_DEPTH
	env.fog_depth_begin = 38
	env.fog_depth_end = 116
	sun = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-46, -32, 0)
	sun.light_color = Color("#ffe8c5")
	sun.light_energy = 0.72
	sun.shadow_blur = 2.15
	sun.directional_shadow_max_distance = 68.0
	sun.shadow_enabled = true
	add_child(sun)
	var village := VILLAGE.new(self)
	sails = village.plant_scene()
	var rng := RandomNumberGenerator.new()
	rng.seed = 811
	var dock := Vector3(-6.7,0,11)
	for index in range(10):
		block(self,dock+Vector3(index*0.52-2.15,0.11,0.35),Vector3(0.5,0.21,3.9),Color("#ac7651"),true).material_override = village.timber
		for edge in [-1,1]:
			if index%3 == 0:
				cylinder(self,dock+Vector3(index*0.52-2.15,0.4,edge*1.95),0.13,0.14,0.93,Color("#80533d"),9)
	HARBOR.new(self,village.timber).make(dock)
	for index in range(7):
		cylinder(self,LIGHTHOUSE+Vector3(0,0.47+index*0.92,0),1.18-index*0.075,1.24-index*0.075,0.93,Color("#ecddbf") if index%2 == 0 else Color("#b85c51"))
	cylinder(self,LIGHTHOUSE+Vector3.UP*6.43,0.98,0.98,0.23,GOLD)
	beacon = cylinder(self,LIGHTHOUSE+Vector3.UP*6.8,0.77,0.77,0.62,Color("#65788d"))
	cylinder(self,LIGHTHOUSE+Vector3.UP*7.42,0.05,1.06,0.79,TEAL)
	var cave := Vector3(19,0,-12.25)
	var grotto_stone := village.stone
	for index in range(15):
		var column := float(index%5)
		var tier := float(index/5)
		var location := cave+Vector3(column*1.29-2.78,0.55+tier*1.13,-1.41-rng.randf_range(0,0.5))
		var rock := cylinder(self,location,0.52,0.79,1.45,STONE,7)
		rock.scale = Vector3(rng.randf_range(1.04,1.48),rng.randf_range(0.82,1.30),rng.randf_range(0.91,1.37))
		rock.rotation = Vector3(rng.randf_range(-0.19,0.21),rng.randf_range(-0.7,0.7),rng.randf_range(-0.24,0.24))
		rock.material_override = grotto_stone
	for pebble in range(12):
		var moss_at := cave+Vector3(rng.randf_range(-2.8,2.6),0.18,rng.randf_range(-0.4,1.2))
		var moss_rock := oval(self,moss_at,Vector3(rng.randf_range(0.33,0.91),rng.randf_range(0.32,0.54),rng.randf_range(0.39,0.68)),Color("#607347"))
		moss_rock.rotation.y = rng.randf_range(-1.6,1.6)
		moss_rock.material_override = grotto_stone
	var waterfall := ShaderMaterial.new()
	waterfall.shader = preload("res://water.gdshader")
	for index in range(2):
		var veil := QuadMesh.new()
		veil.size = Vector2(1.89-index*0.39,5.8-index*0.42)
		var stream := mesh(self,veil,cave+Vector3(-2.12+index*0.19,0.46,0.68+index*0.17),Color.WHITE)
		stream.material_override = waterfall
		stream.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for index in range(7):
		var foam := oval(self,cave+Vector3(-2.72+index*0.22,0.08,0.73+sin(index)*0.38),Vector3(0.49,0.055,0.47),Color("#a8d4d5"))
		foam.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var spill := QuadMesh.new()
	spill.size = Vector2(1.2,5.05)
	var far_cascade := mesh(self,spill,Vector3(-30.98,-5.0,-28.02),Color.WHITE)
	far_cascade.material_override = waterfall
	far_cascade.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for column in WIND_COLUMNS:
		for index in range(6):
			var wind := TorusMesh.new()
			wind.inner_radius = 1.87
			wind.outer_radius = 1.91
			wind.rings = 24
			wind.ring_segments = 12
			var ring := mesh(self,wind,Vector3(column.x,0.46+index*0.72,column.y),Color("#87d8e5"),true)
			ring.scale.x = 0.88+index*0.034
			wind_rings.append(ring)
	for at in [Vector3(0,0.84,7),Vector3(-4,0.82,3),Vector3(6.1,0.82,3),Vector3(-12.1,0.84,0),Vector3(-12.6,0.9,-6.1),Vector3(-6.1,0.8,-4.4),Vector3(11.7,0.85,-2.9),Vector3(13,3.2,-8.8),Vector3(1.3,0.94,-22.4),Vector3(19,0.83,-9.8),Vector3(5,3.64,-3)]:
		var token := oval(self,at,Vector3(0.27,0.54,0.16),GOLD)
		token.rotation.z = -0.32
		token.material_override = material(GOLD,true)
		feathers.append(token)
	for at in [Vector3(-14,0.9,4),Vector3(6,0.9,-7),Vector3(11.7,0.96,-8.25),Vector3(-41,0.85,3),Vector3(41,2.55,-0.9),Vector3(4.7,0.88,38.5)]:
		var bell := cylinder(self,at,0.10,0.27,0.4,GOLD,14)
		bell.material_override = material(GOLD,true)
		bells.append(bell)
	compass = oval(self,cave+Vector3(0.6,0.82,1.65),Vector3(0.72,0.72,0.28),GOLD)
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
	var skins := HERO_SKIN.new(self)
	skins.raccoon(raccoon_model)
	skins.capybara(capybara_model)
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

func dress(which_hero: int, outfit: int) -> void:
	raccoon_model.visible = which_hero == 0
	capybara_model.visible = which_hero == 1
	dress_model(clothing,outfit,which_hero)

func dress_model(target: Node3D, outfit: int, which_hero: int) -> void:
	for item in target.get_children():
		target.remove_child(item)
		item.queue_free()
	match outfit:
		0:
			clothing_finish.scarf(target)
			clothing_finish.pack(target)
			clothing_finish.cloth(target,Vector3(0,1.222,0.084),Vector3(0.73,0.085,0.47),Color("#6d4e40"),true)
			var buckle := block(target,Vector3(0,1.240,-0.293),Vector3(0.101,0.026,0.029),Color("#977052"))
			buckle.material_override.metallic = 0.48
			for side in [-1,1]:
				var brass := TorusMesh.new()
				brass.inner_radius = 0.081
				brass.outer_radius = 0.118
				brass.rings = 24
				brass.ring_segments = 10
				var rim := mesh(target,brass,Vector3(side*0.133,1.244,-0.287),Color("#c28e52"))
				rim.rotation.x = PI/2.0
				rim.rotation.z = side*0.10
				rim.scale = Vector3(1.0,0.93,0.88)
				rim.material_override.roughness = 0.41
				rim.material_override.metallic = 0.53
				var lens := oval(target,Vector3(side*0.133,1.244,-0.292),Vector3(0.168,0.146,0.048),Color("#4f778b"))
				lens.material_override.roughness = 0.22
				lens.material_override.metallic = 0.12
				oval(target,Vector3(side*0.133-0.027,1.268,-0.313),Vector3(0.053,0.017,0.009),Color("#bed4c8"))
		1:
			var yellow := Color("#df9e32")
			clothing_finish.cloth(target,Vector3(0,0.47,0.059),Vector3(0.85,0.67,0.84),yellow)
			clothing_finish.cloth(target,Vector3(0,0.699,0.27),Vector3(0.74,0.342,0.49),yellow.darkened(0.10))
			clothing_finish.cloth(target,Vector3(0,0.743,0.297),Vector3(0.52,0.186,0.32),yellow.lightened(0.17))
			if which_hero == 0:
				cylinder(target,Vector3(0,1.245,-0.08),0.48,0.5,0.056,GOLD)
				oval(target,Vector3(0,1.29,-0.08),Vector3(0.67,0.29,0.62),GOLD)
			for side in [-1,1]:
				oval(target,Vector3(side*0.2,0.13,-0.04),Vector3(0.3,0.24,0.42),Color("#9b5f3d"))
				var lapel: MeshInstance3D = clothing_finish.cloth(target,Vector3(side*0.167,0.651,-0.266),Vector3(0.235,0.32,0.15),yellow.lightened(0.25))
				lapel.rotation.z = side*0.31
			for index in range(3):
				oval(target,Vector3(0,0.39+index*0.092,-0.367),Vector3(0.155,0.041,0.065),Color("#965833"))
				oval(target,Vector3(0.055,0.39+index*0.092,-0.406),Vector3(0.047,0.05,0.028),Color("#ffcb64"))
		2:
			clothing_finish.cloth(target, Vector3(0,0.48,0.08), Vector3(0.89,0.69,0.82), Color("#a58bc6"))
			clothing_finish.cloth(target, Vector3(0,0.72,0), Vector3(0.82,0.18,0.75), Color("#e9dbb9"))
			oval(target, Vector3(0,0.48,0.44), Vector3(0.56,0.5,0.36), Color("#eadccb"))
			var antenna := cylinder(target, Vector3(0.23,1.29,0.04), 0.032, 0.039, 0.37, Color("#e5dbd2"))
			antenna.rotation.z = -0.22
			oval(target, Vector3(0.27,1.48,0.04), Vector3(0.18,0.18,0.18), Color("#ffca78"))

func build_hud() -> void:
	ui = CanvasLayer.new()
	add_child(ui)
	controls = preload("res://touch_controls.gd").new()
	ui.add_child(controls)
	controls.jump.connect(request_jump)
	controls.glide.connect(toggle_glider)
	controls.turn.connect(turn_camera)

	var top := MarginContainer.new()
	game_hud = top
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
	for hero_index in range(PORTRAITS.size()):
		var icon := Button.new()
		icon.icon = load(PORTRAITS[hero_index])
		icon.expand_icon = true
		icon.icon_alignment = HORIZONTAL_ALIGNMENT_CENTER
		icon.focus_mode = Control.FOCUS_NONE
		icon.custom_minimum_size = Vector2(58,57)
		icon.tooltip_text = WARDROBE_SCRIPT.HEROES[hero_index]
		icon.accessibility_name = WARDROBE_SCRIPT.HEROES[hero_index]
		icon.pressed.connect(select_hero.bind(hero_index))
		row.add_child(icon)
		hero_icons.append(icon)
	var wardrobe_button := Button.new()
	wardrobe_button.text = "Герои"
	WARDROBE_SCRIPT.style_button(wardrobe_button, true)
	wardrobe_button.focus_mode = Control.FOCUS_NONE
	wardrobe_button.pressed.connect(open_wardrobe)
	row.add_child(wardrobe_button)
	update_button = Button.new()
	update_button.text = "Меню"
	WARDROBE_SCRIPT.style_button(update_button)
	update_button.focus_mode = Control.FOCUS_NONE
	update_button.pressed.connect(open_menu)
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
		wardrobe.outfit_indices[i] = clampi(int(appearance.get_value("style", "outfit_%d" % i, i)), 0, 2)
	wardrobe.update_labels()
	setup_companion()
	refresh_party()
	wardrobe.hide()
	refresh_hud()

func save_appearance(which_hero: int, outfit: int) -> void:
	dress(which_hero, outfit)
	appearance.set_value("style", "hero", which_hero)
	appearance.set_value("style", "outfit_%d" % which_hero, outfit)
	show_companion(1 - which_hero)
	refresh_portraits()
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
	portrait_light.show()
	wardrobe.hero_value.grab_focus()

func close_wardrobe() -> void:
	wardrobe_open = false
	wardrobe.hide()
	portrait_light.hide()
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
	elif feather_count < REQUIRED_FEATHERS:
		goal.text = "Перья для маяка   %d / %d" % [feather_count,REQUIRED_FEATHERS]
	else:
		goal.text = "Зажги маяк за мостом"
	if found_compass and bell_count == TOTAL_BELLS:
		status.text = "Компас найден · Все 6 колокольчиков"
	elif found_compass:
		status.text = "Компас найден · Колокольчики %d / 6" % bell_count
	elif bell_count > 0:
		status.text = "Колокольчики %d / 6 · Тайник у водопада" % bell_count
	else:
		status.text = "Найди 6 колокольчиков · RB / Q — смена героя"

func update_button_request() -> Node:
	var updater := preload("res://release_check.gd").new()
	updater.name = "ReleaseCheck"
	updater.available.connect(func(url: String, version: String) -> void:
		update_url = url
		if is_instance_valid(menu):
			menu.update_button.text = "Скачать " + version
	)
	updater.completed.connect(func() -> void:
		if update_url.is_empty() and is_instance_valid(menu):
			menu.update_button.text = "Обновления"
	)
	return updater

func on_update_pressed() -> void:
	if not update_url.is_empty():
		OS.shell_open(update_url)
	else:
		menu.update_button.text = "Проверка…"
		$ReleaseCheck.check()

func request_jump() -> void:
	jump_requested = true

func toggle_glider() -> void:
	glide_requested = true

func turn_camera(amount: float) -> void:
	camera_heading = wrapf(camera_heading + amount * camera_speed, -PI, PI)

func _input(event: InputEvent) -> void:
	if is_instance_valid(menu) and menu.visible:
		var back: bool = event is InputEventJoypadButton and event.pressed and event.button_index in [JOY_BUTTON_B,JOY_BUTTON_BACK,JOY_BUTTON_START]
		back = back or (event is InputEventKey and event.pressed and not event.echo and event.physical_keycode == KEY_ESCAPE)
		if back:
			if menu.settings_panel.visible:
				menu.show_main()
			elif started:
				resume_game()
			get_viewport().set_input_as_handled()
		else:
			handle_menu_joypad(event)
		return
	if wardrobe_open:
		if (event is InputEventJoypadButton and event.pressed and event.button_index in [JOY_BUTTON_B, JOY_BUTTON_BACK]) or (event is InputEventKey and event.pressed and event.physical_keycode == KEY_ESCAPE):
			close_wardrobe()
			get_viewport().set_input_as_handled()
		else:
			handle_menu_joypad(event)
		return
	if event is InputEventJoypadButton and event.pressed:
		match event.button_index:
			JOY_BUTTON_A: request_jump()
			JOY_BUTTON_X, JOY_BUTTON_B: toggle_glider()
			JOY_BUTTON_START: open_menu()
			JOY_BUTTON_RIGHT_SHOULDER: swap_hero()
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_SPACE: request_jump()
			KEY_E: toggle_glider()
			KEY_TAB: open_wardrobe()
			KEY_Q: swap_hero()
			KEY_ESCAPE: open_menu()

func handle_menu_joypad(event: InputEvent) -> void:
	if not event is InputEventJoypadButton or not event.pressed:
		return
	var focus := get_viewport().gui_get_focus_owner()
	if focus == null:
		return
	var direction: Side
	match event.button_index:
		JOY_BUTTON_A:
			if focus is CheckButton:
				focus.button_pressed = not focus.button_pressed
			elif focus is Button:
				focus.pressed.emit()
			get_viewport().set_input_as_handled()
			return
		JOY_BUTTON_DPAD_UP: direction = SIDE_TOP
		JOY_BUTTON_DPAD_DOWN: direction = SIDE_BOTTOM
		JOY_BUTTON_DPAD_LEFT: direction = SIDE_LEFT
		JOY_BUTTON_DPAD_RIGHT: direction = SIDE_RIGHT
		_: return
	if focus is HSlider and direction in [SIDE_LEFT,SIDE_RIGHT]:
		focus.value += focus.step * (-1 if direction == SIDE_LEFT else 1)
	else:
		var neighbor := focus.find_valid_focus_neighbor(direction)
		if neighbor != null:
			neighbor.grab_focus()
	get_viewport().set_input_as_handled()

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
	if is_instance_valid(menu) and menu.visible:
		return
	elapsed += delta
	if wardrobe_open:
		var preview := hero.position + Vector3(0.9,1.3,-2.55).rotated(Vector3.UP, raccoon.rotation.y)
		camera.position = camera.position.lerp(preview, minf(1, delta * 12))
		camera.look_at(hero.position + Vector3(-0.58,0.72,0).rotated(Vector3.UP, raccoon.rotation.y))
		portrait_light.position = hero.position + Vector3(-0.50,1.70,-1.66).rotated(Vector3.UP,raccoon.rotation.y)
		pose_model(raccoon_model if wardrobe.hero_index == 0 else capybara_model,clothing,Vector3.ZERO,false,elapsed)
		return
	sails.rotate_z(delta * 0.24)
	for ring in wind_rings:
		ring.rotation.y += delta * 0.28
	var move := movement_input(delta)
	var direction := Vector3(move.x, 0, move.y).rotated(Vector3.UP, camera_heading)
	var grounded := hero.is_on_floor() and not swapped_this_frame
	swapped_this_frame = false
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
			for column in WIND_COLUMNS:
				if Vector2(hero.position.x,hero.position.z).distance_to(column) < 2.35 and hero.position.y < 6.3:
					hero.velocity.y = move_toward(hero.velocity.y,4.2,15*delta)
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
	pose_model(raccoon_model if wardrobe.hero_index == 0 else capybara_model,clothing,hero.velocity,glider,elapsed)
	if hero.position.y < -9:
		hero.position = checkpoint
		hero.velocity = Vector3.ZERO
		glider = false
		reset_trail()
	follow_leader(delta)
	check_district()
	var target := hero.position + Vector3.UP * 0.95
	var desired := hero.position + Vector3(0,3.2,5.9).rotated(Vector3.UP,camera_heading)
	var query := PhysicsRayQueryParameters3D.create(target,desired,1,[hero.get_rid()])
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if not hit.is_empty():
		desired = hit.position.lerp(target,0.08)
	camera.position = camera.position.lerp(desired,minf(1,delta*10))
	if camera.position.distance_to(target) > 0.1:
		camera.look_at(target)
	update_objectives(delta)

func update_objectives(delta: float) -> void:
	for i in range(feathers.size() - 1, -1, -1):
		var token := feathers[i]
		token.rotate_y(delta * 2)
		if token.position.distance_to(hero.position + Vector3.UP * 0.65) < 0.92:
			feathers.remove_at(i)
			token.queue_free()
			feather_count += 1
			play_reward()
			refresh_hud()
	if not found_compass:
		compass.rotate_y(delta * 1.55)
		if compass.position.distance_to(hero.position + Vector3.UP * 0.55) < 1.1:
			found_compass = true
			compass.hide()
			play_reward()
			refresh_hud()
	for i in range(bells.size()-1,-1,-1):
		var bell := bells[i]
		bell.rotation.z = sin(elapsed*2.6+i)*0.22
		if bell.position.distance_to(hero.position+Vector3.UP*0.63) < 1.05:
			bells.remove_at(i)
			bell.queue_free()
			bell_count += 1
			play_reward()
			refresh_hud()
	if not finished and feather_count >= REQUIRED_FEATHERS and hero.position.distance_to(LIGHTHOUSE) < 2.15:
		finished = true
		checkpoint = LIGHTHOUSE + Vector3(0,0.35,2.3)
		play_reward()
		beacon.material_override = material(GOLD, true)
		var light := OmniLight3D.new()
		light.light_color = GOLD
		light.light_energy = 3
		light.omni_range = 12
		add_child(light)
		light.position = beacon.position
		refresh_hud()

func check_district() -> void:
	if not hero.is_on_floor():
		return
	var here := hero.position
	var zone := ""
	var safe_point := Vector3.ZERO
	if here.x < -26 and absf(here.z-3.0) < 7.0:
		zone = "Пёстрый рынок"
		safe_point = Vector3(-28,0.3,3)
	elif here.x > 26 and absf(here.z-3.0) < 7.0:
		zone = "Смотровой холм"
		safe_point = Vector3(28,0.3,3)
	elif here.z > 26 and absf(here.x) < 9.0:
		zone = "Яблоневые террасы"
		safe_point = Vector3(0,0.3,28)
	if not zone.is_empty() and not visited_districts.has(zone):
		visited_districts[zone] = true
		checkpoint = safe_point
		status.text = zone + " · ищи золотой колокольчик"

func build_menu() -> void:
	settings.load(SETTINGS_PATH)
	music.stream = load("res://audio/village.ogg")
	if music.stream is AudioStreamOggVorbis:
		music.stream.loop = true
	add_child(music)
	chime.stream = load("res://audio/chime.ogg")
	add_child(chime)
	for key in ["music","effects","camera","shadows"]:
		apply_setting(key,settings.get_value("settings",key,{"music":65,"effects":75,"camera":100,"shadows":true}[key]))
	menu = MENU.new()
	ui.add_child(menu)
	menu.build(settings)
	menu.resumed.connect(resume_game)
	menu.setting_changed.connect(func(key: String, value: Variant) -> void:
		apply_setting(key,value)
		settings.set_value("settings",key,value)
		settings.save(SETTINGS_PATH)
	)
	menu.update_requested.connect(on_update_pressed)
	music.play()
	open_menu()

func apply_setting(key: String, value: Variant) -> void:
	match key:
		"music": music.volume_db = linear_to_db(maxf(0.0001,float(value)/100))
		"effects": chime.volume_db = linear_to_db(maxf(0.0001,float(value)/100))
		"camera": camera_speed = float(value)/100
		"shadows": sun.shadow_enabled = bool(value)

func open_menu() -> void:
	if wardrobe_open:
		close_wardrobe()
	controls.reset_input()
	controls.hide()
	game_hud.hide()
	jump_requested = false
	glide_requested = false
	menu.play_button.text = "Продолжить" if started else "Играть"
	menu.show()
	menu.show_main()

func resume_game() -> void:
	started = true
	menu.hide()
	controls.show()
	game_hud.show()


func setup_companion() -> void:
	add_child(companion)
	for model in [raccoon_model,capybara_model]:
		var copy: Node3D = model.duplicate()
		companion.add_child(copy)
		companion_models.append(copy)
	companion.add_child(companion_clothing)
	companion_wing = wing.duplicate()
	companion.add_child(companion_wing)
	reset_trail()

func reset_trail() -> void:
	companion.position = hero.position + Vector3(-1.35,0,3.42)
	companion.rotation.y = raccoon.rotation.y
	companion_velocity = Vector3.ZERO
	companion_offset = 0.0
	companion_wing.hide()
	companion_route.reset(companion.position,hero.position,raccoon.rotation.y)

func refresh_party() -> void:
	var lead: int = wardrobe.hero_index
	dress(lead,wardrobe.outfit_indices[lead])
	show_companion(1-lead)
	refresh_portraits()

func show_companion(which: int) -> void:
	for index in range(2):
		companion_models[index].visible = index == which
	dress_model(companion_clothing,wardrobe.outfit_indices[which],which)

func refresh_portraits() -> void:
	for index in range(hero_icons.size()):
		var active: bool = index == wardrobe.hero_index
		var frame := WARDROBE_SCRIPT.surface(Color("#ba7a48") if active else Color("#23465f"),9,Color("#ffdc77") if active else Color("#87a7b8"))
		frame.set_border_width_all(3 if active else 2)
		frame.content_margin_left = 5
		frame.content_margin_right = 5
		frame.content_margin_top = 5
		frame.content_margin_bottom = 5
		for state in ["normal","hover","pressed"]:
			hero_icons[index].add_theme_stylebox_override(state,frame)
		var name: String = WARDROBE_SCRIPT.HEROES[index]
		hero_icons[index].tooltip_text = name + (" · сейчас в игре" if active else " · выбрать")
		hero_icons[index].accessibility_name = hero_icons[index].tooltip_text

func select_hero(index: int) -> void:
	if index != wardrobe.hero_index:
		swap_hero()

func pose_model(model: Node3D, costume: Node3D, velocity: Vector3, flying: bool, phase: float) -> void:
	var speed := Vector2(velocity.x,velocity.z).length()
	HERO_SKIN.animate(model,phase,speed/4.7,flying,smoothstep(0.0,0.65,maxf(reaction_until-elapsed,0.0)))
	costume.position.y = model.position.y
	var scarf := costume.get_node_or_null("Scarf") as Node3D
	if scarf:
		scarf.rotation.y = sin(phase*6.7)*(0.12+minf(speed/20.0,0.31))
		scarf.rotation.x = 0.16 if flying else 0.06*sin(phase*4.1)

func follow_leader(delta: float) -> void:
	companion_route.record(hero.position,raccoon.rotation.y,glider,hero.is_on_floor())
	var point := companion_route.delayed_point()
	var space := get_world_3d().direct_space_state
	var right := Vector3.RIGHT.rotated(Vector3.UP,point.heading)
	var offset := 0.0
	if point.grounded and side_is_clear(space,point.at,right*companion_side*1.08):
		offset = companion_side*1.08
	companion_offset = lerpf(companion_offset,offset,1.0-exp(-4.6*delta))
	var target := point.at
	var lateral := right*companion_offset
	if point.grounded and absf(companion_offset)>0.015 and side_is_clear(space,point.at,lateral):
		target += lateral
	var previous := companion.position
	var available_speed := 9.2 if point.flying else 6.3
	var next := previous.move_toward(previous.lerp(target,1.0-exp(-8.4*delta)),available_speed*delta)
	if point.grounded and is_blocked(space,previous,next):
		# An inside corner can obstruct the side lane. Rejoin the leader's lane.
		companion_offset = move_toward(companion_offset,0.0,3.5*delta)
		next = previous.move_toward(previous.lerp(point.at,1.0-exp(-7.0*delta)),available_speed*delta)
		if is_blocked(space,previous,next):
			next = previous
	companion.position = next
	var motion := (next-previous)/delta
	companion_velocity = companion_velocity.lerp(motion,1.0-exp(-11.0*delta))
	var facing := point.heading
	if not point.flying and Vector2(motion.x,motion.z).length()>0.32:
		facing = atan2(-motion.x,-motion.z)
	elif not point.flying and hero.velocity.length()<0.25:
		var toward := hero.position-next
		if Vector2(toward.x,toward.z).length()>0.5:
			facing = atan2(-toward.x,-toward.z)
	companion.rotation.y = lerp_angle(companion.rotation.y,facing,1.0-exp(-8.0*delta))
	companion_wing.visible = point.flying
	pose_model(companion_models[1-wardrobe.hero_index],companion_clothing,companion_velocity,point.flying,elapsed-0.46)

func side_is_clear(space: PhysicsDirectSpaceState3D, origin: Vector3, lateral: Vector3) -> bool:
	var candidate := origin+lateral
	var feet := PhysicsRayQueryParameters3D.create(candidate+Vector3.UP*0.29,candidate+Vector3.DOWN*0.31,1,[hero.get_rid()])
	var landing := space.intersect_ray(feet)
	return not landing.is_empty() and landing.normal.y>0.65 and not is_blocked(space,origin,candidate)

func is_blocked(space: PhysicsDirectSpaceState3D, start: Vector3, end: Vector3) -> bool:
	if start.distance_squared_to(end)<0.00001:
		return false
	var shoulder := Vector3.UP*0.51
	var query := PhysicsRayQueryParameters3D.create(start+shoulder,end+shoulder,1,[hero.get_rid()])
	return not space.intersect_ray(query).is_empty()

func swap_hero() -> void:
	if wardrobe_open or not started or menu.visible:
		return
	var old_position := hero.position
	var old_velocity := hero.velocity
	var old_angle := raccoon.rotation.y
	var flying := glider
	hero.position = companion.position
	swapped_this_frame = true
	hero.velocity = companion_velocity
	raccoon.rotation.y = companion.rotation.y
	glider = companion_wing.visible
	companion.position = old_position
	companion.rotation.y = old_angle
	companion_velocity = old_velocity
	companion_wing.visible = flying
	companion_route.turn_around(companion.position,hero.position,old_angle,raccoon.rotation.y,flying,glider)
	companion_offset = 0.0
	companion_side = -companion_side
	wardrobe.hero_index = 1-wardrobe.hero_index
	wardrobe.update_labels()
	refresh_party()
	appearance.set_value("style","hero",wardrobe.hero_index)
	appearance.save(SAVE_PATH)
	play_reward()


func play_reward() -> void:
	reaction_until = elapsed+0.85
	chime.play()
