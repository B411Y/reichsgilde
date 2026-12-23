# Einbauplan 4: Familie und Charakter

## Zusammenfassung

- **Empfehlung:** Familienbuch und Charakterfenster werden **ein Fenster mit zwei Ausgaben**: „Familie“ für das eigene Haus und „Person“ für alle anderen (Oberhäupter, Ratsherren, Heiratskandidaten). Gleicher Aufbau: links die Leute, rechts Reiter.
- **Umfang:** 12 Schritte, 6,75 Stunden der Agenten **[geschätzt]**, nach den gemeinsamen Vorarbeiten aus der [Übersicht](README.md). Es ist das größte der sechs Fenster.
- **Weniger doppelt:** „Üben“, Stand, Gesundheit und Erbe stehen heute an mehreren Stellen. Im neuen Fenster stehen sie einmal.
- **Porträts:** Das große Bildnis (260 × 320) ist der Platz für die späteren 3D-Köpfe. Kinder bleiben vorerst gemalt, sie haben nur kleine Bilder.
- **Größtes Risiko:** die Menge. Hinter den zwei Fenstern stehen acht Dateien und 19 verschiedene Befehle an den Kern (gezählt). Darum kommt es nach vier kleineren Fenstern.
- **Holzschnitt-Reste** im Stammbaum und in den Balken entfallen.
- **Offen:** 5 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in der [Übersicht](README.md), Abschnitt 9.

**Kürzel:** **CA** `CharakterAnzeige.cs` · **CG** `CharakterAnzeige.Geheimnisse.cs` · **CL** `CharakterAnzeige.Lebensweg.cs` · **CM** `CharakterAnzeige.Meinung.cs` · **CS** `CharakterAnzeige.Seite.cs` · **CT** `CharakterAnzeige.Stress.cs` · **FM** `FamilienAnzeige.cs` · **HB** `Hauptszene.Buecher.cs` · **HF** `Hauptszene.Faecher.cs` · **HL** `Hauptszene.Lade.cs` · **HM** `Hauptszene.Meldungen.cs` · **HS** `Hauptszene.cs` · **PA** `PortraetAnzeige.cs` · **SB** `StammbaumAnzeige.cs` · **TB** `TalentbaumAnsicht.cs` · **WH** `WohnhausAnzeige.cs`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen. Maße des neuen Fensters sind Vorschläge.

---

## 1. Was die Fenster heute können und wohin es kommt

Reiter im neuen Fenster „Familie“: **Person · Lebensweg · Haus · Brautschau · Stammbaum · Chronik**. Im Fenster „Person“: **Person · Lebensweg · Umgang · Stammbaum**. Reiter ohne Inhalt sind blass, aber sichtbar, damit nichts springt.

### 1.1 Öffnen

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Porträt der Lade: Charakterseite des Oberhaupts | HL:148-154 | „Familie“, Reiter „Person“ |
| Taste F, Brief, Wohnstube, Lesepult, Knopf im Wohnhaus | HS:1479-1482, HM:438, HS:1601, HS:1631, WH:118 | „Familie“, Reiter „Haus“ |
| Fach „Familie“: Familienbuch, Stammbaum, Chronik, Erben | HF:95-100 | je der passende Reiter |
| 3D-Familienbuch: Schwenk, Aufschlagen, Umblättern beim Reiterwechsel | HB:60, HB:97, HB:113 | bleibt, blättert bei jedem Wechsel des Reiters |
| Klick auf irgendein Porträt im Spiel | HS:223-224, PA:133 | eigenes Haus: „Familie“; sonst „Person“ |
| „Hinsehen“ in einer Meldung | HM:327 | wie Klick auf ein Porträt |
| Zurück zur vorigen Person | CA:104-105 | Pfeil im Kopf des Fensters „Person“ |
| Familie und Person zugleich offen halten | FM:92, CA:50 | bleibt: zwei Ausgaben, zwei Nadeln |

