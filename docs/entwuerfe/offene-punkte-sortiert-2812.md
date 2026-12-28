# Offene Punkte sortiert, Stand 28.12.2026

Alle Punkte, die auf dem Zweig `integration/cloud-paket-2812` (93dbee60) noch offen sind, jeder in genau einer Gruppe. Was gerade läuft und was als Nächstes kommt, steht kurz in [STAND.md](../STAND.md). Den vollen Wortlaut jedes Punkts findest du in `docs/bereiche/`, die Belege in [offene-punkte-2812.md](offene-punkte-2812.md) und [offene-punkte-2712.md](offene-punkte-2712.md); dort gelten dieselben Nummern.

In `docs/bereiche/` ist nichts gestrichen. Die Gruppe „Vorschlag streichen“ ist nur ein Vorschlag, darüber entscheidest du.

## Übersicht

| Bereich | jetzt machen | später machen | nur im Spiel prüfen | wartet auf den Nutzer | Vorschlag streichen | zusammen |
|---|---:|---:|---:|---:|---:|---:|
| Darstellung | 34 | 171 | 99 | 9 | 104 | 417 |
| Kern | 0 | 47 | 4 | 11 | 29 | 91 |
| Oberfläche | 7 | 22 | 12 | 3 | 6 | 50 |
| Modelle | 2 | 12 | 8 | 2 | 5 | 29 |
| Sound | 1 | 10 | 1 | 9 | 7 | 28 |
| Leveldesign | 0 | 9 | 2 | 1 | 6 | 18 |
| Infra | 0 | 1 | 1 | 0 | 0 | 2 |
| Spiel-KI | 1 | 5 | 0 | 3 | 1 | 10 |
| **zusammen** | **45** | **277** | **127** | **38** | **158** | **645** |

- **Woher die 645 kommen:** 560 Einträge stehen unverändert oder gekürzt unter „Offen“ und tragen ihre alte Nummer. 31 sind neu gefasste Reste älterer Einträge, ebenfalls mit alter Nummer. 29 stehen in den Bereichsdateien außerhalb von „Offen“. 25 sind neu und haben hier eine Nummer bekommen.
- **Neue Nummern:** D471 (darstellung.md:409), D472 (darstellung.md:410), D473 (darstellung.md:415), D474 (darstellung.md:416), D475 (darstellung.md:417), D476 (darstellung.md:418), D477 (darstellung.md:436), D478 (darstellung.md:437), D479 (darstellung.md:438), D480 (darstellung.md:439), D481 (darstellung.md:440), D482 (darstellung.md:441), D483 (darstellung.md:442), D484 (darstellung.md:443), D485 (darstellung.md:444), D486 (darstellung.md:445), D487 (darstellung.md:446), D488 (darstellung.md:447), D489 (darstellung.md:448), O65 (oberflaeche.md:67), O66 (oberflaeche.md:80), M36 (modelle.md:62), M37 (modelle.md:63), M38 (modelle.md:64), M39 (modelle.md, nur auf main). M13 ist derselbe Punkt wie M14 und zählt nicht mit.
- **Schon in Arbeit** sind 16 Punkte, sie tragen „läuft“. **Fertig gebaut, aber noch nicht im Spiel** sind 7: D46, D113, D434, D489, K22, K40, K94.
- **Kürzel:** CL-… sind Cloud-Aufträge, HM Heumarkt, HA neue Hand, FU neuer Fuß, DL Deckenlicht; siehe [STAND.md](../STAND.md). CL-32 ist erst ein Plan.
- **Größe:** klein ist bis etwa ein halber Tag, mittel bis etwa drei Tage, groß mehr. Das sind Schätzungen nach dem Text der Einträge.
- **Wie sortiert wurde:** Die Einträge sind gelesen und nach ihrem Inhalt eingeordnet. Am Code ist nur ein Teil der 15 lohnendsten nachgesehen, das Spiel lief nicht. 19 Punkte sind als unsicher gekennzeichnet: Dort ist nicht klar, ob der Punkt noch zutrifft oder wie groß er ist.
- **Nicht mitgezählt:** 7 Einträge, die erst mit den Zweigen `kern/mehrere-menschen-2-cloud` (5) und `integration/schnelle-punkte-2812-cloud` (2) dazukommen. Die zwei Fragen daraus stehen unten als 1 und 2.

## Die 15 lohnendsten „jetzt machen“

Von 45 Punkten der Gruppe laufen 11 schon. Aus den übrigen 34 sind diese hier am lohnendsten. „In der Cloud“ heißt: ohne Godot und ohne Bild machbar. Bei allen, die man sieht, fehlt danach noch der Klicktest am PC.

| | Nr. | Was du davon hast | Größe | In der Cloud möglich? |
|---:|---|---|---|---|
| 1 | D472 | Eine zweite Partie belegt nicht mehr rund 1 GB zusätzlichen Grafikspeicher | mittel | nein, Suche braucht das laufende Spiel |
| 2 | D358 | Kein Standbild von 2 Sekunden mehr kurz nach dem Laden von Köln | mittel | nein, Messung braucht das laufende Spiel |
| 3 | O66 | Ein geladener Spielstand zeigt den letzten Blick statt der ganzen Karte | mittel | ja; ändert auch `Speicherstand.cs`, also mit Kern |
| 4 | O65 | Neue Fenster für Personal, Familie und Rat, dazu eine Rückfrage vor „Entlassen“ (von dir entschieden) | mittel, unsicher | ja, Aussehen am PC prüfen |
| 5 | D369, D368 | Verletzte Ratsherren und Kandidaten hinken auf der Straße, mit Klappe oder Verband | mittel | teilweise, Bewegung nur im Bild zu beurteilen |
| 6 | O37 | Bei der Platzwahl sagt das Spiel, warum ein Knopf gerade nichts tut | klein | ja |
| 7 | D324 | Knopf „Hinsehen“: Die Kamera springt zu deinem Karren | klein | ja |
| 8 | O57 | Ratsfrauen heißen nicht mehr „ihn“, „Ihr“ und „Euch“ sind einheitlich | klein | ja |
| 9 | O14 | Fenster nennen, zu welchem der drei Kölner Märkte ein Karren fährt | klein | ja |
| 10 | O15 | Zeitstrahl zeigt Eis und Festmarkt, Tafeln zeigen die Wirkung der Jahreszeit | mittel | ja |
| 11 | D452 | Bei Tempo 4 läuft niemand mehr bis zu 8 Sekunden auf der Stelle | mittel | teilweise |
| 12 | D405 | Keine Lücken mehr in der Stadtmauer am Hang | klein | ja, Rechnung und Test |
| 13 | D430 | Die alte Wohnstube wird nicht mehr unsichtbar mitgebaut: weniger Speicher und Wartezeit | klein | ja, Raumwechsel am PC prüfen |
| 14 | D167 | In Köln verteilen sich Vögel, Wachen und Stadtbauten, statt sich am Heumarkt zu drängen | mittel | ja |
| 15 | S2 | Hafen und übrige Werkstätten bekommen Geräusche | mittel | nur der Einbau; Aufnahmen fehlen, vorher S11 klären, und du musst sie hören |

## Fragen an dich

Schon Entschiedenes ist weggelassen. Wo es eine ältere Regel von dir gibt, steht sie dabei. „Wie empfohlen“ reicht als Antwort.

| | Frage | Beispiel | Empfehlung | Punkte |
|---:|---|---|---|---|
| 1 | Dürfen zwei Menschen in einer Partie dieselbe Hausfarbe haben? | Zwei Spieler mit rotem Wappen: Wem gehört das rote Haus? | Der Kern erlaubt es; der Raum vor dem Start sperrt vergebene Farben, solange noch welche frei sind | neu, Mehrspieler |
| 2 | Sollen vier Raummodelle neu exportiert werden, damit die Öfen gemauert aussehen? | Der Ofen beim Alchimisten ist heute glatt | Ja | D113 |
| 3 | Darf der Rhein im strengen Winter für einige Stunden ganz zufrieren? Deine Regel vom 30.10. sagt: nie eine geschlossene Decke | Das Spiel meldet „Der Rhein ist zugefroren!“, im Bild treiben Schollen | Ja, nur für diese Stunden; vorher die matschigen Wege bauen | D175 |
| 4 | Wie derb und wie viel sollen die Passanten reden? | Zwei Marktfrauen zanken über den Brotpreis | Die sechs Empfehlungen in `docs/ton/gespraeche-stil.md`, Abschnitt 10: 40 Gespräche, nur nah verständlich, kein Kölsch | S20 |
| 5 | Wann hörst du Klänge und Musik einmal im Spiel an? | Regen, Glocken, Klicks und Musik sind nur gemessen, auch die Pausen von 1 bis 15 Minuten | Ein Durchgang im Spiel, dann eine Liste der Störenden | S3, S7, S21, S24, S25, S30, S31, S32 |
| 6 | Was tut ein automatischer Karren mit Ware, die nicht ins Lager passt? | 20 Säcke geladen, Platz für 12 | So lassen: abladen, sobald Platz ist, sonst auf der nächsten Fahrt verkaufen | K109 |
| 7 | Soll das Hinterzimmer auf Briefe nur noch verweisen? | Dieselbe Erpressung steht zweimal da, beide Male mit „Zahlen“ | Ja, geantwortet wird nur im Brief | O43 |
| 8 | Dürfen alte, unbenutzte Dateien weg? | 25 alte Bilddateien mit rund 255 MB, altes Baugerüst | Gerüst und die alten Skripte zu Stadtpalais und Stadthof ja, die Bilddateien erst später | D339, D410, M3, M5 |
| 9 | Soll es einen Messspieler geben, der nachlässig spielt? | Er kauft Zutaten spät und lässt Plätze leer | Ja, sonst weiß niemand, wie es Anfängern geht | K106 |
| 10 | Sollen Rivalen Karren und Einrichtung genauer durchrechnen? | Ein Rivale kauft einen Karren, der wenig bringt | Ja, mit der nächsten Messung | KI10, KI13 |
| 11 | Willst du weniger verschieden lange Startwege der Rivalen? | Ein Rivale startet 1 m vom Markt, ein anderer 112 m | Erst neu messen, weil jetzt um die Plätze gewürfelt wird; vorher muss das Maß repariert werden (K89) | K71 |
| 12 | Sollen einige Werkstattplätze direkt am Kölner Hafen liegen? | Heute dauert die Fahrt dorthin und zurück 130 Minuten, darum lohnt der bessere Preis nicht. Mehr als deine Grenze von 5 % Aufschlag soll es nicht geben | Ja, wenige Plätze; der Aufschlag bleibt bei höchstens 5 % | KI6 |
| 13 | Was tun mit unfreien Arbeitern, die nichts zusätzlich bringen? | Geplant waren 15 bis 25 % mehr Ertrag, gemessen sind 0 % | Das Ziel streichen, der Geselle bleibt die beste Kraft | K10 |
| 14 | Sollen Elben billiger leben? | Ihr Haushalt kostet 150 Gulden, der der Menschen 50; sie liegen 5 % zurück | Vorerst nein | K20 |
| 15 | Ist es in Ordnung, dass der Wirt durch die Jahreszeiten verliert? | Deine Grenze ist höchstens 5 % auf beiden Karten. Gemessen waren 3,8 % in Köln und 6,5 % auf der Testkarte | Köln so lassen. Die Testkarte liegt über deiner Grenze: neu messen, weil seither mehrfach neu ausbalanciert wurde, und nachbessern, falls es über 5 % bleibt | K34 |
| 16 | Soll dein Verwalter im Herbst Wintervorrat kaufen? | Er füllt das Lager mit Gerste, ohne dass du es sagst | Nein, das bleibt deine Entscheidung; die Meldung im Herbst erinnert dich | K37 |
| 17 | Sollen Umlandbetriebe neutrale Namen bekommen? | „Grube Overstolz“ gehört plötzlich einem anderen Haus | Ja, Namen nach Flur oder Berg; die drei verlegten Betriebe bei Köln behalten ihre | K74, L21 |
| 18 | Sollen Rivalen zuerst die Namen der Kölner Geschlechter bekommen? | Öfter „Overstolz“, seltener ein gewürfelter Name | Nein, gemischt lassen | K76 |
| 19 | Darf eine Karte ohne Startbelegung und mit kleinen freien Flächen gültig sein? | 20 freie Felder bleiben Garten; eine Karte ohne festes Starthaus meldet einen Fehler | Flächen so lassen; aus dem Fehler einen Hinweis machen | K42, K70 |
| 20 | Unschärfe und Wolkenschatten in der Kartenwerkstatt abschalten? | Beim Bauen wird der Bildrand unscharf | Ja | D76 |
| 21 | Dateien für DirectX 12 in die Windows-Fassung legen? | Wer in den Einstellungen DirectX 12 wählt, braucht sie; betrifft eine geschützte Datei | Ja | O12 |
| 22 | Liest du die Lexikontexte und den Absatz zum Kölner Dom einmal durch? | Lexikon im Spiel; `docs/WELT.md`, „Im Innern“ | Ja, in einem Durchgang; danach gelten sie als freigegeben | O10, D351 |
| 23 | Halblingsgiebel hinten glatt, altes Nebentor der Schmiede und flachere Felswand so lassen? | Der Stufengiebel ist nur vorn, das Nebentor bleibt schlichtes Holz, eine Felswand ist 30 statt 38 Grad geneigt | Ja, alles so lassen | D300, D397, D179 |
| 24 | Säulenkerzen auch in den anderen Domen? | Katholischer Dom ohne die Kerzen, die du dir für die Ahtnen gewünscht hast | Erst die Bildrate messen | D387 |
| 25 | Dürfen die 158 Punkte der Gruppe „Vorschlag streichen“ gestrichen werden? | „Flügelspitzen der Tauben tauchen kurz ins Dach“. Darunter sind einige kleine Entscheidungen, die mit der Empfehlung erledigt wären: D7, D25, D230, D235, D309, D312, M16 | Ja; nenne nur die Nummern, die bleiben sollen. Fünf Regeln werden erst in die Doku umgetragen (D187, D307, D343, M7, S5) | Gruppe „Vorschlag streichen“ |

