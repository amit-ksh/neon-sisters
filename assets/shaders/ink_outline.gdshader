// The ink line: the thing again, blown up a little and seen from inside. The width is in pixels of a 1080 picture and
// wobbles along the line like a brush pen. MeshKit writes smooth normals to CUSTOM0, so the line never tears open.
shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;

// Always set from outside: Godot does not convert a default colour written here.
uniform vec4 ink : source_color;
uniform float width = 3.0;
// The line never gets thicker than this in the world, so far things are not all line.
uniform float widest = 0.045;

void vertex() {
    // Not in the shadow map, whose lens is flat.
    bool is_picture = PROJECTION_MATRIX[3][3] < 0.5;
    vec3 out_way = dot(CUSTOM0.xyz, CUSTOM0.xyz) > 0.25 ? CUSTOM0.xyz : NORMAL;
    vec4 middle = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
    vec3 view_way = normalize(MODELVIEW_NORMAL_MATRIX * out_way);
    // Vulkan turns the picture upside down, so the scale of its height is negative.
    float metres_per_pixel = -middle.z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * 1080.0);
    float pen = 0.72 + 0.4 * sin(VERTEX.x * 5.3 + VERTEX.y * 7.1 + sin(VERTEX.z * 6.1) * 1.7);
    float line = is_picture ? min(width * pen * metres_per_pixel, widest) : 0.0;
    middle.xyz += view_way * line;
    POSITION = PROJECTION_MATRIX * middle;
}

void fragment() {
    ALBEDO = ink.rgb;
}
