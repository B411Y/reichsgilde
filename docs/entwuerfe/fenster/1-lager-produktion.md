# Einbauplan 1: Lager und Produktion

## Zusammenfassung

- **Empfehlung:** Die zwei heutigen Tafeln „Lager“ und „Produktion“ werden **ein** Fenster. Links stehen alle Waren des Betriebs mit Bestand, rechts die gewählte Ware mit Zutaten, Fortschritt und Arbeitern.
- **Umfang:** 8 Schritte, 3,25 Stunden der Agenten **[geschätzt]**, nach den gemeinsamen Vorarbeiten aus der [Übersicht](README.md).
- **Vorteil der Reihenfolge:** Warenliste, Warenbild und Tooltip kommen fast unverändert aus dem Marktfenster.
- **Größtes Risiko:** Das Fenster baut sich unter der Maus neu auf. Heute wird jede Änderung der Arbeiter, des Bestands und der Preise zum Neuaufbau. Das neue Fenster wechselt nur Zahlen und Bilder.
- **Beim Lesen gefunden:** Das Kästchen „zurückhalten“ steht in neuen Partien im Lager, der Kern lehnt es dort aber ab (Abschnitt 1.4).
- **Offen:** 4 Fragen am Ende, jede mit Empfehlung.

**Stand:** `main` 6ca91587, Datenversion 110. Alle Angaben `Datei:Zeile` gelten für diesen Stand. Was sich seitdem auf `main` geändert hat, steht in der [Übersicht](README.md), Abschnitt 9.

**Kürzel:** **BE** `src/Reichsgilde.Core/Wirtschaft/Betrieb.cs` · **BU** `BetriebsUebersicht.cs` · **BV** `BetriebsVerwaltung.cs` · **HF** `Hauptszene.Faecher.cs` · **HS** `Hauptszene.cs` · **IT** `InnenTafel.cs` · **KS** `src/Reichsgilde.Core/Wirtschaft/Stadtwirtschaft.Karrenfahrt.cs` · **LA** `LagerAnzeige.cs` · **PO** `ProduktionAnzeige.cs` · **SW** `src/Reichsgilde.Core/Wirtschaft/Stadtwirtschaft.cs` · **TR** `TafelRegel.cs`

**Kennzeichnung:** Was eine Fundstelle hat, ist **belegt** (im Code gelesen). **[geschätzt]** und **[vermutet]** steht an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen. Maße des neuen Fensters sind Vorschläge.

---

## 1. Was die Tafeln heute können und wohin es kommt

### 1.1 Lager

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Öffnen: Regal, Fass, Kiste usw. im Raum | HS:546, HS:926 | unverändert, Liste steht auf dem Lager |
| Öffnen: Fach „Lager“, dann „Lager öffnen“ | HF:267 | bleibt; kürzer mit Frage 1 |
| Öffnen: „Beheben“ in der Kurzübersicht, wenn das Lager voll ist | BU:187, BU:161 | unverändert, die volle Ware ist gleich gewählt |
| Kopf mit Betrieb und Art | IT:159 | Kopfzeile: Name des Betriebs; die Art im Tooltip |
| „Je Ware passen … Stück“, Hinweis auf Regale | LA:34 | Steinplakette „Lager 40 je Ware“; der Hinweis im Tooltip |
| Alle Waren: Zutaten, Erzeugnisse, sonstiger Bestand | LA:15-16 | Warenliste links, drei Gruppen |
| Art der Ware (Zutat, Hauptware, Ware, Lagerware) | LA:47 | die Zwischenzeile sagt es; die Hauptware trägt einen Stern |
| Bestand und Kapazität, rot wenn voll | LA:48, LA:43 | Zahl und Balken in der Zeile, voll mit Wachssiegel |
| Balken | LA:49 | gemalter Balken |
| „zurückhalten“ (Karren verkauft die Ware nicht von selbst) | LA:50-52 | nur in Partien mit selbst fahrenden Karren, im Blatt rechts |
| „Das Lager ist leer.“ | LA:56 | leerer Zustand, siehe 4 |
| Satz „Ist das Lager einer Ware voll …“ | LA:57 | Tooltip am Balken |
| Tooltip der Ware: Preis, Lager, Zeit, Zutaten, Kosten, Gewinn je Stück mit Rechnung | IT:199-232 | derselbe Inhalt im neuen Waren-Tooltip |
| Waffenkammer der Wache: keine Ware, Regale mit Wirkung und Preis | LA:61-68 | eigene Fassung des Fensters, siehe 4 |
| Tresor der Geldleihe: Kasse, betreute Summe, drei Schutzstücke | LA:71-84 | eigene Fassung des Fensters, siehe 4 |

