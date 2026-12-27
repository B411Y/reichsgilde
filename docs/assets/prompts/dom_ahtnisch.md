# Dom der Ahtnen in Köln (Entwurf C „Von der Nacht in den Morgen“)

**Werkzeuge:** Sculta 0.4.7 (Formen), Python mit NumPy und Pillow (Bilder), Blender 5.2.5 ohne Fenster (UV, eingerechnete Verdeckung, Export). Keine Bild-KI, kein Tripo, keine Fremdpakete.
Die Skripte haben KI-Agenten geschrieben (Claude; Altar, Geistlicher und dessen Stoffbilder: Astra). Modellversionen: unbekannt. Die Skripte liegen nicht im Repository.

**Vorlage:** Entwurf C, vom Nutzer gewählt am 26.12.2026. Nutzer wörtlich zum Feinschliff: „DO-2: A / DO-3: Kerzenhalter an den Säulen wären passend, denke ich.“

**Ablauf**
1. Tuch, Stange, drei Leuchtergrößen und Wandhalter als Sculta-Skripte; in Blender zusammengefügt, Rückseiten entfernt, UV und Verdeckung eingerechnet (Wandhalter: Farbe an den Ecken).
2. Tuchbilder (nah 72 Linien, fern 24 Linien) und Farbatlas mit NumPy gerechnet.
3. Altar: Platte, Schwelle und vier Stützen nach den Sculta-Formen des Entwurfs; Steinbild gerechnet.
4. Geistlicher: Kopf unverändert, Hände und Unterarme in neuer Haltung aus `game/assets/modelle/figuren/koerper/e_m1.glb` (Herkunft und Rechte siehe deren Protokollzeile, mit MakeHuman-Anteilen CC0 1.0), Gewand aus den Sculta-Formen des Entwurfs, feste Haltung, Formschlüssel `Atem`; nur Stoffnamen, keine eingebetteten Bilder. Hände betend (Handflächen aneinander, Finger nach oben), Ärmel, Futter und Ärmelansatz danach mit Python (NumPy) neu gebaut; Skripte von Claude. Gemälde und Zeichnungen betender Hände dienten nur zum Vergleich, kein Bild davon ist im Modell.
5. Seit 27.12.2026 ohne Kopf: Kopf, Ohren und Augen mit einem Python-Skript (NumPy, von Claude) aus `geistlicher.glb` entfernt, Gewand und Hände bitgleich. Neu sind die Lage `Kopf_Sitz` (Kopfraum der Baukasten-Köpfe) und der Halsrand `Halsansatz` (Teil des bisherigen Halses), an den das Spiel jeden Kopf anpasst.
6. Haar des früheren festen Kopfs (seit 27.12.2026 nicht mehr verwendet und entfernt): Form der Stadtfrisur `em01`; Strähnenbild `haar_straehnen.png` mit Python (NumPy, Pillow) gerechnet, keine Bild-KI, Skript von Claude. Zwei eigene Shader (`haar_geistlicher*.gdshader`) malen die Strähnen vom Wirbel zum Rand, die kurzen Haare am Ansatz und den Schatten auf der Haut.

**Prompt-Texte:** Arbeitsaufträge an die Agenten in normaler Sprache; kein Bild- oder Modell-Prompt.
