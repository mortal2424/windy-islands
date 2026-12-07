extends SceneTree

var output: String
var binary: FileAccess
var mesh_ids: Dictionary = {}
var material_ids: Dictionary = {}
var material_values: Dictionary = {}
var texture_paths: Dictionary = {}
var objects: Array = []
var meshes: Array = []
var materials: Array = []
var colliders: Array = []
var targets: Array = []
var joints: Array = []
var signs: Array = []
const JOINT_NAMES := ["Face","ArmL","ArmR","FootL","FootR","Tail"]
var detached: Dictionary = {}
var full_world := false

func _initialize() -> void:
	export_preview.call_deferred()

func export_preview() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() not in [1,2] or (args.size()==2 and args[1]!="--world"):
		push_error("Pass the Unity PreviewData folder after --.")
		quit(1)
		return
	output = args[0]
	full_world = args.size()==2
	DirAccess.make_dir_recursive_absolute(output.path_join("Textures"))
	binary = FileAccess.open(output.path_join("scene-meshes.bytes"),FileAccess.WRITE)
	if binary == null:
		push_error("Cannot write mesh data.")
		quit(1)
		return
	var game = load("res://main.tscn").instantiate()
	root.add_child(game)
	game.resume_game()
	game.set_physics_process(false)
	if full_world:
		for i in game.feathers.size():
			detach(game.feathers[i],"Feather %02d" % i)
		for i in game.bells.size():
			detach(game.bells[i],"Bell %02d" % i)
		detach(game.compass,"Compass")
		detach(game.sails,"Windmill")
		game.beacon.name = "Beacon glass"
	else:
		for token in game.feathers+game.bells+game.wind_rings+[game.compass]:
			token.hide()
	game.dress(0,0)
	game.show_companion(1)
	game.dress_model(game.companion_clothing,1,1)
	game.hero.position = Vector3(-0.78,0,8.3)
	game.companion.position = Vector3(0.84,0,8.3)
	game.raccoon.rotation.y = -0.075
	game.companion.rotation.y = 0.115
	if full_world:
		refine_animal(game.raccoon_model,false)
		refine_animal(game.companion_models[1],true)
		detach_outfits(game)
		game.wing.show()
		detach(game.wing,"Glider")
	var assets: Array[Node] = game.get_children()
	for node in assets:
		if node != game.hero and node != game.companion:
			capture(node,0)
			if full_world:
				capture_colliders(node)
	capture(game.raccoon,1)
	capture(game.companion,2)
	for node in detached:
		capture(node, detached[node])
	var sky := texture(load("res://art/cloud-panorama.jpg"))
	var scene := {
		"format":2 if full_world else 1,"source":"Godot Android build 0.10.0","objects":objects,"meshes":meshes,
		"colliders":colliders,"targets":targets,"joints":joints,"signs":signs,"spawn":xyz(game.checkpoint),
		"materials":materials,"sky":sky,"raccoon":xyz(game.hero.position),"capybara":xyz(game.companion.position)
	}
	var manifest := FileAccess.open(output.path_join("scene.json"),FileAccess.WRITE)
	manifest.store_string(JSON.stringify(scene))
	manifest.close()
	binary.close()
	print("Exported %d renderers, %d meshes, %d materials, %d textures" % [objects.size(),meshes.size(),materials.size(),texture_paths.size()])
	game.music.stop()
	game.chime.stop()
	root.remove_child(game)
	game.free()
	await process_frame
	quit()

func detach_outfits(game: Node) -> void:
	game.clothing.hide()
	game.companion_clothing.hide()
	for species in range(2):
		var root: Node3D = game.raccoon if species==0 else game.companion
		for style in range(3):
			var outfit := Node3D.new()
			root.add_child(outfit)
			game.dress_model(outfit,style,species)
			detach(outfit,"Outfit %d %d" % [species,style])

