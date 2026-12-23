# Einbauplan 6: Rat und Gericht

## Zusammenfassung

- **Empfehlung:** Ratskammer und Gerichtssaal werden **ein** Fenster mit fünf Reitern: „Ämter“, „Anträge“, „Kasse“, „Glaube“, „Gericht“. Überall gilt dasselbe Muster: links wählen, rechts das Blatt mit den Knöpfen.
- **Umfang:** 13 Schritte, 6,5 Stunden der Agenten **[geschätzt]**, nach den gemeinsamen Vorarbeiten aus der [Übersicht](README.md).
- **Alles zum Abstimmen an einer Stelle:** Heute stehen Statut und Wege im Reiter „Anträge“, Steuer, Bau und Fest im Reiter „Kasse“, der Stadtglaube in einem dritten. Künftig stehen alle offenen Anträge in „Anträge“.
- **Größter Gewinn an Ruhe:** Dieses Fenster hat heute den meisten sichtbaren Erklärtext aller sechs: 765 Wörter, Ziel 173 (Textentwurf, Teil 3).
- **Größtes Risiko:** Die Knöpfe haben schwere Folgen (Anklage, Bestechung, Spuren), und viele Regeln hängen am eigenen Amt. Jedes der sieben Ämter muss einzeln geprüft werden.
- **Beim Lesen gefunden:** Das Gericht zeigt eine Gebühr, die nicht immer stimmt; über das Pflastern lässt sich in der Ratskammer nicht abstimmen (Abschnitt 1.7).
- **Offen:** 5 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in der [Übersicht](README.md), Abschnitt 9.

**Kürzel:** **AB** `AmtBefugnisAnzeige.cs` · **CG** `CharakterAnzeige.Geheimnisse.cs` · **GE** `GerichtAnzeige.cs` · **HF** `Hauptszene.Faecher.cs` · **HM** `Hauptszene.Meldungen.cs` · **HS** `Hauptszene.cs` · **OB** `docs/bereiche/oberflaeche.md` · **RA** `RatAnzeige.cs` · **RB** `RatAnzeige.Baum.cs` · **RD** `RatAnzeige.Dom.cs` · **RG** `RathausGegenstaende.cs` · **RK** `RatAnzeige.Kasse.cs` · **RM** `game/scenes/rat_thema.tres` · **RN** `RatAnzeige.Antraege.cs` · **RT** `RathausTafel.cs` · **RZ** `RatBaumAnzeige.cs` · **SG** `src/Reichsgilde.Core/Justiz/Stadtgericht.cs` · **ST** `StimmrundeAnzeige.cs`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen. Maße des neuen Fensters sind Vorschläge.

---

## 1. Was die Fenster heute können und wohin es kommt

### 1.1 Öffnen und Kopf

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Taste R, Knopf „Rat“ am Rathaus, Brief | HS:1487-1490, HS:369, HM:439 | letzter Reiter der Sitzung, sonst „Ämter“ |
| Fach „Rat“: vier Wege | HF:170-173 | je der passende Reiter; „Anträge“ zeigt auch Steuer, Bau, Fest |
| Kurzübersicht im Rathaus: Kasse, Sitzung, Amt | RT:106-121, RT:68-75 | bleibt als Kurzübersicht, gleiche Wege |
| Räume und Gegenstände im Rathaus | HS:1604-1617, RG:21-28, HS:1623-1628 | gleiche Ziele, Gericht auf Reiter „Gericht“ |
| Gericht: Knopf am Rathaus, eigenes Amt | HS:382, HS:371 | Reiter „Gericht“ |
| Rat und Gericht zugleich offen halten | RA:80, GE:61 | geht im gemeinsamen Fenster nicht mehr (Frage 1) |
| Geltendes Fron- und Sklavenstatut | RA:120 | Plakette in der Kopfzeile, Name im Tooltip |
| Reiter verschwinden ohne Glauben oder Kasse | RA:123-125 | Reiter blass statt weg, damit nichts springt |
| Ergebnis eines Befehls mit Siegelklang | RA:103-107, GE:82-85 | Fußzeile, Klang bleibt |

