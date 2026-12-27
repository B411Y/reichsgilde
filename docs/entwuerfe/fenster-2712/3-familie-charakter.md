# Einbauplan 3: Familie und Charakter

- **Empfehlung:** Familienbuch und Charakterfenster werden zwei gleich gebaute Fenster: „Familie“ für das eigene Haus, „Person“ für alle anderen (Oberhäupter, Ratsherren, Heiratskandidaten).
- **Umfang:** 11 Schritte, das größte der vier. Heute stecken acht Dateien und 19 verschiedene Befehle an den Kern dahinter (gezählt, Liste in 1.8).
- **Weniger doppelt:** „Üben“ steht heute zweimal (CS:209, FM:510), die Lehrschrift nur im Familienbuch. Künftig stehen beide an derselben Zeile.
- **Größtes Risiko:** die Menge der Funktionen und Öffner.
- **Fragen:** 4, am Ende.

Stand, Kürzel, Bausteine (B1–B14) und Lücken (V1–V7) stehen in der [Übersicht](README.md).

---

## 1. Was die Fenster heute können

Reiter in „Familie“: **Person · Lebensweg · Haus · Brautschau · Stammbaum · Chronik**. In „Person“: **Person · Lebensweg · Umgang · Stammbaum**. Reiter ohne Inhalt sind blass, nicht weg.

### 1.1 Öffnen

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Porträt der Lade: Charakterseite, zweiter Klick schließt | HL:148-154 | „Familie“, Reiter „Person“ |
| Taste F, Brief, Wohnstube, Familienbuch und Lesepult im Raum | HS:1604-1607, HM:450, HS:1760, HS:1721, HS:1730 | „Familie“, Reiter „Haus“ |
| Knopf im Wohnhaus | WH:118 | ebenso |
| Fach „Familie“: Familienbuch, Stammbaum, Chronik, Erben | HF:116-121 | je der passende Reiter |
| Fach „Familie“: offene Entscheidungsbriefe mit Frist | HF:110-115 | Siegel mit Knopf in der Kopfzeile, weil das kleine Fenster entfällt (P-1, entschieden) |
| 3D-Familienbuch: aufschlagen, umblättern beim Reiterwechsel | HB:53, HB:60, HB:97, HB:113 | bleibt; das neue Fenster liefert die Nummer des Reiters |
| Klick auf irgendein Porträt | PA:133-134, CA:58-68, HS:227-228 | eigenes Haus „Familie“, sonst „Person“ |
| „Hinsehen“ in einer Meldung | HM:335 | wie Klick auf ein Porträt |
| Zurück zur vorigen Person | CA:120-121 | Pfeil im Kopf von „Person“ |
| Beide zugleich offen halten | FM:86, CA:50 | bleibt: zwei Fenster, zwei Nadeln |
| Reiter „Stammbaum“ und „Chronik“ der Charakterseite führen ins Familienbuch | CS:58, HS:451-454 | entfällt, gleiches Fenster |

