# Einbauplan 1: Personal

- **Empfehlung:** ein Fenster mit der Liste der Leute links und einem großen Blatt rechts. Heute hat jeder Arbeiter eine eigene Karte mit allen Knöpfen.
- **Umfang:** 7 Schritte, das kleinste der vier Fenster. Es legt nebenbei die gemeinsame Kopfzeile an (V1 in der [Übersicht](README.md)).
- **Größtes Risiko:** Das 3D-Personalbuch im Raum blendet genau diese Tafel ein und aus.
- **Fragen:** 3, am Ende.

Stand, Kürzel (PE, HS, …), Bausteine (B1–B14) und Lücken (V1–V7) stehen in der [Übersicht](README.md).

---

## 1. Was die Tafel heute kann

### 1.1 Öffnen und Kopf

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| 3D-Personalbuch: Kamera schwenkt, Buch schlägt auf, Tafel blendet ein | HB:52, HB:96, HB:117-119 | bleibt, das neue Fenster tritt an diese Stelle |
| Fach „Personal“, dann „Personalbuch“ | HF:258, HF:271 | gleich das Fenster (P-1, entschieden) |
| „Personalbuch“ in der Warnung des Werkstattfensters | WT:223, WT:253, HS:621 | unverändert; die Zeile „einstellen“ ist gewählt |
| „Beheben“ in der Kurzübersicht bei fehlendem Personal | BU:176 | ebenso |
| Brief „Zum Personalbuch“, auch beim Starthinweis | HM:452-455, LM:29 | unverändert |
| Plätze, Lohn im Jahr, Lohnstufe | PE:32 | zwei Plaketten (Plätze, Lohn); die Lohnstufe zeigt die Leiste unten |
| Schließt bei verkauftem Betrieb | IT:89-93 | ebenso |

### 1.2 Je Arbeiter

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Porträt nach Volk, Alter, Aussehen | PE:43-46 | klein in der Zeile, groß im Blatt, beide aus `PortraetAnzeige` |
| Name, Stufe, Nummer | PE:51-54 | Zeile und Kopf des Blatts; Nummer im Tooltip |
| Im Raum ausgewählt: goldener Name mit „»“ | PE:38, PE:53 | heller Rahmen wie im Werkstattfenster (WK:345-348) |
| Volk, Alter, Ware, „(Betrieb)“ ohne eigene Zuteilung | PE:55 | Blatt; Ware als kleines Warenbild, Zuteilung im Tooltip |
| Erfahrung bis zur nächsten Stufe mit Balken und Restzeit | PE:58-65 | Balken im Blatt, „noch 2 Jahre“ sichtbar; Stunden im Tooltip |
| „sammelt hier keine Erfahrung“ | PE:62 | kurzer Text statt der Restzeit |
| „Höchste Stufe erreicht.“ | PE:66 | voller Balken, Satz im Tooltip |
| Eigenschaft mit Gruppe und Wirkung | PE:68 | Medaillon im Blatt, Wirkung im Tooltip |
| Laune, Tempo, Dienstjahre | PE:71 | Laune und Tempo in Zeile und Blatt; Dienstjahre im Tooltip |
| „fehlt noch … Tage“ | PE:69-70 | Siegel in der Zeile, Text im Blatt |
| Lohn im Jahr; Grundlohn und Lohnstufe im Tooltip | PE:77, PE:90 | Blatt; Rechnung im Tooltip |
| Befördern mit Kosten, 1 AP, Sperrgrund | PE:78-86 | Hauptknopf im Blatt mit Kosten und AP |
| Prämie für einen, Sperrgrund | PE:87 | Knopf im Blatt |
| Entlassen, sofort | PE:88 | Knopf im Blatt, abgesetzt; mit Rückfrage (P-2, entschieden) |
| Neuer Vorarbeiter: eine von drei Eigenschaften, für immer | PE:93-107 | drei Karten im Blatt; Siegel in der Kopfzeile, bis gewählt ist |

