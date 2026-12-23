# Lexikon-Prüfung 23.12.2026

Prüfung von `game/daten/lexikon.json` gegen Code und Werte auf dem Stand `origin/main` (Commit `a94f23d1`, PR #697, `wirtschaft.json` Datenversion 110). Nur Prüfliste: Weder `lexikon.json` noch Code wurden geändert. Beleg-Angaben sind `Datei:Zeile` unter `src/Reichsgilde.Core/` bzw. `game/scripts/` oder ein Schlüsselpfad in `game/daten/wirtschaft.json`. Was sich nicht belegen ließ, steht als „unklar“.

## 1. Zusammenfassung

- Geprüft: **166 Einträge** (alle). Alle 119 Platzhalter-Stellen zeigen auf vorhandene Namen in `Lexikon.cs`; alle `[[…]]`-Verweise haben ein Ziel (eigene Gegenprobe per Skript, nicht mit `Lexikon.Pruefen`: kein totes Ziel gefunden).
- Einträge mit mindestens einem Fehler: **31** (12 Stellen Schwere A, 18 Stellen Schwere B, 6 Stellen Schwere C), dazu 8 Einträge mit „man“ statt ihr/euch.
- Einträge mit unklarer, nicht belegbarer Stelle: **14** (Abschnitt 2b).
- Einträge ohne Fehler und ohne unklare Stelle: **118** (davon 77 auch ohne feste Zahl im Text).
- Feste Zahlen, die aus Werten kommen könnten: **48** Stellen (Abschnitt 3); nur `haendlerspanne` hat schon einen Platzhalter ohne Verwendung, alle übrigen Schlüssel fehlen in `Lexikon.cs`.
- Fehlende Begriffe: **12** (Abschnitt 4).
- Schwere A: falsch oder veraltet, der Spieler wird getäuscht (Bauplätze, Sonne und Mond, Siegbedingung, Orks/Oger, Holzschnitt, Testtempo). Schwere B: ungenau, mehrdeutig, lückenhaft. Schwere C: schwer verständlich (zu lang, verwirrender Satz).
- Die fünf wichtigsten: `bauplatz` (ganzer Eintrag veraltet), `siegbedingung` („ein bestimmter Stand“ gibt es nicht), `zeitstrahl` (Sonne, Mond und goldene Linie gibt es nicht mehr), `volk` (Orks und Oger „leben in der Stadt“, Oger arbeiten nicht), `kopfzeile` (Porträtklick öffnet die Charakterseite, nicht die Familie).
- Nicht gefunden: selbstfahrende Karren (der Text sagt richtig, dass ihr sie schickt: `handel-von-hand`, `karren`; Beleg `BetriebsVerwaltung.cs:452`, `KarrenFahrtAnzeige.cs:101`), feste Bauplätze außer in `bauplatz`, `baustelle` und `leerstand`, Orks oder Oger als spielbar (der Eintrag `volk` sagt richtig: vier Völker).

## 2a. Fehler nach Schwere

„Satzvorschlag“ ist ein Vorschlag zum Einarbeiten; `{wert:…}` mit neuem Namen setzt voraus, dass der Platzhalter in `Lexikon.cs` erst angelegt wird (Abschnitt 3).

### Schwere A: falsch oder veraltet

| Kennung | Falscher Satz (wörtlich) | Richtig laut Beleg | Satzvorschlag |
|---|---|---|---|
| `zeitstrahl` | Ganz oben läuft der Tag in seinen Phasen mit der Sonne (nachts dem Mond) als Zeiger; eine goldene Linie markiert die Arbeitszeit. | Ein heller Strich zeigt die Uhrzeit, keine Sonne und kein Mond, keine goldene Linie: `Hauptszene.Zeitleiste.cs:39` (`new Zeitstrahl { Strichzeiger = true }`), `Zeitstrahl.cs:19-24`, `docs/architektur/oberflaeche.md` (Absatz Zunftlade Teil 1). | Ganz oben läuft der Tag in seinen Phasen, ein heller Strich zeigt die Uhrzeit. |
| `siegbedingung` | Im Hauptmenü wählt ihr, was die Partie entscheidet, etwa ein bestimmter [[stand]] oder ein Vermögen. | Es gibt vier Siegbedingungen: Endjahr, Zielvermögen, Letzte Dynastie, Endlos; einen Ziel-Stand gibt es nicht: `Partieeinstellungen.cs:9-21`, `Spielende.cs:17-24`. Zielvermögen vergleicht das Reinvermögen aller aktiven Häuser: `Stadtwirtschaft.cs:1525`. Die Wahl liegt unter „Erweitert“: `Hauptmenue.cs:424`. | Im Hauptmenü (unter „Erweitert“) wählt ihr, wann die Partie endet: in einem bestimmten Jahr, wenn ein Haus ein Zielvermögen erreicht, wenn nur noch ein Haus übrig ist, oder nie. Die Hilfe (F1) nennt die gewählte Bedingung. Beim Zielvermögen zählt das [[reinvermoegen]], nicht das Bargeld. |
| `bauplatz` | Ein freier Platz, auf dem gebaut werden kann: mit Zaun und Schild markiert oder in einer Bauzone ([[bauen]]). Ein Klick nennt Fläche und wie man baut. | Feste Bauplätze gibt es nicht mehr, nur Bauzonen. `Grundstuecksart.Bauplatz` existiert nur noch für alte Spielstände und fällt beim Laden weg: `Bauwesen.cs:18-21`; nach einem Abriss ist die Stelle in einer Bauzone wieder bebaubar: `Bauwesen.cs:1171`. Auf den Eintrag zeigt kein Verweis (`[[bauplatz` kommt nirgends vor). | Eintrag streichen; dafür den neuen Begriff „Bauzone“ (siehe Abschnitt „Fehlende Begriffe“). |
| `baustelle` | Beim Wohnhaus wohnt ihr bis zur Fertigstellung im alten Haus; danach zieht ihr um, und das alte wird zum Bauplatz. | Das alte Haus wird nach dem Umzug abgerissen, das Grundstück ist dann weg: `Bauwesen.cs:238-239`, `Bauwesen.cs:273`, `Bauwesen.cs:1171`. | Beim Wohnhaus wohnt ihr bis zur Fertigstellung im alten Haus; danach zieht ihr um, und das alte Haus wird abgerissen. |
| `leerstand` | Danach ist dort ein Bauplatz für jeden. | Nach dem Abriss gibt es das Grundstück nicht mehr; die Stelle ist frei, wenn sie in einer Bauzone liegt: `Bauwesen.cs:1171`. (Dieselbe Altlast steht in der Oberfläche: `Hauptszene.cs:1950` „danach freier Bauplatz“.) | Danach ist die Stelle wieder frei und für jeden bebaubar, wenn sie in einer [[bauen\|Bauzone]] liegt. |
| `volk` | Menschen, Zwerge, Elben, Halblinge, Orks und Oger leben in der Stadt. | Die Einwohner der Stadt sind nur Menschen, Halblinge, Zwerge, Elben: `wirtschaft.json` `buerger.voelker`. Orks und Oger sind Bestien und nicht spielbar: `Volk.cs:5-9`; spielbar sind vier Völker: `Hauptmenue.cs:544`. | Menschen, Zwerge, Elben und Halblinge leben in der Stadt; Orks und Oger gelten als Bestien. |
| `volk` | Orks und Oger arbeiten unter dem [[statut]] als Fron; sie hängen dem Naturglauben an ([[naturglaube]]). | Als Arbeitskraft gibt es nur den „Ork“ (Statut B und C); einen „Oger“ gibt es nicht: `wirtschaft.json` `arbeitskraefte`. Oger kommen nur in der Bande „Ogerhorde“ vor: `logistik.banden`. Der Naturglaube stimmt: `Glaubenswesen.cs:206`. | Orks arbeiten unter dem [[statut]] als Fron; Oger gibt es nur unter den [[banditen]]. Beide hängen dem [[naturglaube\|Naturglauben]] an. |
| `portraet` | Jede Person der Dynastien hat ein gemaltes Porträt im Stil eines kolorierten Holzschnitts. | Holzschnitt gilt nicht mehr für das normale Interface; Porträts werden 3D-Köpfe, gemalt bleiben vorerst Kinder: `CLAUDE.md` (Abschnitt Oberfläche „Zunftlade“). | Jede Person der Dynastien hat ein Porträt. (Den Stil nicht benennen.) |
| `kopfzeile` | Ein Klick auf das Porträt öffnet die Familie. | Der Klick öffnet die Charakterseite des Oberhaupts: `Hauptszene.Lade.cs:111-115` (`CharakterseiteOeffnen`, Tooltip „öffnet die Charakterseite: Stand, Gulden, AP, Stress, Amt, Talente, Charakterzüge, Familie“). Das Familienbuch öffnet das Fach „Familie“ (Taste F). Derselbe Fehler steht im Hilfetext: `Hauptszene.Meldungen.cs:603`. | Ein Klick auf das Porträt öffnet die Charakterseite des Oberhaupts (Stand, Talente, Charakterzüge, [[familie]]). |
| `tempo` | 5 und 6 sind Testtempi. | Die Teststufen 16 und 32 sind „TESTTEMPO – nur für die Entwicklung, vor der Veröffentlichung entfernen“: `Taktgeber.cs:32-38`; in der Oberfläche nur mit Entwickler-Optionen: `docs/architektur/oberflaeche.md` (Zeitleiste). Spielern gehören sie nicht ins Lexikon. | Die Leertaste hält die Zeit an, die Tasten 1 bis 4 wählen das Tempo. In der [[zeitstrahl\|Zeitleiste]] stehen dieselben Knöpfe. Befehle sind auch in der Pause möglich. |
| `hinterzimmer` | Der Reiter im [[wohnhaus]] (Taste H), von dem aus ihr [[gauner\|Banden]] gegen andere Häuser anheuert, | Taste H und das Lade-Knöpfchen öffnen eine eigene Tafel „Hinterzimmer“: `Hauptszene.cs:859-864`, `Hauptszene.cs:1487-1491`, `Hauptszene.Lade.cs:89`. Der Reiter im Wohnhaus hat nur den Knopf „Ins Hinterzimmer (H)“: `WohnhausAnzeige.cs:158-162`. | Das Hinterzimmer (Taste H, Knopf in der Lade) ist die Tafel, von der aus ihr [[gauner\|Banden]] gegen andere Häuser anheuert, |
| `stadttore` | Ost-, West- und Südtor führen ins Umland und zum Hafen ([[hafen]]). | Die Tore hängen an der Karte: Köln hat Deutzer Nord-, Ost- und Südtor (`koeln.json:72-76`), die Probestadt West- und Osttor (`probestadt.json:24`), die Greybox-Stadt ein Osttor (`greybox.json:43`). Torschluss 20 Uhr stimmt: `wirtschaft.json` `logistik.tore.schliessenUm`. | Nachts ab {wert:tor_schluss} Uhr sind die Tore der Stadt zu. Welche Tore es gibt, steht in der Karte. Karren ohne Nachtfahrt-Erlaubnis warten bis zum Morgen ([[nachtfahrt]]). |

### Schwere B: ungenau oder lückenhaft

| Kennung | Falscher Satz (wörtlich) | Richtig laut Beleg | Satzvorschlag |
|---|---|---|---|
| `reichsgilde` | Wer zuerst die [[siegbedingung]] erfüllt, gewinnt. | Nur bei Zielvermögen und Letzte Dynastie gewinnt, wer zuerst da ist; Endjahr und Endlos kennen kein „zuerst“: `Spielende.cs:17-24`. | Wie die Partie endet, bestimmt die [[siegbedingung]]. |
| `stadttore` | Karren, die später ankommen, warten bis zum Morgen; Betriebe, die Nachtfahrten erlauben, planen darauf. | Warten müssen nur Karren ohne Nachtfahrt-Erlaubnis; mit Erlaubnis fahren sie durch und zahlen Torgeld: `Karren.cs:386-394`, `BetriebsVerwaltung.cs:828`. | siehe oben |
| `ki-haus` | Im Hauptmenü wählt man 0 bis 7 Rivalen. | Die Höchstzahl ist „Zahl der Höfe der Karte minus eins“: `Hauptmenue.cs:407`, `Partiebesetzung.cs:26`. Ob 7 stimmt, hängt von der Karte ab (nicht nachgezählt). | Im Hauptmenü wählt ihr, wie viele Rivalen mitspielen (von keinem bis zu einem Hof weniger, als die Karte hat). |
| `ki-haus` | Name, Volk, Beruf und Wappen der Häuser werden für jede neue Partie gewürfelt. | Nur, was ihr unter „Erweitert“ nicht selbst festlegt: `Hauptmenue.cs:407` (Tooltip), `Partiebesetzung.cs:20-21`. | Name, Volk, Beruf und Wappen der Häuser werden gewürfelt, wenn ihr sie nicht unter „Erweitert“ festlegt. Die Stärke der KI (Leicht, Normal, Schwer) wählt ihr ebenfalls. |
| `schwierigkeit` | Bei „Normal“ starten alle Häuser gleich: eine Werkstatt mit einem Lehrling. | Stimmt (`Partieeinstellungen.cs:25-31`), aber das Menü hat eine zweite Wahl „Stärke der KI“ mit denselben Wörtern Normal und Schwer (plus Leicht): `Hauptmenue.cs:410-415`. Ohne Erklärung verwechseln Spieler beides. | „Schwierigkeit“ regelt den Start der KI-Häuser (… wie bisher). Davon getrennt regelt „Stärke der KI“, wie klug sie spielt (siehe [[ki-staerke]]). |
| `tastenkuerzel` | Alt (halten) zeigt alle Namen. | Es fehlen Tasten aus der Hilfe und dem Code: X (alle Fenster schließen), T oder mittlere Maustaste (Tooltip festheften), F11 (Vollbild), Titelrand ziehen; G (Wege-Modus beim Bauen) steht nicht einmal in der Hilfe: `Hauptszene.cs:1467-1515`, `Hauptszene.Meldungen.cs:583-604`. | … Alt (halten): alle Namen zeigen. X: alle Fenster schließen (Esc: das oberste). G: Wege bauen. T: Hinweis festheften. F11: Vollbild. |
| `bankrott` | Wer {wert:bankrott_jahre} Jahresabschlüsse in Folge im Minus steht, ist bankrott. | „Im Minus“ ist das negative Reinvermögen, nicht das Bargeld: `Konto.cs:321` (`Reinvermoegen < 0`), `Konto.cs:100`. | Wer {wert:bankrott_jahre} Jahresabschlüsse in Folge mit negativem [[reinvermoegen]] beendet, ist bankrott. |
| `jahresrechnung` | Wer {wert:bankrott_jahre} Jahre in Folge im Minus abschließt, ist [[bankrott]]. | Wie bei „bankrott“: Maßstab ist das Reinvermögen (`Konto.cs:321`). | Wer {wert:bankrott_jahre} Jahre in Folge mit negativem [[reinvermoegen]] abschließt, ist [[bankrott]]. |
| `einrichtung` | Die Kosten stehen in der Tafel „Einrichten“. | Die Tafel heißt „Einrichtung des Betriebs“ (`EinrichtenAnzeige.cs:12`), das Lade-Fach dazu „Talentbaum“ (`Hauptszene.Lade.cs:101`). Das Wort „Talentbaum“ kommt im Lexikon nur in der Fächerliste vor und ist nicht erklärt. | Ausstattung einer Werkstatt (z. B. Werkzeug, Regale), die in der Innenansicht im Fach „Talentbaum“ gekauft wird. Sie steigert … |
| `hafen` | dieselben Waren und Preise wie am [[markt\|Marktplatz]], wenn ein [[karren\|Karren]] dort steht | Am Hafen gilt für Ausfuhrwaren ein Aufschlag von 3 %: `wirtschaft.json` `schiffshandel.hafenAufschlag` = 0.03, `Schiffahrt.cs:82-88` (Wirkung bei ruhendem Schiffshandel nicht geprüft: unklar). | … dieselben Waren wie am Marktplatz; Ausfuhrwaren bringen {wert:hafen_aufschlag} mehr. (Erst nach Klärung durch kern.) |
| `kerker` | In dieser Zeit laufen nur die Betriebe weiter. | Im Kerker sind alle Befehle gesperrt außer Betriebsbefehle, Erbe, Lebensweg, Kredit tilgen, Entscheidungen u. a.; Karren selbst fahren geht nicht: `Stadtwirtschaft.cs:937-943`. | In dieser Zeit laufen die Betriebe weiter, aber ihr könnt keine Karren losschicken. |
| `parfumeur` | Vier Waren wirken für jedes Haus: Moschusduft (Brautschau und Rat), Blume der Zwietracht (die [[meinung\|Meinung]] eines Ratsherrn sinkt), Heiligenduft und Giftdolch. | Auch der Schattendolch wirkt (schwere Vergiftung): `wirtschaft.json` `parfum.gift.dolche`. Fechterduft: Wirkung nicht belegt (unklar). | Fünf Waren wirken für jedes Haus: Moschusduft, Blume der Zwietracht, Heiligenduft, Giftdolch und Schattendolch. |
| `banditen` | Ein Wachturm der Stadtwache senkt die Überfallchance auf allen Wegen ([[gardist]]). | Der Wachturm gilt für die Umlandwege: `Wachwesen.cs:41`; der Eintrag „gardist“ sagt es richtig. | Ein Wachturm der Stadtwache senkt die Überfallchance auf den Umlandwegen ([[gardist]]). |
| `personal` | Die Arbeitskräfte eines Betriebs: in der Werkstatt Lehrling ({wert:lohn_lehrling} {wert:waehrung} im Jahr), Geselle ({wert:lohn_geselle}) und Vorarbeiter ({wert:lohn_vorarbeiter}), | Für Diebe und Wache gelten eigene Stufen: Taschendieb, Dieb, Meisterdieb und Rekrut, Gefreiter, Feldwebel (gleiche Löhne 120/220/300): `wirtschaft.json` `arbeitskraefte`. | … Lehrling, Geselle und Vorarbeiter (bei Dieben: Taschendieb, Dieb, Meisterdieb; bei der Wache: Rekrut, Gefreiter, Feldwebel) … |
| `busse` | (mindestens eine Mindestbuße, höchstens ein Anteil seines Vermögens) | Zahlen fehlen und sind vorhanden: `justiz.mindestbusse` = 200, `justiz.busseHoechstensAnteil` = 0.5 (des Reinvermögens): `Stadtgericht.cs:296`. | … mindestens {wert:mindestbusse} {wert:waehrung}, höchstens die Hälfte seines Reinvermögens. |
| `beweis` | Die Beweiskraft hängt vom Beweis ab. | Jeder Beweis zählt gleich viel (`justiz.beweiskraftJeBeweis` = 10); nur angezeigte Geheimnisse wiegen mehr (Mord 25, Ehebruch und Ketzerei 20): `Stadtgericht.cs:232`. | Jeder Beweis zählt vor [[gericht]] gleich viel; ein angezeigtes [[geheimnisse\|Geheimnis]] wiegt mehr. |
| `gunst` | Die frühere Gunst der Ratsherren heißt jetzt [[meinung\|Meinung]]: | Spieler kennen „früher“ nicht. Der Eintrag ist ein Alias und sollte nur noch als Suchbegriff dienen. Kein Fehler in den Zahlen. | Gunst ist die [[meinung\|Meinung]] der Ratsherren über euch: … |
| `dom` | Das Ewige Licht brennt nachts in Rot. | Im Kern nicht belegt (Darstellung, `Domlicht.cs`); unklar. Regeltext ist das nicht. | Satz streichen. |

### Schwere C: schwer verständlich

| Kennung | Falscher Satz (wörtlich) | Richtig laut Beleg | Satzvorschlag |
|---|---|---|---|
| `parfumeur` | Der Duftgarten liefert Lavendel und Jasmin, die Siederei (→ Duftwerkstatt → Parfumerie) macht Politur, die Blume der Zwietracht und Giftdolche (aus einem Dolch des [[schmied\|Schmieds]] und Politur), später Moschusduft, Fechterduft, Heiligenduft und Schattendolch (wieder aus einem Dolch, dazu Eisen, Beschlag und Politur). | Satz mit 42 Wörtern; die Zutaten stimmen (`wirtschaft.json` `waren`). | Der Duftgarten liefert Lavendel und Jasmin. Die Siederei (→ Duftwerkstatt → Parfumerie) macht zuerst Politur, Blume der Zwietracht und Giftdolch. Später kommen Moschusduft, Fechterduft, Heiligenduft und Schattendolch dazu. Beide Dolche brauchen einen Dolch des [[schmied\|Schmieds]]. |
| `messe` | Nachts leuchten die Kirchenfenster nur bei einer Messe im Dunkeln. | Unverständlich. Reine Darstellung, kein Regeltext: `Domlicht.cs:8-18`. | Satz streichen. |
| `geheimnisse` | Ketzerei (wer den Glauben wechselt, bleibt heimlich beim alten – fromme eher, zynische nie; Zyniker auch so) | Widersprüchlich. Daten: Ketzerei gibt es nur bei Zynischen (`geheimnisse.arten.Ketzerei.nurMit` = Zynisch), der Wechsel zu einem neuen Glauben macht Fromme eher dazu (`wechselZuege`: Fromm 2, Zynisch 0), und sie gilt nur bei einem Stadtglauben: `wirtschaft.json`. | Ketzerei (nur bei Zynischen: Wer nach außen den Stadtglauben bekennt, hält heimlich nichts davon; wer den Glauben wechselt, behält ihn heimlich eher, wenn er fromm ist) |
| `geheimnisse` | [343 Wörter, ein Satz mit 89 Wörtern] | Der längste Eintrag; ein Spieler liest ihn nicht ohne Vorwissen. Alle Zahlen stimmen (Platzhalter `geheimnis_*`; Buße 300 und Mord laut `geheimnisse.arten`). | In vier Einträge teilen: Geheimnis (was, wer), Erfahren (Spitzel, Gerede, Beichte), Nutzen (schweigen, erpressen, anzeigen, bloßstellen), Folgen (Stress, Ansehen). |
| `stress` | [210 Wörter, ein Satz mit 59 Wörtern: „Er steigt, wenn eine Person gegen ihren Charakter handelt …“] | Zahlen stimmen (Platzhalter `stress_*` gegen `wirtschaft.json` `stress`). Nur die Länge stört. | Teilen: „Stress“ (Stufen und Folgen) und „Stress abbauen“ (Ventile, Gründe). |
| `lebensweise` | [161 Wörter] | Zahlen stimmen (`lebensweise.grund` 30, `jeStern` 5, `jeAp` 10, `anteilFamilie` 0.5, `vermaechtnis` 0.2, `kosten` 100/150/200). | Teilen: „Lebensweise“ (Pfade und Punkte) und „Erfahrung sammeln“. |

### Anrede: „man“ statt ihr/euch (Schwere C)

Alle Einträge sprechen sonst „ihr/euch“. In diesen steht „man“: `werkstatt`, `meistergrad`, `ferne-staedte`, `ki-haus`, `lebensweise`, `wohnhaus`, `konfession`, `bauplatz`. Vorschlag: durchgehend „ihr“ („Man baut sie neu“ → „Ihr baut sie neu“).

### Zu lange Einträge

`geheimnisse` (343 Wörter), `stress` (210), `lebensweise` (161): für Spieler ohne Vorwissen zu lang (Abschnitt 2a, Schwere C). Alle anderen Einträge haben höchstens 120 Wörter.

## 2b. Unklare Stellen (weder belegt noch widerlegt)

| Kennung | Stelle | Warum unklar |
|---|---|---|
| `dom` | Das Ewige Licht brennt nachts in Rot | nur Darstellung, kein Beleg im Kern (`Domlicht.cs`) |
| `ware` | Im Marktfenster zeigt der Rahmen des Waren-Knopfes die Stufe (Holz = Rohstoff, dann Stein, Silber, Gold); Tooltip nennt „Gewinn je Arbeitsminute“ | Oberfläche des Marktfensters nicht geprüft |
| `pacht` | Freie Plätze sind mit Zaun und Schild „zu verpachten“ markiert | Schild belegt (`Stadtansicht.cs:664`), „Zaun“ nicht gefunden |
| `liegenschaft` | Ein Klick zeigt Preis, Pacht und erwarteten Gewinn; Freie Plätze tragen Zaun und Schild | nicht geprüft; `Hauptszene.cs:1987` zeigt nur „zu verpachten / zu verkaufen“ in der Auswahl |
| `einwohner` | Tagesablauf nach fünf Bedürfnissen: Arbeit, Markt, Schänke, Kirche, Feierabend | `buerger.kopplung` nennt schaenke, kirche, markt; die Fünfzahl nicht nachgezählt |
| `gericht` | Im [[rathaus]] öffnet „Gerichtssaal öffnen“ das Gericht | Knopftext nicht gefunden; der Gerichtssaal öffnet über den Raum im Rathaus (`Hauptszene.cs:1568-1614`) |
| `dieb` | Der Dieb kommt in den Turm | „Turm“ kommt sonst nirgends vor (die Strafe heißt Kerker); unklar |
| `krankheiten` | alle Betriebe arbeiten ein Jahr lang langsamer; sie dauert mindestens ein ganzes Jahr, wenn niemand sie heilt | `pest.krankenstand` = 0.3 und `gesundheit.krankheiten.*.dauer` nicht gegen Code geprüft; die Aufzählung nennt Vergiftung und Schwere Vergiftung nicht |
| `gesundheit` | Jedes Jahr erkrankt etwa jede siebte Person | Summe der Einzelchancen 0.15 (`gesundheit.krankheiten.*.chance`), also etwa jede siebte; stimmt grob, hängt aber an Vergesslichkeit (nur ab 50) |
| `grube` | die KI richtet sie nach den [[marktpreis|Preisen]] aus | KI-Verhalten nicht geprüft; für Spieler ohne Belang |
| `erfahrung` | die Arbeitsstunden, die in den Waren stecken | Berechnung nicht geprüft; der Faktor 0,5 für Wache und Diebe stimmt (`Berufe.cs:66-70`) |
| `aktionspunkte` | Mit übrigen AP übt das Oberhaupt ein [[talente|Talent]]. | unklar, ob Spieleraktion oder Automatik; Üben ist ein Befehl und kostet 2, 4 oder 6 AP (`aktionspunkte.trainingKosten`) |
| `portraet` | Der Hintergrund zeigt den [[stand]], die Kleidung wechselt beim Aufstieg zum Patrizier … Die Bilder blinzeln, atmen und nicken | nicht geprüft |
| `erbfolge` | sonst das älteste volljährige | Reihenfolge nicht geprüft |

## 3. Feste Zahlen im Text und passende Schlüssel

Spalte „Platzhalter“: gibt es schon einen `{wert:…}` in `Lexikon.cs` (`WerteBauen`)? Bereits mit Platzhalter gebaut (und geprüft, dass Name und Wert stimmen): `tag_beginn`, `tag_ende`, `waehrung`, `startvermoegen`, `ap_max`, `bankrott_jahre`, `markt_von/bis`, `steuersatz/min/max`, `einwohner_*`, `karren_*`, `lohn_*`, `haus_*`, `stand_*`, `buerger_schwelle`, `meister_*`, `verkauf_*`, `leerstand_*`, `lebensweise_*`, `stress_*`, `geheimnis_*`, `gerichtsgebuehr`, `busse_faktor`, `schiff_*`, `zuege_liste`. Die Werte stimmen mit `wirtschaft.json` überein (geprüft; `zuege_liste` und der laufende `steuersatz` kommen aus dem Katalog bzw. dem Stand der Stadt und wurden nicht gegengelesen).

| Eintrag | Stelle im Text | Schlüssel / Quelle | Wert | Platzhalter in Lexikon.cs? |
|---|---|---|---|---|
| spieltag, zunftglocke | „von 8 bis 20 Uhr“, „Arbeitsbeginn um 8 Uhr“ | `Stadtwirtschaft.Arbeitsbeginn` (`Stadtwirtschaft.cs:431`) und `allgemein.arbeitsminuten` = 720 | 8 / 20 | nein (Vorschlag: `arbeit_beginn`, `arbeit_ende`) |
| spieltag, wirt | „im Wirtshaus bis 22 Uhr“ | `betriebsarten.Schaenke.arbeitsminuten` = 840 (Arbeitsbeginn 8 + 14 h) | 22 | nein (Vorschlag: `wirtshaus_ende`) |
| spieltag, dunkle-nacht, stadttore | „ab 20 Uhr“ / „Nachts ab 20 Uhr sind die Tore … zu“ | `logistik.tore.schliessenUm` | 20 | nein (Vorschlag: `tor_schluss`) |
| spieljahr | „15 Minuten Echtzeit“ | Konstante `Taktgeber.StandardRundenDauerSekunden` (`Taktgeber.cs:17`), nicht in `wirtschaft.json` | 900 s | nein (Quelle nur im Code) |
| umsatzsteuer, stadtkasse | „Feuersteuer von 0,05 %“ (zweimal) | `blitz.feuersteuer` | 0.0005 | nein (Vorschlag: `feuersteuer`) |
| meistergrad | „bis zum 6. Grad“ | `meistergrade.pruefungen` (5 Stück ab Grad 2) | 6 | nein |
| meistergrad | AP-Bonus ab 6. Grad fehlt im Text | `meistergrade.apBonusAbGrad` / `apBonus` | 6 / 1 | nein |
| weg | „je 5 m“ | `wegebau.stueck` | 5 | nein |
| belag | „70, 85, 95 und 100 Prozent“ | `wegebau.tempo.Trampelpfad/Fahrweg/Kies/Pflaster` | 0.7 / 0.85 / 0.95 / 1.0 | nein (Vorschlag: `belag_tempo_1` … `_4`) |
| bauen | „2-m-Raster“ | `bauen.raster` | 2 | nein |
| leerstand | „mindestens 100 Gulden“ | `bauen.leerstand.abrissMindestens` | 100 | nein (Vorschlag: `leerstand_abriss_min`) |
| wirt | „ab Mittag“, „abends doppelt so viele“ | `gastwirtschaft.oeffnetUm`, `abendAb`, `abendGewicht` | 12 / 18 / 2 | nein |
| prediger, dom, messe | „um 10 Uhr“ (dreimal) | `kirche.messeUm` | 10 | nein (Vorschlag: `messe_uhr`) |
| geldleiher | „Über 20 Prozent Zins“ | `geldleiher.wucher.ab` | 0.2 | nein (Vorschlag: `wucher_ab`) |
| lehrschrift | „bis 3 Sterne“, „halben Stern“ | `kirche.lehrschriftBis` | 3 | nein |
| brautschau | „Mehr als 20 Zuneigung im Jahr“ | `dynastie.zuneigungJeJahr` | 20 | nein (Vorschlag: `zuneigung_jahr`) |
| meinung | „von −100 bis +100“ | `meinungen.hoechstwert` | 100 | nein |
| talente | „0 bis 6 Sternen“ | `dynastie.talente.hoechstwert` | 6 | nein (Vorschlag: `talent_hoechstens`) |
| talente | Üben: Kosten fehlen im Text | `aktionspunkte.trainingKosten` (2 / 4 / 6 AP), `trainingSchritt` 0.5 | 2 / 4 / 6 | nein |
| lebensweise | „Je 100 Erfahrung (später 150, dann 200)“, „Hälfte“, „Fünftel“ | `lebensweise.kosten`, `anteilFamilie`, `vermaechtnis` | 100/150/200, 0.5, 0.2 | nein (nur `lebensweise_grund`, `_jestern`, `_jeap` vorhanden) |
| wappen | „zwölf Vorlagen“, „16 Figuren“ | Code: `Wappen.Vorlagen` (12), `enum Figur` (16) (`Wappen.cs:13`, `Wappen.cs:30-44`) | 12 / 16 | nein |
| aktionspunkte | Neue AP je Jahr fehlt im Text | `Partieeinstellungen.AktionspunkteProRunde` (nicht in `wirtschaft.json`) | 4 | nein (Quelle nur im Code) |
| beruf, lehrgeld | „Zehn Berufe“, Lehrgeld und AP fehlen | `berufe.*.lehrgeld` = 500, `aktionspunkte.kosten.BerufErlernen` = 4 | 10 / 500 / 4 | nein (Vorschlag: `lehrgeld`, `lehrgeld_ap`) |
| amt, stadtrat | „Sieben Ämter in vier Stufen“, je Amt „Mindestens Patrizier/Bürger“ | `politik.aemter[].stufe`, `mindestStand` | 7 / 4 | nein |
| amt-stadtrichter | „um bis zu einem Viertel“ | `politik.aemter` Befugnis: 25 % | 0.25 | nein |
| gericht, kerker, ueberfall, erpressung | „ein Jahr Kerker“ | `justiz.kerkerJahre` | 1 | nein (Vorschlag: `kerker_jahre`) |
| pranger | „mehrere Jahre“ | `justiz.prangerJahre`, `prangerAnsehen` | 3 / 10 | nein |
| beweis, erpressung | „mindestens drei Beweisen“ | `gauner.erpressungMindestBeweise` | 3 | nein |
| spur | „Nach einigen Jahren verjähren sie“ | `justiz.verjaehrungJahre` | 5 | nein (Vorschlag: `verjaehrung_jahre`) |
| spitzel | Kosten fehlen im Text | `justiz.spitzelKosten` (und `aktionspunkte.kosten.SpitzelAnsetzen` = 1) | 300 / 1 | nein |
| anklage | AP-Kosten fehlen im Text | `aktionspunkte.kosten.Anklagen` | 2 | nein |
| diebstahl | „die Hälfte des Marktwerts“ | `gauner.hehlerAnteil` | 0.5 | nein |
| waechter | „halbiert“; Kosten fehlen | `gauner.waechterSchutz` 0.5, `waechterKosten` 150 | 0.5 / 150 | nein |
| sabotage | „einen halben Arbeitstag“ | `gauner.sabotage.stillstandMinuten` (360 von 720) | 360 | nein |
| einbruch | „höchstens ein bestimmter Betrag je Hausstufe“ | `gauner.wohnhaus.einbruch.hoechstensJeStufe` | 300 | nein (Vorschlag: `einbruch_hoechstens`) |
| brandstiftung | „einen Tag lang“ | `gauner.wohnhaus.brand.instandMinuten` (= 1140, ein Spieltag) | 1140 | nein |
| ablass | „eine Gebühr plus den halben Wert der Tat“ | `kirche.ablass.grundpreis` 250, `anteilTat` 0.5 | 250 / 0.5 | nein |
| konvertieren | Kosten fehlen im Text | `glaube.konvertieren.gebuehr` 300, `aktionspunkte.kosten.Konvertieren` 2 | 300 / 2 | nein |
| messe | „nur die Hälfte“ | `glaube.fremdeKirche` | 0.5 | nein |
| stadtglaube | „Glaubenszins“ ohne Zahl | `glaube.stadtglaube.abgabe` | 150 | nein |
| krankheiten | „Alle paar Jahrzehnte kommt die Pest“ | `gesundheit.pest.abstandMin` / `abstandMax` | 25 bis 40 Jahre | nein |
| krankheiten, gesundheit | Medicus „gegen Gulden“ | `gesundheit.medicusKosten` / `medicusKostenPest` | 120 / 300 | nein |
| marktpreis | „in einem Band um den Grundpreis“ | `allgemein.preisMin` / `preisMax` | 0.5 / 2 | nein |
| fest, bauvorhaben | Kosten fehlen im Text | `politik.fest.kosten`, `politik.bauvorhaben[].kosten` | 1500; 2500 / 4000 / 5000 / 6000 | nein |
| eskorte | Preise fehlen im Text | `logistik.eskorten.*.kostenJeFahrt` | Normal 10, Schwer 30, Stadtwache 20 | nein |
| gebaeudestufe | Ausbaukosten fehlen im Text | `betriebsarten.*.ausbauKosten` | 2500 (Stufe 2), 5000 (Stufe 3) | nein |
| personal | Beförderungsbrief fehlt im Text | `personal.briefe` | 150 / 400 | nein |
| handel (Platzhalter ungenutzt) | Platzhalter `haendlerspanne` ist in `Lexikon.cs:274` definiert, kommt in keinem Text vor | `handel.aufschlag` | 0.1 | ja, aber ohne Verwendung: Begriff ergänzen oder Platzhalter löschen |

## 4. Fehlende Begriffe

Begriffe, die ein Spieler in Tafeln, Tooltips oder Meldungen sieht und nicht nachschlagen kann (Vorschläge sind Entwürfe; Zahlen nur, wo belegt, sonst „unklar“).

| Vorschlag Kennung | Wo der Spieler ihn sieht | Textvorschlag | Beleg |
|---|---|---|---|
| `bauzone (ersetzt „bauplatz“)` | Bautafel (grün/rot), Meldungen, Lexikon „bauen“ erwähnt den Namen ohne Erklärung | Gebaut wird nur in Bauzonen: Kern, Mauerring und Vorstadt. Nicht jedes Gebäude passt in jede Zone; der Stadthof steht nur in Kern und Mauerring. In der Bautafel heißt Grün: hier dürft ihr bauen, Rot nennt den Grund. | `wirtschaft.json` `bauen.werkstatt.lagen`, `bauen.wohnhaus[3..4].lagen`; Karten: `koeln.json` `bauzonen` (kern, mauerring, vorstadt, umland). |
| `ki-staerke (Stärke der KI)` | Hauptmenü „Stärke der KI“ | Die Stärke der KI (Leicht, Normal, Schwer) bestimmt, wie klug und wie reich die Rivalen starten: Leicht mit weniger Startgeld und mehr Vorsicht, Schwer mit mehr Startgeld und weniger Reserve. Sie ist etwas anderes als die [[schwierigkeit]]. | `Partiebesetzung.cs:33-45`, `Hauptmenue.cs:410-415`. |
| `nachtfahrt (Nachtfahrt und Torgeld)` | Karren-Zeile im Betrieb, Tooltip `BetriebsVerwaltung.cs:263`, :828 | Ab {wert:tor_schluss} Uhr sind die [[stadttore|Tore]] zu. Karren warten dann bis zum Morgen. Mit Nachtfahrt-Erlaubnis (je Karren) fahren sie weiter und zahlen {wert:torgeld} {wert:waehrung} Torgeld je Durchfahrt. (Platzhalter `tor_schluss`, `torgeld` neu.) | `Karren.cs:386-394`, `wirtschaft.json` `logistik.tore` (`schliessenUm` 20, `torgeld` 15). |
| `laune (Laune, Lohnstufe, Prämie)` | Personalbuch: „Laune …“, „Prämie …“, Lohnstufe knapp/üblich/gut | Jeder Arbeiter hat eine Laune. Ein knapper (80 %), üblicher oder guter Lohn (125 %) ändert sie; eine Prämie hebt sie für kurze Zeit. Wer sehr unzufrieden ist, kündigt. (Zahlen vor dem Einarbeiten mit kern prüfen: unklar, was `laune.neutral` 50 und `tempoBis` 0.2 genau bewirken.) | `PersonalAnzeige.cs:9,70,86`; `wirtschaft.json` `werkstatt.lohnstufen` (0.8 / 1 / 1.25), `praemie`, `laune.kuendigungUnter` 20. |
| `unfall` | Personalbuch („fällt aus“), Meldungen | In Werkstätten verletzen sich Arbeiter bei der Arbeit und fehlen dann eine Zeit lang; ihre Laune sinkt. Lederschürzen halbieren die Gefahr. (Die Einheit von `unfall.gefahr` ist unklar: Jahr? Tag? vor dem Einarbeiten klären.) | `Arbeiter.cs:24,74`; `wirtschaft.json` `werkstatt.unfall`, Einrichtung „Lederschürzen“ `unfallFaktor` 0.5. |
| `jahreszeiten (Jahreszeiten, Wetter, Ernte, Lagen)` | Zeitleiste (Jahreszeit, Wetter mit Aussicht), Marktfenster (Ernte), Jahresbericht (Lagen), Meldung „die Erdwege sind aufgeweicht“ | Die Jahreszeit ändert Preise, Arbeit und Wege: Im Frühling sind Erdwege aufgeweicht und die Karren langsamer, im Herbst gibt es mehr Getreide, im Winter fragt die Stadt mehr nach Holz und Kerzen. Eine gute oder schlechte Ernte bewegt den Preis der Getreidewaren. Gute und schlechte Jahre treffen auch Gruben und Wälder. | `wirtschaft.json` `jahreszeiten`, `ernte`, `lagen`; `Hauptszene.Meldungen.cs:524`; `Hauptmenue.Besetzung.cs:441`; `LagenTexte.cs:10`. |
| `ausbildung (Ausbildung der Kinder)` | Familienbuch, Kinder | Kinder lernen im Haus: Zunftlehre (Handwerkskunst, Kampf), Kontorlehre (Verhandeln), Klosterschule (Rhetorik) oder, ab dem Stand Bürger, die Universität. Jede kostet Gulden und stärkt bestimmte [[talente]]. | `wirtschaft.json` `dynastie.talente.ausbildungen` (Kosten 60 / 30 / 40 / 200); `FamilienAnzeige.cs`. |
| `entscheidung (Entscheidungsbrief)` | Brief mit Frage: Erpresserbrief, Schutzgeld, Lösegeld, Krankheit, Erbe, Geheimnis, Mahnung | Manche Meldungen stellen euch vor eine Frage, etwa einen Erpresserbrief oder die Krankheit eines Familienmitglieds. Bis zu sechs Fragen können offen sein; jede hat eine Frist. (Folgen einer verpassten Frist: unklar, vor dem Einarbeiten mit kern klären.) | `Entscheidungswesen.cs:11-24`; `wirtschaft.json` `entscheidungen` (`hoechstOffen` 6, `fristMinuten` 120). |
| `talentbaum (Fach „Talentbaum“)` | Lade-Fach in der Innenansicht | Der Talentbaum ist die [[einrichtung|Einrichtung]] des Betriebs oder Wohnhauses: Stück für Stück kauft ihr, was Leistung, Schutz oder Ansehen steigert. | `Hauptszene.Lade.cs:101` (Tooltip „Einrichtung des Betriebs oder Wohnhauses“), `TalentbaumAnsicht.cs:8`. |
| `raeume (Räume im Wohnhaus)` | Wohnhaus, Reiter „Haus“; Hinweis „kein Hinterzimmer … erst ab dem Bürgerhaus“ (`WohnhausAnzeige.cs:295`) | Ein Wohnhaus hat eine Wohnstube und – je Stufe – ein bis zwei freie Räume, die ihr wählt: [[hinterzimmer|Hinterzimmer]] (für Gaunerstücke) oder Bibliothek (für die [[lehrschrift]]). Der Festsaal ist noch nicht baubar. | `wirtschaft.json` `wohnen.raeume` (`stufen` frei 0/1/2, `waehlbar`: Hinterzimmer, Bibliothek; Festsaal `erstMit` nicht erreichbar). |
| `streife (Streife)` | Amt Stadthauptmann („verlegt die Streife in ein Viertel“) | Die Streife ist die Runde der Stadtwache durch die Stadt; verlegt der [[amt-stadthauptmann|Stadthauptmann]] sie in ein Viertel, schützt sie dort doppelt. | `wirtschaft.json` `politik.aemter` (Stadthauptmann), `wache.patrouille`. |
| `klappbruecke (im Eintrag „weg“ ergänzen)` | Karte Köln (Rhein) | Neben Furt und Fähre gibt es Klappbrücken: Sie öffnen für Schiffe, dann müssen Karren warten. (Dauer 20 Minuten laut Daten.) | `wirtschaft.json` `logistik.klappbruecke` (`gewaesser` Rhein, `oeffnungMinuten` 20). |

## 5. Weitere Beobachtungen

- **Schiffshandel ruht** (`schiffshandel.aktiv` = false): In `hafen`, `flussschiff`, `ferne-staedte`, `zoll`, `piraten`, `geleit`, `amt-zoellner`, `bauvorhaben` steht „ruht zurzeit“ und danach Regeln für etwas, das nicht spielbar ist. Vorschlag: einen Sammelhinweis in `hafen` führen und die übrigen Einträge ausblenden, solange der Schiffshandel aus ist (sonst lesen Spieler Regeln ohne Wirkung).
- **Alte Kennungen:** `kopfzeile` (Titel „Lade: Werte und Porträt“) und `betriebsleiste` (Titel „Lade: Fächer“) tragen Namen aus der Zeit vor der Lade; Verweise darauf stehen in `lebensweise`, `betrieb`, `protokoll`. Umbenennen in `lade` bzw. `lade-faecher` ist möglich, wenn die Verweise mitgezogen werden (`Lexikon.Pruefen` meldet vergessene).
- **Hilfetext im Code** (`Hauptszene.Meldungen.cs`, kein Lexikon): Zeile 603 „ein Klick öffnet die Familie“ (richtig: Charakterseite), Zeile 598 „die Lage wird gemerkt“ (laut Architektur gibt es keine gemerkte Lage mehr), Wege-Modus G fehlt. Der Bauplatz-Rest in `Hauptszene.cs:1950`.
- **`gunst`** ist ein reiner Alias auf `meinung`; als Suchbegriff sinnvoll, der Satz „Die frühere Gunst …“ nicht.
- **Holzschnitt:** nur `portraet` nennt ihn; sonst nichts (kein Text im alten Stil gefunden).
- **Wirtschaftszahlen, die im Text stimmen und nur als Platzhalter wünschenswert sind:** siehe Abschnitt 3.

## 6. Geprüfte Einträge ohne Befund

Keine Fehler, keine unklare Stelle (118 Einträge; ob eine feste Zahl dazu in Abschnitt 3 steht, ist davon unabhängig):

`spieltag`, `spieljahr`, `zunftglocke`, `dunkle-nacht`, `betriebsleiste`, `kurzuebersicht`, `innenansicht`, `bericht`, `protokoll`, `speichern`, `waehrung`, `reinvermoegen`, `hilfe`, `karte`, `markt`, `marktpreis`, `nachfrage`, `umsatzsteuer`, `handel-von-hand`, `betrieb`, `umlandbetrieb`, `unterhalt`, `betrieb-verkaufen`, `produktion`, `lager`, `karren`, `eskorte`, `statut`, `gebaeudestufe`, `flussschiff`, `zoll`, `piraten`, `geleit`, `weg`, `belag`, `beruf`, `schmied`, `tischler`, `steinmetz`, `alchimist`, `wirt`, `prediger`, `ablass`, `beichte`, `gardist`, `geldleiher`, `wucher`, `lehrgeld`, `rohstoff`, `zwischenware`, `fertigware`, `eisen`, `silber`, `gold`, `holz`, `stein`, `beschlag`, `schleifziegel`, `politur`, `kraeuterschnaps`, `hetzschrift`, `lehrschrift`, `moschusduft`, `stadt`, `rathaus`, `bauen`, `haus`, `wappen`, `oberhaupt`, `dynastie`, `familie`, `brautschau`, `heirat`, `kinder`, `meinung`, `aktivitaeten`, `talente`, `charakterzuege`, `ansehen`, `stand`, `buergerrecht`, `stadtrat`, `amt`, `amt-buergermeister`, `amt-stadtrichter`, `amt-kaemmerer`, `amt-stadthauptmann`, `amt-marktmeister`, `amt-gefaengniswaerter`, `amt-zoellner`, `ratsherr`, `antrag`, `bauvorhaben`, `fest`, `stadtkasse`, `ratssitzung`, `gauner`, `bande`, `diebstahl`, `sabotage`, `ueberfall`, `einbruch`, `brandstiftung`, `erpressung`, `entfuehrung`, `waechter`, `spur`, `zeuge`, `spitzel`, `anklage`, `gerichtstag`, `pranger`, `bestechung`, `razzia`, `schutzgeld`, `naturglaube`, `konvertieren`, `stadtglaube`

Hinweis zur Tiefe: Bei diesen Einträgen sind alle Zahlen und Sachaussagen gegen `wirtschaft.json` und den Kern belegt, soweit sie dort nachprüfbar sind (Preise, Löhne, Stufen, Ämter, Befugnisse, Warenketten, Gaunerwerte, Glaubenswerte). Rein beschreibende Sätze zur Darstellung wurden nur gegen den Code der Oberfläche gelesen, nicht im laufenden Spiel.
