# Schmied Stufe 1 · Vergleich vom 21.12.2026

Die beiden GLBs sind Entwürfe. Der Katalog und die normalen Ladewege bleiben unverändert. `schmied_s1.glb` enthält beide Räume und das Äußere. `schmied_s1_aussen_lod1.glb` zeigt nur das Äußere. Beide haben den gleichen Ursprung. Jeweils eines der Modelle anzeigen.

## Nachbau

Die folgenden Argumente gelten im vorbereiteten Worktree. Die Aufrufe auf dem Grafik-PC mit dem verdeckten Idle-Starter [lauf_1.py](../../../../../Austausch/n4/schmied_s1/lauf_1.py) ausführen. Jeder Lauf braucht einen neuen Namen und noch nicht angelegte Ziele unter `Austausch/n4/schmied_s1`. Das Startskript erhält zuerst den Laufnamen, dann das Programm und seine Argumente. Der aufrufende Prozess muss die Rechenkerne auf 0–11 und alle temporären und Benutzerdaten auf D begrenzen.

1. Portables Blender-Python mit `-B tools/modelle/schmied_s1/schmied.py <Rohordner>`. `halle_4.py` beschreibt Wände, Öffnungen und Treppe. `bauteile.py` schreibt den Maßplan als Sculta-Pipe. `schmied.py` ergänzt Esse, Dach, Remise und Hof und ruft das externe Sculta in Gruppen von 100 Körpern auf.
2. Portables Blender 5.2.5 mit `-b --factory-startup -t 6 --python-exit-code 1 -P <absoluter Pfad zu blender.py> -- <Rohordner> <Ausgabeordner>`. `netz_2.py` übernimmt die Sculta-Netze einschließlich Instanzskalierung. Die Materialien, UVs und GLBs entstehen in Blender. Nur `boden.glb` dient der Präsentation. Keine Blender-Datei nötig.
3. Blender-Python mit `-B tools/modelle/schmied_s1/pruefen.py <Ausgabeordner>` prüft die GLBs einschließlich der Bestandsdateien.
4. `sicht.py` rendert die Prüfstände dieses Laufs mit Blender im Hintergrund und sechs Threads auf der CPU. Argumente nach `--` sind ein neuer Bildordner direkt im Themenordner und `alt` oder `neu`. Die Vergleichsquelle ist fest `export_3` neben dem Bildordner. Für neue Stände in einer neuen Skriptfassung den Quellordner anpassen.

[Texturprotokoll](../../../../../Austausch/n4/schmied_s1/TEXTUREN.md) · [Befund](../../../../../Austausch/n4/schmied_s1/BEFUND.md) · [Bericht](../../../../../Austausch/n4/schmied_s1/BERICHT.md)
