shader_type spatial;
render_mode diffuse_burley;

uniform vec4 fur_color : source_color;
uniform sampler2D fibers : source_color, filter_linear_mipmap, repeat_enable;
uniform float texture_scale = 2.0;

void fragment() {
	vec2 strands = UV * vec2(texture_scale,texture_scale * 0.55);
	float light_fibers = texture(fibers,strands).r;
	float undercoat = texture(fibers,strands * 0.29 + vec2(0.24,0.35)).r;
	ALBEDO = fur_color.rgb * (0.66 + light_fibers * 0.47 + undercoat * 0.32);
	ROUGHNESS = 0.94;
	SPECULAR = 0.21;
	AO = 0.91 + light_fibers * 0.09;
}
