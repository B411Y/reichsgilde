// Moebel aus Tripo-Teilen in den Neubau-Innenraeumen (Stube Mensch S1: Tisch, Bank, Truhe, Kessel mit Lagerfeuer; 08.12.2026).
// Anders als die Trim-Sheet-Teile des Hauses tragen diese Netze ihre eigene Farbtextur (UV1, glTF-Material „Moebel_Tripo_*“); die
// Verdeckung (Kontaktschatten zu Raum und Nachbarmoebeln) kommt wie beim Raum aus dem AO-Array der Gruppe auf UV2 (ao_uv2_tex,
// Instanz-Uniform ao_ebene, vom Spiel gesetzt: Stadtansicht.NeubauEinkleiden). Mass der Verdeckung wie building_trim.gdshaderinc.
shader_type spatial;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ao_uv2_tex : filter_linear;
uniform float ao_uv2_strength : hint_range(0.0, 1.0) = 0.75;
uniform float ao_grund : hint_range(0.0, 1.0) = 0.68;
uniform float rauheit : hint_range(0.0, 1.0) = 0.85;
instance uniform int ao_ebene = 0;

void fragment() {
	ALBEDO = texture(albedo_tex, UV).rgb;
	ROUGHNESS = rauheit;
	float house_ao = texture(ao_uv2_tex, vec3(UV2, float(ao_ebene))).r;
	AO = ao_grund * mix(1.0, house_ao, ao_uv2_strength);
}
