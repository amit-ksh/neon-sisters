// Placeholder painterly backdrop: dark gradient, horizontal brush-stroke noise, drifting neon glows, vignette.
shader_type canvas_item;

uniform vec3 top_color : source_color = vec3(0.05, 0.03, 0.10);
uniform vec3 bottom_color : source_color = vec3(0.02, 0.10, 0.11);
uniform vec3 glow_a : source_color = vec3(1.0, 0.25, 0.65);
uniform vec3 glow_b : source_color = vec3(0.15, 0.95, 0.85);
uniform float stroke_strength = 0.08;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

void fragment() {
    vec2 uv = UV;
    vec3 col = mix(top_color, bottom_color, uv.y);
    float strokes = noise(vec2(uv.x * 3.0, uv.y * 40.0)) * 0.6 + noise(vec2(uv.x * 9.0, uv.y * 90.0)) * 0.4;
    col += (strokes - 0.5) * stroke_strength;
    float t = TIME * 0.15;
    col += glow_a * 0.35 * smoothstep(0.45, 0.0, distance(uv, vec2(0.2 + 0.05 * sin(t), 0.75)));
    col += glow_b * 0.25 * smoothstep(0.40, 0.0, distance(uv, vec2(0.85, 0.3 + 0.05 * cos(t * 1.3))));
    col *= 1.0 - 0.55 * pow(distance(uv, vec2(0.5)), 1.6);
    COLOR = vec4(col, 1.0);
}
