# Einbauplan 5: Wohnhaus

## Zusammenfassung

- **Empfehlung:** Aus der schmalen Tafel mit fünf Reitern und dem getrennten Einrichtungsbaum wird **ein** Fenster mit drei Reitern: „Haus“, „Handwerk“, „Geld“. Die Einrichtung steht gleich im Reiter „Haus“.
- **Umfang:** 8 Schritte, 3 Stunden der Agenten **[geschätzt]**, nach den gemeinsamen Vorarbeiten aus der [Übersicht](README.md).
- **Zwei Reiter entfallen**, ohne dass etwas verloren geht: „Familie“ und „Hinterzimmer“ enthalten heute nur einen Satz und einen Knopf. Beide werden Knöpfe im Reiter „Haus“.
- **Größtes Risiko:** Die Tafel erscheint heute auch **von selbst**, beim Klick auf das Haus und im Kontor. Mit 1240 × 640 würde sie den Raum verdecken und den Doppelklick zum Hineingehen stören. Das braucht eine neue Regel (Abschnitt 5, Frage 1).
- **Mitnutzen:** Drei Texte dieser Datei erscheinen auch in der Lade und im Charakterfenster. Sie ziehen zuerst in eine eigene Datei um.
- **Offen:** 5 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in der [Übersicht](README.md), Abschnitt 9.

**Kürzel:** **CS** `CharakterAnzeige.Seite.cs` · **FT** `game/scenes/fenster_thema.tres` · **HF** `Hauptszene.Faecher.cs` · **HL** `Hauptszene.Lade.cs` · **HM** `Hauptszene.Meldungen.cs` · **HS** `Hauptszene.cs` · **OB** `docs/bereiche/oberflaeche.md` · **SA** `Stadtansicht.cs` · **TB** `TalentbaumAnsicht.cs` · **WB** `WohnhausBaumAnzeige.cs` · **WH** `WohnhausAnzeige.cs` · **WJ** `game/daten/wirtschaft.json`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen. Maße des neuen Fensters sind Vorschläge.

---

## 1. Was die Tafel heute kann und wohin es kommt

### 1.1 Öffnen und Kopf

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Klick auf das eigene Wohnhaus in der Stadt | HS:1721-1733 | siehe Abschnitt 5 |
| Von selbst im Kontor des Hauses | HS:1726, HS:1644 | siehe Abschnitt 5 |
| Gegenstände im Raum: Bauplan, Werkzeug, Geld | HS:1594-1596 | Reiter „Haus“, „Handwerk“, „Geld“ |
| Truhe: Einrichtung | HS:1593 | Reiter „Haus“ |
| Fach „Talentbaum“ im Wohnhaus | HF:311-312 | Reiter „Haus“ |
| „Zum Wohnhaus“ aus dem Hinterzimmer, „Hinsehen“ in Meldungen | HS:387, HM:345 | unverändert |
| Wappen, Name, Stand, Amt | WH:264-265 | Kopfzeile |
| Fünf Reiter, verschieden hoch | WH:19, OB:23 | drei Reiter, feste Größe |

