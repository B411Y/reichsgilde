# Asset-Protokoll

Woher jede Grafik, jedes Modell, jede Textur, jeder Shader, jede Schrift und jeder Klang des Spiels stammt, steht in **`protokoll.csv`** (Entscheidung des Nutzers, 29.10.2026). Daraus entsteht die Liste der KI-Inhalte für Steam (`steam-ki-inhalte.md`). Die Prompts der Bild-KIs liegen in `prompts/`.

**Regel:** Kein Asset ohne Protokolleintrag im selben PR. Wer eine Datei unter `game/assets/` (oder eine KI-Quelle unter `tools/icons/quellen/`, `tools/portraets/quellen/`, `tools/ton/quellen/`) anlegt, ändert oder löscht, passt im selben PR die Zeile an (mindestens `anzahl`) und führt das Prüfskript aus.

```bash
python3 tools/assets/protokoll_pruefen.py                 # prüfen (läuft auch in der CI, Job „Build & Tests (ubuntu-latest)“)
python3 tools/assets/protokoll_pruefen.py --steam-liste   # nach einer Änderung an KI-Zeilen die Steam-Liste neu schreiben
```

## Aufbau der CSV

UTF-8, Komma als Trenner, erste Zeile ist der Kopf. Enthält ein Feld ein Komma, steht es in Anführungszeichen (jede Tabellenkalkulation macht das beim Speichern als CSV von selbst). Eine Zeile beschreibt eine **Gruppe gleich entstandener Dateien**; Einzelzeilen nur für Sonderfälle.

