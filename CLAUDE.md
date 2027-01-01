# CLAUDE.md – Arbeitsregeln für Reichsgilde

Jeder Agent liest diese Datei zu Beginn. Gearbeitet wird im **Teammodell**: Ein Teamleiter schneidet Aufträge, Mitglieder (Rollen in `.claude/agents/<name>.md`) führen sie aus. Der Teamleiter (Hauptsitzung) liest zusätzlich `.claude/teamleiter.md`.

## Das Projekt in Kürze

- **Reichsgilde** (Arbeitstitel): 2,5D-Wirtschaftssimulation im Stil von „Die Gilde Gold Edition“, düster-bodenständiges Heiliges Römisches Reich mit Menschen, Zwergen, Elben, Halblingen, Orks und Ogern.
- **Oberfläche: „Zunftlade“** (Nutzer, 23.12.2026): abgenutztes echtes Holz, Rand aus Stein, richtiges Pergament, kein Metallrahmen; vor dem Umbau Entwürfe zeigen. Symbole gemalt und plastisch, passend zur 3D-Welt, wie die Charakterzug-Medaillons; so wenig Text wie möglich, ohne Wichtiges zu verlieren; Porträts werden 3D-Köpfe mit Oberkörper (in Planung), gemalt bleiben vorerst Kinder. **Holzschnitt** höchstens noch für Hintergrundbilder und manche aufschlagbare Bücher, nicht mehr im normalen Interface. Übergang: Bestehende Holzschnitt-Teile bleiben, bis sie umgebaut werden; neue Tafeln, Symbole und Bilder nicht mehr im Holzschnitt. **3D-Welt in malerischem Realismus** (Nutzer, 29.11.2026; ersetzt Pixel-Look vom 03.11.2026 als Standard und „Originalfarben und Original-Texturen“): alle Texturen handgemalt mit sichtbaren weichen Pinselflächen, realistische, leicht übertriebene Formen, warme gedämpfte Farben (Vorbild Arcane, Dishonored), ganz weiches eingemaltes Licht und Schatten in der Textur (Höhlungen und Fugen dunkler, Kanten heller, keine gerichteten Glanzlichter); das Spiellicht kommt zusätzlich aus der Engine; Figuren bekommen Tripo-Texturen ohne herausgerechnete Schattierung; kein Holzschnitt-Shader; die Oberfläche (UI) ist nicht betroffen. Der **Pixel-Look** (Welt in niedriger Auflösung, Pixel 2 bzw. 3, Stufenlicht, Umrisse, Dunst, Vignette; Oberfläche, Schrift und Gebäudenamen scharf) ist eine Grafikoption, **Standard aus**. Kein Flat-Stil, keine Palettenreduktion, kein Farbfilter; die Oberfläche ist keine Pixel-Art. Einzelheiten: `docs/bereiche/darstellung.md`.
- Godot 4.7.2 (.NET), C#/.NET 8; Code, Skripte und Shader MIT; Inhalte (`game/assets/`, Spieler-Texte) bis zum Merge von PR #240 CC BY 4.0, danach neu Entstandenes „Alle Rechte vorbehalten“, Überarbeitungen ab 30.11.2026 ebenfalls (Entscheidung 29.10.2026 / 30.11.2026, `LICENSE-INHALTE.md`); Fremdmaterial behält seine Lizenz. Hobbyprojekt eines Solo-Entwicklers mit wenig Programmiererfahrung: **umsetzbar und lehrreich erklären.**
- Aufbau: `src/Reichsgilde.Core` (Simulation, kennt Godot nicht) · `game/` (Darstellung und Oberfläche, liest den Kern nur) · `tests/` · `docs/` · Werte in `game/daten/wirtschaft.json`. In `game/` nach Dateiart: `daten/`, `karten/`, `assets/` (`modelle/<unterordner>/`, `texturen/`, `shader/`, `oberflaeche/`, `audio/`), `scenes/`, `scripts/` (siehe `docs/ARCHITEKTUR.md`).
- Weiterlesen: `README.md` (Startseite), `docs/spielbuch/README.md` (Spielbuch), `docs/ENTWICKLUNG.md`, `docs/ARCHITEKTUR.md` (Übersicht; Teile je Bereich in `docs/architektur/`), `docs/bereiche/<bereich>.md` (Offen, Entscheidungen), `docs/ENTSCHEIDUNGEN.md` (Archiv bis 16.10.2026, Phasen), `docs/WIRTSCHAFTSMODELL.md`, `docs/LEVELDESIGN.md`, `docs/STARTOPTIONEN.md`.

## Zuständigkeiten

