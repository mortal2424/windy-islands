extends SceneTree

func _initialize() -> void:
	exercise.call_deferred()

func exercise() -> void:
	var game = load("res://main.tscn").instantiate()
	root.add_child(game)
	game.resume_game()
	await frames(30)
	var last_speed := 0.0
	var largest_step := 0.0
	var slowest := INF
	var prior: Vector3 = game.companion.position
	game.controls.movement = Vector2(0,-1)
	for frame in range(143):
		await physics_frame
		var speed: float = game.companion.position.distance_to(prior)*60.0
		if frame>72:
			largest_step = maxf(largest_step,absf(speed-last_speed))
			slowest = minf(slowest,speed)
		last_speed = speed
		prior = game.companion.position
	var gap: float = game.companion.position.distance_to(game.hero.position)
	if not check(slowest>3.6 and largest_step<0.45 and gap>3.2 and gap<5.2,"Steady walking speed and spacing"):
		return
	game.controls.movement = Vector2.ZERO
	await frames(55)
	if not check(game.companion_velocity.length()<0.28,"Companion eases to a stop"):
		return

	var next_leader: Vector3 = game.companion.position
	var index: int = game.wardrobe.hero_index
	game.hero_icons[1-index].pressed.emit()
	if not check(game.wardrobe.hero_index==1-index and game.hero.position.is_equal_approx(next_leader),"Portrait transfers control immediately"):
		return
	await frames(4)
	var model: Node3D = game.raccoon_model if game.wardrobe.hero_index==0 else game.capybara_model
	var skin := model.get_node("Face/FaceSurface") as MeshInstance3D
	if not check(skin.get_blend_shape_value(0)>0.5,"Swap triggers facial reaction"):
		return

	game.hero.position = Vector3(0,0,10)
	game.hero.velocity = Vector3.ZERO
	game.camera_heading = 0.0
	game.reset_trail()
	await frames(20)
	game.controls.movement = Vector2(0,-1)
	game.toggle_glider()
	await frames(62)
	if not check(game.companion_wing.visible and game.companion.position.y>0.35,"Companion repeats the flight"):
		return

	print("PASS · steady speed floor %.2f, maximum step %.3f, gap %.2f · stop, swap, smile, flight" % [slowest,largest_step,gap])
	game.music.stop()
	game.chime.stop()
	root.remove_child(game)
	game.free()
	await process_frame
	quit()

func frames(count: int) -> void:
	for i in range(count):
		await physics_frame

func check(ok: bool, reason: String) -> bool:
	if not ok:
		push_error(reason)
		quit(1)
	return ok
