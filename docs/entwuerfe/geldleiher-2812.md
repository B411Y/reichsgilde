# Der Geldleiher verdient zu viel – eine Seite für dich (28.12.2026, K105)

**Es wurde nur gemessen. Kein Wert ist geändert, du entscheidest.**

**Wie steht er da?** Wer mit einem Betrieb als Geldleiher spielt, hat nach 20 Jahren 11 % mehr verdient als der Durchschnitt aller Berufe, wagemutig geführt 22 %. Das Ziel ist höchstens 10 %. Am 24.12. waren es noch 15 und 24 %; seither hat sich am Spiel einiges geändert, an ihm selbst nichts. Bürger wird er nach 9 Jahren, das passt.

**Woher kommt sein Geld?** Zu 84 % aus der **Wechselgebühr**: Auswärtige Kaufleute tauschen bei ihm ihre Münzen. Nur 16 % sind Zinsen von Bürgern der Stadt. Kredite an andere Häuser und Pfänder bringen in der Messung nichts, denn die Computer-Häuser leihen nie Geld.

**Warum ist er dann reicher?** Sein Betrieb wirft kaum mehr ab als andere. Er muss aber weniger ausgeben, zum Beispiel für Karren, und seine Schreiber stehen nie still, weil eine Ware fehlt.

**Meine Empfehlung: die Wechselgebühr von 0,82 auf 0,75 % senken, falls die Karren so schnell bleiben wie heute.** Beispiel: Im 20. Jahr nimmt seine Stube heute etwa 4.680 Gulden Wechselgeld ein, dann noch etwa 4.280. Nach 20 Jahren besitzt er rund 28.600 statt 33.000 Gulden, und Bürger wird er ein Jahr später.

| Geldleiher gegen das Mittel | heute | mit 0,75 % | Ziel ±10 % |
|---|---|---|---|
| normal geführt | +11 % | **−4 %** | ja |
| wagemutig | +22 % | **+8 %** | ja, aber knapp |
| vorsichtig | +10 % | **−4 %** | ja |
| Jahre bis Bürger (normal) | 9,2 | 10,2 | ja (8 bis 12) |

Der Wert gilt für alle Karten gleich. Normal geführt liegen dann alle zehn Berufe im Mittel der drei Karten im Ziel. Bei den anderen Berufen ändert sich nichts Messbares, auch nicht, wenn sie Geld leihen.

**Zwei Dinge solltest du wissen**
1. **Nicht zusammen mit schnelleren Karren.** Fahren alle Karren 1,5-mal so schnell, rückt der Geldleiher von selbst auf +2 %. Mit beidem zusammen fiele er auf −13 %.
2. **Computer-Häuser, die als Geldleiher beginnen, sind schon heute die schwächsten** und werden noch schwächer (Greybox: 43 % unter dem Schnitt, dann 54 %).

**Fragen an dich**

| Frage | Empfehlung |
|---|---|
| 1. Bleiben die Karren so schnell wie heute? | Zuerst entscheiden. **Ja** → Frage 2. **Nein** (1,5-mal so schnell) → die Wechselgebühr so lassen. |
| 2. Wechselgebühr auf 0,75 % senken? | **Ja**, wenn die Karren bleiben. Etwas milder wären 0,76 % (normal −1 %, wagemutig +10 %). |
| 3. Soll ich danach untersuchen, warum Computer-Häuser als Geldleiher so schwach sind? | **Ja**, als eigenen Auftrag. |

---

# Messung im Einzelnen

## So ist gemessen

