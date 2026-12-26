"""Bodenbilder des Hofes (PLAN_BAU.md, Abschnitt 2): unten der heutige Schmiedefleck, darüber das freigegebene Hofbild;
über den Platten fast durchsichtig (nur Ruß und Staub), in Stufe 3 zeichnet es die Pflastersteine selbst;
das Bild färbt alles bis 20 cm Höhe.

Aufruf: python -X utf8 boden.py [<Zielordner>]   (ohne Angabe game/assets/texturen/bodenflecke/)
Alles gerechnet bis auf den alten Fleck (Poly Haven CC0, siehe HERKUNFT.md). Braucht Pillow und numpy.
Bild: 1024 x 1024 für 19,2 x 17 m im Hausmodell, Mitte (0, 0); Spalte 0 = -x, Zeile 0 = -z (hinten).
"""
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))
import form  # noqa: E402  (nur die Platten des Weges, ohne Sculta)
import masse as M  # noqa: E402

WURZEL = HIER.parents[2]
TEXTUREN = WURZEL / "game" / "assets" / "texturen"

# ── das freigegebene Hofbild (Entwurf der Tafel), 80 Punkte je Meter ──────────────────────────────────────────────────────
PX = 80
X0, X1, Z0, Z1 = -7.8, 7.8, -6.9, 5.1
B, H = round((X1 - X0) * PX), round((Z1 - Z0) * PX)


class Hofbild:
    def __init__(self):
        self.rg = np.random.default_rng(1207)

    def rausch(self, m, okt=4):
        a = np.zeros((H, B))
        g = 0
        for o in range(okt):
            n = max(2, int(max(B, H) / (m * PX) * 2 ** o))
            r = self.rg.random((n + 2, n + 2)).astype("f")
            a += np.asarray(Image.fromarray(r).resize((max(B, H),) * 2, Image.BICUBIC))[:H, :B] * .55 ** o
            g += .55 ** o
        a /= g
        return np.clip((a - a.mean()) / (a.std() * 4) + .5, 0, 1)

    def fleck(self, x, z, rx, rz, rauh=.5):
        yy, xx = np.mgrid[0:H, 0:B]
        d = np.hypot((xx / PX + X0 - x) / rx, (yy / PX + Z0 - z) / rz) + (self.rausch(.9) - .5) * rauh
        return np.clip(1.25 - d, 0, 1)

    def koernung(self, c, anzahl, farbe, gr, maske):
        i = Image.new("L", (B, H))
        d = ImageDraw.Draw(i)
        for _ in range(anzahl):
            x, y = self.rg.random() * B, self.rg.random() * H
            if self.rg.random() > maske[int(y), int(x)]:
                continue
            r = self.rg.uniform(*gr) * PX
            w = self.rg.uniform(.5, 1)
            d.ellipse((x - r, y - r * w, x + r, y + r * w), fill=int(self.rg.uniform(120, 255)))
        return misch(c, farbe, np.asarray(i) / 255.)


def strich(linie, b, weich):
    i = Image.new("L", (B, H))
    d = ImageDraw.Draw(i)
    p = [((x - X0) * PX, (z - Z0) * PX) for x, z in linie]
    d.line(p, fill=255, width=int(b * PX), joint="curve")
    for x, y in p:
        r = b * PX / 2
        d.ellipse((x - r, y - r, x + r, y + r), fill=255)
    return np.asarray(i.filter(ImageFilter.GaussianBlur(weich * PX))) / 255.


def kasten(x0, x1, z0, z1, weich):
    i = Image.new("L", (B, H))
    ImageDraw.Draw(i).rectangle(((x0 - X0) * PX, (z0 - Z0) * PX, (x1 - X0) * PX, (z1 - Z0) * PX), fill=255)
    return np.asarray(i.filter(ImageFilter.GaussianBlur(weich * PX))) / 255.


def misch(c, f, a):
    return c * (1 - a[..., None]) + np.array(f) * a[..., None]


def stufen_frei():
    return 1 - kasten(-5.98, -4.12, -2.99, -2.0, .015)          # die Türstufen des Hauses bleiben frei


