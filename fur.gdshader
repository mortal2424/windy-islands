shader_type spatial;
render_mode diffuse_burley, cull_disabled;

uniform vec4 fur_color : source_color;
uniform sampler2D fibers : source_color, filter_linear_mipmap, repeat_enable;
uniform float texture_scale = 2.0;
uniform int face_species = -1;
uniform bool striped_tail = false;
uniform vec4 cheek_color : source_color = vec4(0.94,0.77,0.53,1.0);
uniform vec4 mask_color : source_color = vec4(0.195,0.135,0.13,1.0);
varying vec3 shape_position;

void vertex() {
	shape_position = VERTEX;
}

void fragment() {
	vec2 strands = UV * vec2(texture_scale,texture_scale * 0.64);
	float fibers_value = texture(fibers,strands).r;
	float undercoat = texture(fibers,strands * 0.27 + vec2(0.319,0.281)).r;
	vec3 color = fur_color.rgb;
	vec3 head = shape_position;
	if (striped_tail) {
		float bands = smoothstep(-0.20,0.20,sin(shape_position.z*28.8-0.53+shape_position.x*2.0));
		color = mix(color,mask_color.rgb,bands*0.91);
	}
	if (face_species == 0) {
		float front = 1.0-smoothstep(-0.20,0.075,head.z);
		float cheek = 1.0-smoothstep(0.76,1.04,length((vec2(abs(head.x),head.y)-vec2(0.235,-0.11))/vec2(0.235,0.152)));
		float nose_bridge = 1.0-smoothstep(0.7,1.12,length((head.xy-vec2(0,-0.055))/vec2(0.18,0.23)));
		color = mix(color,cheek_color.rgb,max(cheek,nose_bridge)*front);
		vec2 mask_uv = vec2((abs(head.x)-0.207)/0.198,(head.y-0.046+0.14*(abs(head.x)-0.207))/0.119);
		float mask = 1.0-smoothstep(0.78,1.11,length(mask_uv));
		color = mix(color,mask_color.rgb,mask*front);
		float brow = (1.0-smoothstep(0.76,1.09,length((vec2(abs(head.x),head.y)-vec2(0.208,0.193))/vec2(0.158,0.061))))*front;
		color = mix(color,cheek_color.rgb,brow*0.85);
	} else if (face_species == 1) {
		float snout = (1.0-smoothstep(-0.37,-0.18,head.z))*(1.0-smoothstep(-0.12,0.04,head.y));
		color = mix(color,cheek_color.rgb,snout*0.92);
	}
	float micro = (fibers_value-0.5)*0.42+(undercoat-0.5)*0.12;
	vec3 dx = normalize(dFdx(VERTEX)+vec3(0.00001));
	vec3 dy = normalize(dFdy(VERTEX)+vec3(0.00001));
	NORMAL = normalize(NORMAL-dx*clamp(dFdx(micro),-0.13,0.13)*0.51-dy*clamp(dFdy(micro),-0.13,0.13)*0.39);
	ALBEDO = color * (0.82 + fibers_value*0.33 + undercoat*0.15);
	ROUGHNESS = 0.94;
	SPECULAR = 0.19;
	AO = 0.92 + fibers_value*0.08;
}