- Gemessen auf **main `2af19b2f`** (Merge von PR #741), Datenversion 116. Der Branch ändert weder Code noch `wirtschaft.json`; die Proben liefen in Kopien außerhalb des Repositorys.
- 20 Spieljahre, **60 Startwerte je Karte** (101, 202 … 6060) auf **Greybox, Köln und Probestadt**, Führungsstile normal („ausgewogen“), wagemutig und vorsichtig, Mensch, genau ein Betrieb, von der KI geführt, Härte „überliefert“.
- Zusammen 19.287 Partien, keine mit Fehler, gut 3 Stunden Rechenzeit auf vier Kernen.
- **Zuwachs** = Reinvermögen nach 20 Jahren − 4.000. **Abstand** = Zuwachs des Berufs ÷ Mittel aller zehn Berufe derselben Karte und desselben Stils − 1; „gesamt“ ist das einfache Mittel der drei Karten. Eckige Klammern: 95-%-Bereich (Bootstrap über die Startwerte). ± ist der Standardfehler. Jahre bis Bürger: erstes Jahresende mit Reinvermögen ab 10.000, Mittel über die Partien, die es erreichen.
- **Urteil:** *erreicht* = ganzer Bereich in ±10 %, *verfehlt* = ganz außerhalb, sonst *knapp*.
- **Gegenprobe:** 27 Geldleiher-Partien über den Probeweg mit unveränderten Werten sind Partie für Partie gleich der Ausgangsmessung.

## 1. Ausgangslage

### Normal geführt (180 Partien je Beruf, Mittel 26.081 Gulden)

| Beruf | Jahre bis Bürger | vor 8 / 8–12 / nach 12 / nie | Zuwachs | Abstand gesamt | Greybox / Köln / Probestadt | Urteil |
|---|---|---|---|---|---|---|
| Schmied | 9,7 ± 0,2 | 37/119/23/1 | 24.036 | −7,8 % [−11 … −5] | −8 / −9 / −6 | knapp |
| Tischler | 10,4 ± 0,2 | 23/121/34/2 | 24.000 | −8,0 % [−11 … −5] | −2 / −14 / −8 | knapp |
| Steinmetz | 9,3 ± 0,1 | 37/126/16/1 | 27.697 | +6,3 % [+3 … +9] | +9 / −1 / +10 | erreicht |
| Alchimist | 10,3 ± 0,2 | 26/120/31/3 | 24.762 | −5,1 % [−9 … −2] | −4 / −6 / −5 | erreicht |
| Wirt | 10,5 ± 0,2 | 41/99/35/5 | 27.611 | +5,9 % [+1 … +10] | +18 / −8 / +9 | erreicht |
| Prediger | 9,3 ± 0,2 | 43/121/15/1 | 25.717 | −1,5 % [−5 … +2] | 0 / +2 / −7 | erreicht |
| Dieb | 8,9 ± 0,2 | 68/93/18/1 | 26.636 | +2,2 % [−3 … +9] | −6 / +5 / +8 | erreicht |
| Parfumeur | 9,2 ± 0,2 | 50/115/14/1 | 24.606 | −5,6 % [−10 … −2] | −2 / −12 / −3 | erreicht |
| **Geldleiher** | 9,2 ± 0,1 | 0/179/0/1 | 29.039 | **+11,2 % [+7 … +17]** | +7 / **+21** / +6 | knapp |
| Gardist | 8,4 ± 0,1 | 15/165/0/0 | 26.708 | +2,3 % [−1 … +7] | −13 / +23 / −3 | erreicht |

### Wagemutig und vorsichtig (je 180 Partien je Beruf)

| Beruf | wagemutig: Jahre | Abstand | Greybox / Köln / Probestadt | vorsichtig: Jahre | Abstand | Greybox / Köln / Probestadt |
|---|---|---|---|---|---|---|
| Schmied | 10,3 | −11,2 % [−15 … −8] | −11 / −12 / −11 | 10,0 | −7,7 % [−11 … −4] | −6 / −10 / −7 |
| Tischler | 11,0 | −13,2 % [−17 … −10] | −5 / −21 / −14 | 11,2 | −11,0 % [−14 … −7] | −5 / −19 / −9 |
| Steinmetz | 9,8 | +0,9 % [−2 … +4] | +3 / −4 / +4 | 9,5 | +8,6 % [+5 … +12] | +11 / +1 / +15 |
| Alchimist | 10,8 | −11,3 % [−15 … −8] | −12 / −11 / −11 | 10,3 | −6,5 % [−10 … −3] | −3 / −11 / −6 |
| Wirt | 10,8 | +12,8 % [+8 … +17] | +27 / −5 / +16 | 10,6 | +6,6 % [+2 … +11] | +18 / −11 / +13 |
| Prediger | 9,7 | −8,4 % [−12 … −5] | −6 / −5 / −14 | 9,5 | −1,3 % [−5 … +2] | +1 / +8 / −13 |
| Dieb | 8,6 | +3,7 % [−3 … +11] | −9 / +12 / +8 | 8,5 | +2,6 % [−3 … +9] | −7 / +8 / +7 |
| Parfumeur | 9,7 | −4,1 % [−7 … −1] | +4 / −9 / −8 | 9,6 | −3,5 % [−8 … 0] | −1 / −7 / −3 |
| **Geldleiher** | 8,9 | **+22,3 % [+17 … +28]** | +19 / +24 / +24 | 10,0 | **+10,3 % [+6 … +16]** | +7 / +19 / +6 |
| Gardist | 8,7 | +8,5 % [+4 … +14] | −11 / +31 / +5 | 8,4 | +1,8 % [−2 … +7] | −14 / +23 / −4 |

Mittel: wagemutig 24.316, vorsichtig 25.877 Gulden. Alle Berufe werden in jedem Stil im Mittel nach 8 bis 12 Jahren Bürger. **Je Karte** ist ±10 % auch bei anderen Berufen verfehlt, vor allem Gardist (Köln +23 %), Wirt (Greybox +18 %) und Tischler (Köln −14 %). Das lässt sich am Geldleiher nicht beheben.

**Gegen den 24.12.** (`946cc204`, Datenversion 113): normal +14,6 → +11,2 %, wagemutig +24,2 % (nur 15 Startwerte) → +22,3 %, vorsichtig +9,6 → +10,3 %. Diese Unterschiede liegen im Fehlerbereich. Seither änderten sich im Kern unter anderem Startplätze, Karrenwege und Abladen; die Ursache ist nicht untersucht.

## 2. Woher der Vorsprung kommt

### Einnahmen im Jahr (Mittel über 20 Jahre, vor Steuer, Gulden)

| Quelle | normal | Anteil | wagemutig | vorsichtig |
|---|---|---|---|---|
| Wechselgebühr | 2.831 | **84 %** | 2.815 | 2.778 |
| Zinsen der Stadtkunden | 533 | 16 % | 595 | 427 |
| Zinsen von Häusern | 0 | 0 % | 0 | 0 |
| Pfand (Pfändung, Pfandkammer) | 0 | 0 % | 0 | 0 |
| **Einnahmen** | 3.364 | 100 % | 3.410 | 3.205 |
| davon wieder verloren: Ausfälle | −149 | | −166 | −137 |

Je Karte bringt der Wechsel normal geführt 2.838 (Greybox), 2.898 (Köln) und 2.757 Gulden (Probestadt).

**Kredite an Häuser und Pfand bringen in der Messung nichts, weil die KI nie leiht:** Im Ordner `Ki/` kommt der Befehl `KreditAufnehmen` nicht vor. Erst Menschen im Mehrspieler könnten dem Geldleiher diese Einnahmen bringen; das ist hier **nicht gemessen**. Das Pfand einer Pfändung geht ohnehin nicht als Gewinn an ihn, es deckt nur die fällige Rate.

| Normal geführt | Jahr 5 | Jahr 10 | Jahr 20 |
|---|---|---|---|
| Wechselgebühr | 2.129 | 2.488 | 4.677 |
| Zinsen der Stadtkunden | 226 | 484 | 995 |
| Ausfälle | −105 | −130 | −235 |
| Stufe im Mittel | 0,99 | 0,99 | 1,98 |

### Geldleiher gegen die neun anderen Berufe (Gulden im Jahr, drei Karten)

| Posten | normal: Geldleiher | andere | Unterschied | wagemutig: Unterschied | vorsichtig: Unterschied |
|---|---|---|---|---|---|
| Gewinn des Betriebs (nach Ausfällen) | 2.281 | 2.236 | +44 | +137 | +24 |
| **Investitionen** (Karren, Ausbau, Einrichtung, Prüfungen, Wohnhaus) | −584 | −719 | **+135** | +117 | +168 |
| Gericht und Ablass | −104 | −124 | +19 | +60 | +32 |
| Amt, Familie, Geschenke, Stand, Gaunerei | −439 | −451 | +12 | +15 | −6 |
| Stillstand der Werkstatt (alle Stile) | 0 % | 13 bis 20 % bei Berufen mit Ware | | | |

**Deutung**
- Sein Betrieb verdient normal geführt nur 2 % mehr als der Durchschnitt. **Der größte Posten ist, dass er 135 Gulden im Jahr weniger investiert**; Karren braucht er nie. Welche Anschaffung wie viel ausmacht, ist nicht einzeln gemessen.
- Die Posten zusammen ergeben etwa 211 Gulden im Jahr, der gemessene Vorsprung beträgt 164. Der Rest (−47) ist nicht aufgeschlüsselt; passen würde Diebstahl aus seiner Kasse, der sein Vermögen sofort mindert und nicht im Gewinn steht.
- **Wagemutig** verdient er etwa so viel wie sonst (29.738 statt 29.039), die anderen Berufe verlieren (Mittel 24.316 statt 26.081). Deshalb wächst sein Vorsprung, nicht wegen höherer Zinsen.
- Die Wechselgebühr ist also nicht die Ursache, aber der einzige Hebel, der stark genug ist, weil fast alle Einnahmen daran hängen.

## 3. Gegenmittel

Jede Zeile: 540 Partien des Geldleihers (3 Karten, 3 Stile, 60 Startwerte), dieselben Startwerte wie die Ausgangslage. Der Abstand rechnet die neun anderen Berufe aus der Ausgangslage. Nur 0,0075 ist zusätzlich **mit allen Berufen** gemessen (unten), diese Zeile stammt von dort.

| Probe (`geldleiher.…`) | normal | Greybox / Köln / Probestadt | wagemutig | vorsichtig | Jahre bis Bürger (n / w / v) | Zuwachs normal |
|---|---|---|---|---|---|---|
| heute | +11,2 % [+7 … +17] | +7 / +21 / +6 | +22,3 % | +10,3 % | 9,2 / 8,9 / 10,0 | – |
| **A Wechselgebühr** `wechsel.gebuehr` 0,0082 → 0,0077 | +0,7 % [−3 … +5] | −3 / +11 / −6 | +12,6 % | +0,9 % | 9,9 / 9,5 / 10,6 | −3.031 ± 292 |
| → 0,0076 | −1,3 % [−5 … +3] | −4 / +7 / −7 | +10,0 % | −2,0 % | 10,1 / 9,6 / 10,9 | −3.634 ± 284 |
| **→ 0,0075 (Empfehlung)** | **−4,1 % [−8 … 0]** | −6 / +5 / −11 | **+8,1 %** | **−4,2 %** | 10,2 / 9,8 / 10,9 | −4.397 ± 289 |
| → 0,0074 | −5,6 % [−9 … −2] | −9 / +4 / −12 | +5,9 % | −7,9 % | 10,4 / 9,9 / 11,1 | −4.839 ± 284 |
| → 0,0072 | −10,5 % [−14 … −7] | −14 / −1 / −16 | +2,9 % | −13,0 % | 10,7 / 10,1 / 11,5 | −6.208 ± 292 |
| **B Zins der Stadtkunden** `stadtzins` 0,12 → 0,10 | +6,2 % [+3 … +11] | +1 / +16 / +2 | +17,3 % | +6,7 % | 9,4 / 9,2 / 10,1 | −1.465 ± 183 |
| **C Ausfälle** `ausfall.anteil` 0,2 → 0,3 | +7,5 % [+4 … +12] | +3 / +17 / +2 | +17,2 % | +7,2 % | 9,5 / 9,3 / 10,1 | −1.096 ± 216 |
| **D Rahmen je Schreiber** `rahmen.jeSchreiber` 2000 → 1700 | +9,4 % [+6 … +14] | +4 / +18 / +7 | +18,8 % | +8,5 % | 9,3 / 9,1 / 10,0 | −562 ± 178 |
| **E Bedarf an Schreibern** `wechsel.bedarfSchreiber` 6 → 6,5 | −2,0 % [−5 … +2] | −5 / +6 / −8 | +9,5 % | −2,6 % | 10,1 / 9,7 / 11,0 | −3.819 ± 283 |
| **F Wechsel je Stufe** `wechsel.jeStufe` 1/1,2/1,4 → 1/1,1/1,2 | +2,6 % [−1 … +7] | −2 / +12 / −2 | +13,6 % | +1,6 % | 9,2 / 8,9 / 10,0 | −2.502 ± 58 |
| **Mischung 1:** Gebühr 0,0077, Zins 0,11, Ausfall 0,25 | −4,3 % [−8 … 0] | −7 / +5 / −11 | +7,0 % | −4,8 % | 10,3 / 9,9 / 10,8 | −4.475 ± 275 |
| **Mischung 2:** Gebühr 0,0077, Ausfall 0,3 | −3,8 % [−7 … +1] | −6 / +4 / −10 | +7,6 % | −4,0 % | 10,2 / 9,9 / 10,7 | −4.331 ± 279 |

**Was daraus folgt**
- **Zins, Ausfälle und Rahmen allein reichen nicht:** Wagemutig bleibt er bei 17 bis 19 %.
- **Die Mischungen sind nicht besser als die Gebühr allein.** Mischung 2 schneidet minimal am besten ab (−3,8 / +7,6 / −4,0 %), der Unterschied zu 0,0075 ist kleiner als der Messfehler. Dafür müsste man zwei oder drei Werte ändern statt einem.
- Auch der Abstand zwischen den Stilen bleibt bei jedem Mittel 10 bis 16 Punkte (heute 12). Mit vorhandenen Werten lässt sich nur die Mitte verschieben.
- E wirkt wie eine Gebühr von etwa 0,0076 und bringt keinen eigenen Vorteil. F lässt die ersten Jahre unverändert, reicht wagemutig aber nicht.

### Empfehlung 0,0075 mit allen Berufen (5.400 Partien)

| Beruf | normal: Jahre | Abstand vorher → nachher | Greybox / Köln / Probestadt | Zuwachs gepaart | wagemutig vorher → nachher | vorsichtig vorher → nachher |
|---|---|---|---|---|---|---|
| Schmied | 9,6 | −7,8 → −5,7 % [−9 … −2] | −7 / −7 / −3 | +130 ± 202 | −11,2 → −8,9 % | −7,7 → −6,1 % |
| Tischler | 10,4 | −8,0 → −6,3 % [−9 … −3] | +1 / −13 / −6 | +12 ± 218 | −13,2 → **−12,6 %** | −11,0 → −9,5 % |
| Steinmetz | 9,3 | +6,3 → +8,0 % [+5 … +11] | +10 / +2 / +13 | −48 ± 235 | +0,9 → +3,4 % | +8,6 → **+11,3 %** |
| Alchimist | 10,3 | −5,1 → −4,2 % [−9 … −1] | −3 / −6 / −3 | −219 ± 204 | −11,3 → −10,0 % | −6,5 → −6,3 % |
| Wirt | 10,5 | +5,9 → +8,3 % [+4 … +12] | +21 / −7 / +10 | +121 ± 209 | +12,8 → **+14,6 %** | +6,6 → +8,7 % |
| Prediger | 9,3 | −1,5 → −1,4 % [−6 … +2] | −1 / +3 / −7 | −409 ± 244 | −8,4 → −7,9 % | −1,3 → +0,1 % |
| Dieb | 8,9 | +2,2 → +3,9 % [−2 … +10] | −6 / +8 / +9 | −10 ± 198 | +3,7 → +6,6 % | +2,6 → +4,5 % |
| Parfumeur | 9,2 | −5,6 → −2,4 % [−6 … +1] | +2 / −9 / −1 | +391 ± 249 | −4,1 → −3,1 % | −3,5 → −2,6 % |
| **Geldleiher** | 10,2 | +11,2 → **−4,1 %** [−8 … 0] | −6 / +5 / −11 | −4.397 ± 289 | +22,3 → **+8,1 %** [+3 … +13] | +10,3 → **−4,2 %** [−8 … 0] |
| Gardist | 8,4 | +2,3 → +4,0 % [0 … +9] | −11 / +23 / −1 | +22 ± 114 | +8,5 → +9,9 % | +1,8 → +4,1 % |

- **Punktwerte in ±10 %:** normal 9 → **10** von 10, wagemutig 5 → 8, vorsichtig 8 → 9. Es bleiben draußen: wagemutig Tischler und Wirt, vorsichtig neu der Steinmetz.
- **Andere Berufe:** Kein Zuwachs ändert sich messbar. Ihre Abstände steigen um bis zu 3 Punkte, vor allem weil das Mittel aller Berufe um 1,7 % sinkt. Der Wirt rückt dadurch näher an den oberen Rand.
- **Einzelne Karten:** Der Geldleiher liegt normal in der Probestadt mit −11 % knapp unter dem Band, Köln und Greybox passen.
- **Jahre bis Bürger:** im Mittel alle Berufe in allen Stilen in 8 bis 12.
- **Stadtkasse** (Mittel aller Jahre, normal): Greybox −435 → −503, Köln 4.618 → 4.525, Probestadt −1.331 → −1.372.
- **KI-Häuser** (normal, Reinvermögen nach 20 Jahren): Greybox 59.862 → 59.036, Köln 57.321 → 56.080, Probestadt 58.508 → 58.337.
- **KI-Häuser mit Startberuf Geldleiher** gegen das Mittel ihrer Karte: Greybox −43 → **−54 %**, Köln −28 → **−51 %**, Probestadt −59 → −65 %. Dieselben Häuser kommen je Startwert bis zu zehnmal vor, der Fehler ist also größer, als die 87 bis 414 Fälle vermuten lassen. Die Richtung ist auf allen Karten gleich.

### Nebenwirkung auf Häuser, die Geld leihen

Weil die KI nie leiht, gab es dafür eine eigene Probe: Der Spieler (Schmied, Tischler oder Parfumeur, normal geführt) leiht am Jahresende, sobald er schuldenfrei ist, bis zu 2.000 Gulden auf fünf Jahre beim billigsten Geldleiher, letztmals nach dem 15. Jahr. Köln und Greybox, 60 Startwerte, je Stand 360 Partien. In 195 davon gab es einen Geldleiher, bei dem er leihen konnte.

| 360 gepaarte Partien | heute | mit 0,0075 | Unterschied |
|---|---|---|---|
| Kredite je Partie | 1,61 | 1,61 | 0 |
| geliehen je Partie | 2.635 | 2.643 | +8 ± 6 |
| Höchstkredit (ohne Kredit als 0 gezählt) | 1.141 | 1.142 | +1 ± 5 |
| gezahlte Zinsen | 1.100 | 1.103 | +3 ± 2 |
| Zuwachs des Leihenden | 23.961 | 24.009 | +49 ± 165 |

**Kein Unterschied messbar.** Im Code rechnen Zinssatz, Höchstbetrag und Laufzeit nicht mit der Wechselgebühr; sie könnte nur wirken, wenn dem Geldleiher das Bargeld ausginge. Das kam nicht messbar vor. Für die übrigen Berufe und die Proben B bis F ist das Leihen nicht gemessen.

### Zusammen mit schnelleren Karren (BA-8)

`logistik.karren.*.tempo` × 1,5, alle Berufe, nur normal geführt, 30 Startwerte je Karte, je Stand 900 Partien.

| Abstand gesamt | heute (dieselben 30 Startwerte) | Karren × 1,5 | Karren × 1,5 und Gebühr 0,0075 |
|---|---|---|---|
| Geldleiher | +11,7 % [+5 … +19] | **+1,6 % [−3 … +6]** | **−13,0 % [−17 … −8]** |
| Wirt | – | +11,9 % [+8 … +16] | +13,6 % [+9 … +18] |
| Steinmetz | – | +7,2 % | +11,3 % |
| übrige sieben | – | −7,3 bis +2,2 % | −6,5 bis +3,1 % |
| Mittel aller Berufe (Zuwachs) | 25.740 | 28.351 | 27.998 |

Mit schnelleren Karren verdienen alle Berufe mit Ware mehr, der Geldleiher nicht. Dann braucht er kein Gegenmittel, eher der Wirt.

## 4. Wie sicher ist das?

- Der Abstand des Geldleihers ist auf etwa ±4 bis 6 Punkte genau, auf einer einzelnen Karte auf etwa ±5 bis 10. Der **Unterschied durch die Gebühr** ist viel genauer, weil dieselben Startwerte verglichen werden (−4.397 ± 289 Gulden).
- Ob 0,0074, 0,0075 oder 0,0076 am besten ist, kann die Messung **nicht** sicher trennen. Klar ist nur: 0,0082 ist zu viel, und bei 0,0072 liegt er normal und vorsichtig schon unter dem Band (Punktwerte).
- Wagemutig liegt der Geldleiher mit 0,0075 bei +8,1 % [+3 … +13], also nur knapp im Ziel.
- Die Karrenprobe hat halb so viele Startwerte und nur einen Führungsstil.
- **Nicht gemessen:** andere Völker (Zwerg und Halbling lagen als Geldleiher früher deutlich über dem Menschen, siehe `docs/bereiche/kern.md`), Startplätze, mehr als ein Betrieb, ein Mensch als Spieler, Mehrspieler mit Krediten unter Spielern.

**Beim Einbau zu beachten:** Datenversion erhöhen. `Balancing5Tests` hält 0,0082 als bewusst nicht geänderten Wert fest und muss dann mitziehen.

## 5. Befehle zum Wiederholen

`messen` liest `game/daten/wirtschaft.json` aus dem nächsten übergeordneten Ordner des Programms. Darum genügt je Probe eine Kopie, das Repository bleibt unverändert.

```bash
git checkout 2af19b2f
dotnet build -c Release tests/Reichsgilde.Core.Tests
P=/tmp/geldleiher                                  # Ordner außerhalb des Repositorys
kopie() { mkdir -p $P/$1/game; cp -r tests/Reichsgilde.Core.Tests/bin/Release/net8.0 $P/$1/bin; cp -r game/daten game/karten $P/$1/game/; }
lauf()  { v=$1; n=$2; shift 2; for k in koeln greybox probestadt; do
  dotnet $P/$v/bin/Reichsgilde.Core.Tests.dll messen bericht 20 $n --teile=1 --karte=$k \
    --datei=$P/$v/$k.json --partien=$P/$v/$k.jsonl --betriebe=$P/$v/$k.csv "$@"; done; }

# Ausgangslage: alle Berufe, drei Stile (etwa 65 Minuten)
kopie basis; lauf basis 60

# Eine Probe nur mit dem Geldleiher (etwa 5 Minuten), hier 0,0075
kopie w75; sed -i 's/"gebuehr": 0.0082, "bedarfSchreiber"/"gebuehr": 0.0075, "bedarfSchreiber"/' $P/w75/game/daten/wirtschaft.json
lauf w75 60 --berufe=Geldleiher

# Die Empfehlung mit allen Berufen
lauf w75 60

# Karrenprobe: in der Kopie Handkarren 1.0 -> 1.5, Pferdekarren 0.8 -> 1.2, Großer Pferdekarren 1.3 -> 1.95
lauf k15 30 --stile=ausgewogen
```

Die übrigen Proben ändern in der Kopie genau die Werte aus der Tabelle in Abschnitt 3. Die JSON-Datei (`--datei`) nennt Jahre bis Bürger, Abstand je Karte, die Posten im Jahr (`jeJahrImMittel`) und die Einnahmen nach Quelle (`sonder`). Als `mainCommit` steht dort „unbekannt“, weil die Kopie kein Git-Ordner ist. Abstand über drei Karten und 95-%-Bereich aus den Partien (`--partien`):

```python
# python3 abstand.py /tmp/geldleiher/basis [/tmp/geldleiher/w75]   (zweiter Ordner: ersetzt den Geldleiher)
import json, random, sys
K = ["greybox", "koeln", "probestadt"]
d = {}
for ordner in sys.argv[1:]:
    for k in K:
        for z in open(f"{ordner}/{k}.jsonl"):
            x = json.loads(z)
            if ordner == sys.argv[1] or x["beruf"] == "Geldleiher":
                d[k, x["stil"], x["beruf"], x["startwert"]] = x["spieler"]["rein"][-1] - 4000
B = list(dict.fromkeys(x[2] for x in d))
def abstand(stil, werte):
    m = {(k, b): sum(d[k, stil, b, s] for s in werte) / len(werte) for k in K for b in B}
    return {b: 100 * sum(m[k, b] / (sum(m[k, c] for c in B) / len(B)) - 1 for k in K) / len(K) for b in B}
for stil in ["Ausgewogen", "Wagemutig", "Vorsichtig"]:
    W = sorted({x[3] for x in d if x[1] == stil}); r = random.Random(1)
    if not W: continue
    boot = [abstand(stil, [r.choice(W) for _ in W]) for _ in range(1000)]
    for b, a in abstand(stil, W).items():
        q = sorted(x[b] for x in boot); print(f"{stil:11}{b:11}{a:+6.1f} % [{q[25]:+.0f} … {q[974]:+.0f}]")
```

**Leihprobe:** Dafür gibt es keinen fertigen Befehl. In einer Kopie von `src`, `tests`, `tools/Kartenbau`, `game/scripts`, `game/daten` und `game/karten` wurde `Messpartie.Spielen` mit diesem Schritt am Jahresende aufgerufen (nicht eingecheckt):

```csharp
jahresende: (w, j) =>
{
    var k = w.Konten[0];
    if (!k.IstAktiv || w.Bank.KreditVon(k) is not null || j > 15) return;
    var g = w.Bank.Geldleiher.Where(z => z != k).OrderBy(z => w.Bank.Zinssatz(z)).ThenBy(z => z.Inhaber, StringComparer.Ordinal)
        .FirstOrDefault(z => w.Bank.Hoechstkredit(z, k) >= 200);
    if (g is not null) w.Ausfuehren(k, new KreditAufnehmen(g.Inhaber, Math.Min(2000, Math.Floor(w.Bank.Hoechstkredit(g, k))), 5));
}
```
