# Auftragsliste Reichsgilde

**Stand:** 02.01.2027, 06:35 Uhr

„Zu bestätigen“ heißt: aus dem Tagebuch nicht sicher belegt. „Lokal“ heißt: noch nicht auf GitHub.

**Vertretung beendet:** Alle vier Unteragenten am 02.01. um 06:32 auf Nutzerwunsch gestoppt. Vertreter pausiert bis zur ausdrücklichen Reaktivierung als Mitarbeiter. PC-Agent nicht reaktiviert. Teamleiter: vor Fortsetzung `Austausch/vertreter/UEBERGABE_TEAMLEITER_2027-01-02.md` lesen und die lokalen Änderungen auf dem Grafik-PC einschließlich neuer Dateien sichern. Keine Spielzweige veröffentlicht oder zusammengeführt.

## Teamleiter (Claude, NAS)

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| Gemeinsame Auftragsliste und Regeln dazu | infra | `auftragsliste`, `infra/auftragsliste-regeln` | `CLAUDE.md`, `AGENTS.md`, `opencode.json`, `.claude/teamleiter.md`, `docs/bereiche/infra.md` | Liste ist online, Regeln im PR #751, Merge-Ja liegt vor (AL-1), Merge nach grünen Prüfungen | 01.01. 12:09 |
| Linux-Probe des fertig berechneten Spielpakets | Teamleiter | keiner | Test auf der NAS | wartet auf das Paket vom PC (Nachtlauf) | 01.01. 09:49 |
| Merge-Frage Kleidungspaket | Teamleiter | `rg/kleidung2` | Kleidung der Figuren | zurückgestellt, bis die neuen Körper drin sind | 01.01. 12:04 |

## PC-Agent (Claude, Grafik-PC)

**PAUSIERT seit 01.01. 13:46** auf Wunsch des Nutzers, weiter erst auf sein Wort. Es läuft nichts.

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| **Vorrang:** Neue Körper ins Spiel: neue Füße und neuer Gang für alle acht Körper | PC-Agent | `figuren/koerper-neu` | `game/assets/modelle/figuren/koerper` | **pausiert**, Stand davor: Runde 1: Füße, Gang und Beine in Ordnung, Menschen vom Prüfer angenommen; Runde 3 läuft seit 13:19 (Unterarm Zwerg und Halbling, Elben im Stehen, Hände im Sitzen) | 01.01. 12:10 |
| Losgehen und Anhalten ohne Gleiten | PC-Agent | `figuren/koerper-zusammen` (eigener Commit, später) | `game/scripts/Stadtansicht.Koerper.cs`, nur Darstellung | **pausiert**, Stand davor: Studie beendet, kein Weg gut genug, nichts eingebaut; heutiger Übergang bleibt, eigene Anfangs- und Endschritte später nur auf Nutzerwunsch | 01.01. 12:53 |
| Kleidungszweig, Schultern und `alte-figuren-raus` in einem Stand, dazu Prüfsummen-Sperre gegen alte Körper | PC-Agent | `figuren/koerper-zusammen` (Leitstand, 2b7b517ee) | Figuren, Kleidung, Bärte, Räume, Bewegungen | **pausiert**, Stand davor: zusammengeführt und geprüft, nichts verloren, lokal; zwei Figurentests noch rot (Wollkittel zurückgestellt, Lederschürze nach dem Körpereinbau), Volltest nachts | 01.01. 12:13 |
| Altes Figurenmodell ganz entfernen (`figuren/probe`, `figur_<volk>.glb`), im selben Paket | PC-Agent | `figuren/koerper-zusammen` | `game/scripts/Stadtansicht.*` (Figuren, Räume, Fuhrleute, Wachen), `FigurenBaukasten.cs`, Figurentests | **pausiert**, Stand davor: Umbau im Code fertig, lokal (2b7b517ee), Prüfer hat Mängel gefunden, Nachbesserung läuft; alte Dateien werden danach im Zweig gelöscht; Kinder fehlen danach vorerst; Löschen auf Laufwerk D erst nach Einbau und Zeigen | 01.01. 12:12 |
| Eigene Körper für Ork und Oger einsetzen | PC-Agent | `figuren/koerper-zusammen` | Ork, Oger | **pausiert**, Stand davor: nach dem Ausbau des alten Modells | 01.01. 12:13 |
| Nachtlauf: Handschuh-Messung, Volltests, Spielbilder und Ladezeit der neuen Körper | PC-Agent | mehrere | nur Messen und Testen | **pausiert**, Stand davor: geplant, erst nach „Gute Nacht“ | 01.01. 12:10 |
| Mönchskutte und Lumpen auf den neuen Körpern | PC-Agent | `figuren/kutte-lumpen` | Kleidung | **pausiert**, Stand davor: angehalten | 01.01. 12:03 |
| Vorgemerkt, jetzt nicht: falscher Schulterschatten am Wollkittel | PC-Agent | keiner | Kleidung | **pausiert**, Stand davor: vorgemerkt | 01.01. 12:12 |
| Tonsur nur noch bei menschlichen Mönchen | PC-Agent | `figuren/kutte-lumpen` | Frisuren | **pausiert**, Stand davor: gebaut und geprüft, lokal; Volltest und Porträtbild nachts | 01.01. 11:44 |
| Haar des Wagenverkäufers blendet nicht mit | PC-Agent | `rg/kleidung2` | Figuren mit Haar, Bart, Hut | **pausiert**, Stand davor: behoben, lokal; Volltest und Spielbild nachts | 01.01. 06:34 |
| Ladebild wartet auf Figuren, Daten fertig mitliefern | PC-Agent | `darstellung/laden-fertig` | Laden, Export | **pausiert**, Stand davor: Code fertig, lokal; Messung verschoben | 01.01. 12:04 |
| Fehler: geänderte Bewegungen nicht neu berechnet | PC-Agent | `fix/bewegungsschluessel` | Export-Ablage der Bewegungen | **pausiert**, Stand davor: lokal; Volltest und echter Export offen | 01.01. 10:24 |
| 3D-Handschuh beim Laden (Probe, Standard aus) | PC-Agent | `darstellung/laden-handschuh` | Ladebild | **pausiert**, Stand davor: gebaut, lokal; Messung nachts, sichtbarer Start nur mit Ja des Nutzers | 01.01. 07:27 |

