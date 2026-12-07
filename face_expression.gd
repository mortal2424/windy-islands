extends RefCounted

static func smile_position(at: Vector3, species: int) -> Vector3:
	var jaw_center := -0.204 if species==0 else -0.247
	var chin := 1.0-smoothstep(0.021,0.119,absf(at.y-jaw_center))
	var forward := 1.0-smoothstep(-0.29,0.045,at.z)
	var cheek := exp(-pow((absf(at.x)-0.225)/0.14,2.0)-pow((at.y+0.103)/0.098,2.0))*forward
	var lower := (1.0-smoothstep(jaw_center-0.025,jaw_center+0.038,at.y))*forward
	var center := 1.0-smoothstep(0.12,0.30,absf(at.x))
	var result := at
	result.y += cheek*0.019 - lower*chin*center*0.032
	result.x += at.x*cheek*0.055
	result.z -= cheek*0.012
	return result

static func mesh_with_smile(source: ArrayMesh, species: int) -> ArrayMesh:
	var mesh := ArrayMesh.new()
	mesh.add_blend_shape("Smile")
	mesh.blend_shape_mode = Mesh.BLEND_SHAPE_MODE_NORMALIZED
	for i in range(source.get_surface_count()):
		var arrays := source.surface_get_arrays(i)
		var original: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
		var vertices := PackedVector3Array()
		vertices.resize(original.size())
		for index in range(vertices.size()):
			vertices[index] = smile_position(original[index],species)
		var pose := []
		pose.resize(Mesh.ARRAY_MAX)
		pose[Mesh.ARRAY_VERTEX] = vertices
		pose[Mesh.ARRAY_NORMAL] = arrays[Mesh.ARRAY_NORMAL]
		pose[Mesh.ARRAY_TANGENT] = arrays[Mesh.ARRAY_TANGENT]
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays,[pose])
	return mesh
