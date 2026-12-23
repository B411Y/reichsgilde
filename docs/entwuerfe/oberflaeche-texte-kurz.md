# Oberflächentexte kürzen (Entwurf)

Stand 23.12.2026, `main` 6be18fa7. Kein Code und keine Spieldaten geändert; 367 Fundstellen, jede mit Vorschlag. Sichtbare Erklärtexte: **3767 → 1159 Wörter** (−69 %).

| Tafelgruppe | sichtbar heute | sichtbar Ziel | Tooltip heute | Tooltip Ziel |
|---|---:|---:|---:|---:|
| Markt mit Karren, Hafen, Wege | 627 | 170 | 465 | 621 |
| Betrieb | 439 | 148 | 460 | 554 |
| Familie und Charakter | 413 | 105 | 503 | 644 |
| Bauen und Wohnhaus | 399 | 113 | 269 | 327 |
| Rat und Gericht | 765 | 173 | 272 | 613 |
| Gauner | 306 | 79 | 246 | 370 |
| Bericht | 76 | 44 | 187 | 164 |
| Einstellungen | 66 | 12 | 1360 | 835 |
| Meldungen und Briefe | 119 | 72 | 196 | 184 |
| Rest (Lade, Hilfe, Hauptmenü) | 557 | 243 | 215 | 218 |
| **Summe** | **3767** | **1159** | **4173** | **4530** |

Markt ohne Karren: 71 → 12 Wörter. Meldungsseite: 104 → etwa 45 (geschätzt; Vorspann 38 → 4). Tooltips wachsen, weil Sichtbares hineinwandert; die alten Tooltips der Einstellungen schrumpfen von 1360 auf 835.

## Was gezählt ist

- **Umfang:** `game/scripts/*Anzeige*.cs`, `Hauptszene*.cs`, `Hauptmenue*.cs`, `Fenster*.cs`, dazu `BetriebsVerwaltung.cs`, `BetriebsUebersicht.cs` (Tafeln des Betriebs), `Entscheidungseinstellungen.cs`, `game/daten/meldungen.json` und die Sperrgründe und Meldungen aus `src/Reichsgilde.Core`. In den Skripten der Oberfläche stehen rund 20 600 Wörter in Zeichenketten (5 600 Stück, mit Tooltips, Entwicklertafeln und Startoptionen); ohne die Entwicklertafeln haben 1 283 davon fünf Wörter oder mehr. Diese sind alle gelesen.
- **Zahlen der Tabelle:** nur die behandelten Zeilen, also die festen Erklärtexte. „heute“ ist per Skript wörtlich aus dem Quelltext gezogen, ein Platzhalter `{…}` zählt als ein Wort, ein Symbol ⟦…⟧ als keines. Namen, Werte, Spaltenköpfe und Knöpfe sind nicht gezählt und bleiben. Zeigt eine Tafel je nach Lage eine von zwei Fassungen, zählt nur eine.
- **Nicht einzeln behandelt:** Entwicklertafeln (`EntwicklerAnzeige*.cs`), Meldungen von Startoptionen (`--…`), die Kartenwerkstatt, kurze Texte unter fünf Wörtern (Fächer, Knöpfe, Spaltenköpfe: schon knapp, bleiben) und kurze Zeilentooltips, die schon dem Ziel entsprechen.
- **Ob sichtbar oder Tooltip:** aus dem Aufruf im Quelltext abgelesen (ein Skript nennt je Zeile den Aufruf, Zweifelsfälle sind von Hand nachgesehen). Einzelne Einordnungen können sich beim Einbau als falsch erweisen; die Summen sind deshalb auf etwa 5 % genau zu lesen. Wo eine Fundstelle mehrere Fassungen mischt, steht das in der Spalte „Grund“.

## Die Tabellen

1. [Markt mit Karren, Hafen, Wege · Betrieb](oberflaeche-texte-kurz-1-markt-betrieb.md)
2. [Familie und Charakter · Bauen und Wohnhaus](oberflaeche-texte-kurz-2-familie-bauen.md)
3. [Rat und Gericht · Gauner · Bericht](oberflaeche-texte-kurz-3-rat-gauner-bericht.md)
4. [Einstellungen · Meldungen und Briefe · Rest](oberflaeche-texte-kurz-4-einstellungen-meldungen-rest.md)

