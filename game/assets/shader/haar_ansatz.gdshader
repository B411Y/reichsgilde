// Blender-Material „Fasern auf Kopfhaut“. Rot deckt, Grün schattiert die Fasern.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;
uniform sampler2D ansatz : filter_linear, repeat_disable;
uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);
uniform bool auf_skalp = false;

void vertex() {
    if (auf_skalp) {
        // Im Spiel trägt das separate Skalpnetz die UV. Im Editor bleibt der Hautpass bündig.
        NORMAL = normalize(VERTEX - vec3(0.0, 0.036, 0.01));
        VERTEX += NORMAL * 0.001;
    }
}

void fragment() {
    vec2 maske = texture(ansatz, UV).rg;
    if (maske.r < 0.01) { discard; }
    vec3 farbe = haarfarbe.rgb;
    if (auf_skalp) { farbe *= COLOR.rgb; }
    ALBEDO = farbe * mix(0.36, 0.94, maske.g);
    ALPHA = 0.98 * maske.r;
    ROUGHNESS = 0.91;
    SPECULAR = 0.10;
}
