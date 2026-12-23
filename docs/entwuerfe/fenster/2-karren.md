# Einbauplan 2: Karren beladen und Karrenfahrt

## Zusammenfassung

- **Empfehlung:** Die drei heutigen Tafeln „Karrenfahrt“, „Karren beladen“ und „Karrenhof“ werden **ein** Fenster mit zwei Reitern: „Fahren und Laden“ und „Karrenhof“. Laden und Losschicken stehen nebeneinander, ohne Wechsel.
- **Umfang:** 8 Schritte, 4,25 Stunden der Agenten **[geschätzt]**, nach den gemeinsamen Vorarbeiten aus der [Übersicht](README.md).
- **Schließt den Handel:** Vom Marktfenster führt „Karren schicken“ hierher, vom Karren am Markt „Handeln“ wieder dorthin.
- **Größtes Risiko:** Ein falscher Karren fährt los. Heute kann man mehrere ankreuzen; im neuen Fenster gibt es zusätzlich den einen Karren, den man gerade lädt. Beides muss klar getrennt aussehen.
- **Zweites Risiko:** Tippen der Menge bei laufender Zeit. Daran arbeitet gerade eine Behebung des Teams (Marktplan, Abschnitt 7).
- **Wort:** „Geleit“ statt „Eskorte“. Die Namen in den Daten bleiben.
- **Offen:** 5 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in der [Übersicht](README.md), Abschnitt 9.

**Kürzel:** **BU** `BetriebsUebersicht.cs` · **BV** `BetriebsVerwaltung.cs` · **GV** `Geleitvorschau.cs` · **GW** `Geleitwahl.cs` · **HF** `Hauptszene.Faecher.cs` · **HS** `Hauptszene.cs` · **KA** `KarrenAnzeige.cs` · **KF** `KarrenFahrtAnzeige.cs` · **KL** `KarrenLadeAnzeige.cs` · **KS** `src/Reichsgilde.Core/Wirtschaft/Stadtwirtschaft.Karrenfahrt.cs` · **KT** `KarrenTafel.cs` · **KZ** `Stadtansicht.Karrenziel.cs` · **OB** `docs/bereiche/oberflaeche.md` · **WJ** `game/daten/wirtschaft.json`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen. Maße des neuen Fensters sind Vorschläge.

---

## 1. Was die Tafeln heute können und wohin es kommt

### 1.1 Karrenfahrt

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Öffnen: Fach „Karren“ → „Karren fahren“ | HF:283 | bleibt; kürzer mit Frage 1 aus Plan 1 |
| Öffnen: Karrenhof und Kurzübersicht „Karren fahren …“ | HS:515-516, BV:452 | unverändert |
| Öffnen aus dem Marktfenster („Karren schicken“) | neu im Marktplan, Schritt 9 | mit Ziel Markt |
| Alle Karren des Hauses, die am Betrieb zuerst | KF:59-60 | Liste links, gruppiert nach Standort |
| Karren ankreuzen, mehrere zugleich | KF:93-94 | Häkchen vor dem Namen |
| Sperrgrund am Häkchen (unterwegs, fährt von selbst) | KF:92 | Häkchen fehlt, Grund im Tooltip der Zeile |
| Name, Heimatbetrieb, wenn anders | KF:97 | Zeile; der Heimatbetrieb im Tooltip |
| Zustand („unterwegs zum Markt, an 10:30“) | KF:98 | rechts in der Zeile: Ort oder Ankunftszeit |
| Ladung als Text | KF:99 | kleine Warenbilder je Ladefläche; Zahlen im Tooltip |
| „Handeln …“ für Karren am Markt | KF:100-101 | Knopf im Blatt rechts, öffnet den Markt mit diesem Karren |
| „Beladen …“ für Karren am Betrieb | KF:102-103 | entfällt als Knopf: Zeile anklicken genügt, das Blatt zeigt die Ladung |
| Tooltip: Art, Ladeflächen, Stück je Fläche | KF:105 | Tooltip der Zeile |
| Vorwahl eines Karrens beim Öffnen | KF:84, KT:28 | unverändert |
| Ziel aus der Liste: Markt, Hafen, eigene Betriebe der Stadt | KF:121-137 | Zielfeld in der Fahrtleiste |
| Hafen geschlossen, mit Grund | KF:127-128 | Ziel mit Siegel, Grund im Tooltip |
| „Ziel im Bild wählen“ und Abbrechen | KF:138-143, HS:528-545 | kleiner Knopf mit Handzeichen neben dem Ziel |
| Eskorte der Fahrt mit Kosten und Risiko | KF:146-152, GW:29-47 | Geleitfeld in der Fahrtleiste, Kosten und Risiko sichtbar |
| Hinweis zu Überfällen und Wache | GV:63-69 | Tooltip; nur „nachts doppeltes Risiko“ bleibt als Siegel, wenn es gerade gilt |
| „Losschicken“ mit Sperrgrund | KF:185-191 | großer Knopf in der Fahrtleiste |
| „Zurück zum Heimatbetrieb“ | KF:192-197 | kleiner Knopf daneben |
| Tafel nennt Haus ohne Karren | KF:78-82 | leerer Zustand mit Knopf „Karrenhof“ |
| Haus, dessen Karren von selbst fahren | KF:73-77 | siehe 1.4 |

