# Balancing nach PR #696 – eine Seite für dich (23.12.2026)

Gemessen auf main `08bea727`: Köln, Greybox und Probestadt, 60 Startwerte je Karte, 20 Spieljahre, ein Betrieb, von der KI normal geführt. Es wurde nichts geändert. Alle Zahlen und Belege: [Wirtschaftsmodell](../WIRTSCHAFTSMODELL.md#balancing-nach-pr-696-berufe-stile-völker-startplätze-23122026-datenversion-bleibt-110-kein-wert-geändert).

## Wie stehen die Berufe da?

Ziel: Bürger nach 8 bis 12 Jahren, Vermögen nach 20 Jahren höchstens 10 % neben dem Mittel aller Berufe.

| Beruf | Jahre bis Bürger | Vermögen gegen das Mittel | Urteil |
|---|---|---|---|
| Schmied | 9,7 | −9 % | knapp |
| **Tischler** | 11,1 | **−17 %** | **zu arm** |
| Steinmetz | 9,3 | +7 % | knapp |
| Alchimist | 10,2 | −3 % | gut |
| Wirt | 10,3 | +6 % | knapp |
| Prediger | 9,6 | +9 % (Köln +40 %, Probestadt −16 %) | knapp, je Karte sehr ungleich |
| Dieb | 8,6 | +1 % | gut, aber oft zu früh Bürger |
| Parfumeur | 9,2 | −7 % | knapp |
| Geldleiher | 9,3 | +11 % | knapp zu reich |
| Gardist | 8,4 | +1 % | gut |

„Knapp“ heißt: Der Wert liegt so nah an der Grenze, dass der Zufall noch entscheiden könnte (Ungenauigkeit etwa ±4 Prozentpunkte).

## Welche Ziele sind erreicht?

| Ziel | Ergebnis |
|---|---|
| Bürger nach 8 bis 12 Jahren | **Erreicht im Mittel**, für alle zehn Berufe. In der einzelnen Partie klappt es in 71 % der Fälle; 18 % sind früher, 10 % später, 1 % nie. |
| Vermögen höchstens ±10 % | **Verfehlt beim Tischler**, beim Geldleiher knapp darüber, die übrigen acht liegen darin. |
| Drei Führungsstile | **Verfehlt.** Wagemutig geführt: Geldleiher +25 %, Tischler −21 %, Schmied −14 %. Vorsichtig geführt: Tischler −18 %. |
| Gerecht zwischen Völkern | **Erreicht im Mittel** (−1 bis +4 %). Einzelne Paare weichen ab, etwa Elb als Parfumeur +20 %, Zwerg als Prediger −14 %. |
| Gerecht zwischen Startplätzen | **Klar verfehlt**, siehe unten. |

## Die drei wichtigsten Aussagen

1. **Der Startplatz zählt mehr als der Beruf.** Wer Waren verkauft und nah am Markt beginnt, hat nach 20 Jahren 32 bis 47 % mehr als der Durchschnitt; wer weit weg beginnt, 25 bis 37 % weniger. Der Karren ist dann lange unterwegs, und die Werkstatt steht still.
2. **PR #696 hat fast nichts verschoben.** Nur der Dieb ist sicher schneller, um ein halbes Jahr: Wird einer seiner Leute gefasst, kostet der Ersatz nicht mehr den vollen Jahreslohn. Alles andere ist Zufall oder zu klein, um es zu sehen.
3. **Beim Prediger ist der Ablass schuld.** Je mehr andere Häuser in der Stadt leben, desto mehr kaufen Ablass: in Köln 1.030 Gulden im Jahr, in der Probestadt 184.

## Fragen an dich

Jeder Vorschlag ist in einer Probe gemessen, aber **nicht eingebaut**.

| Frage | Was die Probe zeigt | Empfehlung |
|---|---|---|
| 1. Sollen Holzwaren 3 % teurer werden? | Tischler von −17 auf −7 % | **Ja** |
| 2. Soll der Ablass viel billiger werden (250 → 80 Gulden Grundpreis, Anteil an der Tat 50 → 15 %), dafür die Waren des Predigers 2 % teurer? | Köln von +40 auf +4 %; die Probestadt bleibt schwach (−19 %) | **Ja**, den Ablass aber etwas weniger stark senken und nachmessen |
| 3. Sollen alle Karren 1,5-mal so schnell fahren? | Der Nachteil weiter Wege wird kleiner (Probestadt −36 auf −19 %), bleibt aber. Der Geldleiher rückt von selbst auf +2 %. Das Spiel wird leichter, die Karren sind auch im Bild schneller | **Ja**, wenn dir das Tempo im Bild gefällt |
| 4. Nur falls Frage 3 „nein“: Soll die Wechselgebühr leicht sinken (0,82 → 0,79 %)? | Geldleiher von +11 auf +6 % | **Ja**, aber nicht zusammen mit Frage 3 |
| 5. Sollen die Gehälter der Ämter um ein Viertel sinken? | Die Stadtkasse steht in der Greybox im Mittel bei 0 statt −4.500 Gulden; die Spieler merken es kaum | **Ja**, außer dir ist das Minus egal: Es bremst nur Bau und Feste |

**Alles zusammen geht noch nicht ohne Nacharbeit.** Fragen 1 bis 3 gemeinsam gemessen: Neun von zehn Berufen liegen in ±10 %, dafür ist der Wirt mit +13 % zu reich, alle Häuser haben rund 15 % mehr Geld, und jeder zweite Dieb ist schon vor dem 8. Jahr Bürger. Sagst du ja, stelle ich Wirt, Ablass und Dieb nach und messe das Ganze noch einmal, bevor etwas ins Spiel kommt.

**Noch offen:** Was ist für dich ein „nachlässiger“ Spieler? Die Messung kennt nur wagemutige, ausgewogene und vorsichtige KI. Empfehlung: einen eigenen Messspieler bauen, der zum Beispiel Waren zu spät nachkauft und Plätze unbesetzt lässt.

**Wie sicher ist das?** Gespielt hat die KI, kein Mensch. Die Völker sind nur in Greybox und Köln gemessen, die Fragen 3 und 5 mit 30 statt 60 Startwerten.
