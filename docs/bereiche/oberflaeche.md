# Bereich Oberfläche – Offen und Entscheidungen

> **Archiv:** Ältere und abgelöste Entscheidungen (bis 26.10.2026) stehen in [archiv/oberflaeche.md](archiv/oberflaeche.md). Weitere gemergte Abschnitte (bis 16.11.2026) stehen **wörtlich** am Ende des Archivs unter „Entscheidungen (gemergt, verschoben 16.11.2026)“; Verweise in Code und Doku auf Abschnitte dieser Datei gelten auch dort. Zum Arbeiten genügt diese Datei; das Archiv nur bei Bedarf lesen.
> [Archiv vom 15.12.2026](archiv/oberflaeche.md#entscheidungen-gemergt-verschoben-15122026) – unter anderem Zunftlade, Briefe und Karren.

**Nur der Oberflächen-Chat schreibt hier.** Ausnahme: Ein anderer Bereich darf unter „Offen“ eine Zeile mit „(von …)“ anhängen, wenn er hier etwas braucht.

So wird eingetragen (damit sich die Chats nie an derselben Stelle treffen):
- **Neue Einträge unten im passenden Abschnitt anhängen.** Keine Nummern – die Reihenfolge ist die Zeit.
- **Entscheidungen** als Unterabschnitt `### Thema (PR #322)` mit einer Tabelle `| Thema | Entscheidung | Datum |`.
- **Erledigtes:** die Zeile aus „Offen“ löschen. Was gemergt wurde, zeigt GitHub (Pull requests → Closed).
- Ältere Entscheidungen bis 16.10.2026 stehen im Archiv `docs/ENTSCHEIDUNGEN.md`.

## Offen

- Charaktereditor, Oberfläche (Branch phase5/charaktereditor-gesamt, 03.12.2026): Kern, Fenster und Kopf `z_m1` (v2, Dateien über modelle mit Protokollzeile) sind zusammengeführt. Offen: (1) Klicktest an 1920 × 1080, 1280 × 800, 3440 × 1440 und 3840 × 2160 (Maße im Thema sind Schätzungen); (2) die Vorschau-Haut aus den Hautgenen (`EditorStil.HautAusGenen`, 0 = dunkel, 255 = hell wie im Gen) ist vorläufig, bis die Darstellung ihre Farbtafel Gen → Farbe liefert; (3) Lochkanten an den Augen bei Extremwerten: Grenze je Regler in `editor_formschluessel.json`; heller Hals und helle Lippen bei dunkler Haut liegen an Maske und Shader (Grafik-PC); (4) Controller-Aktionen in `project.godot` sind absichtlich nicht gebaut; (5) Zahlenanzeige und Text kopieren sind nicht gebaut (Nutzer: keine Zahlenanzeige); (6) Gene ohne Formschlüssel und Formschlüssel ohne Gen stehen im Protokoll beim Laden eines Kopfes.
- Charaktereditor, Ohren (Branch phase5/editor-ohren, 03.12.2026): Elben- und Orkohren färben jetzt mit (Klicktest, 11 von 18 Bildern angesehen, kein sichtbarer Sprung am Ohransatz). Offen: Bei Elbfrau hell und dunkel wirkt das Ohr einen Hauch wärmer als der Kopf; sollte es stören, `hautbezug_ohr` in `editor_koepfe.json` aus der Ohr-Albedo bestimmen (Feld ist im Lader vorhanden, noch nicht belegt). Die gezackten Splitter an der Ohrnaht der Elben sind ein Modellfehler (modelle).
- Charaktereditor, Feinschliff (Branch phase5/editor-feinschliff, 03.12.2026): Offen: (1) Elbenohr innen bei freier Hautfarbe nicht geklärt (der Shader verschiebt nur Helligkeit und Farbton relativ zum Bezug, eine gemalte rötliche Innenfläche bleibt also rötlicher; `hautbezug_ohr` ändert daran nichts; der Grafik-PC ändert die Ohren ohnehin); (2) Lippen 0,6: bei Zwerg sichtbar (weniger rosa), beim vorläufigen Menschenkopf nicht (Maske); (3) die sechs neuen Gene: Bildpaare 0 gegen 255 an einem Elben-Kopf (alle sechs zugleich, vorn und von der Seite), „Abstehende Ohren“ nach rechts = mehr abstehend (Einzelpaar vorn).
- Aufklappmenüs (`OptionButton`) erscheinen im Klicktest unter Xvfb/opengl3 nicht auf dem Bildschirmfoto (auch nicht in den Einstellungen, Kantenglättung): Auswahlen lassen sich dort nur per Code prüfen; zu klären, ob es am Rechner oder am Thema liegt
- Umbau auf den Stil „Zunftlade“ (Entscheidung unten „Stil der Oberfläche“): vor dem Umbau Entwürfe zeigen; dann Tafeln, Fenster, Rahmen, Knöpfe, Symbole und das Hauptmenü nach und nach umstellen.
- (von Kern) Rest aus PR #177, nur ein Vorschlag: neben der Nachfrage auch die Einwohner der Stadt nennen (`Stadtwirtschaft.Einwohner`, heute nirgends angezeigt). Die Nachfrage selbst stimmt, seit das neue Marktfenster `Marktstand.Nachfrage` zeigt.
- Kartenwerkstatt, Belag (Schritt 5d): Der Abschnitt wird mit zwei Reglern gewählt (goldenes Band im Bild), nicht durch Ziehen mit der Maus am Weg. Wenn das im Gebrauch zu umständlich ist, ein Ziehen im Bild nachrüsten.
- Grundstruktur (PR #197): Die Reiter von Wohnhaus und Bericht sind je Seite verschieden hoch (die Tafel springt beim Wechsel); beim Umbau auf „Zunftlade“ eine feste Höhe wählen
- Stadtkasse (PR #200): Strafmaß des Stadtrichters und „Freilassen“ des Gefängniswärters sind im Klicktest nur ohne Verfahren bzw. Gefangenen geprüft (der Text „Zurzeit …“); für einen vollen Klicktest fehlt eine Startoption, die ein Verfahren zwischen zwei KI-Häusern bzw. einen Gefangenen anlegt (bräuchte eine Testhilfe im Kern).
- Lexikon (PR #214): Die Texte sind eine Erstfüllung aus dem Spielbuch und gehören einmal vom Nutzer gelesen; Zahlen, die nicht in `wirtschaft.json` stehen (Arbeitszeit 8–20 Uhr, Messe um 10 Uhr, Strafmaße der Kirche und des Gerichts), stehen noch fest im Text. Weitere Platzhalter brauchen öffentliche Abfragen des Kerns (Arbeitszeit, Messezeit, Ablass, Wucherschwelle, Pfändung).
- (von kern) Erbgut (Charakter-Editor, Phase 1): Knopf „Erbgut neu würfeln“ im Entwicklerfenster bei der Person (wie „Geben“/„Entfernen“ beim Zug) – der Befehl `EntwicklerErbgut(Person)` steht im Kern bereit.
- DirectX 12 im Export: Godot legt `D3D12Core.dll` und `d3d12SDKLayers.dll` nur bei, wenn `application/export_d3d12` der Windows-Vorgabe auf „Yes“ steht oder `project.godot` selbst DirectX 12 nennt (Quelltext 4.5; für 4.7.2 nicht einzeln geprüft). Empfehlung: `application/export_d3d12=1` in `game/export_presets.cfg` (geschützte Datei, der Nutzer entscheidet).
- (von Kern) Mehrere Marktplätze je Stadt (Köln: Heumarkt, Alter Markt, Neumarkt; Branch phase5/gehtempo): Ein Stadtmarkt mit gemeinsamen Preisen – das Marktfenster gilt für alle Plätze. Karrentafel und Handel von Hand könnten nennen, zu welchem Platz ein Karren fährt (`Stadtwirtschaft.MarktplatzVon(betrieb)?.Name`); die Ankunft (`AnkunftAmMarkt(karren)`) rechnet schon mit dem Weg dorthin.
- (von Kern) Jahreszeiten mit Folgen (Datenversion 69, `Stadtwirtschaft.Jahreszeiten`): Die Meldungen kommen schon (Jahresbeginn, Festmarkt, „Der Rhein ist zugefroren!“, Eisgang), die Hafentafel zeigt den Grund aus `AuftragVerboten`. Möglich: im Zeitstrahl ein Zeichen für Eis (`FlussZugefroren`, `EisDroht`) und Festmarkt (`FestmarktJetzt`); in der Markttafel bei der Nachfrage den Faktor der Jahreszeit (`Marktstand.Jahreszeitfaktor`, `Angebotsfaktor`); im Tooltip eines Betriebs im Umland die Leistung der Jahreszeit (`Arbeitsfaktor`); in der Wegtafel das Tempo mit Schlamm (`Schlamm(Belagstufe)`).
- (von Kern) Hafentafel und Schiffsverkehr (`schiffshandel.verkehrBeachten`, Datenversion 69): Der erwartete Gewinn aus `Kalkulation.Schiffsfahrt`/`BesteSchiffsfahrt` rechnet jetzt mit den Schiffen, die schon zur selben Stadt bzw. heim unterwegs sind; Tooltip („zu heutigen Preisen“) und die Preiszeilen „dort/hier“ zeigen den Preis ohne sie. Vorschlag: eine Zeile im Tooltip, z. B. „mit den Schiffen, die schon nach Weidenmünd unterwegs sind bzw. heimkommen“ (eine öffentliche Abfrage der Stückzahlen baut der Kern auf Wunsch).
- Benachrichtigungen Stufe 2 (kern + oberflaeche): Der Kern meldet strukturierte Ereignisse (Art, Betroffener, Ort, Familienmitglied); dann fallen `game/daten/meldungen.json` und die Textmuster weg, Briefe bekommen Porträts und Sprung zu Haus oder Person (Krankheit des Oberhaupts als Brief statt Siegel, die Spitzel- und Unterwelt-Filter ohne Textsuche), und der Verlauf kann mit dem Spielstand gespeichert werden (Datenversion). Stufe 3: Entscheidungen mit Wahl, im Mehrspieler als Frist.
- Benachrichtigungen: Ton `meldung_siegel` und `meldung_brief` (Glockenspiel-Töne, selbst synthetisiert, vom Nutzer gewählt; Meldungstöne 11.11.2026); ein Siegel-Tooltip zeigt nur die neueste Meldung; `Meldungsmessung.Einordnen` (Test) und `Meldungsordnung` führen noch dieselben Textmuster doppelt (die Messung könnte die neue Klasse nutzen).
- Benachrichtigungen: Das ✕ des Fensterrahmens ist hell und bekommt im Brief eine dunkle Platte; ein gemeinsames Pergament-Fenster für andere Tafeln (Oberflächen-Stil Schriftrolle) fehlt noch.
- (Werkstatt-Pinsel) Pinselmessung (`Kartenwerkstatt.Pinselmessung.cs`, `Rest()`): Die Spalte „übriges Bild (Godot, Leerlauf)“ zieht die Summe aller Teilschritte ab, manche stecken aber ineinander („  Nacharbeit: …“ in „Nacharbeit nach dem Strich“, „  Gras: …“ in „im Bild: Grasteppich“) und zählen doppelt; die Spalte ist dann zu klein und kann negativ werden. Betrifft nur das Messwerkzeug.
- (Stress 3b) Klicktest des Stressbalkens auf der NAS steht aus (Startoption `--entwickler=1 --stress=75 --charakter=oberhaupt`; Bilder: Balken angespannt und zermürbt, Tooltip mit Einträgen, fremde Person „Wirkt …“, Aktivitätenliste mit Stresszeile, Entwicklerfenster „Stress setzen“, Zusammenbruch-Meldung).
- (Geheimnisse) Klicktest der Siegel auf der NAS steht aus: Charakterfenster (Startoptionen siehe nächster Punkt) sowie Meldung, Brief und Hinterzimmer mit `--entwickler=1 --erpresserbrief=Ehebruch --hinterzimmer=1` (Siegel „Geheimnisse“ in der Ecke mit Medaille neben dem Porträt, Brief mit Medaille am Fuß, Brief „Erpresserbrief“, im Hinterzimmer der Brief mit Medaille; Lesbarkeit der Medaille bei 30 px).
- (Geheimnisse 3c) Klicktest auf der NAS steht aus (Schritte im Bericht des PR): `--entwickler=1 --geheimnis=Ehebruch:rivale --charakter=rivale`, `--geheimnis=Ketzerei:ratsherr --charakter=ratsherr`, `--geheimnis=Schulden:oberhaupt --charakter=oberhaupt`; Godot legt beim ersten Öffnen `CharakterAnzeige.Geheimnisse.cs.uid` an (mit einchecken).
- (von Spiel-KI) Aufschlag am Hafen (Datenversion 80): Verkauft ein Karren am offenen Hafen Ausfuhrware, bringt sie `Schiffahrt.Daten.HafenAufschlag` (3 %) mehr (`Schiffahrt.HafenVerkaufsFaktor(ware)`, Liste über `SchiffshandelDaten.IstAusfuhrware`). Hafentafel (`HafenAnzeige.cs` um Zeile 193) und Hinweis in `Hauptszene.Hafen.cs` (um Zeile 117) sagen noch „dieselben Preise wie auf dem Marktplatz“ – Wunsch: Satz „Karren erzielen hier für Ausfuhrware 3 % mehr (nicht im Winter)“ mit Tooltip der Ausfuhrwaren; die Vorschau „verkaufen ≈“ im Marktfenster rechnet ohne Aufschlag.
- Entscheidungsbrief: Ton `meldung_entscheidung` (Glockenspiel, vom Nutzer gewählt; die Mahnung hat den eigenen Ton `meldung_mahnung`); der Tooltip-Text „Nicht rückgängig zu machen!“ und die rote Schrift sind die einzige Auszeichnung des Unumkehrbaren (der Tooltip kennt keine Farbe); „Entscheidung/Automatisch“ im Aufklappmenü der Einstellungen ist wie alle Aufklappmenüs im Klicktest nicht im Bild zu sehen (nur per Code geprüft); Mahnung „Betrieb verkaufen“ wählt nur den ersten eigenen Betrieb aus (ein eigener Verkaufsdialog je Betrieb fehlt).

- (3D-Handschuh, Branch phase5/handschuh3d-einbau) Klicktest auf der NAS steht aus, der Entwickler sah nichts im Fenster (nur headless): Spitze exakt auf dem Klickpunkt bei 48/64 px, Zustandswechsel (Ruhe, Zeigen, Tippen, Greifen), ?-Marke nur bei Tooltip, Rückfall unter 40 FPS, Einstellung an/aus, Overlay fängt keine Klicks, Umriss, Leder und Faltenfarbe, Licht und Blickwinkel (Kamera nach der Entwurfsansicht „zeiger“ geschätzt, Lichtstärken nach den Blender-Werten geschätzt), Tippen-Tempo 1,5 und Ziehschwelle 8 px sind Schätzwerte.
- (3D-Handschuh) Knöchelreihe nicht klar, Rücken weiter weich, Schlaufe unter dem kleinen Finger, Mulde Daumen/Handballen (Restliste v6, `bewertung_v6`); v7 hat dieselben Knochen- und Aktionsnamen, dann nur die .glb tauschen (Protokollzeile, `glb_faltenfarbe.py`). Die Handschuh-Wahl nach Stand (Farben) gilt für den 3D-Handschuh noch nicht: er hat eine Lederfarbe.
- (3D-Handschuh, Lizenz) Vom Teamleiter geklärt (10.11.2026): „Alle Rechte vorbehalten"; „Built with DINOv3" steht in der Danksagung. Offen nur noch: Steam-KI-Angabe bei Veröffentlichung.

- (Leistung) Mit 3D-Handschuh 26,6 statt 37,9 Bilder/s auf Xvfb/Vulkan (rund 4 ms GPU, Messung der NAS); der Nutzer lässt es vorerst so, später auf dem PC messen (Einstellung „3D-Handschuh“ schaltet ab).
- 3D-Handschuh 3b/3c: Hänger beim ersten und zweiten Betreten, Blende beim Verlassen (2D und 3D) und die Klinke-Folge (Bereit über der Tür, Greifen, Drücken, Blende, Loslassen; Schloss unter der Hand, Zeigerpunkt Anker_Schloss) sind im Klicktest der NAS zu prüfen (mit Grafik). Bekannte Schwäche aus 3a: die Faust sitzt auf der Stange, statt sie zu umschließen; im Klicktest ansehen.
- **Ratskammer ins Thema umstellen:** Der Reiter „Ämter“ (Ratsbaum) und die Kurzübersicht sind im Thema `rat_thema.tres`. Die Abschnitte der Reiter „Anträge“, „Stadtglaube“ und „Kasse“ und der Domprediger (`RatAnzeige.Antraege.cs`, `.Kasse.cs`, `.Dom.cs`, Statutantrag und Stadtglaube in `RatAnzeige.cs`) rufen noch `Hauptmenue.Text(…, Größe, Farbe)` auf; sie wandern im Fable-Neudesign in Varianten.
- Ratsbaum: Ein **freies Amt** (Schatten mit „?“) ließ sich im Klicktest nicht zeigen: Alle Sitze sind zu Beginn besetzt (Nachrücker). Der Schatten ist gebaut, aber nur im Spiel nach einem Rücktritt oder Tod zu sehen.
- (Zeiger-Symbole, Branch phase5/zeiger-symbole) Klicktest mit Grafik steht aus, belegt ist nur die Blender-Rechenvorschau (kein Spielbild): Stammbaum (Zeigehand mit Windrose, beim Ziehen bleibt die Hand zeigend), Textfeld im Hauptfenster und in einem Dialog/Popup (Hand schrumpft, Messing-I wächst, Einfügemarke zwischen den Buchstaben unter der Mitte des I, Rückweg beim Verlassen), 48/64/80 px, helle und dunkle Tafeln. Kollision mit `fix/testbefunde-1`: dort zeigt die Stammbaum-Fläche `CursorShape.Move` und der 3D-Handschuh die Faust; hier zeigt die Hand (Nutzerwunsch 14.11.), beide setzen Move/Drag in `Mauszeiger` (gleiche Zeilen).
- (Mauszeiger, Bauhammer) Im Spiel noch nicht gesehen (Prüfliste beim Lieferpaket): Erscheinen aus der Faust, Schlag auf dem Mauspunkt, Ziehen und Klinke. Runde 4 des PCs ist eingebaut (Wiegen seitlich, Nachfassen statt Drehen, mahnendes Schwenken beim unpassenden Platz); der Nutzer hat die neuen Bewegungen im Film freigegeben (MZ-16, 23.12.2026). Das Baumenü schließt nach einem Bauauftrag weiter von selbst (MZ-17, 23.12.2026): der Hammer schlägt und wird weggesteckt. Der Bauton erklingt beim Aufschlag (Befund des PCs, 24.12.2026: vorher etwa 0,3 s zu früh), auch beim Wegebau, der bisher keinen Bauton hatte.
- (Nur noch Bauzonen, Platzwahl) Mehrspieler: Die Platzwahl läuft dort bei laufender Zeit (kein Haltegrund); die Regel „alle wählen, dann beginnt die Zeit“ fehlt im Kern (siehe kern.md).
- (Nur noch Bauzonen, Platzwahl) Die Probepartie der Kartenwerkstatt („Karte ausprobieren“) und Starts mit Startoptionen losen das Haus des Spielers weiter; Tafel „Start“ und Hofstellen-Werkzeug der Kartenwerkstatt stehen noch (PR 3 Karten).
- (Nur noch Bauzonen, Platzwahl) Während der Wahl wirken die Knöpfe für Wohnhaus, Bericht und Hafen nicht (die Bautafel kommt sofort wieder), ohne Hinweis; die Betriebsleiste ist bis zur Werkstatt leer.
- (von Kern, 16.11.2026, „nur noch Bauzonen“ Teil 4) Kartenwerkstatt, Tafel „Start“: Der Hof-Knopf, „Erweitert“, die Zeilen Hofstelle, Wohnhaus und Startplatz und die Gruppe „Hofstelle“ in den Eigenschaften sind entfernt (`Kartenwerkstatt.Hoefe.cs` und `Kartenwerkstatt.Hofstelle.cs` gelöscht, `Kartenwerkstatt.Start.cs`, `.Tafeln.cs`, `.Palette.cs` angepasst – begründete Ausnahme, der Kern kennt die Felder nicht mehr). Neu: Je KI-Haus die Knöpfe „Werkstatt“ (nur die Betriebsart, ohne Platz) und „Umlandbetrieb“ (Platz in der Karte); die Palette bietet keine Werkstatt- und Wohnhausplätze mehr. Bitte gegenlesen und das Aussehen nachziehen; die zwei Hofstellen-Punkte oben sind damit erledigt.
- (von Kern) „Härte der Zeit“ stellt seit Datenversion 94 auch den strengen Winter (15 / 20 / 30 % der Winter, Nachfragezuschlag 0,25 / 0,5 / 0,75). Der Tooltip der Auswahl unter „Neue Partie“ (`Hauptmenue.Besetzung.cs`) nennt bisher nur die Ernten; ein Halbsatz zu strengen Wintern fehlt. Keine neue Abfrage nötig.
- (3D-Briefe) Ein Brief, der das Blatt ganz streckt (ab etwa sieben Zeilen-Blöcken), ist bei 1600 × 900 rund 860 Pixel hoch und überdeckt dann den Zeitstrahl oben und die Betriebsleiste unten, bis er weggelegt ist; kurze Briefe (601 Pixel) lassen beide frei. Falls das stört: Tafel schmaler (`brief_gross_breite`) oder die Höhe früher begrenzen und rollen. Das Siegel des großen Briefs bricht sofort (Clip des Modells: Zeichen weg nach 0,07 s), sein Zeichen ist darum kaum zu sehen. Der Film mit `--write-movie` lief auf der vollen NAS nur mit 6 % der Echtzeit (Klicks ließen sich nicht takten); die Filme sind deshalb Bildschirmaufnahmen in Echtzeit.
- (Hinterzimmer) Schritt 2: Buchmodell auf dem Kartentisch bzw. vorhandene Buchschau (`BuchAblauf`); die Zeichen sind die schlichten Strichzeichen des Entwurfs; gemalte, plastische Zeichen und das Bildnis im Steckbrief brauchen die lokale Bild-KI. Auswahlliste und Zahlfeld auf den Seiten tragen noch den dunklen Standardstil.
- (Hinterzimmer) Briefe an euch stehen weiter doppelt (Kapitel „Wachen, Briefe“ mit „Zahlen“/„Ablehnen“ und Entscheidungsbrief). Der Entwurf empfiehlt, im Buch nur noch zu verweisen; nicht entschieden, darum blieb die Antwort im Buch erhalten.
- (Zunftlade, Teil 3) Aus dem Entwurf der Lade-Fenster nicht umgesetzt, weil das Spiel es nicht kennt (nicht erfunden): Markt „Festmarkt bis 16 Uhr“ als Zeile und die Befehle „Verkaufen“/„Einkaufen“ (ein Befehl „Markt öffnen“); Betriebe „Eisen nachkaufen“ (dafür: hineingehen zur passenden Tafel); Bauen „Freie Plätze: 3“ (seit „nur noch Bauzonen“ gibt es keine Plätze, gezeigt wird die Zahl der Bauzonen) und die Befehle „Lager bauen“, „Zweite Werkstatt“ mit Preis (ein Befehl „Gebäude bauen“ öffnet die Bautafel mit Preisen und Sperrgründen); Rat „Antrag stellen · 2 AP“ mit Sperrgrund (der Reiter „Anträge“ nennt ihn); Lexikon „Zuletzt gelesen“ und „Oft gesucht“ (wird nicht gemerkt); Personal „Befördern“ (im Personalbuch); Karren „zurück 11:30“ und „Ochsenkarren kaufen“ (im Karrenhof). Wer davon etwas will: Abfrage bzw. Regel über den Teamleiter an kern.
- (Zunftlade, Teil 3) Kein Lade-Fenster haben „Produktion“ und „Lager“ (öffnen gleich das große Fenster), „Hinterzimmer“ (öffnet seine Tafel direkt, Auftrag: getrennt gebaut) und „Menü“ (bleibt das Spielmenü mit Spielständen und Pause, im neuen Stoff; selbst entschieden).
- (Zunftlade, Teil 1) Nicht aus dem Entwurf umgesetzt, weil es im Spiel fehlt: Tasten-Kürzel an den kleinen Knöpfen, Wetter als ein Wort mit Zeichen (heute Zeichen mit Aussicht), Meldungen als Schriftrollen (bleiben Faltbriefe, Nutzer).
- (Zunftlade, Teil 4) Aus dem Entwurf der Charakterseite und des Briefs nicht umgesetzt (nicht erfunden): der Balken „Ansehen 34 von 50“ bis zum nächsten Stand (der Stand hängt am Reinvermögen, nicht am Ansehen; der Tooltip nennt den Weg), die AP als einzelne Punkte, „neue AP um 04:00“ (AP kommen zum Jahreswechsel), beim Brief „Meinung −35“ des Absenders, Kosten je Wahl als eigene Angabe und gesperrte Wahlen mit Grund (der Kern nennt je Wahl nur einen Text der Folgen), der Hinweis „die Zeit steht, solange der Brief offen ist“ steht in der Fristzeile. Die Charakterseite gibt es nur für das eigene Oberhaupt; Ehepartner, Erbe und Fremde behalten das Charakterfenster (selbst entschieden: der Entwurf zeigt nur das Oberhaupt).
- (Zunftlade, Teil 1) Die Lade verdeckt unten 210 Einheiten des Bildes, auch in der Innenansicht (früher 84 bzw. dort keine Leiste). Darstellung prüft, ob Kamera und Raumausschnitt nachrücken sollen (an Darstellung über den Teamleiter).
- (Zunftlade, Teil 2) Die alten Tafeln haben ihre festen Farben und Größen weiter im Code (rund 800 Stellen); auf dem Pergament rechnet `FensterStil` sie beim Eintritt in den Baum in Tinte um. Wer eine Tafel neu fasst, nimmt die Farben gleich aus `fenster_thema.tres` (Typ-Varianten) und lässt die festen Farben weg. `Zeitstrahl.cs` und `WetterAnzeige.cs` (auf Holz) sind unverändert.
- (Zunftlade, Teil 2) Selbst gezeichnete Teile (`_Draw` mit festen hellen Farben) und Farben im BBCode rechnet die Umrechnung nicht um; geprüft und angepasst sind die im PR genannten Fenster, Reste bitte melden.
- (Zunftlade, Teil 2) Dunkel geblieben: Hauptmenü, Ladebildschirm, Kartenwerkstatt, die Einstellungen im Hauptmenü (im Spiel liegen sie auf Pergament), der 3D-Faltbrief, der Entscheidungsbrief (Teil 4), das Hinterzimmer (eigenes Thema, getrennt gebaut).
- (von Kern) Seit der Halt der Ratssitzung entfernt ist (30.11.2026), wird `RatssitzungAnzeige.AmZug` nur noch mit `null` ausgelöst (Hervorhebung des Sitzes in `Stadtansicht.Ratssitzung.cs` ungenutzt). Entfernen?
- (von Kern) Kundschaft des Geldleihers anzeigen (Verwaltung der Wechselstube): `Bankwesen.Kundschaft(betrieb)` (0–1, Anteil des Wechsels; neue Wechselstube 50 %, +10 Punkte je Jahr). Vorschlag: Zeile „Kundschaft 60 % (voll in 4 Jahren)“ unter dem Wechsel.
- (Häuserzeilen PR 6) Bilder fehlen noch (Fensterläufe waren nicht erlaubt, nur Build geprüft): Bauvorschau über Kulisse und Einwohnerhaus (orange Marken, Text am Umriss), Platzwahl-Tafel und Rückfrage mit Abriss-Geld, dasselbe mit zu wenig Geld (rot, „Es fehlen“), Einrasten schräg an einer Front. Die Farben der Marken stehen im Code wie die des Umrisses (Stadtansicht.Bauen.cs), nicht im Thema.
- (von Kern) `BauAnzeige.AbrissZeigen`: Bei Werkstätten kann „euer Geld reicht“ neben der roten Ablehnung stehen. Der Kern verlangt zusätzlich ein Jahr Fixkosten (`AbrissGeldFehlt`), die Tafel rechnet sie nicht mit. Bestand schon vor PR #588 (zweite Prüfung, N4).
- (von Kern) Hauschronik, Urteile (14.12.2026, Branch phase5/hauschronik): neue `Chronikart.Urteil` (Schuldspruch des Stadtgerichts gegen das Haus, öffentlich, mit Oberhaupt als Person). `FamilienAnzeige` zeigt ihn heute über den Rückfall als „Ereignis“ in `TafelLeise`; bitte eigene Bezeichnung „Urteil“ und eine Farbe (Vorschlag `TafelWarnung` wie Geheimnis). Die Designfrage „Frühere Ehen … dauerhafte Hauschronik“ unter „Offen (von Oberfläche, Stammbaum)“ ist mit der Hauschronik (Datenversion 83) erledigt und kann gelöscht werden.
- (Texte, 22.12.2026) Bei Ratsfrauen steht in den Meinungsgründen noch „ihn“ („Hat ihn verklagt“, „Stimmte im Rat gegen ihn“). Die Sätze stehen in Spielständen und Tests. Auch schreiben Charakterfenster und Bautafel teils „Ihr/Euch“ groß, die übrigen Tafeln klein.
- (Texte, 22.12.2026) Die Ansage „Das Diebesgut ist fort.“ ist vertont und blieb deshalb unverändert.
- Marktfenster „Verkaufstisch“: eingebaut, das alte Fenster ist entfernt, der Klicktest am PC ist bestanden.
- (Lagerfenster, LA-5, vom Nutzer mit ja entschieden) Tresor und Waffenkammer mit Bildern zeigen und die Einrichtung dort kaufen; eigener Schritt, noch nicht gebaut.

- (Würfeln um die Startplätze) Mehrspieler: `StartplatzVerfallen` mit den Fristen zählt die Oberfläche noch nicht. Würfelcontroller nur nach Code geprüft.
- (Bautafel) Bei 200 % auf 1280 × 800 rollt die Tafel „Euer Platz in der Stadt“ stark (alter Stil, nicht Teil des Würfelns).

## Entscheidungen

### Karren-Tafeln auch für Umlandbetriebe (PR #675)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fehler | Das Transportmenü einer Umlandgrube schloss sich sofort: `InnenTafel` blendete jede Tafel für Betriebe außerhalb der Stadt aus (Befund W-3 Paket 6). | 20.12.2026 |
| Regel | `TafelRegel.BleibtOffen` (ohne Godot, Test `TafelRegelTests`): Karren-Tafeln (`KarrenTafel`: Transport, Laden, Karren) bleiben auch für Umlandbetriebe offen, Innenraum-Tafeln weiter nur in der Stadt; ein verkaufter Betrieb schließt jede. Ziele der Fahrt bleiben Markt, Hafen und eigene Betriebe in der Stadt. | 20.12.2026 |

### Offen (von Oberfläche, Hofstellen)

- Kamera im Spielstand speichern (Kern: `Speicherstand.cs`), damit das Laden den letzten Blick wiederherstellt statt den Kartenblick.

### Charaktereditor beim Partiestart, Oberfläche (Branch phase5/charaktereditor-ui)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ablauf | Zwei Schritte wie in CK3: 1 Dynastie (bisherige Seite „Neue Partie“ mit Startberuf, Zügen, KI und „Erweitert“ unverändert, Knopf „Weiter: Oberhaupt“), 2 Oberhaupt (Geschlecht, Vorname, 3D-Kopf, Reiter); „Partie beginnen“ nur in Schritt 2. Schrittleiste oben, freies Vor und Zurück, Eingaben bleiben. | Nutzer 02.12.2026 |
| Regler | Die 22 Gesichtsgene des Kerns (0–255, Startwert Volksmittel), nur die, für die der Kopf einen Formschlüssel hat; Zuordnung Gen → Formschlüssel in `editor_formschluessel.json`. Keine Zahl, kein Zurücksetzen, kein Zufallsknopf. | Teamleiter 02.12.2026 |
| Haut | Im Volksrahmen die zwei Hautgene (`haut_helligkeit`, `haut_ton`) als Regler zwischen den Grenzen des Volkes und fünf Schnellfelder (hell bis dunkel); „Alle Farben erlauben“ zeigt den freien Godot-`ColorPicker` (Wert als RGB an den Kern). | Teamleiter 02.12.2026 |
| Porträt | Die heutige Wahl (fünf Gesichter, Haar, Augen) bleibt im Reiter „Porträt“, beschriftet „Gemaltes Porträt (gilt in der Partie)“; keine neuen Tafeln für Haar und Augen. | Teamleiter 02.12.2026 |
| Volk/Geschlecht | Wechsel setzt Kopf, Regler und Haut auf den Vorschlag des Volkes zurück, mit Hinweistext. | Teamleiter 02.12.2026 |
| Vorschau | Eigene `World3D` im `SubViewportContainer`, volle Auflösung, kein Pixel-Look, zwei Lichter von vorn (neutral weiß); Kopf wird auf 24 cm Höhe und in die Mitte gepasst. Zoom (Abstand der Kamera, Thema): Start 22 cm, nah 14, fern 60 – Kopf und Hals füllen am Start etwa 80 % der Höhe (vorher 38 cm: 45 %; bei 20 cm waren es 90 %). Hintergrund ein ruhiger warmer Braunton aus dem Thema (`vorschau_grund`, auch der Rahmen), nicht fast schwarz. Farben, Lichter, Zoom und Empfindlichkeit im Thema. | selbst entschieden 02.12.2026, geändert 03.12.2026 |
| Haut-Richtung | `haut_helligkeit` gilt wie im Kern: 0 = dunkel, 255 = hell. Startwert, Schnellfelder (hell bis dunkel = Gen hoch bis niedrig), Regler und Kopf zeigen dieselbe Farbe aus `EditorStil.HautAusGenen`. | Fehler behoben 03.12.2026 |
| Feste Größe | Jeder Reiter (Gesicht, Haut, Porträt) liegt im selben festen Rahmen und rollt notfalls (Haut und Porträt in `ScrollContainer`), die Tafel springt beim Reiterwechsel nicht; Hinweistexte im Reiter Porträt sind schmaler (`hinweis_schmal`). | 03.12.2026 |
| Tooltips an Reglern | Regler tragen das Meta `Tooltips.NichtFesthalten`: Ziehen oder Verweilen heftet ihren Tooltip nicht fest (T und mittlere Maustaste gehen weiter); sonst bleibt das Verhalten unverändert. | 03.12.2026 |
| Hinweis „Volk geändert“ | Nur nach einem echten Wechsel von Volk oder Geschlecht, nachdem Schritt 2 gesehen wurde; `NeuStart` beim Öffnen von „Neue Partie“ setzt zurück. | 03.12.2026 |
| Fokus | Tab, Pfeile und Esc nur in den neuen Tafeln (`FocusMode.All`); der Rest des Hauptmenüs bleibt ohne Fokus. Pfeil links/rechts dreht den Kopf, wenn die Vorschau angewählt ist. | selbst entschieden 02.12.2026 |
| Kopf fehlt | Gibt es für Volk und Geschlecht keinen Kopf (keine Zeile, kein Modell), zeigt die Vorschau einen Hinweis statt eines leeren Bildes; die Partie lässt sich trotzdem starten. | Teamleiter 02.12.2026 |
| Ohren | Kopf, Körper und Ohren nutzen dieselbe Hautlogik: Die Ohrnetze der Elben (`…_Elbenohr_L/R`) und Orks (`…_Ohr_L/R`) haben ein eigenes Material ohne „_Haut“; sie bekommen denselben Shader mit eigener Albedo und Normalmap, ohne Maske (alles Haut), Bezug zuerst der des Kopfes, optional `hautbezug_ohr` in `editor_koepfe.json`. Lippen, Augen, Brauen, Bartansatz, Narben und Hauer bleiben. Menschen, Zwerge, Halblinge und Oger haben die Ohren im Kopfnetz (schon gefärbt). | Nutzer 03.12.2026 |
| Menschenköpfe | Alle acht verwenden die rohe Tripo2-Albedo vom 14.12.2026 mit ursprünglicher Schattierung. Maske und OKLab-Hautbezug stammen aus derselben 2048er Textur vor der Angleichung des Halsrands. | 14.12.2026 |
| Hautfarbe der Vorschau | Mit dem Hautfarben-Shader des Kopfpakets (Zielfarbe in sRGB); Gen → Farbe ist vorläufig eine Mischung aus vier Farben des Themas. | selbst entschieden 02.12.2026 |

### Charaktereditor, Feinschliff (Branch phase5/editor-feinschliff)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zufall, Zurücksetzen | Zwei Knöpfe unter der Vorschau. „Zufall“ würfelt alle Gesichts- und Hautgene innerhalb der Spanne des Volkes (Kopfform bleibt, freie Hautfarbe fällt weg, verbotene Mischungen werden neu gewürfelt; Oberflächenzufall, der Kern bekommt fertige Werte); „Zurücksetzen“ = Vorschlag des Volkes. Keine Zahlenanzeige, kein Controller. | Nutzer 03.12.2026 |
| Lippen | `lippen_anteil` 0,6 steht in `editor_koepfe.json` (`EditorKoepfe.LippenAnteil`), nicht im Code. | Nutzer 03.12.2026 |
| Layout | Maße im Thema kleiner (Tafel 960, Spalten 420, Regler dehnen sich); passen Vorschau und Reiter nicht nebeneinander (logische Breite unter Bedarf + `tafel_rand`), stehen sie untereinander (`CharaktereditorAnzeige.Anpassen`, die Reihe ist ein `BoxContainer`) und die Mindestbreite der Tafel gibt nach: kein waagrechtes Rollen. | 03.12.2026 |
| Tooltip an Reglern | Meta `Tooltips.NaheMeta`: der Tooltip steht direkt unter (sonst über) dem Regler, rechts von der Hand, statt rechts neben dem ganzen Handbild. | 03.12.2026 |
| Mauszeiger | Der statische Handler `PopupMerken` hängt nur einmal am Baum (Zähler), keine Meldung „node_added is already connected“ mehr. | 03.12.2026 |
| Orks und Oger | Nicht spielbar (Nutzer 03.12.2026): Kein Offen-Punkt mehr für die fehlenden Ork- und Ogerfrauen. | Nutzer 03.12.2026 |
| Sechs neue Gene | In `editor_gruppen.json` bei Augen, Nase, Wangen und Mund, Kiefer und Kinn, Hauer und Ohren eingeordnet. | 03.12.2026 |
| Gruppe „Ohren“ | Die Gruppe „Hauer und Ohren“ heißt „Ohren“, wenn kein Hauer-Regler angeboten wird (`name_ohne` in `editor_gruppen.json`). | 03.12.2026 |
| Hochformat | Untereinander stehen Vorschau (`vorschau_hoehe_schmal`) und Reiter (`blatt_hoehe_schmal`) niedriger; „Zurück“ und „Partie beginnen“ liegen ohne Rollen im Bild (1224×2860); bei 1200×675 rollt die Tafel. | 03.12.2026 |
| Tooltip am Rand | Würde der Tooltip am Regler unter der Hand liegen, steht er über dem Regler. | 03.12.2026 |
| `--portraets` | Kein Fehler im Code: Mit `--charaktereditor=2` hält es Volk, Geschlecht und Regler; ohne diese Option setzt der Editor zurück (jetzt in `STARTOPTIONEN.md`). | 03.12.2026 |

### Talentbaum (PR #623)

| Thema | Entscheidung | Datum |
|---|---|---|
| Oberfläche | Die Einrichtung öffnet über Kurzübersicht bzw. Wohnhaustafel und drinnen über das Fach „Talentbaum“, auch im eigenen Wohnhaus. Die Werkzeugwand bleibt erreichbar. Die Kurzübersicht blendet den Knopf bei fehlendem Katalog aus. | 13.12.2026 |
| Gestaltung | `TalentbaumAnsicht` nutzt das gemeinsame `fenster_thema.tres`, die vorhandenen Holzschnitt-Icons und den Rollbereich unter der Zeitleiste. Gold ist kaufbar, Grün vorhanden, Grau gesperrt, Rotbraun vorübergehend nicht verfügbar. Nur goldene Knöpfe senden Befehle. Die Lebensweise nutzt dasselbe Raster mit Punkten. | 13.12.2026 |
| Hinweise | Das ganze Feld eines Stücks trägt den festheftbaren Hinweis. Bei Kassenänderungen bleibt die Quelle auch im Wohnhaus erhalten. Beim Halten der Maustaste wartet der Neuaufbau. Hausapotheke und angestellter Hauswächter haben eigene Beschriftungen. | 13.12.2026 |
### Haar H4 (PR #621)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auswahl | Im Reiter „Bart“ stehen zuerst „Kein Bart“ und die Vorschläge für Volk und Geschlecht, dann alle elf Formen in Katalogreihenfolge. Beide Listen markieren dieselbe Wahl. Das gemalte Porträt bleibt eigenständig. | 13.12.2026 |
| Z-1 | Nur die Kernregel sperrt Einträge. Elben und Menschen- und Halblingfrauen sehen die Formen grau mit dem Grund aus dem Kern. Zwerginnen sowie Männer der Menschen, Zwerge und Halblinge können jede Form speichern. Die Haarfarbe ist für alle verfügbar. | 13.12.2026 |
| Vorschau | H3 zeigt auf Zwerg, Mann, Kopf 1 den Vollbart mit Goldzöpfen und den Kurzbart. Bei fehlender Vorschau bleibt die Wahl erhalten. Der Hinweis steht über der Liste. Ein Farbwechsel färbt Strähnen, Zöpfe und Haut-Decal ohne Neubau. | 13.12.2026 |
| Werte | Die Bartfarbe folgt zunächst den Haargenen und wird mit der ersten eigenen Änderung unabhängig. Helligkeit und Rotanteil liegen im Volksrahmen. Nur das sichtbare Wuchsgen geht mit, die Länge ist kein eigener Katalogwert. Übergabe mit `NeuePartie` wie in H2. | 13.12.2026 |
| Bart wie Haar | Beschlossen und eingebaut. Der Knopf neben der Bartfarbe setzt nur den eigenen Farbwert auf `null`. Der Bart folgt wieder beiden Haargenen. Bei bestehender Kopplung ohne Prüffarbe ist der Knopf grau. | 13.12.2026 |
| Farben H4-2 | Dunkelbraun kühler, Rot als gedämpftes Kupferbraun. Referenz für Blond ist der sichtbare Honigton im Klicktest. Beim Übergang vom Farbfeld zum Shader die Farbe einmal linearisieren und als Zahlenvektor übergeben. Kein Filmic, Haut und Licht bleiben unverändert. | 13.12.2026 |
| Kamera H4-2 | Auf Nutzerwunsch orthografisch. Ersetzt den Abstandszoom vom 03.12. Mausrad und Plus/Minus ändern die Bildhöhe im Rahmen des Themas. Links ziehen dreht weiterhin. Bei 41d bekommen die drei Goldzöpfe unten zusätzlichen Platz. | 13.12.2026 |
| Prüfung | `--editorreiter=bart` oder `3`, zusammen mit `--charaktereditor=2`. Nach H4-2 Farben, Zoom und vollständigen Vollbart bei 1080p, 21:9 und Steam Deck erneut prüfen. | 13.12.2026 |

### Kopfbewegungen im Charaktereditor (PR #634)

| Thema | Entscheidung | Datum |
|---|---|---|
| Vorschau | Neun ruhige Folgen für alle Völker mit kurzen Blicksprüngen, sechs unterschiedlich betonten Silben und schiefem Lächeln bis in die Augen. Keine direkte Wiederholung, Seitenwechsel nach Zufall. Die Figur atmet durchgehend. In den Pausen von 3,5 bis 8 Sekunden blinzelt sie und wechselt ab und zu den Blick. Der Halsansatz bleibt fest. `--kopfidle=0` hält still, `1` bis `6` wiederholen eine Folge, `7` spiegelt das Beobachten. `8` bis `10` zeigen Nachdenken, Überraschung und Zufriedenheit, `11` eine Pause. | 14.12.2026 |
| Bartansatz | Kinn, Wangen und Oberlippe führen die Strähnen über die Mimik ihrer eigenen Hautdreiecke. Der bewegte Mundrand bleibt frei. Die Zöpfe schwingen weiter. | 15.12.2026 |
| Hals | Die Augen führen die Bewegung an. Beim Beobachten folgen die Drehung bis 12 Grad, die Neigung bis 5 Grad und die gleichseitige Braue. Der untere Halsrand bleibt stehen. Beim Drehen von Hand bewegt sich die ganze Büste. | 14.12.2026 |
| Bart und Mimik | Gemeinsame Haltung unter der manuellen Drehung. Die Mimik folgt den Formschlüsseln des geladenen Kopfes. Kinn, Zopfansätze und Lippenhindernis folgen den vorhandenen Bartdaten. | 14.12.2026 |
| Wimpern | Bei z_m1, z_m2, z_w1, z_w2 und z_w3 ziehen einzelne Wimpern beim Lidschlag weit aus der Form. Bis zur Freigabe einer Modellkorrektur blendet die Vorschau dort nur die Wimpern beim Schließen weich aus. | 14.12.2026 |

### Vorschau Begleitschutz (W-3)

| Thema | Entscheidung | Datum |
|---|---|---|
| Eskorte | Betriebsverwaltung und Transportmenü zeigen je Stufe den Lohn, die Verlustchance je beladener Umlandfahrt und den erwarteten Warenverlust zum aktuellen Marktpreis. Für mehrere Karren werden Lohn und Verlust addiert. Die Prozentzahl gilt für einen Karren. | 20.12.2026 |
| Hinweise | Die Tafel nennt Tagesphase, Stadtfahrt und fehlende Geleitstube. Der Tooltip nennt nur wirksame Schutzmittel. Die Rechnung nutzt die Gewichte der Banden und alle Faktoren des Zufallsüberfalls. Die Kalkulation der KI bleibt unverändert. | 20.12.2026 |

### Stil der Oberfläche (PR #695)

| Thema | Entscheidung | Datum |
|---|---|---|
| Holzschnitt | Höchstens noch für Hintergrundbilder und manche aufschlagbare Bücher, nicht mehr im normalen Interface. Bestehende Holzschnitt-Teile bleiben, bis sie umgebaut werden; neue Tafeln, Symbole und Bilder nicht mehr im Holzschnitt. | 23.12.2026 |
| Interface | „Zunftlade“: abgenutztes echtes Holz, Rand aus Stein, richtiges Pergament, kein Metallrahmen. Vor dem Umbau Entwürfe zeigen. | 23.12.2026 |
| Symbole | Gemalt und plastisch, passend zur 3D-Welt, wie die Charakterzug-Medaillons. | 23.12.2026 |
| Text | So wenig Text wie möglich, ohne Wichtiges zu verlieren. | 23.12.2026 |
| Porträts | 3D-Köpfe mit Oberkörper (in Planung); gemalt bleiben vorerst Kinder. | 23.12.2026 |
### Mauszeiger: die Hand zeigt, was ein Klick tut (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Lage des „?“ (MZ-3) | Bleibt genau wie heute (`MarkeFaktor`/`MarkeVersatz` unverändert); das Zeichen selbst (längerer Haken, glänzendes Gold) macht der PC. | 23.12.2026 |
| Bauhammer | Bleibt in der Hand, solange das Baumenü offen ist, auch nach dem Schlag; bei ungültigem Platz wackeln Hammer und Hand stark. | 23.12.2026 |
| Gesperrt und nur lesen | Ein Klick auf Gesperrtes oder nur Nachlesbares lässt Tooltip und „?“ stehen. Abgeschaltete Knöpfe, die nur informieren (gekauftes Talent, Auskunftszeile), sind nicht gesperrt: Meta `Mauszeiger.NurLesen`. | 23.12.2026 |
| Finger und „?“ (MZ-1, MZ-13) | Tooltip vorhanden = Zeigefinger mit „?“, ob anklickbar oder nicht (z. B. Charakterzug-Symbole, deren Werte im Tooltip stehen). Anklickbar ohne Tooltip = Zeigefinger ohne „?“. Weder noch = lose Ruhe-Hand. Beim Ziehen, Winken, an der Tür, im Textfeld und auf dem Stammbaum nie ein „?“. Knöpfe sollen an sich keine Tooltips haben: selbsterklärende verlieren ihn (eigener Auftrag eines anderen Mitglieds). | 23.12.2026 |
| Gesperrt (MZ-2, MZ-6) | Mit Tooltip Zeigefinger mit „?“; ein Klick wackelt kurz „Nein“. | 23.12.2026 |
| Bauhammer im Einbau (MZ-7 bis MZ-11) | Wechsel zum Hammer beim Öffnen, ein bis drei ruhige Zwischenbewegungen, Schlag beim Bestätigen, Wackeln beim unpassenden Platz. Über Tooltips steht das goldene „?“ aufrecht an seiner gewohnten Stelle vor der Faust. | 23.12.2026 |
| „?“ bei festgeheftetem Hinweis | Solange die Maus auf der Quelle steht und ihr Hinweis offen ist, auch festgeheftet, bleibt das „?“ (Fehler aus dem PC-Test, Regel MZ-13). | 23.12.2026 |
| Merge (MZ-12) | Noch nicht mergen: erst mit Bauhammer und goldenem Fragezeichen. | 23.12.2026 |
| Bewegungen (MZ-4, MZ-5) | Faust am Mauspunkt, Tippen kürzer und deutlicher ohne Verzögern des Klicks, kein Winken im Ladebildschirm. | 23.12.2026 |

### Texte an die Regeln angepasst (PR #…)
### Texte an die Regeln angepasst (PR #696)

| Thema | Entscheidung | Datum |
|---|---|---|
| Orks und Oger | Sie werden nie als Frauen gewürfelt (`VolkTexte.NurMaenner`). Der Zufallswurf bleibt, damit die Reihe gleich weiterläuft. Arbeiter in alten Spielständen behalten Name und Geschlecht. | 22.12.2026 |
| Texte | Lexikon, Ladetipps, Meldungen, Tafeln und Spielbuch folgen dem Kern, nicht umgekehrt. Der Schiffshandel bleibt im Lexikon und trägt den Hinweis „ruht zurzeit“. | 22.12.2026 |
| Artikel | Sätze mit Betriebs- und Berufsnamen aus den Daten kommen ohne Artikel aus („gehört zum Beruf Schmied“, „Für den Neubau (Kapelle)“). | 22.12.2026 |
| Beruf erlernen | Die Meldung heißt „erlernt den Beruf …“. Das alte Muster in `meldungen.json` bleibt für Verläufe aus alten Spielständen. | 22.12.2026 |
| Mahnung, Kredit | „Kredit aufnehmen“ öffnet die Tafel des eigenen Wohnhauses im Reiter Geld (vorher die Banktafel in der Werkstatt). Dort nimmt man Kredite auf, und so sagt es der Brief. Geht auch ohne eigenen Betrieb. | 23.12.2026 |
### Porträt, Versehrungen (VS-1, Abnahme 5)

| Thema | Entscheidung | Datum |
|---|---|---|
| Versehrungsebene | `PortraetAnzeige` merkt den letzten Stand und wendet ihn in `_Ready` und nach dem Entstehen des 3D-Kopfs erneut an; die Ebene liegt immer obenauf, auch wenn `Zeigen` vor `AddChild` aufgerufen wird. Gleicher Stand wird nicht neu gesetzt (die Lade fragt jedes Bild); wechselt ein stehendes Porträt Alter oder Stand, hängt es die Tooltip-Zeile wieder an. Gezeigt: Klappe (gemalte Menschenbilder, 3D-Kopf), Wickelzeichen unten für den Beinbruch; Tooltip nennt beides. | 22.12.2026 |

### Marktfenster „Verkaufstisch“, Bausteine (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Stil | Bruchstein mit Moos als Fensterrand, Pergament mit eingerollten Ecken, keine berechneten Schatten (in die Bilder gemalt), keine runden Ecken, wenig Text. | 23.12.2026 |
| Stahlrahmen | Der dünne Stahlrahmen am Warenbild ist die einzige Ausnahme von „kein Metallrahmen“ (Nutzerwahl, kein Fehler). Ohne Nieten, Kanten leicht ungerade; Grün und Grau in der kleinen Fassung nachgetönt. | 23.12.2026 |
| Wertigkeit | Kleinste Werkstattstufe, die die Ware herstellt (schlicht ohne, gut 1, edel 2, kostbar 3); Gold ist als einzige Ausnahme kostbar. Abgeleitet, kein Datenfeld. „Wertigkeit auch als Punkte“ unter Barrierefreiheit, Standard aus. | 23.12.2026 |
| Tooltips | Im ganzen Spiel eckig, rgba 14,11,9 mit 90 %, 1 px grau (#B9B4A8); nur bei Waren in der Farbe der Wertigkeit. | 23.12.2026 |
| Aktionspunkte | Bleiben als „AP“ geschrieben, kein Symbol. | 23.12.2026 |

### Marktfenster „Verkaufstisch“, das Fenster (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Altes Fenster | Entfällt ganz, auch für alte Partien mit selbst fahrenden Karren; deren Handelsauftrag ist im Marktfenster nicht mehr zu sehen. Laden bleibt möglich, Kernregeln unverändert. | 23.12.2026 |
| Kopfzeile | Titel, „Kein Karren am Markt“ mit „Karren schicken“, Ähre und Waage (nur wenn es etwas zu sagen gibt, Text im Tooltip), Uhr, Kasse, Nadel, „?“, „✕“. Beim Wechsel mit/ohne Karren springt nichts. | 23.12.2026 |
| Zwischenzeilen | Rohstoffe, Zwischenwaren, Fertigwaren klappen per Klick oder Enter zu und auf; gemerkt, solange die Partie läuft, nicht im Spielstand. Grund ganz durchsichtig, darum rollen sie mit, statt oben stehen zu bleiben. | 23.12.2026 |
| Menge | Ein Feld für Kauf und Verkauf; „alles“ setzt die Menge auf das Geladene. Unter „Verkaufen“ steht der Erlös nach dem eigenen Steuersatz. | 23.12.2026 |
| Kaufpreis | Wie im Kern: reiner Marktpreis ohne Händlerspanne (der Entwurf rechnete mit Aufschlag). | 23.12.2026 |
| Karren | Pfeile und Aufklappmenü (Bild, Name, Betrieb, Ladung) erst ab zwei Karren am Markt oder Hafen. | 23.12.2026 |
| Meldung | Die Verkaufsmeldung des Karrens nennt, was nach Steuer in die Kasse kam, und die Steuer (kleine Textänderung im Kern, Buchung unverändert). | 23.12.2026 |
| Festgeheftete Tooltips | Schließen, wenn ihr Fenster zugeht oder verdeckt wird oder ein Menü aufgeht; durch Verweilen geheftete auch bei jedem anderen neuen Fenster. | 23.12.2026 |
| Wenig Platz | Passt das Fenster nicht zwischen Zeitleiste und untere Leiste, bekommt es eine Mindesthöhe und liegt darüber; kleine Bilder, schmale Spalten, zuletzt rollt rechts oben. Menge, Kaufen und Verkaufen bleiben stehen. | 23.12.2026 |
| Gruppenköpfe | Band in Großbuchstaben über dünner Linie, Grund weiter durchsichtig (Entscheidung oben); zuklappbar. | 23.12.2026 |
| Hinweise an Knöpfen | Selbsterklärende Knöpfe (alles, ✕, Pfeile, +, −, Kaufen) ohne Tooltip; nur gesperrt steht der Grund da. | 23.12.2026 |
| Knöpfe | UI-44/45: gebläutes Eisen, außen schnurgerade und eckig; von Hand gehämmert nur die Fase des blauen Eisens (Hauptknopf mit glattem Messingrand), keine Nieten; +, −, Nadel, ?, × und Pfeile quadratisch. Gemalt im Spiel in der gebrauchten Größe (`SchmiedeKasten`, `Schmiedekante`), gilt für alle neuen Fenster. | 23.12.2026 |
| Vertiefungen | Durchsichtige Kantenbilder ohne eigenes Holz (nur Gulden und das Feld rechts), die Maserung dahinter läuft durch; Licht überall von oben links. Die Eiche im Fenster hat keine Bretterfugen, sonst liefen sie durch Schrift und Knöpfe. | 23.12.2026 |
| Wahl des Karrens | Gemerkt wird der Karren selbst, nicht seine Nummer. Fährt er weg, sind die Knöpfe gesperrt, bis die neue Wahl steht. | 23.12.2026 |

#### Klicktest am PC

Grundaufruf: `<Godot 4.7.2 mono> --path game -- <Optionen>` (nach `dotnet build game`).

| Zustand | Optionen | Prüfen |
|---|---|---|
| Kein Karren | `--markt=1` | Warnung in der Kopfzeile, großes Warenbild; „Karren schicken“ öffnet das Transportmenü |
| Karren da | `--entwickler=1 --karrenammarkt=Eisen:10 --spulen=300 --markt=1` | Beträge, Ladebalken; kaufen, verkaufen, „alles“; „12“ tippen und gleich klicken; bei Tempo 4 tippen |
| Nicht bezahlbar | `--vermoegen=20 --entwickler=1 --karrenammarkt=Eisen:5 --spulen=300 --markt=1` | „Es fehlen …“ am Knopf Kaufen |
| Karren voll | `--entwickler=1 --karrenammarkt=Eisen:15 --spulen=300 --markt=1` | „Karren voll“ |
| Markt zu | `--entwickler=1 --karrenammarkt=Eisen:5 --spulen=1020 --markt=1` | Uhr in Warnfarbe, „Markt zu bis 8 Uhr“ |
| Mehrere Karren | `--vermoegen=5000 --karren=Pferdekarren,Großer_Pferdekarren --entwickler=1 --karrenammarkt=Eisen:10 --spulen=400 --markt=1` | Pfeile, Aufklappmenü, Esc schließt nur das Menü |
| Marktmeister | `--amt=Marktmeister --entwickler=1 --karrenammarkt=Eisen:10 --spulen=300 --markt=1` | Waage mit Tooltip, Steuer im Tooltip von „Verkaufen“ |
| Ernte und Lagen | `--spulen=1500 --markt=1` | Ähre mit Tooltip (falls Ernte oder Lage vorliegt) |
| Punkte | zusätzlich `--wertigkeitpunkte=1` | Punkte an den Warenbildern |
| Größen | Fenster 1280×800 bis 2560×1440; `--uigroesse=150` und `200` | Knöpfe erreichbar, nichts abgeschnitten („Blume der Zwietracht“) |

Dazu: Liste rollen und warten (Stelle bleibt), Rad am Listenende (Stadt zoomt nicht), Zwischenzeile zuklappen (gewählte Ware bleibt), M, Tab, Pfeile (Kamera steht), Enter, Esc, Leertaste nach einem Klick (Pause, kein zweiter Handel), Nadel und dann eine andere Tafel, Tooltip mit T festheften, alten Spielstand mit `--laden=…` öffnen.

### Kurze Interface-Texte (PR #…)

| Frage | Entscheidung |
|---|---|
| Wie viel Text? | So wenig wie möglich; Erklärungen als Tooltip, Namen, Kosten, Warnungen und wichtige Zahlen bleiben sichtbar (Nutzer 23.12.2026) |
| Anrede (UI-24) | In Fenstern und Tooltips ohne Anrede, sonst „ihr“ klein; „Ihr/Euch“ nur in Briefen mit Absender; nie „du“ |
| Geleit (UI-25) | Überall „Geleit“ in Spielertexten; Namen in Daten, Befehlen und Spielstand bleiben |
| Aktionspunkte (UI-26) | „AP“, kein Symbol |
| Hilfe F1 (UI-27) | Nur Tastenliste und Knopf „Lexikon (L)“ |
| Neue Symbole | Gibt es noch nicht; bis dahin das kurze Wort |
| Karren | Neue Partien fahren selbst; Lexikon und Tooltips beschreiben das zuerst |
| Tooltips an Knöpfen (MZ-13, MZ-14) | Nur an gesperrten Knöpfen (mit Grund) und an Knöpfen, deren Folgen, Kosten oder Gefahren nicht draufstehen; Einstellungen mit Wirkung auf Bild oder Leistung zählen dazu; Symbolknöpfe nur, wenn die Bedeutung nicht allgemein bekannt ist. Tooltips an Symbolen, Werten und Anzeigen bleiben (Nutzer 23.12.2026) |

### Würfeln um die Startplätze (Schritt O1-Tafel und O2)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wann | Jede neue Partie aus dem Menü, auch allein gegen Rivalen; kein Überspringen. Probepartie, Tests und Startoptionen wie bisher (`--wuerfeln=1` zum Einschalten) | 23.12.2026 |
| Tafel | Nach dem Würfeln alle Häuser mit Wappen, Augen beider Würfel, Meier und Pasch benannt, Reihenfolge, Gleichstand sichtbar; dann „Weiter“ | 23.12.2026 |
| Setzen | Reihum; gesetzte Häuser stehen sofort richtig da, mit Name und Wappen. Rivalen mit 1 s Pause je Gebäude; die Kamera schwenkt nur, wenn das Gebäude außerhalb des Bildes liegt | 23.12.2026 |
| Vollansicht | Nutzer: „kein Fenster […], in dem man schon die Spielwelt sieht, sondern […] eine komplette Vollansicht“. Beim Würfeln, Stechen und Ergebnis füllt der Holztisch das ganze Bild, das Brett liegt genau in der Mitte, der Becher rechts, die Kerze links. Keine Spielwelt, keine Leisten; Spielmenü (Esc), Lexikon (L) und der Hinweis am „?“ gehen wie bisher, hinter dem Menü ruht der Becher. Die Stadt kommt erst nach „Weiter“ | 25.12.2026 |
| Liste | Nutzer, WU-16: erst zum Schluss, als Fenster über dem Tisch. Solange gewürfelt wird, gibt es keine; bei Gleichstand nennt eine Zeile auf dem Tisch, wer sticht. Titel und Zeile verschwinden, solange die Würfel rollen und die Kamera an ihnen steht | 25.12.2026 |
| Stil | Ergebnisfenster und Leiste aus den Bausteinen des Marktfensters: Steinrand, dunkles Holz, Pergament nur für die Liste, Knopf aus blauem Stahl; Erklärung nur am „?“. Titel und Zeile stehen ohne Kasten auf dem Holztisch, hell mit dunkler Kante | 25.12.2026 |
| Bildformate | Der Tisch endet nirgends, von 5:4 bis 32:9 (Test). In schmalen Bildern geht die Kamera so weit zurück, dass Becher und Kerze ganz zu sehen sind. Passt das Ergebnisfenster nicht, wird es als Ganzes kleiner gezeichnet, nichts rollt (acht Häuser mit dreimal Stechen bei 200 % auf 1280 × 800: 77 %, ohne Größe nach Fensterhöhe 58 %). Die Leiste beim Setzen nennt auf sehr niedrigen Bildern nur das Haus am Zug beim Namen und liegt auf der Zeitleiste | 25.12.2026 |
| Ohne Rivalen | Es gibt keine Reihenfolge zu zeigen: Tisch und Ergebnisse entfallen, der Spieler setzt gleich. Gegen Rivalen bleibt es beim Würfeln ohne Überspringen | 24.12.2026 |
| Ungültiger Wurf | „Der Wurf gilt nicht. Noch einmal.“ steht auf dem Tisch, bis die Hand wieder nach dem Becher greift | 24.12.2026 |
| Vom Tisch in die Stadt | Nutzer, WU-25: „die Kamera auf diesen Stadtplan zoomt, dann ist das ja aber wie so eine Schwarzblende. Und dann geht die Schwarzblende wieder zurück und man ist dann in der richtigen Spielszene.“ Nach „Weiter“ fährt die Kamera 2,7 s auf den Plan zu, in der letzten knappen Sekunde wird es schwarz. Die Stadt wird nicht gezeichnet, solange der Tisch zu sehen ist; erst nach zwei ganz schwarzen Bildern beginnt sie, und wenn drei ihrer Bilder in Folge ruhig waren, wird es in 0,8 s hell (auf die Stadt wartet es höchstens 8 s, gezählt ab ihrem ersten Bild). Erst dann setzen die Häuser reihum (`Stadtblende`, Test). Der Mauszeiger geht mit dem Bild unter und kommt mit ihm wieder; öffnet der Spieler dabei ein Menü oder Fenster, ist er sofort da. Hinter dem Spielmenü läuft die Blende zu Ende. Der Nutzer hat den Film gesehen (WU-28): „Gefällt dir der Übergang mit dem Stadtplan so?“ – „Ja“ | 25.12.2026 |
| So lange ist es schwarz | Gemessen in Echtzeit (NAS, Vulkan, 1600 × 900): Köln 0,33 bis 0,37 s, Probestadt 0,43 bis 0,56 s, Greybox-Stadt auf „Niedrig“ 0,13 s; mit voll belegter NAS 2,4 bis 2,8 s; beim allerersten Start (leerer Shader-Speicher) 1,2 s in Köln und 0,3 s in der Probestadt. Danach in Köln kein Bild über 62 ms bis zum ersten Haus. Damit das so bleibt, rechnet die Stadt hinter dem Ladebildschirm fertig, solange er auf Plan und Würfel wartet; vorher backte sie die Füllung der Restflächen erst im Aufhellen (bis 50 ms je Bild, und die Dinge sprangen ins Bild) | 26.12.2026 |
| Leertaste | Greift nicht nach dem Becher, solange über dem Tisch ein Fenster offen ist (Lexikon, Markt, Rat …); dasselbe gilt für A am Controller. Bewirkt sie am Tisch gerade nichts (die Würfel rollen noch), schaltet sie auch nicht ungesehen die Pause um | 25.12.2026 |
| Mitten darin geladen | Nach dem Laden steht eine Partie sonst in der Pause des Spielers. Beim Würfeln und Setzen nicht: Dort hält das Spiel die Zeit selbst an, die Leertaste wirkt nicht, und die Bürger kämen nach dem letzten Gebäude nie (`Wuerfeltafel.PauseNachDemLaden`, Test) | 25.12.2026 |
| Pause vor dem ersten Takt | Öffnet der Spieler gleich nach dem letzten Gebäude das Spielmenü, oder lädt er einen dort gespeicherten Stand, steht die Zeit in seiner Pause. Die Bürger ziehen aber erst mit dem ersten Takt ein: Der Einzug lässt die Pause bis dahin ruhen, danach gilt sie wieder (`Wuerfeltafel.PauseRuhenLassen`, Test) | 25.12.2026 |
| Ins eigene Haus | Wer schon gesetzt hat, darf hinein, während die anderen noch setzen: Die Rivalen setzen weiter, die Kamera bleibt im Raum, und nach dem Einzug der Bürger steht man noch in der Stube (Klicktest) | 25.12.2026 |
| Kein Halt beim Setzen | Je Gebäude steht eine Zeile `[platzwahl]` im Protokoll (Rechenzeit des Befehls, längstes Bild). Drei Ursachen, alle vorgewärmt: das erste Modell jeder Werkstatt (Köln, sieben Rivalen, NAS ohne Bild: Bild 4,9 bis 7,2 s, jetzt 0,4 bis 0,9 s) und das erste Wohnhaus je Volk (Probestadt mit Bild, NAS unter Last: 4,6 s, jetzt 1,2 s) stehen hinter dem Ladebildschirm schon einmal in der Stadt; den Beginn der KI beim letzten Gebäude übersetzt .NET erst beim ersten Mal (Befehl 0,54 s, jetzt 0,36 s), das rechnet eine Kopie der Partie während des Würfelns im Hintergrund durch (`Startprobe.cs`; die echte Partie läuft danach Zahl für Zahl gleich, Test). Was bleibt, trifft jedes neue Gebäude (Gärten, Gras, erste Karren und Passanten) und steht als offener Punkt bei der Darstellung | 25.12.2026 |

### Lexikon berichtigt (PR #…)

| Frage | Entscheidung |
|---|---|
| Feste Zahlen | Werte aus `wirtschaft.json` als `{wert:…}`; für Spieler unwichtige Zahlen gestrichen |
| Fehlende Begriffe | Kurze Einträge (höchstens drei Sätze); „Bauplatz“ entfällt, dafür „Bauzone“ |

### Lagerfenster im Stil des Marktfensters (PR #…)

| Frage | Entscheidung des Nutzers (23.12.2026) |
|---|---|
| Lager und Produktion | getrennte Fenster (FE-2 nein) |
| Ein Klick | öffnet gleich das große Fenster (FE-1) |
| LA-1 bis LA-4 | rechte Seite wie im Entwurf; Regale in der Kopfzeile; „Karren schicken“ bei voller hergestellter Ware; Stern nur Anzeige |

### Werkstattfenster: Produktion und Lager in einem (PR #…)

| Frage | Entscheidung des Nutzers (23.–25.12.2026) |
|---|---|
| PF-6 | Entwurf A: je Ware ein Kasten mit Bild, Zutaten, Bestand, Gewinn, Stern und Fortschritt, die Arbeiter darunter |
| PF-11 | Keine Tischbeine („das sieht auch echt komisch aus“): nur die Kästen je Ware, darunter die Arbeiter als Porträts |
| PF-8 | Der Knopf „Lager“ öffnet bei Werkstätten dasselbe Fenster (ersetzt FE-2 „getrennte Fenster“) |
| PF-9 | Zurückhalten als kleines Schloss an der Ware, nur mit Verwalter |
| PF-10, PF-3 | „Karren schicken“ auch mit leerem Karren, um fehlende Zutaten zu kaufen; der passende Knopf steht neben der Warnung |
| PF-2 | Arbeiter wie in „Die Gilde 1“ zuteilen: erst den Arbeiter anklicken, dann die Ware |
| PF-1 | keine Jahresschätzung |
| PF-4 | Geldleiher und Wache behalten ihr Lagerfenster und bekommen kein Produktionsfenster; „Produktion“ ist dort ausgeblendet |
| Lager (LA-1 bis LA-4) | Regale im Fenster kaufen (Knopf weg, wenn nichts zu kaufen), „Karren schicken“ bei voller Ware, der Stern zeigt die Hauptware |
| Farbe | Rot nur für „steht“ oder „fehlt“; eine Zutat, die vielen Waren fehlt, färbt nicht das ganze Fenster |

Nach dem Prüfbericht (Teamleiter, 25.12.2026): Die Lade zählt bei „Lager N Stück“ das ganze Lager; der Raum-Hinweis am Lagerregal einer Werkstatt
heißt „Klick: Lager der Werkstatt“; der Ladetipp zum Marktfenster nennt die Spalte „Lager“. Bei 1366×768 mit 200 % wird die Lagerleiste flach.

Die Entwürfe B bis H und die alte Produktionstafel sind entfernt. Zu malen wären (bisher im Code gezeichnet, keine neuen Bilder erzeugt):
der Kasten je Ware (gemaltes Holz statt getönter Eichenfläche), Lagerbrett als Regal, ein gemaltes Schloss (heute das Strichzeichen
`symbole/schloss.svg`) und ein gemalter Stern (gefüllt und leer).

### Karrenfenster nach Entwurf D2 (PR #727)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufbau | Ein Fenster statt drei Tafeln: links die Karren nach Standort, rechts Lager bzw. Marktwaren, Ware ziehen; Rechtsklick wählt die Menge (statt Umschalttaste). Karren unterwegs nur ansehen. | 26.12.2026 |
| Plätze und Balken | Lager- und Karrenplätze gleich groß, keine Zeile „… Ladeflächen belegt“; Balken von unten, grün mit Platz, rot wenn voll. | 26.12.2026 |
| Markt | Kauf und Verkauf fragen nach; reicht das Geld nicht, Abbruch mit Meldung als Fenster. | 26.12.2026 |
| Abladen | Nur so viel ins Lager, wie hineinpasst, der Rest bleibt auf dem Karren (auch „Alles abladen“; Kern folgt). | 26.12.2026 |
| Kaufen eines Karrens | Bei Geldmangel gesperrt, der Fehlbetrag steht im Hinweis (wie in der früheren Tafel). | 26.12.2026 |

### Rückfrage auch im Marktfenster (PR folgt)

| Frage | Entscheidung |
|---|---|
| KF-12: Im Karrenfenster fragt das Spiel vor Kauf und Verkauf nach. Soll das bestehende Marktfenster das auch tun? | Ja (Nutzer, 26.12.). Derselbe Baustein (`Rueckfragefenster`), ohne Einstellung zum Abschalten. |

### Karren verkaufen und Preis in der Rückfrage (PR folgt)

| Frage | Entscheidung | Datum |
|---|---|---|
| Karren verkaufen oder abgeben | Erst eine Rückfrage mit Karren, Betrieb, Erlös und Ladung (FE-5), im Karrenhof und unter „Umland → Mehr“; beim Bestätigen wird alles neu geprüft. | 23.12.2026 |
| Preis | Der angezeigte Betrag gilt. Hat er sich beim Klick geändert, wird nicht gehandelt, sondern mit dem neuen Betrag gefragt. | 26.12.2026 |
| Rückfragen | Nur eine offen; die Tastatur bleibt im Blatt und beginnt auf „Abbrechen“; Esc schließt nur, was oben liegt. Ein zweiter Klick innerhalb von 0,4 s bestätigt nichts. | 26.12.2026 |
| Abdeckung | Ist Hilfe, Menü, Lexikon oder ein Brief offen oder liegt etwas über der Frage, nimmt sie keine Taste an; danach beginnt die Tastatur wieder auf „Abbrechen“. | 26.12.2026 |
| Esc | Ein Esc schließt genau eins, das sichtbar Oberste: Einstellungen, Spielmenü, Hilfe, Lexikon, dann Rückfrage, dann Fenster (auch Briefe). Hilfe und Spielmenü samt Einstellungen öffnen über den Fenstern. | 26.12.2026 |
### Zeichenschrift gegen leere Kästchen (PR #…)

| Frage | Entscheidung des Nutzers (25.12.2026) |
|---|---|
| F5 (TP-5): Zeichen wie „⚠“, „✗“, „✔“ fehlen den Spielschriften | Eine kleine Zeichenschrift als Ausweichschrift, an einer Stelle in `Schriften.cs` |

Umgesetzt mit selbst gezeichneten Umrissen (`tools/assets/zeichenschrift_bauen.py`). Die gezeichneten Haken und Kreuze beim Bauen (`Kreuz.Zeile`) bleiben.

### Karrenfenster an die Kernregeln (PR #728)

| Frage | Entscheidung | Datum |
|---|---|---|
| Welcher Karren | Jeder Karrenbefehl der Oberfläche schickt die feste Kennung mit (auch Marktfenster, „Umland → Mehr“ und Werkstattfenster). | 27.12.2026 |
| Bestätigter Preis | Kauf, Verkauf und Karrenverkauf schicken den angezeigten Betrag ungerundet mit, gemerkt beim Anzeigen (`Angebot.Betrag`). | 27.12.2026 |
| Sperren | Lagerplatz und Geld für einen neuen Karren sagt der Kern (`FreierLagerplatz`, `OhneLagerplatz`, `KarrenKaufVerboten`, `KarrenVerkaufVerboten`); beim Warenkauf bleibt die Überschrift „Nicht genug Geld“ im Fenster, der Kern lehnt dasselbe ab. | 27.12.2026 |
| Abladen mit Rest | Mengenfrage und Ziehvorschau nennen, wie viel nicht ins Lager passt; „Alles abladen“ nennt den Rest im Hinweis, der Kern in der Meldung. | 27.12.2026 |
