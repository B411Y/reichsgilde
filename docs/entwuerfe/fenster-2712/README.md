# Einbaupläne Personal, Wohnhaus, Familie, Rat: Stand 27.12.2026

Vier Pläne für die Fenster, die noch nicht im neuen Stil „Zunftlade“ gebaut sind. Nur Pläne: kein Code, keine Daten, keine Bilder. Sie ersetzen die Pläne 3 bis 6 vom 23.12.2026 (Branch `oberflaeche/fenster-plaene-cloud`, nie gemergt).

**Stand:** `main` 50679f23a66c2bdfec96b9bb6b3d425e1dd98689 (27.12.2026), Datenversion 116. Alle Angaben `Datei:Zeile` gelten für diesen Commit.

## Zusammenfassung

- **Reihenfolge:** Personal → Wohnhaus → Familie und Charakter → Rat und Gericht.
- **Was sich geändert hat:** Markt, Werkstatt (Produktion und Lager), Lager und Karren sind gebaut. Rahmen, Nadel, Liste, Siegel, Rückfrage und Größenregel gibt es jetzt fertig. Fünf der acht Vorarbeiten des alten Plans sind damit erledigt oder entfallen (Abschnitt 3).
- **Die vier alten Tafeln** können noch genau dasselbe wie am 23.12.; geändert haben sich fast nur ihre Texte (Abschnitt 6).
- **Porträts:** Die Pläne bauen kein eigenes Bild. Sie lassen Platz für das gemeinsame 3D-Porträt aus dem Charakterbaukasten (Abschnitt 4).
- **Neu in jedem Plan:** Schritt 1 ist immer ein gezeigter Entwurf. Gebaut wird erst nach deiner Wahl.
- **Größte Risiken:** eine Funktion geht beim Umbau verloren (dagegen: die Tabellen in Abschnitt 1 jedes Plans); das 3D-Buch im Raum und das neue Fenster kommen aus dem Takt; Gerichtsverfahren lassen sich heute nicht vorführen.
- **Fragen an dich:** 17, höchstens fünf je Fenster (Übersicht in Abschnitt 8). P-1 bis P-3 sind seit dem 27.12.2026 entschieden.

**Kennzeichnung:** Was eine Fundstelle hat, wurde im Code gelesen. **[geschätzt]**, **[gerechnet]** und **[vermutet]** stehen an allem anderen. Es wurde nichts gebaut, gestartet oder gemessen.

**Kürzel in allen fünf Dateien:** **CA** `CharakterAnzeige.cs` · **CG** `CharakterAnzeige.Geheimnisse.cs` · **CL** `CharakterAnzeige.Lebensweg.cs` · **CM** `CharakterAnzeige.Meinung.cs` · **CS** `CharakterAnzeige.Seite.cs` · **CT** `CharakterAnzeige.Stress.cs` · **AB** `AmtBefugnisAnzeige.cs` · **BE** `src/Reichsgilde.Core/Wirtschaft/Betrieb.cs` · **BU** `BetriebsUebersicht.cs` · **BV** `BetriebsVerwaltung.cs` · **FB** `FigurenBaukasten.cs` · **FM** `FamilienAnzeige.cs` · **FT** `game/scenes/fenster_thema.tres` · **GE** `GerichtAnzeige.cs` · **HB** `Hauptszene.Buecher.cs` · **HF** `Hauptszene.Faecher.cs` · **HL** `Hauptszene.Lade.cs` · **HM** `Hauptszene.Meldungen.cs` · **HS** `Hauptszene.cs` · **IT** `InnenTafel.cs` · **KA** `KarrenTischAnzeige.Fahrt.cs` · **KO** `KarrenTischAnzeige.Hof.cs` · **KT** `KarrenTischAnzeige.cs` · **LM** `Hauptszene.Starthinweis.cs` · **LT** `LagerTischAnzeige.cs` · **MB** `MeinungsHilfe.cs` · **MH** `MarktTischAnzeige.Handel.cs` · **MR** `Marktrechnung.cs` · **MT** `MarktTischAnzeige.cs` · **OB** `docs/bereiche/oberflaeche.md` · **PA** `PortraetAnzeige.cs` · **PE** `PersonalAnzeige.cs` · **RA** `RatAnzeige.cs` · **RB** `RatAnzeige.Baum.cs` · **RD** `RatAnzeige.Dom.cs` · **RF** `Rueckfragefenster.cs` · **RG** `RathausGegenstaende.cs` · **RK** `RatAnzeige.Kasse.cs` · **RM** `game/scenes/rat_thema.tres` · **RN** `RatAnzeige.Antraege.cs` · **RT** `RathausTafel.cs` · **RZ** `RatBaumAnzeige.cs` · **SA** `Stadtansicht.cs` · **SB** `StammbaumAnzeige.cs` · **SG** `src/Reichsgilde.Core/Justiz/Stadtgericht.cs` · **ST** `StimmrundeAnzeige.cs` · **TB** `TalentbaumAnsicht.cs` · **TF** `TischFenster.cs` · **TI** `TischBausteine.cs` · **TL** `TischListe.cs` · **TT** `Tooltips.cs` · **UH** `UiHilfe.cs` · **WB** `WohnhausBaumAnzeige.cs` · **WG** `src/Reichsgilde.Core/Bauen/Wegebau.cs` · **WH** `WohnhausAnzeige.cs` · **WJ** `game/daten/wirtschaft.json` · **WK** `WerkstattTischAnzeige.Bank.cs` · **WO** `src/Reichsgilde.Core/Wohnen/Wohnungswesen.cs` · **WP** `WachplanAnzeige.cs` · **WT** `WerkstattTischAnzeige.cs` · **WW** `src/Reichsgilde.Core/Wirtschaft/Werkstattwesen.cs` · **ZF** `Zahlfeld.cs`. Ohne Pfad liegt die Datei in `game/scripts/`.