## Regeln, nach denen gekürzt ist

1. **Sichtbar bleiben** Namen, Kosten, Warnungen (mit ⚠ vorn) und die Zahl, nach der man entscheidet. Alles andere ist Erklärung.
2. **Erklärung wird Tooltip** an dem Wert oder Knopf, den sie erklärt, nicht an einem eigenen Textblock. Unter einer Tafel steht kein Fließtext mehr.
3. **Tooltip:** höchstens drei kurze Sätze, die Zahl oder Wirkung zuerst, die Einschränkung zuletzt, eine Warnung mit ⚠. Keine Klammern in Klammern.
4. **Eine Erklärung, ein Ort.** Steht derselbe Satz an mehreren Stellen (Löhne am Jahresende: fünfmal; „Nur Werkstätten“: viermal; „Nicht genug Aktionspunkte“: fünf Wortlaute), bleibt er an einer und die anderen verweisen per Tooltip darauf.
5. **Werte statt Sätze:** „{belegt} von {Plätzen} Plätzen besetzt, Lohnkosten …“ wird „{belegt}/{Plätze} Plätze · Lohn …“. Trenner ist „ · “.
6. **Leere Zustände in zwei bis vier Wörtern** („Kein Karren hier.“), der Weg dorthin als Knopf oder Tooltip.
7. **Keine Innensicht:** „Entwicklerhaken“, „Verwalter“, „Ticks“, „SDFGI“, „Formschlüssel“, „TressFX“ stehen nicht in Spielertexten.
8. **Klammern in Namen** („Krankheit (Oberhaupt, Gatte, Gesinde)“) werden Tooltip.

## Symbole (ein Symbol ersetzt ein Wort, der Tooltip nennt es)

Gemalt und plastisch im Stil „Zunftlade“; jedes braucht einen Eintrag im Asset-Protokoll, also einen eigenen Auftrag. In den Tabellen stehen sie als ⟦…⟧.

| Symbol | Tooltip | ersetzt heute |
|---|---|---|
| ⟦Münze⟧ | Bargeld | „Kasse:“, „Vermögen:“, „in der Kasse“ |
| ⟦AP⟧ | Aktionspunkte | „Aktionspunkte“, „AP“ |
| ⟦Uhr⟧ | Bauzeit, Dauer | „Bauzeit“, „noch … Std.“ |
| ⟦Ansehen⟧ | Ansehen | „+2 Ansehen“ |
| ⟦Meinung⟧ | Meinung über euer Haus | „Meinung“, „Gunst“ |
| ⟦Karren⟧ | Karren | „Karren unterwegs“, Knopf „Karren schicken“ |
| ⟦Ladefläche⟧ | Ladeflächen: belegt von allen, Stück je Fläche | „Ladeflächen: … von … (… Stück je Fläche)“ |
| ⟦Lager⟧ | Lager: Stück je Ware | „Je Ware passen … Stück ins Lager“ |
| ⟦Steuer⟧ | Umsatzsteuer | „Marktsteuer“, „Steuer“ |
| ⟦Laune⟧ | Laune | „Laune“ |
| ⟦Tempo⟧ | Arbeitstempo | „Tempo“ |
| ⟦Zeuge⟧ | Chance, dass ein Zeuge euch erkennt | „Zeuge:“ |
| ⟦Amboss⟧ | Nur Werkstätten | vier Sätze in der Bautafel |
| ⚠ | Warnung (gibt es schon) | „Achtung:“, „Aber Vorsicht:“ |

## Texte aus dem Kern

In den Dateien des Kerns, die Sperrgründe und Meldungen liefern, stehen 1 762 Zeichenketten mit vier oder mehr Wörtern (13 500 Wörter), aber nur 50 mit 15 oder mehr. Sie sind schon knapp und folgen einem guten Muster („{karren.Name} ist unterwegs – erst wenn er wieder am Betrieb steht.“). Sie bleiben; nur diese ändert bitte **kern** (Vorschlag „von oberflaeche“):

