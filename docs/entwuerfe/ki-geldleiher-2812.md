# Warum Computer-Häuser als Geldleiher zurückbleiben – eine Seite für dich (28.12.2026)

**Es wurde nur gemessen. Am Spiel ist nichts geändert, du entscheidest.**

**Wie schlimm ist es?** Ein Computer-Haus, das als Geldleiher beginnt, besitzt nach 20 Jahren rund 32.800 Gulden. Die anderen neun Berufe kommen im Mittel auf 63.800. Das ist auf allen drei Karten so.

**Woran liegt es?** Nicht an seiner Geldstube: Im zehnten Jahr ist er sogar noch etwas reicher als die anderen. Dann kaufen die anderen neue Betriebe dazu, und er bleibt stehen.

- **Fast alle anderen pachten als Bürger, etwa im 8. oder 9. Jahr, eine Grube, einen Wald oder einen Hof** zu ihrem Handwerk. Das kostet keinen Kaufpreis und bringt bald rund 1.500 Gulden im Jahr. Zum Geldleiher gehört nichts dergleichen.
- **Ein zweites Handwerk dürfen Computer-Häuser erst als Patrizier lernen.** So wurde es am 14.10.2026 festgelegt. Patrizier wird er aber erst im 18. Jahr, die anderen im 14. Er ist also arm, weil er warten muss, und muss warten, weil er arm ist.
- **In der Zwischenzeit baut er eine zweite Geldstube.** Sie nimmt der ersten Kunden weg. Im Mittel bringt sie nichts: Im großen Köln lohnt sie sich, in der Probestadt schadet sie.

**Die Gegenprobe ist eindeutig.** Darf er das zweite Handwerk schon als Bürger lernen, besitzt er am Ende 60.700 statt 32.800 Gulden. Nimmt man umgekehrt den anderen Pacht und Hof weg, fallen die meisten auf 26.000 bis 45.000, also in seine Nähe.

| Vorschlag | Geldleiher gegen den Schnitt (heute −49 %) | Die anderen Berufe | Aufwand |
|---|---|---|---|
| **A: Nur der Geldleiher lernt das zweite Handwerk schon als Bürger** | **−5 %** | kaum verändert, Rivalen im selben Spiel etwa 3 % ärmer; 4 von 10 Berufen im Ziel | klein |
| B: Alle Computer-Häuser lernen es schon als Bürger | −16 % | 7 von 10 Berufen im Ziel (heute 3), aber alle Rivalen zusammen 17 % reicher | klein, danach neu abstimmen |
| C: wie A, dazu rechnet er zweite Stuben richtig und nimmt gespartes Geld aus der Truhe, wenn er etwas vorhat | −2 % | wie bei A | etwa ein Tag |

**Dein Ziel für alle Berufe ist damit noch nicht erreicht.** Höchstens 10 % Abstand haben heute 3 von 10 Berufen, mit A 4, mit B 7. Bis 10.000 Gulden brauchen Tischler (12,9 Jahre), Alchimist und Wirt (je 12,4) etwas zu lange; der Geldleiher liegt heute wie danach zwischen 8 und 12.

Jede Regel wäre auf allen Karten dieselbe. Mit A landet der Geldleiher aber auf jeder einzelnen Karte knapp neben dem Ziel: Greybox −13 %, Köln +13 %, Probestadt −14 %. Für den Spieler (gemessen mit einem Betrieb) ist im Mittel kein Nachteil gesichert.

**Wenn sich anderes ändert:** Mit 10 % schnelleren Karren wirkt A genauso gut. Sinkt die Wechselgebühr auf 0,75 %, fällt der Geldleiher ohne Hilfe auf −64 % und kommt mit A nur auf −19 %. A lohnt dann erst recht, reicht aber nicht mehr ganz.

**Fragen an dich**

