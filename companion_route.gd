extends RefCounted

class RoutePoint:
	var at: Vector3
	var heading: float
	var flying: bool
	var grounded: bool
	var distance: float

	func _init(position: Vector3, angle: float, in_flight: bool, on_ground: bool, along: float) -> void:
		at = position
		heading = angle
		flying = in_flight
		grounded = on_ground
		distance = along

const GAP := 3.65
const MAX_HISTORY := 18.0
const SAMPLE_STEP := 0.09

var points: Array[RoutePoint] = []
var latest: RoutePoint
var target_index := 0

func reset(follower: Vector3, leader: Vector3, heading: float) -> void:
	points.clear()
	latest = null
	target_index = 0
	append(follower,heading,false,true)
	append(leader,heading,false,true)

func append(at: Vector3, heading: float, flying: bool, grounded: bool) -> void:
	var along := 0.0
	if not points.is_empty():
		var last := points[-1]
		along = last.distance + last.at.distance_to(at)
	latest = RoutePoint.new(at,heading,flying,grounded,along)
	points.append(latest)

func record(at: Vector3, heading: float, flying: bool, grounded: bool) -> void:
	var last := points[-1]
	var distance_to_last := last.at.distance_to(at)
	if distance_to_last >= SAMPLE_STEP or flying != last.flying or grounded != last.grounded:
		append(at,heading,flying,grounded)
		if points.size() > 224 and points[30].distance < latest.distance-MAX_HISTORY:
			points = points.slice(30)
			target_index = maxi(0,target_index-30)
	else:
		latest = RoutePoint.new(at,heading,flying,grounded,last.distance+distance_to_last)

func delayed_point() -> RoutePoint:
	var distance := maxf(points[0].distance,latest.distance-GAP)
	while target_index+1 < points.size() and points[target_index+1].distance <= distance:
		target_index += 1
	while target_index > 0 and points[target_index].distance > distance:
		target_index -= 1
	var a := points[target_index]
	var b := points[target_index+1] if target_index+1 < points.size() else latest
	var progress := clampf((distance-a.distance)/maxf(b.distance-a.distance,0.0001),0.0,1.0)
	var state := a if progress < 0.5 else b
	return RoutePoint.new(a.at.lerp(b.at,progress),lerp_angle(a.heading,b.heading,progress),state.flying,state.grounded,distance)

func turn_around(follower: Vector3, leader: Vector3, follower_angle: float, leader_angle: float, follower_flying: bool, leader_flying: bool) -> void:
	var previous := points
	points = []
	latest = null
	append(follower,follower_angle,follower_flying,not follower_flying)
	for i in range(previous.size()-1,target_index,-1):
		var route := previous[i]
		if points[-1].at.distance_to(route.at) > 0.06:
			append(route.at,route.heading+PI,route.flying,route.grounded)
	append(leader,leader_angle,leader_flying,not leader_flying)
	target_index = 0