### 1.2 Person

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Großes Porträt | CA:143, CS:105 | Platz 256 × 256 für das gemeinsame Porträt |
| Name mit Herkunft, Volk, Alter oder Todesalter, Rolle, Stand, Amt, Glaube, Krankheit | CA:150-163, CS:115-117 | Kopf des Blatts, eine Zeile |
| Stand und Ansehen, Weg zum nächsten Stand | CS:121 | Wertzeile, Weg im Tooltip |
| Bargeld, Gewinn des Jahres, Warnfarbe | CS:122-123 | Wertzeile |
| AP und Zuwachs | CS:124-125 | Wertzeile |
| Stress mit Balken, Stufen und Quellen | CS:126-131, CT:36-41 | Balken; Siegel ab „angespannt“; Quellen im Tooltip |
| Fremde: nur „Wirkt …“ | CT:28-34 | Wertzeile |
| Amt | CS:132-133 | Wertzeile (Frage 4) |
| Charakterzüge als Medaillons mit Tooltip | CA:276-290, CA:294-317, CS:135-142 | Medaillons in einer Reihe |
| Kind: „Persönlichkeit erst mit der Volljährigkeit.“ | CA:275 | leere Reihe, Satz im Tooltip |
| Talente als Sterne mit Anlage, Zuschlag, Abzug durch Krankheit und Stress | CA:206-229, CS:189-206 | fünf Zeilen mit Sternen |
| „Üben“ je Talent mit AP und Sperrgrund | CS:209-218, FM:501-522 | Knopf an der Zeile, nur beim eigenen Oberhaupt |
| Lehrschrift lesen je Talent, Preis oder „aus dem Lager“ | FM:525-549 | zweiter Knopf an derselben Zeile |
| Verwandte als kleine Porträts, „entführt“, „krank“ | CA:177-188, CS:153-170 | Personenspalte links |
| Meinung über das eigene Haus mit Gründen | CM:28-38 | Wertzeile mit Balken (V5) |
| Bestechlichkeit eines Ratsherrn | CA:250-258 | Wertzeile in „Person“ |

### 1.3 Umgang: Aktivitäten und Geheimnisse

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Aktivitäten: Kosten, Gefahr, Wirkung, Stress, Sperrgrund | CM:67-126 | Reiter „Umgang“, links eine Karte je Aktivität |
| Betrag beim Geschenk, Vorschau ändert sich mit | CM:81-84, CM:109-114 | Mengenreihe in der Karte |
| „Unternehmen“ | CM:115-124 | Knopf auf der Karte |
| Geheimnisse mit Medaille und Hinweis, wer davon weiß | CG:20-36, CG:68-99 | rechts; bei eigenen Leuten im Reiter „Person“ als Siegel |
| Beichtgeheimnis brechen | CG:107-114 | Knopf am Geheimnis |
| Erpressen mit Betrag, Ratsstimme, Anzeigen, Bloßstellen | CG:118-135 | vier Knöpfe, Gründe wie heute |
| Spitzel auf einen Ratsherrn | CG:139-147 | Knopf im Reiter |

### 1.4 Lebensweg

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Fünf Pfade mit Erfahrung, Punkten, Restzeit | CL:146, CL:228-293 | links fünf Zeilen mit Balken |
| Baum des gezeigten Pfads, Knoten lernen | CL:188-195, CL:329-333 | rechts, im Kleid aus Plan 2 |
| „Diesem Pfad folgen“ | CL:180-182 | Knopf über dem Baum |
| Passende und hemmende Züge, was Erfahrung bringt | CL:162-169 | Tooltip |
| Anteil von Erbe und Ehepartner, Vermächtnis | CL:201-225 | eine Zeile, Rest im Tooltip |
| Fremde nur zum Ansehen | CL:186 | Knöpfe fehlen |
| Freie Punkte am Reiter | CS:63 | Zahl am Reiter und Siegel in der Kopfzeile |

