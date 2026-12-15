# Strohdach aus Tripo auf dem Zeilenhaus (Pilot, Häuser-Plan 06.12.2026)

Kein neuer Tripo-Aufruf: Quelle ist die Rohdatei eines früheren Wurfs, unverändert gesichert.

## Quelle

- Tripo-Wurf `f_g6_stroh A` (Pilot v2 der Füllhäuser Mensch), Task-ID `01a245a7-920b-7860-a0be-0e858b9ad244` (Materialname `tripo_material_<Task-ID>` in der GLB), Tripo-Abo des Nutzers, kommerzielle Nutzung erlaubt (AGB 5.2.2; siehe Bereichsdatei modelle.md).
- Rohdatei `c_f_g6_stroh_A_roh.glb` (SHA-256 `7f3b24ff38f09df8dc4baa2657cb0a0af1b794c0de89353c5f70b06443bf6d9c`; Kopie im Archiv `strohdach_quellen_0612`, nicht im Repository) und die eingebettete Textur `c_f_g6_stroh_A_roh_textur.jpg` (2048 x 2048, unverändert herausgeschrieben).

## Nutzerentscheidung (06.12.2026, wörtlich)

„wir behalten unsere Häuser. Das Einzige, was wir davon ersetzen werden, sind die Dächer, weil zum Beispiel das Strohdach, das gefällt mir richtig gut von Tripo. … änderst auch nichts an der Polygonanzahl. Und die Textur werden wir dafür auch nehmen. Das betrifft jetzt aber auch nur das mit den Heudächern.“

## Verfahren „Hautübertrag“ (`tools/modelle/neubau/tripo_dach.py`)

1. Strohdreiecke je Dachseite auswählen (alle drei Ecken im Fell der Dachebene, Oberseite, unterhalb des Tripo-Firstbalkens, ohne graue Dreiecke des Windbretts und des Schornsteins nach der Texturfarbe).
2. Je Dachseite eine Ebene fitten; jede Ecke bekommt (s entlang der Traufe, q hangaufwärts, h Abstand zur Ebene).
3. Auf der Dachseite des Zielmoduls (`zeile_module.giebel_dach_seiten`) neu setzen: s und q auf den Dachrahmen des Moduls gestreckt (Faktoren kL, kR im Bericht), h mit dem geometrischen Mittel beider Maßstäbe, nach unten auf 5 cm über den Bohlen geklemmt. Gleiche Ecken, gleiche Dreiecke, gleiche UV, gleiche Textur; nichts zerschnitten außer der Auswahl.
4. Eigene Firstkappe (Wulstprofil, 128 Dreiecke) mit einem Ausschnitt derselben Tripo-Textur statt des Tripo-Firstbalkens. Weiche Verdeckung je Ecke in COLOR.
5. Fernstufe (Zoom über 60): Decimate-Modifikator 0,5 auf dem Fell.

Prüfung: `tools/modelle/neubau/tripo_dach_pruefung.py`.

## Weg v2 (Nutzer 06.12.2026, wörtlich)

„Kannst du nicht einfach von dem Tripo-Strohdach die Polygone einfach so gesehen abschneiden und dann 1:1 einfach auf unsere Häuser setzen? Weil bei unseren Häusern sehe ich ganz viele Polygonfragmente und auch offene Stellen. Also, das ist nicht sauber geworden.“

`tools/modelle/neubau/tripo_dach_v2.py`: das Dach der Rohdatei als ein Stück (alle Dreiecke oberhalb der beiden Dachebenen: Stroh beider Seiten, Firstbalken, Windbretter, Unterseite, Schornstein), nur verschoben und achsweise gestreckt (x 7,16, y 9,20, z 7,00), Ecken, Dreiecke, UV und Normalen unverändert; Inseln unter 4 Dreiecken fallen weg. Prüfung: `tripo_dach_v2_pruefung.py` (Strahltest, Inseln, kleine Kanten). Der Weg 1 (Hautübertrag, `tripo_dach.py`) bleibt als `strohdach_mensch_s1.glb` erhalten (`--strohdach=1`).

## Weg v3 (Nutzer 07.12.2026, wörtlich)