---

## 1. Reihenfolge

| Reihe | Fenster | Umfang | Warum an dieser Stelle |
|---:|---|---|---|
| 1 | [Personal](1-personal.md) | klein | Das Werkstattfenster führt schon dorthin (WT:253, HS:621). Es ist der kleinste Fall für Liste, Blatt und großes Porträt. |
| 2 | [Wohnhaus](2-wohnhaus.md) | klein bis mittel | Bringt den Einrichtungsbaum im neuen Kleid. Den Baum nutzt auch der Lebensweg in „Familie“. |
| 3 | [Familie und Charakter](3-familie-charakter.md) | am größten | Nutzt Porträtplatz und Baum aus 1 und 2. |
| 4 | [Rat und Gericht](4-rat-gericht.md) | groß | Braucht vorher zwei Abfragen und eine Testhilfe von **kern**. Diese gleich zu Beginn bestellen. |

Stunden stehen nicht mehr da: Für die gebauten Fenster ist im Repository keine Bauzeit festgehalten, an der sich eine Zahl messen ließe.

**Je Fenster ein Branch.** Die alte Tafel bleibt darin, bis das neue Fenster abgenommen ist, und wird im letzten Schritt entfernt. Der Schalter `--fensterneu` aus dem alten Plan entfällt: Auch Markt und Werkstatt haben ihre Vorgänger ohne Schalter ersetzt (OB:219, OB:320).

---

## 2. Bausteine, die fertig sind

