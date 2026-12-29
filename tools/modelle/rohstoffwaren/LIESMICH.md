# Rohstoffe: Waren

Baut dreizehn Waren des Rohstoffhändlers nach `game/assets/modelle/requisiten/rohstoffwaren/`: Holz, Bruchstein, Granit, Gerste, Roggen, Eisen, Stoff, Wachs, Kräuter, Lavendel, Jasmin, Silber, Gold.

| Datei | Aufgabe |
|---|---|
| `rohstoffform.py` | Formen in cm (Sculta); eigene Zuordnungen für Scheit, Steine, Garben, Barren und Tuchlagen |
| `rohstoffstreifen.py` | Welcher Ausschnitt welches Vorlagebilds auf welches Teil kommt, Rauheit und Metall; mehrere kleine Waren teilen sich ein Farbbild |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B rohstoffform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=rohstoff <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/rohstoffwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender. Dreizehn Rohstoffe in acht Dateien, die Kröte fehlt (Entscheidung RS-1). Die Lage der 18 Scheite steht in `STAPEL` (`../marktstand/bauteile.py`) und ist aus den Querschnitten gerechnet: Wer `scheit()` ändert, muss sie neu rechnen.
