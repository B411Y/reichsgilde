# Bereich spiel-ki – Archiv der älteren Entscheidungen

Hier stehen die Entscheidungs- und Messabschnitte, die vor dem 25.10.2026 abgeschlossen wurden (Stand 29.10.2026), dazu die bis PR #274 (31.10.2026; Stand 9.11.2026), **wörtlich** aus [../spiel-ki.md](../spiel-ki.md) verschoben. Offene Punkte und die aktuellen Entscheidungen stehen in der Bereichsdatei selbst. Neue Einträge gehören dorthin, nicht hierher.

## Entscheidungen (älter)

### KI-Häuser im Rat (PR #73)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wahl nach Charakter | **Vorsichtig** bleibt beim Amtsinhaber, außer der hat dem Haus geschadet. **Ausgewogen** wählt den Ungefährlichsten: Ratsherr vor schwachem Haus vor starkem Haus (Reinvermögen). **Wagemutig** stimmt nie für das führende Haus, sonst wie ausgewogen. Ersetzt „Häuser im Rat wählen den bisherigen Inhaber“ (Archiv §3a). | 16.10.2026 |
| Geschadet | Ein Haus hat der KI geschadet, wenn sie einen **Beweis** für eine Tat hält, die einen ihrer Betriebe oder ihr Haus betraf. Es gilt dann immer als gefährlichster Kandidat. Die KI sieht nur, was auch der Spieler sieht. | 16.10.2026 |
| Prognose | Die **Wahlprognose** zählt die Stimmen der KI-Häuser nach derselben Regel mit. | 16.10.2026 |
| Spielerhaus | Das Haus des Spielers stimmt **vorerst weiter für den Amtsinhaber**, bis es Abstimmen von Hand gibt (offener Punkt bei Kern und Oberfläche). | 16.10.2026 |

### Wohnhaus und Sparen (PR #82)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zeitpunkt | Fehlt für den nächsten Stand ein größeres Wohnhaus, baut die KI es erst, wenn sie **danach noch über der Schwelle** liegt (Reinvermögen − Ausbau ≥ Schwelle) und Ausbau, Gebühr und Reserve **bar** bezahlen kann. Der Ausbau senkt das Reinvermögen; früher gebaut, fiel sie unter die Schwelle und wartete Jahre. | 16.10.2026 |
| Sparen | Ab **80 % des Standziels** (Schwelle + nötiger Ausbau) spart die KI nach Charakter: **vorsichtig** keine Expansion und kein Werkstattausbau, **ausgewogen** keine Geschenke an Ratsherren, **wagemutig** halb so viele **bezahlte** Gaunerstücke (Banden). Die eigenen Diebe kosten nichts und bleiben beim vollen Budget. | 16.10.2026 |
| Reinvermögen | Dass das Haus nicht zum Reinvermögen zählt, trifft auch den Spieler – als offener Punkt an den Kern. | 16.10.2026 |

### Wegzeiten der Einwohner (PR #80)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wegzeiten | **Stadt 30 ± 10, Tor 40, Umland 50 Minuten, Abmarsch 0–9 Minuten** nach der vollen Stunde (vorher 10 ± 5 / 15 / 30, Abmarsch 0–10). Passt zum Gehtempo der Passanten (~2,5 m/s) und den Weglängen im Gassennetz (Wunsch der Darstellung, PR #74). Spätestens 59 Minuten nach der Stunde ist jeder da. | 16.10.2026 |

### KI-Häuser handeln nicht von Hand (PR #86)

| Thema | Entscheidung | Datum |
|---|---|---|
| Handel von Hand | Die KI-Häuser **halten keine Ware zurück und kaufen nicht von Hand ein**; Verkauf und Zutaten bleiben beim Verwalter. Zurückhalten bei niedrigem Preis wurde gebaut und gemessen: Es kostet die KI Geld (siehe Messung). Den Preis drücken meist die KI-Häuser selbst, zurückgehaltene Ware drückt ihn beim Freigeben ein zweites Mal, und gegen einen fremden Preissturz wechselt die KI schon heute stündlich das Produkt. Einkauf von Hand kostet +10 % und hebt den Preis. | 16.10.2026 |
| Wiedervorlage | Neu prüfen, wenn sich das Preismodell ändert (Elastizität über 1, längere Erholung, mehrere Märkte) oder ein Preiskampf gegen den Spieler gewünscht ist. | 16.10.2026 |

### Warenkorb je Volk und Rolle (PR #91)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gruppen | Je **Handwerk** eine Warengruppe (Beruf der herstellenden Betriebsart): Schmiedewaren, Holzwaren, Steinwaren, Arzneien (mit Kräuterschnaps), Duftwaren, Speis und Trank, Kirchenbedarf. Es zählen die Waren aus `kopplung.marktTypen`. | 16.10.2026 |
| Wirkung | **Volk → Gruppe** (Zwerge Schmiede- und Steinwaren ×1,5; Elben Duft und Arznei ×1,5; Halblinge Speis und Trank ×1,5, Holzwaren ×1,3; Menschen Kirchenbedarf ×1,2). **Rolle → Preisklasse** (günstig unter 150, teuer ab 250 Gulden Grundpreis): Arme (Tagelöhner, Knecht, Hirte, Feldarbeiter, Holzsammler, Bettler) günstig ×1,15, teuer ×0,85; Ratsherren und Bürgersöhne günstig ×0,85, teuer ×1,3; Mönche Kirchenbedarf ×2. Halblinge-Holz und die schwächeren Preisklassen (statt ×1,5/×0,5) nach der ersten Messung, damit das Volk sichtbar bleibt. | 16.10.2026 |
| Rechnung | Gezählt werden die Einkaufenden der letzten 17 Stunden (Ring wie beim Marktfaktor). Mittlere Neigung je Ware ÷ Maßstab, begrenzt auf **1 ± 10 %**; der Maßstab wird so gesucht, dass die Nachfrage der Stadt in Gulden (Nachfrage × Grundpreis) gleich bleibt. Faktor auf die Nachfrage = Marktfaktor × Warenkorb. | 16.10.2026 |
| Kalibrierung | **Feste Neigung**, nicht gegen ein gelerntes Übliches: Die Standardstadt bekommt eine dauerhafte Färbung. Der Kern kalibriert nach (offener Punkt dort). | 16.10.2026 |
| Anzeige | Öffentliche Abfragen `Warenkorbfaktor(ware)` und `Warengruppe(ware)`; Anzeige im Marktfenster als offener Punkt bei der Oberfläche. | 16.10.2026 |

### KI kauft Leerstand, baut neu und verkauft Betriebe (PR #108)

| Thema | Entscheidung | Datum |
|---|---|---|
| Leerstand kaufen | Nur bei Bedarf: wenn das Haus für den nächsten Stand ein größeres Wohnhaus braucht und der Leerstand günstiger ist als Ausbau oder Neubau. Kein Kauf als reines Schnäppchen. Entschieden vom Nutzer. | 17.10.2026 |
| Vorrang des Spielers | Die KI kauft einen Leerstand erst, wenn er ein ganzes Spieljahr leer stand. Entschieden vom Nutzer. | 17.10.2026 |
| Leerstand abreißen | Die KI reißt keinen Leerstand ab. | 17.10.2026 |
| Werkstatt neu bauen | Gleichwertig zum Kauf einer freien Werkstatt, gewählt wird nach der Rechnung (das Baujahr ohne Einnahmen zählt mit). Kein Platz wird für den Spieler freigehalten. Entschieden vom Nutzer. | 17.10.2026 |
| Wohnhaus neu bauen | Stadtpalais und Stadthof gibt es nur als Neubau (Kern) – die KI baut sie neu, wenn kein passender Leerstand günstiger ist. | 17.10.2026 |
| Betriebe verkaufen | Die KI verkauft einen Betrieb, der zwei Jahre in Folge Verlust macht, und verkauft vor dem Bankrott, wenn das Bargeld nicht mehr reicht. Entschieden vom Nutzer. | 17.10.2026 |
| Wahl des Wohnhauses | In `WohnhausBeschaffen`: ein Leerstand, der ein Jahr leer steht (`Bauen.LeerSeit`), groß genug ist, den der Stand erlaubt und der weniger kostet als der Ausbau (bis Steinhaus) bzw. der Neubau (Stadtpalais, Stadthof) – sonst der Ausbau, sonst der Neubau. Leerstand und Ausbau wie bisher erst über der Schwelle mit Kosten, Gebühr und Reserve in bar. | 17.10.2026 |
| Neubau des Wohnhauses | Weil er zwei Jahre dauert, beginnt die KI schon ab **80 % der Schwelle** (wie beim Sparen) und braucht dafür nur Baukosten und Reserve bar; der Hauswert zählt sofort zum Reinvermögen. Steht ein billigerer passender Leerstand, der noch kein Jahr leer oder noch nicht bezahlbar ist, **wartet** sie auf ihn. Platz: der erste aus `Bauen.Bauorte` (frei gewordene Bauplätze zuerst). Beim Ausbau-Niveau wartet sie nicht auf einen jungen Leerstand – der Ausbau dauert nur 4 Stunden. | 17.10.2026 |
| Neubau der Werkstatt | In `Expandieren` stehen neben den freien Liegenschaften alle Werkstätten der Stufe 1, die der Stand erlaubt (`Neubauten`). Kosten = Preis + Lehrgeld + **erwarteter Gewinn × Bauzeit** (das Baujahr ohne Einnahmen); dieselbe Amortisation und Reihenfolge wie beim Kauf. Bei gleichem Preis gewinnt so der Kauf. Platz: die gültige Stelle, die dem Marktplatz (Ursprung der Karte) am nächsten liegt. Findet sie keinen, versucht sie es im nächsten Jahr wieder. Eine Werkstatt im Bau zählt zu den Betrieben (`Baustellen`), auch für „Werkstatt zum Handwerk“. | 17.10.2026 |
| Rechenzeit | `Bauen.Bauorte` (≈ 25 ms) fragt die KI nur zu ihrer **Baustunde** (3., 6., 9. … Stunde des Tages, je Haus eine andere), nur wenn sie wirklich bauen will, und höchstens einmal je Stunde. Gewinnt ein Neubau, wartet sie bis zur Baustunde, statt etwas Schlechteres zu kaufen. | 17.10.2026 |
| Verlustjahr | Ein ganzes Jahr (`Betriebsrechnung.Ganzjaehrig`), in dem **Gewinn + Änderung des Lagerwerts** (Lager zum Grundpreis, zum Jahresende gemerkt) negativ ist. Ohne das Lager verkaufte die erste Messung die ausgebauten Hauptwerkstätten, die teure Zutaten auf Vorrat kaufen (19 Verkäufe statt 3). Ein angebrochenes Jahr zählt nicht und unterbricht nicht; ein Jahr ohne Verlust setzt zurück. Wache, Geldleiher und Dieb verkauft die KI nicht wegen Verlust – Kopfgeld, Kreditzinsen und nächtliche Beute stehen nicht (ganz) in ihrer Rechnung. | 17.10.2026 |
| Notverkauf | Hat der Kämmerer `jahreBisBankrott − 1`-mal gemahnt und ist ab der Jahresmitte die Hochrechnung des Reinvermögens zum Jahresabschluss negativ (heute + bisheriger Betriebsertrag hochgerechnet − Löhne, Unterhalt, Haushalt, die erst am Jahresende fällig werden), verkauft die KI je Stunde den Betrieb mit dem schlechtesten Gewinn, der etwas einbringt. In Not (gemahnt und Reinvermögen minus offene Kosten negativ) kauft und baut sie nichts. Verkäufe macht auch der Verwalter aus dem Kerker. | 17.10.2026 |
| Keine Schleife | Nach einem Verkauf meidet die KI **Handwerk und Ort** (z. B. Schmied/Werkstatt) **5 Jahre** (`SperreNachVerkauf`): kein Kauf, kein Neubau, auch nicht über „Werkstatt zum Handwerk“. Gemerkt im `RivaleStand` (`Verlustjahre`, `Lagerwert`, `Gesperrt`, `KeinWerkstattplatzJahr`); alte Spielstände laden ohne sie. | 17.10.2026 |

### Gaunerstücke gegen Wohnhäuser (PR #119)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wer | **Einbruch** ins Wohnhaus nutzt jedes KI-Haus, das Gaunerstücke nutzt (ausgewogen selten und nur gegen Häuser vor ihm, wie Diebstahl und Sabotage). **Brandstiftung** nur die Wagemutige, wie Überfall und Erpressung. Entschieden vom Nutzer. | 18.10.2026 |
| Wert | Einbruch = `Unterwelt.ErwarteterHausgewinn` (Bargeld × Chance − Kosten, kein Hehler). Brandstiftung wie Sabotage: **halbe Reparatur** beim Gegner × Chance − Kosten (`Brandschaden`, `ErfolgschanceWohnhaus`); das fehlende Ansehen zählt nicht mit. Entschieden vom Nutzer. Beide stehen in derselben Liste wie die Stücke gegen Betriebe, das Beste gewinnt. | 18.10.2026 |
| Wann es sich lohnt | Einbruch erst ab dem Bürgerhaus (Fachwerkhaus: höchstens 300 Beute × 0,6 < 200 Kosten), Brand erst ab dem Stadtpalais (Steinhaus: 800 × 0,5 × 0,5 = 200 < 300). Ein Haus, das vom letzten Brand noch beschädigt ist, steht nicht zur Wahl (der Kern lehnt den Auftrag ab). | 18.10.2026 |

### Verlustjahre, Notverkauf und Sparziel (PR #123)

| Thema | Entscheidung | Datum |
|---|---|---|
| Jahre ohne Personal | Stand ein Betrieb mindestens **ein Viertel der Stunden** des Jahres ganz ohne Personal (meist fehlte das Geld für Löhne), zählt sein Jahr **nicht als Verlustjahr** und unterbricht die Folge nicht – wie ein angebrochenes Jahr. Kurze Lücken (eine Stunde nach dem Kauf, ein Statutwechsel) ändern nichts. Gezählt in `KiRivale.Stunde`, gemerkt im `RivaleStand` (`StundenOhnePersonal`). Entschieden vom Nutzer. | 18.10.2026 |
| Notverkauf | Vor dem Bankrott verkauft die KI unter den Betrieben, deren Verkauf das Minus zum Jahresabschluss **allein deckt**, den mit dem schlechtesten Gewinn. Reicht keiner allein, wie bisher den schlechtesten, und in der nächsten Stunde den nächsten. Was ein Verkauf bringt (`Verkaufswirkung`): Erlös + Löhne und Unterhalt, die zum Jahresende entfallen − was der Betrieb im Rest des Jahres noch eingebracht hätte. Entschieden vom Nutzer. | 18.10.2026 |
| Sparziel | Geprüft: `Standziel` = Schwelle passt. Der Hauswert zählt seit Kern PR #85 ganz zum Reinvermögen (Ausbau, Neubau und Leerstand tauschen Bargeld gegen Hauswert), nur die Gebühr senkt es. Ab 80 % der Schwelle spart die KI, und Ausbau, Gebühr und Reserve müssen bar da sein – die Messung zeigt kein Haus, das jahrelang spart, ohne aufzusteigen. Ersetzt „80 % des Standziels (Schwelle + nötiger Ausbau)“ aus PR #82. | 18.10.2026 |

### Warenkorb ohne Abneigung (PR #127)

| Thema | Entscheidung | Datum |
|---|---|---|
| Rollen | **Keine Abneigung:** Arme (Tagelöhner, Knecht, Hirte, Feldarbeiter, Holzsammler, Bettler) kaufen günstige Waren ×1,15, teure aber ×1,0 statt ×0,85; Ratsherren und Bürgersöhne teure ×1,3, günstige ×1,0 statt ×0,85. Die meisten Einkaufenden sind arm, und die ausgebauten Werkstätten stellen vor allem teure Waren her – die Abneigung kostete die Häuser 3–6 % Vermögen nach 30 Jahren, jetzt etwa die Hälfte. Völker, Mönche und Spanne (±10 %) bleiben. Entschieden vom Nutzer. Damit ist der offene Punkt des Kerns („Kalibrierung prüfen“) erledigt. | 18.10.2026 |
| Verworfen | Spanne halbieren (±5 %): in der Messung nicht besser (im Rauschen), und die Völker sind kaum noch zu sehen. Die Nachfrage nach dem Umsatz der Häuser statt nach den Daten gewichten: Eichwald −11 %, und Speichern/Laden mitten in der Stunde liefe nicht mehr gleich weiter. | 18.10.2026 |

### KI kauft Einrichtung (PR #177)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | Die KI-Häuser kaufen Einrichtung, wenn sich ein Stück in **höchstens 4 Jahren** bezahlt macht (Preis ÷ `Werkstattwesen.ErwarteterMehrgewinnJeJahr`, zu heutigen Preisen mit den Arbeitern und Waren von jetzt). Kredite nimmt die KI weiter nicht. Entschieden vom Nutzer (Balancing 1). | 22.10.2026 |
| Zeitpunkt | **Zum Jahresende** (`KiRivale.Jahresende`, nach Löhnen und Abschluss): Das Vorjahr mit Raub und Brandschaden ist dann abgeschlossen, das Bargeld am niedrigsten. Je Betrieb **höchstens ein Stück**, das mit der kürzesten Amortisation (bei Gleichstand das billigere); die Betriebe mit der kürzesten Amortisation zuerst. So braucht es kein neues Feld im Spielstand. | 22.10.2026 |
| Reserve | Nach dem Kauf bleibt **2 × Reserve** des Profils als Bargeld (vorsichtig 5.000, ausgewogen 3.000, wagemutig 1.600). Reicht es für ein Stück nicht, darf ein billigeres eines anderen Betriebs noch. Nicht in Not (`InNot`) und nicht, solange die Vorsichtige auf den Stand spart (wie Ausbau und Expansion). | 22.10.2026 |
| Charakter | Grenze 4 Jahre ± 0,5: **vorsichtig 3,5, ausgewogen 4, wagemutig 4,5** (erkannt an `MaxAmortisationJahre` des Profils gegenüber dem Standard). | 22.10.2026 |
| Schutzstücke | Eisentür und Löschfass nur, wenn ihr Mehrgewinn (Schaden des Vorjahres × (1 − Faktor)) das hergibt. Auch ein Betrieb mit Verlust bekommt Einrichtung – oft fehlt ihm gerade die Eisentür, und beim Verkauf zählt sie zum Wert. | 22.10.2026 |
| Werte | Eigener Abschnitt `ki.einrichtung` in `wirtschaft.json` (`hoechstensJahre` 4, `charakterJahre` 0,5, `reserveFaktor` 2), gelesen als `KiDaten` (`Ki/KiDaten.cs`). Fehlt der Abschnitt, kauft die KI keine Einrichtung. Andockstellen: Feld `Ki` und `Ki?.Pruefen` in `Wirtschaftsdaten`, der Abschnitt in `wirtschaft.json` (ohne neue Datenversion), eine Zählzeile in `Messung.cs`. | 22.10.2026 |

