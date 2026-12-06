# Neubau der Gebäude: Wohnhaus Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof), vier Völker, Grundform 1

Keine Bild-KI und keine Image-to-3D-KI. Modelle, UV und Texturen entstehen aus Blender-Skripten (Python, Blender 5.2.3 headless); die Skripte hat Claude (Teammitglied „darstellung“) am 04.12.2026 in der Sitzung auf dem Grafik-PC geschrieben. Die Verdeckung (AO) wird mit Cycles auf die zweite UV-Ebene gebacken. Fremdmodelle gibt es nicht; die GLB tragen keine Bilder (Trim-Sheets und AO-Atlanten kommen zur Laufzeit aus den Steinebenen).

**Vorgaben (Plan Stadtpalais s4 / Stadthof s5, freigegeben vom Nutzer am 04.12.2026):** Dateien `wohnhaus_<volk>_s<n>_g1` mit n = Kern-Stufe plus 1 (Stadtpalais s4, Stadthof s5), nur Grundform 1; vier Völker (Mensch, Zwerg, Elb, Halbling). Fläche 12 x 10 m (Stadtpalais) und 16 x 14 m (Stadthof) mit zwei Metern Vorplatz; Knoten Haus, Dach, Scheiben, Wappen, Fahne, Leerstand, Geruest, Anker_Tuer und Anker_Schornstein wie bei den Stufen 1 bis 3. Dreiecke sichtbar höchstens 12.000 (s4) und 16.000 (s5), keine neuen Stoffe und keine neuen Trim-Sheets (Blätter und Steinebenen der Stufe 3 des Volks). Je Haus vier Dateien: Hülle, große Wohnstube (6 x 5 m), Hinterzimmer und Bibliothek (Raummodule der Stufe 3 in der neuen Hülle verortet). Orientierung der Gestalt: Köln um 1400 (Treppengiebel, Utlucht, Hofanlage), nichts kopiert, nichts aus dem Original-Spiel.

**Gestalt je Volk:**

- Mensch, Stadtpalais: Patrizierhaus mit Doppelgiebel aus Haustein (Treppengiebel mit Fialen), Utlucht auf Konsolen, achteckiger Treppenturm, zwei Schlote. Stadthof (gespiegelt, Haupthaus rechts): Hofanlage mit Haupthaus, Torbau mit Durchfahrt, Straßenmauer, Hof mit Brunnen, Stall und Beeten.
- Zwerg: wuchtige Quaderhalle mit Zinnengiebel, zwei Eckrisaliten und eisenbeschlagenem Doppeltor; Stadthof als Burghof mit Torhaus (Fallgitter), Zinnenmauer, Schmiede mit Esse und Brunnen.
- Elb: Kalkputz über Haustein-Sockel, Schildgiebel mit Kielbogen und Astwerk, Holzlaube mit Schnitzstützen, Dachreiter; Stadthof als Gartenhof mit Laubengang, Gartenmauer mit Kielbogentor, Sechseck-Pavillon, Linde und Brunnenschale.
- Halbling: rotes Backsteinpalais mit Rundbogen-Giebeln und blauem Schiefer; Stadthof als Backsteinhof mit Torhaus, Mauer, Scheune mit Strohdach und Gemüsebeeten.

**Ablauf**

1. `tools/modelle/neubau/wohnhaus_<volk>_s45_masse.py`: alle Maße an einer Stelle (Platz, Höhen, Fenster, Versatz der Raummodule), Soll gegen Ist, Maßprüfung aus der fertigen GLB (`--stufe=<4|5> --glb=<Datei>`).
2. `tools/modelle/neubau/wohnhaus_s45_teile.py` (gemeinsame Bauteile auf `netzbau.py`), `wohnhaus_s45_basis.py` (Stoffe, UV2 mit Smart UV Project und neu gepackten Inseln, Backen der Verdeckung, GLB-Schreiben) und je Volk `wohnhaus_<volk>_s45.py` (Hülle), `wohnhaus_<volk>_s5_hof.py` (Hofanlage des Stadthofs) und `wohnhaus_<volk>_s45_stube.py` (große Wohnstube mit Kassettendecke, Kronleuchter, Kamin, im Stadthof Wappenwand).
3. Räume: `tools/modelle/raeume/raeume_s45.py` (Mensch), `raeume_zwerg_s45.py`, `raeume_elb_s45.py` und `raum_verschieben.py` (Halbling: Raum der Stufe 3 unverändert verschoben) legen Hinterzimmer und Bibliothek an ihren Platz in der neuen Hülle; die Verdeckung der vorhandenen Zellen `hinterzimmer_s23` und `bibliothek_s23` bleibt.
4. AO-Atlanten: je Volk `wohnhaus_<volk>_s45_ao_atlas.png` (Hüllen, Zelle 0 Stadtpalais, Zelle 1 Stadthof, 2 x 2 Zellen zu 1024); die Wohnstuben liegen auf den Plätzen 12 und 13 der Atlanten `wohnhaus_<volk>_innen_ao_atlas.png` (Zellen 0 bis 11 unverändert). Beide stehen in `tools/modelle/neubau/ao_atlas.json`.
5. `tools/modelle/neubau/trimsheet_ebenen.py --array=haeuser --nur-ao` bzw. `--array=innen --nur-ao`: packt die Atlanten zu den Arrays `haeuser_ao_ebenen.png` (neu Ebenen 12 bis 15, `_s45` je Volk) und `innen_ao_ebenen.png` (geänderte Wohnstuben-Zellen).

