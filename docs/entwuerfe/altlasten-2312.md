# Altlasten im Repository (Stand 23.12.2026)

Nur eine Liste. **Nichts wurde gelöscht, verschoben oder geändert.** Grundlage: `origin/main` 6ca91587. Git-LFS wird nicht genutzt (keine `filter=lfs` in `.gitattributes`, `git lfs ls-files` leer); alle Größen sind echte Dateigrößen (1 MB = 1 Mio. Bytes).

## Zusammenfassung

Das Spiel schleppt vor allem **Bauvorlagen** mit: Texturblätter, aus denen Skripte die fertigen Texturen zusammensetzen. Sie liegen im Spielordner, das Spiel lädt sie nie, der Export nimmt aber „alle Ressourcen“ mit (`export_filter="all_resources"`, keine `.gdignore`). Wirklich tote Spieldateien sind dagegen wenige. Gemessen ist die Größe der Quelldateien; Godot wandelt Bilder beim Import um, darum ist die Ersparnis im fertigen Spiel **nicht gemessen** (kein Export gebaut).

| Gruppe | Zahl | MB | Sicherheit |
|---|---|---|---|
| A: Bauvorlagen-Texturen in `game/assets` (im Export) | 121 Dateien | 321,9 | Spiel lädt sie nicht: sicher; löschen: nein, Skripte und Tests brauchen sie |
| B: nicht mehr eingebundene Modelle, Shader, Flammenbilder, 1 Szene | 13 Dateien | 12,1 | sicher bis wahrscheinlich |
| C: nur per Startoption, Vorrat, Vorbereitetes, alte Modelle | 22 Dateien | 10,0 | unklar, nicht vorgeschlagen |
| D: Methoden ohne Aufrufer (`src/`, `game/scripts`) | 37 Methoden | - | wahrscheinlich |
| E: Doku und Werkzeuge mit toten Verweisen | siehe unten | - | sicher |
| F: Entwicklungsbilder in `docs/` ohne Nennung des Dateinamens (nicht im Spiel) | 499 Dateien | 367 | unklar |

### Vorschlag: fünf Gruppen, einzeln freizugeben

1. **Reste löschen** (12 MB, fast ohne Risiko): `schmied_s1.glb`, `schmied_s1_gerade.glb`, `flamme_fenster_leicht.*`, `flamme_wild_leicht.*`, `verkohlt.gdshader`; nach kurzer Sichtprüfung auch `bank_4.glb`, `bank_6.glb`, `Feuer.tscn`. Der sichere Teil sind rund 12,0 MB. Die drei Shader mit Tests (`brunnenwasser`, `brunnenstrahl`, `haar_strand_sb`) nur zusammen mit ihren Tests.
2. **Bauvorlagen aus dem Export nehmen** (Gruppe A, größter Nutzen): nicht löschen. Entweder `exclude_filter` in beiden Export-Vorlagen oder Umzug nach `tools/`. Empfehlung: zuerst `exclude_filter` (kein Skript- und Testpfad ändert sich), dann Export bauen und Größe messen.
3. **Toten Code entfernen** (Gruppe D), Bereich für Bereich durch die zuständigen Mitglieder, mit Testlauf.
4. **Doku und Werkzeugkommentare berichtigen** (Gruppe E), ohne Risiko.
5. **Entwicklungsbilder in `docs/` ausdünnen** (Gruppe F): spart Platz im Arbeitsverzeichnis, aber **nicht** in der Git-Historie (`.git` ist 2,4 GB). Nur, wenn der Nutzer die alten Vergleichsbilder nicht mehr braucht.

## Vorgehen (damit man es nachprüfen kann)

Die Suchskripte sind nicht eingecheckt. Weg:

