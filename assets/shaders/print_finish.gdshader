// The last coat over the 3D picture, under the interface: melts it into dabs (Kuwahara, high tier only), then grades it
// and prints it on canvas. The canvas does not move, so a still picture stays still.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_nearest;
uniform sampler2D canvas_grain : repeat_enable, filter_linear, hint_default_white;
uniform bool melts = true;
uniform float grain = 0.16;
uniform float vignette = 0.32;
uniform vec4 vignette_colour : source_color = vec4(0.0784, 0.0627, 0.1020, 1.0);
// Alarm red round the edge when the sister is hurt, petrol while time runs slowly.
uniform vec4 edge_colour : source_color = vec4(1.0, 0.31, 0.243, 1.0);
uniform float edge_amount : hint_range(0.0, 1.0) = 0.0;
uniform vec4 tint_colour : source_color = vec4(0.35, 0.62, 0.78, 1.0);
uniform float tint_amount : hint_range(0.0, 1.0) = 0.0;

// The biggest moments, for a few frames: 1 is ink on paper, 2 is ink on one flat colour.
uniform int beat = 0;
uniform vec4 beat_paper : source_color = vec4(0.953, 0.902, 0.784, 1.0);
uniform vec4 beat_colour : source_color = vec4(1.0, 0.60, 0.235, 1.0);

const int RADIUS = 3;

// The mean of one quarter of the neighbourhood, and how restless it is.
vec4 quarter(ivec2 middle, ivec2 way, ivec2 last) {
    vec3 sum = vec3(0.0);
    vec3 squares = vec3(0.0);
    for (int y = 0; y <= RADIUS; y++) {
        for (int x = 0; x <= RADIUS; x++) {
            vec3 c = texelFetch(screen, clamp(middle + ivec2(x, y) * way, ivec2(0), last), 0).rgb;
            sum += c;
            squares += c * c;
        }
    }
    float count = float((RADIUS + 1) * (RADIUS + 1));
    vec3 mean = sum / count;
    vec3 spread = abs(squares / count - mean * mean);
    return vec4(mean, spread.r + spread.g + spread.b);
}

void fragment() {
    ivec2 size = textureSize(screen, 0);
    ivec2 pixel = ivec2(SCREEN_UV * vec2(size));
    vec3 colour = texelFetch(screen, pixel, 0).rgb;
    if (melts) {
        ivec2 last = size - ivec2(1);
        vec4 best = quarter(pixel, ivec2(1, 1), last);
        vec4 other = quarter(pixel, ivec2(-1, 1), last);
        best = other.a < best.a ? other : best;
        other = quarter(pixel, ivec2(1, -1), last);
        best = other.a < best.a ? other : best;
        other = quarter(pixel, ivec2(-1, -1), last);
        best = other.a < best.a ? other : best;
        colour = best.rgb;
    }

    float weave = texture(canvas_grain, SCREEN_UV * vec2(float(size.x) / float(size.y), 1.0) * 2.1).r - 0.5;
    float light = dot(colour, vec3(0.3, 0.6, 0.1));
    colour = mix(vec3(light), colour, 1.2);
    colour *= 1.0 + weave * grain * 2.0;
    vec2 away = SCREEN_UV - 0.5;
    float corner = smoothstep(0.22, 0.62, dot(away, away) * 1.35 + weave * 0.08);
    colour = mix(colour, vignette_colour.rgb * (0.5 + light), corner * vignette);
    colour = mix(colour, light * tint_colour.rgb * 1.5, tint_amount * 0.55);
    // A torn stripe along the border, a sixth of the picture: the fight stays in view.
    vec2 inward = (0.5 - abs(away)) * vec2(float(size.x) / float(size.y), 1.0);
    float rim = 1.0 - smoothstep(0.015, 0.09, min(inward.x, inward.y) + weave * 0.07);
    colour = mix(colour, edge_colour.rgb, rim * edge_amount);
    if (beat > 0) {
        // Ink where it is darker than round about, like a quick drawing, so that a night street is not one black sheet.
        float around = 0.0;
        for (int number = 0; number < 8; number++) {
            float turn = float(number) * 0.7854;
            vec2 reach = vec2(cos(turn), sin(turn)) * float(size.y) * (number % 2 == 0 ? 0.008 : 0.02);
            around += dot(texelFetch(screen, clamp(pixel + ivec2(reach), ivec2(0), size - ivec2(1)), 0).rgb, vec3(0.3, 0.6, 0.1)) / 8.0;
        }

        float drawn = smoothstep(-0.03, 0.0, light - around + weave * 0.03) * smoothstep(0.05, 0.09, light);
        vec3 sheet = beat == 1 ? beat_paper.rgb : beat_colour.rgb;
        colour = mix(vignette_colour.rgb, sheet, drawn) * (1.0 + weave * grain);
    }

    COLOR = vec4(colour, 1.0);
}
