# Herkunft der Bodenflecke (Decals unter den Gebäuden)

`bodenfleck_<art>_{klein,gross}.png` (zehn Arten, je zwei Größenklassen, je 512 × 512, sRGB mit Alpha) baut `tools/modelle/bodenflecke/bodenflecke.py` (Python 3, Pillow, numpy; keine Bild-KI) aus fünf fremden CC0-Texturen von Poly Haven (1K-JPG, nur die Farbe `<Asset-ID>_diff_1k.jpg`; abgerufen am 24.11.2026 über `api.polyhaven.com/files/<Asset-ID>`; Quelldateien nicht im Repository). Verwendet in `game/scripts/Stadtansicht.Bodenfleck.cs`.

**Lizenz der Quellen: CC0 1.0 Universal (Public Domain)**, https://polyhaven.com/license (Zitat in `game/assets/texturen/modelle/HERKUNFT.md`). Die Bilder selbst: Alle Rechte vorbehalten (`LICENSE-INHALTE.md`).

| Asset-ID | Name | Urheber | Seite | SHA-256 der JPG-Datei | Verwendet für |
|---|---|---|---|---|---|
| `brown_mud_dry` | Brown Mud Dry | Rob Tuytel | https://polyhaven.com/a/brown_mud_dry | `a56281b644de614787340f3db45e28d2f72ec32fc19a442f99002bae0ab11398` | Wohnhaus, Schmiede, Schreiner, Steinmetz, Alchimist/Parfumeur, Vorplatz: Erde, Staub |
| `gravel_floor_02` | Gravel Floor 02 | Jenelle van Heerden, Dimitrios Savva | https://polyhaven.com/a/gravel_floor_02 | `ac9874264762a9e8d337e684259d51dac41a012933f0d8013033fee7076383f3` | Wohnhaus: Traufkies; Steinmetz: Splitt; Sockelsaum: Steine |
| `burned_ground_01` | Burned Ground 01 | Rob Tuytel | https://polyhaven.com/a/burned_ground_01 | `be83310cad64d23539e628f14525af651a03646f5a1cc6029bd19a9446ea72f9` | Schmiede: Kohlestaub, Asche; Alchimist/Parfumeur: Ruß |
| `brown_mud_03` | Brown Mud 03 | Rob Tuytel | https://polyhaven.com/a/brown_mud_03 | `6da4fbd6fc5d21044dcbdbd96e098fb464ed544b42c982e72ce8ccd1d53686c5` | Hof, Wirt, Marktstände, Alchimist/Parfumeur, Sockelsaum: Matsch, nasse Erde |
| `cobblestone_large_01` | Cobblestone Large 01 | Rob Tuytel | https://polyhaven.com/a/cobblestone_large_01 | `135e067ac9943b1c3782eae5242bac317725d0885398c94656f4e3b7c21eccf2` | Dom, Rathaus, Kirchen, Stapelhaus: Vorplatz |

Nachbearbeitung (alles im Skript, Fassung 24.11.2026 zweite Runde): vom Foto bleibt nur die feine Zeichnung der Helligkeit (Hochpass), in fester Metergröße gekachelt (etwa 3 m je Kachel); die Helligkeit wird auf drei Stufen vereinfacht und auf eine gedämpfte Grundfarbe nahe am Stadtlehm gelegt (Schmiede: gleichmäßig dunkelgrau, kein Weiß); wenige kleine Körner in einer Akzentfarbe (Schlacke, Kies, Späne, Stroh) aus gerechnetem, fest gesätem Rauschen; leichte großflächige Helligkeitswolken; weicher, zum Rand auslaufender Alpha-Rand, innen in Wolken nicht ganz deckend. Das große Bild deckt doppelt so viel Fläche bei gleich großer Kachelung.

## Gebrauchsspuren im Werkraum der Schmiede, Stufe 1

`schmied_s1_russ.png`, `schmied_s1_boden.png`, `schmied_s1_kruemel.png` (je 512 × 512) und `schmied_s1_asche.png` (512 × 256), alle sRGB mit Alpha, dazu die Normalbilder `schmied_s1_asche_normal.png` und `schmied_s1_kruemel_normal.png` (OpenGL, Grün nach oben, aus derselben gerechneten Höhe) sind mit einem eigenen Skript berechnet (Python 3, Pillow, NumPy, SciPy, feste Saat; keine Bild-KI; Skript nicht im Repository, nicht zu verwechseln mit `tools/modelle/schmied_s1_ausstattung/bau.py`). Asche und Krümel sind ganz gerechnet. Die Körnung von Staub und Ruß kommt aus `bodenfleck_schmiede_klein.png` und `bodenfleck_dunkel_gross.png` (oben beschrieben, Quellen Poly Haven CC0 1.0), umgefärbt. Verwendet in `game/scripts/Stadtansicht.SchmiedAusstattungEins.cs`. Die Bilder: Alle Rechte vorbehalten (`LICENSE-INHALTE.md`), Quellen CC0 1.0.

## Bodenbilder der Höfe hinter der Schmiede

`hof_schmied_1.png` bis `hof_schmied_3.png` (je 1024 × 1024 für 19,2 × 17 m im Hausmodell, sRGB mit Alpha) baut `tools/modelle/hof_schmied/boden.py` (Python 3, Pillow, numpy; keine Bild-KI): unten der Schmiedefleck `bodenfleck_schmiede_gross.png` (oben beschrieben, Quellen Poly Haven CC0 1.0), darüber das mit fester Saat gerechnete Hofbild (Erde, Staub, Kohle, Nässe, Ruß, Späne, Tritte); über Platten und Pflaster fast durchsichtig. Die Bilder: Alle Rechte vorbehalten (`LICENSE-INHALTE.md`), Quellen CC0 1.0.
