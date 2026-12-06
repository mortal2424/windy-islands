extends RefCounted

const FUR := preload("res://fur.gdshader")
const CREAM := Color("#f0d2aa")
const DARK := Color("#3a3037")
const NOSE := Color("#332933")
const IRIS := Color("#916343")

var game: Node3D
var fibers: Texture2D
var materials: Dictionary = {}

func _init(level: Node3D) -> void:
	game = level
	fibers = load("res://art/fibers.png")

func joint(parent: Node3D, id: String, at: Vector3) -> Node3D:
	var part := Node3D.new()
	part.name = id
	parent.add_child(part)
	part.position = at
	return part

func fur(part: Node3D, at: Vector3, size: Vector3, tint: Color) -> MeshInstance3D:
	var blob: MeshInstance3D = game.oval(part,at,size,tint)
	if not materials.has(tint):
		var shader_material := ShaderMaterial.new()
		shader_material.shader = FUR
		shader_material.set_shader_parameter("fibers",fibers)
		shader_material.set_shader_parameter("fur_color",tint)
		materials[tint] = shader_material
	blob.material_override = materials[tint]
	return blob

func smooth(part: Node3D, at: Vector3, size: Vector3, tint: Color, roughness := 0.75) -> MeshInstance3D:
	var blob: MeshInstance3D = game.oval(part,at,size,tint)
	blob.material_override.roughness = roughness
	return blob

func eye(face: Node3D, at: Vector3, wide: float, side: int) -> void:
	var direction := float(side)
	var lid := fur(face,at+Vector3(0,0,0.025),Vector3(wide*1.14,0.238,0.16),DARK)
	lid.rotation.z = -direction*0.1
	smooth(face,at+Vector3(0,0,-0.041),Vector3(wide,0.186,0.095),Color("#ecdec7"),0.46)
	smooth(face,at+Vector3(-direction*0.011,-0.004,-0.083),Vector3(wide*0.73,0.157,0.071),IRIS,0.34)
	smooth(face,at+Vector3(-direction*0.011,0.002,-0.115),Vector3(wide*0.46,0.111,0.048),Color("#30242d"),0.19)
	smooth(face,at+Vector3(-0.027,0.032,-0.139),Vector3(0.045,0.045,0.025),Color("#fff1d0"),0.28)

func nose(face: Node3D, at: Vector3, width: float) -> void:
	smooth(face,at,Vector3(width,0.124,0.095),NOSE,0.38)
	smooth(face,at+Vector3(-0.021,0.031,-0.041),Vector3(width*0.38,0.026,0.015),Color("#8b7378"),0.24)

func paws(model: Node3D, body: Color, paw: Color, distance: float) -> void:
	for side in [-1,1]:
		var suffix := "L" if side<0 else "R"
		var arm := joint(model,"Arm"+suffix,Vector3(side*distance,0.61,0.0))
		arm.rotation.z = side*0.19
		fur(arm,Vector3(0,-0.13,-0.021),Vector3(0.245,0.47,0.25),body)
		fur(arm,Vector3(0,-0.30,-0.055),Vector3(0.23,0.226,0.24),paw)
		var leg := joint(model,"Foot"+suffix,Vector3(side*0.195,0.31,0.06))
		fur(leg,Vector3(0,-0.10,0),Vector3(0.31,0.37,0.31),body)
		fur(leg,Vector3(0,-0.217,-0.088),Vector3(0.283,0.186,0.40),paw)
		for digit in [-1,0,1]:
			fur(leg,Vector3(digit*0.071,-0.228,-0.243),Vector3(0.082,0.089,0.093),paw.lightened(0.12))

