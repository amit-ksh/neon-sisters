// The painted face of a sister: one of four drawings from her sheet on a curved patch in front of the head. Nothing but
// the features is drawn, the skin is the head behind it.
shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, depth_draw_never;

uniform sampler2D sheet : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
// Which drawing: 0 calm, 1 grin, 2 shout, 3 hurt.
uniform int drawing = 0;

global uniform vec4 paint_shade : source_color;

void fragment() {
    vec2 cell = vec2(float(drawing % 2), float(drawing / 2));
    // Half a pixel stays away from the drawing beside it.
    vec4 paint = texture(sheet, (clamp(UV, vec2(0.002), vec2(0.998)) + cell) * 0.5);
    ALBEDO = paint.rgb;
    ALPHA = paint.a;
    EMISSION = paint.rgb * (paint_shade.rgb * 2.6 + 0.10);
}

void light() {
    float facing = dot(NORMAL, LIGHT);
    float amount = LIGHT_IS_DIRECTIONAL
        ? (smoothstep(0.10, 0.16, facing) * 0.62 + smoothstep(0.58, 0.64, facing) * 0.38) * smoothstep(0.42, 0.58, ATTENUATION)
        : ATTENUATION * smoothstep(-0.15, 0.05, facing);
    DIFFUSE_LIGHT += amount * LIGHT_COLOR / PI;
}
