# Duftwaren: Waren

Baut sieben Waren des Duftstands nach `game/assets/modelle/requisiten/duftwaren/`: Politur, Fechterduft, Blume der Zwietracht, Moschusduft, Heiligenduft, Giftdolch, Schattendolch.

| Datei | Aufgabe |
|---|---|
| `duftform.py` | Formen in cm (Sculta); eigene Zuordnungen für Rippenglas, Spangen, Blüte und Scheiden |
| `duftstreifen.py` | Umrisse in Bildpunkten, dazu welcher Ausschnitt des Vorlagebilds auf welches Teil kommt, Rauheit und Metall |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`, Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py` und `../holzwaren/holzform.py`.

```bash
python3 -B duftform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=duft <ablage>/lauf_… <vorlagenordner> <zielordner> [ware …]
```

Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/duftwaren.md`.

Knoten: `<Name>` nah, `<Name>_Fern` fern. Ursprung unten in der Mitte, Vorderseite −Y in Blender. Glas ist deckend gemalt und glatt, ohne durchsichtige Schichten. Die Dolche liegen längs X und bleiben in der Scheide. Der Streifen der Parierstange heißt `querstange`, weil `../schmiedewaren/bau.py` den Namen `parier` für die Schmiedewaren umbenennt.

Der Vorlagenordner braucht für die Politur zusätzlich `ware_heilsalbe.png` aus den Arzneien (Holz des Deckels). `politur.glb` enthält auch den Lappen.
