// TFX-Leitsträhnen als deckende Bänder. Die MSAA-Proben des Kopfeditors glätten den Rand.
shader_type spatial;
render_mode world_vertex_coords, cull_disabled;
uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);
uniform float fiber_radius = 0.00094;
uniform float breite = 1.0;
uniform float k_diffuse = 0.74;
uniform int kopf_art = 1;
uniform float spitzen_ab = 0.7;
uniform sampler2D positions : filter_nearest;
uniform bool kinnanker = false;
uniform bool flaum = false;
uniform sampler2D anker : filter_nearest;
uniform sampler2D formtex : filter_nearest;
uniform float formw[16];
uniform vec3 kinnweg = vec3(0.0);
uniform vec3 ring_mitte = vec3(0.0);
uniform vec3 ring_achse = vec3(0.0);
uniform int zopf_ab = 8192;
uniform vec3 zopf_versatz[20];
uniform int kapsel_zahl = 0;
uniform vec4 kapsel_a[10];
uniform vec4 kapsel_b[10];
uniform bool stab = false;
uniform vec4 stab_winkel[4];
uniform vec3 stab_gelenk[4];
uniform int fest_ab = 8192;
uniform int fest_bis = 8192;
// Zur Prüfung: 1 zeigt das Haar mit seinem weichen Eigenschatten, 0 ohne.
uniform float tiefe_staerke = 1.0;
// Bart: Die Haare gehen an der Haut hell und ohne dunkle Fuge in die gemalte Schicht über.
uniform bool bart = false;
// Bart in Ruheform folgt der Haut (BartMimik.cs): je Strähne der Weg von Wurzel und Spitze, ab dieser Strähne. -1 = steht still.
uniform float einzelton = 0.10; // Hell-Dunkel von Strähne zu Strähne; kurze dichte Haare brauchen mehr, sonst wirken sie wie eine glatte Fläche
uniform bool wange = false; // dünne Haare vor dem Ohr: Licht und Ton wie die Haut darunter
uniform sampler2D mimik : filter_nearest;
uniform int mimik_ab = -1;
uniform bool mimik_fest = false; // Zöpfe: alle Strähnen gehen denselben Weg
varying vec3 farbe;
varying vec3 tangente;
varying vec4 durchlass;
varying vec3 lichtweg; // Versatz, mit dem die Schattenkarte gelesen wird
varying vec3 faser; // Lage quer im Band (0 bis 1), Lage längs, Zufall je Band

vec3 hautdelta(int v) {
    vec3 d = vec3(0.0);
    for (int i = 0; i < 16; i++) {
        if (formw[i] != 0.0) { d += formw[i] * texelFetch(formtex, ivec2(v, i + 1), 0).xyz; }
    }
    return d;
}

vec3 verschiebung(int j, int start) {
    float u = clamp(float(j - 5) * (9.0 / 26.0), 0.0, 9.0);
    int k = min(int(u), 8);
    return mix(zopf_versatz[start + k], zopf_versatz[start + k + 1], u - float(k));
}

vec3 huelle(vec3 p) {
    for (int i = 0; i < kapsel_zahl; i++) {
        vec3 a = kapsel_a[i].xyz;
        vec3 ab = kapsel_b[i].xyz - a;
        vec3 lot = a + ab * clamp(dot(p - a, ab) / max(dot(ab, ab), 1e-10), 0.0, 1.0);
        vec3 d = p - lot;
        float r = kapsel_a[i].w + 0.001;
        float l2 = dot(d, d);
        if (l2 < r*r) { p = lot + r * (l2 < 1e-12 ? vec3(0.0, 0.0, -1.0) : d * inversesqrt(l2)); }
    }
    return p;
}

vec3 richtung(float wert) {
    float x = floor(wert / 4096.0);
    vec2 e = vec2(x, wert - x * 4096.0) / 4095.0 * 2.0 - 1.0;
    vec3 n = vec3(e, 1.0 - abs(e.x) - abs(e.y));
    n.xy -= sign(n.xy) * max(-n.z, 0.0);
    return normalize(n);
}

