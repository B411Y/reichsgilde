shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
uniform float nacht = 0.0;
uniform vec2 dichte = vec2(1.0);
instance uniform bool wandernd = false;
varying vec3 ort;
void vertex() {
    float versatz = MODEL_MATRIX[3].x * 4.7 + MODEL_MATRIX[3].z;
    float phase = TIME * 1.6 + versatz;
    VERTEX *= 0.84 + 0.16 * sin(phase);
    VERTEX.y += 0.32 * sin(phase * 1.34);
    if (wandernd) {
        VERTEX.x += 0.72 * sin(TIME * 0.91 + versatz);
        VERTEX.z += 0.54 * cos(TIME * 1.13 + versatz * 2.3);
    }
    ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    float flocke = 0.68 + 0.19 * sin(ort.x * 6.0 - TIME) + 0.13 * sin(ort.z * 7.0 + TIME);
    ALBEDO = mix(vec3(0.46, 0.33, 0.20), vec3(0.075, 0.078, 0.092), nacht);
    float deckung = wandernd ? 0.76 * dichte.x : 0.55 * dichte.y;
    ALPHA = deckung * flocke * pow(max(dot(NORMAL, VIEW), 0.0), 1.7);
}