### 1.2 Person (Überblick)

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Großes Porträt | CA:127, CS:105 | Bildnisfach 260 × 320 |
| Name, Volk, Alter, Rolle, Stand, Amt, Glaube, Krankheit | CA:134-147, CS:115-117 | Kopf des Blatts; Volk, Glaube und Rolle als eine Zeile |
| Stand und Ansehen, Weg zum nächsten Stand | CS:121 | Wertzeile; der Weg im Tooltip |
| Bargeld, Gewinn des Jahres | CS:122 | Wertzeile |
| AP, neue AP zum Jahreswechsel | CS:125 | Wertzeile |
| Stress mit Balken und Stufen | CS:126-131, CT:36-41 | Balken mit Siegel ab „angespannt“; Quellen im Tooltip |
| Fremde: nur „Wirkt …“ | CT:28-34 | Wertzeile |
| Amt | CS:133 | Wertzeile; Klick öffnet den Rat (Frage 5) |
| Charakterzüge als Medaillons, drei Gruppen | CA:260-274, CS:141 | Medaillons in einer Reihe, die Gruppe im Tooltip |
| Tooltip eines Zugs mit Wirkung, Gegenteil, Versehrung | CA:278-301 | unverändert |
| Kind: „Persönlichkeit entwickelt sich erst …“ | CA:259 | leere Medaillons mit Tooltip |
| Talente als Sterne mit Anlage und Abzug | CA:190-213, CS:189-206 | fünf Zeilen mit gemalten Sternen |
| „Üben“ je Talent mit AP und Sperrgrund | CS:209-218, FM:512-526 | Knopf an der Zeile, nur beim eigenen Oberhaupt; einmal statt zweimal |
| Lehrschrift lesen je Talent, Preis oder „aus dem Lager“ | FM:530-554 | zweiter kleiner Knopf (Buch) an derselben Zeile |
| Verwandte als kleine Porträts, Klick öffnet | CA:161-172, CS:154-170 | Personenspalte links |
| Meinung über das eigene Haus mit Gründen | CM:28-38 | Wertzeile mit Balken |
| Bestechlichkeit eines Ratsherrn | CA:234-242 | Wertzeile im Fenster „Person“ |

### 1.3 Umgang (Aktivitäten und Geheimnisse)

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Liste der Aktivitäten: Kosten, Gefahr, Wirkung, Stress, Sperrgrund | CM:69-128 | Reiter „Umgang“, links eine Karte je Aktivität |
| Betrag beim Geschenk, Vorschau ändert sich mit | CM:83-86, CM:111-116 | Mengenfeld in der Karte „Geschenk“ |
| „Unternehmen“ | CM:117-126 | Knopf auf der Karte |
| Geheimnisse: eigene, bekannte, aus der Beichte, öffentliche | CG:68-80 | Reiter „Umgang“, rechts; bei eigenen Leuten im Reiter „Person“ als Siegel |
| Erpressen mit Betrag, Ratsstimme, Anzeigen, Bloßstellen | CG:118-135 | vier Knöpfe am Geheimnis, Gründe wie heute |
| Beichtgeheimnis brechen | CG:107-114 | Knopf am Geheimnis |
| Spitzel auf einen Ratsherrn | CG:139-147 | Knopf im Reiter „Umgang“ |

### 1.4 Lebensweg

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Fünf Pfade mit Erfahrung, Punkten, Restzeit | CL:147, CL:230-295 | links fünf Zeilen mit Zeichen und Balken |
| Baum 3 × 3 des gezeigten Pfads, Punkt setzen | CL:189-196, CL:331-335 | rechts, größer als heute |
| Pfad wechseln, kostet nichts | CL:181-183 | Knopf über dem Baum |
| Passende und hemmende Züge, was Erfahrung bringt | CL:163-170 | Tooltip am Zeichen des Pfads |
| Anteil von Erbe und Ehepartner, Vermächtnis | CL:202-227 | eine Zeile, Rest im Tooltip |
| Fremde Personen nur zum Ansehen | CL:187 | Knöpfe fehlen |
| Freie Punkte am Reiter | CS:63 | goldene Zahl am Reiter, dazu Hinweis in der Kopfzeile |