1. Alle Dateien aus `git ls-files`; bei Assets ohne `.import`, `.uid`, `.md`, `.txt`.
2. Suchtext: `.cs`, `.gd`, `.tscn`, `.tres`, `.gdshader(inc)`, `.json`, `project.godot` aus `game/` und `src/` (Kommentare bei C#, Shadern und GDScript entfernt), dazu die externen Verweise (`uri`) aus jeder GLB. `.import`-Dateien geprüft: keine verweist auf eine fremde Datei.
3. Treffer nach Dateiname, Pfad oder Namensstamm. Alle Dateien ohne Treffer und alle, die nur über den Stamm getroffen wurden, je Ordner gegen den Ladeweg geprüft (zusammengesetzte Namen nachgebildet).
4. Gegenprobe: dieselbe Suche und dieselbe Nachbildung finden die benutzten Nachbarn, z. B. `haeuser_ebenen_albedo.png`, `schmied_s1_flach`, `flamme_wild`, `bank_1`, `bruecke_ebenen_*`, alle 79 Frisurenkarten, alle 94 Bartdateien, alle 130 Katalogbilder.
5. Code: je Methodenname die Vorkommen in allen `.cs`, `.gd`, `.tscn`, `.tres` gezählt (ohne Kommentare). Grenzen: gleichnamige Methoden in zwei Klassen verdecken einander (es kann also mehr geben); Aufrufe über zusammengesetzte Namen würde die Suche nicht sehen.

## Ladewege je Ordner unter `game/assets`

| Ordner | Wie geladen | Ergebnis |
|---|---|---|
| `audio/musik` | Liste `daten/musik.json` + `Musikspieler.Ordner` | alle benutzt |
| `audio/umgebung` (Schichten, Rufe, Glocken, Karren) | Namen aus `KlangUmgebungModell` als `<Datei>_1..n`, `gespraeche.json` bzw. Voreinstellung; `KlangKarren`, `KlangSturmlaeuten` | alle benutzt |
| `audio/stimmen` | `daten/ansagen.json` | alle benutzt |
| `audio/geraeusche/oberflaeche` | Tabelle in `KlangOberflaeche`; der Entwicklerreiter listet zusätzlich den ganzen Ordner | alle benutzt |
| `modelle/gebaeude`, `neubau`, `fuellhaus`, `zeilen` | `Modell("<pfad>")`; Namen aus `katalog.json`, `wohnhaus_<volk>_s<stufe>_g<form>[_raum]_innen`, `Fuellhaeuser.Art` + `_lod0..2`, `zeile_<volk>_s<n>` | Reste in B und C |
| `modelle/figuren` (`koerper`, `probe`, `geleit`, `versehrung`, `koepfe`) | `Modell(...)` mit Art/Volk; Köpfe über `editor_koepfe.json`, `_v6_kiefer.json` per Namenstausch | `figur_*.glb` siehe C; Kopf-JSON siehe unten |
| `modelle/figuren/baerte`, `frisuren` | `haar_baerte.json` (`ordner` + `dateimuster` mit `{teil}`), `haar_frisuren.json`, `frisuren/karten/<id>.karte.gz`, `baerte/vorschau/<id>` | alle benutzt |
| `modelle/innen`, `natur`, `felsen_lithi`, `props`, `tiere`, `umland`, `wasser`, `karren`, `requisiten`, `kulisse`, `bruecke`, `zeiger` | `Modell(...)` bzw. Literale, Listen in `katalog.json`, `restflaechen.json`, `innen_props.json`, `berge.json` | `fuellung_garten` siehe C |
| `modelle/oberflaeche` | `oberflaeche/buch_<art>`, `oberflaeche/<kartentisch|geldtruhe>`, Briefe und Rolle als Literal; die PNG daneben sind von Godot aus den GLB ausgepackt | `siegelstempel` siehe C |
| `oberflaeche/portraets` | `<volk>/<mann|frau>_<0..4>_<alter>_<kleidung>[_haar|_augen|_zu]` | alle erreichbar (siehe Hinweise) |
| `oberflaeche/icons`, `katalog`, `lebensweise`, `zuege`, `zeiger`, `geheimnisse`, `karten`, `wetter` | Name aus Ware, Einrichtung, Baustein, Knoten, Zug, Hand, Art, Karte, Wetterlage | alle benutzt |
| `oberflaeche/zunftlade`, `hinterzimmer`, `ratsbaum`, `ladebilder`, `schriften` | `.tres`-Themen und Literale | alle benutzt |
| `shader` | `GD.Load` mit Literal, `#include`, `daten/editor_koepfe.json` (`hautfarbe_v2`), Test-Szenen | Reste in B |
| `texturen/neubau` | `NeubauTextur(<blatt> + "_albedo.png" ...)`, `Vorladen.cs`, `Steinebenen` | Rest ist A |
| übrige `texturen` | Literale; `felswand_*{Fassung}`, `bodenfleck_<art>_<gross|klein>`, `flamme_<name>`, `kleidung/<teil>` | Reste in A, B, C |

`game/daten` und `game/karten`: alle JSON werden gelesen (Karten per `DirAccess` über den ganzen Ordner).

## Was im exportierten Spiel unnötig mitgeht

- Gruppe A (321,9 MB Quelldateien) und Gruppe B (12,1 MB).
- Test-Szenen `Baumtest`, `Felstest`, `Feuertest`, `Haartest`, `Rauchtest`, `Wassertest` und `test/flamefx_vorrat.tscn` samt Skripten (klein; die ersten sechs sind per Startoption erreichbar, also Absicht oder nicht: Frage an den Nutzer).
- `shader/vorrat/flamefx` (nur für die Vorschauszene), `shader/realistisches_wasser/Water_Original.gdshader` (Referenzfassung; Lizenzbeleg, nicht löschen).
- Die `export_filter`-Einstellung schließt nur `addons/ultimate_imposters/*` und `privat/fernbaeume/*` aus. Ob die 108 Kopf-JSON ohne `_kiefer` mitgehen, ist unklar (`include_filter` nennt nur `_kiefer`).

## Nicht als unbenutzt gezählt (Hinweise)

- **Alte Figuren und Innenräume** (`modelle/innen`, `figuren/figur_*`, alte Außenmodelle): eigener Auftrag.
- **Alte Warensymbole** (`oberflaeche/icons`) und **Fenstertexturen**: werden ersetzt; derzeit alle geladen.
- **Gemalte Porträts Erwachsener**: Nur noch Rückfall, wenn kein 3D-Kopf möglich ist (`PortraetAnzeige.KopfZeigen`, TressFX fehlt); Kinder bleiben gemalt. Wegfall erst, wenn die 3D-Köpfe überall gehen.
- **Lizenzdateien, HERKUNFT.md, Testdaten** (`tests/`, Spielstände, Kartenvorlagen).

## A: Bauvorlagen im Spielordner

| Block | Zahl | MB | Sicherheit (Spiel lädt nicht) | Beleg | Folge beim Löschen |
|---|---|---|---|---|---|
| AO-Atlanten Wohnhäuser | 26 | 33.5 | sicher | `Steinebenen`/`NeubauStoff` laden nur `*_ao_ebenen` | Bau-Skripte für die AO-Ebenen brauchen sie |
| AO-Atlanten Häuserzeilen | 12 | 13.8 | sicher | geladen wird nur `zeilen_ao_ebenen.png` | **Test bricht** (`ZeilenplanTests` verlangt die Dateien); `zeile_ao_ebenen.py` |
| Trim-Blätter außen (ohne `trim_s2_albedo/normal`) | 34 | 111.0 | sicher | geladen wird `haeuser_ebenen_*`; `NeubauBlatt` nur für Rathaus/Dom direkt | Quelle für `trimsheet_ebenen.py`; `SteinebenenTests` liest `trim_albedo.png` |
| Trim-Blätter innen | 36 | 128.5 | sicher | geladen wird `innen_ebenen_*` | Quelle für die Innen-Arrays (`trimsheet_ebenen.py`, `raeume_trimsheet*.py`) |
| `trim_k2_*` | 3 | 9.4 | sicher | kein Name in `game/` | `trimsheet_k2.py`, `ebene_k2_band.py` |
| `rathaus_trim_*` | 3 | 9.3 | sicher | außen lädt `RathausStoff` `rathaus_ebenen_*` | Quelle für die Rathaus-Arrays (`rathaus_trimsheet.py`) |
| `strohdach_tripo_albedo*.jpg` | 2 | 2.3 | sicher | kein Name in `game/` | `tripo_dach_v*.py` |
| `texturen/bruecke/bruecke_trim_*` | 3 | 8.3 | sicher | `Stadtansicht.Klappbruecke.cs` lädt `bruecke_ebenen_*` und den AO-Atlas | `klappbruecke*.py` lesen sie |
| `texturen/boden.png` | 1 | 4.7 | sicher | kein Name in `game/`; Spiel lädt `texturen/boden/*.webp` | `bodentexturen_blender.py` nutzt sie als Vergleichsbild, `natur_boden.py` |
| `texturen/modelle/ziehbrunnen_atlas.png` | 1 | 1.1 | sicher | `ZiehbrunnenStoff()` nutzt die Rathaus-Arrays („Kein eigener Texturatlas“) | `ziehbrunnen.py` schreibt sie |

Jede Datei mit Protokollzeile:

```
game/assets/texturen/boden.png  4.70 MB  Z. 791 `game/assets/texturen/boden.png`
game/assets/texturen/bruecke/bruecke_trim_albedo.png  2.26 MB  Z. 796 `game/assets/texturen/bruecke/bruecke_trim_*.png`
game/assets/texturen/bruecke/bruecke_trim_normal.png  2.89 MB  Z. 796 `game/assets/texturen/bruecke/bruecke_trim_*.png`
game/assets/texturen/bruecke/bruecke_trim_orm.png  3.16 MB  Z. 796 `game/assets/texturen/bruecke/bruecke_trim_*.png`
game/assets/texturen/modelle/ziehbrunnen_atlas.png  1.11 MB  Z. 825 `game/assets/texturen/modelle/ziehbrunnen_atlas.png`
game/assets/texturen/neubau/innen_trim_albedo.png  2.89 MB  Z. 827 `game/assets/texturen/neubau/*trim_*.png`
game/assets/texturen/neubau/innen_trim_elb_albedo.png  3.65 MB  Z. 867 `game/assets/texturen/neubau/{trim,innen_trim}_elb_*.png`
game/assets/texturen/neubau/innen_trim_elb_normal.png  4.37 MB  Z. 867 `game/assets/texturen/neubau/{trim,innen_trim}_elb_*.png`
game/assets/texturen/neubau/innen_trim_elb_orm.png  3.53 MB  Z. 867 `game/assets/texturen/neubau/{trim,innen_trim}_elb_*.png`
game/assets/texturen/neubau/innen_trim_halbling_albedo.png  3.81 MB  Z. 868 `game/assets/texturen/neubau/{trim,innen_trim}_halbling_*.png`
game/assets/texturen/neubau/innen_trim_halbling_normal.png  3.74 MB  Z. 868 `game/assets/texturen/neubau/{trim,innen_trim}_halbling_*.png`
game/assets/texturen/neubau/innen_trim_halbling_orm.png  2.92 MB  Z. 868 `game/assets/texturen/neubau/{trim,innen_trim}_halbling_*.png`
game/assets/texturen/neubau/innen_trim_normal.png  4.27 MB  Z. 827 `game/assets/texturen/neubau/*trim_*.png`
game/assets/texturen/neubau/innen_trim_orm.png  3.48 MB  Z. 827 `game/assets/texturen/neubau/*trim_*.png`
game/assets/texturen/neubau/innen_trim_s23_albedo.png  3.26 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/innen_trim_s23_elb_albedo.png  4.38 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/innen_trim_s23_elb_normal.png  4.25 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/innen_trim_s23_elb_orm.png  3.61 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/innen_trim_s23_halbling_albedo.png  4.16 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/innen_trim_s23_halbling_normal.png  3.61 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/innen_trim_s23_halbling_orm.png  3.01 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/innen_trim_s23_normal.png  3.97 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/innen_trim_s23_orm.png  3.39 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/innen_trim_s23_zwerg_albedo.png  2.99 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/innen_trim_s23_zwerg_normal.png  4.27 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/innen_trim_s23_zwerg_orm.png  3.36 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/innen_trim_zwerg_albedo.png  2.63 MB  Z. 828 `game/assets/texturen/neubau/*trim_zwerg_*.png`
game/assets/texturen/neubau/innen_trim_zwerg_normal.png  4.45 MB  Z. 828 `game/assets/texturen/neubau/*trim_zwerg_*.png`
game/assets/texturen/neubau/innen_trim_zwerg_orm.png  3.35 MB  Z. 828 `game/assets/texturen/neubau/*trim_zwerg_*.png`
game/assets/texturen/neubau/raeume_innen_trim_albedo.png  3.31 MB  Z. 837 `game/assets/texturen/neubau/raeume_innen_trim_*.png`
game/assets/texturen/neubau/raeume_innen_trim_elb_albedo.png  4.08 MB  Z. 838 `game/assets/texturen/neubau/raeume_innen_trim_elb_*.png`
game/assets/texturen/neubau/raeume_innen_trim_elb_normal.png  3.73 MB  Z. 838 `game/assets/texturen/neubau/raeume_innen_trim_elb_*.png`
game/assets/texturen/neubau/raeume_innen_trim_elb_orm.png  3.46 MB  Z. 838 `game/assets/texturen/neubau/raeume_innen_trim_elb_*.png`
game/assets/texturen/neubau/raeume_innen_trim_halbling_albedo.png  3.97 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/raeume_innen_trim_halbling_normal.png  3.01 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/raeume_innen_trim_halbling_orm.png  2.48 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/raeume_innen_trim_normal.png  3.51 MB  Z. 837 `game/assets/texturen/neubau/raeume_innen_trim_*.png`
game/assets/texturen/neubau/raeume_innen_trim_orm.png  3.32 MB  Z. 837 `game/assets/texturen/neubau/raeume_innen_trim_*.png`
game/assets/texturen/neubau/raeume_innen_trim_zwerg_albedo.png  3.29 MB  Z. 839 `game/assets/texturen/neubau/raeume_innen_trim_zwerg_*.png`
game/assets/texturen/neubau/raeume_innen_trim_zwerg_normal.png  3.67 MB  Z. 839 `game/assets/texturen/neubau/raeume_innen_trim_zwerg_*.png`
game/assets/texturen/neubau/raeume_innen_trim_zwerg_orm.png  3.31 MB  Z. 839 `game/assets/texturen/neubau/raeume_innen_trim_zwerg_*.png`
game/assets/texturen/neubau/rathaus_trim_albedo.png  2.34 MB  Z. 841 `game/assets/texturen/neubau/rathaus*trim_*.png`
game/assets/texturen/neubau/rathaus_trim_normal.png  3.83 MB  Z. 841 `game/assets/texturen/neubau/rathaus*trim_*.png`
game/assets/texturen/neubau/rathaus_trim_orm.png  3.13 MB  Z. 841 `game/assets/texturen/neubau/rathaus*trim_*.png`
game/assets/texturen/neubau/strohdach_tripo_albedo.jpg  1.31 MB  Z. 845 `game/assets/texturen/neubau/strohdach_tripo_albedo.jpg`
game/assets/texturen/neubau/strohdach_tripo_albedo_v3d.jpg  0.96 MB  Z. 846 `game/assets/texturen/neubau/strohdach_tripo_albedo_v3d.jpg`
game/assets/texturen/neubau/trim_albedo.png  2.89 MB  Z. 827 `game/assets/texturen/neubau/*trim_*.png`
game/assets/texturen/neubau/trim_elb_albedo.png  4.24 MB  Z. 867 `game/assets/texturen/neubau/{trim,innen_trim}_elb_*.png`
game/assets/texturen/neubau/trim_elb_normal.png  3.33 MB  Z. 867 `game/assets/texturen/neubau/{trim,innen_trim}_elb_*.png`
game/assets/texturen/neubau/trim_elb_orm.png  2.94 MB  Z. 867 `game/assets/texturen/neubau/{trim,innen_trim}_elb_*.png`
game/assets/texturen/neubau/trim_halbling_albedo.png  3.77 MB  Z. 868 `game/assets/texturen/neubau/{trim,innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_halbling_normal.png  3.70 MB  Z. 868 `game/assets/texturen/neubau/{trim,innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_halbling_orm.png  2.87 MB  Z. 868 `game/assets/texturen/neubau/{trim,innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_k2_albedo.png  3.24 MB  Z. 847 `game/assets/texturen/neubau/trim_k2_*.png`
game/assets/texturen/neubau/trim_k2_normal.png  3.50 MB  Z. 847 `game/assets/texturen/neubau/trim_k2_*.png`
game/assets/texturen/neubau/trim_k2_orm.png  2.67 MB  Z. 847 `game/assets/texturen/neubau/trim_k2_*.png`
game/assets/texturen/neubau/trim_normal.png  4.01 MB  Z. 827 `game/assets/texturen/neubau/*trim_*.png`
game/assets/texturen/neubau/trim_orm.png  3.24 MB  Z. 827 `game/assets/texturen/neubau/*trim_*.png`
game/assets/texturen/neubau/trim_s2_elb_albedo.png  3.84 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/trim_s2_elb_normal.png  4.33 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/trim_s2_elb_orm.png  3.85 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/trim_s2_halbling_albedo.png  3.05 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_s2_halbling_normal.png  3.24 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_s2_halbling_orm.png  2.69 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_s2_orm.png  3.08 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/trim_s2_zwerg_albedo.png  2.48 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/trim_s2_zwerg_normal.png  4.13 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/trim_s2_zwerg_orm.png  3.15 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/trim_s3_albedo.png  2.63 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/trim_s3_elb_albedo.png  3.76 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/trim_s3_elb_normal.png  4.27 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/trim_s3_elb_orm.png  3.80 MB  Z. 870 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_elb_*.png`
game/assets/texturen/neubau/trim_s3_halbling_albedo.png  2.77 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_s3_halbling_normal.png  2.95 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_s3_halbling_orm.png  1.82 MB  Z. 872 `game/assets/texturen/neubau/{trim_s3,trim_s2,innen_trim_s23,raeume_innen_trim}_halbling_*.png`
game/assets/texturen/neubau/trim_s3_normal.png  3.31 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/trim_s3_orm.png  2.78 MB  Z. 869 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_*.png`
game/assets/texturen/neubau/trim_s3_zwerg_albedo.png  2.41 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/trim_s3_zwerg_normal.png  4.07 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/trim_s3_zwerg_orm.png  2.91 MB  Z. 871 `game/assets/texturen/neubau/{trim_s2,trim_s3,innen_trim_s23}_zwerg_*.png`
game/assets/texturen/neubau/trim_zwerg_albedo.png  3.23 MB  Z. 828 `game/assets/texturen/neubau/*trim_zwerg_*.png`
game/assets/texturen/neubau/trim_zwerg_normal.png  3.08 MB  Z. 828 `game/assets/texturen/neubau/*trim_zwerg_*.png`
game/assets/texturen/neubau/trim_zwerg_orm.png  2.35 MB  Z. 828 `game/assets/texturen/neubau/*trim_zwerg_*.png`
game/assets/texturen/neubau/wohnhaus_elb_ao_atlas.png  1.94 MB  Z. 849 `game/assets/texturen/neubau/wohnhaus_elb_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_elb_innen_ao_atlas.png  1.84 MB  Z. 850 `game/assets/texturen/neubau/wohnhaus_elb_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_elb_raeume_innen_ao_atlas.png  0.34 MB  Z. 852 `game/assets/texturen/neubau/wohnhaus_elb_{s2,s3,raeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_elb_s2_ao_atlas.png  1.92 MB  Z. 852 `game/assets/texturen/neubau/wohnhaus_elb_{s2,s3,raeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_elb_s3_ao_atlas.png  1.94 MB  Z. 852 `game/assets/texturen/neubau/wohnhaus_elb_{s2,s3,raeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_elb_s45_ao_atlas.png  0.93 MB  Z. 851 `game/assets/texturen/neubau/wohnhaus_elb_s45_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_halbling_ao_atlas.png  1.96 MB  Z. 853 `game/assets/texturen/neubau/wohnhaus_halbling_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_halbling_innen_ao_atlas.png  2.34 MB  Z. 854 `game/assets/texturen/neubau/wohnhaus_halbling_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_halbling_raeume_innen_ao_atlas.png  0.66 MB  Z. 855 `game/assets/texturen/neubau/wohnhaus_halbling_raeume_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_halbling_s2_ao_atlas.png  1.90 MB  Z. 857 `game/assets/texturen/neubau/wohnhaus_halbling{_s2,_s3}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_halbling_s3_ao_atlas.png  1.90 MB  Z. 857 `game/assets/texturen/neubau/wohnhaus_halbling{_s2,_s3}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_halbling_s45_ao_atlas.png  0.91 MB  Z. 856 `game/assets/texturen/neubau/wohnhaus_halbling_s45_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_ao_atlas.png  0.76 MB  Z. 848 `game/assets/texturen/neubau/wohnhaus_*_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_dachraeume_innen_ao_atlas.png  0.16 MB  Z. 858 `game/assets/texturen/neubau/wohnhaus_mensch_dachraeume_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_innen_ao_atlas.png  0.27 MB  Z. 859 `game/assets/texturen/neubau/wohnhaus_mensch_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_raeume_innen_ao_atlas.png  0.67 MB  Z. 860 `game/assets/texturen/neubau/wohnhaus_mensch_raeume_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_s2_ao_atlas.png  1.91 MB  Z. 848 `game/assets/texturen/neubau/wohnhaus_*_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_s3_ao_atlas.png  1.90 MB  Z. 848 `game/assets/texturen/neubau/wohnhaus_*_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_mensch_s45_ao_atlas.png  0.93 MB  Z. 861 `game/assets/texturen/neubau/wohnhaus_mensch_s45_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_ao_atlas.png  0.77 MB  Z. 864 `game/assets/texturen/neubau/wohnhaus_zwerg{,_s2,_s3,_raeume_innen,_dachraeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_dachraeume_innen_ao_atlas.png  0.16 MB  Z. 864 `game/assets/texturen/neubau/wohnhaus_zwerg{,_s2,_s3,_raeume_innen,_dachraeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_innen_ao_atlas.png  1.84 MB  Z. 862 `game/assets/texturen/neubau/wohnhaus_zwerg_innen_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_raeume_innen_ao_atlas.png  0.67 MB  Z. 864 `game/assets/texturen/neubau/wohnhaus_zwerg{,_s2,_s3,_raeume_innen,_dachraeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_s2_ao_atlas.png  1.91 MB  Z. 864 `game/assets/texturen/neubau/wohnhaus_zwerg{,_s2,_s3,_raeume_innen,_dachraeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_s3_ao_atlas.png  1.88 MB  Z. 864 `game/assets/texturen/neubau/wohnhaus_zwerg{,_s2,_s3,_raeume_innen,_dachraeume_innen}_ao_atlas.png`
game/assets/texturen/neubau/wohnhaus_zwerg_s45_ao_atlas.png  1.02 MB  Z. 863 `game/assets/texturen/neubau/wohnhaus_zwerg_s45_ao_atlas.png`
game/assets/texturen/neubau/zeile_elb_s1_ao_atlas.png  1.03 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_elb_s2_ao_atlas.png  1.22 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_elb_s3_ao_atlas.png  1.08 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_halbling_s1_ao_atlas.png  1.22 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_halbling_s2_ao_atlas.png  1.20 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_halbling_s3_ao_atlas.png  0.96 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_mensch_s1_ao_atlas.png  1.28 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_mensch_s2_ao_atlas.png  1.20 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_mensch_s3_ao_atlas.png  1.23 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_zwerg_s1_ao_atlas.png  1.04 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_zwerg_s2_ao_atlas.png  1.22 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
game/assets/texturen/neubau/zeile_zwerg_s3_ao_atlas.png  1.15 MB  Z. 865 `game/assets/texturen/neubau/zeile_*_ao_atlas.png`
```

## B: nicht mehr eingebunden

| Pfad | Größe | Sicherheit | Beleg | Folge beim Löschen | Protokoll |
|---|---|---|---|---|---|
| `game/assets/modelle/gebaeude/neubau/schmied_s1.glb` | 4.15 MB | sicher | Kommentar `Stadtansicht.Modelle.cs:390` („werden nicht genutzt“); `Schmiedmodell.cs` nennt nur `_flach` und `s2` | `tools/modelle/schmied_s1/sicht.py`, `pruefen.py` lesen eine gleichnamige Ausgabedatei (nicht diese); Spiel unberührt | Z. 464 `game/assets/modelle/gebaeude/neubau/schmied_s1.glb` |
| `game/assets/modelle/gebaeude/neubau/schmied_s1_gerade.glb` | 4.19 MB | sicher | derselbe Kommentar; kein Literal in Code, Daten, Tests, tools | nichts | Z. 466 `game/assets/modelle/gebaeude/neubau/schmied_s1_gerade.glb` |
| `game/assets/modelle/gebaeude/neubau/kirchenmoebel/bank_4.glb` | 58.4 kB | wahrscheinlich | `dom_koeln_aufstellung.json` (einzige Quelle für `Modell(DomKoelnMoebel + prop)`) nennt nur `bank_1`, `bank_2` | nichts; das Skript der Möbel erzeugt sie evtl. wieder | Z. 445 `game/assets/modelle/gebaeude/neubau/kirchenmoebel/bank_4.glb` |
| `game/assets/modelle/gebaeude/neubau/kirchenmoebel/bank_6.glb` | 57.8 kB | wahrscheinlich | `dom_koeln_aufstellung.json` (einzige Quelle für `Modell(DomKoelnMoebel + prop)`) nennt nur `bank_1`, `bank_2` | nichts; das Skript der Möbel erzeugt sie evtl. wieder | Z. 446 `game/assets/modelle/gebaeude/neubau/kirchenmoebel/bank_6.glb` |
| `game/assets/texturen/feuer/flamme_fenster_leicht.json` | 1.6 kB | sicher | `Feuer.cs:433` bildet nur `ruhig`, `wild`, `fenster`, `dach[_leicht|_leicht2]`; keine Startoption für diese zwei | nichts; `tools/feuer/flammen_sim.py` kann sie neu schreiben | Z. 807 `game/assets/texturen/feuer/flamme_{wild_leicht,fenster_leicht,dach_leicht,dach_leicht2}.{json,png}` |
| `game/assets/texturen/feuer/flamme_fenster_leicht.png` | 1.88 MB | sicher | `Feuer.cs:433` bildet nur `ruhig`, `wild`, `fenster`, `dach[_leicht|_leicht2]`; keine Startoption für diese zwei | nichts; `tools/feuer/flammen_sim.py` kann sie neu schreiben | Z. 807 `game/assets/texturen/feuer/flamme_{wild_leicht,fenster_leicht,dach_leicht,dach_leicht2}.{json,png}` |
| `game/assets/texturen/feuer/flamme_wild_leicht.json` | 1.6 kB | sicher | `Feuer.cs:433` bildet nur `ruhig`, `wild`, `fenster`, `dach[_leicht|_leicht2]`; keine Startoption für diese zwei | nichts; `tools/feuer/flammen_sim.py` kann sie neu schreiben | Z. 807 `game/assets/texturen/feuer/flamme_{wild_leicht,fenster_leicht,dach_leicht,dach_leicht2}.{json,png}` |
| `game/assets/texturen/feuer/flamme_wild_leicht.png` | 1.75 MB | sicher | `Feuer.cs:433` bildet nur `ruhig`, `wild`, `fenster`, `dach[_leicht|_leicht2]`; keine Startoption für diese zwei | nichts; `tools/feuer/flammen_sim.py` kann sie neu schreiben | Z. 807 `game/assets/texturen/feuer/flamme_{wild_leicht,fenster_leicht,dach_leicht,dach_leicht2}.{json,png}` |
| `game/assets/shader/verkohlt.gdshader` | 1.7 kB | sicher | kein Laden in `game/scripts`, `scenes`, `daten`; Protokoll vermerkt „nicht mehr eingebunden“; ersetzt durch `verkohlt_schicht.gdshader` | nichts (Doku `architektur/stadtplan.md` nennt ihn noch) | Z. 789 `game/assets/shader/{brand_gemein.gdshaderinc,brand_wand.gdshader,verkohlt.gdshader}` |
| `game/assets/shader/brunnenstrahl.gdshader` | 1.5 kB | wahrscheinlich | kein Laden im Spiel; `Stadtansicht.Brunnen.cs` blendet die alten Wasser-Netze aus (Ziehbrunnen ersetzt Marktbrunnen) | **Test bricht:** `MarktbrunnenTests` liest beide Dateien | Z. 747 `game/assets/shader/*` |
| `game/assets/shader/brunnenwasser.gdshader` | 2.8 kB | wahrscheinlich | kein Laden im Spiel; `Stadtansicht.Brunnen.cs` blendet die alten Wasser-Netze aus (Ziehbrunnen ersetzt Marktbrunnen) | **Test bricht:** `MarktbrunnenTests` liest beide Dateien | Z. 747 `game/assets/shader/*` |
| `game/assets/shader/haar_strand_sb.gdshader` | 20.9 kB | wahrscheinlich | `HaarBart.gd` lädt nur `haar_strand.gdshader`; `_sb` nur in Kommentar und Test | **Test bricht:** `HaarShaderTests` | Z. 778 `game/assets/shader/haar_{strand_sb,decal,zopf,zopf_strang,zopf_kern,zopf_leder,mundraum}.gdshader` |
| `game/scenes/feuer/Feuer.tscn` | 0.2 kB | wahrscheinlich | kein `.cs`/`.tscn` nennt die Szene (nur Archivdoku) | nichts im Spiel; evtl. als Editor-Hilfe gedacht | (keine) |

## C: unklar, vorbereitet oder nur per Option (nicht vorgeschlagen)

| Pfad | Größe | Sicherheit | Beleg | Folge beim Löschen | Protokoll |
|---|---|---|---|---|---|
| `game/assets/texturen/feuer/flamme_dach.json` | 1.6 kB | unklar | nur mit `--feuerdach=alt` bzw. `leicht` (Standard `leicht2`) | Vergleichsoptionen fallen weg (Rückfall auf `wild`) | Z. 805 `game/assets/texturen/feuer/flamme_{fenster,dach}.{json,png}` |
| `game/assets/texturen/feuer/flamme_dach.png` | 2.43 MB | unklar | nur mit `--feuerdach=alt` bzw. `leicht` (Standard `leicht2`) | Vergleichsoptionen fallen weg (Rückfall auf `wild`) | Z. 805 `game/assets/texturen/feuer/flamme_{fenster,dach}.{json,png}` |
| `game/assets/texturen/feuer/flamme_dach_leicht.json` | 1.6 kB | unklar | nur mit `--feuerdach=alt` bzw. `leicht` (Standard `leicht2`) | Vergleichsoptionen fallen weg (Rückfall auf `wild`) | Z. 807 `game/assets/texturen/feuer/flamme_{wild_leicht,fenster_leicht,dach_leicht,dach_leicht2}.{json,png}` |
| `game/assets/texturen/feuer/flamme_dach_leicht.png` | 2.06 MB | unklar | nur mit `--feuerdach=alt` bzw. `leicht` (Standard `leicht2`) | Vergleichsoptionen fallen weg (Rückfall auf `wild`) | Z. 807 `game/assets/texturen/feuer/flamme_{wild_leicht,fenster_leicht,dach_leicht,dach_leicht2}.{json,png}` |
| `game/assets/modelle/gebaeude/neubau/wohnhaus_mensch_s1_g1_bibliothek_innen.glb` | 0.26 MB | unklar | Stufe 1 hat laut Kern keinen Raum; erreichbar nur mit `--neubauraeume`; zugleich Rückfallname `NeubauWohnhaus` in `WohnraumHaus()` | Option zeigt nichts mehr | Z. 516 `game/assets/modelle/gebaeude/neubau/wohnhaus_mensch_s1_g1_{hinterzimmer,bibliothek}_innen.glb` |
| `game/assets/modelle/gebaeude/neubau/wohnhaus_mensch_s1_g1_hinterzimmer_innen.glb` | 0.23 MB | unklar | Stufe 1 hat laut Kern keinen Raum; erreichbar nur mit `--neubauraeume`; zugleich Rückfallname `NeubauWohnhaus` in `WohnraumHaus()` | Option zeigt nichts mehr | Z. 516 `game/assets/modelle/gebaeude/neubau/wohnhaus_mensch_s1_g1_{hinterzimmer,bibliothek}_innen.glb` |
| `game/assets/modelle/oberflaeche/siegelstempel.glb` | 0.11 MB | unklar (vorbereitet) | kein Ladeweg (`Modell($"oberflaeche/{art}")` kennt nur Kartentisch, Geldtruhe); `docs/bereiche/darstellung.md:330`: „vorerst nicht im Spiel“ (Nutzer) | fehlt beim späteren Einbau | Z. 650 `game/assets/modelle/oberflaeche/siegelstempel.glb` |
| `game/assets/modelle/oberflaeche/siegelstempel_abdruck.png` | 0.4 kB | unklar (vorbereitet) | kein Ladeweg (`Modell($"oberflaeche/{art}")` kennt nur Kartentisch, Geldtruhe); `docs/bereiche/darstellung.md:330`: „vorerst nicht im Spiel“ (Nutzer) | fehlt beim späteren Einbau | Z. 651 `game/assets/modelle/oberflaeche/siegelstempel_{abdruck,holz,messing,urkunde}.png` |
| `game/assets/modelle/oberflaeche/siegelstempel_holz.png` | 4.4 kB | unklar (vorbereitet) | kein Ladeweg (`Modell($"oberflaeche/{art}")` kennt nur Kartentisch, Geldtruhe); `docs/bereiche/darstellung.md:330`: „vorerst nicht im Spiel“ (Nutzer) | fehlt beim späteren Einbau | Z. 651 `game/assets/modelle/oberflaeche/siegelstempel_{abdruck,holz,messing,urkunde}.png` |
| `game/assets/modelle/oberflaeche/siegelstempel_messing.png` | 6.7 kB | unklar (vorbereitet) | kein Ladeweg (`Modell($"oberflaeche/{art}")` kennt nur Kartentisch, Geldtruhe); `docs/bereiche/darstellung.md:330`: „vorerst nicht im Spiel“ (Nutzer) | fehlt beim späteren Einbau | Z. 651 `game/assets/modelle/oberflaeche/siegelstempel_{abdruck,holz,messing,urkunde}.png` |
| `game/assets/modelle/oberflaeche/siegelstempel_urkunde.png` | 44.2 kB | unklar (vorbereitet) | kein Ladeweg (`Modell($"oberflaeche/{art}")` kennt nur Kartentisch, Geldtruhe); `docs/bereiche/darstellung.md:330`: „vorerst nicht im Spiel“ (Nutzer) | fehlt beim späteren Einbau | Z. 651 `game/assets/modelle/oberflaeche/siegelstempel_{abdruck,holz,messing,urkunde}.png` |
| `game/assets/modelle/props/fuellung_garten.glb` | 0.40 MB | unklar (vorbereitet) | kein Eintrag in `restflaechen.json`; `darstellung.md:208`: „Wäscheleine ist noch in keinem Rezept“ | fehlt beim späteren Einbau | Z. 653 `game/assets/modelle/props/fuellung_garten.glb` |
| `game/assets/shader/vorrat/flamefx/fire_core.gdshader` | 2.6 kB | unklar (Vorrat) | nur `scenes/test/flamefx_vorrat.tscn`; Entscheidung „FlameFX als Vorrat“ (27.11.2026) | Vorschauszene bricht; Danksagungseintrag anpassen | Z. 785 `game/assets/shader/vorrat/flamefx/*.gdshader` |
| `game/assets/shader/vorrat/flamefx/fire_overlay.gdshader` | 2.7 kB | unklar (Vorrat) | nur `scenes/test/flamefx_vorrat.tscn`; Entscheidung „FlameFX als Vorrat“ (27.11.2026) | Vorschauszene bricht; Danksagungseintrag anpassen | Z. 785 `game/assets/shader/vorrat/flamefx/*.gdshader` |
| `game/assets/shader/vorrat/flamefx/fire_particle.gdshader` | 3.9 kB | unklar (Vorrat) | nur `scenes/test/flamefx_vorrat.tscn`; Entscheidung „FlameFX als Vorrat“ (27.11.2026) | Vorschauszene bricht; Danksagungseintrag anpassen | Z. 785 `game/assets/shader/vorrat/flamefx/*.gdshader` |
| `game/scenes/test/flamefx_vorrat.tscn` | 7.9 kB | unklar (Vorrat) | kein Startweg im Spiel (F6 im Editor) | Vorschau des Vorrats weg | (keine) |
| `game/assets/modelle/figuren/figur_elb.glb` | 1.01 MB | unklar (alte Figuren, eigener Auftrag) | nur mit `--passantenprobe=0` als Passanten; `Stadtansicht.Figuren.cs:97` nennt sie weiter als Grundmaße/Modell | nicht ohne Code-Prüfung löschen | Z. 82 `game/assets/modelle/figuren/*.glb` |
| `game/assets/modelle/figuren/figur_halbling.glb` | 1.01 MB | unklar (alte Figuren, eigener Auftrag) | nur mit `--passantenprobe=0` als Passanten; `Stadtansicht.Figuren.cs:97` nennt sie weiter als Grundmaße/Modell | nicht ohne Code-Prüfung löschen | Z. 82 `game/assets/modelle/figuren/*.glb` |
| `game/assets/modelle/figuren/figur_mensch.glb` | 1.01 MB | unklar (alte Figuren, eigener Auftrag) | nur mit `--passantenprobe=0` als Passanten; `Stadtansicht.Figuren.cs:97` nennt sie weiter als Grundmaße/Modell | nicht ohne Code-Prüfung löschen | Z. 82 `game/assets/modelle/figuren/*.glb` |
| `game/assets/modelle/figuren/figur_zwerg.glb` | 1.00 MB | unklar (alte Figuren, eigener Auftrag) | nur mit `--passantenprobe=0` als Passanten; `Stadtansicht.Figuren.cs:97` nennt sie weiter als Grundmaße/Modell | nicht ohne Code-Prüfung löschen | Z. 82 `game/assets/modelle/figuren/*.glb` |
| `game/assets/modelle/gebaeude/buergerhaus.glb` | 0.22 MB | unklar (alte Modelle) | Katalog nennt sie noch; Spiel setzt standardmäßig den Neubau ein (`NeubauModell`), alte Datei nur Rückfall bzw. `--neubauprobe=0` | Rückfall und `leerstand`-Kulisse prüfen; nicht einfach löschen | Z. 415 `game/assets/modelle/gebaeude/*.glb` |
| `game/assets/modelle/gebaeude/steinhaus.glb` | 0.19 MB | unklar (alte Modelle) | Katalog nennt sie noch; Spiel setzt standardmäßig den Neubau ein (`NeubauModell`), alte Datei nur Rückfall bzw. `--neubauprobe=0` | Rückfall und `leerstand`-Kulisse prüfen; nicht einfach löschen | Z. 415 `game/assets/modelle/gebaeude/*.glb` |

**Kopf-JSON** (`figuren/koepfe/*/*_hautbezug|merkmale|reglergrenzen.json`), wahrscheinlich nur Werkzeugdaten: 108 Dateien, 0,15 MB; Protokoll: eine Zeile je Datei (ab Z. 280, `.../koepfe/<kopf>/<kopf>_v6_<art>.json`). Das Spiel liest nur `*_kiefer.json`; die Werte stehen in `editor_koepfe.json`. `koepfe_textur_kf1.py` liest `hautbezug`/`merkmale`: beim Löschen bräche das Werkzeug.

## D: Code

### Methoden ohne Aufrufer (auch nicht aus Tests oder tools)

Folge beim Löschen: keine bekannte; der Build zeigt Irrtümer sofort, außer bei Aufrufen über Namen als Text. Sicherheit: wahrscheinlich.

| Methode | Datei:Zeile |
|---|---|
| `SchliessenSetzen` | `Fensterrahmen.cs:144` |
| `IstFremdeSchiffsmeldung` | `Hauptszene.Hafen.cs:67` |
| `HafenKnopfAnzeigen` | `Hauptszene.Hafen.cs:82` |
| `IstFremdeRatsmeldung` | `Hauptszene.Rat.cs:29` |
| `LebenswegPersonMitPunkten` | `Hauptszene.Zeitleiste.cs:104` |
| `WeltSpielen` | `KlangDienst.cs:314` |
| `SchleifeLautstaerke` | `KlangDienst.cs:425` |
| `SchleifeLaeuft` | `KlangDienst.cs:455` |
| `SchleifenPegel` | `KlangDienst.cs:458` |
| `JetztHeulen` | `KlangUmgebung.cs:434` |
| `Zellwerte` | `KlangUmweltModell.cs:58` |
| `Rasterabstand` | `Marktflaeche.cs:196` |
| `UmrissEcke` | `Schollensimulation.cs:609` |
| `FahnenBehang` | `Stadtansicht.Fahnen.cs:132` |
| `DachHoeheBei` | `Stadtansicht.Feuer.cs:629` |
| `GegenstandImRaum` | `Stadtansicht.Innengegenstaende.cs:67` |
| `KarrenMarktHalt` | `Stadtansicht.Karrenfahrt.cs:35` |
| `MarktLokal` | `Stadtansicht.Karte.cs:562` |
| `EntwurfZeigen` | `Stadtansicht.Kartenwerkstatt.cs:170` |
| `WerkstattBausteinWaehlen` | `Stadtansicht.Kartenwerkstatt.cs:994` |
| `S3Blick` | `Stadtansicht.S3.cs:61` |
| `S3Vergleich` | `Stadtansicht.S3.cs:67` |
| `S4Blick` | `Stadtansicht.S4.cs:148` |
| `S4Vergleich` | `Stadtansicht.S4.cs:154` |
| `S5Blick` | `Stadtansicht.S5.cs:16` |
| `S5Vergleich` | `Stadtansicht.S5.cs:22` |
| `SchiffKennung` | `Stadtansicht.Schiffe.cs:58` |
| `KehrBei` | `Stroemungsfeld.cs:69` |
| `KachelAnfang` | `Kern/Bauen/Bodenraster.cs:103` |
| `IstAngekommen` | `Kern/Buerger/Einwohner.cs:93` |
| `AufPosten` | `Kern/Buerger/Torwache.cs:125` |
| `SchandeBis` | `Kern/Geheimnisse/Geheimniswesen.cs:203` |
| `AlsKartenweg` | `Kern/Kartenwerkstatt/EntwurfTeile.cs:207` |
| `AlsFelsstueck` | `Kern/Kartenwerkstatt/Kartenentwurf.Felsen.cs:78` |
| `AlsKartenmauer` | `Kern/Kartenwerkstatt/Kartenentwurf.Mauern.cs:98` |
| `BreiteVon` | `Kern/Kartenwerkstatt/Kartenpruefung.cs:168` |
| `Werden` | `Kern/Wirtschaft/Lagenwesen.cs:135` |

### Nur von Tests oder Werkzeugen aufgerufen (58 Methoden, Hinweis, kein Vorschlag)

Viele sind absichtliche Prüfhilfen oder Vorbereitetes; Löschen bricht Tests. `BrauchtEisentuerKnoten` (Eichentuer.cs), `Blickfehler` (FigurenBaukasten.cs), `SitzSchluessel` (FigurenBaukasten.cs), `FingerRechnen` (FigurenLod.cs), `UebergangKurz` (HandschuhModell.cs), `VorladenVergessen` (InnenraumUebergang.cs), `Knotenzahl` (Marktflaeche.cs), `RussTint` (NeubauBrand.cs), `Grundspur` (Passantenspur.cs), `Bodenmeter` (Passantenspur.cs), `OhneFuellhaeuser` (Bauwesen.Zeilen.cs), `MitGroesse` (Felspinsel.cs), `RechnenOhneReihenfolge` (Felsschicht.cs), `Wassertiefe` (Gelaendeform.cs), `ImRand` (Kartengrenzen.cs), `Verbundanteil` (Wasserform.Verbund.cs), `AnStelle` (Wasserform.cs), `ImSee` (Wasserform.cs), `RatSitzung` (Wegebau.cs), `ArbeitetAmHafen` (Hafenarbeit.cs), `SchuppenUm` (Hafenarbeit.cs), `VerdeckterWert` (Erbgut.cs), `WertImAlter` (Erbgut.cs), `GeneDerArt` (Erbgutvorlage.cs), `StressSetzen` (Familienbuch.Stress.cs), `Versehrungsrisiken` (Familienbuch.Versehrung.cs), `VersehrungsKennungen` (Familienbuch.Versehrung.cs), `ZuegeLeeren` (Person.cs), `MeisterdiebInGildenhalle` (Diebeswesen.cs), `AmTag` (Vorfaelle.cs), `AbgabeVorjahr` (Glaubenswesen.cs), `BodenBei` (Kartenentwurf.Felslage.cs), `FelsHangBereich` (Kartenentwurf.Felsschicht.cs), `FelderAlle` (Kartenentwurf.Flaechen.cs), `NaturAlle` (Kartenentwurf.Flaechen.cs), `HoehenkarteAusgeben` (Kartenentwurf.Gelaende.cs), `RestflaecheThemaSetzen` (Kartenentwurf.Raster.cs), `BauzonenAusRaster` (Kartenentwurf.Raster.cs), `ProbeplanZonenZuordnen` (Kartenentwurf.Raster.cs), `LagenSetzen` (Kartenentwurf.Raster.cs), `FreieBetriebsplaetze` (Kartenentwurf.Start.cs), `StartumlandHinzufuegen` (Kartenentwurf.Start.cs), `StartumlandEntfernen` (Kartenentwurf.Start.cs), `FlussVerschieben` (Kartenentwurf.Wasser.cs), `BausteinSetzen` (Kartenentwurf.cs), `VorlageSetzen` (Kartenentwurf.cs), `BeschreibungSetzen` (Kartenentwurf.cs), `FiktionHinzufuegen` (Kartenentwurf.cs), `VorkommenHinzufuegen` (Kartenentwurf.cs), `AufzeichnungBeginnen` (Befehlsbote.cs), `AufzeichnungBeenden` (Befehlsbote.cs), `HauptmannInStube` (Wachwesen.cs), `BewerberFuer` (Stadtrat.cs), `AltesFormatHeben` (Speicherung.cs), `FuehrtUeber` (Klappbruecke.cs), `QuelleVon` (Lagenwesen.cs), `HandelsortVon` (Stadtwirtschaft.Fahrzeit.cs), `ZutatenZumGrundpreis` (Wirtschaftsdaten.cs)

### Startoptionen und Schalter

- Alle in `docs/STARTOPTIONEN.md` genannten eigenen Optionen ohne Code sind dort schon als „entfallen“ vermerkt (`--feuerart`, `--feuerstufe`, `--feuerfassung`, `--hofstelle`, `--neuesrathaus`).
- Im Code, aber nicht in der Doku: `--kurvevorzeichen` (`Stadtansicht.Zugtiere.cs:85`), `--torwachemessung` (`Stadtansicht.Torwache.cs:159`).
- Toter Zweig: `if (false)` in `Stadtansicht.Kollisionsprobe.cs:165`. Feste Schalter `BeiJahresberichtPausieren = true` (`Hauptszene.cs:180`) und `Ziegelreihen = true` (`Dachreihen.cs:63`): der Aus-Fall ist nie erreichbar.
- Vergleichsschalter (`--neubauprobe=0`, `--passantenprobe=0`, `--schmiedalt=1`, `--feuerdach=alt`) halten alte Modelle am Leben; wer sie abschafft, kann Gruppe C neu prüfen.

## E: Doku und Werkzeuge mit toten Verweisen

| Stelle | Verweis auf | Sicherheit / Folge |
|---|---|---|
| `tools/modelle/stadthof.py:6`, `stadtpalais.py:6` | `gebaeude/stadthof.glb`, `stadtpalais.glb` (gelöscht 04.12.2026) | sicher; Skripte würden sie neu erzeugen, Kandidaten zum Löschen (`tools/modelle`, Bereich modelle) |
| `tools/modelle/neubau/tripo_dach_v4.py:14` | `strohdach_v4_albedo.jpg` | sicher; Ausgabe wurde nie eingecheckt oder ist weg |
| `tools/modelle/neubau/wohnhaus_mensch_s1_g1.py:8` | `wohnhaus_mensch_s1_g1_ao.png` | sicher; Kommentar |
| `tools/modelle/handschuh/README.md:5`, `handschuh_blender_basis.py:3` | `tools/modelle/handschuh3d.py` | sicher |
| `tools/modelle/schmied_s1/LIESMICH.md:7,14` | Ordner `Austausch/...` außerhalb des Repositorys | sicher |
| `docs/bereiche/archiv/darstellung.md:4534,4592,4606,4615` | `../STARTOPTIONEN.md` u. a. (eine Ebene zu kurz) | sicher; Archiv |
| `docs/STARTOPTIONEN.md:205` | `natur_felswand_alt38.glb` | sicher |
| `docs/feuer/phase1.md:234,240`, `docs/wasser/phase1.md:46` | `flamme.gdshader`, `FeuerShader.tscn`, `wasser.gdshader` | sicher; alte Phasenberichte |
| `docs/ton/gespraeche-stil.md:146,216,217,223` | `KlangGespraeche*.cs`, `tools/ton/gespraeche_erzeugen.py` | wahrscheinlich nur Entwurf |
| `docs/assets/prompts/dolch.md:8` | `tools/icons/quellen/motiv/rapier.png` | sicher |
| `docs/bereiche/sound.md:52` | `tools/ton/meldungstoene.py` | kein Fehler: dort als „entfällt“ vermerkt |
| `game/assets/modelle/figuren/probe` (HERKUNFT) | „nur mit `--passantenprobe`“ | veraltet: seit Vollausbau Standard |
| `docs/architektur/stadtplan.md:110` | `verkohlt.gdshader` | veraltet, ersetzt durch `verkohlt_schicht` |

## Doppelte Dateien (gleiche SHA-256)

59 Gruppen, 9,2 MB überzählig, davon 57 Gruppen (9,1 MB) in `game/`. **Alle werden geladen**, nichts davon ist Altlast:

- 8,1 MB: Raum-Modelle (`neubau/wohnhaus_*_s2_*` und `_s3_*` mit `bibliothek`/`hinterzimmer_innen` sind je Volk bytegleich, teils je zwei oder vier). Zusammenlegen ginge nur mit einer Namensregel in `Stadtansicht.Wohnraeume.cs`.
- 0,3 MB Bartdateien (`z_m1`), 0,2 MB Türtexturen (`bauteile`), Rest Frisuren, Zeiger und Katalogbilder (unter 0,5 MB).

## Sehr große Dateien mit wenig Nutzen

| Was | Größe | Wofür |
|---|---|---|
| `docs/modelle/` und `docs/bilder/`, `docs/messungen/` | 474 MB, davon 367 MB ohne Nennung des Dateinamens in `.md`/`.py`/`.cs`/`.csv`/`.json` | Vergleichs- und Abnahmebilder; ganze Ordner können trotzdem in Berichten gemeint sein (darum unklar) |
| `tools/portraets/quellen/` | 73 MB | KI-Quellen der Porträts, im Protokoll erfasst; behalten, solange neu gebaut wird |
| `tools/modelle/schmied_s1/schmied_s1.glb` | 9,7 MB | Arbeitsausgabe des Werkzeugs; wahrscheinlich aus den Skripten neu erzeugbar |
| `texturen/feuer/hausbrand_F5.f3d.gz` | 15,3 MB | benutzt (Brandvolumen) |
| `texturen/neubau/*_ebenen_*` | bis 56,6 MB je Datei | benutzt |

## Frage an den Nutzer

1. Welche der fünf Gruppen freigeben?
2. Sollen die Test-Szenen im fertigen Spiel bleiben?
3. Werden die Vergleichsschalter auf alte Modelle noch gebraucht?
