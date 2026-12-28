# Mehrspieler: Lobby und gemeinsamer Beginn (28.12.2026)

Nur ein Bauplan, kein Code. Bereich: kern. Ergänzt den [Mehrspieler-Plan](mehrspieler-plan-2712.md) (Schritte 1.5, 1.7 und 1.8) und die [Gleichheitsprüfung](mehrspieler-gleichheit-2312.md); beide gelten weiter. Schrittnummern wie „1.7“ meinen den Mehrspieler-Plan, „L1“ bis „L12“ diesen hier.

**Lobby** heißt der Raum, in dem sich alle vor dem Start treffen. **Gastgeber** ist, wer die Partie eröffnet.

**Welcher Stand gilt?** Gelesen auf zwei Ständen, nichts ausgeführt:

- **[main]** = `origin/main` f0829cdaef.
- **[Kern]** = `origin/kern/mehrere-menschen-2-cloud` ad502655a. Dieser Zweig ist **nicht** in `main`. Er kann mehrere Menschen aufstellen und speichern.
- **[beide]** = auf beiden Ständen an derselben Zeile.

Weitere Kennzeichen: **[Quelle n]** = Seite wirklich aufgerufen (Teil 8), **[geschätzt]** = Annahme, **[unbelegt]** = hier nicht nachprüfbar. Kürzel: `Core/` = `src/Reichsgilde.Core/`, `scripts/` = `game/scripts/`.

