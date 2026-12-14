// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/bart_strand.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
// Test 27 (Kopie von bart_strand_n): Haut-Korrektur beim Zeichnen: Haarpunkte ab Vertex 2, die unter der verformten Haut liegen, werden entlang der Hautnormale herausgeschoben;
// Mundoeffnung als Hindernis. Haut = Anker-Dreieck je Vertex (Ruhe-Kopfnetz) mit Formschluessel-Verformung aus Deltatextur.
// Fassung n (Test 10): wie Fassung i, dazu Mitnahme: die Haarposition wird zur Wurzel hin um den Kopfdrehschritt seit dem letzten 60-Hz-Simulationsschritt nachgefuehrt (uniform kopf_delta),
// damit der Bartansatz bei hoher Bildrate nicht von der Haut wegschwebt, waehrend der Kopf glatt pro Bild dreht. Gewicht 1 bis mitnahme_voll, 0 ab mitnahme_ende (Anteil der Straehnenlaenge).
// Fassung i: wie bart_strand_h, aber Farbe aus dem Parameter haarfarbe (H1: je Figur als Instanzparameter) (gemeinsam mit den Zoepfen).
shader_type spatial;
// Kopie von addons/tressfx/shaders/tressfx_strand.gdshader fuer die Mischform (Fassung h): Straehne beginnt an der Wurzel duenn
// (wurzel_duenn der Breite, ueber wurzel_anteil der Laenge auf volle Breite) und blendet an der Wurzel weich ein (wurzel_fade).
// Depth pre-pass alpha: the solid core of every strand (alpha >= 0.99) writes depth in Godot's
// depth pre-pass, then the whole ribbon is alpha-blended on top. Overlapping strands accumulate
// coverage, the hair looks right without MSAA, and it casts shadows. The soft edges are not
// sorted; TressFX sorts them with its ShortCut/PPLL order-independent transparency (not ported).
// Before 0.2 this was `alpha_to_coverage, depth_draw_always`, which needs MSAA 4x and casts no
// visible hair shadows; a copy of this shader with that line brings the old look back.
render_mode world_vertex_coords, cull_disabled, depth_prepass_alpha;

// Set by TressFXHair: simulated vertices, xyz = world position, w = packed tangent.
uniform sampler2D positions : filter_nearest;
// Set by TressFXHair: one texel per strand, its texture coordinate on the body albedo.
uniform sampler2D strand_uvs : filter_nearest;
uniform int verts_per_strand = 8;
// Set by TressFXHair per mesh instance: strands are dealt into LOD_BUCKETS meshes, strand k of
// mesh b is global strand b + k * LOD_BUCKETS.
instance uniform int lod_bucket = 0;
const int LOD_BUCKETS = 4;

// TressFXStrandParameters / TressFXParameters (defaults from TressFXSettings.h).
uniform sampler2D base_albedo : source_color, hint_default_white, filter_linear_mipmap;
// Haarfarbe (sRGB, wie aus dem Charaktereditor): GEMEINSAMER Eingang fuer Bart und Zoepfe, je Figur als Instanzparameter (linear, HaarFarbe.Setzen).
instance uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);      // linear; je Figur per set_instance_shader_parameter (HaarFarbe.Setzen)
uniform float spitze_faktor = 1.1111; // Spitze = Haarfarbe mal Faktor
// Schalter (H1): 1 = Farbverlauf der Menschen-Vollbaerte (R5: dunkle Wurzel -> warme hellere Spitze), 0 = einfarbig mit Spitzenfaktor (Zwergenbaerte)
uniform float verlauf_an : hint_range(0.0, 1.0) = 0.0;
uniform vec3 wurzel_mult = vec3(0.45, 0.45, 0.45);
uniform vec3 spitze_mult = vec3(2.0, 1.75, 1.4);
uniform float verlauf_a = 0.10;
uniform float verlauf_b = 0.95;

