// Oil paint on a surface: strokes that belong to it, light in steps, shade that is a colour.
// Strokes run down walls and along the way of the player on the ground. Each one has its own tone and its own idea of
// where shade begins, so the edge of the light is made of strokes.
render_mode ambient_light_disabled, specular_disabled;

uniform vec4 base : source_color = vec4(1.0);
#ifdef SCULPTED
uniform sampler2D picture : source_color, hint_default_white, repeat_enable, filter_linear_mipmap_anisotropic;
#endif
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap_anisotropic, hint_default_white;
// Metres covered by the stroke picture.
uniform float stroke_size = 4.0;
uniform float tone_range = 0.34;
uniform float hue_range = 0.10;
uniform float relief = 0.16;
// Figures: a painted light along the edge away from the viewer.
uniform float rim = 0.0;
// Buildings: darker towards the ground.
uniform float grime = 0.0;
// Figures: how much of their own colour shines through the shade.
uniform float fill = 0.0;
uniform vec4 glow : source_color = vec4(0.0);
uniform float glow_energy = 0.0;

// The scheme of the place (PaintScheme).
global uniform vec4 paint_shade : source_color;
global uniform vec4 paint_rim : source_color;

// Another place on the picture for every copy of a thing.
instance uniform float stroke_seed = 0.0;
// 1 paints the whole body paper white: hit confirmation.
instance uniform float hit_flash : hint_range(0.0, 1.0) = 0.0;

varying vec3 rest;
varying vec3 rest_normal;
varying float height;
varying vec4 stroke;

void vertex() {
#ifndef SCULPTED
    // MeshKit writes colours as on the screen.
    COLOR.rgb = mix(COLOR.rgb / 12.92, pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), step(0.04045, COLOR.rgb));
#endif
    vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    rest = VERTEX * size;
    rest_normal = NORMAL;
    height = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y;
}

void fragment() {
#ifdef SCULPTED
    // The body is bent by bones, so the strokes ride on its own coordinates.
    stroke = texture(strokes, UV * 4.0 / stroke_size + stroke_seed);
    vec3 paint = base.rgb * COLOR.rgb * texture(picture, UV).rgb;
#else
    // The side of the thing decides which way the strokes run. Bristles make the border between two sides ragged.
    vec3 place = rest / stroke_size + vec3(0.37, 0.71, 0.13) * stroke_seed;
    vec3 weight = pow(abs(normalize(rest_normal)), vec3(5.0));
    // Most pixels lie on one side only, and one look at the picture is enough for them.
    vec3 across = dFdx(place);
    vec3 down = dFdy(place);
    float least = max(weight.x, max(weight.y, weight.z)) * 0.12;
    vec4 side = weight.x < least ? vec4(0.0) : textureGrad(strokes, place.yz, across.yz, down.yz);
    vec4 top = weight.y < least ? vec4(0.0) : textureGrad(strokes, place.zx, across.zx, down.zx);
    vec4 front = weight.z < least ? vec4(0.0) : textureGrad(strokes, place.yx + vec2(0.0, 0.5), across.yx, down.yx);
    weight *= vec3(side.b, top.b, front.b) + 0.25;
    float most = max(weight.x, max(weight.y, weight.z));
    weight = smoothstep(most * 0.8, most, weight);
    stroke = (side * weight.x + top * weight.y + front * weight.z) / (weight.x + weight.y + weight.z);

    vec3 paint = base.rgb * COLOR.rgb;
#endif
    float strength = dot(paint, vec3(0.3, 0.6, 0.1));
    paint *= 1.0 + (stroke.r - 0.5) * tone_range * 2.0;
    paint += vec3(1.0, 0.15, -0.9) * (stroke.g - 0.5) * hue_range * strength;
    paint *= 1.0 + (stroke.b - 0.5) * relief;
    paint *= mix(1.0 - relief, 1.0, stroke.a);
    float ground = 1.0 - smoothstep(0.0, 2.6, height + (stroke.r - 0.5) * 1.4);
    paint *= 1.0 - grime * ground;
    paint = max(paint, vec3(0.0));
    ALBEDO = mix(paint, vec3(0.0), hit_flash);

    // Shade: the colour of the place with some of the thing's own colour, lighter where the sky reaches it.
    vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
    float sky = step(0.35, up.y + (stroke.r - 0.5) * 0.5);
    vec3 shade = paint * paint_shade.rgb * 3.2 + paint_shade.rgb * mix(0.10, 0.26, stroke.r);
    shade *= mix(0.72, 1.0, sky);
    float facing = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
    // Only where the sky reaches it, or the light would eat the ink line all the way round.
    float edge = step(0.62, 1.0 - facing + (stroke.r - 0.5) * 0.3) * step(0.3, up.y + (stroke.b - 0.5) * 0.3) * rim;
    shade += paint_rim.rgb * edge * (0.2 + strength * 0.6);
    // A little light of its own, without the colour of the place: nobody gets lost in the shade.
    shade += paint * fill;
    shade += glow.rgb * glow_energy * mix(0.75, 1.15, stroke.r);
    EMISSION = mix(shade, vec3(0.90, 0.80, 0.60), hit_flash);
}

void light() {
    float ragged = (stroke.r - 0.5) * 0.34 + (stroke.b - 0.5) * 0.12;
    float facing = dot(NORMAL, LIGHT) + ragged;
    float amount;
    if (LIGHT_IS_DIRECTIONAL) {
        amount = smoothstep(0.10, 0.16, facing) * 0.62 + smoothstep(0.58, 0.64, facing) * 0.38;
        amount *= smoothstep(0.42, 0.58, ATTENUATION + ragged * 0.5);
    } else {
        // Lamps reach out in rings of paint.
        float near = ATTENUATION * smoothstep(-0.15, 0.05, facing);
        amount = near * 0.35 + 0.65 * floor(near * 3.0 + 0.5 + ragged * 1.6) / 3.0;
        amount = max(amount, 0.0);
    }
    DIFFUSE_LIGHT += amount * LIGHT_COLOR / PI;
}