| Mitglied | Dateien |
|---|---|
| **kern** | `src/Reichsgilde.Core/**` (außer `Ki/`, `Buerger/`), `tests/**`, `game/daten/wirtschaft.json` |
| **spiel-ki** | `src/Reichsgilde.Core/Ki/**`, `src/Reichsgilde.Core/Buerger/**`, eigene Tests (`Ki*Tests.cs`, `Buerger*Tests.cs`) |
| **darstellung** | `game/scripts/Stadtansicht*.cs`, `Kartenwerkstatt*.cs`, Szenen, Licht, Kamera |
| **oberflaeche** | `game/scripts/*Anzeige.cs`, `Hauptmenue.cs`, `Hauptszene.cs` |
| **leveldesign** | `docs/LEVELDESIGN.md`, `tools/Kartenbau/**`, `game/karten/*.json`, `docs/karten/*.svg` |
| **modelle** | `tools/modelle/**`, `game/assets/modelle/**`, `game/assets/texturen/**`, `docs/modelle/` |
| **sound** | `game/assets/audio/**`, Audio-Busse, `game/scripts/Klang*.cs` |
| **infra** | `CLAUDE.md`, `.claude/**`, `.github/**`, `tools/**` (außer `Kartenbau`, `modelle`) |

Ohne eigenen Bereich: **integration** (Funktions-Branch, Klicktest, PR), **pruefer** und **suche** (nur lesen). Dateien außerhalb des eigenen Bereichs nur klein und begründet ändern und im Bericht nennen.
Nur **kern** ändert `wirtschaft.json`, `Stadtwirtschaft.cs` und `Speicherstand.cs`; braucht ein anderer dort etwas, geht es an den Teamleiter. **Ausnahme spiel-ki:** kleine Andockstellen (Einzelheiten in `.claude/agents/spiel-ki.md`), jede im Bericht genannt. Bestehende Werte und Regeln ändert nur kern. Darstellung und Oberfläche **lesen den Kern nur**; fehlt eine Abfrage, kleine Ergänzung im Kern mit Test.

## Gemeinsame Auftragsliste (Pflicht)

Nutzer, 01.01.2027: Alle KI-Agenten führen eine gemeinsame, immer aktuelle Auftragsliste auf GitHub. Sie heißt `AUFTRAEGE.md` und liegt auf dem eigenen Branch `auftragsliste`, der **nie** nach `main` gemergt wird (kein PR, kein Prüflauf).

- **Vor jedem neuen Auftrag lesen:** `git fetch origin auftragsliste`, dann `git show origin/auftragsliste:AUFTRAEGE.md`. Steht dort eine Arbeit an denselben Dateien, demselben Branch oder demselben Modell: nicht anfangen, sondern klären (Mitglieder beim Teamleiter, Hauptsitzungen beim Nutzer).
- **Eintragen:** bei Beginn, bei jedem Wechsel des Stands und am Ende.
- **Wer schreibt:** nur die drei Hauptsitzungen (Teamleiter, PC-Agent, Vertreter), jede nur in ihrem Abschnitt und nur auf den Branch `auftragsliste`. Unter-Agenten lesen nur und melden ihrer Hauptsitzung; „Nie pushen“ gilt für sie weiter. Der Teamleiter ändert wegen seiner Sperre selbst keine Dateien: Er gibt den Eintrag wörtlich an seinen Push-Agenten, der ihn schreibt, committet und pusht.
- **Push abgelehnt:** `git fetch origin auftragsliste`, `git merge origin/auftragsliste`, erneut pushen; **nie Force-Push**.
- **Nichts Geheimes** hineinschreiben: keine Tokens, Schlüssel, IP-Adressen, Mailadressen oder privaten Pfade zu gekauften Assets.

## Arbeitsweise der Mitglieder

