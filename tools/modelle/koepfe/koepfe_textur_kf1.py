"""Texturkorrektur KF-1 an 17 Köpfen der Fassung v6 (nur Farbe, kein Blender nötig).

Aufruf (Python mit numpy, scipy, Pillow):
    python3 koepfe_textur_kf1.py <koepfe-ordner-quelle> <koepfe-ordner-ziel> [kopf ...] [--bilder=<ordner>]

Liest je Kopf die GLB aus <quelle>/<kopf>/, malt die eingebetteten Farbbilder (Haut, Ohren, bei
e_w4 die Augen) nach und schreibt die GLB nach <ziel>/<kopf>/. Netz, Formschlüssel, UVs, Gelenke,
Materialien und Dateinamen bleiben bitgleich (glb_bilder.pruefe_gleich bricht sonst ab).

Gerechnet wird in OKLab. Wo ein Bereich liegt, bestimmt die Lage der Ecken im Raum (Y oben,
Z vorn), in die UV-Fläche gerastert: so gibt es an UV-Nähten keine Kanten.

Bausteine:
    ausgleich   großflächige Helligkeits- und Farbunterschiede durch den Hautton ersetzen,
                feine Zeichnung bleibt (heller Streifen am Hinterkopf, fleckige Rückseiten, Hals)
    fleck       eine Stelle an ihre Umgebung angleichen
    ton         Farbton im Hautbereich verschieben
    malen       gemalte Struktur: Höhlungen dunkler, Kanten heller, weiche Pinselflächen, warme Zonen
    ohren       Ohrtextur auf den Hautton des Kopfes neben dem Ohr ziehen

Ändert ein Kopf seinen Gesichtston, steht der neue Hautbezug am Ende in der Ausgabe
(für <kopf>_v6_hautbezug.json und editor_koepfe.json).
"""
import glob
import io
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb, pruefe_gleich  # noqa: E402

# ---------------------------------------------------------------- Farbe


def srgb_zu_lab(rgb8):
    c = rgb8.astype(np.float32) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    l = 0.4122214708 * c[..., 0] + 0.5363325363 * c[..., 1] + 0.0514459929 * c[..., 2]
    m = 0.2119034982 * c[..., 0] + 0.6806995451 * c[..., 1] + 0.1073969566 * c[..., 2]
    s = 0.0883024619 * c[..., 0] + 0.2817104553 * c[..., 1] + 0.6299787170 * c[..., 2]
    l, m, s = np.cbrt(l), np.cbrt(m), np.cbrt(s)
    return np.stack([0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                     1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                     0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s], -1).astype(np.float32)


def lab_zu_srgb(lab):
    l = lab[..., 0] + 0.3963377774 * lab[..., 1] + 0.2158037573 * lab[..., 2]
    m = lab[..., 0] - 0.1055613458 * lab[..., 1] - 0.0638541728 * lab[..., 2]
    s = lab[..., 0] - 0.0894841775 * lab[..., 1] - 1.2914855480 * lab[..., 2]
    l, m, s = l ** 3, m ** 3, s ** 3
    c = np.stack([4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
                  -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
                  -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s], -1)
    c = np.clip(c, 0, 1)
    c = np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
    return np.clip(c * 255.0 + 0.5, 0, 255).astype(np.uint8)


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- Netz in die UV-Fläche


def rastern(uv, idx, werte, n):
    """Rastert je Ecke gegebene Werte (k Spalten) in ein n x n-Bild. Gibt Bild und Deckung zurück."""
    k = werte.shape[1]
    bild = np.zeros((n, n, k), np.float32)
    deck = np.zeros((n, n), bool)
    p = uv * n - 0.5
    for t in idx:
        a, b, c = p[t]
        x0, x1 = int(np.floor(min(a[0], b[0], c[0]))) - 1, int(np.ceil(max(a[0], b[0], c[0]))) + 1
        y0, y1 = int(np.floor(min(a[1], b[1], c[1]))) - 1, int(np.ceil(max(a[1], b[1], c[1]))) + 1
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, n - 1), min(y1, n - 1)
        if x1 < x0 or y1 < y0:
            continue
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-12:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        w0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
        w1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
        w2 = 1 - w0 - w1
        e = -0.02  # kleiner Rand, damit an Kanten keine Lücken bleiben
        drin = (w0 >= e) & (w1 >= e) & (w2 >= e)
        if not drin.any():
            continue
        v = w0[drin, None] * werte[t[0]] + w1[drin, None] * werte[t[1]] + w2[drin, None] * werte[t[2]]
        bild[ys[drin], xs[drin]] = v
        deck[ys[drin], xs[drin]] = True
    return bild, deck


