# Einbauplan 3: Personal

## Zusammenfassung

- **Empfehlung:** Das Personalbuch wird ein Fenster mit einer Liste der Leute links und **einem** großen Blatt rechts. Heute hat jeder Arbeiter eine eigene Karte mit allen Knöpfen, darum rollt das Fenster schon bei drei Leuten **[geschätzt]**.
- **Umfang:** 8 Schritte, 2,75 Stunden der Agenten **[geschätzt]**, nach den gemeinsamen Vorarbeiten aus der [Übersicht](README.md). Es ist das kleinste der sechs Fenster.
- **Bild der Person:** Das Bildnisfach im Blatt ist groß genug für die späteren 3D-Köpfe mit Oberkörper.
- **Größtes Risiko:** Das 3D-Personalbuch in der Werkstatt hängt an genau dieser Tafel (Aufschlagen, Einblenden, Zuklappen). Der Wechsel muss dort mitgehen.
- **Beim Lesen gefunden:** „Entlassen“ wirkt sofort, ohne Rückfrage (Frage 2).
- **Offen:** 4 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in der [Übersicht](README.md), Abschnitt 9.

**Kürzel:** **BU** `BetriebsUebersicht.cs` · **BV** `BetriebsVerwaltung.cs` · **CA** `CharakterAnzeige.cs` · **HB** `Hauptszene.Buecher.cs` · **HF** `Hauptszene.Faecher.cs` · **HM** `Hauptszene.Meldungen.cs` · **LM** `Hauptszene.Starthinweis.cs` · **PE** `PersonalAnzeige.cs` · **PO** `ProduktionAnzeige.cs` · **WH** `WohnhausAnzeige.cs` · **WJ** `game/daten/wirtschaft.json` · **WP** `WachplanAnzeige.cs` · **WW** `src/Reichsgilde.Core/Wirtschaft/Werkstattwesen.cs`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen. Maße des neuen Fensters sind Vorschläge.

---

## 1. Was die Tafel heute kann und wohin es kommt

### 1.1 Öffnen und Kopf

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| 3D-Personalbuch im Raum: Kamera schwenkt, Buch schlägt auf, Tafel blendet ein | HB:52, HB:96, HB:117-119 | bleibt, das neue Fenster tritt an diese Stelle |
| Fach „Personal“, dann „Personalbuch“ | HF:246 | bleibt; kürzer mit Frage 1 aus Plan 1 |
| „Beheben“ in der Kurzübersicht bei fehlendem Personal | BU:179 | unverändert, Blick auf „Einstellen“ |
| Knopf im Brief „Zum Personalbuch“, auch beim Starthinweis | HM:440-443, LM:29 | unverändert |
| Plätze, Lohn im Jahr, Lohnstufe | PE:32 | drei Steinplaketten in der Kopfzeile |

### 1.2 Je Arbeiter

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Porträt nach Volk, Alter, Aussehen | PE:43-46 | klein in der Zeile, groß im Blatt |
| Name, Stufe, Nummer | PE:51-54 | Zeile und Kopf des Blatts; die Nummer im Tooltip |
| Im Raum ausgewählt: goldener Name mit „»“ | PE:38, PE:53 | heller Rand am kleinen Bild |
| Volk, Alter, Ware | PE:55 | Blatt; die Ware als kleines Warenbild |
| Erfahrung bis zur nächsten Stufe mit Balken und Restzeit | PE:58-65 | Balken im Blatt, „noch 2 Jahre“ sichtbar; Stunden im Tooltip |
| „Höchste Stufe erreicht.“ | PE:65 | voller Balken, Wort im Tooltip |
| Eigenschaft mit Gruppe und Wirkung | PE:67 | Medaillon im Blatt, Wirkung im Tooltip |
| Laune, Tempo, Dienstjahre, „fehlt noch … Tage“ | PE:68-71 | Laune und Tempo als Zeichen mit Zahl; Dienstjahre im Tooltip; Ausfall als Siegel |
| Lohn im Jahr | PE:76 | Blatt, sichtbar |
| Befördern mit Kosten, 1 AP, Sperrgrund | PE:77-85 | großer Knopf im Blatt mit Kosten und AP |
| Prämie für einen | PE:86 | kleiner Knopf im Blatt |
| Entlassen | PE:87 | kleiner Knopf im Blatt, abgesetzt vom Rest |
| Tooltip mit Grundlohn und Lohnstufe | PE:89 | Tooltip am Lohn |
| Neuer Vorarbeiter: eine von drei Eigenschaften, für immer | PE:92-106 | Blatt zeigt drei Karten; Hinweis in der Kopfzeile, bis gewählt ist |

