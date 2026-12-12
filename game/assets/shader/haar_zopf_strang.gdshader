// Haar H1 (Reichsgilde): aus der Charakter-Werkstatt (z_m1/zopf_strang.gdshader) uebernommen, eigener Code (MIT). Haarfarbe je Figur als Instanzparameter (linear), nicht global.
shader_type spatial;
// Straehnenzopf (Konzept Baerte 4.1, Technikprobe A2): jede Straehne ist ein Linienband mit 2 Ecken je Punkt.
// Godot skinnt Ort (VERTEX) und Straehnenrichtung (NORMAL) am Skelett der Federkette; erst danach spannt dieser Shader
// das Band quer zur Richtung und zum Blick auf. Licht wie bart_strand.gdshader (zwei Glanzlichter, Farbstreuung).
// UV = (Seite -1/+1, Lauf 0..1), UV2 = (gebackene Fugen-AO, Zufall je Straehne), COLOR = (Breite, Deckung, -, -).
render_mode skip_vertex_transform, cull_disabled, depth_prepass_alpha;

instance uniform vec4 haarfarbe = vec4(0.12, 0.08, 0.05, 1.0);      // linear; je Figur per set_instance_shader_parameter (HaarFarbe.Setzen)
uniform float fiber_radius = 0.0004;
uniform float expand_pixels = 0.71;
uniform float k_diffuse = 0.30;
uniform float k_spec1 = 0.01;
uniform float spec_exp1 = 30.0;
uniform float k_spec2 = 0.03;
uniform float spec_exp2 = 12.0;
uniform float cone_angle_deg = 10.0;
uniform float color_variation : hint_range(0.0, 1.0) = 0.2;      // A4: wie das Barthaar (bart_endstand.gd, _haar_material)
// A4: gleiches Lichtmodell wie bart_strand. Dort ist AO = mix(1 - root_shadow, 1, Lauf); hier uebernimmt die gebackene Fugen-AO diese Rolle
// im selben Bereich (1 - fugen_schatten .. 1). Die Farbe wird nicht mehr zusaetzlich mit der AO abgedunkelt, der Glanz nicht mehr gedaempft.
uniform float fugen_schatten : hint_range(0.0, 1.0) = 0.4;
uniform float ansatz_t : hint_range(0.0, 1.0) = 0.75;      // Farbverlauf: der Zopf setzt die Bartspitze fort (Lauf des Barthaars an der Bandoberkante)
uniform float buendel_hell : hint_range(0.0, 0.5) = 0.0;      // Fertigbau: Aufhellung im Buendel unter dem Lederband (COLOR.b), gleicht den Schlagschatten des Bandes aus
uniform float alt_a2 = 0.0;          // 1 = Schattierung der Probe A2 (nur zum Vergleich)
uniform float spitze_faktor = 1.1111;
uniform float ao_staerke : hint_range(0.0, 1.0) = 1.0;
uniform float ao_ansicht = 0.0;      // Pruefung: 1 = nur die gebackene AO zeigen

varying vec3 v_tangent;
varying vec3 v_color;
varying float v_side;
varying float v_half_width;
varying float v_expanded;
varying float v_ao;
varying float v_deck;

void vertex() {
	vec3 p = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 t = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	bool ortho = PROJECTION_MATRIX[3][3] > 0.5;      // Schattenpass der Sonne
	vec3 blick = ortho ? vec3(0.0, 0.0, -1.0) : normalize(p);
	vec3 right = cross(t, blick);
	float rl = length(right);
	right = rl > 1e-5 ? right / rl : vec3(1.0, 0.0, 0.0);
	float r = fiber_radius * COLOR.r;
	vec4 c0 = PROJECTION_MATRIX * vec4(p - right * r, 1.0);
	vec4 c1 = PROJECTION_MATRIX * vec4(p + right * r, 1.0);
	vec2 s0 = c0.xy / max(c0.w, 1e-4) * VIEWPORT_SIZE * 0.5;
	vec2 s1 = c1.xy / max(c1.w, 1e-4) * VIEWPORT_SIZE * 0.5;
	v_half_width = max(0.5 * length(s1 - s0), 1e-4);
	float px = r / v_half_width;
	v_expanded = v_half_width + expand_pixels;
	v_side = UV.x;
	VERTEX = p + right * UV.x * v_expanded * px;
	NORMAL = normalize(cross(right, t));
	v_tangent = t;
	float h3 = fract(sin(UV2.y * 3517.77) * 43758.5453);
	if (alt_a2 > 0.5) {
		v_ao = mix(1.0, UV2.x, ao_staerke) * mix(0.78, 1.0, h3);
	} else {
		float bake = clamp((UV2.x - 0.30) / 0.70, 0.0, 1.0);      // zopf_bau backt 0,30 (tiefste Fuge) bis 1,0 (frei)
		v_ao = 1.0 - fugen_schatten * ao_staerke * (1.0 - bake) * mix(0.85, 1.0, h3);
	}
	v_deck = COLOR.g;
	float h1 = fract(sin(UV2.y * 1291.98) * 43758.5453);
	float h2 = fract(sin(UV2.y * 782.33) * 43758.5453);
	vec3 c = haarfarbe.rgb * mix(1.0, spitze_faktor, alt_a2 > 0.5 ? UV.y * 0.5 : mix(ansatz_t, 1.0, UV.y));
	c *= 1.0 + color_variation * (h1 - 0.5) * 1.4;
	c *= mix(vec3(1.0), vec3(1.0 + (h2 - 0.5) * 0.3, 1.0, 1.0 - (h2 - 0.5) * 0.3), color_variation);
	v_color = c * (1.0 + buendel_hell * COLOR.b);
}

void fragment() {
	ALBEDO = v_color * (alt_a2 > 0.5 ? v_ao : 1.0);      // A4: Fugen nur noch ueber AO (wie root_shadow beim Barthaar), nicht doppelt in der Farbe
	float dist = abs(v_side) * v_expanded;
	ALPHA = clamp((v_expanded - dist) / max(expand_pixels, 1e-3), 0.0, 1.0) * v_deck;
	AO = v_ao;
	AO_LIGHT_AFFECT = 1.0;
	if (ao_ansicht > 0.5) {
		ALBEDO = vec3(0.0);
		EMISSION = vec3(v_ao);
	}
}

void light() {
	vec3 T = normalize(v_tangent);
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
	float glanz = alt_a2 > 0.5 ? v_ao * v_ao : 1.0;      // A4: Glanz wie beim Barthaar; die Fuge daempft ihn schon ueber AO_LIGHT_AFFECT (Z16)
	DIFFUSE_LIGHT += (k_diffuse * sin_tl + k_spec2 * pow(spec_tip, spec_exp2) * glanz) * light_col;
	SPECULAR_LIGHT += k_spec1 * pow(spec_root, spec_exp1) * glanz * light_col;
	if (ao_ansicht > 0.5) {
		DIFFUSE_LIGHT = vec3(0.0);
		SPECULAR_LIGHT = vec3(0.0);
	}
}
