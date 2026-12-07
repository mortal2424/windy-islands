shader_type spatial;
render_mode diffuse_burley, cull_disabled;

uniform vec4 fur_color : source_color;
uniform sampler2D fibers : source_color, filter_linear_mipmap, repeat_enable;
uniform float texture_scale = 2.0;
uniform int face_species = -1;
uniform sampler2D facial_albedo : source_color, filter_linear_mipmap, repeat_disable;
uniform bool striped_tail = false;
uniform bool ear_tint = false;
uniform bool belly = false;
uniform bool strand_volume = false;
uniform vec4 cheek_color : source_color = vec4(0.94,0.77,0.53,1.0);
uniform vec4 mask_color : source_color = vec4(0.195,0.135,0.13,1.0);
varying vec3 shape_position;

void vertex() {
	shape_position = VERTEX;
}

void fragment() {
	vec2 strands = UV * vec2(texture_scale,texture_scale * 0.64);
	if (face_species >= 0) {
		vec2 crown_grain = shape_position.xz * vec2(1.89,1.07) + vec2(0.33,0.52);
		strands = mix(strands,crown_grain,smoothstep(0.17,0.32,shape_position.y));
	}
	float fibers_value = texture(fibers,strands).r;
	float undercoat = texture(fibers,strands * 0.27 + vec2(0.319,0.281)).r;
	vec3 color = fur_color.rgb;
	if (ear_tint) {
		color = mix(color,COLOR.rgb,COLOR.a*0.76);
	}
	if (belly) {
		vec3 body = shape_position;
		float coat = (1.0-smoothstep(0.65,1.02,length(vec2(body.x/0.209,(body.y-0.47)/0.319))))
			*(1.0-smoothstep(-0.11,0.06,body.z));
		color = mix(color,cheek_color.rgb,coat*0.88);
	}
	vec3 head = shape_position;
	if (striped_tail) {
		float bands = smoothstep(-0.20,0.20,sin(shape_position.z*28.8-0.53+shape_position.x*2.0));
		color = mix(color,mask_color.rgb,bands*0.91);
	}
	if (face_species == 0) {
		float front = 1.0-smoothstep(-0.20,0.075,head.z);
		float cheek = 1.0-smoothstep(0.76,1.04,length((vec2(abs(head.x),head.y)-vec2(0.235,-0.11))/vec2(0.235,0.152)));
		float nose_bridge = 1.0-smoothstep(0.7,1.12,length((head.xy-vec2(0,-0.055))/vec2(0.18,0.23)));
		float ruff = (1.0-smoothstep(0.085,0.18,abs(head.y+0.105)))
			*smoothstep(0.30,0.51,abs(head.x))*(1.0-smoothstep(-0.05,0.22,head.z));
		color = mix(color,cheek_color.rgb,max(max(cheek,nose_bridge)*front,ruff*0.72));
		vec2 mask_uv = vec2((abs(head.x)-0.207)/0.198,(head.y-0.046+0.14*(abs(head.x)-0.207))/0.119);
		float mask = 1.0-smoothstep(0.78,1.11,length(mask_uv));
		color = mix(color,mask_color.rgb,mask*front);
		float brow = (1.0-smoothstep(0.76,1.09,length((vec2(abs(head.x),head.y)-vec2(0.208,0.193))/vec2(0.158,0.061))))*front;
		color = mix(color,cheek_color.rgb,brow*0.85);
	} else if (face_species == 1) {
		float snout = (1.0-smoothstep(-0.37,-0.18,head.z))*(1.0-smoothstep(-0.12,0.04,head.y));
		color = mix(color,cheek_color.rgb,snout*0.92);
		float seam = (1.0-smoothstep(0.002,0.018,abs(head.x)))
			*smoothstep(-0.21,-0.14,head.y)*(1.0-smoothstep(-0.072,-0.025,head.y))
			*(1.0-smoothstep(-0.50,-0.38,head.z));
		color *= 1.0-seam*0.22;
	}
	// Blend the markings from the front reference across the sculpted face.
	// Eyes, nostrils and the smile retain their own animated geometry.
	if (face_species >= 0) {
		bool raccoon = face_species == 0;
		vec2 face_uv = raccoon ? vec2(0.519 + head.x*0.72,0.478 - head.y*0.70)
			: vec2(0.509 + head.x*0.86,0.370 - head.y*0.99);
		vec4 reference = texture(facial_albedo,face_uv);
		float side = (1.0 - smoothstep(0.34,0.477,abs(head.x)));
		float face_weight = (1.0-smoothstep(-0.20,0.08,head.z))*side*reference.a;
		vec2 eye_center = raccoon ? vec2(0.187,0.083) : vec2(0.222,0.087);
		float exclude_eyes = smoothstep(0.73,1.45,length((vec2(abs(head.x),head.y)-eye_center)/vec2(0.091,0.075)));
		float nose_mask = smoothstep(0.58,1.28,length((head.xy-vec2(0.0,-0.066))/vec2(raccoon?0.105:0.174,0.060)));
		float mouth_mask = smoothstep(0.58,1.19,length((head.xy-vec2(0.0,raccoon?-0.19:-0.22))/vec2(0.15,0.084)));
		float projection = (raccoon ? 0.71 : 0.46)*face_weight*exclude_eyes*nose_mask*mouth_mask*(1.0-smoothstep(0.15,0.31,head.y));
		color = mix(color,reference.rgb,projection);
	}
	float micro = (fibers_value-0.5)*0.42+(undercoat-0.5)*0.12;
	vec3 dx = normalize(dFdx(VERTEX)+vec3(0.00001));
	vec3 dy = normalize(dFdy(VERTEX)+vec3(0.00001));
	NORMAL = normalize(NORMAL-dx*clamp(dFdx(micro),-0.13,0.13)*0.51-dy*clamp(dFdy(micro),-0.13,0.13)*0.39);
	float thickness = COLOR.r;
	float shading = strand_volume ? mix(0.77,1.11,thickness) : 1.0;
	ALBEDO = color * (0.82 + fibers_value*0.33 + undercoat*0.15)*shading;
	ROUGHNESS = strand_volume ? 0.87 : 0.94;
	SPECULAR = strand_volume ? 0.25 : 0.19;
	AO = (0.92 + fibers_value*0.08)*(strand_volume ? mix(0.75,0.98,thickness) : 1.0);
}
