# Reichsgilde – Wirtschaftsmodell

Begonnen am 13.10.2026 (Phase 1, Entwurf 1, **freigegeben**) · Seit 15.10.2026 im Repository (vorher im Claude-Projekt). Jeder neue Beruf und jede Balance-Änderung bekommt hier einen Abschnitt mit Werten und Messung.
Die Werte selbst stehen in `game/daten/wirtschaft.json`. Grundsatzentscheidungen: `docs/ENTSCHEIDUNGEN.md`.
**Hinweis:** Seit PR #232 heißt die Ware „Rapier“ des Schmieds „Dolch“ (gleiche Werte). Ältere Abschnitte und Messungen nennen sie weiter Rapier.
**Nur der Kern-Chat schreibt hier** (seit 16.10.2026; Messungen der Spiel-KI stehen in `docs/bereiche/spiel-ki.md`). Neue Abschnitte bekommen keine Nummer mehr, sondern eine Überschrift `## Thema (PR #…)`. Jeder neue Messabschnitt nennt den `main`-Commit, auf dem er beruht („gemessen auf main `abc1234` + PR #…“). Ältere Abschnitte ohne Commit beziehen sich auf den Stand ihres PRs.
Am Anfang stand ein interaktiver Balancing-Rechner (ein Claude-Artefakt, nicht öffentlich); sein JSON-Export wurde zu `game/daten/wirtschaft.json`.

---

> **Archiv:** Die Ergebnisse von Entwurf 1 (Abschnitt 7), die damaligen nächsten Schritte (Abschnitt 8) und die Balancing-Messungen 1 bis 6 (bis 27.10.2026) stehen in [archiv/WIRTSCHAFTSMODELL-bis-2026-10-26.md](archiv/WIRTSCHAFTSMODELL-bis-2026-10-26.md). Die abgeschlossenen Messberichte „Balancing-Messung 7“, „Balancing 3“, „Endabnahme gegen main und Ausbau“, „Balancing nach dem Handgeld“ und „Völkerboni ±3 %“ stehen wörtlich in [archiv/wirtschaftsmodell-messungen.md](archiv/wirtschaftsmodell-messungen.md). Aktuell sind die Rechenregeln dieser Datei und die Abschnitte seit Datenversion 67 (zuletzt Lagen aller Rohstoffquellen).

## 1. Ziele des Balancings

An diesen Zielen werden alle Zahlen gemessen. Ändert sich eine Zahl, muss das Ziel weiter erfüllt sein, oder wir passen das Ziel bewusst an.

| # | Ziel | Entwurf 1 erfüllt? | Stand nach Balancing 1 (PR #177) |
|---|---|---|---|
| Z1 | **Erstes Jahr** (neu gefasst am 28.10.2026, PR #224, Entscheidung des Nutzers: das Ziel fürs erste Jahr senken statt mehr Startgeld): Eine Gießerei mit **2 Lehrlingen** (bis Datenversion 71 die des Starts; seit 72 beginnt sie mit einem, der zweite ist sofort und kostenlos eingestellt) ist bei ausgeglichenem Markt profitabel, mit etwa **900–1.300** Gulden pro Jahr. Mit 2 Gesellen (nach etwa 3 Jahren) wie bisher etwa **1.300–1.700** (angehoben am 22.10.2026, PR #177 – vorher 600–900; passt zu Z2) | ✔ 627 (1 Rivale) bis 878 (kein Rivale), damals Ziel 600–900 | ✔ 1.317 (1 Rivale) bis 1.551 (kein Rivale); PR #224: 2 Lehrlinge 1.094 (kein Rivale) |
| Z2 | Den Titel **Bürger** (10.000 Gulden Vermögen) erreicht man mit einem einzigen Betrieb nach **8–12 Jahren** (bei 15 Min./Jahr also 2–3 Stunden Spielzeit). Wer expandiert, schafft es schneller. | ✔ 10 Jahre | ✔ Schmied Ø 8,2 Jahre mit Einrichtungskauf, Greybox 80 von 120 Partien im Ziel, die übrigen schneller (Messung 2 ohne Einrichtung: 9,8; Messung 1: 18,2) |
| Z3 | Konkurrenz ist spürbar: Mehr Anbieter drücken den Preis allmählich, ohne dass er sofort einbricht. Bei Überangebot lohnt es sich, auf ein anderes Produkt auszuweichen. | ✔ Silberring 878 → 627 → 437 → 163 bei 0/30/60/120 Konkurrenzstück | ✔ Preisformel unverändert; zwei Gießereien je 1.317 statt 1.551 allein |
| Z4 | Ein einzelner Spieler kann den Markt allein nicht beherrschen, weil die Stadt viele andere Anbieter hat | ✔ eine Werkstatt deckt ca. 20 % der Nachfrage | ✔ unverändert (bei vier Häusern Einwohnerfaktor 1) |
| Z5 | **Statut B** (Ork-Fron im Umland) ist für Minenbesitzer deutlich lukrativer (+40–50 %). Das gibt ihnen ein starkes Motiv, im Rat dafür zu werben. | ✔ Mine 1.139 → 1.613 (+42 %) | ✔ Grube 947 → 1.365 (+44 %), Rohstoffe unverändert |
| Z6 | **Statut C** senkt die Lohnkosten bei gleicher Arbeit in einfachen Betrieben (Umland); in den Werkstätten bleibt der Geselle die beste Kraft. Dazu kosten Unfreie Ansehen und bergen Aufstandsgefahr (neu gefasst am 26.10.2026, vorher „+15–25 % in Gulden“) | ✔ Gießerei 627 → 750 (+20 %, altes Ziel) | ✔ Umland: Kosten je Arbeit Leibeigener 101 statt Bergmann 150 (−33 %) und Ork 114 (−11 %); Werkstätten 0 % (Messung 6) |
| Z7 | Zwischenprodukte (Beschlag) lohnen sich weniger als Fertigwaren, sind aber nicht defizitär. So entsteht ein Zulieferer-Markt zwischen den Berufen. | ✔ 393 statt 878 | ✔ Beschlag 682 gegen Silberring 1.966 (Startpreise) |

Einzelheiten zum Stand nach Balancing 1: Abschnitte „Balancing-Messung 2 (PR #177)“ und „Balancing-Messung 3 (PR #177)“ (nach dem Einrichtungskauf der KI nachjustiert, Datenversion 49: alle zehn Berufe simuliert im Band ±15 %, 8 gegen 3 Häuser −9 %, KI ÷ gleiche Strategie 1,47). „Eine Grube unter Statut B bringt mehr als eine Werkstatt“ ist seit PR #177 kein Ziel mehr (Entscheidung des Nutzers vom 22.10.2026); es bleibt Z5.

## 2. Zeitbasis

- **1 Spieljahr = 1 Spieltag = 15 Minuten Echtzeit** (siehe Entscheidungsprotokoll). Gespielt wird von **04:00 bis 23:00 Uhr: 1140 Spielminuten, 19 Stunden** (bis Datenversion 55: 05–22 Uhr, 1020 Minuten; Entscheidung des Nutzers vom 26.10.2026, PR #208). Die Uhr läuft dadurch bei 1× etwa 12 % schneller.
- **Was je Jahr gilt, bleibt je Jahr gleich** (Datenversion 56): Löhne, Fixkosten, Zinsen (je Stunde ein Neunzehntel), Gäste des Wirtshauses (bis 22 Uhr), Markt (Fenster 19 Stunden), Dauern von einem Jahr (Prämie, Unfall-Laune, Hinterhalt, Brand: 1140 Minuten; Beförderung 2280; Bauvorhaben 19 bzw. 28 Stunden) und die Erholung der fernen Märkte (0,072 je Stunde, nach einem Jahr ein Viertel). Länger wird nur die Nacht: Die Dunkle Nacht geht von 20 bis 23 Uhr (Überfälle auf Karren × 2, Torschluss bleibt 20 Uhr); die Gaunerstücke selbst geschehen weiter einmal je Nacht um 20 Uhr.
- **Arbeitszeit: 08:00–20:00 = 720 Arbeitsminuten pro Jahr.** Das deckt Zunftglocke, Hoher Mittag und einen Teil der Vesper ab. Die Nacht gehört den Gaunern.
- Produktionszeiten werden in **Spielminuten für einen Gesellen** angegeben (Tempo 1,0).

## 3. Marktmodell

### Preisformel

```
Angebot   = Nachfrage × NPC-Anteil  +  Angebot der Spieler (Stück/Jahr)
Faktor    = (Nachfrage / Angebot) ^ Elastizität        begrenzt auf [0,5 … 2,0]
Marktpreis = Grundpreis × Faktor
```

- **Grundpreis:** der Preis, wenn das Angebot genau der Nachfrage entspricht.
- **Nachfrage:** wie viele Stück die Stadt pro Jahr kauft (Bürger, andere Gewerbe, Export).
- **NPC-Anteil:** wie viel der Nachfrage Händler und Handwerker abdecken, die keine Spieler sind. Rohstoffe 90 % (Import), verarbeitete Waren 70 %.
- **Elastizität 0,5:** Doppeltes Angebot bedeutet etwa 71 % des Preises, halbes Angebot etwa 141 %.
- **Grenzen 0,5–2,0:** Der Preis fällt nie unter die Hälfte und steigt nie über das Doppelte des Grundpreises.

**Warum die NPC-Grundversorgung?** Ohne sie stieg der Preis im ersten Probelauf bei knappem Angebot auf das Doppelte, und die Mine war viermal so lukrativ wie die Gießerei. Die Stadt muss sich wie eine echte Stadt verhalten: Sie wird auch ohne Spieler versorgt. Spieler konkurrieren um den verbleibenden Anteil.

**Vereinfachung in Entwurf 1:** Die Rechnung betrachtet ein Jahr im Gleichgewicht. In Phase 2 bekommt jeder Marktstand einen echten Lagerbestand, der über den Tag schwankt: Verkäufe füllen ihn auf, die Nachfrage leert ihn. Dann gilt `Faktor = (Zielbestand / Bestand) ^ Elastizität`, mit demselben Ergebnis im Mittel.

## 4. Waren (Entwurf 1)

| Ware | Typ | Grundpreis | Zeit (Min.) | Zutaten | Nachfrage/Jahr | NPC-Anteil |
|---|---|---|---|---|---|---|
| Eisen | Rohstoff (Mine) | 12 | 12 | – | 600 | 90 % |
| Silber | Rohstoff (Mine) | 30 | 30 | – | 200 | 90 % |
| Beschlag | Zwischenprodukt | 48 | 35 | 2 Eisen | 150 | 70 % |
| Rapier | Fertigprodukt | 110 | 60 | 1 Eisen + 1 Beschlag | 120 | 70 % |
| Silberring | Fertigprodukt | 90 | 50 | 1 Eisen + 1 Silber | 150 | 70 % |

Rezepte nach dem Original, Zahlen eigene Festlegung. Der Balancing-Rechner kauft Zutaten vereinfacht zum Grundpreis.

**Umsetzung im Spiel (Phase 2):** Die Simulation kauft Zutaten zum **aktuellen Marktpreis**. Die Grundversorgung deckt bei Rohstoffen nur 90 % der Nachfrage, deshalb sind Eisen und Silber ohne Spieler-Mine rund 5 % teurer (Zutaten Silberring 44,27 statt 42 Gulden). Wer eine Mine betreibt, senkt die Rohstoffpreise für alle Schmiede. Käufe selbst verändern den Preis nicht, weil die Nachfrage der Stadt den Bedarf der Handwerker schon enthält. Die Simulation erzielt deshalb etwas niedrigere Gewinne als der Rechner (Gießerei allein: 812 statt 878).

**Wertschöpfung pro Arbeitsminute (Geselle, Grundpreise):**
- Silberring: (90 − 42) / 50 = **0,96** fl/Min.
- Rapier: (110 − 60) / 60 = **0,83** fl/Min. Mit selbst geschmiedetem Beschlag: (110 − 36) / 95 = 0,78 fl/Min.
- Beschlag: (48 − 24) / 35 = **0,69** fl/Min.

## 5. Arbeitskräfte und das Fron- und Sklavenstatut

| Arbeitskraft | Kosten/Jahr | Tempo Umland | Tempo Werkstatt | Risiko/Jahr | Schaden | Statut A | Statut B | Statut C |
|---|---|---|---|---|---|---|---|---|
| Lehrling | 120 (Lohn) | – | 0,67 | – | – | Werkstatt | Werkstatt | Werkstatt |
| Geselle | 220 (Lohn) | – | 1,00 | – | – | Werkstatt | Werkstatt | Werkstatt |
| Bergmann | 150 (Lohn) | 1,00 | 0,50 | – | – | Umland | Umland | Umland |
| Ork (Fronarbeiter) | 110 (Futter, Ketten, Wache) | 1,25 | 0,60 | 4 % Ausbruch | 800 | **verboten** | **nur Umland** | überall |
| Leibeigener | 50 (Unterhalt) | 0,85 | 0,85 | 6 % Aufstand | 600 | **verboten** | **verboten** | überall |

- Orks sind stark, aber grob: Im Umland arbeiten sie schneller (1,25), in der Werkstatt langsamer (0,6).
- **Erwarteter Schaden** = Risiko × Schaden. Er fließt als Durchschnittswert in die Jahresrechnung ein. Im Spiel wird daraus später ein zufälliges Ereignis (Ausbruch: Orks fliehen, verletzen Wachen, beschädigen den Betrieb).
- **Nicht in Gulden erfasst, aber spielentscheidend:**
  - Ansehensverlust bei Kirche und Humanisten
  - Generalstreik der freien Bürger
  - Kirchenbann
  - Eingreifen des kaiserlichen Reichsvogts bei Statut C

  Diese Effekte bauen wir mit den Säulen Gesellschaft und Politik.
- Lehrlinge werden **nach 4 Jahren** zu Gesellen befördert (Original-Mechanik). Das ist in Entwurf 1 noch nicht berücksichtigt.

## 6. Betriebe

| Betrieb | Arbeitsplätze | Fixkosten/Jahr | Besonderheit |
|---|---|---|---|
| Gießerei (Stufe 1) | 2 | 80 Unterhalt | Produziert Beschlag, Rapier, Silberring |
| Mine (Umland, Pacht) | 3 | 400 Pacht | Teilt die Arbeitszeit zwischen Eisen (12 Min.) und Silber (30 Min.) auf. Wird versteigert. |

**Jahresrechnung:** Umsatz − Zutaten − Löhne/Unterhalt − Fixkosten − Umsatzsteuer (5 %) − erwarteter Schaden = Gewinn

## 9. Logistik: Lager, Karren, Banditen (Phase 2, umgesetzt)

### Karren und Wege
| Karren | Ladeflächen × Stück | Preis | Startausstattung |
|---|---|---|---|
| Handkarren | 1 × 15 | 150 | Gießerei |
| Pferdekarren (ein Pferd) | 2 × 20 | 400 | Mine und alle Umlandbetriebe |
| Großer Pferdekarren (zwei Pferde) | 3 × 25 | 900 | – |

- Bis Datenversion 97 hießen sie Ochsenkarren und Pferdekarren (gleiche Werte, siehe „Karrenarten ohne Ochsen (Datenversion 99)“).
- Ladeflächen sind frei belegbar (ein Pferdekarren kann 40 Eisen laden).
- Fahrzeit vom Betrieb zum (nächsten) Marktplatz: seit Datenversion 65 **Weglänge ÷ Tempo der Karrenart** (Pferdekarren 0,88, Handkarren 1,1, Großer Pferdekarren 1,43 m/s bei Tempo 1, bis Datenversion 116 0,8 / 1,0 / 1,3; mindestens 10, höchstens 360 Minuten, siehe „Fahrzeit nach Weglänge“); ohne Karte, Platz oder Weg **30 Minuten** in der Stadt, **120 Minuten** ins Umland.
- Lager je Betrieb: 40 Stück je Ware.
- **Verwalter-Regel:** Der Karren fährt los, wenn eines davon zutrifft:
  - Er kann mindestens drei Viertel einer Ladung mitnehmen.
  - Ein Lagerplatz ist zu drei Vierteln voll.
  - Die Zutaten reichen für weniger als 5 Stück.
  - Ware wartet seit 4 Stunden.
- Ins Umland fährt der Karren nachts (21–06 Uhr) nur, wenn es ausdrücklich erlaubt ist.
- **Verkaufen** (PR #205): ein eigener Karren am Betrieb bringt `logistik.karrenVerkaufAnteil` (0,5) des Kaufpreises – Handkarren 75, Pferdekarren 200, Großer Pferdekarren 450 Gulden; unterwegs geht es nicht. Siehe „Karren verkaufen (PR #205)“ unten.

### Eskorten und Überfälle
| Eskorte | Kosten je beladener Fahrt | Schutz |
|---|---|---|
| Keine | 0 | 0 % |
| Normal | 10 | 60 % |
| Schwer | 30 | 85 % |

- Eine beladene Umland-Fahrt wird mit **8 %** Wahrscheinlichkeit angegriffen, nachts mit 16 %.
- Erfolgschance des Überfalls = Stärke der Bande × (1 − Schutz), höchstens 100 %. Bei Erfolg ist die Ladung verloren.
- Gerechnet an einer Stelle (`Geleitrechnung`, W-3): Überfall, Hinterhalt und Vorschau der Fahrtkosten nutzen dieselbe Formel.

**Banden (Banditen aller Völker, auch gemischt, plus wilde Bestien):**

| Bande | Zusammensetzung | Stärke | Häufigkeit |
|---|---|---|---|
| Wegelagerer | 4 Menschen | 0,8 | 3 |
| Gemischte Räuberbande | 2 Menschen, 1 Halbling, 1 Ork | 1,0 | 3 |
| Halblingsdiebe | 3 Halblinge | 0,6 | 2 |
| Fahnenflüchtige Zwerge | 3 Zwerge | 1,1 | 1 |
| Elbische Schmuggler | 2 Elben, 1 Mensch | 0,9 | 1 |
| Raubritter-Haufen | 1 Mensch, 1 Zwerg, 1 Elb, 2 Orks | 1,2 | 1 |
| Ork-Rotte (wild) | 5 Orks | 1,2 | 2 |
| Ogerhorde (wild) | 1 Oger, 2 Orks | 1,4 | 1 |

### Ergebnisse (Mine, 3 Bergleute, Durchschnitt über 100 Jahre)
| Karren | Eskorte | Gewinn/Jahr | Raub/Jahr |
|---|---|---|---|
| Ochsenkarren | keine | 1.016 | 138 |
| Ochsenkarren | normal | **1.040** | 70 |
| Ochsenkarren | schwer | 999 | 34 |
| Handkarren | keine | −215 | 51 |

**Spielerische Folge:**
- Welche Eskorte sich lohnt, hängt vom Karren ab. Beim Handkarren lohnt keine, beim Pferdekarren die normale, beim Großen Pferdekarren die schwere (gemessen mit den Namen bis Datenversion 97: Ochsenkarren, Pferdekarren).
- Mit einem Handkarren kommt die Mine mit dem Abtransport nicht nach.

### Neue Referenzwerte mit Logistik (automatische Tests, Mittel über 20 Jahre)
| Szenario | Gewinn/Jahr |
|---|---|
| Gießerei allein (2 Gesellen) | 848 |
| 1 Lehrling | 289 |
| zwei konkurrierende Gießereien | je 611 |
| Mine mit 3 Bergleuten | 947 (ohne Eskorte, inkl. Banditen) |
| Mine mit 3 Orks | 1.365 |

**Warum die Gießerei etwas mehr verdient als der Rechner:** Ware wird in Fuhren verkauft. Unmittelbar vor einer Fuhre zählt das 24-Stunden-Fenster etwas weniger Angebot, deshalb fällt der Preis leicht höher aus (etwa +4 %). Das ist eine kleine, bewusst hingenommene Verzerrung.

**Fairness-Regel:** Kommen mehrere Karren in derselben Minute am Markt an, wird die Reihenfolge jede Minute ausgelost. Ohne diese Regel hatte der zuerst eröffnete Betrieb einen Vorteil von 9 %.

## 10. Stände, Schulden und Bankrott (Phase 4, umgesetzt)

| Stand | Schwelle (Vermögen) | Gebühr | Privilegien (vorerst nur beschrieben) |
|---|---|---|---|
| Gemeiner | – (Start) | – | Betrieb führen, Handel treiben |
| Bürger | 10.000 | 1.000 | Klage vor Gericht, Schöffen wählen, niedere Ämter |
| Patrizier | 20.000 | 2.500 | Wählbar in den Stadtrat, Steinhaus |
| Edler | 50.000 | 6.000 | Eigene Söldner, Fehde |
| Freiherr | 100.000 | 12.000 | – |
| Reichsgraf | 200.000 | 25.000 | Höchster Stand der Stadt |

- Aufstieg im Rathaus, eine Stufe auf einmal. Die Gebühr zählt nicht als laufende Kosten (eigener Posten „Standesgebühren“, wie Investitionen außerhalb des Gewinns).
- **Messung (Startaufstellung, 4 Startwerte):** Ohne KI-Rivalen erreicht der Spieler 10.000 Gulden nach 7–8 Jahren, mit KI-Rivalen nach **9 Jahren** → Ziel Z2 (8–12 Jahre) erfüllt. Der KI-Rivale (Gießerei + Mine) wird nach 3 Jahren Bürger und ist nach 20 Jahren mindestens Patrizier.
- **Schulden:** Jahresabschluss im Minus → Mahnung; nach dem dritten in Folge → Bankrott (Betriebe stehen still, keine Befehle mehr). Einstellbar über `schulden.jahreBisBankrott`.

## 11. Expansion: Werkstatt kaufen, Grube pachten (Phase 4, umgesetzt)

| Liegenschaft | Art | Kosten | Erwarteter Gewinn bei voller Belegung (Start, Statut B) |
|---|---|---|---|
| Gießerei an der Südgasse | Werkstatt, 2 Plätze | 3.500 Kaufpreis + 80 Unterhalt/Jahr | ≈ 1.150 / Jahr |
| Grube am Silberberg | Grube, 3 Plätze | 400 Pacht/Jahr | ≈ 1.880 / Jahr |
| Grube im Tannenwald | Grube, 3 Plätze | 400 Pacht/Jahr | ≈ 1.880 / Jahr |

**Messung über 30 Jahre** (Startaufstellung; die KI-Regeln führen auch den „klugen“ Spieler):
- Haus Eisenbart wird nach 3 Jahren Bürger und pachtet sofort die Grube am Silberberg, Edler nach 17–20 Jahren.
- **Passiver Spieler** (nur die Startgießerei): ≈ 27.600 Gulden, bleibt Gemeiner (kauft das Bürgerrecht nie).
- **Kluger Spieler:** Bürger nach 9 Jahren, erwirbt sofort Grube im Tannenwald und Gießerei an der Südgasse, Patrizier nach 15–16 Jahren, ≈ 47.000 Gulden nach 30 Jahren.
- Der Rivale bleibt vorne (66–81 Tausend), weil er mit zwei Betrieben startet. Das ist der Vorsprung, den der Spieler aufholen soll.

## 12. Stadtrat (Phase 5, umgesetzt)

Amtseinkommen seit Datenversion 112 ein Viertel niedriger (600 / 375 / 225 / 112, Abschnitt „Balancing 4“); die Tabelle zeigt die Werte davor.

| Stufe | Amt | Amtseinkommen / Jahr | Mindeststand | Gewählt von |
|---|---|---|---|---|
| 4 | Bürgermeister | 800 | Patrizier | allen übrigen Ratsmitgliedern |
| 3 | Stadtrichter, Kämmerer | je 500 | Patrizier | Inhabern höherer Ämter |
| 2 | Stadthauptmann, Marktmeister | je 300 | Bürger | Inhabern höherer Ämter |
| 1 | Gefängniswärter, Zöllner | je 150 | Bürger | Inhabern höherer Ämter |

**Wahlformel:** Punkte = Ansehen + Gunst (+ 5 Amtsbonus für den Inhaber).
- Ansehen eines Hauses = Stand × 8 + Vermögen/1.000 × 0,4, höchstens 40.
- Ansehen eines Ratsherrn = 10 + Stufe seines Amtes × 6 (Zöllner 16, Bürgermeister 34).
- Gunst = Geschenk × 0,05 (200 Gulden → 10 Gunst), höchstens 100, verblasst um 30 % im Jahr.
- Ein Nachbarstatut (eine Stufe neben der Haltung) unterstützt ein Ratsherr ab Gunst 25.

Amtseinkommen und Geschenke stehen in der Jahresrechnung als eigene Posten außerhalb des Gewinns, wie Standesgebühren.

**Messung (Startaufstellung, KI-Rivale ausgewogen):**
- Haus Eisenbart wird nach etwa **10 Jahren Bürgermeister**; die Geschenke dafür kosten über die Jahre rund **830 Gulden**. Vorher hielt der Rivale das Amt zu billig, deshalb steigt das Ansehen eines Ratsherrn jetzt mit der Stufe seines Amtes, und das Ansehen eines Hauses ist bei 40 gedeckelt.
- Der Rivale stellt unter Statut B keinen Antrag: Statut C brächte ihm nur etwa 62 Gulden mehr im Jahr, weniger als die Schwelle von 200.
- **Rechenbeispiel niederes Amt:** Ein frischer Bürger mit 10.000 Gulden hat Ansehen 12. Der Gefängniswärter im Amt kommt auf 16 + 5 Amtsbonus = 21. Gewählt wird von den fünf höheren Ämtern; für die Mehrheit braucht man drei. Je 200 Gulden an drei Wähler (Gunst 10 → 22 Punkte) reichen, also **rund 600 Gulden** für ein Amt, das 150 Gulden im Jahr bringt. Das rechnet sich nach etwa vier Jahren und öffnet den Weg nach oben. Im Klicktest bestätigt: Mit Geschenken an nur zwei Wähler unterlag die Bewerbung 2 : 3.

## 13. Dynastie (Phase 5, umgesetzt)

| Volk | Startalter | häufigstes Sterbealter | volljährig | fruchtbar (Frau) | Geburtenrate/Jahr | Haushalt | Unterhalt je Kind | Hochzeit | Werben |
|---|---|---|---|---|---|---|---|---|---|
| Mensch | 24 | 64 | 16 | 16–40 | 30 % | 50 | 40 | 300 | ×1,0 |
| Halbling | 24 | 60 | 18 | 18–42 | 36 % | 40 | 30 | 250 | ×1,0 |
| Zwerg | 35 | 105 | 30 | 28–80 | 13 % | 60 | 50 | 900 | ×0,9 |
| Elb | 55 | 170 | 45 | 40–220 | 4,5 % | 150 | 120 | 600 | ×1,3 |

- **Sterberisiko je Jahr** (Mensch): 0,7 % mit 25, 3 % mit 50, 8 % mit 60, 25 % mit 70, 63 % mit 80.
- **Geburten:** Jedes lebende Kind der Mutter senkt die Rate um 15 %. Bei einer Ehe zwischen Völkern gilt die niedrigere Rate mal 0,5.
- **Kosten:** Haushalt für Oberhaupt und Ehepartner, Unterhalt für alle anderen Familienmitglieder, Brautgeschenke und Hochzeit stehen als eigener Posten „Familie“ außerhalb des Betriebsgewinns. Ein lediger Mensch kostet 50 Gulden im Jahr, ein Paar mit drei Kindern 220.
- **Rechenbeispiel Heirat:** Ein frischer Bürger mit 29.000 Gulden hat Ansehen 19,6. Für eine Gemeiner-Kandidatin (Schwelle 30) reichen 2 × 200 Gulden Geschenke (+20 Zuneigung) und 300 Gulden Hochzeit, die Heirat gelingt also im ersten Jahr. Ein Gemeiner mit 4.000 Gulden (Ansehen 1,6) braucht zwei Jahre, weil die Zuneigung je Jahr auf 20 begrenzt ist.

**Modellrechnung Dynastie-Risiko** (Heirat im 2. Jahr mit einem Partner des eigenen Volkes, 4.000 Durchläufe):

| Volk | erloschen bis 30 J. | bis 60 J. | bis 120 J. | Generationswechsel in 120 J. |
|---|---|---|---|---|
| Mensch | 1,3 % | 7 % | 43 % | 3,3 |
| Halbling | 1,2 % | 5 % | 22 % | 4,1 |
| Zwerg | 0,7 % | 2 % | 24 % | 2,2 |
| Elb | 0,9 % | 1 % | 3 % | 1,5 |

Ohne Witwenrecht wären es nach 30 Jahren 18–27 %. Das Dynastie-Risiko der Elben zeigt sich erst mit Pest, Mord und Duell, die auch Junge treffen. Dann fehlen ihnen die Erben.

**Messung im Spiel** (Haus Eisenbart, 20 Startwerte, 40 Jahre, `dotnet run --project tests/Reichsgilde.Core.Tests -- messen 40 20`):
- verheiratet in allen 20 Partien, im Schnitt im **Jahr 2,8**
- Ledige Zwergenfrauen sind in der Stadt selten. Die KI heiratet deshalb oft eine Menschen- oder Halblingsfrau, eine Ehe zwischen Völkern mit weniger Kindern.
- **2,1 Nachkommen** im Schnitt nach 40 Jahren, 0,3 Erbfälle, kein Haus erloschen
- Bürgermeister weiterhin nach etwa 11 Jahren (die Volksnähe der beiden zwergischen Ratsherren gleicht die Mischehe ungefähr aus)

## 14. Stadtgericht (Phase 5, umgesetzt)

| Wert | Zahl |
|---|---|
| Spitzel | 300 Gulden je Haus und Jahr, 50 % Chance je Spur |
| Gerichtsgebühr | 100 Gulden |
| Beweiskraft | 10 je Beweis, schuldig ab 15 |
| Gunstwirkung | ½ × (Gunst für Ankläger − Gunst für Beklagten), höchstens ±10 |
| sicherer Schuldspruch | ab Beweiskraft 25, also 3 Beweise |
| Buße | 3 × nachgewiesenes Bestechungsgeld, mindestens 200 |
| Pranger | 3 Jahre, −10 Ansehen |
| Entschädigung bei Freispruch | 200 Gulden |
| Verjährung | 5 Jahre |

**Messung** (Haus Eisenbart, 20 Startwerte, 30 Jahre):

| | Spieler passiv | Spieler bespitzelt jedes Jahr und klagt ab 3 Beweisen |
|---|---|---|
| Bürgermeister ab Jahr | 10,7 | 14,6 |
| Vermögen nach 30 Jahren | 91.200 | 76.300 |
| Bestechungsgeld über 30 Jahre | 1.800 | 2.100 |
| Schuldsprüche gegen den Rivalen | – | 81 in 20 Partien (≈ 4 je Partie), davon 73 mit Amtsverlust |

**Verlauf der Balance** (siehe `docs/architektur/kern-gesellschaft.md`, Lehrstück):
1. Ohne Obergrenze für die Gunstwirkung kaufte sich die KI frei: 62 Freisprüche zu 1 Schuldspruch.
2. Mit Obergrenze, aber ohne vorsichtige KI: 97 Schuldsprüche in 10 Partien, und die KI verlor 30.000 Gulden.
3. Endstand: Die KI rechnet unter Beobachtung mit erwarteter Buße (Kosten × 2,5) und besticht nur, wenn drei Jahre Nutzen das übersteigen.

Ein Spieler, der dauerhaft bespitzelt, zahlt 300 Gulden im Jahr. Er bremst den Rivalen spürbar, stoppt ihn aber nicht.

## 15. Gauner (Phase 5, umgesetzt)

| Gaunerstück | Preis | Erfolg | Wirkung | Vergehen |
|---|---|---|---|---|
| Diebstahl | 150 | 70 % (Wächter 35 %) | bis 12 Stück der wertvollsten Lagerware; Hehler zahlt 50 % | Diebstahl |
| Sabotage | 250 | 60 % (Wächter 30 %) | 360 Arbeitsminuten Stillstand, 150 Reparatur | Sabotage |
| Überfall | 300 | 0,8 × (1 − Eskortenschutz) | Ladung der nächsten beladenen Umlandfahrt; Hehler zahlt 50 % | Raub (Kerker) |
| Erpressung | – | Opfer entscheidet | Schweigegeld gegen die Beweise | Erpressung (Kerker) |

- **Zeugen:** 25 % je Gaunerstück, mit Wächter 60 %, misslungen doppelt so oft (höchstens 100 %).
- **Wächter:** 150 Gulden im Jahr je Betrieb (Posten Löhne).
- **Kerker:** 1 Jahr. Persönliche Befehle sind gesperrt, die Betriebe laufen weiter.

**Messung** (Haus Eisenbart, 20 Startwerte, 30 Jahre). „Passiv“ heißt, der Spieler tut nichts. „Wachsam“ heißt, er setzt jedes Jahr einen Spitzel an, klagt ab 3 Beweisen und stellt nach einem Angriff Wächter ein.

| KI-Charakter | Spieler | Gaunerstücke der KI je Partie | Raub und Schäden beim Spieler in 30 J. | Bürgermeister ab Jahr | Vermögen der KI |
|---|---|---|---|---|---|
| vorsichtig | passiv | 0 | 0 | 10,9 | 89.100 |
| vorsichtig | wachsam | 0 | 0 | 14,4 | 73.900 |
| ausgewogen | passiv | 1,4 | 370 | 10,4 | 92.600 |
| ausgewogen | wachsam | 0 | 0 | 14,6 | 76.300 |
| wagemutig | passiv | 27 | 7.400 | 10,7 | 91.600 |
| wagemutig | wachsam | 1 | 290 | 13,8 | 78.000 |

- Gegen den wagemutigen Rivalen verliert ein **ungeschützter** Spieler rund 7.400 Gulden in 30 Jahren, also etwa ein Viertel seines Vermögens.
- Ein **wachsamer** Spieler verliert dagegen fast nichts. Nach dem ersten Angriff macht sein Wächter weitere Diebstähle und Sabotagen für die KI unrentabel.
- Für die KI rechnet sich das Hinterzimmer kaum (Bilanz −344 je Partie). Sie schadet dem Konkurrenten, mehr gewinnt sie nicht.
- Damit macht der Charakter „wagemutig“ das Spiel wirklich schwerer, bleibt aber mit Wächtern beherrschbar.

## 16. Talente und Ausbildung (Phase 5, umgesetzt)

| Talent | Wirkung je Stern (Talent des Oberhaupts) |
|---|---|
| Verhandeln | +1,5 % Erlös beim Verkauf auf dem Markt |
| Handwerkskunst | +3 % Leistung aller Arbeitskräfte |
| Bei Nacht und Nebel | +4 Prozentpunkte Erfolg bei Diebstahl und Sabotage (höchstens 95 %), −8 % Zeugenchance |
| Kampf | +4 Prozentpunkte Stärke angeheuerter Wegelagerer, +3 Prozentpunkte Schutz der eigenen Karren (höchstens 95 %) |
| Rhetorik | +2 Punkte bei Ratswahlen, 1 Punkt Plädoyer vor Gericht (Differenz zwischen den Parteien, innerhalb ±10), +5 % Wirkung der Brautgeschenke |

| Volk | Verhandeln | Handwerk | Nacht und Nebel | Kampf | Rhetorik |
|---|---|---|---|---|---|
| Mensch | 2 | 1½ | 1 | 1½ | 2 |
| Zwerg | 1½ | 3 | ½ | 2½ | 1 |
| Elb | 2 | 2 | 1 | 1 | 3 |
| Halbling | 2 | 1½ | 3 | ½ | 1½ |

- **Neue Erwachsene:** Volksanlage ± 1 Stern. **Kinder:** ½ × Mittel der Eltern + ½ × Volksanlage ± ½. Höchstens 6 Sterne.
- **Ausbildung** ab der halben Kindheit bis zur Volljährigkeit (Mensch 8–16, Zwerg 15–30, Elb 22–45). Ein Hauptfach bringt insgesamt +4 Sterne, ein Nebenfach +2, für jedes Volk gleich viel.

| Weg | Gulden je Jahr | Talente |
|---|---|---|
| Zunftlehre | 60 | Handwerk, etwas Kampf |
| Kontorlehre | 30 | Verhandeln |
| Klosterschule | 40 | Rhetorik |
| Universität (ab Bürger) | 200 | Rhetorik und Verhandeln |
| Fechtmeister | 120 | Kampf, etwas Rhetorik |
| Gasse | 0 | Nacht und Nebel, etwas Kampf |

**Messung** (Haus Eisenbart, Zwerg, 20 Startwerte, 30 Jahre, Spieler passiv), ohne und mit Talenten:

| KI-Charakter | | Bürgermeister ab Jahr | Vermögen der KI | Hinterzimmer-Bilanz der KI | Schaden beim Spieler |
|---|---|---|---|---|---|
| ausgewogen | mit Talenten | 9,3 | 98.500 | +30 | 390 |
| wagemutig | ohne Talente | 10,7 | 91.600 | −340 | 7.400 |
| wagemutig | mit Talenten | 9,3 | 99.100 | +390 | 7.900 |

- Das Handwerkstalent der Zwerge (3 Sterne = +9 % Leistung) bringt der KI etwa **+8 % Vermögen**.
- Rhetorik 1 macht die KI rund ein Jahr früher zum Bürgermeister. Der Spieler (Mensch, Rhetorik 2) hätte bei einer Kandidatur selbst +4 Punkte.
- Mit **Kampf 2½** sind die Wegelagerer der KI 10 Prozentpunkte stärker. Ihre Überfälle **lohnen sich jetzt** (+390 statt −340 je Partie), der Schaden beim Spieler steigt aber nur um 8 %. Das ist so gewollt: Zwerge sind die gefährlicheren Raubritter.
- Zwergenkinder schließen ihre Ausbildung erst mit 30 ab, in 60 Jahren also rund ein Kind je Haus (KI: Universität oder Gasse).


## 17. Aktionspunkte (Phase 5, umgesetzt)

| Handlung | AP |
|---|---|
| Werben, Heiraten, Ratsherrn beschenken, Amt bewerben, Spitzel ansetzen, Bande anheuern | 1 |
| Statut-Antrag, Anklage, Erpresserbrief | 2 |
| Talent üben (+½ Stern, je Talent einmal im Jahr) | 2 unter 3 Sternen, 4 unter 5, 6 darüber |
| Wirtschaft, Stand, Liegenschaften, Wächter, Testament, Ausbildung, Erpressung beantworten | frei |

4 AP je Jahr, Vorrat höchstens 12.

**Messung** (Haus Eisenbart, 20 Startwerte, 30 Jahre). „Ohne AP“ heißt: dieselbe KI-Reihenfolge, nur ohne AP-Abschnitt.

| KI | Spieler | | Bürgermeister ab Jahr | Vermögen der KI | Talente Oberhaupt (Summe) | Schaden beim Spieler | Schuldsprüche |
|---|---|---|---|---|---|---|---|
| ausgewogen | passiv | ohne AP | 9,2 | 98.400 | 8,6 | 510 | – |
| ausgewogen | passiv | mit AP | 9,2 | 121.600 | 21,1 | 510 | – |
| ausgewogen | wachsam | ohne AP | 13,6 | 93.600 | 8,6 | 300 | 53 |
| ausgewogen | wachsam | mit AP | 13,3 | 114.100 | 21,1 | 300 | 40 |
| wagemutig | passiv | ohne AP | 9,2 | 99.000 | 8,6 | 8.200 | – |
| wagemutig | passiv | mit AP | 9,2 | 108.700 | 25,7 | 10.000 | – |
| wagemutig | wachsam | ohne AP | 14,2 | 91.700 | 8,6 | 1.200 | 73 |
| wagemutig | wachsam | mit AP | 15,8 (18/20) | 89.400 | 23,3 | 3.300 | 109 |

- **Die AP selbst bremsen die KI kaum.** Sie braucht im Jahr selten mehr als 2–3 AP: einmal bewerben und ein, zwei Geschenke.
- **Das Üben wirkt stark.** Übrige AP steckt die KI ins Üben, ihr Oberhaupt hat nach 30 Jahren rund 21–26 statt 9 Sterne. Allein Handwerk 6 (+18 % Leistung) und Verhandeln 6 (+9 % Erlös) machen die ausgewogene KI etwa 24 % reicher. Ein Spieler kann genauso üben.
- Der wagemutige Rivale übt Kampf und Nacht und Nebel. Seine Gaunerstücke lohnen sich deshalb auch gegen Wächter, und er landet öfter vor Gericht.
- **Entscheidung (14.10.2026):** Üben wird teurer, je höher das Talent schon ist: 2 AP unter 3 Sternen, 4 AP unter 5, 6 AP darüber.

**Nachmessung mit gestaffelten Kosten** (gleiche Partien):

| KI | Spieler | Bürgermeister ab Jahr | Vermögen der KI | Talente Oberhaupt | Schaden beim Spieler | Schuldsprüche |
|---|---|---|---|---|---|---|
| ausgewogen | passiv | 9,2 | 116.200 | 20,8 | 510 | – |
| ausgewogen | wachsam | 14,5 | 107.600 | 20,1 | 300 | 46 |
| wagemutig | passiv | 9,2 | 104.200 | 20,6 | 10.000 | – |
| wagemutig | wachsam | 16,9 | 90.700 | 20,1 | 3.150 | 99 |

- Die KI übt jetzt das **billigste** Wunschtalent zuerst. Sie verteilt ihre Sterne breiter, statt einzelne Talente auf 6 zu treiben. Die Summe bleibt bei etwa 20 Sternen, Spitzen gibt es kaum noch.
- Ihr Vorsprung im Vermögen sinkt von +24 % auf +18 % gegenüber der Partie ohne AP. Er bleibt spürbar, und ein Spieler kann ihn mit eigenem Üben ausgleichen.

## 18. Gesundheit (Phase 5, umgesetzt)

| Krankheit | Chance/Jahr | Dauer | Wirkung | tödlich | Kräuterschnaps |
|---|---|---|---|---|---|
| Husten | 5 % | 1 | Rhetorik −1 | – | heilt |
| Ruhr | 2 % | 1 | Verhandeln −1, Rhetorik −1 | 4 % | – |
| Lungenentzündung | 2 % | 1 | Handwerk −1, Kampf −1 | 8 % | – |
| Knochenbruch | 2 % | 1 | Nacht −1, Kampf −1½ | – | – |
| Vergesslichkeit | 1 % (ab 50: 3 %) | 2 | Verhandeln −1, Handwerk −1 | – | – |
| Angst im Dunkeln | 1 % | 1 | Nacht −2 | – | heilt |
| Haarausfall | 1 % | 2 | Ansehen −3 | – | – |
| Lachanfälle | 1 % | 1 | Ansehen −3 | – | heilt |
| **Pest** | alle 25–40 J., 35 % Ansteckung | Pestjahr | alle Talente −2, Krankenstand 30 % | 40 % (Medicus ×0,5, Schnaps ×0,8) | lindert |

Medicus 120 Gulden (Pest 300), Kräuterschnaps Grundpreis 25 (Marktware ohne Hersteller).

**Messung** (Haus Eisenbart, ausgewogen, 20 Startwerte, Spieler passiv):

| | 30 Jahre | 60 Jahre |
|---|---|---|
| Pestjahre (Summe über 20 Partien) | 8 | 26 |
| Krankheitstote im Haus Eisenbart (Summe) | 2 (alle Pest) | 4 (alle Pest) |
| erloschene Häuser | 1 / 20 (vorher 0) | 2 / 20 |
| Oberhaupt zu Jahresbeginn krank | 18 % der Jahre | 17 % der Jahre |
| Familienkosten der KI je Jahr (Haushalt, Medicus, Schnaps) | 264 | 299 |
| Vermögen der KI | 114.200 (vorher 116.200) | 244.600 |

- Die KI verliert niemanden an Ruhr oder Lungenentzündung, weil sie rechtzeitig den Medicus holt. Tödlich wird nur die Pest.
- Die Pest kostet die Wirtschaft ein Jahr lang 30 % Leistung, das Vermögen sinkt um etwa 2 %. Spürbar ist vor allem das Dynastie-Risiko: Stirbt ein kinderloses Oberhaupt an der Pest, erlischt das Haus.

## 19. Zweiter Beruf: Tischler (Phase 5, umgesetzt)

| Ware | Zutaten | Zeit (Min.) | Grundpreis | Gewinn je Arbeitsminute* |
|---|---|---|---|---|
| Holz (Holzschlag) | – | 10 | 10 | 0,95 |
| Holzzapfen | 2 Holz | 30 | 40 | 0,60 |
| Schemel | 2 Holz + 1 Holzzapfen | 45 | 95 | 0,67 |
| Truhe | 2 Holz + 1 Beschlag | 75 | 140 | 0,87 |

\* zu Grundpreisen nach Steuer, zum Vergleich mit dem Schmied: Eisen und Silber 0,95, Beschlag 0,62, Rapier 0,74, Silberring 0,87. Holz und Truhe entsprechen damit genau Eisen und Silberring.

Holzschlag und Tischlerei kosten so viel wie Grube und Gießerei (Pacht 400, Unterhalt 80, 3 bzw. 2 Plätze). Einen Beruf erlernen kostet 500 Gulden Lehrgeld und 4 AP.

**Messung** (20 Startwerte, 30 Jahre, KI ausgewogen, Spieler passiv, jetzt mit Haus Eichwald):

| | vorher (nur Eisenbart) | mit Eichwald |
|---|---|---|
| Eisenbart Bürgermeister ab Jahr | 9,2 | 14,3 |
| Eisenbart Vermögen | 114.200 | 88.800 |
| Eichwald Vermögen | – | 63.300 |
| Eichwald am Ende Bürgermeister | – | 7 / 20 |
| Eichwald erloschen | – | 2 / 20 |

- Beide Werkstätten leisten gleich viel: Eisenbart macht im Jahr etwa 30 Silberringe (1.500 Arbeitsminuten), Eichwald etwa 21 Truhen (1.575 Arbeitsminuten).
- Die beiden KI-Häuser machen sich vor allem im Rat Konkurrenz. Eisenbart wird gut fünf Jahre später Bürgermeister und bleibt ärmer, weil er für die Wahlen mehr bezahlen muss.
- Eichwald ist ärmer als Eisenbart: Elben sind schlechtere Handwerker (Handwerk 2 statt 3) und bekommen wenige Kinder (2 von 20 Häusern erloschen).

## 20. Meistergrade und Gebäudestufen (Phase 5, umgesetzt)

**Erfahrung:** Jedes Stück bringt so viele Stunden, wie ein Geselle dafür braucht – Werkstatt und Umland zählen für ihren Beruf. Ein Start mit voll belegter Gießerei bringt ≈ 24 Std. im Jahr, mit Grube ≈ 60.

| Grad | Erfahrung (Std.) | Gebühr | AP | schaltet frei |
|---|---|---|---|---|
| 2 | 60 | 200 | 2 | – |
| 3 | 250 | 600 | 2 | Stufe 2 |
| 4 | 650 | 1.200 | 3 | – |
| 5 | 1.300 | 2.000 | 3 | Stufe 3 |
| 6 | 2.300 | 3.000 | 4 | +1 AP je Runde |

| Stufe | Schmied | Tischler | Plätze | Unterhalt | Ausbau |
|---|---|---|---|---|---|
| 1 | Gießerei | Tischlerei | 2 | 80 | – |
| 2 | Schmiede | Drechslerei | 3 | 120 | 2.500 |
| 3 | Goldschmiede | Sägewerk | 4 | 180 | 5.000 |

| Ware (Stufe) | Zutaten | Zeit | Grundpreis | Gewinn/Min.* |
|---|---|---|---|---|
| Werkzeug (2) | 2 Eisen + 1 Holzzapfen | 50 | 125 | 1,10 |
| Silberkette (2) | 2 Silber + 1 Eisen + 1 Beschlag | 60 | 195 | 1,09 |
| Goldkette (3) | 2 Gold + 1 Silber | 80 | 265 | 1,27 |
| Prunkschwert (3) | 2 Eisen + 1 Gold + 2 Beschlag | 100 | 320 | 1,24 |
| Gehstock (2) | 3 Holz | 40 | 75 | 1,03 |
| Armbrust (2) | 2 Holz + 1 Holzzapfen + 1 Beschlag | 70 | 195 | 1,10 |
| Schrank (3) | 4 Holz + 2 Holzzapfen + 1 Beschlag | 100 | 310 | 1,27 |
| Prunktruhe (3) | 3 Holz + 2 Beschlag + 1 Gold | 100 | 330 | 1,28 |

\* zu Grundpreisen nach Steuer. Gold ist Marktware (Grundpreis 60). Die Nachfrage sinkt mit der Stufe (100 bzw. 50–60 Stück im Jahr) – wer viel davon macht, drückt den Preis schnell.

**Messung** (20 Startwerte, 30 Jahre, KI ausgewogen, Spieler passiv):

| | vorher (PR #28) | mit Meistergraden |
|---|---|---|
| Eisenbart Vermögen | 88.800 | 110.100 |
| Eisenbart Bürgermeister ab Jahr | 14,3 | 16,8 (19 / 20) |
| Eichwald Vermögen | 63.300 | 73.100 |
| Eichwald am Ende Bürgermeister | 7 / 20 | 2 / 20 |
| Eichwald erloschen | 2 / 20 | 1 / 20 |

| KI erreicht (Ø Jahr) | Grad 3 = Stufe 2 | Grad 5 = Stufe 3 | Grad 6 |
|---|---|---|---|
| Eisenbart | 5,0 | 13,2 | 20,6 |
| Eichwald | 5,0 | 15,6 | 23,7 |

- Die KI baut sofort aus, sobald der Grad reicht – der Umbau zahlt sich in 2–4 Jahren aus.
- Ein erster Entwurf (Grad 6 schon nach 1.250 Std.) brachte Grad 6 nach 13–15 Jahren; das war zu schnell, deshalb die höheren Schwellen.
- Mit mehr Waren wechselt die KI öfter das Produkt (die Märkte der teuren Waren sind klein); im Mittel unter 2 Wechsel im Jahr.

## 21. Dritter Beruf: Steinmetz (Phase 5, umgesetzt)

| Ware (Stufe) | Zutaten | Zeit | Grundpreis | Gewinn/Min.* |
|---|---|---|---|---|
| Bruchstein (Steinbruch) | – | 12 | 12 | 0,95 |
| Granit (Steinbruch) | – | 28 | 28 | 0,95 |
| Schleifziegel (1) | 1 Bruchstein + 1 Granit | 35 | 65 | 0,62 |
| Grabstein (1) | 2 Granit | 50 | 105 | 0,88 |
| Mühlstein (1) | 2 Bruchstein + 1 Schleifziegel | 60 | 140 | 0,73 |
| Säule (2) | 4 Bruchstein + 1 Schleifziegel | 60 | 190 | 1,13 |
| Taufbecken (2) | 3 Granit + 1 Schleifziegel | 70 | 240 | 1,13 |
| Steinfigur (3) | 3 Granit + 1 Schleifziegel + 1 Werkzeug | 100 | 420 | 1,25 |
| Grabmal (3) | 4 Granit + 2 Schleifziegel + 1 Gold | 100 | 450 | 1,26 |

\* zu Grundpreisen nach Steuer – die Stufen entsprechen Schmied und Tischler.

**Verflechtung:** Prunkschwert jetzt 2 Eisen + 1 Gold + 1 Beschlag + **1 Schleifziegel** (Grundpreis 340, 1,26 je Minute). Die Steinfigur braucht **Werkzeug** aus der Schmiede.

**Messung** (20 Startwerte, 30 Jahre, KI ausgewogen, Spieler passiv, jetzt drei KI-Häuser):

| | vorher (PR #29) | mit Kieselbach |
|---|---|---|
| Eisenbart Vermögen | 110.100 | 95.500 |
| Eisenbart Bürgermeister | 19 / 20 ab Jahr 16,8 | 15 / 20 ab Jahr 17,8 |
| Eichwald Vermögen | 73.100 | 74.600 |
| Kieselbach Vermögen | – | 90.600 |
| Kieselbach am Ende Bürgermeister | – | 8 / 20 |
| Gaunerstücke aller KI-Häuser (20 Partien) | 130 | 422 |
| Raub und Schäden beim Spieler | 587 | 324 |

- Kieselbach erreicht Stufe 2 nach ≈ 5 Jahren, Stufe 3 nach ≈ 13 – so schnell wie Eisenbart.
- Mit drei Rivalen verteilt sich die Konkurrenz: Eisenbart wird seltener Bürgermeister, der Spieler wird seltener bestohlen, weil die KI-Häuser öfter einander angreifen.

## 22. Vierter Beruf: Alchimist (Phase 5, umgesetzt)

| Ware (Stufe) | Zutaten | Zeit | Grundpreis | Gewinn/Min.* |
|---|---|---|---|---|
| Kräuter (Kräutergarten) | – | 10 | 10 | 0,95 |
| Kröte (Kräutergarten) | – | 25 | 25 | 0,95 |
| Farbe (1) | 2 Kräuter | 30 | 40 | 0,60 |
| Kräuterschnaps (1) | 1 Kräuter | 15 | 25 | 0,92 |
| Heilsalbe (1) | 2 Kräuter + 1 Kröte | 50 | 95 | 0,91 |
| Rosenwasser (2) | 4 Kräuter | 50 | 100 | 1,10 |
| Gegengift (2) | 2 Kräuter + 2 Kröte + 1 Silber | 70 | 185 | 1,08 |
| Theriak (3) | 3 Kräuter + 2 Kröte + 1 Gold | 100 | 280 | 1,26 |
| Zinnober (3) | 2 Farbe + 1 Silber + 1 Schleifziegel | 100 | 315 | 1,24 |

\* zu Grundpreisen nach Steuer. Kräuterschnaps hat einen kleinen Markt (Nachfrage 80, 95 % durch Händler gedeckt) – er lohnt nur in kleinen Mengen.

**Schrank:** jetzt 4 Holz + 1 Holzzapfen + **1 Farbe** + 1 Beschlag – gleiche Zutatenkosten wie vorher.

**Messung** (20 Startwerte, 30 Jahre, KI ausgewogen, Spieler passiv):

| | vorher (PR #30) | mit Alchimist und lernender KI |
|---|---|---|
| Eisenbart Vermögen | 95.500 | 121.400 |
| Eisenbart Bürgermeister | 15 / 20 ab Jahr 17,8 | 16 / 20 ab Jahr 18,0 |
| Eichwald Vermögen | 74.600 | 89.500 |
| Kieselbach Vermögen | 90.600 | 114.600 |
| Raub und Schäden beim Spieler | 324 | 324 |

Von der KI erlernte Berufe (in 20 Partien): Eisenbart → Alchimist 10×, → Steinmetz 2×; Eichwald → Schmied 6×, → Steinmetz 4×, → Alchimist 2×; Kieselbach → Alchimist 9×, → Schmied 5×.

- Ein erster Entwurf erlaubte das Erlernen schon als Bürger: Dann lernte fast jedes Haus früh einen zweiten Beruf. Jetzt erst als Patrizier (etwa ab dem 10.–15. Jahr).
- Die KI-Häuser werden um 20–27 % reicher: Sie führen einen Betrieb mehr, und mit Tinkturei und Kräutergarten gibt es zwei freie Betriebe mehr. Für den Spieler heißt das: Freie Liegenschaften sind ab der Spielmitte begehrt.

## 23. Fünfter Beruf: Wirt (Phase 5, umgesetzt)

| Ware (Stufe) | Zutaten | Zeit | Grundpreis | Gewinn/Min.* | Ausschank |
|---|---|---|---|---|---|
| Gerste (Bauernhof) | – | 10 | 10 | 0,95 | |
| Roggen (Bauernhof) | – | 12 | 12 | 0,95 | |
| Weingeist (1) | 1 Gerste + 1 Roggen | 30 | 43 | 0,63 | |
| Körnermahlzeit (1) | 1 Gerste + 1 Roggen | 30 | 50 | 0,85 | 62,5 |
| Dünnbier (1) | 1 Gerste + 1 Weingeist | 35 | 85 | 0,79 | 106 |
| Starkbier (2) | 2 Gerste + 1 Roggen + 1 Weingeist | 50 | 138 | 1,12 | 173 |
| Kräuterlikör (2) | 2 Weingeist + 1 Kräuter | 60 | 170 | 1,09 | 213 |
| Festbier (3) | 3 Gerste + 1 Weingeist + 1 Holzzapfen | 80 | 225 | 1,26 | 281 |
| Schädelbrand (3) | 1 Roggen + 3 Weingeist + 1 Beschlag + 1 Holzzapfen | 100 | 375 | 1,27 | 469 |

\* am Markt, zu Grundpreisen nach Steuer. Im Ausschank (Grundpreis × 1,25) bringt jede Ware rund ein Drittel mehr – aber nur so viel, wie Gäste kommen. **Seit PR #177:** Ausschank × 1,2 (Körnermahlzeit 60, Festbier 270) – der Wirt lag an der Spitze („Balancing-Messung 2“).

**Gäste:** 120 je Jahr für die ganze Stadt, Stunden 12–17 einfach, 18–23 doppelt gewichtet (40 nachmittags, 80 abends). Eine Schänke mit 2 Gesellen macht etwa 45 Körnermahlzeiten im Jahr – allein in der Stadt verkauft sie alles im Haus.

**Klicktest (ein Spieltag, Startberuf Wirt):** 43 Gäste bewirtet, 2.688 Gulden Ausschank, 5.351 Gulden am Abend (KI-Häuser ≈ 5.100).

**Messung** (20 Startwerte, 30 Jahre): Die KI lernt den Wirt als Patrizier in 20 von 60 Fällen (Eisenbart 11×, Kieselbach 9×). Vermögen praktisch unverändert (Eisenbart 121.600 statt 121.400, Eichwald 89.400, Kieselbach 115.100).

## 24. Sechster Beruf: Prediger (Phase 5, umgesetzt)

| Ware (Stufe) | Zutaten | Zeit | Grundpreis | Gewinn/Min.* |
|---|---|---|---|---|
| Stoff (Klosterhof) | – | 10 | 8 | 1,00 |
| Wachs (Klosterhof) | – | 20 | 20 | 1,00 |
| Papier (1) | 2 Stoff | 30 | 36 | 0,80 |
| Kerze (1) | 2 Wachs | 40 | 78 | 1,16 |
| Lehrschrift (1) | 3 Papier | 60 | 168 | 1,03 |
| Hetzschrift (2) | 2 Papier + 1 Farbe | 50 | 176 | 1,32 |
| Psalter (2) | 4 Papier + 1 Beschlag | 70 | 285 | 1,34 |
| Stundenbuch (3) | 5 Papier + 1 Gold + 2 Farbe | 100 | 470 | 1,61 |
| Reliquiar (3) | 2 Silber + 1 Gold + 1 Holzzapfen | 80 | 275 | 1,75 |

\* am Markt, zu Grundpreisen nach Steuer – im Band der anderen Berufe (Stufe 3: 1,54–1,83).

**Kirche:** Stufe 1–3 (2/3/4 Plätze, Fixkosten 80/120/180, Ausbau 2.500/5.000). Messe um 10 Uhr: 200 Gläubige × 2,5 Gulden = 500 Gulden Kollekte im Jahr (seit PR #177: × 2,2 = 440) für die ganze Stadt, verteilt nach Anziehung = Stufe (1/1,5/2) × (1 + Ansehen × 0,0125) × (1 + Rhetorik × 0,1). Ablass: 250 + 0,5 × Tatwert (Datenversion 112: 120 + 0,25 ×; seit 113: 80 + 0,15 ×). Beichte 25 % je fremde Tat, Beichtbruch als Spur über 200 Gulden. Hetzschrift −5 Ansehen.

**Balance-Lehre:** Eine Lehrschrift ohne AP und ohne Obergrenze hob die Talente der KI nach 30 Jahren von 12,1 auf 20,3 Sterne und das Vermögen um ein Drittel. Darum: 1 AP, höchstens 3 Sterne, und die KI liest nur mit AP, die sonst verfielen.

**Klicktest (Startberuf Prediger):** Kirche am Weinmarkt produziert Kerzen, Kirchenabschnitt in der Verwaltung, Lehrschrift (Rhetorik 1 → 1½), Hetzschrift gegen Eisenbart (Ansehen 2 → −3), Ablass-Zeile im Gerichtssaal („keine fremde Kirche“).

**Messung** (20 Startwerte, 30 Jahre): Die KI lernt den Prediger in 16 von 60 Fällen. Vermögen Eisenbart 123.300 (vorher 121.600), Eichwald 93.400 (89.400), Kieselbach 113.400 (115.100); Talente 13,3 Sterne (12,1).

## 25. Siebter Beruf: Dieb (Phase 5, umgesetzt)

| Stufe | Betrieb | Diebe | Unterhalt | Beute je Geselle und Jahr | Fang je Diebesstunde | Aufträge je Nacht | Neu |
|---|---|---|---|---|---|---|---|
| 1 | Schmugglerloch | 4 | 80 | 576 | 1,2 % (seit Datenversion 75: 0,9 %) | 1 | Einbruch, Auskundschaften |
| 2 | Unterschlupf (2.500) | 6 | 120 | 634 | 0,96 % (0,72 %) | 2 | Schutzgeld |
| 3 | Diebesgilde (5.000) | 8 | 180 | 749 | 0,72 % (0,54 %) | 3 | Entführung |

Erwarteter Jahresgewinn voll mit Gesellen (Lohn 220): Schmugglerloch ≈ 1.344, also etwas über der Kirche (1.150); dafür −3 Ansehen, Fänge und Spuren. **Seit PR #177:** Beute 1,0 statt 0,8 je Minute (720 je Geselle und Jahr in Stufe 1), dafür halbe Erfahrung je Mann (`erfahrungFaktor` 0,5 – vier statt zwei Plätze).

**Einbruch** mit eigenen Leuten: Chance 0,7 + 0,1 (Wächter ×0,5), 12 / 18 / 24 Stück, Beute ins eigene Lager (Karren verkauft sie zum Marktpreis), Überlauf zum Hehler (50 %), Zeugen ×0,75. **Schutzgeld**: Brand im teuersten Betrieb des Opfers (Chance 0,6 + 0,1). **Entführung**: 55 %, nie das Oberhaupt.

**Probe** (Eisenbart bekommt zusätzlich ein Schmugglerloch, 20 Startwerte, 30 Jahre, Mediane): ausgewogen 127.000 statt 121.000, die anderen Häuser kaum verändert; Taschendiebe Ø 4.000 Gulden im Jahr (mit Ausbau), 0,64 Fänge im Jahr. Erste Fassung (Beweis für *alle* Häuser je Fang) ergab 143 Verurteilungen in 20 Partien und keinen Gewinn – deshalb nur noch ein Haus. Wagemutig: wegen der Erpressungsspirale (Entscheidungen §7.9) nicht aussagekräftig; 2 Entführungen und 7 Brände in 20 Partien.

**Messung** (Standard, ausgewogene Rivalen): unverändert – sie erlernen den Dieb nicht. Wagemutige Häuser wählen ihn selten, weil pachtfreie Umlandbetriebe ihre Plätze füllen.

**Klicktest (Startberuf Dieb):** Taschendiebe 576 Gulden bis 20 Uhr, Einbruch in Grube Eisenbart: 12 Silber (369) ins Schmugglerloch, Karren zum Markt.

## 26. Fix: Erpressungsspirale (umgesetzt)

Buße = max(200, 3 × Tatwerte), **höchstens 50 % des Vermögens** des Verurteilten (`justiz.busseHoechstensAnteil`).

| Messung wagemutig (20 Startwerte, 30 Jahre, Ø) | vorher | nachher |
|---|---|---|
| Haus Eisenbart | 49.468 | 77.931 |
| Haus Eichwald | −4.296.780 | 64.357 |
| Haus Kieselbach | 55.239 | 63.814 |

Standardmessung (ausgewogen) praktisch unverändert: 124.400 / 94.500 / 116.000 (vorher 123.300 / 93.400 / 113.400).

## 27. Achter Beruf: Gardist (Phase 5, umgesetzt)

| Stufe | Betrieb | Wachleute | Unterhalt | Sold je Geselle und Jahr (nach Steuer) | Razzien je Jahr | Beweischance je Tat |
|---|---|---|---|---|---|---|
| 1 | Wachhaus | 4 | 80 | 513 | 1 | 50 % |
| 2 | Stadtwache (2.500) | 6 | 120 | 564 | 2 | 60 % |
| 3 | Garnison (5.000) | 8 | 180 | 667 | 3 | 70 % |
| Umland | Wachturm (Pacht) | 3 | 400 | 513 | – | – |

Erwarteter Jahresgewinn voll mit Gesellen (Lohn 220): Wachhaus ≈ 1.090 (knapp unter der Kirche, ohne Fänge und Spuren), Wachturm ≈ 480 – er lohnt sich über den Schutz der eigenen Karren und den Geleitschutz. **Seit PR #177:** Sold 0,68 statt 0,75 je Minute (465 je Geselle und Jahr nach Steuer in Stufe 1) und halbe Erfahrung je Wachmann (`erfahrungFaktor` 0,5) – mit vier Leuten erreichte das Haus die Meistergrade doppelt so schnell (Stufe 2 in Jahr 6 statt 11).

**Patrouille:** 4 Gesellen im Wachhaus = 10 % weniger Erfolg für Diebstahl, Sabotage, Einbruch, Brand und Entführung in der Stadt, Zeugen +5 %. **Wachturm** voll besetzt: Überfallchance der Banden × 0,7.

**Messung** (Standard und wagemutig, 20 Startwerte, 30 Jahre): Wurf für Wurf identisch mit §26 – ohne Wache sind alle Faktoren neutral, und die KI wählt den Gardisten praktisch nie (pachtfreie Umlandbetriebe füllen ihre Plätze).

**Probe** (Eisenbart bekommt zusätzlich ein Wachhaus, Mediane):

| | ohne Wachhaus | mit Wachhaus |
|---|---|---|
| ausgewogen: Eisenbart | 126.000 | 132.000 |
| ausgewogen: Raub bei den anderen je Jahr | 499 | 242 |
| wagemutig: Eisenbart / Eichwald / Kieselbach | 78k / 67k / 61k | 95k / 90k / 95k |

Wache je Jahr: Sold Ø 4.383 (mit Ausbau), Geleitgeld 234, 1,56 Razzien. Die Wache schützt also alle Häuser, unter wagemutigen Rivalen deutlich.

**Klicktest (Startberuf Gardist):** Wachstube in der Verwaltung, Razzia im Beweisbuch, KI-Karren wechseln auf „Stadtwache“, Wachturm an der Landstraße mit eigenem Modell.

## 28. Neunter Beruf: Geldleiher (Phase 5, umgesetzt)

| Stufe | Betrieb | Schreiber | Unterhalt | Rahmen je Schreiber | Wechsel-Faktor | Kredite an Häuser bis | AP |
|---|---|---|---|---|---|---|---|
| 1 | Wechselstube | 2 | 80 | 2.000 | 1,0 | 3.000 | – |
| 2 | Geldleihe (2.500) | 3 | 120 | 2.500 | 1,2 | 6.000 | +1 |
| 3 | Bankhaus (5.000) | 4 | 180 | 3.000 | 1,4 | 12.000 | +2 |

Je Geselle und Jahr bei voller Kasse (Start, nach Steuer und Ausfall): ≈ 814 Gulden – davon Zins 240 − Ausfall 40, der Rest Wechsel. **Seit PR #177:** Wechselgebühr 0,68 % statt 0,7 %; ein gelungener Diebstahl oder Einbruch holt 5 % der Kasse, höchstens 500 Gulden. Erwarteter Jahresgewinn der Wechselstube voll besetzt (Lohn 220): ≈ 1.110, also wie Kirche (1.150) und Wachhaus (1.090); dafür bindet sie 4.000 Gulden in der Kasse.

**Kredit an Häuser:** Zins `Rest × Satz / 24` je Stunde, am Jahresende Zins + Rest / offene Jahre. Pfändung: teuerste Lagerware zu 75 % des Marktpreises. Wucher ab 20 %: Spurwert (Satz − 20 %) × Betrag × Jahre.

**Reinvermögen** = Bargeld + Kasse/Kredite an andere − eigene Kredite. Ohne Geldleiher identisch mit dem Bargeld. Die Messung zählt jetzt das Reinvermögen.

**Messung** (Standard und wagemutig, 20 Startwerte, 30 Jahre): identisch mit §26/§27 – die KI wählt den Geldleiher praktisch nie (pachtfreie Umlandbetriebe füllen ihre Plätze).

**Probe** (Eisenbart bekommt zusätzlich eine Wechselstube, Reinvermögen Ø):

| | ohne | mit Wechselstube |
|---|---|---|
| ausgewogen: Eisenbart / Eichwald / Kieselbach | 124.400 / 94.500 / 116.000 | 138.700 / 93.200 / 118.100 |
| wagemutig: Eisenbart / Eichwald / Kieselbach | 77.900 / 64.400 / 63.800 | 93.500 / 60.500 / 64.500 |

Bank je Jahr: Stadtzinsen 700, Wechsel 2.030, Ausfall 110, Kasse Ø 5.850, Stufe Ø 1,6. **Beobachtung:** +11 % für Eisenbart, etwa doppelt so viel wie Dieb oder Gardist in derselben Probe. Grund: Der Wechsel wächst mit dem Markt, und ein ausgebautes Bankhaus (5,6 Schreiber-Gewichte) nimmt fast den ganzen Bedarf der Stadt (6). Stellschraube, falls nötig: `wechsel.gebuehr` (0,7 %) oder `bedarfSchreiber`.

**Klicktest:** Startberuf Geldleiher (Verwaltung mit Kasse, Rahmen, Bankbuch, Zins; Wechsel bringt ab der ersten Stunde Umsatz), Spielstand mit Eisenbarts Wechselstube: Kredit 1.000 zu 14 % auf 2 Jahre im Kontor, Reinvermögen und Ablösung (Zinsen nach einer Stunde ≈ 6). Wechselstube mit Wechseltisch, Waage, Münzschild und Gitterfenstern.

## 29. Zehnter Beruf: Parfumeur (Phase 5, umgesetzt)

| Ware | Stufe | Zutaten | Zeit | Grundpreis |
|---|---|---|---|---|
| Lavendel / Jasmin | Duftgarten | – | 10 / 25 | 10 / 25 |
| Politur | 1 | Lavendel, Jasmin | 30 | 56 |
| Blume der Zwietracht | 1 | 2 Lavendel, Jasmin | 50 | 95 |
| Giftdolch | 1 | Eisen, Politur | 50 | 118 |
| Moschusduft | 2 | 2 Jasmin, Lavendel, Weingeist | 70 | 185 |
| Fechterduft | 2 | 2 Jasmin, Politur | 60 | 176 |
| Heiligenduft | 3 | 2 Lavendel, 2 Jasmin, Politur, Weingeist | 100 | 315 |
| Schattendolch | 3 | 2 Eisen, 2 Beschlag, Politur | 100 | 320 |

Goldkette 265 → 321 und Prunktruhe 330 → 386 (je + 1 Politur). Faustregel wie bei den anderen Berufen: Zutaten + ≈ 1 Gulden je Arbeitsminute (Stufe 3: ≈ 1,45).

**Wirkungen:** Moschus +10 Zuneigung (≈ 200 Gulden Werbegeschenke, aber am Jahreslimit von 20 vorbei) bzw. +12 Ratsgunst (≈ 240 Gulden Geschenk, ohne Bestechungsspur). Zwietracht −15 Gunst. Heiligenduft +4 Ansehen für bis zu zwei Jahre. Vergiftung: Handwerk −1, Kampf −1 (schwer: Kampf −2, Verhandeln −1), tödlich erst am Ende des Folgejahres (20 % / 45 %) – Gegengift (185) heilt.

**Messung** (20 Startwerte, 30 Jahre, Reinvermögen Ø):

| | vorher (§28) | mit Parfumeur |
|---|---|---|
| ausgewogen: Eisenbart / Eichwald / Kieselbach | 124.400 / 94.500 / 116.000 | 123.400 / 89.300 / 123.400 |
| wagemutig | 77.900 / 64.400 / 63.800 | 86.200 / 63.700 / 62.100 |

Die KI lernt den Parfumeur oft (ausgewogen 20× in 60 Fällen) und heiratet dank Moschus früher (Ø Jahr 1,3 statt 2,7). Gifttote: keine – die KI gibt rechtzeitig Gegengift. Erste Fassung (Gift tödlich schon am Jahresende des Anschlags, 21 Uhr) ergab 5 Gifttote bei Eisenbart in 20 wagemutigen Partien: Das Opfer hatte nur drei Stunden – deshalb wirkt das Gift jetzt bis Ende des Folgejahres.

**Klicktest (Startberuf Parfumeur):** Moschus bei Agnes (1 → 11 Zuneigung, Knopf danach gesperrt), Heiligenduft-Zeile in der Familientafel, Dolch- und Zwietracht-Zeile im Hinterzimmer, Giftdolch gegen Eisenbart: nachts „Giftanschlag im Haus Eisenbart“, Vergiftung in der Familienchronik. Siederei mit Kessel, Blumenkästen und Fensterläden; Duftgarten zwischen Grube Eisenbart und Silberberg.

## 30. Spieltag 05:00–22:00 Uhr (umgesetzt)

Ein Spieljahr hat jetzt 17 gespielte Stunden (1020 Ticks) statt 24. Was gleich bleibt: Arbeitszeit 8–20 Uhr (720 Arbeitsminuten – alle Jahreserträge unverändert), 15 Minuten Echtzeit je Jahr, Nachfrage je Jahr. Was sich anpasst:

| Größe | vorher | jetzt |
|---|---|---|
| Marktfenster | 24 Stunden (25 Fächer) | 17 Stunden (18 Fächer) – weiter genau ein Jahr |
| Gäste der Schänke | 12–24 Uhr, Gewichte 6 + 2 × 6 = 18 | 12–22 Uhr, Gewichte 6 + 2 × 4 = 14 – gleich viele Gäste je Jahr |
| Kreditzinsen | Rest × Satz / 24 je Stunde | Rest × Satz / 17 je Stunde |
| Hinterhalt gültig | 1440 Minuten | 1020 Minuten (ein Spieltag) |
| Gaunernacht | 21 Uhr | 20 Uhr |
| KI überlegt | 24× im Jahr | 17× im Jahr (Politik weiter um 11 Uhr) |

Die letzte Stunde (21–22 Uhr) rechnet die Jahresrechnung ab, bevor das Jahr schließt – sonst wären die Abendgäste ins neue Jahr gerutscht.

**Messung** (20 Startwerte, 30 Jahre, Reinvermögen Ø): ausgewogen 127.900 / 92.000 / 125.000 (vorher 123.400 / 89.300 / 123.400), wagemutig 84.000 / 60.600 / 63.100 (vorher 86.200 / 63.700 / 62.100). Kleine Verschiebungen durch das kürzere Marktfenster und den anderen KI-Takt; keine Neujustierung nötig.

**Klicktest:** Start um 05:00 im Morgenrot, Dunkle Nacht ab 20 Uhr, um 22:00 Jahresrechnung, danach 05:01 „Frühe Zunftglocke“. Die Ladeliste nennt alte Spielstände (24-Stunden-Tag), statt sie stumm wegzulassen.

## 31. Glaube und Konfessionen (Phase 5, umgesetzt)

| Wert | Zahl |
|---|---|
| Kirchgänger zu Spielbeginn | 55 % katholisch, 45 % evangelisch; Rückkehr 10 % je Jahr, mindestens 10 % |
| Wahlpunkte | gleich +5, anders −3, Heide −8, übergetretener Ehepartner −2 bei seinem alten Glauben |
| Fremde Kirche | Gläubige ohne eigene Kirche spenden 50 % |
| Konvertieren | 2 AP, 300 Gulden, −3 Ansehen bis Ende Folgejahr |
| Bekehrungspredigt | 1 AP, +4 Prozentpunkte × (1 + 0,1 × Rhetorik), +3 Gunst je Ratsherr des Glaubens |
| Stadtglaube | Antrag 2 AP; Glaubenszins 150 je Jahr; Freiheit ab Gunst 25, fremder Glaube ab Gunst 60; Ketzerei: Spur mit der Kollekte als Wert, Ketzerpredigt 200 |

**Messe-Rechnung (eine Kirche allein):** Eigene Gemeinde voll, die andere zur Hälfte – katholische Kirche 200 × 0,55 × 2,5 + 200 × 0,45 × 2,5 × 0,5 = **387,5** statt 500 Gulden; evangelische 362,5. Eine Bekehrungspredigt (Rhetorik 1) bringt etwa +11 Gulden Kollekte im Jahr – ihr Wert liegt vor allem in der Gunst (bei 7 Glaubensbrüdern 21 Gunstpunkte ≈ 420 Gulden Geschenke, ohne Bestechungsspur).

**Messung** (20 Startwerte, 30 Jahre, Reinvermögen Ø):

| | vorher (§30) | mit Glauben |
|---|---|---|
| ausgewogen: Eisenbart / Eichwald / Kieselbach | 127.900 / 92.000 / 125.000 | 129.600 / 93.600 / 127.700 |
| wagemutig | 84.000 / 60.600 / 63.100 | 76.800 / 68.200 / 65.200 |

In jeder Partie setzt der Rat einen Stadtglauben durch (ausgewogen 14× katholisch, 6× evangelisch; wagemutig 18× / 2×), danach treten die KI-Häuser über – am Ende haben alle drei denselben Glauben. Katholiken Ø 55 %: Bekehrungen sind selten (nur Häuser mit Kirche) und die Rückkehr zieht zum Start zurück. Ein passiver Spieler zahlt in 6 von 20 Partien Glaubenszins, wenn er beim falschen Glauben bleibt.

**Klicktest (Startberuf Prediger, evangelisch):** Hauptmenü mit Glaubenswahl; Kirchenstube „Eure Kirche ist evangelisch“, erwartet 363 Gulden; Bekehrungspredigt 45 → 49 % (374 Gulden), Knopf danach gesperrt; Konvertieren zu katholisch (Wendehals bis Ende 1401, Kirche jetzt katholisch, 377 Gulden); Ratsfenster mit Stadtglaube, Konfession je Inhaber und Antrag zum Stadtglauben.

## 32. Völkerboni je Beruf (umgesetzt)

Seit Datenversion 76 (Entscheidung des Nutzers 9.11.2026) sind die Boni der Berufe mit Ware ±3 % statt ±5 %; Dieb, Gardist und Geldleiher haben seit den Gauner-Regeln ±2 % (siehe „Völkerboni ±3 %“ am Ende). Die Tabelle und die Messung unten zeigen den Stand bei der Einführung.

| Volk | +5 % Leistung | −5 % Leistung |
|---|---|---|
| Mensch | Tischler, Gardist | – |
| Zwerg | Schmied, Steinmetz, Geldleiher | Dieb, Parfumeur |
| Elb | Alchimist, Prediger, Parfumeur | Steinmetz, Gardist |
| Halbling | Wirt, Dieb | Schmied, Gardist |

Es zählt das Volk des Oberhaupts. Der Bonus multipliziert die Leistung (mit Handwerkskunst und Krankenstand) und wirkt auch bei Dieb, Wache und Schreibern; Erfahrung wächst mit. Zum Vergleich: 5 % ≈ 1⅔ Sterne Handwerkskunst.

**Messung** (20 Startwerte, 30 Jahre, Reinvermögen Ø):

| | vorher (§31) | mit Völkerboni |
|---|---|---|
| ausgewogen: Eisenbart / Eichwald / Kieselbach | 129.600 / 93.600 / 127.700 | 139.200 / 95.200 / 132.100 |
| wagemutig | 76.800 / 68.200 / 65.200 | 85.600 / 68.100 / 63.000 |

Eisenbart (Zwerg, Schmied – der einzige Startberuf mit Bonus) gewinnt am meisten (+7 %). Die KI wählt ihre Zweitberufe nach dem Volk: Eisenbart lernt Prediger (12×) statt Parfumeur (Zwerge −5 %), Kieselbach öfter Wirt (14×), Eichwald Parfumeur (10×).

**Klicktest:** Tischler (Mensch): Kontor „Handwerk: Tischler (+5 %)“, Verwaltung „Volk (+5 %)“; Hauptmenü mit Zwergen: „Schmied, Steinmetz, Geldleiher +5 %; Dieb, Parfumeur −5 %“.

## 33. Handel von Hand per Karrenauftrag (umgesetzt)

| Wert | Zahl |
|---|---|
| Händlerspanne beim Einkauf | +10 % auf den Marktpreis (`handel.aufschlag`), Verhandeln −1,5 % je Stern |
| Preiswirkung | je gekauftes Stück −1 im Angebotsfenster des Jahres (symmetrisch zum Verkauf) |
| Marktzeit | 8–20 Uhr, maßgeblich ist die Ankunft des Karrens (Stadt 30 Min., Umland 120 Min.) |
| Ladung | je Ladefläche eine Ware, Hin- und Rückweg getrennt (Handkarren 1 × 15, Pferdekarren 2 × 20, Großer Pferdekarren 3 × 25) |

**Rechenbeispiel:** 10 Gold bei Grundpreis 60 (Preis 61,6) kosten von Hand ≈ 675 Gulden (Ø 67,5 je Stück); der Goldpreis steigt dadurch auf 63,2. Wer sofort wieder verkauft, bekommt nach Umsatzsteuer ≈ 600 – Spekulation lohnt nur, wenn der Preis inzwischen deutlich steigt (z. B. weil andere Häuser Gold brauchen und niemand verkauft).

**Messung** (20 Startwerte, 30 Jahre): identisch mit §32 – die KI handelt nicht von Hand, die Verwalter-Einkäufe bleiben ohne Preiswirkung.

**Klicktest (Schmied, 9 Uhr):** Handkarren unterwegs (Zutaten) → 10 Gold vorgemerkt → bei Rückkehr gestartet, „gekauft 10 Gold für 675 Gulden“, Preis 61,6 → 63,2, Gold automatisch zurückgehalten. Ein Verkaufsauftrag ohne Ware im Lager wird mit Grund abgelehnt.

## 34. Wappen und Hausnamen (umgesetzt)

Keine Balance-Änderung: Das Wappen ist reine Anzeige, und der Hausname „Haus Hammerschmid“ statt „Familie Hammerschmid“ ändert keine Würfe.

**Messung** (gemessen auf main `cfdb823` + PR #48, 20 Startwerte, 30 Jahre, Spieler Mensch): Eisenbart Ø 139.150, Eichwald Ø 95.155, Kieselbach Ø 132.085 Gulden – identisch mit §32/§33.

## 35. Bürger-KI, Schritt 1: Einwohner ohne Wirkung (PR #54)

Keine Balance-Änderung: Die Einwohner (25 je Haus, dazu 13 Ratsherren und 10 Kandidaten – bei 4 Häusern 123) lesen den Kern nur und würfeln mit eigenem Generator. Werte im Abschnitt `buerger` von `wirtschaft.json`.

**Messung** (gemessen auf main `c7ebbf5` + PR #54, 20 Startwerte, 30 Jahre, Spieler Mensch, KI ausgewogen und wagemutig): Ausgabe **zeichengleich** mit main. Rechenzeit 15 s / 17 s gegen 16 s / 16 s ohne Einwohner – im Rauschen der Messung, Budget +25 %.

**Tagesprofil** (Startwert 1400, 4 Häuser, ohne Schänke; Anteil der 123 Einwohner): 05 Uhr alle zu Hause · 06 Uhr Frühmesse (~75 %) · 08 Uhr Markt (~65 %) · 09–19 Uhr Arbeit 45–80 %, dazu Markt, Beten, Ruhen · ab 20 Uhr alle zu Hause (mit Schänke: ein Teil kehrt ab 12 Uhr und abends ein).

## 36. Bürger-KI: Wege, Wohnhäuser, Umland (PR #57)

Keine Balance-Änderung: Wege, Häuser und Umlandstellen würfeln nur mit dem Generator der Einwohner. Werte im Abschnitt `buerger` (`wege`, `haushaltVon/Bis`, `buergerhaeuser`, `umland`).

**Wegzeiten:** Abmarsch 0–10 Minuten nach der vollen Stunde; in der Stadt 10 ± 5 Minuten, Tor 15, Umland 30 – spätestens 40 Minuten nach der Stunde ist jeder da. Bei 4 Häusern: ~20 Wohnhäuser, 3 Bürgerhäuser, 13 Ratsherrenhäuser.

**Messung** (gemessen auf main `52c249c` + PR #57, 20 Startwerte, 30 Jahre, Spieler Mensch, KI ausgewogen und wagemutig): Ausgabe **zeichengleich** mit main. Rechenzeit 15–17 s wie ohne Einwohner.

## 37. Bürger-KI: Kopplung an die Schänke (PR #58)

**Regel:** Gäste je Stunde = bisherige Gäste (120 im Jahr nach Stundengewicht) × Faktor, Faktor = einkehrende Einwohner ÷ üblich zu dieser Uhrzeit, begrenzt auf 0,5–1,5. Verteilung auf die Schänken nach den Einwohnern darin; die Einwohner verteilen sich als Quote nach der Anziehung. Werte: `buerger.kopplung` = schaenke 1,0, spanne 0,5, glaettung 0,2.

**Messung 1** (`messen 30 20`, gemessen auf main `d7e49ee` + PR #58, Spieler Mensch, KI ausgewogen und wagemutig): **zeichengleich** mit main, 16–18 s. Grund: In der Messung baut kein Haus eine Schänke – die KI lernt den Wirt (Kieselbach 14×), pachtet aber nur den Bauernhof (offener Punkt unter 6b).

**Messung 2** (eigener Lauf, da `messen` keine Schänke enthält: Spieler als Wirt, passiv, 20 Startwerte × 30 Jahre, Jahr 2–30):

| Fall | Kopplung | Gäste der Spielerschänke je Jahr | Schwankung (σ, min–max) | Ausschank Ø | Vermögen Wirt Ø |
|---|---|---|---|---|---|
| Startaufstellung (Lager oft leer) | 0 | 120,0 | 0 (120–120) | 2.554 | 29.238 |
| Startaufstellung | 1,0 | 120,5 | 3,9 (110–131) | 2.554 | 29.238 |
| Volles Lager, dazu Wirtshaus Stufe 2 eines anderen Hauses | 0 | 47,9 (Wirtshaus 88,8) | 0,7 (45–49) | 4.748 | – |
| dito | 1,0 | 48,1 (Wirtshaus 89,0) | 1,5 (44–53) | 4.758 | – |

Ergebnis: Im Mittel bleiben Gäste, Verteilung nach Anziehung (1 : 1,85 mit Ansehen) und Tagesverlauf (nachmittags/abends 50/50 in den gemessenen Stunden 12–20 Uhr) gleich; neu ist eine Schwankung von Jahr zu Jahr um etwa ± 3 %. Der passive Wirt verkauft unverändert, weil sein Lager die Gäste begrenzt (79 von 120 abgewiesen). Ziele Z1–Z7 unberührt.

**Tagesprofil der Einwohner in den Schänken** (5 Startwerte × 6 Tage, Spieler Wirt, ~123 Einwohner): 12 Uhr 84 (Mittagstisch), 13–17 Uhr 11–31, 18–19 Uhr 24–33, 20 Uhr 48, 21 Uhr 76.

## 38. KI-Häuser: Werkstatt zum gelernten Handwerk (PR #60)

**Befund:** Die KI lernte Wirt, Prediger und Parfumeur nur für den Umlandbetrieb (Bauernhof, Klosterhof, Duftgarten, keine Kaufpreise). Danach war die Höchstzahl von 4 Betrieben (Patrizier) erreicht – Schänke, Kirche und Siederei kamen nie dazu. **Jetzt** kauft sie die Werkstatt zusätzlich und baut sie wie jede andere aus (in der Messung bis Festbier und Psalter, Stufe 3).

**Messung** (gemessen auf main `da23c2d` + PR #60, 20 Startwerte, 30 Jahre, Spieler Mensch passiv; Vermögen Ø am Ende):

| KI-Charakter | Eisenbart | Eichwald | Kieselbach | Eisenbart Bürgermeister |
|---|---|---|---|---|
| vorsichtig, vorher | 141.871 | 122.541 | 141.148 | 2/20 |
| vorsichtig, jetzt | 160.599 (+13 %) | 136.463 (+11 %) | 178.019 (+26 %) | 6/20 |
| ausgewogen, vorher | 139.150 | 95.155 | 132.085 | 14/20 |
| ausgewogen, jetzt | 168.899 (+21 %) | 100.968 (+6 %) | 169.483 (+28 %) | 10/20 |
| wagemutig, vorher | 85.600 | 68.142 | 63.028 | 13/20 |
| wagemutig, jetzt | 75.073 (−12 %) | 70.933 (+4 %) | 72.955 (+16 %) | 17/20 |

Erlernte Berufe unverändert (z. B. ausgewogen: Kieselbach → Wirt 14×, Eisenbart → Prediger 12×). Wagemutig schwankt durch Gaunerei und Kerker stark; Eisenbart verliert dort, weil die Wagemutigen sich gegenseitig mehr schaden (Raub und Schäden beim Spieler 519 → 869). Seit dieser Änderung gibt es KI-Schänken – damit wirkt die Kopplung der Bürger an die Schänke (§37) auch in `messen`. Rechenzeit 16–18 s.

Die Spielerziele Z1–Z7 betreffen den Spieler und bleiben unberührt; für den Spieler werden die KI-Häuser stärkere Gegner.

## 39. Bürger-KI: Kopplung an die Kirche (PR #61)

**Regel:** Zur Messe (10 Uhr) Gläubige und Kollekte jeder Kirche × Faktor, Faktor = Gebetsstunden der Einwohner seit Tagesbeginn ÷ üblich (gleitender Mittelwert, 20 % je Tag), begrenzt auf 0,5–1,5. Verteilung auf die Kirchen unverändert. Werte: `buerger.kopplung.kirche` = 1,0.

**Messung 1** (eigener Lauf: Standardaufstellung, 20 Startwerte × 30 Jahre, alle Jahre mit mindestens einer Kirche eines Hauses; gemessen auf PR #60 + diesem PR):

| KI-Charakter | Kopplung | Kirchenjahre | Gläubige je Jahr (alle Kirchen) | Schwankung σ (min–max) | Kollekte Ø |
|---|---|---|---|---|---|
| ausgewogen | 0 | 346 | 200,0 | 0 | 389 |
| ausgewogen | 1,0 | 346 | 200,9 | 8,8 (174–226) | 391 |
| vorsichtig | 0 | 234 | 200,0 | 0 | 396 |
| vorsichtig | 1,0 | 234 | 200,0 | 8,6 (179–224) | 396 |

Mit nur der Stunde vor der Messe als Maß schwankte es um σ 57–66 (100–300, an den Grenzen) – deshalb zählt der ganze Morgen.

**Messung 2** (`messen 30 20`, Mensch, gemessen auf PR #60 + diesem PR, gegen Kopplung 0): Vermögen der KI-Häuser bis auf wenige Gulden gleich (ausgewogen: Eisenbart 168.899 → 168.919, Eichwald 100.968 → 100.977; vorsichtig und wagemutig ebenso). Die Kollekte (~400 Gulden im Jahr) ist zu klein, um die Häuser spürbar zu verschieben. Rechenzeit 18 s (main ohne Bürger-KI 16 s, +12 %).

## 40. Bürger-KI: Kopplung an die Marktnachfrage (PR #63)

**Regel:** Für Fertigwaren und Heilmittel (42 Waren) gilt `Nachfrage = Nachfrage der Daten × Faktor`, Faktor = Einkaufsstunden der Einwohner in den letzten 17 Stunden ÷ üblich am Tag, begrenzt auf 0,8–1,2. Angebot (Grundversorgung + Verkäufe) unverändert, also `Preisfaktor = (Nachfrage × Faktor ÷ Angebot)^0,5`. Werte: `buerger.kopplung` = markt 1,0, marktSpanne 0,2, marktTypen [Fertigprodukt, Heilmittel].

**Wie stark der Faktor schwankt** (10 Startwerte × 28 Jahre, Standardaufstellung, gemessen jede Stunde): Ø 1,000, σ 0,028, Spanne 0,84–1,10; Tagesmittel σ 0,019. Der Preis schwankt dadurch um etwa ± 1,5 % (σ), selten bis ± 5 %. Die Einwohner kaufen recht gleichmäßig ein – die Grenzen 0,8 und 1,2 werden fast nie erreicht.

**Einschwingen:** Mit dem ersten Tag als Bezugsgröße lag der Faktor die ersten zehn Jahre bei 1,03–1,17 (der erste Tag hatte 64 statt ~79 Einkaufsstunden); die Gießerei aus Z1 verdiente 912 statt 848 (+7,5 %). Ohne den ersten Tag: Ø 0,999, Z1 wieder im Rahmen (Kern-Tests 848 / 611 ± 5 % grün).

**Messung** (`messen 30 20`, Mensch, gemessen auf main `da1599e` + PR #63; Vermögen Ø am Ende):

| KI-Charakter | Eisenbart | Eichwald | Kieselbach | Eisenbart Bürgermeister |
|---|---|---|---|---|
| vorsichtig, main | 160.597 | 136.466 | 178.019 | 6/20 |
| vorsichtig, jetzt | 155.796 (−3,0 %) | 135.296 (−0,9 %) | 179.193 (+0,7 %) | 7/20 |
| ausgewogen, main | 168.919 | 100.977 | 169.482 | 10/20 |
| ausgewogen, jetzt | 168.749 (−0,1 %) | 99.042 (−1,9 %) | 158.045 (−6,7 %) | 12/20 |
| wagemutig, main | 75.073 | 70.933 | 72.955 | 17/20 |
| wagemutig, jetzt | 81.917 (+9,1 %) | 61.725 (−13,0 %) | 65.549 (−10,2 %) | 18/20 |

Im Mittel kein Trend (Faktor Ø 1,0); die Abweichungen sind Streuung: Kleine Preisunterschiede ändern KI-Entscheidungen (Produkt, Ausbau, Gaunerei), und bei wagemutigen Häusern schaukelt sich das über Raub und Kerker auf. Die Spielerziele Z1–Z7 halten (Kern-Tests). Rechenzeit unverändert (19 s wie main auf derselben Maschine).

## 41. Stadttore schließen um 20 Uhr (PR #67)

**Regel:** `logistik.tore` = schliessenUm 20, torgeld 15. Umlandkarren (Fahrzeit 120 Min.) kommen nach 20 Uhr nur mit Nachtfahrt-Erlaubnis durchs Tor (15 Gulden je Durchfahrt, als Transportkosten); sonst warten sie ohne Gefahr bis 5 Uhr. Wer nach 18 Uhr ins Umland-zu-Markt losfährt, kommt erst am nächsten Morgen an – die Ware fehlt dem Markt in der Dunklen Nacht und steht morgens gebündelt da.

**Messung** (`messen 30 20`, Mensch, gemessen auf main `2f4d976` + PR #67; Vermögen Ø am Ende):

| KI-Charakter | Eisenbart | Eichwald | Kieselbach | Eisenbart Bürgermeister |
|---|---|---|---|---|
| ausgewogen, main | 168.749 | 99.042 | 158.045 | 12/20 |
| ausgewogen, jetzt | 170.235 (+0,9 %) | 101.958 (+2,9 %) | 152.002 (−3,8 %) | 9/20 |
| wagemutig, main | 81.917 | 61.725 | 65.549 | 18/20 |
| wagemutig, jetzt | 93.172 (+13,7 %) | 60.590 (−1,8 %) | 77.700 (+18,5 %) | 17/20 |

Ausgewogen im Rahmen der Streuung (vgl. §40: ± 7 % ohne Regeländerung). Wagemutig etwas besser: Weniger Nachtfahrten heißt weniger Überfälle mit doppelter Nachtgefahr; bei wagemutigen Häusern schaukelt sich Raub über Gaunerei und Kerker auf, deshalb die größere Schwankung. Die Spielerziele Z1–Z7 halten (Kern-Tests grün).

## 42. Bürger-KI: Kopplung an die Taschendiebe (PR #69)

**Regel:** Beute je Stunde = Diebesminuten × 0,8 × Stufenfaktor × Faktor, Faktor = Passanten der Stunde (Markt, Gassen, unterwegs) ÷ üblich zu dieser Uhrzeit, begrenzt auf 0,5–1,5. Fang und Spur wie bisher, nur mit dem Namen eines Passanten als Opfer. Werte: `buerger.kopplung` = diebe 1,0, bestohlen 20.

**Messung 1** (eigener Lauf: Spieler als Dieb, passiv, 20 Startwerte × 30 Jahre, Jahr 3–30; gemessen auf main `4894fe9` + PR #69):

| Kopplung | Beute je Jahr Ø | σ (min–max) | Fänge | Vermögen Spieler Ø |
|---|---|---|---|---|
| 0 | 698 | 267 (144–1.152) | 28 | 5.201 |
| 1,0 | 716 (+2,6 %) | 271 (143–1.343) | 28 | 5.325 |

Die große Streuung kommt schon ohne Kopplung von den Fängen (ein gefasster Dieb fehlt bis zur Neueinstellung). Die Kopplung legt im Mittel 2,6 % drauf: Viele Passanten in den Marktstunden fallen mit den Arbeitsstunden der Diebe zusammen.

**Messung 2** (`messen 30 20`, Mensch, alle drei Charaktere): **zeichengleich** mit main – seit #60 lernt kein KI-Haus mehr den Dieb, und ohne Diebesbetrieb wirkt die Kopplung nicht. Rechenzeit 18–19 s wie main.

## Wohnhaus je Haus (PR #75)

**Regel:** Abschnitt `wohnen`, Bauzeit 240 Min. Stufen (Ausbau / Unterhalt im Jahr / Ansehen / Pflicht ab Stand): Fachwerkhaus 0 / 0 / 0 / Gemeiner · Bürgerhaus 1.500 / 30 / +2 / Bürger · Steinhaus 4.000 / 80 / +4 / Patrizier · Stadtpalais 10.000 / 200 / +6 / Edler · Hof 25.000 / 500 / +8 / Freiherr. Alle Stufen bis zum Hof kosten zusammen 40.500 Gulden, danach 500 im Jahr. Ausbauen höchstens eine Stufe über dem Stand.

**Messung** (`messen 30 20`, Mensch, gemessen auf main `2e14225` + PR #75; Vermögen Ø am Ende, Stand von Haus Eisenbart am Ende):

| KI-Charakter | Eisenbart | Eichwald | Kieselbach | Eisenbart Bürgermeister | Eisenbart Stand |
|---|---|---|---|---|---|
| ausgewogen, main | 170.263 | 102.775 | 151.742 | 9/20 | 18 Freiherr, 2 Reichsgraf |
| ausgewogen, jetzt | 123.907 (−27 %) | 77.487 (−25 %) | 101.048 (−33 %) | 16/20 | 20 Freiherr |
| wagemutig, main | 91.843 | 60.133 | 75.793 | 16/20 | 18 Freiherr, 2 Edler |
| wagemutig, jetzt | 56.842 (−38 %) | 60.157 (±0 %) | 57.846 (−24 %) | 17/20 | 16 Edler, 3 Freiherr, 1 erloschen |

Das Wohnhaus bindet viel Geld: Wer bis Freiherr aufsteigt, zahlt 40.500 Gulden Ausbau plus bis zu 500 Gulden Unterhalt im Jahr – und das Geld fehlt danach in Betrieben und Zinsen. Ausgewogene Häuser erreichen weiterhin den Freiherrn, aber keiner mehr den Reichsgrafen; wagemutige Häuser bleiben meist beim Edlen hängen, weil sie ihr Geld ins Gaunern stecken und die Reserve für den Hof fehlt. Mehr Bürgermeister (16 statt 9) bei ausgewogen: Das Wohnhaus bringt Ansehen. Der Nutzer hat entschieden: **Die Preise bleiben** (16.10.2026).

## Gauner gegen das Wohnhaus (PR #77)

**Regel:** `gauner.wohnhaus` – Einbruch: Kosten 200, Chance 0,6, Beute = min(5 % des Bargelds, 300 × (Hausstufe + 1)), Bargeld ohne Hehler. Brand: Kosten 300, Chance 0,5, Reparatur = max(100, 20 % des Ausbaupreises der Stufe), das Ansehen des Hauses fehlt 1.020 Min. Hauswächter: 150 im Jahr, Chance × 0,5, Zeugen 0,6.

Was sich lohnt (Chance ohne Wächter und Streife): Ein Einbruch bei einem Haus mit 20.000 Gulden im Bürgerhaus bringt im Mittel 0,6 × 600 − 200 = 160 Gulden, im Fachwerkhaus 0,6 × 300 − 200 = −20 – gegen kleine Häuser lohnt er nicht, gegen reiche Häuser in großen Wohnhäusern schon (Hof: 0,6 × 1.500 − 200 = 700). Ein Brand trifft vor allem das Ansehen: im Stadtpalais 2.000 Reparatur und −6 Ansehen für einen Tag, kurz vor einer Ratswahl spürbar.

**Messung** (`messen 30 20`, Mensch, ausgewogen, gemessen auf main `1c2e7d2` + PR #77): **zeichengleich** mit main (Eisenbart 123.907, Eichwald 77.487, Kieselbach 101.048, Bürgermeister 16/20). Die KI-Häuser heuern noch keine Banden gegen Wohnhäuser an, also stellt auch niemand einen Hauswächter ein.

## Hauswert im Reinvermögen (PR #85)

**Regel:** Reinvermögen = Bargeld + Forderungen − Schulden + Hauswert. Hauswert = Ausbaupreise aller Stufen bis zur jetzigen (Bürgerhaus 1.500, Steinhaus +4.000, Stadtpalais +10.000, Stadthof +25.000), ein laufender Ausbau zählt schon mit.

**Messung** (`messen 30 20`, Mensch, gemessen auf main `2cd3222` + PR #85; Reinvermögen Ø am Ende, **jetzt mit Hauswert**, Stand von Haus Eisenbart am Ende):

| KI-Charakter | Eisenbart | Eichwald | Kieselbach | Eisenbart Bürgermeister | Eisenbart Stand |
|---|---|---|---|---|---|
| ausgewogen, main | 127.631 | 98.916 | 107.109 | 16/20 | 20 Freiherr |
| ausgewogen, jetzt | 174.720 | 106.067 | 144.125 | 16/20 | 19 Freiherr, 1 Reichsgraf |
| wagemutig, main | 80.665 | 47.197 | 63.970 | 18/20 | 16 Edler, 3 Freiherr, 1 erloschen |
| wagemutig, jetzt | 88.710 | 60.686 | 72.340 | 14/20 | 15 Freiherr, 5 Edler |

Ein Freiherr hat 40.500 Gulden Hauswert. Ohne ihn liegt Eisenbart (ausgewogen) bei etwa 134.000 Bargeld, also etwas über main: Die KI baut das Haus früher, weil sie nicht mehr auf Schwelle + Ausbau warten muss. Größte Wirkung bei den wagemutigen Häusern: 15 statt 3 werden Freiherr – bisher fraß der Bau ihr Reinvermögen auf, und sie blieben beim Edlen hängen. Ein Haus erreicht wieder den Reichsgrafen.

## Leerstand, Bauzonen und Neubau (PR #103)

**Regel:** Abschnitt `bauen` (Datenversion 34). Leerstand kaufen = max(0, 0,5 × Hauswert + 0,2 × Hauswert − Hauswert des eigenen Hauses), Sanierung 240 Min.; abreißen = 0,5 × Hauswert + max(100, 0,1 × Hauswert), 240 Min. Neues Wohnhaus = max(0, Hauswert der Zielstufe − Hauswert des alten), 1.020 Min. (Fachwerk-, Bürgerhaus) bzw. 2.040 Min. (ab Steinhaus). Neue Werkstatt = Kaufpreis der günstigsten freien Werkstatt der Art (3.500), 1.020 Min. ohne Löhne und Unterhalt. Hauswert = Ausbaupreise bis zur Stufe (Bürgerhaus 1.500, Steinhaus 5.500, Stadtpalais 15.500, Stadthof 40.500).

Was es bringt: Ein Patrizier im Steinhaus kauft ein leeres Stadtpalais für 0,7 × 15.500 − 5.500 = 5.350 Gulden statt 10.000 für den Ausbau, und sein Reinvermögen steigt um 0,3 × 15.500 = 4.650 – ein Schnäppchen, das es nur gibt, wenn ein Haus untergeht. Abriss lohnt nur für den Platz: Er kostet 60 % des Hauswerts (mindestens 100) und bringt nichts zurück.

**Messung** (`messen 30 20`, Mensch, gemessen auf main `38dd23b` + PR #103): Die KI-Häuser kaufen noch keinen Leerstand und bauen nicht; die Messung hat keine Karte, wirken kann also nur „Betriebe toter Häuser werden frei“. **Ausgewogen:** zeichengleich mit main (Eisenbart 170.059, Eichwald 96.175, Kieselbach 138.788, Bürgermeister 16/20). Kieselbach erlischt in einer von 20 Partien; seine Werkstätten stehen danach zum Verkauf, die Zahlen der anderen Häuser bleiben gleich – gekauft hat sie in dieser Partie niemand. Einziger Unterschied in der Ausgabe: Die Zeile „erlernte Berufe“ zählt nun „Kieselbach → Steinmetz 1×“, weil die Messung erlernte Berufe an den eigenen Betrieben abliest und das erloschene Haus keine mehr hat. **Wagemutig:** zeichengleich (kein Haus geht unter). Die Wirkung zeigt sich erst, wenn Häuser häufiger untergehen oder die KI Leerstand kauft (offener Punkt bei Spiel-KI).

## Abstimmen des Spielers im Rat (PR #111)

**Regel:** Ein Haus im Rat, das keine KI ist, legt seine Stimme bei Wahlen, zum Statut und zum Stadtglauben vorab fest (keine AP). Ohne Stimme gilt wie bisher: Bei Wahlen stimmt es für den bisherigen Inhaber, bei Anträgen enthält es sich. Keine neuen Werte in `wirtschaft.json`.

Was es bringt: Eine Stimme kippt knappe Fälle. Bei einer Wahl mit 5 Wählern macht sie aus 2 zu 3 ein 3 zu 2. Bei einem Antrag mit Gleichstand ohne den Spieler (der Bürgermeister dafür) kippt ein Nein den Antrag (3 zu 4 statt 3 zu 3).

**Messung** (`messen 30 20`, Mensch, ausgewogen, gemessen auf main `2f64149` + PR #111; Kern und Daten gleich main `5296754`): **zeichengleich** mit main (Eisenbart 170.396, Eichwald 97.581, Kieselbach 138.144, Bürgermeister 16/20). In der Messung legt der Spieler keine Stimme fest, also gilt überall die Vorgabe wie bisher.

## Werkstatt wie in Gilde 1 (PR #152)

**Regel:** Abschnitt `werkstatt` (Datenversion 36). Jeder Arbeiter hat eine eigene Ware, eine Werkstatt stellt mehrere Waren zugleich her. Lohnstufen knapp/üblich/gut = Lohn × 0,8 / 1 / 1,25, Laune-Ziel 25 / 50 / 75; die Laune läuft 3 Punkte je Arbeitsstunde aufs Ziel, Tempo = 1 + 0,2 × (Laune − 50) / 50. Prämie 30 Gulden je Arbeiter, +20 aufs Ziel für einen Spieltag. Unfall je Arbeiter und Jahr: Schmied 5 %, Steinmetz und Tischler 4 %, Alchimist und Parfumeur 3 %, Wirt und Prediger 2 %; Ausfall für den Rest des Tages (bis zum Jahreswechsel) mit Lohn, Lederschürzen halbieren die Gefahr. Einrichtung des Schmieds: Werkzeug −10 % Zeit (300), Meisterwerkzeug nochmals −10 % (800, ab Stufe 2), Blasebalg −10 % für Eisenwaren (350), Regale +20 Lager (200), Löschfass Feuer ×0,5 (100), Verstärkte Eichentür Diebstahl ×0,5 (300; seit PR #177: 150), Lederschürzen (80).

Was es bringt (Gießerei, 2 Gesellen, Silberring ≈ 48 Gulden Spanne je Stück, 14,4 Stück je Geselle und Jahr ≈ 690 Gulden):
- **Guter Lohn** kostet 2 × 55 = 110 Gulden mehr, Laune 75 bringt +10 % Tempo ≈ 140 Gulden – lohnt knapp, bei teuren Waren (Goldkette, Prunkschwert) deutlich. **Knapper Lohn** spart 88 Gulden, kostet −10 % Tempo ≈ 140 und droht nach einem Unfall mit Kündigung.
- **Gutes Werkzeug** (300) bringt +11 % Stück ≈ 150 Gulden im Jahr – nach zwei Jahren bezahlt. Meisterwerkzeug in der Schmiede (3 Plätze, teurere Waren) ähnlich nach zwei bis drei Jahren.
- **Unfälle:** Gewürfelt wird am Ende jeder der 12 Arbeitsstunden; wer verunglückt, verliert im Mittel 5,5 von 12 Stunden. Je Schmied-Arbeiter fehlen so 5 % × 0,46 ≈ 2,3 % eines Arbeitsjahres (≈ 16 Gulden beim Silberring); Lederschürzen (80) holen die Hälfte zurück – sie lohnen erst nach Jahren oder bei teuren Waren.

**Messung** (`messen 30 20`, Mensch, ausgewogen, gemessen auf main `3e206cd` + PR #152; die KI-Häuser zahlen üblichen Lohn und kaufen keine Einrichtung, nur die Unfälle wirken):

| Haus | vorher (main) | nachher | Änderung |
|---|---|---|---|
| Eisenbart (Schmied, von der KI geführt) | 163.070 | 161.736 | −0,8 % |
| Eichwald (Tischler) | 97.608 | 96.795 | −0,8 % |
| Kieselbach (Steinmetz) | 141.735 | 143.128 | +1,0 % |

Bürgermeister 18/20 → 16/20 (im Schnitt ab Jahr 14,2 → 13,4), Stand am Ende Freiherr 57 / Edler 3 → Freiherr 48 / Edler 11 / Reichsgraf 1, gekaufte Betriebe 168 → 164, kein Bankrott. Die Verschiebung liegt bei ±1 % – innerhalb der Streuung zwischen den Startwerten; erwartet war etwa −1 bis −2 % (Leistungsverlust Gefahr × 0,46). Die Referenztests der Gießerei (ein Startwert, 20 Jahre) bleiben in ihrer Toleranz: 848 → 822, 649 → 633. Nur der Vergleich der beiden Gießereien im Konkurrenztest bekommt ±8 % statt ±5 %, weil Unfälle die beiden zufällig verschieden oft treffen.

## Einrichtung des Tischlers (PR #154)

**Regel:** `werkstatt.einrichtung.Tischler` (Datenversion 37), gleiche Stücke und Preise wie beim Schmied, statt des Blasebalgs **Leimofen und Zwingen** (350): −10 % Zeit für Truhe, Schrank, Prunktruhe und Armbrust (nicht für Holzzapfen, Schemel, Gehstock). Mit gutem Werkzeug braucht eine Truhe 75 × 0,81 ≈ 61 statt 75 Minuten, ein Geselle schafft in 6 Stunden 5 statt 4. Das Holzgestell (`Regale`) gibt 60 statt 40 Lager je Ware. Gilt in Tischlerei, Drechslerei und Sägewerk.

**Keine Messung:** Die KI-Häuser kaufen keine Einrichtung, in `messen` ändert sich nichts.

## Einrichtung des Steinmetzen (PR #157)

**Regel:** `werkstatt.einrichtung.Steinmetz` (Datenversion 38), gleiche Stücke und Preise wie beim Schmied, statt des Blasebalgs der **Flaschenzug** am Dreibein (350): −10 % Zeit für Mühlstein, Säule, Taufbecken und Grabmal (nicht für Schleifziegel, Grabstein, Steinfigur). Mit gutem Werkzeug braucht ein Mühlstein 60 × 0,81 ≈ 49 statt 60 Minuten, ein Geselle schafft in 6 Stunden 7 statt 6. Das Steingestell (`Regale`) gibt 60 statt 40 Lager je Ware. Gilt in Maurerei, Steinschneiderei und Steinmetzhütte, nicht im Steinbruch.

**Keine Messung:** Die KI-Häuser kaufen keine Einrichtung, in `messen` ändert sich nichts.

## Einrichtung des Alchimisten (PR #160)

**Regel:** `werkstatt.einrichtung.Alchimist` (Datenversion 39), gleiche Stücke und Preise wie beim Schmied, statt des Blasebalgs der **kupferne Destillierhelm** (350): −10 % Zeit für Kräuterschnaps, Rosenwasser, Gegengift und Theriak (nicht für Farbe, Heilsalbe, Zinnober). Mit gutem Werkzeug und Destillierhelm braucht ein Kräuterschnaps 15 × 0,81 ≈ 12 statt 15 Minuten, ein Geselle schafft in 6 Stunden 29 statt 24. Die Kräuterregale (`Regale`) geben 60 statt 40 Lager je Ware, die Lederhandschuhe (`Handschuhe`, 80) halbieren die Unfälle wie die Schürzen der anderen Werkstätten (Gefahr des Alchimisten 3 % → 1,5 % je Arbeiter und Jahr). Gilt in Tinkturei, Kräuterladen und Alchimistenstube, nicht im Kräutergarten.

**Keine Messung:** Die KI-Häuser kaufen keine Einrichtung, in `messen` ändert sich nichts.

## Einrichtung des Parfumeurs (PR #165)

**Regel:** `werkstatt.einrichtung.Parfumeur` (Datenversion 41), gleiche Stücke und Preise wie beim Alchimisten, statt des Destillierhelms die **venezianischen Glasflakons** (350): −10 % Zeit für Moschusduft, Fechterduft und Heiligenduft (nicht für Politur, Blume der Zwietracht, Giftdolch, Schattendolch). Mit gutem Werkzeug und Glasflakons braucht ein Moschusduft 70 × 0,81 ≈ 57 statt 70 Minuten, ein Geselle schafft in 6 Stunden 6 statt 5. Die Flakonregale (`Regale`) geben 60 statt 40 Lager je Ware, die Lederhandschuhe (`Handschuhe`, 80) halbieren die Unfälle (Gefahr des Parfumeurs 3 % → 1,5 % je Arbeiter und Jahr). Gilt in Siederei, Duftwerkstatt und Parfumerie, nicht im Duftgarten.

**Keine Messung:** Die KI-Häuser kaufen keine Einrichtung, in `messen` ändert sich nichts.

## Einrichtung und Gäste des Wirts (PR #166)

**Regel:** `werkstatt.einrichtung.Wirt` (Datenversion 42), gleiche Stücke und Preise wie beim Parfumeur, statt der Glasflakons die **kupferne Braupfanne** (350): −10 % Zeit für Dünnbier, Starkbier und Festbier (nicht für Weingeist, Körnermahlzeit, Kräuterlikör, Schädelbrand). Mit gutem Werkzeug und Braupfanne braucht ein Festbier 80 × 0,81 ≈ 65 statt 80 Minuten. Die Fassregale (`Regale`) geben 60 statt 40 Lager je Ware, die Lederhandschuhe (`Handschuhe`, 80) halbieren die Unfälle (Gefahr des Wirts 2 % → 1 % je Arbeiter und Jahr). Gilt in Schänke, Wirtshaus und Gasthaus, nicht auf dem Bauernhof. Dazu kommt eine lesende Abfrage, wie viele Gäste gerade in einer Schänke sitzen (`Gastwirtschaft.GaesteJetzt`); sie ändert am Gästesystem nichts.

**Messung** (`messen 30 20`, Mensch, ausgewogen, gemessen auf main `f859c9f` + PR #166): **zeichengleich** mit main (Eisenbart Ø 129.647, Eichwald 88.479, Kieselbach 127.439, Bürgermeister 18/20). Die KI-Häuser kaufen keine Einrichtung, und die Abfrage liest nur.

**Arbeitszeit im Wirtshaus 8–22 Uhr** (Datenversion 43, Wunsch des Nutzers): `betriebsarten.<Art>.arbeitsminuten` = 840 für Schänke, Wirtshaus und Gasthaus (sonst `allgemein.arbeitsminuten` = 720). Herstellung ×14/12, Lohn je Stunde gleich (×14/12), Unfälle je Stunde gleich. Je Arbeitskraft ist der Gewinn damit genau 14/12 des bisherigen (Leistung und Lohn wachsen gleich, Risiko 0); der Gästeausschank bleibt, wie er war.

| Betrieb (Startpreise, voll belegt, `ErwarteterJahresgewinn`) | vorher | nachher | Vergleich (bester anderer Beruf derselben Stufe) |
|---|---|---|---|
| Schänke (Stufe 1) | 1.092 | 1.287 | Tinkturei, Siederei 1.221 |
| Wirtshaus (Stufe 2) | 2.312 | 2.717 | Steinschneiderei 2.499 |
| Gasthaus (Stufe 3) | 3.428 | 4.029 | Goldschmiede 4.081 |

Der Wirt rückt damit vom unteren Mittelfeld an die Spitze, ohne davonzuziehen.

**Messung** (gemessen auf main `f859c9f` + Funktions-Branch `f78f1e1` + diese Änderung): `messen 30 20` **zeichengleich** (in der Standardkarte baut kein Haus eine Schänke; die KI pachtet als Wirt nur den Bauernhof). `messen 30 20 greybox` (dort bauen die KI-Häuser Werkstätten und kommen bis zum Gasthaus, Schädelbrand 15 → 17 bei Eisenbart): Eisenbart Ø 156.891 → 162.279 (+3,4 %), Eichwald 100.413 → 102.862 (+2,4 %, ohne Wirt), Kieselbach 149.875 → 155.313 (+3,6 %; Gewinn im letzten Jahr 10.242 → 12.333), Bürgermeister 17/20 wie vorher, Stand am Ende Edler 1, Freiherr 59 → Edler 2, Freiherr 54, Reichsgraf 4 (bei Eisenbart als Spieler 2 von 20 Partien Reichsgraf). Die Unterschiede liegen nahe am Rauschen (andere Zufallsfolge, weil die Wirtshäuser abends weiter würfeln); kein Haus zieht davon, bankrott 0.

## Einrichtung und Gläubige des Predigers (PR #167)

**Regel:** `werkstatt.einrichtung.Prediger` (Datenversion 44), gleiche Stücke und Preise wie beim Wirt, statt der Braupfanne **Gänsekiele und Lapislazuli** (350): −10 % Zeit für Lehrschrift, Psalter und Stundenbuch (nicht für Papier, Kerze, Hetzschrift, Reliquiar). Mit gutem Werkzeug und Gänsekielen braucht ein Stundenbuch 100 × 0,81 = 81 statt 100 Minuten, mit Meisterwerkzeug (ab dem Dom) 72,9. Die Bücherregale (`Regale`) geben 60 statt 40 Lager je Ware, die Lederhandschuhe (`Handschuhe`, 80) halbieren die Unfälle (Gefahr des Predigers 2 % → 1 % je Arbeiter und Jahr). Gilt in Kirche, Dom und Kathedrale, nicht auf dem Klosterhof. Damit hat jeder Beruf mit Werkstatt Einrichtung. Dazu kommt eine lesende Abfrage, wie viele Gläubige gerade in einer Kirche sind (`Kirchenwesen.GlaeubigeJetzt`, dazu `MesseLaeuft`, `BeichteJetzt`); sie ändert an Messe und Kollekte nichts.

**Messung** (`messen 30 20`, Mensch, ausgewogen, gemessen auf main `f04ee7a` + Funktions-Branch `e7bec62` + diese Änderung): **zeichengleich** mit main (Eisenbart Ø 129.647, Eichwald 88.479, Kieselbach 127.439, Bürgermeister 18/20), obwohl die KI-Häuser in 17 von 60 Fällen Prediger werden: Sie kaufen keine Einrichtung, und die Abfrage liest nur (ohne den Messefaktor der Bürger-KI, der bei jedem Aufruf mitlernt).

## Einrichtung und Anwesenheit des Diebs (PR #171)

**Regel:** `werkstatt.einrichtung.Dieb` (Datenversion 45), Preise wie bei den Werkstätten. Der Dieb stellt nichts her, seine Stücke wirken auf die Gaunerei, und zwar aus dem Versteck (bester Diebesbetrieb mit Leuten):

| Stück (Kennung) | Preis | Wirkung |
|---|---|---|
| Dietriche (`Werkzeug1`) | 300 | Einbruchchance +0,10 absolut, wie `dieb.einbruch.chanceBonus`: (0,7 + 0,1 + 0,1) × Wächter 0,5 × Patrouille × verstärkte Eichentür des Ziels, Deckel 95 %. Ohne Wächter 0,8 → 0,9, mit Wächter 0,4 → 0,45 |
| Meisterdietriche (`Werkzeug2`, ab Unterschlupf, braucht Dietriche) | 800 | nochmals +0,10: ohne Wächter 0,95 (Deckel, statt 1,0), mit Wächter 0,5 |
| Verkleidungstruhe (`Verkleidung`) | 350 | Fangchance der Taschendiebe × 0,75 (Schmugglerloch 1,2 % → 0,9 % je Diebesstunde; seit Datenversion 75 0,9 % → 0,675 %) |
| Hehlerkammer (`Regale`) | 200 | Lager +20 je Ware (60 statt 40): mehr Einbruchsbeute bleibt im eigenen Lager statt beim Hehler (50 % des Preises) |
| Löschfass, Verstärkte Eichentür | 100, 300 (seit PR #177: 150) | wie bei den Werkstätten: Feuer bzw. Diebstahl und Einbruch halb so oft |
| Lederhandschuhe (`Handschuhe`) | 80 | Spuren × 0,75: Zeugen der eigenen Aufträge (Einbruch 25 % × 0,75 × 0,75 ≈ 14 % statt 18,75 %), Beweise beim Auskundschaften (40 % → 30 % je Tat) und bei der Razzia gegen das Haus. Unfälle hat der Dieb nicht. |

Absolut statt ×1,1, weil der Bonus der eigenen Leute (`chanceBonus`) schon so rechnet; „+10 %“ heißt im ganzen Diebeswesen zehn Prozentpunkte. Die Meisterdietriche lohnen sich deshalb vor allem gegen Häuser mit Wächter oder verstärkter Eichentür. Dazu eine lesende Abfrage, wer gerade daheim, am Markt oder auf Auftrag ist (`Diebeswesen.AnwesenheitJetzt`), nur fürs Bild: Die Beute rechnet weiter mit allen Arbeitern.

**Messung** (`messen 30 20` und `messen 30 20 greybox`, gemessen auf main `08eb15e` + Branch `0d823f8`): beide Ausgaben **zeichengleich** mit main (Eisenbart Ø 129.647 bzw. 162.279, Bürgermeister 18/20 bzw. 17/20). Ohne gekaufte Einrichtung sind die neuen Faktoren genau 1 bzw. der Bonus 0, die Abfrage würfelt nicht. Die KI kauft keine Einrichtung (und lernt den Dieb nur wagemutig, in den Messungen also nie).

## Einrichtung und Anwesenheit des Gardisten (PR #173)

**Regel:** `werkstatt.einrichtung.Gardist` (Datenversion 46), Preise wie bei den Werkstätten, für Wachhaus, Stadtwache und Garnison (nicht den Wachturm). Die Wache stellt nichts her, ihre Stücke wirken auf die Wache:

| Stück (Kennung) | Preis | Wirkung |
|---|---|---|
| Hellebarden (`Werkzeug1`) | 300 | Razzia-Chance je Tat +0,10 absolut, wie `wache.razzia.chanceJeStufe`; es zählt die Wachstube (beste eigene). Wachhaus 0,5 → 0,6, Stadtwache 0,6 → 0,7, Garnison 0,7 → 0,8 |
| Armbrüste (`Werkzeug2`, ab Stadtwache, braucht Hellebarden) | 800 | nochmals +0,10: mit beiden Stadtwache 0,8, Garnison 0,9; Deckel 95 % |
| Wachhunde (`Hunde`) | 350 | Die Leute des Hauses zählen × 1,25 im Schutz der Streife: 4 Gesellen 10 % → 12,5 % weniger Erfolg nächtlicher Taten in der Stadt, Zeugen +5 % → +6,25 %. Der Deckel `patrouille.hoechstens` (40 %) gilt danach |
| Kettenhemden (`Kettenhemd`) | 350 | Überfälle (Banden und Hinterhalte) auf Karren mit dem Geleit der Wache gelingen × 0,8: mit der Eskorte „Stadtwache“ (Schutz 0,8) Bande der Stärke 1,0 20 % → 16 %. Es zählt die Wachstube, die das Geleit stellt |
| Waffenkammer (`Regale`) | 200 | Lohn der eigenen Wachleute × 0,9 (eigene Ausrüstung, kein Ausrüstungsgeld): 4 Gesellen 880 → 792 Gulden im Jahr; der Sold der Stadt bleibt. Zuerst als „Lager +20“ geplant, aber die Wache lagert nichts |
| Löschfass, Verstärkte Eichentür | 100, 300 (seit PR #177: 150) | wie bei den Werkstätten: Feuer bzw. Diebstahl und Einbruch im Wachhaus halb so oft |

Razzia absolut statt × 1,1, weil die Razzia je Stufe schon so rechnet. Kettenhemden auf den Erfolg der Räuber statt auf den Schutz: Schutz × 1,2 wäre 0,96 und läge am Deckel 95 %, Überfälle gelängen dann 75 % statt 20 % seltener. Dazu lesende Abfragen, wer gerade auf Streife, im Geleit oder daheim ist (`Wachwesen.AnwesenheitJetzt`), und wer in der Arrestzelle sitzt (`Gefangene`, die Taschendiebe des Jahres mit Beweis beim Haus) – nur fürs Bild: Der Schutz der Streife rechnet weiter mit allen Arbeitern.

**Messung** (`messen 30 20` und `messen 30 20 greybox`, gemessen auf main `1b3cb20` + Branch `b45018a`, mit der Waffenkammer nochmals auf `061c98c`): beide Ausgaben **zeichengleich** mit main (Eisenbart Ø 129.647 bzw. 162.279, Bürgermeister 18/20 bzw. 17/20). Ohne gekaufte Einrichtung sind die neuen Faktoren genau 1 bzw. der Bonus 0, die Abfragen würfeln nicht. Die KI kauft keine Einrichtung.

## Einrichtung und Kunden des Geldleihers (PR #175)

**Regel:** `werkstatt.einrichtung.Geldleiher` (Datenversion 47), Preise wie bei den Werkstätten, für Wechselstube, Geldleihe und Bankhaus. Der Geldleiher stellt nichts her, seine Stücke wirken auf das Bankgeschäft dieses Betriebs:

| Stück (Kennung) | Preis | Wirkung |
|---|---|---|
| Rechenbretter (`Werkzeug1`) | 300 | Rahmen je Schreiber × 1,1: Wechselstube mit 2 Gesellen 4.000 → 4.400 Gulden betreute Kasse, Stadtzinsen 480 → 528 im Jahr (volle Kasse) |
| Hauptbücher (`Werkzeug2`, ab Geldleihe, braucht Rechenbretter) | 800 (seit PR #177: 350) | nochmals × 1,1, zusammen × 1,21: Geldleihe 2.500 → 3.025 je Schreiber, Bankhaus 3.000 → 3.630 (4 Gesellen 12.000 → 14.520, Zins 1.440 → 1.742) |
| Goldwaage (`Goldwaage`) | 350 | Wechselgebühr dieses Betriebs × 1,1 (nach dem Deckel der Stadt, anderen Geldleihern geht nichts verloren): je Geselle etwa +66 Gulden im Jahr vor Steuer (Markt wie zum Start) |
| Pfandkammer (`Pfandkammer`) | 350 (seit PR #177: 150, Verlust × 0,5 – Stadtkunden 10 % → 5 %, das Pfand bringt 50 % zurück) | Verlust bei Ausfall × 0,75: Stadtkunden 10 % → 7,5 % der Kasse (erwartet bei 4.000 Kasse 80 → 60 im Jahr); geht ein Haus mit Kredit aus dem Spiel, bringt das Pfand 25 % des Rests zurück (2.000 Rest: 2.000 → 1.500 Verlust) |
| Kassenschrank (`Kassenschrank`) | 200 | Kredite an Häuser bis × 1,25 (`kredit.hoechstJeStufe` nach der Stufe des Kontors): Wechselstube 3.000 → 3.750, Geldleihe 6.000 → 7.500, Bankhaus 12.000 → 15.000. Es zählt der beste Kassenschrank des Hauses (wie die Pfandkammer). Entscheidung des Nutzers statt „Diebstahl aus der Kasse halbiert“ – den gibt es nicht |
| Löschfass, Verstärkte Eichentür | 100, 300 (seit PR #177: 150) | wie bei den Werkstätten |

Rechenbretter und Hauptbücher multipliziert wie Werkzeug und Meisterwerkzeug der Werkstätten (1,21 statt 1,2). Dazu lesende Abfragen für den Raum: Kunden (`Bankwesen.KundenJetzt`: Kaufleute am Wechseltisch nach Marktumsatz und Tageszeit, Bürger am Schalter nach der genutzten Kasse, ab dem Bankhaus Kreditnehmer und Patrizier im Empfang) und was die Schreiber tun (`SchreiberJetzt`) – nur fürs Bild, Zins und Wechsel rechnen unverändert.

**Messung** (`messen 30 20` und `messen 30 20 greybox`, gemessen auf main `f2d7d60` + Branch `ee2174b`, mit dem Kassenschrank als Kreditfaktor nochmals auf `b7c9cd3`): beide Ausgaben **zeichengleich** mit main (Eisenbart Ø 129.647 bzw. 162.279, Bürgermeister 18/20 bzw. 17/20). Ohne gekaufte Einrichtung sind die neuen Faktoren genau 1, die Abfragen würfeln nicht. Die KI kauft keine Einrichtung.

## Keine Werkstätten zum Kauf in der Stadt (PR #162)

**Regel:** Datenversion 40. Unter `liegenschaften` stehen nur noch die neun Umlandbetriebe zur Pacht; die zehn Werkstätten der Stadt (Gießerei an der Südgasse … Wechselstube am Markt) sind gestrichen. Neue Werkstätten entstehen durch Bauen, frei werden welche durch Verkauf oder Untergang eines Hauses. Der Preis der Stufe 1 steht jetzt als `kaufpreis` an der Betriebsart (3.500, Schmugglerloch 3.000) – unverändert gegenüber den gestrichenen Liegenschaften, also gleicher Neubaupreis und gleicher Wert beim Verkauf.

**Messung** (gemessen auf main `3086bda` + PR #162, 30 Jahre, 20 Startwerte, Spieler Mensch passiv, KI ausgewogen; Vermögen Ø am Ende):

| Haus | ohne Karte vorher | ohne Karte nachher | Greybox vorher | Greybox nachher |
|---|---|---|---|---|
| Eisenbart (Schmied, von der KI geführt) | 161.736 | 129.647 (−20 %) | 161.916 | 156.555 (−3 %) |
| Eichwald (Tischler) | 96.795 | 88.479 (−9 %) | 96.186 | 111.613 (+16 %) |
| Kieselbach (Steinmetz) | 143.128 | 127.439 (−11 %) | 144.285 | 148.035 (+3 %) |
| Betrieb gekauft/gepachtet | 164 | 120 | 164 | 119 (+ 57 Werkstätten neu gebaut) |
| Stand am Ende | Edler 11, Freiherr 48, Reichsgraf 1 | Edler 7, Freiherr 53 | Edler 11, Freiherr 48, Reichsgraf 1 | Edler 17, Freiherr 43 |

- **Greybox** (die Karte des Spiels): Die KI baut die fehlenden Werkstätten neu, statt sie zu kaufen (57 Neubauten statt 45 Käufe). Im Mittel der drei Häuser +3 % – sie bleibt ähnlich, eine Anpassung der KI ist nicht nötig. Eichwald gewinnt am meisten (+16 %, er lernt öfter Parfumeur und Prediger); einzeln untersucht ist das nicht – die Neubauten stehen nah am Markt, und Reihenfolge und Zeitpunkt der Erwerbe verschieben sich. Eisenbart verliert etwas, weil ein Neubau ein Jahr ohne Einnahmen bleibt.
- **Mit den neuen Kernzonen K1–K3** (die frei gewordene Fläche in der Stadt wird Bauland, Entscheidung des Nutzers; gemessen auf main `3086bda` + Funktions-Branch `4c08c0e`, `messen 30 20 greybox`): Eisenbart 156.891 (−3 % gegen vorher), Eichwald 100.413 (+4 %), Kieselbach 149.875 (+4 %), im Mittel +1 %. Gekauft/gepachtet 119, Werkstätten neu gebaut 57, Stadthöfe neu gebaut 60 statt 42 (vorher 56), weil ein Stadthof nun auch in Kernlage Platz findet. Stand am Ende Edler 1, Freiherr 59 (vorher Edler 11, Freiherr 48, Reichsgraf 1): Mehr Häuser kommen zum Freiherrn, keins mehr zum Reichsgrafen. Bürgermeister 17/20. Das ist der Stand, mit dem PR #162 gemergt wird.
- **Kartenformat 2 und Gebäudekatalog** (PR #163; gemessen auf main `ac32342` + Funktions-Branch `824ceb2` mit der Karte aus dem Werkzeug, `messen 30 20 greybox`): Ausgabe zeichengleich mit main – Eisenbart 156.891, Eichwald 100.413, Kieselbach 149.875. Die verschobenen Gebäude (Steinbruch am Felsenhang 1,5 m, Kulisse 0,5 m), die Rathausgasse und die geknickten Wege berühren keine Bauzone und keine Stelle, an der die KI baut; Fahrzeiten rechnet der Kern noch nicht aus den Weglängen.
- **Ohne Karte** (`messen 30 20`): Hier wird nicht gebaut, die KI kann nur noch Umland pachten oder freie Werkstätten toter Häuser kaufen. Deshalb −9 bis −20 %. Das Spiel startet immer mit der Greybox-Karte; die Messung ohne Karte zeigt nur, wie viel der Werkstattkauf vorher ausgemacht hat.

## Steigung bremst Karren (PR #179)

**Regel:** Datenversion 50, neuer Abschnitt `logistik.steigung` = abProzent 6, zuschlagJeProzent 0,05, hoechstensFaktor 3. Hat die Karte Gelände (Kartenwerkstatt, Schritt 5b), fährt ein Karren über die Karrenstraßen den kürzesten Weg vom Platz seines Betriebs zum Markt (`Karrennetz`, einmal je Betrieb gerechnet). Jedes Stück dauert bergauf ab 6 % Steigung je Prozentpunkt darüber 5 % länger (10 % → ×1,2, 20 % → ×1,7, höchstens ×3); bergab und eben wie bisher. Die feste Fahrzeit (Werkstatt 30, Umland 120 Minuten) wird mit dem Mittel über die Strecke (nach Länge gewichtet) malgenommen, auf ganze Minuten – für den Hin- und den Rückweg getrennt. Eine flache Karte, ein Betrieb ohne Platz oder ohne Weg zum Markt fährt genau die feste Zeit. Nichts davon steht im Spielstand (es folgt aus Karte und Daten).

**Messung:** Greybox und Messstadt bleiben flach – `messen 30 20` und `messen 30 20 greybox` (gemessen auf main `ce6d05f` + Branch `phase5/kartenwerkstatt-5b-kern`) sind vorher und nachher zeichengleich: ohne Karte Eisenbart 165.223, Eichwald 118.112, Kieselbach 158.764; Greybox 179.507, 166.212, 185.639. In der Probestadt liegen Stadt und Hauptstraße flach (Fahrzeiten unverändert); ein Test hebt den Markt auf einen Hügel von 6 m und prüft, dass die Werkstatt im Westen bergauf länger und bergab gleich lang fährt.

## Furten und Fähren halten Karren auf (PR #180)

**Regel:** Datenversion 51, neuer Abschnitt `logistik.wasser` = furtMinuten 5, faehreMinuten 30. Seit der Kartenwerkstatt, Schritt 5c, hat eine Karte Flüsse, Seen und Fähren. Der Weg eines Karrens zum Markt (`Karrennetz`, wie bei der Steigung einmal je Betrieb) läuft über Brücken wie über jede Straße; führt er durch eine Furt (ein Fluss flacher als 0,5 m quert eine Karrenstraße), dauert die Fahrt 5 Minuten länger, setzt er mit einer Fähre über, 30 Minuten (Warten und Überfahrt) – je Furt bzw. Fähre einmal, hin und zurück getrennt, zur festen Fahrzeit (mit dem Faktor der Steigung) dazu. Für die Wahl des Weges zählt ein Meter Furt wie 10 m Straße und eine Fähre wie 300 m Umweg: Eine Brücke in der Nähe gewinnt. Straßen durch einen See sind gesperrt. Karten ohne Furt und Fähre bleiben genau, wie sie waren. Nichts davon steht im Spielstand.

**Messung:** Greybox und Messstadt haben kein Wasser – `messen 30 20` und `messen 30 20 greybox` (gemessen auf main `66b4b35` + Branch `phase5/kartenwerkstatt-5c-kern`) sind vorher und nachher zeichengleich: ohne Karte Eisenbart 165.223, Eichwald 118.112, Kieselbach 158.764; Greybox 179.507, 166.212, 185.639. In der Probestadt liegt kein Wasser auf den Wegen der Betriebe zum Markt (Fahrzeiten unverändert); ein Test legt einen Bach über die Hauptstraße: Furt → feste Zeit + 5 Minuten hin und zurück, als Brücke (1 m tief) keine Änderung.

## Wegbelag (PR #182)

**Regel:** Datenversion 52, neuer Abschnitt `wegebau` (Tempo Trampelpfad 0,70, Fahrweg 0,85, Kies 0,95, Pflaster 1,00; Bezug Fahrweg; Stücke zu 5 m; Austritt (Verkehr − 5) ÷ 50 je Jahr, +0,5 / −0,2; Grundverkehr Land und Haupt 40; Fußverkehr aus Gebäuden bis 40 m; Verfall Kies 5 %, Pflaster 3 % je Jahr, unter 25 % eine Stufe zurück; Kies 6, Pflaster 15 Gulden je Meter; Wegekasse 600 im Jahr, höchstens 3.000, Rat pflastert höchstens 100 m im Jahr an Hauptstraßen und Markt), dazu `ki.wegebau` (5 Jahre, 1,5 Gulden je gesparter Karrenminute, höchstens 100 m) und 2 AP für `WegPflasterBeantragen`. Die feste Fahrzeit gilt für Fahrwege; jedes Stück dauert Bezugstempo ÷ Tempo so lang (Pflaster × 0,85, Kies × 0,89, Trampelpfad × 1,21), zusammen mit der Steigung nach Länge gemittelt. Karten ohne Angabe sind auf allen Karrenstraßen Fahrweg: Am Start fährt jeder Karren genau die feste Zeit. Belag, Bauaufträge, Wegekasse und Antrag stehen im Spielstand (`WegebauStand`); alte Stände beginnen mit dem Belag der Karte, alte Daten (ohne `wegebau`) spielen ohne Belag.

**Messung** (gemessen auf main `a8addac` + Funktions-Branch `phase5/kartenwerkstatt-5d` mit Kern `0e08cf3`): `messen 30 20` (ohne Karte) ist zeichengleich (Eisenbart 165.223, Eichwald 118.112, Kieselbach 158.764). `messen 30 20 greybox` ändert sich, weil Stadt und KI im Lauf der Jahre ausbauen – am Ende im Mittel je Partie 372 m Pflaster, 478 m Kies, 522 m Fahrweg, 60 m Trampelpfad; die KI-Häuser bauen 618-mal in 20 Partien (etwa alle drei Jahre je Haus einen Abschnitt bis 100 m):

| Greybox, Ø Vermögen nach 30 Jahren | vorher | mit Belag |
|---|---|---|
| Eisenbart (Spieler passiv, KI) | 179.507 | 187.691 (+4,6 %) |
| Eichwald | 166.212 | 164.660 (−0,9 %) |
| Kieselbach | 185.639 | 186.711 (+0,6 %) |

Stand der KI-Häuser am Ende: vorher Freiherr 34, Reichsgraf 26; mit Belag Edler 1, Freiherr 34, Reichsgraf 25; kein Bankrott. Die schnelleren Fahrten bringen den Werkstätten etwas mehr Marktfenster, die Ausbauten kosten etwa so viel – die Wirkung liegt im Rauschen der Messung. Neu in der Messung: Zeile „Wegbelag am Ende“ und „Weg ausgebaut“ bei den Bauten der KI.

## Schiffshandel (PR #199)

**Regel:** Datenversion 53, neue Abschnitte `schiffshandel` und `ki.schiffe`. Hat die Karte einen Hafen an einem Fluss, kauft ein Haus dort ein Flussschiff (3.000 Gulden, Unterhalt 350 im Jahr, 4 Laderäume × 30 Stück) und schickt es mit Auftrag zu einer fernen Stadt am Kartenrand: Hinfracht aus dem Lager eines eigenen Betriebs oder am Markt von Hand gekauft, dort verkaufen, Rückfracht dort kaufen, daheim ins Lager oder auf den Markt. Fahrtzeit Entfernung × 60 Minuten flussab bzw. × 100 flussauf, dazu 20 Minuten Beladen und 30 Liegezeit:

| Ferne Stadt | Richtung | Hin und zurück | Zollstellen | Kauft (Faktor auf den Grundpreis) | Verkauft |
|---|---|---|---|---|---|
| Eisenfurt | flussauf | 242 Min. | 2 | Körnermahlzeit, Kerze, Werkzeug ×1,6; Dünnbier, Starkbier ×1,55 | Eisen, Holz, Bruchstein ×0,75; Granit ×0,8; Silber ×0,85 |
| Weidenmünd | flussab | 290 Min. | 3 | Silberring, Silberkette, Rapier, Rosenwasser, Moschusduft ×1,6; Goldkette, Armbrust, Fechterduft ×1,55 | Gold ×0,85; Jasmin, Wachs, Kräuter ×0,75 |

```
Preis dort, Stadt kauft:     Grundpreis × Faktor × (Menge ÷ (Menge + Druck))^0,5
Preis dort, Stadt verkauft:  Grundpreis × Faktor × ((Menge + Druck) ÷ Menge)^0,5
Druck                        = gehandelte Stück, je Spielstunde × 0,92 (nach einem Jahr ein Viertel)
Zoll je beladener Fahrt      = Zollstellen × 2,5 % × Wert der Ladung zum Marktpreis daheim
Geleit je beladener Fahrt    = Eskorte der Karren × 3 (Normal 30, Schwer 90, Stadtwache 60)
Flusspiraten                 = 5 % je beladener Fahrt; Erfolg = Stärke 1 × (1 − Schutz); Beute = Hälfte jeder Ware
Gewinn einer Fahrt           = Erlös dort − Einkauf + Erlös daheim (nach Steuer) − Einkauf dort − Zoll − Geleit − Risiko
```

Menge (Tiefe des Marktes): Fertigwaren 50, teure 30–40; Rohstoffe 120, Granit, Silber und Gold 72. Die KI kauft zum Jahresende ein Schiff, wenn Gewinn je Jahr der besten Fahrt × 0,5 − Unterhalt den Preis in 4 Jahren einspielt (höchstens eins je Haus), und schickt es stündlich mit dem besten Auftrag los, wenn er mindestens 100 Gulden bringt.

**Rechnung am Start** (Probestadt, Haus mit 10.000 Gulden, ohne Geleit, Werte nach Entscheidung des Nutzers): Am besten fährt man nach Weidenmünd mit je 10 Silberketten, Moschusduft, Rapieren und Silberringen und holt je 30 Jasmin, Wachs, Kräuter und 10 Gold: Einkauf 9.107, Erlös dort 11.187, Einkauf dort 1.752, Erlös daheim 2.274, Zoll 804, Risiko 248 → Gewinn 1.550 in 290 Minuten (mit den ersten Werten 1.338). Eigene Ware aus dem Lager spart den Einkauf von Hand (Händlerspanne und Preisanstieg) und bringt mehr.

**Messung mit den ersten Werten** (Fertigwaren ×1,5/×1,45, Rohstoffe ×0,6–0,7; `messen schiffe 30 20`, Probestadt, 20 Startwerte × 30 Jahre, Spieler passiv, zwei KI-Häuser ausgewogen; dieselben Partien mit und ohne Abschnitt `schiffshandel`; gemessen auf main `5b345a5` + Branch `phase5/hafen-kern` `697a511`):

| | mit Schiffshandel | ohne | Unterschied |
|---|---|---|---|
| Haus Hammerschmid (Spieler, passiv, ohne Schiff) | 56.987 | 47.104 | +21,0 % |
| Haus Ahlbeck (KI) | 303.523 | 238.588 | +27,2 % |
| Haus Brendel (KI) | 294.062 | 220.410 | +33,4 % |

- **Schiffe:** 40 in 20 Partien (jedes KI-Haus eins, das erste im Mittel in Jahr 3,4), 870 Schiffsjahre, 3,32 Fahrten je Schiff und Jahr (Weidenmünd 1.881, Eisenfurt 1.044).
- **Ertrag je Schiff und Jahr nach Unterhalt: 1.266** – ein Umlandbetrieb der KI bringt 1.458, eine Werkstatt 4.429 (Ziel: ein Schiff ≈ ein guter Umlandbetrieb).
- **Flusspiraten:** 252 Angriffe, 110 gelungen (4,4 % der Fahrtstrecken angegriffen).
- **Befund:** Auch der passive Spieler ohne Schiff hat 21 % mehr: Die Rückfracht der KI (Gold, Jasmin, Wachs, Eisen, Granit …) macht Rohstoffe daheim billiger, davon leben alle Werkstätten. Offener Punkt in `kern.md`.
- **Ohne Hafen unverändert:** `messen 30 20` und `messen 30 20 greybox` (alte Greybox ohne Fluss) sind vorher und nachher zeichengleich (main `5b345a5` gegen Branch).

**Greybox mit Fluss und Hafen** (neue Greybox aus PR #199: 400 × 400, Grenzfluss im Süden, Hafen vor dem Südtor; gemessen auf main `5b345a5` + Funktions-Branch `phase5/hafen` `1bb49d6` + Kern `50acea2`):

| Ø Vermögen nach 30 Jahren | alte Greybox (PR #182) | neue Greybox ohne Schiffshandel | neue Greybox mit Schiffshandel (`messen 30 20 greybox`) |
|---|---|---|---|
| Eisenbart (Schmied, Spieler passiv, KI) | 187.691 | 185.904 (−1,0 %) | 245.010 (+31,8 %) |
| Eichwald (Tischler) | 164.660 | 164.483 (−0,1 %) | 189.224 (+15,0 %) |
| Kieselbach (Steinmetz) | 186.711 | 186.262 (−0,2 %) | 181.316 (−2,7 %) |
| Hammerschmid (Spieler, passiv) | – | 52.947 | 62.384 (+17,8 %) |

Die neue Karte allein ändert fast nichts (−1 … 0 %). Mit Schiffshandel: 49 Schiffe in 20 Partien (fast jedes KI-Haus eins, das erste Ø in Jahr 3,4), 3,03 Fahrten je Schiff und Jahr (Weidenmünd 2.261, Eisenfurt 1.111), **Ertrag je Schiff und Jahr nach Unterhalt 508** (Umlandbetrieb 1.365, Werkstatt 4.361) – drei Schiffe teilen sich die fernen Märkte und verkaufen ihre Rückfracht am selben Markt daheim. Flusspiraten: 303 Angriffe, 157 gelungen. Bürgermeister 14/20 (vorher 13/20), Stand der KI am Ende Reichsgraf 38, Freiherr 20, Edler 2 (vorher Reichsgraf 25, Freiherr 34, Edler 1); kein Bankrott. Der Zuwachs der Häuser kommt vor allem von den billigeren Rohstoffen daheim (Schmied +32 %), der Steinmetz verliert, weil Bruchstein und Granit auch per Schiff kommen. Gegenprobe mit tieferen fernen Märkten (Menge × 1,6): Schiff 595 (Greybox) bzw. 1.615 (Probestadt) im Jahr, Häuser bis +41 bzw. +48 % – nicht übernommen. Entscheidung siehe unten.

**Werte nach Entscheidung des Nutzers** („Rohstoffe teurer, Fertigwaren besser bezahlt“, 25.10.2026): Fertigwaren dort +0,1 (×1,6/×1,55), Rohstoffe dort +0,15 (×0,75/×0,8/×0,85, Tabelle oben). Gemessen in zwei Runden auf main `5b345a5` + Funktions-Branch `phase5/hafen` `a8db4bc` + diese Änderung; Runde 1 nur +0,1 auf beides (Rohstoffe ×0,7/×0,75/×0,8), Runde 2 Rohstoffe noch +0,05 (übernommen).

| `messen schiffe 30 20` (Probestadt) | erste Werte | Runde 1 | Runde 2 (übernommen) |
|---|---|---|---|
| Hammerschmid (Spieler, passiv, ohne Schiff; ohne Schiffshandel 47.104) | 56.987 (+21,0 %) | 58.903 (+25,0 %) | 59.227 (+25,7 %) |
| Ahlbeck (KI; ohne 238.588) | 303.523 (+27,2 %) | 323.821 (+35,7 %) | 312.096 (+30,8 %) |
| Brendel (KI; ohne 220.410) | 294.062 (+33,4 %) | 309.470 (+40,4 %) | 302.121 (+37,1 %) |
| Ertrag je Schiff und Jahr nach Unterhalt | 1.266 | 1.549 | **1.478** (Umlandbetrieb 1.491, Werkstatt 4.541) |

| `messen schiffe 30 20 greybox` | erste Werte | Runde 1 | Runde 2 (übernommen) |
|---|---|---|---|
| Hammerschmid (Spieler, passiv; ohne 52.947) | 62.384 (+17,8 %) | 62.799 (+18,6 %) | 63.890 (+20,7 %) |
| Eisenbart (Schmied, KI; ohne 185.904) | 245.010 (+31,8 %) | 256.728 (+38,1 %) | 250.864 (+34,9 %) |
| Eichwald (Tischler; ohne 164.483) | 189.224 (+15,0 %) | 198.608 (+20,7 %) | 183.388 (+11,5 %) |
| Kieselbach (Steinmetz; ohne 186.262) | 181.316 (−2,7 %) | 183.923 (−1,3 %) | 193.086 (+3,7 %) |
| Ertrag je Schiff und Jahr nach Unterhalt | 508 | 549 | **585** (Umlandbetrieb 1.402, Werkstatt 4.470) |

- **Runde 2, Probestadt:** 40 Schiffe in 20 Partien (das erste Ø in Jahr 4,5), 893 Schiffsjahre, 3,25 Fahrten je Schiff und Jahr (Weidenmünd 2.120, Eisenfurt 823); Flusspiraten 235 Angriffe, 91 gelungen. Das Schiff erreicht einen Umlandbetrieb (Ziel erfüllt).
- **Runde 2, Greybox:** 57 Schiffe (vorher 49; das erste Ø in Jahr 4,7), 1.143 Schiffsjahre, 3,00 Fahrten (Weidenmünd 2.467, Eisenfurt 1.011); Flusspiraten 252 Angriffe, 121 gelungen. `messen 30 20 greybox`: Eisenbart Ø 250.864 (wie oben), Bürgermeister 15/20 (vorher 14/20), Stand der KI am Ende Reichsgraf 43, Freiherr 17 (vorher 38/20/Edler 2); kein Bankrott. Drei Schiffe teilen sich die Märkte, das Schiff bleibt dort weit unter einem Umlandbetrieb.
- **Befund:** Die teureren Rohstoffe dort dämpfen die KI-Häuser (Probestadt Runde 1 → 2: −5 Punkte) und helfen dem Steinmetz (weniger billiger Bruchstein und Granit). Den passiven Spieler treffen sie nicht (+25,0 → +25,7 %): Er ist Schmied, und die KI kauft seine Fertigwaren (Silberringe, Rapiere, Silberketten) als Hinfracht am Markt daheim – die besser bezahlten Fertigwaren verstärken das. Das Ziel „passiver Spieler deutlich weniger“ ist mit Preisen der fernen Städte nicht zu erreichen. Entscheidung des Nutzers: so lassen, die Exportnachfrage ist gewollt (Feinschliff in der nächsten Balancing-Runde).

**Schiffsverkehr (Datenversion 69, `schiffshandel.verkehrBeachten`):** Die Rechnung einer Fahrt (Tafel und KI, `Kalkulation.Schiffsfahrt`/`BesteSchiffsfahrt`) zählt die Schiffe, die schon unterwegs sind: Hinfracht und geplante Rückfracht der Schiffe auf dem Weg zur selben Stadt als dort schon verkauft bzw. gekauft, die Rückfracht aller Schiffe, die noch heimkommen (ohne Aufträge ins Lager eines Betriebs), als daheim schon verkauft – `vorher` in `Erloes`, `Kosten` und `Verkaufswert`. Ohne den Schalter (alte Spielstände mit ihren Daten) plant jedes Schiff, als wäre es allein. Anlass und Messung: „Jahreszeiten“, Abschnitt „Wirt in Köln: Kosten und Schiffsverkehr“.

**Hafen ruht (Datenversion 70, `schiffshandel.aktiv: false`; Nutzerentscheidung vom 03.11.2026):** Der Schiffshandel ist aus dem laufenden Spiel genommen, der Code bleibt für ein späteres Add-on. Niemand kauft oder schickt Schiffe (Befehle abgelehnt mit „Der Schiffshandel ruht …“), die KI plant keine (ihre Schiffszüge hängen an `Schiffahrt.IstAktiv`), die fernen Märkte erholen sich nicht mehr (es handelt ja niemand), der Zöllner hat keinen Nutzen, „Hafen erweitern“ wird abgelehnt. Der Hafen bleibt ein zweiter Ort zum Handeln mit dem Markt der Stadt – dieselben Waren, gemeinsamer Vorrat und gemeinsame Preise (`Schiffahrt.HafenMarkt` = `Stadtwirtschaft.Markt`), kein eigener Markt; im ganzen Winter zu (Eisschollen, auch im milden Winter und im Eis; `HafenOffen`, nur mit Abschnitt `jahreszeiten`) – der Marktplatz bleibt offen. Am Rechenweg der Wirtschaft ändert der Hafen als Handelsort nichts: Die Karren fahren weiter zum nächsten Marktplatz. Ohne Angabe gilt `aktiv: true` – alte Spielstände bringen ihre Daten mit und rechnen wie bisher (Test „Schalter an … bitgleich mit dem Kern vor dem Schalter“: drei Jahre Greybox mit Schiff, SHA-256 je Jahr gegen phase5/jahreszeiten `0512c835`). Messung: `messen jahreszeiten … --mit-schiffshandel` rechnet wie vorher, ohne den Schalter wie jetzt; Kurzprobe unten.

**Kurzprobe** (NAS, `messen jahreszeiten 20 4`, Greybox und Köln, je 4 Startwerte, Spieler J20 und Ø KI-Häuser J20; gemessen auf main 6f80481b + phase5/jahreszeiten 0512c835 + dieser Branch daec02c5; „an“ = `--mit-schiffshandel`, bitgleich mit vorher). Nur Richtung, Streuung bei 4 Startwerten groß; volle Messung mit 80 Startwerten auf dem Grafik-PC steht aus.

| Karte, Aufbau | Spieler an | Spieler aus | | KI an | KI aus | |
|---|---|---|---|---|---|---|
| Greybox, Ausbau | 67.460 | 63.360 | −6,1 % | 80.426 | 69.762 | −13,3 % |
| Greybox, Schmied | 38.117 | 35.229 | −7,6 % | 83.104 | 70.198 | −15,5 % |
| Greybox, Wirt | 31.336 | 34.063 | +8,7 % | 78.048 | 74.752 | −4,2 % |
| Köln, Ausbau | 60.191 | 55.700 | −7,5 % | 76.173 | 69.281 | −9,0 % |
| Köln, Schmied | 33.703 | 36.129 | +7,2 % | 75.960 | 69.975 | −7,9 % |
| Köln, Wirt | 25.677 | 28.310 | +10,3 % | 74.818 | 69.291 | −7,4 % |

Keine Bankrotte. Erwartet: Ohne die Rückfracht der Schiffe werden Rohstoffe daheim teurer und die Exportnachfrage fehlt (siehe Befund PR #199: Schiffshandel hob auch Häuser ohne Schiff um 21–26 %) – die KI-Häuser verlieren 4–16 %, die Werkstatt-Spieler je nach Karte; der Wirt gewinnt (er verlor bisher an eigenen Schiffen, „Wirt in Köln“).

**Volle Messung** (Grafik-PC, `messen jahreszeiten 20 80` gegen `--mit-schiffshandel`, Commit 9a8d18aa): Spieler J20 Greybox Ausbau 65.959 → 54.231, Schmied 39.255 → 32.415, Wirt 34.913 → 31.152; Köln Ausbau 58.731 → 52.666, Schmied 34.117 → 28.432, Wirt 30.451 → 28.104 (−8 bis −18 %); KI-Häuser Greybox 78–79 → 68–72 Tsd., Köln 70,5 → 64,7–66,1 Tsd. (−7 bis −13 %); keine Bankrotte.

**Landhandel (Ausgleich, Nutzer: Option A; Abschnitt `schiffshandel.landhandel`, Datenversion bleibt 70):** Die Zerlegung (NAS, 8 Startwerte, `--preise-alle`: mittlerer Preisfaktor je Ware über die Partie) zeigt, dass ohne Schiffe kaum Rohstoffe fehlen: Eisen, Silber, Holz, Holzzapfen und Getreide sind höchstens 1 % teurer, Bruchstein und Granit 1 %; spürbar nur Wachs und Jasmin (+5 %), Kräuter und Gold (+2–3 %), die Weidenmünd lieferte. Der größere Teil ist die **Ausfuhr**: Die Waren, die die fernen Städte kauften, sind ohne Schiffe 2–4,5 % billiger (Armbrust −4,5, Körnermahlzeit −4,3, Silberkette und Silberring −3,5, Dolch, Werkzeug, Dünnbier, Starkbier, Kerze je −3, Rosenwasser, Grabstein, Mühlstein −2 %), weil die Häuser sie jetzt daheim verkaufen (6–11 Stück mehr im Jahr am Markt). Dazu fehlt der KI der Ertrag ihrer eigenen Schiffe – den kann nur ein höherer Preis ihrer Waren ersetzen. Darum hebt der Landhandel vor allem die Nachfrage der Ausfuhrwaren (Händler kaufen sie für die fernen Städte und bringen sie über Land) und etwas die Grundversorgung der Rückfrachtwaren (Fuhrleute bringen sie):

| Ware | Faktor |
|---|---|
| Angebot (× Grundversorgung) | Wachs, Jasmin 1,1 · Gold 1,06 · Bruchstein 1,03 · Granit 1,02 |
| Nachfrage, Schmiede | Armbrust, Silberkette, Silberring, Werkzeug 1,08 · Dolch 1,06 · Goldkette 1,05 |
| Nachfrage, Wirt und Kerzen | Körnermahlzeit, Dünnbier, Starkbier, Kerze 1,09 |
| Nachfrage, Tinkturen | Rosenwasser 1,1 · Moschusduft, Fechterduft 1,08 |
| Nachfrage, Steinmetz | Grabstein, Mühlstein 1,12 · Taufbecken, Steinfigur 1,1 |

Die Steinmetz- und Duftwaren liegen höher, weil vor allem die KI-Häuser (Maurerei, Tinkturei) sie machen und ihnen der Schiffsertrag fehlt; Eisen, Silber und Holz bleiben unberührt – mehr Grundversorgung drückte die Preise der Gruben und Holzfäller der KI. Dolch nur 1,06 – mit 1,08 rutscht die passiv gespielte Siederei mit Giftdolch (Test) im zweiten Jahr ins Minus, sie kauft Dolche als Zutat; Kräuter ohne Faktor (ohne Schiffe nur 2,7 % teurer) – mit 1,06 verschob sich die Umland-Schätzung der KI für den Kräutergarten (Test). Regel: `Marktstand.LandhandelAngebot` (auf `Grundversorgung`) und `LandhandelNachfrage` (auf `Nachfrage`), gesetzt von `Schiffahrt.MarktSetzen` aus `EinwohnerZaehlen`, nur wenn der Schiffshandel ruht und die Karte einen Hafen hat (`LandhandelWirkt`); sonst bleiben beide 1. Mit `--mit-schiffshandel` rechnet alles bitgleich wie vorher (Sollwerttest in `HafenRuhtTests`); eine Stadt ohne Hafen hatte nie Schiffe und bekommt auch keinen Landhandel.

**Probe** (NAS, `messen jahreszeiten 20 8`, beide Karten, gemessen auf main 66908ff9 + dieser Branch; „an“ = `--mit-schiffshandel`, dieselben Startwerte). Bei 8 Startwerten streut der Spieler um ±5–17 % (Fehler des Mittels je Gruppe), die KI um ±3–5 % – die Werte der Spieler sind nur Richtung; die volle Messung macht der Grafik-PC.

| Karte, Aufbau | Spieler an | ruht, ohne Landhandel | ruht, mit Landhandel | KI an | KI ohne | KI mit |
|---|---|---|---|---|---|---|
| Greybox, Ausbau | 59.622 | −3,5 % | +9,7 % | 77.112 | −10,1 % | −2,5 % |
| Greybox, Schmied | 36.589 | −4,1 % | +1,4 % | 78.709 | −11,7 % | −3,0 % |
| Greybox, Wirt | 31.953 | +9,6 % | +18,7 % | 75.041 | −6,0 % | +4,9 % |
| Köln, Ausbau | 59.312 | −5,3 % | +11,2 % | 73.705 | −8,3 % | −2,4 % |
| Köln, Schmied | 35.844 | −5,5 % | −4,1 % | 74.004 | −8,5 % | −3,8 % |
| Köln, Wirt | 27.924 | −10,4 % | −4,1 % | 71.291 | −6,1 % | −1,2 % |
| Mittel | | −3,2 % | +5,5 % | | −8,4 % | −1,3 % |

Keine Bankrotte. Die KI liegt mit dem Landhandel im Mittel bei −1 % (vorher −8 %, wie in der vollen Messung). Beim Spieler unterschätzt die Probe den Verlust ohne Ausgleich (−3 % statt −14 % mit 80 Startwerten); rechnet man ihre Wirkung (+9 Punkte) auf die volle Messung, landet er bei etwa −5 %. Wie groß die Streuung ist, zeigen die Vorproben mit fast gleichen Werten: Schmiedewaren 1,08 mit Dolch 1,08 und Kräuter 1,06 ergaben Spieler +13,7 %, KI −1,1 %; Schmiedewaren 1,07 Spieler +3,6 %, KI −2,8 %. Ob ±5 % halten, zeigt erst die volle Messung; liegt der Spieler darunter, sind die Faktoren der Schmiede- und Wirtswaren die Stellschraube (die KI hängt mehr an den Steinmetz- und Duftwaren).

## Stadtkasse, Ämter und neue Anträge (PR #200)

**Regeln** (Abschnitt `politik.kasse`, `politik.bauvorhaben`, `politik.fest`, `politik.befugnisse`; Datenversion 54):

- **Kasse:** Startbestand 3.000 (Köln 6.000, `startJeKarte`). Einnahmen: Umsatzsteuer aller Häuser, Glaubenszins, Bußen und Gerichtsgebühren, Hafenzoll (die erste Zollstelle jeder beladenen Schiffsfahrt gehört der Stadt – die Händler zahlen nicht mehr als vorher). Die Standesgebühr geht an den Landesherrn (sie füllte die Kasse sonst um Tausende je Aufstieg). Ausgaben: Amtsgehälter aller besetzten Ämter (800 + 2 × 500 + 2 × 300 + 2 × 150 = 2.700 im Jahr, auch für die Ratsherren), Bauvorhaben, Feste. Die Kasse darf ins Minus; das hat keine Folgen außer, dass Bau und Fest warten müssen. Wachsold, Kopfgeld und Wegekasse bleiben wie bisher.
- **Steuersatz** 3–8 % (Start 5 %). Ratsherren rechnen wie Haushälter: erhöhen, wenn die Kasse unter ihrer Reserve liegt oder der Haushalt des Vorjahres (Einnahmen − Gehälter) im Minus war; senken nur, wenn die Kasse über der doppelten Reserve liegt **und** der Haushalt mit dem neuen Satz im Plus bliebe. Reserve 2.000 × Sparsamkeit (Zwerg 1,5, Elb 1,2, Mensch 1, Halbling 0,75). Ab Gunst 20 stimmen sie jedem Kassenantrag des Hauses zu.
- **Bauvorhaben** (je einmal, wirken danach für immer): Brunnen 2.500 (Krankheit und Pest −25 %), Mauer ausbessern 4.000 (nächtliche Taten in der Stadt −15 %), Hafen erweitern 5.000 (Lade- und Liegezeit −40 %, nur mit Hafen), Marktplatz vergrößern 6.000 (Nachfrage aller Waren +5 %). Bauzeit 17 Stunden (Marktplatz 25). Antragsteller +3 Ansehen für 3 Jahre. „Gasse pflastern“ bleibt der Antrag „Weg pflastern“ aus der Wegekasse.
- **Fest** 1.500: das ganze nächste Jahr Nachfrage +5 % und Wirtshausgäste +20 %, Antragsteller +5 Ansehen bis Ende des Festjahres (zählt schon bei den Wahlen derselben Sitzung). Ratsherren stimmen zu, wenn danach die Reserve bleibt.
- **Befugnisse:** Bürgermeister ein Antrag im Jahr ohne AP; Kämmerer Steuersatz ohne AP und der Haushalt; Stadtrichter Buße ±25 %; Stadthauptmann Streife in ein Viertel (Schutz × 2, mindestens 10 %, höchstens 60 %); Marktmeister halbe Umsatzsteuer auf eigene Marktverkäufe und die Preise der nächsten Stunde; Gefängniswärter Freilassung gegen 1.000 Kaution je Restjahr (an ihn); Zöllner zahlt die erste Zollstelle nicht.
- **KI:** beantragt eine niedrigere Steuer ab 400 Gulden eigener Steuer im Vorjahr, als Kämmerer bei leerer Kasse eine höhere; ein Fest, wenn sie sich bewirbt und die Wahl nicht sicher ist; das erste Bauvorhaben, das ihr nützt – alles nur, wenn es nach der Prognose durchginge. Stimmen: Steuer runter ja, rauf nein (außer die Kasse ist im Minus und sie hat ein Amt), Bau nach Nutzen, Fest mit Werkstatt oder Schänke (nie für das führende Haus).

**Messung** (`messen 30 20` und `messen 30 20 greybox`, Mensch, ausgewogen, gemessen auf main `7c8e72b` + dieser PR):

| Ø nach 30 Jahren | main ohne Karte | mit Kasse | main Greybox | mit Kasse |
|---|---|---|---|---|
| Eisenbart (Schmied, KI) | 165.223 | 169.450 (+2,6 %) | 250.864 | 270.476 (+7,8 %) |
| Eichwald (Tischler) | 118.112 | 126.362 (+7,0 %) | 183.388 | 199.521 (+8,8 %) |
| Kieselbach (Steinmetz) | 158.764 | 163.933 (+3,3 %) | 193.086 | 208.188 (+7,8 %) |
| Eisenbart Bürger ab Jahr | 6,2 | 6,2 | 6,3 | 6,3 |
| Bürgermeister (Eisenbart) | 16/20 ab 16,3 | 16/20 ab 16,6 | 15/20 ab 17,7 | 14/20 ab 19,9 |

| | ohne Karte | Greybox |
|---|---|---|
| Kasse Ø am Jahresende (Jahr 1 / 5 / 10 / 20 / 30) | 1.143 / −6.141 / −3.125 / 3.480 / 3.617 | 1.143 / −5.611 / 884 / 4.995 / 10.893 |
| Einnahmen je Jahr | Steuer 2.499, Bußen 577, Glaubenszins 23, Gebühren 21 | Steuer 2.566, Hafenzoll 997, Bußen 471, Glaubenszins 15, Gebühren 18 |
| Ausgaben je Jahr | Gehälter 2.700, Bau 209, Feste 190 | Gehälter 2.700, Bau 543, Feste 560 |
| Anträge gestellt/angenommen (20 Partien) | Steuer senken 55/54, erhöhen 20/20, Fest 102/76, Brunnen 19/19, Mauer 12/12, Marktplatz 5/5 | Steuer senken 40/40, Fest 240/224, Brunnen 20/20, Hafen 20/20, Mauer 21/20, Marktplatz 17/16 |
| Steuersatz am Ende | 3 % in 14, 4 % in 6 Partien | 3 % in allen 20 |
| Befugnisse der KI | Kämmerer erhöht 23× | – |

- **Befund:** Die Kasse ist in den ersten zehn Jahren knapp (Gehälter 2.700 gegen 1.000–2.500 Steuern) und füllt sich erst mit den größeren Betrieben. Die KI senkt die Steuer, sobald der Haushalt es trägt – am Ende meist 3 %. Das hebt die Vermögen um 3–9 % (weniger Steuer, Marktplatz, Feste); die Zeit bis zum Bürger bleibt gleich. In der Greybox trägt der Hafenzoll (≈ 1.000 im Jahr) den Haushalt, deshalb gibt es dort alle 2–3 Jahre ein Fest.
- Die KI bewirbt sich nach Gehalt, bei Gleichstand nach dem Namen: Stufe 1 Gefängniswärter, Stufe 2 Marktmeister, Stufe 3 Kämmerer – Stadtrichter und Stadthauptmann hält sie in der Messung nie, Gefangene gab es keine. Die Befugnisse prüfen die Tests (`StadtkasseTests`, `KiStadtkasseTests`).
- Ein vorher entworfener Stand mit Standesgebühr in der Kasse ließ sie in der Greybox bis Jahr 30 auf Ø 132.666 wachsen (Gebühren 4.416 im Jahr), mit jährlichem Fest (298 Anträge) und Steuer senken ohne Haushaltsprüfung: Eisenbart +9,3 % ohne Karte. Deshalb Standesgebühr an den Landesherrn, Haushaltsregel der Ratsherren und Fest der KI nur bei unsicherer Wahl.

**Ämter der KI nach Nutzen** (Entscheidung des Nutzers, 25.10.2026): Die KI bewirbt sich um das Amt mit dem höchsten `AmtsWert` = Gehalt + Nutzen der Befugnis (Richter 300 je eigenem Verfahren und je Tat, die andere kennen; Hauptmann 100 je Betrieb in der Stadt + ¼ von Raub und Schaden des Vorjahres; Zöllner 250 je Schiff; Marktmeister die halbe Umsatzsteuer des Vorjahres) und bemisst daran auch ihre Wahlgeschenke. `messen 30 20 greybox` auf main `7c8e72b` + dieser PR – Jahre, in denen KI-Häuser ein Amt hielten (Summe über 20 Partien): Bürgermeister 323, Marktmeister 338, Zöllner 210, Stadthauptmann 135, Gefängniswärter 93, Stadtrichter 36, Kämmerer 27 (vorher nach dem Namen: Hauptmann und Richter nie). Die KI verlegt als Hauptmann 32-mal die Streife. Vermögen Ø: Eisenbart 256.097 (+2,1 % gegen main), Eichwald 211.623 (+15,4 %), Kieselbach 205.020 (+6,2 %); Steuersatz am Ende 3 % in allen Partien, Fest 224/207.

## Karren verkaufen (PR #205)

**Regel:** `logistik.karrenVerkaufAnteil` 0,5 (Datenversion 55), gebucht als Verkäufe. Die KI verkauft in Not (gemahnt, Reinvermögen nach offenen Jahreskosten negativ) stündlich den Karren mit dem höchsten Erlös und zum Jahresende einen Karren ohne Fahrt im ganzen Vorjahr, wenn der Betrieb seltener als `StillstandFuerKarrenkauf` (20 %) stillstand – nie den letzten eines Betriebs.

**Messung** (`messen 30 20` und `messen 30 20 greybox`, gemessen auf main `234318c` + dieser PR): beide Ausgaben zeichengleich mit main – in den Messpartien verkauft die KI keinen Karren (sie kauft nur bei Stillstand, und die gekauften fahren). Die Regeln greifen in Lagen, die die Messung nicht erreicht (verschuldete KI mit mehreren Karren, Karren ohne Fahrt); die Tests `KarrenVerkaufenTests` decken sie ab.

## Personal und Talentbaum (PR #224)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md` und `docs/bereiche/spiel-ki.md`, „Personal und Talentbaum (PR #224)“; **Datenversion 59**):
1. **Nur Anfänger einstellbar, die Partie beginnt mit Anfängern** (Lehrling 120 / Tempo 0,67, Knecht 80 / 0,67, Taschendieb und Rekrut 120 / 0,67). Befördert wird mit Erfahrung (24 Stunden ≈ 3 Jahre als Lehrling, 84 ≈ weitere 5 als Geselle) und Brief (150 bzw. 400 Gulden); Vorarbeiter 300 mit einer Eigenschaft aus drei. Die KI befördert, sobald sich der Brief in höchstens 6 Jahren bezahlt macht – in der Werkstatt gleich nach drei Jahren.
2. **Einrichtung ab Stufe 3** (Werkstatt-Stück je Beruf 1.500, Ladentheke 800, Lehrlingsstube 600) und **Einrichtung des Wohnhauses**.
3. **Z1 neu gefasst** (Entscheidung des Nutzers: das Ziel fürs erste Jahr senken statt mehr Startgeld): Gießerei mit den 2 Lehrlingen des Starts **900–1.300** Gulden im Jahr, gemessen **1.094** (allein, Silberring, Test „Z1 (PR #224)“; 1 Lehrling 543, 2 Gesellen weiter 1.551). Das Startgeld bleibt.
4. **Dieb, Wache und Geldleiher nachgezogen**: Ohne Ware haben sie keine Stufe-3-Stücke und kaum Eigenschaften mit Gulden-Wirkung; Taschendiebe werden dazu oft gefasst und durch neue Taschendiebe ersetzt. Im ersten Lauf (Werte wie Messung 7) fielen sie auf Dieb −40,8 %, Geldleiher −23,1 %, Gardist −15,0 % (Schmied +17,6 %, Steinmetz +15,9 %). Neu: **Taschendiebe 1,015 → 1,16** Gulden je Minute, **Sold 0,84 → 0,875**, **Wechselgebühr 0,78 % → 0,9 %** des Marktumsatzes. Probeläufe Teil 1 (20 Jahre, 30 Startwerte): Dieb 1,17 → −10,0 % (Bürger 7,8), 1,15 → −17,8 % (8,5), 1,16 → −10,9 % (8,0) – die Beute wirkt stark und streut; gewählt 1,16.

Gemessen auf main `eb1cbdf` + Branch `097f164`, Datenversion 59:
- `messen bericht 20 30`: 1.320 Partien in 20,0 Minuten → `docs/messungen/balancing-2026-10-28-personal.json`
- `messen 30 20` und `messen 30 20 greybox` (nach den Werten aus Punkt 4)

### Gegen die Ziele

| | Messung 7 | PR #224 |
|---|---|---|
| Z1: Gießerei im ersten Jahr (allein) | 1.551 mit 2 Gesellen | **1.094** mit 2 Lehrlingen (Ziel 900–1.300) |
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 9/10 (−20,5 … +12,6 %) | **10/10** (−12,6 … +12,3 %) |
| Mittel des Zuwachses | 29.354 | 29.819 |
| Schmied bis Bürger (Greybox, im Ziel von 120) | Ø 8,6 (104) | Ø 10,0 (116) |
| Wirt bis Bürger (im Ziel von 30) | Ø 10,2 | Ø 12,1 (14) |
| Dieb bis Bürger (im Ziel von 30) | Ø 8,6 (16) | Ø 8,0 (14) |
| 8 gegen 3 Häuser (Vermögen je KI-Haus) | – | −14 % (Ziel höchstens −15 %) |
| KI ÷ gleiche Strategie (Median); „Schwer“ | 1,17; 1,44 | 1,08; 1,73 |
| Kredite der KI / Karren verkauft (in Not / ohne Fahrt) | 0 / 13 / 1 | 0 / 7 / 0 |

Der Start ist deutlich schwächer: Nach 5 Jahren hat der Schmied mit einem Betrieb 4.990 statt 6.833 Gulden Reinvermögen, nach 10 Jahren 10.384 statt 13.812. Nach 20 Jahren liegen die Handwerke wieder gleichauf oder darüber (Schmied 37.054 gegen 37.066, Gewinn im Jahr 20 5.379 statt 3.727): Der Vorarbeiter und die Stücke der Stufe 3 bringen spät mehr. Der Weg zum Bürger dauert damit 1–2 Jahre länger, alle Berufe bleiben im Ziel 8–12 Jahre; nur der Wirt liegt mit Ø 12,1 am Rand (vorher 10,2).

### Berufe (simuliert, ein Betrieb, Greybox, 20 Jahre, 30 Startwerte)

| Beruf | Vermögen 20 J. | gegen Mittel | Messung 7 | Bürger Ø |
|---|---|---|---|---|
| Schmied | 33.496 | +12,3 % | +12,6 % | 10,0 |
| Tischler | 32.125 | +7,7 % | +1,4 % | 10,3 |
| Steinmetz | 32.555 | +9,2 % | +10,3 % | 11,4 |
| Alchimist | 28.891 | −3,1 % | +5,6 % | 10,7 |
| Wirt | 30.889 | +3,6 % | +1,0 % | 12,1 |
| Prediger | 29.888 | +0,2 % | +5,1 % | 9,4 |
| Dieb | 26.564 | −10,9 % | −12,2 % | 8,0 |
| Parfumeur | 31.357 | +5,2 % | −1,0 % | 10,0 |
| Geldleiher | 26.350 | −11,6 % | −20,5 % | 8,4 |
| Gardist | 26.076 | −12,6 % | −2,4 % | 9,7 |
| Dieb wagemutig (nicht im Mittel) | 21.348 | −28,4 % | −33,8 % | 10,3 |

Statisch (Startpreise, Gesellen) liegt der Dieb durch die höhere Beute bei +27 / +39 / +39 % (Stufe 1 / 2 / 3), der Gardist bei −23 / −24 / −19 %, der Wirt ab Stufe 2 bei −22 / −28 %. Die statische Rechnung kennt den Start mit Anfängern, Fang und Gericht nicht.

**Völker** (Zuwachs gegen Menschen; Messung 7 in Klammern): Schmied Zwerg +19,8 % (+9,7), Elb −5,0 % (+4,9), Halbling −21,0 % (−20,8); Parfumeur Zwerg −15,5 % (−6,8), Elb +4,8 % (+20,0), Halbling −3,2 % (−7,4).

**Einrichtung der Stufe 3** (statisch, Startpreise, alle Plätze mit Gesellen bzw. Anfängern): Werkstatt-Stücke 1,0–1,4 Jahre bis bezahlt (bei voller Arbeit an den zwei Waren der Stufe 3), Lehrlingsstube 0,8–1,6 Jahre (nur solange Anfänger da sind), **Ladentheke 5,0–6,8 Jahre** – länger als die 4 Jahre, ab denen die KI kauft; sie kauft sie deshalb nie (Offen-Punkt in `kern.md`). In `messen 30 20 greybox` kaufen die KI-Häuser je Partie und Haus Ø 10,7 Stücke, darunter Lehrlingsstube 74×, Werkstatt-Stücke 87× (Drechselbank 20, Steinsäge 22, Tretrad-Schleifstein (damals „Wasserhammer“) 13, Gewölbekeller 11, Enfleurage-Kammer 10, Athanor 1) in 20 Partien.

**`messen 30 20` und `messen 30 20 greybox`** (30 Jahre, 20 Startwerte, Spieler passiv):

| | Eisenbart | Eichwald | Kieselbach | Bürgermeister | Gaunerstücke der KI | Raub beim Spieler | Stadtkasse Jahr 30 |
|---|---|---|---|---|---|---|---|
| ohne Karte, Messung 7 | 171.737 | 135.897 | 168.888 | 15/20 ab 15,8 | 688 | 2.736 | 6.219 |
| ohne Karte, jetzt | 182.095 | 149.623 | 170.898 | 17/20 ab 18,9 | 673 | 2.888 | 4.201 |
| Greybox, Messung 7 | 213.700 | 203.317 | 215.450 | 11/20 ab 15,0 | 707 | 3.082 | 13.347 |
| Greybox, jetzt | 214.299 | 194.875 | 224.173 | 11/20 ab 17,9 | 618 | 2.885 | 11.820 |

Kein KI-Haus geht bankrott. Am Ende sind ohne Karte 41 Freiherren und 19 Reichsgrafen (vorher 57 und 3), in der Greybox 2 Freiherren und 58 Reichsgrafen.

## Charakterzüge (PR #227)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md` und `docs/bereiche/spiel-ki.md`, „Charakterzüge (PR #227)“; **Datenversion 60**): Jede Person der Häuser und jeder Ratsherr hat Charakterzüge (Abschnitt `charakterzuege`). Sie ändern Talente (höchstens ±1 Stern, bei Persönlichkeitszügen Verhandeln und Handwerk höchstens ±½), Haushalt und Krankheit einzelner Personen, die Bestechlichkeit der Ratsherren und das Handeln der KI-Häuser. **Kein Grundwert eines Berufs ist geändert.** Charakterzüge gibt es erst in neuen Partien.

**Nachsteuern** (Vorgabe „Wirtschaft im gemessenen Band“; Messungen auf main `60771c4` mit 20 und `018f0c1` mit 30 Startwerten):
1. **Talente:** Ein Stern Verhandeln oder Handwerk mehr macht den Schmied nach 20 Jahren um ein Drittel reicher (Startwert 404: Gierig und Fleißig → 79.000 statt ≈ 36.000), Geldleiher, Gardist und Prediger merken davon fast nichts. Weil der Messspieler je Startwert in allen Berufen dieselben Züge hat, verschob schon eine zufällig günstige Auswahl die Handwerke (20 Startwerte: Verhandeln im Mittel +0,35 Sterne). Darum Verhandeln und Handwerk bei Persönlichkeitszügen ±½, und jedes Paar hebt sich in jedem Talent genau auf.
2. **Gaunerei:** Ehrlich ließ das ausgewogene KI-Haus ganz ohne Gaunerstücke, das zusätzliche Stück des Verschlagenen kam selten zustande – Diebstahl der KI 0,85 → 0,66 je Jahr, die Handwerke (ihre Ware wird gestohlen) wurden reicher als die übrigen Berufe. Jetzt senkt Ehrlich nie unter eins und besticht stattdessen keine Richter.
3. **Karren in Not** (3 → 12 in 880 Partien, 7 → 12 in 1.320): Betroffen waren fast nur Häuser mit mutigem (weniger Eskorte und ein Jahr längere Amortisation), hochmütigem (Brautschau nach Stand, längere Frist für Wohnhaus-Einrichtung) und geduldigem Oberhaupt (ein Verlustjahr mehr). Gestrichen: Mutig längere Amortisation, Geduldig Verlustjahr, Hochmütig Einrichtungsfrist; Mutig spart weniger an der Eskorte (× 0,85), Hochmütig wertet den Stand der Braut mit +25 % statt +50 % je Stufe.
4. **Krankheit und Haushalt** symmetrisch: Kränklich × 1,5 / Stark × 0,6 (vorher 2 / 0,75 – der Alchimist verkaufte mehr Kräuterschnaps), Bescheiden 0,9 / Hochmütig 1,1.
5. Fleißig übt nicht mehr sofort und Träge nicht nie – beide ändern nur den Produktwechsel.

6. **Nacharbeit nach der Prüfung** (Teamleiter): Ein vorsichtiges Haus heuert auch mit verschlagenem Oberhaupt keine Bande an; Geduldig/Jähzornig klagen mit einem Beweis mehr bzw. weniger (statt eines Faktors, der bei Beweisen in Zehnerschritten nicht wirkte).

Gemessen auf main `b59a372` + Branch `d5985f5`, Datenversion 60, gegen main `b59a372` ohne Züge, beide `messen bericht 20 30` (1.320 Partien, je etwa 20 Minuten) → `docs/messungen/balancing-2026-10-28-charakterzuege.json` und `docs/messungen/balancing-2026-10-28-ohne-zuege.json`. Main `b59a372` misst Wurf für Wurf wie `018f0c1` (nur Kartenwahl).

| | main ohne Züge | mit Zügen |
|---|---|---|
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 10/10 (Schmied +12,3 %, Gardist −12,6 %) | 7/10 (Schmied +15,8 %, Dieb −16,6 %, Gardist −16,3 %) |
| Mittel des Zuwachses | 29.819 | 30.280 (+1,5 %) |
| Bürger mit einem Betrieb (Ø Jahre, Spanne der Berufe) | 8,0 … 12,1 | 8,4 … 12,1 |
| Spieler mit einem Betrieb, Greybox / Probestadt | 37.496 / 38.324 | 39.061 / 40.499 |
| KI ÷ gleiche Strategie (Median); „Schwer“ | 1,08; 1,73 | 1,01; 1,79 |
| 8 gegen 3 Häuser (Vermögen je KI-Haus) | −14 % | −11 % |
| Gaunerei der KI: Diebstahl / Einbruch je Jahr | 0,85 / 0,60 | 0,80 / 0,69 |
| Karren in Not verkauft | 7 | 7 |

Reinvermögen nach 20 Jahren je Beruf (ein Betrieb, Greybox, Mensch, 30 Startwerte; Fehler des Mittels ≈ 800–1.900), in Klammern der Abstand zum Mittel:

| Beruf | ohne Züge | mit Zügen |
|---|---|---|
| Schmied | 37.496 (+12,3 %) | 39.061 (+15,8 %) |
| Tischler | 36.125 (+7,7 %) | 38.249 (+13,1 %) |
| Steinmetz | 36.555 (+9,2 %) | 35.441 (+3,8 %) |
| Alchimist | 32.891 (−3,1 %) | 37.030 (+9,1 %) |
| Wirt | 34.889 (+3,6 %) | 34.696 (+1,4 %) |
| Prediger | 33.888 (+0,2 %) | 32.698 (−5,2 %) |
| Dieb | 30.564 (−10,9 %) | 29.258 (−16,6 %) |
| Parfumeur | 35.357 (+5,2 %) | 36.045 (+5,8 %) |
| Geldleiher | 30.350 (−11,6 %) | 30.958 (−11,0 %) |
| Gardist | 30.076 (−12,6 %) | 29.359 (−16,3 %) |

**Befund:** Jeder Beruf liegt nach 20 Jahren innerhalb von −4 … +13 % seines Werts ohne Züge, im Mittel +1,5 %; die Not der KI ist wie ohne Züge. Das Band „±15 % gegen das Mittel“ reißen Schmied, Dieb und Gardist um 0,8–1,6 Prozentpunkte – Schmied und Gardist lagen schon ohne Züge am Rand, und die Züge machen jede Partie zufälliger: Läufe mit fast gleichen Werten gaben Schmied −6 % und +6 % gegen main, außerhalb lagen je nach Lauf andere Berufe (Dieb; Schmied, Tischler, Gardist). Das liegt im Fehler der Messung (≈ 5 % je Beruf). Weiter drücken ließe es sich nur mit kleineren Talentwirkungen als „±1 Stern“ (Entscheidung des Nutzers). Der Alchimist liegt in allen Läufen höher (+9 … +14 % gegen main) – vermutlich, weil Kränklich und Trinker mehr Kräuterschnaps verkaufen; offen.

## Meinungen und Aktivitäten (PR #231)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md` und `docs/bereiche/spiel-ki.md`, „Meinungen und Aktivitäten (PR #231)“ bzw. „KI nach Meinungen (PR #231)“; **Datenversion 61**): Die Gunst der Ratsherren ist in der Meinung aufgegangen (Wahlpunkte, Schwellen und Gericht rechnen mit der Meinung, darin jetzt auch Züge, Volk und Glaube), Geschenke wirken im selben Jahr an dieselbe Person jedes Mal × 0,7, Bescheiden nimmt Geschenke ungern (0,8). Neu sind die Aktivitäten (Abschnitt `meinungen`), Familie als feste Gründe (Ehe und Eltern/Kind +20, Geschwister +10, weitere Verwandte +5), der Haushaltsfaktor aus der Meinung des Ehepartners, die Meinung des Kandidaten in der Brautschau, der Streit im Haus und die KI-Regeln (Aktivitäten vor Geschenken, verschonte und verhasste Häuser). **Kein Grundwert eines Berufs ist geändert.**

Gemessen auf main `391874f5` (bis main `b9825f32` nur Infra) + Branch `13531d4d`, `messen bericht 20 30` (1.320 Partien, 36 Minuten) → `docs/messungen/balancing-2026-10-28-meinungen.json`. Vergleich: main `391874f5` mit derselben Messung – sie gibt Wert für Wert dasselbe wie `balancing-2026-10-28-charakterzuege.json` (PR #227), darum kein eigenes JSON. Eine erste Messung vor der höheren Familien-Meinung (`a6539f01`) gab fast dasselbe (Mittel 30.839, Parfumeur +16,4 %, Karren in Not 4).

| | main (mit Zügen, ohne Meinungen) | mit Meinungen |
|---|---|---|
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 7/10 (Schmied +15,8 %, Dieb −16,6 %, Gardist −16,3 %) | 9/10 (Parfumeur +15,7 %) |
| Mittel des Zuwachses | 30.280 | 31.035 (+2,5 %) |
| Bürger mit einem Betrieb (Ø Jahre, Spanne der Berufe) | 8,4 … 12,1 | 7,8 … 11,7 |
| Spieler mit einem Betrieb, Greybox / Probestadt | 39.061 / 40.499 | 39.342 / 42.551 |
| KI ÷ gleiche Strategie (Median); „Schwer“ | 1,01; 1,79 | 1,11; 1,78 |
| 8 gegen 3 Häuser (Vermögen je KI-Haus) | −11 % | −15 % |
| Gaunerei der KI: Diebstahl / Einbruch / Sabotage je Jahr | 0,80 / 0,69 / 0,01 | 0,81 / 0,66 / 0,02 |
| Spitzel / Gericht gesamt je Jahr (ein Betrieb, KI geführt) | 91 / 231 | 92 / 216 |
| Karren in Not verkauft | 7 | 8 |

Reinvermögen nach 20 Jahren je Beruf (ein Betrieb, Greybox, Mensch, 30 Startwerte; Fehler des Mittels ≈ 800–2.300), in Klammern der Abstand zum Mittel, dazu Geschenke und Familie je Jahr:

| Beruf | main | mit Meinungen | Änderung | Geschenke | Familie |
|---|---|---|---|---|---|
| Schmied | 39.061 (+15,8 %) | 39.342 (+13,9 %) | +0,7 % | −81 → −49 | −356 → −383 |
| Tischler | 38.249 (+13,1 %) | 36.274 (+4,0 %) | −5,2 % | −67 → −55 | −352 → −379 |
| Steinmetz | 35.441 (+3,8 %) | 35.028 (0,0 %) | −1,2 % | −82 → −41 | −359 → −369 |
| Alchimist | 37.030 (+9,1 %) | 36.782 (+5,6 %) | −0,7 % | −68 → −46 | −354 → −372 |
| Wirt | 34.696 (+1,4 %) | 36.044 (+3,2 %) | +3,9 % | −65 → −49 | −361 → −373 |
| Prediger | 32.698 (−5,2 %) | 32.367 (−8,6 %) | −1,0 % | −67 → −43 | −355 → −361 |
| Dieb | 29.258 (−16,6 %) | 32.695 (−7,5 %) | +11,7 % | −92 → −54 | −408 → −374 |
| Parfumeur | 36.045 (+5,8 %) | 39.898 (+15,7 %) | +10,7 % | −75 → −45 | −362 → −382 |
| Geldleiher | 30.958 (−11,0 %) | 31.298 (−12,0 %) | +1,1 % | −37 → −30 | −364 → −367 |
| Gardist | 29.359 (−16,3 %) | 30.626 (−14,2 %) | +4,3 % | −25 → −14 | −327 → −340 |

**Heirat und Streit** (Sonde außerhalb des Berichts, 30 Partien zu 20 Jahren bzw. 40 Startwerte): KI-Häuser verheiratet nach 3 Jahren 88/90 wie main, nach 6 Jahren 90/90 (main 89/90). Ein Spieler mit 30.000 Gulden bekommt im ersten Jahr die *erste* Kandidatin nur noch in 28 statt 39 von 40 Startwerten (Ansehen 12 + Zuneigung 20 gegen die Schwelle 30 lässt 2 Punkte Luft – ihre Meinung zählt halb), irgendeine passende Kandidatin wie vorher in 39 von 40. **Streit im Haus:** 0 in 2.328 Hausjahren – ohne misslungene Aktivitäten mit der eigenen Familie (die KI unternimmt keine) kommt ein Erbe nicht auf −50.

**Befund:** Die Wirtschaft bleibt im Band: im Mittel +2,5 %, jeder Beruf zwischen −5 und +12 % seines Werts ohne Meinungen, 9 statt 7 Berufe innerhalb ±15 %. Die KI gibt weniger für Geschenke aus (Aktivitäten sind billiger je Punkt Meinung, und jedes weitere Geschenk im Jahr wirkt weniger), dafür steigen die Familienkosten etwas (Aktivitäten werden dort gebucht; der Haushaltsrabatt des Ehepartners gleicht das nicht ganz aus). Die KI-Häuser sind gegen den Bezugsspieler etwas stärker (Median 1,01 → 1,11). Der Parfumeur liegt 0,7 Punkte über dem Band (+10,7 % gegen main, in beiden Messungen) – Dieb und Parfumeur bewegen sich am stärksten, beide hängen an Gericht und Gaunerei der KI, die durch verschonte und verhasste Häuser anders verteilt sind. Ob nachgesteuert wird, entscheidet der Nutzer (offener Punkt in `docs/bereiche/kern.md`).

## Dolch statt Rapier (PR #232)

Gemessen auf main `c43f5ae` + diesem PR (Commit `1502ff2`), `messen bericht 20 30` (1.320 Partien, keine mit Fehler), JSON in `docs/messungen/balancing-2026-10-29-dolch.json`; Vergleich mit `balancing-2026-10-28-charakterzuege.json` (main `391874f` hat denselben Kern wie dort gemessen). Gemessen mit Datenversion 60; nach dem Einmergen der Meinungen (PR #231, Datenversion 61) hat dieser PR **Datenversion 62**. Alle Messungen dieses Abschnitts sind ohne Meinungen.

**Regeln (Entscheidungen des Nutzers und des Teamleiters):**

| Ware | Zutaten | Zeit | Grundpreis | Gewinn je Minute zu Startpreisen |
|---|---|---|---|---|
| Dolch (vorher Rapier, Schmied) | 1 Eisen + 1 Beschlag | 60 | 141 | 1,50 (unverändert) |
| Giftdolch (Parfumeur), vorher | 1 Eisen + 1 Politur | 50 | 153 | 1,88 |
| Giftdolch, neu | **1 Dolch + 1 Politur** | **60** | **305** | 1,85 |
| Blume der Zwietracht (zum Vergleich) | 2 Lavendel + 1 Jasmin | 50 | 124 | 1,87 |

- **Rechnung:** Zu Startpreisen kosten Dolch und Politur 168,5 + 66,9 = 235,4 Gulden. Bei 60 Minuten und 1,85 Gulden je Minute braucht der Giftdolch 235,4 + 111 = 346 Gulden nach Steuer, also 364,5 am Markt = 305 × 1,195 (Startfaktor der Fertigwaren). Mit 60 statt 50 Minuten macht die Siederei weniger Stück im Jahr, und der Giftdolch drückt seinen eigenen Preis weniger. Bei 50 Minuten wäre es ein Grundpreis von 289.
- **Siederei beginnt mit der Blume der Zwietracht** (vorher Giftdolch): Ein Lager voller Dolche (≈ 170 Gulden je Stück) lockt die Diebe der KI-Häuser. Mit dem Giftdolch als Startware gingen 4 von 30 Parfumeuren bis Jahr 5 bankrott (Startwert 202: fünf Einbrüche in zwei Nächten, 42 Dolche ≈ 8.800 Gulden). Die KI stellt später um, sobald der Giftdolch mehr bringt.
- Karren kaufen weiter zum Marktpreis, ohne das Angebot zu senken: Dolche fehlen der Siederei nie, und der Schmied merkt den Einkauf nicht.

**Ergebnis** (Reinvermögen des Spielers mit einem Betrieb, Ø von 30 Startwerten, ± Fehler des Mittels):

| | vorher | Giftdolch als Startware | neu (Blume als Startware) |
|---|---|---|---|
| Parfumeur, Jahr 5 | 5.840 ± 162 | 2.840 ± 615 | 4.013 ± 413 |
| Parfumeur, Jahr 10 | 10.884 (+2,5 %) | 9.024 (−24 %) | 10.405 (−5,1 %) |
| Parfumeur, Jahr 20 | 36.045 (+5,8 %) | 33.243 (−2,4 %) | 32.224 ± 1.831 (−6,5 %) |
| Parfumeur, bankrott bis Jahr 20 | 0/30 | 4/30 | 1/30 |
| Parfumeur, Bürger im Ziel 8–12 Jahre | 30/30 (Ø 9,4) | 24/30 (Ø 9,8) | 27/30 (Ø 9,9) |
| Schmied, Jahr 20 | 39.061 ± 2.297 (+15,8 %) | 40.275 (+21,0 %) | 40.525 ± 2.071 (+21,0 %) |

- **Befund:** Der Parfumeur bleibt im Band (−6,5 % nach 20 Jahren), liegt aber in den ersten Jahren unter dem alten Stand: Wer auf den Giftdolch umstellt, verliert manchmal sein Lager an Diebe. Der Schmied ändert sich nur im Rauschen (Unterschied 1.464, Fehler beider Mittel zusammen ≈ 3.100); seine +21 % (vorher +15,8 %) kommen nicht vom Dolch, der Name ändert nur die Reihenfolge einiger sortierter Listen. Statisch liegt der Parfumeur in Stufe 1 weiter bei +16 % – das macht die Blume der Zwietracht, nicht der Giftdolch.
- Völker, Parfumeur: −5 … +12 % gegen Menschen (vorher −19 … +13 %); Schmied −13 … +4 % (vorher −14 … +11 %). KI-Stärke unverändert (KI ÷ Bezug Median 1,03, vorher 1,01).
- **Alte Spielstände** laufen mit ihren mitgespeicherten Daten weiter: Die Ware heißt dort Dolch, der Giftdolch bleibt aus Eisen (`Speichern/Warenumbenennung.cs`).

**Schattendolch aus Dolch** (Entscheidung des Nutzers, 29.10.2026): 1 Dolch + 1 Eisen + 1 Beschlag + 1 Politur statt 2 Eisen + 2 Beschlag + 1 Politur, Grundpreis **477** (vorher 390), Zeit bleibt 100.

- **Rechnung:** Zu Startpreisen kosten die Zutaten 168,5 + 12,6 + 57,4 + 66,9 = 305,4 Gulden (vorher 2 × 12,6 + 2 × 57,4 + 66,9 = 206,9), also 98,5 mehr. Mit 390 sänke der Gewinn je Minute von 2,36 auf 1,37 – unter die Blume der Zwietracht. Mit 477 (Markt 570,0, nach Steuer 541,5) bleibt er bei 2,36, knapp unter dem Heiligenduft (2,44), der in der Parfumerie das beste Produkt bleibt. Das übrige Balancing sieht der Nutzer später an (mit #231).
- **Messung** auf main `b9825f3` + Commit `e00dad4`, `messen bericht 20 30 --teile=1` (330 Partien, keine mit Fehler), JSON in `docs/messungen/balancing-2026-10-29-schattendolch.json`: Parfumeur nach 20 Jahren 33.476 ± 1.935 (−2,6 %, vorher 32.224, −6,5 %), nach 5 Jahren 4.015, 1/30 bankrott, Bürger im Ziel 27/30; Schmied 40.133 ± 2.167 (+19,4 %, vorher 40.525, +21 %). Beides im Rauschen: Der Spieler mit einem Betrieb erreicht in 20 Jahren keine Parfumerie (Stufe 3), der Unterschied kommt nur über die KI-Häuser.
- Alte Spielstände behalten ihre mitgespeicherten Daten (Schattendolch dort weiter aus 2 Eisen + 2 Beschlag, Grundpreis 390).

**Zutateneinkauf nach Kasse und Bedarf** (Befund der Prüfung, Entscheidung des Teamleiters): Der Karren kauft jede Zutat nur bis zum Bedarf von 4 Arbeitsstunden (mindestens 10 Stück, höchstens 40) und gibt auf einer Fahrt höchstens die Hälfte des Geldes aus, das über Löhne, Wächter und Unterhalt des Jahres hinausgeht (`logistik.zutatenVorratStunden`, `zutatenAnteilKasse`). Vorher füllte er bis zur Lagergrenze auf, auch ins Minus: Ein passiver Parfumeur mit Giftdolch (Greybox, Startwerte 7/8/9) hatte 28–40 Dolche im Lager, die Kasse nach dem ersten Jahr bei −274 / −291 / −504 und war mit Startwert 7 und 8 im dritten Jahr bankrott; jetzt höchstens 10 Dolche, Kasse nach Jahr 1 ≈ 3.000, nach Jahr 5 4.588 / 2.950 / 5.433, keiner bankrott (Test in `ParfumeurTests`). Was danach noch fehlt, holen die Diebe der KI-Häuser (Einbrüche in die Siederei: Lagerschutz, Spiel-KI).

Gemessen auf main `b9825f3` + Commit `c54c661` (main `cc72d5c` hat denselben Kern), `messen bericht 20 30` (1.320 Partien, keine mit Fehler), JSON in `docs/messungen/balancing-2026-10-29-zutateneinkauf.json`; Vergleich mit `balancing-2026-10-29-dolch.json`. Spieler mit einem Betrieb, Reinvermögen nach 20 Jahren (Ø 30 Startwerte):

| Beruf | vorher | neu (± Fehler) | Abstand zum Mittel vorher → neu | Gewinn je Jahr vorher → neu | Bürger im Ziel 8–12 |
|---|---|---|---|---|---|
| Schmied | 40.525 | 37.867 ± 1.695 | +21,0 → +7,8 % | 2.909 → 2.904 | 29 → 26 |
| Tischler | 37.252 | 39.460 ± 1.522 | +10,2 → +12,9 % | 2.708 → 2.867 | 28 → 28 |
| Steinmetz | 35.776 | 38.517 ± 1.226 | +5,3 → +9,9 % | 2.643 → 2.767 | 29 → 27 |
| Alchimist | 36.919 | 34.534 ± 1.814 | +9,1 → −2,8 % | 2.657 → 2.681 | 28 → 28 |
| Wirt | 34.495 | 36.761 ± 1.801 | +1,0 → +4,3 % | 2.634 → 2.677 | 15 → 21 |
| Prediger | 32.593 | 38.450 ± 1.729 | −5,3 → +9,7 % | 2.485 → 2.729 | 29 → 28 |
| Dieb | 31.859 | 30.072 ± 1.262 | −7,7 → −17,0 % | 2.674 → 2.614 | 14 → 11 |
| Parfumeur | 32.224 | 38.370 ± 1.508 | −6,5 → +9,4 % | 2.551 → 2.821 | 27 → 29 |
| Geldleiher | 31.570 | 30.638 ± 948 | −8,7 → −15,2 % | 2.296 → 2.298 | 26 → 27 |
| Gardist | 28.615 | 29.375 ± 690 | −18,4 → −19,2 % | 2.065 → 2.050 | 26 → 29 |

- **Befund:** Am meisten gewinnen Parfumeur (+270 Gulden Gewinn im Jahr) und Prediger (+244) – vermutlich, weil kein toter Vorrat mehr gekauft wird (der Gewinn zählt Zutaten beim Kauf, das Reinvermögen das Lager nicht) und weniger im Lager liegt, das Diebe holen können (für den Parfumeur in den Einzelpartien gesehen, für den Prediger nicht geprüft). Parfumeur nach 5 Jahren 5.326 statt 4.013, bankrott 0 statt 1 von 30. Schmied, Alchimist, Dieb, Geldleiher und Gardist ändern ihren Gewinn kaum (±60); ihr Reinvermögen schwankt über Gericht, Schiffe und Familie (Schmied: Gericht −314 statt −201 im Jahr). Weil das Mittel steigt, liegen Dieb (−17 %), Geldleiher (−15,2 %) und Gardist (−19,2 %) jetzt außerhalb ±15 %, der Schmied (+7,8 %) wieder darin. Ein Wirt ging bankrott (vorher keiner), der Wirt im Mittel aber besser (21 statt 15 von 30 im Ziel).
- Völker streuen weiter stärker als ihr Bonus: Schmied −11 … +22 % gegen Menschen (Zwerg 41.296, vorher −13 … +4 %), Parfumeur −25 … 0 % (Zwerg 25.735, vorher −5 … +12 %) – der Mensch-Schmied fiel, der Mensch-Parfumeur stieg.
- KI-Stärke: KI ÷ Bezug Median 1,17 (vorher 1,03); der Bezugsspieler ist ein Schmied (73.004 statt 76.634), die KI-Häuser 84.533 statt 79.139. Unter „Schwer“ 1,75 (vorher 1,78). Messstadt mit 8 Häusern 71.131 je Haus (vorher 64.797).

**Nachbesserung des Zutateneinkaufs** (Befund der zweiten Prüfung, Entscheidungen des Teamleiters): Lag das Vermögen unter Rücklage + 2 × Preis der knappsten Zutat, kaufte der Karren gar nichts mehr – keine Produktion, Bankrott im 3./4. Jahr (nachgestellt: Gießerei, 2 Gesellen, Silberring, Kasse 50 unter bzw. 40 über der Rücklage). Jetzt: **Stockt die Werkstatt** (Zutaten für weniger als `nachkaufUnterStueck` = 5 Stück), kauft der Verwalter wenigstens die Zutaten für 5 Stück, solange die Kasse reicht, und meldet „Verwalter kauft nur das Nötigste“ (höchstens einmal je Spieltag und Betrieb). Die **Rücklage** zählt jetzt wie die KI alles, was erst der Jahresabschluss zahlt: Löhne, Wächter und Unterhalt der Betriebe, Schiffe, Wohnhaus, Hauswächter, Haushalt und Ausbildung (`Stadtwirtschaft.OffeneJahreskosten`, dieselbe Abfrage für Verwalter und KI; die KI zählt damit auch den Schiffsunterhalt). Tests in `LogistikTests`: Kasse 50 unter und 40 über der Rücklage – 4 Jahre Umsatz, kein Bankrott (ohne Mindestkauf schon im 1. Jahr kein Umsatz).

Gemessen auf main `9022b49` + Commit `9f65f38`, `messen bericht 20 30` (1.320 Partien, keine mit Fehler), JSON in `docs/messungen/balancing-2026-10-29-zutateneinkauf-nachbesserung.json`; Vergleich mit `balancing-2026-10-29-zutateneinkauf.json` (Stand `403991d`). Bis Jahr 5 sind alle Berufe auf den Gulden gleich (die neue Regel greift in der Messung erst später, über die größere Rücklage und die KI mit Schiffen). Nach 20 Jahren, alles im Rauschen (Unterschiede unter dem Fehler beider Mittel zusammen):

| Beruf | vorher | neu (± Fehler) | Abstand zum Mittel vorher → neu |
|---|---|---|---|
| Schmied | 37.867 | 37.408 ± 1.813 | +7,8 → +6,5 % |
| Tischler | 39.460 | 38.467 ± 1.972 | +12,9 → +9,9 % |
| Steinmetz | 38.517 | 38.599 ± 1.348 | +9,9 → +10,3 % |
| Alchimist | 34.534 | 36.241 ± 1.712 | −2,8 → +2,8 % |
| Wirt | 36.761 | 36.870 ± 2.032 | +4,3 → +4,8 % |
| Prediger | 38.450 | 38.591 ± 1.455 | +9,7 → +10,2 % |
| Dieb | 30.072 | 29.498 ± 1.233 | −17,0 → −18,7 % |
| Parfumeur | 38.370 | 37.008 ± 1.427 | +9,4 → +5,2 % |
| Geldleiher | 30.638 | 31.354 ± 931 | −15,2 → −12,8 % |
| Gardist | 29.375 | 29.719 ± 786 | −19,2 → −18,0 % |

- Außerhalb ±15 % noch Dieb (−18,7 %) und Gardist (−18,0 %); der Geldleiher ist wieder darin. Bankrott unverändert (ein Wirt, sonst keiner).
- KI-Stärke: KI ÷ Bezug Median 1,10 (vorher 1,17), Bezug 72.502 (vorher 73.004), KI-Häuser 83.800 (vorher 84.533); unter „Schwer“ 1,64 (vorher 1,75). Messstadt mit 8 Häusern 71.376 je Haus (vorher 71.131).

## Gauner-Regeln (PR #247)

Zwei Regeln aus Balancing 3, entschieden vom Nutzer am 29.10.2026 (Umsetzung in `docs/bereiche/kern.md`, „Gauner-Regeln“; **Datenversion 64**):

1. **Die Streife fasst Taschendiebe:** Fangchance je Diebesstunde × (1 + `wache.patrouille.taschendiebFang` × Schutz der Streife), `taschendiebFang` = 5. Der Schutz ist derselbe wie nachts (`schutzJeWachmann` 0,025 je Wachmann, Wachhunde und Streifengänger, Deckel 0,4): ein Wachhaus mit vier Gesellen 0,1 → × 1,5, zwei → × 2, höchstens × 3. Es zählt die Streife der ganzen Stadt, auch die Wache des Hauses, dem die Diebe dienen; Beweis und Kopfgeld bekommt sie für die eigenen Leute nicht. Keine neuen Würfe.
2. **Völkerboni** bei Dieb, Gardist und Geldleiher ±2 % statt ±5 % (Halbling-Dieb +2, Zwerg-Dieb −2; Zwerg-Geldleiher +2; Mensch-Gardist +2, Elb und Halbling −2). Die übrigen Boni bleiben.

Die Buße bleibt 3× des Schadens (`justiz.busseFaktor`): Der Vorschlag 2× ist verworfen, weil die Stadtkasse schon unter dem Ziel liegt.

**Gemessener Stand:** main `3a65946` = „vorher“, dazu dieser Branch `07d2b55` = „nachher“. `messen bericht 20 30` (je 1.320 Partien, keine mit Fehler) → `docs/messungen/balancing-2026-10-29-gauner-vorher.json` und `…-gauner.json`; Völker `messen bericht 20 30 --teile=2 --voelkerberufe=alle` (je 1.200 Partien) → `…-gauner-voelker-vorher.json` und `…-gauner-voelker.json`. Der Vorher-Lauf gibt Wert für Wert dasselbe wie der Lauf von Balancing 3 mit `3ff0d04`.

| | vorher | nachher |
|---|---|---|
| Fänge je Jahr, Dieb (ausgewogen) ohne / mit Wachhaus | 0,48 / 0,49 | 0,59 / 0,79 |
| Gewinn je Jahr, Dieb ohne / mit Wachhaus | 2.556 / 2.859 (+12 %) | 2.552 / 2.760 (+8 %) |
| Reinvermögen nach 20 Jahren, Dieb ohne / mit Wachhaus | 30.675 / 41.690 | 30.128 / 35.930 |
| Dieb wagemutig ohne / mit Wachhaus, Gewinn je Jahr | 3.023 / 2.971 | 2.991 / 2.966 |
| Berufe im Band ±15 % (ein Betrieb, Mensch) | 10/10 (−9,9 … +7,3 %) | **10/10 (−10,6 … +7,2 %)** |
| Dieb / Gardist / Geldleiher (Mensch), Reinvermögen nach 20 Jahren | 30.675 / 35.787 / 33.723 | 30.128 / 33.094 / 33.746 |
| Abstand zum Mittel | −9,9 / +7,3 / +0,4 % | −10,6 / −0,5 / +1,7 % |
| Gardist bis Bürger (Ø Jahre; Bürger wurden alle 30, davon im Ziel 8–12) | 8,9 (30 im Ziel) | 9,3 (28 im Ziel) |
| Kopfgeld des Gardisten je Jahr | 52 | 47 |
| Dieb wagemutig geführt (nicht im Mittel) | 28.783 (−16,3 %) | 26.977 (−21,4 %) |
| Stadtkasse, Mittel aller Jahre (Greybox / Probestadt) | −830 / −3.501 | −833 / −3.473 |

Der Gardist (Mensch) verliert 7,5 % durch seinen kleineren Bonus (+5 → +2 %), nicht durch die Regel; er bleibt im Band. Beute und Sold sind deshalb nicht geändert.

**Wirkung der Streife:** Mit Wachhaus fängt die Wache 60 % mehr Taschendiebe, der Dieb verliert dadurch etwa 100 Gulden im Jahr und 14 % seines Vermögens nach 20 Jahren gegenüber vorher. Ein Fang kostet wenig (einen Anfänger und eine Spur), darum verdient der Dieb mit Wachhaus in der Stadt weiter etwas mehr als ohne. Das liegt nicht am Schutz der Streife für sein eigenes Haus: Proben mit `--teile=7`, in denen die Streife die Diebesbetriebe (Probe A) bzw. dazu das Wohnhaus eines Diebshauses (Probe B) nicht schützt, ändern nichts bzw. wenig: **A hat keine Wirkung** (Wert für Wert gleich wie ohne Probe – die KI greift Schmugglerlöcher praktisch nie an), **B bringt nur −3 %** (Dieb mit Wachhaus Gewinn 2.760 → 2.679, Vermögen nach 20 Jahren 35.930 → 34.872; ohne Wachhaus 2.552 / 30.128). **Der Vorsprung ist klein und zum Teil Streuung:** Ohne Wachhaus gibt es eine Ausreißer-Partie (Beute 627, Gewinn 324, Vermögen J20 7.517, im Vorher-Lauf genauso). Ohne sie ist die Beute gleich (≈ 3.841 gegen 3.836), der Gewinn mit Wachhaus ≈ +5 % (Median +2 %, Median der Beute ohne Wachhaus sogar höher), und der Rest kommt vom oberen Rand (q90 des Gewinns 2.948 gegen 3.334). Gewählt ist darum keine der Proben (Entscheidung des Teamleiters).

**Völker** (Abstand des Zuwachses zum Menschen desselben Berufs, 30 Startwerte; der Mensch ist bei Dieb und Geldleiher ohne Bonus, beim Gardisten jetzt +2 statt +5 %):

| Beruf | Zwerg | Elb | Halbling |
|---|---|---|---|
| Dieb, vorher → nachher | −11,5 → −0,9 % | +2,7 → +1,8 % | +41,6 → +35,5 % |
| Gardist | −9,8 → −1,7 % | −28,0 → −16,3 % | −23,2 → −11,5 % |
| Geldleiher | +27,6 → +21,1 % | −2,2 → −2,0 % | +18,6 → +17,5 % |

Mittel über alle zehn Berufe gegen Menschen: Zwerg +7,8 → +9,1 %, Elb −3,3 → −1,6 %, Halbling +0,6 → +1,1 %. Halbling-Dieb und die Halbling- und Zwerg-Geldleiher bleiben vorn; beim Halbling-Geldleiher (ohne Bonus) und dem größten Teil des Halbling-Diebs wirkt etwas anderes als der Bonus (Familie, Talente, Meinungen; offen in kern.md).

## Fahrzeit nach Weglänge (PR #282)

*Zwischenstand: Die Zahlen dieses Abschnitts gelten für Köln mit einem Markt. Überholt durch „Mehrere Marktplätze“ und die folgenden Abschnitte; den Endstand gegen main fasst „Endabnahme gegen main und Ausbau“ zusammen.*

Entscheidung des Nutzers (31.10.2026): Der Kern rechnet die Karren-Fahrzeit nach Weglänge und Karrenart, mit Steigung und Belag – Kern und Bild sollen übereinstimmen, die Ware kommt, wenn der Karren sichtbar ankommt. Vorher: fest 30 bzw. 120 Minuten, in Köln fuhr der Karren sichtbar 4- bis 15-mal so lange.

**Regel (Datenversion 65):** `logistik.karren.<Art>.tempo` (Meter je Sekunde bei Tempo 1: Handkarren 1,0, Ochsenkarren 0,8, Pferdekarren 1,3; seit Datenversion 117 alle ×1,1), `logistik.weglaenge` (mindestMinuten 10, hoechstMinuten 360), `wegebau.ausbauHoechstens` 1,15. Fahrzeit = Σ Länge × Zeitfaktor ÷ (Tempo × 900/1140 m je Spielminute) + Furt (5) und Fähre (30), auf ganze Minuten, zwischen 10 und 360. Zeitfaktor = Steigung (ab 6 % je Prozentpunkt 5 % länger, höchstens ×3) × Belag (Bezugstempo ÷ Tempo des Stücks, nie unter 1 ÷ 1,15: Pflaster ×0,87 statt ×0,85, Kies ×0,89, Trampelpfad ×1,21). Die Umrechnung nimmt die Standard-Rundendauer (15 Minuten), nicht die eingestellte. Ohne Karte, Platz oder Weg die feste Zeit; Daten ohne `weglaenge` (alle Spielstände bis Datenversion 64 bringen ihre Daten mit) fahren genau wie vorher. Mindestdauer: Anspannen und Einreihen, wirkt erst unter 8 m Weg. Höchstdauer: Ein Karren soll an einem Arbeitstag (8–20 Uhr) wenigstens einmal hin und zurück kommen; darüber fährt er im Bild trotzdem in seinem Tempo weiter (das Profil wird nie gestaucht, Darstellung 31.10.2026), kommt nach dem Verkauf an und kehrt sofort um. Die KI rechnet die Ersparnis eines Wegausbaus mit denselben Zeiten (an der Höchstdauer spart ein Ausbau nichts).

**Fahrzeiten** (`messen karren`, Start „Schwer“ mit allen KI-Häusern; eben, Minuten je Weg):

| Karte, Arbeitsort | Betriebe | Länge Ø (min–max) | fest | Handkarren | Ochsenkarren | Pferdekarren | an der Höchstdauer |
|---|---|---|---|---|---|---|---|
| Greybox, Werkstatt | 4 | 39 m (22–89) | 30 | 50 (28–113) | 62 | 38 | 0 von 24 Fahrten |
| Greybox, Umland | 3 | 116 m (98–136) | 120 | 147 | 184 (155–216) | 113 | 0 von 18 |
| Köln, Werkstatt | 8 | 178 m (80–292) | 30 | 225 (102–360) | 281 | 173 | 10 von 48 |
| Köln, Umland | 7 | 411 m (369–450) | 120 | 521 → 360 | 651 → 360 | 401 → 360 | 40 von 42 |

Die alten festen Zeiten entsprechen einem Weg von etwa 24 m (Handkarren, 30 Minuten) bzw. 76 m (Ochse, 120 Minuten). In der Greybox liegen drei der vier Werkstätten so nah (22–24 m), in Köln keine.

**Messung:** vorher main `24963d29` (dazu nur der Test-Schalter `--rotationen`), nachher dieser Branch `9c2bdd85`. Greybox `messen bericht 20 20 --teile=1,3,5 --fairness=greybox --rotationen=1` (260 Partien), Köln `messen bericht 20 10 --teile=3 --fairness=koeln --rotationen=1` (10 Partien; der Wohnhausplatz wirkt nicht, eine Rotation genügt) → `docs/messungen/balancing-2026-10-31-fahrzeit-{vorher,nachher}-{greybox,koeln}.json`. Keine Partie mit Fehler.

**Greybox:** Die Berufe mit einem Betrieb (Werkstatt am Weinmarkt, 24 m, 31 statt 30 Minuten) bleiben im Band ±15 % (Mittel des Zuwachses 28.838 → 29.551); der Steinmetz gewinnt (30.565 → 34.955), weil der Steinmetz der KI schwächer wird. Wer expandiert, verliert: KI-Häuser nach 20 Jahren 79.030 → 62.312 (−21 %), Bezugsspieler mit KI-Strategie 68.066 → 52.239 (KI ÷ Bezug bleibt 1,08), „Schwer“ 119.993 → 90.802. Die Lage entscheidet: Eisenbart (Werkstatt 22 m, Grube 98 m) 86.944 → 85.035, Eichwald (22 m, Holzschlag 115 m) 64.773 → 54.457, **Kieselbach (Maurerei 89 m, Steinbruch 136 m) 85.373 → 47.446 (−44 %)**.

**Köln kippt:** Ein Karren schafft dort ein bis zwei Fahrten im Spieljahr; die fernen Werkstätten stehen im ersten Jahr zu 95 % still (der Verwalter fährt zuerst Zutaten holen und ist zehn Stunden unterwegs), danach 15–70 % (`messen karren koeln --jahre=3`).

| Haus (20 Jahre) | Volk, Beruf | vorher | nachher | Variante Höchstdauer 60 |
|---|---|---|---|---|
| Spieler (ein Betrieb, 228 m) | Mensch Schmied | 31.199 | 6.939 | 28.323 |
| Overstolz (233 m) | Zwerg Schmied | 89.862 | 6.634 | 55.057 |
| Hardevust (131 m) | Elb Tischler | 57.095 | 9.228 | 44.440 |
| Lyskirchen (80 m) | Halbling Steinmetz | 78.875 | 39.939 | 56.858 |
| Gryn (107 m) | Mensch Alchimist | 83.008 | 28.072 | 61.757 |
| Scherfgin (121 m) | Mensch Schmied | 60.903 | 25.172 | 42.035 |
| Mommersloch (229 m) | Halbling Wirt | 80.951 | 3.517 | 48.338 |
| Kleingedank (292 m) | Mensch Tischler | 64.430 | 3.106 (1 bankrott) | 41.824 |

Der Spieler erreicht in Köln den Bürger nach Ø 16,5 statt 10,0 Jahren (0 von 10 im Ziel 8–12).

**Stellschrauben, als Datenvarianten gemessen** (Köln wie oben, Greybox `--teile=3`, je 10 Startwerte; Reinvermögen nach 20 Jahren, Spieler / KI-Häuser im Mittel):

| Variante | Köln Spieler / KI-Häuser | Köln Bürger (Ø Jahr) | Greybox Spieler / KI-Häuser | schnellster Karren im Bild (Köln) |
|---|---|---|---|---|
| vorher (feste Zeit) | 31.199 / 73.589 | 10,0 | 34.779 / 79.030 (20 Startwerte) | bis über 12 m/s |
| **gebaut: Höchstdauer 360** | 6.939 / 16.524 (1 bankrott) | 16,5 | 34.825 / 62.312 (20 Startwerte) | 1,6 m/s (Ochse Umland, gekappt) |
| Höchstdauer 120 | 13.557 / 27.057 | 14,7 | 36.514 / 66.871 | 4,8 m/s |
| Höchstdauer 60 (Umland schneller als früher) | 28.323 / 50.044 | 11,7 | 37.811 / 75.438 | 9,5 m/s |
| je Arbeitsort höchstens doppelte feste Zeit (Werkstatt 60, Umland 240; Versuch im Code, nicht gebaut) | 22.613 / 42.329 | 12,6 | 34.970 / 66.840 | 6,2 m/s (Werkstatt 292 m) |
| Ladung ×3 (alle Karren) | 5.342 / 18.959 (1 bankrott) | 18,5 | 35.322 / 61.424 | 1,6 m/s |
| Tempo ×4 (entspricht 60 Minuten je Runde) | 22.083 / 57.088 | 12,0 | 42.786 / 91.014 | 5,2 m/s (oder 1,3 m/s bei 60 Minuten je Runde) |

Die Greybox-Zeilen der Varianten haben 10 Startwerte, vorher und nachher 20; Messdateien der Varianten nicht im Repository (Versuche).

Mehr Ladung hilft nicht: Es fehlt nicht Laderaum, sondern die Werkstatt wartet stundenlang auf Zutaten, die erst mit dem Karren kommen. Ein Ausgleich in den Wirtschaftswerten (Ladung, Karrenpreise) kann die sieben- bis zwölffache Fahrzeit in Köln nicht auffangen; das ist eine Designfrage (Höchstdauer, Lage der Plätze bzw. weitere Märkte in Köln, Rundendauer) und liegt beim Teamleiter. Bis dahin bleiben die Werte wie gebaut (Höchstdauer 360). **Empfehlung des Kerns:** die Höchstdauer je Arbeitsort an die alte feste Zeit binden (höchstens doppelt so lang: Werkstatt 60, Umland 240 Minuten; kleine Kern-Änderung) und Köln im Leveldesign kürzere Wege geben (Plätze näher am Markt oder weitere Märkte) – dann greift die Grenze selten, und die Karren fahren fast überall in ihrem Tempo. **Entschieden (Nutzer, 31.10.2026):** mehrere Märkte in Köln, keine feste Deckelung – siehe „Mehrere Marktplätze“.

## Mehrere Marktplätze (PR #282)

*Zwischenstand: Die Lage der Plätze ist überholt durch „Märkte an den Enden der Mauer und in Deutz“ und „Hausreihe vor dem Tor“; die Regel (ein Stadtmarkt, nächster Platz, Platz als Kreuzung) gilt weiter.*

Entscheidung des Nutzers (31.10.2026): Köln bekommt mehrere Märkte – **Alter Markt, Heumarkt, Neumarkt**, Namen wie in Köln, die Lage so, dass die Wirtschaft passt. Ziel: Reinvermögen nach 20 Jahren in Köln wieder etwa wie vorher (Spieler rund 30.000, KI-Häuser im früheren Rahmen, kein Bankrott). Die feste Deckelung der Fahrzeit (Werkstatt 60 / Umland 240) ist nicht gewählt.

**Regel (Kern, keine neue Datenversion):** Eine Stadt hat einen Markt mit mehreren Plätzen – gemeinsame Preise, gemeinsamer Bestand. Ein Karren fährt zum nächsten Platz (kürzester Weg über die Karrenstraßen, nach den Kosten der Wegwahl; bei Gleichstand der erste der Karte). Ein Marktplatz ist eine Kreuzung: Karrenstraßen, die ihn berühren, sind über das Pflaster mit seiner Mitte verbunden (ab Datenversion 65; alte Spielstände rechnen auf ihrem alten Netz). Greybox, Probestadt und Messstadt rechnen wie vorher (die Greybox-Messung unten ist auf die Gulden gleich).

**Wo die Plätze stehen:** Eine Suche über alle Stellen an Karrenstraßen (je Stelle ein Probe-Grundstück und sein Karrenweg zum nächsten Platz) zeigte: Werkstattwege um 24 m (= die alte feste Zeit von 30 Minuten für den Handkarren) gibt es nur an den Ecken von Kreuzungen, eine je Ecke. Darum Heumarkt (0 | 0, Severinstraße, Brückenstraße und Schildergasse enden an ihm), **Alter Markt** (37 | 57) am Rhein (Rheingasse/Bayenstraße), **Neumarkt** (−34 | 57) im Westen (Hohe Straße/Weyerstraße/Bayenstraße); die acht Startgrundstücke an den Ecken, die Werkstatt zum Platz hin (Spieler am Heumarkt, vier KI-Häuser am Neumarkt, drei am Alter Markt). Mit dem einen Heumarkt waren drei Plätze bestenfalls bei Werkstatt Ø 76 Minuten gewesen, wenn die Startgrundstücke bleiben (gesucht über 240 Stellen).

**Fahrzeiten** (`messen karren koeln`, Handkarren eben):

| Köln | Werkstatt: Weg Ø (min–max) | Handkarren | an der Höchstdauer | Umland: Weg Ø (min–max) | an der Höchstdauer |
|---|---|---|---|---|---|
| ein Markt (Branch 42f4197c) | 178 m (80–292) | 225 min | 10 von 48 Fahrten | 411 m (369–450) | 40 von 42 |
| drei Marktplätze | 22 m (21–22) | 27 min | 0 von 48 | 327 m (286–369) | 28 von 42 |

**Wie stark der Werkstattweg wirkt** (Versuch im Code, nicht gebaut: Köln mit einem Markt, Werkstattfahrten auf höchstens n Minuten gekappt, Umland 360; 10 Startwerte, 20 Jahre): Werkstatt 30 → Spieler 31.693, KI-Häuser Ø 53.068; 45 → 26.846 / 43.018; 60 → 24.613 / 36.289. Das Spielerziel braucht also die alte Werkstattzeit; das Umland drückt vor allem die KI-Häuser (sie haben ein Umland).

**Messung** (`messen bericht 20 n --teile=3 --fairness=<karte> --rotationen=1`, Reinvermögen nach 20 Jahren, Mittel; keine Partie mit Fehler). Alle drei Spalten gegen denselben main 6ab07bdf (eingemergt; origin/main stand während der Messung bei c393d5a0, nur Ton dazu): **vorher** = main 6ab07bdf (feste Fahrzeit; main kennt `--rotationen` nicht, darum alle 8 bzw. 4 Rotationen – der Wohnhausplatz wirkt nicht; die Mittel sind auf die Gulden gleich mit `balancing-2026-10-31-fahrzeit-vorher-*.json` auf 24963d29), **Branch** = 42f4197c mit main 6ab07bdf (b37d4b6c, nur zum Messen), **nachher** = dieser Branch (Köln 41ccad30, Greybox f56b6f5f; dazwischen nichts, was mit Datenversion 65 anders rechnet) → `docs/messungen/balancing-2026-10-31-maerkte-{branch,nachher}-{koeln,greybox}.json`.

| Karte | | vorher (fest) | Branch (ein Markt) | nachher (drei Plätze) |
|---|---|---|---|---|
| Köln (10 Startwerte; vorher 80 Partien) | Spieler | 31.199 | 7.170 | **33.919** |
| | KI-Häuser Ø (kleinstes Haus) | 73.589 (57.095) | 16.832 (2.665) | **57.238** (39.124) |
| | Bankrott | 0 | 1 | **0** |
| | Spieler Bürger: Ø Jahr (im Ziel 8–12) | 10,0 (56 von 80) | 18,3 (0 von 10) | **10,0 (10 von 10)** |
| Greybox (20 Startwerte; vorher 80 Partien) | Spieler | 34.779 | 34.588 | 34.588 |
| | KI-Häuser Ø | 79.030 | 61.624 | 61.624 |
| | Bankrott | 0 | 0 | 0 |

Köln je Haus (vorher / Branch / nachher): Overstolz (Zwerg Schmied) 89.862 / 6.378 / 71.421, Hardevust (Elb Tischler) 57.095 / 10.117 / 51.862, Lyskirchen (Halbling Steinmetz) 78.875 / 39.549 / 54.019, Gryn (Mensch Alchimist) 83.008 / 30.074 / 74.930, Scherfgin (Mensch Schmied) 60.903 / 26.062 / 39.124, Mommersloch (Halbling Wirt) 80.951 / 2.980 / 58.244, Kleingedank (Mensch Tischler) 64.430 / 2.665 (ein Bankrott) / 51.063.

**Befund:** Das Ziel des Spielers ist erreicht (33.919, +9 % gegen vorher – der Weg zum Heumarkt dauert 27 statt 30 Minuten), kein Bankrott, Bürger nach Ø 10,0 Jahren. Die KI-Häuser liegen bei 57.238 (−22 % gegen vorher) – so viel, wie die Fahrzeit nach Weglänge auch in der Greybox kostet (79.030 → 61.624, −22 %). Der Grund ist das Umland: Die Umlandbetriebe liegen draußen an den Landstraßen, 286–369 m vom nächsten Platz, und bleiben fast alle an der Höchstdauer (ein Ochsenkarren schafft in 360 Minuten 227 m); Marktplätze in der Stadt helfen dort nicht. Sollen die KI-Häuser in Köln näher an vorher, wären die Hebel Umlandbetriebe näher an den Toren (Leveldesign) oder eine eigene Grenze fürs Umland (nicht gewählt) – beides Entscheidungen für Teamleiter und Nutzer.

## Eine Strecke für Kern und Bild (PR #282)

Auftrag des Teamleiters (31.10.2026) nach dem Klicktest der Darstellung: Der Karren fährt im Bild im festen Tempo vom Hof über die Gassen bis zum Halt am Pflasterrand, der Kern rechnete vom nächsten Punkt einer Karrenstraße bis zur Platzmitte – in Köln war der Karren 26–34 % früher am Halt (Bild 14–16 m, Kern 21–22 m), am Weinmarkt der Greybox 105 % später (die Gasse führt um das Haus herum), Kieselbach 71 % früher. Ziel: dieselbe Strecke, Abweichung je Betrieb höchstens wenige Prozent, Spieler Köln weiter um 30.000, kein Bankrott.

**Regel (Datenversion 65, keine neue Version – sie kam mit diesem Branch):** Die Strecke beginnt am Halteplatz des Modells (`karrenAnker` im Katalog = „Anker_Karren“ der glb), führt bei einer Werkstatt zum Hof (Mitte des Vorplatzes), von dort gerade zum nächsten Weg der Karte jeder Klasse (der Hofweg, den das Bild zeichnet) und über das Netz aller Wege bis zum Halt 3,5 m vor dem Pflaster; zurück derselbe Weg. Steht der Karren schon am Platz (im Haltquadrat), hält er sofort (Mindestdauer); liegt der Hof näher am Pflaster als am nächsten Weg, fährt er wie im Bild gerade zum Platz (beides nur bei Neubauten nah am Platz, Befunde der Prüfung). Gassen kosten für die Wahl des Weges je Meter das Doppelte, Fußwege und Leinpfade das Vierfache – die Fahrzeit rechnet weiter nur Länge, Steigung und Belag (Gassen haben ab Werk einen langsameren Belag). Unter mehreren Plätzen der mit den kleinsten Kosten bis zum Halt. Die Darstellung fährt die Punkte des Kerns (`Stadtwirtschaft.Karrenverlauf`). Alte Daten rechnen wie vorher.

**Karten nachjustiert** (die gemeinsame Strecke allein verschob die Wirtschaft deutlich: Köln Spieler 39.803, +17 %, weil die Werkstattwege auf 13–16 m schrumpften; Greybox Spieler 22.267, −36 %, weil der Weinmarkt-Karren jetzt 50 m um das Haus fährt):

| Karte | Änderung | Werkstattwege vorher → nachher (Handkarren) |
|---|---|---|
| Greybox | neues **Weinmarktgässchen** (2,4 m) vom Hof nach Osten und zwischen Grundstück und Markt zur Westgasse | Weinmarkt 24 → 20 m (31 → 30 min; ohne Gässchen 50 m, 71 min), Eisenbart 22 → 18, Eichwald 22 → 11, Kieselbach 89 → 26 m (113 → 38 min) |
| Köln | Stadtskript: Startgrundstücke 36 statt 28 m vom nächsten Platz (`ZielAbstand`); ein Kulissenhaus weniger, 52 statt 51 Bauzonen | 21–22 → 20–24 m (27–28 → 25–30 min, der Spieler 30 wie die alte feste Zeit) |

**Fahrzeiten** (`messen karren`, Start „Schwer“, eben, Handkarren / Ochsenkarren):

| Karte, Arbeitsort | Betriebe | Länge Ø (min–max) vorher → nachher | Handkarren Ø | an der Höchstdauer |
|---|---|---|---|---|
| Greybox, Werkstatt | 4 | 39 (22–89) → 19 m (11–26) | 50 → 24 min | 0 von 24 |
| Greybox, Umland | 3 | 116 (98–136) → 100 m (83–121) | 147 → 127 min | 0 von 18 |
| Köln, Werkstatt | 8 | 22 (21–22) → 22 m (20–24) | 27 → 27 min | 0 von 48 |
| Köln, Umland | 7 | 327 (286–369) → 307 m (279–336) | 415 → 388 min | 28 → 26 von 42 |
| Probestadt, Werkstatt | 3 | 31 (30–32) → 23 m (22–24) | 40 → 30 min | 0 von 18 |

**Messung** (`messen bericht 20 n --teile=3 --fairness=<karte> --rotationen=1`, Reinvermögen nach 20 Jahren, Mittel; keine Partie mit Fehler): **vorher** = dieser Branch vor der Änderung (Köln 41ccad30, Greybox f56b6f5f, siehe „Mehrere Marktplätze“), **nachher** = c10fc194 (mit den Befunden der Prüfung; vor ihnen 4a8883ed: Köln Spieler 32.393, KI-Häuser 54.561, Greybox gleich); beide auf main c393d5a0 (eingemergt; origin/main stand danach bei 2c5275c8, nur Ton) → `docs/messungen/balancing-2026-10-31-strecke-{koeln,greybox}.json`.

| Karte | | vorher | nur gemeinsame Strecke | nachher (Karten nachjustiert) |
|---|---|---|---|---|
| Köln (10 Startwerte) | Spieler | 33.919 | 39.803 | **32.425** |
| | KI-Häuser Ø (kleinstes) | 57.238 (39.124) | 59.826 (47.883) | **54.793** (42.800) |
| | Bankrott | 0 | 0 | **0** |
| | Spieler Bürger: Ø Jahr (im Ziel 8–12) | 10,0 (10 von 10) | 9,3 (10 von 10) | **10,4 (10 von 10)** |
| Greybox (20 Startwerte) | Spieler | 34.588 | 22.267 | **35.151** |
| | KI-Häuser Ø (kleinstes) | 61.624 (43.592) | 72.548 (60.694) | **72.543** (53.704) |
| | Bankrott | 0 | 0 | **0** |
| | Spieler Bürger: Ø Jahr (im Ziel 8–12) | 11,0 (16 von 20) | 12,2 (13 von 20) | **9,5 (20 von 20)** |

Köln je Haus (vorher / nachher): Overstolz 71.421 / 70.492, Hardevust 51.862 / 42.871, Lyskirchen 54.019 / 59.052, Gryn 74.930 / 57.429, Scherfgin 39.124 / 53.185, Mommersloch 58.244 / 57.722, Kleingedank 51.063 / 42.800. Greybox: Eisenbart 85.002 / 89.008, Eichwald 56.277 / 53.704, Kieselbach 43.592 / 74.916.

`messen 30 20 greybox` (Dynastie Eisenbart, 30 Jahre, 20 Startwerte), vorher 1f0e80ad / nachher 4a8883ed: Vermögen Ø 208.680 → 210.363, Eichwald 156.787 → 169.334, Kieselbach 115.258 → 194.002; bankrott 0 / 0. `messen 30 20` ohne Karte rechnet mit fester Fahrzeit (keine Strecke) und bleibt gleich.

**Befund:** Kern und Bild fahren dieselbe Strecke (Abweichung nur die Rundung des Kerns auf ganze Minuten, Test `KarrenwegTests`). Mit den nachjustierten Karten bleibt der Spieler in beiden Städten im Ziel (Köln 32.425, −4,4 %; Greybox 35.151, +1,6 %), kein Bankrott, Bürger im Ziel. Die KI-Häuser der Greybox gewinnen 18 % – fast ganz Kieselbach (+72 %): Sein Karren fuhr im Kern bisher 89 m außen herum, im Bild schon immer 26 m über seine Gasse; jetzt rechnet der Kern, was man sieht. In Köln verlieren die KI-Häuser 4 % (Werkstattwege 25–30 statt 27–28 Minuten, die Umlandwege etwas kürzer). Die Klicktests (Tempo 1) zeigen je Werkstatt −1 bis +2 % gegen die Kernzeit (Köln, Greybox, Probestadt; vorher −34 bis +105 %), gesehene Fahrten 1,00 m/s (auf Gassen 0,85 m/s, wie der Kern); im Umland gleiche Längen, die Zeit kappt der Kern bei 360 Minuten.

## Märkte an den Enden der Mauer und in Deutz (PR #282)

*Zwischenstand: Alter Markt und Heumarkt rückten danach eine Hausreihe vom Tor ab („Hausreihe vor dem Tor“).*

Entscheidung des Nutzers (31.10.2026, ersetzt die Lage aus „Mehrere Marktplätze“): Köln hat zwei Märkte innerhalb des Mauerhalbkreises an seinen Enden, wo er auf den Rhein trifft, und den dritten in Deutz. Namen wie bisher (Vorschlag des Teamleiters): **Alter Markt** im Norden hinter dem Kunibertstor (37 | −125), **Heumarkt** im Süden hinter dem Bayentor (37 | 125), **Neumarkt** in Deutz an der Kreuzung von Deutzer Freiheit und Kirchstraße (170 | 6). Die Namen stehen nur im Stadtskript (`Koeln.Maerkte`, mit dem Dativ für den Werkstattnamen), die Kennungen folgen der Lage. Ziel wie bisher: Spieler nach 20 Jahren um 30.000, KI-Häuser im bisherigen Rahmen, kein Bankrott. Keine Änderung an Kern, Daten oder Spielstand – nur die Karte.

**Karte** (Leveldesign, Einzelheiten in `docs/LEVELDESIGN.md`, Abschnitt Köln): Startgrundstücke an den Straßen, die auf die Plätze führen, je Straßenseite eins, 36 m vom nächsten Platz – der Spieler und zwei KI-Häuser am Heumarkt (Rheingasse, Kartäuserwall), zwei am Alter Markt (Rheingasse), drei in Deutz (Kirchstraße, Freiheit). Der Spieler liegt 38 m vom Platz (innerhalb der ±10 % der Prüfung), damit sein Werkstattweg wie bisher 24 m (30 Minuten, die alte feste Zeit) ist. Platz geschaffen haben: Kran und Zollstelle südlich des Hafens, der Duffesbach als Graben vor der Südmauer, die Ruine in Deutz im Südosten; am alten Heumarkt im Ursprung laufen Severinstraße, Schildergasse und Brückenstraße zusammen. Die **Umlandbetriebe der KI-Häuser** liegen nicht mehr an Aachener, Venloer und Luxemburger Straße (von dort wären es über die Wallstraßen 300–420 m zum nächsten Platz), sondern an Bonner Straße, Mülheimer Weg und Siegburger Straße, jeder etwa gleich weit vom nächsten Platz; die neun Liegenschaften zum Kauf bleiben, wo sie waren. Kein Betrieb fährt über den Rhein: Die drei Deutzer Werkstätten und sechs Umlandbetriebe fahren zum Neumarkt (Test).

**Fahrzeiten** (`messen karren koeln`, Handkarren bzw. Ochsenkarren eben):

| Köln | Werkstatt: Weg Ø (min–max) | Handkarren Ø | an der Höchstdauer | Umland: Weg Ø (min–max) | Ochsenkarren Ø | an der Höchstdauer |
|---|---|---|---|---|---|---|
| vorher (0c614dbf) | 22 m (20–24) | 27 min | 0 von 48 | 307 m (279–336) | 485 min (gefahren höchstens 360) | 26 von 42 |
| nachher | 22 m (20–24), Spieler 24 | 28 min | 0 von 48 | 170 m (150–193) | 269 min | 0 von 42 |

**Messung** (`messen bericht 20 n --teile=3 --fairness=<karte> --rotationen=1`, Reinvermögen nach 20 Jahren, Mittel; keine Partie mit Fehler): **vorher** = 0c614dbf (Messung auf c10fc194, „Eine Strecke für Kern und Bild“), **nachher** = f7d0b501 auf main 2c5275c8 (eingemergt) → `docs/messungen/balancing-2026-10-31-maerkte2-{koeln,greybox}.json`. Dazwischen zwei Fassungen, die nicht gebaut sind (gleicher main):

| Köln (10 Startwerte) | vorher | Fassung 1: Umland 89–184 m, Spieler 21 m | Fassung 2: Spieler 24 m | **nachher**: Umland 150–193 m |
|---|---|---|---|---|
| Spieler | 32.425 | 34.366 | 34.778 | **32.009** |
| KI-Häuser Ø (kleinstes) | 54.793 (42.800) | 66.059 (48.651) | 64.857 (47.150) | **62.000** (40.618) |
| Bankrott | 0 | 1 (Lyskirchen, um Jahr 10) | 0 | **0** |
| Spieler Bürger: Ø Jahr (im Ziel 8–12) | 10,4 (10 von 10) | 10,2 (10 von 10) | 10,0 (10 von 10) | **9,8 (10 von 10)** |

Köln je Haus (vorher / nachher): Overstolz 70.492 / 83.398, Hardevust 42.871 / 44.666, Lyskirchen 59.052 / 63.334, Gryn 57.429 / 75.516, Scherfgin 53.185 / 53.362, Mommersloch 57.722 / 73.107, Kleingedank 42.800 / 40.618. **Greybox** (20 Startwerte, Gegenprobe, die Karte ist unverändert): Spieler 35.151, KI-Häuser Ø 72.543 (53.704), kein Bankrott, Bürger 9,5 (20 von 20) – auf den Gulden wie vorher.

**Befund:** Ziel erreicht – der Spieler bleibt bei 32.009 (−1 %), kein Bankrott, Bürger nach Ø 9,8 Jahren. Die KI-Häuser gewinnen 13 % (62.000, zwischen der Fahrzeit nach Weglänge mit gekapptem Umland, 54.793, und der alten festen Fahrzeit, 73.589): Ihr Umland fährt nicht mehr an der Höchstdauer. Wie stark das Umland auch den Spieler trägt, zeigen die Fassungen dazwischen: Mit Umlandwegen von 89–184 m kamen Erz und Holz so schnell auf den gemeinsamen Markt, dass der Schmied des Spielers mit derselben Werkstatt rund 7 % mehr hatte (34.778); erst mit gleich weiten Umlandwegen um 170 m (Ochsenkarren 4–5 Stunden) liegt er wieder bei 32.000. Der eine Bankrott der Fassung 1 war ein Einbruch beim Ausbau um Jahr 10 (Tiefstwert −984, andere Häuser knapp über null), in den beiden späteren Fassungen kam keiner vor. Drei Liegenschaften zum Kauf im Westen (Kräutergarten am Bach, Steinbruch am Felsenhang, Holzschlag im Eichenforst, 324–426 m) fahren weiter an der Höchstdauer – wie schon vorher für den Ochsenkarren; über alle 16 Umlandbetriebe sind es 8 von 72 Fahrten statt 23.

**Klicktest** (Köln, Tempo 1, Vulkan auf der Grafikkarte, Messzeile `[karren] Profil`): Alle acht Werkstattkarren fahren im Bild den Weg des Kerns (gleiche Länge, 19,8–23,6 m, Anker im Modell 0,00 m vom Start) und kommen −1 bis 0 % gegen die Kernzeit am Halt an (nur die Rundung des Kerns auf ganze Minuten), jeder zu seinem Platz: Heumarkt 3 (Spieler 23,6 m, 30 Minuten), Alter Markt 2, Neumarkt 3. Stände stehen an allen drei Plätzen, ein Klick auf jeden öffnet die gemeinsame Preistafel.

## Hausreihe vor dem Tor (PR #282)

Wunsch des Nutzers (1.11.2026): Die Lage der drei Märkte bleibt, aber Alter Markt und Heumarkt lagen zu nah an der Mauer (der Platz stieß an Wallstraße und Tor). Beide rücken an der Rheingasse 15 m zur Stadtmitte (37 | ±110 statt ±125; der Rand des Platzes 28 statt 13 m vor dem Tor), so dass dazwischen Häuser stehen: zur Stadt hin die Wallstraße und ein Haus, am Rhein zwei Häuser hintereinander (am Heumarkt Einwohnerplätze, am Alter Markt Kulissenhäuser, die auch mit wenigen Rivalen stehen). Deutz ist nach demselben Maßstab geprüft und bleibt, wie es ist (zwischen Neumarkt und Deutzer Mauer stehen nach Norden die Startgrundstücke, nach Süden und Osten Einwohnerplätze). Ziel wie bisher: Spieler um 30.000, KI-Häuser im bisherigen Rahmen, kein Bankrott. Keine Änderung an Kern, Daten oder Spielstand – nur die Karte.

**Karte** (Einzelheiten in `docs/LEVELDESIGN.md`, Abschnitt Köln): Die Startgrundstücke an der Rheingasse ziehen 14–15 m mit; dafür rücken im Norden Trankgasse und Krähenpforte 9 m, Hafen, Kran und Zollstelle 6 m nach Süden. Der Kartäuserwall berührt den Heumarkt nicht mehr – das Grundstück, das an ihm lag (S3, Hardevust), liegt jetzt am Malzbüchel, einer neuen Hauptstraße von der Severinstraße zur Mitte des Heumarkts. Drei Einwohnerplätze am Heumarkt und drei Kulissenhäuser am Alter Markt kommen dazu, ein Einwohnerplatz an der Trankgasse fällt weg (68 statt 66 Einwohnerplätze, 8 statt 5 Kulissenhäuser); 52 Bauzonen, Kapazität 7.487 statt 7.746 Felder (80 % frei nach der Pflicht).

**Fahrzeiten** (`messen karren koeln`, Handkarren bzw. Ochsenkarren eben):

| Köln | Werkstatt: Weg Ø (min–max) | Handkarren Ø | an der Höchstdauer | Umland: Weg Ø (min–max) | Ochsenkarren Ø | an der Höchstdauer |
|---|---|---|---|---|---|---|
| vorher (e32f607a) | 22 m (20–24), Spieler 24 | 28 min | 0 von 48 | 170 m (150–193) | 269 min | 0 von 42 |
| nachher | 22 m (20–24), Spieler 24 | 27 min | 0 von 48 | 173 m (151–193) | 273 min | 0 von 42 |

Je Betrieb ändern sich nur drei Wege: Hardevust 24 → 21 m (über den Malzbüchel statt den Kartäuserwall), Lyskirchen 23 → 22 m und der Kräutergarten Gryn an der Bonner Straße 150 → 168 m (der Heumarkt liegt weiter vom Severinstor); die übrigen Umlandbetriebe fahren nach Deutz.

**Messung** (`messen bericht 20 n --teile=3 --fairness=<karte> --rotationen=1`, Reinvermögen nach 20 Jahren, Mittel; keine Partie mit Fehler): **vorher** = f7d0b501 (Messung „Märkte an den Enden der Mauer und in Deutz“, auf main 2c5275c8), **nachher** = 1b598be0 auf main 2c5275c8 (eingemergt) → `docs/messungen/balancing-2026-11-01-hausreihe-{koeln,greybox}.json`.

| Köln (10 Startwerte) | vorher | **nachher** |
|---|---|---|
| Spieler (Median; Fehler des Mittels) | 32.009 (29.993; ±2.205) | **31.222** (31.194; ±1.398) |
| KI-Häuser Ø (kleinstes) | 62.000 (40.618) | **63.526** (50.462) |
| Bankrott | 0 | **0** |
| Spieler Bürger: Ø Jahr (im Ziel 8–12) | 9,8 (10 von 10) | **9,5 (10 von 10)** |

Köln je Haus (vorher / nachher): Overstolz 83.398 / 81.379, Hardevust 44.666 / 58.007, Lyskirchen 63.334 / 54.216, Gryn 75.516 / 76.595, Scherfgin 53.362 / 56.367, Mommersloch 73.107 / 67.655, Kleingedank 40.618 / 50.462. Eine erste Fassung mit Einwohnerplätzen auch am Alter Markt (22edd3b2, nicht mehr gebaut) ergab Spieler 30.192, KI-Häuser Ø 63.605 (51.532), kein Bankrott – die Kulissen ändern nur den Fußverkehr der Wege dort und damit den Verlauf der Partien. **Greybox** (20 Startwerte, Gegenprobe, die Karte ist unverändert): Spieler 35.151, KI-Häuser Ø 72.543 (53.704), kein Bankrott, Bürger 9,5 (20 von 20) – auf den Gulden wie vorher.

**Befund:** Ziel erreicht – der Spieler liegt bei 31.222 (−2 %, weit unter dem Fehler des Unterschieds von ±2.611; der Median 31.194), kein Bankrott, Bürger nach Ø 9,5 Jahren; die KI-Häuser +2 % gegen den Zwischenstand f7d0b501 (63.526 gegen 62.000) – **gegen main (feste Fahrzeit, 73.589) aber −14 %**; dieser Vergleich fehlte hier zuerst (Befund M1 der Prüfung vom 1.11.2026), siehe „Endabnahme gegen main und Ausbau“. Am deutlichsten gewinnen gegen f7d0b501 die beiden Tischler (Hardevust +30 %, Kleingedank +24 %, je etwa das Doppelte des Fehlers des Unterschieds; gegen main +2 % bzw. −22 %), damit hat das schwächste KI-Haus 50.462 statt 40.618; Hardevust fährt jetzt 21 statt 24 m, Kleingedanks Wege sind gleich – die Ursache ist nicht untersucht. Alle übrigen Unterschiede gegen f7d0b501 liegen in der Streuung (Lyskirchen −14 %, Mommersloch −7 %, je etwa ein bis anderthalb Fehler des Unterschieds); gegen main verliert Lyskirchen 31 % (siehe „Endabnahme gegen main und Ausbau“).

**Klicktest** (Köln, Tempo 1, Vulkan auf der Grafikkarte, Messzeile `[karren] Profil`): Alle acht Werkstattkarren fahren im Bild den Weg des Kerns (gleiche Länge, 19,8–23,6 m, Anker im Modell 0,00 m vom Start) und kommen −1 bis +2 % gegen die Kernzeit am Halt an (nur die Rundung des Kerns auf ganze Minuten: Lyskirchen 27,5 gegen 27 Minuten), jeder zu seinem Platz: Heumarkt 3 (Spieler 23,6 m, 30 Minuten; Hardevust jetzt 21,2 m über den Malzbüchel), Alter Markt 2, Neumarkt 3. Im Bild stehen zwischen Tor und Platz am Heumarkt ein großes Einwohnerhaus an der Stadtseite und zwei am Rhein, am Alter Markt die drei Kulissenhäuser (eins neben St. Kunibert, zwei am Rhein; zweiter Lauf nach dem Umbau, gleiche Messzeilen), in Deutz zwei Häuser vor dem Südtor; ein Klick auf Alter Markt und Neumarkt öffnet die gemeinsame Preistafel.

## Werkstatt-Bauplätze und KI nach Fahrzeit (PR #282, 1.11.2026)

Entscheidung des Nutzers zum Ausbau (Befund H2): **Weg A** – „Kern = Bild“ bleibt, keine Höchstdauer für Werkstätten (V2 verworfen). Seit dem Abschnitt oben sind drei Dinge dazugekommen:

- Die **KI wählt Karren nach Durchfluss und den Bauort nach der Fahrzeit** (Befund H1, spiel-ki, `phase5/gehtempo-ki` eingemergt). Den Bauort fragt sie jetzt beim Kern ab (`Stadtwirtschaft.FahrzeitAmBauort`). Der Bezugsspieler spielt wie die KI.
- **Köln hat sieben Werkstatt-Bauplätze unter 45 Minuten** nahe den Märkten (leveldesign; fünf in Deutz, zwei am Alter Markt, Tabelle in LEVELDESIGN, Abschnitt Köln). Zusammen mit der Stelle am Malzbüchel sind das 8 Stellen statt 1.
- Auf diesen Bauplätzen dürfen **keine Wohnhäuser** stehen (Zonenfeld `"nur": "werkstatt"`, Kern).

**Messung:** dieselbe Messart wie die Endabnahme (`messen bericht 20 n --teile=3,5 …`, siehe oben). Gemessen auf dem Branch 31ba979e, verglichen mit main 880e3387 (die Basis des Branches; origin/main stand zur Messzeit bei cd994168 und ist nicht eingemergt). Für Teil 5 in Köln gibt es zwei Läufe: 20 Startwerte und, für den Vergleich auf denselben Partien, 10 Startwerte wie main. Dateien: `docs/messungen/balancing-2026-11-01-bauplaetze-{greybox,koeln-t3,koeln-t5,koeln-t5-10}.json`. Keine Partie mit Fehler, kein Bankrott, kein erloschenes Haus.

| Reinvermögen nach 20 Jahren | main 880e3387 | Branch vorher (8dd81924) | jetzt | jetzt gegen main |
|---|---|---|---|---|
| **Köln, ausbauender Spieler** (Teil 5, Normal, 10 Startwerte) | **58.520** (±5.749) | 52.465 (±5.953) | **57.670** (±5.685) | −1,5 % |
| Köln, ausbauender Spieler, 20 Startwerte | – | – | 56.503 (±3.987) | |
| Köln, KI-Häuser Teil 5 Normal (10) | 75.482 | 61.594 | 67.436 | −11 % |
| Köln, Median der KI-Häuser ÷ Median des Bezugs (10) | 75.960 ÷ 54.112 | 63.054 ÷ 51.105 | 62.132 ÷ 56.801 | |
| Köln, KI davongezogen (> 2×), Normal (10) | 9 von 70 | 14 von 70 | 7 von 70 | |
| Köln, Schwer: Bezug / KI-Häuser / davongezogen (10) | 85.074 / 109.190 / 0 von 70 | 57.257 / 85.067 / 30 von 70 | 73.129 / 95.158 / 16 von 70 | −14 % / −13 % |
| Köln, Spieler mit einem Betrieb (Teil 3, 20) | 32.895 (±1.997) | 31.798 (±1.230) | 31.780 (±1.846) | −3,4 % (z −0,4) |
| Köln, KI-Häuser Ø Teil 3 (kleinstes) | 74.254 (58.286) | 62.736 (53.859) | 64.628 (53.686) | −13 % |
| Köln, Bürger: Ø Jahr, im Ziel 8–12 | 10,1; 17 von 20 | 10,1; 19 von 20 | 10,5; 19 von 20 | |
| Greybox, ausbauender Spieler (Teil 5, 20) | 68.066 (±3.060) | 56.004 (±2.730) | 62.268 (±2.434) | −8,5 % |
| Greybox, KI-Häuser Teil 5 / davongezogen | 78.461 / 3 von 60 | 69.017 / 9 von 60 | 74.507 / 3 von 60 | −5 % |
| Greybox, Schwer: Bezug / KI / davongezogen | 68.162 / 119.993 / 14 von 60 | 46.818 / 110.814 / 43 von 60 | 63.499 / 116.029 / 24 von 60 | |
| Greybox, Spieler mit einem Betrieb / KI-Häuser Ø (Teil 3) | 34.779 / 79.030 | 35.151 / 72.543 | 35.765 / 75.825 | +3 % / −4 % |
| Greybox, Bürger im Ziel | 19 von 20 | 20 von 20 | 19 von 20 | |

(Die Zeile mit den Medianen nennt die Mediane der beiden Gruppen; das Verhältnis je Partie schreibt der Bericht nicht in die Datei.)

**Neubauten** (Abschnitt „ausbau“, Teil 5 Normal, alle Häuser; „danach“ = jedes volle Jahr nach dem Bau):

| | Fahrzeit hin (Median) | Gewinn je Jahr danach | Stillstand |
|---|---|---|---|
| Köln main | 26 min | 2.665 | 5 % |
| Köln vorher | 97 min | 1.985 | 15 % |
| Köln jetzt (20) | 25 min | 2.797 | 4 % |
| Köln jetzt, nur der ausbauende Spieler (20) | 24 min | 2.655 (main 2.665, vorher 1.810) | 6 % |
| Greybox main / vorher / jetzt | 28 / 116 / 93 min | 2.292 / 1.116 / 2.178 | 6 / 27 / 7 % |

Im Kölner Teil 3 fahren Neubauten jetzt im Median 22 Minuten (main 26, vorher 92) und bringen 2.730 Gulden im Jahr (main 2.645). Die Startwerkstätten bleiben wie vorher. Das **Umland** liegt weiter weit draußen: 263 Minuten Fahrt (main 116), 16 % Stillstand (main 6 %, vorher 22 %), 1.327 Gulden im Jahr (main 1.506, vorher 1.198).

**Befund:**

- **Ziel erreicht.** Der ausbauende Spieler liegt in Köln auf denselben zehn Partien bei 57.670 Gulden, main hatte 58.520. Der Unterschied von −1,5 % (z −0,1) liegt weit unter dem Fehler (±5.700). Vor diesem Auftrag waren es 52.465.
- **Neubauten wie auf main.** In Köln verdienen Neubauten wieder so viel wie auf main. Dafür sorgen die Bauplätze und die KI, die nach der Fahrzeit wählt.
- **Greybox:** Ihre Karte ist unverändert, dort wirkt nur die KI nach Fahrzeit. Der ausbauende Spieler holt von 56.004 auf 62.268 auf, main hatte 68.066. Es bleiben −8,5 % (z etwa −1,5): In der Greybox gibt es nur zwei gute Bauorte.
- **KI-Häuser im Mittel weiter unter main** (Köln −13 % in Teil 3, −11 % in Teil 5). Der Rest des Verlusts kommt vom Umland, nicht mehr vom Ausbau: Die Umlandbetriebe der KI liegen 150–193 m vom Markt, der Ochsenkarren braucht dafür im Median 263 Minuten.
- **„Schwer“ zieht deutlich weniger davon.** In Köln ziehen 16 statt 30 von 70 KI-Häusern davon, auf main waren es 0. In der Greybox sind es 24 statt 43 von 60, auf main 14.
- **Fair geblieben:** kein Bankrott, Bürger im Ziel wie vorher, der Spieler mit einem Betrieb unverändert.

## Sitzplätze der Schänken (Datenversion 67)

**Regel** (Entscheidung des Nutzers, 1.11.2026): Schänke 20, Wirtshaus 30, Gasthaus 40 Sitzplätze (`gastwirtschaft.sitzplaetzeJeStufe`). Ein Gast bleibt etwa eine Stunde, also kommen je Stunde höchstens so viele Gäste in eine Schänke, wie sie Plätze hat. Wer keinen Platz findet, geht in die anziehendste Schänke mit freien Plätzen und zahlt dort; ist überall voll, fällt der Besuch aus (`Gaestebuch.Voll`, `Gaestebuch.Ausgefallen`). Kein Aufschub auf später: Voll ist es zur Abendspitze, und die Stunden bis zum Schankschluss sind genauso voll. Für die Einwohner der Bürger-KI gilt eine mitwachsende Grenze (Entscheidung des Nutzers, 2.11.2026): ⌈Plätze × Einwohner ÷ 17⌉ (`gastwirtschaft.einwohnerBezug`; 17 = Gäste der vollsten Stunde, 120 × 2 ÷ 14). Weil die Plätze mindestens 20 sind, fasst damit jede Schänke mehr Einwohner, als die Stadt hat – **die Einwohner-Grenze greift mit den Spieldaten nie**, die Kopplung an die Einwohner wirkt wie bisher, begrenzt sind nur die Gäste. Erst mit `einwohnerBezug` über 20 (oder 0 = die Plätze selbst) würde sie greifen; dann gilt: Wer nirgends Platz findet, tut das Nächstbeste und versucht es in der nächsten Stunde wieder (sein Vergnügen bleibt ungestillt). `ErwarteteGaeste` und `BardeNutzen` (KI) zählen je Stunde höchstens die Plätze. Ohne die Angabe in den Daten (alte Spielstände) rechnet alles wie bis Datenversion 65 – geprüft: der Kern dieses Branches mit den Daten von main gibt `messen bericht 20 20 --teile=3,5` auf der Greybox Wert für Wert dasselbe wie main.

**Vorher:** In der Greybox saßen bis zu 121 Einwohner in einer Schänke (am Nachmittag), in Köln bis zu 195. Bei den Gästen der Wirtschaft (120 je Jahr in der Stadt) wäre eine Schänke allein mit Barde abends mit 25,7 Gästen je Stunde über 20 gewesen.

**Messung** (`messen schaenke 20 20` und `messen bericht 20 20 --teile=3,5 --karte=<karte> --fairness=<karte> --rotationen=1`, je Karte 20 Startwerte; Aufbauten mit allen KI-Häusern: Spieler als Wirt mit einem Betrieb, als ausbauender Wirt, als Schmied mit einem Betrieb). Vorher = main ec36ff33 (Bericht) bzw. der Kern von 78816282 mit `--ohne-plaetze` (`schaenke-ohne.json`; der Pfad ohne Plätze ist seitdem unverändert), nachher = 19d82567. Keine Partie mit Fehler, kein Bankrott.

**Ergebnis** (gemessen auf main ec36ff33 + 19d82567, vor dem Merge von #286 mit der Karren-Höchstzahl): Reinvermögen, Gewinne, Umsatz der Schänken und Bürger-Jahre sind in allen sechs Aufbauten und im Balancing-Bericht (Teil 3 und 5, Greybox und Köln) **Wert für Wert gleich wie main** – auch der ausbauende Wirt in Köln (54.137) und die Städte mit nur einer Schänke. Grund: Voll ist eine Schänke nur zur Abendspitze, und dann ist ihr Lager in diesen Partien schon leer – wer keinen Platz findet, wäre vorher „ohne Ware“ abgewiesen worden. Die Platzgrenze verschiebt also nur Abweisungen von „ohne Ware“ zu „ausgefallen“; spürbar wird sie erst, wenn ein Wirt abends noch genug im Lager hat (z. B. der Spieler mit vollem Keller oder Barden).

| Karte, Aufbau | Spieler J20 | Bürger im Ziel | Umsatz Schänke Spieler / KI | Gäste / ohne Ware vorher → nachher / ausgefallen je Jahr | Stunden voll | Einwohner höchstens in einer Schänke |
|---|---|---|---|---|---|---|
| Greybox, Wirt ein Betrieb | 37.379 | 17 | 6.400 / 1.140 | 70,9 / 82,9 → 71,1 / 11,8 (14 %) | 11,6 % | 112 |
| Greybox, Wirt ausbauend | 64.125 | 7 | 9.368 / – | 84,3 / 67,9 → 58,0 / 9,9 (11 %) | 7,7 % | 112 |
| Greybox, Schmied ein Betrieb | 35.765 | 19 | – / 1.143 | 12,6 / 29,0 → 26,2 / 2,8 (18 %) | 12,2 % | 121 |
| Köln, Wirt ein Betrieb | 33.640 | 17 | 5.461 / 6.968 | 111,0 / 44,4 → 44,4 / 0 | 0 | 122 |
| Köln, Wirt ausbauend | 54.137 | 12 | 6.760 / 6.786 | 122,2 / 31,9 → 31,9 / 0 | 0 | 116 |
| Köln, Schmied ein Betrieb | 31.780 | 19 | – / 7.291 | 61,0 / 93,2 → 84,0 / 9,1 (13 %) | 11,9 % | 195 |

Die Einwohner-Grenze kann mit Bezug 17 nicht erreicht werden (Greybox 121–123 Einwohner, Grenze ≥ 145; Köln 223, Grenze ≥ 263; höchstens 81–98 % der Einwohner sitzen in einer Schänke, am Nachmittag). Bericht Teil 3/5 (gleich wie main): Greybox Spieler 35.765, KI-Häuser 75.825, ausbauend 62.268; Köln Spieler 31.780, KI-Häuser 64.628, ausbauend 56.503; Bürger im Ziel 19 von 20 auf beiden Karten.

**Zwischenstand** (Einwohner-Grenze = Sitzplätze, vor der Entscheidung vom 2.11.2026): Die Schänke einer Stadt war ab Mittag mit Einwohnern voll, der Kopplungsfaktor blieb 1, 9–15 % mehr Gäste wollten herein, und die Vermögen streuten um main (ausbauender Wirt Köln 54.137 → 47.881, unter zwei Fehlern). Dateien `schaenke-plaetze2.json`, `bericht-branch2-*.json`.

Messdateien `schaenke-{plaetze3,ohne}.json`, `bericht-{main,branch3}-{greybox,koeln}.json` im Messordner des Auftrags (nicht im Repository).

## Jahreszeiten (Datenversion 69, PR #292)

Entscheidung des Nutzers vom 31.10.2026 (Weg B): Ein Spieltag bleibt ein Jahr, die Jahreszeit des Jahres wirkt auf die Wirtschaft. Abschnitt `jahreszeiten`, Teilsystem `Jahreszeitenwesen`; ohne Abschnitt rechnet alles bitgleich wie Datenversion 68. Spielbuch: [Jahreszeiten](spielbuch/jahreszeiten.md).

**Rechnung.** Nachfrage einer Ware = Grundnachfrage × Bürger-Faktor × Ratsfaktor × **Jahreszeitfaktor**; Grundversorgung = Grundnachfrage × NPC-Anteil × **Angebotsfaktor**. Mit der Elastizität 0,5 hebt ein Nachfragefaktor f den Preis um √f, ein Angebotsfaktor a senkt ihn um 1/√a (solange die Spieler wenig liefern). Leistung eines Betriebs × **Arbeitsfaktor** (auch in `Kalkulation.Leistung`). Zeitfaktor eines Wegstücks × **Schlamm** (Belag des Stücks), Umland ohne Strecke × `schlammUmland`.

| Jahreszeit | Nachfrage | Angebot (Ernte) | Arbeit | Wege |
|---|---|---|---|---|
| Frühling | Festmarkt 10–16 Uhr: Fertigwaren ×1,2 (ohne Ausschank) | – | – | Trampelpfad ×1,3, Fahrweg ×1,2; Umland fest ×1,15 |
| Sommer | – | – | – | – |
| Herbst | Festmarkt 10–16 Uhr: Fertigwaren ×1,2 (ohne Ausschank) | Gerste, Roggen ×1,25; Kräuter ×1,2 | Bauernhof 1,2; Kräutergarten 1,15 | – |
| Winter | Holz 1,4; Kerze, Kräuterschnaps 1,25; Heilsalbe 1,15; Kräuterlikör, Weingeist 1,1 – streng: Zuschlag ×1,5 (Holz 1,6) | – | Holzschlag 0,85; Steinbruch, Bauernhof 0,8; Kräuter-, Duftgarten 0,75 | streng: Fähre 120 statt 30 min, solange der Fluss zu ist |

**Strenger Winter.** Kälte k je Winter aus `Zufallsquelle(Mischen(startwert, jahr))`; streng ab k ≥ 0,7 (Chance 0,3). Zufrieren um 7 + (Wurf mod 4) Uhr, Dauer 6 + round((k − 0,7)/0,3 × 8) Stunden, höchstens bis 23 Uhr. Im Eis lehnt der Hafen Aufträge ab, jedes Schiff außerhalb des Kais ruht (Beginn und Ende + 1 je Minute). Festmärkte: Wirtshausgäste ×1,3, Besucher ×1,6 (nur Darstellung).

**Festmarkt (Daten).** `festmaerkte[].typen = ["Fertigprodukt", "Heilmittel"]` (die „Fertigwaren“ des Markt-Reiters; leer = alle Waren, wie Daten ohne das Feld). Die Speisen und Getränke der Wirtshäuser (`gastwirtschaft.ausschank`) steigen nicht, solange der Markt mehr Gäste bringt (`gaeste` > 0): Die Mehrnachfrage steckt in den Gästen.

**Messung** (`messen jahreszeiten 20 20`, Greybox und Köln, je 20 Startwerte, alle KI-Häuser der Karte; Spieler mit einem Betrieb von der KI geführt als Schmied und als Wirt, dazu der ausbauende Spieler „Ausbau“ = Schmied mit dem Profil der KI-Häuser). Gemessen auf main 4220c631 + Schänken-Branch fe06dc26 + dieser Branch 10c99cec; Vergleich `--ohne-jahreszeiten` auf demselben Stand (= Schänken wie main). Reinvermögen im Jahr 20 (Mittel, ± Fehler des Mittels):

| Karte, Spieler | Spieler ohne | Spieler mit | KI-Häuser ohne | KI-Häuser mit | Bürger im Ziel ohne / mit | bankrott |
|---|---|---|---|---|---|---|
| Greybox, Schmied | 35.765 ± 1.559 | 37.832 ± 1.670 (+6 %) | 75.825 | 77.977 (+3 %) | 19 / 16 | 0 / 0 |
| Greybox, Wirt | 37.379 ± 2.177 | 35.790 ± 1.855 (−4 %) | 77.197 | 75.680 (−2 %) | 17 / 13 | 0 / 0 |
| Greybox, Ausbau | 62.268 ± 2.434 | 67.025 ± 4.097 (+8 %) | 74.507 | 75.088 (+1 %) | 10 / 7 | 0 / 0 |
| Köln, Schmied | 31.780 ± 1.846 | 33.733 ± 1.265 (+6 %) | 64.628 | 68.858 (+7 %) | 19 / 18 | 0 / 0 |
| Köln, Wirt | 33.640 ± 1.875 | 26.443 ± 1.273 (−21 %) | 68.113 | 69.983 (+3 %) | 17 / 15 | 0 / 0 |
| Köln, Ausbau | 56.503 ± 3.987 | 59.965 ± 4.200 (+6 %) | 65.793 | 69.024 (+5 %) | 10 / 10 | 0 / 0 |

Preise je Jahreszeit (Preis ÷ Grundpreis, Mittel der vollen Stunden, Greybox Schmied; Köln ähnlich): Holz F/S/H/W 0,91/0,90/0,88/1,04 (ohne 0,90/0,89/0,88/0,86, also Winter +21 %), Kerze 1,33/1,30/1,34/1,46 (ohne 1,30–1,32), Gerste 1,04/1,03/0,93/1,03 (ohne 1,02–1,03: Herbst −9 %), alle Waren 1,17/1,14/1,16/1,15 (ohne 1,14). Der Fluss fror in 26 von 100 Wintern zu, im Mittel 10,2 Stunden. Der Umsatz je Jahreszeit steigt mit den Jahren (die Winter liegen im Zyklus später) – Vergleich nur zwischen ohne und mit derselben Spalte: Spieler-Schmied Greybox Frühling 10.731 statt 8.256, Winter 12.902 statt 11.557.

**Befund Wirt und Zerlegung.** Mit dem Festmarkt für alle Waren verlor der Wirt 10 % (Greybox) bzw. 18 % (Köln). Zerlegung (`--ohne-folge`, je eine Folge aus, sonst alles; Stand vor der Typgrenze, main 4220c631 + Schänken 2b086d90 + 7eccc4ec), Wirt J20 gegen ohne Jahreszeiten (37.984 / 33.406; Fehler des Mittels je Lauf 1.300–2.100, also etwa ± 6–8 % auf eine Differenz):

| Lauf | Greybox | Köln |
|---|---|---|
| alle Folgen | 34.172 (−10 %) | 27.438 (−18 %) |
| ohne Festmarkt | 37.333 (−2 %) | 31.822 (−5 %) |
| ohne Schlamm | 32.861 (−13 %) | 30.705 (−8 %) |
| ohne Winterarbeit | 34.164 (−10 %) | 30.126 (−10 %) |
| ohne strengen Winter (Eis) | 34.868 (−8 %) | 32.865 (−2 %) |
| ohne Ernte | 32.708 (−14 %) | 29.931 (−10 %) |
| ohne Winternachfrage | 32.100 (−15 %) | 31.483 (−6 %) |

Eindeutig ist nur der Festmarkt. Auf dem Schänken-Stand fe06dc26 (nur Wirt, gegen 37.379 / 33.640): Nachfrage nur Fertigprodukt −14 / −18 %, Fertigwaren mit Heilmittel −19 / −16 %, Festmarkt ohne Nachfragezuschlag −3 / −12 %, ganz ohne Festmarkt-Folgen −2 / −9 %, ohne Gästezuschlag −12 / −11 %. In der Greybox verteuerte also der Zuschlag auf Bier und Mahlzeit den Wirt, der zu festen Preisen ausschenkt – daher die Ausnahme für den Ausschank (Greybox jetzt −4 %). **Köln blieb bei −21 %** (in den Proben −9 bis −21 %): Der Umsatz des Wirts ist mit Jahreszeiten gleich oder höher (8.032/8.717/9.527/10.504 gegen 8.143/8.738/9.186/9.996), der Verlust liegt also bei den Kosten. Keine einzelne Folge erklärt ihn: ohne Eis −17 %, ohne Winternachfrage −16 % (auf 10c99cec), Schlamm, Winterarbeit und Ernte im alten Stand je −8 bis −10 %. Ohne den Wintervorrat der KI (`--ohne-vorrat`, Köln, Stand vor der Typgrenze) 28.950 ± 1.337 – nicht die Ursache. Aufgeklärt mit 80 Startwerten im nächsten Abschnitt. Messdateien `end-ohne.json`, `end2-mit.json`, `zerlegung/ohne-*.json` und die Proben im Messordner des Auftrags (nicht im Repository).

### Wirt in Köln: Kosten und Schiffsverkehr (80 Startwerte)

Mit 80 statt 20 Startwerten (Grafik-PC, Köln, nur Wirt; gemessen auf main acc53465 + dieser Branch bb69a86c) verliert der Wirt nicht 21, sondern **10,0 %** (31.374 ± 907 → 28.228 ± 801; Median −8,8 %). Die Messung schlüsselt jetzt die Rechnung des Spielers je Jahreszeit auf (`messen jahreszeiten`: alle Posten, Einkauf je Zutat mit Preis, Fahrten aller Schiffe mit erwartetem gegen tatsächlichen Gewinn). Kosten vorher (Gulden je Jahr der Jahreszeit F / S / H / W, Δ = Summe über 20 Jahre):

| Posten | ohne Jahreszeiten | mit | Δ |
|---|---|---|---|
| Ausschank | 5.026 / 5.181 / 5.194 / 5.921 | 4.889 / 5.016 / 5.240 / 5.228 | −4.746 |
| übriger Umsatz (Karren am Markt, Schiffe) | 2.952 / 3.266 / 3.664 / 4.116 | 3.090 / 3.854 / 4.083 / 4.492 | +7.611 |
| Zutaten der Karren (Gerste, Roggen, Weingeist) | 2.641 / 2.660 / 2.725 / 3.268 | 2.446 / 2.549 / 2.494 / 2.596 | −6.045 |
| davon Weingeist | 1.236 / 1.292 / 1.443 / 1.822 | 1.022 / 1.135 / 1.240 / 1.143 | −6.268 |
| Einkauf der Schiffe (Hin- und Rückfracht) | 1.598 / 1.785 / 2.207 / 2.354 | 2.073 / 2.524 / 2.741 / 2.648 | +10.204 |
| Löhne | 929 / 896 / 955 / 1.068 | 929 / 897 / 939 / 1.073 | −49 |
| Pacht und Unterhalt | 126 / 128 / 142 / 148 | 147 / 149 / 162 / 170 | +421 |
| Zoll und Geleit | 107 / 116 / 149 / 161 | 138 / 159 / 191 / 181 | +681 |
| Steuer | 246 / 256 / 252 / 283 | 236 / 249 / 247 / 256 | −249 |
| Gericht | 211 / 282 / 303 / 303 | 356 / 243 / 332 / 321 | +765 |
| Investitionen | 420 / 344 / 1.001 / 592 | 434 / 352 / 852 / 765 | +229 |
| Zuwachs Reinvermögen | 1.394 / 1.586 / 997 / 1.498 | 879 / 1.374 / 1.286 / 1.307 | −3.146 |

Der Ausschank sinkt (−4.746), dafür kauft der Wirt weniger Weingeist (−6.268) – die Schänke allein verliert kaum. Den Verlust machen **die Schiffe**: Mit Jahreszeiten kauft der Wirt (von der KI geführt) öfter eins (0,34 statt 0,24 je Partie, 3,8 statt 2,45 Schiffsjahre), und sie bringen nach Unterhalt −724 statt +95 Gulden (je Partie über 20 Jahre); dazu Zoll, Geleit und Unterhalt +1.100. Ohne Schiffshandel (`--ohne-schiffe`) sind es nur **−2,4 %** (28.980 ± 668 → 28.295 ± 722). Die Zerlegung nach Folgen (80 Startwerte, gegen 31.374) zeigt keine einzelne Ursache: ohne Festmarkt −6,6 %, Schlamm −10,4, Winterarbeit −6,3, Eis −7,9, Ernte −10,4, Winternachfrage −5,4 %.

**Ursache: Schiffe im Pulk.** Jedes Schiff plante seine Fahrt, als wäre es allein (`Kalkulation.BesteSchiffsfahrt` zu den Preisen von jetzt). Fahren schon andere zur selben Stadt, verkaufen und kaufen sie dort vorher, und ihre Rückfracht kommt vorher heim. Fahrten aller Schiffe nach der Zahl der Schiffe, die beim Losschicken schon zur selben Stadt fuhren (Köln, je Partie; erwarteter Gewinn der KI gegen Ertrag):

| Schiffe schon unterwegs | Fahrten ohne / mit Jahreszeiten | Ertrag ÷ erwartet ohne / mit | Ertrag je Fahrt ohne / mit |
|---|---|---|---|
| keins | 59,8 / 57,1 | 110 / 107 % | 467 / 439 |
| eins | 20,5 / 20,7 | −22 / −31 % | −69 / −95 |
| zwei | 3,2 / 4,5 | −140 / −152 % | −375 / −412 |
| drei und mehr | 0,7 / 1,2 | −312 / −255 % | −717 / −682 |

Eis (alle Schiffe warten bis zum Eisgang), Festmarkt (Fertigwaren erst teuer, dann billig) und die Preissprünge der Jahreszeiten lassen viele Schiffe in derselben Stunde auslaufen. Mit Jahreszeiten kaufen auch die KI-Häuser mehr Schiffe (3,31 statt 2,74 je Partie), und die Fahrten aller Schiffe bringen zusammen 17 % weniger (20.443 statt 24.764 je Partie).

**Fix: Schiffsverkehr** (`schiffshandel.verkehrBeachten`, siehe „Schiffshandel“). Die Rechnung zählt die Ladung und die geplante Rückfracht der Schiffe, die schon unterwegs sind. Danach fährt fast kein Schiff mehr hinter einem anderen her (Pulk mit 1 oder mehr: 5,3 statt 26,4 bzw. 24,4 je Partie), eine Fahrt bringt im Mittel mehr als erwartet, und die Fahrten aller Schiffe in Köln bringen 59–65 Tsd. statt 20–25 Tsd. Gulden je Partie. Verworfen: den Schiffskauf der KI im Mittel der vier Jahreszeiten rechnen (Köln-Wirt −10,1 statt −10,0 %, Commit d42454c8, zurückgenommen) – nicht der Kauf, die Fahrten waren schlecht.

**Endmessung** (`messen jahreszeiten 20 80`, Greybox und Köln, je 80 Startwerte, Grafik-PC; gemessen auf main acc53465 + dieser Branch 58a34c47 bzw. bitgleich 154c0024; Vergleich `--ohne-jahreszeiten` auf demselben Stand, auch dort mit dem Schiffsverkehr). Reinvermögen im Jahr 20 (Mittel ± Fehler des Mittels):

| Karte, Spieler | Spieler ohne | Spieler mit | KI-Häuser ohne | KI-Häuser mit | Bürger im Ziel ohne / mit | bankrott ohne / mit |
|---|---|---|---|---|---|---|
| Greybox, Ausbau | 62.996 ± 1.513 | 65.499 ± 1.850 (+4,0 %) | 76.005 | 78.250 (+3,0 %) | 40 / 41 | 0 / 1 |
| Greybox, Schmied | 36.697 ± 928 | 38.625 ± 983 (+5,3 %) | 77.569 | 78.761 (+1,5 %) | 80 / 74 | 0 / 0 |
| Greybox, Wirt | 38.266 ± 941 | 35.256 ± 880 (−7,9 %) | 77.302 | 77.628 (+0,4 %) | 66 / 52 | 0 / 0 |
| Köln, Ausbau | 56.129 ± 2.015 | 61.762 ± 2.306 (+10,0 %) | 68.027 | 68.693 (+1,0 %) | 40 / 48 | 0 / 0 |
| Köln, Schmied | 31.318 ± 760 | 33.719 ± 1.016 (+7,7 %) | 67.962 | 68.507 (+0,8 %) | 72 / 68 | 0 / 0 |
| Köln, Wirt | 32.573 ± 951 | 29.728 ± 875 (−8,7 %) | 68.688 | 68.807 (+0,2 %) | 59 / 53 | 0 / 0 |

Ziel Wirt höchstens −5 % **verfehlt**: Köln −8,7 %, Greybox −7,9 %. Schmied, Ausbau und KI-Häuser liegen im Plus. Der Rest des Wirts kommt aus dem Winter: Weingeist ×1,1 macht Dünnbier und Starkbier teurer, die KI wählt die Ware einer Schänke nach dem Marktpreis und schenkt im Winter Körnermahlzeit statt Dünnbier aus (Köln: 49 statt 39 Körnermahlzeiten, 4 statt 13 Dünnbier; Ausschank im Winter 5.137 statt 5.787 Gulden). Probe ohne Weingeist in der Winternachfrage (`--ohne-folge=winternachfrage:Weingeist`, 154c0024): Wirt Köln −3,1 %, Greybox −5,5 % ±3,4 (Median −5,0 %), Schmied +4,9 / +7,5 %, Ausbau +4,1 / +7,8 %, KI-Häuser +0,7 bis +2,9 %, ein Bankrott (Ausbau Greybox, wie mit dem Fix allein). Die Bedingungen des Nutzers für diese Änderung (Wirt auf beiden Karten höchstens −5 %, die anderen höchstens 2 Punkte schlechter als mit dem Fix, kein Bankrott) sind knapp verfehlt – Weingeist bleibt in der Winternachfrage (offen in `docs/bereiche/kern.md`). Messdateien im Messordner des Auftrags (`vom_pc/`, nicht im Repository).

**Endmessung für den PR** (`messen jahreszeiten 20 80`, Datenversion 69, beide Karten, Grafik-PC; main 6f80481b + Branch 0512c835; Wirkung der Jahreszeiten auf das Reinvermögen im Jahr 20 gegen `--ohne-jahreszeiten`):

| Karte | Ausbau | Schmied | Wirt | KI-Häuser |
|---|---|---|---|---|
| Greybox | +6,7 % (1 Bankrott mit Jahreszeiten) | +5,3 % | −6,5 % | +1,2 bis +2,3 % |
| Köln | +2,0 % | +8,0 % | −3,8 % | −0,4 bis +1,3 % |

Der Wirt liegt in Köln im Ziel (höchstens −5 %), in der Greybox verfehlt er es knapp. Die Ware der Schänke nach dem Ausschankpreis (`ki.schaenke`, spiel-ki) wurde mit Anteil 1 und 0,75 mitgemessen: Der Wirt ist damit absolut rund 3.000 Gulden ärmer, der Schalter bleibt aus (Nutzer, 3.11.2026).

## Blitzschlag im Gewitter (PR #288, 2.11.2026)

Mitten in jedem Gewitter schlägt der Blitz mit `blitz.chance` = 0,25 in ein Gebäude (Gewicht: Höhe + Boden über dem Mittel, **linear** – Teamleiter 2.11.2026). Schaden als Platzhalter: Werkstatt 300 Arbeitsminuten Stillstand ab dem Einschlag, Wohnhaus ohne Ansehen bis ein Spieljahr nach dem Feuer, keine Reparatursumme.

**Messung** (gemessen auf main 4220c631 + dieser Branch, Saat je Gewitter durchmischt; je 10 Startwerte 1400, 1437 … 1733, 20 Jahre, Spieler mit einem Betrieb von der KI geführt; dieselbe Partie mit `chance` 0 zum Vergleich – der Blitz würfelt mit eigener Quelle, darum laufen beide Partien bis zum ersten Treffer mit Wirkung Wurf für Wurf gleich):

| Karte | Einschläge in 200 Jahren | Kirchen/Dom | Wohn-, Einwohner- und Kulissenhäuser | Werkstätten, Umland, Rathaus, Hafen | Haus des Spielers | KI-Häuser |
|---|---|---|---|---|---|---|
| Greybox | 17 (0–3 je Partie, Mittel 1,7) | 3 | 9 | 5 | 1 (Wohnhaus) | 1 (Gießerei) |
| Köln | 17 (0–3, Mittel 1,7) | 5 | 6 | 6 | 0 | 1 (Werkstatt) |

Zusammen: Kirchen und Dom 24 % der Einschläge (zum Quadrat waren es 69 %, 18 von 26), Wohnhäuser 44 %. Das Vermögen ändert sich nur in den drei Partien mit einem Treffer in ein Haus, und dort als Rauschen in beide Richtungen (Spieler −2.489 bis +11.082, KI −13.429 bis +26.121): Für die Wirtschaft ist der Blitz praktisch ohne Wirkung.

### Blitzschaden und Übersprung (PR #294, 3.11.2026)

Variante B des Entwurfs (Nutzer 3.11.2026): **Schwere** = (gewürfelte Brenndauer − 60) ÷ 120, also 0 bei einer Stunde, 1 bei drei – kein neuer Wurf. Werte in `blitz` (alle einstellbar; Vorgaben ohne Wirkung, darum rechnen Spielstände mit Daten bis 70 wie bisher; der Branch setzt Datenversion 71):

| Wert | Wirkung |
|---|---|
| Werkstatt | Stillstand 300 Arbeitsminuten wie bisher; Reparatur max(`reparatur` = 100, `reparaturAnteil` [0,10; 0,25] nach Schwere × Bauwert) × Brandschutz (Löschfass) – Gießerei 350–875, Schmiede 600–1.500, Goldschmiede 1.100–2.750 Gulden; Umland (Pacht) 100. `lagerAnteil` [0,10; 0,40] jeder Ware verbrennt (ganze Stück, abgerundet). Karren und Geld bleiben. |
| Wohnhaus | Ansehen fehlt bis Ende + 1.140 Minuten wie bisher; Reparatur max(`wohnhausReparatur` = 0, `wohnhausAnteil` [0,5; 1] × Brandschaden der Brandstiftung (20 % vom Ausbaupreis, mindestens 100)) × Brandschutz-Einrichtung. |
| Wächter | Wächter bzw. Hauswächter: Brenndauer und Schwere × `waechterFaktor` 0,67. |
| Übersprung | `sprung`: Nachbarn mit Grundflächen höchstens `abstand` 6 m auseinander (Kante zu Kante, Grundfläche mit Vorplatz); zur Mitte jeder vollen Brandstunde je Nachbar `chanceJeStunde` 0,15 × Brandschutz × (`waechterFaktor` 0,5 mit Wächter); Dauer × `dauerFaktor` 0,5, Schwere × `schwereFaktor` 0,5; höchstens ein Sprung (das übergesprungene Feuer würfelt nicht). |
| Kein | Ausbrennen, Blitzableiter, Wirkung von Kirche und Rathaus (eigener PR). KI-Häuser nach derselben Regel. |

**Kurzmessung** (gemessen auf main 6f80481b + dieser Branch 2a50321f; `messen blitz 20 4`: je Karte und Beruf 4 Startwerte 101–404, 20 Jahre, Spieler mit einem Betrieb von der KI geführt; „ohne“ = dieselben Partien mit den Werten von Datenversion 68 – der Blitz würfelt mit eigener Quelle, darum sind die Einschläge in beiden gleich):

| Karte | Beruf | Einschläge/Partie | Sprünge/Partie | Treffer Haus Spieler / KI je Partie (mit, inkl. Sprung) | Reparatur/Partie | Spieler J20 mit / ohne | KI J20 mit / ohne |
|---|---|---|---|---|---|---|---|
| Greybox | Schmied | 1,00 | 0,75 | 0,25 / 0,25 | 121 | 37.573 / 35.740 | 78.971 / 75.789 |
| Greybox | Wirt | 1,00 | 0,75 | 0,25 / 0,25 | 121 | 38.850 / 38.403 | 88.284 / 90.431 |
| Köln | Schmied | 1,00 | 0,50 | 0 / 0 | 0 | 35.841 / 35.841 | 72.108 / 72.108 |
| Köln | Wirt | 1,00 | 0,25 | 0 / 0 | 0 | 39.469 / 39.469 | 71.815 / 71.815 |

Größenordnung: ein Treffer in ein Haus kostet einige hundert Gulden (hier ein Wohnhaus und eine KI-Werkstatt, zusammen 484 Gulden in einer Partie) bei 36.000–90.000 Gulden Vermögen nach 20 Jahren – unter 2 %; die Unterschiede im Vermögen sind Rauschen in beide Richtungen (die Partie läuft nach dem ersten Treffer anders). Sprünge sind häufiger als gedacht (0,25–0,75 je Partie, meist auf Bürger- und Kulissenhäuser, weil die Grundflächen mit Vorplatz dicht aneinander liegen).
**Messung** (Grafik-PC, `messen blitz 20 80`, 80 Startwerte je Karte und Beruf, 20 Jahre, gemessen auf main 6f80481b + dieser Branch c2765c3a, Datenversion 68; die Blitzwerte sind seitdem unverändert):

| Größe | Ergebnis je Partie |
|---|---|
| Einschläge | 1,28 |
| Sprünge | 0,56–0,75 |
| Reparatur | 103–143 Gulden |
| verbrannte Ware | etwa 1 Stück |
| Treffer Haus Spieler / KI, Köln | 0,00 / 0,25–0,28 |
| Reinvermögen J20 mit gegen ohne Schaden | Spieler unter 1 % Unterschied |

Der Blitzschaden ist damit eine spürbare, aber seltene Störung: einmal in rund 20 Jahren ein Einschlag in der Stadt, das Vermögen ändert sich kaum. In Köln trifft es das Haus des Spielers in 80 Partien nie, die KI-Häuser zusammen etwa jede vierte Partie.

**Warum der Spieler in Köln nie getroffen wird:** Zufall bei kleinem Anteil, kein Fehler und keine Lage. Werkstatt und Wohnhaus des Spielers (Rheingasse am Heumarkt, Boden 0,1–0,2 m, 1,6 m unter dem Mittel der Stadt) wiegen zusammen 15,5 von 1.319 (1,18 % je Einschlag, über Sprünge etwa 0,3 % dazu) – so viel wie das Paar eines KI-Hauses (15,4–17,8). Die sieben KI-Häuser haben zusammen siebenmal so viel (8,3 %), den Rest ziehen Dom und die fünf Kirchen (40–50 m, zusammen fast ein Fünftel) und die 79 Einwohner- und Bürgerhäuser (etwa die Hälfte). Der Blitz würfelt mit eigener Quelle aus Startwert und Minute, darum sind die Einschläge für Schmied und Wirt, „mit“ und „ohne“ derselben Startwerte gleich: Es sind nur 80 unabhängige Partien mit rund 102 Einschlägen, erwartet etwa 1,5 Treffer beim Spieler, 0 kommt mit etwa 20 % vor. Nachgerechnet (Würfe wie im Kern, Ziele vom Start): Köln direkt Spieler 0, KI 12 (0,15 je Partie, der Rest der 0,25–0,28 kommt über Sprünge); Greybox (62 Ziele, Spieler 3,2 %) direkt Spieler 3, KI 6.

**Probe mit „Hafen ruht“** (NAS, `messen blitz 20 4`, gemessen auf main 3f2bdf8c + dieser Branch e776abd7, Datenversion 71): dieselben Einschläge und Sprünge wie in der Kurzmessung (1,00 Einschläge, Sprünge Greybox 0,75, Köln 0,25 je Partie), Treffer Greybox Spieler und KI je 0,25, Köln 0, Reparatur Greybox 121 Gulden je Partie, höchstens 0,5 Stück Ware verbrannt. Der ruhende Schiffshandel ändert am Blitz nichts; das Vermögen streut wie zuvor in beide Richtungen.

### Feuersteuer statt Brandkasse (Nutzer 22.11.2026, Datenversion 96)

Die Brandkasse (Beitritt, Topf, 60 % Erstattung) ist entfallen. Die Reparatur von Werkstatt und Wohnhaus eines Hauses zahlt die Stadtkasse (Posten „Brandschaden“, wie Dom und Rathaus nie unter 0; den Rest und das verbrannte Lager trägt das Haus). Dafür `blitz.feuersteuer` = 0,0005: ein fester Aufschlag auf die Umsatzsteuer (bei 3 % also 3,05 %), Posten „Feuersteuer“ der Stadtkasse, `Jahresbilanz.Feuersteuer` als Davon-Zeile der Steuer. Der Rat ändert nur den Steuersatz.

**Messung** (`messen blitz 20 6 --berufe=Schmied`, NAS, gemessen auf main b9c9bc14 + dieser Branch 4f430a31, zunächst mit dem Probewert 0,0025; je Karte 6 Startwerte, 20 Jahre; „ohne“ = Blitzschaden wie Daten 68):

| Karte | Einschläge/Partie | Sprünge/Partie | Reparatur Häuser/Partie | Kasse Brandschaden/Jahr | Umsatzsteuer/Jahr | Feuersteuer/Jahr bei 0,0025 |
|---|---|---|---|---|---|---|
| Greybox | 1,00 | 0,50 | 13 | 5,3 | 1.568 | 90 |
| Köln | 1,00 | 0,17 | 34 | 0,0 | 3.061 | 178 |

Erwartungswert der Brandschäden je Stadt und Jahr: Häuser 13–34 Gulden je 20 Jahre (unter 2 je Jahr); dazu Dom und Rathaus, die in diesen Partien nicht getroffen wurden – grob ein Viertel der Einschläge trifft sie (Messung PR #294), also etwa 0,05 Einschläge × ¼ × 300–1.000 Gulden ≈ 4–13 je Jahr. Zusammen also etwa 5–15 Gulden je Jahr, aber selten und dann in einem Stück (ein Dombrand bis 1.000). In Köln zahlte die Kasse 0, obwohl Häuser brannten: Sie stand zu der Zeit im Minus (siehe Stadtkasse, die Kasse ist oft im Minus) – der Puffer ist deshalb großzügig. Der Probewert 0,0025 brachte 90–178 je Jahr, gut das Zehnfache des Bedarfs; **gewählt 0,0005** (ein Fünftel): etwa 18 (Greybox) bis 36 (Köln) Gulden je Jahr, das Zwei- bis Dreifache des Erwartungswerts, und etwa 1,7 % der heutigen Steuer (0,05 von 3 Prozentpunkten). Auf das Vermögen der Häuser wirkt das nicht messbar (Spieler und KI mit/ohne innerhalb des Rauschens).

## Ein Lehrling zum Start (PR #318, Datenversion 72, 4.11.2026)

**Regel** (Entscheidung des Nutzers, 4.11.2026): Zum Beginn der Partie hat jeder Startbetrieb **einen Anfänger** – beim Spieler und bei den KI-Häusern gleich (Mehrspieler-Fairness), bei „Schwer“ auch der Umlandbetrieb der KI (ein Knecht bzw. Ork statt drei). Vorher waren es zwei Anfänger in der Stadt und drei im Umland, fest in `Partieaufbau`. Jetzt steht die Zahl in den Daten: `personal.startJeBetrieb` = 1 (`Personalwesen.StartAnzahl`, höchstens die Plätze des Betriebs; ohne Angabe wie bis Datenversion 71). Weitere Lehrlinge stellt jeder selbst ein – das kostet nichts und wirkt sofort, der Lohn (120 Gulden im Jahr) kommt am Jahresende. Startgeld, Löhne, Erfahrung und Briefe bleiben.

**Die KI stellt sofort nach:** `KiAnmelden` ruft gleich die erste Stunde der KI, und `PersonalBesetzen` füllt jeden freien Platz mit einem Anfänger, solange das Bargeld über der halben Reserve bleibt (4.000 − 750 ≫ 120). Die KI-Häuser haben damit schon vor der ersten Spielminute wieder volle Werkstätten. Weil `Steckbrief` beim Einstellen nicht mit dem Zufall der Partie würfelt, ist die Partie danach **bitgleich** mit der alten Aufstellung – für die KI-Häuser und für jeden von der KI geführten Spieler. Spürbar ist die Regel nur für den Menschen, der selbst einstellen muss.

**Kurzmessung** (NAS, `messen schaenke 20 8 --karten=greybox,koeln --passiv`, 8 Startwerte 101–808 je Karte, 20 Jahre, alle KI-Häuser der Karte; gemessen auf main 5e80fb5e + dieser Branch 07efcb69; vorher = main 5e80fb5e mit dem Messschalter `--passiv` dieses Branches). Reinvermögen im Jahr 20 (Mittel), keine Partie mit Fehler, **kein Bankrott**:

| Karte | Aufbau | Spieler vorher | Spieler nachher | KI-Häuser vorher | KI-Häuser nachher | Bürger Ø Jahr vorher → nachher |
|---|---|---|---|---|---|---|
| Greybox | Schmied, ein Betrieb (KI geführt) | 36.804 | 36.804 | 77.022 | 77.022 | 9,1 → 9,1 |
| Greybox | Wirt, ein Betrieb | 35.668 | 35.668 | 78.184 | 78.184 | 8,6 → 8,6 |
| Greybox | Wirt, ausbauend | 68.961 | 68.961 | 78.285 | 78.285 | 12,1 → 12,1 |
| Greybox | Schmied passiv (stellt nie ein) | 28.802 | **15.018** | 85.409 | 82.117 | 7,4 (2/8) → 12,1 (6/8) |
| Köln | Schmied, ein Betrieb | 32.691 | 32.691 | 71.651 | 71.651 | 9,0 → 9,0 |
| Köln | Wirt, ein Betrieb | 28.110 | 28.110 | 70.347 | 70.347 | 9,0 → 9,0 |
| Köln | Wirt, ausbauend | 39.271 | 39.271 | 69.239 | 69.239 | 10,8 → 10,8 |
| Köln | Schmied passiv | 27.152 | **14.454** | 73.321 | 71.322 | 7,5 (5/8) → 13,0 (1/8) |

Dateien: `docs/messungen/schaenke-2026-11-04-startlehrling-{vorher,passiv-vorher,nachher}.json`. Der passive Schmied (Bezug „Passiv“: führt nichts, stellt nie ein) verliert mit einem Lehrling fast die Hälfte; seine Werkstatt verdient im ersten Jahr noch (Greybox +202 Gulden), ab dem zweiten nicht mehr (−247), das Startgeld reicht aber über die 20 Jahre (Test „Bericht: Passiver Spieler …“). Die Bürger-Jahre zählen nur die Partien, die Bürger werden (in Klammern). Wer einmal einstellt, steht wie vorher.

**Gegenmaßnahmen:** keine umgesetzt – kein Bankrott, kein Kredit nötig. Vorschläge an den Nutzer (nach der vollen Messung) in `docs/bereiche/kern.md`, „Offen“.

## Bürgerdichte und Tagesplan (Spiel-KI, 5.11.2026)

**Regel:** Mit Karte gibt es einen Haushalt je freiem Hausplatz (Einwohnerplätze und Kulissenhäuser ohne die Ratsherren- und Bürgerhäuser) zu `buerger.jeHausplatz` ± 1 = 5–7 Personen: Köln rund 400 statt 200 gewöhnliche Einwohner, die Greybox rund 145 statt 100. Fassen die Plätze weniger als `jeHaus` × Häuser, gilt die alte Regel. `buerger.tagesplan`: Zwischen 8 und 20 Uhr rastet ein Einwohner 70 % seiner Ruhestunden am Markt, Knechte und Mägde machen 50 % ihrer Dienststunden dort Besorgungen. Nur der Ort ändert sich.

**Keine Wirkung auf die Wirtschaft (gewollt):** Die Nachfrage der Stadt hängt an `stadt` (Grundbewohner + je Haus), nicht an den Figuren der Bürger-KI. Die Kopplungen an Schänke, Messe, Markt, Warenkorb und Taschendiebe zählen aber Einwohner, und eine Gegenprobe zeigte, dass schon die Zahl wirkt: Mit doppelt so vielen Einwohnern nach der alten Regel (`jeHaus` 50) wurde der Spieler mit einem Betrieb in Köln 10–20 % reicher. Deshalb gilt ein **Wirtschaftsgewicht**: Für alle Kopplungen zählen von den gewöhnlichen Einwohnern nur so viele, wie es nach `jeHaus` × Häuser gäbe (`Einwohner.ZaehltFuerWirtschaft`, Zuzügler erben es); Ratsherren und Kandidaten zählen immer. Die Zählenden entstehen, heißen und entscheiden Wurf für Wurf wie vor der Bürgerdichte (die Haushaltsgrößen der alten Regel werden als Leerwürfe gezogen), die übrigen würfeln mit einem eigenen Generator. Schänken und Kirchen verteilen die Zählenden zuerst als feste Quote, die übrigen danach. Der Tagesplan würfelt nicht, und die Taschendiebe zählen die Passanten wie ohne Tagesplan. Ergebnis: Die Wirtschaft ist **bitgleich** mit und ohne Bürgerdichte und Tagesplan (Test über zwei Jahre in Köln und der Greybox; Messung über 20 Jahre Wert für Wert gleich). Messung: `docs/bereiche/spiel-ki.md`, „Bürgerdichte und Tagesplan“.

## Karren zum Hafen und Handgeld (Datenversion 73, 8.11.2026)

**Karren zum Hafen** (Wunsch des Nutzers, Schalter `schiffshandel.karrenZumHafen`): Ein Karren, der zum Handeln aufbricht, fährt zum näheren Handelsort – zum Hafen, wenn der offen ist (nicht im Winter, nicht im Eis) und Hin- plus Rückfahrt dorthin kürzer dauern als zum nächsten Marktplatz (gleiche Wegwahl, Halt 3,5 m vor der Fläche des Hafens). Gehandelt wird mit demselben Markt; nur Strecke und Fahrzeit ändern sich. Das Ziel gilt für die ganze Fahrt.

**Handgeld** (Wunsch des Nutzers, `personal.handgeld` = **100 Gulden**): Wer jemanden einstellt (Lehrling, Knecht, Taschendieb, Rekrut, auch Unfreie und Orks – Nutzer 08.11.), zahlt es einmal – Spieler und KI gleich, nicht für die Startbelegung. Eigener Posten der Jahresrechnung, Teil des Gewinns; ohne das Bargeld dafür kein Einstellen. Die KI stellt nur ein, wenn der erwartete Jahresertrag eines Neuen (nach dem Lohn) mal der erwarteten Bleibedauer (`personal.handgeldJahre` = 3, etwa die Lehrzeit) das Handgeld übersteigt, und rechnet Lohn plus Handgeld gegen die halbe Reserve.

**Warum 100:** knapp ein Jahreslohn eines Lehrlings (120) und 2,5 % des Startgelds (4.000) – beim Einstellen spürbar, besonders beim Ausbau (eine Werkstatt der Stufe 3 mit sechs Plätzen kostet 600 Handgeld mehr). Über die Partie fällt es kaum ins Gewicht, weil eingestellt wird, wenn ein Platz frei wird: Ein Spieler mit einem Betrieb zahlt etwa 10 Gulden im Jahr, ein KI-Haus 60–78, ein ausbauender Spieler 66–77. Probe-Stufen 50, 100 und 150 (4 Startwerte): Die KI-Häuser zahlen 15 / 33 / 50 Gulden im Jahr, die Zahl der Köpfe bleibt gleich (9,1 → 8,9–9,0 in der Greybox), kein Bankrott; alle Unterschiede im Vermögen liegen in der Streuung.

**Messung** (`messen hafen 20 12 --parallel=2`, gemessen auf main 4a529082 + dieser Branch, NAS mit 8 Kernen, geteilt: Last 8–15; je Variante 8–10 Minuten; 12 Startwerte 101–1212 je Karte und Aufbau, 20 Jahre, alle KI-Häuser der Karte). Reinvermögen im Jahr 20 (Mittel, ± Standardabweichung der Partien), keine Partie mit Fehler, **kein Bankrott**:

| Karte | Aufbau | Spieler Handgeld 0 | Spieler Handgeld 100 (endgültig) | KI-Häuser 0 | KI-Häuser 100 | Handgeld je Jahr (Spieler / KI-Haus) |
|---|---|---|---|---|---|---|
| Greybox | Schmied, ein Betrieb | 37.029 ± 8.095 | 37.133 ± 7.216 | 75.581 | 74.461 (−1,5 %) | 10 / 77 |
| Greybox | Wirt, ein Betrieb | 35.525 ± 6.189 | 34.874 ± 4.810 | 78.182 | 75.518 (−3,4 %) | 10 / 78 |
| Greybox | Ausbau (wie die KI) | 59.256 ± 14.950 | 60.623 ± 13.456 | 74.356 | 72.008 (−3,2 %) | 77 / 78 |
| Köln | Schmied, ein Betrieb | 34.898 ± 8.223 | 37.427 ± 5.228 | 70.598 | 68.478 (−3,0 %) | 10 / 60 |
| Köln | Wirt, ein Betrieb | 29.050 ± 6.063 | 31.457 ± 5.246 | 69.796 | 67.368 (−3,5 %) | 10 / 62 |
| Köln | Ausbau (wie die KI) | 64.984 ± 22.841 | 71.075 ± 18.698 | 71.964 | 68.976 (−4,2 %) | 66 / 60 |

Endgültige Regeln (nach der Prüfung: KI rechnet über drei Jahre Bleibedauer; Nutzer 08.11.: auch Unfreie und Orks zahlen Handgeld), gemessen auf main 5d1b0bbf + dieser Branch, NAS mit Last 8–19, 638 s. Die KI-Häuser verlieren im Mittel etwa 3,1 % (≈ 60–78 Gulden Handgeld im Jahr, vor allem für die Orks im Umland; ≈ 1.400 in 20 Jahren), die Spieler liegen in der Streuung oder gewinnen gegen die schwächere KI (Greybox +0 / −2 / +2 %, Köln +7 / +8 / +9 %). Erste Messung (Handgeld nur für Anfänger, KI über ein Jahr, main 4a529082): KI-Häuser −1,4 %, KI-Haus 33 Gulden im Jahr. „Handgeld 0“ ist mit Karren zum Hafen gerechnet; ohne Schalter (`--ohne-hafenziel`) ist sie Zahl für Zahl gleich (4 Startwerte verglichen).

**Fahrten zum Hafen** (dieselbe Messung): **0 %** auf beiden Karten, bei Spieler und KI – die Fahrzeiten sind unverändert (Greybox: Spieler mit einem Betrieb hin Ø 24–28 Minuten, KI-Haus 68–70; Köln 28–30 bzw. 80–85; Ausbau 52–75). Grund: Alle Startwerkstätten und Umlandbetriebe liegen näher an einem Marktplatz (`messen karren`: in Köln Werkstätten 28–34 Minuten zum Markt, 50–332 zum Hafen; Greybox 18–48 gegen 301–339), und die KI baut nach der Luftlinie zum nächsten Marktplatz. `messen bauorte`: In der Greybox ist an keinem der 138 Bauorte der Hafen näher, in Köln an 198 von 575 – vor allem zwischen Heumarkt und Rheinhafen; am besten bei 26 | −11 (im Frühling 76 statt 138 Minuten hin, im Sommer 65). Wer dort baut, fährt im Frühling, Sommer und Herbst zum Hafen, im Winter zum Marktplatz. Seit „Spiel-KI: Bauplatzwahl berücksichtigt den Hafen“ sucht die KI auch dort (Regel und Messung in `docs/bereiche/spiel-ki.md`, „Bauort nach dem Hafen“).

**Aufschlag am Hafen** (Datenversion 80, Nutzerentscheidung „B“ vom 09.11.2026, `schiffshandel.hafenAufschlag` = **0,03**, höchstens 0,05): Verkauft ein Karren eine Ausfuhrware (eine Ware, die eine ferne Stadt kauft – die 17 Waren der Landhandel-Nachfrage) direkt am offenen Hafen, bringt sie 3 % mehr; Preis und Vorrat des Markts bleiben, im Winter und am Marktplatz nichts. Die KI rechnet ihn in der Bauplatzwahl als um 1 + 3 % kürzere Fahrt zum Hafen, wenn ihre neue Werkstatt Ausfuhrware herstellt. Gemessen in Köln (main 5e61a1c0 + Branch, Einzelheiten und Tabelle +0 / +3 / +5 % in `spiel-ki.md`, „Aufschlag am Hafen“): Die Bauorte der KI ändern sich mit 3 oder 5 % nicht (7 von 104 neuen KI-Werkstätten am Hafen in 20 Jahren, 4 von 54 in 40 – das bringt schon die Bauortwahl nach dem Hafen), Fahrten der KI-Häuser zum Hafen 0,3 bzw. 1,0 %, Vermögen im Rauschen; `messen bericht 20 30` Zeile für Zeile gleich. Der Aufschlag lohnt also nur, wer ohnehin am Hafen baut; spürbar würde er erst mit Bauplätzen nah am Hafen (Leveldesign).

## Lebensweise (Charaktersystem Teil 3a, Datenversion 74, 8.11.2026)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md`, „Lebensweise (PR #…)“): Oberhaupt, Erbe und Ehepartner sammeln Erfahrung in fünf Pfaden und nehmen Knoten (Abschnitt `lebensweise`). Die KI-Häuser und der Messspieler (KI-geführt, ein Betrieb) wählen Pfad und Knoten nach Talent und Zügen (`KiRivale.Lebensweise`) und nehmen jeden Punkt sofort. **Kein Grundwert eines Berufs ist geändert.**

Gemessen auf main `18c40e7a` (bis main `4a529082` nur die Restflächen der Darstellung) + diesem PR (`7599edc3`), `messen bericht 20 30` (1.320 Partien, keine mit Fehler, 37,7 Min.) → `docs/messungen/balancing-2026-11-08-lebensweise.json`; Vergleich: main `18c40e7a` mit derselben Messung → `docs/messungen/balancing-2026-11-08-main-18c40e7a.json`.

| | main | mit Lebensweise |
|---|---|---|
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 10/10 (Dieb −14,2 %, Parfumeur +14,2 %) | 8/10 (Dieb −16,8 %, Parfumeur +16,4 %) |
| Mittel des Zuwachses | 31.253 | 32.706 (+4,6 %) |
| Bürger mit einem Betrieb (Ø Jahre, Spanne der Berufe) | 7,8 … 9,9 | 7,8 … 9,9 |
| KI ÷ Bezugsspieler (Median); „Schwer“ | 1,27; 1,69 | 1,21; 1,96 |
| Messstadt: Vermögen je KI-Haus allein / 3 / 8 Häuser | 88.747 / 52.211 / 46.980 | 97.158 / 57.698 / 49.739 |
| Gaunerei der KI: Diebstahl / Einbruch / Sabotage je Jahr | 0,42 / 0,80 / 0,17 | 0,40 / 0,86 / 0,17 |
| Spitzel / Gericht gesamt je Jahr (ein Betrieb, KI geführt) | 95 / 198 | 95 / 197 |
| Stadtkasse, Mittel aller Jahre (Greybox / Probestadt) | −3.567 / −6.891 | −4.042 / −6.870 |
| Karren in Not verkauft | 3 | 0 |

Reinvermögen nach 20 Jahren je Beruf (Mensch, ein Betrieb, Greybox, 30 Startwerte; ± Fehler des Mittels):

| Beruf | main | mit Lebensweise | Änderung |
|---|---|---|---|
| Schmied | 36.922 ± 1.352 | 39.566 ± 1.369 | +7,2 % |
| Tischler | 31.933 ± 1.025 | 34.652 ± 1.271 | +8,5 % |
| Steinmetz | 36.040 ± 1.313 | 39.591 ± 1.180 | +9,9 % |
| Alchimist | 35.863 ± 1.101 | 37.058 ± 1.241 | +3,3 % |
| Wirt | 33.429 ± 1.053 | 35.620 ± 1.118 | +6,6 % |
| Prediger | 36.105 ± 1.310 | 35.674 ± 1.204 | −1,2 % |
| Dieb | 30.800 ± 1.102 | 31.226 ± 1.237 | +1,4 % |
| Parfumeur | 39.681 ± 1.171 | 42.074 ± 1.293 | +6,0 % |
| Geldleiher | 37.531 ± 1.022 | 36.487 ± 946 | −2,8 % |
| Gardist | 34.228 ± 710 | 35.116 ± 710 | +2,6 % |
| Dieb (wagemutig, nicht im Mittel) | 23.858 ± 1.205 | 22.876 ± 1.029 | −4,1 % |

**Völker** (Schmied und Parfumeur, Reinvermögen; 20 Jahre aus dem Bericht, 40 Jahre aus `messen bericht 40 30 --teile=2` auf denselben Ständen, je 240 Partien):

| Beruf, Volk | 20 Jahre main → Lebensweise | 40 Jahre main → Lebensweise | gegen Mensch nach 40 Jahren (main → Lebensweise) |
|---|---|---|---|
| Schmied, Mensch | 36.922 → 39.566 (+7,2 %) | 98.537 → 107.984 (+9,6 %) | 0 → 0 |
| Schmied, Zwerg | 40.698 → 42.195 (+3,7 %) | 112.774 → 117.914 (+4,6 %) | +15,1 → +9,5 % |
| Schmied, Elb | 37.213 → 38.003 (+2,1 %) | 100.289 → 106.876 (+6,6 %) | +1,9 → −1,1 % |
| Schmied, Halbling | 31.566 → 32.099 (+1,7 %) | 93.372 → 94.018 (+0,7 %) | −5,5 → −13,4 % |
| Parfumeur, Mensch | 39.681 → 42.074 (+6,0 %) | 121.156 → 130.678 (+7,9 %) | 0 → 0 |
| Parfumeur, Zwerg | 37.193 → 38.914 (+4,6 %) | 119.853 → 124.134 (+3,6 %) | −1,1 → −5,2 % |
| Parfumeur, Elb | 43.390 → 44.985 (+3,7 %) | 131.326 → 143.676 (+9,4 %) | +8,7 → +10,3 % |
| Parfumeur, Halbling | 38.658 → 37.712 (−2,4 %) | 113.923 → 120.189 (+5,5 %) | −6,2 → −8,3 % |

**Befund:**
- Die Wirtschaft wächst im Mittel um 4,6 %: Die Knoten für Werkstatt und Markt (Zeit, Zutaten, Lohn, Erlös) bringen den Handwerkern +3 bis +10 %. Prediger, Geldleiher, Gardist und Dieb haben kaum Ware am Markt und gewinnen −3 bis +3 %. Darum rutschen Dieb (−16,8 %) und Parfumeur (+16,4 %) knapp aus dem Band; beide lagen schon auf main am Rand (±14,2 %). Jede einzelne Änderung liegt innerhalb von etwa zwei Fehlern des Mittels (≈ 1.700–1.800 Gulden für den Unterschied zweier Mittel), das Muster (Handwerk vorn, Berufe ohne Ware hinten) aber in allen zehn Zeilen.
- **Völker:** Die KI wählt den Pfad nach dem stärksten Talent: Zwerge meist Handwerk, Elben Rhetorik, Halblinge Nacht und Nebel, Menschen Verhandeln oder Handwerk. Nach 20 Jahren gewinnen darum Menschen am meisten (+6 bis +7 %), Halblinge am wenigsten (−2 bis +2 %). Nach 40 Jahren holen die Elben auf (+6,6 / +9,4 %, gegen Menschen fast wie auf main) – vermutlich, weil ihr langes Leben mehr Knoten und ein größeres Vermächtnis bringt (nicht einzeln gemessen). Zwerge leben ebenfalls länger, gewinnen aber weniger als Menschen (+4,6 / +3,6 %) – ihr Vorsprung als Schmied schrumpft von +15,1 auf +9,5 %. Der Halbling-Schmied fällt gegen den Menschen von −5,5 auf −13,4 % (Pfad der Schatten bringt dem Schmied fast nichts). Elben und Zwerge ziehen also nicht davon.
- Die KI-Häuser mit mehreren Betrieben gewinnen mehr als der Spieler mit einem (Werkstatt-Knoten zählen in jedem Betrieb): „Schwer“ 1,69 → 1,96; gegen den Bezugsspieler mit derselben Strategie bleiben sie im Rahmen (1,27 → 1,21).
- Der Nutzer hat nachsteuern lassen: siehe „Lebensweise: Nachsteuerung“ gleich darunter.

## Lebensweise: Nachsteuerung (Datenversion 74, 8.11.2026)

**Was sich geändert hat** (Entscheidungen in `docs/bereiche/kern.md`, „Lebensweise“, Zeilen „Nachsteuerung“). **Kein Grundwert eines Berufs ist geändert.**
- **Dieb:** Der Pfad der Schatten traf die Haupteinnahme des Diebes, die Taschendiebe, bisher nicht. „Leise Sohlen“ (Reihe 1) bringt den eigenen Taschendieben jetzt 5 % mehr Beute (`beuteFaktor` 1,05).
- **Parfumeur:** Kein Knoten wirkt für ihn überproportional.
  - Sein Umsatz je Gewinn liegt wie bei Prediger und Steinmetz (`messen lebensweg`: 7.544 zu 2.892 im Jahr).
  - Stufe 3 erreicht in 20 Jahren kein Spieler mit einem Betrieb, „Meisterstück“ zählt also nicht.
  - Er gewann vorher +6,0 %, weniger als Schmied, Tischler und Steinmetz; er stand nur schon auf main am Rand. Darum gibt es hier keinen eigenen Eingriff.
- **KI-Pfad:**
  - Ein Haus mit einem Betrieb mit Ware bekommt +2 auf den Pfad des Meisters.
  - Den Pfad der Schatten nimmt die KI nur, wenn das Haus einen Betrieb des Diebes führt (dann ebenfalls +2).
  - Ein Pfad ohne eigenen Knoten wird jedes Jahr neu gewählt. Bisher hielt der Kern beim ersten Buchen das stärkste Talent fest, und neue Erben und Ehepartner blieben dabei.
  - Vorher folgten rund 30 % der Oberhaupt-Jahre jedes Berufs dem Pfad der Schatten, auch bei Menschen. Häuser auf diesem Pfad hatten nach 20 Jahren deutlich weniger Zuwachs.

Gemessen auf main `b5444c09` (#371, Hafen und Handgeld; bis `2da3d75d` ohne Änderung an Kern und Daten) + diesem PR (`46f9eaab`), `messen bericht 20 30` (je 1.320 Partien, keine mit Fehler; main 33,4 Min., Branch 36,8 Min.) und `messen bericht 40 30 --teile=2` (je 240 Partien; 16,5 bzw. 14,3 Min.). Last auf der geteilten NAS 7 bis 22 bei 8 Kernen, `--parallel=7`. Dateien: `docs/messungen/balancing-2026-11-08-main-b5444c09.json` gegen `…-lebensweise-nachgesteuert.json`, `…-voelker40-main-b5444c09.json` gegen `…-voelker40-lebensweise-nachgesteuert.json`.

| | main b5444c09 | mit Lebensweise, nachgesteuert |
|---|---|---|
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 8/10 (Dieb −19,6 %, Parfumeur +18,1 %) | 8/10 (Dieb −21,1 %, Parfumeur +16,7 %) |
| Mittel des Zuwachses | 30.915 | 33.081 (+7,0 %) |
| KI ÷ Bezugsspieler (Median); „Schwer“ | 1,21; 1,88 | 1,20; 1,79 |
| Messstadt: Vermögen je KI-Haus allein / 3 / 8 Häuser | 86.377 / 52.890 / 44.887 | 99.410 / 60.571 / 51.192 |
| Gaunerei der KI: Diebstahl / Einbruch / Sabotage je Jahr | 0,46 / 0,82 / 0,17 | 0,43 / 0,81 / 0,17 |
| Spitzel / Gericht gesamt je Jahr (ein Betrieb, KI geführt) | 95 / 206 | 95 / 202 |
| Stadtkasse, Mittel aller Jahre (Greybox / Probestadt) | −3.208 / −6.976 | −3.526 / −6.690 |
| Karren in Not / nach einem Jahr ohne Fahrt verkauft | 0 / 47 | 0 / 74 |

Reinvermögen nach 20 Jahren je Beruf (Mensch, ein Betrieb, Greybox, 30 Startwerte; ± Fehler des Mittels; in Klammern der Abstand des Zuwachses zum Mittel):

| Beruf | main b5444c09 | nachgesteuert | Änderung |
|---|---|---|---|
| Schmied | 35.983 ± 1.091 (+3,5 %) | 40.128 ± 1.127 (+9,2 %) | +11,5 % |
| Tischler | 31.765 ± 977 (−10,2 %) | 33.407 ± 1.239 (−11,1 %) | +5,2 % |
| Steinmetz | 37.985 ± 1.159 (+9,9 %) | 41.812 ± 1.373 (+14,3 %) | +10,1 % |
| Alchimist | 35.436 ± 1.252 (+1,7 %) | 37.635 ± 1.261 (+1,7 %) | +6,2 % |
| Wirt | 33.581 ± 993 (−4,3 %) | 35.614 ± 1.199 (−4,4 %) | +6,1 % |
| Prediger | 35.559 ± 1.414 (+2,1 %) | 37.587 ± 1.449 (+1,5 %) | +5,7 % |
| Dieb | 28.851 ± 1.246 (−19,6 %) | 30.107 ± 1.435 (−21,1 %) | +4,4 % |
| Parfumeur | 40.512 ± 1.120 (+18,1 %) | 42.607 ± 1.295 (+16,7 %) | +5,2 % |
| Geldleiher | 35.702 ± 1.068 (+2,5 %) | 37.735 ± 1.239 (+2,0 %) | +5,7 % |
| Gardist | 33.773 ± 787 (−3,7 %) | 34.175 ± 882 (−8,8 %) | +1,2 % |
| Dieb (wagemutig, nicht im Mittel) | 22.104 ± 991 | 25.108 ± 1.195 | +13,6 % |

**Völker** (Reinvermögen, Abstand zum Menschen desselben Berufs):

| Beruf, Volk | 20 Jahre main → nachgesteuert | 40 Jahre main → nachgesteuert | gegen Mensch nach 40 Jahren (main → nachgesteuert) |
|---|---|---|---|
| Schmied, Mensch | 35.983 → 40.128 (+11,5 %) | 103.178 → 111.160 (+7,7 %) | 0 → 0 |
| Schmied, Zwerg | 40.627 → 44.060 (+8,5 %) | 107.901 → 124.702 (+15,6 %) | +4,6 → +12,2 % |
| Schmied, Elb | 36.156 → 38.335 (+6,0 %) | 98.774 → 113.334 (+14,7 %) | −4,3 → +2,0 % |
| Schmied, Halbling | 32.044 → 34.305 (+7,1 %) | 95.044 → 98.319 (+3,4 %) | −7,9 → −11,6 % |
| Parfumeur, Mensch | 40.512 → 42.607 (+5,2 %) | 117.340 → 130.643 (+11,3 %) | 0 → 0 |
| Parfumeur, Zwerg | 36.739 → 38.609 (+5,1 %) | 118.304 → 125.559 (+6,1 %) | +0,8 → −3,9 % |
| Parfumeur, Elb | 42.971 → 45.631 (+6,2 %) | 128.824 → 145.656 (+13,1 %) | +9,8 → +11,5 % |
| Parfumeur, Halbling | 37.714 → 40.356 (+7,0 %) | 114.936 → 124.921 (+8,7 %) | −2,0 → −4,4 % |

**Befund:**
- **Schon main `b5444c09` hat Dieb und Parfumeur außerhalb des Bands** (−19,6 / +18,1 %; vor #371 −14,2 / +14,2 %).
  - Das Handgeld trifft den Dieb: Gefangene Taschendiebe werden mit Handgeld ersetzt, dazu kommt mehr Gericht.
  - Die Lebensweise verschiebt den Dieb jetzt um −1,5 Punkte (vor der Nachsteuerung −2,6) und den Parfumeur um −1,4 Punkte (vorher +2,2).
  - Auf der Basis vor #371 lagen mit der Nachsteuerung alle zehn Berufe im Band (Teilmessung `--teile=1` auf `be885074`: Dieb −11,9 %, Parfumeur +14,9 %).
  - Dass die Lebensweise neutral bleibt und Dieb und Parfumeur über ihre Grundwerte nachgesteuert werden, hat der Teamleiter entschieden (offener Punkt in `docs/bereiche/kern.md`).
- **Halbling-Schmied** gegen den Menschen nach 40 Jahren: main −7,9 %, vor der Nachsteuerung −5,5 → −13,4 % (−7,9 Punkte, alte Basis), jetzt −7,9 → −11,6 % (−3,7 Punkte). Der Fehler des Unterschieds liegt bei etwa 5 Punkten, der Rest ist also nicht von main zu unterscheiden.
  - Halblinge haben nach 40 Jahren weniger Knoten (9,0 gegen 12,6 je Partie, `messen lebensweg 40 30`), weil sie früher sterben (60 gegen 64 Jahre), später volljährig werden und weniger Heiratskandidaten haben. Das gehört zum Volk, nicht zur Pfadwahl.
- **Zwerge** folgen jetzt verlässlich dem Pfad des Meisters (Handwerk 3 + 2) und leben lang: Der Zwerg-Schmied steigt gegen den Menschen von +4,6 auf +12,2 % (vor #371 auf main +15,1 %). Elben holen nach 40 Jahren ebenfalls auf (+2,0 / +11,5 %).
- **Handwerk** gewinnt am meisten (Schmied +11,5 %, Steinmetz +10,1 %), weil jetzt fast jedes Handwerkshaus dem Pfad des Meisters folgt. Der Gardist gewinnt am wenigsten (+1,2 %).
- Die KI gegen den Bezugsspieler bleibt im Rahmen (1,21 → 1,20). Die Gaunerei der KI ändert sich kaum, obwohl ihre Häuser den Pfad der Schatten nicht mehr nehmen.

## Stress (Charaktersystem Teil 3b, Datenversion 77, 9.11.2026)

**Was neu ist:** Oberhaupt, Erbe und Ehepartner der Häuser haben Stress (0–100). Quellen: Taten gegen den eigenen Charakter (`stress.taten`, z. B. ehrlich und Gaunerstück +10), eine Aktivität, die man nicht mag (+8), Trauer (+5 … +30, jeder andere Tod im Haus +8), Streit (+10), ein Jahr mit Verlust (+5), Bargeld im Minus (+10), Gericht (+15 / +20 / +25), Krankheit (+5, Pest im Haus +10); dazu, was das Haus von außen trifft (Nachtrag): Diebstahl +10, Brand oder Anschlag +15, Überfall +8 (öffentliche Meldung ab Wichtigkeit Hoch), Wahl verloren +12, Antrag abgelehnt +8, je Betrieb mit Verlust +10, Ware einer eigenen Werkstatt unter Preisfaktor 1,1 +10. Ventile: Zechen und Messe −15, Jagd −30 (× 1,5, wenn man sie mag), je Art einmal im Jahr; jedes Jahr −15. Folgen ab 40 (Erfahrung × 0,75, Gefahr bei Aktivitäten +5 Punkte) und ab 70 (Erfahrung × 0,5, Talente −½, Krankheit × 1,25, Ehepartner −5, KI-Vorsicht × 1,2); bei 100 Zusammenbruch (Zug oder leichte Krankheit, danach 60). Die KI meidet ab 40, was stresst, und nutzt ab 20 übrige AP für ein Ventil. Entscheidungen in `docs/bereiche/kern.md` „Stress“ und `spiel-ki.md` „KI nach Stress“.

**Messung** (gemessen auf main `047cabd9` + diesem PR, `1961140a`, mit den Quellen des Nachtrags, gegen main `432ceee2` mit denselben Startwerten – seither hat main nur die Kartenwerkstatt geändert, die Simulation rechnet gleich; 12 Kerne, niedrige Priorität): `messen bericht 20 30` (1.320 Partien, 4 Min.) → `docs/messungen/balancing-2026-11-09-stress.json`, `messen bericht 40 30 --teile=2` (240 Partien, 2 Min.) → `…-voelker40-stress.json`. Der Vergleich main `432ceee2` rechnet Zahl für Zahl wie `…-voelkerbonus3.json` bzw. `…-voelker40-voelkerbonus3.json` (#384). Probe: Mit `--ohne=stress` (der Abschnitt fehlt, sonst derselbe Code) rechnen die Berufe des Branches Zahl für Zahl wie main. Der erste Stand ohne die Quellen des Nachtrags (`a3ed79df`) lag ebenso im Rauschen (Mittel −1,1 %, jeder Beruf −4,0 … +1,4 %).

| | main `432ceee2` | mit Stress |
|---|---|---|
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 9/10 (Tischler −15,7 %) | 9/10 (Tischler −17,6 %) |
| Mittel des Zuwachses | 32.944 | 32.834 (−0,3 %) |
| KI ÷ Bezugsspieler (Median); „Schwer“ | 1,15; 1,83 | 1,14; 1,85 |
| Messstadt: Vermögen je KI-Haus allein / 3 / 8 Häuser | 96.119 / 59.059 / 49.834 | 95.722 / 58.410 / 48.194 |
| Gaunerei der KI: Diebstahl / Einbruch / Sabotage je Jahr | 0,45 / 0,80 / 0,17 | 0,44 / 0,77 / 0,17 |
| Spitzel / Gericht gesamt je Jahr (ein Betrieb, KI geführt) | 94 / 190 | 94 / 191 |
| Stadtkasse, Mittel aller Jahre (Greybox / Probestadt) | −3.304 / −6.984 | −3.232 / −7.056 |
| Karren in Not / nach einem Jahr ohne Fahrt verkauft | 0 / 67 | 1 / 63 |

Reinvermögen nach 20 Jahren je Beruf (Mensch, ein Betrieb, Greybox, 30 Startwerte; ± Fehler des Mittels; in Klammern der Abstand des Zuwachses zum Mittel):

| Beruf | main `432ceee2` | mit Stress | Änderung |
|---|---|---|---|
| Schmied | 40.001 ± 1.218 (+9,3 %) | 39.541 ± 1.391 (+8,2 %) | −1,1 % |
| Tischler | 31.756 ± 1.523 (−15,7 %) | 31.072 ± 1.532 (−17,6 %) | −2,2 % |
| Steinmetz | 40.400 ± 1.267 (+10,5 %) | 39.089 ± 1.406 (+6,9 %) | −3,2 % |
| Alchimist | 36.820 ± 1.229 (−0,4 %) | 37.079 ± 1.330 (+0,7 %) | +0,7 % |
| Wirt | 36.767 ± 1.081 (−0,5 %) | 38.019 ± 967 (+3,6 %) | +3,4 % |
| Prediger | 37.548 ± 1.287 (+1,8 %) | 38.394 ± 1.321 (+4,7 %) | +2,3 % |
| Dieb | 34.346 ± 1.138 (−7,9 %) | 33.805 ± 1.171 (−9,2 %) | −1,6 % |
| Parfumeur | 41.776 ± 1.303 (+14,7 %) | 40.741 ± 1.295 (+11,9 %) | −2,5 % |
| Geldleiher | 36.242 ± 1.121 (−2,1 %) | 36.102 ± 1.222 (−2,2 %) | −0,4 % |
| Gardist | 33.782 ± 823 (−9,6 %) | 34.503 ± 619 (−7,1 %) | +2,1 % |
| Dieb (wagemutig, nicht im Mittel) | 23.577 ± 1.196 | 25.351 ± 1.406 | +7,5 % |

Jede Änderung liegt innerhalb von etwa einem Fehler des Unterschieds (1.300–2.100 Gulden; der wagemutige Dieb gut einer); der Tischler war schon auf main außerhalb des Bandes (offener Punkt „Völkerboni ±3 %“).

**Völker** (Zuwachs nach 40 Jahren, Abstand zum Menschen desselben Berufs; Fehler eines Unterschieds etwa 5 Punkte):

| Beruf, Volk | main `432ceee2` | mit Stress |
|---|---|---|
| Schmied: Mensch / Zwerg / Elb / Halbling | 102.368 / +10,4 / +4,8 / −5,1 % | 105.531 / +5,6 / −0,3 / −7,7 % |
| Parfumeur: Mensch / Zwerg / Elb / Halbling | 120.139 / −2,8 / +9,4 / −0,1 % | 120.946 / −0,6 / +8,3 / −3,1 % |

**Wie viel Stress die Oberhäupter tragen – erster Stand ohne die Quellen des Nachtrags** (`messen stress 20 30`, Greybox, Spieler KI-geführt mit Schmied, Wirt, Dieb, Parfumeur, dazu die KI-Häuser; 9.600 Oberhaupt-Jahre): am Jahresende Ø 2,5 (Median 0, q90 5, höchstens 85), **99,8 % ruhig, 0,2 % angespannt, 0 % zermürbt, kein Zusammenbruch**. Je 100 Oberhaupt-Jahre (Oberhaupt, Ehepartner, Erbe zusammen): Quellen etwa +520 – erkrankt +138, verurteilt +61, Gaunerstück (ehrlich) +52, angeklagt +48, Trauer um ein Kind +80, um den Ehepartner +43, Pranger (hochmütig) +33, Jahr mit Verlust +14, Bestechung (ehrlich) +14, Üben (träge) +12, Stadtpalais oder Stadthof (bescheiden) +9; Ventile −110 (Zechen, Messe, Jagd); Abklingen −396. Eine Aktivität, die das Oberhaupt nicht mag, kommt nicht vor – die KI wählt sie nie. Proben mit langsamerem Abklingen (20 Jahre, 10 Startwerte): 10 statt 15 → 99,8 % ruhig, 5 → 98,9 % ruhig, 0,1 % zermürbt. **Befund:** Die KI spielt nach ihren Zügen und baut ab, bevor es eng wird; der Stress trifft vor allem einen Spieler, der gegen den Charakter seines Oberhaupts handelt. Wirtschaftlich bleibt er damit im Rauschen. Soll er auch bei der KI sichtbar werden, sind mehr oder stärkere Quellen der Hebel, nicht das Abklingen.

**Nachtrag: Quellen von außen** (Entscheidung des Nutzers: Der Stress soll auch bei der KI sichtbar werden; Ziel: einige Male angespannt im Leben, selten zermürbt, 1–5 % Zusammenbrüche). Was ein Haus ohnehin trifft, bringt jetzt Stress: Diebstahl, Brand oder Anschlag, Überfall (aus der öffentlichen Meldung), verlorene Wahl, abgelehnter Antrag, Betrieb mit Verlust, Preisverfall der eigenen Ware, jeder Tod im Haus; Gericht stärker. Gemessen mit `messen stress 40 20` (Greybox, Spieler KI-geführt mit Schmied, Wirt, Dieb, Parfumeur, dazu die KI-Häuser; 80 Partien, 12.720 Oberhaupt-Jahre; main `047cabd9` + diesem PR). „Ohne“ ist derselbe Stand mit den neuen Datenfeldern auf 0 und dem Gericht wie vorher; der höchste Stand im Jahr wird stündlich genommen, ein Zusammenbruch zählt als 100:

| | ohne die neuen Quellen | mit |
|---|---|---|
| Stress am Jahresende: Ø / Median / q90 | 3,4 / 0 / 10 | 12,0 / 10 / 31 |
| Oberhaupt-Jahre mit höchstem Stand ruhig / angespannt / zermürbt oder mehr | 97,4 / 2,5 / 0,1 % | 83,8 / 14,0 / 2,3 % |
| je Oberhaupt-Leben (25 Jahre): Jahre angespannt oder mehr / zermürbt oder mehr | 0,6 / 0,03 | 4,1 / 0,57 |
| Oberhäupter (ab 5 Jahren, n = 465), mindestens einmal angespannt / zermürbt | 35 / 2 % | 80 / 23 % |
| Oberhäupter mit Zusammenbruch | 0 % | 2,8 % (14 in 12.720 Jahren) |

Quellen je 100 Oberhaupt-Jahre (Oberhaupt, Ehepartner, Erbe; Summe, in Klammern Anzahl): Wahl verloren +391 (33), erkrankt +145 (29), Diebstahl +131 (13), Preise verfallen +124 (12), Überfall +95 (12), verurteilt +87, angeklagt +74, Betrieb mit Verlust +55 (6), Brand oder Anschlag +30 (2), Tod im Haus +8 (1), Antrag abgelehnt +6 (1); Ventile etwa −450, Abklingen −1.012. Der Preisfaktor der eigenen Werkstattware steht am Jahresende fast immer über dem Grundpreis (q10 1,09, Median 1,18, q75 1,23); deshalb die Schwelle 1,1 und nicht 1,0 (mit 1,0 kam „Preise verfallen“ 0,2-mal je 100 Jahre vor). Die Wirtschaft bleibt im Band (Tabellen oben).

## Geheimnisse (Charaktersystem Teil 3c, Datenversion 78, 9.11.2026)

**Was neu ist:** Oberhaupt, Ehepartner und Erbe der Häuser und die Ratsherren können ein Geheimnis hüten – Ehebruch (1,5 % im Jahr × Züge, nur Verheiratete), Ketzerei (beim Glaubenswechsel 20 %, Zyniker 1 % im Jahr), Schulden (das Oberhaupt mit Bargeld im Minus oder Krediten über der Hälfte des Reinvermögens) und Mord (das Opfer eines bestellten Giftanschlags stirbt daran); Ratsherren 25 % zu Partiebeginn, danach 2 % im Jahr. Andere Häuser erfahren davon über Spitzel (30 % ± 3 je Stern, auf einen Ratsherrn 40 %), Gerede (2 % im Jahr), Beichte (25 %, nutzbar erst nach dem Beichtbruch), der Ehepartner über einen Ehebruch (10 %). Genutzt wird mit Befehl `GeheimnisNutzen`: Erpresserbrief um Gulden, die Ratsstimme für die nächste Sitzung, Anzeige vor Gericht (Mord 25, Ehebruch und Ketzerei 20 Beweiskraft; Ketzerei nur mit Stadtglauben und gegen jemanden, der sich nach außen zu ihm bekennt), Bloßstellen (Ansehen für zwei Jahre, Meinungen, bei Schulden Höchstkredit × 0,75). Wer hütet, hat Stress. Die KI zeigt Mord an, erpresst gierig oder verschlagen, stellt Gegner bei der Wahl bloß und erpresst fehlende Ratsstimmen (nicht ehrlich, nur so viele wie zur Mehrheit fehlen). Entscheidungen in `docs/bereiche/kern.md` „Geheimnisse“ und `spiel-ki.md` „KI nach Geheimnissen“.

**Messung** (gemessen auf main `5a7f6c51` (#390 mit Teil 3b) + diesem PR (`09b61b2c`, mit der Ketzerei-Regel), 12 Kerne, niedrige Priorität). Vergleich: derselbe Stand mit `--ohne=geheimnisse` (der Abschnitt fehlt) – er rechnet Zahl für Zahl wie Teil 3b (`docs/messungen/balancing-2026-11-09-stress.json`; gelaufen auf dem 3b-Branch `80bc014a`, derselbe Baum wie main `5a7f6c51`). `messen bericht 20 30` (1.320 Partien, 4 Min.) → `docs/messungen/balancing-2026-11-09-geheimnisse.json`, `messen bericht 40 30 --teile=2` (240 Partien, 2 Min.) → `…-voelker40-geheimnisse.json`, `messen geheimnisse 20 20` (Greybox, Spieler KI-geführt mit Schmied, Wirt, Dieb, Parfumeur, 80 Partien).

| | ohne Geheimnisse (wie 3b) | mit Geheimnissen |
|---|---|---|
| Berufe im Band ±15 % (simuliert, ein Betrieb, 20 Jahre) | 9/10 (Tischler −17,6 %) | 9/10 (Tischler −15,3 %, knapp; Parfumeur +13,5 %) |
| Mittel des Zuwachses | 32.834 | 32.558 (−0,8 %) |
| KI ÷ Bezugsspieler (Median); „Schwer“ | 1,14; 1,85 | 1,05; 1,82 |
| Bezugsspieler / KI-Häuser nach 20 Jahren | 66.135 ± 3.288 / 78.374 ± 2.043 | 70.202 ± 2.820 / 78.514 ± 2.081 |
| Messstadt: Vermögen je KI-Haus allein / 3 / 8 Häuser | 95.722 / 58.410 / 48.194 | 95.008 / 58.885 / 47.284 |
| Gaunerei der KI: Diebstahl / Einbruch / Sabotage je Jahr | 0,44 / 0,77 / 0,17 | 0,45 / 0,77 / 0,17 |
| Spitzel auf Häuser / Gericht gesamt je Jahr (ein Betrieb, KI geführt) | 94 / 191 | 68 / 178 |
| Stadtkasse, Mittel aller Jahre (Greybox / Probestadt) | −3.232 / −7.056 | −3.284 / −6.846 |
| Karren in Not / nach einem Jahr ohne Fahrt verkauft | 1 / 63 | 1 / 84 |

Reinvermögen nach 20 Jahren je Beruf (Mensch, ein Betrieb, Greybox, 30 Startwerte; ± Fehler des Mittels):

| Beruf | ohne | mit Geheimnissen | Änderung |
|---|---|---|---|
| Schmied | 39.541 ± 1.391 | 39.594 ± 1.090 | +0,1 % |
| Tischler | 31.072 ± 1.532 | 31.570 ± 1.659 | +1,6 % |
| Steinmetz | 39.089 ± 1.406 | 38.861 ± 1.418 | −0,6 % |
| Alchimist | 37.079 ± 1.330 | 36.267 ± 1.099 | −2,2 % |
| Wirt | 38.019 ± 967 | 36.510 ± 949 | −4,0 % |
| Prediger | 38.394 ± 1.321 | 36.035 ± 1.841 | −6,1 % |
| Dieb | 33.805 ± 1.171 | 34.829 ± 1.174 | +3,0 % |
| Parfumeur | 40.741 ± 1.295 | 40.966 ± 1.317 | +0,6 % |
| Geldleiher | 36.102 ± 1.222 | 37.076 ± 1.116 | +2,7 % |
| Gardist | 34.503 ± 619 | 33.869 ± 777 | −1,8 % |
| Dieb (wagemutig, nicht im Mittel) | 25.351 ± 1.406 | 26.455 ± 1.404 | +4,4 % |

Jede Änderung liegt innerhalb von etwa einem Fehler des Unterschieds (1.000–2.300 Gulden); der Prediger am weitesten (−2.359, gut ein Fehler). Der Tischler war schon ohne Geheimnisse außerhalb des Bandes (offener Punkt „Völkerboni ±3 %“) und liegt jetzt knapp darüber. Der Bezugsspieler gewinnt 4.067 (knapp ein Fehler), daher KI ÷ Bezug 1,14 → 1,05. Weniger Spitzel auf Häuser, weil die Spitzel auf Ratsherren aus demselben Budget kommen (sie zählen im Bericht nur im Posten Gericht).

**Völker** (Zuwachs nach 40 Jahren, Abstand zum Menschen desselben Berufs; Fehler eines Unterschieds etwa 5 Punkte):

| Beruf, Volk | ohne | mit Geheimnissen |
|---|---|---|
| Schmied: Mensch / Zwerg / Elb / Halbling | 105.531 / +5,6 / −0,3 / −7,7 % | 106.918 / +5,6 / −1,4 / −8,0 % |
| Parfumeur: Mensch / Zwerg / Elb / Halbling | 120.946 / −0,6 / +8,3 / −3,1 % | 121.001 / −2,5 / +9,5 / −5,8 % |

**Häufigkeit je Partie** (`messen geheimnisse 20 20`, 80 Partien zu 20 Jahren; in Klammern der Anteil der Partien mit mindestens einem): entstanden 8,2 (100 %) – davon 3,0 Ratsherren zu Partiebeginn; Ehebruch in Häusern 1,9, bei Ratsherren 1,3; Ketzerei in Häusern 1,6, bei Ratsherren 1,7; Schulden bei Ratsherren 1,7, in Häusern 0,01; **Mord 0** (kein Giftopfer starb). Erfahren durch Gerede 8,3, durch Spitzel 2,2; der Ehepartner entdeckt einen Ehebruch 1,1 (65 %). Die KI erpresst 3,4 Ratsstimmen (74 %), setzt 6,8 Spitzel auf Ratsherren, schreibt 0,8 Briefe mit Geheimnis (46 %; 0,56 bezahlt), zeigt 0,49 an (35 %; 0,35 schuldig) und stellt 0,55 bloß (41 %); öffentlich werden 1,04 Geheimnisse. Je Beruf des Spielers kaum Unterschied (Briefe 0,7–0,9, Ratsstimmen 3,0–3,85, Anzeigen 0,35–0,7).

Vorstände mit denselben Messungen: **Vor der Ketzerei-Entscheidung** (Ketzerei anzeigbar, sobald ein Stadtglaube gilt; `7fac6918`): Berufe fast Zahl für Zahl gleich (Schmied 39.560, Tischler 31.676 = −15,0 %, damit 10/10 im Band, Prediger 35.967), Anzeigen 0,50 (0,38 schuldig) – ein Stadtglaube gilt in KI-Partien selten, die Regel ändert wenig. **Vor den Befunden der Prüfung** (`3db333af` auf main `7b9516f1` + 3b `ab93e848`): 3,8 Ratsstimmen und 8,2 Spitzel auf Ratsherren – „nur so viele, wie zur Mehrheit fehlen“ spart ein Zehntel der Erpressungen; Berufe 9/10 im Band (Tischler −15,6 %), Mittel 32.752, KI ÷ Bezug 1,00. Erste Probe (20 Jahre, 5 Startwerte) mit höchstens einem Spitzel je Jahr statt des gemeinsamen Budgets: 16,9 Spitzel auf Ratsherren je Partie.

**Befund:** Geheimnisse sind in jeder Partie da, die KI nutzt sie vor allem im Rat (Ratsstimmen); Briefe, Anzeigen und Bloßstellen gibt es in knapp der Hälfte der Partien. Die Wirtschaft bleibt im Rauschen (der Tischler liegt wie ohne Geheimnisse knapp außerhalb des Bandes). Schulden und Mord kommen in KI-Partien bei Häusern fast nie vor (die KI hat kaum Bargeld im Minus, nimmt keine Kredite, und Giftanschläge töten selten) – offener Punkt in `kern.md`.

## Personal-Nacharbeit: Gulden-Rechnung für jede Wirkung (Datenversion 79, 9.11.2026)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md` und `docs/bereiche/spiel-ki.md`, „Personal-Nacharbeit“; **Datenversion 79**): Der Schalter `werkstatt.jedeWirkungRechnen` gibt in `Werkstattwesen.MehrgewinnDurch` auch den Wirkungen einen Wert, die bisher 0 brachten. Dieselbe Rechnung gilt für Vorarbeiter-Eigenschaften (`Personalwesen.MehrgewinnJeJahr`, `ErwarteterVorarbeiterGewinn`), für den Kauf von Einrichtung (`Amortisationsjahre`) und für die Anzeige im Talentbaum. **Kein Grundwert ist geändert**, Beute und Sold bleiben.

| Wirkung (Eigenschaft, Einrichtung) | Rechnung |
|---|---|
| Lager + (Ordnungsliebend; Regale) | Stand der Betrieb im Vorjahr den Anteil s still: (s − s ^ (Durchfluss nachher ÷ vorher)) × Wert eines vollen Arbeitsjahres; Durchfluss je Karren = min(Ladung des Karrens, Lager × Waren) ÷ Fahrzeit hin und zurück (wie die KI beim Karrenkauf). Ein Handkarren (15) oder Ochsenkarren (2 × 20) fasst nicht mehr als das Lager – dann 0 |
| Fänge × 0,75 (Vorsichtig; Verkleidungstruhe) | erwartete Fänge im Jahr (Stunden × (1 − (1 − Fangchance) ^ Leute)) mit − ohne × Kosten je Fang = Handgeld + Buße je Spur |
| Spuren × 0,75 (Verschwiegen; Lederhandschuhe), nur im Versteck | nur, wo jemand sucht: Hat ein anderes Haus eine Wachstube (Razzia) oder ein Versteck (Auskundschaften), die erwartete Buße der Fänge aller Diebesbetriebe des Hauses; nach eigenen Einbrüchen die Buße für das Diebesgut (Zeugen); × Spuren von jetzt × 0,25. Den Beweis dessen, der einen Taschendieb fasst, ändern sie nicht |
| Einbruch +0,1 (Einbrecher; Dietriche, Meisterdietriche), nur im Versteck | Diebesgut des Vorjahres × (Chance mit ÷ ohne − 1), Chance 0,7 + 0,1 + vorhandene Dietriche, Deckel 0,95 |
| Erlös × 1,1 (Hehlerfreund), nur im Versteck | Diebesgut des Vorjahres × 0,1 |
| Razzia +0,1 (Spürnase; Hellebarden, Armbrüste), nur die Wachstube | nur nach Razzien im Vorjahr: Kopfgeld aus Urteilen (Kopfgeld des Vorjahres − Fänge fremder Taschendiebe × 50 ÷ Wachhäuser) × (Razzia-Chance mit ÷ ohne − 1) |
| Streife × 1,15 / 1,25 (Streifengänger; Wachhunde) | mehr Schutz der Streife (mit Deckel 0,4): eigener Raub und Brand in der Stadt im Vorjahr × mehr Schutz ÷ (1 − Schutz) + Fänge fremder Taschendiebe im Vorjahr × Kopfgeld 50 ÷ Wachhäuser × relativ mehr Fänge |
| Geleit × 0,85 / 0,8 (Geleitmann; Kettenhemden), nur die Geleitstube | Raub des Hauses an Karren und Schiffen im Vorjahr (Raub des Hauses ohne den aus den Lagern) × Anteil der eigenen Karren mit dem Geleit der Wache × (1 − Faktor) |

**Buße je Spur** = max(Mindestbuße, Bußfaktor × Beute einer Stunde) × Spitzelchance × Gnadengesuch (ohne die Spuren des Hauses: den Beweis eines Fangs hat, wer ihn fasst) – so rechnet die KI schon das Risiko einer Bestechung (Bußfaktor × Spitzelchance). Nachgerechnet an den Messungen seit dem Handgeld: Das Gericht des Diebes liegt je Fang 400–410 Gulden über dem Mittel der anderen Berufe (Messungen vom 8. und 9.11.: 243 ÷ 0,61, 170 ÷ 0,42, 173 ÷ 0,42), die Rechnung gibt ≈ 490 (Beute 325 je Stunde). **Diebesgut des Vorjahres** = (Umsatz der Diebesbetriebe − Beute der Taschendiebe aus dem Diebesbuch) × (1 − Umsatzsteuer) – nur, was am Markt verkauft wurde; Hehler und Kasse zählen nicht (zu wenig). Annahmen, die eher zu viel versprechen: je Spur eine Buße (das Gericht rechnet eine je Anklage über alle Taten, gedeckelt am Vermögen), Spuren senken die Buße im selben Maß, Blitz im Brandschaden (Streife), Schiffe und Beschlagnahme im Raub (Geleit), Stillstand auch durch fehlende Zutaten (Lager – dort aber nur, wenn ein Karren dann mehr lädt). Eine unabhängige Prüfung (opus) fand 0 hohe und 2 mittlere Befunde (Razzia mit dem Kopfgeld für Taschendiebe, Spuren auf dem Weg des Fängers) – beide behoben, siehe kern.md. **Wachsam** (Diebstahl × 0,5) rechnete schon vorher mit dem Raub des Vorjahres wie die verstärkte Eichentür und bleibt so.

Gemessen mit `messen bericht 20 30 --parallel=8` auf main `31b9a9b0` („vorher“) und main `31b9a9b0` + `1b9e9a0a` („nachher“, mit den Befunden der Prüfung), je 1.320 Partien → `docs/messungen/balancing-2026-11-09-personal-vorher.json` und `…-personal.json`. Ein erster Lauf auf main `f0f572d3` (vor #395 und vor der Prüfung) gab dasselbe Bild (Dieb −9,2 → −11,1 %, Gardist −7,1 → −6,5 %).

| Beruf (ein Betrieb, Mensch, 20 Jahre) | Reinvermögen vorher | nachher | Abstand zum Mittel vorher → nachher |
|---|---|---|---|
| Dieb | 34.829 ± 1.174 | 33.379 ± 1.253 | −5,3 → −9,4 % |
| Gardist | 33.869 ± 777 | 34.314 ± 761 | −8,3 → −6,6 % |
| Dieb (wagemutig geführt, nicht im Mittel) | 26.455 ± 1.404 | 27.837 ± 1.310 | −31,0 → −26,5 % |
| übrige Berufe | | | je ±0,4 Punkte; Tischler −15,3 % (schon auf main knapp außerhalb) |

| | vorher | nachher |
|---|---|---|
| Berufe im Band ±15 % / Mittel des Zuwachses | 9/10 / 32.558 | 9/10 / 32.440 |
| Dieb bis Bürger Ø (im Ziel 8–12 von 30) / Gardist | 7,3 (10) / 8,9 (29) | 7,4 (11) / 9,0 (29) |
| Dieb ausgewogen ohne / mit Wachhaus: Gewinn je Jahr, Fänge | 2.504 / 2.631; 0,42 / 0,56 | 2.488 / 2.637; 0,40 / 0,52 |
| Dieb: Beute je Jahr, Gericht je Jahr | 3.873, 301 | 3.873, 334 |
| Dieb wagemutig ohne Wachhaus: Gewinn, Fänge | 2.643; 0,42 | 2.718; 0,38 |
| Wache: Sold, Kopfgeld, Geleitgeld je Jahr; Razzien | 3.320, 48, 314; 0,96 | 3.315, 56, 313; 0,94 |
| KI ÷ Bezug (Median); „Schwer“ | 1,05; 1,82 | 1,06; 1,81 |

**Probe** (drei Startwerte, Greybox, 12 Jahre, das Haus des Spielers frei von der KI geführt, Stand nach der Prüfung): Der Dieb kauft die Lederhandschuhe erst, wenn jemand nach Spuren sucht – in einer von drei Partien im elften Jahr (erwartet 180 Gulden im Jahr für drei Schmugglerlöcher); sein Meisterdieb wird ohne Suchende und ohne Einbrüche weiter „Einbrecher“ (alle drei 0, die erste der Wahl). Der Gardist kauft wie vorher die Waffenkammer und in einer von drei Partien die Hellebarden (Kopfgeld aus Urteilen nach eigenen Razzien, erwartet 131 Gulden im Jahr); sein Vorarbeiter bleibt Antreiber. Wachhunde und Kettenhemden kauft er nicht: Streife und Geleit schützen alle Häuser, dem eigenen bringen sie kaum Gulden (Entscheidung des Nutzers: so lassen). Die Werkstätten wählen „Ordnungsliebend“ weiter fast nie – ihre Karren fassen nicht mehr als das Lager.

**Beute und Sold** bleiben: Dieb und Gardist liegen im Band. Der Dieb verliert 1.450 Gulden nach 20 Jahren (gut ein Fehler des Unterschieds; Gewinn je Jahr −16, Beute gleich, Gericht +33 bei weniger Fängen – im Rauschen des Gerichts); der Gardist gewinnt 445. In der statischen Tabelle der Eigenschaften (Abschnitt Einrichtung) ist „Vorsichtig“ zu hoch (135 / 272 / 414 nach Stufe), weil die Probebetriebe des Berichts in einer Stadt mit vielen Probe-Wachhäusern stehen (Streife am Deckel, Fänge × 3).

## Hofstellen: Startplatz gewählt oder gelost (9.11.2026, Datenversion bleibt 79)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md`, „Hofstellen“): Statt fester Startgrundstücke sitzt jedes Haus auf einer **Hofstelle** (Werkstatt- und Wohnhausplatz). Der Spieler wählt eine Start-Hofstelle oder lost, jedes KI-Haus lost (eigene Zufallsquelle, alle übrigen Würfe bleiben); freie Hofstellen sind Bauplätze. Kein Wert in `wirtschaft.json` geändert. Die Karten: Köln 16 Hofstellen (8 Start, 6 frei aus den Werkstatt-Bauplätzen, 2 frei am Rheinhafen), Greybox 4 Start-Hofstellen – davon H3 und H4 gerückt, damit alle vier im Band ±10 % liegen (Karrenweg zum Markt 20,3 / 18,1 / 19,1 / 21,1 m; vorher H3 10,6 und H4 25,1 m).

**Warum die Greybox rücken musste:** Mit dem Los zählt jede Start-Hofstelle für den Spieler. Vor dem Rücken verlor der Spieler mit einem Betrieb auf H4 rund 20 % (Schmied nach 20 Jahren, 40 Startwerte: H1 34,7k, H2 35,0k, H3 37,5k, H4 27,9k), und der Gardist fiel mit dem Los aus dem Band (−17,1 %). Die Greybox ist die Bezugskarte des Balancing-Berichts, darum im selben PR (Entscheidung des Teamleiters).

Gemessen mit `messen bericht 20 100 --teile=1,5` (Greybox) bzw. `20 30 --teile=1,5 --karte=koeln` und `20 40 --teile=3 --fairness=greybox,koeln` auf main `d4d2198c` („main“) und main `d4d2198c` + diesem PR (Stand `3188f4d0`; Köln auf `7b6465b7`, die Greybox-Änderung danach berührt Köln nicht). Die Berufe misst der Bericht **mit Los** (das ist künftig das Spiel); „ohne Los“ (`--startplaetze=vorgabe`) nur als Vergleich. Die Berichte: `docs/messungen/balancing-2026-11-09-hofstellen-*.json` (`vorher-greybox`, `greybox`, `greybox-ohne-los`, `vorher-koeln`, `koeln`, `startfairness`).

| Greybox, 100 Startwerte | main | mit Los | ohne Los |
|---|---|---|---|
| Berufe im Band ±15 % / Mittel des Zuwachses | 9/10 (Tischler −15,5 %) / 32.069 | 9/10 (Gardist −15,6 %) / 31.674 | 10/10 / 31.985 |
| Schmied / Tischler / Gardist / Dieb / Parfumeur | +8,1 / −15,5 / −6,1 / −8,7 / +11,6 % | +3,8 / −13,5 / −15,6 / −1,0 / +9,2 % | +9,3 / −13,0 / −6,2 / −9,5 / +7,4 % |
| KI ÷ Bezug (Median); „Schwer“ | 1,17; 1,92 | 1,17; 1,79 | 1,19; 1,80 |
| Bezug Ø / KI Ø | 66.216 / 77.565 | 63.759 / 74.985 | 64.930 / 75.654 |

Vor dem Rücken der Greybox (Stand `7b6465b7`, 100 Startwerte): mit Los Gardist −17,1 %, KI ÷ Bezug 1,13; ohne Los Zahl für Zahl wie main (30 Startwerte).

| Köln, 30 Startwerte | main | mit Los |
|---|---|---|
| KI ÷ Bezug; „Schwer“ | 1,20; 1,37 | 1,17; 1,30 |
| Berufe außerhalb ±15 % | Tischler −26, Prediger +41, Dieb −25, Geldleiher +18 % | Tischler −26, Prediger +40, Dieb −21, Geldleiher +17 % |

**Startfairness je Start-Hofstelle** (Abschnitt 3: der Spieler ohne Los nacheinander auf jeder Start-Hofstelle, die KI-Häuser auf ihrer Vorgabe; 40 Startwerte): Im Mittel aller Häuser verschiebt die Hofstelle das Vermögen nach 20 Jahren um −2 … +2 % (Greybox) bzw. −1 … +1 % (Köln). Der Spieler allein (Schmied, ein Betrieb, Reinvermögen nach 20 Jahren): Greybox H1 38,1k, H2 39,7k, H3 35,8k, H4 34,3k (−8 … +7 % um das Mittel; vor dem Rücken −20 % auf H4); Köln S1 … S8 35,7k … 39,0k (−4 … +6 %).

**Der Gardist hängt an der Hofstelle – nicht über den Karrenweg** (Probe nach dem Rücken, 60 Startwerte, Gardist mit einem Betrieb ohne Los auf jeder Hofstelle): Zuwachs H1 30,1k, H2 25,6k, H3 29,9k, H4 23,2k; Sold je Jahr 3.324 / 2.945 / 3.319 / 2.941 bei gleich vielen Wachleuten (4,8–4,9) – die Leistung je Minute der Wache am Jahresende ist auf H2 und H4 11 % niedriger (4,43 gegen 4,98), das Kopfgeld gleich. Die Wache fährt keine Karren; die Ursache liegt in der Leistung der Leute (Ausfälle oder Tempo) und ist offen (kern.md). Darum fällt der Gardist mit Los knapp aus dem Band, ohne Los nicht.

## Entscheidungen: Unterwelt, Krankheit, Erbe, Geheimnis, Mahnung (Benachrichtigungen Stufe 3, Datenversion 81 und 82, 10.11.2026)

Häuser von Menschen bekommen Fragen mit Frist und Voreinstellung (Einzelheiten in `docs/architektur/oberflaeche.md` und `docs/bereiche/kern.md`). Auf die Wirtschaft wirkt nur, was die **Voreinstellung** tut, wenn niemand antwortet: Lösegeld wird gezahlt, wenn das Geld reicht (sonst wie bisher abgelehnt); bei einer Krankheit kommt der Medicus, wenn bezahlbar (120 Gulden, Pest 300), sonst Kräuterschnaps aus der Hausapotheke; Erbe, Geheimnis, Mahnung, Erpresserbrief und Schutzgeld tun nichts (wie bisher). KI-Häuser antworten wie bisher selbst.

**Messung** `messen bericht 20 20` (900 Partien), gemessen auf main d6d30810 (gleicher Kern wie main c4ceaf06, dazwischen nur Shader) gegen main c4ceaf06 + Teil 1 und 2 (Branch `phase5/entscheidungen-kern2`, 71b69aa1); JSON `docs/messungen/balancing-2026-11-10-entscheidungen-vorher.json` und `…-nachher.json`.

- Abschnitte mit KI-geführtem Messspieler (1 Berufe, 2 Völker, 3 Startfairness, 5 KI-Stärke, 6 Eigenschaften und Einrichtung, 7 Gauner, 9 Statut C) sind **Zahl für Zahl gleich** – ein KI-Haus bekommt keine Fragen.
- Abschnitt 4 (Messstadt, passiver Spieler, Vermögen je KI-Haus nach 20 Jahren): 1 Haus 81.477 → 80.650 (−1,0 %), 3 Häuser 62.281 → 63.129 (+1,4 %), 5 Häuser 56.560 → 55.110 (−2,6 %), 8 Häuser 49.286 → 48.972 (−0,6 %); der Fehler des Mittels liegt bei etwa 4.000 – im Rauschen.
- Abschnitt 8 (Hafen, passiver Spieler): Greybox mit Schiffshandel 14.473 → 14.296 (−1,2 %), ohne 13.044 → 13.252 (+1,6 %); Probestadt 14.298 → 13.918 (−2,7 %), ohne 13.304 → 13.132 (−1,3 %). Der Medicus kostet den passiven Spieler etwas Geld, rettet aber Angehörige; die Abstände „mit gegen ohne Schiffshandel“ verschieben sich im Rauschen (+11,0 → +7,9 % bzw. +7,5 → +6,0 %). Stadtkasse und Steuer ändern sich leicht mit, weil der Spieler anders lebt (Greybox Mittel aller Jahre −4.336 → −3.818).

**Passiver Spieler selbst** (Befund der Prüfung: im Bericht zählt er in Abschnitt 4 nicht mit). Eigene Messung: Greybox, Partieaufbau wie im Spiel (`NeuePartie()` mit Standardwerten, drei KI-Häuser), der Mensch gibt keinen Befehl, 40 Startwerte (3000–3039), 20 Jahre; gemessen auf main e353ad54 gegen main e353ad54 + diesen Branch (4c4b0407). Der Messcode war eine vorübergehende Testdatei und steht nicht im Repository.

| | vorher | nachher | Unterschied je Partie |
|---|---|---|---|
| Reinvermögen nach 10 Jahren, Mittel | 8.309 | 8.145 | −163 (−2,0 %, Fehler ±26) |
| Reinvermögen nach 20 Jahren, Mittel | 13.528 | 13.287 | −241 (−1,8 %, Fehler ±142) |
| Medicus durch die Voreinstellung | – | 110 Rufe in 40 Partien | 2,8 je Partie, 330 Gulden in 20 Jahren |
| Kräuterschnaps, Lösegeld | – | 0 | – (ein passiver Spieler kauft keinen Schnaps und wurde nie entführt) |

Der passive Spieler heiratet nicht; in allen Partien lebt am Ende nur das Oberhaupt, in beiden Läufen. Der Medicus heilt also nur das Oberhaupt; er kostet in 20 Jahren 330 Gulden, das Reinvermögen sinkt um 241 (etwas weniger als die Kosten, weil das geheilte Oberhaupt seine Talente früher zurückhat).

Ergebnis: Die Voreinstellungen ändern die Balance der KI-Häuser nicht. Ein Spieler, der keine Frage beantwortet, hat nach 20 Jahren im Mittel 1,8 % weniger Reinvermögen (−241 Gulden), fast ganz durch den Medicus (330 Gulden für 2,8 Rufe).

## Kirchen begrenzt: eine Kirche je Glaube (Datenversion 84, 11.11.2026)

Regel (Nutzer, 11.11.2026): In jeder Stadt steht höchstens eine Kirche eines Hauses je Glaube (`kirche.kirchenJeGlaube` = 1, gleich welcher Stufe, Baustellen zählen mit). Neubau, Kauf und Konvertieren mit eigener Kirche werden darüber abgewiesen; was steht, bleibt. Dazu die Anzeigenamen Kapelle → Kirche → Stadtkirche (Kennungen `Kirche`/`Dom`/`Kathedrale` unverändert). Messe und Kollekte rechnen wie bisher.

Messung `messen bericht 20 20` (900 Partien), gemessen auf main 12198f41 gegen main 12198f41 + diesen Branch:

| Abschnitt | vorher | nachher | Bemerkung |
|---|---|---|---|
| Völker, Startfairness, 1/3/5/8 Häuser, KI-Stärke, Gauner/Wache/Bank | – | – | Zahl für Zahl gleich |
| Berufe statisch, Einrichtung statisch, Statut C | – | – | gleiche Zahlen, nur die Namen Kapelle/Kirche/Stadtkirche |
| Prediger (Spieler KI-geführt), Reinvermögen Jahr 10 | 12.941 ± 567 | 13.170 ± 612 | +1,8 %, im Fehler |
| Prediger, Reinvermögen Jahr 20 | 34.151 ± 2.141 | 36.557 ± 2.199 | +7,0 %, gut eine Fehlerspanne |
| Prediger, Gewinn Jahr 20 | 4.660 ± 386 | 4.493 ± 364 | −3,6 %, im Fehler |
| KI-Häuser in den Prediger-Partien, Jahr 20 | 82.195 ± 3.028 | 82.359 ± 3.025 | gleich |
| Einrichtung des Predigers (simuliert), Mehrgewinn | 57 | 42 | im Rauschen (Streuung 233/255) |
| Steuer je Jahr eines Prediger-Betriebs (Hafen und Kasse) | 320 | 312 | im Rauschen |

Nur Partien mit einem Prediger weichen ab, und erst nach Jahr 5: Dort erwirbt kein Haus desselben Glaubens mehr eine zweite Kirche, und mit Kirche tritt niemand zu einem Glauben über, der schon eine hat. Alle anderen Berufe sind gleich; ihr Abstand zum Mittel der zehn Berufe ändert sich nur, weil der Prediger im Mittel steckt (z. B. Schmied Jahr 20 +4,4 % → +3,6 %). Keine Partie mit Fehler.

## Startaufstellung: jeder Beruf einmal, KI-Häuser gelost (11.11.2026, Datenversion 84 mit der Kirchengrenze)

Regel (Nutzer, 11.11.2026): Jeder Beruf höchstens einmal je Partie (Spieler und KI-Häuser zusammen); jedes KI-Haus bekommt Volk, Glauben und Beruf gelost (eigene Zufallsquelle aus dem Startwert, drei Würfe je Haus), nur aus den freien Berufen. Damit spielen die KI-Häuser auch Dieb, Gardist, Geldleiher, Prediger und Parfumeur, und auf „Schwer“ fehlt einem Haus ohne passenden Umland-Startplatz der Umlandbetrieb (die Karten haben keine Start-Duftgärten, -Klosterhöfe, -Wachtürme).

Messung `messen bericht 20 20` (900 Partien), gemessen auf main fd6861b8 + PR 1a/1b (Branch-Kopf 4d9104d5) gegen 4d9104d5 + diesen PR:

| Abschnitt | vorher | nachher | Bemerkung |
|---|---|---|---|
| Berufe simuliert (Spieler KI-geführt, ein Betrieb), außerhalb ±15 % | Gardist −21 % | Steinmetz +16 %, Prediger +23 %, Dieb −16 %, Gardist −26 % | Mittel 31.672 → 32.705; die Mitspieler sind jetzt andere Berufe |
| Jahre bis Bürger, Ø aller Berufe | 8,9 | 8,6 | Schmied 8,9 → 8,3, Steinmetz 10,5 → 8,3, Dieb 7,5 → 8,2 |
| Völker Schmied / Parfumeur (gegen Menschen) | 0 … +11 % / −6 … +3 % | 0 … +21 % / 0 … +14 % | die KI-Nachbarn wechseln je Startwert; Rauschen |
| Startfairness greybox / probestadt | −2 … +2 % / −1 … +1 % | −2 … +2 % / −2 … +2 % | Hofstellen bleiben fair |
| 8 Häuser (Messstadt), Vermögen je KI-Haus | 48.972 (−39 % gegen allein) | 57.383 (−3 %) | ohne doppelte Berufe kaum noch Gedränge auf einem Markt |
| KI-Stärke greybox, KI ÷ Bezug (Median) | 1,18 | 0,92 | davongezogen 5/60 → 0/60, abgeschlagen 1/60 → 3/60 |
| KI-Stärke „Schwer“, KI ÷ Bezug (Median) | 1,86 | 1,03 | davongezogen 23/60 → 1/60; Umland fehlt den neuen Berufen oft |
| Gaunerei der KI (Diebstahl je Jahr) | 0,44 | 0,36 | |
| Raub und Schaden je KI-Haus und Jahr | 325 | 245 | |
| Berufe statisch, Einrichtung statisch, Statut C | – | – | Rechnungen fast gleich (Startpreise mit anderen Mitspielern) |

Keine Partie mit Fehler. Die KI-Häuser sind im Mittel schwächer, weil sie jetzt auch Berufe führen, die die KI schlechter spielt (Dieb, Gardist), und auf „Schwer“ ohne Umland beginnen, wenn ihr Beruf keinen Umland-Startplatz hat. Der Bezugsspieler (gleiche Strategie wie die KI, Schmied) wird reicher, weil kein zweiter Schmied mehr neben ihm verkauft.

## KI-Stärke Leicht / Normal / Schwer (Datenversion 85, 11.11.2026)

Neue Gruppe `kiStaerke` (Nutzerentscheidung „Neue Partie und Höfe“): je Stufe Faktoren auf das Startgeld der KI-Häuser (`allgemein.startvermoegen`) und auf ihr Profil (`KiProfil.Reserve`, `Vorsicht`, `MaxAmortisationJahre`). **Normal** steht nicht in den Daten und rechnet genau wie bisher (Test: Verlauf mit und ohne Abschnitt gleich) – alle bisherigen Messungen gelten weiter.

| Stufe | Startgeld | Reserve | Vorsicht | Amortisation | Sinn |
|---|---|---|---|---|---|
| leicht | × 0,75 | × 1,5 | × 1,25 | × 0,75 | weniger Geld, plant vorsichtiger |
| normal | – | – | – | – | wie bisher |
| schwer | × 1,25 | × 0,75 | × 0,8 | × 1,25 | mehr Geld, greift Chancen schneller auf |

Maßvoll gewählt, mit `messen bericht` noch nicht gemessen (siehe `docs/bereiche/kern.md`; Schwer gegen Normal nebenbei im nächsten Abschnitt). Die Prüfung der Daten verlangt, dass „leicht“ nicht mehr Geld hat und nicht wagemutiger ist als Normal, „schwer“ umgekehrt.

### Startplatz je nach Stärke (Datenversion 116, 24.12.2026)

Beim Würfeln um die Startplätze zieht es die Rivalen je nach Stärke zur Stadtmitte (Nutzer, 23.12.2026: „je schwerer, desto näher“), mit Wohnhaus und Werkstatt. Es bleibt ein Los: Eine Stelle mit **halb so langem Weg zum Markt** ist so viel mal wahrscheinlicher.

| Stärke | Wert | in `kiStaerke` |
|---|---|---|
| Leicht | 1 (jede Stelle gleich, wie vorher) | – |
| Normal | 1,15 | `stadtmitteNormal` |
| Schwer | 2,5 (bis Datenversion 117: 2) | `stadtmitteSchwer` |

**Schwer 2 → 2,5 (Datenversion 118, Nutzer 27.12.2026: „HM-7 Empfehlung“):** Seit der Heumarkt westlich der Rheingasse liegt, stand Schwer in Köln kaum noch näher als Normal. Mittlerer Weg aller gesetzten Rivalen (Wohnhaus und Werkstatt) zum Markt in Minuten, 16 Startwerte (1 bis 16), in Klammern Schwer ÷ Normal:

| Karte, Rivalen | Normal | Schwer mit 2 | Schwer mit 2,5 |
|---|---|---|---|
| Köln, 7 | 118 | 90 (0,76; alte Platzlage 0,63) | 74 (0,62) |
| Probestadt, 7 | 94 | 74 (0,78) | 64 (0,68) |
| Messstadt, 7 | 119 | 88 (0,74) | 77 (0,64) |
| Greybox, 3 | 79 | 65 (0,83) | 60 (0,77) |

Zwischenwerte in Köln (16 Startwerte / nur 1 bis 3 wie im Test): 2,1: 0,73 / 0,83; 2,2: 0,70 / 0,79; 2,3: 0,69 / 0,83; 2,4: 0,65 / 0,74; 2,5: 0,62 / 0,69; 2,6: 0,60 / 0,75. Drei Startwerte schwanken stark, darum zählen die 16. In allen Partien fand jedes Haus Platz. Gemessen am 27.12.2026 auf main `d880198d2` + Zweig `leveldesign/heumarkt-west` (`488608ff2`) + dieser Änderung. Alle folgenden Messungen dieses Abschnitts nach der Tabelle „Vermögen mit 2 und 2,5“ gelten für 2 und die alte Platzlage.

**Vermögen mit 2 und 2,5** (Schwer, Taler nach 20 Jahren, Mittel, in Klammern die Streuung über die Partien; Änderung je Startwert gepaart, ± Standardfehler, eckig der 95-%-Bereich):

| Karte, Rivalen | Rivalen mit 2 → 2,5 | Änderung | Spieler mit 2 → 2,5 | Änderung |
|---|---|---|---|---|
| Köln, 7 | 65.097 (10.375) → 66.575 (9.148) | +2,3 ± 3,0 % [−3,2; 8,2] | 95.012 (24.775) → 98.685 (26.875) | +3,9 ± 2,5 % [−0,6; 8,9] |
| Köln, 3 | 71.506 (16.959) → 74.656 (12.785) | +4,4 ± 3,0 % [−1,0; 10,6] | 96.422 (8.426) → 94.684 (16.503) | −1,8 ± 3,0 % [−7,7; 3,4] |
| Greybox, 3 | 63.620 (11.874) → 64.174 (11.791) | +0,9 ± 0,7 % [−0,4; 2,5] | 80.109 (25.587) → 75.607 (27.029) | **−5,6 ± 2,7 % [−11,4; −1,0]** |
| Probestadt, 7 | 63.637 (6.433) → 62.192 (7.549) | −2,3 ± 2,0 % [−6,0; 1,6] | 97.166 (33.381) → 92.409 (27.124) | −4,9 ± 6,5 % [−16,1; 9,3] |
| Probestadt, 3 | 72.085 (13.357) → 72.759 (11.120) | +0,9 ± 2,8 % [−4,4; 6,3] | 96.625 (14.973) → 98.583 (14.037) | +2,0 ± 2,0 % [−1,7; 6,0] |

- In Köln verliert der Spieler mit 2,5 nicht messbar mehr als mit 2, die Rivalen gewinnen nicht messbar. Nur auf der Greybox-Karte liegt der Verlust des Spielers außerhalb der Streuung. Bei zehn Vergleichen kann einer davon auch Zufall sein. Kleinere Unterschiede als etwa 5 % (Probestadt mit 7 Rivalen: etwa 13 %) kann diese Messung nicht ausschließen.
- Bankrott ging in keiner Partie jemand.
- Zielband: Der Bürgerrang der Rivalen liegt im Mittel weiter bei 8 bis 12 Jahren (Köln 7: 9,3 → 8,9; Köln 3: 9,8 → 9,4; Greybox 10,0 → 9,8; Probestadt 7: 9,3 → 9,4; Probestadt 3: 10,2 → 9,8; aus Fünfjahreswerten geschätzt, nur wer ihn erreicht). Für den Spieler sagt die Messung dazu nichts: Ihn führt hier eine KI, die mehrere Betriebe aufbaut und mit 2 wie mit 2,5 nach rund 6 Jahren Bürger ist (Greybox rund 8). Das Zielband gilt für einen Betrieb und wird mit Normal gemessen, dort wirkt `stadtmitteSchwer` nicht.

Gemessen am 27.12.2026 auf main `d880198d2` + Zweig `leveldesign/heumarkt-west` (`488608ff2`) + `1fac53ea1`, je 20 Startwerte ab 1: `messen startplatz 20 20 --karten=… --rivalen=… --stufen=Schwer:2,Schwer:2.5` (in Teilen über `--ab=`).

**Maß:** die Fahrzeit eines Handkarrens von der Haustür zum nächsten Marktplatz, für jeden Beruf gleich, nicht die Luftlinie. Die Luftlinie ordnet die Stellen nur in Köln fast genauso (Rangkorrelation 0,92 bis 0,96); in Probestadt, Messstadt und Greybox sagt sie wenig (0,03 bis 0,55). Beispiel Probestadt: 37 m Luftlinie zur Mitte des Marktplatzes, aber 212 Minuten Fahrt.

**Warum nach dem Verhältnis der Wege:** Doppelt so lange Fahrt kostet einen Warenberuf 29 ± 1 % seines Vermögens nach 20 Jahren (644 Rivalen der Stärke Normal), im Mittel aller Berufe 21 ± 1 % (920). Dieb, Gardist und Geldleiher merken nichts. Unter 40 Minuten bringt noch mehr Nähe nichts:

| Rivalen mit Warenberuf | bis 19 Minuten | 20 bis 39 | 40 bis 79 | 80 bis 159 | ab 160 |
|---|---|---|---|---|---|
| beide Stärken (1.288) | +41 ± 4 % | +42 ± 2 % | +19 ± 3 % | −10 ± 2 % | −36 ± 2 % |
| nur Normal (644) | +50 ± 6 % | +50 ± 4 % | +27 ± 4 % | −7 ± 3 % | −40 ± 2 % |

(Vermögen nach 20 Jahren gegen das Mittel desselben Berufs bei gleicher Karte, Rivalenzahl und Stärke, „heute“ und „neu“ zusammen.)

Gemessen am 25.12.2026 auf main **`0f97b85b7`** + diesem PR (`49df3ef20`) mit `messen startplatz 20 20 --stufen=Normal:1,Schwer:1,Normal:1.15,Schwer:2`: 400 Partien zu 20 Jahren, Startwerte 1 bis 20, in „heute“ und „neu“ dieselben Häuser, Berufe und Würfe. „Heute“ heißt: jede Stelle gleich wahrscheinlich. Der Spieler nimmt immer die beste freie Werkstattstelle, danach führt ihn die KI.

| Stärke | Karte, Rivalen | Fahrt der Werkstatt, Minuten (± Streuung) | Wohnhaus, Minuten | Werkstätten bis 60 Minuten | Vermögen der Rivalen nach 5 / 10 / 20 Jahren | Vermögen des Spielers nach 20 Jahren |
|---|---|---|---|---|---|---|
| Normal | Köln, 7 | 153 ± 94 → 143 ± 95 | 143 → 128 | 24 → 27 % | +3 / +3 / 0 ± 3 % | −4 ± 3 % |
| Normal | Köln, 3 | 149 ± 81 → 137 ± 85 | 149 → 128 | 18 → 27 % | +4 / +4 / +1 ± 5 % | +5 ± 2 % |
| Normal | Probestadt, 7 | 113 ± 62 → 108 ± 60 | 121 → 114 | 34 → 34 % | +1 / −2 / 0 ± 2 % | 0 ± 4 % |
| Normal | Probestadt, 3 | 99 ± 63 → 96 ± 62 | 122 → 120 | 43 → 47 % | 0 / −3 / +2 ± 3 % | +2 ± 2 % |
| Normal | Greybox, 3 | 101 ± 52 → 96 ± 52 | 101 → 95 | 28 → 30 % | +1 / +1 / +3 ± 2 % | +2 ± 7 % |
| **Normal** | **Mittel** | | | | **+1 ± 1 %** (20 Jahre) | **+1 ± 2 %** |
| Schwer | Köln, 7 | 153 ± 94 → 100 ± 82 | 143 → 57 | 24 → 49 % | +15 / +11 / +10 ± 4 % | −1 ± 3 % |
| Schwer | Köln, 3 | 149 ± 81 → 89 ± 74 | 149 → 49 | 18 → 57 % | +20 / +17 / +18 ± 5 % | +1 ± 3 % |
| Schwer | Probestadt, 7 | 113 ± 62 → 96 ± 61 | 121 → 77 | 34 → 45 % | +4 / +6 / +3 ± 3 % | −9 ± 5 % |
| Schwer | Probestadt, 3 | 99 ± 63 → 78 ± 60 | 122 → 74 | 43 → 62 % | +9 / +1 / +7 ± 4 % | −1 ± 3 % |
| Schwer | Greybox, 3 | 101 ± 52 → 94 ± 55 | 101 → 76 | 28 → 33 % | +4 / +3 / +2 ± 4 % | −12 ± 7 % |
| **Schwer** | **Mittel** | | | | **+8 ± 2 %** (20 Jahre) | **−5 ± 2 %** |

- **Genauigkeit:** Die ± in der Tabelle sind Standardfehler. 95-%-Bereiche für die Rivalen auf Schwer: Köln, 3: +18 % [10 bis 28]; Köln, 7: +10 % [4 bis 18]; Probestadt, 3: +7 % [1 bis 14]; Probestadt, 7: +3 % [−3 bis 9], also nicht von null zu unterscheiden. Beim Spieler schließt jeder einzelne Fall die Null ein oder berührt sie; belastbar ist das Mittel der fünf Fälle, −5 ± 2 % [−8 bis −1]. Auf Normal ist kein Wert von null zu unterscheiden.
- **Bankrotte:** keiner in 400 Partien. **Leicht** ist Bit für Bit die Platzwahl von vorher und nicht eigens über 20 Jahre gespielt.
- **Zonen** (Kern / Mauerring / Vorstadt): Köln mit sieben 37/63/0 → Normal 39/61/0, Schwer 35/65/0; mit drei 40/60/0 → 42/58/0 und 22/78/0. Heumarkt und Alter Markt liegen am Rand der Altstadt, darum ist „Kern“ dort nicht näher. Probestadt immer 100/0/0, Greybox 98/0/2 → 100/0/0 und 98/0/2.
- **Schwer gegen Normal**, Vermögen der Rivalen nach 20 Jahren: vorher +7 bis +12 %, jetzt in Köln +18 und +31 %, in der Probestadt +10 und +14 %, auf der Greybox +7 % (vorher +8 %).
- **Greybox:** Es gibt nur elf Werkstattstellen, und die Wohnhäuser der Rivalen verbauen die nahen. Darum gewinnen sie dort nichts Messbares.

**Was dem Spieler als Letztem bleibt** (`messen startplatz 0 60 --letzter --stufen=Leicht:1,Normal:1.15,Schwer:2`, je 60 Startwerte, bei denen er am schlechtesten würfelt; beste freie Werkstattstelle in Minuten):

| Karte, Rivalen | freie Stellen | heute und Leicht | Normal | Schwer | Schwer: schlechtester Fall |
|---|---|---|---|---|---|
| Köln, 7 | 124 bis 133 | 10 (in der Altstadt 14) | 10 (15) | 10 (22) | 10 (81) |
| Köln, 3 | 151 bis 156 | 10 (14) | 10 (14) | 10 (15) | 10 (15) |
| Probestadt, 7 | 60 bis 61 | 20 | 25 | 55 | 99 |
| Probestadt, 3 | 82 bis 84 | 12 | 13 | 19 | 42 |
| Greybox, 3 | 12 | 65 | 77 | 109 | 111 |

In Köln setzen die Rivalen nur in der Altstadt, Deutz mit dem Neumarkt bleibt frei. In der kleinen Probestadt wird es auf Schwer eng: In 27 % der Partien bleibt dem Letzten eine Stelle bis 40 Minuten (heute 90 %, Normal 83 %), in 73 % eine bis 80 (heute 98 %, Normal 95 %). Auch der schlechteste Fall ist noch besser als die durchschnittliche Stelle dort (105 Minuten). **Ausnahme ist die Testkarte Greybox:** Dort ist die beste freie Stelle des Letzten auf Schwer schlechter als die durchschnittliche (109 gegen 81 Minuten).

**Warum nicht stärker:** Im Trockenlauf (6.000 Lose je Wert) verkürzt der Wert 3 statt 2 die Werkstattwege in Köln noch von 104 auf 78 Minuten, nimmt dem Letzten in der Probestadt aber weitere 14 Minuten. Mit 1,25 statt 1,15 für Normal wüchse das Vermögen der Rivalen in Köln rechnerisch um mehr als 5 %.

**Zeit je Setzschritt** in Köln mit sieben Rivalen (Prozessorzeit auf dem NAS mit 2,2 GHz unter Last, 25.12.2026, alter und neuer Stand im Wechsel, je zehn frisch gestartete Partien, Median): Wohnhaus 31 ms (vorher 20), Werkstatt 52 ms (vorher 23), 90 % unter 60 ms. In der Werkstattzeit stecken jetzt die Einebnung des Geländes unter dem neuen Haus, die das Bild bisher gleich danach rechnete (beides zusammen vorher 40 ms), und die Karrenwege dieser Werkstatt, die bisher für alle auf einmal nach dem letzten Zug kamen. Zwei alte Halte schrumpfen: nach dem ersten Haus von 0,8 auf 0,2 s, nach dem letzten von 1,0 auf 0,2 s. Wegenetz und Wege rechnet jetzt der Partieaufbau hinter dem Ladebildschirm, beim ersten Mal je Stadt 3,7 statt 1,6 s (je acht Starts; rund 1,3 s davon sind nur vorgezogen), danach 0,15 statt 0,06 s je Partie. Seit dem 25.12.2026 sucht dabei jede Tür ihre Stelle am Netz nur einmal, sonst wären es 4,6 s.

**Unsicher:** 20 Startwerte je Fall; die Werte ± sind Standardfehler. Der Spieler ist eine KI, die ihren Platz sehr gut wählt.

**Zweite Messung:** Die erste lief am 24.12.2026 auf main `72ba595f`, vor Balancing 5, der Umfahrt am Marktbrunnen und der Türvorsorge; alle Häuser standen an denselben Stellen mit denselben Wegen, auch die Tabelle „als Letztem“ kommt genau gleich heraus. Vermögen damals auf Schwer: Rivalen in Köln +22 % (drei) und +14 % (sieben), in der Probestadt +9 und +5 %, auf der Greybox −2 %, im Mittel +9 %, Spieler im Mittel −5 %; auf Normal für beide 0 %. 21 der 24 Werte (20 einzelne, 4 Mittel) liegen im 95-%-Bereich der ersten Messung, drei knapp daneben (Spieler in Köln mit drei Rivalen: auf Schwer +1 statt −6 %, auf Normal +5 statt −1 %; Rivalen der Greybox auf Normal +3 statt −1 %). Die Bereiche überlappen sich überall.

## Versehrungen (Datenversion 89, 14.11.2026)

Vier neue erworbene Züge (Entstellt, Einäugig, Lahm, Verkrüppelte Hand; Werte und Anlässe in `docs/bereiche/kern.md`, „Versehrungen“). Sie wirken nur über Talente (höchstens −1 Stern) und Meinung, kommen selten und nur aus Anlässen.

Gemessen auf main 8b57ef72 + diesen Branch (fcd76d02) gegen main 8b57ef72, `messen bericht 20 20` (900 Partien je Lauf, 4 Kerne, nice 19). Reinvermögen nach 20 Jahren, ein Betrieb, KI-geführt:

| Beruf | main | mit Versehrungen | Abstand |
|---|---|---|---|
| Schmied | 40.674 | 40.614 | −0,1 % |
| Tischler | 35.792 | 36.679 | +2,5 % |
| Steinmetz | 40.358 | 42.462 | +5,2 % |
| Alchimist | 40.673 | 40.746 | +0,2 % |
| Wirt | 40.320 | 39.262 | −2,6 % |
| Prediger | 42.281 | 41.444 | −2,0 % |
| Dieb | 34.412 | 33.707 | −2,0 % |
| Parfumeur | 42.358 | 42.474 | +0,3 % |
| Geldleiher | 41.705 | 42.177 | +1,1 % |
| Gardist | 33.533 | 33.533 | 0,0 % |

Alles im Rauschen (die Streuung je Beruf liegt bei 20 Startwerten im Bereich weniger Prozent; der Gardist rechnet ohne Zufall der Züge). Außerhalb ±15 % gegen das Mittel: main Gardist −16 %, mit Versehrungen Dieb −16 % und Gardist −16 % (der Dieb lag schon knapp darunter). KI ÷ Bezug Median 0,88 → 0,84, bei „Schwer“ 0,91 → 0,91; Einbruch ins Wohnhaus 0,50 → 0,46 im Jahr. Dateien: `docs/messungen/balancing-2026-11-14-versehrt-vorher.json`, `…-nachher.json`.

## Klappbrücke über den Rhein (Datenversion 90, 15.11.2026)

Die Rheinbrücke in Köln öffnet für das Zierschiff von und nach flussauf, jeweils 20 Minuten (`logistik.klappbruecke`). Ein Karren, der die Brücke offen findet, wartet, bis sie zugeht. Gemessen mit `messen klappbruecke 10 3` auf main 56b439f2 + Branch phase5/klappbruecke-kern. Kern und Daten sind gleich wie main bef78a05. Je Lauf 3 Startwerte, 10 Jahre, „Schwer“ mit allen KI-Häusern. Die Prüfkarte ist Köln ohne den Neumarkt, so fahren die Häuser in Deutz über den Rhein.

| Lauf | Querungen | gewartet | Anteil | Wartezeit gesamt | je Wartefall | Fahrten Deutz je Jahr | Reinvermögen Deutz |
|---|---|---|---|---|---|---|---|
| Köln | 0 | 0 | 0 % | 0 min | – | 26,4 | 63.359 |
| Prüfkarte mit Klappbrücke | 1.758 | 71 | 4,0 % | 678 min | 9,5 min | 10,1 | 9.454 |
| Prüfkarte ohne Abschnitt | – | 0 | – | 0 min | – | 10,4 | 9.773 |

In Köln wirkt die Brücke heute nicht, weil kein Karren den Rhein quert. Auf der Prüfkarte wartet jede 25. Querung, im Mittel knapp 10 Minuten. Die Häuser in Deutz fahren dadurch etwa 3 % seltener und haben 3 % weniger Reinvermögen, das liegt im Rauschen von 3 Startwerten. Der große Abstand zwischen Köln und der Prüfkarte kommt von den langen Wegen über die Brücke zum Heumarkt bzw. Alter Markt, nicht von der Klappbrücke. Ohne den Abschnitt zählt die Messung keine Querungen, weil es dann keine Klappbrücke gibt.

## Erntejahr und Härte der Zeit (Datenversion 91, 15.11.2026)

Jede Ernte im Herbstjahr ist gut, gewöhnlich, mager oder eine Missernte und verschiebt bis zur nächsten Ernte die Grundversorgung von Gerste und Roggen (voll) sowie Körnermahlzeit, Dünnbier, Starkbier und Festbier (halb). Preis nach der Formel des Markts (Elastizität 0,5, nur NPC-Angebot): Missernte Gerste +41 %, mager +15 %, gut −11 %. Werte und Stufen in `docs/bereiche/kern.md`, „Erntejahr und Härte der Zeit“.

Gemessen auf main bd678e2a + diesen Branch (caab3362) gegen main bd678e2a, `messen bericht 20 20 --teile=1` (220 Partien je Lauf, 4 Kerne, nice 19), je Lauf `--haerte=mild|ueberliefert|hart`. Reinvermögen nach 20 Jahren, ein Betrieb, KI-geführt (main mit Fehler des Mittels):

| Beruf | main | Milde Jahre | Wie überliefert | Harte Jahre |
|---|---|---|---|---|
| Schmied | 40.579 (±1.121) | 40.568 (−0,0 %) | 40.274 (−0,8 %) | 39.034 (−3,8 %) |
| Tischler | 36.580 (±1.245) | 37.413 (+2,3 %) | 36.224 (−1,0 %) | 35.700 (−2,4 %) |
| Steinmetz | 42.709 (±1.428) | 42.174 (−1,3 %) | 41.900 (−1,9 %) | 42.335 (−0,9 %) |
| Alchimist | 40.563 (±1.249) | 41.664 (+2,7 %) | 41.086 (+1,3 %) | 39.165 (−3,4 %) |
| Wirt | 38.856 (±1.161) | 39.288 (+1,1 %) | 41.025 (+5,6 %) | 41.719 (+7,4 %) |
| Prediger | 42.166 (±1.455) | 42.228 (+0,1 %) | 42.386 (+0,5 %) | 42.810 (+1,5 %) |
| Dieb | 33.913 (±1.013) | 34.350 (+1,3 %) | 34.294 (+1,1 %) | 33.709 (−0,6 %) |
| Parfumeur | 42.378 (±1.492) | 41.480 (−2,1 %) | 41.393 (−2,3 %) | 41.747 (−1,5 %) |
| Geldleiher | 41.920 (±1.199) | 41.378 (−1,3 %) | 40.745 (−2,8 %) | 39.418 (−6,0 %) |
| Gardist | 33.708 (±820) | 33.764 (+0,2 %) | 33.331 (−1,1 %) | 33.219 (−1,5 %) |
| Dieb (wagemutig, nicht im Mittel) | 25.648 (±1.372) | 25.449 (−0,8 %) | 26.120 (+1,8 %) | 24.248 (−5,5 %) |

Milde Jahre: Rauschen (alle Abstände unter zwei Fehlern des Mittels). Wie überliefert: Rauschen bis knapp spürbar, nur der Wirt +5,6 % (er verkauft Körnermahlzeit und Dünnbier, die nach schlechten Ernten teurer sind). Harte Jahre: spürbar, nicht zerstörerisch – Wirt +7,4 %, Geldleiher −6,0 %, Schmied −3,8 %, Alchimist −3,4 %. Außerhalb ±15 % gegen das Mittel: main Dieb −15,3 % und Gardist −15,9 %; mit Ernte nur der Gardist (−16,0 / −16,8 / −16,2 %). Kein Beruf fällt neu aus dem Band. Werte nicht nachgesteuert. Die KI lagert auf die Ansage hin noch nicht gezielt ein (Offen bei spiel-ki). Dateien: `docs/messungen/balancing-2026-11-15-haerte-{main,mild,ueberliefert,hart}.json`.

## Lagen aller Rohstoffquellen (Datenversion 92, 15.11.2026)

Die Erntejahre gelten jetzt für jede Rohstoffquelle (Grube, Holzschlag, Steinbruch, Kräutergarten, Klosterhof, Duftgarten, dazu die Ernte am Bauernhof), mit denselben Stufen, Chancen, Grenzen und derselben Härte. Rohwaren Gewicht 1 (einige Ereignisse 0,5), die drei Waren der ersten Werkstatt 0,25; der eigene Umlandbetrieb halb. Werte und Regeln in `docs/bereiche/kern.md`, „Lagen aller Rohstoffquellen“.

Gemessen auf main 2f848d4a + dieser Branch (58eaf32d), `messen bericht 20 60 --teile=1 --lagen=aus|alle` (660 Partien je Lauf, 4 Kerne, nice 19), Wie überliefert. „aus“ = ohne `ernte` und `lagen`. Reinvermögen nach 20 Jahren, ein Betrieb, KI-geführt:

| Beruf | aus (± Fehler) | alle, `gut` 1,25 | alle, `gut` 1,5 (gewählt) | q10 / q90 aus | q10 / q90 alle |
|---|---|---|---|---|---|
| Schmied | 39.911 (±800) | −3,7 % | −2,4 % | 32.124 / 48.529 | 31.780 / 48.091 |
| Tischler | 36.897 (±773) | −3,8 % | −1,8 % | 29.095 / 43.519 | 26.323 / 44.238 |
| Steinmetz | 42.397 (±846) | −5,6 % | −4,0 % | 32.972 / 50.974 | 32.603 / 48.471 |
| Alchimist | 40.119 (±891) | −1,8 % | −0,8 % | 31.819 / 48.886 | 32.204 / 46.955 |
| Wirt | 38.708 (±807) | −1,4 % | +1,1 % | 30.733 / 47.031 | 31.032 / 47.507 |
| Prediger | 41.432 (±906) | −4,1 % | −2,1 % | 32.929 / 49.347 | 30.698 / 48.916 |
| Dieb | 31.940 (±715) | −2,2 % | −3,7 % | 25.527 / 39.675 | 24.708 / 37.782 |
| Parfumeur | 43.727 (±808) | −6,3 % | −4,7 % | 34.527 / 50.864 | 35.419 / 49.554 |
| Geldleiher | 41.047 (±667) | −0,9 % | −1,6 % | 34.093 / 47.494 | 34.496 / 47.128 |
| Gardist | 32.187 (±485) | −0,1 % | +0,7 % | 27.202 / 37.865 | 28.849 / 36.694 |

Keine Bankrotte. Mit `gut` 1,25 verloren alle Berufe mit Rohwaren (erwartete Menge 0,2 × 1,25 + 0,45 + 0,25 × 0,75 + 0,1 × 0,5 = 0,94, die Rohwaren wurden im Mittel teurer; Abstand 6,2 Punkte). Mit `gut` 1,5 (erwartete Menge 0,99) liegen sieben Berufe innerhalb ±3 %, Parfumeur −4,7, Steinmetz −4,0, Dieb −3,7 %; Abstand 5,8 Punkte (Wirt bis Parfumeur). Ziel (±3 %, höchstens 5 Punkte) knapp verfehlt, die Abweichungen liegen innerhalb von zwei Fehlern der Differenz (etwa ±2,7 %). Die Streuung (q10 bis q90) bleibt fast gleich. Vorlauf mit 20 Startwerten (gleiches Bild, Rauschen ±4 %): `gut` 1,25 Abstand 9,1, `gut` 1,5 Abstand 10,0 – 20 Startwerte reichen für ±3 % nicht. Harte und Milde Jahre mit allen Lagen noch nicht gemessen. Dateien: `docs/messungen/balancing-2026-11-15-lagen-{aus,gut125,alle}.json`. Die Messdateien nennen als `mainCommit` cb9c2018 (origin/main zur Zeit des Laufs); gemessen wurde der Code von 58eaf32d. Danach kamen auf main nur Wasserplan und Wappen der KI-Häuser (#479–#481) dazu, nicht neu gemessen.

## Nur noch Bauzonen, Teil 4: Karten ohne Plätze – Messung vorher/nachher (16.11.2026, Datenversion bleibt 93)

**Was sich geändert hat** (Umsetzung in `docs/bereiche/kern.md`): Die Karten führen keine Werkstatt- und Wohnhausplätze, keine Hofstellen und keine Startplätze mehr; jedes Haus steht auf gelosten Grundstücken in den Bauzonen im Stadtinneren, in die Vorstadt weicht keines mehr aus. Greybox: der Hof vor der Westmauer ist Vorstadt, K4 ist ohne die zwei Zufahrtsgassen größer (Platz für 5 statt 4 Häuser, alle innerhalb der Mauer). Messstadt: Kern und Mauerring aus dem Raster (Platz für 8 Häuser, vorher 0). **Kein Wert in `wirtschaft.json` ist geändert** – gemessen wurde nur.

**Messung:** vorher auf main f0a5942a, nachher auf main f0a5942a + dieser PR (Commit 284ca52c). `messen 30 20 greybox`, `messen 30 20` und `messen bericht 20 20` (vorher 900 Partien, nachher 780 – die Startfairness spielt keine Rotationen mehr; 0 Partien mit Fehler). Dateien: `docs/messungen/balancing-2026-11-16-nur-bauzonen-vorher.json` und `…-nachher.json`.

**Ohne Karte** (`messen 30 20`): Zeichen für Zeichen dieselbe Ausgabe wie vorher (Haus Eisenbart Ø 161.096 Gulden) – ohne Karte gibt es kein Los.

**KI-Vermögen auf der Greybox** (`messen 30 20 greybox`, 30 Jahre, 20 Startwerte; vorher wie nachher gelost):

| | vorher | nachher | |
|---|---|---|---|
| Haus Eisenbart, Vermögen Ø | 177.407 | 214.398 | +21 % |
| Haus Eichwald, Vermögen Ø | 160.015 | 192.462 | +20 % |
| Haus Kieselbach, Vermögen Ø | 191.282 | 208.428 | +9 % |
| Spieler (passiv): Bürger im Schnitt ab Jahr | 9,2 | 7,3 | |
| Stand der KI-Häuser am Ende (60) | Edler 56, Reichsgraf 2, Patrizier 1, Bürger 1 | Edler 58, Patrizier 2 | bankrott 0 / 0 |
| Umsatzsteuer je Jahr | 1.965 | 2.110 | +7 % |
| Steuersatz am Ende | 3 % 18×, 4 % 2× | 3 % 20× | |
| Bauvorhaben / Feste der Stadt je Jahr | 127 / 70 | 234 / 113 | Brunnen 8 → 14, Mauer 4 → 11 |
| KI: Werkstatt neu gebaut / Betrieb gekauft (Summe) | 102 / 132 | 103 / 133 | |

Grund: Vorher konnte ein Los im Hof vor der Westmauer landen (Lage Mauerring, aber außerhalb der Mauer, über 120 Minuten zum Markt); jetzt liegt jedes Los innerhalb der Mauer.

Die Bauvorhaben der Stadt steigen stärker als die Steuer (+84 % bei +7 %), weil sie an einer Schwelle hängen: Ein KI-Haus stimmt einem Bauvorhaben nur zu, wenn die Kasse danach nicht im Minus steht (`KiRivale.Stadtkasse.cs`). Die Kasse ist in beiden Messungen die meiste Zeit im Minus und kommt mit etwas mehr Steuer und Bußen früher heraus (Jahr 25: −2.043 → +1.016, Jahr 30: 3.931 → 5.321); in den Jahren im Plus werden dann mehr Vorhaben beantragt und gebaut (Anträge 22 → 39, gebaut 15 → 30 in 20 Partien). Am Verhalten der Stadt ist nichts geändert.

**Startwege** (Karrenweg der gelosten Startwerkstatt zum Markt, Abschnitt 3 des Berichts, 20 Startwerte; vorher standen die Häuser dort ohne Los auf den festen Plätzen):

| Karte | feste Plätze bis 16.11.2026 | gelost: Mittel (Median; kleinster–größter) | Spieler / KI im Mittel |
|---|---|---|---|
| Greybox | 18–21 m | 65,1 m (77,4; 1,2–111,7) | 67,2 / 64,3 m |
| Probestadt | 30–32 m | 93,4 m (108,2; 8,3–145,1) | 101,9 / 89,2 m |
| Köln (Kartenprüfung, nicht im Bericht) | 21,1 m, der Spieler 23,6 m | nicht gemessen | – |

Die Lage wirkt stark. Die Häuser nach dem Startweg in Drittel geteilt, Reinvermögen nach 20 Jahren gegen das Mittel desselben Hauses:

| Karte | kurz | mittel | lang |
|---|---|---|---|
| Greybox | 25,1 m: +28,0 % | 72,3 m: −4,6 % | 96,4 m: −22,4 % |
| Probestadt | 46,0 m: +31,3 % | 104,9 m: −4,3 % | 129,5 m: −27,0 % |

(Mit festen Plätzen und Rotation der Wohnhäuser waren es vorher 0 % – das Wohnhaus wirkt im Kern nicht, die Werkstätten standen gleich weit.) Der Spieler mit einem Betrieb, auf den festen Plätzen gegen gelost: Greybox 37.562 → 26.552 Gulden (−29 %), Bürger Ø Jahr 7,7 → 9,5; Probestadt 37.003 → 21.470 (−42 %), Bürger Ø Jahr 7,6 → 11,1. Die KI-Häuser dort im Mittel 81.527 → 61.209 (Greybox) und 72.792 → 58.784 (Probestadt).

**Wirtschaft** (`messen bericht 20 20`, Greybox, gelost vorher wie nachher – Abschnitte 1, 2 und 5):

| | vorher | nachher |
|---|---|---|
| Berufe, Vermögenszuwachs nach 20 Jahren: kleinster – größter | Gardist 21.595 – Geldleiher 41.206 | Gardist 20.637 – Geldleiher 38.691 |
| Schmied / Tischler / Steinmetz | 24.780 / 25.205 / 28.792 | 22.552 / 24.723 / 26.858 |
| Alchimist / Wirt / Prediger | 26.750 / 22.209 / 28.563 | 23.682 / 22.139 / 31.136 |
| Dieb / Parfumeur | 29.590 / 26.994 | 29.381 / 26.377 |
| außerhalb ±15 % um das Mittel | Wirt −19,4, Gardist −21,7, Geldleiher +49,5 % | Schmied −15,3, Wirt −16,8, Gardist −22,5, Prediger +17,0, Geldleiher +45,4 % |
| KI-Stärke: Bezug / KI-Häuser Ø (Verhältnis Median) | 66.660 / 50.552 (0,72) | 60.165 / 60.766 (0,91) |
| KI-Stärke „Schwer“ | 62.527 / 64.131 (0,96) | 65.027 / 71.307 (1,11) |
| davongezogen / abgeschlagen (von 60) | 4 / 20 | 7 / 11 |

**Häuserzahl (Messstadt, Abschnitt 4):** Vorher standen die Häuser auf festen Plätzen an der Hauptstraße (10 m neben der Straßenmitte), jetzt gelost in den neuen Zonen im Stadtinneren; mehr als acht Häuser lost das Spiel nicht, deshalb 7 statt 8 KI-Häuser. Die Reihen sind nur in der Richtung vergleichbar.

| KI-Häuser | vorher: Vermögen je Haus / Preisindex | nachher |
|---|---|---|
| 1 | 47.897 / 0,893 | 26.181 / 0,937 |
| 3 | 59.240 / 0,936 | 45.308 / 0,950 |
| 5 | 59.783 / 0,961 | 49.529 / 0,966 |
| 8 bzw. 7 | 63.252 / 1,008 (8 Häuser) | 51.730 / 0,992 (7 Häuser) |

**Befunde (nichts nachgesteuert):** (1) Das Los streut die Startwege weit – ein Haus nahe am Markt ist nach 20 Jahren um ein gutes Viertel reicher, eines am Ende der Ringgasse um ein gutes Fünftel ärmer als sein eigenes Mittel. Das gilt auch für den Spieler ohne Platzwahl (Messungen, Tests); im Spiel wählt er selbst. (2) Gegen die festen Plätze von früher verdient ein Haus mit einem Betrieb gelost deutlich weniger (−29 bis −42 %), weil die kuratierten Plätze 20–30 m vom Markt lagen und die Zonen im Schnitt 65–93 m. (3) Auf der Greybox sind die KI-Häuser gegen den Stand von main stärker (+9 bis +21 % nach 30 Jahren), weil kein Los mehr vor der Mauer landet. Ob die Fahrzeit der Handkarren, die Lage der Zonen oder das Los (z. B. näher am Markt) nachgestellt werden soll, ist eine Entscheidung des Nutzers – offen in `docs/bereiche/kern.md`.

## Strenger Winter nach der Härte der Zeit (Datenversion 94, 17.11.2026)

Wie oft ein Winter streng ist und wie stark die Winternachfrage dann wächst, hängt seit Datenversion 94 an der „Härte der Zeit“ (Nutzer 17.11.2026): Milde Jahre 15 % und Zuschlag 0,25, Wie überliefert 20 % und 0,5, Harte Jahre 30 % und 0,75. Vorher galten auf jeder Stufe 30 % und 0,5; **die Standardstufe „Wie überliefert“ hat damit ein Drittel weniger strenge Winter** (20 statt 30 %). Brennholz im strengen Winter: +50 / +60 / +70 % Nachfrage statt +40 %. Entscheidungen in `docs/bereiche/kern.md`, „Strenger Winter nach der Härte der Zeit“.

Gemessen auf main 51ddb625 (vorher) und main 51ddb625 + dieser PR (Commit 31a2a34e), `messen bericht 20 20 --teile=1` (220 Partien je Lauf, 4 Kerne, nice 19), je Lauf `--haerte=mild|ueberliefert|hart`. Erst nach der Messung wurde main 6a4d7912 (#506, Hausfarben) eingemergt; damit ist nicht neu gemessen. Reinvermögen nach 20 Jahren, ein Betrieb, KI-geführt (main mit Fehler des Mittels):

| Beruf | Milde Jahre: main | mit PR | Wie überliefert: main | mit PR | Harte Jahre: main | mit PR |
|---|---|---|---|---|---|---|
| Schmied | 27.055 (±2.294) | 26.377 (−2,5 %) | 26.552 (±2.018) | 26.287 (−1,0 %) | 25.595 (±2.234) | 25.168 (−1,7 %) |
| Tischler | 28.172 (±1.713) | 28.053 (−0,4 %) | 28.723 (±1.954) | 28.442 (−1,0 %) | 28.264 (±1.727) | 28.412 (+0,5 %) |
| Steinmetz | 31.015 (±1.898) | 30.863 (−0,5 %) | 30.858 (±2.141) | 30.944 (+0,3 %) | 30.880 (±2.312) | 30.632 (−0,8 %) |
| Alchimist | 29.548 (±1.900) | 29.906 (+1,2 %) | 27.682 (±1.727) | 27.582 (−0,4 %) | 26.906 (±1.923) | 26.915 (+0,0 %) |
| Wirt | 27.094 (±1.784) | 26.603 (−1,8 %) | 26.139 (±1.997) | 25.923 (−0,8 %) | 26.064 (±1.951) | 26.077 (+0,0 %) |
| Prediger | 31.453 (±2.136) | 30.872 (−1,8 %) | 35.136 (±2.111) | 35.144 (+0,0 %) | 31.708 (±2.296) | 32.319 (+1,9 %) |
| Dieb | 34.543 (±1.601) | 35.090 (+1,6 %) | 33.381 (±1.403) | 33.409 (+0,1 %) | 34.617 (±1.331) | 34.482 (−0,4 %) |
| Parfumeur | 31.457 (±2.593) | 31.798 (+1,1 %) | 30.377 (±2.175) | 30.405 (+0,1 %) | 28.392 (±2.613) | 29.265 (+3,1 %) |
| Geldleiher | 42.964 (±1.050) | 43.445 (+1,1 %) | 42.691 (±925) | 42.699 (+0,0 %) | 43.298 (±1.099) | 42.300 (−2,3 %) |
| Gardist | 25.183 (±536) | 25.154 (−0,1 %) | 24.637 (±694) | 24.703 (+0,3 %) | 24.374 (±805) | 24.761 (+1,6 %) |
| Dieb (wagemutig, nicht im Mittel) | 23.114 (±1.700) | 23.067 (−0,2 %) | 22.158 (±1.723) | 22.442 (+1,3 %) | 21.565 (±1.494) | 21.547 (−0,1 %) |

Alle Abstände liegen unter zwei Fehlern des Mittels, also im Rauschen: Wie überliefert −1,0 bis +0,3 %, Milde Jahre −2,5 bis +1,6 %, Harte Jahre −2,3 bis +3,1 %. Das passt zur Größe der Änderung: Nur jedes vierte Jahr ist Winter, und nur die Winter mit Kälte zwischen den alten und neuen Schwellen wechseln (Wie überliefert 10 % der Winter, Milde Jahre 15 %); bei Harten Jahren ändert sich nur der Zuschlag. Außerhalb ±15 % gegen das Mittel der zehn Berufe liegen vorher wie nachher Geldleiher (+39 bis +44 %) und Gardist (−18 bis −20 %). Vier Berufe wechseln knapp an der Schwelle die Seite, jeweils um weniger als zwei Prozentpunkte: Wie überliefert Wirt −14,6 → −15,2 % und Prediger +14,8 → +15,0 %; Harte Jahre Schmied −14,7 → −16,2 % und Dieb +15,4 → +14,8 %. Werte nicht nachgesteuert. Kein Lauf mit Fehlerpartien. Dateien: `docs/messungen/balancing-2026-11-17-winter-{main,branch}-{mild,ueberliefert,hart}.json`.

## Zufallsgegner: keine festen Häuser mehr – Messung vorher/nachher (17.11.2026, ohne neue Datenversion)

Seit dem 17.11.2026 nennen die Karten keine festen KI-Häuser mehr; jede Partie würfelt ihre Gegner (Name, Wappen, Geschlecht, Volk, Glaube, Beruf). An den Werten ändert sich nichts: Volk, Glaube und Beruf loste die Startaufstellung schon vorher mit derselben Zufallsquelle, und mit N Gegnern kommen dieselben N Umland-Startplätze ins Spiel. Neu gewürfelt sind Name, Wappen und Geschlecht des Oberhaupts – das Geschlecht wirkt über Heirat und Kinder auf den Lauf einer Partie.

**Messung** (`messen bericht 20 10 --karte=koeln --teile=4,5 --parallel=2`, 60 Partien zu 20 Jahren, 10 Startwerte; vorher gemessen auf main 6a4d7912, nachher auf main 6a4d7912 + dieser PR, beides mit Datenversion 93 – vor dem strengen Winter nach der Härte der Zeit, Datenversion 94; Dateien `docs/messungen/balancing-2026-11-17-zufallsgegner-vorher.json` und `…-nachher.json`):

| Größe nach 20 Jahren | vorher | nachher | Unterschied |
|---|---|---|---|
| Messstadt, 1 KI-Haus: Vermögen je Haus | 38.649 | 41.041 | +6,2 % |
| Messstadt, 3 KI-Häuser | 47.573 | 48.331 | +1,6 % |
| Messstadt, 5 KI-Häuser | 53.944 | 55.597 | +3,1 % |
| Messstadt, 7 KI-Häuser | 55.329 | 55.266 | −0,1 % |
| Köln, 7 KI-Häuser „Normal“: KI-Häuser im Mittel (n = 70, Fehler des Mittels ± 4.300) | 64.655 | 64.163 | −0,8 % |
| Köln „Normal“: Bezugsspieler (n = 10, Fehler des Mittels ± 11.000 bis 13.000) | 68.712 | 71.784 | +4,5 % |
| Köln „Normal“: Verhältnis KI ÷ Bezug (Median) | 0,88 | 0,87 | |
| Köln „Normal“: davongezogen (> 2×) / abgeschlagen (< ½) von 70 | 15 / 16 | 15 / 18 | |
| Köln „Schwer“: KI-Häuser im Mittel | 75.177 | 77.776 | +3,5 % |
| Köln „Schwer“: Bezugsspieler | 72.827 | 79.822 | +9,6 % |
| Köln „Schwer“: Verhältnis KI ÷ Bezug (Median) | 1,09 | 1,02 | |
| Bankrott / erloschen | 0 / 0 | 0 / 0 | |

**Befund:** Das Vermögen der KI-Häuser bleibt gleich (Köln −0,8 %, Messstadt −0,1 bis +6,2 %) – alles innerhalb der Streuung von 10 Startwerten. Der Bezugsspieler liegt höher (+4,5 %, auf „Schwer“ +9,6 %), bei einem Fehler des Mittels von über 11.000 Gulden lässt sich das mit 10 Startwerten nicht von Zufall trennen. Nichts nachgesteuert. Wer es genauer wissen will: `messen bericht 20 20` (900 Partien) vorher und nachher.


## Ahtnentum: dritter Glaube der Anderlinge (Datenversion 97, 23.11.2026)

Gemessen auf main 6bc4b696 + dieser PR (vorher: main 6bc4b696). `glaube.voelker` (Elb K 0,35 / E 0,15 / Alt 0,25 / Neu 0,25, Zwerg 0,15 / 0,35 / 0,30 / 0,20, Halbling 0,22 / 0,28 / 0,23 / 0,27, Menschen ohne Ahtnentum), `glaube.stadt` aus den Volksanteilen der Bürger (M 5, H 2, Z 2, E 1) hergeleitet: K 0,41 / E 0,34 / Alt 0,13 / Neu 0,12. Drei Ratsherren ahtnisch (Kämmerer altahtnisch, Marktmeister und ein Nachrücker neuahtnisch).

| Messung | vorher | nachher |
|---|---|---|
| `messen 30 20`: Stadtglaube am Ende (20 Partien) | katholisch 14, evangelisch 6 | katholisch 12, neuahtnisch 3, altahtnisch 1, Glaubensfreiheit 4 |
| Anträge Stadtglaube (gestellt/angenommen) | 22/22 | 41/40 |
| Katholiken Ø am Ende | 62 % | 43 % |
| Glaube der drei KI-Häuser am Ende (60) | katholisch 40, evangelisch 20 | katholisch 31, evangelisch 9, neuahtnisch 12, altahtnisch 8 |
| Glaubenszins Ø je Jahr (Stadtkasse) | 42 | 39 |
| Vermögen des Spielers Ø (30 J.) | 161.106 | 158.669 |
| `messen bericht 20 10 --teile=1`: Prediger (ein Betrieb, 20 J.) | 29.801 (+10,6 %) | 29.185 (+5,6 %) |

Ergebnis: Die Gemeinden ohne eigene Kirche (heute meist die Ahtnen) geben in fremden Kirchen nur die halbe Spende; der Prediger verliert dadurch etwa 2 % Vermögen (im Rauschen von 10 Startwerten) und bleibt über dem Mittel. Ein Stadtglaube geht seltener durch, der Rat ist jetzt gemischter (in 4 von 20 Partien bleibt Glaubensfreiheit), ahtnische Stadtglauben kommen vor (4 von 20). Die übrigen Berufe bewegen sich im Rauschen (statische Rechnung unverändert).

## Karren verweilen am Markt (Datenversion 98, 23.11.2026)

Ein automatisch fahrender Karren (heute alle; später KI-Häuser und der Entwicklerhaken „Karren fahren automatisch“) bleibt nach Verkauf und Einkauf `logistik.verweilenMinuten` = 20 Minuten am Markt bzw. Hafen stehen, erst dann fährt er zurück (Nutzer 23.11.2026: die Zeit steht für das Ab- und Aufladen, das der Spieler beim Selbstfahren selbst macht). Jede Rundfahrt wird 20 Minuten länger; im Umland kann der Rückweg dadurch hinter den Torschluss fallen.

**Messung:** vorher auf main 0e6e6e25, nachher auf main 0e6e6e25 + dieser Branch (`phase5/karren-selbst`, Paket V). `messen 30 20`, `messen 30 20 greybox` und `messen bericht 20 20` (je 780 Partien, 0 mit Fehler). Dateien `docs/messungen/balancing-2026-11-23-verweilen-vorher.json` und `…-nachher.json`.

| Größe | vorher | nachher | Unterschied |
|---|---|---|---|
| `messen 30 20`: Spieler (passiv), Vermögen Ø | 158.669 | 152.879 | −3,6 % |
| `messen 30 20`: KI-Häuser (40), Vermögen Ø | 154.817 | 143.456 | −7,3 % |
| `messen 30 20 greybox`: Spieler (passiv), Vermögen Ø | 216.394 | 195.019 | −9,9 % |
| `messen 30 20 greybox`: Eichwald und Kieselbach (9 Fälle), Vermögen Ø | 192.340 | 175.208 | −8,9 % |
| `messen 30 20 greybox`: Umsatzsteuer je Jahr | 2.168 | 2.088 | −3,7 % |
| Bericht: Berufe simuliert, Mittel des Vermögenszuwachses (ein Betrieb, 20 J.) | 26.256 | 24.402 | −7,1 % |
| Bericht: Spieler mit einem Betrieb, Greybox / Probestadt | 28.146 / 21.403 | 24.854 / 20.578 | −11,7 % / −3,9 % |
| Bericht: Messstadt, Vermögen je KI-Haus mit 1 / 3 / 7 Häusern | 29.584 / 45.264 / 50.425 | 26.007 / 41.603 / 48.128 | −12 % / −8 % / −5 % |
| Bericht: KI-Stärke Greybox, Bezug / KI-Häuser (Median KI ÷ Bezug) | 63.889 / 62.823 (0,95) | 60.747 / 57.023 (0,96) | −4,9 % / −9,2 % |
| Bericht: „Schwer“, Bezug / KI-Häuser (Median) | 63.204 / 70.674 (1,07) | 56.556 / 67.425 (1,19) | −10,5 % / −4,6 % |
| Bericht: Karren der KI verkauft in Not / nach einem Jahr ohne Fahrt | 9 / 193 | 29 / 229 | |
| Bericht: Berufe außerhalb ±15 % (simuliert) | Tischler −15, Geldleiher +48, Gardist −21 | Wirt −15, Dieb +19, Geldleiher +59 | |
| Minengewinn ohne Karte (Test, 3 Bergleute / 3 Orks) | 996 / 1.365 | 924 / 1.293 | −7 % / −5 % |

**Befund:** Längere Rundfahrten bringen weniger Ware zum Markt; das Vermögen sinkt überall um etwa 4 bis 12 %, am stärksten bei langen Umlandwegen und bei Häusern mit einem Karren. Das Verhältnis KI ÷ Bezug bleibt in der Greybox gleich (0,95 → 0,96); auf „Schwer“ verliert der Bezugsspieler mehr als die KI (1,07 → 1,19). Die KI verkauft öfter Karren in Not (9 → 29 in 780 Partien). Ihre Eichung (Durchfluss beim Karrenkauf und `FahrminutenJeKarrenUndJahr` beim Pachten rechnen noch ohne Verweilen) zieht Paket V-KI nach. Nichts an anderen Werten nachgesteuert.

**Nachgezogen (Paket V-KI):** Karrenkauf der KI (`Werkstattwesen.Durchfluss`) und Schätzung beim Pachten (`KiRivale.UmlandSchaetzen`) rechnen die Rundfahrt mit dem Verweilen; `FahrminutenJeKarrenUndJahr` bleibt 600 (Eichung in `docs/bereiche/spiel-ki.md`). Gemessen auf main 0e6e6e25 + Branch (Paket V und V-KI), gegen Paket V: `messen 30 20` Zeichen für Zeichen gleich; Greybox Spieler 195.019 → 195.696, Eichwald und Kieselbach 175.208 → 174.674; Bericht: KI-Stärke Greybox Median 0,96 → 0,96, „Schwer“ 1,19 → 1,22, Berufe-Mittel 24.402 → 24.271, Karren der KI in Not verkauft 29 → 27, nach einem Jahr ohne Fahrt 229 → 236. Die Notverkäufe bleiben also etwa dreimal so häufig wie vor dem Verweilen (9) – nicht nachgesteuert, bis über das Vermögen (−4 bis −12 %) entschieden ist. Datei `docs/messungen/balancing-2026-11-23-verweilen-ki.json`.

## Karrenarten ohne Ochsen (Datenversion 99, 23.11.2026)

Nutzer 23.11.2026: Den Ochsenkarren gibt es nicht mehr. Der **Pferdekarren** (ein Pferd) übernimmt seine Werte (2 × 20 Stück, 400 Gulden, Tempo 0,8 m/s), der bisherige Pferdekarren (zwei Pferde) heißt **Großer Pferdekarren** (3 × 25, 900, 1,3 – unverändert). Startkarren von Mine und allen Umlandbetrieben und die Kaufregel der KI ohne Fahrzeit nach Weglänge: Pferdekarren. Keine Zahl ändert sich (die Tempi stiegen erst mit Datenversion 117 um ein Zehntel); ältere Messungen in diesem Dokument nennen die alten Namen (Ochsenkarren = heute Pferdekarren, Pferdekarren = heute Großer Pferdekarren).

Gemessen auf main 0e6e6e25 + dieser PR (vorher: main 0e6e6e25 mit dem Stand des Branches `phase5/zugpferd`). `messen karren --jahre=10` (Greybox und Köln, „Schwer“, alle KI-Häuser: Fahrzeiten je Art, je Jahr und Betrieb Karren, Fahrten, Stillstand, Umsatz, Gewinn) und `messen 20 10`: Nach dem Gleichsetzen der Namen sind beide Ausgaben Zeile für Zeile gleich (bis auf die Datenversion in der Kopfzeile). Auch die KI kauft und tauscht dieselben Karren: Die Reihenfolge der Arten (ordinal nach Namen) ändert sich zwar, sie entscheidet aber nur bei gleichem Wert und gleichen Kosten, und das kommt bei verschiedenen Preisen nicht vor.

**Zusammengeführt mit „Karren selbst fahren“ (#559, Datenversion 98 mit dem Verweilen am Markt):** Die Umbenennung ist jetzt Datenversion 99, Spielstand-Format 4 (main schrieb weiter Format 3; dessen Spielstände mit Selbstfahr- und Verweilfeldern werden beim Laden ebenso umbenannt). Gemessen auf main 95a145a7 + dieser Branch gegen main 95a145a7: `messen 30 20` Zeile für Zeile gleich (die Ausgabe nennt keine Karrenart; Spieler Vermögen Ø 152.879 vorher wie nachher).

## Selbstfahrer: Karren selbst gefahren gegen automatisch (Paket M, 24.11.2026)

Gemessen mit `messen selbstfahrer 20 20` (neu, `tests/Reichsgilde.Core.Tests/Selbstfahrermessung.cs`) auf Branch `phase5/karren-selbst` 77eba39d1 + Messcode. Der Branch beruht auf main 0e6e6e25; main stand bei der Messung auf 69b99574e (nicht eingemergt, die Messung braucht nur den Kern). Die Werte in `wirtschaft.json` sind unverändert (Datenversion 98); die Varianten ändern nur für die Messung den Text der Daten. Datei `docs/messungen/balancing-2026-11-24-selbstfahrer.json` (440 Partien, 0 Fehler).

**Aufbau:** Je Karte und Startwert dieselbe Partie: alle KI-Häuser der Karte, der Spieler als Schmied mit seiner Gießerei, passiv (kein Personal, kein Ausbau). Gemessen wird sein Reinvermögen nach 20 Jahren. Die KI fährt immer automatisch und verweilt nach dem Abschnitt [Karren verweilen am Markt](#karren-verweilen-am-markt-datenversion-98-23112026).

- **„selbst“:** Ein Messspieler fährt die Karren des Spielers mit den Befehlen des Selbstfahrens (`KarrenBeladen`, `KarrenLosschicken`, `KarrenHandeln`, `KarrenZurueck`, `KarrenAbladen`, Partie-Einstellung `KarrenSelbstFahren`). Er folgt derselben Regel wie der Verwalter: Er fährt los bei genug Ware (Füllgrad oder Lager fast voll), wenn die Zutaten knapp werden oder die Ware 4 Stunden wartet. Am Markt wartet er auf die Marktzeit (8–20 Uhr), verkauft alles und kauft die knappen Zutaten wie der Verwalter, aber zum Handkaufpreis mit Händlerspanne. Dann fährt er zurück und lädt ab. Er verweilt nicht und fährt nur zum Marktplatz, nicht zum Hafen.
- **Grube und Gießerei:** Der Spieler pachtet am Start die erste freie Grube (für die Messung zum Stand Bürger gehoben, mit dem Geld für Pacht und ein Jahr, 3 Altknechte).
  - „selbst direkt“: Die Grube fährt ihr Erz zur eigenen Gießerei, wenn dort eine Zutat unter halbem Lager liegt, lädt ab, was ins Lager passt, und bringt den Rest zum Markt.

**Reinvermögen des Spielers nach 20 Jahren (Mittel; Median; kleinstes–größtes) und KI-Häuser im Mittel:**

| Szenario | Greybox Spieler | Greybox KI | Köln Spieler | Köln KI |
|---|---|---|---|---|
| Werkstatt, automatisch, Verweilen 20 (heute) | 15.037; 15.557; 7.175–17.434 | 56.264 | 15.412; 16.081; 4.440–18.799 | 61.493 |
| Werkstatt, automatisch, Verweilen 10 | 15.061; 15.357; 7.308–17.972 | 57.376 | 15.080; 15.870; 4.371–18.570 | 64.309 |
| Werkstatt, automatisch, Verweilen 0 | 15.215; 15.882; 7.298–18.252 | 61.163 | 14.932; 15.958; 4.531–18.772 | 64.749 |
| Werkstatt, automatisch, Verweilen 0, nur Marktplatz | 15.215 (wie oben, Greybox ohne Hafenweg) | 61.163 | 14.197; 15.893; 4.531–19.140 | 63.734 |
| Werkstatt, selbst | 14.119; 14.445; 6.395–16.751 | 56.289 | 14.061; 14.853; 4.169–17.880 | 62.037 |
| Werkstatt, selbst ohne Händlerspanne | 14.947; 15.347; 6.672–17.861 | 56.431 | 14.676; 15.934; 4.271–19.260 | 61.734 |
| Werkstatt, selbst ohne Spanne, Markt ganztags | 15.150; 15.867; 7.391–17.601 | 56.015 | 14.430; 15.709; 4.550–19.395 | 62.280 |
| Grube + Gießerei, automatisch, Verweilen 20 | 34.187; 34.753; 13.965–40.851 | 53.540 | 23.215; 25.876; 5.090–29.232 | 58.158 |
| Grube + Gießerei, automatisch, Verweilen 0 | 33.305; 34.552; 14.701–39.571 | 56.824 | 24.740; 26.108; 5.179–31.266 | 62.605 |
| Grube + Gießerei, selbst über den Markt | 31.371; 33.482; 12.246–39.025 | 54.714 | 21.901; 23.131; 4.474–29.840 | 59.398 |
| Grube + Gießerei, selbst direkt | 29.713; 31.838; 12.278–36.167 | 51.935 | 18.850; 19.547; 2.584–24.606 | 58.990 |

**Fahrten und Wartezeiten je Jahr (Mittel):**
- Werkstatt automatisch: 2,7–3,0 Fahrten, 53–56 Minuten verweilt (Verweilen 20), Stillstand 1–2 %.
- Werkstatt selbst: gleich viele Fahrten, 175–200 Minuten Warten am Markt auf die Marktzeit, Stillstand 2–6 %.
- Grube + Gießerei selbst: 230–410 Minuten am Markt gewartet; direkt 0,5–0,7 Lieferfahrten zur Gießerei je Jahr.

**Aufteilung (Werkstatt, Mittel des Spielers gegen automatisch mit Verweilen 20):**

| Schritt | Greybox | Köln |
|---|---|---|
| Verweilen 20 → 0 (automatisch) | +1,2 % | −3,1 % (Rauschen; Median −0,8 %) |
| automatisch 0 → nur Marktplatz (der Messspieler fährt nicht zum Hafen) | 0 % | −4,9 % |
| nur Marktplatz → selbst ohne Spanne, ganztags (Regel, 1 Minute je Handgriff) | −0,4 % | +1,6 % |
| Marktzeit 8–20 Uhr (ganztags → mit Marktzeit, ohne Spanne) | −1,3 % | +1,7 % (Rauschen) |
| Händlerspanne beim Einkauf (ohne → mit) | −5,5 % | −4,2 % |
| **selbst gegen automatisch (heute)** | **−6,1 %** | **−8,8 %** |

**Befund:**
- Für einen Spieler mit einer Werkstatt kostet das Verweilen fast nichts (±2 %, im Rauschen). Sein Karren ist nicht ausgelastet: 3 Fahrten im Jahr, Stillstand 1–2 %.
- Das Verweilen trifft vor allem die KI-Häuser mit mehreren Betrieben und weiten Wegen: −8 % (Greybox 61.163 → 56.264) bzw. −5 % (Köln 64.749 → 61.493). Mit 10 Minuten ist es etwa die Hälfte. Die −4 bis −12 % aus Paket V betreffen also vor allem die KI und den Bezugsspieler mit der Strategie der KI.
- Der Selbstfahrer ist heute schlechter als der Verwalter: −6 % in der Greybox, −9 % in Köln. Gründe:
  - Er kauft Zutaten mit Händlerspanne (der Verwalter ohne): etwa −4 bis −6 %.
  - Er fährt nie zum näheren Hafen (Köln): etwa −5 %.
  - Er wartet auf die Marktzeit: −1 bis −2 %.
  - Das gesparte Verweilen bringt ihm kaum etwas.
- Grube und Gießerei: Selbst über den Markt verliert der Spieler 6–8 %. Die Lieferung direkt zur Gießerei ist mit dieser einfachen Regel noch schlechter (−13 % bzw. −19 %): Das Erz bringt am Markt mehr, als die Gießerei beim Einkauf spart, und der Karren der Grube fährt seltener zum Markt.
- Nichts nachgesteuert; die Entscheidung trifft der Nutzer (F3).

### Nach K4: Hafen als Ziel und Einkauf ohne Händlerspanne (24.11.2026)

Gemessen mit `messen selbstfahrer 20 20` auf main 84d6b1ab8 + Branch `phase5/karren-k4` (Datenversion 99; Paket M eingespielt, Hafen als Ziel, `KarrenHandeln` kauft zum Marktpreis ohne Spanne wie der Verwalter). Datei `docs/messungen/balancing-2026-11-24-selbstfahrer-hafen.json` (440 Partien, 0 Fehler). Die automatischen Szenarien sind Zahl für Zahl gleich wie in Paket M. Der Messspieler fährt jetzt wie der Verwalter zum näheren Handelsort (`FaehrtZumHafen`) und kauft zu `KarrenKaufpreis`.

**Spieler mit einer Werkstatt, Reinvermögen nach 20 Jahren (Mittel; Median):**

| Szenario | Greybox | Köln |
|---|---|---|
| automatisch, Verweilen 20 (heute) | 15.037; 15.557 | 15.412; 16.081 |
| selbst in Paket M (Spanne, nur Marktplatz) | 14.119; 14.445 | 14.061; 14.853 |
| selbst ohne Spanne, nur Marktplatz | 14.840; 15.451 | 14.644; 15.413 |
| selbst ohne Spanne, mit Hafen (heute) | 14.840; 15.451 | 15.031; 15.706 |
| selbst ohne Spanne, mit Hafen, Markt ganztags | 15.007; 15.554 | 15.127; 16.166 |

**Grube + Gießerei:**

| Szenario | Greybox | Köln |
|---|---|---|
| selbst über den Markt mit Hafen (Paket M ohne Hafen, mit Spanne) | 31.513 (31.371) | 22.789 (21.901) |
| selbst direkt mit Hafen | 29.689 (29.713) | 18.655 (18.850) |
| automatisch, Verweilen 20 | 34.187 | 23.215 |

**Zerlegung gegen Paket M (Werkstatt, Mittel):**

| Wirkung | Greybox | Köln |
|---|---|---|
| ohne Händlerspanne | +5,1 % | +4,1 % |
| Hafen als Ziel | 0 % (kein kürzerer Hafenweg) | +2,6 % |
| selbst gegen automatisch: Paket M | −6,1 % | −8,8 % |
| selbst gegen automatisch: heute | −1,3 % | −2,5 % (Median −2,3 %) |

Der Rest von −1 bis −2,5 % ist etwa zur Hälfte die Marktzeit: Mit ganztags offenem Markt sind es −0,2 % bzw. −1,8 %. Die andere Hälfte ist Rauschen bzw. die Regel des Messspielers.

**Befund:** Mit Hafen und Einkauf ohne Spanne fährt der Selbstfahrer etwa so gut wie der Verwalter (−1 bis −2,5 %). Gegen die KI-Häuser steht er besser da als ein Spieler mit Verwalter: Sie verlieren durch das Verweilen 5–8 %, er nichts. Mit Grube und Gießerei bleibt er über den Markt 2–8 % hinter der Automatik; die Direktlieferung bleibt mit der einfachen Regel schlechter (siehe oben).

## Berufe global abgestimmt: Schreiberbedarf und Wirt (Datenversion 105, 03.12.2026)

Nutzer 03.12.2026: Berufe werden global über alle Karten abgestimmt, nie nur für eine; V1 ja, V2 ja.

- **V1, Geldleiher:** Der Bedarf an Schreibern ist `wechsel.bedarfSchreiber` (6) × Einwohnerfaktor (`Bankwesen.BedarfSchreiber`): 5,25 bei drei Häusern, 6 bei vier, 9 bei acht. Vorher war er fest 6, während der Marktumsatz mit der Zahl der Häuser wuchs – der einzelne Schreiber verdiente in Köln ohne Mehrarbeit die Hälfte mehr. Die Gebühr der ganzen Stadt bleibt gleich groß.
- **V2, Wirt:** `gastwirtschaft.aufschlag` 1,25 → **1,3** (Nutzer 03.12.2026). Das ersetzt die Entscheidung vom 30.11.2026 (Datenversion 100): Damals wurde 1,25 gewählt und 1,3 verworfen, weil das Vermögen nach 20 Jahren 16,3 % über dem Mittel lag. Jetzt liegt es mit 1,3 bei −12 % (Köln), +12 % (Greybox) und +3 % (Probestadt).

Gemessen auf main 790a2020 + dieser PR (Commit 70f506f3). „Vorher“: 6554d487 (Datenversion 104, PR #590; 790a2020 ändert daran nur Gesichtsgene). Programmkopie mit dem Aufrufer der Planmessung um das unveränderte `Messpartie.Spielen`: Spieler Mensch, „ausgewogen“, genau ein Betrieb, 20 Jahre, Startwerte 101 bis 3030 (30 je Feld). Jahre bis Bürger (Reinvermögen 10.000) ± Standardfehler; unter 8 / 8–12 / über 12 / nicht erreicht. Abstand = Vermögen nach 20 Jahren gegen das Mittel der zehn Berufe derselben Karte (die übrigen Berufe aus der Planmessung).

| Beruf | Karte | Jahre vorher | Jahre jetzt | Vermögen J20 | Abstand |
|---|---|---|---|---|---|
| Geldleiher | Köln (8 Häuser) | 6,8 ± 0,1; 26/3/0/1 | **9,2 ± 0,1**; 0/29/0/1 | 51.673 → 32.273 | +71 → +14 % |
| Geldleiher | Greybox (4) | 9,4 ± 0,1; 0/30/0/0 | 9,4 ± 0,1; 0/30/0/0 | 30.207 → 30.784 | +11 → +11 % |
| Geldleiher | Probestadt (3) | 10,9 ± 0,1; 0/30/0/0 | **9,2 ± 0,1**; 0/30/0/0 | 23.814 → 29.480 | −1 → +18 % |
| Geldleiher | Köln (4 Häuser) | 9,2 ± 0,1; 0/30/0/0 | 9,2 ± 0,1; 0/30/0/0 | 33.603 → 33.798 | – |
| Wirt | Köln (8) | 11,9 ± 0,6; 2/16/9/3 | 11,8 ± 0,6; 2/20/6/2 | 21.763 → 24.739 | −28 → −12 % |
| Wirt | Greybox (4) | 11,7 ± 0,5; 1/22/7/0 | 10,3 ± 0,3; 4/24/2/0 | 28.153 → 30.992 | +3 → +12 % |
| Wirt | Probestadt (3) | 12,5 ± 0,7; 3/12/14/1 | 11,2 ± 0,6; 5/18/7/0 | 22.037 → 25.644 | −9 → +3 % |
| Alchimist (Nebenwirkung) | Köln (8) | 10,1 ± 0,4; 2/23/4/1 | 10,9 ± 0,5; 1/21/7/1 | 27.740 → 26.565 | −8 → −6 % |

- **Gleich wie im Plan:** Alle 210 Partien (Geldleiher und Wirt auf drei Karten, Alchimist in Köln) stimmen in jeder Spalte mit der Planmessung des Pakets V1 + V2 überein. Die übrigen Berufe wurden darum nicht nachgemessen; es gelten die Zahlen des Plans (V1 + V2, 900 Partien): Kein Beruf liegt sicher außerhalb 8–12 Jahren. Über 12, im Zufallsbereich: Probestadt Tischler 12,7, Prediger 12,2, Alchimist 12,1.
- **Nebenwirkung Geldleiher:** Das Vermögen nach 20 Jahren liegt auf allen drei Karten 11 bis 18 % über dem Mittel, also über dem Band ±10 %.
- **Nebenwirkung Alchimist in Köln:** +0,86 ± 0,29 Jahre (gepaart je Startwert), bleibt im Ziel. Vermutung: Die KI baut andere Betriebe, weil die Wechselstube dort weniger bringt.
- **Wirt Köln:** −0,44 ± 0,38 Jahre, die Wirkung auf die Jahre ist dort nicht sicher. In der Greybox liegt das Vermögen mit +12 % knapp über dem Band.
- Keine Pleite des Spielers, eine der KI (in 240 Partien).
- **Nicht gemessen:** andere Völker und Führungsstile, andere Schwierigkeit und Härte, ein menschlicher Spieler; die Messstadt nur im Plan (V1 allein, Geldleiher 9,7 Jahre).
- **Alte Spielstände:** V1 steht im Code und gilt nach dem Laden auch dort. V2 gilt nur in neuen Partien, denn der Spielstand bringt seine Werte mit.

## Einebnung der Bauplätze – Messung vorher/nachher (24.11.2026, ohne neue Datenversion)

Gemessen auf main 7d3b40e2 + dieser PR (vorher: main 13fcac09; der Kern und `wirtschaft.json` sind dort gleich wie in 7d3b40e2, #565 änderte nur die Darstellung). Die Einebnung ändert nur den Boden, den die Darstellung zeichnet; das Längsprofil der Wege und die Weghöhe der Zubringer (Fahrzeiten der Karren) rechnen ohne sie. `messen 30 20` und `messen 30 20 greybox`: Ausgabe vorher und nachher **Zeile für Zeile gleich** (`diff` ohne Unterschied, 48 bzw. 49 Zeilen).

## Z2 für alle Berufe: Wirt gestärkt (Datenversion 100, 30.11.2026)

Nutzer 30.11.2026: Das Ziel Z2 „Bürger (Reinvermögen 10.000) mit einem Betrieb nach 8–12 Jahren“ gilt für alle Berufe, nicht nur für den Schmied. Gemessen mit `messen bericht 20 30 --teile=1` (20 Jahre, 30 Startwerte, Spieler mit genau einem Betrieb, KI-geführt), auf main 411cdbcf (vorher) bzw. main 411cdbcf + dieser PR.

| Beruf | vorher: Ø Jahre (im Ziel) | Aufschlag 1,3 (Probe) | **Aufschlag 1,25 (gewählt)** | Probe Dieb-Beute 1,0 (mit 1,25) |
|---|---|---|---|---|
| Wirt | 12,8 (12/30), Vermögen J20 −9,1 % | 10,4 (19/30), +16,3 % | **11,5 (15/30), −0,9 %** | 11,7 (15/30), +3,0 % |
| Dieb | 6,7 (4/30), +13,8 % | 6,6 (3/30), +12,4 % | 6,6 (3/30), +13,1 % | 8,7 (19/30), −17,3 % |
| Dieb (wagemutig) | 10,5 (7/30), −23,7 % | 10,6 (8/30), −25,7 % | 10,8 (8/30), −24,5 % | 13,0 (7/30), −47,4 % |
| Geldleiher | 6,4 (2/30), +52,4 % | 6,4 (2/30), +52,0 % | 6,4 (2/30), +55,8 % | 6,5 (2/30), +59,9 % |
| übrige sieben | 9,0–11,3 | 9,0–11,3 | 9,0–11,5 | 8,9–11,3 |

Vermögen J20 = Abstand des Vermögenszuwachses nach 20 Jahren zum Mittel aller zehn Berufe.

- **Wirt:** `gastwirtschaft.aufschlag` 1,2 → 1,25. Der Ausschankpreis (Grundpreis × Aufschlag) gilt nur in Schänken, der Hebel trifft also nur Wirte. 1,3 bringt den Wirt zwar auf 10,4 Jahre, schiebt ihn nach 20 Jahren aber über das Band (+16 %); 1,25 hält ihn im Ziel und im Mittel. Statisch (Startpreise) liegt er in Stufe 1 jetzt im Band (vorher −22 %), in Stufe 2/3 bei −17 / −30 % (vorher −38 / −44 %), simuliert holt er das mit dem Ausbau auf.
- **Dieb (nicht geändert):** Er kommt mit Ø 6,6 Jahren zu früh, 27 von 30 vor dem 8. Jahr. Die Taschendieb-Beute 1,16 → 1,0 je Minute bringt ihn ins Ziel (8,7 Jahre), kostet ihn aber zu viel: −17 % nach 20 Jahren, wagemutig geführt −47 %. Vorschlag: 1,16 → 1,08 (ungemessen), Entscheidung des Nutzers.
- **Geldleiher:** liegt genauso früh (6,4 Jahre) und nach 20 Jahren weit vorn (+52 bis +60 %) – nicht beauftragt, Befund für den Nutzer.
- Das Vermächtnis 0,35 bleibt (Nutzer 30.11.2026).

## Dieb und Geldleiher gebremst, gerecht zu allen Berufen (Datenversion 101, 01.12.2026)

Nutzer 01.12.2026: Dieb und Geldleiher kommen zu früh zum Bürger (Ø 6,5 / 6,4 Jahre); die Bremse soll „gerecht zu den anderen Berufen“ sein. Ziele für alle Berufe: Ø 8–12 Jahre bis Bürger (Reinvermögen 10.000), Vermögen nach 20 Jahren innerhalb ±10 % des Mittels (normal = ausgewogen geführt), kein Beruf mit einem Führungsstil unter −25 %. Gemessen mit `messen bericht 20 30` (alle neun Teile, 1740 Partien, 20 Jahre, 30 Startwerte) auf **main fa9585e9** (vorher) und **main fa9585e9 + dieser PR** (nachher). Abschnitt 1 misst seit diesem PR jeden Beruf auch wagemutig und vorsichtig geführt (nicht im Mittel).

**Änderungen:** Dieb `fangJeStunde` 0,009 → 0,03, `fangJeStufe` [1; 0,8; 0,6] → [1; 0,33; 0,2]. Geldleiher: Kundschaft neu (`start` 0,5, `jeJahr` 0,1), Ausfall 0,2 × 0,1 → 0,3 × 0,2, Wechselgebühr 0,0095 → 0,0082. Nachsteuerung Gardist: Sold 0,9 → 0,92. Probeläufe (nur Abschnitt 1): Gebühr 0,0085 und Sold 0,9 ergaben Geldleiher +14 %, Gardist −15 %.

Mittel des Vermögenszuwachses nach 20 Jahren: vorher 26.549, nachher 24.415 Gulden.

| Beruf | Jahre bis Bürger (im Ziel von 30) | Vermögen J20, normal | wagemutig J20 / Jahre | vorsichtig J20 / Jahre |
|---|---|---|---|---|
| Schmied | 9,3 (23) → 9,4 (22) | −12 → −12 % | −44 → −39 % / 11,4 → 11,2 | −8 → −5 % / 9,8 → 9,7 |
| Tischler | 10,6 (25) → 10,7 (25) | −14 → −6 % | −48 → −38 % / 13,0 → 12,8 | −4 → +1 % / 11,0 → 11,0 |
| Steinmetz | 9,0 (27) → 9,1 (27) | +6 → +11 % | −40 → −35 % / 10,7 → 11,1 | +7 → +14 % / 9,0 → 9,0 |
| Alchimist | 9,8 (26) → 9,6 (26) | −13 → −6 % | −41 → −36 % / 12,0 → 12,5 | −6 → +3 % / 9,9 → 9,9 |
| Wirt | 11,2 (17) → 10,9 (18) | −1 → +5 % | −18 → −15 % / 12,3 → 12,5 | +2 → +10 % / 11,3 → 11,1 |
| Prediger | 9,5 (27) → 9,7 (28) | +7 → +13 % | −35 → −34 % / 11,2 → 10,9 | +5 → +17 % / 9,7 → 9,8 |
| **Dieb** | **6,5 (3) → 8,2 (21)** | **+16 → +2 %** | −19 → −21 % / 8,5 → 11,9 | +20 → +3 % / 6,3 → 8,2 |
| Parfumeur | 8,7 (23) → 8,6 (22) | −11 → −8 % | −42 → −34 % / 10,2 → 10,6 | +0 → +7 % / 9,0 → 8,9 |
| **Geldleiher** | **6,4 (2) → 9,4 (30)** | **+43 → +9 %** | +12 → −14 % / 6,5 → 10,2 | +48 → +14 % / 6,9 → 10,2 |
| **Gardist** | 8,8 (30) → 8,4 (30) | **−20 → −8 %** | −44 → −37 % / 10,1 → 9,5 | −19 → −8 % / 9,0 → 8,6 |

- **Jahre:** alle zehn Berufe jetzt in 8–12 (8,2–10,9).
- **±10 % normal:** vorher sieben Berufe außerhalb, jetzt drei knapp (Schmied −12, Steinmetz +11, Prediger +13). Ihr Vermögen in Gulden ist kaum anders (Prediger 28.334 → 27.609, Steinmetz 28.202 → 27.016, Schmied 23.252 → 21.587), vor allem das Mittel sank (−8 %). Der Fehler des Mittels je Beruf liegt bei ±1.400–1.800 Gulden (≈ ±6 %); der unveränderte Parfumeur lag in zwei Läufen bei −1 und −8 %. Nicht nachgesteuert.
- **Wagemutig:** sieben Berufe lagen schon auf main bei −35 bis −48 % (jetzt −34 bis −39 %): Die wagemutige KI begeht Taten (Gaunerei ≈ −100 statt +30 im Jahr) und verliert vor Gericht (≈ −290 statt −150). Eine Frage der KI (Offen bei spiel-ki). Dieb, Geldleiher und Wirt liegen in allen drei Stilen über −25 %.

**Risiken und Anlauf** (normal geführt, Mittel je Jahr über 20 Jahre; Gewinn in Jahr 5 und 20):

| Beruf | Gericht | Steuer | eigenes Risiko | Gewinn J5 → J20 |
|---|---|---|---|---|
| Schmied | −164 | −274 | – | 1.214 → 3.711 |
| Wirt | −145 | −306 | – | 1.387 → 5.142 |
| Prediger | −111 | −318 | – | 864 → 4.430 |
| Parfumeur | −182 | −338 | – | 1.650 → 4.304 |
| Gardist | −130 | −145 | – | 1.714 → 3.060 |
| Dieb | −541 (vorher −308) | −2 | Fänge 0,8 im Jahr 5, 1,1 im Jahr 20 (vorher 0,4 / 0,5) | 2.211 → 4.336 (vorher 2.286 → 4.261) |
| Geldleiher | −155 (vorher −183) | −154 | Ausfall 87 im Jahr 5, 266 im Jahr 20 (vorher 59 / 105); Wechsel J5 2.110 statt 2.750 | 1.601 → 3.931 (vorher 2.390 → 4.672) |

Gericht und Steuer zusammen: Dieb ≈ 543 (steuerfrei, dafür das Gericht), Parfumeur 520, Wirt 451, Schmied 438; Geldleiher mit Ausfall ≈ 400 (früh) bis 575 (spät). Beide sind damit nicht stärker belastet als die Handwerker; ihr Gewinn in Jahr 5 liegt weiter über Schmied und Wirt.

**Andere Teile:** KI-Stärke (KI ÷ Bezug, Median) 0,95 → 0,85, auf „Schwer“ 1,05 → 1,04 (KI-Häuser mit Dieb oder Geldleiher verdienen weniger); 7 Häuser in der Messstadt +42 → +29 % gegen allein; der Dieb verdient mit einem Wachhaus in der Stadt nicht mehr mehr (+3 → 0 %); statisch (Startpreise) sind Geldleiher und Gardist in Stufe 3 im Band, der Dieb bleibt +24 / +35 / +40 % (die Rechnung kennt Fang und Gericht nicht).

## Häuserzeilen: Abriss-Geld nach Lage (Datenversion 102, 22.11.2026, ohne Messung)

Neuer Abschnitt `zeilen` (Häuserzeilen PR 2, Nutzer 21.11.2026): Wer über Kulissen oder Einwohnerhäuser einer Zeile baut, zahlt je angefangene 4 m überdeckter Breite 100 Gulden (Kulisse) bzw. 200 (Einwohnerhaus), mal Lagefaktor Kern 2,0, Mauerring 1,5, Vorstadt 1,0; der Abriss verlängert die Bauzeit um 240 Minuten. Beispiele gegen das Startvermögen 4.000: Wohnhaus 8 m über Kulissen in der Vorstadt 200 (5 %), im Mauerring 300 (7,5 %), im Kern 400 (10 %); über ein Einwohnerhaus im Kern 800 (20 %); Werkstatt 16 m über Kulissen im Kern 800 (23 % der Werkstatt zu 3.500), über Einwohnerhäuser 1.600. Freies Bauland (30 % der Front) und der Platz am Partiebeginn kosten nichts. Lücken nach einem Abriss werden nach 1 bis 2 Spieljahren wieder Kulisse (bis Datenversion 118: 2 bis 4). Die Wirtschaftsmessung dazu (Anteil am Startvermögen, wie oft Spieler und KI überbauen, Startfairness, Einwohner aus der Frontlänge) folgt mit Häuserzeilen PR 7; bis die KI an der Front baut (PR 3) und die Karten umgebaut sind (PR 4), wirkt das Abriss-Geld nur, wo ein Neubau auf dem freien Raster Kulissen der heutigen Fronten überdeckt.


## Häuserzeilen: drei Personen je Hausplatz (Datenversion 103, 22.11.2026)

`buerger.jeHausplatz` von 6 auf 3 (Nutzer 22.11.2026, Häuserzeilen PR 7): Seit die Hausplätze aus der Frontlänge kommen (Köln rund 210 statt 84), hatte Köln rund 1.200 Einwohner. Jetzt ist jeder Hausplatz ein Haushalt zu 2–4 Personen. Gezählt nach dem ersten Takt einer Partie mit allen KI-Häusern der Karte (Zeilen-Branch 26b7abdcd + diese Änderung, Startwerte 1400, 7, 99):

| Karte | Hausplätze | Einwohner jeHausplatz 6 | Einwohner jeHausplatz 3 | davon für die Wirtschaft |
|---|---|---|---|---|
| Köln | 206–215 | 1.153–1.215 | 583–621 | 223 (unverändert) |
| Greybox | 48–49 | 216–229 | 123–133 | 123 (unverändert) |

In der Greybox reicht der Haushaltsplan mit 2–4 Personen bei einem von drei Startwerten nicht an `jeHaus` × Häuser heran; dann gilt die alte Regel (25 je Haus, 123 Einwohner). Für Markt, Warenkorb, Schänke, Messe und Taschendiebe zählen wie bisher nur `jeHaus` × Häuser, die Wirtschaft rechnet also bitgleich (Test `BuergerDichteTests`); darum keine Wirtschaftsmessung.

## Häuserzeilen: Fußverkehr je Haus (Datenversion 104, 03.12.2026, ohne Wirtschaftsmessung)

Neue Schlüssel `zeilenhaus` 0,25 und `zeilenhaus:greybox` 0,5 in `wegebau.verkehr.fussGewicht`. Seit Datenversion 102 zählte jede bebaute Parzelle wie ein früherer Einwohnerplatz (1), dadurch war der Fußverkehr der Häuser in Köln rund 3,5-mal so hoch. Das Gewicht hält die Summe je Karte etwa auf dem alten Stand: Köln 245 × 0,25 = 61 (früher 69), Greybox 67 × 0,5 = 34 (36), Probestadt 117 × 0,25 = 29 (30), Messstadt 147 × 0,25 = 37 (42). Beides sind Zweierbrüche, die Summen bleiben also exakt. Verkehr je Wegstück: `docs/bereiche/kern.md`, „Häuserzeilen: Folgepunkte der zweiten Prüfung“.

## Häuserzeilen: Startorte an den Fronten (08.12.2026, kein Wert geändert)

Das Startlos stellt Wohnhaus und Werkstatt jedes Hauses seit dem 08.12.2026 an die Häuserzeilen im Stadtinneren (Frontstellen wie ein Neubau der KI, die Werkstatt an einer Karrenstraße) statt auf das freie 2-m-Raster. Die Greybox fasst damit 4 statt 5 Häuser. Der Einwohnerfaktor bleibt (er hängt an der Zahl der wirtschaftenden Häuser, nicht an den Hausplätzen).

Gemessen auf main 07372497 gegen main 07372497 + `phase5/haeuserzeilen-fertig`, `messen bericht 20 30 --teile=3 --fairness=greybox,probestadt,koeln` und `messen bericht 20 30 --teile=5 --karte=koeln` (Jahr 20):

| Karte | Startweg Ø (m) | Spieler, ein Betrieb | KI-Häuser (Start wie der Spieler) | Streuung durch den Startweg (Drittel gegen das Mittel) |
|---|---|---|---|---|
| Greybox | 65,1 → 57,4 | 24.399 → 27.529 | 56.648 → 59.058 | −18…+22 % → −17…+22 % |
| Probestadt | 90,4 → 68,6 | 22.488 → 26.832 | 51.936 → 57.177 | −14…+21 % → −30…+29 % |
| Köln | 113,6 → 105,3 | 24.972 → 27.807 | 51.652 → 51.784 | −23…+21 % → −18…+19 % |

KI-Stärke Köln (KI ÷ Bezugsspieler, Median): 0,97 → 0,92; „Schwer“ 1,31 → 1,31; kein Bankrott in 210 Partien. Der Spieler mit einem Betrieb gewinnt 11 bis 19 %, weil der Startweg kürzer wird und die Werkstatt immer an einer Karrenstraße steht. Die Probestadt streut mit dem Startweg stärker als vorher. Nachgemessen mit einer eigenen Probe, die die Partien der Startfairness Haus für Haus nachrechnet (Spieler Ø 22.488 bzw. 26.832 Gulden wie im Bericht): In der Probestadt liegt jede Startwerkstatt im Kern entweder an der **Hauptstraße** (Weg 5–44 m) oder an der **Ringstraße** (65–142 m), dazwischen gibt es nichts. Nach 20 Jahren haben die Häuser an der Hauptstraße im Mittel 58.105 → 60.514 Gulden, an der Ringstraße 34.207 → 35.729. An den Fronten landen mehr Werkstätten an der Hauptstraße (27 → 40 von 90 Häusern, beim Spieler 7 → 14 von 30). Darum fällt das kurze Drittel jetzt ganz auf die Hauptstraße und das lange ganz auf die Ringstraße, vorher waren die Drittel gemischt. Die Lage selbst wirkt kaum stärker als vorher (Spieler: Streuung 8.110 → 8.941 Gulden, Korrelation Weg und Vermögen −0,84 → −0,78). Dazu kommt eine Schwäche des Maßes: Die KI-Häuser heißen in jeder Partie anders, und ein Name, der nur einmal vorkommt, liegt immer genau auf „seinem Mittel“ (13 von 31 Namen, 3 bis 7 Häuser je Drittel).

## H12: Bauen nur an den Fronten (09.12.2026, kein Wert geändert)

Gemessen auf main 07372497 + Zweig phase5/haeuserzeilen-fertig, jeweils `messen bericht 20 30 --teile=5 --karte=koeln` bzw. `--karte=greybox` (30 Startwerte, 20 Jahre). „Vorher“ ist der Zweig vor H12 (f8ac0d6b), Schritt 1 nimmt der KI den Rückfall auf das freie Raster, Schritt 3 sperrt die freie Form im Kern ganz.

| Karte | KI ÷ Bezug (Median) vorher → Schritt 1 → Schritt 3 | „Schwer“ | Bezug / KI Ø (Gulden) vorher → nachher | bankrott |
|---|---|---|---|---|
| Köln | 0,92 → 0,92 → 0,92 | 1,31 → 1,31 → 1,31 | 56.813 / 53.114 unverändert | 0 |
| Greybox | 0,81 → 0,86 → 0,86 | 0,91 → 0,93 → 0,93 | 65.925 / 56.482 → 66.596 / 58.604 | 0 |

In Köln griff der Rückfall nie (81 Frontstellen für eine Werkstatt). In der Greybox (9 Frontstellen, 5 ohne Abriss-Geld) baute die KI vorher gelegentlich auf dem Raster abseits der Straßen; ohne das wartet sie auf eine Stelle an der Front und steht nach 20 Jahren etwas besser da. Schritt 2 (Oberfläche) und Schritt 3 ändern die gemessenen Partien nicht.

## Köln-Plan P1: Wirtschaftsmessung Köln, Greybox mit Neubau-Dom (Datenversion 107, 12.12.2026)

Gemessen auf main 32cde090 + Zweig `phase5/koeln-p1` (30 Startwerte, 20 Jahre). Geändert ist kein Wert der Wirtschaft: Datenversion 107 trägt nur die Blitz-Schlüssel der Neubau-Dome nach (`dom_katholisch`, `dom_evangelisch`, Werte wie `dom`); die Kapazitätsprüfung an den Fronten gehört nicht zur Simulation. Berichte: `docs/messungen/balancing-2026-12-12-koeln-p1.json`, `balancing-2026-12-12-greybox-dom-vorher.json` und `-nachher.json`.

**Köln** (`messen bericht 20 30 --teile=3,5 --karte=koeln --fairness=koeln`, 90 Partien; Karte unverändert):

| Größe | Wert | zuletzt (main 07372497 + Häuserzeilen) |
|---|---|---|
| Startweg im Mittel | 105,3 m (12,2–254,7 m) | 105,3 m |
| Wirkung des Startwegs auf das Vermögen (Drittel kurz / mittel / lang) | +19,5 % / −1,3 % / −18,2 % | −18 … +19 % |
| Spieler mit einem Betrieb, Jahr 20 | 27.746 Gulden | 27.807 |
| Bezugsspieler / KI-Häuser im Mittel | 56.838 / 53.198 | 56.813 / 53.114 |
| KI ÷ Bezug (Median), „Schwer“ | 0,92 / 1,31 | 0,92 / 1,31 |
| Bankrott / erloschen | 0 / 1 von 210 | 0 |

**Fahrwege in Köln** (`messen karren koeln` und Karrenweg jedes Umlandbetriebs zum nächsten Markt, Datenversion 107: mindestens 10, höchstens 360 Minuten; die Höchstdauer erreicht der Handkarren bei 238 m, der Pferdekarren bei 191 m, der Große Pferdekarren bei 310 m):

| Betrieb | Karrenweg | Markt | an der Höchstdauer |
|---|---|---|---|
| Umland der KI-Häuser (3 gestellt: Holzschlag Hardevust, Kräutergarten Basaltfaust, Steinbruch Brenner) | 168–184 m, im Mittel 176 m | Neumarkt, Heumarkt | 0 von 18 Fahrten |
| übriges Umland im Süden, Norden und in Deutz (10 Betriebe) | 76–193 m | Alter Markt, Heumarkt, Neumarkt | nur der Bauernhof Mommersloch (193 m) knapp mit dem Pferdekarren |
| **Kräutergarten am Bach** (Aachener Straße) | 335 m | Alter Markt | mit jedem Karren |
| **Steinbruch am Felsenhang** (Luxemburger Straße) | 398 m | Heumarkt | mit jedem Karren |
| **Holzschlag im Eichenforst** (Venloer Straße) | 436 m | Alter Markt | mit jedem Karren |
| Werkstätten am Start (8) | 17–249 m, im Mittel 144 m | – | 6 von 48 Fahrten (Tischlerei Hardevust 249 m, Tinkturei Basaltfaust 204 m mit dem Pferdekarren) |

**Befund:** Die Kölner Wirtschaft steht wie nach den Häuserzeilen; die Messung ändert keinen Wert. Die drei Liegenschaften zum Kauf im Westen fahren mit jedem Karren die Höchstdauer (360 Minuten je Richtung) – sie sind 1,8- bis 2,3-mal so weit vom Markt wie das übrige Umland. Vor den westlichen Toren liegt kein Ort näher als etwa 190 m an einem der drei Märkte (alle am Rhein und in Deutz); auf ihren Straßen lässt sich das nicht beheben. **Offene Frage an den Nutzer** (Leveldesign): verlegen (Empfehlung: Kräutergarten am Bach an die Bonner Straße beim Duffesbach, Steinbruch und Holzschlag an Neusser Straße oder nach Deutz – dann neu messen), an der Höchstdauer lassen (teure, aber begrenzte Fahrt) oder ein Markt im Westen.

**Greybox mit dem Neubau-Dom** (Paket 3 der Dome; `messen bericht 20 30 --teile=3,5 --karte=greybox --fairness=greybox`, alte gegen neue Karte, je 90 Partien):

| Größe | alte Karte | neue Karte |
|---|---|---|
| Startweg im Mittel | 57,4 m | 58,0 m |
| Wirkung des Startwegs (kurz / mittel / lang) | +22,9 % / −5,7 % / −17,2 % | +19,1 % / −6,2 % / −12,9 % |
| Spieler mit einem Betrieb, Jahr 20 | 27.564 Gulden | 27.140 |
| KI-Häuser im Mittel (Start wie der Spieler) | 59.593 | 60.915 |
| Bürger im Mittel nach | 9,6 Jahren | 9,7 Jahren |
| Bezugsspieler / KI-Häuser | 66.596 / 58.604 | 64.655 / 58.532 |
| KI ÷ Bezug (Median), „Schwer“ | 0,86 / 0,93 | 0,89 / 0,95 |
| Bankrott | 0 | 0 |

Der größere Dom nimmt dem Kern 89 Rasterfelder und zwei Parzellen; die Startorte bleiben bei 4 Häusern. Die Unterschiede liegen in der Streuung der 30 Startwerte (Spieler −1,5 %).

## Begleitschutz: eine Formel und Raub nach Herkunft (W-3 Pakete 2 und 3, 20.12.2026, ohne neue Datenversion)

**Eine Formel (Paket 2).** `Geleitrechnung` ersetzt die drei Stellen in `Ueberfall.Wuerfeln`, `Unterwelt.HinterhaltAusloesen` und `Kalkulation.ErwarteteFahrtkosten`. Die Rechenreihenfolge ist wörtlich übernommen; die Vorschau rechnet wie bisher ohne Hausschutz, Nacht, Landstraßenfaktor und Lebensweise (ausdrücklich Faktor 1), der Hinterhalt wie bisher ohne Deckel bei 1. `GeleitrechnungTests` vergleicht bitgenau mit den alten Formeln und die Eskortenwahl der KI (Ladung 50 bis 3000 Gulden, mit und ohne Geleitstube).

Messung: main `4e0697257` gegen den Zweig `f18056a3a`, je `messen bericht 20 30 --teile=1,7` (990 Partien). Beide Berichte sind bis auf Commit, Aufruf und Laufzeit gleich, Zahl für Zahl.

**Raub nach Herkunft und Geleit je Stufe (Paket 3).** `messen bericht` Abschnitt 7 schreibt `raubJePartieUndJahr` und `geleit` (nur gelesen, keine Zähler im Spielstand; `Geleitmessung.cs`). Main `4e0697257` + Pakete 2 und 3, `messen bericht 20 30 --teile=7` (240 Partien, alle Häuser):

| Raub je Partie und Jahr | Gulden |
|---|---:|
| Überfall auf Karren | 100,6 |
| Einbruch und Diebstahl | 225,8 |
| Beschlagnahme (Razzia) | 14,1 |
| Hinterhalt, Flusspiraten | 0 (kommt in diesen Partien nicht vor) |

| Eskorte | Umlandfahrten | Angriffe je Fahrt | abgewehrt | Verlust je Fahrt | Kosten |
|---|---:|---:|---:|---:|---:|
| Keine | 590 | 6,1 % | 11 % | 8,47 | 0 |
| Normal | 30.861 | 6,9 % | 66 % | 9,16 | 308.610 |
| Stadtwache | 32.898 | 6,3 % | 84 % | 5,23 | 657.960 |
| Schwer | 5.628 | 7,6 % | 91 % | 4,12 | 168.840 |

Die KI fährt aus der Stadt fast nur ohne Eskorte (206.195 beladene Stadtfahrten mit „Keine“, keine bezahlte Eskorte in der Stadt); ins Umland fast immer mit. Eine Fahrt zählt beim Losfahren mit Ladung, Angriffe kommen aus dem Vorfallbuch.

## Überfall draußen an der Überfallstelle (Datenversion 110, 21.12.2026)

Gemessen auf main ed9b67098 + Zweig phase5/ueberfallbild: `messen bericht 20 30 --teile=1,7` (990 Partien), vorher 0e77265d1 (Wurf bei der Abfahrt) gegen nachher 43d2afe4e (Wurf an der Überfallstelle, zwei Drittel des Außenwegs, mindestens 25 m Luftlinie zur Mauer).

| Wert | vorher | nachher |
|---|---:|---:|
| Karrenüberfall je Partie und Jahr (Gulden) | 97,9 | 100,3 |
| Angriffe je Umlandfahrt Keine / Normal / Stadtwache / Schwer | 7,05 / 7,16 / 6,17 / 7,94 % | 7,34 / 7,38 / 6,33 / 7,98 % |
| Abwehrquote Normal / Stadtwache / Schwer | 67 / 85 / 91 % | 67 / 85 / 90 % |

Etwa 3 % mehr Angriffe: Der Wurf fällt später auf der Fahrt und damit öfter in die Dunkle Nacht (Faktor 2 ab 20 Uhr). Die Werte bleiben unverändert; die Abweichung ist gewollt (Nutzer UE-1 = A).

**Ausgleich (UE-2, 8db7cd496):** Nutzer: ohne die +2,5 %. Die Chance gilt wieder nach der Tageszeit der Abfahrt, gewürfelt wird an der Überfallstelle. Gleiche Messung: Karrenüberfall je Partie und Jahr 97,2 (vorher 97,9); Angriffe je Umlandfahrt Normal 7,18 %, Stadtwache 6,18 %, Schwer 7,79 %; Abwehrquoten 67 / 85 / 90 %. JSON `bericht_nachher2.json`.

## Balancing nach PR #696: Berufe, Stile, Völker, Startplätze (23.12.2026, Datenversion bleibt 110, kein Wert geändert)

Gemessen auf **main `08bea727`** (Merge von PR #696) gegen den Stand davor **`6ca915874`**, jeweils mit denselben Startwerten. Nur gemessen; die Proben am Ende liefen mit örtlich geänderten Werten, die nicht eingecheckt sind. Zusammen rund 23.400 Partien zu 20 Jahren, etwa 4 Stunden auf vier Kernen. Kurzfassung für den Nutzer: `docs/entwuerfe/balancing-2312.md`.

| Lauf | Karte | Startwerte | Stand | Datei in `docs/messungen/balancing-2026-12-23-…` |
|---|---|---|---|---|
| `messen bericht 20 60 --teile=1` | Greybox, Köln, Probestadt | 60 (101 … 6060) | beide | `berufe-<karte>.json`, `berufe-<karte>-vorher.json` |
| `… 20 30 --teile=2 --voelkerberufe=alle` | Greybox, Köln | 30 (101 … 3030) | main | `voelker-<karte>.json` |
| `… 20 30 --teile=3,5 --karte=koeln --fairness=koeln,greybox,probestadt` | alle drei | 30 | beide | `start-ki.json`, `start-ki-vorher.json` |
| `… 20 30 --teile=4,5,6,7,8,9` | Greybox (dazu Messstadt, Probestadt) | 30 | main | `uebrige-teile.json` |
| Teil 1 mit Marktmessung | alle drei | 30 | main | nur im Text |
| Proben | alle drei | 30 bzw. 60 | main + Probewerte | `partien.json` |

**So ist gerechnet:** Der Spieler (Mensch) führt genau einen Betrieb, die KI entscheidet für ihn. Zuwachs = Reinvermögen nach 20 Jahren − 4.000. Abstand = Mittel des Berufs ÷ Mittel aller zehn Berufe derselben Karte und desselben Stils − 1; „gesamt“ ist das einfache Mittel der drei Karten. Eckige Klammern: 95-%-Bereich (Bootstrap über die Startwerte, denn alle Berufe eines Startwerts teilen Karte, Gegner und Startplatz). ± ist der Standardfehler. Jahre bis Bürger: erstes Jahresende mit Reinvermögen ab 10.000, Mittel über die Partien, die es erreichen. Alle Einzelwerte stehen zum Nachrechnen in `balancing-2026-12-23-partien.json`. Für die Einzelwerte lief der Messcode mit einer örtlichen Ausgabe-Ergänzung; ein Lauf mit unveränderten Werten über den Probeweg war Byte für Byte gleich.

**Urteil zum Vermögen:** *erreicht*, wenn der ganze 95-%-Bereich in ±10 % liegt; *verfehlt*, wenn er ganz außerhalb liegt; sonst *knapp*.

### Ergebnis je Beruf (normal = „ausgewogen“ geführt, 180 Partien je Beruf)

| Beruf | Jahre bis Bürger | Partien vor 8 / 8–12 / nach 12 / nie | Zuwachs J20 | Abstand gesamt | Greybox / Köln / Probestadt | Vermögen |
|---|---|---|---|---|---|---|
| Schmied | 9,7 ± 0,2 | 36/120/22/2 | 22.876 | −8,6 % [−12 … −5] | −8 / −12 / −6 | knapp |
| Tischler | 11,1 ± 0,2 | 17/110/50/3 | 20.788 | **−16,9 %** [−20 … −14] | −11 / −26 / −14 | **verfehlt** |
| Steinmetz | 9,3 ± 0,2 | 41/121/17/1 | 26.866 | +7,4 % [+4 … +11] | +9 / −2 / +15 | knapp |
| Alchimist | 10,2 ± 0,2 | 28/121/28/3 | 24.301 | −3,0 % [−6 … 0] | −2 / −4 / −3 | erreicht |
| Wirt | 10,3 ± 0,2 | 42/107/29/2 | 26.582 | +6,2 % [+2 … +10] | +18 / −10 / +11 | knapp |
| Prediger | 9,6 ± 0,2 | 22/139/15/4 | 27.398 | +9,0 % [+5 … +13] | +3 / **+40** / −16 | knapp |
| Dieb | 8,6 ± 0,2 | 71/99/9/1 | 25.207 | +0,8 % [−5 … +7] | −4 / −5 / +12 | erreicht |
| Parfumeur | 9,2 ± 0,2 | 48/118/13/1 | 23.240 | −7,2 % [−12 … −3] | −1 / −11 / −9 | knapp |
| Geldleiher | 9,3 ± 0,1 | 0/179/0/1 | 27.852 | +11,2 % [+8 … +15] | +6 / +18 / +10 | knapp |
| Gardist | 8,4 ± 0,1 | 19/161/0/0 | 25.318 | +1,1 % [−3 … +5] | −10 / +13 / 0 | erreicht |

Mittel aller Berufe 25.043 Gulden (Greybox 25.355, Köln 25.476, Probestadt 24.298).

### Vorher gegen nachher (normal geführt, gepaart je Startwert, 180 Paare je Beruf)

| Beruf | Zuwachs J20 | Jahre bis Bürger | Deutung |
|---|---|---|---|
| Schmied | −172 ± 366 | −0,02 ± 0,05 | Rauschen |
| Tischler | −104 ± 352 | −0,04 ± 0,11 | Rauschen |
| Steinmetz | +831 ± 422 | −0,07 ± 0,05 | Rauschen (wagemutig +236, vorsichtig +33) |
| Alchimist | +287 ± 322 | −0,07 ± 0,10 | Rauschen |
| Wirt | −245 ± 339 | −0,29 ± 0,10 | unklar: wagemutig −0,09 ± 0,11, vorsichtig +0,04 ± 0,11 |
| Prediger | +643 ± 507 | −0,08 ± 0,05 | Rauschen |
| **Dieb** | +713 ± 373 | **−0,52 ± 0,10** | **gesichert**, in allen drei Stilen (−0,55 ± 0,13; −0,49 ± 0,10) |
| Parfumeur | −187 ± 428 | +0,02 ± 0,06 | Rauschen |
| Geldleiher | +489 ± 286 | +0,02 ± 0,03 | Rauschen |
| Gardist | +290 ± 235 | −0,06 ± 0,03 | Rauschen |

Bei zehn Vergleichen zählt ein Unterschied erst ab etwa dem 2,8-fachen Standardfehler. Alle Berufe zusammen: +255 ± 125 Gulden (+1 %), höchstens ein Hauch. **Ursache beim Dieb:** Bei gleicher Beute (Greybox 2.776 → 2.775 im Jahr) ist sein Gewinn in den Jahren 1–8 um 48 ± 3 (Greybox), 58 ± 7 (Köln) und 60 ± 21 Gulden (Probestadt) im Jahr höher. Er verliert etwa einen Taschendieb im Jahr an die Wache; für den Ersatz zahlt er seit PR #696 nur noch den Rest des Jahres statt den vollen Lohn. Schmied, Tischler und Wirt gewinnen in denselben Jahren nur 6–9 Gulden.

### Führungsstile (Abstand zum Mittel desselben Stils, drei Karten)

Die Messung kennt drei **Charaktere** der KI, nicht drei Güten: „wagemutig“ (kleine Rücklage, oft Gaunerei), „ausgewogen“, „vorsichtig“ (große Rücklage, keine Gaunerei). Sie stehen hier ersatzweise für nachlässig, normal und gut; ein wirklich nachlässiger Spieler ist nicht gemessen.

| Beruf | wagemutig: Jahre / Abstand | vorsichtig: Jahre / Abstand |
|---|---|---|
| Schmied | 10,3 / **−14,0 %** verfehlt | 9,9 / −9,8 % knapp |
| Tischler | 11,5 / **−20,8 %** verfehlt | 11,8 / **−18,2 %** verfehlt |
| Steinmetz | 9,9 / −0,1 % erreicht | 9,4 / +6,8 % knapp |
| Alchimist | 10,7 / −7,5 % knapp | 10,4 / −3,9 % erreicht |
| Wirt | 10,8 / +12,8 % knapp | 10,6 / +7,2 % knapp |
| Prediger | 9,9 / +5,0 % erreicht | 9,8 / +10,6 % knapp |
| Dieb | 9,0 / +0,8 % erreicht | 8,5 / +1,1 % erreicht |
| Parfumeur | 9,7 / −7,9 % knapp | 9,6 / −4,7 % erreicht |
| Geldleiher | 9,0 / **+25,1 %** verfehlt | 10,1 / +11,2 % knapp |
| Gardist | 8,7 / +6,6 % knapp | 8,4 / −0,4 % erreicht |

Mittel: wagemutig 23.144, normal 25.043, vorsichtig 25.882 Gulden. Im Mittel der drei Karten liegt jeder Beruf in jedem Stil zwischen 8 und 12 Jahren.

### Völker (Greybox und Köln, je 30 Startwerte, normal geführt, gegen Menschen)

Über alle Berufe: Zwerg +4,4 ± 2,5 %, Elb +2,0 ± 2,3 %, Halbling −0,5 ± 1,7 %, also kein gesicherter Unterschied; Jahre bis Bürger Mensch 9,5, Zwerg 9,8, Elb 10,2, Halbling 9,4. Einzelne Paare weichen deutlich ab: Elb als Parfumeur +20 ± 5 %, Zwerg als Geldleiher +18 ± 3 % und als Steinmetz +15 ± 4 %, Halbling als Wirt +10 ± 3 %; dagegen Zwerg als Prediger −14 ± 4 %, Halbling als Alchimist −13 ± 3 % und als Prediger −12 ± 4 %, Elb als Gardist −10 ± 3 %. Beim Zwerg als Geldleiher bringt der Wechsel 294 ± 49 Gulden im Jahr mehr und die Familie kostet 47 ± 13 weniger. Zwerg und Halbling verlieren als Prediger nicht im Betrieb (Gewinn +17 ± 62 bzw. +19 ± 57), sondern bei Amt (−90 bzw. −84) und Gericht (−124 bzw. −78 im Jahr).

### Startplätze (Drittel nach dem Karrenweg der Startwerkstatt, normal geführt)

| Karte | Drittel (Weg im Mittel) | sieben Warenberufe | Jahre | nach 12 Jahren oder nie | Dieb, Geldleiher, Gardist |
|---|---|---|---|---|---|
| Greybox | 16 / 73 / 94 m | +32 ± 6 / −11 ± 5 / −25 ± 4 % | 7,5 / 10,1 / 11,3 | 0 / 8 / 16 % | +1 / −2 / +2 % |
| Köln | 46 / 115 / 161 m | +42 ± 8 / −11 ± 6 / −30 ± 4 % | 8,1 / 10,4 / 12,0 | 1 / 17 / 36 % | +5 / −2 / −4 % |
| Probestadt | 21 / 65 / 122 m | +47 ± 5 / −11 ± 6 / −37 ± 3 % | 7,7 / 10,5 / 12,0 | 0 / 21 / 40 % | +7 / −9 / +2 % |

**Der Startplatz wirkt stärker als der Beruf** (Zusammenhang von Weg und Zuwachs r = −0,78 bis −0,84), und er war vor PR #696 genauso stark. Ursache: Ein langer Weg heißt weniger Fahrten und mehr Stillstand. Köln, kurzes gegen langes Drittel: Hinfahrt 52 gegen 170 Minuten, 8,2 gegen 5,2 Fahrten im Jahr, Stillstand 10 gegen 26 %, Umsatz 7.558 gegen 5.687, Betriebsgewinn 2.820 gegen 1.883 Gulden im Jahr. Berufe ohne Ware merken davon fast nichts. Das Maß „Drittel gegen dasselbe Haus“ im Bericht (Teil 3) zeigt nur −24 … +26 %, weil es KI-Häuser über ihren Namen vergleicht (offener Punkt in `bereiche/kern.md`).

### Ursachen der Abweichungen

| Abweichung | Beleg |
|---|---|
| Tischler −17 % | Seine Drechslerei bringt 1,751 Gulden je Arbeitsminute, Schmiede 1,966, Kräuterladen 1,947, Steinschneiderei 2,042; erwarteter Jahresgewinn auf Stufe 2 −13 % gegen das Mittel, Stufe 1 −4 % (Startpreise). Der Mensch hat als Tischler schon +3 % Leistung. In Köln kommt der weite Weg dazu. |
| Prediger +40 % in Köln, −16 % in der Probestadt | **Ablass:** 1.030 Gulden im Jahr in Köln (7 Gegner), 352 in der Greybox (3), 184 in der Probestadt (2). Kollekte (148–157) und Umsatz sind auf allen Karten fast gleich. Der Ablass wächst mit der Zahl der anderen Häuser, die Probe unten bestätigt es. |
| Geldleiher +11 % | Kein Karrenweg, 0 % Stillstand, während die Warenberufe 11–24 % der Arbeitszeit stillstehen. Zu Startpreisen läge er mit −13 / −7 % (Stufe 1 / 2) unter dem Mittel. Mit schnelleren Karren (Probe) schrumpft sein Vorsprung auf +2 %, ohne dass sich seine Werte ändern. |
| Wirt +18 % Greybox, −10 % Köln | Ausschank 6.036 gegen 5.111 Gulden im Jahr, 55 gegen 47 Gäste, Stillstand 16,5 gegen 23,6 %; er hängt in Köln am stärksten am Weg (−80 % des Mittels je 100 m). |
| Gardist −10 % Greybox, +13 % Köln | Geleitgeld 156 gegen 358 Gulden im Jahr (Probestadt 66): mehr Häuser, mehr bezahlte Geleite. Der Sold ist gleich (3.015 gegen 3.078). |

### Proben (nicht eingecheckt, normal geführt, gepaart gegen dieselben Startwerte)

| Probe | geänderte Werte | Wirkung |
|---|---|---|
| 1 Holzwaren | Grundpreis aller sieben Tischlerwaren +3 % (60 Startwerte) | Tischler −16,9 → **−7,3 %**, je Karte +2.133 bis +3.065 (Fehler 606–830); Jahre −0,4 bis −1,1 |
| 2 Ablass | `ablass.grundpreis` 250 → 80, `anteilTat` 0,5 → 0,15; Waren des Predigers +2 % (60) | Köln +39,7 → **+3,7 %** (−10.218 ± 992), Greybox +3,3 → +0,7 %, Probestadt −16,0 → −19,1 %; gesamt +9,0 → −4,9 % |
| 3 Karrentempo | `logistik.karren.*.tempo` × 1,5 (30) | Startplatz kurz/lang: Greybox +42/−27 → +27/−22, Köln +49/−32 → +40/−25, Probestadt +39/−36 → +26/−19 %. Warenberufe +6 bis +33 % Zuwachs, Geldleiher +13,9 → +2,3 %, Gardist +2,4 → −8,4 %. Mittel aller Berufe +10 % |
| 4 Wechselgebühr | `geldleiher.wechsel.gebuehr` 0,0082 → 0,0079 (60) | Geldleiher +11,2 → **+5,9 %**, Jahre +0,3 bis +0,5 |
| 5 Amtsgehälter | `politik.aemter[].einkommen` × 0,75 (30; Schmied, Wirt, Dieb) | Stadtkasse im Mittel aller Jahre: Greybox −4.479 → **−42**, Probestadt −5.268 → −967, Köln +300 → +4.717; Vermögen des Spielers unverändert (+31 ± 321, +401 ± 277, +246 ± 320) |
| verworfen: Fahrzeitgrenzen | `weglaenge` 10–360 → 30–120 Minuten (30) | Startplatz ähnlich flacher (Köln +38/−18), aber kein Vorteil beim Beruf |
| **Paket 1 + 2 + 3** | zusammen, drei Stile (60) | siehe nächste Tabelle |

| Paket 1 + 2 + 3 | Schmied | Tischler | Steinmetz | Alchimist | Wirt | Prediger | Dieb | Parfumeur | Geldleiher | Gardist |
|---|---|---|---|---|---|---|---|---|---|---|
| normal, Abstand % | −2,3 | −1,9 | +9,2 | −3,7 | **+13,1** | −8,0 | +1,9 | 0,0 | +1,2 | −9,4 |
| normal, Jahre | 8,9 | 9,5 | 8,5 | 9,3 | 9,1 | 9,1 | 8,1 | 8,4 | 9,3 | 8,4 |
| wagemutig, Abstand % | −7,9 | −8,4 | +4,5 | −4,3 | +20,4 | −15,8 | +3,2 | −3,5 | +13,7 | −1,9 |
| vorsichtig, Abstand % | −0,9 | −3,1 | +8,0 | −2,0 | +12,1 | −5,5 | 0,0 | +1,8 | +0,5 | −10,8 |

Normal geführt liegen damit neun statt acht Punktwerte in ±10 %, sechs statt drei Berufe sicher; der Startplatz streut weniger (Köln +42/−30 → +28/−23, Greybox +32/−25 → +19/−17, Probestadt +47/−37 → +31/−20 %). **Nebenwirkungen:** Das Spiel wird leichter (Mittel 25.043 → 28.864, +15 %), 97 statt 71 von 180 Dieben werden vor dem 8. Jahr Bürger, und der Wirt liegt neu sicher über dem Band. Das Paket ist also noch nicht fertig: Aufschlag des Wirts und Höhe des Ablasses müssten nachgestellt und neu gemessen werden.

### Auffälligkeiten

- **Bankrotte:** 5 in 8.910 Partien auf main. Drei treffen den Spieler ohne Führung in der Messstadt (gewollt, er tut nichts), zwei je ein KI-Haus (Greybox 4141, Jahr 4, Parfumeur; Köln 1515, Jahr 18, Wirt).
- **KI-Häuser ohne Betrieb:** kein lebendes. Ohne Betrieb am Ende stehen nur erloschene Häuser (Teil 1, normal: Greybox 16 von 1.800, Köln 76 von 4.200, Probestadt 13 von 1.200). Im Schnitt hat ein KI-Haus 4,4 bis 4,6 Betriebe.
- **Startberuf der KI-Häuser:** Wer als Geldleiher beginnt, hat nach 20 Jahren 37 bis 55 % weniger als das Mittel der KI-Häuser, als Tischler 24 bis 40 % weniger, als Steinmetz 17 bis 47 % mehr (Partien mit Schmied als Spieler, 10 bis 48 Häuser je Beruf und Karte). In Greybox und Probestadt baut der Geldleiher weniger aus (3,5–3,8 Betriebe), in Köln nicht; die Ursache dort ist offen.
- **Bauplätze:** Jeder der zehn Berufe findet am Start in jeder Karte Stellen für eine zweite Werkstatt (Greybox 8, Köln 64, Probestadt 55). In der Greybox passen davon nur zwei nebeneinander, beide mit über zwei Stunden Fahrt (126 und 185 bis 203 Minuten); in Köln und der Probestadt liegen die besten bei 15 bis 21 Minuten. Jeder Spieler hatte am Start einen Betrieb mit Weg zum Markt.
- **Stadtkasse** (Mittel aller Jahre, Teil 1 normal): Greybox −5.051 ± 118, Probestadt −5.822 ± 102, Köln +278 ± 110; vorher −5.230, −5.905, +159. Ziel „0 bis leicht im Plus“ also nur in Köln. Ursache: Die Gehälter sind in jeder Stadt gleich hoch angesetzt (1.887 bis 2.700 im Jahr), die Umsatzsteuer hängt an den Häusern (Probestadt 1.293, Greybox 1.637, Köln 2.840). Folgen hat ein Minus nur für Bau und Fest.
- **KI-Stärke in Köln** (30 Startwerte): KI ÷ Bezugsspieler im Median 0,95 → 1,12, auf „Schwer“ 1,38 → 1,49; die KI-Häuser im Mittel +3 % (53.268 → 55.011).

### Unsicherheiten

Gemessen ist eine KI, die einen Betrieb führt, kein Mensch. Völker nur auf zwei Karten; Proben 3 und 5 nur mit 30 Startwerten. Die Führungsstile sind Ersatz für nachlässig, normal und gut. Härte „überliefert“, alle Lagen, normale Schwierigkeit. Bei 5 % Irrtum je Vergleich ist unter den 30 Völkerpaaren mit ein bis zwei zufälligen Ausschlägen zu rechnen.

## Balancing 4: Holzwaren, Ablass, Amtsgehälter (Datenversion 112, 23.12.2026)

Gemessen auf **`b79ca424`** (integration/stabil = main `770007ee` + PR #700, Datenversion 111) als „vorher“ gegen denselben Stand mit den Werten unten als „nachher“. `messen bericht 20 60 --teile=1 --karte=<karte> --partien=<datei>` auf Greybox, Köln und Probestadt, 60 Startwerte (101 … 6060), alle drei Stile, je 5.400 Partien zu 20 Jahren, keine mit Fehler; dazu Proben. Rechenzeit zusammen rund 2 Stunden 10 Minuten auf vier Kernen. Rechenregeln, Klammern und Urteile wie im Abschnitt „Balancing nach PR #696“. Zusammenfassung zum Nachrechnen: `docs/messungen/balancing-2026-12-23-balancing4.json`; die Einzelpartien sind nicht eingecheckt (der neue Schalter `--partien` erzeugt sie wieder). Kurzfassung für den Nutzer: `docs/entwuerfe/balancing-2312.md`.

**Geänderte Werte** (Freigabe des Nutzers, 23.12.2026: BA-1, BA-2, BA-4):

| Wert | bisher | jetzt |
|---|---|---|
| Holzwaren (Holzzapfen, Schemel, Truhe, Gehstock, Armbrust, Schrank, Prunktruhe) | 40, 122, 179, 81, 211, 335, 417 | 41, 126, 184, 83, 217, 345, 430 (+3 %, auf ganze Gulden) |
| Ablass (`kirche.ablass`) | 250 Gulden + 0,5 × Wert der Tat | **120 + 0,25 × Wert** |
| Waren des Predigers (Papier, Kerze, Lehrschrift, Hetzschrift, Psalter, Stundenbuch, Reliquiar) | 36, 78, 168, 185, 299, 494, 289 | 36, 79, 171, 188, 304, 503, 294 (höchstens +2 %, auf ganze Gulden abgerundet; Papier bleibt) |
| Amtsgehälter (`politik.aemter[].einkommen`, Stufe 4 / 3 / 2 / 1) | 800 / 500 / 300 / 150 | 600 / 375 / 225 / 112 |

### Ergebnis je Beruf (normal geführt, 180 Partien je Beruf, vorher → nachher)

| Beruf | Jahre bis Bürger | vor 8 / 8–12 / nach 12 / nie (nachher) | Zuwachs J20 gepaart | Abstand gesamt | Greybox / Köln / Probestadt | Vermögen nachher |
|---|---|---|---|---|---|---|
| Schmied | 9,7 → 9,6 ± 0,2 | 37/120/22/1 | +987 ± 307 | −9,2 → **−8,1 %** [−12 … −5] | −8 / −14 / −6 → −10 / −10 / −4 | knapp |
| Tischler | 11,1 → 10,5 ± 0,2 | 23/120/35/2 | +3.053 ± 461 | −16,8 → **−7,5 %** [−11 … −4] | −11 / −26 / −14 → −4 / −11 / −8 | knapp |
| Steinmetz | 9,3 → 9,2 ± 0,2 | 40/125/14/1 | +256 ± 374 | +7,4 → **+5,2 %** [+2 … +8] | +9 / −2 / +15 → +6 / −3 / +12 | erreicht |
| Alchimist | 10,3 → 10,3 ± 0,2 | 27/121/29/3 | −29 ± 308 | −2,3 → **−5,4 %** [−9 … −2] | −2 / −2 / −3 → −5 / −4 / −7 | erreicht |
| Wirt | 10,2 → 10,4 ± 0,2 | 42/102/35/1 | +1.200 ± 308 | +5,4 → **+7,0 %** [+3 … +10] | +18 / −13 / +11 → +21 / −12 / +12 | knapp |
| Prediger | 9,6 → 10,0 ± 0,2 | 21/137/19/3 | −3.026 ± 574 | +7,7 → **−7,2 %** [−11 … −3] | +3 / +36 / −16 → 0 / 0 / −21 | knapp |
| Dieb | 8,6 → 8,2 ± 0,2 | 94/77/8/1 | +2.826 ± 378 | +1,2 → **+9,1 %** [+3 … +16] | −4 / −4 / +12 → 0 / +12 / +16 | knapp |
| Parfumeur | 9,3 → 9,3 ± 0,2 | 48/115/16/1 | +733 ± 401 | −5,9 → **−5,9 %** [−10 … −2] | −1 / −8 / −9 → −2 / −9 / −7 | knapp |
| Geldleiher | 9,3 → 9,3 ± 0,1 | 0/179/0/1 | +1.175 ± 247 | +11,6 → **+12,7 %** [+8 … +18] | +6 / +19 / +10 → +5 / +24 / +8 | knapp |
| Gardist | 8,4 → 8,4 ± 0,1 | 17/163/0/0 | +585 ± 211 | +0,9 → **+0,1 %** [−4 … +6] | −10 / +12 / +1 → −12 / +14 / −2 | erreicht |

Mittel aller Berufe 25.020 → 25.796 Gulden (+3 %). In ±10 % liegen neun statt acht Berufe; außerhalb bleibt der Geldleiher. **Sicher** (ganzer Fehlerbereich im Band) sind aber nur drei statt vier Berufe: Der Dieb und knapp der Wirt sind an den oberen Rand gerückt, dafür kam der Steinmetz hinzu. Von allen 1.800 Partien werden 1.259 nach 8 bis 12 Jahren Bürger (vorher 1.277), 349 früher (323), 178 später (184), 14 nie (16).

- **Tischler:** wirkt wie in der Probe, in allen drei Stilen und auf allen Karten. In Köln bleibt er mit −11 % knapp draußen (weiter Weg zum Markt).
- **Prediger:** Köln und Greybox liegen genau im Mittel, die Probestadt fällt von −16 auf −21 %, siehe „Ablass“.
- **Dieb, Nebenwirkung:** Bei gleicher Beute (3.843 → 3.853 im Jahr) zahlt er für Gericht und Ablass (ein Posten) 153 ± 14 Gulden im Jahr weniger (620 → 467), in 20 Jahren rund 3.000 – so viel wie sein ganzer Zuwachs. Der billigere Ablass ist die naheliegende Ursache, denn der Dieb kauft ihn für seine eigenen Taten; einzeln geprobt ist sie nicht. Jeder zweite Dieb (94 statt 70 von 180) ist nun vor dem 8. Jahr Bürger; im Mittel (8,2 Jahre) bleibt er im Ziel. Die übrigen Berufe sparen 19 bis 51 Gulden im Jahr.
- **Geldleiher:** kein Wert geändert, weiter +13 % (wagemutig +23 %).

### Führungsstile

| Beruf | wagemutig: Jahre | wagemutig: Abstand | vorsichtig: Jahre | vorsichtig: Abstand |
|---|---|---|---|---|
| Schmied | 10,3 → 10,3 | −14,0 → −13,8 % verfehlt | 10,0 → 10,0 | −9,2 → −8,5 % knapp |
| Tischler | 11,7 → 11,1 | −20,1 → −10,5 % knapp | 11,8 → 11,3 | −18,5 → −10,8 % knapp |
| Steinmetz | 9,9 → 9,9 | −1,5 → +1,1 % erreicht | 9,4 → 9,4 | +6,3 → +5,0 % erreicht |
| Alchimist | 10,8 → 10,7 | −6,7 → −6,7 % knapp | 10,4 → 10,3 | −3,8 → −1,8 % erreicht |
| Wirt | 10,9 → 10,8 | +12,4 → +11,3 % knapp | 10,6 → 10,7 | +7,9 → +5,9 % erreicht |
| Prediger | 9,9 → 10,5 | +5,8 → −9,8 % knapp | 9,8 → 10,0 | +10,8 → −4,2 % erreicht |
| Dieb | 9,0 → 8,3 | −0,1 → +8,6 % knapp | 8,5 → 8,1 | +0,5 → +7,0 % knapp |
| Parfumeur | 9,7 → 9,6 | −8,3 → −7,6 % knapp | 9,6 → 9,6 | −4,6 → −3,1 % erreicht |
| Geldleiher | 9,0 → 8,9 | +25,5 → +22,8 % verfehlt | 10,1 → 10,0 | +11,0 → +11,3 % knapp |
| Gardist | 8,7 → 8,6 | +7,1 → +4,6 % knapp | 8,4 → 8,4 | −0,3 → −1,0 % erreicht |

Mittel: wagemutig 23.124 → 24.167, vorsichtig 25.856 → 25.732 Gulden. In ±10 % liegen wagemutig sechs Berufe (wie vorher; draußen Schmied, Tischler, Wirt, Geldleiher), vorsichtig acht statt sieben (draußen Tischler und Geldleiher). Jeder Beruf wird in jedem Stil im Mittel nach 8 bis 12 Jahren Bürger.

### Ablass: Wahl der Werte

Proben nur mit dem Prediger, normal geführt, 60 Startwerte, alle anderen neuen Werte eingebaut. Abstand gegen das Mittel, das für Tischler und Prediger aus der Vorher-Messung geschätzt ist (die Endmessung oben ist genau).

| Grundpreis + Anteil | Greybox / Köln / Probestadt | Ablassgeld im Jahr |
|---|---|---|
| bisher 250 + 0,5 | +3 / +36 / −16 % | 354 / 979 / 183 |
| 160 + 0,35 | +3 / +16 / −18 % | 246 / 660 / 125 |
| **120 + 0,25** (gewählt) | +2 / +6 / −21 % | 182 / 474 / 93 |
| 100 + 0,2 | −1 / +4 / −20 % | 148 / 400 / 77 |
| 80 + 0,15, Waren des Predigers +5 statt +2 % | +2 / +5 / −13 % | 117 / 312 / 63 |
| 50 + 0,1, Waren +5 % | 0 / −2 / −12 % | 74 / 198 / 40 |

**Der Preis allein reicht nicht.** Jede Senkung hilft in Köln (sieben Gegner) und schadet in der Probestadt (zwei Gegner), weil das Ablassgeld mit der Zahl der Häuser wächst; schon beim alten Preis lag die Probestadt bei −16 %. Gewählt ist die schwächste gemessene Senkung, mit der Köln und Greybox im Band liegen. Eine neue Regel ist nicht gebaut.

### Stadtkasse, Ämter, KI-Häuser

| normal geführt, vorher → nachher | Greybox | Köln | Probestadt |
|---|---|---|---|
| Stadtkasse, Mittel aller Jahre | −5.050 → **−378** ± 94 | +254 → **+4.662** ± 109 | −5.821 → **−1.293** ± 82 |
| Stadtkasse nach 20 Jahren | −479 → +4.263 | +7.857 → +14.113 | −3.093 → +2.988 |
| Amtsgehälter der Stadt im Jahr | 2.155 → 1.615 | 2.700 → 2.024 | 1.887 → 1.415 |
| Umsatzsteuer im Jahr | 1.637 → 1.539 | 2.847 → 2.688 | 1.292 → 1.245 |
| Bauvorhaben und Feste im Jahr | 100 → 283 | 513 → 728 | 39 → 150 |
| Amtseinkommen des Spielers im Jahr (Jahre im Amt) | 89 → 69 (7,2 → 7,4) | 93 → 67 (5,5 → 5,3) | 86 → 66 (7,7 → 7,8) |
| Amtseinkommen je KI-Haus im Jahr (Jahre im Amt) | 81 → 60 (5,9 → 5,8) | 55 → 41 (3,3 → 3,3) | 79 → 60 (6,3 → 6,5) |
| Reinvermögen je KI-Haus nach 20 Jahren | 59.303 → 60.134 | 56.255 → 58.026 | 57.796 → 58.846 |
| Bankrotte in 1.800 Partien (alle Stile): Spieler / KI-Häuser | 0/1 → 0/1 | 0/0 → 0/1 | 0/0 → 0/0 |

Ziel „0 bis leicht im Plus“: Greybox praktisch erreicht (im Mittel knapp unter 0), Probestadt noch leicht im Minus, Köln nun klar im Plus. Die Umsatzsteuer sinkt, obwohl die Umsätze nicht fallen; vermutlich senkt der Rat bei vollerer Kasse den Steuersatz (nicht ausgewertet). Es wird mehr gebaut und gefeiert. Kein lebendes KI-Haus steht ohne Betrieb da. Die Bankrotte treffen nur KI-Häuser (Parfumeure: Greybox 4141 Jahr 4 in beiden Ständen, neu Köln 1414 Jahr 10, beide mit wagemutigem Dieb als Spieler) – zu wenige für eine Aussage.

Reinvermögen der KI-Häuser nach Startberuf gegen das Mittel ihrer Karte (normal geführte Partien, in Klammern Zahl der Häuser; dieselben Häuser kommen je Startwert bis zu zehnmal vor, der Fehler ist also größer, als die Zahl vermuten lässt):

| Startberuf | Greybox | Köln | Probestadt |
|---|---|---|---|
| Schmied | +26 → +25 % (189) | +5 → +5 % (429) | +7 → +6 % (135) |
| Tischler | −26 → −20 % (189) | −38 → −27 % (436) | −36 → −28 % (150) |
| Steinmetz | +36 → +35 % (159) | +16 → +17 % (411) | +16 → +17 % (123) |
| Alchimist | −3 → −5 % (207) | −6 → −6 % (441) | +13 → +11 % (126) |
| Wirt | +1 → −1 % (261) | −9 → −11 % (468) | +26 → +24 % (198) |
| Prediger | −18 → −24 % (172) | +26 → −2 % (391) | −36 → −39 % (119) |
| Dieb | +40 → +47 % (159) | +9 → +25 % (401) | +57 → +56 % (86) |
| Parfumeur | −15 → −16 % (164) | +8 → +8 % (371) | −11 → −10 % (95) |
| Geldleiher | −45 → −44 % (168) | −36 → −32 % (414) | −58 → −59 % (87) |
| Gardist | +10 → +10 % (132) | +29 → +27 % (438) | +13 → +12 % (81) |

Der Abstand zwischen den KI-Berufen ist kleiner geworden beim Tischler und in Köln beim Prediger; Geldleiher (−32 bis −59 %) bleibt das schwächste, Steinmetz und Dieb bleiben starke KI-Häuser.

### Vorschlag mit Probe (Ablass, Predigerwaren und Beute eingebaut mit Datenversion 113, Abschnitt „Balancing 5“; Wechselgebühr nicht)

Drei weitere Werte zusammen, gemessen mit Prediger, Dieb und Geldleiher (normal, 60 Startwerte, 540 Partien); die übrigen sieben Berufe stehen aus der Endmessung daneben, sie sind mit dem Vorschlag **nicht** gemessen: Ablass 80 + 0,15 und Waren des Predigers +5 % gegen früher; `taschendiebstahl.beuteJeMinute` 1,16 → 1,12; `wechsel.gebuehr` 0,0082 → 0,0077.

| Beruf | jetzt | mit Vorschlag | Greybox / Köln / Probestadt | Jahre bis Bürger |
|---|---|---|---|---|
| Prediger | −7 % | −1 % | +4 / +2 / −10 | 9,2 |
| Dieb | +9 % | +3 % | −6 / +8 / +7 | 8,9 (72 statt 94 vor dem 8. Jahr) |
| Geldleiher | +13 % | +4 % | 0 / +15 / −4 | 9,9 |

Die übrigen Berufe lägen zwischen −7 % (Schmied) und +8 % (Wirt), normal geführt also alle zehn in ±10 %.

**Nicht gemessen:** Völker, Startplätze (hängen am Karrentempo, BA-3 offen) und ein wirklich nachlässiger Spieler. Es spielt eine KI, kein Mensch.

## Balancing 5: Ablass, Waren des Predigers, Taschendiebe (Datenversion 113, 24.12.2026)

Gemessen auf main **`946cc204`** (PR #701) + diesem PR. „Vorher“ ist die Endmessung von „Balancing 4“ (Datenversion 112, dieselben Startwerte; seither änderte sich am Kern nichts). `messen bericht 20 60 --teile=1 --karte=<karte> --stile=ausgewogen --partien=<datei>` auf Greybox, Köln und Probestadt, 60 Startwerte (101 … 6060), 1.800 Partien zu 20 Jahren; die Stile wagemutig und vorsichtig mit 15 Startwerten, 900 Partien. Keine Partie mit Fehler. Rechenregeln, Klammern und Urteile wie im Abschnitt „Balancing nach PR #696“. Zusammenfassung zum Nachrechnen: `docs/messungen/balancing-2026-12-24-balancing5.json`. Kurzfassung für den Nutzer: `docs/entwuerfe/balancing-2312.md`.

**Nach dem Einmergen von main `32ebb6d8` (#702 bis #704) nicht neu gemessen** (25.12.2026): `wirtschaft.json`, Karten und Modellkatalog sind dort unverändert, keine Regel ist anders. Neu sind aber die Namen neuer Werkstätten („an der Hohen Straße“ statt „an der Hohe Straße“, #702), und bei Gleichstand entscheidet im Kern der Name. Gegenprobe mit den ersten vier Startwerten, normal geführt, 120 Partien: Greybox und Probestadt sind zeichengleich mit der Messung. In Köln laufen 21 von 40 Partien ab dem 9. Jahr oder später auseinander; mit der alten Namensbildung sind alle 40 wieder zeichengleich, eine andere Ursache gibt es also nicht. Im Mittel ist in Köln keine Verschiebung zu erkennen: Zuwachs des Spielers −0,2 ± 1,7 %, KI-Häuser +0,3 ± 0,5 %, Stadtkasse +51 ± 145 Gulden, Jahr der Bürgerschwelle in allen 40 Partien gleich. Wer Köln Partie für Partie vergleicht, braucht eine neue Vorher-Messung.

**Geänderte Werte** (Freigabe des Nutzers, 24.12.2026: BA-6, BA-7):

| Wert | Datenversion 112 | jetzt |
|---|---|---|
| Ablass (`kirche.ablass`) | 120 Gulden + 0,25 × Wert der Tat | **80 + 0,15 × Wert** |
| Waren des Predigers (Papier, Kerze, Lehrschrift, Hetzschrift, Psalter, Stundenbuch, Reliquiar) | 36, 79, 171, 188, 304, 503, 294 | 38, 82, 176, 194, 314, 519, 303 (+5 % gegen Datenversion 111, auf ganze Gulden gerundet) |
| Beute der Taschendiebe (`taschendiebstahl.beuteJeMinute`) | 1,16 | **1,12** (−3,4 %) |

Nicht freigegeben und nicht geändert: Wechselgebühr des Geldleihers und Karrentempo (BA-8, später zusammen).

### Ergebnis je Beruf (normal geführt, 180 Partien je Beruf, vorher → nachher)

| Beruf | Jahre bis Bürger | vor 8 / 8–12 / nach 12 / nie (nachher) | Zuwachs J20 | Abstand gesamt | Greybox / Köln / Probestadt | Vermögen nachher |
|---|---|---|---|---|---|---|
| Schmied | 9,6 → 9,7 ± 0,2 | 36/119/24/1 | 23.692 → 23.743 | −8,1 → **−8,3 %** [−12 … −5] | −10 / −10 / −4 → −9 / −10 / −5 | knapp |
| Tischler | 10,5 → 10,5 ± 0,2 | 24/115/40/1 | 23.849 → 23.854 | −7,5 → **−8,0 %** [−11 … −5] | −4 / −11 / −8 → −3 / −12 / −9 | knapp |
| Steinmetz | 9,2 → 9,2 ± 0,2 | 39/126/14/1 | 27.091 → 28.290 | +5,2 → **+9,3 %** [+6 … +12] | +6 / −3 / +12 → +10 / +4 / +14 | knapp |
| Alchimist | 10,3 → 10,2 ± 0,2 | 26/122/29/3 | 24.417 → 25.179 | −5,4 → **−2,9 %** [−6 … +1] | −5 / −4 / −7 → −4 / 0 / −4 | erreicht |
| Wirt | 10,4 → 10,3 ± 0,2 | 40/102/34/4 | 27.563 → 27.444 | +7,0 → **+6,1 %** [+2 … +10] | +21 / −12 / +12 → +19 / −11 / +10 | erreicht |
| Prediger | 10,0 → 9,2 ± 0,2 | 42/120/15/3 | 24.004 → 24.745 | −7,2 → **−4,7 %** [−9 … −1] | 0 / 0 / −21 → 0 / −2 / −12 | erreicht |
| Dieb | 8,2 → 8,9 ± 0,2 | 70/89/20/1 | 28.119 → 25.986 | +9,1 → **+0,4 %** [−6 … +7] | 0 / +12 / +16 → −7 / +3 / +5 | erreicht |
| Parfumeur | 9,3 → 9,3 ± 0,2 | 48/112/19/1 | 24.288 → 24.582 | −5,9 → **−5,2 %** [−10 … −1] | −2 / −9 / −7 → 0 / −8 / −8 | erreicht |
| Geldleiher | 9,3 → 9,2 ± 0,1 | 0/179/0/1 | 29.103 → 29.735 | +12,7 → **+14,6 %** [+10 … +19] | +5 / +24 / +8 → +8 / +26 / +10 | verfehlt |
| Gardist | 8,4 → 8,4 ± 0,1 | 16/164/0/0 | 25.839 → 25.555 | +0,1 → **−1,4 %** [−6 … +3] | −12 / +14 / −2 → −13 / +10 / −1 | erreicht |

Mittel aller Berufe 25.796 → 25.911 Gulden. In ±10 % liegen 9 Berufe, **sicher** (ganzer Fehlerbereich im Band) 6 statt drei: Alchimist, Wirt, Prediger, Dieb, Parfumeur, Gardist. Von allen 1.800 Partien werden 1.248 nach 8 bis 12 Jahren Bürger (vorher 1.259), 341 früher (349), 195 später (178), 16 nie (14).

- **Prediger:** Das Ablassgeld liegt bei 115 / 318 / 63 Gulden im Jahr (vorher 182 / 474 / 93; Probe 117 / 312 / 63), die teureren Waren gleichen es aus. Greybox und Köln bleiben im Mittel, die Probestadt steigt von −21 auf −12 %. In der Probe lag er bei −1 %; dort war auch der Geldleiher gesenkt, das Mittel aller Berufe also niedriger.
- **Dieb:** +9 → +0,4 %. Vor dem 8. Jahr werden 70 von 180 Bürger (vorher 94).
- **Geldleiher:** kein Wert geändert, +14,6 % und jetzt klar über dem Band. Er wartet auf BA-8.
- **Steinmetz:** kein Wert geändert, trotzdem +1.199 ± 356 Gulden gegen dieselben Startwerte mit den alten Werten (Steinmetz und Dieb dafür mit Datenversion 112 noch einmal gerechnet, die alten Zahlen kamen genau wieder heraus). Er zahlt 26 Gulden im Jahr weniger für Gericht und Ablass, in 20 Jahren rund 500; für den Rest ist keine Ursache gefunden, er kann Zufall sein. Er liegt damit am oberen Rand des Bands.
- **Die übrigen Berufe** verschieben sich um höchstens 2,5 Punkte, das ist Zufall: Die Partien laufen nach der ersten anderen Entscheidung eines Rivalen auseinander.

### Stadtkasse und KI-Häuser (normal geführt, vorher → nachher)

| | Greybox | Köln | Probestadt |
|---|---|---|---|
| Stadtkasse, Mittel aller Jahre | −378 → −368 ± 88 | +4.662 → +4.650 ± 105 | −1.293 → −1.271 ± 81 |
| Reinvermögen je KI-Haus nach 20 Jahren | 60.134 → 60.091 | 58.026 → 57.746 | 58.846 → 58.234 |
| KI-Haus Prediger gegen das Mittel | −24 → −17 % | −2 → −4 % | −39 → −33 % |
| KI-Haus Dieb gegen das Mittel | +47 → +32 % | +25 → +17 % | +56 → +39 % |

Die Stadtkasse bleibt, wie sie war. Bei den KI-Häusern rückt der Dieb auf allen Karten näher an das Mittel. Kein Haus ging bankrott.

### Führungsstile (15 Startwerte, 3 × 15 Partien je Beruf)

| Beruf | wagemutig: Jahre | wagemutig: Abstand | vorsichtig: Jahre | vorsichtig: Abstand |
|---|---|---|---|---|
| Schmied | 10,3 → 10,0 | −13,8 → −7,7 % [−17 … 0] knapp | 10,0 → 9,6 | −8,5 → −3,8 % [−11 … +2] knapp |
| Tischler | 11,1 → 10,5 | −10,5 → −9,7 % [−18 … −2] knapp | 11,3 → 10,8 | −10,8 → −8,5 % [−16 … −1] knapp |
| Steinmetz | 9,9 → 10,0 | +1,1 → +0,7 % [−5 … +4] erreicht | 9,4 → 9,6 | +5,0 → +9,5 % [+6 … +12] knapp |
| Alchimist | 10,7 → 10,8 | −6,7 → −5,0 % [−11 … +1] knapp | 10,3 → 10,4 | −1,8 → −4,6 % [−11 … +2] knapp |
| Wirt | 10,8 → 10,9 | +11,3 → +8,9 % [−1 … +18] knapp | 10,7 → 10,4 | +5,9 → +4,8 % [−4 … +13] knapp |
| Prediger | 10,5 → 9,7 | −9,8 → −9,1 % [−20 … 0] knapp | 10,0 → 9,2 | −4,2 → −4,2 % [−12 … +3] knapp |
| Dieb | 8,3 → 8,7 | +8,6 → −1,0 % [−16 … +19] knapp | 8,1 → 8,1 | +7,0 → +2,1 % [−11 … +18] knapp |
| Parfumeur | 9,6 → 9,6 | −7,6 → −4,9 % [−15 … +3] knapp | 9,6 → 9,3 | −3,1 → −2,8 % [−11 … +4] knapp |
| Geldleiher | 8,9 → 8,7 | +22,8 → +24,2 % [+16 … +35] verfehlt | 10,0 → 9,9 | +11,3 → +9,6 % [+3 … +18] knapp |
| Gardist | 8,6 → 8,6 | +4,6 → +3,7 % [−5 … +17] knapp | 8,4 → 8,6 | −1,0 → −2,2 % [−10 … +8] erreicht |

Mit 15 Startwerten sind diese Zahlen grob (Fehlerbereich oft ±10 Punkte), sie zeigen nur Ausreißer. Wagemutig liegt allein der Geldleiher außerhalb (+24 %), vorsichtig keiner. Jeder Beruf wird in jedem Stil im Mittel nach 8 bis 12 Jahren Bürger.

**Nicht gemessen:** Völker, Startplätze (hängen am Karrentempo, BA-8) und ein wirklich nachlässiger Spieler. Es spielt eine KI, kein Mensch.

## Rivalen sorgen gegen Diebe vor (Datenversion 115, 25.12.2026)

Frage an den Nutzer: „Sollen Rivalen ab etwa 1.000 Gulden Lagerwert vorsorglich eine bessere Tür kaufen? Im Versuch gab es 34 % weniger Raub.“ Antwort, wörtlich: „Anders, Nach einem bestimmten Zufallswert und Schwierigkeitsstufe, ja.“ Bis dahin kaufte ein Rivale die Verstärkte Eichentür (150 Gulden, halbiert die Chance der Diebe) nur, wenn im Vorjahr gestohlen wurde.

**Neue Werte** (Teil `ki.tuervorsorge`, kein alter Wert geändert):

| Wert | Größe | Bedeutung |
|---|---|---|
| `chanceLeicht` / `chanceNormal` / `chanceSchwer` | 0,1 / 0,3 / 0,7 | Chance je Rivale und Jahr, dass er vorsorgt |
| `abLagerwert` | 1.000 | mittlere Schwelle in Gulden. Es zählt nicht das ganze Lager, sondern nur, was eine Bande auf einmal forttragen kann: die zwölf teuersten Stück |
| `streuung` | 0,3 | je Rivale und Jahr liegt die Schwelle zwischen 700 und 1.300 Gulden |

Regel, Zufall und Geldgrenze stehen in `docs/architektur/spiel-ki.md`.

**So ist gemessen:** main `9d663b444` + dieser Branch (die später eingemergten PR #711 bis #713 ändern keinen Wert der `wirtschaft.json`; mit den neuen Kölner Toren aus #712 und dem Kern aus #713 laufen sechs nachgespielte Kölner Partien Jahr für Jahr gleich). `messen tuer 20 <Startwerte>`, „vorher“ mit `--ohne` (ohne den neuen Teil; sechs dieser Partien mit dem Programm von main nachgespielt, Jahr für Jahr gleich). Köln mit 3 und 7 Rivalen, die Greybox mit 3 (mehr passen dort nicht, sie steckt also nur in den Zeilen mit 3 und in „beide“), Leicht, Normal und Schwer, je 20 Jahre: 1.224 Partien je Stand aus 32 Startwerten in Köln und 42 in der Greybox (n × 101). Den Spieler führt die KI mit genau einem Betrieb; er selbst kauft keine Tür auf Vorrat, für ihn ändert sich also nur, was die Rivalen tun. Raub aus Lagern sind Diebstahl der Banden und Einbruch eigener Diebe, samt dem Bargeld aus der Kasse eines Geldleihers, ohne Überfälle auf Karren. Eckige Klammern: 95-%-Bereich (Jackknife über die Startwerte, denn Partien eines Startwerts teilen Stadt und Gegner; jeder Startwert zählt gleich viel). Zum Nachrechnen: `docs/messungen/tuervorsorge-2026-12-25.json`.

### Raub bei den Rivalen: Es kommt darauf an, ob der Spieler selbst einbricht (vorher → nachher)

| Raub aus Lagern je Rivale und Jahr | Spieler bricht nie ein (292 Partien je Stärke und Stand) | Spieler bricht selbst ein (116) | alle Partien (408) |
|---|---|---|---|
| Leicht | 42 → 40, **−6 % [−9 … −2]** | 148 → 146, **−1 % [−3 … 0]** | 76 → 74, **−3 % [−4 … −1]** |
| Normal | 43 → 39, **−10 % [−17 … −2]** | 146 → 145, **0 % [−4 … +4]** | 76 → 73, **−4 % [−7 … 0]** |
| Schwer | 45 → 30, **−35 % [−42 … −27]** | 142 → 134, **−5 % [−10 … −1]** | 76 → 63, **−17 % [−21 … −13]** |
| **alle Stärken** | 44 → 36, **−17 % [−21 … −14]** | 145 → 142, **−2 % [−4 … 0]** | 76 → 70, **−8 % [−10 … −6]** |

„Nie“ sind die zehn Berufe, auch der normal geführte Dieb: Er schickt keine eigenen Leute, heuert aber wie jeder Rivale höchstens einmal im Jahr eine Bande an (ein Drittel dieses Raubs kommt daher, zwei Drittel von den Rivalen untereinander). „Selbst“ ist der Spieler als wagemutiger oder fleißiger Dieb (siehe unten): Dann verschwindet bei den Rivalen gut dreimal so viel.

### Rivalen im Einzelnen, wenn der Spieler nie selbst einbricht (876 Partien je Stand)

| Stärke, Rivalen | Partien je Stand | Raub aus Lagern je Rivale und Jahr | Unterschied | Rivalen mit Tür auf Vorrat | Stadtbetriebe mit Tür, Jahr 20 | Reinvermögen je Rivale, Jahr 20 | Unterschied | Bankrotte (nur zwei Häuser, siehe Befund) |
|---|---|---|---|---|---|---|---|---|
| Leicht, 3 | 196 | 50 → 47 | −6 % [−9 … −2] | 18 % | 23 → 30 % | 52.823 → 52.891 | 0 % [0 … +1] | 4 → 4 von 588 |
| Leicht, 7 | 96 | 30 → 29 | −3 % [−8 … +1] | 15 % | 15 → 22 % | 51.877 → 51.628 | 0 % [−1 … 0] | 7 → 7 von 672 |
| Normal, 3 | 196 | 49 → 45 | −8 % [−16 … +1] | 43 % | 24 → 41 % | 59.214 → 58.985 | 0 % [−1 … 0] | 0 → 0 von 588 |
| Normal, 7 | 96 | 35 → 29 | −16 % [−26 … −5] | 40 % | 17 → 34 % | 58.692 → 58.434 | 0 % [−1 … 0] | 0 → 0 von 672 |
| Schwer, 3 | 196 | 54 → 35 | −35 % [−43 … −25] | 64 % | 26 → 51 % | 64.384 → 64.292 | 0 % [−1 … +1] | 0 → 0 von 588 |
| Schwer, 7 | 96 | 33 → 21 | −35 % [−45 … −23] | 64 % | 17 → 47 % | 62.847 → 62.671 | 0 % [−1 … +1] | 0 → 0 von 672 |
| **Leicht, beide** | 292 | 42 → 40 | **−6 % [−9 … −2]** | 17 % | 20 → 27 % | 53.181 → 53.167 | 0 % [0 … 0] | 11 → 11 von 1.260 |
| **Normal, beide** | 292 | 43 → 39 | **−10 % [−17 … −2]** | 42 % | 22 → 38 % | 59.730 → 59.511 | 0 % [−1 … 0] | 0 → 0 von 1.260 |
| **Schwer, beide** | 292 | 45 → 30 | **−35 % [−42 … −27]** | 64 % | 22 → 50 % | 64.369 → 64.281 | 0 % [−1 … +1] | 0 → 0 von 1.260 |
| **alle Stärken, beide** | 876 | 44 → 36 | **−17 % [−21 … −14]** | 41 % | 21 → 39 % | 59.093 → 58.986 | 0 % [−1 … 0] | 11 → 11 von 3.780 |

### Spieler je Beruf (dieselben 876 Partien, alle Stärken, 3 und 7 Rivalen)

| Beruf des Spielers | Partien je Stand | Zuwachs in 20 Jahren | Unterschied |
|---|---|---|---|
| Schmied | 90 | 24.302 → 24.279 | 0 % [−3 … +3] |
| Tischler | 90 | 23.107 → 23.028 | 0 % [−2 … +2] |
| Steinmetz | 90 | 25.463 → 25.306 | −1 % [−2 … +1] |
| Alchimist | 90 | 22.820 → 23.095 | +1 % [0 … +3] |
| Wirt | 90 | 28.459 → 28.939 | +2 % [−1 … +5] |
| Prediger | 90 | 25.301 → 25.466 | +1 % [−2 … +3] |
| Dieb | 84 | 24.949 → 24.681 | −1 % [−3 … +1] |
| Parfumeur | 84 | 24.104 → 24.116 | 0 % [−7 … +7] |
| Geldleiher | 84 | 27.837 → 28.050 | +1 % [−2 … +3] |
| Gardist | 84 | 26.008 → 25.946 | 0 % [−2 … +1] |
| **alle** | 876 | 24.558 → 24.627 | 0 % [−1 … +1] |

### Der Dieb

Drei Arten zu spielen: „normal geführt“ lebt von den Taschendieben und bricht nie mit eigenen Leuten ein, „wagemutig“ begeht bis zu zwei Taten im Jahr, „fleißig“ schickt jede Nacht alle eigenen Leute in die lohnendsten Lager (so spielt ein Mensch). Einkommen = Gewinn des Verstecks samt verkaufter Beute + Hehler, vor Gericht und Familie.

| Dieb | Stärke | Partien je Stand | Beute aus Einbrüchen im Jahr | Unterschied | Einkommen im Jahr | Unterschied | Zuwachs in 20 Jahren | Unterschied |
|---|---|---|---|---|---|---|---|---|
| Dieb normal geführt | alle | 84 | keine | – | 2.483 → 2.472 | **0 % [−1 … 0]** | 24.949 → 24.681 | −1 % [−3 … +1] |
| Dieb wagemutig | Leicht | 58 | 457 → 447 | −2 % [−5 … +1] | 2.845 → 2.839 | 0 % [−1 … 0] | 24.829 → 24.760 | 0 % [−2 … +2] |
| Dieb wagemutig | Normal | 58 | 420 → 419 | 0 % [−6 … +6] | 2.828 → 2.809 | −1 % [−2 … 0] | 24.058 → 24.013 | 0 % [−3 … +3] |
| Dieb wagemutig | Schwer | 58 | 412 → 390 | −5 % [−10 … −1] | 2.800 → 2.790 | 0 % [−1 … 0] | 24.013 → 24.404 | +2 % [−1 … +5] |
| Dieb wagemutig | alle | 174 | 430 → 419 | **−3 % [−5 … 0]** | 2.824 → 2.813 | **0 % [−1 … 0]** | 24.300 → 24.392 | 0 % [−1 … +2] |
| Dieb fleißig | Leicht | 58 | 598 → 600 | 0 % [−1 … +2] | 2.764 → 2.766 | 0 % [0 … 0] | 22.419 → 22.555 | +1 % [0 … +2] |
| Dieb fleißig | Normal | 58 | 574 → 568 | −1 % [−6 … +5] | 2.703 → 2.699 | 0 % [−1 … +1] | 23.496 → 22.879 | −3 % [−7 … +2] |
| Dieb fleißig | Schwer | 58 | 537 → 511 | −5 % [−11 … +2] | 2.687 → 2.658 | −1 % [−2 … 0] | 23.550 → 23.428 | −1 % [−5 … +4] |
| Dieb fleißig | alle | 174 | 569 → 560 | **−2 % [−4 … +1]** | 2.718 → 2.708 | **0 % [−1 … 0]** | 23.155 → 22.954 | −1 % [−3 … +1] |

**Befund**

- **Raub, wenn der Spieler nie selbst einbricht:** Aus den Lagern der Rivalen verschwindet auf Leicht 6 % weniger, auf Normal 10 %, auf Schwer 35 %. Mit 3 und mit 7 Rivalen ist kein Unterschied in der Wirkung messbar. Auf Schwer wirkt es viel stärker: Die Chance ist gut doppelt so hoch wie auf Normal, und die Rivalen haben früher Geld übrig (in den ersten fünf Jahren 292 Türen auf Vorrat, auf Normal 65, auf Leicht 11, je 292 Partien).
- **Raub, wenn der Spieler selbst einbricht:** Dann sinkt er kaum, nur auf Schwer messbar (−5 % [−10 … −1]). Nach dem ersten Raub kaufen die Rivalen die Tür ohnehin, und der Dieb findet weiter Lager ohne Tür.
- **Wie oft:** Bricht der Spieler nie ein, kauft in 20 Jahren auf Leicht etwa jeder sechste Rivale mindestens eine Tür auf Vorrat (17 %), auf Normal zwei von fünf (42 %), auf Schwer zwei von drei (64 %). Bricht er selbst ein, sind es 9, 18 und 35 %, weil viele Rivalen die Tür dann schon nach einem Raub haben.
- **Vermögen der Rivalen:** kein Unterschied messbar (59.093 → 58.986 Gulden, −0,2 % [−0,5 … +0,2]).
- **Bankrott:** Dazu sagt die Messung nichts. Es gab 11 Fälle vorher wie nachher, sie betreffen aber nur 2 verschiedene Häuser (beide in Köln auf Leicht, eines davon in 10 Partien desselben Startwerts); mit einbrechendem Spieler kommen 3 Häuser mit je einem Fall dazu.
- **Berufe des Spielers:** In keinem ist ein Unterschied messbar, alle zusammen +0,3 % [−0,7 … +1,2]. Jeder einzelne Bereich schließt null ein, der weiteste (Parfumeur) reicht von −7 bis +7 %.
- **Ausweichen auf den Spieler:** nicht messbar. Aus seinem Lager verschwinden 23 → 23 Gulden im Jahr (−2 % [−8 … +4]), obwohl er selbst keine Tür auf Vorrat kauft.
- **Dieb:** Beim Zuwachs in 20 Jahren ist in keiner Spielart ein Unterschied messbar. Das Einkommen im Jahr sinkt um knapp ein halbes Prozent: normal geführt −0,5 % [−0,8 … −0,1], wagemutig −0,4 % [−0,7 … −0,1], fleißig −0,4 % [−0,9 … +0,2]. Der ungünstigste Rand aller Bereiche liegt bei −2,4 %, die Grenze des Auftrags bei 10 %; die Chancen mussten nicht gesenkt werden. Die Beute aus Einbrüchen ist nur auf Schwer kleiner: wagemutig 412 → 390 Gulden im Jahr (−5 % [−10 … −1]), fleißig 537 → 511 (−5 % [−11 … +2], also nicht sicher).
- **Warum der fleißige Dieb so wenig merkt:** Rund 86 % seiner Einnahmen bringen die Taschendiebe, und schon vorher hatten 42 % seiner Ziele eine Tür (jetzt 45 %).
- **Jahre bis Bürger** (Ziel 8 bis 12): kein Unterschied messbar. Alle zehn Berufe im Mittel 9,75 → 9,75, Dieb wagemutig 8,64 → 8,69, fleißig 8,71 → 8,67. Die Ziele aus „Balancing 5“ gelten weiter.
- **Gegenprobe zum Versuch:** Sorgt jeder Rivale immer vor (Chance 100 %, Schwelle genau 1.000 Gulden; Greybox, Normal, Spieler bricht nie ein, 80 Partien je Stand), sinkt der Raub um 21 % [33 … 6]. Der Versuch, auf den sich die Frage bezog, nannte 34 % ohne Fehlerbereich.

**Nicht gemessen:** vorsichtige oder wagemutige Rivalen, andere Völker, mehr als 20 Jahre. Es spielt eine KI, kein Mensch.

## Neuer Heumarkt in Köln: Fahrtdauer und Vermögen (Datenversion 117, 26.12.2026)

Gemessen auf main 47c036ced + dieser PR (Stand f6852f32b), Köln, 20 Jahre, je Fall 48 Partien (Startwerte 101 bis 4.848 in Schritten von 101). In eckigen Klammern steht der 95-%-Bereich.

Nach dieser Messung hat eine Prüfung Wegebau (jede Fahrt zählt auf dem Weg, den es gab) und Wartezeiten berichtigt. Ein kleiner Vergleich davor und danach (Stand 4866817ac gegen c484940c1, je 6 Partien, Normal, 7 Rivalen, automatisch) zeigt keine deutliche Verschiebung: Rundfahrt der Stadtkarren in den Jahren 16–20 134,4 gegen 133,1 Minuten, Vermögen der Rivalen nach 20 Jahren 56.700 gegen 57.600. Die Tabellen gelten für den Stand davor.

**Zwei Zählweisen**

- **Plan:** Jede Rundfahrt der Karren aus der Stadt gegen dieselbe Rundfahrt vom selben Hof auf der alten Karte, mit Warten auf andere, ohne Standzeit und Stadttor. Soll: höchstens +10 %.
- **Ganzes Spiel:** Mittlere Rundfahrt aller Stadtkarren der Rivalen auf der alten gegen die neue Karte. Hier zählt auch, dass die Betriebe jetzt woanders stehen.

**Zählweise des Plans**

| Rivalen | Schwierigkeit | Fall | Jahre 1–5 | Jahre 16–20 |
|---|---|---|---|---|
| 7 | Normal | alle automatisch | −2,3 % | +9,7 % [+6,0 … +14,0] |
| 7 | Normal | ein Haus selbst gefahren | −1,9 % | **+10,5 %** [+6,4 … +14,5] |
| 7 | Schwer | alle automatisch | −2,3 % | +9,7 % [+5,8 … +14,2] |
| 7 | Schwer | ein Haus selbst gefahren | −1,7 % | **+10,4 %** [+6,4 … +14,4] |
| 3 | Normal | automatisch / selbst | −4,6 / −3,4 % | +2,2 / +3,5 % |
| 3 | Schwer | automatisch / selbst | −4,8 / −3,6 % | +3,5 / +4,6 % |

**Ganzes Spiel, Schritt für Schritt** (Normal, 7 Rivalen, automatisch; Minuten je Rundfahrt, Vermögen der Rivalen nach 20 Jahren)

| Schritt | Jahre 1–5 | Jahre 16–20 | Jahre 1–20 | Vermögen |
|---|---|---|---|---|
| alte Karte | 236 | 109 | 150 | 57.400 |
| alle Karren 10 % schneller | −20 | −10 | −13 | +2.100 [+800 … +3.400] |
| Betriebe stehen weiter weg | +23 | +25 | +23 | −3.700 [−5.700 … −1.800] |
| längerer Weg am Platz | +11 | +8 | +13 | −2.900 [−4.000 … −1.700] |
| Warten | +7 | +12 | +11 | −1.250 [−2.400 … −80] |
| neuer Heumarkt | 257 | 144 | 184 | 51.600 |

**Befund**

- **Vermögen der Rivalen:** bei 7 Rivalen auf Normal −5.800 Gulden (−10 %) [−8.000 … −3.500], auf Schwer −3.400 (−5 %) [−6.000 … −700]. Bei 3 Rivalen ist kein Unterschied belegt. Bürger werden sie auf Normal im Mittel 0,3 Jahre später (8,9 → 9,2, Ziel 8 bis 12).
- **Spieler:** kein Unterschied im Vermögen belegt. In der Messung wird er auch auf der alten Karte nie Bürger; über sein Bürgerjahr sagt sie also nichts.
- **Woran sie warten:** an den engen Straßen, nicht an den Halten. Jahre 16–20: Der Malzbüchel ist 59 % des Tages belegt, der vollste Halt 17 %. Eine Rundfahrt eines Großen Pferdekarrens belegt die enge Straße rund eine Stunde, den Halt 26 Minuten. Pferdewagen warten daheim im Mittel 81 Minuten, jeder zehnte über 214. Ankünfte ballen sich nur kurz um 4 Uhr, sonst verteilen sie sich über den Tag.
- **Gegenprobe:** Das Warten einzeln abgeschaltet (Zählweise des Plans, Jahre 16–20): ohne Halt +10,6 %, ohne Ring +6,3 %, ohne enge Straßen +3,8 %, ohne alles +0,1 %.
- **Warum weiter weg:** An jeder engen Straße hat nur noch ein Betrieb Platz, am Rand des Platzes fielen Bauplätze weg. Betriebe mit höchstens 100 Minuten Rundweg zum Heumarkt (Handkarren): 2,1 → 0,4 je Partie.
- **Abhilfen, probeweise gerechnet, nicht eingebaut:** Kein Gegenverkehr-Warten im Malzbüchel: +3,9 % nach Plan, Vermögen +1.600 [+300 … +2.800]. Karren weichen zum anderen Markt aus, wenn sie so früher daheim sind: +7,5 %, Vermögen +800 [+40 … +1.500].

**Nicht gemessen:** andere Städte mit dem neuen Karrentempo (dort ändern sich nur die 10 % Tempo), mehr als 20 Jahre, ein Mensch als Spieler.

### Abstand zwischen Wagen vom selben Hof (28.12.2026)

Gemessen auf main 55f424f1d + dieser PR: Köln, fünf Höfe, ein bis drei Wagen derselben Art, alle zur selben Minute zum Heumarkt geschickt, 20 Minuten Halt, sonst leere Straßen. Zusätzliche Minuten gegenüber der Buchung ohne den Abstand, im Mittel je Fahrt; der Anteil zählt vom Auftrag bis zur Ankunft bzw. Heimkehr, das Warten daheim eingeschlossen.

| Karrenart | Wagen | Ankunft | Heimkehr | größte Verspätung daheim |
|---|---|---|---|---|
| alle | 1 | 0 | 0 | 0 |
| Handkarren | 2 | +6,0 (5,0 %) | +6,0 (2,5 %) | 17 |
| Handkarren | 3 | +7,3 (4,9 %) | +11,7 (4,4 %) | 43 |
| Pferdekarren | 2 | +2,2 (0,8 %) | +2,2 (0,4 %) | 11 |
| Pferdekarren | 3 | +2,3 (0,8 %) | +2,3 (0,4 %) | 11 |
| Großer Pferdekarren | 2 | +2,2 (1,4 %) | +2,2 (0,6 %) | 9 |
| Großer Pferdekarren | 3 | +3,9 (2,4 %) | +2,5 (0,7 %) | 9 |

**Verschiedene Karrenarten.** Gemessen auf main 374ea8a33 + dieser PR: zwei Karren desselben Betriebs, sonst wie oben. Hinter einem kleineren Karren darf der Abstand den zweiten höchstens 15 Minuten aufhalten (bei Abfahrt, Ankunft, Abfahrt am Halt und Heimkehr), hinter einem größeren gilt er ohne Grenze; Vergleich ist die Buchung ohne Abstand zwischen verschiedenen Arten. Zeiten in Spielminuten, Ankunft und Heimkehr im Mittel über beide Karren. Überdeckung im Grundriss, der schnellere Wagen alle 5 cm geprüft.

| Karrenarten (der erste, der zweite) | Ankunft | Heimkehr | längste Verspätung des zweiten | größte Überdeckung | längste Dauer je Rundfahrt | an Höfen |
|---|---|---|---|---|---|---|
| Handkarren, Pferdekarren | +1,2 (0,6 %) | +1,2 (0,3 %) | 6 | 2,0 m | 9 | 3 von 5 |
| Handkarren, Großer Pferdekarren | +5,6 (3,8 %) | +5,6 (1,9 %) | 15 | 0,9 m | 7 | 2 von 5 |
| Pferdekarren, Handkarren | +8,9 (4,6 %) | +7,3 (1,9 %) | 57 | keine | – | 0 von 5 |
| Pferdekarren, Großer Pferdekarren | −1,0 (−0,4 %) | +1,1 (0,2 %) | 11 | 2,4 m | 38 | 4 von 5 |
| Großer Pferdekarren, Handkarren | +2,1 (1,6 %) | +2,1 (0,8 %) | 8 | keine | – | 0 von 5 |
| Großer Pferdekarren, Pferdekarren | +3,2 (1,4 %) | +4,6 (1,0 %) | 37 | keine | – | 0 von 5 |

- **Ohne die Grenze von 15 Minuten** käme der Große hinter dem Pferdekarren im Mittel 120 / 135 Minuten später an / heim (höchstens 216), dann ohne Überdeckung. Fährt der Handkarren zuerst, reicht der gerechnete Bereich an den Ecken auch ohne Grenze nicht ganz.
- **Vergleich mit main:** An denselben fünf Hoflagen überdeckt sich auf main (374ea8a33, alter Platz) nur eine Paarung: Pferdekarren und Großer im Norden im Gegenverkehr kurz vor dem Platz, 0,5 m tief, rund 6 Minuten. Dort hält das Bild den hinteren Wagen zurück, auch wenn er im Kern schon weiter ist; am neuen Platz folgt das Bild der Buchung. Für die drei Paarungen hinter einem kleineren Karren ist der neue Stand damit schlechter als main, für die übrigen gleich (null). Gerechnet ohne Godot mit den Fahrregeln des Bildes (`Karrenspiel`), ohne die Manöver am Stellplatz und auf den dort kürzeren Wegen (21 bis 99 m).
- **Geprüft ist** nur diese Lage (`HofabstandTests`): zwei Karren, zugleich beauftragt, 20 Minuten Halt, fünf Höfe in Köln. Der Test hält Tiefe und Dauer als Obergrenze fest.
- **Rechenzeit je Suche** (NAS, Hof Schänke, drei Karren derselben Art vom selben Hof schon unterwegs): Handkarren 4,4 → 1,2 ms, Pferdekarren 4,5 → 1,9 ms, Großer 5,8 → 1,8 ms, seit zeitlich getrennte Fahrten zuerst aussortiert werden. Die Buchungen blieben in allen neun Messfällen gleich. Mit einem Karren anderer Art 0,4 bis 8,2 ms; hinter einem kleineren läuft die Suche zweimal.
- **Warum der Handkarren am meisten wartet:** Der zweite durfte genau dann in die Zufahrt, wenn der erste herauskam. An der Ecke passen beide nicht aneinander vorbei, und bei 0,87 m je Minute dauert es rund 13 Minuten, bis der erste durch ist.
- **Nicht gemessen:** die Wirkung auf Vermögen und Tagesablauf in einer ganzen Partie.

## Bausystem „nur Bauplätze“ (Datenversion 119, 29.12.2026)

| Wert in `zeilen` | bis 118 | ab 119 | Wirkung |
|---|---|---|---|
| `anteilFuellhaus` | nicht vorhanden | 0,75 | Anteil der freien Plätze (ohne Haushalt, Wohnhaus, Betrieb), die am Partiebeginn ein Füllhaus tragen |
| `lueckeMindestJahre` / `lueckeHoechstJahre` | 2 / 4 | 1 / 2 | Frist, nach der in einer Lücke wieder ein Füllhaus steht |

Spieler und KI dürfen jetzt auf Füllhäusern bauen und zahlen dafür das Abriss-Geld einer Kulisse. Die Zahl der Haushalte und der Fußverkehr der Wege kommen weiter aus der Belegung der Karte, nicht aus dem Los. Entscheidungen: `docs/bereiche/kern.md`.

**Messung gegen main steht noch aus** (Vermögen, Jahre bis zum Bürger, Berufe, KI-Neubauten; main 83a482980 gegen diesen PR).
