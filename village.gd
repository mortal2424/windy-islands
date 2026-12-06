extends RefCounted

const TERRAIN := preload("res://terrain.gdshader")
const STONE := Color("#b89a86")
const CREAM := Color("#f2d8ab")
const WOOD := Color("#81513d")
const GOLD := Color("#ffce65")
const TEAL := Color("#3f9b9b")
const FLOWERS := [Color("#c687bc"), Color("#ab88dc"), Color("#f0bc67"), Color("#f5dcd7")]

var level: Node3D
var rng := RandomNumberGenerator.new()
var grass: ShaderMaterial
var stone: ShaderMaterial
var paving: ShaderMaterial
var tiles: ShaderMaterial

func _init(game: Node3D) -> void:
	level = game
	rng.seed = 8219
	grass = surface("grass", Color("#849866"), 0.32)
	stone = surface("cliff", Color("#f1e2d6"), 0.33)
	paving = surface("paving", Color("#c3b29a"), 0.56)
	tiles = surface("tiles", Color("#be9d93"), 0.64)

func surface(texture_name: String, tint: Color, scale: float) -> ShaderMaterial:
	var value := ShaderMaterial.new()
	value.shader = TERRAIN
	value.set_shader_parameter("ground_map", load("res://art/%s.jpg" % texture_name))
	value.set_shader_parameter("tint", tint)
	value.set_shader_parameter("frequency", scale)
	return value

func land(center: Vector3, width: float, depth: float, seed_index: int) -> void:
	var points := PackedVector2Array()
	var sides := 22
	for index in range(sides):
		var angle := TAU * float(index) / sides
		var ripple := 1.0 + 0.06 * sin(angle * 4 + seed_index) + 0.04 * cos(angle * 7 + seed_index)
		points.append(Vector2(cos(angle) * width, sin(angle) * depth) * ripple)
	var surface_mesh := SurfaceTool.new()
	surface_mesh.begin(Mesh.PRIMITIVE_TRIANGLES)
	var edges := SurfaceTool.new()
	edges.begin(Mesh.PRIMITIVE_TRIANGLES)
	for index in range(sides):
		var next := (index + 1) % sides
		var a := Vector3(points[index].x, 0, points[index].y)
		var b := Vector3(points[next].x, 0, points[next].y)
		triangle(surface_mesh, Vector3.ZERO, a, b, Vector3.UP)
		var lower_a := a * 0.83 + Vector3.DOWN * (3.5 + 0.65*sin(index*1.7))
		var lower_b := b * 0.83 + Vector3.DOWN * (3.5 + 0.65*sin(next*1.7))
		var tip_a := a * 0.29 + Vector3.DOWN * (8.3 + sin(index*1.3))
		var tip_b := b * 0.29 + Vector3.DOWN * (8.3 + sin(next*1.3))
		var normal := (a+b).normalized()
		triangle(edges,a,lower_a,b,normal)
		triangle(edges,b,lower_a,lower_b,normal)
		triangle(edges,lower_a,tip_a,lower_b,normal)
		triangle(edges,lower_b,tip_a,tip_b,normal)
	var floor_mesh: MeshInstance3D = level.mesh(level, surface_mesh.commit(), center, Color.WHITE)
	floor_mesh.material_override = grass
	floor_mesh.create_trimesh_collision()
	var underside: MeshInstance3D = level.mesh(level, edges.commit(), center, Color.WHITE)
	underside.material_override = stone
	# Let the cliff silhouette read from the ground and the air.
	underside.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_DOUBLE_SIDED

func triangle(tool: SurfaceTool, a: Vector3, b: Vector3, c: Vector3, normal: Vector3) -> void:
	for point in [a,b,c]:
		tool.set_normal(normal)
		tool.add_vertex(point)

func path(start: Vector3, end: Vector3, width: float) -> void:
	var walkway: MeshInstance3D = level.block(level, (start+end)*0.5+Vector3.UP*0.025, Vector3(width,0.035,start.distance_to(end)+0.3), CREAM)
	walkway.rotation.y = atan2(end.x-start.x,end.z-start.z)
	walkway.material_override = paving

