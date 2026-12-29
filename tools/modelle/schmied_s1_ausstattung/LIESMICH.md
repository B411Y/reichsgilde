# Einrichtung der Schmiede Stufe 1

Baut `game/assets/modelle/innen/schmied_s1_ausstattung.glb` und ihre Bilder `schmied_s1_<teil>_{farbe,normal,orm,leuchten}` (nur Innenraum, `Stadtansicht.SchmiedAusstattungEins.cs`). Das Hausmodell `schmied_s1_flach.glb` bleibt unverändert.

## Aufruf

```bash
python bau.py <teile.json> <neuer Ordner>    # Python 3 mit NumPy und Pillow
```

`teile.json` nennt je Teil die fertigen Einzelmodelle: `{"esse": {"nah": "…/esse.glb", "fern": "…/esse_fern.glb"}, …}` für `esse`, `glut`, `rauchfang`, `amboss`, `werkbank`, `stabeisen`, `kohle`, `trog`, `wasser`, `zangen` und `blasebalg`. Sie liegen im Arbeitsordner der Außenstelle, nicht im Repository. Ergebnis danach nach `game/assets/modelle/innen/` kopieren. Import: Bilder als VRAM-Textur in hoher Qualität mit Mipmaps, das Modell mit `generate_lods=false`, `gltf/embedded_image_handling=1` und `gltf/texture_map_mode=1` (mit 2 und 0 meldet der Import je Bild einen Fehler).

## Inhalt

| Knoten | im Spiel |
|---|---|
| `Esse`, `Rauchfang`, `Glutbett` | ihr Netz kommt in den gleichnamigen Knoten des Raums |
| `Ausstattung_{Amboss,Werkbank,Stabeisen,Kohle,Trog,Trog_Wasser,Zangen}` | unter `Raum_Werk` |
| `Blasebalg_{Gestell,Koerper,Oberbrett,Falten,Hebel,Zug,Griff,Riemen}` | unter `Raum_Werk`, stehen noch still; siehe unten |
| `<Teil>_40`, `<Teil>_15` | Fernstufen (mittel und grob; die Zahlen sind nur Namen, beim Amboss sind es 16 und 4 % der Dreiecke) als Kinder ihres Teils, mit demselben Stoff und denselben Bildern; Glut, Rauchfang und Wasser haben keine |

Alle Netze stehen im Maß des Raums (X Ost, Y hoch, Z zur Straße, Boden 0,314).

## Haube

Die Innenseiten des Rauchfangs begannen 9 bis 18 cm hinter der Ziegelwand der Esse. Seit die Esse Schatten wirft, lag dort ein schwarzer Streifen. `haube_buendig` schließt die Stufe mit drei Schrägen (56 Dreiecke, dieselbe Textur); das übrige Netz bleibt unverändert.

## Blasebalg

`balg.py` teilt den Körper, ohne einen Punkt der Ruhestellung zu verschieben. Die Ruhestellung ist der offene Balg.

| Knoten | Bewegung |
|---|---|
| `Koerper` | fest: Unterbrett auf der Auflage, Düse, Manschette, untere Naht |
| `Oberbrett` | mit oberer Naht und Nägeln; schließt mit −10° um seinen Ursprung, Achse (−sin 13°, 0, cos 13°) |
| `Falten` | zweite Form `geschlossen` (Blendshape, auch in den Fernstufen); Anteil gleich Winkel des Oberbretts geteilt durch −10° |
| `Hebel` | dreht um die Raumachse Z durch seinen Ursprung (den Bolzen); geschlossen −13,4° |
| `Zug` | Seile und Querbolzen; Ursprung an der Aufhängung am Hebel, das untere Ende folgt dem Oberbrett |
| `Riemen`, `Griff` | hängen am linken Ende des Hebels; geschlossen 54 mm höher |

Über den ganzen Hub gerechnet: Leder bleibt an jeder Stelle gleich lang, geht durch kein Brett, nicht durch sich selbst, Gestell, Seile oder Esse; seine Oberkante rutscht unter dem Brett höchstens 2,6 mm. In den Fernstufen richtet `bau.py` verdrehte Ecknormalen; die gröbste bekommt die Bolzen der mittleren und ein ebenes Oberbrett (die Mitte war eingesunken).

## Bildgrößen

Maßstab war der jeweils nächste Blickpunkt: Bildpunkte je Meter am Teil bei 1440 (2160) Zeilen gegen Bildpunkte je Meter der Farbkarte. Farbe als JPEG 95 (42 bis 47 dB gegen das Original), Normalen als PNG.

| Teil | nötig | Quelle | jetzt |
|---|---|---|---|
| Esse | 618 (927) | 349 | 349 |
| Glut | 385 (577) | 1567 | 784 |
| Rauchfang | 741 (1112) | 224 | 224 |
| Amboss | 614 (920) | 715 | 715 |
| Werkbank | 385 (578) | 851 | 638 |
| Stabeisen | 350 (525) | 712 | 534 |
| Kohle | 383 (574) | 597 | 448 |
| Trog | 529 (793) | 656 | 656 |
| Zangen | 605 (907) | 1276 | 957 |
| Blasebalg | 499 (748) | 851 | 851 |
