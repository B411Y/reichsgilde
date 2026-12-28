# Verkaufswagen: Arzneien und Duftwaren

Ein gemeinsames Modell (`game/assets/modelle/requisiten/verkaufswagen/wagen.glb`), zwei Fassungen. Die Stände `requisiten/marktstand/arzneiwagen.glb` und `duftwagen.glb` enthalten nur Punkte und zeigen auf dieselben Netze.

| Datei | Aufgabe |
|---|---|
| `wagenform.py` | Formen in cm (Sculta), alle Maße oben in der Datei, Zuordnung der Farbe |
| `wagenstreifen.py` | welcher Ausschnitt welches Vorlagebilds auf welches Teil kommt |
| `punkte.py` | Punkte für Teile, Waren, Kiste und Figuren |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`. Räder und Seil nutzen Form und Farbe aus `../lagerwaren/`, die Plätze der Waren kommen aus `../marktstand/bauteile.py`.

```bash
python3 -B wagenform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=wagen <ablage>/lauf_… <vorlagenordner> <zielordner>
blender.sh -b --factory-startup --python-exit-code 1 -P punkte.py -- <game/assets/modelle> <game/assets/modelle/requisiten/marktstand>
```

Der Vorlagenordner braucht `wagen_arznei.png`, `wagen_duft.png`, `karren.png` und `sack.png`. Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/verkaufswagen.md`.

Knoten, jeweils mit `_Fern`: `Wagen` (immer), `Dach_Arznei` oder `Dach_Duft` (immer), `Offen` (Laden, obere Klappe, Stützen, Leine, Leiter) oder `Zu` (beide Klappen und Riegel), `Buendel_Arznei` oder `Buendel_Duft` (nur offen), `Tritt` (im Wagen, nur wenn ein Zwerg oder Halbling verkauft). `Deichsel` (immer), `Kundentritt` (nur offen), `Unterlage` (nur am Hang, unter jedem Rad einmal). Alle Knoten haben denselben Ursprung am Boden unter der Mitte, nur `Tritt`, `Deichsel`, `Kundentritt` und `Unterlage` stehen auf eigenen Punkten. Vorderseite −Y in Blender, die Tür liegt bei −X.
