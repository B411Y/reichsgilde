# Auftragsliste Reichsgilde

**Stand:** 01.01.2027, 12:15 Uhr

„Zu bestätigen“ heißt: aus dem Tagebuch nicht sicher belegt. „Lokal“ heißt: noch nicht auf GitHub.

## Teamleiter (Claude, NAS)

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| Gemeinsame Auftragsliste und Regeln dazu | infra | `auftragsliste`, `infra/auftragsliste-regeln` | `CLAUDE.md`, `AGENTS.md`, `opencode.json`, `.claude/teamleiter.md`, `docs/bereiche/infra.md` | lokal gebaut, wartet auf Ansehen und Ja (AL-1) | 01.01. 12:09 |
| Linux-Probe des fertig berechneten Spielpakets | Teamleiter | keiner | Test auf der NAS | wartet auf das Paket vom PC (Nachtlauf) | 01.01. 09:49 |
| Merge-Frage Kleidungspaket | Teamleiter | `rg/kleidung2` | Kleidung der Figuren | zurückgestellt, bis die neuen Körper drin sind | 01.01. 12:04 |

## PC-Agent (Claude, Grafik-PC)

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| A: neue Körper (Schultern, Füße, Gang, Losgehen) | PC-Agent | zu bestätigen | Körpermodelle und Bewegungen aller Figuren | freigegeben, lokal | 01.01. 12:04 |
| B: Schuhe und Strümpfe, danach C: zusammenführen | PC-Agent | zu bestätigen | Figurenmodelle | nach A | 01.01. 12:04 |
| D: Mönchskutte und Lumpen auf den neuen Körpern | PC-Agent | `figuren/kutte-lumpen` | Kleidung | angehalten bis nach C | 01.01. 12:03 |
| Alte Körper löschen | PC-Agent | zu bestätigen | alte Körpermodelle | erst nach Einbau, Prüfung und Zeigen | 01.01. 12:09 |
| Tonsur nur noch bei menschlichen Mönchen | PC-Agent | `figuren/kutte-lumpen` | Frisuren | gebaut und geprüft, lokal; Volltest und Porträtbild nachts | 01.01. 11:44 |
| Haar des Wagenverkäufers blendet nicht mit | PC-Agent | `rg/kleidung2` | Figuren mit Haar, Bart, Hut | behoben, lokal; Volltest und Spielbild nachts | 01.01. 06:34 |
| Ladebild wartet auf Figuren, Daten fertig mitliefern | PC-Agent | `darstellung/laden-fertig` | Laden, Export | Code fertig, lokal; Messung verschoben | 01.01. 12:04 |
| Fehler: geänderte Bewegungen nicht neu berechnet | PC-Agent | `fix/bewegungsschluessel` | Export-Ablage der Bewegungen | lokal; Volltest und echter Export offen | 01.01. 10:24 |
| 3D-Handschuh beim Laden (Probe, Standard aus) | PC-Agent | `darstellung/laden-handschuh` | Ladebild | gebaut, lokal; Messung nachts, sichtbarer Start nur mit Ja des Nutzers | 01.01. 07:27 |

## Vertreter (OpenCode, Grafik-PC; nur für Notfall oder ausdrücklichen Nebenauftrag)

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| noch kein Auftrag | | | | | |

## Wartet auf den Nutzer

| Kennung | Frage | Empfehlung |
|---|---|---|
| AL-1 | Auftragsliste und Regeln dazu veröffentlichen? | zu bestätigen |
| LD-6 | Vorlagen für Bauen und Feuer vorab laden? | Ja, erst messen |
| GS-14 | Neue Einrichtung der Goldschmiede (`modelle/schmiede-s3-einrichtung`) mergen? | zu bestätigen |
| SD-1 | Im Tagebuch noch als offen geführt, Fragetext zu bestätigen | zu bestätigen |
| ohne | Übrige offene Fragen aus dem Bericht vom 31.12. | zu bestätigen |

## Als Nächstes

1. Neue Körper einbauen (A bis C), dann Bilder aller acht Figuren barfuß zeigen.
2. Nachtlauf am PC, erst nach „Gute Nacht“: Handschuh-Messung, Volltests.
3. Mönchskutte und Lumpen auf den neuen Körpern neu bauen und zeigen.
4. Merge-Frage zum Kleidungspaket, danach alte Körper löschen.

## Zuletzt fertig (gemergt, höchstens zehn)

| Datum | PR | Was |
|---|---|---|
| 30.12. | #750 | Schmiede Stufe 1: neue Einrichtung, Ruß und Schatten der Esse |
| 30.12. | #749 | Sammelstand: Relief, Code-Durchsicht, Schulden und Geheimnisse, Bausystem, Heumarkt |
| 29.12. | #747 | Neue Hand für alle Völker |
| 29.12. | #746 | Relief richtig herum: Kamine, Baumrinde, Zaun, Schornstein |
| 29.12. | #745 | Kölner Heumarkt |
| 29.12. | #744 | Einzug ohne Stillstand, Ruß nach Bränden, Kleinkram |
| 28.12. | #743 | Heller Schornstein, schwächeres Deckenlicht |
| 28.12. | #742 | Flache Füße im Stand |
| 28.12. | #741 | Neues Gesicht der Menschenfrau, kürzerer Hals (auch Elbin) |
| 28.12. | #740 | Vier Kamine mit Eisenarm in den Wohnstuben |
