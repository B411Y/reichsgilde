# Holzwaren

Baut sechs Waren des Tischlers nach `game/assets/modelle/requisiten/holzwaren/`: Schrank, Truhe, Prunktruhe, Schemel, Gehstock, Armbrust.

| Datei | Aufgabe |
|---|---|
| `holzform.py` | Formen in cm (Sculta); eigene Zuordnungen der Farbe für Bretter, Bleche und Bänder |
| `holzstreifen.py` | welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, dazu Rauheit und Metall |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py`.

```bash
python3 -B holzform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=holz <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/holzwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Möbel: Ursprung unten in der Mitte, Vorderseite −Y in Blender. Gehstock: Griffmitte, Schaft nach −Z. Armbrust: Griffmitte an der Säule, Bügel oben, Sehne −Y, Abzug +Y (unter der Säule).
