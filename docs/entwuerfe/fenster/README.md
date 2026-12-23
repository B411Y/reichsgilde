# Einbaupläne für die nächsten Fenster: Übersicht

Sechs Pläne für Fenster im neuen Stil „Zunftlade“, nach dem Vorbild des Marktfensters. Es sind nur Pläne: kein Code, keine Daten, keine Bilder.

## Zusammenfassung

- **Empfehlung:** erst das Marktfenster fertig bauen, dann eine kurze gemeinsame Vorarbeit, dann die Fenster in der Reihenfolge unten.
- **Gesamtaufwand:** **30 Stunden** der Agenten **[geschätzt]**: 3,5 für Vorarbeit und Abschluss, der Rest für die sechs Fenster. Dazu kommen die Bilder der Bild-KI und deine Abnahmen.
- **Überall gleich:** 1240 × 640 Einheiten, links wählen, rechts ein Blatt mit den Knöpfen, Hinweise in der Kopfzeile, Fußzeile für die letzte Meldung, Nadel, „?“ und ✕.
- **Jederzeit spielbar:** Jedes neue Fenster entsteht neben dem alten. Ein Startschalter wählt, welches aufgeht.
- **Größte Risiken:** gemeinsame Bausteine des Marktfensters kommen später oder anders; Fenster springen bei laufender Zeit; Funktionen gehen im Umbau unter. Gegen das Letzte helfen die Tabellen in jedem Plan.
- **Nebenbei gefunden:** elf Unstimmigkeiten im heutigen Stand (Abschnitt 7).

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in Abschnitt 9.

**Kürzel:** **BV** `BetriebsVerwaltung.cs` · **FR** `Fensterrahmen.cs` · **FS** `FensterStil.cs` · **HS** `Hauptszene.cs` · **IT** `InnenTafel.cs` · **PA** `PortraetAnzeige.cs` · **ZT** `game/scenes/zunftlade_thema.tres`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen.

---

## 1. Reihenfolge und Aufwand

| Reihe | Fenster | Schritte | Std. | Warum an dieser Stelle |
|---:|---|---:|---:|---|
| 0 | **Vorarbeit** und Abschluss (Abschnitt 3) | 8 | 3,5 | alle sechs brauchen sie |
| 1 | [Lager und Produktion](1-lager-produktion.md) | 8 | 3,25 | fast nur Bausteine des Marktfensters, kleinstes Wagnis |
| 2 | [Karren beladen und Karrenfahrt](2-karren.md) | 8 | 4,25 | schließt mit Markt und Lager den täglichen Handel |
| 3 | [Personal](3-personal.md) | 8 | 2,75 | klein; erstes Fenster mit großem Bildnis |
| 4 | [Wohnhaus](5-wohnhaus.md) | 8 | 3 | bringt den Baum im neuen Kleid, den „Familie“ braucht |
| 5 | [Familie und Charakter](4-familie-charakter.md) | 12 | 6,75 | das größte; nutzt Bildnis und Baum |
| 6 | [Rat und Gericht](6-rat-gericht.md) | 13 | 6,5 | viele Regeln, braucht eine Testhilfe von **kern** |
| | **Zusammen** | | **30** | |

Die Nummern der Dateien folgen deinem Auftrag, die Reihe ist meine Empfehlung. Nur Wohnhaus und Familie sind getauscht.

**Wie geschätzt ist:** Stunden sind Arbeitszeit eines Agenten, keine Messung. Das Schreiben selbst dauert Minuten. Die Zeit steckt in Runden aus Bauen, Klicktest mit Vulkan und Ansehen der Bilder, je Runde etwa fünf bis acht Minuten; ein Schritt von 0,25 sind zwei bis drei Runden. Nicht enthalten sind Bild-KI, Prüfer, Wartezeit auf die CI und deine Abnahmen. Der Marktplan rechnet je Schritt etwas mehr, weil dort die Bausteine erst entstehen.

**Nebeneinander möglich:** Lager mit Personal, danach Karren mit Wohnhaus. „Familie“ und „Rat“ besser nacheinander, beide ändern viele Wege in `Hauptszene.cs`.

---

## 2. Was vorher fertig sein muss

