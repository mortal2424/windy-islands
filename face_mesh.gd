extends RefCounted

const ROWS := 40
const COLUMNS := 64

# A continuous surface joins the brow, cheeks and muzzle.
static func build(species: int) -> ArrayMesh:
	var vertices := PackedVector3Array()
	var normals := PackedVector3Array()
	var uvs := PackedVector2Array()
	var indices := PackedInt32Array()
	var origin := Vector3(0, -0.045, -0.12 if species == 0 else -0.18)
	for row in range(ROWS + 1):
		var v := float(row) / ROWS
		var latitude := lerpf(0.001, PI - 0.001, v)
		for column in range(COLUMNS + 1):
			var u := float(column) / COLUMNS
			var longitude := (u - 0.5) * TAU
			var ray := Vector3(sin(latitude)*sin(longitude),cos(latitude),-sin(latitude)*cos(longitude))
			var low := 0.0
			var high := 0.98
			for iteration in range(13):
				var middle := (low+high)*0.5
				if head_shape(origin+ray*middle,species) < 0:
					low = middle
				else:
					high = middle
			var point := origin + ray*(low+high)*0.5
			vertices.append(point)
			normals.append(gradient(point,species))
			uvs.append(Vector2(u,v))
			if row < ROWS and column < COLUMNS:
				var a := row*(COLUMNS+1)+column
				var b := a+COLUMNS+1
				indices.append_array(PackedInt32Array([a,b,a+1,b,b+1,a+1]))
	var data := []
	data.resize(Mesh.ARRAY_MAX)
	data[Mesh.ARRAY_VERTEX] = vertices
	data[Mesh.ARRAY_NORMAL] = normals
	data[Mesh.ARRAY_TEX_UV] = uvs
	data[Mesh.ARRAY_INDEX] = indices
	var result := ArrayMesh.new()
	result.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,data)
	return result

static func ellipse(p: Vector3, at: Vector3, size: Vector3, power := 2.0) -> float:
	var q := (p-at).abs()/size
	return (pow(pow(q.x,power)+pow(q.y,power)+pow(q.z,power),1.0/power)-1.0)*minf(size.x,minf(size.y,size.z))

static func join(a: float, b: float, width: float) -> float:
	var overlap := maxf(width-absf(a-b),0.0)/width
	return minf(a,b)-overlap*overlap*width*0.25

static func head_shape(p: Vector3, species: int) -> float:
	var symmetric := Vector3(absf(p.x),p.y,p.z)
	if species == 0:
		var skull := ellipse(p,Vector3(0,0.032,0.007),Vector3(0.393,0.359,0.338))
		var ruff := ellipse(symmetric,Vector3(0.220,-0.089,-0.075),Vector3(0.258,0.169,0.255),2.14)
		var muzzle := ellipse(p,Vector3(0,-0.111,-0.306),Vector3(0.204,0.122,0.185),2.15)
		var bridge := ellipse(p,Vector3(0,0.017,-0.253),Vector3(0.137,0.199,0.161))
		var smooth_skin := join(join(skull,ruff,0.092),join(muzzle,bridge,0.079),0.079)
		var eye_socket := ellipse(symmetric,Vector3(0.186,0.084,-0.359),Vector3(0.104,0.083,0.112))
		return -join(-smooth_skin,eye_socket,0.035)
	var skull := ellipse(p,Vector3(0,0.011,0.027),Vector3(0.383,0.354,0.342),2.18)
	var cheek := ellipse(symmetric,Vector3(0.166,-0.128,-0.162),Vector3(0.226,0.222,0.239),2.28)
	var bridge := ellipse(p,Vector3(0,0.019,-0.219),Vector3(0.278,0.235,0.234),2.4)
	var muzzle := ellipse(p,Vector3(0,-0.119,-0.346),Vector3(0.285,0.172,0.235),2.7)
	return join(join(join(skull,cheek,0.08),bridge,0.087),muzzle,0.091)

static func gradient(p: Vector3, species: int) -> Vector3:
	var dx := Vector3(0.001,0,0)
	var dy := Vector3(0,0.001,0)
	var dz := Vector3(0,0,0.001)
	return Vector3(
		head_shape(p+dx,species)-head_shape(p-dx,species),
		head_shape(p+dy,species)-head_shape(p-dy,species),
		head_shape(p+dz,species)-head_shape(p-dz,species)
	).normalized()

static func front(x: float, y: float, species: int) -> Vector3:
	var position := Vector3(x,y,-0.83)
	for step in range(1,56):
		var probe := -0.83+step*0.021
		if head_shape(Vector3(x,y,probe),species) < 0.0:
			var low := probe-0.021
			var high := probe
			for pass_index in range(9):
				var middle := (low+high)*0.5
				if head_shape(Vector3(x,y,middle),species) < 0.0:
					high = middle
				else:
					low = middle
			position.z = low
			return position
	return position