### 1.2 Reiter „Ämter“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Laufbahn, laufende Bewerbung, zurückziehen | RB:50-55 | Hinweis in der Kopfzeile „Bewerbung: Zöllner“ mit Knopf „Zurückziehen“ |
| Ämterbaum: sieben Ämter, Seile, eigenes Amt golden, freie mit „?“ | RZ:34-90, RZ:124-211 | links, gleiche Anordnung, neues Kleid |
| Wer wählt, leuchtet beim Zeigen auf | RZ:257-266 | unverändert |
| Tastatur im Baum | RZ:132, RA:117 | unverändert |
| Amt: Stufe, Einkommen, Befugnis | RB:101-102 | Kopf des Blatts; Befugnis im Tooltip |
| Inhaber mit Wappen, Stand, Volk, Glaube | RB:119-136 | Bildnis im Blatt mit einer Zeile |
| Ratsherr: Haltung, Meinung mit Gründen | RB:143-147 | Balken der Meinung, Haltung als Zeichen |
| Beschenken mit Betrag, Verblassen, 1 AP | RB:149-163 | Mengenfeld und Knopf mit Siegel „Bestechung“ |
| Moschus schenken | RB:164-173 | kleiner Knopf daneben |
| Bewerben: Voraussetzungen erfüllt oder nicht, Prognose | RB:180-213 | Zeichen je Voraussetzung, großer Knopf, Prognose als Balken |
| Bewerberreihe mit Porträts, eigene Stimme, Vorgabe | RB:219-280 | Reihe unten im Blatt; die eigene Stimme trägt ein Siegel |

### 1.3 „Euer Amt“

| Amt | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Kein Amt: Liste aller Befugnisse | AB:35-43 | Tooltip an den Ämtern im Baum |
| Bürgermeister: freier Antrag, Gleichstand | AB:47-54 | Siegel „1 Antrag ohne AP“ im Blatt und im Reiter „Anträge“ |
| Kämmerer: ganzer Haushalt, Steuer ohne AP | AB:55-58 | Zeile im Blatt, Knopf zum Reiter „Kasse“ |
| Stadtrichter: Buße ändern | AB:59-65 | Zeile im Blatt, Knopf zum Reiter „Gericht“ |
| Stadthauptmann: Streife verlegen | AB:91-107 | fünf Felder (gleichmäßig und vier Viertel) statt Auswahlliste |
| Marktmeister: Steuer, Preise | AB:69-73 | Zeile im Blatt, Knopf zum Markt |
| Gefängniswärter: gegen Kaution freilassen | AB:110-130 | Liste im Blatt |
| Zöllner: zollfrei | AB:77-81 | Zeile im Blatt |
| Streife eines anderen Hauses | AB:86-87 | Zeile beim Amt „Stadthauptmann“ |