## Jetzt machen (45)

Spieler merken es, der Aufwand ist klein bis mittel.

| Nr. | Punkt | Bereich | Größe | Stand |
|---|---|---|---|---|
| D27 | Karren lassen sich nicht anklicken, nur ihr Betrieb | Darstellung | klein |  |
| D62 | Beim Alchimisten zeigt die Maus auf der unteren Regalreihe „Tresen“ statt der Ware | Darstellung | klein |  |
| D164 | Karren sollen nachts vor dem Stadttor warten, nicht am Platzrand | Darstellung | klein |  |
| D167 | In Köln drängen sich Vögel, Wachrunden und Stadtbauten am Heumarkt; besser eine eigene Stadtmitte | Darstellung | mittel |  |
| D189 | Nach 22 Uhr stehen noch Leute am Markt, die schon daheim sein müssten | Darstellung | mittel |  |
| D241 | Stühle 8 bis 12 im Ratssaal bleiben leer, auch wenn Ratsherren nachrücken | Darstellung | klein |  |
| D272 | Die Klappbrücke öffnet lautlos; es fehlen Aufnahmen von Ketten und Holz | Darstellung | mittel |  |
| D293 | Laterne des Wächters hängt bei einem Menschenhaus vor der Tür | Darstellung | klein |  |
| D324 | Knopf „Hinsehen“: Kamera springt zum gewählten Karren | Darstellung | klein |  |
| D358 | Kurz nach dem Ladebild steht das Bild in Köln etwa 2 Sekunden | Darstellung | mittel |  |
| D359 | Hauben und Gugeln fehlen Zwergen, Elben und Halblingsmännern, sie laufen als alte Figuren | Darstellung | mittel |  |
| D366 | Neues Barett für Ratsherren, Bürgersöhne und Oberhäupter; heute ohne Hut | Darstellung | mittel |  |
| D368 | Ratsherren und Kandidaten sollen auf der Straße hinken und Klappe oder Verband tragen | Darstellung | mittel |  |
| D369 | Der fertige Hinkgang ist im normalen Spiel noch nirgends zu sehen | Darstellung | mittel |  |
| D378 | Figuren im Raum werden erst grau, wenn der Raum neu gebaut wird | Darstellung | klein |  |
| D382 | Symbol der „Verstärkten Eichentür“ zeigt noch die alte Eisentür | Darstellung | klein |  |
| D392 | Goldschmiede der Stufe 3 wirkt innen leer | Darstellung | mittel |  |
| D395 | Kaminköpfe und Mauerkanten der Schmiede bleiben im Winter kahl | Darstellung | klein |  |
| D400 | Beim Setzen der Startplätze steht das Bild mehrmals kurz | Darstellung | mittel | läuft (CL-33) |
| D402 | Auf Strohdächern fehlt nach einem Brand der Ruß | Darstellung | mittel | läuft (CL-34) |
| D403 | Füllhäuser und obere Stockwerke bleiben nach einem Brand sauber | Darstellung | mittel | läuft (CL-34) |
| D405 | Mauerstücke klaffen am Hang oben auseinander, man sieht den Himmel | Darstellung | klein |  |
| D406 | Der große Pferdekarren streift das Stadttor | Darstellung | klein | läuft (CL-35) |
| D413 | Blasebalg bewegt sich nicht mit der Hand des Schmieds | Darstellung | mittel |  |
| D430 | Die alte Wohnstube wird unsichtbar mitgebaut und kostet Zeit und Speicher | Darstellung | klein |  |
| D432 | Alle Häuser entstehen beim Einzug auf einmal, das Bild steht | Darstellung | mittel | läuft (CL-33) |
| D438 | Beim Prediger steckt ein Blick bei vollem Lager im Kistenstapel | Darstellung | klein |  |
| D441 | Die Finger schließen sich nicht um Laterne und Fackel | Darstellung | mittel | läuft (HA) |
| D444 | Licht einer getragenen Laterne hinkt ein Bild hinterher | Darstellung | klein |  |
| D445 | Der Strumpf steht bei einigen Figuren über den Schuhrand | Darstellung | klein | läuft (FU) |
| D446 | Karren parken nur am Alten Markt sichtbar; der Heumarkt ist in Arbeit | Darstellung | mittel | läuft (HM) |
| D452 | Bei Tempo 4 laufen Ankommende bis zu 8 Sekunden auf der Stelle | Darstellung | mittel |  |
| D457 | Parken auf weiteren Märkten braucht eigene Maße je Wagen und Zufahrt (unsicher) | Darstellung | mittel | läuft (HM) |
| D472 | Die zweite Partie in derselben Sitzung belegt rund 1 GB mehr Grafikspeicher | Darstellung | mittel |  |
| O8 | Tafeln von Wohnhaus und Bericht springen beim Seitenwechsel | Oberfläche | klein |  |
| O14 | Fenster nennen nicht, zu welchem Marktplatz ein Karren fährt | Oberfläche | klein |  |
| O15 | Zeichen für Eis und Festmarkt im Zeitstrahl, Wirkung der Jahreszeit in den Tafeln | Oberfläche | mittel |  |
| O37 | Bei der Platzwahl tun einige Knöpfe nichts, ohne Hinweis | Oberfläche | klein |  |
| O57 | Bei Ratsfrauen steht „ihn“; „Ihr/Euch“ ist uneinheitlich geschrieben | Oberfläche | klein |  |
| O65 | Neue Fenster für Personal, Familie und Rat, von dir am 27.12. entschieden (unsicher) | Oberfläche | mittel |  |
| O66 | Das Laden zeigt wieder den letzten Blick statt der ganzen Karte; ändert auch den Spielstand (`Speicherstand.cs`, Bereich Kern) | Oberfläche | mittel |  |
| M35 | Torburgen hängen am Hang bis 0,3 m in der Luft | Modelle | mittel |  |
| M39 | Fuß der Elbin gerade formen | Modelle | mittel | läuft (FU) |
| S2 | Hafen und übrige Werkstätten sind stumm | Sound | mittel |  |
| KI8 | Geldleiher der Rivalen sind schwach; später möglich (aus K59): Startplätze im Umland für Parfumeur, Prediger und Wache, stärkere Diebe und Wachen | Spiel-KI | mittel | läuft (CL-30) |

## Später machen (277)

Sinnvoll, aber groß, ohne Eile oder erst nach anderer Arbeit möglich.

