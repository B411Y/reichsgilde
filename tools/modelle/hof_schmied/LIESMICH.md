# Höfe hinter der Schmiede (`props/hof_schmied.glb`)

Eigenes Modell mit den Stücken der drei Höfe (Stufe 1 bis 3), dem Zauntor und der Torstufe. Jedes Stück ist ein Knoten `<Name>`,
die Fernfassung `<Name>_Fern` (bei `Scheite` gibt es keine). Dazu drei Bodenbilder `texturen/bodenflecke/hof_schmied_1..3.png`.
Im Spiel seit Schritt 2 (Daten und Aufstellen), das Tor seit Schritt 3.

## Dateien

| Datei | Inhalt |
|---|---|
| `masse.py` | Maße, Farben, Oberflächen, Grenzen und die Aufstellung für Ansichten und Prüfung |
| `form.py` | Die Formen in Sculta (feste Saaten), schreibt `formen/*.sculta` |
| `formen/` | Die eigenen Sculta-Formen, eine Datei je Netz |
| `bau.py` | Blender: Farbe und Oberfläche je Fläche, Fernfassung, Ausgabe als GLB |
| `boden.py` | Die drei Bodenbilder (alter Schmiedefleck darunter, Hofbild darüber) |
| `pruefen.py` | Prüfung der GLB, mit `--gegenprobe` je ein absichtlicher Fehler |

`Scheitwand`, `Hackklotz` und `Loeschtrog` stammen aus `props/fuellung_holzplatz.glb` und `props/fuellung_wasserstelle.glb`
(nur Stoffe zusammengelegt, der Trog ohne Holzpfosten und Auslauf). Deren Unterseiten fehlen in der Vorlage.

## Stoffe in der GLB

`Farben` (Eckenfarbe und Oberflächen-Code in der UV-Schicht `Art`, wie bei den anderen Modellen), `Pflaster`, `Glut`, `Laub hell`.
Keine Bilder, keine neuen Einträge in der Materialbibliothek.

## Nachbau

Gebraucht: Sculta 0.4.7, Blender 5.2, Python mit `numpy` und `Pillow`. Aufruf aus diesem Ordner:

1. `python -X utf8 form.py <Rohordner> --sculta <Pfad zu sculta>` (mit `--nur Truhe,Bank` nur einzelne Stücke)
2. `blender -b --factory-startup -t 4 --python-exit-code 1 -P bau.py -- <Rohordner>` (schreibt `game/assets/modelle/props/hof_schmied.glb`)
3. `python -X utf8 boden.py` (schreibt die Bodenbilder)
4. `python -X utf8 pruefen.py` und `python -X utf8 pruefen.py --gegenprobe`

Zweimal gebaut kommt dieselbe Datei heraus (Byte für Byte), auch bei den Bildern.

## Für den Einbau (Schritt 2)

- Lage je Stück in Metern des Hausmodells: `masse.py`, `AUFSTELLUNG` (x, z, Drehung). Tor bei x −5,095, z −6,72.
- Boden: 19,2 × 17 m, Mitte (0, 0), `AlbedoMix` 0,95; bis 20 cm Höhe färbt der Fleck alles, darum ist er über Platten und
  Pflaster fast durchsichtig.
- Fern fehlen Kanten und Kleinteile, die Flächen wirken dort heller; `masse.py`, `FERN_HELL` dunkelt deren Eckenfarbe ab, damit der Wechsel
  nah und fern nicht springt. Bank, Truhe, Stangengestell und Plattenweg bleiben fern gegliedert wie nah (Brett auf zwei Steinen, zwei Bänder, einzelne Stangen, fünf Felder).
- Die Fernfassung des Tors ist zwei Pfosten und ein Blatt, so hoch und breit wie das Tor nah (beim Zoomen springt nichts), in der
  Flucht und Farbe des Zauns; der Zaun selbst ist im Hausmodell (auch in der Ferne derselbe).
- Das Tor (`hoefe.json`, „tor“, Stufe 2 und 3) stellt `Stadtansicht.Hoefe.cs` je Haus: am Hang mit `Torstufe` (Regel in `Hofplan.Torstufen`), gar nicht,
  wenn der Streifen dahinter verstellt ist oder mehr als sechs Stufen nötig wären. Maße des Tors prüft `HofplanTests.cs` an den Hausmodellen.
