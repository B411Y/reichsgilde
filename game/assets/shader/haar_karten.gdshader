// Haarkarten im lokalen Kopfraum. Die gebackene Animation liefert die Farbe über COLOR.
shader_type spatial;
render_mode cull_disabled, alpha_to_coverage;
uniform sampler2D muster : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 haarton : source_color = vec4(1.0);
uniform int zahl = 0;
uniform vec4 anfang[3];
uniform vec3 ende[3];
// P4 bleibt aus. Noch keine Geschwindigkeitsübergabe aus der Gangphase.
uniform vec3 nachlauf = vec3(0.0);

void vertex() {
    float gewicht = smoothstep(0.04, 0.18, -VERTEX.y);
    VERTEX += nachlauf * gewicht;
    for (int i = 0; i < zahl; i++) {
        vec3 a = anfang[i].xyz;
        vec3 ab = ende[i] - a;
        vec3 lot = a + ab * clamp(dot(VERTEX - a, ab) / max(dot(ab, ab), 1e-10), 0.0, 1.0);
        vec3 d = VERTEX - lot;
        float r = anfang[i].w + 0.003;
        if (length(d) < r) {
            VERTEX = lot + r * (length(d) < 1e-7 ? vec3(0.0,0.0,-1.0) : normalize(d));
        }
    }
}

void fragment() {
    vec4 strich = texture(muster, UV);
    ALBEDO = COLOR.rgb * haarton.rgb * strich.rgb;
    ALPHA = strich.a;
    ALPHA_SCISSOR_THRESHOLD = 0.29;
    ALPHA_ANTIALIASING_EDGE = 0.21;
    ALPHA_TEXTURE_COORDINATE = UV * vec2(textureSize(muster, 0));
    ROUGHNESS = 0.86;
    SPECULAR = 0.18;
}