uniform float tip_percentage = 0.0;
uniform float fiber_radius = 0.0021;
uniform float fiber_ratio = 0.463; // tip radius / root radius
uniform bool thin_tip = true;
uniform float expand_pixels = 0.71;
// Hair LOD (set by TressFXHair): fibers widen with distance to make up for dropped strands.
uniform float lod_start = 1.0;
uniform float lod_end = 5.0;
uniform float lod_width_multiplier = 1.0;
uniform float k_diffuse = 0.07;
uniform float k_spec1 = 0.0017; // primary (root-shifted) highlight, light coloured
uniform float spec_exp1 = 14.4;
uniform float k_spec2 = 0.072; // secondary (tip-shifted) highlight, hair coloured
uniform float spec_exp2 = 11.8;
uniform float cone_angle_deg = 10.0;
// ponytail: TressFX self-shadows with its own deep shadow map; darkening towards the root is
// the cheap stand-in. 0 disables.
uniform float root_shadow : hint_range(0.0, 1.0) = 0.5;
// Not in TressFX: per-strand brightness/tint jitter so the volume doesn't read as one flat
// mass, and a fade over the last part of each strand so tips don't end in hard stubs.
uniform float color_variation : hint_range(0.0, 1.0) = 0.3;
uniform float tip_fade : hint_range(0.0, 1.0) = 0.25;
uniform float wurzel_duenn : hint_range(0.0, 1.0) = 0.35;
uniform float wurzel_anteil : hint_range(0.01, 1.0) = 0.25;
uniform float wurzel_fade : hint_range(0.0, 0.5) = 0.06;
uniform mat4 kopf_delta = mat4(1.0);
uniform float mitnahme_voll : hint_range(0.0, 1.0) = 0.2;
uniform float mitnahme_ende : hint_range(0.0, 1.0) = 0.6;

varying vec3 v_tangent; // view space
varying vec3 v_color;
uniform bool haarnetz = false;
varying vec3 netz_ort;
varying float v_t; // 0 root .. 1 tip
varying float v_side; // -1 .. 1 across the ribbon
varying float v_half_width; // true strand half width, pixels
varying float v_expanded; // expanded half width, pixels
uniform float kenn_an = 0.0;      // Test 38: Messmodus: 1 = Kennfarbe ohne Licht, 2 = Haar nicht zeichnen
uniform vec3 kennfarbe = vec3(1.0);
uniform float drin_debug = 0.0;   // Test 38: Diagnose, 1 = markierte Haarpunkte gruen statt verworfen
uniform float drin_gross = 1.0;   // Test 38: Diagnose, Ellipsen vergroessern
uniform float starr = 0.0;
uniform float wurzel_haut = 0.0;      // Test 41d: 1 = Haaransatz (Wurzel und erste Segmente) bleibt am Hautpunkt des Anker-Dreiecks, auch bei Mimik
uniform float maske_an = 1.0;      // Test 41b: 0 = Maske aus (nur zum Vergleich)
uniform sampler2D maske : filter_nearest, hint_default_black, repeat_disable;      // Test 41: Maske der echten Mundoeffnung (R = Hohlraum, G = Unterlippenzone)       // Test 38: 1 = keine Hindernis-Korrektur (Schnurrbart-Ueberhang geht starr mit der Oberlippe)
varying float v_drin;
varying float v_unter;      // Test 41: 1 = Haar mit Wurzel unter der Unterlippe // Test 37: 1 = Haarpunkt liegt in der Mundoeffnung (wird im Fragment verworfen)

// Inverse of pack_tangent() in tressfx_sim.glsl (12+12 bit octahedral).
vec3 unpack_tangent(float p) {
	float x = floor(p / 4096.0);
	vec2 e = vec2(x, p - x * 4096.0) / 4095.0 * 2.0 - 1.0;
	vec3 n = vec3(e, 1.0 - abs(e.x) - abs(e.y));
	float t = max(-n.z, 0.0);
	n.xy += vec2(n.x >= 0.0 ? -t : t, n.y >= 0.0 ? -t : t);
	return normalize(n);
}

// TressFXStrands.hlsl GetExpandedTressFXVert. The mesh has no attributes: two ribbon vertices
// per hair vertex, so VERTEX_ID gives the hair vertex, the side and (with lod_bucket) the strand.

