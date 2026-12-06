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
	vec3 horizon = vec3(0.63,0.80,0.89);
	vec3 zenith = vec3(0.095,0.38,0.68);
	float altitude = EYEDIR.y;
	vec3 color = mix(horizon, zenith, pow(clamp(altitude + 0.16,0.0,1.0),0.67));
	vec2 wind = EYEDIR.xz / (max(altitude,0.0) + 0.38) * 3.5;
	float cloud = scatter(wind)*0.6 + scatter(wind*2.07)*0.28 + scatter(wind*4.21)*0.12;
	float coverage = smoothstep(0.55,0.73,cloud) * smoothstep(-0.14,0.23,altitude);
	vec3 white_cloud = mix(vec3(0.70,0.79,0.88),vec3(0.99,0.96,0.88),smoothstep(0.58,0.83,cloud));
	COLOR = mix(color,white_cloud,coverage);
}