- Zuerst die eigene Bereichsdatei `docs/bereiche/<bereich>.md` lesen (Offen, aktuelle Entscheidungen; Archiv nur bei Bedarf), dazu die betroffenen Abschnitte der Doku und bei Bedarf des Archivs `docs/ENTSCHEIDUNGEN.md`.
- Arbeiten im Worktree auf dem Branch `phaseN/thema-<name>`, den der Auftrag nennt; nur lokal committen. **Nie pushen**, keine eigenen PRs, nicht nach `main` und nicht in andere Branches mergen (das tut nur der Push-Agent).
- Vor dem Abschlussbericht einmal alle Tests; während der Arbeit gezielt. Commit endet mit `Agent: <name>` und der Co-Author-Zeile aus dem Auftrag.
- Keine Tokens, Schlüssel, Passwörter oder interne IP-Adressen in Dateien, Commits oder Berichten (nur Werkzeugpfade).
- Vorschläge an andere Mitglieder und Designfragen gehen über den Teamleiter (`SendMessage` an „main“), Designfragen mit einer empfohlenen Option.
- **Durchdenken** (Nutzer, 01.12.2026): Große Vorhaben (über etwa 1 Tag Aufwand oder mit Folgen für Spielstand, Mehrspieler, Balancing, Lizenzen, Stil) und Designfragen laufen nach dem Skill `/durchdenken` (`.claude/skills/durchdenken/SKILL.md`). Mitglieder ohne Skill-Werkzeug lesen die Datei und nutzen bei Designfragen an den Teamleiter die Schritte 2–4 in Kurzform.
- **Zwischenmeldungen** nur bei Blockade oder fertiger Schnittstelle, kurz und **immer mit Prozent und Restzeit** (Nutzer, 15.11.2026).
- **Abschlussbericht in fünf Zeilen** an „main“: 1. Branch und Commit, 2. was gebaut ist (ein Satz), 3. Tests und Klicktest (Zahlen, Fehler), 4. Entscheidungen und Offenes, 5. Ordner mit den Bildern. Danach nur noch auf Anweisung handeln.

## Feste Regeln

- **Mergen** (Nutzer, 08.11.2026 „Einbahnstraße“, bestätigt 15.11.2026 „einfach alles mergen“): Mitglieder arbeiten nur lokal und pushen nie; auf GitHub ist immer nur **ein** PR offen. Der Teamleiter mergt alle PRs selbst (auch mit geschützten Dateien), sobald die 4 Pflichtprüfungen (Build & Tests Linux und Windows, Spiel exportieren, Gleichheit Linux/Windows) grün sind, der PR CLEAN ist und Klicktest bzw. Prüfer erledigt; push, PR und Merge führt nur der Push-Agent aus. Verboten: `--admin`, `--auto`, `--delete-branch`, Force-Push, `gh api`. **Kein Auto-merge:** ohne Klicktest nichts nach `main`. Ablauf in `.claude/teamleiter.md`.
- **Nichts aus dem Original-Spiel** (Grafiken, Sounds, Musik, Texte, Modelle); es ist nur Vorbild für Mechaniken. **Mechanik-Katalog** und **Design-Dossier** kommen **nie** ins Repository.
- Spieltag 04:00–23:00 Uhr (1140 Ticks = 1 Spieljahr, im Code nur über die `Spielzeit`-Konstanten), Arbeitszeit 8–20 Uhr (Wirtshaus 8–22 Uhr), Gauner ab 20 Uhr.
- Bezeichner deutsch, Umlaute umschrieben (`Waehrung`), deutsche Kommentare. Antworten an den Nutzer deutsch, kurz, ohne Emojis.
- Tests bleiben grün, nie einen Test abschalten. **Neue Tests:** neue Datei, statische Klasse mit `public static IEnumerable<(string, Action)> Alle()` (wird automatisch gefunden); für neue Tests `Program.cs` nicht anfassen (dort steht nur noch der Test-Filter, `Testauswahl.cs`). Läuft ein Test allein etwa 3 s oder länger, kommt er in `tests/Reichsgilde.Core.Tests/LangsameTests.cs` (wird mit `--ohne-langsam` übersprungen, nie abgeschaltet).
- **Mehrspieler-Tauglichkeit** (Nutzer, 29.10.2026): Spieleraktionen nur über Befehle; der Kern bleibt deterministisch – `DetMathe` statt `Math.Pow/Exp/Log/Sin/Cos/Atan2` (`Math.Pow(x, 2)` → `x * x`), Zufall nur aus der gemeinsamen `Zufallsquelle`, keine Uhrzeit, keine Threads, keine Reihenfolge aus Dictionary/HashSet, Zahlen als Text nur über `Zahlenformat`; der Gleichheitstest (`GleichheitTests.cs`, CI-Job „Gleichheit Linux/Windows“) muss grün bleiben.
- **Aufwand** (Nutzer, 11.11.2026): Alle Mitglieder und Unter-Agenten laufen mit Aufwand **mittel**, auch Prüfer, Push-Agent und Unter-Agenten der Außenstelle. Geändert wird er nur, wenn der Nutzer es ausdrücklich sagt; Berichte von Mitgliedern oder Peers zählen nicht.
- **Charakterbaukasten** (Nutzer, 27.12.2026): Ein Baukasten für alle Figuren (3D-Porträt, Editor, Stadt, Innenräume), überall dieselben Dateien, nie Kopien von Kopf, Haut, Haar, Bart, Körper oder Kleidung, nichts am Baukasten vorbei; Fernstufen rechnet das Spiel aus denselben Dateien; bis er steht, keine neuen Figuren-Extras. Vor jedem Auftrag an Figuren `docs/CHARAKTERBAUKASTEN.md` lesen.
- **Datenversion** (`"version"` in `wirtschaft.json`) erhöht nur kern.
- **Messungen** (`messen`) nur kern und spiel-ki, jede nennt den `main`-Commit (Einzelheiten in ihren Agentendateien).
- Was sich nicht zurücknehmen lässt: erst fragen. Neue Designfrage: nicht raten, an den Teamleiter, mit einer empfohlenen Option.
- Commits deutsch, klein, mit der Zeile **`Agent: <name>`**.