„Da sind immer noch Lücken, wo man sieht, dass das nicht zu ist am Dach. Ich glaube an der Traufe … Vor allem, da ist dann jetzt eine riesen Lücke, die Ihnen das Haus zeigt, was unrealistisch ist. Und realistisch wäre, wenn von diesem Dach das überhängen würde, wie bei dem anderen Haus als Beispiel. … Es dürfen keine sichtbaren Lücken sein zwischen dem Dach und dem Gebäude. Zudem jetzt hast du einfach das Dach draufgesetzt und man sieht von den Sims die Holzbalken nicht mehr vom Fachwerk aus.“

`tools/modelle/neubau/tripo_dach_v3.py`: wie v2 (ein Stück, nur verschoben und achsweise gestreckt), aber der Saum (Mittel der geraden Strohkante) liegt auf dem Rand des alten Dachs (Traufe 19 cm, Ortgang 35 cm über die Wand), das Dach sitzt mit der Unterseite am Wandkopf (der oberste Fachwerkbalken bleibt sichtbar), der Tripo-Schornstein fällt weg (unser Schornstein des Moduls bleibt) und die Lücke darunter ist mit kopierten Nachbardreiecken geflickt. Prüfung `tripo_dach_v3_pruefung.py` (Magenta-Test der Innenseiten, Überstand je Seite gegen das alte Dach, Wandkopf, Strahltests von oben und von unten).

## Weg v3b (Teamleiter 07.12.2026, nach Prüfer Runde 4)

`tripo_dach_v3.py --fassung=v3b`: wie v3, aber (1) am Ortgang und an der Traufe bleibt das Stroh über der Oberkante der Giebelwand bzw. des Wandkopfs (Ecken, die tiefer hängen, werden angehoben: der oberste Giebelbalken und das Fachwerk im Giebel bleiben sichtbar wie beim alten Haus), (2) Stirnbretter und Deckel tragen das dunkle Holz der Tripo-Textur statt eines gekachelten Strohmusters, (3) die grauen Holzdreiecke des Firsttrogs außerhalb des Saums fallen weg (22 Dreiecke), damit der Firstbalken nicht als dunkler Klotz vor dem Giebel steht.

## Weg v3c (Teamleiter 07.12.2026, nach Prüfer und Sicht schräg von oben)

`tripo_dach_v3.py --fassung=v3c`: wie v3b, aber das Stroh wird an beiden Ortgängen mit einer geraden Ebene parallel zur Giebelwand abgeschnitten (2 cm außerhalb des alten Dachrands, Überstand über die Wand 0,32 m, alt 0,30 m; das Dach ist dafür in y mit Saumzugabe 0,45 m statt 0,12 m gestreckt, die dunklen und grauen Zellen im Stroh zeigen einen Strohausschnitt); die Schnittkante deckt ein Ortgangbrett aus dem dunklen Holz der Tripo-Textur ab (5 cm stark, geschlossener Körper, glattes dunkelbraunes Feld der Tripo-Textur, folgt dem Querschnitt vom Wandkopf bis über den First, Unterkante 0,10 m unter der Wandkante, Oberkante 10 cm nach innen auf das Stroh gelegt). Die Stirnbretter und Deckel an den Ortgängen entfallen, an den Traufen bleiben sie. Kein Tripo-Aufruf; Quelle und Textur unverändert.

## Weg v3d (Teamleiter 07.12.2026, Nutzer lehnt v3c ab)

`tripo_dach_v3.py --fassung=v3d`: wie v3c, aber statt des Holzbretts schließt eine Strohwulst (Ellipse, glatt schattiert, Strohtextur der Tripo-Datei) die Schnittkante am Ortgang, und der Firsttrog sowie die Traufenstreifen tragen ein Feld mit unserer Balkentextur (Band balken_c des Trim-Atlas haeuser_ebenen_albedo.png, 512 x 256 Pixel, Ton an das Fachwerk im Spiel angeglichen), das in eine freie Stelle der Tripo-Textur eingesetzt ist (`strohdach_tripo_albedo_v3d.jpg`). Kein Tripo-Aufruf.

## Weg v3e (Teamleiter 08.12.2026, Nutzer lehnt v3d ab)

`tripo_dach_v3.py --fassung=v3e`: wie v3b (Originalkante des Tripo-Dachs am Ortgang, nicht geschnitten), aber alle Teile mit Holztextur (Firsttrog, Firstbalken, Holzflecken) und die Stirnstreifen zeigen einen Strohausschnitt in der Farbe des Dachstrohs. Keine neue Textur. Kein Tripo-Aufruf.

