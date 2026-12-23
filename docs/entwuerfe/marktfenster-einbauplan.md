# Einbauplan: neues Marktfenster „Verkaufstisch“

## Zusammenfassung

- **Empfehlung:** Das neue Fenster entsteht als eigene Datei neben dem alten. Ein Startschalter wählt, welches aufgeht. So bleibt das Spiel jederzeit spielbar.
- **Umfang:** 14 Schritte, zusammen etwa 12 Stunden Arbeitszeit der Agenten (geschätzt), dazu die Texturen und Warenbilder der Bild-KI und deine Abnahmen.
- **Reihenfolge:** erst die zwei offenen Behebungen des Teams nach `main`, dann Bausteine, dann Liste, dann Handel, zuletzt umschalten.
- **Wertigkeit:** lässt sich ohne neues Datenfeld aus den Werkstätten ablesen: 14 schlicht, 21 gut, 14 edel, 14 kostbar, zusammen 63. Spielstand und Mehrspieler bleiben unberührt.
- **Ohne Platz im Entwurf** sind 14 vorhandene Funktionen, vor allem: mehrere Karren, Karren am Hafen, „alles verkaufen“, Marktmeister-Vorschau, Ernte und Lagen, Warengruppen, Festhalten und der Handelsauftrag alter Spielstände. Jede hat unten einen Vorschlag.
- **Sonderaufträge und eine Wegekarte** gibt es im Spiel nicht; es geht also nichts verloren.
- **Größtes Risiko:** Das Fenster baut sich unter der Maus oder beim Tippen neu auf. Gegenmittel: Es wird einmal gebaut, danach wechseln nur Zahlen.
- **Zweites Risiko:** Bei großer Oberfläche (150 bis 200 %) bleiben nur 142 bis 362 Einheiten Höhe. Dafür braucht es eine enge Fassung.
- **Nebenbei gefunden:** zwei Fehler in Texten des heutigen Fensters (Abschnitt 1.4).
- **Offen:** 8 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Dateien ohne Ordner liegen in `game/scripts/`. Kern-Dateien liegen in `src/Reichsgilde.Core/`.

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (gelesen oder gezählt). **[geschätzt]** und **[vermutet]** stehen an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen; die Entwurfsbilder lagen mir nicht vor, nur ihre Beschreibung. Maße des neuen Fensters sind darum Vorschläge.

---

## 1. Was das Fenster heute kann und wohin es kommt

Kürzel: **MA** = `MarktAnzeige.cs`, **MK** = `MarktAnzeige.Karren.cs`.

Wichtig vorweg: Das Fenster hat heute **zwei Betriebsarten** (MA:120-124).

- **Selbst fahren:** neue Partien immer (`Hauptmenue.cs:604`). Gehandelt wird mit einem Karren, der am Markt steht. Nur das zeigt der Entwurf.
- **Karren fahren von selbst:** alte Spielstände ohne den Vermerk (`Speichern/Speicherstand.cs:139`, `Wirtschaft/Stadtwirtschaft.cs:1411`), der Entwicklerhaken (`EntwicklerAnzeige.cs:249`) und `--karrenselbst=0` (`Hauptszene.cs:1125`). Dort gibt es den Handelsauftrag.

### 1.1 Funktionen mit Platz im Entwurf

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Öffnen allgemein, mit Betrieb, mit bestimmtem Karren | MA:72, MA:75, MK:29 | gleiche drei Aufrufe, damit alle Öffner weiter gehen |
| Öffner: Klick auf den Marktplatz, Taste M, Karrentafel, Transportmenü, Kurzübersicht, Hafentafel, Ratskammer, Werkstatt, Startoption | `Hauptszene.cs:489`, `:1491-1494`, `:514`, `:521`, `:550`, `:560`, `:372`, `:919`, `:673` | unverändert |
| Öffner in der Lade: „Markt öffnen“, „Handel am Markt“ | `Hauptszene.Faecher.cs:224`, `:285` | unverändert |
| Titel „Marktplatz“ | MA:112 | Kopfzeile, Titel „Markt“ |
| Schließen: Knopf unten, ✕, Esc, X | MA:59, MA:62, `Hauptszene.cs:1432`, `:1475-1478` | Steinknopf ✕ in der Kopfzeile; der Knopf unten entfällt |
| Erklärung der Preise und Farben (drei Sätze) | MA:113-115 | Steinknopf „?“ (Tooltip, Klick öffnet das Lexikon) |
| Alle Waren mit Bild, Name, Preis | MA:142-173 | Warenliste links |
| Preisrichtung ▲ ▼ mit Farbe ab 3 % Abweichung | MA:27, MA:206-213 | Spalte Marktlage; die Prozentzahl steht heute nur im Tooltip (MA:223-224) |
| Lagerbestand, Summe aller eigenen Betriebe | MA:202, MA:214-216 | Spalte Lager und Plakette Lager |
| Ware anklicken und markieren | MA:167-171, MA:402-408 | gewählte Zeile, rötlich mit rotem Strich |
| Karren am Markt: Ladung | MK:35-38, MK:105-109 | Bild des Karrens mit Ladebalken, Plakette Karren |
| Belegte Ladeflächen | MK:88-89 | Ladebalken; Zahlen im Tooltip |
| Kasse | MK:89 | Kopfzeile |
| Verkaufen mit Menge | MK:98-101, MK:111-115 | Mengenfeld und Knopf „Verkaufen“ |
| Kaufen mit Menge, Ware aus einer Liste | MK:125-140 | Ware aus der Warenliste, Knopf „Kaufen“ |
| Geschätzte Summe Kauf | MK:140 | unter „Kaufen“ |
| Geschätzte Summe Verkauf, nur im Tooltip | MK:114 | unter „Verkaufen“ |
| Sperrgrund am Knopf (nur Tooltip) | MK:154-155 | kurze Warnung am Knopf, ganzer Satz im Tooltip |
| Hinweis „Kein Karren am Markt oder Hafen“ | MK:73-74 | Pergamentstreifen mit Siegel, „Karren schicken“ und „?“ |
| Preise und Bestand zweimal je Sekunde | MA:182-189 | bleibt so |
| Getippte Zahl gilt beim Klick auf den Knopf | `Zahlfeld.cs:16-23` | bleibt, im Mengenfeld |

