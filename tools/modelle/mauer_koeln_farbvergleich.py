"""Farbvergleich Koelner Mauer gegen die Neubau-Haeuser: mittlere Helligkeit und Farbton der Steinbaender beider Albedo-Blaetter.

    python -I tools/modelle/mauer_koeln_farbvergleich.py [--mauer=<albedo.png>] [--vorher=<albedo.png>] [--bild=<farbfelder.png>]

Misst (Mittel in linearem Licht, wie die Grafikkarte filtert) je Band: sRGB-Mittel, Leuchtdichte Y, L*, a*, b*, Farbton. Haeuser aus
game/assets/texturen/neubau/haeuser_ebenen_albedo.png: Fachwerk-Sockel (Band "bruchstein", in allen Ebenen gleich) und Steinwaende
(Werkstein im Putzband, Mensch Stufe 3 = Ebene 2 und Halbling Stufe 3 = Ebene 11; Bezug = Mittel der beiden). Mauer aus
game/assets/texturen/mauer/mauer_koeln_ebenen_albedo.png (bzw. --mauer), dazu das flaechengewichtete Mittel ueber die Steinflaechen des
Baukastens (Anteile ANTEIL, gemessen an stadtmauer_koeln.glb: Flaeche der Dreiecke mit Stoff "Mauerstein" je Band). Ziele: Tuff,
Trachyt, Platten und das Mittel innerhalb 5 % der Steinwaende, Basalt innerhalb 5 % der Sockel. --bild schreibt Farbfelder (je Band ein
Feld im Mittelton, darunter ein Ausschnitt der Textur), --vorher fuegt eine Zeile fuer ein zweites Mauerblatt hinzu.
Braucht Python 3 mit numpy und Pillow.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

Image.MAX_IMAGE_PIXELS = None
WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HAEUSER = os.path.join(WURZEL, "game", "assets", "texturen", "neubau", "haeuser_ebenen_albedo.png")
MAUER = os.path.join(WURZEL, "game", "assets", "texturen", "mauer", "mauer_koeln_ebenen_albedo.png")
N = 2048
MAUER_BAENDER = {"platten": (0.0, 0.25), "tuff": (0.25, 0.625), "basalt": (0.625, 0.8125), "trachyt": (0.8125, 0.90625)}
ANTEIL = {"platten": 0.136, "tuff": 0.744, "basalt": 0.071, "trachyt": 0.035}     # Holz 0,010, Felder 0,003 (nicht Stein)
BEZUG = {"platten": "wand", "tuff": "wand", "basalt": "sockel", "trachyt": "wand"}
TOLERANZ = 0.05


def arg(name, vorgabe=None):
    for a in sys.argv[1:]:
        if a.startswith(f"--{name}="):
            return a.split("=", 1)[1]
    return vorgabe


def linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def lab(lin):
    xyz = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]]) @ lin
    t = xyz / np.array([0.95047, 1.0, 1.08883])
    f = np.where(t > 0.008856, np.cbrt(t), 7.787 * t + 16 / 116)
    return 116 * f[1] - 16, 500 * (f[0] - f[1]), 200 * (f[1] - f[2])


def messen(feld):
    """feld: sRGB 0..1 [Zeile, Spalte, 3] -> dict mit sRGB-Mittel, Y, L, a, b, Farbton (Grad)."""
    lin = linear(feld.reshape(-1, 3).astype(np.float64)).mean(0)
    L, a, b = lab(lin)
    return dict(srgb=srgb(lin), Y=float(lin @ [0.2126, 0.7152, 0.0722]), L=L, a=a, b=b, ton=float(np.degrees(np.arctan2(b, a))))


def zeile(name, m, bezug=None):
    abw = f"  {100 * (m['Y'] / bezug - 1):+5.1f} % gegen Bezug" if bezug else ""
    print(f"  {name:40s} sRGB {np.round(m['srgb'], 3)}  Y {m['Y']:.3f}  L* {m['L']:4.1f}  a* {m['a']:+4.1f}  b* {m['b']:4.1f}  "
          f"Farbton {m['ton']:3.0f} Grad{abw}")


def lesen(pfad):
    return np.asarray(Image.open(pfad).convert("RGB"), dtype=np.float32) / 255


def haus_bezug():
    h = lesen(HAEUSER)
    band = lambda e, v0, v1: h[e * N + int(v0 * N):e * N + int(v1 * N)]
    sockel = messen(band(0, 0.85, 0.95))
    wand_m, wand_h = messen(band(2, 0.50, 0.70)), messen(band(11, 0.50, 0.70))
    putz = messen(band(0, 0.50, 0.70))
    print("Haeuser (haeuser_ebenen_albedo.png)")
    zeile("Fachwerk-Sockel (Band bruchstein)", sockel)
    zeile("Steinwand Mensch Stufe 3 (Ebene 2)", wand_m)
    zeile("Steinwand Halbling Stufe 3 (Ebene 11)", wand_h)
    zeile("zum Vergleich: Putz Mensch Stufe 1", putz)
    wand_y = (wand_m["Y"] + wand_h["Y"]) / 2
    print(f"  Bezug Steinwand Y {wand_y:.3f}, Bezug Sockel Y {sockel['Y']:.3f}")
    return {"wand": wand_y, "sockel": sockel["Y"]}, {"Sockel": (sockel, band(0, 0.85, 0.95)),
                                                     "Steinwand M3": (wand_m, band(2, 0.50, 0.70)),
                                                     "Steinwand H3": (wand_h, band(11, 0.50, 0.70))}


def mauer(pfad, titel, bezug):
    m = lesen(pfad)
    print(f"Mauer {titel} ({os.path.basename(pfad)})")
    werte, ok, summe = {}, True, 0.0
    for n, (v0, v1) in MAUER_BAENDER.items():
        f = m[int(v0 * N):int(v1 * N)]
        w = messen(f)
        werte[n] = (w, f)
        b = bezug[BEZUG[n]]
        ok &= abs(w["Y"] / b - 1) <= TOLERANZ
        zeile(f"{n} (Bezug {BEZUG[n]})", w, b)
        summe += ANTEIL[n] * w["Y"]
    mittel = summe / sum(ANTEIL.values())
    ok &= abs(mittel / bezug["wand"] - 1) <= TOLERANZ
    print(f"  flaechengewichtet Y {mittel:.3f}  {100 * (mittel / bezug['wand'] - 1):+5.1f} % gegen Steinwand  "
          f"-> {'innerhalb' if ok else 'AUSSERHALB'} {int(TOLERANZ * 100)} %")
    return werte, mittel


def farbfelder(pfad, haus, reihen):
    """Je Feld 200 x 150: oben der Mittelton, unten ein Ausschnitt 200 x 70 der Textur (verkleinert)."""
    w, h, rand = 200, 150, 40
    spalten = max(len(haus), max(len(r[1]) for r in reihen))
    bild = Image.new("RGB", (160 + spalten * (w + 10), (len(reihen) + 1) * (h + rand) + 10), (30, 30, 30))
    d = ImageDraw.Draw(bild)

    def feld(x, y, name, m, textur):
        d.rectangle((x, y, x + w, y + 80), fill=tuple(int(round(c * 255)) for c in m["srgb"]))
        t = Image.fromarray((textur[:280, :800] * 255).astype(np.uint8)).resize((w, 70), Image.BILINEAR)
        bild.paste(t, (x, y + 80))
        d.text((x, y - 14), f"{name}  Y {m['Y']:.3f}  a* {m['a']:+.1f} b* {m['b']:.1f}", fill=(230, 230, 230))

    d.text((8, 10 + rand // 2 + 60), "Haeuser", fill=(230, 230, 230))
    for i, (name, (m, t)) in enumerate(haus.items()):
        feld(160 + i * (w + 10), rand, name, m, t)
    for r, (titel, werte) in enumerate(reihen):
        y = (r + 1) * (h + rand) + rand
        d.text((8, y + 60), titel, fill=(230, 230, 230))
        for i, (name, (m, t)) in enumerate(werte.items()):
            feld(160 + i * (w + 10), y, name, m, t)
    bild.save(pfad)
    print("geschrieben", pfad)


def main():
    bezug, haus = haus_bezug()
    reihen = []
    vorher = arg("vorher")
    if vorher:
        reihen.append(("Mauer vorher", mauer(vorher, "vorher", bezug)[0]))
    reihen.append(("Mauer jetzt", mauer(arg("mauer", MAUER), "jetzt", bezug)[0]))
    if arg("bild"):
        farbfelder(arg("bild"), haus, reihen)


if __name__ == "__main__":
    main()
