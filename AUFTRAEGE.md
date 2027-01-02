# Auftragsliste Reichsgilde

**Stand:** 02.01.2027, 07:28 Uhr

„Zu bestätigen“ heißt: aus dem Tagebuch nicht sicher belegt. „Lokal“ heißt: noch nicht auf GitHub.

**Vertretung beendet:** Alle vier Unteragenten am 02.01. um 06:32 auf Nutzerwunsch gestoppt. Vertreter pausiert bis zur ausdrücklichen Reaktivierung als Mitarbeiter. PC-Agent nicht reaktiviert. Teamleiter: vor Fortsetzung `Austausch/vertreter/UEBERGABE_TEAMLEITER_2027-01-02.md` lesen und die lokalen Änderungen auf dem Grafik-PC einschließlich neuer Dateien sichern. Keine Spielzweige veröffentlicht oder zusammengeführt.

## Teamleiter (Claude, NAS)

**Stand 02.01.2027:** Vertretung durch OpenCode beendet, Teamleiter und PC arbeiten wieder. #751 ist gemergt (`main` 252e4618e), kein PR offen, kein Merge-Ja offen. Leitstand neue Körper: `oc/koerper-a`, e5b1b0c07.

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| 1. Körperform Zwerg, Zwergin, Halbling, Halblingsfrau: weicher Nacken-Schulter-Übergang, dünnere Arme, Männer breitere Schultern, Frauen Schultern senken | PC | `oc/koerper-a` | Körpermodelle | beauftragt, Bestätigung des PC steht aus, erst Vorschaubilder an den Nutzer | 02.01. |
| 2. Raumhaltungen Menschen und Elben, Zwerge und Halblinge nach der neuen Form | PC | zu bestätigen | Stehen und Sitzen in Räumen | läuft | 02.01. |
| 3. Nebenesse der Goldschmiede durch kleinere Fassung der neuen Esse ersetzen | PC | zu bestätigen | Goldschmiede | beauftragt, Bestätigung des PC steht aus | 02.01. |
| 4. Passanten an Karren (Fehlerbehebung) | PC | zu bestätigen | Passanten, Karren | läuft | 02.01. |
| LÖ-3 (Ja): 50 alte Dateien | PC | `oc/koerper-a` | alte Figurendateien | nach den Raumhaltungen | 02.01. |
| Strohdach C als 3D-Modell | NAS | `modelle/strohdach-3d` | Strohdach | läuft | 02.01. |
| Nachprüfung der vier Karrenstände | NAS | `sicherung/karren-*-0201` | Karren | läuft | 02.01. |
| Danach auf den neuen Körpern: KB-1 (Probe mit Gedrängeprüfung), NO-3 Nonne (Kragen und Schleier enger), AE-2 schwingende Ärmel, KL-52 Eisenhut mit weicherem Haar beim Menschenmann, BA-8 Dreizopf glätten, KL-51 Botentasche | PC | zu bestätigen | Figuren, Kleidung | danach | 02.01. |
| Nebenher: VK-13 höchstens 2 Spielstunden Wartezeit, LD-2 | PC | zu bestätigen | Tor, Laden | danach | 02.01. |
| SH-1 und LD-6 (erst Speicher messen) | PC | zu bestätigen | Messen, Laden | nachts nach „Gute Nacht“ | 02.01. |
| Linux-Probe des fertig berechneten Spielpakets | Teamleiter | keiner | Test auf der NAS | wartet auf das Paket vom PC (Nachtlauf) | 01.01. 09:49 |
| Merge-Frage Kleidungspaket | Teamleiter | `rg/kleidung2` | Kleidung der Figuren | zurückgestellt, bis die neuen Körper drin sind | 01.01. 12:04 |

**Entschieden:** GS-14 Nein, noch nicht (Goldschmiede nicht mergen, erst die neue Nebenesse zeigen und neu fragen). PA-10 später. SD-1 = C. Die Forgejo-Testläufe macht der Nutzer später.

## PC-Agent (Claude, Grafik-PC)

**Wieder in Arbeit seit 02.01.** Stopp vom Nutzer aufgehoben. Spielstarts, Messungen und Volltests erst nach „Gute Nacht“.