| Datei:Zeile | heute | neu | Grund |
|---|---|---|---|
| `Stadtwirtschaft.Karrenfahrt.cs:184` | {karren.Name} fährt von selbst (Verwalter) – selbst fahren lassen sich die Karren in dieser Partie nicht. | {karren.Name} fährt in dieser Partie von selbst. | Innensicht „Verwalter“ |
| `Stadtwirtschaft.Karrenfahrt.cs:200` | Der Hafen ist geschlossen (Winter oder Eis) – Karren fahren erst wieder hin, wenn er offen ist. | Der Hafen ist zu (Winter oder Eis). | gleicher Wortlaut wie in der Fahrt-Tafel |
| `Stadtwirtschaft.Karrenfahrt.cs:211` | Die {eskorte} gibt Geleitschutz erst, wenn ein Haus ein Wachhaus mit Leuten führt. | {eskorte}: nur, solange ein Haus ein Wachhaus mit Leuten führt. | gleicher Wortlaut wie `HafenAnzeige.cs:636` |
| `Unterwelt.cs:419`, `:440` | Der Brief ist zugestellt. {opfer.Inhaber} hat bis zum Jahresende Zeit. Aber Vorsicht: Der Brief ist selbst ein Beweis gegen euch. | Brief zugestellt. {opfer.Inhaber} hat Zeit bis zum Jahresende. ⚠ Der Brief ist ein Beweis gegen euch. | Warnung mit ⚠ |
| `Wegebau.cs:381` | Ausbauen lässt sich ein Weg nur mit Kies oder Pflaster – Trampelpfad und Fahrweg tritt der Verkehr aus. | Ausbauen geht nur mit Kies oder Pflaster. | der zweite Halbsatz steht im Tooltip „Belag“ |
| `Geheimniswesen.Nutzen.cs:234` | Ein Spitzel heftet sich an die Fersen von {r.Name}. Bericht am Jahresende – über Geheimnisse, nicht über Taten. | Spitzel folgt {r.Name}. Bericht am Jahresende, nur Geheimnisse. | kürzer |

## Lexikon (nur, worauf Tooltips verweisen)

| Eintrag | heute | neu |
|---|---|---|
| `lexikon.json:174` „handel-von-hand“ | Oben im Marktfenster gebt ihr einem Karren einen Auftrag: … Der Karren fährt zum Markt, handelt und bringt die Einkäufe heim. Eingekauft wird zum Marktpreis plus Händlerspanne. … | Ihr fahrt eure [[karren]] selbst: im Betrieb unter „Karren“ losschicken, Ziel Markt oder Hafen. Steht der Karren dort, verkauft ihr im Marktfenster aus seiner Ladung und kauft in die Ladung, zum Marktpreis ohne Händlerspanne. Am Ziel wartet der Karren auf den nächsten Befehl. In Partien, in denen die Karren von selbst fahren, gebt ihr stattdessen oben im Marktfenster einen Auftrag; dann kommt beim Einkauf {wert:haendlerspanne} Händlerspanne dazu. |
| `lexikon.json:234` „lager“ | … Ein Karren bringt Waren zum Markt, sobald das Lager sich füllt; nur der Rest wird verkauft. … | … Waren holt ein [[karren]] ab, den ihr schickt ([[handel-von-hand]]). … (übriger Text unverändert) |
| `lexikon.json:342` „belag“ | Karren fahren darauf mit etwa 70, 85, 95 und 100 Prozent Tempo. | eine Skala wie in der Wegtafel, siehe W4 |

## Wörterverzeichnis (gleiche Sache, gleiches Wort)

