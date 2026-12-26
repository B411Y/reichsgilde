// Die Tischplatte unter dem Würfelbrett (WuerfelFormen.Tisch): blank geriebene Bohlen, stumpfe Fugen, im gerechneten Licht der Kerze (kerzenschatten.gdshaderinc),
// zum Bildrand hin im Dunkeln (wuerfelraum.gdshaderinc). Unter den Rändern des Stadtplans liegt ein schmaler Schatten.
shader_type spatial;

#include "kerzenschatten.gdshaderinc"
#include "wuerfelraum.gdshaderinc"

uniform sampler2D farbe : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normale : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 kachel = vec2(1.0);
uniform vec3 ton : source_color = vec3(0.78, 0.78, 0.8);   // dunkler als das Brett, damit es sich abhebt
uniform float blank = 0.36;      // Rauheit der Fläche
uniform float stumpf = 0.85;     // Rauheit der dunklen Fugen und Risse
uniform mat4 plan = mat4(1.0);   // von der Welt in die Achsen des Plans
uniform vec2 plan_halb = vec2(0.0);

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 holz = texture(farbe, UV * kachel).rgb;
	vec2 ab = abs((plan * vec4(welt, 1.0)).xz) - plan_halb;
	float hell = raum_hell(welt) * mix(0.45, 1.0, smoothstep(-0.03, 0.09, length(max(ab, 0.0)) + min(max(ab.x, ab.y), 0.0)));
	ALBEDO = holz * ton * hell;
	NORMAL_MAP = texture(normale, UV * kachel).rgb;
	ROUGHNESS = mix(stumpf, blank, smoothstep(0.03, 0.12, dot(holz, vec3(0.33))));
	blink = glanz * hell;
	SPECULAR = blink;
	kerze = kerze_frei(welt);
}