### 1.5 Haus

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Name des Hauses, Volk, Glaube, Stand, Jahr | FM:276-277 | Kopfzeile; das Jahr entfällt, es steht oben im Bild |
| Oberhaupt und Ehepartner mit Porträt | FM:284-289 | Personenspalte links |
| Talente des Ehepartners | FM:324 | Reiter „Person“ beim Ehepartner |
| Geisel, Lösegeld im Hinterzimmer | FM:321-322, FM:352 | Siegel am Bild, Hinweis mit Knopf „Hinterzimmer“ |
| Chance auf ein Kind | FM:325-327 | Zeile „Kind dieses Jahr 23 %“ |
| Haushalt und Ausbildung im Jahr | FM:331-333 | Plakette in der Kopfzeile |
| Kinder: Alter, mündig, Stärken, verstorben | FM:344-359 | eine Zeile je Kind; Verstorbene in einer zugeklappten Gruppe |
| Ausbildung wählen mit Kosten und Zuwachs, verschlossene mit Grund | FM:641-666 | Auswahlfeld in der Zeile |
| Als Erben einsetzen, „Erbe laut Testament“ | FM:360-367 | kleiner Knopf mit Siegelrolle; der Erbe trägt sie golden |
| Wer erbt, Warnung ohne Erben | FM:374-378 | Zeile „Erbe: Konrad“, sonst Hinweis in der Kopfzeile |
| Ahnen | FM:380-381 | Stammbaum; hier entfällt die Zeile (Frage 3) |
| Hausapotheke: Bestand, 1 oder 3 kaufen | FM:435-443 | Leiste „Gesundheit“ |
| Kranke: Dauer, Risiko, Medicus, Schnaps, Gegengift | FM:451-490, FM:471, FM:488 | Leiste „Gesundheit“; Hinweis in der Kopfzeile |
| Pestjahr | FM:430 | Siegel an der Leiste |
| Glaube: Wirkung, wechseln oder taufen, Wendehals, Glaubenszins | FM:578-606 | Zeile „Glaube“ mit Knopf; Regeln im Tooltip |
| Heiligenduft stiften | FM:557-575 | Zeile „Ansehen“ mit Knopf |
| Ereignisse dieses und des letzten Jahres (sechs) | FM:387-394 | die drei neuesten, Klick führt zur Chronik |
| Ergebnis eines Befehls | FM:220-222 | Fußzeile |

### 1.6 Brautschau

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Kandidaten: Bild, Volk, Alter, Glaube, Stand, Stärken, Kinder, Kosten, „Bereit“ | FM:704-731 | Liste links, Blatt rechts mit Bildnis |
| Betrag je Geschenk mit Wirkung | FM:676-684 | Mengenfeld im Blatt |
| Werben, Heiraten, Moschus mit AP und Grund | FM:744-768 | Knöpfe im Blatt |
| Mitbewerber, „Kirche im Weg“, „nicht standesgemäß“ | FM:713-740 | Zeichen in der Zeile, Grund im Tooltip |
| Folge „wird neuahtnisch“ | FM:717-720 | Warnung im Blatt vor „Heiraten“ |
| 85 Wörter Erklärung | FM:771-776 | Tooltip an „Bereit“ |

### 1.7 Stammbaum und Chronik

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Häuserleiste, auch erloschene | FM:122-148 | Wappenleiste über Stammbaum und Chronik |
| Ziehen, Zoomen, Einpassen, Zum Oberhaupt, Ausklappen | SB:59-63, SB:153-168 | unverändert, Knöpfe als Zeichen |
| Zweig einklappen, Klick öffnet Person, Tooltip | SB:424-445 | unverändert |
| Karten mit Grabstein, Krone, Erbe, Herkunftswappen | SB:348-399 | neu gemalt: kleine Pergamentkarten |
| Schraffur wie im Holzschnitt | SB:360-365, CL:366-368 | entfällt |
| Chronik: Jahr, Art, Bild, Text, 25 je Seite, „Ältere Einträge“ | FM:157-191 | Liste mit klappbaren Zwischenzeilen je Jahr |

### 1.8 Beim Lesen gefunden (nicht behoben)

1. **Anzeige veraltet.** Familienbuch und Charakterfenster bauen sich nur beim Öffnen, nach einem Befehl und zum Jahreswechsel neu auf (FM:254, CA:77, HS:436-437). Wer während des Jahres krank oder entführt wird, erscheint in einem offenen Fenster erst nach dem nächsten Öffnen. Das neue Fenster frischt zweimal je Sekunde auf.
2. **Urteil heißt „Ereignis“.** Die neue Art der Chronik hat keinen eigenen Namen (FM:197). Der Wunsch von **kern** steht schon unter „Offen“ und wird in Schritt 10 mit erledigt.
3. **Lehrschriften nur im Familienbuch**, „Üben“ dagegen zweimal. Das neue Fenster legt beides an dieselbe Zeile.

---

## 2. Aufteilung