### 1.4 Reiter „Anträge“ und „Kasse“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Tagesordnung mit Antragsteller | RN:16-31 | „Anträge“ links, Gruppe „Liegt vor“ |
| Statut: vorliegender Antrag, Prognose, Stimme | RA:152-160 | Karte im Blatt |
| Statut: eigener Antrag mit Prognose je Wahl, 2 AP | RA:165-179 | „Anträge“ links, Gruppe „Neuer Antrag“ |
| Steuersatz, Bauvorhaben, Fest: vorliegend oder selbst stellen | RN:49-51, RN:103-177 | wie Statut, aus dem Reiter „Kasse“ hierher |
| „ohne AP“ für Bürgermeister und Kämmerer | RN:97-100, RN:42-47 | am Knopf |
| Wegbau: Wegekasse, vorliegender Antrag | RA:208-229 | „Anträge“ links; neuer Antrag wie heute über die Wegtafel, Knopf „Wege zeigen“ |
| Stimme: Dafür, Dagegen, Enthaltung, oder Grund | RA:273-292 | drei Knöpfe auf der Karte, die eigene mit Siegel |
| Regeln, wie Ratsherren stimmen | RA:181-182, RN:54-57 | Tooltip an der Prognose |
| Letzte Ratssitzung | RA:188-194 | „Anträge“ links, zugeklappte Gruppe |
| Letzte Sitzung im Ratssaal ansehen | RT:118-120 | bleibt in der Kurzübersicht (Frage 4) |
| Kasse: Stand, Steuersatz | RK:19-22 | „Kasse“, zwei Plaketten |
| Haushalt: alle Posten für den Kämmerer, sonst Summen | RK:23, RK:38-53 | Tabelle mit zwei Jahren |
| Bauten im Bau und fertig, Fest | RK:58-77 | „Kasse“ rechts, Balken mit Restzeit |

### 1.5 Reiter „Glaube“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Stadtglaube, Glaubenszins | RA:201-203 | links, mit Zeichen |
| Antrag zum Stadtglauben, Prognose, Stimme, eigener Antrag | RA:232-265 | als Antrag im Reiter „Anträge“; hier ein Knopf dorthin |
| Regel und Warnung vor Ketzerei | RA:266-269 | Warnung sichtbar, Regel im Tooltip |
| Domprediger: Inhaber, Amtszeit, Vorjahr | RD:37-41 | rechts oben mit Bildnis |
| Als Domprediger bewerben, Grund | RD:47-57 | Knopf im Blatt |
| Kandidaten mit Punkten, eigene Stimme | RD:59-91 | Bewerberreihe wie bei den Ämtern |

### 1.6 Reiter „Gericht“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Stadtrichter, Gerichtstag | GE:134-135 | Kopf der linken Liste |
| Regeln der Beweise, Warnung vor Bestechung | GE:136-139 | Warnung sichtbar am Knopf „Beschenken“, Regel im Tooltip |
| Beweisbuch je Haus: Zahl, Kraft, sicher ab | GE:144-153 | links ein Haus je Zeile mit Balken der Beweiskraft |
| Die letzten fünf Beweise, „… und n ältere“ | GE:173-176 | Blatt, Liste rollt und zeigt alle |
| Prognose vor der Anklage | GE:177-186 | Blatt, drei Richterköpfe mit Haken oder Kreuz |
| Razzia der eigenen Wache | GE:154-162 | Knopf im Blatt, nur mit Wache |
| Spitzel ansetzen, „ist angesetzt“ | GE:163-167 | Knopf im Blatt; danach Siegel in der Zeile |
| Anklage erheben mit Gebühr | GE:168-171 | großer Knopf im Blatt |
| Laufende Verfahren: Stand, Richter, Überzeugung | GE:205-227 | links Gruppe „Verfahren“, rechts die Richterbank |
| Richter beschenken | GE:222-223, GE:200 | Knopf am Kopf des Richters, Mengenfeld darunter |
| Buße bei Schuldspruch, als Stadtrichter ändern | GE:277-309 | Zeile mit „−“ und „+“ in Schritten wie heute |
| Eigene Spuren, Verjährung | GE:232-238 | links Gruppe „Unser Ruf“ |
| Ablass in einer fremden Kirche | GE:240-257 | Blatt „Unser Ruf“ |
| Beobachtet, Pranger | GE:258-261 | Hinweis in der Kopfzeile, Siegel in der Zeile |
| Letzter Gerichtstag | GE:264-270 | zugeklappte Gruppe |
| Kein Gericht im Spielstand | GE:125-129 | Reiter blass mit Grund |

### 1.7 Beim Lesen gefunden (nicht behoben)