// ---- Test 27: Haut-Korrektur ----
uniform sampler2D anker : filter_nearest;     // je Leitstraehne eine Zeile: 2 Texel je Vertex (v0 v1 v2 vorzeichen | b1 b2 hmin gueltig)
uniform sampler2D formtex : filter_nearest;   // Breite = Netzpunkte; Zeile 0 = Ruhe, Zeile 1..16 = Formschluessel-Deltas (Kopfraum, m)
uniform float formw[16];
uniform int folge_n = 5;                      // Leit- plus Folgehaare je Leitstraehne
uniform float korrektur = 1.0;
uniform float max_schub = 0.012;
uniform int kand_n = 3;                       // genutzte Anker-Dreiecke je Vertex (bis 6)
uniform float klar_extra = 0.0;
uniform float schnurr_hoch = 0.0;            // Test 30: Schnurrbart-Spitzen enden vor der Oberlippe statt ueber der Mundoeffnung zu haengen
uniform float klar_min = 0.0003;           // Mindestabstand ueber der Haut (m)
uniform vec4 mund = vec4(0.0, -0.028, 0.02, 0.005);   // Mundoeffnung: Mitte xy, Halbachsen (m)
uniform float mund_z = 0.105;                 // Lippenebene (z im Kopfraum)
uniform float mund_an = 1.0;
// Fertigbau Zopfbart (Bandfang): Trichterhaar bleibt bei jeder Mimik im Lederband. band_mitte = Mitte der Bandoberkante je Zopf (Kopfraum),
// band_achsen = Halbachsen des Haarbuendels im Band (x, z). Punkte ausserhalb eines Kegels ueber dem Band werden waagrecht hineingezogen.
uniform int band_n = 0;
uniform vec3 band_mitte[2];
uniform vec2 band_achsen = vec2(0.0125, 0.0105);
uniform mat4 kopf_welt;       // Kopfhalter (Kopfraum -> Welt); die Haarpunkte liegen in Weltkoordinaten
uniform mat4 kopf_welt_inv;

vec3 netzpunkt(int v) {
	vec3 q = texelFetch(formtex, ivec2(v, 0), 0).xyz;
	for (int s = 0; s < 16; s++) {
		if (formw[s] != 0.0) {
			q += formw[s] * texelFetch(formtex, ivec2(v, s + 1), 0).xyz;
		}
	}
	return q;
}

float supernorm(vec2 v) {
	vec2 a = abs(v);
	return pow(a.x * a.x * a.x + a.y * a.y * a.y, 1.0 / 3.0);
}

// Kopfhaar. 0 behält den Bartpfad, 1 ist die Ruheform ohne Compute,
// 2 freie Spitzen, 3 offene Längen, 4 gemeinsame Zopfketten.
uniform int kopf_art = 0;
uniform bool kinnanker = false;
uniform sampler2D kopf_ruhe : filter_nearest, repeat_disable;
uniform float spitzen_ab = 0.7;
uniform int zopf_ab = 1664;
uniform bool zopf_paar = false;
uniform vec3 zopf_versatz[20];
uniform vec4 kapsel_a[3];
uniform vec4 kapsel_b[3];

vec3 kettenweg(int j, int start) {
	float u = clamp((float(j) - 5.0) * (9.0 / 26.0), 0.0, 9.0);
	int k = min(int(u), 8);
	return mix(zopf_versatz[start + k], zopf_versatz[start + k + 1], u - float(k));
}

// Auch die Folgehaare und interpolierten Spitzen außerhalb der Hüllen halten.
vec3 huelle(vec3 p) {
	for (int i = 0; i < 3; i++) {
		vec3 a = kapsel_a[i].xyz;
		vec3 ab = kapsel_b[i].xyz - a;
		vec3 lot = a + ab * clamp(dot(p - a, ab) / max(dot(ab, ab), 1e-10), 0.0, 1.0);
		vec3 d = p - lot;
		float r = kapsel_a[i].w + 0.0008;
		float l2 = dot(d, d);
		if (l2 < r*r) {
			p = lot + r * (l2 < 1e-12 ? vec3(0.0, 0.0, -1.0) : d * inversesqrt(l2));
		}
	}
	return p;
}

