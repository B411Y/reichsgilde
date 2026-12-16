// Füll- und L-Eckhäuser teilen Trim und Reet sowie feld_ao.png auf UV2.
// Die Deckung gehört vollständig zum Dachmaterial. Fenster behalten ihr Nachtlicht.
// S7 verwendet die Flecken der Zeilendächer. Niedrig und S7 aus behalten den
// Wetterschnee ohne Reihen. Den Feldsteinsockel hellen wir vor Ruß und Wetter auf.
shader_type spatial;

#include "res://assets/shader/wetter.gdshaderinc"
uniform bool halmsaum = false;
#define S7_REET
#include "res://assets/shader/fremd/auflage.gdshaderinc"
#include "res://assets/shader/hausrelief.gdshaderinc"

uniform float s7_traufe = -100.0;

uniform sampler2D relief_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 albedo_farbe : source_color = vec4(1.0);   // Stufe 2 trägt nur Farbe (keine Textur): Weiß mal Textur bzw. die Farbe
uniform sampler2D ao_tex : filter_linear, hint_default_white;   // Boden-AO auf UV2
uniform float ao_vorhanden = 0.0;                         // 1, wenn der AO-Atlas geladen ist
uniform float ao_licht = 0.5;                             // Wie stark die AO auch das Licht dämpft (wie AOLightAffect des Standardmaterials)
uniform float rauheit = 0.92;
uniform float stroh_dach = 0.0;                           // 1 beim Material „Stroh“: steiles Dach, Schnee wie dort
uniform bool ziegel_dach = false;                         // nur Material Dachziegel, auch an der L-Ecke
uniform vec3 russ_tint : source_color = vec3(1.0);        // Brandschaden; 1 = ohne
uniform float wetter_an = 1.0;                            // 0 für Innenansichten (kein Wetter im Haus)

varying vec3 welt_ort;
varying vec3 welt_normale;
varying float fuss_hoehe;

void vertex() {
	// Die Reihen schließen auch im Schattenpass. Die äußere Traufreihe bleibt.
	if (ziegel_dach && ao_vorhanden > 0.5 && wetter_an > 0.5 && wetter_flaechen > 0.5) {
		float decke = s7_aktiv() ? s7_decke : wetter_dach;
		float hub = 0.032 * (1.0 - COLOR.a) + (UV.x > 15.0 ? 0.055 : 0.0);
		VERTEX.y -= hub * smoothstep(0.28, 0.45, decke);
	}
	welt_ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	welt_normale = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	fuss_hoehe = VERTEX.y;
}

