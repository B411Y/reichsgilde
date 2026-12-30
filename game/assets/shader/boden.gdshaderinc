// Boden der Geländekacheln (Kartenwerkstatt, Schritte 5e, 5g und 5h). Eingebunden von boden.gdshader (Hoch), boden_mittel.gdshader und
// boden_niedrig.gdshader, die nur BODEN_STUFE setzen (die Grafik-Einstellung „Boden“, Stadtansicht.Boden.cs wählt den Shader):
//   0 Niedrig: einfache Mischung (Gewicht mal Texturhöhe, weiche Ränder), zwei Maßstäbe je Textur übereinander.
//   1 Mittel:  Höhenmischung mit Rangfolge (scharfe, unregelmäßige Grenzen), Kachel-Brechung gegen sichtbare Wiederholung.
//   2 Hoch:    dazu Normalen und Rauheit der Texturen im Licht und am Hang dreiseitig abgetastet (keine Verzerrung).
// In allen Stufen: große Farb- und Helligkeitsflecken über die Welt (Makro-Variation) und Fels am Hang ab etwa 35° Gefälle.
// Schritt 5i: ab Mittel ein breiterer, ausgefranster Überhang der Wiese über Erde und Wege mit einer dunklen Schattenkante davor; in Hoch kräftigere
// Normalen und Makro-Flecken (makro_farbe in boden_gemein.gdshaderinc, die auch der Grasteppich nimmt).
//
// Gewichte je Punkt des Bodenrasters (1 m): Gruppe 0 = Wiese, Erde, Fels, Kies; Gruppe 1 = Waldboden, Sand, Schlamm, Moos; Gruppe 2 = Lehm,
// Pflaster, Mist (RGBA8, zusammen 255). Das Bild einer Kachel beginnt einen Punkt vor ihr (130 × 130 Punkte), damit die Übergänge über
// Kachelkanten glatt bleiben. Die Texturen (boden/boden_farbe_hoehe.webp, Texture2DArray) tragen Farbe und in A die Höhe,
// boden_normal_rauheit.webp Normale und Rauheit.
// Dazu die Wegeschicht (Schritt 5g, Stadtansicht.Wegeschicht.cs): je Kachel ein Bild zu 0,25 m mit Abstand zur Wegmitte (R, 0–10 m), Abstand zum
// Wegrand (G, −6 … +2 m, innen negativ), Belagstufe (B, 0 Pfad … 3 Pflaster, 4 Baustelle; A frei), dazu grob (1 m) Austritt,
// Zustand, Stadtgrund (B, in der Mauer) und Abstand zur Erde (A, 0–4 m). Schritt 5j: die Spurlinien in wege_spur (Rillen biegen an Kreuzungen in
// Bögen ab), in der Mauer festgetretener Lehm mit gepflasterten Gassen, Erde verschmiert über Pflasterkanten. Spurrillen, Rinnen und Randsteine
// wirken als Unebenheit aufs Licht.
render_mode diffuse_burley, specular_schlick_ggx;

#include "res://assets/shader/boden_gemein.gdshaderinc"
#include "res://assets/shader/wetter.gdshaderinc"

uniform sampler2D splat0 : filter_linear, repeat_disable;
uniform sampler2D splat1 : filter_linear, repeat_disable;
uniform sampler2D splat2 : filter_linear, repeat_disable;
uniform sampler2DArray texturen : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
#if BODEN_STUFE >= 2
// Normalen und Rauheit je Textur (gleiche Schichten wie texturen; Aufbau in nr_normale und nr_rauheit). Fehlen sie (nr_da = false),
// wird die Höhe der Texturen als Unebenheit genommen (Bump über Ableitungen, wie bei den Wegen).
uniform sampler2DArray texturen_nr : filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool nr_da = false;
#endif
// Welt-X/Z des ersten Punktes im Bild (eine Kachel minus 1 m) und Bildgröße in Punkten
uniform vec2 ursprung = vec2(0.0);
uniform float bildgroesse = 130.0;
// Länge einer Textur in Metern
uniform float massstab = 6.0;
// false: die Kachel hat keinen gemalten Punkt (nur Wiese, keine Gewichtsbilder)
uniform bool gemalt = true;
// Wegeschicht der Kachel
uniform bool wege_an = false;
uniform sampler2D wege : filter_linear_mipmap, repeat_disable;
uniform sampler2D wege_info : filter_linear, repeat_disable;
// Spurlinien (Schritt 5j, Stadtansicht.Spurrillen.cs): Abstand zu den beiden nächsten (R, G) und ihre Stärke (B, A)
uniform sampler2D wege_spur : filter_linear_mipmap, repeat_disable;
// Welt-X/Z der Kachelecke
uniform vec2 wege_ursprung = vec2(0.0);
// Schneetextur (Snow_1 der privaten GameDev.tv-Texturen, Stadtansicht.Boden.cs setzt sie nur, wenn die Dateien da sind): RGB Farbe, A Höhe; Normale und Rauheit (RG, B)
uniform sampler2D schnee_fh : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D schnee_nr : filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool schnee_privat = false;
uniform float schnee_massstab = 3.0;
// Grasteppich an (Schritt 5i, Stadtansicht.Gras.cs): Die Wiese darunter wird in seinen Horsten dunkler (Schatten der Halme)
uniform float teppich = 0.0;

// Marktplätze dieser Kachel (HM-14, HM-16, HM-17; Stadtansicht.Marktboden.cs): Ihr Pflaster ist dasselbe wie in den Gassen, mit demselben Schmutz, im Winter
// ebenso freigetreten. Mitte (x, z) und halbe Größe; dazu die beiden Achsen des Platzes.
uniform int maerkte_zahl = 0;
uniform vec4 maerkte[4];
uniform vec4 maerkte_achsen[4];
// Die Mitte eines Platzes mit Ringfahrbahn (Core.Bauen.Marktmitte): R Abstand zur Grenze in m (in der Mitte positiv), GB Stelle auf der Grenze (cos, sin).
// markt_feld: erster Rasterpunkt (x, z) und 1 / Breite, 1 / Tiefe des Bildes in m; markt_steine: Zahl der Randsteine, 0 = keine Mitte.
uniform sampler2D markt_mitte : filter_linear, repeat_disable;
uniform vec4 markt_feld = vec4(0.0);
uniform float markt_steine = 0.0;
uniform sampler2DArray markt_fh : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
#if BODEN_STUFE >= 2
uniform sampler2DArray markt_nr : filter_linear_mipmap_anisotropic, repeat_enable;
#endif

const float WEG_TEXEL = 0.25;
const float WEG_BILD = 514.0;
const float WEG_INFO = 130.0;
const int T_WIESE = 0;
const int T_ERDE = 1;
const int T_FELS = 2;
const int T_KIES = 3;
const int T_SCHLAMM = 6;
const int T_LEHM = 8;
const int T_PFLASTER = 9;

// Rangfolge der Höhenmischung (ab Mittel): An einer Grenze gewinnt, was höher steht – Anteil (0–1) plus Texturhöhe mal HOEHE_GEWICHT plus
// dieser Versatz. Wer weiter oben steht, wächst über die anderen: Wiese über Erde, Erde über Fels, Moos über Fels.
const float RANG[11] = float[](
	0.22,   // Wiese: Halme wachsen über Erde, Sand, Lehm und an den Rand von Kies und Pflaster (5i: von 0,16 auf 0,22, breiterer Überhang)
	0.02,   // Erde
	-0.06,  // Fels: alles legt sich darüber, nur die Kuppen ragen heraus
	0.07,   // Kies: über Erde und Sand, Steine ragen aus dem Gras
	0.12,   // Waldboden: Laub und Nadeln decken Erde und Fels
	0.0,    // Sand
	0.03,   // Schlamm
	0.20,   // Moos: kriecht über Fels, Waldboden und Erde, in die Ritzen
	-0.02,  // Lehm
	0.05,   // Pflaster: über Erde und Lehm, Gras wächst an seinen Rand
	0.09    // Mist
);
// So viel zählt die Texturhöhe (0–1) gegen den Anteil
const float HOEHE_GEWICHT = 0.4;
// Breite des Übergangs an einer Grenze (in Einheiten von Anteil und Höhe): klein = scharf
const float UEBERGANG = 0.05;
// Fels am Hang: Anteil des Fels zwischen diesen Gefällen (Kosinus von 28° und 40°); mit der Höhenmischung (Fels steht in der Rangfolge
// unten) zeigt er sich ab etwa 35°
const float HANG_AB = 0.883;
const float HANG_VOLL = 0.766;
// Schritt 5i (ab Mittel): ausgefranster Rand der Wiese (Stärke des feinen Rauschens in Einheiten von Anteil und Höhe), Breite der dunklen
// Schattenkante vor dem Überhang (ebenso) und wie dunkel sie höchstens wird; an Wegen die Breite des Überhangs in Metern
const float WIESE_FRANSEN = 0.09;
const float SCHATTENKANTE = 0.11;
const float SCHATTEN_DUNKEL = 0.36;
const float WEG_UEBERHANG = 0.4;
// Schritt 5i (Hoch): so viel kräftiger wirken die Normalen der Texturen
const float NORMAL_STAERKE = 1.7;
// Sanfte Hänge im Licht betonen (Gelände A, 04.11.2026): Die Neigung des Geländes wird bis zum HANG_FAKTOR-Fachen verstärkt, aber höchstens um
// HANG_PLUS (Sinus des Winkels, 0,12 = rund 7 Grad); über HANG_BIS blendet die Verstärkung aus, steile Hänge und Felsen bleiben, wie sie sind.
// Ebener Boden (Neigung 0) bleibt unverändert. Wirkt nur auf das Licht, nicht auf die Mischung der Stoffe.
const float HANG_FAKTOR = 3.0;
const float HANG_PLUS = 0.12;
const vec2 HANG_BIS = vec2(0.25, 0.5);
// Höhe der Straße über dem Boden (Meter): ein Randstein, Hoch (siehe boden_pom)
const float PFLASTER_ABSATZ = 0.14;

