// Der dunkle Raum um den Würfeltisch, für alles, was flach auf dem Tisch liegt: Tischplatte (wuerfeltisch.gdshader) und Stadtplan (wuerfelplan.gdshader).
// Zum Bildrand hin versinkt der Tisch im Dunkeln. Am Fuß des Leuchters ist es ebenfalls dunkler: Dort steht sich die Kerze selbst im Licht.

// Volles Licht bis …, ganz dunkel ab … (Bühneneinheiten ab Brettmitte), so viel bleibt übrig; nach oben und unten im Bild geht es schneller
uniform float raum_von = 2.1;
uniform float raum_bis = 6.0;
uniform float raum_rest = 0.08;
uniform float raum_tiefe = 1.45;
uniform vec2 leuchter = vec2(0.0);   // wo der Leuchter steht (X, Z), wie breit sein Teller ist
uniform float leuchter_radius = 0.33;
uniform float leuchter_bis = 1.2;
uniform float leuchter_rest = 0.5;

float raum_hell(vec3 ort) {
	float hell = mix(1.0, raum_rest, smoothstep(raum_von, raum_bis, length(ort.xz * vec2(1.0, raum_tiefe))));
	float fuss = length(ort.xz - leuchter);
	return hell * mix(leuchter_rest, 1.0, smoothstep(leuchter_radius, leuchter_bis, fuss)) * mix(0.25, 1.0, smoothstep(0.9, 1.3, fuss / leuchter_radius)); // weit und weich, dazu dicht am Teller
}