| Frage | Empfehlung |
|---|---|
| 1. Darf ein Computer-Haus, das nur das Geldgeschäft kann, das zweite Handwerk schon als Bürger lernen? | **Ja** (Vorschlag A). Fast die ganze Wirkung mit der kleinsten Änderung. |
| 2. Soll das gleich für alle Computer-Häuser gelten? | **Noch nicht.** Es bringt die Berufe viel näher zusammen, macht aber alle Rivalen stärker, und fast jedes Haus hätte früh zwei Handwerke. Lieber als eigener Schritt. |
| 3. Wechselgebühr auf 0,75 % senken, falls die Karren 10 % schneller werden? | **Nein, dann bei 0,82 % lassen.** Dafür spricht vor allem das Computer-Haus: mit A −9 % statt −21 %. Der Spieler als Geldleiher passt so oder so: +6 % ohne Senkung (möglich sind −1 bis +13 %), −7 % mit. **Vorbehalt:** nur normal geführt gemessen; wagemutig lag er zuletzt bei +22 %. |

---

# Messung im Einzelnen

## 1. So ist gemessen

- **Gemessen auf main `2af19b2f344d26068559a9479d385d7e685bfe1b`, Datenversion 116.** Kein Code, kein Wert geändert; alles lief in Kopien außerhalb des Repositorys. 17.610 Partien zu 20 Spieljahren, Greybox, Köln, Probestadt, Stärke „Normal“, Härte „überliefert“. In diesen Partien sind alle Rivalen „ausgewogen“ geführt.
- **Wie im Spiel gewürfelt** („gelost“): 60 Startwerte je Karte (101, 202 … 6060), je Startwert zehn Partien, der Spieler reihum mit jedem Beruf und einem Betrieb. Es spielen meist 3 (Greybox), 7 (Köln) und 2 (Probestadt) Rivalen. Dieselben Häuser kommen je Startwert mehrfach vor.
- **Gepaart** („festgelegt“): Dieselben 60 Startwerte je Karte, aber das erste Computer-Haus beginnt nacheinander mit jedem der zehn Berufe (Vorgabe „Erweitert“ des Startmenüs), der Spieler mit einem anderen, reihum. So steht jeder Beruf 180-mal am selben Platz. Alle Gegenproben und Vorschläge sind so gemessen, mit denselben Startwerten.
- **Zuwachs** = Reinvermögen nach 20 Jahren − 4.000. **Abstand** = Zuwachs ÷ Mittel aller zehn Berufe derselben Karte − 1, „alle“ ist das einfache Mittel der drei Karten. Das Mittel enthält den Geldleiher selbst. Eckige Klammern: 95-%-Bereich (Bootstrap über die Startwerte, zusammen für die drei Karten gezogen). ± ist der Standardfehler der gepaarten Differenz.
- **Jahre bis 10.000**: erstes Jahresende mit mindestens 10.000 Gulden Reinvermögen, nur wer es erreicht. **Stand Bürger**: erstes Jahresende in diesem Stand; er kommt oft früher, weil die Schwelle im Jahr erreicht wird und Gebühr und Löhne danach wieder darunter führen.
- **Kontrolle:** Die Kopie mit den Schaltern der Gegenproben rechnet ohne Schalter Zeichen für Zeichen wie main (180 Partien, alle Häuser, Betriebe und Meldungen).

## 2. Ausgangslage