**„Karren schicken“** öffnet das vorhandene Transportmenü mit dem Ziel Markt. Beide Teile gibt es schon: den Weg dorthin (`Hauptszene.cs:515-516`) und die Vorgabe des Ziels (`KarrenFahrtAnzeige.cs:41`, leer = Markt). Das Menü zeigt ohnehin alle Karren des Hauses (`KarrenFahrtAnzeige.cs:59-60`). Neu ist nur ein Ereignis `KarrenFahrtGewuenscht` am Marktfenster.

### 1.2 Funktionen ohne Platz im Entwurf

| Nr. | Funktion heute | Fundstelle | Vorschlag |
|---|---|---|---|
| 1 | **Mehrere Karren am Markt**, Auswahl mit Heimatbetrieb | MK:82-87 | Über dem Karrenbild „◀ Name ▶“, nur ab zwei Karren sichtbar. Der Heimatbetrieb steht im Tooltip. Keine Aufklappliste, denn die ist im Klicktest nicht zu sehen (`docs/bereiche/oberflaeche.md:19`). |
| 2 | **Karren am Hafen** handelt mit demselben Markt, Ausfuhrware bringt 3 % mehr | MK:84, `Wirtschaft/Stadtwirtschaft.Erloes.cs:44-45` | Zählt als „am Markt“, der Streifen erscheint dann nicht. Kleines Ankerzeichen am Karren, Tooltip „Am Hafen: Ausfuhrware +3 %“. |
| 3 | **„alles“ verkaufen** mit einem Klick | MK:116-117 | Kleiner Knopf „alles“ neben dem „+“ (Frage 7). |
| 4 | **Ladung mit mehreren Waren** als Tabelle | MK:102-118 | Der Ladebalken zeigt je Ladefläche ein Feld mit kleinem Warenbild. Ein Klick wählt die Ware in der Liste. |
| 5 | **Zwei getrennte Mengen** für Verkauf und Kauf | MK:24-25 | Ein gemeinsames Feld wie im Entwurf. Ist weniger geladen, wird wie heute nur das Geladene verkauft (MK:111); die Summe rechnet damit. |
| 6 | **Öffnungszeit 8 bis 20 Uhr und Steuersatz** | MK:90-91 | Zu: Uhrzeit in Warnfarbe, am Knopf „Markt zu bis 8 Uhr“. Steuer im Tooltip der Summe. |
| 7 | **Ergebnis des Handels** als Meldungszeile | MK:49, MK:163-164 | Ein Platz unter den Knöpfen zeigt entweder Warnung oder letzte Meldung. Ins Protokoll geht sie weiter (MK:165, `Hauptszene.cs:555`). |
| 8 | **Marktmeister:** acht größte Preisänderungen der nächsten Stunde, eigener Steuersatz, Zeile je Ware | MA:277-299, MA:238-239 | Zeichen in der Kopfzeile, nur mit Amt; der Tooltip nennt die acht Waren. Dazu je Ware eine Zeile im Tooltip. |
| 9 | **Ernte und Lagen** (Grube, Wald …) über den Waren | MA:117, MA:253-264 | Ein Ährenzeichen in der Kopfzeile mit Tooltip. Die betroffene Ware behält ihre Zeile im Tooltip (MA:234-235). |
| 10 | **Warengruppen** als Überschriften, sortiert nach Beruf, Stufe, Grundpreis | MA:83-89, MA:128-138 | Schmale Zwischenzeilen in der Liste (Rohstoffe, Zwischenwaren, Fertigwaren); Reihenfolge bleibt (Frage 6). |
| 11 | **Festhalten** (Nadel), damit das Fenster neben anderen offen bleibt | MA:62, `Fensterrahmen.cs:226-237` | Dritter kleiner Steinknopf links vom „?“ (Frage 1). |
| 12 | **Handelsauftrag** für Karren, die von selbst fahren: Betrieb, Karren, Liste, losschicken, vormerken, Vormerkung verwerfen, letzter Handel, Ankunftszeit | MA:322-384, MA:449-493 | Bleibt im alten Fenster. Nur Partien mit selbst fahrenden Karren öffnen es weiter (Frage 4). |
| 13 | **Ware zurückhalten** (Karren verkauft sie nicht von selbst) | MA:362-367 | Gehört zu Nr. 12. Der Haken steht zusätzlich in der Lagertafel (`LagerAnzeige.cs:52`). |
| 14 | **Tooltip-Zeilen, die der Entwurf nicht nennt:** Grundpreis, Anteil der Händler an der Nachfrage, Warenkorb der Einwohner, Verkäufe der Häuser im letzten Jahr, Gewinn je Arbeitsminute, Ausschankpreis, Ernte, Lagen | MA:223-235 | Unter eine dünne Linie ans Ende des Tooltips, nur Zeilen mit Inhalt. Nichts fällt weg. |

### 1.3 Genannt, aber heute nicht im Marktfenster

| Genannt | Befund |
|---|---|
| Sonderaufträge | In Code, Daten und Doku von `main` nicht vorhanden (Suche nach „Sonderauftrag“, „Lieferauftrag“, „Großauftrag“, „Bestellung“ ohne Treffer). Kein Platz vorgesehen. |
| Wegekarte | Nicht vorhanden. Wege zeigt `FahrwegAnzeige.cs` in der Stadt, nicht hier. |
| Automatischer Verkauf | Kein eigener Knopf. Er ist die zweite Betriebsart, siehe Nr. 12 und 13. |
| Mehrere Betriebe | Nur beim Handelsauftrag wählbar (MA:341-345). Beim Selbstfahren steckt der Betrieb im Karren (MK:84). |
| Mehrere Marktplätze (Köln) | Ein Markt mit gemeinsamen Preisen; das Fenster gilt für alle (`docs/bereiche/oberflaeche.md:29`). |