def auffuellen(bild, deck):
    """Füllt ungedeckte Bildpunkte mit dem nächsten gedeckten Wert."""
    _, (iy, ix) = nd.distance_transform_edt(~deck, return_indices=True)
    return bild[iy, ix]


def kruemmung(pos, nor, idx):
    """Je Ecke: >0 Höhlung, <0 Kante (Abstand zum Mittel der Nachbarn entlang der Normalen)."""
    schl = np.round(pos, 4)
    _, erst, rueck = np.unique(schl, axis=0, return_index=True, return_inverse=True)
    rueck = rueck.reshape(-1)
    m = len(erst)
    p = pos[erst]
    nn = np.zeros((m, 3))
    np.add.at(nn, rueck, nor)
    nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9)
    summe = np.zeros((m, 3))
    zahl = np.zeros(m)
    f = rueck[idx]
    for i, j in ((0, 1), (1, 2), (2, 0), (1, 0), (2, 1), (0, 2)):
        np.add.at(summe, f[:, i], p[f[:, j]])
        np.add.at(zahl, f[:, i], 1)
    mittel = summe / np.maximum(zahl, 1)[:, None]
    k = np.einsum('ij,ij->i', mittel - p, nn)
    for _ in range(2):  # weich: zweimal über die Nachbarn mitteln
        s = np.zeros(m)
        np.add.at(s, f[:, 0], k[f[:, 1]] + k[f[:, 2]])
        np.add.at(s, f[:, 1], k[f[:, 0]] + k[f[:, 2]])
        np.add.at(s, f[:, 2], k[f[:, 0]] + k[f[:, 1]])
        k = 0.5 * k + 0.5 * s / np.maximum(zahl, 1)
    return k[rueck]


class Rauschen:
    """Weiches Rauschen im Raum (Gitter mit Zufallswerten, kubisch gelesen): nahtlos über UV-Nähte."""

    def __init__(self, saat):
        self.z = np.random.RandomState(saat)

    def feld(self, P, masstab, streckung=(1, 1, 1)):
        g = self.z.rand(24, 24, 24).astype(np.float32)
        q = (P / (np.array(streckung) * masstab) + 100.0) % 21.0 + 1.0
        w = nd.map_coordinates(g, [q[..., 0], q[..., 1], q[..., 2]], order=3, mode='wrap')
        return (w - 0.5) * 2.0

    def pinsel(self, P):
        """Pinselflächen: zwei Größen, die grobe leicht in Stufen gelegt (Flächen statt Verlauf)."""
        a = self.feld(P, 0.30, (1.6, 0.8, 1.2))
        a = a + 0.6 * (np.round(a * 3.0) / 3.0 - a)
        b = self.feld(P, 0.11, (1.8, 0.7, 1.0))
        return 0.65 * a + 0.35 * b


# ---------------------------------------------------------------- Kopf