Die Dateien kamen fertig vom Grafik-PC; Prüfsummen (SHA256) und Messwerte (Dreiecke, Primitive, UV2-Prüfung, Maßprüfung) stehen in den Berichten des Auftrags, die Skripte mit Aufrufen in `tools/modelle/neubau/LIESMICH_s45.md`.

**Entscheidung des Nutzers (04.12.2026):** Die alten Modelle `gebaeude/stadtpalais.glb` und `gebaeude/stadthof.glb` (Blender, Stadtpalais 6.358 und Stadthof 8.348 Dreiecke) werden gelöscht; Stadtpalais und Stadthof gibt es nur noch als Neubau.

**Nachtrag 05.12.2026 (Branch phase5/banner-halbling-h1): Wappenbanner und niedrigere Halblingshäuser**

Entscheidungen des Nutzers (05.12.2026): „An sich kannst du alle Empfehlungen machen.“ (Wappenbanner, Variante 2) und „Halblinghäuser kannst du gerne kleiner machen.“ (H1). Kein KI-Inhalt; alles Skripte und Handarbeit am Rechner.

1. **Wappenbanner s5 (Mensch, Zwerg, Elb):** Die Wappenwand der Stube Stufe 5 ist ein hochkantes Banner (Holztafel 0,55 x 1,75 m, Pfosten, Bodenleiste, Querholz, drei Hausschilde in voller Größe übereinander). `tools/modelle/neubau/banner/patch_banner.py` (Python ohne Blender, Hilfen in `glbio.py`) ändert in der fertigen GLB nur die Accessoren POSITION, NORMAL und TEXCOORD_0 der zwei Primitive von `Schmuck_Wappenwand` (gleiche Flächen und Indizes, UV2 bitgleich); die Verdeckung der Banner-Inseln in Zelle 13 backt `ao_backen.py` (Blender, Cycles) neu, `ao_nach.py` schreibt sie in eine Kopie des Atlas (nur die Inseln und ihr Rand; Mensch 9537, Zwerg 10066, Elb 10211 geänderte Bildpunkte).
2. **Halbling v4 (H1):** Hülle, Stube, Hinterzimmer und Bibliothek niedriger (Stube 2,10 m licht, Räume 1,95 m, Traufe 6,80 m, Haustür 0,90 x 1,75 m); Banner 1,45 m auf der rechten Kaminwand der Stube s5. `raeume/raeume_halbling_s45_v4.py` setzt die Maße auf Halblingshöhe, `raeume_s23.py`, `raum_hinterzimmer.py` und `raum_bibliothek.py` bekamen dafür Parameter mit den bisherigen Werten als Vorgabe (Stufe 2 und 3 bildgleich: Nachbau von 12 Raum-GLB mit altem und neuem Stand, byteweise gleich). Die Räume der Stufe 4 und 5 haben eigene Zellen im Raum-Atlas (`hinterzimmer_s45h` = 0, `bibliothek_s45h` = 1).
3. `trimsheet_ebenen.py --array=haeuser --nur-ao` bzw. `--array=innen --nur-ao` packte `haeuser_ao_ebenen.png` (Ebene 15 `halbling_s45` neu) und `innen_ao_ebenen.png` (Ebenen 0, 3, 6, 8, 9 neu) wieder zusammen.