### 1.2 Reiter „Haus“ und Einrichtung

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Weg zum nächsten Stand, Bankrott, Kerker | WH:221-230 | Zeile „Stand“; Bankrott, Kerker und „Aufstieg möglich“ als Hinweis in der Kopfzeile |
| Stufe des Wohnhauses, Ansehen, Unterhalt | WH:396-398 | Bild des Hauses mit Name; zwei Plaketten |
| Instandsetzung nach dem Brand mit Restzeit | WH:394-397 | Siegel am Bild, Restzeit sichtbar |
| Regeln und Hauswert | WH:399-402 | Tooltip am Bild |
| Ausbauen mit Preis, Sperrgrund, Bauzeit, laufender Ausbau | WH:412-429 | großer Knopf unter dem Bild; beim Bau ein Balken mit Restzeit |
| Nur als Neubau (Stadtpalais, Stadthof): kein Knopf | WH:414-416 | Knopf „Neu bauen“ gesperrt mit Hinweis auf das Fach „Bauen“ (Frage 4) |
| Hauswächter anstellen, entlassen, Kosten im Jahr | WH:404-410 | Stück „Hauswächter“ im Baum, dort auch entlassen |
| „Einrichtung …“ öffnet den Baum | WH:106-108 | entfällt: der Baum steht im Reiter |
| Einrichtungsbaum: acht Stücke, Zustand, Preis, Linien | WB:49-57, TB:73-99 | rechte Hälfte des Reiters |
| Tooltip eines Stücks mit Wirkung, Preis, Voraussetzung | TB:151-165 | unverändert |
| Stück kaufen | WB:61-69 | unverändert, Klick auf das goldene Stück |
| Bargeld über dem Baum | TB:60 | Plakette in der Kopfzeile |
| Zeichenerklärung der Farben | TB:68 | „?“ in der Kopfzeile |
| Räume anbauen: Hinterzimmer, Bibliothek, mit Rückfrage „Endgültig“ | WH:443-492 | zwei Karten unter dem Bild; Rückfrage in der Karte |
| Aktionspunkte und Bonus | WH:271-278 | Tooltip der AP in der Lade und im Fenster „Familie“ (dort schon heute); hier entfällt die Zeile (Frage 3) |
| Statut, „es wird gearbeitet“, Pest | WH:279-281 | Statut im Fenster „Rat“; Pest als Hinweis; „gearbeitet / Feierabend“ entfällt, die Zeitleiste zeigt den Tag (Frage 3) |

### 1.3 Reiter „Familie“ und „Hinterzimmer“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Ein Satz zur Familie | WH:239-252 | Tooltip am Knopf „Familie“ |
| Knopf zum Familienbuch | WH:118-120 | Knopf im Reiter „Haus“ |
| Satz und Knopf „Ins Hinterzimmer“ | WH:160-163, WH:294-297 | Karte „Hinterzimmer“: angebaut mit Knopf „Hineingehen“, sonst „Anbauen“ |
| Haus ohne Hinterzimmer (Neubau-Probe) | WH:292-293 | Karte gesperrt mit Grund |

### 1.4 Reiter „Handwerk“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Beherrschte Berufe mit Bonus des Volkes | WH:309 | Liste links, Gruppe „Gelernt“ |
| Neuen Beruf wählen und erlernen, Lehrgeld, 4 AP, Sperrgrund | WH:311-334 | Liste links, Gruppe „Noch fremd“; Knopf im Blatt |
| Meistergrad und Erfahrung je Beruf | WH:356-361 | Blatt: Grad als Siegelreihe, Erfahrung als Balken |
| Prüfung ablegen mit Gebühr, AP, Sperrgrund | WH:364-370 | großer Knopf im Blatt |
| Was der nächste Grad bringt | WH:372-378 | Zeile im Blatt |

### 1.5 Reiter „Geld“

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Bargeld, Warnfarbe bei Schulden | WH:288-289 | große Zahl links |
| Zusammensetzung des Reinvermögens | WH:213-218 | vier Zeilen mit Zahlen: Bargeld, Verliehen, Wohnhaus, Schulden |
| Laufender Kredit: Geber, Rest, Zins, Rate, Ablösen | WH:515-528, WH:154 | Blatt rechts mit Knopf „Ablösen“ |
| Pfändung bei Geldmangel | WH:525-526 | Siegel, wenn das Bargeld für die nächste Rate nicht reicht; Regel im Tooltip |
| Geldleiher mit Zins und Höchstbetrag | WH:552-553 | Liste statt Aufklappliste |
| Betrag, Laufzeit, „leihen“ mit AP und Sperrgrund | WH:555-568, WH:502 | Mengenfeld, fünf kleine Knöpfe für die Jahre, großer Knopf |
| Wucher-Warnung | WH:567 | Siegel an der Zeile des Geldleihers |
| Niemand verleiht Geld | WH:547-551 | leerer Zustand |

### 1.6 Texte, die andere Fenster mitnutzen

| Text | Fundstelle | auch in |
|---|---|---|
| Weg zum nächsten Stand | WH:221 | HL:325, HL:336, CS:121 |
| Reinvermögen | WH:213 | HL:194, CS:122 |
| Was AP kosten | WH:233 | HL:354, CS:125 |
| Satz zur Familie | WH:239 | nur hier |

