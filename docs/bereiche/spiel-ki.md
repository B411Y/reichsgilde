# Bereich Spiel-KI – Offen, Entscheidungen, Messungen

> **Archiv:** Ältere und abgelöste Entscheidungen (bis 31.10.2026, PR #274) und ältere Messungen stehen in [archiv/spiel-ki.md](archiv/spiel-ki.md). Weitere gemergte Abschnitte stehen **wörtlich** am Ende des Archivs unter „Entscheidungen (gemergt, verschoben 16.11.2026)“ und „Entscheidungen und Messungen (gemergt, verschoben 30.11.2026)“ (KI nach Stress); Verweise in Code und Doku auf Abschnitte dieser Datei gelten auch dort. Zum Arbeiten genügt diese Datei; das Archiv nur bei Bedarf lesen.

**Nur der Spiel-KI-Chat schreibt hier.** Ausnahme: Ein anderer Bereich darf unter „Offen“ eine Zeile mit „(von …)“ anhängen, wenn er hier etwas braucht.

So wird eingetragen (damit sich die Chats nie an derselben Stelle treffen):
- **Neue Einträge unten im passenden Abschnitt anhängen.** Keine Nummern – die Reihenfolge ist die Zeit.
- **Entscheidungen** als Unterabschnitt `### Thema (PR #…)` mit einer Tabelle `| Thema | Entscheidung | Datum |`.
- **Erledigtes:** die Zeile aus „Offen“ löschen. Was gemergt wurde, zeigt GitHub (Pull requests → Closed).
- Ältere Entscheidungen bis 16.10.2026 stehen im Archiv `docs/ENTSCHEIDUNGEN.md`.

## Offen

- (von Kern) Die KI-Häuser nutzen die Werkstatt wie in Gilde 1 noch nicht ganz (PR #152): Sie zahlen üblichen Lohn ohne Prämie und teilen keine Arbeiter einzeln zu (Einrichtung kaufen sie seit PR #177, befördern seit PR #224). Abfragen: `Stadtwirtschaft.Werkstaetten` (`UnfallGefahr`), Befehl `LohnstufeSetzen`.
- (von Kern) Abfrage für den Kauf von Einrichtung (PR #177): `Werkstattwesen.ErwarteterMehrgewinnJeJahr(Betrieb, kennung)` und `Amortisationsjahre(…)`; Eisentür und Löschfass bringen nur etwas nach Raub bzw. Brand im Vorjahr (`Betriebsrechnung.Raub`, `Brandschaden`). Seit PR #177 holt ein Einbruch beim Geldleiher Geld aus der Kasse – `Unterwelt.ErwarteterGewinn` und `Diebeswesen.ErwarteterEinbruch` rechnen es schon mit.
- (von Kern) Teure Ware im Lager schützen (PR #232): Seit der Giftdolch einen Dolch des Schmieds braucht (≈ 170 Gulden je Stück), räumen die Diebe der KI-Häuser das Lager einer Siederei nachts aus (Startwert 202: fünf Einbrüche in zwei Nächten, 42 Dolche ≈ 8.800 Gulden, danach Bankrott). Die KI sollte Eisentür und Wächter nach dem Lagerwert kaufen bzw. einstellen, nicht erst nach einem Angriff (gilt auch für Gold, Goldketten, Prunkwaren).
- Mittagsandrang in der Schänke (PR #274): Um 12 Uhr, der ersten Stunde mit Einkehren, gehen fast alle Einwohner zugleich hin (bis 107 von 123 in der einen Schänke), abends um 21:45 bis 84. Eine Kapazität für Einwohner gibt es nicht. Designfrage beim Teamleiter, Empfehlung: Sitzplätze je Schänke nach Stufe im Abschnitt `buerger` (im Verhältnis von `anziehungJeStufe`, etwa 20/30/40); wer keinen Platz bekommt, nimmt die nächstbeste Handlung (mittags Arbeit, abends daheim); ohne Eintrag unbegrenzt wie heute. Vorher messen, wie sich die Gäste auf mehrere Schänken verteilen. Nur den Mittag zu dämpfen, verschiebt den Andrang auf 18 Uhr.
- Die Schätzung „Stillstand vorher ^ (Durchfluss nachher ÷ vorher)“ ist im ersten Jahr zu optimistisch: Die Prüfung sah in Köln nach dem ersten Kauf 7–12 % geschätzt und 14–41 % im Folgejahr gemessen (Grube 18 %, Bauernhof 41 %) – das erste Jahr hat Anlaufverluste (leere Karren, Lager füllt sich). Die KI kauft dann im Jahr darauf nach; schlimmstenfalls einen Karren zu spät. Bei Gelegenheit das erste Jahr eines Betriebs nicht als Eichung nehmen.
- (von Kern) Sitzplätze der Schänken (Datenversion 67): Die Einwohner finden in einer Schänke höchstens ⌈Plätze × Einwohner ÷ 17⌉ Plätze (`Gastwirtschaft.EinwohnerPlaetze`, `Einwohnerschaft.Quote` mit Grenze, Ersatzhandlung, Stillen nach der Verteilung; `OhneSchankplatz`). Entscheidung des Nutzers vom 2.11.2026; mit 17 und mindestens 20 Plätzen ist die Grenze immer größer als die Einwohnerzahl, greift also nie – die Kopplung wirkt wie bisher. Zur Kenntnis, nichts zu tun.
- (von Darstellung) Hafenarbeit plant Bündel zu 3 Stücken (`Zierfahrplan.HubGroesse`, `HubAnteil`, `Hafenarbeit.Planen`, Test angepasst), Teamleiter informiert. Bitte bei der nächsten Änderung an der Hafenarbeit prüfen, ob die Aufteilung (erster Hub kürzer, Träger ohne Wartezeit zwischen Bündeln) so bleiben soll.
- Bauort nach dem Hafen: Karrenkauf (`Durchfluss`, `KiRivale.Karren.cs`) und Pacht im Umland (`KiRivale.Umland.cs`) rechnen weiter nur mit der Fahrt zum Marktplatz: Für das Verhältnis der Karrenarten ändert das kaum etwas (außer an Höchst- und Mindestdauer und bei festen Minuten für Furt und Fähre); eine Umland-Liegenschaft näher am Hafen als am Markt gibt es auf den mitgelieferten Karten nicht. Die Bauortwahl nimmt die Fahrzeiten der Jahreszeit, in der sie entscheidet (Schlamm im Frühling, im strengen Winter die Fähre im Eis), für alle Jahreszeiten – genauer ginge es mit einer Abfrage des Kerns je Jahreszeit (Befund der Prüfung).
- Aufschlag am Hafen „spürbar“ (Ziel des Nutzers, Hafen v2): Mit 3–5 % ändert sich in Köln weder die Wahl der Bauorte noch das Vermögen messbar (Messung „Aufschlag am Hafen“). Der Engpass ist die Lage: Der beste Werkstatt-Bauort am Rheinhafen fährt 130 Minuten hin und zurück, die am Markt 20–120. Empfehlung an den Teamleiter: einige Werkstatt-Bauplätze direkt am Hafen (Leveldesign, Köln am Rheinhafen bzw. Stapelhaus) – dort lohnt der Aufschlag, ohne dass alle hinziehen (wenige Plätze). Weitere Hebel: mehr als 5 % (über der Grenze des Nutzers) oder Karren mit Ausfuhrware fahren auch bei etwas längerer Fahrt zum Hafen (Kern-Regel).
- (von kern) `KiRivale.Schaenke.cs:37` (`ProduktWert`) und `KiRivale.cs:310-311` (`FoerderungAufteilen`) rufen `GewinnJeArbeitsminute(ware)` ohne Betrieb auf: Die KI wählt die Ware einer Hafen-Werkstatt ohne Aufschlag (4,5–6,4 % je Minute bei Ausfuhrware), bewertet Ausbau bzw. Karren aber mit Aufschlag.
- (von Kern) KI-Stärke (KI ÷ Bezug) 0,95 → 0,85 durch die Bremse für KI-Diebe und -Geldleiher (Datenversion 101) – ansehen, ob die KI-Geldleiher ihre Kasse jetzt anders füllen sollten (Ausfall 6 % der Kasse im Jahr).

## Entscheidungen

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

### Wagemutige KI gedämpft (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Nutzer: „Die wagemutige KI kannst du auch gerne etwas dämpfen.“ Wagemutig geführt verloren sieben Berufe 35–48 % gegen das Mittel: eigene Taten (Gaunerei −106 statt +33 im Jahr), verlorene Prozesse (Gericht −285 statt −153), weniger Amtseinkommen. Diagnose (60 Partien): fast jedes Jahr eine Hetzschrift (≈ 230 Gulden, dazu eine Spur „Verleumdung“), Banden auch bei Diebstahl, der beim Hehler nur die Hälfte bringt, aber vor Gericht das Dreifache der Beute kostet. Eigene Klagen verlor sie nie – Klagen bleiben unverändert. | 01.12.2026 |
| Drohende Buße | Vom Vorteil jeder Bandentat zieht sie Chance auf einen Beweis × Bußfaktor × Wert der Tat ab, aber nur zur Hälfte (`WagemutGefahrGewicht` 0,5): Sie bleibt mutiger als die Ausgewogene. Ergebnis: Einbruch ins Wohnhaus lohnt meist weiter, Diebstahl, Sabotage, Brand und Überfall nur bei wenig Zeugen. | 01.12.2026 |
| Unter Beobachtung | Bespitzelt, am Pranger oder ein anderes Haus hat schon Beweise gegen sie (`BekannteSpuren`, wie beim Wachdienst): dann zählt die Spitzelchance mit, und kaum eine Tat lohnt – jede neue Tat käme in dieselbe Anklage. | 01.12.2026 |
| Hetzschrift und Gift | Nur noch gegen das Haus direkt vor ihr (um Rang und Ämter ringend) und nicht unter Beobachtung (`GegenDenErstenLohnt`). Den Giftanschlag nahm sie sonst, sobald keine Bande mehr lohnte (Probe ohne diese Regel: 2,5 Anschläge je Partie). | 01.12.2026 |
| Unverändert | Ausgewogen und vorsichtig (Abzug 0), Gaunerbudget, eigene Diebe (`Diebeszuege`), Erpressung, Schutzgeld, Wucher, Klagen; keine Wirtschaftswerte. | 01.12.2026 |

## Messungen

Neue Messungen der Spiel-KI stehen hier (mit main-Commit), nicht mehr in `docs/WIRTSCHAFTSMODELL.md`. Ältere: dort bis §42 (Taschendiebe, PR #69).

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

### Wagemutige KI gedämpft (PR #…)

Gemessen auf main `5203581` (Datenversion 101, nach PR #585) + dieser PR, `messen bericht 20 30` (alle Teile, 1.740 Partien, NAS 4 Kerne), gegen main `5203581`. Mittel des Zuwachses (ausgewogen) unverändert 24.415 Gulden; nur die Zeilen „wagemutig geführt“ ändern sich (die KI-Häuser der Partien spielen ausgewogen).

| Beruf, wagemutig geführt | J20 gg. Mittel | Jahre bis Bürger | Gericht je Jahr | Gaunerei je Jahr | Amt je Jahr |
|---|---|---|---|---|---|
| Schmied | −39 → **−15 %** | 11,2 → 10,3 | −290 → −127 | −105 → +24 | 51 → 85 |
| Tischler | −38 → **−22 %** | 12,8 → 11,8 | −290 → −163 | −72 → +26 | 38 → 52 |
| Steinmetz | −35 → **−13 %** | 11,1 → 10,4 | −280 → −160 | −134 → +10 | 42 → 68 |
| Alchimist | −36 → **−10 %** | 12,5 → 10,2 | −244 → −108 | −83 → +18 | 41 → 84 |
| Wirt | −15 → **+5 %** | 12,5 → 11,0 | −216 → −162 | −84 → +57 | 49 → 65 |
| Prediger | −34 → **−7 %** | 10,9 → 10,2 | −312 → −112 | −105 → −2 | 40 → 87 |
| Dieb | −21 → **−15 %** | 11,9 → 9,0 | −1.006 → −1.091 | −70 → +46 | 3 → 12 |
| Parfumeur | −34 → **−12 %** | 10,6 → 9,4 | −261 → −144 | −96 → +24 | 40 → 85 |
| Geldleiher | −14 → **+6 %** | 10,2 → 9,1 | −336 → −181 | −71 → +22 | 54 → 85 |
| Gardist | −37 → **−12 %** | 9,5 → 8,7 | −325 → −192 | −56 → +71 | 30 → 67 |

- Alle zehn Berufe wagemutig in −22 bis +6 % und 8,7–11,8 Jahren bis Bürger (Ziel: nicht unter −20 bis −25 %, 8–12 Jahre). Zum Vergleich ausgewogen auf main: Gericht ≈ −150, Gaunerei ≈ +30 im Jahr.
- Vorprobe auf main `fa9585e9` (vor PR #585, gleiche Befehle): wagemutig −44…−18 % → −25…0 % (Dieb −1 %, Geldleiher +47 % noch ohne die Bremse des Kerns).
- Taten (Diagnose auf `fa9585e9`, 300 Partien wagemutig): Banden 1.015 (davon Einbruch ins Wohnhaus 909, Diebstahl 106), Hetzschrift 526, Giftanschlag 35; vorher schon in 60 Partien 516 Banden, 689 Hetzschriften und 40 Anschläge. Schuldsprüche gegen die Wagemutige ≈ 0,7 statt 1,8 je Partie.
- Übrige Abschnitte unverändert (KI-Stärke, Häuser, Gauner), bis auf Dieb wagemutig mit Wachhaus (Gewinn 2.801 → 2.874) und den Karrenverkauf (542 → 546 Karren ohne Fahrt).