| Bedingung | Warum | Plan |
|---|---|---|
| Marktplan, Schritte 1 bis 8 in `main` | Rahmen, Knöpfe, Warenbild, Tooltip, Mengenfeld, Liste mit Gruppen | alle |
| Marktplan, Schritt 10 (Karrenbild mit Ladebalken) | derselbe Baustein im Karrenfenster | 2 |
| Behebung „kein Neuaufbau beim Tippen und Klicken“ in `main` | sonst kommt der Fehler in neuer Form zurück | 2, 4, 5, 6 |
| Abfrage „Platz für N“ (kern, Marktplan Schritt 1) | Laden begrenzen | 2 |
| Zwei Sperrgründe und eine Testhilfe für Verfahren (kern) | Gericht prüfen | 6 |

Auf `main` 6ca91587 gibt es noch keinen der neuen Bausteine des Marktplans (Suche nach ihren Namen ohne Treffer). Heißen sie am Ende anders, ändern sich nur Namen in diesen Plänen.

---

## 3. Gemeinsame Vorarbeit

Aus dem Marktplan kommen: Fensterrahmen in Stein und Holz, Pergament, Mulde, Steinknöpfe, Holzknöpfe, Plakette, Siegel, Warenbild, Tooltip, Mengenfeld. Es fehlen:

| Nr. | Baustein | Inhalt und Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| V1 | **Grundfenster** | `TischFenster.cs`: feste Größe, enge Fassung, Auffrischen zweimal je Sekunde ohne Neuaufbau, Prüfung „wird gerade geklickt oder getippt“, Schalter `--fensterneu=<Namen>`; Einbau in `InnenTafel` | 0,75 | mittel: Grundlage für alle | leeres Fenster bei 100, 150, 200 % |
| V2 | **Hinweis und Fußzeile** | Pergamentstreifen in der Kopfzeile mit Siegel, kurzem Text und Knopf; Reihenfolge und „+2“; Fußzeile für Meldungen | 0,25 | niedrig | ein und drei Hinweise |
| V3 | **Klappgruppe** | `Klappgruppe.cs`: Zwischenzeile mit Pfeil und Zahl, merkt sich auf und zu während der Partie | 0,25 | niedrig; entfällt, wenn der Markt sie schon gemeinsam baut | auf, zu, leer |
| V4 | **Reiter, Balken, Auswahlfeld** | Typen im Fenster-Theme, gemalt; Auswahlfeld auch mit Pfeiltasten | 0,5 | mittel: Aufklapplisten sind im Klicktest nicht zu sehen | Probetafel |
| V5 | **Bildnisfach** | `Bildnisfach.cs`: groß 260 × 320, mittel 160 × 200, klein 48; Rahmen, gemalter Hintergrund, Siegel und Krone als Aufsatz; innen heute `PortraetAnzeige`, später 3D-Kopf | 0,5 | mittel: Das heutige Bild ist quadratisch | je Größe ein Bild, Mensch und Oger |
| V6 | **Zeichen einbauen** | gemalte kleine Zeichen (Liste unten), Protokoll und Lizenz | 0,5 | **hoch:** hängt an der Bild-KI | Zeichentafel auf Holz und Pergament |
| V7 | **Nadel für die Innentafeln** | `InnenTafel.cs`, `Hauptszene.cs` | 0,25 | mittel: Fenster darf den Raum nicht blockieren | zwei Fenster nebeneinander |
| V8 | **Abschluss:** alte Fenster und Maße entfernen, erst nach deiner Abnahme aller sechs | alte `*Anzeige.cs`, Themes, Doku | 0,5 | mittel: letzte Prüfung gegen die Tabellen | – |
| | **Summe** | | **3,5** | | |

**Zu V5:** `PortraetAnzeige` ist ein Quadrat (PA:20). Im hohen Fach steht es unten, darüber liegt nur Hintergrund. Beim 3D-Kopf füllt der Oberkörper das Fach.

**Zu V7:** Die Tafeln im Innenraum haben heute keine Nadel (IT:62) und gehen bei jedem anderen Fenster und jedem Raumwechsel zu (HS:798, HS:505). Mit Nadel nutzen sie denselben Weg wie die übrigen (FR:154-163).

**Zeichen für V6** (gemalt, plastisch, mit Tooltip): Stern der Hauptware, Uhr, Kopf (Arbeiter), Laune in drei Stufen, Tempo, Lohn, Pfeil zum Karren, Pfeil zum Lager, Hand (Ziel wählen), Mond (Nacht), Anker, Schild (Geleit), Stern für Talente in fünf Fassungen, Buch (Lehrschrift), Üben, Krone, Erbenrolle, Waage, Haltung A, B, C, Haken, Kreuz, zehn Berufe, zwei Räume. Bis ein Zeichen da ist, steht das kurze Wort. Die Liste des Textentwurfs (13 Zeichen) ist darin fortgeführt.

