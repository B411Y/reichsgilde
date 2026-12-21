shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
// Staubwolken der Baustelle. Jede Wolke entsteht oben an der Bauhöhe und bleibt dann
// an ihrer Höhe (Bahn in BauStaub.cs). Der Staub ist Dunst, kein festes Dach.
uniform float nacht = 0.0;
// Nimmt den Staub am fertigen Dach zurück (x); y bleibt für den Aufruf aus C# frei.
uniform vec2 dichte = vec2(1.0);
// Deckung der einzelnen Wolke (0 bis 1) und Höhe der Schnittfläche bei ihrer Entstehung.
instance uniform float puff = 0.0;
// Gelände unter der Baustelle, aktuelle Schnittfläche (Deck), Grundfläche (Mitte x, z, halbe Maße) und Drehung des Hauses.
uniform float grund = -1000.0;
uniform float decke = -1000.0;
uniform vec4 flaeche = vec4(0.0, 0.0, 1.0, 1.0);
uniform float drehung = 0.0;
varying vec3 ort;

void vertex() {
    ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    // Sehr flache, langsame Wellung ohne Gittermuster.
    float flocke = 0.86 + 0.08 * sin(ort.x * 1.3 + ort.z * 0.9 - TIME * 0.4) + 0.06 * sin(ort.y * 1.1 + ort.z * 1.7 + TIME * 0.3);
    ALBEDO = mix(vec3(0.60, 0.46, 0.31), vec3(0.048, 0.052, 0.064), sqrt(nacht));
    float saum = max(dot(NORMAL, VIEW), 0.0);
    // Wo die Kugel in Gelände oder Deck schneidet, weich ausblenden. Sonst zeichnet die Schnittkante runde Ränder.
    float ueber = smoothstep(grund, grund + 0.9, ort.y);
    vec2 d = ort.xz - flaeche.xy;
    vec2 l = vec2(cos(drehung) * d.x - sin(drehung) * d.y, sin(drehung) * d.x + cos(drehung) * d.y);
    float innen = (1.0 - smoothstep(0.9, 1.15, abs(l.x) / flaeche.z)) * (1.0 - smoothstep(0.9, 1.15, abs(l.y) / flaeche.w));
    ueber *= mix(1.0, smoothstep(decke, decke + 1.0, ort.y), innen);
    ALPHA = 1.0 * puff * dichte.x * flocke * pow(saum, 2.6) * ueber * (1.0 - 0.46 * nacht);
}
