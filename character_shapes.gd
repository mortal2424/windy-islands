extends RefCounted

# Radii at each height shape the waist, shoulder, neck and hips.
static func torso(species: int) -> ArrayMesh:
	var outline := [
		Vector4(0.158,0.048,0.047,0.031),Vector4(0.203,0.171,0.144,0.052),
		Vector4(0.299,0.268,0.210,0.057),Vector4(0.440,0.278,0.222,0.051),
		Vector4(0.590,0.293,0.228,0.032),Vector4(0.702,0.277,0.197,0.017),
		Vector4(0.795,0.215,0.160,-0.023),Vector4(0.883,0.138,0.119,-0.049),
		Vector4(0.914,0.052,0.057,-0.058)
	] if species==0 else [
		Vector4(0.133,0.055,0.057,0.071),Vector4(0.181,0.205,0.158,0.096),
		Vector4(0.277,0.315,0.265,0.104),Vector4(0.451,0.332,0.290,0.094),
		Vector4(0.601,0.314,0.278,0.057),Vector4(0.725,0.278,0.239,0.021),
		Vector4(0.819,0.221,0.195,-0.047),Vector4(0.887,0.140,0.154,-0.085),
		Vector4(0.922,0.052,0.066,-0.085)
	]
	var out := SurfaceTool.new()
	out.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rows := (outline.size()-1)*4
	for row in range(rows):
		for spoke in range(30):
			for coord in [Vector2(row,spoke),Vector2(row,spoke+1),Vector2(row+1,spoke),
				Vector2(row,spoke+1),Vector2(row+1,spoke+1),Vector2(row+1,spoke)]:
				var grid: Vector2 = coord
				var rung := torso_profile(outline,grid.x/4.0)
				var prior := torso_profile(outline,maxf(0.0,grid.x/4.0-0.05))
				var next := torso_profile(outline,minf(outline.size()-1,grid.x/4.0+0.05))
				var angle := grid.y*TAU/30.0
				var outward := Vector3(sin(angle),0.0,-cos(angle))
				var direction := Vector3(outward.x/rung.y,0,outward.z/rung.z)
				var vertical := next.x-prior.x
				direction.y = -(outward.x*outward.x*(next.y-prior.y)/rung.y+outward.z*outward.z*(next.z-prior.z)/rung.z)/maxf(0.001,vertical)
				out.set_normal(direction.normalized())
				out.set_uv(Vector2(grid.y/30.0,1.0-grid.x/rows))
				out.add_vertex(Vector3(outward.x*rung.y,rung.x,outward.z*rung.z+rung.w))
	return out.commit()

static func torso_profile(outline: Array, point: float) -> Vector4:
	var low := mini(floori(point),outline.size()-2)
	var a: Vector4 = outline[low]
	var b: Vector4 = outline[low+1]
	var previous: Vector4 = outline[maxi(0,low-1)]
	var next: Vector4 = outline[mini(outline.size()-1,low+2)]
	var t := point-low
	var t2 := t*t
	var t3 := t*t2
	return (2*t3-3*t2+1)*a+(t3-2*t2+t)*(b-previous)*0.5+(-2*t3+3*t2)*b+(t3-t2)*(next-a)*0.5

static func pinna(species: int) -> ArrayMesh:
	var out := SurfaceTool.new()
	out.begin(Mesh.PRIMITIVE_TRIANGLES)
	for ring in range(8):
		for spoke in range(22):
			for mark in [Vector2(ring,spoke),Vector2(ring,spoke+1),Vector2(ring+1,spoke),
				Vector2(ring+1,spoke),Vector2(ring,spoke+1),Vector2(ring+1,spoke+1)]:
				var point: Vector2 = mark
				var fraction := point.x/8.0
				var t := TAU*point.y/22.0
				var taper := 0.84+0.16*sin(t)
				var x := cos(t)*fraction*(0.121 if species==0 else 0.090)*taper
				var y := sin(t)*fraction*(0.149 if species==0 else 0.101)
				var hollow := 0.049*(1.0-fraction*fraction)-0.039*sin(fraction*PI)
				out.set_normal(Vector3(x*4.5,y*3.7,-1.0).normalized())
				out.set_uv(Vector2(cos(t)*fraction*0.5+0.5,0.5-sin(t)*fraction*0.5))
				out.set_color(Color(0.62,0.35,0.25,1.0-smoothstep(0.58,0.97,fraction)))
				out.add_vertex(Vector3(x,y,hollow))
	return out.commit()
