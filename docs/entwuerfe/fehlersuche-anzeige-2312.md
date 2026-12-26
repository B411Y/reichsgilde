# Fehlersuche in der Anzeige (23.12.2026)

Prüfung am Code von `game/scripts` auf dem Stand von PR #696 (`6552fa3b`), Branch `darstellung/fehlersuche-cloud`. Zeilennummern gelten für diesen Branch.

**Grenzen.** Godot lief nicht: Kein Befund und keine Behebung ist im Spiel gesehen, keine Bildzeit gemessen. Gelesen wurden die Wege, die jedes Bild, beim Laden und beim Verlassen laufen (`Hauptszene`, `Stadtansicht`, Passanten, Kleidung, Vögel, Feuer, Wasser, Wetter, Löschkette, Diebe); der übrige Bestand nur über Suchmuster (Ereignisse, Zeitgeber, `QueueFree`, Fäden, statische Felder, `Clamp`/`First`/`Max` auf leeren Listen). Die gesperrten Dateien (Markt, Tooltips, Karren, Räume, Innenräume, Handschuh, Mauszeiger, Stil) wurden nur so weit gestreift, wie diese Muster reichen; „kein Befund“ heißt dort nicht „geprüft“. `dotnet build game` baut (0 Fehler), alle 2826 Kerntests bestehen.

**Nachtrag (Gegenprüfung):** Befunde 4 und 5 wurden in Läufen ohne Fenster mit erzwungener Ausnahme belegt (Laden, Stadtansicht, Simulation); gesehen ist im Spielbild weiter nichts.

**Zahl der Befunde:** 3 hoch, 9 mittel, 10 niedrig. Behoben waren in der ersten Runde 9 (Nr. 1 nur teilweise), in 10 Commits.

**Zweite Runde** (Branch `darstellung/haenger-cloud`, auf `main` a94f23d1): behoben sind 6, 7, 8, 9, der Rest von 1, 18, 20, 21 und 22, je Befund ein Commit. Godot lief wieder nicht: Was im Spiel zu messen ist, steht unten unter „Messliste der zweiten Runde“. 3, 4 und 5 sind nach der Gegenprüfung (nach-)behoben. Offen bleiben 2, 19 (andere Aufträge) und die Vermutung 10.

| Nr. | Schwere | Stelle | Kurz | Stand |
|---|---|---|---|---|
| 1 | hoch | `Stadtansicht.Voegel.cs:404`, `:144` | Dachsuche der Vögel alle 45 s in einem Bild über die ganze Stadt | behoben (zweite Runde) |
| 2 | hoch | `Stadtansicht.Koerper.cs:360`, `Stadtansicht.Passantenprobe.cs:1377`, `KleiderTraeger.cs:63` | Kleidung wird mitten im Spiel gebacken, ohne Zeitgrenze | offen |
| 3 | hoch | `Spielstaende.cs:62` | Speichern leerte die Datei, bevor der Inhalt feststand | behoben |
| 4 | mittel | `Hauptszene.cs:295` | Ausnahme beim Aufbau: Ladebildschirm bleibt für immer | behoben |
| 5 | mittel | `Hauptszene.cs:1328`, `Stadtansicht.cs:809` | Eine Ausnahme je Bild legt alles Folgende lahm | behoben |
| 6 | mittel | `Stadtansicht.Stroemungsfeld.cs:47` | Strömungsfeld aller Flüsse neu, wenn ein Schiff an- oder ablegt | behoben (zweite Runde) |
| 7 | mittel | `Stadtansicht.Bauland.cs:159` | Gärten der ganzen Stadt neu bei jedem Bau oder Abriss | behoben (zweite Runde) |
| 8 | mittel | `Stadtansicht.Traufen.cs:261` | Bei Nässe alle 0,5 s alle Traufen, zwei neue Bilder und Texturen | behoben (zweite Runde) |
| 9 | mittel | `Stadtansicht.Tiere.cs:147` | Katzenplätze alle 150 s über den ganzen Baum | behoben (zweite Runde) |
| 10 | mittel | `Reichsgilde.csproj:13` | Speicherbereinigung hält das Bild an (Vermutung) | gemildert durch 11 und 12 |
| 11 | mittel | `Stadtansicht.cs:1349`, `Stadtansicht.Feuer.cs:549` | Viele kurzlebige Texte je Bild (Schilder, Schornsteine) | behoben |
| 12 | mittel | `Stadtansicht.Passanten.cs:397` | Suche nach Verstorbenen in jedem Bild | behoben |
| 13 | niedrig | `Stadtansicht.Passantenprobe.cs:647` | Liste der Trachten wuchs mit jeder verschwundenen Figur | behoben |
| 14 | niedrig | `Stadtansicht.cs:1080` | Kulisse: Zugriff auf freigegebene Knoten möglich | behoben |
| 15 | niedrig | `Kartenwerkstatt.cs:182`, `:252` | Zugriff nach dem Szenenwechsel | behoben |
| 16 | niedrig | `CharaktereditorAnzeige.cs:91` | Abmeldung vom Fenster geschah nie | behoben |
| 17 | niedrig | `BetriebsUebersicht.cs:207` | Farbvorgabe jedes Bild, Tafel misst sich neu | behoben |
| 18 | niedrig | `BetriebsVerwaltung.cs:376`, `:419` | Zeile wird jedes Bild ein- und ausgeblendet | behoben (zweite Runde) |
| 19 | niedrig | `Hauptszene.cs:1096` | Spielstand ohne Spieler startet still eine neue Partie | behoben |
| 20 | niedrig | `Stadtansicht.Fenstersilhouetten.cs:91` | Nachts alle 0,4 s je Haus alle Einwohner | behoben (zweite Runde) |
| 21 | niedrig | `Lexikon.cs:37`, `PortraetAnzeige.cs:133` | Statische Verweise halten die alte Partie im Speicher | behoben (zweite Runde) |
| 22 | niedrig | `Stadtansicht.Schiffe.cs:225` | `Clamp(1, 0)` bei einem Schiffsmodell ohne Ladung | behoben (zweite Runde) |

