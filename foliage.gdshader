shader_type spatial;
render_mode cull_disabled, diffuse_burley, depth_prepass_alpha;

uniform sampler2D foliage_map : source_color, filter_linear_mipmap, repeat_disable;
uniform bool is_grass = false;
varying vec3 local_world;
varying vec4 variation;

void vertex() {
	vec3 location = (MODEL_MATRIX * vec4(VERTEX,1.0)).xyz;
	float wind = sin(TIME * 1.4 + location.x * 0.48 + location.z * 0.29);
	float gust = sin(TIME * 0.63 - location.z * 0.11);
	float bend = pow(1.0 - UV.y,1.55);
	VERTEX.x += (wind * 0.083 + gust * 0.043) * bend;
	VERTEX.y += wind * bend * 0.013;
	local_world = location;
	variation = COLOR;
}

void fragment() {
	vec4 leaf = is_grass ? vec4(1.0-UV.y*0.43,0.98-UV.y*0.52,0.56-UV.y*0.29,1.0) : texture(foliage_map,UV);
	vec3 tone = mix(leaf.rgb,vec3(dot(leaf.rgb,vec3(0.30,0.56,0.14))),variation.a);
	ALBEDO = tone*variation.rgb*(0.96 + sin(local_world.x*0.24+local_world.z*0.18)*0.04);
	ROUGHNESS = 0.92;
	SPECULAR = 0.16;
	AO = is_grass ? 0.68+0.32*(1.0-UV.y) : 0.89;
	NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	EMISSION = ALBEDO*0.072;
	ALPHA = leaf.a;
	ALPHA_SCISSOR_THRESHOLD = 0.45;
}