1240 × 640 Einheiten wie das Marktfenster.

### 1920 × 1080, Reiter „Person“

```
┌─ Haus Brandt ─[(!) Konrad ist krank <Medicus 80>]─[Haushalt 90/Jahr]──────────────── (n)(?)(x) ┐
│ ┌──────────┐ [PERSON][Lebensweg 2][Haus][Brautschau][Stammbaum][Chronik]                       │
│ │ [Bild] K │ ┌─────────────────┐ ┌ Jakob Brandt · Mensch · 42 · evangelisch ─────────────────┐ │
│ │ Jakob    │ │                 │ │ Stand   Bürger      Ansehen 14  │ Talente                 │ │
│ │ [Bild]   │ │                 │ │ Geld    4.210       +380        │ Verhandeln ***--- <Ü><B>│ │
│ │ Agnes    │ │    BILDNIS      │ │ AP      5/12        +4          │ Handwerk   **---- <Ü><B>│ │
│ │ v Kinder │ │    260 x 320    │ │ Stress  ####------  ruhig       │ Nacht      *----- <Ü><B>│ │
│ │ [b] Els  │ │                 │ │ Amt     keines                  │ Kampf      **---- <Ü><B>│ │
│ │ [b](!)Kon│ │ (später 3D-Kopf │ │                                 │ Rhetorik   ***--- <Ü><B>│ │
│ │ > Tote(1)│ │  mit Oberkörper)│ │ Züge    (o) (o) (o) (o)         │                         │ │
│ └──────────┘ └─────────────────┘ └─────────────────────────────────┴─────────────────────────┘ │
│ Fußzeile: letzte Meldung                                                                       │
└────────────────────────────────────────────────────────────────────────────────────────────────┘
   Namen und Zahlen sind Beispiele.   K = Krone   <Ü> = Üben   <B> = Lehrschrift   (o) = Medaillon
```

**Reiter „Haus“:** links oben die Kinder mit Ausbildung und Erbe, links unten „Gesundheit“, rechts Haus (Kind-Chance, Erbe, Glaube, Ansehen) und die drei neuesten Ereignisse.
**Reiter „Brautschau“:** links die Kandidaten, rechts Bildnis, Werte, „Bereit 22/30“, Geschenk, Werben.
**Reiter „Umgang“** im Fenster „Person“: links die Aktivitäten als Karten, rechts Geheimnisse und Spitzel.

### 1280 × 800

Gleiche Aufteilung, 1240 × 640 Einheiten von 1600 × 1000. Die Personenspalte bleibt in **allen** Reitern stehen, nur Stammbaum und Chronik nutzen auch ihren Platz für die Wappen der Häuser.

```
┌───────────────────────── Zeitleiste ────────────────────────┐
│   ┌ Haus Brandt ─ Hinweis ─ Plakette ───── (n)(?)(x) ┐      │
│   │ Leute │ Reiter (6)                               │      │
│   │ 150   │ Bildnis 260 │ Werte 380 │ Talente 360    │      │
│   │ breit │             │           │                │      │
│   └──────────────────────────────────────────────────┘      │
├──────────────────────────── Lade ───────────────────────────┤
```

**Enge Fassung:** Die Personenspalte wird eine Reihe kleiner Köpfe über den Reitern, das Bildnis schrumpft auf 128, Werte und Talente stehen untereinander und rollen.

---

## 3. Sichtbar und im Tooltip

