extends RefCounted

const VEGETATION := preload("res://vegetation.gd")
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
var crown_tiles: ShaderMaterial
var roof_profiles: ArrayMesh
var limestone: ShaderMaterial
var timber: ShaderMaterial
var bark: ShaderMaterial
var plaster: Dictionary = {}
var vegetation: RefCounted

func _init(game: Node3D) -> void:
	level = game
	rng.seed = 8219
	grass = surface("grass", Color("#92a178"), 0.39)
	weather(grass,"moss",0.37)
	stone = surface("strata", Color("#dfd4c4"), 0.41)
	stone.set_shader_parameter("saturation",0.76)
	stone.set_shader_parameter("cliff_layers",true)
	weather(stone,"moss",0.39)
	limestone = surface("limestone",Color("#e6d9c1"),0.86)
	weather(limestone,"moss",0.16)
	paving = surface("paving", Color("#cbcbc1"), 0.87)
	paving.set_shader_parameter("saturation",0.48)
	weather(paving,"limestone",0.35)
	tiles = surface("tiles", Color("#bc9a8b"), 0.69)
	tiles.set_shader_parameter("saturation",0.78)
	crown_tiles = surface("clay",Color("#ba9a89"),0.96)
	weather(crown_tiles,"limestone",0.13)
	roof_profiles = bake_roof_profiles()
	timber = surface("oak",Color("#ad8e75"),0.67)
	bark = surface("oak",Color("#705e45"),1.25)
	vegetation = VEGETATION.new(game)

func surface(texture_name: String, tint: Color, scale: float) -> ShaderMaterial:
	var value := ShaderMaterial.new()
	value.shader = TERRAIN
	value.set_shader_parameter("ground_map", load("res://art/%s.jpg" % texture_name))
	value.set_shader_parameter("tint", tint)
	value.set_shader_parameter("frequency", scale)
	return value

func weather(base: ShaderMaterial, texture_name: String, strength: float) -> void:
	base.set_shader_parameter("weather_map",load("res://art/%s.jpg" % texture_name))
	base.set_shader_parameter("weathering",strength)

func bake_roof_profiles() -> ArrayMesh:
	var builder := SurfaceTool.new()
	builder.begin(Mesh.PRIMITIVE_TRIANGLES)
	for row in range(14):
		var z := -1.54+row*0.235
		for slab in range(5):
			var left := -0.90+slab*0.36
			var right := left+0.37
			for wedge in range(5):
				var a := -PI*0.46+wedge*PI*0.185
				var b := a+PI*0.185
				for mark in [Vector2(left,a),Vector2(right,a),Vector2(left,b),Vector2(right,a),Vector2(right,b),Vector2(left,b)]:
					var value: Vector2 = mark
					builder.set_normal(Vector3(0,cos(value.y),sin(value.y)))
					var offset := 0.015 if slab%2==0 else 0.0
					builder.add_vertex(Vector3(value.x,0.091+cos(value.y)*0.073+offset,z+sin(value.y)*0.105))
	return builder.commit()

func wall_finish(tint: Color) -> ShaderMaterial:
	if not plaster.has(tint):
		plaster[tint] = surface("plaster",tint,0.51)
	return plaster[tint]

func land(center: Vector3, width: float, depth: float, seed_index: int) -> void:
	var points := PackedVector2Array()
	var sides := 32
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
		var crown_a := a*0.985 + Vector3.DOWN * (0.58+0.19*sin(index*1.29+seed_index))
		var crown_b := b*0.985 + Vector3.DOWN * (0.58+0.19*sin(next*1.29+seed_index))
		var shelf_a := a*(0.92+0.052*sin(index*2.0)) + Vector3.DOWN * (1.52+0.48*sin(index*2.2))
		var shelf_b := b*(0.92+0.052*sin(next*2.0)) + Vector3.DOWN * (1.52+0.48*sin(next*2.2))
		var lower_a := a*(0.70+0.10*sin(index*1.45)) + Vector3.DOWN * (4.35+0.82*sin(index*1.7))
		var lower_b := b*(0.70+0.10*sin(next*1.45)) + Vector3.DOWN * (4.35+0.82*sin(next*1.7))
		var tip_a := a*(0.23+0.08*sin(index*1.9)) + Vector3.DOWN * (9.0 + 1.42*sin(index*1.3))
		var tip_b := b*(0.23+0.08*sin(next*1.9)) + Vector3.DOWN * (9.0 + 1.42*sin(next*1.3))
		var outline := (a+b).normalized()
		cliff_face(edges,a,crown_a,b,outline)
		cliff_face(edges,b,crown_a,crown_b,outline)
		cliff_face(edges,crown_a,shelf_a,crown_b,outline)
		cliff_face(edges,crown_b,shelf_a,shelf_b,outline)
		cliff_face(edges,shelf_a,lower_a,shelf_b,outline)
		cliff_face(edges,shelf_b,lower_a,lower_b,outline)
		cliff_face(edges,lower_a,tip_a,lower_b,outline)
		cliff_face(edges,lower_b,tip_a,tip_b,outline)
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