### 1.3 Für den ganzen Betrieb

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Anfänger einstellen mit Lohn, Handgeld, Sperrgrund | PE:111-119 | Zeile „+ Lehrling einstellen“ am Ende der Liste, Kosten sichtbar |
| Satz „Man stellt nur Anfänger ein …“ | PE:120 | Tooltip |
| „Hier gibt es kein Personal …“ | PE:112 | die Zeile fehlt dann |
| Lohnstufe: knapp, üblich, gut mit Faktor und Laune | PE:126-135 | drei Knöpfe in der Leiste unten |
| Prämie an alle mit Kosten, Sperrgrund | PE:137 | Knopf in der Leiste unten |
| Satz zur Wirkung der Prämie | PE:138 | Tooltip |

### 1.4 Aus dem Lade-Fenster und der Kurzübersicht

| Funktion heute | Fundstelle | Vorschlag |
|---|---|---|
| Liste der Leute mit Ware und Laune | HF:237 | bleibt; entfällt nur mit Frage 1 aus Plan 1 |
| Einstellen direkt im kleinen Fenster | HF:239-245 | im großen Fenster gleich vorn |
| Umland: Leute mit „−“ und „+“, Ertrag, Risiko | BV:796-797, BV:404-413 | bleibt in der Kurzübersicht; dort gibt es keinen Innenraum |
| Einer Ware zuteilen | PO:91-104 | im Fenster „Lager und Produktion“ (Plan 1); das Warenbild im Blatt führt dorthin |
| Wer der Wache wo Dienst tut | WP:25-49 | bleibt im Wachplan, nicht Teil dieses Plans |

### 1.5 Beim Lesen gefunden (nicht behoben)

1. **Entlassen ohne Rückfrage.** Ein Klick entlässt sofort (PE:87, WW:353-358). Der nächste Neue ist wieder ein Anfänger. Frage 2.
2. **Text zu den AP widerspricht der Regel.** Der Tooltip der Aktionspunkte sagt „Betriebe, Personal, Karren … sind frei“ (WH:236), Befördern kostet aber 1 AP (WJ:46). Betrifft Plan 5.

---

## 2. Aufteilung

1240 × 640 Einheiten wie das Marktfenster.

### 1920 × 1080

```
┌─ Personal · Gießerei am Tor ────────────────────────────────── [2/2][Lohn 360] ────── (n)(?)(x) ┐
│ ┌ Leute ───────────────────────────┐ ┌ Els Brandt · Gesellin ─────────────────────────────────┐ │
│ │ v Vorarbeiter (0)                │ │ ┌───────────────┐  Mensch · 24 Jahre                   │ │
│ │ v Gesellen (1)                   │ │ │               │  Arbeit   [Dolch]                    │ │
│ │ [bild] Els Brandt    :) 62  110% │ │ │   BILDNIS     │  Laune 62      Tempo 110 %           │ │
│ │ v Lehrlinge (1)                  │ │ │   260 x 320   │  Lohn 240 im Jahr                    │ │
│ │ [bild] Jost Weber    :( 31   90% │ │ │  (später 3D-  │  Eigenschaft (o)                     │ │
│ │                                  │ │ │   Kopf mit    │                                      │ │
│ │ ┌──────────────────────────────┐ │ │ │  Oberkörper)  │  Erfahrung  ########------  noch 2 J.│ │
│ │ │ + Lehrling: Plätze voll      │ │ │ │               │                                      │ │
│ │ │   Lohn 120 · Handgeld 100    │ │ │ └───────────────┘  < BEFÖRDERN 400 · 1 AP >            │ │
│ │ └──────────────────────────────┘ │ │                    < Prämie 30 >       < Entlassen >   │ │
│ └──────────────────────────────────┘ └────────────────────────────────────────────────────────┘ │
│ Lohn  [knapp ×0,8] [ÜBLICH ×1] [gut ×1,25]                     < Prämie an alle 60 >            │
│ Fußzeile: letzte Meldung                                                                        │
└─────────────────────────────────────────────────────────────────────────────────────────────────┘
   Namen und Zahlen sind Beispiele.   (o) = Medaillon   :) = Zeichen „Laune“
```

