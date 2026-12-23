# Doku-Widersprüche, Stand 23.12.2026 (origin/main 08bea727, PR #696)

## Zusammenfassung

- 38 Textstellen berichtigt und 27 fehlende PR-Nummern ergänzt, in kleinen Commits auf `infra/doku-widersprueche-cloud`; nur Doku.
- Häufigster Fehler: feste Bau- und Startplätze, die es seit „nur noch Bauzonen“ nicht mehr gibt.
- Weitere: neue Wohnhäuser als „Probe“ beschrieben (seit 02.12. Standard), 3D-Köpfe als „noch nirgends zu sehen“, Holzschnitt als Stil.
- `lexikon.json`, Spieltexte, CLAUDE.md: nur gemeldet.
- Alle 325 Startoptionen der STARTOPTIONEN.md kommen im Code vor (`--hofstelle` ist dort richtig als entfallen markiert).
- Nicht vollständig geprüft: `docs/architektur/` (rund 1 MB, nur Stichproben und Namenssuche), `stadt-und-ansicht.md`, `ton.md`, `meldungen.md` und große Teile von `gebaeude-betreten.md` (nur Stichworte), „Offen“ in `darstellung.md`.

## Berichtigt

| Stelle | Widerspruch | Beleg | Stand |
|---|---|---|---|
| spielbuch/wirtschaft-und-handel (Simulationskern) | Köln: acht Werkstatt-Bauplätze, feste Startgrundstücke, „deine Werkstatt am Heumarkt“ | `game/karten/koeln.json` ohne solche Plätze; docs/architektur/kern.md:291; `Partie/Startortlos.cs` | berichtigt |
| wirtschaft-und-handel (Verwalter, Hafen) | Verwalter und automatische Hafenfahrt ohne Einschränkung beschrieben | `Stadtwirtschaft.Karrenfahrt.cs:26` (`HausFaehrtAutomatisch`), `Karren.cs:471` | berichtigt |
| wirtschaft-und-handel (Hafen, Wege) | Startwerkstätten und „Bauplätze am Markt“; Werkstatt-/Wohnhausplätze vor der Mauer | wie oben | berichtigt |
| steuerung, bauen-und-leerstand | Bauen „auf Bauplätzen“, Ampeln auf Bauplätzen, Füllhäuser und Werkstatt-Bauplatz | `Bauwesen` kennt nur Bauzonen; docs/architektur/kern.md:291 | berichtigt |
| haus-und-dynastie (Leerstand, Wohnhaus) | „Bauplatz für jeden“, vier Drehungen, Ringplatz ohne Werkstatt, Wohnhausplatz | `Bauwesen.Zeilen.cs:276` (nur an Häuserzeilen) | berichtigt |
| partie-und-spieltag | Haus weicht notfalls in die Vorstadt aus | `VorstadtAlsUebergang` entfernt, `Partie/Startortlos.cs` | berichtigt |
| partie-und-spieltag | „Gestaltung im Holzschnitt-Stil kommt später“ | CLAUDE.md, Zunftlade | berichtigt |
| haus-und-dynastie (Porträts), erbgut | nur gemalte Porträts; Erbgut „noch nirgends zu sehen“ | `game/scripts/PortraetAnzeige.cs:205-243` (3D-Kopf für Erwachsene, Gene) | berichtigt |
| ki-haeuser | „Handelsauftrag wie bei dir“ (Spieler fährt selbst) | `Partieeinstellungen.cs:99`, `Simulation.cs:83` | berichtigt |
| gebaeude-betreten (10 Absätze) | neue Wohnhäuser „nur mit `--neubauprobe=1`“ | `game/scripts/Stadtansicht.Neubau.cs:30` (seit 02.12. Standard) | berichtigt |
| einstellungen | 3D-Handschuh fällt bei niedriger Bildrate zurück | `HandschuhModell.cs:32` | berichtigt |
| kartenwerkstatt (Setzen) | Palette zeigt Werkstatt-, Wohnhaus-, Einwohnerplätze | `Kartenwerkstatt.Tafeln.cs:26-32` | berichtigt |
| README | Oberfläche als Holzschnitt | CLAUDE.md, Zunftlade | berichtigt |
| README | Köln als Testkarte | `game/karten/koeln.json` `"spielbar": true` | berichtigt |
| README | nur katholisch, evangelisch, Naturglaube | `Glaube/Glaubenswesen.cs:15` | berichtigt |
| README | 25 Einwohner je Haus, Handel von Hand | spielbuch/einwohner.md; `Stadtwirtschaft.Karrenfahrt.cs` | berichtigt |
| ENTWICKLUNG, ARCHITEKTUR | `audio/geraeusche` „noch leer“, `wappen/` leer, Ordner `fahrzeuge/` | `game/assets/` | berichtigt |
| LEVELDESIGN | freie Drehung, Gassen ohne Karren, „Startgrundstücke“ | `Bauwesen.Zeilen.cs:276`, `Bauen/Karrennetz.cs:32` | berichtigt |
| architektur/kern (Karren) | Karren „pendelt automatisch“ | `Stadtwirtschaft.Karrenfahrt.cs:26` | berichtigt |
| architektur/kern (Kartenwerkstatt, Bauprüfung) | entfernte Befehle und Abfragen (`SpielerStartplatzSetzen`, `FreieWohnhausplaetze`, `IstWohnhausplatz`) | `Kartenwerkstatt/Kartenentwurf.Start.cs:75-115` | berichtigt |
| spielbuch/README | tote Sprungmarke `#frisuren-für-menschen` | Überschrift in charaktereditor.md heißt „Frisuren“ | berichtigt |
| bereiche/leveldesign (Klappbrücke) | Entscheidung nennt Hofstellen R2, S8 | „Nur noch Bauzonen, Teil 3“ | Hinweis ergänzt |
| bereiche (6 Dateien) | „PR #…“ ohne Nummer (27 Stellen) | Git-Geschichte, erster Merge auf main | ergänzt |

