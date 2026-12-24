#!/usr/bin/env python3
"""Bilder des neuen Marktfensters ins Spiel übernehmen (Pillow, numpy).

Aufruf: python3 -I tools/oberflaeche/marktfenster_bilder.py <Entwurfsordner> <Ordner der rohen Warenbilder>

Der Entwurfsordner ist der mit runde4/img/ (nicht im Repository). Wie die Bauteile dort aus den Bildern der Bild-KI entstanden,
steht in marktfenster_quellen/bildbau_runde2.py (Knöpfe, Vertiefung, Plakette, Steinknopf, Siegel) und
bildbau_runde4.py (Stein, Pergament, Stahlrahmen, Schatten, Eiche).
"""
import csv
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance

WURZEL = Path(__file__).resolve().parents[2]
ASSETS = WURZEL / "game/assets/oberflaeche"
TISCH, WAREN = ASSETS / "zunftlade/tisch", ASSETS / "waren"
TEXTUREN = (
    [f"stein_ecke_{e}.webp" for e in ("ol", "or", "ul", "ur")]
    + [f"stein_kante_{k}.webp" for k in "oulr"]
    + [f"stahl_{f}{g}.webp" for f in ("schlicht", "gut", "edel", "kostbar") for g in ("", "_klein")]
    + ["eiche.webp", "pergament_neun.webp", "pergament_mitte.webp", "steinplakette.webp", "wachssiegel.webp", "rahmenschatten.png"]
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
    """Karren und die Zeichen der Kopfzeile; Ähre und Waage heller und klarer als im Entwurf."""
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


def kanten(name, seite, grund, oben_links, unten_rechts, kontur=None):
    """
    Durchsichtiges Neunfelder-Bild ohne eigenes Holz, damit die Maserung dahinter durchläuft. Das Licht kommt überall von oben links:
    oben_links und unten_rechts sind (Farbe, stärkste Deckung, Breite) der beiden Kantenpaare, grund die leichte Tönung der Fläche,
    kontur eine dünne dunkle Außenlinie.
    """
    def ueber(unten, farbe, a):
        r, g, b, u = unten
        aus = a + u * (1 - a)
        if aus == 0:
            return (0, 0, 0, 0)
        return tuple((n * a + v * u * (1 - a)) / aus for n, v in zip(farbe, (r, g, b))) + (aus,)

    punkte = []
    for y in range(seite):
        for x in range(seite):
            punkt = ueber((0, 0, 0, 0), grund[0], grund[1])
            hell_dunkel = min(x, y), min(seite - 1 - x, seite - 1 - y)  # Abstand zur Kante oben/links und unten/rechts
            abstand, kante = (hell_dunkel[0], oben_links) if hell_dunkel[0] <= hell_dunkel[1] else (hell_dunkel[1], unten_rechts)
            farbe, staerke, breite = kante
            if abstand < breite:
                punkt = ueber(punkt, farbe, staerke * (1 - abstand / breite) ** 0.8)
            if kontur and min(hell_dunkel) < 1:
                punkt = ueber(punkt, (0, 0, 0), kontur)
            punkte.append(tuple(round(c) for c in punkt[:3]) + (round(punkt[3] * 255),))
    bild = Image.new("RGBA", (seite, seite))
    bild.putdata(punkte)
    bild.save(TISCH / f"{name}.png")


def mulde():
    """Die Vertiefung: Schatten oben links, Lichtkante unten rechts, die Maserung dahinter läuft durch."""
    kanten("mulde", 96, ((0, 0, 0), 0.2), ((0, 0, 0), 0.75, 13), ((255, 222, 170), 0.45, 4))


def eisenflaeche(pfad, uebergang=48):
    """Die Fläche der Knöpfe aus gebläutem Eisen, kachelbar (die Kanten malt das Spiel selbst, Schmiedekante.cs)."""
    a = np.asarray(Image.open(pfad).convert("RGB").resize((512 + uebergang, 512 + uebergang), Image.LANCZOS)).astype(np.float32)
    for achse in (0, 1):
        a = np.moveaxis(a, achse, 0)
        w = np.linspace(0, 1, uebergang)[:, None, None]
        a = np.moveaxis(np.concatenate([a[:uebergang] * w + a[-uebergang:] * (1 - w), a[uebergang:-uebergang]]), 0, achse)
    Image.fromarray(np.clip(a + 0.5, 0, 255).astype(np.uint8)).save(TISCH / "blaueisen.webp", quality=92, method=6)


def ohne_fugen(pfad, rand=12, uebergang=56):
    """
    Die Eiche ohne Bretterfugen: Die Fugen liefen durch Schrift und Knöpfe. Die Innenflächen der vier Bretter (ohne Fuge und Kantenlicht)
    werden mit linearen Übergängen übereinandergesetzt, rundum, sodass das Ergebnis auch senkrecht kachelt.
    """
    bild = np.asarray(Image.open(pfad).convert("RGB")).astype(np.float32)
    teile = [bild[oben + rand:unten - rand] for oben, unten in ((6, 194), (206, 402), (414, 610), (621, 815))]  # zwischen den Fugen
    hoehe = sum(len(t) - uebergang for t in teile)
    summe, gewicht = np.zeros((hoehe, bild.shape[1], 3), np.float32), np.zeros((hoehe, 1, 1), np.float32)
    y = 0
    for teil in teile:
        g = np.ones(len(teil), np.float32)
        g[:uebergang] = np.linspace(0, 1, uebergang + 2)[1:-1]
        g[-uebergang:] = g[:uebergang][::-1]
        zeilen = np.arange(y, y + len(teil)) % hoehe  # was unten hinausläuft, kommt oben wieder herein
        summe[zeilen] += teil * g[:, None, None]
        gewicht[zeilen] += g[:, None, None]
        y += len(teil) - uebergang
    Image.fromarray(np.clip(summe / gewicht + 0.5, 0, 255).astype(np.uint8)).save(pfad, "WEBP", quality=90, method=6)


def main(entwurf, roh):
    quelle = Path(entwurf) / "runde4/img"
    TISCH.mkdir(parents=True, exist_ok=True)
    WAREN.mkdir(parents=True, exist_ok=True)
    for name in TEXTUREN:
        shutil.copyfile(quelle / name, TISCH / name)
    ohne_fugen(TISCH / "eiche.webp")
    muenze(quelle / "ware_gulden.webp")
    mulde()
    eisenflaeche(Path(entwurf) / "knoepfe/roh/blaueisen.png")
    runde5(Path(entwurf) / "runde5/img")
    for farbe, werte in NACHTOENEN.items():
        nachtoenen(TISCH / f"stahl_{farbe}_klein.webp", *werte)
    with open(WURZEL / "docs/assets/prompts/warenbilder.csv", encoding="utf-8", newline="") as datei:
        for zeile in csv.DictReader(datei):
            ziel = zeile["datei"]
            vorlage = ziel.replace(".webp", ".png").replace("ware_stoff", "ware_lumpen")  # die Vorlage trägt noch den alten Namen der Ware
            bild = Image.open(Path(roh) / vorlage).convert("RGB")
            bild.resize((512, 512), Image.LANCZOS).save(WAREN / ziel, quality=88, method=6)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(*sys.argv[1:])