void kopfhaar(int strand, int gi, out vec3 p, out vec3 t) {
	int j = gi % verts_per_strand;
	// Das Addon rundet auf die nächste 64er-Gruppe auf und dupliziert die letzte Leitsträhne.
	int g = min(strand / folge_n, textureSize(kopf_ruhe, 0).y - 1);
	int f = strand % folge_n;
	vec3 lokal = texelFetch(kopf_ruhe, ivec2(j, g), 0).xyz;
	if (kinnanker) {
		// 41d-Hautdreieck. Vom bewegten Kinn zum freien Zopf weich auslaufen.
		vec3 ind = texelFetch(anker, ivec2(0, g), 0).xyz;
		vec2 bc = texelFetch(anker, ivec2(1, g), 0).xy;
		vec3 haut = netzpunkt(int(ind.x)) * (1.0 - bc.x - bc.y)
			+ netzpunkt(int(ind.y)) * bc.x + netzpunkt(int(ind.z)) * bc.y;
		vec3 ruhe = texelFetch(kopf_ruhe, ivec2(0, g), 0).xyz;
		float mit = 1.0 - smoothstep(1.0, g >= zopf_ab && kopf_art == 4 ? 6.0 : 25.0, float(j));
		lokal += (haut - ruhe) * mit;
	}
	if (f > 0) {
		lokal += texelFetch(kopf_ruhe, ivec2(31 + f, g), 0).xyz * (1.0 + 0.23 * float(j) / 32.0);
	}
	int a = max(j - 1, 0);
	int b = min(j + 1, 31);
	vec3 richtung = texelFetch(kopf_ruhe, ivec2(b, g), 0).xyz - texelFetch(kopf_ruhe, ivec2(a, g), 0).xyz;
	p = (kopf_welt * vec4(lokal, 1.0)).xyz;
	t = mat3(kopf_welt) * richtung;
	if (kopf_art == 4 && g >= zopf_ab && j >= 5) {
		int start = (zopf_paar && texelFetch(kopf_ruhe, ivec2(0, g), 0).x > 0.0) ? 10 : 0;
		p += kettenweg(j, start);
		t += kettenweg(b, start) - kettenweg(a, start);
		if (j > 5) { p = huelle(p); }
	}
	t = normalize(t);
	if (kopf_art == 2 || kopf_art == 3) {
		float u = float(j) / 31.0;
		float frei = smoothstep(spitzen_ab, spitzen_ab + 0.16, u);
		if (frei > 0.0) {
			ivec2 groesse = textureSize(positions, 0);
			if (groesse.x > 0 && gi < groesse.x * groesse.y) {
				vec4 sim = texelFetch(positions, ivec2(gi % groesse.x, gi / groesse.x), 0);
				if (dot(sim.xyz, sim.xyz) > 1e-12 && distance(sim.xyz, p) < 0.5) {
					p = mix(p, sim.xyz, frei);
					t = normalize(mix(t, unpack_tangent(sim.w), frei));
				}
			}
			p = huelle(p);
		}
	}
}