| Spalte | Inhalt |
|---|---|
| `pfad_muster` | Muster relativ zum Repository, z. B. `game/assets/oberflaeche/portraets/elb/*.webp`. `*` = beliebige Zeichen ohne `/`, `**` = beliebig viele Ordner, `?` = ein Zeichen, `{a,b}` = a oder b. |
| `anzahl` | So viele Dateien erfasst die Zeile (prüft das Skript). |
| `art` | Bild, Modell, Textur, Shader, Schrift, Audio oder Text |
| `herkunft` | KI, Nutzer, gemischt, Fremdpaket, eigenes Skript (oder unbekannt) |
| `werkzeug` | Programm oder Dienst, bei eigenen Skripten der Pfad des Skripts |
| `modell_version` | Name und Version des KI-Modells; ohne KI „entfällt“ |
| `prompt_oder_quelle` | Kurztext, Pfad zur Prompt-Datei (`docs/assets/prompts/<name>.md`) oder Bezugsquelle eines Fremdpakets |
| `datum` | erster Commit der Gruppe, `JJJJ-MM-TT` |
| `commit_pr` | Commits und PR-Nummern, z. B. `c16f5c20 (#211)` |
| `nachbearbeitung` | `nein`, `ja: <Umfang>` oder `unbekannt`. Gemeint ist jede Änderung nach der Erzeugung, durch ein Skript oder durch einen Menschen; bei „ja“ steht dabei, wer es war (Skriptpfad bzw. „Nutzer: …“) |
| `bedingungen_werkzeug` | Link zu den Nutzungsbedingungen bzw. der Lizenz des Werkzeugs; ohne fremdes Werkzeug „entfällt“ |
| `lizenz_ergebnis` | Lizenz der Datei, z. B. CC BY 4.0, CC0 1.0, OFL 1.1, MIT (Shader). **Neue Zeilen ab dem Stichtag** (Merge von PR #240 am 29.10.2026, siehe `LICENSE-INHALTE.md`): „Alle Rechte vorbehalten“; Fremdmaterial behält seine Lizenz. Mit „CC BY“ darf eine Zeile mit `datum` nach dem Stichtag nicht mehr stehen. **Überarbeitungen** (ab 30.11.2026) siehe unten „Überarbeitung einer vorhandenen Datei“ |
| `spieler_sieht` | ja oder nein |
| `bemerkung` | frei (einziges Feld, das leer bleiben darf) |

**Was nicht belegt ist, heißt „unbekannt“ – nicht raten.** „entfällt“ heißt: gibt es hier nicht (z. B. Modellversion bei einem Blender-Skript); bei KI-Herkunft ist „entfällt“ in Werkzeug, Modellversion und Bedingungen nicht erlaubt.

**Mehrere Treffer:** Passt eine Datei auf mehrere Zeilen, gilt die **letzte** (wie in `.github/CODEOWNERS`). So steht unter der Gruppe `icons/*.png` (Waren-Knöpfe) die Zeile `icons/einrichtung_*.png` mit anderer Herkunft; `anzahl` zählt je Zeile nur die Dateien, die sie am Ende erfasst.

## Was das Prüfskript prüft

- Jede Datei unter `game/assets/`, `tools/icons/quellen/`, `tools/portraets/quellen/` und `tools/ton/quellen/` ist erfasst (ausgenommen `.import`, `.uid`, `.gitkeep`, `HERKUNFT.md`). Gezählt werden Dateien, die Git kennt, auch neue, noch nicht hinzugefügte (ohne die in `.gitignore`).
- Jedes Muster trifft mindestens eine Datei, `anzahl` stimmt.
- Die Zeilen stehen nach `pfad_muster` sortiert (Zeichenvergleich); neue Zeilen an der alphabetisch passenden Stelle einfügen, nicht ans Ende. Das Skript nennt, wo eine Zeile hingehört.
- Pflichtfelder sind gefüllt und haben gültige Werte; Verweise auf `docs/assets/prompts/…` zeigen auf vorhandene Dateien.
- `steam-ki-inhalte.md` passt zum Protokoll.
- Zeilen mit `datum` nach dem Stichtag (Konstante `STICHTAG` im Skript, derzeit 29.10.2026; `None` = Prüfung aus) tragen kein „CC BY“ in `lizenz_ergebnis`.

## Überarbeitung einer vorhandenen Datei

Seit der Entscheidung vom 30.11.2026 fällt auch die überarbeitete Fassung einer vorhandenen Datei unter „Alle Rechte vorbehalten“ (`LICENSE-INHALTE.md`). Im Protokoll heißt das:

1. Die Datei bekommt eine **eigene Zeile** (Muster auf den Dateinamen verengen, `anzahl` 1; die alte Sammelzeile deckt die übrigen Dateien weiter ab und die Zeilen bleiben sortiert).
2. `datum` = Tag der Überarbeitung (nicht das alte Datum), `lizenz_ergebnis` = „Alle Rechte vorbehalten“, `nachbearbeitung` nennt den Umfang, `quelle_prompt` bzw. `bemerkung` den Vorgängerstand (z. B. Git-Commit).
3. Fremdmaterial in der Datei behält seine Lizenz (CC0, MIT …); steht es als Herkunft „Fremdpaket“ in der Zeile, bleibt dessen Lizenz stehen.

Das Skript braucht dafür keine neue Spalte: Die Datumsregel oben fängt eine Überarbeitung, die versehentlich CC BY behält. So haben es die Boden- und Fels-Texturen der malerischen Bibliothek (PR #576, #577) schon gemacht. Zeilen von vor dem 30.11.2026 werden nicht rückwirkend umgeschrieben.

Fehler meldet es deutsch mit Zeilennummer und endet mit Rückgabewert 1; dann scheitert in der CI die Pflichtprüfung „Build & Tests (ubuntu-latest)“.

## Prompt-Dateien

Je Gruppe eine Datei in `prompts/`: Werkzeug, Vorlage, Ablauf und die Prompt-Texte. Keine Rechnerpfade, Adressen oder Zugangsdaten – Aufrufskripte außerhalb des Repositorys nur beschreiben.

## Danksagung im Spiel

Jedes Fremdmaterial mit Namensnennungspflicht (CC BY, MIT, OFL, Apache) muss in der Danksagung des Spiels stehen (Hauptmenü, Knopf „Danksagung“); CC0 wird freiwillig in Sammelzeilen genannt. Die Datei `game/daten/danksagung.json` wird gebaut, nicht von Hand geschrieben:

```bash
python3 tools/assets/danksagung_bauen.py             # neu schreiben
python3 tools/assets/danksagung_bauen.py --pruefen   # prüfen (läuft in protokoll_pruefen.py, also in der CI)
```

**Ablauf bei neuem Fremdmaterial:** Zeile im Protokoll (Herkunft „Fremdpaket“, Lizenz, Bezugsquelle), dann den Eintrag in `tools/assets/danksagung_quelle.json` anlegen (Werk, Urheber, Adresse, Lizenz; Feld `deckt` nennt den Anfang des Protokoll-Musters) und die Datei neu bauen. Freesound-Aufnahmen stehen in der Tabelle von `game/assets/audio/umgebung/HERKUNFT.md` und kommen von selbst hinein. Das Prüfskript meldet jede Fremdpaket-Zeile ohne Eintrag und jede Namensnennung im Protokoll, die in der Tabelle fehlt.

## Abgeleitete Texturen (Trim-Sheets, Steinebenen)

Texturen, die ein Skript aus anderen Dateien des Repositorys und aus Fremdmaterial zusammensetzt, stehen mit dem Skript als Werkzeug im Protokoll und nennen in `prompt_oder_quelle` alle Quellen. Beispiel Steinebenen (`game/assets/texturen/neubau/haeuser_ebenen_*.png`): `tools/modelle/neubau/trimsheet_ebenen.py` legt die Trim-Sheets als Texture2DArray untereinander und setzt die CC0-Steine K1 bis K5 ein. Ändert sich ein Quellblatt oder die Steinwahl, wird das Array neu gebaut (Aufruf im Kopf des Skripts), mit `ebenen_pruefung.py --gegenprobe` geprüft und mit seiner Protokollzeile im selben PR eingereicht; neue Steine kommen zusätzlich in `HERKUNFT.md` des Ordners und als Eintrag in die Danksagung (`deckt`: `game/assets/texturen/neubau/haeuser_ebenen_`).

## Private Texturen (GameDev.tv)

Gekaufte Texturen mit Lizenz, die die Weitergabe einzelner Dateien verbietet (GameDev.tv General Asset License 2.0), kommen **nie** ins Repository, auch nicht verkleinert oder in einem Patch. Sie liegen in einem privaten Ordner, `tools/assets/privat_holen.py` kopiert sie nach `game/assets/privat/` (in `.gitignore`), `privat_manifest.json` nennt sie mit SHA-256. Das Protokoll hat dafür eine Zeile mit Herkunft „privat“ (Muster und Anzahl werden nicht geprüft, `game/assets/privat/` zählt nicht als Repo-Asset). Das Spiel nimmt ohne die Dateien die eigenen Texturen (`PrivateTexturen.cs`).

## Verhältnis zu anderen Dateien

- `HERKUNFT.md` neben Fremdpaketen (`game/assets/modelle/natur/`, `props/`) und den Höhendaten der Kulissenberge (`kulisse/`) behalten die Lizenztexte und Einzelheiten der Werkzeuge; in Ordnern mit KI-Bildern verweist eine kurze `HERKUNFT.md` hierher.
- `LICENSE-INHALTE.md` sagt, unter welcher Lizenz Code und Inhalte stehen (bis zum Stichtag CC BY 4.0, danach „Alle Rechte vorbehalten“); das Protokoll sagt, woher jede Datei kommt.
