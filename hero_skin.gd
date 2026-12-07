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
	var eye_socket := joint(face,"EyeL" if side < 0 else "EyeR",at)
	eye_socket.rotation.y = -direction*0.21
	var rim := fur(eye_socket,Vector3(0,0,0.027),Vector3(wide*1.20,0.213,0.16),DARK)
	rim.rotation.z = direction*0.11
	smooth(eye_socket,Vector3(0,0,-0.027),Vector3(wide,0.163,0.116),Color("#c4a78a"),0.46)
	smooth(eye_socket,Vector3(-direction*0.008,-0.002,-0.079),Vector3(wide*0.91,0.155,0.066),IRIS.lightened(0.11),0.24)
	smooth(eye_socket,Vector3(-direction*0.010,-0.002,-0.107),Vector3(wide*0.64,0.126,0.039),Color("#20191b"),0.12)
	smooth(eye_socket,Vector3(-0.022,0.035,-0.125),Vector3(0.039,0.036,0.019),Color("#fff0d6"),0.26)
	smooth(eye_socket,Vector3(0.025,-0.022,-0.124),Vector3(0.014,0.013,0.015),Color("#c4ad91"),0.34)

func sculpt_face(face: Node3D, tint: Color, muzzle: Color) -> void:
	var geometry := FACE_MESH.build(species)
	var model: MeshInstance3D = game.mesh(face,geometry,Vector3.ZERO,tint)
	var shader_material := ShaderMaterial.new()
	shader_material.shader = FUR
	shader_material.set_shader_parameter("fibers",fibers)
	shader_material.set_shader_parameter("fur_color",tint)
	shader_material.set_shader_parameter("face_species",species)
	shader_material.set_shader_parameter("cheek_color",muzzle)
	shader_material.set_shader_parameter("mask_color",DARK)
	shader_material.set_shader_parameter("texture_scale",2.1)
	model.material_override = shader_material
	var feathering := fur_outline(geometry)
	var detail: MeshInstance3D = game.mesh(face,feathering,Vector3.ZERO,tint)
	detail.material_override = shader_material
	detail.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func fur_outline(source: ArrayMesh) -> ArrayMesh:
	var arrays := source.surface_get_arrays(0)
	var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var uvs: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rng := RandomNumberGenerator.new()
	rng.seed = 755+species
	for index in range(0,points.size(),2):
		var point := points[index]
		var normal := normals[index]
		if (absf(normal.x)<0.46 and point.y<0.23) or (point.z < -0.34) or point.y < -0.15:
			continue
		var sweep := Vector3(0.96*signf(point.x),-0.38,0.38)
		if point.y > 0.24:
			sweep = Vector3(0.37,0.77,0.26)
		var wedge := normal.cross(sweep).normalized()
		var length := rng.randf_range(0.019,0.047)*(1.0 if species==0 else 0.72)
		var base := point-normal*0.003
		var tip := base+normal*length*0.54+sweep.normalized()*length*0.76
		for vertex in [base+wedge*0.008,base-wedge*0.008,tip]:
			tool.set_normal(normal)
			tool.set_uv(uvs[index])
			tool.add_vertex(vertex)
	return tool.commit()

func mouth(face: Node3D) -> void:
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	var half_width := 0.165 if species==0 else 0.188
	var center := -0.176 if species==0 else -0.205
	for index in range(20):
		var a := -1.0+index*0.1
		var b := a+0.1
		for mark in [Vector2(a,0),Vector2(b,1),Vector2(a,1),Vector2(a,0),Vector2(b,0),Vector2(b,1)]:
			var u: Vector2 = mark
			var curve := sqrt(maxf(0.0,1.0-u.x*u.x))
			var top := center+0.043*u.x*u.x
			var edge := FACE_MESH.front(u.x*half_width,top-u.y*curve*(0.075 if species==0 else 0.047),species)
			tool.set_normal(Vector3.FORWARD)
			tool.add_vertex(edge+Vector3.FORWARD*0.005)
	var smile: MeshInstance3D = game.mesh(face,tool.commit(),Vector3.ZERO,Color("#342122"))
	smile.material_override.cull_mode = BaseMaterial3D.CULL_DISABLED
	var tongue := FACE_MESH.front(0.005,center-(0.057 if species==0 else 0.034),species)
	smooth(face,tongue+Vector3.FORWARD*0.009,Vector3(0.082,0.023,0.020),Color("#bb776c"),0.70)