### 1.5 Haus

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Name, Volk, Glaube, Stand, Jahr; „erloschen“ | FM:270-273 | Kopfzeile; das Jahr entfällt, es steht an der Zeitleiste |
| Oberhaupt und Ehepartner mit Porträt | FM:278-283 | Personenspalte |
| Ehepartner übergetreten, früherer Glaube | FM:313-314 | Tooltip am Glauben des Ehepartners |
| Talente des Ehepartners | FM:317-319 | Reiter „Person“ beim Ehepartner |
| Geisel, Lösegeld im Hinterzimmer | FM:315-316, FM:347 | Siegel am Bild und in der Kopfzeile |
| Chance auf ein Kind | FM:320-322 | Zeile „Kind dieses Jahr 23 %“ |
| „Ledig“ | FM:325 | Siegel mit Knopf „Brautschau“ |
| Haushalt und Ausbildung im Jahr | FM:326-328 | Plakette |
| Kinder: Alter, Todesjahr, mündig, verschleppt, Stärken | FM:339-354 | eine Zeile je Kind; Verstorbene in einer zugeklappten Gruppe |
| Ausbildung wählen mit Kosten und Zuwachs, gesperrte mit Grund | FM:628-661 | Auswahlfeld in der Zeile |
| Als Erben einsetzen, „Erbe laut Testament“ | FM:355-362 | Knopf in der Zeile |
| Wer erbt, Witwenrecht, Warnung ohne Erben | FM:369-373 | Zeile „Erbe“, sonst Siegel in der Kopfzeile |
| Ahnen | FM:375-376 | Stammbaum (Frage 3) |
| Hausapotheke: Bestand, 1 oder 3 kaufen | FM:430-438 | Leiste „Gesundheit“ |
| Kranke: Dauer, Risiko, Medicus, Schnaps, Gegengift | FM:446-485 | Leiste „Gesundheit“; Siegel in der Kopfzeile |
| Medicus verhindert bleibendes Lahmen, mit Chance | FM:492-498 | Tooltip am Medicus, unverändert |
| Pestjahr | FM:425 | Siegel an der Leiste |
| Glaube: Wirkung, wechseln oder taufen, Wendehals, Glaubenszins | FM:573-601 | Zeile „Glaube“ mit Knopf |
| Heiligenduft stiften, „wirkt bis …“ | FM:552-570 | Zeile „Ansehen“ mit Knopf |
| Sechs Ereignisse dieses und des letzten Jahres | FM:382-389 | die drei neuesten; alles in der Chronik |
| Ergebnis eines Befehls | FM:214-216 | Meldung unten |

### 1.6 Brautschau

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Kandidaten: Bild, Volk, Alter, Glaube, Stand, Stärken, Kinder, Kosten, „Bereit“ | FM:701-728 | Liste links, Blatt rechts |
| Betrag je Geschenk mit Wirkung und Jahresgrenze | FM:671-679 | Mengenreihe im Blatt |
| Heiraten, Werben, Moschus mit AP und Grund | FM:741-765 | Knöpfe im Blatt |
| Mitbewerber, „Kirche im Weg“, „nicht standesgemäß“ | FM:710-713, FM:732-738 | Zeichen in der Zeile, Grund im Tooltip |
| Folge „Paar und Kinder werden neuahtnisch“ | FM:714-717 | Siegel im Blatt vor „Heiraten“ |
| Erklärung zu „Bereit“ | FM:696-697 | Tooltip |

### 1.7 Stammbaum und Chronik

| Funktion heute | Fundstelle | Platz im neuen Fenster |
|---|---|---|
| Häuserleiste, auch erloschene | FM:116-142 | Wappenleiste |
| Einpassen, Zum Oberhaupt, Alles ausklappen, „−“, „+“ | SB:59-63 | Knöpfe in der Leiste |
| Ziehen, Zoomen, Zweig einklappen, Klick öffnet Person | SB:153-168, SB:424-445 | unverändert |
| Karten mit Krone, Erbe, Herkunftswappen, Toten | SB:348-399 | kleine Pergamentkarten |
| Schraffur wie im Holzschnitt | SB:360-365, CL:364-366 | entfällt |
| Chronik mit Art, Jahr, Text, „Ältere Einträge“ | FM:151-185 | Liste mit Gruppe je Jahr (`TischListe.Gruppe`) |
| Neue Art „Urteil“ erscheint als „Ereignis“ | FM:191 | eigener Name und Warnfarbe, gewünscht von **kern** (OB:71) |

### 1.8 Alle Befehle, zum Abhaken

