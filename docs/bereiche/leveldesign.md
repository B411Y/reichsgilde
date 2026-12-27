# Bereich Leveldesign – Offen und Entscheidungen

### Köln und eigene Karten · 14.12.2026

Jeder Baustein `markt` enthält genau einen festen Ziehbrunnen in der Mitte. Drehung und Maßstab folgen dem Platz, auch in eigenen Karten. Keine zweite Belegung in der Karten-JSON. `Stadtskript.Bauen` prüft die Modellzuordnung und weist einen doppelten Eintrag in der Mitte ab. Fehlen Markt und Gewässer zugleich, warnt die Kartenwerkstatt. Ein einzelner Gassenbrunnen ersetzt den Markt für diese Regel nicht.

Köln hat drei Marktbrunnen (Heumarkt, Alter Markt, Neumarkt in Deutz) und vier Gassenbrunnen an Trankgasse, Bayenstraße, Wollgasse und Hoher Straße Nord. 50 m Mindestabstand der Mittelpunkte als Kölner Entwurfswert entsprechen zwei Kettenreichweiten von rund 25 m. Tatsächlich mindestens 50,9 m (seit 27.12.2026; der Brunnen an der Bayenstraße steht seitdem bei x = −20 statt −3,5). Keine zusätzlichen Brunnen am Domplatz. Die Gassenbrunnen vor der Zonenbildung setzen. Die laufende Partie bietet dafür keinen Baubefehl.

Köln nach der Neuerzeugung mit 10.681 Stadtfeldern, 8.657 nach der Pflicht und 8.193 nach der Reserve (seit dem Heumarkt westlich der Rheingasse vom 27.12.2026: 10.602, 8.579 und 8.115). Acht von acht Starthäusern passen. Die Brunnen sind weder Blitzziele noch eigene Verkehrsquellen. Prüfungen in `FesteBrunnenTests`, `BrunnenBlitzTests` und `ZeilenFolgenTests`.

> **Archiv:** Ältere und abgelöste Entscheidungen (bis 24.10.2026) stehen in [archiv/leveldesign.md](archiv/leveldesign.md). Weitere gemergte Abschnitte (bis 16.11.2026) stehen **wörtlich** am Ende des Archivs unter „Entscheidungen (gemergt, verschoben 16.11.2026)“; Verweise in Code und Doku auf Abschnitte dieser Datei gelten auch dort. Zum Arbeiten genügt diese Datei; das Archiv nur bei Bedarf lesen.

**Nur der Leveldesign-Chat schreibt hier.** Ausnahme: Ein anderer Bereich darf unter „Offen“ eine Zeile mit „(von …)“ anhängen, wenn er hier etwas braucht.

So wird eingetragen (damit sich die Chats nie an derselben Stelle treffen):
- **Neue Einträge unten im passenden Abschnitt anhängen.** Keine Nummern – die Reihenfolge ist die Zeit.
- **Entscheidungen** als Unterabschnitt `### Thema (PR #…)` mit einer Tabelle `| Thema | Entscheidung | Datum |`.
- **Erledigtes:** die Zeile aus „Offen“ löschen. Was gemergt wurde, zeigt GitHub (Pull requests → Closed).
- Ältere Entscheidungen bis 16.10.2026 stehen im Archiv `docs/ENTSCHEIDUNGEN.md`.

## Offen