| Begriff | gemeint | ersetzt |
|---|---|---|
| Bargeld | Geld, mit dem bezahlt wird | Kasse, Vermögen, Geld (als Bestand) |
| Reinvermögen | Bargeld + Verliehenes + Wohnhaus − Schulden | Vermögen (bei Stand und Rangliste) |
| Kasse | nur: Kasse der Geldleihe, Stadtkasse, Wegekasse | – |
| Haus | die Familie mit allem Besitz | Familie (als Partei), Dynastie |
| Wohnhaus | das Gebäude, in dem das Haus wohnt | Haus (als Gebäude) |
| Rivale | Haus, das der Rechner führt | KI-Haus, KI |
| Betrieb | Oberbegriff für alles, was arbeitet | – |
| Werkstatt | Betrieb in der Stadt | – |
| Umlandbetrieb | gepachteter Betrieb vor der Mauer | – |
| Ware | alles, was gehandelt wird | Gut, Erzeugnis |
| Hauptware | Ware, an der arbeitet, wer nichts anderes zugeteilt hat | – |
| Zutat | Ware, die eine andere verbraucht | Rohstoff, Vorprodukt, Zwischenprodukt (in Tafeln) |
| Lager | Lager eines Betriebs | – |
| Arbeiter | eine Arbeitskraft | Arbeitskraft, Leute |
| Personal | alle Arbeiter eines Betriebs; Name der Tafel | – |
| Lohn | Lohn im Jahr | Lohnkosten |
| Unterhalt | feste Kosten im Jahr | Fixkosten, Festkosten |
| Karren | Karren | – |
| Ladefläche | Platz für eine Ware auf dem Karren | Fläche |
| Laderaum | Platz für eine Ware auf dem Schiff | Raum |
| Fahrt | Karren losschicken; Name der Tafel | Karrenfahrt, Transportmenü |
| Auftrag | Handelsauftrag für einen Karren, der von selbst fährt; Auftrag für ein Schiff | Handelsauftrag |
| Geleit | Schutz für Karren und Schiff | Eskorte, Geleitschutz (Frage 2) |
| Markt | Markt und Marktfenster | Marktplatz (im Text), Marktmenü |
| Umsatzsteuer | Steuer auf Verkäufe | Marktsteuer, Steuer am Markt |
| Jahresende | wann abgerechnet, gewählt und gerichtet wird | Jahreswechsel |
| Aktionspunkte (AP) | Punkte für persönliche Handlungen | – |
| Ansehen | Ruf des Hauses in der Stadt | – |
| Meinung | was eine Person über euer Haus denkt | Gunst, Punkte |
| Stand | Rang des Hauses (Gemeiner bis Reichsgraf) | – |
| Stufe | Ausbaustufe eines Gebäudes | – |
| Meistergrad | Grad des Hauses in einem Handwerk | Grad |
| Vorgabe | was gilt, wenn man nichts wählt | Voreinstellung, Standard |
| Brief | große Meldung, die sich öffnet | großer Brief |
| Siegel | kleine Meldung rechts über der Lade | Faltbrief, Schriftrolle |
| Verlauf | Liste aller Meldungen im Bericht | Briefablage, Kontorbuch |
| Tafel | jedes Fenster des Spiels | Fenster, Menü |
| Spur | was eine Tat hinterlässt | – |
| Beweis | was vor Gericht zählt | – |
| Vergehen | strafbare Tat | – |

## Widersprüche (nicht geändert, nur gemeldet)