| Nr. | Punkt | Bereich | Größe | Stand |
|---|---|---|---|---|
| D1 | Letzte kleine Baufehler an den großen Häusern der Zwerge und Elben ausbessern, etwa die dunkle Laterne der Elben | Darstellung | klein |  |
| D2 | Wagen streifen in engen Gassenecken manchmal eine Hauskante | Darstellung | mittel |  |
| D4 | Rathaus, Dom und Kirchen werden noch beim Laden von innen gebaut; das kostet Ladezeit | Darstellung | mittel |  |
| D9 | In der Kartenwerkstatt fehlt das besondere Bodenbild unter Höfen und Wegen | Darstellung | mittel |  |
| D10 | Feldränder an Wegen sehen treppig aus, einige Büsche haben noch alte Modelle | Darstellung | mittel |  |
| D14 | Kartenwerkstatt übergeht die Startoptionen für Grafik; Blitz und Fackeln im Pixel-Look sind nicht abgestimmt | Darstellung | klein |  |
| D17 | Gäste der Schänke kommen und gehen nicht sichtbar, sie erscheinen einfach | Darstellung | groß |  |
| D18 | Gäste sollen sich unterhalten und würfeln und das Bier ihres Hauses im Krug haben | Darstellung | mittel |  |
| D29 | Weichere Schatten, je weiter der Gegenstand entfernt ist; kostet Bildrate | Darstellung | mittel |  |
| D31 | Fahnen werden mit der Bildvergrößerung FSR krümelig | Darstellung | mittel |  |
| D35 | Figuren wechseln ruckartig vom Gehen ins Stehen | Darstellung | mittel |  |
| D41 | Hohe Tannen verdecken die Arbeiter im Wald | Darstellung | mittel |  |
| D45 | Fensterlicht leuchtet durch Wände ins Nachbarzimmer; Helligkeit der Räume auf echter Grafikkarte prüfen | Darstellung | mittel |  |
| D51 | In der Sägehalle steht ein Arbeiter hinter der Infotafel | Darstellung | klein |  |
| D56 | Das Werkstück des Steinmetzen ist immer dieselbe Platte statt Grabstein, Mühlstein oder Säule | Darstellung | mittel |  |
| D57 | Startoption, die einen Betrieb zum Testen gleich auf Stufe 2 oder 3 setzt | Darstellung | klein |  |
| D63 | Flaschen und Tiegel des Alchimisten sind einfache Zylinder | Darstellung | mittel |  |
| D68 | Gläubige und Prediger erscheinen ohne Weg auf ihren Plätzen | Darstellung | groß |  |
| D69 | Im Beichtstuhl sitzt kein Beichtvater, die Gemeinde hat immer dieselben Gesichter | Darstellung | mittel |  |
| D72 | Bunte Kirchenfenster leuchten nicht von selbst | Darstellung | mittel |  |
| D77 | Halblinge und Zwerge stehen am Kartentisch der Diebe mit dem Kinn auf Plattenhöhe | Darstellung | mittel |  |
| D78 | Diebe wechseln den Platz im Raum ohne Weg | Darstellung | groß |  |
| D79 | Einbrecher sieht man nachts erst nach dem Versuch, nicht beim Anschleichen | Darstellung | mittel |  |
| D80 | Der Ruf „Haltet den Dieb!“ fehlt, weil es keine passende Aufnahme gibt | Darstellung | klein |  |
| D81 | Kleineres eigenes Fenster nur für die Aufträge der Diebe | Darstellung | mittel |  |
| D82 | Dunkle Figuren werden unter der Maus fast gelb | Darstellung | klein |  |
| D83 | Wachleute wechseln den Platz im Raum ohne Weg | Darstellung | groß |  |
| D84 | Flammen im Kamin der Wache stehen still, wenn niemand am Schleifstein arbeitet | Darstellung | klein |  |
| D85 | Knopf „Razzia“ direkt auf dem Wachplan | Darstellung | mittel |  |
| D86 | Gefangene haben nicht das Gesicht des gefassten Diebs | Darstellung | mittel |  |
| D87 | Schreiber der Geldleihe stehen nicht dort, wo ihr Kunde steht | Darstellung | mittel |  |
| D88 | Zwei Räume heißen „Kontor“; der Raum der Geldleihe bräuchte einen eigenen Namen | Darstellung | klein |  |
| D92 | Auf den Feldern arbeitet niemand, Hecken und Zäune fehlen | Darstellung | groß |  |
| D95 | Das Wasser spiegelt keine Häuser und hat keinen Schaum an Pfeilern und Schiffen | Darstellung | groß |  |
| D96 | An der Fähre fehlt der Fährmann, und die Klappen bewegen sich nicht | Darstellung | mittel |  |
| D97 | Passanten nutzen die Fähre nie und waten ohne eigene Bewegung durch die Furt | Darstellung | mittel |  |
| D99 | Im Hafenbecken steht an den Seiten ein Erdkeil neben der Spundwand | Darstellung | klein |  |
| D100 | Karren weichen an engen Stellen einander nicht aus | Darstellung | mittel |  |
| D104 | Boden am Wasser soll dunkler und feucht aussehen (dein Wunsch vom 24.10.) | Darstellung | mittel |  |
| D106 | Bodentexturen könnten im Grafikspeicher kleiner werden | Darstellung | klein |  |
| D107 | Gras wirft keinen Schatten und wächst unter Bäumen und Steinen weiter | Darstellung | klein |  |
| D115 | Im Schnee bleiben keine Fahrspuren | Darstellung | mittel |  |
| D118 | Birke und Buche haben keine eigene Rinde | Darstellung | klein |  |
| D121 | Fertige Bauvorhaben der Stadt sieht man kaum; nur der Brunnen zeigt etwas | Darstellung | groß |  |
| D126 | Beim Wachwechsel verschwinden die Nachtwächter, statt heimzugehen | Darstellung | klein |  |
| D127 | Eigene Symbole für Requisiten, Marktkulisse und Zierteile an Häusern | Darstellung | mittel |  |
| D128 | Haar- und Augenfarbe stehen doppelt und können sich zwischen Porträt und Erbgut widersprechen | Darstellung | mittel |  |
| D130 | Große Flammen wirken eher als Masse statt als einzelne Zungen | Darstellung | mittel |  |
| D131 | Morgennebel richtet sich nicht nach der Höhe des Geländes | Darstellung | mittel |  |
| D134 | Vor dem Haus sieht man auf der Steinplatte keinen Tropfstreifen | Darstellung | klein |  |
| D137 | Nach dem Laden zeigt eine brennende Werkstatt keine Flammen mehr, nur Ruß | Darstellung | mittel |  |
| D139 | Flammen sind bei Tag und von weitem zu schwach und gleichförmig; Eimer, Regen und Esse im Spiel ansehen | Darstellung | mittel |  |
| D141 | Helfer springen nach dem Löschen an ihren alten Platz | Darstellung | klein |  |
| D146 | Schmale Bäche liegen als blauer Streifen auf der Wiese, ohne Ufer | Darstellung | mittel |  |
| D152 | Die Fähre schiebt sich schnell durch Eisschollen | Darstellung | klein |  |
| D155 | Bei Regen bleiben Wände unter Erkern und Vorsprüngen nicht trocken | Darstellung | mittel |  |
| D156 | Regen kostet rund 1,7 ms Bildzeit; könnte billiger werden | Darstellung | mittel |  |
| D160 | Unter Vordächern regnet es weiter auf den Boden | Darstellung | mittel |  |
| D166 | Die Vorschau der Kartenwerkstatt zeigt keine Stände und Passanten | Darstellung | mittel |  |
| D170 | Zur vollen Stunde stockt Köln kurz, wenn viele Leute losgehen | Darstellung | mittel |  |
| D171 | Auf dem Markt gehen Leute noch teils ineinander, vor allem vor der Messe | Darstellung | mittel |  |
| D174 | Passanten kommen fast immer zu spät, und am Markt springt manchmal eine Figur bei der Ankunft (unsicher) | Darstellung | mittel |  |
| D186 | Hahn kräht auch, wenn kein Hühnerhof im Bild ist; Katzen sind stumm | Darstellung | klein |  |
| D188 | Die Kartenwerkstatt zeigt die Gärten auf Restflächen nicht | Darstellung | mittel |  |
| D190 | Häuser mit weniger Zeichenaufrufen darstellen; bringt Bildrate | Darstellung | groß |  |
| D191 | Tiere werfen teure Schatten in jeder Entfernung | Darstellung | klein |  |
| D193 | Köln könnte noch einige Sekunden schneller laden | Darstellung | mittel |  |
| D195 | Gartenpfad kann durch Beete und Zäune laufen | Darstellung | klein |  |
| D197 | In der Kartenwerkstatt stockt es kurz nach einem Pinselstrich | Darstellung | mittel |  |
| D202 | Alte Figuren für Ork, Oger und weitere: Hände, Haare, Stoffe; geht in D427 und D485 auf (Streichung am 27.12. schon einmal zurückgenommen) | Darstellung | mittel |  |
| D203 | Ork und Oger wirken klobig; wartet auf dein Referenzbild | Darstellung | groß |  |
| D211 | In der Kartenwerkstatt stockt es kurz nach dem Anlegen eines Wegs | Darstellung | mittel |  |
| D212 | Ein neuer Weg über einen Fluss baut das ganze Wasser neu | Darstellung | mittel |  |
| D213 | Weg anlegen in Köln hält das Bild gut eine halbe Sekunde an (unsicher) | Darstellung | mittel |  |
| D224 | Zwerge und Halblinge greifen unter die Karrenstange (unsicher) | Darstellung | mittel |  |
| D227 | Karren halten ohne Bremsen an | Darstellung | mittel |  |
| D233 | Leere neue Häuser zeigen nur Bretter, keine Löcher im Dach; dazu Lage am Hang und Regen vor dem Fenster prüfen | Darstellung | mittel |  |
| D234 | Schuppen und Laube am Haus sind leer | Darstellung | mittel |  |
| D236 | Hausform 3 gleicht innen der Hausform 1 | Darstellung | mittel |  |
| D239 | Redner und Gewählter stehen in der Ratssitzung nicht auf | Darstellung | mittel |  |
| D240 | Handheben in der Ratssitzung ist eine einfache Pose | Darstellung | mittel |  |
| D243 | Die Ratssitzung hat keinen Ton: Glocke, Hammer, Stühle | Darstellung | mittel |  |
| D245 | Treppen im Rathaus klingen wie eine Tür | Darstellung | klein |  |
| D246 | Raumleiste im Rathaus zeigt auch die alten Räume (unsicher) | Darstellung | klein |  |
| D249 | Alle Männer einer Art stehen gleich da | Darstellung | mittel |  |
| D250 | Bei allen Völkern in Köln reichen die Farben für ferne Figuren nicht aus | Darstellung | klein |  |
| D253 | Oger sitzen mit weit ausgestreckten Beinen unter dem Tisch | Darstellung | mittel |  |
| D258 | Torwache fehlt der Waffenrock, dem Bischof die Mitra an der neuen Figur | Darstellung | mittel |  |
| D261 | Einfache Häuser der Formen 2 bis 4 haben kein Hinterzimmer | Darstellung | mittel |  |
| D273 | Ketten der Klappbrücke werden beim Öffnen lang gezogen | Darstellung | mittel |  |
| D275 | Kartenwerkstatt zeigt die Kölner Brücke noch ohne Klappteil | Darstellung | mittel |  |
| D285 | Erstes Betreten des Rathauses dauert eine halbe Sekunde länger | Darstellung | klein |  |
| D287 | Fenster der Wohnhäuser haben keine Eisenstäbe wie das Rathaus | Darstellung | mittel |  |
| D296 | Elbenhaus Form 4 gleicht Form 1 | Darstellung | mittel |  |
| D297 | Vordach der Menschen und Zwerge ist papierdünn | Darstellung | klein |  |
| D298 | Schieferdach verliert im Pixel-Look seine Struktur und wird graubraun | Darstellung | klein |  |
| D310 | Balken in den Wohnstuben der Menschen und Zwerge sind fast schwarz | Darstellung | mittel |  |
| D311 | Häuserzeilen fertigstellen: schmale Häuser, Gerüst, Fahnen, Rauch, Innenräume, Hang | Darstellung | groß |  |
| D316 | Dem katholischen Dom fehlt das Bild in der Kartenwerkstatt | Darstellung | klein |  |
| D318 | Dem Bischof fehlt die Mitra, Gemälde im Gewölbe sind vorgemerkt | Darstellung | mittel |  |
| D319 | Domfenster mit mehreren Farben | Darstellung | mittel |  |
| D325 | Karren springen am Markt ein paar Meter, fremde Karren überlappen am Hof | Darstellung | mittel |  |
| D327 | Einwohnerhäusern fehlt der Schmutzrand am Boden | Darstellung | klein |  |
| D328 | Pflaster vor dem Kölner Dom ist aus der Nähe unscharf | Darstellung | klein |  |
| D331 | Häuser in den Zeilen lassen sich nicht betreten | Darstellung | groß |  |
| D332 | Zwischen Zeilenhäusern bleibt manchmal ein Spalt von 1 m | Darstellung | klein |  |
| D333 | Startoption „--laden“ beginnt bei altem Spielstand still eine neue Partie | Darstellung | klein |  |
| D344 | Deutzer Mauer, Stapelhaus und Rheinkran haben noch die einfachere Oberfläche | Darstellung | mittel |  |
| D346 | Bewegter Bart folgt den Reglern im Charaktereditor nicht | Darstellung | mittel |  |
| D353 | Hals, Achsel und Hosensaum der neuen Körper nah ansehen und nacharbeiten | Darstellung | mittel |  |
| D354 | Achseln der neuen Körper vor den Arbeitsbewegungen prüfen | Darstellung | mittel |  |
| D357 | Passanten geraten am Handkarren in die Deichsel | Darstellung | mittel |  |
| D360 | Gugel der Elben mit Öffnungen für die Ohren | Darstellung | mittel |  |
| D363 | Kleine Formfehler der neuen Stadtkleidung ausbessern, etwa Kerbe, Mulde und dunkler Punkt am Kragen | Darstellung | mittel |  |
| D364 | Bei Halblingsfrauen passen erst drei Frisuren unter die Haube | Darstellung | mittel |  |
| D367 | Feine helle Schlitze im hochgesteckten Haar der Elbinnen, nur ganz nah zu sehen | Darstellung | klein |  |
| D371 | Aus der Ferne und bei anderen Völkern hinkt noch niemand | Darstellung | mittel |  |
| D372 | Augenklappe und Beinverband für alle Völker und Kleider | Darstellung | mittel |  |
| D373 | Zwerginnen und Halblinginnen mit Haube zeigten auf dem alten Körper zwei Köpfe übereinander; nachprüfen und beheben (unsicher) | Darstellung | mittel |  |
| D379 | Verdacht: Trittflächen abgerissener Häuser bleiben unsichtbar stehen (unsicher) | Darstellung | klein |  |
| D384 | Ahtnischer Dom ist nur in Köln eingerichtet, sonst innen leer | Darstellung | mittel |  |
| D385 | Der Geistliche im Dom blinzelt nicht, zwischen den Fingern sind Spalte | Darstellung | klein |  |
| D386 | Zwerge und Halblinge passen nicht ins Gewand des Domgeistlichen | Darstellung | mittel |  |
| D389 | Acht Frisuren stecken im Hemd und sind darum für neue Figuren gesperrt | Darstellung | mittel |  |
| D390 | Auf Baustellen arbeitet niemand; Stadtbaustellen haben das alte Gerüst | Darstellung | mittel |  |
| D393 | Ladentheke der Goldschmiede ist von keinem Blick gut zu sehen; Klick aufs Lagerregal prüfen | Darstellung | klein |  |
| D394 | Vierzehn Gegenstände auf Restflächen bekommen kaum Schnee | Darstellung | mittel |  |
| D407 | Fünfzehn Häuser bekommen auf engem Platz kein Baugerüst (unsicher) | Darstellung | mittel |  |
| D408 | Gerüstpfosten hängen am Hang in der Luft | Darstellung | klein |  |
| D412 | Im Hof der Schmiede liegen bei Tauwetter weniger Schneeflecken als ringsum | Darstellung | klein |  |
| D414 | Der Hammer von Elb und Ork geht durch den Rauchfang | Darstellung | klein |  |
| D416 | Kleine Stufe am Kragen, nur nah im Charaktereditor zu sehen | Darstellung | klein |  |
| D420 | Bilder für Zähne und Augen liegen doppelt im Projekt | Darstellung | klein |  |
| D423 | Nach jedem Godot-Update den Hänger beim ersten Start neu prüfen | Darstellung | klein |  |
| D424 | Körper und Pferde könnten schneller laden, wenn ihre Bilder danebenliegen | Darstellung | mittel |  |
| D425 | Auf langsamen Rechnern stockt der erste Regen oder Schnee | Darstellung | mittel |  |
| D427 | Drinnen und bei der Arbeit stehen noch alte Figuren | Darstellung | groß |  |
| D428 | Dunkle Haarzipfel stehen an der Schläfe unter der Haube hervor | Darstellung | klein |  |
| D429 | Dunkler Schatten auf dem Bauch sitzender Frauen | Darstellung | klein |  |
| D431 | Nach jedem Godot-Update den Hänger beim Beenden neu prüfen | Darstellung | klein |  |
| D435 | Beim ersten Auftauchen neuer Figuren stockt es auf langsamen Rechnern | Darstellung | mittel |  |
| D437 | Zeichen auf den Kisten sind im Pixel-Look aus einigen Blicken nur ein dunkler Fleck | Darstellung | klein |  |
| D439 | Wachen und Passanten tragen noch die alte Handlaterne | Darstellung | mittel |  |
| D442 | Bei der Arbeit steht die Fackel falsch in der Hand | Darstellung | mittel |  |
| D448 | Einige Wartende wechseln vor Wagen oft zwischen Gehen und Stehen | Darstellung | mittel |  |
| D449 | An einem Wegknick stecken bis zu vier Wartende ineinander | Darstellung | klein |  |
| D455 | Nach 10 Sekunden Warten gehen Leute durch einen stehenden Wagen | Darstellung | klein |  |
| D456 | Im Bild verlassen Karren den Markt später als in der Rechnung | Darstellung | mittel |  |
| D458 | Der große Pferdekarren kommt nur mit 0 bis 3 cm an den Ständen vorbei (unsicher) | Darstellung | klein |  |
| D459 | Zwei breite Karren fahren auf der Straße ineinander | Darstellung | mittel |  |
| D460 | Karren mit nur teilweise gemeinsamer Straße sehen einander nicht | Darstellung | mittel |  |
| D461 | Nach einem Kameraschwenk fahren zwei Karren am Markt durcheinander | Darstellung | klein |  |
| D462 | Von zwei haltenden Pferdekarren am Markt ist einer unsichtbar | Darstellung | mittel |  |
| D464 | Bei Höfen dicht am Markt ist die Karrenfahrt nicht oder mit altem Beginn zu sehen | Darstellung | klein |  |
| D465 | Im Umland fahren entgegenkommende Karren durcheinander | Darstellung | mittel |  |
| D469 | Offenes Haar dringt an Brust und Schultern in den Stoff | Darstellung | mittel |  |
| D470 | Bei dunkler Haut passt der Farbton des Körpers nicht genau | Darstellung | mittel |  |
| D474 | Porträtlicht: dunkle Streifen im Zwergenbart am Abend, gezackter Schatten am Hals | Darstellung | mittel |  |
| D476 | Beim Beenden bleiben zwei Texturen im Speicher zurück | Darstellung | klein |  |
| D477 | Drei Menschenkamine zu einem Modell mit Wechselteilen zusammenlegen | Darstellung | mittel |  |
| D478 | Jemand soll am Kessel über dem Feuer rühren | Darstellung | mittel |  |
| D479 | Zwei Frisuren zeigen von oben einen hellen Scheitel | Darstellung | klein |  |
| D480 | Vier Bärte enden ganz nah gezackt vor der Oberlippe | Darstellung | klein |  |
| D481 | Baukasten Schritt 2: Stadtfiguren nehmen denselben Kopf wie der Editor | Darstellung | mittel |  |
| D482 | Gleiche kleine Bilder in den Köpfen zusammenlegen | Darstellung | klein |  |
| D483 | Baukasten Schritt 3: Jeder Bürger behält überall sein Gesicht | Darstellung | mittel |  |
| D484 | Baukasten Schritt 4: Porträts mit Körper für Zwerge, Elben und Halblinge | Darstellung | groß |  |
| D485 | Baukasten Schritt 5: Räume, Berufe, Kinder, Orks und Oger umstellen | Darstellung | groß |  |
| D486 | Baukasten Schritt 6: Alte Figuren löschen, wenn du zustimmst | Darstellung | klein |  |
| D487 | Figurenschau im Entwicklerfenster | Darstellung | mittel |  |
| D488 | Zöpfe zweier Bärte aus einer gemeinsamen Quelle bauen | Darstellung | klein |  |
| K1 | Bauen im Umland; leere Häuser verfallen mit der Zeit und kosten dann mehr | Kern | groß |  |
| K2 | Mehrspieler für mehrere Rechner, dazu Zuschauen; der Rechenkern dafür ist im Bau | Kern | groß | läuft (CL-32) |
| K3 | Pause im Mehrspieler nach deinen Regeln vom 27.12. bauen | Kern | mittel |  |
| K4 | Beim Beenden bleibt in automatischen Tests manchmal etwas Speicher zurück | Kern | mittel |  |
| K7 | Unfälle und Laune gibt es noch nicht in Gruben und Steinbrüchen | Kern | mittel |  |
| K12 | Einige Einrichtungsstücke lohnen sich erst nach 8 bis 10 Jahren | Kern | mittel |  |
| K14 | Rivalen verschiffen keine Ware aus eigenen Lagern | Kern | mittel |  |
| K16 | Prüfen, ob große Städte mehr als eine Kirche je Glauben brauchen | Kern | mittel |  |
| K18 | Parfumeur hat schwache erste Jahre, weil Diebe sein Lager ausräumen (unsicher) | Kern | mittel |  |
| K19 | Stadtkasse ist in Köln stark im Plus, in den Testkarten im Minus | Kern | mittel |  |
| K21 | Diebe der Halblinge und Geldleiher der Zwerge verdienen viel mehr als Menschen | Kern | mittel |  |
| K25 | Pause und Tempo müssen im Mehrspieler für alle gleich wirken | Kern | mittel |  |
| K26 | Angeborene Züge passen nicht immer zum Aussehen, etwa Starke ohne Muskeln | Kern | mittel |  |
| K30 | Ohne Weg zum Markt gilt eine feste, oft zu kurze Fahrzeit; auf den mitgelieferten Karten zuletzt am 1.11. geprüft, seither sind sie geändert | Kern | klein |  |
| K31 | Umlandbetriebe der Rivalen in Köln fahren sehr lange; mit den neuen Karren neu messen | Kern | mittel |  |
| K33 | Seit einer Änderung wollen 9 bis 15 % mehr Gäste in die Schänken, Grund unbekannt | Kern | mittel |  |
| K35 | Einen Bankrott in einer von 80 Messpartien ansehen | Kern | klein |  |
| K36 | Das erste Haus bekommt die beste Schiffsfahrt; prüfen, wenn der Schiffshandel wiederkommt | Kern | mittel |  |
| K38 | Schmied verdient auf der Testkarte 9 % weniger, seit der Schiffshandel ruht (unsicher) | Kern | mittel |  |
| K39 | Knopf „Bauzonen berechnen“ in der Kartenwerkstatt | Kern | mittel |  |
| K45 | Wer nicht mehr Erbe ist, kann freie Talentpunkte nicht ausgeben | Kern | mittel |  |
| K48 | Ehebruch bekommt eine zweite Person mit eigenem Geheimnis | Kern | mittel |  |
| K49 | Schulden als Geheimnis entstehen fast nur bei Ratsherren | Kern | mittel |  |
| K55 | Nutzen der Einrichtung bei Dieb und Wache ist nur geschätzt | Kern | mittel |  |
| K56 | Einarmige Figuren, sobald es Duelle oder Fehden gibt | Kern | mittel |  |
| K57 | Narbe und Brandmal im Porträt zeigen | Kern | mittel |  |
| K60 | Stärke der Rivalen auf „Leicht“ messen | Kern | klein |  |
| K61 | Im Mehrspieler braucht jeder Platz einen eigenen Wurf für Name, Wappen und Beruf | Kern | mittel | läuft (CL-32) |
| K62 | Klappbrücke bleibt zu, wenn der Schiffshandel wiederkommt | Kern | mittel |  |
| K64 | Parfumeur und Steinmetz leiden etwas stärker unter besonderen Lagen | Kern | mittel |  |
| K65 | Besondere Lagen mit Verlauf und eigene für Dieb, Geldleiher und Wache | Kern | mittel |  |
| K75 | Startplätze im Umland in der Kartenwerkstatt ändern statt nur ansehen | Kern | mittel |  |
| K79 | Auch der Meister kann Karren mit eigenem Geldrahmen steuern | Kern | mittel |  |
| K81 | Namen der Kopfformen mit den gelieferten Köpfen abgleichen | Kern | klein |  |
| K82 | Zeilenhäuser zeigen die Völker ihrer Bewohner; schräge Straßenknicke füllen | Kern | mittel |  |
| K83 | Kartenprüfung zählt noch Einwohnerhäuser, die es nicht mehr gibt | Kern | mittel |  |
| K84 | Häuser brennen nie ganz ab, auch nicht nach einem Blitz | Kern | mittel |  |
| K85 | Umwandlungen uralter Spielstände aus Code und Tests entfernen | Kern | mittel |  |
| K86 | Altes 2-m-Raster ganz aus dem Bauen entfernen | Kern | groß |  |
| K89 | Messwert zur Startfairness vergleicht falsche Häuser; vor K71 zu reparieren | Kern | klein |  |
| K97 | Startwürfeln und Setzen mit mehreren Menschen: alle Rechner müssen gleichauf sein | Kern | mittel | läuft (CL-32) |
| K102 | Restliche Mehrspieler-Befunde: wer darf für welches Haus befehlen, Befehle in der Pause | Kern | mittel | läuft (CL-32) |
| K103 | Auf eigenen Karten kann ein Karren durch den Marktbrunnen fahren, wenn ein Hof dicht am Platz liegt | Kern | klein |  |
| K105 | Der Geldleiher des Spielers verdient noch zu viel; nach dem Heumarkt neu messen | Kern | mittel |  |
| K110 | Verwalter kauft mit mehreren Karren manchmal zu viel; erst größere Messung nötig | Kern | mittel |  |
| K111 | Lade- und Schreibweise bei Karrenaufträgen für den Mehrspieler festziehen | Kern | klein |  |
| K112 | Beim Zusammenführen mit dem Heumarkt: zwei Karrennummern zu einer machen | Kern | klein | läuft (HM) |
| O1 | Charaktereditor: vorläufige Hautfarbe, Löcher an den Augen bei Extremwerten; dazu in vier Bildschirmgrößen ansehen | Oberfläche | mittel |  |
| O2 | Ohren der Elbinnen wirken im Editor etwas wärmer als der Kopf | Oberfläche | klein |  |
| O3 | Feinschliff im Editor: Ohr innen, Lippen, sechs neue Regler prüfen | Oberfläche | klein |  |
| O5 | Restliche Tafeln, Symbole und Hauptmenü auf „Zunftlade“ umstellen | Oberfläche | groß |  |
| O7 | In der Kartenwerkstatt den Belag mit der Maus am Weg wählen | Oberfläche | mittel |  |
| O9 | Startoption, um Verfahren und Gefangene zu testen | Oberfläche | klein |  |
| O16 | Hinweis auf Schiffe, die schon unterwegs sind; erst, wenn der Schiffshandel wiederkommt | Oberfläche | klein |  |
| O17 | Meldungen nach Art statt nach Textmuster erkennen | Oberfläche | mittel |  |
| O18 | Siegel zeigt nur die neueste Meldung; doppelte Textmuster | Oberfläche | klein |  |
| O25 | Bei „Betrieb verkaufen“ in der Mahnung den Betrieb selbst auswählen | Oberfläche | mittel |  |
| O28 | 3D-Handschuh schöner formen und nach Stand einfärben | Oberfläche | mittel |  |
| O29 | Angabe zu KI-Inhalten bei Steam, erst zur Veröffentlichung | Oberfläche | klein |  |
| O32 | Anträge, Stadtglaube und Domprediger im neuen Stil | Oberfläche | mittel |  |
| O41 | Lange Briefe verdecken Zeitstrahl und Betriebsleiste | Oberfläche | mittel |  |
| O42 | Gemalte Zeichen und Bildnis im Hinterzimmer | Oberfläche | mittel |  |
| O46 | Tastenkürzel an den kleinen Knöpfen und Wetter als Wort | Oberfläche | klein |  |
| O48 | Die Lade verdeckt unten viel Bild, Kamera könnte nachrücken | Oberfläche | mittel |  |
| O49 | Alte Tafeln haben rund 800 feste Farben im Code | Oberfläche | groß |  |
| O51 | Hauptmenü, Ladebild und Kartenwerkstatt sehen noch alt aus | Oberfläche | groß |  |
| O62 | Tresor und Waffenkammer mit Bildern, Einrichtung dort kaufen | Oberfläche | mittel |  |
| O63 | Fristen beim Setzen im Mehrspieler zählen; Würfeln mit Gamepad prüfen | Oberfläche | mittel |  |
| O64 | Platzwahl rollt bei sehr großer Schrift stark | Oberfläche | klein |  |
| M1 | Möbel für die übrigen Stuben, heute meist Kisten | Modelle | groß |  |
| M2 | Kleine Fehler an Ohren und Stirn einzelner Köpfe | Modelle | klein |  |
| M6 | Farben von Boden, Gras und Fels an die neue Palette angleichen (unsicher) | Modelle | mittel |  |
| M10 | Eigenes Bodenbild für Stadtlehm mit Tritten und Stroh | Modelle | mittel |  |
| M14 | Feinere Oberflächen in den Innenräumen, danach neu exportieren | Modelle | mittel |  |
| M15 | Heimkehrender Pferdekarren fährt am Markt durch einen wartenden Karren | Modelle | mittel |  |
| M29 | Heller Saum am Hals und Haut bei dunkler Wahl (unsicher) | Modelle | mittel |  |
| M33 | Kleine Fehler am Halsansatz in Bewegung | Modelle | mittel |  |
| M34 | Flecken am Hals von Zwergin und Halblingin | Modelle | klein |  |
| M36 | Menschenmann trägt noch eine ältere Kopfhaut, Unterschied kaum sichtbar | Modelle | klein |  |
| M37 | Haarsträhnen unter der Haube beginnen mit gerader Schnittkante | Modelle | mittel |  |
| M38 | Frisuren der Stadt können verwechselt werden, sobald Völker dieselbe Frisur teilen | Modelle | klein |  |
| S8 | Klänge für Karrenräder, Abendgasse, Turmwind und Schweine | Sound | mittel |  |
| S9 | Mauersegler und Dorfnacht für den Sommer | Sound | klein |  |
| S11 | Klären, ob Agenten Aufnahmen von freesound.org holen dürfen; vor S2, S22, S29 und D272 | Sound | klein |  |
| S13 | Säge und Hobel beim Tischler fehlen, Geflügel und Pferde klingen nach Uhr statt Ort | Sound | mittel |  |
| S15 | Gesprochener Ruf des Nachtwächters statt nur Horn | Sound | klein |  |
| S16 | Bessere Gesprächsfetzen; heute nur 14 aus arabischen Aufnahmen | Sound | mittel |  |
| S22 | Rufe an der Löschkette fehlen | Sound | klein |  |
| S26 | Musik für Löschen, Wachkampf und Gefahr braucht Meldungen vom Kern | Sound | mittel |  |
| S27 | Orks und Oger haben kein eigenes Musikstück | Sound | mittel |  |
| S29 | Würfeltisch ist stumm, es fehlen nur Aufnahmen | Sound | klein |  |
| L2 | Reichskarte zum Wechsel zwischen Städten | Leveldesign | groß |  |
| L4 | Vier Wege der Testkarte laufen über Betriebe; nur von Hand zu ändern | Leveldesign | mittel |  |
| L5 | Felsberge überdecken auf der Testkarte Bauernhof und Duftgarten | Leveldesign | klein |  |
| L6 | Wege der Kartenwerkstatt kennen die Türen von Rathaus und Häusern nicht | Leveldesign | mittel |  |
| L11 | Köln verfeinern: Gassen, Waidmarkt, Domplatz, Wohnhäuser | Leveldesign | groß |  |
| L16 | Echte Höhendaten für Köln einlesen | Leveldesign | mittel |  |
| L17 | Zwei Gassen der Testkarte führen seit dem Umbau vom 16.11. ins Leere; Karten gegenlesen | Leveldesign | klein |  |
| L19 | Mischung der Gärten und Pferche in Köln nachstellen | Leveldesign | klein |  |
| L20 | Am Deutzer Nordtor liegen Wege 5 cm neben dem Tor | Leveldesign | klein |  |
| KI1 | Rivalen zahlen keine Prämien und teilen Arbeiter nicht einzeln ein | Spiel-KI | mittel |  |
| KI9 | Rivalen rechnen beim Bauen die Abrisskosten nicht mit | Spiel-KI | klein |  |
| KI11 | Rivalen planen Bauorte mit den Fahrzeiten der gerade laufenden Jahreszeit | Spiel-KI | mittel |  |
| KI12 | Rivalen rechnen bei neuen Werkstätten den Hafenaufschlag nicht mit | Spiel-KI | klein |  |
| KI14 | Schutz gegen Diebe auch mit vorsichtigen und wagemutigen Rivalen messen | Spiel-KI | mittel |  |
| I2 | Anwaltsprüfung der Lizenz, erst zur Veröffentlichung | Infra | klein |  |

