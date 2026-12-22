shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
// Staubwolken der Baustelle. Jede Wolke entsteht oben an der Bauhöhe und bleibt dann
// an ihrer Höhe (Bahn in BauStaub.cs). Der Staub ist Dunst, kein festes Dach.
uniform float nacht = 0.0;
// Nimmt den Staub am fertigen Dach zurück (x); y bleibt für den Aufruf aus C# frei.
uniform vec2 dichte = vec2(1.0);
// Deckung der einzelnen Wolke (0 bis 1) und ihre Helligkeit (S2-8: ±18 %, erdig statt einer hellen Masse).
instance uniform float puff = 0.0;
instance uniform float hell = 0.0;
// Gelände unter der Baustelle und Schnittkante des wachsenden Hauses (Welt-Y). flaeche und drehung bleiben für den Aufruf aus C#.
uniform float grund = -1000.0;
uniform float schnitt = 0.0;
uniform vec4 flaeche = vec4(0.0, 0.0, 1.0, 1.0);
uniform float drehung = 0.0;
// Runde 10: weiches Auslaufen an Wänden, Balken und Boden statt harter Schnittlinien (Tiefe der festen Welt).
uniform sampler2D tiefe : hint_depth_texture, repeat_disable, filter_nearest;
varying vec3 ort;

void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	// Sehr flache, langsame Wellung ohne Gittermuster.
	float flocke = 0.86 + 0.08 * sin(ort.x * 1.3 + ort.z * 0.9 - TIME * 0.4) + 0.06 * sin(ort.y * 1.1 + ort.z * 1.7 + TIME * 0.3);
	// Innenverschattung: Unterseite dunkler, Oberseite und die sonnige Seite heller.
	vec3 welt = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	float oben = 0.66 + 0.38 * clamp(welt.y * 0.5 + 0.5, 0.0, 1.0);
	float seite = 0.94 + 0.08 * clamp(dot(welt, normalize(vec3(0.45, 0.6, 0.35))), -1.0, 1.0);
	// Runde 10: Höhe zur Schnittkante: Täler und Füllung im Rohbau dunkler, Kuppen heller. Keine eintönige Masse.
	float hoehe = smoothstep(schnitt - 1.8, schnitt + 2.4, ort.y);
	float lage = mix(0.56, 1.04, hoehe);
	float wechsel = 0.88 + 0.12 * sin(ort.x * 0.7 - ort.z * 0.55 + ort.y * 0.9 + TIME * 0.15);
	vec3 tag = vec3(0.52, 0.40, 0.27) * (1.0 + hell) * oben * seite * lage * wechsel;
	ALBEDO = mix(tag, vec3(0.048, 0.052, 0.064), sqrt(nacht));
	float saum = max(dot(NORMAL, VIEW), 0.0);
	// Wo die Kugel ins Gelände taucht, weich ausblenden.
	float ueber = smoothstep(grund, grund + 0.5, ort.y);
	// Weich an der festen Welt auslaufen (nur auf kurze Strecke, damit Balken nicht hell durchscheinen).
	float t = textureLod(tiefe, SCREEN_UV, 0.0).r;
	vec4 szene = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, t, 1.0);
	szene.xyz /= szene.w;
	float weich = clamp((VERTEX.z - szene.z) / 0.15, 0.0, 1.0);
	// Dichter Kern, weicher Rand: viele Wolken laufen so ohne Lücke ineinander, ohne harte Kugelkanten.
	ALPHA = clamp(1.35 * puff * dichte.x * flocke * pow(saum, 1.4), 0.0, 1.0) * ueber * weich * (1.0 - 0.46 * nacht);
}