| Nr. | Baustein | Klasse und Fundstelle | Was er kann |
|---|---|---|---|
| B1 | Fenster | `TischFenster` TF:9 | Steinrand, Ziehen, Esc, feste Größe nach Platz (TF:42, MR:80), Knöpfe Nadel, „?“, „×“ (TF:79), Leertaste bleibt Pause (TF:96) |
| B2 | Flächen | `SteinRahmen` TI:111, `PergamentBlatt` TI:166, `Tisch.Mulde` TI:71 | Stein und Eiche, Pergament mit eingerollten Ecken, Vertiefung im Holz |
| B3 | Knöpfe | `Tisch.Knopf` TI:10, `Tisch.QuadratKnopf` TI:27, `Tisch.NurTastenfokus` TI:15 | gebläutes Eisen; Hauptknopf mit Messingrand |
| B4 | Plakette, Münze | `Tisch.Plakette` TI:55, `Tisch.Muenze` TI:93 | Wort und Zahl auf Stein |
| B5 | Wachssiegel | `Tisch.Siegel` TI:79 | Zeichen für jede Warnung |
| B6 | Liste mit Gruppen | `TischListe.Neu` TL:12, `.Gruppe` TL:33, `.Abschliessen` TL:57 | Pergamentliste, Zwischenzeilen klappen zu |
| B7 | Zeile | `TischZeile` MT:279, `TippBild` MT:261 | wählbare Zeile; Tooltip entsteht erst beim Zeigen |
| B8 | Rückfrage | `Rueckfragefenster` RF:18 (`Blatt` RF:202, `Zeilen` RF:231, `Antwort` RF:259, `Abbruch` RF:268, `Frei` RF:59) | Schleier und Blatt, prüft jedes Bild, Tastatur beginnt auf „Abbrechen“ |
| B9 | Zahlfeld | `Zahlfeld` ZF:16, `Sofort` ZF:22 | getippte Zahl gilt sofort, nichts springt beim Tippen |
| B10 | Meldung im Fenster | `TischFenster.Meldungsfeld` TF:63, `MeldungSetzen` TF:71 | Grund eines abgelehnten Befehls |
| B11 | Tooltips | `Tooltips.Merken` TT:67, `Unter` TT:335, `SchliessenAus` TT:198 | dunkel, eckig; Titelzeile; verdeckt die Nachbarn nicht |
| B12 | Balken | Themen-Typen `TischBalken` FT:1694 und `TischBalkenVoll` FT:1876 | Fortschritt; rot, wenn etwas steht |
| B13 | Porträt | `PortraetAnzeige` PA:22, `Neu` PA:91, `Zeigen` PA:125, `ZeigenRatsherr` PA:173 | ein Aufruf für jede Person; darin schon der 3D-Kopf (Abschnitt 4) |
| B14 | AP am Knopf | `UiHilfe.ApKosten` UH:91 | schreibt „· 1 AP“ und sperrt mit Grund |

**Platz im Fenster:** 1240 × 640 Einheiten (FT:1721-1722), mindestens 520 hoch (FT:1723). Der Steinrand nimmt ringsum 38 (FT:1526-1527), die Kopfzeile 48 (FT:1734). Innen bleiben **1164 breit** und etwa **500 hoch**, mit einer Reiterzeile etwa **450** [gerechnet]. Die alten Pläne rechneten mit der vollen Breite; ihre Spalten sind hier angepasst.

---

## 3. Was noch fehlt

| Nr. | Fehlt | Heute | Vorschlag | Wann |
|---|---|---|---|---|
| V1 | **Kopfzeile aus einer Hand:** Warnung mit Siegel, Text und Knopf; Kasse; Reiter | Warnung doppelt gebaut (MT:134-144, WT:107-116), Kasse doppelt (MT:149-157, KT:89-97), Reiter nur im Karrenfenster und nicht öffentlich (KT:107-120) | nach `Tisch` bzw. `TischFenster` verschieben, Aussehen unverändert | Personal, Schritt 2; Reiter: Wohnhaus, Schritt 3 |
| V2 | **Rückfrage für beliebige Befehle** mit Schutz gegen Doppelklick | nur für Handel (RF:281) und Karrenverkauf (RF:363); der Schutz ist nicht öffentlich (RF:339) | eine dritte, allgemeine Fassung im selben Baustein | Personal, für P-2 (entschieden); sonst Wohnhaus (Räume anbauen) |
| V3 | **Mengenreihe** „−“, Feld, „+“ | nur im Marktfenster (MH:86-114), ähnlich noch einmal im Karrenfenster | gemeinsamer Baustein | Wohnhaus, Kredit |
| V4 | **Zeile mit Gesicht** | `Figur` im Werkstattfenster (WK:317-358), nicht öffentlich | `TischZeile` mit `PortraetAnzeige` darin | Personal, Schritt 3 |
| V5 | **Balken nach beiden Seiten** (Meinung von −100 bis +100) | alte Farben fest im Code (MB:44) | Farben ins Thema | Familie |
| V6 | **Gemalte Zeichen:** Laune, Tempo, Üben, Lehrschrift, Krone, Erbe, Haltung, Haken, Kreuz, Berufe, Räume | gibt es nicht; nur gerechnete Strichzeichen und zwei gemalte (Ähre, Waage) | bis dahin das kurze Wort (OB:262); Bilder sind ein eigener Auftrag mit Protokoll | hält kein Fenster auf |
| V7 | **Schutz beim Neuaufbau** | jedes Fenster hat ihn selbst (KT:179-219, WT:144-181) | je Fenster nach demselben Muster; erst zusammenlegen, wenn es stört | – |