### 1.7 Beim Lesen gefunden (nicht behoben)

1. **AP-Text passt nicht zu den Daten.** Er steht fest im Code und sagt, Personal koste keine AP (WH:233-236). Befördern kostet 1 (WJ:46); Kredit, Glaubenswechsel, Razzia und andere fehlen in der Aufzählung (WJ:33-47). Vorschlag: Der Text wird aus den Daten gebaut (Schritt 1).
2. **Wirkung der Räume steht fest im Code** (WH:432-437), der Wert steht in den Daten. Ändert **kern** ihn, stimmt der Satz nicht mehr. Gleiche Lösung.

---

## 2. Aufteilung

1240 × 640 Einheiten wie das Marktfenster.

### 1920 × 1080, Reiter „Haus“

```
┌─ [Wappen] Haus Brandt · Bürger ──[(!) Pest: 20 % der Leute fehlen]── [Münze 4.210] ─ (n)(?)(x) ┐
│ [HAUS][Handwerk][Geld]                                                                         │
│ ┌ Bürgerhaus ─────────────────────┐ ┌ Einrichtung ──────────────────────────────────────────┐  │
│ │ ┌─────────────────────────────┐ │ │                Haushalt      Ansehen       Schutz     │  │
│ │ │                             │ │ │ Fachwerkhaus  [Apotheke]    [Wappen]     [Wächter]    │  │
│ │ │   BILD DES HAUSES  380x180  │ │ │                vorhanden      250          60/Jahr    │  │
│ │ │                             │ │ │                               │                       │  │
│ │ └─────────────────────────────┘ │ │ Bürgerhaus    [Vorrat]      [Stube]      [Riegel]     │  │
│ │ [Ansehen +2] [Unterhalt 30]     │ │                 400           700          150        │  │
│ │ < AUSBAUEN zum Steinhaus 4.000 >│ │                  │                           │        │  │
│ │                                 │ │ Steinhaus     [Küche]                    [Hofhund]    │  │
│ │ [Hinterzimmer] <Hineingehen>    │ │  gesperrt      900                         350        │  │
│ │ [Bibliothek]   kein Platz frei  │ │                                                       │  │
│ │ < Familie >                     │ │                                                       │  │
│ └─────────────────────────────────┘ └───────────────────────────────────────────────────────┘  │
│ Fußzeile: letzte Meldung                                                                       │
└────────────────────────────────────────────────────────────────────────────────────────────────┘
   Preise aus den Daten, soweit dort genannt; Wächter und Geld sind Beispiele.
```

**Reiter „Handwerk“:** links die zehn Berufe in den Gruppen „Gelernt“ und „Noch fremd“, rechts das Blatt mit Grad, Erfahrung, Nutzen und Knopf.
**Reiter „Geld“:** links Bargeld und Reinvermögen, rechts entweder der laufende Kredit oder die Liste der Geldleiher mit Betrag und Laufzeit.

### 1280 × 800

Gleiche Aufteilung, 1240 × 640 Einheiten von 1600 × 1000.

```
┌───────────────────────── Zeitleiste ────────────────────────┐
│   ┌ Haus Brandt ─ Hinweis ─ Geld ───────── (n)(?)(x) ┐      │
│   │ Haus 420 breit   │ Einrichtung 740 breit         │      │
│   │ Bild 380 × 180   │ 3 × 3 Felder, je 200 × 140    │      │
│   │ Knöpfe, Räume    │ passt ohne Rollen             │      │
│   └──────────────────────────────────────────────────┘      │
├──────────────────────────── Lade ───────────────────────────┤
```

**Enge Fassung:** Das Bild des Hauses entfällt, Haus und Einrichtung werden zwei Reiter, der Baum rollt.

**Platz:** Der Baum hat höchstens ein Stück je Feld (acht Stücke auf neun Felder, gezählt aus `wirtschaft.json`). Heute ist er 880 Einheiten breit (FT:502), die Stücke selbst 120 (FT:503); 740 reichen **[geschätzt]**.

---

## 3. Sichtbar und im Tooltip

