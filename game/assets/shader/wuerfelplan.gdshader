// Der alte Stadtplan unter dem Würfelbrett (WuerfelFormen.Plan): Pergament, darauf die gerechnete Zeichnung (Stadtplanzeichnung.cs, ein Bild zum Malnehmen), im gerechneten
// Licht der Kerze (kerzenschatten.gdshaderinc) und im selben dunklen Raum wie der Tisch (wuerfelraum.gdshaderinc). In den Falten ist das Blatt geknickt: Sie laufen dort, wo
// die Tinte abgerieben ist.
shader_type spatial;
render_mode cull_disabled;

#include "kerzenschatten.gdshaderinc"
#include "wuerfelraum.gdshaderinc"

uniform sampler2D pergament : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D zeichnung : source_color, filter_linear_mipmap_anisotropic, hint_default_white;
uniform float gezeichnet = 0.0;                              // 0: leeres Blatt, 1: die Zeichnung ist fertig
uniform vec2 kachel = vec2(3.0, 2.0);
uniform vec3 ton : source_color = vec3(0.62, 0.585, 0.53);  // altes, dunkles Pergament: nie heller als die Würfel
uniform vec3 falten = vec3(0.25, 0.5, 0.75);                 // Lage der senkrechten Falten, die waagerechte läuft in der Mitte
uniform float knick = 0.16;
uniform vec2 masse = vec2(5.3, 3.6);

varying vec3 oben;

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	oben = NORMAL;
}

// Neben einer Falte steigt das Blatt auf beiden Seiten zu ihr an und legt sich nach einer Fingerbreite wieder flach
float neigung(float bei, float falte, float laenge) {
	float ab = (bei - falte) * laenge;
	return sign(ab) * exp(-abs(ab) * 9.0);
}

void fragment() {
	vec3 blatt = texture(pergament, UV * kachel).rgb * mix(vec3(1.0), texture(zeichnung, UV).rgb, gezeichnet);
	float hell = raum_hell(welt);
	ALBEDO = blatt * ton * hell;
	vec3 n = oben;
	n.x += knick * (neigung(UV.x, falten.x, masse.x) - neigung(UV.x, falten.y, masse.x) + neigung(UV.x, falten.z, masse.x));
	n.z -= knick * neigung(UV.y, 0.5, masse.y);
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz);
	ROUGHNESS = 0.82;
	blink = glanz * hell;
	SPECULAR = blink;
	kerze = kerze_frei(welt);
}