// Pflaster mit Tiefe (PR #218, nur Stufe Hoch): Parallax-Okklusion. boden_pom = Tiefe des Reliefs in Metern (0 = aus), boden_blick = Richtung vom Boden
// zur Kamera (Welt, Länge 1; die Kamera ist ohne Perspektive, die Richtung gilt überall). Die Steine stehen erhaben, die Fugen sind tief: Aus
// schrägem Blick wandern die Steine gegen die Fugen, statt als flache Schicht zu liegen.
global uniform float boden_pom;
global uniform vec3 boden_blick;

// Nasse Tropfkante unter den Traufen (Stadtansicht.Traufen.cs, wetter.gdshaderinc: traufe_nass): ein Bild um den Blickpunkt mit dem Abstand jedes Punkts
// zur nächsten Traufkante im Rot (0–1 = 0–TRAUFE_WEIT m); traufe_feld und traufe_maske stehen in wetter.gdshaderinc (die Wände lesen dasselbe Bild).

varying vec2 welt;
varying vec3 welt_n;
varying float land;

// Die Geländenormale n mit betonter Neigung (siehe HANG_FAKTOR)
vec3 hang_betont(vec3 n) {
	vec2 h = n.xz;
	float l = length(h);
	if (l < 0.0005) return n;
	float neu = min(l + min(l * (HANG_FAKTOR - 1.0), HANG_PLUS) * (1.0 - smoothstep(HANG_BIS.x, HANG_BIS.y, l)), 0.99);
	vec2 r = h / l * neu;
	return vec3(r.x, sqrt(1.0 - neu * neu), r.y);
}


// Schneetextur gegen sichtbare Wiederholung (Kachelmuster im Winter): Statt einer festen Kachel von schnee_massstab Metern, die sich in einem Raster
// wiederholt (dazu eine zweite, nur 2,7-mal größere – ihre Raster fielen zusammen und zeichneten Streifen), liegt jede „virtuelle Kachel“ (Zellen
// aus einem langsamen Rauschen, nicht aus einem Raster) anders gedreht, verschoben und um bis zu 15 % verzoomt; zwei Nachbarn gehen weich ineinander
// über. Zwei Abtastungen je Bild wie bisher in der Mitte, nur nahe der Zellgrenze beide. Gradienten (dx, dy = Ableitungen von Welt-X/Z) werden mitgedreht,
// sonst spränge die Mip-Stufe an der Zellgrenze. Rückgabe: f = Farbe (rgb) und 1; n = Neigung (x, z in Welt) mal 0,5 und Rauheit (z).
void schnee_lesen(vec2 p, vec2 dx, vec2 dy, out vec4 f, out vec3 n) {
	float k = rausch(p * 0.17 + 31.7) * 8.0;
	float i = floor(k);
	float m = fract(k);
	float va = m > 0.7 ? i + 1.0 : i;
	float wa = va * 2.39996;
	mat2 ra = mat2(vec2(cos(wa), sin(wa)), vec2(-sin(wa), cos(wa)));
	float sa = 1.0 / (schnee_massstab * (0.85 + 0.3 * fract(va * 0.618034)));
	vec2 ua = ra * p * sa + fract(vec2(0.754877, 0.569840) * va);
	vec4 fa = textureGrad(schnee_fh, ua, ra * dx * sa, ra * dy * sa);
	vec4 na = textureGrad(schnee_nr, ua, ra * dx * sa, ra * dy * sa);
	vec3 farbe = fa.rgb;
	vec2 t = transpose(ra) * (vec2(na.r, -na.g) * 2.0 - vec2(1.0, -1.0));
	float rau = na.b;
	if (m >= 0.3 && m <= 0.7) {
		float vb = i + 1.0;
		float wb = vb * 2.39996;
		mat2 rb = mat2(vec2(cos(wb), sin(wb)), vec2(-sin(wb), cos(wb)));
		float sb = 1.0 / (schnee_massstab * (0.85 + 0.3 * fract(vb * 0.618034)));
		vec2 ub = rb * p * sb + fract(vec2(0.754877, 0.569840) * vb);
		vec4 fb = textureGrad(schnee_fh, ub, rb * dx * sb, rb * dy * sb);
		vec4 nb = textureGrad(schnee_nr, ub, rb * dx * sb, rb * dy * sb);
		float w = smoothstep(0.3, 0.7, m);
		farbe = mix(farbe, fb.rgb, w);
		t = mix(t, transpose(rb) * (vec2(nb.r, -nb.g) * 2.0 - vec2(1.0, -1.0)), w);
		rau = mix(rau, nb.b, w);
	}
	f = vec4(farbe, 1.0);
	n = vec3(t.x * 0.5, t.y * 0.5, rau);
}

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	welt_n = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
	land = COLOR.r; // Eckenfarbe der Geländekacheln: 1 an Land, 0 unter dem Spiegel von Fluss und See (Stadtansicht.Gelaende.cs); ohne Eckenfarbe 1
}

// Eine abgetastete Textur: Farbe (rgb) und Höhe (a), Normale in Weltrichtung (ohne Normalen: die des Geländes) und Rauheit
struct Schicht {
	vec4 fh;
	vec3 n;
	float rau;
};

#if BODEN_STUFE >= 2
// Aufbau von boden_normal_rauheit.webp: RG = Normale im Tangentenraum (0,5 = flach; OpenGL, G+ zeigt zum oberen Bildrand), B = Rauheit.
// Zurück kommt die Normale in Richtung der Bildachsen u (nach rechts) und v (nach unten, wie die UV-Koordinate) – G wird dafür umgedreht.
vec3 nr_normale(vec4 t) {
	vec2 xy = t.rg * 2.0 - 1.0;
	return vec3(xy.x, -xy.y, sqrt(max(1.0 - dot(xy, xy), 0.0)));
}

float nr_rauheit(vec4 t) {
	return t.b;
}
#endif

#if BODEN_STUFE >= 2
#define HEX_RELIEF
#include "res://assets/shader/fremd/hex.gdshaderinc"
#endif

// ── Pflaster in Reihen (Nutzer 29.12.2026: Steinform und Muster überall einheitlich) ──
// Gedrehte und überblendete Kacheln wie bei Wiese und Erde legen die Steinreihen mal gerade, mal schräg und verschmelzen sie an den Grenzen. Pflaster liegt
// deshalb in der ganzen Stadt in einer Richtung und Größe; gegen die Wiederholung rückt jede Gruppe von Reihen für sich zur Seite, geschnitten wird nur in Fugen.
const float STEIN_KACHEL = 3.2;       // grober Kopfstein der Marktmitte: m je Bild, Steine von rund 40 cm
const float STEIN_SCHICHT = 12.0;

// Gassenpflaster (Schicht T_PFLASTER): p = Welt-X/Z, Ergebnis Textur-Koordinate mit Schicht.
vec3 pflaster_uv(vec2 p) {
	vec2 uv = p / massstab;
	float z = fract(uv.y) * 1024.0;
	float reihe = step(99.0, z) + step(233.0, z) + step(328.0, z) + step(459.0, z) + step(581.0, z) + step(741.0, z) + step(866.0, z);
	reihe = mod(reihe, 7.0) + 7.0 * (floor(uv.y) + step(866.0, z)); // die letzte Gruppe reicht über den Bildrand
	return vec3(uv.x + hash(vec2(reihe, 29.0)), uv.y, float(T_PFLASTER));
}

// Grober Kopfstein: sieben Reihen, jede für sich verschoben und zur Hälfte gespiegelt (seite).
vec3 kopfstein_uv(vec2 p, out float seite, out float reihe) {
	vec2 uv = p / STEIN_KACHEL;
	float z = fract(uv.y) * 1024.0;
	reihe = step(164.0, z) + step(313.0, z) + step(451.0, z) + step(607.0, z) + step(734.0, z) + step(893.0, z) + floor(uv.y) * 7.0;
	seite = hash(vec2(reihe, 5.0)) > 0.5 ? 1.0 : -1.0;
	return vec3(uv.x * seite + hash(vec2(reihe, 17.0)), uv.y, STEIN_SCHICHT);
}

// Wo zwei verschobene Reihen aneinanderstoßen, ist immer Fuge: 0 auf dem Schnitt, 1 daneben (v = Lage im Bild). Sonst ragen Zipfel der Nachbarreihe herein.
float schnittfuge(bool grob, float v) {
	float z = fract(v) * 1024.0;
	vec4 a = grob ? vec4(164.0, 313.0, 451.0, 607.0) : vec4(99.0, 233.0, 328.0, 459.0);
	vec3 b = grob ? vec3(734.0, 893.0, 893.0) : vec3(581.0, 741.0, 866.0);
	a = abs(z - a);
	b = abs(z - b);
	float d = min(min(min(a.x, a.y), min(a.z, a.w)), min(b.x, min(b.y, b.z)));
	return grob ? smoothstep(3.0, 12.0, d) : smoothstep(1.5, 5.0, d);
}

#if BODEN_STUFE >= 2
float stein_hoehe(bool grob, vec2 p, vec2 dx, vec2 dy) {
	if (!grob) {
		vec3 v = pflaster_uv(p);
		return textureGrad(texturen, v, dx / massstab, dy / massstab).a * schnittfuge(false, v.y);
	}
	float seite;
	float reihe;
	vec3 u = kopfstein_uv(p, seite, reihe);
	vec2 sp = vec2(seite, 1.0) / STEIN_KACHEL;
	return textureGrad(markt_fh, u, dx * sp, dy * sp).a * schnittfuge(true, u.y);
}

