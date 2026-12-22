// Gerastertes Aus- und Einblenden (Karren, KW-14, 22.12.2026): Statt halbdurchsichtig zu zeichnen (milchig, ohne Schatten) lässt der Shader
// je Bildpunkt einen Teil weg, nach einem festen Bayer-Raster 4×4 in Bildschirmpunkten (FRAGCOORD). Bei Deckkraft d bleibt der Anteil d stehen,
// gleichmäßig verteilt; im Schattendurchgang gilt dasselbe Raster in der Schattenkarte, der Schatten blendet also mit. Mit Pixel-Look ist
// FRAGCOORD schon der grobe Bildpunkt: ein Rasterfeld ist dann 2×2 bzw. 3×3 Bildschirmpunkte groß und bleibt ruhig.
// Eingebaut von Ditherblende.cs in eine Kopie des Shaders (nur während der Blende); die Deckkraft kommt aus „instance uniform float rg_blende“.
#ifndef RG_BLENDE_INC
#define RG_BLENDE_INC

const float RG_BAYER[16] = float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

// Schwelle des Bildpunkts (1/32 … 31/32): sichtbar, solange die Deckkraft darüber liegt
float blende_schwelle(vec2 punkt) {
	ivec2 p = ivec2(mod(floor(punkt), 4.0));
	return (RG_BAYER[p.y * 4 + p.x] + 0.5) / 16.0;
}

#endif