def erde(h):
    """Stufe 1: festgetretene Erde mit Pfad zur Tür, Kohle, nasse Stelle an der Tonne, Rost beim Alteisen, Späne."""
    n1, n2, n3 = h.rausch(2.6), h.rausch(.7), h.rausch(.16, 2)
    c = np.zeros((H, B, 3)) + np.array((.455, .345, .235))
    c *= (.80 + .40 * n1 + .16 * (n2 - .5) + .14 * (n3 - .5))[..., None]
    weg = strich([(4.7, 5.0), (4.65, -1.9), (3.5, -3.4), (1.2, -3.85), (-2.8, -3.75), (-4.9, -3.25)], 1.15, .24) * (.72 + .45 * (n2 - .5))
    ast = strich([(-3.9, -3.7), (-5.3, -4.35)], .7, .22) * .55
    c = misch(c, (.62, .50, .365), np.clip(np.maximum(weg, ast), 0, 1) * .75)
    dunkel = np.clip((h.rausch(1.7) - .60) * 2.6, 0, .55)
    c = misch(c, (.30, .215, .145), dunkel * (1 - weg))
    i = Image.new("L", (B, H))                                  # Tritte entlang des Weges
    weglinie = [(4.65, 4.6), (4.6, -1.9), (3.4, -3.4), (1.2, -3.85), (-2.8, -3.75), (-4.9, -3.2)]
    for a, b in zip(weglinie, weglinie[1:]):
        lang = np.hypot(b[0] - a[0], b[1] - a[1])
        u = ((b[0] - a[0]) / lang, (b[1] - a[1]) / lang)
        for k in range(int(lang / .17)):
            t = k * .17
            s = h.rg.uniform(-.42, .42)
            x, z = a[0] + u[0] * t - u[1] * s, a[1] + u[1] * t + u[0] * s
            q = Image.new("L", (40, 40))
            ImageDraw.Draw(q).ellipse((14, 8, 25, 31), fill=int(h.rg.uniform(70, 150)))
            q = q.rotate(np.degrees(np.arctan2(-u[1], u[0])) - 90 + h.rg.uniform(-25, 25))
            i.paste(255, (int((x - X0) * PX) - 20, int((z - Z0) * PX) - 20), q)
    c = misch(c, (.33, .245, .165), np.asarray(i.filter(ImageFilter.GaussianBlur(1))) / 255. * .75)
    c = misch(c, (.075, .070, .070), np.clip(h.fleck(5.35, -5.0, 2.0, 1.6, .9) * 1.5, 0, .93))
    c = misch(c, (.20, .145, .10), h.fleck(-3.45, -2.75, .85, .75, .6) * .8)
    c = misch(c, (.36, .20, .12), h.fleck(1.05, -2.85, 1.5, .95, .8) * .5)
    c = h.koernung(c, 5200, (.70, .58, .44), (.008, .022), np.ones((H, B)) * .8)
    c = h.koernung(c, 3000, (.25, .19, .14), (.008, .02), np.ones((H, B)) * .8)
    c = h.koernung(c, 16000, (.86, .70, .44), (.012, .034), np.clip(h.fleck(-5.45, -5.2, 1.35, 1.15, .7), 0, 1))
    a = np.clip(kasten(-7.62, 7.62, -6.66, -2.12, .07) + kasten(2.36, 7.62, -2.3, 4.75, .10), 0, 1)
    return c * np.array((.90, .915, .94)), a * np.clip(.80 + .5 * n2, 0, 1) * stufen_frei()


def werk(h):
    """Stufe 2: Staub, Kohle am Schuppen, Schleifstaub am Stein, Nässe am Trog."""
    n2 = h.rausch(.7)
    c = np.zeros((H, B, 3)) + np.array((.33, .29, .24))
    a = np.zeros((H, B))
    innen = kasten(-7.60, 7.60, -6.64, -2.12, .10)
    for farbe, maske in (((.40, .335, .255), lambda: innen * np.clip(.42 + .9 * (n2 - .35), 0, .75)),
                         ((.055, .052, .055), lambda: np.clip(h.fleck(5.2, -4.55, 2.3, 1.35, .9) * 1.5, 0, .94) * innen),
                         ((.55, .49, .38), lambda: np.clip(h.fleck(.9, -5.2, 1.35, .95, .8) * .9, 0, .62) * innen),
                         ((.14, .125, .115), lambda: np.clip(h.fleck(-6.55, -4.7, 1.0, 1.55, .7) * 1.1, 0, .70) * innen)):
        m = maske()
        c = np.where((a + m)[..., None] > 0,
                     (c * (a * (1 - m))[..., None] + np.array(farbe) * m[..., None]) / np.maximum(a * (1 - m) + m, 1e-6)[..., None], c)
        a = a * (1 - m) + m
    return c, a * stufen_frei()


# Pflastersteine der Stufe 3 (wie im Entwurf): Reihenpflaster. Grundfarbe und Fuge (sRGB), Maße in Metern, Deckung über dem Pflaster
STEIN_FARBE, FUGE_FARBE = (.588, .514, .421), (.108, .090, .073)
STEIN_LANG, STEIN_REIHE, STEIN_FUGE, STEIN_ECKE, STEIN_DECKUNG = (.30, .52), .30, .070, .095, .98


