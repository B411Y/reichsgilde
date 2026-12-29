# Mehrspieler: Plan (27.12.2026)

Nur Planung, kein Code. Gelesen auf `main` 50679f23. Bereich: kern. Ersetzt den Plan vom 23.12.2026 (Zweig `kern/mehrspieler-plan-cloud`, nicht gemergt).
Kennzeichen: **[belegt]** am Code gelesen (Datei:Zeile) oder in einer Quelle gefunden, **[geschätzt]** Annahme, **[unbelegt]** nicht nachprüfbar gewesen.
Kürzel: `Core/` = `src/Reichsgilde.Core/`, `scripts/` = `game/scripts/`, „Gleichheitsprüfung“ = [mehrspieler-gleichheit-2312.md](mehrspieler-gleichheit-2312.md) (PR #700).

Teile: [1 Kurz](#1-kurz-für-den-nutzer) · [2 Fragen](#2-fragen-an-den-nutzer) · [3 Stufenplan](#3-stufenplan) · [4 Gleichheitsprüfung](#4-gleichheitsprüfung-was-ist-behoben) · [5 Neu seit dem 23.12.](#5-neu-seit-dem-2312) · [6 Bestand](#6-bestand-im-code) · [7 Regeln ab jetzt](#7-regeln-ab-jetzt-für-neue-funktionen) · [8 Netz](#8-netz) · [9 Technikvergleich](#9-technik-im-vergleich) · [10 Spielregeln](#10-spielregeln-zu-mehreren) · [11 Oberfläche](#11-oberfläche-ablauf-und-inhalt) · [12 Test](#12-test-ohne-zweiten-rechner) · [13 Schummeln](#13-schummeln-unter-freunden) · [14 Gegenprüfung](#14-gegenprüfung-und-fehlerfälle) · [15 Ungeklärt](#15-ungeklärt) · [16 Quellen](#16-quellen)

---

## 1 Kurz für den Nutzer

**So funktioniert es.** Jeder Rechner rechnet die ganze Stadt selbst. Übers Netz geht nur, was die Spieler tun, zum Beispiel „Haus Hammerschmid kauft einen Karren“. Einer ist der Gastgeber. Sein Rechner sammelt alle Handlungen, legt die Reihenfolge fest und gibt den Takt vor. Weil alle dasselbe in derselben Reihenfolge rechnen, sehen alle dieselbe Stadt.

**Was schon da ist.** Der schwerste Teil: Das Spiel rechnet überall gleich. Das wurde am 23.12. mit 316 Partien geprüft, auch mit drei und acht Menschen, ohne Abweichung. Neu seit Weihnachten: Das Würfeln um die Startplätze ist im Rechenteil schon für mehrere Menschen gebaut, und jeder Karren hat eine feste Nummer.

**Was noch fehlt.** Eine Partie mit mehreren Menschen aufstellen, der gemeinsame Takt, die Verbindung, die Lobby (der Raum, in dem sich alle vor dem Start treffen) und Regeln für Pause und Jahresende. Einen Netzwerkteil gibt es noch gar nicht.

**Was du zuerst spielen kannst.** Zwei Spieler im selben Heimnetz, eine Stadt, Rivalen füllen auf. Einer klickt „Partie eröffnen“, der andere tippt die angezeigte Adresse ein. Beide wählen Haus und Beruf, würfeln, setzen ihre Häuser und spielen gegeneinander. Noch ohne Chat, ohne Steam und ohne Rückkehr nach einem Abbruch.

**Wann was**

| Wann | Was |
|---|---|
| Sofort nebenbei | Kleine Vorarbeiten, die auch dem Einzelspiel nützen, und ein automatischer Test mit zwei Menschen. Er warnt, sobald eine neue Funktion den Mehrspieler stört |
| Danach | Zwei Spieler im Heimnetz, dann Pausenregeln und Wiedereinstieg |
| Erst wenn die Inhalte fertig sind | Bis acht Spieler, Geheimnisse und Gerechtigkeit zwischen Spielern, zuletzt Steam |

**Die größten Risiken**

1. **Neue Funktionen machen den Mehrspieler unbemerkt kaputt.** Darum der automatische Test zuerst.
2. **Die Fenster sind für einen Spieler gebaut.** Menü, Briefe und Jahresbericht halten heute die Zeit an, aber nur auf dem eigenen Rechner.
3. **Warten verdirbt den Spaß.** Würfeln, Setzen, Jahresende und Pausen kosten bei acht Spielern leicht viele Minuten.
4. **Partien sind lang.** Ein Spieljahr dauert 15 Minuten, bis 1600 wären es 50 Stunden.

**Was du tun kannst:** MP-1, MP-2 und MP-3 sind seit dem 27.12.2026 entschieden (Teil 2). Von den übrigen Fragen geht es ohne Antwort trotzdem weiter, dann gilt vorläufig die Empfehlung. Eine Frage ist weggefallen, acht sind offen.

---

## 2 Fragen an den Nutzer

**Schon entschieden, wird nicht neu gefragt**

| Thema | Entscheidung | Quelle |
|---|---|---|
| Grundform | gegeneinander in einer Stadt, Rivalen füllen auf, bis 8 Spieler, Steam und Heimnetz | Nutzer, im Auftrag vom 27.12.2026 bestätigt; im Repository steht davon nur „Lockstep, bis 8 Menschen“ (`docs/bereiche/archiv/kern.md:539`) |
| Tempo | gemeinsam; schneller nur, wenn alle zustimmen | wie oben |
| Pause | jeder darf, unbegrenzt | Nutzer 27.12.2026 (MP-1), ersetzt „begrenzt“. Damit ist F9 in `docs/entwuerfe/top25-2512.md:53` beantwortet; die dortige Empfehlung „das Tempo wählt der Gastgeber“ gilt nicht |
| Alte Spielstände | egal | Auftrag vom 27.12.2026 |
| **MP-10, Startplatz (gestrichen)** | Alle würfeln zugleich, danach setzt einer nach dem anderen. Wer zu lange wartet, kommt ans Ende, sein Platz wird gelost (2 Minuten, dann 15 Sekunden) | Nutzer 23.12.2026, `docs/bereiche/kern.md:390–392` |
| **MP-10, Beruf (gestrichen)** | Jeder Beruf höchstens einmal je Partie; im Mehrspieler gilt „wer zuerst wählt“ | Nutzer 11.11.2026, `docs/bereiche/archiv/kern.md:1332`. `docs/bereiche/kern.md:83` sagt ohne Quelle das Gegenteil, siehe Teil 15 |

Die Nummern sind dieselben wie im Plan vom 23.12.

### Zuerst wichtig (für zwei Spieler im Heimnetz)

**MP-1 Wie viel Pause darf jeder machen?**
**Entschieden (Nutzer 27.12.2026): Pause ist für jeden unbegrenzt.** Das ersetzt das frühere „begrenzt“; keine der drei Möglichkeiten unten gilt.

*Beispiel:* Anna drückt mitten im Jahr Pause, weil es an der Tür klingelt. Ben will weiterspielen.
- **A** 3 Pausen je Spieler und Spieljahr, jede höchstens 2 Minuten. Sind alle einverstanden, auch länger.
- **B** Ein Zeitkonto: 5 Minuten je Spieler und Spieljahr, frei aufgeteilt.
- **C** Eine Pause je Spieljahr, höchstens 5 Minuten.

*Frühere Empfehlung A (überholt):* Leicht zu merken, reicht für die Tür, und niemand kann alle lange aufhalten.

**MP-2 Hält das Jahresende für alle kurz an?**
**Entschieden (Nutzer 27.12.2026): Das Jahresende hält für alle an. Sobald der erste Spieler alles durchgeklickt hat, haben die übrigen noch 60 Sekunden, dann beginnt das nächste Jahr.** Vorher läuft keine Frist.

*Beispiel:* Um 23 Uhr endet das Jahr, Ratssitzung und Jahresbericht kommen. Anna liest noch, bei Ben arbeitet schon die Gießerei.
- **A** Die Zeit steht, bis alle „Weiter“ gedrückt haben, höchstens 60 Sekunden.
- **B** Die Zeit läuft durch, jeder liest nebenher.

*Frühere Empfehlung A, mit der geänderten Frist angenommen:* Sonst verliert, wer liest. Die Grenze verhindert ewiges Warten. Es zählt nicht als Pause aus MP-1.

**MP-3 Was passiert mit eiligen Briefen bei hohem Tempo?**
**Entschieden (Nutzer 27.12.2026): A.** Solange jemand eine eilige Frage offen hat, läuft das Spiel für alle einfach schnell.

*Beispiel:* Annas Tochter wird krank, der Brief gibt 2 Spielstunden Zeit. Bei einfachem Tempo sind das etwa 95 Sekunden, bei achtfachem nur 12.
- **A** Solange jemand eine eilige Frage offen hat, läuft die Zeit für alle einfach schnell.
- **B** Das Tempo bleibt. Wer zu langsam ist, bekommt die Vorgabe, die im Brief steht.
- **C** Die Zeit steht, bis geantwortet ist.

*Empfehlung:* **A.** Niemand verpasst etwas, und niemand hält das Spiel ganz an. Die anderen sehen nur „eine Entscheidung steht an“, nicht bei wem.

### Wichtig für die Stufe danach

**MP-4 Was geschieht, wenn ein Mitspieler pleite ist oder sein Haus ausstirbt?**
*Beispiel:* Haus Hammerschmid geht 1412 bankrott. Heute endet damit die Partie. Ben möchte aber weiterspielen.
- **A** Anna scheidet aus und darf zuschauen, Ben spielt weiter.
- **B** Anna darf ein Haus der Rivalen übernehmen.
- **C** Die Partie endet für alle.

*Empfehlung:* **A.** Ein Zuschauer-Modus steht schon im Phasenplan (`docs/ENTSCHEIDUNGEN.md:176`). B wäre eine neue Funktion.
*Ohne Antwort:* Der Rechenteil lässt die Partie für die anderen weiterlaufen. Anna sieht ihren Schlussbericht und kann die Partie verlassen. Das Zuschauen selbst wartet.

**MP-9 Ein Mitspieler ist weg. Wie lange warten wir?**
*Beispiel:* Bens WLAN fällt mitten im Spiel aus. Anna weiß nicht, ob er gleich wiederkommt.
- **A** 60 Sekunden steht die Zeit, dann führt der Computer Bens Haus, bis er zurück ist.
- **B** Der Computer übernimmt sofort.
- **C** Die Partie wartet, bis Ben wieder da ist.

*Empfehlung:* **A.** Kurze Aussetzer stören kaum, ein langer Ausfall beendet den Abend nicht. Die Übrigen dürfen gemeinsam länger warten.
*Ohne Antwort:* In der ersten Fassung endet die Partie mit einer klaren Meldung. A wird erst mit dem Wiedereinstieg gebaut.

**MP-11 Was ist, wenn der Gastgeber aufhört?**
*Beispiel:* Anna hat die Partie eröffnet und muss weg. Ben würde gern weiterspielen.
- **A** Die Partie endet für heute. Jeder Rechner hat den Stand vom letzten Jahreswechsel, und Ben kann damit neu eröffnen.
- **B** Bens Rechner übernimmt sofort, das Spiel läuft weiter.

*Empfehlung:* **A.** Es geht höchstens ein Spieljahr verloren, bei einem ordentlichen Abschied gar nichts. B ist aufwendig und fehleranfällig.
*Ohne Antwort:* A.

### Kann warten, bis die Inhalte fertig sind

**MP-5 Wie lang ist eine Partie, und wer gewinnt?**
*Beispiel:* Von 1400 bis 1600 sind es bei einfachem Tempo 50 Stunden. Das schafft kaum eine Runde von Freunden.
- **A** Vorgabe 20 Spieljahre, etwa 5 Stunden, auf mehrere Abende teilbar.
- **B** Vorgabe 10 Spieljahre, etwa 2,5 Stunden, ein Abend.
- **C** Wie im Einzelspiel bis 1600.

*Empfehlung:* **A.** Nach den Messungen wird man in 8 bis 12 Jahren Bürger, danach bleibt noch Zeit für Rat und Ränke. Es gewinnt, wer in der Rangliste vorn steht. In der Lobby änderbar.
*Ohne Antwort:* Das Endjahr ist schon heute einstellbar. Die Vorgabe wird erst mit der Lobby gebraucht.

**MP-6 Was darf ich über das Haus eines Mitspielers wissen?**
*Beispiel:* Die Rangliste zeigt heute Bens genaues Vermögen. Die Vorschau im Rat verrät auch, wie Ben schon abgestimmt hat.
- **A** Öffentlich: Stand, Ämter, Betriebe, Familie, Vermögen, Anklagen. Geheim: Banden, Spitzel, Beweise, Geheimnisse, Karrenaufträge und die Stimme bis zur Sitzung.
- **B** Wie A, aber auch das Vermögen ist geheim.
- **C** Alles offen.

*Empfehlung:* **A.** Es ändert am wenigsten und lässt den Spitzeln ihren Sinn.
*Ohne Antwort:* Zum Probespielen bleibt alles wie heute. Neue Funktionen kennzeichnen Geheimes trotzdem schon.

**MP-7 Sind harte Taten gegen Mitspieler erlaubt?**
*Beispiel:* Ben lässt Annas Sohn entführen und verlangt 5.000 Gulden. Gegen einen Rivalen darf er das heute.
- **A** Ja, alles wie gegen Rivalen, mit denselben Kosten und Strafen.
- **B** Ja, aber in der Lobby abschaltbar.
- **C** Nein, gegen Mitspieler nur Handel, Rat und Gericht.

*Empfehlung:* **A.** Es gehört zum Spiel, und der Rechenteil macht schon heute keinen Unterschied. Fällt beim Probespielen etwas Unfaires auf, kommt es als eigene Frage.
*Ohne Antwort:* A.

**MP-8 Sollen Häuser von Spielern untereinander heiraten können?** (Idee, bisher nicht verlangt)
*Beispiel:* Annas Tochter soll Bens Sohn heiraten. Heute heiratet nur das Oberhaupt, und nur Leute aus der Brautschau der Stadt.
- **A** Nein, vorerst nicht.
- **B** Ja, später als eigenes Vorhaben, dann auch mit Rivalen.

*Empfehlung:* **A.** Erbe, Mitgift, Namen und Bündnisse hängen daran.
*Ohne Antwort:* A, es wird nichts gebaut.

**MP-12 Wann kommt Steam?** (Dass es kommt, ist entschieden.)
*Beispiel:* Um Freunde über Steam einzuladen, braucht das Spiel eine eigene Nummer bei Steam. Sie kostet einmalig 100 US-Dollar.
- **A** Nach dem Heimnetz, wenn die Steam-Seite ohnehin ansteht.
- **B** Gleich zu Beginn mitbauen.

*Empfehlung:* **A.** Im Heimnetz lässt sich alles prüfen, ohne Geld auszugeben. Die Verbindung wird so gebaut, dass Steam später nur ein zweiter Anschluss ist.
*Ohne Antwort:* A, vor einer Ausgabe wird gefragt.

---

## 3 Stufenplan

Größe: klein / mittel / groß, ohne Zeitangabe **[geschätzt]**. `Netz*.cs` sind neue Dateien in `game/scripts/`; für sie gibt es noch keinen zuständigen Bereich. Vorschlag: kern schreibt die Regeln (ohne Godot), oberflaeche den Anschluss an Godot. Das legt der Teamleiter fest.

**Reihenfolge:** Stufe 0 und die Kernschritte 1.1 bis 1.4 gehen neben der Arbeit an den Inhalten. Sie ändern am Einzelspiel nichts Sichtbares, und ab 1.4 prüft jede Änderung den Mehrspieler mit. 1.5 bis 1.9 ergeben die erste spielbare Fassung, Stufe 2 macht sie alltagstauglich. Stufe 3 und 4 lohnen erst nach den Inhalten.

**Stand 28.12.2026 (Zweig `kern/mehrere-menschen-2-cloud`):** fertig sind 0.2, 0.7, 0.8, 1.1 und 1.2, dazu der Kernteil von 0.6 samt der einen Stelle in der Hauptszene. Als Nächstes im Kern: 0.1 mit 1.3, dann 1.4. Die Teile 4 bis 6 beschreiben den Stand vom 27.12.

### Stufe 0: sofort nebenbei

| Nr. | Schritt | Stand 27.12. | Bereich | Größe | Prüfung |
|---|---|---|---|---|---|
| 0.1 | **Ein Schalter für „Mehrspieler“.** Die Oberfläche erkennt das Einzelspiel an „Verzögerung = 0“ (`scripts/Hauptszene.Ratssitzung.cs:113`, `Hauptszene.Entscheidungsbrief.cs:112`). Mit dem Weg aus Teil 8 ist sie auch zu mehreren 0 | offen. Neu hängen auch Würfeln, Platzwahl und Einzug daran | kern, oberflaeche | klein | Test: Verzögerung 0 und Mehrspieler an → keine Haltegründe; Klicktest Einzelspiel unverändert |
| 0.2 | **„Einwohner neu zählen“** (`docs/bereiche/kern.md:112`, Gleichheitsprüfung Nr. 8). Stört, sobald mitten in der Partie geladen wird | **fertig** 28.12.; ändert 3 von 300 Zufallspartien mit einem Menschen | kern | klein | Test aus dem Befund (10 Dolche: 1.728 gegen 1.722 Gulden) wird gleich |
| 0.3 | **Messen** | zum Teil erledigt: Spielstand 1 bis 1,6 MB, Laden des Stands 0,2 bis 0,4 s, Prüfsumme 9 bis 17 ms (Gleichheitsprüfung). Es fehlen: gepackte Größe, Dauer je Spielminute, Werte nach 10 und 20 Jahren | kern | klein | Zahlen in WIRTSCHAFTSMODELL mit `main`-Commit |
| 0.4 | **Reihenfolgen durchsehen** (`Dictionary`/`HashSet`) | **erledigt** mit PR #700; der Punkt in `docs/bereiche/kern.md:39` kann weg. Später dazugekommene Felder: Teil 5 | – | – | – |
| 0.5 | **Kennung der Spielfassung** im Programm (Commit beim Export eingebaut, im Hauptmenü sichtbar) | offen, im Export und in den Projektdateien nichts gefunden | infra, oberflaeche | klein | Export unter Linux und Windows zeigt dieselbe Kennung. Hilft auch bei Fehlermeldungen |
| 0.6 | **Spielende gehört in den Kern.** Die Oberfläche beendet die Partie bei Bankrott oder Aussterben des eigenen Hauses (`scripts/Hauptszene.cs:1359`, `:1365`) | **Kernteil fertig** 28.12. (`Simulation.EndetOhneMenschen`); die Hauptszene schaltet die Regel nur noch ein. Was ein ausgeschiedener Spieler sieht: 3.3 | kern, oberflaeche | klein | Test: Haus A bankrott, die Partie läuft für Haus B weiter; Einzelspiel endet wie bisher; Befehlsprotokoll ohne Lücke |
| 0.7 | **Doppelte Hausnamen ablehnen** (`Core/Wirtschaft/Stadtwirtschaft.cs:524`) | **fertig** 28.12. | kern | klein | Test: zweites Konto mit gleichem Namen wird abgelehnt |
| 0.8 | **Öffentliche Zustandsänderer schließen** (Nr. 16, z. B. `Betrieb.KarrenKaufen`, `Core/Wirtschaft/Betrieb.cs:801`) | **fertig** 28.12.; `KarteSetzen` und `KontoEroeffnen` bleiben für `tools/Kartenbau` öffentlich | kern | klein | Build und Tests grün |

### Stufe 1: zwei Spieler im Heimnetz

| Nr. | Schritt | Bereich | Hängt ab von | Größe | Prüfung |
|---|---|---|---|---|---|
| 1.1 | **Fertig 28.12.: Partie mit mehreren Menschen aufstellen**: gemeinsamer Teil (Karte, Rivalen, Startwert) und eine Liste von Spielerhäusern. Namen, Wappen und Berufe eindeutig; eigener Wurf der Charakterzüge je Platz. Das Würfeln nimmt schon mehrere Menschen an | kern | 0.7 | mittel | Eine Partie mit einem Menschen bleibt Prüfsumme für Prüfsumme gleich; Partien mit 2 und 8 Menschen lassen sich aufstellen |
| 1.2 | **Fertig 28.12.: Spielstand kennt mehrere Menschen**: Liste „Konto, Spielername, Spielerkennung“; das Spielerkonto bleibt daneben als Haus an dem Rechner, der gespeichert hat. Für alte Stände ist kein Umbau nötig (Nutzer) | kern | 1.1 | klein | Speichern und Laden mit 2 Menschen |
| 1.3 | **Züge im Kern**: Paket „Nummer, Befehle, Spielminuten“, Sammler beim Gastgeber, Abspieler bei allen, Schnittstelle „Leitung“ ohne Godot. Der Befehlsbote schickt weg, statt sofort auszuführen. **Feste Liste Platz → Haus**, der Gastgeber prüft jeden Befehl dagegen; Entwicklerbefehle und Vorspulen gesperrt | kern | 0.1 | mittel | siehe 1.4; ein Befehl für ein fremdes Haus wird verworfen; Einzelspiel unverändert |
| 1.4 | **Prüfstand in einem Prozess**: zwei bis acht Partien an einer künstlichen Leitung mit Verzögerung. Gleichheitstest um eine ganze Partie mit 2 Menschen und 3 Rivalen erweitern. Vorhanden: Würfeln mit mehreren Menschen im Gleichheitstest (`tests/Reichsgilde.Core.Tests/GleichheitTests.cs:33–34`) und der Dauertest mit `--menschen=` | kern | 1.1, 1.3 | mittel | 10 Jahre, gleiche Prüfsummen auf allen Seiten; Gegenprobe: ein ausgelassener Befehl fällt auf; CI Linux gegen Windows |
| 1.5 | **Verbindung über ENet**: eröffnen, beitreten per Adresse, Fassung vergleichen, Startstand übertragen, Abbruch melden. Über Startoptionen, noch ohne Fenster | oberflaeche (Netz*.cs), kern | 0.5, 1.2, 1.3 | mittel | Zwei Programme auf einem PC spielen 5 Jahre ohne Bild, gleiche Prüfsummen |
| 1.6 | **Spielszene hört auf die Züge**: Zeit kommt vom Gastgeber, Karren und Sonne laufen weich weiter; kein Fenster hält mehr selbst an; einfacher Pausenknopf für beide; es gilt das langsamere Wunschtempo (Teil 10) | oberflaeche | 1.5, MP-2 | mittel | Klicktest mit zwei Fenstern: Menü bei A, bei B läuft es weiter; Pause bei B hält A an |
| 1.7 | **Einfache Lobby**: Name, Haus, Wappen, Beruf, „Bereit“, Start | oberflaeche | 1.1, 1.5 | mittel | Zwei Menschen können nicht denselben Beruf oder Namen nehmen |
| 1.8 | **Gemeinsam würfeln und setzen**: Nur der Gastgeber schickt `RivalSetzen` und `StartplatzVerfallen` und zählt die Fristen; die Zeit beginnt, wenn alle stehen **und** jeder Rechner die Bürgerhäuser gebaut hat (Teil 5) | kern, oberflaeche | 1.6 | mittel | Prüfstand: genau ein Rivalenhaus je Schritt; ein stummer Spieler wird nach der Frist gelost |
| 1.9 | **Abnahme**: Prüfsumme zu jedem Jahreswechsel, bei Abweichung Halt mit Meldung. Probespiel an zwei echten Rechnern, einer Windows | integration, Nutzer | alle | klein | 5 Spieljahre ohne Abweichung. **Erster spielbarer Stand** |

### Stufe 2: hält auch im Alltag

| Nr. | Schritt | Bereich | Hängt ab von | Größe | Prüfung |
|---|---|---|---|---|---|
| 2.1 | Unbegrenzte Pause für jeden, einfaches Tempo bei eiligen Fragen (Teil 10) | kern, oberflaeche | Stufe 1, MP-1, MP-3 | mittel | Test der Regeln ohne Oberfläche; Klicktest |
| 2.2 | Gemeinsames Jahresende | kern, oberflaeche | 2.1, MP-2 | klein | Einer schließt nicht: 60 Sekunden, nachdem der erste alles durchgeklickt hat, geht es weiter; vorher steht die Zeit |
| 2.3 | „Wartet auf …“: langsame und stumme Rechner | kern, oberflaeche | Stufe 1 | klein | Ein künstlich gebremstes Programm hält alle an und holt auf |
| 2.4 | KI übernimmt ein Haus und gibt es zurück | kern, spiel-ki | MP-9 | mittel | Übergabe mitten im Würfeln, im Setzen, bei offener Frage und Karrenfahrt; danach gleiche Prüfsummen |
| 2.5 | Neu abgleichen und Wiedereinstieg über Spielstand | kern, oberflaeche | 0.2, 0.3, 2.4 | groß | Verbindung im Prüfstand 20-mal trennen und wiederherstellen; danach 5 Jahre gleich |
| 2.6 | Partie an einem anderen Abend fortsetzen, auch mit anderem Gastgeber | oberflaeche, kern | 1.2, 2.4, MP-11 | mittel | Stand von A bei B eröffnen, jeder bekommt sein Haus |

### Stufe 3: bis acht Spieler, Regeln gegeneinander (nach den Inhalten)

Jede neue Säule des Spiels ändert wieder, was geheim und was gerecht ist. Vorher wäre die Arbeit doppelt.

| Nr. | Schritt | Bereich | Hängt ab von | Größe | Prüfung |
|---|---|---|---|---|---|
| 3.1 | Lauf mit 3 bis 8 Menschen | kern, infra | Stufe 2 | klein | Prüfstand 8 Partien; Probespiel mit mindestens 3 Rechnern |
| 3.2 | Geheimes bleibt geheim: alle Tafeln und Meldungen durchsehen | oberflaeche, kern | MP-6 | mittel | Test: Abfragen mit Betrachter; Klicktest aus Sicht des zweiten Hauses |
| 3.3 | Ausscheiden, Zuschauen, Endstand | oberflaeche, kern | 0.6, MP-4, MP-5 | mittel | Bankrott eines von drei Spielern; Schlusstafel auf allen Rechnern gleich |
| 3.4 | Harte Taten gegeneinander probespielen, Auffälliges als eigene Frage | Nutzer, kern | MP-7 | klein | Probespiel; keine Regeländerung ohne Entscheidung |
| 3.5 | Partien im Heimnetz finden, Chat. **Beides Ideen, nicht verlangt**; nur bauen, wenn der Nutzer es nach dem Probespiel will | oberflaeche | Stufe 2 | klein | zwei Rechner |
| 3.6 | Gerechtigkeit messen: mehrere geführte Häuser statt nur eines | kern | fertige Inhalte | mittel | `messen` mit `main`-Commit |

### Stufe 4: Steam (zuletzt)

| Nr. | Schritt | Bereich | Hängt ab von | Größe | Prüfung |
|---|---|---|---|---|---|
| 4.1 | Probe: Steam starten, zwei Konten, Bytes hin und her | infra, oberflaeche | MP-12 | klein | Windows und Linux, exportiertes Spiel |
| 4.2 | Steam als zweite „Leitung“, Lobby, Einladung aus der Freundesliste | oberflaeche | 4.1, Stufe 3 | mittel | dieselben Prüfungen wie 1.5, übers Internet |
| 4.3 | Betaprobe mit Freunden über mehrere Abende | Nutzer | 4.2 | klein | keine Abweichung in 20 Spieljahren |

---

## 4 Gleichheitsprüfung: Was ist behoben?

Der Zweig `kern/mehrspieler-gleichheit-cloud` ist mit PR #700 auf `main`. Stand je Punkt am heutigen Code nachgelesen, nicht neu getestet.

**Die sechs hohen Punkte: einer behoben, fünf offen**

| Nr. | Punkt | Stand auf `main` | Stelle heute | Schritt |
|---|---|---|---|---|
| 1 | Bankrott eines Menschen beendet nur seine Partie | **offen** | `scripts/Hauptszene.cs:1359`, `:1365`; `Core/Simulation.cs:280` | 0.6 |
| 2 | In der eigenen Pause wirken Befehle sofort | **offen** | `Core/Mehrspieler/Befehlsbote.cs:68`, `:85`; `scripts/Hauptszene.cs:434`, `:1310`, `:1656` | 1.3, 1.6 |
| 3 | Jeder Rechner hat seine eigene Uhr | **offen** | `scripts/Hauptszene.cs:1449`; `Core/Zeit/Taktgeber.cs:121–141` | 1.3, 1.6 |
| 4 | Ein Befehl vom Netz darf für jedes Haus handeln | **offen** | `Core/Mehrspieler/Befehlsbote.cs:156–166` | 1.3 |
| 5 | Partie und Spielstand kennen genau einen Menschen | überholt: **behoben** 28.12. (1.1, 1.2); Stand 27.12.: offen | `Core/Partie/Partieaufbau.cs:51`, `:129`; `Core/Speichern/Speicherstand.cs:45` | 1.1, 1.2 |
| 6 | Ein Fehler in einer Tafel bricht die Minute ab | **behoben** (PR #700) | `Core/Mehrspieler/Zuhoererfehler.cs:22`; `scripts/Hauptszene.Stoerung.cs:21–27` | – |

**Die übrigen Punkte**

| Nr. | Schwere | Punkt | Stand |
|---|---|---|---|
| 7 | mittel | Entwicklerschalter je Rechner (`scripts/Hauptszene.Entwickler.cs:16`) | offen, 1.3 |
| 8 | mittel | Einwohnerzahl nach Befehl und Laden | offen, 0.2 |
| 9 | mittel | doppelte Hausnamen | offen, 0.7 |
| 10 | mittel | Karren nach Listenstelle | **für die Fenster behoben** seit PR #728: feste Kennung, alle Karrenbefehle der Oberfläche nennen sie (Teil 5). Ohne Kennung gilt weiter die Stelle, so bei der KI, die ohne Wartezeit befiehlt |
| 11–14 | mittel, niedrig | Kassenbuch, Ende am Jahreswechsel, Textvergleiche, Kopie des Befehls | **behoben** (PR #700) |
| 15 | niedrig | gleicher Tick: kleinere Hausnummer gewinnt (`Befehlsbote.cs:269`) | offen; mit Zügen gilt stattdessen die Reihenfolge des Gastgebers |
| 16 | niedrig | öffentliche Zustandsänderer | offen, 0.8 |
| 17 | niedrig | Klicktest-Optionen und Vorspulen | offen, 1.3 |
| 18 | niedrig | Zufall und Wetter auf anderer .NET-Fassung oder Mac | offen, erst vor einer Mac-Fassung |

**Die Liste „Was vor dem Netzwerk fertig sein muss“:** Von den acht Punkten ist keiner ganz fertig. Teilweise da sind Punkt 3 (Würfeln und Reihenfolge für mehrere Menschen) und Punkt 8 (die Prüfsumme gibt es, der Vergleich im Lauf fehlt). Punkt 7 (gleiche Fassung prüfen) braucht 0.5.

---

## 5 Neu seit dem 23.12.

Durchgesehen: alle Änderungen am Kern zwischen a94f23d1 und 50679f23, in der Oberfläche die Stellen, die Zeit, Spieler oder Befehle berühren **[belegt, nur gelesen]**. Die Gleichheitsprüfung selbst kennt das Würfeln und das Umbenennen beim Ausbau noch nicht; beide kamen getrennt auf `main`.

### Nimmt genau einen Menschen an

| Neu | Stelle | Problem zu mehreren | Was zu tun ist |
|---|---|---|---|
| **Rivalen setzen** | `scripts/Hauptszene.Wuerfeln.cs:221–224`; Annahme `Core/Partie/Startreihenfolge.cs:370–374` | Jede Oberfläche schickt `RivalSetzen` nach ihrer eigenen Uhr, und der Kern nimmt es von jedem Menschen. Zwei Rechner setzen also doppelt so schnell. Kein Auseinanderlaufen, aber das Tempo stimmt nicht | nur der Gastgeber schickt es (1.8) |
| **Zu lange gewartet** | `Core/Partie/Startreihenfolge.cs:351–364`, `:375` | Jeder Mensch darf jeden anderen für „verfallen“ erklären, der Kern kennt die Frist nicht. Die Oberfläche zählt sie noch gar nicht (`docs/bereiche/oberflaeche.md:77`) | nur der Gastgeber, er zählt die Frist (1.8) |
| **„Weiter“ nach dem Würfeln** | `scripts/Hauptszene.Wuerfeln.cs:50–51`, `:221` | Wer die Ergebnisse noch liest, darf nicht setzen, und auf seinem Rechner ruhen die Rivalen | Frist läuft trotzdem; Rivalen hängen am Gastgeber (1.8) |
| **Einzug der Bürger** | `scripts/Hauptszene.Einzug.cs:15`, `:36`, `:129–137` | Nach dem letzten Haus baut jeder Rechner bis zu 25 Sekunden lang die Stadt. Angehalten wird nur im Einzelspiel; der Kommentar nimmt an, im Mehrspieler gebe es keine Platzwahl | „fertig“ melden, der Gastgeber wartet auf alle (1.8) |
| **Pause rund um das Würfeln** | `scripts/Wuerfeltafel.cs:35–49` | nimmt die Pause direkt weg, nur auf dem eigenen Rechner | entfällt mit dem Takt des Gastgebers (1.6) |
| **Fehler im Kern** | `scripts/Hauptszene.Stoerung.cs:41–47` | hält nur diesen einen Rechner an, die anderen liefen weiter | dem Gastgeber melden, Halt für alle (1.6) |
| **Aufbau mit Würfeln** | `Core/Partie/Partieaufbau.cs:208`, `:252` | Die Reihenfolge nimmt mehrere Menschen, der Aufbau trägt nur einen ein. Mehrere gibt es bisher nur in Tests (`Startreihenfolge.cs:223`) | 1.1 |

### Karren, Brand, Geistlicher, Rivalen: kein neuer Ein-Spieler-Fehler

| Neu | Ergebnis |
|---|---|
| **Karren: feste Kennung** (PR #728, `Core/Wirtschaft/Stadtwirtschaft.Karrenkennung.cs:27–67`) | hilft dem Mehrspieler: Ein Befehl trifft genau diesen Karren oder wird abgelehnt. Die Kennung steht im Spielstand und zählt nur hoch |
| **Karren: bestätigter Preis** (`Stadtwirtschaft.Karrenkennung.cs:72–82`, `scripts/Rueckfragefenster.cs:316`, `:386`) | rechnet überall gleich. Aber: Zwischen Klick und Wirkung kann der Preis fallen, dann geschieht nichts. Bei achtfachem Tempo sind 0,2 Sekunden rund 2 Spielminuten; Ablehnungen könnten sich häufen **[geschätzt]**. In 1.6 ausprobieren; falls es stört, als Frage an den Nutzer |
| **Karren am Markt** (Parken, Warteschlange, Ausweichen, Wenden) | nur Bild. Die Rechner können Wagen kurz an verschiedenen Stellen zeigen, die Partie bleibt gleich. Im Kern kam dafür kein von außen änderbarer Zustand dazu |
| **Karren selbst fahren** (`Core/Partie/Partieeinstellungen.cs:99`) | gilt für die ganze Partie, also für alle Menschen gleich. Gehört in die Lobby zu den Einstellungen der Partie |
| **Würfe und Lose** (`Startreihenfolge.cs:181–188`, `:279`) | hängen nur an Startwert, Haus und Runde. Wer zuerst klickt, ändert nichts. Die Wege rechnen mit `DetMathe` und ganzen Gewichten (`:315–320`) |
| **Befehle ohne Zeit** (`Core/Mehrspieler/Befehlsbote.cs:185–193`) | Beim Würfeln vergeht keine Spielminute. Ein Zug mit 0 Spielminuten muss darum trotzdem einmal `Tick` aufrufen, bei allen im selben Zug. Mit zwei Menschen getestet (`StartreihenfolgeBoteTests.cs:140`, `:177`) |
| **Kopie der Partie im Hintergrund** (`scripts/Hauptszene.Wuerfeln.cs:110–119`, `Startprobe.cs`) | rechnet auf eigenem Spielstand in einem zweiten Faden. Gemeinsamer veränderlicher Zustand im Kern nicht gefunden |
| **Brand** (`Core/Gefahren/Blitzwesen.cs`) | Änderungen machen das Laden gleicher: Auf verkaufte Betriebe springt nichts mehr, der Besitzer folgt der Regel wie nach dem Laden. Flammen, Löschkette und Glocke sind Bild und Ton |
| **Geistlicher im Dom** (`scripts/Stadtansicht.Domgeistlicher.cs:36–54`, `Domgeistlicher.cs:69`) | nur Bild. Er folgt dem Amtsinhaber gleich welchen Hauses, sonst dem Startwert, und verbraucht keinen Zufall des Kerns |
| **Umbenennen beim Ausbau** (`Core/Wirtschaft/Stadtwirtschaft.Betriebsnamen.cs`) | Ein Befehl mit dem alten Namen trifft den richtigen Betrieb (`Stadtwirtschaft.Betriebsnamen.cs:104–122`), das hilft bei Wartezeit. Einträge werden dabei entfernt und neu eingefügt (`Stadtwirtschaft.Betriebsnamen.cs:125–130`); die betroffenen Verzeichnisse sind sortiert, werden sortiert gespeichert oder nur nach Namen gefragt. Kein Fall gefunden |
| **Türvorsorge und Startplatz der Rivalen** (Datenversion 115, 116) | rechnen im Kern mit eigenen Losen, je Rivale; kein Bezug auf „den Spieler“. Für die spätere Übergabe an die KI siehe Teil 8, „KI übernimmt ein Haus“ |

**Reiner Altbestand, weiter gültig:** `docs/bereiche/kern.md:127` nennt Handelsaufträge, deren erste Fehlermeldung an der Reihenfolge im Befehl hängt. Der Befehl kommt bei allen gleich an, darum läuft dort nichts auseinander.

---

## 6 Bestand im Code

Grundlage sind die Schritte M1 (PR #253) und M2 (PR #251) samt den dortigen Vorschlägen für M3 in `docs/bereiche/archiv/kern.md:535–566`. Dieser Plan baut darauf auf und weicht an einer Stelle ab (Teil 8, „Warum keine Verzögerung in Ticks“).

### Was schon mehrere Menschen trägt [belegt]

| Teil | Stand | Stelle |
|---|---|---|
| Mensch oder KI | Ein Haus ist ein Menschenhaus, wenn es nicht in `Rivalen` steht. Rat, Glaube, Entscheidungen und Karren fragen genau das | `Core/Entscheidungen/Entscheidungswesen.cs:171`, `Core/Politik/Stadtrat.cs:412`, `Core/Politik/Ratssitzung.cs:303`, `Core/Glaube/Glaubenswesen.cs:518`, `Stadtwirtschaft.Karrenfahrt.cs:23` |
| Würfeln und Setzen | je Haus Mensch oder Rivale, Runde schließt erst, wenn alle Menschen geworfen haben, Spielstand mitten darin | `Core/Partie/Startreihenfolge.cs:82`, `:203–220`, `:383` |
| Befehlsbote | Absender je Befehl (Kontonummer), feste Reihenfolge, Rückruf je Rechner, Annahme fremder Befehle, eigene Kopie | `Core/Mehrspieler/Befehlsbote.cs:105`, `:128`, `:156`, `:269` |
| Befehle | Reine Daten, als Text schreib- und lesbar, unbekannte Arten werden abgelehnt | `Core/Speichern/BefehlKonverter.cs:17`, `:34` |
| Gleiche Rechnung | Eigene Mathematik, ein gemeinsamer Zufall, Prüfsumme ohne Spielerkonto und Tempo | `Core/DetMathe.cs`, `Core/Zufallsquelle.cs`, `Core/Mehrspieler/Zustandspruefsumme.cs:24` |
| Fehler einer Tafel | stören die Rechnung nicht mehr | `Core/Mehrspieler/Zuhoererfehler.cs:22` |
| Wiedergabe | Anfangsstand plus Befehle ergibt wieder dieselbe Partie, auch mit Würfeln | `Core/Mehrspieler/Befehlsprotokoll.cs:30` |
| Gerechte Reihenfolge am Markt | Karren derselben Minute werden jede Minute neu gelost | `Core/Wirtschaft/Stadtwirtschaft.cs:723` |
| Stimmrunde | Stimmen vor der Sitzung, die Sitzung selbst wartet auf niemanden; Test mit zwei Menschen vorhanden | `Core/Politik/Stadtrat.cs:728`, `tests/Reichsgilde.Core.Tests/StimmrundeTests.cs:256` |
| Fragen an ein Haus | je Haus, mit Frist und Voreinstellung | `Core/Entscheidungen/Entscheidungswesen.cs:158`, `:373` |
| Berufe zuerst wählen | Abfrage „frei“ und „vergeben“ vorhanden | `Core/Partie/Startaufstellung.cs:82`, `:92` |
| Vertrauliche Meldungen | Kern kennzeichnet, Oberfläche verwirft fremde | `Core/Wirtschaft/Meldung.cs:92`, `scripts/Meldungsordnung.cs:219` |
| Platzwahl | je Konto geführt und gespeichert | `Core/Bauen/Bauwesen.Start.cs:42`, `:65` |

### Was noch von genau einem Menschen ausgeht [belegt]

Dazu kommen die neuen Stellen aus Teil 5.

| Teil | Problem | Stelle |
|---|---|---|
| Partieaufbau | `NeuePartie` beschreibt einen Menschen; `Erstellen` liefert ein Spielerkonto. Farben, KI-Los und Umland kennen einen Beruf, einen Namen, ein Wappen | `Core/Partie/Partieaufbau.cs:51`, `:129`, `:161–170`; `Startbelegung.cs:170`; `Startaufstellung.cs:114` |
| Platz je Partie | „höchstens KI“ rechnet die Häuser der Karte minus einen Spieler | `Core/Partie/Partiebesetzung.cs:136`, `:173–182` |
| Charakterzüge | hängen an Startwert, Volk und Wurf: Zwei Menschen mit gleichem Volk und gleichem Wurf bekämen dieselben Züge | `Core/Partie/Partiebesetzung.cs:191` |
| Hausnamen | Befehle nennen Häuser beim Namen, genommen wird das erste passende; das Eröffnen eines Kontos prüft Doppelungen nicht | `Core/Wirtschaft/Stadtwirtschaft.cs:524`, `:1066` |
| Spielstand | ein `Spielerkonto` | `Core/Speichern/Speicherstand.cs:45`, `Speicherung.cs:62`, `:118` |
| Laden | setzt immer die Pause | `Core/Speichern/Speicherung.cs:103` |
| Zeit | Jeder Rechner hat seinen eigenen Taktgeber aus Echtzeit und verwirft bei Rucklern Zeit | `Core/Zeit/Taktgeber.cs:121–141`, `scripts/Hauptszene.cs:1449` |
| Pause und Tempo | direkt gesetzt, kein Befehl; dazu Teststufen 16× und 32× | `scripts/Hauptszene.cs:1653–1667`, `Core/Zeit/Taktgeber.cs:35` |
| Spielmenü | hält immer an | `scripts/Hauptszene.cs:1310` |
| Jahresbericht und Sitzung | setzen die gewöhnliche Pause, gerade wenn die Verzögerung über 0 ist; selbst geöffnet immer | `scripts/Hauptszene.cs:434`, `:469`, `:526`, `Hauptszene.Ratssitzung.cs:73`, `:195` |
| Spielende | Bankrott oder Aussterben des eigenen Hauses beendet die Partie nur auf diesem Rechner | `scripts/Hauptszene.cs:1356–1366` |
| Siegbedingung | erkennt das Ende, nennt aber keinen Gewinner | `Core/Partie/Spielende.cs:18`, `Core/Simulation.cs:168–180` |
| KI anmelden | geht jederzeit; ein Haus wieder abzumelden geht nicht | `Core/Wirtschaft/Stadtwirtschaft.cs:669` |
| Entwicklersperre | setzt jeder Rechner nach seinem eigenen Haken; sie steht im Spielstand, also wären die Prüfsummen verschieden | `scripts/Hauptszene.Entwickler.cs:16`, `Core/Speichern/Speicherstand.cs:79` |
| Automatisches Speichern | feste Datei `automatisch.json`: Zwei Programme auf einem PC überschreiben sich | `scripts/Spielstaende.cs:56` |
| Gleichheitstest | ganze Partien mit 1 Mensch und 3 Rivalen; mehrere Menschen nur beim Würfeln | `tests/Reichsgilde.Core.Tests/GleichheitTests.cs:19`, `:33–34` |

### Wo Doku und Code voneinander abweichen

- `Core/Zeit/Zeithalt.cs:6` sagt, im Mehrspieler halte nichts an. Die Oberfläche setzt beim Jahresbericht und im Spielmenü trotzdem die gewöhnliche Pause.
- `docs/ARCHITEKTUR.md:27`, `docs/architektur/kern.md:75`, `docs/architektur/spiel-ki.md:7` und `Core/Simulation.cs:14` sprechen von einem Server, auf dem der Kern läuft. Entschieden ist Lockstep: Jeder Rechner rechnet selbst.
- `docs/bereiche/kern.md:40` führt den CI-Job „Gleichheit Linux/Windows“ als offene Frage, die CLAUDE.md schon als Pflichtprüfung. `:39` (Reihenfolgen) ist durch PR #700 überholt.
- `docs/bereiche/oberflaeche.md:51` und `scripts/Hauptszene.Startwahl.cs:12` sagen, die gemeinsame Regel zur Platzwahl fehle im Kern. Mit dem Würfeln gibt es sie.

---

## 7 Regeln ab jetzt für neue Funktionen

Sie ergänzen „Mehrspieler-Tauglichkeit“ in der CLAUDE.md. Die CLAUDE.md ändert infra auf Entscheidung des Nutzers.

1. **Nie „der Spieler“ im Kern.** Jede Regel gilt je Konto. Ob ein Haus von der KI geführt wird, sagt nur `Stadtwirtschaft.IstKiHaus` (`Core/Wirtschaft/Stadtwirtschaft.Karrenfahrt.cs:23`), nie „das erste Konto“.
2. **Die Oberfläche ändert nichts am Kern außer über Befehle** und beendet keine Partie.
3. **Kein neues Fenster hält die Zeit von sich aus an.** Anhalten nur über die Haltegründe (`Core/Zeit/Zeithalt.cs`). Jedes Fenster muss auch bei laufender Zeit stimmen: Der Betrieb darf währenddessen verkauft, die Person gestorben sein.
4. **Jede neue Frage an ein Haus hat Frist und Voreinstellung** und läuft über das Entscheidungswesen. Niemand wartet unbegrenzt auf einen Menschen.
5. **Das Ergebnis eines Befehls steht erst im Rückruf.** Nichts dahinter schreiben, was es schon braucht. `SofortAusfuehren` nur für Startoptionen und Klicktest.
6. **Geheimes ausdrücklich kennzeichnen**: Meldungen mit Haus und `vertraulich`, Abfragen mit Betrachter (Vorbild `Core/Dynastie/Familienbuch.Stammbaum.cs:150`).
7. **Neuer Zustand steht im Spielstand und hat eine feste Reihenfolge** (Liste oder sortiert). Was bewusst nicht gespeichert wird, hat zwischen zwei Spielminuten immer denselben Ruhewert.
8. **Neue Befehle prüfen alles selbst** (Besitz, Geld, Grenzen, ungültige Zahlen) und verlassen sich nie auf einen gesperrten Knopf.
9. **Neue Taten gegen andere Häuser** im Test auch einmal mit einem Menschen als Opfer.
10. **Was von einer Uhr abhängt oder für Rivalen handelt, schickt nur der Gastgeber** (Vorbild und Gegenbeispiel: `RivalSetzen`, Teil 5).
11. **Neue Einstellungen einsortieren**: gilt sie für die Partie (alle gleich, im Spielstand) oder nur für diesen Rechner (nie im Kern)?

---

## 8 Netz

### Aufbau

Drei Wege nach dem Skill `durchdenken`:

| Weg | Stärke | Schwäche | Größe |
|---|---|---|---|
| **A. Gastgeber sammelt und verteilt (empfohlen)** | eine Stelle legt Reihenfolge, Zeit und Pausen fest; einfach zu prüfen; passt zu Steam wie zum Heimnetz | hängt am Gastgeber | mittel |
| B. Alle mit allen | kein Weg über einen Dritten, etwas schneller | bei 8 Spielern 28 Verbindungen; alle müssen sich auf Reihenfolge und Zeit einigen; Verbindungsabbrüche sind schwer zu entscheiden | groß |
| C. Nur der Gastgeber rechnet, schickt Bilder des Zustands | keine Abweichung möglich, weniger Schummeln | widerspricht der Entscheidung Lockstep; der ganze Zustand müsste laufend übers Netz | groß |

Fehlerfall zu A: Der Gastgeber stürzt ab; Folge und Antwort stehen in MP-11. Zu B: Spieler 1 sieht Spieler 2 noch, Spieler 3 nicht mehr; wer hat recht? Zu C: Jede neue Funktion braucht eigene Übertragung.

### Der Zug

Ein **Zug** ist ein kleines Paket des Gastgebers, etwa alle 100 ms **[geschätzt]**:

```
Zug { Nummer, Steuerung[], Befehle[ (Konto, Nummer, Befehl) ], Spielminuten (0, 1, 2 …), Tempo, Pause/Grund }
```

Jeder Rechner, auch der Gastgeber, arbeitet Züge streng der Reihe nach ab: erst Steuerung (z. B. „KI übernimmt Haus 3“), dann die Befehle in der Reihenfolge des Pakets, dann die Spielminuten. Kein Rechner rechnet je über den letzten empfangenen Zug hinaus.

Ablauf eines Klicks:

1. Anna klickt „Karren kaufen“. Ihr Befehlsbote führt nichts aus, merkt sich den Rückruf und schickt den Befehl an den Gastgeber.
2. Der Gastgeber setzt das Konto selbst ein (aus der Verbindung, nicht aus dem Paket) und nimmt den Befehl in den nächsten Zug.
3. Alle erhalten den Zug und führen den Befehl aus. Bei Anna läuft der Rückruf, bei Ben nur die sichtbare Folge.

**In der Pause** schickt der Gastgeber Züge mit 0 Spielminuten. Befehle wirken also auch dann, ohne Sonderweg. **Beim Würfeln und Setzen** gilt dasselbe; der Kern hat dafür schon den Tick ohne Zeit (`Befehlsbote.cs:185`).

### Warum keine Verzögerung in Ticks

M2 schlug vor, Befehle mit etwa 2 Ticks Vorlauf einzureihen und in der Pause einen eigenen Pausen-Takt zu führen. **Dieser Plan weicht davon ab:** Eine Spielminute dauert bei einfachem Tempo 900 ÷ 1140 ≈ 0,79 Sekunden (`Core/Zeit/Taktgeber.cs:27`). Zwei Ticks wären rund 1,6 Sekunden zwischen Klick und Wirkung, bei 8× dagegen nur 0,2 Sekunden. Der Zug löst das vom Spieltempo:

- Befehle wirken **zwischen** zwei Spielminuten, sobald der Zug da ist. Genau das tut das Einzelspiel heute bei jedem Klick (`Befehlsbote.cs:25–28`), der Weg ist also erprobt.
- „Zu spät angekommen“ (`Befehlsbote.cs:162`) gibt es nicht mehr: Was zu spät kommt, steht im nächsten Zug.
- Pause und laufende Zeit sind derselbe Weg.
- Wartezeit im Heimnetz etwa 0,1 bis 0,2 Sekunden, übers Internet etwa 0,2 bis 0,4 **[geschätzt]**. Der Knopf reagiert sofort (gedrückt, Ton), nur die Wirkung kommt kurz danach. Zum Vergleich: Ein bekanntes Echtzeitspiel mit demselben Verfahren arbeitete mit Zügen von 200 ms und führte Befehle zwei Züge später aus [Q1].

Der Ziel-Tick bleibt im Kern für Protokoll und Tests; das Befehlsprotokoll bekommt die Zugnummer als zweiten Schlüssel hinter dem Tick, damit die Reihenfolge des Gastgebers beim Abspielen gilt.

### Zeit und weiche Bewegung

Nur der Gastgeber hat einen Taktgeber, der aus Echtzeit Spielminuten macht. Die anderen brauchen den angefangenen Bruchteil der Minute nur fürs Bild (`Taktgeber.AngebrocheneMinute`, `:115`): Ein örtlicher Zähler läuft im gemeldeten Tempo mit und bleibt vor der nächsten, noch nicht bestätigten Minute stehen. Ein Puffer von ein bis zwei Zügen glättet Schwankungen.

### Start, Laden, Wiedereinstieg: ein einziger Weg

Der Gastgeber stellt die Partie auf, **speichert sie und schickt den Spielstand an alle; alle laden ihn, auch der Gastgeber.** Vorteile:

- Neue Partie, Fortsetzen, Wiedereinstieg und Abgleich nach einer Abweichung benutzen denselben Code.
- Der Spielstand trägt Wirtschaftsdaten und Karte schon in sich (`Core/Speichern/Speicherstand.cs:52`, `:55`). Eine geänderte `wirtschaft.json` oder eigene Karte stört also nicht.
- Weil auch der Gastgeber lädt, stehen alle in demselben Zustand „frisch geladen“. Ein unentdeckter Unterschied zwischen geladen und weitergespielt (heute bekannt: Schritt 0.2) schadet dann nicht.

Preis: Beim Wiedereinstieg sehen zunächst **alle** kurz den Ladebildschirm. Ist 0.2 behoben und durch Tests gedeckt, kann später nur der Zurückkehrende laden. Übertragen wird gepackt und in Stücken mit Prüfsumme. Der Stand hat 1 bis 1,6 MB und lädt im Kern in 0,2 bis 0,4 s (Gleichheitsprüfung); dazu kommt der Neuaufbau der Stadt im Bild, der hier nicht gemessen ist.

Wiedereinstieg im Einzelnen: Zeit steht → Gastgeber speichert zwischen zwei Zügen → Stand übertragen → alle laden → jeder meldet seine Prüfsumme → „Haus zurück an Ben“ als Steuerung → weiter.

### Prüfsummen

- Heute: SHA-256 über den gesamten Spielstand als JSON samt Karte und Daten (`Zustandspruefsumme.cs:24`). Gemessen: 9 ms (Greybox, vier Häuser) bis 17 ms (Köln, acht Häuser), ohne Daten und Karte 4 bis 7 ms (Gleichheitsprüfung).
- Stufe 1: zu jedem Jahreswechsel und beim Start. Stufe 2: etwa je Spielstunde, wie die Gleichheitsprüfung vorschlägt; ohne Karte und Daten, die sich kaum ändern, falls es im Bild stört.
- Verglichen wird immer für dieselbe Zugnummer; der Gastgeber vergleicht.
- **Bei Abweichung:** Zeit steht → Meldung „Die Partien sind auseinandergelaufen, es wird neu abgeglichen“ → beide Stände und das Befehlsprotokoll seit dem letzten gleichen Stand auf die Platte → alle laden den Stand des Gastgebers → weiter. Geschieht es binnen eines Spieljahres ein zweites Mal, wird nur noch gespeichert und beendet. In Stufe 1 gibt es nur Halt und Meldung.
- Der Gastgeber gilt als richtig, auch wenn der Fehler bei ihm liegt. Es zählt, dass alle dasselbe sehen.

### Langsame Rechner

Jeder meldet den zuletzt abgearbeiteten Zug. Hängt jemand mehr als etwa 3 Sekunden zurück **[geschätzt]**, schickt der Gastgeber Züge mit 0 Spielminuten und alle sehen „wartet auf Ben“. Der Langsame holt je Bild höchstens eine feste Zahl Minuten nach (heute 240, `Taktgeber.cs:44`) und verwirft nichts. Idee, nicht verlangt: Passiert das ständig, senkt der Gastgeber das gemeinsame Tempo um eine Stufe und sagt es.

### Verbindungsabbruch

| Fall | Folge |
|---|---|
| Mitspieler einige Sekunden stumm | Zeit steht, „wartet auf Ben“ |
| länger als die Frist aus MP-9 | KI übernimmt, Zeit läuft |
| Mitspieler verlässt die Partie bewusst | KI übernimmt sofort |
| Gastgeber weg | alle anderen speichern ihren Stand und sehen eine Meldung (MP-11) |
| Abbruch in der Lobby | Platz wird frei |
| Abbruch beim Würfeln oder Setzen | wie „zu lange gewartet“: Das Haus kommt ans Ende, sein Platz wird gelost (`StartplatzVerfallen`); die KI führt es, sobald alle stehen |

### KI übernimmt ein Haus

Heute kann `KiAnmelden` jedes Konto jederzeit übernehmen; die KI trifft dabei sofort erste Entscheidungen (`Stadtwirtschaft.cs:669–679`). Offene Fragen des Hauses fallen beim nächsten Abgleich weg (`Entscheidungswesen.cs:395`), Karren fahren automatisch (`Stadtwirtschaft.Karrenfahrt.cs:26`). Zu bauen und zu prüfen:

- Übergabe und Rückgabe als **Steuerung im Zug**, damit sie überall im selben Augenblick geschieht; nur der Gastgeber darf sie auslösen.
- Abmelden der KI fehlt ganz.
- Manche Lose hängen an der Stelle des Hauses in der Liste der Rivalen (`Core/Ki/KiRivale.Tuervorsorge.cs:27`, `KiRivale.Vorrat.cs:42`). Wird ein Haus wieder abgemeldet, rücken die anderen nach und würfeln anders. Auf allen Rechnern gleich, aber besser an der Kontonummer festmachen.
- Haus mitten im Würfeln oder Setzen: Es hat noch keine Werkstatt. Erst losen (`StartplatzVerfallen`), dann übergeben; die KI darf vorher nicht angemeldet sein.
- Selbst gelenkte Karren, die am Markt oder Hafen stehen, müssen weiterfahren.
- Laufende Forderungen: Die KI muss Erpressung und Lösegeld weiter beantworten.
- Profil: „Ausgewogen“, ohne neue Verbrechen im Namen des Abwesenden? Das wäre eine Zusatzregel; ohne Entscheidung gilt das gewöhnliche Profil.

### Unterschiedliche Spielfassungen

Beim Beitreten werden verglichen: Fassung des Protokolls, Commit-Kennung des Programms (0.5), Spielstandformat und Datenversion. Passt etwas nicht, gibt es eine Absage mit beiden Kennungen („Anna spielt mit 3f2a…, du mit 91bc…“). Kein Versuch, verschiedene Fassungen zu verbinden: Schon eine geänderte Formel ließe die Partien auseinanderlaufen. Windows und Linux dürfen gemischt werden, geprüft ist das heute für die CI-Rechner (x64).

Der Zufall benutzt den .NET-Generator mit Startwert (`Zufallsquelle.cs:28`). Über verschiedene .NET-Fassungen ist dieselbe Zahlenfolge laut Microsoft nicht zugesichert (die Warnung ist für .NET Framework geschrieben) [Q2]. Weil alle dieselbe Fassung mit eingebauter Laufzeit haben, stört das nicht. Beim Umstieg auf ein neues .NET den Gleichheitstest vergleichen.

---

## 9 Technik im Vergleich

Abgerufen am 23.12.2026, am 27.12. nicht erneut geprüft. **Einschränkung:** Direktes Öffnen der Seiten von Godot und Steam war am 23.12. gesperrt. Die Angaben stammen aus Auszügen der Websuche zu diesen Seiten und sind vor Stufe 4 an der Quelle zu prüfen.

| | **ENet in Godot** | Eigene Schicht über .NET-Sockets | **Steamworks.NET** | Facepunch.Steamworks | GodotSteam |
|---|---|---|---|---|---|
| Wofür | Heimnetz, direkte Adresse | Heimnetz, direkte Adresse | Steam | Steam | Steam |
| Lizenz | Teil von Godot (MIT) [unbelegt, nicht nachgesehen] | keine fremde | MIT [Q3] | MIT [Q4] | MIT, C#-Anbindung ebenfalls MIT [Q5] |
| Pflege | mit Godot | wir selbst | Fassung für Steam-SDK 1.65 als neueste Veröffentlichung geführt (2025.165.0) [Q3] | letzte sichtbare Änderung 18.05.2026; Paket auf NuGet 2.3.3 [Q4] | Erweiterung aktiv; C#-Anbindung ein eigenes Projekt in offener Beta, genannt für GodotSteam 4.6.1 [Q5] |
| Eignung für Godot 4 mit C# | eingebaut, nichts mitzuliefern | gut, sogar ohne Godot prüfbar | gewöhnliche C#-Bibliothek, eigenes Paket für Programme ohne Unity [Q3]; native Steam-Dateien je System mitliefern | ebenso; bequemere Bedienung | für GDScript gemacht; C# über einen zusätzlichen Umweg |
| Stärke | zuverlässig und geordnet, erkennt Abbrüche | volle Kontrolle | nah an Valves Anleitung | wenig Code | Steam-Verbindung passt direkt in Godots Netz |
| Schwäche | nur UDP; übers Internet Portfreigabe am Router nötig [Q6] | Verbindungsabbau, Zeitgrenzen und Stückelung selbst bauen | etwas sperrig | Paket hinkt dem Code hinterher | zwei fremde Schichten übereinander |
| Kosten | keine | keine | siehe unten | siehe unten | siehe unten |

**Kosten Steam:** 100 US-Dollar je neuem Spiel, nicht erstattbar, aber verrechenbar ab 1.000 US-Dollar bereinigtem Umsatz [Q7]. Valves Vermittlungsnetz verbirgt die Adressen und erspart die Portfreigabe; es setzt Steam-Partnerschaft und das Steamworks-SDK voraus [Q8]. Ob es kostenlos ist: in Valves Unterlagen nicht gefunden, nur in einem Forumsbeitrag behauptet **[unbelegt]**. Vor dem Kauf lässt sich mit Valves Beispielspiel (Nummer 480) probieren; wie zuverlässig Lobbys dort sind, ist widersprüchlich berichtet [Q9].

**Empfehlung:** Heimnetz mit **ENet aus Godot**, Steam mit **Steamworks.NET**. Beides hinter einer schmalen eigenen Schnittstelle „Leitung“ im Kern, die nur Bytes kennt:

```
Senden(Teilnehmer, Bytes) · Abholen() → (Teilnehmer, Bytes)* · Verbunden / Getrennt(Teilnehmer, Grund)
```

Alles darüber (Züge, Lobby, Prüfsummen, Übertragung des Spielstands) weiß nicht, welche Leitung darunter liegt. Godots höhere Funktionen (automatischer Abgleich von Szenen, Fernaufrufe) werden nicht gebraucht, denn der Zustand kommt nie übers Netz.

Eigene Sockets sind die Rückfalllösung, falls ENet im Test Ärger macht. Steamworks.NET vor Facepunch, weil es Valves Anleitung eins zu eins folgt; das hilft beim Nachschlagen. Entschieden werden muss das erst bei 4.1.

---

## 10 Spielregeln zu mehreren

| Thema | Heute [belegt] | Vorschlag zu mehreren |
|---|---|---|
| Pause bei Fenstern | Spielmenü, Entscheidungsbrief (nur Einzelspiel), Jahresbericht halten an (`Hauptszene.cs:1310`, `:434`; `Hauptszene.Entscheidungsbrief.cs:112`) | Kein Fenster hält an. Das Spielmenü zeigt „die Zeit läuft weiter“ und den Pausenknopf |
| Pause | Leertaste, unbegrenzt | Jeder darf, unbegrenzt (MP-1) |
| Tempo | jeder stellt frei | Jeder stellt sein **Wunschtempo**; es gilt das langsamste aller Wünsche. Das ist genau „schneller nur, wenn alle zustimmen“, ohne Abstimmungsfenster. KI-geführte Häuser zählen nicht mit. Teststufen 16× und 32× sind gesperrt |
| Ratssitzung | Stimmen in den letzten 2 Spielstunden, Ergebnis fertig vor der Szene (`Stadtrat.cs:728–746`) | Regel bleibt. Die Szene ist Wiedergabe, jeder darf sie überspringen. Zeit: MP-2, MP-3 |
| Vorschau im Rat | Prognose zählt gesetzte Stimmen aller Häuser mit (`scripts/RatAnzeige.cs:155`, `Ratssitzung.cs:425–441`) | Stimmen anderer Menschen als „offen“ führen, MP-6 |
| Gericht | Anklage mit Beweisen, öffentlich, Urteil am Jahresende (`Core/Justiz/Stadtgericht.cs:385`) | Unverändert. Ist der Angeklagte ein Mensch, erfährt er sofort von der Anklage |
| Jahresbericht | hält an | MP-2 |
| Entscheidungsbriefe | 120 Spielminuten für Krankheit, Erbe, Geheimnis, Mahnung (`wirtschaft.json`, Abschnitt `entscheidungen`); Erpressung, Schutzgeld und Lösegeld bis Ende des Folgejahres | Fristen bleiben, MP-3 regelt das Tempo |
| Tod des Oberhaupts | Erbe übernimmt; ohne Erben erlischt das Haus | gleich; Aussterben: MP-4 |
| Spielende | siehe Teil 6 | im Kern, mit Endstand für alle, MP-4, MP-5 |
| Sabotage, Überfall, Brand | Ziel darf jedes aktive Haus sein (`Core/Gauner/Unterwelt.cs:349`) | MP-7. Der Auftraggeber bleibt geheim, bis Zeugen oder Spitzel ihn verraten |
| Entführung | Lösegeld frei wählbar (`Core/Gauner/Diebeswesen.cs:593–603`), Opfer kann zahlen oder nicht | MP-7. Zu beobachten: unbezahlbare Summen |
| Geld verschieben | Erpressung und Lösegeld übertragen Gulden (`Unterwelt.cs:463`) | Absprachen unter Freunden werden hingenommen |
| Heirat | nur Oberhaupt mit Kandidaten der Stadt; mehrere Häuser dürfen um dieselbe Person werben (`Core/Dynastie/Familienbuch.cs:307`, `:552`) | gleich, wer zuerst heiratet, gewinnt. Zwischen Häusern: MP-8 |
| Startplatz | alle würfeln zugleich, dann setzt einer nach dem anderen (`Core/Partie/Startreihenfolge.cs`); die Zeit steht dabei im Kern (`Core/Simulation.cs:125`) | gleich (entschieden). Fristen zählt der Gastgeber, Schritt 1.8 |
| Gleichzeitige Käufe | Der erste Befehl gewinnt, der zweite wird mit Grund abgelehnt | gleich; Reihenfolge = Ankunft beim Gastgeber. Der Gastgeber hat dabei einen kleinen Vorteil von Bruchteilen einer Sekunde, das wird hingenommen |
| Eigene Meldungen | Haushofmeister sagt nur Eigenes an (`scripts/KlangAnsagenErkennung.cs:9`) | gleich |

---

## 11 Oberfläche: Ablauf und Inhalt

Kein Aussehen; Entwürfe im Stil „Zunftlade“ folgen gesondert.

**Hauptmenü:** neuer Punkt „Mehrspieler“ → „Partie eröffnen“, „Partie beitreten“, „Gespeicherte Partie fortsetzen“.

**Eröffnen:** Karte, Zahl und Stärke der Rivalen, Schwierigkeit, Länge der Partie, Rundendauer, Härte der Zeit, Karren selbst fahren. Danach die Lobby mit eigener Adresse zum Weitergeben.

**Beitreten:** Adresse eingeben (später Steam-Freunde; Liste im Heimnetz nur als Idee, 3.5). Mögliche Absagen: nicht erreichbar, Partie voll, andere Spielfassung, Partie läuft schon.

**Lobby**

| Inhalt | Wer |
|---|---|
| Liste der Plätze: Spielername, Haus, Wappen, Volk, Beruf, bereit oder nicht, Verbindung; dahinter KI-Plätze | alle sehen |
| eigenes Haus bearbeiten, „Bereit“ | jeder für sich |
| Einstellungen der Partie | Gastgeber ändert, alle sehen; eine Änderung nimmt allen das „Bereit“ |
| Start | Gastgeber, sobald alle bereit sind |
| Mitspieler entfernen (Idee, nicht verlangt) | Gastgeber |

**Ablauf danach:** Ladebildschirm mit Stand je Spieler → Würfeln am Tisch → reihum setzen → Bürger ziehen ein, bis alle Rechner fertig sind → Zeit läuft.

**Im Spiel**

- **Spielerliste:** Name, Haus, Verbindung, Wunschtempo, „KI führt das Haus“, „schaut zu“.
- **Zeitleiste:** gemeinsames Tempo und eigener Wunsch getrennt; bei Pause: wer.
- **„Wartet auf …“:** Name und Grund (lädt, langsam, Verbindung weg, Jahresende noch offen), Restzeit bis zur KI-Übernahme, dazu die Wahl aus MP-9.
- **Chat** (Idee, siehe 3.5): kurzer Text an alle; flüchtig, nicht im Spielstand, läuft nicht durch den Kern. Eingabe darf keine Spieltasten auslösen.
- **Meldungen:** Spieler verlässt die Partie, kommt zurück, Haus bankrott, neu abgeglichen.
- **Verlassen:** Rückfrage „Die KI führt dein Haus weiter“; beim Gastgeber „Die Partie endet für alle, der Stand wird gespeichert“.

---

## 12 Test ohne zweiten Rechner

| Weg | Was er findet | Umsetzung |
|---|---|---|
| **Zwei bis acht Partien in einem Prozess** | Fehler in Zügen, Regeln, Wiedereinstieg; läuft in jeder CI | Leitung im Speicher. Verzögerung und Reihenfolge der Teilnehmer aus einem eigenen Zufall mit festem Startwert, ohne Uhr: jeder Fehler ist wiederholbar. Eine Suche fand im Kern keinen gemeinsamen veränderlichen Zustand, der zwei Partien stört (nur einen Zwischenspeicher je Karte, `Startortlos.cs:69`, und einen Merker je Thread, `Bauwesen.Zeilen.cs:119`); das Spiel rechnet beim Würfeln selbst schon eine Kopie nebenher |
| **Verzögerung und Verlust** | Ruckler, Warten, Abbruch | ENet liefert zuverlässig und geordnet; Verlust zeigt sich oben nur als Verzögerung oder Trennung. Im Prüfstand darum: feste Verzögerung, Schwankung, sekundenlange Stille, Trennung mitten in einer Übertragung |
| **Zwei Programme auf einem PC** | echte Verbindung, Oberfläche, Ladezeiten | neue Startoptionen zum Eröffnen und Beitreten über die eigene Adresse; ohne Bild mit gleichem Befehlsskript, dann Klicktest mit zwei Fenstern. Nötig: eigener Ordner je Programm, weil sonst beide in `automatisch.json` schreiben |
| **Linux gegen Windows in der CI** | verschiedenes Rechnen | wie heute: Beide Systeme spielen dieselbe Partie, der Job vergleicht die Prüfsummen (`.github/workflows/build.yml`, Job `gleichheit`). Mehrere Menschen gibt es dort schon beim Würfeln; neu nur: eine ganze Partie mit 2 Menschen und Zügen. Eine echte Verbindung zwischen zwei CI-Rechnern ist unnötig: Beide rechnen dieselbe aufgezeichnete Zugfolge |
| **Befehlsprotokoll** | Ursache einer Abweichung | Protokoll beider Seiten nachspielen und Jahr für Jahr halbieren, bis die erste abweichende Minute feststeht |
| **Gegenproben** | blinde Tests | absichtlich einen Befehl weglassen, vertauschen, einen Zustand ändern: Die Prüfsumme muss es melden |

Lange Läufe gehören in `LangsameTests.cs`. Zwei echte Rechner braucht es erst bei 1.9.

---

## 13 Schummeln unter Freunden

**Billig zu verhindern**

- Befehle für fremde Häuser: Der Gastgeber setzt das Konto nach der Verbindung ein.
- Entwicklerbefehle und Vorspulen: Sperre für die ganze Partie aus (`Core/Simulation.cs:203`, `:226`). Der Kern lehnt sie dann ab, auch wenn jemand sie von Hand schickt.
- Verbotene Handlungen: Jeder Rechner prüft jeden Befehl selbst. Wer sein Programm ändert, läuft auseinander und fällt durch die Prüfsumme auf.
- Tempo und Pause: zählt nur der Gastgeber.
- Müll übers Netz: Größe je Paket und Zahl der Befehle je Sekunde begrenzen, nur bekannte Befehlsarten und Werte annehmen (gibt es schon: `BefehlKonverter.cs:34`, `Core/Wirtschaft/Befehlswerte.cs:19`), Lesefehler trennt die Verbindung statt das Spiel abzustürzen.

**Wird hingenommen**

- **Alles sehen.** Im Lockstep liegt der ganze Zustand auf jedem Rechner. Wer das Programm verändert oder den automatischen Spielstand öffnet, sieht Geheimnisse und Aufträge. Das ist mit diesem Verfahren nicht zu verhindern.
- Ein geänderter Spielstand des Gastgebers beim Fortsetzen.
- Absprachen und Geldgeschenke über Erpresserbriefe.
- Der winzige Zeitvorteil des Gastgebers.

---

## 14 Gegenprüfung und Fehlerfälle

### Prüfliste

- **Spielstand:** neue Liste der Menschen. Alte Stände müssen nicht mehr laden (Nutzer); fehlt die Liste, genügt trotzdem das bisherige Spielerkonto, das kostet fast nichts. Keine neue Datenversion, solange `wirtschaft.json` unberührt bleibt.
- **Gleiches Rechnen:** Verbindung, Uhr und Threads bleiben außerhalb des Kerns. Der Kern bekommt nur fertige Züge.
- **Balancing:** Beim Umbau des Partieaufbaus muss die Partie mit einem Menschen bitgleich bleiben, sonst wären alle Messungen hinfällig.
- **Leistung:** Bei 8 Häusern in Köln muss der langsamste Rechner das gemeinsame Tempo schaffen; 8× sind rund 10 Spielminuten je Sekunde. Nicht gemessen (0.3).
- **Lizenzen:** Steamworks.NET erst in Stufe 4; Valves SDK hat eigene Bedingungen, dann prüfen.
- **Kleinster Schritt zum Abnehmen:** 0.1, im Mehrspieler 1.4 (zwei Partien laufen im Test gleich).

### Angenommen, es ist gescheitert

| Wahrscheinlich | Was geschah | Gegenmaßnahme |
|---|---|---|
| HOCH | Nach Monaten neuer Inhalte laufen die Partien auseinander, niemand weiß seit wann | 1.4 früh bauen, auch wenn der Rest wartet; danach prüft jede Änderung automatisch mit zwei Menschen |
| MITTEL | Es läuft, macht aber keinen Spaß: ständiges Warten auf Fenster und Jahresende | 1.9 als echtes Probespiel; MP-1 bis MP-3 danach neu bewerten, Werte als Einstellung statt fest |
| MITTEL | Mit acht Spielern dauert der Start zu lang: Würfeln, Stechen, dann acht Häuser reihum mit je bis zu 2 Minuten Frist | Fristen beim Probespiel messen; ändern nur mit Entscheidung des Nutzers |
| MITTEL | Der Wiedereinstieg verschlingt die Zeit | Alle laden denselben Stand; Stufe 1 ausdrücklich ohne Wiedereinstieg |
| NIEDRIG | Steam-Bibliothek wird nicht mehr gepflegt | nur eine austauschbare Leitung hängt daran |

### Fehlerfälle im Einzelnen

| Fall | Verhalten |
|---|---|
| Doppelter Klick während des Wartens | Knopf bis zum Rückruf sperren; sonst kommen zwei Käufe an |
| Tafel zu, bevor das Ergebnis da ist | schon gelöst: Rückruf nur an gültige Tafeln (`scripts/UiHilfe.cs:17–25`) |
| Befehl unterwegs, Verbindung bricht ab | Rückruf mit Ablehnung „Verbindung verloren“; nach dem Wiedereinstieg gilt der Spielstand |
| Fehler in einem Rückruf der Oberfläche | übrige Befehle laufen seit PR #700 zu Ende (`Befehlsbote.cs:213–229`), der Fehler kommt danach, noch vor der Spielminute. Der Abspieler der Züge muss ihn fangen und die Minute im selben Zug nachholen |
| Fehler im Kern bei einem Befehl | wird abgelehnt, auf allen Rechnern mit demselben Text; ein halb ausgeführter Befehl fällt über die Prüfsumme auf |
| Speichern im falschen Augenblick | nur zwischen zwei Zügen. Das heutige automatische Speichern hängt mitten im Jahreswechsel (`Hauptszene.cs:424`) und eignet sich darum nicht als Abgleichstand |
| Zwei gleichnamige Häuser | in Lobby und Partieaufbau abgelehnt |
| Alle Menschen weg außer dem Gastgeber | Partie läuft mit Rivalen weiter |
| Rechner geht in den Ruhezustand | wie Verbindungsabbruch |
| Firewall fragt beim Gastgeber nach | Hinweis im Fenster „Partie eröffnen“ |
| Spielstand mit Entwicklerhilfe | in der Lobby sichtbar kennzeichnen; die Sperre wird aus |
| Zuschauer sieht Geheimes | dieselben Filter wie für Mitspieler |

---

## 15 Ungeklärt

- **Ein Widerspruch in der Doku zum Beruf:** `docs/bereiche/kern.md:83` sagt „Jeder Beruf darf dann mehrfach vorkommen“, ohne Quelle. Der Nutzer hat am 11.11.2026 „höchstens einmal je Partie“ entschieden. Dieser Plan folgt dem Nutzer; der Satz ist seit dem 28.12.2026 berichtigt.
- **Quelle der Grundentscheidungen:** Der Plan vom 23.12. nannte den 29.10.2026. Im Repository stehen aus der Zeit nur Lockstep und acht Menschen, als Auftrag des Teamleiters. Heimnetz, Steam und die Tempo-Regel stehen dort nicht; belegt sind sie durch den Auftrag vom 27.12.2026.
- **Die Frist beim Setzen** („2 Minuten, dann 15 Sekunden“): Nicht festgehalten ist, ob sie je Haus oder je Gebäude gilt und was die 15 Sekunden genau sind. Vermutung: 2 Minuten, dann ein sichtbarer Countdown von 15 Sekunden. Vor 1.8 klären.
- **Nichts ausgeführt:** In dieser Sitzung ist .NET nicht vorhanden. Es liefen keine Tests und keine Messung; alle Aussagen zu Teil 4 und 5 sind gelesen. Die Zahlen zu Spielstand und Prüfsumme stammen aus der Gleichheitsprüfung (main a94f23d1 mit zwei Zweigen).
- **Dauertest nicht wiederholt:** Die 316 Partien liefen vor dem Einmergen von Würfeln, Karrenkennung und Umbenennen. Nachgeholt am 28.12.2026 mit den Schritten 1.1 und 1.2 (main 2af19b2f + Zweig), je 80 Partien zu 2 Jahren mit 2, 3 und 8 Menschen, über `NeuePartie.Menschen` aufgestellt: kein Fund.
- **Netzrecherche** vom 23.12. nur über Suchauszüge, siehe Teil 9. Nicht belegt: Kostenfreiheit des Steam-Vermittlungsnetzes, Eignung der Steam-Bibliotheken genau für Godot 4.7.2, Zuverlässigkeit der Lobby mit der Probenummer 480, genaues Datum der Steamworks.NET-Fassung.
- **ENet:** Höchstgröße eines Pakets und Verhalten bei großen Übertragungen nicht nachgesehen; darum die Stückelung.
- **Ladezeit bei allen** nach einem Abgleich ist unbekannt; davon hängt ab, ob „alle laden“ auf Dauer taugt.

---

## 16 Quellen

Alle abgerufen am 23.12.2026, als Auszug der Websuche (Seiten selbst nicht geöffnet).

- **[Q1]** Züge von 200 ms, Ausführung zwei Züge später, Halt bei Abweichung: „1500 Archers on a 28.8“, https://www.gamedeveloper.com/programming/1500-archers-on-a-28-8-network-programming-in-age-of-empires-and-beyond
- **[Q2]** Zufallsgenerator mit Startwert: https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-random
- **[Q3]** Steamworks.NET: https://github.com/rlabrecque/Steamworks.NET/releases · https://steamworks.github.io · Lizenz laut README: https://github.com/rlabrecque/Steamworks.NET/blob/master/com.rlabrecque.steamworks.net/README.md
- **[Q4]** Facepunch.Steamworks: https://github.com/Facepunch/Facepunch.Steamworks · https://github.com/Facepunch/Facepunch.Steamworks/commits/master · https://www.nuget.org/packages/Facepunch.Steamworks
- **[Q5]** GodotSteam: https://github.com/GodotSteam/GodotSteam · https://store.godotengine.org/asset/godotsteam/godotsteam-gdextension/ · C#-Anbindung: https://github.com/LauraWebdev/GodotSteam_CSharpBindings (Auszug über einen Spiegel)
- **[Q6]** ENet in Godot: nur UDP, Portfreigabe: https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html · https://docs.godotengine.org/en/4.3/classes/class_enetmultiplayerpeer.html · Suche im Heimnetz: https://docs.godotengine.org/en/stable/classes/class_packetpeerudp.html
- **[Q7]** Steam-Gebühr: https://partner.steamgames.com/doc/gettingstarted/appfee
- **[Q8]** Steam-Vermittlungsnetz: https://partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay · Kostenbehauptung nur im Forum: https://www.gog.com/forum/general/valve_planning_to_offer_dedicated_server_support_for_games
- **[Q9]** Probenummer 480: https://partner.steamgames.com/doc/sdk/api/example · https://github.com/GodotSteam/GodotSteam/discussions/881 · https://forum.godotengine.org/t/if-i-want-to-test-the-online-multiplayer-functionality-using-steam-do-i-need-to-register-a-game-or-will-using-the-480-app-be-sufficient/131625