### 1.2 Produktion

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Öffnen: Amboss, Werkbank, Kessel usw. im Raum | HS:925 | unverändert, die Hauptware ist gleich gewählt |
| Öffnen: Fach „Produktion“, dann „Auftrag ändern“ | HF:258 | bleibt; kürzer mit Frage 1 |
| Satz zur Hauptware | PO:42 | Tooltip am Stern |
| Im Raum ausgewählte Arbeiter (Klick oder Rahmen) | PO:44-47, HS:512 | gewählte Arbeiter tragen in der Leiste rechts einen hellen Rand |
| Je Ware: Bild, Name, Stern der Hauptware | PO:59-60 | Zeile der Liste und Kopf des Blatts |
| Zutaten je Stück | PO:61 | Blatt rechts als kleine Warenbilder mit Zahl; fehlende Zutat mit Siegel |
| Zeit je Stück | PO:62 | Blatt rechts, eine Zahl mit Uhrzeichen |
| Welche Arbeiter daran arbeiten | PO:63-64 | Zahl mit Kopfzeichen in der Zeile, Bilder im Blatt |
| Fortschritt des Stücks, zieht laufend nach | PO:19-26, PO:70 | Balken im Blatt; in der Zeile ein dünner Strich |
| Grund des Stillstands | PO:71 | Hinweis in der Kopfzeile mit Handlungsknopf, dazu im Blatt |
| „ruht“ | PO:73 | leerer Balken, Wort im Tooltip |
| „Zuteilen (n)“ für die im Raum Gewählten | PO:75-78 | Knopf im Blatt, nur sichtbar, wenn jemand gewählt ist |
| „Hauptware“ setzen | PO:79 | der Stern in der Zeile ist der Knopf |
| „Ausgewählte zurück an die Hauptware“ | PO:81-85 | Klick auf den Arbeiter im Blatt nimmt ihn von der Ware |
| Jeder Arbeiter einzeln mit Auswahlliste | PO:91-104 | Leiste „Arbeiter“ im Blatt: Klick teilt der gezeigten Ware zu |
| Tooltip des Arbeiters: Ware, Laune, Tempo | PO:93-94 | Tooltip am Kopf |

### 1.3 Aus den Lade-Fenstern und der Kurzübersicht

| Funktion heute | Fundstelle | Vorschlag |
|---|---|---|
| Bestand je Ware als Textliste | HF:266 | bleibt; entfällt nur mit Frage 1, dann steht alles im Fenster |
| Regale kaufen mit Preis und Sperrgrund | HF:268-270 | Steinplakette „Lager“ wird zum Knopf, solange die Regale fehlen; der Preis steht daneben |
| Arbeiter je Ware, Stillstand | HF:255-257 | Liste und Kopfzeile |
| Ware von draußen wechseln | BU:87-90 | bleibt in der Kurzübersicht |
| Umland: Bestand als Text, Aufteilung der Förderung | BU:239, BV:250 | bleibt in der Kurzübersicht; die Innentafeln gelten nur in der Stadt (TR:10) |
| Wachplan, Bankgeschäft, Einrichtung | HS:930-932 | eigene Tafeln, nicht Teil dieses Plans; ihre Gegenstände im Raum bleiben |

### 1.4 Beim Lesen gefunden (nicht behoben)

1. **Totes Kästchen „zurückhalten“.** Neue Partien fahren ihre Karren selbst. Der Kern lehnt das Zurückhalten dann ab (SW:1146-1147, KS:301-302), die Lagertafel zeigt das Kästchen trotzdem ohne Sperre (LA:50). Das neue Fenster zeigt es nur, wenn `VerwalterhandelVerboten` nichts nennt.
2. **Bestand über der Grenze.** Beim Abladen eines Karrens prüft der Kern die Lagergrenze nicht (KS:249-262, BE:746). Der Bestand kann also „60 von 40“ sein. Ob das gewollt ist, weiß **kern**. Der Balken muss damit umgehen: voll gezeichnet, Zahl in Warnfarbe.