| Startberuf | gelost: Häuser | Abstand | Greybox / Köln / Probestadt | festgelegt: Reinvermögen | Abstand | Jahre bis 10.000 | Stand Bürger |
|---|---|---|---|---|---|---|---|
| Schmied | 753 | +14 % | +24 / +10 / +9 | 69.833 | +16 % [+11 … +21] | 10,5 | 8,6 |
| Tischler | 775 | −26 % | −22 / −28 / −28 | 47.585 | −23 % [−27 … −20] | 12,9 | 9,7 |
| Steinmetz | 693 | +25 % | +38 / +16 / +22 | 73.878 | +23 % [+20 … +26] | 10,8 | 8,2 |
| Alchimist | 774 | −1 % | −6 / −10 / +14 | 60.553 | 0 % [−4 … +3] | 12,4 | 8,8 |
| Wirt | 927 | +6 % | 0 / −12 / +29 | 62.827 | +4 % [−2 … +9] | 12,4 | 9,2 |
| Prediger | 682 | −19 % | −19 / −4 / −35 | 51.523 | −16 % [−20 … −13] | 10,4 | 8,2 |
| Dieb | 646 | +33 % | +35 / +20 / +44 | 76.200 | +27 % [+18 … +37] | 11,4 | 6,4 |
| Parfumeur | 630 | −2 % | −11 / +11 / −8 | 62.451 | +3 % [−1 … +7] | 12,0 | 8,3 |
| Gardist | 651 | +17 % | +8 / +29 / +15 | 69.238 | +15 % [+9 … +22] | 9,5 | 7,0 |
| **Geldleiher** | 669 | **−47 % [−49 … −43]** | −47 / −31 / −62 | **32.823** | **−49 % [−52 … −46]** | 9,3 | 7,9 |

- Der Befund des Kerns (−43 % auf der Greybox) ist bestätigt, auf allen drei Karten. Die Zahlen unterscheiden sich nur durch die Rechenart: Teilt man wie dort das Reinvermögen ohne Abzug der 4.000 durch das Mittel aller Computer-Häuser, ergeben dieselben Rohdaten −43 / −28 / −59 %. Kein Bankrott in der ganzen Messung.
- **Auch ohne den Geldleiher liegen die Computer-Häuser weit auseinander:** nur 3 von 10 Berufen in ±10 % (Alchimist, Parfumeur, Wirt). Auf den einzelnen Karten sind es 3 / 2 / 2 (Greybox / Köln / Probestadt). Das behebt kein Vorschlag für den Geldleiher allein.
- **8 bis 12 Jahre:** Bis 10.000 Gulden brauchen Tischler (12,9), Alchimist und Wirt (je 12,4) etwas zu lange; der Geldleiher ist mit 9,3 Jahren im Ziel. Zählt man stattdessen den Stand Bürger, sind Dieb (6,4), Gardist (7,0) und knapp der Geldleiher (7,9) zu früh.

## 3. Der Unterschied zum geführten Betrieb

„Geführt“ heißt: Der Spieler hat genau einen Betrieb, die Regeln der KI führen ihn, er kauft nichts dazu.

| Gulden im Jahr, Mittel über 20 Jahre | geführt: Geldleiher | geführt: neun andere | Computer-Haus: Geldleiher | Computer-Haus: neun andere |
|---|---|---|---|---|
| Umsatz | 3.364 | 6.228 | 4.738 | 12.390 |
| davon Wechselgebühr | 2.831 | – | 3.777 | 0 |
| davon Zinsen der Stadtkunden | 533 | – | 653 | 0 |
| davon Zinsen von Häusern | 0 | – | 0 | 0 |
| Zutaten | 0 | −2.875 | −21 | −4.513 |
| Personal und Handgeld | −666 | −759 | −976 | −1.505 |
| Unterhalt und Pacht | −95 | −94 | −226 | −578 |
| Steuer | −153 | −236 | −214 | −476 |
| Schaden (beim Geldleiher vor allem Ausfälle) | −169 | −27 | −224 | −141 |
| Investitionen (Betriebe, Ausbau, Karren, Wohnhaus …) | −584 | −719 | −1.328 | −2.118 |
| Gebühren für den Stand | −173 | −167 | −162 | −337 |
| Ämter | +84 | +67 | +52 | +54 |
| Gericht und Strafen | −104 | −124 | −143 | −162 |
| Diebstahl aus der Kasse | −8 | 0 | −10 | 0 |
| **Reinvermögen nach 20 Jahren** | **33.039** | **29.752** | **32.823** | **63.788** |

