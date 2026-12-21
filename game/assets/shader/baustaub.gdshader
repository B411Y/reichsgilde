shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
uniform float nacht = 0.0;
uniform vec2 dichte = vec2(1.0);
uniform float decke = -1000.0;
// 1 zur Arbeitszeit: dichte Staubdecke, sonst nur der leichte Dunst.
uniform float arbeit = 0.0;
instance uniform bool wandernd = false;
// Negativ für die kleinen, an den Schnitt gebundenen Wolken.
instance uniform float puff = -1.0;
varying vec3 ort;

void vertex() {
    float versatz = MODEL_MATRIX[3].x * 4.7 + MODEL_MATRIX[3].z;
    float phase = TIME * 1.6 + versatz;
    if (puff < 0.0) {
        VERTEX *= 0.88 + 0.12 * sin(phase);
        VERTEX.y += 0.29 * sin(phase * 1.34);
        if (wandernd) {
            VERTEX.x += 0.6 * sin(TIME * 0.91 + versatz);
            VERTEX.z += 0.5 * cos(TIME * 1.13 + versatz * 2.3);
        }
    }
    ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float flocke = puff >= 0.0
        ? 0.80 + 0.12 * sin(ort.x * 2.1 + ort.y * 1.7 - TIME * 0.6) + 0.08 * sin(ort.z * 2.5 + TIME * 0.5)
        : 0.70 + 0.18 * sin(ort.x * 5.0 + ort.y * 3.0 - TIME) + 0.12 * sin(ort.z * 6.0 + TIME);
    ALBEDO = mix(vec3(0.60, 0.46, 0.31), vec3(0.048, 0.052, 0.064), sqrt(nacht));
    float deckung = puff >= 0.0 ? 1.0 * puff : (wandernd ? mix(0.48, 0.74, arbeit) * dichte.x : mix(0.38, 0.56, arbeit) * dichte.y);
    float saum = max(dot(NORMAL, VIEW), 0.0);
    // Unter der Deckfläche weich ausblenden, damit sie keine harte runde Kante in die Kugel schneidet.
    // Breite Rampe: Eine schmale Rampe zeichnet die Kante der Kugel als runde Scheibe ins Deck.
    float ueber = smoothstep(decke, decke + (puff >= 0.0 ? 1.0 : 1.1), ort.y);
    ALPHA = deckung * flocke * pow(saum, puff >= 0.0 ? 2.2 : 1.8) * ueber * (1.0 - 0.46 * nacht);
}