### 1.2 Karren beladen

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Auswahl des Karrens, der hier steht | KL:58-62 | gewählte Zeile links |
| Ladeflächen belegt von allen, Warnfarbe wenn voll | KL:63 | Bild des Karrens mit Feldern je Ladefläche |
| Menge für „laden“ und „abladen“ | KL:69-70 | Mengenfeld im Blatt |
| Tabelle: Ware, im Lager, auf dem Karren | KL:72-82 | Warenliste im Blatt: Lager links, Karren rechts |
| „laden“, begrenzt auf den Bestand, mit Sperrgrund | KL:83-85 | Knopf mit Pfeil zum Karren |
| „abladen“, begrenzt auf die Ladung | KL:86-88 | Knopf mit Pfeil zum Lager |
| „Alles abladen“ | KL:96-97 | kleiner Knopf unter dem Karrenbild |
| „Karrenfahrt …“ | KL:98 | entfällt: Die Fahrtleiste steht im selben Fenster |
| Kein Karren hier, Knopf zur Fahrt | KL:43-48 | Karren an anderen Orten stehen in der Liste links |
| Tooltip der Ware mit Preis und Gewinn | KL:89 | neuer Waren-Tooltip |

### 1.3 Karrenhof

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Öffnen: Hoftor im Raum, Fach „Karren“ → „Karrenhof“, „Beheben“ | HS:927, HF:280, BU:188 | gleiche Öffner, Reiter „Karrenhof“; „Beheben“ öffnet „Fahren und Laden“ (Frage 4) |
| Karren kaufen: drei Arten mit Ladung und Preis | BV:308-312, BV:271 | drei Karten mit Bild, Ladeflächen, Tempo, Preis |
| Höchstzahl je Betrieb, Sperrgrund | BV:446-448 | Plakette „2 von 3“, Grund im Tooltip der Karte |
| Je Karren der Zustand | BV:442 | Zeile im Reiter |
| Karren verkaufen mit Erlös, Sperrgrund | BV:459-472, BV:832 | Knopf je Zeile; Erlös sichtbar (Frage 3) |
| Eskorte je Karren im Umland (für die nächsten Fahrten) | BV:820 | Geleitfeld in der Zeile, nur Umland |
| „nachts“ fahren je Karren im Umland, Torgeld | BV:821-826 | Schalter mit Mondzeichen in der Zeile, nur Umland |
| „Handel am Markt …“ oder „Karren fahren …“ | BV:449-455 | Reiter „Fahren und Laden“; alte Partien siehe 1.4 |
| Wache und Geldleihe haben keine Karren | KA:45-47 | leerer Zustand, siehe 4 |
| Dieselbe Karrenzeile in der Kurzübersicht für das Umland | BV:420-422 | bleibt dort |

### 1.4 Partien, in denen Karren von selbst fahren

Alte Spielstände und `--karrenselbst=0` kennen kein Losschicken; der Kern lehnt es ab (KS:184). Vorschlag: Der Reiter „Fahren und Laden“ ist dort nicht zu sehen, das Fenster öffnet gleich auf „Karrenhof“, und dessen Knopf führt wie heute zum alten Marktfenster mit dem Handelsauftrag (Marktplan, Frage 4).

### 1.5 Beim Lesen gefunden (nicht behoben)