1. **Falsche Gerichtsgebühr.** Das Gericht zeigt die Gebühr aus den Daten (GE:169). Abgerechnet wird sie mit dem Lebensweg des Hauses (SG:286, SG:394). Wer den Knoten „Rechtskundig“ gelernt hat (halbe Gebühr), sieht eine doppelt so hohe Zahl. Das Charakterfenster zeigt sie richtig (CG:133).
2. **Keine Stimme zum Pflastern.** Die Ratskammer zeigt den Antrag mit Prognose (RA:216-224), aber keine Knöpfe. Abstimmen geht nur in der Stimmrunde am Jahresende (ST:128). Das neue Fenster zeigt dort dieselben drei Knöpfe wie bei jedem Antrag.
3. **Knöpfe ohne Sperre.** „Spitzel ansetzen“ und „Anklage erheben“ sind auch ohne genug Geld anklickbar (GE:166-171); die Ablehnung kommt erst danach vom Kern (SG:372-381). Es gibt dafür keine Abfrage wie bei anderen Befehlen. **kern** müsste zwei kleine ergänzen (Schritt 1).
4. **Anzeige veraltet.** Beide Fenster bauen sich nur beim Öffnen, nach einem Befehl und zum Jahreswechsel auf (RA:111, GE:119). Stellt ein anderes Haus inzwischen einen Antrag, fehlt er im offenen Fenster.

---

## 2. Aufteilung

1240 × 640 Einheiten wie das Marktfenster.

### 1920 × 1080, Reiter „Ämter“

```
┌─ Rat und Gericht ─[Bewerbung: Zöllner <Zurückziehen>]─ [Statut B] [Sitzung 3:20] ── (n)(?)(x) ┐
│ [ÄMTER][Anträge 2][Kasse][Glaube][Gericht (!)]                                                │
│ ┌ Ämterbaum ─────────────────────────────────┐ ┌ Zöllner · 150 im Jahr ─────────────────────┐ │
│ │            [ Bürgermeister ]               │ │ ┌───────────┐ Veit Holzer, Ratsherr        │ │
│ │            /               \               │ │ │  BILDNIS  │ Meinung  ----|##-- +12       │ │
│ │  [ Stadtrichter ]    [ Kämmerer ]          │ │ │ 160 x 200 │ Haltung  (B)                 │ │
│ │         |                  |               │ │ └───────────┘ [ - ][200][ + ] <Schenken>(!)│ │
│ │  [ Stadthauptmann ]  [ Marktmeister ]      │ ├────────────────────────────────────────────┤ │
│ │         |                  |               │ │ (v) Stand  (v) Vermögen  (x) Es fehlt 1 AP │ │
│ │  [ Gefängniswärter ] [ ZÖLLNER ]           │ │ Prognose ####---  2 von 5, nötig 3         │ │
│ │                                            │ │ < BEWERBEN · 1 AP >                        │ │
│ │                                            │ ├────────────────────────────────────────────┤ │
│ │                                            │ │ Bewerber  [Kopf (o)] [Kopf] [Kopf]         │ │
│ └────────────────────────────────────────────┘ └────────────────────────────────────────────┘ │
│ Fußzeile: letzte Meldung                                                                      │
└───────────────────────────────────────────────────────────────────────────────────────────────┘
   Namen und Zahlen sind Beispiele.   (o) = Siegel „eigene Stimme“   (!) = Wachssiegel
```

**Reiter „Anträge“:** links „Liegt vor“, „Neuer Antrag“, „Letzte Sitzung“; rechts eine Karte mit Text, Prognose und drei Stimmknöpfen oder der Auswahl für den eigenen Antrag.
**Reiter „Gericht“:**

