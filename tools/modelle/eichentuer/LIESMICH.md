# Verstärkte Eichentür (Entwurf 22.12.2026)

Eine GLB `eichentuer.glb` mit drei Größen als eigene Knoten (`Klein` 0,90 × 2,07 m, `Gross` 1,10 × 2,30 m, `Portal` 1,54 × 2,67 m), Tiefe 0,12 m, Ursprung unten in der Mitte, Vorderseite (Bänder, Schloss, Klopfring) zeigt nach +Z. Je Größe: `<Größe>_Nah` (Eiche + Eisen), `<Größe>_Fern` (höchstens 60 Dreiecke) und der leere Anker `<Größe>_Drehpunkt` an der Bandseite (links, von vorn gesehen). Zusätzlich nur zum Ansehen: `tor_beschlagen.glb` (Bogentor des Schmieds).

Noch kein Einbau, keine Datei unter `game/`. Alle drei Größen liegen übereinander am Ursprung; der Lader zeigt jeweils eine.

## Nachbau
1. `python -I bau_tuer.py <Rohordner>`: schreibt die Sculta-Skripte (Teile heißen `e_*` Eiche, `s_*` Eisen, `sd_*` dunkles Eisen, `nf_*`/`nb_*` Nagelköpfe vorn/hinten) und ruft Sculta 0.4.7 auf. Schreibt `masse.json` (Dreiecke, Eisenanteil der Vorderseite).
2. `blender -b --factory-startup -P material_tuer.py -- <Rohordner> <Ausgabeordner>`: erzeugt die gemeinsame Textur 512² (links Eiche, rechts Eisen), UV je Teil, die beiden Materialien `Eiche` und `Eisen`, die Knoten und beide GLBs. Unsichtbare Flächen (Nagelböden, Anlageflächen) werden entfernt.
3. Ansichten: `tafel_a.py` (Türen allein), `tafel_b.py` (Türstock Schmied und Tischlerei, Bogentor), `tafel_c.py` (Spielentfernung, Pixel 2 und 3), `tafel_d.py` (Vorderansicht für die Symbolskizze), `tafeln.py` (Pillow, setzt die Tafeln zusammen). Cycles auf der CPU, Blender nur mit `-b`.
