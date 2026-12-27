// Hautfarbe über OKLab, gemeinsam für Editor-Kopf und Körper. Lizenz: MIT (Code).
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

// L skaliert mit Ziel-L / Bezug-L, a und b werden verschoben. Mit saum bleibt Leinen (fast ohne Rotanteil) unverändert.
vec3 haut_umfaerben(vec3 alb, vec3 ziel_rgb, vec3 bezug, float w, bool nur_haut) {
	vec3 lab = lin_zu_oklab(alb);
	if (nur_haut) w *= smoothstep(0.018, 0.034, lab.y);
	vec3 ziel = lin_zu_oklab(ziel_rgb);
	vec3 neu = vec3(lab.x * ziel.x / max(bezug.x, 0.001), lab.yz + (ziel.yz - bezug.yz));
	return clamp(oklab_zu_lin(mix(lab, neu, w)), 0.0, 1.0);
}
