// Dreieckswimpel an Schnueren zum Festmarkt (Stadtansicht.Festmarkt.cs). Wellenformel wie fahne.gdshader; alle Wimpel eines Platzes in einem Netz.
// UV.x = 0 an der Schnur bis 1 an der Spitze, UV.y quer; UV2 = Haengelaenge, Breite; NORMAL = waagerecht quer zur Schnur;
// COLOR = Tuchfarbe, Alpha = Phase. Ausschlag nur waagerecht: die Spitze kommt nie tiefer als in Ruhe.
shader_type spatial;
render_mode cull_disabled;
global uniform vec2 wind_richtung;
global uniform float wind_staerke;
uniform float ausschlag = 0.2;

void vertex() {
	float an = clamp(wind_staerke * 20.0, 0.0, 1.0); // 0 bei abgeschalteten Fahnen: dann ruht auch das Licht auf dem Tuch
	float wirk = an * (0.3 + wind_staerke);
	float u = UV.x;
	float v = UV.y;
	float phase = COLOR.a * 6.283;
	float t = TIME * (1.0 + 1.5 * wind_staerke);
	float g = pow(u, 1.35);
	float w = sin(u * 5.5 - t * 2.6 + phase) + sin(u * 10.5 - t * 4.1 + phase * 1.7) * 0.4 + sin(v * 4.0 + u * 3.0 - t * 1.9 + phase * 0.6) * 0.25;
	float boe = 0.8 + 0.2 * sin(t * 0.37 + phase) + 0.15 * sin(t * 0.91 + phase * 2.3);
	float aus = w * g * boe * ausschlag * UV2.x * wirk;
	float drueck = dot(normalize(wind_richtung + vec2(0.0001)), NORMAL.xz) * wind_staerke * g * UV2.x * 0.3;
	vec3 quer = NORMAL;
	VERTEX += quer * (aus + drueck);
	NORMAL = normalize(quer + vec3(0.0, (w * 0.35) * u * an, 0.0));
}

void fragment() {
	ALBEDO = pow(COLOR.rgb, vec3(2.2));
	if (!FRONT_FACING) NORMAL = -NORMAL;
	ROUGHNESS = 0.9;
	SPECULAR = 0.25;
}