### 1.4 Beim Lesen gefundene Fehler (nicht behoben)

1. **Falscher Satz beim Kauf.** MK:138 sagt „jedes Stück hebt den Preis“. Der Kern rechnet beim Selbstfahren Preis × Stück und ändert den Markt nicht (`Wirtschaft/Markt.cs:151-156`, `Wirtschaft/Karren.Selbst.cs:77-93`). Das neue Fenster lässt den Satz weg.
2. **Erlös am falschen Ort geschätzt.** MK:114 nutzt `KarrenErloes`. Für einen stehenden Karren fragt das, ob er jetzt zum Hafen **aufbräche** (`Wirtschaft/Stadtwirtschaft.Erloes.cs:26-30`). Abgerechnet wird nach dem Ort, an dem er **steht** (`:44-45`). Die Schätzung kann also um den Hafen-Aufschlag von 3 % abweichen. Das neue Fenster nimmt `KarrenHandelBarerloes` (`:51-56`): dieselbe Rechnung wie die Abrechnung, nach Steuer.
3. Schon bekannt: Der Tooltip zeigt die Nachfrage aus den Daten statt der heutigen (MA:225, `docs/bereiche/oberflaeche.md:21`). Das neue Fenster nimmt `Marktstand.Nachfrage` (`Wirtschaft/Markt.cs:106`).

---

## 2. Bausteine für alle Fenster

Das zentrale Theme der Fenster ist `game/scenes/fenster_thema.tres`, der Zugang im Code `FensterStil.cs`. Regel für alles Neue: Der Code nennt nur **Namen** von Typen, Maßen und Farben. Werte stehen nur im Theme. Bildschirmgrößen und Farben im Code gibt es nicht.

| Baustein | Stand | Was zu tun ist | Name und Ort |
|---|---|---|---|
| **Fensterrahmen** | `Fensterkleid.cs` zeichnet Stein, Grund und Kopf (`:128-154`); `Fensterrahmen.cs` macht Schließen, Ziehen, Esc | **erweitern:** Die Namen „FensterStoff“, „FensterKopf“ und „FensterTafelKopf“ stehen fest im Code (`Fensterkleid.cs:46`, `:87`, `:135-153`). Eine Eigenschaft `Variante` wählt stattdessen einen anderen Satz. Dazu ein Platz `KopfInhalt` für Uhrzeit, Kasse und Zeichen. Andere Fenster bleiben unverändert. | Typen `TischStoff`, `TischKopf`, `TischTafelKopf` im Fenster-Theme |
| **Steinknöpfe** (?, ✕, Nadel) | `Kreuz.Knopf` zeichnet rote Kreise (`Fensterrahmen.cs:431-471`) | **erweitern:** neue Art `Frage`; hat das Theme ein Bild `stein`, wird es statt des Kreises gezeichnet | Typ `TischKreuz` |
| **Pergament** und **Holzvertiefung** | `LadeFlaeche` in `LadeFlaeche.cs:13-39` kachelt den Grund und zeichnet neun Felder | **erweitern:** Maß `grund_einzug`, damit der Grund nicht unter durchsichtigen, eingerollten Ecken hervorschaut; heute füllt er die ganze Fläche (`:29-30`). Pergament braucht den Merker `rg_stoff` = `pergament`, sonst bleibt die Schrift hell (`FensterStil.cs:18-19`, `:103-112`). | Typen `BlattPergament`, `BlattStreifen`, `MuldeHolz` |
| **Warenbild mit Rahmen** | `WarenIcons.Bild` liefert nur das Bild (`WarenIcons.cs:31-53`) | **neu:** `Warenbild.cs`: Bild, Stahlrahmen getönt nach Wertigkeit, gemalter Schatten, auf Wunsch Punkte | Typ `Warenbild`, Farben `wertigkeit_0` bis `wertigkeit_3`, Maße `rahmen`, `punkt` |
| **Knöpfe** | Theme-Typ `Button` mit `StyleBoxTexture`; `LadeFach` zeichnet einen Knopf aus gekacheltem Holz (`LadeFlaeche.cs:48-85`), setzt aber Typ und Fokus fest (`:52-53`) | **neu, klein:** `StoffKnopf.cs` nach dem Muster von `LadeFach`; Zeigen, Drücken, Fokus und Sperre nur als Farbe | Typen `KnopfGross`, `KnopfKlein` |
| **Plakette** | nicht vorhanden | **neu:** eine `LadeFlaeche` mit Zeichen und Zahl, gebaut über `FensterStil.Plakette(…)` | Typen `Plakette`, `PlaketteText` |
| **Tooltip** | `Tooltips.cs`, Aussehen in `tooltip_thema.tres`; Text ohne Aufbau, eine Kantenfarbe für alle (`Tooltips.cs:367-377`) | **erweitern:** zwei Merker am Steuerelement: Titelzeile und Kantenfarbe. Ohne Merker bleibt alles wie heute. Beim Auffrischen (`:227-228`) auch Titel und Kante nachziehen. Festheften, Füllkreis, Verweise und `TooltipLage.cs` bleiben. | `schleier`, neu `trennlinie`; die Kantenfarbe kommt vom Typ `Warenbild`, damit sie nur an einer Stelle steht |
| **Zahlfeld** | `Zahlfeld.cs` | **neu darüber:** `Mengenfeld.cs` = „−“, `Zahlfeld`, „+“, „alles“. Das `Zahlfeld` selbst bleibt, es wird an vielen Stellen genutzt. Seine eigenen Pfeile blendet das Theme aus **[vermutet: über leere Bilder des Typs `SpinBox`]**. | Typ `Mengenfeld` |

**Tooltip-Werte aus dem Entwurf:** `rgba(14,11,9)` mit 90 % sind im Theme `Color(0.055, 0.043, 0.035, 0.9)`. Heute steht dort `Color(0.102, 0.086, 0.07, 0.97)` mit goldenem Rand. Ob das für alle Tooltips gelten soll, ist Frage 5.