```
│ ┌ Häuser ────────────────────────┐ ┌ Haus Eisenbart ─────────────────────────────────────────┐ │
│ │ v Beweise                      │ │ Beweise 2   Kraft 20, sicher ab 25  ##########---       │ │
│ │ [W] Eisenbart   ######--   2   │ │  · Einbruch, Zeuge                                      │ │
│ │ [W] Brendel     ###-----   1(S)│ │  · Schmuggel, Spitzel                                   │ │
│ │ v Verfahren (1)                │ │ Prognose  [Vorsitz (v)] [Schöffe (v)] [Schöffe (x)]     │ │
│ │ [W] Brendel gegen uns (!)      │ │                                                         │ │
│ │ v Unser Ruf                    │ │ <Spitzel 300·1 AP>  <Razzia·2 AP>  <ANKLAGE 100·2 AP>   │ │
│ │ 2 Taten                        │ │                                                         │ │
│ │ > Letzter Gerichtstag          │ │                                                         │ │
│ └────────────────────────────────┘ └─────────────────────────────────────────────────────────┘ │
```

### 1280 × 800

Gleiche Aufteilung, 1240 × 640 Einheiten von 1600 × 1000.

```
┌───────────────────────── Zeitleiste ────────────────────────┐
│   ┌ Rat und Gericht ─ Hinweis ─ Plaketten ─ (n)(?)(x) ┐     │
│   │ Baum 624 × 402      │ Blatt 540 breit             │     │
│   │ passt ohne Rollen   │ Bildnis, Bewerben, Bewerber │     │
│   └───────────────────────────────────────────────────┘     │
├──────────────────────────── Lade ───────────────────────────┤
```

**Enge Fassung:** Der Baum wird eine Liste der sieben Ämter nach Stufe, Liste und Blatt liegen hintereinander.

**Platz:** Der Baum hat zwei Spalten und vier Reihen. Mit den heutigen Knoten (300 × 84, Abstand 24 und 22, RM:459-462) sind das 624 × 402 Einheiten, gerechnet. Es bleiben rund 540 für das Blatt.

---

## 3. Sichtbar und im Tooltip

| Immer sichtbar | Wandert in den Tooltip |
|---|---|
| Amt, Inhaber, Einkommen, Meinung | Befugnis, Volk, Stand, Glaube, wer wählt |
| Was für die Bewerbung fehlt | was erfüllt ist, im Einzelnen |
| Prognose als Zahl, nötige Mehrheit | wie Ratsherren stimmen |
| Eigene Stimme als Siegel, Frist | Vorgabe, bis wann änderbar |
| Kosten eines Antrags in Geld und AP | Wirkung, Bauzeit, Ansehen |
| „Kasse zahlt nicht“: Deckung fehlt | Posten der Einnahmen und Ausgaben |
| **Warnung: Geschenk an Ratsherren ist Bestechung** | welche Spur entsteht |
| Beweiskraft, „sicher ab 25“ | Rechenregel, Einfluss der Meinung |
| Gebühr, Kosten, AP | was Spitzel und Razzia finden können |
| **Warnung: Ketzerei, Pranger, beobachtet** | Dauer und Folgen im Einzelnen |

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| **Leer:** kein Antrag | Gruppe „Liegt vor“ mit „Kein Antrag“ |
| **Leer:** keine Beweise | Balken leer, Anklage gesperrt „Keine Beweise“ |
| **Leer:** kein Bewerber | „Kein Bewerber“, Inhaber bleibt |
| **Gesperrt:** nicht im Rat | „Neuer Antrag“ sichtbar, Knöpfe grau, „Nur im Rat“ |
| **Gesperrt:** im Kerker, erloschen | Hinweis in der Kopfzeile, alle Knöpfe grau, Grund aus dem Kern |
| **Gesperrt:** nur Summen | Haushalt mit drei Zeilen, Zeichen „Kämmerer sieht mehr“ |
| **Warnung:** Bestechung | Siegel am Knopf, immer sichtbar |
| **Warnung:** Verfahren gegen uns | Siegel am Reiter „Gericht“, Hinweis mit Knopf „Ansehen“ |
| **Stimmrunde läuft** | Hinweis „Abstimmen bis 23 Uhr“ mit Restzeit; der Reiter „Anträge“ zeigt die offene Zahl |
| **Viele Einträge** | klappbare Gruppen; Beweise rollen im Blatt |
| **Stadt ohne Kasse, Glauben oder Gericht** | Reiter blass, Tooltip nennt den Grund |
| **Amt wechselt zum Jahreswechsel** | Baum frischt auf, gewähltes Amt bleibt gewählt |