### 1.3 Für den ganzen Betrieb

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Anfänger einstellen mit Lohn, Handgeld, Sperrgrund | PE:112-121 | Zeile „+ Lehrling“ am Ende der Liste, Kosten sichtbar |
| „Hier wird niemand eingestellt.“ | PE:113 | die Zeile fehlt dann |
| Lohnstufe knapp, üblich, gut mit Faktor und Laune, Sperrgrund | PE:127-136 | drei Knöpfe in der Leiste unten |
| Prämie an alle mit Kosten, Sperrgrund, Wirkung im Tooltip | PE:137-140 | Knopf in der Leiste unten |

### 1.4 Was an anderer Stelle bleibt

| Funktion | Fundstelle | Warum |
|---|---|---|
| Kleines Fenster mit Leuten und „einstellen“ | HF:258-273 | entfällt (P-1, entschieden); Liste, Einstellen und Sperrgrund stehen dann im großen |
| Umland: Leute mit „−“ und „+“ | BV:404-413, BV:828-829 | dort gibt es keinen Innenraum |
| Einer Ware zuteilen | WK:361-369 | gehört zum Werkstattfenster |
| Wer der Wache wo Dienst tut | WP:25-49 | eigener Wachplan |

---

## 2. Bausteine

| Aus dem Gebauten | Fundstelle | Nutzung hier |
|---|---|---|
| `TischFenster` | TF:9 | Hülle, Nadel, Größe |
| `TischListe` mit Gruppen | TL:12, TL:33 | Leute nach Stufe |
| `TischZeile` | MT:279 | Zeile mit Tooltip; Muster für Bild, Name, Zahl, Balken, Siegel: LT:206-230 |
| `Tisch.Mulde` mit rollendem Inhalt | TI:71, Muster LT:232-242 | das Blatt |
| Anklickbares Gesicht | WK:317-358 | Vorlage für die Zeile mit Gesicht (V4) |
| `Tisch.Plakette`, `Tisch.Siegel`, `Tisch.Knopf` | TI:55, TI:79, TI:10 | Kopf, Warnungen, Leiste |
| `Warenbild` | `Warenbild.cs:9` | Ware des Arbeiters |
| `TischBalken` | FT:1694 | Erfahrung |
| Meldung im Fenster | TF:63 | abgelehnter Befehl |
| `UiHilfe.ApKosten` | UH:91 | Befördern |

**Es fehlt:** gemeinsame Kopfzeile mit Warnung (V1), Zeile mit Gesicht (V4), allgemeine Rückfrage (V2, für P-2), Zeichen für Laune und Tempo (V6), Medaillons der Eigenschaften (bis dahin zeichnet `ZugIcon` einen Ring mit Anfangsbuchstaben, CA:342, CA:381-387; die Klasse nimmt heute nur Charakterzüge an).

---

## 3. Aufteilung

Innen 1164 Einheiten breit: Liste 480, Blatt 674.

```
┌ Personal · Gießerei am Tor ──[(!) Eigenschaft wählen <Wählen>]──[Plätze 2/2][Lohn 360]─(n)(?)(×)─┐
│ ┌ Pergament ─────────────────────────┐ ┌ Vertiefung ───────────────────────────────────────────┐ │
│ │ v GESELLEN                         │ │ ┌──────────────┐ Els Brandt · Gesellin                │ │
│ │ [Kopf] Els Brandt    62   110 %    │ │ │ Platz für    │ Mensch · 24 Jahre     [Dolch]        │ │
│ │ v LEHRLINGE                        │ │ │ das 3D-      │ Laune 62    Tempo 110 %              │ │
│ │ [Kopf] Jost Weber    31    90 % (!)│ │ │ Porträt      │ Lohn 240 im Jahr      (Medaillon)    │ │
│ │                                    │ │ │ 256 × 256    │ Erfahrung ######----  noch 2 Jahre   │ │
│ │ + Lehrling · Lohn 120, Handg. 100  │ │ └──────────────┘ [BEFÖRDERN 400 · 1 AP]               │ │
│ │                                    │ │                  [Prämie 30]            [Entlassen]   │ │
│ └────────────────────────────────────┘ └───────────────────────────────────────────────────────┘ │
│ Lohn [knapp ×0,8][ÜBLICH ×1][gut ×1,25]      Meldung                     [Prämie an alle 60]     │
└──────────────────────────────────────────────────────────────────────────────────────────────────┘
   Namen und Zahlen sind Beispiele. (n) Nadel
```