**Reihenfolge im Tooltip:** Name und Wertigkeit · Preis mit Marktlage · Kauf · Verkauf · Lager · Karren · Nachfrage im Jahr · Zutaten · Werkstatt und Stufe · Linie · Zusatzzeilen aus 1.2, Nr. 14. Kauf und Verkauf je Stück gelten für den gewählten Karren; ohne Karren am Markt entfallen beide Zeilen und die Zeile Karren.

**Stilregel:** „Kein Metallrahmen“ gilt für Fenster. Der dünne Stahlrahmen am Warenbild ist deine Wahl im Entwurf und die einzige Ausnahme. Das sollte beim Einbau in `docs/bereiche/oberflaeche.md` stehen, damit es später niemand für einen Fehler hält.

---

## 3. Texturen

### 3.1 Was `StyleBoxTexture` nicht kann

| Grenze | Folge |
|---|---|
| Der Rand wird so breit gezeichnet, wie er in der Textur Pixel hat. Eine doppelt so feine Textur ist nicht möglich. | Bei 200 % Oberfläche wird der Rand unscharf. Genau darum gibt es den eigenen Zeichner (`LadeFlaeche.cs:5-12`). |
| Je Richtung gibt es **einen** Modus: dehnen, kacheln oder „kacheln, passend gestreckt“. Er gilt für Kanten **und** Mitte. | Kanten kacheln und zugleich die Mitte dehnen geht nicht. |
| „Kacheln“ schneidet das letzte Stück ab, „passend“ verzerrt alle leicht. | Bei Steinen sieht man den Schnitt an der Ecke. Die Kante muss darum an jeder Stelle enden dürfen. |
| Ist der Kasten kleiner als beide Ränder zusammen, werden die Ecken gestaucht. **[vermutet]** | Mindestgröße im Theme setzen. |
| Beim Kacheln mit weichem Filter können feine Nähte entstehen. **[vermutet]** | In Schritt 3 bei 80 %, 133 % und 200 % ansehen. |

**Empfehlung:** Alles mit sichtbarem Stoff zeichnet `LadeZeichner` (`LadeFlaeche.cs:88-162`): Ecken fest, Kanten gekachelt, Textur doppelt so fein. `StyleBoxTexture` und `StyleBoxFlat` bleiben für Kleines und für reine Farbflächen, etwa die gewählte Zeile.

### 3.2 Liste

Speicher = Breite × Höhe × 4 Byte × 4/3 (mit Mipmaps), unkomprimiert wie die heutigen Texturen (`compress/mode=0` in `rahmen.webp.import`). Größen und Ränder sind Vorschläge. „Rand“ ist in Texturpixeln angegeben, auf dem Bildschirm ist er halb so breit (Faktor 1).

| Textur | Größe | Rand | Mitte und Kanten | Speicher |
|---|---|---|---|---|
| `stein_moos` Fensterrand | 640 × 640 | 56 | Ecken fest, Kanten kacheln, Mitte leer | 2,1 MiB |
| `eiche_dunkel` Bretter (vorher `holz.webp` ansehen, vielleicht reicht es) | 1024 × 1024 | – | kachelt | 5,3 MiB |
| `blatt` Pergament mit eingerollten Ecken | 1024 × 1024 | 96 | Ecken fest, Kanten kacheln, Mitte kachelt mit Einzug | 5,3 MiB |
| `streifen` Pergamentstreifen | 1024 × 128 | 64 links und rechts | Mitte kachelt waagrecht | 0,7 MiB |
| `siegel` Wachssiegel | 128 × 128 | – | fest | 0,1 MiB |
| `mulde` Holzvertiefung, Schatten gemalt | 512 × 512 | 48 | Ecken fest, Rest kachelt | 1,3 MiB |
| `knopf_gross`, `knopf_klein` | je 512 × 160 | 32 | Mitte kachelt waagrecht | 0,8 MiB |
| `steinknopf` rund | 128 × 128 | – | fest | 0,1 MiB |
| `plakette` | 256 × 128 | 32 | Mitte kachelt waagrecht | 0,2 MiB |
| `stahlrahmen` in neutralem Grau, mit gemaltem Schatten | 192 × 192 | 24 | Ecken fest, Kanten dehnen | 0,2 MiB |
| `karren_*` für die drei Karrenarten | je 512 × 256 | – | fest, Seitenverhältnis bleibt | 2,0 MiB |
| `ladebalken` Grund und Füllung | je 512 × 64 | 16 | Mitte kachelt | 0,3 MiB |
| `feld` Zahlfeld | 256 × 96 | 24 | Mitte kachelt | 0,1 MiB |
| Rollbalken, Punkt, Münze, Pfeile, Anker, Ähre, Marktmeister | 32 bis 128 | – | fest | 0,2 MiB |
| **Zwischensumme** | | | | **etwa 19 MiB** |
| 63 Warenbilder 256 × 256 | 256 × 256 | – | fest | 21,0 MiB |
| **Zusammen** | | | | **etwa 40 MiB** |

- Die 63 heutigen Warenbilder (128 × 128 mit Mipmaps) belegen 5,3 MiB. Mit 512 × 512 wären es 84 MiB; das lohnt sich nicht.
- **Ein Stahlrahmen reicht für vier Wertigkeiten.** Er wird mit der Farbe multipliziert. Der Schatten muss dafür schwarz gemalt sein, sonst färbt er sich mit.
- **Filter:** weich mit Mipmaps für alles, was kleiner gezeichnet wird. Der Zeichner nutzt heute weich ohne Mipmaps (`LadeFlaeche.cs:23`, `Fensterkleid.cs:65`). Bei 80 % ist die doppelt feine Textur 2,5-fach verkleinert und kann flimmern **[vermutet]**. Der Filter wird darum für die neuen Typen umgestellt, die alten bleiben.
- **Ort und Protokoll:** `game/assets/oberflaeche/zunftlade/tisch/`, Warenbilder getrennt. Jede Datei bekommt im selben PR ihre Zeile in `docs/assets/protokoll.csv`.
- **Ältere Regel:** `zunftlade/HERKUNFT.md` hält „keine Schatten, keine Bild-KI“ fest (18.11.2026). Der neue Entwurf will gemalte Schatten. Der Text muss beim Einbau angepasst werden.

