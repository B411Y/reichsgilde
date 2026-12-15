// Modellraum des v6-Kopfes, auch für die Strähnen der Editorvorschau.
vec3 hals_drehen(vec3 v, vec4 zurueck) {
	vec3 q = zurueck.xyz;
	return v + 2.0 * cross(q, cross(q, v) + zurueck.w * v);
}

float kopfgewicht(vec3 punkt, bool mit_bart) {
	// Kopf und Hals sind bei v6 ein Netz. Im Nacken weich überblenden, das vorspringende Kinn
	// und den Bartansatz voll mitnehmen. Die manuelle Drehung bleibt für die ganze Büste erhalten.
	float kinn = smoothstep(0.50, 0.80, punkt.z) * smoothstep(-1.05, -0.86, punkt.y);
	// Breite Schultern (Ork und Oger) reichen seitlich weiter hinauf.
	float ansatz = -0.86 + 0.08 * smoothstep(0.64, 0.84, abs(punkt.x));
	float kopf = max(smoothstep(ansatz, -0.38, punkt.y), kinn);
	// Die Wurzeln unter dem Kinn sitzen beim bärtigen Zwerg tiefer als die Kinnspitze.
	if (mit_bart) {
		kopf = max(kopf, smoothstep(0.14, 0.28, punkt.z) * smoothstep(-1.07, -0.81, punkt.y));
	}
	return kopf;
}

#ifndef HAAR_STRAEHNEN
// Inverse Idle-Drehung im Modellraum. Platz 0 bleibt der Haarfarbe des Bart-Decals vorbehalten.
instance uniform vec4 hals_rueck : instance_index(1) = vec4(0.0, 0.0, 0.0, 1.0);

instance uniform bool hals_bart : instance_index(2) = false;

void vertex() {
	float kopf = kopfgewicht(VERTEX, hals_bart);
	VERTEX = mix(hals_drehen(VERTEX, hals_rueck), VERTEX, kopf);
	NORMAL = mix(hals_drehen(NORMAL, hals_rueck), NORMAL, kopf);
	TANGENT = mix(hals_drehen(TANGENT, hals_rueck), TANGENT, kopf);
	BINORMAL = mix(hals_drehen(BINORMAL, hals_rueck), BINORMAL, kopf);
}
#endif