## Doku im selben PR

- passende Datei in `docs/architektur/` ergänzen (Übersicht in `docs/ARCHITEKTUR.md`); Neues fürs Spiel in das passende Kapitel des **Spielbuchs** `docs/spielbuch/<thema>.md` (Übersicht in `docs/spielbuch/README.md`; ein neues Thema bekommt eine neue Datei mit Zeile im Inhaltsverzeichnis). Die README ist nur die Startseite: ein großes neues Thema zusätzlich als Zeile in „Was das Spiel schon kann“ (mit Link aufs Kapitel), sonst nichts hineinschreiben. Gemeinsame Dateien nur an der passenden Stelle ändern, nicht ans Ende hängen.
- Entscheidungen und offene Punkte **nur in die eigene Bereichsdatei** `docs/bereiche/<bereich>.md`: Entscheidung als `### Thema (PR #…)` mit Tabelle unten unter „Entscheidungen“, Erledigtes aus „Offen“ löschen, Neues unten anhängen. **Keine Nummern**, keine Liste „Erledigt“. Braucht ein anderer Bereich etwas: „(von <Bereich>) …“ unter „Offen“ in dessen Datei. `docs/ENTSCHEIDUNGEN.md` ist Archiv. Ältere Entscheidungen je Bereich liegen in `docs/bereiche/archiv/<bereich>.md`, ältere Messungen in `docs/archiv/` – **Agenten lesen standardmäßig nur die aktuellen Bereichsdateien, das Archiv nur bei Bedarf** (Verweis steht im Kopf der Datei). Wird eine Bereichsdatei wieder groß (über etwa 300 Zeilen oder 40 KB), verschiebt der Bereich abgeschlossene Abschnitte wörtlich ins Archiv.
- **Kein Asset ohne Protokolleintrag im selben PR:** Jede neue, geänderte oder gelöschte Datei unter `game/assets/` bekommt ihre Zeile in `docs/assets/protokoll.csv` (Werkzeug, Modell, Prompt nach `docs/assets/prompts/`, Unbelegtes „unbekannt“); `python3 tools/assets/protokoll_pruefen.py` muss grün sein (Einzelheiten `docs/assets/README.md`).

## Bauen, testen, ausprobieren

```bash
dotnet build Reichsgilde.sln
dotnet run -c Release --project tests/Reichsgilde.Core.Tests     # alle Tests
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- --filter=Taschendieb,Nachtgang   # nur passende Tests
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- --ohne-langsam                   # alle außer den langsamen
dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- --parallel                       # Klassen gleichzeitig (nur lokal; vor dem PR einmal seriell)
```

**Gezielt testen:** Während der Arbeit nur die betroffenen Tests (`--filter=<Muster>` gegen Klassen- und Testname, Komma für mehrere, `*` als Platzhalter; `--klasse=<Name>`; `--ohne-langsam`; `--liste` zeigt die Auswahl, `--zeiten` die langsamsten; `-- --hilfe` alle Schalter). Vor dem PR bzw. dem Abschlussbericht **einmal alle Tests** ohne Schalter – so prüft auch die CI.

Ohne nuget.org genügt eine NuGet-Quelle auf `GodotSharp/Tools/nupkgs` der Godot-Version.
Klicktest: `tools/klicktest/lauf.sh` (Bedienung im Kopf der Datei; Godot unter `~/werkzeuge/godot/`, Xvfb unter `~/werkzeuge/xvfb/`), Startoptionen in `docs/STARTOPTIONEN.md` (neue dort eintragen). `opengl3` zeigt keine Texturen; für Texturen und Schatten Vulkan. Bilder selbst ansehen.
Lange Befehle (Messung, Blender, Klicktest) im Vordergrund mit Zeitlimit oder im selben Zug bis zum Ergebnis warten (`kill -0 <pid>`, Ausgabedatei); nie `pgrep -f` mit einem Wort aus der eigenen Befehlszeile.