### 3.3 Warenbilder

- Die heutigen Bilder haben Rahmen und Berufsfarbe **eingebacken** (`tools/icons/knoepfe_bauen.gd:11-14`). Ein Stahlrahmen darum ergäbe einen doppelten Rahmen.
- Bildbeschreibungen für alle 63 neuen Bilder liegen auf dem Branch `oberflaeche/warenbilder-cloud`; Bilder gibt es dort noch keine.
- **Übergang:** Fehlt ein neues Bild, zeigt `Warenbild` das alte ohne die äußeren 7 % (so breit ist der alte Rahmen, `tools/icons/knoepfe_bauen.gd:45`). Dafür muss keine Datei geändert werden.
- Hafen, Lager, Karren, Produktion und Lexikon behalten vorerst die alten Bilder.

### 3.4 Größen der Oberfläche

Die Oberfläche rechnet in Einheiten eines 1080 Punkte hohen Bildes (`Fenster.Grafik.cs:470-483`). Oben gehen 140, unten 218 Einheiten ab (`zunftlade_thema.tres:215-216`).

| Fenster | Oberfläche | Bild in Einheiten | frei für das Fenster (Höhe) |
|---|---|---|---|
| 1280 × 800 | 100 % | 1600 × 1000 | 642 |
| 1920 × 1080 und 2560 × 1440 | 100 % | 1920 × 1080 | 722 |
| 2560 × 1080 | 100 % | 2560 × 1080 | 722 |
| 3440 × 1440 | 100 % | 2580 × 1080 | 722 |
| 1920 × 1080 und 2560 × 1440 | 150 % | 1280 × 720 | 362 |
| 1280 × 800 | 150 % | 1067 × 667 | 309 |
| 1920 × 1080 | 200 % | 960 × 540 | 182 |
| 1280 × 800 | 200 % | 800 × 500 | 142 |

**Vorschlag:** 1240 × 640 Einheiten als feste Größe, damit nichts springt; Vorbild ist `LadeFensterAnzeige.cs:65-74`. Reicht der Platz nicht, schrumpft zuerst die Liste, dann wird das Warenbild rechts kleiner. Die Knöpfe bleiben immer sichtbar. Unter etwa 340 Einheiten Höhe oder 1000 Breite gilt eine enge Fassung: kleine Bilder, ohne Karrenbild, und das ganze Fenster rollt als letzte Reserve. Ultrabreit bleibt das Fenster in der Mitte und wird nicht breiter.

---

## 4. Wertigkeit

**Regel:** kleinste Stufe aller Werkstätten, die die Ware **herstellen**. Stellt keine sie her, ist sie schlicht.

```csharp
// Warenwertigkeit.cs, ohne Godot, damit Tests sie nutzen können
public static int Stufe(Wirtschaftsdaten d, string ware) =>
    d.Betriebsarten.Values.Where(a => a.Produkte.Contains(ware)).Select(a => a.Stufe).DefaultIfEmpty(0).Min();
```

Gezählt aus `game/daten/wirtschaft.json`:

| Wertigkeit | Farbe | Waren |
|---|---|---:|
| schlicht (keine Stufe) | #B9B4A8 | 14 |
| gut (Stufe 1) | #7DB35A | 21 |
| edel (Stufe 2) | #6B9FE6 | 14 |
| kostbar (Stufe 3) | #F0C048 | 14 |
| **zusammen** | | **63** |

**Sonderfälle**

- **Ware in mehreren Werkstätten:** Das ist der Normalfall. Höhere Stufen stellen alles der niedrigeren mit her: Der Dolch steht in Gießerei, Schmiede und Goldschmiede. Es zählt die kleinste Stufe, also 1.
- **Ware in mehreren Berufen:** heute keine einzige. Käme eine dazu, gälte ebenfalls die kleinste Stufe.
- **Umlandbetriebe:** In den Daten haben sie keine Stufe, im Code steht dann aber 1 (`Wirtschaft/Berufe.cs:45`). Wer Rohstoffe mitzählt, macht sie fälschlich „gut“. Darum zählt nur `Produkte`. Die heutige Funktion `Herkunft` (MA:92-103) mischt beides und darf dafür nicht verwendet werden.
- **Gold:** Es kommt in keinem Betrieb vor und ist nur am Markt zu kaufen. Nach der Regel ist es schlicht, obwohl der Grundpreis 60 beträgt.
- **Kräuterschnaps:** das einzige Heilmittel. Stufe 1, also gut, trotz Grundpreis 25.
- **Wertigkeit ist nicht der Preis:** Giftdolch (gut, 305) kostet mehr als Festbier (kostbar, 218).

**Keine Folgen für das Spiel:** Die Regel liest nur Daten, die sich in der Partie nicht ändern. Sie wird beim Aufbau einmal je Ware gerechnet und nirgends gespeichert. Kein Datenfeld, keine neue Datenversion, kein Befehl, kein Zufall. Das Ergebnis hängt nicht von der Reihenfolge ab. Der Gleichheitstest ist nicht berührt.

**Farbe allein reicht nicht jedem.** Darum steht die Wertigkeit im Tooltip immer als Wort. Die Farben sind für Rahmen gedacht, nicht für Schrift auf Pergament; dort wären sie zu blass **[vermutet]**.

**Option „Wertigkeit auch als Punkte“:** Reiter „Barrierefreiheit“, Abschnitt „Darstellung“ (`EinstellungenAnzeige.cs:167`, `:691-692`), Schalter nach vorhandenem Muster (`:996`). Gespeichert wird sie wie die Tooltip-Optionen (`Fenster.Bedienung.cs:37-58`), Standard aus. Schlicht zeigt keinen Punkt. Dazu eine Startoption `--wertigkeitpunkte=1` für Bilder, mit Eintrag in `docs/STARTOPTIONEN.md`.

