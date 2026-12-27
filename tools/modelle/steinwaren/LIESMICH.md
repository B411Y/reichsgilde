# Steinwaren

Baut sieben Waren des Steinmetzes nach `game/assets/modelle/requisiten/steinwaren/`: Schleifziegel, Grabstein, Mühlstein, Säule, Taufbecken, Steinfigur (sitzender Löwe), Grabmal.

| Datei | Aufgabe |
|---|---|
| `steinform.py` | Formen in cm (Sculta); eigene Zuordnungen der Farbe für Quader, achteckige Körper, Bogenreihen und den Mühlstein |
| `steinstreifen.py` | welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, dazu Rauheit und Metall |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B steinform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=stein <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/steinwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender; der Schleifziegel liegt längs X. Der Löwe entsteht aus einzelnen Massen, die Sculta zu einer Haut verschmilzt (`remesh`) und ausdünnt (`decimate`); die Locken sind eigene Teile. Kein Stück trägt eine Schrift.