**Das Wichtigste steht in der letzten Zeile:** Die anderen Berufe verdoppeln ihr Vermögen, wenn sie Betriebe dazukaufen dürfen. Der Geldleiher hat davon nichts, obwohl er am Ende fast vier Betriebe besitzt.

| Reinvermögen im Jahr | 5 | 8 | 10 | 12 | 15 | 18 | 20 |
|---|---|---|---|---|---|---|---|
| geführt, Geldleiher | 5.651 | 9.188 | 11.966 | 14.503 | 17.298 | 25.561 | 33.039 |
| Computer-Haus, Geldleiher | 5.370 | 9.105 | 11.007 | 9.884 | 13.269 | 22.753 | 32.823 |
| Computer-Haus, neun andere | 5.952 | 7.687 | 8.525 | 12.439 | 26.205 | 47.239 | 63.788 |

### Zeitpunkt der Entscheidungen (Jahr im Mittel, nur wer es schafft)

| | Geldleiher | neun andere |
|---|---|---|
| Stand Bürger | 7,9 | 8,3 |
| **zweiter Betrieb** | **12,2** | **8,6** |
| dritter Betrieb | 16,7 | 10,5 |
| Werkstatt Stufe 2 | 12,5 | 10,9 |
| **Patrizier** | **17,7** (90 % der Häuser) | **14,0** (98 %) |
| zweites Handwerk | 17,9 | 14,5 |
| Edler | nie | 18,7 (53 %) |

### Woher der Betriebsgewinn kommt (Gulden je Haus in 20 Jahren)

| | erster Betrieb | weitere eigene in der Stadt | eigenes Umland | zweites Handwerk | Summe |
|---|---|---|---|---|---|
| neun andere | 50.729 | 18.402 | 20.039 | 13.956 | 103.126 |
| Geldleiher | 44.381 | 18.911 | **0** | **2.493** | 65.785 |
| Unterschied | −6.348 | +509 | **−20.039** | **−11.463** | −37.341 |

Rund 54 % der Lücke im Gewinn sind das fehlende Umland, 31 % das späte zweite Handwerk, 17 % der schwächere erste Betrieb. Die Ausfälle der Kasse stehen nicht in dieser Tabelle; sie kosten weitere 4.080 Gulden.

### Die übrigen Verdächtigen

| Verdacht | Befund |
|---|---|
| Personal | Plätze zu 98 % besetzt, wie bei allen. Nicht die Ursache. |
| Stillstand | 0,0 % in seinen Geldstuben (mit den Werkstätten seines späten zweiten Handwerks 0,5 %), 12 bis 20 % in den Stadtbetrieben der Häuser mit Ware. Er steht besser da. |
| Ämter, Strafen, Bankrott | Ämter 52 statt 54, Gericht 143 statt 162 Gulden im Jahr, kein Bankrott. Nicht die Ursache. |
| Wohnhaus | Bis Jahr 10 gleich weit. Danach kleiner, weil er später aufsteigt: Folge, nicht Ursache (Hauswert am Ende 5.978 statt 15.703). |
| Ausbau | Stufe 2 anderthalb Jahre später; Folge der fehlenden Einnahmen. |
| Geld liegt fest in der Kasse | Nach 10 Jahren 3.842, nach 20 Jahren 16.239 Gulden. Es verdient etwas (12 % Zins, davon ab Steuer und im Mittel 6 % Ausfall). Allein nicht die Ursache, siehe Gegenproben. |

## 4. Gegenproben

Jede Zeile: 180 Partien (60 Startwerte × 3 Karten), der Geldleiher am selben Platz wie in der Ausgangslage. In der letzten Zeile (alle zehn Berufe, 1.800 Partien) stehen die anderen.