void vertex() {
	int hair_vertex = VERTEX_ID >> 1;
	int strand = lod_bucket + (hair_vertex / verts_per_strand) * LOD_BUCKETS;
	int gi = strand * verts_per_strand + hair_vertex % verts_per_strand;
	float side = float(VERTEX_ID & 1) * 2.0 - 1.0;
	vec3 p;
	vec3 t;
	v_drin = 0.0;
	v_unter = 0.0;
	if (kopf_art > 0) {
		kopfhaar(strand, gi, p, t);
	} else {
		int w = textureSize(positions, 0).x;
		vec4 d = texelFetch(positions, ivec2(gi % w, gi / w), 0);
		p = d.xyz;
		t = unpack_tangent(d.w);
		float vt0 = float(gi % verts_per_strand) / float(verts_per_strand - 1);
		float mw = 1.0 - smoothstep(mitnahme_voll, mitnahme_ende, vt0);
		p = mix(p, (kopf_delta * vec4(p, 1.0)).xyz, mw);
		if (korrektur > 0.0) {
			int kk = hair_vertex % verts_per_strand;
			if (wurzel_haut > 0.5 && kk < 5) {
				int guide_w = strand / folge_n;
				vec4 wa0 = texelFetch(anker, ivec2(0, guide_w), 0);
				vec4 wa1 = texelFetch(anker, ivec2(1, guide_w), 0);
				if (wa1.w > 0.5) {
					vec3 qa = netzpunkt(int(wa0.x));
					vec3 qb = netzpunkt(int(wa0.y));
					vec3 qc = netzpunkt(int(wa0.z));
					vec3 qn = normalize(cross(qb - qa, qc - qa)) * wa0.w;
					vec3 ziel_w = qa * (1.0 - wa1.x - wa1.y) + qb * wa1.x + qc * wa1.y + qn * wa1.z;
					int gi_w = (guide_w * folge_n) * verts_per_strand;
					vec3 wurzel_sim = (kopf_welt_inv * vec4(texelFetch(positions, ivec2(gi_w % w, gi_w / w), 0).xyz, 1.0)).xyz;
					float wk = (kk <= 1) ? 1.0 : ((kk == 2) ? 0.7 : ((kk == 3) ? 0.4 : 0.2));
					p += mat3(kopf_welt) * ((ziel_w - wurzel_sim) * wk);
				}
			}
			if (kk >= 2) {
				vec3 pl = (kopf_welt_inv * vec4(p, 1.0)).xyz;
				vec3 dl = vec3(0.0);
				float ab = smoothstep(0.0, 1.5, float(kk));
				int guide = strand / folge_n;
				float bester = 0.0;
				vec3 beste = vec3(0.0);
				for (int c = 0; c < kand_n; c++) {
					vec4 a0 = texelFetch(anker, ivec2(12 * kk + 2 * c, guide), 0);
					vec4 a1 = texelFetch(anker, ivec2(12 * kk + 2 * c + 1, guide), 0);
					if (a1.w > 0.5) {
						vec3 pa = netzpunkt(int(a0.x));
						vec3 pb = netzpunkt(int(a0.y));
						vec3 pc = netzpunkt(int(a0.z));
						vec3 n0 = cross(pb - pa, pc - pa);
						vec3 sn = normalize(n0) * a0.w;
						float hh = dot(pl - pa, sn);
						vec3 e0 = pb - pa;
						vec3 e1 = pc - pa;
						vec3 e2 = pl - sn * hh - pa;
						float d00 = dot(e0, e0);
						float d01 = dot(e0, e1);
						float d11 = dot(e1, e1);
						float d20 = dot(e2, e0);
						float d21 = dot(e2, e1);
						float den = d00 * d11 - d01 * d01;
						float bv = (d11 * d20 - d01 * d21) / den;
						float bw = (d00 * d21 - d01 * d20) / den;
						float bu = 1.0 - bv - bw;
						float drin = smoothstep(-1.2, -0.3, min(min(bu, bv), bw));
						float schub = max(klar_min - hh, 0.0) * drin * (1.0 - smoothstep(0.015, 0.030, -hh));
						if (schub > bester) {
							bester = schub;
							beste = sn;
						}
					}
				}
				dl += beste * min(bester, max_schub) * ab * korrektur;
				// Mundoeffnung: Haarpunkte hinter der Lippenebene innerhalb der Oeffnung werden auf die Lippenebene gehoben
				vec3 q = pl + dl;
				vec2 e = (q.xy - mund.xy) / mund.zw;
				float innen = 1.0 - smoothstep(0.85, 1.0, length(e));
				float hinter = mund_z + 0.0004 - q.z;
				if (hinter > 0.0 && hinter < 0.03) {
					dl.z += hinter * innen * mund_an * ab * korrektur;
				}
				// Test 33: Mundoeffnung als Hindernis fuer alle Straehnen: Punkte vor der Oeffnung werden in y ueber/unter den Lippenrand geschoben
				vec3 q3 = pl + dl;
				// Test 37: echte Sperre fuer ALLE Straehnen, deren Wurzel unter der Unterlippe sitzt (Haupt, Uebergang, Kinn) sowie Schnurrbart/Kinn/Wange: kein Haar vor Zaehnen oder Mundoeffnung
				vec3 wurzel_l = (kopf_welt_inv * vec4(texelFetch(positions, ivec2((gi - kk) % w, (gi - kk) / w), 0).xyz, 1.0)).xyz;
				float unter_lippe = step(wurzel_l.y, -0.034);      // Test 38: jede Wurzel unterhalb der Lippe, unabhaengig von x
				float unten = step(wurzel_l.y, -0.030);      // Wurzel unter dem Mund: Haar wird nur nach unten geschoben, Wurzel darueber: nur nach oben (sonst Streifen quer durch die Oeffnung)
				float rand_y = mund.w + mix(0.0015, 0.0055, unten);      // unten grosszuegiger (Unterzaehne reichen unter den Mundring)
				vec2 e3 = (q3.xy - mund.xy) / vec2(mund.z + 0.0030, rand_y);
				float seitlich = 1.0 - smoothstep(mund.z - 0.004, mund.z + 0.002, abs(wurzel_l.x));      // Wurzeln seitlich ausserhalb der Oeffnung: nicht ueber die Oeffnung ziehen (Geisterlinien)
				float f3 = (1.0 - starr) * max(step(0.5, schnurr_hoch) * seitlich, unter_lippe) * (1.0 - smoothstep(0.90, 1.15, length(e3))) * smoothstep(0.0032, 0.0045, mund.w) * smoothstep(mund_z - 0.008, mund_z - 0.002, q3.z);
				float ziel_y = mund.y + (unten > 0.5 ? -1.0 : 1.0) * (rand_y + (unten > 0.5 ? 0.0010 : 0.0));
				dl.y += (ziel_y - q3.y) * f3 * ab * korrektur;
				// Test 38 (harte Regel): Haarpunkte, durch die der Blick in die Mundoeffnung geht (Sehstrahl auf die Lippenebene projiziert), werden nicht gezeichnet;
				// fuer Haare mit Wurzel unter der Unterlippe gilt das auch fuer die Unterlippe selbst (kein Haar vor der Lippe)
				vec3 q4 = pl + dl;
				vec3 eye_l = (kopf_welt_inv * vec4(INV_VIEW_MATRIX[3].xyz, 1.0)).xyz;
				vec3 rd = q4 - eye_l;
				float vorn = 1.0;      // Test 38: keine z-Bedingung (Kinnhaare liegen bei geoeffnetem Mund hinter der Lippenebene, sind aber vor den Unterzaehnen sichtbar)
				vec2 pp = q4.xy;
				if (abs(rd.z) > 1e-5) {
					float tp = (mund_z - eye_l.z) / rd.z;
					pp = (eye_l + rd * tp).xy;
				}
				float e_auf = supernorm((pp - mund.xy) / (mund.zw * mix(vec2(1.30, 1.08), vec2(1.05, 0.95), starr) * drin_gross));
				float e_lip = supernorm((pp - mund.xy) / vec2(mund.z * 1.20, mund.w + 0.0060) * drin_gross);
				float d_auf = 1.0 - smoothstep(0.85, 1.0, e_auf);
				float d_lip = (1.0 - smoothstep(0.85, 1.0, e_lip)) * step(pp.y, mund.y) * unter_lippe;
				v_drin = 0.0;      // Test 41: keine Ellipsen-Sperre mehr (Schnurrbart-Ueberhang ist erlaubt); Unterbart wird ueber die Maske der echten Oeffnung begrenzt
				v_unter = unter_lippe;
				p += mat3(kopf_welt) * dl;
			}
		}
		if (band_n > 0) {
			vec3 pb2 = (kopf_welt_inv * vec4(p, 1.0)).xyz;
			int bn = 0;
			if (band_n > 1 && distance(pb2.xz, band_mitte[1].xz) < distance(pb2.xz, band_mitte[0].xz)) {
				bn = 1;
			}
			vec3 rb = pb2 - band_mitte[bn];
			if (rb.y < 0.020 && rb.y > -0.030) {
				float xm = max(rb.y - 0.002, 0.0) * 1000.0;      // mm ueber der Bandoberkante
				float frei = 0.96 + 0.09 * xm + 0.004 * xm * xm;      // Huellkurve des Trichters in Ruhe (gemessen am Bezugskopf, in Buendel-Halbachsen)
				float eb = length(rb.xz / band_achsen);
				if (eb > frei) {
					float fb = mix(1.0, frei / eb, 1.0 - smoothstep(0.016, 0.020, rb.y));
					pb2.xz = band_mitte[bn].xz + rb.xz * fb;
					p = (kopf_welt * vec4(pb2, 1.0)).xyz;
				}
			}
		}
		t = normalize(mix(t, mat3(kopf_delta) * t, mw));
	}

	netz_ort = haarnetz ? (kopf_welt_inv * vec4(p, 1.0)).xyz - vec3(0.0, 0.036, 0.010) : vec3(0.0);
	v_t = float(gi % verts_per_strand) / float(verts_per_strand - 1);
	float ratio = (thin_tip ? mix(1.0, fiber_ratio, v_t) : 1.0) * mix(wurzel_duenn, 1.0, smoothstep(0.0, wurzel_anteil, v_t));
	vec3 eye = INV_VIEW_MATRIX[3].xyz;
	float lod = smoothstep(lod_start, lod_end, distance(eye, p));
	float r = fiber_radius * ratio * mix(1.0, lod_width_multiplier, lod);

	// Orthografisch verlaufen die Sehstrahlen parallel. Das Band bleibt auch am Bildrand der Kamera zugewandt.
	vec3 blick = PROJECTION_MATRIX[3][3] == 1.0 ? -INV_VIEW_MATRIX[2].xyz : normalize(p - eye);
	vec3 right = normalize(cross(t, blick));
	// Project both true edges to measure the strand width in pixels (no assumptions about
	// the projection matrix' conventions).
	mat4 vp = PROJECTION_MATRIX * VIEW_MATRIX;
	vec4 c0 = vp * vec4(p - right * r, 1.0);
	vec4 c1 = vp * vec4(p + right * r, 1.0);
	vec2 s0 = c0.xy / max(c0.w, 1e-4) * VIEWPORT_SIZE * 0.5;
	vec2 s1 = c1.xy / max(c1.w, 1e-4) * VIEWPORT_SIZE * 0.5;
	v_half_width = max(0.5 * length(s1 - s0), 1e-4);
	float px = r / v_half_width; // world-space size of one pixel here
	v_expanded = v_half_width + expand_pixels;
	v_side = side;
	VERTEX = p + right * side * v_expanded * px;
	NORMAL = normalize(cross(right, t));
	v_tangent = (VIEW_MATRIX * vec4(t, 0.0)).xyz;

	// GetStrandColor: body albedo at the strand root, optional tip colour.
	int wu = textureSize(strand_uvs, 0).x;
	vec2 strand_uv = texelFetch(strand_uvs, ivec2(strand % wu, strand / wu), 0).xy;
	vec3 root_color = textureLod(base_albedo, strand_uv, 0.0).rgb * haarfarbe.rgb;
	v_color = v_t > 1.0 - tip_percentage ? mix(root_color, haarfarbe.rgb * spitze_faktor, v_t) : root_color;
	if (verlauf_an > 0.5) {
		v_color = textureLod(base_albedo, strand_uv, 0.0).rgb * haarfarbe.rgb * mix(wurzel_mult, spitze_mult, smoothstep(verlauf_a, verlauf_b, v_t));
	}
	float h1 = fract(sin(float(strand) * 12.9898) * 43758.5453);
	float h2 = fract(sin(float(strand) * 78.233) * 43758.5453);
	v_color *= 1.0 + color_variation * (h1 - 0.5) * 1.4;
	v_color *= mix(vec3(1.0), vec3(1.0 + (h2 - 0.5) * 0.3, 1.0, 1.0 - (h2 - 0.5) * 0.3), color_variation);
}