class Kopf:
    def __init__(self, ordner, name):
        self.name = name
        self.ordner = ordner
        self.pfad = glob.glob(os.path.join(ordner, name, f'{name}_kopf_v6*.glb'))[0]
        self.g = Glb(self.pfad)
        self.ersatz = {}
        bilder = self.g.j['images']
        self.haut_i = [i for i, im in enumerate(bilder)
                       if ('haut_farbe' in im['name'] or 'albedo' in im['name']) and 'ohr' not in im['name']][0]
        self.rgb0 = np.asarray(Image.open(io.BytesIO(self.g.bild_bytes(self.haut_i))).convert('RGB'))
        self.lab = srgb_zu_lab(self.rgb0)
        self.lab0 = self.lab.copy()
        n = self.lab.shape[0]
        pos, uv, nor, idx = self.g.netz('_Kopf', '_Haut')
        kr = kruemmung(pos, nor, idx)
        werte = np.concatenate([pos, kr[:, None]], 1)
        klein, deck = rastern(uv, idx, werte, n // 2)
        klein = auffuellen(klein, deck)
        gross = nd.zoom(klein, (2, 2, 1), order=1)
        self.P = gross[..., :3]
        self.C = gross[..., 3]
        self.deck = nd.zoom(deck.astype(np.float32), 2, order=1) > 0.5
        mp = glob.glob(os.path.join(ordner, name, '*hautmaske.png'))[0]
        mk = np.asarray(Image.open(mp).convert('RGB').resize((n, n), Image.BILINEAR)).astype(np.float32) / 255.0
        self.haut = mk[..., 0]
        self.lippe = mk[..., 1]
        self.braue = np.clip(1 - mk[..., 0] - mk[..., 1], 0, 1)
        self.merk = json.load(open(glob.glob(os.path.join(ordner, name, '*_merkmale.json'))[0]))['zonen']
        self.bezug_datei = glob.glob(os.path.join(ordner, name, '*_hautbezug.json'))[0]
        self.bezug = np.array(json.load(open(self.bezug_datei))['hautbezug_oklab'], np.float32)
        self.auge = {n['name'][-1]: np.array(n['translation'], np.float32) for n in self.g.j['nodes']
                     if n.get('name', '').endswith(('_Auge_L', '_Auge_R'))}
        self.rausch = Rauschen(sum(ord(c) for c in name))
        self._tief = {}

    # -- Hilfen
    def zone(self, z):
        return np.array(self.merk[z], np.float32)

    def tief(self, sigma, lab=None):
        """Tiefe Frequenzen: Weichzeichner nur über gedeckte Bildpunkte."""
        lab = self.lab if lab is None else lab
        d = self.deck.astype(np.float32)
        nenner = np.maximum(nd.gaussian_filter(d, sigma), 1e-4)
        return np.stack([nd.gaussian_filter(lab[..., i] * d, sigma) / nenner for i in range(3)], -1)

    def abstand(self, c):
        return np.linalg.norm(self.P - np.asarray(c, np.float32), axis=-1)

    def gesicht(self):
        """1 im Gesicht (vorn, zwischen Kinn und Stirn), 0 an Hinterkopf, Scheitel und Hals."""
        x, y, z = self.P[..., 0], self.P[..., 1], self.P[..., 2]
        kinn = self.zone('kinn')[1]
        return stufe(0.10, 0.62, z) * (1 - stufe(0.80, 1.12, y)) * stufe(kinn - 0.40, kinn - 0.12, y)

    # -- Bausteine
    def ausgleich(self, hinten=1.0, hals=0.0, seiten=None, fein=0.8, sigma=22, hell=0.955, satt=1.06, ziel=None):
        """Ersetzt außerhalb des Gesichts die tiefen Frequenzen durch den Hautton.
        hinten/hals: Stärke an Hinterkopf mit Scheitel bzw. am vorderen Hals; fein: Anteil der feinen Zeichnung, der bleibt.
        Der Hautton ist der Hautbezug, verschoben wie das Gesicht bis hierher (ton() vor ausgleich() wirkt also mit)."""
        x, y, z = self.P[..., 0], self.P[..., 1], self.P[..., 2]
        kinn = self.zone('kinn')[1]
        w_hinten = np.maximum(1 - stufe(0.10, 0.62, z), stufe(0.80, 1.12, y))
        w_hals = (1 - stufe(kinn - 0.40, kinn - 0.12, y)) * stufe(0.0, 0.5, z)
        w = np.clip(np.maximum(w_hinten * hinten, w_hals * hals), 0, 1)
        if seiten is not None:  # Wangen- und Schläfenseiten teilweise mitnehmen
            w = np.maximum(w, seiten * stufe(0.45, 0.75, np.abs(x)) * (1 - stufe(0.55, 0.9, z)))
        zt = (self.bezug_neu().astype(np.float32) if ziel is None else np.asarray(ziel, np.float32)) * np.array([hell, satt, satt], np.float32)
        low = self.tief(sigma)
        self.lab = self.lab + w[..., None] * ((zt - low) + (fein - 1.0) * (self.lab - low))
        return w

    def fleck(self, c, r, staerke=1.0, nur_farbe=False, sigma=14, spiegeln=False, ersetzen=False):
        """Gleicht die Stelle um c (Radius r, im Raum) an den Ring um sie herum an."""
        for cc in ([c, (-c[0], c[1], c[2])] if spiegeln else [c]):
            d = self.abstand(cc)
            w = (1 - stufe(0.55 * r, r, d)) * staerke
            ring = (d > r) & (d < 1.6 * r) & self.deck
            if ring.sum() < 20:
                continue
            ref = np.median(self.lab[ring], axis=0)
            diff = ref - (self.lab if ersetzen else self.tief(sigma))
            if nur_farbe:
                diff[..., 0] = 0
            self.lab = self.lab + w[..., None] * diff

    def ton(self, gewicht=None, hell=1.0, satt=1.0, da=0.0, db=0.0):
        w = self.haut if gewicht is None else gewicht * self.haut
        neu = self.lab * np.array([hell, satt, satt], np.float32) + np.array([0, da, db], np.float32)
        self.lab = self.lab + w[..., None] * (neu - self.lab)

    def malen(self, gesicht=1.0, rest=0.6, hoehlung=1.0, pinsel=1.0, waerme=1.0, zeichnung=0.0):
        """Gemalte Struktur. gesicht/rest: Stärke im Gesicht bzw. am übrigen Kopf."""
        g = self.gesicht()
        st = (g * gesicht + (1 - g) * rest) * self.haut
        # Höhlungen dunkler und etwas wärmer, Kanten heller (ganz weich)
        k = np.clip(self.C / 0.035, -0.4, 1)
        self.lab[..., 0] -= st * hoehlung * 0.030 * k * (1 + 1.2 * (1 - g))
        self.lab[..., 1] += st * hoehlung * 0.004 * np.clip(k, 0, 1)
        # Pinselflächen: Helligkeit und Farbe unabhängig voneinander
        p1, p2, p3 = (self.rausch.pinsel(self.P) for _ in range(3))
        gross = self.rausch.feld(self.P, 0.75)
        self.lab[..., 0] += (1 - g) * rest * self.haut * pinsel * (0.028 * p1 + 0.030 * gross)
        self.lab[..., 1] += (1 - g) * rest * self.haut * pinsel * (0.008 * p3 + 0.006 * gross)
        self.lab[..., 0] += st * pinsel * 0.014 * p1
        self.lab[..., 1] += st * pinsel * 0.0035 * p2
        self.lab[..., 2] += st * pinsel * 0.0040 * p3
        # warme Zonen: Wangen, Nasenspitze; kühler unter den Augen
        if waerme:
            wx, wy, wz = self.zone('wangen')
            warm = np.zeros(self.haut.shape, np.float32)
            for sx in (-1, 1):
                warm += np.exp(-(self.abstand((sx * wx * 0.85, wy - 0.05, wz + 0.1)) / 0.26) ** 2)
            warm += 0.7 * np.exp(-(self.abstand(self.zone('nase')) / 0.16) ** 2)
            self.lab[..., 1] += g * self.haut * waerme * 0.010 * warm
            self.lab[..., 0] -= g * self.haut * waerme * 0.008 * warm
        # vorhandene Zeichnung im Gesicht verstärken (mittlere Frequenzen)
        if zeichnung:
            mitte = self.tief(5) - self.tief(40)
            self.lab[..., 0] += g * self.haut * zeichnung * mitte[..., 0]

    def weich(self, gewicht, sigma=6, staerke=0.5):
        """Nimmt mittlere Kontraste zurück (weichere Schattierung)."""
        mitte = self.tief(sigma) - self.tief(sigma * 6)
        self.lab[..., 0] -= gewicht * staerke * mitte[..., 0]

    # -- Ohren und Augen (eigene Bilder)
    def ohren(self, teil='ohr', anteil=0.9, rot=0.004):
        ox, oy, oz = self.zone('ohren')
        for seite, sx in (('L', 1), ('R', -1)):
            kand = [i for i, im in enumerate(self.g.j['images'])
                    if teil in im['name'] and 'farbe' in im['name'] and f'_{seite}_' in im['name']]
            if not kand:
                continue
            i = kand[0]
            bild = Image.open(io.BytesIO(self.g.bild_bytes(i)))
            fmt = bild.format
            rgb = np.asarray(bild.convert('RGB'))
            lab = srgb_zu_lab(rgb)
            netzname = [m['name'] for m in self.g.j['meshes'] if m['name'].endswith(f'hr_{seite}')][0]
            _, ouv, _, oidx = self.g.netz(netzname)
            _, odeck = rastern(ouv % 1.0, oidx, np.zeros((len(ouv), 1), np.float32), lab.shape[0])
            best = None
            for vz in (sx, -sx):  # Seite des Ohrs am Kopf: die mit Hautpunkten in der Nähe
                d = self.abstand((vz * abs(ox), oy, oz))
                nah = (d < 0.42) & self.deck & (self.haut > 0.9)
                if best is None or nah.sum() > best.sum():
                    best = nah
            kopfton = np.median(self.lab[best], axis=0)
            ohrton = np.median(lab[odeck], axis=0)
            neu = lab.copy()
            neu[..., 0] *= 1 + anteil * (kopfton[0] / ohrton[0] - 1)
            neu[..., 1:] += anteil * (kopfton[1:] - ohrton[1:])
            neu[..., 1] += rot  # Ohr bleibt eine Spur rosiger
            self._bild_setzen(i, lab_zu_srgb(neu), fmt, bild)

    def augen(self, satt=0.62, hell=0.88):
        """Dämpft die Iris (Bildpunkte mit kräftiger Farbe), das Weiß bleibt."""
        i = self.g.bild_index('_auge')
        bild = Image.open(io.BytesIO(self.g.bild_bytes(i)))
        lab = srgb_zu_lab(np.asarray(bild.convert('RGB')))
        ch = np.hypot(lab[..., 1], lab[..., 2])
        w = nd.gaussian_filter(stufe(0.045, 0.085, ch), 1.5)
        lab[..., 1:] *= (1 + w * (satt - 1))[..., None]
        lab[..., 0] *= 1 + w * (hell - 1)
        self._bild_setzen(i, lab_zu_srgb(lab), bild.format, bild)

    def _bild_setzen(self, i, rgb, fmt, vorlage=None):
        puffer = io.BytesIO()
        bild = Image.fromarray(rgb, 'RGB')
        if vorlage is not None and vorlage.mode == 'RGBA':
            bild.putalpha(vorlage.getchannel('A'))
        if fmt == 'JPEG':
            bild.convert('RGB').save(puffer, 'JPEG', quality=95, subsampling=0)
            self.ersatz[i] = (puffer.getvalue(), 'image/jpeg')
        else:
            bild.save(puffer, 'PNG', optimize=True)
            self.ersatz[i] = (puffer.getvalue(), 'image/png')

    # -- Abschluss
    def bezug_neu(self):
        """Hautbezug nach der Änderung: alter Bezug, verschoben wie der Hautton in Wangen und Stirn."""
        w = np.zeros(self.haut.shape, bool)
        wx, wy, wz = self.zone('wangen')
        for c in ((wx * 0.8, wy, wz + 0.1), (-wx * 0.8, wy, wz + 0.1), self.zone('stirn') + np.array([0, 0.15, 0])):
            w |= self.abstand(c) < 0.22
        w &= self.deck & (self.haut > 0.95)
        a, b = self.lab0[w].mean(0), self.lab[w].mean(0)
        return np.array([self.bezug[0] * b[0] / a[0], self.bezug[1] + b[1] - a[1], self.bezug[2] + b[2] - a[2]])

    def schreiben(self, zielordner, bilder=None):
        # außerhalb der UV-Fläche bleibt das alte Bild; am Rand weich übergehen, damit Mipmaps nichts Fremdes holen
        rand = nd.gaussian_filter(nd.binary_dilation(self.deck, iterations=12).astype(np.float32), 3)[..., None]
        lab = self.lab0 + rand * (self.lab - self.lab0)
        rgb = lab_zu_srgb(lab)
        fmt = Image.open(io.BytesIO(self.g.bild_bytes(self.haut_i))).format
        self._bild_setzen(self.haut_i, rgb, fmt)
        ziel = os.path.join(zielordner, self.name, os.path.basename(self.pfad))
        os.makedirs(os.path.dirname(ziel), exist_ok=True)
        tmp = ziel + '.neu'
        self.g.schreiben(tmp, self.ersatz)
        geaendert = pruefe_gleich(self.pfad, tmp)
        os.replace(tmp, ziel)
        if bilder:
            os.makedirs(bilder, exist_ok=True)
            Image.fromarray(self.rgb0).resize((1024, 1024), Image.LANCZOS).save(os.path.join(bilder, f'{self.name}_albedo_vorher.jpg'), quality=90)
            Image.fromarray(rgb).resize((1024, 1024), Image.LANCZOS).save(os.path.join(bilder, f'{self.name}_albedo_nachher.jpg'), quality=90)
        return geaendert


# ---------------------------------------------------------------- Rezepte je Kopf


def streifen(k, **kw):
    """Elben und Halblinge mit hellem Streifen: Hinterkopf, Scheitel und Seiten auf den Hautton."""
    k.ausgleich(hinten=1.0, hals=kw.get('hals', 0.45), seiten=kw.get('seiten', 0.6), fein=0.8)
    k.malen(gesicht=kw.get("gesicht", 0.0), rest=1.0, waerme=0.0, zeichnung=kw.get('zeichnung', 0.0))


def r_e_w1(k):
    streifen(k, hals=1.0)
    k.ohren()


def r_e_m4(k):
    ox, oy, oz = k.zone('ohren')
    streifen(k, hals=0.8)
    k.fleck((ox, oy, oz - 0.25), 0.30, 0.8, spiegeln=True)  # dunkler Fleck hinter dem Ohr
    k.ohren()


def r_e_m1(k):
    k.ton(k.gesicht(), hell=1.0, satt=1.22, da=0.004, db=0.004)  # Gesicht wärmer (war grau gegen Hals und Ohr)
    streifen(k, hals=0.8, gesicht=0.8, zeichnung=0.25)
    k.ohren()


def r_e_w4(k):
    ax, ay, az = k.zone('augen')
    for sx in (-1, 1):  # Rot um die Augen zurücknehmen
        k.fleck((sx * 0.29, ay, az - 0.05), 0.26, 0.65, nur_farbe=True, sigma=18)
    streifen(k, gesicht=0.8, zeichnung=0.25)
    k.augen()
    k.ohren()


def r_e_m3(k):
    streifen(k, gesicht=0.8, zeichnung=0.25)
    k.ohren()


def r_e_w2(k):
    streifen(k, hals=1.0)
    k.ohren()


def r_e_w3(k):
    streifen(k, hals=1.0)
    k.ohren()


def r_h_m2(k):
    k.ausgleich(hinten=1.0, hals=0.85, seiten=0.6, fein=0.8)  # weißer Fleck hinten, gelblicher Hals
    k.malen(gesicht=0.0, rest=0.7, waerme=0.0)


def r_h_m4(k):
    streifen(k, hals=0.5)


def r_h_w2(k):
    streifen(k, hals=0.5)


def r_m_m3(k):
    k.ton(hell=0.97, satt=1.12, da=0.002)  # weniger blass; bleibt im Spiel sichtbar (Hautbezug unverändert)
    k.ausgleich(hinten=0.6, hals=0.5, fein=0.9)
    k.malen(gesicht=1.0, rest=0.7, hoehlung=1.3, zeichnung=0.45)


def r_m_m1(k):
    k.ton(hell=1.0, satt=0.88, da=-0.001)  # weniger orange; bleibt im Spiel sichtbar (Hautbezug unverändert)
    k.ausgleich(hinten=0.5, hals=0.6, fein=0.9)


def r_z_w2(k):
    g = k.gesicht()
    y = k.P[..., 1]
    ay = k.zone('augen')[1]
    # Brauen heller und schmaler: Rand der Brauenmaske ganz, Kern teilweise auf den Hautton
    braue = k.braue * stufe(ay + 0.02, ay + 0.08, y)
    kern = nd.gaussian_filter(braue, 4)
    rand = np.clip(nd.gaussian_filter(nd.binary_dilation(braue > 0.15, iterations=5).astype(np.float32), 3), 0, 1)
    w = np.clip(rand * (1.0 - 0.55 * stufe(0.35, 0.75, kern)), 0, 1)
    haut_um = k.tief(30, np.where((k.haut > 0.95)[..., None], k.lab, k.tief(30)))
    k.lab = k.lab + (w * 0.9)[..., None] * (haut_um - k.lab) * np.array([0.75, 0.6, 0.6], np.float32)
    # Lippen voller: rosiger, dazu der Saum der Lippenmaske leicht mitgefärbt
    saum = np.clip(nd.gaussian_filter(k.lippe, 5) * 1.6, 0, 1)
    k.lab[..., 1] += 0.016 * saum
    k.lab[..., 0] -= 0.012 * saum * (1 - k.lippe)
    # Kiefer- und Mundwinkelschatten weicher, Haut etwas heller und rosiger, Wangen warm
    kinn = k.zone('kinn')[1]
    unten = g * (1 - stufe(kinn + 0.25, kinn + 0.6, y))
    k.weich(g * 0.6 + unten * 0.4, sigma=6, staerke=0.45)
    k.weich(unten, sigma=20, staerke=0.35)
    k.ton(g, hell=1.02, satt=0.96, da=0.003)
    k.malen(gesicht=0.5, rest=0.0, hoehlung=0.0, pinsel=0.3, waerme=1.2)


def flach(k, **kw):
    """Ork und Oger: fleckige Rückseite glätten und neu mit ruhiger Struktur malen."""
    k.ausgleich(hinten=1.0, hals=kw.get('hals', 0.3), seiten=0.5, fein=kw.get('fein', 0.45), hell=kw.get('hell', 0.93), satt=1.0)
    k.malen(gesicht=0.0, rest=0.8, waerme=0.0)


def r_ork_m2(k):
    for a in k.auge.values():  # dunkle Flecken am äußeren Augenwinkel: mit dem Hautton daneben übermalen
        k.fleck((a[0] + np.sign(a[0]) * 0.155, a[1] - 0.01, a[2] - 0.05), 0.165, 1.0, ersetzen=True)
    flach(k)
    k.ohren(teil='ohr')


def r_ork_m1(k):
    n = k.zone('nase')
    k.fleck((n[0], n[1] + 0.05, n[2] - 0.05), 0.42, 1.0, nur_farbe=True, sigma=30)
    k.fleck((n[0], n[1] + 0.02, n[2]), 0.30, 1.0, nur_farbe=True, sigma=24)
    k.fleck((n[0], n[1], n[2] + 0.05), 0.22, 1.0, nur_farbe=True, sigma=16)  # Nase grün statt braun-orange
    k.ohren(teil='ohr')


def r_oger_m1(k):
    flach(k)


def r_oger_m2(k):
    flach(k, fein=0.3, hals=0.4)  # auch die Nahtlinie im Nacken


REZEPTE = {'m_m3': r_m_m3, 'm_m1': r_m_m1, 'z_w2': r_z_w2, 'e_w1': r_e_w1, 'e_m4': r_e_m4, 'e_m1': r_e_m1,
           'e_w4': r_e_w4, 'e_m3': r_e_m3, 'e_w2': r_e_w2, 'e_w3': r_e_w3, 'h_m2': r_h_m2, 'h_m4': r_h_m4,
           'h_w2': r_h_w2, 'ork_m2': r_ork_m2, 'ork_m1': r_ork_m1, 'oger_m1': r_oger_m1, 'oger_m2': r_oger_m2}


def main():
    arg = [a for a in sys.argv[1:] if not a.startswith('--')]
    bilder = next((a.split('=', 1)[1] for a in sys.argv[1:] if a.startswith('--bilder=')), None)
    quelle, ziel = arg[0], arg[1]
    for name in (arg[2:] or list(REZEPTE)):
        k = Kopf(quelle, name)
        REZEPTE[name](k)
        bz = k.bezug_neu()
        geaendert = k.schreiben(ziel, bilder)
        print(name, 'Bilder:', ', '.join(geaendert), '| Hautbezug alt', [round(float(v), 4) for v in k.bezug],
              'neu', [round(float(v), 4) for v in bz], flush=True)


if __name__ == '__main__':
    main()