### 1280 × 800

Gleiche Aufteilung, 1240 × 640 Einheiten von 1600 × 1000. Das Bildnis ist dort 208 × 256 Punkte groß.

```
┌────────────────────────── Zeitleiste ────────────────────────┐
│   ┌ Personal ─ Hinweis ─ Plaketten ──────── (n)(?)(x) ┐      │
│   │ Leute 420 breit   │ Bildnis │ Werte und Knöpfe    │      │
│   │ 7 Zeilen, rollt   │ 260×320 │ 440 breit           │      │
│   ├───────────────────┴─────────┴─────────────────────┤      │
│   │ Lohnstufe und Prämie, immer sichtbar              │      │
│   └───────────────────────────────────────────────────┘      │
├───────────────────────────── Lade ───────────────────────────┤
```

**Enge Fassung:** Das Bildnis schrumpft auf 128 Einheiten neben den Namen, die Liste zeigt nur Bild und Name, die Leiste unten bleibt.

**Platz:** Werkstätten haben 2 bis 4 Plätze, Diebesgilde und Garnison 8 (gezählt aus `wirtschaft.json`). Mit 56 Einheiten je Zeile passen 8 Leute und die Zeile „einstellen“ gerade in 520 Einheiten **[geschätzt]**.

---

## 3. Sichtbar und im Tooltip

| Immer sichtbar | Wandert in den Tooltip |
|---|---|
| Name, Stufe, Bild, Laune, Tempo in der Liste | Nummer, Volk, Alter, Dienstjahre |
| Ware als Bild, Lohn im Jahr | Grundlohn, Lohnstufe, Schicht |
| Restzeit bis zur nächsten Stufe | Erfahrung in Arbeitsstunden |
| Kosten von Beförderung, Prämie, Handgeld, AP | was die Beförderung bringt, wie lange eine Prämie wirkt |
| Name der Eigenschaft, „für immer“ bei der Wahl | Wirkung der gewählten Eigenschaft |
| Faktor der Lohnstufen | Wirkung auf die Laune |
| „fehlt noch 2 Tage“, schlechte Laune als Warnung | Folge: arbeitet langsamer, kündigt |

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| **Leer:** niemand arbeitet | Liste zeigt nur „+ Lehrling einstellen“; rechts Pergament „Niemand arbeitet hier“; Hinweis in der Kopfzeile |
| **Voll:** alle Plätze besetzt | Zeile „einstellen“ gesperrt, Text „Alle Plätze besetzt“ |
| **Gesperrt:** Beförderung | Knopf grau, kurzer Grund daneben („Es fehlen 120“, „Noch 2 Jahre“, „1 AP fehlt“); ganzer Satz im Tooltip. Der Grund kommt immer aus dem Kern. |
| **Gesperrt:** Prämie schon gezahlt | Knopf grau, „wirkt noch“ |
| **Warnung:** Laune unter 35 | Laune in Warnfarbe, Siegel in der Zeile (Grenze wie heute, PE:71) |
| **Warnung:** fällt aus | Bild blass, Siegel, „fehlt noch 2 Tage“ |
| **Wahl offen:** neuer Vorarbeiter | Hinweis mit Knopf „Wählen“; das Blatt zeigt drei Karten statt der Knöpfe |
| **Viele Einträge** | Gruppen nach Stufe klappen zu |
| **Dieb, Wache, Schreiber** | andere Namen der Stufen (Taschendieb, Rekrut …) kommen aus den Daten; Gruppen heißen danach |
| **Arbeiter kündigt, während das Fenster offen ist** | nächste Zeile wird gewählt, Fußzeile nennt den Grund |

Die Reihenfolge der Leute bleibt fest (Stufe, dann Nummer). Nach Laune wird nicht sortiert, sonst springen die Zeilen.

---

## 5. Klickwege

Die drei häufigsten Aufgaben sind **[vermutet]**, die Klicks heute aus dem Code gezählt. Ausgangspunkt: Man steht in der Werkstatt.