- **Enge Fassung** (unter 620 Höhe, FT:1725): Liste 480 bleibt, Zeilen 48 statt 60, Porträt 128, das Blatt rollt.
- **Platz:** Höchstens 8 Leute (Diebesgilde WJ:1115, Garnison WJ:1118), sonst 2 bis 6. Acht Zeilen zu 60 passen nicht ohne Rollen in die Liste [gerechnet]; die Zeile „+ Lehrling“ steht darum bei leerem Platz ganz oben und bei vollem Haus unten.
- **Reihenfolge** fest nach Stufe und Nummer. Nie nach Laune sortieren, sonst springen die Zeilen.
- **Vorauswahl beim Öffnen:** offene Wahl der Eigenschaft, dann mögliche Beförderung, dann schlechteste Laune, sonst der erste.

**Sichtbar:** Name, Stufe, Laune, Tempo, Ware, Lohn, Restzeit, alle Kosten und AP, „für immer“ bei der Wahl, Ausfall.
**Im Tooltip:** Nummer, Dienstjahre, Lohnrechnung, Stunden, Wirkung von Eigenschaft, Prämie und Lohnstufe, ganzer Sperrgrund.

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| Niemand arbeitet hier | Liste nur mit „+ Lehrling“, Siegel in der Kopfzeile wie im Werkstattfenster (WT:198), Blatt leer mit zwei Wörtern |
| Alle Plätze besetzt | Zeile „+ Lehrling“ blass, Grund im Tooltip |
| Beförderung gesperrt | Knopf grau, Grund aus dem Kern im Tooltip |
| Laune unter 35 (PE:72) | Siegel in der Zeile. Das kleine Fenster warnt erst unter 30 (HF:262); eine Grenze wählen, Vorschlag 35 |
| Fällt aus | Gesicht blass, Siegel, „fehlt noch 2 Tage“ |
| Wahl offen | Siegel und Knopf in der Kopfzeile, drei Karten im Blatt |
| Arbeiter kündigt bei offenem Fenster | nächste Zeile gewählt, Meldung unten |
| Dieb, Wache, Schreiber | Stufennamen kommen aus den Daten |

---

## 5. Schritte

Neue Klasse `PersonalTischAnzeige : TischFenster`, daneben `Personalliste.cs` ohne Godot.

| Nr. | Schritt | Risiko | Abnahmebild | Klicktest |
|---:|---|---|---|---|
| 1 | **Entwurf zeigen:** zwei Fassungen als Bild (Liste mit Blatt; Karte je Person) | niedrig | die zwei Bilder | – |
| 2 | **Gemeinsame Kopfzeile** (V1: Warnung, Kasse) aus Markt und Werkstatt herauslösen | mittel: drei fertige Fenster | Markt, Werkstatt, Karren vorher und nachher gleich | K1 |
| 3 | **Leeres Fenster und Liste:** Gruppen, Gesichter, Laune, Tempo, „+ Lehrling“; Rechenteile mit Tests | niedrig | 0, 2 und 8 Leute | K2 |
| 4 | **Blatt:** Porträt, Werte, Befördern, Prämie, Entlassen | mittel: kostet Geld und AP | jeder Sperrgrund einmal | K3, K4, K5 |
| 5 | **Eigenschaft wählen, Leiste unten** | mittel: Wahl gilt für immer | drei Karten, danach Medaillon; jede Lohnstufe | K6 |
| 6 | **Anschluss:** 3D-Buch, Fach, Brief, Werkstattfenster; Raumwechsel schließt | **hoch:** Buch und Fenster im Takt | Buch auf, Fenster darüber, Buch zu | K7 |
| 7 | **Größen, Tastatur, alte Tafel weg, Doku** | mittel | 1280 × 800, 1920 × 1080, 2560 × 1080; 150 % und 200 % | K8 |