// Coverage across the ribbon: 1 inside the true strand, fading to 0 over the expand_pixels
// outside it. (TressFX's ComputeCoverage also multiplies by a strand opacity for its OIT
// accumulation; here the ramp alone is the alpha and base_color.a is unused.)
void fragment() {
	if ((v_drin > 0.5 && drin_debug < 0.5) || kenn_an > 1.5) {
		discard;
	}
	if (v_unter > 0.5 && maske_an > 0.5) {
		vec4 mk = texture(maske, SCREEN_UV);
		if (mk.r > 0.4 || mk.g > 0.4) {
			discard;
		}
	}
	ALBEDO = v_color;
	if (haarnetz) {
		vec3 n = normalize(netz_ort);
		float h = dot(n, vec3(0.0, 0.62, -0.785));
		vec2 uv = vec2(n.x, 0.785 * n.y + 0.62 * n.z) / max(0.1, 1.0 + h);
		vec2 faden = abs(fract(18.0 * vec2(uv.x + uv.y, uv.x - uv.y) + 0.5) - 0.5);
		float gitter = 1.0 - smoothstep(0.036, 0.091, min(faden.x, faden.y));
		float saum = 1.0 - smoothstep(0.012, 0.032, abs(h + 0.025));
		float knoten = smoothstep(0.029, 0.037, length(n.xy * 0.093 + vec2(0.0, 0.025)));
		float netz = max(gitter, saum) * smoothstep(-0.058, -0.033, h) * knoten;
		ALBEDO = mix(v_color, vec3(0.625, 0.337, 0.093), 0.86 * netz);
	}
	float dist = abs(v_side) * v_expanded;
	ALPHA = clamp((v_expanded - dist) / max(expand_pixels, 1e-3), 0.0, 1.0);
	if (tip_fade > 0.0) {
		ALPHA *= smoothstep(1.0, 1.0 - tip_fade, v_t);
	}
	if (wurzel_fade > 0.0) {
		ALPHA *= smoothstep(0.0, wurzel_fade, v_t);
	}
	AO = mix(1.0 - root_shadow, 1.0, v_t);
	AO_LIGHT_AFFECT = 1.0;
	if (kenn_an > 0.5) {
		ALBEDO = vec3(0.0);
		EMISSION = kennfarbe;
		ALPHA = step(0.4, ALPHA);
		SPECULAR = 0.0;
		ROUGHNESS = 1.0;
	}
	if (v_drin > 0.5 && drin_debug > 0.5) {
		ALBEDO = vec3(0.0);
		EMISSION = vec3(0.0, 1.0, 0.0);
	}
}

