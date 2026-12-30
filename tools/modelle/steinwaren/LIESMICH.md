# Steinwaren

Baut sieben Waren des Steinmetzes nach `game/assets/modelle/requisiten/steinwaren/`: Schleifziegel, Grabstein, Mühlstein, Säule, Taufbecken, Steinfigur (sitzender Löwe), Grabmal.

| Datei | Aufgabe |
|---|---|
| `steinform.py` | Formen in cm (Sculta); eigene Zuordnungen der Farbe für Quader, achteckige Körper, Bogenreihen und den Mühlstein |
| `steinstreifen.py` | welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, dazu Rauheit und Metall |
| `loewe_form.py` | feine Form des Löwen (Sculta): Kopf, Leib, Ohren, Platte und Mähne aus einzelnen Locken, etwa 300.000 Dreiecke |
| `loewe_bau.py` | macht daraus das Spielmodell (Blender): verdeckte Flächen weg, ausdünnen, Farbbild und Reliefbild backen, Fernstufe, Export |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B steinform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=stein <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Der Löwe läuft getrennt:

```bash
python3 -B loewe_form.py <sculta> <ablage>
blender.sh -b --factory-startup --python-exit-code 1 -P loewe_bau.py -- <ablage>/lauf_… <vorlagenordner> <zielordner>
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/steinwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender; der Schleifziegel liegt längs X. Beim Löwen stecken Meißelspuren und feine Linien der Locken im Reliefbild; nah und fern teilen sich ein Farbbild, das Fernbild sitzt als Streifen darüber. Gebacken wird auf der CPU, weil volle Grafikkarten schwarze Bilder liefern; das dauert einige Minuten. Kein Stück trägt eine Schrift.
