# Wohnhaushüllen und Restkulissen

## Geschosse

Höchstens EG, ein OG und ein Dachgeschoss. Bei Stufe 4 und 5 beginnt die separate Bibliotheksansicht auf Traufhöhe. Für die verkürzten Sätze am 16.12.2026 in Blender 5.2.5 LTS auf CPU die Überabtastung `wohnhaus_mensch_s1_g1.UEBERABTASTUNG` vor dem Aufruf auf 2 gesetzt, mit 96 Samples und unveränderter Atlasgröße. Die Gruppen `wohnhaus_<volk>_s45` mit `trimsheet_ebenen.py --array=haeuser --nur-ao` und die Zeilen mit `zeile_ao_ebenen.py` packen. Beim Zwerg S5 ist das Deckband des Torbaus nur 1,14 Atlaspixel breit. Die äußere Reihe am linken Rand (x = −4,46 bis −4,40 m, Höhe 6 m) erhielt nach der Strahlprüfung in `uv2_pruefung.py` den Wert 0,35 (65 Texel, PNG-Koordinaten x 1729 bis 1793, y 1328, nur für diese Abwicklung). Im Test `WohnhausHoeheTests` zählt die größte zusammenhängende Deckung je Haus.

## Reihenfolge der Erzeugung

1. Die Volksskripte erzeugen Hülle, Stube und weitere Räume wie bisher. Die besonderen Maße der hohen Stufen stehen in [LIESMICH_s45.md](LIESMICH_s45.md). Die AO der Hüllen fertig backen und in die vorgesehenen Atlasbereiche packen.
2. Die fertigen Rohhüllen als `wohnhaus_<volk>_s<stufe>_g<form>.glb` in einem Quellordner bereitstellen. Für den Stand vom 16.12.2026 sind das die Außenmodelle aus `124235b2`. Eine Teilmenge für ein neu gebautes Einzelhaus genügt ebenfalls. Bereits ergänzte Hüllen erkennt das Skript an der Schwelle und bricht ab.
3. Aus dem Projektordner mit Blender 5.2.2 LTS in ein neues Ziel schreiben.

```sh
blender -b --factory-startup -t 4 --python-exit-code 1 --python tools/modelle/neubau/wohnhaus_sockel.py -- QUELLE ZIEL
```

Die Ausgabe nennt den Hausnamen und die zusätzlichen Dreiecke für Sockel und Dach. Das Skript ergänzt bestehende Materialflächen. Es erwartet separate, dicht gepackte GLB-Pufferansichten, Indizes, zwei UV-Sätze und vier Farbkanäle. Die Lage der Außenwände stammt aus den senkrechten Flächen auf 20 cm Höhe. Bei S5 grenzen die Maße des Haupthauses den Arbeitsbereich zum Hof hin ein. Nach jeder Grundrissänderung Türen, Stufen und Sockel am tatsächlichen Modell nachprüfen.

Die Füllhäuser liefern das Türpaar, die Vereinfachung der Feldsteine und die einzelnen Traufpfannen. Die Ziegelreihen auf den Hauptdächern von Mensch S2 und Zwerg S3–5 haben bereits ein Höhenprofil. Die Unterkante bekommt dort einzelne Pfannen. Weder der Name des Materials noch der Dateiname des Trim-Sheets bestimmen für sich allein die Deckung.

## Giebel für drei Meter

```sh
blender -b --factory-startup -t 4 --python-exit-code 1 --python-use-system-env --python tools/modelle/neubau/fuellhaeuser.py -- ZIEL g3_ziegel
```

Pillow muss für Blenders Python erreichbar sein. Der Einzelbau übernimmt den bisherigen Atlas aus dem Projekt und belegt nur die 512er-Felder 54 und 55 mit Schutzrand. Bei `--satz` baut das Skript zuerst die bisherigen zehn Modelle in ihrer alten Reihenfolge, dann das Schmalhaus. Andere Einzelaufrufe erzeugen Vorschauatlanten. Im Spiel bleibt der Platz eine überbaubare Restkulisse. Die Nahstufe passt die Hülle samt Pfannen in die Breite ein. Das Türblatt misst im GLB dadurch etwa 94,65 cm, in den beiden anderen Stufen 96 cm. Die Mitte bleibt bei 1,50 m.

## Gegenprobe

Die geprüften Außenmodelle unter `game/assets/modelle/gebaeude/neubau/` und die drei Schmalhausdateien mit Atlas unter `game/assets/modelle/gebaeude/fuellhaus/` verwenden. Die jeweiligen Importdateien mitführen. Keine Änderungen an den Innenräumen oder den AO-Gruppen der Wohnhäuser.

```sh
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- '--klasse=HauslageTests,WohnhausModulTests,Zeilen*,Fuellhaus*,Fuellhaeuser*,Neubau*,Steinebenen*,Trauf*'
python3 tools/assets/protokoll_pruefen.py
```

Nach dem Import die Türen zum Vorplatz, den Übergang in die Wohnstube, die Dachfuge bei Nachbarn und die Brandwände in der Stadt ansehen. Der Blender-Import allein zeigt das im Spiel zugeschaltete Fachwerk auf den Brandwänden der Zeilen nicht.