func cliff_face(tool: SurfaceTool, a: Vector3, b: Vector3, c: Vector3, outward: Vector3) -> void:
	var normal := (c-a).cross(b-a).normalized()
	if normal.dot(outward) < 0.0:
		triangle(tool,a,c,b,-normal)
	else:
		triangle(tool,a,b,c,normal)

func path(start: Vector3, end: Vector3, width: float) -> void:
	var walkway: MeshInstance3D = level.block(level, (start+end)*0.5+Vector3.UP*0.025, Vector3(width,0.035,start.distance_to(end)+0.3), CREAM)
	walkway.rotation.y = atan2(end.x-start.x,end.z-start.z)
	walkway.material_override = paving

func home(at: Vector3, wall: Color, turn := 0.0, height := 2.5) -> void:
	var house := Node3D.new()
	level.add_child(house)
	house.position = at
	house.rotation.y = turn
	var finish := wall_finish(wall)
	level.block(house,Vector3(0,height/2,0),Vector3(3.1,height,2.8),wall,true).material_override = finish
	for side in [-1,1]:
		var roof: MeshInstance3D = level.block(house,Vector3(side*0.79,height+0.44,0),Vector3(1.85,0.18,3.34),Color.WHITE,true)
		roof.rotation.z = -side*0.52
		roof.material_override = crown_tiles
		var ridges: MeshInstance3D = level.mesh(roof,roof_profiles,Vector3.ZERO,Color.WHITE)
		ridges.material_override = crown_tiles
		for index in range(8):
			var eave: MeshInstance3D = level.cylinder(house,Vector3(side*1.60,height+0.018,-1.41+index*0.39),0.093,0.112,0.32,Color("#ad6346"),9)
			eave.rotation.z = side*PI/2.0
			eave.material_override = tiles
		level.block(house,Vector3(side*1.49,0.35,1.44),Vector3(0.13,0.7,0.19),WOOD)
		level.block(house,Vector3(side*0.96,1.59,1.42),Vector3(0.55,0.67,0.11),WOOD)
		level.block(house,Vector3(side*0.96,1.6,1.492),Vector3(0.38,0.51,0.06),Color("#74acb4"))
		level.block(house,Vector3(side*0.96,1.6,1.531),Vector3(0.055,0.5,0.035),CREAM)
		level.block(house,Vector3(side*0.96,1.24,1.57),Vector3(0.72,0.18,0.3),Color("#986c49"))
		for index in range(4):
			level.oval(house,Vector3(side*0.96+index*0.15-0.22,1.38,1.64),Vector3(0.19,0.22,0.18),FLOWERS[index])
	var beam: MeshInstance3D = level.block(house,Vector3(0,height*0.32,1.431),Vector3(3.14,0.102,0.16),WOOD)
	beam.material_override = timber
	for side in [-1,1]:
		var shutter: MeshInstance3D = level.block(house,Vector3(side*1.285,1.60,1.51),Vector3(0.20,0.68,0.105),TEAL.lightened(0.08))
		shutter.rotation.y = side*0.34
		for strip in range(4):
			level.block(house,Vector3(side*1.285,1.39+strip*0.12,1.567),Vector3(0.17,0.029,0.028),TEAL.darkened(0.13))
	level.block(house,Vector3(0,0.58,1.43),Vector3(0.67,1.17,0.13),TEAL)
	level.oval(house,Vector3(0.22,0.58,1.53),Vector3.ONE*0.13,GOLD)
	level.block(house,Vector3(0,0.07,1.62),Vector3(1.08,0.14,0.39),STONE,true).material_override = limestone
	# Low limestone courses soften the joins between walls and grassy ground.
	for side in [-1,1]:
		for index in range(7):
			var footing: MeshInstance3D = level.block(house,Vector3(side*1.57,0.09,-1.24+index*0.41),Vector3(0.19,0.19,0.38),STONE)
			footing.rotation.y = sin(index*1.82)*0.06
			footing.material_override = limestone
	level.block(house,Vector3(0.92,height+0.66,-0.76),Vector3(0.41,0.94,0.52),Color("#a06c5e"))
	level.block(house,Vector3(0.92,height+1.13,-0.76),Vector3(0.51,0.14,0.61),STONE)
	# The rear roof silhouette is filled with plaster.
	var gable := SurfaceTool.new()
	gable.begin(Mesh.PRIMITIVE_TRIANGLES)
	triangle(gable,Vector3(-1.57,height,1.4),Vector3(0,height+0.89,1.4),Vector3(1.57,height,1.4),Vector3.BACK)
	triangle(gable,Vector3(1.57,height,-1.4),Vector3(0,height+0.89,-1.4),Vector3(-1.57,height,-1.4),Vector3.FORWARD)
	level.block(house,Vector3(0,height+0.57,0),Vector3(0.76,0.64,2.78),wall).material_override = finish
	for side in [-1,1]:
		level.block(house,Vector3(side*1.51,0.19,0),Vector3(0.21,0.38,2.82),STONE).material_override = stone
		for height_index in range(5):
			level.block(house,Vector3(side*1.47,0.67+height_index*0.33,1.43),Vector3(0.23 if height_index%2 == 0 else 0.34,0.17,0.11),wall.darkened(0.13))
	level.mesh(house,gable.commit(),Vector3.ZERO,wall).material_override = finish