## Die gemeldeten Ruckler

### Alle rund 46 Sekunden: sehr wahrscheinlich die Dachsuche der Vögel (Befund 1)

Zwei Takte liegen in der Nähe, und sie lassen sich trennen:

| Kandidat | Abstand bei Tempo 1 | bei Tempo 2 | Einschätzung |
|---|---|---|---|
| Dachsuche der Vögel | 45 s Bildzeit | 45 s | ein einziges Bild, wächst mit der Stadt |
| volle Spielstunde (60 von 1140 Minuten in 900 s) | 47,4 s | 23,7 s | Kern in Köln (508 Einwohner) gemessen: Median 2,9 ms, höchstens 6,5 und 18 ms in zwei Läufen, eine einzelne Minute einmal 46 ms; die Wegsuche der Anzeige ist je Bild begrenzt |

Die Kernzeiten stammen aus einem Lauf ohne Anzeige in dieser Umgebung (Release, 2 Spieljahre), nicht vom Spiele-PC. Im Text zu `VoegelUndTiereVorbauen` steht schon „ein Bild mit gut 1 s Stillstand“ für das erste Anlegen, das dieselbe Suche enthält.

Im Nachbau der Rechnung (8.000 Kisten, 12.000 Kandidaten, ausgedachte Zahlen) brauchte der alte Vergleich rund 770 ms, der neue mit Raster rund 10 ms, mit gleichem Ergebnis. Das Einsammeln aller Netze (`FindChildren`, je Netz mehrere Aufrufe in die Engine) bleibt in einem Bild; wie lang es dauert, ist offen.

**Messung:** Köln, Tempo 1, 4 Minuten mit `--ladezeit=dauer`, je einmal mit `6552fa3b` und mit diesem Branch. In den Zeilen „Ladezeit: Bild … dauert“ zeigt der Abschnitt „im Bild: Vögel“ die Dachsuche. Dann dasselbe mit Tempo 2: Bleibt der Abstand bei 45 s, sind es die Vögel; halbiert er sich, ist es die volle Stunde. In der Pause darf der Ruckler nicht kommen (beide stehen).

**Falls noch spürbar:** das Einsammeln auf mehrere Bilder verteilen oder nur nach Bau und Abriss suchen.

### Alle rund 2 Sekunden: keine Stelle mit diesem Takt gefunden

Es gibt keinen Zeitgeber mit rund 2 s, der viel arbeitet. Belegt ist eine unregelmäßige Ursache, die so wirken kann: das Backen und Schneidern der Kleidung (Befund 2), sobald neue Leute ins Bild kommen. Die Vögel scheiden aus: Ihr Vorbau (`_dachSuche` bis 2 s) geschieht einmal hinter dem Ladebild.

