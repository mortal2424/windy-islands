extends RefCounted

const FUR := preload("res://fur.gdshader")
const FACE_MESH := preload("res://face_mesh.gd")
const CREAM := Color("#f0d2aa")
const DARK := Color("#3a3037")
const NOSE := Color("#332933")
const IRIS := Color("#916343")

var game: Node3D
var fibers: Texture2D
var materials: Dictionary = {}
var species := 0

func _init(level: Node3D) -> void:
	game = level
	fibers = load("res://art/fur-raccoon.jpg")

func joint(parent: Node3D, id: String, at: Vector3) -> Node3D:
	var part := Node3D.new()
	part.name = id
	parent.add_child(part)
	part.position = at
	return part

func fur(part: Node3D, at: Vector3, size: Vector3, tint: Color) -> MeshInstance3D:
	var blob: MeshInstance3D = game.oval(part,at,size,tint)
	var key := "%d:%s" % [species,tint.to_html()]
	if not materials.has(key):
		var shader_material := ShaderMaterial.new()
		shader_material.shader = FUR
		shader_material.set_shader_parameter("fibers",fibers)
		shader_material.set_shader_parameter("fur_color",tint)
		materials[key] = shader_material
	blob.material_override = materials[key]
	return blob

func smooth(part: Node3D, at: Vector3, size: Vector3, tint: Color, roughness := 0.75) -> MeshInstance3D:
	var blob: MeshInstance3D = game.oval(part,at,size,tint)
	blob.material_override.roughness = roughness
	return blob

func eye(face: Node3D, at: Vector3, wide: float, side: int) -> void:
	var direction := float(side)
	var lid := fur(face,at+Vector3(0,0,0.025),Vector3(wide*1.16,0.211,0.151),DARK)
	lid.rotation.z = -direction*0.11
	smooth(face,at+Vector3(0,0,-0.030),Vector3(wide,0.167,0.117),Color("#af8e6f"),0.48)
	smooth(face,at+Vector3(-direction*0.010,-0.001,-0.086),Vector3(wide*0.85,0.149,0.060),IRIS,0.29)
	smooth(face,at+Vector3(-direction*0.011,-0.002,-0.108),Vector3(wide*0.62,0.121,0.039),Color("#261b22"),0.14)
	smooth(face,at+Vector3(-0.025,0.034,-0.127),Vector3(0.036,0.033,0.021),Color("#fff1d8"),0.26)
	smooth(face,at+Vector3(0.021,-0.024,-0.126),Vector3(0.015,0.013,0.012),Color("#c4ad91"),0.34)

func sculpt_face(face: Node3D, tint: Color, muzzle: Color) -> void:
	var model: MeshInstance3D = game.mesh(face,FACE_MESH.build(species),Vector3.ZERO,tint)
	var shader_material := ShaderMaterial.new()
	shader_material.shader = FUR
	shader_material.set_shader_parameter("fibers",fibers)
	shader_material.set_shader_parameter("fur_color",tint)
	shader_material.set_shader_parameter("face_species",species)
	shader_material.set_shader_parameter("cheek_color",muzzle)
	shader_material.set_shader_parameter("mask_color",DARK)
	shader_material.set_shader_parameter("texture_scale",2.1)
	model.material_override = shader_material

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
	sculpt_face(face,gray,CREAM)
	for side in [-1,1]:
		var ear := fur(face,Vector3(side*0.334,0.291,0.019),Vector3(0.225,0.295,0.190),gray.lightened(0.11))
		ear.rotation.z = -side*0.35
		fur(face,Vector3(side*0.347,0.317,-0.058),Vector3(0.142,0.192,0.064),Color("#a38978")).rotation.z = -side*0.35
		for tuft_index in range(3):
			var tuft := fur(face,Vector3(side*(0.36+tuft_index*0.030),-0.071-tuft_index*0.057,-0.112),Vector3(0.287,0.095,0.19),CREAM.darkened(tuft_index*0.06))
			tuft.rotation.z = -side*(0.14+tuft_index*0.31)
		eye(face,Vector3(side*0.207,0.072,-0.304),0.140,side)
		smooth(face,Vector3(side*0.098,-0.162,-0.443),Vector3(0.172,0.047,0.062),DARK).rotation.z = side*0.20
	smooth(face,Vector3(0,-0.181,-0.467),Vector3(0.177,0.076,0.087),DARK)
	smooth(face,Vector3(0,-0.196,-0.498),Vector3(0.088,0.027,0.023),Color("#ad6259"))
	nose(face,Vector3(0,-0.072,-0.493),0.190)
	var tail := joint(model,"Tail",Vector3(0,0.35,0.24))
	for index in range(8):
		var radial := 0.405 - absf(index-2)*0.039
		var tier := fur(tail,Vector3(0.02*index,0.026*index,0.12*index),Vector3(radial,radial*0.83,0.27),DARK if index%3==0 or index>6 else gray.lightened(0.20))
		tier.rotation.x = -0.17

func capybara(model: Node3D) -> void:
	species = 1
	fibers = load("res://art/fur-capybara.jpg")
	var coat := Color("#a7734f")
	var snout := Color("#ce9a67")
	var paw := Color("#635044")
	fur(model,Vector3(0,0.46,0.115),Vector3(0.76,0.77,0.76),coat)
	fur(model,Vector3(0,0.49,-0.19),Vector3(0.51,0.57,0.21),snout)
	paws(model,coat,paw,0.365)
	var face := joint(model,"Face",Vector3(0,0.93,-0.13))
	sculpt_face(face,coat,snout)
	for side in [-1,1]:
		fur(face,Vector3(side*0.272,0.317,0.093),Vector3(0.199,0.212,0.156),coat.darkened(0.34)).rotation.z = -side*0.19
		fur(face,Vector3(side*0.275,0.327,0.024),Vector3(0.115,0.13,0.063),Color("#ac8466"))
		eye(face,Vector3(side*0.247,0.073,-0.235),0.117,side)
		# Capybaras have a wide, softly squared muzzle with two dark nostrils.
		smooth(face,Vector3(side*0.104,-0.083,-0.639),Vector3(0.092,0.054,0.051),NOSE,0.51).rotation.z = side*0.24
		smooth(face,Vector3(side*0.092,-0.213,-0.622),Vector3(0.179,0.040,0.065),DARK).rotation.z = side*0.19
	smooth(face,Vector3(0,-0.228,-0.634),Vector3(0.107,0.050,0.061),DARK)
	smooth(face,Vector3(0,-0.24,-0.654),Vector3(0.062,0.020,0.019),Color("#a85c51"))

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
