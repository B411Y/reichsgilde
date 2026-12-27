// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/bart_decal.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
// Test 15c: gemalter Bart als Zweitschicht auf der Haut (material_overlay). Textur (RGB): R = Straehnen-Deckung, G = Hell-Dunkel je Straehne, B = Bartflaeche (weicher Rand, Lippen frei).
// Die Straehnen sind im Bake entlang der Wuchsrichtung der tfx gemalt. Farbe = Haarfarbe der Figur (Instanzparameter), die Textur ist grau.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;
instance uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);      // linear; je Figur per set_instance_shader_parameter (HaarFarbe.Setzen)
uniform sampler2D bart : filter_linear_mipmap, repeat_disable;
uniform float staerke : hint_range(0.0, 1.0) = 1.0;
uniform float grundton : hint_range(0.0, 1.0) = 0.30;       // dunkler Grund unter den Straehnen (Haut scheint nicht grell durch)
uniform float helligkeit_min = 0.35;
uniform float helligkeit_max = 1.0;
uniform sampler2D lippenabstand : filter_linear, repeat_disable;   // Test 29: Abstand (Ruhe) zum Lippenrot, 0..10 mm
uniform float saum_m = 0.0015;           // Hautsaum um das Lippenrot (m, in der verformten Flaeche)
uniform float oberlippe_auslauf = 0.0032;   // R2 Halbling-Kurzbart: Breite des weichen Auslaufs ueber der Oberlippe (m); 0,0032 = Stand vorher
uniform float deckung : hint_range(0.0, 1.0) = 1.0;   // R3 Halbling-Kurzbart: 1 = Mundnaehe voll deckend wie bisher; kleiner = spaerlicher Bart, Haut scheint durch
uniform float lip_sc = 1.0;              // mittlere Dehnung der Haut um den Mund (aus der Verformung)
uniform vec3 lippenfarbe : source_color = vec3(0.62, 0.17, 0.15);   // Test 30: natuerlich geroetetes Lippenrot
uniform float lippen_staerke : hint_range(0.0, 1.0) = 0.62;
uniform float glanz : hint_range(0.0, 1.0) = 0.35;

uniform vec4 ausschnitt = vec4(0.0, 0.0, 1.0, 1.0);   // gemalte Fläche (UV links, oben, rechts, unten): Schnurr- und Kinnbart nutzen nur ihren Teil
uniform float ausschnitt_saum = 0.012;

#include "res://assets/shader/kopf_hals.gdshaderinc"

void fragment() {
	vec3 t = texture(bart, UV).rgb;
	float cov = t.r;
	float fl = t.b;
	vec3 haar = haarfarbe.rgb;
	vec3 straehne = haar * mix(helligkeit_min, helligkeit_max, t.g);
	vec3 grund = haar * 0.40;
	ALBEDO = mix(grund, straehne, smoothstep(0.0, 0.5, cov));
	vec4 lt = texture(lippenabstand, UV);
	float lab = lt.r * 0.010;
	float sc = max(lip_sc, 1.0);
	float seite = lt.g;      // Test 37: 1 = Oberlippe (naeher an die Lippe, mehr Textur), 0 = Unterlippe (wie 34d)
	float saum_uv = mix(saum_m, 0.0006, seite) / sc;
	float lippe = smoothstep(saum_uv, saum_uv + mix(0.0040, oberlippe_auslauf, seite) / sc, lab);      // weicher Auslauf ueber ca. 2,8 mm statt harter Kante
	float a0 = clamp(max(cov * 0.95, fl * fl * grundton), 0.0, 1.0);
	float nah = (1.0 - smoothstep(0.008 / sc, mix(0.026, 0.036, seite) / sc, lab)) * fl;     // Mundnaehe: Mindestdichte gegen helle Zonen und Luecken
	a0 = max(a0, nah * mix(0.92, 0.98, seite) * deckung);
	float nase = 1.0 - lt.b;      // Test 36 (GELB): Philtrum bis Nasenunterkante ohne Barttextur
	float haar_a = a0 * staerke * lippe * nase;
	// Lippenrot: weiche Ellipse (Ruhe-Kopfraum, folgt der Verformung ueber UV)
	float e = lt.g * 2.0;
	float lip_a = 0.0;      // Test 32: keine Lippen-Roetung im Decal (Original-Haut-Albedo), nur der Hautsaum bleibt
	ALBEDO = mix(ALBEDO, lippenfarbe, step(haar_a + 0.0001, lip_a));
	float tint = mix(0.55, 0.72, seite) * nase * fl * smoothstep(0.0, 0.0030, lab) * (1.0 - smoothstep(0.008 / sc, 0.020 / sc, lab)) * deckung;      // Test 32c: zarter Barttoenung im Hautsaum, damit er nicht wie ein helles Rechteck wirkt
	ALBEDO = mix(ALBEDO, haar * 0.55, step(haar_a, tint) * step(0.0001, tint));
	vec2 rein = smoothstep(ausschnitt.xy - ausschnitt_saum, ausschnitt.xy + ausschnitt_saum, UV)
		* (1.0 - smoothstep(ausschnitt.zw - ausschnitt_saum, ausschnitt.zw + ausschnitt_saum, UV));
	ALPHA = max(max(haar_a, lip_a), tint) * rein.x * rein.y;
	ROUGHNESS = mix(0.8, 0.5, t.g);
	SPECULAR = 0.25 * glanz * cov;
}