Feste Takte zum Vergleich mit dem gemessenen Abstand:

| Abstand | Was | Stelle |
|---|---|---|
| 0,4 s (nachts, Zoom bis 75) | Schattenrisse in den Fenstern | `Stadtansicht.Fenstersilhouetten.cs:91` |
| 0,5 s (bei Nässe) | Traufen | `Stadtansicht.Traufen.cs:261` |
| 1 s | Stehende auf den Marktflächen; Belegung der Bauzonen | `Stadtansicht.Marktbummel.cs:213`, `Stadtansicht.Bauland.cs:153` |
| 120 Bilder (2 s bei 60 Bildern/s) | erloschene Lichtquellen aus der Liste nehmen (billig) | `Stadtansicht.Nachtlichter.cs:643` |
| mindestens 2 s | Strömungsfeld, nur wenn sich die Kähne ändern | `Stadtansicht.Stroemungsfeld.cs:44` |
| mindestens 3 s | Sperrflächen der Passanten, nur nach neuen Wegen | `Stadtansicht.Begehbarkeit.cs:32` |
| 10 Spielminuten: 7,9 s bei Tempo 1, 2,0 s bei Tempo 4 | Auslagen des Markts | `Stadtansicht.Markt.cs:258` |
| volle Stunde: 3,0 s bei Tempo 16, 1,5 s bei Tempo 32 | neue Wege aller Einwohner | Kern, `Stadtansicht.Passanten.cs` |

**Messung:** neue Partie, Zoom 25 bis 50 am Markt, 3 Minuten mit `--ladezeit=dauer`. Steht direkt vor einem langen Bild eine Zeile `[KS9]` oder `[Stadtgewand] VAT`, war es das Backen. Fehlt sie und die Phase „im Bild: Passanten“ oder „im Bild: Wachen, Diebe, Blitz“ ist lang, war es das Schneidern einer Figur. Steht „Pause“ hinter GC über etwa 10 ms, war es die Speicherbereinigung (Befund 10). Das Tempo notieren, wegen der Zeilen mit Spielminuten.

## Einzelheiten

### 1 Dachsuche der Vögel (hoch, behoben)

- **Ablauf:** Alle 45 s (ohne Pause) sammelt `DachpunkteSuchen` jedes sichtbare Netz der Stadt und verglich jeden Dachpunkt mit allen Netzen und allen schon gefundenen Punkten.
- **Folge:** regelmäßig ein sehr langes Bild, je größer die Stadt, desto länger.
- **Behoben:** Raster (`Suchraster.cs`, Test `SuchrasterTests.cs`) statt Vergleich mit allem; dieselben Landeplätze.
- **Zweite Runde:** Einsammeln und Suche laufen verteilt, höchstens etwa 1 ms je Bild (`Stadtansicht.Netzsuche.cs`, `Baumgang.cs`, Test `BaumgangTests.cs`: gleiche Reihenfolge wie `FindChildren`). Bis zum Ende gelten die alten Plätze. Nur beim Laden läuft die Suche noch am Stück.
- **Große Netze:** Auch das erste Abtasten eines Netzes läuft in Teilen (`FirstpunkteSchritte`). Ohne Fenster an allen 5515 Netzen aus `assets/modelle` geprüft: dieselben Landeplätze wie vorher; bei den großen (Dom, Rathaus) ist der längste Schritt unter 2 ms (kleinste Zeit aus sieben Läufen).
- **Warum die Suche bei 45 s trotz Lade-Suche teuer war:** Die Lade-Suche läuft beim Vorwärmen, die Häuser der Einwohner entstehen bei einer neuen Partie erst danach beim Einzug. Ihre Netze fehlen darum im Speicher `_firstJeMesh` und werden beim ersten Takt nach 45 s gerastert. Aus dem Code gelesen, nicht im Spiel gemessen.
- **Nebenbei:** `_firstJeMesh` (`:61`) hält auch die Netze abgerissener Häuser bis zum Ende der Partie.
- **Nachstellen:** Köln, Tempo 1, auf die Bildzeit achten.

### 2 Kleidung wird im Spiel gebacken (hoch, offen)