| Immer sichtbar | Wandert in den Tooltip |
|---|---|
| Name, Volk, Alter, Glaube, Rolle | Herkunft, Verfassung |
| Stand, Ansehen, Geld, AP, Stress, Amt | Weg zum nächsten Stand, Zusammensetzung, Quellen des Stresses |
| Sterne je Talent, Kosten in AP | Wirkung je Stern, Anlage, Zuschläge |
| Medaillons der Züge | Name, Wirkung, Gegenteil, Meinung |
| Kinder mit Alter, Ausbildung und Kosten | Stärken, Zuwachs je Jahr |
| Wer erbt; Warnung ohne Erben | Witwenrecht, was dann geschieht |
| Krankheit, tödliches Risiko, Kosten | was Medicus und Schnaps bewirken |
| „Bereit 22/30“, Kosten der Hochzeit | wie „Bereit“ entsteht, Verblassen, Regeln der Ehe |
| Kosten, Gefahr und Wirkung einer Aktivität | Beschreibung, Einfluss der Züge |
| „endgültig“ beim Lernen eines Knotens | passende und hemmende Züge, was Erfahrung bringt |

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| **Leer:** ledig, keine Kinder | Personenspalte nur mit dem Oberhaupt; Hinweis „Ledig“ mit Knopf „Brautschau“ |
| **Leer:** keine Züge, keine Geheimnisse | leere Mulde, zwei Wörter („Keine Züge“) |
| **Verheiratet** | Reiter „Brautschau“ blass, Tooltip nennt den Ehepartner |
| **Gesperrt:** Üben, Lehrschrift, Glaube, Aktivität | Knopf grau mit kurzem Grund; ganzer Satz aus dem Kern im Tooltip |
| **Kind** | keine Knöpfe „Üben“; gemaltes Bild; Medaillons leer |
| **Warnung:** krank, Geisel, Pest, kein Erbe | Siegel am Bild; Hinweis in der Kopfzeile in dieser Reihenfolge: Geisel, tödlich krank, krank, kein Erbe, freie Punkte |
| **Mehrere Hinweise** | der wichtigste und „+2“ |
| **Tote** | Bild grau, nur Stammbaum und Chronik; in der Spalte zugeklappt |
| **Erloschenes Haus** | Kopf „erloschen“, keine Knöpfe |
| **Viele Einträge** | Kinder in klappbarer Gruppe, Spalte rollt; Chronik klappt je Jahr; Stammbaum zoomt wie heute |
| **Alter Spielstand** ohne Familie, Talente oder Züge | die Reiter sind blass, Tooltip nennt den Grund (FM:269, CA:255) |
| **Person stirbt bei offenem Fenster** | Fenster „Familie“ wählt das neue Oberhaupt; Fenster „Person“ zeigt den Toten grau |

---

## 5. Klickwege

Die drei häufigsten Aufgaben sind **[vermutet]**, die Klicks heute aus dem Code gezählt. Ausgangspunkt: Stadtansicht.

| Aufgabe | heute | neu | Anmerkung |
|---|---|---|---|
| Ein Talent üben | Porträt der Lade → „Üben“: **2** | **2** | unverändert |
| Um jemanden werben | F → „Werben“: **2**, dazu weit nach unten rollen | F → Reiter „Brautschau“ → „Werben“: **3** | ohne Rollen; mit „Ledig“-Hinweis ebenso 3; vorgewählt ist, wer am ehesten zusagt |
| Einem Ratsherrn etwas schenken | R → Knoten im Baum → „Beschenken“: **3** | **3** (Plan 6) | über das Porträt: Klick → „Umgang“ → „Unternehmen“, heute wie neu 3 ab offenem Rat |
| Krankes Kind heilen (Zusatz) | F → „Medicus“: **2**, dazu rollen | F → Hinweis „Medicus“: **2** | ohne Rollen |

---

## 6. Bausteine

| Baustein | Herkunft | Nutzung hier |
|---|---|---|
| Fenster, Kopfzeile, Nadel, enge Fassung | Marktplan, Schritt 3; Vorarbeit V1 | zwei Ausgaben |
| Hinweis mit Handlungsknopf, Fußzeile | Vorarbeit V2 | Krankheit, Ledig, freie Punkte |
| Klappbare Zwischenzeile | Vorarbeit V3 | Kinder, Tote, Jahre der Chronik |
| Reiter, Balken, Auswahlfeld | Vorarbeit V4 | sechs Reiter, Stress, Ausbildung |
| Bildnisfach | Vorarbeit V5 | groß, mittel (Brautschau), klein (Spalte) |
| Mengenfeld | Marktplan, Schritt 6 | Geschenke, Schweigegeld |
| Medaillon | vorhanden (CA:326) | Züge, Pfade |
| Baum 3 × 3 | vorhanden (TB:73), neues Kleid aus Plan 5 | Lebensweg |
| **Fehlt noch:** gemalter Stern (voll, halb, leer, Zuschlag, Abzug) | Vorarbeit V6 | Talente; heute gezeichnet (CA:390-450) |
| **Fehlt noch:** Stammbaumkarte, Grabstein, Krone, Erbenrolle | Schritt 10, Bild-KI | Stammbaum |
| **Fehlt noch:** gemalte Hintergründe hinter dem Bildnis | vorhanden je Standgruppe (PA:17), passend zu 3D-Köpfen prüfen | Bildnisfach |

