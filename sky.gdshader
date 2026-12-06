shader_type sky;

float scatter(vec2 position) {
	vec2 cell = floor(position);
	vec2 point = fract(position);
	point = point * point * (3.0 - 2.0 * point);
	float a = fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
	float b = fract(sin(dot(cell + vec2(1,0), vec2(127.1,311.7))) * 43758.5453);
	float c = fract(sin(dot(cell + vec2(0,1), vec2(127.1,311.7))) * 43758.5453);
	float d = fract(sin(dot(cell + vec2(1,1), vec2(127.1,311.7))) * 43758.5453);
	return mix(mix(a,b,point.x),mix(c,d,point.x),point.y);
}

void sky() {
	vec3 horizon = vec3(0.51,0.70,0.85);
	vec3 zenith = vec3(0.077,0.267,0.58);
	float altitude = EYEDIR.y;
	vec3 color = mix(horizon, zenith, pow(clamp(altitude + 0.16,0.0,1.0),0.67));
	vec2 wind = EYEDIR.xz / (max(altitude,0.0) + 0.38) * 3.5;
	float cloud = scatter(wind)*0.55 + scatter(wind*2.07)*0.27 + scatter(wind*4.21)*0.13 + scatter(wind*8.6)*0.05;
	float coverage = smoothstep(0.47,0.67,cloud) * smoothstep(-0.26,0.27,altitude);
	vec3 white_cloud = mix(vec3(0.54,0.66,0.80),vec3(0.97,0.93,0.83),smoothstep(0.52,0.75,cloud));
	COLOR = mix(color,white_cloud,coverage);
}
