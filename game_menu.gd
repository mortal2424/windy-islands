extends Control

signal resumed
signal setting_changed(key: String, value: Variant)
signal update_requested

const UI := preload("res://wardrobe.gd")

var main_panel: VBoxContainer
var settings_panel: VBoxContainer
var play_button: Button
var first_setting: HSlider
var update_button: Button
var cover: TextureRect

func build(config: ConfigFile) -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	cover = TextureRect.new()
	cover.texture = load("res://art/cover.jpg")
	cover.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	cover.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	cover.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(cover)
	cover.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var shade := ColorRect.new()
	shade.color = Color("#0d24365a")
	add_child(shade)
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", UI.surface(Color("#102c43eb"), 24, Color("#b6c9bab0")))
	add_child(panel)
	panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER_LEFT)
	panel.offset_left = 37
	panel.offset_right = 357
	panel.offset_top = -221
	panel.offset_bottom = 221

	var columns := MarginContainer.new()
	for side in ["left","right","top","bottom"]:
		columns.add_theme_constant_override("margin_"+side, 13)
	panel.add_child(columns)

	main_panel = VBoxContainer.new()
	main_panel.add_theme_constant_override("separation", 12)
	columns.add_child(main_panel)
	main_panel.add_child(label("Приключения енота\nи капибары", 30, Color("#fff1cf")))
	main_panel.add_child(label("Деревня ветров", 14, Color("#ffd17a")))
	play_button = button(main_panel, "Играть", func() -> void: resumed.emit(), true)
	button(main_panel, "Настройки", show_settings)
	update_button = button(main_panel, "Обновления", func() -> void: update_requested.emit())
	main_panel.add_child(label("START · меню во время игры", 13, Color("#b2cdd9")))

	settings_panel = VBoxContainer.new()
	settings_panel.add_theme_constant_override("separation", 8)
	columns.add_child(settings_panel)
	settings_panel.add_child(label("Настройки", 28, Color("#fff1cf")))
	first_setting = slider("Громкость музыки", "music", 0, 100, int(config.get_value("settings","music",65)), "%")
	slider("Громкость эффектов", "effects", 0, 100, int(config.get_value("settings","effects",75)), "%")
	slider("Скорость камеры", "camera", 50, 150, int(config.get_value("settings","camera",100)), "%")
	var shadows := CheckButton.new()
	shadows.text = "Мягкие тени"
	shadows.button_pressed = bool(config.get_value("settings","shadows",true))
	shadows.toggled.connect(func(value: bool) -> void: setting_changed.emit("shadows",value))
	settings_panel.add_child(shadows)
	button(settings_panel, "Назад", show_main)
	show_main()

func label(value: String, pixels: int, color: Color) -> Label:
	var item := Label.new()
	item.text = value
	item.add_theme_font_size_override("font_size", pixels)
	item.add_theme_color_override("font_color", color)
	return item

func button(parent: VBoxContainer, title: String, action: Callable, primary := false) -> Button:
	var item := Button.new()
	item.text = title
	UI.style_button(item,primary)
	item.pressed.connect(action)
	parent.add_child(item)
	return item

func slider(caption: String, key: String, lower: int, upper: int, value: int, suffix: String) -> HSlider:
	var title := label("%s · %d%s" % [caption,value,suffix], 15, Color("#dcebdc"))
	settings_panel.add_child(title)
	var input := HSlider.new()
	input.min_value = lower
	input.max_value = upper
	input.step = 5
	input.value = value
	input.custom_minimum_size.y = 23
	input.value_changed.connect(func(level: float) -> void:
		title.text = "%s · %d%s" % [caption,int(level),suffix]
		setting_changed.emit(key,int(level))
	)
	settings_panel.add_child(input)
	return input

func show_settings() -> void:
	main_panel.hide()
	settings_panel.show()
	first_setting.grab_focus()

func show_main() -> void:
	settings_panel.hide()
	main_panel.show()
	play_button.grab_focus()