func refine_animal(model: Node3D, capybara: bool) -> void:
	var face := model.get_node("Face") as Node3D
	face.scale = Vector3(0.93,0.94,1.035) if capybara else Vector3(0.89,0.96,1.11)
	(face.get_node("MouthDetails") as Node3D).hide()
	(face.get_node("MouthSurface") as Node3D).hide()
	var head := face.get_node("FaceSurface") as MeshInstance3D
	head.mesh = load("res://art/characters/%s-head.obj" % ("capybara" if capybara else "raccoon"))
	var fringe := face.get_node("FurFringe") as MeshInstance3D
	fringe.mesh = trim_fur(fringe.mesh,0.36 if capybara else 0.56)
	for side in [-1,1]:
		var id := "L" if side<0 else "R"
		var eye := face.get_node("Eye"+id) as Node3D
		eye.scale = Vector3(0.76,0.60,0.53) if capybara else Vector3(0.80,0.66,0.57)
		eye.position.z += 0.012
		var ear := face.get_node("Ear"+id) as Node3D
		ear.scale = Vector3(0.76,0.72,0.91) if capybara else Vector3(0.78,1.12,0.85)
		ear.position.x *= 0.91
		if not capybara:
			ear.rotation.z = side*-0.14
	if not capybara:
		var tail := model.get_node("Tail") as Node3D
		tail.scale = Vector3(1.08,1.13,1.06)

func trim_fur(mesh: Mesh, ratio: float) -> ArrayMesh:
	var arrays := mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	for start in range(0,vertices.size()-8,9):
		var root := (vertices[start]+vertices[start+1])*0.5
		for corner in range(9):
			vertices[start+corner] = root.lerp(vertices[start+corner],ratio)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	var result := ArrayMesh.new()
	result.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	return result

func detach(node: Node3D, label: String) -> void:
	detached[node] = targets.size()+3
	targets.append({"label":label, "position":xyz(node.global_position)})

func capture_colliders(node: Node) -> void:
	if node is CollisionShape3D and not node.disabled and node.get_parent() is StaticBody3D:
		var pose: Transform3D = node.global_transform
		var rotation := pose.basis.get_rotation_quaternion()
		var dimensions := Vector3.ZERO
		var kind := 0
		var collider_mesh := -1
		if node.shape is ConcavePolygonShape3D:
			kind = 3
			var source := node.shape as ConcavePolygonShape3D
			var triangles := SurfaceTool.new()
			triangles.begin(Mesh.PRIMITIVE_TRIANGLES)
			for point in source.get_faces():
				triangles.add_vertex(point)
			collider_mesh = mesh_id(triangles.commit(),false)
			dimensions = Vector3.ONE
		elif node.shape is BoxShape3D:
			dimensions = node.shape.size
		elif node.shape is SphereShape3D:
			kind = 1
			dimensions = Vector3.ONE*node.shape.radius*2.0
		elif node.shape is CapsuleShape3D or node.shape is CylinderShape3D:
			kind = 2
			dimensions = Vector3(node.shape.radius*2.0,node.shape.height,node.shape.radius*2.0)
		else:
			push_error("Unsupported static shape %s on %s" % [node.shape,node.get_path()])
		if dimensions != Vector3.ZERO:
			var size := dimensions*pose.basis.get_scale().abs()
			colliders.append({"kind":kind,"mesh":collider_mesh,"size":[size.x,size.y,size.z],"position":xyz(pose.origin),
				"rotation":[-rotation.x,-rotation.y,rotation.z,rotation.w]})
	for child in node.get_children():
		capture_colliders(child)