func tree(at: Vector3, pink := false) -> void:
	vegetation.tree(at,pink,bark)

func blooms(at: Vector3, palette: int) -> void:
	vegetation.grass(at,0.77,7)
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
		level.block(level,Vector3(0,floor_y,z),Vector3(3.05,0.24,0.62),WOOD).material_override = timber
		for side in [-1,1]:
			if index%2 == 0:
				level.block(level,Vector3(side*1.49,floor_y+0.44,z),Vector3(0.12,0.9,0.12),WOOD)
			level.block(level,Vector3(side*1.5,floor_y+0.69,z),Vector3(0.075,0.07,0.65),Color("#e2ae79"))
			level.block(level,Vector3(side*1.51,floor_y+0.51,z),Vector3(0.05,0.053,0.65),WOOD)

func windmill(at: Vector3) -> Node3D:
	var tower: MeshInstance3D = level.cylinder(level,at+Vector3.UP*2,1.08,1.45,4,CREAM,15)
	tower.material_override = wall_finish(CREAM)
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
	expand_districts()
	for i in range(23):
		var z := -13.0+float(i)*1.12
		for x in [-2.10,2.10]:
			if absf(z-3.0)>4.4:
				vegetation.grass(Vector3(x+sin(i)*0.36,0,z),0.56,5)
	for origin in [Vector3(-34,0,3),Vector3(35,0,3),Vector3(0,0,33)]:
		for i in range(32):
			var at := Vector3(rng.randf_range(-9.0,9.0),0,rng.randf_range(-7.0,7.0))
			if absf(at.z)>2.1 and absf(at.x)>1.7 and Vector2(at.x/10.0,at.z/8.0).length()<0.99:
				vegetation.grass(origin+at,0.63,6)
	vegetation.finish()
	signpost(Vector3(-2.3,0,7.3),"Площадь")
	signpost(Vector3(-9.2,0,1.4),"Вишнёвый сад")
	signpost(Vector3(10.8,0,1.1),"Мельница")
	signpost(Vector3(2.1,0,-12.7),"Маяк")
	return windmill(Vector3(12.7,0,-6.1))