- Klappbrücke Köln: Die Rheinbrücke ist seit dem 15.11.2026 6,4 m breit (lichte Fahrbahn des Modells; die Klappe ist 7 m breit, zwei Pferdekarren brauchen 6,0 m). Breiter als 5 m vor dem Ufer geht nicht: Hofstelle R2 „an der Rheinbrücke“ lässt nur 5,0 m Straße zu (Tabelle „Klappbrücke Köln (Karte)“). Folge: Die Brücke hat im Wasserplan nur 2 m Rampe je Ufer (vorher 10 m westlich, 4 m östlich); wie das Modell der Klappbrücke an den Enden aufsetzt, ist bei Kern und Darstellung zu klären
- (–) Reichskarte zum Wechsel zwischen den Städten (Idee, später)
- Umlandmodelle sind größer als ihre Fläche im Katalog (z. B. Grube 22 × 18 m auf 16 × 14, Wachturm 12 × 12 auf 4 × 4; die Katalogprüfung des Kartenskripts meldet es als Hinweis). Entscheidung des Kerns: Die Fläche bleibt. Folge: Natur und Wege müssen in der Darstellung um das Modell herum frei bleiben, nicht nur um die Fläche; Bauzonen halten 2 m zur Fläche, nicht zum Modell
- Greybox: Vier Wege im Umland laufen über die Fläche eines Umlandbetriebs (Klosterhof-Weg über den Kräutergarten, Bauernhof-Abzweig über den Wachturm, Kräutergarten-Weg und Klosterhof-Abzweig über die Grube am Silberberg) – so zeichnet die Stadtansicht sie seit jeher; die Prüfung meldet es als Hinweis. Vorschlag: mit dem Level-Editor die Wege dort neu führen (Köln-Plan P1, 12.12.2026: nicht angefasst – jeder neue Verlauf ändert die Karrenwege der Greybox und damit die Startfairness; bleibt beim Nutzer in der Kartenwerkstatt)
- Felsberg im Katalog 52 × 38 m, das Modell `berg_grube` nur 45 × 32,5 m; mit dem Rand überdecken die Felsberge der Gruben Eisenbart und Silberberg Bauernhof und Duftgarten (Hinweis der Prüfung). Vorschlag an Kern/Modell: Katalogfläche 46 × 34 m
- Kartenwerkstatt: Das Gassennetz der Werkstatt hängt Markt, Tore, Höfe, Karrenplätze und (seit PR #172) die Gatter der Arbeitsstellen an, aber nicht die Türen von Rathaus, Dom und Häusern (im Spiel schon) – „alles verbunden“ heißt dort also nur: alle Wege und diese Ziele
- Kartenwerkstatt: Das Raster einer Bauzone zeigt jedes Feld, dessen Mitte in der Zone liegt, mit allen vier Kanten – an schrägen Rändern ragt es über die Fläche hinaus (wie im Baumodus des Spiels)
- Kartenwerkstatt: Beim ersten Klicktest der Probepartie (neue Karte, PR #172) meldete Godot einmal beim Laden der Figurenmodelle „Handle is not initialized“ (`GCHandle`, 81-mal); in drei weiteren Probeläufen nicht wieder, in Schritt 4 (PR #174) in drei Probepartien auch nicht – wohl aber 5-mal im ersten Start nach `--headless --import` (Kartenwerkstatt mit der Greybox, `ResourceLoader.Load` in `Stadtansicht.Modell` → `ScriptManagerBridge.SwapGCHandleForType`), im nächsten Start nicht mehr. Hängt also am ersten Start nach dem Import, nicht an der Probepartie. Beobachten
- Kartenwerkstatt: Die Vorschau beim Ziehen einer Mauerecke rechnet die wandernden Tore wie der Kern nach (`ToreNachher`); ändert der Kern die Regel (`AufStrecke`/`AufLinie`), muss die Vorschau mit
- Probestadt: Der Sandfluss schneidet sich im Rand bei (≈ 410 | 195) 1,58 m über den Freibord ein – knapp unter der Hinweisgrenze von 1,6 m; ändert jemand das Gelände dort, kommt der Hinweis „läuft bergauf“
- Köln (PR #213): Weitere Nebengassen, Plätze (Waidmarkt, Domplatz) und Wohnhäuser folgen mit der Verfeinerung in der Kartenwerkstatt; der Kern der Altstadt ist bewusst weit offen (seit den Häuserzeilen, 22.11.2026: 30 % der Frontlänge frei am Partiebeginn)
- Köln (PR #213): Leistung auf der T400 (Hoch, Startblick) 13,7 Bilder/s, GPU 36,8 ms, 3.900 Zeichenaufrufe gegen 17,1 Bilder/s der Greybox – bei Bedarf Wasser und Natur im Rand messen
- (von Kern) Startbelegung Köln (Balancing 3): Zwischen den KI-Häusern entscheiden Volk und Beruf – Zwerg-Schmied Overstolz +21 %, Elb-Tischler Hardevust −23 % gegen das Mittel der KI-Häuser nach 20 Jahren; drei Schmiede (mit dem Spieler) teilen sich den Markt. Ob die Belegung gemischt werden soll (z. B. kein Tischler-Paar, Zwerg nicht als Schmied), entscheidet das Leveldesign mit dem Nutzer (WIRTSCHAFTSMODELL „Balancing 3 (PR folgt)“).
- (von Kern) Köln seit 31.10.2026 (Entscheidung des Nutzers, Branch `phase5/gehtempo`): Alter Markt und Heumarkt an den Enden der Mauer am Rhein, Neumarkt in Deutz, Startgrundstücke an den Straßen auf die Plätze, Duffesbach als Graben vor der Südmauer, Kran und Zoll südlich des Hafens, KI-Umland an Bonner Straße, Mülheimer Weg und Siegburger Straße. Das löst die Zeilen „Gelände und Wasser“, „Wahrzeichen“ und „Umsetzung, selbst getroffen“ von „Köln richtig bauen“ (26.10.2026) in diesem Punkt ab; Einzelheiten in `docs/LEVELDESIGN.md` (Abschnitt Köln) und `docs/bereiche/kern.md` („Märkte an den Enden der Mauer und in Deutz“). Die drei Liegenschaften im Westen stehen seit 12.12.2026 in Deutz (siehe „Köln P1“). Offen dazu: im Standardblick nach Nordosten verdeckt der Dom einen Teil des Alter Markts. (Stand vor der Verlegung: 335, 398 und 436 m Karrenweg zum nächsten Markt, siehe „Köln P1“.) Der Dom steht seit 21.11.2026 mitten in der Altstadt und der Startblick liegt am Heumarkt – ob er den Alter Markt noch verdeckt, klärt das Bildblatt P0.
- (von Kern) Köln seit 1.11.2026 (Wunsch des Nutzers, Branch `phase5/gehtempo`): Heumarkt und Alter Markt eine Hausreihe vom Tor abgerückt (37 \| ±110), dazwischen Häuser an der Rheingasse (am Heumarkt drei Einwohnerplätze, am Alter Markt drei Kulissenhäuser, die auch mit wenigen Rivalen stehen); am Heumarkt der Malzbüchel (neue Hauptstraße von der Severinstraße, an ihm S3), im Norden Trankgasse und Krähenpforte 9 m, Hafen, Kran und Zollstelle 6 m nach Süden. Einzelheiten in `docs/LEVELDESIGN.md` (Abschnitt Köln) und `docs/bereiche/kern.md` („Hausreihe vor dem Tor“). Offen dazu: Zur Stadt hin steht nur eine Reihe (zwei hätten Bayenstraße und Trankgasse weiter verschoben); Deutz ist geprüft und unverändert.
- (von Kern) Höhenkarten (Terrain3D-Übernahme Etappe 2): Das Kartenskript liest r16/raw ein (`hoehenkarte-einlesen`, `docs/leveldesign/kartendatei.md`, „Höhenkarten“, Herkunft nach `tools/Kartenbau/Staedte/HOEHENDATEN.md`). Für Köln mit amtlichem DGM NRW (dl-de/zero-2.0) wäre eine Hilfe im Stadtskript sinnvoll (z. B. `Hoehenkarte(pfad, lage, herkunft)` in `Stadtskript`, Datei außerhalb des Repositorys, SHA-256 im Skript); Vorschlag an infra: die HERKUNFT-Zeile im Kartenskript in der CI prüfen.
- (von Kern, 16.11.2026, „nur noch Bauzonen“ Teil 4) Die Karten sind ohne Plätze, Hofstellen und Startplätze neu geschrieben, die Umbauten `hofstellen-greybox` und `greybox-hofstellen-fair`, `HofstellenAusStart` und `Vorschau.Hofstellen` sind entfernt. Bitte gegenlesen: **Greybox** – der Hof vor der Westmauer ist Vorstadt, die zwei Stadthöfe des Probeplans stehen in K4 (28 | −29 und 29 | −14); dafür sind die zwei Zufahrtsgassen der alten Werkstattplätze in K4 entfernt („Gasse Tischlerei Eichwald“, „Gasse Maurerei Kieselbach“), die zwei in K2 („Gasse Weinmarkt“ mit dem Weinmarktgässchen, „Gasse Gießerei Eisenbart“) stehen noch und führen jetzt ins Leere. **Messstadt** – Kern und Mauerring aus dem Raster, die vier Vorstadt-Zonen bleiben von Hand. **Köln** – das Skript setzt die 32 Plätze weiter als Platzhalter und räumt sie vor der Zonenrechnung ab (`StadtplaetzeRaeumen`); `Koeln.Hofstellen.cs` und `Startgrundstuecke()` heißen noch so. Zwei Pferche über das neue Kartenfeld `thema` der Restflächen (R27, R30).
- (von Kern, 16.11.2026) Die Kartenprüfung kennt die Regeln für Werkstatt- und Wohnhausplätze noch (`werkstattabstand`, `mauer`, Fangpunkt am Hof), obwohl keine Karte sie mehr speichert – sie greifen nur noch im Skript (Platzhalter in Köln) und im Entwurf. Entfernen, sobald das Köln-Skript die Flächen anders freihält.
- (an Darstellung, Häuserzeilen PR 4) Restflächen Köln: Seit die Flächen der alten Plätze und der Ufer Bauzone sind, hat Köln 23 Restflächen und keine Wasserstelle mehr (Themenwürfel: Pferche 3, Heuschober 2, Hof 1, Steinmetzplatz 1, Taubenschlag 1); Gewichte in `restflaechen.json` bei Bedarf anpassen.
- Köln: Am Deutzer Nordtor enden Deutzer Kirchstraße und Mülheimer Weg 5 cm neben der Tormitte (Tor z −46,95, Wege z −47). In der Kartenwerkstatt folgen sie dem Tor darum nicht, wenn man es verschiebt; an allen anderen Toren aller Karten liegen die Wegenden genau in der Mitte. Beim nächsten Neubau der Karte mitnehmen und die Bauzonen vergleichen.
- (Heumarkt, 27.12.2026) Werkstätten nahe am Heumarkt fahren länger als an den beiden anderen Plätzen: Karren müssen durch Salzgasse oder Filzengraben. Die feste Zuordnung der Tests zeigt es: 71 und 110 m bis zum Halt, am Alten Markt und am Neumarkt 20 bis 23 m (`MarktplaetzeTests`). Von der Rheingasse nördlich des Platzes ist für Pferdekarren sogar der Hafen näher. Ob das ausgeglichen werden soll, entscheidet der Nutzer.

## Entscheidungen

### Köln: Bett des Duffesbachs bis zum Rhein (Branch phase5/wasser-empfehlungen, 09.12.2026)

| Thema | Entscheidung | Datum |
|---|---|---|
| Bett | Auf Empfehlung der Darstellung (Nutzer: „W1 bis W5 komplett Empfehlung“) bekommt `tools/Kartenbau/Staedte/Koeln.cs` die Methode `DuffesbachBett`: sechs Ebnungen (Radius 6 m, Zielhöhe 0 bis −0,62 m) entlang der letzten 30 m vor dem Rhein (x 30 bis 54, z etwa 167); der Kern rechnet daraus den Spiegel −0,97 m an der Mündung (Rhein −1,00 m, vorher −0,45 m). `game/karten/koeln.json` und die drei Vorschaubilder sind mit `bauen koeln --ueberschreiben` neu geschrieben. Prüfung weiter 0 Fehler, 3 Hinweise. | 09.12.2026 |

Die Kartenregeln selbst stehen in `docs/LEVELDESIGN.md`.

### Köln wählbar (Nutzer 02.12.2026)

| Thema | Entscheidung |
|---|---|
| Kartenwahl | Köln trägt das Kennzeichen „spielbar“ und einen Kurztext (gesetzt im Kartenskript `Koeln.cs`, `koeln.json` neu erzeugt; sonst unverändert). „Neue Partie → Stadt wählen“ bietet nun Probestadt und Köln an. Standardkarte, Werte und Startaufstellung unverändert. |

### Kleinkram: Deutzer Gärten sichtbar (Sammel-Branch 2.11.2026)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | In der Mauer (Stadtgrund) übermalte der Lehm der Stadt jede gemalte Textur außer Pflaster: `boden.gdshaderinc` übersprang dort alle Texturgewichte (`nur_stadt`). Die Erde der Gärten war also nie zu sehen. | 2.11.2026 |
| Lösung | Shader: Wo Erde, Moos oder Mist gemalt sind, gilt der Stadtgrund nicht (`info.b *= 1 - (Erde + Moos + Mist)`; Wiese und Lehm zählen nicht). Karte: `Koeln.Deutz.cs` malt auf die drei Beete Moos (Stärke 0,85, kleiner als die Erde, damit ein Rand aus Erde bleibt). `koeln.json` und die beiden Vorschau-Bilder neu gebaut (`bauen koeln --ueberschreiben`; geändert nur die Kachel 3/0 und die Beete im SVG). Andere Karten ändern sich nur, wo sie in der Mauer Erde, Moos oder Mist malen (keine). | 2.11.2026 |

### Köln: nur Dom und drei Kirchen (Branch phase5/kirchen-koeln, Prediger und Dom PR 1b; abgelöst am 21.11.2026 durch „Köln: nur der Dom, in der Mitte“)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kirchen | Köln hat nur den Dom, Groß St. Martin, St. Gereon und St. Aposteln. St. Severin und St. Kunibert sind aus dem Kartenskript (`Koeln.cs`) und damit aus `koeln.json` entfernt (Nutzer; Grund: eine Kirche je Glaube und Stadt, PR 1a) | 11.11.2026 |
| Fläche | Die frei gewordene Fläche an der Severinstraße und an der Trankgasse füllt das Bauzonen-Raster (nichts von Hand): 48 statt 46 Bauzonen (Kern 10 statt 8), Stadt-Bauzonen 6.835 statt 6.569 Felder, 69 statt 67 Einwohnerplätze und 15 Kulissenhäuser (84 statt 82 Hausplätze), Restflächen 38 statt 44. Die Höchstzahlen der Häuserreihen blieben unverändert | 11.11.2026 |
| Modelle | Modelle, Katalogeinträge und Katalogbilder von St. Severin und St. Kunibert bleiben (für andere Städte); nur aus der Kölner Karte entfernt. Keine Asset-Datei gelöscht, Protokoll unverändert. Severinstor, Severinstraße, Kunibertstor und Kunibertswall bleiben | 11.11.2026 |
| Hofstellen | Alle 16 Hofstellen (S1–S8, N1–N5, A1, R1, R2) und die Startplätze unverändert; Kartenprüfung 0 Fehler, 4 Hinweise wie vorher | 11.11.2026 |
| Tests | Neue Zahlen in `BauenTests`, `RasterBauzonenTests`, `KartenbauTests` (Kapazität, Prüfsumme), `BuergerDichteTests` (84 Plätze), `RestflaechenfuellungTests` (kein Steinmetzplatz mehr, 0 erlaubt) | 11.11.2026 |
| Blitz | `blitz.hoehen` in `wirtschaft.json` behält die Schlüssel der beiden Kirchen (harmlos, die Modelle bleiben im Katalog); keine Änderung der geschützten Datei | 11.11.2026 |

### Klappbrücke Köln (Karte; Branch phase5/klappbruecke-karte)

> Hinweis: Die genannten Hofstellen (R2, S8) gibt es seit dem 16.11.2026 nicht mehr, siehe „Nur noch Bauzonen, Teil 3“ unten.

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | Karte Köln: Rheinbrücke 6,4 m breit statt 5 m (Nutzer: erst 6,4 m prüfen, 7 m ändert R2 und S8): Der Weg `Rheinbrücke` läuft nur noch von x = 56 bis 124 (vorher 37 bis 126), die Brückenstraße reicht bis 56, die Deutzer Freiheit beginnt bei 124; nur diese drei Wege ändern sich (Wegzahl 36 gleich). Hofstelle R2 und Start-Hofstelle S8 bleiben unverändert (Karrenweg S8 21,2 m, R2 99,1 m), Bauzonen und Restflächen gleich | 15.11.2026 |
| Varianten (probiert, Branch) | Breite für den ganzen Weg (37 bis 126): 5,2 m geht schon nicht (R2: Werkstatt, die obere Kante der Werkstatt liegt 2,81 m von der Wegmitte, nötig Breite/2 + 0,3), also auch nicht 5,6, 6,0, 6,4, 7. 7 m ganz: R2 passt nicht, S8 rückt 2,5 m, 10 Tests schlagen um. Nur auf der Brücke (Brückenstraße bis x, dann breit): 6,4 m ab x = 56 geht, ab 54 nicht (R2), 5,8 m ab 52 oder 54 nicht; Ende bei 126 rückt S8 um 1 m (Karrenweg 20,2 statt 21,1 m, 5 Tests), Ende bei 124 nicht | 15.11.2026 |
| Prüfskript | `dotnet run --project tools/Kartenbau -- bruecke <karte>` (neue Datei `Bruecke.cs`, Test `BrueckenpruefungTests.cs`): Maße der Brücke über das Gewässer der Klappbrücke (`logistik.klappbruecke.gewaesser`), Straßenbreite gegen 6,4 m, Deck über Spiegel, Pfeiler und lichte Weiten gegen 13 m Durchfahrt in der Flussmitte, Wartezonen (gerade Straße 11,5 … 30,2 m beiderseits der Mitte), Karrennetz von Ufer zu Ufer (`Fahrbahn.Bruecke`). Rückgabe 0 bei Wartezonen und Karrenweg in Ordnung; „Maße für die Klappbrücke: nicht erfüllt“ nennt Breite und Durchfahrt, ohne die Rückgabe zu ändern | 15.11.2026 |
| Köln (Befund, 15.11.2026) | Rheinbrücke Steinbrücke, 64,1 m von Ufer zu Ufer, Straße 5,0 m (Haupt) – seit der Änderung 6,4 m (siehe oben). **Wasserspiegel:** die Karte hat ihn (Wasserform, folgt dem Gelände, hier −1,0 m), Deck +1,4 m über der Uferhöhe (0): **Deck 2,4 m über dem Spiegel – genau der Schätzwert des Modells**, nichts neu aufgenommen. Pfeiler bei ±4,7, ±14,2, ±23,6 m von der Flussmitte (x = 90, z = 8), lichte Weiten 7,4 m. **Wartezonen:** gerade (Weg `Rheinbrücke`, ein Stück von 68 m); die 18,7 m liegen beiderseits ganz auf der Brücke (30,2 m von der Mitte, Ufer bei 32 m). **Karren:** Ufer zu Ufer 68 m über die Brücke, erreichbar. Greybox und Probestadt haben keine Brücke über den Rhein | 15.11.2026 |
| Strömungsfeld | Die Karte speichert keins: Die Darstellung rechnet es beim Kartenaufbau aus Mittellinie, Pfeilern (`_wasserPfeiler`) und Kähnen (Entscheidung „Strömungsfeld fürs Wasser“ in `darstellung.md`); eine neue Brücke bringt neue Pfeiler, das Feld braucht keine Neuberechnung an der Karte. Die Karte hat keine Schiffsrouten; die Durchfahrt prüft das Skript an den Pfeilern (jetzt: nein, größte Weite 7,4 m, ohne Rücksicht auf die Höhe des Bogens) | 15.11.2026 |
| Katalog | Kein Katalogbaustein: Brücken stehen in keiner Karte (Baukasten `wasserbau`, das Spiel setzt sie nach dem Wasserplan); das Modell `bruecke/klappbruecke.glb` liegt im Branch `phase5/klappbruecke`. Reihenfolge der PRs: Modell-PR, dann Kern/Darstellung (Pfeiler im Wasserplan, Einbau), dann Karte (Breite, Hofstellen) | 15.11.2026 |
| Datenversion | Nicht berührt (keine Karten- oder Spielstandsdaten geändert) | 15.11.2026 |

### Nur noch Bauzonen, Teil 3: Karten (Branch phase5/nur-bauzonen-karten)

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | Auftrag des Nutzers vom 15./16.11.2026: keine Hofstellen und Startplätze mehr, nur Bauzonen. Dieser Teil stellt die Karten um, so weit der Kern es zulässt: Die Flächen der alten Plätze gehören zur Bauzone; die Einträge der Plätze bleiben, bis der Kern sie nicht mehr braucht (siehe „Offen“) | 16.11.2026 |
| Rasterrechnung und Prüfung (Kern, klein) | `Rasterbauzonen`: Werkstatt- und Wohnhausplätze sind kein Hindernis mehr (wie `Bauwesen.AlterPlatz`); auf und an ihnen (2 m) entsteht keine Restfläche, weil dort in Partien mit festen Plätzen ein Haus steht. `Kartenpruefung`, Regel `zone-gebaeude`: kein Abstand zu diesen Plätzen verlangt | 16.11.2026 |
| Karten | Greybox mit `bauzonen greybox`, Köln und Probestadt mit `bauen` neu gerechnet; nur `bauzonen` und `restflaechen` haben sich geändert. Greybox 16 Zonen (vorher 9), Stadtinneres 3.892 m² (vorher 1.964 m²), 4 Häuser (vorher 3). Köln 50 Zonen (vorher 48), Stadt-Bauzonen 8.495 Felder (vorher 6.835), davon 1.133 unter den alten Plätzen, 31 Restflächen (vorher 38), 8 Häuser. Probestadt 10 Zonen (vorher 11), Kern 6.616 m² (vorher 4.648 m²), 8 Häuser. Messstadt unverändert | 16.11.2026 |
| Prüfskript | `pruefen` berichtet statt der Hofstellen die **Startorte im Stadtinneren**: Häuser (Rechnung des Kerns, `Startortlos.Haeuser(…, nurStadtinneres: true)`), Stellen für Wohnhaus und Werkstatt; unter 8 Häusern ein Hinweis, kein Fehler (die Partie lässt dann weniger KI-Häuser zu). Die Hinweise `startweg` je Hofstelle kommen weiter aus der Kartenprüfung des Kerns | 16.11.2026 |
| Probepartie | „Karte ausprobieren“ beginnt wie eine Partie aus dem Menü mit der Platzwahl: `Kartenentwurf.Ausprobieren(…, startwahl: true)` setzt `Startwahl`, lost die KI-Häuser in die Zonen (keine Plätze der Karte) und begrenzt die KI-Häuser auf das, was in die Zonen passt. Ohne den Schalter (Tests) bleibt die Probe, wie sie war | 16.11.2026 |
| Brückenprüfung | `bruecke` rechnet mit dem Wasserplan des Spiels (`KlappbrueckeSetzen`) und mit 4 m breiten Torhauspfeilern: Köln 13,0 m Durchfahrt, „Maße für die Klappbrücke: erfüllt“ (vorher Fehlalarm) | 16.11.2026 |
| Doku | Abschnitt 9 „Kartendatei“ der `docs/LEVELDESIGN.md` (424 Zeilen: Kartenformat 2, Gebäudekatalog, Kartenwerkstatt, Kartenskript, Greybox-Karte) steht in `docs/leveldesign/kartendatei.md` (Text wörtlich, Überschriften eine Stufe höher); die Verweise in Code und Doku zeigen dorthin, auch `docs/architektur/stadtplan.md` | 16.11.2026 |
| Tests | Neu `NurBauzonenKartenTests` (4). Neue Zahlen in `BauenTests`, `GreyboxTests`, `KartenbauTests` (Kapazität), `RasterBauzonenTests`, `RestflaechenfuellungTests` (Köln: Hof 1, Pferch 0, Wasserstelle 3, Heuschober 2), `StartortlosTests` (Greybox 4); `RasterBauzonenTests` nimmt als Hindernis einen Leerstand statt eines Werkstattplatzes; `BrueckenpruefungTests` prüft die Durchfahrt | 16.11.2026 |
| Datenversion | Nicht berührt; keine Messung | 16.11.2026 |

### Kleinkram Kartenwerkstatt (Branch phase5/editor-kleinkram)

| Thema | Entscheidung | Datum |
|---|---|---|
| Öffnen | Die Kartenliste im Dialog „Karte öffnen“ sitzt in einem Rollbereich (Höhe höchstens 460 px, sonst Fensterhöhe minus 330); Abbrechen bleibt darunter sichtbar | 19.11.2026 |
| Mauer-Baukasten | Die Mauer-Tafel hat die Zeile „Baukasten“ (alle Katalog-Bausteine der Art Mauer, `MauerKatalogSetzen`); mit nur `stadtmauer` ausgegraut, Tooltip erklärt es. Nichts Neues im Katalog erfunden | 19.11.2026 |
| Kennung | Das Feld „Kennung“ der Gebäude (Kern `KennungSetzen`, Doppelte und ungültige Zeichen werden unter dem Raster gemeldet, Tooltip warnt vor Startbelegung und Spielständen) war schon gebaut und ist jetzt im Bild gesehen | 19.11.2026 |
| Speicherort im Export | Mit einem Linux-Export (Klicktest, Greybox) geprüft: „Karte öffnen“ zeigt „Eigene Karten“ (user://karten, hier `…/app_userdata/Reichsgilde/karten/`) und „Karten des Spiels (nur lesen)“; Speichern der Spielkarte legt die Datei im Ordner der eigenen Karten an (die Karten des Spiels bleiben unberührt) und sie erscheint sofort in der Liste | 19.11.2026 |
| Nicht angefasst | Unschärfe, Wolkenschatten und Dunst der Kartenwerkstatt (nur auf Nutzerwunsch); Felspinsel-Reste (Randabstand, Hang-Geist, Messung Zoom 100) brauchen Plan, Bild bzw. Messung und sind nicht klein | 19.11.2026 |

### Köln: nur der Dom, in der Mitte (Branch phase5/koeln-dom-mitte)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kirchen | Köln hat nur noch den Dom (Nutzer). Groß St. Martin, St. Gereon, St. Aposteln sind aus `Koeln.cs` und damit aus `koeln.json` entfernt; die Modelle bleiben im Katalog. Löst „Dom und drei Kirchen“ (11.11.2026) ab | 21.11.2026 |
| Lage | Dom bei 2 \| 28, Drehung 270, 14 × 34 m, im Block zwischen Hohe Straße, Rheingasse, Brückenstraße und Bayenstraße (südlich der Brückenachse; Nutzer: Lage und alter Domplatz bestätigt). Domplatz = ganzer Block (x −31,5 … 34,5, z 10,5 … 44,5), gepflastert, kein Bauland (`LageVon`), vier Domgassen | 21.11.2026 |
| Straßen | Severinstraße endet an der Bayenstraße, ihr Nordstück heißt Marzellenstraße; Krähenpforte entfällt; Engelspforte Hauptstraße bis zum Alten Markt (erschließt den Hof am alten Domstandort 6 \| −112) | 21.11.2026 |
| Bauzonen | Kern 10 Zonen 6668 m² → 11 Zonen 5768 m²; Mauerring 16 Zonen 10556 m² → 17 Zonen 12000 m²; die freien Kirchenflächen und der Hof am alten Dom sind Bauzone. Einwohnerplätze 69 und Kulissenhäuser 15 bleiben (Hammergasse Südseite Höchstzahl 0). Prüfung 0 Fehler, 8 von 8 Häusern, Wegenetz ein zusammenhängender Teil (40 Wege) | 21.11.2026 |
| Fahrzeiten | Heumarkt unverändert; Alter Markt nach Süden und Westen 10–18 m länger (3–6 %) | 21.11.2026 |
| Folgen | `BauenTests` prüft Dom bei 2 \| 28 und keine Pfarrkirche mehr; Glockentest (`KlangGlockenModell`) mit Dom und drei Beispiel-Pfarrkirchen; Kern: keine Regel erwartet mehr als eine Kirche der Karte (im Code nichts gefunden) | 21.11.2026 |

(von Darstellung) Klicktest nötig: Startbild (Punkt 32 \| 91, Zoom 130): Dom 70 m nordnordwestlich, liegen die Türme (58,1 m) im Bild; Domplatz-Pflaster, Schatten der Türme.

(von Sound) Der Glockenklang kennt in Köln nur noch den Dom (`Stadtansicht.Klang.cs` liest die Kirchen aus der Karte, Selbsttest angepasst); Eigenes Geläut je Pfarrkirche ist für Köln gegenstandslos.

### Häuserzeilen: Karten ohne feste Hausplätze (Branch phase5/zeilen-karten-4, Plan 3 PR 4)
| Thema | Entscheidung | Datum |
|---|---|---|
| Inhalt der Karten | Köln, Probestadt, Messstadt und Greybox haben keine Einwohnerplätze, Kulissenhäuser und Leerstände mehr; fest bleiben Märkte, Dom, Rathaus bzw. Kirche, Hafenplatz, Zollstelle, Stapelhaus, Rheinkran und die Umlandbetriebe. Die Flächen sind Bauzone, die Zeilen rechnet der Kern (`Stadtkarte.Fronten`). Köln 55 Bauzonen, 0 Fehler, 122 Abschnitte, 353 Parzellen, 2.196 m, 30,1 % frei; Probestadt 31,1 %, Messstadt 30,4 %, Greybox 30,5 % frei. Deutz liegt innerhalb der Mauer (Zeilen), außerhalb nur einzelne Häuser (Kern). Messstadt ist mit umgestellt (steht im Plan-PR-4, nicht im Auftragstext). | 22.11.2026 |
| Kartenskript | Köln: `Koeln.Hofstellen.cs` entfällt, `Startgrundstuecke`, `Einwohnerplaetze`, `DeutzerHaeuser`, `Reihe`, Leerstände und Ruine fallen weg; Kamera beim Start auf den Heumarkt. Probestadt, Messstadt: die `Haeuserreihe`-Aufrufe entfallen. Greybox: neuer Umbau `greybox-zeilen`. Die Hilfe `Haeuserreihe` bleibt im Stadtskript (Test `ReihenProbe`). | 22.11.2026 |
| Werkzeug | `pruefen`/`bauen` berichten die Fronten je Lage und die Frontplätze für 8 Häuser am Start (Probekonto im höchsten Stand, `Bauwesen.Frontorte`, Kulissen weichen am Start kostenlos); `vorschau --fronten` und `bauen` schreiben `docs/karten/<kennung>-fronten.svg` (`Frontbild.cs`). | 22.11.2026 |
| Kapazität und Los | Empfehlung (a) zu Frage 1 (Teamleiter): PR 4 ohne Kern-Code. `Kapazitaetspruefung` und `Startortlos` bleiben auf dem freien Raster (Zahlen der Karten neu: Köln 8.550 Felder frei nach der Pflicht, 80 %); die Umstellung auf Frontplätze kommt als eigener Kern-Patch. | 22.11.2026 |
| Tests angepasst | BauenTests, RasterBauzonenTests, GreyboxTests, KartenbauTests (Köln 10.670 Felder, Prüfsummen), RestflaechenfuellungTests (Köln 23 und Greybox 3 Restflächen), BauzoneNurTests (größte Zone, in die eine Werkstatt passt), MarktplaetzeTests (Parzelle statt Haus zwischen Platz und Mauer), BuergerDichteTests (mit Zeilen: Köln 214, Greybox 48 Hausplätze), BlitzTests, HafenRuhtTests (neu festgehalten), KiStandortTests, KarrenwegTests (Weg endet am Halt), JahreszeitenTests, KartenwerkstattTests, KartenwerkstattStartTests, WasserTests (feste Startorte), MeldungsordnungTests (5 % statt 2 % Sonstiges). | 22.11.2026 |

### Dome in Karten: Greybox (Paket 3 der Dome, Köln-Plan, PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Auftrag | Nutzer 23.11.2026: Reihenfolge „1 Dom kath. → 2 Dom evang. → 3 Dome in Karten → 4 Kölner Rathaus“; „Flächen vergrößern statt stauchen, außen fest je Karte (Greybox katholisch)“. Im Köln-Plan vom 11.12.2026 ist die Reihenfolge eine **offene Frage an den Nutzer** (F0, „halten oder Rathaus vorziehen“); „Reihenfolge halten“ ist dort nur die Empfehlung, und Paket 3 ist laut Plan nur nötig, wenn F0 so entschieden wird. Gebaut wurde nach der Empfehlung, im Auftrag Köln P1 – keine Nutzerentscheidung; die Bestätigung steht aus (siehe „Offen“). | 12.12.2026 |
| Greybox | Das Gebäude „Dom“ trägt `dom_katholisch` (20 × 38 m) statt `dom`; Mitte −23 \| −16,5, Portal nach Süden, je 1 m Luft zu Marktplatz, Westgasse und Ringgasse (Nord). Umbau `greybox-dom` (`tools/Kartenbau/Umbauten/GreyboxDom.cs`): Baustein tauschen (`Kartenentwurf.BausteinSetzen`, neu im Kern), versetzen, Domgasse nachführen, Bauzonen aus dem Raster neu. Einzelheiten und Zahlen in `docs/leveldesign/kartendatei.md`, „Dome in Karten, Greybox“. | 12.12.2026 |
| Folgen | Kern 620 statt 709 Felder, 94 statt 96 Parzellen, Startorte weiter 4 von 8; die Zonen im Kern zählen neu (Stadthöfe des Probeplans in K3). Die Greybox hat kein L-Eckhaus mehr (Köln, Probestadt, Messstadt weiter) – Nebenwirkung, nicht entschieden (siehe „Offen“). Prüfung 0 Fehler, 10 Hinweise wie vorher. | 12.12.2026 |
| Daten (Kern) | `blitz.hoehen` und `blitz.stadtbau` kennen `dom_katholisch` und `dom_evangelisch` (55 m, Art Dom, Reparatur 400–1.000 wie `dom`), Datenversion 106 → 107 – sonst wäre der Dom der Greybox für den Blitz ein Haus von 10 m ohne Dombrand. Geschützte Datei, als Kern-Teil dieses Auftrags geändert (`docs/bereiche/kern.md`). | 12.12.2026 |
| Darstellung (klein) | `--neuerdom` setzt den genannten Neubau jetzt auch an die Stelle eines Neubau-Doms der Karte (sonst ließe sich der evangelische nirgends mehr ansehen); `Vorladen.cs` fordert `dom_katholisch` und `dom_katholisch_innen` an. | 12.12.2026 |
| Messung | Gemessen auf main 32cde090 + Zweig, `messen bericht 20 30 --teile=3,5 --karte=greybox --fairness=greybox`, alte gegen neue Karte: Startweg 57,4 → 58,0 m, Spieler mit einem Betrieb 27.564 → 27.140 Gulden, KI ÷ Bezug (Median) 0,86 → 0,89, „Schwer“ 0,93 → 0,95, kein Bankrott (WIRTSCHAFTSMODELL „Köln-Plan P1“). | 12.12.2026 |
| Tests | Neu `GreyboxDomTests`, `BausteinTauschTests`. Angepasst mit Grund: `HafenRuhtTests` (Sollwerte neu), `BuergerDichteTests` (39 statt 37 bebaute Plätze), `FuellhausplanTests` (für die Greybox kein L-Eckhaus mehr verlangt, keine Zahl festgeschrieben), `GreyboxTests` (K3), `KartenbauTests` (Plätze der Kapazität), `KartenwerkstattStartTests` (Katalog des Doms), Datenversion 107 in den Datentests. | 12.12.2026 |
| Offen | Probestadt und Messstadt evangelisch und das L-Eckhaus der Greybox sind entschieden (siehe „Köln P1“); F0 ist entschieden (siehe „Köln P1“). | 12.12.2026 |

### Köln P1 (Dom quer, Liegenschaften nach Deutz; PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| K1 Dom in Probestadt und Messstadt | Nutzer („alle Empfehlungen“): Variante A. Beide Karten tragen statt der Kirche den evangelischen Neubau-Dom `dom_evangelisch` (20 × 38 m), **quer** südlich des Markts: Mitte 0 \| 26, Drehung 270 (Portal nach Westen), Fläche x −19 … 19, z 16 … 36; Kennung und Name „Dom“. Stadtgröße, Ringstraße und Messgrundlage bleiben. Skripte `Probestadt.cs`, `Messstadt.cs`, Karten neu gebaut, Prüfung 0 Fehler (Messstadt 4 Hinweise wie vorher). | 12.12.2026 |
| K2 Liegenschaften nach Deutz | Nutzer: Empfehlung. Kräutergarten am Bach (vorher 335 m Karrenweg zum Markt), Steinbruch am Felsenhang (398 m) und Holzschlag im Eichenforst (436 m) stehen in `Koeln.Spiel.cs` an der Bensberger Straße (60 m, links), der Siegburger Straße (105 m, links) und dem Mülheimer Weg (60 m, links); Weg zum Neumarkt in Deutz je etwa 105 bis 140 m (aus den Straßenlängen geschätzt), alle unter der Höchstdauer des Pferdekarrens (191 m). Namen bleiben (Verbindung zu `wirtschaft.json`, nicht angefasst). Die Namen („am Bach“, „im Eichenforst“, „am Felsenhang“) passen an den neuen Stellen nur lose; ein Umbenennen wäre eine Sache des Kerns. | 12.12.2026 |
| K3 L-Eckhaus der Greybox | Nutzer: hinnehmen. Die Greybox hat seit dem Neubau-Dom kein L-Eckhaus mehr (Köln, Probestadt, Messstadt weiter); keine Änderung. `FuellhausplanTests` verlangt für die Greybox keins. | 12.12.2026 |
| Messung | `messen bericht 20 30 --teile=3,5 --karte=koeln --fairness=koeln` (90 Partien, 0 Fehler), vorher PC-Messung auf main 32cde090, nachher auf dem Zweig nach Einmergen von main bf3c5a0f (Datenversion 107; Möbel und Wasser kommen hinzu): KI ÷ Bezug (Median) 0,92 → 0,90, davongezogen 46 → 42 von 210, abgeschlagen 52 → 48, Bankrott 0 → 0, erloschen 1 → 1; Spieler mit einem Betrieb 27.746 → 26.416 Gulden, KI-Häuser Ø 51.764 → 52.961. `messen karren koeln` unverändert (die drei Liegenschaften gehören keinem KI-Haus; ihre Länge ist nicht Teil dieser Messung). Daten in `docs/messungen/`. | 12.12.2026 |
| Tests | Alle 2.419 grün. Angepasst mit Grund: `KiUmlandTests` (zwei Tests: Köln hat keine Liegenschaft mehr an der Höchstdauer, sie prüfen jetzt „nah und fast voll weggebracht“, der Fall „Höchstdauer“ ist ohne weitere Karte nicht mehr abgedeckt), `KiStandortTests` (Messstadt: der Luftlinien-erste Ort ist seit dem Dom nicht mehr weit, die Prüfung „nie langsamer als der erste“ bleibt), `KartenbauTests` (Prüfsummen Probestadt 99 statt 100 Plätze, Messstadt), `BausteinTauschTests` (tauscht den Dom statt der Kirche). | 12.12.2026 |
| F0 Reihenfolge | Nutzer 11.12.2026 („Alle Empfehlung“): Reihenfolge vom 23.11. halten – erst Dome in Karten, dann das Kölner Rathaus. Paket 3 ist damit bestätigt. | 11.12.2026 |
| Offen | Die Namen der drei verlegten Liegenschaften; ein Test für eine Liegenschaft an der Höchstdauer (spiel-ki). | 12.12.2026 |

### Marktbrunnen und stehende Gewässer (KS-1, PR #645)

| Thema | Entscheidung | Datum |
|---|---|---|
| Kartenwerkstatt | Schon ein See oder Teich genügt wie ein Fluss oder Bach für die Wasserprüfung. Ein einzelner Gassenbrunnen ersetzt den Markt weiterhin nicht. | 15.12.2026 |

### Eingänge an der Straße

| Thema | Entscheidung | Datum |
|---|---|---|
| Domweg | In Probe- und Messstadt bleibt der evangelische Dom quer mit Portal nach Westen. Der zwei Meter breite gepflasterte Fußweg verbindet den Eingang mit der Ringstraße. Das Raster teilt die südliche Bauzone am Weg. Köln und Greybox behalten ihre Kartendaten. | 15.12.2026 |
| Kontrolle | Für jede mitgelieferte Stadt prüft `HauslageTests` die Baugruppen einschließlich Dach und die Straßenfront in der Partie und der Kartenansicht ohne Startgrundstücke. | 15.12.2026 |

### Köln: freie Stadttore (Branch `leveldesign/koeln-tore`)

| Thema | Entscheidung | Datum |
|---|---|---|
| Befund | Eigelstein-, Ehren-, Hahnen-, Weyer- und Severinstor standen auf einer Ecke des Mauerhalbkreises. Der `Mauerplan` kürzt dort nur eine der beiden Strecken; das erste Mauerstück der anderen stand in der Durchfahrt (Eigelsteintor: −24,2 \| −142,0). Wagen und Passanten liefen hindurch, der Eimerkette war die Mitte des Tores versperrt. Kunibert- und Bayentor, Deutz, Greybox, Probestadt und Messstadt haben den Fehler nicht. | 25.12.2026 |
| Abhilfe | `Koeln.TorstreckenAnlegen`: statt der Ecke im Tor zwei Ecken, 7,6 m links und rechts davon, quer zum Halbmesser. Tor und Straßen bleiben genau an ihrem Ort, die Mauer rückt nur neben den Toren, höchstens 0,4 m nach außen (am Eigelsteintor 0,8 m). Der Schritt läuft nach den Bauzonen. In `koeln.json` ist nur die Linie der Mauer anders (33 → 38 Punkte), daraus werden 106 statt 114 Mauerstücke. | 25.12.2026 |
| Eigelsteintor | Es behält seine Richtung, die Flucht der Mauer zum Rhein hin (15° statt 18° quer zum Halbmesser; die anderen vier drehen sich um 3° und zeigen genau in ihre Straße auf der Stadtseite). Grund ist die Gießerei an der Neusser Straße gleich vor dem Tor: Quer zum Halbmesser fährt der Große Pferdekarren vom Hof 0,29 m in die Ecke der Werkstatt, so 0,09 m (Grenze 0,15 m, `KarrenTorTests`; von 14,0° bis 15,5° gleich). Auch wer durchfährt, streift die Torseite weniger (0,64 statt 0,93 m). Die beiden Karrentests lesen Tor und Mauer jetzt aus der Karte. | 25.12.2026 |
| Hang | Eigelstein- und Severinstor stehen am Hang. Die Torburg steht waagrecht, auf der Talseite hängt ihr Mauerstumpf 0,3 m über dem Boden (am Eigelsteintor schon immer zu sehen, am Severinstor bisher vom durchlaufenden Mauerstück verdeckt). Dort liegt die Ecke darum 3,8 m neben der Tormitte: Die Mauer läuft bis in den Torbau und schließt den Spalt an beiden Toren. | 25.12.2026 |
| Unverändert | 55 Bauzonen (10.681 Felder), 23 Restflächen, 351 Parzellen, 40 Wege, Karrennetz, die Wege aller 32 Gebäude zu den drei Märkten, Natur und Brücken: gezählt und Zeile für Zeile verglichen. Zwei Partien über vier Jahre (Startwerte 1400 und 1405) laufen auf alter und neuer Mauerlinie gleich. Der Boden unter der Mauer wird eingeebnet, darum liegt er neben Eigelstein- und Severinstor an einzelnen Stellen bis 12 cm tiefer, in den Tormitten gleich. | 25.12.2026 |
| Verworfen | Alle Ecken um 3° verschieben (3°, 9°, 15° …). Gebaut und gemessen: Die Tore rücken 0,2 m von den Wegenden weg, dann folgt in der Kartenwerkstatt kein Weg mehr seinem Tor; sechs Bauzonen ändern sich; am Ehren- und Weyertor bleiben Fugen bis 27 cm zwischen Torburg und Mauer (jetzt 2 cm). Weil die Mauerstücke hohl sind, schaut man schon durch eine Fuge von 11 cm hindurch. | 25.12.2026 |
| Prüfung | `TordurchfahrtTests`: Auf jeder Karte steht in keinem Tor ein Mauerstück oder Turm, neben jedem Tor geht die Mauer weiter, auch am Boden; keine Ausnahmen. Regel in `docs/LEVELDESIGN.md` §5. | 25.12.2026 |

### Köln: Heumarkt westlich der Rheingasse (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Lage (HM-10) | Nutzer: Lösung 1. Die Platzmitte liegt bei 16 \| 97,5 (vorher 39 \| 103,5 am Ufer), das Pflaster reicht von x −2 bis 34 und von z 78,5 bis 116,5. Die Rheingasse läuft östlich daran vorbei bis zum Bayentor durch. Der Rhein bleibt, wie er ist. | 27.12.2026 |
| Zufahrten (HM-12) | Karren kommen durch die Salzgasse (von der Bayenstraße) und den Filzengraben (vom Kartäuserwall). Beide laufen gerade auf die Platzmitte zu, darum genügen die Vorgaben der Vorlage; eigene Schwenks, Stellplätze und Hofbahnen braucht Köln nicht mehr. Der Malzbüchel ist eine Gasse für Fußgänger; drei Meter Gasse (Malzbüchel Ost) verbinden die Rheingasse mit dem Pflaster, sonst gingen Fußgänger und Streife außen herum. | 27.12.2026 |
| Bauplätze am Rhein | Zwischen Rheingasse und Ufer liegen gewöhnliche Bauzonen (x 40 … 56) nach den üblichen Regeln, ohne Sonderregel. Die Stadt hat damit 10.602 Stadtfelder (vorher 10.494), 341 Parzellen und Platz für acht von acht Starthäusern. | 27.12.2026 |
| Mauer (HM-11) | Beide Mauerenden am Rhein reichen bis x = 57 statt 50, damit auch die neuen Bauplätze hinter der Mauer liegen. Im Norden entsteht so auch hinter dem Kunibertstor und südlich des Alten Markts etwas Bauland bis x = 56; der Streifen direkt hinter dem Alten Markt bleibt frei, dort schwenken die Handkarren auf ihre Stellplätze. | 27.12.2026 |
| Kein Bauland an den Trichtern | Je 12 m vor der Nord- und Südkante bleiben 7,5 m links und rechts der Straßenmitte frei (`Koeln.Zonen.cs`): Dort weiten sich die Straßen und halten die Handkarren. Mit 8 m stand eine Hauswand näher als 0,50 m an der Fahrbahn. | 27.12.2026 |
| Kartäuserwall | 5 m breit statt 4 m: Auf ihm begegnen sich jetzt Pferdewagen auf dem Weg zum Filzengraben. | 27.12.2026 |
| Brunnen Bayenstraße | Der Gassenbrunnen rückte von x = −3,5 nach −20: Der Marktbrunnen des Heumarkts wäre sonst nur 41 m entfernt (Regel: mindestens 50 m). | 27.12.2026 |
| Prüfkarte | Die alten Straßen mit Schwenks, Seitenstraßen und Hofbahnen stehen nur noch in `Kartenvorlagen/ringplatz-drei-strassen.json` für die Tests (`Ringpruefkarte`): Der Kern kann sie weiter, und die Kontrolltabellen sind für sie gerechnet. Köln selbst prüft `HeumarktLageTests`. | 27.12.2026 |