| Eine Regel geändert | Reinvermögen gegen heute | Greybox / Köln / Probestadt | Abstand | Patrizier | Was es zeigt |
|---|---|---|---|---|---|
| **Zweites Handwerk schon als Bürger** | **+27.845 ± 909** | +21.888 / +33.291 / +28.357 | −5 % | 14,5 | Die Sperre bis zum Patrizier ist die Ursache. |
| Keine zweite Geldstube | −559 ± 760 | +593 ± 1.326 / −5.861 ± 1.088 / +3.591 ± 996 | −50 % | 15,7 | Die zweite Stube bringt im Mittel nichts: Ohne sie verdient die erste 51.143 statt 44.381. In Köln (großer Markt) lohnt sie, in der Probestadt schadet sie, auf der Greybox ist nichts gesichert. |
| Ertrag weiterer Stuben richtig geschätzt | +2.345 ± 311 | +3.348 / 0 / +3.687 | −45 % | 17,5 | Die KI erwartet von einer neuen Stube im Mittel 1.772 Gulden im Jahr. Die zweite Stube brachte in den ersten drei Folgejahren 675, 763 und 1.210. |
| Kasse wartet, wenn etwas zu kaufen ist | −1.682 ± 537 | −6.484 / +6.975 / −5.536 | −52 % | 18,1 | Mehr Bargeld hilft allein nicht: Es fließt früher in zweite Stuben. |
| … und keine zweite Geldstube | −1.090 ± 789 | +170 / −6.469 / +3.028 | −51 % | 15,7 | Auch dann fehlt etwas, wofür er es ausgeben darf. |
| Kasse bleibt leer | −5.858 ± 722 | −10.849 / +2.600 / −9.323 | −59 % | 18,1 | Die Kasse verdient Geld. |
| **Umgekehrt: Niemand pachtet das Umland des Startberufs** | Geldleiher +733 ± 499; Schmied −34.714, Steinmetz −28.546, Parfumeur −26.879, Prediger −25.108, Alchimist −23.898, Wirt −20.111, Gardist −16.291, Tischler −15.430; Dieb −3.002 | | Mittel aller 60.691 → 41.366 | | Ohne Umland landen sieben der neun anderen bei 26.400 bis 45.300 (Geldleiher 33.557). Nur Gardist (52.947) und Dieb (73.198) bleiben oben. |

**Warum fällt der Dieb nicht zurück, obwohl er auch kein Umland hat?** Seine weiteren Verstecke bringen vollen Ertrag (zweites und drittes ab dem zweiten Jahr 1.000 bis 3.600 Gulden im Jahr) und kommen schon im 8. bis 11. Jahr. Beim Geldleiher teilen sich alle Schreiber der Stadt dieselbe Wechselgebühr (`wechsel.bedarfSchreiber` × Größe der Stadt), eine neue Stube beginnt mit halber Kundschaft (`kundschaft.start` 0,5), und ihre Kasse will gefüllt sein.

**Wo es im Code steht:** `KiRivale.DarfBerufLernen` (`IstReich`: erst Patrizier), `KiRivale.Expansionskandidaten` (Schätzung über `Bankwesen.WertJeMinute(stufe)` ohne Deckel und ohne Kundschaft), `KiRivale.Bankpolitik` (füllt die Kasse, bis 3.000 Gulden Bargeld bleiben).

## 5. Vorschläge

Je 1.800 Partien mit allen zehn Berufen. Änderung des Reinvermögens gepaart.