1. **Laden wird abgelehnt statt begrenzt.** „laden“ nimmt die kleinere Zahl aus Menge und Lagerbestand (KL:83), nicht aber den freien Platz. Bei Menge 20 und Handkarren (15 Stück) ist der Knopf gesperrt. Das neue Fenster braucht „Platz für N“; dieselbe Abfrage bestellt der Marktplan in Schritt 1 bei **kern**.
2. **Anrede gemischt.** „bis Ihr ihm einen Befehl gebt“ (KF:72), „nimm die Liste“ (HS:542). Im neuen Fenster entfällt beides.
3. **Wort „Eskorte“** steht auch in GV:75 und in zwei Sätzen des Kerns (KS:210-211). Der Textentwurf nennt die neuen Fassungen.

---

## 2. Aufteilung

1240 × 640 Einheiten wie das Marktfenster.

### 1920 × 1080

```
┌─ Karren ──[Fahren und Laden][Karrenhof]── [Münze 4.210] ──────────────────────────── (n)(?)(x) ┐
│ ┌ Karren des Hauses ─────────────┐ ┌ Pferdekarren · Gießerei am Tor ─────────────────────────┐ │
│ │ v Gießerei am Tor (2)          │ │ ┌──────────────────────┐   Ladeflächen                  │ │
│ │ [x] Pferdekarren   [D][ ]  hier│ │ │    BILD DES KARRENS  │   [Dolch 20][  frei  ]         │ │
│ │ [ ] Handkarren     [ ]     hier│ │ └──────────────────────┘   < Alles abladen >            │ │
│ │ v Am Markt (1)                 │ ├─ Lager ──────────────────────────────── Karren ─────────┤ │
│ │ [ ] Handkarren     [S]    Markt│ │ [bild] Dolch        12     < > >  < < >        20       │ │
│ │ v Unterwegs (1)                │ │ [bild] Silberring   40     < > >  < < >         0       │ │
│ │     Pferdekarren   [E] an 10:30│ │ [bild] Beschlag      7     < > >  < < >         0       │ │
│ │                                │ │                                                         │ │
│ │                                │ │  Menge  [ - ] [ 10 ] [ + ] [alles]    Nur Platz für 20  │ │
│ └────────────────────────────────┘ └─────────────────────────────────────────────────────────┘ │
│ 1 Karren gewählt   Ziel [Markt        v][Hand]   Geleit [Keine  0   v]  <Zurück>  <LOSSCHICKEN>│
└────────────────────────────────────────────────────────────────────────────────────────────────┘
   Namen und Zahlen sind Beispiele.  [D] [S] [E] = kleine Warenbilder je Ladefläche
```

Reiter „Karrenhof“: links die Karren dieses Betriebs mit Zustand, Verkaufen und im Umland Geleit und Nachtfahrt; rechts drei Karten zum Kaufen, oben die Plakette „2 von 3“.

### 1280 × 800

Gleiche Aufteilung, 1240 × 640 Einheiten von 1600 × 1000. Auf dem Bildschirm ist alles 0,8-fach.

```
┌───────────────────────── Zeitleiste ────────────────────────┐
│   ┌ Karren ─ Reiter ───────────────────── (n)(?)(x) ┐       │
│   │ Liste 400 breit │ Karrenbild 260 × 110          │       │
│   │ 9 Zeilen        │ Waren: 5 Zeilen, rollt        │       │
│   ├─────────────────┴───────────────────────────────┤       │
│   │ Fahrtleiste, immer sichtbar, 64 hoch            │       │
│   └─────────────────────────────────────────────────┘       │
├──────────────────────────── Lade ───────────────────────────┤
```

**Enge Fassung:** Die Fahrtleiste bleibt unten fest. Darüber wechseln Liste und Blatt als zwei Reiter; das Karrenbild entfällt, die Ladeflächen bleiben als Reihe kleiner Felder.

**Ankreuzen und Anklicken:** Das Häkchen bestimmt, wer **fährt**. Die gewählte Zeile bestimmt, wer rechts **beladen** wird. Beim Anklicken einer Zeile wird der Karren zugleich angekreuzt, wenn noch kein anderer angekreuzt ist; so genügt für einen Karren ein Klick. Die Fahrtleiste nennt immer die Zahl der gewählten Karren.

---

## 3. Sichtbar und im Tooltip