func capture(node: Node, group: int, joint := "") -> void:
	if detached.has(node) and group!=detached[node]:
		return
	if node is Node3D and not node.is_visible_in_tree():
		return
	if full_world and group in [1,2] and str(node.name) in JOINT_NAMES:
		joint = str(node.name)
		joints.append({"label":joint,"group":group,"position":xyz(node.global_position)})
	if full_world and node is Label3D:
		var orientation: Quaternion = node.global_transform.basis.get_rotation_quaternion()
		signs.append({"label":node.text,"position":xyz(node.global_position),"color":rgba(node.modulate),
			"rotation":[-orientation.x,-orientation.y,orientation.z,orientation.w],"size":node.pixel_size})
	if node is MeshInstance3D and node.mesh != null:
		if group!=0 or in_view(node.global_position):
			record(node.mesh,node.global_transform,node.material_override,group,str(node.name),Color.WHITE,joint)
	elif node is MultiMeshInstance3D and node.multimesh != null:
		var batch: MultiMesh = node.multimesh
		var stored_transforms: Array = node.get_meta("export_transforms",[])
		var stored_colors: PackedColorArray = node.get_meta("export_colors",PackedColorArray())
		for i in range(batch.instance_count):
			var instance: Transform3D = stored_transforms[i] if i<stored_transforms.size() else batch.get_instance_transform(i)
			var pose: Transform3D = node.global_transform*instance
			if in_view(pose.origin):
				var tint: Color = stored_colors[i] if i<stored_colors.size() else batch.get_instance_color(i)
				record(batch.mesh,pose,node.material_override,group,str(node.name),tint)
	for child in node.get_children():
		capture(child,group,joint)

func in_view(at: Vector3) -> bool:
	return full_world or (at-Vector3(0,0,3.5)).length()<19.0

func mesh_id(mesh: Mesh, reverse_winding := true) -> int:
	var key := mesh.get_instance_id()
	if not mesh_ids.has(key):
		mesh_ids[key] = meshes.size()
		var surfaces := []
		for i in range(mesh.get_surface_count()):
			surfaces.append(surface(mesh.surface_get_arrays(i),reverse_winding))
		meshes.append({"surfaces":surfaces})
	return mesh_ids[key]

func record(mesh: Mesh, pose: Transform3D, override: Material, group: int, label: String, tint := Color.WHITE, joint := "") -> void:
	var index := mesh_id(mesh)
	var slots: Array[int] = []
	for i in range(mesh.get_surface_count()):
		var look := override if override!=null else mesh.surface_get_material(i)
		slots.append(material(look,tint))
	var full_basis := pose.basis
	var scale := full_basis.get_scale()
	var rotation := full_basis.get_rotation_quaternion()
	objects.append({"label":label,"joint":joint,"group":group,"mesh":index,"position":xyz(pose.origin),
		"rotation":[-rotation.x,-rotation.y,rotation.z,rotation.w],"scale":[scale.x,scale.y,scale.z],"materials":slots})

func surface(arrays: Array, reverse_winding: bool) -> Dictionary:
	var offset := binary.get_position()
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL] if arrays[Mesh.ARRAY_NORMAL]!=null else PackedVector3Array()
	var uvs: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV] if arrays[Mesh.ARRAY_TEX_UV]!=null else PackedVector2Array()
	var colors: PackedColorArray = arrays[Mesh.ARRAY_COLOR] if arrays[Mesh.ARRAY_COLOR]!=null else PackedColorArray()
	var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX]!=null else PackedInt32Array()
	for i in range(vertices.size()):
		var p := vertices[i]
		var n := normals[i] if i<normals.size() else Vector3.UP
		var uv := uvs[i] if i<uvs.size() else Vector2.ZERO
		var c := colors[i] if i<colors.size() else Color.WHITE
		for word in [p.x,p.y,-p.z,n.x,n.y,-n.z,uv.x,1.0-uv.y,c.r,c.g,c.b,c.a]:
			binary.store_float(word)
	var count := indices.size() if not indices.is_empty() else vertices.size()
	var order := [0,2,1] if reverse_winding else [0,1,2]
	for i in range(0,count,3):
		for j in order:
			binary.store_32(indices[i+j] if not indices.is_empty() else i+j)
	return {"offset":offset,"vertices":vertices.size(),"indices":count}