---

## 2. Aufteilung

Gleiche Größe wie das Marktfenster: 1240 × 640 Einheiten. Die Oberfläche rechnet in Einheiten; `(n)` ist die Nadel.

### 1920 × 1080 (Bild 1920 × 1080 Einheiten, frei 722 hoch)

```
┌─ Gießerei am Tor ───[(!) Es fehlt Eisen  < Karren schicken >]── [Lager 40 je Ware] ─ (n)(?)(x) ┐
│ ┌ Waren ─────────────────────────────┐ ┌ Dolch ──────────────────────────────────────────────┐ │
│ │ v Hergestellt                      │ │ ┌───────┐  Zutaten je Stück      Zeit   Gewinn      │ │
│ │ [bild] Beschlag    12/40 ====  * 1 │ │ │ BILD  │  [Eisen] 1  [Besch.] 1 60 min   +31       │ │
│ │ [bild] Dolch        4/40 =     . 1 │ │ │  gut  │                                           │ │
│ │ [bild] Silberring  40/40 ====(!). 0│ │ └───────┘  Stück in Arbeit  ##########-------  61 % │ │
│ │ v Zutaten                          │ ├─────────────────────────────────────────────────────┤ │
│ │ [bild] Eisen        0/40 (!)       │ │ Arbeiter  (Klick: an diese Ware / zurück)           │ │
│ │ [bild] Silber      22/40 ==        │ │ [Kopf]   [Kopf]                                     │ │
│ │ > Sonst im Lager (2)               │ │  Jost     Veit                                      │ │
│ │                                    │ │ [Dolch]  [Besch.]                                   │ │
│ │                                    │ │                                                     │ │
│ │                                    │ │ < 1 Gewählten zuteilen >                            │ │
│ └────────────────────────────────────┘ └─────────────────────────────────────────────────────┘ │
│ Fußzeile: letzte Meldung                                                                       │
└────────────────────────────────────────────────────────────────────────────────────────────────┘
   Namen und Zahlen sind Beispiele.  * = Hauptware (Stern ist Knopf)    (!) = Wachssiegel    < … > = Holzknopf
```

### 1280 × 800 (Bild 1600 × 1000 Einheiten, frei 642 hoch)

Das Fenster behält 1240 × 640 Einheiten, auf dem Bildschirm sind das 992 × 512 Punkte. Die Aufteilung ist gleich, darum springt beim Wechsel der Bildgröße nichts. Anders ist nur der Rand: oben und unten bleibt fast nichts frei.

```
┌───────────────────────── Zeitleiste ────────────────────────┐
│   ┌ Gießerei am Tor ─ (!) Es fehlt Eisen <…> ─ (n)(?)(x) ┐  │
│   │ Waren 440 breit      │ Blatt der Ware 740 breit      │  │
│   │ 8 Zeilen sichtbar,   │ Bild, Zutaten, Fortschritt    │  │
│   │ Rest rollt           │ Arbeiter in einer Reihe       │  │
│   └──────────────────────────────────────────────────────┘  │
├──────────────────────────── Lade ───────────────────────────┤
```

**Enge Fassung** (unter 340 hoch oder 1000 breit, also große Oberfläche ab etwa 150 %): Liste und Blatt liegen als zwei Reiter hintereinander, das Warenbild wird klein, Knöpfe bleiben sichtbar.

**Platz:** Die größte Liste hat 14 Waren (Kathedrale: 7 Erzeugnisse und 7 Zutaten, gezählt aus `wirtschaft.json`), dazu höchstens sonstiger Bestand. Mit 40 Einheiten je Zeile und drei Zwischenzeilen sind das rund 660, die Liste rollt also nur bei den großen Betrieben der Stufe 3 **[geschätzt]**. Werkstätten haben höchstens 4 Arbeitsplätze; Köpfe mit 96 Einheiten passen in eine Reihe.

---

## 3. Sichtbar und im Tooltip