| Immer sichtbar | Wandert in den Tooltip |
|---|---|
| Name, Ort oder Ankunftszeit, Ladung als Bilder | Karrenart, Ladeflächen, Heimatbetrieb |
| Belegte und freie Ladeflächen des gewählten Karrens | „je Ladefläche eine Ware, bis 20 Stück“ |
| Bestand im Lager und auf dem Karren | Preis, Gewinn, Zutaten der Ware |
| Ziel und Geleit mit Kosten | erwarteter Verlust, Schutz, Gegenmittel, Regel zur Wache |
| Verlustrisiko in Prozent, wenn der Karren ins Umland fährt | wie es sich zusammensetzt |
| „Hafen zu“, „Nur Platz für 20“ | ganzer Sperrgrund aus dem Kern |
| Preis beim Kauf, Erlös beim Verkauf | Anteil am Kaufpreis, Tempo |
| **Regel „Am Ziel wartet der Karren.“** | **steht am „?“** und am Knopf „Losschicken“ |

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| **Leer:** Haus ohne Karren | Pergament „Kein Karren“ mit Knopf „Karrenhof“ |
| **Leer:** Lager und Karren leer | Warenzeilen bleiben mit 0; Pfeile gesperrt, Grund im Tooltip |
| **Karren unterwegs** | Zeile ohne Häkchen; Blatt zeigt Ladung, Ziel, Ankunft; keine Pfeile |
| **Karren am Markt** | Blatt zeigt die Ladung und den Knopf „Handeln“; kein Laden |
| **Karren an einem anderen Betrieb** | Blatt zeigt das Lager **dieses** Betriebs; sein Name steht im Kopf des Blatts |
| **Gesperrt:** nichts angekreuzt | „Losschicken“ grau, kurzer Text „Karren wählen“ |
| **Gesperrt:** steht schon am Ziel | „Steht schon dort“; ganzer Satz im Tooltip (KS:217) |
| **Warnung:** Hafen zu | Siegel am Ziel; die Wahl bleibt möglich, das Losschicken nicht |
| **Warnung:** nachts ins Umland | Siegel am Geleit, „Nacht: doppeltes Risiko“ |
| **Warnung:** Karren voll | „Karren voll“ unter der Menge |
| **Viele Einträge** | 3 Karren je Werkstatt, 5 je Umlandbetrieb (WJ:841); Gruppen klappen zu, Kopf der Gruppe zeigt die Zahl |
| **Wache, Geldleihe** | „Keine Karren“; Tooltip nennt den Wachplan; nur im Karrenhof |
| **Karren kommt an, während das Fenster offen ist** | die Zeile wechselt die Gruppe, sobald keine Maustaste gedrückt ist; Auswahl bleibt |

---

## 5. Klickwege

Die drei häufigsten Aufgaben sind **[vermutet]**, die Klicks heute aus dem Code gezählt. Ausgangspunkt: Man steht in der Werkstatt, ein Karren steht am Betrieb.

| Aufgabe | heute | neu | neu mit Frage 1 aus Plan 1 |
|---|---|---|---|
| Eine Ware laden und zum Markt schicken | Fach → „Karren fahren“ → „Beladen …“ → „laden“ → „Karrenfahrt …“ → „Losschicken“: **6** (der Karren ist dann vorgewählt) | Fach → Befehl → Zeile → Pfeil → „Losschicken“: **5** | **4** |
| Karren vom Markt zurückholen | Fach → Befehl → Häkchen → „Zurück“: **4** | Fach → Befehl → Zeile → „Zurück“: **4** | **3** |
| Angekommene Ware abladen | Fach → Befehl → „Beladen …“ → „Alles abladen“: **4** | Fach → Befehl → Zeile → „Alles abladen“: **4** | **3** |

Steht nur ein Karren am Betrieb, ist seine Zeile beim Öffnen schon gewählt. Dann fällt in jeder neuen Zeile ein weiterer Klick weg.

---

## 6. Bausteine