| Aufgabe | heute | neu | neu mit Frage 1 aus Plan 1 |
|---|---|---|---|
| Lehrling einstellen | Fach „Personal“ → „einstellen“: **2** | Fach → „einstellen“: **2** | Fach → „+ einstellen“: **2** |
| Jemanden befördern | Fach → „Personalbuch“ → „Befördern“: **3** (dazu rollen) | Fach → Befehl → Zeile → „Befördern“: **4**, beim vorgewählten **3** | **3**, vorgewählt **2** |
| Prämie an alle | Fach → „Personalbuch“ → „Prämie an alle“: **3** (ganz unten, rollen) | **3** (immer sichtbar) | **2** |

**Vorauswahl:** Beim Öffnen ist gewählt, bei wem etwas zu tun ist: zuerst offene Wahl der Eigenschaft, dann mögliche Beförderung, dann schlechteste Laune, sonst der erste.

---

## 6. Bausteine

| Baustein | Herkunft | Nutzung hier |
|---|---|---|
| Fenster, Kopfzeile, Nadel, enge Fassung | Marktplan, Schritt 3; Vorarbeit V1 | Hülle |
| Hinweis mit Handlungsknopf, Fußzeile | Vorarbeit V2 | Eigenschaft wählen, kein Personal |
| Klappbare Zwischenzeile | Vorarbeit V3 | Stufen |
| Gemalter Balken | Vorarbeit V4 | Erfahrung |
| Bildnisfach mit gemaltem Hintergrund | Vorarbeit V5 | groß im Blatt, klein in der Liste |
| Plakette, Holzknöpfe | Marktplan, Schritt 3 | Kopf, Leiste |
| Medaillon | vorhanden: `ZugIcon` (CA:326) | Eigenschaft |
| **Fehlt noch:** Zeichen Laune (drei Gesichter), Tempo, Lohn | Vorarbeit V6 | Liste, Blatt |
| **Fehlt noch:** Medaillons der Eigenschaften | Bild-KI, eigener Auftrag | bis dahin Medaillon mit Anfangsbuchstaben; so zeichnet es `ZugIcon` schon heute ohne Bild (CA:365-371) |

**Porträts:** Der Hintergrund ist heute für alle Arbeiter „Gemeiner“ (PE:46). Für die 3D-Köpfe genügt später ein Tausch im Bildnisfach; dieses Fenster ändert sich dafür nicht.

---

## 7. Schritte

**Alt und neu nebeneinander:** Das neue Fenster heißt `PersonalTischAnzeige` und erbt von `InnenTafel`. `--fensterneu=personal` schaltet es ein.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Ansehen der Bilder **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 1 | **Rechenteile ohne Godot:** Gruppen, Vorauswahl, kurzer Sperrgrund; Tests | `Personalliste.cs`, `tests/…/PersonallisteTests.cs`, Testprojekt | 0,25 | niedrig | Testausgabe |
| 2 | **Leeres Fenster** mit Plaketten, Schalter, 3D-Buch | `PersonalTischAnzeige.cs`, `Hauptszene.cs`, `Hauptszene.Buecher.cs`, `STARTOPTIONEN.md` | 0,5 | **hoch:** Buch schlägt auf, Fenster blendet ein, Esc klappt zu | Buch auf, Fenster darüber, Buch zu |
| 3 | **Liste** mit Bildern, Laune, Gruppen, Einstellen | `PersonalTischAnzeige.Liste.cs` | 0,5 | niedrig | 0, 2 und 8 Leute |
| 4 | **Blatt** mit Bildnis, Werten, Befördern, Prämie, Entlassen | `PersonalTischAnzeige.Blatt.cs` | 0,5 | mittel: Knöpfe kosten Geld und AP | jeder Sperrgrund einmal |
| 5 | **Eigenschaft wählen** | `PersonalTischAnzeige.Blatt.cs` | 0,25 | mittel: Die Wahl gilt für immer | drei Karten, danach Medaillon |
| 6 | **Leiste:** Lohnstufe, Prämie an alle | `PersonalTischAnzeige.cs` | 0,25 | niedrig | jede Lohnstufe |
| 7 | **Größen, enge Fassung, Tastatur, Leistung** | `PersonalTischAnzeige*.cs`, Theme | 0,25 | niedrig | Bilderreihe aus Abschnitt 8 |
| 8 | **Umschalten** und Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, Spielbuch | 0,25 | niedrig | Fach, Buch und Brief öffnen das neue Fenster |
| | **Summe** | | **2,75** | | |

