#!/usr/bin/env python3
"""Bilder des neuen Marktfensters ins Spiel übernehmen (Pillow).

Aufruf: python3 -I tools/oberflaeche/marktfenster_bilder.py <Entwurfsordner> <Ordner der rohen Warenbilder>

Der Entwurfsordner ist der mit runde4/img/ (nicht im Repository). Wie die Bauteile dort aus den Bildern der Bild-KI entstanden,
steht in marktfenster_quellen/bildbau_runde2.py (Knöpfe, Vertiefung, Plakette, Steinknopf, Siegel) und
bildbau_runde4.py (Stein, Pergament, Stahlrahmen, Schatten, Eiche).
"""
import csv
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance

WURZEL = Path(__file__).resolve().parents[2]
ASSETS = WURZEL / "game/assets/oberflaeche"
TISCH, WAREN = ASSETS / "zunftlade/tisch", ASSETS / "waren"
TEXTUREN = (
    [f"stein_ecke_{e}.webp" for e in ("ol", "or", "ul", "ur")]
    + [f"stein_kante_{k}.webp" for k in "oulr"]
    + [f"stahl_{f}{g}.webp" for f in ("schlicht", "gut", "edel", "kostbar") for g in ("", "_klein")]
    + ["eiche.webp", "pergament_neun.webp", "pergament_mitte.webp", "holzknopf.webp", "holzknopf_haupt.webp",
       "vertiefung.webp", "steinplakette.webp", "steinknopf.webp", "wachssiegel.webp", "rahmenschatten.png"]
)
# Nach der Abnahme (23.12.2026): Grün und Grau in der kleinen Fassung eine Spur kräftiger. Anteil der Zumischung und Helligkeit.
NACHTOENEN = {"gut": ((0x7D, 0xB3, 0x5A), 0.4, 1.05), "schlicht": ((0xB9, 0xB4, 0xA8), 0.4, 1.12)}


def nachtoenen(pfad, farbe, anteil, hell):
    bild = Image.open(pfad).convert("RGBA")
    licht = 0.2126 * farbe[0] + 0.7152 * farbe[1] + 0.0722 * farbe[2]
    punkte = []
    for r, g, b, a in bild.getdata():
        grau = 0.2126 * r + 0.7152 * g + 0.0722 * b
        punkte.append(tuple(min(255, round((alt * (1 - anteil) + grau * f / licht * anteil) * hell))
                            for alt, f in zip((r, g, b), farbe)) + (a,))
    bild.putdata(punkte)
    bild.save(pfad, "WEBP", quality=92, method=6)


def runde5(quelle):
    """Nadel, Karren und die Zeichen der Kopfzeile; Ähre und Waage heller und klarer als im Entwurf."""
    Image.open(quelle / "knopf_nadel.webp").save(TISCH / "knopf_nadel.webp", quality=92, method=6)
    for karren in ("handkarren", "pferdekarren"):
        Image.open(quelle / f"ware_{karren}.webp").resize((256, 256), Image.LANCZOS).save(TISCH / f"karren_{karren}.webp", quality=90, method=6)
    for zeichen in ("aehre", "waage"):
        bild = Image.open(quelle / f"zeichen_{zeichen}.webp").convert("RGBA")
        hell = ImageEnhance.Contrast(ImageEnhance.Brightness(bild.convert("RGB")).enhance(1.7)).enhance(1.15).convert("RGBA")
        hell.putalpha(bild.getchannel("A"))
        hell.save(TISCH / f"zeichen_{zeichen}.webp", quality=92, method=6)


def muenze(pfad):
    """Die mittlere Münze des Gulden-Bilds, rund freigestellt (im Entwurf: Hintergrund 270 % groß, Lage 50 % 52 %)."""
    bild = Image.open(pfad).convert("RGBA")
    seite = bild.width / 2.7
    links, oben = 0.50 * (bild.width - seite), 0.52 * (bild.height - seite)
    teil = bild.resize((512, 512), Image.LANCZOS, box=(links, oben, links + seite, oben + seite))
    maske = Image.new("L", (512, 512), 0)
    ImageDraw.Draw(maske).ellipse((2, 2, 509, 509), fill=255)
    teil.putalpha(maske)
    teil.resize((128, 128), Image.LANCZOS).save(TISCH / "muenze.webp", quality=92, method=6)


def main(entwurf, roh):
    quelle = Path(entwurf) / "runde4/img"
    TISCH.mkdir(parents=True, exist_ok=True)
    WAREN.mkdir(parents=True, exist_ok=True)
    for name in TEXTUREN:
        shutil.copyfile(quelle / name, TISCH / name)
    muenze(quelle / "ware_gulden.webp")
    runde5(Path(entwurf) / "runde5/img")
    for farbe, werte in NACHTOENEN.items():
        nachtoenen(TISCH / f"stahl_{farbe}_klein.webp", *werte)
    with open(WURZEL / "docs/assets/prompts/warenbilder.csv", encoding="utf-8", newline="") as datei:
        for zeile in csv.DictReader(datei):
            ziel = zeile["datei"]
            bild = Image.open(Path(roh) / ziel.replace(".webp", ".png")).convert("RGB")
            bild.resize((512, 512), Image.LANCZOS).save(WAREN / ziel, quality=88, method=6)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(*sys.argv[1:])