`TalentTrainieren` · `LehrschriftLesen` · `HeiligenduftStiften` · `Konvertieren` · `ErbenBestimmen` · `AusbildungWaehlen` · `SchnapsKaufen` · `SchnapsGeben` · `MedicusRufen` · `GegengiftGeben` · `Werben` · `Heiraten` · `MoschusSchenken` · `Aktivitaet` · `BeichtgeheimnisBrechen` · `GeheimnisNutzen` (Gulden, Ratsstimme, Anzeige, Bloßstellen) · `SpitzelAnsetzen` (Ratsherr) · `LebenswegWaehlen` (CL:326) · `KnotenWaehlen` (CL:329).

**Veraltete Anzeige heute:** Beide Fenster bauen sich nur beim Öffnen, nach einem Befehl und zum Jahreswechsel neu auf (FM:248, CA:93, HS:415-416). Wer während des Jahres krank wird, erscheint erst nach neuem Öffnen. Neu: viermal je Sekunde Werte nachziehen wie in den gebauten Fenstern.

---

## 2. Bausteine

| Aus dem Gebauten | Fundstelle | Nutzung hier |
|---|---|---|
| `TischFenster` | TF:9 | zwei Fenster, eigene Schlüssel „Familie“ und „Charakter“ wie heute |
| Reiter | KT:107-120 | sechs Reiter; passen nicht neben Titel und Warnung, darum eine eigene Zeile |
| Zeile mit Gesicht | aus Plan 1 | Personenspalte, Kinder, Kandidaten |
| `TischListe.Gruppe` | TL:33 | Kinder, Verstorbene, Jahre der Chronik |
| `Tisch.Mulde`, `PergamentBlatt` | TI:71, TI:166 | Blatt, Stammbaum, Chronik |
| Mengenreihe | MH:86-114 | Geschenk, Schweigegeld (V3 aus Plan 2) |
| Einrichtungsbaum im neuen Kleid | TB:73 | Lebensweg |
| Siegel mit Knopf in der Kopfzeile | WT:107-116 | Krankheit, ledig, kein Erbe, freie Punkte |
| Porträt | PA:91, PA:125 | groß und klein |
| Medaillon, Sterne, Stressbalken | CA:342, CA:406, CT:76 | vorhanden; Sterne und Stressbalken bekommen Themenfarben |

**Es fehlt:** Balken nach beiden Seiten (V5), Auswahlfeld im neuen Kleid (heute alter Holzstil FT:1058, auch das Karrenfenster nutzt ihn so, KA:115), Zeichen für Üben, Lehrschrift, Krone, Erbe (V6).

---

## 3. Aufteilung

Innen 1164 breit: Leute 150, Porträt 256, Werte 364, Talente 364, dazwischen je 10.

```
┌ Haus Brandt ────[(!) Konrad ist krank <Medicus 80>]─────────────[Haushalt 90/Jahr]──────(n)(?)(×)┐
│ [PERSON][Lebensweg 2][Haus][Brautschau][Stammbaum][Chronik]                                      │
│ ┌────────┐ ┌──────────────┐ ┌ Jakob Brandt · Mensch · 42 ──────┐ ┌ Talente ────────────────────┐ │
│ │[Kopf]  │ │              │ │ Stand   Bürger     Ansehen 14    │ │ Verhandeln ***--- [Üben][L] │ │
│ │ Jakob  │ │ Platz für    │ │ Geld    4.210      +380          │ │ Handwerk   **---- [Üben][L] │ │
│ │[Kopf]  │ │ das 3D-      │ │ AP      5/12       +4            │ │ Nacht      *----- [Üben][L] │ │
│ │ Agnes  │ │ Porträt      │ │ Stress  ####-----  ruhig         │ │ Kampf      **---- [Üben][L] │ │
│ │v KINDER│ │ 256 × 256    │ │ Amt     keines                   │ │ Rhetorik   ***--- [Üben][L] │ │
│ │[K.] Els│ │              │ │ Züge    (o) (o) (o)              │ │                             │ │
│ └────────┘ └──────────────┘ └──────────────────────────────────┘ └─────────────────────────────┘ │
│ Meldung                                                                                          │
└──────────────────────────────────────────────────────────────────────────────────────────────────┘
   Beispiele. [L] Lehrschrift, (o) Medaillon
```