## Vertreter (OpenCode, Grafik-PC) – alle Aufträge gestoppt, Übergabestand

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| Teamleitung und PC-Arbeit übernommen: Weg A | Vertreter, Astra; DeepSeek Venice High | `oc/koerper-a` ab `figuren/koerper-zusammen` | Figuren, Tests, Baukasten | Acht Körper lokal eingebaut. KÖ-1 lokal abgeschlossen, 3/3 Ladestellentests grün. Bodenhub fern, Sitzfinger (3b), Achselnormalen, Lederschürze, Rechte und Altprotokolle offen. | 01.01. 14:01 |
| Raumhaltungen, Runde 1 von höchstens 2 | DeepSeek V4.1 Flash 1214 Free, High; Leitung und Prüfung Astra | `oc/raumhaltung` | Stehen und Sitzen der acht Körper, eigene Arbeitskopie | Vorbereitung geprüft: 392 synthetische Prüfungen grün, Handziel für alle acht korrigiert. Echte Sitzflächen und Haltungen erst nachts nach Freigabe. | 01.01. 14:26 |
| Bilder und Folgearbeiten | Vertreter | noch offen | Figuren | Nach Prüfung Bilder, Lederschürze, Ork und Oger. Kutte und Lumpen nur auf neuen Körpern. | 01.01. 14:01 |
| PA-1 Modellinventar | DeepSeek Venice High, Prüfung Astra | `oc/pa1` | 3D-Modelle | Geprüft für 252e4618e: 688 Modelldateien, 355 Figurenbestandteile, 49 Gruppen gleicher Inhalte. Keine Löschung. | 01.01. 14:42 |
| PA-2 Dokumentation | DeepSeek Venice High, Prüfung Astra | `oc/pa2` | Dokumentation | Statische Stichproben abgeschlossen, 12 Hinweise mit Korrekturvorschlägen. Projektdokumentation unverändert. | 01.01. 14:42 |
| PA-3 Testabdeckung | DeepSeek Venice High, Prüfung Astra | `oc/pa3` | Code und Tests | Statische Analyse fertig. Acht Testlücken, vorrangig Zeitwerte, Spielstände und Befehle. Keine Laufzeitprüfung. | 01.01. 14:42 |
| PA-4 Mehrspieler-Lobby | DeepSeek Venice High, Prüfung Astra | `oc/pa4` | Mehrspieler | Technische Vorbereitung fertig, Stichprobe geprüft. Platzvergabe und individuelle Würfe vorgeschlagen. Keine Implementierung. | 01.01. 14:42 |
| PA-5 Bewegungen | DeepSeek Venice High, Prüfung Astra | `oc/pa5` | Baukasten | Inventar mit 19 Tätigkeitsgruppen fertig. Werkzeugwerte für Ziehen 8/8, Tragen 2/8, Hacken 1/8; keine neuen Animationen. | 01.01. 14:42 |
| KW-A Marktwege | Astra Mittel / DeepSeek Venice High | `oc/karren-wege` | Kern, Darstellung | Stopp bei Stand 18, 132 Tests grün. Unbeobachtete Fahrten und zu weit reservierte Plätze offen. | 01.01. 15:29 |
| KW-B Passanten | Astra Mittel / DeepSeek Venice High | `oc/karren-passanten` | Stadtansicht, Passanten | Stopp Teil 19: fünf neue Tests rot. Bildrand, sichtbare Lage, Rückkehr und Bodensperren offen. | 01.01. 19:44 |
| KW-C Zielwechsel | Astra Mittel / DeepSeek Venice High | `oc/karren-ziel` | Karrenbefehle, Fahrt | Mehrfachwechsel und Bildzeit nach Verkauf statisch bestätigt. 48 gezielte Tests grün. Bedienung und Spielprüfung offen. | 01.01. 19:44 |
| D-1 Speicherplatz | DeepSeek Venice High, Prüfung Astra | keiner | Projektdaten auf D | Abgeschlossen. D-2 C: Nichts löschen. Alle neun Godot-Importcaches bleiben erhalten. | 01.01. 19:49 |
| KH-A Karren und Handel | Astra Mittel / DeepSeek Venice High | `oc/karren-handel` | Bedienung, Oberfläche, Stadtansicht, Kern (Wagenziele) | Stopp Einbau 17: Altanschluss und neue Tests ungeprüft. 173 Tests grün nur in Einbau 16. Umleitung braucht KW-C. TEST-1 verbraucht. | 01.01. 17:41 |

