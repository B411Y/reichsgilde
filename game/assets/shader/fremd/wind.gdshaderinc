// Wind Area Effect — Maaack (CC0)
// https://godotshaders.com/shader/wind-area-effect/
// The shader code and all code snippets in this post are under CC0 license and can be used freely without the author's permission. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Zwei Windrichtungen für Gras und Büsche, Rauschmaske in Weltkoordinaten, Modellfarben ohne Mauskräfte.
// Lizenztext und weitere Urheber in LIZENZEN.md.
// S1: Das Wetter gibt die Hauptachse und Stärke vor. Der zweite Zug läuft schräg dazu.
// Die Bewegung hängt an der Weltposition, die Biegung an der Höhe über der eigenen Wurzel.
global uniform vec3 s1_effekte;
global uniform sampler2D s1_windmaske : repeat_enable, filter_linear;

vec2 windzug(vec2 windort, vec2 achse, float tempo, float laenge, float staerke, float zeit) {
	vec2 uv = (windort - zeit * tempo * achse) / laenge;
	float kraft = textureLod(s1_windmaske, uv, 0.0).r;
	return achse * sin((kraft - 0.36) * 3.8) * staerke;
}

vec2 boeen(vec2 windort, float zeit) {
	vec2 achse = normalize(wind_richtung + vec2(0.0001));
	vec2 quer = vec2(achse.y, -achse.x);
	float w = clamp(wetter_wind, 0.0, 1.0);
	vec2 haupt = windzug(windort, achse, 1.9, 15.0, 0.27, zeit);
	vec2 neben = windzug(windort, normalize(quer + 0.15 * achse), 1.05, 8.0, 0.09, zeit);
	return (haupt + neben) * (0.18 + 1.35 * w);
}

// Drehung und einheitliche Skalierung des MultiMesh zurückrechnen. Die Blätter und Zweige
// bekommen am selben Ort dieselbe Auslenkung. Bei halber Höhe ist die Wurzel schon fast steif.
vec3 pflanzenwind(vec3 lokal, vec3 weltort, mat4 modell, float pflanzenmass, float zeit) {
	float h = clamp(lokal.y / pflanzenmass, 0.0, 1.0);
	float skala = max(length(modell[0].xyz), 0.0001);
	vec2 d = boeen(weltort.xz, zeit) * h * h * min(pflanzenmass * skala * 0.58, 1.0);
	vec3 aus = vec3(d.x, -dot(d, d) * 0.12, d.y);
	return transpose(mat3(modell)) * aus / (skala * skala);
}
