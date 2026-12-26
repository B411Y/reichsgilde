// Licht und Schatten der Kerze am Würfeltisch, für Tischplatte (wuerfeltisch.gdshader), Stadtplan (wuerfelplan.gdshader), Brett, Becher und Würfel (wuerfelding.gdshader).
//
// Warum gerechnet statt mit Godots Schattenkarte: Eine Schattenkarte ist ein Bild aus Sicht des Lichts. Bewegt sich das Licht mit der flackernden Flamme, wird es jedes
// Bild neu gerastert, und die Schattenkanten springen dabei um ein, zwei Bildpunkte: Sie zittern. Auf dem Tisch stehen nur einfache Formen, darum lässt sich der
// Schatten ausrechnen: ruhig, in jeder Auflösung scharf, auf jeder Grafikstufe gleich und billiger als die Karte.
//
// So geht es: Vom Punkt führt ein Strahl zur Flamme. Weil die Flamme kein Punkt ist, ist er ein Kegel: am Punkt spitz, an der Flamme so dick wie sie. Für jede Form wird
// gerechnet, wie weit der Strahl an ihr vorbeigeht, gemessen in Halbmessern des Kegels an dieser Stelle: unter −1 ganz verdeckt, über 1 ganz frei. Steht die Form dicht
// am Punkt, ist der Kegel dort dünn und der Schattenrand scharf; weiter weg ist er dicker und der Rand weich.

uniform vec3 licht;                          // Mitte der Flamme (Weltachsen); Licht, Brett, Würfel und Becher stellt WuerfelBuehne.cs jedes Bild
uniform vec2 licht_halb = vec2(0.15, 0.22);  // halbe Breite und Höhe der leuchtenden Flamme, etwas größer als zu sehen: größer macht die Schattenränder weicher
uniform mat4 wuerfel_1;                      // von der Welt in die Achsen des ersten Würfels
uniform mat4 wuerfel_2;
uniform mat4 becher;
uniform mat4 brett = mat4(1.0);              // das Brett rückt am Ende vom Plan herunter
uniform int ding = 0;                        // was hier gezeichnet wird: 0 Tisch und Plan, 1 Brett, 2 Becher, 3 und 4 die Würfel (sich selbst verschatten sie über den Einfallswinkel)
uniform vec2 brett_innen;                    // halbe Breite und Tiefe der Spielfläche; Rand, Höhe und Kante wie in WuerfelModell.cs
uniform float brett_rand;
uniform vec2 brett_hoch;                     // Unterkante und Oberkante des Rands
uniform float kante;
uniform float becher_hoch;
uniform float glanz = 0.5;                   // Stärke des Glanzflecks

varying vec3 welt;    // Punkt auf der Oberfläche (Weltachsen), aus vertex()
varying float kerze;  // wie viel von der Flamme er sieht, 0 bis 1, aus fragment()
varying float blink;  // wie stark er glänzt, aus fragment()

const float FREI = 1000.0;

// Kasten mit den halben Kanten h; o und r: Punkt und Richtung zum Licht in seinen Achsen. Vom Licht aus gesehen ist sein Umriss ein Sechseck, je zwei Seiten gehören zu einer
// Kantenrichtung (x, y, z). Für jede wird der Abstand des Strahls zur äußeren Kante gerechnet und wo auf dem Weg das ist; es zählt die Richtung, in der am meisten Platz ist.
float am_kasten(vec3 o, vec3 r, vec3 h, float weit, vec3 dick, float fein) {
	r = mix(r, vec3(1e-4), lessThan(abs(r), vec3(1e-4)));
	vec3 a = abs(r);
	vec3 v = sign(r);
	vec3 k = cross(o, r);
	vec3 quer = max(vec3(dot(r.yz, r.yz), dot(r.zx, r.zx), dot(r.xy, r.xy)), 1e-6);
	vec3 platz = (abs(k) - h.yzx * a.zxy - h.zxy * a.yzx) / sqrt(quer);
	vec3 weg = (sign(k) * (h.yzx * v.zxy * r.yzx - h.zxy * v.yzx * r.zxy) - o.yzx * r.yzx - o.zxy * r.zxy) / quer;
	vec3 kegel = max(dick * clamp(weg / weit, 0.0, 1.0), fein);
	vec3 frei = platz / kegel;
	float am_meisten = max(frei.x, max(frei.y, frei.z));
	// Liegt der Kasten hinter dem Punkt oder der Punkt auf seiner beleuchteten Seite? Trifft der Strahl, zählt, wo er wieder heraustritt, sonst die nächste Kante
	vec3 hinaus = abs(h / r) - o / r;
	float bis = am_meisten < 0.0 ? min(hinaus.x, min(hinaus.y, hinaus.z)) : am_meisten == frei.x ? weg.x : am_meisten == frei.y ? weg.y : weg.z;
	return bis < 0.03 ? FREI : am_meisten;
}

