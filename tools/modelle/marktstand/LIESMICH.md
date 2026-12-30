# Marktstand

Baut leichte Marktstände nach `game/assets/modelle/requisiten/marktstand/`. Bisher: `schmied.glb` (Rot und Weiß, schräges Dach, 4,6 × 2,4 m), `holz.glb` (Grün und Weiß, Giebel, 4,8 × 2,4 m), `stein.glb` (Blau und Weiß, schräges Dach, 3,8 × 2,6 m, ohne Tisch und Tritt), `arznei.glb` (Gelb und Weiß, Bogen, 3,0 × 1,9 m), `speis.glb` (Gelb und Rot, Bogen, 4,8 × 2,4 m), `kirche.glb` (Dunkelblau und Gelb, Giebel, 3,2 × 2,0 m), `duft.glb` (Violett und Altrosa, Bogen, 2,8 × 1,9 m) und `rohstoff.glb` (Braun und Natur, Giebel, 5,2 × 2,4 m).

| Datei | Aufgabe |
|---|---|
| `bauteile.py` | Formen in cm (Sculta): `pfosten`, `querholz`, `bindung`, `tisch`, `bock`, `tritt`, `hocker` (niedriger Bock), `balken`, `plane`, `schlaufe`, `Dach`; je Stand eine Funktion, dazu Standplätze und Ablageplätze |
| `bau.py` | Farbbild aus dem Materialblatt, UV, Streifenfarben und Verschattung als Eckfarbe, benannte Punkte, Export |

```bash
python3 -B bauteile.py <sculta> <ablage> [stand …]      # letzte Zeile: FORMORDNER <ablage>/lauf_…
blender.sh -b --factory-startup --python-exit-code 1 -P bau.py -- <ablage>/lauf_… <materialblatt.png> <repo>/game/assets/modelle <zielordner> [stand …]
```

Jeder Formenbau legt einen neuen Ordner an und lässt ältere stehen. `bau.py` nimmt nur einen Ordner mit der Liste `FERTIG` an; sie entsteht, wenn jedes Teil einzeln als dicht gemeldet ist, und wird vor dem Bauen gegen alle erwarteten Teile und Dateien geprüft. Die Ausgabe landet in einem neuen Ordner `<zielordner>/ausgabe_…`, der erst als `AUSGABEORDNER` genannt wird, wenn jeder Export gelungen ist; von dort ins Spiel kopieren.

Hilfsfunktionen für Formen kommen aus `../schmiedewaren/form.py`. Sculta und das Materialblatt liegen nicht im Repository; Prompts: `docs/assets/prompts/marktstand.md`.

## Neuer Stand

1. In `bauteile.py` eine Funktion wie `schmied()` oder `holz()` schreiben und in `STAENDE` eintragen.
2. Dachform: `Dach('schraeg' | 'giebel' | 'bogen', breite, tiefe, streifen, vorn, hinten)`. Bei Giebel und Bogen ist `vorn` die Höhe der Traufe und `hinten` die Höhe des Firsts darüber. Der Giebel hat First, Sparren und Seilringe (`holz()`). Beim Bogen tragen gebogene Ruten (`Dach.bogen`) das Tuch, die Stangen sind 6 cm dick und das Traufholz bleibt vorn und hinten unter dem Tuchrand sichtbar (`arznei()`). Fern rücken Ruten und Pfosten näher heran (`Dach.FERN`), weil die eckigen Querschnitte sich sonst nicht berühren.
3. Farbpaar in `FARBEN` eintragen. Die Farben des Farbplans stehen in `bau.py` (`FARBE`).
4. Standplätze, Ablageplätze und Gehängtes je Stand anlegen (Muster `PUNKTE_HOLZ`, `AUSLAGE_HOLZ`, `HAENGT_HOLZ`) und als `punkte`, `auslage` und `gehaengt` zurückgeben.

Alle Stände nutzen dasselbe Farbbild und denselben Stoff `Marktstand`; die Streifenfarbe steckt in der Eckfarbe. Das Bild liegt einmal in `game/assets/texturen/marktstand/marktstand_farbe.png`, die `.glb` verweisen darauf (`auslagern()` in `bau.py`). So lädt Godot es nur einmal. `bau.py` legt neben die Stände auch `marktstand_farbe.png` in die Ausgabe; ändert es sich, müssen Bild und alle Stände zusammen neu gebaut und übernommen werden. Damit das wirkt, muss in der `.glb.import` jedes Standes `gltf/embedded_image_handling=1` stehen; mit 2 (üblich bei eingebetteten Bildern) packt Godot das Bild trotz Verweis in jede Szene. Das Bild selbst: Grafikkarten-Kompression in hoher Güte mit Mipmaps. Die `.glb` nicht in einen anderen Ordner verschieben, der Verweis ist relativ.

Lager: `vorrat(platz, knoten, leer, ort, dreh, datei=…, maß=…)` in `bauteile.py` legt einen Punkt `Lager_*` an (Zustand mit Ware und ausverkauft). Die Behälter kommen aus `../lagerwaren/`.
