extends RefCounted

const LEAVES := preload("res://foliage.gdshader")

var level: Node3D
var rng := RandomNumberGenerator.new()
var leaf_placements: Array[Transform3D] = []
var leaf_colors := PackedColorArray()
var blade_placements: Array[Transform3D] = []
var blade_colors := PackedColorArray()

func _init(game: Node3D) -> void:
	level = game
	rng.seed = 56428

func tree(at: Vector3, blossom: bool, bark: Material) -> void:
	var family := rng.randf_range(0.82,1.24)
	var crown := at+Vector3(0,2.23,0)*family
	var lean := Vector3(rng.randf_range(-0.32,0.32),0,rng.randf_range(-0.28,0.28))
	limb(at,at+Vector3(0,1.42,0)*family+lean*0.45,0.25*family,0.15*family,bark)
	limb(at+Vector3(0,1.38,0)*family+lean*0.45,crown+lean,0.15*family,0.075*family,bark)
	for index in range(5):
		var angle := float(index)*TAU/5.0+rng.randf_range(-0.29,0.29)
		var direction := Vector3(cos(angle),0,sin(angle))
		var low := crown+direction*0.4*family+Vector3.DOWN*0.49*family
		var outer := crown+direction*rng.randf_range(0.69,1.24)*family+Vector3.UP*rng.randf_range(-0.08,0.32)*family
		limb(at+Vector3.UP*1.35*family,low,0.103,0.057,bark)
		limb(low,outer,0.057,0.027,bark)
		for copy in range(3):
			card(outer+Vector3(rng.randf_range(-0.39,0.39),rng.randf_range(-0.10,0.42),rng.randf_range(-0.39,0.39))*family,angle+copy*1.07,family*rng.randf_range(0.92,1.23),blossom)
	for tier in range(4):
		card(crown+lean+Vector3.UP*(0.53+tier*0.12)*family,tier*1.24,family*(1.31-tier*0.125),blossom)
	grass(at,0.88,11)

func limb(start: Vector3, end: Vector3, bottom: float, top: float, bark: Material) -> void:
	var vector := end-start
	var branch: MeshInstance3D = level.cylinder(level,(start+end)*0.5,top,bottom,vector.length(),Color("#7b6247"),8)
	branch.quaternion = Quaternion(Vector3.UP,vector.normalized())
	branch.material_override = bark

func card(at: Vector3, angle: float, width: float, blossom: bool) -> void:
	var rotation := Basis.from_euler(Vector3(rng.randf_range(-0.44,0.56),angle,rng.randf_range(-0.36,0.36)))
	var scale := Vector3(width*1.63,width,width)
	leaf_placements.append(Transform3D(rotation.scaled_local(scale),at))
	var light := rng.randf_range(0.84,1.19)
	var tint := Color(1.08,0.61,0.74,0.93) if blossom else Color(0.94,1.09,0.81,0.0)
	leaf_colors.append(Color(minf(1.0,tint.r*light),minf(1.0,tint.g*light),minf(1.0,tint.b*light),tint.a))

func grass(at: Vector3, spread: float, count: int) -> void:
	for index in range(count):
		var angle := rng.randf_range(0,TAU)
		var point := at+Vector3(cos(angle),0,sin(angle))*rng.randf_range(0.03,spread)
		var height := rng.randf_range(0.49,1.65)
		var rotation := Basis(Vector3.UP,angle)
		blade_placements.append(Transform3D(rotation.scaled_local(Vector3(height,height,height)),point))
		var tone := rng.randf_range(0.82,1.0)
		blade_colors.append(Color(0.35*tone,0.41*tone,0.17*tone,0.0))

func blades() -> ArrayMesh:
	var out := SurfaceTool.new()
	out.begin(Mesh.PRIMITIVE_TRIANGLES)
	for index in range(5):
		var at := -0.108+index*0.051
		var height := 0.18+0.075*sin(index*1.78+0.91)
		var facing := Basis(Vector3.UP,float(index)*1.12)
		var bend := 0.04*sin(index*2.14)
		var points := [
			Vector3(at-0.012,0,0),Vector3(at+0.012,0,0),Vector3(at-0.009,height*0.53,0.017),
			Vector3(at+0.008,height*0.53,0.017),Vector3(at+bend,height,0.036)
		]
		for vertex in [0,2,1,1,2,3,2,4,3]:
			var position: Vector3 = points[vertex]
			out.set_normal(facing*Vector3(0,0.24,0.97))
			out.set_uv(Vector2(float(vertex%2),1.0-position.y/height))
			out.add_vertex(facing*position)
	return out.commit()

func merge(name: String, shape: Mesh, transforms: Array[Transform3D], colors: PackedColorArray, ground: bool) -> void:
	if transforms.is_empty():
		return
	var combined := MultiMesh.new()
	combined.transform_format = MultiMesh.TRANSFORM_3D
	combined.use_colors = true
	combined.mesh = shape
	combined.instance_count = transforms.size()
	for index in range(transforms.size()):
		combined.set_instance_transform(index,transforms[index])
		combined.set_instance_color(index,colors[index])
	var appearance := ShaderMaterial.new()
	appearance.shader = LEAVES
	appearance.set_shader_parameter("foliage_map",preload("res://art/leaf-bough.webp"))
	appearance.set_shader_parameter("is_grass",ground)
	var batch := MultiMeshInstance3D.new()
	batch.name = name
	batch.multimesh = combined
	batch.material_override = appearance
	batch.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if ground else GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	if OS.get_cmdline_user_args().has("--world"):
		batch.set_meta("export_transforms",transforms)
		batch.set_meta("export_colors",colors)
	level.add_child(batch)

func finish() -> void:
	var billboard := QuadMesh.new()
	billboard.size = Vector2(1.48,1.18)
	merge("TreeCanopies",billboard,leaf_placements,leaf_colors,false)
	merge("MeadowGrass",blades(),blade_placements,blade_colors,true)
