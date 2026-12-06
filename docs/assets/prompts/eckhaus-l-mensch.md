# L-Eckhaus Mensch (Ziegel und Stroh): Herkunft

Ein Haus in L-Form für Kreuzungsecken der Häuserzeilen (Giebel zu beiden Straßen, offener Platz an der Ecke), zwei Dachvarianten (Ziegel, Stroh). Erzeugt im Text-zu-Modell-Verfahren von Tripo Studio (HD v3.1-20260211, Textur 2K, PBR aus, Delight an, geometry_quality detailed, face_limit 20000) über das Nutzerkonto, nachbearbeitet in Blender (Außenstelle Grafik-PC, 05.12.2026, `skripte\bauen_L_v2.py`: Arme gerade gerichtet, stückweise lineare Streckung in die Hüllbox 14 × 14 × 6,6 m, drei Stufen LOD0 12.000 / LOD1 10.000 / LOD2 ca. 30 Dreiecke, AO auf UV2 mit Blender Cycles, Fenster und Türen per Bildsicht markiert, Anker). Die Wortlaute der Prompts stehen nicht in den Unterlagen der Außenstelle (im Aufrufprotokoll der Sitzung, nicht erhalten): Prompt unbekannt. Credits unbekannt. Abnahme des Nutzers: Ziegel (Wurf A1), Stroh (Wurf S2).

Unterlagen der Außenstelle (wörtlich): CREDITS_v2.md und BERICHT_v2.md (gekürzt auf die Herkunft).

---

# CREDITS L-Eckhaus, Fortsetzung (Stroh-Wuerfe)
Zusaetzlich zu CREDITS.md (A1 bis F1, I1): Tripo Studio HD v3.1-20260211, texture standard (2K), pbr false, delight true, geometry_quality detailed, face_limit 20000, Text-HD; Credits unbekannt (nicht abgefragt).
| Wurf | idempotency_key | task_id (Kurzform) | Ergebnis |
|---|---|---|---|
| S1 | leck-l1-S1-1 | 01a24609-d12a | T-aehnlich, Platz nur 1,8 m, verworfen |
| S2 | leck-l1-S2-1 | 01a24609-d3fa | L, Walm an der Aussenecke, Platz 6,5 m, GEWAEHLT (eckhaus_mensch_l_stroh) |
| S3 | leck-l1-S3-1 | 01a24609-d6ad | T-Form (ein Fluegel durchgehend), verworfen |
Prompts S1 = A-Prompt mit Strohdach (thick thatched straw roof ...), S2 = D/E-Stil (Wortlaut im Aufrufprotokoll der Sitzung), S3 = F-Stil; Negativ je "tile roof, red roof". Rohdateien roh\L_S1..S3_roh.glb. Lizenz neuer Inhalte: Alle Rechte vorbehalten.

---

# Endfassung v73 (Ziegel v73z, Stroh v73s), 05.12.2026

Die erste Tripo-Fassung (Würfe A1 und S2, `eckhaus_mensch_l_*`) ist durch die Endfassung ersetzt. Diese ist ein **Bausatz aus Teilen der Tripo-Füllhäuser** (`prompts/fuellhaus-mensch.md`), in Blender zu einem L zusammengesetzt (Basis `bausatz_ziegel_v78`, Stroh Dachhaut wie v67): Grundstück 14 × 14 m, Flügel 8 m tief, Wände 0,25 m nach innen, Dachüberstand etwa 0,40 bis 0,50 m, Hof 6,24 × 6,30 m (Stroh), Ziegel 6,27 × 6,35 m, alle Materialien beidseitig, Anker für Tür, Schornstein, Dach und Fenster. **Kein neuer Tripo-Aufruf, kein eigener Prompt.** Abnahme: Nutzer „L10 ja, L11 ja“, Prüfer am Grafik-PC: abnahmefähig (Prüfung 7). Quelle: Außenstelle, `eckhaus_l_v73_0512/modelle/fertig_v73z|s` (SHA256 geprüft), `BERICHT_v8.md` und `BERICHT_v8_KORREKTUR.md`; Prüfprotokolle je Haus (`f_eck_l_<art>_pruefprotokoll.json`) liegen dort, nicht im Repo.

## Ziegeldach D1b (06.12.2026)

Das neue Ziegeldach des Ziegel-L-Eckhauses stammt aus dem Tripo-Werkzeug „Bild zu 3D“ (image_to_model, HD). Das Werkzeug hat keinen Text-Prompt; geführt wurde nur über die Bildvorlage: ein Blender-Massenmodell nur des Daches (von Südwest mit Kehle und beiden Giebeln, und von Südost), Maße aus der Fassung v73z. Fünf Würfe, gewählt Wurf 2 (Abweichung 0,53 m, keine Fehlstellen), 250 von 300 Credits. Die Vorlagenbilder und Skripte liegen im privaten Arbeitsordner der Außenstelle (nicht im Repo). Text-Prompt: unbekannt (keiner vorhanden).