func home(at: Vector3, wall: Color, turn := 0.0, height := 2.5) -> void:
	var house := Node3D.new()
	level.add_child(house)
	house.position = at
	house.rotation.y = turn
	level.block(house,Vector3(0,height/2,0),Vector3(3.1,height,2.8),wall,true)
	for side in [-1,1]:
		var roof: MeshInstance3D = level.block(house,Vector3(side*0.79,height+0.44,0),Vector3(1.85,0.18,3.34),Color.WHITE,true)
		roof.rotation.z = -side*0.52
		roof.material_override = tiles
		level.block(house,Vector3(side*1.49,0.35,1.44),Vector3(0.13,0.7,0.19),WOOD)
		level.block(house,Vector3(side*0.96,1.59,1.42),Vector3(0.55,0.67,0.11),WOOD)
		level.block(house,Vector3(side*0.96,1.6,1.492),Vector3(0.38,0.51,0.06),Color("#74acb4"))
		level.block(house,Vector3(side*0.96,1.6,1.531),Vector3(0.055,0.5,0.035),CREAM)
		level.block(house,Vector3(side*0.96,1.24,1.57),Vector3(0.72,0.18,0.3),Color("#986c49"))
		for index in range(4):
			level.oval(house,Vector3(side*0.96+index*0.15-0.22,1.38,1.64),Vector3(0.19,0.22,0.18),FLOWERS[index])
	level.block(house,Vector3(0,0.58,1.43),Vector3(0.67,1.17,0.13),TEAL)
	level.oval(house,Vector3(0.22,0.58,1.53),Vector3.ONE*0.13,GOLD)
	level.block(house,Vector3(0,0.07,1.62),Vector3(1.08,0.14,0.39),STONE,true)
	level.block(house,Vector3(0.92,height+0.66,-0.76),Vector3(0.41,0.94,0.52),Color("#a06c5e"))
	level.block(house,Vector3(0.92,height+1.13,-0.76),Vector3(0.51,0.14,0.61),STONE)
	# The rear roof silhouette is filled with plaster.
	var gable := SurfaceTool.new()
	gable.begin(Mesh.PRIMITIVE_TRIANGLES)
	triangle(gable,Vector3(-1.57,height,1.4),Vector3(0,height+0.89,1.4),Vector3(1.57,height,1.4),Vector3.BACK)
	triangle(gable,Vector3(1.57,height,-1.4),Vector3(0,height+0.89,-1.4),Vector3(-1.57,height,-1.4),Vector3.FORWARD)
	level.block(house,Vector3(0,height+0.57,0),Vector3(0.76,0.64,2.78),wall)
	for side in [-1,1]:
		level.block(house,Vector3(side*1.51,0.19,0),Vector3(0.21,0.38,2.82),STONE).material_override = stone
		for height_index in range(5):
			level.block(house,Vector3(side*1.47,0.67+height_index*0.33,1.43),Vector3(0.23 if height_index%2 == 0 else 0.34,0.17,0.11),wall.darkened(0.13))
	level.mesh(house,gable.commit(),Vector3.ZERO,wall)

func tree(at: Vector3, pink := false) -> void:
	var trunk: MeshInstance3D = level.cylinder(level,at+Vector3.UP*1.04,0.14,0.32,2.1,WOOD,8)
	trunk.rotation.z = 0.16
	for index in range(6):
		var offset := Vector3(rng.randf_range(-0.77,0.77),rng.randf_range(1.95,2.91),rng.randf_range(-0.74,0.74))
		var color := Color("#5c945f") if not pink else Color("#cc889e")
		color = color.lightened(rng.randf_range(0.0,0.19))
		level.oval(level,at+offset,Vector3(1.61,1.04,1.5),color)

func blooms(at: Vector3, palette: int) -> void:
	for index in range(5):
		var pos := at+Vector3(rng.randf_range(-0.47,0.47),rng.randf_range(0.2,0.43),rng.randf_range(-0.47,0.47))
		var stalk: MeshInstance3D = level.cylinder(level,pos*Vector3(1,0.5,1),0.022,0.027,pos.y,Color("#658c4b"),5)
		stalk.rotation.z = rng.randf_range(-0.14,0.14)
		level.oval(level,pos,Vector3(0.17,0.10,0.17),FLOWERS[palette])
		level.oval(level,pos+Vector3.UP*0.03,Vector3.ONE*0.075,GOLD)