---

## 5. Schritte

**So bleibt der alte Stand spielbar:** Das neue Fenster heißt `MarktTischAnzeige` und liegt in eigenen Dateien. `Hauptszene` öffnet je nach Schalter `--marktneu=1` das neue oder das alte. Bis Schritt 13 ist das alte Standard. `MarktAnzeige*.cs` wird bis dahin nicht angefasst.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Bilder ansehen **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 0 | **Vorbedingung:** Die zwei Behebungen sind in `main`; Einbaubranch von dort. Regel aus Abschnitt 7 abgleichen. | – | 0,25 | mittel: ohne sie kommt der Fehler zurück | Zahl tippen bei Tempo 4, sie bleibt stehen |
| 1 | **Rechenteile ohne Godot:** Wertigkeit, Sortierung, kurze Warnung, Summen; Tests. Kern (von **kern**): Abfrage „wie viele Stück dieser Ware passen noch“ | `Warenwertigkeit.cs`, `Marktrechnung.cs`, `tests/…/WarenwertigkeitTests.cs`, `MarktrechnungTests.cs`, Testprojekt; `Wirtschaft/Karren.Selbst.cs` | 1 | niedrig | Testausgabe |
| 2 | **Texturen** beschaffen und einbauen, Protokoll, Lizenz | `game/assets/oberflaeche/zunftlade/tisch/`, `protokoll.csv`, `prompts/` | 1 | **hoch:** Kanten müssen nahtlos sein | Texturtafel, Kanten viermal aneinander |
| 3 | **Rahmen, Pergament, Mulde, Knöpfe, Plakette** im Theme, dazu eine Probetafel (`--bausteine=1`) | `Fensterkleid.cs`, `Fensterrahmen.cs`, `LadeFlaeche.cs`, `StoffKnopf.cs`, `FensterStil.cs`, `fenster_thema.tres` | 1,25 | mittel: gemeinsame Dateien aller Fenster | Probetafel bei 80, 133 und 200 %; Rat und Familie unverändert |
| 4 | **Warenbild** mit Tönung, Punkte-Option | `Warenbild.cs`, `EinstellungenAnzeige.cs`, `Fenster.Bedienung.cs`, Theme, `STARTOPTIONEN.md` | 0,75 | niedrig | je Wertigkeit ein Bild, mit und ohne Punkte |
| 5 | **Tooltip** mit Titelzeile und Kantenfarbe | `Tooltips.cs`, `tooltip_thema.tres` | 0,75 | mittel: betrifft das ganze Spiel | vier Kantenfarben; ein alter Tooltip daneben |
| 6 | **Mengenfeld** | `Mengenfeld.cs`, Theme | 0,5 | mittel: Tippen und Klicken | „12“ getippt, gleich geklickt |
| 7 | **Leeres Fenster** mit Kopfzeile, Schalter alt/neu, feste Größe | `MarktTischAnzeige.cs`, `Hauptszene.cs`, `STARTOPTIONEN.md` | 0,75 | mittel: viele Öffner in `Hauptszene` (1.1) | leeres Fenster in 1280 × 800 und 2560 × 1440 |
| 8 | **Warenliste** mit 63 Zeilen, Gruppen, Auswahl | `MarktTischAnzeige.Liste.cs`, Theme | 1 | mittel: Leistung | Liste oben, unten, gewählte Zeile |
| 9 | **Rechts ohne Karren** und Pergamentstreifen, „Karren schicken“ | `MarktTischAnzeige.Handel.cs`, `Hauptszene.cs` | 0,5 | niedrig | Streifen; danach Transportmenü mit Ziel Markt |
| 10 | **Rechts mit Karren:** Bild, Ladebalken, Plaketten, Verkaufen, Kaufen, Warnungen | `MarktTischAnzeige.Handel.cs` | 1,25 | **hoch:** hier wird Geld bewegt | vor und nach dem Verkauf; jede Warnung einmal |
| 11 | **Funktionen ohne Platz** nach deinen Antworten: Karrenwechsel, „alles“, Hafen, Marktmeister, Ernte, Festhalten | `MarktTischAnzeige*.cs` | 0,75 | niedrig | zwei Karren am Markt; Fenster als Marktmeister |
| 12 | **Größen, enge Fassung, Tastatur, Leistung** | `MarktTischAnzeige*.cs`, Theme; `Stadtansicht.cs` (Darstellung, eine Zeile) | 1 | mittel | Bilderreihe aus Abschnitt 6 |
| 13 | **Umschalten:** neues Fenster ist Standard für selbst gefahrene Karren, das alte für die übrigen; Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, `docs/spielbuch/wirtschaft-und-handel.md`, Lexikon „markt“ | 0,5 | mittel | alter und neuer Spielstand, je ein Bild |
| 14 | **Aufräumen**, erst nach deiner Abnahme im Spiel: `MarktAnzeige.Karren.cs` und die Kacheln entfernen, falls das alte Fenster nur noch den Auftrag zeigt | `MarktAnzeige*.cs`, Theme | 0,5 | niedrig | – |
| | **Summe** | | **11,75** | | |

- **PRs:** 1 · 2 mit 3 · 4 bis 6 · 7 bis 9 · 10 bis 12 · 13 · 14. Vor Schritt 13 ändert sich für Spieler nur Schritt 5, falls du Frage 5 mit Ja beantwortest.
- **Nebeneinander möglich:** 1 und 2; danach 4, 5 und 6.
- **Kleinster Schritt zum Ansehen:** Schritt 3. Die Probetafel zeigt Stein, Holz, Pergament und Knöpfe im echten Spiel, bevor Weiteres gebaut wird.
- **Fremde Bereiche:** kern (Schritt 1), modelle bzw. Bild-KI (Schritt 2), darstellung (eine Zeile in Schritt 12).

