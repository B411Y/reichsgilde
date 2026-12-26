// Haar auf der Kopfhaut (tools/modelle/haar_ausarbeiten.py): Rot deckt und läuft am Ansatz in einzelnen Haaren aus, Grün zeichnet die Fasern entlang des Wuchses,
// Blau ist der gemalte weiche Schatten, den die Frisur auf Stirn, Schläfen, Ohren und Nacken wirft.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;
uniform sampler2D ansatz : filter_linear_mipmap, repeat_disable;
uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);
uniform bool auf_skalp = false;
uniform float schatten_staerke : hint_range(0.0, 1.0) = 0.74;
uniform vec3 schattenton = vec3(0.045, 0.017, 0.010);

void vertex() {
    if (auf_skalp) {
        // Im Spiel trägt das separate Skalpnetz die UV. Im Editor bleibt der Hautpass bündig.
        NORMAL = normalize(VERTEX - vec3(0.0, 0.036, 0.01));
        VERTEX += NORMAL * 0.001;
    }
}

void fragment() {
    vec3 maske = texture(ansatz, UV).rgb;
    // Das Skalpnetz der Stadt liegt nur im Haar sicher über der Haut. Dort kein Schatten im Gesicht.
    float dunkel = auf_skalp ? 0.0 : schatten_staerke * smoothstep(0.04, 0.62, maske.b);
    float haar = 0.98 * maske.r;
    float deckt = 1.0 - (1.0 - haar) * (1.0 - dunkel);
    if (deckt < 0.01) { discard; }
    vec3 farbe = haarfarbe.rgb;
    if (auf_skalp) { farbe *= COLOR.rgb; }
    // Unter dichtem Haar liegt der Ansatz im Dunkeln, so wirken Lücken tief und haarig.
    farbe *= mix(0.48, 1.08, maske.g) * mix(1.0, 0.76, auf_skalp ? 0.0 : maske.b);
    ALBEDO = mix(schattenton, farbe, haar / deckt);
    ALPHA = deckt;
    ROUGHNESS = 0.91;
    SPECULAR = 0.10;
    // Wo Haar gemalt ist, zählt das Licht über der Frisur, sonst wären die Lücken schwarze Löcher.
    LIGHT_VERTEX = VERTEX + NORMAL * 0.022 * haar;
}
