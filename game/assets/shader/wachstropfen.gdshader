// Erstarrter Talg neben der Kerze am Würfeltisch (WuerfelFormen.Wachstropfen; Nutzer, WU-27): flache Lachen mit weichem Rand im Ton der Kerze, der Untergrund scheint ein
// wenig hindurch. Auf dem Pergament zieht das Fett einen matten Hof. Jeder Tropfen ist ein flaches Viereck, die Form wird hier gerechnet; COLOR.r: welche Form, COLOR.g: Hof.
// Das Licht rechnen sie wie der Leuchter selbst (kerzenleuchter.gdshader), so nah an der Flamme.
shader_type spatial;
render_mode blend_mix, depth_draw_never, shadows_disabled;

uniform vec3 flamme;       // Mitte der Flamme (Weltachsen), aus WuerfelBuehne.cs
uniform float helle = 1.0; // Flackern
uniform vec3 talg : source_color = vec3(0.90, 0.77, 0.54);
uniform float licht = 1.55;

varying vec3 welt;
varying vec4 art;

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	art = COLOR;
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float winkel = atan(p.y, p.x);
	float form = 0.62 * (1.0 + 0.09 * sin(2.0 * winkel + art.r * 40.0) + 0.06 * sin(3.0 * winkel + art.r * 71.0) + 0.03 * sin(5.0 * winkel + art.r * 23.0));
	float r = length(p) / form; // 0 in der Mitte, 1 am Rand des Tropfens
	float tropfen = 1.0 - smoothstep(0.78, 1.04, r);
	float hof = art.g * (1.0 - smoothstep(0.9, 1.55, r));
	// Oben eben, nur zum Rand hin fällt er sacht ab
	vec3 n = normalize(vec3(p.x, 0.0, p.y) / max(length(p), 1e-3) * smoothstep(0.35, 1.0, r) * 0.55 + vec3(0.0, 1.0, 0.0));
	vec3 weg = flamme - welt;
	float weit = dot(weg, weg);
	vec3 l = weg / sqrt(weit);
	vec3 blick = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
	float hell = max(dot(n, l) * 0.7 + 0.3, 0.0) / (weit + 0.12);
	float fleck = 0.10 * pow(max(dot(n, normalize(l + blick)), 0.0), 24.0); // matter Schimmer
	float deckt = max(tropfen * mix(0.86, 0.62, smoothstep(0.0, 1.0, r)), hof * 0.22); // zum Rand hin dünner
	vec3 farbe = mix(vec3(0.10, 0.05, 0.02), talg, tropfen);
	ALBEDO = farbe * 0.35;
	EMISSION = (farbe * vec3(1.0, 0.70, 0.40) * hell * licht + vec3(1.0, 0.77, 0.5) * fleck * tropfen) * helle;
	ROUGHNESS = 0.7;
	SPECULAR = 0.2;
	ALPHA = deckt;
}
