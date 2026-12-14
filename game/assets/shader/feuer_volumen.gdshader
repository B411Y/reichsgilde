// Feuer 3D: Raymarch durch eine 3D-Texturfolge (Combust-Hausbrand, RGF3: R = Dichte, G = Flamme, Wert = max * Byte^2).
// Gezeichnet wird ein Quader (BoxMesh in Groesse des Volumens) mit cull_front: die Rueckseiten, damit der Rauch auch von innen
// (Kamera im Quader) richtig erscheint. Fuer jedes Pixel:
//   1. Strahl Kamera -> Pixel im Raum des Quaders, Schnitt mit dem Quader (Slab-Verfahren).
//   2. Tiefe der Szene (hint_depth_texture) begrenzt den Strahl: das Haus verdeckt den Rauch dahinter.
//   3. Marsch mit festen Schritten (Uniform schritte), Startpunkt je Pixel verschoben (Jitter gegen Streifen).
//   4. Je Probe: Dichte und Flamme aus zwei Zeitbildern gemischt (bild_a, bild_b, mischung).
//      Rauch: Extinktion Beer-Lambert, Licht der Sonne mit kurzem Lichtmarsch (Selbstschatten) und Henyey-Greenstein-Streuung,
//      Umgebungslicht, Feuerschein von unten. Flamme: Eigenleuchten nach Schwarzkoerper-Rampe.
//   5. Abbruch, wenn der Rauch deckt (Durchlass < 1 %).
// Ausgabe: Farbe und Deckung (blend_mix; Farbe durch Deckung geteilt, damit das Ergebnis vormultipliziert stimmt).
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_front, fog_disabled, shadows_disabled;

uniform sampler3D bild_a : filter_linear, repeat_disable;
uniform sampler3D bild_b : filter_linear, repeat_disable;
uniform float mischung = 0.0;                 // 0 = bild_a ... 1 = bild_b (zeitliche Interpolation)
uniform sampler2D tiefe : hint_depth_texture, filter_nearest, repeat_disable;

uniform vec3 groesse = vec3(12.0, 16.0, 12.0);   // Quader in Metern (Raum des Knotens, vor dem Massstab)
uniform float dichte_max = 1.61;
uniform float flamme_max = 1.87;

// Qualitaet
uniform int schritte = 96;                    // Proben entlang des Sichtstrahls
uniform int licht_schritte = 5;               // Proben Richtung Sonne (Selbstschatten)
uniform float licht_weite = 4.0;              // Meter, so weit schaut der Lichtmarsch
uniform float jitter = 1.0;                   // 0 = aus, 1 = Startpunkt je Pixel verschoben

// Rauch
uniform float dichte_skala = 4.12;            // Extinktion je Meter und Dichteeinheit (Combust density_scale)
uniform float deckung = 1.3;                  // zusaetzlicher Faktor auf die Extinktion
uniform vec3 rauch_farbe : source_color = vec3(0.50, 0.49, 0.48);   // Albedo des Rauchs
uniform float streu_g = 0.2;                  // Henyey-Greenstein: >0 vorwaerts (Gegenlicht hell)
uniform float weich = 0.4;                    // Anteil "Vielfachstreuung": Schatten weniger hart
uniform vec3 sonne_richtung = vec3(0.0, 1.0, 0.0);   // Welt, zur Sonne hin
uniform vec3 sonne_farbe = vec3(1.0);         // Farbe * Energie
uniform vec3 umgebung_farbe = vec3(0.35);     // Farbe * Energie
uniform vec3 umgebung_min = vec3(0.035, 0.04, 0.055);   // Mindesthelligkeit (Nacht: Rauch nicht ganz schwarz, wie mond_farbe der Bildfolge)
uniform float tag = 1.0;                      // 0 Nacht ... 1 Tag (vom Skript)
uniform float rand_weich = 0.12;              // Anteil des Quaders, ueber den die Dichte an Seiten und Decke ausklingt (alt 0,05)
uniform float rand_rauschen = 0.6;            // 0 = glatte Ausblendung, 1 = Grenze stark verwackelt (Rauschen, kein gerader Kasten)
uniform float rauschen_groesse_m = 1.6;       // Groesse der Rauschflecken in Metern
uniform float rauschen_tempo = 0.35;          // Meter je Sekunde, mit denen das Rauschen nach oben wandert
uniform float oben_start_m = 10.0;            // ab dieser Hoehe (m im Volumen) duennt der Rauch aus ...
uniform float oben_ende_m = 14.5;             // ... und ist hier ganz weg (F5-Domaene 16 m; alte Daten: 20 / 23,5)