- **PRs:** 1 bis 3 · 4 bis 6 · 7 bis 8.
- **Fremde Bereiche:** keiner. Das Buch selbst (Modell, Kamera) bleibt, wie es ist.
- **Zu Schritt 2:** `BuchTafel` gibt die Tafel zurück, die das Buch ein- und ausblendet; `BuchSchliessen` nennt `_personalTafel` ein zweites Mal (HB:72). Beide Stellen müssen dasselbe Fenster meinen. Ein festgehaltenes Fenster darf das Buch nicht offen halten: Die Nadel ist gesperrt, solange das Buch aufgeschlagen ist.

---

## 8. Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`. Grundaufruf: `--innen=1 --tafel=personal --vermoegen=5000 --fensterneu=personal`.

| Prüfung | Ablauf | Bestanden, wenn |
|---|---|---|
| Einstellen bis voll | zweimal klicken | Plakette 2/2, Zeile gesperrt mit Grund |
| Befördern | mit `--spulen=<Ticks>` Erfahrung sammeln, dann klicken | Stufe, Lohn und Gruppe wechseln, 1 AP weniger |
| Zu wenig Geld, zu wenig AP | ohne `--vermoegen` | kurzer Grund am Knopf, kein Befehl |
| Prämie | einem und allen | Laune steigt, Knopf „wirkt noch“ |
| Entlassen | Knopf | Person weg, nächste gewählt |
| Langsamer Klick bei Tempo 4 | „Befördern“ 1 Sekunde halten | genau eine Beförderung |
| 3D-Buch | `--innen=1 --buch=Personal` | aufschlagen, bedienen, Esc klappt zu, Kamera zurück |
| Auswahl im Raum | `--arbeiter=1` | heller Rand am Bild |
| Andere Berufe | `--beruf=Dieb`, `--beruf=Gardist` | Namen der Stufen stimmen, 4 Plätze |

**Größen:** 1280 × 800, 1920 × 1080, 2560 × 1080 mit 100 %; 1920 × 1080 mit 150 % und 200 %.

**Tests ohne Fenster:** Vorauswahl in der genannten Reihenfolge; jede Person in genau einer Gruppe; kurzer Grund ist leer genau dann, wenn der Kern nichts verbietet.

**Es fehlt eine Testhilfe:** Eine offene Wahl der Eigenschaft lässt sich heute nur durch Vorspulen und Befördern erreichen **[vermutet: mehrere Jahre]**. Vorschlag: `--vorarbeiter=1`, das nur vorhandene Befehle und Spulen nutzt. Gehört in Schritt 5.

---

## 9. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| 3D-Buch und Fenster kommen aus dem Takt | mittel | Buch bleibt offen oder Tafel unsichtbar | Schritt 2 zuerst abnehmen; `Modulate` am Ende immer auf Weiß wie heute (HB:87) |
| Fehlende Bilder für Eigenschaften | hoch | Buchstaben statt Bilder | wie heute bei Zügen ohne Bild; später tauschen |
| Lange Namen | mittel | Text läuft in die Werte | kürzen mit „…“, voller Name im Tooltip |

---

## 10. Fragen an dich

1. **Ein großes Blatt.** Sollen die Knöpfe nur bei der gewählten Person stehen statt bei allen? **Empfehlung: ja**, dann passt alles ohne Rollen. Befördern kostet dafür manchmal einen Klick mehr.
2. **Entlassen.** Soll vorher eine kurze Rückfrage kommen? Heute wirkt der Klick sofort. **Empfehlung: ja**, denn Erfahrung ist danach verloren. Sie ist nicht eingeplant.
3. **Schlechte Laune.** Soll sie auch als Hinweis in der Kopfzeile stehen, mit dem Knopf „Prämie“? **Empfehlung: nein**, das Siegel in der Zeile genügt; sonst ist die Kopfzeile ständig belegt.
4. **Bildnis.** Reichen 260 × 320 für Kopf und Oberkörper der späteren 3D-Köpfe? **Empfehlung: ja**, das gleiche Maß gilt dann auch für Familie und Charakter.