| Beruf | heute: Abstand | A: Änderung | A: Abstand | B: Änderung | B: Abstand | C: Änderung | C: Abstand |
|---|---|---|---|---|---|---|---|
| **Geldleiher** | −49 % | **+27.845 ± 909** | **−5 % [−9 … 0]** | +26.694 ± 1.141 | −16 % [−20 … −12] | +29.567 ± 892 | −2 % [−7 … +3] |
| Schmied | +16 % | −66 ± 497 | +11 % | +2.505 ± 1.042 | +3 % | +352 ± 525 | +11 % |
| Tischler | −23 % | −98 ± 402 | −27 % | +12.568 ± 1.105 | −15 % | +51 ± 392 | −27 % |
| Steinmetz | +23 % | −683 ± 491 | +17 % | +5.291 ± 1.228 | +14 % | −721 ± 524 | +16 % |
| Alchimist | 0 % | −502 ± 464 | −6 % | +10.616 ± 1.361 | +2 % | −543 ± 457 | −6 % |
| Wirt | +4 % | −252 ± 462 | −1 % | +6.663 ± 1.182 | −1 % | −234 ± 415 | −1 % |
| Prediger | −16 % | −41 ± 497 | −20 % | +18.628 ± 1.072 | 0 % | −177 ± 469 | −21 % |
| Dieb | +27 % | +52 ± 375 | +22 % | −3.259 ± 1.549 | +4 % | −131 ± 420 | +21 % |
| Parfumeur | +3 % | −351 ± 550 | −2 % | +11.499 ± 1.309 | +6 % | −186 ± 601 | −2 % |
| Gardist | +15 % | +417 ± 303 | +11 % | +3.300 ± 747 | +4 % | +285 ± 319 | +10 % |
| Berufe in ±10 % (Punktwerte) | 3 | | 4 | | **7** | | 4 |
| … je Karte: Greybox / Köln / Probestadt | 3 / 2 / 2 | | 3 / 4 / 5 | | **7 / 7 / 7** | | 3 / 3 / 6 |
| Mittlere Abweichung ohne Vorzeichen | 17,8 | | 12,0 | | **6,4** | | 11,7 |
| Mittel aller zehn Berufe | 60.691 | | 63.323 | | 70.142 | | 63.518 |
| Geldleiher: Jahre bis 10.000 / Stand Bürger | 9,3 / 7,9 | | 10,1 / 7,9 | | 10,1 / 7,9 | | 10,9 / 7,9 |
| Geldleiher: Greybox / Köln / Probestadt | −48 / −39 / −61 % | | −13 / +13 / −14 % | | −20 / −4 / −24 % | | −12 / +14 / −8 % |

Dass die Abstände der anderen bei A und C um 3 bis 7 Punkte sinken, liegt am höheren Mittel (der Geldleiher zählt mit), nicht an weniger Geld.

**A. Der reine Geldleiher lernt früher.** Kann ein Haus nur das Geldgeschäft, gilt für das zweite Handwerk der Stand Bürger statt Patrizier.
- *Aufwand:* klein. Eine Bedingung in `DarfBerufLernen`, Tests, Spielbuch und Doku. Kein neuer Wert, kein Feld im Spielstand. In einer Probekopie gebaut: 539 ausgewählte Tests ohne neuen Fehler (16 scheitern dort mit und ohne Änderung, vermutlich weil der Kopie Modelle und Bilder fehlen); nicht der volle Testlauf.
- *Was er tut:* Er pachtet im 8. Jahr ein Umland und baut im 12. die Werkstatt dazu; eine zweite Geldstube baut er nur noch in 14 % der Partien.
- *Nebenwirkung:* Die übrigen Computer-Häuser derselben Partie verlieren im Mittel 1.781 ± 413 Gulden (−2,9 %), vermutlich weil er ihnen Pacht und Käufer wegnimmt; je Beruf ist es meist nicht sicher messbar. Der Spieler in denselben Partien: −123 ± 363 Gulden, nicht gesichert (bei B −583 ± 359, bei C +158 ± 374, beides ebenfalls nicht). Die festgelegte Reihenfolge „zweites Handwerk erst als Patrizier“ (14.10.2026) bekommt eine Ausnahme.
- *Andere Stärken* (20 Startwerte je Karte): Leicht −59 → −9 %, Schwer −38 → −3 %.
- Den Dieb sollte die Ausnahme nicht einschließen, obwohl auch er kein Umland hat: Er liegt schon vorn, und früher lernen brachte ihm −3.760 ± 1.539 Gulden.