| Auftrag | wer | Branch | Dateien/Bereich | Stand | seit |
|---|---|---|---|---|---|
| **Vorrang:** Neue Körper ins Spiel: neue Füße und neuer Gang für alle acht Körper | PC-Agent | `oc/koerper-a` (Leitstand) | `game/assets/modelle/figuren/koerper` | **läuft:** geprüft, gefaltete Hände der Menschenfrau behoben, Figurentests bis auf Wollkittel und Lederschürze grün, lokal | 02.01. |
| **Vorrang:** Körperform: weichere Schultern, dünnere Arme bei Zwerg, Zwergin, Halbling, Halblingsfrau | PC-Agent | noch keiner, nur Vorschaubilder | Körpermodelle | **läuft:** Form liegt beim Nutzer (KF-1); Blindprüfung: Halbling beim Handheben besser als heute, bei Zwergin und Halblingsfrau wird die rechte Achsel nachgebessert, danach neuer Blindvergleich; nichts eingebaut | 02.01. 13:09 |
| Raumhaltungen Runde 2, letzte Runde, nur Menschen und Elben | PC-Agent | `modelle/stuben-sitzplatz` (Ordner `rg/stuben`), später `oc/koerper-a` | Stehen und Sitzen in Räumen | **läuft:** zweites Kind nicht mehr verdeckt (zwei und fast überall drei Kinder); Prüfer verlangt Nachbesserung bei vier Kindern, Kamera nur als Probe; danach in den Leitstand, Spielbild nachts | 02.01. 13:09 |
| Zweite Esse der Goldschmiede neu, kleiner als die Hauptesse | PC-Agent | `modelle/schmiede-s3-einrichtung` (Ordner `rg/schmiede_s3`) | `innen/schmied_s3/Nebenesse.glb` | **fertig, lokal:** a33291ae5, eigene Löcher im Putz, 200 gezielte Tests grün; Import, Spielbild, Volltest nachts, danach unabhängiger Prüfer und GS-14 neu | 02.01. 11:44 |
| Passanten und Karren: fünf Fehler beim Ausweichen | PC-Agent | `oc/karren-passanten` | `Karrenausweichen.cs`, `Karrenvorschau.cs`, fünf `Stadtansicht.*`-Dateien, Tests | **pausiert:** Ausweichen (3a) allein nicht klar besser; kommt zusammen mit „Wagen wartet“ (3b) als ein Paket, nie einzeln mergen | 02.01. 11:44 |
| Wagen fahren auf der Straße ineinander, Lösung 1 und 2 | PC-Agent | `darstellung/wagen-abstand` (Ordner `rg/wagen_abstand`) | `Stadtansicht.Karren.cs`, `Stadtansicht.Karrenkolonne.cs` | **läuft, Nachbesserung:** gebaut, 339 auf 296 Fälle, Dauer 39 % kürzer; Prüfer verlangt sichere Hindernisprüfung und sichtbaren Warteplatz; größter Rest am Tor (VK-14) | 02.01. 13:09 |
| Schnellere Karren als Probe (KT-1): Pferdekarren 2,2 m/s mit Trab, Handkarren 1,6 m/s | PC-Agent | `kern/karrentempo-probe` (Ordner `rg/karrentempo_probe`) | `wirtschaft.json`, Tests; Trab nur als Blender-Vorschau | **läuft:** Kern geprüft, Nachtmessung bereit; Trab einbaureif mit Auflagen; Handkarren mit Schiebehaltung für alle acht geprüft, Filme beim Nutzer, Frage HK-4 (Plane oder offen); Einbau nach den Wagen und VK-14 | 02.01. 13:09 |
| Gruppenwechsel am Tor als Probe (VK-14), 30 Spielminuten | PC-Agent | noch keiner | Tor, Karren | **wartet** auf „Wagen fahren ineinander“ | 02.01. 11:44 |
| Werkstücke statt Klotz (GS-15), zuerst nur eine Liste | PC-Agent | keiner | 17 Waren von Schmied, Tischler, Steinmetz | **wartet** auf Körperform und zweite Esse | 02.01. 07:40 |
| Schornstein im Raum der Goldschmiede mit dem Backstein der Esse (SL-1: Ja) | PC-Agent | eigener Zweig, noch keiner | `gebaeude/neubau/schmied_s3.glb` | **wartet** auf die Körperform | 02.01. 11:44 |
| Losgehen und Anhalten ohne Gleiten | PC-Agent | `figuren/koerper-zusammen` (eigener Commit, später) | `game/scripts/Stadtansicht.Koerper.cs`, nur Darstellung | **pausiert**, Stand davor: Studie beendet, kein Weg gut genug, nichts eingebaut; heutiger Übergang bleibt, eigene Anfangs- und Endschritte später nur auf Nutzerwunsch | 01.01. 12:53 |
| Kleidungszweig, Schultern und `alte-figuren-raus` in einem Stand, dazu Prüfsummen-Sperre gegen alte Körper | PC-Agent | `figuren/koerper-zusammen` (Leitstand, 2b7b517ee) | Figuren, Kleidung, Bärte, Räume, Bewegungen | **pausiert**, Stand davor: zusammengeführt und geprüft, nichts verloren, lokal; zwei Figurentests noch rot (Wollkittel zurückgestellt, Lederschürze nach dem Körpereinbau), Volltest nachts | 01.01. 12:13 |
| Altes Figurenmodell ganz entfernen (LÖ-3: Ja) | PC-Agent | `oc/koerper-a` | 50 Dateien laut Löschliste, `tools/modelle/pruefen.py` | **fertig, lokal:** gelöscht, 22259a874, neuer Leitstand; Protokoll fehlerfrei | 02.01. 08:00 |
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
| GS-15 | Goldbarren auf Amboss und Herd deutlich kleiner? | Ja |
| SD-2 | Neues Strohdach auf alle Strohhäuser, wenn es gefällt? | Ja |
| Forgejo | Testläufe in Forgejo (macht der Nutzer später) | keine |
| GG-10 | Erst nach dem Nachtfilm | noch keine |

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