def steine(h):
    """Reihen quer zum Hof, Steine verschieden lang mit runden Ecken und dunklen Fugen; jeder Stein eigen hell und etwas warm oder
    kühl. Eigener Zufall, die Bilder der Stufen 1 und 2 bleiben gleich; nichts wird gekachelt."""
    rg = np.random.default_rng(3407)
    yy, xx = np.mgrid[0:H, 0:B]
    x = xx / PX + X0 + (h.rausch(1.3, 2) - .5) * .07
    z = yy / PX + Z0 + (h.rausch(1.1, 2) - .5) * .07
    reihe = np.floor((z - Z0) / STEIN_REIHE).astype(int)
    rand = np.zeros((H, B))                                     # Abstand zur Steinkante
    nummer = np.zeros((H, B), dtype=int)
    for j in range(reihe.min(), reihe.max() + 1):
        wo = reihe == j
        kanten = X0 - .5 - rg.uniform(0, STEIN_LANG[1]) + np.cumsum(rg.uniform(*STEIN_LANG, size=80))
        xr = x[wo]
        i = np.clip(np.searchsorted(kanten, xr), 1, len(kanten) - 1)
        dx = np.minimum(xr - kanten[i - 1], kanten[i] - xr)
        oben = Z0 + j * STEIN_REIHE
        dz = np.minimum(z[wo] - oben, oben + STEIN_REIHE - z[wo])
        ecke = (dx < STEIN_ECKE) & (dz < STEIN_ECKE)
        rand[wo] = np.where(ecke, STEIN_ECKE - np.hypot(STEIN_ECKE - dx, STEIN_ECKE - dz), np.minimum(dx, dz))
        nummer[wo] = (j - reihe.min()) * 100 + i
    hell = np.clip(1.0 + rg.normal(0, .40, 20000), .44, 1.37)    # oben knapp, sonst leuchten einzelne Steine
    warm = rg.uniform(-.045, .045, 20000)
    fuge = np.clip((STEIN_FUGE / 2 + (h.rausch(.25, 2) - .5) * .022 - rand) * PX / 1.6 + .5, 0, 1)
    w = warm[nummer]
    c = np.array(STEIN_FARBE) * (hell[nummer] * (1 + (h.rausch(.12, 2) - .5) * .22))[..., None] * np.dstack((1 + w, np.ones((H, B)), 1 - w))
    bild = Image.fromarray(np.uint8(np.clip(misch(np.clip(c, 0, 1), FUGE_FARBE, fuge), 0, 1) * 255 + .5), "RGB")
    bild = bild.filter(ImageFilter.UnsharpMask(radius=4, percent=70, threshold=0))    # Kanten halten im verkleinerten Bild (Mipmaps)
    return np.asarray(bild).astype(np.float64) / 255.0


def stein(h):
    """Stufe 3: die Steine des Pflasters mit Fugen, darauf die Spuren: Ruß am Ofen, Schatten an der Wand, etwas Moos."""
    n2 = h.rausch(.8)
    innen = kasten(-7.5, 7.5, -6.55, -1.7, .03)
    russ = np.clip(h.fleck(4.9, -4.35, 1.5, .95, .8), 0, 1) * .62
    wand = np.clip(1 - np.abs(np.mgrid[0:H, 0:B][0] / PX + Z0 + 2.25) / .55, 0, 1) * .30 * (n2 > .35)
    moos = np.clip((h.rausch(1.1) - .62) * 2.2, 0, .30)
    c = misch(np.zeros((H, B, 3)) + np.array((.24, .25, .15)), (.07, .065, .06), np.clip(russ / (russ + wand + moos + 1e-6), 0, 1))
    spur = np.clip(russ + wand + moos, 0, .7) * innen
    # Türstufen frei, und Abstand zum Zaun: sonst färben die Steine auch Pfostenfüße und untere Riegel
    grund = STEIN_DECKUNG * stufen_frei() * kasten(-7.38, 7.36, -6.44, -1.70, .02)
    steinfarbe = steine(h)                                      # nach den Spuren, damit diese wie bisher liegen
    deck = 1 - (1 - grund) * (1 - spur)
    farbe = (steinfarbe * (grund * (1 - spur))[..., None] + c * spur[..., None]) / np.maximum(deck, 1e-6)[..., None]
    return farbe, deck


STUFEN = {1: erde, 2: werk, 3: stein}

# ── Zusammensetzen auf die ganze Fläche ──────────────────────────────────────────────────────────────────────────────────
GB, GT = M.BODEN_BREITE, M.BODEN_TIEFE
CB, CH = round(GB * PX), round(GT * PX)


def linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - 0.055)