**Zu Schritt 1, kurze Warnungen.** Der Kern liefert ganze Sätze (`Wirtschaft/Stadtwirtschaft.Karrenfahrt.cs:265-292`). Das Fenster leitet daraus keine Texte ab, sondern prüft selbst dieselben Zahlen in derselben Reihenfolge:

| Lage | Text am Knopf |
|---|---|
| Markt geschlossen | „Markt zu bis 8 Uhr“ |
| Kauf, kein Platz mehr für diese Ware | „Karren voll“ |
| Kauf, Platz für N, Menge größer | „Nur Platz für N“ |
| Kauf, Geld reicht nicht | „Es fehlen 120“ mit Münze |
| Verkauf, Ware nicht geladen | Knopf gesperrt, Grund im Tooltip |
| anderer Grund aus dem Kern | Knopf gesperrt, ganzer Satz im Tooltip |

Ob der Knopf gesperrt ist, entscheidet immer nur der Kern. Eine Ware darf mehrere Ladeflächen belegen (`Wirtschaft/Karren.Selbst.cs:11-13`); „Platz für N“ zählt deshalb angebrochene **und** freie Flächen.

---

## 6. Tests und Klicktest

### 6.1 Tests ohne Fenster

- Wertigkeit: 63 Waren, Verteilung 14/21/14/14; Dolch 1, Werkzeug 2, Goldkette 3, Eisen 0, Gold 0.
- Wertigkeit bei vertauschter Reihenfolge der Betriebe gleich; erfundene Ware in zwei Berufen nimmt die kleinere Stufe.
- Kurze Warnung ist genau dann leer, wenn der Kern den Handel erlaubt. Geprüft über viele Mengen, leere und volle Karren, wenig Geld und geschlossenen Markt.
- „Platz für N“: N Stück gehen, N + 1 Stück lehnt der Kern ab. Für alle drei Karrenarten.
- Angezeigte Summe gleich der Änderung der Kasse nach dem Befehl, am Markt und am Hafen, mit und ohne Marktmeister.
- Sortierung und Gruppen wie heute (MA:128-138).
- Das Testprojekt bindet Dateien ohne Godot einzeln ein; Vorbild ist `TooltipLage.cs` (`Reichsgilde.Core.Tests.csproj:67`).

### 6.2 Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`; `opengl3` zeigt keine Texturen. Größe über `GROESSE=…`, Oberfläche über `--uigroesse=…`.

| Prüfung | Ablauf | Bestanden, wenn |
|---|---|---|
| **Tippen bei laufender Zeit** | Karren am Markt, Tempo 4, Feld anklicken, „1“, 3 Sekunden warten, „2“ | im Feld steht 12, die Schreibmarke bleibt |
| **Tippen und gleich klicken** | „12“ tippen, sofort „Verkaufen“ | 12 verkauft, nicht die alte Zahl |
| **Langsamer Klick** | Maustaste auf „Verkaufen“ drücken, 1 Sekunde halten, loslassen | genau ein Verkauf |
| **Rollen bei laufender Zeit** | Liste zur Mitte rollen, 10 Sekunden warten | die Stelle bleibt, die Zahlen wechseln |
| **Rad über der Liste** | bis ans Ende weiterdrehen | die Stadt dahinter zoomt nicht |
| **Tastatur** | M öffnet; Tab zu Liste, Menge, Verkaufen, Kaufen; Pfeile wählen; Enter löst aus; Esc schließt | immer sichtbar, wo man ist; die Kamera steht still |
| **Leertaste** | nach einem Klick auf „Verkaufen“ die Leertaste | Pause, kein zweiter Verkauf |
| **Tooltip** | über ein Warenbild, warten, mit T festheften | Kante passt, Zahlen laufen weiter |
| **Warnungen** | wenig Geld, voller Karren, 21 Uhr | je der kurze Text |
| **Karren fährt ab oder kommt an**, Betrieb verkauft | Fenster offen lassen | Wechsel ohne Springen, die Ware bleibt gewählt |
| **Alter Spielstand** | mit `--laden=…` | altes Fenster mit Handelsauftrag |

**Größen:** 1280 × 800, 1600 × 900, 1920 × 1080, 2560 × 1440, 2560 × 1080 und 3440 × 1440 mit 100 %; dazu 1280 × 800 und 1920 × 1080 mit 150 % und 200 %. Je ein Bild mit und eins ohne Karren. Längster Name ist „Blume der Zwietracht“.

**Es fehlt eine Testhilfe:** Für „Karren steht beladen am Markt“ gibt es keine Startoption. Vorschlag: `--karrenammarkt=<Ware>:<Stück>`, die nur vorhandene Befehle schickt und dann spult. Sie gehört in Schritt 7.

### 6.3 Zwei Fallen bei der Tastatur

- **Leertaste.** Alle Knöpfe des Marktfensters nehmen heute absichtlich keinen Fokus, sonst drückt die Pausetaste den letzten Knopf noch einmal (`Zahlfeld.cs:8-12`). Der Entwurf verlangt aber sichtbaren Fokus. Vorschlag: Fokus nur über Tab. Nach einem Mausklick gibt der Knopf ihn wieder ab, und die Leertaste geht immer an die Pause.
- **Pfeiltasten.** Sie schieben auch die Kamera; ausgenommen sind nur Textfelder (`Stadtansicht.cs:1228-1235`). Es braucht dort eine Ausnahme, solange der Fokus in der Warenliste liegt.

### 6.4 Leistung mit 63 Zeilen

- Heute: 63 Kacheln mit je 7 Knoten, zusammen 441. Neu etwa 8 je Zeile, rund 500 **[geschätzt]**. Das ist kein Grund für eine Liste, die nur sichtbare Zeilen baut.
- Heute werden zweimal je Sekunde **alle 63 Tooltip-Texte** zusammengesetzt (MA:203-242), auch wenn keiner offen ist. Neu entsteht der Text erst beim Zeigen, über `_GetTooltip`; Vorbild ist `StammbaumAnzeige.cs:432`.
- Texte werden nur bei einer Änderung gesetzt, wie heute (MA:209, MA:216).
- **Messen:** `--messung=20 --vsync=Aus`, Fenster zu, altes Fenster offen, neues Fenster offen, gleiche Stelle. Vorschlag für die Grenze: Das neue Fenster kostet höchstens 0,5 ms je Bild mehr als das alte.