// Der Becher: von außen ein voller Kegelstumpf; für alles, was in ihm liegt, kommt Licht nur durch die Öffnung. Halbmesser aus becher.glb: innen 0,27 bis 0,355, außen 0,335 bis 0,395
float am_becher(vec3 p, vec3 richtung, float weit, float fein) {
	vec3 o = (becher * vec4(p, 1.0)).xyz;
	vec3 r = mat3(becher) * richtung;
	if (o.y > 0.02 && o.y < becher_hoch - 0.02 && length(o.xz) < 0.302 + 0.07 * o.y) {
		if (r.y < 0.01) return -FREI;
		float bis = (becher_hoch - o.y) / r.y;
		return (0.355 - length(o.xz + r.xz * bis)) / max(licht_halb.x * bis / weit, fein);
	}
	if (ding == 2) return FREI;
	float flach = max(dot(r.xz, r.xz), 1e-4);
	float bis = -dot(o.xz, r.xz) / flach; // hier ist der Strahl der Achse am nächsten
	if (bis < 0.0) return FREI;
	float h = o.y + r.y * bis;
	float dick = mix(0.335, 0.395, smoothstep(0.35, 0.85, h / becher_hoch));
	float seite = abs(o.x * r.z - o.z * r.x) / sqrt(flach);
	float stirn = (abs(h - becher_hoch * 0.5) - becher_hoch * 0.5) * sqrt(flach) - dick * abs(r.y) * sqrt(max(1.0 - seite * seite / (dick * dick), 0.0));
	return max(seite - dick, stirn) / max(licht_halb.y * max(bis - dick, 0.0) / weit, fein);
}

// Wie viel von der Flamme sieht der Punkt? 0: ganz im Schatten, 1: ganz im Licht
float kerze_frei(vec3 p) {
	vec3 r = licht - p;
	float weit = length(r);
	r /= weit;
	float fein = max(length(fwidth(p)) * 0.6, 0.002); // nie schärfer als ein Bildpunkt, sonst wird die Kante treppig
	vec3 dick = vec3(licht_halb.y, licht_halb.x, licht_halb.y); // waagerechte Kanten sehen die Flamme in ihrer Höhe, senkrechte in ihrer Breite
	// Der Rahmen des Bretts: vier Balken
	vec2 halb = brett_innen + brett_rand * 0.5;
	vec2 aussen = brett_innen + brett_rand;
	vec3 q = (brett * vec4(p, 1.0)).xyz - vec3(0.0, (brett_hoch.x + brett_hoch.y) * 0.5, 0.0);
	vec3 rb = mat3(brett) * r;
	vec3 laengs = vec3(aussen.x, (brett_hoch.y - brett_hoch.x) * 0.5, brett_rand * 0.5);
	vec3 tief = vec3(brett_rand * 0.5, laengs.y, aussen.y);
	float frei = min(am_kasten(q + vec3(halb.x, 0.0, 0.0), rb, tief, weit, dick, fein), am_kasten(q - vec3(halb.x, 0.0, 0.0), rb, tief, weit, dick, fein));
	frei = min(frei, min(am_kasten(q + vec3(0.0, 0.0, halb.y), rb, laengs, weit, dick, fein), am_kasten(q - vec3(0.0, 0.0, halb.y), rb, laengs, weit, dick, fein)));
	if (ding != 0) {
		vec3 mitte = vec3((licht_halb.x + licht_halb.y) * 0.5);
		if (ding != 3) frei = min(frei, am_kasten((wuerfel_1 * vec4(p, 1.0)).xyz, mat3(wuerfel_1) * r, vec3(kante * 0.49), weit, mitte, fein));
		if (ding != 4) frei = min(frei, am_kasten((wuerfel_2 * vec4(p, 1.0)).xyz, mat3(wuerfel_2) * r, vec3(kante * 0.49), weit, mitte, fein));
	}
	return smoothstep(-1.0, 1.0, min(frei, am_becher(p, r, weit, fein)));
}

// Eigene Beleuchtung, damit der Schatten nur das Licht der Kerze trifft und nicht den Mond: matt gestreutes Licht und der Glanzfleck (GGX), wie Godot sie rechnet
void light() {
	float an = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? 1.0 : kerze);
	float nl = max(dot(NORMAL, LIGHT), 0.0);
	vec3 halb = normalize(LIGHT + VIEW);
	float nh = max(dot(NORMAL, halb), 0.0);
	float lh = max(dot(LIGHT, halb), 0.0);
	float nv = max(dot(NORMAL, VIEW), 1e-3);
	float a = max(ROUGHNESS * ROUGHNESS, 0.01);
	float d = nh * nh * (a * a - 1.0) + 1.0;
	float fleck = a * a / (PI * d * d) * 0.5 / mix(2.0 * nl * nv, nl + nv, a);
	float f0 = 0.16 * blink * blink;
	DIFFUSE_LIGHT += LIGHT_COLOR * (an * nl / PI);
	SPECULAR_LIGHT += LIGHT_COLOR * (an * nl * SPECULAR_AMOUNT * fleck * (f0 + (1.0 - f0) * pow(1.0 - lh, 5.0)));
}
