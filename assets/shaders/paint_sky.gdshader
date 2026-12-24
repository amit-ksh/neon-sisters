// Two layers of painted clouds over a painted glow at the horizon. The picture holds amounts, the colours come from
// the scheme of the place, so one picture serves all three.
shader_type sky;

uniform sampler2D sky_picture : repeat_enable, filter_linear_mipmap, hint_default_white;
uniform vec4 top : source_color;
uniform vec4 cloud : source_color;
uniform vec4 horizon : source_color;
uniform vec4 warm : source_color;
// Where the glow is strongest, as a share of the way round.
uniform float warm_side = 0.5;

// Turns of the sky since the start. Not TIME, which would make Godot paint the reflections anew in every frame.
global uniform float paint_drift;

void sky() {
    float around = atan(EYEDIR.x, -EYEDIR.z) / TAU + 0.5;
    float up = clamp(asin(clamp(EYEDIR.y, -1.0, 1.0)) / (PI * 0.5), 0.0, 1.0);
    vec2 place = vec2(around, 1.0 - sqrt(up) * 0.96 - 0.02);
    // The seam of the angle must not blur the picture.
    vec2 across = dFdx(place);
    vec2 down = dFdy(place);
    across.x = fract(across.x + 0.5) - 0.5;
    down.x = fract(down.x + 0.5) - 0.5;
    vec4 far = textureGrad(sky_picture, place + vec2(paint_drift, 0.0), across, down);
    vec4 near = textureGrad(sky_picture, vec2(place.x * 2.0 + paint_drift * 3.0, place.y), across * vec2(2.0, 1.0), down * vec2(2.0, 1.0));
    float side = 0.5 + 0.5 * cos((around - warm_side) * TAU);
    float glow = clamp(far.g * (0.55 + 0.6 * side), 0.0, 1.0);
    vec3 colour = mix(top.rgb, cloud.rgb, floor(far.r * 4.0 + 0.5) / 4.0);
    colour = mix(colour, cloud.rgb * 1.25, step(0.62, near.r) * 0.5 * (1.0 - glow));
    colour = mix(colour, mix(horizon.rgb, warm.rgb, side * 0.7), smoothstep(0.1, 0.85, glow + (far.b - 0.5) * 0.35));
    colour *= 0.90 + 0.20 * far.b;
    colour *= mix(0.88, 1.0, far.a);
    COLOR = colour;
}