func bridge() -> void:
	# One level walking surface avoids catching the capsule on each plank edge.
	var floor_body := StaticBody3D.new()
	var collision := CollisionShape3D.new()
	var deck := BoxShape3D.new()
	deck.size = Vector3(2.98,0.24,7.35)
	collision.shape = deck
	level.add_child(floor_body)
	floor_body.position = Vector3(0,-0.12,-17.82)
	floor_body.add_child(collision)
	for index in range(11):
		var z := -14.6-index*0.6
		var floor_y := -0.09 + 0.09*cos(index*TAU/10.0)
		level.block(level,Vector3(0,floor_y,z),Vector3(3.05,0.24,0.62),WOOD.lightened(0.09*(index%3)))
		for side in [-1,1]:
			if index%2 == 0:
				level.block(level,Vector3(side*1.49,floor_y+0.44,z),Vector3(0.12,0.9,0.12),WOOD)
			level.block(level,Vector3(side*1.5,floor_y+0.69,z),Vector3(0.075,0.07,0.65),Color("#e2ae79"))
			level.block(level,Vector3(side*1.51,floor_y+0.51,z),Vector3(0.05,0.053,0.65),WOOD)

func windmill(at: Vector3) -> Node3D:
	var tower: MeshInstance3D = level.cylinder(level,at+Vector3.UP*2,1.08,1.45,4,CREAM,15)
	tower.create_trimesh_collision()
	var roof: MeshInstance3D = level.cylinder(level,at+Vector3.UP*4.45,0.13,1.36,1.23,Color.WHITE,15)
	roof.material_override = tiles
	level.block(level,at+Vector3(0,0.72,1.32),Vector3(0.68,1.44,0.1),TEAL)
	var sails := Node3D.new()
	level.add_child(sails)
	sails.position = at+Vector3(0,3.7,1.48)
	for index in range(4):
		var arm := Node3D.new()
		sails.add_child(arm)
		arm.rotation.z = index*PI/2+0.28
		level.block(arm,Vector3(0,1.05,0),Vector3(0.1,2.26,0.11),WOOD)
		level.block(arm,Vector3(0.29,1.44,0),Vector3(0.58,1.64,0.07),Color("#f3d8a8"))
	level.oval(sails,Vector3.ZERO,Vector3.ONE*0.39,WOOD)
	return sails

func signpost(at: Vector3, words: String) -> void:
	level.cylinder(level,at+Vector3.UP*0.91,0.10,0.12,1.81,WOOD,7)
	level.block(level,at+Vector3.UP*1.55,Vector3(2.28,0.48,0.13),WOOD)
	var title := Label3D.new()
	title.text = words
	title.pixel_size = 0.011
	title.font_size = 22
	title.outline_size = 4
	title.modulate = Color("#f4deac")
	level.add_child(title)
	title.position = at+Vector3(0,1.55,0.081)

func square_details() -> void:
	var well_at := Vector3(2.9,0,2)
	var well: MeshInstance3D = level.cylinder(level,well_at+Vector3.UP*0.38,0.78,0.88,0.77,STONE,12)
	well.material_override = stone
	well.create_trimesh_collision()
	level.cylinder(level,well_at+Vector3.UP*0.77,0.74,0.74,0.12,TEAL,12)
	for side in [-1,1]:
		level.block(level,well_at+Vector3(side*0.77,1.4,0),Vector3(0.12,1.42,0.12),WOOD)
		var roof: MeshInstance3D = level.block(level,well_at+Vector3(side*0.42,2.06,0),Vector3(1,0.13,1.68),Color.WHITE)
		roof.rotation.z = -side*0.39
		roof.material_override = tiles
	for corner in [Vector3(-4,0,6),Vector3(4,0,6),Vector3(-4,0,0),Vector3(4,0,0)]:
		level.cylinder(level,corner+Vector3.UP*1.57,0.055,0.09,3.14,WOOD,8)
	for z in [0,6]:
		for index in range(9):
			var x := index-4.0
			var y := 3.12-0.43*(1-pow(x/4.0,2))
			var tone: Color = FLOWERS[index%FLOWERS.size()]
			var flag: MeshInstance3D = level.block(level,Vector3(x,y-0.085,z),Vector3(0.29,0.29,0.026),tone)
			flag.rotation.z = sin(index)*0.18
			if index < 8:
				var rope: MeshInstance3D = level.block(level,Vector3(x+0.5,y+0.04,z),Vector3(1.025,0.025,0.026),WOOD)
				rope.rotation.z = x*0.05
	for at in [Vector3(-5.7,0,5.6),Vector3(8.4,0,4.7),Vector3(-10.5,0,4.4),Vector3(9.8,0,-4.8)]:
		for index in range(3):
			var pot: Vector3 = at+Vector3(index*0.31,0.18,0)
			level.cylinder(level,pot,0.17,0.12,0.36,Color("#ad684e"),9)
			level.oval(level,pot+Vector3.UP*0.25,Vector3(0.43,0.41,0.39),Color("#688b58"))
			level.oval(level,pot+Vector3(0.07,0.40,0.02),Vector3.ONE*0.12,FLOWERS[index])

