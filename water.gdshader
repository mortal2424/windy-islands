shader_type spatial;
render_mode blend_mix,depth_draw_never,cull_disabled;

float hash(vec2 p) {
	return fract(sin(dot(p,vec2(91.7,267.3)))*16253.127);
}

float waves(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f*f*(3.0-2.0*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}

void fragment() {
	vec2 at = UV;
	float time = TIME*0.47;
	float acceleration = at.y*(0.57+at.y*0.43);
	float runnels = waves(vec2(at.x*42.0,(acceleration-time)*5.2));
	float breakage = waves(vec2(at.x*18.0,(acceleration-time*1.13)*8.3));
	float bright = smoothstep(0.34,0.82,runnels*0.59+breakage*0.41);
	float sides = smoothstep(0.0,0.18,at.x)*(1.0-smoothstep(0.82,1.0,at.x));
	float edge_noise = waves(vec2(at.x*12.5,at.y*13.0-time*2.30));
	float lip = 1.0-smoothstep(0.02,0.20,at.y+edge_noise*0.08);
	float aeration = smoothstep(0.70,0.98,at.y)*edge_noise;
	float dispersion = clamp(bright*0.88+lip*0.29+aeration*0.39,0.0,1.0);
	ALBEDO = mix(vec3(0.096,0.31,0.39),vec3(0.79,0.88,0.88),dispersion);
	EMISSION = ALBEDO*(0.14+bright*0.12);
	ROUGHNESS = mix(0.18,0.46,dispersion);
	ALPHA = sides*(0.32+bright*0.54+lip*0.15)*(1.0-smoothstep(0.95,1.0,at.y)*0.49);
}
