# Bereich Spiel-KI – Offen, Entscheidungen, Messungen

> **Archiv:** Ältere und abgelöste Entscheidungen (bis 31.10.2026, PR #274) und ältere Messungen stehen in [archiv/spiel-ki.md](archiv/spiel-ki.md). Weitere gemergte Abschnitte stehen **wörtlich** am Ende des Archivs unter „Entscheidungen (gemergt, verschoben 16.11.2026)“ und „Entscheidungen und Messungen (gemergt, verschoben 30.11.2026)“ (KI nach Stress); Verweise in Code und Doku auf Abschnitte dieser Datei gelten auch dort. Zum Arbeiten genügt diese Datei; das Archiv nur bei Bedarf lesen.
> [Archiv vom 15.12.2026](archiv/spiel-ki.md#entscheidungen-gemergt-verschoben-15122026) – unter anderem Streife, Geheimnisse, Personal und Hafen. [Messungen, verschoben am 23.12.2026](archiv/spiel-ki.md#messungen-gemergt-verschoben-23122026): Wagemutige KI gedämpft (PR #587). [Entscheidungen](archiv/spiel-ki.md#entscheidungen-gemergt-verschoben-25122026) und [Messungen](archiv/spiel-ki.md#messungen-gemergt-verschoben-25122026), verschoben am 25.12.2026: Vorrat auf Verdacht, Verweilen am Markt, Spitzel (PR #578), Bauort und Aufschlag am Hafen, Vorarbeiter und Einrichtung.

**Nur der Spiel-KI-Chat schreibt hier.** Ausnahme: Ein anderer Bereich darf unter „Offen“ eine Zeile mit „(von …)“ anhängen, wenn er hier etwas braucht.

So wird eingetragen (damit sich die Chats nie an derselben Stelle treffen):
- **Neue Einträge unten im passenden Abschnitt anhängen.** Keine Nummern – die Reihenfolge ist die Zeit.
- **Entscheidungen** als Unterabschnitt `### Thema (PR #…)` mit einer Tabelle `| Thema | Entscheidung | Datum |`.
- **Erledigtes:** die Zeile aus „Offen“ löschen. Was gemergt wurde, zeigt GitHub (Pull requests → Closed).
- Ältere Entscheidungen bis 16.10.2026 stehen im Archiv `docs/ENTSCHEIDUNGEN.md`.

## Offen

- (von Kern) Die KI-Häuser nutzen die Werkstatt wie in Gilde 1 noch nicht ganz (PR #152): Sie zahlen üblichen Lohn ohne Prämie und teilen keine Arbeiter einzeln zu (Einrichtung kaufen sie seit PR #177, befördern seit PR #224). Abfragen: `Stadtwirtschaft.Werkstaetten` (`UnfallGefahr`), Befehl `LohnstufeSetzen`.
- Vorschlag, wartet auf Entscheidung (untersucht am 23.12.2026, Messung „Stillstand nach dem Karrenkauf“): Die Schätzung „Stillstand vorher ^ (Durchfluss nachher ÷ vorher)“ ist bei **Werkstätten** zu optimistisch, und zwar nicht nur im ersten Jahr; im Umland stimmt sie im Mittel. Einfachste Verbesserung: für Werkstätten `vorher ^ (1 + 0,6 × (nachher ÷ vorher − 1))` in `Karrenplaene`. Wirkung auf die Vermögen klein (Köln +0,2 %, Greybox +0,7 %). Der Kern rechnet mehr Lager (`Werkstattwesen.LagerMehrgewinn`) mit derselben Formel und müsste mitziehen.
- (von Darstellung) Hafenarbeit plant Bündel zu 3 Stücken (`Zierfahrplan.HubGroesse`, `HubAnteil`, `Hafenarbeit.Planen`, Test angepasst), Teamleiter informiert. Bitte bei der nächsten Änderung an der Hafenarbeit prüfen, ob die Aufteilung (erster Hub kürzer, Träger ohne Wartezeit zwischen Bündeln) so bleiben soll.
- Bauort nach dem Hafen: Die Bauortwahl nimmt die Fahrzeiten der Jahreszeit, in der sie entscheidet (Schlamm im Frühling, im strengen Winter die Fähre im Eis), für alle Jahreszeiten; Karrenkauf und Pacht ebenso – genauer ginge es mit einer Abfrage des Kerns je Jahreszeit (Befund der Prüfung).
- Aufschlag am Hafen „spürbar“ (Ziel des Nutzers, Hafen v2): Mit 3–5 % ändert sich in Köln weder die Wahl der Bauorte noch das Vermögen messbar (Messung „Aufschlag am Hafen“). Der Engpass ist die Lage: Der beste Werkstatt-Bauort am Rheinhafen fährt 130 Minuten hin und zurück, die am Markt 20–120. Empfehlung an den Teamleiter: einige Werkstatt-Bauplätze direkt am Hafen (Leveldesign, Köln am Rheinhafen bzw. Stapelhaus) – dort lohnt der Aufschlag, ohne dass alle hinziehen (wenige Plätze). Weitere Hebel: mehr als 5 % (über der Grenze des Nutzers) oder Karren mit Ausfuhrware fahren auch bei etwas längerer Fahrt zum Hafen (Kern-Regel).
- (von Kern) Hafen im Ertrag eines Neubaus: Der Vergleich der Vorhaben (`Expansionskandidaten`) rechnet für eine neu zu bauende Werkstatt den Aufschlag am Hafen nicht mit. Die Wahl des Bauorts danach und Warenwahl, Förderung, Karrenkauf und Pacht kennen ihn.
- (von Kern) KI-Stärke (KI ÷ Bezug) 0,95 → 0,85 durch die Bremse für KI-Diebe und -Geldleiher (Datenversion 101) – ansehen, ob die KI-Geldleiher ihre Kasse jetzt anders füllen sollten (Ausfall 6 % der Kasse im Jahr).
- Häuserzeilen PR 3: Der Rückfall der KI auf das freie Raster fällt weg, wenn die Karten nur noch Bauzonen mit Fronten haben (nach PR 4). Die Gewinnrechnung (`Expansionskandidaten`) kennt das Abriss-Geld nicht; wie oft die KI überbaut, misst PR 7.
- Die Warenwahl (`ProduktWert`) kennt die Einrichtung nicht: `Kalkulation.WertJeArbeitsminute` teilt durch `Betrieb.ZeitFaktor(ware)`, `GewinnJeArbeitsminute` nicht. Stücke, die nur für einzelne Waren gelten (−10 bzw. −15 % Zeit), verschieben die Reihenfolge der Waren, die KI sieht das nicht (gefunden am 23.12.2026, nicht gemessen, nicht geändert).
- Vorsorge gegen Diebe: nicht gemessen mit vorsichtigen oder wagemutigen Rivalen, anderen Völkern und über 20 Jahre hinaus (`messen tuer`, Tabellen in `docs/WIRTSCHAFTSMODELL.md`).

## Entscheidungen

### Wagemutige KI gedämpft (PR #587)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Nutzer: „Die wagemutige KI kannst du auch gerne etwas dämpfen.“ Wagemutig geführt verloren sieben Berufe 35–48 % gegen das Mittel: eigene Taten (Gaunerei −106 statt +33 im Jahr), verlorene Prozesse (Gericht −285 statt −153), weniger Amtseinkommen. Diagnose (60 Partien): fast jedes Jahr eine Hetzschrift (≈ 230 Gulden, dazu eine Spur „Verleumdung“), Banden auch bei Diebstahl, der beim Hehler nur die Hälfte bringt, aber vor Gericht das Dreifache der Beute kostet. Eigene Klagen verlor sie nie – Klagen bleiben unverändert. | 01.12.2026 |
| Drohende Buße | Vom Vorteil jeder Bandentat zieht sie Chance auf einen Beweis × Bußfaktor × Wert der Tat ab, aber nur zur Hälfte (`WagemutGefahrGewicht` 0,5): Sie bleibt mutiger als die Ausgewogene. Ergebnis: Einbruch ins Wohnhaus lohnt meist weiter, Diebstahl, Sabotage, Brand und Überfall nur bei wenig Zeugen. | 01.12.2026 |
| Unter Beobachtung | Bespitzelt, am Pranger oder ein anderes Haus hat schon Beweise gegen sie (`BekannteSpuren`, wie beim Wachdienst): dann zählt die Spitzelchance mit, und kaum eine Tat lohnt – jede neue Tat käme in dieselbe Anklage. | 01.12.2026 |
| Hetzschrift und Gift | Nur noch gegen das Haus direkt vor ihr (um Rang und Ämter ringend) und nicht unter Beobachtung (`GegenDenErstenLohnt`). Den Giftanschlag nahm sie sonst, sobald keine Bande mehr lohnte (Probe ohne diese Regel: 2,5 Anschläge je Partie). | 01.12.2026 |
| Näherung | Die Rechnung nimmt die Buße linear (Faktor × Wert der Tat). Mindestbuße (`gericht.mindestbusse`) und Kappung (`busseHoechstensAnteil` am Reinvermögen) rechnet sie bewusst nicht ein – sie wirken je Urteil, nicht je Tat, und ein Urteil fasst meist mehrere Taten zusammen. Der Wert eines Diebstahls ist wie beim Gericht Ware zum vollen Wert plus Geld aus der Kasse (`ErwarteterDiebstahlswert`, ohne Hehleranteil und Hehlerfaktor der Familie; Befund der Prüfung). | 01.12.2026 |
| Unverändert | Ausgewogen und vorsichtig (Abzug 0), Gaunerbudget, eigene Diebe (`Diebeszuege`), Erpressung, Schutzgeld, Wucher, Klagen; keine Wirtschaftswerte. | 01.12.2026 |

### Häuserzeilen: Einwohner und KI (Häuserzeilen PR 3, Plan 3 vom 21.11.2026)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hausplätze | Nutzer: Hausplätze aus der Frontlänge. Mit Zeilen zählt `Einwohnerschaft.Hausplaetze` die bebauten Plätze der Zeilen ab 4 m (`Zeilenhausplaetze`; am Partiebeginn die bebauten Parzellen ohne Spieler- und KI-Häuser), sonst wie bisher Einwohnerplätze und Kulissen der Karte. Wie bisher ein Haushalt je Hausplatz (jeHausplatz ± 1); fassen die Plätze zu wenige, gilt die alte Regel. Köln heute 137 Plätze (vorher 84), die Greybox weniger als vorher (dort die alte Regel). | 22.11.2026 |
| Haus → Platz | Jedes Haus der Einwohner (`Stadthaus.Platz`) steht auf einem Platz, der dadurch Einwohnerhaus ist (`Bauwesen.EinwohnerhausSetzen`): Ratsherren- und Bürgerhäuser am nächsten zum Markt, ohne Schmalhaus (ab 6 m, sonst der nächste), die einfachen danach im Mauerring, dann Vorstadt, dann Kern, je nächst zum Markt; ohne Würfel. Abfrage `Einwohnerschaft.HausAufPlatz(platz)`. Am Start ist so jeder bebaute Platz ab 4 m ein Einwohnerhaus; Kulissen gibt es nur aus Resten und nach der Lückenfrist (Frage 12, Empfehlung a). | 22.11.2026 |
| Umzug | Weicht ein Einwohnerhaus (`EinwohnerhausWeicht`), merkt sich das Haus den alten Ort und zieht nach dem Neubau (`ZeilenGeaendert`) in die nächste Kulisse ab 4 m, sonst auf die nächste Lücke, sonst aufs nächste Bauland (Frage 10, Empfehlung a; dafür darf `EinwohnerhausSetzen` auch einen freien Platz besetzen, die Lückenfrist entfällt). Findet es nichts, sucht es weiter (`Stadthaus.SuchtPlatz`) und zieht bei der nächsten Änderung der Zeilen ein. Die Bewohner bleiben in ihrem Haus (gleiche Nummer). | 22.11.2026 |
| KI baut an der Front | Die KI fragt für Wohnhaus und Werkstatt `KiBauorte` (`Ki/KiRivale.Zeilen.cs`): mit Zeilen `Bauen.Frontorte`, nur Stellen, deren Abriss-Geld in den Spielraum passt (Wohnhaus: Vermögen − Bau − Rücklage; Werkstatt: wie in `Expansionskandidaten` Vermögen − Preis − Fixkosten − ein Jahr Löhne − Rücklage); Rangfolge wie bisher, keine eigene Gewichtung des Abriss-Gelds (Frage 9, Empfehlung a). Ohne Frontort wie bisher `Bauorte` auf dem freien Raster (Frage 8, Empfehlung a; Übergang bis zu den Karten PR 4). Startlos und Kapazitätsprüfung (Kern) bleiben auf dem Raster. Die Baukosten des Wohnhauses vergleicht die KI ohne das Abriss-Geld der ortlosen Vorlage. | 22.11.2026 |
| Torwache | Mit den vielen Einwohnern aus der Frontlänge waren in Köln Namen knapp; ein Wächter nimmt jetzt nach zehn Würfen lieber einen Namen, den kein anderer Wächter trägt (dieselben Würfe, sonst gleich). | 22.11.2026 |
| Andockstellen | `Bauwesen.EinwohnerhausSetzen` (Kern, klein: auch freie Plätze, Frist weg). `Stadthaus` mit `Platz`, `SuchtPlatz` im `EinwohnerschaftStand` (nur geschrieben, wenn gesetzt; kein Feld in `Speicherstand.cs`, keine Datenversion). | 22.11.2026 |
| Wirtschaft | Mit Zeilen ist die Wirtschaft nicht mehr bitgleich zu ohne Einwohnerhäuser: Ein Einwohnerhaus kostet Abriss 200 statt 100 je 4 m, und die KI baut an der Front. Erwartet; Prüfsummen des Gleichheitstests ändern sich. PR 7 misst. | 22.11.2026 |
| Tests | Neu `BuergerZeilenTests` (7). `BuergerDichteTests` prüfen die Einwohnerplätze der Karte ohne Abschnitt `zeilen`; `KiStandortTests` „Gießerei am schnellsten Ort“ und `KiHafenStandortTests` ohne `zeilen` (an der Front liegt schon der erste Ort günstig), die beiden anderen mit den Bauorten der KI. | 22.11.2026 |

### Befunde der API-Prüfung (PR #696)

| Thema | Entscheidung | Datum |
|---|---|---|
| Lohngrenze | `PersonalBesetzen` zieht die Löhne aller Leute in den eigenen Betrieben ab, bevor es mit der halben Reserve vergleicht. Vorher verplante jeder Betrieb und jede Stunde dasselbe Geld neu. Nur Löhne, nicht Unterhalt, Schiffe oder Familie – davon spricht die Regel nicht. Gerechnet wird mit vollen Jahreslöhnen, auch wenn der Lohn seit dem 22.12.2026 erst ab der Einstellung zählt: vorsichtig, im nächsten Jahr ist er ganz fällig. | 22.12.2026 |
| Lehrgeld | Vor `BerufErlernen` für einen Neubau sucht die KI den Platz (`BauplaetzeOhneHandwerk`, `KiRivale.Zeilen.cs`): dieselben Stellen wie `KiBauorte`, ohne die Frage nach dem Handwerk, Spielraum nach Abzug des Lehrgelds. Ohne Platz kein Lehrgeld, nächste Suche im nächsten Jahr (wie bisher). | 22.12.2026 |
| Feind | `HatGeschadet` vergleicht ganze Namen (Betrieb, Wohnhaus, Haus) wie `Meinungswesen.Ertappt`; nur die Intrige („Ratsherr gegen Haus“) am Ende des Texts. | 22.12.2026 |
| Jahreswechsel | In der Stunde 22–23 Uhr kauft, pachtet, baut und verkauft die KI keine Betriebe: Die Uhr steht schon auf dem neuen Jahr, ein Verkauf sparte den Unterhalt des ganzen Jahres (die Löhne zahlt er seit dem Lohn ab der Einstellung), ein Kauf zahlte sofort ein volles Jahr und zählte als ganzes. Andockstelle: `Stadtwirtschaft.StundeVorbei` ruft `Stunde(jahreswechsel: …)`. | 22.12.2026 |
| Einstellen (Nutzer) | Die KI stellt niemanden ein, wenn der Betrieb heute nicht mehr arbeitet: nach Feierabend (`Betrieb.Arbeitsende`, im Wirtshaus 22 Uhr), in der Stunde des Jahreswechsels, während eines Umbaus (auch eines, der heute noch fertig wird) und wenn die Reparatur nach einem Anschlag bis zum Feierabend dauert (`KiRivale.ArbeitetHeuteNoch`). Sie fragt weiter jede Stunde und holt es um 5 Uhr bzw. in der ersten Stunde nach dem Umbau nach; Umbau und Reparatur laufen auch ohne Leute weiter. Kein Würfel, kein Feld im Spielstand. Gilt einheitlich auch für Versteck und Wache, deren Leute nachts noch etwas bewirken: Verlieren sie abends alle, bleiben sie bis 5 Uhr leer. | 23.12.2026 |
| Umzug vor der Mauer (Nutzer) | Der Abstand der Einzelhäuser (4 m) gilt auch, wenn ein Haushalt auf ein freies Stück (Lücke oder Bauland) neben ein Haus eines Spielers oder KI-Hauses zieht: Solche Stücke werden übergangen (`Bauwesen.FreiNebenNeubau`, auch in `EinwohnerhausSetzen`). Er nimmt den nächsten anderen Platz oder sucht weiter wie bisher. Schon stehende Häuser, auch in alten Spielständen, bleiben. | 23.12.2026 |
| Tests | Neu `KiApiBefundeTests` (11), Umzug vor der Mauer in `ApiBefundeBauenTests`. | 23.12.2026 |

### Hafen in Warenwahl, Förderung, Karrenkauf und Pacht (Branch `spiel-ki/hafen-rechnung-cloud`)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufschlag | Warenwahl (`ProduktWert`, `SchankwertJeArbeitsminute`) und `FoerderungAufteilen` rufen `Kalkulation.GewinnJeArbeitsminute` mit Betrieb auf, also mit `Stadtwirtschaft.HafenFaktor`: derselbe Wert wie im Bedienfeld des Spielers und bei Ausbau und Karren der KI. Im Winter (Hafen zu) und am Marktplatz ist er 1. In einer Schänke mit `ki.schaenke` nur auf den Teil, den der Karren verkauft. | 23.12.2026 |
| Karrenkauf | `KiRivale.Durchfluss` rechnet die Fahrt zum Hafen, wenn er näher liegt, im Mittel der Jahre wie die Bauortwahl (`ErwarteteRundfahrt`: 3/4 Hafen, 1/4 Marktplatz, dazu das Verweilen). Ohne Aufschlag, weil der schon im Wert je Arbeitsminute steckt. Wohin der Karren fährt, entscheidet weiter der Kern nach der Zeit; „zahlt besser, liegt aber weiter“ gibt es im Kern nicht, die KI rechnet es darum auch nicht. | 23.12.2026 |
| Pacht | `UmlandSchaetzen` rechnet ebenso (`FahrzeitZumHafenDerLiegenschaft`) und zählt den Aufschlag, wenn der Rohstoff Ausfuhrware ist. Heute ohne Wirkung: Auf keiner mitgelieferten Karte liegt eine Liegenschaft näher am Hafen als an einem Markt (nachgerechnet), und kein Rohstoff ist Ausfuhrware – dasselbe gilt für `FoerderungAufteilen`. | 23.12.2026 |
| Unverändert | `Werkstattwesen.Durchfluss` (Kern) rechnet weiter zum Marktplatz; er dient dem Kern nur für mehr Lager (`LagerMehrgewinn`), dort kürzt sich die Fahrt fast heraus. Keine Werte, kein Feld im Spielstand, keine Andockstelle. | 23.12.2026 |
| Tests | Neu `KiHafenRechnungTests` (5), alle fünf scheitern mit dem alten Code. Für das Umland rechnen sie mit Köln ohne Neumarkt und Heumarkt. Kein alter Sollwert geändert. | 23.12.2026 |

### Vorsorge gegen Diebe (Branch `spiel-ki/tuer-vorsorge`)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Frage TP-3 (Punkt 15 der 25 offenen Punkte): „Sollen Rivalen ab etwa 1.000 Gulden Lagerwert vorsorglich eine bessere Tür kaufen?“ Antwort des Nutzers, wörtlich: „Anders, Nach einem bestimmten Zufallswert und Schwierigkeitsstufe, ja.“ Damit ist auch der offene Punkt „Teure Ware im Lager schützen“ (PR #232) erledigt. | 25.12.2026 |
| Regel | Zum Jahresende würfelt jedes KI-Haus einmal, ob es vorsorgt (Chance nach `KiStaerke`: Leicht 10 %, Normal 30 %, Schwer 70 %) und ab welchem Lagerwert (1.000 Gulden ± 30 %, gleichverteilt). Trifft der Wurf, kauft es für jeden Stadtbetrieb, in dem mindestens so viel Wert liegt, eine Verstärkte Eichentür. Die Tür nach einem Raub (`EinrichtungKaufen`) bleibt daneben, wie sie war. | 25.12.2026 |
| Lagerwert | Es zählt nicht das ganze Lager, sondern was eine Bande auf einmal forttragen kann (`Unterwelt.MoeglicheBeute`, die zwölf teuersten Stück) – wie im Versuch, auf den sich die Frage bezog. Ein Lager voll billiger Ware löst nichts aus. Die Kasse eines Geldleihers zählt nicht: Dort holen Diebe höchstens 500 Gulden auf einmal. | 25.12.2026 |
| Geld | Gekauft wird als Letztes am Jahresende, nach allem, was sich bezahlt macht, und nur wenn danach die Reserve der Einrichtung bleibt (`reserveFaktor` 2 × `KiProfil.Reserve`: 4.500 / 3.000 / 2.250 Gulden auf Leicht / Normal / Schwer). Nicht in Not, nicht wenn die Vorsichtige auf den Stand spart. | 25.12.2026 |
| Zufall | Eigene `Zufallsquelle` aus Startwert der Partie, Salz, Nummer des Hauses und Jahr (gebaut wie „Vorrat auf Verdacht“): kein anderer Wurf verschiebt sich, nichts davon im Spielstand, nach dem Laden gleich. Derselbe Wurf gilt für alle Stärken, nur die Chance ist anders. | 25.12.2026 |
| Wächter | Unverändert: erst nach einem Angriff. | 25.12.2026 |
| Andockstellen | `wirtschaft.json`: neuer Teil `ki.tuervorsorge` (`abLagerwert`, `streuung`, `chanceLeicht`, `chanceNormal`, `chanceSchwer`), **Datenversion 115** (114 gehört `kern/rivalen-startplatz`; für diesen Auftrag freigegeben), ohne den Teil rechnet der Kern bitgleich wie davor. `KiProfil.Tuervorsorge` (Chance, null = Normal, dann nicht im Spielstand) und eine Zeile in `Partiebesetzung.Profil`. | 25.12.2026 |
| Menühinweis | Dass Rivalen ihr Lager selten, manchmal oder meistens sichern, schreibt `kern/rivalen-startplatz` in den Hinweis zur Stärke. Dieser Zweig kommt deshalb vor ihm in den PR. | 25.12.2026 |
| Tests | Neu `KiTuervorsorgeTests` (13): Chance je Stärke, sieben Häuser würfeln verschieden, Kauf ab und kein Kauf unter der Schwelle, billige Ware, kein Kauf ohne Geld, mehrere Betriebe (die wertvollsten zuerst, bis das Geld nicht mehr reicht; der Umlandbetrieb hält nichts auf), Vorrang der anderen Stücke, Not und Sparen, Chance 0 und ohne Abschnitt, gleicher Zufall, Speichern und Laden, Chance in der Partie, Datenprüfung. `HafenRuhtTests` (bitgleich mit einem früheren Kern) rechnet ohne den Teil. | 25.12.2026 |

## Messungen

Neue Messungen der Spiel-KI stehen hier (mit main-Commit), nicht mehr in `docs/WIRTSCHAFTSMODELL.md`. Ältere: dort bis §42 (Taschendiebe, PR #69).

### Wagemutige KI gedämpft (PR #587)

Gemessen auf main `5203581` (Datenversion 101, nach PR #585) + dieser PR, `messen bericht 20 30` (alle Teile, 1.740 Partien, NAS 4 Kerne), gegen main `5203581`. Mittel des Zuwachses (ausgewogen) unverändert 24.415 Gulden; nur die Zeilen „wagemutig geführt“ ändern sich (die KI-Häuser der Partien spielen ausgewogen).

| Beruf, wagemutig geführt | J20 gg. Mittel | Jahre bis Bürger | Gericht je Jahr | Gaunerei je Jahr | Amt je Jahr |
|---|---|---|---|---|---|
| Schmied | −39 → **−15 %** | 11,2 → 10,2 | −290 → −123 | −105 → +24 | 51 → 87 |
| Tischler | −38 → **−22 %** | 12,8 → 11,8 | −290 → −163 | −72 → +26 | 38 → 52 |
| Steinmetz | −35 → **−13 %** | 11,1 → 10,4 | −280 → −160 | −134 → +10 | 42 → 68 |
| Alchimist | −36 → **−11 %** | 12,5 → 10,0 | −244 → −111 | −83 → +15 | 41 → 79 |
| Wirt | −15 → **+5 %** | 12,5 → 11,0 | −216 → −162 | −84 → +57 | 49 → 65 |
| Prediger | −34 → **−7 %** | 10,9 → 10,2 | −312 → −114 | −105 → −4 | 40 → 87 |
| Dieb | −21 → **−15 %** | 11,9 → 9,0 | −1.006 → −1.091 | −70 → +46 | 3 → 12 |
| Parfumeur | −34 → **−12 %** | 10,6 → 9,4 | −261 → −144 | −96 → +24 | 40 → 85 |
| Geldleiher | −14 → **+6 %** | 10,2 → 9,1 | −336 → −181 | −71 → +22 | 54 → 85 |
| Gardist | −37 → **−12 %** | 9,5 → 8,7 | −325 → −192 | −56 → +71 | 30 → 67 |

- Nach dem Befund der Prüfung (Wert des Diebstahls wie beim Gericht) Abschnitt 1 erneut gemessen (`--teile=1`, 900 Partien): nur Schmied, Alchimist und Prediger ändern sich um höchstens einen Prozentpunkt; die Tabelle zeigt diesen Stand, die übrigen Abschnitte sind aus dem vollen Lauf davor.
- Alle zehn Berufe wagemutig in −22 bis +6 % und 8,7–11,8 Jahren bis Bürger (Ziel: nicht unter −20 bis −25 %, 8–12 Jahre). Zum Vergleich ausgewogen auf main: Gericht ≈ −150, Gaunerei ≈ +30 im Jahr.
- Vorprobe auf main `fa9585e9` (vor PR #585, gleiche Befehle): wagemutig −44…−18 % → −25…0 % (Dieb −1 %, Geldleiher +47 % noch ohne die Bremse des Kerns).
- Taten (Diagnose auf `fa9585e9`, 300 Partien wagemutig): Banden 1.015 (davon Einbruch ins Wohnhaus 909, Diebstahl 106), Hetzschrift 526, Giftanschlag 35; vorher schon in 60 Partien 516 Banden, 689 Hetzschriften und 40 Anschläge. Schuldsprüche gegen die Wagemutige ≈ 0,7 statt 1,8 je Partie.
- Übrige Abschnitte unverändert (KI-Stärke, Häuser, Gauner), bis auf Dieb wagemutig mit Wachhaus (Gewinn 2.801 → 2.874) und den Karrenverkauf (542 → 546 Karren ohne Fahrt).

### Befunde der API-Prüfung (PR #696)

Gemessen auf main `231e5fc1a` (vorher) gegen main `231e5fc1a` + dieser PR, `messen 20 20 greybox` (20 Partien, 20 Jahre). Nur mit der Lohngrenze laufen 5 von 20 Partien anders, mit allen vier Änderungen 9 von 20. Mittel vorher → nur Lohngrenze → alle:

| Größe | vorher | nur Lohngrenze | alle |
|---|---|---|---|
| Vermögen Eichwald | 72.887 | 72.887 | 72.887 |
| Vermögen Kieselbach | 48.343 | 47.216 | 49.079 |
| Vermögen des Spielers (passiv) | 57.309 | 56.791 | 56.838 |
| Betriebe gekauft oder gepachtet / Werkstätten neu gebaut (Summe) | 134 / 82 | 133 / 82 | 133 / 81 |
| Stand am Ende: Bürger / Patrizier / Edler | 1 / 26 / 33 | 1 / 25 / 34 | 1 / 25 / 34 |
| Bankrott | 0 | 0 | 0 |

Kein erkennbarer Trend: Die Unterschiede kommen aus den wenigen Partien, die anders laufen. Den Balancing-Bericht (`messen bericht`) gab es dazu nicht.

### Hafen in Warenwahl, Förderung, Karrenkauf und Pacht (Branch `spiel-ki/hafen-rechnung-cloud`)

Gemessen auf main `a94f23d1` (vorher) gegen main `a94f23d1` + dieser Branch, Datenversion 110, Cloud-Container mit 4 Kernen. Je Karte 660 Partien zu 20 Jahren mit denselben 60 Startwerten (101 bis 6060): je Startwert zehn Partien mit einem Haus mit einem Betrieb (jeder Beruf einmal, KI-geführt, ausgewogen) und eine mit ausbauendem Schmied, dazu alle KI-Häuser der Karte. Gerechnet mit `Messpartie.Spielen` und einem Messwerkzeug, das nicht im Repository liegt (es schreibt je Haus, Betrieb und Jahr eine Zeile, die der Bericht nicht hat).

- **Greybox:** alle 660 Partien Zeichen für Zeichen gleich (Häuser, Betriebe je Jahr, Meldungen), ebenso `messen 30 20 greybox` und `messen bericht 20 20 --teile=1,5 --karte=greybox`. Dort liegt kein Betrieb näher am Hafen.
- **Köln:** 118 von 660 Partien enden gleich, die übrigen laufen auseinander. Reinvermögen nach 20 Jahren und Jahre bis Bürger (Reinvermögen 10.000, nur wer ihn erreicht), nach dem Startberuf. „±“ beim Vermögen ist die Streuung der Häuser, beim Unterschied der Standardfehler der gepaarten Differenz, nach Startwert gebündelt:

| Beruf (Köln) | KI-Häuser vorher | nachher | Unterschied | Jahre bis Bürger | ein Betrieb vorher | nachher | Unterschied | Jahre bis Bürger |
|---|---|---|---|---|---|---|---|---|
| Alchimist | 52.292 ± 28.561 | 52.652 | +0,7 ± 0,5 % | 11,85 → 11,82 | 28.491 ± 10.255 | 28.923 | +1,5 ± 1,0 % | 10,53 → 10,72 |
| Dieb | 61.334 ± 25.757 | 61.183 | −0,2 ± 0,2 % | 12,64 → 12,63 | 28.096 ± 7.457 | 28.314 | +0,8 ± 0,6 % | 8,88 → 8,86 |
| Gardist | 72.375 ± 9.247 | 72.346 | −0,0 ± 0,2 % | 10,43 → 10,42 | 32.687 ± 4.646 | 32.410 | −0,8 ± 0,5 % | 8,30 → 8,30 |
| Geldleiher | 35.963 ± 9.782 | 35.799 | −0,5 ± 0,5 % | 10,06 → 10,04 | 34.077 ± 6.180 | 34.338 | +0,8 ± 0,6 % | 9,25 → 9,25 |
| Parfumeur | 60.537 ± 27.271 | 60.035 | −0,8 ± 0,6 % | 12,07 → 12,13 | 26.650 ± 12.374 | 27.396 | +2,8 ± 2,0 % | 9,56 → 9,64 |
| Prediger | 70.635 ± 23.030 | 70.695 | +0,1 ± 0,4 % | 9,25 → 9,24 | 39.582 ± 13.446 | 39.108 | −1,2 ± 1,7 % | 8,80 → 8,80 |
| Schmied | 59.476 ± 27.550 | 59.108 | −0,6 ± 0,6 % | 11,33 → 11,35 | 26.452 ± 11.019 | 25.857 | −2,2 ± 1,5 % | 9,69 → 9,85 |
| Steinmetz | 65.682 ± 27.234 | 65.189 | −0,8 ± 0,5 % | 10,58 → 10,55 | 29.045 ± 11.426 | 28.866 | −0,6 ± 1,6 % | 9,20 → 9,17 |
| Tischler | 34.894 ± 20.311 | 34.696 | −0,6 ± 0,7 % | 14,15 → 14,17 | 22.862 ± 9.182 | 22.911 | +0,2 ± 1,7 % | 11,67 → 11,74 |
| Wirt | 51.234 ± 29.476 | 51.366 | +0,3 ± 0,5 % | 12,54 → 12,60 | 26.815 ± 12.440 | 26.070 | −2,8 ± 1,3 % | 11,43 → 11,30 |
| **alle** | 56.191 ± 26.892 | 56.068 | −0,2 ± 0,1 % | 11,48 → 11,49 | 29.476 ± 11.112 | 29.419 | −0,2 ± 0,4 % | 9,72 → 9,75 |

Kein Beruf ändert sich um mehr als 3 %, keine Änderung ist größer als etwa zwei Standardfehler. Schon vorher und unverändert außerhalb von 8 bis 12 Jahren: die KI-Häuser Tischler, Dieb, Wirt und Parfumeur in Köln (12,1 bis 14,2 Jahre) sowie Tischler, Parfumeur, Wirt und Alchimist in der Greybox (12,7 bis 13,2). Das Haus mit einem Betrieb liegt mit jedem Beruf auf beiden Karten zwischen 8,3 und 11,7 Jahren. Kein Bankrott.

| Köln, je Haus bzw. Partie | vorher | nachher |
|---|---|---|
| Betriebe / Karren je Haus im Jahr 20 | 4,017 / 7,663 | 4,013 / 7,656 |
| davon Handkarren / Pferdekarren / Großer Pferdekarren | 1,20 / 2,13 / 4,33 | 1,20 / 2,14 / 4,32 |
| neu dazugekommene Werkstätten, davon näher am Hafen | 6.690, 1.198 | 6.677, 1.198 |
| Karren gekauft / getauscht je Partie | 35,45 / 8,24 | 35,39 / 8,22 |
| Ware umgestellt je Partie | 106,5 | 105,9 |
| Werkstätten näher am Hafen: Stillstand, Umsatz, Gewinn im Jahr | 12,2 %, 5.721, 2.291 | 12,1 %, 5.729, 2.299 |
| Umlandbetriebe näher am Hafen | 0 | 0 |

87 % der neuen Werkstätten stehen am selben Ort wie vorher; die Regel der Bauortwahl ist unverändert, die übrigen folgen aus dem anderen Verlauf der Partien. Gegenprobe mit `messen bericht 20 20 --teile=1,5 --karte=koeln`: KI-Häuser 55.162 → 55.305, Bezug 60.927 → 61.237, KI ÷ Bezug (Median) 0,89 → 0,83; „Schwer“ KI-Häuser 69.328 → 69.325, Bezug 58.392 → 59.776, Median 1,19 → 1,11 (je 20 Partien, das Verhältnis streut stark).

### Stillstand nach dem Karrenkauf (Untersuchung, nichts umgebaut)

Gemessen auf main `a94f23d1` + diesem Branch, Köln und Greybox, 20 Jahre, Startwerte 101 bis 1212 (264 Partien): 6.586 Karrenkäufe zum Jahresende ohne Ausbau im Folgejahr. s = Stillstand im Vorjahr, q = Durchfluss nachher ÷ vorher. Das übernächste Jahr zählt nur Betriebe, die bis dahin keinen Karren mehr kauften oder tauschten (also eher die gut versorgten).

| Käufe | Zahl | vorher | geschätzt | Folgejahr | übernächstes: geschätzt / gemessen |
|---|---|---|---|---|---|
| alle | 6.586 | 39,6 % | 9,8 % | 13,3 % | 7,7 / 8,1 % |
| Werkstatt, 1. Jahr des Betriebs | 1.048 | 56,1 % | 13,8 % | 18,2 % | 6,6 / 7,4 % |
| Werkstatt, 2. Jahr | 480 | 35,3 % | 11,2 % | 24,2 % | 13,2 / 13,5 % |
| Werkstatt, ab 3. Jahr | 1.568 | 30,3 % | 7,4 % | 16,0 % | 7,6 / 15,2 % |
| Umland, 1. Jahr | 965 | 41,0 % | 6,2 % | 13,8 % | 3,6 / 5,6 % |
| Umland, 2. Jahr | 1.448 | 44,4 % | 10,7 % | 9,4 % | 7,7 / 4,2 % |
| Umland, ab 3. Jahr | 1.077 | 31,7 % | 11,1 % | 4,6 % | 9,5 / 2,8 % |

Befund: Der Hinweis stimmt, der Grund nur zum Teil. Anlaufverluste zeigt das Umland im ersten Jahr. Bei Werkstätten bleibt der Fehler auch bei alten Betrieben und im übernächsten Jahr: Ein Teil ihres Stillstands geht mit mehr Karren nicht weg.

| Schätzer, mittlerer Fehler / mittlerer Betrag im Folgejahr (Prozentpunkte) | Werkstatt | Umland | Gegenprobe Werkstatt |
|---|---|---|---|
| heute s ^ q | −7,8 / 12,6 | +0,4 / 8,3 | −7,0 / 12,3 |
| s ^ (1 + 0,6 × (q − 1)) | −2,8 / 11,1 | +6,4 / 10,6 | −2,2 / 11,3 |
| s ÷ q | −5,3 / 10,2 | +4,6 / 10,0 | −5,1 / 9,8 |

Vorschlag: 0,6 nur für Werkstätten, das Umland wie heute. Die Gegenprobe rechnet mit Startwerten, die bei der Wahl der 0,6 nicht dabei waren (1313 bis 6060, 11.707 Käufe). Probeweise eingebaut (nicht in diesem Branch), 60 Startwerte je Karte gegen diesen Branch: Vermögen der KI-Häuser Köln +0,2 ± 0,2 %, Greybox +0,7 ± 0,3 %; Haus mit einem Betrieb +0,4 ± 0,5 % und +1,1 ± 0,5 %, größte Änderung eines Berufs +3,7 % (Tischler mit einem Betrieb, Köln); Karren je Haus 7,66 → 7,60 und 7,15 → 7,12, etwas mehr Große Pferdekarren statt Pferdekarren.

### Vorsorge gegen Diebe (Branch `spiel-ki/tuer-vorsorge`)

Gemessen auf main `9d663b444` + diesem Branch, 1.224 Partien je Stand aus 32 Startwerten in Köln und 42 in der Greybox (n × 101), je 20 Jahre: 876 mit einem Spieler, der nie selbst einbricht (höchstens eine angeheuerte Bande im Jahr, wie jeder Rivale), und 348 mit einem, der es als Dieb tut. `messen tuer`; Tabellen und Rechenweg stehen auf Auftrag in `docs/WIRTSCHAFTSMODELL.md`, „Rivalen sorgen gegen Diebe vor“, weil neue Werte dazugehören. Kurz, vorher → nachher mit 95-%-Bereich:

| Stärke | Raub je Rivale und Jahr, Spieler bricht nie ein | Raub, Spieler bricht selbst ein | Rivalen mit Tür auf Vorrat in 20 Jahren (nie / selbst) | Reinvermögen je Rivale (nie) | Einkommen des fleißigen Diebs (jede Nacht ein Einbruch) |
|---|---|---|---|---|---|
| Leicht | 42 → 40, −6 % [−9 … −2] | 148 → 146, −1 % [−3 … 0] | 17 / 9 % | 0 % [0 … 0] | 0 % [0 … 0] |
| Normal | 43 → 39, −10 % [−17 … −2] | 146 → 145, 0 % [−4 … +4] | 42 / 18 % | 0 % [−1 … 0] | 0 % [−1 … +1] |
| Schwer | 45 → 30, −35 % [−42 … −27] | 142 → 134, −5 % [−10 … −1] | 64 / 35 % | 0 % [−1 … +1] | −1 % [−2 … 0] |

Bricht der Spieler selbst ein, hilft die Vorsorge den Rivalen kaum: Nach dem ersten Raub kaufen sie die Tür ohnehin. Bei den zehn Berufen des Spielers ist kein Unterschied messbar (zusammen +0,3 % [−0,7 … +1,2]), auch kein Ausweichen der Diebe auf ihn (−2 % [−8 … +4]). Über Bankrotte sagt die Messung nichts: vorher wie nachher dieselben 14 Fälle, aber nur 5 verschiedene Häuser.
