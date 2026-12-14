// Stochastic Hex-Tiling — nodding_sloth / mmikk (MIT)
// https://godotshaders.com/shader/stochastic-hex-tiling-mikkelsens-adaptation/
// The shader code and all code snippets in this post are under MIT license and can be used freely. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Gewichte gegen Rundungsfehler abgesichert und Glanz gedämpft. Direkter Zugriff auf Texturarrays.
// Lizenztext und weitere Urheber in LIZENZEN.md.
// Copyright (c) 2022 mmikk, noddingSloth
// S1: Dieselben Koordinaten und Gewichte für Farbe, Höhe, Normale und Rauheit.
// Der Boden liefert die Ableitungen vor der Schichtauswahl, der Fels braucht nur die Farbe.
global uniform vec3 s1_effekte;

bool hex_schicht(int nr) {
	// Wiese, Erde, Waldboden, Sand. Pflaster mit gerichteten Fugen und Parallax bleibt unberührt.
	return s1_effekte.x > 0.0 && (nr == 0 || nr == 1 || nr == 4 || nr == 5);
}

// Schiefes Gitter aus Dreiecken mit drei gewichteten Nachbarn je Punkt.
void TriangleGrid(out float w1, out float w2, out float w3,
	out ivec2 vertex1, out ivec2 vertex2, out ivec2 vertex3,
	vec2 st) {

	st *= 2.0 * sqrt(3.0);

	mat2 gridToSkewedGrid = mat2(vec2(1.0, 0.0), vec2(-0.57735027, 1.15470054));
	vec2 skewedCoord = gridToSkewedGrid * st;

	ivec2 baseId = ivec2(floor(skewedCoord));
	vec3 temp = vec3(fract(skewedCoord), 0.0);
	temp.z = 1.0 - temp.x - temp.y;

	float s = step(0.0, -temp.z);
	float s2 = 2.0 * s - 1.0;

	w1 = -temp.z * s2;
	w2 = s - temp.y * s2;
	w3 = s - temp.x * s2;

	vertex1 = baseId + ivec2(int(s), int(s));
	vertex2 = baseId + ivec2(int(s), int(1.0 - s));
	vertex3 = baseId + ivec2(int(1.0 - s), int(s));
}

// Ganzzahliger Hash des Bodens, auch bei negativen Weltkoordinaten über Zellgrenzen stabil.
vec2 hex_versatz(ivec2 id) {
	vec2 p = vec2(id);
	return vec2(hash(p), hash(p + vec2(37.0, 17.0)));
}

vec2 MakeCenST(ivec2 Vertex) {
	mat2 invSkewMat = mat2(vec2(1.0, 0.0), vec2(0.5, 1.0 / 1.15470054));
	return (invSkewMat * vec2(Vertex)) / (2.0 * sqrt(3.0));
}

mat2 LoadRot2x2(ivec2 idx, float rotStrength) {
	float angle = abs(float(idx.x * idx.y)) + abs(float(idx.x + idx.y)) + PI;

	angle = mod(angle, 2.0 * PI);
	if(angle < 0.0) angle += 2.0 * PI;
	if(angle > PI) angle -= 2.0 * PI;

	angle *= rotStrength;

	float cs = cos(angle);
	float si = sin(angle);

	return mat2(vec2(cs, si), vec2(-si, cs));
}

// Kontrast der Probe (0,75), also Exponent 2.
vec3 hex_kontrast(vec3 x) {
	vec3 a = min(x, 1.0 - x);
	vec3 b = 2.0 * a * a;
	vec3 g = mix(b, 1.0 - b, step(vec3(0.5), x));
	return g / max(g.x + g.y + g.z, 0.00001);
}

vec4 hex_lesen(vec2 st, int nr, vec2 dSTdx, vec2 dSTdy, out vec3 relief) {
	float rotStrength = 0.85;
	float w1, w2, w3;
	ivec2 vertex1, vertex2, vertex3;
	TriangleGrid(w1, w2, w3, vertex1, vertex2, vertex3, st);

	mat2 rot1 = LoadRot2x2(vertex1, rotStrength);
	mat2 rot2 = LoadRot2x2(vertex2, rotStrength);
	mat2 rot3 = LoadRot2x2(vertex3, rotStrength);

	vec2 cen1 = MakeCenST(vertex1);
	vec2 cen2 = MakeCenST(vertex2);
	vec2 cen3 = MakeCenST(vertex3);

	vec2 st1 = (rot1 * (st - cen1)) + cen1 + hex_versatz(vertex1);
	vec2 st2 = (rot2 * (st - cen2)) + cen2 + hex_versatz(vertex2);
	vec2 st3 = (rot3 * (st - cen3)) + cen3 + hex_versatz(vertex3);

	vec4 c1 = textureGrad(texturen, vec3(st1, float(nr)), rot1 * dSTdx, rot1 * dSTdy);
	vec4 c2 = textureGrad(texturen, vec3(st2, float(nr)), rot2 * dSTdx, rot2 * dSTdy);
	vec4 c3 = textureGrad(texturen, vec3(st3, float(nr)), rot3 * dSTdx, rot3 * dSTdy);

	vec3 Lw = vec3(0.299, 0.587, 0.114);
	vec3 Dw = vec3(dot(c1.rgb, Lw), dot(c2.rgb, Lw), dot(c3.rgb, Lw));

	float g_fallOffContrast = 0.6;
	float g_exp = 7.0;

	Dw = mix(vec3(1.0), Dw, g_fallOffContrast);
	vec3 W = Dw * pow(max(vec3(w1, w2, w3), vec3(0.0)), vec3(g_exp));
	W /= max(W.x + W.y + W.z, 0.00001);

	W = hex_kontrast(W);
	relief = vec3(0.0, 0.0, 0.95);
#ifdef HEX_RELIEF
	if (nr_da) {
		vec4 a = textureGrad(texturen_nr, vec3(st1, float(nr)), rot1 * dSTdx, rot1 * dSTdy);
		vec4 b = textureGrad(texturen_nr, vec3(st2, float(nr)), rot2 * dSTdx, rot2 * dSTdy);
		vec4 c = textureGrad(texturen_nr, vec3(st3, float(nr)), rot3 * dSTdx, rot3 * dSTdy);
		relief = W.x * vec3(transpose(rot1) * nr_normale(a).xy, nr_rauheit(a))
		       + W.y * vec3(transpose(rot2) * nr_normale(b).xy, nr_rauheit(b))
		       + W.z * vec3(transpose(rot3) * nr_normale(c).xy, nr_rauheit(c));
	}
#endif
	return W.x * c1 + W.y * c2 + W.z * c3;
}