**Zu Schritt 6, die Stellen im Code:**
- `BuchTafel` liefert heute die alte Tafel (HB:52), `BuchSchliessen` nennt sie ein zweites Mal (HB:72). Das neue Fenster gehört in den Zweig der Familie (HB:73): Er schließt auch ein festgehaltenes Fenster. Die im alten Plan vorgesehene Sperre der Nadel entfällt damit.
- Neu in die Liste der großen Fenster (HS:866) und in die Schließliste beim Raumwechsel (HS:570-574). Aus `_innenTafeln` heraus (HS:966); dort würde es jedes andere Fenster schließen, auch mit Nadel (HS:870, HS:901).
- Die im Raum gewählten Arbeiter kommen als Vorwahl mit, wie beim Werkstattfenster (HS:1014).

---

## 6. Klicktest

`TREIBER=vulkan tools/klicktest/lauf.sh <ordner> 20 "<aktionen>" -- <optionen>`. Grundoptionen: `--innen=1 --tafel=personal --vermoegen=5000`.

| Nr. | Ablauf | Bestanden, wenn |
|---|---|---|
| K1 | `--markt=1`; `--innen=1 --tafel=produktion`; `--innen=1 --tafel=karren` | Bilder wie vor Schritt 2 |
| K2 | `--einstellen=Lehrling`; `--beruf=Dieb`; „+ Lehrling“ bis voll | Plakette zählt mit, Zeile dann blass mit Grund |
| K3 | mit `--spulen=<Ticks>` Erfahrung sammeln, „Befördern“ bei Tempo 4 eine Sekunde halten | genau eine Beförderung, 1 AP weniger |
| K4 | ohne `--vermoegen` | Knöpfe grau mit Grund, kein Befehl |
| K5 | „Entlassen“ | Person weg, nächste gewählt, Kosten gebucht; erst die Rückfrage (P-2) |
| K6 | Vorarbeiter erreichen (mehrere Jahre vorspulen [vermutet]) | Karte gewählt, Medaillon da |
| K7 | `--innen=1 --buch=personal`; Esc; dasselbe mit gesetzter Nadel | Buch klappt zu, Kamera zurück, kein Fenster bleibt |
| K8 | `--uigroesse=150`, `200`; Tab, Pfeile, Leertaste nach Klick | nichts abgeschnitten, Kamera steht, Pause statt zweitem Klick |

**Tests ohne Fenster:** Vorauswahl in der genannten Reihenfolge; jede Person in genau einer Gruppe.

**Fehlt:** eine Startoption für einen frischen Vorarbeiter. Vorschlag `--vorarbeiter=1`, gebaut in Schritt 5; ob das ohne **kern** geht, ist zu prüfen.

---

## 7. Fragen an dich

**Entschieden (Nutzer 27.12.2026): P-1, P-2 und P-3 jeweils wie empfohlen.** Klick auf „Personal“, „Familie“ oder „Rat“ öffnet gleich das große Fenster; Rückfrage vor „Entlassen“ und „Anklage erheben“; links die Liste, rechts ein großes Blatt zur gewählten Person.

**P-1. Soll ein Klick auf das Fach gleich das große Fenster öffnen?** Bei „Lager“ und „Produktion“ hast du ja gesagt. Heute kommt bei „Personal“, „Familie“ und „Rat“ erst ein kleines Fenster dazwischen. *Beispiel: Klick auf „Personal“, und die Liste deiner Leute ist da; heute musst du noch auf „Personalbuch“ klicken.* **Empfehlung: ja, bei allen dreien.** Was das kleine Fenster zeigt, steht auch im großen.

**P-2. Soll das Spiel vor „Entlassen“ kurz nachfragen?** Dieselbe Frage gilt für „Anklage erheben“ im Gericht. *Beispiel: „Els Brandt entlassen? Kostet 80 Gulden Lohn bis heute.“ mit „Entlassen“ und „Abbrechen“.* **Empfehlung: ja**, wie beim Karrenverkauf. Beides lässt sich nicht zurücknehmen.

**P-3. Reicht ein großes Blatt für die gewählte Person?** Heute stehen die Knöpfe bei jedem einzeln, und man rollt. *Beispiel: links „Els“ anklicken, rechts „Befördern“.* **Empfehlung: ja.** Dafür kostet Befördern manchmal einen Klick mehr. Der Entwurf in Schritt 1 zeigt dir beide Fassungen.
