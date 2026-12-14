// Terrain Mesh Blending — waffleawt / kmitt91 (MIT)
// https://godotshaders.com/shader/terrain-mesh-blending-godot-4-3/
// The shader code and all code snippets in this post are under MIT license and can be used freely. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Station 8 im deckenden Material, mit der Bodentextur am Kontakt.
// Lizenztext und weitere Urheber in LIZENZEN.md.
// Vorlage: https://godotshaders.com/shader/mesh-terrain-blending/ (MIT)
#include "res://assets/shader/boden_gemein.gdshaderinc"
uniform sampler2DArray texturen : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform float massstab = 6.0; // wie boden.gdshaderinc
global uniform vec3 boden_gestein_hell;
global uniform vec3 boden_gestein_dunkel;
global uniform vec3 boden_gestein_schutt;
global uniform float boden_gestein_an;
const int T_KIES = 3;
#include "res://assets/shader/felsgrund.gdshaderinc"
#include "res://assets/shader/fremd/hex.gdshaderinc"

float ueberlagern(float a, float b) {
	if (a < 0.5) { return a * b * 2.0; }
	return 1.0 - 2.0 * (1.0 - a) * (1.0 - b);
}

// y des Schalters ist die Obergrenze in Metern. Die Vergleichsfassung nutzt die Maße von Station 8.
float randhoehe(float stueckhoehe) {
	return min(s1_effekte.y, stueckhoehe * (s1_effekte.y > 0.2 ? 0.21 : 0.10));
}

// Weltlage wie auf der Kachel. An einer senkrechten Wand schiebt sich die Probe mit zunehmendem
// Abstand vom Kontakt nach außen, damit keine senkrechten Streifen aus nur einer Texelzeile entstehen.
void felsrand(inout vec3 farbe, inout vec3 normale, vec3 p, vec3 n, float ueber, float breite,
		int nr, float deckung, vec2 dx, vec2 dy) {
	vec2 ort = p.xz + n.xz * max(ueber, 0.0);
	vec4 grund;
	if (nr == 2 && boden_gestein_an > 0.0) {
		grund = felsgrund_wert(ort, dx, dy);
	} else if (hex_schicht(nr)) {
		vec3 unbenutzt;
		grund = hex_lesen(ort / massstab, nr, dx / massstab, dy / massstab, unbenutzt);
	} else {
		grund = textureGrad(texturen, vec3(ort / massstab, float(nr)), dx / massstab, dy / massstab);
	}
	float wiese = nr == 0 ? 1.0 : 0.0;
	grund.rgb = makro_farbe(grund.rgb, ort, wiese, true);
	if (nr == 0) grund.rgb = jahreszeit_wiese(grund.rgb);
	float h = smoothstep(0.03 * breite, breite, ueber);
	float anteil = (1.0 - ueberlagern(h, clamp(grund.a, 0.2, 0.8))) * deckung;
	farbe = mix(farbe, grund.rgb, anteil);
	normale = normalize(mix(normale, vec3(0.0, 1.0, 0.0), anteil * 0.65));
}
