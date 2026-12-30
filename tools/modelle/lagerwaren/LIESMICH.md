# Lagerwaren: Behälter der Marktstände

Baut die gemeinsamen Behälter aller Stände in eine Datei mit einem Farbbild: `game/assets/modelle/requisiten/lagerwaren/lager.glb`.

| Datei | Aufgabe |
|---|---|
| `lagerform.py` | Formen in cm (Sculta) und Zuordnung der Farbe |
| `lagerstreifen.py` | welcher Ausschnitt welches Vorlagebilds auf welches Teil kommt, Rauheit und Metall |

Farbbild, Verschattung und Export macht `../schmiedewaren/bau.py`; Hilfsfunktionen kommen aus `../schmiedewaren/form.py` und `../speiswaren/speisform.py`.

```bash
python3 -B lagerform.py <sculta> <ablage>      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P ../schmiedewaren/bau.py -- --satz=lager <ablage>/lauf_… <vorlagenordner> <zielordner>
```

Der Vorlagenordner braucht `karren.png`, `kiste.png`, `sack.png`, `kessel.png` `schatullen.png` sowie `ware_festbier.png` und `ware_koernermahlzeit.png` der Speisewaren. Sculta und die Vorlagebilder liegen nicht im Repository. Prompts: `docs/assets/prompts/lagerwaren.md`.

Knoten, jeweils mit `_Fern`: `Kiste`, `Fass_Zu`, `Fass_Offen` (Stroh), `Fass_Liegend`, `Sack_Zu`, `Sack_Gerste`, `Sack_Roggen`, `Korb`, `Kassette`, `Kassette_Zu`, `Karren`, `Karrenstroh`, `Karrenbretter`, `Karrenplane` (gefaltete Plane und Seil), `Schatulle_Gold`, `Schatulle_Silber` (offen, dazu je `_Zu`), `Kessel`, `Kessel_Leer`. Ursprung unten in der Mitte, Vorderseite −Y in Blender; der Karren liegt längs X, die Holme zeigen nach +X. Die kleine Kiste ist `Kiste` mit Maßstab 0,71. Wo was steht, legt `../marktstand/bauteile.py` fest (`vorrat`, `LAGER_*`).

Dazu `Beschlag_Fern`, `Holzzapfen_Fern` und `Eisenbuendel_Fern`: nur Fernformen für Modelle aus `innen/`, gleicher Ursprung wie dort (`FERN` in `../marktstand/bauteile.py`).
