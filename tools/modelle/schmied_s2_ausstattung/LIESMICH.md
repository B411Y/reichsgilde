# Feine Einrichtung der Schmiede Stufe 2

Baut `game/assets/modelle/innen/schmied_s2_ausstattung.glb` (nur Innenraum, `Stadtansicht.SchmiedAusstattung.cs`). Das Hausmodell `schmied_s2.glb` bleibt unverändert.

## Aufruf

`<arbeit>` ist ein Arbeitsordner außerhalb des Repositorys (je Lauf ein neuer); die Skripte schreiben nur dorthin.

```bash
python -I -B form.py <sculta> <arbeit>                                                    # Formen (Sculta 0.4.7), teile.json
python -I -B bild.py <Repo>/game/assets/modelle <arbeit>                                  # Sammelbild Farbe und Normalen
blender -b --factory-startup -t 4 --python-exit-code 1 -P bau.py -- <arbeit> <Repo>/game/assets/modelle <arbeit>/schmied_s2_ausstattung.glb
```

Die Datei danach nach `game/assets/modelle/innen/` kopieren; Import mit `generate_lods=false` und `gltf/embedded_image_handling=2`.

## Inhalt

| Knoten | Was | im Spiel |
|---|---|---|
| `Ausstattung_Halle` | Kohlenverschlag mit Schaufel, Kohlenmulde, Härtetrog, Essenwerkzeug, Stabeisen und Luppen, Hämmer und Alteisen, Nagelkasten, Laterne, Gestell und Zug des Blasebalgs | unter `Raum_Werk` |
| `Ausstattung_Fluegel` | Klingen und Hammerköpfe, Karrenrad, Laterne | unter `Raum_Werk` |
| `Blasebalg_Klein`, `Blasebalg_Gross` | Faltenbalg mit Holzgestell und Zug | ersetzt `Grundausstattung` bzw. `Einrichtung_Blasebalg` |
| `Ausstattung_Griff`, `Ausstattung_Riemen` | Zuggriff und Lederriemen unter dem Schwengel, für beide Bälge; der Riemen hat seinen Ursprung im Aufhängepunkt, der Griff steht im Maß des Raums | unter `Raum_Werk`; solange jemand zieht, dreht das Spiel beide als einen geraden Zug zur Hand (`Schmiedmodell.BalgGriffHand`, `BalgZug`), sonst hängen sie senkrecht |
| `Schuerzen` | drei Lederschürzen an Zapfen | ersetzt `Einrichtung_Schuerzen` |
| `Licht_9`, `Licht_10` | Laternen (`art=Lampe`), je vier Scheiben aus `Glut` | Horn und Flamme setzt das Spiel |

Die Lage aller Teile steht in Spielkoordinaten in `form.py` und `bau.py` (X Ost, Y hoch, Z zur Straße, Boden 0,314). Laternenscheiben müssen paarweise weniger als 16 cm auseinander stehen, sonst erkennt das Spiel sie nicht (Test `SchmiedAusstattungTests`).
