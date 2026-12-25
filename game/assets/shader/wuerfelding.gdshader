// Brett, Becher und Würfel am Würfeltisch (WuerfelFormen.cs): die Texturen des gelieferten Modells im gerechneten Licht der Kerze (kerzenschatten.gdshaderinc).
shader_type spatial;

#include "kerzenschatten.gdshaderinc"

uniform sampler2D farbe : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normale : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rauheit : hint_roughness_g, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float rauheit_mal = 1.0; // kleiner: blanker

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	ALBEDO = texture(farbe, UV).rgb;
	NORMAL_MAP = texture(normale, UV).rgb;
	ROUGHNESS = texture(rauheit, UV).g * rauheit_mal;
	blink = glanz;
	SPECULAR = blink;
	kerze = kerze_frei(welt);
}