| Immer sichtbar | Wandert in den Tooltip |
|---|---|
| Name und Stufe des Hauses, Ansehen, Unterhalt | Regeln zum Stand, Hauswert |
| Preis des Ausbaus, Restzeit beim Bau | Ansehen und Unterhalt der nächsten Stufe, Bauzeit |
| Preis und Zustand jedes Stücks | Wirkung, Voraussetzung, Rechnung |
| „endgültig“ beim Anbauen, Preis | was der Raum erlaubt |
| Grad, Erfahrung, Gebühr, AP | wie Erfahrung entsteht |
| Lehrgeld und Bonus des Volkes | Beschreibung des Berufs |
| Bargeld, Schulden, Rate am Jahresende | Regel zu Reinvermögen, Pfändung |
| Zins, Höchstbetrag, Siegel bei Wucher | warum ein Wucherzins nützt oder schadet |

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| **Leer:** kein Geldleiher in der Stadt | Pergament „Niemand verleiht Geld“ |
| **Gesperrt:** Ausbau | Knopf grau, „Es fehlen 1.200“ oder „Erst Patrizier werden“; Grund aus dem Kern |
| **Gesperrt:** Stück im Baum | grau (Stufe fehlt), rotbraun (Geld fehlt oder Umbau), wie heute |
| **Bau läuft** | Balken mit Restzeit statt des Knopfs, gleicher Platz |
| **Warnung:** nach dem Brand | Siegel, „ohne Ansehen, noch 3:20 Std.“ |
| **Warnung:** Bankrott, Kerker, erloschen | Hinweis in der Kopfzeile, alle Knöpfe grau |
| **Warnung:** Rate nicht gedeckt | Siegel im Reiter „Geld“ und am Reiter selbst |
| **Höchster Grad, höchste Stufe** | voller Balken, kein Knopf, Platz bleibt |
| **Viele Einträge** | zehn Berufe in zwei klappbaren Gruppen; ein Haus kann mehrere beherrschen |
| **Alter Spielstand** ohne Wohnhaus-Regeln | nur Bild und Name; Reiter „Handwerk“ ohne Grade |

---

## 5. Wann das Fenster aufgeht

Heute öffnet der **erste** Klick auf das eigene Haus sofort die Tafel, der **zweite** (Doppelklick) schließt sie und geht hinein (SA:1395-1401, HS:476). Ein Fenster von 1240 × 640 liegt fast immer über dem Haus. Der zweite Klick trifft dann das Fenster und nicht mehr das Haus **[vermutet, zuerst zu prüfen]**. Im Kontor steht die Tafel ungefragt im Raum.

**Vorschlag:**

| Weg | neu |
|---|---|
| Klick auf das Haus in der Stadt | kleine Kurzübersicht neben der Maus wie bei Betrieben, mit „Hineingehen“ und „Wohnhaus“ |
| Doppelklick | geht hinein wie heute |
| Kontor | nichts öffnet sich von selbst; Bauplan, Werkzeug, Geld und Truhe öffnen das Fenster |
| Fach „Talentbaum“ im Wohnhaus, Brief, Meldung | öffnet gleich das Fenster |

Die Kurzübersicht nutzt die vorhandene Tafel der Auswahl, die schon für andere Häuser Text und „Hineingehen“ zeigt (HS:1763, HS:1739-1742). Das kostet beim Weg über die Karte einen Klick mehr. Frage 1.

---

## 6. Klickwege

Die drei häufigsten Aufgaben sind **[vermutet]**, die Klicks heute aus dem Code gezählt. Ausgangspunkt: Stadtansicht mit dem Haus im Bild.

| Aufgabe | heute | neu |
|---|---|---|
| Ein Stück Einrichtung kaufen | Haus → „Einrichtung …“ → Stück: **3** | Haus → „Wohnhaus“ → Stück: **3** |
| Meisterprüfung ablegen | Haus → „Handwerk“ → „Prüfung“: **3** | Haus → „Wohnhaus“ → „Handwerk“ → „Prüfung“: **4** |
| Wohnhaus ausbauen | Fach „Bauen“ → „Wohnhaus ausbauen“: **2** (HF:138-140) | unverändert **2**; über das Haus **3** |

