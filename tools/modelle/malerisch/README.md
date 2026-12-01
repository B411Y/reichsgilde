# malerisch: Boden-Texturen im malerischen Realismus

Wandelt die Boden-Texturen in weich gemalte Flächen um (Palette C „Spätmittelalter erdig“). Rezept vom Nutzer abgenommen, 30.11.2026.

| Datei | Inhalt |
|---|---|
| `malerisch.py` | Hauptskript: Farbraum (OKLab), Kuwahara-Aufruf, SLIC-Flecken, Pinselstrich, Palette, Boden und Fels |
| `kuwahara_blender.py` | läuft in Blender (`-b -P`): anisotroper Kuwahara im Compositor, **nur mit `compositor_device = 'CPU'`** (GPU stürzt ohne Anzeige ab) |
| `bibliothek.py` | Materialbibliothek der Modelle (Atlanten `modelle/*.webp`) |
| `neubau.py` | Trim-Ebenen der Neubauten: Wohnhäuser samt Dächern, Innen, Rathaus, Dome (`neubau/*_ebenen_*.png`, `rathaus_innen_trim_*`, `dom*_trim_*`); je Band ein Stoff, Quelle Git-Stand `411cdbcf`; `python3 tools/modelle/malerisch/neubau.py haeuser\|innen\|rathaus\|dom` (ca. 80 s je Ebene); Schiefer-Bänder mit eigener blaugrauer Rampe `schiefer` (`paletten.json`) |
| `rest.py` | Brücke und Kleinteile: `bruecke` (`bruecke_ebenen_*`, Bänder aus `klappbruecke_trim.py`), `sockel`, `stoff` (nur sanft), `eis`, `strukturen`, `fels` (Normalen auf 50 %, weicher); `python3 tools/modelle/malerisch/rest.py alle` (ca. 2 min), Quelle Git-Stand `411cdbcf`. Feuer, Quaternius-Bilder, Bodenflecke bleiben unberührt |
| `paletten.json` | Palette C (OKLab, Hex) und die Rampe (Dunkel nach Hell) je Boden-Stoff |

## Rezept

- **V3** für weiche Stoffe (Wiese, Erde, Waldboden/Laub, Sand, Schlamm, Moos, Lehm, Mist): Kuwahara + SLIC-Flecken (ca. 2600 Segmente) + Pinselstrich (Stärke 0,06).
- **V1** für harte Stoffe (Fels, Kies, Pflaster): nur Kuwahara (Size 10, Uniformity 4, Sharpness 0,5, Eccentricity 1, bei 2048 px).
- Weiches Licht aus der Höhe (ohne Richtung, höchstens ca. 25 %), Abbilden auf Palette C, Normale auf 50 %, Rauheit mindestens 0,8, kachelbar (Umschlag 192 px, FFT).
- Fester Startwert je Stoff (7 + Nummer der Schicht); kein Bild-KI-Modell, kein G'MIC.
- Die Höhe (Alpha von `boden_farbe_hoehe.webp`) bleibt, nur leicht weichgezeichnet.

## Benutzung

Voraussetzung: Python 3 mit `numpy`, `scipy`, `scikit-image`, `Pillow` (mit WebP); Blender 5.2.2 unter `~/werkzeuge/blender/` oder `BLENDER=<Pfad>`. Auf dem NAS läuft Blender mit `nice -n 19 taskset -c 0-3` (abschaltbar mit `MALERISCH_OHNE_VORSATZ=1`).

```bash
python3 tools/modelle/malerisch/malerisch.py boden                     # alle 11 Schichten, schreibt game/assets/texturen/boden/*.webp (ca. 25 min)
python3 tools/modelle/malerisch/malerisch.py boden --stoffe=wiese,erde --nurvorschau=1 --vorschau=<Ordner>   # nur ansehen, nichts überschreiben
python3 tools/modelle/malerisch/malerisch.py fels                      # Normalen von Felsen und Felswand auf 50 %
```

Die **Quelle** ist der Stand vor der Umstellung (Git-Stand `QUELLE_STAND` im Skript, Eigenbau aus `tools/oberflaeche/bodentexturen_blender.py`); das Skript liest ihn mit `git show`. Damit ist ein erneuter Lauf auch nach dem Überschreiben der Dateien dasselbe. Mit `--quelle=<Ordner>` (Unterordner wie unter `game/assets/texturen/`) oder `--quelle=<Git-Stand>` lässt sich eine andere Quelle wählen.

Neue Stoffe: Ton-Rampe in `paletten.json`, Eintrag in `STOFF` (Art v1/v3, Flecken, Licht, Spanne).