func raccoon(model: Node3D) -> void:
	var gray := Color("#817573")
	fur(model,Vector3(0,0.51,0.04),Vector3(0.68,0.79,0.63),gray)
	fur(model,Vector3(0,0.46,-0.231),Vector3(0.50,0.65,0.22),CREAM)
	paws(model,gray,DARK,0.35)
	var face := joint(model,"Face",Vector3(0,0.92,-0.032))
	fur(face,Vector3.ZERO,Vector3(0.92,0.77,0.72),gray)
	for side in [-1,1]:
		var ear := fur(face,Vector3(side*0.337,0.307,0.015),Vector3(0.223,0.304,0.195),gray.darkened(0.24))
		ear.rotation.z = -side*0.32
		fur(face,Vector3(side*0.35,0.334,-0.058),Vector3(0.133,0.20,0.06),Color("#c3a08a")).rotation.z = -side*0.32
		fur(face,Vector3(side*0.274,-0.099,-0.155),Vector3(0.478,0.31,0.44),CREAM).rotation.z = side*0.27
		for tuft_index in range(3):
			var tuft := fur(face,Vector3(side*(0.37+tuft_index*0.029),-0.087-tuft_index*0.055,-0.093),Vector3(0.28,0.102,0.21),CREAM.darkened(tuft_index*0.035))
			tuft.rotation.z = -side*(0.15+tuft_index*0.31)
		fur(face,Vector3(side*0.229,0.047,-0.271),Vector3(0.36,0.262,0.191),DARK).rotation.z = -side*0.30
		eye(face,Vector3(side*0.202,0.07,-0.339),0.154,side)
		fur(face,Vector3(side*0.198,0.197,-0.283),Vector3(0.247,0.085,0.142),CREAM).rotation.z = -side*0.16
	smooth(face,Vector3(0,-0.141,-0.366),Vector3(0.255,0.102,0.112),DARK)
	fur(face,Vector3(0,-0.1,-0.348),Vector3(0.395,0.205,0.284),CREAM)
	nose(face,Vector3(0,-0.062,-0.497),0.186)
	var tail := joint(model,"Tail",Vector3(0,0.35,0.24))
	for index in range(8):
		var radial := 0.405 - absf(index-2)*0.039
		var tier := fur(tail,Vector3(0.02*index,0.026*index,0.12*index),Vector3(radial,radial*0.83,0.27),DARK if index%3==0 or index>6 else gray.lightened(0.20))
		tier.rotation.x = -0.17

func capybara(model: Node3D) -> void:
	var coat := Color("#a7734f")
	var snout := Color("#ce9a67")
	var paw := Color("#635044")
	fur(model,Vector3(0,0.46,0.115),Vector3(0.76,0.77,0.76),coat)
	fur(model,Vector3(0,0.49,-0.19),Vector3(0.51,0.57,0.21),snout)
	paws(model,coat,paw,0.365)
	var face := joint(model,"Face",Vector3(0,0.93,-0.13))
	fur(face,Vector3(0,0,0.02),Vector3(0.83,0.76,0.73),coat)
	fur(face,Vector3(0,0.09,-0.23),Vector3(0.56,0.51,0.46),coat.lightened(0.10))
	fur(face,Vector3(0,-0.18,-0.28),Vector3(0.68,0.386,0.62),snout)
	fur(face,Vector3(0,-0.127,-0.403),Vector3(0.58,0.29,0.43),snout.lightened(0.07))
	smooth(face,Vector3(0,-0.22,-0.514),Vector3(0.37,0.054,0.083),DARK)
	for side in [-1,1]:
		fur(face,Vector3(side*0.302,0.307,0.072),Vector3(0.199,0.218,0.151),paw).rotation.z = -side*0.22
		fur(face,Vector3(side*0.304,0.317,0.010),Vector3(0.124,0.139,0.06),Color("#c19777"))
		eye(face,Vector3(side*0.263,0.06,-0.278),0.13,side)
		fur(face,Vector3(side*0.263,0.181,-0.247),Vector3(0.165,0.071,0.112),coat.lightened(0.23)).rotation.z = -side*0.16
		smooth(face,Vector3(side*0.124,-0.093,-0.592),Vector3(0.085,0.050,0.04),NOSE,0.47)

static func animate(model: Node3D, time: float, pace: float, flying: bool) -> void:
	var speed := clampf(pace,0.0,1.0)
	var stride := sin(time*11.5)*speed
	var bob := absf(stride)*0.058
	model.position.y = bob if not flying else 0.014*sin(time*8)
	model.get_node("FootL").rotation.x = stride*0.68 if not flying else -0.27
	model.get_node("FootR").rotation.x = -stride*0.68 if not flying else -0.27
	model.get_node("ArmL").rotation.x = -stride*0.59 if not flying else -1.14
	model.get_node("ArmR").rotation.x = stride*0.59 if not flying else -1.14
	model.get_node("Face").rotation.y = sin(time*1.7)*0.052
	var tail := model.get_node_or_null("Tail") as Node3D
	if tail != null:
		tail.rotation.y = sin(time*(4.6 if speed>0.1 else 2.8))*(0.10+speed*0.19)
