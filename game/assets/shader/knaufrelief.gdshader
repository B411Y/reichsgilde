shader_type spatial;
render_mode cull_disabled;
// Knauf des Prunkschwerts: Laub als Relief (Nutzer 29.12.2026, Knauf B). Die Höhe 0,5 ist die Fläche des Netzes, darüber ragt das Laub heraus, darunter
// liegt der Grund; nur auf den Scheiben des Knaufs (unteres linkes Viertel der Karte), sonst wie das gewöhnliche Material. Nur für die Nahstufe.
uniform sampler2D farbe : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D orm : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D normale : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D hoehe : filter_linear_mipmap, repeat_disable;
// 0,7 mm Hub bei 9000 Bildpunkten je Meter und 1024 Bildpunkten Kante
uniform float hub = 0.00615234;
global uniform float boden_pom; // 0, wenn die Bodenqualität keine Tiefe hat

void fragment() {
	vec2 uv = UV;
	vec3 blick = normalize(VIEW);
	vec3 v = vec3(dot(blick, normalize(TANGENT)), -dot(blick, normalize(BINORMAL)), dot(blick, normalize(NORMAL))); // V der Karte läuft nach unten
	vec2 dx = dFdx(UV);
	vec2 dy = dFdy(UV);
	if (boden_pom > 0.0 && UV.x < 0.5 && UV.y > 0.5 && v.z > 0.15) {
		const int N = 12;
		vec2 weit = v.xy / v.z * hub;
		float oben = 0.5; // Höhe des Strahls über der Fläche, in Teilen des Hubs
		float ist = textureGrad(hoehe, UV + weit * oben, dx, dy).r - 0.5;
		float oben_alt = oben;
		float ist_alt = ist;
		for (int i = 0; i < N; i++) {
			if (ist >= oben) break;
			oben_alt = oben;
			ist_alt = ist;
			oben -= 1.0 / float(N);
			ist = textureGrad(hoehe, UV + weit * oben, dx, dy).r - 0.5;
		}
		float a = oben_alt - ist_alt;
		float b = ist - oben;
		uv = UV + weit * mix(oben_alt, oben, clamp(a / max(a + b, 1e-5), 0.0, 1.0));
	}
	vec4 q = textureGrad(orm, uv, dx, dy);
	ALBEDO = textureGrad(farbe, uv, dx, dy).rgb * COLOR.rgb;
	AO = q.r;
	ROUGHNESS = q.g;
	METALLIC = q.b;
	NORMAL_MAP = textureGrad(normale, uv, dx, dy).rgb;
}
