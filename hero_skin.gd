extends RefCounted

const FUR := preload("res://fur.gdshader")
const FACE_MESH := preload("res://face_mesh.gd")
const SHAPES := preload("res://character_shapes.gd")
const EYE := preload("res://eye.gdshader")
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

func eye(face: Node3D, at: Vector3, width: float, side: int) -> void:
	var direction := float(side)
	var eye_socket := joint(face,"EyeL" if side < 0 else "EyeR",at)
	eye_socket.rotation.y = -direction*(0.31 if species==1 else 0.17)
	eye_socket.rotation.z = direction*0.10
	fur(eye_socket,Vector3(0,0,0.030),Vector3(width*1.10,0.146 if species==0 else 0.132,0.102),DARK if species==0 else Color("#644738"))
	var globe: MeshInstance3D = game.oval(eye_socket,Vector3(0,0.0,-0.025),Vector3(width,0.127 if species==0 else 0.113,0.124),IRIS)
	var finish := ShaderMaterial.new()
	finish.shader = EYE
	finish.set_shader_parameter("iris",Color("#996237") if species==0 else Color("#644028"))
	finish.set_shader_parameter("sclera",Color("#9f856e") if species==0 else Color("#7b604d"))
	finish.set_shader_parameter("look",-direction*0.068)
	globe.material_override = finish

func torso(model: Node3D, coat: Color, belly: Color) -> void:
	var skin: MeshInstance3D = game.mesh(model,SHAPES.torso(species),Vector3.ZERO,coat)
	var finish := ShaderMaterial.new()
	finish.shader = FUR
	finish.set_shader_parameter("fibers",fibers)
	finish.set_shader_parameter("fur_color",coat)
	finish.set_shader_parameter("cheek_color",belly)
	finish.set_shader_parameter("belly",true)
	skin.material_override = finish

func ear(face: Node3D, side: int, at: Vector3, coat: Color) -> void:
	var pinna := joint(face,"EarL" if side<0 else "EarR",at)
	pinna.rotation.z = side*(-0.34 if species==0 else -0.21)
	pinna.rotation.y = side*0.16
	var outline := Vector3(0.232,0.29,0.151) if species==0 else Vector3(0.18,0.202,0.121)
	fur(pinna,Vector3(0,0,0.045),outline,coat)
	var inset: MeshInstance3D = game.mesh(pinna,SHAPES.pinna(species),Vector3(0,0,-0.005),coat)
	var finish := ShaderMaterial.new()
	finish.shader = FUR
	finish.set_shader_parameter("fibers",fibers)
	finish.set_shader_parameter("fur_color",coat.lightened(0.09))
	finish.set_shader_parameter("ear_tint",true)
	inset.material_override = finish

func whiskers(face: Node3D, side: int) -> void:
	var base := Vector3(side*(0.106 if species==0 else 0.149),-0.107,-0.432 if species==0 else -0.554)
	for strand in range(3):
		var start := base+Vector3(side*strand*0.012,-strand*0.017,0)
		var middle := start+Vector3(side*(0.091+strand*0.008),0.023-strand*0.012,0.024)
		var end := middle+Vector3(side*(0.123-strand*0.009),0.009-strand*0.007,0.051)
		var shade := Color("#c1a989") if species==0 else Color("#a68468")
		for segment in [[start,middle],[middle,end]]:
			var a: Vector3 = segment[0]
			var b: Vector3 = segment[1]
			var fiber: MeshInstance3D = game.cylinder(face,(a+b)*0.5,0.00065,0.0013,a.distance_to(b),shade,5)
			fiber.quaternion = Quaternion(Vector3.UP,(b-a).normalized())
			fiber.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func sculpt_face(face: Node3D, tint: Color, muzzle: Color) -> void:
	var geometry := FACE_MESH.build(species)
	var model: MeshInstance3D = game.mesh(face,geometry,Vector3.ZERO,tint)
	var shader_material := ShaderMaterial.new()
	shader_material.shader = FUR
	shader_material.set_shader_parameter("fibers",fibers)
	shader_material.set_shader_parameter("fur_color",tint)
	shader_material.set_shader_parameter("face_species",species)
	shader_material.set_shader_parameter("facial_albedo",preload("res://art/face-raccoon.webp") if species==0 else preload("res://art/face-capybara.webp"))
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
		if (absf(normal.x)<0.46 and point.y<0.23) or (point.z < -0.34) or point.y < -0.15 or (species==1 and point.y>0.20):
			continue
		var sweep := Vector3(0.96*signf(point.x),-0.38,0.38)
		if point.y > 0.24:
			sweep = Vector3(0.37,0.77,0.26)
		var wedge := normal.cross(sweep).normalized()
		var length := rng.randf_range(0.020,0.042)*(1.0 if species==0 else 0.53)
		var base := point-normal*0.003
		var tip := base+normal*length*0.54+sweep.normalized()*length*0.76
		for vertex in [base+wedge*0.006,base-wedge*0.006,tip]:
			tool.set_normal(normal)
			tool.set_uv(uvs[index])
			tool.add_vertex(vertex)
	return tool.commit()

