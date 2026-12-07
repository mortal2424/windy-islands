shader_type spatial;
render_mode diffuse_burley, cull_disabled;

uniform sampler2D weave : source_color, filter_linear_mipmap, repeat_enable;
uniform vec4 tint : source_color = vec4(1.0);
uniform float repetitions = 2.0;
uniform float roughness = 0.86;
uniform bool glowing_edges = true;
varying vec3 shape_position;

void vertex() {
	shape_position = VERTEX;
}

void fragment() {
	vec3 grain = texture(weave,UV*repetitions).rgb;
	float strength = dot(grain,vec3(0.34,0.53,0.13));
	ALBEDO = tint.rgb * (0.58+strength*0.69);
	ROUGHNESS = roughness+0.055*sin(strength*7.0);
	SPECULAR = glowing_edges ? 0.23 : 0.33;
	AO = 0.83+0.17*strength;
}