// Flamme
uniform float flamme_staerke = 3.6;           // Combust flame_intensity 4,7; kleiner, damit die Flamme nicht im Bloom weiss ausbrennt
uniform float flamme_k_max = 0.8;             // hoechste Temperaturstufe der Rampe (1 = gelbweiss); kleiner = oranger
uniform float flamme_hell_kurve = 1.0;        // Helligkeitsanstieg mit der Temperatur (alt fest 1,6 * k^3)
uniform float flamme_saett = 1.15;            // >1 kraeftigere Farbe (Abstand zum Grau vergroessert)
uniform float flamme_nacht = 0.55;            // Faktor nachts (wie die Bildfolge: bei Tag heller, nachts nicht ueberstrahlt)
uniform float flamme_schwelle = 0.06;         // ab diesem Anteil von flamme_max leuchtet es
uniform float flamme_knie = 0.55;             // Breite des Uebergangs (smoothstep)
uniform float flamme_hoehe_m = 9.0;           // ueber dieser Hoehe (m im Volumen) klingt die Flamme aus
uniform float flamme_durchlass = 0.35;        // Flamme selbst deckt weniger: Rauch im Flammenbereich wird dünner

// Feuerschein auf dem Rauch (Licht der Flamme von unten)
uniform vec3 glut_farbe : source_color = vec3(1.0, 0.38, 0.10);
uniform float glut_staerke = 2.5;
uniform vec3 glut_mitte = vec3(0.0, 1.4, 0.0);   // Meter, Raum des Volumens (Ursprung Mitte der Bodenflaeche)
uniform float glut_radius = 3.0;
uniform float glut_tag = 0.35;                // Faktor bei Tag (Tageslicht ueberwiegt)
uniform float glut_flacker = 1.0;             // vom Skript: Helligkeit des aktuellen Bildes (um 1)

varying vec3 v_lok;        // Ecke des Quaders, Raum des Volumens (Ursprung Mitte der Bodenflaeche)
varying vec3 v_kam;        // Kamera, Raum des Volumens
varying vec3 v_sonne;      // Richtung zur Sonne, Raum des Volumens (normiert)
varying float v_mass;      // Welt-Meter je Volumen-Meter (Massstab des Knotens)

void vertex() {
	mat4 inv = inverse(MODEL_MATRIX);
	vec3 verschub = vec3(0.0, groesse.y * 0.5, 0.0);   // Mesh liegt mittig, Volumen beginnt am Boden
	v_lok = VERTEX + verschub;
	// Orthokamera: jeder Pixel beginnt an einer anderen Stelle der Kameraebene.
	if (PROJECTION_MATRIX[3][3] > 0.5) {
		vec4 blick = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
		v_kam = (inv * INV_VIEW_MATRIX * vec4(blick.xy, 0.0, 1.0)).xyz + verschub;
	} else {
		v_kam = (inv * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz + verschub;
	}
	v_sonne = normalize((inv * vec4(sonne_richtung, 0.0)).xyz);
	v_mass = length(MODEL_MATRIX[0].xyz);
}

// Wertrauschen 3D (billig, ohne Textur), Ergebnis 0..1
float hash3(vec3 p) {
	p = fract(p * 0.3183099 + vec3(0.1, 0.17, 0.13));
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float rauschen3(vec3 x) {
	vec3 i = floor(x);
	vec3 f = fract(x);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1.0, 0.0, 0.0)), f.x), mix(hash3(i + vec3(0.0, 1.0, 0.0)), hash3(i + vec3(1.0, 1.0, 0.0)), f.x), f.y),
		mix(mix(hash3(i + vec3(0.0, 0.0, 1.0)), hash3(i + vec3(1.0, 0.0, 1.0)), f.x), mix(hash3(i + vec3(0.0, 1.0, 1.0)), hash3(i + vec3(1.0, 1.0, 1.0)), f.x), f.y), f.z);
}