func plant_scene() -> Node3D:
	land(Vector3.ZERO,19,16,3)
	land(Vector3(0,0,-29),9,9,7)
	land(Vector3(19,-0.1,-11.4),6.5,5.4,13)
	land(Vector3(-30,-3,-30),5,4.3,7)
	land(Vector3(31,-1,-38),8,5.6,17)
	bridge()
	path(Vector3(0,0,13),Vector3(0,0,3),3)
	path(Vector3(0,0,3),Vector3(0,0,-14.6),3)
	path(Vector3(-13,0,3),Vector3(-4,0,3),2.2)
	path(Vector3(-4,0,3),Vector3(11,0,3),2.2)
	path(Vector3(11,0,3),Vector3(12,0,-8),2.1)
	path(Vector3(0,0,-6),Vector3(-11,0,-7),2)
	path(Vector3(0,0,-20.4),Vector3(0,0,-30),2.9)
	var plaza: MeshInstance3D = level.cylinder(level,Vector3(0,0.027,3),4.2,4.2,0.05,Color.WHITE,24)
	plaza.material_override = paving
	for data in [[Vector3(-5,0,-2),CREAM,0.15,2.55],[Vector3(5,0,-3),Color("#f2ccb0"),-0.18,2.7],
			[Vector3(-6,0,-8),Color("#ecd7ae"),0.25,3.0],[Vector3(5,0,-9.5),Color("#e7c6ac"),-0.25,2.35],
			[Vector3(-8,0,7),Color("#e3b991"),0.2,2.6],[Vector3(7,0,8),CREAM,-0.34,2.35],
			[Vector3(-12,0,-2),Color("#f0dba9"),0.37,2.2]]:
		home(data[0],data[1],data[2],data[3])
	for point in [Vector3(-13,0,6),Vector3(-15,0,1),Vector3(-12,0,-7),Vector3(-10,0,-10),Vector3(-6,0,11),Vector3(12,0,7),Vector3(15,0,2),Vector3(8,0,-11),Vector3(4,0,-27),Vector3(-4,0,-25),Vector3(22,-0.1,-10),Vector3(-29,-3,-29),Vector3(31,-1,-37)]:
		tree(point,point.x < -9 and point.x > -18)
	for index in range(38):
		var at := Vector3(rng.randf_range(-16,16),0,rng.randf_range(-13,13))
		if Vector2(at.x/18,at.z/14).length() < 0.98 and absf(at.x)>2 and absf(at.z-3)>1.25:
			blooms(at,index%FLOWERS.size())
	for index in range(9):
		var at := Vector3(-13.8+float(index%3)*1.47,float(index/3)*0.22,-4.4-float(index/3)*0.75)
		var terrace: MeshInstance3D = level.block(level,at,Vector3(1.42,0.5,1.45),STONE,true)
		terrace.material_override = stone
	for side in [-1,1]:
		for z in [8,3,-7,-13,-21,-24]:
			var lamp := Vector3(side*2.12,0,z)
			level.cylinder(level,lamp+Vector3.UP*0.72,0.052,0.08,1.44,WOOD,8)
			level.mesh(level,BoxMesh.new(),lamp+Vector3.UP*1.5,GOLD,true).scale = Vector3(0.12,0.16,0.12)
			level.cylinder(level,lamp+Vector3.UP*1.72,0.02,0.22,0.17,TEAL,6)
	square_details()
	signpost(Vector3(-2.3,0,7.3),"Площадь")
	signpost(Vector3(-9.2,0,1.4),"Вишнёвый сад")
	signpost(Vector3(10.8,0,1.1),"Мельница")
	signpost(Vector3(2.1,0,-12.7),"Маяк")
	return windmill(Vector3(12.7,0,-6.1))
