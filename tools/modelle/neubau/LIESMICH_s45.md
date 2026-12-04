# Bauskripte Wohnhaus Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof)

Stand 04.12.2026. Diese Skripte bauen die 32 GLB des Stadtpalais (Stufe 4) und des Stadthofs (Stufe 5) aller vier Voelker (Huelle, Wohnstube, Hinterzimmer,
Bibliothek je Haus, nur Grundform 1). Sie liegen in `tools/modelle/neubau/` und `tools/modelle/raeume/`; die Bezeichnung der Stufe ist die der Dateinamen (`s4`, `s5` = Kern-Stufe plus 1).
Ohne `--ziel` und `--ao` schreiben sie in den Repo-Ordner (`game/assets/modelle/gebaeude/neubau`, `game/assets/texturen/neubau`).

Alle Aufrufe: Blender 5.2 headless, einzeln (nie zwei gleichzeitig).

```
blender -b --factory-startup --python tools/modelle/neubau/<skript>.py -- <Optionen>
```

## Neue Dateien

| Datei | Zweck |
|---|---|
| `neubau/wohnhaus_s45_teile.py` | **Volksuebergreifende Bauteile** auf `netzbau.Teil`: `Wand`, `wkasten`, `steinwand` (Quaderlagen mit Oeffnungen, wenig Dreiecke), `fenster_gewaende`, `kreuzstock`, `Fenster`/`fenster_paar`/`scheiben_bauen`, `portal_rundbogen`, `tunnel`, `treppengiebel`, `fiale`, `sattel_dach`, `kehle`, `kegeldach`, `pyramidendach`, `halbwalm`, `utlucht`, `turm_achteck`, `schlot`, `mauer`, `holzwand`, `brunnen`, `bodenplatte`, `bogen_ring`. Kein Volk, kein Mass darin; Stoffnamen sind die der Huelle (Haustein, Fachwerk, Schiefer, Firstblech). |
| `neubau/wohnhaus_s45_basis.py` | **Unterbau fuer alle Voelker**: `optionen()`, `aussen_stoffe(blatt)` (die 9 Stoffe), `neue_szene()`, `ao_backen()` (AO in einen frei waehlbaren Ordner), `huelle_schreiben()` (Objekte, UV2 + Verdeckung, Knoten Haus/Dach/Scheiben/Wappen/Fahne/Leerstand/Geruest + Anker, GLB). |
| `neubau/wohnhaus_mensch_s45_masse.py` | Masse Mensch (Soll/Ist: `python wohnhaus_mensch_s45_masse.py [--stufe=4]`); auch `modul_versatz()` fuer die Raummodule. Die anderen Voelker legen **`wohnhaus_<volk>_s45_masse.py`** nach diesem Muster an. |
| `neubau/wohnhaus_mensch_s45.py` | Einstieg Mensch: Klasse `Haus` (Waende, Fensterplan, Giebel, Dach, Portal, Turm, Utlucht, Schlote, Wappen, Fahne, Leerstand, Geruest), `bau_huelle()`. |
| `neubau/wohnhaus_mensch_s5_hof.py` | Hofanlage Stadthof Mensch (Torbau, Mauern, Hof, Brunnen, Stall, Beete) - Muster fuer die Hoefe der anderen Voelker. |
| `neubau/wohnhaus_mensch_s45_stube.py` | Wohnstube gross (6 x 5 m): Waende, Kassettendecke, Kronleuchter, Wappenwand (Stufe 5), Moebel und Anker von Stufe 3 in den Bezugsrahmen der Stube; AO-Gruppe `wohnhaus_mensch_s45_innen`. |
| `neubau/bild_s45.py` | Kontrollbilder aus fertigen GLB (Cycles, Trim-Texturen; mehrere GLB nebeneinander, z. B. neben dem Steinhaus). |
| `raeume/raeume_s45.py` | Hinterzimmer und Bibliothek an ihrem Platz im Haus (Versatz aus der Masse-Datei); nutzt `raeume_s23.py` unveraendert. |
| `neubau/ao_atlas.json` | eine neue Gruppe `wohnhaus_mensch_s45` und zwei Plaetze (12, 13) in `wohnhaus_mensch_innen` (siehe unten), sonst unveraendert (Dom-Eintraege nicht umformatiert, Zeilenumbruch am Ende erhalten). |

## Aufrufe