func striped_tail(tail: Node3D, gray: Color) -> void:
	var outil := SurfaceTool.new()
	outil.begin(Mesh.PRIMITIVE_TRIANGLES)
	for row in range(24):
		for ring in range(18):
			for vertex in [Vector2(row,ring),Vector2(row+1,ring),Vector2(row,ring+1),Vector2(row,ring+1),Vector2(row+1,ring),Vector2(row+1,ring+1)]:
				var v: Vector2 = vertex
				var t := v.x/24.0
				var angle := TAU*v.y/18.0
				var profile := 0.10+0.124*sin(pow(t,0.67)*PI)
				profile *= minf(1.0,0.016+(1.0-t)*7.0)
				var normal := Vector3(cos(angle),sin(angle),0)
				var center := Vector3(0.245*t*t,0.19*sin(t*2.15),0.94*t)
				outil.set_uv(Vector2(v.y/18.0,t))
				outil.set_normal(normal)
				outil.add_vertex(center+normal*profile)
	var shape: MeshInstance3D = game.mesh(tail,outil.commit(),Vector3.ZERO,gray)
	var finish := ShaderMaterial.new()
	finish.shader = FUR
	finish.set_shader_parameter("fibers",fibers)
	finish.set_shader_parameter("fur_color",gray.lightened(0.18))
	finish.set_shader_parameter("mask_color",DARK.darkened(0.06))
	finish.set_shader_parameter("striped_tail",true)
	shape.material_override = finish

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
	var gray := Color("#8a7d73")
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
		eye(face,Vector3(side*0.194,0.073,-0.303),0.155,side)
	mouth(face)
	nose(face,Vector3(0,-0.072,-0.493),0.190)
	var tail := joint(model,"Tail",Vector3(0,0.35,0.24))
	striped_tail(tail,gray)

func capybara(model: Node3D) -> void:
	species = 1
	fibers = load("res://art/fur-capybara.jpg")
	var coat := Color("#b38158")
	var snout := Color("#d3a674")
	var paw := Color("#635044")
	fur(model,Vector3(0,0.46,0.115),Vector3(0.76,0.77,0.76),coat)
	fur(model,Vector3(0,0.49,-0.19),Vector3(0.51,0.57,0.21),snout)
	paws(model,coat,paw,0.365)
	var face := joint(model,"Face",Vector3(0,0.93,-0.13))
	sculpt_face(face,coat,snout)
	for side in [-1,1]:
		fur(face,Vector3(side*0.272,0.317,0.093),Vector3(0.199,0.212,0.156),coat.darkened(0.34)).rotation.z = -side*0.19
		fur(face,Vector3(side*0.275,0.327,0.024),Vector3(0.115,0.13,0.063),Color("#ac8466"))
		eye(face,Vector3(side*0.236,0.081,-0.246),0.131,side)
		# Capybaras have a wide, softly squared muzzle with two dark nostrils.
		smooth(face,Vector3(side*0.104,-0.083,-0.639),Vector3(0.092,0.054,0.051),NOSE,0.51).rotation.z = side*0.24
	mouth(face)

static func animate(model: Node3D, time: float, pace: float, flying: bool) -> void:
	var speed := clampf(pace,0.0,1.0)
	var stride := sin(time*11.5)*speed
	var bob := absf(stride)*0.058
	model.position.y = bob if not flying else 0.014*sin(time*8)
	model.get_node("FootL").rotation.x = stride*0.68 if not flying else -0.27
	model.get_node("FootR").rotation.x = -stride*0.68 if not flying else -0.27
	model.get_node("ArmL").rotation.x = -stride*0.59 if not flying else -1.14
	model.get_node("ArmR").rotation.x = stride*0.59 if not flying else -1.14
	var head := model.get_node("Face") as Node3D
	head.rotation.y = sin(time*1.7)*0.068
	head.rotation.x = sin(time*0.89)*0.033
	var blink := minf(1.0,absf(fposmod(time+0.13,5.6)-5.1)*11.0+0.12)
	head.get_node("EyeL").scale.y = blink
	head.get_node("EyeR").scale.y = blink
	var tail := model.get_node_or_null("Tail") as Node3D
	if tail != null:
		tail.rotation.y = sin(time*(4.6 if speed>0.1 else 2.8))*(0.10+speed*0.19)