Teile: [1 Kurz](#1-kurz) · [2 Ist-Stand](#2-ist-stand) · [3 Ablauf](#3-ablauf-für-die-spieler) · [4 Verbindung](#4-drei-wege-für-die-verbindung) · [5 Übergabe](#5-was-die-lobby-übergibt) · [6 Bauschritte](#6-bauschritte) · [7 Fragen](#7-fragen-an-den-nutzer) · [8 Quellen und Unbelegtes](#8-quellen-und-unbelegtes)

---

## 1 Kurz

- **Empfehlung:** Der Gastgeber führt die Lobby auf seinem Rechner. Verbunden wird im eigenen Netz mit **ENet**, das in Godot schon steckt. Steam kommt später als zweiter Anschluss.
- **Schon da** (im Kernzweig): Eine Partie mit bis zu acht Menschen aufstellen, speichern und beim Laden das eigene Haus wiederfinden.
- **Es fehlt:** jede Verbindung, die Lobby selbst, ihre Tafel, die Kennung je Rechner, der Vergleich der Spielfassung und das gemeinsame Laden.
- **Die Lobby allein reicht nicht zum Spielen.** Sie endet, wenn alle dieselbe Stadt geladen haben. Damit danach die Zeit für alle gleich läuft, braucht es den gemeinsamen Takt (Schritte 1.3, 1.4, 1.6, 1.8).
- **Erster Schritt:** Zwei Spielfenster auf einem Rechner finden sich und zeigen die Namen beider Spieler. Mehr nicht.

---

## 2 Ist-Stand

### Was es gibt

| Teil | Stand | Stelle |
|---|---|---|
| Haus eines Menschen | Name, Volk, Geschlecht, Beruf, Glaube, Wappen, Gesicht, Bart, Spielername, Kennung | [Kern] `Core/Partie/Spielerhaus.cs:16–32`; fehlt in [main] |
| Partie mit mehreren Menschen | Liste `NeuePartie.Menschen`; ohne sie bleibt es beim Einzelspiel | [Kern] `Core/Partie/Partieaufbau.cs:77`, `:139`; in [main] trägt `Partieaufbau.cs:51` nur einen Menschen |
| Nur einmal je Partie | Hausname, Wappen, Kennung und Beruf; sonst Absage mit Grund | [Kern] `Core/Partie/Partieaufbau.cs:310–324` |
| Beruf „wer zuerst wählt“ | Abfragen „noch frei“ und „vergeben“ | [beide] `Core/Partie/Startaufstellung.cs:82`, `:92`. In den Daten stehen zehn Berufe (`game/daten/wirtschaft.json`, Abschnitt `berufe`), genug für acht Häuser |
| Wie viele Häuser passen | höchstens acht, begrenzt durch die Bauzonen der Karte | [beide] `Core/Partie/Partiebesetzung.cs:136`; [Kern] Menschen `:188`, Rivalen neben Menschen `:176` |
| Eigene Charakterzüge je Platz | jeder Platz würfelt für sich | [Kern] `Core/Partie/Partiebesetzung.cs:199` |
| Spielstand mit allen Menschen | Liste „Haus, Spielername, Kennung“ | [Kern] `Core/Speichern/Speicherstand.cs:52`, `:102–111` |
| Eigenes Haus wiederfinden | Laden mit Kennung gibt nie ein fremdes Haus zurück | [Kern] `Core/Speichern/Speicherung.cs:93`, `:134–137` |
| Daten und Karte reisen mit | Wirtschaftsdaten und Karte stehen im Spielstand | [main] `Core/Speichern/Speicherstand.cs:52`, `:55`; [Kern] `:59`, `:62` |
| Prüfsumme der ganzen Partie | ohne Namen, Kennungen und Tempo | [main] `Core/Mehrspieler/Zustandspruefsumme.cs:24`; [Kern] `:26` |
| Befehle mit Absender | Annahme von Befehlen anderer Rechner vorbereitet | [beide] `Core/Mehrspieler/Befehlsbote.cs:105`, `:156` |
| Würfeln und Setzen | Zeit steht, bis alle Häuser stehen | `Core/Simulation.cs:125` [main], `:127` [Kern]; die Befehle dazu `Core/Partie/Startreihenfolge.cs:366–378` [beide] |
| Haus einstellen | Seiten „Stadt wählen“, „Neue Partie“, „Oberhaupt“ für einen Menschen | [beide] `scripts/Hauptmenue.cs:128–132`, `:615–663` |

### Was fehlt

| Lücke | Beleg | Folge |
|---|---|---|
| **Verbindung** | Eine Suche nach ENet, Sockets und Steamworks in allen Quell- und Projektdateien fand auf beiden Ständen nichts | L1, L4 |
| **Lobby** | kein Menüpunkt (`scripts/Hauptmenue.cs:251–256` [beide]), keine Klasse | L2, L3, L7, L8 |
| **Kennung je Rechner** | Der Kern nimmt eine an, niemand erzeugt eine. Die Oberfläche lädt ohne Kennung: `scripts/Spielstaende.cs:139` [beide] | L5 erzeugt und merkt sie, L9 lädt damit |
| **Laden ohne Datei** | Das Menü kann der Stadt nur „neue Partie“ oder einen Dateipfad mitgeben: `scripts/Spielstaende.cs:17–35` [beide] | L9 |
| **Fassung des Spiels** | Eine Suche nach einer Versionsangabe in Projektdateien und Export fand keine. Es gibt nur Datenversion (116, [beide]) und Speicherformat (5, `Core/Speichern/Speicherstand.cs:25` [beide]) | L6 |
| **Vorschlag je Platz** | `SpielerWuerfeln` würfelt für jeden Menschen aus derselben Quelle, und es meidet vergebene Hausfarben noch nicht: Es ruft `Wappen.Zufall` ohne die vergebenen Farben auf ([Kern] `Core/Partie/Partiebesetzung.cs:251`; Methode dort `:221–254`, [main] ab `:212`), obwohl `Wappen.Zufall` sie annimmt (`Core/Dynastie/Wappen.cs:100` [beide]) | L2 |
| **Hausfarbe** | Der Kern prüft bei Menschen das Wappen, nicht die Farbe ([Kern] `Partieaufbau.cs:310–324`). Wer kein Wappen nennt, bekommt eine Vorlage; sind deren sechs Farben weg, kommt eine doppelte Farbe (`:300`) | Frage 1; die Lobby schickt immer ein festes Wappen |
| **Schalter je Rechner** | Der Haken „Entwickler-Optionen“ jedes Rechners setzt eine Regel der Partie: `scripts/Hauptszene.Entwickler.cs:16` [beide] | Prüfsummen wären sofort verschieden; L9 schaltet ihn für die Partie aus |
| **Gemeinsamer Takt** | Jeder Rechner rechnet nach der eigenen Uhr: `scripts/Hauptszene.cs:1445` [Kern], `:1455` [main] | L10, L11 |
| **Startoptionen** | Fast jede Option überspringt das Hauptmenü: `scripts/Hauptmenue.cs:86` [beide] | L1 nimmt die neuen Optionen dort aus |

### Gezählt: Farben und Wappen

Alles aus `Core/Dynastie/Wappen.cs` [beide, die Datei ist gleich]:

- **Acht Hausfarben:** Gold, Rot, Blau, Grün, Schwarz, Purpur, Ocker, Orange (`:56–70`). Die Liste `Hausfarben` hat elf Einträge, drei davon kommen nur noch in alten Karten vor (`Partiebesetzung.cs:154` [Kern]).
- **Die Farbe folgt dem Wappen:** Es zählt die erste Wappenfarbe, bei Silber die zweite (`:53`). Eine getrennte Farbwahl gibt es nicht (Nutzer 17.11.2026).
- **Zwölf fertige Wappen, aber nur sechs Farben** (`:30–44`): viermal Rot, viermal Blau, je einmal Gold, Purpur, Grün, Schwarz. Ocker und Orange fehlen.
- **Eigene Wappen:** Farben für Grund und Figur sind im Menü frei wählbar (`scripts/Hauptmenue.cs:500–503` [beide]). Aus zehn Teilungen, neun Farben und sechzehn Figuren ergeben sich 10 × 9 × 8 × 16 = 11.520 Wappen.

Daraus folgt: Acht Häuser können acht verschiedene Farben führen. Mit den Vorlagen allein geht es nicht, sie reichen für sechs. Ocker und Orange kommen aus der freien Farbwahl oder vom Knopf „Würfeln“ (`scripts/Hauptmenue.cs:505–508` [beide]), der aus allen Farben zieht. Der Kern kann beim Würfeln schon vergebene Farben meiden (`Core/Dynastie/Wappen.cs:100–110`). Nutzt die Lobby das, bekommt jeder Platz von selbst eine freie Farbe, und niemand muss etwas einstellen.

### Karten

In der Kartenwahl stehen für Spieler Köln und die Probestadt (`"spielbar": true` in `game/karten/` [main]). Beide fassen acht Häuser (`docs/LEVELDESIGN.md:154`; `docs/STARTOPTIONEN.md:14`). Die Greybox fasst nur vier (`docs/architektur/kern.md:282` [Kern]) und ist nur für Tests.

---

## 3 Ablauf für die Spieler

Beispiel mit Anna (Gastgeberin), Ben und Cora. Vorgaben des Nutzers sind mit **(N)** markiert, der Rest ist Vorschlag aus dem Mehrspieler-Plan oder steht als Frage in Teil 7.

1. **Eröffnen.** Anna klickt „Mehrspieler“, dann „Partie eröffnen“. Sie wählt die Stadt, die Rivalen und die Regeln der Partie. Danach steht sie in der Lobby und sieht ihre Adresse zum Weitersagen.
2. **Beitreten.** Ben klickt „Partie beitreten“ und tippt die Adresse ein. Klappt es nicht, liest er warum: nicht erreichbar, Partie voll, andere Spielfassung oder schon begonnen.
3. **Haus wählen.** Jeder hat einen Platz mit einem gewürfelten Vorschlag: Hausname, Volk, Glaube, Beruf, Wappen. Alles lässt sich ändern. Ein vergebener Beruf ist gesperrt, wer zuerst wählt, hat ihn **(N, 11.11.2026)**. Auch Hausname und Wappen gibt es nur einmal. Die Hausfarbe kommt aus dem Wappen **(N, 17.11.2026)**.
4. **Zwei klicken gleichzeitig.** Ben und Cora wählen im selben Augenblick „Schmied“. Es gilt, was zuerst bei Anna ankommt. Der andere behält seinen alten Beruf und liest „hat schon ein anderes Haus gewählt“.
5. **Bereit.** Wer fertig ist, meldet sich bereit. Wer danach etwas an seinem Haus ändert, ist nicht mehr bereit.
6. **Beginnen.** Sind alle bereit, kann Anna beginnen. Die Lobby ist dann zu.
7. **Laden.** Annas Rechner stellt die Stadt auf und schickt sie allen. Jeder sieht, wer schon fertig ist. Erst wenn alle fertig sind und dieselbe Stadt haben, geht es weiter.
8. **Spielbeginn.** Alle würfeln zugleich um die Reihenfolge, dann setzt einer nach dem anderen sein Haus **(N, 23.12.2026)**. Danach läuft die Zeit.

**Jemand fällt aus oder kommt wieder**

| Wann | Was geschieht |
|---|---|
| In der Lobby | Der Platz wird frei, Beruf und Wappen auch. Wer zurückkommt, tritt neu bei; ist sein Beruf noch frei, kann er ihn wieder wählen |
| Anna verlässt die Lobby | Die Lobby schließt, alle lesen „Der Gastgeber hat die Partie geschlossen“ |
| Beim Laden | Es ist noch nichts gespielt: Alle kehren in die Lobby zurück und lesen, wer fehlt. Die übrigen Häuser bleiben gewählt, das „Bereit“ ist weg |
| Im Spiel | Frage 7. In der ersten Fassung endet die Partie mit einer klaren Meldung (Mehrspieler-Plan, MP-9) |
| Wiederkommen ins Spiel | Der Rechner nennt seine Kennung und bekommt sein eigenes Haus zurück, nie ein fremdes. Gebaut wird das in 2.4 und 2.5 |

Später im Spiel gilt unverändert **(N)**: Pause für jeden unbegrenzt; am Jahresende 60 Sekunden, sobald der Erste fertig ist; schneller nur, wenn alle zustimmen; solange jemand eine eilige Frage offen hat, läuft das Spiel für alle einfach schnell (27.12.2026, MP-3).

---

## 4 Drei Wege für die Verbindung

In allen Wegen führt der Gastgeber die Lobby. Darüber liegt dieselbe schmale Schnittstelle „Leitung“, die nur Bytes kennt (Mehrspieler-Plan, Teil 9). Lobby und Spielregeln wissen nicht, welcher Weg darunter liegt.

| | **A. ENet aus Godot (empfohlen)** | B. Eigene Verbindung mit .NET (TCP) | C. Steam (später, zusätzlich) |
|---|---|---|---|
| Wofür | eigenes Netz | eigenes Netz | Internet, Freunde einladen |
| Lizenz | Godot MIT, ENet ebenfalls MIT-artig („Expat“) [Quelle 1, 2] | .NET-Laufzeit MIT [Quelle 7] | Steamworks.NET MIT [Quelle 9]; für Valves eigenes SDK gelten eigene Bedingungen [unbelegt, Seite gesperrt] |
| Mitzuliefern | nichts | nichts | Steamworks.NET und Valves Dateien je System [unbelegt] |
| Stärke | zuverlässig und in der richtigen Reihenfolge einstellbar [Quelle 3]; meldet Abbrüche [Quelle 6] | im Test ohne Godot prüfbar | Einladung aus der Freundesliste [Quelle 10], keine Adresse tippen |
| Schwäche | nur UDP; übers Internet Freigabe am Router nötig [Quelle 5] | Nachrichten trennen, Lebenszeichen und Zeitgrenzen selbst bauen | Steam-Konto je Spieler, Kosten; siehe Mehrspieler-Plan, Teil 9 |
| Größe | klein bis mittel | mittel | mittel |

**Ein konkreter Fehlerfall je Weg**

- **A, ENet:** Ben hat einen langsamen Rechner. Beim Aufbau der Stadt steht sein Spiel einige Sekunden. ENet muss auf beiden Seiten regelmäßig bedient werden [Quelle 6]; bleiben Antworten aus, trennt es nach voreingestellten Grenzen von 5 bis 30 Sekunden [Quelle 4, 8]. Ben fliegt also mitten im Laden hinaus, obwohl nichts kaputt ist. *Abhilfe:* Zeitgrenze beim Laden hochsetzen, die Verbindung zwischen den Ladeschritten bedienen, und L9 prüft genau das mit einem künstlich gebremsten Fenster.
- **B, eigene Verbindung:** TCP liefert einen fortlaufenden Strom; bei größeren Nachrichten muss man in einer Schleife lesen [Quelle 7]. Wo eine Nachricht endet, sagt er nicht. Annas zwei Meldungen „Ben ist Schmied“ und „Cora ist bereit“ können als ein Stück ankommen, oder die Stadt erst nur halb. Liest das Programm falsch, meldet es „beschädigt“. Auf einem Rechner klappt es meist, der Fehler zeigt sich erst im WLAN **[geschätzt]**.
- **C, Steam:** Verlässt der Besitzer eine Steam-Lobby, macht Steam von selbst einen anderen zum Besitzer [Quelle 10]. Anna stürzt ab, Steam nennt Ben als neuen Besitzer. Die Lobby sieht gesund aus, aber die gewählten Häuser lagen auf Annas Rechner. *Abhilfe:* Unser Gastgeber steht fest in den Daten der Lobby; geht er, schließen alle.

**Empfehlung: A, danach C.** A braucht nichts Neues im Spiel und lässt sich mit zwei Fenstern prüfen. B bleibt die Rückfalllösung, falls ENet im Test Ärger macht. Das deckt sich mit dem Mehrspieler-Plan.

---

## 5 Was die Lobby übergibt

### Zwei Prüfungen

**Beim Beitreten** vergleicht der Gastgeber die Fassungen. **Nach dem Laden** vergleicht er die Prüfsumme der fertigen Partie. Erst wenn beide stimmen, beginnt das Spiel.

| Angabe | Woher | Wozu |
|---|---|---|
| **Nummer der Lobby-Sprache** | feste Zahl im Programm (neu) | Versteht der andere unsere Nachrichten überhaupt? |
| **Kennung des Programms** | Commit, beim Export eingebaut (neu, L6 = Schritt 0.5) | Rechnen beide mit denselben Formeln? |
| **Speicherformat, Datenversion** | `Speicherstand.AktuellesFormat`, `Wirtschaftsdaten.Version` [beide] | schneller Vergleich mit lesbarer Zahl |
| **Kennung je Mensch** | einmal je Rechner gewürfelte lange Zeichenfolge, im Benutzerordner gemerkt (neu, L5) | das eigene Haus wiederfinden (`Spielerhaus.Kennung` [Kern]) |
| **Spielername** | selbst eingetippt | nur Anzeige |
| **Haus je Mensch** | `Spielerhaus` [Kern], Reihenfolge = Plätze der Lobby | Aufstellung der Partie |
| **Startwert** | Gastgeber würfelt ihn | steckt in `Partieeinstellungen.Zufallsstartwert`, `Core/Partie/Partieeinstellungen.cs:91` [beide] |
| **Einstellungen, Rivalen** | Gastgeber, `Partieeinstellungen` und der gemeinsame Teil von `NeuePartie` | für alle gleich |
| **Karte** | Gastgeber | in der Lobby nur Kennung und Name zur Anzeige; die Karte selbst kommt mit der Partie |
| **Fertige Partie** | Spielstand des Gastgebers, gepackt und in Stücken | alle laden denselben Stand, auch der Gastgeber |
| **Prüfsumme** | `Zustandspruefsumme.Berechnen` auf jedem Rechner | haben wirklich alle dieselbe Stadt? |

Weil nur der Gastgeber die Partie aufstellt, müssen die anderen Startwert, Daten und Karte nicht selbst zusammensetzen: Alles steht im Spielstand. Eine eigene Prüfsumme nur für Daten oder Karte ist darum unnötig, beide stecken in der Prüfsumme der Partie.

### Worauf L5 und L9 achten müssen

- **Erst Regeln, dann speichern.** Die Spielszene schaltet `EndetOhneMenschen` ein (`scripts/Hauptszene.cs:1362` [Kern]), und die zählt in der Prüfsumme mit. Der Gastgeber setzt sie **vor** dem Speichern. Die Entwicklersperre bleibt auf allen Rechnern zu.
- **Zwei Fenster, eine Kennung.** Auf einem Rechner teilen sich beide Fenster den Benutzerordner, also auch die Kennung. Der Kern lehnt das ab („gehören demselben Spieler“, `Partieaufbau.cs:319–320` [Kern]), und beide schreiben in `automatisch.json` (`scripts/Spielstaende.cs:56` [beide]). Jedes Fenster braucht einen eigenen Ordner; unter Linux geht das mit `XDG_DATA_HOME` (Tipp am Ende von `docs/STARTOPTIONEN.md`), unter Windows wird der Weg in L5 geklärt und geprüft.
- **Die Kennung ist kein Passwort.** Sie steht im Spielstand, den alle bekommen. Unter Freunden genügt das. Der Gastgeber zeigt sie nicht an und lässt dieselbe Kennung nicht zweimal gleichzeitig herein.
- **Der Gastgeber prüft alles selbst.** Ein Rechner darf nur seinen eigenen Platz ändern. Zu lange Namen, unbekannte Berufe und zu große Nachrichten werden abgelehnt.

### Verschiedene Spielfassungen

| Fall | Folge |
|---|---|
| Kennung des Programms verschieden | Absage: „Anna spielt mit 3f2a…, du mit 91bc…. Bitte beide dieselbe Fassung laden.“ Kein Versuch, es trotzdem zu verbinden: Schon eine geänderte Formel ließe die Partien auseinanderlaufen |
| Speicherformat oder Datenversion verschieden | ebenso, mit den beiden Zahlen |
| Windows gegen Linux, gleiche Fassung | erlaubt; der CI-Job „Gleichheit Linux/Windows“ prüft das Rechnen |
| Programm aus dem Editor ohne Kennung | gilt als „Entwicklung“ und passt nur zu „Entwicklung“, mit sichtbarem Hinweis |
| Fassungen gleich, Prüfsumme nach dem Laden verschieden | Halt vor dem ersten Würfeln, beide Stände auf die Platte, zurück in die Lobby mit Meldung |

---

## 6 Bauschritte

Größe klein / mittel / groß ohne Zeitangabe **[geschätzt]**. Für `scripts/Netz*.cs` ist noch kein Bereich festgelegt. Vorschlag wie im Mehrspieler-Plan: kern schreibt Regeln ohne Godot, oberflaeche den Anschluss an Godot; der Teamleiter entscheidet.

**Voraussetzung ab L2:** Der Kernzweig (ad502655a) ist in `main`. L1, L5 und L6 gehen auch ohne ihn.

| Nr. | Schritt | Bereich | Hängt ab von | Größe | Prüfung |
|---|---|---|---|---|---|
| **L1** | **Zwei Fenster finden sich.** Zwei neue Startoptionen: eröffnen und beitreten per Adresse. Eine schlichte Probetafel zeigt die Spielernamen. Verglichen werden Nummer der Lobby-Sprache und Datenversion. Noch kein Haus, keine Partie, kein Menüpunkt | oberflaeche | – | klein | Ein Rechner, zwei Fenster: Beide zeigen beide Namen. Ein Fenster schließen: Das andere meldet es. Mit absichtlich falscher Nummer: Absage mit Grund. Ohne die Optionen startet das Spiel wie bisher |
| **L2** | **Regeln der Lobby im Kern**, ohne Netz und Godot: Plätze, beitreten, verlassen, Haus ändern, bereit, Einstellungen, beginnen. Jede Absage mit Grund. Eigener Würfelvorschlag je Platz ohne vergebene Namen, Wappen, Farben. Ergebnis ist ein `NeuePartie` mit `Menschen` | kern | Kernzweig, Frage 1, 3 | mittel | Tests: gleicher Beruf → der Zweite wird abgelehnt; Platz frei → Beruf frei; acht Menschen in Köln lassen sich aufstellen; ein Rechner kann fremde Plätze nicht ändern |
| **L3** | **Nachrichten und Leitung im Kern**: die Lobby spricht nur über die Schnittstelle „Leitung“; dazu eine künstliche Leitung im Speicher. Dieselbe Schnittstelle nutzt später der Takt (1.3) | kern | L2 | klein | Test mit acht Teilnehmern in einem Prozess, verzögert und mit Abbruch: Am Ende zeigen alle dieselbe Lobby. Unlesbares und zu Großes trennt, ohne abzustürzen. Ein `Spielerhaus` mit Gesicht und Bart kommt unverändert an |
| **L4** | **ENet hinter die Leitung**: Der Anschluss aus L1 erfüllt jetzt die Schnittstelle „Leitung“ aus L3, und die Lobby aus L2 läuft darüber. Noch ohne Tafel, über die Startoptionen aus L1 | oberflaeche | L1, L3, L5 (zwei Fenster brauchen zwei Kennungen) | klein | Zwei Fenster auf einem Rechner, gesteuert über Startoptionen: Beitreten, Haus wählen, bereit. Beide schreiben denselben Stand der Lobby ins Protokoll; ein vergebener Beruf wird abgelehnt; Fenster zu → Platz frei |
| **L5** | **Kennung je Rechner und eigener Ordner je Fenster**: Die Kennung wird beim ersten Mal gewürfelt und im Benutzerordner gemerkt. Für den Test auf einem Rechner bekommt jedes Fenster einen eigenen Ordner | oberflaeche | – | klein | Neustart: dieselbe Kennung. Zwei Fenster mit eigenem Ordner: verschiedene Kennungen, keine Datei gemeinsam. Unter Linux mit `XDG_DATA_HOME`; **unter Windows hier klären und prüfen**, was dort geht |
| **L6** | **Kennung des Programms** (= Schritt 0.5) beim Export einbauen und im Hauptmenü zeigen | infra, oberflaeche | – | klein | Export für Windows und Linux zeigt dieselbe Kennung |
| **L7** | **Entwurf der Lobby-Tafel** im Stil Zunftlade, wenig Text; dem Nutzer vor dem Bau zeigen | oberflaeche | Fragen 1 bis 5 | klein | Nutzer nimmt den Entwurf ab |
| **L8** | **Lobby-Tafel und Menüpunkt „Mehrspieler“**; vorhandene Hauswahl und Oberhaupt-Seite wiederverwenden | oberflaeche | L4, L5, L6, L7; Frage 6 (ohne Antwort vorläufig 20 Jahre, das ist nur die Empfehlung) | mittel | Klicktest mit zwei Fenstern: Vergebenes ist bei beiden gesperrt, „Bereit“ wirkt, Abbruch gibt den Platz frei; Einzelspiel unverändert |
| **L9** | **Gemeinsam laden**: Gastgeber stellt auf, speichert, schickt; alle laden mit ihrer Kennung und vergleichen die Prüfsumme. Kein `automatisch.json` von zwei Fenstern | oberflaeche, kern | L8 | mittel | Zwei Fenster zeigen dieselbe Stadt und jeder sein eigenes Haus, Prüfsummen gleich; Gegenprobe mit einem absichtlich veränderten Stand; ein gebremstes Fenster fliegt nicht hinaus; Abbruch beim Laden führt zurück in die Lobby |
| **L10** | **Gemeinsamer Takt, Kern-Teil** (= 0.1, 1.3, 1.4): Züge des Gastgebers, feste Liste Platz → Haus, Prüfstand in einem Prozess | kern; bei 0.1 auch oberflaeche | Kernzweig; L3 für die Leitung. **Nicht** von L9 | mittel | wie dort: zehn Jahre mit zwei Menschen im Prüfstand, gleiche Prüfsummen |
| **L11** | **Gemeinsam beginnen, Szenen-Teil** (= 1.6, 1.8): Die Stadt folgt den Zügen, alle würfeln und setzen gemeinsam | oberflaeche, kern | L9, L10 | groß | wie dort; zwei Fenster spielen vom Würfeln bis zum ersten Jahreswechsel mit gleichen Prüfsummen |
| **L12** | **Zwei echte Rechner**, einer mit Windows (= 1.9) | integration, Nutzer | L11 | klein | fünf Spieljahre ohne Abweichung |

**Reihenfolge:** L1, L5 und L6 sofort und gleichzeitig. L10 läuft im Kern neben L4 bis L9. Wiederkommen ins Spiel (2.4, 2.5), Fortsetzen einer gespeicherten Partie, auch mit anderem Gastgeber (2.6), und Steam (4.1, 4.2) folgen später wie im Mehrspieler-Plan.

**Regeln, die überall gelten:** Lobby und Netz verändern nie den laufenden Kern; keine Uhr, kein Faden und kein Netz im Kern. Keine neue Datenversion, kein neues Speicherformat. Neue Startoptionen kommen in `docs/STARTOPTIONEN.md`.

### Angenommen, es ist gescheitert

| Wahrscheinlich | Was geschah | Gegenmaßnahme |
|---|---|---|
| HOCH | Die Lobby ist fertig und schön, aber nach dem Laden kann niemand zusammen spielen, weil der Takt fehlt | L9 ausdrücklich nur als „gemeinsam laden“ melden; L10 nebenher bauen |
| MITTEL | Auf einem Rechner geht alles, zwischen zwei Rechnern blockt die Firewall | L1 früh auch an zwei echten Rechnern probieren; Hinweis im Fenster „Partie eröffnen“ |
| MITTEL | Lange Ladezeiten werfen langsame Rechner hinaus | Prüfung mit gebremstem Fenster in L9 |

---

## 7 Fragen an den Nutzer

Acht Fragen. Die Fragen 6 bis 8 stehen schon als MP-5, MP-9 und MP-11 im Mehrspieler-Plan und sind noch offen. L1, L5 und L6 brauchen keine Antwort.

**1. Dürfen zwei Menschen dieselbe Hausfarbe führen?**
*Beispiel:* Anna nimmt den Hammer auf Rot. Ben möchte das Schwert auf Rot. Beide Häuser hätten rote Fahnen.
*Empfehlung:* **Nein, solange noch eine Farbe frei ist.** Der Kern lässt es weiter zu, die Lobby sperrt vergebene Farben. Es gibt acht Farben und höchstens acht Häuser, also findet jeder eine. Der gewürfelte Vorschlag nimmt gleich eine freie Farbe. Nur wer eine fertige Vorlage anklickt, hat bloß sechs Farben zur Wahl.
*Hinweis:* Dieselbe Frage steht im Kernzweig schon in `docs/bereiche/kern.md:110`. Beim Zusammenführen bleibt nur eine von beiden.

**2. Wie findet man die Partie im eigenen Netz?**
*Beispiel:* Ben tippt „192.0.2.20“ ein, oder er sieht eine Liste mit „Annas Partie in Köln“ und klickt darauf.
*Empfehlung:* **Zuerst die Adresse eintippen.** Das ist klein und sicher zu prüfen. Die Liste kommt später dazu, falls das Tippen stört.

**3. Was geschieht mit dem „Bereit“, wenn der Gastgeber eine Regel ändert?**
*Beispiel:* Ben ist bereit. Anna stellt die Rivalen von „Leicht“ auf „Schwer“.
*Empfehlung:* **Alle müssen neu „Bereit“ drücken.** So beginnt niemand mit Regeln, die er nicht gesehen hat.

**4. Darf jeder in der Lobby das Gesicht seines Oberhaupts gestalten?**
*Beispiel:* Cora stellt zehn Minuten lang Nase und Bart ein, die anderen warten.
*Empfehlung:* **Ja, wie im Einzelspiel und ohne Zeitgrenze.** Wer nichts einstellt, bekommt ein gewürfeltes Gesicht. Die anderen sehen „gestaltet noch“.

**5. Sind selbst gebaute Karten aus der Kartenwerkstatt erlaubt?**
*Beispiel:* Anna hat eine eigene Stadt gebaut, Ben hat die Datei nicht.
*Empfehlung:* **In der ersten Fassung nur die mitgelieferten Städte.** Technisch reist die Karte mit der Partie mit, darum kann es später leicht dazukommen.

**6. Welche Länge ist in der Lobby voreingestellt?** (MP-5)
*Beispiel:* Bis 1600 sind es bei einfachem Tempo 50 Stunden, 20 Spieljahre sind etwa 5 Stunden.
*Empfehlung:* **20 Spieljahre**, vom Gastgeber änderbar.

**7. Ein Mitspieler ist im Spiel plötzlich weg. Wie lange warten die anderen?** (MP-9)
*Beispiel:* Bens WLAN fällt aus, Anna und Cora sitzen vor der Stadt.
*Empfehlung:* **60 Sekunden steht die Zeit, dann führt der Computer Bens Haus, bis er zurück ist.** Die Übrigen dürfen gemeinsam länger warten. In der ersten Fassung endet die Partie noch mit einer Meldung.

**8. Was ist, wenn der Gastgeber im Spiel aufhört?** (MP-11)
*Beispiel:* Anna muss weg, Ben möchte weiterspielen.
*Empfehlung:* **Die Partie endet für heute.** Jeder hat den Stand vom letzten Jahreswechsel, und Ben kann damit später neu eröffnen. Das Fortsetzen einer gespeicherten Partie kommt erst mit Schritt 2.6; bis dahin ist die Partie dann vorbei.

---

## 8 Quellen und Unbelegtes

Alle am 28.12.2026 wirklich aufgerufen. Bei Godot die Dateien genau der Fassung 4.7.2.

1. Godot, Lizenz (MIT): https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/LICENSE.txt
2. ENet in Godot, Lizenz: https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/thirdparty/enet/LICENSE und Eintrag „ENet … License: Expat“ in https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/COPYRIGHT.txt
3. Zuverlässige, geordnete Übertragung (`TRANSFER_MODE_RELIABLE`): https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/doc/classes/MultiplayerPeer.xml
4. Trennung und Zeitgrenzen (`set_timeout`): https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/modules/enet/doc_classes/ENetPacketPeer.xml
5. Nur UDP, Freigabe am Router: https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/modules/enet/doc_classes/ENetMultiplayerPeer.xml
6. ENet regelmäßig auf beiden Seiten bedienen (`service`): https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/modules/enet/doc_classes/ENetConnection.xml
7. .NET: TCP als Strom, Lesen in einer Schleife: https://raw.githubusercontent.com/dotnet/docs/main/docs/fundamentals/networking/sockets/tcp-classes.md · Lizenz: https://raw.githubusercontent.com/dotnet/runtime/main/LICENSE.TXT
8. Voreingestellte Zeitgrenzen 5.000 und 30.000 ms: https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/thirdparty/enet/enet/enet.h
9. Steamworks.NET, Lizenz MIT: https://raw.githubusercontent.com/rlabrecque/Steamworks.NET/master/LICENSE.txt · baut gegen Steam-SDK 1.65, neueste Veröffentlichung 2025.165.0: https://github.com/rlabrecque/Steamworks.NET · https://github.com/rlabrecque/Steamworks.NET/releases
10. Steam-Lobby: Einladung, Besitzerwechsel (Erklärungen an `InviteUserToLobby` und `GetLobbyOwner`): https://raw.githubusercontent.com/rlabrecque/Steamworks.NET/master/com.rlabrecque.steamworks.net/Runtime/autogen/isteammatchmaking.cs

**Unbelegt**

- Die Seiten docs.godotengine.org, partner.steamgames.com und learn.microsoft.com waren in dieser Sitzung nicht erreichbar. Kosten und Bedingungen von Steam sind darum hier nicht geprüft; der Mehrspieler-Plan nennt sie nur aus Suchauszügen.
- Ob Steamworks.NET mit Godot 4.7.2 läuft, ist nicht ausprobiert (Schritt 4.1).
- Ob ein Neuaufbau der Stadt auf einem langsamen Rechner wirklich über die Zeitgrenze von ENet kommt, ist nicht gemessen (L9).
- Ob sich ein `Spielerhaus` mit allen Gesichtswerten ohne Verlust als Nachricht verschicken lässt, ist nicht getestet (L3).
- Wie zwei Fenster unter Windows getrennte Ordner bekommen, ist nicht geprüft (L5).
- Nichts wurde gebaut oder ausgeführt.