func material(look: Material, tint: Color) -> int:
	var key := "%s-%s" % [look.get_instance_id() if look!=null else 0,tint.to_html()]
	if material_ids.has(key):
		return material_ids[key]
	var data := {"kind":0,"tint":rgba(tint),"roughness":0.86,"metal":0.0}
	if look is BaseMaterial3D:
		data.tint = rgba(look.albedo_color*tint)
		data.roughness = look.roughness
		data.metal = look.metallic
		data.main = texture(look.albedo_texture)
		if full_world and look.emission_enabled:
			data.emission = look.emission_energy_multiplier
	elif look is ShaderMaterial and look.shader!=null:
		match look.shader.resource_path.get_file():
			"water.gdshader":
				if full_world:
					data.merge({"kind":6,"tint":rgba(Color("#54a7b9")),"roughness":0.32},true)
			"terrain.gdshader":
				data.merge({"kind":1,"tint":rgba(parameter(look,"tint",Color.WHITE)),
					"main":texture(look.get_shader_parameter("ground_map")),"frequency":parameter(look,"frequency",0.55)},true)
			"fur.gdshader":
				data.merge({"kind":2,"tint":rgba(parameter(look,"fur_color",Color.WHITE)),
					"main":texture(look.get_shader_parameter("fibers")),"detail":texture(look.get_shader_parameter("facial_albedo")),
					"face":parameter(look,"face_species",-1),"frequency":parameter(look,"texture_scale",2.0),
					"cheek":rgba(parameter(look,"cheek_color",Color("#f0d2aa"))),"mask":rgba(parameter(look,"mask_color",Color("#362b31"))),
					"strands":parameter(look,"strand_volume",false),"tail":parameter(look,"striped_tail",false),
					"belly":parameter(look,"belly",false),"ear":parameter(look,"ear_tint",false)},true)
			"eye.gdshader":
				data.merge({"kind":3,"tint":rgba(parameter(look,"sclera",Color("#9f856e"))),
					"cheek":rgba(parameter(look,"iris",Color("#996237"))),"roughness":0.43 if full_world else 0.21,
					"frequency":parameter(look,"look",0.0)},true)
			"tailored.gdshader":
				data.merge({"kind":4,"main":texture(look.get_shader_parameter("weave")),"tint":rgba(parameter(look,"tint",Color.WHITE)),
					"frequency":parameter(look,"repetitions",2.0),"roughness":parameter(look,"roughness",0.85)},true)
			"foliage.gdshader":
				var grass: bool = parameter(look,"is_grass",false)
				var type := (7 if full_world else 0) if grass else 5
				var shade := Color("#63854c") if grass else Color(tint.r,tint.g,tint.b,1)
				if full_world:
					shade = foliage_tint(tint,grass)
				data.merge({"kind":type,"tint":rgba(shade),"roughness":0.92,
					"main":"" if grass else texture(look.get_shader_parameter("foliage_map"))},true)
	var signature := JSON.stringify(data)
	if not material_values.has(signature):
		material_values[signature] = materials.size()
		materials.append(data)
	material_ids[key] = material_values[signature]
	return material_ids[key]

func foliage_tint(source: Color, grass: bool) -> Color:
	if grass:
		var tone := snappedf(clampf(source.g/0.41,0.8,1.0),0.07)
		return Color(0.35*tone,0.41*tone,0.17*tone,0.0)
	var tone := snappedf(clampf(source.r,0.75,1.0),0.07)
	if source.a > 0.5:
		return Color(tone,0.58*tone,0.72*tone,0.93)
	return Color(0.92*tone,tone,0.78*tone,0.0)

func parameter(look: ShaderMaterial, name: String, fallback: Variant) -> Variant:
	var value: Variant = look.get_shader_parameter(name)
	return fallback if value==null else value

func texture(source: Texture2D) -> String:
	if source==null or source.resource_path.is_empty():
		return ""
	if texture_paths.has(source.resource_path):
		return texture_paths[source.resource_path]
	var image := source.get_image()
	if image==null or image.is_empty():
		return ""
	if image.is_compressed() and image.decompress()!=OK:
		return ""
	var name := source.resource_path.get_file().get_basename()+".png"
	image.save_png(output.path_join("Textures").path_join(name))
	texture_paths[source.resource_path] = name
	return name

func xyz(v: Vector3) -> Array:
	return [v.x,v.y,-v.z]

func rgba(c: Color) -> Array:
	return [c.r,c.g,c.b,c.a]