**B. Alle lernen früher.** Die Sperre bis zum Patrizier entfällt für jedes Computer-Haus.
- *Aufwand:* klein im Code, aber die Stärke der Rivalen muss danach neu abgestimmt und gemessen werden.
- *Nebenwirkung:* Es ist der einzige Vorschlag, der dem Ziel „alle Berufe höchstens 10 % auseinander“ nahekommt, und zwar auf jeder einzelnen Karte (7 von 10 Berufen). Dafür sind die übrigen Rivalen im Mittel 16,9 % reicher, das zweite Handwerk kommt im 9. statt im 15. Jahr, und Meisterwerkstätten (Stufe 3) gibt es seltener (12 statt 29 % der neun anderen). Genau das frühe Lernen hatte ein erster Entwurf, und es wurde deshalb verworfen (`docs/WIRTSCHAFTSMODELL.md`). Der Spieler mit einem Betrieb: auf gleicher Grundlage wie bei A (nur Partien mit festgelegtem Geldleiher) −583 ± 359 Gulden, über alle 1.800 Partien +138 ± 165, beides nicht gesichert; am stärksten Gardist −4 % und Schmied +5 %.
- Mit anderen Stärken und mit der niedrigeren Wechselgebühr nicht gemessen.

**C. A und dazu besser rechnen.** Die KI schätzt weitere Geldstuben mit Deckel, neuer Kundschaft und dem Verlust der eigenen alten Stube, und sie nimmt Geld aus der Kasse, wenn damit ein Betrieb, ein Ausbau oder der nächste Stand möglich wird.
- *Aufwand:* mittel (in der Kopie etwa 70 Zeilen, dazu Tests), geschätzt etwa ein Tag.
- *Wirkung:* 1.722 ± 423 Gulden mehr als A. Das lohnt höchstens als späterer Feinschliff. Bis 10.000 Gulden braucht er 10,9 statt 10,1 Jahre, weil er früher investiert.

Empfehlung: **A**. B als eigener Auftrag, falls die Rivalen insgesamt näher zusammenrücken sollen.

## 6. Wenn Karren und Wechselgebühr sich ändern

30 Startwerte je Karte, alle zehn Berufe je Fall, der Geldleiher mit A und C dazu. Karren: `logistik.karren.*.tempo` × 1,1. Gebühr: `geldleiher.wechsel.gebuehr` 0,0075. Die Spalte „heute“ rechnet dieselben 30 Startwerte und weicht deshalb etwas von oben ab.

| Computer-Haus als Geldleiher | heute | Karren +10 % | Gebühr 0,75 % | beides |
|---|---|---|---|---|
| ohne Änderung | −50 % [−55 … −44] | −51 % [−54 … −47] | **−64 % [−67 … −60]** | −64 % [−67 … −60] |
| mit A | −7 % [−14 … 0] | −9 % [−15 … −2] | **−19 % [−26 … −12]** | −21 % [−27 … −14] |
| mit C | −5 % [−12 … +2] | −7 % [−13 … −1] | −18 % [−24 … −10] | −20 % [−26 … −13] |
| Wirkung von A in Gulden | +27.641 | +28.058 | +28.266 | +28.030 |
| Jahre bis 10.000 mit A | 10,0 | 9,9 | 11,1 | 10,9 |

| Spieler als Geldleiher, ein Betrieb, normal geführt | heute | Karren +10 % | Gebühr 0,75 % | beides |
|---|---|---|---|---|
| Abstand zum Mittel | +11 % [+5 … +17] | +6 % [−1 … +13] | −5 % [−10 … +1] | −7 % [−12 … −2] |