void fragment() {
	// Nur Feldsteine und Fugen bis 45 cm im Bruchsteinband des S2-Atlas.
	bool stein = !ziegel_dach && stroh_dach < 0.5 && ao_vorhanden > 0.5
		&& UV.y >= 0.849 && UV.y <= 0.951;
	bool sockel = stein && fuss_hoehe <= 0.46;
	vec4 tex = texture(albedo_tex, UV) * albedo_farbe;
	// Der U-Versatz um 24 ganze Kacheln markiert nur die beiden Seiten der
	// Saumfalte. Die Grundfläche bleibt deckend und UV2 gehört weiterhin der AO.
	vec3 buendel = vec3(0.72) + 0.56 * COLOR.rgb;
	if (halmsaum) {
		if (UV.x > 15.0 && tex.a < 0.5) discard;
		tex.rgb *= buendel;
	} else if (ziegel_dach && (ao_vorhanden < 0.5 || UV.y <= 0.252)) {
		// Leicht aufgehelltes Rot. Patina, Farbspiel und der Übergang zu LOD2 bleiben erhalten.
		if (ao_vorhanden > 0.5) tex.rgb *= COLOR.rgb;
		float hell = dot(tex.rgb, vec3(0.2126, 0.7152, 0.0722));
		tex.rgb = 1.18 * mix(tex.rgb, vec3(hell), 0.16);
	} else if (sockel) {
		tex.rgb = tex.rgb * 1.78 + vec3(0.012);
	} else if (ao_vorhanden > 0.5 || (!ziegel_dach && stroh_dach < 0.5)) {
		// In LOD2 liegen die zwei dunklen Türdreiecke direkt im Wandmaterial.
		tex.rgb *= COLOR.rgb;
	}
	// Ein vorhandenes S2-Blatt für Wand und Ziegel. Reet und Fernstufe ohne Texturzugriff.
	vec3 karte = vec3(0.5, 0.5, 1.0);
	float relief = 0.0;
	if (ao_vorhanden > 0.5 && !halmsaum) {
		karte = texture(relief_tex, UV).rgb;
		relief = 1.0 - smoothstep(5.5, 7.8, textureQueryLod(relief_tex, UV).y);
		if (ziegel_dach && UV.y >= 0.1875 && UV.y < 0.25) {
			karte.xy = mix(vec2(0.5), karte.xy, 0.67);
		} else {
			vec3 pigment = tex.rgb;
			hausrelief(pigment, karte, UV.y, relief, UV.y >= 0.85);
			tex.rgb = pigment;
		}
	}
	vec3 farbe = tex.rgb * russ_tint;
	float rau = rauheit;
	vec3 schimmer = vec3(0.0);
	float s7_matt = 0.0;
	float schnee = 0.0;
	float verdeckung = ao_vorhanden > 0.5 ? texture(ao_tex, UV2).r : 1.0;
	if (wetter_an > 0.5) {
		bool stroh = stroh_dach > 0.5;
		bool auflage = s7_aktiv() && (stroh || ziegel_dach);
		vec3 oben_n = normalize(welt_normale);
		vec3 wn = oben_n;
		// wie im Trim-Shader: das steile Strohdach hält den Schnee wie ein flaches (Normale für das Wetter aufgerichtet)
		if (stroh && wn.y > 0.2) wn = normalize(wn + vec3(0.0, 0.45 + 0.9 * step(0.001, wetter_dach), 0.0));
		vec3 wn_neu = wn;
		// Ort in der Dachebene (Meter): waagerecht entlang der Fläche, hinauf mit der Neigung
		vec2 quer = normalize(vec2(-wn.z, wn.x) + vec2(0.0001, 0.0));
		vec2 dach = vec2(dot(welt_ort.xz, quer), welt_ort.y / max(sqrt(max(1.0 - wn.y * wn.y, 0.0)), 0.35));
		vec3 trocken = farbe;
		wetter_flaeche(farbe, rau, wn_neu, schimmer, wn, wn, welt_ort, dach, 0.0, stroh ? 1.0 : 0.0, 0.5, fuss_hoehe, TIME, false, auflage);
		if (wn_neu != wn) NORMAL = normalize(mat3(VIEW_MATRIX) * wn_neu);
		if (auflage) {
			// Die geglätteten Ecknormalen können an Ziegelstößen unter den Horizont kippen.
			// Ableitungen vor jeder örtlichen Verzweigung im einheitlichen Dachzweig bilden.
			vec3 schnee_n = oben_n;
			if (ziegel_dach && s7_decke > 0.0) {
				vec3 flaeche = cross(dFdx(welt_ort), dFdy(welt_ort));
				if (dot(flaeche, mat3(INV_VIEW_MATRIX) * VIEW) < 0.0) flaeche = -flaeche;
				flaeche /= max(length(flaeche), 0.00000001);
				if (flaeche.y > 0.12 && flaeche.y > oben_n.y) schnee_n = flaeche;
			}
			// v3i trennt die Fugenwerte wie strohdach.gdshader. UV2 bleibt beim AO-Atlas.
			float fuge = s7_fuge(trocken, verdeckung, 0.0, 0.0);
			float moosfuge = halmsaum ? s7_fuge(trocken, buendel.g, 0.0, 0.0) : fuge;
			float schneefuge = halmsaum ? s7_fuge(trocken, COLOR.r, 0.0, 0.0) : fuge;
			float rand = s7_traufrand(fuss_hoehe - s7_traufe);
			vec2 anteil = s7_bauwerk_getrennt(farbe, rau, schimmer, welt_ort, oben_n, false,
					moosfuge, schneefuge, rand, schnee_n.y);
			if (ziegel_dach) {
				float grau = dot(farbe, vec3(0.30, 0.59, 0.11));
				farbe = mix(farbe, vec3(grau), 0.7 * rand * smoothstep(0.0, 0.10, anteil.y));
				float glattung = smoothstep(0.0, 0.5, schnee_n.y - oben_n.y) * smoothstep(0.0, 0.4, anteil.y);
				NORMAL = normalize(mix(NORMAL, mat3(VIEW_MATRIX) * schnee_n, glattung));
			}
			schnee = anteil.y * s7_dach_glattung;
			s7_matt = max(anteil.x, anteil.y);
		} else {
			if (wetter_dach > 0.001) schnee = smoothstep(0.03, 0.3, dot(farbe - trocken, vec3(0.3, 0.59, 0.11)));
			if (stein && s7_aktiv() && oben_n.y >= -0.05 && s7_decke < 0.5) {
				// Leicht feuchte Fugen auch am senkrechten Mauerfuß. Der bisherige
				// Wetterschnee bleibt zuständig, daher keine zweite Schneeschicht.
				float fuge = s7_fuge(trocken, verdeckung, 0.0, 0.0);
				float wuchs = 0.40 * smoothstep(0.45, 0.88, fuge) * (1.0 - smoothstep(0.0, 0.5, s7_decke));
				vec3 saum_n = normalize(vec3(oben_n.x, max(oben_n.y, 0.5), oben_n.z));
				vec2 saum = s7_schicht(farbe, rau, schimmer, welt_ort, saum_n, s7_moosfarbe * (1.0 - 0.42 * fuge),
						wuchs, true, true, fuge, fuge, 0.0, 0.0);
				s7_matt = saum.x;
			}
		}
	}
	NORMAL_MAP = karte;
	NORMAL_MAP_DEPTH = relief * (1.0 - schnee);
	ALBEDO = farbe;
	EMISSION = schimmer;
	ROUGHNESS = rau;
	METALLIC = 0.0;
	SPECULAR = 0.5 * (1.0 - s7_matt);
	if (ao_vorhanden > 0.5) {
		// Wandfuß im Hausschatten. Die Boden-AO dort nur zu 40 % einrechnen.
		if (sockel) {
			AO = mix(verdeckung, 1.0, mix(0.60, 1.0, schnee));
		} else {
			AO = mix(verdeckung, 1.0, schnee);
		}
		AO_LIGHT_AFFECT = ao_licht;
	}
}
