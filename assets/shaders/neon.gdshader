// Neon tubes and glowing liquid: a hot core, a coloured edge, and a flicker drawn by hand.
shader_type spatial;
// Light shines through the fog.
render_mode unshaded, fog_disabled;

// Both are always set from outside: Godot does not convert a default colour written here.
uniform vec4 core : source_color;
uniform vec4 body : source_color;
uniform float energy = 1.6;
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap_anisotropic, hint_default_white;
uniform float stroke_size = 3.0;
// Metres a second the paint flows along z, for canals and vats.
uniform float flow = 0.0;
// 0 burns steadily, 1 is a tube about to die.
uniform float flicker : hint_range(0.0, 1.0) = 0.0;

// Seconds, in twelfths: hand-drawn things move twelve times a second.
global uniform float paint_clock;

instance uniform float stroke_seed = 0.0;
instance uniform float hit_flash : hint_range(0.0, 1.0) = 0.0;

varying vec3 rest;
varying vec3 rest_normal;

void vertex() {
    vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    rest = VERTEX * size;
    rest_normal = NORMAL;
}

void fragment() {
    vec2 place = abs(rest_normal.y) > 0.7 ? rest.zx : vec2(rest.y, rest.x + rest.z);
    place = place / stroke_size + stroke_seed * vec2(0.37, 0.71);
    vec4 slow = texture(strokes, place + vec2(paint_clock * flow / stroke_size, 0.0));
    vec4 quick = texture(strokes, place * 1.7 + vec2(paint_clock * flow * 1.9 / stroke_size, 0.31));
    float heat = flow == 0.0
        ? smoothstep(0.45, 0.95, dot(NORMAL, VIEW) + (slow.r - 0.5) * 0.3)
        : step(0.66, slow.r * 0.75 + quick.r * 0.2);
    float tick = floor(paint_clock * 12.0 + stroke_seed * 91.0);
    float chance = fract(sin(tick * 12.9898 + stroke_seed * 78.233) * 43758.5453);
    float alive = 1.0 - flicker * step(0.86, chance) * 0.75;
    vec3 colour = mix(body.rgb * mix(0.6, 1.0, slow.r), core.rgb, heat) * energy * alive;
    ALBEDO = mix(colour, vec3(1.4, 1.3, 1.1), hit_flash);
}
