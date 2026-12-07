shader_type spatial;
render_mode diffuse_burley;

uniform vec4 iris : source_color = vec4(0.43,0.25,0.14,1.0);
uniform vec4 sclera : source_color = vec4(0.76,0.62,0.48,1.0);
uniform float look = 0.0;
varying vec3 surface;

void vertex() {
	surface = VERTEX;
}

void fragment() {
	vec2 center = vec2(look,-0.01);
	vec2 p = surface.xy-center;
	float r = length(p);
	float angle = atan(p.y,p.x);
	float rim = 1.0-smoothstep(0.298,0.358,r);
	float pupil = 1.0-smoothstep(0.161,0.204,r);
	float spokes = sin(angle*39.0+sin(angle*16.0)*1.4)*0.08+sin(angle*26.0+r*17.0)*0.10;
	float rings = 0.73+0.31*sin(15.2*r)+spokes;
	vec3 color = mix(sclera.rgb,iris.rgb*rings,rim);
	color = mix(color,vec3(0.018,0.011,0.011),pupil);
	float light = 1.0-smoothstep(0.025,0.063,length((p-vec2(-0.136,0.172))*vec2(1.03,1.22)));
	float bounce = 1.0-smoothstep(0.013,0.038,length(p-vec2(0.124,-0.132)));
	ALBEDO = mix(color,vec3(0.92,0.91,0.82),clamp(light*0.89+bounce*0.34,0.0,1.0));
	ROUGHNESS = 0.21;
	SPECULAR = 0.82;
}
