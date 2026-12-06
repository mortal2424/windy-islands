shader_type spatial;
render_mode diffuse_burley;

uniform sampler2D ground_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec4 tint : source_color = vec4(1.0);
uniform float frequency = 0.55;
varying vec3 world_position;
varying vec3 world_normal;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
	vec3 blend = pow(abs(normalize(world_normal)), vec3(5.0));
	blend /= max(dot(blend, vec3(1.0)), 0.001);
	vec3 x = texture(ground_map, world_position.zy * frequency).rgb;
	vec3 y = texture(ground_map, world_position.xz * frequency).rgb;
	vec3 z = texture(ground_map, world_position.xy * frequency).rgb;
	ALBEDO = (x * blend.x + y * blend.y + z * blend.z) * tint.rgb;
	ROUGHNESS = 0.91;
}
