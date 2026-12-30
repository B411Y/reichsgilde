# Arzneien: Waren

Baut sieben Waren des Alchimisten nach `game/assets/modelle/requisiten/arzneiwaren/`: Farbe, Kräuterschnaps, Heilsalbe, Rosenwasser, Gegengift, Theriak, Zinnober.

| Datei | Aufgabe |
|---|---|
| `arzneiform.py` | Formen in cm (Sculta); Gefäße als Drehkörper mit dem Umriss aus dem Vorlagebild |
| `arzneistreifen.py` | Umrisse in Bildpunkten, dazu welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, Rauheit und Metall |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B arzneiform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=arznei <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/arzneiwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender. Glas ist deckend gemalt und glatt, ohne durchsichtige Schichten. Wo rechts im Bild Schnur, Zweig oder Anhänger vor dem Gefäß hängen, nimmt die Zuordnung `gefaess` nur die linke Bildhälfte und spiegelt sie. `Heilsalbe` ist die geschlossene Dose, `Heilsalbe_Offen` die offene mit angelehntem Deckel.

Der Vorlagenordner braucht für die Farbe zusätzlich `ware_politur.png` aus den Duftwaren (Leinen).
