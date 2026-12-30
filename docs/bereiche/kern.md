# Bereich Kern – Offen und Entscheidungen

> **Archiv:** Ältere und abgelöste Entscheidungen (bis PR #254 und PR #259, dazu PR #288, #294 und #301, am 15.11.2026 die Abschnitte „Hofstellen“ bis „Startaufstellung“ sowie „Dauerhafte Hauschronik“ bis „Domprediger“, am 24.11.2026 „Ratsbaum“ bis „Platzprüfung“ am Ende) stehen in [archiv/kern.md](archiv/kern.md). Weitere gemergte Abschnitte (bis 16.11.2026) stehen **wörtlich** am Ende des Archivs unter „Entscheidungen (gemergt, verschoben 16.11.2026)“ und „… 01.12.2026“ (Hausfarbe bis Feuersteuer), am 05.12.2026 „Ahtnentum“ bis „Dieb und Geldleiher gebremst“ (wörtlich am Ende), am 10.12.2026 „Charaktereditor“ und „Häuserzeilen PR 1“ bis „Berufe global“ (wörtlich am Ende unter „… 10.12.2026“); Verweise in Code und Doku auf Abschnitte dieser Datei gelten auch dort. Zum Arbeiten genügt diese Datei; das Archiv nur bei Bedarf lesen.
> [Archiv vom 15.12.2026](archiv/kern.md#entscheidungen-gemergt-verschoben-15122026) – unter anderem Häuserzeilen, Brandsprung und Talentbaum.
> [Archiv vom 20.12.2026](archiv/kern.md#messungen-verschoben-20122026) – Messung „Eimerkette und Blitzschaden“ (14.12.2026, PR #633).

**Nur der Kern-Chat schreibt hier.** Ausnahme: Ein anderer Bereich darf unter „Offen“ eine Zeile mit „(von …)“ anhängen, wenn er hier etwas braucht.

So wird eingetragen (damit sich die Chats nie an derselben Stelle treffen):
- **Neue Einträge unten im passenden Abschnitt anhängen.** Keine Nummern – die Reihenfolge ist die Zeit.
- **Entscheidungen** als Unterabschnitt `### Thema (PR #…)` mit einer Tabelle `| Thema | Entscheidung | Datum |`.
- **Erledigtes:** die Zeile aus „Offen“ löschen. Was gemergt wurde, zeigt GitHub (Pull requests → Closed).
- Ältere Entscheidungen bis 16.10.2026 stehen im Archiv `docs/ENTSCHEIDUNGEN.md`.

## Offen

- (5) Bauen im Umland (Höfe und Gärten an Vorkommen); Verfall von Leerstand und Sanierungskosten nach Zustand (LEVELDESIGN §3) – Rest aus „Bauzonen, Bauplätze und Sanierung von Leerstand“ nach PR #103
- (6) Multiplayer, Zuschauer-Modus
- (Nutzer) Pausenregeln im Multiplayer: am 27.12.2026 entschieden (unter „Entscheidungen“, Mehrspieler), noch zu bauen (`docs/entwuerfe/mehrspieler-plan-2712.md`, Schritte 2.1 und 2.2).
- (–) Sporadisches Leck beim Beenden im Rauchtest finden: „10 ObjectDB instances leaked“ und „10 RID allocations of type DummyTexture leaked“, im zweiten Start (mit Tafeln), nur auf GitHub, lokal nicht nachzustellen. Der Rauchtest wiederholt solche Funde seit PR #83; die Warnung „1. Versuch“ im Lauf zeigt, wie oft es vorkommt. Befund vom 16.10.: Vor dem Merge von PR #77 kein Fall in 40 Läufen, danach etwa jeder dritte Lauf, auch zweimal hintereinander im selben Lauf. In Schleifen im selben Job (Branch `experiment/leck`, mit und ohne Hinterzimmer, mit Menü-Start davor, mit und ohne `tee`) dagegen 0 von 152 Starts, und mit `--verbose` nie – es hängt am Zeitablauf
- (–) Unfälle und Laune im Umland (Grube, Steinbruch …) und in Betrieben ohne Ware – bisher nur in Werkstätten mit Ware (PR #152)
- (Nutzer) Ohne Karte (`messen 30 20`, Köln) baut die KI nicht, und seit Datenversion 40 gibt es dort keine Werkstatt mehr zu kaufen außer verkauften oder denen untergegangener Häuser: Vermögen der KI-Häuser −9 bis −20 % (PR #162). Das Spiel startet immer mit der Greybox, deshalb keine Änderung; sollte eine Stadt ohne Bauzonen je gespielt werden, braucht es eine Entscheidung (z. B. Werkstätten dort wieder unter `liegenschaften` oder Bauen auch ohne Karte)
- (Nutzer, Balancing) Z6 (Statut C +15–25 %) ist verfehlt, schon vor PR #177 (+2 %, jetzt 0 %): Bei den Warenwerten bleibt der Geselle die beste Kraft – Ziel anpassen oder Statut C stärken
- (Balancing) Einrichtung über 5 Jahren, nicht Teil der Entscheidung zu PR #177: Rechenbretter 8 J., Lederhandschuhe von Wirt und Prediger 9–10 J., Löschfass (die KI gibt fast keine Sabotage in Auftrag)
- (Balancing) Im Bericht misst „Einrichtung simuliert“ seit dem Einrichtungskauf der KI nur den Vorsprung durch den früheren Kauf (die Vergleichspartie kauft zum Jahresende nach); für eine Aussage über die Stücke braucht die Vergleichspartie einen Messspieler ohne Einrichtungskauf (PR #177)
- (Schiffshandel) Die KI handelt nur über den Markt; Ware aus eigenen Lagern verschiffen (Hinfracht) bzw. Rohstoffe für die eigenen Werkstätten heimbringen könnte sie später (PR #199)
- (Balancing) Statisch (Startpreise) außerhalb ±15 %, simuliert im Band: Dieb +19 / +31 / +31 % (die Rechnung kennt Fang und Gericht nicht), Parfumeur +21 / +17 / +16 %, Gardist −26 / −26 / −22 % (ohne Geleit- und Kopfgeld), Wirt ab Stufe 2 −19 / −26 % (Messung 6)
- **Dom als Amt, Kirchen begrenzt:** der Naturglaube der Orks und Oger bekommt keine Kirche (später vielleicht Hain oder Steinkreis). offen: KI-Feinschliff (PR 3/4 des Entwurfs), ob große Städte mehr als eine Kirche je Glaube brauchen (Messung; der Datenwert `kirche.kirchenJeGlaube` steht bereit).
- Der Start mit Anfängern drückt die ersten Jahre: Schmied mit einem Betrieb nach 5 Jahren 4.990 statt 6.833 Gulden, nach 10 Jahren 10.384 statt 13.812; nach 20 Jahren gleichauf (PR #224). Ob das so gewollt ist, zeigt der Klicktest.
- Dolch statt Rapier (PR #232): Der Parfumeur liegt die ersten Jahre unter dem alten Stand (nach 5 Jahren 4.013 statt 5.840 Gulden, 1 von 30 bankrott), weil Diebe das Lager mit Dolchen ausräumen; besser wird es erst mit dem Lagerschutz der Spiel-KI. Statisch liegt er in Stufe 1 bei +16 % – das macht die Blume der Zwietracht (1,87 Gulden je Minute), nicht der Giftdolch.
- (Balancing) Stadtkasse gegen das Ziel aus Balancing 2 („0 bis leicht im Plus“), Mittel aller Jahre mit Datenversion 113: Greybox −368, Probestadt −1.271, Köln +4.650 (112 fast gleich, bis 111 −5.050 / −5.821 / +254).
- (Balancing) Elben verlieren im Mittel aller Berufe etwa 5 % gegen Menschen (Familie und Volk −8 %, Talente +4 %; Haushalt 150, Unterhalt 120 gegen 50 und 40 bei Menschen). Im Rauschen der Einzelberufe, darum nicht geändert; eine Senkung auf etwa 120 / 100 wäre der Hebel.
- (Balancing) Halbling-Dieb und Zwerg-Geldleiher bleiben weit vor dem Menschen (Völkerboni ±3 %, 20 Jahre, 30 Startwerte: Halbling-Dieb +21,8 %, Zwerg-Geldleiher +25,7 %, Halbling-Geldleiher ohne Bonus +21,7 %; Gauner-Regeln: +35,5 / +21,1 / +17,5 %). Ihr Bonus ist nur ±2 %, er erklärt den Abstand nicht; der Rest liegt an Familie, Talenten oder Meinungen – Zerlegung je Jahr im Völkerbericht ansehen (`--voelkerberufe=Dieb,Geldleiher`).
- (Mehrspieler M3) Was heute außer Befehlen den Zustand ändert, muss zu Befehlen im Zugtakt werden, sonst bleibt das Befehlsprotokoll unvollständig: Pause und Tempo sowie die Startoptionen des Klicktests, die Werte direkt setzen. Dazu der Pausen-Takt und der Zugtakt des Gastgebers (Vorschläge unter „Mehrspieler M2“).
- (Erbgut) Angeborene Züge und Erbgut hängen nicht zusammen (Stark ohne Muskelkraft, Schön ohne Gesicht). Empfehlung: erst mit der Darstellung entscheiden, dann z. B. „Stark“ hebt `kraft` beim Würfeln um eine Streuung.
- Ein Betrieb, dessen Platz am selben Knoten des Karrennetzes hängt wie der Markt, bekommt die feste Fahrzeit statt der Mindestdauer (`Karrennetz.Fahrt` gibt dann wie ohne Verbindung keine Stücke zurück). Auf Greybox, Köln und Probestadt kommt das nicht vor.
- (Gelände) Höhenkarten: Am Rand des Bildes entsteht eine Kante, wenn das Gelände daneben anders hoch liegt (Punkte außerhalb bleiben). Eine Option „weicher Rand“ (über N Meter zum vorhandenen Gelände überblenden) wäre klein; erst bauen, wenn Köln mit echtem DGM das braucht.
- (–) Die Ersparnis eines Wegausbaus (`Stadtwirtschaft.GesparteMinuten`) rechnet wie das Spiel in ganzen Minuten; bei kleinen Ersparnissen wird die Rangfolge der Kandidaten der KI dadurch verrauscht (Befund der Prüfung). Ohne Rundung (Clamp auf die Kommazahl) entschiede die KI anders – nur mit Messung ändern.
- (–) Ohne Weg zum Markt gilt die feste Fahrzeit (30 / 120) und ist dann schneller als für einen verbundenen Nachbarn. Die Startbetriebe meldet jetzt die Kartenprüfung (Regel `startweg`, Kölner Regeln), Bauorte nicht; auf den mitgelieferten Karten hat laut der Probe der Prüfung vom 1.11.2026 jeder Bauort einen Weg. Rückfall auf die Höchstdauer wäre die Alternative.
- (–) Köln, Umland: Die Umlandbetriebe der KI-Häuser fahren mit dem Ochsenkarren im Median 263 Minuten (main 116), stehen 16 % still und bringen 1.327 statt 1.506 Gulden im Jahr. Darum liegen die KI-Häuser nach den Werkstatt-Bauplätzen noch 11–13 % unter main (WIRTSCHAFTSMODELL „Werkstatt-Bauplätze und KI nach Fahrzeit“). Möglich wären Umland näher an die Märkte (leveldesign), ein schnellerer Karren der KI (spiel-ki) oder es so lassen (Nutzer).
- (Balancing, Sitzplätze) Seit Datenversion 67 wollen 9–15 % mehr Gäste in die Schänken (bewirtet, ohne Ware, ausgefallen zusammen), Ursache nicht geklärt; vermutlich ist der Kopplungsfaktor mit voller Schänke genau 1, vorher im Mittel darunter.
- (Balancing, Jahreszeiten) Der Wirt mit einem Betrieb verliert mit den Jahreszeiten nach dem Schiffsverkehr noch 4–7 % (Endmessung, 80 Startwerte, main 6f80481b + 0512c835: Köln −3,8 %, Greybox −6,5 %; Schmied, Ausbau und KI im Plus; vorher −8,7 / −7,9 %). `ki.schaenke` (spiel-ki) gemessen und aus, er macht den Wirt ärmer. Ursache: Weingeist ×1,1 im Winter verteuert Dünnbier und Starkbier, die KI schenkt im Winter Körnermahlzeit statt Dünnbier aus (49 statt 39 bzw. 4 statt 13 im Jahr), der Ausschank im Winter sinkt um etwa 650 Gulden. Ohne Weingeist in der Winternachfrage −3,1 / −5,5 % – die Bedingungen des Nutzers (beide Karten höchstens −5 %, die anderen höchstens −2 Punkte gegen den Fix, kein Bankrott) knapp verfehlt (Greybox −5,5 % ±3,4, Ausbau Köln −2,2 Punkte, ein Bankrott wie mit dem Fix allein), darum bleibt Weingeist drin. Möglich: Weingeist ×1,05 (ungemessen), die KI wählt die Ware einer Schänke nach dem Ausschankpreis statt dem Marktpreis (spiel-ki, ändert auch den Wirt ohne Jahreszeiten), oder so lassen (WIRTSCHAFTSMODELL „Jahreszeiten“, „Wirt in Köln: Kosten und Schiffsverkehr“).
- (Balancing, Jahreszeiten) Ausbau in der Greybox: ein Bankrott in 80 Partien mit Jahreszeiten (mit dem Schiffsverkehr, auch ohne Weingeist im Winter), ohne Jahreszeiten keiner – Partie ansehen.
- (Designfrage, aus der Prüfung des Schiffsverkehrs) Mit dem Schiffsverkehr bekommt das erste Haus in der festen Reihenfolge der Rivalen (und ein Mensch über Befehle am Taktanfang) die gute Fahrt, die anderen weichen aus; vorher teilten sich alle den Verlust. Empfehlung: in der Messung je Rang des Hauses ansehen und erst mischen, wenn sich ein Vorteil zeigt (dann hinter dem Schalter, sonst verschieben sich Zufall und Sollwerte).
- (Designfrage) Soll auch der Verwalter des Spielers im späten Herbst Wintervorrat anlegen (heute nur die KI)? Empfehlung: nein, das bleibt Handel von Hand; der Spieler erfährt es aus der Meldung zum Herbst.
- (Hafen ruht) Schmied in der Greybox −9 % gegenüber Schiffshandel (Köln im Ziel); ggf. Landhandel-Nachfrage der Schmiedewaren nachstellen.
- (Raster-Bauzonen, an Oberfläche/Darstellung) Kartenwerkstatt: Knopf „Bauzonen berechnen“ (`Kartenentwurf.BauzonenAusRaster()`, ein Schritt mit Rückgängig), Werkzeug für die Lage-Gebiete (`LagenSetzen`) und Anzeige der Restflächen; heute rechnet nur das Kartenskript (`bauzonen <karte>`).
- (Raster-Bauzonen) Die Messstadt hat ihre vier Vorstadt-Zonen noch von Hand (Messkarte, bewusst); Kern und Mauerring kommen seit 16.11.2026 aus dem Raster.
- (Raster-Bauzonen, Designfrage) Restflächen „klein“ unter 24 Feldern, in die ein Gebäude passt (z. B. 20 Felder = 4 × 5 Wohnhaus): Bleiben sie Garten oder wird die Mindestgröße einer Zone 20 bzw. „passt ein Wohnhaus“? Empfehlung: so lassen (24 wie bisher in Köln), erst nach der Darstellung der Gärten entscheiden.
- (Testzeit) `Pruefe.Wahr`/`Pruefe.Gleich` mit Meldung als Funktion (Überladung in `Program.cs`), damit Meldungen in Schleifen erst im Fehlerfall gebaut werden – `Program.cs` bleibt nach CLAUDE.md unberührt, darum Vorschlag an den Teamleiter.
- (Lebensweise) Ein Erbe oder Ehepartner, der diese Rolle verliert (neues Testament, Witwer nach dem Erbfall), behält Erfahrung und Knoten, sammelt aber nicht weiter und kann freie Punkte nicht mehr ausgeben, bis er wieder Erbe, Ehepartner oder Oberhaupt ist.
- (Stress) „Preise verfallen“ misst den Preisfaktor der eigenen Werkstattware am Jahresende gegen eine feste Schwelle (1,1 × Grundpreis), weil die Preise in den Partien fast immer über dem Grundpreis stehen (Median 1,18). Ehrlicher wäre der Fall gegen das Vorjahr (z. B. −15 %); dafür bräuchte es den Preis des Vorjahres je Haus im Spielstand. Erst wenn der Spieler die Quelle als willkürlich empfindet.
- (Geheimnisse) Ein Ehebruch ist abstrakt (Entscheidung des Nutzers): keine zweite Person, keine Kinder daraus. Mit einer Liebschaft als Person (Bürger, Ratsherr, Ehepartner eines anderen Hauses) könnte später ein zweites Geheimnis beim Gegenüber entstehen.
- (Geheimnisse) Schulden entstehen fast nur bei Ratsherren (von Hand gewürfelt): Ein KI-Oberhaupt hat am Jahresende so gut wie nie Bargeld im Minus und keine Kredite (Balancing-Bericht: 0 Kredite in 1.320 Partien). Für Spieler wirkt es wie gebaut; soll die Art bei Häusern häufiger sein, bräuchte es eine weitere Quelle (z. B. Verlustjahre in Folge).
- (Geheimnisse) Ein Mord entsteht nur, wenn das Opfer an der Krankheit stirbt, die ein Anschlag (Krötenschleim der Unterwelt, Giftdolch des Parfumeurs) ausgelöst hat; in KI-Partien kommt das fast nie vor (Messung). Ist der Auftraggeber beim Tod des Opfers selbst schon tot, bleibt kein Geheimnis.
- (Kartenprüfung) Nach Gelände-, Boden- und Felsstrichen rechnet die Prüfung weiter alle Regeln, nur in Häppchen (Köln 30–50 ms über rund 200 Häppchen, keins über 3 ms; Startwege und Kapazität bleiben aus dem Zwischenspeicher). Nur die betroffenen Regeln neu (Wunsch der Darstellung) spart Rechenzeit, nicht lange Bilder – erst bauen, wenn sie stört.
- (Kartenprüfung) Das Netz der Startwege rechnet nach Geländestrichen nicht neu (Entscheidung vor „Kartenprüfung inkrementell“: die Länge hängt nicht an der Höhe). Ein Strich am Wasser kann aber über Spiegel und Tiefe eine Querung zwischen Furt und Brücke wechseln (Furt zählt für die Wahl des Weges zehnfach) – dann sähe eine frisch geöffnete Karte andere Startwege, bis sich ein Weg ändert. Der Test mit zufälligen Strichen fand keinen Fall. Empfehlung: so lassen; sonst das Netz auch nach Strichen neu, die ein Gewässer berühren (in Häppchen, Köln etwa 60 ms verteilt).
- (Kartenprüfung) Längste Häppchen in Köln nach einem neuen Weg (Messhilfe auf diesem Zweig): ein Weg im Wasserplan bis 4–6 ms (der lange Weg am Rhein, je 0,5 m abgetastet), ein Startweg bis 2–5 ms (eine Wegsuche im Netz), die Karte der Startwege lesen 3–8 ms; frisch geöffnet einzelne bis 20 ms (kalter Code, Speicherbereinigung). Kleiner ginge nur, wenn diese Rechnungen selbst Pausen bekämen.
- (Personal-Nacharbeit) Die Gulden-Rechnung von Dieb und Wache stützt sich auf Annahmen (WIRTSCHAFTSMODELL „Personal-Nacharbeit“): Das Diebesgut zählt nur, was am Markt verkauft wurde (zu wenig: Hehler und Kasse fehlen); Spuren (eine Buße sinkt wie die Spuren), Streife (Blitz im Brandschaden) und Geleit (Schiffe und Beschlagnahme im Raub) versprechen eher zu viel (`messen bericht` Abschnitt 7 teilt den Raub seit W-3 nach Herkunft auf); das Kopfgeld aus Urteilen ist um das geschätzte Kopfgeld für Taschendiebe vermindert. Genauer ginge es mit getrennten Feldern im Diebes- und Wachbuch (Spielstand). Der statische Einrichtungsteil des Balancing-Berichts rechnet diese Stücke noch nach eigenen Regeln (ohne Zahl); die Eigenschaften zeigt er schon mit der neuen Rechnung.
- (Versehrungen) **Einarmig** ist nicht gebaut (Entscheidung des Nutzers, 14.11.2026): kommt erst mit einem Kampf-Ereignis (Duell, Fehde, Krieg), das einen Anlass dafür liefert. Vorschlag aus dem Entwurf: Handwerk −1, Kampf −1, Meinung −5, Bild leerer Ärmel.
- (Versehrungen, an Darstellung) Porträt-Ebenen (Narbe, Brandmal)
- (Entscheidungen) `messen meldungen` zählt die Entscheidungen noch nicht (Plan N11, Abschnitt 5).
- (Balancing, Startaufstellung) Entscheidung Nutzer 11.11.2026: SO LASSEN – die gelosten KI-Häuser sind erstmal schwächer (Messung `messen bericht 20 20`, 900 Partien, main fd6861b8 + 1a/1b 4d9104d5 → mit 1c: KI ÷ Bezug (Median) 1,18 → 0,92, auf „Schwer“ 1,86 → 1,03; Berufe außerhalb ±15 % vorher nur Gardist −21 %, nachher Steinmetz +16 %, Prediger +23 %, Dieb −16 %, Gardist −26 %; 8 Häuser: Vermögen je KI-Haus −39 % → −3 % gegen allein; JSON-Dateien nicht im Repo, Zahlen in WIRTSCHAFTSMODELL „Startaufstellung“). Balancing später gesammelt. Als Option dann: Umland-Startplätze für Duftgarten, Klosterhof und Wachturm in die Karten (Leveldesign), danach neu messen; sonst KI für Dieb/Gardist/Geldleiher stärken (spiel-ki).
- (Neue Partie) Messung der KI-Stärke Leicht und Schwer (`kiStaerke`, Datenversion 85) mit `messen bericht` – die Werte sind maßvoll gesetzt. Schwer ist nebenbei gemessen (25.12.2026: ohne die Startplätze +7 bis +12 % Vermögen nach 20 Jahren gegen Normal), Leicht nicht. Empfehlung: einen Abschnitt „KI-Stärke je Stufe“ im Bericht ergänzen.
- (Neue Partie) Mehrspieler: `Partiebesetzung.SpielerWuerfeln` (Name, Wappen, Volk, Beruf für alles Offene) würfelt für jeden Menschen dasselbe; die Lobby (Schritt 1.7) braucht je Platz einen eigenen Wurf und die schon vergebenen Namen und Wappen. Für die Züge gibt es beides (`SpielerZuege(…, platz)`).

- (Klappbrücke) Läuft der Schiffshandel wieder (`schiffshandel.aktiv`), kommt kein Zierschiff, und die Klappbrücke bleibt zu – die echten Schiffe kennen keine Durchfahrt (ihre Fahrt rechnet nur Minuten bis zur fernen Stadt). Wenn nötig: Durchfahrten der Schiffe an der Brücke im Kern rechnen.
- (Klappbrücke) In Köln fährt heute kein Karren über den Rhein (jedes Haus hat seinen Markt auf seiner Seite, zum Hafen ist es immer weiter). Die Wartezeit greift erst, wenn sich das ändert (Karte, Märkte, Bauort); gemessen nur auf der Prüfkarte.
- (Lagen, Balancing) Parfumeur (−4,7 %) und Steinmetz (−4,0 %) liegen mit den Lagen knapp außerhalb ±3 % (60 Startwerte, Fehler etwa ±2 %); beide hängen an zwei Rohwaren mit vollem Gewicht. Möglicher Hebel: Jasmin bzw. Bruchstein auf 0,5 – erst mit mehr Startwerten messen. „Harte“ und „Milde Jahre“ mit allen Lagen sind noch nicht gemessen.
- (Lagen) Später aus dem Entwurf: Verlauf je Lage (Sturmbruch erst viel, dann knapp), eigene Lagen für Dieb, Geldleiher und Gardist, falls einer mehr als 3 Punkte verliert, Gold aus der Ferne.
- (Startwürfeln, Mehrspieler) Beim Würfeln und Setzen vergeht keine Zeit, ein Befehl wirkt dort mit dem nächsten Aufruf von `Simulation.Tick` (`Befehlsbote.TickOhneZeit`): Der Zugtakt des Gastgebers (M3) muss dafür sorgen, dass alle Rechner im selben Aufruf dieselben Befehle haben.
- (Nur noch Bauzonen, alte Spielstände) Für Spielstände von vor dem 16.11.2026 bleiben im Kern: `Bausteinart.Werkstattplatz`/`Wohnhausplatz` samt Bausteinen im Katalog, `Stadtkarte.PlatzVon` (Muster der Spielerwerkstatt), `Stadtkarte.Wohnhausplaetze`, `Bauwesen.AltePlaetzeUmwandeln`, `Grundstueck.AufWerkstattplatz`, `Grundstuecksart.Bauplatz`, `Bauwesen.StartplatzVergeben`, die Felder `Wohnhaus`/`Platz` der Startbelegung und `Startbelegung.OhnePlaetze`. Sie fallen erst, wenn alte Spielstände nicht mehr laden müssen. Ein Spielstand mit Karte in Format 1 (bis 21.10.2026) nimmt die heutige Kartendatei ohne Plätze: Seine Werkstätten ziehen an die erste freie Stelle einer Bauzone, Wohnhäuser ohne gespeichertes Grundstück bekommen keines (kein Test-Spielstand in Format 1 vorhanden).
- (Nur noch Bauzonen, Tests) `HafenRuhtTests` „Schalter an“: Die Kette „bitgleich mit dem Kern vor dem Schalter“ endet am 16.11.2026 (ohne Plätze der Karte nicht mehr nachstellbar); die drei Sollwerte sind der Stand dieses Kerns. Wer den Vergleich wieder braucht, rechnet auf main f0a5942a und diesem PR dieselbe Partie ohne Schiffshandel.
- (Nur noch Bauzonen, Balancing-Bericht) Abschnitt 4 misst 1/3/5/7 KI-Häuser (acht Häuser mit dem Spieler; mehr lost das Spiel nicht), bis 16.11.2026 1/3/5/8 auf festen Plätzen – die Reihe „8“ ist mit „7“ nicht direkt vergleichbar. Abschnitt 3 (Startfairness) teilt die Häuser nach dem Karrenweg ihrer gelosten Startwerkstatt in Drittel statt nach Wohnhausplätzen zu rotieren; die Spalte `rotation` der Betriebe-CSV ist immer 0.
- (Nur noch Bauzonen, Kartenwerkstatt) Eine Karte ganz ohne Startbelegung (weder Farbe des Spielers noch KI-Haus) bleibt ein Fehler `start-fehlt` (Stadtregeln) – der Hof-Knopf, der sie früher füllte, ist weg; es genügt eine Farbe oder ein Haus. Ob die Regel zum Hinweis werden soll: Entscheidung Leveldesign/Oberfläche.
- (Nur noch Bauzonen, Balancing – Entscheidung Nutzer) Das Los streut die Startwege weit: Greybox 65 m im Mittel (1–112 m), Probestadt 93 m (8–145 m), die festen Plätze lagen 18–32 m vom Markt. Nach 20 Jahren liegt das Drittel mit kurzem Weg +28 bis +31 % über dem Mittel desselben Hauses, das mit langem Weg −22 bis −27 % darunter; ein Haus mit einem Betrieb verdient gelost 29–42 % weniger als auf den alten Plätzen (WIRTSCHAFTSMODELL, „Nur noch Bauzonen, Teil 4“). Nichts nachgesteuert. Möglichkeiten: (a) so lassen – der Spieler wählt seinen Platz selbst, die KI trägt das Los; (b) das Los der KI auf Stellen bis zu einer Weglänge beschränken; (c) Fahrzeit der Handkarren oder Zonen der Karten nachstellen. Empfehlung: (a) bis zur nächsten Balancing-Runde, dann (b) messen.
- (Hausfarbe aus dem Wappen, an Oberfläche/Darstellung) Die Musterhäuser im Hauptmenü (`SpielhaeuserMuster`) nehmen jetzt die Wappenfarben (Spieler: Vorgabe-Wappen, nicht die laufende Wahl im Menü) – zu sehen sind sie auf den heutigen Karten aber nicht, weil sie auf Wohnhausplätzen stehen, die es seit dem 16.11.2026 nicht mehr gibt. In `Kartenwerkstatt.Start.cs` ist `Farbwahl` jetzt ohne Aufrufer.
- (Zufallsgegner, an Leveldesign) Die Umlandbetriebe der Umland-Startplätze heißen in den Karten weiter nach den früheren Häusern („Grube Overstolz“, „Holzschlag Brendel“, „Grube Eisenbart“). Bekommt sie ein gewürfeltes Haus, heißen sie nach ihm; stehen sie frei zur Pacht, bleibt der alte Name – auch wenn ein anderes „Haus Overstolz“ mitspielt (das gab es schon vorher, wenn Overstolz einen anderen Beruf loste). Ob sie neutrale Flurnamen bekommen sollen: Entscheidung Leveldesign/Nutzer.
- (Zufallsgegner, an Oberfläche) Die Kartenwerkstatt zeigt Umland-Startplätze und Namen der Stadt im Reiter Start nur an; ändern geht über die Kartendatei oder das Stadtskript (`StartumlandHinzufuegen`, `StartumlandEntfernen`, `HausnamenSetzen` sind im Kern da). „Haus hinzufügen“ bleibt für die Probe. Im Menü „Erweitert“ kann man zwei KI-Häusern von Hand Wappen derselben Hauptfarbe geben – nur gewürfelte Wappen meiden vergebene Farben.
- (Zufallsgegner) Namen: Ein KI-Haus würfelt aus den Namen der Stadt und denen seines Volkes in einem Topf (Köln: 7 Namen der Stadt neben 8–12 des Volkes). Alternative, falls die Geschlechter öfter vorkommen sollen: Namen der Stadt zuerst aufbrauchen. Der Vorschlag für den Spielernamen im Menü würfelt weiter nur aus den Namen seines Volkes.
- (Zufallsgegner) Direktstart ohne Menü (`--karte=…`) stellt jetzt drei gewürfelte KI-Häuser auf wie die Vorwahl im Menü (vorher alle Häuser der Karte: Köln sieben). Messungen und Tests zählen weiter „alle Häuser der Karte“ über die Zahl der Namen der Stadt (`Kartenhaeuser.Anzahl`).
- (Karren selbst) Nach K4 (Hafen, Einkauf ohne Spanne) liegt der Selbstfahrer etwa gleichauf mit dem Verwalter (WIRTSCHAFTSMODELL „Selbstfahrer“, Abschnitt K4); Verweilen bleibt 20 (Nutzer 24.11.2026). Fahrt Markt ↔ Hafen rechnet mit Marktplatz und Hafen des Heimatbetriebs (nicht des Betriebs, von dem der Karren kam).
- (Karren selbst) Meister als dritter Fall von `FaehrtAutomatisch` (mit Budget).
- (Charaktereditor) Namen der Kopfformen (`Kopfkatalog`, „mensch_m1“) mit dem Kopfpaket des Grafik-PCs abgleichen; die Kennungen im Spielstand bleiben. Der Katalog nennt 4 Köpfe je Volk und Geschlecht (48), die Probe des Grafik-PCs hatte 29: Fehlt ein Kopf im Paket, muss er aus dem Katalog.
- (Häuserzeilen PR 1) Noch nicht gebaut: Völker der Kulissen (Halblinge am Zeilenende, nach den Einwohnern – in PR 3 nicht gebaut, Frage 11 in `bereiche/spiel-ki.md`), Keilstück an schrägen Knicken (die Front endet dort; heute nur in `Zeilenplan` der Darstellung).
- (Häuserzeilen PR 2) dazu zählt ihre Pflicht noch Einwohnerhäuser, die es mit den Zeilen nicht mehr gibt. Designfrage beim Teamleiter (Empfehlung: Einwohnerhäuser aus der Pflicht nehmen, Werkstätten der Pflicht an den Fronten).
- (Häuserzeilen PR 2) Ein Brand zerstört heute kein Haus: Der Blitz trifft seit 02.12.2026 auch die Häuser der Zeilen („ein Bürgerhaus“, Kennung `zeile:<Nummer>`), ohne Schaden wie vorher die Kulissen der Karte; Wohnhäuser werden instand gesetzt. Lücken entstehen darum nur nach Abriss. Sollen Häuser der Zeilen abbrennen, wäre die Lücke derselbe Weg wie nach einem Abriss.
- (Häuserzeilen PR 2) Mit Format 5 lädt das Spiel keine älteren Spielstände mehr; die Umwandlungen alter Stände (Uhrumstellung, Warenumbenennung, Karte in Format 1, Bauplätze, alte Werkstattplätze, Festsaal) laufen nur noch in Tests über `Speicherung.AltesFormatHeben`. Aufräumen (Code und Tests) als eigener Schritt, wenn der Nutzer will.
- (H12) Das 2-m-Raster des Bauwesens bleibt für Daten ohne Abschnitt „zeilen“ (nur Tests). Ganz entfernen (Code `FreieOrte`, `Startstellen`, Raster-Teil von `PlatzVerboten`, Tests auf die Fronten umschreiben) wäre ein eigener, größerer Schritt; Empfehlung: erst mit der Kapazitätsprüfung auf den Fronten. Entscheidung des Nutzers.
- (H12) Die Greybox hat für eine neue Werkstatt nur 9 Stellen an den Fronten (5 ohne Abriss-Geld); mit der freien Form waren es deutlich mehr. Ob sie mehr Karrenstraßen-Front im Stadtinneren braucht: an Leveldesign.
- (Häuserzeilen, 03.12.2026) Spielstände mit Datenversion 103, in denen nach einem Abriss schon eine Kulisse in ein anderes Haus hineingewachsen ist, werden beim Laden nicht geheilt (dritte Prüfung, N-2); neue Fälle entstehen nicht mehr.
- (Häuserzeilen, Startfairness) Das Maß „Startweg gegen das Mittel desselben Hauses“ im Balancing-Bericht vergleicht KI-Häuser über ihren Namen; seit den Zufallsgegnern heißen sie in jeder Partie anders, Namen mit nur einer Partie liegen immer bei 0 %. Vorschlag: gegen das Mittel desselben **Rangs** (Kontoreihenfolge) oder Berufs vergleichen; nur Messcode, kein Wert.
- (Häuserzeilen, 03.12.2026) `zeilenhaus:greybox` ist ein Sonderweg im Schlüsseltext von `fussGewicht`; eigene Karten bekommen 0,25 (dritte Prüfung, N-3). Später ein eigenes Feld, z. B. je Karte.
- (Füllhäuser) Die Greybox fasst nach der Belegung der Karte 36 Hausplätze, also nicht jeHaus × Häuser, und bleibt bei der alten Regel der Bürgerdichte (Entscheidung des Nutzers). Das Los der Füllhäuser (29.12.2026) ändert daran nichts, weil es die Hausplätze nicht zählt.
- Kapazitätsprüfung, Startorte an den Fronten (11.12.2026): In Köln sind zwei der vier Häppchen (Fronten, Stellen) gröber als die übrigen der Prüfung (längstes sonst 4 ms): in den ersten vier bis sechs Läufen eines Prozesses je 105–235 ms, danach je 12–25 ms (Probe 12.12.2026, Release, je Lauf ein Gebäude versetzt; die „rund 110 ms“ vom 11.12. waren solche ersten Läufe). Sie laufen nur nach einer Änderung an Gebäuden, Wegen, Bauzonen oder Mauern. Der Test „Kapazität Köln unter 150 ms“ misst sie nicht (sie sind dort gemerkt). Stört es in der Kartenwerkstatt, `Stadtfronten` und `Bauwesen.Startfrontorte` in Schritten rechnen
- (Dauertest) Spielstände aus Köln, die schon mit zwei gleichnamigen Gruben begonnen haben, lädt der Kern weiter nicht („steht an mehreren Plätzen“). Empfehlung: beim Laden den zweiten, unbesetzten Platz umbenennen, falls jemand so einen Stand hat.
- (Dauertest) `EntwicklerDiebeshaus` öffnet bewusst einen Betrieb ohne Platz auf der Karte; das Laden gibt ihm einen. Nur für Entwickler, der Dauertest würfelt den Befehl darum nicht.
- (Mehrspieler, Prüfung 23.12.2026) Offene Befunde mit Vorschlag in [mehrspieler-gleichheit-2312.md](../entwuerfe/mehrspieler-gleichheit-2312.md): Sofort-Befehle in der eigenen Pause, Spielerplätze (wer darf für welches Haus befehlen), Entwicklerschalter, Karrenbefehle nach Listenstelle, Vorrang der kleineren Hausnummer im selben Tick.
- (Karrenweg am Brunnen, 23.12.2026) Beginnt oder endet eine Fahrt zwischen zwei Betrieben oder zum Hafen weniger als 4,5 m neben der Platzmitte, lässt `Marktumfahrt` den Weg unverändert, und er geht durch den Brunnen. Das kann nur ein Hof vor einer Platzseite ohne Straße auslösen; in Köln und auf der Probestadt gibt es keinen, auf Karten aus der Kartenwerkstatt ist es möglich.
- (Balancing, 24.12.2026) Nach „Balancing 5“ (Datenversion 113, unten) noch außerhalb der Ziele: Geldleiher +15 % (wagemutig +24 %); am Rand der Steinmetz (+9 %); auf einzelnen Karten Wirt (Greybox +19 %), Geldleiher (Köln +26 %), Prediger und Tischler (Probestadt bzw. Köln −12 %); Startplätze der Warenberufe (vor Balancing 4 nah +32 bis +47 %, weit −25 bis −37 %, seitdem nicht gemessen). Als Nächstes BA-8: Wechselgebühr und Karrentempo zusammen entscheiden und messen.
- (Balancing, 23.12.2026) Die Messung kennt keinen nachlässigen Spieler, nur drei KI-Charaktere. Empfehlung: eigener Messspieler (kauft spät nach, lässt Plätze leer). Entscheidung des Nutzers.
- (Karrenfenster, 26.12.2026) Frage an den Nutzer: Was tut ein automatisch fahrender Karren mit dem Rest, der nicht ins Lager passt? Gebaut ist das Kleinste: Er lädt ab, sobald Platz ist, sonst nimmt er den Rest zur nächsten Fahrt mit und verkauft ihn; zurückgehaltene Ware bleibt auf dem Karren, auch wenn er dadurch wartet. Empfehlung: so lassen.
- (Karrenfenster, 27.12.2026) Einkaufsbegrenzung, zurückgestellt: Der Verwalter könnte Zutaten nur kaufen, soweit sie mit der Fracht der anderen Karren noch ins Lager passen; heute kaufen mehrere Karren zusammen manchmal zu viel, der Rest wird wieder verkauft. Fertig samt Test im lokalen Branch `kern/einkauf-begrenzen` (2b004aa5e). Gemessen auf main 458e51cec + PR, 10 gleiche Partien zu 20 Jahren: KI-Vermögen gegen main −5,5 % mit und −2,2 % ohne die Begrenzung, in 7 von 10 Partien mit ihr niedriger als ohne; Rest auf Karren am Betrieb 0 statt 3,6 % der Karrenzeit. Einzelne Partien schwanken von −34 bis +8 %, der Unterschied ist nicht gesichert. Erst nach einer größeren Messung wieder aufnehmen.
- (Karrenfenster und Heumarkt, 27.12.2026) Seit dem Zusammenführen hat ein Karren zwei Nummern: `Karren.Kennung` (Befehle, überall, nie wiederverwendet) und `Karren.Karrennummer` (Marktbuchungen, nur mit Ringfahrbahn, wiederverwendbar). Beide sind unverändert geblieben. Prüfen, ob `Kennung` die andere ersetzen kann.
- (Heumarkt, 26.12.2026, Kartenprüfung) `Marktring.Pruefung`: Für eine Handkarren-Bucht an Straße A prüft sie nur die Hofbögen von A, nicht die Sonderbögen anderer Straßen, und die Wände nur als Stichprobe alle 0,5 m. In Köln ist kein Konflikt bekannt. Vor eigenen Karten mit Ringfahrbahn ergänzen.
- (Heumarkt, 26.12.2026, Ersparnis im Wegebau) Ist der letzte Karren einer Art verkauft, rechnet `GesparteMinuten` dessen Fahrten vom Vorjahr mit dem Tempo der übrigen Karren (ohne Karren mit der festen Fahrzeit). Strecke und Anzahl stimmen, die Minuten sind geschätzt.
- (Heumarkt, 26.12.2026, Standzeit null) Nur wer seine Abfahrt schon gebucht hat, fährt ohne Standzeit in derselben Minute weiter; sonst fragt er erst in der nächsten Minute an. Im Spiel sind es 20 Minuten Standzeit.
- (Heumarkt, 26.12.2026, Testgrenzen) `MarktbuchungFaelleTests` prüft nicht, dass jede endliche Fahrt daheim ankommt; `MarktbuchungLadenTests` verlangt Tor, Brücke und Durchfahrt nicht als Pflichtabschnitte; kein Vergleich der Bahnen zwischen Linux und Windows.
- (von Leveldesign, Heumarkt, 27.12.2026) Außerhalb der Buchungszone (z 62,5 bis 132,5) fährt ein schneller Wagen in einen langsamen vor ihm hinein, vor allem auf der Bayenstraße und dem Kartäuserwall. Gerechnet mit 18 Wagen in einem Lauf: 553 Viertelminuten an der alten Lage, etwa 380 an der neuen. Das Bild kann es nicht lösen, weil Ort und Minute aus der Buchung kommen. Vorschlag: Folgeabstand in `Marktbuchungen` auch auf den Zufahrten. Gegenverkehr berührt sich nur noch an Straßenecken (96, alte Lage 77). Karren **derselben Art vom selben Hof** halten seit dem 28.12.2026 Abstand (`Hofabstand`), offen ist es zwischen Wagen verschiedener Höfe und hinter einem kleineren Karren vom selben Hof (hingenommen, Entscheidung HM-10 vom 28.12.2026). Nicht eigens im Bild geprüft: Wagen, die nachts vor dem Stadttor warten.
- (Heumarkt, HM-20, Nutzer: Ja, 29.12.2026; folgt als eigener kleiner Schritt) **Drei Karren verschiedener Art zugleich zum Heumarkt:** Der zweite und dritte warten oft lange am Hof. Ursache sind die Regeln an der Einfahrt (Rangierbereich, Hintereinander, Ring), nicht zuerst der Hofabstand; die 15 Minuten gelten nur für diesen. Gemessen auf main 553505603 + diesem PR, selbst gefahren, 11:56 Uhr, ohne fremde Karren, 9 Höfe × 6 Reihenfolgen × 4 Jahreszeiten = 216 Fälle: In 71 % wartet einer länger als 15 min, in 20 % länger als 60, höchstens 121 (Hand, Pferd, Groß). In der Reihenfolge Groß, Hand, Pferd höchstens 30. Noch nicht gebaut: Werden mehrere Karren mit einem Befehl vom Hof geschickt, ordnet das Spiel sie selbst Große, Hand, Pferd; dafür bucht `LosschickenPlanen` in dieser Reihenfolge. Hilft nicht bei einzeln geschickten und nicht bei automatischen Karren; an einzelnen Höfen kommt ein Karren an einem ferneren Halt später an (Summe aller drei bis 123 min). Die Karrenliste zeigt die Wartezeit („wartet, fährt um 13:57 zum Markt“).
- (Heumarkt, Prüfung 29.12.2026) `KarrenWartetTests`: Es fehlen Tests für die Wartezeile der Karrenliste („wartet, fährt um …“) nach dem Laden und über den Tageswechsel.
- (Karrenfenster, Prüfung 26.12.2026; Rest von K111) `HandelsauftragVerboten` schreibt Stückzahlen teils ohne `Zahlenformat` (Lagerbestand, Lagergrenze). `Karren.AuftragAnnehmen` lädt und verkauft am Markt in der Reihenfolge des Auftrags (gleich, solange die Übertragung des Befehls sie behält); ordnen könnte die letzte Stelle von Geldbeträgen ändern.
- (Mehrspieler) Gleichheitstest um eine ganze Partie mit 2 Menschen und 3 Rivalen erweitern und den Dauertest mit `--menschen=` über `NeuePartie.Menschen` aufstellen statt über `ZuMenschen` (Schritt 1.4; Probe damit am 28.12.2026: 240 Partien mit 2, 3 und 8 Menschen ohne Fund).
- (Mehrspieler, Frage, 28.12.2026) Dürfen zwei Menschen dieselbe Hausfarbe führen? Das Wappen ist eindeutig, die Farbe aus seiner ersten Tinktur nicht (zwölf Vorlagen, sechs Farben). Empfehlung: Der Kern lässt es zu, die Lobby (1.7) sperrt vergebene Hauptfarben, solange eine der acht frei ist – wie bei den Rivalen.
- (Mehrspieler, 28.12.2026) Sofortige Befehle zweier Häuser in derselben Minute ordnet das Befehlsprotokoll beim Abspielen nach dem Haus statt nach der Eingabe (`Befehlsbote.Vergleichen`), ein Meldungsverlauf kann dadurch abweichen. Altbestand; fällt mit der Zugnummer aus Schritt 1.3 weg.
- (Mehrspieler, 28.12.2026) Die Lobby (Schritt 1.7) muss jedem Menschen eine Kennung geben und `Speicherung.Laden` immer mit der eigenen aufrufen: Ohne Kennung im Aufruf kommt weiter das Haus dessen, der gespeichert hat. Kommt `null` zurück, sagt `Spielstaende.Laden` heute „beschädigt“; dort braucht es die Wahl des eigenen Hauses oder eine passende Meldung (Oberfläche, kann heute noch nicht eintreten).

## Entscheidungen

### Alarm und Brandhilfe, Eimerkette Teil 3 (PR offen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Entdeckung | Vorläufig 7 Spielminuten, von 20 Uhr bis vor 6 Uhr 12 Minuten, bei Nacht höchstens 16 Plätze je Reihe. Es zählt die Uhrzeit des Einschlags. Der Alarm gilt auch ohne erreichbares Wasser. Funkenflug löst keinen zweiten Ruf aus. | 15.12.2026 |
| Aufbau | Erst nach dem Ruf laufen anwesende Nachbarn, Arbeiter im Dienst und ergänzend Leute aus der Gasse los. Der erste Schwall folgt frühestens nach 19 Spielminuten und erst nach Ankunft der Kette samt Vorlauf. Die Doppelreihe bleibt bis zum Ursprung ausgerichtet. | 15.12.2026 |
| Wache | Ein zur Alarmminute eingeteilter Torposten ordnet, wenn sein Weg frei ist. Der Faktor 0,67 bleibt den Haus- und Werkstattwächtern vorbehalten. Keine neue Gelegenheit zum Diebstahl, kein Abzug von Arbeitszeit und kein neuer Zufallswurf. | 15.12.2026 |
| Laden | `blitz.eimerkette.alarm` und `LoeschplanStand.Hilfe` sind optional. Die mitgespeicherten Daten trennen die Regeln ohne Versionsvergleich. Datenversion 109 und Format 5 bleiben erhalten. Frühere Brände behalten ihre Ergebnisse. | 15.12.2026 |

## Messungen

Messungen des Kerns stehen in `docs/WIRTSCHAFTSMODELL.md` (nur der Kern schreibt dort).

### Brandschaden mit Alarm gegen Teil 1 (15.12.2026, PR offen)

Gemessen auf **main `5df39378` + Teil 2 `e00a1cf3` + Teil 3** mit `dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen eimerkette alarm 20 20`. NAS mit vier Kernen, niedriger Priorität und drei Messpartien gleichzeitig. Schmied, 20 Startwerte (101 bis 2020 in Schritten zu 101) mit je 20 Jahren auf beiden Karten, zusammen 1.600 Spieljahre. Für Teil 1 fehlt ausschließlich `blitz.eimerkette.alarm`. So sind Brunnen, Karten und übrige Regeln in beiden Läufen gleich.

| Karte | Teil | Brände | Sprünge | Davon Brände mit Schaden | Brennminuten | Gulden gesamt | Gulden/Jahr |
|---|---|---:|---:|---:|---:|---:|---:|
| Testkarte | 1 | 29 | 11 | 5 | 2.834 | 5.428,97 | 13,57 |
| Testkarte | 3 | 29 | 11 | 5 | 2.856 | 5.513,60 | 13,78 |
| Köln | 1 | 25 | 7 | 3 | 2.585 | 4.268,13 | 10,67 |
| Köln | 3 | 25 | 7 | 3 | 2.614 | 4.380,14 | 10,95 |

Auf beiden Karten fanden alle 18 Ursprungsbrände je Variante Wasser. Reparaturen und Lagerverluste steigen auf der Testkarte um 1,56 %, in Köln um 2,62 %, zusammen um 2,03 %. Der Anmarsch schwächt die Löschwirkung leicht. Daher bleiben der Takt, die Wirkung je Eimer und der Wächterfaktor unverändert. Nur acht Brände je Variante kosteten Geld. Der Vergleich eignet sich für die Richtung, die genaue Prozentzahl hängt stark von den Treffern ab.

## Entscheidungen

### Begleitschutz: eine Formel (W-3, PR #669)

| Thema | Entscheidung | Datum |
|---|---|---|
| Formel | `Geleitrechnung` rechnet Angriffschance, Schutz (Deckel 0,95) und Erfolgschance für Überfall, Hinterhalt und Vorschau. Reihenfolge wörtlich, Würfe unverändert; abgeschaltete Teile stehen ausdrücklich als Faktor 1 bzw. `nacht: false`, der Deckel bei 1 als Schalter (Hinterhalt ohne). Keine neue Datenversion. | 20.12.2026 |
| Messung | `messen bericht` Abschnitt 7: Raub nach Herkunft und Geleit je Eskorte-Stufe (Fahrten, Angriffe, abgewehrt, Verlust, Kosten). Nur Ausgabe, keine gespeicherten Zähler. | 20.12.2026 |
| Flusspiraten | `Schiffahrt` rechnet ihren Schutz weiter selbst (nicht Teil von W-3). | 20.12.2026 |

### Eimerkette am Ursprungshaus, Teil 1 (Datenversion 109, PR #633)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Der Kern berechnet beim Einschlag die Kette und ihre Wirkung. Die Darstellung liest später `Blitzwesen.Eimerketten`. Bei einem Übersprung bleibt die Kette am ersten Haus. Ab der Glut kommt kein Wasser mehr. | 14.12.2026 |
| Wasserweg | Kürzester begehbarer Weg im Sichtgraphen, Gleichstand nach Kartenkennung und Kantenindex. Marktbrunnen, feste `ziehbrunnen` und Ufer einschließlich Rhein und Bächen. Brunnen sind weder Bauoption noch Blitz- oder Sprungziel. Die Karten und der Katalog folgen separat. | 14.12.2026 |
| Helfer | Bis zu 25 je Richtung, Abstand rund 1,05 m, mindestens 2,10 m freie Breite. Zwei bis vier Träger überbrücken den Rest. Auf engen Wegen tragen sie direkt zum Schütter. | 14.12.2026 |
| Rechenwerte in `blitz.eimerkette` | 19 Spielminuten Aufbau, zwei Sekunden je Schwall bei Nachschub, sechs Spielminuten Abbau. Eine Spielminute je ausgeschüttetem Eimer bis zur bisherigen Mindestdauer vor dem Wächterbonus. Kürzere Dauer wirkt über die vorhandenen Regeln auf Schaden und Sprünge. Keine neue Zufallsziehung. | 14.12.2026 |
| Spielstand | Quelle, Weg, Plätze und Trägerweg stehen im optionalen `LoeschplanStand` am Einschlag. Bei bestehenden gespeicherten Bränden ohne Kette bleiben die früheren Ergebnisse gültig. Das Speicherformat behält seine Version. Fehlt `blitz.eimerkette` in den Wirtschaftsdaten, entstehen auch künftig keine Ketten. | 14.12.2026 |
| Tests | `EimerketteTests` prüft Quellen und Maßstab, Umwege, Gleichstand, Tor, Klappbrücke, Engstelle, geänderte Werte, Liefertakt, Werkstatt, Wächterbonus, Abbau im Folgejahr, Altdaten, Laden und Prüfsumme. | 14.12.2026 |

### Marktbrunnen im Löschweg (PR #636)

| Thema | Entscheidung | Datum |
|---|---|---|
| Geometrie | In der Platzmitte steht derselbe Ziehbrunnen wie in den Gassen. Sperre und Schöpfplatz folgen Drehung und Maßstab des Markts. Bei Maßstab 1 liegt die einzige Entnahmestelle 1,30 m vorn. Die Quelle behält die Art `Marktbrunnen` und die Platzkennung, ihr Kantenindex ist 0. | 15.12.2026 |
| Spielstand | Nur neue Einschläge planen den Weg neu. Laufende Ketten behalten ihren gespeicherten Löschplan einschließlich früherer Ringpunkte. Datenversion 109 und Speicherformat bleiben gleich, da sich weder Wirtschaftsdaten noch gespeicherte Felder ändern. | 15.12.2026 |

### Gebäude an Straßenfronten

| Thema | Entscheidung | Datum |
|---|---|---|
| Betriebsplatz | Bei eingerasteten Werkstätten gilt der Winkel der Front. Bauvorschau, Karren und Darstellung nutzen dieselbe Fläche. Ein schräger Hof kann dadurch eine andere Zufahrt und Fahrzeit haben. Gespeicherte Rechtecke und Datenversion bleiben erhalten. | 15.12.2026 |
| Flächen | Kern und Darstellung bestimmen das größte passende Giebelmodul mit der Toleranz des Trennachsentests. Das L-Eckhaus muss einschließlich Hof frei sein. Bei schiefem Anschluss darf der betroffene Flügel bis zu 30 cm kürzer werden, solange mindestens 80 % des Nennmaßes bleiben. | 15.12.2026 |

### Überfall draußen an der Überfallstelle (UE-1 = A, Datenversion 110, PR #678)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zeitpunkt | Nutzer 21.12.2026: Der ganze Überfall (Hinterhalt bzw. Banden würfeln, Verlust, Meldung, Wachbrief, Jahresbericht, Musik) geschieht, wenn der Karren die Überfallstelle erreicht, auch ohne Hinsehen. `Ueberfallstelle.Anteil`: zwei Drittel des Außenwegs (Tor = erster Meter außerhalb der Mauer), mindestens 25 m Luftlinie zu jeder Mauer, spätestens 5 m vor dem Ziel; Fahrten ganz draußen auf halber Strecke; ohne Weg bzw. Karte bei der Abfahrt. `Karren.UeberfallUm` = Abfahrt + Anteil × Fahrzeit, immer vor der Ankunft. | 21.12.2026 |
| Eskorte | Bezahlt und gewählt bei der Abfahrt; der Überfall nutzt diese Eskorte (`UeberfallEskorte`), auch wenn sich die Wahl unterwegs ändert. | 21.12.2026 |
| Spielstand | `KarrenStand.UeberfallUm` und `UeberfallEskorte`, nur geschrieben, wenn ein Überfall offen ist. Ältere Daten ohne `logistik.ueberfall.draussen` würfeln wie bisher bei der Abfahrt (alte Spielstände bitgleich). Datenversion 110. | 21.12.2026 |
| Messung | `messen bericht 20 30 --teile=1,7` (990 Partien), gemessen auf main ed9b67098 + Zweig phase5/ueberfallbild, vorher 0e77265d1 gegen nachher 43d2afe4e: Karrenüberfall je Partie und Jahr 97,9 → 100,3 (+2,5 %), Angriffe je Umlandfahrt Normal 7,16 → 7,38 %, Stadtwache 6,17 → 6,33 %, Schwer 7,94 → 7,98 %; Abwehrquoten unverändert (Normal 67 %, Stadtwache 85 %, Schwer 90 %). Grund: Der Wurf fällt später auf der Fahrt, öfter in der Dunklen Nacht (Faktor 2). Bewusst so gelassen. JSON: `Austausch/n4/begleitschutz/ue1_messung/`. | 21.12.2026 |
| Ausgleich (UE-2) | Nutzer 21.12.2026: draußen ja, aber nicht mehr Überfälle als vorher. Die Chance richtet sich wieder nach der Tageszeit der Abfahrt (`Karren.UeberfallNacht`, gespeichert nur bei offenem Überfall); gewürfelt wird an der Stelle. Messung wie oben, nachher2 8db7cd496: Karrenüberfall 97,9 → 97,2 (vorher 0e77265d1), Angriffe je Fahrt Normal 7,16 → 7,18 %, Stadtwache 6,17 → 6,18 %, Schwer 7,94 → 7,79 %, Keine 7,05 → 6,52 % (nur rund 2.000 Fahrten, Streuung); Abwehrquoten gleich. | 21.12.2026 |
| Begleiter (UE-3) | Nach einem gelungenen Überfall ist der Karren leer, die Begleiter verschwinden mit der Ladung (Darstellung zeigt Geleit nur am beladenen Karren). | 21.12.2026 |

### Versehrungen sichtbar – Abfragen (VS-1, Weg A, PR #687)

| Thema | Entscheidung | Datum |
|---|---|---|
| Abfragen | Nur lesend, ohne Wurf und ohne neues Feld im Spielstand (keine Datenversion): `Familienbuch.Versehrungsbild`, `VersehrungsKennungen`, `HatVersehrung`, `VersehrungsSeite`, `Bruch`, `ZugChance`, `AnlassRisiken`, `Versehrungsrisiken` (`Dynastie/Familienbuch.Versehrung.cs`). Test: Spielstand mit und ohne Abfragen bitgleich. | 22.12.2026 |
| Seite | Der Auftrag verlangt eine Seite; die Daten haben keine. Fest je Person aus Startwert, Personennummer und Körperteil (`Zugwuerfel.Mischen`, eigener Zweck, berührt keine Würfelreihe). Bruch und Hinken am selben Bein; Auge und Hand unabhängig. Das Konzept nennt „links“ nur als Beispiel. | 22.12.2026 |
| Bruchverband | Solange `Person.Krankheit` der Knochenbruch ist. Beginn = Ende − `dauer` + 1 (nur Jahr; der Tick wird nicht gespeichert). Glied immer das Bein, weil daraus „Lahm“ werden kann. | 22.12.2026 |
| Medicus-Hinweis | Befund aus dem Konzept bestätigt: `FamilienAnzeige.MedicusVerhindert` zeigte allen die Grundchance 25 %, auch Starken (12,5 %) und schon Lahmen (keine Gefahr). Der Wurf war richtig, nur die Anzeige falsch – kein Balancing. Die Anzeige liest jetzt `AnlassRisiken(p, AnlassBruchVerheilt)` mit einer Nachkommastelle und entfällt bei vorhandenem „Lahm“ (kleine Änderung in `game/scripts/FamilienAnzeige.cs`, Bereich Oberfläche). | 22.12.2026 |

### Verstärkte Eichentür statt Eisentür (PR #693)

| Thema | Entscheidung | Datum |
|---|---|---|
| Name (ET-2) | Nutzer: Der Einrichtungskauf „Eisentür“ heißt im Spiel „Verstärkte Eichentür“ (alle zehn Berufe, Lexikon, Spielbuch). Kennung `Eisentuer`, Preis 150, Spalte, `abStufe` und Wirkung (`einbruchFaktor` 0,5) bleiben, ebenso Knoten- und Dateinamen (`Einrichtung_Eisentuer`, `einrichtung_eisentuer.png`). | 22.12.2026 |
| Datenversion | Bleibt 110: Kein Wert, kein Feld und keine Regel ändert sich, nichts im Code fragt danach. Ein Spielstand bringt seine Daten mit; alte Partien laden unverändert und zeigen weiter „Eisentür“, neue den neuen Namen. | 22.12.2026 |
| Merge | Erst zusammen mit dem Türmodell. | 22.12.2026 |

### Befunde der API-Prüfung: Bauen, Gelände, Kartenwerkstatt (PR #696)

| Thema | Entscheidung | Datum |
|---|---|---|
| Laufender Strich | Rückgängig, Wiederholen und Speichern beenden auch einen Gelände- oder Bodenstrich zuerst als Schritt (`Kartenentwurf.StricheBeenden`), wie bisher den Felsstrich. Die Stadtansicht hört dann auf zu malen (kleine Änderung in `Stadtansicht.Kartenwerkstatt.Gelaende.cs` und `.Boden.cs`, Bereich Darstellung). | 22.12.2026 |
| Partiekarte | `MitBelegung` gibt Geländeform, Wasserplan und Bauflächen nicht mehr weiter: Eine schon gerechnete Form fragte die Bauflächen der Vorlage ab, Neubauten wurden nicht eingeebnet. | 22.12.2026 |
| Gleiche Wegnamen | Mehrere Wege mit Front und demselben Namen bekommen eigene Parzellen-Kennungen („Krumme Gasse#1\|L\|0“); der letzte behält den Namen allein, auf ihn zeigten die Kennungen in Spielständen. Greybox und Köln haben keine doppelten. | 22.12.2026 |
| Lücke neben Neubau | Vor der Mauer geht eine Lücke, neben der inzwischen näher als `einzelAbstand` gebaut wurde, nach ihrer Frist an das Grundstück des Neubaus, wie beim Abriss (`Freigeben`). Nicht gewählt: das Bauen neben einer Lücke ablehnen – dort steht ja kein Haus. | 22.12.2026 |
| Abriss, Einzug | `Entfernen` nimmt das Grundstück zuerst aus der Liste und gibt dann seine Stücke frei. Vorher galt die eigene Lücke beim Umzug als „neben einem Neubau“, ein suchender Haushalt zog erst Jahre später ein. | 23.12.2026 |
| Fluss mit zwei Punkten | `Wasserform` tastet auch ihn alle 1 m ab; `Wegkurve` und damit alle Wege bleiben. | 22.12.2026 |
| Mauerring | Das Längsprofil einer geschlossenen Mauer mittelt über die Naht. Wege, die im Ring laufen, bleiben (sie tragen kein „geschlossen“, und an ihnen hängen Fahrzeiten). | 22.12.2026 |
| Nur eigene Tiefe | Die Datei bleibt, wie sie war (`[x, z, breite, tiefe]`). Beim Öffnen gilt eine Breite vor der Tiefe, die gleich der des Flusses ist, nicht mehr als eigene; das heilt auch ältere Dateien. Nicht gewählt: 0 schreiben – das änderte die Probestadt-Karte. | 22.12.2026 |
| Datei ohne `gebaeude` | Neue Gebäude werden geschrieben; ohne Gebäude fehlt der Abschnitt weiter. | 22.12.2026 |
| Umriss Umlandbetrieb | Beim Setzen verlangt `PruefeStelle` noch keinen Betriebsnamen; beim Ziehen und in der Fehlerliste schon. | 22.12.2026 |

### Befunde der Code-Prüfung (PR #692)

| Thema | Entscheidung | Datum |
|---|---|---|
| Marktfaktoren | `Simulation.Tick` ruft `EinwohnerZaehlen` zusätzlich auf, sobald die Uhr weitergerückt ist; der Aufruf nach den Befehlen bleibt. Vorher rechneten Befehle in der ersten Minute eines Jahres mit den Faktoren des alten, eine geladene Partie mit denen des neuen Jahres. Vergleich vorher/nachher (4 Startwerte, Greybox 8 und Köln 4 Jahre): ohne Befehle und mit Befehlen tagsüber bitgleich, anders nur mit einem Kauf in der ersten Minute, ab dem ersten Winter. Auch die Lagen gelten so ab der ersten Minute; der Markttest in `BuergerTests` steht genau dort (1404) und rechnet jetzt den Lagefaktor mit. | 22.12.2026 |
| Keine Zahl | Kasse, Zins, Kredit, Schweigegeld, Schutzgeld und Lösegeld lehnen NaN und Unendlich mit der vorhandenen Meldung ab. „Abheben“ mit Unendlich nahm bisher die ganze Kasse, jetzt abgelehnt; ein großer Betrag nimmt weiter alles. Brautwerbung mit Unendlich bleibt: Sie zahlt höchstens, was im Jahr noch wirkt. | 22.12.2026 |
| Riesige Mengen | Ladeflächen, Laderäume und Lagerplatz rechnen in `long`, Arbeitsplätze ohne Summe. Abgelehnt wird vor der Preisrechnung; gültige Mengen ergeben dasselbe. | 22.12.2026 |
| Reihenfolge | Bewerbungen, Karrenladung und Gedächtnis der KI stehen in Textordnung (ordinal) im Spielstand. Die Prüfsumme ändert sich dadurch gegenüber früheren Ständen. Verkauft ein Karren mehrere Waren, kann sich eine Geldsumme in der letzten Stelle ändern (auf 10 Stellen gleich, geprüft an zwei Partien). `Schiff._ladung` bleibt: Ein Schiff wird immer ganz entladen, bevor es neu lädt; eine Probe mit 11 Überfällen fand keine Abweichung. | 22.12.2026 |
| Sollwerte | Die drei Prüfsummen in `AlterSpielstandSollwertTests` sind neu gerechnet, allein wegen der Reihenfolge: Mit den alten Reihenfolgen von Karrenladung und KI-Gedächtnis galten im selben Kern noch die alten Werte. Sortiert und auf 9 Nachkommastellen gerundet sind alter und neuer Stand in allen drei Jahren gleich. `HafenRuhtTests` hält unverändert. | 22.12.2026 |

### Karrenweg am Brunnen vorbei (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Weg | Fahrten über einen Marktplatz führten durch seine Mitte, also durch den Brunnen. `Marktumfahrt` ersetzt das Stück auf dem Platz durch feste Stützpunkte im Platzmodell: Nord–Süd westlich zwischen Brunnen und Ständen, alle anderen außen um Stände und Bänke. Keine neue Wegsuche, Wahl des Weges und Karten unverändert. Gilt im Netz aller Wege (ab Datenversion 65) für Spieler und KI auf jeder Karte, sofern die Fahrt nicht weniger als 4,5 m neben der Platzmitte beginnt oder endet (siehe Offen; in Köln kommt das nicht vor). Fahrten, die am Platz enden, bleiben gleich. | 23.12.2026 |
| Markt ↔ Hafen | Beginnt bzw. endet am Halt der Karren des Betriebs statt in der Platzmitte. So rechnet der Kern die Strecke, die das Bild schon vorher vom Halt aus fuhr. | 23.12.2026 |
| Belag | Die Stücke auf dem Platz gehören zu keinem Weg der Karte und zählen wie die Marktlinien als Bezugsbelag. Darum kann eine Fahrt etwas länger und trotzdem 3 Minuten kürzer sein. Führt eine Straße der Karte durch den Platz, zählt auf diesem Stück (31 m) kein Karrenverkehr, und Ausbau oder Schlamm wirken dort nicht. | 23.12.2026 |
| Gegenprobe | Köln, vier KI-Häuser, main 6ca915874 + Zweig a6263a2ca gegen diese Änderung, Handkarren in Spielminuten: Alter Markt–Hafen 85 → 106 (Nordstraße) bzw. 92 (Weststraße), Heumarkt–Hafen 249 → 226 (Nordstraße) bzw. 256 (Weststraße), Neumarkt–Hafen 279 → 284 bis 311; Betrieb–Hafen höchstens 16 weniger; Betrieb–Betrieb: Handkarren auf 14 Strecken 8 bis 21 weniger (Grube am Silberberg–Holzschlag im Eichenforst 325 → 304), Großer Pferdekarren auf 34 Strecken 2 bis 16 weniger; Betrieb–Markt unverändert. Alle Karrenarten: Tabelle unten. Greybox und Probestadt sind nicht verglichen. Keine Balancing-Messung. | 23.12.2026 |
| Spielstand | Datenversion bleibt. Eine laufende Fahrt behält ihre gespeicherte Ankunft, erst die nächste rechnet neu. Eine beim Laden laufende Fahrt Markt–Hafen steht im Bild darum einmalig etwas versetzt. | 23.12.2026 |
| Tests | `KarrenwegBrunnenTests`: alle Fahrten in Köln mindestens 2,4 m (breitester Karren) neben Brunnen und Stellplätzen, Gespanne gegen Brunnen und Stände, Laden. Die Rundentests der Streife nehmen den Weg ohne Umfahrt: Fußgänger fahren nicht um den Brunnen herum. | 23.12.2026 |

Fahrzeiten in Köln, Spielminuten vorher → nachher (360 ist die Höchstdauer):

| Strecke | Handkarren | Pferdekarren | Großer Pferdekarren |
|---|---|---|---|
| Alter Markt–Hafen, Halt Nordstraße | 85 → 106 | 106 → 132 | 65 → 81 |
| Alter Markt–Hafen, Halt Weststraße | 85 → 92 | 106 → 115 | 65 → 71 |
| Heumarkt–Hafen, Halt Nordstraße | 249 → 226 | 312 → 282 | 192 → 174 |
| Heumarkt–Hafen, Halt Weststraße | 249 → 256 | 312 → 320 | 192 → 197 |
| Neumarkt–Hafen, je nach Halt | 279 → 284, 288, 311 | 349 → 355, 359, 360 | 215 → 219, 221, 240 |
| Bauernhof an der Mühle–Hafen (über den Alten Markt) | 309 → 306 | 360 → 360 | 238 → 235 |
| Betrieb–Hafen über den Heumarkt (1 Betrieb) | 297 → 281 | 360 → 351 | 229 → 216 |
| Betriebe–Hafen über den Neumarkt (9) | 360 → 360 | 360 → 360 | −14 bis +6 |
| Betrieb–Markt | gleich | gleich | gleich |

### Testlauf schneller: gemeinsame Kartenformen (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | Jede Partie rechnete auf ihrer Partiekarte Bett der Wege, Wasserplan und Karrennetz neu (im Mittel der vier Karten rund 60 ms je Start); die Wappen-, Hausfarben- und Zufallsgegner-Tests starten rund tausend Partien. | 23.12.2026 |
| Kartenformen | Partiekarten einer Karte teilen diese drei Formen (`Bauen/Kartenformen.cs`, ein Fach an der Karte, kein statischer Speicher, nicht im Spielstand). Es gilt nur für genau dieselbe Geometrie; die Einebnung unter Häusern bleibt je Partie. Auch im Spiel startet eine zweite Partie auf derselben geladenen Karte schneller. | 23.12.2026 |
| Heiße Schleifen | Karren je Minute einzeln statt mit `AddRange`, Ladeplan nur bei genug Ware, Unfälle ohne Kopie der Belegschaft: Partietests etwa 9 % schneller, gleiche Reihenfolge und gleicher Zufall. | 23.12.2026 |
| Tests | `Testdaten.Partiekarte` (eigene Partiekarte aus einer Vorlage je Faden, 39 Stellen), `Haardaten.Lesen` (einmal entpackt, je Abruf eine Kopie). Kein Test gekürzt, kein Sollwert geändert; neu `KartenformenTests` (4). | 23.12.2026 |
| Messung | Cloud-Rechner mit 4 Kernen, gemessen auf main 6be18fa7 + dieser PR: seriell 5:49 bis 6:45 → 3:54 bis 4:18 Minuten, `--parallel` (2 Fäden) 3:54 → 2:43, `--parallel=4` 2:51 → 2:19 und 2:22. Ausgaben aller Tests bis auf Zeitangaben gleich, `messen 15 6` mit und ohne Greybox zeichengleich. | 23.12.2026 |
| Datenversion | Bleibt: kein Wert, keine Regel, kein Feld im Spielstand geändert. | 23.12.2026 |
### Befunde der Wirtschaftsprüfung (PR #…)
### Befunde der Wirtschaftsprüfung (PR #696)

Tests: `WirtschaftsBefundeTests`. Keine Werte und keine Datenversion geändert.

| Thema | Entscheidung | Datum |
|---|---|---|
| Startkarren | Der Karren der Startausstattung (`Karren.Startkarren`, im Spielstand nur wenn wahr) bringt beim Verkauf keinen Erlös – sonst brachte Pachten, Verkaufen, Kündigen Geld aus dem Nichts. Abgeben geht weiter. Eine KI in Not gibt ihn nicht her; beim Tausch zählt er mit 0, sie tauscht ihn darum seltener. Ältere Spielstände kennen das Merkmal nicht, ihre Karren gelten als gekauft. Vom Nutzer bestätigt: Karren aus alten Spielständen bringen weiter den halben Preis. | 22.12.2026 |
| Lohn beim Entlassen | Nutzer: anteilig bis zu dieser Uhrzeit, wie beim Betriebsverkauf, auch Wächter und Hauswächter; sofort als Personalkosten gebucht. Die KI entlässt niemanden, für sie ändert sich dadurch nichts. Seit wann der Lohn zählt: siehe „Lohn ab der Einstellung“. | 22.12.2026 |
| Lohnstufe | Betriebsverkauf und Entlassen rechnen wie die Jahresabrechnung mit der Lohnstufe im Mittel der Arbeitsminuten (`Betrieb.MittlererLohnFaktor`), nicht mit der des Augenblicks. | 22.12.2026 |
| Lagen | `Lagenwesen.Ertragsfaktor` ist eine reine Abfrage; den Lagefaktor an den Marktständen setzt nur `MarktSetzen`. | 22.12.2026 |
| Karren umschalten | Steht ein automatischer Karren beladen daheim, lädt er zuerst ab. Vorher überschrieb das Beladen die Ware. | 22.12.2026 |
| Gewinn je Stück | Rechnet `PreisFaktor` und `RohstoffFaktor` des Betriebs ein (Vorarbeiter, Ladentheke) wie die Abrechnung; der Hinweis nennt beide Faktoren. | 22.12.2026 |
| Standesgebühr | Der nächste Stand braucht neben dem Reinvermögen die Gebühr in bar. | 22.12.2026 |
| Rücklage | `OffeneJahreskosten` rechnet die Vorratskammer ein wie die Zahlung. | 22.12.2026 |
| Unfall | In der letzten Stunde des Jahres gilt der Ausfall bis zu diesem Jahreswechsel, nicht für das ganze nächste Jahr. | 22.12.2026 |
| Barde | Ab 22 Uhr nicht mehr buchbar, außer im Gasthaus: Am Stammtisch wirkt er noch zum Jahreswechsel. | 22.12.2026 |
| Erfahrung im Umland | Bei zwei Rohstoffen sammelt niemand Erfahrung, wenn jeder Rohstoff, an dem gearbeitet wird, stillsteht. | 22.12.2026 |

### Lohn ab der Einstellung (PR #696)

Tests: `LohnAbEinstellungTests`. Keine Werte und keine Datenversion geändert.

| Thema | Entscheidung | Datum |
|---|---|---|
| Beginn | Nutzer: Der Lohn zählt erst ab der Einstellung, beim Entlassen, beim Betriebsverkauf und am Jahresende, für Arbeiter aller Stufen, Wächter und Hauswächter. Wer länger da ist, bekommt das ganze Jahr. Handgeld und Brief bleiben Einmalkosten, eine Beförderung ändert den Beginn nicht. | 22.12.2026 |
| Kündigung | Nutzer: Wer selbst kündigt, bekommt den Lohn anteilig wie beim Entlassen, die Meldung nennt den Betrag. Neues Statut, Verhaftung und Bankrott zahlen weiter nichts für das angefangene Jahr. | 22.12.2026 |
| Spielstand | Neue Felder `LohnAb`, `WaechterLohnAb`, `HauswaechterLohnAb`, nur im Jahr der Einstellung geschrieben. Fehlen sie (alte Spielstände), zählt das Jahr ab seinem Beginn. `EingestelltUm` steht schon in alten Ständen und taugt darum nicht als Lohnbeginn; es bleibt die Dienstzeit. | 22.12.2026 |
| Jahreswechsel | Die letzte Stunde wird abgerechnet, wenn die Uhr schon auf dem neuen Jahr steht. Bis zur Lohnzahlung zählt das alte Jahr: Wer dann kündigt, bekommt es ganz, wer dann anfängt, kostet erst im neuen Jahr. | 22.12.2026 |
| Rücklage | `OffeneJahreskosten` und `OffeneKosten` rechnen die Löhne ab der Einstellung, für den Verwalter und die Hochrechnung der KI. Lohnkosten im Jahr, Lohn je Arbeiter und Gewinn je Stück bleiben Jahresbeträge. | 22.12.2026 |
| Sollwerte | `AlterSpielstandSollwertTests` (drei Jahre) und `HafenRuhtTests` (drittes Jahr) sind neu gerechnet, allein wegen des Lohnbeginns: Löscht man ihn im selben Kern nach jeder Minute, gelten überall die alten Werte. Für den Sammelstand siehe „Zusammenführen der API-Prüfung“. `BetriebsrechnungTests` erwartet den Lohn eines um 9 Uhr Eingestellten jetzt ab 9 Uhr statt für das ganze Jahr. | 22.12.2026 |

### Befunde der Code-Prüfung: Familie, Geheimnisse, Rat, Gericht, Unterwelt (PR #696)

Jeder Fall ist mit einem Test in `ApiLebenTests` nachgestellt, der ohne die Behebung scheitert. Werte und Datenversion bleiben.

| Thema | Entscheidung | Datum |
|---|---|---|
| Abstürze | Taschendiebe: Sind in der angefangenen Stunde alle entlassen, bleibt die Beute, gefasst wird niemand (der Wurf bleibt, damit die Zufallsfolge gleich ist). Strafmaß: Der kleinste Ganzzahlwert wird abgelehnt. | 22.12.2026 |
| Kerker | Die Strafe gilt der Person: Mit dem Tod des Oberhaupts endet sie (`GefangenerTot`, ohne Wurf), auch wenn das Haus erlischt. Der Pranger gilt dem Haus und bleibt. Wer am Gerichtstag in den Kerker kommt, steht in der Sitzung danach nicht zur Wahl (Rat und Domprediger). | 22.12.2026 |
| Zweite Klage | Hat ein früheres Verfahren desselben Gerichtstags Beweise erledigt und reicht der Rest nicht, wird das Verfahren eingestellt: keine Entschädigung, kein Freispruch, die Gebühr bleibt. Fehlten die Beweise schon vorher, bleibt der Freispruch. | 22.12.2026 |
| Forderungen | Hinfällig werden: Lösegeld mit dem Tod der Geisel, alle Briefe von und an ein Haus, das ausscheidet (seine Geiseln sind frei), ein Erpresserbrief, sobald sein Geheimnis öffentlich ist. Eine Frage gehört zu genau einem Brief (Vergleich über das Jahr). | 22.12.2026 |
| Nacht der Diebe | Ohne Leute wird kein Auftrag ausgeführt. Um 20 Uhr erledigte Aufträge zählen bis zum letzten Versuch der Nacht mit (`DiebeStand.Erledigt`, nur nachts geschrieben). Eine zweite Sabotage am selben Betrieb lehnt die Bande ab, solange er brennt und in dieser Nacht noch Versuche folgen. | 22.12.2026 |
| Geheimnisse | Die Schande fällt erst nach der Ratssitzung weg und zählt so in zwei Sitzungen, wie Spielbuch und Meldung sagen. Gerede erreicht auch, wer das Geheimnis nur aus der Beichte kennt. | 22.12.2026 |
| Krankheit | Die Frist der Frage endet spätestens in der letzten Minute des Jahres, damit der Medicus der Voreinstellung vor der Jahresrechnung kommt. | 22.12.2026 |
| Haushalt | Das Kassenbuch merkt sich den Steuersatz seines Jahres (`KassenbuchStand.SteuersatzProzent`, nur geschrieben, wenn er vom geltenden abweicht); `HaushaltMit` rechnet von ihm aus. | 22.12.2026 |
| Zielvermögen | Nur Häuser im Spiel zählen. | 22.12.2026 |
| Hauschronik | Einträge der Jahresrechnung stehen im alten Jahr, wie Tod und Erbfolge (`Stadtwirtschaft.RechnetAltesJahrAb`); alte Einträge bleiben. Dazu Gründungsalter und „geb.“ berichtigt. Im Entwicklerfenster hat auch ein Kind ohne zweiten Elternteil Talente. | 22.12.2026 |
| Sollwerte | Der dritte Wert in `AlterSpielstandSollwertTests` ist neu, allein wegen der zweiten Klage (Gerichtstag 1408): Ohne diese eine Änderung galten im selben Kern alle drei alten Werte. `HauschronikUrteilTests` erwartete das neue Jahr und damit den Fehler. | 22.12.2026 |

### Krötenschleim, Geldleiher, zweite Klage, Ämtersperre (PR #696)

Tests in `ApiLebenTests`. Werte und Datenversion bleiben.

| Thema | Entscheidung | Datum |
|---|---|---|
| Krötenschleim | Nutzer: Die Krankheit dauert mindestens ein ganzes Spieljahr ab der Vergiftung, ohne Messung vorher. Kürzere Krankheiten enden also erst Ende des nächsten Jahres, solche mit `dauer` 2 wie bisher; Medicus und Schnaps heilen wie bisher. Folge: Ruhr und Lungenentzündung würfeln ohne Hilfe zweimal um den Tod (4 → 7,8 %, 8 → 15,4 %; je gelungenem Anschlag im Mittel 2,4 → 4,6 %). | 22.12.2026 |
| Krötenschleim, Sterberisiko | Nutzer: Das höhere Sterberisiko (im Mittel 4,6 % je gelungenem Anschlag ohne Hilfe) bleibt so. | 23.12.2026 |
| Geldleiher | Nutzer: Der Kreditausfall rechnet nach dem höchsten Kassenstand des laufenden Jahres (`Bankwesen.KassenHoechststand`, auch nach Abheben oder Diebstahl). Gibt die Kasse den Verlust nicht her, geht der Rest vom Bargeld ab, notfalls ins Minus wie eine fällige Kreditrate. Neues Feld `BankStand.KassenHoechststand`, nur geschrieben, wenn dieses Jahr Geld aus der Kasse ging; alte Stände beginnen mit dem Kassenstand von jetzt. Gilt ebenso für die KI; der erwartete Nutzen der Pfandkammer und der Hinweis in der Betriebsverwaltung rechnen mit demselben Wert. Mit dem Verkauf verfällt er. | 22.12.2026 |
| Zweite Klage | Nutzer: Wird sie eingestellt, behält die Stadt die Gerichtsgebühr (unverändert). | 22.12.2026 |
| Ämtersperre | Verdacht nachgestellt, kein Fehler, nichts geändert: Ein am Ende von Jahr J verurteilter Ratsherr ist in den Sitzungen am Ende von J, J+1 und J+2 gesperrt und in J+1 bis J+3 ohne Amt, also drei volle Jahre, wie Spielbuch und Urteil sagen. Die Sitzung am Ende von J+3 besetzt die Ämter für das vierte Jahr. Der Pranger rechnet genauso. | 23.12.2026 |

### Zusammenführen der API-Prüfung (PR #696)

Vier Zweige (Wirtschaft, Leben, KI und Bauen, Texte) auf main f59cd9c2. Werte und Datenversion (110) bleiben.

| Thema | Entscheidung | Datum |
|---|---|---|
| Lohngrenze der KI | Bleibt vorsichtig: Sie zieht volle Jahreslöhne aller Eingestellten ab, obwohl im Jahr der Einstellung nur der Rest fällig wird. Eine genauere Rechnung (`OffeneLohnkosten`) nur mit Messung. | 23.12.2026 |
| Sollwerte | `AlterSpielstandSollwertTests`: alle drei Jahre neu. Belegt: Lohn ab der Einstellung, Orks und Oger nur Männer, „erlernt den Beruf“ und die eingestellte zweite Klage zusammen zurückgenommen ergeben im selben Kern genau die Werte von main; was jede Änderung allein bewirkt, steht am Test. `HafenRuhtTests`: Der Wert aus „Lohn ab der Einstellung“ gilt unverändert. | 23.12.2026 |
| Texte | Lexikon, Ladetipps und Spielbuch nennen dazu: Lohn ab der Einstellung und beim Gehen, Karren vom Anfang ohne Erlös, Standesgebühr in bar, Ausfall nach dem höchsten Kassenstand, Barde nur bis 22 Uhr, Lohngrenze der KI. | 23.12.2026 |
| Freiherr | Nutzer: „Kaiserliche Privilegien beanspruchen“ ist gestrichen, dafür gibt es keine Regel. `privilegien` fehlt beim Freiherrn in `wirtschaft.json`; das Rathaus lässt die Zeile dann weg. Spielstände bringen ihre Daten mit, alte Partien zeigen den Satz weiter. | 23.12.2026 |
| Leerzeichen im Lexikon | `SpielertexteTests` prüft: nach jedem Satzzeichen ein Leerzeichen. | 23.12.2026 |

### Betriebsname wächst beim Ausbau mit (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | Nutzer (ET-8 „ja“): Der Name wächst beim Ausbau mit, bei allen Berufen gleich, für Spieler und KI: „Gießerei an der Ostgasse“ → „Schmiede an der Ostgasse“ → „Goldschmiede an der Ostgasse“. Nur die Betriebsart am Anfang wechselt, sofort beim Befehl (wie die Stufe); Lage, Hausname und Zusatz „II“ bleiben. „am“ und „an der“ hängen an der Straße, nicht an der Art. | 23.12.2026 |
| Eigener Name | Das Spiel hat keinen Befehl zum Benennen. Ein Name, der nicht mit einer Betriebsart des Berufs beginnt, bleibt trotzdem unverändert. | 23.12.2026 |
| Doppelte Namen | Regel des Neubaus: Ist der neue Name vergeben, bekommt er die nächste freie römische Zahl (nie zwei Zusätze). Ein früherer Name bleibt vergeben: Eine neue Gießerei an der Ostgasse heißt dann „… II“. Sonst zeigten alte Meldungen und Beweise auf das falsche Haus. | 23.12.2026 |
| Verweise | Alle Verzeichnisse nach Namen ziehen mit. Meldungen, Vorfälle und Spuren vor Gericht behalten den damaligen Namen und finden den Betrieb über die Liste der früheren Namen, ebenso Befehle von vor dem Ausbau. Fuhrleute und Arbeiter behalten ihr Aussehen (`UrsprungsName`). | 23.12.2026 |
| Spielstand | Neues Feld `FruehereNamen`, fehlt ohne Umbenennung. Datenversion bleibt 110. Beim Laden wird nichts umbenannt: Ein geladener Stand soll genau der gespeicherte sein, und der Spieler fände seinen Betrieb sonst ohne Meldung unter anderem Namen. Der nächste Ausbau holt den Namen nach; eine Goldschmiede aus einem alten Stand behält ihren. Nutzer: so lassen, nichts beim Laden umbenennen. | 23.12.2026 |
| Gegenprobe | `AlterSpielstandSollwertTests` rechnet im zweiten und dritten Jahr mit neuen Namen. Setzt man nur die Namen zurück (`Spielstandfelder.MitAltenBetriebsnamen`), gelten alle drei Sollwerte bitgleich weiter: Die Partie rechnet gleich. | 23.12.2026 |
| Gemerkte Namen in Tafeln | Karrenziel, Schiffsquelle und vorgewählte Karren folgen dem neuen Namen. Gibt es das Ziel nicht mehr, springt auch der gemerkte Wert auf „Markt“: Liste und Auftrag nennen immer dasselbe. | 23.12.2026 |

### Lumpen heißen Stoff (Datenversion 111, PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Name | Nutzer: „dass aus Lumpen das umbenannt wird in Stoff“. Die Ware heißt in Daten, Lexikon, Spielbuch, Icon und Innenraum-Modell „Stoff“; Preis, Zeit und Rezepte bleiben (Papier aus 2 Stoff). | 23.12.2026 |
| Alte Spielstände | `Speichern/Warenumbenennung.cs` bildet „Lumpen“ beim Laden an einer Stelle auf „Stoff“ ab (Schlüssel, Werte, Berufsbeschreibung). Meldungen und Chronik behalten den alten Text. | 23.12.2026 |
| Bleibt | Der Werkstoff „Lumpen“ in den gebauten Modellen und `materialbibliothek.json` (Tuch an Vorhängen, Kitteln, Betten) ist keine Ware; ein neuer Name hieße alle Modelle neu bauen. Ebenso die Lumpen des Bettlers. | 23.12.2026 |
| Gegenprobe | Dieselbe Partie mit beiden Namen läuft fünf Jahre bitgleich (`WarenumbenennungTests`). Die Sollwerte gelten nach Rückbenennung unverändert. | 23.12.2026 |
### Dauertest mit Zufall (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufbau | `Dauertest*.cs`: Aus einer Startzahl entstehen Startoptionen und zufällige Befehle aller Arten (per Reflexion, neue Befehle sind von selbst dabei), gültige und Unfug. Nach jedem Befehl: kein Absturz, Ablehnung mit Grund und ohne Änderung, Regeln am Spielstand (`Dauertestregeln`, je mit Fundstelle im Kern). Eine zweite Partie läuft über den Befehlsboten, wird zufällig gespeichert und geladen und muss bitgleich bleiben. Funde werden automatisch gekürzt. Der Zufall des Testers (`System.Random`) berührt den des Kerns nicht. | 23.12.2026 |
| Aufruf | `messen dauertest [Startzahlen] [Jahre]` – ein Zweig in `Messung.cs` wie die anderen langen Läufe, kein neuer Testschalter, `Program.cs` unberührt. Im Testlauf nur drei feste Startzahlen (`DauertestTests`, zusammen unter 20 s, in `LangsameTests`). `StressTests` prüft den Stress der Personen und ist kein Belastungstest – darum neue Dateien. | 23.12.2026 |
| Behoben | Je ein Commit mit Test in `DauertestFundeTests`: doppelte Betriebsnamen am Start (Köln, Messstadt: Spielstand nie ladbar), Absturz beim Fang eines schon entlassenen Taschendiebs, Aufzählungswerte, die es nicht gibt, Speichern nach Verkauf und Rückkauf durch ein KI-Haus, unbekannte Ware zurückhalten, beladener Karren beim Umschalten auf automatisch, verkaufte Betriebe als Brandziel, zwei Entwicklerbefehle. Keine Werte, keine Datenversion. | 23.12.2026 |
| Alte Kölner Stände | Nutzer: „Du musst alte Spielstände nicht reparieren.“ Stände, die vor der Behebung mit zwei gleichnamigen Plätzen begannen, laden weiter nicht; neue Partien bekommen keine doppelten Namen. | 23.12.2026 |
| Läufe | Zuletzt ohne Fund: 569 Startzahlen, 2.584 Spieljahre, 807.507 Befehle, 8.265 × gespeichert und geladen, auf main 6ca91587 + diesem Zweig. Vor den Behebungen fand jeder Lauf über 60 Startzahlen mehrere. | 23.12.2026 |
| Seltene Lagen | Befehle, die nur in einer seltenen Lage gehen (Ausbau, Entführung, Erpressung, Leerstand, Buße, Freilassen, Beichtgeheimnis, Knoten …), würfelt der Tester bevorzugt, sobald eine Abfrage des Kerns sie erlaubt; in der schnellen Welt sind Meistergrade, Lebensweise und Stadtrichter früh zu haben. `messen dauertest 60 4 --minuten=15` auf main 08bea7274 + diesem PR: 60 Startzahlen, 221 Spieljahre, 72.551 Befehle, 756 × geladen, kein Fund (Ausbau 32 ×, Buße 58 ×, Leerstand kaufen nur in zwei von vier Läufen je einmal). `Kuerzen` endet nach einer Zahl von Versuchen, nicht nach der Uhr. | 23.12.2026 |

### Würfeln um die Startplätze (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ablauf | Nutzer: Beim Partiestart würfeln alle zugleich um die Reihenfolge, auch allein gegen Rivalen, ohne Überspringen. Danach setzt einer nach dem anderen Wohnhaus und Betrieb. Beruf unabhängig davon. | 23.12.2026 |
| Wertung | Nutzer: Meier (21), dann Pasche 66 bis 11, dann 65 bis 31. Bei Gleichstand würfeln nur die Gleichen um ihre Plätze. | 23.12.2026 |
| Zu lange gewartet | Nutzer: Das Haus kommt hinter alle, sein Platz wird ausgelost. Die Fristen (2 Minuten, dann 15 Sekunden) zählt die Oberfläche, nicht der Kern: `StartplatzVerfallen`. | 23.12.2026 |
| Platz für alle | Nutzer: Rivalen dürfen in die Vorstadt ausweichen; eine frühe Wahl darf dem Letzten nicht den Platz nehmen. Umsetzung: Jedem fehlenden Gebäude ist eine Stelle freigehalten. Wer sie nimmt, darf das nur, solange sich eine neue findet (innen, sonst Vorstadt). Das gilt auch für den Spieler, mit Grund am Umriss. | 23.12.2026 |
| Rivalen setzen | Nutzer: abhängig vom Schwierigkeitsgrad, je schwerer, desto näher zur Stadtmitte. Gemeint ist die **Stärke der Rivalen** aus dem Menü (`KiStaerke`), nicht „Rivalen mit Umland“ (Teamleiter, 24.12.2026). Leicht: jede Stelle gleich wahrscheinlich, wie beim Startortlos. Normal leicht, Schwer deutlich zur Mitte: Eine Stelle mit halb so langem Weg zum Markt ist 1,15- bzw. 2-mal (seit Datenversion 118: 2,5-mal) so wahrscheinlich (`kiStaerke.stadtmitteNormal`, `stadtmitteSchwer`, Datenversion 116; 114 blieb frei). Für Wohnhaus und Werkstatt, je Haus nach seiner Stärke; ein verfallener Mensch wird immer gleich wahrscheinlich gelost. Werte vom Nutzer bestätigt (WU-20). | 25.12.2026 |
| Wirkung | 400 Partien (WIRTSCHAFTSMODELL „Startplatz je nach Stärke“): Normal lässt das Vermögen der Rivalen, wie es ist (+1 ± 1 %). Schwer hebt es in Köln mit drei Rivalen um 18 % (95-%-Bereich 10 bis 28), mit sieben um 10 % (4 bis 18), in der Probestadt mit drei um 7 % (1 bis 14) und mit sieben um 3 %, was von null nicht zu unterscheiden ist (−3 bis 9); der Spieler verliert im Mittel 5 ± 2 %. Das ist die zweite Messung, nach Balancing 5 und mit der Türvorsorge; sie bestätigt die erste (22, 14, 9 und 5 %). Der Letzte findet in Köln und der Probestadt immer eine brauchbare Stelle, darum keine Schonregel; nur auf der Testkarte Greybox ist seine beste auf Schwer schlechter als die durchschnittliche (109 gegen 81 Minuten). | 25.12.2026 |
| Stadtmitte | Der Weg über die Straßen zum nächsten Marktplatz (Fahrzeit des Handkarrens ab der Haustür, für jeden Beruf gleich, auch für Gardist und Geldleiher ohne Karren), nicht die Luftlinie: Die sagt in kleinen Städten fast nichts. Er folgt den Marktplätzen der Karte, also auch einem versetzten, und bei mehreren zählt der nächste. | 24.12.2026 |
| Schwer stärker zur Mitte | Nutzer, 27.12.2026: „HM-7 Empfehlung“ (schwere Rivalen etwas stärker zur Stadtmitte, auf allen Karten). `kiStaerke.stadtmitteSchwer` 2 → **2,5** (Datenversion 118); Normal und Leicht unverändert. Anlass: der Heumarkt westlich der Rheingasse, dort stand Schwer nur noch bei 0,76 des Weges von Normal, vorher 0,63. Mit 2,5 sind es über 16 Startwerte 0,62, mit den drei Startwerten des Tests 0,69 (Grenze 0,75). 2,2 reicht über 16 Startwerte (0,70), nicht aber für die drei des Tests (0,79); 2,4 liegt dort knapp an der Grenze (0,74). Vermögen nach 20 Jahren: in Köln kein messbarer Unterschied zu 2, auf der Greybox-Karte verliert der Spieler 5,6 ± 2,7 %. Messung: WIRTSCHAFTSMODELL „Startplatz je nach Stärke“. | 27.12.2026 |
| Kein Halt im Bild | Wegenetz und Wege rechnet der Partieaufbau (und das Laden) hinter dem Ladebildschirm. Damit schrumpfen auch die Halte nach dem ersten und dem letzten Gebäude (in Köln in der ersten Partie von 0,8 und 1,0 auf je 0,2 s). Dafür lädt die erste Partie je Stadt länger (Köln 3,7 statt 1,6 s auf dem NAS). | 25.12.2026 |
| Dauertest | Startzahlen, die durch 5 teilbar sind, beginnen mit Würfeln, auch mit mehreren Menschen (`--menschen=`). Erster Fund, behoben: Nach dem Setzen lehnte der Kern die drei Befehle anders ab als nach dem Laden. | 23.12.2026 |
| Unverändert | Gelost beginnen weiter Tests und Messungen, mit der alten Platzwahl die Probepartie und `--startwahl=1`. | 23.12.2026 |
| Befehle ohne Zeit | Solange gewürfelt und gesetzt wird, hat ein Befehl keinen Ziel-Tick in der Zukunft (er käme nie). Im Einzelspiel wirkt er wie bisher sofort, im Gleichschritt (`SofortWennZeitSteht` aus) mit dem nächsten `Tick`, ohne dass eine Minute vergeht. | 24.12.2026 |
| Befehlsprotokoll | Beginnt eine Aufzeichnung vor oder mitten im Würfeln, wirken die Befehle dieser Zeit beim Abspielen gleich und in der Reihenfolge der Aufzeichnung (vorher hing das Abspielen endlos). Fehlt einer, bricht es mit einer Meldung ab. | 24.12.2026 |
| Vorspulen | Abgelehnt, bis alle Häuser stehen; vorher meldete es Erfolg, ohne dass Zeit verging. | 24.12.2026 |

### Mehrspieler: Prüfung auf Gleichheit (PR #700)

Bericht: [mehrspieler-gleichheit-2312.md](../entwuerfe/mehrspieler-gleichheit-2312.md). Tests in `MehrspielerGleichheitTests`. Keine Werte, keine Datenversion, kein neues Format.

| Thema | Entscheidung | Datum |
|---|---|---|
| Fehler der Oberfläche | Wirft ein Zuhörer eines Kern-Ereignisses, rechnet der Kern zu Ende und gibt alle Fehler danach als `ZuhoererAusnahme` weiter; das Spiel läuft weiter und speichert. Nur andere Ausnahmen (Kernfehler) halten es an. Fehler am Anfang des Ticks (Rückruf eines Befehls) kommen wie bisher sofort: Von der Minute ist noch nichts gerechnet, der nächste Aufruf holt sie nach. | 23.12.2026 |
| Ende am Jahreswechsel | Die Siegbedingung wird vor `JahrBeendet` geprüft; wer in dem Ereignis speichert, bekommt das Ende in den Spielstand. Die Reihenfolge der Ereignisse bleibt. | 23.12.2026 |
| Kassenbuch | Posten in fester Reihenfolge, damit die Summen nach dem Laden bitgleich sind. | 23.12.2026 |
| Textvergleich | Nur nach Zeichenwerten, ein Test durchsucht den Kern. | 23.12.2026 |
| Befehlsbote | Wartende und aufgezeichnete Befehle sind eigene Kopien. | 23.12.2026 |
| Dauertest | `--menschen=n` macht KI-Häuser zu Häusern von Menschen, bis der Partieaufbau mehrere kennt. | 23.12.2026 |

### Gebeugte Straßennamen und „Regale kosten“ (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Straßennamen | Neue Werkstätten heißen „an der Hohen Straße“ statt „an der Hohe Straße“. „am“ oder „an der“ richtet sich nach dem Hauptwort: „am Feldweg Ost-Nord“, „am Eigelstein“. Beginnt ein Name mit einem Verhältniswort, bleibt er („Unter Fettenhennen“). Schon gespeicherte Namen bleiben alt. | 24.12.2026 |
| Einrichtung | Stücke in der Mehrzahl „kosten“, auch „Eiserne Riegel“ im Wohnhaus. | 24.12.2026 |

### Balancing 4: Holzwaren, Ablass, Amtsgehälter (Datenversion 112, PR „Balancing 5“)

Messung: WIRTSCHAFTSMODELL „Balancing 4“, Kurzfassung für den Nutzer [balancing-2312.md](../entwuerfe/balancing-2312.md). Alte Spielstände bringen ihre Werte mit und rechnen weiter wie bisher.

| Thema | Entscheidung | Datum |
|---|---|---|
| Holzwaren | Alle sieben Waren des Tischlers rund 3 % teurer (Nutzer, BA-1). Tischler von −17 auf −8 % gegen das Mittel. | 23.12.2026 |
| Ablass | 120 Gulden + ein Viertel vom Wert der Tat statt 250 + die Hälfte, Waren des Predigers höchstens 2 % teurer (Nutzer, BA-2: weniger stark als in der Probe). Köln +36 → 0 %, Greybox +3 → 0 %, Probestadt −16 → −21 %: Der Ablass wächst mit der Zahl der Häuser, der Preis allein löst das nicht. Keine neue Regel gebaut. | 23.12.2026 |
| Amtsgehälter | 600 / 375 / 225 / 112 statt 800 / 500 / 300 / 150 (Nutzer, BA-4; ganze Gulden, abgerundet). | 23.12.2026 |
| Nicht geändert | Karrentempo, Wechselgebühr und alle übrigen Werte. | 23.12.2026 |
| Messcode | `messen bericht … --partien=datei.jsonl` schreibt jede Partie als Zeile (Einzelwerte zum Nachrechnen, nicht einchecken); `--berufe=` und `--stile=ausgewogen` für kleine Proben. | 23.12.2026 |
| Sollwerte in Tests | Datenversion, Ablass und Gehälter nachgezogen; `Datenpfad.WieVorBalancing4` gibt die alten Werte für den Vergleich mit älteren Kernen. Die leere Stadtkasse braucht im Test drei statt zwei Jahre ins Minus. Der Test „KI wagemutig heuert Banden an“ nutzt Startwert 13 statt 7 (bei 7 erst im 7. Jahr; über 24 Startwerte in sechs Jahren 14 statt 13, also gleich). | 23.12.2026 |

### Balancing 5: Ablass, Waren des Predigers, Taschendiebe (Datenversion 113, PR „Balancing 5“)

Messung: WIRTSCHAFTSMODELL „Balancing 5“, Kurzfassung für den Nutzer [balancing-2312.md](../entwuerfe/balancing-2312.md).

| Thema | Entscheidung | Datum |
|---|---|---|
| Ablass und Predigerwaren | 80 Gulden + 15 % vom Wert der Tat, Waren des Predigers insgesamt 5 statt 2 % teurer als bis Datenversion 111, auf ganze Gulden gerundet (Nutzer, BA-6). Prediger −7 → −5 %, Probestadt −21 → −12 %. | 24.12.2026 |
| Taschendiebe | `beuteJeMinute` 1,12 statt 1,16 (Nutzer, BA-7). Dieb +9 → 0 %. | 24.12.2026 |
| Nicht geändert | Wechselgebühr des Geldleihers und Karrentempo (BA-8, später zusammen). | 24.12.2026 |
| Sollwerte in Tests | Ablasspreis (95 statt 145 Gulden im Beispiel) und Beute folgen den neuen Werten. `Datenpfad.WieVorBalancing5` gibt die Werte von Datenversion 112; `Balancing4Tests` prüft diesen Stand, `Balancing5Tests` den neuen samt den nicht freigegebenen Werten. | 24.12.2026 |

### Karren: Abladen bis zur Lagergrenze, feste Kennung, bestätigter Preis (PR #728)

| Thema | Entscheidung | Datum |
|---|---|---|
| Abladen (KF-10, Nutzer: ja) | Je Ware kommt nur ins Lager, was hineinpasst, der Rest bleibt auf dem Karren. Für Spieler und KI, von Hand und bei automatischer Ankunft. Passt gar nichts, wird der Befehl abgelehnt. | 26.12.2026 |
| Rest auf automatischen Karren | Umsetzung, Nutzerfrage unter „Offen“: abladen, sobald Platz ist, sonst mitnehmen und verkaufen; zurückgehaltene Ware nicht. Liegt sie auf allen Ladeflächen, wartet der Karren, statt leer zu pendeln. | 26.12.2026 |
| Handelsauftrag mit Rest | Ein Auftrag verkauft nur, was bestellt ist (`Handelsplan.Verkauf`, im Spielstand `AuftragVerkauf`). Der Rest fährt hin und zurück mit; reichen die Ladeflächen oder das Lager dafür nicht, wird vor dem Start abgelehnt, auch beim Start eines vorgemerkten Auftrags. Die KI nimmt für ihren Vorrat dann einen anderen Karren. | 26.12.2026 |
| Karrenverkauf | Abgelehnt, solange die Ladung nicht ins Lager passt (sonst ginge sie verloren oder über die Grenze). Beim Verkauf des Betriebs gilt keine Grenze, denn das Lager wird ausgezahlt. | 26.12.2026 |
| Feste Kennung | `Karren.Kennung` zählt je Partie hoch und kehrt nie wieder; Nummer und Name können das nicht leisten. In den Befehlen wahlweise, ohne sie gilt die Nummer wie bisher (KI, alte Protokolle). Ältere Spielstände bekommen sie beim Laden. | 26.12.2026 |
| Bestätigter Preis | Der Befehl nennt den angezeigten Betrag; ist es inzwischen schlechter, geschieht nichts. Für den Einkauf ebenso (`Hoechstkosten`). | 26.12.2026 |

### Heumarkt mit Ringfahrbahn und Buchungen (Datenversion 117, PR #745)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bau (HM-1) | Der Kölner Heumarkt bekommt Ringfahrbahn, vier Halte für Pferdewagen und drei Buchten für Handkarren; etwas längere Fahrten sind in Ordnung (Nutzer: „Ja“). Seit der Verlegung westlich der Rheingasse (27.12.2026) sind es zwei Zufahrten für Karren und damit **zwei** Buchten, siehe `docs/bereiche/leveldesign.md`, „Heumarkt westlich der Rheingasse“. | 25.12.2026 |
| Selbst gefahren (HM-2) | Ein selbst geschickter Karren fährt nicht von selbst heim; er steht und belegt seinen Halt, bis der Spieler ihn wegschickt (Nutzer: „Nein“ zur Heimfahrt von selbst). | 25.12.2026 |
| Längere Fahrten (HM-3) | Der Heumarkt bleibt, wie er ist, obwohl die Rivalen dort nach 20 Jahren 5 bis 10 % weniger Vermögen haben und die Fahrten in den Jahren 16–20 am Soll von 10 % liegen; die Straßen am Platz werden nicht breiter (Nutzer: „HM-3: A“). | 26.12.2026 |
| Karrentempo | Alle Karren ×1,1 (1,1 / 0,88 / 1,43 m/s) nach dem Plan, damit die Fahrten im Schnitt höchstens 10 % länger werden. Die Wechselgebühr (BA-8) bleibt. | 26.12.2026 |
| Warten vor der Fahrt | Gebucht wird beim Losschicken; wer warten muss, wartet daheim oder am Halt, nie auf der Straße. | 26.12.2026 |
| Spiel-KI | Verkauft keinen Karren mit gebuchter Fahrt. Für Wegebau und Wegeantrag zählen die im Vorjahr gefahrenen Wege, jede Karrenart, jeder Halt und jede Richtung für sich (nur in Städten mit Ringfahrbahn), auch die Fahrten zum Alten Markt, wenn der Heumarkt voll ist. | 26.12.2026 |
| Bahn und Buchung | Eine Buchung hält ihre Minuten je Punkt fest. Belag und Jahreszeit, die sich unterwegs ändern, gelten erst für die nächste Fahrt; geladen und ungeladen fährt der Karren dieselbe Bahn. Sie merkt sich auch den Hof, von dem er kam: Ein Betrieb darf weiter verkauft werden, während ein Karren von dort am Halt steht. | 26.12.2026 |
| Tests | `MarktringTests`, `MarktringPruefungTests`, `MarktfensterTests`, `MarktbuchungTests`, `MarktbuchungFaelleTests` nach den Sollwerten des Plans; `MarktringRandfaelleTests`, `MarktbuchungLadenTests`, `WegebauRingTests` nach der unabhängigen Prüfung. | 26.12.2026 |
| Startwege am neuen Heumarkt (HM-9) | Nutzer: „H-9 Empfehlung“, also Variante A: Die längeren Karrenwege am Heumarkt sind so gewollt, die festen Testplätze S1 und S2 bleiben. Zahlen (Halteplatz bis Halt): Am Heumarkt ist der kürzeste Weg unter 182 geprüften Gießereiplätzen 48,8 m, S1 fährt 70,8 m, S2 110,1 m, die übrigen sechs 19,5 bis 24,5 m; über alle acht liegen damit rund 90 m zwischen dem kürzesten und dem längsten Weg. Der alte Vergleich über alle acht (19,5 bis 24,5 m, Unterschied höchstens 4,5 m) gilt unverändert streng auf der Referenzkarte „Köln bis Datenversion 116“ (`Altkarte.KoelnBis116`, `MarktplaetzeTests`). | 27.12.2026 |
| Abstand am selben Hof | Wagen vom selben Hof fuhren vor den Zufahrten ineinander. Die Suche verschiebt jetzt die Abfahrt, bis sie auch dort Abstand halten (Regel 6, `Hofabstand`): hintereinander an jedem gemeinsamen Punkt, im Gegenverkehr an Ecken und am Hof. Gerechnet nur aus den Buchungen, ohne Zufallszahl und ohne neues Feld im Spielstand. Teamleiter: für Karren derselben Art null Überdeckung (die Strecken sind mit rund 12 cm Zugabe gerechnet, geprüft wird nur „kein Berühren“); dafür kommen zwei und drei Handkarren vom selben Hof im Mittel 6 bis 7 Minuten später an (Zahlen in `docs/WIRTSCHAFTSMODELL.md`). Auch hinter einem größeren Karren gilt der Abstand immer. Hinter einem kleineren (Reihenfolge der `Karrenklasse`, `Hofabstand.Immer`) hält er Abfahrt, Ankunft, Abfahrt am Halt und Heimkehr je höchstens 15 Minuten auf (`Hofabstand.Hoechstens`, siehe HM-10; die Abfahrt eigens, weil sie sonst am sich öffnenden Stadttor um 40 Minuten springt, die Ankunft aber nur um 2): Gibt es bis dahin keine freie Abfahrt, fährt der Karren zur frühesten sonst erlaubten Minute, und die Überdeckung unterwegs ist hingenommen. Die Regeln für Zufahrt, Halt und Buchungszone gelten immer. Verworfen: Handkarren an Ecken ausnehmen (rund 1 Minute, aber sie überdeckten sich weiter). | 28.12.2026 |
| Größerer Karren hinter einem kleineren (HM-10 vom 28.12.2026) | Nutzer: „HM-10 Empfehlung.“ Empfehlung war A: Die Grenze von 15 Minuten bleibt, die Überdeckung unterwegs wird vorerst hingenommen, die Verbesserung im Bild folgt als eigener Schritt (`docs/bereiche/darstellung.md`, „Offen“). Größter Fall: Der Große Pferdekarren steckt bis zu 38 Spielminuten (Gesamtdauer je Rundfahrt) im Pferdekarren, 2,4 m tief (alle Zahlen in `docs/WIRTSCHAFTSMODELL.md`); auf main (alter Platz) kam das bis auf einen Fall nicht vor. Verworfen: Abstand ohne Grenze (der Große käme bis zu dreieinhalb Stunden später heim); im Bild nur den hinteren Wagen zurückhalten wie auf main (der Große muss 21 bis 57 Minuten vor dem Pferdekarren in die Buchungszone und könnte das nicht aufholen). | 28.12.2026 |
| Freigabe (HM-19) | Nutzer: „Ja“. Der Heumarkt kommt nach dem Cloud-Paket 3 (PR #744) in den Hauptstand, sobald die vier Prüfungen grün sind. | 29.12.2026 |
### Kleinkram vom 28.12.2026 (PR #744)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tor an der Mauerecke (K107) | Die Kartenprüfung meldet `tor-ecke` als Hinweis, wenn ein Mauerstück oder Turm derselben Mauer in der Durchfahrt eines Tores steht. Geprüft wird nur die Überdeckung, nicht der Abstand zur Ecke; der Hinweis nennt den nötigen Abstand: 7,6 m, an einer spitzen Ecke (unter etwa 46°) mehr, weil dort die Nachbarstrecke durch das Tor läuft (30°: 12 m, 20°: 18 m). Eigelstein- und Severinstor in Köln haben am Hang mit Absicht eine Ecke 3,8 m neben sich und sind frei. Keine Karte des Spiels löst den Hinweis aus (`TorEckeTests`). | 28.12.2026 |
| Posten eines Handelsauftrags (K111) | Prüfen, summieren und melden ordinal nach der Ware (`Stadtwirtschaft.Auftragsposten`). Regeln und Werte unverändert. | 28.12.2026 |

### Mehrspieler: Pause, Jahresende, eilige Fragen (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Pause (MP-1) | Für jeden unbegrenzt. Ersetzt das frühere „begrenzt“. | 27.12.2026 |
| Jahresende (MP-2) | Hält für alle an. Nutzer: „sobald ein Spieler komplett durchgeklickt hat, haben die restlichen dann noch 60 Sekunden Zeit“, dann beginnt das nächste Jahr. | 27.12.2026 |
| Eilige Fragen (MP-3) | Solange jemand eine eilige Frage offen hat, läuft das Spiel für alle einfach schnell. | 27.12.2026 |
| Tempo | Schneller nur, wenn alle zustimmen (ältere Entscheidung). Die Empfehlung „das Tempo wählt der Gastgeber“ gilt nicht. | 27.12.2026 |

### Bauzonen: von Hand geänderte Zone ist nicht mehr „berechnet“ (PR #744)

| Thema | Entscheidung | Datum |
|---|---|---|
| Merkmal `berechnet` | Jede Änderung von Hand löscht es (Ecke ziehen, einfügen, löschen; Zone verschieben; Lage, Kennung, „nur Werkstätten“), auch die reinen Eigenschaften, denn auch sie gingen sonst bei der nächsten Rechnung verloren. Rückgängig stellt es wieder her. | 28.12.2026 |
| Gelöschte Zone | Unverändert: Wer eine berechnete Zone löscht, bekommt sie bei der nächsten Rechnung wieder; dauerhaft frei hält ein Lage-Gebiet „keine“. | 28.12.2026 |

### Mehrspieler: mehrere Menschen im Kern, Schritte 0.2, 0.6 bis 0.8, 1.1, 1.2 (PR #744)

Beschreibung: [architektur/kern.md](../architektur/kern.md), „Mehrere Menschen in einer Partie“. Tests: `MehrereMenschenTests`. Keine Werte, keine Datenversion, kein neues Format. Verglichen mit main 2af19b2f: 40 Partien ohne Befehle (vier Karten und ohne Karte, je 6 Jahre, durchgehend und mit Laden) und 120 Aufbauten Prüfsumme für Prüfsumme gleich; von 300 Partien mit zufälligen Befehlen eines Menschen weichen 3 ab, alle durch 0.2. Unabhängig nachgestellt am 28.12.2026 (main 2af19b2f gegen diesen Zweig, zweimal 300 Partien mit Zufallsbefehlen eines Menschen, Zustand nach jedem Befehl und alle 30 Minuten verglichen): 2 und 1 Partie weichen ab. Nimmt man im Zweig nur 0.2 zurück, sind alle 600 Zeile für Zeile gleich main; main mit nur 0.2 ist in allen 600 gleich dem Zweig. Auslöser ist immer Entlassen oder Einstellen, das die Zahl der wirtschaftenden Häuser ändert, gefolgt von einem Befehl mit Marktpreis in derselben Minute (größter Unterschied beim ersten Befehl: 485,7 gegen 484,6 Gulden).

| Thema | Entscheidung | Datum |
|---|---|---|
| Hausnamen (0.7) | `KontoEroeffnen` lehnt einen vergebenen Namen ab, verglichen nach Zeichenwerten wie in den Befehlen. | 28.12.2026 |
| Einwohner (0.2) | Neu gezählt wird nach einem Befehl zwischen zwei Minuten nur, wenn sich die Zahl der wirtschaftenden Häuser geändert hat. Befehle der KI in der Minute zählen nicht einzeln: Sonst änderten sich alle Partien. | 28.12.2026 |
| Spielende je Haus (0.6) | Der Kern beendet die Partie, wenn das letzte Haus eines Menschen ausscheidet, im selben Augenblick und mit demselben Grund wie bisher die Oberfläche. Die Regel ist ein Schalter im Spielstand (`EndetOhneMenschen`), standardmäßig aus: Tests und Messungen rechnen auch ohne das Haus des Spielers weiter. Bei mehreren Menschen nennt der Grund das letzte Haus; was ein ausgeschiedener Spieler sieht, kommt mit 3.3. | 28.12.2026 |
| Aufstellung (1.1) | `NeuePartie.Menschen` als Liste; ohne sie bleibt alles beim einen Menschen. Beruf, Name, Wappen und Kennung nur einmal je Partie (Beruf: Nutzer 11.11.2026; der frühere Satz „jeder Beruf mehrfach“ war falsch). Menschen und Rivalen zusammen höchstens so viele, wie in die Bauzonen passen. Auf einer Karte ohne Bauzonen nur ein Mensch. | 28.12.2026 |
| Startgeld | Für alle Menschen gleich (`NeuePartie.Startvermoegen`). | 28.12.2026 |
| Spielstand (1.2) | Neue Liste `Menschen`; `Spielerkonto` bleibt als „Haus an dem Rechner, der gespeichert hat“, weil die Prüfung der Spielstanddatei und der Titel es brauchen. Im Einzelspiel fehlt die Liste; neu in der Datei ist dort nur `"EndetOhneMenschen": true` (die Hauptszene schaltet die Regel ein, ohne sie fehlt das Feld). Beim Laden mit Kennung nie ein fremdes Haus. Nicht in der Prüfsumme: Die Liste rechnet nichts. | 28.12.2026 |
| Spielstand prüfen | Nennt die Liste der Menschen oder das `Spielerkonto` ein Haus der KI, ein fehlendes Haus oder ein `Spielerkonto` außerhalb der Liste, wird der Spielstand mit Begründung abgelehnt; mit einem KI-Haus als Spieler lässt sich nicht speichern. | 28.12.2026 |
| Niemand mit Kennung | Bei mehreren Menschen ohne jede Kennung gibt das Laden kein Haus zurück statt das dessen, der gespeichert hat; mit einer Kennung im Aufruf auch dann, wenn die Liste fehlt oder gekürzt ist (mehr als ein Haus ohne KI). Im Einzelspiel bleibt es beim `Spielerkonto`. | 28.12.2026 |
| Prüfsumme | `EndetOhneMenschen` zählt mit. Ausgeschaltet steht das Feld nicht im JSON: Alle festgehaltenen Werte und Partien ohne die Regel bleiben gleich. | 28.12.2026 |
| Zustandsänderer (0.8) | `internal`, wo nur der Kern sie braucht. `KarteSetzen` und `KontoEroeffnen` bleiben öffentlich für `tools/Kartenbau`. | 28.12.2026 |

### Sichtbarkeit des letzten Gerichtstags (PR #749)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gericht und Jahresbericht | Beide fragen mit LetzterGerichtstagFuer das eigene Haus ab. Urteile und Einstellungen sind öffentlich. Spitzelberichte und Gerüchte aus der dunklen Ecke sieht nur das Haus der jeweiligen Meldung. Der Jahresbericht zeigt die ersten sechs sichtbaren Zeilen. | 29.12.2026 |
| Spielstand | Zu jedem Text steht die Kontonummer des Empfängers oder null für öffentlich. Fehlt die Zuordnung in einem alten Stand, bleibt der Bericht bis zum nächsten Gerichtstag leer. | 29.12.2026 |

### Geheime Spitzelaufträge (PR #749)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Nur der Auftraggeber sieht beim Ansetzen das Ziel (Haus oder Ratsherr). Die KI meldet vertraulich, Spieler erhalten wie bisher die lokale Befehlsantwort. Verlauf und Rivalenbericht zeigen keine fremden Aufträge. Beobachtungshinweis, Urteile und Spitzelberichte bleiben unverändert. | 29.12.2026 |
### Kostenlose Aktionen bei Schulden (PR #749)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bargeld | `Konto.Deckt` lässt kostenlose Aktionen und reine Verkäufe auch bei Schulden zu. Für Zukäufe muss das Bargeld samt Erlös reichen. | 29.12.2026 |
| Verkaufsfahrt im Minus (SV-1, Nutzer) | Eine reine Verkaufsfahrt ist erlaubt, wenn ihr geschätzter Erlös Zoll und Geleit dieser Fahrt deckt. Der Erlös steht erst am Ziel fest: Bringen Preis oder Überfall weniger, wächst die Schuld höchstens um die Fahrtkosten. Mit Guthaben ändert sich nichts. | 29.12.2026 |
### Bausystem „nur Bauplätze“ (Datenversion 119, PR #749)

Nutzer, 29.12.2026: „da, wo Bauplätze sind, und das ist eigentlich überall, werden auch Füllhäuser gesetzt und das zufallsgeneriert. Und wenn da ein Spieler, ob das jetzt ein KI-Spieler ist oder ein ganz normaler, da was hinbauen will, dann verschwindet das Füllhaus. […] Es gibt an sich eigentlich keine festen Häuser, sondern es gibt nur Bauplätze.“ Ersetzt die Sperre vom 05.12.2026.

| Thema | Entscheidung | Datum |
|---|---|---|
| BS-1 Nachwachsen | Nutzer: In einer Lücke steht zufällig nach 1 bis 2 Spieljahren wieder ein Füllhaus (`lueckeMindestJahre` 1, `lueckeHoechstJahre` 2; vorher 2 und 4). Bauen darf man dort immer, ob Lücke oder Füllhaus. | 29.12.2026 |
| BS-2 Partiebeginn | Nutzer: Etwa drei von vier freien Plätzen tragen ein Füllhaus (`anteilFuellhaus` 0,75). Umsetzung: Frei ist ein Platz ohne Haushalt, Wohnhaus und Betrieb. Die leeren Plätze vom Beginn bleiben leer, bis jemand baut oder einzieht, wie bisher das Bauland. | 29.12.2026 |
| BS-3 Umzug | Nutzer: Füllhäuser weichen auch Einwohnern. Ein Haushalt, dessen Haus weicht, zieht in das nächste Füllhaus ab 4 m. | 29.12.2026 |
| BS-4 Einwohnerzahl | Nutzer: Die Stadt wächst nicht. Die Zahl der Haushalte kommt weiter aus der Belegung der Karte (`Bauwesen.Wohnplaetze`); gelost wird nur, wo sie wohnen. | 29.12.2026 |
| Los | Eigene `Zufallsquelle` aus dem Startwert (`Zeilenlos`), wie beim Startortlos und Familienbuch. Aus dem laufenden Strom ginge es nicht: Die Plätze entstehen beim ersten Abruf, und den kann die Darstellung auslösen. Die Frist einer Lücke kommt wie bisher aus dem laufenden Strom. | 29.12.2026 |
| Abriss-Geld | Unverändert: Ein Füllhaus kostet so viel wie bisher eine Kulisse. | 29.12.2026 |
| L-Eckhaus | Es steht auf drei Plätzen und verschwindet, sobald einer davon oder seine Fläche bebaut oder bewohnt wird; auf den übrigen stehen dann einfache Häuser. | 29.12.2026 |
| Wege | Der Fußverkehr der Wege rechnet weiter mit der Belegung der Karte, damit sich an den Straßen nichts ändert. | 29.12.2026 |
| Spielstand | Neu: `Startfrei` (leere Plätze vom Beginn). Stände ohne das Feld laden mit der Belegung der Karte. | 29.12.2026 |

### Nicht bauen, solange es brennt (BS-5, PR #749)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel (Nutzer) | „Ja, erst wenn die gelöscht sind, kann man dort bauen.“ Gesperrt ist jeder Platz mit brennendem Haus, für Spieler und KI, mit dem Grund „Hier brennt es noch.“ | 29.12.2026 |
| Prüfung | Bauen prüft `Bauwesen.PlatzVerboten` (`BrandVerboten`), also auch bei der Ausführung: Ein Befehl, dessen Ziel inzwischen brennt, wird abgelehnt und kostet nichts. Ein Haus der Zeile zählt, sobald eines seiner Stücke überdeckt wäre; ein während des Brands abgerissenes Haus sperrt mit seiner ganzen Grundfläche (im Spielstand `Abrissbraende`). Auch der Ausbau eines brennenden Wohnhauses oder Betriebs ist gesperrt. Betriebe werden über ihren Platz geprüft (`Blitzwesen.BrenntStandort`), nicht über das Betriebsobjekt. | 29.12.2026 |
| BS-6 (Nutzer) | „BS-6: Ja.“ Ein brennendes Haus ist bis zum Löschen auch für Einzug, Kauf und Abriss gesperrt. Einwohner suchen ein anderes Haus oder warten und ziehen ein, sobald ein Feuer ausgeht; niemand geht verloren. Kauf und Abriss eines brennenden Leerstands werden mit „Hier brennt es noch.“ abgelehnt, ohne Geld; ebenso Kauf, Pacht und Rückkauf einer brennenden Werkstatt oder eines Umlandbetriebs (`LiegenschaftErwerbVerboten`). Verkaufen bleibt erlaubt. Auch Spieler- und KI-Häuser ziehen nicht in ein brennendes Haus: Ein laufender Umzug wartet bis zum Ende des Feuers. | 29.12.2026 |
| BS-7 (Nutzer) | „Ja.“ Überall, wo der Spieler davon liest, heißt es „Füllhaus“ statt „Kulisse“ (Bauvorschau, Rückfrage samt Tooltip, Spielbuch). Bezeichner im Code bleiben. | 29.12.2026 |
