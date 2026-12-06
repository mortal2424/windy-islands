extends Control

signal jump
signal glide
signal turn(amount: float)

var movement := Vector2.ZERO
var stick_id := -1
var look_id := -1
var origin := Vector2.ZERO
var glider_open := false

func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	resized.connect(queue_redraw)

func _input(event: InputEvent) -> void:
	if not is_visible_in_tree():
		return
	if event is InputEventScreenTouch:
		if event.pressed:
			press(event.index, event.position)
		else:
			release(event.index)
	elif event is InputEventScreenDrag:
		drag(event.index, event.position, event.relative)
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.device != InputEvent.DEVICE_ID_EMULATION:
		if event.pressed:
			press(-2, event.position)
		else:
			release(-2)
	elif event is InputEventMouseMotion and event.device != InputEvent.DEVICE_ID_EMULATION:
		drag(-2, event.position, event.relative)

func press(pointer: int, at: Vector2) -> void:
	if at.y < 74:
		return
	if at.distance_to(jump_position()) <= 53:
		jump.emit()
	elif at.distance_to(glide_position()) <= 53:
		glide.emit()
	elif at.x < size.x * 0.42 and at.y > size.y * 0.48 and stick_id == -1:
		stick_id = pointer
		origin = at
	elif at.x > size.x * 0.43 and look_id == -1:
		look_id = pointer
	queue_redraw()

func release(pointer: int) -> void:
	if pointer == stick_id:
		stick_id = -1
		movement = Vector2.ZERO
	if pointer == look_id:
		look_id = -1
	queue_redraw()

func drag(pointer: int, at: Vector2, relative: Vector2) -> void:
	if pointer == stick_id:
		movement = ((at - origin) / 53).limit_length()
		queue_redraw()
	elif pointer == look_id:
		turn.emit(-relative.x * 0.007)

func jump_position() -> Vector2:
	return size - Vector2(74, 75)

func glide_position() -> Vector2:
	return size - Vector2(181, 75)

func set_glider_open(active: bool) -> void:
	if glider_open != active:
		glider_open = active
		queue_redraw()

func _draw() -> void:
	var base := origin if stick_id != -1 else Vector2(87, size.y - 83)
	draw_pad(base, 52, Color("#21455bcc"))
	draw_pad(base + movement * 28, 23, Color("#5c8299df"))
	var jump_at := jump_position()
	var glide_at := glide_position()
	draw_pad(jump_at, 42, Color("#244760de"))
	draw_pad(glide_at, 44, Color("#de7847f2") if glider_open else Color("#244760de"))
	var ink := Color("#fff3d9")
	draw_polyline(PackedVector2Array([jump_at+Vector2(-13,-2), jump_at+Vector2(0,-16), jump_at+Vector2(13,-2)]), ink, 4, true)
	draw_line(jump_at+Vector2(0,-15), jump_at+Vector2(0,10), ink, 4, true)
	draw_colored_polygon(PackedVector2Array([glide_at+Vector2(-22,-4), glide_at+Vector2(0,-18), glide_at+Vector2(22,-4), glide_at+Vector2(0,-8)]), ink)
	draw_polyline(PackedVector2Array([glide_at+Vector2(-18,-4), glide_at+Vector2(0,11), glide_at+Vector2(18,-4)]), ink, 2, true)
	draw_circle(glide_at + Vector2(0,13), 4, ink, true, -1, true)
	draw_caption(jump_at, "Прыжок")
	draw_caption(glide_at, "Планер")

func draw_pad(at: Vector2, radius: float, tint: Color) -> void:
	draw_circle(at + Vector2(0,5), radius, Color("#102b3f6e"), true, -1, true)
	draw_circle(at, radius, tint, true, -1, true)
	draw_arc(at, radius, 0, TAU, 40, Color("#f2f4e5a8"), 2, true)
	draw_arc(at, radius-5, PI+0.3, TAU-0.3, 24, Color("#fff5db35"), 2, true)

func draw_caption(at: Vector2, value: String) -> void:
	var font := ThemeDB.fallback_font
	var width := font.get_string_size(value, HORIZONTAL_ALIGNMENT_LEFT, -1, 12).x
	draw_string(font, at + Vector2(-width/2, 29), value, HORIZONTAL_ALIGNMENT_LEFT, -1, 12, Color("#fff3d9"))

func reset_input() -> void:
	stick_id = -1
	look_id = -1
	movement = Vector2.ZERO
	queue_redraw()