func mouth(face: Node3D) -> void:
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	var half_width := 0.163 if species==0 else 0.174
	var center := -0.154 if species==0 else -0.197
	for index in range(20):
		var a := -1.0+index*0.1
		var b := a+0.1
		for mark in [Vector2(a,0),Vector2(b,1),Vector2(a,1),Vector2(a,0),Vector2(b,0),Vector2(b,1)]:
			var u: Vector2 = mark
			var curve := sqrt(maxf(0.0,1.0-u.x*u.x))
			var top := center+0.043*u.x*u.x
			var edge := FACE_MESH.front(u.x*half_width,top-u.y*curve*(0.090 if species==0 else 0.052),species)
			tool.set_normal(Vector3.FORWARD)
			tool.add_vertex(edge+Vector3.FORWARD*0.005)
	var smile: MeshInstance3D = game.mesh(face,tool.commit(),Vector3.ZERO,Color("#342122"))
	smile.material_override.cull_mode = BaseMaterial3D.CULL_DISABLED
	var tongue := FACE_MESH.front(0.005,center-(0.057 if species==0 else 0.034),species)
	smooth(face,tongue+Vector3.FORWARD*0.009,Vector3(0.086,0.025,0.020),Color("#bd766a"),0.70)
	var upper := FACE_MESH.front(0.0,center-0.016,species)
	smooth(face,upper+Vector3.FORWARD*0.006,Vector3(0.099,0.026,0.022),Color("#e9d3ac"),0.56)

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
	var gray := Color("#827773")
	torso(model,gray,CREAM)
	paws(model,gray,DARK,0.325)
	var face := joint(model,"Face",Vector3(0,0.945,-0.041))
	sculpt_face(face,gray,CREAM)
	for side in [-1,1]:
		ear(face,side,Vector3(side*0.323,0.284,0.025),gray.lightened(0.09))
		for tuft_index in range(3):
			var tuft := fur(face,Vector3(side*(0.36+tuft_index*0.030),-0.071-tuft_index*0.057,-0.112),Vector3(0.287,0.095,0.19),CREAM.darkened(tuft_index*0.06))
			tuft.rotation.z = -side*(0.14+tuft_index*0.31)
		eye(face,Vector3(side*0.184,0.084,-0.292),0.144,side)
		whiskers(face,side)
	mouth(face)
	nose(face,Vector3(0,-0.067,-0.484),0.171)
	var tail := joint(model,"Tail",Vector3(0,0.35,0.24))
	striped_tail(tail,gray)

func capybara(model: Node3D) -> void:
	species = 1
	fibers = load("res://art/fur-capybara.jpg")
	var coat := Color("#b18363")
	var snout := Color("#c29a75")
	var paw := Color("#635044")
	torso(model,coat,snout)
	paws(model,coat,paw,0.365)
	var face := joint(model,"Face",Vector3(0,0.91,-0.116))
	sculpt_face(face,coat,snout)
	for side in [-1,1]:
		ear(face,side,Vector3(side*0.273,0.302,0.075),coat.darkened(0.22))
		eye(face,Vector3(side*0.217,0.088,-0.246),0.112,side)
		whiskers(face,side)
		# Capybaras have a wide, softly squared muzzle with two dark nostrils.
		smooth(face,Vector3(side*0.102,-0.064,-0.56),Vector3(0.076,0.050,0.045),NOSE,0.51).rotation.z = side*0.24
	mouth(face)

static func animate(model: Node3D, time: float, pace: float, flying: bool) -> void:
	var speed := clampf(pace,0.0,1.0)
	var stride := sin(time*11.5)*speed
	var bob := absf(stride)*0.034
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
	head.get_node("EarL").rotation.x = 0.05*sin(time*2.2+0.53)*speed
	head.get_node("EarR").rotation.x = 0.05*sin(time*2.2-0.53)*speed
	var tail := model.get_node_or_null("Tail") as Node3D
	if tail != null:
		tail.rotation.y = sin(time*(4.6 if speed>0.1 else 2.8))*(0.10+speed*0.19)
