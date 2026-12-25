// Die Tischplatte unter dem Würfelbrett (WuerfelFormen.Tisch): blank geriebene Bohlen, stumpfe Fugen, im gerechneten Licht der Kerze (kerzenschatten.gdshaderinc).
// Zum Bildrand hin versinkt der Tisch im dunklen Raum. Am Fuß des Leuchters ist es ebenfalls dunkler: Dort steht sich die Kerze selbst im Licht.
shader_type spatial;

#include "kerzenschatten.gdshaderinc"

uniform sampler2D farbe : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normale : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 kachel = vec2(1.0);
uniform vec3 ton : source_color = vec3(0.78, 0.78, 0.8);   // dunkler als das Brett, damit es sich abhebt
uniform float blank = 0.36;      // Rauheit der Fläche
uniform float stumpf = 0.85;     // Rauheit der dunklen Fugen und Risse
// Dunkler Raum: volles Licht bis …, ganz dunkel ab … (Bühneneinheiten ab Brettmitte), so viel bleibt übrig; nach oben und unten im Bild geht es schneller
uniform float raum_von = 2.1;
uniform float raum_bis = 6.0;
uniform float raum_rest = 0.08;
uniform float raum_tiefe = 1.45;
uniform vec2 leuchter = vec2(0.0);   // wo der Leuchter steht (X, Z), wie breit sein Teller ist
uniform float leuchter_radius = 0.33;
uniform float leuchter_bis = 1.2;
uniform float leuchter_rest = 0.5;

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 holz = texture(farbe, UV * kachel).rgb;
	float hell = mix(1.0, raum_rest, smoothstep(raum_von, raum_bis, length(welt.xz * vec2(1.0, raum_tiefe))));
	float fuss = length(welt.xz - leuchter);
	hell *= mix(leuchter_rest, 1.0, smoothstep(leuchter_radius, leuchter_bis, fuss)) * mix(0.25, 1.0, smoothstep(0.9, 1.3, fuss / leuchter_radius)); // weit und weich, dazu dicht am Teller
	ALBEDO = holz * ton * hell;
	NORMAL_MAP = texture(normale, UV * kachel).rgb;
	ROUGHNESS = mix(stumpf, blank, smoothstep(0.03, 0.12, dot(holz, vec3(0.33))));
	blink = glanz * hell;
	SPECULAR = blink;
	kerze = kerze_frei(welt);
}