---

## 5. Klickwege

Die drei häufigsten Aufgaben sind **[vermutet]**, die Klicks heute aus dem Code gezählt. Ausgangspunkt: Stadtansicht.

| Aufgabe | heute | neu |
|---|---|---|
| Um ein Amt bewerben | R → Amt im Baum → „Bewerben“: **3** | **3** |
| Über einen Antrag zu Steuer, Bau oder Fest abstimmen | R → „Kasse“ → weit nach unten rollen → „Dafür“: **3** und rollen | R → „Anträge“ → „Dafür“: **3**, der erste offene Antrag ist vorgewählt |
| Einen Spitzel ansetzen | Rathaus anklicken → „Gericht“ → „Spitzel ansetzen“: **3** | R → „Gericht“ → Haus → „Spitzel“: **4**, beim vorgewählten Haus **3** |

Vorgewählt ist im Gericht das Haus mit der größten Beweiskraft ohne Verfahren, sonst das erste.

---

## 6. Bausteine

| Baustein | Herkunft | Nutzung hier |
|---|---|---|
| Fenster, Kopfzeile, Nadel, enge Fassung | Marktplan, Schritt 3; Vorarbeit V1 | Hülle |
| Hinweis mit Handlungsknopf, Fußzeile | Vorarbeit V2 | Bewerbung, Stimmrunde, Verfahren |
| Klappbare Zwischenzeile | Vorarbeit V3 | Anträge, Gericht |
| Reiter, Balken, Auswahlfeld | Vorarbeit V4 | fünf Reiter, Prognose, Beweiskraft |
| Bildnisfach | Vorarbeit V5 | Inhaber, Bewerber, Richter |
| Mengenfeld | Marktplan, Schritt 6 | Geschenke |
| Ämterbaum | vorhanden (RZ:22) | neues Kleid für Knoten und Seile |
| **Fehlt noch:** Karte „Antrag“ mit Prognose und drei Stimmknöpfen | Schritt 6 dieses Plans | Anträge **und** Stimmrunde |
| **Fehlt noch:** Zeichen Waage, Haltung A, B und C (die drei Statute), Haken, Kreuz | Vorarbeit V6 | überall |

**Eigenes Theme:** Die Ratskammer nutzt heute `rat_thema.tres` (RA:59). Das neue Fenster nimmt das gemeinsame Fenster-Theme. `rat_thema.tres` bleibt für Kurzübersicht, Ratssitzung und Stimmrunde, bis auch sie umgestellt sind.

**Nicht Teil dieses Plans:** die Kurzübersicht am Rathaus mit „Aufsteigen“ (HS:2039-2062) und die sichtbare Ratssitzung mit Spruchband und Ratsbuch. Beide bleiben, wie sie sind.

---

## 7. Schritte

