// Haar des ahtnischen Geistlichen (Frisur em01): gemeinsame Rechnung für die Haarkarten und die Kopfhaut darunter.
// Die Strähnen laufen vom Wirbel zum Rand. Waagerecht zählt das Bild einmal rund um den Kopf, senkrecht vom Wirbel (0) bis zum Haarrand (1).
// Bild: R Helligkeit, G Länge der Strähne, B Höhe für die Lichtkante, A feine kurze Haare.
uniform sampler2D straehnen : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 mitte = vec3(0.0, 0.0357, 0.0096); // Mitte der Haarkugel im Raum des Netzes
uniform vec3 ton_tief : source_color = vec3(0.050, 0.037, 0.031);
uniform vec3 ton_hell : source_color = vec3(0.235, 0.172, 0.130);

// Winkel des Haarrands unter dem Wirbel, 28 Stellen rund um den Kopf, vom Nacken über die rechte Schläfe und die Stirn; aus den Enden der Karten, geglättet
const float RAND[28] = float[](
	2.176, 2.134, 2.066, 1.968, 1.815, 1.616, 1.465, 1.411, 1.354, 1.222, 1.078, 0.981, 0.935, 0.925,
	0.924, 0.931, 0.974, 1.073, 1.219, 1.351, 1.409, 1.464, 1.618, 1.820, 1.974, 2.071, 2.137, 2.177);

// x: Anteil rund um den Kopf, y: Winkel unter dem Wirbel
vec2 haar_ort(vec3 ort) {
	vec3 d = ort - mitte;
	return vec2(fract(atan(-d.x, -d.z) / TAU), acos(clamp(d.y / max(length(d), 1e-5), -1.0, 1.0)));
}

float haar_rand(float rund) {
	float x = rund * 28.0 - 0.5;
	int i = int(floor(x));
	return mix(RAND[(i + 28) % 28], RAND[(i + 29) % 28], smoothstep(0.0, 1.0, x - floor(x)));
}

// Am Nacken springt der Winkel von 1 auf 0; ohne diese Korrektur stünde dort ein verwaschener Strich.
vec4 haar_bild(vec2 uv, vec2 dx, vec2 dy) {
	dx.x -= round(dx.x);
	dy.x -= round(dy.x);
	return textureGrad(straehnen, vec2(uv.x, clamp(uv.y, 0.004, 0.996)), dx, dy);
}

// Dasselbe Bild feiner gestaucht (mal = ganze Zahl), für die kurzen Haare am Ansatz
vec4 haar_bild_fein(vec2 uv, vec2 dx, vec2 dy, float mal, float versatz) {
	dx.x = (dx.x - round(dx.x)) * mal;
	dy.x = (dy.x - round(dy.x)) * mal;
	return textureGrad(straehnen, vec2(uv.x * mal + versatz, clamp(uv.y, 0.004, 0.996)), dx, dy);
}

vec3 haar_ton(float helligkeit) {
	return mix(ton_tief, ton_hell, pow(helligkeit, 1.5) * 1.15);
}

// Glanzstreifen quer zur Strähne, auf hellen Strähnen stärker
vec3 haar_glanz(vec3 farbe, vec3 weg, vec3 zum_licht, vec3 blick, float hell) {
	float h = dot(normalize(weg), normalize(zum_licht + blick));
	return vec3(0.085, 0.062, 0.045) * pow(sqrt(max(0.0, 1.0 - h * h)), 45.0) * min(1.3 * farbe.r / ton_hell.r, 1.3) * clamp(hell + 0.2, 0.0, 1.0);
}