**Erledigt seit dem alten Plan:** Grundfenster (alt V1), Fußzeile (alt V2, jetzt B10), Klappgruppe (alt V3, jetzt B6), Nadel (alt V7, jetzt B1). Das eigene „Bildnisfach“ (alt V5) ist gestrichen, siehe Abschnitt 4. Der gemeinsame Abschluss (alt V8) entfällt, weil jedes Fenster seine alte Tafel selbst entfernt.

**V1 berührt drei gebaute Fenster.** Danach Markt, Werkstatt und Karren je einmal im Klicktest öffnen; ihre Bilder müssen gleich bleiben.

---

## 4. Porträts: nur Platz, kein eigenes System

**Regel (27.12.2026, laut Auftrag):** ein Charakterbaukasten für alle Figuren, überall dieselben Dateien, nie Kopien. Im Repository steht dazu die ältere Regel „Eine Quelle für das Aussehen aller Figuren“ (`docs/architektur/stadtplan.md:66`); die neue Entscheidung selbst ist noch in keiner Bereichsdatei eingetragen.

Für die Fenster heißt das:

1. Jedes Gesicht kommt aus **einem** Aufruf: `PortraetAnzeige.Zeigen` (Person), `ZeigenHaus`, `ZeigenRatsherr` oder die Fassung für Arbeiter. Kein Fenster lädt selbst Köpfe, Haare oder Bilder.
2. Das Fenster gibt nur einen **leeren Platz** vor: groß 256 × 256 (`Gross`, PA:24), klein 58 bis 72. Wird das gemeinsame Porträt später höher (Oberkörper), sind im Blatt 320 Höhe frei. Diese Änderung geschieht dann einmal in `PortraetAnzeige`.
3. Der 3D-Kopf ist dort **schon eingebaut** (PA:199-244). Er lebt nur ab 128 Größe, kleinere Bilder sind ein stehendes Bild (PA:214). Genau das wollte der alte Plan erst vorschlagen.
4. Porträts werden **einmal gebaut** und danach nur neu gesetzt. Ein Neuaufbau erzeugt jeden Kopf neu (PA:202-203), ein unverändertes `Zeigen` tut nichts (PA:254).
5. Kinder bleiben vorerst gemalt (PA:206).

**Für Abnahmebilder wichtig:** Ohne die Haar-Erweiterung TressFX zeigt das Spiel das gemalte Bild (PA:206). Die Erweiterung liegt nicht im Repository (`.gitignore:42-43`). Bilder mit 3D-Köpfen also dort aufnehmen, wo sie installiert ist.

**Beim Lesen gefunden, nicht Teil dieser Pläne:** Arbeiter und Ratsherren bekommen ihr Porträt aus anderen Angaben als ihre Figur im Raum. Das Porträt wählt Kopf und Frisur aus der Zahl des gemalten Gesichts und nimmt die mittlere Hautfarbe des Volkes (PA:209-211, PA:225). Die Figur würfelt ihr Erbgut aus ihrer Kennung (FB:226-234, FB:249-257). Dieselbe Person kann also zweimal verschieden aussehen [aus dem Code geschlossen, nicht im Spiel angesehen]. Das gehört in den Baukasten (**darstellung**), nicht in ein Fenster.

---

## 5. Entscheidungen, die für alle vier Fenster gelten