## Nur im Spiel prüfen (127)

Gebaut; als Nächstes fehlt der Blick, das Hören oder die Messung im Spiel. Bekannte Reste stehen dabei.

| Nr. | Punkt | Bereich | Größe | Stand |
|---|---|---|---|---|
| D3 | Bei vielen Passanten ansehen, ob Figuren am Bildrand oder beim Zoomen plötzlich auftauchen | Darstellung | klein |  |
| D8 | Neue Pferde bei Tag, Nacht und Regen ansehen: Größe, Mähne, Zugstränge | Darstellung | mittel |  |
| D11 | Kanten an Dächern und Wänden ansehen; danach fehlen sie noch an Bäumen und Karren | Darstellung | mittel |  |
| D21 | Ansehen, ob Fahnen aus großer Entfernung flimmern | Darstellung | klein |  |
| D23 | Schatten bei ganz flacher Sonne und am Bildrand ansehen | Darstellung | klein |  |
| D24 | Ansehen, ob das Leuchten heller Stellen (Bloom 50 %) auf einem hellen Bildschirm angenehm bleibt | Darstellung | klein |  |
| D28 | Zeichenlast der Umlandbetriebe auf einer echten Grafikkarte nachmessen | Darstellung | klein |  |
| D30 | Prüfen, ob „Mittel“ der richtige Standard für die Schatten in Ecken ist | Darstellung | klein |  |
| D32 | Mit FSR ansehen: Flimmern an Zinnen, Schlieren hinter Figuren, unscharfe Schilder | Darstellung | klein |  |
| D34 | Ansehen, ob Vögel im Westen jetzt auf Dächern und Bäumen landen statt auf der Mauer | Darstellung | klein |  |
| D42 | Im Winter Äste, Tannen, Ginster und Gras ansehen | Darstellung | klein |  |
| D46 | Grund für eine gesperrte Lohnstufe oder Prämie steht als Zeile im Fenster | Darstellung | klein | fertig gebaut (CL-29), noch nicht im Spiel |
| D59 | Prüfen, ob in sehr langen Partien der Speicher durch abgerissene Häuser wächst | Darstellung | klein |  |
| D65 | Kosten des Dampfs beim Alchimisten auf schwächeren Rechnern messen | Darstellung | klein |  |
| D67 | Ansehen, ob Zwerge, Elben und Halblinge den Hebel der Parfumpresse richtig greifen | Darstellung | klein |  |
| D73 | Grafikstufen auf Rechnern mit anderen Grafikkarten nachmessen | Darstellung | mittel |  |
| D74 | Wolkenschatten, Unschärfe, wechselnde Auflösung und Dunst in Bewegung ansehen | Darstellung | klein |  |
| D93 | Sehr große Karten auf schwächeren Rechnern messen | Darstellung | klein |  |
| D102 | In der Kartenwerkstatt prüfen, ob das Ziehen an Wegen auf großen Karten stockt | Darstellung | klein |  |
| D113 | Öfen bekommen Mauerstruktur; wirksam erst nach dem Neuexport von vier Raummodellen | Darstellung | klein | fertig gebaut (CL-29), noch nicht im Spiel |
| D125 | Feuerkörbe am Wachturm bei Nacht ansehen | Darstellung | klein |  |
| D135 | Nasse Streifen unter den Traufen aus der Nähe ansehen | Darstellung | klein |  |
| D136 | Rauch an Schornsteinen prüfen, die in Köln nicht vorkommen | Darstellung | mittel |  |
| D138 | Neuen Gebäudebrand im Spiel ansehen | Darstellung | mittel |  |
| D144 | Aufwendige Beleuchtung (SDFGI) auf einer starken Grafikkarte messen | Darstellung | mittel |  |
| D153 | Aufwendige Beleuchtung in Räumen der Stufen 2 und 3 messen | Darstellung | mittel |  |
| D157 | Kosten des Regens nach der Nachbesserung neu messen | Darstellung | klein |  |
| D163 | Bei Tempo 4 ansehen, ob eilige Figuren natürlich gehen | Darstellung | klein |  |
| D177 | Blitzbrand ansehen und anhören | Darstellung | mittel |  |
| D180 | Felspinsel in der Kartenwerkstatt mit Maus und Tastatur prüfen | Darstellung | klein |  |
| D183 | Felsrampe auf einer freien Karte ansehen | Darstellung | klein |  |
| D185 | Bildrate mit vielen Felswänden messen | Darstellung | klein |  |
| D192 | Zeichenlast am Markt auf dem Grafik-PC abschließend messen | Darstellung | klein |  |
| D198 | Pinsel der Kartenwerkstatt auf der Grafikkarte prüfen | Darstellung | klein |  |
| D208 | Kölner Tore, Bayenturm, Stapelhaus und Rheinkran im Spiel ansehen | Darstellung | mittel |  |
| D214 | Plastische Mauern und Dächer bei Tag, Nacht und Regen ansehen | Darstellung | mittel |  |
| D216 | Felspinsel „Hang mitformen“ im Bild prüfen | Darstellung | klein |  |
| D217 | Felsgruppen in der Kartenwerkstatt im Bild prüfen | Darstellung | klein |  |
| D218 | „Fläche füllen“ mit Felsen im Bild prüfen | Darstellung | klein |  |
| D222 | Prüfen, ob es ruckelt, wenn man einen Hang-Stempel zurücknimmt | Darstellung | klein |  |
| D223 | Bildrate mit 3.000 Felsen messen | Darstellung | klein |  |
| D229 | Brandschäden an Dom, Palast und in Köln ansehen | Darstellung | mittel |  |
| D238 | Neue Hausformen auf schrägen Plätzen und mit Familie ansehen | Darstellung | klein |  |
| D248 | Neue Ruhehaltungen der Figuren im Gewimmel ansehen | Darstellung | klein |  |
| D252 | Betreten des Rathauses auf ruhigem Rechner nachmessen | Darstellung | klein |  |
| D255 | Sitzen in Schänke, Kirche und Rat ansehen | Darstellung | klein |  |
| D256 | Arbeitshaltung kleiner Völker am hohen Tisch ansehen | Darstellung | mittel |  |
| D259 | Alle neuen Räume bei Tag und Nacht begehen | Darstellung | mittel |  |
| D262 | Ansehen, wie Rock und Schürze beim Gehen schwingen | Darstellung | klein |  |
| D263 | Kosten des schwingenden Stoffs nachmessen | Darstellung | klein |  |
| D267 | Ansehen, ob Stoff beim Hinsetzen durch die Bank schwingt | Darstellung | klein |  |
| D268 | Neue Steinmuster an Häusern auf Flimmern ansehen | Darstellung | mittel |  |
| D276 | Ansehen, wie Passanten und Karren an der Schranke der Brücke warten | Darstellung | klein |  |
| D277 | Klappbrücke bei Regen und Schnee ansehen | Darstellung | klein |  |
| D278 | Den langen Pferch vor der Kölner Nordmauer ansehen | Darstellung | klein |  |
| D280 | Hellere Dächer der Menschenhäuser ansehen, dazu blaues Glas in der Stube | Darstellung | klein |  |
| D283 | Wandbehang bei blauer Hausfarbe ansehen: Er wirkt hellgrau | Darstellung | klein |  |
| D288 | Zeiten im Rathaus auf einem ruhigen Rechner messen | Darstellung | klein |  |
| D295 | Grafikspeicher der Elbenhäuser messen | Darstellung | klein |  |
| D299 | Blick ganz nach rechts in zwei Wohnstuben ansehen | Darstellung | klein |  |
| D301 | Lage des Wappens in den Halblingsstuben ansehen | Darstellung | klein |  |
| D303 | Halblingsdächer beim Schwenken auf Flimmern ansehen | Darstellung | klein |  |
| D305 | Dunkle Stellen unter der Galerie der Elben ansehen (unsicher) | Darstellung | klein |  |
| D306 | Kartentisch und Geldtruhe ansehen; die zweite Truhe ist noch ein einfacher Kasten | Darstellung | klein |  |
| D308 | Ansehen, ob man in Halblingsstuben beim Umschauen auf eine Wand blickt (unsicher) | Darstellung | klein |  |
| D313 | Dunklen Stein der einfachen Zwergenhäuser im Spiel ansehen | Darstellung | klein |  |
| D314 | Prüfen, ob man die schmale Fuge zwischen Dächern je sieht | Darstellung | klein |  |
| D315 | Bildrate mit und ohne Häuserzeilen messen | Darstellung | klein |  |
| D317 | Messen, wie schnell man den Dom betritt; der evangelische Dom lädt noch nicht vorab | Darstellung | klein |  |
| D320 | Dom in rein evangelischer und rein katholischer Fassung ansehen | Darstellung | klein |  |
| D321 | Brand am neuen Dom ansehen | Darstellung | klein |  |
| D330 | Bildrate mit Bodenflecken auf dem Grafik-PC messen | Darstellung | klein |  |
| D334 | Häuserzeilen am steilen Hang in Köln ansehen | Darstellung | klein |  |
| D336 | Stadtpalais und Stadthof aller vier Völker ansehen | Darstellung | mittel |  |
| D337 | Hinterzimmer und Bibliothek der großen Menschenhäuser auf schwarze Stellen ansehen | Darstellung | klein |  |
| D340 | Füllhäuser bei Tag, Nacht und Brand ansehen; für Zwerge, Elben und Halblinge fehlen Modelle | Darstellung | mittel |  |
| D341 | Eckhäuser an Kreuzungen ansehen; der Vorplatz ist noch eine glatte Farbfläche | Darstellung | klein |  |
| D342 | Farbe der Kölner Stadtmauer neben den Häusern und im Schnee ansehen | Darstellung | klein |  |
| D347 | Kölner Dom innen bei Dämmerung und Nacht ansehen | Darstellung | klein |  |
| D348 | Relieftafeln im Kölner Dom ansehen | Darstellung | klein |  |
| D349 | Bodenmuster im Kölner Dom mit Pixel-Look ansehen | Darstellung | klein |  |
| D370 | Verletzte Oberhäupter auf der Bank der Ratssitzung ansehen | Darstellung | klein |  |
| D375 | Große Klickliste am PC abarbeiten: Laden, Markt, Hafen, Spielmenü, Mahnung | Darstellung | mittel |  |
| D380 | Eichentür bei Dieb, Wirt und Schmied ansehen | Darstellung | klein |  |
| D383 | Ansehen, ob in Häusern auf Kachelgrenzen und in Köln Gras wächst | Darstellung | klein |  |
| D398 | Behobene Anzeigefehler vom 23.12. im Spiel ansehen | Darstellung | mittel |  |
| D399 | Behobene Hänger bei Vögeln, Tieren und Gärten im Spiel messen | Darstellung | mittel |  |
| D418 | Dunkle Stellen am Rücken im Pixel-Look ansehen | Darstellung | klein |  |
| D419 | Aufbau der ganzen Figur im Charaktereditor am PC messen | Darstellung | klein |  |
| D422 | Langes offenes Haar im Porträt am PC ansehen | Darstellung | klein |  |
| D426 | Am PC messen, wie lange der allererste Start beim Einzug stockt | Darstellung | mittel |  |
| D434 | Leute gehen um die Wimpelstangen am Alten Markt herum | Darstellung | klein | fertig gebaut (CL-29), noch nicht im Spiel |
| D436 | Ladezeit des ersten Raums mit Kisten messen | Darstellung | klein |  |
| D440 | Ruckler beim Umschalten der Grafik im Raum prüfen | Darstellung | klein |  |
| D454 | Ausweichen vor Wagen auf anderen Straßen und Märkten als dem Alten Markt prüfen, auch auf langsamen Rechnern | Darstellung | mittel |  |
| D467 | Hofausfahrten in engen Gassen ansehen | Darstellung | klein |  |
| D468 | Karren bei mittlerem Zoom mit Pixel-Look ansehen | Darstellung | klein |  |
| D471 | Rechenzeit des Porträts mit langem Haar am PC messen | Darstellung | klein |  |
| D489 | Nacken und Hauben werden unter dem Deckenlicht nicht mehr weiß (unsicher) | Darstellung | klein | fertig gebaut (DL-1), noch nicht im Spiel |
| K22 | Eine Partie kann mit mehreren Menschen beginnen | Kern | mittel | fertig gebaut (CL-22), noch nicht im Spiel |
| K40 | Von Hand geänderte Bauzonen gehen beim Neuberechnen nicht mehr verloren | Kern | klein | fertig gebaut (CL-29), noch nicht im Spiel |
| K87 | Zählen, ob die Testkarte genug Stellen für neue Werkstätten hat (unsicher) | Kern | klein |  |
| K94 | Nach dem Laden zählen Einwohner gleich wie vor dem Speichern | Kern | klein | fertig gebaut (CL-22), noch nicht im Spiel |
| O21 | Stressbalken im Spiel ansehen | Oberfläche | klein |  |
| O22 | Siegel und Briefe zu Geheimnissen ansehen | Oberfläche | klein |  |
| O23 | Geheimnisse im Charakterfenster ansehen | Oberfläche | klein |  |
| O27 | 3D-Handschuh prüfen: Klickpunkt, Zustände, Tempo | Oberfläche | mittel |  |
| O30 | Bildrate mit 3D-Handschuh am PC messen | Oberfläche | klein |  |
| O31 | Handschuh an Türen und Klinken prüfen | Oberfläche | klein |  |
| O33 | Freies Amt im Ratsbaum ansehen | Oberfläche | klein |  |
| O34 | Mauszeiger im Stammbaum und in Textfeldern ansehen | Oberfläche | klein |  |
| O39 | Tafel „Start“ der Kartenwerkstatt gegenlesen und ansehen | Oberfläche | klein |  |
| O50 | Fenster auf unlesbare helle Schrift durchsehen | Oberfläche | klein |  |
| O54 | Bauvorschau über bestehenden Häusern und Abrisskosten ansehen | Oberfläche | klein |  |
| O60 | Bauhammer am Mauszeiger ansehen | Oberfläche | klein |  |
| M4 | Neuen Dom im Spiel ansehen | Modelle | klein |  |
| M19 | Kinder, Handheben und helles Haar im Spiel ansehen | Modelle | klein |  |
| M21 | Amtskette, Sitzen und Blick im Spiel ansehen | Modelle | klein |  |
| M24 | Größere Häuser der Menschen bei Nacht, Schnee und Brand ansehen | Modelle | mittel |  |
| M27 | Evangelischen Dom bei Nacht, Schnee und Brand ansehen | Modelle | klein |  |
| M28 | Klickfläche und Schild des evangelischen Doms prüfen | Modelle | klein |  |
| M30 | Neue Strohdächer am Grafik-PC prüfen | Modelle | mittel |  |
| M32 | Nachgemalte Köpfe mit Haar und Körper ansehen, dazu die hellen Ohrränder der Halblinge | Modelle | klein |  |
| S14 | Ansehen, ob die Straßen zwischen 7 und 8 Uhr zu leer sind | Sound | klein |  |
| L12 | Bildrate von Köln auf schwacher Grafikkarte neu messen | Leveldesign | klein |  |
| L14 | Ansehen, ob der Dom den Alten Markt verdeckt | Leveldesign | klein |  |
| I1 | Prüfen, ob Haare bei jeder Bildrate gleich steif schwingen | Infra | klein |  |

