shader_type spatial;
render_mode diffuse_burley;

uniform sampler2D ground_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec4 tint : source_color = vec4(1.0);
uniform float frequency = 0.55;
uniform float saturation = 1.0;
uniform sampler2D weather_map : source_color, filter_linear_mipmap, repeat_enable;
uniform float weathering = 0.0;
uniform bool cliff_layers = false;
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
	vec3 colored = x * blend.x + y * blend.y + z * blend.z;
	if (weathering > 0.01) {
		vec2 broad = world_position.xz * 0.19;
		float mottling = sin(broad.x*2.4+cos(broad.y*2.01)*1.6) * cos(broad.y*3.4 + broad.x*0.77);
		float area = smoothstep(-0.28,0.9,mottling);
		if (cliff_layers) {
			float band = sin(world_position.y*1.96 + world_position.x*0.11 - sin(world_position.z*0.48)*0.76);
			area *= (0.37+0.63*smoothstep(-0.43,0.64,band));
		}
		vec2 weather_uv = cliff_layers ? vec2(world_position.x+world_position.z*0.75,world_position.y*1.18)*0.49 : world_position.xz*0.82;
		colored = mix(colored,texture(weather_map,weather_uv).rgb,area*weathering);
	}
	float relief = dot(colored,vec3(0.31,0.52,0.17));
	vec3 tangent = normalize(dFdx(VERTEX));
	vec3 bitangent = normalize(dFdy(VERTEX));
	vec3 regular = normalize(NORMAL);
	tangent -= regular*dot(regular,tangent);
	bitangent -= regular*dot(regular,bitangent);
	NORMAL = normalize(regular-clamp(dFdx(relief),-0.17,0.17)*tangent*0.42-clamp(dFdy(relief),-0.17,0.17)*bitangent*0.42);
	ALBEDO = mix(vec3(relief),colored,saturation)*tint.rgb;
	AO = 0.81+0.19*smoothstep(0.06,0.69,relief);
	ROUGHNESS = mix(0.98,0.78,relief);
}
