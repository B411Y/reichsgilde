# Holzkisten und Eisenbündel der Warenstapel

Baut `game/assets/modelle/innen/reisekiste_{a,b}.glb`, `nagelkiste_{a,b}.glb`, `eisenbuendel_{a,b}.glb` und `brand_<ware>.png` / `brand_<ware>_normal.png`. Im Spiel: `Warenbehaelter.cs` (Zuordnung), `Stadtansicht.Warenkisten.cs` (Netze und Stoffe).

## Aufruf

`<vorlagen>` enthält die Vorlagebilder `kiste_a.png` und `kiste_c.png` (nicht im Repository, siehe `docs/assets/prompts/warenkisten.md`), `<arbeit>` ist ein Arbeitsordner außerhalb des Repositorys. Python braucht NumPy, OpenCV und Pillow. In den Skripten heißt die Reisekiste `kiste_c`, die Nagelkiste `kiste_a`.

```bash
(cd <arbeit> && mkdir zeichen aus c cb a ab && python umrisse.py)         # Umrisse der Zeichen nach zeichen/ (Skript mit vollem Pfad aufrufen)
python kiste_brand.py <arbeit>/zeichen <arbeit>/aus silber beschlag dolch silberring   # Reihenfolge = Zufallskeim, neue Waren hinten anhängen
python kiste_c.py <vorlagen>/kiste_c.png <arbeit>/c                       # Farbfassung a
python kiste_c.py <vorlagen>/kiste_c.png <arbeit>/cb b                    # Farbfassung b, gleiches Netz
blender -b --factory-startup -P kiste_glb.py -- kiste_c <arbeit>/c <arbeit>/reisekiste_a.glb Kiste_C
blender -b --factory-startup -P kiste_glb.py -- kiste_c <arbeit>/cb <arbeit>/reisekiste_b.glb Kiste_C
```

Nagelkiste ebenso mit `kiste_a.py`, `kiste_a`, `Kiste_A` (sie holt das Seil aus `kiste_c.png`).

Eisenbündel (braucht zusätzlich SciPy). `eisen_1.png` ist sein Vorlagebild, `holz.png` (440 × 850) das entzerrte Vorderbrett aus dem Vorlagebild des Blasebalgs mit gefülltem Loch und ohne Nägel; beide liegen nicht im Repository:

```bash
python eisen_karten.py <vorlagen>/eisen_1.png <vorlagen>/holz.png <arbeit> a     # Farbe, Normalen, Rauheit und Metall; ebenso b (rostiger)
python eisen_netz.py <arbeit>                                                   # ein Netz für beide Fassungen
blender -b --factory-startup -P eisen_glb.py -- eisenbuendel_a <arbeit> <arbeit> Eisenbuendel     # ebenso eisenbuendel_b
```

`eisen_glb.py` ist die Exporthilfe des Bündels: eine UV-Lage, Metall und Rauheit aus einem Bild (`kiste_glb.py` erwartet die zweite UV-Lage des Zeichenfelds).

## Maße

78 × 42 × 62 cm, Ursprung in der Mitte, vorn ist +Z. Ober- und Unterseite tragen eben, die Lagen stehen ohne Luft aufeinander. Dreiecke: Reisekiste 1.154, Nagelkiste 900.

Eisenbündel: 78 × 30 cm, 1.178 Dreiecke, vorn (Knoten) ist +Z. Ursprung an der **Unterkante** der Hölzer, die nächste Lage liegt bei 17 cm auf, Schnur und Kupfer stehen 9 mm darüber hinaus. Zwei Stück je Lage, ±15,1 cm aus der Mitte, das hintere gewendet; Lagen höchstens ±1,5 Grad und ±8 mm verdreht, sonst drücken die Hölzer in die Bindung.

Zeichenfelder auf allen vier senkrechten Seiten, je zweite UV-Lage 0 bis 1 im Feld, sonst 0/0: vorn und hinten 24 × 13 cm (`FELD`), Mitte 13,9 cm über der Unterkante; an den Schmalseiten (`SF`) Reisekiste 16,6 × 9 cm auf gleicher Höhe, Nagelkiste 18,2 × 9,9 cm, Mitte 8,3 cm über der Unterkante, weil darüber die Seilschlaufe hängt. Hinten und seitlich ist das Feld in die ebene Brettfläche eingesetzt (`einsatz`), Raster und Kanten des Bretts ändern sich dadurch nicht. Der Rand der Zeichenbilder muss ganz durchsichtig bleiben.

## Einlesen in Godot

Modelle mit `meshes/generate_lods=false` und `gltf/embedded_image_handling=2`, Zeichenbilder mit Mipmaps, ohne `fix_alpha_border` (die Farbe unter dem durchsichtigen Rand ist absichtlich Sengbraun), `_normal` als Normalkarte.