- **Ablauf:** Kommt ein Mensch erstmals ins Bild, baut `KoerperStellen` bzw. `ProbeVatEintragen` seinen Körper. Dabei entstehen für jede Figur eigene Netze (Oberteil, Beine, Saum, Hemdsaum, Schuhe, Kopf; ohne Zwischenspeicher). Fehlt die Gangart noch, wird außerdem der ganze Satz gebacken: alle Bilder des Gangs mal alle Ecken, in einem Zug. Schlüssel sind Körper, Gangart (3, dazu je 3 für linkes und rechtes Hinken) und Barett. Der Vorrat gilt nur für die Partie; nach jedem Laden beginnt es neu. Bis zu 24 neue Figuren sind je Bild erlaubt (`Stadtansicht.Passanten.cs:190`).
- **Gegenprobe:** Die ältere Backstufe hat eine Grenze von 4 ms je Bild (`ProbeNachbackenMs`) und einen Speicher auf der Platte. Für die Kleidung gibt es beides nicht.
- **Folge:** einzelne lange Bilder in den ersten Minuten, beim Schwenken und beim ersten Hinkenden. Die Dauer ist nicht gemessen.
- **Vorschlag:** die häufigen Sätze (Mann, Mann mit Barett, Frau, je drei Gangarten) hinter dem Ladebild backen; im Spiel höchstens eine Figur je Bild einkleiden.
- **Nachstellen:** Partie laden, auf Zoom 25 zum Markt fahren, quer durch die Stadt schwenken; Protokoll auf `[KS9]` ansehen.

### 3 Speichern leerte den Spielstand zuerst (hoch, behoben)

- **Ablauf:** `Speichern` öffnete die Datei zum Schreiben (das leert sie) und ließ dann erst den Kern den Text bauen. Eine Ausnahme oder ein Absturz dazwischen ließ eine leere Datei zurück; beim automatischen Spielstand war der vorige damit weg. Ein Schreibfehler wurde als „Gespeichert“ gemeldet.
- **Behoben (`Dateiersetzen.cs`):** Text zuerst, dann eine Nebendatei `….json.neu`, deren Länge geprüft wird (volle Platte), dann `File.Move` mit Überschreiben. Jeder Fehler, auch einer aus dem Kern, wird gemeldet, der alte Stand bleibt und der Jahreswechsel läuft weiter. Tests: `AnzeigestoerungTests.cs`. **Bitte einmal unter Windows prüfen**, dass ein vorhandener Spielstand ersetzt wird.
- **Nachstellen:** in `Speicherung.Speichern` testweise eine Ausnahme werfen und zweimal mit demselben Namen speichern.

### 4 Ladebildschirm bleibt nach einer Ausnahme stehen (mittel, behoben)

- **Ablauf:** `PartieAufbauen` und `EinzugNachPlatzwahl` waren `async void` ohne Fehlerfang; der Ladebildschirm lag danach für immer über allem.
- **Behoben (`Hauptszene.Stoerung.cs`):** Fehler wird ins Godot-Protokoll geschrieben, der Ladebildschirm geschlossen, und das Hauptmenü zeigt unter „Partie laden“ eine Meldung.
- **Nachstellen:** in `Stadtansicht.Aufbauen` eine Ausnahme werfen.

### 5 Eine Ausnahme je Bild legt alles Folgende lahm (mittel, behoben)

- **Ablauf:** `Hauptszene._Process` und `Stadtansicht.Aktualisieren` riefen Dutzende Teile nacheinander auf; ein Fehler in jedem Bild hielt alles dahinter an.
- **Behoben:** `Stadtansicht.Aktualisieren` hat sechs Gruppen, die einzeln gefangen werden, dazu ein Fang um den ganzen Aufruf; je Gruppe einmal ins Godot-Protokoll, der Spieler wird einmal informiert. Ein Fehler in der Simulation wird nicht übergangen: Die Zeit bleibt stehen und es wird nicht mehr automatisch gespeichert.
- **Grenze:** Nicht gefangen sind die übrigen Teile von `Hauptszene._Process` (Tafeln, Anzeigen) und die `_Process`-Methoden anderer Knoten.

### 6 Strömungsfeld beim An- und Ablegen (mittel, behoben)

