shader_type spatial;
// Wie beim Standardstoff der Haube: ohne diese Zeile rechnet ein Shader das Streulicht anders und die flach beleuchteten Seiten werden dunkler.
render_mode diffuse_burley, specular_schlick_ggx;

// Hals über der Kaminhaube (Stufe 1, tools/modelle/kamine/hals.py): eine undurchsichtige Fläche, damit auch die Umgebungsverdeckung auf ihr liegt.
// Sie liest eine ruhige Stelle im Blatt der Haube (UV). An der Naht liest sie dieselbe Stelle wie die Haube und blendet von dort nach oben aus:
// COLOR.r ist das Gewicht, die Stelle ist die Kante der Haube (UV2) um COLOR.g / 10 gespiegelt nach unten. Die Verdeckung (AO) gibt es nur auf
// den Flächen der Haube, deshalb immer an der Kante (UV2). Vom Stoff der Haube stammen Farbton,
// Bilder und Stärken. Anders als an der Haube: Das Relief kommt auch an der Naht aus der ruhigen Stelle (UV), die Rauheit ist fest 0,9 statt aus
// dem Bild, Metall 0.
uniform vec4 farbton : source_color = vec4(1.0);
uniform sampler2D farbe : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normalbild : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float relief = 1.0;
uniform sampler2D verdeckung : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float verdeckung_licht = 0.0;

void fragment() {
	vec3 ruhig = texture(farbe, UV).rgb;
	vec3 wie_haube = texture(farbe, UV2 + vec2(0.0, COLOR.g * 0.1)).rgb;
	ALBEDO = farbton.rgb * mix(ruhig, wie_haube, COLOR.r);
	NORMAL_MAP = texture(normalbild, UV).rgb;
	NORMAL_MAP_DEPTH = relief;
	AO = texture(verdeckung, UV2).r;
	AO_LIGHT_AFFECT = verdeckung_licht;
	ROUGHNESS = 0.9;
	METALLIC = 0.0;
}
