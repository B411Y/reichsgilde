# Bereich oberflaeche – Archiv der älteren Entscheidungen

Hier stehen die Entscheidungsabschnitte, die vor dem 27.10.2026 abgeschlossen wurden, **wörtlich** aus [../oberflaeche.md](../oberflaeche.md) verschoben (Stand 29.10.2026). Offene Punkte und die aktuellen Entscheidungen stehen in der Bereichsdatei selbst. Neue Einträge gehören dorthin, nicht hierher.

## Entscheidungen (älter)

### Werkstatt verkaufen (PR #97)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort des Knopfs | Unten im Bedienfeld des eigenen Betriebs: „Verkaufen …“ bzw. „Pacht kündigen …“. Gesperrt, solange der Kern einen Grund nennt; der Grund steht grau daneben und im Tooltip. | 16.10.2026 |
| Rückfrage | Eigenes Fenster in der Bildmitte (wie Markt und Rat, Esc schließt): Erlös fürs Haus, Lagerware je Ware, Abrechnung bis heute, Summe, was mitgeht, Kasse der Geldleihe. Erst „Verkaufen“ schickt den Befehl. Die Zeit läuft weiter, die Zahlen werden zweimal je Sekunde aufgefrischt. | 16.10.2026 |
| Warnung Lagerware | Oranger Kasten oben in der Rückfrage, sobald Ware im Lager liegt, mit Stück und Erlös je Ware und dem Hinweis, dass der Markt meist mehr bringt. | 16.10.2026 |
| Nach dem Verkauf | War der Betrieb ausgewählt, zeigt die Auswahl das freie Haus mit Kaufangebot (Vorschlag Darstellung); Innenansicht verlassen; nichts zeigt mehr auf den Betrieb. | 16.10.2026 |
| Kauf freier Plätze | Prüfung über `LiegenschaftErwerbVerboten` des Kerns statt eigener Stand-/Geldprüfung; Knopf „Kaufen (Preis)“ bzw. „Es fehlen …“, Grund als ⚠-Zeile im Text und als Tooltip. Bebaute Plätze nennen Stufe und Meistergrad. | 16.10.2026 |
| Jahresbericht | Erlös als „Verkäufe +X“ unter „Außerdem“, nicht im Gewinn. | 16.10.2026 |

### Schriften beim Beenden freigeben (PR #100)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufräumen beim Beenden | Der Autoload `Fenster` lässt in `_ExitTree` die Schriften los (`Schriften.Freigeben`: Thema, Ersatzschrift, statische `FontVariation`s) und ruft `GC.Collect` und `GC.WaitForPendingFinalizers`. Absicherung gegen das sporadische Leck bzw. den Absturz beim Beenden im Rauchtest; Wirkung nicht nachgewiesen (Vergleich 8 : 8 Läufe, beide ohne Fund). | 16.10.2026 |
| Statische Godot-Objekte | Neue statische Felder mit Godot-Ressourcen (Schriften, Texturen, Materialien) beim Beenden ebenso freigeben – C# hält sie sonst bis zum Abbau der Laufzeit fest. | 16.10.2026 |

### Bauen und Leerstand (PR #103)

| Thema | Entscheidung | Datum |
|---|---|---|
| Einstieg | Knopf **Bauen** in der Zeile Familie · Hinterzimmer · Marktplatz des Kontors. Die **Bautafel** (`BauAnzeige`) steht rechts an der Stelle des Kontors, solange der Baumodus offen ist; Esc geht einen Schritt zurück: Rückfrage → Platzwahl → Liste → Baumodus aus. | 17.10.2026 |
| Auswahl | Liste der Wohnhaus-Stufen und der Werkstatt-Berufe (Stufe 1, nur Stadtbetriebe) mit Kosten, Maß und Bauzeit aus `Bauwesen.Vorschau`. Nicht erlaubte Gebäude sind **ausgegraut** mit dem Grund aus `BauherrVerboten` darunter und im Tooltip; geprüft wird nicht selbst. Legende der Bauzonenfarben oben. | 17.10.2026 |
| Platzwahl | Der Umriss folgt der Maus (Darstellung); die Tafel zeigt dazu den Stand: grün „Hier kann gebaut werden“ oder rot mit dem Grund aus `PlatzVerboten`, dazu Knöpfe „Drehen (R)“ und „Zurück“. R dreht, Linksklick auf grün setzt, auf rot passiert nichts, Rechtsklick ohne Ziehen geht zurück. Über Tafeln folgt der Umriss nicht. | 17.10.2026 |
| Rückfrage | `BauRueckfrage` in der Bildmitte (Muster `VerkaufAnzeige`): Preis, angerechnetes altes Haus, Kosten beim Baubeginn, Unterhalt (Werkstatt: ein Jahr bar zusätzlich), Bauzeit mit Fertigstellung („gegen 14:30 Uhr“ bzw. Datum). Der Knopf ist gesperrt, solange `Vorschau.Verboten` einen Grund nennt. Zahlen zweimal je Sekunde aufgefrischt, neu gebaut nur bei Änderung. Während sie offen ist, bleibt der Umriss stehen (`BauFest`). | 17.10.2026 |
| Leerstand | Auswahltafel eines leeren Wohnhauses: Kauf- und Abrisspreis als Text (aus `LeerstandVorschau`), darunter die Knöpfe **Kaufen und sanieren** und **Abreißen lassen**, je mit Rückfrage (gleiches Fenster, Rechnung Kauf, Sanierung bzw. Abriss, Anrechnung, Dauer). Gesperrt mit Grund als Tooltip und ⚠-Zeile. Nach dem Befehl zeigt die Auswahl die Baustelle, nach der Fertigstellung das Haus. | 17.10.2026 |
| Baustelle und Bauplatz | Auswahltafel mit dem, was entsteht, für wen und wann es fertig ist; ein Bauplatz nennt Fläche und wie man baut. Die Auswahl folgt einer fertigen Baustelle zum Haus bzw. zur Werkstatt und schließt sich, wenn der Bauplatz überbaut wird (`Stadtansicht.KennungNachBau`). | 17.10.2026 |
| Startoptionen | `--bauen`, `--bauort`, `--bauklick`, `--aufsteigen`, `--spulen`, `--leerstand`, `--speichern`, `--blick`, `--ui` für den Klicktest (Liste in `CLAUDE.md`). | 17.10.2026 |

### Abstimmen im Ratsfenster (PR #111)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wahlen | Neuer Abschnitt „Eure Stimme bei den Wahlen“ zwischen Laufbahn und Statut: je Amt mit Wahl (`Kandidaten(amt)` nicht leer) eine Auswahl, erster Eintrag „Vorgabe: <Name>“, dann alle Kandidaten (Ratsherr im Amt und bisheriger Inhaber mit Zusatz). Darunter eine graue Zeile „Stimmen heute“ mit den sicheren Stimmen jedes Hauses aus `WahlPrognose`, sie ändert sich mit der Stimme. Ohne Wahl in der Stadt entfällt der Abschnitt. | 17.10.2026 |
| Anträge | Unter dem Antrag zum Statut und zum Stadtglauben: „Eure Stimme:“ mit drei Schaltflächen Dafür / Dagegen / Enthaltung (die gewählte ist gedrückt, Vorgabe Enthaltung). Die Prognose im Antragstext aktualisiert sich sofort. | 17.10.2026 |
| Kein Stimmrecht | Der Grund aus `WahlStimmeVerboten`, `StatutStimmeVerboten` bzw. `Glaubenswesen.StimmeVerboten` steht in Grau statt der Bedienelemente (auch der Kerker, der Antragsteller, wer selbst Kandidat ist). Gilt derselbe Grund für alle Wahlen (z. B. kein Mitglied des Rates), steht er einmal mit der Liste der Ämter. Die Zeile wird nur ausgeblendet, wenn es keine Wahl bzw. keinen Antrag gibt. | 17.10.2026 |
| Befehle | Jede Auswahl schickt `WahlStimme`, `StatutStimme` oder `StadtglaubeStimme` über `Befehlen` (Meldung im Tafelfuß und im Protokoll), baut die Tafel neu; die Rollposition bleibt. Keine AP-Anzeige, die Befehle kosten nichts. | 17.10.2026 |
| Klicktest | Keine neue Startoption: Einen Stand mit dem Spieler im Rat schreibt man mit `--speichern` und bearbeitet die JSON (`Rat.Aemter.<Amt>.Konto` = 0, `Rat.Bewerbungen`, `Rat.AntragKonto`/`AntragStatut`, `Glaube.AntragKonto`/`AntragGlaube`), dann `--laden` mit `--rat=1`. | 17.10.2026 |

### Warenkorb im Tooltip des Marktfensters (PR #115)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort | Eigene Zeile direkt unter „Nachfrage der Stadt“: „<Warengruppe>: Die Einwohner fragen 7 % mehr/weniger nach“. Nur für Waren im Warenkorb (`Warengruppe` nicht null), also Fertigwaren und Heilmittel. | 17.10.2026 |
| Zahl | Die Wirkung auf die Nachfrage, `kopplung.markt × (Warenkorbfaktor − 1)`, ganz gerundet. Rundet sie auf 0 %, steht „wie üblich“ da, damit die Gruppe immer zu sehen ist. | 17.10.2026 |

### Tafel Einstellungen mit Reitern, Größe der Oberfläche, Farbfilter (PR #169)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gliederung | Fünf Reiter oben in der Tafel (Knöpfe in einer Reihe, der gewählte in Gold): Voreinstellung (mit „Automatisch wählen“ und Vollbild), Leistung, Bild, Stimmung, Barrierefreiheit. Jeder Regler mit grauem Hinweistext wie bisher; die Tafel ist 560 Pixel breit und rollt, wenn ein Reiter nicht ins Fenster passt. Startoption `--reiter=<Name>` mit `--einstellungen=1`. | 21.10.2026 |
| Voreinstellung „Eigene“ | Steht in der Auswahl, lässt sich aber nicht wählen: Sie erscheint von selbst, sobald ein Regler von allen Stufen abweicht, und verschwindet, wenn er zurückgestellt wird. | 21.10.2026 |
| Größe der Oberfläche | Regler 75–200 % in Schritten zu 5 %, wirkt über `ContentScaleFactor` des Hauptfensters auf alle Tafeln, Schriften und Knöpfe; beim Ziehen erst beim Loslassen angewendet (sonst wüchse die Tafel unter der Maus). | 21.10.2026 |
| Farbfilter | Für das ganze Bild mit Oberfläche (Wappen, Besitzerfarben, Warenzeichen tragen Farbe), nicht nur für die 3D-Ansicht: Protanopie, Deuteranopie, Tritanopie als Daltonisierung. | 21.10.2026 |
| Fahnen | „Fahnen bewegen“ als Schalter im Reiter Stimmung (aus: `wind_staerke` 0). | 21.10.2026 |

### Kartenwerkstatt (PR #168)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tafeln | Feste Seitentafeln über die ganze Höhe (links Katalog, rechts Eigenschaften und Fehlerliste, jede mit eigenem Rollbereich), oben eine Leiste über die ganze Breite, unten Meldung und Tastenhilfe. Stil wie Bau- und Auswahltafel; Rückfragen wie das Spielmenü (goldener Rand) auf einem dunklen Schleier, der Klicks auf die Stadt abfängt; Esc schließt sie. | 21.10.2026 |
| Textfelder | Name und Betrieb werden beim Verlassen des Feldes übernommen (Enter oder ein Klick daneben, auch in die Stadt); solange darin geschrieben wird, verschieben WASD die Kamera nicht (gilt jetzt in jeder Stadtansicht, auch mit gedrückter Strg-Taste). | 21.10.2026 |

### Schwierigkeit beim Partiestart (PR #177)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auswahl im Menü | Zeile „Schwierigkeit“ (Normal, Schwer) unter „Rivalen“ im Dialog „Neue Partie“, Vorgabe Normal; darunter wie beim Volk eine graue Hinweiszeile, die sich mit der Wahl ändert. Die Stufe geht in `Partieeinstellungen.Schwierigkeit`. | 22.10.2026 |
| Startoption | `--schwierigkeit=Normal\|Schwer` überschreibt die Stufe nur für diesen Start (auch ohne Menü, dann sonst Normal). | 22.10.2026 |
| Anzeige im Spiel | Die Hinweiszeile oben links nennt die Stufe hinter der Siegbedingung (bei geladenen Ständen die gespeicherte). Eine eigene Einstellungsliste gibt es im Spiel sonst nicht. | 22.10.2026 |
| Freie Umlandbetriebe | Bei Normal erscheinen die Umlandbetriebe der KI-Häuser ohne Änderung der Darstellung als „zu verpachten“ (Schild, Beschriftung, Auswahltafel mit Pacht-Knopf); geprüft an Grube und Holzschlag im Klicktest. | 22.10.2026 |

### Kartenwerkstatt: Größe, Rand und Felder (PR #178)

| Thema | Entscheidung | Datum |
|---|---|---|
| Reiter „Karte“ | Dritter Reiter rechts neben „Eigenschaften“ und „Start“: Breite (400 bis 2.000 m), Tiefe (300 bis 2.000 m), Randstreifen (100 bis 600 m), jeweils in 50-m-Schritten (Zahlfeld, ein Befehl je Änderung; das Feld zeigt danach, was der Kern daraus gemacht hat), „Rand vorschlagen“, „Kamera-Start übernehmen“, ein Schalter für die Kartenrandlinien. Ein Prüfbefund zu Größe, Rand oder Kamera-Start öffnet den Reiter | 22.10.2026 |
| Rand vorschlagen | Jedes Mal ein anderer Vorschlag (Zufallswert), nur die erste Karte hat den festen Vorschlag der Kennung. Liegen Flächen ganz im Rand, die er ersetzt, fragt die Werkstatt vorher („Randlandschaft ersetzen?“ mit der Zahl); Rückgängig holt alles zurück | 22.10.2026 |
| Kamera-Start | Der aktuelle Blick (Punkt, Zoom, Drehung relativ zur gewohnten Blickrichtung). Liegt der Blickpunkt im Rand (die Werkstatt darf bis zur Außenkante), rückt er an den Rand des Spielfelds und die Meldung sagt es | 22.10.2026 |
| Neue Karte | 600 × 450 m (Zahlfeld 400 bis 2.000, Schritt 50) mit dem Rand-Vorschlag als Ausgangsstand: Er gilt nicht als Änderung (kein „ungespeichert“), Rückgängig nimmt ihn weg | 22.10.2026 |
| Feldfläche | Werkzeug im Katalog unter „Flächen“; Tafel: Name, Richtung (0° = Nord–Süd), Streifenbreite, Länge der Stücke, je Frucht ein Regler für den Anteil (0 nimmt sie heraus, mindestens eine bleibt), Startwert mit „Neu würfeln“, Zahl der Acker-Stücke, Aussparungen. „Aussparung“ gilt jetzt für Wald-, Streu- und Feldflächen | 22.10.2026 |
| Startoptionen | `--werkstatt-groesse=<b>,<t>[,<rand>]`, `--werkstatt-randvorschlag=1` (oder eine Zahl als Startwert), `--werkstatt-feld=x,z;…` (Flächen mit `\|`), `--werkstatt-flaeche=feld,…`, `--werkstatt-kamerastart=1`, `--werkstatt-tafel=karte`, `--werkstatt-auswahl=feld:<Name>`, `--werkstatt-werkzeug=feldflaeche` (Liste in `CLAUDE.md`) | 22.10.2026 |

### Kartenwerkstatt: Gelände (PR #179)

| Thema | Entscheidung | Datum |
|---|---|---|
| Katalog | Neue Gruppe „Gelände“ (nach „Mauer“, vor den Gebäuden): Heben, Senken, Glätten, Ebnen, Rauschen und Rampe; Schlüssel `gelaende:<pinsel>` und `rampe` (Startoption `--werkstatt-werkzeug=…`). Die Wahl der Art stellt die Stärke auf ihre Vorgabe, wenn sich die Einheit ändert (Meter ↔ Prozent). | 23.10.2026 |
| Tafel rechts | Wie beim Pinsel der Natur unter „Eigenschaften“: Radius (1 bis 100 m), Stärke (Heben, Senken: 0,05 bis 2 m je Tupfer; Rauschen bis 4 m; Glätten, Ebnen: 5 bis 100 %), Kante (0 % hart bis 100 % weich), beim Rauschen Startwert und Maßstab (4 bis 100 m), bei der Rampe Breite (1 bis 40 m) und Kante (0 bis 20 m). Die Werte gelten für den nächsten Strich; ein kurzer Text erklärt die Wirkung. | 23.10.2026 |
| Leiste unten | Neue Zeile über der Tastenhilfe: „Höhe 12,4 m · Gefälle 6 %“ unter der Maus (leer über Tafeln; die Zeile behält ihre Höhe, damit die Leiste nicht springt). Die Tastenhilfe nennt für beide Werkzeuge Strich, Esc, Strg+Z und die Hangsperre (gelb ab 8 %, rot ab 15 %). | 23.10.2026 |
| Strich | Mit gedrückter Maus (jede Mausbewegung ein Tupfer-Schritt des Kerns, das Gelände ändert sich sofort), Loslassen = ein Rückgängig-Schritt, Esc beendet und nimmt zurück (kein Schritt bleibt), Rechtsklick beendet das Werkzeug nicht während des Malens. Rampe: zwei Klicks, Esc nimmt den ersten zurück. | 23.10.2026 |
| Startoptionen | `--werkstatt-gelaende=<pinsel>,<radius>,<staerke>,x,z;…` (Striche mit `\|`; Pinsel mit `:kante[:startwert[:massstab]]`), `--werkstatt-rampe=x1,z1;x2,z2,breite`, `--werkstatt-werkzeug=gelaende:<pinsel>` oder `rampe`. | 23.10.2026 |

### Kartenwerkstatt, Schritt 5c: Wasser (PR #180)

| Thema | Entscheidung | Datum |
|---|---|---|
| Katalog | Neue Gruppe „Wasser“ (nach „Mauer“, vor „Gelände“): Fluss · 12 m, Bach · 3 m, See, Teich, Fährstelle und – wenn der Katalog den Hafenplatz kennt – Hafen. Schlüssel `wasser:fluss`, `wasser:bach`, `wasser:see`, `wasser:teich`, `wasser:faehre`, `wasser:hafen` (Startoption `--werkstatt-werkzeug=…`). Fluss und Bach teilen das Werkzeug (nur die Art und die Vorgabebreite unterscheiden sie), See und Teich ebenso. | 23.10.2026 |
| Tafel Werkzeug | Beim Fluss die Breite des neuen Flusses (Vorgabe nach Art), sonst nur ein Satz, wie es geht. Die Tastenhilfe unten nennt für alle drei Werkzeuge die Tasten (Fluss: Punkte in Fließrichtung, Doppelklick oder Enter, Rücktaste, Esc). | 23.10.2026 |
| Tafel Fluss | Name, Art (Fluss, Bach), Breite und Tiefe des ganzen Laufs (Regler), Strömung (0 bis 5 m/s), Länge aus dem Kern, „Richtung umkehren“; darunter „Stützpunkt“ mit Nummernfeld (0 = keiner): Für den gewählten Punkt (Griff in der Stadt oder Nummer hier) Breite und Tiefe dort und „Wie der Fluss“, das die eigenen Werte wegnimmt. Ein Klick auf einen Griff in der Stadt baut die Tafel neu (`WerkstattGriffGeaendert`). | 23.10.2026 |
| Tafel See | Name, Art (See, Teich), Wasserstand (Haken „automatisch“: 0,4 m unter dem tiefsten Ufer, folgt dem Gelände; sonst ein festes Zahlfeld, das beim Ausschalten den heutigen Wert nimmt), Tiefe (Regler), Fläche. | 23.10.2026 |
| Tafel Fähre | Name, Länge, welches Gewässer sie quert (aus dem Wasserplan; ohne Gewässer der Hinweis, die Anleger an gegenüberliegende Ufer zu setzen), wie lange Karren warten (`logistik.wasser.faehreMinuten`). | 23.10.2026 |
| Kopfzeile | „Titel · Kennung · … Gewässer, … Fähren“ zählt Gewässer und Fährstellen mit. | 23.10.2026 |
| Startoptionen | `--werkstatt-fluss=<fluss\|bach>,<breite>,x,z;…` (Breite 0 = nach der Art, Flüsse mit `\|`), `--werkstatt-see=[teich:]x,z;…[,<wasserstand>]`, `--werkstatt-faehre=x1,z1;x2,z2` (nach den Wegen), `--werkstatt-auswahl=fluss:<Name>\|see:<Name>\|faehre:<Name>`, `--werkstatt-werkzeug=wasser:<fluss\|bach\|see\|teich\|faehre\|hafen>`. | 23.10.2026 |

### Kartenwerkstatt, Schritt 5d: Wegbelag (PR #182)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wegtafel | Ein Klick auf einen Weg öffnet rechts die Wegtafel (`WegAnzeige.cs`, wie die Bautafel; schließt Kontor und Baumodus nicht, Esc schließt sie): Belag je Abschnitt (Stufe, Zustand bzw. Austritt, Verkehr, Karrentempo, „wird gebaut“), laufende Baustellen, zwei Regler für den Abschnitt (5-m-Stücke; goldenes Band im Bild), Knöpfe „Kies“ und „Pflaster bauen lassen“ mit Kosten, Bauzeit und Länge aus `Wegebau.Vorschau` (gesperrt mit Grund darunter), „Pflaster beim Rat beantragen“ mit `AntragPrognose` und AP-Kosten (nur Ratsmitglieder; liegt schon ein Antrag vor, steht er da). Der untere Teil baut sich alle 0,5 s neu auf, wenn sich Antrag, Vermögen, Baustellen oder AP ändern. Meldungen gehen ins Protokoll. | 24.10.2026 |
| Ratstafel | Neuer Abschnitt „Wegbau der Stadt“ vor dem Stadtglauben: Wegekasse und der Antrag dieses Jahres mit Prognose; gestellt wird er an der Wegtafel. | 24.10.2026 |
| Kartenwerkstatt | Wegtafel (Eigenschaften) mit Block „Belag“: Abschnitte als Liste, Stufe, Regler von und bis (Schieber der Werkstatt, übernimmt beim Loslassen), „Abschnitt setzen“, „Ganzer Weg“, „Vorgabe“; je ein Schritt der Geschichte (Strg+Z). | 24.10.2026 |
| Startoptionen | `--auswahl=weg:<nr>[,<stelle>]` (Wegtafel, Kamera auf den Weg, Ort im Protokoll), `--wegausbau=<weg>,<von>,<bis>,<Kies\|Pflaster>[\|…]`, `--wegantrag=<weg>,<von>,<bis>`, `--werkstatt-belag=<weg>,<stufe>[,<von>,<bis>]` (in `CLAUDE.md`). | 24.10.2026 |

### Kartenwerkstatt, Schritt 5e: Bodentexturen (PR #183)

| Thema | Entscheidung | Datum |
|---|---|---|
| Katalog | Neue Gruppe „Boden“ nach dem Gelände: die elf Texturen mit Farbfeld (Farbe aus dem Katalog, 16 × 16 mit dunklem Rand als Symbol des Knopfs) und Name, dazu „Boden-Radierer“; der Tooltip nennt, was die Textur streut. Schlüssel `boden:<kennung>` und `boden:radierer` (`--werkstatt-werkzeug`). | 24.10.2026 |
| Tafel | `BodenTafel`: Farbfeld und Name, **Radius** (1–100 m), **Stärke** (5–100 %), **Kante**, Schalter **Deko streuen**, **Dichte** (0–2 ×) und was die Textur streut; der Radierer hat nur Radius und Kante. Die Regler sind die der Werkstatt (übernehmen beim Loslassen). | 24.10.2026 |
| Leiste | Unten steht „Höhe … · Gefälle … · Boden: <Textur>“, sobald irgendwo gemalt ist oder das Werkzeug gewählt ist. Hilfetext zum Werkzeug wie beim Gelände. | 24.10.2026 |
| Startoptionen | `--werkstatt-boden=<textur\|radierer>,<radius>,<staerke>,x1,z1;…[,kante=][,deko=aus][,dichte=]` (ein Strich je Eintrag, mehrere mit `\|`), `--werkstatt-werkzeug=boden:<textur>` (in `CLAUDE.md`). | 24.10.2026 |

### Kartenwerkstatt, Schritt 5f: Editor-Oberfläche (PR #184)

| Thema | Umsetzung | Datum |
|---|---|---|
| Aufbau | Kopfleiste (Datei, Rückgängig, Gassennetz, Ausprobieren), Gruppenleiste links mit zehn Icon-Knöpfen (Auswählen, Gelände, Boden, Wasser, Wege, Flächen und Natur, Gebäude, Mauer und Tore, Start, Prüfen), Palette daneben, rechts nur die Eigenschaften, unten die Statusleiste (`Kartenwerkstatt.Palette.cs`). Alle Startoptionen und Knöpfe der Tafeln wählen weiter über denselben Schlüssel. | 24.10.2026 |
| Tasten | 1–0 wählen die Gruppen (nur ohne Strg, Alt, Umschalt; kein Konflikt mit Q/E, WASD, Entf, Esc, Strg+Z/Y/S). Die Taste steht klein am Knopf, im Tooltip und in der Palettenüberschrift; die Statusleiste nennt das Werkzeug als „Gruppe › Werkzeug“. | 24.10.2026 |
| Icons | 45 Icons im Holzschnitt-Stil (Umriss, Schraffur unten rechts, Farbe leicht versetzt) aus `tools/icons/kartenwerkstatt_icons.py`; Boden-Texturen als Farbfeld mit Schraffur. Gebäude zeigen ein zur Laufzeit gerendertes Vorschaubild ihres Modells (statischer Zwischenspeicher). | 24.10.2026 |
| Eigenschaften | Tafeln mit mindestens zwei Zwischenüberschriften klappen sie zu Abschnitten (Knopf mit „–“ und „+“); die Prüfliste ist ein eigener Gruppenknopf mit Zähler (F = Fehler, H = Hinweise). | 24.10.2026 |
| Startoption | `--werkstatt-gruppe=<auswaehlen\|gelaende\|boden\|wasser\|wege\|flaechen\|gebaeude\|mauer\|start\|pruefen>` klappt eine Gruppe auf (für Klicktests). | 24.10.2026 |

### Grundstruktur der Oberfläche (PR #197)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anlass | Beim Anspielen wirkte die Oberfläche überladen. Jetzt nur die Grundstruktur (Aufbau, Wege, Inhalte); die schöne Gestaltung der Oberfläche kommt ganz zum Schluss. Wunsch des Nutzers. | 25.10.2026 |
| Aufbau | Oben links eine Zeile: Wappen, Geld, Stand, Aktionspunkte. Oben mittig der Zeitstrahl, darunter Pause und Tempo. Unten die Betriebsleiste, rechts davon Rat, Bericht, Menü. Unten links die Meldungen. Rechts eine Tafel nur, wenn man etwas anklickt. Der große Kontor-Kasten und der Kasten oben links entfallen. Entschieden vom Nutzer. | 25.10.2026 |
| Zeitstrahl | Band 5–22 Uhr in vier Tagesphasen (Zunftglocke, Hoher Mittag, Vesper, Nacht) mit Sonne bzw. Mond als Zeiger; darüber Jahreszeit, Jahr, Uhrzeit und Wetter mit Aussicht (WetterAnzeige aus PR #195); darunter Pause und die Tempoknöpfe. Entschieden vom Nutzer. | 25.10.2026 |
| Betriebsleiste | Je eigener Betrieb ein Knopf mit Symbol und Zustand (läuft, steht, Lager voll, Karren unterwegs; Warnzeichen, wenn er steht); Klick fährt die Kamera hin und öffnet die Kurzübersicht, Doppelklick geht hinein; daneben „+ Bauen“; viele Betriebe: Leiste scrollt. Entschieden vom Nutzer. | 25.10.2026 |
| Kurzübersicht Betrieb | Rechts eine schmale Tafel: Name, Zustand mit Warnzeichen und Knopf „Beheben“ (öffnet innen gleich die passende Tafel: Lager, Personal, Karren …), Ware (draußen noch wechselbar), Arbeiter, Lager und Karren, Gewinn dieses Jahr, „Hineingehen“ und „…“ (Verkaufen/Pacht). Alle übrigen Einstellungen (Produktion, Personal, Lager, Karren, Einrichtung) nur noch in der Innenansicht. Doppelklick auf ein Gebäude geht direkt hinein. Entschieden vom Nutzer. | 25.10.2026 |
| Kontor aufgelöst | Klick auf das eigene Wohnhaus: eine Tafel mit Reitern Haus (Stand, Aktionspunkte, Ausbau, Hauswächter) · Familie · Handwerk (Meistergrade, Prüfungen, Lernen) · Geld (Kredit, Bank) · Hinterzimmer; Doppelklick geht in die Innenansicht. Rathaus: Rat, Ämter, Statut, Gericht. Marktplatz: Klick auf den Markt (kein eigener Knopf). Knopf „Bericht“: Jahresrechnung, Rivalen, Umsätze. Tastenkürzel springen direkt hin (z. B. F Familie, H Hinterzimmer, R Rat, M Markt, B Bauen). Entschieden vom Nutzer. | 25.10.2026 |
| Hilfe und Meldungen | Die Steuerungshilfe wandert in ein Hilfefenster (F1 und Eintrag im Menü), beim ersten Start einmal kurz eingeblendet. Meldungen unten links: die letzten vier, verblassen nach 20 s, Warnungen bleiben bis zum Klick; Klick öffnet das Protokoll des Jahres. Entschieden vom Nutzer. | 25.10.2026 |
| Umsetzung: Kopf und Zeitstrahl | Eine Reihe über die ganze Breite (`Hauptszene.Kopf.cs`): Kopfzeile links (Klick öffnet das Wohnhaus, Tooltips: Bargeld/Reinvermögen, Weg zum nächsten Stand, was AP kosten), Zeitstrahl in der Mitte (`Zeitstrahl.cs`, gezeichnet: vier Phasen, Stundenstriche, goldene Linie der Arbeitszeit 8–20 Uhr, Sonne bzw. ab 20 Uhr Mond). In schmalen Fenstern rückt der Zeitstrahl aus der Mitte, statt die Kopfzeile zu überdecken. Darunter klein die Blickrichtung bzw. der Raum (früher im Kasten oben links). | 25.10.2026 |
| Umsetzung: Betriebsleiste | Knopf je Betrieb mit Waren-Icon (Werkstatt: Hauptware, Umland: erster Rohstoff), Name und Zustand (läuft, steht, Lager voll, Karren unterwegs, Umbau, Reparatur, kein Personal; Warnzeichen und rot, wenn er steht); der gewählte Betrieb ist gedrückt. „+ Bauen“, dann Rat (gesperrt ohne Stadtrat), Bericht, Menü. Drinnen ist die Leiste aus (unten rechts steht die Raumleiste). | 25.10.2026 |
| Umsetzung: Kurzübersicht | `BetriebsUebersicht` in der Auswahltafel rechts (340 breit). „Beheben“: kein Personal → Personal, Lager voll (eine bearbeitete Ware hat die Lagergrenze erreicht) → Lager, sonst Stillstand (Zutat fehlt) → Karrenhof (dort „Handel am Markt“); Umbau und Reparatur ohne Knopf. Gelesen wird nur aus dem Kern, keine neue Abfrage. „…“ klappt das Bedienfeld in Kurzform auf: Ausbau, Gaststube, Kirche, Wache, Diebe, Verkaufen/Pacht – das gibt es drinnen (noch) nicht. Betriebe ohne Innenraum (Umland) zeigen unter „…“ auch Personal, Förderung und Karren mit Eskorte und Nachtfahrt; „Beheben“ klappt dort „…“ auf. Eskorte und Nachtfahrt gibt es nur für Umlandkarren, drinnen in der Stadt war nie eine Wahl. | 25.10.2026 |
| Umsetzung: Wohnhaus, Rathaus, Bericht | `WohnhausAnzeige` (früher `KontorAnzeige`) rechts mit Reitern Haus · Familie · Handwerk · Geld · Hinterzimmer; Familie und Hinterzimmer haben je einen Knopf zum großen Fenster in der Mitte. Im Kontor-Raum des Wohnhauses steht sie wie früher das Kontor. Rathaus: die bisherige Auswahltafel, Ämter jetzt je Zeile. `BerichtAnzeige` rechts mit Reitern Jahresrechnung (bisher dieses Jahr, Vorjahr, Knopf zum ganzen Jahresbericht – die Pause bleibt danach, wie sie war), Rivalen, Umsätze (je Betrieb, dieses Jahr bisher und Vorjahr), Protokoll. Rechts steht immer nur eine Tafel; die Fenster der Mitte liegen darüber. | 25.10.2026 |
| Umsetzung: Tastenkürzel | F Familienbuch, H Hinterzimmer, R Ratskammer, M Markt, B Bauen (je noch einmal: schließen), F1 Hilfe. Keine Kollision mit WASD, Q/E, Leertaste, 1–9, Alt, F11; R dreht im Baumodus weiter den Umriss (dort öffnet R den Rat nicht). Nicht mit Strg oder Alt, nicht bei offenem Spielmenü oder Jahresbericht. | 25.10.2026 |
| Umsetzung: Meldungen und Hilfe | Warnung = Meldung, die mit „✗“ (abgelehnter Befehl) oder „⚠“ beginnt. Verblassen in Echtzeit (auch in der Pause), 2 s Ausblenden. Sind schon vier da, geht die älteste gewöhnliche, nur bei vier Warnungen die älteste Warnung. Das Protokoll des Jahres beginnt mit der Jahresabrechnung neu (höchstens 1000 Zeilen). Hinter einer großen Tafel drinnen sind die Meldungen aus. Hilfe: Tasten, kurze Wegbeschreibung, oben Spieljahr, Siegbedingung, Schwierigkeit (früher im Kasten oben links); von selbst nur ohne Startoptionen und nur einmal. | 25.10.2026 |
| Umsetzung: Startoptionen | Neu `--wohnhaus=<reiter>`, `--bericht=<reiter>` (`--bericht=1` bleibt der Jahresbericht), `--verwalten=mehr`, `--hilfe=1`, `--meldung=<Text>`; `--verwalten=1` öffnet die Kurzübersicht. Der Hinweis der Probepartie steht unter dem Zeitstrahl. | 25.10.2026 |

### Meldungen nur für eigene Betriebe (PR #198)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fremde Stillstände | Stillstandsmeldungen fremder Betriebe („Tischlerei Eichwald: Es fehlt Holz – die Arbeit ruht.“) stehen nur noch im Protokoll des Jahres, nicht mehr unten links; eigene Betriebe melden sich weiter. Dazu ohne doppelte Uhrzeit beim Beginn einer Tagesphase. Wunsch des Nutzers. | 25.10.2026 |

### Hafen und Schiffshandel (PR #199)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hafentafel (Umsetzung) | `HafenAnzeige` rechts wie Bericht und Wohnhaus (420 breit), geöffnet mit Klick auf Hafen, Kran, Lagerschuppen oder ein eigenes Schiff. Reiter **Schiffe**: oben „Schiff kaufen“ (gesperrt mit dem Grund aus `KaufVerboten`, Tooltip: Fassung, Unterhalt, Fahrzeiten), je eigenes Schiff ein Knopf mit Zustand („zurück gegen 14:02“ bzw. „im nächsten Jahr“), Ladung, Geleit, Fahrten, Ertrag dieses Jahr und Vorjahr. Das gewählte Schiff klappt auf (beim Öffnen das erste am Kai, nach einem Kauf das neue): am Kai Ziel (je Stadt der Gewinn ihres Vorschlags, Richtung und Dauer im Tooltip), Quelle (Markt oder Lager eines eigenen Betriebs), darunter gleich der erwartete Gewinn der Fahrt (`Kalkulation.Schiffsfahrt`, Tooltip: Einkauf, Erlös dort, Einkauf dort, Erlös daheim nach Steuer, Zoll, Geleit, Risiko, Dauer), „Vorschlag“ und „Auftrag erteilen“ (gesperrt mit dem Grund aus `AuftragVerboten`), dann Geleit (je Stufe Preis + erwarteter Verlust für diese Fracht, wie bei den Karren), Wiederholen, Laderäume und die Fracht je Ware mit Preis dort und daheim (Lager bei Quelle Betrieb, Druck im Tooltip), zuletzt „Verkaufen“ (nur am Kai). Unterwegs: der laufende Auftrag, Geleit für die nächste Strecke, „Nicht wiederholen“. Andere Häuser am selben Hafen in einer Zeile darunter. Reiter **Ferne Städte**: je Stadt Richtung, Fahrzeit hin/zurück, Zollstellen und je Ware Preis dort, daheim und Druck. Aufbau nur bei Änderung (Schiff gekauft, abgelegt, Ziel oder Quelle), die Zahlen zweimal je Sekunde – eine Eingabe in den Mengen bleibt stehen. | 25.10.2026 |
| Fremde Schiffe | Klick auf ein Schiff eines anderen Hauses: die Auswahl rechts mit Wappen, Besitzer, Zustand, Ladung und Geleit. | 25.10.2026 |
| Betriebsleiste | Ein Knopf „Hafen“ vor „+ Bauen“ (nicht einer je Schiff: Schiffe sind wenige, alles zu ihnen steht in der Hafentafel), nur in Städten mit Schiffshandel; Zustand „kein Schiff“, „2 am Kai“ bzw. „1 von 2 unterwegs“, Tooltip je Schiff; Klick fährt hin und öffnet die Tafel, noch ein Klick schließt sie. Esc schließt die Hafentafel. | 25.10.2026 |
| Meldungen | Wie bei den Betrieben (PR #198): Meldungen zu Schiffen anderer Häuser (Kauf, Ankunft, Heimkehr, Piraten, Züge der KI „Haus …: schickt Möwe nach …“) nur im Protokoll; der Kauf eines eigenen Schiffs nur einmal (die Antwort des Befehls nennt Preis und Unterhalt). Überfälle der Flusspiraten auf eigene Schiffe sind Warnungen (⚠, bleiben bis zum Klick). | 25.10.2026 |
| Kern-Ergänzung | `Kalkulation.BesteSchiffsfahrt(…, ziel)`: optional nur für eine ferne Stadt (Vorschlag für das gewählte Ziel, Gewinn je Stadt im Ziel-Menü), Test `SchiffsvorschlagTests`. | 25.10.2026 |
| Startoptionen | `--schiff=<Anzahl>`, `--schiffsauftrag=vorschlag` bzw. `=<Ziel>`, `--hafen=1` bzw. `=<Kennung>` oder `=staedte`; ein fremdes Schiff mit `--auswahl=schiff:<Name>` (`docs/STARTOPTIONEN.md`). | 25.10.2026 |
| Klicktest | Vulkan auf der T400: Probestadt und Greybox – Tafel nach Kauf, Tooltip der Gewinnrechnung, Klick auf Hafen, Kran und Schiff, Reiter „Ferne Städte“, Tafel unterwegs, Meldungen bei Ablegen, Ankunft in Eisenfurt und Heimkehr, Knopf „Hafen“ in der Leiste, fremdes Schiff nach 5 Jahren. Keine SCRIPT ERROR. | 25.10.2026 |

### Stadtkasse, Ämter und neue Anträge (PR #200)

| Thema | Entscheidung | Datum |
|---|---|---|
| Rathaus-Tafel (Umsetzung) | `RathausTafel` unter dem Text der Auswahl beim Rathaus (wie die Kurzübersicht beim Betrieb), nur mit Stadtkasse, drei Reiter: **Stadtkasse** (Stand, Steuersatz, Einnahmen, Ausgaben, Saldo dieses Jahr bisher und Vorjahr; die Posten einzeln nur für den Kämmerer, sonst der Grund aus `HaushaltVerboten` und die Summen), **Rat** (Tagesordnung mit Wappen der Antragsteller, Knopf zur Ratskammer, Bauten der Stadt im Bau mit Restzeit und fertig, Fest, Viertel der Streife), **Amt** (die Befugnis des eigenen Amtes; ohne Amt nur eine Zeile, was jedes Amt darf). Jeder Reiter wird nur neu aufgebaut, wenn sich sein Inhalt ändert (zweimal je Sekunde geprüft), damit Klicks nicht verloren gehen. Mit Stadtkasse fällt die Zeile „Antrag liegt vor“ im Rathaustext weg (steht in der Tagesordnung). | 25.10.2026 |
| Ratskammer (Umsetzung) | `RatAnzeige.Antraege.cs`: nach den Wahlen die **Tagesordnung** (alle Punkte in Abstimmungsreihenfolge, mit Antragsteller), nach Statut, Wegbau und Glaube der Abschnitt **Anträge zu Steuer, Bau und Fest**: Stand der Kasse und Steuersatz, Hinweis auf den freien Antrag des Bürgermeisters bzw. den AP-freien Steuerantrag des Kämmerers, je Art der vorliegende Antrag mit Prognose und den Knöpfen Dafür/Dagegen/Enthaltung (`RatsantragStimme`) oder – für Mitglieder des Rates – die Auswahl: Steuersatz 3–8 % (je Satz „heute 5:2, angenommen“), Bauvorhaben aus der Liste mit Kosten und Prognose (Gebautes und Baustellen mit Vermerk, Hafen nur mit Schiffshandel; Wirkung, Bauzeit und Ansehen darunter), Fest mit Kosten und Prognose. „Antrag stellen“ ist mit dem Grund aus `BeantragenVerboten` gesperrt und trägt die AP-Kosten bzw. „ohne AP“. | 25.10.2026 |
| Befugnisse (Umsetzung) | Stadtrichter: im Gericht je laufendem Verfahren mit Vorsitz eine Auswahl der Buße in 5-%-Schritten (±25 %, „gewöhnlich“) und die drohende Buße (`DrohendeBusse`); andere sehen, ob der Richter sie geändert hat. Stadthauptmann: Streife im Reiter „Amt“ (gleichmäßig oder ein Viertel, je Viertel die Zahl eigener Betriebe). Marktmeister: im Markt eine Zeile mit den Waren, deren Preis sich in der nächsten Stunde am meisten ändert, und der Preis der nächsten Stunde im Tooltip jeder Ware. Gefängniswärter: im Reiter „Amt“ die Gefangenen mit Haftende, Kaution und „Freilassen“ (gesperrt mit Grund). Zöllner: Hinweis in der Hafentafel, Zollstellen und Rechnung zählen die erste nicht mit (`Schiffahrt.Zollstellen`). Bürgermeister und Kämmerer: Hinweise im Reiter „Amt“ und in der Ratskammer. Ohne Amt keine Befugnis zu sehen. | 25.10.2026 |
| Meldungen | Wie PR #198: Beschlüsse der Ratssitzung, fertige Bauten und das Fest stehen unten links. Nur ins Protokoll: Anträge und Amtshandlungen der KI-Häuser („…: beantragt ein Fest“, „setzt als Stadtrichter“, „schickt als Stadthauptmann“, „lässt als Gefängniswärter“), die Freilassung durch einen fremden Wärter und abgelehnte fremde Anträge zu Steuer, Bau und Fest – außer, die Meldung nennt das eigene Haus (`Hauptszene.Rat.cs`). | 25.10.2026 |
| Startoptionen | `--amt=<Amt>` (der Spieler hält das Amt wie nach einer Wahl; der Kern hat dafür keinen Befehl, die Startoption setzt den Inhaber über Reflection), `--kasse=<Gulden>`, `--antrag=steuer:<N>`, `bau:<Kennung>` bzw. `fest` (mehrere mit Komma), `--rathaus=<reiter>` (stadtkasse, rat, amt); `--auswahl=stadtbau:<Kennung>` wählt eine Baustelle der Stadt. Sie laufen vor den Hafen-Startoptionen, damit Tafeln, die ein Amt zeigen, es schon kennen. | 25.10.2026 |
| Klicktest | Vulkan auf der T400, neu importiert: Rathaus mit Kasse als Kämmerer (Posten) und ohne Amt (Summen), Tagesordnung als Bürgermeister (freier Antrag, dann 2 AP), Ratskammer mit Anträgen und als Gemeiner ohne Amt, Reiter „Amt“ als Hauptmann und Wärter, Gericht als Richter (ohne Verfahren), Markt als Marktmeister, Hafentafel „Ferne Städte“ als Zöllner, Auswahl einer Baustelle der Stadt. Keine SCRIPT ERROR. | 25.10.2026 |

### Sichtbare Ratssitzung (PR #202)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wann | Am Jahresende automatisch, wenn Anträge oder Wahlen anstehen: Die Partie hält an, die Kamera geht in den Ratssaal. Einstellung „Ratssitzung zeigen“: immer / nur wenn ich im Rat sitze oder betroffen bin / nie (dann nur das Ergebnis im Protokoll). Entschieden vom Nutzer. | 25.10.2026 |
| Ablauf | Punkt für Punkt in der Reihenfolge der Tagesordnung (Wahlen, Statut, Glaube, Pflaster, Steuer, Bau, Fest): Der Bürgermeister ruft auf, der Antragsteller begründet in einer Zeile, die Ratsherren stimmen nacheinander (Hand heben, kurze Begründung aus der Rechnung der KI). Sitzt der Spieler im Rat, stimmt er live an seiner Stelle (Ja/Nein/Enthaltung bzw. Kandidat; eine vorab gesetzte Stimme ist vorausgewählt). Ergebnis mit Zählung. Knöpfe „Weiter“, „Schneller“, „Überspringen“; Dauer etwa eine Minute. Entschieden vom Nutzer. | 25.10.2026 |
| Ratssaal | Neuer Innenraum des Rathauses im Stil der Werkstatt-Innenräume: langer Ratstisch mit Plätzen für alle Ratsherren, erhöhter Stuhl des Bürgermeisters, Schreiberpult, Stadtwappen, Wandbehang, Bleiglasfenster, Kerzenleuchter; Anker für Sitzplätze und Kamera. Die Ratsherren sind die vorhandenen Figuren (sitzend, Hand heben). Modellauftrag vom Nutzer freigegeben. | 25.10.2026 |
| Tafel (Umsetzung) | `RatssitzungAnzeige` unten in der Bildmitte (900 px breit, der Ratstisch bleibt darüber frei): links Punkt, Titel, worum es geht, die Rede des Antragstellers („Haus …: „Begründung““), die gerade fallende Stimme mit ganzer Begründung, das Ergebnis; rechts je Sitz eine Zeile Amt und Name, Stimme, Begründung (gekürzt, ganz im Tooltip), der eigene Sitz in Gold. Schritte je Punkt: Aufruf 2 s, Rede 3 s, je Stimme 1,2 s, Ergebnis 3,5 s; „Schneller“ schaltet 1×/2×/4×, „Weiter“ (auch Leertaste) beendet den Schritt, „Überspringen“ ruft `RatssitzungAbschliessen`. Reihenfolge der Punkte vom Kern (Anträge, dann Wahlen). Leere Zeilen nehmen keinen Platz weg. | 25.10.2026 |
| Eigene Stimme (Umsetzung) | Ist der Spieler an der Reihe und `Frei` (und `StimmeVerboten` leer), wartet die Tafel: eine Zeile „Eure Stimme als …“ mit Ja/Nein/Enthaltung bzw. den Kandidaten, die gesetzte Stimme gedrückt (Vorauswahl = vorab gesetzt). Ein Klick schickt `StatutStimme`, `StadtglaubeStimme`, `PflasterStimme`, `RatsantragStimme` bzw. `WahlStimme` und liest den Punkt neu; „Weiter“ gibt sie ab. Nach der letzten Stimme hält `RatssitzungWeiter` den Punkt ab, das Los zeigt der gezogene Kandidat. | 25.10.2026 |
| Halt und Hauptszene (Umsetzung) | `Hauptszene.Ratssitzung.cs`: `RatssitzungAnhalten` nach der Einstellung („betroffen“ = der Spieler stimmt in einem Punkt, hat etwas beantragt oder kandidiert). Steht die Partie vor der Sitzung, schließt die Hauptszene alle Tafeln und den Baumodus, geht in den Ratssaal und zeigt die Tafel; Raumleiste und Meldungen sind so lange aus, Tasten ruhen (Esc = Spielmenü, Leertaste = Weiter, F1 = Hilfe), die Sitzung wartet, solange Spielmenü, Einstellungen oder Hilfe offen sind. Den Jahresbericht, den der Kern nach dem letzten Punkt auslöst, zeigt sie erst nach dem Ergebnis, wenn die Tafel zu ist. | 25.10.2026 |
| Einstellung (Umsetzung) | Neuer Reiter **Spiel** in den Einstellungen mit „Ratssitzung zeigen“: Immer / Wenn ich im Rat sitze oder betroffen bin (empfohlen, Vorgabe) / Nie, gespeichert in `user://einstellungen.cfg` (Abschnitt „spiel“, `Fenster.Ratssitzung`). | 25.10.2026 |
| Speichern gesperrt (Umsetzung) | `Spielstaende.Speichern` prüft `SpeichernVerboten` vor dem Öffnen der Datei und gibt den Grund als Meldung zurück (Spielmenü zeigt ihn unter den Knöpfen, Autosave und `--speichern` ebenso). | 25.10.2026 |
| Letzte Sitzung (Umsetzung) | Im Rathaus, Reiter Rat, Knopf „Letzte Ratssitzung (Jahr) ansehen“, solange `LetzteRatssitzung` Punkte hat: dieselbe Tafel als Wiederholung im Ratssaal (ohne Stimmrecht, „Schließen“ statt „Überspringen“), die Partie steht so lange. Nach dem Laden gibt es keine (`LetzteRatssitzung` ist null) – dann der Hinweis auf das Protokoll im Bericht. | 25.10.2026 |
| Startoptionen | `--sitzungzeigen=<immer\|betroffen\|nie>` (nur dieser Start); `--sitzung=1` (ohne `--amt` ein Amt der untersten Stufe, Bewerbung eine Stufe höher – braucht `--aufsteigen=1 --vermoegen=30000` –, ohne `--antrag` wird ein Rivale Kämmerer und beantragt ein Fest; der Rivale bekommt dafür Aktionspunkte über Reflection) und `--sitzung=letzte` (spult ohne Halt durch und zeigt das Rathaus auf dem Reiter Rat mit dem Knopf); beide spulen bis zum Jahresende. | 25.10.2026 |
| Klicktest | Vulkan auf der T400, neu importiert, im Ratssaal aus dem Modell (vorher auch im alten Ratssaal aus Grundkörpern): Sitzung als Gefängniswärter mit Fest-Antrag eines Rivalen und eigener Wahl zum Marktmeister, Rede am Rednerplatz, Stimmen mit Hand und Kopfschütteln, eigene Stimme live auf Nein geändert, Ergebnis mit Protokoll, Wahlergebnis mit Gewähltem auf dem Stuhl, Überspringen, Einstellung „nie“ (keine Szene, gleich der Jahresbericht), Speichern im Spielmenü gesperrt, Wiederholung über den Knopf im Rathaus, Reiter „Spiel“ der Einstellungen. Keine SCRIPT ERROR, 769 Tests grün. | 25.10.2026 |
| Reihenfolge (Umsetzung) | Die Punkte kommen in der Reihenfolge des Kerns: erst die Anträge (Statut, Glaube, Pflaster, Steuer, Bau, Fest), dann die Wahlen (höchstes Amt zuerst) – so rechnet die Sitzung schon immer (Stichentscheid, Ansehen des Festes zählt bei der Wahl). Die Pflaster-Stimme gibt es nur live in der Sitzung. Entschieden vom Teamleiter. | 25.10.2026 |

## Entscheidungen (älter, verschoben am 09.11.2026)

### Danksagung (PR „Oberfläche: Danksagung mit allen Lizenzhinweisen“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort und Aufbau | Knopf „Danksagung“ im Hauptmenü (`DanksagungAnzeige`), rollbare Menütafel in fünf Gruppen: Spiel, Engine & Bibliotheken, Klänge, Bilder & Modelle, Schriften; zweiter Knopf „Lizenztexte der Engine“ (Texte von Godot selbst). Menütafel im bisherigen Stil, noch nicht im Buch-/Schriftrollenstil (der Umbau steht aus). | 31.10.2026 |
| Daten | `game/daten/danksagung.json` wird von `tools/assets/danksagung_bauen.py` aus `tools/assets/danksagung_quelle.json`, der Freesound-Tabelle in `game/assets/audio/umgebung/HERKUNFT.md` und dem Protokoll gebaut; `protokoll_pruefen.py` (CI) wird rot, wenn Fremdmaterial fehlt oder die Datei veraltet ist. Ablauf: `docs/assets/README.md`. | 31.10.2026 |
| Namensnennung | CC BY, MIT, OFL und Apache mit Werk, Urheber, Adresse und Lizenz einzeln; CC0 (Kenney, Quaternius, ambientCG, Freesound-Urheber) als freiwilliger Dank. Wortlaut „mit Unterstützung von Claude (Anthropic)“ ist ein Vorschlag, der Nutzer entscheidet. | 31.10.2026 |

### Waren-Knöpfe (PR #210)

| Thema | Entscheidung | Datum |
|---|---|---|
| Stil | Entscheidung des Nutzers nach Proben von Gemini: Waren-Icons als quadratische Knöpfe (Aufbau wie Befehlsknöpfe klassischer Strategiespiele, ohne Elemente eines bestimmten Spiels): Motiv groß, gemalter dunkler Hintergrund, schmaler Rahmen mit Licht oben links; Malstil des Motivs wie die Proben (kolorierter Holzschnitt mit Tusche-Umriss, Schraffur und Wasserfarbe). Ersetzt die Pixel-Icons; der Entwurf PR #113 (Python-Zeichenskript) wird geschlossen. | 26.10.2026 |
| Rahmen nach Stufe | Der Rahmen zeigt die Stufe, ab der eine Ware hergestellt wird: Holz = Rohstoff (ohne Stufe), Stein = Stufe 1, Silber = Stufe 2, Gold = Stufe 3. | 26.10.2026 |
| Hintergrund nach Beruf | Schmied Glutrot, Alchimist Smaragdgrün, Parfumeur Purpur, Prediger Nachtblau, Wirt Bernstein, Tischler Ockerbraun, Steinmetz Schiefergrau-blau, Rohstoffe Lehmbraun. | 26.10.2026 |
| Bau | Zusammengesetzt: Gemini (Antigravity, Bild-Subagent) malt vier leere Rahmen, acht Hintergründe und 63 Motive auf Weiß; ein Skript stellt die Motive frei und setzt Hintergrund, Motiv und Rahmen je Ware zu einem Knopf zusammen. Jedes Teil ist einzeln austauschbar. Grafiken mit Gemini erzeugt, im PR gekennzeichnet. Erst Rahmen, Hintergründe und 8 Motive zur Abnahme durch den Nutzer, dann der Rest. | 26.10.2026 |
| Umsetzung | Rahmen **7 %** der Kantenlänge (Fassung A), Motiv mit Lichthof (Mitte +35 %, Ecken −15 %), warmweißem Saum (60 %, bei hellem Motivrand bis 25 %) und Schlagschatten. Skript `tools/icons/knoepfe_bauen.gd` (Befehle `quellen`, `bauen`, `tafel`, Schalter `--rahmen=`, `--ohne-effekte`); `WarenIcons` zeigt 128 px linear mit Mipmaps. **Grafiken mit Gemini erzeugt** (Rahmen, Hintergründe, Motive; Modell gemini-3.1-flash-image über die API, 63 Motive). Neue Ware: Motiv erzeugen (kolorierter Holzschnitt auf Weiß), `quellen` ausführen oder als PNG in `tools/icons/quellen/motiv/<ware>.png` ablegen, dann `bauen`. | 26.10.2026 |
| Herkunft (Berichtigung, PR #239) | Belegt ist der Weg **über die API** mit `gemini-3.1-flash-image` (Zeile „Umsetzung“, PR #210); die Zeile „Bau“ nennt „Antigravity, Bild-Subagent“ – welcher Weg es war, ist offen. Die Motive der Einrichtungs-Icons in `tools/icons/quellen/motiv/einrichtung_*` sind **nicht** von Gemini, sondern von Qwen-Image (PR #224). Herkunft je Datei: `docs/assets/protokoll.csv`. | 29.10.2026 |

### Porträts (PR #211)

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | Entscheidungen des Nutzers nach Gemini-Proben: Porträts für alle Personen der Dynastien (Spieler, Familie, Erben, KI-Familien, Ratsherren); Arbeiter und Bürger später. Stil der Proben: kolorierter Holzschnitt mit Wasserfarbe, Brustbild, Dreiviertelansicht. Grafiken mit Gemini erzeugt (wie die Waren-Knöpfe). | 26.10.2026 |
| Aufbau | Person auf Weiß erzeugt, freigestellt und vor einen gemalten Hintergrund nach Standgruppe gesetzt (Gemeiner: Lehmwand, Bürger: Holzvertäfelung, Patrizier: Wandteppich, Adel – Edler, Freiherr, Reichsgraf: dunkles Gewölbe); kein Rahmen. So bewegt sich beim Atmen nur die Person. | 26.10.2026 |
| Vielfalt | Je Volk und Geschlecht 5 Gesichter; Altersstufen Kind, jung, mittel, alt (aus demselben Gesicht per Gemini-Bearbeitung); Kleidung schlicht (Gemeiner, Bürger) und vornehm (Patrizier, Adel), Wechsel beim Aufstieg; Haar- und Augenfarbe wählbar bzw. vererbt, umgefärbt im Spiel. Ein Bild mit geschlossenen Augen je Gesicht und Altersstufe für das Blinzeln. | 26.10.2026 |
| Leben im Bild | Blinzeln, leichtes Atmen, Kerzenlicht, kleines Nicken bei Gesprächen; keine Mimik. | 26.10.2026 |
| Spielstart | Eigene Seite im Startmenü: Volk, Geschlecht, 5 Gesichter zum Anklicken, Haar- und Augenfarbe, großes Porträt mit Vorschau. | 26.10.2026 |
| Orte | Familie und Wohnhaus (Familienbuch, Oberhaupt, Ehepartner, Kinder, Erbe), Rat und Ämter (Ratstafel, Sitzung, Antragsteller), Rivalen und Heirat (KI-Oberhäupter, Heiratskandidaten), kleines Porträt des eigenen Oberhaupts oben links. | 26.10.2026 |
| Vererbung | Kind bekommt eines der Gesichter von Vater oder Mutter (gleiches Geschlecht bevorzugt), Haar- und Augenfarbe von einem Elternteil mit kleiner Chance auf eine andere; Volk nach den bestehenden Regeln. KI-Familien gewürfelt. | 26.10.2026 |
| Vorgehen | In Etappen: erst Menschen komplett (≈ 120 Bilder) und Hintergründe, dazu ein Test zum Umfärben von Haar und Augen; Abnahme durch den Nutzer mit Kostenstand, dann die übrigen 5 Völker. Gesamt etwa 720 Bilder. | 26.10.2026 |
| Umsetzung Oberfläche | `PortraetAnzeige` (Control) mit `portraet.gdshader`: Hintergrund nach Standgruppe, Person freigestellt davor; Haar und Augen über Graustufen-Masken umgefärbt (Helligkeit des Bildes bleibt, nur der Ton wechselt; ohne Masken aus), Blinzeln im Augenband (alle 3–7 s, selten doppelt), Atmen ±0,6 % von unten, Nicken, Kerzenlicht (in der Grafikstufe Niedrig aus). Bilder werden beim Laden mit Mipmaps versehen, damit 64 px scharf bleiben. Fehlt ein Bild (andere Völker, Gesichter noch nicht geliefert), steht eine Silhouette vor dem Hintergrund. Orte: Seite „Euer Oberhaupt“ im Startmenü (vor den Einstellungen der Partie; Volk, Geschlecht und Vorname wanderten dorthin), Kopfzeile, Familie (Oberhaupt und Ehepartner 128 px, Kinder und Brautschau 64 px), Rat (Inhaber der Ämter), Ratssitzung (wer spricht, nickt bei Zustimmung), Bericht „Rivalen“. | 26.10.2026 |
| Blinzeln ohne Blitz (PR #216) | Ursache des Lichtblitzes: Der Shader multiplizierte sein Ergebnis mit `COLOR`, und das enthält beim Eintritt in `fragment()` schon das offene Bild – Iris und Lider des offenen Bildes schienen durch das „zu“-Bild (Wangen und Haar nahmen „alte Farbe“ an). Dazu: Haar, Brauen und Iris waren nur im offenen Bild umgefärbt, das Band lief über die ganze Breite, und die Bild-KI malt das „zu“-Bild mit leicht anderer Farbe und Schraffur. Jetzt: Der Shader merkt sich die Modulate-Farbe (`varying modulat`) und multipliziert mit dem Bild, das gerade gilt (offen/„zu“ überblendet); er färbt auch das „zu“-Bild mit denselben Masken um; überblendet wird nur in einer weichen Ellipse um jedes Auge (`PortraetAnzeige.Augenzonen` aus der Augenmaske), nicht im ganzen Band; die Iris-Umfärbung bleibt, bis das Lid sie überdeckt. Das Bauwerkzeug (`spiel`) gleicht jedes „zu“-Bild farblich an das offene an (Mittel und Streuung je Farbkanal im Augenband, Verstärkung höchstens ±10 %). `--blinzeln=<0–1>` hält ein halbes Blinzeln fest. | 27.10.2026 |
| Halbling-Haut (PR #216) | Wangen und Nasen waren zu rot und gesättigt: Das Bauwerkzeug dämpft beim Schritt `spiel` für Halblinge die Sättigung roter Hauttöne (Farbton um 355°, Sättigung über 0,26 um 85 % des Überschusses, nur Gesichtshöhe 25–65 % und helle Pixel; Kleidung, Schmuck und Haar bleiben). Gilt auch für neue Bilder. | 27.10.2026 |
| Haarmasken fehlen | `spiel` schreibt die Haarmasken von Elben, Halblingen und Zwerginnen nicht (Tabelle `KEINE_HAARMASKE`: angemalter Bart in der Maske), bis es neue gibt; dann Eintrag streichen. | 27.10.2026 |
| Herkunft (Berichtigung, PR #239) | Gemini lieferte nur die Proben und die erste Menschen-Fassung (37ecc8aa); **ausgeliefert** sind Personen und Masken aller Völker von der lokalen Bild-KI (ComfyUI mit Qwen-Image, ab c16f5c20). „Grafiken mit Gemini erzeugt“ und „per Gemini-Bearbeitung“ in den Zeilen oben gelten nur für diese Proben. Werkzeug der vier Hintergründe: nicht belegt. Herkunft je Datei: `docs/assets/protokoll.csv`. | 29.10.2026 |

### Lexikon (PR #214)

| Thema | Entscheidung | Datum |
|---|---|---|
| Vorbild | Das Lexikon in Crusader Kings 3, nur die Mechanik (Nutzer). Begriffe mit Verweisen untereinander, Suche, Live-Zahlen. | 27.10.2026 |
| Daten | `game/daten/lexikon.json`: Liste aus Kennung, Titel, Gruppe, Text (etwa 160 Begriffe in zehn Gruppen, Erstfüllung aus dem Spielbuch). Verweise `[[kennung]]` oder `[[kennung\|Anzeigetext]]`, Zahlen `{wert:name}`. Feste Zahlen nur, wo sie nicht änderbar sind; sonst Platzhalter. | 27.10.2026 |
| Platzhalter | `Lexikon.Werte`: Name → Abfrage der Wirtschaftsdaten (Steuersatz aus `Stadtwirtschaft.Kasse`, sonst `Wirtschaftsdaten`). Ohne Partie (Hauptmenü) lädt das Lexikon `wirtschaft.json` selbst. Ein neuer Platzhalter ist eine Zeile in `Lexikon.WerteBauen`. | 27.10.2026 |
| Prüfung | `--lexikon-pruefen=1` (Godot ohne Fenster): Kennungen eindeutig und klein, jeder Verweis zeigt auf eine Kennung, jeder Platzhalter ist bekannt und hat in `wirtschaft.json` einen Wert, keine falschen Klammern. Rückgabewert 0/1. Wer Einträge ergänzt, ruft die Prüfung auf. | 27.10.2026 |
| Tafel | Fenster in der Bildmitte (wie Hilfe und Markt), Taste L (frei, geprüft) und Knopf „Lexikon“ vor „Menü“ in der Betriebsleiste; Esc schließt (nach der Hilfe, vor den Tafeln). Links Suche und `Tree` nach Gruppen (ohne Suchtext), rechts Eintrag als `RichTextLabel` mit goldenen Verweisen, „Erwähnt in:“ als automatische Rückverweise, „Zurück“ über einen Verlauf. Die Zeit läuft weiter. | 27.10.2026 |
| Tooltips | `Lexikon.Finde(kennung)` gibt `(Titel, Text)` als Klartext (Zahlen eingesetzt, Verweise als Wörter) oder null; `Lexikon.Oeffnen(kennung)` öffnet die Tafel. Der Teamleiter verdrahtet beides mit den Tooltips des Fensters (`BegriffSuchen`, `LexikonOeffnen`). | 27.10.2026 |

### Interface: Tooltips festheften, Verweise, Fenster (PR #214)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tooltips festheften | Füllkreis oben rechts im Tooltip; nach der Zeit aus den Einstellungen (Grundwert 1,5 s, 0,5–5 s, oder „nur mit Taste“) wird er ein festes, verschiebbares Fenster mit ✕; T oder mittlere Maustaste heftet sofort fest. Der Kreis zählt, solange die Maus auf dem Tooltip oder seiner Quelle ruht. Vorbild Crusader Kings 3, nur die Mechanik. | 27.10.2026 |
| Wie ohne Umbau der ~170 Stellen | Der eingebaute Tooltip ist in `project.godot` ausgeschaltet; der Autoload `Tooltips` liest den Text über `GuiGetHoveredControl()`/`GetTooltip()` und zeigt ihn selbst. Neue `TooltipText`-Stellen gehen ohne Zutun. | 27.10.2026 |
| Verweise | `[[kennung]]` oder `[[kennung\|Anzeigetext]]` im Tooltip-Text; nur mit Treffer von `Tooltips.BegriffSuchen` (vom Lexikon gesetzt) unterstrichen, sonst einfacher Text. Darüberfahren öffnet den Begriff (ab PR Interface-Feinschliff: 0,2 s, auch in festen Tooltips), Klick heftet ihn fest; beliebig tief. Im festen Tooltip eines Begriffs: Knopf „Im Lexikon“ (`Tooltips.LexikonOeffnen`). | 27.10.2026 |
| Fenster | Alle Tafeln mit `Fensterrahmen` verschiebbar (oberer Rand), ✕, Lage gemerkt (geklemmt in den sichtbaren Bereich), Klick = nach vorn. Esc schließt das oberste, X alle. Nur ziehbar, ohne ✕ und Esc: Bautafel und Bau-Rückfrage (haben ihre eigenen Schritte). Starr: Spielmenü, Einstellungen, Hilfe, Jahresrechnung, Ratssitzung, Kartenwerkstatt. | 27.10.2026 |
| Mehrere offen | Neuer Knopf „Festhalten“ (Nadel) bei Rat, Familie, Gericht, Hinterzimmer, Markt, Wohnhaus, Bericht, Hafen: Das Fenster bleibt, wenn eine andere Tafel „alles andere schließt“. Vor der Ratssitzung werden auch festgehaltene geschlossen. | 27.10.2026 |
| Eigene ×-Knöpfe | Bericht, Hafen und Wohnhaus hatten ein eigenes ×; sie sind durch das ✕ des Rahmens ersetzt (Wohnhaus ruft weiter `Geschlossen`). | 27.10.2026 |
| Automatische Verweise | Die vorhandenen Tooltips haben keine `[[…]]`: Der Haken `Tooltips.VerweiseErgaenzen` (von der Hauptszene auf `Lexikon.VerweiseEinsetzen` gesetzt) macht beim Aufbau des Tooltips aus dem ersten Vorkommen jedes Lexikon-Titels einen Verweis (ganzes Wort, Schreibung wie im Titel, Endungen -s/-n/-en/-e/-es, dazu das optionale Feld `auch` in `lexikon.json`; längere Titel zuerst, höchstens 6, nie in vorhandenem `[[…]]`, nie der Begriff in seinem eigenen Tooltip). Prüfung: Startoption `--verweistest=1` schreibt drei Beispielsätze mit Ergebnis ins Log. | 27.10.2026 |

### Interface-Feinschliff (PR #217)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auswahl an der Maus | Ein Klick auf ein Gebäude setzt die Auswahl-Tafel wie einen Tooltip unten rechts neben den Zeiger (Abstand 14/22 Pixel, am rechten bzw. unteren Rand links bzw. über den Zeiger, `Tooltips.Lage`). Sie bleibt verschiebbar und schließbar; gezogen bleibt sie dort bis zur nächsten Auswahl. Gemerkte Lage gilt für sie nicht mehr (`Fensterrahmen.LageMerken = false`). Öffnet sie ohne Klick in die Welt (Taste, Leiste, Kopfzeile), steht sie wie bisher rechts unter der Kopfzeile. Technik: `Fensterrahmen.PlatzSetzen(Func<Größe, Sichtbar, Ecke>)`. | 27.10.2026 |
| Verweise per Hover | Ursache des Klickzwangs in festen Tooltips: Der Verweis-Zweig in `Tooltips._Process` stand hinter `if (t.Fest) continue;`. Jetzt öffnet das Darüberfahren (0,2 s) den Begriff, auch in festen Tooltips, direkt neben der Maus; ein Klick heftet weiter sofort fest. Der neue Tooltip steht neben der Maus, aber nie über dem Eltern-Tooltip (sonst rechts oder links daneben, zuletzt darunter; `LageNebenEltern`). Er bleibt, solange die Maus auf dem Verweis oder in ihm ist (0,4 s Gnadenzeit), füllt seinen Kreis und wird nach der eingestellten Zeit fest. | 27.10.2026 |
| Tooltips überall (Start) | Ursache fehlender Tooltips: Beschriftungen (`Label`) und Bilder haben `MouseFilter = Ignore` und fangen keine Maus. `Hauptmenue.Text` setzt jetzt `Pass` (alle bisher wirkungslosen Label-Tooltips gehen damit). `InnenTafel.Tipp`, `ZeileTipp` und `WarenTipp` (Marktpreis, Lager, Zeit, Zutaten samt Kosten, Ertrag je Stück aus Marktpreis minus Zutaten) hängen Tooltips an Zeilen und Spaltenköpfe von Produktion, Lager, Personal, Einrichtung; ebenso Karren, Personal und Förderung im Bedienfeld, Zustand und Angaben der Kurzübersicht, Uhrzeit und Tempoknöpfe oben. Auch Bericht, Jahresbericht, Rat, Hafen, Gericht, Gauner, Verkauf, Bau, Weg, Rathaus, Wachplan, Familie und Wohnhaus haben nun Tooltips auf Köpfen und Zeilen. Nicht lesbar aus dem Kern und deshalb weggelassen: Lohn je Arbeiter im Jahr (nur Grundlohn), Gewinn je Stück nach Lohn. | 27.10.2026 |

### Fehler und Kleinkram (PR #219)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kennung umbenennen | Die Eigenschaften-Tafel der Kartenwerkstatt hat ein Textfeld für die Kennung eines Gebäudes (nutzt `Kartenentwurf.KennungSetzen`, ein Rückgängig-Schritt). Fehler des Kerns (vergeben, ungültige Zeichen, leer) erscheinen rot unter dem Raster, das Feld springt zurück. Die Felder der Tafel lesen die Kennung jetzt beim Auslösen aus dem Gebäude, nicht mehr aus einer beim Bau der Tafel gemerkten Kopie (sonst hätte „Drehung“ nach dem Umbenennen die alte Kennung benutzt). Klicktest Probestadt, Marktplatz1 → Platz_Neu und „Bad_Zeichen!“ (Bilder im Notizordner `klein-spiel/k2`). | 27.10.2026 |
| Hinweis Personalbuch | Schon erledigt mit dem Umbau der Betriebsleiste: `BetriebsUebersicht.Zustand` nennt für Umlandbetriebe „stellt unter „…“ Arbeitskräfte ein“. Kein weiterer Text mit „Personalbuch“ gilt für Umland. | 27.10.2026 |
| Tooltips Lohn und Gewinn | Der Waren-Tooltip (`InnenTafel.WarenTipp`, Produktions- und Lagertafel) nennt für selbst hergestellte Waren einer Werkstatt „Gewinn je Stück“ aus `Kalkulation.GewinnJeStueck` mit Aufschlüsselung Preis − Steuer − Zutaten − Lohn − Unterhalt (ohne Personal mit einem Gesellen gerechnet, steht dabei); die Zeile „Ertrag (Preis minus Zutaten)“ bleibt nur für Waren, die der Betrieb nicht herstellt. Der Arbeiter-Tooltip im Personalbuch nennt den Lohn im Jahr (`Betrieb.LohnJeArbeiter`). Klicktest Gießerei (Bilder `klein-spiel/k4`, `k6`). | 27.10.2026 |
| Ratsherren-Porträts | `PortraetAnzeige.ZeigenRatsherr` nimmt Geschlecht und Aussehen aus `Ratsherr.Geschlecht` und `Ratsherr.Aussehen` (Daten, Datenversion 58); nur die Altersstufe leitet die Oberfläche weiter aus dem Namen ab. Die Aufschlüsselung des Gewinns im Waren-Tooltip steht in drei Zeilen. | 27.10.2026 |

### Talentbaum der Einrichtung (PR #224)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufbau | Einrichtung von Betrieben und Wohnhaus als Talentbaum (Vorbild WoW, nur Mechanik): 3 Spalten (Betrieb: Werkstatt / Lager & Handel / Schutz & Personal; Wohnhaus: Haushalt / Ansehen / Schutz) × 3 Reihen = Gebäudestufen; gesperrte Reihen grau, Linien zeigen Voraussetzungen; Icons im Holzschnitt-Stil der Waren-Knöpfe, Rahmen nach Zustand (gekauft, kaufbar, gesperrt); Tooltip mit Wirkung, Preis, Voraussetzung, Amortisation (festheftbar, Lexikon-Verweise). Öffnet über „Einrichtung“ außen und innen. Bezahlt mit Gulden. Entscheidung des Nutzers. | 28.10.2026 |
| Personal | Personalbuch zeigt Stufe, Erfahrung bis zur nächsten Stufe, Lohn, Porträt und Namen; Knopf „Befördern“ (mit Brief-Kosten), beim Vorarbeiter Wahl aus drei Eigenschaften als Karten. Entscheidung des Nutzers. | 28.10.2026 |
| Umsetzung Talentbaum | `TalentbaumAnsicht` (gemeinsam): 3 × 3 Zellen mit Stücken, Rahmen nach Zustand (gekauft grün, kaufbar golden, gerade nicht möglich blass golden, gesperrt grau), Linien Voraussetzung → Stück hinter Knöpfen und Beschriftungen, Tooltip aus `Tipp` (Wirkung, Preis, Stufe, Voraussetzung, Amortisation, Sperrgrund). `EinrichtenAnzeige` (Betrieb, innen an der Werkzeugwand und außen über „Einrichtung“ in der Kurzübersicht) und `WohnhausBaumAnzeige` (Knopf „Einrichtung …“ in der Wohnhaus-Tafel) ersetzen die Einrichtungsliste. Icons: `einrichtung_<kennung>.png` in `assets/oberflaeche/icons/`, sonst ein ähnliches Waren-Icon (Tabelle `Ersatz`), sonst der Anfangsbuchstabe; Bildbeschreibungen für die Bild-KI liegen im Notizordner des Teamleiters. | 28.10.2026 |
| Umsetzung Personal | `PersonalAnzeige` zeigt je Arbeiter Porträt (`PortraetAnzeige`, Altersstufe aus Menschenjahren), Name, Stufe, Erfahrungsbalken (Stunden und Jahre bis zur nächsten Stufe), Lohn und Eigenschaft; „Befördern → Stufe“ mit Briefkosten im Tooltip; nach der Beförderung zum Vorarbeiter drei Eigenschaftskarten (`EigenschaftWaehlen`). Einstellen bietet nur den Anfänger. Die Innenräume färben Figuren nach Anfänger / Mittelstufe / Vorarbeiter (`Stadtansicht.IstAnfaenger`, `IstVorarbeiter`). | 28.10.2026 |
| Herkunft der Icons (PR #239) | Motive von der lokalen Bild-KI (ComfyUI mit Qwen-Image und Qwen-Image-Edit), Rahmen und Hintergründe die Gemini-Teile aus PR #210. Die Bildbeschreibungen liegen jetzt in `docs/assets/prompts/einrichtung_icons.md`, Herkunft je Datei in `docs/assets/protokoll.csv`. | 29.10.2026 |

### Charakterfenster (PR #227)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fenster | Ein Klick auf jedes Porträt (Familienbuch, Rat, KI-Häuser, Vorarbeiter) öffnet ein Charakterfenster wie in CK3: großes Porträt, Talente, Charakterzüge als Icons mit Tooltip, Familie; später die Meinung zu einem mit Gründen (PR 2) und der Stammbaum. Entscheidung des Nutzers. | 28.10.2026 |
| Icons | (Abgelöst durch „Stil der Zug-Icons“.) Runde Medaillons im Holzschnitt-Stil, Motiv per lokaler Bild-KI wie die Einrichtungs-Icons, Rahmen nach Art: Persönlichkeit Bronze, angeboren Silber, erworben Eisen; Abnahme an 6 Proben durch den Nutzer. Entscheidung des Nutzers. | 28.10.2026 |
| Umsetzung Fenster | `CharakterAnzeige`: frei ziehbares, festhaltbares Fenster (Standardplatz rechts, 780 px breit); links großes Porträt, rechts Name, Volk, Alter, Rolle, Stand, Amt, Glaube, Krankheit und die fünf Talente; darunter Charakterzüge in drei Gruppen, unten die Familie (Eltern, Ehepartner, Kinder) als kleine Porträts mit „‹ Zurück“. Ratsherren: ohne Talente und Familie, mit Bestechlichkeit. Kinder zeigen „Die Persönlichkeit entwickelt sich erst mit der Volljährigkeit“. Öffnen über zwei Haken in `PortraetAnzeige` (`PersonOeffnen`, `RatsherrOeffnen`): jedes Porträt, das mit `Zeigen(Familienbuch, Person)` oder `ZeigenRatsherr` gefüllt wird, ist klickbar (Familie, Erbfolge, Brautschau, Rat, Kopfzeile, Rivalen im Bericht); Porträts mit Volk-Angaben (Hauptmenü, Personalbuch der Vorarbeiter) nicht. | 28.10.2026 |
| Umsetzung Talente | Sechs Sterne je Talent, selbst gezeichnet: golden = Anlage, grün = Zugbonus, rot = Abzug durch Zug oder Krankheit; dahinter die Zahl mit Unterschied („4 (+1½)“); Tooltip: „Anlage 3, Gierig +1, Husten −1“ mit Lexikon-Verweisen. | 28.10.2026 |
| Umsetzung Züge | Runde Medaillons (64 px) aus `res://assets/oberflaeche/zuege/<kennung>.png` (kleingeschrieben, 128 px, Rahmen eingemalt); ohne Bild ein gezeichneter Ring nach Art mit Anfangsbuchstaben. Tooltip: Name (Art), Beschreibung, Wirkung, Gegenteil, Verweis auf das Lexikon. Lexikon-Eintrag „Charakterzüge“ (Gruppe Haus und Familie) mit dem neuen Platzhalter `{wert:zuege_liste}`. | 28.10.2026 |
| Stil der Zug-Icons | **Ausnahme vom Holzschnitt** nur für die Zug-Icons: kräftig gemalt mit dunklem Umriss und farbigem Leuchten je Zug (Farbe nach Zug, Rahmen nach Art). Motive als Stichpunkte vom Teamleiter, Bilder vom Nutzer mit Gemini erzeugt (Pilger und Gelehrt mit ChatGPT), Teamleiter schneidet sie rund aus; den geschmiedeten Ring rechnet seit PR #230 ein Skript dazu. Klug ist eine Eule auf einem Buch, Hochmütig ein stolzer Edelmann. Ein LoRA-Training war geplant und ist verworfen. Entscheidung des Nutzers. | 28.10.2026 |

### Ränder der Zug-Medaillons (PR #230)

| Thema | Entscheidung | Datum |
|---|---|---|
| Form und Rand | Rund bleiben, aber ein dünner, schlichter Ring nach dem Vorbild der Warcraft-3-Knöpfe (nur die Machart): 4 px bei 64 px, abgeschrägt mit Lichtkante oben links und Schatten unten rechts, ohne Ornament und Nieten. Das Spiel zeichnet den Ring selbst (`ZugIcon`), die Bilder sind ohne Rahmen. Entscheidung des Nutzers. | 28.10.2026 |
| Farben | Persönlichkeit **Kupfer** (rötlich), angeboren **Gold** (statt Silber), erworben **Eisen** – drei klar getrennte Töne. Entscheidung des Nutzers. | 28.10.2026 |
| Machart (ersetzt „schlicht“) | Der schlichte Ring war dem Nutzer zu wenig: Der Ring ist jetzt **geschmiedet** – gewölbtes Profil mit Glanz und Spiegelung (oben hell, unten dunkel), Hammerschlag-Dellen, Schleifspuren und 2–3 **Kerben von Schwert- oder Axthieben** mit blank geschlagener Kante, je Zug an anderer Stelle (aus der Kennung gewürfelt), Licht immer oben links. Gerechnet vom Skript `tools/zugmedaillons/schmiede.gd` (256 px, gespeichert 128 px) und ins Bild gebacken; der gezeichnete WC3-Ring bleibt nur für Züge ohne Bild. Entscheidung des Nutzers. | 28.10.2026 |

### Kartenwahl und Entwickler-Option (PR #229)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kartenwahl | „Neue Partie“ beginnt mit der Seite „Stadt wählen“ (Kacheln mit Vorschaubild, Name, Kurztext, Kennzahlen), danach „Euer Oberhaupt“. Die letzte Wahl ist vorgewählt (`user://einstellungen.cfg`). Die Partie startet über `Stadtkarten.Gewaehlt`, denselben Weg wie `--karte=`. Entscheidung des Nutzers. | 28.10.2026 |
| Welche Karten | Karten mit Kennzeichen `spielbar` in der Kartendatei (heute Probestadt; Köln, wenn fertig) und selbst gebaute aus `user://karten/`, soweit der Haken „In der Kartenwahl anbieten“ (Reiter „Karte“ der Werkstatt) gesetzt ist – eine neue Werkstattkarte hat ihn von Anfang an. Greybox, Köln und Messstadt nur im Entwickler-Modus („Testkarte“). | 28.10.2026 |
| Entwickler-Option | Haken „Entwickler-Optionen“ unten rechts im Hauptmenü (`Entwickler.Aktiv`, gemerkt), zentrale Stelle für spätere Entwickler-Einstellungen (Debugging …); heute nur die Kartenliste. | 28.10.2026 |
| Vorschaubilder | Einmal aus dem Spiel mit Vulkan gerendert (`tools/kartenbilder/kartenbilder.sh`, ganze Karte, Mittag, Sommer) nach `assets/oberflaeche/karten/`. Selbst gebaute Karten zeigen einen Platzhalter mit dem Namen (einfachste saubere Lösung). | 28.10.2026 |

### Meinungen und Aktivitäten (PR #231)

| Thema | Entscheidung | Datum |
|---|---|---|
| Meinung im Charakterfenster | Bei jeder wichtigen Person außer dem eigenen Oberhaupt eine Zeile „Meinung über Euch“: Balken (−100 rot, 0 Mitte, +100 grün), Zahl in Farbe (grün ab +5, rot ab −5, sonst grau), Tooltip mit allen Gründen, feste zuerst, die aus Taten unter „verblassen jedes Jahr“. Heiratskandidaten und das eigene Oberhaupt zeigen nichts. | 28.10.2026 |
| Aktivitäten | Knopf „Aktivitäten“ (nur bei wichtigen Personen und `Meinungswesen.IstAktiv`) schaltet das Fenster auf die Liste um: Name, AP und Gulden, Gefahr mit Unglück, Wirkung und Mittel, Hinweis zu Zügen, Sperrgrund rot und ausgegraut. Geschenk mit wählbarem Betrag. Ergebnis als Meldung oben in der Liste und im Protokoll; Fenster baut sich neu auf. | 28.10.2026 |
| Rats-Tafel | Spalte „Eure Gunst“ heißt „Meinung“ (Zahl, Farbe, Gründe-Tooltip aus `MeinungsHilfe`); Tooltip am Knopf „Beschenken“ nennt `GunstJeGulden(r, konto)`; Texte mit „Gunst“ sprechen jetzt von Meinung. Lexikon: neue Einträge „Meinung“ und „Aktivitäten“, „Gunst“ verweist darauf. | 28.10.2026 |

### Wege-Modus im Baumenü (PR #242)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wege nur im Baumenü | Außerhalb des Baumenüs lassen sich Wege nicht mehr anklicken (kein Wegtreffer, kein Tooltip); Klicks gehen wie sonst an Gebäude und Boden. Entscheidung des Nutzers. | 29.10.2026 |
| Umschalter | Im Baumenü (`BauAnzeige`) oben „Gebäude \| Wege (G)“. Auf „Wege“ leuchten alle Wege nach Belag (Trampelpfad dunkelbraun, Fahrweg ocker, Kies grau-blau, Pflaster hell, Baustelle orange), der Weg unter der Maus heller; die Bauzonen sind dann aus, die Tafel zeigt die Farblegende. Verlassen des Baumenüs (Esc, B, Schließen) beendet den Modus. Entscheidung des Nutzers. | 29.10.2026 |
| Taste | **G** (W ist die Kamera): öffnet das Baumenü im Wege-Modus bzw. schaltet zwischen Gebäude und Wege um. Teamentscheidung, weil W belegt ist. | 29.10.2026 |
| Tooltip | Am Zeiger: Wegname, Belag (mit „wird gebaut“), nächste Stufe (Kies, dann Pflaster) mit Länge, Kosten und Bauzeit des 50-m-Abschnitts um die Maus (`Wegebau.Vorschau`, derselbe Abschnitt, den die Wegtafel vorwählt, `WegAnzeige.Vorwahl`), Sperrgrund, „Klick: Wegtafel“. Kein Kern-Eingriff nötig. Eigenes kleines Feld statt des Tooltip-Systems (das hängt an Steuerelementen, hier ist es die 3D-Welt). | 29.10.2026 |
| Wegtafel | Öffnet bei Klick links neben der Bautafel (`WegAnzeige.Oeffnen(…, versatz)`), Ausbau, Kosten und Bauzeit wie bisher. Esc schließt zuerst die Wegtafel, dann das Baumenü. | 29.10.2026 |

### Handbuch-Stil Steuerung (PR #245)

| Thema | Entscheidung | Datum |
|---|---|---|
| Pilot | Nur das Kapitel „Steuerung“ im Spielbuch wird zum Handbuch-Kapitel (Entscheidung des Nutzers); gefällt der Stil, folgen die anderen zwölf Kapitel. | 29.10.2026 |
| Stil | Kurze Abschnitte wie in Handbüchern klassischer Aufbauspiele (Erste Schritte, Bildschirm, Kamera, Gebäude, Bauen mit Wege-Modus, Fenster und Tooltips, Tastenübersicht, Einstellungen), Du-Form, Hinweisblöcke `> [!TIP]` und `> [!NOTE]`. PR-Nummern und Entwicklerhinweise stehen nicht im Spielerteil; der Godot-Editor-Hinweis und das Testtempo (16×/32×) stehen in `docs/ENTWICKLUNG.md`, das Testtempo außerdem als kleine Fußnote im Kapitel. | 29.10.2026 |
| Bilder | Echte Bildschirmfotos aus dem Spiel (Vulkan, Tag, klares Wetter, Miniatur-Unschärfe aus) mit nummerierten Markierungen (Gold auf Dunkelbraun, Schrift des Spiels) und einer Legende als Tabelle darunter; `.webp`, 1280 px breit, unter `docs/bilder/handbuch/`. Vier Bilder: Bildschirm, Bauen, Wege-Modus, Tooltip (Ausschnitt). | 29.10.2026 |
| Werkzeug | `tools/handbuch/`: `aufnehmen.sh` (Rohbilder mit dem Klicktest), `beschriften.sh` mit `beschriften.gd` (Godot unter Xvfb setzt Rahmen und Nummern nach `bilder.json`, schreibt `.webp`). Die Bilder lassen sich nach einer Änderung der Oberfläche neu erzeugen. | 29.10.2026 |
| Protokoll | Bilder unter `docs/` sind nicht protokollpflichtig (Prüfskript prüft nur `game/assets/` und die KI-Quellen unter `tools/`). Es sind Bildschirmfotos des Spiels, nicht KI-erzeugt. | 29.10.2026 |
| Berichtigungen | Gegen den Code geprüft: Die Einstellungen haben **sechs** Reiter (nicht fünf: dazu „Spiel“); ein Klick auf das Porträt in der Kopfzeile öffnet das Wohnhaus, nicht das Charakterfenster; neu aufgenommen: Wege-Modus (G), X (alle Fenster zu), Rechtsklick im Gebäude, Rahmenwahl und Randschwenken drinnen, Rechtsziehen im Baumodus, Charakterfenster und Aktivitäten, Esc-Reihenfolge. | 29.10.2026 |

### Befehle nur über den Boten (Mehrspieler M2, PR #251)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | **Befehle nur über den Boten:** Keine Datei in `game/scripts/` ruft `Stadtwirtschaft.Ausfuehren` auf (Kontrolle: `git grep "\.Ausfuehren(" game/scripts` findet nichts). Eine Tafel schickt ihren Befehl mit `UiHilfe.Befehlen(simulation, spieler, befehl, this, ergebnis => { … })`; alles, was vom Ergebnis abhängt (Meldung, Neuaufbau, Schließen, „Beauftragt“), steht im Rückruf, nicht dahinter. Der Rückruf läuft nur, wenn der Besitzer (die Tafel, bei Klassen ohne Knoten ihr Wurzelknoten) noch gültig ist (`IsInstanceValid`) – im Mehrspieler wirkt der Befehl erst im Ziel-Tick, und die Tafel kann bis dahin zu sein. `UiHilfe.MeldungText` macht die übliche Meldung („✗ …“ bei Misserfolg). Neue Tafeln übernehmen das Muster in ihrer `Befehlen`-Methode. | 29.10.2026 |
| Klicktest-Startoptionen | Brauchen sie das Ergebnis gleich (Schleifen, die bei Misserfolg abbrechen, Aufbau vor `--spulen`), nehmen sie `_simulation.Bote.SofortAusfuehren`; sonst `Bote.Einreihen` mit Rückruf (Meldung im Protokoll). Im Mehrspieler werfen die Sofort-Stellen – sie sind nur Testwerkzeug. | 29.10.2026 |
| Einzelspiel | Verzögerung 0: Verhalten wie vorher. Klicktest (Vulkan, probestadt/greybox): Marktauftrag, Neubau mit Baurückfrage, Wegausbau, Geschenk im Rat, Werben in der Familie, Wohnhaus-Einrichtung, Schiffsauftrag in der Hafentafel und Geschenk im Charakterfenster – Gulden sinken, Meldung steht, Tafel baut sich neu auf bzw. schließt, kein SCRIPT ERROR. | 29.10.2026 |

### Lesbarkeit und mittige Fenster (PR #250)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fenster mittig | Jedes Fenster öffnet immer in der Bildschirmmitte (senkrecht zwischen Zeitstrahl und Betriebsleiste), auch nach dem Verschieben; Verschieben bei offenem Fenster bleibt möglich. **„Fensterlage merken“ (PR #214) entfällt** (Entscheidung des Nutzers); festgehaltene Fenster, die zugleich offen sind, sind um 28 px je Fenster versetzt. Ausnahmen (`Mittig = false`): Auswahl (am Mauszeiger, im Raum rechts), Bau- und Wegtafel (rechts, die Karte bleibt frei). | 29.10.2026 |
| Schrift | Mindestgröße 14 px zentral in `Schriften` (Labels erhalten dazu weiter den Zuschlag von 1); Zeitstrahl-Namen 14 px (Band 20 px, `KopfHoehe` 140). Gleich breite Ziffern waren schon an (`tnum`). | 29.10.2026 |
| Kontrast | Gemessen: die Grautöne (0,60–0,75) erreichen auf dem Tafelgrund 5,9–9,2 : 1; das blasse Aussehen kam von der Größe. `Schriften.LesbareFarbe` sichert 4,5 : 1 für Label-Farben ab. Gesperrte Knöpfe: Schrift 0,62/0,58/0,52. | 29.10.2026 |
| Knöpfe und Schalter | `Oberflaechenstil` im Standard-Thema: Fläche, Rand, Hover, gedrückt und gesperrt; Schalter und Häkchen als gezeichnete Bilder. Die Holzbalken, Bücher und Schriftrollen (spätere Schritte) lösen es ab. | 29.10.2026 |
| Tabellen | `Streifenraster`: jede zweite Zeile hinterlegt, Zeilenabstand 10 px (Produktion, Lager, Rat; Markt und Personal sind Kacheln bzw. Karten ohne Tabelle). | 29.10.2026 |
| Kleine Fehler | F4 Rat: Der Rollbereich lässt Zeitstrahl und Betriebsleiste frei. F7: Marke über dem Band. F5 und F8: Beschriftungen im Raum (siehe Bericht). | 29.10.2026 |

### Entwicklerfenster (PR #254)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Wunsch des Nutzers: ein Entwickler- bzw. Cheat-Fenster wie ein Trainer. Es gibt es nur mit dem Haken „Entwickler-Optionen“ (`Entwickler.Aktiv`); ohne Haken fehlen Fenster, Taste F12 und Knopf. Der Kern liefert Befehle, Sperre und Abfragen (`kern.md`, „Entwicklerfenster, Kern“). | 29.10.2026 |
| Fenster | `EntwicklerAnzeige.cs` (Gerüst, Reiter Haus und Zeit, Familie und Ereignisse, Wirtschaft) und `EntwicklerAnzeige.Darstellung.cs` (Wetter und Darstellung, Messwerte): mittiges Fenster wie das Lexikon (`Hauptmenue.Tafel`, `Fensterrahmen`, festhaltbar, Esc schließt es), unten immer die Meldung des letzten Eingriffs (grün, bei Ablehnung rot mit ✗), oben eine Stand-Zeile (Gulden, Stand, AP, Ansehen, Zeit, Sperre, Kennzeichen). Oben rechts wählt „Haus“ das Haus für die Hausbefehle (Standard: das eigene). Verbunden wird es in `Hauptszene.Entwickler.cs`. | 29.10.2026 |
| Befehle | Alles, was die Partie ändert, geht als `EntwicklerBefehl` über `UiHilfe.Befehlen` (Boten-Regel aus M2); die Meldung des Kerns steht im Fenster. Auswahllisten (Haus, Stand, Person, Krankheit, Charakterzug, Heiratskandidat, Betrieb, Ware, Meinung von) füllt `Auffrischen` zweimal je Sekunde aus dem Zustand und behält die Wahl, solange es den Eintrag gibt. „Sterben lassen“ braucht zwei Klicks (drei Sekunden), alles andere wirkt gleich. | 29.10.2026 |
| Zeit | Vorspulen um N Minuten, Stunden oder Jahren, bis zur Uhrzeit, bis Jahresende, bis Ratssitzung über `Simulation.Vorspulen…` (kein Befehl, rechnet im Bild, das Fenster hängt dabei kurz). Dazu Tempoknöpfe 1× bis 64×: **64× ist gefahrlos** – der Taktgeber gibt dabei etwa 80 Ticks je Sekunde aus (höchstens 240 je Bild, `MaxTicksProAufruf`), `Tempo` nimmt jeden Wert über 0, ein Spielstand nimmt es mit; im Klicktest liefen bei 64× zwölf Spielstunden ohne Fehler durch. Die Tempoleiste oben bleibt bei den bekannten Stufen. | 29.10.2026 |
| Sperre und Kennzeichen | `Hauptszene.Entwickler.cs` setzt `Simulation.EntwicklerErlaubt = Entwickler.Aktiv` gleich nach dem Aufbau der Simulation – das gilt für Neubeginn, Laden und Probepartie, weil die Hauptszene für jede Partie neu entsteht. Ladeliste (Hauptmenü und Spielmenü): „[Entwicklerhilfe]“ hinter dem Titel mit Tooltip (`Speicherung.Kopf(json).MitEntwicklerhilfe`); Jahresbericht und Reiter „Jahresrechnung“ des Berichts: ein Satz „Diese Partie lief mit Entwicklerhilfe …“. Ein ⚙-Zeichen ging nicht: Die Schrift hat es nicht. | 29.10.2026 |
| Wetter und Darstellung | Reine Darstellung, nichts wird gespeichert: Wetter und Jahreszeit der Ansicht (auch „Automatisch“) und ein Blitz über `Stadtansicht.Entwickler.cs` – derselbe Weg wie `--wetter` und `--jahreszeit` (`_wetterVorgabe`), die Werte stehen sofort; Dunst und Unschärfe über `Fenster.DunstSetzen` und `UnschaerfeSetzen` mit `speichern: false` (die Einstellungen der Datei bleiben unberührt); Hilfsanzeigen Wegenetz (jetzt auch schaltbar, `--wegenetz=1` nutzt denselben Weg) und Bauzonen (`BauzonenHilfe`, neben dem Baumodus). Die Schalter gleichen sich zweimal je Sekunde mit dem Ist-Stand ab. Ohne Weg und darum weggelassen: ein eigener Nachtdunst (es gibt nur den Morgendunst mit Bodennebel). | 29.10.2026 |
| Messwerte | Aktualisieren sich zweimal je Sekunde: Bildrate, Bildzeit, Zeichenaufrufe, Objekte, Dreiecke (`RenderingServer.GetRenderingInfo`), Lichter im Bild (`Stadtansicht.LichterImBild` zählt alle sichtbaren `Light3D` im Baum, nur alle zwei Sekunden), Knoten, Speicher (Godot, .NET, Grafik, Texturen), Spielzeit und Tempo. Die Prüfsumme (`Zustandspruefsumme.Kurz`) rechnet nur auf Knopfdruck; der KI-Einblick (`KiEinblick.Alle`, Zeilen als Text) beim Öffnen des Reiters und auf Knopfdruck. | 29.10.2026 |
| Startoption | `--entwicklerfenster=1` (mit `--entwickler=1` oder dem Haken) öffnet das Fenster gleich, `=2` bis `=5` auf dem Reiter 2 bis 5. | 29.10.2026 |
| Klicktest | Vulkan (T400): Fenster mit jedem Reiter, Gulden geben (Kopfzeile 4.557 → 5.874 im Lauf, die Meldung im Fenster), Regen und Winter mit Wegenetz und Bauzonen, Bis Ratssitzung (Jahresbericht mit dem Satz zur Entwicklerhilfe, Spielstand mit dem Kennzeichen), Laden und F12 danach (Sperre offen, Gulden geben geht), 64×, Ladeliste mit „[Entwicklerhilfe]“. Kein SCRIPT ERROR. Nach dem Zusammenführen mit M1 und M2 (Integration, PR #254) noch einmal: Reiter 1, Gulden geben (+1.000), Wetter Regen, Messwerte mit Prüfsumme (b83e4195), Speichern und Ladeliste mit „[Entwicklerhilfe]“; ohne `--entwickler=1` kein Knopf und keine Reaktion auf F12. | 29.10.2026 |


### Einstellungen-Umbau (PR #262)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Wunsch des Nutzers: Das Fenster ist überladen. Sieben Reiter werden vier (Grafik, Ton, Spiel, Barrierefreiheit), Erklärtexte wandern in Tooltips, teure Optionen bekommen ein Zeichen, ausgeschaltete Schalter werden klar sichtbar, neu: Grafikschnittstelle Vulkan/DirectX 12. Werte und Speicherformat bleiben (alte `einstellungen.cfg` laden unverändert). | 29.10.2026 |
| Aufteilung | **Grafik:** Voreinstellung (mit „Automatisch wählen“ und Vollbild), dann je Gruppe die Hauptregler: Leistung (Bildrate, VSync, FSR 2.2), Bild (Kantenglättung, Schatten), Stimmung (Bloom). Der Knopf **Erweitert** zeigt den Rest in denselben Gruppen: Dynamische Auflösung, Renderauflösung, Natur-Dichte, Passanten, Sichtweite; Boden, Gras, Nachschärfen, Umgebungsverdeckung, indirektes Licht; Bloom-Stärke, Unschärfe, Wolkenschatten, Dunst, Wetter, Farbstimmung; Grafikschnittstelle (Windows). **Ton** wie vorher, jetzt eine Zeile je Bus. **Spiel:** Ratssitzung. **Barrierefreiheit:** Größe, Farbfilter, Tooltips festheften und neu **Fahnen bewegen** (zog von „Stimmung“ um; sein Text nennt schon die Bewegung als Grund). Nichts gestrichen. | 29.10.2026 |
| Erweitert gemerkt | `einstellungen.cfg`, Abschnitt `oberflaeche`, Schlüssel `grafik_erweitert` (Standard zu). `--reiter=GrafikErweitert` öffnet es nur für den Start; die alten Namen `Leistung`, `Bild`, `Stimmung` gehen weiter (= GrafikErweitert), `Voreinstellung` = Grafik. | 29.10.2026 |
| Tooltips | Jede Zeile hat ihren Tooltip an Beschriftung, Feld und Wert. Bei Auswahllisten nennt er alle Stufen, die gewählte mit „»“ und „(gewählt)“. **Reiner Text:** BBCode wie `[b]` zeigt der Tooltip wörtlich (im Klicktest gesehen und zurückgenommen). Die kurzen Zeilen unter Reglern, die sich mit dem Stand ändern (Messergebnis, Stand der dynamischen Auflösung, „FSR glättet selbst“, Grafikschnittstelle), bleiben im Fenster. | 29.10.2026 |
| Leistungszeichen | Eine Flamme (Glut, Hitze) im Holzschnitt-Stil, gezeichnet in `Oberflaechenstil.LeistungsSymbol()` (20×20, Umriss, Schraffur, Handfarbe 0,75 px versetzt), also kein Asset und kein Protokolleintrag. Ein vorhandenes Icon passte nicht (die Waren-Knöpfe sind Waren). Gesetzt bei: Dropdown-Einträgen MSAA 2×/4×/8×, Umgebungsverdeckung Hoch, Gras Sehr dicht, Morgendunst Hoch (Zeichen in der Liste und im geschlossenen Feld) und dem Schalter indirektes Licht. Nicht gesetzt, wo der Text „kostet etwas“ sagt (Bloom, Unschärfe). Der dunkle Umriss geht auf dem dunklen Tafelgrund fast unter; die Flamme liest sich vor allem an der Farbe. | 29.10.2026 |
| Schalter | Aus: Grund (0,33 / 0,27 / 0,20) heller als die Tafel (0,12), Rand fast hell (0,92 / 0,84 / 0,66), Knopf cremeweiß links; an: golden, Knopf rechts. Dazu das Häkchenfeld heller. Ein Klick auf die Beschriftung schaltet auch. | 29.10.2026 |
| Pfeilzeichen | „▸“ und „▾“ fehlen der Schrift der Knöpfe (Kästchen im Klicktest), deshalb steht „Erweitert aufklappen“ bzw. „zuklappen“ im Knopf. | 29.10.2026 |
| Grafikschnittstelle | Nur unter Windows (`--schnittstellezeigen=1` zeigt die Zeile zum Ansehen). `project.godot` bekommt `application/config/project_settings_override="user://grafikschnittstelle.cfg"`; die Einstellung schreibt dorthin `rendering_device/driver.windows`. Belegt mit Godot 4.7.2 (Kopf-Skript ohne Fenster: ohne Datei `vulkan`, mit der Datei `d3d12`) und im Godot-Quelltext (`ProjectSettings::setup` lädt die Datei vor `Main::setup`). Rückfall: Godot selbst (`fallback_to_vulkan`, Grundwert an) bei Startfehler, dazu unser Vermerk gegen spätere Abstürze (`Grafikschnittstelle.cs`, Beschreibung in ARCHITEKTUR). Standard bleibt Vulkan. Nur der Nutzer kann DirectX 12 prüfen: [Testanleitung](../../testanleitung-d3d12.md). | 29.10.2026 |

### Ladebildschirm (PR #261)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Ladebildschirm für neue Partie, Spielstand und Kartenwerkstatt (Teamleiter, nach der Messung vom 29.10.: alles lief in einem Zug auf dem Hauptthread, das Fenster stand 5 s, die Wohnhäuser kamen erst im zweiten Bild). | 29.10.2026 |
| Aufbau der Tafel | `Ladebildschirm.cs`: oben „Ein Rat für unterwegs“ (Germania One, Gold) und ein Tipp, der alle 7 s wechselt; in der Mitte das Bild 16 : 9 im Holzschnitt-Rahmen (schwarzer Umriss, schmaler Pergamentrand); unten der `Ladebalken`. Grund dunkel wie die Tafeln. Größe folgt dem Fenster. | 29.10.2026 |
| Bild (Platzhalter) | Die Kartenvorschau der Stadt aus `assets/oberflaeche/karten/<kennung>.png` (480 × 270, vergrößert, darum weich), sonst Köln. Gemalte Ladebilder kommen später über die Bild-KI (nicht neben der Arbeit, weil keine KI daneben laufen darf). Kein neues Asset, kein Protokolleintrag. | 29.10.2026 |
| Fortschritt | Pergamentstreifen statt Balken: heller Streifen, oben und unten leicht gewellt, eingerollte Enden, Schraffur im unteren Drittel, die Füllung in rötlicher Handfarbe 3 px neben ihrem Tinten-Umriss; darauf der Abschnitt in Tinte („Wege werden gepflastert …“, „Häuser werden gebaut …“, „Die Bürger ziehen ein …“). Der Balken zeigt, was **vor** dem laufenden Abschnitt fertig ist, und läuft weich nach; die Anteile kommen aus der Messung (Köln). | 29.10.2026 |
| Tipps | 20 Tipps in `game/daten/ladetipps.json`, jeder ein Satz aus dem Spielbuch (Steuerung, Spieltag, Gauner, Rat, Glaube, Familie, Karren, Markt, Wetter, Bauen); Quelle je Tipp geprüft. Neue nur, wenn sie so im Spielbuch stehen. | 29.10.2026 |
| Ablauf | Das Hauptmenü öffnet ihn und wartet zwei Bilder, dann der Szenenwechsel; Hauptszene und Werkstatt öffnen ihn selbst, wenn er fehlt (Startoptionen, Probepartie, Laden im Spiel). Er blockiert die Maus, Eingaben der Szene ruhen, die Zeit steht. Er geht erst, wenn drei Bilder in Folge kürzer als 50 ms sind (höchstens 5 s), dann blendet er in 0,25 s aus. | 29.10.2026 |
| Hauptszene in Abschnitten | `_Ready` baut die Tafeln, dann `PartieAufbauen` (async): Kern, Stadt in Abschnitten, `PartieStarten` (der frühere Rest von `_Ready`: Spielmenü, Ereignisse, Startoptionen), `ErsteBilderAbwarten`. Startoptionen, die eine fertige Stadt brauchen (`--blick`, `--innen`, `--wetter`), wirken dadurch wie bisher. Hauptmenue.cs/Hauptszene.cs: Änderung durch die Außenstelle im Auftrag. | 29.10.2026 |
| Klicktest | `tools/klicktest/lauf.ps1`, Vulkan und D3D12 (RTX 4080), Köln: neue Partie, Spielstand, Kartenwerkstatt je 14 Bilder alle 0,5 s (Balken und Text laufen, Ausblenden, fertiges Bild vollständig mit Wohnhäusern und Nachtlicht), dazu Regen 8 s nach dem Start. Bilder: `C:\Reichsgilde_Austausch\aussenstelle\ladebild\` (`uebersicht-*.png`). | 29.10.2026 |

### Entwicklerfenster: Fehler im Aufbau (PR #269)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | `Hauptszene.EntwicklerBauen` hängte das Fenster ein (`AddChild` ruft `_Ready`, das die Reiter baut) und verband es erst danach mit der Partie. Seit dem Schalter „Nachtnebel“ (PR #266) las der Aufbau `_stadt.Nachtnebel`, `_stadt` war noch leer: `_Ready` brach im Reiter „Wetter und Darstellung“ ab. Messwerte und Klänge fehlten, das Fenster stand beim Start offen (ohne ✕), und `DarstellungAuffrischen` warf zweimal je Sekunde eine `NullReferenceException`. | 30.10.2026 |
| Regel | Verbinden vor dem Einhängen. Der Aufbau eines Reiters liest die Partie nicht; den Stand der Schalter und Listen setzen die Auffrisch-Methoden (beim Öffnen und zweimal je Sekunde). Der Schalter „Nachtnebel“ startet ohne Wahl. | 30.10.2026 |
| Absicherung | `Bauen` baut jeden Reiter für sich: Wirft der Aufbau, steht die Ausnahme einmal im Log, die übrigen Reiter, ✕ und Verstecken laufen weiter. Aufgefrischt werden nur fertig gebaute Reiter (ein Kennzeichen je Reiter); die Messwerte frischt `_Process` selbst auf. | 30.10.2026 |
| Klicktest | Vulkan (T400), `--entwickler=1`, je mit F12: Stadt (alle sechs Reiter, Nachtnebel zeigt „An (neu)“), Raumansicht `--innen=1` (Wetter Regen mit Meldung, Messwerte) und Probepartie der Kartenwerkstatt (Wetter und Darstellung). Fenster beim Start zu, keine Ausnahme des Fensters im Log; auf `main` im selben Ablauf 94 (eine im Aufbau, 93 beim Auffrischen). Gegenprobe mit einem absichtlich eingebauten Fehler im Aufbau: eine Meldung im Log, Fenster beim Start zu, die anderen Reiter und „+1.000“ gehen. | 30.10.2026 |

### Kartenwerkstatt: Pinsel-Paket 1 (PR #279)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tafel | Gelände- und Bodentafel haben die klappbaren Abschnitte „Pinsel“ und „Filter“. Filter: Vorlagen **Überall**, **Ebene ≤ 8 %**, **Hang ≥ 15 %** (Grenzen der Hangsperre), Regler „Steigung ab/bis“ (bis ganz rechts = ohne Grenze), Auswahl „Nur auf“ mit Rand. Eigene Haken „Nur Mulden heben“ (Heben) und „Nur Spitzen kappen“ (Senken). | 31.10. |
| Pipette | Knopf „Pipette“ neben Ziel-/Bezugshöhe und neben dem Namen der Textur (für Einsteiger auffindbar, im Klicktest klickbar), dazu Strg+Klick wie in Terrain3D. Sie gilt für einen Klick und verfällt beim Werkzeugwechsel; die Bodenart-Pipette wählt die Textur wie ein Klick in der Palette. | 31.10. |
| Schild unter dem Pinsel | Kleines Schild rechts unterhalb der Maus (am Bildrand nach innen geklappt), Stil der Werkstatt-Tafeln mit dünnem Goldrand: Höhe des Rasters (wie die Pipette, mit Wegbett, wenn es abweicht), Steigung wie der Filter, bis zu drei Bodenarten mit Anteil, bei Terrassen die Stufe, ob der Filter hier wirkt, ob die Pipette bereit ist. Solange es sichtbar ist, zeigt die Statusleiste nur das Werkzeug (sonst stünden zwei verschiedene Steigungen nebeneinander). | 31.10. |
| Icon | „Terrassen“ aus `tools/icons/kartenwerkstatt_icons.py` (drei Stufen mit Grasnarbe und Weinstöcken); das Skript zeichnet die übrigen Icons Byte für Byte wie vorher. | 31.10. |
| Nebenbei behoben | Schieberegler melden sich bei `TreeEntered` statt `Ready` am Bild-Takt an: Die klappbaren Abschnitte hängen sie um, danach fehlte die Abfrage des Loslassens und beim Schließen kam „disconnect a nonexistent connection“. In der Palette springt beim Klick der vorige Werkzeug-Knopf heraus (vorher blieben z. B. Heben und Senken beide gedrückt). | 31.10. |
| Nach der Prüfung | Eine eingetippte Zielhöhe setzt den Haken „Feste Zielhöhe“ sichtbar; trifft die bereitgestellte Pipette keinen Boden, springt ihr Knopf heraus (Ereignis `WerkstattPipetteGeaendert(genommen)`); die Tooltips zu Mulden/Spitzen sagen genau, was geschieht (höchstens bis Mitte ± Stärke, auf ebenem Boden wie gewohnt); ist der Steigungsbereich schmaler als 4 Prozentpunkte, warnt die Tafel rot. | 31.10. |
| Klicktest | Vulkan (T400), neue Karte mit Hügel aus der Startoption: Terrassen (4-m-Stufen, Fels an den Kanten), Ebnen mit Pipette (Bank auf genau 9,78 m), nur Mulden (−4,00 → −1,00 m, Ebene bleibt 0,00), nur Spitzen (Kuppe gekappt), Fels nur ab 15 % (Kuppe und Ebene bleiben Wiese), Moos nur auf Fels, Bodenart-Pipette. Bilder im Bericht. | 31.10. |

### Kartenwerkstatt: Felspinsel F4 (PR #284)

| Thema | Entscheidung | Datum |
|---|---|---|
| Platz | Keine neue Gruppe (die Tasten 1–0 sind belegt): Abschnitt „Felsen“ in der Palette **Gelände** (2) mit den Stempeln Felswand, Felskuppe, Felsrippe, Felsstück, dazu „Felsen streuen“ und „Fels-Radierer“. Symbole als Farbfeld in der Farbe des Grundgesteins (wie die Bodentexturen), der Radierer mit dem vorhandenen Icon – kein neues Asset. | 01.11. |
| Tafel | Klappbare Abschnitte „Vorlage“ (Gruppe oder Einzelstücke mit Haken je Form, Gestein der neuen Stücke mit „wie die Karte“, Grundgestein der Karte als Befehl mit Rückgängig), „Pinsel“ (Radius und Dichte nur beim Streuen, Größe, Streuung, Einsinken, Neigung, „Schauseite hangabwärts“) und „Filter“ (derselbe Abschnitt wie Gelände und Boden). Radierer nur Radius und Filter. Tooltips an jedem Regler. | 01.11. |
| Vorschau | Streuen und Radieren: Kreis an der Maus (rot beim Radierer). Stempel: die Stücke selbst als helle Geister (höchstens so viele Netze wie die größte Gruppe, wiederverwendet) und je Stück ein Kreis der Grundfläche – gerechnet vom Kern (`FelsStempelVorschau`) mit dem Startwert, den auch der Klick nimmt; „Neu würfeln“ zählt ihn weiter. Das Schild an der Maus (Höhe, Steigung, Filter) gilt auch für den Felspinsel. | 01.11. |
| Anzeige | VORLÄUFIG bis F5: je Stück ein MeshInstance3D (Stufe 1 aus `natur_felsen.glb`, Fels-Material aus F2 je Gesteinsart geteilt), nur in der Werkstatt. Lage: Drehung, Neigung zur Hangnormalen, Kippen, Einsinken unter den Boden unter der Mitte; folgt Geländeänderungen. Kein Wählen einzelner Stücke (nur Radierer). | 01.11. |
| Startoption | `--werkstatt-fels=grundgestein:…|stempel:…|streuen:…|radierer:…` und die Werkzeuge `fels:<wand|kuppe|rippe|einzeln|streuen|radierer>` für `--werkstatt-werkzeug`/`--werkstatt-umriss` (STARTOPTIONEN.md). | 01.11. |
| Dichte | Vorgabe beim Streuen 20 % für Einzelstücke, 10 % für Gruppen (Gruppen sind groß und standen mit 30 % zu dicht); die Werkstatt merkt sich beide getrennt. | 01.11. |
| Klicktest | Vulkan (T400), neue Karte mit Hügel: Wand gestempelt (Schauseite hangabwärts, Geist der nächsten Wand), Rippen gestreut, radiert, Rückgängig; mit echter Maus Kuppe gestempelt, zweiter Stempel, Strg+Z nimmt ihn zurück. | 01.11. |

### Schilder und Ampeln des Fahrwegs (PR #282)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zeichnung | `FahrwegAnzeige` (Control unter allen Tafeln) zeichnet im Holzschnitt-Stil: Papier um 2 px neben dem schwarzen Rahmen, Schraffur unten und rechts, Pfosten zum Halt am Markt; Siegel als Farbmarke. Gezeichnet statt Asset (kein Protokolleintrag nötig). | 01.11.2026 |
| Schild | Name des Platzes, „Startkarren: hin … · zurück … min“, darunter der schnellste Karren (die Karrenart mit der kürzesten Hinfahrt). Bester Platz mit Goldrand, die anderen blasser; ein Platz außerhalb des Bildes: Schild am Rand mit Spitze zu ihm. | 01.11.2026 |
| Ampel | Kleines Siegel in der Stufenfarbe, darunter die Minuten nur bis Zoom 150 (weiter draußen würden die Zahlen das Bild überladen). | 01.11.2026 |
| Tafeln | Bautafel: Zeile „Fahrt zum Markt: … min (Platz)“ in der Stufenfarbe und eine Legende der Ampeln; Rückfrage: dieselbe Zeile in der Rechnung. Tooltip: hin und zurück, schnellster Karren, Stufen, Zahl der Plätze. | 01.11.2026 |

### Bautafel rechts und Werkstatt-Bauplätze (PR #285)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache Bildmitte | `Fensterrahmen.Anmelden` ruft `_Ready` des Rahmens sofort auf; bei sichtbarer Tafel setzte `BeimZeigen` schon die Mitte (`_platz = MitteLage`), bevor der Aufrufer `Mittig = false` setzen konnte. Bau- und Wegtafel blieben so in der Mitte (die Auswahl nicht, sie setzt bei jedem Öffnen `PlatzSetzen`). Jetzt nimmt `Mittig = false` eine schon gesetzte Mitte zurück | 02.11.2026 |
| Bautafel | Öffnet immer rechts unter dem Zeitstrahl (`PlatzSetzen` wie die Auswahl, auch nach dem Ziehen); die Höhe hält Zeitstrahl und Betriebsleiste frei (`RechtsAnheften`) | 02.11.2026 |
| Bauliste | Die Zeile „keine Ampeln → return“ aus #282 stand in `ListeZeigen` statt nur in `FahrwegZeigen`: Bei offener Liste gibt es nie Ampeln, Legende und alle Gebäudeknöpfe fehlten. Entfernt (Befund der Prüfung) | 02.11.2026 |
| Werkstatt-Bauplatz | Tooltip an der Maus über einer Zone mit `"nur": "werkstatt"` („Nur Werkstätten …“), Zeile in „Platz wählen“, Legende „Rand mit Amboss: nur Werkstätten“ nur auf Karten mit solchen Zonen; kein Tooltip bei offener Rückfrage, die graue Zeile nur bei grünem Umriss | 02.11.2026 |

### Sitzplätze in der Schänke (PR #287)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anzeige | Betriebsverwaltung (`GaststubeAktualisieren`) unter „Erwartet ≈ … Gäste“: „Plätze: belegt / frei (von n)“ aus `Gastwirtschaft.Platzbelegung` (Schätzung der laufenden Stunde), dahinter „heute kein Platz: n“ aus `Gaestebuch.Voll` nur, wenn größer 0, mit „(davon m ohne Platz in der ganzen Stadt)“ aus `Ausgefallen`. Nur Gäste-Plätze, keine Einwohner-Grenze (greift mit den Spieldaten nie). Tooltip in einfacher Sprache am Gästetext | 02.11.2026 |

### Mauszeiger (PR #308)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zeiger | Lederhandschuh aus Blender (`tools/modelle/handschuh.py`), feine Pixel, 6 Stufen nach `Konto.Stand`, je „normal“ und „klick“ (wärmer), dazu Bronze-Türschloss mit S-Griff; 32/48/64 Pixel nach Fensterhöhe und Oberflächengröße (Standard 48 bei 1080p). Freigabe des Nutzers. | 04.11.2026 |
| Zustände | „klick“ über Gebäude, Figuren, Bauplatz im Baumodus und freigegebenen Knöpfen; Schloss über Gebäuden mit Innenraum (`HatInnenansicht`), nur außerhalb von Räumen. Karren sind nicht einzeln wählbar, darum ohne eigenen Zustand. | 04.11.2026 |
| Einstellung | „Eigener Mauszeiger“ (Barrierefreiheit, Standard an) mit Tooltip; Startoptionen `--zeiger`, `--zeigerstufe`. Hauptmenü und Kartenwerkstatt zeigen Stufe 1; die Werkstatt hat keinen eigenen Pinsel-Zeiger. | 04.11.2026 |

## Entscheidungen (gemergt, verschoben 16.11.2026)

### Lagen aller Rohstoffquellen (Branch phase5/lagen-oberflaeche)

| Thema | Entscheidung | Datum |
|---|---|---|
| Beginn | Kommt als Meldung vom Kern, erst wenn die Lage zu gelten beginnt (keine Ansage vorab: Nutzerentscheidung 15.11.2026 „der Spieler sieht nie in die Zukunft“; der Kern meldet nur noch den Beginn) (`Lagenwesen.Minute`, nur gute, schlechte und schwere, nicht gewöhnliche) über den vorhandenen Meldungsweg (Meldeleiste, Protokoll); die Oberfläche fügt nichts hinzu. Eigener Brief nicht gebaut: der Kern meldet mit Art „Sonstiges“, wie die Ernte | 15.11.2026 |
| Texte | `game/scripts/LagenTexte.cs` (ohne Godot, vom Test mitübersetzt): Übersicht (nur die jetzt geltenden Lagen mit Ereignis, ohne Ernte) und Tooltip-Zeilen je Ware aus `Lagen.Gruende(ware)`; nichts Kommendes | 15.11.2026 |
| Tooltip | Alle Waren im Marktfenster: „Grube 1404: Wassereinbruch – Eisen ×0,8“ (Faktor auf eine Stelle wie überall, `Zahlenformat.Kommazahl`) (nur geltende Lagen); die Ernte-Zeile bleibt eigen | 15.11.2026 |
| Markt | Die Ernte-Zeile über den Waren wird zur Lagen-Übersicht: Ernte, dann je geltender Lage „Grube 1404: Wassereinbruch – Eisen und Silber, bis 1407“; keine Ansage; gewöhnliche Lagen stehen nicht da | 15.11.2026 |
| Jahresbericht | Neuer Abschnitt „Lagen im Jahr“ (vor der Rangliste) mit denselben Zeilen; fehlt, wenn keine Lage mit Ereignis besteht | 15.11.2026 |
| Aussehen | Keine neuen Farben oder Größen: Zeilen im Stil der übrigen Markt- und Berichtszeilen | 15.11.2026 |
| Prüfhilfe | Startoption `--startwert=<n>` (Zufallsstartwert) für Bilder; `--startwert=12 --startrunde=4` zeigt das Jahr vor der Lage (nichts), `--startrunde=5` die gültige Lage „Wassereinbruch“ der Gruben (`docs/STARTOPTIONEN.md`) | 15.11.2026 |

### Erntejahre in der Oberfläche (Branch phase5/haerte-oberflaeche, zu PR #475)

| Thema | Entscheidung | Datum |
|---|---|---|
| Härte der Zeit | Auswahl „Härte der Zeit“ (Milde Jahre, Wie überliefert, Harte Jahre) im aufklappbaren Bereich „Erweitert“ der Neuen Partie, bei den übrigen Partie-Einstellungen; Tooltip erklärt die drei Stufen; Standard „Wie überliefert“ | 15.11.2026 |
| Ernte am Markt | Im Marktfenster eine Zeile über den Waren: gültige Ernte mit Jahr und Güte, keine Ansage der nächsten (seit 15.11.2026 entfällt sie); im Tooltip der Getreidewaren (`Ernte.Waren`) „Ernte 1402: eine Missernte – Menge ×0,6“. Aussehen wie die übrigen Markt-Zeilen, keine neuen Farben | 15.11.2026 |
| Meldung | Kommt vom Kern (`Erntewesen.Minute`) erst zum Beginn der Ernte; die Oberfläche liest nur. Der Hinweis im Tooltip der „Härte der Zeit“ („ein Jahr vorher gibt es eine Ansage“) ist gestrichen | 15.11.2026 |

### Versehrungen in der Oberfläche (Branch phase5/versehrt-oberflaeche, PR 2 zu #468)

| Thema | Entscheidung | Datum |
|---|---|---|
| Medaillons | Vier neue Zug-Medaillons `entstellt`, `einaeugig`, `lahm`, `verkrueppelt` (128 px, Eisenring „erworben“, kräftig gemalt wie die übrigen). Bilder mit der **lokalen Bild-KI** (ComfyUI, Qwen-Image, nicht Gemini), Ring mit `tools/zugmedaillons/schmiede.gd` (dort die vier Kennungen bei „eisen“ ergänzt). Motive und Läufe: `docs/assets/prompts/zug_medaillons_versehrt.md`; Protokollzeile steht. Die Narbe hatte schon ihr Medaillon. | 14.11.2026 |
| Anzeige | Kein neuer Baustein: Die Versehrungen erscheinen im Charakterfenster in der Gruppe „Erworben“ und im Lexikon „Charakterzüge“ (Bilderreihe und Liste) wie alle Züge. Der Tooltip (`CharakterAnzeige.ZugTipp`) ergänzt für `Charakterzug.IstVersehrung` eine Zeile „Ursache: …“ (die Anlässe und Chancen aus `CharakterzugDaten.Anlaesse`, in Worte gefasst), „Bleibt fürs Leben.“ und was der Zug nimmt (`Verdraengt`, bei Entstellt „Schön“). Die Zahlen färbt der Tooltip selbst gold. Keine festen Farben oder Größen im Code. | 14.11.2026 |
| Medicus | Beim Knochenbruch (Gesundheitsabschnitt im Familienfenster) nennt der Tooltip des Medicus-Knopfs „Verhindert ‚Lahm‘ (sonst 25 % Gefahr)“ – die Zahl aus den Zugdaten. Beim Entscheidungsbrief „Krankheit“ stehen die Knöpfe und ihre Texte im Kern; dort ist nichts ergänzt (Vorschlag an kern, falls gewünscht). | 14.11.2026 |
| Prüfhilfe | Neue Startoption `--zug=<Kennung[,Kennung…]>[:oberhaupt|ehepartner|Nummer]` (nur mit `--entwickler=1`, über den vorhandenen Entwicklerbefehl `EntwicklerZug`), in `docs/STARTOPTIONEN.md`. | 14.11.2026 |

### Ratsbaum (Branch phase5/ratsbaum, PR 3 der Ratssitzung)

| Thema | Entscheidung | Datum |
|---|---|---|
| Baum | Der Reiter „Ämter“ zeigt die Ämter als Baum nach `vorgesetzt` (`RatBaumAnzeige`); das Raster, der Block „Eure Laufbahn“ und der Block „Wahlstimmen“ entfallen. Layout: Blätter links nach rechts, Eltern mittig, Zeile = Tiefe; Linien in `_Draw` mit dunklem Umriss; Knoten sind Knöpfe (Tab, Pfeile, Eingabe) | 14.11.2026 |
| Tafel zum Amt | Ein Klick auf einen Knoten öffnet unter dem Baum die Tafel zum Amt: Befugnis, Inhaber, bei Ratsherren Haltung, Meinung, Geschenk, Moschus; eigenes Amt: „Euer Amt“ mit den Befugnis-Knöpfen (F7, `AmtBefugnisAnzeige`); sonst die Voraussetzungen aus `BewerbungPruefen` (Erfülltes grün „+“, Fehlendes rot „–“) und „Bewerben“ (F2) | 14.11.2026 |
| Bewerberreihe und Stimme | Porträts der Kandidaten; Klick = `WahlStimme`, gesetzte Stimme mit Siegel, zweiter Klick nimmt sie zurück (Vorgabe). Bewerbung zurückziehen (F8) am Knoten und in der Laufbahnzeile | 14.11.2026 |
| Wähler | Beim Darüberfahren oder Fokussieren leuchten alle Inhaber höherer Stufen auf (F4); die Wahlregel bleibt wie sie ist | 14.11.2026 |
| Theme | Alles über `rat_thema.tres`: neue Varianten `RatKnoten…`, `RatBewerber`, `RatKurz…`, `RatAuswahl`, `RatGold`, Farben `linie…`, Maße `knoten_…`, `bewerber_…`; `RatStil.Text` bekommt den Parameter `breite`, `RatStil.Container` nimmt jeden `Node` als Eltern | 14.11.2026 |
| Kurzübersicht | „Euer Amt“ zeigt nur Amt und Einkommen mit Knopf „Euer Amt ansehen“ (öffnet die Ratskammer am eigenen Knoten); die Befugnis zog an den Knoten um. Im Rathaustext entfällt die Liste der Ämter (der Baum zeigt sie). Dadurch passt die Kurzübersicht ohne Scrollen in die Auswahltafel (Befund aus PR 2) | 14.11.2026 |
| Geschenkbetrag | Das Zahlfeld „Geschenk je Klick“ steht bei den Beschenken-Knöpfen des gewählten Ratsherrn statt über dem Baum | 14.11.2026 |
| Startoption | `--ratamt=<Amt>` wählt mit `--rat=` einen Knoten vor | 14.11.2026 |
### Neue Partie: Spieler einstellen, KI-Gegner, „Erweitert“ (Branch phase5/neue-partie-ui, PR 2 von 2)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ablauf | Stadt wählen → **Neue Partie** (eine Seite) → Partie beginnen. „Euer Oberhaupt“ ist keine Zwischenseite mehr, sondern über „Oberhaupt gestalten …“ erreichbar (Zurück/Fertig führen zur Seite). Das Volk wählt jetzt die Seite „Neue Partie“ und fehlt auf der Oberhaupt-Seite; das Porträt liest es. Gewählt statt zwei Wege zum Volk, damit Volk, Glaube und Berufswirkung nebeneinander stehen. | 11.11.2026 |
| Vorschlag | Beim Öffnen: neuer Zufallsstartwert, dann `Partiebesetzung.SpielerWuerfeln`; Name, Wappen, Volk, Glaube, Beruf stehen vorbelegt und sind frei änderbar. Der Vorschlag wird nicht neu gewürfelt, wenn man den Startwert ändert (nur die Züge folgen ihm). Kein eigener Knopf „alles neu würfeln“ (nicht verlangt). | 11.11.2026 |
| Züge | Drei Persönlichkeitszüge als Medaillons (`CharakterAnzeige.ZugIcon`, jetzt `internal`), Tooltip mit Beschreibung und Wirkung, „Neu würfeln“ über `ZuegeNeuWuerfeln`; `ZugWurf` beginnt bei 0. Ohne Charakterzüge in den Daten verschwindet die Zeile. Nur der Name des Gegenteils fehlt im Tooltip (die Seite hat keine Stadtwirtschaft). | 11.11.2026 |
| KI | „KI-Gegner“: 0 bis `HoechstensKi`, vorbelegt höchstens 3 (Annahme der Oberfläche, nicht vom Nutzer vorgegeben). „Stärke der KI“ Leicht/Normal/Schwer, Normal vorbelegt, ein Satz Erklärung ohne Zahlen. Die Kartenkachel nennt „höchstens N KI-Gegner“ und die Höfe statt der Rivalen der Startbelegung. | 11.11.2026 |
| Erweitert | Aufklappbar (Knopf „Erweitert anzeigen/verbergen“, zu Beginn zu). Je KI eine Zeile für Name, Wappen (die 12 Vorlagen), Volk, Glaube, Beruf – leer/„zufällig“ = gewürfelt; sichtbar so viele, wie KI-Gegner gewählt sind. Darunter die alte Schwierigkeit als **„KI-Häuser mit Umland“ (Nein/Ja)**, „Die KI-Häuser spielen“ (Charakter), Hofstelle, Siegbedingung, Endjahr, Zielvermögen, Dauer, Statut, Startvermögen, Aktionspunkte, Zufallsstartwert: also alle bisherigen Einstellungen, nur eine Ebene tiefer. Der Beruf des Spielers steht nicht in „Erweitert“, sondern oben. | 11.11.2026 |
| Prüfung | `BesetzungProblem` meldet vor dem Start doppelte Namen, Wappen und Berufe (der Spieler zählt mit) und fängt `ArgumentException` des Kerns ab; der Text steht rot unter den Knöpfen. Die Namens- und Wappenprüfung gegen die Rivalen der Startbelegung alter Karten bleibt. | 11.11.2026 |
| Daten | `Datenvorrat.Lesekopie()`: eine eigene lesende Kopie von `wirtschaft.json` für das Menü, einmal gelesen (rund 0,3 s beim ersten Öffnen der Seite); die Partie holt ihre Daten wie bisher über `Holen()`. | 11.11.2026 |
| Startoption | `--neuepartie=1` öffnet die Seite (in `docs/STARTOPTIONEN.md`). | 11.11.2026 |
| Offen | Die alten Pro-KI-Wappen sind nur die Vorlagen ohne Farbwahl. Ob die Obergrenze 3 vorbelegt bleibt, entscheidet der Nutzer. | 11.11.2026 |

### Waren-Knöpfe (PR #210)

| Thema | Entscheidung | Datum |
|---|---|---|
| Stil | Entscheidung des Nutzers nach Proben von Gemini: Waren-Icons als quadratische Knöpfe (Aufbau wie Befehlsknöpfe klassischer Strategiespiele, ohne Elemente eines bestimmten Spiels): Motiv groß, gemalter dunkler Hintergrund, schmaler Rahmen mit Licht oben links; Malstil des Motivs wie die Proben (kolorierter Holzschnitt mit Tusche-Umriss, Schraffur und Wasserfarbe). Ersetzt die Pixel-Icons; der Entwurf PR #113 (Python-Zeichenskript) wird geschlossen. | 26.10.2026 |
| Rahmen nach Stufe | Der Rahmen zeigt die Stufe, ab der eine Ware hergestellt wird: Holz = Rohstoff (ohne Stufe), Stein = Stufe 1, Silber = Stufe 2, Gold = Stufe 3. | 26.10.2026 |
| Hintergrund nach Beruf | Schmied Glutrot, Alchimist Smaragdgrün, Parfumeur Purpur, Prediger Nachtblau, Wirt Bernstein, Tischler Ockerbraun, Steinmetz Schiefergrau-blau, Rohstoffe Lehmbraun. | 26.10.2026 |
| Bau | Zusammengesetzt: Gemini (Antigravity, Bild-Subagent) malt vier leere Rahmen, acht Hintergründe und 63 Motive auf Weiß; ein Skript stellt die Motive frei und setzt Hintergrund, Motiv und Rahmen je Ware zu einem Knopf zusammen. Jedes Teil ist einzeln austauschbar. Grafiken mit Gemini erzeugt, im PR gekennzeichnet. Erst Rahmen, Hintergründe und 8 Motive zur Abnahme durch den Nutzer, dann der Rest. | 26.10.2026 |
| Umsetzung | Rahmen **7 %** der Kantenlänge (Fassung A), Motiv mit Lichthof (Mitte +35 %, Ecken −15 %), warmweißem Saum (60 %, bei hellem Motivrand bis 25 %) und Schlagschatten. Skript `tools/icons/knoepfe_bauen.gd` (Befehle `quellen`, `bauen`, `tafel`, Schalter `--rahmen=`, `--ohne-effekte`); `WarenIcons` zeigt 128 px linear mit Mipmaps. **Grafiken mit Gemini erzeugt** (Rahmen, Hintergründe, Motive; Modell gemini-3.1-flash-image über die API, 63 Motive). Neue Ware: Motiv erzeugen (kolorierter Holzschnitt auf Weiß), `quellen` ausführen oder als PNG in `tools/icons/quellen/motiv/<ware>.png` ablegen, dann `bauen`. | 26.10.2026 |
| Herkunft (Berichtigung, PR #239) | Belegt ist der Weg **über die API** mit `gemini-3.1-flash-image` (Zeile „Umsetzung“, PR #210); die Zeile „Bau“ nennt „Antigravity, Bild-Subagent“ – welcher Weg es war, ist offen. Die Motive der Einrichtungs-Icons in `tools/icons/quellen/motiv/einrichtung_*` sind **nicht** von Gemini, sondern von Qwen-Image (PR #224). Herkunft je Datei: `docs/assets/protokoll.csv`. | 29.10.2026 |

### Porträts (PR #211)

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | Entscheidungen des Nutzers nach Gemini-Proben: Porträts für alle Personen der Dynastien (Spieler, Familie, Erben, KI-Familien, Ratsherren); Arbeiter und Bürger später. Stil der Proben: kolorierter Holzschnitt mit Wasserfarbe, Brustbild, Dreiviertelansicht. Grafiken mit Gemini erzeugt (wie die Waren-Knöpfe). | 26.10.2026 |
| Aufbau | Person auf Weiß erzeugt, freigestellt und vor einen gemalten Hintergrund nach Standgruppe gesetzt (Gemeiner: Lehmwand, Bürger: Holzvertäfelung, Patrizier: Wandteppich, Adel – Edler, Freiherr, Reichsgraf: dunkles Gewölbe); kein Rahmen. So bewegt sich beim Atmen nur die Person. | 26.10.2026 |
| Vielfalt | Je Volk und Geschlecht 5 Gesichter; Altersstufen Kind, jung, mittel, alt (aus demselben Gesicht per Gemini-Bearbeitung); Kleidung schlicht (Gemeiner, Bürger) und vornehm (Patrizier, Adel), Wechsel beim Aufstieg; Haar- und Augenfarbe wählbar bzw. vererbt, umgefärbt im Spiel. Ein Bild mit geschlossenen Augen je Gesicht und Altersstufe für das Blinzeln. | 26.10.2026 |
| Leben im Bild | Blinzeln, leichtes Atmen, Kerzenlicht, kleines Nicken bei Gesprächen; keine Mimik. | 26.10.2026 |
| Spielstart | Eigene Seite im Startmenü: Volk, Geschlecht, 5 Gesichter zum Anklicken, Haar- und Augenfarbe, großes Porträt mit Vorschau. | 26.10.2026 |
| Orte | Familie und Wohnhaus (Familienbuch, Oberhaupt, Ehepartner, Kinder, Erbe), Rat und Ämter (Ratstafel, Sitzung, Antragsteller), Rivalen und Heirat (KI-Oberhäupter, Heiratskandidaten), kleines Porträt des eigenen Oberhaupts oben links. | 26.10.2026 |
| Vererbung | Kind bekommt eines der Gesichter von Vater oder Mutter (gleiches Geschlecht bevorzugt), Haar- und Augenfarbe von einem Elternteil mit kleiner Chance auf eine andere; Volk nach den bestehenden Regeln. KI-Familien gewürfelt. | 26.10.2026 |
| Vorgehen | In Etappen: erst Menschen komplett (≈ 120 Bilder) und Hintergründe, dazu ein Test zum Umfärben von Haar und Augen; Abnahme durch den Nutzer mit Kostenstand, dann die übrigen 5 Völker. Gesamt etwa 720 Bilder. | 26.10.2026 |
| Umsetzung Oberfläche | `PortraetAnzeige` (Control) mit `portraet.gdshader`: Hintergrund nach Standgruppe, Person freigestellt davor; Haar und Augen über Graustufen-Masken umgefärbt (Helligkeit des Bildes bleibt, nur der Ton wechselt; ohne Masken aus), Blinzeln im Augenband (alle 3–7 s, selten doppelt), Atmen ±0,6 % von unten, Nicken, Kerzenlicht (in der Grafikstufe Niedrig aus). Bilder werden beim Laden mit Mipmaps versehen, damit 64 px scharf bleiben. Fehlt ein Bild (andere Völker, Gesichter noch nicht geliefert), steht eine Silhouette vor dem Hintergrund. Orte: Seite „Euer Oberhaupt“ im Startmenü (vor den Einstellungen der Partie; Volk, Geschlecht und Vorname wanderten dorthin), Kopfzeile, Familie (Oberhaupt und Ehepartner 128 px, Kinder und Brautschau 64 px), Rat (Inhaber der Ämter), Ratssitzung (wer spricht, nickt bei Zustimmung), Bericht „Rivalen“. | 26.10.2026 |
| Blinzeln ohne Blitz (PR #216) | Ursache des Lichtblitzes: Der Shader multiplizierte sein Ergebnis mit `COLOR`, und das enthält beim Eintritt in `fragment()` schon das offene Bild – Iris und Lider des offenen Bildes schienen durch das „zu“-Bild (Wangen und Haar nahmen „alte Farbe“ an). Dazu: Haar, Brauen und Iris waren nur im offenen Bild umgefärbt, das Band lief über die ganze Breite, und die Bild-KI malt das „zu“-Bild mit leicht anderer Farbe und Schraffur. Jetzt: Der Shader merkt sich die Modulate-Farbe (`varying modulat`) und multipliziert mit dem Bild, das gerade gilt (offen/„zu“ überblendet); er färbt auch das „zu“-Bild mit denselben Masken um; überblendet wird nur in einer weichen Ellipse um jedes Auge (`PortraetAnzeige.Augenzonen` aus der Augenmaske), nicht im ganzen Band; die Iris-Umfärbung bleibt, bis das Lid sie überdeckt. Das Bauwerkzeug (`spiel`) gleicht jedes „zu“-Bild farblich an das offene an (Mittel und Streuung je Farbkanal im Augenband, Verstärkung höchstens ±10 %). `--blinzeln=<0–1>` hält ein halbes Blinzeln fest. | 27.10.2026 |
| Halbling-Haut (PR #216) | Wangen und Nasen waren zu rot und gesättigt: Das Bauwerkzeug dämpft beim Schritt `spiel` für Halblinge die Sättigung roter Hauttöne (Farbton um 355°, Sättigung über 0,26 um 85 % des Überschusses, nur Gesichtshöhe 25–65 % und helle Pixel; Kleidung, Schmuck und Haar bleiben). Gilt auch für neue Bilder. | 27.10.2026 |
| Haarmasken fehlen | `spiel` schreibt die Haarmasken von Elben, Halblingen und Zwerginnen nicht (Tabelle `KEINE_HAARMASKE`: angemalter Bart in der Maske), bis es neue gibt; dann Eintrag streichen. | 27.10.2026 |
| Herkunft (Berichtigung, PR #239) | Gemini lieferte nur die Proben und die erste Menschen-Fassung (37ecc8aa); **ausgeliefert** sind Personen und Masken aller Völker von der lokalen Bild-KI (ComfyUI mit Qwen-Image, ab c16f5c20). „Grafiken mit Gemini erzeugt“ und „per Gemini-Bearbeitung“ in den Zeilen oben gelten nur für diese Proben. Werkzeug der vier Hintergründe: nicht belegt. Herkunft je Datei: `docs/assets/protokoll.csv`. | 29.10.2026 |

### Lexikon (PR #214)

| Thema | Entscheidung | Datum |
|---|---|---|
| Vorbild | Das Lexikon in Crusader Kings 3, nur die Mechanik (Nutzer). Begriffe mit Verweisen untereinander, Suche, Live-Zahlen. | 27.10.2026 |
| Daten | `game/daten/lexikon.json`: Liste aus Kennung, Titel, Gruppe, Text (etwa 160 Begriffe in zehn Gruppen, Erstfüllung aus dem Spielbuch). Verweise `[[kennung]]` oder `[[kennung\|Anzeigetext]]`, Zahlen `{wert:name}`. Feste Zahlen nur, wo sie nicht änderbar sind; sonst Platzhalter. | 27.10.2026 |
| Platzhalter | `Lexikon.Werte`: Name → Abfrage der Wirtschaftsdaten (Steuersatz aus `Stadtwirtschaft.Kasse`, sonst `Wirtschaftsdaten`). Ohne Partie (Hauptmenü) lädt das Lexikon `wirtschaft.json` selbst. Ein neuer Platzhalter ist eine Zeile in `Lexikon.WerteBauen`. | 27.10.2026 |
| Prüfung | `--lexikon-pruefen=1` (Godot ohne Fenster): Kennungen eindeutig und klein, jeder Verweis zeigt auf eine Kennung, jeder Platzhalter ist bekannt und hat in `wirtschaft.json` einen Wert, keine falschen Klammern. Rückgabewert 0/1. Wer Einträge ergänzt, ruft die Prüfung auf. | 27.10.2026 |
| Tafel | Fenster in der Bildmitte (wie Hilfe und Markt), Taste L (frei, geprüft) und Knopf „Lexikon“ vor „Menü“ in der Betriebsleiste; Esc schließt (nach der Hilfe, vor den Tafeln). Links Suche und `Tree` nach Gruppen (ohne Suchtext), rechts Eintrag als `RichTextLabel` mit goldenen Verweisen, „Erwähnt in:“ als automatische Rückverweise, „Zurück“ über einen Verlauf. Die Zeit läuft weiter. | 27.10.2026 |
| Tooltips | `Lexikon.Finde(kennung)` gibt `(Titel, Text)` als Klartext (Zahlen eingesetzt, Verweise als Wörter) oder null; `Lexikon.Oeffnen(kennung)` öffnet die Tafel. Der Teamleiter verdrahtet beides mit den Tooltips des Fensters (`BegriffSuchen`, `LexikonOeffnen`). | 27.10.2026 |
### Interface: Tooltips festheften, Verweise, Fenster (PR #214)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tooltips festheften | Füllkreis oben rechts im Tooltip; nach der Zeit aus den Einstellungen (Grundwert 1,5 s, 0,5–5 s, oder „nur mit Taste“) wird er ein festes, verschiebbares Fenster mit ✕; T oder mittlere Maustaste heftet sofort fest. Der Kreis zählt, solange die Maus auf dem Tooltip oder seiner Quelle ruht. Vorbild Crusader Kings 3, nur die Mechanik. | 27.10.2026 |
| Wie ohne Umbau der ~170 Stellen | Der eingebaute Tooltip ist in `project.godot` ausgeschaltet; der Autoload `Tooltips` liest den Text über `GuiGetHoveredControl()`/`GetTooltip()` und zeigt ihn selbst. Neue `TooltipText`-Stellen gehen ohne Zutun. | 27.10.2026 |
| Verweise | `[[kennung]]` oder `[[kennung\|Anzeigetext]]` im Tooltip-Text; nur mit Treffer von `Tooltips.BegriffSuchen` (vom Lexikon gesetzt) unterstrichen, sonst einfacher Text. Darüberfahren öffnet den Begriff (ab PR Interface-Feinschliff: 0,2 s, auch in festen Tooltips), Klick heftet ihn fest; beliebig tief. Im festen Tooltip eines Begriffs: Knopf „Im Lexikon“ (`Tooltips.LexikonOeffnen`). | 27.10.2026 |
| Fenster | Alle Tafeln mit `Fensterrahmen` verschiebbar (oberer Rand), ✕, Lage gemerkt (geklemmt in den sichtbaren Bereich), Klick = nach vorn. Esc schließt das oberste, X alle. Nur ziehbar, ohne ✕ und Esc: Bautafel und Bau-Rückfrage (haben ihre eigenen Schritte). Starr: Spielmenü, Einstellungen, Hilfe, Jahresrechnung, Ratssitzung, Kartenwerkstatt. | 27.10.2026 |
| Mehrere offen | Neuer Knopf „Festhalten“ (Nadel) bei Rat, Familie, Gericht, Hinterzimmer, Markt, Wohnhaus, Bericht, Hafen: Das Fenster bleibt, wenn eine andere Tafel „alles andere schließt“. Vor der Ratssitzung werden auch festgehaltene geschlossen. | 27.10.2026 |
| Eigene ×-Knöpfe | Bericht, Hafen und Wohnhaus hatten ein eigenes ×; sie sind durch das ✕ des Rahmens ersetzt (Wohnhaus ruft weiter `Geschlossen`). | 27.10.2026 |
| Automatische Verweise | Die vorhandenen Tooltips haben keine `[[…]]`: Der Haken `Tooltips.VerweiseErgaenzen` (von der Hauptszene auf `Lexikon.VerweiseEinsetzen` gesetzt) macht beim Aufbau des Tooltips aus dem ersten Vorkommen jedes Lexikon-Titels einen Verweis (ganzes Wort, Schreibung wie im Titel, Endungen -s/-n/-en/-e/-es, dazu das optionale Feld `auch` in `lexikon.json`; längere Titel zuerst, höchstens 6, nie in vorhandenem `[[…]]`, nie der Begriff in seinem eigenen Tooltip). Prüfung: Startoption `--verweistest=1` schreibt drei Beispielsätze mit Ergebnis ins Log. | 27.10.2026 |

### Interface-Feinschliff (PR #217)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auswahl an der Maus | Ein Klick auf ein Gebäude setzt die Auswahl-Tafel wie einen Tooltip unten rechts neben den Zeiger (Abstand 14/22 Pixel, am rechten bzw. unteren Rand links bzw. über den Zeiger, `Tooltips.Lage`). Sie bleibt verschiebbar und schließbar; gezogen bleibt sie dort bis zur nächsten Auswahl. Gemerkte Lage gilt für sie nicht mehr (`Fensterrahmen.LageMerken = false`). Öffnet sie ohne Klick in die Welt (Taste, Leiste, Kopfzeile), steht sie wie bisher rechts unter der Kopfzeile. Technik: `Fensterrahmen.PlatzSetzen(Func<Größe, Sichtbar, Ecke>)`. | 27.10.2026 |
| Verweise per Hover | Ursache des Klickzwangs in festen Tooltips: Der Verweis-Zweig in `Tooltips._Process` stand hinter `if (t.Fest) continue;`. Jetzt öffnet das Darüberfahren (0,2 s) den Begriff, auch in festen Tooltips, direkt neben der Maus; ein Klick heftet weiter sofort fest. Der neue Tooltip steht neben der Maus, aber nie über dem Eltern-Tooltip (sonst rechts oder links daneben, zuletzt darunter; `LageNebenEltern`). Er bleibt, solange die Maus auf dem Verweis oder in ihm ist (0,4 s Gnadenzeit), füllt seinen Kreis und wird nach der eingestellten Zeit fest. | 27.10.2026 |
| Tooltips überall (Start) | Ursache fehlender Tooltips: Beschriftungen (`Label`) und Bilder haben `MouseFilter = Ignore` und fangen keine Maus. `Hauptmenue.Text` setzt jetzt `Pass` (alle bisher wirkungslosen Label-Tooltips gehen damit). `InnenTafel.Tipp`, `ZeileTipp` und `WarenTipp` (Marktpreis, Lager, Zeit, Zutaten samt Kosten, Ertrag je Stück aus Marktpreis minus Zutaten) hängen Tooltips an Zeilen und Spaltenköpfe von Produktion, Lager, Personal, Einrichtung; ebenso Karren, Personal und Förderung im Bedienfeld, Zustand und Angaben der Kurzübersicht, Uhrzeit und Tempoknöpfe oben. Auch Bericht, Jahresbericht, Rat, Hafen, Gericht, Gauner, Verkauf, Bau, Weg, Rathaus, Wachplan, Familie und Wohnhaus haben nun Tooltips auf Köpfen und Zeilen. Nicht lesbar aus dem Kern und deshalb weggelassen: Lohn je Arbeiter im Jahr (nur Grundlohn), Gewinn je Stück nach Lohn. | 27.10.2026 |

### Fehler und Kleinkram (PR #219)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kennung umbenennen | Die Eigenschaften-Tafel der Kartenwerkstatt hat ein Textfeld für die Kennung eines Gebäudes (nutzt `Kartenentwurf.KennungSetzen`, ein Rückgängig-Schritt). Fehler des Kerns (vergeben, ungültige Zeichen, leer) erscheinen rot unter dem Raster, das Feld springt zurück. Die Felder der Tafel lesen die Kennung jetzt beim Auslösen aus dem Gebäude, nicht mehr aus einer beim Bau der Tafel gemerkten Kopie (sonst hätte „Drehung“ nach dem Umbenennen die alte Kennung benutzt). Klicktest Probestadt, Marktplatz1 → Platz_Neu und „Bad_Zeichen!“ (Bilder im Notizordner `klein-spiel/k2`). | 27.10.2026 |
| Hinweis Personalbuch | Schon erledigt mit dem Umbau der Betriebsleiste: `BetriebsUebersicht.Zustand` nennt für Umlandbetriebe „stellt unter „…“ Arbeitskräfte ein“. Kein weiterer Text mit „Personalbuch“ gilt für Umland. | 27.10.2026 |
| Tooltips Lohn und Gewinn | Der Waren-Tooltip (`InnenTafel.WarenTipp`, Produktions- und Lagertafel) nennt für selbst hergestellte Waren einer Werkstatt „Gewinn je Stück“ aus `Kalkulation.GewinnJeStueck` mit Aufschlüsselung Preis − Steuer − Zutaten − Lohn − Unterhalt (ohne Personal mit einem Gesellen gerechnet, steht dabei); die Zeile „Ertrag (Preis minus Zutaten)“ bleibt nur für Waren, die der Betrieb nicht herstellt. Der Arbeiter-Tooltip im Personalbuch nennt den Lohn im Jahr (`Betrieb.LohnJeArbeiter`). Klicktest Gießerei (Bilder `klein-spiel/k4`, `k6`). | 27.10.2026 |
| Ratsherren-Porträts | `PortraetAnzeige.ZeigenRatsherr` nimmt Geschlecht und Aussehen aus `Ratsherr.Geschlecht` und `Ratsherr.Aussehen` (Daten, Datenversion 58); nur die Altersstufe leitet die Oberfläche weiter aus dem Namen ab. Die Aufschlüsselung des Gewinns im Waren-Tooltip steht in drei Zeilen. | 27.10.2026 |

### Talentbaum der Einrichtung (PR #224)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufbau | Einrichtung von Betrieben und Wohnhaus als Talentbaum (Vorbild WoW, nur Mechanik): 3 Spalten (Betrieb: Werkstatt / Lager & Handel / Schutz & Personal; Wohnhaus: Haushalt / Ansehen / Schutz) × 3 Reihen = Gebäudestufen; gesperrte Reihen grau, Linien zeigen Voraussetzungen; Icons im Holzschnitt-Stil der Waren-Knöpfe, Rahmen nach Zustand (gekauft, kaufbar, gesperrt); Tooltip mit Wirkung, Preis, Voraussetzung, Amortisation (festheftbar, Lexikon-Verweise). Öffnet über „Einrichtung“ außen und innen. Bezahlt mit Gulden. Entscheidung des Nutzers. | 28.10.2026 |
| Personal | Personalbuch zeigt Stufe, Erfahrung bis zur nächsten Stufe, Lohn, Porträt und Namen; Knopf „Befördern“ (mit Brief-Kosten), beim Vorarbeiter Wahl aus drei Eigenschaften als Karten. Entscheidung des Nutzers. | 28.10.2026 |
| Umsetzung Talentbaum | `TalentbaumAnsicht` (gemeinsam): 3 × 3 Zellen mit Stücken, Rahmen nach Zustand (gekauft grün, kaufbar golden, gerade nicht möglich blass golden, gesperrt grau), Linien Voraussetzung → Stück hinter Knöpfen und Beschriftungen, Tooltip aus `Tipp` (Wirkung, Preis, Stufe, Voraussetzung, Amortisation, Sperrgrund). `EinrichtenAnzeige` (Betrieb, innen an der Werkzeugwand und außen über „Einrichtung“ in der Kurzübersicht) und `WohnhausBaumAnzeige` (Knopf „Einrichtung …“ in der Wohnhaus-Tafel) ersetzen die Einrichtungsliste. Icons: `einrichtung_<kennung>.png` in `assets/oberflaeche/icons/`, sonst ein ähnliches Waren-Icon (Tabelle `Ersatz`), sonst der Anfangsbuchstabe; Bildbeschreibungen für die Bild-KI liegen im Notizordner des Teamleiters. | 28.10.2026 |
| Umsetzung Personal | `PersonalAnzeige` zeigt je Arbeiter Porträt (`PortraetAnzeige`, Altersstufe aus Menschenjahren), Name, Stufe, Erfahrungsbalken (Stunden und Jahre bis zur nächsten Stufe), Lohn und Eigenschaft; „Befördern → Stufe“ mit Briefkosten im Tooltip; nach der Beförderung zum Vorarbeiter drei Eigenschaftskarten (`EigenschaftWaehlen`). Einstellen bietet nur den Anfänger. Die Innenräume färben Figuren nach Anfänger / Mittelstufe / Vorarbeiter (`Stadtansicht.IstAnfaenger`, `IstVorarbeiter`). | 28.10.2026 |
| Herkunft der Icons (PR #239) | Motive von der lokalen Bild-KI (ComfyUI mit Qwen-Image und Qwen-Image-Edit), Rahmen und Hintergründe die Gemini-Teile aus PR #210. Die Bildbeschreibungen liegen jetzt in `docs/assets/prompts/einrichtung_icons.md`, Herkunft je Datei in `docs/assets/protokoll.csv`. | 29.10.2026 |

### Charakterfenster (PR #227)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fenster | Ein Klick auf jedes Porträt (Familienbuch, Rat, KI-Häuser, Vorarbeiter) öffnet ein Charakterfenster wie in CK3: großes Porträt, Talente, Charakterzüge als Icons mit Tooltip, Familie; später die Meinung zu einem mit Gründen (PR 2) und der Stammbaum. Entscheidung des Nutzers. | 28.10.2026 |
| Icons | (Abgelöst durch „Stil der Zug-Icons“.) Runde Medaillons im Holzschnitt-Stil, Motiv per lokaler Bild-KI wie die Einrichtungs-Icons, Rahmen nach Art: Persönlichkeit Bronze, angeboren Silber, erworben Eisen; Abnahme an 6 Proben durch den Nutzer. Entscheidung des Nutzers. | 28.10.2026 |
| Umsetzung Fenster | `CharakterAnzeige`: frei ziehbares, festhaltbares Fenster (Standardplatz rechts, 780 px breit); links großes Porträt, rechts Name, Volk, Alter, Rolle, Stand, Amt, Glaube, Krankheit und die fünf Talente; darunter Charakterzüge in drei Gruppen, unten die Familie (Eltern, Ehepartner, Kinder) als kleine Porträts mit „‹ Zurück“. Ratsherren: ohne Talente und Familie, mit Bestechlichkeit. Kinder zeigen „Die Persönlichkeit entwickelt sich erst mit der Volljährigkeit“. Öffnen über zwei Haken in `PortraetAnzeige` (`PersonOeffnen`, `RatsherrOeffnen`): jedes Porträt, das mit `Zeigen(Familienbuch, Person)` oder `ZeigenRatsherr` gefüllt wird, ist klickbar (Familie, Erbfolge, Brautschau, Rat, Kopfzeile, Rivalen im Bericht); Porträts mit Volk-Angaben (Hauptmenü, Personalbuch der Vorarbeiter) nicht. | 28.10.2026 |
| Umsetzung Talente | Sechs Sterne je Talent, selbst gezeichnet: golden = Anlage, grün = Zugbonus, rot = Abzug durch Zug oder Krankheit; dahinter die Zahl mit Unterschied („4 (+1½)“); Tooltip: „Anlage 3, Gierig +1, Husten −1“ mit Lexikon-Verweisen. | 28.10.2026 |
| Umsetzung Züge | Runde Medaillons (64 px) aus `res://assets/oberflaeche/zuege/<kennung>.png` (kleingeschrieben, 128 px, Rahmen eingemalt); ohne Bild ein gezeichneter Ring nach Art mit Anfangsbuchstaben. Tooltip: Name (Art), Beschreibung, Wirkung, Gegenteil, Verweis auf das Lexikon. Lexikon-Eintrag „Charakterzüge“ (Gruppe Haus und Familie) mit dem neuen Platzhalter `{wert:zuege_liste}`. | 28.10.2026 |
| Stil der Zug-Icons | **Ausnahme vom Holzschnitt** nur für die Zug-Icons: kräftig gemalt mit dunklem Umriss und farbigem Leuchten je Zug (Farbe nach Zug, Rahmen nach Art). Motive als Stichpunkte vom Teamleiter, Bilder vom Nutzer mit Gemini erzeugt (Pilger und Gelehrt mit ChatGPT), Teamleiter schneidet sie rund aus; den geschmiedeten Ring rechnet seit PR #230 ein Skript dazu. Klug ist eine Eule auf einem Buch, Hochmütig ein stolzer Edelmann. Ein LoRA-Training war geplant und ist verworfen. Entscheidung des Nutzers. | 28.10.2026 |

### Ränder der Zug-Medaillons (PR #230)

| Thema | Entscheidung | Datum |
|---|---|---|
| Form und Rand | Rund bleiben, aber ein dünner, schlichter Ring nach dem Vorbild der Warcraft-3-Knöpfe (nur die Machart): 4 px bei 64 px, abgeschrägt mit Lichtkante oben links und Schatten unten rechts, ohne Ornament und Nieten. Das Spiel zeichnet den Ring selbst (`ZugIcon`), die Bilder sind ohne Rahmen. Entscheidung des Nutzers. | 28.10.2026 |
| Farben | Persönlichkeit **Kupfer** (rötlich), angeboren **Gold** (statt Silber), erworben **Eisen** – drei klar getrennte Töne. Entscheidung des Nutzers. | 28.10.2026 |
| Machart (ersetzt „schlicht“) | Der schlichte Ring war dem Nutzer zu wenig: Der Ring ist jetzt **geschmiedet** – gewölbtes Profil mit Glanz und Spiegelung (oben hell, unten dunkel), Hammerschlag-Dellen, Schleifspuren und 2–3 **Kerben von Schwert- oder Axthieben** mit blank geschlagener Kante, je Zug an anderer Stelle (aus der Kennung gewürfelt), Licht immer oben links. Gerechnet vom Skript `tools/zugmedaillons/schmiede.gd` (256 px, gespeichert 128 px) und ins Bild gebacken; der gezeichnete WC3-Ring bleibt nur für Züge ohne Bild. Entscheidung des Nutzers. | 28.10.2026 |

### Kartenwahl und Entwickler-Option (PR #229)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kartenwahl | „Neue Partie“ beginnt mit der Seite „Stadt wählen“ (Kacheln mit Vorschaubild, Name, Kurztext, Kennzahlen), danach „Euer Oberhaupt“. Die letzte Wahl ist vorgewählt (`user://einstellungen.cfg`). Die Partie startet über `Stadtkarten.Gewaehlt`, denselben Weg wie `--karte=`. Entscheidung des Nutzers. | 28.10.2026 |
| Welche Karten | Karten mit Kennzeichen `spielbar` in der Kartendatei (heute Probestadt; Köln, wenn fertig) und selbst gebaute aus `user://karten/`, soweit der Haken „In der Kartenwahl anbieten“ (Reiter „Karte“ der Werkstatt) gesetzt ist – eine neue Werkstattkarte hat ihn von Anfang an. Greybox, Köln und Messstadt nur im Entwickler-Modus („Testkarte“). | 28.10.2026 |
| Entwickler-Option | Haken „Entwickler-Optionen“ unten rechts im Hauptmenü (`Entwickler.Aktiv`, gemerkt), zentrale Stelle für spätere Entwickler-Einstellungen (Debugging …); heute nur die Kartenliste. | 28.10.2026 |
| Vorschaubilder | Einmal aus dem Spiel mit Vulkan gerendert (`tools/kartenbilder/kartenbilder.sh`, ganze Karte, Mittag, Sommer) nach `assets/oberflaeche/karten/`. Selbst gebaute Karten zeigen einen Platzhalter mit dem Namen (einfachste saubere Lösung). | 28.10.2026 |

### Meinungen und Aktivitäten (PR #231)

| Thema | Entscheidung | Datum |
|---|---|---|
| Meinung im Charakterfenster | Bei jeder wichtigen Person außer dem eigenen Oberhaupt eine Zeile „Meinung über Euch“: Balken (−100 rot, 0 Mitte, +100 grün), Zahl in Farbe (grün ab +5, rot ab −5, sonst grau), Tooltip mit allen Gründen, feste zuerst, die aus Taten unter „verblassen jedes Jahr“. Heiratskandidaten und das eigene Oberhaupt zeigen nichts. | 28.10.2026 |
| Aktivitäten | Knopf „Aktivitäten“ (nur bei wichtigen Personen und `Meinungswesen.IstAktiv`) schaltet das Fenster auf die Liste um: Name, AP und Gulden, Gefahr mit Unglück, Wirkung und Mittel, Hinweis zu Zügen, Sperrgrund rot und ausgegraut. Geschenk mit wählbarem Betrag. Ergebnis als Meldung oben in der Liste und im Protokoll; Fenster baut sich neu auf. | 28.10.2026 |
| Rats-Tafel | Spalte „Eure Gunst“ heißt „Meinung“ (Zahl, Farbe, Gründe-Tooltip aus `MeinungsHilfe`); Tooltip am Knopf „Beschenken“ nennt `GunstJeGulden(r, konto)`; Texte mit „Gunst“ sprechen jetzt von Meinung. Lexikon: neue Einträge „Meinung“ und „Aktivitäten“, „Gunst“ verweist darauf. | 28.10.2026 |
### Wege-Modus im Baumenü (PR #242)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wege nur im Baumenü | Außerhalb des Baumenüs lassen sich Wege nicht mehr anklicken (kein Wegtreffer, kein Tooltip); Klicks gehen wie sonst an Gebäude und Boden. Entscheidung des Nutzers. | 29.10.2026 |
| Umschalter | Im Baumenü (`BauAnzeige`) oben „Gebäude \| Wege (G)“. Auf „Wege“ leuchten alle Wege nach Belag (Trampelpfad dunkelbraun, Fahrweg ocker, Kies grau-blau, Pflaster hell, Baustelle orange), der Weg unter der Maus heller; die Bauzonen sind dann aus, die Tafel zeigt die Farblegende. Verlassen des Baumenüs (Esc, B, Schließen) beendet den Modus. Entscheidung des Nutzers. | 29.10.2026 |
| Taste | **G** (W ist die Kamera): öffnet das Baumenü im Wege-Modus bzw. schaltet zwischen Gebäude und Wege um. Teamentscheidung, weil W belegt ist. | 29.10.2026 |
| Tooltip | Am Zeiger: Wegname, Belag (mit „wird gebaut“), nächste Stufe (Kies, dann Pflaster) mit Länge, Kosten und Bauzeit des 50-m-Abschnitts um die Maus (`Wegebau.Vorschau`, derselbe Abschnitt, den die Wegtafel vorwählt, `WegAnzeige.Vorwahl`), Sperrgrund, „Klick: Wegtafel“. Kein Kern-Eingriff nötig. Eigenes kleines Feld statt des Tooltip-Systems (das hängt an Steuerelementen, hier ist es die 3D-Welt). | 29.10.2026 |
| Wegtafel | Öffnet bei Klick links neben der Bautafel (`WegAnzeige.Oeffnen(…, versatz)`), Ausbau, Kosten und Bauzeit wie bisher. Esc schließt zuerst die Wegtafel, dann das Baumenü. | 29.10.2026 |

### Handbuch-Stil Steuerung (PR #245)

| Thema | Entscheidung | Datum |
|---|---|---|
| Pilot | Nur das Kapitel „Steuerung“ im Spielbuch wird zum Handbuch-Kapitel (Entscheidung des Nutzers); gefällt der Stil, folgen die anderen zwölf Kapitel. | 29.10.2026 |
| Stil | Kurze Abschnitte wie in Handbüchern klassischer Aufbauspiele (Erste Schritte, Bildschirm, Kamera, Gebäude, Bauen mit Wege-Modus, Fenster und Tooltips, Tastenübersicht, Einstellungen), Du-Form, Hinweisblöcke `> [!TIP]` und `> [!NOTE]`. PR-Nummern und Entwicklerhinweise stehen nicht im Spielerteil; der Godot-Editor-Hinweis und das Testtempo (16×/32×) stehen in `docs/ENTWICKLUNG.md`, das Testtempo außerdem als kleine Fußnote im Kapitel. | 29.10.2026 |
| Bilder | Echte Bildschirmfotos aus dem Spiel (Vulkan, Tag, klares Wetter, Miniatur-Unschärfe aus) mit nummerierten Markierungen (Gold auf Dunkelbraun, Schrift des Spiels) und einer Legende als Tabelle darunter; `.webp`, 1280 px breit, unter `docs/bilder/handbuch/`. Vier Bilder: Bildschirm, Bauen, Wege-Modus, Tooltip (Ausschnitt). | 29.10.2026 |
| Werkzeug | `tools/handbuch/`: `aufnehmen.sh` (Rohbilder mit dem Klicktest), `beschriften.sh` mit `beschriften.gd` (Godot unter Xvfb setzt Rahmen und Nummern nach `bilder.json`, schreibt `.webp`). Die Bilder lassen sich nach einer Änderung der Oberfläche neu erzeugen. | 29.10.2026 |
| Protokoll | Bilder unter `docs/` sind nicht protokollpflichtig (Prüfskript prüft nur `game/assets/` und die KI-Quellen unter `tools/`). Es sind Bildschirmfotos des Spiels, nicht KI-erzeugt. | 29.10.2026 |
| Berichtigungen | Gegen den Code geprüft: Die Einstellungen haben **sechs** Reiter (nicht fünf: dazu „Spiel“); ein Klick auf das Porträt in der Kopfzeile öffnet das Wohnhaus, nicht das Charakterfenster; neu aufgenommen: Wege-Modus (G), X (alle Fenster zu), Rechtsklick im Gebäude, Rahmenwahl und Randschwenken drinnen, Rechtsziehen im Baumodus, Charakterfenster und Aktivitäten, Esc-Reihenfolge. | 29.10.2026 |

### Befehle nur über den Boten (Mehrspieler M2, PR #251)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | **Befehle nur über den Boten:** Keine Datei in `game/scripts/` ruft `Stadtwirtschaft.Ausfuehren` auf (Kontrolle: `git grep "\.Ausfuehren(" game/scripts` findet nichts). Eine Tafel schickt ihren Befehl mit `UiHilfe.Befehlen(simulation, spieler, befehl, this, ergebnis => { … })`; alles, was vom Ergebnis abhängt (Meldung, Neuaufbau, Schließen, „Beauftragt“), steht im Rückruf, nicht dahinter. Der Rückruf läuft nur, wenn der Besitzer (die Tafel, bei Klassen ohne Knoten ihr Wurzelknoten) noch gültig ist (`IsInstanceValid`) – im Mehrspieler wirkt der Befehl erst im Ziel-Tick, und die Tafel kann bis dahin zu sein. `UiHilfe.MeldungText` macht die übliche Meldung („✗ …“ bei Misserfolg). Neue Tafeln übernehmen das Muster in ihrer `Befehlen`-Methode. | 29.10.2026 |
| Klicktest-Startoptionen | Brauchen sie das Ergebnis gleich (Schleifen, die bei Misserfolg abbrechen, Aufbau vor `--spulen`), nehmen sie `_simulation.Bote.SofortAusfuehren`; sonst `Bote.Einreihen` mit Rückruf (Meldung im Protokoll). Im Mehrspieler werfen die Sofort-Stellen – sie sind nur Testwerkzeug. | 29.10.2026 |
| Einzelspiel | Verzögerung 0: Verhalten wie vorher. Klicktest (Vulkan, probestadt/greybox): Marktauftrag, Neubau mit Baurückfrage, Wegausbau, Geschenk im Rat, Werben in der Familie, Wohnhaus-Einrichtung, Schiffsauftrag in der Hafentafel und Geschenk im Charakterfenster – Gulden sinken, Meldung steht, Tafel baut sich neu auf bzw. schließt, kein SCRIPT ERROR. | 29.10.2026 |
### Lesbarkeit und mittige Fenster (PR #250)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fenster mittig | Jedes Fenster öffnet immer in der Bildschirmmitte (senkrecht zwischen Zeitstrahl und Betriebsleiste), auch nach dem Verschieben; Verschieben bei offenem Fenster bleibt möglich. **„Fensterlage merken“ (PR #214) entfällt** (Entscheidung des Nutzers); festgehaltene Fenster, die zugleich offen sind, sind um 28 px je Fenster versetzt. Ausnahmen (`Mittig = false`): Auswahl (am Mauszeiger, im Raum rechts), Bau- und Wegtafel (rechts, die Karte bleibt frei). | 29.10.2026 |
| Schrift | Mindestgröße 14 px zentral in `Schriften` (Labels erhalten dazu weiter den Zuschlag von 1); Zeitstrahl-Namen 14 px (Band 20 px, `KopfHoehe` 140). Gleich breite Ziffern waren schon an (`tnum`). | 29.10.2026 |
| Kontrast | Gemessen: die Grautöne (0,60–0,75) erreichen auf dem Tafelgrund 5,9–9,2 : 1; das blasse Aussehen kam von der Größe. `Schriften.LesbareFarbe` sichert 4,5 : 1 für Label-Farben ab. Gesperrte Knöpfe: Schrift 0,62/0,58/0,52. | 29.10.2026 |
| Knöpfe und Schalter | `Oberflaechenstil` im Standard-Thema: Fläche, Rand, Hover, gedrückt und gesperrt; Schalter und Häkchen als gezeichnete Bilder. Die Holzbalken, Bücher und Schriftrollen (spätere Schritte) lösen es ab. | 29.10.2026 |
| Tabellen | `Streifenraster`: jede zweite Zeile hinterlegt, Zeilenabstand 10 px (Produktion, Lager, Rat; Markt und Personal sind Kacheln bzw. Karten ohne Tabelle). | 29.10.2026 |
| Kleine Fehler | F4 Rat: Der Rollbereich lässt Zeitstrahl und Betriebsleiste frei. F7: Marke über dem Band. F5 und F8: Beschriftungen im Raum (siehe Bericht). | 29.10.2026 |

### Entwicklerfenster (PR #254)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Wunsch des Nutzers: ein Entwickler- bzw. Cheat-Fenster wie ein Trainer. Es gibt es nur mit dem Haken „Entwickler-Optionen“ (`Entwickler.Aktiv`); ohne Haken fehlen Fenster, Taste F12 und Knopf. Der Kern liefert Befehle, Sperre und Abfragen (`kern.md`, „Entwicklerfenster, Kern“). | 29.10.2026 |
| Fenster | `EntwicklerAnzeige.cs` (Gerüst, Reiter Haus und Zeit, Familie und Ereignisse, Wirtschaft) und `EntwicklerAnzeige.Darstellung.cs` (Wetter und Darstellung, Messwerte): mittiges Fenster wie das Lexikon (`Hauptmenue.Tafel`, `Fensterrahmen`, festhaltbar, Esc schließt es), unten immer die Meldung des letzten Eingriffs (grün, bei Ablehnung rot mit ✗), oben eine Stand-Zeile (Gulden, Stand, AP, Ansehen, Zeit, Sperre, Kennzeichen). Oben rechts wählt „Haus“ das Haus für die Hausbefehle (Standard: das eigene). Verbunden wird es in `Hauptszene.Entwickler.cs`. | 29.10.2026 |
| Befehle | Alles, was die Partie ändert, geht als `EntwicklerBefehl` über `UiHilfe.Befehlen` (Boten-Regel aus M2); die Meldung des Kerns steht im Fenster. Auswahllisten (Haus, Stand, Person, Krankheit, Charakterzug, Heiratskandidat, Betrieb, Ware, Meinung von) füllt `Auffrischen` zweimal je Sekunde aus dem Zustand und behält die Wahl, solange es den Eintrag gibt. „Sterben lassen“ braucht zwei Klicks (drei Sekunden), alles andere wirkt gleich. | 29.10.2026 |
| Zeit | Vorspulen um N Minuten, Stunden oder Jahren, bis zur Uhrzeit, bis Jahresende, bis Ratssitzung über `Simulation.Vorspulen…` (kein Befehl, rechnet im Bild, das Fenster hängt dabei kurz). Dazu Tempoknöpfe 1× bis 64×: **64× ist gefahrlos** – der Taktgeber gibt dabei etwa 80 Ticks je Sekunde aus (höchstens 240 je Bild, `MaxTicksProAufruf`), `Tempo` nimmt jeden Wert über 0, ein Spielstand nimmt es mit; im Klicktest liefen bei 64× zwölf Spielstunden ohne Fehler durch. Die Tempoleiste oben bleibt bei den bekannten Stufen. | 29.10.2026 |
| Sperre und Kennzeichen | `Hauptszene.Entwickler.cs` setzt `Simulation.EntwicklerErlaubt = Entwickler.Aktiv` gleich nach dem Aufbau der Simulation – das gilt für Neubeginn, Laden und Probepartie, weil die Hauptszene für jede Partie neu entsteht. Ladeliste (Hauptmenü und Spielmenü): „[Entwicklerhilfe]“ hinter dem Titel mit Tooltip (`Speicherung.Kopf(json).MitEntwicklerhilfe`); Jahresbericht und Reiter „Jahresrechnung“ des Berichts: ein Satz „Diese Partie lief mit Entwicklerhilfe …“. Ein ⚙-Zeichen ging nicht: Die Schrift hat es nicht. | 29.10.2026 |
| Wetter und Darstellung | Reine Darstellung, nichts wird gespeichert: Wetter und Jahreszeit der Ansicht (auch „Automatisch“) und ein Blitz über `Stadtansicht.Entwickler.cs` – derselbe Weg wie `--wetter` und `--jahreszeit` (`_wetterVorgabe`), die Werte stehen sofort; Dunst und Unschärfe über `Fenster.DunstSetzen` und `UnschaerfeSetzen` mit `speichern: false` (die Einstellungen der Datei bleiben unberührt); Hilfsanzeigen Wegenetz (jetzt auch schaltbar, `--wegenetz=1` nutzt denselben Weg) und Bauzonen (`BauzonenHilfe`, neben dem Baumodus). Die Schalter gleichen sich zweimal je Sekunde mit dem Ist-Stand ab. Ohne Weg und darum weggelassen: ein eigener Nachtdunst (es gibt nur den Morgendunst mit Bodennebel). | 29.10.2026 |
| Messwerte | Aktualisieren sich zweimal je Sekunde: Bildrate, Bildzeit, Zeichenaufrufe, Objekte, Dreiecke (`RenderingServer.GetRenderingInfo`), Lichter im Bild (`Stadtansicht.LichterImBild` zählt alle sichtbaren `Light3D` im Baum, nur alle zwei Sekunden), Knoten, Speicher (Godot, .NET, Grafik, Texturen), Spielzeit und Tempo. Die Prüfsumme (`Zustandspruefsumme.Kurz`) rechnet nur auf Knopfdruck; der KI-Einblick (`KiEinblick.Alle`, Zeilen als Text) beim Öffnen des Reiters und auf Knopfdruck. | 29.10.2026 |
| Startoption | `--entwicklerfenster=1` (mit `--entwickler=1` oder dem Haken) öffnet das Fenster gleich, `=2` bis `=5` auf dem Reiter 2 bis 5. | 29.10.2026 |
| Klicktest | Vulkan (T400): Fenster mit jedem Reiter, Gulden geben (Kopfzeile 4.557 → 5.874 im Lauf, die Meldung im Fenster), Regen und Winter mit Wegenetz und Bauzonen, Bis Ratssitzung (Jahresbericht mit dem Satz zur Entwicklerhilfe, Spielstand mit dem Kennzeichen), Laden und F12 danach (Sperre offen, Gulden geben geht), 64×, Ladeliste mit „[Entwicklerhilfe]“. Kein SCRIPT ERROR. Nach dem Zusammenführen mit M1 und M2 (Integration, PR #254) noch einmal: Reiter 1, Gulden geben (+1.000), Wetter Regen, Messwerte mit Prüfsumme (b83e4195), Speichern und Ladeliste mit „[Entwicklerhilfe]“; ohne `--entwickler=1` kein Knopf und keine Reaktion auf F12. | 29.10.2026 |


### Einstellungen-Umbau (PR #262)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Wunsch des Nutzers: Das Fenster ist überladen. Sieben Reiter werden vier (Grafik, Ton, Spiel, Barrierefreiheit), Erklärtexte wandern in Tooltips, teure Optionen bekommen ein Zeichen, ausgeschaltete Schalter werden klar sichtbar, neu: Grafikschnittstelle Vulkan/DirectX 12. Werte und Speicherformat bleiben (alte `einstellungen.cfg` laden unverändert). | 29.10.2026 |
| Aufteilung | **Grafik:** Voreinstellung (mit „Automatisch wählen“ und Vollbild), dann je Gruppe die Hauptregler: Leistung (Bildrate, VSync, FSR 2.2), Bild (Kantenglättung, Schatten), Stimmung (Bloom). Der Knopf **Erweitert** zeigt den Rest in denselben Gruppen: Dynamische Auflösung, Renderauflösung, Natur-Dichte, Passanten, Sichtweite; Boden, Gras, Nachschärfen, Umgebungsverdeckung, indirektes Licht; Bloom-Stärke, Unschärfe, Wolkenschatten, Dunst, Wetter, Farbstimmung; Grafikschnittstelle (Windows). **Ton** wie vorher, jetzt eine Zeile je Bus. **Spiel:** Ratssitzung. **Barrierefreiheit:** Größe, Farbfilter, Tooltips festheften und neu **Fahnen bewegen** (zog von „Stimmung“ um; sein Text nennt schon die Bewegung als Grund). Nichts gestrichen. | 29.10.2026 |
| Erweitert gemerkt | `einstellungen.cfg`, Abschnitt `oberflaeche`, Schlüssel `grafik_erweitert` (Standard zu). `--reiter=GrafikErweitert` öffnet es nur für den Start; die alten Namen `Leistung`, `Bild`, `Stimmung` gehen weiter (= GrafikErweitert), `Voreinstellung` = Grafik. | 29.10.2026 |
| Tooltips | Jede Zeile hat ihren Tooltip an Beschriftung, Feld und Wert. Bei Auswahllisten nennt er alle Stufen, die gewählte mit „»“ und „(gewählt)“. **Reiner Text:** BBCode wie `[b]` zeigt der Tooltip wörtlich (im Klicktest gesehen und zurückgenommen). Die kurzen Zeilen unter Reglern, die sich mit dem Stand ändern (Messergebnis, Stand der dynamischen Auflösung, „FSR glättet selbst“, Grafikschnittstelle), bleiben im Fenster. | 29.10.2026 |
| Leistungszeichen | Eine Flamme (Glut, Hitze) im Holzschnitt-Stil, gezeichnet in `Oberflaechenstil.LeistungsSymbol()` (20×20, Umriss, Schraffur, Handfarbe 0,75 px versetzt), also kein Asset und kein Protokolleintrag. Ein vorhandenes Icon passte nicht (die Waren-Knöpfe sind Waren). Gesetzt bei: Dropdown-Einträgen MSAA 2×/4×/8×, Umgebungsverdeckung Hoch, Gras Sehr dicht, Morgendunst Hoch (Zeichen in der Liste und im geschlossenen Feld) und dem Schalter indirektes Licht. Nicht gesetzt, wo der Text „kostet etwas“ sagt (Bloom, Unschärfe). Der dunkle Umriss geht auf dem dunklen Tafelgrund fast unter; die Flamme liest sich vor allem an der Farbe. | 29.10.2026 |
| Schalter | Aus: Grund (0,33 / 0,27 / 0,20) heller als die Tafel (0,12), Rand fast hell (0,92 / 0,84 / 0,66), Knopf cremeweiß links; an: golden, Knopf rechts. Dazu das Häkchenfeld heller. Ein Klick auf die Beschriftung schaltet auch. | 29.10.2026 |
| Pfeilzeichen | „▸“ und „▾“ fehlen der Schrift der Knöpfe (Kästchen im Klicktest), deshalb steht „Erweitert aufklappen“ bzw. „zuklappen“ im Knopf. | 29.10.2026 |
| Grafikschnittstelle | Nur unter Windows (`--schnittstellezeigen=1` zeigt die Zeile zum Ansehen). `project.godot` bekommt `application/config/project_settings_override="user://grafikschnittstelle.cfg"`; die Einstellung schreibt dorthin `rendering_device/driver.windows`. Belegt mit Godot 4.7.2 (Kopf-Skript ohne Fenster: ohne Datei `vulkan`, mit der Datei `d3d12`) und im Godot-Quelltext (`ProjectSettings::setup` lädt die Datei vor `Main::setup`). Rückfall: Godot selbst (`fallback_to_vulkan`, Grundwert an) bei Startfehler, dazu unser Vermerk gegen spätere Abstürze (`Grafikschnittstelle.cs`, Beschreibung in ARCHITEKTUR). Standard bleibt Vulkan. Nur der Nutzer kann DirectX 12 prüfen: [Testanleitung](../../testanleitung-d3d12.md). | 29.10.2026 |
### Ladebildschirm (PR #261)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Ladebildschirm für neue Partie, Spielstand und Kartenwerkstatt (Teamleiter, nach der Messung vom 29.10.: alles lief in einem Zug auf dem Hauptthread, das Fenster stand 5 s, die Wohnhäuser kamen erst im zweiten Bild). | 29.10.2026 |
| Aufbau der Tafel | `Ladebildschirm.cs`: oben „Ein Rat für unterwegs“ (Germania One, Gold) und ein Tipp, der alle 7 s wechselt; in der Mitte das Bild 16 : 9 im Holzschnitt-Rahmen (schwarzer Umriss, schmaler Pergamentrand); unten der `Ladebalken`. Grund dunkel wie die Tafeln. Größe folgt dem Fenster. | 29.10.2026 |
| Bild (Platzhalter) | Die Kartenvorschau der Stadt aus `assets/oberflaeche/karten/<kennung>.png` (480 × 270, vergrößert, darum weich), sonst Köln. Gemalte Ladebilder kommen später über die Bild-KI (nicht neben der Arbeit, weil keine KI daneben laufen darf). Kein neues Asset, kein Protokolleintrag. | 29.10.2026 |
| Fortschritt | Pergamentstreifen statt Balken: heller Streifen, oben und unten leicht gewellt, eingerollte Enden, Schraffur im unteren Drittel, die Füllung in rötlicher Handfarbe 3 px neben ihrem Tinten-Umriss; darauf der Abschnitt in Tinte („Wege werden gepflastert …“, „Häuser werden gebaut …“, „Die Bürger ziehen ein …“). Der Balken zeigt, was **vor** dem laufenden Abschnitt fertig ist, und läuft weich nach; die Anteile kommen aus der Messung (Köln). | 29.10.2026 |
| Tipps | 20 Tipps in `game/daten/ladetipps.json`, jeder ein Satz aus dem Spielbuch (Steuerung, Spieltag, Gauner, Rat, Glaube, Familie, Karren, Markt, Wetter, Bauen); Quelle je Tipp geprüft. Neue nur, wenn sie so im Spielbuch stehen. | 29.10.2026 |
| Ablauf | Das Hauptmenü öffnet ihn und wartet zwei Bilder, dann der Szenenwechsel; Hauptszene und Werkstatt öffnen ihn selbst, wenn er fehlt (Startoptionen, Probepartie, Laden im Spiel). Er blockiert die Maus, Eingaben der Szene ruhen, die Zeit steht. Er geht erst, wenn drei Bilder in Folge kürzer als 50 ms sind (höchstens 5 s), dann blendet er in 0,25 s aus. | 29.10.2026 |
| Hauptszene in Abschnitten | `_Ready` baut die Tafeln, dann `PartieAufbauen` (async): Kern, Stadt in Abschnitten, `PartieStarten` (der frühere Rest von `_Ready`: Spielmenü, Ereignisse, Startoptionen), `ErsteBilderAbwarten`. Startoptionen, die eine fertige Stadt brauchen (`--blick`, `--innen`, `--wetter`), wirken dadurch wie bisher. Hauptmenue.cs/Hauptszene.cs: Änderung durch die Außenstelle im Auftrag. | 29.10.2026 |
| Klicktest | `tools/klicktest/lauf.ps1`, Vulkan und D3D12 (RTX 4080), Köln: neue Partie, Spielstand, Kartenwerkstatt je 14 Bilder alle 0,5 s (Balken und Text laufen, Ausblenden, fertiges Bild vollständig mit Wohnhäusern und Nachtlicht), dazu Regen 8 s nach dem Start. Bilder: `C:\Reichsgilde_Austausch\aussenstelle\ladebild\` (`uebersicht-*.png`). | 29.10.2026 |

### Kartenwerkstatt: Felspinsel P2 – Tafel und Tastenhilfe (Branch phase5/fels-p2, PR folgt)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tafel Felsstück | `Kartenwerkstatt.Felslage.cs`: Tooltips der Gizmo-Knöpfe nennen die Tasten 1, 2, 3 (Achsen: 4); „Auf den Boden (End)“; neuer Knopf „Kopieren (Strg+D)“; neue Zeile Auswahl mit „Gleiche Form“, „Gleiches Gestein“, „Umkehren (Strg+I)“, „Alle (Strg+A)“. Die Hilfe unter den Knöpfen nennt die Gizmo-Tasten und das Schieben mit den Pfeiltasten in Worten (keine Pfeilzeichen: die Schrift hat sie vielleicht nicht) | 09.11.2026 |
| Tastenhilfe unten | `Kartenwerkstatt.Tafeln.cs`: Zeile für ein gewähltes Felsstück mit 1/2/3/4 (Gruppen 1–4 erst nach Esc), Pfeiltasten zum Schieben (Umschalt, Strg, Alt), End/B, Q/E, Strg+D, Rahmen und Strg+A; beim Stempeln der Zusatz „danach steht der Gizmo an den neuen Stücken“; im Werkzeug Auswahl „Ziehen ins Leere: Rahmen um Felsen“. Entscheidungen zu Tasten und Verhalten in `darstellung.md` („Felspinsel P2“) | 09.11.2026 |

### Handschuh-Zeiger aus echter Hand, Wahl in den Einstellungen (PR #330)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bilder | Neue Hände (`tools/modelle/handschuh_mpfb.py`, MPFB-Grundnetz CC0, Runde 16) ersetzen alle 36 Handbilder; Türschloss unverändert. Stufe 3 (Waldgrün): nur ein schmales Messingband an der Stulpe (vorher drei). Zeigerpunkte jetzt je Größe 6/6, 9/10, 12/13 (`Mauszeiger.HandPunkte`), nicht mehr 1,5- bzw. 2-mal 32. | 05.11.2026 |
| Wahl | Reihe aus sieben Kacheln (Auto + 6) mit 48-Pixel-Vorschau unter „Eigener Mauszeiger“ (Barrierefreiheit); alle sechs unabhängig vom Stand wählbar (nur Zierde), gespeichert als `zeiger_stufe` im Abschnitt „anzeige“ der Einstellungsdatei (0 = automatisch), nicht im Spielstand. Kacheln nur aktiv bei eingeschaltetem Zeiger; Name der Wahl darunter, Tooltip der Zeile listet alle. `--zeigerstufe` schlägt die Wahl nur für diesen Start. | 05.11.2026 |

### Benachrichtigungen Stufe 1: Siegel und Briefe (PR #322)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort | Alle Meldungen kommen nach rechts unten (auch „✗“); die Zeile unten links entfällt. Siegel-Ecke über der Betriebsleiste (über der Raumleiste im Innenraum), Brief-Fenster darüber; Tafeln rechts lassen den Platz frei (`Rollbereich.EckeHoehe`). Nichts pausiert. | 05.11.2026 |
| Stufen | Aus, Verlauf, Siegel, Brief; Wahl je Art im Reiter „Meldungen“ der Einstellungen (Abschnitt `[meldungen]` in `einstellungen.cfg`), gilt für Eigen und Stadt, Fremdes bleibt im Verlauf. | 05.11.2026 |
| Zuordnung | `game/daten/meldungen.json` (Arten, Themen, Textmuster, Vorgabe je Betroffenheit, Absender, Ziel, Sammelregel) und `game/scripts/Meldungsordnung.cs` (ohne Godot, `MeldungsordnungTests`). | 05.11.2026 |
| Bündeln | Jahreswechsel: ein Brief „Jahresbericht“ (Gericht, Rat, Steuer, Stand, Personal, Bank, Spitzel), einzeln nur Todesfall und eigene Anklage. Stillstand: ein Siegel je Betrieb nach 60 Spielminuten. Nacht (20–23 Uhr und Nachtgeschehen der Jahresabrechnung): ein Brief „Die Nacht“. Rivalen nur Verlauf. Fremde Unterwelt und fremde Spitzelberichte verworfen (`Gauner.DiesesJahr[^1].Fuer`, Auftraggeber). | 05.11.2026 |
| Verlauf | Reiter „Verlauf“ im Bericht (Enum-Name bleibt `Protokoll`): alle Meldungen der Sitzung über die Jahre (3000), Filter Alles, Mein Haus, Rivalen; nicht im Spielstand. | 05.11.2026 |
| Start-Hinweis | Der Hinweis zum Personalbuch (PR #321) kommt als Brief mit Knopf „Zum Personalbuch“. | 05.11.2026 |
| Gestaltung | Siegel und Brief zeichnet der Code (schwarzer Umriss, Farbe leicht versetzt, Schraffur); „Siegel und Briefe bewegen“ schaltet Einblenden und Pulsieren ab. Startoptionen `--meldungen=demo|brief|jahr`. | 05.11.2026 |
| Messung nachher | Siegel plus Briefe etwa 9 je Spieljahr statt gut 80 Zeilen (Messung `messen meldungen`, Mittel); Bündelung und Filter wirken zusätzlich. | 05.11.2026 |

### Ladebildschirm mit Bild, Tipps und geeichtem Balken (Branch phase5/ladebildschirm-bild)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Balken neu eichen, ein großes Holzschnitt-Ladebild, 20–30 Tipps, Rahmen im Stil der Oberfläche (Teamleiter nach Nutzerwunsch). | 07.11.2026 |
| Balken | Gemessen mit `--ladezeit=1` (Release, Köln und Greybox, je 3 Läufe, Vulkan RTX 4080): Die Anteile der Abschnitte in `Stadtansicht.Karte.cs`, `Stadtansicht.cs` und `Hauptszene.cs` folgen jetzt dem Mittel beider Karten (Anteil = Zeit, die davor verstrichen ist; Balken von 0,02 bis 1). Mittlere Abweichung des Balkens von der verstrichenen Zeit 5,4 → 0,6 Punkte (Köln), 4,7 → 0,8 (Greybox); größte Abweichung 12 → 1,4 Punkte. Die Phase hinter dem Ladebild (Gras, Vögel, Wetterprobe) hat eigene Stufen (`ErsteBilderAbwarten`: 0,784 / 0,79 / 0,925 bis 1). Die Kartenwerkstatt ist seit dem Nachtrag unten geeicht. Neu: Das Log zeigt je Abschnitt „Ladezeit: Balken <Anteil> „<Text>“ bei <ms>“; die Dauer eines Abschnitts ist der Abstand zur nächsten Zeile. | 07.11.2026 |
| Bild | `ladebilder/koeln.webp` (1664 × 928): Köln am Rhein mit Dom-Baustelle, Kran und Schiffen, aus Qwen-Image 2512 + holzschnitt_v1 (Ablauf `docs/assets/prompts/ladebilder.md`). Es füllt das Fenster (zugeschnitten, bei sehr breiten Fenstern oben und unten beschnitten), in einem Holzrahmen. Die acht quadratischen Platzhalter entfallen. Drei Entwürfe liegen beim Nutzer zur Auswahl. | 07.11.2026 |
| Tipps | `ladetipps.json`: 30 Tipps, alle aus dem Spielbuch (Wirtschaft, Hafen, Stände). Unten auf einer Pergamenttafel über dem Balken. | 07.11.2026 |
| Bilder | `--ladebildfotos=<ordner>` speichert den Ladebildschirm bei 10, 50 und 90 % des Balkens. | 07.11.2026 |
| Nachträge (Integration, NAS-Klicktest) | Der Tipp wechselt nach echter Zeit (`Time.GetTicksMsec`): während der Abschnitte blieb `delta` klein, auf der NAS wechselte er in 20 s nie. `--ladebildfotos` holt das 90-%-Bild beim Schließen nach (der Balken erreicht 90 % oft nicht vorher). Tipps ohne „✗ ⚠ ▲ ▼“ (fehlen der Text-Schrift, Kästchen). | 07.11.2026 |

### Ladebalken der Kartenwerkstatt geeicht (Branch phase5/werkstatt-ladebalken)

| Thema | Entscheidung | Datum |
|---|---|---|
| Messung | `--kartenwerkstatt=koeln` und `=greybox` mit `--ladezeit=1`, je 3 Läufe vorher und 6 nachher (Vulkan, Grafikkarte der NAS, `-p:Optimize=true`; die NAS war durch andere Läufe belegt, Load 6–8, darum zwei Nachher-Sätze). Sollwert = `0,02 + 0,98 × verstrichen / Gesamtdauer` (Gesamtdauer von „Die Reise beginnt“ bis „Ladebild schließt“: Köln 15–26 s, Greybox 15–30 s), Anteil je Abschnitt = Sollwert an seinem Beginn, gemittelt über die Läufe und beide Karten (wie bei den Spiel-Anteilen). | 08.11.2026 |
| Neue Anteile | Entwurf ausrollen 0,03 → 0,077; Gelände (`Durchlaufen` von 0,09 → 0,106); Häuser 0,228 → 0,202; Wege 0,457 → 0,422; Wald und Felder 0,462 → 0,445; Bäume 0,585 → 0,483; Mauer 0,587 → 0,493; Fluss 0,590 → 0,499; Ende des Abschnitts („Werkzeug wird bereitgelegt“) 0,60 → 0,532; erstes Bild 0,66 → 0,777 (siehe unten). In `Stadtansicht.Kartenwerkstatt.cs` sind die Anteile der Schritte relativ zum Weg von 0,106 bis 0,532 (0 / 0,225 / 0,742 / 0,796 / 0,885 / 0,908 / 0,923). Die alten Werte kamen von Köln vom 29.10. und liefen zu schnell voran (Wald und Bäume nahmen 0,5 Balken, kosteten aber 1,2 s). | 08.11.2026 |
| Abweichung | Mittlere Abweichung des Balkens vom Sollwert an den Abschnittsgrenzen (ohne das erste Bild), Punkte: **Köln 4,3 → 1,6, Greybox 6,0 → 3,0** (größte 8,6 → 2,6 bzw. 11,7 → 4,7; in den ruhigen Läufen unter 1,5). Über die ganze Zeit gerechnet (Balken stückweise konstant) 10,0 → 8,7 bzw. 10,2 → 9,3, größte 33,6 → 23,8 bzw. 33,6 → 26,4. | 08.11.2026 |
| Das erste Bild | In der Werkstatt dauert das erste Bild hinter dem Ladebild 8–11 s (Köln; Greybox 7–9 s, 45 % der Gesamtzeit), weil Felder (`WerkstattAktualisieren` 5 s), Wegeschicht (2 s) und Gras (1,4 s) erst hier rechnen; der Balken steht darin still. Seine Stufe steht deshalb auf dem Sollwert in der Mitte des Bildes (0,777), nicht an seinem Anfang (0,555): größte Abweichung 44 → 24 Punkte. Der Abschnitt davor ist unverändert. Wer den Balken dort wirklich gleichmäßig will, muss diese Arbeit in `EntwurfZeigenSchritte` oder `Stadtansicht.WerkstattAktualisieren` in Abschnitte teilen (Felder und Wegeschicht als eigene Schritte) – eigener Auftrag. | 08.11.2026 |

### Maus: nichts geht durch Fenster, Hilfe-Zeiger nur bei Tooltip (Branch fix/maus-durchgriff)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache Fragezeichen | Godot machte beim Setzen der Zeigerbilder (`SetCustomMouseCursor` für Pfeil, Hand, Hilfe nacheinander) die zuletzt bzw. mittig gesetzte Form zur aktuellen, bis sich die Maus wieder bewegte: nach jedem Wechsel des Zeigerzustands (z. B. am Rand eines Knopfes im Hauptmenü) blitzte kurz das Fragezeichen auf. Kein Steuerelement hatte dort einen Tooltip. | 10.11.2026 |
| Lösung Zeiger | `Mauszeiger.Anwenden` merkt die Form vorher und stellt sie nach dem Setzen wieder her. Das Fragezeichen trägt der Hilfe-Platz nur, wenn `Tooltips.QuelleFinden` für das Steuerelement unter der Maus (und dessen Eltern bis zum ersten mit `MouseFilter Stop`) einen nicht leeren Tooltip liefert; sonst trägt er das Bild des Pfeils. Die Suche steht jetzt öffentlich in `Tooltips` und wird von beiden benutzt. | 10.11.2026 |
| Ursache Durchgriff | Container und Beschriftungen haben `MouseFilter Pass`; was kein Knopf verbrauchte (Rand, Abstand zwischen Knöpfen, Text), kam in `Stadtansicht._UnhandledInput` an und zoomte oder wählte ein Gebäude – auch hinter dem Hauptmenü. | 10.11.2026 |
| Lösung Durchgriff | `Stadtansicht.MausUeberOberflaeche` (Innentafel oder `GuiGetHoveredControl` nicht leer): Drücken und Rad der Maus erreichen die Welt (Auswahl, Bauen, Raum, Ego-Wahl, Kartenwerkstatt-Werkzeuge, Zoom, Ziehen) nur über freier Welt; Loslassen geht immer durch. `FreieKamera` ebenso (außer bei gefangener Maus). Neue Fenster brauchen keinen eigenen Schutz. | 10.11.2026 |

### Werkstatt-Pinsel: Fehlerliste nach dem Strich, Ladebalken mit Vorwärmen (Branch phase5/werkstatt-pinsel-fluessig)

| Thema | Entscheidung | Datum |
|---|---|---|
| Fehlerliste | Kopf und Fehlerliste der Werkstatt (`Auffrischen`, mit der vollen Prüfung) frischen während eines Pinselstrichs (Gelände, Boden, Fels) und 0,3 s danach nicht auf, sondern merken es sich (`_auffrischenNachStrich`) und holen es in `_Process` nach (`Stadtansicht.WerkstattPruefungAufschieben`). Vorher rechnete jeder Tupfer die ganze Prüfung und baute bis zu 150 Knöpfe neu (Köln 12–40 ms je Tupfer). Rückgängig-Knopf und „ungespeichert“ stehen damit erst nach dem Strich neu. Einzelheiten und Messung in `darstellung.md` („Werkstatt-Pinsel malen ohne Ruckeln“) | 09.11.2026 |
| Ladebalken | Neuer Abschnitt nach den Tafeln: 0,56 „Die Pinsel werden ausgewaschen …“ (`Stadtansicht.WerkstattVorwaermen`, Köln 76 ms, headless gemessen mit `--ladezeit=1`); die übrigen Anteile bleiben (0,532 Tafeln, 0,777 erstes Bild) | 09.11.2026 |
| Messung | Startoption `--pinselmessung=<datei.md>` (`Kartenwerkstatt.Pinselmessung.cs`): malt nach dem Laden mit jeder Pinselart einen Strich aus 30 Tupfern, legt dazu einen Weg und eine Bauzone an, schreibt die Tabelle und beendet das Spiel. Nachtrag (Branch phase5/pinsel-nacharbeit): die Spalte „übriges Bild“ zählt eingerückte Teile (stecken in einem äußeren) nicht mehr doppelt und wird nicht mehr negativ; neu Rechenzeit des Hauptfadens je Bild (Linux), Spalten „über Leerlauf“, Spitzenbilder danach mit ihren größten Teilen, `--pinselmessung-nur=` | 09.11.2026 |
| Messung | Startoption `--pinselmessung=<datei.md>` (`Kartenwerkstatt.Pinselmessung.cs`): malt nach dem Laden mit jeder Pinselart einen Strich aus 30 Tupfern, legt dazu einen Weg und eine Bauzone an, schreibt die Tabelle und beendet das Spiel | 09.11.2026 |

### Kartenwerkstatt: Felspinsel P3 – alle Regler in der Tafel (Branch phase5/fels-k-p3, PR folgt)

| Thema | Entscheidung | Datum |
|---|---|---|
| Pinsel | Streuen: Radius, Dichte, **Abstand** (0–10 m, „dicht an dicht“ bei 0), Größe und Streuung mit der Zeile „Größe … bis … ד darunter (Zufallsbereich Größe ohne neues Feld), Einsinken, **Einsinken ±** (0–50 %, Vorgabe 5 %), Neigung, Häkchen wie bisher. Stempel ohne Radius, Dichte und Abstand | 09.11.2026 |
| Erweitert | Neuer Abschnitt **Erweitert**, zu Beginn zugeklappt: Bereiche von–bis mit Häkchen für Drehung, Kippen (X), Rollen (Z), Breite, Höhe, Tiefe, Höhenversatz (`BereichZeile`: Häkchen, zwei Zahlenfelder; ohne Häkchen null = Verhalten von vorher) und „Neigung bis“ (Häkchen, Grad) | 09.11.2026 |
| Zugeklappt bleibt zu | `Kartenwerkstatt._abschnitteZu` merkt sich zugeklappte Abschnitte je Überschrift über den Neuaufbau der Tafel hinweg (eigene Wahl; vorher ging jeder Abschnitt beim Neuaufbau wieder auf). „Erweitert“ steht zu Beginn darin | 09.11.2026 |
| Filter | Unter dem Filter (Steigung, Boden) die Zeile **Höhe** (Bereich in Metern, −20 … 60) für alle Felsarten | 09.11.2026 |
| Radierer | Abschnitt **Formen** mit „Nur diese Formen“ und den Formen; Regler **Ausdünnen bis** (0 = „aus: alles weg“, bis 80 %) statt eines eigenen Werkzeugs (wie „Erase Density“ in Unreal; eigene Wahl: keine neue Palette, kein neues Symbol) | 09.11.2026 |
| Neu verteilen | Tafel mit Formen und „Nur diese Formen“, Radius, Häkchen „Neu würfeln:“ (Größe, Achsen, Drehung, Kippen, Rollen, Höhe, Einsinken, Neigung), den Reglern für die Werte, „Erweitert“, Filter; bei einer Auswahl der Knopf „Auf die Auswahl anwenden (n)“. Die Tafel eines gewählten Stücks hat „Neu verteilen“ mit denselben Häkchen (`FelsWurfHaken`) | 09.11.2026 |
| Texte | Palette: „Neu verteilen“, Tooltip des Radierers mit Ausdünnen; Tastenhilfe unten: Umschalt radiert beim Streuen, Ausdünnen, Neu verteilen | 09.11.2026 |
| Startoptionen | `--werkstatt-fels=` kennt `pinsel:<feld>=<wert>,…`, `ausduennen:<radius>,<dichte>,…`, `verteilen:<werte>[,<radius>,…]` (STARTOPTIONEN); die Pinselmessung misst „Neu verteilen“ und „Ausdünnen bis 10 %“ mit | 09.11.2026 |
| Offen | Kein Bild der Tafel (Godot nur headless); Breite der Bereichszeilen (Häkchen + zwei Zahlenfelder) bei 1280 px ungeprüft | 09.11.2026 |

### Hofstellen im Startmenü und in der Kartenwerkstatt (PR folgt, Branch phase5/hofstellen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Startmenü | In „Euer Oberhaupt“ nach dem Startberuf die Zeile **Hofstelle**: „Zufall“ (Vorgabe) und je Start-Hofstelle der gewählten Karte „<Name> – <m> m zum <Markt>“ (`Hofstellenvergabe.Angebot`, nur beim Wechsel der Karte gerechnet, `HofstellenWahlFuellen`); ohne Hofstellen entfällt die Zeile; `NeuePartie.Hofstelle` null bei Zufall; Startplatzvergabe „Vorgabe“ wird im Menü nicht angeboten | 09.11.2026 |
| Kartenkachel | Statt „Werkstattplätze“ „Hofstellen: <Start> zum Start, <frei> frei“ (frei = alle Hofstellen minus Spieler und Rivalen); Karten ohne Hofstellen zeigen weiter die Werkstattplätze | 09.11.2026 |
| Startoption | `--hofstelle=<kennung oder zufall>` (Hauptszene.cs) | 09.11.2026 |
| Werkzeug Hofstelle | Eigener Werkzeugwert `Werkstattwerkzeug.Hofstelle`, erster Eintrag der Gruppe Gebäude. Umriss beider Plätze: der Werkstattplatz mit dem gewöhnlichen Umriss samt Prüfung, der Wohnhausplatz als zweiter Umriss mit eigener Prüfung (`Stadtansicht.Kartenwerkstatt.Hofstelle.cs`); die Lagen rechnet die Oberfläche nur für die Vorschau, gesetzt wird im Kern (`HofstelleSetzen`) | 09.11.2026 |
| Eigenschaften | Gruppe „Hofstelle“ bei Werkstatt- und Wohnhausplätzen (`Kartenwerkstatt.Hofstelle.cs`): Name, Haken Startplatz, auflösen, löschen; ohne Hofstelle Hinweis und „Hofstelle bilden“ mit dem nächsten freien Platz der anderen Art (einfachste Lösung, kein Wählen) | 09.11.2026 |
| Tafel Start | Zeile „Hofstelle“ für Spieler und jedes Haus (alle Hofstellen der Karte, genutzte vorgewählt, belegte anderer Häuser ausgegraut); Wohnhaus, Startplatz und Betriebe bleiben | 09.11.2026 |
| Bauzonen | Haken „nur Werkstätten“ bleibt, Tooltip „Veraltet – besser eine Hofstelle“ | 09.11.2026 |
| Startoption Werkstatt | `--werkstatt-hofstelle=x,z[,grad[,start]]` (STARTOPTIONEN); Umriss mit `--werkstatt-umriss=hofstelle,x,z[,grad]` | 09.11.2026 |

### Hofstellen: Hafentafel, Kamera-Start, Startbrief (Branch phase5/hofstellen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hafentafel (N7) | Bei ruhendem Schiffshandel nennt sie den Hafen-Aufschlag für Ausfuhrwaren (`schiffshandel.hafenAufschlag` über `Schiffahrt.Daten`, nur mit `karrenZumHafen`) und zeigt die Ausfuhrwaren (Waren, die eine ferne Stadt kauft) als Warenzeichen mit Tooltip „Ausfuhrware, +3 % am Hafen“; ist der Hafen zu, steht „Aufschlag entfällt solange“, die Zeichen sind weg. Keine neue Kern-Abfrage nötig | 10.11.2026 |
| Kamera-Start (N8) | Neue Partie: Kamera sofort (ohne Fahrt) zwischen Werkstatt und Wohnhaus des Spielers (`Stadtansicht.KameraAufHofstelle`, `Hauptszene.KameraAufEigenenHof`), auch bei gelosteter Hofstelle. Ein Spielstand speichert keine Kamera (Kern, `Speicherstand.cs`); Laden und Probepartie behalten den Blick der Karte; `--blick` geht vor | 10.11.2026 |
| Startbrief (N10) | Der vorhandene Start-Hinweis (Brief des Haushofmeisters) sagt „Eure Werkstatt hat einen Lehrling – im Personalbuch stellt Ihr weitere ein.“, als Dieb „Euer Unterschlupf“, als Gardist „Euer Wachhaus“ (Beruf des Startbetriebs); abschaltbar mit der Meldungsart „Personal“ (Aus oder Nur Verlauf, Vorgabe Siegel zeigt ihn) | 10.11.2026 |

### 3D-Handschuh als Mauszeiger (Branch phase5/handschuh3d-einbau, Pixal3D v6)

| Thema | Entscheidung | Datum |
|---|---|---|
| Weg | Pixal3D-Hand (v6, `game/assets/modelle/zeiger/handschuh_zeiger.glb`, Skripte `tools/modelle/handschuh/`) statt des Blender-Entwurfs (`phase5/handschuh3d`, nicht gemergt, nur Verhaltens-Vorbild). Die 2D-Zeiger bleiben als Rückfall. | 10.11.2026 |
| Bühne | `HandschuhZeiger`: `CanvasLayer` 128, `SubViewport` mit eigener Welt, durchsichtigem Grund, MSAA 4× und doppelter Auflösung, zwei Lichter und Umgebungslicht, Umriss-Hülle der .glb (ihre Flächen sind schon nach innen gedreht, Culling Back genügt, Material ohne Licht). `TextureRect` mit `MouseFilter Ignore`; Tasten nur über `Input` abgefragt; `MausUeberOberflaeche` und Klickweitergabe unverändert. | 10.11.2026 |
| Haltungen | Ruhe, Zeigen (über Anklickbarem), Greifen (Taste gedrückt und mehr als 8 px Weg), Tippen (linker Klick, nur aus Zeigen: aus Ruhe erst Übergang). Clips, Namen und Längen aus der Datei gelesen (`Uebergang_<von>_<nach>`), Ruhe, Zeigen, Greifen als Schleife Linear, Tippen mit Tempo 1,5. Logik ohne Godot in `HandschuhModell.cs`, getestet. Neigung nach Mausgeschwindigkeit (höchstens 11 Grad, Zeitkonstante 0,09 s). | 10.11.2026 |
| Zeigerpunkt | `Anker_Spitze` (am Knochen `finger2-3.R`) wird je Bild über `Skeleton3D.GetBoneGlobalPose` und die Kamera in Bildpunkte gerechnet, das Bild liegt so, dass sie auf der Mausposition liegt. | 10.11.2026 |
| Fragezeichen | `Hilfe_Marke` und Umriss nur sichtbar, wenn `Mauszeiger` einen Tooltip meldet (`Tooltips.QuelleFinden`, wie #411). | 10.11.2026 |
| Einstellung | „3D-Handschuh“ unter „Eigener Mauszeiger“ (Schlüssel `handschuh_3d`, Standard an), Startoption `--handschuh=0/1`. Gilt ab 48 px. Rückfall nur bei fehlender Datei; der Rückfall bei niedriger Bildrate ist wieder entfernt (11.11.2026, siehe unten). | 10.11.2026 |
| Godot-Import | Befund beim Import (headless, 4.7.2): `COLOR_1` (Faltenfarbe) wird nicht gelesen, nur `COLOR_0` (weiß); darum tauscht `glb_faltenfarbe.py` die Ebenen, und `VertexColorUseAsAlbedo` wird im Code gesetzt (der Import tut es nicht). Knöchelspuren sind Positionsspuren (laut `bewertung_v6`). Das Material hat keine Normalkarte (nur Farbtextur). | 10.11.2026 |
### Stammbaum und Hauschronik im Familienbuch (Branch phase5/stammbaum, PR folgt)

| Thema | Entscheidung | Datum |
|---|---|---|
| Reiter | Familienbuch (Taste F) mit den Reitern Familie / Stammbaum / Chronik; über Stammbaum und Chronik eine Hausreihe (Wappen, Name), alle Häuser der Stadt wählbar, auch erloschene und KI-Häuser. Der Reiter Familie bleibt das eigene Haus, wie bisher | 11.11.2026 |
| Stammbaum | Raster aus Blockbreiten (Person plus Eingeheiratete), Eltern über der Mitte der Kinder; gezeichnet in einem Steuerelement (`Baumzeichnung`), nur Lebende mit echtem Porträt (52 px, ruhend), Verstorbene mit gezeichnetem Grabstein – das hält große Häuser flüssig. Verschieben, Mausrad-Zoom 0,3 bis 1,6, Einpassen, „Zum Oberhaupt“, Zweige einklappen. Klick öffnet das Charakterfenster (`PortraetAnzeige.PersonOeffnen`) | 11.11.2026 |
| Kern-Ergänzung | `Familienbuch.Stammbaum` und `Familienbuch.Chronik` in `Familienbuch.Stammbaum.cs`: nur lesend, abgeleitet, kein Spielstand, keine Datenversion. Test `StammbaumTests` | 11.11.2026 |
| Chronik | Zwei Quellen: Personen (Gründung, Geburt, Tod, Erbfolge – für immer) und `Meldungsverlauf` des Hauses (Hochzeit, Ämter, Stand, Meisterprüfung, Geheimnisse, Entscheidungen, Anklage, Feuer – nur die letzten 500 Meldungen). 25 Einträge je Seite mit Porträt | 11.11.2026 |
| Herkunftswappen | Das Haus der Stadt mit dem Geburtsnamen, sonst `Wappen.AusName(Geburtsname)` (dasselbe Wappen wie überall) | 11.11.2026 |

### Domprediger-Oberfläche (Branch phase5/domprediger-ui, Prediger und Dom PR 3)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort | Abschnitt „Domprediger“ im Rathaus, Reiter Rat (`RatAnzeige.Dom.cs`), nach den Ämterwahlen: Inhaber, Konfession, Amtszeit bis, Bewerber, Knopf „Als Domprediger bewerben“ (Grund des Kerns grau daneben und als Tooltip), Kandidaten mit Punkten, eigene Stimme als Auswahl mit Vorgabe. Zusätzlich Zeile und Knopf in der Kirchenstube der eigenen Kirche. Gewählt statt eines eigenen Fensters, weil der Rat schon alle Wahlen zeigt. | 12.11.2026 |
| Punkte | „Punkte“ ist der Schnitt von `Domamt.Punkte` über alle Ratsherren der Stadt (der Kern kennt keinen Gesamtwert); in der Sitzung als Tooltip am Wahlknopf. Annahme der Oberfläche. | 12.11.2026 |
| Kollekte | Die Domkollekte steht im Jahresbericht unter „Außerdem“ (wie das Amtseinkommen) und in der Jahresrechnung der Berichtstafel, nicht in der Zeile „Gewinn“ (der Kern zählt sie nicht dazu). | 12.11.2026 |
| Startoption | `--domwahl=1` lässt die geeigneten Häuser (auch den Spieler) sich bewerben (in `docs/STARTOPTIONEN.md`). | 12.11.2026 |
| Offen | Infotafel am Stadt-Dom mit dem Domprediger und eigene Siegel für Wahl und Amtsende gehören zu darstellung bzw. Meldungen (der Kern meldet über `Meldungsart.Wahl`, Thema „Rat und Wahlen“). Das Amtssymbol gibt es nicht. | 12.11.2026 |

### Neue Partie: „Erweitert“ verbreitert die Tafel nicht mehr (Branch fix/kleinkram-1411)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | Die Wappenwahl je KI-Haus (`Hauptmenue.Besetzung.cs`, `KiZeilenBauen`) ist ein `OptionButton` mit `ClipText`, aber `FitToLongestItem` (Godot-Vorgabe an): Die längste Wappenbeschreibung setzte ihre Mindestbreite auf 672 px, die Zeile auf 920 px | 14.11.2026 |
| Behebung | `FitToLongestItem = false` nur an dieser Wappenwahl; sie bleibt mindestens 120 px und füllt die Zeile (ExpandFill), lange Beschreibungen werden abgeschnitten. Sonst nichts geändert | 14.11.2026 |
| Beleg | Headless-Messung (temporär, nicht eingecheckt) mit `--neuepartie=1`, Mindestbreite des Tafelinhalts vor/nach „Erweitert anzeigen“: vorher 716 → 972 px, jetzt 716 → 716 px. Kein Spielbild | 14.11.2026 |
### Zeiger-Symbole: Windrose und Messing-I (Branch phase5/zeiger-symbole, Nutzer 14.11.2026)

| Thema | Entscheidung | Datum |
|---|---|---|
| Windrose | Über einer verschiebbaren Fläche (`Mauszeiger.Art.Verschieben`: Form `Move` oder `Drag`, gesucht wie im Viewport nach oben; heute die Stammbaum-Fläche mit `Drag`, auf `fix/testbefunde-1` mit `Move` – beides gilt) steht die Messing-Windrose (vier Spitzen, kleiner Ring) am Platz des Fragezeichens. Das Fragezeichen hat keine Einblendkurve (sichtbar/unsichtbar), die Windrose genauso (`ZeigerMarken.Waehlen`); sie geht dem Fragezeichen vor. Gegenüber dem „?“ zum Betrachter gedreht (Spitzen genau oben/rechts/unten/links) und 0,12 m zur Kamera vorgezogen, damit die Hand sie nicht verdeckt (orthogonal: Lage und Größe gleich) | 14.11.2026 |
| Ziehen auf der Fläche | Die Hand zeigt weiter (keine Faust), wie beim Auswahlrechteck; das gilt vom Drücken über der Fläche bis zum Loslassen, auch wenn die Maus sie verlässt | 14.11.2026 |
| Messing-I statt Haltung Text | Über Textfeldern (Form `Ibeam`, auch in Popups und Dialogen: der `HandschuhSpiegel` des Fensters meldet es) schrumpft die Hand um die Fingerspitze bis weg, dann wächst ein römisches I aus Messing (Serifen oben und unten, schmaler Balken, Höhe etwa eine halbe Zeigergröße); beim Verlassen umgekehrt. Je Richtung 0,1 s Smoothstep (Nutzer 14.11.: doppelt so schnell wie zuerst 0,2 s; `SymbolWechsel`, ein Weg 0..2, Umkehr ohne Sprung, nie beides sichtbar). Zeigerpunkt ist die Mitte des I-Balkens, gewechselt wird, wenn beides weg ist. Das I steht ohne Neigung an der Kamera | 14.11.2026 |
| Haltung Text entfernt | `HandPose.Text`, `Anker_Text`-Nutzung, `TextGewichtZeit`, `PoseDrehungGrad`, `AufrechtDrehungGrad`, `FingerBildwinkelGrad`, `HandschuhZeiger.Text.cs` und ihre Tests sind weg. Die neun Text-Clips bleiben in `handschuh_zeiger.glb` (Datei unverändert; sie kosten etwa 45 KB Animationsdaten von 5,2 MB, knapp 1 %; Entfernen lohnt nicht) | 14.11.2026 |
| Material | Messing aus `tuerschloss_zeiger.glb` (Normalkarte gleich, Farbtextur mit denselben Patina-Flecken), aber je Kanal aufgehellt auf das Mittel 0,50/0,33/0,10 (linear): in der Schloss-Helligkeit verschwand die Windrose vor dem dunklen Leder. Umriss-Hülle wie beim Schloss (3,6 mm im Bild) | 14.11.2026 |
### Meldungen und Pause (Branch phase5/meldungen-pause)

| Thema | Entscheidung | Datum |
|---|---|---|
| Pause am Jahresende | Im Einzelspiel ruht die Zeit zwingend über die Haltegründe des Takts (kern.md, „Haltegründe im Taktgeber“): vom Jahreswechsel bis zum Ende der Szene „Ratssitzung“, dann „Jahresbericht“, solange er offen ist; danach läuft die Zeit im alten Tempo weiter. `ZeitHalteAbgleichen` (Hauptszene.Ratssitzung.cs) leitet die Gründe jedes Bild aus dem ab, was offen ist; jeder Wechsel steht im Log („Zeit: angehalten (…) – Haltegründe: …“). Pause- und Tempoknöpfe sind gesperrt (Tooltip nennt den Grund), Leertaste und Zifferntasten wirkungslos (Log „Zeit: Taste wirkungslos“). Gilt auch für den selbst geöffneten Jahresbericht | 14.11.2026 |
| Gericht | Der Gerichtstag hat keine eigene Szene (der Kern hält ihn in der Jahresabrechnung vor der Sitzung ab, sein Ergebnis steht im Jahresbericht); er ist damit in „Sitzung → Jahresbericht“ enthalten. Der Gerichtssaal (Tafel, selbst geöffnet) hält nicht an | 14.11.2026 |
| Stimmrunde (#459) | Nutzer 14.11.2026: Im Einzelspiel hält die Stimmrunde die Zeit über den Haltegrund „Stimmrunde“ an (statt der gewöhnlichen Pause), bis „Fertig“ (`StimmrundeAnzeige.FertigDruecken`); Reihenfolge Stimmrunde → Ratssitzung → Jahresbericht → weiter im alten Tempo, Tasten und Knöpfe gesperrt. Mehrspieler unverändert (läuft bei laufender Zeit). Die Regel steht im Kern (`Zeithalt.Gruende`/`Abgleichen`). Startoption `--stimmrundefertig=<Sekunden>` drückt „Fertig“ von selbst (Klicktest ohne Maus) | 14.11.2026 |
| Eigene Pause | Spielmenü, Entscheidungsbrief und „Letzte Ratssitzung ansehen“ merken sich nur die eigene Pause (`Takt.Spielerpause`), damit nach dem Schließen kein Haltegrund als Pause hängen bleibt | 14.11.2026 |
| Verlauf: Befund | Schon da (Stufe 1 und 2): Reiter „Verlauf“ im Bericht, 3000 Meldungen der Sitzung, die letzten 500 des Kerns im Spielstand (Minute, Text, Art, Haus, Ort) – nichts fehlt im Spielstand, keine Datenversion; Klick nur bei Meldungen des Kerns mit Ort, Haus oder Person | 14.11.2026 |
| Verlauf: ergänzt | Art als Text in jeder Zeile („1401 · 08:15 · Diebstahl: …“); Klick auch ohne „Hinsehen“-Ziel über den Knopf des Briefs der Art (`BriefAnzeige.ZielText`, `BriefZiel`); Knopf „Verlauf“ immer ganz rechts an der Siegel-Ecke (öffnet den Bericht auf dem Reiter). Aussehen über `game/scenes/meldung_thema.tres` (`MeldungStil`, Variante `MeldungVerlaufKnopf`, Maß `verlauf_breite`) | 14.11.2026 |
| Zentrale Einblendung | `EinblendungAnzeige`: Jede Meldung der Stufe **Siegel** oder **Brief** (dieselbe Wahl je Art in Einstellungen → Meldungen, keine neue Einstellung) erscheint zuerst groß mittig am unteren Rand über der Leiste (Siegel des Themas, Art, Text, höchstens drei Zeilen), steht und wandert verkleinert in die Ecke; erst dann erscheint das Siegel (ein neues bleibt bis dahin unsichtbar und springt auf) bzw. geht der Brief auf. Stufe **Verlauf** und **Aus**: keine Einblendung. Die Stufe bestimmt Größe und Dauer: Brief größer und länger (4 s) als Siegel (2,5 s). „Siegel und Briefe bewegen“ aus: ohne Einblenden und Wandern. Auch Stillstand, Nacht- und Jahresbericht-Brief, Start-Hinweis | 14.11.2026 |
| Einblendung: Reihe | Nacheinander; warten schon vier, kommt die nächste ohne Einblendung gleich in die Ecke (keine Flut, z. B. beim Laden oder Jahreswechsel). Während Innentafel, Ratssitzung, Jahresbericht oder Entscheidungsbrief offen sind, ist sie unsichtbar und die Reihe wartet | 14.11.2026 |
| Einblendung: Thema | Alles Aussehen und alle Zeiten in `meldung_thema.tres`: Varianten `MeldungEinblendungSiegel`/`…Brief` (Pergament, schwarzer Umriss, versetzter Schatten), `MeldungEinblendungArt…`, `MeldungEinblendungText…`, `MeldungEinblendungReihe`; Maße `einblendung_breite_…`, `einblendung_siegel_…`, `einblendung_zeilen`, `einblendung_abstand_unten`, `einblendung_einblenden_ms`, `einblendung_stehen_siegel_ms`/`…brief_ms`, `einblendung_wandern_ms`, `einblendung_endgroesse_prozent`, `einblendung_hoechstens_wartend` | 14.11.2026 |
| Einblendung: ruht (NAS-Klicktest) | Zwei Mängel behoben: Die Einblendung lag unter dem Brief-Fenster (es kommt später in den Baum) – gewählt **Warten, bis der Brief zu ist**, statt sie über alle Fenster zu legen (das hätte sie auch über Spielmenü und Hilfe gezogen). Und sie stand neben offenem Bericht weiter sichtbar. Jetzt ruht sie bei offenem Brief, Entscheidungsbrief, Bericht (rechts), Jahresbericht, Stimmrunde, Ratssitzung, Innentafel, Spielmenü, Einstellungen, Hilfe und jedem großen Fenster in der Mitte (`Fensterrahmen.MittigOffen`). Ruht sie, ist sie unsichtbar, eine laufende hält mitten im Einblenden oder Wandern an (Tween pausiert) und geht danach dort weiter; keine Meldung geht verloren. Logik ohne Godot in `Einblendungsreihe.cs` (`EinblendungsreiheTests`, in der Tests-csproj verlinkt) | 14.11.2026 |
### Fehlerpaket 1: Testbefunde des Nutzers (Branch fix/testbefunde-1)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wertmarkierung | Im Tooltip-Text färbt `{{+12 %}}` den Wert in der Wertfarbe des neuen Tooltip-Themas `game/scenes/tooltip_thema.tres` (Pseudo-Typen `TooltipTafel`, `TooltipFarben`, `TooltipMasse`: Flächen, Farben `gold`, `hell`, `verweis`, `wert`, Maße Schrift, Titel, Breite). `Tooltips.cs` entschärft weiter alles andere; nur dieses Zeichenpaar und `[[…]]` werden Auszeichnung. Die Talent- und Beförderungs-Tooltips nutzen es. | 14.11.2026 |
| Innentafeln bauen sich neu | Ursache: `InnenTafel.Aktualisieren` baut die Tafel neu, sobald sich ihr Stand-Text ändert (Produktion: Fortschritt in Zwanzigsteln; Personal: Laune u. a.): gemessen headless mit `--tempo=8 --startstunde=9` rund 2,4 Neuaufbauten je Sekunde (Produktion) und 2,0 (Personal). Jeder Neuaufbau gab alle Steuerelemente frei – Tooltips, Hover und die offene Produktauswahl verschwanden. Jetzt: Neuaufbau wartet, solange eine Auswahlliste (PopupMenu) offen ist; ein offener Tooltip wird nach dem Neuaufbau an das Steuerelement derselben Stelle gehängt (`Tooltips.QuellePfad`/`QuelleWiederfinden`) und frischt seinen Text jedes Bild aus der Quelle auf (`Auffrischen`); die Marktpreise der Waren stehen im Stand, damit Waren-Tooltips neue Zahlen bekommen. Der Mauszeiger kennt offene Auswahllisten als anklickbar (`Mauszeiger.PopupUnterMaus`). | 14.11.2026 |
| Tooltip und Handschuh | `TooltipLage` (ohne Godot, getestet) hält den Tooltip außerhalb des Zeigers: rechts neben dem Bild der Hand, sonst darunter, links, darüber. Das Rechteck kommt aus `HandschuhZeiger.BildRelativ` (Bild der Hand, Zeigergröße × 2, relativ zur Maus) bzw. beim 2D-Zeiger aus der Zeigergröße; es ist das ganze Bild, also vorsichtig groß. | 14.11.2026 |
| Marktplatz | Der Klick öffnet das Marktfenster und schließt die Kurzinfo daneben (`AuswahlSchliessen`). | 14.11.2026 |
| Kopfleiste | Ein Klick auf Porträt und Leiste öffnet das Familienfenster; das Wohnhaus öffnet man über das Gebäude. | 14.11.2026 |
| Stammbaum | Die Fläche hat `CursorShape.Move` (✥ des Systems). Mit 3D-Handschuh blendet `Mauszeiger.UnsichtbarSetzen` Move und Drag aus: dort zeigt die vorhandene Faust (Greifen) das Ziehen. Die 2D-Hand hat kein Ziehbild. | 14.11.2026 |
| Beförderung | Der Knopf nennt die AP („· 1 AP“, aus `aktionspunkte.kosten`), der Tooltip „Kostet 1 Aktionspunkt“; zu wenige AP sperren ihn mit Hinweis (`UiHilfe.ApKosten`). | 14.11.2026 |
| Knopf „…“ | Nicht entfernt: Er ist der einzige Weg zu Ausbau, Verkaufen bzw. Pacht kündigen (und bei Umlandbetrieben zu Personal, Förderung, Karren). | 14.11.2026 |
| Waren-Tooltip Gewinn je Stück | Zeigt die Rechnung des Kerns: Erlös = Marktpreis × Verkaufsfaktor (Verhandeln und Lebensweg) [× Hafenaufschlag], Lohn und Unterhalt je Stück = Jahresbetrag ÷ Stück im Jahr. Lexikon „Unterhalt“ erklärt die Umlage. | 14.11.2026 |

### Erweitert: vergebene Wappen gesperrt (Branch fix/testbefunde-1, Antwort des Nutzers)

| Thema | Entscheidung | Datum |
|---|---|---|
| Sperre | Im Wappenfeld jeder KI-Zeile von „Erweitert“ sind die Vorlagen ausgegraut (Tooltip „Schon vergeben an <Haus>“), die ein Haus der Karte, ein anderes Haus der Partie oder der Spieler trägt. Sie wird bei jeder Wahl, jeder Änderung der KI-Zahl und jedem Wappen des Spielers neu gesetzt (`KiWappenSperren`); wählt ein anderes Haus ein anderes Wappen, ist das alte Kartenwappen wieder frei. Die Vorabprüfung kennt die Kartenhäuser jetzt auch für den Spieler („Das Wappen führt schon …“). Die Meldung des Kerns bei einem trotzdem auftretenden Duplikat bleibt. | 14.11.2026 |
| Knopf „…“ (Punkt 8) | Noch offen: hinter „…“ liegt nicht nur Ausbau und Verkaufen, sondern die ganze Verwaltung (Personal mit Einstellen, Förderregler, Karrenliste, Gaststube, Wache, Geldleihe, Diebe, Kirche, Domprediger); das sind keine einzelnen Knöpfe. Empfehlung siehe Bericht. | 14.11.2026 |

### Ausbau und Verkaufen als Knöpfe der Kurzübersicht (Branch fix/testbefunde-1, Entscheidung Nutzer Variante a)

| Thema | Entscheidung | Datum |
|---|---|---|
| Knöpfe | „Ausbau: …“ und „Verkaufen …“ bzw. „Pacht kündigen …“ stehen als zweite Knopfreihe unter „Hineingehen · Einrichtung · …“ (`BetriebsVerwaltung.KnoepfeAuslagern`); sie sind dieselben Knöpfe wie vorher im Untermenü (gleiche Rückfrage, gleiche Sperren und Tooltips) und stehen dort nicht mehr. Welche erscheinen, regelt `BetriebsKnoepfe` (ohne Godot, `BetriebsKnoepfeTests`): Ausbau nur in der Stadt, mit Meistergraden und wenn die Art einen Ausbau hat; Verkaufen immer. Die Zeile „Stufe …“ des Ausbaus bleibt als Auskunft unter „…“. „…“ bleibt für den Rest der Verwaltung; die volle Aufteilung kommt mit dem Neudesign. | 14.11.2026 |
| Breite | Die Kurzübersicht ist rund 394 px breit. Reihe 1 (Hineingehen, Einrichtung, …) braucht mindestens 277 px; beide Knöpfe in einer Reihe passten nicht, darum Reihe 2. Die Texte sind mit `ClipText` gekürzt (Mindestbreite je Knopf 20 px), Entschieden (Nutzer): Der Ausbau-Knopf heißt „Ausbau (2.500 Gulden)“ (Betrag aus den Daten), der Stufenname steht als erste Tooltip-Zeile „Ausbau zu: …“. Gemessen headless: längste Beschriftung („Ausbau (12.500 Gulden)“, größter Betrag der Daten ist 5.000) 134 px bei Schrift 14, Knopfbreite 193 px: passt. | 14.11.2026 |
### Ratsbaum: Holzschnitt-Grafiken (Branch phase5/ratsbaum-grafik, PR 4)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auswahl | Je Motiv zwei Varianten aus ComfyUI (Qwen-Image 2512, LoRA holzschnitt_v1 Stand 2250, Stärke 1.0), der Nutzer wählte: Bürgermeister 1 (Stab und Schlüssel), Stadtrichter 1 (Schwert und Waage), Kämmerer 2 (Truhe), Stadthauptmann 2 (Helm und Schild), Marktmeister 1 (Waage), Gefängniswärter 1 (Schlüsselbund), Zöllner 2 (Fass); Pergament 2, Spruchband 1, Linie 2. Prompts und Seeds: `docs/assets/prompts/ratsbaum.md`. | 14.11.2026 |
| Dateien | `game/assets/oberflaeche/ratsbaum/`: `amt_<amt>.png` (256 x 256, durchsichtig), `ratsbaum_pergament.png` (1024 x 768, mit Zierrahmen, unverändert), `ratsbaum_spruchband.png` (512 x 192, durchsichtig, **leer**, die Beschriftung setzt das Spiel), `ratsbaum_linie.png` (124 x 54). Erzeugt von `tools/oberflaeche/ratsbaum_freistellen.py` aus den 1024-px-Rohbildern. | 14.11.2026 |
| Freistellen | Nur der mit dem Bildrand zusammenhängende Papierhintergrund wird durchsichtig (Abstand zur Randfarbe höchstens 30 je Kanal), Staubflecken unter 150 px verschwinden, der Rand wird einen Pixel nach innen gezogen und weich gemacht, Randfarben aus dem Inneren fortgesetzt (kein heller Saum); Verkleinern vormultipliziert (Lanczos). Weiße Innenflächen (Waagschalen) bleiben. Geprüft auf hellem und dunklem Grund bei 256, 96 und 64 px. | 14.11.2026 |
| Linie | Das Seil ließ sich als Ganzes nicht nahtlos kacheln (sichtbarer Sprung). Gewählt: eine Seilwindung (124 px) als waagerecht wiederholbare Kachel, Naht über 24 px überblendet; im Spiel `TextureRect` mit `StretchMode.Tile` (kein 9-Slice nötig). Schräge Linien: Kachel drehen oder weiter `DrawPolyline` nutzen. | 14.11.2026 |
| Anbindung | `rat_thema.tres` hält die Bilder (Familie `RatBilder`, Seil-/Spruchfarben, `RatBaumFlaeche` = Pergament als 9-Slice, `RatSpruch`); `RatStil.Grafik`, `AmtZeichen`, `Pergament`, `Spruchband(text)`, `Seil(...)` bauen daraus. | 14.11.2026 |
| Wo sitzt was | **Porträt** des Inhabers bleibt das Hauptbild des Knotens (Entscheidung des Nutzers 14.11.2026). **Amtszeichen** klein (40 px, `knoten_amtszeichen`, Rand 4) oben rechts im Knoten, weil dort nur der kurze Amtsname steht; ein **freies Amt** zeigt sein Zeichen groß (72 px, `knoten_frei_zeichen`, so groß wie der Knoten erlaubt: 96 hätte die Knotenhöhe von 84 auf 108 getrieben) und blass (45 %, `knoten_frei_blass`) mit einem hellen „?“ darüber, statt des Schattens. Knotenhöhe wieder 84, Baum 624 x 402 wie vor der Änderung, Kammerbreite unverändert. **Pergament**: nur unter dem Baum (Reiter Ämter), nicht als Kammerhintergrund, weil die übrigen Texte hell auf dunkler Tafel stehen; Fläche 656 breit, unter den 676 der Kammer. **Seile**: `Line2D` mit der Kachel (`TextureMode.Tile`, Breite 14), weil es für jeden Winkel und jede Länge ohne Drehen geht; die Äste sind rechtwinklig, der Weg zum eigenen Amt golden getönt; `DrawPolyline` und die Farben und Maße `linie*` sind aus Code und Thema entfernt. **Spruchband** (Entscheidung des Nutzers 14.11.2026, Variante A): `RatStil.Spruchband(eltern, text)` hängt als **Titelband** über dem Text der Ratssitzung (`RatssitzungAnzeige`, Tagesordnungspunkt = `_titel`, mittig, Breite `spruchband_grafik_breite` 360, Höhe nach dem Bild 135; Schrift dunkel, Typ `RatSpruch` 17 pt im Thema; lange Titel werden nie abgeschnitten: `RatStil.SpruchTitel` bricht um (höchstens `spruch_zeilen_max` = 2 Zeilen) und verkleinert sonst bis `spruch_schrift_min` = 12 pt; Schriftfeld 266 px = Band ohne `spruch_rand_prozent` = 13 % je Seite. Gemessen: längster echter Titel „Antrag auf ein Bauvorhaben der Stadt“ 252 px, eine Zeile mit 17 pt; 58 Zeichen 2 Zeilen mit 17 pt, 77 Zeichen 2 Zeilen mit 16 pt, 113 Zeichen 3 Zeilen mit 12 pt). Das gebogene Band taugt nicht als 9-Slice-Fläche für das ganze Panel. Mindestgröße des Spruchband-Panels der Ratssitzung (ohne Textzeilen, headless gemessen) vorher 896 x 228, nachher 896 x 339 (+111, Breite unverändert; der Titel ist jetzt 135 statt etwa 28 hoch). | 14.11.2026 |

### Entwicklerfenster: Gebäude wählen (Branch phase5/feuer-gebaeudebrand)| Thema | Entscheidung | Datum ||---|---|---|| Blitz und Brand auf Klick | Knöpfe „Blitz auf Gebäude …“ / „Brand hier …“ im Reiter Darstellung, einmaliger Wählmodus mit Hinweis und Fadenkreuz, Esc bricht ab; siehe darstellung.md | 11.11.2026 |

### Rivalenwahl ohne Beruf (Branch phase5/kirchen-koeln, Prediger PR 1c)

| Thema | Entscheidung | Datum |
|---|---|---|
| Anzeige | Die Zeile „Rivalen“ im Hauptmenü nennt nur noch die Häuser („Eisenbart und Eichwald“), nicht mehr die Werkstatt der Karte in Klammern: Seit der Startaufstellung (Kern, jeder Beruf einmal je Partie) werden Beruf, Volk und Glaube der KI-Häuser zu Partiebeginn gelost, die Klammer stimmte nicht mehr. Tooltip: „Ihr Beruf, Volk und Glauben werden zu Beginn gelost.“ Gewählt statt „(Beruf zufällig)“ hinter jedem Namen, weil das nur Zeilen verlängert. Die Rivalen-Daten der Karten bleiben unberührt. (Überholt: Die Zeile „Rivalen“ ist durch „KI-Gegner“ auf der Seite „Neue Partie“ ersetzt, siehe oben.) | 11.11.2026 |
| Später | Mehrspieler: gewählte Berufe für die anderen sperren über `Startaufstellung.FreieBerufe` (Kern). | 11.11.2026 |

### Entscheidungsbrief (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Brief | `EntscheidungsbriefAnzeige` (Pergament wie `BriefAnzeige`, mittig über der Leiste, der gewöhnliche Brief bleibt rechts): Farbband und Siegel in „Entscheidungsviolett“ (`#7a3b5e`, eigenes Thema „entscheidung“ mit Feder), Porträt der Person (Forderungen der Unterwelt: Oberhaupt des Absenders), Beschreibung, Fristbalken mit Zahl („Noch 1:20 Std. …“, rot unter einem Viertel), ein Knopf je Wahl mit `Folgen` als Tooltip, „Später“, Blättern („Brief 1 von 3“, dringendste zuerst). Schließt nur über den Kern (die Hauptszene gleicht jedes Bild ab); bei „✗“ bleibt er stehen und zeigt den Grund. | 10.11.2026 |
| Pause | Nur im Einzelspiel (`Bote.Verzoegerung == 0`) und mit dem Haken „Bei Entscheidungen anhalten“ (Standard an), einmal je Frage und erst, wenn der Brief zu sehen ist; „Später“ lässt die Zeit weiterlaufen. Nie über Ratssitzung, Spielmenü, Einstellungen, Hilfe, Jahresbericht (Nutzer, 10.11.2026). | 10.11.2026 |
| Einstellung je Art | `Entscheidungseinstellungen` (Abschnitt `[entscheidungen]`): „Entscheidung“ oder „Automatisch“ (schickt `EntscheidungTreffen(nr, −1)`, danach nur ein Brief „Entschieden“). Standard „Entscheidung“; **Krankheit eines Kindes: Automatisch.** Der Kern trennt Kind und Oberhaupt nicht als Art, darum unterscheidet die Oberfläche über die Person (`Familienbuch.IstVolljaehrig`) und führt die Wahl `KrankheitKind` neben `Krankheit`. Schlägt eine automatische Antwort fehl, kommt die Frage als Brief. | 10.11.2026 |
| Feder-Siegel | Ein `Siegel` mit `Dauerhaft` (kein Rechtsklick, keine Frist), Zähler = offene Fragen, steht in der Ecke, solange der Brief nicht vorn liegt; Klick holt die beiseitegelegten Fragen zurück. Ton `meldung_entscheidung` (selbst synthetisiert, Protokollzeile). | 10.11.2026 |
| Frist verstrichen (selbst entschieden) | Läuft eine Frist ab (`Frist`, `Obergrenze`), kommt ein kurzer Brief „Frist verstrichen“ mit der gültigen Voreinstellung, damit nichts still entschieden wird; ausgenommen sind Antworten und hinfällige Fragen. Im Verlauf trägt jede Zeile der Art „Entscheidung“ eine kleine Feder. | 10.11.2026 |
| Mahnung | „Kredit aufnehmen“ öffnet die Banktafel (in der eigenen Werkstatt, wenn man nicht schon drin ist), „Betrieb verkaufen“ wählt den ersten eigenen Betrieb aus (Wegweiser, Nutzer 10.11.2026). Die Gauner-Tafel bleibt als zweiter Weg. | 10.11.2026 |

### Lexikon mit Bildern und Siegel im Verlauf (PR „Oberfläche: Siegel für die Geheimnisse“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bild-Baustein | `Begriff` hat das Feld `bilder` (Liste von `art:name` oder `art:name\|Tooltip`; Arten `geheimnis` = Siegel, `zug` = Medaillon, `ware` = Waren-Knopf). `LexikonAnzeige.BilderZeigen` setzt sie als Reihe (`HFlowContainer`) zwischen Gruppe und Text: Einzelbild 72 px, mehrere 64 px, über acht 44 px. Fehlt die Datei oder die Angabe, steht nur der Text; es entstehen keine neuen Bilder. | 10.11.2026 |
| Einsatz | „Geheimnisse“ zeigt die vier Siegel, „Charakterzüge“ alle 25 Medaillons (je mit Tooltip-Name), jeder Eintrag der Gruppe „Waren“ von selbst seinen Waren-Knopf (Titel = Warenname, `Lexikon.BilderVon`; Einträge wie „Rohstoff“ ohne Knopf bleiben bildlos). | 10.11.2026 |
| Verlauf und Jahresbericht | Im Verlauf (Reiter im Bericht) steht vor jeder Meldung mit `GeheimnisArt` das Siegel (22 px, Tooltip „Ein Geheimnis – Art“). Der Brief „Jahresbericht“ und der Nachtbrief tragen den Kern der Meldung in ihrer `Briefzeile`; `BriefAnzeige` setzt daraus bei Mehrzeilen-Briefen das Siegel vor die Zeile (und den Knopf „Hinsehen“, wo es ein Ziel gibt). Die Tafel `JahresberichtAnzeige` (Rangliste) hat keine Meldungen. | 10.11.2026 |

### Geheimnis-Siegel (PR „Oberfläche: Siegel für die Geheimnisse“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bilder | Vier runde Medaillen (128 px, Holzschnitt, KI wie die Lebensweise-Icons, Runde 2 der Entwürfe: Ehebruch zwei zerbrochene Ringe, Ketzerei brennender Scheiterhaufen mit Buch, Mord Totenkopf mit gekreuzten Dolchen, Schulden Geldbeutel auf offener Hand) in `game/assets/oberflaeche/geheimnisse/<art>.png`; Prompts in `docs/assets/prompts/geheimnis_siegel.md`, Lizenz „Alle Rechte vorbehalten“. | 09.11.2026 |
| Einsatz | Im Charakterfenster steht vor jeder Geheimniszeile das Siegel der Art (36 px, `CharakterAnzeige.GeheimnisSiegel`, mit Mipmaps; Tooltip: Beschreibung der Art). Fehlt die Datei, bleibt nur der Text. Test `GeheimnisSiegelTests`: für jede `Geheimnisart` PNG und Importdatei. | 09.11.2026 |
| Meldung und Brief | Der Kern gibt jeder Meldung über ein Geheimnis die Art mit (`Meldung.GeheimnisArt`, siehe kern.md „Geheimnis-Siegel in Meldungen“). Am Siegel der Ecke steht die Medaille (30 px) rechts neben dem Porträt (`Hauptszene.SiegelBild`; ohne Porträt allein unten links); ein Brief mit einer solchen Meldung trägt unten die Medaille (56 px) statt des gezeichneten Wachssiegels, ein Brief mit mehreren Zeilen sie klein vor der Zeile (30 px). Tooltip: Name und Beschreibung der Art (`BriefAnzeige.GeheimnisTipp`). Gemeinsames Bild `CharakterAnzeige.GeheimnisSiegelBild(art, groesse, tipp)`. | 09.11.2026 |
| Meldungsart „Geheimnisse“ (selbst entschieden) | Die Meldungen über Geheimnisse waren „Sonstiges“ und standen nur im Verlauf – ein Siegel hätte man nie gesehen. Neue Art `Geheimnis` in `meldungen.json` (Thema Gefahr, eigen Siegel, Stadt und fremd Verlauf, Absender „Euer Vertrauter“, Feld `"geheimnis": true`, keine Textmuster): `Meldungsordnung.Einordnen(meldung)` nimmt sie für Meldungen mit Art, die weder eine Art des Kerns noch ein Textmuster trifft (ein neues Geheimnis, Gerede, Beichte, der Satz zum Erpresserbrief, erpresste Ratsstimme, Bloßstellen, Unfriede im Haus). Urteile und Spitzelberichte bleiben bei Gericht und Spitzel (Jahresbericht), die Anzeige bei Gericht. In den Einstellungen wählbar wie jede Art. Zurücknehmen: die Stufe in `meldungen.json` auf `verlauf`. | 09.11.2026 |
| Hinterzimmer | Ein Erpresserbrief mit Geheimnis (`Geheimniswesen.ArtDesBriefes`) steht mit Medaille (56 px) links: „Erpresserbrief von X: … Schweigegeld, sonst kommt ein Geheimnis ans Licht.“ und „Er weiß: <Inhaber: Art>. Zahlt ihr, schweigt er und vergisst es. Zahlt ihr nicht, kann er es anzeigen oder in der ganzen Stadt bloßstellen.“ (`GaunerAnzeige.GeheimnisBrief`; vorher stand dort „sonst Anklage“ mit den Beweisen). Brief mit Beweisen unverändert. | 09.11.2026 |
| Startoption | `--erpresserbrief=<Ehebruch|Ketzerei|Schulden>[:Betrag]` (nur mit `--entwickler=1`): das erste andere Haus erfährt über `EntwicklerGeheimnis` ein Geheimnis eures Oberhaupts, bekommt Aktionspunkte (`EntwicklerAktionspunkte`) und schickt den Brief (`GeheimnisNutzen`) – alles Befehle des anderen Hauses; schreibt ins Log (`--erpresserbrief: …`, auch die Zahl der Siegel mit Geheimnis) und baut ein offenes Hinterzimmer neu auf. Headless geprüft: Brief mit Art, ein Siegel mit Geheimnis. | 09.11.2026 |

### Danksagung (PR „Oberfläche: Danksagung mit allen Lizenzhinweisen“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort und Aufbau | Knopf „Danksagung“ im Hauptmenü (`DanksagungAnzeige`), rollbare Menütafel in fünf Gruppen: Spiel, Engine & Bibliotheken, Klänge, Bilder & Modelle, Schriften; zweiter Knopf „Lizenztexte der Engine“ (Texte von Godot selbst). Menütafel im bisherigen Stil, noch nicht im Buch-/Schriftrollenstil (der Umbau steht aus). | 31.10.2026 |
| Daten | `game/daten/danksagung.json` wird von `tools/assets/danksagung_bauen.py` aus `tools/assets/danksagung_quelle.json`, der Freesound-Tabelle in `game/assets/audio/umgebung/HERKUNFT.md` und dem Protokoll gebaut; `protokoll_pruefen.py` (CI) wird rot, wenn Fremdmaterial fehlt oder die Datei veraltet ist. Ablauf: `docs/assets/README.md`. | 31.10.2026 |
| Namensnennung | CC BY, MIT, OFL und Apache mit Werk, Urheber, Adresse und Lizenz einzeln; CC0 (Kenney, Quaternius, ambientCG, Freesound-Urheber) als freiwilliger Dank. Wortlaut „mit Unterstützung von Claude (Anthropic)“ ist ein Vorschlag, der Nutzer entscheidet. | 31.10.2026 |

### Holzschnitt-Platzhalter im Ladebildschirm (PR #…, ersetzt durch das Köln-Bild, siehe unten)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bilder | Acht KI-Holzschnitte (Qwen-Image 2512 mit eigener Holzschnitt-LoRA, 1024 × 1024) unter `game/assets/oberflaeche/ladebilder/` als WebP (Qualität 0,92, je rund 0,5 MB): schmied, markt, zimmerleute, mahlzeit, kaufmann, stadtansicht, ochsenkarren, prediger. **Platzhalter**, werden später durch eigene Bilder ersetzt. LoRA und Trainingsdatensatz liegen nicht im Repository. Protokoll: acht Zeilen in `docs/assets/protokoll.csv`, Prompts und Seeds in `docs/assets/prompts/ladebilder.md`. | 31.10.2026 |
| Wahl | Zufällig je Ladevorgang, nie dasselbe wie beim vorigen (`_letztesBild`, statisch). Fehlt die Datei, die Kartenvorschau wie zuvor. | 31.10.2026 |
| Darstellung | Das Bild bleibt quadratisch (1 : 1, nie verzerrt), so groß es über Tipp und Balken passt (240–760 px); Holzrahmen (schwarzer Umriss) mit Pergamentblatt darin. Tipp und Balken sind etwas breiter als das Bild. Die Kartenvorschau ist **ersetzt, nicht kombiniert**: Sie ist kein Holzschnitt, 480 × 270 und kleiner als das Bild; die Stadt sieht der Spieler gleich danach. | 31.10.2026 |

### Globale Beleuchtung (SDFGI) in den Einstellungen (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Platz | Grafik → Erweitert → „Bild (erweitert)“, direkt unter „Indirektes Licht (SSIL)“: Beide sind zurückgeworfenes Licht. Auswahlliste „Globale Beleuchtung (SDFGI)“ mit Aus (empfohlen), Niedrig, Mittel, Hoch; Flammenzeichen an allen Stufen außer Aus. | 30.10.2026 |
| Tooltip | Vorwort ehrlich: zum Ausprobieren, Licht von Fenstern, Glut und Lampen fällt weich zurück, kostet viel Grafikleistung, wo es gilt, stellen die zwei Schalter darunter ein, kurzes Flackern nach dem Umschalten und beim Wechsel Stadt ↔ Raum; dann jede Stufe wie bei den anderen Listen (Zellgröße in den Räumen je Stufe). Zahlen mit geschütztem Leerzeichen („40 %“ bricht nicht um; Alegreya hat das Zeichen). | 30.10.2026 |
| Ohne Forward+ | Unter `opengl3` (Kompatibilität) grau (`Disabled`), der Tooltip nennt den Grund („nur Vulkan und DirectX 12“); die Wahl bleibt gespeichert und wirkt wieder unter Vulkan. Geprüft über `RenderingServer.GetCurrentRenderingMethod() == "forward_plus"` (`Fenster.GlobaleBeleuchtungMoeglich`). | 30.10.2026 |
| Voreinstellung | Gehört zur `Grafikstufe` (in allen Stufen Aus): Wer es einschaltet, sieht danach „Eigene“; eine Voreinstellung wählen schaltet es wieder aus. Ohne Forward+ zählt eine gespeicherte Stufe beim Vergleich als Aus (sonst stünde unter `opengl3` „Eigene“ für etwas, das nicht wirkt). | 30.10.2026 |
| Klicktest | Vulkan (T400): Zeile unter „Indirektes Licht (SSIL)“, Liste mit Flammenzeichen an Niedrig, Mittel, Hoch, Tooltip mit Vorwort und Stufen (heftet sich wie die anderen fest), Auswahl „Mittel“ wirkt sofort und wird gespeichert (beim ersten Einschalten 5–10 s Standbild, siehe `darstellung.md`). `opengl3`: Zeile grau. | 30.10.2026 |
| Unterschalter (Entscheidung des Nutzers) | „Schaltet man SDFGI ein, kommen zwei Schalter, einer für die Außen- und einer für die Innenansicht; bei der Außenansicht der Hinweis, dass sie experimentell ist.“ Unter der Auswahl zwei eingerückte Schalter: **Innenräume** (Standard an) und **Außenansicht** (Standard aus, Flammenzeichen) mit dem grauen Hinweis „– experimentell“ dahinter. Sichtbar, solange die Stufe nicht Aus ist (`Auffrischen` schaltet die ganze Zeile), unter `opengl3` grau. Gespeichert als `sdfgi_innen` und `sdfgi_aussen`; eine Voreinstellung lässt sie stehen (sie zählen nur, wenn eine Stufe gewählt ist). | 30.10.2026 |
| Einrückung | `Zeile` und `Schalter` nehmen einen `einzug` (18 px): ein Abstandhalter vor der Beschriftung, die Beschriftung um ebenso viel schmaler, Schalter und Felder bleiben in ihrer Spalte. „Außenansicht – experimentell“ als Beschriftung passte eingerückt nicht in die 182 px und schob den Schalter 17 px heraus; darum steht „– experimentell“ als Hinweis hinter Schalter und Flamme. Der Klick auf die Beschriftung sucht jetzt das erste `Label` der Zeile (nicht mehr Kind 0). | 30.10.2026 |
| Tooltips der Unterschalter | Innenräume: was es tut (weiches Licht von Fenster, Glut, Lampe, dunklere Ecken, Glut warm), Räume etwa so hell wie ohne, Kosten (schwache Karte bei Mittel gut 70 % mehr Zeit je Bild, gemessen in `darstellung.md`), Standard an. Außenansicht: experimentell, nur grobe Felder von 5 m wegen der Kamerahöhe, kaum sichtbar, kühlere Schatten, Flecken auf großen Erdflächen, kostet trotzdem (rund 8 %, Hoch 17 %), neue Häuser und Fensterlicht kommen erst beim Verschieben nach, Standard aus. | 30.10.2026 |
| Klicktest Unterschalter | Vulkan (T400, Greybox, `--einstellungen=1 --reiter=GrafikErweitert --sdfgi=2`): beide Zeilen unter „Globale Beleuchtung (SDFGI): Mittel“, eingerückt, Schalter in der Spalte von „Indirektes Licht“, Innenräume golden (an), Außenansicht hell (aus) mit Flamme und „– experimentell“; beide Tooltips nach 12 s Hover (heften sich fest). Umschalten in der Partie (`--innen=1`, Einstellungen über der Schmiede): Klick auf „Innenräume“ schaltet SDFGI im Raum dahinter sofort aus, ein zweiter Klick wieder an, ohne Neustart. Bilder: Scratchpad `sdfgi2/ui/` (`l2/`, `umschalten/`). | 30.10.2026 |
| Tooltips nach der Prüfung (von Darstellung) | Niedrig nennt die leicht treppigen Kanten (halbe Auflösung), Mittel „auf voller Auflösung (glatte Kanten)“, Hoch „viermal so viele Strahlen wie Niedrig“. „Innenräume“: die Räume bleiben in jeder Stufe etwa so hell wie ohne; Kosten auf einer schwachen Karte rund 30 / 40 % (in Wohnhaus und Rathaus bis 75 %) / mehr als doppelt. „Außenansicht“: rund 7 % bei Niedrig, 15 % bei Mittel und Hoch. Messung: `docs/bereiche/darstellung.md`, „Prüfung“. | 31.10.2026 |
### Neue Handschuh-Zeiger aus gezeichneten Vorlagen (PR „Oberfläche: neue Handschuh-Zeiger“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bilder | Acht Hände als feine Pixel-Art („realistisch, wie alte 90er-Spiele“) aus Zeichnungen des Nutzers, mit Gemini überarbeitet (erlaubt, Prompts unbekannt, Quellbilder nicht im Repo). `tools/oberflaeche/zeiger_aus_vorlage.py --gemini`: freistellen, deckungsgleich ausrichten (Fingerspitze, Schnalle), je Größe einzeln pixeln (Flächenmittel, Umriss neu, Palette, Gold/Silber/Edelsteine als eigene Pixel, heller Rand). Ersetzt die Blender-Hände (PR #330); Türschloss unverändert. | 07.11.2026 |
| Größen | 48 (Standard bei 1080p), 64, 80 statt 32/48/64; Zeigerpunkt der Hand 2/1, 3/1, 3/1; Türschloss 80 neu gerendert, 32 entfällt. | 07.11.2026 |
| Hände | Sechs nach Stand (Gemeiner bis Reichsgraf) plus Wache (Plattenhandschuh) und Dieb (schwarz, deckender heller Rand) nur zur freien Wahl; Einstellungen: neun Kacheln (Auto + 8), `zeiger_stufe` 0..8, alter Wert bleibt gültig, `--zeigerstufe=1..8`. | 07.11.2026 |

### Mauszeiger ohne weißen Rand, Schein beim Drüberfahren (PR „Oberfläche: Mauszeiger ohne weißen Rand, Leuchten beim Drüberfahren“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Rand | Alle Hände (acht, drei Größen) und das Türschloss ohne hellen Außenrand; harte Alpha-Kante (0/255), die durchsichtigen Pixel tragen die Umrissfarbe, damit beim Filtern kein heller Saum entsteht. Der schwarze Dieb braucht den deckenden hellen Rand nicht mehr. | 08.11.2026 |
| Hover | Kein Aufhellen und Erwärmen mehr; „klick“ ist derselbe Handschuh Pixel für Pixel, dazu ein weicher weißer Außenschein (Abstand zur Silhouette, quadratisch auslaufend, höchstens 80 % Deckkraft) in einem durchsichtigen Rand von 6/8/10 Pixeln. Auch das Türschloss (erscheint nur über Anklickbarem) bekommt den Schein. | 08.11.2026 |
| Größe | Bilder 60/80/100 Pixel (Hand 48/64/80 plus Rand); normal und klick gleich groß, damit der Zeigerpunkt gleich bleibt: Hand 8/7, 11/9, 13/11, Schloss (seit 08.11. neu, siehe unten) 21/31, 27/41, 34/52. Die Vorschau in den Einstellungen schneidet den Rand weg (`AtlasTexture`). Das Skript: `zeiger_aus_vorlage.py --gemini` bzw. `--schloss`. | 08.11.2026 |

### Mauszeiger-Schein dezent und golden (PR „Oberfläche: Mauszeiger-Schein dezent und golden“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Wunsch | Das Leuchten beim Drüberfahren war zu hell (Nutzer, 09.11.2026): nur merken, dass sich etwas ändert; Farbe leicht golden. | 09.11.2026 |
| Umsetzung | Scheinfarbe warmes Gold 230/190/110 statt Weiß. Nach Rückmeldung des Nutzers (09.11.2026: auch 30 % noch zu kräftig) keine weiche Wolke mehr, sondern **ein Pixel breiter Saum** (8 Nachbarn, damit er an Ecken geschlossen bleibt) direkt an der Silhouette mit 55 % Deckkraft. Alle acht Hände (klick) und das Türschloss, alle Größen; Bildgröße, Scheinrand 6/8/10 und Zeigerpunkte bleiben, `Mauszeiger.cs` unverändert. `zeiger_aus_vorlage.py --schein-neu ORDNER` bildet den Saum aus den normal-Bildern (Schloss: aus seinen voll deckenden Pixeln) neu und ist wiederholbar; `SCHEIN_FARBE`, `SCHEIN_STAERKE`, `SCHEIN_BREITE` gelten auch für `--gemini` und `--schloss`. | 09.11.2026 |

### Türschloss so groß wie der Handschuh (PR „Oberfläche: Türschloss-Zeiger an Handschuhgröße angepasst“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | Das Schloss war mit demselben Kamerarand wie die Hand (3 von 16 Einheiten je Seite) gerendert, aber auf seine eigene, kleine Silhouette zugeschnitten: sichtbar nur 26 × 32 Pixel bei 48 gegen 44 × 40 der Hand (64 und 80 entsprechend). Größe und Stufenwahl im Code waren richtig (gleiche `GroesseWaehlen` für beide). | 08.11.2026 |
| Neu | `handschuh.py` bekommt `--schloss-rand` (Rand in 16-Einheiten; 1 statt 3), `--super` und `--groessen`; Schloss mit `--super=960 --schloss-rand=1` neu gerendert, dann `zeiger_aus_vorlage.py --schloss`. Sichtbar jetzt 34 × 44 (48), 46 × 58 (64), 56 × 72 (80), also etwa so hoch bzw. breit wie die Hand. Zeigerpunkt (Schlüssellochmitte samt Scheinrand): 21/31, 27/41, 34/52. | 08.11.2026 |

### Start-Hinweis zum Personalbuch (PR „Hinweis zum Start – weitere Lehrlinge im Personalbuch“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hinweis | Seit #318 beginnt jeder Betrieb mit einem Lehrling. Bei einer neuen Partie (nicht nach dem Laden, nicht in der Probepartie) steht einmalig eine Tafel in den Meldungen unten links (`Hauptszene.Starthinweis.cs`): „In Eurer Werkstatt arbeitet nur ein Lehrling …“, Knöpfe „Zum Personalbuch“ (geht hinein, öffnet die Personal-Tafel) und „Später“. Bleibt wie eine Warnung stehen, bis sie geschlossen wird | 05.11.2026 |
| Merken | Nichts im Spielstand: „neue Partie“ heißt Spielzeit 0. Keine Einstellung zum Abschalten, weil es kein Tipp-System gibt; ohne Startoptionen von selbst, sonst `--starthinweis=1` | 05.11.2026 |
| Umzug | Zieht mit den Meldungen ins geplante Benachrichtigungssystem um (eine Methode, ein Aufruf in `PartieStarten`) | 05.11.2026 |

### Benachrichtigungen Stufe 2: Porträt, Hinsehen, Verlauf aus dem Spielstand (PR #339)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zuordnung | Art des Kerns, wenn eine Art in `meldungen.json` sie unter `kern` nennt; Feuer, Überfall, Ratssitzung und Sonstiges weiter über die Textmuster (Blitz/Anschlag bzw. Steuer/Rat liegen in verschiedenen Arten). Betroffenheit aus dem Haus der Meldung, ohne Haus wie Stufe 1. | 06.11.2026 |
| Porträt | Person der Meldung, sonst bei Anklage, Schulden, Meisterprüfung und Aufstieg das Oberhaupt; am Siegel klein unten links (fängt keine Klicks), im Brief 64 px mit Name und Haus (Klick: Charakterfenster). | 06.11.2026 |
| Hinsehen | Knopf im Brief (ersetzt „Zu <Betrieb>“), je Zeile in gestapelten Briefen, Klick auf eine Zeile im Verlauf: Kamera hin, eigener Betrieb → Kurzübersicht, fremdes Gebäude → Auswahl, eigenes Wohnhaus → Tafel, Blitzschlag → Ort; ohne Ort Charakterfenster der Person. Drinnen erst hinaus. | 06.11.2026 |
| Verlauf | Nach dem Laden aus dem Spielstand (500 Meldungen des Kerns), ohne Siegel und Briefe neu auszulösen. | 06.11.2026 |

### Lebensweg im Charakterfenster (PR „Kern: Charaktersystem Teil 3a – Lebensweise“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Reiter | Bei Oberhaupt, Ehepartner und Erbe (`Familienbuch.HatLebensweg`) zwei Reiter unter dem Kopf: „Züge und Familie“ (wie bisher) und „Lebensweg“ (Datei `CharakterAnzeige.Lebensweg.cs`). Freie Punkte stehen golden am Reiter („Lebensweg (2 frei)“). Kinder, Ratsherren und Fremde ohne Lebensweg haben keinen Reiter; Startoption `--charakter=<Person>:lebensweg`. | 08.11.2026 |
| Pfade | Fünf Karten untereinander: Zeichen (Platzhalter aus Waren-Icons), Name, Balken bis zum nächsten Punkt (golden, bei freiem Punkt hell), „noch n Erfahrung, etwa k Jahre bis zum nächsten Punkt“ (die Jahre nur beim aktiven Pfad, aus `ErfahrungJeJahr`), rechts „Knoten von Punkten“ und „n frei“. Aktiver Pfad: dicker goldener Rahmen und „folgt diesem Pfad“; ein Klick auf eine Karte zeigt ihren Baum (heller Grund), ohne den Pfad zu wechseln. | 08.11.2026 |
| Wechsel | Knopf „Diesem Pfad folgen“ (nur bei Personen des eigenen Hauses) mit dem Hinweis, dass Gesammeltes und Knoten bleiben und der Wechsel nichts kostet; Befehl `LebenswegWaehlen` über den Boten. | 08.11.2026 |
| Baum | Der Baum 3 × 3 in der `TalentbaumAnsicht`, die dafür ein optionales `BaumTexte` bekam (Zeile unter dem Namen, Hinweistext, Bild): „1 Punkt“ statt Gulden, „gelernt“ statt „gekauft“, Reihen „Anfang“, „Mitte“, „Gipfel“ statt Gebäudestufen. Tooltip mit Wirkung, Kosten, Voraussetzung und Grund, warum es gerade nicht geht (aus `Lebensbaum`). Ein Klick lernt den Knoten über `KnotenWaehlen`; das Ergebnis steht oben im Reiter und im Protokoll. | 08.11.2026 |
| Fremde Personen | Oberhäupter anderer Häuser werden angezeigt, aber nur zum Ansehen (nichts nehmbar, kein Wechselknopf, Hinweis „gehört nicht zu Eurem Haus“); der Kern gibt den Baum fremder Personen her. | 08.11.2026 |
| Ehepartner und Erbe | Ein Hinweis nennt den Anteil (50 %) und dass die Knoten für das Haus erst wirken, wenn die Person Oberhaupt ist. Beim Erben steht das Vermächtnis (20 % der Erfahrung des Oberhaupts im aktiven Pfad, mit der Zahl von jetzt), beim Oberhaupt, wer erbt. | 08.11.2026 |
| Neuer Punkt | Der Kern meldet das nicht. Die Hauptszene liest die freien Punkte jedes Bild (Oberhaupt, Ehepartner, Erbe) und zeigt in der Kopfzeile „n Punkte frei“ (grün, Tooltip nennt die Personen, Klick öffnet den Lebensweg dieser Person). Wird bei einer Person ein Punkt neu frei, kommt eine Meldung „Neuer Punkt der Lebensweise: …“ als Siegel (Art „Familie“ in `meldungen.json`, Hinsehen öffnet das Fenster der Person). Nach dem Laden gibt es keine Meldung für schon freie Punkte. | 08.11.2026 |
| Lexikon | Neuer Eintrag „Lebensweise“ mit den Zahlen aus den Daten (`lebensweise_grund`, `lebensweise_jestern`, `lebensweise_jeap`); die Tooltips verweisen darauf. | 08.11.2026 |

### Hilfe-Mauszeiger (PR „Oberfläche: Hilfe-Mauszeiger nach Vorlage“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aussehen | Messing-Dreieck mit Fragezeichen nach einer Vorlage des Nutzers (mit Gemini erstellt, Herkunft im Protokoll); freigestellt mit `tools/oberflaeche/zeiger_hilfe.py`, Höhe 48/64/80 wie die Hände, 1 Pixel dunkle Kontur, ohne Schein und ohne Hover-Fassung. Feine Gravur und Nieten gehen bei 48 Pixel weich verloren, Form und Farbe bleiben. | 09.11.2026 |
| Einbau | `Mauszeiger` setzt `CursorShape.Help` je Größe, unabhängig von Stufe und Zustand, Zeigerpunkt (0, 0) = Dreiecksspitze; `ZeigerEntfernen` setzt ihn zurück. | 09.11.2026 |
### Ego-Perspektive im Entwicklerfenster (PR „Oberfläche: Ego-Perspektive im Entwicklerfenster“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Wunsch des Nutzers: Knopf „Ego-Perspektive“ im Entwicklerfenster; Klick auf die Karte wählt den Ort, dort läuft man wie in einem Ego-Shooter herum, Esc stellt die Spielkamera wieder her. Reine Ansicht (kein Befehl, kein Kennzeichen, der Kern bleibt unberührt); die Ansicht steckt in `EgoKamera.cs` und `Stadtansicht.Ego.cs` (`darstellung.md`), hier nur Knopf und Oberfläche. | 09.11.2026 |
| Knopf | Auf dem Reiter „Wetter und Darstellung“ eine Zeile „Ego-Perspektive“ über den Hilfsanzeigen. Der Knopf schließt das Fenster und startet die Wahl (`Stadtansicht.EgoWaehlen`); geht es nicht (Raum, Haus, schon aktiv), steht die Ablehnung rot im Fenster. Oben mittig steht während der Wahl ein Hinweis „Klick auf die Karte wählt den Ort · Esc: abbrechen“. | 09.11.2026 |
| Oberfläche im Modus | `Hauptszene.Ego.cs` blendet die Ebene „Oberflaeche“ aus (zu sehen bleibt „Esc: zurück“ unten links) und danach wieder so ein, wie sie war (`--ui=0` bleibt). Öffnet sich in der Zeit ein Jahresbericht, das Spielmenü oder eine Ratssitzung, endet der Modus von selbst (`EgoPruefen`). Die Spielzeit läuft weiter; die Zifferntasten 1–9 stellen das Tempo, alle anderen Tasten nimmt die Kamera (Leertaste springt, sie pausiert nicht). | 09.11.2026 |
| Steuerung (Festlegung des Teamleiters) | Maus schaut (gefangen), W/A/S/D läuft 1,4 m/s, Umschalt rennt 4 m/s, Leertaste springt, Augenhöhe 1,65 m, Empfindlichkeit 0,12°/Pixel. | 09.11.2026 |
| Startoption | `--ego=x,z[,gier[,nick]]` (`docs/STARTOPTIONEN.md`). | 09.11.2026 |
| Klicktest | Vulkan (RTX 2000 Ada, Pixel-Look, Köln, Anzeige 181) mit echten Tasten und Mausbewegungen (`xdotool`): Knopf im Fenster, Hinweis, Klick auf die Straße, Gehen und Rennen, Umsehen, Esc (Spielkamera, Oberfläche und Tempo wie vorher, kein Spielmenü). Kein SCRIPT ERROR. | 09.11.2026 |
### Stress im Charakterfenster (PR „Kern: Charaktersystem Teil 3b – Stress“, vom Kern mitgebaut)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zeile | Bei Oberhaupt, Ehepartner und Erbe des eigenen Hauses (`Familienbuch.HatStress`) unter der Meinung die Zeile „Stress:“ mit Balken (0 … 100, Marken an den Stufen 40 und 70, gefüllt grünlich/gelb/rot nach Stufe) und „57 · angespannt“ in derselben Farbe (`CharakterAnzeige.Stress.cs`). Fremde Personen mit Stress: nur „Wirkt angespannt“ (bzw. ruhig, zermürbt), ohne Zahl; Kinder und Ratsherren: nichts. | 09.11.2026 |
| Tooltip | Stufe und Wert, Folgen der Stufe (`StressFolgen`), die Stufen mit Zusammenbruch, die Einträge dieses und des letzten Jahres („+10 Gaunerstück in Auftrag gegeben (ehrlich)“, „−15 Abklingen“), Abklingen und Ventile, Verweis auf das Lexikon. | 09.11.2026 |
| Talente und Aktivitäten | Im Tooltip eines Talents die Zeile „Stress −½“ (`Stresslage.TalentAbzug`). In der Aktivitätenliste hinter dem Hinweis, was die Aktivität an Stress bewegt („Stress: Heinrich −15 (Im Wirtshaus zechen); Agnes −15 (…)“, aus `StressVorschau`). | 09.11.2026 |
| Lexikon und Entwicklerfenster | Lexikon-Eintrag „Stress“ mit Live-Zahlen (`stress_stufe1`, `stress_stufe2`, `stress_hoechstwert`, `stress_danach`, `stress_abklingen`). Entwicklerfenster, Reiter „Familie und Ereignisse“: Zeile „Stress“ (Zahl 0–100, „Setzen“) für die gewählte Person; 100 löst den Zusammenbruch aus. | 09.11.2026 |
| Medaillons | Schwermütig und Reizbar aus Vorlagen des Nutzers (mit Gemini erstellt, WebP), geschmiedet wie die übrigen erworbenen Züge: `tools/zugmedaillons/schmiede.gd` mit Eisenring, 128 px (`schwermuetig.png`, `reizbar.png`). Die Schmiede liest jetzt auch `.webp`, schneidet nicht quadratische Vorlagen mittig quadratisch zu und überspringt Züge ohne Bild – so lassen sich einzelne Medaillons nachschmieden, ohne die übrigen neu zu rechnen. Protokollzeile „Vorlage des Nutzers, mit Gemini erstellt“, Prompt-Datei `zug_medaillons.md` ergänzt. | 09.11.2026 |
### Geheimnisse im Charakterfenster (PR „Kern: Charaktersystem Teil 3c – Geheimnisse“, vom Kern mitgebaut)

| Thema | Entscheidung | Datum |
|---|---|---|
| Abschnitt | `CharakterAnzeige.Geheimnisse.cs`: „Geheimnisse“ unter den Zügen, bei Personen und Ratsherren; gezeigt wird nur `Geheimniswesen.Sichtbar(spieler, person)` – eigenes Haus „Ihr hütet: Ehebruch (seit 1403)“ (rot, mit „der Ehepartner weiß es“ bzw. „die ganze Stadt weiß es“), sonst „Ihr wisst: …“ (gold), „Aus der Beichte: …“, „Die ganze Stadt weiß: …“ (grau). Tooltip: Beschreibung der Art, woher und seit wann, Beweiskraft und Buße bzw. „kein Vergehen“ (bei Ketzerei „nur wer sich nach außen zum Stadtglauben bekennt“ und, wenn es hier nicht strafbar ist, der Grund aus `KeinVergehen`), was Bloßstellen kostet, Verweis `[[geheimnisse]]`. Nichts bekannt: der Abschnitt fehlt (beim Ratsherrn steht „Ihr wisst nichts …“ mit dem Spitzel-Knopf). | 09.11.2026 |
| Knöpfe | Bei nutzbarem Wissen: Erpressen (mit `Zahlfeld` 50–20.000 Gulden, nur bei Personen), Ratsstimme, Anzeigen, Bloßstellen – Befehl `GeheimnisNutzen`; bei Beichtwissen „Beichtgeheimnis brechen“ (`BeichtgeheimnisBrechen` mit Haus bzw. „R:Name“); beim Ratsherrn „Spitzel ansetzen“ (`SpitzelAnsetzen("R:Name")`). Ausgegraut mit dem Grund aus dem Kern (`NutzenVerboten`, `RatsspitzelVerboten`) oder „Nicht genug Aktionspunkte“; sonst die AP im Tooltip. Ergebnis als Meldung über dem Abschnitt, das Fenster baut neu auf. Kein Bestätigungsdialog (wie die übrigen Befehle im Fenster). | 09.11.2026 |
| Ratssitzung | Die Begründung eines erpressten Sitzes heißt „Erpresst von Haus X – stimmt wie Haus X.“ bzw. „– stimmt für ihn.“ (aus `Ratssitzung` im Kern); ein erpresstes Haus des Spielers ist im Punkt nicht frei, wo der Erpresser die Stimme bestimmt (`Stadtrat.StimmeVerboten`, `WahlStimmeVerboten` mit Grund), sonst stimmt es wie gewohnt. Gerichtssaal: Ein Verfahren nennt seine Anklagepunkte über `Stadtgericht.Anklagepunkte(v)` (mit dem angezeigten Geheimnis, sonst wie bisher). | 09.11.2026 |
| Lexikon, Entwicklerfenster, Startoption | Lexikon-Eintrag „Geheimnisse“ (Gruppe Haus und Familie) mit `{wert:geheimnis_spitzel}`, `geheimnis_spitzel_ratsherr`, `geheimnis_gerede`, `geheimnis_beichte`, `geheimnis_ansehen_jahre`, `geheimnis_busse`, `geheimnis_mord_busse`. Entwicklerfenster, Reiter „Familie und Ereignisse“: Zeile „Geheimnis“ mit Ehebruch, Ketzerei, Schulden (jeweils mit Wissen) für die gewählte Person. Startoption `--geheimnis=<Art>[:oberhaupt|ehepartner|rivale|ratsherr[:n]|Nummer]` und `--charakter=rivale` (`Hauptszene.Charakter.cs`). | 09.11.2026 |
| Bilder | Keine: je Art nur Text (Platzhalter, nichts lädt ein Bild). Siehe Offen. | 09.11.2026 |

### 3D-Handschuh größer und flinker, kein FPS-Rückfall (Branch phase5/handschuh3d-2)

| Frage | Entscheidung | Stand |
|---|---|---|
| Größe | Bildgröße 1,5 auf 2,0 Zeigergrößen, die Hand wächst auf das 1,35-fache und ist so groß wie das 2D-Bild (2D-Hand 44 × 40 px bei 48, 59 × 54 bei 64, 74 × 68 bei 80; Spitze weiter exakt auf dem Klickpunkt) | 11.11.2026 |
| Fragezeichen | `Hilfe_Marke` und Umriss 1,9-fach um ihre Mitte, ein Stück von der Hand weg gerückt (`MarkeFaktor`, `MarkeVersatz`); Lesbarkeit bei 48 px steht im Klicktest der NAS aus | 11.11.2026 |
| Tempo | Übergänge 1,0 auf 1,8, Tippen 1,5 auf 2,7, Blend 0,06 auf 0,03 und 0,10 auf 0,05 s, Ziehschwelle 8 auf 5 px; als Konstanten in `HandschuhModell`, Cliplängen weiter aus der Datei | 11.11.2026 |
| Kein Rückfall nach Bildrate | Der Spieler entscheidet allein über die Einstellung; `HandschuhLeistung` samt Test entfernt, `HandschuhModell.Gilt` mit Test; Rückfall nur bei fehlender Datei | 11.11.2026 |

### Schwarzblende und Haltung Text (3D-Handschuh Teil 3b)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zweck | Das Nachladen beim ersten Betreten eines Innenraums liegt im Schwarzen: Klinke (nur 3D), Blende ins Schwarz 0,4 s, Raum in Schritten aufbauen (je Bild einer), erst herausblenden (0,4 s), wenn der Raum fertig ist **und** 2 Bilder gezeichnet hat; ebenso beim Verlassen. Gilt in 2D und 3D, aus mit `--blende=0`. Zustandsautomat `InnenraumUebergang` ohne Godot mit Tests | 11.11.2026 |
| Vorladen | Hover über einem betretbaren Gebäude bereitet den Raum vor (`InnenAuffuellen` im verborgenen Raum), aber erst nach dem ersten aufgebauten Raum: der erste kostet etwa 140 ms (Messung headless) und gehört ins Schwarz, nicht in den Hover. Ressourcen sind schon beim Stadtbau geladen (`Vorladen.cs`), die Räume dort gebaut; was beim ersten Betreten bleibt, ist die GPU-Seite (Shader, Puffer), die jetzt unter dem Schwarz liegt (Messung der NAS) | 11.11.2026 |
| Klinke | Haken `Uebergangsblende.KlinkeStarter` (liefert die Sekunden bis zur Blende oder null) und `KlinkeLoslasser`; angeschlossen in 3c (siehe unten) | 11.11.2026 |
| Haltung Text | `HandPose.Text` über Steuerelementen mit I-Strich (`Control.GetCursorShape`), Zeigerpunkt `Anker_Text` gleitet von der Fingerspitze (0,08 s); Greifen und Text nur über Ruhe; der System-I-Strich wird bei 3D unsichtbar. Übergangsclips `Uebergang_<von>_<nach>`, ersatzweise `<von>_<nach>` | 11.11.2026 |
| Eingaben | Die Fläche der Blende fängt Klicks ab, `Stadtansicht._UnhandledInput` ignoriert sie, solange ein Übergang läuft; programmatisches Betreten (Startoptionen, Meldungen, Briefe) bleibt sofort | 11.11.2026 |

### Klinke-Folge des 3D-Handschuhs (3D-Handschuh Teil 3c)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ablauf | Hover über einem betretbaren Gebäude (nur 3D, nicht im Raum): Haltung **Bereit** (`Klinke_bereit`, offene Hand) statt Zeigen, das Türschloss (`tuerschloss_zeiger.glb`) wächst gleitend unter der Hand ein. Doppelklick: `Klinke_greifen`, `Klinke_druecken` (Hand und Schloss-Aktion `Druecken` zugleich), Blende ins Schwarz, sobald 80 % des Drückens vorbei sind (Rest ist Halten); die Hand bleibt gedrückt, bis der Raum offen ist (Beginn des Herausblendens) oder abgebrochen wird, dann `Klinke_loslassen` (endet in Bereit). Ohne 3D-Handschuh gilt der alte Ablauf mit Blende | 11.11.2026 |
| Zeigerpunkt | Bei Hover über der Tür und in der Folge ist der Zeigerpunkt die Schlossmitte (`Anker_Schloss`), gleitend (0,1 s) von der Fingerspitze überblendet, damit Maus und Hand nicht springen | 11.11.2026 |
| Lage des Schlosses | Im Handraum bei (0,0419 / −0,090 / −0,0585), um −40° um die Hochachse gedreht (Schnittstelle 3a), im selben SubViewport und Neigungsknoten wie die Hand, damit Tiefe und Neigung stimmen | 11.11.2026 |
| Klick auf die Tür | Aus der Haltung Bereit tippt die Hand nicht (`HandschuhAblauf`); die Folge startet nur, wenn die Hand schon in Bereit steht (sonst läuft die Blende allein). Klinke-Clips laufen mit Tempo 1, damit sie so lang sind wie die Aktionen am Schloss; Greifen und Bereit liegen nicht nebeneinander (Weg über Ruhe) | 11.11.2026 |
| Logik und Test | `KlinkeFolge.cs` ohne Godot mit `KlinkeFolgeTests.cs`; Startoption `--klinketest=1` (Log `[klinketest]`, `[klinke]`) | 11.11.2026 |

### Klick-Regel, Haltung Text aufrecht, Schloss daneben (Nach dem NAS-Klicktest des Gesamt-Branchs)

| Thema | Entscheidung | Datum |
|---|---|---|
| Klick-Regel | Der erste Klick öffnet weiter sofort die Kurzübersicht; erkennt das Spiel den Doppelklick auf ein betretbares Gebäude, schließt es die Tafel wieder (`Stadtansicht.GebaeudeDoppelklick`, `Hauptszene` ruft `AuswahlSchliessen`) und betritt das Haus mit Klinke und Blende. Logik `KlickRegel` mit Tests (Einzelklick bleibt offen; Doppelklick ohne Innenraum zeigt die Tafel; während eines Übergangs zählt kein Klick) | 11.11.2026 |
| Haltung Text aufrecht | (korrigiert nach NAS-Runde 2: die geratene Drehung um −40° stellte die Hand kopfüber; jetzt wird der Winkel beim Laden aus der Pose berechnet, derzeit etwa 144°, `HandschuhModell.AufrechtDrehungGrad`, Log `[handschuh] Text aufrecht`: Stulpe y 40, Fingerspitze y 9, Anker_Text y 10 im Bild, ohne Drehung Finger unten.) Früher: Im Spiel stand die Hand wegen der 40°-Drehung der Bühnenkamera schräg. Der Neigungsknoten dreht in der Haltung Text mit der Kamera (`HandschuhModell.PoseDrehungGrad`, um die Blickmitte der Bühne, gleitend mit `TextGewicht`); Pose und glb bleiben, der Zeigerpunkt `Anker_Text` zieht mit. Der Rechenbeleg im Test: Finger im Bild 40° bei Zeigen, 0° bei Text. Wie es im Bild aussieht, sieht erst der Klicktest (kein Bild headless) | 11.11.2026 |
| Schloss und Zeigerpunkt mit der Hand | Der Nutzer hat die Haltungen Bereit/Greifen/Gedrückt selbst in Blender gestellt (Bereit weiter rechts unten): das Overlay versetzt nichts zusätzlich (`SchlossLage` unverändert (0,0419 / −0,090 / −0,0585), −40°). Schloss-Einwachsen (Skala 0 bis 1 um `Anker_Schloss`) und Gleiten des Zeigerpunkts zu `Anker_Schloss` laufen mit `SchlossEinwuchs`: dieselben 7 Bilder bei 24/s = 0,2917 s und dieselbe Smoothstep-Kurve wie die Bereit-Übergänge der Hand, im selben Bild gestartet wie der Übergangsclip (Eintritt 1, Austritt 0, Umkehr mitten drin ohne Sprung). Die Länge kommt aus der Datei. Rechenvorschau (`--klinketest=1`, Zeigergröße 48, ohne Bild): Langschild x 47..59, Hand x 63..91, Klinke frei darüber; beides zu 100 % unverdeckt nach der Kapselnäherung der Hand, im Spiel ungesehen. Beim Drücken verdeckt die Faust das Schloss; die Hand-Clips bleiben, der Nutzer bessert den Daumen selbst nach | 11.11.2026 |

### Auswahlrechteck, Bereit lebt, Handschuh winkt (3D-Handschuh, Nutzerwünsche 11.11.2026)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auswahlrechteck | Zieht der Spieler in der Welt ein Auswahlrechteck (`Stadtansicht.RahmenZieht`), zeigt der Handschuh Zeigen statt der Ziehen-Faust; Dinge greifen und verschieben (Ware, Fenster, Kamera) bleiben bei der Faust (`HandschuhModell.Wunsch` mit `rahmen`). Ein Klick, der zum Ziehen wird, tippt nicht mehr | 11.11.2026 |
| Bereit lebt | Schleife `Bereit_atmen` (fehlt sie, bleibt `Klinke_bereit`); zufällig alle 3 bis 6 s der Clip `Bereit_zucken`, nur in Bereit ohne Übergang und Klinke, jeder Klick unterbricht sofort (`BereitZucken`). Zufall nur in der Darstellung (`RandomNumberGenerator`, nicht die Zufallsquelle des Kerns). Die neuen Clips kommen von Teil 3a; bis dahin tut der Code ohne sie nichts | 11.11.2026 |
| Winken | Nach 60 s ohne Eingabe (Maus, Taste, Rad) dreht sich die Hand zur Kamera und winkt (Clip `Winken`, `Uebergang_<Haltung>_Winken`/`Uebergang_Winken_<Haltung>`), geht zurück in die vorige Haltung, wiederholt sich nach 120 bis 180 s ohne Eingabe; jede Eingabe bricht ab und setzt die Zeit zurück. Überall (auch Hauptmenü, offene Tafeln), außer über oder in Textfeldern und während Blende oder Klinke (`WinkenLogik`). **Nicht abschaltbar** (Nutzer). Prüfhilfe `--winktest=1` | 11.11.2026 |
| Tempo der Übergänge | Übergangsclips von und nach Bereit und Winken sind schon auf 7 Bilder bei 24/s gebaut und laufen mit Tempo 1 (die älteren mit 1,8); vorher liefen die Bereit-Übergänge fälschlich mit 1,8 und das Schloss wuchs länger als die Hand | 11.11.2026 |

### Klinke oben in Ruhe (NAS-Runde 2)

| Thema | Entscheidung | Datum |
|---|---|---|
| Klinke beim Einblenden | In `tuerschloss_zeiger.glb` steht der Knoten `Klinke` in der Datei auf −28° (Endlage von `Druecken`), darum stand sie beim Einblenden schon unten. Der Spielcode stellt sie beim Laden auf 0° (Ruhelage oben) und in Bereit, im Übergang und beim Greifen nach (`KlinkeFolge.KlinkeInRuhelage`); `Druecken` läuft nur im Drücken, `Loslassen` im Loslassen. Log `[handschuh] Türschloss: Klinke in der Datei bei -28,0 Grad, gestellt auf 0,0`. Der Rest-Wert des Knotens in der Glb wäre Sache von Teil 3a (Ruhe = 0°, wie in der Schnittstelle beschrieben) | 11.11.2026 |

### Handschuh über Popups (NAS-Runde 2, dritter Fehler)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | Unterfenster (`PopupMenu` der OptionButtons, Dialoge) liegen bei eingebetteten Fenstern im Hauptfenster über allen CanvasLayern, also auch über dem Handschuh (Ebene 128); der System-Zeiger ist unsichtbar gestellt, der Zeiger verschwand | 11.11.2026 |
| Lösung | Jedes Fenster außer dem Hauptfenster bekommt eine eigene Ebene 128 (`HandschuhSpiegel`) mit demselben Bild der Bühne (geteilte Textur), gezeichnet an der Mausposition des Fensters; angelegt über `SceneTree.NodeAdded`, aktiv nur bei sichtbarem Fenster. Kein Systemzeiger als Ersatz. Headless nachgewiesen: 87 Fenster (PopupMenus) bekommen die Ebene (Log `[spiegel]`); Test der Lagerechnung (`HandschuhModell.FensterPosition`). **Kein Spielbild**; auf der NAS zu prüfen: OptionButton Volk in der Charakterwahl offen, PopupMenu, Dialog, Kontextmenü, Tooltip (Hand über dem Popup sichtbar, Fingerspitze genau auf dem Mauspunkt, auch am Rand des Popups) | 11.11.2026 |
| Offen | Die Mausposition im Popup kommt von `Window.GetMousePosition()`; sie ist nur aktuell, solange das Fenster Mausbewegungen bekommt (Maus über dem Popup). Reicht die Hand über den Rand des Popups hinaus, kann der Teil im Popup einen Moment an der letzten Position stehen; ungesehen | 11.11.2026 |

### Handschuh 64 px, schnellere Faust (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Größe | Nutzerwunsch: der Zeiger ist bei 1080p jetzt 64 statt 48 Pixel (`Mauszeiger.GroesseWaehlen`: unter 0,75 → 48, unter 1,35 → 64, sonst 80). Bühne, Zeigerpunkt, Spiegel-Ebenen und „?“ leiten sich aus der Größe ab und wachsen mit | 11.11.2026 |
| Prüfung | Ohne Klicktest auf Wunsch des Nutzers | 11.11.2026 |
| Faust | Übergänge in die Ziehen-Faust und zurück (`Uebergang_*_Greifen`, `Greifen_*`) auf 0,12 s gekürzt: Tempo = Cliplänge der Datei / 0,12 (`HandschuhModell.FaustUebergangSekunden`), glb unverändert. Vorher (Tempo 1,8): Ruhe→Greifen 0,69 s, Greifen→Ruhe 0,56 s, Zeigen↔Greifen 0,28 s | 11.11.2026 |

## Entscheidungen (gemergt, verschoben 15.12.2026)

### Ratskammer mit Reitern (Branch phase5/ratskammer, Ratssitzung und Ratsbaum PR 2)

| Thema | Entscheidung | Datum |
|---|---|---|
| Reiter | Die Ratskammer hat vier Reiter: Ämter (vorerst das alte Raster mit Laufbahn, Wahlstimme und Domprediger; der Baum kommt in PR 3), Anträge (Tagesordnung, Statut, Wegbau, letzte Sitzung), Stadtglaube (nur mit Glaubenssystem), Kasse (nur mit Stadtkasse; Haushalt, Bauten, Fest, Anträge zu Steuer, Bau, Fest). Der Reiter bleibt beim Aufbau erhalten. `Oeffnen(Reiter?)`, `--rat=1\|aemter\|antraege\|stadtglaube\|kasse`. | 14.11.2026 |
| Kurzübersicht | Die RathausTafel hat keine Reiter mehr, sondern drei Felder: Stadtkasse (Stand, Steuersatz, Knopf „Kasse ansehen“), Nächste Ratssitzung (Zahl der Anträge, Knopf „Anträge und Stimmen“, „Letzte Ratssitzung ansehen“), Euer Amt (die Befugnis wie bisher, bis der Baum sie in PR 3 an den eigenen Knoten holt, F7). Der Haushalt und die Bauten der Stadt zogen in den Reiter Kasse. `--rathaus=1` wählt das Rathaus (der Reitername entfällt). | 14.11.2026 |
| Bewerbung zurückziehen | Knopf „Bewerbung zurückziehen“ unter der eigenen Bewerbung (Befehl `BewerbungZurueckziehen`, ohne AP-Erstattung, der Tooltip sagt es). | 14.11.2026 |
| Zentrales Thema | Aussehen steht in `game/scenes/rat_thema.tres` mit Typ-Varianten (RatTafel, RatReiter, RatTitel, RatAmtknopf …), `RatStil.cs` ist die Brücke; Aufbau in ARCHITEKTUR.md, Abschnitt „Das Thema der Ratskammer“. Gilt für alle neuen Elemente; die älteren Abschnitte der Ratskammer sind noch nicht umgestellt. | 14.11.2026 |

### Tooltips der Talente mit Zahlen (Branch fix/attribut-tooltips)

| Thema | Entscheidung | Datum |
|---|---|---|
| Was „Attribut“ ist | Die Attribute des Charakters sind die fünf **Talente** (Verhandeln, Handwerkskunst, Bei Nacht und Nebel, Kampf, Rhetorik). Jedes hat im Charakterfenster und in der Familienübersicht (Oberhaupt-Zeile, je Talent ein eigenes Feld) einen Tooltip mit einem Satz, der Wirkung je Stern und der Wirkung beim jetzigen Stand („+3 % je Stern (jetzt 4 Sterne: +12 %)“). | 14.11.2026 |
| Woher die Zahlen | Keine Zahl ist abgeschrieben: `Talentwirkungen.Zeilen` (Kern, nur lesend) liefert sie aus denselben Daten, mit denen `Familienbuch`, Geheimnis-, Glaubens- und Kirchenwesen rechnen; `TalentTipp` (Oberfläche) setzt den Text. Ein Test (`TalentwirkungenTests`) hält Tooltip und Simulation gleich. Wirken tut nur das Talent des Oberhaupts; bei anderen Personen steht „Als Oberhaupt: …“. | 14.11.2026 |
| Was nicht „Qualität“ ist | Handwerkskunst erhöht die **Leistung** (Arbeitstempo) aller Arbeitskräfte, nicht die Warenqualität; der Tooltip sagt es so. | 14.11.2026 |
| Charakterzüge | Der Tooltip hatte schon Beschreibung und Wirkungstext aus den Daten; neu steht die Meinungswirkung (`Charakterzug.Meinungstext`: Punkte über Träger desselben Zugs, des Gegenteils und bei allen anderen) dabei. | 14.11.2026 |
| Aussehen | Die Tooltips laufen über den Autoload `Tooltips` (Tafel, Schrift, Festheften). Aussehen steht seit 22.11.2026 in `tooltip_thema.tres`; Zahlen werden nicht farbig hervorgehoben, weil `Tooltips` BBCode entschärft. Eine Hervorhebung wäre eine Änderung am Autoload, nicht an der Anzeige. | 14.11.2026 |

### Platzwahl am Start (Branch phase5/nur-bauzonen-oberflaeche)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ablauf | Eine Partie aus dem Menü beginnt mit `NeuePartie(Startwahl: true)`: Die Bautafel zeigt „Euer Platz in der Stadt“, Schritt 1 Wohnhaus, Schritt 2 Werkstatt des Berufs, mit dem Umriss des Baumodus (grün/rot mit Grund, R dreht, Fahrweg-Marken bei der Werkstatt). Erlaubt ist, was der Kern erlaubt (alle Bauzonen, wie ein Neubau). | 16.11.2026 |
| Rückfrage | Ein Klick öffnet wie beim Neubau die Rückfrage, hier ohne Rechnung und Bauzeit, Knopf „Platz wählen“ (der Platz lässt sich danach nicht mehr verschieben). | 16.11.2026 |
| Zeit | Im Einzelspiel ruht die Zeit über den Haltegrund „die Platzwahl“ schon vor dem ersten Tick; Pause und Tempo sind gesperrt, der Tooltip der Pause nennt den Grund. | 16.11.2026 |
| Kein Abbruch | Die Tafel hat kein „Zurück“ und keinen Wege-Modus; Esc öffnet das Spielmenü. Schließt etwas die Tafel, öffnet sie sich wieder. | 16.11.2026 |
| Menü | Die Zeile „Hofstelle“ unter „Erweitert“ ist entfernt; die Kennzahlen der Kartenwahl nennen keine Höfe und Werkstattplätze mehr (höchstens n KI-Gegner, Fluss, Hafen, Maße). | 16.11.2026 |
| Startoptionen | Ohne Menü wird das Haus gelost wie bisher (Klicktests behalten ihren Betrieb); `--startwahl=1` verlangt die Wahl (`--bauort2` setzt im Klicktest den Umriss der Werkstatt). `--hofstelle` wird nicht mehr gelesen. | 16.11.2026 |
| Kamera und Hinweis | Mit Platzwahl beginnt der Blick im Blick der Karte; der Brief zum Personalbuch kommt nach der Wahl. | 16.11.2026 |

### 3D-Schriftrollen in der Meldungsleiste (Branch phase5/schriftrolle-meldungen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Weg 1 | Die 3D-Schriftrolle ersetzt schon jetzt die Wachssiegel in der heutigen Ecke unten rechts; der Umbau zur Zunftlade kommt später (Nutzer). Stufe, Einstellungen und Code heißen weiter „Siegel“. | 17.11.2026 |
| Verhalten | Neue Meldung: Rolle erscheint geschlossen, rollt auf (Clip `aufrollen`) mit einem kurzen Sprung, dann steht das Symbol mit farbigem Rand der Meldungsart darauf. Sie bleibt offen, bis die Meldung erledigt ist; dann nur `zurollen` und weg, ohne Sprung (Nutzer, zweite Runde). Klick wie bisher. | 17.11.2026 |
| Neigung und Leerlauf | 14° schräg nach oben zum Spieler, fest. Im Leerlauf dreht sich die offene Rolle nur um die Hochachse Y nach links und rechts, höchstens 2°, je Rolle eigene Phase und eigenes Tempo; X und Z bewegen sich nicht (Nutzer, zweite Runde; vorher alle drei Achsen bis 5°). | 17.11.2026 |
| Eine Bühne | Ein gemeinsamer SubViewport für alle Rollen (12 Plätze), eigene Szene `schriftrolle_buehne.tscn`; Maße, Zeiten und Farben im Thema `meldung_thema.tres`, nichts davon im Code. | 17.11.2026 |
| Symbol | Viereckige Marke auf der Symbolfläche: Rand in der Farbe der Art, heller Grund, schwarzer Umriss, Schraffur, Zeichen in Tinte (dieselben Zeichen wie die Siegel). | 17.11.2026 |
| Abschalten | Kein neuer Schalter: „Siegel und Briefe bewegen“ (Einstellungen, Meldungen) gilt auch für die Rollen – aus: sofort offen, still, ohne Zurollen. | 17.11.2026 |
| Pause und Tafeln | Die Rollen gehören zur Oberfläche und laufen unabhängig vom Spieltempo weiter, auch wenn das Spiel pausiert; ist die Ecke verdeckt (große Tafel, Ratssitzung), ruht die Bühne. | 17.11.2026 |
| Unverändert | Größe des Feldes (56 Pixel), höchstens sieben Meldungen, Zähler, Tooltip; das Porträt sitzt etwas tiefer und weiter links, damit es das Zeichen nicht verdeckt; die zentrale Einblendung und der Fuß der Briefe zeigen weiter das Wachssiegel. | 17.11.2026 |

### 3D-Briefe für Meldungen (Branch phase5/briefe-meldungen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Briefe statt Rollen | Um 1400 gab es gefaltete Briefe mit Wachssiegel, keine Rollen: In der Meldungsleiste liegt statt der Schriftrolle ein kleiner Faltbrief (`brief_klein.glb`). Die Schriftrolle bleibt im Spiel (Modell, Bühne, Ablauf, Thema-Maße `rolle_…`); die Bühne kennt jetzt beide Modelle (Nutzer). | 17.11.2026 |
| Siegel | Das Wachs trägt die Farbe der Meldungsart (wie bisher Rand der Marke), das Zeichen ist eingedrückt (Wachs um 60 % abgedunkelt; dieselben Zeichen wie die gezeichneten Siegel). Weil das Siegel im Modell in der Leiste nur etwa 13 Pixel groß wäre, vergrößert die Oberfläche es um seine Mitte auf 175 % (Maß `brief_siegel_prozent`; selbst entschieden, damit Farbe und Zeichen lesbar sind). | 17.11.2026 |
| Verhalten in der Leiste | Erscheinen mit leichtem Hüpfen; Leerlauf nur Drehung um Y, höchstens 2°, je Brief zeitversetzt; Weggehen ohne Hüpfen (kurzes Ausblenden). Neigung 12° nach oben zum Spieler, fest (Nutzer). | 17.11.2026 |
| Öffnen | Klick: Der große Brief (`brief_gross.glb`) erscheint zu in der Bildmitte, das Siegel bricht, er faltet sich auf (0,9 s). Ab 0,733 s liegt der Inhalt als Bild auf der Inhaltsfläche, offen liegt genau darüber die echte 2D-Tafel (scharfer Text, Knöpfe). Erledigt (Weglegen, ✕, Esc): zufalten ohne Hüpfen und weg (Nutzer). | 17.11.2026 |
| Ein Fenster | Es bleibt bei dem einen Brief-Fenster: Auch Briefe, die von selbst kommen (Stufe „Brief“, nach der Einblendung), falten sich jetzt in der Bildmitte auf statt rechts unten aufzugehen (selbst entschieden; dem Teamleiter gemeldet). Stapel, Blättern, Aufschub während der Ratssitzung und alle Knöpfe wie bisher. | 17.11.2026 |
| Größe und Strecken | Die Tafel ist 372 Pixel breit (= Inhaltsfläche 0,26 m; das Blatt damit 429 × 601 Pixel bei 1600 × 900, früheres Fenster 484 Pixel breit). Lange Briefe strecken das Blatt bis 0,60 m (859 Pixel) nach der Streckregel des Modells; was dann noch nicht passt, rollt. Kurze Briefe füllen das Blatt nicht: Knöpfe und Siegel stehen unten am Blatt. | 17.11.2026 |
| Abschalten | Kein neuer Schalter: „Siegel und Briefe bewegen“ aus – Faltbriefe stehen sofort da und still, der große Brief liegt sofort offen da und ist sofort weg. | 17.11.2026 |
| Unverändert | Feld 56 Pixel, höchstens sieben Meldungen, Zähler, Tooltip, Porträt am Siegel, Töne; die zentrale Einblendung und der Fuß der Briefe zeigen weiter das gezeichnete Wachssiegel bzw. die Medaille des Geheimnisses. | 17.11.2026 |

### 3D-Bücher mit Kamera-Schwenk in den Innenansichten (Branch phase5/buecher-innen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Vorgabe | Klick auf ein Buch im Raum: Die Kamera schwenkt in 0,8 s abgebremst hin, das Buch steht groß im Bild und klappt in 3D auf; darüber liegt die echte 2D-Tafel. Reiterwechsel blättert um, Esc oder Klick neben das Buch klappt es zu (ohne Hüpfen), die Kamera fährt zurück. Während des Schwenks ist nichts anklickbar (Nutzer). | 17.11.2026 |
| Drei Bücher | Personalbuch auf dem Lesepult (Werkraum jeder Werkstatt) → Personaltafel; Familienbuch auf dem Stubentisch (Wohnstube) → Familienbuch, das Wappenfeld trägt die Hausfarbe; Kontorbuch am Schreibpult (Werkraum) → Bericht mit Jahresrechnung, Rivalen, Umsätzen und Verlauf (das ist die heutige Tafel zu Einnahmen und Ausgaben; der ganze Jahresbericht bleibt ihr Knopf). | 17.11.2026 |
| Eigene Kamera | Eine eigene „Buchkamera“ in der Raumansicht, nicht die Raumkamera und nicht die Bühne der Schriftrollen (`SchriftrollenBuehne` bleibt unberührt, der Auftrag „3D-Briefe“ läuft parallel). Das Buch bleibt auf seinem Pult; die Kamera blickt senkrecht auf die Doppelseite, das Buch füllt höchstens 80 % der Bildhöhe. | 17.11.2026 |
| Tafel über dem Buch | Die Tafel öffnet sich erst, wenn die Seiten flach liegen (Zeiten des Modells). Alle drei Tafeln öffnen wie gewohnt in der Bildmitte (Fensterrahmen), also über dem Buch. Die Tafeln behalten ihr heutiges Aussehen (dunkler Grund), das Buch rahmt sie. | 17.11.2026 |
| Umblättern | Nur Familienbuch (Familie, Stammbaum, Chronik) und Bericht (vier Reiter) haben Reiter; die Personaltafel hat keine, dort blättert nichts (nichts dazuerfunden). Beim Blättern ist die Tafel weg, bis das Blatt liegt (Zeiten des Modells), der Inhalt wechselt währenddessen. Nach rechts liegende Reiter blättern vor, die anderen zurück. | 17.11.2026 |
| Abschalten | Kein neuer Schalter: „Siegel und Briefe bewegen“ (Einstellungen, Meldungen) gilt auch für die Bücher – aus: kein Schwenk, kein Klappen, kein Blättern, das Buch steht sofort offen im Bild und ist sofort wieder zu. Der Tooltip nennt die Bücher. | 17.11.2026 |
| Pulte | Das Lesepult ersetzt den alten Ständer `Bedienung_Personal_Buch` am selben Ort in derselben Richtung (seine Klickfläche und sein Schild bleiben). Das Schreibpult steht je Werkstatt an einer freien Wandstelle im Werkraum (Tabelle `SchreibpultPlaetze`), nicht vor Türen, Hoftor oder Arbeitsplätzen; geprüft mit Stufe 3. In der Schänke ist es eng: Das Pult steht knapp neben der Haustür. | 17.11.2026 |
| Fremde Häuser | Personal- und Kontorbuch öffnen sich nur in der eigenen Werkstatt (wie bisher die Tafeln), sonst kommt die bekannte Zeile im Protokoll. | 17.11.2026 |

### UI-Umbau „Zunftlade“, Teil 1: Lade und Zeitleiste nach Entwurf 3 (Branch phase5/zunftlade-1)

| Thema | Entscheidung | Datum |
|---|---|---|
| Konzept | Konzept D „Zunftlade“ (Entwurf 3): die Lade unten mittig mit Porträt-Fach und Fächern; etwa ein Viertel des Bildes (Nutzer). | 18.11.2026 |
| Genau nach Entwurf | Die erste Fassung (Werte als Raster, Betriebe als Fach, Knöpfe der alten Leiste) wich dem Nutzer zu stark ab („die Knopf-Zuordnung ist ganz anders“). Teil 1 folgt jetzt dem Entwurf in Anordnung, Zuordnung, Maßen und Abständen; die Fächer kommen schon mit Teil 1. Was im Spiel fehlt oder nicht passt, wird nicht erfunden, sondern gemeldet (Nutzer). | 19.11.2026 |
| Lade | 1280 × 210, Steinrand 16 oben und seitlich; je Seite eine Schiene (40) und drei Fächer. Links: Gulden, Ansehen, Stress; Fächer Familie, Betriebe, Bauen – drinnen Personal, Produktion, Lager. Rechts: AP, kleine Knöpfe Markt, Hinterzimmer, Menü; Fächer Rat, Bericht, Lexikon – drinnen Karren, Talentbaum, Zur Stadt. Mitte: Porträt im Steinbogen (232 × 214), Namensschild „Vorname · Stand“. | 19.11.2026 |
| Zeitleiste | Oben mittig, 840 breit: das Tagesband ganz oben (24 hoch, heller Strich als Zeiger), darunter links Pause und 1×–8×, rechts Jahreszeit, Jahr, Uhrzeit, Tagesabschnitt und Wetter (Nutzer). Sonne, Mond und die goldene Linie der Arbeitszeit entfallen dort, weil der Entwurf sie nicht hat. | 19.11.2026 |
| Stoffe | Rand aus Stein, Hauptflächen aus abgenutztem Holz, Schilder und (ab Teil 2) Fenster auf Pergament. **Keine selbst hinzugerechneten Effekte**: nur, was aus freien Texturen kommt – keine Verläufe, Schatten, Kerben, Flecken. Keine Löwen oder Seitenfiguren, der Nutzer liefert später etwas (Nutzer). Darum weicht das Spiel hier bewusst vom Entwurf ab: Dessen CSS legt Verläufe und Schatten über Holz, Fächer und Knöpfe, und sein Holz hat hinzugerechnete Kerben, Flecken und Krugringe. | 18.11.2026 |
| Meldungen | Rechts an der Lade angedockt und frei schwebend; es bleiben die 3D-Faltbriefe (der Entwurf zeigt Schriftrollen). **Kein Knopf „Verlauf“** (Nutzer). Der Reiter „Verlauf“ im Bericht bleibt. | 18.11.2026 |
| Ersetzt, nicht doppelt | Kopfzeile und Betriebsleiste entfallen ganz, ohne Einstellung zum Umschalten (im Auftrag erlaubt, nicht gebraucht). | 18.11.2026 |
| Thema | Alles Aussehen in `game/scenes/zunftlade_thema.tres` (Regel vom 14.11.2026), auch die Maße; der Code nennt nur Namen. Schrift in der Lade nie unter 15 (am Steam Deck bei Oberfläche 80 % sind das 12 Pixel). | 18.11.2026 |
| Fach „Betriebe“ | Der Entwurf öffnet ein Fenster mit Liste und Befehlen (das kommt mit den Lade-Fenstern). Bis dahin klappt das Fach über der Lade die Liste der eigenen Betriebe auf, mit den Knöpfen der alten Leiste (selbst entschieden, damit nichts verloren geht). | 19.11.2026 |
| Zeichen | Die Zeichen der Fächer und Knöpfe sind die SVG-Zeichen des Entwurfs (schlichte Platzhalter, kein Holzschnitt), als Dateien übernommen und protokolliert (selbst entschieden: so entspricht das Spiel dem Entwurf, bis es Holzschnitt-Zeichen gibt). | 19.11.2026 |
| Nicht im Entwurf | Ohne Platz in der Lade und darum ohne Knopf: Hafen (bleibt per Klick auf den Hafen), Entwickler (F12), die Zeile mit der Blickrichtung, das Wappen (der Entwurf hat den Wappen-Platz ausdrücklich gestrichen), der anklickbare Hinweis „n Punkte frei“ (steht jetzt als Zustand im Fach „Familie“). | 19.11.2026 |
| Teststufen des Tempos | 16× und 32× stehen nur mit den Entwickler-Optionen in der Zeitleiste, die Tasten 5 und 6 wirken immer (selbst entschieden, weil der Nutzer „1×–8×“ festgelegt hat). | 18.11.2026 |
| Raumleiste | Als Holzschild links über der Lade (wie das Schild im Entwurf), nur noch die Räume; „Zur Stadt“ ist ein Fach. | 19.11.2026 |
| Schriften | Es bleibt bei Alegreya und Germania One; die Grenze Gotisch des Entwurfs kommt nicht dazu (selbst entschieden: keine neue Schrift ohne Auftrag). | 18.11.2026 |

### UI-Umbau „Zunftlade“, Teil 2: Fenster und Tafeln auf Pergament (Branch phase5/zunftlade-2)

| Thema | Entscheidung | Datum |
|---|---|---|
| Stoff | Jedes Fenster: Rand aus Stein (16), Kopf aus Holz (46) mit Titel in Gold und rundem Schließknopf, Leib aus Pergament, Schrift in dunkler Tinte – wie im Entwurf. Ohne Verlauf, ohne Schatten, ohne Innenschatten (Nutzer: keine hinzugerechneten Effekte). | 19.11.2026 |
| Ein Kleid für alle | `Fensterkleid` hängt an jeder Tafel, die sich beim `Fensterrahmen` anmeldet; die Tafeln selbst sind nicht umgebaut. Der Titel kommt aus der Überschrift der Tafel (sie wandert in den Kopf) oder wird beim Anmelden genannt; eine Tafel ohne Überschrift (Auswahl) hat keinen Kopf (selbst entschieden). | 19.11.2026 |
| Eigenes Thema | `game/scenes/fenster_thema.tres` neben `zunftlade_thema.tres` (selbst entschieden, abweichend vom Plan „alles im Thema der Lade“): Es setzt die Grundtypen für alles auf dem Pergament; im Thema der Lade träfen sie auch die Lade. Ein eigenes Thema der Tafel (Rat) wird darübergemischt. | 19.11.2026 |
| Tinte | Helle Farben der alten Tafeln werden zentral in Tintenfarben umgerechnet statt an rund 800 Stellen von Hand (selbst entschieden: derselbe Weg wie die Lesbarkeit in `Schriften.cs`): Schrift → Tinte, Grau → leise Tinte, Gold → Rotbraun (Akzent), Rot → Warnung, Grün → gut; dunkle Kästen → durchscheinendes Braun. Mindestkontrast 4,5 : 1 gegen die mittlere Farbe des Pergaments. | 19.11.2026 |
| Knöpfe | Holz der Fächer mit schlichter Kante als Textur (`knopf.webp`), der gewählte golden (`knopf_an.webp`), gesperrt grau – ohne den Verlauf des Entwurfs. Die gestrichelte Kante gesperrter Befehle gibt es in Godot nicht: durchgezogen. | 19.11.2026 |
| Lage | Unterkante der Fenster 310 über dem Bildrand (Entwurf), Breite und Höhe wie die Tafel sie braucht (die feste Größe 1280 × 530 bekommen die Lade-Fenster mit Teil 3). Hohe Fenster reichen von der Zeitleiste bis an die Lade. | 19.11.2026 |
| Hinweise | Holztafel (Holz der Lade unter dunklem Schleier, Kante je Seite, festgeheftet golden), 360 breit. Zweite Ebene: die Verweise aufs Lexikon, die es schon gab. Am Feld Gulden steht jetzt der Gewinn des laufenden Jahres mit Posten (Entwurf: Jahressaldo) aus `Jahresbilanz.Gewinn`; die Zeile „Haushalt“ des Entwurfs fehlt, weil der Kern sie erst am Jahresende bucht. | 19.11.2026 |
| Rat | `rat_thema.tres`: Schrift auf dem Grund der Tafel in Tinte, Reiter wie die Fenster; die Knoten des Ämterbaums bleiben dunkle Karten auf ihrem Pergamentbild. Stimmrunde im Fensterkleid; Spruchband und Ratsbuch der Sitzung in Pergamentfarbe. | 20.11.2026 |
| Ausnahmen | Kein Kleid: 3D-Faltbrief (Nutzer: 3D-Briefe bleiben), Entscheidungsbrief (Teil 4), Hinterzimmer (anderer Auftrag, eigenes Thema; darum per Liste im Fensterrahmen ausgenommen statt in dessen Datei). | 19.11.2026 |

### UI-Umbau „Zunftlade“, Teil 3: Lade-Fenster der Fächer (Branch phase5/zunftlade-3)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hafen, Entwickler | Kein Hafen-Knopf (der Hafen öffnet per Klick aufs Gebäude), Entwickler bleibt F12 (Nutzer). | 19.11.2026 |
| Ein Fenster | Alle Fächer und der Knopf „Markt“ füllen dasselbe Lade-Fenster: 1280 × 530, Unterkante 310 über dem Bildrand, Inhalt höchstens 760 breit – wie im Entwurf. Aufbau: Einleitung, Kurzwerte, Befehle. | 20.11.2026 |
| Befehle | Ein Befehl zeigt Titel, Kosten (Gulden, AP) und Wirkung; gesperrt: grau mit Schloss, Grund und nächstem Schritt aus den Verbots-Abfragen des Kerns. Sofort wirken nur Befehle, die der Kern als Befehl hat (Wohnhaus ausbauen, Lehrling einstellen, Einrichtung kaufen); alles andere öffnet das ausführliche Fenster (selbst entschieden: nichts erfinden, nichts doppelt bauen). | 20.11.2026 |
| Kein Eingriff im Kern | Die im Plan genannten Abfragen gibt es schon: Jahressaldo = `Jahresbilanz.Gewinn` des laufenden Jahres, Sitzung = Jahresende (`Stadtrat.StimmrundeFrist`, `Sitzungsvorschau`), Lagerstand = `Betrieb.ImLager` und `LagerKapazitaetJeWare`. „Freie Bauplätze“ gibt es seit „nur noch Bauzonen“ nicht mehr. | 20.11.2026 |
| Zustandszeilen | Familie: offene Briefe, sonst freie Punkte · Betriebe: läuft/steht · Bauen: „Ausbau läuft“ · Rat: Amt, „tagt am Jahresende“, „Stimmrunde läuft“ · Bericht: „Jahr +312“ · Personal: „1 von 2“ · Lager: Stück bzw. „Lager voll“ · Karren: „unterwegs“/„am Betrieb“ · Talentbaum: „n Stücke zu haben“. | 20.11.2026 |
| Liste der Betriebe | Die Liste über der Lade aus Teil 1 ist entfallen; ihr Inhalt steht im Lade-Fenster „Betriebe“ (ohne Doppelklick: zwei Befehle je Betrieb). | 20.11.2026 |
| Porträt | Ein Klick aufs Porträt öffnet bis Teil 4 das Lade-Fenster „Familie“. | 20.11.2026 |

### UI-Umbau „Zunftlade“, Teil 4: Charakterseite und Entscheidungsbrief (Branch phase5/zunftlade-4)

| Thema | Entscheidung | Datum |
|---|---|---|
| Charakterseite | Klick aufs Porträt der Lade öffnet die Charakterseite des Oberhaupts (zweiter Klick schließt): Fenster in der Größe der Lade-Fenster, Name im Kopf, Reiter Überblick · Lebensweg · Stammbaum · Chronik, drei Spalten wie im Entwurf (Porträt · Werte und Züge · Talente mit „Üben“ und Familie). | 20.11.2026 |
| Wiederverwendung | Kein zweites Fenster: `CharakterAnzeige` baut für das eigene Oberhaupt die Seite, sonst das bisherige Fenster; Lebensweg, Sterne, Medaillons der Züge und Stressbalken sind dieselben Bausteine (selbst entschieden). Die Medaillons bleiben kräftig gemalt (Nutzer, 28.10.2026). | 20.11.2026 |
| Stammbaum, Chronik | Die beiden Reiter öffnen das Familienbuch auf dem Reiter; sie werden nicht ein zweites Mal gebaut (selbst entschieden). | 20.11.2026 |
| Entscheidungsbrief | Im neuen Stoff an der Stelle der Lade-Fenster: links Absender, Text, Frist; rechts die Wahlen als Befehle mit ihren Folgen, „endgültig“ statt roter Schrift. Farbband und Wachssiegel im Fuß entfallen (der Entwurf hat sie nicht); das Feder-Siegel der Meldungsleiste bleibt. | 20.11.2026 |

### UI-Umbau „Zunftlade“, Teil 5: Formate und Skalierung (Branch phase5/zunftlade-5)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bezug | Die Oberfläche ist für 1920 × 1080 gezeichnet. Neue Einstellung „Größe nach Fensterhöhe“ (Standard an): Faktor = Fensterhöhe / 1080, begrenzt auf 0,8 bis 2; der Regler „Größe der Oberfläche“ (75–200 %) gilt von dort aus weiter (Plan: automatisch, weiter von Hand einstellbar). | 20.11.2026 |
| Untergrenze | 0,8 (Steam Deck 1280 × 800: genau 80 %, die Lade füllt dann die Breite). Kleinere Fenster bekommen keine kleinere Oberfläche, die Tafeln rollen (selbst entschieden: Schrift mindestens 12 Pixel am Gerät geht vor). | 20.11.2026 |
| Mindestschrift | `Schriften.MindestGroesse` von 14 auf 15: Bei 80 % sind das 12 Pixel. Betrifft die kleinsten Texte aller Tafeln (Tabellenköpfe, Hilfezeilen). | 20.11.2026 |
| 21:9 | Lade, Zeitleiste und Fenster stehen immer in der Bildmitte. Neue Einstellung „Randabstand rechts“ (0–600 Einheiten, Standard 0) für die Tafeln am rechten Rand; es gibt links keine Eck-Elemente mehr (Schild der Räume und Meldungen hängen an der Lade). Kein automatischer Wert (selbst entschieden: nichts dazuerfinden). | 20.11.2026 |
| Handbuch | Die vier Bilder des Kapitels Steuerung sind neu aufgenommen (1600 × 900, Oberfläche dabei 83 %) und neu nummeriert; `tools/handbuch/aufnehmen.sh` und `bilder.json` sind an Lade, Zeitleiste und Startoptionen angepasst (begründete Ausnahme im Bereich infra: es sind die Werkzeuge dieser Bilder). | 20.11.2026 |


### Hinterzimmer als „Schwarzes Buch“, Schritt 1 (Branch phase5/hinterzimmer-buch)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufbau (Nutzer, Variante C des Entwurfs vom 18.11.) | Ein Haus je Doppelseite statt aller Häuser untereinander. Vier Lesebänder rechts als Kapitel: „Heute Nacht“, „Die Häuser“, „Eigene Leute“, „Wachen, Briefe“. Register über dem Buch und Blätterknöpfe am Fuß wechseln das Haus; Kapitel und Haus bleiben über Schließen und Öffnen erhalten. Schritt 1 ist nur die 2D-Tafel, das Buchmodell folgt. | 19.11.2026 |
| Doppelseite eines Hauses | Links Steckbrief (Wappen, Oberhaupt, Stand und Ansehen, Vermögen, Beweise), je Betrieb Diebstahl, Sabotage und Einbruch der eigenen Leute, Wohnhaus (Einbruch, Brand), Karren im Umland (Überfall). Rechts Oberhaupt (Krötenschleim, Giftdolche), Ruf und Rat (Hetzschrift, Blume der Zwietracht), Erpressung. | 19.11.2026 |
| Tat-Zeile | Feste Spalten: Name und Folge, Chance in Prozent mit Balken, Preis und Aktionspunkte, Knopf. Schwere Vergehen (Überfall, Giftdolch, Entführung) tragen die Marke „Kerker“. Bestelltes steht golden in der Zeile. Zahlen stehen nicht mehr im Knopftext. | 19.11.2026 |
| Gesperrtes sofort sichtbar (wichtigster Befund) | Rote Sperrleiste direkt unter dem Titel, wenn der Raum „Hinterzimmer“ fehlt oder das Oberhaupt im Kerker sitzt: Überschrift „Gesperrt: Banden anheuern, Erpresserbriefe schreiben.“, Grund aus dem Kern (`Wohnungswesen.BefehlOhneRaum`), nächster Schritt (`RaumAnbauenVerboten`), Knopf „Zum Wohnhaus“. Betroffene Zeilen sind grau mit „gesperrt“ statt eines Knopfs. Zu Spielbeginn betrifft das Banden und Erpresserbriefe; Gift, Hetzschrift und Zwietracht brauchen den Raum laut Daten nicht und bleiben bestellbar. | 19.11.2026 |
| Eigener Grund in der Zeile (selbst entschieden) | Was nur eine Tat sperrt, steht rot an Stelle der Folge, der Knopf ist gesperrt: „Erst ab 3 Beweisen – ihr habt 0“, „Das Haus hat keine Karren im Umland“ (die Zeile Überfall steht jetzt immer da), „Erst ab Unterschlupf“, fehlende Aktionspunkte, die Gründe des Kerns (`Diebeswesen.Verboten`, `GiftVerboten`, `ZwietrachtVerboten`). | 19.11.2026 |
| Rückmeldung und Post oben | Die Antwort auf den letzten Befehl (grün oder rot) steht über dem Buch statt unter der Tafel. Wartet ein Brief an euch, steht eine goldene Zeile mit „Zu den Briefen“ oben. | 19.11.2026 |
| Regeltext | Steht im Kapitel „Heute Nacht“ am Fuß der rechten Seite und im Tooltip des Titels; auf dem Einband stehen Aktionspunkte und die Zahl des Bestellten. | 19.11.2026 |
| Höhe (Nutzer: ohne Rollen bei 1600 × 900 und 1920 × 1080) | Die Hausseite passt bei beiden Auflösungen ohne Rollen, auch mit Sperrzettel und als Dieb (Zeile „Einbruch (eigene Leute)“): Titel und Aktionspunkte stehen neben dem Buch auf dem Einband statt darüber, der Sperrzettel hat zwei Zeilen, der Steckbrief zwei Zeilen neben dem Wappen, Wohnhaus und Karren sind eine Gruppe „Wohnhaus und Umland“, die Folge-Texte sind einzeilig (Einzelheiten im Tooltip), der Knopf „Schließen“ am Fuß entfällt (✕ und Esc bleiben). Alle Kapitel haben dieselbe Mindesthöhe, das Buch springt beim Kapitelwechsel nicht. Grenze: Ein Haus mit zwei oder mehr Betrieben braucht bei 1600 × 900 mehr Platz, dann rollt die Tafel. | 19.11.2026 |
| Klicktest | Vulkan auf der Grafikkarte nach frischem Import, auf dem Stand mit der Zunftlade (20.11.2026), 1600 × 900: Spielbeginn ohne Raum, zweites Haus über das Register, mit Raum (Diebstahl bestellt, Rückmeldung als Zettel, Zähler), „Heute Nacht“, Erpresserbrief an euch im Kapitel „Wachen, Briefe“ (mit Siegel), Dieb mit „Eigene Leute“ und Hausseite; 1920 × 1080: ohne und mit Raum. Nicht geprüft: eigener Erpresserbrief mit 3 Beweisen, Schutzgeld und Entführung ab höherer Stufe, Kerker, Tooltips, mehr als drei Häuser im Register, Oberflächengröße über 100 %. | 20.11.2026 |
| Abstand zum Entwurf (ehrlich) | Gleich: Ledereinband mit innerer Linie, zwei pergamentfarbene Seiten mit Falz, vier Lesebänder in den Farben des Entwurfs rechts, Register über der rechten Seite, Tintenfarben, Zeichen vor jeder Tat und an den Bändern, rote Initiale, gepunktete Zeilenlinien, Marke „Kerker“, Gruppentitel in gebrochener Schrift mit Linie, dunkle Knöpfe, Blättern am Seitenfuß. Anders: Wappen statt Bildnis-Kasten, Bänder rechteckig (ohne Schwalbenschwanz) und auf dem Einband statt frei neben dem Buch, das Buch ist breiter, die Seite ist ruhiges Papier statt der gefleckten Pergament-Aufnahme des Entwurfs (Wunsch des Nutzers), Falz als Linie mit Schatten statt Verlauf, keine Seitenzahl, Preis und AP in einer Spalte, Auswahlliste im dunklen Standardstil. Die Zeichen sind bei gesperrten Taten blass und mit 27 Pixeln klein. | 20.11.2026 |
| Briefe an euch (selbst entschieden) | Bleiben mit „Zahlen“ und „Ablehnen“ im Kapitel „Wachen, Briefe“, damit keine Funktion entfällt; die Frage „nur Verweis“ steht unter „Offen“. | 19.11.2026 |
| Thema | Eigenes Thema `hinterzimmer_thema.tres` mit `HinterzimmerStil` nach dem Muster der Ratskammer: keine Farbe und keine Größe im Code. Fensterrahmen und andere Themen sind unberührt. | 19.11.2026 |
| Aussehen als Buch (Nutzer: „sieht mit UI nicht wie ein Buch aus“) | Kein dunkles Standardfenster mehr. Die Tafel ist der Ledereinband mit Prägelinie; darauf der Buchblock mit zwei Pergamentseiten und Falz; Schrift in dunkler Tinte (Farben des Entwurfs: Tinte `#24180d`, zweite Tinte `#5d4826`, Rot); Überschriften der Gruppen in gebrochener Schrift mit Tintenlinie; Knöpfe dunkel mit heller Schrift wie im Entwurf. Vier Lesebänder in den Farben des Entwurfs (Rot, Blau, Grün, Ocker) hängen am rechten Buchrand, das aufgeschlagene ragt weiter heraus. Register der Häuser als Pergamentreiter über der rechten Seite, Blättern am Fuß der Seiten. Titel, Aktionspunkte und Bestelltes stehen golden bzw. hell auf dem Einband über den Lesebändern, ✕ und Nadel des Fensterrahmens in der Ecke des Einbands. Sperre, Post und Rückmeldung sind Zettel über dem Buch. | 19.11.2026 |
| Texturen (Nutzer: nur frei, keine hinzugerechneten Effekte; 20.11.: „ruhigeres Pergament“) | Seiten: ambientCG „Paper 002“ (Lennart Demes, CC0), helles Papier mit feinen, gleichmäßigen Einschlüssen, im Thema pergamentfarben getönt (`modulate_color`); zwei Ausschnitte gleicher Größe für links und rechts, ohne Verzerrung. Die erste Wahl, die Commons-Aufnahme „Pergament.1.jpg“ (Haarseite mit kräftigem Fleckenmuster), wirkte hinter der Schrift zu unruhig und ist entfernt. Leder: Poly Haven „Brown Leather“ (Rob Tuytel, CC0). Beide Dateien unverändert übernommen (Prüfsummen in `game/assets/oberflaeche/hinterzimmer/HERKUNFT.md`). Schatten von Falz und Buchblock sind Schatten der Themenflächen, nichts ist in die Bilder gerechnet. Protokollzeile und Danksagung eingetragen. | 20.11.2026 |
| Zeichen, Initiale, Punktlinien (Nutzer, 20.11.: „Zeichen bitte“) | Die 16 Zeichen des Entwurfs als SVG wie bei der Zunftlade (aus dem Entwurf herausgelöst, im Protokoll als KI-Inhalt, `docs/assets/prompts/hinterzimmer_zeichen.md`): farbiger Kreis und dunkle Striche vor jeder Tat, vier davon mit hellem Strich an den Lesebändern. Seitentitel mit roter, größerer Initiale; gepunktete Linie zwischen den Taten einer Gruppe. Dafür ist die Seite 34 Pixel breiter. | 20.11.2026 |
| Startoptionen | `--hinterzimmer=<1\|nacht\|haeuser\|leute\|schutz>` öffnet auf einem Kapitel; `--raumanbauen=<Kennung>` baut für den Klicktest den Raum an (nach `--aufsteigen=1 --vermoegen=30000`). | 19.11.2026 |

### Raum anbauen in der Wohnhaus-Tafel (Branch phase5/raum-anbauen)

| Thema | Entscheidung | Datum |
|---|---|---|
| Knopf | Reiter „Haus“ der Wohnhaus-Tafel: Liste „Räume zum Anbauen (endgültig)“, je wählbarem Raum Name, Wirkung, Preis (`Baupreis`) und „Anbauen“. Gesperrt: ausgegraut, Grund aus `RaumAnbauenVerboten` plus nächster Schritt („das Wohnhaus ausbauen“ bzw. „Geld zurücklegen“). | 20.11.2026 |
| Rückfrage | Selbst entschieden: im Tafelzeilen-Platz statt eigenem Dialog – ein Klick auf „Anbauen“ ersetzt den Knopf durch „Endgültig, 700 Gulden. Anbauen?“ mit Ja/Nein; Ja sendet `RaumAnbauen`. Wirkungstexte der Räume stehen in der Oberfläche (`RaumWirkung`), nicht in den Daten. | 20.11.2026 |

### UI-Umbau „Zunftlade“, Rest: Menü über der Lade, plastische Zeichen (Branch phase5/zunftlade-rest)

| Thema | Entscheidung | Datum |
|---|---|---|
| Spielmenü, Einstellungen, Hilfe | Stehen wie die Fenster über der Lade: waagrecht in der Bildmitte, Unterkante `fenster_unten` (310) über dem Bildrand; eine hohe Tafel (Einstellungen) rollt zwischen Zeitleiste und Lade. Neuer Behälter `UeberLade` statt `Hauptmenue.Mitte()`, die Lage rechnet `Fensterrahmen.LageUeberLade` für beide. Der Stoff (Steinrand, Pergament, Holzkopf) war seit Teil 2 schon derselbe. Im Hauptmenü bleiben die Einstellungen in der Bildmitte (dort gibt es keine Lade). | 20.11.2026 |
| Zeichen der Fächer | Plastisch statt Holzschnitt (Nutzer: die Oberfläche ist seit dem Neudesign plastisch). Nach zwei Proben eigener Zeichnungen hat der Nutzer freie Zeichen aus dem Netz gewählt: 15 Zeichen von game-icons.net (Lorc, Delapouite; CC BY 3.0), in Beschlag-Machart. Zuordnung: Familie three-friends, Betriebe anvil-impact, Bauen hammer-nails, Rat round-table, Bericht scroll-unfurled, Lexikon open-book, Personal person, Produktion gear-hammer, Lager wooden-crate, Karren cartwheel, Talentbaum tree-growth, Zur Stadt medieval-gate, Markt scales, Hinterzimmer domino-mask, Menü cog. | 20.11.2026 |
| Machart | `tools/oberflaeche/zunftlade_zeichen.py` zeichnet die fremden Formen als alten Messingbeschlag: Schlagschatten, Schmutzrand, Licht- und Schattenkante als versetzte Flächen, Licht von links oben, alle Punkte sanft verzogen (feste Welle, kein Zufall); kein Filter, kein Verlauf, kein Shader. Dellen, Kratzer und blanke Stellen der eigenen Probe sind entfallen (selbst entschieden: sie waren je Form von Hand gesetzt). Quellen unverändert in `tools/oberflaeche/zunftlade_zeichen_quellen/`. | 20.11.2026 |
| Namensnennung | CC BY 3.0 verlangt sie: „Icons made by Lorc and Delapouite. Available on https://game-icons.net“ steht in der Danksagung des Spiels (`danksagung_quelle.json`), im Asset-Protokoll und in `HERKUNFT.md`. | 20.11.2026 |
| Größe | Im Fach 32 statt 26 Einheiten (`symbol_fach`; selbst entschieden: die dunkleren Zeichen mit Kanten brauchen die Fläche, um lesbar zu bleiben), an den kleinen Knöpfen weiter 18. Gulden, Ansehen, Pause, Weiter, Schloss und Gefahr sind keine Fächer und bleiben die schlichten Zeichen des Entwurfs. | 20.11.2026 |

### Flackernde Tafeln, offene Auswahllisten, wandernde Auswahltafel (Branch fix/ui-flackern)

| Thema | Entscheidung | Datum |
|---|---|---|
| Lade-Fenster | Ursache des Flackerns (Ratsfenster, Betriebe usw.): Der Inhalt wurde bei jedem Zahlenwechsel neu gebaut (der Rat zählt die Zeit bis zur Sitzung mit), und ein neuer Text mit Zeilenumbruch misst ein Bild lang mit Breite 0 – das Fenster sprang auf die dreifache Höhe. Jetzt baut `LadeFensterAnzeige` nur bei geändertem Gerüst (Titel, Zeilennamen, Befehle) neu; sonst tauscht sie Texte und Aktion an Ort und Stelle (`LadeBefehlKnopf.Auffrischen`). | 21.11.2026 |
| Rollbereich | Allgemein für alle Tafeln: Eine neue Größe gilt erst, wenn sie zwei Bilder hintereinander gemessen wurde (außer beim ersten Messen). Ein Ausreißer von einem Bild nach einem Neuaufbau verändert Tafel und Lage nicht mehr. | 21.11.2026 |
| Auswahlliste | Ursache: `InnenTafel.PopupOffen` sah die Liste eines `OptionButton` nie (innerer Knoten, `GetChildren()` ohne `true`), die Tafel baute sich unter der offenen Liste neu auf (Preise und Fortschritt ändern sich ständig). Jetzt `GetChildren(true)`; dazu kein Neuaufbau, solange die linke Maustaste gedrückt ist. Der Fortschrittsbalken der Produktionstafel wird an Ort und Stelle nachgezogen und steht nicht mehr im Gerüst. | 21.11.2026 |
| Auswahltafel | Ursache des Mitwanderns: Ihre Lage wurde jedes Bild mit dem aktuellen Bild des Handschuhs neu gerechnet (`Mauszeiger.ZeigerBereich`, ändert sich mit Neigung und Haltung). Das Zeigerbild wird jetzt beim Öffnen eingefroren (`Tooltips.Lage` mit Zeigerbild, `Tipp.Zeiger`, Klickort in `Hauptszene`). Gilt auch für lose Tooltips. | 21.11.2026 |

### Meldungen nur als Brief (Branch phase5/meldungen-nur-brief)

| Thema | Entscheidung | Datum |
|---|---|---|
| Einblendung | Das Pergament-Fenster mit Siegel, Titel und Text entfällt ganz (`EinblendungAnzeige`, `Einblendungsreihe`, ihre Tests, Varianten und Maße im Thema). Jede Meldung der Stufe Siegel oder Brief erscheint nur als geschlossener Faltbrief in der Ecke; Ton bleibt (Siegel-Klopfer, Glocke bei Gefahr). | Nutzer 21.11.2026 |
| Öffnen | Nur per Klick auf den Faltbrief; `BriefAnzeige.Einreihen` (öffnete von selbst), der Aufschub hinter Sitzung und Stimmrunde (`Briefaufschub`, `Briefphase`, `BriefAnzeige.Ruht`) und ihre Tests sind samt dem ungenutzten `EinzelBrief` entfernt (die Ecke ist dort ohnehin verdeckt). | Nutzer 21.11.2026 |
| Tempo | Aufklappen mit `brief_gross_tempo_prozent` = 400 (statt Clip-Länge, etwa 0,23 s); bei „Siegel und Briefe bewegen“ aus weiter sofort offen. Der Schalter bleibt, sein Hilfetext stimmt weiter. | selbst entschieden |
| Schließen | ✕, „Weglegen“, „Hinsehen“ und der Zielknopf legen den ganzen Stapel weg, ohne Zufalten (`BriefAnzeige.Weglegen`). | Nutzer 21.11.2026 |
| Stufe Brief | Gleicher Weg wie Siegel (stapelt nach Thema); Jahresbericht, Nacht, Starthinweis, Fristbrief sind eigene Faltbriefe mit Schlüssel `brief:…`, ohne Stapel. | selbst entschieden |


### Briefablage im Kontorbuch (Branch phase5/briefablage)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ort | Der Reiter „Verlauf“ des Berichts (Kontorbuch, Lade-Fach „Bericht“) heißt **Briefablage**; kein neuer Knopf. Startoption `--bericht=protokoll` bleibt | 22.11.2026 |
| Speicherung | Die Ablage liest `Stadtwirtschaft.Meldungsverlauf` (500 Meldungen, schon im Spielstand); nach dem Laden bleibt sie. Kern und `Speicherstand.cs` unverändert; mehr als 500 würde eine Kern-Änderung brauchen | 22.11.2026 |
| Eintrag | Datum, Absender (`Art.Absender`), Betreff (`Art.Titel`), Text (höchstens 3 Zeilen); Ablage in Typ-Varianten der Zunftlade (`LadeText`, `LadeTextLeise`, `LadeTextWarnung`, `LadeKnopfKlein`), Maße `ablage_*` in `zunftlade_thema.tres` | 22.11.2026 |
| Filter | Herkunft (Alles, Mein Haus, Rivalen) und Art (die sechs Themen aus `meldungen.json`) zugleich; 60 Einträge, „Ältere Briefe“ mehr | 22.11.2026 |
| Klick | Legt den Brief wie damals auf (`Hauptszene.AblageBriefOeffnen`: Absender, Betreff, Text, Porträt, Zielknopf), statt gleich zum Ziel zu springen | 22.11.2026 |

### Tooltips schlicht (Branch phase5/tooltips-schlicht)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aussehen | Die Tooltips sind schlicht (Wunsch des Nutzers): dunkler einfarbiger Grund mit dünnem goldenem Rand wie das Hauptmenü, helle Schrift, Überschrift in Gold; kein Holz, kein Pergament. Es ist nur `game/scenes/tooltip_thema.tres` geändert (Grund-Kachel entfällt, `schleier` deckt fast voll, `kante_breite` 1, alle Seiten in Gold, `kante_fest` helleres Gold); `Tooltips.cs` unverändert. Das Holz der Lade bleibt im Zunftlade-Thema. | 22.11.2026 |
| Zweite Ebene | Unterstrichene Begriffe öffnen weiter einen zweiten Tooltip derselben schlichten Art. | 22.11.2026 |
| Nicht angefasst | Hauptmenü, Kartenwerkstatt, Fenster und Tafeln (Pergament). Der kleine Bauplatz-Hinweis der Baumodus-Tafel (`BauAnzeige`, eigener Stilkasten im Code) war schon dunkel mit goldenem Rand. | 22.11.2026 |
| Kürzungen | Lange Tooltip-Texte wurden nur gesichtet, nicht gekürzt; Vorschläge siehe Liste des Teamleiters (Einstellungen-Beleuchtung, Familien-Glaube, Zeitstrahl, Wohnhaus, AP-Liste). | 22.11.2026 |

### Ahtnentum in der Oberfläche (Branch phase5/ahtnentum)

| Thema | Entscheidung | Datum |
|---|---|---|
| Glaubenswahl | Neue Partie: alle vier Bekenntnisse im Feld „Glaube“, nicht mögliche ausgegraut mit dem Grund aus `GlaubeDaten.StartglaubeVerboten` im Tooltip; Orks und Oger zeigen nur den Naturglauben. KI-Zeilen: dieselbe Sperre, sobald ein Volk gewählt ist (Glaube springt sonst auf „zufällig“). | 23.11.2026 |
| Kern-Ergänzung | `StartglaubeVerboten` und `AufnahmeGrund` liegen jetzt auch in `GlaubeDaten` (öffentlich), damit das Hauptmenü ohne Welt fragen kann; `Glaubenswesen` delegiert. Verhalten unverändert. | 23.11.2026 |
| Familienbuch | Übertritt-Knöpfe für alle anderen Bekenntnisse (Grund aus `KonvertierenVerboten` als Tooltip), Stammbaum/Brautschau mit `Kurzname()`; Heirat: Folge „Paar und Kinder werden neuahtnisch“ im Tooltip der Volk-Spalte und von „Heiraten“, Sperre als „Kirche im Weg“ mit Grund. | 23.11.2026 |
| Rat, Dom | Ratsantrag Stadtglaube: alle vier Bekenntnisse; Dom-Infotext nennt Altahtnen und Neuahtnen. Konfessionszeichen (Grafik) nicht gemacht, nichts erfunden. | 23.11.2026 |

### Knopf „Entwickler“ im Spielmenü (Branch phase5/entwickler-knopf)

| Thema | Entscheidung | Datum |
|---|---|---|
| Knopf | Im Spielmenü steht „Entwickler (F12)“ (nach „Hilfe“), nur sichtbar mit dem Haken „Entwickler-Optionen“ (`Entwickler.Aktiv`); Klick schließt das Menü (Pause wie vorher) und öffnet das Fenster. Der Haken auf der Starttafel bleibt. | 23.11.2026 |
| Betriebsleiste | Der alte Knopf in der Betriebsleiste fehlt zu Recht: Kopfzeile und Betriebsleiste entfielen mit dem Zunftlade-Umbau (18.11.2026); nur Kommentare erwähnten ihn noch, jetzt berichtigt. | 23.11.2026 |

### Karren selbst fahren (Paket K2, Branch phase5/karren-selbst)

| Thema | Entscheidung | Datum |
|---|---|---|
| Tafeln | Zwei Tafeln auf dem Grund `InnenTafel` (Basis `KarrenTafel`): Transportmenü `KarrenFahrtAnzeige` (alle Karren des Hauses ankreuzen, Ziel aus der Liste, Eskorte je Fahrt, „Losschicken“ und „Zurück zum Heimatbetrieb“), Ladefenster `KarrenLadeAnzeige` (laden, abladen, „Alles abladen“) (K2b, 23.11.: das Handelsfenster entfällt, gehandelt wird nur im Marktmenü, siehe „Handel im Marktmenü“). Karren werden über Heimatbetrieb und Nummer angesprochen; eine Auswahl über mehrere Heimatbetriebe sendet einen Befehl je Betrieb. Maße, Farben und Schrift aus `fenster_thema.tres` (Maße „karren_…“, Farben `FensterStil.Farbe`). | 23.11.2026 |
| Zugänge | „Karren fahren …“ im Bedienfeld (ersetzt „Handel am Markt …“, solange selbst gefahren wird), in der Zunftlade (Fach „Karren“), im Karrenhof; `--tafel=fahrt\|laden` mit `--innen` (`handel` öffnet das Marktmenü). Aus dem Transportmenü führen „Beladen …“ in das Ladefenster und „Handeln …“ (am Markt) ins Marktmenü mit diesem Karren vorgewählt. | 23.11.2026 |
| Schnittstelle K3 | `KarrenFahrtAnzeige.ZielWahlImBild(bool)` meldet, dass die Wahl im Bild beginnt oder endet; die Stadtansicht ruft nach dem Klick aufs Gebäude `ZielSetzen(betriebsname)` (null = Markt); `ZielGewaehlt(name)` meldet jedes gewählte Ziel. Die Tafel wird über `Hauptszene._fahrtTafel` erreicht. | 23.11.2026 |
| Handelsauftrag | Wo `VerwalterhandelVerboten(spieler)` einen Grund nennt, fehlt der Handelsauftrag im Marktfenster (`MarktAnzeige`) und der Knopf im Bedienfeld. | 23.11.2026 |
| Handel im Marktmenü (K2b) | Nutzer 23.11.: gehandelt wird nur im Marktmenü und nur mit eigenem Karren am Markt (`MarktAnzeige.Karren.cs`): Karren wählen, Ladung und freie Flächen, verkaufen aus der Ladung, kaufen in die Ladung (`KarrenHandeln`, Gründe aus `KarrenHandelnVerboten`); ohne Karren am Markt der Hinweis „Kein Karren am Markt – schicke einen Karren her, um zu handeln.“ Der Block ersetzt im Selbstfahren das Handelsfenster; beim Selbstfahren gibt es weiter keinen Handelsauftrag (Kern: `VerwalterhandelVerboten`). Kasse nach Verkauf: Erlös minus Marktsteuer (5 %), kein Fehler; die Meldung nennt den Erlös vor Steuer. | 23.11.2026 |
| Neue Partien | Menü „Neue Partie“ und Start ohne Menü setzen `KarrenSelbstFahren = true`; `--karrenselbst=0` schaltet es für einen Start aus. Entwicklerfenster: Haken „Karren fahren automatisch“ (`EntwicklerKarrenAutomatisch`), der Stand kommt aus `Stadtwirtschaft.KarrenAutomatisch`. | 23.11.2026 |
| Meldung | Neue Art „KarrenAngekommen“ in `meldungen.json` (Thema Handel, eigenes Haus als Siegel, sonst nur Verlauf, ohne Textmuster über die Kern-Art). | 23.11.2026 |

### Karren selbst fahren: Hafen und Einkauf ohne Spanne (K4, Branch phase5/karren-k4)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hafen als Ziel | Das Transportmenü (`KarrenFahrtAnzeige`) führt „Hafen“ in der Zielliste, wo `Schiffahrt.KarrenZumHafen` gilt (im Winter und bei Eis „Hafen (geschlossen)“, nur mit Hinweis); `Losschicken` sendet `KarrenLosschicken(…, Hafen: true)`, gesperrte Knöpfe nennen den Grund aus `KarrenLosschickenVerboten(…, hafen)`. `ZielSetzen`, `ZielVorgeben` und `ZielGewaehlt` tragen jetzt zusätzlich das Hafen-Flag. | 24.11.2026 |
| Ziel im Bild | Die Wahl im Bild (`Stadtansicht.Karrenziel.cs`) nimmt auch einen Klick auf Hafen und Hafenbauten an (Kennung `hafen:`), mit Ring am Liegeplatz und Namen unter der Maus; ohne Karrenhafen die Absage „In dieser Stadt fahren Karren nicht zum Hafen“. | 24.11.2026 |
| Marktmenü | Karren am Hafen handeln im selben Fenster (Text „Markt oder Hafen“, Karrenliste mit Ort); der Hinweis „Einkauf zum Marktpreis ohne Händlerspanne“ steht über dem Kaufen, der Preis kommt aus `Stadtwirtschaft.KarrenKaufpreis` (nicht mehr `HandKaufpreis`). Der Handelsauftrag des Verwalters bleibt bei `HandKaufpreis`. | 24.11.2026 |
| Bild (K3, klein) | Fahrten Markt ↔ Hafen und von/zu einem anderen Betrieb mit Hafen zeichnet `Stadtansicht.Karrenfahrt.cs` als Sonderfahrt: Halt des einen Handelsorts, Strecke des Kerns (`StreckeZwischenHandelsorten`), Halt des anderen; der Halt am Hafen ist das Ende des Hafenwegs. | 24.11.2026 |

### Starthinweis zum Lehrling (PR #580)

| Thema | Entscheidung | Datum |
|---|---|---|
| Hinweis | Zum Partiestart liegt ein Brief des Haushofmeisters da: „Eure Werkstatt hat einen Lehrling – im Personalbuch stellt Ihr weitere ein.“ (Wortlaut nach Betriebsart); der Zielknopf öffnet das Personalbuch. Der Weg stand seit PR #318 in `Hauptszene.Starthinweis.cs` und blieb nur im Offen-Punkt von kern.md stehen; jetzt dort gestrichen, Doku zu `--starthinweis` angeglichen. Nur neue Partie, kein Spielstand; jeder Mensch bekommt ihn zu seiner Werkstatt. Die KI stellt weiter sofort ein (Frage „KI ebenfalls mit Lehrling starten?“ entschieden: nein, Offen-Punkt in kern.md gestrichen). | Nutzer 30.11.2026 |

### Bauvorschau an der Front mit Abriss-Geld (Häuserzeilen PR 6, Branch phase5/zeilen-oberflaeche-6)

| Thema | Entscheidung | Datum |
|---|---|---|
| Einrasten | Bei Zeilen rastet der Umriss zuerst an der Front ein (`AnDieFront`, bis 16 m; die Oberfläche schickt `BauBefehl.Front`), sonst frei auf dem Raster. Die freie Form bleibt (Frage 3 im Kern: Abschaffen erst, wenn alle nur die Frontform schicken – das ist Sache des Kerns). | 22.11.2026 |
| Anzeige | Orange Marken auf weichenden Kulissen und Einwohnerhäusern, Text am Umriss mit Abriss-Geld, Platzwahl-Tafel mit „Geld reicht / es fehlen“, Rückfrage mit eigener Zeile „Abriss-Geld“ (Tooltip nach Art und Lage), Bauzeit mit Abriss, Hinweis auf den Umzug des Haushalts. Alles liest `Bauvorschau` bzw. `Bauen.Abriss`; Preise stehen nur im Kern. | 22.11.2026 |
| Spielstand zu alt | Die Liste nennt „Spielstand zu alt“ und rät zur neuen Partie; die Meldung beim Laden stammt aus dem Kern. | 22.11.2026 |
| Aufräumen | Die Kartenwerkstatt fragt die gestrichene Regel „einwohnerplaetze“ nicht mehr ab (Tooltip und Klick-Sprung entfernt). | 22.11.2026 |

### Alte Tafeln auf das Thema, Gruppe 1: Wohnhaus, Bericht, Verkauf (Branch phase5/tafeln-thema-1)

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | `WohnhausAnzeige`, `BerichtAnzeige` und `VerkaufAnzeige` haben keine festen Farben, Schriftgrößen, Abstände und Breiten mehr im Code; Beschriftungen, Knöpfe, Auswahlfelder, Reiter, Spalten, Ränder und der Hinweiskasten im Verkaufsfenster sind Typvariationen in `fenster_thema.tres` (`Tafel…`), die Breiten stehen in `FensterMasse` (`wohnhaus_breite`, `bericht_breite`, `verkauf_breite`, `tafel_kopf_platz` …). Der dunkle Kasten der Tafel selbst entfällt, das Fensterkleid liefert Pergament und Rand. | 02.12.2026 |
| Schriftgrößen | Die Typen tragen die **wirksamen** Größen von vorher: `Schriften.Einrichten` hob die Überschreibungen von 12–14 auf 15 (Text +1, mindestens 15), Beschriftungen mit Typvariation fasst es nicht an – darum steht 15 (statt 13/14) im Thema, 16 für 15, 18 für 17, bei Überschriften ab 20 die Größe unverändert mit Germania One. Die Wohnraum-Typen sind von 13/14 auf 15 gezogen (sie waren vorher nur im Thema kleiner als auf dem Bild). | 02.12.2026 |
| Farben | Gold → `akzent`, Grau → `tinte_leise`, Rot → `warnung`, Grün → `gut`, helle Schrift → `tinte` – so wie `FensterStil.Tinte` sie bisher umrechnete. Ausnahme Wohnhaus und Bericht: siehe Zeile „Nebentext“. Die Wechsel (Vermögen negativ, Gewinn negativ, Haus inaktiv) tauschen die Typvariation statt der Farbe. | 02.12.2026 |
| Nebentext | Das Grau 0,75 (Wohnhaus, Bericht; `WohnhausAnzeige.cs` und `BerichtAnzeige.cs` auf `main`) war über der Helligkeit 0,72 und wurde auf dem Pergament zur **Tinte** (0,141 / 0,094 / 0,051); beim Umzug wurde es `tinte_leise` (0,333 / 0,251 / 0,122) und damit heller. Wieder so dunkel wie vorher: neue Typvariationen `TafelNeben` und `TafelNebenGross` im Thema (Farbe wie `tinte`), nur in Wohnhaus und Bericht benutzt. Ebenso bleibt „Räume zum Anbauen (endgültig)“ und die Rückfrage „Endgültig, … Anbauen?“ in Akzentrot, aber nicht fett (`TafelAkzent`) wie auf `main`, nicht in der fetten Schrift von `WohnraumTitel`. `TafelLeise` bleibt für das Verkaufsfenster, dessen Grau 0,72 schon vorher `tinte_leise` wurde (unverändert). | Teamleiter 03.12.2026 (Frage 23) |
| Hilfen | `FensterStil.Text(eltern, text, typ, umbruch, zentriert)` ersetzt `Hauptmenue.Text(…, Größe, Farbe)` für diese Tafeln; `UiHilfe.MitWappen` hat eine Überladung mit Typ. Nicht umgebaut: Farben aus Daten (Punkte der Briefablage nach Meldungsthema) und selbst Gezeichnetes (`Federmarke`, `Punkt`). | 02.12.2026 |

### Alte Tafeln auf das Thema, Gruppe 2: Markt mit Karren, Hafen, Familie (Branch phase5/tafeln-thema-2)

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | `MarktAnzeige` (mit Handelsauftrag und Karrenhandel), `HafenAnzeige` und `FamilienAnzeige` haben keine festen Farben, Schriftgrößen, Abstände und Breiten mehr im Code; Typvariationen `Tafel…` und Maße `markt_…`, `hafen_…`, `familie_…` in `fenster_thema.tres`, Typen aus Gruppe 1 wiederverwendet (Neues siehe `docs/architektur/oberflaeche.md`). Die dunklen Kästen der Tafeln entfallen wie in Gruppe 1; Kacheln und Handelsrahmen bekommen die umgerechnete Pergamentfläche als Typ. | 04.12.2026 |
| Farben und Größen | Wie in Gruppe 1 die wirksamen Werte von vorher: Gold → akzent, Grau 0,72 → leise, Grau 0,75 (Hafen) → Tinte (`TafelNeben`), Grün → gut, Rot → warnung, Hell → Tinte; 12 bis 14 → 15, 16 → 17 (`TafelGruppe`), 18 → 19. Preise, Meldungen, Laderaum, Gewinn und Druck tauschen die Typvariation statt der Farbe. Chronikfarben Blau und Violett als `TafelChronikAmt` und `TafelChronikEntscheidung` (so dunkel gerechnet wie vorher). Knöpfe und Auswahlfelder ohne eigene Größe bleiben unberührt. | 04.12.2026 |
| Stand | Code übersetzt (Kopie ohne Fehler), 2367 Tests grün. Der Klicktest mit Pixelvergleich gegen main steht aus: Der freie Grafikspeicher lag über 3 Stunden bei 1250 MB (Grenze 1500). Vorher-Bilder aus main liegen für 1920×1080 vor, Anleitung zum Wiederholen steht im Bericht. Hafen: Schiffe und Ferne Städte gibt es nur mit `schiffshandel.aktiv` = true (Standard false), für den Test lokal umlegen und nicht einchecken. | 04.12.2026 |
