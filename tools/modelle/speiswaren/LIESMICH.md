# Speis und Trank: Waren

Baut sieben Waren des Wirts nach `game/assets/modelle/requisiten/speiswaren/`: Festbier, Dünnbier, Starkbier, Weingeist, Kräuterlikör, Körnermahlzeit, Schädelbrand.

| Datei | Aufgabe |
|---|---|
| `speisform.py` | Formen in cm (Sculta); eigene Zuordnungen für Fass, Daubenkrug, Blätter und Schädel |
| `speisstreifen.py` | Umrisse in Bildpunkten, dazu welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, Rauheit und Metall |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B speisform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=speis <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/speiswaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender. Hilfen für Drehkörper kommen aus `../arzneiwaren/`. Glas ist deckend gemalt und glatt, ohne durchsichtige Schichten. Der Hahn des Fasses zeigt nach vorn (−Y).

`VERDECKT` nennt die Waren, bei denen `bau.py` Flächen weglässt, die ganz im Inneren eines anderen Teils liegen (Brei, Eisenband). Das Bild bleibt dabei gleich, nachgemessen am 27.12.2026.
