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

vec3 lin_zu_oklab(vec3 c) {
	float l = 0.4122214708 * c.r + 0.5363325363 * c.g + 0.0514459929 * c.b;
	float m = 0.2119034982 * c.r + 0.6806995451 * c.g + 0.1073969566 * c.b;
	float s = 0.0883024619 * c.r + 0.2817104553 * c.g + 0.6299787170 * c.b;
	l = pow(max(l, 0.0), 1.0 / 3.0);
	m = pow(max(m, 0.0), 1.0 / 3.0);
	s = pow(max(s, 0.0), 1.0 / 3.0);
	return vec3(0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
		1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
		0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
}

vec3 oklab_zu_lin(vec3 c) {
	float l = c.x + 0.3963377774 * c.y + 0.2158037573 * c.z;
	float m = c.x - 0.1055613458 * c.y - 0.0638541728 * c.z;
	float s = c.x - 0.0894841775 * c.y - 1.2914855480 * c.z;
	l = l * l * l;
	m = m * m * m;
	s = s * s * s;
	return vec3(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
		-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
		-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s);
}

#include "res://assets/shader/kopf_hals.gdshaderinc"

void fragment() {
	vec3 alb = texture(albedo_bild, UV).rgb;
	vec3 mk = texture(hautmaske, UV).rgb;
	float w = clamp(mk.r + mk.g * lippen_anteil, 0.0, 1.0) * staerke;
	vec3 lab = lin_zu_oklab(alb);
	vec3 ziel = lin_zu_oklab(zielfarbe.rgb);
	vec3 neu = vec3(lab.x * ziel.x / max(hautbezug_oklab.x, 0.001), lab.yz + (ziel.yz - hautbezug_oklab.yz));
	ALBEDO = clamp(oklab_zu_lin(mix(lab, neu, w)), 0.0, 1.0);
	ROUGHNESS = rauheit;
	SPECULAR = 0.5;
	if (hat_normal_bild) {
		NORMAL_MAP = texture(normal_bild, UV).rgb;
		NORMAL_MAP_DEPTH = normal_staerke;
	}
}