- **Ablauf:** Liegt ein Schiff am Kai, verschwinden die Kähne des Hafens. Weil die Kähne zum Zeichen jedes Laufs gehören, rechnet `StroemungsfeldBauen` alle Flüsse und Bäche neu, im selben Bild.
- **Folge:** ein langes Bild je Schiffsbewegung; die Dauer steht im Protokoll („Strömungsfeld: … Läufe in … ms“).
- **Vorschlag:** nur den Lauf am Hafen neu rechnen und die Rechnung in einen Nebenfaden legen (Zahlen, keine Knoten; die Bodenhöhen vorher holen).
- **Nachstellen:** Schiff kaufen, ablegen lassen, Protokoll ansehen.
- **Behoben:** Nur Hindernisse im Band eines Laufs zählen, also rechnet nur der Lauf am Hafen neu, und zwar im Nebenfaden. Die Bodenhöhen darf der Nebenfaden nicht lesen; das Land kommt darum aus der vorigen Rechnung. `StroemungsfeldTests.cs` vergleicht Byte für Byte. Nachbau (ausgedachter Lauf, 800 m lang, diese Umgebung): 21 ms bei 60 m Breite, 126 ms bei 200 m, 31 ms für einen Bach von 5 m; so viel fällt je Lauf aus dem Bild weg. Im Hauptfaden bleibt das Anlegen der Textur. Das neue Feld erscheint einige Bilder später als bisher.

### 7 Gärten neu nach jedem Bau (mittel, behoben)

- **Ablauf:** Einmal je Sekunde vergleicht `BaulandNachfuehren` die belegten Flächen. Bei jeder Änderung räumt `FuellungAufbauen` die Füllung der ganzen Stadt weg, sortiert alle Zellen neu und backt sie nach. Nur das Backen hat eine Zeitgrenze.
- **Folge:** langes Bild spätestens eine Sekunde nach Bau oder Abriss, auch durch KI-Häuser; Gärten können kurz fehlen.
- **Vorschlag:** nur die Zellen um die geänderte Fläche.
- **Nachstellen:** `--baulandprobe=<x>,<z>,<ein>,<aus>` oder ein Haus abreißen; Zeile `[bauland] Belegung geändert`.
- **Behoben:** Neu geprüft werden nur die Gartenkästen an den geänderten Flächen (`Baulandbelegung.cs`, Test `BaulandbelegungTests.cs`). Wechselt keiner, geschieht nichts, sonst werden nur Zellen mit anderen Teilen ersetzt. Das Netz der ganzen Füllung (Zoom 50 und 100) muss weiter ganz neu gebacken werden (bis 8 ms je Bild); neu ist, dass das alte solange stehen bleibt. **Sichtbarer Unterschied:** Die Füllung verschwindet nicht mehr kurz, dafür kann ein Garten einen Moment länger im neuen Haus stehen.
- **Nebenbei:** Die Hindernisse der Figuren (`EgoKleineLesen`, laut Kommentar rund 100 ms) werden nur noch neu gelesen, wenn wirklich ein Garten wechselt; dann bleiben sie ein langes Bild.

### 8 Traufen bei Nässe (mittel, behoben)

- **Ablauf:** Solange die Dächer nass sind und nah gezoomt ist, rechnet `TraufenStellen` alle 0,5 s die Tropfstellen aller Modelle um und legt zwei neue Bilder samt Texturen an, auch bei stehender Kamera. Die Tropfkante daneben hat dafür schon eine Prüfsumme.
- **Folge:** möglicher kleiner Ruckler zweimal je Sekunde im Regen (Stärke nicht gemessen).
- **Vorschlag:** dieselbe Prüfsumme auch für die Tropfstellen.
- **Nachstellen:** Regen vorgeben, Zoom 25, Kamera stehen lassen; Phase „Wetter: Traufen, Pflaster“.
- **Behoben:** Sind die Tropfstellen dieselben wie beim letzten Mal, bleiben Bilder und Texturen. Das Umrechnen der Punkte alle 0,5 s bleibt (es liefert den Vergleich). Beim Verschieben der Kamera entstehen sie weiter alle 4 m neu.

### 9 Katzenplätze alle 150 Sekunden (mittel, behoben)