### KI baut Wege (PR #182)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | Die KI-Häuser lassen einen Weg mit Kies oder Pflaster ausbauen, wenn sich die gesparten Karrenminuten in **höchstens 5 Jahren** bezahlt machen (`Wegebau.ErsparteMinutenJeJahr` mit den Fahrten des Vorjahres × `wertJeKarrenminute` 1,5 Gulden). Entschieden vom Nutzer (Kartenwerkstatt, Schritt 5d), Werte vom Kern. | 24.10.2026 |
| Ablauf | Zum Jahresende nach der Einrichtung, höchstens ein Abschnitt: zusammenhängende Stücke der eigenen Strecken zum Markt unter Kies bzw. Pflaster, je höchstens 100 m, der mit der kürzesten Amortisation. Danach bleibt 2 × Reserve; nicht in Not, nicht solange die Vorsichtige spart. Charakter ± 1 Jahr wie bei der Einrichtung. | 24.10.2026 |
| Rat | Zum Antrag „Weg pflastern“ stimmt die KI dafür, wenn eigene Karren über den Abschnitt fahren oder dort viel Verkehr ist (die Stadt zahlt). | 24.10.2026 |
| Andockstellen | `ki.wegebau` in `wirtschaft.json` (`KiWegebauDaten`), `KiRivale.WegAusbauen` und `StimmtFuerWegantrag`; gebaut vom Kern-Mitglied im Funktions-PR. | 24.10.2026 |

### Fehler und Kleinkram (PR #219)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gaunerei je Nacht | Hinterzimmer-Tafel und KI rechnen mit allen Versuchen der Nacht (`gauner.nachtVersuche` zu je `versuchFaktor` der Chance): `Unterwelt.ChanceMindestensErfolge(chance, k)` (Binomial), `ErwartetJeNacht(chance, ertrag(k))` = Σ Chance auf mindestens k Erfolge × Ertrag des k-ten. Diebstahl und eigener Einbruch: der k-te Griff holt die übrige Ware (`Warenfolge`) und den Rest der Kasse (`Bankwesen.Kassenbeute(b, k)`); Einbruch ins Wohnhaus: jeder Erfolg wieder die Beute aus der übrigen Truhe; Brand am Wohnhaus (`ErwarteterBrandschaden`) und Sabotage höchstens einmal. Mit vier Versuchen zu je ⅓ sind es 4/3 so viele Erfolge wie früher angenommen – die KI wählt deshalb **mehr** Einbrüche ins Wohnhaus, nicht weniger (Teil 1, 6 Startwerte: 1.639 → 1.850 Aufträge). Tests `KiGaunereiNachtTests`. | 27.10.2026 |
| Sabotage einmal je Nacht | Mit der richtigen Erwartung lohnte die Sabotage: Jeder Erfolg brachte wieder 6 Stunden Stillstand, vier in einer Nacht legten eine Werkstatt zwei Arbeitsjahre still (Sabotage-Aufträge 30 → 235, Mittel der Berufe −8 %, Geldleiher −27 %). Wie der Brand am Wohnhaus wirkt eine Sabotage jetzt höchstens einmal je Nacht (Kern-Regel in `Unterwelt.Nacht`; dem Teamleiter als Designfrage gemeldet, Umsetzung siehe `kern.md`). | 27.10.2026 |
| Karren | Die KI kaufte Karren nach Stillstand, der von Anschlägen kam, und verkaufte sie nach einem Jahr ohne Fahrt wieder (Gießereien mit drei Handkarren und vier Fahrten im Jahr). Behoben im Kern (Reparatur zählt nicht als Stillstand, siehe `kern.md`); dazu kaufen Wache und Geldleihe nie Karren (`KarrenNachkaufen` prüft `BrauchtKarren`). Tests `KiKarrenStillstandTests`. | 27.10.2026 |
| Bürger-KI | Ratsherren gehen mit dem Geschlecht aus den Daten durch die Stadt (`Ratsherr.Geschlecht`, Datenversion 58), nicht mehr nach der Vornamenliste. | 27.10.2026 |

### Personal und Talentbaum (PR #224)

| Thema | Entscheidung | Datum |
|---|---|---|
| Einstellen | Die KI besetzt freie Plätze nur mit Kräften, die der Betrieb einstellen darf (`Personalwesen.EinstellenVerboten` null): Anfänger der Laufbahn oder Ork/Leibeigener nach Statut, die ertragreichste wie bisher (`Kalkulation.Jahresertrag`). Die Lohnschätzung für Käufe (`HoechsterLohn`) und `Kalkulation.ErwarteterJahresgewinn` rechnen nur mit Kräften, die zur Art passen (`Wirtschaftsdaten.KraftPasst`) – auf Dauer also mit dem Gesellen bzw. Altknecht, nicht mit dem Vorarbeiter. | 28.10.2026 |
| Befördern | Einmal am Tag in der Politikstunde nach der Meisterprüfung (`KiRivale.Personal.cs`, `Befoerdern`), vor Rat und Hinterzimmer, denn ein Brief kostet einen Aktionspunkt. Befördert wird jeder, der darf (`BefoerdernVerboten` null), die Erfahrensten zuerst, wenn sich der Brief in höchstens `KiProfil.MaxAmortisationJahre` Jahren bezahlt macht: Mehrertrag = `Jahresertrag(nächste Stufe) − Jahresertrag(jetzt)`, zur dritten Stufe plus der Erwartungswert der besten von drei gezogenen Eigenschaften (`Personalwesen.ErwarteterVorarbeiterGewinn`, über alle Kombinationen – die KI kennt die Ziehung vorher nicht). Danach bleibt die halbe Reserve (Geselle) bzw. die ganze (Vorarbeiter); nicht in der Not. | 28.10.2026 |
| Eigenschaft | Gleich nach der Beförderung die Eigenschaft mit dem höchsten Mehrgewinn im Jahr (`Personalwesen.MehrgewinnJeJahr` = `Werkstattwesen.MehrgewinnDurch`, dieselbe Rechnung wie für Einrichtung); bei Gleichstand (Eigenschaften ohne Gulden-Wirkung: Lager, Razzia, Spuren …) die erste der Wahl, also die aus der Gruppe Ware. | 28.10.2026 |
| Einrichtung | Die neuen Stücke ab Stufe 3 kauft die KI mit der bisherigen Regel (höchstens 4 Jahre bis bezahlt, `ErwarteterMehrgewinnJeJahr`): Werkstatt-Stück nach der kürzeren Zeit der Stufe-3-Waren, Ladentheke nach dem Erlös der Jahresmenge × 1,25 %, Lehrlingsstube nach dem früheren Gesellen – je Anfänger (Jahresertrag Geselle − Lehrling) × (1 − 1 ÷ 1,5). Dazu zum Jahresende höchstens ein Stück fürs Wohnhaus (`WohnhausEinrichtungKaufen`) nach `Wohnungswesen.MehrgewinnJeJahr` mit derselben Frist und Reserve: Vorratskammer nach Haushalt und Unterhalt, Riegel und Hund nur nach einem Einbruch im Vorjahr. | 28.10.2026 |
| Tests | `KiPersonalTests`: befördert erst mit genug Erfahrung, Vorarbeiter höchstens einer mit gewählter Eigenschaft, ohne Geld über der halben Reserve kein Brief. `KiTests`: die Grube wird nach dem Statutwechsel mit Knechten besetzt, die Reserve trägt einen Lehrlingslohn. | 28.10.2026 |

### KI nach Charakterzügen (PR #227)