| Baustein | Herkunft | Nutzung hier |
|---|---|---|
| Fenster, Kopfzeile, Nadel, enge Fassung | Marktplan, Schritt 3; Vorarbeit V1 | Hülle |
| Fußzeile, Hinweis | Vorarbeit V2 | Meldung über der Fahrtleiste |
| Klappbare Zwischenzeile | Vorarbeit V3 | Standorte |
| Reiter, Auswahlfeld | Vorarbeit V4 | zwei Reiter, Ziel, Geleit |
| Mengenfeld mit −, +, „alles“ | Marktplan, Schritt 6 | Menge |
| Karrenbild mit Ladebalken | Marktplan, Schritt 10 | Blatt; dort herauslösen, damit beide Fenster denselben Baustein nutzen |
| Warenbild, Waren-Tooltip | Marktplan, Schritte 4 und 5 | Ladung, Lager |
| **Fehlt noch:** Zeichen Hand, Mond, Pfeil zum Karren, Pfeil zum Lager, Anker, Schild (Geleit) | Vorarbeit V6 | Leisten |
| **Fehlt noch:** Abfrage „Platz für N“ | Marktplan, Schritt 1 (kern) | Laden |

**Auswahllisten im Klicktest:** Aufgeklappte Listen erscheinen unter Xvfb nicht im Bild (OB:19). Ziel und Geleit bekommen darum zusätzlich Tasten: Pfeil hoch und runter wechseln den Wert auch bei zugeklappter Liste.

---

## 7. Schritte

**Alt und neu nebeneinander:** Das neue Fenster heißt `KarrenTischAnzeige` und erbt von `KarrenTafel`, damit `Wechseln`, `Vorwahl` und die Regel für Umlandbetriebe (KT:33) erhalten bleiben. `--fensterneu=karren` schaltet es ein.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Ansehen der Bilder **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 1 | **Rechenteile ohne Godot:** Gruppen nach Standort, Vorauswahl, kurze Warnungen; Tests | `Karrenliste.cs`, `tests/…/KarrenlisteTests.cs`, Testprojekt | 0,5 | niedrig | Testausgabe |
| 2 | **Leeres Fenster** mit zwei Reitern, Schalter, allen Öffnern | `KarrenTischAnzeige.cs`, `Hauptszene.cs`, `STARTOPTIONEN.md` | 0,5 | mittel: neun Stellen öffnen heute eine der drei Tafeln | beide Reiter leer |
| 3 | **Karrenliste** mit Häkchen, Ladung als Bildern, Gruppen | `KarrenTischAnzeige.Liste.cs` | 0,5 | mittel: Karren wechseln die Gruppe | Karren hier, am Markt, unterwegs |
| 4 | **Laden und Abladen** mit Karrenbild und Menge | `KarrenTischAnzeige.Laden.cs` | 0,75 | mittel: Tippen bei laufender Zeit | vor und nach dem Laden; „Karren voll“ |
| 5 | **Fahrtleiste:** Ziel, Hand, Geleit, Losschicken, Zurück | `KarrenTischAnzeige.Fahrt.cs`, `Geleitwahl.cs`, `Geleitvorschau.cs` | 0,75 | **hoch:** falscher Karren oder falsches Ziel | Ziel Markt, Hafen zu, Umland bei Nacht |
| 6 | **Karrenhof:** Kaufen, Verkaufen, Geleit und Nacht im Umland | `KarrenTischAnzeige.Hof.cs` | 0,5 | mittel: hier wird Geld bewegt | Kauf bis zur Höchstzahl; Umlandbetrieb |
| 7 | **Größen, enge Fassung, Tastatur, Leistung** | `KarrenTischAnzeige*.cs`, Theme | 0,5 | mittel | Bilderreihe aus Abschnitt 8 |
| 8 | **Umschalten** und Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, Spielbuch, Lexikon „karren“ | 0,25 | mittel | neuer und alter Spielstand |
| | **Summe** | | **4,25** | | |

- **PRs:** 1 bis 3 · 4 bis 5 · 6 · 7 bis 8.
- **Fremde Bereiche:** kern (Abfrage „Platz für N“, zwei Sätze mit „Eskorte“). Die Wahl im Bild (KZ:29) gehört **darstellung** und bleibt unverändert.
- **Vorbedingung:** Die Behebung „kein Neuaufbau beim Tippen und Klicken“ ist in `main` (Marktplan, Abschnitt 7). `KarrenLadeAnzeige.cs` bleibt bis dahin unberührt.

---

## 8. Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`. Grundaufruf: `--innen=1 --tafel=laden --karren=Pferdekarren --vermoegen=5000 --entwickler=1 --vorrat=Dolch:30 --fensterneu=karren`.