**Alt und neu nebeneinander:** Das neue Fenster heißt `RathausTischAnzeige`. `--fensterneu=rat` schaltet es ein und lenkt auch die Wege zum Gericht um. `RatAnzeige*.cs` und `GerichtAnzeige.cs` bleiben bis dahin unberührt.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Ansehen der Bilder **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 1 | **Rechenteile ohne Godot:** kurze Prognose, Vorauswahl, Gruppen; Tests. Kern (von **kern**): Sperrgrund für Spitzel und Anklage | `Ratsblatt.cs`, `tests/…/RatsblattTests.cs`, Testprojekt; `Justiz/Stadtgericht.cs` | 0,5 | niedrig | Testausgabe |
| 2 | **Leeres Fenster** mit fünf Reitern, Schalter, alle Öffner | `RathausTischAnzeige.cs`, `Hauptszene.cs`, `Hauptszene.Rat.cs`, `STARTOPTIONEN.md` | 0,5 | mittel: Wege aus Rathaus, Lade, Taste, Brief | jeder Reiter leer |
| 3 | **Ämterbaum** im neuen Kleid | `RatBaumAnzeige.cs`, Theme | 0,5 | mittel: gemeinsame Datei mit dem alten Fenster | besetzt, eigenes, freies Amt |
| 4 | **Blatt des Amts:** Bewerben, Prognose, Bewerber, Stimme | `RathausTischAnzeige.Amt.cs` | 0,75 | mittel | erfüllt, nicht erfüllt, beworben |
| 5 | **Ratsherr und eigenes Amt:** Geschenke, sieben Befugnisse | `RathausTischAnzeige.Amt.cs` | 0,5 | mittel: jedes Amt anders | sieben Bilder, je Amt eins |
| 6 | **Anträge:** Karte, Stimme, neuer Antrag, Tagesordnung | `Antragskarte.cs`, `RathausTischAnzeige.Antraege.cs` | 0,75 | **hoch:** sechs Arten mit eigenen Regeln | je Art vorliegend und neu |
| 7 | **Kasse** | `RathausTischAnzeige.Kasse.cs` | 0,25 | niedrig | als Kämmerer und ohne Amt |
| 8 | **Glaube und Dom** | `RathausTischAnzeige.Glaube.cs` | 0,5 | niedrig | freies und besetztes Amt des Dompredigers |
| 9 | **Gericht I:** Häuser, Beweise, Spitzel, Razzia, Anklage | `RathausTischAnzeige.Gericht.cs` | 0,75 | **hoch:** Anklage lässt sich nicht zurücknehmen | mit und ohne Beweise |
| 10 | **Gericht II:** Verfahren, Buße, Ruf, Ablass, letzter Gerichtstag | `RathausTischAnzeige.Gericht.cs` | 0,5 | mittel | Verfahren als Kläger, Beklagter, Richter |
| 11 | **Stimmrunde** nutzt die Karte | `StimmrundeAnzeige.cs` | 0,25 | mittel: Die Zeit steht, solange sie offen ist | Stimmrunde mit drei Punkten |
| 12 | **Größen, enge Fassung, Tastatur, Leistung** | `RathausTischAnzeige*.cs`, Theme | 0,5 | mittel | Bilderreihe aus Abschnitt 8 |
| 13 | **Umschalten** und Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, Spielbuch, Lexikon | 0,25 | mittel | jeder Öffner einmal |
| | **Summe** | | **6,5** | | |

- **PRs:** 1 bis 3 · 4 bis 5 · 6 · 7 bis 8 · 9 bis 10 · 11 · 12 bis 13.
- **Fremde Bereiche:** kern (zwei Sperrgründe). Ohne sie bleibt das heutige Verhalten: Der Knopf ist frei, der Kern lehnt ab.
- **Sechs Arten von Anträgen:** Statut, Stadtglaube, Pflaster, Steuersatz, Bauvorhaben, Fest. Sie haben im Kern verschiedene Befehle (ST:124-130); die Karte bekommt nur Text, Prognose, Grund und drei Aktionen.

---

## 8. Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`. Grundaufruf: `--rat=1 --fensterneu=rat`.

