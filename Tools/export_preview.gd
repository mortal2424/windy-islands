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

func _initialize() -> void:
	export_preview.call_deferred()

func export_preview() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size()!=1:
		push_error("Pass the Unity PreviewData folder after --.")
		quit(1)
		return
	output = args[0]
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
	for token in game.feathers+game.bells+game.wind_rings+[game.compass]:
		token.hide()
	game.dress(0,0)
	game.show_companion(1)
	game.dress_model(game.companion_clothing,1,1)
	game.hero.position = Vector3(-0.78,0,8.3)
	game.companion.position = Vector3(0.84,0,8.3)
	game.raccoon.rotation.y = -0.075
	game.companion.rotation.y = 0.115
	var assets: Array[Node] = game.get_children()
	for node in assets:
		if node != game.hero and node != game.companion:
			capture(node,0)
	capture(game.raccoon,1)
	capture(game.companion,2)
	var sky := texture(load("res://art/cloud-panorama.jpg"))
	var scene := {
		"format":1,"source":"Godot Android build 0.10.0","objects":objects,"meshes":meshes,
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

func capture(node: Node, group: int) -> void:
	if node is Node3D and not node.is_visible_in_tree():
		return
	if node is MeshInstance3D and node.mesh != null:
		if group!=0 or in_view(node.global_position):
			record(node.mesh,node.global_transform,node.material_override,group,str(node.name))
	elif node is MultiMeshInstance3D and node.multimesh != null:
		var batch: MultiMesh = node.multimesh
		for i in range(batch.instance_count):
			var pose: Transform3D = node.global_transform*batch.get_instance_transform(i)
			if in_view(pose.origin):
				var tint := batch.get_instance_color(i)
				record(batch.mesh,pose,node.material_override,group,str(node.name),tint)
	for child in node.get_children():
		capture(child,group)

func in_view(at: Vector3) -> bool:
	return (at-Vector3(0,0,3.5)).length()<19.0

func record(mesh: Mesh, pose: Transform3D, override: Material, group: int, label: String, tint := Color.WHITE) -> void:
	var key := mesh.get_instance_id()
	if not mesh_ids.has(key):
		mesh_ids[key] = meshes.size()
		var surfaces := []
		for i in range(mesh.get_surface_count()):
			surfaces.append(surface(mesh.surface_get_arrays(i)))
		meshes.append({"surfaces":surfaces})
	var slots: Array[int] = []
	for i in range(mesh.get_surface_count()):
		var look := override if override!=null else mesh.surface_get_material(i)
		slots.append(material(look,tint))
	var full_basis := pose.basis
	var scale := full_basis.get_scale()
	var rotation := full_basis.get_rotation_quaternion()
	objects.append({"label":label,"group":group,"mesh":mesh_ids[key],"position":xyz(pose.origin),
		"rotation":[-rotation.x,-rotation.y,rotation.z,rotation.w],"scale":[scale.x,scale.y,scale.z],"materials":slots})

func surface(arrays: Array) -> Dictionary:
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
	for i in range(0,count,3):
		for j in [0,2,1]:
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
	elif look is ShaderMaterial and look.shader!=null:
		match look.shader.resource_path.get_file():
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
					"cheek":rgba(parameter(look,"iris",Color("#996237"))),"roughness":0.21,
					"frequency":parameter(look,"look",0.0)},true)
			"tailored.gdshader":
				data.merge({"kind":4,"main":texture(look.get_shader_parameter("weave")),"tint":rgba(parameter(look,"tint",Color.WHITE)),
					"frequency":parameter(look,"repetitions",2.0),"roughness":parameter(look,"roughness",0.85)},true)
			"foliage.gdshader":
				var grass: bool = parameter(look,"is_grass",false)
				data.merge({"kind":0 if grass else 5,"tint":rgba(Color("#63854c") if grass else Color(tint.r,tint.g,tint.b,1)),
					"main":"" if grass else texture(look.get_shader_parameter("foliage_map"))},true)
	var signature := JSON.stringify(data)
	if not material_values.has(signature):
		material_values[signature] = materials.size()
		materials.append(data)
	material_ids[key] = material_values[signature]
	return material_ids[key]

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
