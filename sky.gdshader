shader_type sky;

uniform sampler2D cloud_panorama : source_color, filter_linear_mipmap, repeat_enable;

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
	vec3 horizon = vec3(0.57,0.75,0.86);
	vec3 zenith = vec3(0.077,0.267,0.58);
	float altitude = EYEDIR.y;
	vec3 color = mix(horizon, zenith, pow(clamp(altitude + 0.16,0.0,1.0),0.67));
	vec2 wind = EYEDIR.xz / (max(altitude,0.0) + 0.38) * 3.5;
	float cloud = scatter(wind)*0.55 + scatter(wind*2.07)*0.27 + scatter(wind*4.21)*0.13 + scatter(wind*8.6)*0.05;
	float coverage = smoothstep(0.44,0.68,cloud) * smoothstep(-0.48,0.16,altitude);
	float skyline = scatter(vec2(EYEDIR.x*9.5,EYEDIR.z*9.5));
	float layer = smoothstep(0.46,0.77,skyline)*(1.0-smoothstep(0.023,0.16,abs(altitude+0.035)));
	color = mix(color,vec3(0.87,0.88,0.87),layer*0.54);
	vec3 white_cloud = mix(vec3(0.54,0.66,0.80),vec3(0.97,0.93,0.83),smoothstep(0.52,0.75,cloud));
	vec3 atmosphere = mix(color,white_cloud,coverage);
	COLOR = mix(atmosphere,texture(cloud_panorama,SKY_COORDS).rgb,0.89);
}