| Prüfung | Startoptionen | Bestanden, wenn |
|---|---|---|
| Jedes Amt | `--amt=<Amt>` für alle sieben, Leerzeichen als `_` | Befugnis und Knopf stimmen |
| Bewerben, zurückziehen | `--aufsteigen=1 --vermoegen=30000` | Hinweis erscheint, geht wieder weg, AP bleiben verbraucht |
| Beschenken | `--rat=aemter --ratamt=<Amt eines Ratsherrn>` | Siegel sichtbar, Meinung steigt, Spur im Reiter „Gericht“ |
| Antrag stellen und stimmen | `--amt=Bürgermeister --antrag=bau:brunnen,fest --kasse=5000` | beide unter „Liegt vor“, Stimme trägt Siegel |
| Stimme zum Pflastern | Antrag über die Wegtafel | drei Knöpfe, Stimme gilt in der Stimmrunde |
| Kasse | `--amt=Kämmerer --rat=kasse`, danach ohne Amt | alle Posten, dann nur Summen |
| Gericht | `--gericht=1` | öffnet Reiter „Gericht“ |
| Anklage | Beweis nötig: `--entwickler=1 --geheimnis=Schulden:rivale` reicht nicht **[vermutet]** | siehe Testhilfe |
| Stimmrunde | `--sitzung=1 --aufsteigen=1 --vermoegen=30000 --startstunde=6` | Karte, „Fertig“, danach Ratssitzung |
| Antrag eines Rivalen bei offenem Fenster | warten | erscheint ohne neues Öffnen, Auswahl bleibt |
| Betrag tippen bei Tempo 4 | „2“, warten, „50“ | im Feld steht 250 |
| Tastatur im Baum | Tab, Pfeile, Enter | Knoten wählen, Kamera steht still |

**Größen:** 1280 × 800, 1920 × 1080, 2560 × 1080 mit 100 %; 1920 × 1080 mit 150 % und 200 %.

**Tests ohne Fenster:** Kurze Prognose sagt „angenommen“ genau dann, wenn der Kern es sagt; Vorauswahl bei Gleichstand immer gleich; gezeigte Gebühr gleich der Änderung der Kasse nach der Anklage.

**Es fehlt eine Testhilfe:** Für Beweise, Verfahren und Gefangene gibt es keine Startoption; der Punkt steht schon unter „Offen“ (OB:24). Vorschlag: `--verfahren=<Kläger>:<Beklagter>`, braucht eine Hilfe im Kern. Ohne sie sind Schritte 9 und 10 nur teilweise prüfbar.

---

## 9. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| Verfahren lassen sich nicht vorführen | hoch | Fehler fallen erst im Spiel auf | Testhilfe vor Schritt 9 bestellen |
| Ein Klick klagt aus Versehen an | niedrig | Geld und AP weg, Streit mit dem Haus | großer Knopf nur im Blatt des Hauses; Rückfrage ist Frage 3 |
| Baum im neuen Kleid ändert auch das alte Fenster | mittel | altes Fenster sieht anders aus | Typen im Theme je Fenster getrennt |
| Zu viele Reiter und Plaketten im Kopf | mittel | Kopf bricht um | Hinweis kürzt zuerst, dann die Plaketten |

---

## 10. Fragen an dich

1. **Ein Fenster statt zwei.** Sollen Rat und Gericht zusammen in einem Fenster stehen? Dann lassen sie sich nicht mehr nebeneinander legen. **Empfehlung: ja**, beide gehören zum Rathaus, und das Gericht ist endlich über die Taste R erreichbar.
2. **Alle Anträge an einer Stelle.** Sollen Steuer, Bau, Fest und Stadtglaube in den Reiter „Anträge“ wandern? **Empfehlung: ja**, „Kasse“ und „Glaube“ zeigen dann nur noch, was gilt.
3. **Anklage.** Soll vor „Anklage erheben“ eine kurze Rückfrage kommen? Heute gibt es keine. **Empfehlung: ja**; sie ist nicht eingeplant.
4. **Letzte Sitzung ansehen.** Soll der Knopf auch hier stehen und nicht nur am Rathaus? **Empfehlung: ja**, in der Gruppe „Letzte Sitzung“; er ist nicht eingeplant.
5. **Bestechung.** Soll das Siegel am Geschenk immer zu sehen sein, auch wenn du die Regel längst kennst? **Empfehlung: ja**, die Spur kann vor Gericht führen.