| Thema | Entscheidung | Datum |
|---|---|---|
| Grundsatz | Der Charakter des Hauses (vorsichtig, ausgewogen, wagemutig im `KiProfil`) bleibt; die Züge des **Oberhaupts** verschieben ihn (`Familienbuch.KiNeigung` → `ZugNeigung`, `KiRivale.Zuege.cs`). Stirbt das Oberhaupt, handelt das Haus nach den Zügen des Erben. Faktoren werden multipliziert, Zuschläge addiert; Werte je Zug unter `charakterzuege.zuege.<Zug>.ki`. Ohne Abschnitt neutral. | 28.10.2026 |
| Gierig / Großzügig | Zins der Geldleihe +4 / −3 Prozentpunkte (mindestens 4 %), Budget für Geschenke an den Rat × 0,7 / × 1,3; Großzügig holt in jeder Schänke einen Barden (mit voller Reserve). „Höhere Preise“ gibt es bei der KI nur beim Zins: Verkauf und Zutaten macht der Verwalter (PR #86). | 28.10.2026 |
| Fleißig / Träge | Wechselschwelle × 0,8 / × 1,25 (stellt schneller bzw. seltener auf ein besseres Produkt um); die Arbeitsleistung kommt über Handwerk ±1. Erst gebaut: Fleißig übt, sobald die Aktionspunkte reichen, Träge übt nie – das machte den Schmied in der Messung reicher, ohne dass es der Zug allein erklärt; jetzt nur noch als Schalter `ki.ueben` (+1/−1) in den Daten, ungenutzt. | 28.10.2026 |
| Fromm / Zynisch | Ablass schon, wenn danach ein Viertel statt der Hälfte der Reserve bleibt / erst mit voller Reserve; Fromm tritt nie zum fremden Stadtglauben über (zahlt lieber den Glaubenszins). Pilger wie Fromm beim Ablass. | 28.10.2026 |
| Mutig / Feige | Raubfurcht für die Eskorte (Karren, Schiffe) × 0,85 / × 1,5; Feige: Käufe, Ausbau und Beförderung müssen sich ein Jahr früher bezahlt machen (`Amortisationsjahre`, mindestens 1). Mutig wartete erst auch ein Jahr länger – das trieb Häuser in die Not (Karren in Not, siehe Messung) und ist gestrichen. | 28.10.2026 |
| Ehrlich / Verschlagen | Bezahlte Gaunerstücke im Jahr −1 / +1 (`Gaunerbudget`) – aber nur bei einem Haus, das seinem Charakter nach Gaunerstücke nutzt: Das vorsichtige Haus heuert auch mit verschlagenem Oberhaupt nie eine Bande an, und Ehrlich senkt nie unter eins (wirkt also beim wagemutigen Haus, 2 → 1). Dazu beschenkt Ehrlich vor dem Gerichtstag keine Richter (`unbestechlich`). Erst ließ Ehrlich das ausgewogene Haus ganz ohne Gaunerstücke – die Diebstähle der KI fielen um ein Viertel und alle Handwerke wurden reicher. Entscheidung des Teamleiters (Prüfung #227). | 28.10.2026 |
| Geduldig / Jähzornig | Klage in Beweisen (`klageBeweise` +1 / −1): ohne Zug ab den Beweisen für einen sicheren Schuldspruch (heute 3 × 10 gegen 25), Geduldig erst mit einem Beweis mehr (4), Jähzornig schon mit einem weniger (2), nie unter der Schuldschwelle (15 → 2 Beweise); dann meldet die KI „genug für eine Anklage“ statt „sicherer Schuldspruch“. Ein Faktor auf die Beweiskraft (erst × 1,15 / × 0,8) wirkte bei Zehnerschritten gar nicht bzw. nur zufällig. Wechselschwelle × 1,3 / × 0,7. Das zuerst gebaute „ein Verlustjahr mehr vor dem Verkauf“ ist gestrichen (Not, siehe Messung). | 28.10.2026 |
| Gesellig / Scheu | Geschenke × 1,2 / × 0,8; Barde immer / nie. | 28.10.2026 |
| Bescheiden / Hochmütig | Keine Wohnhaus-Einrichtung / in der Brautschau zählt je Standesstufe der Braut +25 %. Die zuerst gebaute längere Frist für Wohnhaus-Einrichtung und +50 % je Stufe sind gestrichen (Not, siehe Messung). | 28.10.2026 |
| Messung | `messen bericht 20 30` auf main `b59a372` + `d5985f5` gegen main ohne Züge: KI ÷ gleiche Strategie (Median) 1,08 → 1,01, „Schwer“ 1,73 → 1,79; Diebstahl der KI 0,85 → 0,80 je Jahr, Einbruch 0,60 → 0,69; Karren in Not 7 → 7 (1.320 Partien; vor dem Nachsteuern 12). Die Not trafen vor allem Häuser mit mutigem (weniger Eskorte, längere Amortisation), hochmütigem (teure Brautschau) und geduldigem Oberhaupt (Verlustbetriebe länger). Einzelheiten in WIRTSCHAFTSMODELL, „Charakterzüge (PR #227)“. | 28.10.2026 |
| Richter | Die KI rechnet Geschenke mit der Bestechlichkeit des Ratsherrn (`Stadtrat.GunstJeGulden`) – Wahl, Statut, Gericht. | 28.10.2026 |

### KI nach Meinungen (PR #231)

| Thema | Entscheidung | Datum |
|---|---|---|
| Rat: Aktivitäten vor Geschenken | Für jeden Ratsherrn, dessen Stimme fehlt (Wahl, eigener Statut-Antrag, Richter vor dem Gerichtstag), plant die KI zuerst eine Aktivität: eine, die ihr Oberhaupt selbst mag (Gesellig zecht, Fromm geht zur Messe, Klug spielt Brettspiel, Mutig jagt, Hochmütig lädt zum Gastmahl), sonst die mit der besten erwarteten Wirkung beim Ratsherrn – nie eine, die ihr Oberhaupt nicht mag, nie mit erwartetem Verlust, nur mit voller Reserve danach. Den Rest schließt ein Geschenk, nach der wirklichen Wirkung gerechnet (nie mehr als ein Geschenk allein gekostet hätte). Reichen die Aktionspunkte für Aktivitäten und Geschenke nicht, plant sie wie früher nur mit Geschenken („halbe Bestechung“ bleibt verboten). Das Bestechungsrisiko zählt nur auf die Geschenke (`KiRivale.Meinungen.cs`). | 28.10.2026 |
| Häuser untereinander | Meinung des eigenen Oberhaupts über das andere (`MeinungUeber`): ab +25 (`meinungen.wirkung.kiVerschontAb`) verschont – keine Gaunerstücke, keine eigenen Diebe, kein Spitzel, Klage erst mit einem Beweis mehr; bis −25 (`kiVerhasstAb`) verhasst – erstes Ziel der Gaunerstücke (der Verhassteste zuerst, auch wenn er hinten liegt), Spitzel auch auf ein Haus hinter ihr, Klage schon mit einem Beweis weniger (nie unter der Schuldschwelle). Bei Wahlen: Gefahr = Reinvermögen × (1 − Meinung × 1 %), mindestens ein Zehntel – ein geliebtes Haus wirkt weniger gefährlich; ein verschuldetes Haus bleibt nach seinem Reinvermögen geordnet (sonst kehrte sich die Rechnung um, Befund der Prüfung). „Ertappt“ erkennt das Opfer am ganzen Namen seines Betriebs bzw. Wohnhauses (erst über Teilwörter). | 28.10.2026 |
| Woher die Meinung kommt | Feste Gründe (Züge, Volk, Glaube, Stand) und Taten: Klage −15, ertappter Diebstahl/Sabotage/Überfall −20, Stimme im Rat ±5, Fest +5. Ein Haus, das die KI bestiehlt und dabei erkannt wird, macht sie sich so zum Feind – vorher galt nur „hat geschadet“ (Beweise). | 28.10.2026 |
| Brautschau | Die KI rechnet mit `GuldenJeZuneigung(konto, kandidat)` – ein Kandidat, der ihr Oberhaupt mag, ist billiger. | 28.10.2026 |
| Messung | `messen bericht 20 30` auf main `391874f5` + `13531d4d`: Geschenke der KI je Jahr (Messspieler, ein Betrieb) −25 … −92 → −14 … −55, KI ÷ Bezug (Median) 1,01 → 1,11, „Schwer“ 1,79 → 1,78, Diebstahl 0,80 → 0,81, Einbruch 0,69 → 0,66, Sabotage 0,01 → 0,02 je Jahr, Karren in Not 7 → 8; verheiratet nach 3 Jahren 88/90 wie main. In 3 Startwerten × 12 Jahren hinterlassen KI-Häuser 88 Gründe aus Aktivitäten bei Ratsherren (Test `KiMeinungTests`). Einzelheiten in WIRTSCHAFTSMODELL, „Meinungen und Aktivitäten (PR #231)“. | 28.10.2026 |

### Schankschluss (PR #274)

| Thema | Entscheidung | Datum |
|---|---|---|
| Befund | „114–116 von 123 Einwohnern 22–23 Uhr in der Schänke“ (Ton-Messung, Wirt, Startwerte 1400 und 99) ist ein Zählfehler der Sonde, kein Fehler des Kerns: Sie rief `Einwohner.Wo(uhr)` mit `UhrzeitInMinuten` statt `VergangeneMinuten` auf. Ab dem zweiten Tag liegt die Uhrzeit vor jedem Abmarsch, also kam der Startort des letzten Weges heraus – die Schänke, aus der die Gäste um 22 Uhr heimgingen (nachgerechnet: 116,0 bzw. 113,7). Richtig gezählt ist die Schänke ab 22:10 leer und um 22:45 sind 122 von 123 daheim. Die Darstellung rechnet mit `VergangeneMinuten` und war nie betroffen. | 31.10.2026 |
| Absicherung | Datenprüfung: `buerger.handlungen.Einkehren.bis` ≤ `Gastwirtschaft.SchliesstUm` (22), sonst säßen Einwohner in der geschlossenen Schänke; ebenso `Arbeiten.bis`, sobald eine Rolle `arbeitsort` Schaenke hat (heute keine). Ein zu früher Beginn (`Einkehren.von` vor `gastwirtschaft.oeffnetUm`) wird wie bisher nur mit Kopplung geprüft (`Wirtschaftsdaten`, Kern; heute beide 12 Uhr). Der Parameter von `Wo`, `IstUnterwegs` und `IstAngekommen` heißt jetzt `vergangeneMinuten`, der Kommentar warnt vor der Uhrzeit. Test `BuergerSchankschlussTests` (Wirt, Startwerte 1400 und 99, drei Tage): ab 22 Uhr wählen alle Ruhen daheim, wer geht, geht aus der Schänke ins eigene Haus, ab 22:10 ist jede Schänke leer, um 22:50 ist niemand mehr unterwegs, bis 23 Uhr bleibt sie leer; dazu die Datenprüfung mit `bis` = 23 (Einkehren, Arbeiten mit Schankrolle). Verhalten unverändert. | 31.10.2026 |
| Mittagsandrang | Echt, aber keine Regel verletzt: Um 12 Uhr wählen 92–107 von 123 Einwohnern Einkehren, kurz vor 13 Uhr sitzen bis zu 107 (Startwert 1400) bzw. 103 (99) in der einen Schänke, abends um 21:45 bis 84 bzw. 78. Ursache: Vergnügen wächst ab 4 Uhr um 5 je Stunde (mittags etwa 40), Einkehren stillt 40 + 5 Ruhe, Arbeiten 25 (+ 5 Beharrung). Eine Kapazität für Einwohner gibt es nicht (`Gastwirtschaft.SitzplaetzeImRaum` = 12 begrenzt nur die Gäste, die der Innenraum zeigt); Gäste und Umsatz hängen nur am Verhältnis zum Üblichen je Uhrzeit (Faktor 1 ± 0,5), der Andrang kostet oder bringt also nichts. Nicht erfunden, als Designfrage gemeldet (siehe „Offen“). | 31.10.2026 |

## Entscheidungen (älter, verschoben am 09.11.2026)

### Karren und Bauort nach dem Karrenweg (PR #282)

| Thema | Entscheidung | Datum |
|---|---|---|
| Befund | Seit die Fahrzeit nach Weglänge und Karrenart rechnet (Ochse 0,8, Hand 1,0, Pferd 1,3 m/s, Datenversion 65), war die feste Karrenwahl der KI (Werkstatt unter Stufe 2 Handkarren, sonst Ochse, höchstens drei, kein Tausch) die schwächste fürs Umland: In Köln braucht der Ochse 238–306 min je Weg, drei Ochsen schaffen einen Holzschlag nicht (27–38 % Stillstand), ein Bauernhof steht 25 % still (Befund H1 der Prüfung). Dazu baute die KI neue Werkstätten am Bauort mit der kürzesten Luftlinie zum Platz – in der Greybox ein Hof zur falschen Gasse (131 min statt 24). | 01.11.2026 |
| Durchfluss | `Durchfluss(b, art)` = Ladung ÷ (Fahrzeit hin + zurück des Kerns, also mit Steigung, Belag samt Wegebau, Furten und Mindest- und Höchstdauer). Ladung = was der Karren fasst, höchstens Lager je Ware × Zahl der Waren (Umland: Rohstoffe; Werkstatt: Waren in Arbeit oder Zutaten-Sorten, was mehr ist). Ein Holzschlag füllt den Pferdekarren (75) also nie, ein Bauernhof mit zwei Waren schon. | 01.11.2026 |
| Wirkung | `Stillstand nachher = Stillstand vorher ^ (Durchfluss nachher ÷ vorher)` (`DetMathe.Pow`). Jeder zusätzliche Durchfluss drückt den Stillstand um denselben Faktor; geeicht am Stillstand des Vorjahres, ohne Bedarf und Zeitfenster zu kennen. An den Kölner Umlandbetrieben nachgerechnet: zwei Ochsen 50 % → drei Ochsen geschätzt 35 %, gemessen 32–38 %; Ochse und zwei Pferde geschätzt 23 %, gemessen 22 %; Bauernhof Ochse und zwei Pferde geschätzt 4 %, gemessen 1–2 %. Linear geschätzt (Stillstand fällt mit dem Kehrwert) versprach ein zweiter Karren derselben Art zu viel. Mehrgewinn = (vorher − nachher) × Wert eines vollen Arbeitsjahres (`Kalkulation.Leistung` × Arbeitsminuten × `WertJeArbeitsminute`); Eskorte je Fahrt zählt nicht (zwei bis drei Fahrten im Jahr). | 01.11.2026 |
| Wahl | Wie bisher nur ab `StillstandFuerKarrenkauf` (20 %) im Vorjahr. Unter `MaxKarrenJeBetrieb` zum Jahresende je Art ein Kauf; an der Grenze je Karren ein Tausch gegen eine Art mit mehr Durchfluss (Kosten = Preis − Erlös, beim Ochsen 900 − 200). Gewählt wird der größte Wert `Mehrgewinn − Kosten ÷ Amortisationsjahre` (wie beim Kauf eines Betriebs), der sich in `Amortisationsjahre` bezahlt macht und die Reserve lässt; bei Gleichstand der billigere. **Nicht** nach Durchfluss je Gulden: Der Handkarren brächte je Gulden oft am meisten, belegte aber einen der drei Plätze – Greybox mit immer Handkarren im Umland: KI-Häuser bei „Schwer“ 99.462 statt 111.112 (8 Startwerte). | 01.11.2026 |
| Tausch | Erst gebaut zum Jahresende mit den Karren, die dann am Hof stehen – die Prüfung fand in Köln in sieben Jahren keinen Tausch: Um 23 Uhr wartet der langsamste Karren eines gebremsten Umlandbetriebs meist vor dem Tor. Jetzt plant die KI über alle Karren und tauscht in der Stundenrunde (`KarrenTauschen`), sobald der gewählte am Hof steht; bei gleich guten den, der am Hof steht. Nur wenn jeder Karren ein ganzes Vorjahr gezählt hat (`TauschBereit`, `Karren.FahrtenVorjahr` gesetzt): Dann zeigt der Stillstand des Vorjahres genau diese Karren, und nach einem Kauf oder Tausch wartet sie, bis das wieder gilt (ein zum Jahresende gekaufter Karren zählt erst nach zwei Jahreswechseln, also ein Jahr vorsichtiger als nötig – genauer ginge es nur mit einer Abfrage des Kerns). Kein neuer Zustand im Spielstand. Nicht in der Not (`InNot`), wie Ausbau und Expansion: sonst verkaufte `KarrenNotverkauf` den neuen Karren in der nächsten Stunde mit Verlust (Nachprüfung). | 01.11.2026 |
| Alte Daten | Ohne `logistik.weglaenge`, ohne Karte oder ohne Weg (`KarrenwahlNachDurchfluss` falsch) fahren alle Arten gleich lang: dann die alte Regel ohne Tausch – Messungen ohne Karte bleiben gleich. | 01.11.2026 |
| Bauort | `WerkstattBauen` ordnet die Bauorte wie bisher nach Luftlinie zum nächsten Platz und nimmt unter den ersten `StandortKandidaten` (20) den mit der kürzesten Fahrt des Startkarrens hin und zurück, bei Gleichstand den näheren (`KiRivale.Standort.cs`); ohne Fahrzeit nach Weglänge den ersten. Eine Schätzung über das Netz ab der Mitte des Grundrisses taugte nicht: Die Drehung bestimmt Hof und Zubringer (Greybox #2: geschätzt 45, wirklich 126 min). Deshalb fragt die KI die Kern-Abfrage `Stadtwirtschaft.FahrzeitAmBauort` (vorher eine eigene Kopie der Strecke, beim Zusammenführen in phase5/gehtempo ersetzt); `KiStandortTests` baut an fünf Orten (Greybox, Köln über das Pflaster) und vergleicht mit `Stadtwirtschaft.Fahrzeit`. In Köln ist der erste nach Luftlinie schon der beste. Der bestehende Test „baut neu – nahe am Markt“ prüft jetzt „unter den 20 nächsten“. | 01.11.2026 |
| Tests | `KiKarrenwahlTests` (Durchfluss nach Lager und Fahrzeit, Formel, Holzschlag bekommt das Pferd, Tausch am Bauernhof, Warten auf den Karren, Sperre, Kölner Jahr mit Tausch im Lauf des Jahres, Tausch erst in der Frist, Höchstdauer: Ochse statt Pferd, Geld, alte Daten mit einem Kölner Jahr, ein Kölner Jahr „Schwer“), `KiStandortTests` (Schätzung = Kern, Greybox baut am schnellsten der nächsten, alte Daten nach Luftlinie). | 01.11.2026 |

### Umland nach dem Karrenweg (PR #286)

| Thema | Entscheidung | Datum |
|---|---|---|
| Befund | Seit dem Gehtempo lagen die KI-Häuser in Köln 11–13 % unter dem alten main. Fast der ganze Verlust kam aus dem Umland (Teil 5, Normal, je KI-Haus in 20 Jahren 32.971 → 26.510 Gulden; Startwerkstätten −1.650, Neubauten +1.155): Die Fahrten dauern 263 statt 116 Minuten, die Holzschläge (nur Holz, Lager 40) stehen trotz drei Karren 24–28 % still, und die KI pachtete Liegenschaften ohne Blick auf den Weg – den Holzschlag im Eichenforst an der Höchstdauer (360 Minuten, 54 % Stillstand, 75 Gulden im Jahr), den Kräutergarten am Bach (325 Minuten, 25 %). | 1.11.2026 |
| Pachten nach dem Weg | `Expandieren` (jetzt über `Expansionskandidaten`) rechnet eine freie Umland-Liegenschaft mit `NachDemWeg` (`KiRivale.Umland.cs`): Gewinn − (1 − Anteil) × Wert der vollen Förderung; die Karren, die der Weg über den Startkarren hinaus verlangt, zählen zu den Kosten (Preis der Art mit dem meisten Durchfluss, bei Gleichstand – etwa an der Höchstdauer – der billigeren, wie beim Karrenkauf; Befund M1 der Prüfung). Der Holzschlag im Eichenforst (drei Ochsen, Anteil 0,37, ≈ 175 statt 1.878 Gulden im Jahr) bleibt so nur noch letzter Kandidat. `Anteil = min(1, Karren × Durchfluss × FahrminutenJeKarrenUndJahr ÷ Förderung)` mit höchstens `MaxKarrenJeBetrieb` Karren dieser Art; Durchfluss wie beim Karrenkauf (Ladung ÷ Fahrzeit hin und zurück), Förderung mit der besten Arbeitskraft und Ware wie `Kalkulation.ErwarteterJahresgewinn`. Werkstätten und Neubauten bleiben wie bisher (deren Ort wählt `Bauort`). | 1.11.2026 |
| Fahrzeit der Liegenschaft | Dieselbe Strecke, die der Kern nach der Pacht rechnet: `Stadtwirtschaft.StreckeWieImBild` ab `Bauen.PlatzVon(Name)`, Fahrzeit mit `FahrzeitenAuf` (Belag, Steigung, Furten, Mindest- und Höchstdauer). Die Strecke merkt sich die KI je Liegenschaft (die Karte ändert sich nicht; der Belag zählt jedes Mal neu) – nicht im Spielstand, nach dem Laden gleich neu gerechnet. Ohne `logistik.weglaenge`, Karte oder Weg die alte Schätzung. | 1.11.2026 |
| Eichung | `FahrminutenJeKarrenUndJahr` = 600: So viele Minuten fährt ein Umlandkarren im Mittel im Jahr (der Rest ist Warten aufs Laden, vor dem Tor, hinter dem Karren davor). Geeicht an den Kölner Liegenschaften auf main ec36ff33 (Mittel über die Jahre): gemessen weggebracht (1 − Stillstand, Teil 5 Normal, 20 Startwerte) Eichenforst 46 %, Holzschlag Hardevust 72 %, Kräutergarten am Bach 75 %, Felsenhang 87 %; geschätzt 37, 79, 76, 83 %. Mit 420 (aus der Rechnung mit Tempo 1) war die Schätzung zu streng. Eine Konstante der KI, kein Wert in `wirtschaft.json`. | 1.11.2026 |
| Vorarbeiter mit Lager | Im Umland ab `StillstandFuerKarrenkauf` Stillstand (Fahrzeit nach Weglänge) bewertet `EigenschaftWert` die Eigenschaft „Ordnungsliebend“ (+20 Lager je Ware) wie einen Karrenkauf: Durchfluss mit dem größeren Lager, `Stillstand nachher = vorher ^ (Fluss nachher ÷ vorher)`, × Wert eines vollen Arbeitsjahres; andere Eigenschaften × (1 − Stillstand), weil mehr Förderung nur hilft, wo sie auch weggefahren wird. Der Kern bewertet Lager mit 0, die KI wählte es deshalb nie, solange eine andere der drei Eigenschaften Gulden brachte. Am Holzschlag fasst ein Pferdekarren dann 60 statt 40. Werkstätten wie bisher. | 1.11.2026 |
| Tests | `KiUmlandTests`: Fahrzeit der Liegenschaft = Kern nach der Pacht (vier Kölner Liegenschaften, alle Karrenarten); Schätzung (Silberberg voll, Eichenforst 0,3–0,45, Kräutergarten am Bach 0,6–0,9, Karren und Kosten); in Köln steht der Eichenforst höchstens als letzter Kandidat (Kosten 2 Ochsen), der nähere Holzschlag weit davor; alte Daten wie bisher; Vorarbeiter im gebremsten Holzschlag (ein Jahr „Schwer“) wählt Lager. | 1.11.2026 |

### Karren-Höchstzahl (PR #286)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel der KI | `KiRivale.MaxKarren(ort)` = Grenze des Kerns, ohne sie das Profil (3). Den vierten und fünften Karren kauft die KI wie jeden: zum Jahresende ab 20 % Stillstand, wenn er sich in der Frist bezahlt macht (`BesterKarrenplan`); getauscht wird erst an der Grenze von 5. Die Schätzung beim Pachten (`UmlandSchaetzen`) rechnet weiter mit höchstens 3 Karren (Profil), auch wo der Kern 5 erlaubt – mit 5 pachtete die KI den Eichenforst wieder (Befund H1 der Prüfung, Messung unten). | 2.11.2026 |
| Alte Regel | Ohne Fahrzeit nach Weglänge (keine Karte, kein Weg) kauft die KI wie bisher Ochsen- bzw. Handkarren ohne Amortisation und höchstens bis zur Grenze des Profils (3), auch wenn der Kern 5 erlaubt (Befund N2 der Prüfung). | 2.11.2026 |

### Jahreszeiten (PR #292, von kern gebaut)

| Thema | Entscheidung | Datum |
|---|---|---|
| Schiffe im Eis | `SchiffeBleibenImHafen`: Ist der Fluss zu oder für heute angekündigt (`EisDroht`, die Stunde steht in der Meldung zum Jahresbeginn), schickt die KI kein Schiff los; nach dem Eisgang wieder. | 2.11.2026 |
| Vorrat vor dem Winter | `WinterVorrat` (`ki.jahreszeiten.vorratAbStunde` 17): Im Herbst ab 17 Uhr füllt der Verwalter eines KI-Hauses Zutaten mit Winternachfrage oder Ernte (Holz, Gerste, Roggen, Kräuter) bis zur Lagergrenze – über `Karren.Vorratsziel`, zum Marktpreis, im Rahmen von `zutatenAnteilKasse`. Reine Rechnung aus Uhr und Daten. Der Verwalter des Spielers tut das nicht (Designfrage beim Teamleiter). | 2.11.2026 |

### Ware der Schänke nach dem Ausschank (PR #292)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Endmessung Jahreszeiten (kern, `docs/bereiche/kern.md` Offen): Der Wirt verliert mit den Jahreszeiten 8–9 %; die KI wählte die Ware der Schänke wie jede Werkstatt nach dem Marktpreis (`Kalkulation.GewinnJeArbeitsminute`), obwohl die Gäste den festen Ausschankpreis (Grundpreis × 1,2) zahlen. | 3.11.2026 |
| Regel | `KiRivale.SchankwertJeArbeitsminute(betrieb, ware)` (`Ki/KiRivale.Schaenke.cs`): (Erlös − Zutaten zum Marktpreis) ÷ Zeit mit Erlös = Anteil × Ausschankpreis + (1 − Anteil) × Marktpreis, nach Umsatzsteuer. Anteil = `Gastwirtschaft.ErwarteteGaeste` × `ki.schaenke.gaesteanteil` ÷ Stück im Jahr (`Kalkulation.Leistung` × Arbeitsminuten ÷ `MinutenJeStueck`, nur diese Ware), höchstens 1; ohne Personal 1. Weingeist (kein Ausschank) zum Marktpreis. `ProduktWaehlen` nimmt diesen Wert für Schänken; Wechselschwelle und Mindeststunden bleiben. Gilt für KI-Häuser und den von der KI geführten Messspieler. | 3.11.2026 |
| Schalter | Neuer Teil `ki.schaenke` (`KiSchaenkeDaten`, `gaesteanteil` 0–1, Standard 1) – **nicht** in `wirtschaft.json`, keine Datenversion. Ohne den Teil rechnet die KI bitgleich wie vorher (Test). Messung: `messen jahreszeiten … --ki-schaenke[=anteil]` (kleine Ergänzung in `tests/Reichsgilde.Core.Tests/Jahreszeitenmessung.cs`, Bereich kern). | 3.11.2026 |
| Tests | Neu `KiSchaenkeWareTests` (5): ohne Teil gleich `GewinnJeArbeitsminute`; mehr Gäste als Stück = Ausschankpreis; Anteil unter 1 gemischt, Anteil 0 = Marktpreis; Körnermahlzeit am Markt teuer → ohne Teil stellt die KI vom Dünnbier um, mit bleibt sie; Prüfung des Werts. | 3.11.2026 |
| Ergebnis | Gemessen, bleibt aus (Nutzer, 3.11.2026): volle Messung auf dem Grafik-PC (Datenversion 69, 80 Startwerte, Jahr 20, beide Karten, main `6f80481b` + Branch phase5/jahreszeiten `0512c835`) mit `--ki-schaenke` (Anteil 1) und `--ki-schaenke=0.75` – der Wirt ist absolut rund 3.000 Gulden ärmer als ohne den Schalter. `ki.schaenke` kommt nicht in `wirtschaft.json`; der Code bleibt, weil er ohne den Teil bitgleich rechnet. | 3.11.2026 |

## Messungen (älter)

### KI-Häuser im Rat (PR #73)

Gemessen auf main `89a6c68` + PR #73, `messen 30 20`, Spieler Mensch (passiv). Vermögen Ø am Ende, in Klammern „am Ende Bürgermeister“:

| KI-Charakter | Eisenbart | Eichwald | Kieselbach |
|---|---|---|---|
| vorsichtig, main | 156.684 | 141.408 (10/20) | 175.356 (7/20) |
| vorsichtig, jetzt | 156.684 | 141.408 (10/20) | 175.356 (7/20) |
| ausgewogen, main | 170.235 | 101.958 (4/20) | 152.002 (9/20) |
| ausgewogen, jetzt | 170.263 | 102.775 (4/20) | 151.742 (9/20) |
| wagemutig, main | 93.172 | 60.590 (3/20) | 77.700 (3/20) |
| wagemutig, jetzt | 91.843 | 60.133 (2/20) | 75.793 (3/20) |

Amtswechsel im Rat (20 Startwerte × 30 Jahre): vorsichtig 392 → 392, ausgewogen 457 → 465, wagemutig 430 → 444; Bürgermeisterwechsel gleich (25 / 34 / 40). Die Wirkung ist klein, weil im Mittel nur 1,6–2 der 7 Sitze bei Häusern liegen und die Ratsherren die Wahl entscheiden – und weil der Spieler in der Messung sich nie bewirbt. Spürbar wird es, wenn der Spieler gegen einen KI-Amtsinhaber antritt: Ausgewogene und wagemutige KI-Häuser stimmen dann für ihn, solange er ärmer ist als der Amtsinhaber bzw. nicht führt. Rechenzeit unverändert (19–20 s).

### Wohnhaus und Sparen (PR #82)

Gemessen auf main `fa43221` + PR #82, je Charakter 20 Partien × 30 Jahre, alle drei KI-Häuser (60 Häuser je Zeile), Stand am Ende:

| KI-Charakter | main | mit PR #82 |
|---|---|---|
| Vorsichtig | Edler 11, Freiherr 49 – Rein Ø 115.378 | Edler 11, Freiherr 49 – Rein Ø 119.017 |
| Ausgewogen | Edler 24, Freiherr 36 – Rein Ø 100.814 | Edler 20, Freiherr 40 – Rein Ø 111.218 |
| Wagemutig | Edler 56, Freiherr 4 – Rein Ø 58.282 | Edler 57, Freiherr 3 – Rein Ø 63.944 |

`messen 30 20` (ausgewogen): Eichwald Ø 77.487 → 98.916, Kieselbach Ø 101.048 → 107.109, Spieler Ø 123.907 → 127.631; Geschenke an Ratsherren Ø 1.025 → 847. Wagemutige Häuser bleiben meist Edler, weil sie zu wenig verdienen (Rein Ø 64.000, Freiherr braucht 100.000 + Hof 25.000) – keine Falle mehr, sondern Charakter: Gaunerei und Kerker kosten.

### Wegzeiten der Einwohner (PR #80)

Gemessen auf main `00c0cd3` + PR #80: `messen 30 20` (ausgewogen, wagemutig) **zeichengleich** mit main – Wegzeiten wirken nur über die Passanten auf die Taschendiebe. Spieler als Dieb (20 × 30 Jahre): Beute Ø 713 statt 716 Gulden im Jahr – das Übliche je Uhrzeit passt sich an, mehr Passanten unterwegs heißt nicht mehr Beute.

### KI-Häuser handeln nicht von Hand (PR #86)

Probeweise gebaut (nicht übernommen): Eigene Ware zurückhalten unter 70/80/90 % des Grundpreises (vorsichtig/ausgewogen/wagemutig), freigeben 10 Punkte darüber oder ab 75/90 % Lagerfüllung. Gemessen auf main `2cd3222`, je Charakter 20 Partien × 30 Jahre, 60 KI-Häuser, Reinvermögen Ø am Ende:

| KI-Charakter | ohne Zurückhalten | mit Zurückhalten |
|---|---|---|
| Vorsichtig | 119.017 | 119.014 |
| Ausgewogen | 111.218 | 108.483 (−2,5 %) |
| Wagemutig | 63.944 | 61.444 (−4 %) |

Schwellen-Versuch (ausgewogen): unter 50–70 % wird nie zurückgehalten (Preis fällt nicht so tief), unter 80 % −0,7 bis −1,5 %. Preissturz durch den Spieler (6 Stunden lang je 100 Stück jeder KI-Ware, Jahr 5–7, 20 Partien): Zuwachs der KI mit und ohne Zurückhalten unter 70 % gleich (14.031), unter 80 % weniger (13.797).

### Warenkorb je Volk und Rolle (PR #91)

Faktoren in der Standardstadt (Startwert 101, Jahr 2), je Gruppe von günstig nach teuer: Schmiedewaren 1,07 … 0,96; Holzwaren 1,03 … 0,93; Steinwaren 1,07 … 0,96; Arzneien 1,02 … 0,92 (Kräuterschnaps 1,02); Speis und Trank 1,06 … 0,96; Kirchenbedarf 1,10 … 1,03; Duftwaren 1,02 … 0,92. Erste Fassung (Preisklassen ×1,5/×0,5) drückte alles an die Grenzen ±10 % – das Volk war nicht mehr zu sehen.

`messen 30 20`, gemessen auf main `4f8cf6d` + PR #91, Vermögen Ø am Ende:

| Haus | main | mit Warenkorb |
|---|---|---|
| Spieler Eisenbart (Schmied, passiv) | 174.720 | 170.059 (−3 %) |
| Eichwald (Tischler, KI) | 106.067 | 96.175 (−9 %) |
| Kieselbach (Steinmetz, KI) | 144.125 | 138.788 (−4 %) |

Alle verlieren etwas, weil späte Werkstätten vor allem teure Waren herstellen und die Einkaufenden meist arm sind. Kern-Test „Zwei Gießereien teilen sich den Silberring-Markt“: 611 → 649 (+6 %, Silberring ist günstige Schmiedeware).

### KI kauft Leerstand, baut neu und verkauft Betriebe (PR #108)

Gemessen auf main `5e62a04` + PR #108, `messen 30 20` (Spieler Mensch, passiv), 20 Partien × 30 Jahre, je drei KI-Häuser (60 Häuser). Neu: `messen … greybox` spielt mit der Greybox-Karte und zählt, was die KI-Häuser bauen und verkaufen, dazu ihren Stand am Ende. Vorher = Funktions-Branch mit der Kern-Arbeit, ohne die KI-Änderungen (Köln dort zeichengleich mit main).

| Messung | Eisenbart Ø | Eichwald Ø | Kieselbach Ø | Stand am Ende (60 Häuser) | gebaut, gekauft, verkauft (Summe) |
|---|---|---|---|---|---|
| Köln, ausgewogen, vorher | 170.059 | 96.175 | 138.788 | Edler 3, Freiherr 56, Reichsgraf 1 | – |
| Köln, ausgewogen, jetzt | 170.396 | 97.581 | 138.144 | Edler 3, Freiherr 56, Reichsgraf 1 | 3 Betriebe nach Verlustjahren verkauft |
| Greybox, ausgewogen, vorher | 194.271 | 115.357 | 161.676 | **Patrizier 60** (hängen am Steinhaus) | – |
| Greybox, ausgewogen, jetzt | 169.601 | 98.870 | 139.748 | Edler 4, Freiherr 55, Reichsgraf 1 | 60 Stadtpalais, 59 Stadthöfe neu gebaut; 3 Verlustverkäufe |
| Greybox, vorsichtig, vorher | 172.903 | 153.120 | 189.260 | Patrizier 60 | – |
| Greybox, vorsichtig, jetzt | 149.077 | 127.752 | 168.396 | Freiherr 57, Reichsgraf 3 | 60 Stadtpalais, 60 Stadthöfe |
| Greybox, wagemutig, vorher | 111.611 | 70.712 | 78.944 | Patrizier 60 | – |
| Greybox, wagemutig, jetzt | 93.400 | 64.666 | 76.592 | Edler 39, Freiherr 21 | 60 Stadtpalais, 42 Stadthöfe; 2 Verlustverkäufe |

- **Greybox:** Vorher blieben alle KI-Häuser Patrizier, weil der Ausbau zum Stadtpalais abgelehnt wird; ihr Vermögen war höher, weil sie keine Standesgebühren und keinen größeren Unterhalt zahlten. Jetzt kommen sie so weit wie in Köln (ausgewogen: Edler 4 / Freiherr 55 / Reichsgraf 1 gegen 3 / 56 / 1).
- **Leerstand** kaufte in den Messungen kein KI-Haus: Kein KI-Haus geht bankrott, und der bankrotte passive Spieler hinterlässt nur ein Fachwerkhaus. **Werkstätten** baute die KI nie neu – es gab immer freie, und bei gleichem Preis gewinnt der Kauf (Baujahr). Beides prüfen die Tests (`KiBauenTests`).
- **Verkäufe** sind selten (2–3 in 600 Hausjahren), **Notverkäufe** gab es keine (kein KI-Haus kam in Not; Test `KiVerkaufTests`). Die erste Fassung ohne Lagerwert verkaufte 19 Werkstätten, meist die ausgebauten Hauptwerkstätten, und kostete Haus Eisenbart Ø 11.000 Gulden.
- Rechenzeit der Messung: Köln 38 s, Greybox 43 s – die Bauortsuche fällt nicht ins Gewicht.

### Gaunerstücke gegen Wohnhäuser (PR #119)

Gemessen auf main `5db3ab6` + PR #119 (bis main `cd00f6d` kamen nur Modelle dazu), `messen 30 20` (Spieler Mensch, passiv), 20 Partien × 30 Jahre. Neu in der Messung: die Zeile „Banden der KI je Art und Ziel“ (Summe über alle Partien).

| Messung | Eisenbart Ø | Eichwald Ø | Kieselbach Ø | Banden der KI (Summe) |
|---|---|---|---|---|
| Köln, ausgewogen, vorher | 170.396 | 97.581 | 138.144 | Diebstahl 420 |
| Köln, ausgewogen, jetzt | 158.436 | 97.265 | 137.862 | Diebstahl 342, Einbruch 137 |
| Köln, wagemutig, vorher | 101.867 | 67.902 | 74.040 | Diebstahl 869, Sabotage 1 |
| Köln, wagemutig, jetzt | 89.015 | 57.458 | 77.743 | Diebstahl 636, Einbruch 280, Brand 52 |
| Greybox, ausgewogen, vorher | 169.601 | 98.870 | 139.748 | – |
| Greybox, ausgewogen, jetzt | 157.689 | 96.805 | 138.480 | – |

- **Ausgewogen:** Eichwald und Kieselbach brechen bei Eisenbart ein (72-mal in 20 Partien), Eichwald auch bei Kieselbach (64-mal), meist statt eines Diebstahls. Eisenbart, das führende Haus und damit das Ziel, verliert im Schnitt **7 %**; der Einbruch holt bei Stadthof und Palais bis 1.500 bzw. 1.200 Gulden, mehr als ein Diebstahl. Die anderen beiden bleiben gleich (was sie erbeuten, verlieren sie an den Einbrüchen gegeneinander). Ein Startwert (1818) fällt aus der Reihe: 160.646 → 94.416; ohne ihn sind es −5 %.
- **Wagemutig:** 52 Brände, 39 davon am Stadthof von Eisenbart (Reparatur 5.000, gelingt halb so oft). Eisenbart verliert 13 %, Eichwald 15 %, Kieselbach gewinnt 5 %.
- **Spieler:** Der passive Spieler bleibt im Fachwerkhaus, wo sich kein Einbruch lohnt – Raub und Schäden bei ihm unverändert (Ø 369). Bürgermeister wird Eisenbart etwas später (Ø Jahr 14,7 statt 13,6).
- Kerkerjahre der KI weiter 0, kein KI-Haus bankrott.

### Verlustjahre, Notverkauf und Sparziel (PR #123)

Gemessen auf main `cd6a466` + PR #123, `messen 30 20` (Spieler Mensch, passiv), 20 Partien × 30 Jahre. Neu in der Messung: die Zeile „Sparjahre der KI“ (Jahre, in denen ein KI-Haus zum Jahresende spart, Ø je Partie, und die längste Folge in einer Partie).

| Messung | Ergebnis main = PR | Sparjahre Ø (längste Folge) |
|---|---|---|
| Köln, ausgewogen | Eisenbart 158.436, Eichwald 97.265, Kieselbach 137.862; Edler 5, Freiherr 55 | Eisenbart 6,0 (3), Eichwald 5,0 (4), Kieselbach 5,0 (3) |
| Köln, wagemutig | Eisenbart 89.015, Eichwald 57.458, Kieselbach 77.743; Edler 34, Freiherr 26; 2 Verkäufe nach Verlustjahren | Eisenbart 4,5 (5), Eichwald 2,2 (3), Kieselbach 3,0 (3) |
| Greybox, ausgewogen | Eisenbart 157.689, Eichwald 96.805, Kieselbach 138.480; Edler 6, Freiherr 54 | Eisenbart 8,2 (3), Eichwald 6,4 (4), Kieselbach 6,2 (3) |

- **Gleich auf die Zahl:** In den Messungen steht kein KI-Betrieb ein Viertel des Jahres ohne Personal, und kein Haus kommt in Not. Die neuen Regeln greifen nur im Ausnahmefall (die Tests in `KiVerkaufTests` zeigen ihn).
- **Sparziel:** Kein Haus spart länger als 5 Jahre in Folge; danach steigt es auf oder baut. Die längste Folge hat die wagemutige Eisenbart-KI vor dem Freiherrn (100.000 und ein Stadthof). Die Sparlogik passt also zur Schwelle als Ziel.

### Warenkorb ohne Abneigung (PR #127)

Gemessen auf main `1209ff2` + PR #127, `messen 30 20` (Spieler Mensch, passiv), 20 Partien × 30 Jahre. „Ohne Warenkorb“ = `buerger.warenkorb.spanne` 0 zum Vergleich. Vermögen Ø am Ende, in Klammern gegen „ohne Warenkorb“:

| Messung | Haus | ohne Warenkorb | bisher | ohne Abneigung |
|---|---|---|---|---|
| Köln, ausgewogen | Eisenbart (Spieler) | 167.673 | 158.436 (−5,5 %) | 163.070 (−2,7 %) |
| | Eichwald | 103.416 | 97.265 (−5,9 %) | 97.608 (−5,6 %) |
| | Kieselbach | 142.722 | 137.862 (−3,4 %) | 141.735 (−0,7 %) |
| Köln, wagemutig | Eisenbart (Spieler) | 91.270 | 89.015 (−2,5 %) | 90.307 (−1,1 %) |
| | Eichwald | 67.801 | 57.458 (−15,3 %) | 59.696 (−12,0 %) |
| | Kieselbach | 67.581 | 77.743 (+15,0 %) | 67.650 (+0,1 %) |
| Greybox, ausgewogen | Eisenbart (Spieler) | 168.691 | 157.689 (−6,5 %) | 162.635 (−3,6 %) |
| | Eichwald | 104.280 | 96.805 (−7,2 %) | 97.509 (−6,5 %) |
| | Kieselbach | 143.029 | 138.480 (−3,2 %) | 142.891 (−0,1 %) |

- Eisenbart und Kieselbach verlieren nur noch 0–4 %. **Eichwald** (Tischler) bleibt bei etwa −6 %: Schrank und Prunktruhe sind teure Holzwaren, die außer Ratsherren und Bürgersöhnen niemand bevorzugt, und Holzwaren sind nur bei Halblingen beliebt. Das ist die gewollte Färbung der Standardstadt.
- Die wagemutigen Zeilen schwanken stark (Kieselbach +15 % bisher ist Rauschen der Gaunerstücke, nicht der Warenkorb).
- Stand der KI-Häuser am Ende (Köln, ausgewogen): Edler 3, Freiherr 57 (bisher Edler 5, Freiherr 55); kein Haus bankrott. Alle Tests unverändert grün, auch „Zwei Gießereien teilen sich den Silberring-Markt“.

### KI kauft Einrichtung (PR #177)

Gemessen auf main `821bc97` + Funktions-Branch `phase5/balancing-1` mit Kern Schritt 0 (`4f0d587`: gleicher Start, Abfrage Mehrgewinn) + diese Änderung – **noch vor** den neuen Preisen des Kerns (Datenversion 48, billigere Eisentür, Hauptbücher, Pfandkammer). `messen 30 20 Mensch x <Charakter>`, 20 Partien × 30 Jahre, drei KI-Häuser je Partie (60 Häuser). „Ohne“ = dieselbe Fassung ohne Abschnitt `ki` in `wirtschaft.json`. Vermögen Ø am Ende:

| Charakter | Haus | ohne | mit Einrichtung |
|---|---|---|---|
| ausgewogen | Eisenbart | 78.147 | 92.552 (+18 %) |
| | Eichwald | 65.606 | 88.841 (+35 %) |
| | Kieselbach | 74.232 | 99.685 (+34 %) |
| vorsichtig | Eisenbart | 77.768 | 87.440 (+12 %) |
| | Eichwald | 72.336 | 90.726 (+25 %) |
| | Kieselbach | 108.087 | 126.220 (+17 %) |
| wagemutig | Eisenbart | 56.466 | 73.726 (+31 %) |
| | Eichwald | 34.810 | 59.147 (+70 %) |
| | Kieselbach | 37.617 | 53.067 (+41 %) |

- **Gekaufte Stücke** je KI-Haus in 30 Jahren: ausgewogen Ø 4,9, vorsichtig Ø 3,8, wagemutig Ø 5,0. Jedes Haus kauft Gutes Werkzeug, Meisterwerkzeug (ab Stufe 2), Lederschürzen und das Sonderstück seines Handwerks (Blasebalg, Leimofen, Flaschenzug); die Eisentür 52-mal (ausgewogen) bzw. 60-mal (wagemutig), bei den Vorsichtigen nie – dort stiehlt kein KI-Haus. Regale, Löschfass und die Stücke der Umlandbetriebe nie (keine Gulden-Wirkung, kein Brand bzw. keine Einrichtung).
- **Stand am Ende:** ausgewogen Edler 58, Patrizier 2 → Edler 29, Freiherr 31; vorsichtig Edler 34, Freiherr 23, Gemeiner 3 → Edler 16, Freiherr 41, Gemeiner 3; wagemutig Edler 28, Patrizier 32 → Edler 55, Freiherr 4, Patrizier 1. Kein Haus bankrott.
- Die Werkzeuge (10 % schneller je Stück, für alle Waren) machen sich deutlich unter 4 Jahren bezahlt; der große Zuwachs zeigt, dass die Einrichtung für jeden lohnt, der sie kauft – auch für den Spieler. Die gemeinsame Messung mit den neuen Kern-Werten macht der Teamleiter.

### KI nach Meinungen (PR #231)

Gemessen auf main `391874f5` (bis `b9825f32` nur Infra) + `13531d4d`, `messen bericht 20 30` gegen main (Werte von main gleich `balancing-2026-10-28-charakterzuege.json`) → `docs/messungen/balancing-2026-10-28-meinungen.json`: KI ÷ Bezugsspieler mit der Strategie der KI (Median) 1,01 → 1,11, davongezogen 3 → 3 von 90, abgeschlagen 1 → 1; „Schwer“ 1,79 → 1,78; Geschenke der KI-geführten Messspieler je Jahr −25 … −92 → −14 … −55 (Aktivitäten statt Geschenke, Abnahme je weiterem Geschenk), Familienkosten +6 … +29 (Aktivitäten); Diebstahl 0,80 → 0,81, Einbruch 0,69 → 0,66, Sabotage 0,01 → 0,02 je Jahr; Spitzel 91 → 92, Gericht 231 → 216 je Jahr; Karren in Not 7 → 8. Sonde (30 Partien): KI-Häuser verheiratet nach 3 Jahren 88/90 wie main, nach 6 Jahren 90/90 (main 89/90).

### Schankschluss (PR #274)

Gemessen auf main `24963d29` + PR #274, Wirt-Partie (Spieler Wirt, eine Schänke, 123 Einwohner), Startwerte 1400 und 99, Tage 2–4, alle 5 Minuten mit `Wo(VergangeneMinuten)` gezählt; Ø je Viertelstunde, in Klammern der Höchstwert. Vorher und nachher zeichengleich (die Änderung prüft nur Daten); „Sonde“ = dieselbe Zählung mit der Uhrzeit wie in der Ton-Messung:

| Uhr | Schänke 1400 | daheim 1400 | unterwegs 1400 | Schänke 99 | daheim 99 | unterwegs 99 | Sonde Schänke 1400 / 99 |
|---|---|---|---|---|---|---|---|
| 20:00 | 10,4 (26) | 16,6 | 68,4 | 8,3 (20) | 11,2 | 74,9 | 24,7 / 20,0 |
| 20:45 | 35,8 (42) | 76,2 | 10,3 | 38,3 (47) | 71,0 | 13,0 | 24,7 / 20,0 |
| 21:00 | 18,7 (36) | 39,0 | 64,7 | 21,9 (44) | 37,3 | 63,1 | 37,3 / 40,0 |
| 21:45 | 78,0 (84) | 43,4 | 0,9 | 73,0 (78) | 48,6 | 0,8 | 37,3 / 40,0 |
| 22:00 | 29,3 (65) | 43,7 | 49,3 | 26,4 (65) | 48,7 | 47,2 | 116,0 / 113,7 |
| 22:15 | 0 (0) | 46,4 | 75,9 | 0 (0) | 52,9 | 69,4 | 116,0 / 113,7 |
| 22:30 | 0 (0) | 87,4 | 34,9 | 0 (0) | 95,3 | 27,0 | 116,0 / 113,7 |
| 22:45 | 0 (0) | 122,1 | 0,2 | 0 (0) | 121,8 | 0,6 | 116,0 / 113,7 |

- In der Viertelstunde ab 22:00 sitzen nur noch die, deren Abmarsch (0–9 Minuten nach der vollen Stunde) noch nicht gekommen ist; ab 22:10 ist die Schänke leer. Zwischen den vollen Stunden ist ein guter Teil der Stadt unterwegs (Wege 30 ± 10 Minuten), um 21:15 etwa 96 und um 22:15 etwa 69–76 auf dem Weg zur bzw. von der Schänke.
- Gäste und Umsatz der Schänke (Tage 1–10) und `messen 30 20` (Eisenbart Ø 176.661, Eichwald Ø 135.108, Kieselbach Ø 172.261) zeichengleich mit main.

## Entscheidungen (gemergt, verschoben 16.11.2026)

### Bürgerdichte und Tagesplan (PR #323)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Nutzer 5.11.2026 zu PR #317 (namenlose Statisten): „Die Passanten müssen schon echt sein, genauso anklickbar wie die anderen. Köln ist größer als die Greybox, da müssen auch mehr Leute sein.“ Befund: 25 Einwohner je Haus, Köln 223 für die ganze Stadt, am Heumarkt 1–4 Figuren. Ursachen: die Zahl hing nur an den Häusern (Köln hat 82 Hausplätze, bewohnt waren rund 40), tagsüber ruhten viele daheim (10 und 15 Uhr 40 von 223) und Knechte/Mägde dienten drinnen; mittags sitzt ein Fünftel in der Schänke, die übrigen laufen zur halben Stunde meist irgendwo durch die große Stadt. | 5.11.2026 |
| Zahl | `buerger.jeHausplatz` (6): Mit Karte ein Haushalt je freiem Hausplatz (Einwohnerplätze + Kulissenhäuser − Ratsherren- und Bürgerhäuser) mit 5–7 Personen. Köln 82 Plätze → rund 395 gewöhnliche, 418 Einwohner insgesamt (vorher 223); Greybox 40 → 167 (123). Ohne Karte oder wenn die Plätze weniger fassen als jeHaus × Häuser: alte Regel. Kein neues Wohnhaus teilt sich mehr den letzten Vorstadtplatz. | 5.11.2026 |
| Tagesplan | `buerger.tagesplan` (8–20 Uhr, `rastDraussen` 0,7, `besorgungen` 0,5): Wer ruht, rastet am nächsten Markt; Knechte und Mägde machen dort Besorgungen. Fest aus Nummer, Tag und Doppelstunde (`Wurf`), ohne Generator. Nur der Ort ändert sich, die Handlung nie. Auswahltafel: „hält ein Schwätzchen“, „macht Besorgungen“ (kleine Änderung in `Stadtansicht.Passanten.cs`, Bereich darstellung). | 5.11.2026 |
| Wirtschaftsgewicht | Erste Fassung (alle zählen, Warenkorb anteilig gewichtet) machte den Spieler mit einem Betrieb in Köln 10–20 % reicher; die Gegenprobe `jeHaus` 50 nach alter Regel zeigte dasselbe – schon die Zahl wirkt über die Kopplungen. Jetzt zählen für Markt, Warenkorb, Schänke, Messe und Taschendiebe nur jeHaus × Häuser gewöhnliche Einwohner (`ZaehltFuerWirtschaft`); sie entstehen und würfeln wie vorher, die übrigen mit eigenem Generator. Ergebnis bitgleich (Test, Messung). | 5.11.2026 |
| Daten | Neue Felder nur im eigenen Abschnitt `buerger`, **keine Datenversion** nötig: Ohne die Felder rechnet alles wie bisher; alte Spielstände laden mit ihren mitgespeicherten Daten und Einwohnern unverändert (neue Felder im Spielstand fehlen dort und gelten als „wie vorher“). | 5.11.2026 |
| Darstellung | Ab 300 Einwohnern rechnet die Darstellung außerhalb des Bildes sparsamer (`VieleFiguren`, kleine Änderung im Bereich darstellung: `Stadtansicht.Passanten.cs`, `.Figuren.cs`, `.Marktbummel.cs`, `.Passantenausweichen.cs`). Das Ziel „+2 ms“ wird damit noch nicht erreicht (Messung unten); weitere Hebel bei darstellung. | 5.11.2026 |
| Tests | `BuergerDichteTests` (9): ohne Karte bzw. ohne Feld alte Zahl; Köln/Greybox ein Haus je Platz mit 5–7 Bewohnern; Zählende genau jeHaus × Häuser, auch nach Jahren; Tagesplan ändert nur den Ort (8–20 Uhr, Heim → Markt); tagsüber mehr am Markt, ab 20 Uhr niemand draußen rastend; Wurf fest und gleichverteilt; Köln und Greybox zwei Jahre mit und ohne – Vermögen, Nachfrage, Passanten, Handlungen gleich; Speichern/Laden mittags. Angepasst: zwei Prüfungen in `BuergerTests` (Dienst darf am Markt sein), `HafenRuhtTests` nimmt die neuen Felder heraus (Sollwerte vor dem Schalter). | 5.11.2026 |

### Torwache (PR #328)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Vorschlag „Wachen und Diebe“, Paket P1, vom Nutzer am 5.11.2026 mit allen Empfehlungen freigegeben: Torwächter als neue Einwohner-Rolle, echte anklickbare Figuren mit Namen, ohne Gewicht für die Wirtschaft; niemand bezahlt sie; Einfluss der Spieler nur wie bisher über den Stadthauptmann. | 5.11.2026 |
| Regel | Je Tor zwei Mannschaften zu je 2 Wächtern; Frühschicht vom Tagesbeginn bis 14 Uhr, Spätschicht ab 14 Uhr (Anmarsch 13:45–14:00, Abmarsch der Frühschicht 14:00–14:15, je Platz 3 min versetzt), ab 20 Uhr bleibt einer. Mannschaften tauschen täglich. Ruhestand am Jahresende, wenn älter als volljährig + 60 % der Jahre bis zum Sterbealter. Alles fest aus der Uhr bzw. eigenem Generator. | 5.11.2026 |
| Daten | `buerger.torwache` (`jeTorTag` 2, `jeTorNacht` 1, `wechsel` 14, `nachtAb` 20, `weg` 15) und Rolle „Torwächter“ (Gewicht 0, Arbeitsort Tor) im eigenen Abschnitt, **keine Datenversion**: ohne den Abschnitt keine Torwache. Alte Spielstände laden mit ihren mitgespeicherten Daten, also ohne Torwache. | 5.11.2026 |
| Wirtschaft | Nicht in `Einwohner`, keine Nummer aus der Zählung, eigener Generator: bitgleich (Test `BuergerTorwacheTests`: ganzer Spielstand ohne die Torwache gleich, Köln und Greybox, drei Jahre). Keine Messung nötig. | 5.11.2026 |
| Tests | `BuergerTorwacheTests` (7): Zahl je Karte (Köln 40, Greybox 12, ohne Karte/Daten 0); Namen eindeutig, nicht in der Einwohnerliste, per Nummer auffindbar; Schichtplan über einen Tag und Tausch am nächsten; Anteil des Weges; Wirtschaft bitgleich; Spielstand und Ruhestand nach 30 Jahren; Datenprüfung. | 5.11.2026 |
| Test gekürzt (PR „Torwache-Test kurz“) | „Spielstand geladen … Ruhestand“ lief 30 Spieljahre in Original und geladener Partie (208–233 s, ein Drittel der Testzeit), jetzt etwa 2 s: Am Stichtag (13:50) sind ein Drittel der Wächter eins über, ein Drittel genau an der Ruhestandsgrenze; der erste echte Jahreswechsel läuft in beiden Partien, die übrigen 29 nur über `Torwache.Jahresende`. Strenger als vorher: Grenze genau (Alter ≤ Grenze statt ≤ Grenze + 1, „genau an der Grenze“ bleibt noch ein Jahr), Nachfolger jung und mit fortlaufender Nummer, geladene Partie in allen Feldern (Nummer, Geburtsjahr, Volk, Glaube, Dienst) statt nur im Namen gleich, mindestens 5 natürlich Nachgerückte unter den unveränderten Wächtern. Gegenprobe: Würfelstand bzw. Nummernzähler nicht geladen, kein Jahresende der Torwache, Ruhestand ein Jahr zu früh, Nachfolger nicht jung – jeder Fehler macht den Test rot. | 7.11.2026 |

### Hafenarbeit (PR #334)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Entladen Stufe 3: Träger am Hafen sind echte Einwohner (Option „Kern-Zustand Hafenarbeit“, #317 mit Statisten abgelehnt). Ablauf nach Entscheidung des Nutzers vom 6.11.2026: gearbeitet wird, solange ein Schiff liegt, auch vor 8 Uhr; Träger Hand in Hand mit dem Kran, der Stapel nur Puffer, Nachlauf höchstens etwa eine Stunde, dann ist der Steg leer und die Ware im Stapelhaus; dazu ein Vorarbeiter, der beaufsichtigt und im Dunkeln eine Laterne trägt. | 6.11.2026 |
| Fahrplan | Der Fahrplan des Zierschiffs zog wörtlich aus der Darstellung in den Kern (`Zierfahrplan`): reine Funktion von Minute und Fahrzeit, Streuzahl der Fensternummer, ohne gemeinsamen Zufall. Test gegen die alte Rechnung über 40 Jahre (jede Dreiviertelminute, Fahrzeit 20/35/70); Bild vorher und nachher gleich. | 6.11.2026 |
| Wer | 2–4 Träger je Besuch (fest aus Tag und Fensterhälfte), aus der Rolle `rolle` (Tagelöhner) nach einem Rang aus Nummer, Tag und Fensterhälfte – jeden Besuch andere. Vorarbeiter: der älteste freie Tagelöhner (meist derselbe, „Hafenmeister“). Frei ist, wer ruht, flaniert, einkauft oder (bei Arbeitsort Markt) arbeitet; wer einkehrt oder betet, geht dorthin und wird abgelöst: Der Neue eilt herbei (Abmarsch zur vollen Stunde, kürzester Weg), der Abgelöste bleibt, bis er da ist, plus eine Runde, und ist vor der nächsten vollen Stunde am neuen Ort. Ein neuer Vorarbeiter kommt möglichst nicht aus den Trägern. Prüfung (Opus): Befunde zu Ablösung, Wegen über die volle Stunde, Laden zur vollen Stunde und Arbeitsort Hafen behoben. | 6.11.2026 |
| Wirtschaft | Keine Wirkung: Nur Ort (`Stadtort.Hafen`, Stelle „Stapel“ bzw. „Stegkopf“) und Weg ändern sich; `OhnePlan` bildet den Hafen auf den Ort ohne Hafenarbeit zurück, damit der Generator der Bürger dieselben Würfe macht. Test: Vermögen aller Häuser und der ganze Spielstand ohne Orte und Wege gleich, Köln und Greybox, drei Jahre. Kein Lohn, keine Ware. | 6.11.2026 |
| Lohn | Kein Lohn, reine Darstellung (Nutzer 06.11.) | 6.11.2026 |
| Daten, Spielstand | Eigener Abschnitt `buerger.hafenarbeit` (`rolle`, `traegerVon` 2, `traegerBis` 4, `stuecke` 18, `runde` 12), keine Datenversion; ohne Abschnitt keine Hafenarbeit (Stapel wie seit #332). Kein neues Feld im Spielstand: Ort, Stelle und Weg der Einwohner reichen, `Stadtort.Hafen` ist ein neuer Enum-Wert am Ende (als Text gespeichert). | 6.11.2026 |
| Zeitraffer | Ein Gang (Stapel – Lagerhaus und zurück, etwa 2 × 16 m) dauert 12 Spielminuten, bei Tempo 1 gut neun Sekunden: Die Träger eilen wie der Kran im Zeitraffer. Echtes Gehtempo bräuchte etwa 30 Spielminuten je Gang und ginge weit über die Liegezeit hinaus. Abgelegt wird am Lagerhaus des Hafenmodells; das Stapelhaus der Kölner Karte steht 82 m entfernt und ist nicht das Ziel. | 6.11.2026 |
| Bündel (PR „Hafen-Feinschliff“, von Darstellung) | Der Kran hebt je Hub ein Bündel von `Zierfahrplan.HubGroesse` = 3 Stücken (6 Hübe statt 18, damit das Kranhaus langsam schwenken kann). `Hafenarbeit.Planen`: Die Stücke eines Bündels setzt der Kran zugleich ab bzw. hebt sie zugleich (`AufStapel`/`VomStapel` gleich, `nimmt`/`ab` je Stück 0,05 min versetzt); die Träger tragen weiter einzeln. Hübe aus `Zierfahrplan.HubAnteil`: Entladen 2–88 % der Liegezeit mit kürzerem erstem Hub (`ErsterHubGewicht` 0,5, sonst läge der Nachlauf bei zwei Trägern bei 59 min), Beladen 8–90 % in gleichen Hüben. Beladen wählt den Träger mit den wenigsten Gängen, dann den am spätesten gebrauchten: Gänge je Träger 18 / n abgerundet bis aufgerundet, Nachlauf höchstens etwa 55 min. | 7.11.2026 |
| Tests | `BuergerHafenarbeitTests` (10): Fahrplan wie bisher; Hübe schließen lückenlos aneinander; Schichten (2 je Tag, keine im Winter, Gänge ohne Überschneidung und gleichmäßig verteilt, Stapel vor dem Niederländer leer, danach leer, Nachlauf ≤ 57 min); Einwohner am Hafen (n Träger und ein Vorarbeiter, auch vor 8 Uhr, ältester als Vorarbeiter, kommt zuerst und geht zuletzt, danach niemand); Wirtschaft bitgleich; in jeder Minute des Tragens alle da und Wege vom Hafen vor der nächsten vollen Stunde fertig (drei Startwerte); Rolle Knecht holt niemanden von der Arbeit; Spielstand mitten in der Schicht und zur vollen Stunde; ohne Abschnitt; Datenprüfung. | 6.11.2026 |

### Karren und Bauort nach dem Karrenweg (PR #282)

Gemessen auf main `880e3387` und phase5/gehtempo `dd347586` („vorher“) + dieser Branch (`5314f99d`; `ad482322` ändert nur den Tausch in der Not), `messen bericht 20 20 --teile=5 --karte=greybox`. KI-Stärke: Der Bezugsspieler (Schmied, Mensch) wird von der KI geführt; Reinvermögen nach 20 Jahren, Mittel ± Fehler des Mittels:

| Greybox | main | vorher | nachher |
|---|---|---|---|
| Normal: Bezugsspieler | 68.066 ± 3.060 | 56.004 ± 2.730 | 62.268 ± 2.434 |
| Normal: KI-Häuser | 78.461 ± 2.826 | 69.017 ± 2.921 | 74.507 ± 2.966 (−5,0 % gegen main) |
| Normal: Median KI ÷ Bezug, davongezogen | 1,08, 3/60 | 1,14, 9/60 | 1,11, 3/60 |
| Schwer: Bezugsspieler | 68.162 ± 1.821 | 46.818 ± 2.960 | 63.499 ± 2.890 |
| Schwer: KI-Häuser | 119.993 ± 2.666 | 110.814 ± 2.747 | 116.029 ± 2.112 (−3,3 %) |
| Schwer: Median, davongezogen | 1,81, 14/60 | 2,27, 43/60 | 1,83, 24/60 |
| je Haus Normal (Eisenbart, Eichwald, Kieselbach) | 86.760, 63.364, 85.260 | 79.036, 56.492, 71.524 | 86.999, 60.847, 75.675 |

Kein Bankrott. Woher der Rückgang kam (Greybox, Normal, 4 Startwerte, Jahr 15, je KI-Werkstatt): vorher lagen 7 von 23 Werkstätten über 60 min vom Markt (gebaut „an der Ringgasse“ und „am Felsenhang“, 99–174 min, drei Handkarren, 44 % Stillstand, Gewinn Ø 435 statt 4.072); mit Karrenwahl allein 31 % Stillstand, Gewinn 621; mit Bauort nach Karrenweg nur noch 2 weite, alle Werkstätten zusammen 73.613 (vorher 68.197, main 73.025). Einzelne Versuche (8 Startwerte, Greybox): immer Pferdekarren im Umland KI Schwer +1,8 %, Ochse und Tausch +1,3 %, immer Handkarren −10 %. **Köln** (Teil 5, 20 Startwerte) lief bei Abgabe noch (Rechner mit Last um 30); nachtragen.

### Umland nach dem Karrenweg (PR #286)

Gemessen auf main `ec36ff33` + dieser Branch (`97001082`, mit den Häusern in Deutz), `messen bericht 20 20 --teile=5 --karte=koeln|greybox --parallel=3`, 20 Startwerte, Reinvermögen nach 20 Jahren (Mittel ± Fehler). Keine Partie mit Fehler, kein Bankrott, kein Haus erloschen.

| | main ec36ff33 | Branch |
|---|---|---|
| Köln Normal: ausbauender Spieler (Bezug) | 56.503 ± 3.987 | 54.240 ± 4.070 |
| Köln Normal: KI-Häuser | 65.793 ± 1.576 | 66.805 ± 1.782 (+1,5 %) |
| Köln Normal: Median KI ÷ Bezug, davongezogen | 1,18, 15/140 | 1,26, 16/140 |
| Köln Schwer: Bezug / KI-Häuser | 77.280 / 95.778 | 79.314 / 100.162 (+4,6 %) |
| Köln Schwer: Median, davongezogen | 1,24, 18/140 | 1,23, 25/140 |
| Köln Umland Normal: Betriebe, Gewinn je Jahr, Stillstand | 287, 1.322, 16 % | 265, 1.405, 13,6 % |
| Köln: Holzschlag im Eichenforst gepachtet (Betriebsjahre, Normal / Schwer) | 230 / 291 | 12 / 0 |
| Greybox Normal: Bezug / KI-Häuser, davongezogen | 62.268 / 74.507, 3/60 | 61.749 / 75.344, 4/60 |
| Greybox Schwer: Bezug / KI-Häuser, davongezogen | 63.499 / 116.029, 24/60 | 61.613 / 117.546, 25/60 |

Die KI-Häuser in Köln gewinnen etwas (Normal innerhalb des Fehlers, „Schwer“ +4.400), das Ziel 75.482 (alter main, Teil 5, 10 Startwerte) erreichen sie nicht: Die Umlandbetriebe der KI-Häuser liegen auf der Karte 220–290 Minuten vom Markt, ihr Stillstand bleibt (Holzschläge 21–29 %), und der Gewinn je KI-Haus aus dem Umland in 20 Jahren bleibt bei ≈ 26.400 (alter main 32.971). Was die Änderung bringt, ist das Meiden des Eichenforsts (75 Gulden im Jahr) und eine bessere Wahl der Liegenschaften (Umland 1.405 statt 1.322 je Jahr, Neubauten +2.600 je Haus). „Schwer“: 25 statt 18 von 140 KI-Häusern ziehen davon (> 2× Bezug) – der Bezugsspieler schwankt dort stark (± 7.365). Der Rest ist Karte (Lage des Umlands) oder Kern (Höchstdauer, Karren). Messdateien im Notizordner (`…/scratchpad/deutz-ki/mess/`).

### Karren-Höchstzahl: Umland bis 5 Karren (PR #286)

Gemessen auf main `ec36ff33` + dieser Branch (`adfd5f2d`), wie oben (`messen bericht 20 20 --teile=5`, 20 Startwerte; die Messdatei nennt als main `4220c631`, den Stand von origin/main zur Messzeit – der Branch ist darauf nicht neu aufgesetzt). „Vorher“ = derselbe Branch mit 3 Karren (`97001082`). Keine Partie mit Fehler, kein Bankrott.

| | main ec36ff33 | 3 Karren | 5 Karren im Umland |
|---|---|---|---|
| Köln Normal: Bezug / KI-Häuser | 56.503 / 65.793 | 54.240 / 66.805 | 55.547 / 66.339 |
| Köln Normal: davongezogen | 15/140 | 16/140 | 11/140 |
| Köln Schwer: Bezug / KI-Häuser | 77.280 / 95.778 | 79.314 / 100.162 | 78.584 / 99.893 |
| Köln Schwer: davongezogen | 18/140 | 25/140 | 26/140 |
| Köln Umland Normal: Gewinn je Jahr, Stillstand | 1.322, 16 % | 1.405, 13,6 % | 1.427, 11,7 % |
| Holzschlag Hardevust / Kleingedank, Stillstand Normal | 28,1 / 23,8 % | 28,8 / 23,3 % | 20,4 / 19,9 % |
| dieselben, Stillstand Schwer | 26,8 / 22,2 % | 25,8 / 21,5 % | 16,6 / 16,9 % |
| Holzschlag Hardevust / Kleingedank, Gewinn je Jahr Normal | 705 / 839 | 799 / 871 | 980 / 938 |
| Greybox Normal: Bezug / KI-Häuser, davongezogen | 62.268 / 74.507, 3/60 | 61.749 / 75.344, 4/60 | 61.592 / 75.071, 6/60 |
| Greybox Schwer: KI-Häuser, davongezogen | 116.029, 24/60 | 117.546, 25/60 | 117.502, 25/60 |

Die Holzschläge stehen mit dem vierten (und fünften) Karren gut 8 Punkte weniger still und verdienen mehr; die KI kauft die Karren nur nach Stillstand. Das Vermögen der KI-Häuser ändert sich im Rahmen des Fehlers (± 1.700), „Schwer“ zieht die KI nicht öfter davon als mit 3 Karren. Ein erster Lauf mit der Schätzung beim Pachten für 5 Karren pachtete den Holzschlag im Eichenforst wieder (204 statt 12 Betriebsjahre, 43 % Stillstand) und ließ in „Schwer“ 34 von 140 KI-Häusern davonziehen; deshalb schätzt die KI das Pachten weiter mit 3 Karren (Befund H1 der Prüfung). Die Nachtfahrt ist damit nicht nötig.

### Ware der Schänke nach dem Ausschank – Kurzprobe (PR #292)

Gemessen auf main `6f80481b` + Branch phase5/jahreszeiten `e666edf6`, nur Köln, nur Wirt, **4 Startwerte** (Richtungsprobe, Fehler des Mittels weit über den Unterschieden): `messen jahreszeiten 20 4 --karten=koeln --beruf=Wirt --parallel=4` mit/ohne `--ohne-jahreszeiten` und `--ki-schaenke[=0.75]`. Reinvermögen J20 des Spielers, Gewinn der Betriebe (ohne Schiffe) über 20 Jahre, hergestellt je Jahr (Körnermahlzeit / Dünnbier / Starkbier):

| | ohne Jahreszeiten | mit Jahreszeiten | Δ |
|---|---|---|---|
| vorher (ohne `ki.schaenke`) | 39.694, Betriebe 53.577, 35 / 14 / 16 | 25.677, Betriebe 48.551, 54 / 4 / 8 | −35,3 % |
| `--ki-schaenke` (Anteil 1) | 38.476, Betriebe 49.884, 67 / 0 / 5 | 27.608, Betriebe 47.700, 70 / 0 / 2 | −28,2 % |
| `--ki-schaenke=0.75` | – | 30.676, Betriebe 49.962, 57 / 0 / 10 | – |

Mit Anteil 1 sieht die KI fast jede Ausschankware zum Ausschankpreis; je Arbeitsminute ist dann die Körnermahlzeit am besten, und die Schänke macht fast nur noch sie – der Gewinn der Betriebe sinkt (−2 / −7 %), weil der Überschuss doch zum Markt geht (bewirtet 55 von ≈ 70 Stück im Jahr, 16 Gäste je Jahr abgewiesen, weil der Karren alles über dem Vorrat von 15 mitnimmt). Mit 0,75 bleiben Starkbier und Marktanteil, die Betriebe verdienen mehr als vorher (+3 %). Der Abstand im Reinvermögen hängt stark an den Schiffen (je Lauf −0,8 bis +7,4 Tsd.) – erst die volle Messung entscheidet.

Befehle für den Grafik-PC (80 Startwerte, beide Karten, alle Aufbauten; jeweils auf demselben Stand):

```bash
P="dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen jahreszeiten 20 80 --karten=greybox,koeln --parallel=12"
$P --ohne-jahreszeiten                        --datei=schaenke-ohne.json        # Bezug ohne ki.schaenke (= Endmessung)
$P                                            --datei=schaenke-mit.json
$P --ohne-jahreszeiten --ki-schaenke          --datei=schaenke1-ohne.json
$P                     --ki-schaenke          --datei=schaenke1-mit.json
$P --ohne-jahreszeiten --ki-schaenke=0.75     --datei=schaenke75-ohne.json
$P                     --ki-schaenke=0.75     --datei=schaenke75-mit.json
```

### Bürgerdichte und Tagesplan (PR #323)

Gemessen auf main `3518c72f` + dieser PR: `messen buerger 20 8` (Köln und Greybox, alle KI-Häuser, Spieler KI-geführt: Schmied und Wirt mit einem Betrieb, Ausbau = Schmied wie ein KI-Haus; „alt“ = Abschnitt `buerger` ohne `jeHausplatz` und `tagesplan`). Reinvermögen Jahr 20 (± Fehler des Mittels), Jahr bis 10.000 Gulden:

| Karte | Aufbau | alt | neu | Bürger Ø Jahr alt / neu |
|---|---|---|---|---|
| Greybox | Schmied | 36.804 (± 3.008) | 36.804 (± 3.008) | 9,1 / 9,1 |
| Greybox | Wirt | 35.668 (± 2.574) | 35.668 (± 2.574) | 8,6 / 8,6 |
| Greybox | Ausbau | 63.712 (± 3.496) | 63.712 (± 3.496) | 12,3 / 12,3 |
| Köln | Schmied | 32.691 (± 2.962) | 32.691 (± 2.962) | 9,0 / 9,0 |
| Köln | Wirt | 28.110 (± 2.298) | 28.110 (± 2.298) | 9,0 / 9,0 |
| Köln | Ausbau | 63.234 (± 9.569) | 63.234 (± 9.569) | 10,6 / 10,6 |

Wert für Wert gleich, auch KI-Häuser, Marktfaktor und Warenkorb. Zur Einordnung die verworfenen Fassungen (Köln, Schmied / Wirt): alle zählen 38.248 / 32.571, dazu anteiliges Gewicht im Warenkorb 37.648 / 32.127, feste Auswahl ohne eigenen Generator 36.676 / 29.631; Gegenprobe `jeHaus` 50 nach alter Regel 39.163 / 30.929, `jeHaus` 26 32.462 / 29.907 (Rauschen eines anderen Laufs der Bürger: je Startwert bis ± 12.000).

Einwohner und wer zur halben Stunde in der Stadt zu sehen ist (Markt, Gasse, Tor, unterwegs in der Stadt; Mittel über 8 Startwerte × 3 Aufbauten × 20 Tage):

| Karte | | Einwohner | 8 Uhr | 10 Uhr | 12 Uhr | 15 Uhr | 18 Uhr | 20 Uhr | 22 Uhr | davon am Markt 10 / 15 / 18 Uhr |
|---|---|---|---|---|---|---|---|---|---|---|
| Köln | vorher | 223 | 206 | 122 | 127 | 123 | 151 | 123 | 94 | 39 / 35 / 35 |
| Köln | nachher | 418 | 387 | 268 | 240 | 264 | 300 | 240 | 177 | 153 / 119 / 97 |
| Greybox | vorher | 123 | 114 | 65 | 65 | 66 | 77 | 58 | 27 | 20 / 17 / 21 |
| Greybox | nachher | 167 | 155 | 105 | 97 | 105 | 115 | 92 | 36 | 59 / 49 / 48 |

Rechenzeit Kern (Köln, ein Lauf über 6 Jahre, eingeschwungen): 2,7 s gegen 2,8 s, also rund 0,9 ms mehr je voller Stunde (die Planung), im Mittel 0,015 ms je Takt.

Bilder (Vulkan auf der Grafikkarte, Pixel-Look, Köln, Alter Markt am Dom, Zoom 35 und 70, Tempo 2, vier Spielstunden Vorlauf; Ordner im Scratchpad des Auftrags, `buerger/`): Figuren im Bild bei Zoom 35 etwa 9 Uhr 11 → 10 (die Darstellung holt nach dem Start noch Wege nach), 12 Uhr 22 → 45, 18 Uhr 8 → 30, 19 Uhr 5 → 35, 22 Uhr 0 → 15 (Nachzügler mit Laterne, siehe darstellung.md). Der Heumarkt liegt am Südrand: Wer dort wohnt, geht zum nächsten Markt, die meisten zum Alten Markt.

Darstellung (Köln, 12 Uhr, Zoom 70, Tempo 1, NAS mit RTX 2000): Passanten 5,4 → 10,8 ms je Bild, mit der Sparstufe ab 300 Einwohnern 9,6 ms; Bildzeit 46 → 76 ms, mit Sparstufe 64 ms. **Das Ziel „höchstens +2 ms“ ist in der Darstellung nicht erreicht** – Hebel siehe `docs/bereiche/darstellung.md`, „Offen“; wer es leichter will, senkt `buerger.jeHausplatz` (wirkt nicht auf die Wirtschaft).

## Entscheidungen und Messungen (gemergt, verschoben 30.11.2026)

### KI nach Stress (PR „Kern: Charaktersystem Teil 3b – Stress“, vom Kern mitgebaut)

| Thema | Entscheidung | Datum |
|---|---|---|
| Meiden | Ab der ersten Stufe (Stress des Oberhaupts ab 40) lässt `KiRivale.Befehlen` jeden Befehl, der dem Oberhaupt Stress brächte (`Familienbuch.StressDurch(konto, befehl)` > 0) – still, ohne Meldung (sonst käme jede Stunde dieselbe). So heuert ein ehrliches Oberhaupt keine Bande mehr an, ein scheues gibt kein Gastmahl, ein bescheidenes baut kein Stadtpalais, ein gieriges schenkt nicht über 200; Ventile (negativ) bleiben erlaubt. Eine Schleife mit Befehlen gibt es nur in der Lebensweise, und die bricht bei „nein“ ab. | 09.11.2026 |
| Ventil | In der Politikstunde nach allem anderen (`Ventil()` nach `Trainieren`), wenn das Oberhaupt mindestens `stress.kiVentilAb` (20) hat: unter allen Aktivitäten mit dem eigenen Ehepartner und den Ratsherren, die dem Oberhaupt Stress abbauen (nie eine, die es nicht mag), die mit dem meisten Abbau je AP für beide Beteiligten zusammen (`StressVorschau`: Hat der Ehepartner selbst Stress, zählt seiner mit), dann mehr Meinung, weniger Gulden; nur mit voller Reserve danach. Es nutzt nur Aktionspunkte, die nach Familie, Verteidigung, Rat, Gaunerei und Üben noch da sind. Erst gebaut: der Ehepartner nur, wenn er selbst 20 Stress hat, und dann ohne Rückfall auf die Ratsherren (Befund der Prüfung). | 09.11.2026 |
| Werbung | Muss die KI einen Ratsherrn umwerben (`BesteAktivitaet`) und sucht ihr Oberhaupt ein Ventil, nimmt sie zuerst eine Aktivität, die es abbaut („zählt doppelt“: Meinung und Ruhe); sonst wie bisher (was es mag, dann die beste Wirkung). | 09.11.2026 |
| Vorsicht und Pump | Ab „zermürbt“ Raubfurcht × `kiVorsicht` (1,2) über `Familienbuch.KiStressVorsicht` in `Vorsicht` (Eskorte, Schiffe). „Nicht mehr auf Pump“ ändert nichts: Die KI nimmt keine Kredite (Balancing-Bericht: 0 Kredite in 1.320 Partien). | 09.11.2026 |
| Tests | `KiStressTests` (3): angespannt meidet Bande (ehrlich) und Gastmahl (scheu), ein Ventil bleibt erlaubt; Gegenproben verschlagen und ruhig. Mit 30 Stress zecht ein geselliges Oberhaupt in der Politikstunde („sucht Ruhe vom Stress“, Eintrag „mag es (gesellig)“), mit 15 nicht. Zermürbt: `ErwarteteFahrtkosten` mit Vorsicht × 1,2, angespannt wie vorher. | 09.11.2026 |

### KI nach Stress (PR „Kern: Charaktersystem Teil 3b – Stress“, vom Kern gemessen)

Gemessen auf main `432ceee2` + `a3ed79df` (Einzelheiten in `kern.md` und WIRTSCHAFTSMODELL „Stress“): KI ÷ Bezug (Median) 1,15 → 1,13, „Schwer“ 1,83 → 1,80, Gaunerei der KI 0,45 / 0,80 / 0,17 → 0,44 / 0,79 / 0,17 je Jahr, Karren in Not 0 → 1. `messen stress 20 30`: Die Oberhäupter sind in 99,8 % der Jahre ruhig, keines bricht zusammen; Ventile etwa 7 je 100 Oberhaupt-Jahre (Abbau zusammen etwa 110), keine Aktivität, die das Oberhaupt nicht mag. Gemieden wird darum selten – die KI kommt kaum über 40. Nachtrag mit den Quellen von außen (main `047cabd9` + `1961140a`, `messen stress 40 20`): KI ÷ Bezug 1,14, „Schwer“ 1,85, Gaunerei 0,44 / 0,77 / 0,17; in 16,3 % der Oberhaupt-Jahre wird es angespannt oder mehr (vorher 2,6 %), je Leben gut 4 Jahre angespannt, 23 % der Oberhäupter einmal zermürbt, 2,8 % brechen zusammen. Die Ventile kommen damit öfter zum Zug (Abbau zusammen etwa 450 je 100 Oberhaupt-Jahre); das Meiden ab 40 bleibt wie gebaut.

## Entscheidungen (gemergt, verschoben 15.12.2026)

### Marktrunde der Streife (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Befund | In Köln war die Marktrunde der Streife vom Wachhaus am Heumarkt nur 5 m lang. Die Runde ging von der Tür zum Knoten des Gassennetzes im Umkreis Halb + 25 m um den Platz, der von der Tür aus am kürzesten zu erreichen war (samt Rest bis zur Mitte), und auf demselben Weg zurück. Das Wachhaus (Werkstattplatz an der Rheingasse) hängt 31 m vor der Mitte des Heumarkts an der Rheingasse, also schon im Umkreis (37 m); auf einer geraden Straße zum Platz sind alle Knoten gleich teuer, gewählt wurde der erste, der vor der Tür. Getrennte Teile des Gassennetzes (Vermutung in `darstellung.md`) waren es nicht. | 08.11.2026 |
| Regel | `Marktrunde.Planen` (`game/scripts/Marktrunde.cs`, reine Rechnung ohne Godot, vom Test mitübersetzt): Um den nächsten Platz vier Seiten (Nord, Ost, Süd, West, je nachdem, ob ein Punkt mehr längs oder quer liegt); je Seite der äußerste Knoten auf einem Weg der Karte in einem Ring (15, 35, 60, 90, 130 m über den Rand des Pflasters), nur auf derselben Seite der Mauer wie der Platz. Die Streife geht von der Tür zuerst über den Platz (seine Mitte), dann reihum über die Seiten (beide Richtungen probiert), die Seite nahe der Tür zuletzt, und zurück zur Tür, jedes Stück auf dem kürzesten Weg des Gassennetzes. Über den Platz zuerst, weil ein Wachmann in einer Schicht (zwei Spielstunden, bei Tempo 1 etwa 150 s) nur rund 140 m weit kommt und danach an der Tür neu beginnt (Regel der Darstellung, `StreifeSchichtWeg`): So ist er in jeder Schicht auf dem Markt, auch wenn er die Runde nicht ganz schafft. Genommen wird der engste Ring mit 150–400 m, mindestens drei Seiten und höchstens einem Viertel doppelt gegangenem Weg (`HoechstDoppelt`; ohne diese Grenze ging die Runde im Spiel erst 15 m die Rheingasse hinauf und zurück, weil das Gassennetz an jedem Hofanschluss einen Knoten hat); gibt es keinen, in der richtigen Länge die mit drei Seiten und dem wenigsten doppelten Weg, sonst die kürzeste über 400 m, sonst die längste unter 150 m. Kein Sonderfall für Köln, keine Kartenangabe. Viertel- und Mauerrunde unverändert (fehlen ihre Punkte, geht der Wachmann wie bisher über den Markt, jetzt die neue Runde). | 08.11.2026 |
| Wirkung | Nur Bild (Darstellung, kein Kern, kein Spielstand, kein Zufall). Köln, Wachhaus am Heumarkt: 5 m → 328 m im Spiel (Klicktest, `[streife]`): die Rheingasse hinab über den Heumarkt bis zum Kartäuserwall, an der Mauer nach Westen, die Hohe Straße hinauf, die Bayenstraße nach Osten und die Rheingasse hinab zur Tür. In einer Schicht schafft der Wachmann davon etwa die ersten 90–140 m (über den Heumarkt und an der Mauer entlang). Im Test (Netz des Kerns) 295–351 m je nach Dichte der Knoten, doppelt gegangen 0–14 %; von allen Werkstattplätzen der Stadt 216–327 m. In Deutz (Neumarkt, Straßen nur als Stern ohne Ring) bleibt es beim Hin und Zurück, so lang wie nötig. | 08.11.2026 |
| Tests | `StreifeMarktrundeTests`: Köln, Heumarkt mit Knoten nur an den Stützpunkten, alle 10 m und alle 4 m: 150–400 m, höchstens ein Viertel doppelt, an der Tür begonnen und beendet, jeder Punkt und alle 2 m dazwischen auf einem Weg oder dem Pflaster, mindestens drei Seiten, innerhalb der Mauer (das Tor am Ende der Rheingasse zählt mit); von jedem Werkstattplatz der Stadt mindestens 150 m auf Wegen; Wahl der Haltepunkte fest und unabhängig von der Reihenfolge. Gegenprobe: mit der alten Regel nachgebaut sind die beiden Köln-Tests rot (71 bzw. 83 m im Netz des Kerns; im Spiel waren es 5 m, weil dort der Hofanschluss vor der Tür ein Knoten ist). | 08.11.2026 |

### KI nach Geheimnissen (PR „Kern: Charaktersystem Teil 3c – Geheimnisse“, vom Kern mitgebaut)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gegen Häuser | `Geheimnispolitik()` in der Politikstunde nach `Anklagen()`, für jedes nutzbare Geheimnis einer Person eines anderen Hauses (nach Nummer): Ein Haus, über das das Oberhaupt gut denkt (`Verschont`, ab `kiVerschontAb`), bleibt unberührt. Mord immer anzeigen; Ehebruch und Ketzerei anzeigen bei Hass (`Verhasst`), Ketzerei auch mit frommem, beides mit jähzornigem Oberhaupt – nur mit Reserve nach Gebühr und Entschädigung. Sonst gierig oder verschlagen ein Erpresserbrief: `geheimnisse.ki.anteil` (10 %) vom Bargeld des Opfers, auf 50 gerundet, höchstens `hoechstens` (1.500). Ist ein Brief beantwortet und das Wissen noch da (`GeheimnisWissen.BriefIm`, das Opfer hat nicht gezahlt), macht sie die Drohung wahr: Anzeige, wenn es ein Vergehen ist, sonst Bloßstellen. Sonst Bloßstellen, wenn das Haus ihr bei der Wahl im Weg steht (bewirbt sich um dasselbe Amt oder hält es). Sonst schweigt sie. | 09.11.2026 |
| Ratsstimme | `RatsstimmenErpressen()` in `Politik()` zweimal: nach der Bewerbung (vor `FuerWahlWerben`) und beim eigenen Statut-Antrag (vor `FuerStatutWerben`). Für jeden Ratsherrn, dessen Stimme fehlt (`BrauchtWahlstimme`/`BrauchtStatutstimme`: sitzt im Rat, nicht schon erpresst, stimmt bei der eigenen Wahl nicht sicher für sie bzw. beim eigenen Statut nicht dafür), das erste nutzbare Geheimnis – nie mit ehrlichem Oberhaupt, und nur so viele, wie zur Mehrheit fehlen (`FehlendeWahlstimmen`: Mehrheit der Wähler; `FehlendeStatutstimmen`: Mehrheit der besetzten Sitze; erpresste und sichere zählen schon – Befund der Prüfung: jede Erpressung ist eine Spur und kostet Meinung). `WahlKosten` und `FuerStatutWerben` zählen eine eigene erpresste Stimme als sicher (keine Geschenke dafür). Verschlagen und gierig „bevorzugt“ ist damit erfüllt, dass alle außer Ehrlich es tun (einfachere Lösung). | 09.11.2026 |
| Spitzel auf Ratsherren | Fehlt danach noch eine Stimme ohne bekanntes Geheimnis, ein Spitzel auf diesen Ratsherrn (`SpitzelAnsetzen("R:Name")`) – aus dem Budget der Spitzel auf Häuser (höchstens jedes zweite Jahr einer, PR #208; der Ratsherr geht vor, weil `Politik` vor `Anklagen` läuft), nur mit Aktionspunkten für Spitzel und Erpressung und mit Reserve. Erst gebaut: höchstens einer im Jahr – die Probe (`messen geheimnisse 20 5`) zeigte 17 je Partie, weil die meisten Ratsherren kein Geheimnis haben; jetzt 6,8 je Partie (`messen geheimnisse 20 20`), und die Spitzel auf Häuser sinken von 94 auf 68 Gulden im Jahr (ein Betrieb, KI geführt). | 09.11.2026 |
| Messung | Gemessen vom Kern (WIRTSCHAFTSMODELL „Geheimnisse“, main `5a7f6c51` + 3c `09b61b2c`): je Partie (20 Jahre, 80 Partien) 3,4 erpresste Ratsstimmen (74 % der Partien), 6,8 Spitzel auf Ratsherren, 0,8 Briefe (46 %, 0,56 bezahlt), 0,49 Anzeigen (0,35 schuldig), 0,55 Bloßstellen; KI ÷ Bezug 1,14 → 1,05, Berufe 9/10 im Band wie ohne Geheimnisse (Tischler −15,3 %). Ketzerei-Regel (Entscheidung des Nutzers): `GeheimnisSchaden` und die Anzeige folgen `Geheimniswesen.KeinVergehen`; kaum Wirkung, weil in KI-Partien selten ein Stadtglaube gilt. | 09.11.2026 |
| Opfer | `Unterweltschutz` zahlt einen Brief mit Geheimnis, wenn der Betrag unter `GeheimnisSchaden(nummer)` liegt und die halbe Reserve bleibt: das Schlimmere aus Anzeige (Buße der Art, gedeckelt wie am Gerichtstag, + Pranger 500 + Kerker 1.500 + drei Jahre Amtseinkommen – nur bei einem Vergehen – `Geheimniswesen.KeinVergehen`, Ketzerei nur mit Stadtglauben und Bekenntnis des Inhabers zu ihm) und Bloßstellen (Ansehen × `guldenJeAnsehen` (100) × Jahre der Schande). Angezeigt, rechnet `Verteidigen` Buße und Kerker des Geheimnisses zum Nutzen eines Freispruchs (Befund der Prüfung; Mord mit 25 Beweiskraft ist ohnehin nicht zu kippen). | 09.11.2026 |
| Tests | `KiGeheimnisTests` (4): Mord angezeigt und verurteilt, verschont ein Haus mit Meinung +100 (Gegenprobe); gierig ein Brief (≤ 1.500), still schweigt (Gegenprobe), nach der Ablehnung wird es öffentlich; Ratsstimme beim eigenen Antrag (verschlagen ja, ehrlich nein) und Spitzel auf den nächsten Ratsherrn ohne Wissen; als Opfer 100 Gulden gezahlt, 9.000 nicht. | 09.11.2026 |

### Vorarbeiter und Einrichtung nach jeder Wirkung (PR „Kern: Personal-Nacharbeit …“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Grundsatz | Die KI rechnet weiter nur mit dem Kern (`Personalwesen.MehrgewinnJeJahr`, `Werkstattwesen.Amortisationsjahre`); seit Datenversion 79 (`werkstatt.jedeWirkungRechnen`) bringen dort auch Lager, Fänge, Spuren, Einbruch, Hehlerei, Razzia, Streife und Geleit Gulden (kern.md, „Personal-Nacharbeit“). Der Gleichstand „erste der Wahl“ (PR #224) kommt dadurch seltener vor: Ein Meisterdieb ohne Einbrüche wird eher „Vorsichtig“ oder – wenn fremde Wachen Razzien machen – „Verschwiegen“ statt „Einbrecher“ (0). | 09.11.2026 |
| Durchfluss | `KiRivale.Durchfluss` ruft `Werkstattwesen.Durchfluss` (dieselbe Formel, jetzt im Kern; bitgleich). | 09.11.2026 |
| Lager nicht doppelt | `EigenschaftWert` im gebremsten Umland (ab `StillstandFuerKarrenkauf`, Fahrzeit nach Weglänge) rechnet das Lager wie bisher selbst und zieht den Lagerteil des Kerns (`Werkstattwesen.LagerMehrgewinn`) ab; ohne den Schalter ist er 0, also bitgleich. Werkstätten und das übrige Umland nehmen den Kernwert. | 09.11.2026 |
| Wache | Wachhunde, Kettenhemden, Streifengänger und Geleitmann bringen dem eigenen Haus kaum Gulden (sie schützen alle) – die KI kauft sie fast nie; Hellebarden nur mit viel Kopfgeld aus Urteilen nach eigenen Razzien. Entscheidung des Nutzers über den Teamleiter (9.11.2026): so lassen (Variante A). | 09.11.2026 |
| Tests | `KiPersonalNacharbeitTests` (3): Ein KI-Dieb kauft zum Jahresende die Lederhandschuhe, wenn eine fremde Wache Razzien macht (bezahlt in unter 4 Jahren); allein in der Stadt und ohne Schalter kein Stück; „Vorsichtig“ und „Verschwiegen“ bringen Gulden, „Hehlerfreund“ und „Einbrecher“ ohne Diebesgut nicht, ohne Schalter alle 0; im gebremsten Kölner Holzschlag gilt „Ordnungsliebend“ der KI mit und ohne Schalter gleich viel (Lager nicht doppelt). `KiUmlandTests`: der Kern rechnet „Ordnungsliebend“ im gebremsten Holzschlag jetzt selbst, die KI bleibt bei ihrer Rechnung. | 09.11.2026 |

### Bauort nach dem Hafen (PR „Spiel-KI: Bauplatzwahl berücksichtigt den Hafen“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Offener Punkt „Hafenziel“ aus `kern.md`: Seit Datenversion 73 fährt ein Karren an den Hafen, wenn der offen ist und Hin- plus Rückfahrt dorthin kürzer dauern als zum Marktplatz (`Stadtwirtschaft.FaehrtZumHafen`); gehandelt wird dort mit demselben Markt. Die KI suchte Bauplätze nur unter den 20 nächsten am Markt und rechnete nur die Fahrt dorthin – in den Messungen fuhr kein Karren der KI zum Hafen (0 % auf Greybox und Köln). Auftrag des Teamleiters (9.11.2026): Bauplatzwahl um die Fahrzeit zum Hafen ergänzen, Winter und „Hafen ruht“ beachten. | 09.11.2026 |
| Regel | `KiRivale.Standort.cs`: Jeder Bauort zählt mit der Rundfahrt, die sein Startkarren im Mittel über die Jahre macht: `ErwarteteRundfahrt` = Markt − `HafenOffenAnteil` × max(0, Markt − Hafen) (Hin + Rück in Minuten, Fahrzeit am Bauort vom Kern: `FahrzeitAmBauort`, `FahrzeitZumHafenAmBauort`). Strikt kürzer wie im Kern, bei Gleichstand der Marktplatz. Gewählt wird das Minimum, bei Gleichstand der frühere Kandidat. | 09.11.2026 |
| Winter, Hafen ruht | `HafenOffenAnteil` = 3/4 mit Jahreszeiten (jedes Spieljahr ist eine Jahreszeit; im Winter ist der Hafen zu, Eis gibt es nur im Winter), ohne Jahreszeiten 1. „Hafen ruht“ (`schiffshandel.aktiv: false`) ändert nichts: Die Karren fahren trotzdem zum Hafen. Ohne Hafen oder mit `karrenZumHafen` aus ist `FahrzeitZumHafenAmBauort` null – dann wie vorher. | 09.11.2026 |
| Kandidaten | Zu den 20 nächsten Bauorten am Markt (Luftlinie, wie bisher) kommen die 20 nächsten am Hafen (Luftlinie zur Mitte des Hafengebäudes, bei Gleichstand in der Reihenfolge nach dem Markt), aber nur die, an denen der Hafen der nähere Handelsort ist. Sonst nähme die KI auch Orte, die nur zufällig einen kürzeren Weg zum Markt haben als die 20 nach Luftlinie – eine Änderung außerhalb des Auftrags; so bleibt die Greybox (an keinem Bauort ist der Hafen näher) bitgleich. | 09.11.2026 |
| Waren (Designfrage) | Nicht nach den Waren des Betriebs (Ein- und Ausfuhr) gewichtet: Am Hafen gilt derselbe Markt, der Landhandel bei ruhendem Schiffshandel wirkt auf den gemeinsamen Markt, und Schiffe laden ortsunabhängig aus dem Lager – die kürzere Fahrt hilft jeder Ware gleich. Dem Teamleiter als Designfrage gemeldet (Empfehlung: so lassen; ein echter Vorteil für Hafenwaren wäre eine Regel des Kerns). Abgelöst durch die Entscheidung des Nutzers „B“, siehe „Aufschlag am Hafen“. | 09.11.2026 |
| Meldung | „… der Handkarren braucht 65 Minuten zum Hafen (im Winter 117 zum Markt)“ statt „… Minuten zum Markt“, wenn der Karren des gewählten Orts zum Hafen fährt (ohne Jahreszeiten „(117 zum Markt)“). | 09.11.2026 |
| Prüfung | Unabhängiger Prüfer (Opus) über `0db497be`/`836ae970`: 0 hoch, 0 mittel, 5 niedrig. Umgesetzt: Orte am Hafen fragen zuerst den Hafen (ohne Weg dorthin keine Suche zum Markt), Meldung mit „im Winter“, Test prüft die Orte am Hafen nach den Abfragen des Kerns statt nach der eigenen Rechnung. Als Offen notiert: Fahrzeiten der Jahreszeit der Entscheidung, Karrenkauf und Umland nur mit dem Markt. | 09.11.2026 |
| Messung | Kaum Wirkung, Greybox und Probestadt bitgleich, Köln: ein KI-Haus erreicht den Hafen erst, wenn die schnellen Bauorte am Markt vergeben sind (Fahrten der KI-Häuser zum Hafen nach 20 Jahren 0,1 %, nach 40 Jahren 0,5 %; Vermögen im Rauschen). Einzelheiten unter „Messungen“. | 09.11.2026 |
| Tests | `KiHafenStandortTests` (3): erwartete Rundfahrt (3/4, ohne Jahreszeiten 1, Gleichstand und weiterer Hafen = Markt) mit Anker im Kern (`HafenOffen` in drei von vier Jahren); Fahrzeit zum Hafen am Bauort = Kern nach dem Bau (alle Karrenarten), Greybox und Messstadt wählen wie die alte Regel; Köln, die jeweils gewählten Orte am Markt mit Gießereien von „Haus Bau“ belegt, bis die Wahl am Hafen liegt (in der Probe 9): die KI baut am Rheinhafen, ihr Karren fährt im Sommer dorthin, Gegenprobe ohne `karrenZumHafen` baut am Markt mit längerer Fahrt und fährt zum Marktplatz. Mit der alten Regel sind alle drei rot. Der Köln-Test (6 s) steht in `LangsameTests.cs`. | 09.11.2026 |

### Aufschlag am Hafen (Hafen v2, gleicher PR; Kern-Regel im Auftrag des Teamleiters)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Antwort auf die Designfrage „Waren“: Nutzerentscheidung „B“, aber „nicht allzu viel“. Ziel: Der Hafen lohnt sich spürbar, aber es darf nicht dazu kommen, dass alle Häuser nur noch am Hafen bauen. Die Kern-Regel hat der Teamleiter ausdrücklich an spiel-ki vergeben (sonst Sache von kern; Hinweis in `kern.md` unter „Offen“). | 09.11.2026 |
| Regel (Kern) | Verkauft ein Karren eine Ausfuhrware direkt am Hafen, zählt der Erlös × (1 + `schiffshandel.hafenAufschlag`): `Schiffahrt.HafenVerkaufsFaktor(ware)` in `Karren.Ankommen` – nur mit `ZielHafen`, Karren zum Hafen und offenem Hafen zur Verkaufsminute (wer nach Wintereinbruch ankommt, bekommt nichts). Gilt für den Verwalter und den Handelsauftrag, über `Betrieb.Verkaufen` auch für die Steuer; Preis und Vorrat des Markts bleiben. Schiffe und Handel ohne Karren bekommen keinen. Wohin der Karren fährt, entscheidet weiter nur die Zeit. | 09.11.2026 |
| Ausfuhrware | `SchiffshandelDaten.IstAusfuhrware`: eine ferne Stadt kauft sie (`staedte[].kauft`) – genau die 17 Waren der Nachfrage im Landhandel (Test). Keine eigene Liste in den Daten. | 09.11.2026 |
| Wert, Daten | 3 % (Vorschlag des Teamleiters), Datenprüfung 0–5 % (Grenze des Nutzers); ohne Angabe 0, alte Spielstände rechnen mit ihren Daten wie bisher. Datenversion 78 → 79 → 80 (main stand zuletzt auf 79 durch Personal, #401; dieser Branch bekam daher 80), Versionsprüfungen der Tests angepasst. | 09.11.2026 |
| KI | Die Fahrt zum Hafen zählt in `ErwarteteRundfahrt` um 1 + Aufschlag × `Ausfuhranteil(art)` kürzer (gleiche Annahme wie beim Karrenvergleich: je Fahrt eine Ladung; bringt sie am Hafen 3 % mehr, wiegt das wie eine um 3 % kürzere Fahrt). `Ausfuhranteil`: 1, wenn das einträglichste Produkt der neuen Werkstatt (wie `Kalkulation.ErwarteterJahresgewinn`) Ausfuhrware ist, sonst 0; die Schänke 0, weil sie den Großteil ausschenkt (Befund der Prüfung). Ohne Aufschlag bitgleich mit v1. | 09.11.2026 |
| Tests | Neu `HafenAufschlagTests` (3): Daten (80, 3 %, Ausfuhrwaren = Landhandel-Nachfrage, Prüfung 0–5 %, ohne Feld 0); Silberring am Hafen im Sommer Umsatz und Steuer genau × 1,03, Beschlag gleich, am Marktplatz gleich, Handelsauftrag × 1,03; Aufbruch im Herbst und Ankunft im Winter ohne, Herbst 9 Uhr mit Aufschlag. Gegenproben: Faktor immer 1 bzw. ohne Prüfung von Ware und Winter – je zwei Tests rot. `KiHafenStandortTests` um einen Test ergänzt (Formel mit 5 % und Anteil ½, ohne Aufschlag wie vorher, Anteil fest: Gießerei 1, Tischlerei, Siederei, Schänke 0; Kandidaten in Köln am Hafen um genau den Aufschlag kürzer, die übrigen gleich). `Hafenmessung`: `--hafenaufschlag=x`, neue Werkstätten am Hafen, Umsatz. | 09.11.2026 |
| Prüfung | Unabhängiger Prüfer (Opus) über `d3498c54`: 0 hoch, 2 mittel, 5 niedrig. Umgesetzt: Doku (Spielbuch, ARCHITEKTUR, WIRTSCHAFTSMODELL, hier), Schänke mit Anteil 0, fester Test mit Anteil 1, Handelsauftrag im Test. An Oberfläche gemeldet (`oberflaeche.md`, Offen): Hafentafel sagt noch „dieselben Preise“, Aufschlag und Ausfuhrwaren sind für den Spieler unsichtbar. Als Näherung belassen: Erlös-Vorschauen ohne Aufschlag (`kern.md`, Offen). | 09.11.2026 |
| Ergebnis | Gemessen (unten, main `5e61a1c0`): Mit 0, 3 und 5 % wählt die KI in Köln dieselben Bauorte (KI-Häuser: 7 von 104 neuen Werkstätten am Hafen in 20 Jahren, 4 von 54 in 40 Jahren), Fahrten zum Hafen 0,3 bzw. 1,0 %, Vermögen im Rauschen; Greybox, Probestadt und Messstadt bitgleich. Weit unter „die Hälfte am Hafen“ – kein Grund, den Aufschlag zu senken. „Spürbar“ ist er aber nicht: Er wirkt nur für die wenigen Werkstätten, die ohnehin am Hafen stehen (Empfehlung unter „Offen“). | 09.11.2026 |

## Messungen (gemergt, verschoben 23.12.2026)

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

## Entscheidungen (gemergt, verschoben 25.12.2026)

### Vorrat auf Verdacht statt Ansage (PR „Spiel-KI: KI sieht nicht in die Zukunft“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Nutzerentscheidung 16.11.2026: Die KI sieht nicht in die Zukunft (wie der Spieler seit #483). Die offenen Punkte „Einlagern auf die Ansage“ (Ernte, Lagen) entfallen; die KI fragt `Ernte.Angesagt`, `Lagen.Angesagt`, `AngesagtIm` nicht ab (Test). | 16.11.2026 |
| Regel | Ein Wurf je KI-Haus zur ersten Stunde des Jahres: 10 %, mit Anzeichen 30 %. Anzeichen = was der Spieler im laufenden Jahr sieht: geltende Lage mit Güte Schlecht/Schwer (magere Ernte, Missernte = Teuerung, Lagen der Rohstoffquellen) oder strenger Winter. Treffer: je Werkstatt Grundnahrung und Zutaten, je Ware 15–35 % (25 % ± 10, ein Anteil je Haus und Jahr) des Lagers je Ware, Einkauf zusammen höchstens das Geld des Hauses. | 16.11.2026 |
| Grundnahrung | Getreide, Mehl, Brot gibt es so nicht: `grundnahrung` = Gerste, Roggen (Getreide) und Körnermahlzeit (statt Brot); Mehl fehlt in den Waren. Eigene Produkte und Zutaten der Werkstatt zählen nicht als Grundnahrung. Nur Werkstätten legen zurück, Umlandbetriebe nicht. | 16.11.2026 |
| Kaufen und halten | Grundnahrung wie der Spieler: `Handelsauftrag` eines Karrens am Betrieb, wenn der Markt bei Ankunft offen hat (hält die Ware zurück, Händlerspanne); Zutaten über den Verwalter (`Vorhalten` im `Vorratsziel`). | 16.11.2026 |
| Freigabe | Beim nächsten Wurf ohne Treffer (also nach einem Jahr): `WareZurueckhalten(…, false)`, der Karren verkauft die Grundnahrung normal, Zutaten werden verbraucht. Neuer Treffer: der neue Vorrat gilt. | 16.11.2026 |
| Zufall | Eigene `Zufallsquelle` aus Startwert der Partie, Salz, Nummer des Hauses und Jahr (wie Winter und Lagen): verschiebt keinen anderen Wurf, nicht im Spielstand, nach dem Laden gleich. | 16.11.2026 |
| Andockstellen | `wirtschaft.json` Abschnitt `ki.vorrat` (`chance`, `chanceMitAnzeichen`, `anteil`, `streuung`, `grundnahrung`; Datenversion unverändert, ohne Abschnitt aus); `RivaleStand.Vorrat`, `VorratOffen` (`Speicherstand.cs`, leer = nicht geschrieben, alte Stände bleiben bitgleich); `Karren.Vorratsziel` fragt `KiRivale.Vorhalten` (vorher `WinterVorrat`, auch ohne Jahreszeiten, wenn `ki.vorrat` da ist). | 16.11.2026 |
| Tests | Neu `KiVorratTests` (7): Chance 10/30 %, Anteil 15–35 %, Anzeichen, Menge je Ware, Karren holt Gerste und hält sie zurück, Geldgrenze, Freigabe, Spielstand, ohne Abschnitt aus, kein `Angesagt` in `Ki/`. `HafenRuhtTests` (bitgleich mit dem Kern davor) rechnet ohne `ki.vorrat` (`KiVorratTests.OhneVorrat`). Einkauf und Freigabe stehen nicht einzeln in den Entscheidungen (`StillBefehlen`), nur Treffer und Freigabe – sonst über 110 Entscheidungen im Langzeittest. | 16.11.2026 |

### Verweilen am Markt in der Karrenrechnung (Karren selbst fahren, Paket V-KI, PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Durchfluss | Karrenkauf und Tausch (`Werkstattwesen.Durchfluss`, Kern) und die Schätzung beim Pachten (`KiRivale.UmlandSchaetzen`) rechnen die Rundfahrt mit hin + zurück + `logistik.verweilenMinuten` (20, Datenversion 98). Standortwahl (`ErwarteteRundfahrt`) unverändert: das Verweilen verschiebt jeden Bauort gleich. | 23.11.2026 |
| Eichung | `FahrminutenJeKarrenUndJahr` bleibt 600. Köln, `messen bericht 20 20 --karte=koeln --teile=5 --betriebe=…`, gemessen auf main 0e6e6e25 + Branch phase5/karren-selbst; weggebracht = 100 − Stillstand in den Jahren mit 1–3 Karren gegen die Schätzung: Kräutergarten am Bach 78,6 % gemessen / 67,6 % geschätzt (vor dem Verweilen 73,0 / 69,4), Steinbruch am Felsenhang 88,2 / 100 (vorher 87,3 / 100), Bauernhof an der Mühle 89,4 / 100 (90,8 / 100), Klosterhof am Osthang 92,8 / 100, Duftgarten am Lavendelhang 92,0 / 100, Grube am Silberberg 95,9 / 100. Die einzige ungedeckelte Schätzung liegt 11 Punkte daneben, aber zu niedrig, obwohl das Verweilen die gemessene Abfuhr nur senken kann – Rauschen; die gedeckelten (100 %) liegen schon vor dem Verweilen so weit daneben (Stillstand aus anderen Gründen), daran ändert der Wert nichts. | 23.11.2026 |
| Wirkung | `messen bericht 20 20` gegen Paket V: Karren der KI in Not verkauft 29 → 27, nach einem Jahr ohne Fahrt 229 → 236; KI-Stärke Greybox 57.023 → 57.075, „Schwer“ 67.425 → 67.767; `messen 30 20` Zeichen für Zeichen gleich (ohne Karte kein Durchfluss). | 23.11.2026 |

### Spitzel seltener (PR #578)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | Entscheidung des Nutzers: Die KI setzt Spitzel auf Häuser erst ab 2 eigenen Betrieben an (`KiRivale.SpitzelAbBetrieben`, Abfrage in `Anklagen` nach der Sperre „höchstens jedes zweite Jahr einer“, die seit PR #208 gilt). Kein Zufall, kein neues Feld im Spielstand (die Zahl der Betriebe ist schon da). | 30.11.2026 |
| Ratsherren | Der Spitzel auf einen Ratsherrn (`RatsstimmenErpressen`) zählt weiter ins selbe Budget (höchstens jedes zweite Jahr ein Spitzel, gleich auf wen), braucht aber keine zwei Betriebe – sonst bräche die Erpressung von Ratsstimmen bei den vielen Häusern mit einem Betrieb weg. Gemessen: erpresste Ratsstimmen 3,70 → 3,66 je Partie. | 30.11.2026 |
| Kern-Tests angepasst | Mit Freigabe des Teamleiters: `Balancing2Tests` („Spitzel der KI …“) und `GerichtTests` („Eisenbart setzt Spitzel …“) geben dem KI-Haus im Aufbau zwei Betriebe. `GleichheitTests` 4711: Kein KI-Haus findet mehr Beweise gegen den Menschen, darum keine Erpresserbriefe an ihn. Das Skript antwortet zusätzlich um 4:30 (Krankheit und Geheimnis laufen um 6 Uhr ab), und der Ladepunkt mit offener Frage ist jetzt Minute(5, 4, 1). Prüfsummen und Ladepunkte bleiben unverändert. Folge im Spiel: Erpresserbriefe mit Beweisen schreiben nur noch KI-Häuser ab zwei Betrieben. | 30.11.2026 |
| Tests | `KiSpitzelTests` (3): ein Betrieb in 4 Jahren kein Spitzel auf ein Haus, zwei Betriebe einer (Gegenprobe); mit zweien Jahr 1 einer, Jahr 2 keiner, Jahr 3 wieder einer; mit einem Betrieb bespitzelt die KI Ratsherren, und in zwei aufeinanderfolgenden Jahren gibt es zusammen höchstens einen Spitzel (mit einem und mit zwei Betrieben). Dazu `KiBriefSpeichernTests` (langsam, 12 s): eine KI mit zwei Betrieben bespitzelt den Menschen und schreibt einen Erpresserbrief, danach Speichern und Laden, der Mensch zahlt, beide Läufe haben am Jahresende dieselbe Prüfsumme. Er ersetzt die Abdeckung, die bis dahin der Gleichheitstest 4711 hatte. | 30.11.2026 |

## Messungen (gemergt, verschoben 25.12.2026)

### Bauort nach dem Hafen (PR „Spiel-KI: Bauplatzwahl berücksichtigt den Hafen“)

Gemessen auf main `d9c96643` (vorher) gegen main `d9c96643` + dieser Branch (`0db497be`; die Nacharbeit nach der Prüfung ändert keine Wahl, nur Rechenweg und Meldung), Arbeits-PC mit 24 Fäden, nur CPU, niedrige Priorität.

- **Balancing-Bericht** `messen bericht 20 20` (880 Partien, Greybox, Probestadt, Messstadt): Ausgabe Zeile für Zeile gleich. Berufe im Band 8/10 wie vorher (Tischler −16 %, Parfumeur +15 %), KI ÷ Bezug (Median) 1,00, „Schwer“ 1,71, davongezogen 4/60 bzw. 18/60, Hafen-Abschnitt der Greybox und Probestadt gleich. Auf diesen Karten liegt kein Bauort näher am Hafen, oder die KI kommt nicht so weit.
- **KI-Stärke Köln** `messen bericht 20 20 --teile=5 --karte=koeln` (40 Partien): Normal Bezug 69.655 → 69.498, KI-Häuser 72.337 → 72.351, Median KI ÷ Bezug 1,03 → 1,04, davongezogen 6/140 → 6/140; „Schwer“ Bezug 83.682 → 83.134, KI-Häuser 105.699 → 105.640, Median 1,26 → 1,28, davongezogen 7/140 → 8/140. Kein Bankrott. Im Rauschen.
- **Fahrten zum Hafen** `messen hafen 20 20` (Greybox und Köln, je Schmied, Wirt und Ausbau, 120 Partien): Greybox und Köln mit Schmied bzw. Wirt Zahl für Zahl gleich (zum Hafen 0 %). Köln „Ausbau“: KI-Häuser 0,0 → 0,1 % der Fahrten zum Hafen (Frühling 0,2, Sommer 0,2, Herbst 0,3, Winter 0 %), der KI-geführte ausbauende Spieler 0,0 → 1,2 %; Rundfahrt der KI-Häuser 153,0 → 152,9 min, des Spielers 95,8 → 95,7.
- **40 Jahre Köln** `messen hafen 40 10 --karten=koeln --beruf=Ausbau`: KI-Häuser 0,0 → 0,5 % der Fahrten zum Hafen (Winter 0 %), Spieler 0,0 → 1,6 %; Rundfahrt KI 146,8 → 146,4 min, Spieler 90,9 → 90,4; Reinvermögen J40 KI-Häuser 373.246 → 371.908 (± 38.000 Streuung), Spieler 388.962 → 390.189.

Befund: Die Regel wirkt, aber selten. In Köln liegen die besten Bauorte am Markt (10–60 Minuten hin); der beste Ort am Rheinhafen (26 | −11; hin zum Hafen 65–76 Minuten, zum Markt 117–138, je nach Jahreszeit der Entscheidung) zählt über die Jahre mit etwa 155–185 Minuten Rundfahrt und gewinnt erst, wenn die schnellen Orte am Markt vergeben sind. Die KI-Häuser bauen in 20 Jahren nur wenige Werkstätten in der Stadt (Umland und Orte am Markt gehen vor). Mehr Fahrten zum Hafen gäbe es nur mit einem Vorteil des Hafens, den der Kern nicht hat (Designfrage unter „Offen“).

### Aufschlag am Hafen (Hafen v2)

Gemessen auf main `5e61a1c0` (nach dem zweiten Rebase; „main“ = ohne KI am Hafen und ohne Aufschlag, mit der Zählung der neuen Werkstätten aus `Hafenmessung.cs` dieses Branches) gegen main `5e61a1c0` + dieser Branch (Code-Stand `100b5e7b` nach dem Rebase). Aufschlag über `--hafenaufschlag=0|0.05`, 3 % sind die Spieldaten. Arbeits-PC, nur CPU, niedrige Priorität. Ein erster Lauf auf main `f8419a28` (vor den Kölner Kirchen, PR #398) zeigte dasselbe Bild mit etwas weniger Hafen (KI 5/105 bzw. 2/54 neue Werkstätten am Hafen, Fahrten 0,1 bzw. 0,5 %).

`messen hafen 20 20 --karten=koeln` (20 Startwerte je Aufbau, Reinvermögen ± Streuung der Partien). Spieler als Wirt (ein Betrieb): alle vier Spalten Zahl für Zahl gleich (KI-Häuser 73 neue Werkstätten, keine am Hafen). Spieler als Schmied: mit KI am Hafen 1 von 84 KI-Werkstätten am Hafen, Fahrten 0,1 %, in allen drei Spalten +0/+3/+5 gleich. Beim ausbauenden Spieler („Ausbau“, Strategie der KI):

| Köln, 20 Jahre, Ausbau | main | +0 % | +3 % | +5 % |
|---|---|---|---|---|
| KI-Häuser: neue Werkstätten, davon näher am Hafen | 104, 0 | 104, 7 (6,7 %) | 104, 7 (6,7 %) | 104, 7 (6,7 %) |
| KI-Häuser: Fahrten zum Hafen | 0,0 % | 0,3 % | 0,3 % | 0,3 % |
| Spieler: neue Werkstätten, davon am Hafen | 28, 0 | 28, 7 (25 %) | 28, 7 | 28, 7 |
| Spieler: Fahrten zum Hafen | 0,0 % | 1,5 % | 1,5 % | 1,5 % |
| Umsatz je Jahr KI-Haus / Spieler | 13.119 / 12.860 | 13.131 / 12.844 | 13.131 / 12.847 | 13.132 / 12.849 |
| Reinvermögen J20 KI-Häuser | 71.346 ± 6.383 | 71.586 | 71.599 | 71.607 ± 6.381 |
| Reinvermögen J20 Spieler | 67.679 ± 16.221 | 67.875 | 67.931 | 67.969 ± 16.446 |

`messen hafen 40 10 --karten=koeln --beruf=Ausbau`:

| Köln, 40 Jahre, Ausbau | main | +0 % | +3 % | +5 % |
|---|---|---|---|---|
| KI-Häuser: neue Werkstätten, davon am Hafen | 54, 0 | 54, 4 (7,4 %) | 54, 4 | 54, 4 |
| KI-Häuser: Fahrten zum Hafen | 0,0 % | 1,0 % | 1,0 % | 1,0 % |
| Spieler: neue Werkstätten, davon am Hafen / Fahrten zum Hafen | 14, 0 / 0,0 % | 14, 4 / 6,2 % | 14, 4 / 6,3 % | 14, 4 / 6,3 % |
| Umsatz je Jahr KI-Haus / Spieler | 27.902 / 32.601 | 27.912 / 32.675 | 27.923 / 32.621 | 27.927 / 32.647 |
| Reinvermögen J40 KI-Häuser | 373.978 ± 30.168 | 374.227 | 373.929 | 374.090 ± 32.640 |
| Reinvermögen J40 Spieler | 388.931 ± 116.558 | 392.476 | 393.556 | 394.554 ± 116.160 |

- `messen bericht 20 30` (1.320 Partien, Greybox, Probestadt, Messstadt; gemessen auf `f8419a28`, PR #398 ändert nur Köln): Ausgabe Zeile für Zeile gleich wie main. Berufe im Band 9/10 (Tischler −15 %), KI ÷ Bezug (Median) 1,05, davongezogen 7/90; „Schwer“ 1,82, 35/90.
- `messen bericht 20 30 --teile=5 --karte=koeln` (60 Partien, `5e61a1c0`): Normal Bezug 63.501 → 63.988, KI-Häuser 72.421 → 72.526, KI ÷ Bezug 1,13 → 1,11, davongezogen 17/210 → 17/210; „Schwer“ Bezug 77.898 → 77.976, KI-Häuser 105.592 → 105.617, Median 1,38 → 1,39, davongezogen 16/210 → 21/210. Kein Bankrott.

Befund: Der Aufschlag ändert keine Bauortwahl – 3–5 % verkürzen die beste Hafenfahrt (130 Minuten hin und zurück) in der Rechnung der KI um 4–6 Minuten, über die Jahre (× 3/4) um 3–5, die Orte am Hafen liegen aber 30–100 Minuten hinter den freien Orten am Markt. Er bringt nur den Werkstätten am Hafen mehr Umsatz (je Haus und Jahr wenige Gulden, weil es kaum solche gibt). Was den Hafen nutzt, kommt aus der Bauortwahl selbst (v1): KI-Häuser bauen 7 % ihrer neuen Werkstätten dort, der ausbauende Spieler (KI-geführt) 25–29 %. Ziel „nicht alle am Hafen“ erfüllt (höchstens etwa 7 % der KI-Neubauten), „spürbar“ nicht – Empfehlung unter „Offen“.

### Vorarbeiter und Einrichtung nach jeder Wirkung (PR „Kern: Personal-Nacharbeit …“)

Gemessen auf main `31b9a9b0` + dieser PR (`1b9e9a0a`), `messen bericht 20 30 --parallel=8` gegen main (je 1.320 Partien; Tabellen in WIRTSCHAFTSMODELL „Personal-Nacharbeit“): Berufe 9/10 im Band wie main (Tischler schon außerhalb), Dieb −5,3 → −9,4 %, Gardist −8,3 → −6,6 %, Dieb wagemutig −31,0 → −26,5 %; KI ÷ Bezug (Median) 1,05 → 1,06, „Schwer“ 1,82 → 1,81. Probe (drei Startwerte, Greybox, 12 Jahre, Haus frei von der KI geführt): Der Dieb kauft die Lederhandschuhe nur, wenn jemand nach Spuren sucht (eine von drei Partien, elftes Jahr); sein Meisterdieb bleibt ohne Suchende „Einbrecher“ (alle drei 0). Der Gardist kauft Waffenkammer und in einer von drei Partien die Hellebarden (Kopfgeld aus Urteilen nach eigenen Razzien), Vorarbeiter Antreiber.

### Vorrat auf Verdacht (PR „Spiel-KI: KI sieht nicht in die Zukunft“)

Gemessen auf main `78215a1d` (vorher: dieser Branch ohne Abschnitt `ki.vorrat`, rechnet wie main) gegen main `78215a1d` + dieser PR, `messen 30 20` (Probestadt, 30 Jahre, 20 Startwerte), NAS 4 Kerne. Die Partien laufen auseinander (andere Käufe, andere Würfe danach); die Durchschnitte bleiben im Rauschen: KI-Vermögen Ø Eichwald 165.185 → 163.933 (−0,8 %), Kieselbach 148.082 → 151.661 (+2,4 %), Spieler Eisenbart 163.291 → 161.096; Gewinn im letzten Jahr Eichwald 13.666 → 13.469, Kieselbach 10.072 → 12.011; Sparjahre der KI je Partie 5,7/6,2 → 5,7/5,8. Stadtkasse ähnlich (Jahr 30 −1.862 → −1.351). Preise gibt `messen 30 20` nicht aus; der Vorrat ist klein (je Werkstatt und Treffer etwa 10 Stück je Ware, im Mittel in gut 10–15 % der Jahre), eine spürbare Preiswirkung ist nicht zu erwarten und nicht gemessen.

### Spitzel seltener (PR #578)

Gemessen auf main `411cdbcf` + dieser PR (`053dbbcb`), Datenversion 99, Greybox. `messen geheimnisse 20 20` (80 Partien) und `messen bericht 20 10 --teile=1,8` (150 Partien), je vorher (main) und nachher:

| Größe | vorher | nachher |
|---|---|---|
| Spitzel auf Häuser, Haus mit einem Betrieb (KI geführt) je Partie (20 Jahre) | ≈ 5,1 (76 Gulden im Jahr) | 0 |
| Spitzel auf Häuser je KI-Haus und Partie, Greybox / Probestadt | ≈ 4,1 / 2,0 (62 / 30 im Jahr) | ≈ 2,5 / 1,3 (38 / 20 im Jahr) |
| Spitzel auf Ratsherren je Partie | 6,06 (99 %) | 6,75 (100 %) |
| Erpresste Ratsstimmen je Partie | 3,70 (76 %) | 3,66 (76 %) |
| Haus mit einem Betrieb, Mittel der 10 Berufe: Gericht im Jahr | 236 | 142 (Dieb 452 → 327) |
| dasselbe: Familie im Jahr | 373 | 375 |
| dasselbe: Gewinn im Jahr | 2.300 | 2.286 |

Familie und Gericht kosten ein Haus mit einem Betrieb damit rund 23 % statt 26 % seines Gewinns. Der Rest im Gericht sind Spitzel auf Ratsherren (frei gewordenes Budget, darum etwas mehr), Gebühren und Bußen. Die übrigen Geheimnis-Zahlen bewegen sich im Rauschen (Briefe 0,70 → 0,58, Anzeigen 0,48 → 0,51, Bloßstellen 0,51 → 0,44).