| Immer sichtbar | Wandert in den Tooltip |
|---|---|
| Name des Betriebs, Grenze je Ware | Art und Stufe des Betriebs, Wirkung der Regale |
| Name, Bild, Bestand jeder Ware | Marktpreis, Gewinnrechnung, Kosten der Zutaten |
| Stern der Hauptware, Zahl der Arbeiter je Ware | was „Hauptware“ bedeutet |
| Zutaten mit Zahl, Zeit, Gewinn je Stück, Fortschritt | wie sich Zeit und Gewinn zusammensetzen |
| Namen der Arbeiter und ihre Ware | Laune, Tempo, Stufe |
| Warnung: voll, fehlende Zutat, niemand arbeitet | warum die Arbeit ruht und was hilft |
| Preis der Regale, solange sie fehlen | ihre Wirkung |

Die kurzen Texte stehen im Textentwurf auf `oberflaeche/texte-kurz-cloud`, Teil 1, Zeilen zu `LagerAnzeige.cs` und `ProduktionAnzeige.cs`.

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| **Leer:** kein Bestand | Zeilen bleiben stehen, Bestand 0, Balken leer. Kein eigener Satz. |
| **Keine Ware gewählt** | kommt nicht vor: Beim Öffnen ist immer eine Ware gewählt (Hauptware, volle Ware oder fehlende Zutat) |
| **Niemand arbeitet** | Hinweis „Kein Personal“ mit Knopf „Personalbuch“; Leiste der Arbeiter leer |
| **Gesperrt:** Zuteilen ohne Auswahl | der Knopf fehlt, statt grau zu sein; der Platz bleibt frei, damit nichts springt |
| **Umbau, Reparatur** | Hinweis mit Restzeit aus BU:171-172; alles bleibt bedienbar, soweit der Kern es erlaubt |
| **Warnung:** Lager voll | Siegel in der Zeile, Hinweis „Lager voll: Silberring“ mit „Karren schicken“ |
| **Warnung:** Zutat fehlt | Siegel an der Zutat, Hinweis „Es fehlt Eisen“ mit „Karren schicken“ |
| **Mehrere Warnungen** | der Hinweis zeigt die erste und „+1“; der Tooltip nennt alle |
| **Viele Einträge** | Gruppen klappen zu; „Sonst im Lager“ ist anfangs zu, wenn dort mehr als drei Waren liegen |
| **Wache** | links die Einrichtung „Waffenkammer“, rechts Wirkung und Preis; keine leeren Listen |
| **Geldleihe** | links die drei Schutzstücke, rechts Kasse und betreute Summe, Knopf „Hauptbuch“ |
| **Betrieb verkauft** | Fenster schließt wie heute (IT:95-98) |

„Karren schicken“ öffnet das Karrenfenster (Plan 2). Heute führt „Beheben“ bei fehlender Zutat ebenfalls zur Karrentafel (BU:188).

---

## 5. Klickwege

Die drei häufigsten Aufgaben sind **[vermutet]**, die Klicks heute aus dem Code gezählt. Ausgangspunkt: Man steht in der Werkstatt.

| Aufgabe | heute | neu | neu mit Frage 1 = ja |
|---|---|---|---|
| Hauptware wechseln | Fach „Produktion“ → „Auftrag ändern“ → „Hauptware“: **3** | Fach → Befehl → Stern: **3** | Fach → Stern: **2** |
| Zwei Arbeiter auf eine andere Ware setzen | Fach → Befehl → je Arbeiter Liste öffnen und wählen: **6** | Fach → Befehl → Ware → je Arbeiter ein Klick: **5** | **4** |
| Sehen, warum die Arbeit ruht, und den Karren schicken | Fach „Produktion“ nennt den Grund (HF:257); dann Fach „Karren“ → „Karren fahren“: **3** | Fach → Befehl → „Karren schicken“: **3** | **2** |

Über den Gegenstand im Raum (Amboss, Regal) ist es heute wie neu ein Klick weniger als über das Fach ohne Frage 1.

---

## 6. Bausteine