**3D-Köpfe später:** Ein eigenes 3D-Bild je Kopf kostet Rechenzeit. Vorschlag für den späteren Auftrag: nur das eine große Bildnis lebt, alle kleinen sind einmal aufgenommene Standbilder **[vermutet, zu messen]**. Muster für eine eigene kleine 3D-Welt ist die Vorschau im Charaktereditor (`KopfVorschau.cs`).

---

## 7. Schritte

**Alt und neu nebeneinander:** Das neue Fenster heißt `FamilieTischAnzeige` (zwei Ausgaben derselben Klasse). `--fensterneu=familie` schaltet beide ein. `FamilienAnzeige.cs` und `CharakterAnzeige*.cs` bleiben bis nach dem Umschalten unberührt.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Ansehen der Bilder **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 1 | **Rechenteile ohne Godot:** welche Reiter gelten, Reihenfolge der Hinweise, Vorauswahl der Kandidaten; Tests | `Familienblatt.cs`, `tests/…/FamilienblattTests.cs`, Testprojekt | 0,5 | niedrig | Testausgabe |
| 2 | **Leeres Fenster**, zwei Ausgaben, alle Öffner, 3D-Buch | `FamilieTischAnzeige.cs`, `Hauptszene.cs`, `Hauptszene.Buecher.cs`, `Hauptszene.Charakter.cs`, `STARTOPTIONEN.md` | 0,75 | **hoch:** über zehn Öffner, zwei Fenster zugleich | Familie und Person nebeneinander |
| 3 | **Personenspalte und Reiter „Person“** mit Werten und Zügen | `FamilieTischAnzeige.Person.cs` | 0,75 | mittel | Oberhaupt, Ehepartner, Kind |
| 4 | **Talente** mit Üben und Lehrschrift | `FamilieTischAnzeige.Person.cs` | 0,5 | mittel: kostet AP und Geld | vor und nach dem Üben; gesperrt |
| 5 | **Reiter „Haus“:** Kinder, Ausbildung, Erbe, Glaube, Heiligenduft | `FamilieTischAnzeige.Haus.cs` | 0,75 | mittel: Glaubenswechsel ist teuer | Haus mit drei Kindern |
| 6 | **Gesundheit** und Hinweise in der Kopfzeile | `FamilieTischAnzeige.Haus.cs` | 0,25 | niedrig | krank, Gift, Pest |
| 7 | **Brautschau** | `FamilieTischAnzeige.Brautschau.cs` | 0,75 | mittel | wirbt, bereit, nicht standesgemäß |
| 8 | **Lebensweg** | `FamilieTischAnzeige.Lebensweg.cs` | 0,5 | mittel: Knoten sind endgültig | freie Punkte; fremde Person |
| 9 | **Umgang:** Aktivitäten, Geheimnisse, Ratsherr, Spitzel | `FamilieTischAnzeige.Umgang.cs` | 0,75 | **hoch:** Erpressen und Anzeigen haben Folgen | Rivale und Ratsherr mit Geheimnis |
| 10 | **Stammbaum und Chronik** im neuen Kleid, „Urteil“ | `StammbaumAnzeige.cs`, `FamilieTischAnzeige.Chronik.cs` | 0,5 | mittel: gemeinsame Datei mit dem alten Fenster | vier Generationen; Chronik eines Rivalen |
| 11 | **Größen, enge Fassung, Tastatur, Leistung** | `FamilieTischAnzeige*.cs`, Theme | 0,5 | mittel | Bilderreihe aus Abschnitt 8 |
| 12 | **Umschalten** und Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, Spielbuch, Lexikon | 0,25 | mittel | jeder Öffner einmal |
| | **Summe** | | **6,75** | | |

- **PRs:** 1 bis 3 · 4 bis 6 · 7 · 8 bis 9 · 10 · 11 bis 12.
- **Fremde Bereiche:** keiner nötig.
- **Zu Schritt 10:** Der Stammbaum hat feste Maße (SB:23). Sie werden Eigenschaften, damit altes und neues Fenster ihn verschieden groß zeigen können. Das Aussehen der Karten wählt das Theme.
- **Zu Schritt 2:** Das 3D-Buch erkennt Reiterwechsel an einer Zahl. Das neue Fenster liefert dieselbe Zahl; mit sechs statt drei Reitern blättert es einfach öfter.