// TressFXLighting.hlsl ComputeDiffuseSpecFactors: Kajiya diffuse, Marschner R lobe shifted
// to the root (light coloured) and TRT lobe shifted to the tip (hair coloured).
void light() {
	vec3 T = normalize(v_tangent);
	float cos_tl = dot(T, LIGHT);
	float sin_tl = sqrt(max(0.0, 1.0 - cos_tl * cos_tl));
	float cos_trl = -cos_tl;
	float sin_trl = sin_tl;
	float cos_te = dot(T, VIEW);
	float sin_te = sqrt(max(0.0, 1.0 - cos_te * cos_te));
	float a = radians(cone_angle_deg);

	float cos_root = cos_trl * cos(2.0 * a) - sin_trl * sin(2.0 * a);
	float sin_root = sqrt(max(0.0, 1.0 - cos_root * cos_root));
	float spec_root = max(0.0, cos_root * cos_te + sin_root * sin_te);

	float cos_tip = cos_trl * cos(-3.0 * a) - sin_trl * sin(-3.0 * a);
	float sin_tip = sqrt(max(0.0, 1.0 - cos_tip * cos_tip));
	float spec_tip = max(0.0, cos_tip * cos_te + sin_tip * sin_te);

	vec3 light_col = LIGHT_COLOR * ATTENUATION / PI;
	// DIFFUSE_LIGHT is multiplied by ALBEDO by the engine, so the coloured terms go there.
	DIFFUSE_LIGHT += (k_diffuse * sin_tl + k_spec2 * pow(spec_tip, spec_exp2)) * light_col;
	SPECULAR_LIGHT += k_spec1 * pow(spec_root, spec_exp1) * light_col;
	if (kenn_an > 0.5) {
		DIFFUSE_LIGHT = vec3(0.0);
		SPECULAR_LIGHT = vec3(0.0);
	}
}