| Baustein | Herkunft | Nutzung hier |
|---|---|---|
| Fenster mit Steinrand, Kopfzeile, Nadel, enge Fassung | Marktplan, Schritt 3; Vorarbeit V1 | Hülle |
| Hinweis mit Handlungsknopf, Fußzeile | Vorarbeit V2 | fehlende Zutat, volles Lager |
| Klappbare Zwischenzeile | Marktplan, Schritt 8; Vorarbeit V3 | drei Gruppen |
| Warenbild mit Stahlrahmen nach Wertigkeit | Marktplan, Schritt 4 | Liste, Blatt, Zutaten |
| Waren-Tooltip | Marktplan, Schritt 5 | Liste, Blatt, Zutaten |
| Steinplakette, Holzknopf | Marktplan, Schritt 3 | Lagergrenze, Zuteilen |
| Gemalter Balken | Vorarbeit V4 | Bestand, Fortschritt |
| Bildnisfach | Vorarbeit V5 | Arbeiter |
| **Fehlt noch:** Stern als Knopf, Uhrzeichen, Kopfzeichen „Arbeiter“ | Vorarbeit V6 | Liste und Blatt |

Die Wertigkeit der Ware kommt aus `Warenwertigkeit` des Marktplans (Schritt 1). Ein Umlandbetrieb kommt hier nicht vor, die Sonderregel dafür ist also nicht berührt.

---

## 7. Schritte

**Alt und neu nebeneinander:** Das neue Fenster heißt `LagerTischAnzeige` und ist wie die alten eine `InnenTafel`, damit alle Öffner gleich bleiben. `--fensterneu=lager` schaltet es ein. Bis zum letzten Schritt bleiben die alten Tafeln Standard.

Stunden = Arbeitszeit eines Agenten mit Bauen, Klicktest und Ansehen der Bilder **[geschätzt]**, ohne deine Abnahme und ohne die Bild-KI.

| Nr. | Schritt | Dateien | Std. | Risiko | Abnahmebild |
|---:|---|---|---:|---|---|
| 1 | **Rechenteile ohne Godot:** Gruppen, Reihenfolge, Vorauswahl, kurze Warnung; Tests | `Lagerliste.cs`, `tests/…/LagerlisteTests.cs`, Testprojekt | 0,5 | niedrig | Testausgabe |
| 2 | **Leeres Fenster** mit Kopf, Plakette, Schalter | `LagerTischAnzeige.cs`, `Hauptszene.cs`, `STARTOPTIONEN.md` | 0,25 | niedrig | leeres Fenster in 1280 × 800 und 1920 × 1080 |
| 3 | **Warenliste** mit Gruppen, Balken, Stern | `LagerTischAnzeige.Liste.cs`, Theme | 0,5 | mittel: Klick auf den Stern darf nicht zugleich die Zeile wählen | Liste einer Gießerei und einer Kathedrale |
| 4 | **Blatt der Ware:** Bild, Zutaten, Zeit, Gewinn, Fortschritt | `LagerTischAnzeige.Blatt.cs` | 0,5 | niedrig | Ware mit und ohne fehlende Zutat |
| 5 | **Arbeiter zuteilen:** Leiste, Klick, Gewählte aus dem Raum | `LagerTischAnzeige.Blatt.cs` | 0,5 | mittel: Der Klick ändert sofort die Arbeit | vor und nach dem Zuteilen |
| 6 | **Sonderfälle:** Regale kaufen, „zurückhalten“ in alten Partien, Wache, Geldleihe | `LagerTischAnzeige.Sonder.cs` | 0,25 | niedrig | Waffenkammer, Tresor |
| 7 | **Größen, enge Fassung, Tastatur, Leistung** | `LagerTischAnzeige*.cs`, Theme | 0,5 | mittel | Bilderreihe aus Abschnitt 8 |
| 8 | **Umschalten** und Doku | `Hauptszene.cs`, `docs/architektur/oberflaeche.md`, Spielbuch, Lexikon „lager“ | 0,25 | niedrig | Fach und Gegenstand öffnen das neue Fenster |
| | **Summe** | | **3,25** | | |