func route_bridge(start: Vector3, end: Vector3) -> void:
	var span := start.distance_to(end)
	var direction := (end-start).normalized()
	var side := direction.cross(Vector3.UP)
	var deck_shape := BoxShape3D.new()
	deck_shape.size = Vector3(3.1,0.24,span)
	var deck_collision := CollisionShape3D.new()
	deck_collision.shape = deck_shape
	var deck := StaticBody3D.new()
	level.add_child(deck)
	deck.position = (start+end)/2.0-Vector3.UP*0.12
	deck.rotation.y = atan2(direction.x,direction.z)
	deck.add_child(deck_collision)
	var count := ceili(span/0.62)
	for index in range(count):
		var at := start.lerp(end,(index+0.5)/count)
		var timber: MeshInstance3D = level.block(level,at-Vector3.UP*0.11,Vector3(3.2,0.22,span/count-0.027),WOOD.lightened(0.08+0.035*(index%4)))
		timber.rotation.y = deck.rotation.y
		timber.material_override = self.timber
		for bank in [-1,1]:
			var post: Vector3 = at+side*(bank*1.49)
			if index%2 == 0:
				level.cylinder(level,post+Vector3.UP*0.43,0.06,0.074,0.86,WOOD,8)
			var rail: MeshInstance3D = level.block(level,post+Vector3.UP*0.68,Vector3(0.08,0.07,span/count+0.018),Color("#d8ac79"))
			rail.rotation.y = deck.rotation.y

func market_stall(at: Vector3, shade: Color, turn: float) -> void:
	var booth := Node3D.new()
	level.add_child(booth)
	booth.position = at
	booth.rotation.y = turn
	level.block(booth,Vector3(0,0.41,0),Vector3(1.78,0.82,0.87),WOOD,true)
	level.block(booth,Vector3(0,0.88,0),Vector3(1.97,0.12,1.01),Color("#bb895b"))
	for side in [-1,1]:
		for z in [-0.48,0.48]:
			level.block(booth,Vector3(side*0.83,1.07,z),Vector3(0.09,2.05,0.09),WOOD)
	for index in range(8):
		var strip: MeshInstance3D = level.block(booth,Vector3(index*0.26-0.91,2.06,0.0),Vector3(0.26,0.075,1.34),shade if index%2 == 0 else CREAM)
		strip.rotation.x = 0.13
	for index in range(6):
		var fruit_tint := Color("#e79e57") if index%2 == 0 else Color("#a5b763")
		level.oval(booth,Vector3(index*0.24-0.62,0.99,0.08 if index%2 == 0 else -0.14),Vector3.ONE*0.19,fruit_tint)

func lantern(at: Vector3) -> void:
	level.cylinder(level,at+Vector3.UP*0.82,0.06,0.095,1.65,WOOD,8)
	level.cylinder(level,at+Vector3.UP*1.66,0.14,0.15,0.22,GOLD,6)
	level.cylinder(level,at+Vector3.UP*1.83,0.045,0.21,0.16,TEAL,6)