---

## 8. Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`. Grundaufruf: `--familie=1 --fensterneu=familie`.

| Prüfung | Startoptionen | Bestanden, wenn |
|---|---|---|
| Üben | `--charakter=oberhaupt` | Stern wächst, AP sinken, zweites Mal gesperrt |
| Werben bis zur Heirat | `--vermoegen=30000 --spulen=<Ticks>` | „Bereit“ steigt, „Heiraten“ erscheint, danach Reiter blass |
| Haus mit Kindern | `--charakter-ehe=1 --spulen=<Ticks>` | Ausbildung wählen, Erben einsetzen |
| Stress | `--entwickler=1 --stress=75 --charakter=oberhaupt` | Balken, Siegel, Tooltip mit Quellen |
| Züge | `--entwickler=1 --zug=<Kennung>` | Medaillon mit Tooltip |
| Geheimnis Rivale | `--entwickler=1 --geheimnis=Ehebruch:rivale --charakter=rivale` | vier Knöpfe, Betrag ändert den Grund sofort |
| Geheimnis Ratsherr | `--entwickler=1 --geheimnis=Ketzerei:ratsherr --charakter=ratsherr` | ohne „Erpressen“ mit Geld, mit Spitzel |
| Lebensweg | `--charakter=oberhaupt:lebensweg` | Pfad wechseln, Knoten lernen |
| Stammbaum, Chronik | `--stammbaum=stammbaum:rivale`, `--stammbaum=chronik` | Ziehen, Zoomen, Klick öffnet „Person“ |
| Zwei Fenster | Nadel an „Familie“, dann Porträt eines Ratsherrn | beide offen, Esc schließt das obere |
| 3D-Buch | `--innen=wohnhaus --buch=Familie` | Umblättern bei jedem Reiter |
| Krank bei offenem Fenster | `--entwickler=1`, Krankheit im Entwicklerfenster geben | Hinweis erscheint ohne neues Öffnen |
| Betrag tippen bei Tempo 4 | Geschenk „1“, warten, „50“ | im Feld steht 150 |

**Größen:** 1280 × 800, 1920 × 1080, 2560 × 1080, 3440 × 1440 mit 100 %; 1920 × 1080 mit 150 % und 200 %.

**Tests ohne Fenster:** Reihenfolge der Hinweise; Reiter je Person (Oberhaupt, Kind, Toter, Ratsherr, Kandidat); Vorauswahl der Brautschau bei Gleichstand immer gleich.

---

## 9. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| Eine der vielen Funktionen fehlt nach dem Umbau | mittel | Spieler findet sie nicht mehr | Tabellen 1.1 bis 1.7 sind die Abnahmeliste für Schritt 12 |
| Zwei Ausgaben stören sich (gleicher Schlüssel, gleiche Lage) | mittel | falsches Fenster schließt | eigene Schlüssel „Familie“ und „Charakter“ wie heute |
| Sechs Reiter sind bei 1280 × 800 zu eng | niedrig | Text abgeschnitten | je 150 Einheiten, zusammen 900 von etwa 1040 |
| Reiter im Fenster „Person“ wechseln je Person | mittel | springt | blass statt weg |

---

## 10. Fragen an dich

1. **Zwei Fenster, ein Aussehen.** Soll das eigene Haus in „Familie“ stehen und jede andere Person in „Person“, beide gleich aufgebaut? **Empfehlung: ja.** Dann kannst du dein Haus festhalten und daneben einen Ratsherrn ansehen.
2. **Personenspalte.** Sollen deine Leute links in jedem Reiter stehen, damit ein Klick die Person wechselt? **Empfehlung: ja.**
3. **Ahnen.** Reicht es, wenn frühere Oberhäupter nur noch im Stammbaum stehen? **Empfehlung: ja.**
4. **Holzschnitt.** Sollen Stammbaum und Chronik als „aufschlagbares Buch“ Holzschnitt-Bilder behalten dürfen? **Empfehlung: nein**, beide stehen im normalen Fenster; Holzschnitt bleibt dem 3D-Buch im Raum.
5. **Klick auf das Amt.** Soll er gleich den Rat beim eigenen Amt öffnen? Heute steht dort nur Text. **Empfehlung: ja**, ein kleiner neuer Verweis; er ist nicht eingeplant.