- **Haus:** links Kinder mit Ausbildung und Erbe, darunter Gesundheit; rechts Kind-Chance, Erbe, Glaube, Ansehen und drei Ereignisse.
- **Brautschau:** links Kandidaten, rechts Porträt, Werte, „Bereit 22/30“, Geschenk, Knöpfe.
- **Umgang:** links Aktivitäten als Karten, rechts Geheimnisse.
- **Enge Fassung:** Leute als Reihe über den Reitern, Porträt 128, Werte und Talente untereinander.
- **Reihenfolge der Siegel:** Geisel, tödlich krank, krank, kein Erbe, ledig, freie Punkte. Gezeigt wird das wichtigste, der Rest als „+2“ mit Tooltip.

**Sichtbar:** Name, Alter, Werte, Sterne, Kosten, Gefahr, „endgültig“, Krankheit und Risiko, wer erbt.
**Im Tooltip:** Herkunft, Wirkung je Stern, Quellen von Stress und Meinung, wie „Bereit“ entsteht, Regeln.

---

## 4. Zustände

| Zustand | Aussehen |
|---|---|
| Ledig, keine Kinder | Spalte nur mit dem Oberhaupt, Siegel „Ledig“ mit Knopf |
| Verheiratet | Reiter „Brautschau“ blass mit Grund |
| Kind gewählt | ohne „Üben“, gemaltes Bild |
| Toter | nur Stammbaum und Chronik |
| Erloschenes Haus | „erloschen“ in der Kopfzeile, keine Knöpfe |
| Alter Spielstand ohne Familie oder Züge | blasse Reiter mit Grund (FM:263, CA:271) |
| Oberhaupt stirbt bei offenem Fenster | „Familie“ wählt das neue Oberhaupt, „Person“ zeigt den Toten |

---

## 5. Schritte

Eine Klasse `FamilieTischAnzeige : TischFenster` für beide Fenster, dazu `Familienblatt.cs` ohne Godot.

| Nr. | Schritt | Risiko | Abnahmebild | Klicktest |
|---:|---|---|---|---|
| 1 | **Entwurf zeigen:** Reiter „Person“, „Haus“, „Brautschau“ als Bild | niedrig | die Bilder | – |
| 2 | **Leeres Fenster zweimal**, Reiter, Personenspalte, alle Öffner aus 1.1, 3D-Buch | **hoch:** über zehn Öffner | Familie und Person nebeneinander | K1, K2 |
| 3 | **Person:** Werte, Züge, Meinung | mittel | Oberhaupt, Ehepartner, Kind, Ratsherr | K3 |
| 4 | **Talente** mit Üben und Lehrschrift | mittel: kostet AP und Geld | vorher, nachher, gesperrt | K4 |
| 5 | **Haus I:** Kinder, Ausbildung, Erbe, Ereignisse | mittel | Haus mit drei Kindern | K5 |
| 6 | **Haus II:** Gesundheit, Glaube, Heiligenduft | mittel: Glaubenswechsel ist teuer | krank, Gift, Pest | K6 |
| 7 | **Brautschau** | mittel | wirbt, bereit, nicht standesgemäß | K7 |
| 8 | **Lebensweg** | mittel: Knoten sind endgültig | freie Punkte; fremde Person | K8 |
| 9 | **Umgang** | **hoch:** Erpressen und Anzeigen haben Folgen | Rivale und Ratsherr mit Geheimnis | K9 |
| 10 | **Stammbaum und Chronik**, „Urteil“ | mittel | vier Generationen; Chronik eines Rivalen | K10 |
| 11 | **Größen, Tastatur, alte Tafeln weg, Doku** | mittel: Liste 1.8 abhaken | 1280 × 800 bis 3440 × 1440; 150 % und 200 % | K11 |