## Gemeldet: laut Code erledigt oder überholt (nichts gelöscht)

| Stelle | Befund | Beleg |
|---|---|---|
| bereiche/kern.md:17 | „Köln hat noch keine Wohnhausplätze“ ist überholt | nur noch Bauzonen |
| bereiche/kern.md:32 | „offen: Dom-Kasten und Sitzungspunkt in der Oberfläche“ ist gebaut | `RatAnzeige.Dom.cs`, `RatssitzungAnzeige.cs:242` |
| bereiche/kern.md:40 | Gleichheit ist Pflichtprüfung | CLAUDE.md „Mergen“ |
| bereiche/oberflaeche.md:53 | „Tafel Start und Hofstellen-Werkzeug stehen noch“; der Punkt danach sagt selbst „erledigt“ | oberflaeche.md:56 |
| bereiche/darstellung.md:231 | „Freie Hofstellen zeigen Bauplätze“ | nur noch Bauzonen |
| bereiche/leveldesign.md:23 | Brückenbreite mit Hofstelle R2 begründet | Hofstellen entfernt |
| bereiche/modelle.md:61 | „Ork/Oger-Köpfe erscheinen, wenn die Völker wählbar sind“; sie sind nie spielbar | `Volk.cs:47`, Nutzervorgabe |
| bereiche/kern.md:116 und :129 | „PR offen“; Nummer nicht sicher bestimmbar (vermutlich #668 oder früher, Klon ist flach) | Git |
| bereiche/infra.md, sound.md, spiel-ki.md, leveldesign.md:137/150 | einige „PR #…“ bleiben, die Geschichte im Klon reicht nicht weit genug | Git |

## Gemeldet: nicht geändert

| Stelle | Widerspruch | Beleg |
|---|---|---|
| lexikon `bauplatz`, `baustelle`, `leerstand` | sprechen von Bauplätzen mit Zaun und Schild | nur noch Bauzonen |
| lexikon `portraet` | „gemaltes Porträt, kolorierter Holzschnitt“ | `PortraetAnzeige.cs:205-243` |
| lexikon `stadt`, `einwohner` | Einwohner je Haus; anklickbare Einwohner richten sich nach den Häuserzeilen | spielbuch/einwohner.md |
| lexikon `bauen` | „R dreht in Vierteln“ ohne Hinweis auf Häuserzeilen | `Bauwesen.Zeilen.cs:276` |
| Tooltip „Härte der Zeit“ (`Hauptmenue.Besetzung.cs:441`) | „Missernten sind selten“ bei Milde Jahre; es gibt keine. Strenger Winter fehlt | `wirtschaft.json` `ernte.mild.chanceMissernte: 0` |
| `BauAnzeige.cs:460` und :366 | Texte zum Werkstatt-Bauplatz, den neue Karten nicht haben | Karten ohne Plätze |
| CLAUDE.md, „Oberfläche“ | 3D-Köpfe „in Planung“, für Erwachsene sind sie im Spiel | `PortraetAnzeige.cs:205-243` |
| `portraets/ork`, `portraets/oger`, `vornamenFrau` | Frauenbilder und -namen für Ork/Oger, die der Code nie benutzt (die Datenprüfung verlangt die Namen) | `Volk.cs:47`, `Personaldaten.cs:122` |
| spielbuch/kartenwerkstatt.md:15 | Einrasten „am Hof eines Werkstattplatzes“, Plätze gibt es in neuen Karten nicht | Karten ohne Plätze |
| docs/architektur/*.md | viele Namen, die es im Code nicht mehr gibt (z. B. `DunstUm`, `GastAussehen`, `KarrenFahrerEinsetzen`, `DomTuer`, `FensterLage`, `MinutenJeMeter`; ein Teil ist als „entfernt“ beschrieben) | Suche über `src`, `game`, `tools`, `tests` |

## Vorschlag zu den Dateigrößen

- `bereiche/darstellung.md` (180.807 Bytes, Grenze 200.000): 145 KB davon sind „Offen“. Zuerst dort die gesehenen und überholten Punkte durchgehen (Hofstellen, „nicht im Spiel gesehen“ zu längst gemergten Ständen) und wörtlich ins Archiv verschieben.
- `bereiche/kern.md` (62 KB): in „Offen“ die Blöcke „(Balancing …)“ zu alten Datenversionen ins Archiv; unter „Entscheidungen“ alles bis PR #678 (Begleitschutz, Eimerkette, Marktbrunnen, Straßenfronten, Überfall).
- `bereiche/modelle.md` (53 KB): „Halsübergang der Stufe-20-Körper“ (21 KB) und „Tripo-Möbel in der Stube Mensch S1“ (8 KB) ins Archiv, sobald der Bereich sie für abgeschlossen hält.