def alter_fleck():
    """Der heutige Schmiedefleck, auf der Leinwand in Hausmaßen: so groß wie die Sockelplatte samt weichem Rand."""
    bild = Image.open(TEXTUREN / Path(M.ALTFLECK).relative_to("texturen")).convert("RGBA")
    breit = M.SOCKEL_WELT[0] / (1 - M.FLECK_RAND) / M.HAUS_SKALA[0]
    tief = M.SOCKEL_WELT[1] / (1 - M.FLECK_RAND) / M.HAUS_SKALA[1]
    # Lage der Fleckkanten in Leinwandpunkten (Bruchteile erhalten, deshalb mit Rahmen skalieren)
    links, oben = (-breit / 2 + GB / 2) * PX, (-tief / 2 + GT / 2) * PX
    sx, sy = bild.width / (breit * PX), bild.height / (tief * PX)
    feld = bild.transform((CB, CH), Image.AFFINE, (sx, 0, -links * sx, 0, sy, -oben * sy), resample=Image.BILINEAR, fillcolor=(0, 0, 0, 0))
    a = np.asarray(feld).astype(np.float64) / 255.0
    return a[..., :3], a[..., 3]


def vieleck_maske(vielecke, weich=0.006):
    """Vielecke in Bau-Koordinaten (x, y = -z) als Maske 0..1 auf der Leinwand, vierfach fein gerechnet."""
    fein = 4
    i = Image.new("L", (CB * fein, CH * fein))
    d = ImageDraw.Draw(i)
    for v in vielecke:
        d.polygon([((x + GB / 2) * PX * fein, (-y + GT / 2) * PX * fein) for x, y in v], fill=255)
    i = i.resize((CB, CH), Image.BOX)
    if weich:
        i = i.filter(ImageFilter.GaussianBlur(weich * PX))
    return np.asarray(i).astype(np.float64) / 255.0


def auf_leinwand(c, a):
    """Das Hofbild (X0..X1, Z0..Z1) an seine Stelle auf der Leinwand."""
    x, y = round((X0 + GB / 2) * PX), round((Z0 + GT / 2) * PX)
    cf, af = np.zeros((CH, CB, 3)), np.zeros((CH, CB))
    cf[y:y + H, x:x + B], af[y:y + H, x:x + B] = np.clip(c, 0, 1), np.clip(a, 0, 1)
    return cf, af


def bild(stufe):
    c2, a2 = auf_leinwand(*STUFEN[stufe](Hofbild()))
    c1, a1 = alter_fleck()
    m1, m2 = M.ALTFLECK_MIX, M.BODEN_MIX
    if stufe == 2:                                              # Platten: fast durchsichtig, nur Staub und Ruß
        platten = vieleck_maske([p for _, p, _ in form.wegplatten(random.Random(21))])
        a1 = a1 * (1 - platten)
        a2 = a2 * (1 - 0.72 * platten)
    elif stufe == 3:                                            # Pflaster: nur die Spuren; daneben nur der alte Fleck
        pflaster = vieleck_maske([M.PFLASTER_ECKEN])
        a1 = a1 * (1 - pflaster)
        a2 = a2 * pflaster
        m2 = 0.9
    w1, w2 = a1 * m1, a2 * m2
    deck = 1 - (1 - w1) * (1 - w2)
    farbe = (linear(c1) * (w1 * (1 - w2))[..., None] + linear(c2) * w2[..., None]) / np.maximum(deck, 1e-6)[..., None]
    alpha = np.clip(deck / M.BODEN_MIX, 0, 1)
    return verkleinern(srgb(farbe), alpha)


def verkleinern(c, a):
    """Auf 1024 x 1024 (mit vorgewichteter Farbe, damit keine dunklen Säume entstehen)."""
    n = M.BODEN_BILD

    def klein(k):
        return np.asarray(Image.fromarray(k.astype(np.float32), "F").resize((n, n), Image.BOX), dtype=np.float64)

    ak = np.clip(klein(a), 0, 1)
    ck = np.dstack([klein(c[..., i] * a) for i in range(3)]) / np.maximum(ak, 1e-6)[..., None]
    mittel = (c * a[..., None]).sum((0, 1)) / max(a.sum(), 1e-6)
    ck = np.where((ak > 0.004)[..., None], ck, mittel)
    stufe = 3.0                                                 # Farbe in Dreierschritten, Deckung in Viererschritten: kleiner auf der Platte
    rgb = np.clip(np.round(ck * 255 / stufe) * stufe, 0, 255)
    al = np.clip(np.round(ak * 255 / 4.0) * 4.0, 0, 255)
    return Image.fromarray(np.dstack((rgb, al)).astype(np.uint8), "RGBA")


def main():
    ordner = Path(sys.argv[1]) if len(sys.argv) > 1 else TEXTUREN / "bodenflecke"
    ordner.mkdir(parents=True, exist_ok=True)
    for stufe in (1, 2, 3):
        ziel = ordner / ("hof_schmied_%d.png" % stufe)
        bild(stufe).save(ziel, optimize=True, compress_level=9)
        print("[boden] %s %d Byte" % (ziel.name, ziel.stat().st_size))


if __name__ == "__main__":
    main()
