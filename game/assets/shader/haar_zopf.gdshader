// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/haar_zopf.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
shader_type spatial;
// Zopf-Shader Fassung i: gleiche Haarfarbe und gleiches Lichtmodell wie die TressFX-Barthaare (bart_strand_i.gdshader).
// - Farbe: Instanzparameter "haarfarbe" je Figur (derselbe Eingang wie beim Bart, linear; die Szene setzt ihn aus der sRGB-Editorfarbe).
//   Es gibt keine zweite Farbe und keinen Tint mehr (alt: tint_rgb und Farbe aus der GLB).
// - Straehneneindruck: die graue Haar-Textur (Atlas) liefert nur die Helligkeitsschwankung je Straehne (relativ zum Mittel),
//   nicht die Farbe; dazu eine leichte Farbtonverschiebung je Straehne (wie color_variation beim Bart).
// - Wurzel/Spitze: Wurzelabdunklung (wurzel_schatten) und Spitzenfarbe (haarfarbe * spitze_faktor) ueber die Laengsrichtung
//   (UV.y, Wurzel oben im Atlas), wie beim Bart ueber die Straehnenlaenge.
// - Licht: Kajiya/Marschner wie tressfx_strand.gdshader. Straehnenrichtung: Lot (Zoepfe haengen) gemischt mit der Richtung
//   steigendes V aus der UV-Ableitung (uv_richtung_anteil); die Mesh-Tangente liegt quer zur Straehne und wird nicht benutzt.
render_mode cull_disabled;

instance uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);      // linear; je Figur per set_instance_shader_parameter (HaarFarbe.Setzen)

uniform sampler2D haar_atlas : source_color, filter_linear_mipmap, repeat_enable;
uniform float atlas_mittel = 0.44;      // mittlere Atlas-Helligkeit (linear), Schwankung wird darauf bezogen
uniform float streifen_staerke = 0.8;   // wie stark die Atlas-Streifen die Helligkeit variieren
uniform float color_variation : hint_range(0.0, 1.0) = 0.2;
uniform float spitze_faktor = 1.1111;
uniform float tip_percentage = 0.5;
uniform float wurzel_schatten : hint_range(0.0, 1.0) = 0.4;
uniform float laenge_v = 0.75;          // UV.y-Bereich einer Zopflaenge im Atlas (Wurzel 0 .. Spitze 1)
uniform float uv_richtung_anteil : hint_range(0.0, 1.0) = 0.0;
uniform float falten : hint_range(0.0, 1.0) = 0.0; // Flechten: abgewandte Flächen dunkler, sonst wirkt der Zopf im weichen Licht der Büste flach
uniform float schere = 0.33;
uniform float k_diffuse = 0.30;
uniform float k_spec1 = 0.01;
uniform float spec_exp1 = 30.0;
uniform float k_spec2 = 0.03;
uniform float spec_exp2 = 12.0;
uniform float cone_angle_deg = 10.0;

varying vec3 v_t; // Straehnenrichtung im Sichtraum (in fragment() gesetzt, in light() gelesen)

void fragment() {
	vec4 t = texture(haar_atlas, UV);
	float rel = clamp(1.0 + streifen_staerke * (t.r / atlas_mittel - 1.0), 0.6, 1.4);
	float d = (t.r / atlas_mittel - 1.0) * 1.5 * color_variation;
	float v = clamp(UV.y / laenge_v, 0.0, 1.0);
	vec3 wurzel = haarfarbe.rgb;
	vec3 farbe = v > 1.0 - tip_percentage ? mix(wurzel, haarfarbe.rgb * spitze_faktor, v) : wurzel;
	farbe *= rel;
	farbe *= vec3(1.0 + d, 1.0, 1.0 - d);
	farbe *= mix(1.0, mix(0.25, 1.1, smoothstep(0.35, 0.95, abs(dot(normalize(NORMAL), normalize(VIEW))))), falten);
	ALBEDO = farbe;
	ALPHA = t.a;
	ALPHA_SCISSOR_THRESHOLD = schere;
	AO = mix(1.0 - wurzel_schatten, 1.0, v);
	AO_LIGHT_AFFECT = 1.0;
	// Straehnenrichtung Wurzel -> Spitze: Lot, optional gemischt mit der Richtung steigendes V (Bildschirmableitungen)
	vec3 lot = normalize((VIEW_MATRIX * vec4(0.0, -1.0, 0.0, 0.0)).xyz);
	vec3 richtung = lot;
	if (uv_richtung_anteil > 0.0) {
		vec3 dp1 = dFdx(VERTEX);
		vec3 dp2 = dFdy(VERTEX);
		vec2 du1 = dFdx(UV);
		vec2 du2 = dFdy(UV);
		float nenner = du1.y * du2.x - du2.y * du1.x;
		vec3 tv = (dp1 * du2.x - dp2 * du1.x) / (abs(nenner) < 1e-12 ? 1e-12 : nenner);
		if (length(tv) > 1e-9) {
			richtung = normalize(mix(lot, normalize(tv), uv_richtung_anteil));
		}
	}
	v_t = richtung;
}

void light() {
	vec3 T = normalize(v_t);
	float cos_tl = dot(T, LIGHT);
	float sin_tl = sqrt(max(0.0, 1.0 - cos_tl * cos_tl));
	float cos_trl = -cos_tl;
	float sin_trl = sin_tl;
	float cos_te = dot(T, VIEW);
	float sin_te = sqrt(max(0.0, 1.0 - cos_te * cos_te));
	float a = radians(cone_angle_deg);
	float cos_root = cos_trl * cos(2.0 * a) - sin_trl * sin(2.0 * a);
	float sin_root = sqrt(max(0.0, 1.0 - cos_root * cos_root));
	float spec_root = max(0.0, cos_root * cos_te + sin_root * sin_te);
	float cos_tip = cos_trl * cos(-3.0 * a) - sin_trl * sin(-3.0 * a);
	float sin_tip = sqrt(max(0.0, 1.0 - cos_tip * cos_tip));
	float spec_tip = max(0.0, cos_tip * cos_te + sin_tip * sin_te);
	vec3 light_col = LIGHT_COLOR * ATTENUATION / PI;
	DIFFUSE_LIGHT += (k_diffuse * sin_tl + k_spec2 * pow(spec_tip, spec_exp2)) * light_col;
	SPECULAR_LIGHT += k_spec1 * pow(spec_root, spec_exp1) * light_col;
}