// Parallax-Okklusion für Pflaster und groben Kopfstein, beide gleich tief: Der Blickstrahl dringt in Stufen in die Höhenkarte (A der Textur, 1 = oben) ein,
// bis er unter der Oberfläche liegt; dazwischen wird linear angenähert. Gibt den Ort zurück, den man dort sieht (Welt-X/Z).
vec2 stein_pom(bool grob, vec2 p, vec2 dx, vec2 dy) {
	vec3 v = boden_blick;
	if (boden_pom <= 0.0 || v.y < 0.2) return p;
	float weit = clamp(1.0 - length(vec2(length(dx), length(dy))) * 28.0 / massstab, 0.0, 1.0);   // aus der Ferne keine Tiefe (flimmert, wäre unsichtbar)
	if (weit <= 0.0) return p;
	vec2 ganz = v.xz / v.y * boden_pom * weit;   // Versatz bei voller Tiefe
	float punkte = length(ganz) / max(max(length(dx), length(dy)), 1e-5);   // Versatz in Bildpunkten
	if (punkte < 0.75) return p;
	if (punkte < 4.0) {
		// Aus normaler und großer Höhe geht es um ein bis drei Bildpunkte: zwei Proben treffen den Ort genau genug und kosten ein Fünftel
		vec2 o = ganz * smoothstep(0.75, 1.5, punkte);
		vec2 q = p - o * (1.0 - stein_hoehe(grob, p, dx, dy));
		return p - o * (1.0 - stein_hoehe(grob, q, dx, dy));
	}
	const int N = 10;
	float schicht = 1.0 / float(N);
	vec2 schritt = ganz * schicht;
	vec2 off = vec2(0.0);
	float tiefe = 0.0;
	float ist = 1.0 - stein_hoehe(grob, p, dx, dy);
	float tiefe_alt = 0.0, ist_alt = ist;
	vec2 off_alt = off;
	for (int i = 0; i < N; i++) {
		if (tiefe >= ist) break;
		off_alt = off;
		tiefe_alt = tiefe;
		ist_alt = ist;
		off += schritt;
		tiefe += schicht;
		ist = 1.0 - stein_hoehe(grob, p - off, dx, dy);
	}
	float danach = ist - tiefe;
	float davor = ist_alt - tiefe_alt;
	float w = danach / (danach - davor + 1e-5);
	return p - mix(off, off_alt, clamp(w, 0.0, 1.0));
}

// Fugen mit Tiefe: was tiefer liegt, bekommt weniger Licht – die Fugen werden dunkel, die Kuppen bleiben hell
float stein_licht(float hoehe) {
	return boden_pom > 0.0 ? 0.62 + 0.38 * smoothstep(0.15, 0.55, hoehe) : 1.0;
}
#endif

Schicht pflasterreihen(vec2 p, vec3 n, vec2 dx, vec2 dy) {
	Schicht s;
	s.n = n;
	s.rau = 0.95;
#if BODEN_STUFE >= 2
	p = stein_pom(false, p, dx, dy);
#endif
	vec3 u = pflaster_uv(p);
	s.fh = textureGrad(texturen, u, dx / massstab, dy / massstab);
	s.fh.a *= schnittfuge(false, u.y);
#if BODEN_STUFE >= 2
	s.fh.rgb *= stein_licht(s.fh.a);
	if (nr_da) {
		vec4 q = textureGrad(texturen_nr, u, dx / massstab, dy / massstab);
		vec3 t = nr_normale(q);
		s.rau = nr_rauheit(q);
		s.n = normalize(vec3(t.x * NORMAL_STAERKE + n.x, n.y, t.y * NORMAL_STAERKE + n.z));
	}
#endif
	return s;
}

// Eine Textur von oben abtasten (uv = Welt-X/Z). n = Normale des Geländes; dx, dy = Ableitungen von Welt-X/Z im Bild.
// Niedrig: zwei Maßstäbe übereinander. Ab Mittel: Kachel-Brechung – jede „virtuelle Kachel“ (aus einem langsamen Rauschen) liegt anders
// verschoben und gedreht; zwei Nachbarn gehen nach ihrer Höhe ineinander über (nach Quilez, „texture repetition“).
Schicht eben(int nr, vec2 p, vec3 n, vec2 dx, vec2 dy) {
	if (nr == T_PFLASTER) return pflasterreihen(p, n, dx, dy); // Steinreihen dreht und mischt man nicht
	Schicht s;
	vec2 uv = p / massstab;
	vec2 gx = dx / massstab;
	vec2 gy = dy / massstab;
	s.n = n;
	s.rau = 0.95;
#if BODEN_STUFE == 0
	vec4 a = textureGrad(texturen, vec3(uv, float(nr)), gx, gy);
	vec4 b = textureGrad(texturen, vec3(uv / 2.63 + vec2(0.37, 0.71), float(nr)), gx / 2.63, gy / 2.63);
	s.fh = mix(a, b, 0.35);
#else
	float k = rausch(p * (0.45 / massstab) + float(nr) * 13.7) * 6.0;
	float i = floor(k);
	float f = fract(k);
	// Drehung um den goldenen Winkel je Variante, Versatz aus einer gleichmäßigen Folge. Nur nahe der Grenze zweier Varianten (f zwischen
	// 0,28 und 0,72) werden beide gelesen, sonst nur eine – das spart die Hälfte der Abtastungen.
	float ia = f > 0.72 ? i + 1.0 : i;
	float wa = ia * 2.39996;
	mat2 ra = mat2(vec2(cos(wa), sin(wa)), vec2(-sin(wa), cos(wa)));
	vec3 ua = vec3(ra * uv + fract(vec2(0.754877, 0.569840) * ia), float(nr));
	vec4 a = textureGrad(texturen, ua, ra * gx, ra * gy);
	vec4 b = a;
	mat2 rb = ra;
	vec3 ub = ua;
	float m = 0.0;
	if (f >= 0.28 && f <= 0.72) {
		float wb = wa + 2.39996;
		rb = mat2(vec2(cos(wb), sin(wb)), vec2(-sin(wb), cos(wb)));
		ub = vec3(rb * uv + fract(vec2(0.754877, 0.569840) * (i + 1.0)), float(nr));
		b = textureGrad(texturen, ub, rb * gx, rb * gy);
		// höchstens 0,12 verschoben: außerhalb des Bandes bleibt eine Variante ganz – sonst sähe man dort eine Naht
		m = smoothstep(0.4, 0.6, f + (b.a - a.a) * 0.12);
	}
	s.fh = mix(a, b, m);
#if BODEN_STUFE >= 2
	if (nr_da) {
		// zurück in Weltrichtung: die gedrehte Normale um denselben Winkel zurückdrehen
		vec4 na = textureGrad(texturen_nr, ua, ra * gx, ra * gy);
		vec3 t = nr_normale(na);
		t.xy = transpose(ra) * t.xy;
		s.rau = nr_rauheit(na);
		if (m > 0.0) {
			vec4 nb = textureGrad(texturen_nr, ub, rb * gx, rb * gy);
			vec3 tb = nr_normale(nb);
			tb.xy = transpose(rb) * tb.xy;
			t = normalize(mix(t, tb, m));
			s.rau = mix(s.rau, nr_rauheit(nb), m);
		}
		// auf die Fläche des Geländes (UDN-Mischung): u nach Welt-X, v nach Welt-Z
		s.n = normalize(vec3(t.x * NORMAL_STAERKE + n.x, n.y, t.y * NORMAL_STAERKE + n.z));
	}
#endif
#endif
	return s;
}

// Eine Textur einfach von oben abtasten: ein Maßstab, ohne Kachel-Brechung (in Hoch mit Normale und Rauheit). Für den Stadtlehm, der ganze
// Städte deckt: Er ist glatt genug, dass man keine Wiederholung sieht, und die Rauschen darüber brechen sie.
Schicht eben_einfach(int nr, vec2 p, vec3 n, vec2 dx, vec2 dy) {
	Schicht s;
	vec3 uv = vec3(p / massstab, float(nr));
	s.fh = textureGrad(texturen, uv, dx / massstab, dy / massstab);
	s.n = n;
	s.rau = 0.95;
#if BODEN_STUFE >= 2
	if (nr_da) {
		vec4 q = textureGrad(texturen_nr, uv, dx / massstab, dy / massstab);
		vec3 t = nr_normale(q);
		s.rau = nr_rauheit(q);
		s.n = normalize(vec3(t.x * NORMAL_STAERKE + n.x, n.y, t.y * NORMAL_STAERKE + n.z));
	}
#endif
	return s;
}

#if BODEN_STUFE >= 2
// Am Hang dreiseitig abtasten: von oben (mit Kachel-Brechung) und von den Seiten X und Z, gewichtet nach der Richtung des Geländes –
// so wird ein steiler Hang nicht verzerrt. Auf fast ebenem Boden nur von oben.
Schicht dreiseitig(int nr, vec3 p, vec3 n, vec3 dpx, vec3 dpy) {
	vec3 b = pow(abs(n), vec3(4.0));
	b /= b.x + b.y + b.z;
	if (b.y > 0.98 || nr == T_PFLASTER) return eben(nr, p.xz, n, dpx.xz, dpy.xz);
	Schicht s = eben(nr, p.xz, n, dpx.xz, dpy.xz);
	s.fh *= b.y;
	s.n *= b.y;
	s.rau *= b.y;
	float rest = 0.0;
	if (b.x > 0.02) {
		vec3 u = vec3(p.zy / massstab, float(nr));
		vec4 t = textureGrad(texturen, u, dpx.zy / massstab, dpy.zy / massstab);
		s.fh += t * b.x;
		vec3 nw = n;
		float r = 0.95;
		if (nr_da) {
			vec4 q = textureGrad(texturen_nr, u, dpx.zy / massstab, dpy.zy / massstab);
			vec3 tn = nr_normale(q);
			nw = normalize(vec3(n.x, tn.y * NORMAL_STAERKE + n.y, tn.x * NORMAL_STAERKE + n.z));
			r = nr_rauheit(q);
		}
		s.n += nw * b.x;
		s.rau += r * b.x;
	} else rest += b.x;
	if (b.z > 0.02) {
		vec3 u = vec3(p.xy / massstab, float(nr));
		vec4 t = textureGrad(texturen, u, dpx.xy / massstab, dpy.xy / massstab);
		s.fh += t * b.z;
		vec3 nw = n;
		float r = 0.95;
		if (nr_da) {
			vec4 q = textureGrad(texturen_nr, u, dpx.xy / massstab, dpy.xy / massstab);
			vec3 tn = nr_normale(q);
			nw = normalize(vec3(tn.x * NORMAL_STAERKE + n.x, tn.y * NORMAL_STAERKE + n.y, n.z));
			r = nr_rauheit(q);
		}
		s.n += nw * b.z;
		s.rau += r * b.z;
	} else rest += b.z;
	// was eine ausgelassene Seite getragen hätte, geht an die übrigen
	float w = 1.0 - rest;
	s.fh /= w;
	s.n = normalize(s.n);
	s.rau /= w;
	return s;
}
#endif