| Prüfung | Ablauf | Bestanden, wenn |
|---|---|---|
| Laden und schicken | Zeile, Pfeil, „Losschicken“ | Karren in „Unterwegs“, Ankunft steht da, Lager stimmt |
| Zwei Karren zugleich | beide ankreuzen, Ziel Markt | beide fahren; „2 Karren gewählt“ stand vorher da |
| Nur der gewählte wird beladen | zwei ankreuzen, einen laden | der andere bleibt leer |
| Tippen bei Tempo 4 | „1“, 3 Sekunden warten, „2“ | im Feld steht 12 |
| Menge größer als Platz | Handkarren, Menge 20 | „Nur Platz für 15“, Pfeil gesperrt |
| Ziel im Bild | Hand klicken, Betrieb klicken; danach mit Esc abbrechen | Ziel gesetzt; bei Esc bleibt das alte Ziel |
| Hafen im Winter | Karte mit Hafen, `--startrunde=4 --startstunde=8` (`--jahreszeit` ändert nur die Darstellung) | Siegel, Losschicken gesperrt |
| Umland | `--umland=1 --vermoegen=30000` | Fenster bleibt offen; Geleit und Nacht in der Zeile |
| Ankunft bei offenem Fenster | warten | kein Springen, Auswahl bleibt |
| Karren am Markt | „Handeln“ | Marktfenster mit diesem Karren |
| Alte Partie | `--karrenselbst=0` | nur „Karrenhof“, Weg zum alten Marktfenster |
| Verkaufen | Karren verkaufen, dann einen unterwegs | Erlös stimmt; der zweite ist gesperrt |

**Größen:** 1280 × 800, 1920 × 1080, 2560 × 1080 mit 100 %; 1920 × 1080 mit 150 % und 200 %. Je ein Bild mit einem und mit sechs Karren.

**Tests ohne Fenster:** Jeder Karren steht in genau einer Gruppe; die kurze Warnung ist genau dann leer, wenn der Kern Laden oder Losschicken erlaubt; „Platz für N“ lädt, N + 1 nicht, für alle drei Karrenarten.

**Es fehlt eine Testhilfe:** Für „Karren steht beladen am Markt“ schlägt schon der Marktplan `--karrenammarkt=<Ware>:<Stück>` vor. Sie genügt auch hier.

---

## 9. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| Häkchen und gewählte Zeile werden verwechselt | mittel | falscher Karren fährt | Fahrtleiste nennt Zahl und beim einzelnen den Namen; früh abnehmen (Schritt 3) |
| Gruppen wechseln unter der Maus | mittel | Klick trifft eine andere Zeile | Umsortieren wartet auf das Ende des Klicks |
| Karren der Stadt und des Umlands haben verschiedene Rechte | niedrig | Knopf ohne Wirkung | jeder Knopf fragt den Kern, nichts wird nachgerechnet |
| Karrenbilder der Bild-KI kommen spät | mittel | leere Fläche | bis dahin das Fachzeichen „Karren“ der Lade |

---

## 10. Fragen an dich

1. **Ein Fenster statt drei.** Sollen Beladen, Losschicken und Karrenhof zusammen in einem Fenster mit zwei Reitern stehen? **Empfehlung: ja**, das spart beim häufigsten Weg einen bis zwei Klicks.
2. **Fahrzeit vorher sehen.** Soll neben dem Ziel stehen, wann der Karren ankäme? Heute erfährt man das erst nach dem Losschicken. **Empfehlung: ja, aber als eigener kleiner Auftrag**, denn das ist neu und hier nicht eingeplant.
3. **Karren verkaufen.** Heute verkauft ein Klick sofort, ohne Rückfrage. Soll eine kurze Rückfrage „Verkaufen für 200?“ kommen? **Empfehlung: ja**, der Klick lässt sich nicht zurücknehmen. Sie ist nicht eingeplant.
4. **„Beheben“.** Fehlt eine Zutat, führt der Knopf heute zum Karrenhof. Soll er gleich „Fahren und Laden“ öffnen? **Empfehlung: ja**, dort lässt sich der Mangel beheben.
5. **Nadel im Bild.** Soll das festgehaltene Karrenfenster offen bleiben, wenn du die Werkstatt verlässt? **Empfehlung: ja**, denn es zeigt alle Karren des Hauses.
