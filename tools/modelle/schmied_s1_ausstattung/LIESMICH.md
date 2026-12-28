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
| `Blasebalg_{Gestell,Hebel,Zug,Koerper,Griff,Riemen}` | unter `Raum_Werk`; `Hebel`, `Zug`, `Koerper` und `Riemen` haben ihren Ursprung im Drehpunkt, bewegen sich aber noch nicht |
| `<Teil>_40`, `<Teil>_15` | Fernstufen (Dreiecke in Prozent) als Kinder ihres Teils, mit demselben Stoff und denselben Bildern; Glut, Rauchfang und Wasser haben keine |

Alle Netze stehen im Maß des Raums (X Ost, Y hoch, Z zur Straße, Boden 0,314).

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
