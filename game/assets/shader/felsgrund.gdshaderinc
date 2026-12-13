// Fels im Boden auf Karten mit Felsen (Fels R1): Die Textur Fels besteht aus gleich großen Platten mit dunklen Fugen – um ein Felsstück sah das wie
// Pflaster aus. Hier tragen stattdessen Rauschen in drei Größen (etwa 0,8, 2,5 und 8 m) Helligkeit und Höhe; dazu unregelmäßige Risse (Höhenlinien
// eines Rauschens, nur stellenweise, weit weg ausgeblendet), die Körnung der Kies-Textur und in den Senken Schutt (Kies in der Schuttfarbe der
// Gesteinsart). Die Höhe für die Mischung folgt dem Rauschen, damit Gras und Moos in unregelmäßigen Buchten über den Fels wachsen.
// felsgrund_wert: Farbe (rgb) und Höhe (a) aus einer Projektion p (Meter) mit ihren Ableitungen dx, dy.
vec4 felsgrund_wert(vec2 p, vec2 dx, vec2 dy) {
	float r1 = rausch(p * 1.25 + 2.1), r2 = rausch(p * 0.4 + 8.3), r3 = rausch(p * 0.12 + 4.4);
	float km = massstab * 0.6;
	vec4 k = textureGrad(texturen, vec3(p / km, float(T_KIES)), dx / km, dy / km);
	float lk = dot(k.rgb, vec3(0.2126, 0.7152, 0.0722));
	float t = clamp(r2 * 0.35 + r3 * 0.25 + r1 * 0.4, 0.0, 1.0);
	vec3 g = mix(boden_gestein_dunkel * 0.6, boden_gestein_hell * 0.88, smoothstep(0.15, 0.9, t));
	g *= 0.6 + 0.8 * smoothstep(0.04, 0.45, lk);                                   // Körnung
	float nah = 1.0 - smoothstep(0.015, 0.05, max(length(dx), length(dy)));      // Meter je Bildpunkt: Risse nur nah (dünner als ein Bildpunkt flimmerten sie)
	float riss = (1.0 - smoothstep(0.0, 0.025, abs(rausch(p * 0.9 + 5.5) - 0.5))) * smoothstep(0.35, 0.6, r1)
		* smoothstep(0.42, 0.58, rausch(p * 2.3 + 1.9)) * nah;                    // kurze Stücke, nicht durchgezogen
	g *= 1.0 - 0.5 * riss;
	float senke = smoothstep(0.38, 0.66, (1.0 - r2) * 0.6 + (1.0 - r1) * 0.4);
	vec3 schutt = mix(k.rgb, boden_gestein_schutt * (0.55 + 1.5 * lk), 0.65);
	g = mix(g, schutt, senke * 0.85);
	// Erde und Moos in Flecken (etwa 2–3 m): Der Fels liegt nie ganz blank
	float fleck = rausch(p * 0.33 + 12.7);
	g = mix(g, vec3(0.075, 0.062, 0.045) * (0.8 + 0.5 * lk), smoothstep(0.62, 0.8, fleck) * 0.6);
	g = mix(g, jahreszeit_wiese(vec3(0.08, 0.1, 0.035)) * (0.7 + 0.6 * lk), smoothstep(0.7, 0.85, 1.0 - fleck + (r3 - 0.5) * 0.3) * 0.55);
	return vec4(g, clamp(0.25 + 0.45 * r2 + 0.2 * r1 - 0.3 * senke + 0.2 * k.a * senke - 0.2 * riss, 0.0, 1.0));
}