vec2 probe(vec3 p) {
	vec3 uvw = p / groesse + vec3(0.5, 0.0, 0.5);
	vec2 a = texture(bild_a, uvw).rg;
	vec2 b = texture(bild_b, uvw).rg;
	vec2 v = mix(a, b, mischung);
	v = v * v * vec2(dichte_max, flamme_max);
	// Seiten und Decke weich ausklingen lassen (kein Kasten sichtbar); unten nicht (Emitter, Boden).
	// Abstand zum naechsten Rand (Seiten, Decke) in Anteilen des Quaders; Hoehen-Ausblendung in Metern.
	float rand = min(min(min(uvw.x, 1.0 - uvw.x), min(uvw.z, 1.0 - uvw.z)), 1.0 - uvw.y);
	float hoehe_anteil = (p.y - oben_start_m) / max(oben_ende_m - oben_start_m, 0.01);
	float r = 1.0;
	if (rand < rand_weich * 1.5 || hoehe_anteil > -0.3) {
		// nur in Randnaehe rechnen (spart Zeit): Rauschen verschiebt die Grenze, damit sie nicht gerade ist
		float n = rauschen3((p - vec3(0.0, rauschen_tempo * TIME, 0.0)) / rauschen_groesse_m) * 0.65
			+ rauschen3((p - vec3(0.0, rauschen_tempo * 1.7 * TIME, 0.0)) / (rauschen_groesse_m * 0.4)) * 0.35;
		float w = (n - 0.5) * rand_rauschen;
		r = smoothstep(0.0, rand_weich, rand + w * rand_weich)
			* (1.0 - smoothstep(0.0, 1.0, hoehe_anteil + w * 0.6));
	}
	return v * r;
}

float hg(float c, float g) {
	float g2 = g * g;
	return (1.0 - g2) / (4.0 * PI * pow(max(1.0 + g2 - 2.0 * g * c, 1e-4), 1.5));
}

// Schwarzkoerper-Rampe F5, k = 0 (dunkelrot) ... 1 (gelb-orange); kraeftiger orange als die alte Rampe (oben 1,0/0,85/0,55 = weisslich).
// Blau bleibt fast null, Gruen steigt nur bis 0,62: Bloom und Tonemapping im Spiel pruefen.
vec3 schwarzkoerper(float k) {
	k = min(k, flamme_k_max);
	vec3 c1 = vec3(0.50, 0.03, 0.0);
	vec3 c2 = vec3(1.0, 0.18, 0.0);
	vec3 c3 = vec3(1.0, 0.38, 0.03);
	vec3 c4 = vec3(1.0, 0.62, 0.16);
	vec3 c = k < 0.35 ? mix(c1, c2, k / 0.35) : (k < 0.7 ? mix(c2, c3, (k - 0.35) / 0.35) : mix(c3, c4, (k - 0.7) / 0.3));
	float grau = dot(c, vec3(0.2126, 0.7152, 0.0722));
	c = max(mix(vec3(grau), c, flamme_saett), vec3(0.0));
	return c * (0.15 + flamme_hell_kurve * k * k * k);
}