## Wartet auf den Nutzer

| Kennung | Frage | Empfehlung |
|---|---|---|
| GS-14 | Goldschmiede Stufe 2 und 3 hochladen und mergen, sobald alle Prüfungen grün sind? | Ja |
| SD-1 | Neues Strohdach: A, B oder C? | C |
| LD-6 | Vorlagen für Bauen und Feuer schon am Ladebild laden (vorher Speicher messen)? | Ja |
| LD-2 | Große Ladeschritte aufteilen? | Ja |
| KL-51 | Aussehen der Botentasche | Ja |
| KL-52 | Aussehen des Eisenhuts | Ja |
| BA-8 | Form des Dreizopf-Barts | Ja |
| NO-3 | Nonne | Ja |
| AE-2 | Sollen weite Ärmel schwingen? | Ja |
| VK-13 | Höchstens sechs Spielstunden Wartezeit am Tor? | Ja |
| SH-1 | Ersten Start mit leerem Shader-Speicher messen? | Ja |

## Als Nächstes

1. Bei Übernahme zuerst lokale Arbeitskopien sichern, Teil 19 und Einbau 17 prüfen. Neue Körper lokal eingebaut, Sichtprüfung offen. Keine Löschung ohne eigenes Ja zur genauen Liste.
2. Raumhaltungen separat vorbereiten und prüfen. Messungen und Spielstarts erst nachts nach „Gute Nacht“.
3. Geprüfte Bilder zeigen. Zwerg und Halbling (Männer) seitlich und im Gang erst mit korrigierter Hose.
4. Lederschürze, Ork und Oger einsetzen. Kutte und Lumpen nur auf neuen Körpern. Parallel sind PA-1 bis PA-5 freigegeben.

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
