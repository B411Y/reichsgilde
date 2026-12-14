shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

// Ein Streifen pro Docht. Lokale Maße in Metern, Fußpunkt am Anker.
// Die Breite zeigt zur Kamera. Die Höhe folgt der Kerze auch bei geneigtem Blick.
varying vec2 ort;
varying float phase;

void vertex() {
    ort = VERTEX.xy;
    phase = dot(MODEL_MATRIX[3].xz, vec2(3.71, 2.43));
    vec4 mitte = MODELVIEW_MATRIX * vec4(0.0, VERTEX.y, 0.0, 1.0);
    mitte.x += VERTEX.x * length(MODEL_MATRIX[0].xyz);
    POSITION = PROJECTION_MATRIX * mitte;
}

void fragment() {
    float x = ort.x;
    float y = ort.y;
    float t = TIME + phase;
    float pixel = clamp(fwidth(x), 0.0004, 0.045);

    // Heller Kern, bernsteinfarbener Saum und ein schwacher Hof auch ohne Bloom.
    float puls = 0.65 * sin(7.0*t) + 0.35 * sin(13.0*t + phase);
    float h = clamp(y / (0.092 + 0.007*puls), 0.0, 1.0);
    float knick = h*h * (0.005*sin(4.0*t) + 0.003*puls);
    float breite = 0.021 * sqrt(max(0.0, 4.0*h*(1.0-h))) * (1.0 - 0.62*h);
    float rand = abs(x-knick) - breite;
    float feuer = (1.0 - smoothstep(-0.55*pixel, 0.55*pixel, rand))
        * smoothstep(0.0, 0.05, h) * (1.0 - smoothstep(0.9, 1.0, h));
    vec2 abstand = vec2(x, y-0.041) / vec2(0.071, 0.085);
    float hof = 0.23 * pow(max(0.0, 1.0-length(abstand)), 2.0);
    vec3 glut = mix(vec3(2.6, 0.59, 0.055), vec3(5.5, 3.9, 1.45),
        (1.0-smoothstep(0.28, 0.85, h)) * (1.0-smoothstep(0.003, 0.015, abs(x-knick))));

    // Eine langsame Welle läuft nach oben. Der Faden verliert sich nach 28 cm.
    float s = clamp((y-0.077)/0.28, 0.0, 1.0);
    float welle = 8.0*s - 1.8*TIME + phase;
    float drift = (0.004+0.020*s)*sin(welle) + 0.011*s*sin(1.7*welle+phase);
    float radius = 0.004 + 0.009*s;
    float rauch = 0.085 * smoothstep(0.0, 0.13, s) * (1.0-smoothstep(0.16, 1.0, s))
        * (1.0-smoothstep(0.0, radius + pixel*0.5, abs(x-drift))) * min(1.0, radius/pixel);
    float licht = feuer + (1.0-feuer)*hof;
    // unshaded: Godot gibt nur ALBEDO aus (EMISSION blieb schwarz, die Flamme war im Spiel eine dunkle Silhouette)
    ALBEDO = (licht * glut * (1.0+0.06*puls) + rauch * vec3(0.48, 0.43, 0.37))
        / max(licht+rauch, 0.0001);
    ALPHA = min(1.0, licht+rauch);
}
