# Schmiedewaren

Baut acht Waren nach `game/assets/modelle/requisiten/schmiedewaren/`: Prunkschwert, Hammer, Zange, Löffelbohrer, Silberringe im Kästchen, Silberkette, Goldkette, Dolch mit Scheide.

| Datei | Aufgabe |
|---|---|
| `form.py` | Formen in cm, Maße oben je Ware; ruft Sculta auf und prüft, ob jedes Teil dicht ist |
| `streifen.py` | welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, dazu Rauheit und Metall |
| `bau.py` | Farbbild, UV, Verschattung (Eckfarbe), Export |
| `griffprobe.py` | legt eine Ware in die Hand eines Spielkörpers und schließt die Finger |

```bash
python3 -B form.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P bau.py -- <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Mit `--satz=holz` baut `bau.py` die Holzwaren (`../holzwaren/`), mit `--satz=stein` die Steinwaren (`../steinwaren/`), mit `--satz=arznei` die Waren für Arzneien (`../arzneiwaren/`), mit `--satz=speis` die Waren für Speis und Trank (`../speiswaren/`), mit `--satz=kirchen` die Waren für Kirchenbedarf (`../kirchenwaren/`), mit `--satz=duft` die Waren für Duftwaren (`../duftwaren/`), mit `--satz=rohstoff` die Waren für Rohstoffe (`../rohstoffwaren/`), ohne den Schalter die Schmiedewaren.

Jeder Lauf von `form.py` legt einen neuen Ordner an und lässt ältere stehen. Die Liste `FERTIG` entsteht darin nur, wenn Sculta jedes einzelne Teil als dicht meldet; fehlt sie, ein Teil oder eine Datei, bricht `bau.py` ab. `bau.py` schreibt in einen neuen Ordner `<zielordner>/ausgabe_…` und nennt ihn erst als `AUSGABEORDNER`, wenn jeder Export gelungen ist; von dort ins Spiel kopieren.

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/schmiedewaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Griffware hat den Ursprung in der Griffmitte. Beim Löffelbohrer liegt er am Schaft, die Griffstellen für eine Hand bei X ±6,8 cm (Durchmesser 3,2 cm). `Dolch` und `Dolchscheide` teilen den Ursprung, zusammen gezeigt steckt der Dolch. Ketten gibt es als `_Liegend` (Unterkante auf 0) und `_Haengend` (Ursprung oben). `Ringkaestchen_Deckel` dreht um seine Bandachse, gespeichert 96° offen, 0° ist zu.

Einbau: genau eine Form und eine Stufe wählen, Kleinschmuck in der Stadt früh ausblenden, `VertexColorUseAsAlbedo` einschalten.