## Wartet auf den Nutzer (38)

Ohne deine Antwort geht es nicht weiter. Die Fragen stehen oben.

| Nr. | Punkt | Bereich | Größe |
|---|---|---|---|
| D76 | In der Kartenwerkstatt stören Unschärfe und Wolkenschatten beim Bauen | Darstellung | klein |
| D175 | Zugefrorener Rhein und matschige Wege sind im Bild nicht zu sehen (Schlamm ginge ohne Antwort) | Darstellung | mittel |
| D179 | Eine Felswand hat 30 statt 38 Grad Neigung | Darstellung | klein |
| D300 | Treppengiebel der Halblinge nur vorn, hinten glatt | Darstellung | klein |
| D339 | Alte Bauskripte und Bilder von Stadtpalais und Stadthof löschen | Darstellung | klein |
| D351 | Text „Im Innern“ zum Kölner Dom lesen und freigeben | Darstellung | klein |
| D387 | Säulenkerzen auch in den Domen der anderen Glaubensrichtungen | Darstellung | klein |
| D397 | Nebentor der Schmiede bleibt das alte Holztor | Darstellung | klein |
| D410 | Altes Gerüstmodell löschen, es wird nicht mehr benutzt | Darstellung | klein |
| K10 | Unfreie Arbeiter sollten 15 bis 25 % bringen, bringen aber nichts zusätzlich | Kern | mittel |
| K20 | Elben liegen im Mittel 5 % hinter den Menschen | Kern | klein |
| K34 | Der Wirt verliert durch die Jahreszeiten 4 bis 7 % | Kern | klein |
| K37 | Soll dein Verwalter im Herbst Wintervorrat kaufen | Kern | klein |
| K42 | Kleine freie Flächen bleiben Garten statt Bauplatz | Kern | klein |
| K70 | Karte ohne Startbelegung gilt als Fehler statt als Hinweis | Kern | klein |
| K71 | Startplätze der Rivalen liegen sehr verschieden weit vom Markt | Kern | mittel |
| K74 | Umlandbetriebe tragen Namen fremder Häuser, etwa „Grube Overstolz“ | Kern | klein |
| K76 | Namen der Kölner Geschlechter zuerst an Rivalen vergeben | Kern | klein |
| K106 | Messungen kennen keinen nachlässigen Spieler | Kern | mittel |
| K109 | Was tut ein automatischer Karren mit Ware, die nicht ins Lager passt | Kern | klein |
| O10 | Texte im Lexikon einmal lesen | Oberfläche | mittel |
| O12 | Dateien für DirectX 12 fest in die Windows-Fassung legen | Oberfläche | klein |
| O43 | Briefe stehen doppelt: im Hinterzimmer und als Entscheidungsbrief | Oberfläche | klein |
| M3 | 25 alte Bilddateien löschen (rund 255 MB), dazu Reste des Stilumbaus | Modelle | klein |
| M5 | Alte Einzelbilder der Häuser löschen, sie sind nur noch Quelle | Modelle | klein |
| S3 | Lautstärken der Klänge anhören | Sound | klein |
| S7 | Stadtklänge anhören: Gespräche, Glocken, Regen, Donner, Horn | Sound | mittel |
| S20 | Gespräche der Passanten, wartet auf deine sechs Antworten | Sound | groß |
| S21 | Regenklang anhören | Sound | klein |
| S24 | Musik im Spiel anhören: Lautstärke, Übergänge, Zuordnung | Sound | mittel |
| S25 | Pausen zwischen Musikstücken in echten Minuten | Sound | klein |
| S30 | Töne von Siegel, Brief und Mahnung anhören | Sound | klein |
| S31 | Klicks, Fenster- und Tempoklänge anhören | Sound | klein |
| S32 | Wetterklänge in Räumen anhören | Sound | klein |
| L21 | Namen der drei verlegten Betriebe bei Köln | Leveldesign | klein |
| KI6 | Der Aufschlag am Hafen lockt niemanden an, weil der Weg zu weit ist | Spiel-KI | mittel |
| KI10 | Rivalen schätzen den Nutzen weiterer Karren zu hoch | Spiel-KI | klein |
| KI13 | Warenwahl der Rivalen kennt ihre Einrichtung nicht | Spiel-KI | klein |

