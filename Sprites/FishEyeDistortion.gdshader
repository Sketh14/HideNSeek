shader_type canvas_item;

uniform vec2 center = vec2(0.5);
uniform float power: hint_range(0.1, 10.0, 0.001) = 1.0;
uniform float radius: hint_range(0.0, 1.5, 0.001) = 0.1;
uniform float warp_power:hint_range(1.0, 10.0, 1.0) = 1.0;

void fragment() {
	vec2 uv = UV;
	vec2 resolution = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 aspect_uv = uv;
	aspect_uv.x *= resolution.x / resolution.y;
	
	vec2 eye_uv = center;
	eye_uv.x *= resolution.x / resolution.y;
	
	float dist = distance(eye_uv, aspect_uv);
	//float warp = pow(dist / radius, 5.0);
	float warp = clamp(0.5 - pow(dist / radius, warp_power), 0.0, 1.0);
	float mag_factor = pow(warp, 1.0 / power);
	
	if (dist < radius){
		uv += mag_factor * (center - uv);
	}
	COLOR = texture(TEXTURE, uv);
}