```
# Huelle + Wohnstube (AO wird gebacken, ca. 10 bis 25 Minuten je Haus auf der CPU)
blender -b --factory-startup --python tools/modelle/neubau/wohnhaus_mensch_s45.py -- --stufe=4 --ziel=<GLB-Ordner> --ao=<AO-Ordner> [--bilder=<Ordner>]
# schneller Probelauf ohne Backen (UV2 wird trotzdem gelegt)
... -- --stufe=5 --ohne-ao --ziel=<Ordner> --ao=<Ordner>
# nur Huelle bzw. nur Stube
... -- --stufe=4 --nur=huelle   |   --nur=stube
# Raeume (je Haus und Raum ein Lauf), volksneutral: --volk=mensch|zwerg|elb|halbling (sonst aus dem Hausnamen); nichts wird gebacken, die AO-Zellen von raeume_<volk>_s23 gelten
blender -b --factory-startup --python tools/modelle/raeume/raeume_s45.py -- --haus=wohnhaus_mensch_s4_g1 --raum=hinterzimmer|bibliothek --ohne-ao --ziel=<Ordner>
# Bilder: Stadtpalais neben dem Steinhaus (Groessenvergleich)
blender -b --factory-startup --python tools/modelle/neubau/bild_s45.py -- --ausgabe=<Ordner> --praefix=vergleich --glb=<s4.glb>@0,0 --glb=<s3.glb>@-12,0 --platte=12x10@0,0 --platte=8x10@-12,0 --sichten=vorn,45
```

Ohne `--ziel` schreiben die Skripte wie bisher nach `game/assets/modelle/gebaeude/neubau` im Repository, ohne `--ao` nach `game/assets/texturen/neubau`.
`--ziel` und `--ao` sind die einzigen Pfadschalter. Die Stube backt in die vorhandene Datei `wohnhaus_mensch_innen_ao_atlas.png` im `--ao`-Ordner (Kopie des Repo-Stands dorthin legen).

## Dateien je Volk

| Volk | Dateien in `neubau/` | Raeume in `raeume/` |
|---|---|---|
| Mensch | `wohnhaus_mensch_s45.py`, `_s45_masse.py`, `_s45_stube.py`, `wohnhaus_mensch_s5_hof.py` | `raeume_s45.py --volk=mensch` |
| Zwerg | `wohnhaus_zwerg_s45.py`, `_s45_masse.py`, `_s45_stube.py`, `_s45_teile.py`, `wohnhaus_zwerg_s5_hof.py` | `raeume_zwerg_s45.py` |
| Elb | `wohnhaus_elb_s45.py`, `_s45_masse.py`, `_s45_stube.py`, `_s45_teile.py`, `wohnhaus_elb_s5_hof.py`, `bild_elb_s45.py` | `raeume_elb_s45.py` |
| Halbling | `wohnhaus_halbling_s45.py`, `_s45_masse.py`, `_s45_stube.py`, `_s45_teile.py`, `wohnhaus_halbling_s5_hof.py` | `raum_verschieben.py` (Raum-GLB der Stufe 3 unveraendert verschoben, Versatz aus `wohnhaus_halbling_s45_masse.modul_versatz`) |

Die Raeume der Zwerge und Elben haben je ein eigenes Skript, weil `raeume_<volk>_s23.py` im `__main__`-Block arbeitet (Vorschlag: auf eine Funktion umstellen, dann genuegt `raeume_s45.py --volk=...`).
Die Raeume der Halblinge sind die GLB des Steinhauses, nur verschoben: `raum_verschieben.py --quelle=<wohnhaus_halbling_s3_g1_<raum>_innen.glb> --ziel=<datei> --dx=.. --dy=.. --dz=..`. Grund: Blender 5.2 legt die Smart-UV-Inseln anders an als
das Blender 4.5, mit dem die Zellen `hinterzimmer_s23` und `bibliothek_s23` der Raeume-Atlanten gebacken wurden; ein neu gebautes Modul passt dann nicht mehr zu den Zellen (`uv2_pruefung.py`: Verdeckung schwarz).
Alle Raeume nutzen diese vorhandenen Zellen (`--ohne-ao`).

## Die AO-Ebenen (Schritt 7)

`ao_atlas.json` hat je Volk die Gruppe `wohnhaus_<volk>_s45` (Zelle 0 Stadtpalais, Zelle 1 Stadthof) und in `wohnhaus_<volk>_innen` die Plaetze 12 und 13 (Wohnstuben).
`trimsheet_ebenen.py --array=haeuser --nur-ao` packt die vier neuen Atlanten als Ebenen 12 bis 15 von `haeuser_ao_ebenen.png` (Reihenfolge wie `Steinebenen.AoGruppen`: Mensch, Zwerg, Elb, Halbling),
`--array=innen --nur-ao` die geaenderten Innen-Atlanten.

## Wie ein anderes Volk sie benutzt