void fragment() {
	vec3 ro = v_kam;
	vec3 rd = normalize(v_lok - v_kam);
	// Schnitt mit dem Quader [-g/2, g/2] x [0, gy] x [-g/2, g/2]
	vec3 lo = vec3(-groesse.x * 0.5, 0.0, -groesse.z * 0.5);
	vec3 hi = vec3(groesse.x * 0.5, groesse.y, groesse.z * 0.5);
	// Auch bei exakt achsenparallelen Strahlen kein 0 * unendlich am Rand.
	vec3 inv_d = mix(vec3(-1.0), vec3(1.0), step(vec3(0.0), rd)) / max(abs(rd), vec3(1e-7));
	vec3 t0 = (lo - ro) * inv_d;
	vec3 t1 = (hi - ro) * inv_d;
	vec3 tmin = min(t0, t1);
	vec3 tmax = max(t0, t1);
	float tn = max(max(tmin.x, tmin.y), max(tmin.z, 0.0));
	float tf = min(min(tmax.x, tmax.y), tmax.z);
	// Tiefe der Szene: Abstand Kamera -> Flaeche entlang dieses Pixels, in Volumen-Metern
	float z = texture(tiefe, SCREEN_UV).x;
	#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	z = z * 2.0 - 1.0;
	#endif
	vec4 sicht = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0);
	float t_szene = (PROJECTION_MATRIX[3][3] > 0.5 ? -sicht.z : length(sicht.xyz)) / (sicht.w * v_mass);
	tf = min(tf, t_szene);
	if (tf <= tn) {
		discard;
	}
	float dt = (tf - tn) / float(schritte);
	dt = max(dt, 0.02);
	float zufall = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
	float t = tn + dt * zufall * jitter;

	vec3 rd_welt = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz) * -1.0;
	float phase = hg(dot(rd_welt, normalize(sonne_richtung)), streu_g) * 4.0 * PI;   // 1 = gleichmaessig
	float sig_m = dichte_skala * deckung * v_mass;     // Extinktion je Volumen-Meter
	float l_dt = licht_weite / float(max(licht_schritte, 1));

	vec3 farbe = vec3(0.0);
	float durchlass = 1.0;
	for (int i = 0; i < schritte; i++) {
		if (t >= tf || durchlass < 0.01) {
			break;
		}
		vec3 p = ro + rd * t;
		vec2 df = probe(p);
		float hoch_m = p.y;
		float f_anteil = df.y / flamme_max * glut_flacker;
		float f = smoothstep(flamme_schwelle, flamme_schwelle + flamme_knie, f_anteil)
			* (1.0 - smoothstep(flamme_hoehe_m * 0.5, flamme_hoehe_m, hoch_m));
		float d = df.x * (1.0 - flamme_durchlass * f);
		float schritt = min(dt, tf - t);
		if (d > 0.002 || f > 0.001) {
			float a = 1.0 - exp(-d * sig_m * schritt);
			vec3 licht = vec3(0.0);
			if (a > 0.0005) {
				// Lichtmarsch zur Sonne (Selbstschatten)
				float od = 0.0;
				for (int k = 0; k < licht_schritte; k++) {
					vec3 q = p + v_sonne * (float(k) + 0.5) * l_dt;
					od += probe(q).x;
				}
				od *= l_dt * sig_m;
				float ts = mix(exp(-od), exp(-od * 0.25), weich);
				licht = sonne_farbe * ts * phase;
				licht += (umgebung_farbe + umgebung_min) * (0.35 + 0.65 * ts);
				float gd = length(p - glut_mitte);
				licht += glut_farbe * glut_staerke * mix(1.0, glut_tag, tag) * glut_flacker * exp(-gd / glut_radius) * (0.4 + 0.6 * ts);
			}
			vec3 emis = schwarzkoerper(f) * flamme_staerke * mix(flamme_nacht, 1.0, tag) * f * glut_flacker;
			// Eigenleuchten: Strahlung je Meter (Rauch davor schluckt sie ueber den Durchlass)
			farbe += durchlass * (a * rauch_farbe * licht + emis * schritt * v_mass);
			durchlass *= 1.0 - a;
		}
		t += dt;
	}
	float alpha = 1.0 - durchlass;
	if (alpha < 0.002 && dot(farbe, vec3(1.0)) < 0.002) {
		discard;
	}
	ALPHA = clamp(alpha, 0.0005, 1.0);
	ALBEDO = farbe / ALPHA;
}