// Die Gesteinsart der Karte (Felspinsel F6, Stadtansicht.Felsboden.cs): Fels im Boden – am Hang und gemalt – nimmt ihre Farbe an, Kies etwas
// die Farbe ihres Schutts. Die Helligkeit der Textur wählt zwischen dunkler und heller Farbe, ihr Relief bleibt. boden_gestein_an = 0: Karte ohne
// Felsen, der Boden bleibt wie bisher.
global uniform vec3 boden_gestein_hell;
global uniform vec3 boden_gestein_dunkel;
global uniform vec3 boden_gestein_schutt;
global uniform float boden_gestein_an;

vec3 gestein_farbe(int nr, vec3 c) {
	if (boden_gestein_an <= 0.0 || (nr != T_FELS && nr != T_KIES)) return c;
	float l = dot(c, vec3(0.2126, 0.7152, 0.0722));
	if (nr == T_FELS) {
		vec3 g = mix(boden_gestein_dunkel, boden_gestein_hell, smoothstep(0.06, 0.32, l));
		// das feine Relief der Textur bleibt als Helligkeit erhalten
		g *= 0.8 + 0.4 * smoothstep(0.03, 0.4, l);
		return mix(c, g, 0.85 * boden_gestein_an);
	}
	vec3 k = boden_gestein_schutt * (0.6 + 1.4 * l);
	return mix(c, k, 0.4 * boden_gestein_an);
}

#include "res://assets/shader/felsgrund.gdshaderinc"

// Legt Farbe und Höhe w über die Schicht; flach = wie weit die Normale zur Geländenormale zurückgeht (das Rauschen trägt kein Relief).
Schicht felsgrund_mit(Schicht s, vec4 w, vec3 n, float flach) {
	s.fh.rgb = mix(s.fh.rgb, w.rgb, boden_gestein_an);
	s.fh.a = mix(s.fh.a, w.a, boden_gestein_an);
	s.n = normalize(mix(s.n, n, flach * boden_gestein_an));
	return s;
}

Schicht felsgrund(Schicht s, vec2 p, vec3 n, vec2 dx, vec2 dy) {
	return felsgrund_mit(s, felsgrund_wert(p, dx, dy), n, 0.7);
}

#if BODEN_STUFE >= 2
// Hoch (Felsen R7): Von oben gerechnet streckte sich das Rauschen an steilem Hang-Fels (über 60°, Rampe hinter einer Wand mit „Hang
// mitformen“), der Fels sah grau und glatt aus. Hier dreiseitig wie dreiseitig(): von oben und von den Seiten X und Z, gewichtet nach der
// Richtung des Geländes; Seiten unter 2 % Gewicht werden ausgelassen, auf fast ebenem Boden bleibt es bei einer Rechnung. Am steilen Hang
// behält die Fläche mehr vom Relief der dreiseitigen Fels-Textur (Normale nur zu 30 statt 70 % zurück).
Schicht felsgrund_dreiseitig(Schicht s, vec3 p, vec3 n, vec3 dpx, vec3 dpy) {
	vec3 b = pow(abs(n), vec3(4.0));
	b /= b.x + b.y + b.z;
	if (b.y > 0.98) return felsgrund(s, p.xz, n, dpx.xz, dpy.xz);
	vec4 w = vec4(0.0);
	float summe = 0.0;
	if (b.y > 0.02) { w += felsgrund_wert(p.xz, dpx.xz, dpy.xz) * b.y; summe += b.y; }
	if (b.x > 0.02) { w += felsgrund_wert(p.zy + vec2(31.7, 0.0), dpx.zy, dpy.zy) * b.x; summe += b.x; }
	if (b.z > 0.02) { w += felsgrund_wert(p.xy + vec2(0.0, 57.3), dpx.xy, dpy.xy) * b.z; summe += b.z; }
	return felsgrund_mit(s, w / summe, n, mix(0.3, 0.7, b.y));
}
#endif

Schicht eben_gestein(int nr, vec2 p, vec3 n, vec2 dx, vec2 dy) {
#if BODEN_STUFE >= 2
	if (hex_schicht(nr)) {
		Schicht natur;
		vec3 relief;
		natur.fh = hex_lesen(p / massstab, nr, dx / massstab, dy / massstab, relief);
		natur.n = normalize(n + vec3(relief.x, 0.0, relief.y) * NORMAL_STAERKE);
		natur.rau = relief.z;
		return natur;
	}
#endif
	Schicht s = eben(nr, p, n, dx, dy);
	if (nr == T_FELS && boden_gestein_an > 0.0) return felsgrund(s, p, n, dx, dy);
	s.fh.rgb = gestein_farbe(nr, s.fh.rgb);
	return s;
}

// Der Fels am Hang: in Hoch dreiseitig (auch der Felsboden, R7), sonst von oben; in der Farbe der Gesteinsart
Schicht hangfels(vec3 p, vec3 n, vec3 dpx, vec3 dpy) {
#if BODEN_STUFE >= 2
	Schicht s = dreiseitig(T_FELS, p, n, dpx, dpy);
	if (boden_gestein_an > 0.0) return felsgrund_dreiseitig(s, p, n, dpx, dpy);
#else
	Schicht s = eben(T_FELS, p.xz, n, dpx.xz, dpy.xz);
	if (boden_gestein_an > 0.0) return felsgrund(s, p.xz, n, dpx.xz, dpy.xz);
#endif
	s.fh.rgb = gestein_farbe(T_FELS, s.fh.rgb);
	return s;
}

// Höhenmischung zweier Schichten (ab Mittel): a = Anteil der oberen (0–1) mit Höhe ho und Rang ro, die untere mit Höhe hu und Rang ru;
// gibt den sichtbaren Anteil der oberen zurück – scharf und dem Relief der Texturen folgend statt eines weichen Verlaufs.
float hmisch(float a, float ho, float ro, float hu, float ru, float breite) {
	float so = a + HOEHE_GEWICHT * ho + ro;
	float su = (1.0 - a) + HOEHE_GEWICHT * hu + ru;
	float m = max(so, su) - breite;
	float bo = max(so - m, 0.0);
	float bu = max(su - m, 0.0);
	return bo / max(bo + bu, 0.0001);
}

// Wie hmisch, dazu (y) die Schattenkante auf der oberen Schicht (Schritt 5i): je knapper die untere – die Wiese, die in der Rangfolge darüber
// wächst – dort verloren hat, desto dunkler; so liegt vor jedem Überhang ein schmaler Schatten.
vec2 hmisch_schatten(float a, float ho, float ro, float hu, float ru, float breite) {
	float so = a + HOEHE_GEWICHT * ho + ro;
	float su = (1.0 - a) + HOEHE_GEWICHT * hu + ru;
	float m = hmisch(a, ho, ro, hu, ru, breite);
	return vec2(m, (1.0 - smoothstep(0.0, SCHATTENKANTE, so - su)) * m);
}

// Spurrillen (Schritt 5j): die beiden nächsten Spurlinien aus wege_spur (R, G Abstand 0–2,55 m; B, A ihre Stärke, an freien Wegenden auslaufend).
// Eine Rille liegt im Abstand SPUR (halbe Spurweite, wie SpurWeite in Stadtansicht.Spurrillen.cs) neben der Linie, rb = halbe Breite der Rille.
// Mit zwei Linien kreuzen sich die Rillen eines Bogens und des geraden Weges, statt einander abzuschneiden.
const float SPUR = 0.75;
float rillen(vec4 sp, float rb, float versatz) {
	float a = (1.0 - smoothstep(rb * 0.4, rb, abs(sp.r * 2.55 - SPUR + versatz))) * sp.b;
	float b = (1.0 - smoothstep(rb * 0.4, rb, abs(sp.g * 2.55 - SPUR + versatz))) * sp.a;
	return max(a, b);
}

// Stadtlehm (Schritt 5j): der Grund in der Mauer – festgetretener Lehm (die Lehm-Textur, dunkler und grauer, mit erdigen Flecken), darin
// Flecken mit Steinchen (getragener Kies) und Pfützenmulden (feucht und dunkel, in der Mitte stehendes
// Wasser: glatt und eben). Die Mulden senken den Boden fürs Licht (hoehe). Sparsam: eine Textur ohne Kachel-Brechung, fünf Rauschen – er deckt ganze Städte.
Schicht stadtlehm(vec2 p, vec3 n, vec2 dx, vec2 dy, inout float hoehe) {
	Schicht l = eben_einfach(T_LEHM, p, n, dx, dy);
	float gross = rausch(p * 0.011);
	float n1 = rausch(p * 0.23 + 1.3);
	float n2 = rausch(p * 1.1 + 5.1) - 0.5;
	vec3 c = l.fh.rgb;
	c = mix(c, vec3(dot(c, vec3(0.3, 0.5, 0.2))), 0.38) * mix(0.76, 0.9, n1) * mix(0.9, 1.08, gross);   // festgetreten: grauer, dunkler
	float fleck = smoothstep(0.62, 0.82, n1 + n2 * 0.25);
	c = mix(c, c * vec3(0.72, 0.66, 0.62), fleck * 0.6);                                                 // dunklere, erdige Stellen
	// Kies: die Kies-Textur, die Steine ragen nach ihrer Höhe aus dem Lehm (früher gezeichnete Punkte in einem festen Raster)
	float kies = smoothstep(0.72, 0.84, rausch(p * 0.55 + 17.0) + n2 * 0.3);
	if (kies > 0.0) {
		Schicht k = eben_einfach(T_KIES, p, n, dx, dy);
		float deck = smoothstep(0.45, 0.7, k.fh.a + kies * 0.6 - 0.25) * 0.85;
		c = mix(c, mix(k.fh.rgb * vec3(0.72, 0.68, 0.62), c, 0.35), deck); // staubig, im Ton des Lehms
		l.n = normalize(mix(l.n, k.n, deck));
		l.rau = mix(l.rau, k.rau, deck);
	}
	// Pfützenmulden: kleine Senken (einige Meter, selten), feucht am Rand, Wasser in der Mitte
	float mulde = rausch(p * 0.27 + 31.0) * 0.8 + (n2 + 0.5) * 0.2;
	float feucht = smoothstep(0.73, 0.8, mulde);
	// (PR #218) Kein dauerhaftes Wasser: Die Pfützen kommen nur mit dem Regen (pfuetze in wetter.gdshaderinc); trocken bleibt nur eine leichte Fleckigkeit
	c *= 1.0 - 0.08 * feucht;
	l.rau = mix(l.rau, 0.7, feucht * 0.5);
	hoehe -= 0.02 * smoothstep(0.71, 0.83, mulde);
	l.fh.rgb = c;
	return l;
}

