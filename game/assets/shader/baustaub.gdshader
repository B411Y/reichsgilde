shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
varying vec3 ort;
void vertex() {
    float phase = TIME * 1.6 + MODEL_MATRIX[3].x * 4.7 + MODEL_MATRIX[3].z;
    VERTEX *= 0.84 + 0.16 * sin(phase);
    VERTEX.y += 0.32 * sin(phase * 1.34);
    ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    float flocke = 0.68 + 0.19 * sin(ort.x * 6.0 - TIME) + 0.13 * sin(ort.z * 7.0 + TIME);
    ALBEDO = vec3(0.46, 0.33, 0.20);
    ALPHA = 0.55 * flocke * pow(max(dot(NORMAL, VIEW), 0.0), 1.7);
}
