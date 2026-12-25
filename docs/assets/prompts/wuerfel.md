# Würfelbrett, Würfelbecher, Knochenwürfel (23.12.2026)

Kein Bildgenerator, kein fremdes Bild, kein Fremdmodell, nichts aus dem Original-Spiel.
Geometrie mit Sculta (brett_1.sculta, becher_3.sculta, wuerfel_1.sculta); UV, Texturen (Farbe, Rauheit, Normale) aus eigener
Rechnung und Export mit Blender -b (mal2.py für Grundwerte, mal4.py für Würfel, Holzbrett und Becher, mal6.py für Lederbrett).
Die Skripte hat Claude nach den Vorgaben des Nutzers geschrieben (Plan: Astra).

## Tischplatte (25.12.2026)

`game/assets/texturen/wuerfel/tisch_{farbe,normale}.webp`: Seit das Würfeln das ganze Bild füllt, ist der Tisch groß zu sehen. Vier dunkle
Eichenbohlen, gerechnet von `tools/oberflaeche/wuerfeltisch.py` (numpy, Pillow; feste Startwerte), Zeichnung passend zur Eiche des Bretts.
Kein Bildgenerator, kein fremdes Bild. Das Skript hat Claude geschrieben.