Der Reiter merkt sich den letzten Stand der Sitzung. Dann sind es bei der Prüfung meist 3.

---

## 7. Bausteine

| Baustein | Herkunft | Nutzung hier |
|---|---|---|
| Fenster, Kopfzeile, Nadel, enge Fassung | Marktplan, Schritt 3; Vorarbeit V1 | Hülle |
| Hinweis mit Handlungsknopf, Fußzeile | Vorarbeit V2 | Aufstieg, Pest, Kerker |
| Klappbare Zwischenzeile | Vorarbeit V3 | Berufe |
| Reiter, Balken | Vorarbeit V4 | drei Reiter, Bau, Erfahrung |
| Mengenfeld | Marktplan, Schritt 6 | Kredit |
| Plaketten, Knöpfe, Siegel | Marktplan, Schritt 3 | überall |
| Baum 3 × 3 | vorhanden (TB:73) | bekommt hier das neue Kleid; Lebensweg (Plan 4) und Werkstatt-Einrichtung erben es |
| **Fehlt noch:** Bilder der fünf Häuser (Fachwerkhaus bis Stadthof) | Bild-KI, eigener Auftrag | bis dahin eine Aufnahme aus dem Spiel, falls der Stil passt |
| **Fehlt noch:** Zeichen der Berufe und Räume | Vorarbeit V6 | Listen, Karten |

**Einrichtungsbilder:** Viele Stücke zeigen heute ein ähnliches Warenbild als Platzhalter (TB:20-26). Neue Bilder sind ein eigener Auftrag und hier nicht eingerechnet.

---

## 8. Schritte

**Alt und neu nebeneinander:** Das neue Fenster heißt `WohnhausTischAnzeige`. `--fensterneu=wohnhaus` schaltet es ein. Die alte Tafel und `WohnhausBaumAnzeige` bleiben bis dahin.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Ansehen der Bilder **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 1 | **Texte umziehen:** `HausTexte.cs` für Stand, Vermögen, AP, Räume; AP-Text aus den Daten; Tests | `HausTexte.cs`, `WohnhausAnzeige.cs`, `Hauptszene.Lade.cs`, `CharakterAnzeige.Seite.cs`, `tests/…/HausTexteTests.cs` | 0,25 | niedrig | Tooltip der AP vorher und nachher |
| 2 | **Leeres Fenster** mit drei Reitern, Schalter, Regel zum Öffnen | `WohnhausTischAnzeige.cs`, `Hauptszene.cs`, `STARTOPTIONEN.md` | 0,5 | **hoch:** Doppelklick und Kontor | Klick, Doppelklick, Kontor, Bauplan |
| 3 | **Haus:** Bild, Ausbau, Räume, Knöpfe | `WohnhausTischAnzeige.Haus.cs` | 0,5 | mittel: Anbauen ist endgültig | vor, während und nach dem Ausbau |
| 4 | **Einrichtung:** Baum im neuen Kleid | `TalentbaumAnsicht.cs`, Theme | 0,5 | mittel: gemeinsame Datei mit Werkstatt und Lebensweg | Wohnhaus, Werkstatt, Lebensweg |
| 5 | **Handwerk** | `WohnhausTischAnzeige.Handwerk.cs` | 0,25 | niedrig | gelernt, fremd, höchster Grad |
| 6 | **Geld und Kredit** | `WohnhausTischAnzeige.Geld.cs` | 0,5 | mittel: hier wird Geld bewegt | ohne Geldleiher, mit Angebot, laufender Kredit |
| 7 | **Größen, enge Fassung, Tastatur, Leistung** | `WohnhausTischAnzeige*.cs`, Theme | 0,25 | niedrig | Bilderreihe aus Abschnitt 9 |
| 8 | **Umschalten** und Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, Spielbuch | 0,25 | mittel | jeder Öffner einmal |
| | **Summe** | | **3** | | |

- **PRs:** 1 · 2 bis 3 · 4 · 5 bis 6 · 7 bis 8.
- **Fremde Bereiche:** **darstellung**, falls der Doppelklick eine Änderung in `Stadtansicht.cs` braucht (vermutlich nicht, wenn die kleine Kurzübersicht kommt).
- **Kein Neuaufbau:** Die alte Tafel macht das schon richtig: Sie entsteht einmal und wird nur beschriftet (WH:14). Dieses Muster bleibt.