**Zu Schritt 2:** Der Klick auf ein Porträt hängt an zwei statischen Verweisen, die `CharakterAnzeige` beim Ein- und Austritt aus dem Baum setzt und löst (CA:58-68). Das neue Fenster übernimmt das paarweise, sonst hält der Verweis eine verlassene Partie im Speicher.
**Zu Schritt 10:** Die Größe des Stammbaums steht fest im Code (SB:23) und wird eine Eigenschaft.

---

## 6. Klicktest

| Nr. | Startoptionen und Ablauf | Bestanden, wenn |
|---|---|---|
| K1 | `--familie=1`, Nadel, dann Porträt eines Ratsherrn anklicken; Esc | beide offen, Esc schließt das obere |
| K2 | `--innen=wohnhaus --buch=familie` | blättert bei jedem Reiter, Esc klappt zu |
| K3 | `--entwickler=1 --stress=75 --charakter=oberhaupt`; `--charakter=ratsherr` | Balken und Siegel; Bestechlichkeit nur beim Ratsherrn |
| K4 | `--charakter=oberhaupt`, „Üben“ | Stern wächst, AP sinken, zweites Mal gesperrt |
| K5 | `--charakter-ehe=1 --vermoegen=30000 --spulen=17100` | Ausbildung wählen, Erben einsetzen |
| K6 | `--entwickler=1`, Krankheit im Entwicklerfenster geben, Fenster offen lassen | Siegel erscheint ohne neues Öffnen |
| K7 | `--familie=1 --vermoegen=30000`; „1“ tippen, warten, „50“ | im Feld steht 150; „Bereit“ steigt; danach Heiraten |
| K8 | `--charakter=oberhaupt:lebensweg` | Pfad wechseln, Knoten lernen |
| K9 | `--entwickler=1 --geheimnis=Ehebruch:rivale --charakter=rivale`; `--entwickler=1 --geheimnis=Ketzerei:ratsherr --charakter=ratsherr` | vier Knöpfe; Betrag ändert den Grund sofort |
| K10 | `--stammbaum=stammbaum:rivale`; `--stammbaum=chronik` | Ziehen, Zoomen, Klick öffnet „Person“ |
| K11 | `--uigroesse=150`, `200` | nichts abgeschnitten |

**Tests ohne Fenster:** Reihenfolge der Siegel; Reiter je Person (Oberhaupt, Kind, Toter, Ratsherr, Kandidat); Vorauswahl der Brautschau bei Gleichstand immer gleich.

---

## 7. Fragen an dich

**F-1. Zwei Fenster, ein Aussehen?** „Familie“ zeigt dein Haus, „Person“ alle anderen. *Beispiel: Du hältst dein Haus mit der Nadel fest und siehst daneben einen Ratsherrn an.* **Empfehlung: ja.**

**F-2. Sollen deine Leute links in jedem Reiter stehen?** *Beispiel: Du bist bei „Lebensweg“ und klickst links auf deine Frau; der Reiter bleibt, die Person wechselt.* **Empfehlung: ja.**

**F-3. Reicht es, wenn frühere Oberhäupter nur noch im Stammbaum stehen?** Heute gibt es dazu eine Zeile „Ahnen: Konrad († 1412) → …“ im Familienbuch. **Empfehlung: ja.**

**F-4. Soll ein Klick auf dein Amt den Rat öffnen?** Heute steht dort nur Text. *Beispiel: Klick auf „Amt: Zöllner“ öffnet den Ämterbaum beim Zöllner.* **Empfehlung: ja.** Das ist neu und noch nicht eingeplant.

Die Frage, ob ein Klick auf das Fach „Familie“ gleich dieses Fenster öffnet, steht als **P-1** im [Plan Personal](1-personal.md). **Entschieden (Nutzer 27.12.2026): ja.**
