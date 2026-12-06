extends PanelContainer

signal chosen(hero_index: int, outfit_index: int)
signal dismissed

const HEROES := ["Енот", "Капибара"]
const OUTFITS := ["Авиатор", "Дождевик", "Космонавт"]

var hero_index := 0
var outfit_indices := [0, 0]
var hero_value: Button
var outfit_value: Button
var done: Button
var hero_left: Button
var hero_right: Button
var outfit_left: Button
var outfit_right: Button

static func surface(fill: Color, radius: int, edge: Color) -> StyleBoxFlat:
	var box := StyleBoxFlat.new()
	box.bg_color = fill
	box.border_color = edge
	box.set_border_width_all(2)
	box.set_corner_radius_all(radius)
	box.content_margin_left = 14
	box.content_margin_right = 14
	box.content_margin_top = 8
	box.content_margin_bottom = 8
	return box

static func style_button(button: Button, primary := false) -> void:
	var fill := Color("#df7548") if primary else Color("#23465f")
	button.add_theme_stylebox_override("normal", surface(fill, 15, Color("#b1c6c280")))
	button.add_theme_stylebox_override("hover", surface(fill.lightened(0.12), 15, Color("#f9de9a")))
	button.add_theme_stylebox_override("pressed", surface(fill.darkened(0.14), 15, Color("#f9de9a")))
	button.add_theme_stylebox_override("focus", surface(Color.TRANSPARENT, 15, Color("#ffd47d")))
	button.add_theme_color_override("font_color", Color("#fff1d7"))
	button.add_theme_font_size_override("font_size", 17)
	button.custom_minimum_size.y = 43

func _ready() -> void:
	add_theme_stylebox_override("panel", surface(Color("#15334aef"), 24, Color("#d8dfc7a8")))
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 9)
	add_child(column)
	var title := Label.new()
	title.text = "Гардероб"
	title.add_theme_font_size_override("font_size", 27)
	title.add_theme_color_override("font_color", Color("#fff0d5"))
	column.add_child(title)
	var hero_row := add_row(column, "Герой", cycle_hero)
	hero_left = hero_row[0]
	hero_value = hero_row[1]
	hero_right = hero_row[2]
	var outfit_row := add_row(column, "Костюм", cycle_outfit)
	outfit_left = outfit_row[0]
	outfit_value = outfit_row[1]
	outfit_right = outfit_row[2]
	for index in range(3):
		hero_row[index].focus_neighbor_bottom = hero_row[index].get_path_to(outfit_row[index])
		outfit_row[index].focus_neighbor_top = outfit_row[index].get_path_to(hero_row[index])
	done = Button.new()
	done.text = "В игру"
	style_button(done, true)
	done.pressed.connect(func() -> void: dismissed.emit())
	column.add_child(done)
	for button in outfit_row:
		button.focus_neighbor_bottom = button.get_path_to(done)
	done.focus_neighbor_top = done.get_path_to(outfit_value)
	update_labels()

func add_row(column: VBoxContainer, caption: String, cycle: Callable) -> Array[Button]:
	var label := Label.new()
	label.text = caption
	label.add_theme_color_override("font_color", Color("#b8d6df"))
	column.add_child(label)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	column.add_child(row)
	var left := Button.new()
	var value := Button.new()
	var right := Button.new()
	left.text = "‹"
	right.text = "›"
	value.custom_minimum_size.x = 146
	value.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for button in [left, value, right]:
		style_button(button)
		row.add_child(button)
	left.pressed.connect(cycle.bind(-1))
	value.pressed.connect(cycle.bind(1))
	right.pressed.connect(cycle.bind(1))
	return [left, value, right]

func cycle_hero(step: int) -> void:
	hero_index = posmod(hero_index + step, HEROES.size())
	apply_choice()

func cycle_outfit(step: int) -> void:
	outfit_indices[hero_index] = posmod(outfit_indices[hero_index] + step, OUTFITS.size())
	apply_choice()

func apply_choice() -> void:
	update_labels()
	chosen.emit(hero_index, outfit_indices[hero_index])

func update_labels() -> void:
	hero_value.text = HEROES[hero_index]
	outfit_value.text = OUTFITS[outfit_indices[hero_index]]
