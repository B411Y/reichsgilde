# Kerzenleuchter mit Talgkerze für den Würfeltisch (25.12.2026)

Kein Bildgenerator, kein fremdes Bild, kein Fremdmodell, nichts aus dem Original-Spiel.
Geometrie mit Sculta 0.4.7 (kerzenleuchter.sculta). Blender 5.2.5 -b (kerzenleuchter_blender.py): Netzpflege
(Ecken verschweißen, Nadeldreiecke der Sculta-Vereinigungen entfernen, lange Kanten nur tauschen, wenn keine Falte
entsteht, flächengewichtete Normalen), UV, Verschattung backen, Farbe, Rauheit und Normale (je 1024 px) aus eigener
numpy-Rechnung, ein Werkstoff, Anker_Kerze, Export. Die Kerzenwand ist im Normalenbild oben zur Flamme geneigt
(kein eigenes Leuchten); Talg warm und hell, neben jedem Wachslauf ein weicher Schatten an der Außenwand.
Aufruf: sculta eval --unit m --scene kerzenleuchter.sculta --out form.glb, danach
blender -b --factory-startup -t 4 -P kerzenleuchter_blender.py -- form.glb kerzenleuchter.glb texturen ""
Die Skripte hat Claude nach den Vorgaben des Nutzers geschrieben.
