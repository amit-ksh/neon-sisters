// A cell of the effect sheet. Its channels are orders, not a picture: R tone, G hot middle, B ink line, A shape.
// COLOR = paint and number of the cell, INSTANCE_CUSTOM = colour of the middle (both as on the screen).
uniform sampler2D sheet : repeat_disable, filter_linear_mipmap;
uniform vec4 ink : source_color;

varying flat vec3 body;
varying flat vec3 middle;

vec3 to_light(vec3 colour) {
    return pow(colour, vec3(2.2));
}

void vertex() {
    float cell = floor(COLOR.a + 0.5);
    UV = (vec2(mod(cell, 8.0), floor(cell / 8.0)) + UV) / 8.0;
    body = to_light(COLOR.rgb);
    middle = to_light(INSTANCE_CUSTOM.rgb);
}

void fragment() {
    vec4 orders = texture(sheet, UV);
    vec3 colour = body * mix(0.66, 1.34, orders.r);
    colour = mix(colour, middle, orders.g);
    ALBEDO = mix(colour, ink.rgb, orders.b);
    ALPHA = orders.a;
}
