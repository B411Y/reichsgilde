# Holzkisten der Warenstapel

Baut `game/assets/modelle/innen/reisekiste_{a,b,fern}.glb`, `nagelkiste_{a,b,fern}.glb` und `brand_<ware>.png` / `brand_<ware>_normal.png`. Im Spiel: `Warenbehaelter.cs` (Zuordnung), `Stadtansicht.Warenkisten.cs` (Netze und Stoffe).

## Aufruf

`<vorlagen>` enthält die Vorlagebilder `kiste_a.png` und `kiste_c.png` (nicht im Repository, siehe `docs/assets/prompts/warenkisten.md`), `<arbeit>` ist ein Arbeitsordner außerhalb des Repositorys. Python braucht NumPy, OpenCV und Pillow. In den Skripten heißt die Reisekiste `kiste_c`, die Nagelkiste `kiste_a`.

```bash
(cd <arbeit> && mkdir zeichen aus c cb a ab && python umrisse.py)         # Umrisse der Zeichen nach zeichen/ (Skript mit vollem Pfad aufrufen)
python kiste_brand.py <arbeit>/zeichen <arbeit>/aus silber beschlag dolch silberring   # Reihenfolge = Zufallskeim, neue Waren hinten anhängen
python kiste_c.py <vorlagen>/kiste_c.png <arbeit>/c                       # Farbfassung a samt Fernstufen
python kiste_c.py <vorlagen>/kiste_c.png <arbeit>/cb b                    # Farbfassung b, gleiches Netz
blender -b --factory-startup -P kiste_glb.py -- kiste_c <arbeit>/c <arbeit>/reisekiste_a.glb Kiste_C
blender -b --factory-startup -P kiste_glb.py -- kiste_c <arbeit>/cb <arbeit>/reisekiste_b.glb Kiste_C
blender -b --factory-startup -P kiste_glb.py -- kiste_c <arbeit>/c <arbeit>/reisekiste_fern.glb Kiste_C fern
```

Nagelkiste ebenso mit `kiste_a.py`, `kiste_a`, `Kiste_A` (sie holt das Seil aus `kiste_c.png`).

## Maße

78 × 42 × 62 cm, Ursprung in der Mitte, vorn ist +Z. Ober- und Unterseite tragen eben, die Lagen stehen ohne Luft aufeinander. Dreiecke: Reisekiste 1.130, fern 230 und 98; Nagelkiste 876, fern 84 und 60. Die Fernstufen tragen keine Bilder.

Zeichenfeld: 24 × 13 cm im Vorderbrett, Mitte 13,9 cm über der Unterkante, zweite UV-Lage 0 bis 1 im Feld, sonst 0/0. Der Rand der Zeichenbilder muss ganz durchsichtig bleiben.

## Einlesen in Godot

Modelle mit `meshes/generate_lods=false` und `gltf/embedded_image_handling=2`, Zeichenbilder mit Mipmaps, ohne `fix_alpha_border` (die Farbe unter dem durchsichtigen Rand ist absichtlich Sengbraun), `_normal` als Normalkarte.