// Der Weg über dem Boden <grund> (Farbe und Höhe gh, Rang gr, Normale gn, Rauheit grau): Farbe (rgb) und Rauheit (a), die Normale in nw.
// e = Abstand zum Rand (innen negativ), dm = Abstand zur Mitte, st = Stufe, sp = Spurlinien (rillen), pb = gemaltes Pflaster
// als Grund: Dort wird jeder Weg zur Gasse im Pflaster – dunkler, ausgefahren, mit einer Rinne am Rand –, ohne Erde, Gras und Randsteine.
// sg = Stadtgrund (in der Mauer, Schritt 5j): Dort ist jeder Weg eine Gasse aus Kopfsteinpflaster mit Randsteinen über dem Lehm.
// erdab = Abstand zur nächsten Erde (Pfad, Fahrweg; 0–4 m): Auf Pflaster in der Nähe liegt verschmierte Erde (Schritt 5j).
// Ab Mittel mischen die Ränder von Pfad, Fahrweg und Kies wie der Boden nach Höhe und Rang: Gras wächst über den Rand, Steine ragen heraus.
// Schritt 5i: Der Rand wird auf WEG_UEBERHANG Metern nach der Höhe entschieden (breiter, ausgefranster Überhang), davor liegt auf dem Weg eine
// Schattenkante – beides nur, soweit der Boden daneben Wiese ist (gw).
vec4 weg(vec3 p3, vec3 n, vec3 dpx, vec3 dpy, float kante, vec4 grund, float gr, float gw, float grau, float e, float dm, float st, vec4 sp,
		float austritt, float zustand, float pb, float sg, float erdab, inout float hoehe, inout vec3 nw, out vec2 gassenpflaster) {
	gassenpflaster = vec2(0.0); // Deckung und Texturhöhe für Pfützen
	vec2 p = p3.xz;
	vec2 dx = dpx.xz;
	vec2 dy = dpy.xz;
	float w_pf = max(0.0, 1.0 - abs(st - 3.0));
	float w_pd = max(0.0, 1.0 - abs(st));
	float w_fa = max(0.0, 1.0 - abs(st - 1.0));
	float w_ki = max(0.0, 1.0 - abs(st - 2.0));
	float w_bs = max(0.0, 1.0 - abs(st - 4.0));
	// in der Stadt: jeder Weg gepflastert
	float stadt = smoothstep(0.3, 0.7, sg);
	w_pf += (w_pd + w_fa + w_ki) * stadt;
	w_pd *= 1.0 - stadt; w_fa *= 1.0 - stadt; w_ki *= 1.0 - stadt;
	// auf gemaltem Pflaster: Gasse im Pflaster
	float im_gemalten = smoothstep(0.3, 0.7, pb) * (1.0 - stadt);
	float w_ga = (w_pd + w_fa + w_ki + w_pf) * im_gemalten;
	w_pd *= 1.0 - im_gemalten; w_fa *= 1.0 - im_gemalten; w_ki *= 1.0 - im_gemalten; w_pf *= 1.0 - im_gemalten;
	float halb = max(dm - e, 0.3);
	float n1 = rausch(p * 0.8) - 0.5;
	float n2 = rausch(p * 3.3) - 0.5;
	float n3 = rausch(p * 11.0) - 0.5;
	float flecken = rausch(p * 0.35);
	// Erde auf dem Pflaster: wie weit (1–3 m, entlang der Kante wechselnd), gelesen wird die Erde nur, wo sie liegen kann
	float schmier_weit = mix(1.0, 3.0, rausch(p * 0.45 + 3.7));
	bool schmier = w_pf > 0.0 && erdab < schmier_weit * 1.5;
	// niedergetretenes Gras: dunkler, gelblicher, mit Flecken nackter Erde
	Schicht erde;
	erde.fh = vec4(0.0);
	erde.n = n;
	erde.rau = 0.95;
	if (w_pd + w_fa + w_bs > 0.0 || schmier) erde = eben(T_ERDE, p, n, dx, dy);
	Schicht ps;
	ps.fh = vec4(0.0);
	ps.n = n;
	ps.rau = 0.95;
	if (w_pf + w_ga > 0.0) ps = eben(T_PFLASTER, p, n, dx, dy);
	vec3 getreten = grund.rgb * vec3(0.9, 0.86, 0.68);
	vec3 farbe = vec3(0.0);
	float rau = 0.0;
	vec3 normale = vec3(0.0);

	// ── Trampelpfad: ausgetretener Streifen in der Mitte, daneben getretenes Gras, weicher, unregelmäßiger Rand ──
	if (w_pd > 0.0) {
		float en = e + n1 * 0.55 + n2 * 0.25 + n3 * 0.08;
		float streifen = halb * (1.0 - mix(0.55, 0.95, austritt));
		float kern = 1.0 - smoothstep(-streifen - 0.15, -streifen + 0.2, en);
		float schatten = 0.0;
#if BODEN_STUFE >= 1
		vec2 hs = hmisch_schatten(1.0 - smoothstep(-streifen - WEG_UEBERHANG * 0.5, -streifen + WEG_UEBERHANG * 0.5, en),
				erde.fh.a, RANG[T_ERDE], grund.a, gr, UEBERGANG);
		kern = hs.x;
		schatten = hs.y * gw;
#endif
		float tritt = 1.0 - smoothstep(-0.2, 0.8, en);
		vec3 boden = mix(grund.rgb, mix(getreten, erde.fh.rgb * 0.95, step(0.62, flecken + n3 * 0.6) * 0.6), tritt);
		farbe += mix(boden, erde.fh.rgb * mix(0.88, 1.06, n2 + 0.5), kern) * (1.0 - SCHATTEN_DUNKEL * schatten) * w_pd;
		rau += mix(grau, erde.rau, kern) * w_pd;
		normale += mix(nw, erde.n, kern) * w_pd;
	}

	// ── Fahrweg: festgefahrene Erde, Spurrillen entlang der Fahrtrichtung (Linien gleichen Abstands zur Spurlinie, auch in den Bögen der
	//    Kreuzungen), Gras in der Mitte ──
	if (w_fa > 0.0) {
		float en = e + n1 * 0.5 + n2 * 0.22 + n3 * 0.08;
		float kern = 1.0 - smoothstep(-0.35, 0.05, en);
		float schatten = 0.0;
#if BODEN_STUFE >= 1
		vec2 hs = hmisch_schatten(1.0 - smoothstep(-0.15 - WEG_UEBERHANG * 0.5, -0.15 + WEG_UEBERHANG * 0.5, en),
				erde.fh.a, RANG[T_ERDE], grund.a, gr, UEBERGANG);
		kern = hs.x;
		schatten = hs.y * gw;
#endif
		float tritt = 1.0 - smoothstep(-0.1, 0.9, en);
		float rb = mix(0.08, 0.17, austritt);
		float rille = rillen(sp, rb, n2 * 0.06) * mix(0.35, 1.0, austritt);
		float streifen = rausch(vec2(dm * 9.0, (p.x + p.y) * 0.04));
		vec3 f = erde.fh.rgb * mix(0.9, 1.08, streifen) * (0.94 + 0.12 * n3);
		// Gras zwischen den Rillen der nächsten Spurlinie
		float mitte = (1.0 - smoothstep(0.0, SPUR * 0.65, sp.r * 2.55)) * (1.0 - austritt) * smoothstep(0.35, 0.65, flecken + 0.25 * n3) * sp.b;
		f = mix(f, getreten, mitte * 0.8);
		f *= 1.0 - 0.32 * rille;
		vec3 boden = mix(grund.rgb, mix(getreten, erde.fh.rgb, step(0.66, flecken + n3 * 0.5) * 0.5), tritt);
		farbe += mix(boden, f, kern) * (1.0 - SCHATTEN_DUNKEL * schatten) * w_fa;
		rau += (mix(grau, erde.rau, kern) - 0.12 * rille) * w_fa; // in den Rillen steht Feuchte
		normale += mix(nw, erde.n, kern) * w_fa;
		hoehe -= 0.07 * rille * kern * w_fa;
	}

	// ── Kies: scharfer Rand, daneben verstreute Steinchen; verfallen kommen Erde und Gras durch ──
	if (w_ki > 0.0) {
		float en = e + n1 * 0.25 + n2 * 0.15 + n3 * 0.12;
		Schicht k = eben(T_KIES, p, n, dx, dy);
		float kern = 1.0 - smoothstep(-0.12, 0.08, en);
		float schatten = 0.0;
#if BODEN_STUFE >= 1
		vec2 hs = hmisch_schatten(1.0 - smoothstep(-0.3, 0.2, en), k.fh.a, RANG[T_KIES], grund.a, gr, UEBERGANG);
		kern = hs.x;
		schatten = hs.y * gw;
#endif
		vec2 zelle = p * 9.0;
		vec2 id = floor(zelle);
		float korn = step(length(fract(zelle) - 0.5), 0.32);
		float dichte = 1.0 - smoothstep(0.0, 0.7, e + n2 * 0.2);
		float streu = step(1.0 - dichte * 0.6, hash(id)) * korn * (1.0 - kern);
		float verfall = (1.0 - zustand) * smoothstep(0.30, 0.65, flecken + 0.4 * n1);
		vec3 kz = k.fh.rgb;
		if (verfall > 0.0) kz = mix(kz, mix(eben(T_ERDE, p, n, dx, dy).fh.rgb, grund.rgb, step(0.5, n3 + 0.5) * (1.0 - zustand)), clamp(verfall * 1.3, 0.0, 1.0));
		vec3 boden = mix(grund.rgb, getreten, (1.0 - smoothstep(0.0, 0.6, en)) * 0.5);
		float deckt = max(kern, streu);
		farbe += mix(boden, kz, deckt) * (1.0 - SCHATTEN_DUNKEL * schatten) * w_ki;
		rau += mix(grau, k.rau, deckt) * w_ki;
		normale += mix(nw, k.n, deckt) * w_ki;
	}

	// ── Pflaster: klare Kante, bis zum Rand dieselben Steine; verfallen fehlen welche. In der Stadt die Gassen: dazu Schmutz und schwache Spuren.
	//    Neben Erde (Stadttor, Ende eines Erdweges) liegt verschmierte Erde auf dem Pflaster, ausdünnend, in den Fugen länger ──
	if (w_pf > 0.0) {
		float b = kante;
		float kern = 1.0 - smoothstep(-b, b, e);
		vec3 pf = ps.fh.rgb;
		float fuge = 1.0 - smoothstep(0.25, 0.6, ps.fh.a); // tief zwischen den Steinen
		if (stadt > 0.0) {
			float schmutz = clamp(0.4 + 0.8 * (flecken - 0.5) + 0.3 * n2, 0.0, 1.0);
			pf = mix(pf, pf * vec3(0.82, 0.77, 0.7), schmutz * stadt);
			// Lehm in den Fugen am Rand der Gasse
			pf = mix(pf, grund.rgb * 0.85, fuge * (1.0 - smoothstep(-1.2, -0.3, e + n2 * 0.4)) * 0.6 * stadt);
			pf *= 1.0 - 0.18 * rillen(sp, 0.2, n2 * 0.05) * stadt;
		}
		float fehlt = step(zustand + 0.35, hash(floor(p * 3.0) + 23.0)) * step(zustand, 0.99);
		if (fehlt > 0.0) pf = mix(eben(T_ERDE, p, n, dx, dy).fh.rgb * 0.85, grund.rgb, step(0.45, hash(floor(p * 3.0) + 31.0)));
		float erdig = 0.0;
		if (schmier) {
			float x = erdab / schmier_weit; // 0 an der Erde, 1 am Ende des Schmiers
			erdig = smoothstep(0.0, 0.25, (1.0 - x) * 0.9 + n2 * 0.5 + n3 * 0.3 + fuge * 0.5 - 0.2);
			pf = mix(pf, erde.fh.rgb * mix(0.78, 0.95, n3 + 0.5), erdig);
		}
		gassenpflaster = vec2(kern * w_pf * stadt * (1.0 - erdig) * (1.0 - fehlt), ps.fh.a);
		hoehe *= 1.0 - kern * w_pf; // Mulden und Steine des Bodens darunter drücken nicht durch das Pflaster
		vec3 boden = mix(grund.rgb, grund.rgb * 0.8, 1.0 - smoothstep(0.0, 0.15, e)); // ein dunkler Saum vor der Kante
		farbe += mix(boden, pf, kern) * w_pf;
		rau += mix(grau, mix(ps.rau - 0.07, erde.rau, erdig), kern) * w_pf;
		normale += mix(nw, mix(ps.n, erde.n, erdig), kern) * w_pf;
	}

	// ── Gasse im gemalten Pflaster: dunkler und schmutziger, ausgefahrene Spuren, eine Rinne am Rand ──
	if (w_ga > 0.0) {
		float kern = 1.0 - smoothstep(-kante, kante, e);
		vec3 pf = ps.fh.rgb;
		float schmutz = clamp(0.45 + 0.7 * (flecken - 0.5) + 0.3 * n2, 0.0, 1.0);
		vec3 gasse = mix(pf, pf * vec3(0.74, 0.69, 0.62), schmutz);
		float rille = rillen(sp, 0.2, n2 * 0.05);
		gasse *= 1.0 - 0.22 * rille;
		hoehe -= 0.025 * rille * kern * w_ga;
		vec3 f = mix(grund.rgb, gasse, kern);
		float rinne = 1.0 - smoothstep(0.04 + kante, 0.14 + kante, abs(e + 0.05));
		f = mix(f, f * 0.55, rinne * 0.8);
		hoehe -= 0.03 * rinne * w_ga;
		farbe += f * w_ga;
		rau += mix(grau, ps.rau - 0.06, kern) * w_ga;
		normale += mix(nw, ps.n, kern) * w_ga;
	}

	// ── Baustelle: aufgewühlter Lehm und Schlamm, Haufen von Kies ──
	if (w_bs > 0.0) {
		float en = e + n1 * 0.4 + n2 * 0.2;
		float kern = 1.0 - smoothstep(-0.2, 0.25, en);
		vec3 f = mix(eben(T_LEHM, p, n, dx, dy).fh.rgb, eben(T_SCHLAMM, p, n, dx, dy).fh.rgb, smoothstep(0.45, 0.75, rausch(p * 1.3)) * 0.45);
		f *= 0.85 + 0.25 * (n3 + 0.5);
		float haufen = smoothstep(0.62, 0.78, rausch(p * 0.9 + 4.0));
		f = mix(f, eben(T_KIES, p, n, dx, dy).fh.rgb, haufen * 0.85);
		farbe += mix(grund.rgb, f, kern) * w_bs;
		rau += grau * w_bs;
		normale += mix(nw, erde.n, kern) * w_bs;
	}
	nw = normalize(normale);
	return vec4(farbe, rau);
}

