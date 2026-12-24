// Meters and hold rings: one pull of a brush that is wet as far as `amount`, with an ink line round it.
shader_type canvas_item;

uniform float amount : hint_range(0.0, 1.0) = 0.0;
uniform bool is_ring = false;
uniform vec4 wet : source_color = vec4(0.718, 0.941, 0.227, 1.0);
uniform vec4 dry : source_color = vec4(0.17, 0.15, 0.21, 0.88);
uniform vec4 ink : source_color = vec4(0.078, 0.063, 0.102, 1.0);
// Pixels of the picture that the line is wide.
uniform float line = 6.0;

void fragment() {
    vec4 mark = texture(TEXTURE, UV);
    vec2 reach = TEXTURE_PIXEL_SIZE * line;
    float near = mark.a;
    for (int number = 0; number < 8; number++) {
        float turn = float(number) * 0.7854;
        near = max(near, texture(TEXTURE, UV + vec2(cos(turn), sin(turn)) * reach).a);
    }

    // Clockwise from the top, or from the left. The hairs of the brush make the end ragged.
    float way = is_ring ? fract(atan(UV.x - 0.5, 0.5 - UV.y) / 6.2832) : UV.x;
    float ragged = (mark.r - 0.8) * (is_ring ? 0.05 : 0.07);
    float is_wet = amount >= 1.0 ? 1.0 : (amount <= 0.0 ? 0.0 : step(way, amount + ragged));
    vec4 paint = mix(dry, vec4(wet.rgb * (0.35 + 0.75 * mark.r), 1.0), is_wet);
    COLOR = vec4(mix(ink.rgb, paint.rgb, mark.a), max(mark.a * paint.a, (1.0 - mark.a) * near) * COLOR.a);
}