---

## 7. Die zwei offenen Behebungen des Teams

**Stand:** Auf GitHub ist kein Branch zu finden, der nach Name und Datum dazu passt. Ich kenne die Änderungen deshalb nur aus dem Auftrag: kein Neuaufbau, solange geklickt oder getippt wird. Belegt ist, wie die drei Dateien auf `main` heute arbeiten:

| Datei | schützt heute vor | schützt heute nicht vor |
|---|---|---|
| `MarktAnzeige.Karren.cs` | Tippen (`:66`) | gedrückter Maustaste, offener Auswahlliste |
| `KarrenLadeAnzeige.cs` über `InnenTafel.cs` | gedrückter Maustaste (`:103`), offener Auswahlliste (`:104`) | Tippen |
| `HafenAnzeige.cs` | Neubau bei reinen Zahlenwechseln (`:202-209`) | Maustaste, Tippen, offener Liste beim echten Neubau; das Feld ist ein `SpinBox`, kein `Zahlfeld` (`:406`) |

Der Neubau kommt im Markt oft: Sein Schlüssel enthält Preise, die halbe Stunde und die Kasse (MK:62-63), und jede geänderte Menge löst ihn aus (MK:147).

**So bleibt die Behebung erhalten**

1. **Reihenfolge:** Beide Branches kommen zuerst nach `main` (Schritt 0).
2. **Keine Berührung:** Bis Schritt 13 ändert der Einbau keine der drei Dateien. Zusammenstöße beim Mergen sind dort damit ausgeschlossen.
3. **Eine Regel, ein Ort:** Bringt die Behebung eine gemeinsame Prüfung mit, nutzt das neue Fenster genau diese. Steht sie dreimal im Code, wandert sie in Schritt 1 nach `UiHilfe` (Vorschlag `EingabeLaeuft(Control)`: Maustaste gedrückt, Textfeld im Fokus oder Auswahlliste offen).
4. **Neues Fenster ohne Neubau:** Zeilen, Knöpfe und Mengenfeld entstehen einmal je Partie. Danach ändern sich nur Text, Farbe und Sichtbarkeit. Auch der Wechsel „mit Karren / ohne Karren“ blendet nur um. Nur die Felder des Ladebalkens werden neu gebaut, wenn sich die Karrenart ändert, und das wartet auf die Prüfung aus Punkt 3.
5. **Verkauf eines Betriebs:** `Hauptszene.cs:1308` öffnet das Fenster heute neu. Das neue frischt nur auf.
6. **Vorschau beim Tippen:** Summe und Warnung lesen den getippten Text mit, schreiben aber nichts ins Feld zurück. Die Obergrenze des Feldes bleibt fest; sie laufend zu ändern könnte den Text überschreiben **[vermutet]**. Zu viel zeigt darum die Warnung am Knopf.
7. **Aufräumen (Schritt 14)** erst, wenn die ersten vier Prüfungen aus 6.2 am neuen Fenster bestanden sind. `KarrenLadeAnzeige.cs` und `HafenAnzeige.cs` bleiben, wie die Behebung sie hinterlässt.

---

## 8. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| Gemalte Steinkanten haben sichtbare Nähte | hoch | Fenster wirkt billig | Schritt 3 zuerst abnehmen; Kanten nachbearbeiten |
| Neue Warenbilder kommen spät | mittel | Mischung aus alt und neu | Übergang aus 3.3; je Beruf umstellen |
| Änderung an gemeinsamen Dateien stört andere Fenster | mittel | Rat oder Familie sehen anders aus | nur neue Typen im Theme; Vergleichsbilder in Schritt 3 |
| Alte Spielstände verlieren den Handelsauftrag | niedrig | Partie nicht mehr bedienbar | altes Fenster bleibt für sie |
| Große Oberfläche passt nicht | mittel | Knöpfe außerhalb des Bildes | enge Fassung, Knöpfe immer sichtbar |

---

## 9. Fragen an dich

1. **Festhalten.** Heute kann das Marktfenster offen bleiben, während du ein anderes öffnest. Soll das bleiben, als dritter kleiner Steinknopf? **Empfehlung: ja.**
2. **Mehrere Karren am Markt.** Reicht „◀ Name ▶“ über dem Karrenbild? **Empfehlung: ja, nur ab zwei Karren sichtbar.**
3. **Ernte und Marktmeister.** Sollen sie als kleine Zeichen in die Kopfzeile, der Text erst beim Daraufzeigen? **Empfehlung: ja.**
4. **Alte Partien, in denen Karren von selbst fahren.** Sollen sie das alte Fenster behalten? **Empfehlung: ja.** Neue Partien brauchen es nicht, und ein Umbau wäre viel Arbeit für wenige Spielstände.
5. **Neuer Tooltip.** Soll das fast schwarze Aussehen im ganzen Spiel gelten? **Empfehlung: ja, überall gleich.** Die farbige Kante gibt es nur bei Waren, sonst bleibt sie golden.
6. **Warengruppen.** Sollen in der Liste schmale Zwischenzeilen stehen (Rohstoffe, Zwischenwaren, Fertigwaren)? **Empfehlung: ja**, bei 63 Waren hilft das beim Suchen.
7. **„alles“.** Soll neben dem Plus ein kleiner Knopf „alles“ stehen, der die geladene Menge einträgt? **Empfehlung: ja**, heute geht das auch mit einem Klick.
8. **Summe unter „Verkaufen“.** Soll sie zeigen, was nach der Steuer wirklich in die Kasse kommt? **Empfehlung: ja**, die Steuer steht dann im Tooltip.
