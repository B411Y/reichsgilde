// Wind Area Effect — Maaack (CC0)
// https://godotshaders.com/shader/wind-area-effect/
// The shader code and all code snippets in this post are under CC0 license and can be used freely without the author's permission. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Zwei Windrichtungen für Gras und Büsche, Wellen in Weltkoordinaten, Modellfarben ohne Mauskräfte.
// Lizenztext und weitere Urheber in LIZENZEN.md.
// S1: Das Wetter gibt die Hauptachse und Stärke vor. Der zweite Zug läuft schräg dazu.
// Die Bewegung hängt an der Weltposition, die Biegung an der Höhe über der eigenen Wurzel.
global uniform vec3 s1_effekte;

// Die Zeit treibt die Böe selbst an. Eine langsamere Querwelle versetzt die Front,
// damit benachbarte Büschel gemeinsam schwingen, aber keine geraden Reihen entstehen.
float windzug(vec2 windort, vec2 achse, float tempo, float laenge, float zeit) {
	float phase = (dot(windort, achse) - zeit * tempo) * (TAU / laenge);
	float seitlich = dot(windort, vec2(achse.y, -achse.x));
	return sin(phase + 1.2 * sin(seitlich * 0.65 + phase * 0.37));
}

vec2 boeen(vec2 windort, vec2 achse, float zeit) {
	vec2 quer = vec2(achse.y, -achse.x);
	float w = clamp(wetter_wind, 0.0, 1.0);
	// Nur in Windrichtung drücken, quer dazu nach beiden Seiten wiegen.
	float haupt = 0.5 + 0.5 * windzug(windort, achse, 3.2, 9.0, zeit);
	float neben = windzug(windort, normalize(quer + 0.15 * achse), 1.4, 5.0, zeit);
	return (achse * (0.27 * haupt) + quer * (0.09 * neben)) * (0.18 + 1.35 * w);
}

// Drehung und einheitliche Skalierung des MultiMesh zurückrechnen. Die Blätter und Zweige
// bekommen am selben Ort dieselbe Auslenkung. Bei halber Höhe ist die Wurzel schon fast steif.
vec3 pflanzenwind(vec3 lokal, vec3 weltort, mat4 modell, float pflanzenmass, float zeit) {
	float h = clamp(lokal.y / pflanzenmass, 0.0, 1.0);
	float skala = max(length(modell[0].xyz), 0.0001);
	vec2 achse = normalize(wind_richtung + vec2(0.0001));
	vec2 d = boeen(weltort.xz, achse, zeit) * h * h * min(pflanzenmass * skala * 0.58, 1.0);
	vec3 aus = vec3(d.x, -dot(d, d) * 0.12, d.y);
	return transpose(mat3(modell)) * aus / (skala * skala);
}