---

## 9. Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`. Grundaufruf: `--wohnhaus=haus --fensterneu=wohnhaus`.

| Prüfung | Startoptionen | Bestanden, wenn |
|---|---|---|
| Doppelklick auf das Haus | – | man steht in der Wohnstube, kein Fenster bleibt offen |
| Kontor betreten | `--innen=wohnhaus` | Raum frei; Bauplan öffnet „Haus“ |
| Ausbau | `--vermoegen=30000` | Balken mit Restzeit, danach neue Stufe; Baumreihe wird frei |
| Räume | `--aufsteigen=1 --vermoegen=30000` | Rückfrage, dann „angebaut“; „Hineingehen“ öffnet das Hinterzimmer |
| Einrichtung | `--baum=wohnhaus --vermoegen=5000` | Fenster auf „Haus“, Kauf wird grün |
| Werkstatt-Baum unverändert | `--baum=betrieb` | gleiche Stücke, neues Kleid |
| Handwerk | `--wohnhaus=handwerk` | Beruf lernen, Prüfung gesperrt mit Grund |
| Kredit | `--wohnhaus=geld` mit einem Geldleiher als Rivalen | leihen, Rate, ablösen |
| Betrag tippen bei Tempo 4 | „20“, warten, „00“ | im Feld steht 2000 |
| Alte Reiternamen | `--wohnhaus=familie`, `--wohnhaus=hinterzimmer` | öffnen „Familie“ und das Hinterzimmer |

**Größen:** 1280 × 800, 1920 × 1080, 2560 × 1080 mit 100 %; 1920 × 1080 mit 150 % und 200 %.

**Tests ohne Fenster:** AP-Text nennt jeden Befehl aus den Daten, der AP kostet; Reinvermögen ist gleich der Summe der vier gezeigten Zeilen.

**Es fehlt eine Testhilfe:** Ein Geldleiher in der Stadt und ein laufender Kredit lassen sich heute nicht direkt anlegen. Vorschlag: `--geldleiher=1` (ein KI-Haus beginnt als Geldleiher). Gehört in Schritt 6; ob das ohne **kern** geht, ist zu prüfen.

---

## 10. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| Doppelklick geht nicht mehr hinein | hoch ohne neue Regel | Spieler kommt schwer ins Haus | Abschnitt 5; Schritt 2 zuerst prüfen |
| Neues Kleid des Baums stört Werkstatt oder Lebensweg | mittel | falsche Farben | eigener Typ im Theme, drei Vergleichsbilder |
| Bilder der Häuser passen nicht zum gespielten Haus | mittel | anderes Volk, andere Bauform | ein neutrales Bild je Stufe |

---

## 11. Fragen an dich

1. **Klick auf das Haus.** Soll zuerst nur eine kleine Übersicht mit „Hineingehen“ und „Wohnhaus“ erscheinen, wie bei den Betrieben? **Empfehlung: ja**, sonst verdeckt das große Fenster das Haus und stört den Doppelklick.
2. **Drei Reiter statt fünf.** Reichen „Haus“, „Handwerk“ und „Geld“, mit Knöpfen für Familie und Hinterzimmer? **Empfehlung: ja.**
3. **Zwei Zeilen weglassen.** AP und „es wird gearbeitet / Feierabend“ stehen heute auch in Lade und Zeitleiste. Dürfen sie hier entfallen? **Empfehlung: ja.**
4. **Stadtpalais und Stadthof.** Heute verschwindet der Ausbau-Knopf, weil man neu bauen muss. Soll dort stehen „Nur als Neubau“ mit einem Knopf zum Bauen? **Empfehlung: ja**, ein kleiner neuer Verweis; er ist nicht eingeplant.
5. **Aufstieg.** Soll der Hinweis „Aufstieg möglich“ einen Knopf „Zum Rathaus“ bekommen? Heute ist es nur Text. **Empfehlung: ja**; er ist nicht eingeplant.
