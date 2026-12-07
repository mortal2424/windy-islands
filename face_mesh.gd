extends RefCounted

const ROWS := 34
const COLUMNS := 56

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
	if species == 0:
		var skull := ellipse(p,Vector3(0,0.014,0.022),Vector3(0.425,0.355,0.343))
		var cheek := ellipse(Vector3(absf(p.x),p.y,p.z),Vector3(0.233,-0.112,-0.102),Vector3(0.214,0.161,0.267))
		var muzzle := ellipse(p,Vector3(0,-0.113,-0.322),Vector3(0.227,0.119,0.177))
		return join(join(skull,cheek,0.087),muzzle,0.080)
	var skull := ellipse(p,Vector3(0,0.035,0.021),Vector3(0.375,0.348,0.351),2.2)
	var bridge := ellipse(p,Vector3(0,-0.007,-0.234),Vector3(0.286,0.257,0.251),2.35)
	var muzzle := ellipse(p,Vector3(0,-0.137,-0.395),Vector3(0.293,0.162,0.265),2.8)
	return join(join(skull,bridge,0.086),muzzle,0.094)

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