| Thema | Entscheidung | Quelle |
|---|---|---|
| Stoffe | Rand aus Bruchstein, Eichenbretter, Pergament mit eingerollten Ecken, keine berechneten Schatten, keine runden Ecken | OB:171, OB:209 |
| Knöpfe | gebläutes Eisen, eckig; Hauptknopf mit Messingrand; „+“, „−“, Nadel, „?“, „×“ quadratisch; gilt für alle neuen Fenster | OB:230 |
| Warnung | Wachssiegel mit kurzem Text; der passende Knopf steht daneben | WT:110, OB:310 |
| Rot | nur für „steht“ oder „fehlt“, nie großflächig | OB:315 |
| Text | so wenig wie möglich; Namen, Kosten, Warnungen und wichtige Zahlen bleiben sichtbar | OB:173, OB:257 |
| Tooltips | im ganzen Spiel dunkel und eckig, 1 px grauer Rand; Erklärungen stehen dort | OB:212, OB:257 |
| Tooltips an Knöpfen | nur gesperrt (mit Grund) oder wenn Folgen, Kosten, Gefahr nicht draufstehen | OB:229, OB:264 |
| Anrede | in Fenstern und Tooltips keine | OB:258 |
| Aktionspunkte | „AP“ bleibt, kein Symbol | OB:213, OB:260 |
| Nadel | jedes Fenster lässt sich festhalten | OB:220 |
| Nichts springt | feste Größe; was nicht geht, wird blass; Umbau nie unter gedrückter Maustaste | OB:220, WT:149, KT:190 |
| Zwischenzeilen | klappen zu, gemerkt für die Partie, nicht im Spielstand | OB:221 |
| Holzschnitt | nicht im normalen Interface; Neues nie | OB:170 |
| Rückfrage | im Kaufen, Verkaufen und Karrenverkauf eingeführt; ein zweiter Klick innerhalb von 0,4 s zählt nicht | OB:338, OB:344-346 |
| Preis | der angezeigte Betrag gilt; ändert er sich, wird neu gefragt | OB:345 |
| Esc | schließt genau eins, das Oberste | OB:348 |
| Entwurf | vor dem Umbau zeigen | OB:171 |

**Folge für die Texte:** Etwa 60 Zeilen der vier alten Tafeln sprechen den Spieler noch an [gezählt mit einer Textsuche nach „ihr“, „euch“, „euer“]. Beispiel: „Meinung über euch“ (RB:146) wird „Meinung“, „Eure Stimme“ (RA:281) wird „Stimme“. Gründe, die der Kern liefert, bleiben wörtlich.

---

## 6. Was sich seit dem 23.12.2026 geändert hat

| Änderung auf `main` | Folge für die Pläne |
|---|---|
| Produktion und Lager sind ein Fenster mit Kästen je Ware | Personal: „Einer Ware zuteilen“ steht dort (WK:361). `ProduktionAnzeige.cs` gibt es nicht mehr. |
| „Niemand arbeitet hier“ im Werkstattfenster öffnet das Personalbuch (WT:253) | Personal: ein Öffner mehr |
| Fach „Produktion“ und „Lager“ öffnen gleich das große Fenster (HF:45) | Vorbild für Personal, Familie und Rat (Plan 1, Frage 1) |
| Entlassen und selbst Kündigen kosten den Lohn bis heute (WW:356-363, WW:177) | Personal: Betrag zeigen; dem Fenster fehlt eine öffentliche Abfrage (BE:521) |
| Auch der Hauswächter kostet beim Entlassen Lohn bis heute (WO:344) | Wohnhaus: ebenso |
| Texte überall gekürzt, viele Sätze stehen schon im Tooltip | alle: weniger Textarbeit, Rest ist die Anrede |
| AP-Text neu gefasst (WH:233-235); er steht weiter fest im Code | Wohnhaus: der alte Befund „Text widerspricht den Daten“ ist behoben |
| Amtsgehälter ein Viertel niedriger, Ablass 80 Gulden und 15 % der Tat | nur Beispielzahlen |
| Gericht: Verfahren werden eingestellt, wenn heute schon über die Taten geurteilt wurde (SG:488-494); ein toter Gefangener ist frei (SG:624-625) | Gericht: „Letzter Gerichtstag“ kennt einen dritten Ausgang |
| Bewerber im Kerker sind nicht wählbar | keine, der Kern liefert die Liste |
| Sätze zu Ratsfrauen stimmen im Kern | keine |
| Karrenverkauf und Handel fragen nach | Muster für Entlassen und Anklage |

**Weiter offen aus dem alten Plan** (heute nachgesehen): Gericht zeigt eine zu hohe Gebühr (GE:169 statt SG:286); keine Stimmknöpfe zum Pflastern in der Ratskammer (RA:215-223); Spitzel und Anklage ohne genug Geld anklickbar (GE:166-171); „Urteil“ heißt in der Chronik „Ereignis“ (FM:191); Familie, Charakter, Rat und Gericht zeigen bei offenem Fenster veraltete Werte (HS:414-417). **Neu gefunden:** Das kleine Personal-Fenster warnt bei Laune unter 30 (HF:262), das Personalbuch unter 35 (PE:72).