- **PRs:** 1 bis 2 · 3 bis 4 · 5 bis 6 · 7 bis 8.
- **Fremde Bereiche:** keiner nötig. Punkt 2 aus 1.4 geht als Frage an **kern**.
- **Kein Neuaufbau:** Zeilen entstehen beim Öffnen für den Betrieb. Danach ändern sich nur Text, Balken, Sichtbarkeit. Neue Zeilen kommen nur, wenn eine neue Ware ins Lager gelangt oder der Betrieb ausgebaut wird, und warten auf das Ende eines Klicks.

---

## 8. Klicktest

Werkzeug `tools/klicktest/lauf.sh` mit `TREIBER=vulkan`; `opengl3` zeigt keine Texturen. Grundaufruf: `--innen=1 --tafel=lager --fensterneu=lager`.

| Prüfung | Ablauf | Bestanden, wenn |
|---|---|---|
| Hauptware | Stern der zweiten Ware klicken | der Stern wandert, die Liste steht still |
| Zuteilen aus dem Raum | dazu `--arbeiter=1` und `--tafel=produktion`; „Gewählte zuteilen“ | der Kopf trägt das Bild der Ware |
| Langsamer Klick bei Tempo 4 | Maustaste 1 Sekunde auf einem Arbeiter halten | genau eine Änderung |
| Rollen bei laufender Zeit | große Liste zur Mitte rollen, 10 Sekunden warten | die Stelle bleibt |
| Volles Lager | `--entwickler=1 --vorrat=<Ware>:40` | Siegel, Hinweis, „Karren schicken“ öffnet das Karrenfenster |
| Regale | `--vermoegen=5000`, Plakette klicken | Grenze steigt, der Knopf wird zur Plakette |
| Sonderfälle | `--beruf=Gardist`, `--beruf=Geldleiher` | keine leeren Listen |
| Alte Partie | `--karrenselbst=0` | „zurückhalten“ erscheint und wirkt |
| Fremder Betrieb | in eine Werkstatt eines anderen Hauses gehen | Fenster öffnet nicht, Meldung wie heute (HS:907) |
| Verkauf bei offenem Fenster | Betrieb verkaufen | Fenster schließt ohne Fehler im Log |

**Größen:** 1280 × 800, 1920 × 1080, 2560 × 1080 mit 100 %; 1920 × 1080 mit 150 % und 200 %.

**Tests ohne Fenster:** Vorauswahl nennt immer eine Ware; Gruppen enthalten jede Ware genau einmal, auch wenn eine Ware zugleich Zutat und Erzeugnis ist; Reihenfolge gleich bei vertauschter Eingabe.

---

## 9. Was schiefgehen kann

| Fall | Wahrscheinlichkeit | Folge | Gegenmittel |
|---|---|---|---|
| Eine Ware ist Zutat und Erzeugnis zugleich | sicher (z. B. Beschlag) | doppelte Zeile | sie steht unter „Hergestellt“, der Tooltip nennt, wofür sie gebraucht wird; Test |
| Ein Klick auf einen Arbeiter wird als „ansehen“ gemeint | mittel | ungewollte Zuteilung | Tooltip sagt vorher, was der Klick tut; ein zweiter Klick nimmt ihn zurück |
| Marktplan-Bausteine kommen anders als geplant | mittel | Schritt 3 dauert länger | erst beginnen, wenn die Warenliste des Marktes in `main` ist |

---

## 10. Fragen an dich

1. **Ein Klick weniger.** Soll ein Klick auf das Fach „Lager“ oder „Produktion“ gleich dieses Fenster öffnen, ohne das kleine Fenster dazwischen? **Empfehlung: ja**, alles aus dem kleinen Fenster steht dann im großen. Die Antwort gilt auch für „Karren“, „Personal“, „Familie“ und „Rat“.
2. **Ein Fenster statt zwei.** Sollen Lager und Produktion zusammen in einem Fenster stehen? **Empfehlung: ja**, denn ob gearbeitet wird, hängt fast immer am Lager.
3. **Gewinn je Stück.** Soll diese Zahl immer zu sehen sein? Heute steht sie nur im Tooltip. **Empfehlung: ja**, nach ihr wählt man die Ware.
4. **Außerhalb der Stadt.** Sollen Grube und Hof später auch so ein Fenster bekommen? Heute steht ihr Lager nur als Text in der Kurzübersicht. **Empfehlung: später**, das ist nicht eingeplant.
