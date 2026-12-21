// Kölner Hochfenster, Außenansicht. UV2 ist je Scheibe normiert (FensterKennungen).
// Das Glas bleibt fest, nur die Pfeiler und die Gewölberippen folgen dem Blick.
shader_type spatial;
render_mode cull_disabled;

uniform float dunkel = 0.0;
uniform bool messe = false;
varying vec2 scheibe;

void vertex() {
    scheibe = vec2(UV2.x - 2.0 * floor(UV2.x * 0.5 + 0.01), UV2.y);
}

// Signierter Abstand zum nächsten Pfeiler und zum Spitzbogen darüber.
// Jeder Bogen besteht aus zwei Kreisbögen mit versetzten Mittelpunkten.
float arkade(vec2 p, float breite, float ansatz) {
    float x = abs(fract(p.x / breite + 0.5) - 0.5) * breite;
    float r = breite * 0.78;
    return r - length(vec2(x + breite * 0.28, max(0.0, p.y - ansatz)));
}

vec3 schiff(vec2 p, vec2 strahl) {
    // Jenseits des Seitenschiffs fällt Licht durch die gegenüberliegenden Fenster.
    vec2 fern = p + strahl * 4.9;
    float offen = smoothstep(0.04, 0.21, arkade(fern, 1.65, 7.9));
    vec3 licht = mix(vec3(0.31, 0.43, 0.54), vec3(0.23, 0.094, 0.034), dunkel);
    vec3 raum = licht * (0.28 + 0.72 * offen);
    for (int i = 1; i >= 0; i--) {
        float tiefe = float(i);
        vec2 q = p + strahl * (1.05 + 1.95 * tiefe);
        float b = 2.40;
        float achse = q.x + 0.34 + 0.42 * tiefe;
        float abstand = arkade(vec2(achse, q.y), b, 7.45 - tiefe * 0.6);
        float fuss = abs(q.y - 7.45 + tiefe * 0.6);
        float profil = abs(abstand - 0.06);
        float rand = 0.14 + 0.075 * (1.0 - smoothstep(0.06, 0.14, fuss));
        float aa = clamp(fwidth(abstand), 0.015, 0.14);
        float stein = 1.0 - smoothstep(rand - aa, rand + aa, abstand);
        float rippe = 1.0 - smoothstep(0.02, 0.065 + aa, profil);
        vec3 kalk = vec3(0.019, 0.016, 0.024) + vec3(0.16, 0.11, 0.059) * rippe;
        raum = mix(raum, kalk * (1.0 + tiefe * 0.38), stein);

        // Kleine Flammen und ihr breiter Hof an den Pfeilerfüßen.
        vec2 kerze = vec2((fract(achse / b) - 0.5) * b + 0.27, q.y - 1.65 - tiefe * 0.65);
        float d = length(kerze * vec2(1.0, 0.58));
        float schein = 0.26 / (1.0 + 14.0 * d * d) + 1.4 * (1.0 - smoothstep(0.026, 0.078 + aa, d));
        raum += vec3(1.0, 0.395, 0.065) * schein * mix(0.55, 1.65, dunkel);
    }
    return raum;
}

void fragment() {
    // Die hohen Fenster der GLB reichen von 15,3 bis 26,6 m. Für diese Höhe
    // reicht der für Wohnfenster gepackte Farbkanal (maximal 2 m) nicht aus.
    vec2 p = (scheibe - vec2(0.5, 0.0)) * vec2(1.26, 11.3);
    vec3 oben = VIEW_MATRIX[1].xyz;
    vec3 rechts = cross(oben, NORMAL);
    vec2 strahl = -vec2(dot(VIEW, rechts), dot(VIEW, oben)) / max(0.28, abs(dot(VIEW, NORMAL)));
    vec3 innen = schiff(p, clamp(strahl, vec2(-1.6), vec2(1.6)) * vec2(0.84, 0.52));

    // Rauten in Bleiruten, rubinrote Vierpässe und ein schmaler goldener Saum.
    vec2 feld = vec2(abs(p.x), abs(mod(p.y + 0.12, 1.84) - 0.92));
    float blatt = min(length(feld - vec2(0.18, 0.0)), length(feld - vec2(0.0, 0.18)));
    float band = abs(feld.x - 0.48);
    float aa = clamp(fwidth(p.x) + fwidth(p.y), 0.015, 0.15);
    vec3 glas = mix(vec3(0.18, 0.53, 0.89), vec3(0.23, 0.72, 0.61), COLOR.r);
    glas = mix(glas, vec3(0.90, 0.13, 0.10), 1.0 - smoothstep(0.135, 0.155 + aa, blatt));
    float gold = min(band, length(feld) * 0.55);
    glas = mix(glas, vec3(1.0, 0.63, 0.13), 1.0 - smoothstep(0.036, 0.054 + aa, gold));
    vec2 gitter = abs(fract(vec2(p.x + p.y * 0.56, p.x - p.y * 0.56) / 0.48) - 0.5);
    float fuge = min(0.48 * min(gitter.x, gitter.y), abs(blatt - 0.155));
    float blei = 1.0 - smoothstep(0.006, 0.018 + aa * 0.52, fuge);
    float durchlass = 1.0 - 0.82 * blei * (1.0 - smoothstep(0.04, 0.15, aa));
    ALBEDO = glas * (0.12 * durchlass);
    ROUGHNESS = 0.38;
    EMISSION = (innen * (0.25 + 1.5 * glas) + glas * 0.036) * durchlass * (messe ? 1.0 + 1.4 * dunkel : 1.0);
}