func expand_districts() -> void:
	land(Vector3(-34,0,3),12,11,4)
	land(Vector3(35,0,3),13,11,11)
	land(Vector3(0,0,33),15,12,16)
	route_bridge(Vector3(-17.2,0,3),Vector3(-24.9,0,3))
	route_bridge(Vector3(17.3,0,3),Vector3(25,0,3))
	route_bridge(Vector3(0,0,14),Vector3(0,0,24))
	path(Vector3(-13,0,3),Vector3(-17.8,0,3),2.35)
	path(Vector3(11,0,3),Vector3(17.9,0,3),2.35)
	path(Vector3(0,0,13),Vector3(0,0,14.8),2.7)
	path(Vector3(-24,0,3),Vector3(-43,0,3),2.8)
	path(Vector3(-35,0,-5.8),Vector3(-35,0,10.6),2.15)
	path(Vector3(24,0,3),Vector3(44,0,3),2.8)
	path(Vector3(37,0,-5),Vector3(37,0,10.7),2.15)
	path(Vector3(0,0,23.5),Vector3(0,0,41),2.9)
	path(Vector3(-10,0,32.5),Vector3(10,0,32.5),2)
	for data in [[Vector3(-32,0,-1),Color("#ebbea0"),-0.15],[Vector3(-39,0,-2),CREAM,0.18],[Vector3(-40,0,7),Color("#d4b8a4"),PI],
			[Vector3(31,0,7),Color("#eed7aa"),PI],[Vector3(32,0,-2),Color("#e8b99b"),0.18],
			[Vector3(-5,0,34),Color("#efd4af"),PI],[Vector3(6,0,36.7),Color("#ebc0a6"),PI]]:
		home(data[0],data[1],data[2],2.6)
	for index in range(4):
		var stall_z := -0.28 if index%2 == 0 else 6.7
		market_stall(Vector3(-27.9-index*4.23,0,stall_z),FLOWERS[index].darkened(0.15),PI if stall_z>3 else 0.0)
	for point in [Vector3(-42,0,-3),Vector3(-42,0,9),Vector3(-30,0,9),Vector3(-28,0,-2),
			Vector3(42,0,-2),Vector3(43,0,8),Vector3(33,0,11),Vector3(36,0,-6),Vector3(29,0,-1),
			Vector3(-8,0,28),Vector3(9,0,28),Vector3(-12,0,33),Vector3(11,0,35),Vector3(-6,0,41),Vector3(7,0,40)]:
		tree(point,point.z>19)
		blooms(point+Vector3(1.1,0,-0.87),int(absf(point.x))%4)
	for at in [Vector3(-25,0,1.2),Vector3(-36,0,5),Vector3(-42,0,5),Vector3(26,0,1),Vector3(39,0,1),Vector3(42,0,5),Vector3(-1.8,0,24),Vector3(1.8,0,30),Vector3(-2,0,39)]:
		lantern(at)
	var lookout: MeshInstance3D = level.cylinder(level,Vector3(41,0.92,-0.9),2.15,2.4,1.84,STONE,14)
	lookout.material_override = stone
	lookout.create_trimesh_collision()
	for index in range(5):
		var landing := Vector3(37.2+index*0.72,0.08+index*0.21,-3.12+index*0.20)
		var boulder: MeshInstance3D = level.block(level,landing,Vector3(0.90,0.40+index*0.27,1.21),STONE,true)
		boulder.material_override = stone
	for side in [-1,1]:
		level.cylinder(level,Vector3(41+side*1.25,2.4,-1.91),0.08,0.14,1.12,WOOD,8)
	level.block(level,Vector3(41,2.94,-1.91),Vector3(2.72,0.19,0.24),TEAL)
	orchard_details()
	market_bunting()
	signpost(Vector3(37.3,0,-4.35),"На вершину")
	signpost(Vector3(-16.7,0,4.9),"Пёстрый рынок")
	signpost(Vector3(17.2,0,4.9),"Смотровой холм")
	signpost(Vector3(1.98,0,14.5),"Яблоневые террасы")
	signpost(Vector3(1.98,0,24.9),"К деревне")
	signpost(Vector3(-25.9,0,4.9),"К площади")
	signpost(Vector3(25.9,0,4.9),"К площади")


func orchard_details() -> void:
	for bank in [-1,1]:
		for index in range(3):
			var at := Vector3(bank*(4.4+index*1.05),0,27.5+index*1.6)
			var bed: MeshInstance3D = level.block(level,at-Vector3.UP*0.04,Vector3(2.95,0.15,1.55),Color("#9a6949"))
			bed.material_override = stone
			for plant in range(3):
				var stem := at+Vector3(plant*0.63-0.64,0.26,0)
				level.oval(level,stem,Vector3(0.51,0.39,0.50),Color("#789e50"))
				level.oval(level,stem+Vector3(0,0.19,0.15),Vector3.ONE*0.19,Color("#d57a59"))
		var crate := Vector3(bank*2.6,0,36.8)
		level.block(level,crate+Vector3.UP*0.29,Vector3(0.76,0.58,0.68),WOOD,true)
		for rung in range(3):
			level.block(level,crate+Vector3(0,rung*0.16+0.09,0.35),Vector3(0.8,0.065,0.08),Color("#b38457"))
		for apple in range(4):
			level.oval(level,crate+Vector3(apple*0.16-0.24,0.61,0.05),Vector3.ONE*0.24,Color("#cd674a"))

func market_bunting() -> void:
	for x in [-29.0,-37.0]:
		for z in [0.58,5.42]:
			level.cylinder(level,Vector3(x,1.48,z),0.043,0.07,2.96,WOOD,8)
		for index in range(7):
			var z := 0.67+index*0.71
			var y := 2.94-0.34*(1.0-pow((index-3.0)/3.0,2))
			var banner: MeshInstance3D = level.block(level,Vector3(x,y-0.075,z),Vector3(0.045,0.29,0.28),FLOWERS[index%4])
			banner.rotation.x = 0.10*sin(index)