---

## 7. Was andere vorher liefern müssen

| Wer | Was | Wofür | Ohne das |
|---|---|---|---|
| **kern** | Abfrage „Lohn beim Entlassen“ für einen Arbeiter und den Hauswächter (heute nur intern: BE:521, WO:344) | Personal, Wohnhaus | Betrag steht erst hinterher in der Meldung |
| **kern** | Sperrgrund für Spitzel und Anklage als Abfrage; die Prüfungen stehen schon im Befehl (SG:372-398) | Gericht | Knopf bleibt frei, der Kern lehnt ab |
| **kern** | Testhilfe für Beweise, Verfahren und Gefangene (steht unter „Offen“: OB:24) | Gericht | Schritte 8 und 9 nur teilweise prüfbar |
| **darstellung** | Porträt und Figur aus derselben Quelle (Abschnitt 4) | alle | Fenster funktionieren, Gesichter weichen ab |
| Bild-KI, eigener Auftrag | Zeichen (V6), Bilder der fünf Häuser, Medaillons der Eigenschaften | alle | kurzes Wort bzw. leerer Platz |

---

## 8. Alle Fragen auf einen Blick

Die ausführliche Fassung mit Beispiel steht am Ende jedes Plans.

| Nr. | Frage | Empfehlung |
|---|---|---|
| P-1 | Klick auf „Personal“, „Familie“, „Rat“ gleich ins große Fenster? | **entschieden: ja** (Nutzer 27.12.2026) |
| P-2 | Rückfrage vor Entlassen und vor Anklage? | **entschieden: ja** (Nutzer 27.12.2026) |
| P-3 | Personal: Liste mit einem Blatt statt einer Karte je Person? | **entschieden: ja**, links Liste, rechts großes Blatt (Nutzer 27.12.2026) |
| W-1 | Klick auf das eigene Haus zeigt erst eine kleine Übersicht? | ja |
| W-2 | Drei Reiter statt fünf? | ja |
| W-3 | Zeilen „AP“ und „Feierabend“ im Wohnhaus weglassen? | ja |
| W-4 | Bei Stadtpalais und Stadthof ein Knopf zum Bauen? | ja |
| W-5 | „Aufstieg möglich“ mit Knopf zum Rathaus? | ja |
| F-1 | Zwei gleich gebaute Fenster: „Familie“ und „Person“? | ja |
| F-2 | Eigene Leute links in jedem Reiter? | ja |
| F-3 | Frühere Oberhäupter nur noch im Stammbaum? | ja |
| F-4 | Klick auf das Amt öffnet den Rat? | ja |
| R-1 | Rat und Gericht in einem Fenster? | ja |
| R-2 | Alle Anträge in einem Reiter? | ja |
| R-3 | Domprediger zum Reiter „Glaube“? | ja |
| R-4 | Auch über das Pflastern im Fenster abstimmen? | ja |
| R-5 | „Letzte Sitzung ansehen“ auch hier? | ja |

**Gestrichen, weil beantwortet:** Größe des Bildnisses und eigenes Bildnisfach (Charakterbaukasten) · Holzschnitt in Stammbaum und Chronik (OB:170) · Siegel „Bestechung“ immer sichtbar (Warnungen bleiben sichtbar, OB:257) · schlechte Laune als Kopfzeilen-Warnung (Rot nur für „steht“ oder „fehlt“, OB:315: das Siegel bleibt in der Zeile).

---

## 9. Wie geprüft wurde

- Alle vier Tafeln und die gebauten Fenster wurden am genannten Commit gelesen, dazu jeder Befehl, den eine Tafel an den Kern schickt.
- Die Fundstellen der alten Pläne wurden per Skript auf den heutigen Stand umgerechnet und die geänderten Zeilen einzeln nachgelesen.
- Ein zweites Skript hat für jede Angabe `Datei:Zeile` in diesem Ordner geprüft, dass es Datei und Zeile gibt, und den Inhalt zum Vergleich ausgegeben.
- Nicht geprüft: Aussehen, Leistung und Verhalten im Spiel. Maße der neuen Fenster sind Vorschläge.
