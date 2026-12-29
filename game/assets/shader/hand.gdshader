// Haut der Hand (figuren/haende/hand.glb). Lizenz: MIT (Code).
// Ein Bildpaar für alle: hand_ton = Farbflächen ohne Hautton (Handrücken = GRUND), hand_relief = Relief (RG), Zeichnung (B), Rauheit (A).
// Der Hautton kommt vom Körper: am Handring (UV2.y = 0) genau die Farbe des Arms an 16 Stellen rundum, nach 4 cm der Grundton, nach 6 cm volle Zeichnung.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D haut : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D relief_bild : hint_default_white, filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec3 ring[16];
uniform vec4 ton : source_color = vec4(1.0); // haut und ton liest auch die Fernfassung (KleiderVat)
uniform float staerke : hint_range(0.0, 1.5) = 1.0; // Falten, Adern, Relief: Männer 1, Frauen weniger
uniform float rauheit_arm : hint_range(0.0, 1.0) = 0.9;
// Hautfarbe aus dem Editor, dieselbe Rechnung wie am Arm (Figurbueste, Domgeistlicher); 0 = Stadt
uniform float umfaerben : hint_range(0.0, 1.0) = 0.0;
uniform vec3 hautbezug_oklab = vec3(0.72, 0.048, 0.048);
uniform vec4 zielfarbe : source_color = vec4(0.804, 0.588, 0.471, 1.0);

#include "res://assets/shader/hautfarbe.gdshaderinc"

void fragment() {
	float rund = UV2.x * 16.0;
	int i = int(floor(rund));
	vec3 arm = mix(ring[i % 16], ring[(i + 1) % 16], fract(rund));
	float weg = smoothstep(0.0, 0.67, UV2.y);
	float fein = staerke * smoothstep(0.0, 1.0, UV2.y);
	vec4 relief = texture(relief_bild, UV);
	ALBEDO = texture(haut, UV).rgb * mix(arm, ton.rgb, weg) * pow(relief.b * 2.0, fein);
	if (umfaerben > 0.0) ALBEDO = haut_umfaerben(ALBEDO, zielfarbe.rgb, hautbezug_oklab, umfaerben, false);
	vec2 kipp = (relief.rg * 2.0 - 1.0) * fein;
	NORMAL_MAP = vec3(kipp * 0.5 + 0.5, 1.0);
	NORMAL_MAP_DEPTH = 1.0;
	ROUGHNESS = mix(rauheit_arm, relief.a, weg);
	SPECULAR = 0.5;
}
