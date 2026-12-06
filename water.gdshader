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
	float detail = waves(vec2(at.x*38.0,(at.y-TIME*0.38)*5.7));
	float current = waves(vec2(at.x*15.0,(at.y-TIME*0.58)*3.6));
	float ripple = smoothstep(0.46,0.76,detail*0.58+current*0.42);
	float curtain = smoothstep(0.0,0.16,at.x)*(1.0-smoothstep(0.80,1.0,at.x));
	float foam = max(smoothstep(0.79,1.0,at.y),(1.0-smoothstep(0.0,0.16,at.y)))*0.5;
	ALBEDO = mix(vec3(0.10,0.40,0.55),vec3(0.76,0.93,0.97),ripple*0.91+foam*0.12);
	EMISSION = ALBEDO * 0.22;
	ROUGHNESS = 0.36;
	ALPHA = curtain*(0.49+ripple*0.36+foam*0.09);
}