1. `wohnhaus_<volk>_s45_masse.py`: `STUFEN`-Tabelle (Platz, Front, Hauskoerper, Geschosshoehen, Achsen/Fenster, Stube, `modul`, Anbauten) wie die Mensch-Datei; Soll/Ist.
2. `wohnhaus_<volk>_s45.py`: wie `wohnhaus_mensch_s45.py` eine Klasse `Haus` mit eigenen Giebeln/Daechern aus `wohnhaus_s45_teile.py` (Beispiele: Zinnengiebel, Schildgiebel,
   Rundbogengiebel - `treppengiebel` ist der Ausgangspunkt, die Stufenbreiten gibt der Aufrufer), dann `B.huelle_schreiben(...)`. Trim-Blatt: `B.aussen_stoffe("trim_s3_<volk>")`.
3. Hof (Stufe 5): eigene Datei wie `wohnhaus_mensch_s5_hof.py`.
4. Stube: `wohnhaus_<volk>_s45_stube.py` nach dem Muster der Mensch-Stube (Moebel des Volkes aus `wohnhaus_<volk>_s23.py`).
5. Raeume: `raeume_s45.py --volk=<volk>` genuegt; es braucht nur `wohnhaus_<volk>_s45_masse.py` mit `modul_versatz(stufe, geschoss)` und die vorhandenen `raeume_<volk>_s23.py`.

Die Raummodule haben in jedem Haus **dieselben Fenster** (Paar zur Gasse bei Modul-x -0,62, ein Fenster rechts): Die Fenster der Huelle muessen dort liegen, wo
`wohnhaus_mensch_s45_masse.modul_fenster_welt()` sie nennt (Raum rechts vorn, rechtsbuendig).

## Regeln fuer alle Voelker

1. **Raummodule nur an freien Aussenwaenden.** Das Modul liegt rechts vorn, rechtsbuendig an der Innenseite der rechten Aussenwand und vorn an der Innenseite der Gassenwand; weder ein Torbau noch ein Anbau darf vor seinem Fenster (rechte Wand) stehen. Beim Stadthof deshalb: Haupthaus **rechts** im Platz, Torbau und Hof links (Mensch). Die Masse-Datei prueft es (`wohnhaus_mensch_s45_masse.soll_ist`).
2. **Masspruefung aus der GLB**: `python wohnhaus_<volk>_s45_masse.py --stufe=<4|5> --glb=<datei.glb>` liest den ganzen Umriss und die Hoehe aus der fertigen GLB (ohne Geruest/Leerstand) und prueft Platz und Kern-Blitzhoehe (+0,6 m).
3. **UV2 dicht packen**: `wohnhaus_s45_basis.ao_backen` packt die Inseln nach Smart UV Project noch einmal formschluessig und rotiert (`pack_islands`, Rand 0,0022); das hob die UV2-Dichte der Huelle von s4 139 / s5 98 auf 344 / 275 Bildpunkte je m2. Raeume behalten die alte UV2 (ihre AO-Zellen sind im Atlas gebacken). Danach immer `uv2_pruefung.py` laufen lassen:
   `blender -b --factory-startup --python tools/modelle/neubau/uv2_pruefung.py -- --glb=<datei> --texturen=<Ordner mit trim_s3_*.png und den Atlanten> [--blatt=innen_trim_s23 fuer die Stube]`.
4. **Keine deckungsgleichen Flaechen** (Pruefung 12): Boeden nicht in z = 0 (Gelaende backt schwarz: 2 cm hoeher), Mauerenden, Deckplatten und Dachenden nicht in einer Ebene mit der Nachbarflaeche, Dach endet 2 cm hinter der Aussenflaeche des Giebels.
5. Bauteile fuer die Kehle zwischen zwei Giebeln: `treppengiebel(..., ohne_fuss_seite=(links_nachbar, rechts_nachbar))` baut die Deckplatte ueber dem Spalt nur einmal; `sattel_dach(..., stirn_ende=(True, True))` schliesst die Dachenden (keine dunklen Traufkeile an den Ecken).
6. Skripte nicht mit `__pycache__` ausliefern (`sys.dont_write_bytecode = True` ist gesetzt).

## ao_atlas.json (Eintraege)

```
"wohnhaus_mensch_s45": { "datei": "wohnhaus_mensch_s45_ao_atlas.png", "kante": 2048, "zellen": 2, "plaetze": { "wohnhaus_mensch_s4_g1": 0, "wohnhaus_mensch_s5_g1": 1 } }
"wohnhaus_mensch_innen" (vorhanden): plaetze + "wohnhaus_mensch_s4_g1": 12, "wohnhaus_mensch_s5_g1": 13      (512er-Zellen, Gruppe wie NeubauGruppe sie fuer *_g1_innen liefert, keine Codeaenderung)
```
Die Ebenen der vier Voelker stehen in `haeuser_ao_ebenen.png` (siehe oben).