// ── Mitte des Marktplatzes: grober Kopfstein (Schicht „kopfstein“ der Relief-Texturen), gut doppelt so groß wie das Pflaster der Gassen ──
const float RANDSTEIN_BREIT = 0.28;   // Randsteine an der Grenze, bündig im Boden

// Die sieben Steinreihen des Bildes liegen in der Welt je für sich verschoben und zur Hälfte gespiegelt; geschnitten wird nur in den Fugen dazwischen.
// So wiederholt sich keine Fläche, und es genügt eine Abtastung. d = Abstand zur Grenze, lauf = Nummer und Lage im Randstein, px = m je Bildpunkt.
Schicht marktmitte(vec2 p, vec3 n, vec2 dx, vec2 dy, float d, float lauf, float px, out float flach) {
	Schicht s;
#if BODEN_STUFE >= 2
	vec2 q0 = stein_pom(true, p, dx, dy);
#else
	vec2 q0 = p;
#endif
	float seite;
	float reihe;
	vec3 u = kopfstein_uv(q0, seite, reihe);
	vec2 sp = vec2(seite, 1.0) / STEIN_KACHEL;
	s.fh = textureGrad(markt_fh, u, dx * sp, dy * sp);
	s.fh.a *= schnittfuge(true, u.y);
	s.n = n;
	s.rau = 0.95;
	// jeder Stein etwas heller oder dunkler: Auch in einer Reihe kehrt nichts gleich wieder
	s.fh.rgb *= 0.84 + 0.32 * rausch(q0 * 1.9 + reihe * 3.1);
#if BODEN_STUFE >= 2
	s.fh.rgb *= stein_licht(s.fh.a);
#endif
	float rand = d + (s.fh.a - 0.5) * 0.06;
	float weich = 0.004 + 0.5 * px; // Stein an Stein: nur die Kante glätten, nicht überblenden
	float bord = 1.0 - smoothstep(-weich, weich, rand);
#if BODEN_STUFE >= 2
	if (nr_da) {
		vec4 q = textureGrad(markt_nr, u, dx * sp, dy * sp);
		vec2 t = (q.rg * 2.0 - 1.0) * vec2(seite, -1.0) * NORMAL_STAERKE * (1.0 - bord);
		s.n = normalize(vec3(t.x + n.x, n.y, t.y + n.z));
		s.rau = mix(q.b, 0.9, bord);
	}
#endif
	flach = 0.0;
	if (bord > 0.0) {
		float f = fract(lauf);
		// Ton des groben Kopfsteins ohne dessen Muster (kleinste Mipstufe): So scheinen keine anderen Steine durch
		vec3 stein = textureLod(markt_fh, vec3(0.5, 0.5, float(STEIN_SCHICHT)), 9.0).rgb * mix(0.95, 1.3, hash(vec2(floor(lauf), 3.0))) * (0.85 + 0.3 * rausch(p * 11.0));
		float fuge = min(min(f, 1.0 - f) * 0.45, min(abs(rand), abs(d + RANDSTEIN_BREIT)));
		float tief = 1.0 - smoothstep(0.018, 0.045 + px, fuge);
		stein *= mix(0.82, 1.0, smoothstep(0.03, 0.09, fuge)); // gerundete Kante
		stein *= 1.0 - 0.7 * tief / (1.0 + px * 6.0);
		s.fh = mix(s.fh, vec4(stein, 0.7 - 0.5 * tief), bord);
		flach = -0.02 * tief * bord;
	}
	return s;
}

