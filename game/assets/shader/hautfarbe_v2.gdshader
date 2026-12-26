// Hautfarbe v2 fuer die Koepfe des Charaktereditors (Kopfpaket). Lizenz: MIT (Code).
// Wie v1 (OKLab auf der gemalten Albedo: L skaliert mit Ziel-L / Bezug-L, a/b verschoben), dazu Lippenanteil:
// Maske v2 ist RGB: R = Haut (1 = umfaerben), G = Lippe. Wirkung = (R + G * lippen_anteil) * staerke.
// Standard lippen_anteil = 0 (Lippen behalten ihre Farbe, wie v1); Vorschlag fuer dunkle Haut 0,4 bis 0,6.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_bild : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D hautmaske : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_bild : hint_normal, filter_linear_mipmap, repeat_enable;
uniform bool hat_normal_bild = false;
uniform float normal_staerke : hint_range(0.0, 2.0) = 1.0;
uniform float rauheit : hint_range(0.0, 1.0) = 0.58;
uniform vec3 hautbezug_oklab = vec3(0.7184, 0.0509, 0.0597);
uniform vec4 zielfarbe : source_color = vec4(0.804, 0.588, 0.471, 1.0);
uniform float staerke : hint_range(0.0, 1.0) = 1.0;
uniform float lippen_anteil : hint_range(0.0, 1.0) = 0.0;

// Nur an der ganzen Figur (Figurbueste.cs): Zum Rumpf hin geht der Kopf in das Bild des Körperhalses über. Der Anteil steht in UV2.x.
uniform bool hals_an = false;
uniform sampler2D hals_bild : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 hals_bezug_oklab = vec3(0.72, 0.048, 0.048);
uniform float hals_rauheit = 0.9;
// Tönung je Kopf in der Eckenfarbe, zum Hals hin auslaufend (Figurbueste.Kopftoenung). Sie ändert nur das gemalte Bild vor dem Umfärben.
uniform bool ecken_toenung = false;
// Randstreifen der Leinenwäsche: nur die Haut darin umfärben.
uniform bool haut_saum = false;

#include "res://assets/shader/hautfarbe.gdshaderinc"
#include "res://assets/shader/kopf_hals.gdshaderinc"

void fragment() {
	vec3 alb = texture(albedo_bild, UV).rgb;
	if (ecken_toenung) alb *= COLOR.rgb;
	vec3 mk = texture(hautmaske, UV).rgb;
	float w = clamp(mk.r + mk.g * lippen_anteil, 0.0, 1.0) * staerke;
	ALBEDO = haut_umfaerben(alb, zielfarbe.rgb, hautbezug_oklab, w, haut_saum);
	ROUGHNESS = rauheit;
	if (hals_an && UV2.x > 0.0) {
		ALBEDO = mix(ALBEDO, haut_umfaerben(texture(hals_bild, UV).rgb, zielfarbe.rgb, hals_bezug_oklab, staerke, false), UV2.x);
		ROUGHNESS = mix(rauheit, hals_rauheit, UV2.x);
	}
	SPECULAR = 0.5;
	if (hat_normal_bild) {
		NORMAL_MAP = texture(normal_bild, UV).rgb;
		NORMAL_MAP_DEPTH = normal_staerke;
	}
}