## Weg v3f (Teamleiter 08.12.2026, Nutzerentscheidung „bei Version 3 bleiben“)

`tripo_dach_v3.py --fassung=v3f`: v3e (Originalkante, nur Stroh) plus ein gerades Holzgesims entlang der Giebelkante (Balkenfeld des Trim-Atlas, gleiche Datei `strohdach_tripo_albedo_v3d.jpg`) und ein runder, dicker Strohwulst mit Fransen darüber; Giebelüberstand 0,30 bis 0,40 m. Kein Tripo-Aufruf.

## Weg v3g (Teamleiter 08.12.2026, Nutzerentscheidung „zuerst Fransen und Wulst nachbessern, Gesims weiter weg von der Fassade“)

`tripo_dach_v3.py --fassung=v3g`: v3f mit weiter vorgezogenem Dach (Saum 0,14 m weiter vor, fester Rand der Wulst rund 0,59 bis 0,61 m, Gesims 0,47 m vor der Giebelwand, 12 cm tief und 38 cm hoch), dickerer Strohwulst (mindestens 0,70 m senkrecht, 0,26 m Radius nach außen) und unregelmäßigen Heu-Fransen (Büschel aus 2 bis 6 Halmen, Längen 0,04 bis 0,34 m mit vielen kurzen, Breiten 1 bis 5 cm, Richtungen nach unten, seitlich, waagerecht und einzelne nach oben, jeder Halm geknickt). Gleiche Textur `strohdach_tripo_albedo_v3d.jpg`. Kein Tripo-Aufruf.

## Weg v3i (Teamleiter 09.12.2026, Nutzer „D12 weiter“)

`tripo_dach_v3.py --fassung=v3i`: wie v3h, aber 3 bis 5 Büschel je Kantenstück (3 Prozent ohne), 7 bis 12 Halmkarten je Büschel (Breite 3 bis 9 cm, Ausschnitt der Strohtextur doppelt so breit), Büschellängen 0,20 bis 0,50 m, Ansatz auf den Ringen 4 bis 9, Richtung nach unten und außen, Halme nie tiefer als 10 cm unter der Gesimsmitte (Wandkopf bleibt frei); Grauwerte in COLOR (Halmansatz, untere Wulst, oberes Gesims etwas dunkler) liegen in der Datei, werden im Spiel aber nicht genutzt (`vertex_tint = 0`): mit Tönung wurden die Fransen dunkel und olivgrün, ohne Tönung haben sie den Ton des Strohs; Wulst mit unregelmäßiger Kontur (Radius 0,8 bis 1,25-fach, Ausladung und Höhe wechseln weich). Kein Tripo-Aufruf.

## Weg v3h (Teamleiter 09.12.2026, Nutzer will „grisselig“)

`tripo_dach_v3.py --fassung=v3h`: Geometrie wie v3g, nur die Fransen: 2 bis 3 Büschel je Kantenstück aus 5 bis 10 Halmen, Längen 0,08 bis 0,45 m, Ansatz auf der Wulstoberfläche (Ringe 2 bis 9, vorn oben bis unten), Richtung nach außen und unten (Knick bei flachen Halmen kann die Spitze um höchstens etwa 2 cm anheben), keine Halme nach oben, 10 Prozent der Kantenstücke ohne Fransen. Kein Tripo-Aufruf.

## Übertragung von Fix 10 auf 27 weitere Dachformen (15.12.2026)

`tools/modelle/neubau/strohdach_fix10.py` tastet das Relief des bereits abgenommenen `strohdach_mensch_s1_v3i.glb` ab. Der Generator `tripo_dach_v3.huelle_v3i` baut daraus die angepassten Nah- und Fernnetze in `strohdach_fix10.glb`. Die Texturen bleiben das eingefärbte CC0-Reet „Thatch Roof Angled“ von Poly Haven. Kein neuer KI-Aufruf.

Die reduzierte Fassung vom 15.12.2026 verwendet weiter die gleiche Vorlage. Sie behält die Linien am First, vergrößert den Abstand quer zur Faser und beschränkt die Fransen der neuen Zeilenmodule auf freie Kanten. Für den G8-Knick entsteht je Volk ein eigenes Paar ohne hintere Fransen. Zusammen enthält die Datei 29 Dachpaare.
