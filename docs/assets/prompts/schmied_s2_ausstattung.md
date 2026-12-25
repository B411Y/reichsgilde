# schmied_s2_ausstattung

Feine Einrichtung der Schmiede Ausbaustufe 2 (Innenraum): `game/assets/modelle/innen/schmied_s2_ausstattung.glb`, gebaut am 25.12.2026 von Claude nach dem Plan der Außenstelle. Keine neue Bild- oder Modell-KI und kein neuer Prompt. Am selben Tag nach dem Prüfbericht nachgebessert (Nägel, mehr Brocken, Klingen, Schürzen, Zuggriff am Riemen), nach dem zweiten Prüfbericht noch einmal (Zange und Stabeisen aufgelegt, zwei Klingen schräg, Nagelkasten dunkler), nur mit den Skripten unten.

## Ablauf

1. `tools/modelle/schmied_s2_ausstattung/form.py`: Formen aus Sculta 0.4.7 (Rohre, Quader, gefaste Balken, Haufen aus einzelnen Brocken, Blechschürzen, Laternen).
2. `bild.py`: ein Sammelbild (Farbe und Normalen, 1024²). Leder, Kohle, rohes Eisen, Klingenstahl und Wasser sind gerechnet (NumPy, fester Zufallskeim); Schaufel, Sortierbord und Faltenbalg sind die auf halbe Kante verkleinerten Bilder der vorhandenen Requisiten.
3. `bau.py` (Blender 5.2): UVs, Stoffe, Netze, Export. Aus vorhandenen Dateien des Repositorys kommen die vereinfachten Netze von `innen/props/faltenbalg.glb`, `sortierbord.glb` und `kohlenschaufel.glb` (Tripo Smart Mesh P2.0, Prompts: `tripo_props_faltenbalg.md`, `tripo_props_sortierbord.md`, `tripo_props_kohlenschaufel.md`) und das Rad von `karren/karren_hand.glb` (eigenes Skript `tools/modelle/karren.py`).

Holz und Eisen tragen im Spiel die vorhandenen Stoffe des Raums (`Schmied_Eiche`, `Schmied_Dielen`, `Eisen`, `Glut`); die gleichnamigen Stoffe in der Datei sind nur Platzhalter.
