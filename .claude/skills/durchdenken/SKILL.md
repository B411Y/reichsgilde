---
name: durchdenken
description: Planungsprozess für Reichsgilde bei großen Vorhaben und Designfragen (neues Feature, Balancing, Architektur, Spielstand, Mehrspieler, Grafik-Pipeline, Leistung, Lizenzen). Nicht für Statusmeldungen, Agentenberichte, kleine Fehlerbehebungen oder Einzeiler.
---

# Durchdenken (Reichsgilde)

Gilt für den Teamleiter (Hauptsitzung) bei Vorhaben mit mehr als etwa 1 Tag Aufwand oder mit Folgen für Spielstand, Mehrspieler, Balancing, Lizenzen oder den Stil. Mitglieder nutzen bei Designfragen an den Teamleiter die Schritte 2–4 in Kurzform.

## Ausgabe: zweistufig
- Im Chat: Kurzfassung nach den ADHS-Regeln (erste Zeile = Empfehlung, höchstens 5 Punkte je Liste, Aufwand in Stunden, ein nächster Schritt).
- Vollständige Analyse (Schritte 3–5) als Datei im Scratchpad bzw. Notizordner, im Chat nur der Pfad.

## Ablauf

### 1. Klären
- Unklar? Höchstens 3 Rückfragen, je mit empfohlener Option.
- Nicht raten bei Designfragen (Regel „Nichts dazuerfinden“).
- Klar: direkt weiter.

### 2. Festlegen
- Gewählte bzw. empfohlene Option nennen.
- Zentrale Annahme in einem Satz.
- Gegen Bestehendes prüfen: CLAUDE.md, Bereichsdatei, Gedächtnis-Pläne. Widerspricht es einer früheren Nutzerentscheidung, das zuerst sagen.

### 3. Lösungswege
- Die 2–3 stärksten Wege, empfohlener zuerst.
- Je Weg: ein Satz, Stärke, Schwäche, Aufwand (Stunden), Bereich (kern, darstellung, modelle …), Ort (NAS oder Grafik-PC).

### 4. Gegenprüfung (Red-Teaming)
- Je Weg mindestens ein konkreter Fehlerfall.
- Reichsgilde-Prüfliste, nur die zutreffenden Punkte:
  - Spielstand: alte Stände laden, Datenversion, neues Feld abwärtskompatibel
  - Determinismus/Mehrspieler: DetMathe, Zufallsquelle, keine Dictionary-Reihenfolge, Gleichheit Linux/Windows, Befehle statt Direktzugriff
  - Balancing: Ziel 8–12 Jahre bis Bürger für alle Berufe, ±10 % Vermögen, drei Führungsstile, gerecht zu den anderen Berufen
  - Leistung: Mindestanforderung 8 GB VRAM, viele Figuren gleichzeitig, Dreiecksgrenzen, NAS nur 4 Kerne
  - Assets und Lizenzen: Protokollzeile, kein CC BY-SA, nichts Nichtkommerzielles, gekaufte Assets nie roh, nichts aus dem Original-Spiel
  - Stil: malerischer Realismus (Palette C), Oberfläche über das zentrale Theme
  - Prüfbarkeit: Wie wird es im Klicktest bzw. per Messung belegt?
  - Umfang: Was ist der kleinste Schritt, den der Nutzer abnehmen kann?
- Bei Gewicht: unabhängiger Prüfer bzw. Kritiker ohne die eigene Deutung.

### 5. Vorab-Fehleranalyse (Pre-Mortem)
- Annahme: Das Vorhaben ist nach dem Merge gescheitert.
- 2–3 konkrete Szenarien, je Wahrscheinlichkeit (HOCH/MITTEL/NIEDRIG), Folge, Gegenmaßnahme. HOCH zuerst.

### 6. Ergebnis
- Ganz oben im Chat: Empfehlung und nächster Schritt.
- Dann: Schritte als nummerierte Liste mit Aufwand, Bereich, Modell/Aufwand.
- Unsicheres markieren: [belegt] gemessen bzw. gelesen, [geschätzt] Annahme.

## Stil
- Deutsch, kurze Sätze, keine Emojis, keine Floskeln.
- Empfohlene Option immer zuerst.

## Nicht anwenden
- Statusmeldungen, Agentenberichte, kleine Fehlerbehebungen.
- Einfache Faktenfragen.
- Wenn der Nutzer schon entschieden hat: dann nur umsetzen.
