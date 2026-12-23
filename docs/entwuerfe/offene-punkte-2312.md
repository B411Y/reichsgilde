# Offene Punkte, Stand 23.12.2026

Durchsicht aller Einträge unter „Offen“ in `docs/bereiche/*.md`, geprüft gegen `main` a94f23d1 (PR #697).

Vorher standen dort 627 Einträge. 106 sind erledigt, gegenstandslos oder doppelt. 84 davon sind ganz gestrichen, bei 22 bleibt ein offener Rest stehen. Es bleiben 543 Einträge.

## Zahlen

| Bereich | vorher | E erledigt | G gegenstandslos | D doppelt | O offen, wichtig | K offen, klein | N wartet auf den Nutzer | M im Spiel prüfen | U unklar | bleibt |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Darstellung | 382 | 32 | 22 | 13 | 15 | 216 | 16 | 65 | 3 | 326 |
| Kern | 96 | 8 | 5 | 2 | 6 | 54 | 18 | 1 | 2 | 85 |
| Oberfläche | 58 | 6 | 0 | 1 | 6 | 30 | 5 | 10 | 0 | 53 |
| Modelle | 34 | 6 | 3 | 0 | 1 | 12 | 3 | 8 | 1 | 28 |
| Sound | 27 | 0 | 2 | 2 | 1 | 14 | 8 | 0 | 0 | 24 |
| Leveldesign | 19 | 1 | 2 | 0 | 0 | 12 | 1 | 3 | 0 | 16 |
| Spiel-KI | 9 | 1 | 0 | 0 | 1 | 6 | 1 | 0 | 0 | 9 |
| Infra | 2 | 0 | 0 | 0 | 0 | 0 | 1 | 1 | 0 | 2 |
| **Zusammen** | 627 | 54 | 34 | 18 | 30 | 344 | 53 | 88 | 6 | 543 |

Gezählt ist jeder Listenpunkt der obersten Ebene. Die Zeile „Plan (Schritte in dieser Reihenfolge):“ in Sound ist eine Überschrift und zählt nicht.

## Die 25 wichtigsten offenen Punkte

In Klammern steht die Größe der Arbeit, am Ende die Nummer in der Tabelle.

1. **Neue Körper und Köpfe überall (groß).** Drinnen und bei der Arbeit stehen noch die alten Figuren, teils ohne Ohren. Der Spieler sieht dort andere Menschen als auf der Straße. (D365)
2. **Neue Kleidung für Zwerge, Elbinnen und Halblingsmänner (groß).** Bis dahin zeigen sie von nahem die Wäsche und von weitem alte Figuren. (D359, D362)
3. **Kopfbedeckungen für Elben und Halblinginnen (mittel).** Elben haben noch keine Gugel, viele Frisuren der Halblingin passen nicht unter die Haube. (D360, D364)
4. **Neues Barett (mittel).** Ratsherren, Bürgersöhne und Oberhäupter gehen ohne Hut, bis eines mit eigener Bemalung da ist. (D366)
5. **Oberfläche auf „Zunftlade“ umbauen (groß).** Hauptmenü, Tafeln und Symbole sehen noch gemischt aus. Zuerst Entwürfe zeigen. (O5)
6. **Standbild nach dem Laden (mittel).** In Köln steht das Bild kurz nach dem Ladebild etwa 2 Sekunden. (D358)
7. **Prüfung der letzten Fehlerbehebungen am PC (mittel).** Laden, Markt, Hafen, Mahnung und Spielmenü sind geändert, aber noch nicht im Spiel angesehen. (D375)
8. **Flammen im fertigen Spiel (klein).** Ungeklärt ist, ob die Flammendaten im exportierten Spiel mitkommen. Sonst sähe ein Brand dort anders aus. (D377)
9. **Ansage nach der Ratswahl fehlt (klein).** Der Haushofmeister sagt nie, ob der Spieler die Wahl gewonnen hat. (O52)
10. **Falsche Nachfrage im Marktfenster (klein).** Die Tafel zeigt einen festen Wert, obwohl die Nachfrage mit der Stadt wächst. (O6)
11. **Gewinn am Hafen zu niedrig angezeigt (klein).** Die Warenliste der Werkstatt lässt den Aufschlag am Hafen weg. Auch die Computergegner wählen ihre Ware so. (O26, KI7)
12. **Kontor nach einem Umzug (klein).** Zieht der Spieler um, schaut die Kamera im Kontor vermutlich daneben. Bisher nur im Code gesehen. (D376)
13. **Haken und Kreuz beim Bauen (klein).** Vor den Hinweisen erscheinen statt Häkchen und Kreuz leere Kästchen. (O38)
14. **Dom beim dritten Glauben (mittel).** Wird die Stadt ahtnisch, bleibt der Dom innen ohne passende Ausstattung. (D323)
15. **Computergegner schützen teure Lager nicht (mittel).** Diebe räumen Dolche und Gold aus, manches Haus geht daran bankrott. (KI2, K18)
16. **Hinken auf der Straße (mittel).** Verletzte Personen hinken im normalen Spiel noch nirgends sichtbar. (D369, D368)
17. **Feine Einrichtung der Schmiede Stufe 2 (mittel).** Der Raum steht, wirkt aber noch leer. (D374)
18. **Möbel für die übrigen Stuben (groß).** Nur die erste Menschenstube hat die neuen Möbel, alle anderen Völker haben noch einfache Kisten. (M1)
19. **Winter, Festmarkt und Schlamm im Bild (mittel).** Die Regeln wirken schon, zu sehen ist davon wenig: kein ganz zugefrorener Fluss, kein volleres Marktfest, keine matschigen Wege. (D175)
20. **Geräusche an Ort und Stelle (mittel).** Werkstätten, Markt und Hafen haben noch keinen eigenen Klang an ihrem Ort. (S2)
21. **Klang der Klappbrücke (klein).** Sie öffnet und schließt sich stumm. (D272)
22. **Gespräche der Passanten (groß, wartet auf dich).** Der Leitfaden ist fertig, es fehlt dein Urteil zu Umfang und Derbheit. (S20)
23. **Partie für mehrere Menschen (groß).** Das Spiel kennt bisher genau einen menschlichen Spieler, auch Pause und Tempo sind noch nicht geregelt. (K22, K25, K66, K3)
24. **Letzte Reiter der Ratskammer (klein).** Anträge, Stadtglaube und Kasse haben noch das alte Aussehen. (O32)
25. **Menschen in Handkarren am Markt (klein).** Passanten geraten bis zu einem halben Meter in den Wagen. (D357)

## Vollständige Tabelle

- **Nr.** ist der Bereich mit der laufenden Nummer vor dem Streichen. D Darstellung, K Kern, O Oberfläche, M Modelle, S Sound, L Leveldesign, KI Spiel-KI, I Infra.
- **Zeile** gilt für die Bereichsdatei auf `main` a94f23d1.
- **Beleg:** Dateinamen ohne Pfad liegen in `game/scripts/` oder im Kern `src/Reichsgilde.Core/`. „Stelle besteht“ heißt nur, dass die im Eintrag genannte Stelle noch im Code steht.
- **Grenze der Durchsicht:** Bei 274 weiter offenen Einträgen gibt es keinen eigenen Beleg im Code. Auch „Stelle besteht“ ist nur ein schwacher Beleg. Diese Einträge bleiben offen, weil sich beim Vergleich mit Entscheidungen, Archiv und Code keine Erledigung fand. Das Spiel lief dabei nicht.

### Darstellung

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| D1 | 19 | K | (Patrizier Zwerg und Elb, Stufe 3, Reste für Patch 0007) Klicktest im Spiel am 24.11.2026 gemacht (Vulkan, Pixel-Look … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D2 | 20 | E | (Karren in der Kurve) Das neue Pferd vom Grafik-PC passt über die vorhandenen Anker (Anker_Pferd_L/R, Anker_Deichsel) … | karren_pferd_gross.glb mit Drehschemel eingebaut, Ochsenkarren entfernt: docs/bereiche/archiv/darstellung.md:4096, Commit de3080b97. **Rest bleibt stehen.** |
| D3 | 21 | M | (Passantendeckel) Messung und Klicktest fehlen noch (Fensterläufe nur mit Nutzerfreigabe; die NAS macht sie beim … | Kein Klicktest und keine Messung dazu gefunden |
| D4 | 22 | K | (Ladezeit) Rathaus, Dom und Kirchen bauen ihre Innenräume noch beim Laden (Rathaus 3 bis 4 s unter Last); Betriebe der … | Stelle besteht: RathausNeuVorwaermen (game/scripts/Stadtansicht.Rathausneubau.cs:510) |
| D5 | 23 | E | (Fell) Im Godot-Fenster nicht gesehen (NAS: Pferd und Ochse Zoom 25/50, Tag/Nacht/Regen). Mögliche Ursache der „Ringe“ … | Fell im Vulkan-Fenster geprüft, keine Ringe: docs/bereiche/archiv/darstellung.md:3911; Pferd danach ersetzt; Falbe und Fesselbehang stehen in D7 |
| D6 | 24 | K | (Passanten-Kollision) Rest (Messung unter Entscheidung „Passanten gehen nicht durch Häuser und Mauern“): Berührungen … | Abstand auf dem Markt gebaut (Stadtansicht.Marktabstand.cs:68), Rest bis 40 cm an der Engstelle der Probestadt bleibt offen (docs/bereiche/archiv/darstellung.md:3837-3839); Dach und Türzone laut Nutzer „lassen“ |
| D7 | 25 | N | (Pferd, Nutzerfrage) Der Fesselbehang des neuen Pferds ist nur ein weicher, hellerer Verlauf in der Textur (keine … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D8 | 26 | M | (Pferd, NAS) Im Godot-Fenster zu prüfen (kein Fenster auf der Außenstelle): Import der drei GLBs … | Kein Klicktest und keine Messung dazu gefunden |
| D9 | 28 | K | (Boden) Stempel in der Kartenwerkstatt (dort fehlen Höfe, Wege und Restflächen-Untergründe, die Modelle haben keine … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D10 | 29 | K | (Umland) Felder: Am Rand zu Wegen, Gebäuden und Aussparungen bleiben die Ränder Treppen aus ganzen Zellen (2 m längs, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D11 | 30 | M | (Relief Kanten/Pixel) Klicktest NAS: Kanten an Dach/Giebel und Wandecken (Streifen, Kantenschatten, Naht der Reihen an … | Stelle besteht: pix_farbe (game/scripts/Oberflaechendetails.cs:362) |
| D12 | 31 | K | (Pixel-Look) Das Eigenfarbenbild (zweite Zeichnung der Welt, früher Beleuchtungsbild) kostet rund ein Drittel; billiger … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D13 | 32 | K | (Pixel-Look) Freie Kamera hinkt der Anzeige ein Bild nach (sie läuft nach dem Spiegeln); beim Zoomen mit Tween … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D14 | 33 | K | (Pixel-Look) Hoher Lichtwechsel (Blitz, Fackeln) nicht gesondert abgestimmt; Lichtskala nach Tageslicht grob geeicht … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D15 | 34 | D | (3) (von Kern) Karren am Stadttor zeigen: Karren.WartetAmTor(zeit) – Hinweg draußen vor dem Tor, Rückweg drinnen (ab PR … | bleibt: D164 (Karren hält nachts am Platzrand statt vor dem Tor); der Rückweg „drinnen“ ist gebaut (Stadtansicht.Karren.cs:432) |
| D16 | 35 | E | (3) (von Leveldesign) Gebäudemaße auf glatte Meter: Einwohnerhäuser 6 × 6, 7 × 7, 8 × 8 m; Werkstatt belegt 16 × 14 m … | game/daten/katalog.json:125 (Werkstätten 16 × 14 m), katalog.json:140-142 (Einwohnerhäuser 6 × 6 und 8 × 8 m); Knoten Stufe1 bis Stufe3 in allen zehn gebaeude/&lt;beruf>.glb, docs/bereiche/archiv/darstellung.md:93 |
| D17 | 36 | K | (Wirt) Gäste setzen sich ohne Weg: Sie sind einfach da oder nicht (ein- und ausgeblendet, wenn sich die Zahl ändert). … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D18 | 37 | K | (Wirt) Gäste in der Küche und am Hoftor (Lieferanten), Gäste, die sich unterhalten oder würfeln (Würfeltisch: die Gäste … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D19 | 38 | G | Wohnhaus-Modelle auf Wohnhausplätzen der Karte (8 m tief, ohne Vorplatz): Die GLB sind für 8 × 10 m mit 2 m Vorplatz … | Es gibt nur noch Bauzonen, keine Wohnhausplätze der Karte; Wohnhäuser sind die Neubauten: docs/bereiche/archiv/darstellung.md:4211 |
| D20 | 39 | E | Fahnen drehen sich nicht nach der Windrichtung (Mastwinkel im Shader); Wind nach Tageszeit oder Wetter statt fest (die … | Tuch dreht in die Windrichtung (game/assets/shader/fahne.gdshader:63 ff.), Windstärke aus dem Wetter (Stadtansicht.Wetter.cs:363) |
| D21 | 40 | K | Fahnen im Shader: Ausschlag in der Ferne ausblenden, falls es bei Zoom ganz heraus flimmert; die Shaderzeit springt … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D22 | 41 | K | Baustellen eines Neubaus (Fundament, wachsende Mauern) sind noch Grundkörper; die Modelle könnten sie mit „Geruest“ und … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D23 | 42 | M | Schatten auf einer echten Grafikkarte: Schattenakne bei sehr flacher Sonne (05:30, 19:50) und am Rand ganz … | Kein Klicktest und keine Messung dazu gefunden |
| D24 | 43 | N | Bloom: ob 50 % auf einem hellen Bildschirm noch dezent wirkt (Bilder/s gemessen in PR #169) | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D25 | 44 | N | Das Fensterglas der Raumansicht leuchtet bei Tag nicht nach (blauer Himmel, Emission unter 1,0): Soll es das, müsste … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D26 | 45 | K | Bloom für die Tafeln und das Menü ist nicht vorgesehen (Glow wirkt nur auf die 3D-Ansicht); sollte später eine … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D27 | 46 | K | Karren haben keine eigene Klickfläche und Hervorhebung (es gab sie vorher auch nicht); anklickbar ist der Betrieb. Wer … | Keine Klickfläche in Stadtansicht.Karren.cs und Stadtansicht.Karrenfahrt.cs |
| D28 | 47 | M | Zeichenaufrufe der Umlandbetriebe nach der Materialzusammenlegung (#147, 5–12 statt 18–31 Materialien je Modell) auf … | Kein Klicktest und keine Messung dazu gefunden |
| D29 | 48 | K | Bodenhaftung weiter verbessern (Umgebungsverdeckung ist seit PR #142 da): PCSS (LightAngularDistance > 0: Schatten … | Stelle besteht: LightAngularDistance (game/scripts/Stadtansicht.Licht.cs:105) |
| D30 | 49 | K | Umgebungsverdeckung: ob Stufe Mittel der richtige Standard bleibt (Bilder/s je Stufe, SSIL und FSR gemessen in PR #169; … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D31 | 50 | K | FSR 2.2 und die Fahnen: Der Vertex-Shader (fahne.gdshader) liefert keine Bewegungsvektoren, das Tuch wird unter FSR … | Stelle besteht: render_mode (game/scripts/Flammenzunge.cs:55) |
| D32 | 51 | M | FSR 2.2: Flimmern an Zinnen und Fachwerk, Schlieren bei Passanten und bei Kameradrehung in Bewegung beurteilen … | Kein Klicktest und keine Messung dazu gefunden |
| D33 | 52 | K | Die Werte der Umgebungsverdeckung (Reichweite, Stärke) sind für Zoom 25–95 abgestimmt; bei einer späteren Änderung der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D34 | 53 | M | Vögel: Im westlichen Umland (Weide, Feld, Wald) gibt es kaum Landeplätze, die Schwärme sitzen dort oft auf der … | Kein Klicktest und keine Messung dazu gefunden |
| D35 | 54 | K | Figuren wechseln die Bewegung ohne Überblenden (Gehen → Stehen springt); bei Bedarf kurzes Überblenden über eine zweite … | Stadtansicht.Figuren.cs:272 setzt die Pose direkt (Seek), keine Überblendung gefunden |
| D36 | 55 | G | (Völker-Passanten) Backzeit und Grafikspeicher der Passanten-VAT sind mit den sechs neuen Dateien gewachsen (91 → 239 … | Betrifft figuren/figur_\*.glb, die nur noch mit --passantenprobe=0 laufen (docs/STARTOPTIONEN.md:83). Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365) |
| D37 | 56 | D | (Völker-Passanten) Die Farbpalette der VAT (127 Plätze) ist knapp: Bartfarben werden nur für Figuren mit Bart … | bleibt: D250 (Farbpalette der gebackenen Figuren ist voll) |
| D38 | 57 | G | (Völker-Passanten) Elb: Mundspalt im Gesichtsnetz (gleiches Netz wie bei Menschen, bei Nahsicht zu sehen) und zackige … | Betrifft das alte Elbenmodell figur_elb.glb (Stadtansicht.Figuren.cs:98, nur mit --passantenprobe=0). Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365) |
| D39 | 58 | E | (Völker-Passanten) Die Arbeitshöhen der Werkstätten bleiben für Menschen gebaut (siehe oben); Zwerge und Halblinge als … | Hocker für Zwerge und Halblinge in allen Werkräumen: ArbeitsTritt.cs:10, docs/bereiche/archiv/darstellung.md:3287; die übrigen Teile betreffen alte Modelle (Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365)) |
| D40 | 59 | D | Rechenzeit der Figuren auf einer echten Grafikkarte abnehmen (gemessen nur lavapipe auf einem stark belasteten Rechner) | bleibt: D3 (Messung mit Passantendeckel); auf echter Grafikkarte seitdem gemessen: docs/bereiche/archiv/darstellung.md:3888 |
| D41 | 60 | K | Im Wald verdecken die hohen Tannen die Arbeitenden (Blick nach Nordosten fast ganz): Tannen in Kameranähe … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D42 | 61 | M | Winter (Rest der früheren Frage zu Schnee auf Boden, Dächern und Ästen): Äste, Tannen, Ginster, Wacholder und Gras bei … | Kein Klicktest und keine Messung dazu gefunden |
| D43 | 62 | G | Der Felsberg der Gruben ist von Hand an die Nachbarn angepasst (Eisenbart −60°, Silberberg −110° und 85 %); bei neuen … | Felsberg ist ein eigener Baustein der Karte (game/daten/katalog.json:40); UmlandDrehungGrad und BergGroesse gibt es im Code nicht mehr |
| D44 | 63 | E | Die Arbeitshöhen der Werkstatträume (Amboss, Blasebalg, Schleifbock) sind für Menschen gebaut: Kleine Völker (Zwerg, … | Hocker für Zwerge und Halblinge gebaut: ArbeitsTritt.cs:10, game/daten/arbeitstritt.json |
| D45 | 64 | M | Räume in Modellen sind auf Software-Rendering abgestimmt (opengl3): auf einer echten Grafikkarte Helligkeit der Räume … | Stelle besteht: AmbientLightEnergy (game/scripts/Baumtest.cs:93) |
| D46 | 65 | K | Der Tooltip der gesperrten Knöpfe erscheint erst nach Godots Verzögerung; die Gründe stehen deshalb bei Beförderung, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D47 | 66 | K | Blickpunkte nach oben und unten (_O1, _U1) sind im Gerüst fertig, das Schmiedemodell hat keine: Beim ersten Modell mit … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D48 | 67 | E | Innenraum: Amboss, Hebel und Tische haben eine feste Höhe für Menschen; Zwerge und Halblinge erreichen sie im Stehen … | Hocker für Zwerge und Halblinge gebaut: ArbeitsTritt.cs:10, game/daten/arbeitstritt.json |
| D49 | 68 | K | Späne zählen die Arbeit des Tages nur aus Uhrzeit und Betrieb.StillstandMinuten (kein eigener Zähler im Kern): Während … | Stelle besteht: StillstandMinuten (src/Reichsgilde.Core/Entwickler/Entwicklerhilfe.cs:303) |
| D50 | 69 | E | Zwerge und Halblinge (Brusthöhe an den Arbeitshöhen) und Elben arbeiten nie in Werkstätten, solange der Kern nur … | Arbeiter haben ein Volk (Arbeitertracht.cs:15), Hocker je Volk gebaut (ArbeitsTritt.cs:64) |
| D51 | 70 | K | Sägehalle des Tischlers: Im Blick „Blick_Saege_0“ steht der Arbeiter an der Gattersäge links unter der Infotafel der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D52 | 71 | G | Spielstände von vor #154 bringen ihre Daten mit und haben deshalb keine Einrichtung des Tischlers (wie Lohnstufen und … | Alte Spielstände müssen in der Testphase nicht repariert werden; Format 5 lädt sie ohnehin nicht (Eintrag K85) |
| D53 | 72 | K | Vögel: Ganz unten im Flügelschlag reichen die Flügelspitzen der Taube etwa 10 cm unter die Füße – beim Ab- und Anflug … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D54 | 73 | K | Takt der Figuren mit dem Raum: Die Tabelle RaumTakt (Stadtansicht.Innenmodell.cs) ist eine Übergangslösung; sauberer … | Stelle besteht: RaumTakt (game/scripts/Stadtansicht.Innenbank.cs:138) |
| D55 | 74 | K | Die Schleife der Figuren ist im Spiel eine Bildlänge kürzer als in Blender (Figur.Dauer = Länge der Animation − … | Stelle besteht: SchleifenAnfang (game/scripts/Stadtansicht.Figuren.cs:85) |
| D56 | 75 | K | Das Werkstück der Plätze ist weiter eine flache Platte (BoxMesh 0,42 × 0,08 × 0,22 m) in Granitton; der Steinmetz hätte … | Stelle besteht: BoxMesh (game/scripts/Baumtest.cs:250) |
| D57 | 76 | K | Klicktest ab Stufe 2: --ausbauen=&lt;n> verbraucht den Tag (der Umbau zählt nur Arbeitsminuten, Betrieb.Arbeitsminute: … | Hauptszene.cs:688 kennt nur --ausbauen |
| D58 | 77 | K | Oberflächendetails, Grundkörper: Die Dinge der Greybox, die noch nicht Modelle sind (Räume von Dom, Rathaus, Wohnstube … | Stelle besteht: StoffNamen (game/scripts/Stadtansicht.cs:1409) |
| D59 | 78 | K | Oberflächendetails, Speicher: Oberflaechendetails hält die Ausgangsmaterialien, die es abgeleitet hat, bis die … | Stelle besteht: Oberflaechendetails (game/scripts/Fenster.cs:98) |
| D60 | 79 | K | Oberflächendetails, Dachflächen um 45°: Die dreiseitige Projektion mischt dort zwei Richtungen (Übergang schmal, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D61 | 80 | K | Oberflächendetails, Feinheiten: Halme, Maserung und Blätter sind in der Stadt (Zoom 25–95) nur als Schimmer zu sehen, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D62 | 81 | K | Alchimist, Auslage im Laden: Die untere Regalreihe (Auslage_5 bis 8) liegt im Blick vom Eingang hinter dem Klickfeld … | Stelle besteht: Bedienung_Lager_Tresen (game/daten/innen_props.json:288) |
| D63 | 82 | K | Alchimist, Auslage: Flaschen und Tiegel sind Zylinder aus dem Spiel (AuslageNetz); liefert der Modell-Agent eigene … | Stelle besteht: AuslageNetz (game/scripts/Stadtansicht.Innenmodell.cs:1157) |
| D64 | 83 | K | Dampf gehört über das nächste Werkstück (höchstens 0,6 m) zum Arbeitsplatz, weil Dampf_&lt;n> und Werkstueck_&lt;m> beim … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D65 | 84 | M | Alchimist, Dampf und Auslage sind unter Vulkan (NVIDIA T400) und im Compatibility-Renderer (opengl3, llvmpipe) … | Stelle besteht: CpuParticles3D (game/scripts/Stadtansicht.GlobaleBeleuchtung.cs:400) |
| D66 | 85 | K | Endet ein Weg der Karte nicht am Anker (Karrenplatz, Gatter), zeichnet das Spiel ein Verbindungsstück und lässt den … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D67 | 86 | K | Innenraum des Parfumeurs: Die Form der Auslage im Laden hängt im Code am Werkstil (AuslageBauen: Siederei = Flakons und … | Stelle besteht: AuslageBauen (game/scripts/Stadtansicht.Innenmodell.cs:1190) |
| D68 | 87 | K | (Prediger) Gläubige setzen sich ohne Weg (ein- und ausgeblendet, wenn sich die Zahl ändert), und der Prediger erscheint … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D69 | 88 | K | (Prediger) Am Beichtstuhl sitzt kein Beichtvater hinter dem Gitter, und der Beichtende ist immer dieselbe Figur; ebenso … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D70 | 89 | K | (Prediger) Der Prediger auf der Kanzel ist eine eigene Figur und kein Arbeiter des Hauses; wer will, dass einer der … | Stadtansicht.Innenglaeubige.cs:14 |
| D71 | 90 | K | Die Render-Ebenen 21 und 22 (Skriptorium, Schatzkammer) liegen über den 20 Ebenen, die der Godot-Editor anzeigt; die … | Stelle besteht: CullMask (game/scripts/Stadtansicht.Bodenfleck.cs:242) |
| D72 | 91 | K | (Prediger) Die bunten Felder der Kirchenfenster sind Farben wenige Millimeter vor dem Fensterglas und leuchten nicht … | Stelle besteht: _fensterglas (game/scripts/Stadtansicht.Innenmodell.cs:411) |
| D73 | 92 | M | Grafikeinstellungen: Die Messung ist prozessorgebunden (Bildzeit ≈ GPU-Zeit + 25 ms auf dem mitbenutzten Rechner); die … | Kein Klicktest und keine Messung dazu gefunden |
| D74 | 93 | M | Grafikeinstellungen: Bewegung beurteilen – Wolkenschatten (2,5 m/s), Miniatur-Unschärfe beim Zoomen, dynamische … | Kein Klicktest und keine Messung dazu gefunden |
| D75 | 94 | K | Grafikeinstellungen: Miniatur-Unschärfe macht Label3D-Beschriftungen am oberen und unteren Bildrand weich; falls das … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D76 | 95 | N | Grafikeinstellungen: Die Kartenwerkstatt (PR #168) nutzt dieselbe Stadtansicht und zeigt darum auch Miniatur-Unschärfe, … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D77 | 96 | K | (Dieb) Der Kartentisch ist so hoch wie die Brüstung der Kanzel (0,95 m), weil Planen die Gesten von „Predigen“ nutzt: … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D78 | 97 | K | (Dieb) Die Diebe setzen sich ohne Weg um: Wer die Tätigkeit wechselt, steht plötzlich am neuen Platz (kein Aufstehen, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D79 | 98 | K | (Dieb) Nachts zeigt die Stadt Einbrecher und Banden erst nach dem Versuch (der Kern meldet ihn zur vollen Stunde); wer … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D80 | 99 | K | „Haltet den Dieb!“ als Ruf fehlt: Es gibt keine passende CC0-Aufnahme (zu erzeugen wäre Sache von sound). | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D81 | 100 | K | (Dieb) Der Kartentisch öffnet das ganze Hinterzimmer (Banden, Briefe, Wächter): Ein eigenes, kleineres Fenster nur für … | Hauptszene.cs:548 (Kartentisch öffnet weiter das Hinterzimmer bzw. die Kontortafel) |
| D82 | 101 | K | (Dieb) Die Hover-Hervorhebung der Figuren (warme Schicht) färbt die dunklen Diebe fast gelb; für die Gildenhalle und … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D83 | 102 | E | (Gardist) Die Wachleute setzen sich ohne Weg um wie die Diebe (kein Aufstehen, Gehen, Hinlegen; wer auf Streife oder … | Streife und Geleit sind zu sehen: Stadtansicht.Streife.cs:9, Stadtansicht.Begleitschutz.cs:57. **Rest bleibt stehen.** |
| D84 | 103 | K | (Gardist) Die Animation „Arbeit“ des Raums (Schleifstein und Flammen im Kamin) läuft nur, solange jemand am … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D85 | 104 | K | (Gardist) Der Wachplan (Karte an der Wand) hat eine eigene kleine Tafel (WachplanAnzeige: wer wo ist, Zelle, Sold und … | Stelle besteht: WachplanAnzeige (game/scripts/BetriebsVerwaltung.cs:556) |
| D86 | 105 | K | (Gardist) Die Gefangenen sehen aus wie ärmliche Diebe (Lehrlingsgewand, mancher Ork), nicht nach dem Aussehen der Diebe … | Stelle besteht: Gefangener (src/Reichsgilde.Core/Ordnung/Wachwesen.cs:154) |
| D87 | 106 | K | (Geldleiher) Schreiber, die Bürger oder Vornehme bedienen, stehen wie die für die Kaufleute am Wechseltisch … | Stelle besteht: Schreiber_1 (tools/modelle/geldleiher_innen.py:45) |
| D88 | 107 | K | (Geldleiher) Das Kontor der Geldleihe heißt in der Raumleiste wie das Kontor des Hauses „Kontor“ (Schlüssel „Kontor“ im … | Stelle besteht: RaumBankkontor (game/scripts/Hauptszene.cs:1641) |
| D89 | 108 | K | (Geldleiher) Die Kunden haben für den Namen unter der Maus eine Klickfläche wie die Gäste; steht ein Kaufmann vor dem … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D90 | 109 | K | (5a) Der Dunstring am Kartenrand liegt flach über dem Boden: Bäume, Büsche und Felsen nahe der Außenkante ragen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D91 | 110 | E | (5a) Gelände (Schritt 5b): Boden und Dunstring sind eine ebene Fläche (y = −0,05 und 0,12 m). Mit Höhen im Rand müssen … | Dunstring folgt dem Gelände: Stadtansicht.Rand.cs:131-135 |
| D92 | 111 | E | (5a) Felder sind nur Bild: keine Arbeiter, kein Wachstum nach Jahreszeit außer „kahl im Winter“ (FeldJahreszeit: Winter … | Saat, hohe Frucht, Stoppeln und Stümpfe je Jahreszeit gebaut: Stadtansicht.Feldpflanzen.cs:9-10. **Rest bleibt stehen.** |
| D93 | 112 | M | (5a) Die Randlandschaft ist nicht in den Grafikoptionen: Natur-Dichte und Sichtweite der Feinheiten gelten für Natur im … | Kein Klicktest und keine Messung dazu gefunden |
| D94 | 113 | D | (3) Gelände: Vögel (Stadtansicht.Voegel.cs) fliegen von Dächern und Mauern aus der Modellhöhe – am Hang stimmen sie, … | bleibt: D131 (Nebelhöhe ab y = 0); der Satz zu den Vögeln beschreibt keinen Mangel |
| D95 | 114 | K | (5c) Wasser: Es spiegelt keine Gebäude und Ufer, nur die Himmelsfarbe und Sonne und Mond über die Beleuchtung (SSR wäre … | Kein Kielwasser und kein Schaum an Pfeilern in game/scripts und game/assets/shader |
| D96 | 115 | K | (5c) Fähre: Kein Fährmann an der Winde (Anker_Faehrmann), die Klappen des Prahms bleiben flach (der Steg liegt auf Höhe … | Stadtansicht.Wasser.Uebergaenge.cs:19 (Prahm ohne Fährmann); Nachen fahren inzwischen (Stadtansicht.Nachen.cs:10) |
| D97 | 116 | K | (5c) Passanten laufen nur über Brücken und durch Furten, nie über die Fähre (Gassennetz.Faehre); steht ein Weg im See … | Stadtansicht.Gassennetz.cs:29 |
| D98 | 117 | D | (5c) Ein schmaler Bach liegt dort, wo das Raster sein Bett nicht zeigt, als Band knapp über der Wiese (Wasserdeckel), … | bleibt: D146 (schmale Bäche liegen als Band über der Wiese) |
| D99 | 118 | K | (5c) Hafenbecken: An den Seiten des Beckens steigt der Boden auf einer Zelle (2 m) zum Ufer an, dort steht ein Erdkeil … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D100 | 119 | K | Wegbelag (Schritt 5d): An engen Stellen weichen nur Fußgänger aus, Karren fahren nur auf ihrer Seite (kein Ausweichen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D101 | 120 | E | Wegeschicht (Schritt 5g): Die Wege nehmen die Farben der Bodentexturen aus 5e (Erde, Kies, Pflaster, Lehm, Schlamm). … | Wiese je Jahreszeit im Boden (boden.gdshaderinc:949) und im Gras (gras.gdshader:198); die übrigen Sätze beschreiben den gebauten Stand |
| D102 | 121 | K | Wegeschicht (Schritt 5g): In der Werkstatt rechnet jede Änderung eines Weges die berührten Kacheln (128 m) neu, auch … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D103 | 122 | E | Wegeschicht (Schritt 5g): In einer Furt liegt der Weg auf dem Grund unter dem Wasser (früher ein ebenes Band auf Höhe … | Figuren waten jetzt 6 cm eingesunken: Stadtansicht.Wasser.Uebergaenge.cs:311, docs/bereiche/archiv/darstellung.md:4391 |
| D104 | 123 | K | Jahreszeit und Nässe im Boden (Gras im Herbst gelblich, im Winter fahl; Boden am Wasser dunkler und feucht): eigenes … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D105 | 124 | K | Boden (Schritt 5h): Im Spiel wird der Freiraum für Grasbüschel (Gebäude) nur neu gelesen, wenn sich die Wegeschicht … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D106 | 125 | K | Boden (Schritt 5h): Die neuen Texturen (je 1024 × 11264, zwei Felder) liegen unkomprimiert im Grafikspeicher (etwa 2 × … | boden_farbe_hoehe.webp.import (compress/mode=0) |
| D107 | 126 | K | Grasteppich (Schritt 5i): Er folgt nicht der Jahreszeit (gehört zum Thema Jahreszeit und Nässe), wirft keinen Schatten … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D108 | 127 | K | Grasteppich (Schritt 5i): Auf Hoch ist er wegen der Grenze von 10 % Bilder/s licht (2,5 Büschel je m² beim … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D109 | 128 | K | Grasteppich (Schritt 5i): depth_draw_never schiebt ihn in den Durchsichtig-Durchgang (nach dem Undurchsichtigen, ohne … | gras.gdshader:19 |
| D110 | 129 | K | Grasteppich (Schritt 5i): Das Bild je Kachel ist RGBA-Float (130², 270 KB, Greybox und Probestadt 64 Kacheln ≈ 17 MB); … | Stadtansicht.Gras.cs:238 |
| D111 | 130 | K | Wege und Stadtboden (Schritt 5j): Die Wegeschicht rechnet mehr (4 m Rand je Kachel für den Abstand zur Erde, die … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D112 | 131 | K | Wege und Stadtboden (Schritt 5j): Die Bögen der Spurrillen gehen von der Richtung der Arme an der Kreuzung aus (gerade … | Stadtansicht.Spurrillen.cs:168 |
| D113 | 132 | K | Materialname „Ziegelmauer“ (Öfen bei Alchimist, Parfumeur, Wirt) hat laut materialarten.json die Art „keine“ (das … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D114 | 133 | K | Wetter (PR #195): Pfützen spiegeln nur die Farbe des Himmels (als Leuchten), keine Häuser; echte Spiegelungen (SSR) … | Keine SSR in game/scripts |
| D115 | 134 | K | Wetter (PR #195): Schnee legt sich auf alles, was nach oben zeigt – auch auf Marktstände, Karren und Fässer (Figuren … | Randeis gibt es inzwischen (Wasserarten.cs:66), Fahrspuren im Schnee nicht |
| D116 | 135 | G | Wetter (PR #195): oberflaeche.gdshader hat drei markierte Wetterzeilen (Include, Laub im Wind im vertex(), … | Merge-Hinweis von PR #195; zusammengeführt, die Zeilen stehen (oberflaeche.gdshader:452) |
| D117 | 136 | K | Modell-Texturen, Gruppe 3: Die Vorschaubilder in docs/modelle/ der neu erzeugten Umland- und Wassermodelle zeigen noch … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D118 | 137 | K | Modell-Texturen, Gruppe 3: Birkenrinde und Buche (Rinde hell, glatt) haben keine eigene Textur – die Buche zeigt die … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D119 | 138 | K | Modell-Texturen, Gruppe 3: Die Kaibohlen sind modelliert (33 cm) und tragen die Textur „Bretter“ (Bretter 15–30 cm): … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D120 | 139 | K | Modell-Texturen, Gruppe 3: modelle_normal_rauheit.webp ist mit 22 Schichten 19,4 MB groß (verlustfrei); bei weiteren … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D121 | 140 | K | Bauvorhaben der Stadt (PR #200): schlicht aus Quadern (Gerüst, Zaun, Holzstapel, Steinhaufen). Fertig zeigt nur der … | Stadtansicht.Stadtbau.cs:147 ff. |
| D122 | 141 | K | Nachtlichter, Modelle: Am Wachturm steht schon ein eiserner Feuerkorb mit Glut auf der Wehrplatte (Material „Glut“); … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D123 | 142 | K | Sonnenzeiten: Fest an der Uhr bleiben bewusst die Messe (messeUm, Spielregel) und die Fensteranteile im Wohnhaus (20–23 … | Stelle besteht: messeUm (src/Reichsgilde.Core/Kirche/Kirchenwesen.cs:88) |
| D124 | 143 | E | Nachtlichter, Einbau: Der Lichtschein am Boden kommt nur von den echten Lichtern nahe der Kamera (Hoch 8, Mittel 4); … | Lichtflecken für alle Lichter gebaut (PR #218): Stadtansicht.Lichtflecken.cs:6-9 |
| D125 | 144 | M | Nachtlichter, Einbau: Ein leeres Haus (Leerstand) bekommt keine Lichter. Die Feuerkörbe am Wachturm sind im Klicktest … | Kein Klicktest und keine Messung dazu gefunden |
| D126 | 145 | K | Nachtlichter, Einbau: Beim Wachwechsel (gerade Stunde) gehen die Nachtwächter neu am Wachhaus los und die Alten … | Stadtansicht.Nachtlichter.cs:486-489 |
| D127 | 146 | K | Asset-Kits: eigene Icons für die Requisiten (heute das Haus-Symbol), Billboard für sehr dichte Wälder (Fernfassung der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D128 | 147 | K | (von kern) Erbgut und 2D-Porträt: Haar- und Augenfarbe stehen doppelt (Person.Aussehen und die Farb-Gene im … | Porträt liest weiter Person.Aussehen, Figuren die Gene (HaarFarbe.cs:37) |
| D129 | 148 | K | (Feuer) In Hauptmenue.cs (Bereich Oberfläche) steht ein kleiner Haken für --feuertest (Feuertest.Angefordert, … | Hauptmenue.cs:85-94 |
| D130 | 149 | K | (Feuer) Das Flipbook „wild“ (Gebäudebrand) reicht oft bis an den oberen Bildrand und wirkt eher als lohende Masse als … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D131 | 150 | K | Nebel: Der Volumennebel (Morgendunst Hoch) misst seine Höhe ab y = 0, nicht ab dem Gelände (Godots FogVolume); auf … | Stelle besteht: FogVolume (game/scripts/Stadtansicht.Grafik.cs:23) |
| D132 | 151 | K | Nebel: Ob es einen Nebelmorgen gibt, hängt am Wetter um 4 Uhr (die Nacht wird nicht gespielt); der Abend- und … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D133 | 152 | K | Nebel: Nachts sieht man den Nebel an Land kaum (so dunkel wie die Wiese im Mondlicht, gewollt: nie heller als eine … | Stadtansicht.Bodennebel.cs:41 |
| D134 | 153 | K | Tropfkante: Der nasse Streifen liegt nur auf dem Gelände (boden.gdshaderinc). Wo die Traufe über die Steinplatte eines … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D135 | 154 | M | Tropfkante: Nahbilder mit --freiekamera=1 (flacher Blick, perspektivisch) nachholen, sobald die freie Kamera auf main … | Kein Klicktest und keine Messung dazu gefunden |
| D136 | 155 | K | (Feuer) Schornsteine kommen aus der Geometrie (SchornsteineSuchen, seit Regen 4 mit Schaft, Lage auf dem Dach und je … | Stelle besteht: SchornsteineSuchen (game/scripts/Stadtansicht.Feuer.cs:12) |
| D137 | 156 | K | (Feuer) Ein Werkstattbrand zeigt Flammen nur, wenn die Darstellung den Anstieg der Reparaturminuten sieht; nach dem … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D138 | 157 | M | (Feuer) Gebäudebrand neu (Branch phase5/feuer-gebaeudebrand): Nicht im Spiel gesehen (Außenstelle ohne Fenster): Die … | In Köln gesehen und nachgebessert (docs/bereiche/archiv/darstellung.md:4353-4377); Regen, alle Zoomstufen und Leistung sind nicht belegt |
| D139 | 158 | M | (Feuer) Nach dem Nutzerfeedback: Gebaut sind F2 (Eimer 2,3-fach, Abstand 1,7 m bleibt), F3 (Regen länger, schmaler, … | F1, F2, F3 und F5 gebaut, F1 gesehen (docs/bereiche/archiv/darstellung.md:4353-4362); für F2, F3 und F5 fehlt ein Bildnachweis |
| D140 | 159 | N | (Feuer) F4: Die Flipbooks flamme_{wild,fenster,dach}_leicht (Brennstoff wild 0,6-fach, fenster und dach 0,4-fach; … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D141 | 160 | K | (Feuer) Helfer der Löschkette sind echte Passanten (Passant.Eingezogen); nach der Kette geht ihr Plan weiter, sie … | Stelle besteht: Eingezogen (game/scripts/Stadtansicht.Brandumfeld.cs:121) |
| D142 | 161 | K | (Feuer) Modelle bekommen eigene Anker Anker_Fenster… und Anker_Dach… (das Spiel liest heute Geometrie); Wunsch an die … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D143 | 162 | K | (Feuer) Der Schein um die Flammen (lichtfleck.gdshader) liest die Tiefe der Szene: Wasser und andere durchsichtige … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D144 | 163 | M | SDFGI: Messung auf der RTX 4080 – Räume mit --givergleich=0,1,2,3 --givergleich-auch=wohnhaus,rathaus bei Tag … | Kein Klicktest und keine Messung dazu gefunden |
| D145 | 164 | K | SDFGI, Außenansicht (experimentell): Wohnhäuser, Baustellen, Abriss und sich änderndes Leuchten (Fensterlicht nachts) … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D146 | 165 | K | Wasser (Phase 3): Schmale Bäche (unter dem 2-m-Raster) liegen als Band knapp über dem gezeichneten Boden, ohne … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D147 | 166 | K | Wasser (Phase 3d): Vom Randeis brechen keine Stücke ab, die dann treiben; Schollen schieben sich am Pfeiler nicht … | Entscheidung W4: nicht bauen, Zeilen bleiben als bekannte Grenzen stehen (archiv/darstellung.md:4391) |
| D148 | 167 | K | Schollen 2: Aufschieben ist nur gezeichnet (die dünnere liegt angehoben und schräg auf der anderen, die Stoßkreise … | Entscheidung W4: Zeilen bleiben als bekannte Grenzen stehen (archiv/darstellung.md:4391) |
| D149 | 168 | K | Schollen 2: Verkeilte Schollen schaukeln weiter einzeln mit den Wellen (der Stau dämpft sie nicht); bei Sturm sieht man … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D150 | 169 | K | Schollen 2: Ein Bruchstück bricht nicht noch einmal (zweite Generation fehlt; es taucht unter Druck am Pfeiler unter). … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D151 | 170 | K | Schollen 2: Im Compatibility-Renderer (opengl3) kommt die Stelle der Scholle (bis gut 1.000 m) als 16-Bit-Zahl im … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D152 | 171 | K | Schollen 2: Der Prahm fährt zu einem wartenden Karren mit 8 m/s und setzt sich bei Mitfahrt auf dessen Stelle … | Stelle besteht: FaehrenBewegen (game/scripts/Stadtansicht.Wasser.Uebergaenge.cs:20) |
| D153 | 172 | M | SDFGI, Räume ab Stufe 2 und 3 (Sägehalle, Bauhütte, Laden, Laborturm, Duftpavillon, Saal, Skriptorium, Schatzkammer, … | Kein Klicktest und keine Messung dazu gefunden |
| D154 | 173 | K | SDFGI, Godot: Punkt- und Spotlichter kommen bei einer Zellhöhe unter 100 % in Kaskaden weit unter oder über der Höhe 0 … | Stelle besteht: cascade_aabb (game/scripts/Stadtansicht.GlobaleBeleuchtung.cs:48) |
| D155 | 174 | K | (Regen 4) Wände bleiben nur unter Traufe und Fensterbänken trockener und nur nahe der Kamera (Bild der Tropfkante, Zoom … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D156 | 175 | K | (Regen 4) Kosten: Bei Regen kostet die neue Nässe auf der T400 rund 1,7 ms GPU mehr als vorher (31,4 statt 29,7 ms bei … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D157 | 176 | M | (Regen 4) Nach der Nachbesserung neu messen (Köln, Zoom 30, Regen, Hoch und Mittel, vorher/nachher abwechselnd, nur bei … | Kein Klicktest und keine Messung dazu gefunden |
| D158 | 177 | D | (Regen 4) Feste Schornstein-Anker: Für Stadtpalais (zwei Schornsteine bei (−2,4 \| 15,8 \| −2,4) und (2,6 \| 15,8 \| −2,4), … | bleibt: D136 (Anker für Schornsteine); das alte Stadtpalais-Modell ist gelöscht: docs/bereiche/archiv/darstellung.md:4263 |
| D159 | 178 | E | (Regen 4) Der Feuerkorb auf dem Wachturm raucht nicht mehr als „Schornstein“ (Schaft 1,02 m, Eisenstange); er hat als … | Entschieden als F6: Feuerkorb brennt und raucht nur nachts: docs/bereiche/archiv/darstellung.md:4353 |
| D160 | 179 | K | (Regen 4) Unter Dächern ohne Deckung der Bibliothek (Vordach, offener Schuppen, Laube) fallen am Boden weiter … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D161 | 180 | K | (Regen 4) Tropfenflecken an Wänden sieht man nur bis etwa Zoom 30, die Rinnsale werden ab Zoom ≈ 50 schwächer und sind … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D162 | 181 | K | Fels-Material: Moos „im Schatten“ ist geschätzt (Nordseite, Höhlungen, Klüfte, unter Absätzen); der echte Schatten der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D163 | 183 | M | Eilen der Passanten: Der Clip „Eilen“ kommt nur noch bei Boten vor (ab 2,0 m/s × Beinfaktor); ob normale Figuren unter … | Kein Klicktest und keine Messung dazu gefunden |
| D164 | 184 | K | Karren am geschlossenen Stadttor (Karren.WartetAmTor, Umland): Der Zug fährt im Bild bis zum Halt am Platzrand und … | Stadtansicht.Karren.cs:432 behandelt nur den Rückweg |
| D165 | 185 | D | Marktplätze (31.10.2026): Vögel (SchwarmAnlegen, Bodenpunkte), die Nachtwache (Laternenstreife über _markt), Stadtbau … | bleibt: D167 (Vögel, Nachtwache und Stadtbauten kennen nur den ersten Markt) |
| D166 | 186 | K | Kartenwerkstatt: Die Vorschau zeigt Pflaster und Wege aller Plätze (Anhaengen hängt jeden an), Stände und Passanten … | Stelle besteht: Anhaengen (src/Reichsgilde.Core/Bauen/Karrennetz.cs:417) |
| D167 | 187 | K | (von Kern) Köln seit 31.10.2026: Die Plätze liegen an den Enden der Mauer und in Deutz, keiner mehr in der Mitte. Der … | Stadtansicht.Voegel.cs:88-98, Stadtansicht.Stadtbau.cs:68 |
| D168 | 188 | K | Passanten: Der Losgehversatz (bis 45 Spielminuten) kann länger sein als ein Aufenthalt; dann ist die Figur beim … | Stelle besteht: Weitergehen (game/scripts/Gehtempo.cs:91) |
| D169 | 189 | K | Passanten: Ein sehr kurzer Weg nach einem Anschluss mit großem Gegenversatz endet nicht ganz auf der Mitte … | Stelle besteht: Versatz (src/Reichsgilde.Core/Bauen/Felsboden.cs:28) |
| D170 | 190 | K | Passanten, Rechenzeit Köln zur vollen Stunde (11 Uhr): schlimmstes Einzelbild der Passanten noch 26 und 33 ms (zwei … | Stelle besteht: KnotenBei (game/scripts/Stadtansicht.Gassennetz.cs:63) |
| D171 | 191 | K | Passanten Markt v3: Auf dem Pflaster bleiben noch Überschneidungen Laufender (Greybox 10 Uhr im Mittel 19 je Minute, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D172 | 192 | K | Passanten Markt v3: Die meisten Marktbesuche des Kerns sind kurz (oft unter einer Pause), darum bummeln je 10 s nur … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D173 | 193 | K | Passanten Markt v3: Das Umschauen dreht den ganzen Körper (eigene Kopfdrehung hat das Skelett nicht als Bewegung) | Stadtansicht.Marktbummel.cs:547-553 (dreht den Blick des ganzen Körpers) |
| D174 | 194 | K | (von Kern) Nachbesserung nach der Prüfung vom 1.11.2026 (Branch phase5/gehtempo, Auftrag des Teamleiters; Einzelheiten … | Stelle besteht: MeterJeSpielminute (game/scripts/Gehtempo.cs:15) |
| D175 | 195 | O | (von Kern) Jahreszeiten mit Folgen (Datenversion 69, Stadtwirtschaft.Jahreszeiten, Spielbuch „Jahreszeiten“). Was die … | Oberfläche und Stadt nutzen FlussZugefroren nur im Hafentext (HafenAnzeige.cs:192); FestmarktJetzt, Besucherfaktor und Schlamm fragt game/ nirgends ab |
| D176 | 196 | K | (F8) Freie Kamera nah auf Hoch kosten 313 Felsstücke weiter etwa +2,5 ms (Spielkamera +1,0 ms, im Ziel). Weitere Hebel, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D177 | 197 | M | (Blitzbrand 3D) Bild- und Hörabnahme offen. Fenster, Dach, Tiefenkanten und Rauch bei Zoom 25/50/100 und Tag/Nacht … | Kein Klicktest und keine Messung dazu gefunden |
| D178 | 199 | K | (Fels R1) Der Übergang am Fuß ist bei kleinen Stücken dezent; den größten Gewinn gegen „hingestellt“ bringen große … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D179 | 200 | N | (Felsen R4, D5) wand_mittel_1 hat seit R7 (Commit 70598c41) 30° Fallen und Front-Neigung 0,22 statt 38° und 0,3. … | Stelle besteht: wand_mittel_1 (src/Reichsgilde.Core/Bauen/Felsfuellung.cs:157) |
| D180 | 201 | M | (Fels P2) Ungeprüft im Bild: Rahmen, Strg+D, Schieben mit den Pfeiltasten (auch gehalten), die Tasten 1–4 bei stehendem … | Stelle besteht: Geordnet (src/Reichsgilde.Core/Kartenwerkstatt/Kartenentwurf.Felsgruppen.cs:54) |
| D181 | 202 | E | (Fels R4) Die Formen mit offener Rückseite (Wände, Pfeilerbündel) stehen von hinten hohl, wenn kein Hang dahinter … | Rückseiten geschlossen seit R7 (Commit 70598c41, docs/bereiche/archiv/darstellung.md:2524), im Spiel aus vier Richtungen gesehen (Eintrag D183) |
| D182 | 203 | D | (Fels R4) Leistung der elf neuen Formen (bis 11.000 Dreiecke je Stück auf der feinen Stufe, Atlas 4096 × 2048 je zwei … | bleibt: D185 (Leistungsmessung des Felswand-Satzes, R6) |
| D183 | 204 | K | (Felsen R7) Sichtprüfung im Spiel gemacht (Vulkan, Pixel-Look, Greybox-Werkstatt, 09.11.2026): Rückseiten geschlossen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D184 | 205 | K | (Felsen R7) Die Rückseiten sind bewusst grob und fast senkrecht (die Tiefe T bleibt, oben ist die Wand dünn); aus … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D185 | 206 | M | (Felsen R6) Leistung des Felswand-Satzes messen: tools/klicktest/fels_messung.ps1 (Hoch/Ultra, Zoom 25/50/100, freie … | Kein Klicktest und keine Messung dazu gefunden |
| D186 | 207 | K | (von Darstellung, Ton) Die Rufarten „Hahn“ und „Gefluegel“ in KlangUmgebungModell.cs haben nur eine Seite (Pan), keinen … | KlangUmgebungModell.cs:407, 417 |
| D187 | 208 | K | (Restflächen) Neues Thema = Eintrag unter themen, Baukasten unter modelle und Gewichte unter erweiterung (ersetzt nur … | Keine Wäscheleine in game/daten/restflaechen.json |
| D188 | 209 | K | (Restflächen) Die Kartenwerkstatt zeigt die Füllung nicht; FuellungAufbauen(karte) baut ohne neues Würfeln neu, sobald … | Stelle besteht: FuellungAufbauen (game/scripts/Stadtansicht.Bauland.cs:16) |
| D189 | 210 | K | (Passanten) Köln 12 Uhr: Die Wege über die Marktfläche laufen jetzt über ein vorbereitetes Wegenetz (siehe „Marktwege … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D190 | 211 | K | (Zeichenaufrufe) Weiterer Hebel, noch nicht gebaut: die Flächen der Gebäudemodelle (13 bis 15 je Haus, in jeder Ansicht … | Stelle besteht: Fenster (src/Reichsgilde.Core/Bauen/Gelaendeform.cs:57) |
| D191 | 212 | K | (Zeichenaufrufe) Restflächen-Füllung bei 25 m: auf dem Grafik-PC 64 Aufrufe (Ziel 60), nicht angefasst; auf der NAS … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D192 | 213 | M | (Zeichenaufrufe) Die Bilder/s der NAS sind zum Vergleichen zu unruhig (Last durch andere Läufe, 40 bis 100 ms … | Kein Klicktest und keine Messung dazu gefunden |
| D193 | 214 | O | (Ladezeit, für den Ladebildschirm-Plan Teil 2; Köln, Vulkan RTX 2000 Ada, Rest nach „Köln lädt schneller“, je ungefähr … | Stelle besteht: WerkstattBauen (src/Reichsgilde.Core/Bauen/Bauwesen.Start.cs:15) |
| D194 | 215 | K | (Rasen) Im Spiel (Vulkan, NAS) angesehen: Gärten R6, R8, R28, Heuschober R25 (Sommer, Herbst, Winter) und Greybox … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D195 | 216 | K | (Rasen) Der Pfad läuft gerade vom Weg durch die Mitte und kann Beete und Zaunreihen kreuzen (er kennt die Teile nicht); … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D196 | 217 | K | (Rasen) Kirchhof hat Rasen, aber Köln hat keinen (keine Restfläche mit Nachbarart Kirche); in der Greybox auch nicht. … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D197 | 218 | K | (Werkstatt-Pinsel) Nach dem Strich bleiben in Köln und der Greybox noch einzelne Bilder über 33 ms (Rechenzeit über … | Stelle besteht: Auffrischen (game/scripts/Bildfilter.cs:27) |
| D198 | 219 | M | (Werkstatt-Pinsel) Ungeprüft: Die Pinselmessung misst headless nur die Rechenzeit; Grafikkarte, Hochladen der Bilder … | Stelle besteht: NetzAnschlussImRechteck (game/scripts/Stadtansicht.Kartenwerkstatt.Gelaende.cs:400) |
| D199 | 220 | G | (Probe Passanten Weg A) Nicht gemessen und nicht im Spiel angesehen (Außenstelle ohne Fenster): Bildzeit, GPU-Zeit und … | Probe ist abgelöst: Skelett-Passanten sind Standard (docs/STARTOPTIONEN.md:83), Shader übersetzt und gemessen (Eintrag D201) |
| D200 | 221 | G | (Probe Passanten Weg A) Leistung nach Runde 3 nicht neu gemessen (Außenstelle ohne Fenster): Die Reihe ist vorbereitet … | Probe ist abgelöst: Skelett-Passanten sind Standard (docs/STARTOPTIONEN.md:83); Messung bleibt in D3. Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365) |
| D201 | 222 | G | (Probe Passanten Weg A, Klicktest und Messung 08.11.2026, Köln Alter Markt, Vulkan RTX 2000 Ada, Hoch, Last der NAS … | Befund zum alten Probemodell. Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365) |
| D202 | 223 | G | (Probe Passanten Weg A) Offen am Modell: Völker nur gleichmäßig skaliert, keine eigenen Ork- und Ogerformen; Hände ohne … | Mängelliste des alten Probemodells passant_probe. Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365) |
| D203 | 224 | G | (Vollausbau Passanten) Offen: Körperform, Arme und Hände von Ork und Oger (Nutzer: noch klobig, Hände dünn; … | Körper von Ork und Oger des alten Modells: Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365); die Messung mit Fenster steht in D3 |
| D204 | 225 | G | (Probe Passanten Weg A) Kimodo (SOMA-RP) nicht gebraucht: Gehen, Stehen, Tragen, Reden, Sitzen und Arbeiten (Hacken, … | Werkzeugnotiz zur abgeschlossenen Probe, kein offener Punkt; Gangarten sind gebaut (darstellung.md, „Gangarten der Passanten“) |
| D205 | 226 | G | (Kirchen Köln) Ungeprüft im Spiel (kein Fenster, nur headless geladen: keine Fehler): Bild je Kirche mit Vulkan … | Köln hat nur noch den Dom, die Pfarrkirchen sind aus der Karte: leveldesign.md, „Köln: nur der Dom, in der Mitte“ (21.11.2026) |
| D206 | 227 | G | (Kirchen Köln) bericht meldet je Kirche 100–150 „deckungsgleiche Flächen“, fast alle verdeckte Deckflächen unter … | Köln hat nur noch den Dom: leveldesign.md, „Köln: nur der Dom, in der Mitte“ (21.11.2026) |
| D207 | 228 | G | (Kirchen Köln) Die Kirchen haben keinen Innenraum (nur außen); die Gläubigen der Messe gehen weiter in den Dom und die … | Köln hat nur noch den Dom: leveldesign.md, „Köln: nur der Dom, in der Mitte“ (21.11.2026) |
| D208 | 229 | M | (Köln, Paket 3) Ungeprüft (headless, kein Fenster): die neuen Bauten im Spiel mit Vulkan ansehen – Torburgen … | Kein Klicktest und keine Messung dazu gefunden |
| D209 | 230 | K | (Köln, Paket 3) Anker_Waage am Stapelhaus ist noch ungenutzt (für eine spätere Wiege-Bewegung oder einen Händler) | Kein Treffer „Anker_Waage“ in game/scripts |
| D210 | 231 | D | (von Kern, Hofstellen) Köln bekommt nach den neuen Restflächen am Hafen und in Deutz nur noch einen Steinmetzplatz und … | bleibt: L19 (Gewichte der Restflächen in Köln); freie Hofstellen gibt es nicht mehr |
| D211 | 232 | K | (Weganlegen) Nach dem Weg bleiben in Köln als größte Einzelbilder (Rechenzeit über Leerlauf, auf den Leerlauf einer … | Stelle besteht: Wasserplan (src/Reichsgilde.Core/Bauen/Gebaeudekatalog.cs:63) |
| D212 | 233 | K | (Weganlegen) Ein Gewässer, das ein neuer Weg quert, baut das Wasser weiter ganz neu (in Häppchen, aber alle Flächen des … | Stelle besteht: GelaendeObjekteNachziehen (game/scripts/Stadtansicht.Kartenwerkstatt.Gelaende.cs:343) |
| D213 | 234 | K | (von Kern) Kartenprüfung inkrementell (Branch phase5/pruefung-inkrementell, kern.md): Das lange Häppchen nach einem … | Stadtansicht.Kartenwerkstatt.Gelaende.cs:491 (_wsWegeNeu besteht) |
| D214 | 235 | M | (Relief) Sichtprüfung im Spiel steht aus (Vulkan, NAS): Der geänderte oberflaeche.gdshader (Relief-Schichten, Parallax … | Stelle besteht: rel_versatz (game/assets/shader/oberflaeche.gdshader:183) |
| D215 | 236 | N | (Relief) Niedrig zeigt weiter die einfache Struktur ohne Relief (Stufe 0 überspringt die Bibliothek ganz). Soll auch … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D216 | 237 | M | (Fels P4b) Ungeprüft im Bild (nur headless): Hang-Geist beim Ziehen und Stempeln (durchscheinendes Gitternetz über dem … | Kein Klicktest und keine Messung dazu gefunden |
| D217 | 238 | M | (Fels P5, von Kern) Ungeprüft im Bild (nur headless): Tafel-Abschnitt „Felsgruppe“ bei gewählten Stücken (Name, „Als … | Kein Klicktest und keine Messung dazu gefunden |
| D218 | 239 | M | (Fels P6) „Fläche füllen“: Vorschau nur als Ringe je Stück (keine Geister; alle Ringe in einem Netz), Bilder der Tafel … | Kein Klicktest und keine Messung dazu gefunden |
| D219 | 240 | D | (Fels P5) Messung des Plans (3000 Stücke, Zoom 100, höchstens 5 % langsamer) steht aus: Gruppen ändern die Darstellung … | bleibt: D223 (Bildzeit mit 3000 Felsstücken bei Zoom 100) |
| D220 | 241 | K | (Fels P4b) Der Geist wird bei mehr als 20.000 geänderten Rasterpunkten weggelassen; die Zahl „schwebend“ in der Tafel … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D221 | 242 | D | (Fels P4b) Der Hang-Geist beim Ziehen mit der Maus ist im Klicktest nicht im Bild gesehen (nur die Startoption … | bleibt: D216 (Hang-Geist beim Ziehen im Bild prüfen) |
| D222 | 243 | K | (Fels P4b) Die Messzeile „Hang-Vorschau beim Ziehen (40 große Wände mit Hang)“ zeigt nach dem Messlauf ein Bild mit … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D223 | 244 | M | (Fels P6) Bildzeit bei Zoom 100 mit Vulkan (3000 Stücke) nicht gemessen (--print-fps gibt im Klicktest nichts aus); … | Kein Klicktest und keine Messung dazu gefunden |
| D224 | 246 | G | (Karren, Teil d) Im Spiel nicht gesehen (Außenstelle ohne Fenster, nur headless): Räder (Drehrichtung, … | Tiere und Karren sind ersetzt, der Ochse ist weg, Klicktest Köln mit den neuen Karren gemacht: docs/bereiche/archiv/darstellung.md:4096. **Rest bleibt stehen.** |
| D225 | 247 | G | (Karren, Teil d) Zeichenaufrufe nicht messbar (headless ohne Renderer): Rechnung steht in der Entscheidung „Karren, … | Vergleich mit einem Stand, dessen Karren und Tiere ersetzt sind: docs/bereiche/archiv/darstellung.md:4051, 4096 |
| D226 | 248 | G | (Karren, Teil d) Esel und Stier nicht gebaut; „Fressen“ und die Stehen-Varianten spielt nur das Skelett (nah), gebacken … | Ochse entfernt (Commit de3080b97), Pferd neu (docs/bereiche/archiv/darstellung.md:4051), Eskorte sind Figuren (Stadtansicht.Begleitschutz.cs:57); die Ausweichspur steht in M15. **Rest bleibt stehen.** |
| D227 | 249 | K | (Karren, Teil d) Anhalten: Der Karren bremst im Bild nicht (feste Geschwindigkeit, halber Schritt am Halt); Vorschlag: … | Keine Bremsrampe in Gespannlauf.cs und Stadtansicht.Karren.cs |
| D228 | 250 | K | (von Kern) Karren.Fuhrmann (FuhrmannIn, Fuhrmann, Faehrt) und eine Ausnahme im Test „Katalog“ (karren/ statt … | Stelle besteht: Fuhrmann (src/Reichsgilde.Core/Wirtschaft/Fuhrmann.cs:7) |
| D229 | 251 | K | (Feuer) Brandschaden: Dächer und Wände anderer Modelle als Rathaus und Fachwerkhaus (Ziegel, Palast, Dom) und Brände in … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D230 | 252 | N | (Neubau-Probe) Glas im Haus des Gemeinen: Fensterglas war um 1400 teuer; einfache Häuser hatten eher Läden, geölte … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D231 | 253 | E | (Neubau-Probe) Einrichtung der Stufen 2 und 3 ist für die neuen Häuser noch zu bauen (je ein Knoten … | Knoten Einrichtung_Vorratskammer, _Stube, _Riegel, _Kueche, _Hund sowie Schmuck_Set in allen 32 Stuben gebaeude/neubau/wohnhaus_*_s2/s3_g*_innen.glb; Bibliothek als eigener Raum (…_bibliothek_innen.glb) |
| D232 | 254 | K | (Neubau-Probe, an Kern) Ausnahme im Test „Katalog: Modelle und Katalog passen zusammen“ für gebaeude/neubau/ (eine … | KartenformatTests.cs:85-86 |
| D233 | 255 | M | (Neubau-Probe) Nicht geprüft: Köln, steile Hänge (in der Probestadt nur der sanfte Osthang, dort steht das Haus auf dem … | Stelle besteht: wetter_flaechen (game/scripts/Stadtansicht.Wetter.cs:242) |
| D234 | 256 | K | (Neubau Paket 1) Schuppen und Laube sind nur Hülle: Der Bretterschuppen der Grundform 3 ist nicht begehbar und von … | tools/modelle/neubau/wohnhaus_mensch_s1.py:830 |
| D235 | 257 | K | (Neubau Paket 1) Grundform 4 „mit Hof bzw. Laube“ ist als Laube gebaut; einen umzäunten Hof gibt es nicht (auf dem … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D236 | 258 | K | (Neubau Paket 1) Grundform 3 gleicht innen der Grundform 1 (gespiegelt), außen im Hauskörper auch. Falls sie sich … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D237 | 259 | K | (Neubau Paket 1) Wappen der Grundform 4: Das Wappen der Grundform 4 hängt auf der Verbretterung des Laubengiebels statt … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D238 | 260 | M | (Neubau Paket 1) Nicht geprüft: die neuen Grundformen auf den schrägen Plätzen und in Köln, Messung der Zeichenaufrufe … | In Köln gesehen (docs/bereiche/archiv/darstellung.md:4211); schräge Plätze, Zeichenaufrufe und Familie an den Plätzen sind nicht belegt |
| D239 | 261 | K | Aufstehen: Redner, Kandidaten und Gewählter stehen noch nicht auf (Teil 2 bringt die Clips). Der Redner geht wie bisher … | Stadtansicht.Ratssitzung.cs:535 (Geste weiter von Hand) |
| D240 | 262 | K | Handheben ist weiter die Knochenpose aus GesteAnwenden (Teil 2 ersetzt sie durch Clips); Hände stehen bei kleinen … | Stadtansicht.Ratssitzung.cs:535 |
| D241 | 263 | K | Die Zuhörerbank ist aus Boxen gebaut, Nachrücker-Ratsherren auf den freien Stühlen 8 bis 12 fehlen; ein Modell mit … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D242 | 264 | K | Die 3D-Beschriftungen (Zahlen, Stimmen, Namen) sind weiter Schrift im Code (Welt, nicht Oberfläche), Farben dort nicht … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D243 | 265 | K | Die Szene hat noch keinen Ton (Glocke, Hammer, Stuhlrücken: Ton-PR); Ratsbuch und Spruchband brauchen die … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D244 | 266 | E | (Neubau Rathaus, Klicktest 5, 15.11.2026, NAS, Vulkan, Pixel-Look) Alle sieben Räume in Probestadt und Köln, … | Protokoll eines abgeschlossenen Klicktests (15.11.2026), nichts offen |
| D245 | 267 | K | (Neubau Rathaus, an sound) Treppe und Leiter benutzen die Blende des Hinausgehens und damit den Klang „Tür zu“; ein … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D246 | 268 | K | (Neubau Rathaus) Die Raumleiste unten rechts zeigt weiter alle Räume (auch die noch alten); ob sie im neuen Rathaus … | Raumleiste bleibt allgemein als Holzschild (docs/bereiche/archiv/oberflaeche.md:1229, 19.11.2026); eine Entscheidung eigens fürs Rathaus fehlt |
| D247 | 269 | E | (Neubau Rathaus) Außenumbau Köln: Die sieben Räume stehen in Köln mittig in der Kölner Hülle (koelner_rathaus.glb, 22 × … | Neue Kölner Rathaushülle eingebaut, Raumfenster passen im Klicktest: docs/bereiche/archiv/darstellung.md:4441 (13.12.2026). **Rest bleibt stehen.** |
| D248 | 270 | M | (Ruhe-Clips) Im Spiel nicht gesehen (Außenstelle, nur Blender-Bilder und headless): wie die neuen Stände im Gewimmel … | Kein Klicktest und keine Messung dazu gefunden |
| D249 | 271 | K | (Ruhe-Clips) Ein Clip je Datei: alle Männer einer Datei stehen gleich (nur Phase und Takt verschieden); Abwechslung … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D250 | 272 | K | (Baukasten) Die Farbpalette der VAT war schon vorher voll (127 von 128, „ÜBERGELAUFEN“ in Köln mit allen Völkern); das … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D251 | 273 | K | (Baukasten, Sitzen) Gebackenes Sitzen (VAT, draußen ab Zoom 43) zeigt den Formschlüssel nicht: Bei den Männern (Cotte, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D252 | 274 | K | (Baukasten) Rathaus-Betreten +7 ms (Runde 1, headless) nicht nachgemessen: Ein Messlauf allein war neben den Läufen der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D253 | 275 | K | (Baukasten, Sitzen) Der Oger sitzt mit weit vorgestreckten Beinen (Knie 153°, Füße bis gut 1 m vor dem Sitzpunkt), weil … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D254 | 276 | K | (Baukasten, Sitzen) VAT: Sitzen braucht als 5-s-Schleife 30 statt 10 Zeilen (+7,4 MB beim Laden, +27,7 MB mit allen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D255 | 277 | M | (Baukasten, Sitzen) Ratssitzung headless nur bis zur Ansage gestartet (die Sitzung selbst braucht einen Klick); … | Kein Klicktest und keine Messung dazu gefunden |
| D256 | 278 | M | (Arbeitsbewegungen) Hocker der kleinen Völker „für jetzt so lassen“ (Nutzer 14.11.2026, Variante a): Über der Schulter … | Kein Klicktest und keine Messung dazu gefunden |
| D257 | 279 | K | (Wasser, Strömungsfeld) Schaum am Ufer und an Pfeilern, Mündungslinien und Eisbrei treiben weiter linear mit der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D258 | 280 | K | (Ein Baukasten) Waffenrock der Torwache und die Mitra fehlen der Figur mit Passanten-Skelett (Teil gibt es nur im alten … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D259 | 281 | M | (Räume 3D) Nicht geprüft: das Bild im Spiel (Vulkan), Klicks auf Zimmertüren, Kartentisch und Lesepult, Klinke und … | Kein Klicktest und keine Messung dazu gefunden |
| D260 | 282 | K | (Neubau Stufe 2/3) Flügel (Grundform 2), Schuppen (3) und Erker (4) sind Hülle, nicht begehbar. | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D261 | 283 | K | (Neubau Stufe 2/3) Die Räume gibt es jetzt je Haus (&lt;datei>_&lt;raum>_innen); die Häuser der Stufe 1 in den Grundformen 2 … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D262 | 284 | M | (Stoff) Im Fenster ansehen (Nutzer): wie stark Rock und Schürze beim Gehen nachschwingen (FigurenLod.StoffSteife 2,5, … | Stelle besteht: StoffSteife (game/scripts/FigurenLod.cs:111) |
| D263 | 285 | M | (Stoff) Leistung nachmessen, wenn die NAS frei ist: Die Messung lief bei Last 20 auf vier Kernen (Bildzeit 37–130 ms … | Kein Klicktest und keine Messung dazu gefunden |
| D264 | 286 | K | (Stoff) Schuhspitzen stoßen durch den Saum, wo der Rock länger ist als das Bein hoch: kleine Völker auf niedrigem Sitz … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D265 | 287 | K | (Stoff) Die langen Gewänder der Männer (Cotte, Rock, Kutte) haben keine Ketten (Auftrag: Rock bzw. Kleid der Frauen); … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D266 | 288 | K | (Stoff) Die Zielformen „Sitzen\*“ der Frauenkleider (Nah_\*) sind jetzt leer (alle Verschiebungen null, nur die Namen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D267 | 289 | M | (Stoff) Die Feder im Spiel kennt die Sitzfläche nicht (Godots SpringBoneCollisionPlane3D ist unendlich und sperrte auch … | Stelle besteht: StoffSteife (game/scripts/FigurenLod.cs:111) |
| D268 | 290 | M | (Steinebenen) Nicht auf der GPU geprüft: der Shader (nur im Dummy-Renderer geparst), die Reihenfolge der Ebenen nach … | Häuser unter Vulkan gesehen (docs/bereiche/archiv/darstellung.md:3929, 3943); Brand am Dach und Flimmern beim Schwenken sind nicht belegt |
| D269 | 291 | K | (Steinebenen) Innenblätter ohne Steinwahl. K4 PavingStones142 (Pflaster, Böden) ist nirgends eingesetzt; passende … | Stelle besteht: PavingStones142 (game/scripts/Steinebenen.cs:28) |
| D270 | 292 | G | (Steinebenen) Auf main allein (nur Mensch S1) kostet das Array mehr Grafikspeicher als das eine Blatt (rund 208 statt … | Die Häuser der Kette sind da, keine Platzhalter-Ebenen mehr: Steinebenen.cs:51-55 |
| D271 | 293 | E | (Klappbrücke, Entwurf) Wartet auf Abnahme des Nutzers (Bilder unter C:/Reichsgilde_Austausch/klappbruecke/bilder/). … | Klappbrücke eingebaut: docs/bereiche/archiv/darstellung.md:3290, Stadtansicht.Klappbruecke.cs:231 |
| D272 | 294 | O | (Klappbrücke, von sound) Kettenrasseln, Knarren der Klappen und Zahnradklicken beim Öffnen und Schließen (Animationen … | Kein Klang der Brücke in game/scripts/Klang\*.cs und game/assets/audio |
| D273 | 295 | K | (Klappbrücke) Kettenglieder werden beim Öffnen mit gestreckt (Skalierung entlang der Kette: 3,4 bis 8,7 m); echte Kette … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D274 | 296 | E | (Klappbrücke Einbau) Rampe: Der Wasserplan gibt jedem Ufer heute nur wenig Rampe (Entwurf 2 m bei 1,4 m Höhe = 70 % … | Rampe 12 m je Ufer im Kern: src/Reichsgilde.Core/Bauen/Wasserplan.cs:22 |
| D275 | 297 | K | (Klappbrücke Einbau) Kartenwerkstatt und Vorschau (Stadtansicht.Kartenwerkstatt.Wasser.cs, Kartenbild) zeigen die … | Kein Klappbrücken-Aufruf in Stadtansicht.Kartenwerkstatt.Wasser.cs |
| D276 | 298 | M | (Klappbrücke Schranken) Das Warten der Passanten ist nur Anzeige: Eine Figur, die von außen auf die zu Schranke zugeht, … | Kein Klicktest und keine Messung dazu gefunden |
| D277 | 299 | E | (Klappbrücke Einbau) Die Stoffe der Brücke (Trim, Verdeckung) sind in Stadtansicht.Klappbruecke.cs verdrahtet; im … | Klappbrücke im Spiel aufgenommen, Tag und Abend: docs/bereiche/archiv/modelle.md:677 (Malerischer Rest, PR #584). **Rest bleibt stehen.** |
| D278 | 300 | M | (von Kern, 16.11.2026) Köln hat wieder zwei Pferche: Die Karte legt das Thema fest (neues Feld thema der Restfläche, … | Stelle besteht: FuellThemaWaehlen (game/scripts/Stadtansicht.Bodenstempel.cs:151) |
| D279 | 301 | K | (von Kern, 16.11.2026) Die Kapazitätsprüfung setzt jetzt auch Gebäude der Art „Wohnhaus“ (die Startwohnhäuser); … | Stadtansicht.Kartenwerkstatt.Flaechen.cs:380-390 |
| D280 | 302 | U | (Mensch-Nachtrag) Ungesehen im Spiel (nur Blender-Rechenvorschau, Godot --headless): Schiefer (Stufe 3) und Ziegel … | Häuser seitdem neu gebaut und gesehen; ob das blaue Glas und das schwebende Fenster noch auftreten, zeigt nur das Spiel |
| D281 | 303 | E | (Wohnhaus Zwerg) Nicht im Spiel gesehen: nur Blender-Rechenvorschau und Godot --headless (Import, Start, Log); … | Zwergenhäuser im Klicktest gesehen (Vulkan, 16 Häuser je Stufe): docs/bereiche/archiv/darstellung.md:3929 |
| D282 | 304 | D | (Wohnhaus Zwerg) Grafikspeicher: AO-Array der Häuser 6 statt 4 Ebenen, Innen-Arrays 6 statt 3 Ebenen; nicht auf der GPU … | bleibt: D295 (Grafikspeicher der Häuser-Arrays) |
| D283 | 305 | N | (Häuser-Feinschliff) Im Klicktest (Vulkan, Pixel-Look aus, 17.11.2026) gesehen: Behang in gedämpfter Hausfarbe mit Saum … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D284 | 306 | K | (Behang-Stoff) Die Stofftextur liegt im Objektraum, nicht auf dem Tuch: Schwingt der Behang seitlich (wenige … | Stelle besteht: baue_wandbehang (tools/modelle/neubau/wohnhaus_elb_s45_stube.py:268) |
| D285 | 307 | K | (Rathaus-Reste) Das erste Betreten des Rathauses je Sitzung kostet in Köln noch rund 0,5 s mehr als die weiteren: Das … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D286 | 308 | K | (Rathaus-Reste) Die Fensterblick-Probe läuft nur noch bei Starts mit Startoptionen; bei so einem Start kostet sie … | Stadtansicht.Rathausneubau.cs:125 |
| D287 | 309 | K | (Rathaus-Reste) Windeisen und Rahmen haben nur die Fenster des Rathauses innen; das Bleinetz außen (bleinetz.gdshader) … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D288 | 310 | K | (Rathaus-Reste) Alle Messungen liefen auf belasteter NAS (Last 5–20, Tests anderer Mitglieder); eine freie NAS gab es … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D289 | 312 | E | (Wohnhaus Elb, Probe Stufe 1) Nicht im Spiel gesehen: nur Blender-Rechenvorschau (Pixel-Look nachgebaut) und Godot … | Elbenhaus Stufe 1 im Klicktest gesehen und nachgebessert: docs/bereiche/archiv/darstellung.md:3552, 3943 |
| D290 | 313 | K | (Wohnhaus Elb, Stufe 1) Efeu liegt als Textur im Putzband, das 8 m waagerecht kachelt: drei Ranken je 8 m Wand, auch am … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D291 | 314 | E | (Wohnhaus Elb) Stufen 2 und 3 und die Räume (Hinterzimmer, Bibliothek) fehlen; dort steht das Haus der Menschen. … | Stufen 2 bis 5 der Elben samt Räumen vorhanden: gebaeude/neubau/wohnhaus_elb_s2_g1.glb, …_s3_g4_bibliothek_innen.glb; docs/bereiche/archiv/darstellung.md:3591; Grafikspeicher bleibt in D295 |
| D292 | 315 | K | (Wohnhaus Elb, Stufe 1) Prüfung 36 (Fahne frei vom Schlot im Bild der Stadtkamera) zeigt bei den Grundformen 1 und 3 im … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D293 | 316 | K | (Wohnhaus Mensch, Grundform 2) Die Laterne des Hauswächters hängt wie bei den Elben vor dem Türblatt (Straßenwand y … | Stelle besteht: baue_form24 (tools/modelle/neubau/wohnhaus_elb_s1.py:143) |
| D294 | 317 | G | (Wohnhaus Elb, Stufe 1) Blass im Pixel-Look (Einschätzung, nichts geändert): Das helle Fachwerk (Holz-Band im Mittel … | Nutzer hat am 18.11.2026 anders entschieden (Holz braun, dann heller): docs/bereiche/archiv/darstellung.md:3619, 3638 |
| D295 | 318 | M | (Wohnhaus Elb) Grafikspeicher: Häuser-Array 10 Ebenen, AO-Array 9, Innen-Arrays 9 und 8 Ebenen, nicht auf der GPU … | Kein Klicktest und keine Messung dazu gefunden |
| D296 | 319 | E | (Wohnhaus Elb, Stufe 2/3) Nicht im Spiel gesehen: nur Blender-Rechenvorschau (Pixel-Look nachgebaut) und Godot … | Elbenhäuser Stufe 2/3 im Klicktest gesehen: docs/bereiche/archiv/darstellung.md:3605, 3943. **Rest bleibt stehen.** |
| D297 | 320 | K | (Wohnhaus Mensch und Zwerg, Stufe 2/3) Noch wie vor dem Klicktest der Elben: Vordach ohne Dicke (Dachfläche und … | vordach_platte nur bei Elb und Halbling (wohnhaus_halbling_s23.py:51) |
| D298 | 321 | M | (Wohnhaus Elb, Stufe 2/3) Im Pixel-Look verliert der Schiefer seine Struktur und wird graubraun (Klicktest des … | Reine Bänder gebaut und nachgerechnet (building_trim.gdshaderinc:62), laut docs/bereiche/archiv/darstellung.md:3690 ff. „im Spiel nicht gesehen“ |
| D299 | 322 | K | (Wohnhaus Elb und Halbling, Stufe 1 Grundform 3; Häuser-Feinschliff 2) Blick ganz nach rechts: Die Rückwand unter der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D300 | 323 | N | (Wohnhaus Halbling, Stufe 3, Klicktest 19.11.2026) Der Treppengiebel sitzt nur am Giebel der Haustürseite, der hintere … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D301 | 324 | K | (Wohnhaus Halbling, Stufen 2 und 3) Hauswappen innen an der Stirn des Schlots über der Herdhaube (die Regel „hoch, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D302 | 325 | K | (Wohnhaus Halbling, Stufe 1) Prüfung 36 (Fahne frei vom Schlot im Stadtblick) bei Grundform 1 und 3 im Blick 315° … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D303 | 327 | E | (Halbling-Fix, zweiter Klicktest 19.11.2026) Im Spiel gesehen (Vulkan, Pixel-Look an und aus): Dach S2/S3 blau, … | Empfehlung umgesetzt, BAND_REIN auf allen Ebenen: building_trim.gdshaderinc:62, docs/bereiche/archiv/darstellung.md:3690. **Rest bleibt stehen.** |
| D304 | 328 | G | (Wohnhaus Zwerg, Stufe 1 Grundform 2) 12c: Feuerbett im Herd (Oberseite in 0,51 m unter Feuer_Herd) mit gebackener … | Als bekannter Befund hingenommen: docs/bereiche/archiv/darstellung.md:3929 (Zeile „Prüfung“) |
| D305 | 329 | K | (Wohnhaus Elb, Stufe 1) 12c nach dem Grundlicht unter der Galerie noch 13 Stellen: Balkenseiten unter der Galerie mit … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D306 | 330 | M | (3D-Gegenstände, Einbau) Kartentisch und Geldtruhe sind im Kontor eingebaut (Festlegungen des Nutzers vom 19.11.2026, … | Kein Klicktest und keine Messung dazu gefunden |
| D307 | 331 | K | (Häuser, Bau auf der NAS; Feinschliff 2, 20.11.2026) 14 Häuser (Mensch Stufe 1, Halbling Stufe 1 Grundform 2 und 4, … | Stelle besteht: REICHSGILDE_CYCLES (tools/modelle/neubau/eck_l.py:5) |
| D308 | 332 | K | (Wohnstuben, Blick beim Umschauen; Feinschliff 2, nur gerechnet, nicht geändert) Prüfung 38 sieht nur das Standardbild. … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D309 | 333 | N | (Wohnhaus Elb, Efeu; Nachbesserung 21.11.2026) In drei Häusern bleibt der Efeu spärlich, weil die Hülle schon an der … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D310 | 334 | K | (Wohnstuben Mensch und Zwerg, Stufe 2/3; Nachbesserung 21.11.2026) Das Holzband der Wohnstuben ist fast schwarz (Albedo … | Stelle besteht: innen_trim_s23 (game/scripts/Stadtansicht.Neubau.cs:149) |
| D311 | 336 | K | (Modulares Wohnhaussystem) Noch nicht gebaut: Schmalhaus 3 m für Kulissenzeilen (k_g3, Nutzer: 3 m nur dort; im Atlas … | hinterhaus nur im Bauskript (zeile_module.py:1448), kein Aufruf in game/scripts |
| D312 | 337 | N | (Modulares Wohnhaussystem, Modulprüfung mit Fenster-Varianten, 21.11.2026) Alle zwölf Sätze, je drei Variantenrunden … | Dreiecksgrenze offener Seiten nicht entschieden |
| D313 | 338 | N | (Modulares Wohnhaussystem, Ecken der Zeilen, 22.11.2026) Das fast schwarze Eckhaus auf den Bildern koeln_eck25 und … | Das Eckhaus ist ersetzt (archiv/darstellung.md:4287); die Frage zum Zwergenstein bleibt beim Nutzer |
| D314 | 339 | N | (Modulares Wohnhaussystem, Modulprüfung nach dem Fix, 21.11.2026) Der Grafik-PC hat die Befunde der ersten Prüfung im … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| D315 | 340 | M | (Modulares Wohnhaussystem) Nicht gemessen: Zeichenaufrufe und Bildzeit einer Stadt mit Zeilen gegen dieselbe Stadt ohne … | Kein Klicktest und keine Messung dazu gefunden |
| D316 | 341 | K | (Dom katholisch) Kein Katalogbild für dom_katholisch in der Palette der Kartenwerkstatt … | Kein dom_katholisch.png in game/assets/oberflaeche/katalog |
| D317 | 342 | D | (Dom katholisch) Modelle und Blätter des Doms sind nicht im Vorladen (Vorladen.cs), solange keine Karte ihn trägt; mit … | bleibt: D345 (Ladezeit beim Betreten messen); der Dom steht im Vorladen (Vorladen.cs:52) |
| D318 | 343 | K | (Dom katholisch) Der Bischof trägt keine Mitra (der Baukasten hat keine; Nutzer: eigener Auftrag). Vorgemerkt vom … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D319 | 344 | K | (Dom katholisch) Das Glas hat einen Farbton für alle Fenster; Bildfenster mit mehreren Farben wären eine Erweiterung … | butzenglas.gdshader:11 (eine Glasfarbe) |
| D320 | 345 | M | (Dom katholisch) Evangelische Einrichtung und Simultankirche sind im Spiel nur auf der Greybox (Glaubensfreiheit = … | Kein Klicktest und keine Messung dazu gefunden |
| D321 | 346 | M | (Dom katholisch) Brand am neuen Dom (--blitzschlag=Dom) nicht angesehen; die Stoffnamen sind die des Rathauses … | Kein Klicktest und keine Messung dazu gefunden |
| D322 | 347 | K | (Dom-Folge) Im Dom innen zeichnen sich im Pixel-Look die Mauerlagen als waagerechte Streifen ab (Blatt dom_innen_trim, … | dom_innen_trim fehlt in der Liste Stadtansicht.Rathausneubau.cs:1017 |
| D323 | 348 | O | (von Kern, Ahtnentum) Ein ahtnischer Stadtglaube ist jetzt möglich (Konfession.Altahtnisch/Neuahtnisch, … | Kein Treffer „Ahtnisch“ in Stadtansicht.Sonderbauten.cs und Stadtansicht.Domneubau.cs |
| D324 | 349 | K | (Karren selbst fahren) Kamera zum Karren (Knopf in der Fahrtafel, springt zum gewählten Karren) ist nicht gebaut: Es … | Stelle besteht: KarrenFahrtAnzeige (game/scripts/BetriebsVerwaltung.cs:99) |
| D325 | 350 | K | (Karren selbst fahren) Fahrt Betrieb → Betrieb zeigt der Karren auf dem Weg des Kerns … | Stadtansicht.Karrenfahrt.cs:12, 70 |
| D326 | 351 | U | (Karren selbst fahren) Die Karrenfahrt-Tafel erscheint im Klicktest teils in schmaler Fassung (Zustandsspalte bricht in … | Ursache laut Eintrag ungeklärt; im Code kein Hinweis gefunden |
| D327 | 352 | K | (Bodenflecke) Einwohnerhäuser und die alten Wohnhaus-Modelle (fachwerkhaus bis stadthof, nur noch mit --neubauprobe=0; … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D328 | 353 | K | (Bodenflecke) Der Vorplatz des Kölner Doms nutzt ein 512er-Bild über rund 40 m: aus der Nähe (Zoom 25) ist das Pflaster … | Stadtansicht.Bodenfleck.cs:90 |
| D329 | 354 | K | (Bodenflecke) Der gerechnete Fleck der Werkstätten deckt auf ebenem Grund das ganze Grundstück samt Zaunhof plus 1,8 m; … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D330 | 355 | M | (Bodenflecke) Schlussmessung auf dem Grafik-PC steht aus (NAS: kein Unterschied über dem Rauschen). | Kein Klicktest und keine Messung dazu gefunden |
| D331 | 356 | K | (Häuserzeilen PR 5) Die Häuser der Zeilen lassen sich nicht betreten (wie die Einwohnerhäuser vorher; anklicken geht … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D332 | 357 | E | (Häuserzeilen PR 5) Kulissen auf Resten unter 4 m (3 m nach dem Anschneiden) bleiben leer, es gibt kein 3-m-Modul … | Schmalhaus 3 m gebaut: Zeilenbelegung.cs:92-96, Fuellhaeuser.cs:22. **Rest bleibt stehen.** |
| D333 | 358 | K | (--laden) Ein Spielstand, der sich nicht laden lässt (alte Version), schreibt nur eine Zeile ins Protokoll und startet … | Stelle besteht: SimulationAufbauen (game/scripts/Hauptszene.cs:305) |
| D334 | 359 | E | (Häuserzeilen, Klicktest 03.12.2026) Hanglagen in Köln nicht abschließend geprüft (in den gewählten Ansichten war das … | Bauland in der Mauer trägt Gras und Gärten: Stadtansicht.Bauland.cs:16, docs/bereiche/archiv/darstellung.md:4233. **Rest bleibt stehen.** |
| D335 | 360 | E | (von kern) Text der Prüfhilfe --zeilenbau bei zu wenig Geld: „Der Abriss kostet 600 Gulden, zusammen mit dem Bau 600“ – … | Text nennt Bau und Abriss einzeln: src/Reichsgilde.Core/Bauen/Bauwesen.cs:393-397 |
| D336 | 361 | M | (Stadtpalais s4 / Stadthof s5) Klicktest am Grafik-PC steht aus (Außen, Innenräume, Gerüst und Leerstand, Brand, Pixel … | Stelle besteht: Anker_Schornstein (game/scripts/Stadtansicht.Feuer.cs:13) |
| D337 | 362 | M | (von modelle) Die Raummodule der Menschen im Stadtpalais und Stadthof (Hinterzimmer, Bibliothek) sind im Bericht des … | Stelle besteht: hinterzimmer_s23 (tools/modelle/neubau/wohnhaus_mensch_messen.py:188) |
| D338 | 363 | K | (Stadtpalais s4 / Stadthof s5) Mit --neubauprobe=0 fehlen Hinterzimmer und Bibliothek (Neubau-Räume hängen am Schalter) … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D339 | 364 | N | Skripte tools/modelle/stadtpalais.py und stadthof.py (Bau der gelöschten alten Modelle) und die Bilder … | Dateien bestehen: tools/modelle/stadtpalais.py, stadthof.py, docs/modelle/stadtpalais\*.png |
| D340 | 366 | M | (Füllhäuser) Im Godot-Fenster nicht gesehen (NAS, kein Klicktest, Auftrag): Bilder bei Zoom 25, 50, 100 (Pixel 2 und 3, … | Stelle besteht: AOLightAffect (game/scripts/Stadtansicht.Modelle.cs:346) |
| D341 | 367 | M | (L-Eckhaus) Im Godot-Fenster nicht gesehen: Lage des Rahmens (Kreuzung links, Hauptstraße vorn; gedreht bei Querweg … | Stelle besteht: Stadtfronten (src/Reichsgilde.Core/Bauen/Bauwesen.Zeilen.cs:93) |
| D342 | 368 | M | (Köln P3a, Mauer) Klicktest der NAS für die Nachbesserung v2 offen (dasselbe nas_klicktest_p3a.sh, Paket … | Kein Klicktest und keine Messung dazu gefunden |
| D343 | 369 | K | Trim-Sheets aus trimsheet.Blatt.speichere vor dem 12.12.2026 (Albedo linear abgelegt, Entscheidung „Köln P3a … … | Stelle besteht: innen_trim (game/scripts/Stadtansicht.Neubau.cs:148) |
| D344 | 370 | K | (Köln P3a, Mauer) Die Deutzer Mauer nimmt das allgemeine stadtmauer.glb (alle Karten) und bleibt bei der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D345 | 371 | M | (von Leveldesign, Paket 3 der Dome, 12.12.2026) Die Greybox trägt dom_katholisch jetzt selbst (Fläche 20 × 38 m, Mitte … | Stelle besteht: dom_katholisch (game/scripts/Stadtansicht.Blitzbrand.cs:405) |
| D346 | 372 | K | (Haar H3) Der Bart folgt den Gesichtsreglern des Editors nicht (Haut-Korrektur nur für die Mimik gebaut); Hautshader … | Stelle besteht: hautfarbe_v2 (game/daten/editor_koepfe.json:3) |
| D347 | 374 | M | (Kölner Dom innen, Klicktest 14.12.2026 gemacht; Bilder Austausch\dom_innen_einbau\klicktest\beste) Gesehen und gut: … | Kein Klicktest und keine Messung dazu gefunden |
| D348 | 375 | M | (Kölner Dom innen) Parallax der Relieftafeln läuft über das Standardmaterial (HeightmapScale 4,5 = 45 mm, … | Stelle besteht: HeightmapScale (game/scripts/Stadtansicht.Domkoeln.cs:288) |
| D349 | 376 | M | (Kölner Dom innen) Die Halle läuft im Pixel-Look wie alle Standardmaterialien über den Vollbild-Pass; die Pixel-Mip des … | Stelle besteht: pixel_look (game/scripts/Stadtansicht.Klappbruecke.cs:96) |
| D350 | 377 | E | (Kölner Dom innen) 17 Möbel + Halle: Dreiecke gesamt etwa 66.000 (Astra: katholisch 66.284, evangelisch 65.032, … | Gemessen: Hoch 446–449 Aufrufe, GPU 5,6 ms, 60 Bilder/s: docs/bereiche/archiv/darstellung.md:4569 |
| D351 | 378 | N | (Kölner Dom innen, Lizenz und Lore) WELT.md: Absatz „Im Innern“ aus dem Konzept (Vorschlag, Nutzer DI-4: im PR … | docs/WELT.md:72 (Absatz steht, Freigabe des Nutzers nicht belegt) |
| D352 | 379 | K | (Gelände, N4-Klicktest 16.12.2026) Die Prüffigur am Hofsaum (Hirte, hof_saum_figur) meldet sich im Log, ist im Bild … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D353 | 381 | O | Passanten, Körper Stufe 20. In der Nahsicht Halslinie, kantige Achselschatten und Hosensaum besonders bei Zwergen und … | Hals und Achsel sind bearbeitet (HN-6, Schritt 3h); Zwerge und Halblinge sind noch nicht freigeschaltet (D359) |
| D354 | 382 | K | Vor den Arbeitsclips die Achselform bei nach vorn und unten gerichtetem Arm prüfen. Ab etwa 32° Vorschwung lässt sie … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D355 | 383 | G | Die drei Gangarten je Körper sind unter „Gangarten der Passanten“ beschrieben. | Nur ein Verweis auf eine Entscheidung, kein offener Punkt |
| D356 | 384 | E | Für später sind je Volk und Geschlecht drei Gangarten vorgemerkt. | Drei Gangarten je Körper gebaut: darstellung.md, „Gangarten der Passanten“ |
| D357 | 385 | K | (Kollision W-2) Handkarren am Greybox-Markt: Passanten geraten an der Naht zwischen Wagen und Deichsel 0,4–0,5 m in den … | Marktflaeche.cs:88 |
| D358 | 386 | O | (FPS) Etwa 2 s Standbild kurz nach dem Ladebild (Köln): Die Zeit liegt in der Arbeit der Knoten außerhalb aller … | Keine Behebung in der Historie bis a94f23d1; „Ruckeln bei der Platzwahl“ (21.12.) war eine andere Ursache |
| D359 | 387 | O | (Stadttracht G-1) Freigeschaltet sind die Menschen, der Elb (e_m1, nur freier Kopf) und die Halblingin (h_w1). Es … | Kein schnitt_\*.json für e_w1, h_m1, z_m1, z_w1 in game/daten |
| D360 | 388 | O | (Stadttracht G-1) Nächster Schritt beim Elb: Gugel mit zwei gesäumten Ohrdurchlässen (N2-2). Bis dahin bleiben Elben … | Entscheidung „Stadttracht, Elb und Halblingin im Spiel“: Elb nur freier Kopf |
| D361 | 389 | K | (Stadttracht G-1) Die Frisuren em03, em07 und em09 stehen in der Ruhelage mit Karten im Rumpf und bleiben am … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D362 | 390 | O | (Stadttracht G-1) Nicht freigeschaltete Körper (e_w1, h_m1, Zwerge) zeigen bei freiem Kopf nah weiter die Wäsche (N2-6) … | Kein schnitt_\*.json für e_w1, h_m1, z_m1, z_w1 in game/daten |
| D363 | 391 | K | (Stadttracht G-1) Offene Formfehler: Mulde im Leinen auf der Schulter von m_w1, kleine helle Kerbe an der Innenkante … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D364 | 392 | O | (Stadttracht G-1) Haar der Halblingin unter der Haube (Nutzer N2-9): kurzes verschwindet ganz, langes und Zöpfe kommen … | Entscheidung „Stadttracht, Elb und Halblingin im Spiel“: Haube nur mit hw02, hw05, hw07 |
| D365 | 393 | O | (Köpfe in Räumen) Das Arbeitsmodell hat keine Ohren. Bei kurzem Haar ist die Schläfe drinnen glatte Haut. Das löst sich … | Arbeitsmodell figuren/probe/passant_probe\*.glb ist noch im Einsatz; N2-12, Nutzer 23.12.2026 |
| D366 | 394 | O | (Barett) Neu modellieren mit eigener gemalter Textur: weicher Wollfilz oder Samt mit Falten, leicht hängende Krempe, … | FigurenBaukasten.BarettFertig steht noch auf falsch (Entscheidung N2-11) |
| D367 | 395 | K | (Stadtköpfe, Haaransatz) Ganz nah bleiben bei der Elbin mit hochgestecktem Haar feine helle Schlitze zwischen den … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D368 | 396 | K | (VS-6) Ratsherren und Kandidaten hinken auf der Straße und tragen Klappe bzw. Verband; eigener Schritt nach diesem PR | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| D369 | 397 | O | (Versehrungen VS-1, nächster Schritt) Hinken auf der Straße: Im normalen Spiel ist der Hinkgang noch nirgends zu sehen, … | Entscheidung VS-1, „Noch nicht gebaut“: Hinken im normalen Spiel noch nirgends |
| D370 | 398 | M | (Versehrungen VS-1) Oberhäupter auf der Zuhörerbank der Ratssitzung bekommen Klappe und Verband seit Abnahme 6 (sie … | Kein Klicktest und keine Messung dazu gefunden |
| D371 | 399 | K | (Versehrungen VS-1, Ausbau) Hinkgang: Die gebackene Stufe (VAT) des Arbeitsmodells zeigt noch den gesunden Gang; andere … | Hinkgang.cs, Stadtansicht.Versehrung.cs:349 |
| D372 | 400 | K | (Versehrungen VS-1, Ausbau) Augenklappe: Elben, Zwerge, Halblinge, Orks und Oger (Porträtköpfe, gemalte Bilder), Frauen … | Versehrungsanbau.cs:82, KopfVorschau.Versehrung.cs:9 |
| D373 | 401 | M | (von Modelle, Halslänge 22.12.2026) In figuren/koerper/z_w1.glb und h_w1.glb sitzt der Kopf 18,5 mm bzw. 25,6 mm tiefer … | Stadtansicht.Koerper.cs:14, 16 (1,283 und 1,046) |
| D374 | 402 | O | (Schmied Stufe 2) Feine Inneneinrichtung als eigener Schritt (Nutzer 22.12.2026): Requisiten, Bücher am Lese- und … | Entscheidung „Schmied, Schmiede Stufe 2“: nur grobe Einrichtung |
| D375 | 403 | M | (API-Befunde 22.12.2026) Klicktest am PC steht aus, alles bisher nur im Code belegt und gebaut: - Innenansicht: … | Stelle besteht: ObjectDisposedException (game/scripts/Stadtansicht.GlobaleBeleuchtung.cs:222) |
| D376 | 430 | O | (API-Befunde) Umzug des Spielers: Die alten Räume unter der Stadt (Kontor) werden nur einmal um die alte Hausmitte … | Stadtansicht.Raeume.cs:142 rechnet mit der aktuellen Mitte |
| D377 | 431 | M | (API-Befunde) flamme_\*.json stehen nicht im include_filter der export_presets.cfg; ob all_resources sie mitnimmt, ist … | include_filter in game/export_presets.cfg:9 nennt nur assets/texturen/feuer/\*.f3d.gz |
| D378 | 432 | K | (API-Befunde) Ergrauen: Der Vergleichstext der Raumfiguren (Stadtansicht.Neubau.cs in NeubauInnenBeleben, … | GrauAb kommt in Stadtansicht.Neubau.cs und Stadtansicht.Raeume.cs nicht vor |
| D379 | 433 | U | (API-Befunde) Verdacht, nicht nachgestellt: Die Trittflächen abgerissener oder anders großer Häuser bleiben in … | Laut Eintrag nur Verdacht; _fundamente ohne Austragen gefunden (Stadtansicht.Gelaende.cs:95) |
| D380 | 434 | M | (Verstärkte Eichentür) Noch ohne Bild: Dieb und Wirt (1,054 in der Breite gestreckt), Schmied Stufe 2. Symbol der … | Kein Klicktest und keine Messung dazu gefunden |
| D381 | 435 | K | (Bogentor, ET-5) Schmied Stufe 3 (altes Außenmodell gebaeude/schmied.glb): Das große Tor steckt im Netz Haus (Stoffe … | Stelle besteht: Haustuer (game/scripts/Eichentuer.cs:42) |
| D382 | 436 | K | (Verstärkte Eichentür, Symbol) einrichtung_eisentuer.png zeigt noch die alte Eisentür und muss eine verstärkte … | einrichtung_eisentuer.png unverändert; neues Symbol nach dem Stil vom 23.12.2026 nicht mehr im Holzschnitt |

### Kern

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| K1 | 17 | K | (5) Bauen im Umland (Höfe und Gärten an Vorkommen) und in Köln (die Kölner Karte hat noch keine Wohnhausplätze); … | Bauwesen.cs:502 („Im Umland wird nicht gebaut“) |
| K2 | 18 | O | (6) Multiplayer, Zuschauer-Modus | Hauptszene.cs:1259 nennt den Zuschauer-Modus nur als „später“; kein Netzwerkcode in game/scripts |
| K3 | 19 | N | (Nutzer) Pausenregeln im Multiplayer | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K4 | 20 | K | (–) Sporadisches Leck beim Beenden im Rauchtest finden: „10 ObjectDB instances leaked“ und „10 RID allocations of type … | .github/workflows/build.yml:282-296 (Wiederholung bei „leaked“ besteht noch) |
| K5 | 21 | G | (Fels P6) Optional aus dem Plan nicht gebaut: Knopf „steil wird Fels“ (einmaliger Malbefehl) und felsen … | Nutzer 09.12.2026, D10 „Nicht gebaut“: docs/bereiche/archiv/darstellung.md:4334 |
| K6 | 22 | U | (von Infra) Zum Leck beim Beenden, Befund vom 16.10.2026: Einmal kam statt des Lecks ein Absturz (Rückgabewert 139, „36 … | Absturz beim Start behoben (GC, PR #683, infra.md); ob der eine Absturz beim Beenden dieselbe Ursache hatte, ist nicht belegt |
| K7 | 23 | K | (–) Unfälle und Laune im Umland (Grube, Steinbruch …) und in Betrieben ohne Ware – bisher nur in Werkstätten mit Ware … | Werkstattwesen.cs:206, 228-231 (ohne Umland) |
| K8 | 24 | K | (Nutzer) Ohne Karte (messen 30 20, Köln) baut die KI nicht, und seit Datenversion 40 gibt es dort keine Werkstatt mehr … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K9 | 25 | G | Umlandmodelle sind größer als ihre Fläche im Katalog (Grube, Holzschlag, Steinbruch, Klosterhof 22 × 18 statt 16 × 14 … | Kern hat entschieden, die Fläche bleibt (steht in L3) |
| K10 | 26 | N | (Nutzer, Balancing) Z6 (Statut C +15–25 %) ist verfehlt, schon vor PR #177 (+2 %, jetzt 0 %): Bei den Warenwerten … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K11 | 27 | D | (Balancing) Statisch (Startpreise) noch außerhalb ±15 %, simuliert im Band: Gardist −34 bis −39 % (die Rechnung kennt … | bleibt: K15 (dieselbe Tabelle aus der jüngeren Messung 6) |
| K12 | 28 | K | (Balancing) Einrichtung über 5 Jahren, nicht Teil der Entscheidung zu PR #177: Rechenbretter 8 J., Lederhandschuhe von … | game/daten/wirtschaft.json:1238 ff. |
| K13 | 29 | K | (Balancing) Im Bericht misst „Einrichtung simuliert“ seit dem Einrichtungskauf der KI nur den Vorsprung durch den … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K14 | 30 | K | (Schiffshandel) Die KI handelt nur über den Markt; Ware aus eigenen Lagern verschiffen (Hinfracht) bzw. Rohstoffe für … | KiRivale.Schiffe.cs:8 |
| K15 | 31 | K | (Balancing) Statisch (Startpreise) außerhalb ±15 %, simuliert im Band: Dieb +19 / +31 / +31 % (die Rechnung kennt Fang … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K16 | 32 | E | (Plan des Nutzers, 27.10.2026; später mit Designfragen und Messung) Dom als Amt, Kirchen begrenzt: Der Stadt-Dom wird … | Domprediger, Reiter im Rathaus und Bewerbung der KI gebaut: Domamt.cs, RatAnzeige.Dom.cs:38, KiRivale.cs:1787. **Rest bleibt stehen.** |
| K17 | 33 | N | Der Start mit Anfängern drückt die ersten Jahre: Schmied mit einem Betrieb nach 5 Jahren 4.990 statt 6.833 Gulden, nach … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K18 | 34 | K | Dolch statt Rapier (PR #232): Der Parfumeur liegt die ersten Jahre unter dem alten Stand (nach 5 Jahren 4.013 statt … | Hängt an KI2 (Lagerschutz der KI) |
| K19 | 35 | K | (Balancing) Stadtkasse unter dem Ziel aus Balancing 2 („0 bis leicht im Plus“): Mittel aller Jahre Greybox −830, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K20 | 36 | N | (Balancing) Elben verlieren im Mittel aller Berufe etwa 5 % gegen Menschen (Familie und Volk −8 %, Talente +4 %; … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K21 | 37 | U | (Balancing) Halbling-Dieb und Zwerg-Geldleiher bleiben weit vor dem Menschen (Völkerboni ±3 %, 20 Jahre, 30 Startwerte: … | Zahlen von vor „Dieb und Geldleiher gebremst“ (PR #585, archiv/kern.md:1797); ob der Abstand blieb, ist nicht gemessen |
| K22 | 38 | O | (Mehrspieler) Partieaufbau für mehrere Menschen: NeuePartie kennt genau einen Menschen, der Spielstand merkt sich ein … | Speicherstand.cs:45 kennt ein Spielerkonto |
| K23 | 39 | O | (Mehrspieler) Reihenfolge aus Dictionary/HashSet nach Remove und Laden durchsehen (Bewerbungen im Rat, Karrenladung und … | Weitere Remove-Stellen z. B. Stadtrat.cs:584, 631, 649 |
| K24 | 40 | E | (Nutzer, Mehrspieler) Ob der neue CI-Job „Gleichheit Linux/Windows“ Pflichtprüfung für main wird (Schutzregel). | Gleichheit ist eine der 4 Pflichtprüfungen: CLAUDE.md:42, .claude/teamleiter.md:61 |
| K25 | 41 | O | (Mehrspieler M3) Was heute außer Befehlen den Zustand ändert, muss zu Befehlen im Zugtakt werden, sonst bleibt das … | src/Reichsgilde.Core/Mehrspieler/Befehlsprotokoll.cs:19 (Feld Luecke) |
| K26 | 42 | K | (Erbgut) Angeborene Züge und Erbgut hängen nicht zusammen (Stark ohne Muskelkraft, Schön ohne Gesicht). Empfehlung: … | game/daten/wirtschaft.json:1979 |
| K27 | 43 | K | Ein Betrieb, dessen Platz am selben Knoten des Karrennetzes hängt wie der Markt, bekommt die feste Fahrzeit statt der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K28 | 44 | K | (Gelände) Höhenkarten: Am Rand des Bildes entsteht eine Kante, wenn das Gelände daneben anders hoch liegt (Punkte … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K29 | 45 | K | (–) Die Ersparnis eines Wegausbaus (Stadtwirtschaft.GesparteMinuten) rechnet wie das Spiel in ganzen Minuten; bei … | Stelle besteht: GesparteMinuten (src/Reichsgilde.Core/Bauen/Wegebau.cs:471) |
| K30 | 46 | K | (–) Ohne Weg zum Markt gilt die feste Fahrzeit (30 / 120) und ist dann schneller als für einen verbundenen Nachbarn. … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K31 | 47 | N | (–) Köln, Umland: Die Umlandbetriebe der KI-Häuser fahren mit dem Ochsenkarren im Median 263 Minuten (main 116), stehen … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K32 | 48 | G | Blitzschlag, später: Die übrigen Kirchen der Stadt (Sonderbauten wie die romanischen Kirchen in Köln) brennen weiter … | Dom, Kirche und Rathaus brennen im Kern (docs/bereiche/archiv/kern.md:1659); weitere Kirchen stehen in keiner Karte mehr (leveldesign.md, 21.11.2026) |
| K33 | 49 | K | (Balancing, Sitzplätze) Seit Datenversion 67 wollen 9–15 % mehr Gäste in die Schänken (bewirtet, ohne Ware, ausgefallen … | Gastwirtschaft.cs:90 (Einwohner-Grenze greift nie) |
| K34 | 50 | N | (Balancing, Jahreszeiten) Der Wirt mit einem Betrieb verliert mit den Jahreszeiten nach dem Schiffsverkehr noch 4–7 % … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K35 | 51 | K | (Balancing, Jahreszeiten) Ausbau in der Greybox: ein Bankrott in 80 Partien mit Jahreszeiten (mit dem Schiffsverkehr, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K36 | 52 | K | (Designfrage, aus der Prüfung des Schiffsverkehrs) Mit dem Schiffsverkehr bekommt das erste Haus in der festen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K37 | 53 | N | (Designfrage) Soll auch der Verwalter des Spielers im späten Herbst Wintervorrat anlegen (heute nur die KI)? … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K38 | 54 | K | (Hafen ruht) Schmied in der Greybox −9 % gegenüber Schiffshandel (Köln im Ziel); ggf. Landhandel-Nachfrage der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K39 | 55 | K | (Raster-Bauzonen, an Oberfläche/Darstellung) Kartenwerkstatt: Knopf „Bauzonen berechnen“ … | Stelle besteht: BauzonenAusRaster (src/Reichsgilde.Core/Kartenwerkstatt/EntwurfTeile.cs:296) |
| K40 | 56 | K | (Raster-Bauzonen) Wird eine berechnete Zone in der Werkstatt von Hand verändert, bleibt sie „berechnet“ und fällt bei … | Berechnet wird nirgends zurückgesetzt (EntwurfTeile.cs:297) |
| K41 | 57 | K | (Raster-Bauzonen) Die Messstadt hat ihre vier Vorstadt-Zonen noch von Hand (Messkarte, bewusst); Kern und Mauerring … | Messstadt.cs:20 (bewusst so) |
| K42 | 58 | N | (Raster-Bauzonen, Designfrage) Restflächen „klein“ unter 24 Feldern, in die ein Gebäude passt (z. B. 20 Felder = 4 × 5 … | Rasterbauzonen.cs:48 |
| K43 | 59 | K | (Testzeit) Pruefe.Wahr/Pruefe.Gleich mit Meldung als Funktion (Überladung in Program.cs), damit Meldungen in Schleifen … | Stelle besteht: Gleich (src/Reichsgilde.Core/Bauen/Bodenpinsel.cs:128) |
| K44 | 60 | E | (Testzeit) BlitzSprungZeitTests vergleicht die Sprungminute mit derselben Formel (WurfMinute), die der Kern benutzt: … | Feste Zahlen im Test (45, 53, 60, 113, 180): tests/Reichsgilde.Core.Tests/BrandsprungSpaeterTests.cs:18-22 |
| K45 | 61 | K | (Lebensweise) Ein Erbe oder Ehepartner, der diese Rolle verliert (neues Testament, Witwer nach dem Erbfall), behält … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K46 | 62 | N | (Balancing, Völkerboni ±3 %) Der Tischler fällt mit ±3 % knapp aus dem Band (−15,7 % nach 20 Jahren, vorher −11,4 %; … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K47 | 63 | K | (Stress) „Preise verfallen“ misst den Preisfaktor der eigenen Werkstattware am Jahresende gegen eine feste Schwelle … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K48 | 64 | K | (Geheimnisse) Ein Ehebruch ist abstrakt (Entscheidung des Nutzers): keine zweite Person, keine Kinder daraus. Mit einer … | Geheimniswesen.Entstehen.cs:49 |
| K49 | 65 | K | (Geheimnisse) Schulden entstehen fast nur bei Ratsherren (von Hand gewürfelt): Ein KI-Oberhaupt hat am Jahresende so … | Geheimniswesen.Entstehen.cs:111-115 |
| K50 | 66 | K | (Geheimnisse) Ein Mord entsteht nur, wenn das Opfer an der Krankheit stirbt, die ein Anschlag (Krötenschleim der … | Geheimniswesen.Entstehen.cs:85 |
| K51 | 67 | K | (Kartenprüfung) Nach Gelände-, Boden- und Felsstrichen rechnet die Prüfung weiter alle Regeln, nur in Häppchen (Köln … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K52 | 68 | K | (Kartenprüfung) Das Netz der Startwege rechnet nach Geländestrichen nicht neu (Entscheidung vor „Kartenprüfung … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K53 | 69 | K | (Kartenprüfung) Längste Häppchen in Köln nach einem neuen Weg (Messhilfe auf diesem Zweig): ein Weg im Wasserplan bis … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K54 | 70 | E | (Stress, 3c) Die Geheimnisse bringen ihre Stressquellen über Familienbuch.StressAendern bzw. StressTat mit (neue … | Geheimnisse buchen Stress: Geheimniswesen.Entstehen.cs:157, Geheimniswesen.cs:298 |
| K55 | 71 | K | (Personal-Nacharbeit) Die Gulden-Rechnung von Dieb und Wache stützt sich auf Annahmen (WIRTSCHAFTSMODELL … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K56 | 72 | K | (Versehrungen) Einarmig ist nicht gebaut (Entscheidung des Nutzers, 14.11.2026): kommt erst mit einem Kampf-Ereignis … | Kein „Einarmig“ in src und wirtschaft.json |
| K57 | 73 | E | (Versehrungen, an Darstellung) Porträt-Ebenen (Narbe, Brandmal, Augenklappe), Leinenverband und Baukasten (Zusatzpose, … | Augenklappe, Verband und Hinken gebaut (VS-1, PR #694): PortraetAnzeige.cs:128, Versehrungsanbau.cs:59. **Rest bleibt stehen.** |
| K58 | 74 | K | (Entscheidungen) messen meldungen zählt die Entscheidungen noch nicht (Plan N11, Abschnitt 5). | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K59 | 75 | N | (Balancing, Startaufstellung) Entscheidung Nutzer 11.11.2026: SO LASSEN – die gelosten KI-Häuser sind erstmal schwächer … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K60 | 76 | M | (Neue Partie) Messung der KI-Stärke Leicht und Schwer (kiStaerke, Datenversion 85) mit messen bericht – die Werte sind … | docs/WIRTSCHAFTSMODELL.md:2413 ff. („noch nicht gemessen“) |
| K61 | 77 | K | (Neue Partie) Mehrspieler: ZugWurf und SpielerWuerfeln gelten für den einen Menschen (Hof 1); für mehrere Menschen … | Partieaufbau.cs:62 |
| K62 | 79 | K | (Klappbrücke) Läuft der Schiffshandel wieder (schiffshandel.aktiv), kommt kein Zierschiff, und die Klappbrücke bleibt … | Kein Bezug auf die Klappbrücke in Schiffahrt.cs |
| K63 | 80 | K | (Klappbrücke) In Köln fährt heute kein Karren über den Rhein (jedes Haus hat seinen Markt auf seiner Seite, zum Hafen … | Bestätigt durch die Karte: jede Seite hat einen Markt (leveldesign.md, Eintrag L14) |
| K64 | 81 | K | (Lagen, Balancing) Parfumeur (−4,7 %) und Steinmetz (−4,0 %) liegen mit den Lagen knapp außerhalb ±3 % (60 Startwerte, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K65 | 82 | K | (Lagen) Später aus dem Entwurf: Verlauf je Lage (Sturmbruch erst viel, dann knapp), eigene Lagen für Dieb, Geldleiher … | Kein Verlauf je Lage in Lagendaten.cs |
| K66 | 83 | O | (Nur noch Bauzonen, Mehrspieler) NeuePartie.Startwahl gilt für den einen Menschen. Der Kern hält die Zeit während der … | Partieaufbau.cs:63 (ein Schalter Startwahl für einen Menschen) |
| K67 | 84 | K | (Nur noch Bauzonen, alte Spielstände) Für Spielstände von vor dem 16.11.2026 bleiben im Kern: … | Gebaeudekatalog.cs:23-26; seit Format 5 nur noch Aufräumen |
| K68 | 85 | K | (Nur noch Bauzonen, Tests) HafenRuhtTests „Schalter an“: Die Kette „bitgleich mit dem Kern vor dem Schalter“ endet am … | Stelle besteht: HafenRuhtTests (tests/Reichsgilde.Core.Tests/HafenRuhtTests.cs:17) |
| K69 | 86 | K | (Nur noch Bauzonen, Balancing-Bericht) Abschnitt 4 misst 1/3/5/7 KI-Häuser (acht Häuser mit dem Spieler; mehr lost das … | Balancingbericht.Ausbau.cs:23 |
| K70 | 87 | N | (Nur noch Bauzonen, Kartenwerkstatt) Eine Karte ganz ohne Startbelegung (weder Farbe des Spielers noch KI-Haus) bleibt … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K71 | 88 | N | (Nur noch Bauzonen, Balancing – Entscheidung Nutzer) Das Los streut die Startwege weit: Greybox 65 m im Mittel (1–112 … | Startlos seitdem an den Fronten, Nutzer nahm die Wirkung am 09.12.2026 an (archiv/kern.md:2008); eine eigene Antwort auf (a) bis (c) fehlt |
| K72 | 89 | D | (Nur noch Bauzonen, Greybox) Mit Standard-Startwert und drei KI-Häusern bleibt innerhalb der Mauer genau eine Stelle … | bleibt: K87 (zu wenige Werkstatt-Stellen in der Greybox); die Zahlen hier galten für die abgeschaffte freie Bauform (H12) |
| K73 | 90 | K | (Hausfarbe aus dem Wappen, an Oberfläche/Darstellung) Die Musterhäuser im Hauptmenü (SpielhaeuserMuster) nehmen jetzt … | Kartenwerkstatt.Start.cs:351 |
| K74 | 91 | N | (Zufallsgegner, an Leveldesign) Die Umlandbetriebe der Umland-Startplätze heißen in den Karten weiter nach den früheren … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K75 | 92 | K | (Zufallsgegner, an Oberfläche) Die Kartenwerkstatt zeigt Umland-Startplätze und Namen der Stadt im Reiter Start nur an; … | Stelle besteht: StartumlandHinzufuegen (src/Reichsgilde.Core/Kartenwerkstatt/Kartenentwurf.Start.cs:353) |
| K76 | 93 | N | (Zufallsgegner) Namen: Ein KI-Haus würfelt aus den Namen der Stadt und denen seines Volkes in einem Topf (Köln: 7 Namen … | Startaufstellung.cs:139 |
| K77 | 94 | K | (Zufallsgegner) Direktstart ohne Menü (--karte=…) stellt jetzt drei gewürfelte KI-Häuser auf wie die Vorwahl im Menü … | tests/Reichsgilde.Core.Tests/Kartenhaeuser.cs:15 |
| K78 | 95 | K | (Karren selbst) Nach K4 (Hafen, Einkauf ohne Spanne) liegt der Selbstfahrer etwa gleichauf mit dem Verwalter … | game/daten/wirtschaft.json:848 |
| K79 | 96 | E | (Karren selbst) Strecke Betrieb → Betrieb hat noch keinen Kartenverlauf für das Bild (nur Stücke für Fahrzeit und … | Weg Betrieb → Betrieb liefert der Kern: Stadtwirtschaft.Karrenfahrt.cs:152. **Rest bleibt stehen.** |
| K80 | 97 | N | (Balancing, Gerechtigkeit) Nach „Dieb und Geldleiher gebremst“ liegen normal geführt drei Berufe knapp außerhalb ±10 % … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K81 | 98 | K | (Charaktereditor) Namen der Kopfformen (Kopfkatalog, „mensch_m1“) mit dem Kopfpaket des Grafik-PCs abgleichen; die … | Kopfwahl.cs:94-108 erzeugt 48 Köpfe (6 Völker × 2 × 4), game/daten/editor_koepfe.json hat 36; es fehlen ork_m3, ork_m4, oger_m3, oger_m4, alle ork_w* und oger_w* |
| K82 | 99 | K | (Häuserzeilen PR 1) Noch nicht gebaut: Völker der Kulissen (Halblinge am Zeilenende, nach den Einwohnern – in PR 3 … | Stadtfronten.cs:103 |
| K83 | 100 | E | (Häuserzeilen PR 2) Die Kapazitätsprüfung (Kapazitaetspruefung, Kartenwerkstatt) steht noch auf dem freien 2-m-Raster, … | Startgebäude an den Fronten seit 11.12.2026: Kapazitaetspruefung.cs:16, docs/bereiche/archiv/kern.md:2036. **Rest bleibt stehen.** |
| K84 | 101 | K | (Häuserzeilen PR 2) Ein Brand zerstört heute kein Haus: Der Blitz trifft seit 02.12.2026 auch die Häuser der Zeilen … | Brandhilfe.cs:72, Loeschweg.Karte.cs:149; ein Brand zerstört weiter kein Haus |
| K85 | 102 | K | (Häuserzeilen PR 2) Mit Format 5 lädt das Spiel keine älteren Spielstände mehr; die Umwandlungen alter Stände … | Speicherung.cs:163 (AltesFormatHeben) |
| K86 | 103 | N | (H12) Das 2-m-Raster des Bauwesens bleibt für Daten ohne Abschnitt „zeilen“ (nur Tests). Ganz entfernen (Code … | Stelle besteht: FreieOrte (src/Reichsgilde.Core/Bauen/Bauwesen.Start.cs:163) |
| K87 | 104 | K | (H12) Die Greybox hat für eine neue Werkstatt nur 9 Stellen an den Fronten (5 ohne Abriss-Geld); mit der freien Form … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K88 | 105 | G | (Häuserzeilen, 03.12.2026) Spielstände mit Datenversion 103, in denen nach einem Abriss schon eine Kulisse in ein … | Alte Spielstände müssen in der Testphase nicht repariert werden (Nutzer) |
| K89 | 106 | K | (Häuserzeilen, Startfairness) Das Maß „Startweg gegen das Mittel desselben Hauses“ im Balancing-Bericht vergleicht … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| K90 | 107 | K | (Häuserzeilen, 03.12.2026) zeilenhaus:greybox ist ein Sonderweg im Schlüsseltext von fussGewicht; eigene Karten … | Wegebaudaten.cs:130 |
| K91 | 108 | N | (Berufe global, 03.12.2026) Der Geldleiher liegt nach 20 Jahren auf allen drei Karten über dem Band ±10 % (Köln +14, … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| K92 | 109 | N | (Füllhäuser, 05.12.2026) Die Greybox fasst auch mit jedem vierten Füllhaus (36 Hausplätze) nicht jeHaus × Häuser und … | Fuellhausplan.cs:39 |
| K93 | 110 | K | Kapazitätsprüfung, Startorte an den Fronten (11.12.2026): In Köln sind zwei der vier Häppchen (Fronten, Stellen) gröber … | Kartenentwurf.Startfront.cs:48 |
| K94 | 111 | O | (Mehrspieler, 22.12.2026) Ändert ein Befehl die Zahl der wirtschaftenden Häuser (letzten Arbeiter entlassen, ersten … | Simulation.cs:126 zählt nur je Tick, nicht nach dem Befehl |
| K95 | 112 | G | (Lohn ab der Einstellung, 22.12.2026) Verkauft ein KI-Haus einen Betrieb genau zum Jahreswechsel (letzte Stunde, die … | Der Fall kommt laut Eintrag im Spiel nicht mehr vor; KI verkauft in dieser Stunde nicht: KiRivale.cs:223, kern.md, „Lohn ab der Einstellung“ |
| K96 | 113 | E | (Lohn ab der Einstellung, 22.12.2026, an spiel-ki) Die KI legt beim Einstellen weiter einen vollen Jahreslohn zurück … | Entschieden am 23.12.2026, bleibt vorsichtig: kern.md, „Zusammenführen der API-Prüfung“, Zeile „Lohngrenze der KI“ |

### Oberfläche

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| O1 | 16 | M | Charaktereditor, Oberfläche (Branch phase5/charaktereditor-gesamt, 03.12.2026): Kern, Fenster und Kopf z_m1 (v2, … | Stelle besteht: HautAusGenen (game/scripts/CharaktereditorAnzeige.cs:310) |
| O2 | 17 | K | Charaktereditor, Ohren (Branch phase5/editor-ohren, 03.12.2026): Elben- und Orkohren färben jetzt mit (Klicktest, 11 … | Stelle besteht: hautbezug_ohr (game/scripts/EditorKoepfe.cs:70) |
| O3 | 18 | K | Charaktereditor, Feinschliff (Branch phase5/editor-feinschliff, 03.12.2026): Offen: (1) Elbenohr innen bei freier … | Stelle besteht: hautbezug_ohr (game/scripts/EditorKoepfe.cs:70) |
| O4 | 19 | K | Aufklappmenüs (OptionButton) erscheinen im Klicktest unter Xvfb/opengl3 nicht auf dem Bildschirmfoto (auch nicht in den … | Stelle besteht: OptionButton (game/scripts/AmtBefugnisAnzeige.cs:96) |
| O5 | 20 | O | Umbau auf den Stil „Zunftlade“ (Entscheidung unten „Stil der Oberfläche“): vor dem Umbau Entwürfe zeigen; dann Tafeln, … | Entscheidung „Stil der Oberfläche“, 23.12.2026 |
| O6 | 21 | O | (von Kern) Die Nachfrage der Stadt wächst seit PR #177 mit den Einwohnern (Marktstand.Grundnachfrage, … | MarktAnzeige.cs:225 zeigt daten.Nachfrage statt Marktstand.Nachfrage |
| O7 | 22 | K | Kartenwerkstatt, Belag (Schritt 5d): Der Abschnitt wird mit zwei Reglern gewählt (goldenes Band im Bild), nicht durch … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O8 | 23 | K | Grundstruktur (PR #197): Die Reiter von Wohnhaus und Bericht sind je Seite verschieden hoch (die Tafel springt beim … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O9 | 24 | M | Stadtkasse (PR #200): Strafmaß des Stadtrichters und „Freilassen“ des Gefängniswärters sind im Klicktest nur ohne … | Kein Klicktest und keine Messung dazu gefunden |
| O10 | 25 | N | Lexikon (PR #214): Die Texte sind eine Erstfüllung aus dem Spielbuch und gehören einmal vom Nutzer gelesen; Zahlen, die … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| O11 | 26 | K | (von kern) Erbgut (Charakter-Editor, Phase 1): Knopf „Erbgut neu würfeln“ im Entwicklerfenster bei der Person (wie … | Entwicklerbefehle.cs:76, kein Aufruf in game/scripts |
| O12 | 27 | N | DirectX 12 im Export: Godot legt D3D12Core.dll und d3d12SDKLayers.dll nur bei, wenn application/export_d3d12 der … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| O13 | 28 | K | Kartenwerkstatt mit --werkstatt-ausprobieren=&lt;Beruf>: Die Probepartie startet, während Kartenwerkstatt._Ready noch in … | Kartenwerkstatt.cs:180-181 ohne Abbruch |
| O14 | 29 | K | (von Kern) Mehrere Marktplätze je Stadt (Köln: Heumarkt, Alter Markt, Neumarkt; Branch phase5/gehtempo): Ein Stadtmarkt … | Stelle besteht: AnkunftAmMarkt (src/Reichsgilde.Core/Wirtschaft/Stadtwirtschaft.cs:321) |
| O15 | 30 | K | (von Kern) Jahreszeiten mit Folgen (Datenversion 69, Stadtwirtschaft.Jahreszeiten): Die Meldungen kommen schon … | Stelle besteht: Jahreszeiten (src/Reichsgilde.Core/Buerger/Hafenarbeit.cs:90) |
| O16 | 31 | K | (von Kern) Hafentafel und Schiffsverkehr (schiffshandel.verkehrBeachten, Datenversion 69): Der erwartete Gewinn aus … | Stelle besteht: verkehrBeachten (game/daten/wirtschaft.json:2361) |
| O17 | 32 | E | Benachrichtigungen Stufe 2 (kern + oberflaeche): Der Kern meldet strukturierte Ereignisse (Art, Betroffener, Ort, … | Art, Porträt, Hinsehen und Verlauf im Spielstand gebaut (PR #339): docs/bereiche/archiv/oberflaeche.md:1032; Entscheidungen mit Frist: Entscheidungswesen.cs:52. **Rest bleibt stehen.** |
| O18 | 33 | K | Benachrichtigungen: Ton meldung_siegel und meldung_brief (Glockenspiel-Töne, selbst synthetisiert, vom Nutzer gewählt; … | Meldungsmessung.cs:120 |
| O19 | 34 | E | Benachrichtigungen: Das ✕ des Fensterrahmens ist hell und bekommt im Brief eine dunkle Platte; ein gemeinsames … | Gemeinsames Pergament für Fenster gebaut: FensterStil.cs:27 (fenster_thema.tres), docs/bereiche/archiv/oberflaeche.md:1248 |
| O20 | 35 | E | (Werkstatt-Pinsel) Pinselmessung (Kartenwerkstatt.Pinselmessung.cs, Rest()): Die Spalte „übriges Bild (Godot, … | Rest() zieht verschachtelte Teilschritte (führendes Leerzeichen) nicht mehr doppelt ab: Kartenwerkstatt.Pinselmessung.cs:367 |
| O21 | 36 | M | (Stress 3b) Klicktest des Stressbalkens auf der NAS steht aus (Startoption --entwickler=1 --stress=75 … | Kein Klicktest und keine Messung dazu gefunden |
| O22 | 37 | M | (Geheimnisse) Klicktest der Siegel auf der NAS steht aus: Charakterfenster (Startoptionen siehe nächster Punkt) sowie … | Kein Klicktest und keine Messung dazu gefunden |
| O23 | 38 | M | (Geheimnisse 3c) Klicktest auf der NAS steht aus (Schritte im Bericht des PR): --entwickler=1 … | Kein Klicktest und keine Messung dazu gefunden |
| O24 | 39 | E | (von Spiel-KI) Aufschlag am Hafen (Datenversion 80): Verkauft ein Karren am offenen Hafen Ausfuhrware, bringt sie … | Hafentafel nennt den Aufschlag samt Waren (HafenAnzeige.cs:187-198), Vorschau rechnet ihn ein (MarktAnzeige.cs:477) |
| O25 | 40 | K | Entscheidungsbrief: Ton meldung_entscheidung (Glockenspiel, vom Nutzer gewählt; die Mahnung hat den eigenen Ton … | Stelle besteht: meldung_entscheidung (game/scripts/KlangOberflaeche.cs:47) |
| O26 | 41 | O | (von kern) BetriebsVerwaltung.cs:345: Die Warenliste zeigt den Gewinn je Minute ohne Hafen-Aufschlag, der … | BetriebsVerwaltung.cs:381 ruft GewinnJeArbeitsminute ohne Betrieb auf |
| O27 | 43 | M | (3D-Handschuh, Branch phase5/handschuh3d-einbau) Klicktest auf der NAS steht aus, der Entwickler sah nichts im Fenster … | Klicktests gab es (docs/bereiche/archiv/oberflaeche.md:1118-1149), die Punkte der Liste sind dort nicht einzeln belegt; der Rückfall unter 40 FPS ist entfernt |
| O28 | 44 | K | (3D-Handschuh) Knöchelreihe nicht klar, Rücken weiter weich, Schlaufe unter dem kleinen Finger, Mulde Daumen/Handballen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O29 | 45 | N | (3D-Handschuh, Lizenz) Vom Teamleiter geklärt (10.11.2026): „Alle Rechte vorbehalten"; „Built with DINOv3" steht in der … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| O30 | 47 | N | (Leistung) Mit 3D-Handschuh 26,6 statt 37,9 Bilder/s auf Xvfb/Vulkan (rund 4 ms GPU, Messung der NAS); der Nutzer lässt … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| O31 | 48 | M | 3D-Handschuh 3b/3c: Hänger beim ersten und zweiten Betreten, Blende beim Verlassen (2D und 3D) und die Klinke-Folge … | Klinke-Folge gebaut und nachgebessert (docs/bereiche/archiv/oberflaeche.md:1098-1140); Hänger, Blende in 2D und Sitz der Faust sind nicht belegt |
| O32 | 49 | O | Ratskammer ins Thema umstellen: Der Reiter „Ämter“ (Ratsbaum) und die Kurzübersicht sind im Thema rat_thema.tres. Die … | RatAnzeige.Antraege.cs:20, RatAnzeige.Dom.cs:38 (Hauptmenue.Text) |
| O33 | 50 | M | Ratsbaum: Ein freies Amt (Schatten mit „?“) ließ sich im Klicktest nicht zeigen: Alle Sitze sind zu Beginn besetzt … | Kein Klicktest und keine Messung dazu gefunden |
| O34 | 51 | M | (Zeiger-Symbole, Branch phase5/zeiger-symbole) Klicktest mit Grafik steht aus, belegt ist nur die … | Stelle besteht: Mauszeiger (game/scripts/EinstellungenAnzeige.cs:13) |
| O35 | 52 | D | (Nur noch Bauzonen, Platzwahl) Mehrspieler: Die Platzwahl läuft dort bei laufender Zeit (kein Haltegrund); die Regel … | bleibt: K66 (Regel „alle wählen, dann beginnt die Zeit“) |
| O36 | 53 | E | (Nur noch Bauzonen, Platzwahl) Die Probepartie der Kartenwerkstatt („Karte ausprobieren“) und Starts mit Startoptionen … | Probepartie beginnt mit Platzwahl (Kartenwerkstatt.cs:458), Hofstellen-Werkzeug entfernt (leveldesign.md, „Nur noch Bauzonen, Teil 3“) |
| O37 | 54 | K | (Nur noch Bauzonen, Platzwahl) Während der Wahl wirken die Knöpfe für Wohnhaus, Bericht und Hafen nicht (die Bautafel … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O38 | 55 | O | (Bautafel, schon vor der Platzwahl) Die Zeichen „✔“ und „✗“ vor dem Zustand des Umrisses erscheinen im Klicktest als … | BauAnzeige.cs:272, 358, 360, 419, 421 |
| O39 | 56 | K | (von Kern, 16.11.2026, „nur noch Bauzonen“ Teil 4) Kartenwerkstatt, Tafel „Start“: Der Hof-Knopf, „Erweitert“, die … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O40 | 57 | K | (von Kern) „Härte der Zeit“ stellt seit Datenversion 94 auch den strengen Winter (15 / 20 / 30 % der Winter, … | Hauptmenue.Besetzung.cs:438-443 |
| O41 | 58 | K | (3D-Briefe) Ein Brief, der das Blatt ganz streckt (ab etwa sieben Zeilen-Blöcken), ist bei 1600 × 900 rund 860 Pixel … | game/scenes/meldung_thema.tres:50 |
| O42 | 59 | E | (Hinterzimmer) Schritt 2: Buchmodell auf dem Kartentisch bzw. vorhandene Buchschau (BuchAblauf); die Zeichen sind die … | Buchmodell liegt auf dem Kartentisch: Stadtansicht.Innenbuecher.cs:132, docs/bereiche/archiv/darstellung.md:3750. **Rest bleibt stehen.** |
| O43 | 60 | N | (Hinterzimmer) Briefe an euch stehen weiter doppelt (Kapitel „Wachen, Briefe“ mit „Zahlen“/„Ablehnen“ und … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| O44 | 61 | K | (Zunftlade, Teil 3) Aus dem Entwurf der Lade-Fenster nicht umgesetzt, weil das Spiel es nicht kennt (nicht erfunden): … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O45 | 62 | K | (Zunftlade, Teil 3) Kein Lade-Fenster haben „Hinterzimmer“ (öffnet seine Tafel direkt, Auftrag: getrennt gebaut) und … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O46 | 63 | K | (Zunftlade, Teil 1) Nicht aus dem Entwurf umgesetzt, weil es im Spiel fehlt: Tasten-Kürzel an den kleinen Knöpfen, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O47 | 64 | K | (Zunftlade, Teil 4) Aus dem Entwurf der Charakterseite und des Briefs nicht umgesetzt (nicht erfunden): der Balken … | CharakterAnzeige.Seite.cs:121 |
| O48 | 65 | K | (Zunftlade, Teil 1) Die Lade verdeckt unten 210 Einheiten des Bildes, auch in der Innenansicht (früher 84 bzw. dort … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O49 | 66 | K | (Zunftlade, Teil 2) Die alten Tafeln haben ihre festen Farben und Größen weiter im Code (rund 800 Stellen); auf dem … | Stelle besteht: FensterStil (game/scripts/BerichtAnzeige.cs:18) |
| O50 | 67 | K | (Zunftlade, Teil 2) Selbst gezeichnete Teile (_Draw mit festen hellen Farben) und Farben im BBCode rechnet die … | z. B. CharakterAnzeige.cs:357, 415 |
| O51 | 68 | K | (Zunftlade, Teil 2) Dunkel geblieben: Hauptmenü, Ladebildschirm, Kartenwerkstatt, die Einstellungen im Hauptmenü (im … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| O52 | 69 | O | (von Kern) Seit der Halt der Ratssitzung entfernt ist (30.11.2026): RatssitzungAnzeige.AmZug wird nur noch mit null … | Hauptszene.Ansagen.cs:41 (Bedingung _simulation.Ratssitzung is not null) |
| O53 | 70 | K | (von Kern) Kundschaft des Geldleihers anzeigen (Verwaltung der Wechselstube): Bankwesen.Kundschaft(betrieb) (0–1, … | Kein Aufruf von Kundschaft( in game/scripts |
| O54 | 71 | M | (Häuserzeilen PR 6) Bilder fehlen noch (Fensterläufe waren nicht erlaubt, nur Build geprüft): Bauvorschau über Kulisse … | Kein Klicktest und keine Messung dazu gefunden |
| O55 | 72 | K | (von Kern) BauAnzeige.AbrissZeigen: Bei Werkstätten kann „euer Geld reicht“ neben der roten Ablehnung stehen. Der Kern … | BauAnzeige.cs:388 vergleicht ohne Fixkosten, Bauwesen.cs:388 mit |
| O56 | 73 | K | (von Kern) Hauschronik, Urteile (14.12.2026, Branch phase5/hauschronik): neue Chronikart.Urteil (Schuldspruch des … | FamilienAnzeige.cs:196-205 kennt Chronikart.Urteil nicht |
| O57 | 74 | K | (Texte, 22.12.2026) Bei Ratsfrauen steht in den Meinungsgründen noch „ihn“ („Hat ihn verklagt“, „Stimmte im Rat gegen … | Meinungswesen.cs:336, 343 |
| O58 | 75 | K | (Texte, 22.12.2026) Die Ansage „Das Diebesgut ist fort.“ ist vertont und blieb deshalb unverändert. | Keine Erledigung gefunden (nicht einzeln nachgestellt) |

### Modelle

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| M1 | 8 | O | (von Modelle) Tripo-Möbel: Zwerg, Elb, Halbling und Mensch Grundformen 2 bis 4 haben noch die alten Kisten-Möbel … | TRIPO_MOEBEL nur Mensch Stufe 1 Grundform 1 (modelle.md, „Tripo-Möbel“, Zeile Umfang) |
| M2 | 9 | K | (von Modelle) Köpfe v6t: kleine Reste: bei k3w mit Ohr 255 ein kleiner dunkler Splitter am hinteren Ohransatz (oben), … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M3 | 10 | N | (von Teamleiter) Umstellung auf den malerischen Realismus abgeschlossen (Schritte 1 bis 5). Reste: Waren-Icons in … | docs/modelle/malerisch_rest/einzelblaetter_liste.md |
| M4 | 11 | M | (von Modelle) Neuer Dom im Spiel noch nicht im Bild geprüft (Kölner Hülle, probestadt ohne Dom); nur die … | Kein Klicktest und keine Messung dazu gefunden |
| M5 | 12 | N | (von Modelle) Die Einzelblätter neubau/\*trim\*.png (Häuser, Innen, rathaus_trim_\*) werden zur Laufzeit nicht geladen und … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| M6 | 13 | U | (von Modelle, an Darstellung) Shader des Geländes (boden\*.gdshader\*, acker, gras, fernland, bodennebel) und Fels-Farbe … | Texturen sind umgestellt (PR #576, #584); ob die Shader-Farben gemeint und angepasst sind, ist nicht zu belegen |
| M7 | 14 | K | (von Spiel-KI) Zu jedem neuen Modell die .glb.import mitcommitten: Godot legt sie beim ersten Import an (--headless … | Dauerregel, kein Fehler: Auf a94f23d1 fehlt keine .glb.import; die Regel steht sonst nirgends in der Doku |
| M8 | 16 | G | (Völker-Passanten) Bart-Netz des Zwergs in Blender umbauen: Bart mit Maske (weicher, sichtbar vom Gesicht abgesetzter … | Betrifft figur_zwerg.glb (nur mit --passantenprobe=0). Nutzer 23.12.2026: alte Körper und Köpfe verschwinden ganz (N2-12, steht in D365) |
| M9 | 18 | K | berg_grube.glb kommt in Godot ohne vertex_color_use_as_albedo an (die Umlandbetriebe mit denselben Importeinstellungen … | Stelle besteht: vertex_color_use_as_albedo (game/scripts/Stadtansicht.Modelle.cs:273) |
| M10 | 21 | K | Wege und Stadtboden (Schritt 5j): Der Stadtlehm hat keine eigene Textur im Blender-Skript: Er ist die Lehm-Textur, im … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M11 | 23 | K | Fugen entfernt: Die Vorschaubilder in docs/modelle/ der 26 neu erzeugten Modelle zeigen noch die alten Fugenlinien … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M12 | 25 | K | Modell-Texturen: Bleiglas für Glas und Fenster (Dom, Kirche): beide bleiben ohne Bibliothek, weil das Spiel das Licht … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M13 | 27 | K | Modell-Texturen: Schicht je Fläche (bs.BIBLIOTHEK_JE_FLAECHE = True) in den Innenräumen einschalten, mit ihrer Gruppe, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M14 | 29 | K | Modell-Texturen: Schicht je Fläche (bs.BIBLIOTHEK_JE_FLAECHE = True) in den übrigen Modellen mit „Farben“ einschalten – … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M15 | 31 | G | (Karren-Nachtrag, Rest) Köpfe und Mähne der Zugtiere: Pferdekopf nah eckig und glatt (Unterteilung/Glättung), … | Pferd und Karren neu gebaut, Ochse und Läufer entfernt: docs/bereiche/archiv/darstellung.md:4051, 4096. **Rest bleibt stehen.** |
| M16 | 33 | N | (Neubau-Probe) Relief/Parallax: Die neuen Häuser tragen eigene Texturen; Oberflaechendetails.cs überspringt sie. Nässe, … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| M17 | 35 | K | (Neubau Rathaus) tools/modelle/pruefen.py kennt weiter den Modus --innen --sonderbau (früher für rathaus_innen.glb), er … | tools/modelle/pruefen.py:50 |
| M18 | 38 | E | (Baukasten) Noch Kapseln aus Grundkörpern: Schreiber im Kontor ohne Familie, Gericht (Richter, Parteien), Kerker … | Alle Stellen des alten Rigs nutzen den Baukasten: Stadtansicht.Innenraeume.cs:1146, docs/bereiche/archiv/darstellung.md:3287 |
| M19 | 40 | M | (Baukasten) Im Spiel nicht gesehen (Außenstelle, nur headless und Blender-Rechenvorschau): Kinder 0,68-fach, Handheben … | Kein Klicktest und keine Messung dazu gefunden |
| M20 | 42 | E | (Baukasten, Finger) Schnittstelle zum Finger-Skript der Arbeitsbewegungen (phase5/arbeitsbewegungen): Formschlüssel … | Finger-Skript und Baukasten sind zusammengeführt: docs/bereiche/archiv/modelle.md:166 |
| M21 | 44 | M | (Baukasten) Amtskette, Sitzen und Blick nur in der Rechenvorschau (Blender) und als Rechnung gesehen; im Fenster prüfen. | Kein Klicktest und keine Messung dazu gefunden |
| M22 | 46 | E | (UV2-Korrektur) Mensch Stufe 2/3, Räume, Zwerg Stufe 1–3: beim Neuaufsetzen auf diesen Stand uv2_und_ao der Stufe 1 … | UV2 für Stufe 2/3 und Zwerge neu gerechnet: docs/bereiche/archiv/modelle.md:462, docs/bereiche/archiv/darstellung.md:3412 |
| M23 | 48 | E | (UV2-Korrektur) Nicht im Spiel angesehen: die neu gebackenen Häuser nur in Blender-Bildern mit dem AO-Atlas … | Neubauhäuser sind Standard und im Köln-Klicktest gesehen: docs/bereiche/archiv/darstellung.md:4211 |
| M24 | 50 | M | (Neubau Stufe 2/3) Nicht geprüft: das Bild im Spiel (kein Klicktest mit Vulkan; nur Blender-Kontrollbilder und … | Kein Klicktest und keine Messung dazu gefunden |
| M25 | 52 | E | (Steinebenen) Eingeordnet für die Mensch-Häuser (Branch phase5/stein-ebenen auf phase5/wohnhaeuser-mensch): Mensch … | Zwerg, Elb und Halbling eingeordnet: Steinebenen.cs:51-71 |
| M26 | 54 | K | (Steinebenen) Die einzelnen Blätter trim_\*.png, innen_trim_\*.png und die AO-Atlanten liegen weiter in … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M27 | 57 | M | (Dom evangelisch) Rundbogenfries am Turm ist nur dunkel aufgemalt (Farbfeld, keine Kragsteine); die Glockenstube bleibt … | Kein Klicktest und keine Messung dazu gefunden |
| M28 | 58 | M | (von Darstellung) Stadtansicht.Domneubau.cs: Klickfläche, Schild und Turmmaß des evangelischen Doms sind von Modelle … | Kein Klicktest und keine Messung dazu gefunden |
| M29 | 61 | G | (von Modelle, an Oberfläche) Ork und Oger stehen nicht in Hauptmenue.Spielbare, die Köpfe ork_m1 und oger_m1 sind im … | Orks und Oger sind nie spielbar (Nutzer). **Rest bleibt stehen.** |
| M30 | 63 | M | (von Modelle) Fix 10 auf dem Grafik-PC mit frischem Import prüfen. Besonders wichtig sind Brandwände am G8-Knick, die … | Kein Klicktest und keine Messung dazu gefunden |
| M31 | 64 | K | (von Infra, Doku-Aufräumen 20.12.2026) darstellung_dreiecke_zwerg_elb_s3.md und darstellung_geometrie_zwerg_elb_s3.md … | tools/modelle/neubau/dreiecke_zaehler.py:5 |
| M32 | 66 | M | (von Modelle, Texturkorrektur KF-1/KF-2) Die nachgemalten Köpfe sind im Charaktereditor mit Vulkan geprüft … | Kein Klicktest und keine Messung dazu gefunden |
| M33 | 67 | K | (von Modelle, Halsübergang) Alle acht Stufe-20-Körper sind übernommen (Runde 2, Tabelle unten). Reste: Unter Bewegung … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| M34 | 69 | E | (von Modelle, Halslänge Runde 3) z_w1 und h_w1 haben einen kürzeren Hals (Runde 5: Kopf 18,5 und 25,6 mm tiefer, … | Hälse der Runde 5 vom Nutzer freigegeben (22.12.2026), Runde 6 geglättet: modelle.md, „Runde 6“; Körperhöhe steht in D373. **Rest bleibt stehen.** |

### Sound

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| S2 | 11 | O | Schritt 6: Geräusche an Orten (Werkstätten, Markt, Hafen) und Innenräume (die Schankstube ist fertig, Glocken und … | KlangUmgebungModell.cs: nur Rufe „handwerk“, keine Orte je Werkstatt |
| S3 | 12 | N | Schritt 7: Lautheit gemessen und angeglichen (siehe „Lautheit angleichen“ unten); Ducking der Musik bei Ansagen ist da, … | Lautheit angeglichen (PR #542); die Hörprobe des Nutzers steht laut sound.md, „Lautheit angleichen“, Zeile „Offen“, noch aus |
| S4 | 13 | D | Schritt 8: Musik: gebaut (siehe „Dynamische Musik“ unten); Hörurteil des Nutzers steht aus | bleibt: S24 (Hörurteil zur Musik) |
| S5 | 14 | K | Quellen: freesound.org nur CC0, Kenney (CC0); Lücken mit Stable Audio Open (Grafik-PC, der Teamleiter erzeugt). Nicht: … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S6 | 15 | K | Ein Test der Umrechnung KlangDienst.ProzentZuDb fehlt, weil sie im Spielordner liegt und die Tests nur den Kern kennen; … | Stelle besteht: ProzentZuDb (game/scripts/KlangDienst.cs:119) |
| S7 | 16 | N | (Umgebung) Hörurteil des Nutzers zur Hörprobe 3 steht aus: Gesprächsfetzen (klingen sie nach Menschen, zu laut, zu oft, … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| S8 | 17 | K | (Umgebung) Lücken für Stable Audio Open (Grafik-PC): Räder und Holz des Karrens (Ochsenkarren und Handkarren sind ohne … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S9 | 18 | K | (Umgebung) Vormerkung: Dorfnacht 817087 (Hochpass 150 Hz) und Mauersegler 478455 für den Sommer (Grillen 203598 laufen … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S10 | 19 | K | (Umgebung) Originale statt HQ-Vorschauen (Anmeldung bei freesound nötig): gleiche Nummern, neu bauen mit … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S11 | 20 | N | (Umgebung) Die robots.txt von freesound.org sperrt ClaudeBot ganz; die Recherche hat einzelne, nutzerveranlasste Abrufe … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| S12 | 21 | K | (Umgebung) Arbeitsende 20 Uhr steht noch als Zahl in den Kurven von KlangUmgebungModell (Stadtleben, Fenster der Rufe); … | Stelle besteht: KlangUmgebungModell (game/scripts/EntwicklerAnzeige.Klaenge.cs:134) |
| S13 | 22 | K | (Umgebung) Menschen: Hämmern nur Schmied und Steinmetz; Säge und Hobel für Tischler fehlen. Geflügel und das Schnauben … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S14 | 23 | K | (Umgebung) Menschen: Beim Start der Partie liegen bis 6 Uhr alle zu Hause, um 6–7 Uhr gehen etwa 100 zur Messe: Das ist … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S15 | 25 | D | Gesprächsrunden mit der Stimm-KI im Stil von Gothic 1 (kurz, derb, direkt) – Nutzerwunsch, nach den freien Aufnahmen. … | bleibt: S20 (Gesprächsrunden im Stil von Gothic 1). **Rest bleibt stehen.** |
| S16 | 26 | K | (Umgebung) Gesprächsfetzen: nur 14 Stück aus zwei arabischen CC0-Aufnahmen (sounds_from_palestine, Straße bei Nacht, … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S17 | 27 | K | (Umgebung) Glocken ohne Vorlage der Kölner Glockenordnung: Die Zeiten folgen den Regeln des Spiels (8, 10, 20, 22 Uhr); … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S18 | 29 | G | Eigenes, helleres Geläut je romanische Kirche in Köln (Ort und Pegel je Kirche gibt es seit 10.11.2026, der Klang ist … | Köln hat nur noch den Dom; „für Köln gegenstandslos“: leveldesign.md, „Köln: nur der Dom, in der Mitte“ |
| S19 | 30 | K | (Umgebung) Donner: Der Tiefpass sitzt am Bus (ein Wert für alle gleichzeitig klingenden Schläge, der zuletzt gesetzte … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S20 | 32 | N | (Gespräche) Gesprächsrunden von Passanten im Stil von Gothic 1 (kurz, derb, direkt), lageabhängig: Stil- und … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| S21 | 33 | N | (Umgebung) Regen nur gemessen, nicht gehört (Hörprobe 7 liegt beim Nutzer): Pegel (Regen im Freien klar über der … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| S22 | 34 | K | Blitzschlag: Rufe und Stimmengewirr an der Löschkette (CC0 suchen) | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| S23 | 35 | G | (von Darstellung) Eigenes Geläut je Kirche in Köln: Die fünf romanischen Kirchen (koeln_gross_st_martin.glb, … | Köln hat nur noch den Dom; „für Köln gegenstandslos“: leveldesign.md, „Köln: nur der Dom, in der Mitte“ |
| S24 | 37 | N | (Musik) Alles ungehört: Die 48 Stücke (23 + 25 aus Runde 2) sind vom Nutzer mit Suno erzeugt und gehört; Pegel (−17 … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| S25 | 38 | N | (Musik) Pausen in Echtzeit-Minuten: Der Auftrag nannte „1–3 Spielminuten“; eine Spielminute dauert bei Tempo 1 etwa 0,8 … | Stelle besteht: PauseGrenzen (game/scripts/MusikModell.cs:283) |
| S26 | 39 | K | (Musik) Fehlende Auslöser im Kern: „Brand löschen“, „Kampf der Wache“ und eine Gefahrenmeldung der Wache meldet der … | Stelle besteht: MusikAufstand (game/scripts/Hauptszene.Musik.cs:58) |
| S27 | 40 | K | (Musik) Orks und Oger haben kein Volksstück und keinen Glauben mit Stück (Naturglaube); die Tageswahl nimmt dann nur … | Stelle besteht: IstNacht (src/Reichsgilde.Core/Zeit/Sonnenzeiten.cs:42) |
| S28 | 41 | N | (Musik) Dateigröße: 48 Stücke zusammen etwa 131 MB (Runde 1: 23 Stücke 70 MB, Runde 2: 25 Stücke 61 MB; OGG Vorbis … | Stelle besteht: OGG_QUALITAET (tools/ton/musik_bauen.py:17) |

### Leveldesign

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| L1 | 23 | E | Klappbrücke Köln: Die Rheinbrücke ist seit dem 15.11.2026 6,4 m breit (lichte Fahrbahn des Modells; die Klappe ist 7 m … | Brückenenden gelöst: 12 m Rampe je Ufer (Wasserplan.cs:22), Prüfung „erfüllt“ (leveldesign.md, „Brückenprüfung“); Hofstellen gibt es nicht mehr |
| L2 | 24 | K | (–) Reichskarte zum Wechsel zwischen den Städten (Idee, später) | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| L3 | 25 | K | Umlandmodelle sind größer als ihre Fläche im Katalog (z. B. Grube 22 × 18 m auf 16 × 14, Wachturm 12 × 12 auf 4 × 4; … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| L4 | 26 | N | Greybox: Vier Wege im Umland laufen über die Fläche eines Umlandbetriebs (Klosterhof-Weg über den Kräutergarten, … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| L5 | 27 | K | Felsberg im Katalog 52 × 38 m, das Modell berg_grube nur 45 × 32,5 m; mit dem Rand überdecken die Felsberge der Gruben … | katalog.json:40 |
| L6 | 28 | K | Kartenwerkstatt: Das Gassennetz der Werkstatt hängt Markt, Tore, Höfe, Karrenplätze und (seit PR #172) die Gatter der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| L7 | 29 | K | Kartenwerkstatt: Das Raster einer Bauzone zeigt jedes Feld, dessen Mitte in der Zone liegt, mit allen vier Kanten – an … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| L8 | 30 | M | Kartenwerkstatt: Beim ersten Klicktest der Probepartie (neue Karte, PR #172) meldete Godot einmal beim Laden der … | Stelle besteht: Modell (src/Reichsgilde.Core/Bauen/Felsraum.cs:13) |
| L9 | 31 | K | Kartenwerkstatt: Die Vorschau beim Ziehen einer Mauerecke rechnet die wandernden Tore wie der Kern nach (ToreNachher); … | Stelle besteht: ToreNachher (game/scripts/Stadtansicht.Kartenwerkstatt.Mauern.cs:242) |
| L10 | 32 | K | Probestadt: Der Sandfluss schneidet sich im Rand bei (≈ 410 \| 195) 1,58 m über den Freibord ein – knapp unter der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| L11 | 33 | K | Köln (PR #213): Weitere Nebengassen, Plätze (Waidmarkt, Domplatz) und Wohnhäuser folgen mit der Verfeinerung in der … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| L12 | 34 | M | Köln (PR #213): Leistung auf der T400 (Hoch, Startblick) 13,7 Bilder/s, GPU 36,8 ms, 3.900 Zeichenaufrufe gegen 17,1 … | Kein Klicktest und keine Messung dazu gefunden |
| L13 | 35 | G | (von Kern) Startbelegung Köln (Balancing 3): Zwischen den KI-Häusern entscheiden Volk und Beruf – Zwerg-Schmied … | Startbelegung wird gelost, keine festen Dynastien mehr: docs/bereiche/archiv/kern.md:1629 |
| L14 | 36 | M | (von Kern) Köln seit 31.10.2026 (Entscheidung des Nutzers, Branch phase5/gehtempo): Alter Markt und Heumarkt an den … | Kein Klicktest und keine Messung dazu gefunden |
| L15 | 37 | G | (von Kern) Köln seit 1.11.2026 (Wunsch des Nutzers, Branch phase5/gehtempo): Heumarkt und Alter Markt eine Hausreihe … | Die beschriebenen festen Hausplätze gibt es nicht mehr: leveldesign.md, „Häuserzeilen: Karten ohne feste Hausplätze“ |
| L16 | 38 | K | (von Kern) Höhenkarten (Terrain3D-Übernahme Etappe 2): Das Kartenskript liest r16/raw ein (hoehenkarte-einlesen, … | Stelle besteht: Hoehenkarte (src/Reichsgilde.Core/Bauen/Hoehenkarte.cs:83) |
| L17 | 39 | K | (von Kern, 16.11.2026, „nur noch Bauzonen“ Teil 4) Die Karten sind ohne Plätze, Hofstellen und Startplätze neu … | game/karten/greybox.json:57-58 (beide Gassen stehen noch); Koeln.Hofstellen.cs ist inzwischen weg |
| L18 | 40 | K | (von Kern, 16.11.2026) Die Kartenprüfung kennt die Regeln für Werkstatt- und Wohnhausplätze noch (werkstattabstand, … | Kartenpruefung.cs:569 |
| L19 | 41 | K | (an Darstellung, Häuserzeilen PR 4) Restflächen Köln: Seit die Flächen der alten Plätze und der Ufer Bauzone sind, hat … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |

### Spiel-KI

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| KI1 | 16 | K | (von Kern) Die KI-Häuser nutzen die Werkstatt wie in Gilde 1 noch nicht ganz (PR #152): Sie zahlen üblichen Lohn ohne … | Kein LohnstufeSetzen in src/Reichsgilde.Core/Ki |
| KI2 | 17 | O | (von Kern) Teure Ware im Lager schützen (PR #232): Seit der Giftdolch einen Dolch des Schmieds braucht (≈ 170 Gulden je … | KiRivale.cs:789-790 kauft Einrichtung nach Amortisation, nicht nach Lagerwert |
| KI3 | 18 | K | Die Schätzung „Stillstand vorher ^ (Durchfluss nachher ÷ vorher)“ ist im ersten Jahr zu optimistisch: Die Prüfung sah … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| KI4 | 19 | K | (von Darstellung) Hafenarbeit plant Bündel zu 3 Stücken (Zierfahrplan.HubGroesse, HubAnteil, Hafenarbeit.Planen, Test … | Stelle besteht: HubGroesse (src/Reichsgilde.Core/Buerger/Hafenarbeit.cs:121) |
| KI5 | 20 | K | Bauort nach dem Hafen: Karrenkauf (Durchfluss, KiRivale.Karren.cs) und Pacht im Umland (KiRivale.Umland.cs) rechnen … | Stelle besteht: Durchfluss (src/Reichsgilde.Core/Ki/KiRivale.Karren.cs:9) |
| KI6 | 21 | N | Aufschlag am Hafen „spürbar“ (Ziel des Nutzers, Hafen v2): Mit 3–5 % ändert sich in Köln weder die Wahl der Bauorte … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
| KI7 | 22 | K | (von kern) KiRivale.Schaenke.cs:37 (ProduktWert) und KiRivale.cs:310-311 (FoerderungAufteilen) rufen … | KiRivale.Schaenke.cs:37, KiRivale.cs:324-325 |
| KI8 | 23 | K | (von Kern) KI-Stärke (KI ÷ Bezug) 0,95 → 0,85 durch die Bremse für KI-Diebe und -Geldleiher (Datenversion 101) – … | Keine Erledigung gefunden (nicht einzeln nachgestellt) |
| KI9 | 24 | E | Häuserzeilen PR 3: Der Rückfall der KI auf das freie Raster fällt weg, wenn die Karten nur noch Bauzonen mit Fronten … | Rückfall greift nur noch ohne Häuserzeilen: KiRivale.Zeilen.cs:34. **Rest bleibt stehen.** |

### Infra

| Nr. | Zeile | Stufe | Eintrag (Anfang) | Beleg |
|---|---:|---|---|---|
| I1 | 7 | M | TressFX fester Takt: tools/tressfx.version zeigt auf tressfx-a5cc2b1-takt1. Noch zu tun (Darstellung): Spiel mit … | Stelle besteht: time_scale (tools/feuer/flammen_sim.py:203) |
| I2 | 8 | N | Lizenz der Inhalte (PR #240): Die Anwaltsprüfung kommt erst zur Veröffentlichung des Spiels (Nutzer, 30.11.2026); dann … | Keine Antwort des Nutzers in den Entscheidungen gefunden |