---

## 4. Regeln für alle sechs Fenster

1. **Ein Aufbau, dann nur Werte.** Heute bauen sich die Innentafeln neu auf, sobald sich etwas ändert, höchstens fünfmal je Sekunde (IT:100-110). Familie, Rat und Gericht frischen dagegen gar nicht auf. Neu gilt für alle: einmal bauen, zweimal je Sekunde Werte setzen, Umsortieren wartet auf das Ende eines Klicks.
2. **Nichts springt.** Feste Größe. Was nicht geht, wird blass statt unsichtbar; wo ein Knopf wegfällt, bleibt sein Platz.
3. **Der Kern entscheidet.** Ob etwas gesperrt ist, sagt immer nur der Kern. Am Knopf steht ein kurzer Grund, im Tooltip der ganze Satz.
4. **Kurze Texte ohne Anrede.** Quelle ist der Textentwurf auf `oberflaeche/texte-kurz-cloud`. Einige seiner Vorschläge enthalten noch „ihr“ und „eure“; im Fenster wird daraus eine Form ohne Anrede. „AP“ bleibt Text, der Entwurf wollte ein Zeichen; hier gilt deine spätere Entscheidung.
5. **Farben nur aus dem Theme.** Neue Fenster nutzen die alte Umrechnung heller Schrift in Tinte nicht (FS:10-13).
6. **Tastatur.** Fokus nur über Tab. Nach einem Mausklick gibt der Knopf ihn ab, sonst drückt die Leertaste (Pause) ihn noch einmal. Pfeiltasten in Listen dürfen die Kamera nicht schieben (Marktplan, Abschnitt 6.3).
7. **Größe.** Bei 1280 × 800 sind 642 Einheiten frei, gebraucht werden 640. Wird Zeitleiste oder Lade höher (ZT:215-216), greift schon dort die enge Fassung.
8. **Rückfragen und neue Knöpfe** stehen nur als Frage in den Plänen, nicht in den Schritten.

---

## 5. Was bewusst fehlt

Diese Tafeln gehören zu denselben Orten, haben aber noch keinen Plan. Sie bleiben, wie sie sind, bis du sie bestellst:

| Tafel | Datei |
|---|---|
| Kurzübersicht eines Betriebs und Bedienfeld des Umlands | `BetriebsUebersicht.cs`, `BetriebsVerwaltung.cs` |
| Gaststube, Kirche, Diebesstube im Bedienfeld | BV:492, BV:635, BV:659 |
| Wachplan, Bankgeschäft, Einrichtung der Werkstatt | `WachplanAnzeige.cs`, `BankAnzeige.cs`, `EinrichtenAnzeige.cs` |
| Betrieb verkaufen | `VerkaufAnzeige.cs` |
| Kurzübersicht am Rathaus, Ratssitzung mit Spruchband | `RathausTafel.cs`, `RatssitzungAnzeige.cs` |
| Hafen, Hinterzimmer, Bericht, Bauen, Wege, Lexikon, Einstellungen, Briefe | je eigene Datei |

---

## 6. Fragen, die mehrere Fenster betreffen

Alle Fragen stehen am Ende jedes Plans. Diese fünf entscheiden am meisten:

| Frage | Plan | Empfehlung |
|---|---|---|
| Soll ein Klick auf ein Fach gleich das große Fenster öffnen, ohne das kleine dazwischen? | 1, Frage 1 | ja |
| Soll der Klick auf das Wohnhaus zuerst nur eine kleine Übersicht zeigen? | 5, Frage 1 | ja, sonst stört das große Fenster den Doppelklick |
| Eigenes Haus in „Familie“, alle anderen in „Person“? | 4, Frage 1 | ja |
| Rat und Gericht in einem Fenster? | 6, Frage 1 | ja |
| Kurze Rückfrage vor Entlassen, Karrenverkauf, Anklage? | 3, Frage 2 · 2, Frage 3 · 6, Frage 3 | ja, überall gleich |

---

## 7. Beim Lesen gefunden (nicht behoben)