void fragment() {
	vec3 p3 = vec3(welt.x, 0.0, welt.y);
	p3.y = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y;
	vec3 dpx = dFdx(p3);
	vec3 dpy = dFdy(p3);
	vec3 n = normalize(welt_n);
	float w[11] = float[](1.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
	float pflaster = 0.0;
	float felsnah = 0.0;
	if (gemalt) {
		vec2 uv = (welt - ursprung + vec2(0.5)) / bildgroesse;
		vec4 g0 = texture(splat0, uv);
		vec4 g1 = texture(splat1, uv);
		vec4 g2 = texture(splat2, uv);
		w[0] = g0.r; w[1] = g0.g; w[2] = g0.b; w[3] = g0.a;
		w[4] = g1.r; w[5] = g1.g; w[6] = g1.b; w[7] = g1.a;
		w[8] = g2.r; w[9] = g2.g; w[10] = g2.b;
		pflaster = g2.g;
		felsnah = g2.a;
	}
	// Felsnähe (Fels R1, Stadtansicht.Felsboden.cs): Auf Karten mit Felsen wird die Wiese um und zwischen den Flecken aus Fels und Kies steinig und
	// mager – Kies, Erde und etwas Fels in Buchten aus zwei Rauschen. So verbinden sich die Flecken benachbarter Stücke, und ihr Rand franst aus.
	if (felsnah > 0.0 && boden_gestein_an > 0.0) {
		float rf = rausch(welt * 0.55 + 9.1) * 0.65 + rausch(welt * 2.1 + 1.3) * 0.35;
		float steinig = smoothstep(0.3, 0.8, felsnah + (rf - 0.5) * 0.9) * w[T_WIESE] * 0.8 * boden_gestein_an;
		w[T_WIESE] -= steinig;
		w[T_KIES] += steinig * 0.5;
		w[T_ERDE] += steinig * 0.3;
		w[T_FELS] += steinig * 0.2;
	}
	// die Wegeschicht zuerst: Ganz im Pflaster der Stadt braucht es den Boden darunter nicht
	vec4 ws = vec4(1.0, 1.0, 0.25, 0.0);
	vec4 info = vec4(0.0, 1.0, 0.0, 1.0);
	vec4 sp = vec4(1.0, 1.0, 0.0, 0.0);
	if (wege_an) {
		ws = texture(wege, (welt - wege_ursprung + vec2(WEG_TEXEL)) / (WEG_BILD * WEG_TEXEL));
		info = texture(wege_info, (welt - wege_ursprung + vec2(1.0)) / WEG_INFO);
		sp = texture(wege_spur, (welt - wege_ursprung + vec2(WEG_TEXEL)) / (WEG_BILD * WEG_TEXEL));
		// Wo eine Spurlinie endet oder eine andere an ihre Stelle tritt, springt der Wert zwischen zwei Bildpunkten der Schicht; gefiltert läge
		// dort eine Rille quer über dem Weg. Ein echter Abstand ändert sich höchstens um einen Meter je Meter: steiler heißt Sprung, dort keine Rille.
		vec2 meter = vec2(max(length(dpx.xz), 1e-4), max(length(dpy.xz), 1e-4));
		vec4 steil = max(abs(dFdx(sp)) / meter.x, abs(dFdy(sp)) / meter.y) * vec4(2.55, 2.55, 1.0, 1.0);
		sp.b *= 1.0 - smoothstep(1.4, 2.2, max(steil.r, steil.b * 2.0));
		sp.a *= 1.0 - smoothstep(1.4, 2.2, max(steil.g, steil.a * 2.0));
		// Pflaster stößt hart an Erde (Stadttor, Ende eines Pflasterstücks): Gefiltert läge dazwischen ein Streifen der Stufe 2 (Kies). Ein echter
		// Übergang der Stufe ist flach (3 m); wo sie steil springt, gilt die nächste Seite.
		float st = ws.b * 4.0;
		float hart = smoothstep(2.0, 4.0, max(abs(dFdx(st)) / meter.x, abs(dFdy(st)) / meter.y));
		if (st > 1.0 && st < 3.0) ws.b = mix(st, st < 2.0 ? 1.0 : 3.0, hart) * 0.25;
	}
	// Absatz am Rand des Pflasters (PR #218, Hoch): Die Straße liegt PFLASTER_ABSATZ über dem Boden. Aus schrägem Blick sieht man ihre Oberseite weiter zur
	// Kamera hin (der Blickstrahl trifft sie, bevor er den Boden erreicht) und auf der abgewandten Seite die Kante als dunklen Streifen.
	float absatz_seite = 0.0;
#if BODEN_STUFE >= 2
	if (wege_an && boden_pom > 0.0) {
		vec2 hoch = boden_blick.xz / max(boden_blick.y, 0.2) * PFLASTER_ABSATZ;
		vec4 wt = texture(wege, (welt + hoch - wege_ursprung + vec2(WEG_TEXEL)) / (WEG_BILD * WEG_TEXEL));
		float e0 = ws.g * 8.0 - 6.0, et = wt.g * 8.0 - 6.0;
		float pf0 = (1.0 - smoothstep(-0.03, 0.03, e0)) * step(2.5, ws.b * 4.0);
		float pft = (1.0 - smoothstep(-0.03, 0.03, et)) * step(2.5, wt.b * 4.0);
		ws = mix(ws, wt, pft);
		absatz_seite = pf0 * (1.0 - pft);
	}
#endif
	// Marktplatz: Gemaltes Pflaster in der Mauer bleibt Pflaster. Der Grund dort ist kein Lehm, und die Wege, die unter dem Platz enden, bleiben unsichtbar.
	// stadtgrund bleibt für das Wetter (Nässe und Schnee wie in den Gassen) erhalten.
	float stadtgrund = info.b;
	float marktpflaster = smoothstep(0.3, 0.7, pflaster) * smoothstep(0.3, 0.7, stadtgrund);
	info.b *= 1.0 - marktpflaster;
	// am Rand des Pflasters kein grüner Saum: In der Mauer gibt es keine Wiese, ihr Anteil geht an den Lehm
	if (stadtgrund > 0.0) {
		w[T_LEHM] += w[T_WIESE] * stadtgrund;
		w[T_WIESE] *= 1.0 - stadtgrund;
	}
	// Gemalte Beete und Höfe in der Mauer (Erde, Moos, Mist: Gärten, Misthaufen) bleiben sichtbar: Dort gilt der Lehm der Stadt nicht, sonst übermalt er
	// sie ganz (Kleinkram 2.11.2026: die Deutzer Gärten hoben sich nicht vom Lehm ab). Wiese und Lehm zählen nicht – das war schon Lehm.
	info.b *= 1.0 - clamp(w[T_ERDE] + w[7] + w[10], 0.0, 1.0);
	bool nur_stadt = info.b > 0.996;
	// Marktplatz: wie weit gilt er hier (markt_platz: Fläche, markt_am: mit dem Rand des Pflasters), wie weit liegt seine Mitte über allem (markt_drin)? Ganz in der Mitte braucht es den Boden darunter nicht.
	float markt_platz = 0.0;
	float markt_am = 0.0;
	float markt_drin = 0.0;
	vec3 markt_d = vec3(-10.0, 1.0, 0.0);
	float markt_px = max(length(dpx.xz), length(dpy.xz));
	if (maerkte_zahl > 0 && pflaster > 0.02 && stadtgrund > 0.3) {
		for (int i = 0; i < maerkte_zahl; i++) {
			vec2 q = welt - maerkte[i].xy;
			q = abs(vec2(dot(q, maerkte_achsen[i].xy), dot(q, maerkte_achsen[i].zw))) - maerkte[i].zw;
			markt_platz = max(markt_platz, 1.0 - smoothstep(0.5, 2.0, max(q.x, q.y)));
		}
		markt_am = markt_platz * marktpflaster;
		vec2 u = (welt - markt_feld.xy) * markt_feld.zw;
		if (markt_steine > 0.0 && markt_am > 0.0 && min(u.x, u.y) > 0.0 && max(u.x, u.y) < 1.0) {
			markt_d = textureLod(markt_mitte, u, 0.0).rgb;
			markt_drin = smoothstep(-0.004 - 0.5 * markt_px, 0.004 + 0.5 * markt_px, markt_d.r + RANDSTEIN_BREIT) * markt_am;
		}
	}
	bool nur_mitte = markt_drin > 0.999;

	// Fels am Hang: ab etwa 35° Gefälle tritt er von selbst hervor (die Grenze leicht unregelmäßig). Er wird nach den übrigen Texturen
	// darübergelegt (in Hoch dreiseitig abgetastet); gemalter Fels am Hang gehört dazu.
	float hang = 0.0;
	if (n.y < HANG_AB + 0.03) hang = smoothstep(HANG_AB, HANG_VOLL, n.y + (rausch(welt * 0.35) - 0.5) * 0.06);
	float fels = 0.0;
	if (hang > 0.0) {
		fels = hang + (1.0 - hang) * w[T_FELS];
		float rest = 1.0 - w[T_FELS];
		w[T_FELS] = 0.0;
		if (rest > 0.01) for (int i = 0; i < 11; i++) w[i] /= rest;
		else w[T_WIESE] = 1.0;
	}

	// unregelmäßige Grenzen: ein langsames Rauschen verschiebt, wer wo gewinnt
	float rn = 0.5;
	if (gemalt) rn = rausch(welt * 0.45) * 0.6 + rausch(welt * 1.7) * 0.4;
	vec4 fh = vec4(0.0);
	vec3 nw = vec3(0.0);
	float rau = 0.0;
	float gr = 0.0; // Rang des Bodens (gewichtet), für die Ränder der Wege
	float wiese = w[T_WIESE];
	float schatten_kante = 0.0; // Schritt 5i: vor dem Überhang der Wiese (ab Mittel)
	if (nur_stadt || nur_mitte) {
		wiese = 0.0;
		nw = n;
	} else {
#if BODEN_STUFE == 0
		float summe = 0.0;
		for (int i = 0; i < 11; i++) {
			if (w[i] < 0.012) continue;
			Schicht s = eben_gestein(i, welt, n, dpx.xz, dpy.xz);
			float gewinn = w[i] * (0.55 + s.fh.a * 0.9 + (hash(vec2(float(i), 3.0)) - 0.5) * (rn - 0.5) * 1.6);
			gewinn = max(gewinn, 0.0) * w[i];
			fh += s.fh * gewinn;
			rau += s.rau * gewinn;
			gr += RANG[i] * gewinn;
			summe += gewinn;
		}
		fh /= max(summe, 0.0001);
		rau /= max(summe, 0.0001);
		gr /= max(summe, 0.0001);
		nw = n;
#else
		// Höhenmischung mit Rangfolge über die (höchstens) drei stärksten Texturen
		int nr[3] = int[](-1, -1, -1);
		float an[3] = float[](0.0, 0.0, 0.0);
		for (int i = 0; i < 11; i++) {
			float a = w[i];
			if (a < 0.012) continue;
			int k = i;
			for (int j = 0; j < 3; j++) {
				if (a > an[j]) {
					float ta = an[j];
					int tk = nr[j];
					an[j] = a;
					nr[j] = k;
					a = ta;
					k = tk;
				}
			}
		}
		if (nr[1] < 0) {
			// nur eine Textur: nichts zu mischen
			Schicht s = eben_gestein(nr[0], welt, n, dpx.xz, dpy.xz);
			fh = s.fh;
			nw = s.n;
			rau = s.rau;
			gr = RANG[nr[0]];
		} else {
			vec4 sfh[3];
#if BODEN_STUFE >= 2
			vec3 sn[3];
			float sr[3];
#endif
			float sc[3] = float[](-9.0, -9.0, -9.0);
			float hoechst = -9.0;
			for (int j = 0; j < 3; j++) {
				if (nr[j] < 0) break;
				Schicht s = eben_gestein(nr[j], welt, n, dpx.xz, dpy.xz);
				sfh[j] = s.fh;
#if BODEN_STUFE >= 2
				sn[j] = s.n;
				sr[j] = s.rau;
#endif
				sc[j] = an[j] + HOEHE_GEWICHT * s.fh.a + RANG[nr[j]] + (hash(vec2(float(nr[j]), 3.0)) - 0.5) * (rn - 0.5) * 0.4;
				// der Rand der Wiese ausgefranst (feine Halmbüschel, etwa 15 cm)
				if (nr[j] == T_WIESE) sc[j] += (rausch(welt * 7.0) - 0.5) * 2.0 * WIESE_FRANSEN;
				hoechst = max(hoechst, sc[j]);
			}
			// der Übergang wird mit der Entfernung etwas breiter (weit weg flimmert eine scharfe Grenze)
			float breite = UEBERGANG + 0.25 * length(vec2(length(dpx), length(dpy)));
			float summe = 0.0;
			for (int j = 0; j < 3; j++) {
				if (nr[j] < 0) break;
				float b = max(sc[j] - hoechst + breite, 0.0);
				fh += sfh[j] * b;
#if BODEN_STUFE >= 2
				nw += sn[j] * b;
				rau += sr[j] * b;
#else
				rau += 0.95 * b;
#endif
				gr += RANG[nr[j]] * b;
				summe += b;
			}
			fh /= summe;
			// die dunkle Kante vor dem Überhang: auf dem, was die Wiese knapp nicht mehr deckt
			for (int j = 0; j < 3; j++) {
				if (nr[j] != T_WIESE) continue;
				float bw = max(sc[j] - hoechst + breite, 0.0) / summe;
				schatten_kante = (1.0 - smoothstep(0.0, SCHATTENKANTE, hoechst - sc[j])) * (1.0 - bw);
			}
			fh.rgb *= 1.0 - SCHATTEN_DUNKEL * schatten_kante;
#if BODEN_STUFE >= 2
			nw = normalize(nw);
#else
			nw = n;
#endif
			rau /= summe;
			gr /= summe;
		}
#endif

	}

	if (fels > 0.0) {
		Schicht f = hangfels(p3, n, dpx, dpy);
#if BODEN_STUFE == 0
		float m = fels;
#else
		float m = hmisch(fels, f.fh.a, RANG[T_FELS], fh.a, gr, UEBERGANG);
#endif
		fh = mix(fh, f.fh, m);
		nw = normalize(mix(nw, f.n, m));
		rau = mix(rau, f.rau, m);
		gr = mix(gr, RANG[T_FELS], m);
		wiese *= 1.0 - m;
	}

	// Makro-Variation: große Flecken heller und dunkler, auf der Wiese trockene (gelbliche) und satte Stellen – von weit oben keine Kacheln
	vec3 roh = fh.rgb;
	fh.rgb = makro_farbe(fh.rgb, welt, wiese, BODEN_STUFE >= 2);
	fh.rgb = mix(fh.rgb, jahreszeit_wiese(fh.rgb), wiese); // die Wiese je Jahreszeit (wetter.gdshaderinc)
	if (teppich > 0.0 && wiese > 0.0) fh.rgb *= 1.0 - teppich * wiese * mix(0.1, 0.24, gras_horst(welt));

	vec3 farbe = fh.rgb;
	float hoehe = 0.0; // Unebenheit in Metern, wirkt nur aufs Licht (Wege; in Hoch ohne Normalenbild auch die Texturhöhe)
	vec2 gassenpflaster = vec2(0.0);
	float auf_weg = 0.0; // für das Wetter: 1 mitten auf einem Weg (dort ist der Schnee ausgetreten, dort stehen Pfützen)
	if (wege_an) {
		float e = ws.g * 8.0 - 6.0;
		auf_weg = (1.0 - smoothstep(-0.35, 0.15, e)) * (1.0 - marktpflaster);
		float kante = max(fwidth(e), 0.02); // außerhalb der Verzweigung: Ableitungen brauchen alle Nachbarpunkte
		// in der Mauer (Schritt 5j): festgetretener Lehm als Grund, die Gassen sind gepflastert (mitten in einer Gasse sieht man den Lehm nicht)
		if (info.b > 0.004 && e > -0.35) {
			Schicht l = stadtlehm(welt, n, dpx.xz, dpy.xz, hoehe);
			farbe = mix(farbe, l.fh.rgb, info.b);
			fh.a = mix(fh.a, l.fh.a, info.b);
			gr = mix(gr, RANG[T_LEHM], info.b);
			nw = normalize(mix(nw, l.n, info.b));
			rau = mix(rau, l.rau, info.b);
		}
		if (e < 1.9 && marktpflaster < 0.999) { // ganz im Pflaster eines Platzes sieht man den Weg darunter nicht
			vec4 wg = weg(p3, n, dpx, dpy, kante, vec4(farbe, fh.a), gr, wiese, rau, e, ws.r * 10.0, ws.b * 4.0, sp, info.r, info.g, pflaster,
					info.b, info.a * 4.0, hoehe, nw, gassenpflaster);
			farbe = mix(wg.rgb, farbe, marktpflaster);
			rau = mix(wg.a, rau, marktpflaster);
			farbe *= 1.0 - 0.62 * absatz_seite; // die Seite des Absatzes liegt im Schatten
		}
	}
	// Marktplatz: Der Fahrring und die Zugänge sind eine Fläche mit den Gassen (Pflaster, Schmutz, im Winter freigetreten), in der Mitte liegt gröberer Stein
	float markt_weg = 0.0;
	if (markt_platz > 0.0) {
		float fl = rausch(welt * 0.35);
		float fn = rausch(welt * 3.3) - 0.5;
		float schmutz = clamp(0.4 + 0.8 * (fl - 0.5) + 0.3 * fn, 0.0, 1.0); // wie in weg()
		farbe = mix(farbe, roh * mix(vec3(1.0), vec3(0.82, 0.77, 0.7), schmutz), markt_am);
		hoehe *= 1.0 - markt_am;
		if (markt_drin > 0.0) {
			float flach;
			Schicht s = marktmitte(welt, n, dpx.xz, dpy.xz, markt_d.r, (atan(markt_d.b, markt_d.g) / TAU + 0.5) * markt_steine, markt_px, flach);
			farbe = mix(farbe, s.fh.rgb * mix(vec3(1.0), vec3(0.9, 0.87, 0.83), schmutz), markt_drin);
			fh.a = mix(fh.a, s.fh.a, markt_drin);
			rau = mix(rau, s.rau, markt_drin);
			nw = normalize(mix(nw, s.n, markt_drin));
			hoehe += flach * markt_drin;
		}
		// Schnee: auf dem Ring wie in den Gassen, zur Mitte hin mit unregelmäßigem Saum. Neben einer Gasse zählt schon der auslaufende Rand des Pflasters
		// mit, sonst bliebe zwischen Gasse und Platz ein Strich Schnee liegen.
		if (wetter_schnee > 0.001) {
			float saum = wege_an ? (1.0 - smoothstep(0.6, 1.2, ws.g * 8.0 - 6.0)) * smoothstep(0.02, 0.25, pflaster) * stadtgrund * markt_platz : 0.0;
			markt_weg = max(markt_am, saum) * (1.0 - smoothstep(-1.1, 0.9, markt_d.r + (fl - 0.5) * 1.2 + fn * 0.8));
		}
	}
	// Nasse Tropfkante: Abstand zur nächsten Traufkante aus dem Bild um den Blickpunkt; zu seinem Rand hin (letzte 4 m) blendet sie aus
	vec2 traufe = vec2(9.0, 0.0);
	if (traufe_feld.w > 0.001) {
		vec2 tu = (welt - traufe_feld.xy) * traufe_feld.z;
		vec2 rand = min(tu, 1.0 - tu) / traufe_feld.z;
		float drin = smoothstep(0.0, 4.0, min(rand.x, rand.y));
		if (drin > 0.0) traufe = vec2(textureLod(traufe_maske, tu, 0.0).r * TRAUFE_WEIT, traufe_feld.w * drin);
	}
	// Wetter: Nässe, Pfützen (in Hoch mit Regenringen), Tropfkante und Schnee (wetter.gdshaderinc)
	vec3 leuchten = vec3(0.0);
	// Schneetextur (nur mit den privaten Texturen, schnee_privat; sonst bleibt sch_f.a = 0 und der Schnee bekommt sein Rauschen in wetter.gdshaderinc):
	// Kachel-Brechung wie bei den Bodentexturen (schnee_lesen), ohne feste Wiederholung
	vec4 sch_f = vec4(0.0);
	vec3 sch_n = vec3(0.0);
	if (schnee_privat && wetter_schnee > 0.001) schnee_lesen(welt, dpx.xz, dpy.xz, sch_f, sch_n);
	float wetterhoehe = fh.a;
	// Im Gassenkern fehlt die Grundschicht (nur_stadt). Für Regen zählt das Relief der Steine
	// wie am Markt, ohne zusätzliche Wegpfützen. Schnee behält die ausgetretene Wegmitte.
	if (wetter_naesse > 0.001 && wetter_schnee <= 0.001) {
		float deckung = gassenpflaster.x * (1.0 - marktpflaster);
		wetterhoehe = mix(fh.a, gassenpflaster.y, deckung);
		auf_weg *= 1.0 - deckung;
	}
	if (wetter_schnee > 0.001) auf_weg = min(auf_weg + markt_weg, 1.0);
	wetter_boden(farbe, rau, nw, leuchten, welt, n, auf_weg, stadtgrund, 1.0 - wetterhoehe, wiese, BODEN_STUFE, TIME, traufe, clamp(land, 0.0, 1.0), sch_f, sch_n);
	ALBEDO = farbe;
	EMISSION = leuchten;
	ROUGHNESS = clamp(rau, 0.0, 1.0);
#if BODEN_STUFE >= 2
	if (!nr_da) hoehe += fh.a * 0.025;
	nw = normalize(nw + (hang_betont(n) - n));
	NORMAL = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz);
	{
#else
	NORMAL = normalize((VIEW_MATRIX * vec4(hang_betont(n), 0.0)).xyz);
	if (wege_an) {
#endif
		// Höhe als Unebenheit im Licht (Bump-Mapping über Ableitungen, Mikkelsen 2010)
		vec3 vx = dFdx(VERTEX);
		vec3 vy = dFdy(VERTEX);
		vec3 r1 = cross(vy, NORMAL);
		vec3 r2 = cross(NORMAL, vx);
		float det = dot(vx, r1);
		vec3 grad = sign(det) * (dFdx(hoehe) * r1 + dFdy(hoehe) * r2);
		NORMAL = normalize(abs(det) * NORMAL - grad);
	}
}
