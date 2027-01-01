# Bereich Infra – Offen und Entscheidungen

Werkzeuge, Abläufe, Lizenz und Asset-Protokoll. Neue Einträge unten anhängen, keine Nummern.

## Offen

- TressFX fester Takt: `tools/tressfx.version` zeigt auf `tressfx-a5cc2b1-takt1`. Noch zu tun (Darstellung): Spiel mit `fixed_timestep=true` ohne `time_scale`-Trick gegen die Endstand-Szene prüfen (30/60/144 fps gleich steif, 0 ERROR).
- Lizenz der Inhalte (PR #240): Die Anwaltsprüfung kommt erst zur Veröffentlichung des Spiels (Nutzer, 30.11.2026); dann klären: offen ist dabei u. a., ob Texte in Code-Zeichenketten (`game/scripts/`) als Inhalte oder als Code gelten.

## Entscheidungen

### GC nicht nebenläufig (PR #683)

| Frage | Entscheidung |
|---|---|
| Was | `game/Reichsgilde.csproj`: `<ConcurrentGarbageCollection>false</ConcurrentGarbageCollection>`; der Export schreibt `"System.GC.Concurrent": false` in `data_Reichsgilde_*/Reichsgilde.runtimeconfig.json`. Die CI prüft das nach dem Export (Schritt „Prüfen, ob die nebenläufige GC abgeschaltet ist“) |
| Warum | Die Hintergrund-GC löste im Linux-Export sporadisch SIGSEGV/SIGBUS beim Start aus (Standard 8/40, ohne Hintergrund-GC 0/40; Bericht `CI3_BERICHT.md`, 21.12.2026). Gilt auch für Spieler und Windows |
| Messung | 40 Starts des Linux-Exports (Ablauf wie 2. CI-Start, headless, 4 Kerne): 0 Abstürze (vorher 8/40). Leistung (Köln, Klicktest, Vulkan, nur 7,5 Bilder/s, GPU-gebunden; Bildzeit je Sekunde, 26 bis 28 Sekunden): mit Hintergrund-GC p50 133,3 ms, p99 135,2 ms; ohne p50 133,3 ms, p99 135,4 ms; keine Ruckler. Kein messbarer Unterschied; GC-Pausen selbst nicht gemessen |
| Wiederholung | Entfernt, siehe „Rauchtest ohne Wiederholung“ |

### Rauchtest ohne Wiederholung (PR #686)

| Frage | Entscheidung |
|---|---|
| Was | Die Wiederholung bei Engine-Absturz (Commit 84f5e5da2, SIGSEGV 139 / SIGBUS 135) ist aus `build.yml` entfernt: Jeder Start läuft einmal, ein Absturz ist ein Fehler. Der Schritt „Prüfen, ob die nebenläufige GC abgeschaltet ist“ bleibt. Die Wiederholung bei Fundstellen im Protokoll (`ERROR`, `leaked`) bleibt |
| Warum | Der GC-Fix (PR #683) behebt den Absturz: lokal 0/40 Starts statt 8/40 (Messreihe CI-3); in der CI 4 Export-Läufe nach dem Merge ohne die Warnung „Engine-Absturz beim Start“ (Läufe 50889938618, 50893805872, 50900562772, 50992702265) |
| Prüfung | Nur die Datei geändert; Syntax und Logik gegen den Stand vor 84f5e5da2 verglichen, kein lokaler Export-Lauf |
| Wenn er wiederkommt | Absturz-Rückverfolgung im Artefakt „Rauchtest-Protokoll“ lesen; Wiederholung nicht wieder einbauen, sondern Ursache suchen |

### TressFX: fester Simulationstakt (PR #604)

| Frage | Entscheidung |
|---|---|
| Was | Patch `tools/tressfx/patches/fester_takt.patch` auf die feste Quelle: Knoten `TressFXHair` bekommt `fixed_timestep` (Standard aus), `fixed_step_hz` (60) und `max_substeps` (4); ein Akkumulator lässt je Bild ganze Schritte zu 1/Hz laufen, der Rest über der Höchstzahl wird verworfen; ein Bild ohne ganzen Schritt lässt das Haar stehen (Nutzer „Alle Empfehlung“, 07.12.2026) |
| Warum | Das Spiel soll `Engine.time_scale` nicht mehr verstellen müssen wie die Testszene |
| Release | Neuer Tag `tressfx-<Kurzcommit>-takt1` (Suffix `TRESSFX_TAG_SUFFIX` im Workflow); ein vorhandenes Release wird nie überschrieben, bei Patch-Änderung neues Suffix |
| Lizenz | Patch ist Änderung an MIT-Code, bleibt MIT |

### Skill durchdenken (PR #586)

| Frage | Entscheidung |
|---|---|
| Was | Projekt-Skill `/durchdenken` in `.claude/skills/durchdenken/SKILL.md`: Planungsprozess für große Vorhaben und Designfragen (Nutzer, 01.12.2026) |
| Wer | Teamleiter wendet ihn selbst an (zweistufige Ausgabe); Mitglieder über den Verweis in `CLAUDE.md`, bei Designfragen Schritte 2–4 in Kurzform |
| Wann | Vorhaben über etwa 1 Tag oder mit Folgen für Spielstand, Mehrspieler, Balancing, Lizenzen, Stil; nicht für Kleinkram |
| Agentendateien | unverändert; Verweis in `CLAUDE.md` genügt |

### Lizenz für Überarbeitungen (PR #579)

| Thema | Entscheidung | Datum |
|---|---|---|
| Überarbeitungen | Ab 30.11.2026 stehen überarbeitete oder ersetzte Fassungen vorhandener Dateien unter „Alle Rechte vorbehalten“ (vorher blieben sie CC BY 4.0); ältere Fassungen bleiben in der Git-Geschichte CC BY 4.0; Fremdmaterial behält seine Lizenz, die Bearbeitung ist eigene Leistung | 30.11.2026 |
| Protokoll | Eigene Zeile je überarbeiteter Datei mit neuem `datum` und „Alle Rechte vorbehalten“, keine neue Spalte, keine rückwirkende Umdeutung; das Skript erzwingt es über die Datumsregel (`docs/assets/README.md`) | 30.11.2026 |
| Anwaltsprüfung | Erst zur Veröffentlichung des Spiels | 30.11.2026 |

### Lizenz der Inhalte (PR #240)

| Thema | Entscheidung | Datum |
|---|---|---|
| Code | Code, Skripte, Shader sowie Zahlenwerte und Struktur der Spieldaten (`wirtschaft.json` usw.) bleiben MIT | 29.10.2026 |
| Inhalte bis Stichtag | Was bis zum Merge von PR #240 veröffentlicht ist, bleibt unter CC BY 4.0 (nicht widerrufbar) | 29.10.2026 |
| Inhalte ab Stichtag | Neu ins Repository Kommendes (neue Dateien, neue Texte; `game/assets/`, Spieler-Texte in `game/daten/*.json`): „Alle Rechte vorbehalten“, © B411Y | 29.10.2026 |
| Fremdmaterial | Behält seine Lizenz (Quaternius CC0, Schriften OFL, TressFX MIT …) | 29.10.2026 |
| GitHub | Öffentliches Repository: zusätzlich GitHub-Nutzungsbedingungen, Abschnitt D.5 (Ansehen, Forken innerhalb von GitHub) | 29.10.2026 |
| Protokoll | Neue Zeilen ab Stichtag: `lizenz_ergebnis` = „Alle Rechte vorbehalten“; das Prüfskript prüft das (`STICHTAG` = 2026-10-29, Tag des Merges von PR #240) | 29.10.2026 |

### Merge-Warteschlange (PR #243)

| Thema | Entscheidung | Datum |
|---|---|---|
| Freigabe | Dem Nutzer liegt immer nur ein PR zur Freigabe oder zum Merge vor; fertige PRs warten in der Warteschlange des Teamleiters (`.claude/teamleiter.md`) | 29.10.2026 |
| Nachziehen | Nach jedem Merge bringt der Teamleiter den nächsten PR auf den neuen `main`-Stand (Konflikte, CI grün) und gibt ihn erst dann frei; Grund: fünf offene PRs erzeugten am 29.10. nach jedem Merge neue Konflikte | 29.10.2026 |
| Protokoll | `docs/assets/protokoll.csv` steht nach `pfad_muster` sortiert, neue Zeilen an der passenden Stelle; das Prüfskript meldet Verstöße und nennt den Platz (Zuordnung „letzte Zeile gewinnt“ blieb beim Sortieren unverändert) | 29.10.2026 |

### Gemini entfernt, Prüfungen mit Bot-Token (PR #249)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gemini | (überholt am 07.11.2026, siehe unten) Gemini (API und Antigravity-CLI `agy`) wurde damals nicht mehr genutzt und stand nicht mehr in den Regeln (`CLAUDE.md`, `.claude/`); Commit-Zusatz nur noch `(Strata)`. Bild-KI nur lokal (ComfyUI, Qwen-Image), daneben Strata (abgelöst am 07.11.2026, siehe unten) | 29.10.2026 |
| Historie | Protokoll, Prompts, Herkunftsdateien und alte Bereichseinträge nennen Gemini weiter als Herkunft bestehender Assets | 29.10.2026 |
| Bot-Token | `prs-aktuell.yml` pusht mit dem Repository-Geheimnis `BOT_TOKEN` (klassisches Token des Bot-Kontos, `repo` + `workflow`); dann starten die PR-Prüfungen von selbst und der eigene `build.yml`-Lauf entfällt | 29.10.2026 |
| Rückfall | Ohne `BOT_TOKEN`: `GITHUB_TOKEN` und selbst gestarteter `build.yml`-Lauf wie bisher | 29.10.2026 |
| Schutzregel | Der Push geht nur auf PR-Branches, nie auf `main`; die Schutzregel ändert sich nicht | 29.10.2026 |

### Außenstelle auf dem Grafik-PC (PR #255)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zweck | Eine eigene Claude-Code-Sitzung „Aussenstelle“ auf dem Windows-PC des Nutzers (RTX 4080) führt Godot-Klicktests und Messungen aus, aber nur, wenn die NAS voll ausgelastet ist; sie arbeitet in einem eigenen Klon (z. B. `C:\Reichsgilde_Aussenstelle\reichsgilde`) | 29.10.2026 |
| Regel 1 | Läuft ComfyUI, ComfyUI-3D, TTS oder AssetFurnace (lokale Ports 8188, 8189, 8190, 8777), startet die Außenstelle nichts (`frage.ps1`, Code 2) | 29.10.2026 |
| Regel 2 | Ist der Nutzer am PC (Eingabe in den letzten 10 Minuten), fragt ein Fenster mit Ton und 3 Minuten Frist; Ablehnen oder Zeitablauf = Code 1; ab 10 Minuten Leerlauf ohne Frage erlaubt | 29.10.2026 |
| Regel 3 | Notschalter `reichsgilde-stopp` (auch als Desktop-Verknüpfung): Sperrdatei `%LOCALAPPDATA%\Reichsgilde\STOPP`, beendet Godot- und dotnet-Prozesse aus dem Außenstellen-Ordner; `reichsgilde-frei` hebt auf; lange Aufgaben prüfen zwischendurch mit `pruefen.ps1` (Code 3 = abbrechen) | 29.10.2026 |
| Technik | `tools/aussenstelle/`: nur Benutzer-PATH, keine Administratorrechte, `.cmd` ruft PowerShell mit `-ExecutionPolicy Bypass` auf, UTF-8 mit BOM, Log in `%LOCALAPPDATA%\Reichsgilde\aussenstelle.log`; keine Schlüssel, Netzwerk nur lokale Ports | 29.10.2026 |
| Test | Auf Linux nur geschrieben (kein `pwsh`), auf dem PC von der Außenstelle getestet (29.10.); Fenster, Ton, Leerlaufzeit, Prozess-Beenden, Verknüpfung und PATH muss der Nutzer bzw. die Außenstelle auf dem PC prüfen | 29.10.2026 |

### Klicktest unter Windows (PR #255)

| Thema | Entscheidung | Datum |
|---|---|---|
| Aufbau | Das Spiel führt die Aktionen selbst aus (Autoload `KlicktestTreiber`, `--klickskript`/`--klickausgabe`/`--klickwarten`) statt echter Maus- und Tastenbefehle; `tools/klicktest/lauf.ps1` mit demselben Aufbau wie `lauf.sh` | 29.10.2026 |
| Treiber | `-Treiber vulkan` (Standard) oder `d3d12`; beide liefen am 29.10. auf der RTX 4080 mit gleichem Bild (erster D3D12-Test) | 29.10.2026 |
| Absicherung | Vor dem Start `reichsgilde-frage`, im Lauf alle 10 s `reichsgilde-pruefen` (Code 3 beendet Godot), Abbruch nach Wartezeit + Aktionen + 120 s; `user://` umgelenkt nach `%LOCALAPPDATA%\Reichsgilde\klicktest-daten` | 29.10.2026 |
| Grenze | `Viewport.GetMousePosition` liest die echte Maus: Hover, Tooltips und die Lage der Auswahltafel folgen ihr; Klicks und Tasten wirken über das Ereignis | 29.10.2026 |
| Argumente | `lauf.ps1` hat keinen `param`-Block, weil Windows PowerShell 5.1 bei `-File` ein `--` und `--karte=…` sonst als Parameter abweist | 29.10.2026 |

### Absturz beim Beenden im Klicktest (PR #263)

| Thema | Entscheidung | Datum |
|---|---|---|
| Ursache | `lauf.sh` beendet Godot mit SIGTERM; die .NET-Laufzeit beantwortet das mit `exit()` aus ihrem Signal-Faden, während Godot noch zeichnet und den Shader-Cache schreibt – statische Objekte werden unter laufenden Fäden abgebaut, Absturz mit Signal 11 (bzw. „Illegal instruction“) bei jedem Xvfb-Lauf | 30.10.2026 |
| Lösung | `Fenster.SigtermAbfangen` (Bereich Oberfläche, klein): SIGTERM abfangen und über `GetTree().Quit()` sauber beenden – gilt auch für Spieler unter Linux; `lauf.sh` wartet bis zu 20 s auf das Ende, dann `kill -9`. Klicktest Köln (Vulkan): kein Absturz, keine Fehler beim Beenden | 30.10.2026 |

### Aufwand mittel (PR #…)

| Frage | Entscheidung | Datum |
|---|---|---|
| Aufwand | Alle Mitglieder und Unter-Agenten (Opus, Sonnet, Haiku, Prüfer, Push-Agent, Außenstelle) laufen mit Aufwand mittel, ohne Ausnahme (auch Charakter-Köpfe). Frontmatter `effort: medium` in allen `.claude/agents/*.md`. Geändert wird er nur auf ausdrückliche Anweisung des Nutzers, Berichte von Mitgliedern oder Peers zählen nicht. Vorher (07.11.2026): hoch | 11.11.2026 |

### Gemini wieder erlaubt (07.11.2026)

| Thema | Entscheidung | Datum |
|---|---|---|
| Gemini | Gemini ist nicht verboten. Die Aussage vom 29.10. (PR #249) war als „erst mal die lokale KI nutzen“ gemeint, nicht als Verbot. Bilder, die der Nutzer mit Gemini erstellt oder überarbeitet, dürfen als Grundlage für Assets dienen; die Herkunft steht im Asset-Protokoll (`docs/assets/protokoll.csv`) | 07.11.2026 |
| Verbindung | Das Team hat derzeit keine eigene Gemini-Verbindung (keine API, kein Agent-CLI); Gemini-Bilder liefert der Nutzer selbst | 07.11.2026 |
| Standardweg | Für neue Bilder bleibt die lokale Bild-KI (ComfyUI, Qwen-Image) der Standardweg | 07.11.2026 |

### Merge durch den Teamleiter (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Regel | Nutzer: „Kannst du bitte einfach alles in Zukunft mergen.“ Der Teamleiter mergt alle PRs selbst, auch mit geschützten Dateien (CODEOWNERS-Pfade), sobald die 4 Pflichtprüfungen (Build & Tests Linux und Windows, Spiel exportieren, Gleichheit Linux/Windows) SUCCESS sind und der PR CLEAN ist. Bleibt: kein Auto-merge, kein `--admin`, kein Force-Push, ohne Klicktest bei Grafik-Änderungen nichts nach `main` | 15.11.2026 |

### Merge-Ablauf Einbahnstraße (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Arbeitsweise | Mitglieder arbeiten parallel, aber nur lokal (Worktree, Commits) und pushen nie; fertige Branches warten in der Warteschlange des Teamleiters. Löst die Merge-Warteschlange vom 29.10.2026 ab | 08.11.2026 |
| Ein PR | Auf GitHub ist immer nur ein PR offen; der nächste kommt erst nach dem Merge des vorigen | 08.11.2026 |
| Vor dem Hochladen | Aktuellen `origin/main` einmergen, Konflikte lösen, bauen und testen (gezielt mit `--filter`, einmal alle; bei Darstellung bzw. Oberfläche kurzer Klicktest); hat „PRs aktuell halten“ etwas eingemergt, vorher `origin/<branch>` mergen. Dann pusht der Push-Agent und legt den PR an | 08.11.2026 |
| Merge | Der Teamleiter mergt alle PRs selbst, auch mit geschützten Dateien: einmal `gh pr checks <nr>`, bei 3 grünen Pflichtprüfungen und erledigtem Klicktest bzw. Prüfer führt der Push-Agent einmal `gh pr merge <nr> --merge` aus, danach der nächste Branch. „Nutzer gibt frei und mergt selbst“ entfällt | 08.11.2026 |
| Verboten | `--admin`, `--auto`, `--delete-branch` (Hook `~/.claude/hooks/github_sperre.py`), Force-Push, `gh api`, Schleifen um `gh` | 08.11.2026 |
| Schutzregel | `main`: nur per PR, 3 Pflichtprüfungen; „Require review from Code Owners“ ist seit 08.11.2026 aus, `.github/CODEOWNERS` bleibt als Kennzeichnung | 08.11.2026 |
| Konto | Alles über das Konto des Nutzers (B411Y); das Bot-Konto ist gesperrt, kein Ersatz-Bot (überholt die Bot-Token-Zeilen aus PR #249; `BOT_TOKEN` in `prs-aktuell.yml` bleibt als Rückfall-Schalter, ohne Token gilt der Rückfall). Nur der Push-Agent (haiku, mittel) führt push, `gh pr create` und `gh pr merge` aus | 08.11.2026 |

### CI schneller (PR #466)

| Thema | Entscheidung | Datum |
|---|---|---|
| Export gleichzeitig | Der Job „Spiel exportieren (Windows + Linux)“ hat kein `needs: tests` mehr: Er holt den Code selbst, baut den C#-Teil über Godot und braucht nichts aus den Test-Jobs. Die Prüfung, ob `game/` betroffen ist, bleibt unverändert | 14.11.2026 |
| Windows nur Gleichheit | Unter Windows läuft nach dem Bauen nur `--klasse=GleichheitTests` (vorhandener Schalter der Testauswahl, `Program.cs` unverändert); sie liefert wie bisher das Artefakt `gleichheit-windows-latest` für „Gleichheit Linux/Windows“. Der volle Testsatz läuft nur unter Linux | 14.11.2026 |
| Jobnamen | Unverändert, weil die Schutzregel („main schützen“, Regelsatz) vier Pflichtprüfungen verlangt: „Build & Tests (ubuntu-latest)“, „Build & Tests (windows-latest)“, „Spiel exportieren (Windows + Linux)“, „Gleichheit Linux/Windows“ | 14.11.2026 |
| Rauchtest-Wiederholung | `anmerken` endet mit `\|\| true`: Bei mehr als 80 Fundzeilen brach `grep … \| head -80` mit „Broken pipe“ unter `pipefail` den Schritt ab, bevor der zweite Versuch lief (Lauf 43618890805 auf main, 14.11.2026; der Fund selbst war ein sporadischer RID-Fehler aus `HandschuhZeiger.ModellLaden`) | 14.11.2026 |
| Dauer | Geschätzt (nicht gemessen) etwa 10–11 statt 20 Minuten: Linux voll ~9,5 min, Windows Bauen plus Gleichheitstest ~3 min, Export ~7 min, danach Gleichheit-Job ~5 s | 14.11.2026 |

### Kartenbau-MCP-Server (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Umfang | `tools/kartenbau-mcp/`: kleiner MCP-Server mit 5 Werkzeugen (auflisten, lesen, bauen, prüfen, Bild) über die Befehle von `tools/Kartenbau`; kein Eingriff ins Spiel oder den Editor (Nutzer, 19.11.2026 „MCP klein ja“) | 20.11.2026 |
| Sprache und Bibliothek | C#/.NET 8 wie der Bestand; `ModelContextProtocol` 1.4.2 (offizielles SDK, Apache-2.0), Svg.Skia (MIT); nur stdio, kein Netz-Port | 20.11.2026 |
| Schreibrechte | Nur `game/karten/` (nur `karte_bauen` mit `schreiben`) und der Arbeitsordner; Vorschaubilder nie nach `docs/karten`; nur Kennungen, keine Pfade | 20.11.2026 |
| Kleine Änderung am Kartenbau | `Befehle.Laden` in `tools/Kartenbau/Program.cs` ist jetzt `public` (sonst nichts) | 20.11.2026 |
| Bild | `karte_bild` liefert immer ein PNG (Svg.Skia 5.2.3 und SkiaSharp, MIT; Claude Code zeigt nur PNG als Bild); nur bei Fehlschlag SVG als Text und Pfad. Teamleiter, 20.11.2026 | 20.11.2026 |
| Einrichtung | `.mcp.json` nicht im Repository; Vorschlag in `docs/werkzeuge/kartenbau-mcp.md`. Tests nicht in der CI und nicht in `Reichsgilde.sln` (eigenes Projekt mit NuGet-Paket) | 20.11.2026 |

### Zeitfreigabe der Außenstelle (PR #…)

| Thema | Entscheidung | Datum |
|---|---|---|
| Zweck | Der Nutzer kann der Außenstelle für eine feste Zeit erlauben, ohne Rückfragefenster zu arbeiten (Nutzer: „erstmal für eine Stunde die Tests einfach abspielen zu dürfen, ohne zu fragen“) | 09.12.2026 |
| Bedienung | Desktop-Verknüpfung „Reichsgilde – 1 Stunde freigeben“ (legt `einrichten.ps1` an) oder `reichsgilde-freigabe [Minuten]`; `reichsgilde-freigabe 0` beendet vorzeitig; Endzeit in `%LOCALAPPDATA%\Reichsgilde\FREIGABE_BIS` | 09.12.2026 |
| Vorrang | In `frage.ps1` kommt die Zeitfreigabe als Schritt 2b nach KI-Prüfung (Code 2) und Notschalter (Code 3); beides gilt weiter vorrangig | 09.12.2026 |
| Test | Auf dem PC von der Außenstelle getestet (09.12.): Freigabe gesetzt, `frage.ps1` liefert Code 0 ohne Fenster; Klicktest-Reihen liefen damit durch | 09.12.2026 |

### Vollständige Windows-Tests (P-4, ersetzt die Windows-Auswahl aus PR #466)

| Frage | Entscheidung |
|---|---|
| Umfang | Windows und Linux führen alle Tests aus. Der einzelne Gleichheitstest deckte Fehler mit Windows-Zeilenenden wie in PR #641 nicht ab. |
| Dauer | Beide Matrixjobs laufen gleichzeitig. Nach dem Debug-Bau der Projektmappe baut jeder nur das Testprojekt samt Abhängigkeiten in Release mit den bereits aufgelösten Paketen. Die Tests laufen je System seriell. |
| Pflichtprüfungen | Die vier Namen, der parallele Export und der Vergleich der Prüfsummendateien bleiben unverändert. |

### Gemeinsame Auftragsliste (PR #…)

| Frage | Entscheidung |
|---|---|
| Was | `AUFTRAEGE.md` auf dem eigenen Branch `auftragsliste` (verwaist, nie nach `main`). Regeln in `CLAUDE.md` und `.claude/teamleiter.md`; lesen alle, schreiben nur die drei Hauptsitzungen (Nutzer, 01.01.2027; Branch-Lösung: Teamleiter) |
| Warum | Die sichtbare Liste vom 15.10.2026 (Entwurfs-PRs) fiel am 08.11.2026 mit „nur ein PR offen“ weg. Ein eigener Branch ist nach jedem Push sofort aktuell, ohne PR und ohne Prüflauf (`build.yml` läuft nur bei `main` und PRs) |
| OpenCode | `AGENTS.md` verweist auf `CLAUDE.md`, `opencode.json` lädt sie zusätzlich über `instructions` (keine Rechte darin). Nötig, weil OpenCode neben einer `AGENTS.md` die `CLAUDE.md` desselben Ordners nicht mehr von selbst liest (https://opencode.ai/docs/instructions, abgerufen 01.01.2027). Im Programm selbst nicht ausprobiert |