| Nr. | Befund | Plan | wer |
|---:|---|---|---|
| 1 | „zurückhalten“ im Lager wirkt in neuen Partien nicht, der Kern lehnt ab | 1, 1.4 | oberflaeche |
| 2 | Abladen füllt das Lager über seine Grenze; gewollt? | 1, 1.4 | kern |
| 3 | „laden“ ist bei zu großer Menge gesperrt statt begrenzt | 2, 1.5 | oberflaeche, kern |
| 4 | Entlassen und Karrenverkauf wirken ohne Rückfrage | 2 und 3 | Nutzer |
| 5 | Text zu den AP nennt Personal als frei, Befördern kostet 1 AP; mehrere Befehle fehlen | 5, 1.7 | oberflaeche |
| 6 | Wirkung der Räume steht fest im Code | 5, 1.7 | oberflaeche |
| 7 | Familie, Charakter, Rat und Gericht zeigen bei offenem Fenster veraltete Werte | 4 und 6 | oberflaeche |
| 8 | Neue Chronikart „Urteil“ erscheint als „Ereignis“ (schon bekannt) | 4, 1.8 | oberflaeche |
| 9 | Gericht zeigt die Gebühr ohne den Lebensweg des Hauses | 6, 1.7 | oberflaeche |
| 10 | Über das Pflastern lässt sich in der Ratskammer nicht abstimmen | 6, 1.7 | oberflaeche |
| 11 | „Spitzel“ und „Anklage“ sind ohne genug Geld anklickbar | 6, 1.7 | kern, oberflaeche |

Die Punkte 1 und 9 sind klein und ließen sich auch vor dem Umbau beheben. Punkt 5 ist auf dem neueren `main` zum größten Teil behoben (Abschnitt 9).

---

## 8. Wie geprüft wurde

- Jede Fundstelle wurde im Code nachgesehen. Ein Skript hat beim Erstellen für jede Angabe geprüft, dass Datei und Zeile vorhanden sind und der genannte Bezeichner dort steht.
- Die Summen der Schritte rechnet dasselbe Skript; Übersicht und Pläne stimmen darum überein.
- Zahlen zu Waren, Plätzen, Ämtern und Räumen sind aus `game/daten/wirtschaft.json` gezählt.
- Nicht geprüft: Aussehen, Leistung, Verhalten im Spiel. Der Marktentwurf lag als Beschreibung vor, nicht als Bild.

---

## 9. Nachtrag: neueres `main` (08bea727)

Während die Pläne entstanden, kam PR #696 nach `main`. Die Pläne bleiben beim Basis-Commit 6ca91587. Ein Skript hat alle 441 Fundstellen auch gegen 08bea727 gehalten: 400 stimmen unverändert, 36 sind nur verschoben, bei 5 heißt die Stelle jetzt anders. Vor dem Einbau die Zeilen einmal neu ziehen.

| Änderung auf `main` | Folge für die Pläne |
|---|---|
| Zahlfeld, Markt und Ladefenster ziehen beim Tippen nach; das Ladefenster baut sich dabei nicht mehr neu auf | Die Vorbedingung „Behebung“ aus Abschnitt 2 ist für Markt, Laden und Hafen erfüllt. Das Mengenfeld nutzt das neue Verhalten des Zahlfelds. Für Klicks und offene Listen gilt weiter Regel 1. |
| Wohnhaus, Bericht und Hafen schließen jetzt auch die Tafeln der Werkstatt | Vorarbeit V7 muss diese Stelle mit ändern, sonst schließen diese Fenster auch ein festgehaltenes. |
| Entlassen kostet den Lohn bis heute | Plan 3: Der Knopf „Entlassen“ zeigt diese Kosten. Frage 2 (Rückfrage) wird dadurch wichtiger. |
| Der Startkarren bringt beim Verkauf nichts | Plan 2: Am Knopf steht dann „Abgeben“ statt eines Erlöses. |
| Mahnung „Kredit aufnehmen“ öffnet das Wohnhaus im Reiter „Geld“ | Plan 5: ein Öffner mehr, gleicher Reiter. |
| AP-Text nennt jetzt Befördern und Kredit | Befund 5 ist zum größten Teil behoben; der Text steht aber weiter fest im Code, einige Befehle fehlen noch. Schritt 1 in Plan 5 bleibt sinnvoll. |
| Warentooltip nennt Vorarbeiter, Ladentheke und sparsamen Einkauf | Plan 1: Der neue Tooltip übernimmt diese Zeilen. |