## Vorschlag streichen (158)

Überholt, reine Notiz oder ohne Nutzen für Spieler. Gestrichen wird erst nach deinem Ja.

| Nr. | Punkt | Bereich | Größe | Grund |
|---|---|---|---|---|
| D6 | Passanten berühren Stände und Bänke am Markt noch leicht | Darstellung | klein | Rest von wenigen Zentimetern bis 0,8 m; die eigentliche Arbeit ist erledigt |
| D7 | Haare an den Fesseln der Pferde nur gemalt | Darstellung | klein | aus Spielabstand kaum zu sehen; der Eintrag selbst empfiehlt, es so zu lassen |
| D12 | Pixel-Look schneller rechnen | Darstellung | mittel | der Pixel-Look ist nur noch eine Option und standardmäßig aus |
| D13 | Freie Kamera hinkt im Pixel-Look ein Bild nach | Darstellung | klein | nur in einer Option, die standardmäßig aus ist |
| D25 | Fensterglas in Räumen auch bei Tag leuchten lassen | Darstellung | klein | das Glas würde nur heller und weißer, ohne Gewinn |
| D26 | Kerzenschein auch in Menüs und Tafeln | Darstellung | klein | nur eine Notiz für den Fall, dass dort je eine Lichtquelle leuchtet |
| D33 | Schattenwerte neu prüfen, falls die Kamera sich ändert | Darstellung | klein | reine Merkhilfe, zurzeit nichts zu tun |
| D47 | Pfeile für Blicke nach oben und unten | Darstellung | klein | kein Raum benutzt sie |
| D49 | Sägespäne wachsen auch bei einem Umbau weiter | Darstellung | klein | kaum zu bemerken; der Eintrag sagt selbst „falls es auffällt“ |
| D53 | Flügelspitzen der Tauben tauchen kurz ins Dach | Darstellung | klein | 10 cm an einem Vogel, aus Spielabstand nicht zu sehen |
| D54 | Takt der Figuren im Raum sauberer in den Modellen ablegen | Darstellung | mittel | nur Ordnung im Code, funktioniert heute |
| D55 | Bewegungsschleife ist ein Bild zu kurz | Darstellung | klein | 0,04 Sekunden, nicht zu bemerken |
| D58 | Einfache Grundkörper haben keine Oberflächenstruktur | Darstellung | klein | verschwindet von selbst, sobald dort richtige Modelle stehen |
| D60 | Verwaschenes Muster auf Dächern mit genau 45 Grad | Darstellung | klein | solche Dächer gibt es im Spiel nicht |
| D61 | Halme und Maserung sind aus der Stadtansicht nur ein Schimmer | Darstellung | klein | Beschreibung des heutigen Zustands, kein Auftrag |
| D64 | Dampf dem richtigen Arbeitsplatz sauberer zuordnen | Darstellung | klein | nur Ordnung im Code, funktioniert heute |
| D66 | Weg, der in ein Gebäude hineinläuft, in der Karte berichtigen | Darstellung | klein | Hinweis für Kartenbauer, kein Fehler einer vorhandenen Karte genannt |
| D70 | Ein Geselle könnte statt der eigenen Figur predigen | Darstellung | mittel | nur „wer will“, kein Wunsch von dir |
| D71 | Technische Ebenen für Räume könnten einmal ausgehen | Darstellung | klein | Merkhilfe, zurzeit reicht der Platz |
| D75 | Namen am oberen und unteren Bildrand werden durch die Unschärfe weich | Darstellung | klein | nur nötig, falls es stört; das hat niemand gemeldet |
| D89 | Ein Kunde vor dem Pult fängt den Klick ab | Darstellung | klein | der Klick geht von einem anderen Blickpunkt; kaum störend |
| D90 | Bäume ragen am Kartenrand aus dem Dunst | Darstellung | klein | im Spiel nie zu sehen, nur in der Kartenwerkstatt |
| D108 | Dichteres Gras auf Stufe Hoch | Darstellung | groß | nur, wenn du mehr Dichte willst; kostet Bildrate |
| D109 | Gras kann in der Werkstatt Hilfslinien überdecken | Darstellung | klein | bekannte Eigenschaft, liest sich laut Eintrag gut |
| D110 | Grasbild kleiner speichern | Darstellung | klein | spart nur wenige Megabyte |
| D111 | Wegeschicht rechnet beim Laden etwas länger | Darstellung | klein | gleiche Sache wie D102 |
| D112 | Spurrillen liegen an krummen Kreuzungen etwas neben der Mitte | Darstellung | klein | Feinheit, die kaum jemand sieht |
| D114 | Pfützen spiegeln keine Häuser | Darstellung | groß | laut Eintrag mit dieser Kamera zu teuer |
| D117 | Alte Vorschaubilder der Umland- und Wassermodelle in der Doku | Darstellung | klein | nur Bilder in der Doku, ohne Wirkung im Spiel |
| D119 | In den Kaibohlen liegen feine Bretterfugen | Darstellung | klein | nur ganz nah zu sehen |
| D120 | Eine Texturdatei ist 19 MB groß | Darstellung | klein | Merkhilfe für später, zurzeit kein Problem |
| D122 | Glut im alten Feuerkorb am Wachturm weglassen | Darstellung | klein | zwei neue Körbe stehen daneben, stört nicht |
| D123 | Messe und Wohnhausfenster hängen fest an der Uhr | Darstellung | klein | bewusst so gebaut |
| D129 | Kleiner Rest einer Testszene für Feuer im Hauptmenü-Code | Darstellung | klein | unsichtbar; kann beim nächsten Aufräumen mitgehen |
| D132 | Nebelmorgen hängt am Wetter um 4 Uhr | Darstellung | klein | Beschreibung der Regel, kein Fehler |
| D133 | Nachts ist Nebel an Land kaum zu sehen | Darstellung | klein | so gewollt |
| D142 | Eigene Markierungen für Feuer an Fenstern und Dächern in den Modellen | Darstellung | mittel | nur Ordnung in den Modellen, das Spiel findet die Stellen selbst |
| D143 | Feuerschein fällt durch Wasser auf den Grund | Darstellung | klein | sehr selten zu sehen |
| D145 | Aufwendige Beleuchtung auch für die Stadt ausbauen | Darstellung | mittel | nur ein Versuch, kein Wunsch von dir |
| D147 | Vom Randeis brechen keine Stücke ab | Darstellung | mittel | am 09.12. entschieden: Eisbruch wird nicht gebaut |
| D148 | Eisschollen stellen sich am Pfeiler nicht schräg | Darstellung | mittel | am 09.12. entschieden: Pressrücken werden nicht gebaut, der Punkt bleibt als bekannte Grenze stehen |
| D149 | Verkeilte Eisschollen schaukeln einzeln | Darstellung | klein | nach der Entscheidung vom 09.12. eine bekannte Grenze, die so bleibt |
| D150 | Eisschollen brechen nur einmal | Darstellung | klein | nach der Entscheidung vom 09.12. eine bekannte Grenze, die so bleibt |
| D151 | Eisschollen springen im alten Grafikmodus | Darstellung | klein | betrifft nur den Notbetrieb ohne Vulkan |
| D154 | Fehler in Godot bei Lampen melden | Darstellung | klein | wir umgehen ihn schon |
| D161 | Tropfen an Wänden sieht man nur aus der Nähe | Darstellung | klein | bei großer Entfernung gewollt schwächer |
| D162 | Moos wächst nach Schätzung, nicht nach echtem Schatten | Darstellung | klein | nicht zu bemerken |
| D168 | Verspätete Passanten biegen manchmal ab, bevor sie ankommen | Darstellung | klein | laut Eintrag selten |
| D169 | Passant springt am Ende sehr kurzer Wege ein Stück | Darstellung | klein | laut Eintrag nur ein Sonderfall |
| D172 | Marktbesuche sind meist kurz, darum bummeln wenige | Darstellung | klein | Beschreibung, kein Fehler |
| D173 | Beim Umschauen dreht sich der ganze Körper | Darstellung | klein | ohne neue Bewegungen nicht zu ändern |
| D176 | Felsen nah kosten auf Hoch 2,5 ms | Darstellung | klein | nur mit der freien Kamera; im normalen Spiel im Ziel |
| D178 | Kleine Felsen wirken leicht „hingestellt“ | Darstellung | klein | die großen Stücke, die das lösen, sind gebaut |
| D184 | Rückseiten der Felsen sind grob | Darstellung | klein | bewusst so gebaut, wirkt aus Spielhöhe ruhig |
| D187 | Anleitung für neue Arten von Restflächen | Darstellung | klein | reine Anleitung; erst in die Doku umtragen, dann streichen |
| D194 | Kleine Gärten zeigen wenig Gras | Darstellung | klein | angesehen und für gut befunden; mehr Grün nur auf Wunsch |
| D196 | Kirchhof mit Rasen prüfen | Darstellung | klein | keine Karte hat einen |
| D209 | Haken für eine Waage am Stapelhaus ist unbenutzt | Darstellung | klein | nur ein vorbereiteter Punkt im Modell |
| D215 | Plastische Oberflächen auch auf Stufe Niedrig | Darstellung | klein | schon entschieden: Niedrig behält die einfache Struktur |
| D220 | Vorschau entfällt bei riesigen Hängen | Darstellung | klein | bewusste Grenze, betrifft nur Kartenbauer |
| D226 | Zugtiere fressen nur in der Nähe sichtbar | Darstellung | klein | aus der Ferne nicht zu erkennen |
| D228 | Hinweis zu kleinen Ergänzungen im Kern | Darstellung | klein | erledigte Notiz ohne Auftrag |
| D230 | Butzenscheiben im einfachen Haus behalten | Darstellung | klein | auf deinen Wunsch gebaut; Empfehlung: behalten |
| D232 | Sonderfall in einem Test für die neuen Häuser | Darstellung | klein | nur Testcode, fällt später von selbst weg |
| D235 | Hausform 4 hat eine Laube statt eines Hofs | Darstellung | mittel | gebaut; Empfehlung: dabei bleiben |
| D237 | Wappen hängt bei Hausform 4 an anderer Stelle | Darstellung | klein | so gewählt, weil es sonst im Schatten hängt |
| D242 | Schrift in der Ratssitzung steht fest im Code | Darstellung | klein | nur Ordnung im Code |
| D247 | Turmteile ragen im Kölner Rathaus über das Dach | Darstellung | klein | von außen unsichtbar |
| D251 | Sitzende Figuren haben aus der Ferne einen hängenden Saum | Darstellung | klein | am 14.11. von dir so hingenommen |
| D254 | Sitzbewegung kleiner speichern | Darstellung | klein | spart nur wenige Megabyte |
| D257 | Schaum und Eis folgen nicht genau der Strömung | Darstellung | mittel | kaum zu bemerken, viel Arbeit |
| D260 | Anbauten der größeren Häuser sind nicht begehbar | Darstellung | mittel | bewusst nur Hülle; gleiche Art wie D234 |
| D264 | Schuhspitzen stoßen bei kleinen Völkern durch den Rocksaum | Darstellung | mittel | betrifft die alten Figuren, die ersetzt werden |
| D265 | Lange Männergewänder schwingen nicht | Darstellung | mittel | betrifft die alten Figuren, die ersetzt werden |
| D266 | Leere Formen in vier Kleiderdateien löschen | Darstellung | klein | betrifft die alten Figuren, die ersetzt werden |
| D269 | Ein Pflasterbild ist nirgends eingesetzt | Darstellung | klein | ungenutztes Material, ohne Wirkung |
| D284 | Gewebe bleibt stehen, wenn der Behang schwingt | Darstellung | klein | im Klicktest kaum zu sehen |
| D286 | Prüfung des Fensterblicks kostet Zeit bei Teststarts | Darstellung | klein | betrifft nur Entwickler |
| D290 | Efeu im Putz der Elbenhäuser wiederholt sich | Darstellung | klein | inzwischen wächst zusätzlich zufälliger Efeu davor |
| D292 | Fahne vor dem Schornstein bei zwei Elbenhäusern | Darstellung | klein | nur auf deinen Wunsch; niemand hat es gemeldet |
| D302 | Fahne vor dem Schornstein bei zwei Halblingshäusern | Darstellung | klein | nur auf deinen Wunsch; niemand hat es gemeldet |
| D307 | Hinweis, auf welchem Rechner welche Häuser gebaut wurden | Darstellung | klein | die Regel steht nur im Archiv; erst mit der Liste der 14 Häuser in die Modell-Doku umtragen, dann streichen |
| D309 | Drei Elbenhäuser haben wenig Efeu | Darstellung | klein | mehr sprengt die Grenze der Dreiecke |
| D312 | Fünf Zeilenhäuser sind mit bis zu 4.305 Dreiecken über der Grenze von 4.000 | Darstellung | klein | Überschreitung klein und nur bei freistehenden Häusern |
| D322 | Streifen im Dom innen beim Pixel-Look | Darstellung | klein | nur in einer Option, die standardmäßig aus ist |
| D329 | Schmutzfleck der Werkstätten reicht in engen Gassen auf den Weg | Darstellung | klein | Feinheit, kaum zu sehen |
| D338 | Im alten Testmodus fehlen Räume | Darstellung | klein | betrifft nur eine Entwickleroption |
| D343 | Warnung für den Neubau alter Texturen | Darstellung | klein | im Spiel ist nichts falsch; erst mit der Liste der Blätter in die Modell-Doku umtragen, dann streichen |
| D352 | Eine Prüffigur für Tests ist nicht zu sehen | Darstellung | klein | betrifft nur eine Entwickleroption |
| D365 | Alte Figuren drinnen haben keine Ohren | Darstellung | klein | löst sich mit D427 (neue Körper in allen Räumen) |
| D388 | Hinweis, welcher Dom auf der Testkarte steht | Darstellung | klein | erledigte Notiz ohne Auftrag |
| D391 | Staubwolken ragen am Gerüst stellenweise über | Darstellung | klein | laut Eintrag nur auf deinen Wunsch ändern |
| D409 | Gerüst rückt neben einem Neubau erst nach dem Laden zurück | Darstellung | klein | 4 von 1.222 Baustellen, nur Optik |
| D415 | Stufe von 5 mm an der fernen Borte | Darstellung | klein | unter einem Bildpunkt groß |
| D417 | Im Sitzen verdeckt das Hemd den Gürtel | Darstellung | klein | in dieser Kleidung sitzt heute niemand |
| D421 | Beim Tragen schwebt ein Fuß hinter dem alten Rock | Darstellung | mittel | entfällt laut Eintrag mit den neuen Körpern |
| D447 | Wartender Wagen erscheint nach 20 Sekunden zwischen Leuten | Darstellung | klein | selten; länger warten wäre auch nicht schöner |
| D450 | Anfahrender Wagen streift langsame Leute um 2 cm | Darstellung | klein | kaum zu sehen |
| D451 | Nach einem Kamerasprung steht kurz jemand im Wagen | Darstellung | klein | Bruchteil einer Sekunde |
| D453 | Wartende schneidet bei Tempo 4 selten eine Wagenecke | Darstellung | klein | 1 von 6 Läufen, 6 Bilder lang |
| D463 | Handkarren macht am Brunnen einen kleinen Haken | Darstellung | klein | zwei Bilder lang, 5 cm |
| D466 | Zwei heimkehrende Karren können sich kurz überdecken | Darstellung | klein | seltener Zufall |
| D473 | Nach einem kalten Start konnte „Wird beendet …“ hängen bleiben | Darstellung | klein | gelöst am 26.12. (#728), Rest steht in D431 |
| D475 | Porträts der Zwerge, Elben und Halblinge haben noch keinen Körper | Darstellung | mittel | derselbe Punkt wie D484 |
| K8 | Ohne Karte bauen Rivalen nicht | Kern | mittel | das Spiel startet immer mit einer Karte |
| K13 | Ein Messwert zur Einrichtung ist anders zu lesen als früher | Kern | klein | nur Messcode, ohne Wirkung im Spiel |
| K15 | Einige Berufe liegen in der einfachen Rechnung außerhalb der Ziele | Kern | klein | im gespielten Ablauf im Ziel; neuere Zahlen stehen in K105 |
| K17 | Start mit Anfängern macht die ersten Jahre schwerer | Kern | klein | schon am 28.10. entschieden: kein Ausgleich, das Ziel wurde gesenkt |
| K27 | Sonderfall der Fahrzeit bei Betrieben direkt am Markt | Kern | klein | kommt laut Eintrag auf Testkarte, Köln und Probestadt nicht vor, die Wirkung wäre klein |
| K28 | Weicher Rand für eingelesene Höhenkarten | Kern | klein | erst nötig, wenn Köln echte Höhendaten bekommt |
| K29 | Rivalen reihen Wegausbauten wegen Rundung etwas ungenau | Kern | klein | nur mit Messung zu ändern, Spieler merken nichts |
| K41 | Messkarte hat vier Bauzonen von Hand | Kern | klein | bewusst so |
| K43 | Tests bauen Meldungen erst im Fehlerfall | Kern | klein | spart nur etwas Testzeit |
| K47 | Stress durch fallende Preise misst gegen einen festen Wert | Kern | mittel | laut Eintrag erst, wenn es Spieler stört |
| K50 | Mord als Geheimnis kommt bei Rivalen fast nie vor | Kern | klein | Beschreibung der Regel, kein Auftrag |
| K51 | Kartenprüfung rechnet nach Strichen alles neu | Kern | mittel | laut Eintrag erst, wenn es stört |
| K52 | Startwege werden nach Geländestrichen nicht neu gerechnet | Kern | klein | Empfehlung im Eintrag: so lassen; kein Fall gefunden |
| K53 | Längste Rechenschritte der Kartenprüfung | Kern | klein | wenige Tausendstelsekunden, nicht zu merken |
| K58 | Messung zählt Entscheidungsbriefe nicht mit | Kern | klein | nur Messcode, ohne Wirkung im Spiel |
| K59 | Geloste Rivalen sind schwächer | Kern | mittel | am 11.11. entschieden: so lassen; Stärke der Rivalen und spätere Möglichkeiten stehen bei KI8 |
| K63 | Wartezeit an der Klappbrücke greift in Köln nie | Kern | klein | Beschreibung; kein Karren fährt dort über den Rhein |
| K67 | Alter Code für Spielstände von vor dem 16.11. | Kern | mittel | solche Stände lädt das Spiel ohnehin nicht mehr (siehe K85) |
| K68 | Hinweis zu Sollwerten in einem Test | Kern | klein | reine Testnotiz |
| K69 | Eine Messreihe ist nicht mit alten Zahlen vergleichbar | Kern | klein | reine Messnotiz |
| K73 | Musterhäuser im Hauptmenü tragen Wappenfarben, sind aber nicht zu sehen | Kern | klein | ohne Wirkung; geht mit dem neuen Hauptmenü mit |
| K77 | Direktstart ohne Menü stellt drei Rivalen auf | Kern | klein | Beschreibung für Entwickler, kein Auftrag |
| K78 | Selbst gefahrener Karren lohnt etwa wie der Verwalter | Kern | klein | Messergebnis; entschieden am 24.11. |
| K88 | Alte Spielstände mit einem Häuserfehler werden nicht geheilt | Kern | klein | die Stände laden weiter, der Fehler bleibt darin; neue Fälle entstehen nicht |
| K90 | Sonderfall für die Testkarte im Code | Kern | klein | ohne Wirkung für Spieler |
| K92 | Testkarte hat durch Füllhäuser weniger Bürger | Kern | klein | Folge deiner Wahl vom 05.12. (jedes vierte Haus); betrifft nur die Testkarte |
| K93 | Kartenprüfung in Köln rechnet zweimal bis 25 ms am Stück | Kern | klein | laut Eintrag nur, falls es stört |
| K100 | Alte Kölner Spielstände mit zwei gleichen Gruben laden nicht | Kern | klein | laut Eintrag nur, falls jemand so einen Stand hat |
| K101 | Entwicklerbefehl öffnet ein Diebeshaus ohne Platz | Kern | klein | nur für Entwickler, bewusst so |
| O4 | Aufklappmenüs fehlen auf automatischen Testbildern | Oberfläche | klein | betrifft nur die Testumgebung |
| O44 | Liste der Entwurfsteile, die das Spiel nicht kennt (Lade-Fenster) | Oberfläche | klein | Bericht über bewusst Weggelassenes, kein Auftrag |
| O45 | Einige Knöpfe öffnen gleich das große Fenster | Oberfläche | klein | bewusst so gebaut |
| O47 | Liste der Entwurfsteile, die das Spiel nicht kennt (Charakterseite, Brief) | Oberfläche | klein | Bericht über bewusst Weggelassenes, kein Auftrag |
| O58 | Ansage „Das Diebesgut ist fort.“ unverändert | Oberfläche | klein | Notiz, kein Fehler |
| O59 | Einwohnerzahl der Stadt im Marktfenster | Oberfläche | klein | dein Ziel ist wenig Text; die Nachfrage steht schon da |
| M7 | Merkhilfe: zu neuen Modellen die Import-Datei mitgeben | Modelle | klein | Arbeitsregel, die sonst nirgends steht; erst in die Doku umtragen, dann streichen |
| M9 | Ein Modell braucht eine Sonderbehandlung bei der Farbe | Modelle | klein | gelöst im Code, ohne sichtbare Wirkung |
| M11 | Alte Vorschaubilder in der Doku neu erzeugen | Modelle | klein | nur Bilder in der Doku |
| M12 | Bleiglas in Dom und Kirche als eigener Stoff (unsicher) | Modelle | mittel | derselbe Wunsch wie D72 |
| M16 | Neue Häuser mit noch plastischerer Oberfläche | Modelle | mittel | Empfehlung im Eintrag: so lassen |
| S5 | Regel, woher Klänge kommen dürfen | Sound | klein | Arbeitsregel, vollständig nur hier; erst in die Doku umtragen, dann streichen |
| S6 | Test für eine kleine Umrechnung der Lautstärke | Sound | klein | ohne Wirkung für Spieler |
| S10 | Klänge in höherer Qualität neu laden | Sound | klein | braucht eine Anmeldung bei freesound; kaum zu hören |
| S12 | Feierabend steht im Klangcode als feste Zahl | Sound | klein | nur Ordnung im Code |
| S17 | Echte Kölner Glockenordnung um 1400 | Sound | klein | keine Quelle gefunden; die Zeiten folgen dem Spiel |
| S19 | Ferner Donner klingt bei dichten Blitzen kurz heller | Sound | klein | sehr selten und kaum zu hören |
| S28 | Musik ist 131 MB groß | Sound | klein | zurzeit kein Problem |
| L3 | Umlandmodelle sind größer als ihre Fläche in der Karte | Leveldesign | mittel | Fläche bleibt nach Entscheidung des Kerns |
| L7 | Raster ragt an schrägen Rändern der Bauzone über | Leveldesign | klein | nur Anzeige, wie im Spiel selbst |
| L8 | Einmalige Fehlermeldung beim ersten Start nach dem Import | Leveldesign | klein | tritt später nicht mehr auf; nur zu beobachten |
| L9 | Vorschau beim Verschieben der Mauer folgt einer Kernregel | Leveldesign | klein | Merkhilfe, zurzeit richtig |
| L10 | Fluss der Probestadt liegt knapp an einer Warngrenze | Leveldesign | klein | nur wichtig, wenn jemand dort das Gelände ändert |
| L18 | Kartenprüfung kennt alte Regeln für Bauplätze | Leveldesign | klein | unsichtbarer Altcode, stört nicht |
| KI4 | Hafenarbeiter tragen Bündel zu drei Stück | Spiel-KI | klein | Notiz für die nächste Änderung, kein Fehler |
