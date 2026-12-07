extends RefCounted

const FABRIC := preload("res://tailored.gdshader")
const LINEN := preload("res://art/linen.jpg")
const LEATHER := preload("res://art/leather.jpg")
const GOLD := Color("#ffc65b")
const LUGGAGE := Color("#92603d")

var game: Node3D
var materials: Dictionary = {}

func _init(level: Node3D) -> void:
	game = level

func material(tone: Color, leather: bool) -> ShaderMaterial:
	var key := "%s:%s" % [tone.to_html(),leather]
	if not materials.has(key):
		var mat := ShaderMaterial.new()
		mat.shader = FABRIC
		mat.set_shader_parameter("weave",LEATHER if leather else LINEN)
		mat.set_shader_parameter("tint",tone)
		mat.set_shader_parameter("repetitions",1.85 if leather else 2.65)
		mat.set_shader_parameter("roughness",0.67 if leather else 0.88)
		mat.set_shader_parameter("glowing_edges",not leather)
		materials[key] = mat
	return materials[key]

func cloth(parent: Node3D, at: Vector3, size: Vector3, tint: Color, leather := false) -> MeshInstance3D:
	var item: MeshInstance3D = game.oval(parent,at,size,tint)
	item.material_override = material(tint,leather)
	return item

func scarf(parent: Node3D) -> void:
	var folds := Node3D.new()
	folds.name = "Scarf"
	parent.add_child(folds)
	folds.position = Vector3(0.28,0.70,0.19)
	cloth(parent,Vector3(0,0.70,0.008),Vector3(0.79,0.223,0.684),GOLD)
	cloth(parent,Vector3(0,0.748,0.019),Vector3(0.765,0.145,0.68),GOLD.lightened(0.14))
	cloth(parent,Vector3(0.21,0.685,-0.223),Vector3(0.259,0.204,0.201),GOLD.lightened(0.07))
	for half in range(2):
		var tool := SurfaceTool.new()
		tool.begin(Mesh.PRIMITIVE_TRIANGLES)
		for index in range(13):
			var a := float(index)/13.0
			var b := float(index+1)/13.0
			for uv in [Vector2(0,a),Vector2(1,a),Vector2(0,b),Vector2(0,b),Vector2(1,a),Vector2(1,b)]:
				var t: Vector2 = uv
				tool.set_uv(t)
				tool.set_normal(Vector3.UP)
				var width := 0.19*(1.0-t.y*0.12)
				var side := float(half)
				tool.add_vertex(Vector3((t.x-0.5)*width+sin(t.y*2.3)*side*0.16,0.074*sin(t.y*4.1+t.x)+t.y*0.17-side*0.10,t.y*(0.73-side*0.14)))
		var fold: MeshInstance3D = game.mesh(folds,tool.commit(),Vector3.ZERO,GOLD)
		fold.material_override = material(GOLD if half==0 else GOLD.darkened(0.14),false)

func pack(parent: Node3D) -> void:
	cloth(parent,Vector3(0,0.465,0.340),Vector3(0.475,0.48,0.346),LUGGAGE,true)
	cloth(parent,Vector3(0,0.590,0.475),Vector3(0.42,0.165,0.19),LUGGAGE.lightened(0.22),true)
	cloth(parent,Vector3(0.07,0.47,0.521),Vector3(0.122,0.34,0.056),Color("#926143"),true)
	game.oval(parent,Vector3(0.069,0.48,0.567),Vector3(0.095,0.080,0.031),GOLD)
	for side in [-1,1]:
		cloth(parent,Vector3(side*0.232,0.56,-0.200),Vector3(0.092,0.385,0.092),Color("#8b5d44"),true).rotation.z = side*0.31
		var clasp: MeshInstance3D = game.block(parent,Vector3(side*0.223,0.522,-0.255),Vector3(0.075,0.075,0.027),Color("#be8e54"))
		clasp.rotation.z = side*0.31
		clasp.material_override.metallic = 0.44