void vertex() {
    int kennung = int(abs(UV.x) + 0.5) - 1;
    int g = kennung % 8192;
    int j = int(abs(UV.y) + 0.5) - 1;
    float u = float(j) / 31.0;
    vec3 p = VERTEX;
    vec3 t = normalize(NORMAL);
    bool flechte = g >= zopf_ab;
    vec3 kinn = mat3(MODEL_MATRIX) * kinnweg;
    if (mimik_ab >= 0) {
        int i = (mimik_ab + (mimik_fest ? 0 : g)) * 2;
        vec3 d = mix(texelFetch(mimik, ivec2(i % 512, i / 512), 0).xyz, texelFetch(mimik, ivec2(i % 512 + 1, i / 512), 0).xyz, smoothstep(0.1, 1.0, u));
        p += mat3(MODEL_MATRIX) * d;
    }
    if (kinnanker && !flechte && j >= 25) { p += kinn; }
    if (kinnanker && j < (flechte ? 5 : 25)) {
        ivec3 ind = ivec3(texelFetch(anker, ivec2(0, g), 0).xyz);
        vec2 bc = texelFetch(anker, ivec2(1, g), 0).xy;
        vec3 d = hautdelta(ind.x) * (1.0 - bc.x - bc.y) + hautdelta(ind.y) * bc.x + hautdelta(ind.z) * bc.y;
        // Vom individuellen Hautdreieck zum gemeinsamen Kettenansatz.
        p += mix(mat3(MODEL_MATRIX) * d, kinn, smoothstep(1.0, flechte ? 5.0 : 25.0, float(j)));
    }
    if (flechte && j >= 5 && (kinnanker || kopf_art == 4)) {
        if (stab) {
            int nr = (UV.x < 0.0 ? 1 : 0) + (kennung >= 8192 ? 2 : 0);
            vec4 q = stab_winkel[nr];
            vec3 ab = p - stab_gelenk[nr];
            p += 2.0 * cross(q.xyz, cross(q.xyz, ab) + q.w * ab);
            t += 2.0 * cross(q.xyz, cross(q.xyz, t) + q.w * t);
        } else {
            p += kopf_art == 4 ? verschiebung(j, UV.x < 0.0 ? 10 : 0) : kinn;
        }
        if (kopf_art == 4 && j > 5) { p = huelle(p); }
        if (j >= 27 && j <= 29 && dot(ring_achse, ring_achse) > 0.5) {
            // Die drei Querschnitte drehen mit dem Ring. Platz für die Bandbreite
            // lassen, selbst in der vierfach breiten Fernstufe.
            float mass = length(MODEL_MATRIX[0].xyz);
            vec3 d = p - ring_mitte;
            vec3 radial = d - ring_achse * dot(d, ring_achse);
            float frei = (0.0050 - fiber_radius * breite * 0.36) * mass;
            p = ring_mitte + ring_achse * (float(j - 28) * 0.0058 * mass)
                + radial * min(1.0, frei / max(length(radial), 1e-9));
        }
    }
    if ((kopf_art == 2 || kopf_art == 3) && u > spitzen_ab && (g < fest_ab || g >= fest_bis)) {
        vec3 ruhe = p;
        ivec2 groesse = textureSize(positions, 0);
        int gi = g * 32 + j;
        if (groesse.x > 0 && gi >= 0 && gi < groesse.x * groesse.y) {
            vec4 sim = texelFetch(positions, ivec2(gi % groesse.x, gi / groesse.x), 0);
            if (dot(sim.xyz, sim.xyz) > 1e-12 && distance(sim.xyz, p) < 0.5) {
                float anteil = smoothstep(spitzen_ab, spitzen_ab + 0.16, u);
                p = mix(p, sim.xyz, anteil);
                t = normalize(mix(t, richtung(sim.w), anteil));
            }
        }
        // Die Halsöffnung des Editor-Kopfs weitet sich unten zum Schulteransatz.
        // Im Nacken darf die Simulation die eingepasste Lage seitlich verlassen,
        // aber nur 2 mm nach innen ziehen. Freie Spitzen unterhalb bleiben beweglich.
        if (!kinnanker && kapsel_zahl >= 7) {
            float mass = max(length(MODEL_MATRIX[0].xyz), 1e-6);
            vec3 vorne = MODEL_MATRIX[2].xyz / mass;
            vec3 oben = MODEL_MATRIX[1].xyz / mass;
            vec3 rel = (ruhe - MODEL_MATRIX[3].xyz) / mass;
            float tiefe = -dot(rel, oben);
            float nacken = smoothstep(0.018, 0.044, -dot(rel, vorne))
                * smoothstep(0.025, 0.065, tiefe) * (1.0 - smoothstep(0.157, 0.204, tiefe));
            p -= vorne * nacken * max(dot(p - ruhe, vorne) - 0.002 * mass, 0.0);
        }
        p = huelle(p);
        if (flaum) {
            // Die grobe Kinnkapsel reicht an den kurzen Seitenhaaren bis über
            // die Haut. Ihre Korrektur weich einblenden und auf 1,5 mm begrenzen.
            vec3 weg = p - ruhe;
            float grenze = 0.0015 * length(MODEL_MATRIX[0].xyz);
            p = ruhe + weg * min(1.0, grenze / max(length(weg), 1e-9))
                * smoothstep(spitzen_ab, 1.0, u);
        }
    }
    // Unterer Halsrand der Vorschau. Die Kopfnetze weiten sich hier bis
    // zur Schulter. Das gilt auch für die unbewegten Bänder außerhalb des Budgets.
    if (!flechte && kapsel_zahl >= 7 && j > 1) {
        float mass = max(length(MODEL_MATRIX[0].xyz), 1e-6);
        vec3 vorne = MODEL_MATRIX[2].xyz / mass;
        vec3 oben = MODEL_MATRIX[1].xyz / mass;
        vec3 rel = (VERTEX - MODEL_MATRIX[3].xyz) / mass;
        float tiefe = -dot(rel, oben);
        float kragen = smoothstep(0.064, 0.116, tiefe) * (1.0 - smoothstep(0.141, 0.193, tiefe));
        float hinten = smoothstep(0.010, 0.035, -dot(rel, vorne));
        float seite = abs(dot(rel, MODEL_MATRIX[0].xyz / mass));
        float rand = 0.010 + 0.010 * smoothstep(0.008, 0.032, seite);
        p -= vorne * mass * kragen * hinten * rand;
    }
    vec3 blick = PROJECTION_MATRIX[3][3] == 1.0 ? -INV_VIEW_MATRIX[2].xyz : normalize(p - INV_VIEW_MATRIX[3].xyz);
    vec3 quer = cross(t, blick);
    quer = dot(quer, quer) < 1e-8 ? INV_VIEW_MATRIX[0].xyz : normalize(quer);
    float r = fiber_radius * breite * length(MODEL_MATRIX[0].xyz);
    // Breite Wurzeln schließen den Scheitel.
    r *= mix(flaum ? 0.42 : 0.66, 1.0, smoothstep(0.0, 0.15, u)) * (1.0 - 0.50 * u) * (1.0 - 0.93 * smoothstep(0.82, 1.0, u));
    if (!flaum && !kinnanker) { r *= mix(1.0, mix(0.30, 0.62, smoothstep(0.0, 0.4, u)), UV2.y); }
    if (bart) { r *= mix(0.35, 1.0, smoothstep(0.0, 0.35, u)); } // fein aus der Haut, sonst stehen auf der Wange breite Striche
    if (!flaum) {
        // Im kleinen Porträt ist ein Band schmaler als ein Bildpunkt und flimmert. Es wird dort so breit wie ein halber.
        float bildpunkt = (PROJECTION_MATRIX[3][3] == 1.0 ? 1.0 : distance(p, INV_VIEW_MATRIX[3].xyz))
            / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
        r = max(r, min(bildpunkt * 0.5, r * 1.8) * (1.0 - smoothstep(0.90, 1.0, u)));
    }
    float h = fract(float(g) * 0.618034);
    if (flaum) {
        // Zwei feinere Haare je Hautanker. Erst über der Haut auffächern,
        // mit dem Kopf drehen und beide Spitzen weiter der Simulation folgen lassen.
        float winkel = float(g) * 2.399963;
        float seite = sign(UV.x);
        float abstand = mix(0.00055, 0.00115, fract(float(g) * 0.414214));
        p += mat3(MODEL_MATRIX) * vec3(cos(winkel), 0.0, sin(winkel))
            * seite * abstand * smoothstep(0.0, 0.20, u);
        h = fract(h + seite * 0.25);
        r *= mix(0.06, 0.62, smoothstep(0.0, 0.40, u)) * (0.8 + 0.4 * h);
        h = mix(0.5, h, 0.5);
    }
    VERTEX = p + quer * sign(UV.y) * r;
    NORMAL = normalize(cross(quer, t));
    tangente = mat3(VIEW_MATRIX) * t;
    faser = vec3(sign(UV.y) * 0.5 + 0.5, flaum || kinnanker ? -1.0 : u, h);
    // Hell und dunkel in Büscheln, dazu nur wenig Unterschied von Strähne zu Strähne.
    float ton = flaum ? 0.82 + 0.36 * h : mix(wange ? 0.86 : 0.68, wange ? 1.04 : 1.24, UV2.x) * (1.0 - einzelton + 2.0 * einzelton * h);
    farbe = haarfarbe.rgb * ton * mix(bart ? 0.60 : 0.74, bart ? 1.0 : 1.10, smoothstep(0.0, 0.65, u));
    // Netze ohne diese Angabe haben Weiß und bekommen keinen Eigenschatten.
    float tiefe = COLOR.r + COLOR.g + COLOR.b > 2.997 ? 0.0 : tiefe_staerke;
    durchlass = mix(vec4(0.0, 0.0, 0.0, 0.8), vec4(mat3(VIEW_MATRIX) * normalize(MODEL_MATRIX * vec4(1.0, 0.0, 0.0, 0.0)).xyz * (COLOR.r * 2.0 - 1.0)
        + mat3(VIEW_MATRIX) * normalize(MODEL_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz * (COLOR.g * 2.0 - 1.0)
        + mat3(VIEW_MATRIX) * normalize(MODEL_MATRIX * vec4(0.0, 0.0, 1.0, 0.0)).xyz * (COLOR.b * 2.0 - 1.0), COLOR.a), tiefe);
    lichtweg = durchlass.xyz / max(length(durchlass.xyz), 0.05) * 0.028;
    if (bart) {
        // Am Ansatz weist der freie Weg nach oben, dort läge der Bart im Schatten der Nase. Darum vor dem Gesicht und etwas tiefer lesen.
        // Kurze Haare am Mund liegen auf ganzer Länge im Nasenschatten, deshalb reicht der Schattenweg weiter als die Aufhellung.
        float ansatz = 1.0 - smoothstep(0.05, 0.45, u);
        vec3 seite = mat3(MODEL_MATRIX) * vec3(1.0, 0.0, 0.0), vorn = mat3(MODEL_MATRIX) * vec3(0.0, 0.0, 1.0), unten = mat3(MODEL_MATRIX) * vec3(0.0, -1.0, 0.0);
        vec3 ab = p - MODEL_MATRIX[3].xyz;
        vec3 frei = normalize(normalize(seite * dot(ab, seite) + vorn * dot(ab, vorn)) + normalize(vorn) * 0.5 + normalize(unten) * 0.35);
        lichtweg = mix(lichtweg, mat3(VIEW_MATRIX) * frei * (wange ? 0.012 : 0.040), 1.0 - 0.8 * smoothstep(0.45, 1.0, u));
        durchlass.a = mix(durchlass.a, max(durchlass.a, 0.54), ansatz);
        // Haarlicht kennt keine Hautrichtung: auf der Schattenseite der Wange leuchteten die Haare vor dunkler Haut.
        if (wange) { durchlass = vec4(mat3(VIEW_MATRIX) * normalize(seite * dot(ab, seite) + vorn * dot(ab, vorn)) * 0.55, 0.30); }
    }
}

void fragment() {
    float ton = 1.0;
    if (faser.y >= 0.0) {
        // Ein Band trägt drei Haare: jedes mit eigenem Ton, zur Spitze hin laufen sie auseinander.
        float x = faser.x * 3.0 + faser.z * 0.8;
        float nah = clamp(1.4 - fwidth(x), 0.0, 1.0); // aus der Ferne verschwindet die Teilung, statt zu flimmern
        float mitte = abs(fract(x) - 0.5) * 2.0;
        if (mitte > 1.0 - 0.75 * nah * smoothstep(0.45, 1.0, faser.y)) { discard; }
        ton = mix(1.0, (0.84 + 0.32 * fract(sin((floor(x) + faser.z * 61.0) * 12.9898) * 437.585)) * (1.12 - 0.30 * mitte * mitte), nah);
    }
    // Licht, das tiefer durchs Haar geht, wird satter und wärmer.
    ALBEDO = pow(farbe, vec3(1.0 + 0.28 * tiefe_staerke * (1.0 - clamp(1.6 * durchlass.a, 0.0, 1.0)))) * mix(vec3(1.0), vec3(1.05, 1.0, 0.92), tiefe_staerke) * ton;
    ROUGHNESS = 0.82;
    SPECULAR = 0.0; // der Glanz entsteht unten entlang der Faser
    // Tiefe zwischen den Strähnen auch im Umgebungslicht
    AO = mix(1.0, clamp(0.30 + 1.70 * durchlass.a, 0.0, 1.0), tiefe_staerke);
    AO_LIGHT_AFFECT = 0.0;
    // Schattenkarten außerhalb des Haars lesen: Kopf, Hut und Wand verdunkeln es, die eigenen Strähnen machen keine Streifen.
    LIGHT_VERTEX = VERTEX + lichtweg;
}

void light() {
    float l = dot(tangente, LIGHT);
    float h = dot(tangente, normalize(LIGHT + VIEW));
    vec3 licht = LIGHT_COLOR * ATTENUATION / PI;
    float an = clamp(durchlass.a * 0.9 + dot(durchlass.xyz, LIGHT) * 1.25, 0.17, 1.15);
    DIFFUSE_LIGHT += k_diffuse * 1.45 * sqrt(max(0.0, 1.0 - l*l)) * an * licht;
    // Breiter schwacher Glanz in der Haarfarbe
    SPECULAR_LIGHT += 0.42 * sqrt(farbe) * pow(max(0.0, 1.0 - h*h), 9.0) * an * an * licht * 0.22;
}
