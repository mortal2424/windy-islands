extends Control

signal jump
signal glide
signal turn(amount: float)

var movement := Vector2.ZERO
var stick_id := -1
var look_id := -1
var origin := Vector2.ZERO

func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	resized.connect(queue_redraw)

func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		var p: Vector2 = event.position
		if event.pressed and p.y > 65:
			if p.distance_to(jump_position()) < 54:
				jump.emit()
			elif p.distance_to(glide_position()) < 54:
				glide.emit()
			elif p.x < size.x * 0.42 and p.y > size.y * 0.48 and stick_id == -1:
				stick_id = event.index
				origin = p
			elif p.x > size.x * 0.43 and look_id == -1:
				look_id = event.index
		elif not event.pressed:
			if event.index == stick_id:
				stick_id = -1
				movement = Vector2.ZERO
			if event.index == look_id:
				look_id = -1
		queue_redraw()
	elif event is InputEventScreenDrag:
		if event.index == stick_id:
			movement = ((event.position - origin) / 55).limit_length()
			queue_redraw()
		elif event.index == look_id:
			turn.emit(-event.relative.x * 0.007)

func jump_position() -> Vector2:
	return size - Vector2(79, 76)

func glide_position() -> Vector2:
	return size - Vector2(184, 76)

func _draw() -> void:
	var base := origin if stick_id != -1 else Vector2(95, size.y - 85)
	draw_circle(base, 49, Color(0.06,0.14,0.19,0.48), true, -1, true)
	draw_arc(base, 49, 0, TAU, 36, Color(1,1,1,0.45), 2, true)
	draw_circle(base + movement * 30, 21, Color(0.89,0.96,1,0.68), true, -1, true)
	draw_action(jump_position(), "↑")
	draw_action(glide_position(), "Планер")

func draw_action(at: Vector2, title: String) -> void:
	draw_circle(at, 44, Color(0.06,0.14,0.19,0.6), true, -1, true)
	draw_arc(at, 44, 0, TAU, 36, Color(1,1,1,0.58), 2, true)
	var font := ThemeDB.fallback_font
	var pixels := 20 if title.length() > 1 else 34
	var text_width := font.get_string_size(title, HORIZONTAL_ALIGNMENT_LEFT, -1, pixels).x
	draw_string(font, at + Vector2(-text_width / 2, pixels * 0.34), title, HORIZONTAL_ALIGNMENT_LEFT, -1, pixels, Color.WHITE)

func reset_input() -> void:
	stick_id = -1
	look_id = -1
	movement = Vector2.ZERO
	queue_redraw()
