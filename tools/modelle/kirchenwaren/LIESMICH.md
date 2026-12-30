# Kirchenbedarf: Waren

Baut sieben Waren des Kirchenbedarfs nach `game/assets/modelle/requisiten/kirchenwaren/`: Papier, Kerze, Lehrschrift, Hetzschrift, Psalter, Stundenbuch, Reliquiar.

| Datei | Aufgabe |
|---|---|
| `kirchenform.py` | Formen in cm (Sculta); eigene Zuordnungen für Bücher, Rollen, Papier und das Häuschen |
| `kirchenstreifen.py` | Welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, Rauheit und Metall; `Q` schneidet Teilfelder aus schräg gemalten Rechtecken |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B kirchenform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=kirchen <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/kirchenwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender. Relief am Reliquiar (Laub, Bögen, Säulen, Steine) sitzt an den Stellen, an denen es gemalt ist: `zurueck` rechnet Bildpunkte in Zentimeter um. Kein Kreuz, keine Figuren (KB-2). `kerze.glb` enthält `Kerze`, `Kerzenbuendel` und `Dornbrett`; die Kerzen stecken 0,05 cm tief in den Tellern. `Lehrschrift_Unten` ist die Rolle ohne Schleife für die untere Lage. Der Psalter hat Nägel, auf denen das nächste Buch liegt.
