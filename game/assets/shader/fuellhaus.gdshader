// Füllhäuser und L-Eckhäuser (Stadtansicht.Fuellhaeuser.cs): schlanker Ersatz des Standardmaterials, damit auch sie Wetter tragen.
// Die Modelle haben je Haus eine eigene Albedo-Textur (Wand, Dach), die gebackene Boden-AO liegt auf UV2 (PNG neben dem Modell);
// eine Normalentextur gibt es nicht. S7 nutzt die gemalten Striche und die AO für Schnee und Moos.
// Das bisherige Wetter auf Niedrig nutzt Reihenhöhe 0 für eine geschlossene Decke ohne Ziegelraster.
// Brandschaden: russ_tint tönt die Farbe wie im Trim-Shader (Stadtansicht.Feuer.cs, FuellRussStoff). Das Fenstermaterial („Fenster“, Nachtlicht)
// bleibt bei FensterStoff und kommt nicht hierher. Keine festen Farben außer denen der Wetterfunktion; der Pixel-Look ist die niedrige
// Auflösung des ganzen Bildes und braucht hier nichts.
shader_type spatial;

#include "res://assets/shader/wetter.gdshaderinc"
#include "res://assets/shader/fremd/auflage.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 albedo_farbe : source_color = vec4(1.0);   // Stufe 2 trägt nur Farbe (keine Textur): Weiß mal Textur bzw. die Farbe
uniform sampler2D ao_tex : filter_linear, hint_default_white;   // Boden-AO auf UV2
uniform float ao_vorhanden = 0.0;                         // 1, wenn die PNG neben dem Modell geladen ist
uniform float ao_licht = 0.5;                             // Wie stark die AO auch das Licht dämpft (wie AOLightAffect des Standardmaterials)
uniform float rauheit = 0.92;
uniform bool s7_dach = false;
uniform bool s7_hat_stoesse = false;
uniform bool s7_strohsaum = false;
uniform sampler2D s7_stoesse : filter_nearest, repeat_disable;
uniform float s7_traufe = -100.0;
uniform float stroh_dach = 0.0;                           // 1 beim Material „Stroh“: steiles Dach, Schnee wie dort
uniform vec3 russ_tint : source_color = vec3(1.0);        // Brandschaden; 1 = ohne
uniform float wetter_an = 1.0;                            // 0 für Innenansichten (kein Wetter im Haus)

varying vec3 welt_ort;
varying vec3 welt_normale;
varying float fuss_hoehe;
varying vec3 stoss_normale;

void vertex() {
	welt_ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	welt_normale = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	fuss_hoehe = VERTEX.y;
	stoss_normale = vec3(0.0);
	if (s7_hat_stoesse && s7_decke > 0.0) {
		int breite = textureSize(s7_stoesse, 0).x;
		vec4 nachbar = texelFetch(s7_stoesse, ivec2(VERTEX_ID % breite, VERTEX_ID / breite), 0);
		stoss_normale = MODEL_NORMAL_MATRIX * (nachbar.rgb * 2.0 - 1.0) * nachbar.a;
	}
}

void fragment() {
	vec4 tex = texture(albedo_tex, UV) * albedo_farbe;
	vec3 farbe = tex.rgb * russ_tint;
	float rau = rauheit;
	vec3 schimmer = vec3(0.0);
	float s7_matt = 0.0;
	float schnee = 0.0;
	float verdeckung = ao_vorhanden > 0.5 ? texture(ao_tex, UV2).r : 1.0;
	if (wetter_an > 0.5) {
		bool stroh = stroh_dach > 0.5;
		// Auch Strohbüschel im Wandmaterial brauchen die fleckige Dachauflage.
		// Der Rotfilter gilt nur für Ziegellippen. Beide bleiben ohne Wandmoos.
		bool stoss = s7_hat_stoesse && stoss_normale.y > 0.08 && fuss_hoehe >= s7_traufe - 0.08
				&& (s7_strohsaum || tex.r > 1.8 * max(tex.g, tex.b));
		bool auflage = s7_aktiv() && (s7_dach || stoss);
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
			// An den Ziegelstößen kippen die Ecknormalen teils bis unter den
			// Horizont. Schnee folgt dort der tatsächlichen Dachfläche. Die
			// Ableitungen im einheitlichen Materialzweig vor der Neigungsprüfung bilden.
			vec3 schnee_n = oben_n;
			if (s7_dach && !stroh && s7_decke > 0.0) {
				vec3 flaeche = cross(dFdx(welt_ort), dFdy(welt_ort));
				if (dot(flaeche, mat3(INV_VIEW_MATRIX) * VIEW) < 0.0) flaeche = -flaeche;
				flaeche /= max(length(flaeche), 0.00000001);
				if (flaeche.y > 0.12 && flaeche.y > oben_n.y) schnee_n = flaeche;
			}
			float fuge = s7_fuge(trocken, verdeckung, 0.0, 0.0);
			float rand = s7_traufrand(fuss_hoehe - s7_traufe);
			vec2 anteil;
			if (stoss) {
				schnee_n = normalize(stoss_normale);
				anteil = s7_schicht(farbe, rau, schimmer, welt_ort, schnee_n, vec3(0.0),
						0.0, true, false, 0.0, fuge, rand, schnee_n.y);
			} else {
				anteil = s7_bauwerk_getrennt(farbe, rau, schimmer, welt_ort, oben_n, false,
						fuge, fuge, rand, schnee_n.y);
			}
			// Wie beim bisherigen Wetterschnee die durchscheinende Ziegelfarbe
			// am dünnen Schneerand entsättigen. Die Helligkeit bleibt erhalten.
			if (!stroh && !s7_strohsaum) {
				float grau = dot(farbe, vec3(0.30, 0.59, 0.11));
				farbe = mix(farbe, vec3(grau), 0.7 * rand * smoothstep(0.0, 0.10, anteil.y));
			}
			// Die dunkle Beleuchtung gekippter Ecken mit der örtlichen Schneedecke ausblenden.
			if (stoss || schnee_n.y > oben_n.y) {
				float glattung = stoss ? smoothstep(0.0, 0.16, anteil.y)
						: smoothstep(0.0, 0.5, schnee_n.y - oben_n.y) * smoothstep(0.0, 0.4, anteil.y);
				NORMAL = normalize(mix(NORMAL, mat3(VIEW_MATRIX) * schnee_n, glattung));
			}
			schnee = anteil.y * s7_dach_glattung;
			s7_matt = max(anteil.x, anteil.y);
		} else if (wetter_dach > 0.001) schnee = smoothstep(0.03, 0.3, dot(farbe - trocken, vec3(0.3, 0.59, 0.11)));
	}
	ALBEDO = farbe;
	EMISSION = schimmer;
	ROUGHNESS = rau;
	METALLIC = 0.0;
	SPECULAR = 0.5 * (1.0 - s7_matt);
	if (ao_vorhanden > 0.5) {
		AO = mix(verdeckung, 1.0, schnee);   // Schnee deckt die gebackene Verdeckung
		AO_LIGHT_AFFECT = ao_licht;
	}
}
