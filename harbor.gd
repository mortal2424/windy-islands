extends RefCounted

const THREAD := preload("res://tailored.gdshader")
const FABRIC := preload("res://art/linen.jpg")
const COLORS := [Color("#367f82"),Color("#417f83"),Color("#537d79"),Color("#397b82")]
const BRASS := Color("#b5824e")
const HEMP := Color("#9d825a")

var game: Node3D
var wood: Material
var shades: Array[ShaderMaterial] = []

func _init(level: Node3D, timber: Material) -> void:
	game = level
	wood = timber
	for tone in COLORS:
		shades.append(canvas(tone))

func canvas(tint: Color) -> ShaderMaterial:
	var material := ShaderMaterial.new()
	material.shader = THREAD
	material.set_shader_parameter("weave",FABRIC)
	material.set_shader_parameter("tint",tint)
	material.set_shader_parameter("repetitions",5.8)
	material.set_shader_parameter("roughness",0.86)
	return material

func paint_shell(parent: Node3D, origin: Vector3) -> void:
	var panel_count := 12
	for panel in range(panel_count):
		var tool := SurfaceTool.new()
		tool.begin(Mesh.PRIMITIVE_TRIANGLES)
		for row in range(26):
			for column in range(4):
				for p in [Vector2(row,column),Vector2(row+1,column),Vector2(row,column+1),
					Vector2(row,column+1),Vector2(row+1,column),Vector2(row+1,column+1)]:
					var point: Vector2 = p
					var u := clampf(point.x/26.0,0.001,0.999)
					var v := point.y/4.0
					var angle := TAU*(panel+v)/panel_count
					var power := pow(sin(u*PI),0.81)
					var inflation := 1.0+sin(v*PI)*0.025
					var profile := Vector3(0,cos(angle),sin(angle))
					var nose := (u-0.5)*6.25
					tool.set_normal(Vector3(nose/4.2,profile.y,profile.z).normalized())
					tool.set_uv(Vector2(u,v))
					tool.add_vertex(Vector3(nose,profile.y*1.40*power*inflation,profile.z*1.64*power*inflation))
		var shell: MeshInstance3D = game.mesh(parent,tool.commit(),origin,Color.WHITE)
		shell.material_override = shades[panel%shades.size()]
		if panel%3==0:
			hem(parent,origin,TAU*panel/panel_count)

func hem(parent: Node3D, at: Vector3, angle: float) -> void:
	var points := PackedVector3Array()
	for index in range(10):
		var u := lerpf(0.06,0.94,float(index)/9.0)
		var profile := pow(sin(PI*u),0.81)
		points.append(at+Vector3((u-0.5)*6.25,cos(angle)*1.42*profile,sin(angle)*1.66*profile))
	polyline(parent,points,0.023,Color("#b79f73"))

func polyline(parent: Node3D, points: PackedVector3Array, radius: float, tone: Color) -> void:
	for index in range(points.size()-1):
		var start := points[index]
		var end := points[index+1]
		var direction := end-start
		var fiber: MeshInstance3D = game.cylinder(parent,(start+end)*0.5,radius*0.92,radius,direction.length()+0.004,tone,6)
		fiber.quaternion = Quaternion(Vector3.UP,direction.normalized())

func make(at: Vector3) -> void:
	var ship := Node3D.new()
	game.add_child(ship)
	ship.position = at
	var float_at := Vector3(0,3.62,0.4)
	paint_shell(ship,float_at)
	var band: MeshInstance3D = game.oval(ship,Vector3(-2.56,3.62,0.4),Vector3(1.17,1.72,1.91),Color("#bf6f52"))
	band.material_override = canvas(Color("#b16148"))
	var keel: MeshInstance3D = game.oval(ship,Vector3(0,1.34,0.46),Vector3(3.77,1.32,2.02),Color("#b2734f"))
	keel.material_override = wood
	for side in [-1,1]:
		for course in range(3):
			var elevation := 1.12+course*0.19
			var rail_at: float = 0.46+side*(0.92-course*0.058)
			game.block(ship,Vector3(0,elevation,rail_at),Vector3(2.77,0.045,0.084),Color("#b78f63")).material_override = wood
		for port in range(3):
			var opening := Vector3(port*0.69-0.69,1.37,0.46+side*0.968)
			var rim: MeshInstance3D = game.oval(ship,opening,Vector3(0.43,0.43,0.119),BRASS)
			rim.material_override.metallic = 0.55
			var glass: MeshInstance3D = game.oval(ship,opening+Vector3(0,0,side*0.065),Vector3(0.32,0.32,0.056),Color("#447c94"))
			glass.material_override.roughness = 0.22
			game.block(ship,opening+Vector3(0,0,side*0.100),Vector3(0.043,0.34,0.030),BRASS)
		for x in [-1.17,1.17]:
			polyline(ship,PackedVector3Array([
				Vector3(x,1.60,0.46+side*0.71),
				Vector3(x*1.07,2.35,0.46+side*0.89),
				Vector3(x*1.11,3.05,0.46+side*1.43),
				Vector3(x*1.11,3.78,0.46+side*1.49)
			]),0.028,HEMP)
	game.block(ship,Vector3(-2.69,3.61,0.40),Vector3(1.79,0.085,1.11),Color("#a9664d")).material_override = canvas(Color("#b16148"))
	game.cylinder(ship,Vector3(-1.03,2.11,0.41),0.053,0.076,1.14,BRASS,8)
	polyline(ship,PackedVector3Array([Vector3(1.44,1.54,1.02),Vector3(1.97,0.83,1.30),Vector3(2.66,0.36,1.67)]),0.030,HEMP)