- **Ablauf:** `WandplaetzeSuchen` geht wie die Dachsuche über alle Netze und prüft je Taststelle alle Hüllen. Beim Laden läuft sie zweimal (`:125` und `:375`).
- **Vorschlag:** `Suchraster` auch hier; nur nach Bau oder Abriss; der zweite Aufruf beim Laden kann entfallen.
- **Nachstellen:** nahe am Boden 3 Minuten warten; Phase „im Bild: Tiere“.
- **Behoben:** verteilt wie Befund 1, mit `Suchraster`; der zweite Aufruf beim Laden ist entfallen (er sah dieselben Netze, die Tiere selbst zählen nicht).

### 10 Speicherbereinigung hält das Bild an (mittel, Vermutung)

- **Ablauf:** Die nebenläufige Bereinigung ist wegen der Startabstürze bewusst aus. Eine große Bereinigung hält dann alles an, und die Anzeige legt je Bild viele kurzlebige Objekte an. In `docs/bereiche/infra.md` steht, dass die Pausen selbst nie gemessen wurden.
- **Messung:** `--ladezeit=dauer` nennt je langem Bild „GC +a/b/c Pause … ms“. Steht dort öfter mehr als 10 ms, lohnt die Suche nach weiteren Stellen wie in Befund 11. Bekannt sind noch der Stand jedes Grundstücks als Text (`Stadtansicht.Bauen.cs:62`), das Kennzeichen der Stadtbauten (`Stadtansicht.Stadtbau.cs:47`) und das Zeichen der Kähne (`Stadtansicht.Stroemungsfeld.cs:41`), je Bild neu.

### 11 Kurzlebige Texte je Bild (mittel, behoben)

- **Ablauf:** `BeschriftungenZeigen` fragte je Bild jedes Schild der Stadt zweimal mit einem Text ab; jede Abfrage legt einen `StringName` mit Finalisierer an. `KamineAktualisieren` baute je Schornstein und Bild einen Text, auch wenn es nirgends brennt.
- **Folge:** Grundlast und Arbeit für die Speicherbereinigung.

### 12 Suche nach Verstorbenen in jedem Bild (mittel, behoben)

- **Ablauf:** Der Abgleich sollte nur laufen, wenn die Zahl der Figuren nicht stimmt. Seit nur sichtbare Figuren gebaut werden, stimmt sie fast nie.
- **Behoben:** höchstens einmal je Spielminute. Verstorbene verschwinden dadurch bis zu einer Spielminute später.

### 13 bis 22 (niedrig)

- **13 Trachtenliste:** Diebe, Streifen und Verstorbene blieben in `_probeTrachten`. Sie werden jetzt beim Stufenwechsel (Zoom) entfernt.
- **14 Kulisse:** Der Schutz fehlte. Soweit gelesen, haben heute alle betretbaren Häuser die Raumansicht; dann wird die Stelle nicht erreicht.
- **15 Kartenwerkstatt:** bekannter offener Punkt mit `--werkstatt-ausprobieren`; dazu eine fehlende Prüfung beim Beenden im ersten Ladebild.
- **16 Charaktereditor:** In `TreeExited` gibt es kein Fenster mehr. Folge wäre eine doppelte Anmeldung beim Umhängen, kein Absturz.
- **17 Kurzübersicht:** `AddThemeColorOverride` meldet jedes Mal eine Änderung des Themas.
- **18 Verwaltung** (behoben: gleich der Endwert, auch für Karren und Geldleihe)**:** Bei offenem „…“ wird die Produktzeile in jedem Bild erst sichtbar, dann unsichtbar gesetzt. Vorschlag: den Endwert einmal bestimmen.
- **19 Spielstand ohne Spieler:** Die Vorprüfung im Menü sieht nur Fehler, nicht den fehlenden Spieler. Vorschlag: im Menü melden. Dass solche Spielstände im Spiel entstehen, ist nicht belegt.
- **20 Schattenrisse** (behoben: `Hausbelegung.cs`, ein Durchlauf je Takt, Test `HausbelegungTests.cs` gegen `ImHaus`)**:** je Haus nahe der Bildmitte ein Durchlauf über alle Einwohner. Vorschlag: einmal nach Häusern gruppieren.
- **21 Alte Partie im Speicher** (behoben für Lexikon, Porträtklick und den Entwicklermodus der Ansagen; ob noch anderes die Partie hält, ist nicht geprüft)**:** Lexikon, Porträtklick und Ansagen verweisen im Hauptmenü noch auf die letzte Partie. Ein Absturz ist nicht möglich gefunden worden: Die Porträts des Hauptmenüs sind an keine Person gebunden. Vorschlag: beim Verlassen der Hauptszene leeren.
- **22 Schiffsladung** (behoben; `wasser_schiff.glb` hat die Knoten `Ladung_1` bis `Ladung_18`, der Fehler war heute also nicht erreichbar)**:** Nur bei einem Modell ohne Knoten `Ladung_1`; mit dem heutigen Modell nicht erreichbar, sofern es die Knoten hat (Modell nicht geprüft).