- **Karren +10 %, Gebühr bleibt:** Empfehlung A unverändert. Der Spieler als Geldleiher liegt im Punktwert schon im Ziel (+6 % [−1 … +13]), die Gebühr muss dafür nicht sinken. Wagemutig und vorsichtig geführt ist das nicht gemessen; wagemutig lag er in der Vormessung des Kerns bei +22 % (heutige Karren und Gebühr).
- **Gebühr 0,75 %:** A bleibt richtig und wirkt gleich stark, aber das Computer-Haus bleibt unter dem Ziel. C hilft kaum weiter. Der Rest käme aus dem schwächeren ersten Betrieb; ein passendes Mittel dafür ist nicht gemessen.
- **Beides:** wie bei der Gebühr allein. Beim Spieler rückt kein Beruf aus ±10 %, mit den Karren allein aber auch nicht. Den Ausschlag für 0,82 % gibt deshalb das Computer-Haus: mit A −9 statt −21 %.

## 7. Wie sicher ist das?

- **Sicher:** die Ursache. Die Wirkung von A ist etwa 30-mal so groß wie ihr Fehler, sie ist auf allen Karten, in drei Stärken und in allen vier Fällen gleich gerichtet, und die umgekehrte Probe passt dazu.
- **Nicht sicher:** Der Abstand selbst ist über alle Karten auf etwa ±5 Punkte genau, je Karte auf ±5 bis 10. Ob A oder C den Geldleiher näher an null bringt, entscheidet nur der gepaarte Vergleich (C − A = 1.722 ± 423).
- Je Karte bleibt er mit A auf der Greybox (−13 %) und in der Probestadt (−14 %) knapp unter, in Köln (+13 %) knapp über dem Ziel.
- **Unabhängige Stichprobe des Prüfers** mit neuen Startwerten (Nummern 1001 bis 1020 je Karte, je Stand 600 Partien, in den 17.610 nicht enthalten): heute −47,0 % ± 5,9; A +25.907 Gulden (Standardfehler 1.736), Abstand −3,6 % ± 10,1; B Abstand −12,8 % ± 7,9 und 7 von 10 Berufen im Ziel (heute 3). Die ± der Abstände sind hier etwa halbe 95-%-Bereiche. Das bestätigt Ursache und Größe der Wirkung.
- **Vermutung, nicht geprüft:** Kredite an Häuser könnten ihm später helfen; heute bringen sie nichts, weil Computer-Häuser nie leihen.
- **Nicht gemessen:** vorsichtige und wagemutige Rivalen, Völker einzeln, mehr als 20 Jahre, Menschen als Mitspieler, der Spieler mit mehreren Betrieben.

## 8. Zum Wiederholen

Gemessen mit `Messpartie.Spielen` (Testprojekt) und einem kleinen Messwerkzeug, das nicht im Repository liegt: je Haus und Jahr eine Zeile (Jahresrechnung, Bankbuch, Stand, Betriebe), je Betrieb und Jahr eine, je Meldung der KI eine. `Messaufbau` bekam in der Kopie ein Feld für den Startberuf des ersten Computer-Hauses (`NeuePartie.KiVorgaben`). Der Spieler im festgelegten Aufbau: im Startwert Nummer n der Beruf, der in der alphabetischen Liste 1 + (n − 1) mod 9 Plätze hinter dem des Computer-Hauses steht.

Vorschlag A, wie in der Probekopie gebaut (`src/Reichsgilde.Core/Ki/KiRivale.cs`):

```csharp
/// <summary>Beherrscht das Haus nur das Geldgeschäft?</summary>
private bool NurGeldleiher => _w.Bank.IstAktiv && Konto.Berufe.Count == 1 && Konto.Beherrscht(_w.Bank.Daten.Beruf);

// in DarfBerufLernen statt „IstReich“:
(IstReich || NurGeldleiher && Konto.Stand >= 1)
```

Vorschlag B: dieselbe Stelle mit `Konto.Stand >= 1` für jedes Haus.