- **W1 Einkauf.** `lexikon.json:174` kennt nur den Handelsauftrag mit Händlerspanne. Neue Partien setzen `KarrenSelbstFahren = true` (`Hauptmenue.cs:604`); gekauft wird dann ohne Spanne (`Stadtwirtschaft.Karrenfahrt.cs:298`, `KarrenKaufpreis` = `Markt.Kaufen`), wie `MarktAnzeige.Karren.cs:124` sagt.
- **W2 Folgetexte des alten Fahrens.** `lexikon.json:234` („Ein Karren bringt Waren zum Markt, sobald das Lager sich füllt“), `LagerAnzeige.cs:57` („bis der Karren etwas verkauft hat“), `BetriebsVerwaltung.cs:263` („bringen Waren zum Markt und Zutaten zurück“) gelten nur, wenn die Karren von selbst fahren. Zu prüfen: ob der Haken „zurückhalten“ (`LagerAnzeige.cs:51`, `MarktAnzeige.cs:362`) und die Meldungsart „Handelsaufträge der Karren“ (`meldungen.json:656`) bei eigenen Fahrten noch etwas tun.
- **W3 Reinvermögen.** `JahresberichtAnzeige.cs:194`: „Bargeld, Lager, Gebäude und Karren minus Schulden“. Der Kern rechnet Bargeld + Forderungen − Schulden + Hauswert (`Konto.cs:100`), so auch `WohnhausAnzeige.cs:214`.
- **W4 Wegtempo in zwei Skalen.** Lexikon „Belag“: 70, 85, 95, 100 Prozent. Wegtafel (`WegAnzeige.cs:160`, `:166`): Fahrweg = 100 %, Pflaster höchstens 115 % (Daten: Tempo 0,7 / 0,85 / 0,95 / 1,0, Bezug Fahrweg, `ausbauHoechstens` 1,15). In der Skala der Wegtafel wären es etwa 82, 100, 112 und 115 %.
- **W5 Stände.** `JahresberichtAnzeige.cs:194`: „vom Gemeinen bis zum Patrizier“. Die Daten haben Stände bis Reichsgraf (`wirtschaft.json:999–1029`), so auch `EinstellungenAnzeige.cs:724`.
- **W6 Dom.** `Hauptszene.cs:1757`: „Predigten, Ablass und Kirchenbann folgen später.“ Ablass und Bekehrungspredigt gibt es (`BetriebsVerwaltung.cs:685`, `:700`, `GerichtAnzeige.cs:102`).
- **W7 Hauptmenü.** `Hauptmenue.cs:243`: „Open Source (MIT) · Greybox-Grafik“. MIT gilt nur für Code; Inhalte stehen in `LICENSE-INHALTE.md`. Ob „Greybox-Grafik“ noch stimmt, entscheidet der Nutzer.
- **W8 Ratsherren nach Glauben.** `Hauptmenue.cs:566` nennt fest „7 katholisch, 6 evangelisch“, nicht aus den Daten gelesen. Zu prüfen, ob das für jede Karte gilt.
- **W9 Rivalen.** Lexikon „Rivalen“ (`lexikon.json:588`): drei feste Häuser, „1 bis 3 Rivalen“. `Hauptmenue.cs:407`: null bis Zahl der Höfe minus eins, gewürfelt; `Hauptmenue.cs:552` nennt „Haus Eisenbart sind Zwerge“.
- **W10 Vermögen.** `BauAnzeige.cs:241` zeigt „Vermögen:“ und meint Bargeld; `Hauptszene.cs:2005` „ab … Vermögen“ meint Reinvermögen (die Schwelle wird in `Hauptszene.cs:2060` gegen `Reinvermoegen` gerechnet).
- **W11 Anrede.** „ihr“ klein in rund 105 Zeilen, „Ihr/Euch“ groß in rund 20 (`KarrenFahrtAnzeige.cs:72`, `BauAnzeige.cs:406`, `CharakterAnzeige*.cs`, `meldungen.json:815`), „du“ in zweien (`MarktAnzeige.Karren.cs:73–74`, `Hauptszene.cs:542`).
- **W12 Stil in der Doku.** `CLAUDE.md` und `.claude/agents/oberflaeche.md` nennen für die Oberfläche noch den Holzschnitt; seit 23.12.2026 gilt „Zunftlade“. Das ändert infra, nicht dieser Entwurf.

## Fragen an den Nutzer

1. **Anrede.** Empfehlung: in Tafeln und Tooltips möglichst ohne Anrede („Karren schicken“), sonst „ihr“ klein; „Ihr/Euch“ groß nur in Briefen, wo ein Absender spricht.
2. **Geleit oder Eskorte.** Heute beides für dieselbe Sache. Empfehlung: „Geleit“ in allen Texten; die Namen in den Daten bleiben.
3. **AP.** Empfehlung: sichtbar nur Symbol und Zahl, „Aktionspunkte“ steht im Tooltip und im Lexikon.
4. **Tastenhilfe (F1).** Empfehlung: die 111 Wörter Fließtext streichen, Tastenliste behalten, dazu ein Knopf „Lexikon (L)“.
5. **Regeln der Abstimmung** (Rat, Glaube, Gericht: zusammen rund 150 Wörter). Empfehlung: als Tooltip an die Prognose; sichtbar bleibt nur die Schwelle, die man selbst beeinflusst, und die Warnung vor Bestechung.
6. **Grafik-Einstellungen.** Empfehlung: Fachnamen in der Auswahl behalten (FSR, MSAA, Bloom: danach sucht man), in Tooltips keine Technik und höchstens drei Sätze; Messwerte in Prozent bleiben.
7. **Symbole.** Empfehlung: die 13 oben zuerst malen lassen (eigener Auftrag mit Asset-Protokoll); bis dahin steht das kurze Wort.
8. **Karren, die von selbst fahren.** Empfehlung: Lexikon und Tooltips beschreiben zuerst das eigene Fahren; der Handelsauftrag bleibt als ein Nebensatz für ältere Spielstände.