## Messliste der zweiten Runde

Je einmal mit a94f23d1 und mit `darstellung/haenger-cloud`, Köln, `--ladezeit=dauer`:

| Befund | Ablauf | Woran man es sieht |
|---|---|---|
| 1 | Tempo 1, 4 Minuten, Zoom 50 | alle 45 s kein langes Bild mehr; „im Bild: Vögel“ höchstens rund 1 bis 2 ms; Vögel landen weiter auf Firsten, auch auf einem neuen Haus |
| 9 | Zoom unter 100, 6 Minuten | alle 150 s dasselbe für „im Bild: Tiere“; `[tiere]` nennt gleich viele Wandplätze wie vorher |
| 6 | Schiff kaufen, ab- und anlegen lassen | Zeile „Strömungsfeld im Nebenfaden“ nennt nur den Lauf am Hafen, daneben kein langes Bild; das Kehrwasser hinter den Kähnen kommt und geht |
| 7 | `--baulandprobe=<x>,<z>,20,40` auf einem Garten und neben allen Gärten, Zoom 25, 50 und 100; dazu die Jahreszeit wechseln lassen | Zeile `[bauland]` nennt die Zahl gewechselter Kästen (daneben: 0, kein langes Bild); Gärten weichen und kommen wieder, nichts bleibt doppelt oder stehen |
| 8 | Regen, Zoom 25, Kamera stehen lassen, dann schwenken | „Wetter: Traufen, Pflaster“ ohne Spitze alle 0,5 s; Tropfen und Spritzer sitzen richtig, auch nach kurzem Herauszoomen |
| 18 | Kurzübersicht mit offenem „…“, Betrieb mit und ohne Innenansicht, Bank, dazu die Tafeln Karren und Geldleihe | gleiche Zeilen wie vorher, kein Zucken |
| 20 | nachts, Zoom 50 | gleiche Schattenrisse, kein Takt von 0,4 s in der Bildzeit |
| 21 | Partie, Charakterfenster öffnen und über ein anderes Fenster ziehen, danach Porträts anklicken; Hauptmenü; zweite Partie laden | Klick öffnet immer das Fenster; Speicher nach dem Hauptmenü kleiner als vorher; Lexikon zeigt die Zahlen der zweiten Partie |

Pause, Laden und Verlassen mitten in einer verteilten Suche (kurz nach Sekunde 45) einmal absichtlich ausprobieren.

## Geprüft und nicht bestätigt

- **Ereignisse des Kerns nach dem Laden:** Jede geladene Partie hat ihre eigene Simulation; die alte tickt nicht weiter. Die Ereignisse am bleibenden `Fenster` (Grafik, Bloom, Verdeckung) werden in `_ExitTree` abgemeldet.
- **Glühwürmchen und Staub (`Stadtansicht.S4.cs`):** Die Liste der Scheiben wird geleert, sobald der gezeigte Raum wechselt, mit Prüfung der Gültigkeit.
- **Löschkette mit Verstorbenen, Festnahme, Hafenlasten, Lichter, Brände:** prüfen die Gültigkeit vor dem Zugriff.
- **Verkauf des Betriebs, in dem man steht:** Der Innenraum wird vor dem Freigeben verlassen.
- **Nebenfäden:** Äcker, Natur, Brandfolge und Wirtschaftsdaten rechnen auf eigenen Kopien; die Äcker werden beim Verlassen abgewartet. Die Äcker legen Netze (`ArrayMesh`, `MultiMesh`) im Nebenfaden an; das ist mit dem Zeichendienst von Godot üblich, hier aber nur gelesen, nicht erprobt.
- **Sehr kleine und sehr breite Fenster:** Die Grenzen von `Clamp` in Fenstern, Tooltips, Zeitstrahl und Kamera können sich nicht überkreuzen.
- **Fenster offen beim Jahreswechsel:** Die betroffenen Tafeln bauen sich im Ereignis neu auf.
