"""Sammelbild (Farbe und Normalen) der Ausstattung: Bilder von Kohlenschaufel, Sortierbord und Faltenbalg auf die halbe Kante, dazu Leder, Holzkohle und Wasser gerechnet.
Aufruf: python -I bild.py <game/assets/modelle> <ausgabeordner>"""
import io
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

modelle, aus = Path(sys.argv[1]), Path(sys.argv[2])
R = np.random.default_rng(2512)


def bilder(name):
    d = (modelle / 'innen' / 'props' / (name + '.glb')).read_bytes()
    lang = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + lang])
    roh = d[28 + lang:]
    erg = {}
    for bild in j['images']:
        v = j['bufferViews'][bild['bufferView']]
        erg['normal' if 'normal' in bild['name'] else 'farbe'] = Image.open(io.BytesIO(roh[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']])).convert('RGB')
    return erg


def rauschen(b, h, zellen):
    """Weiches Rauschen 0..1 in b x h aus einem groben Gitter."""
    grob = Image.fromarray((R.random((max(2, zellen * h // b), zellen)) * 255).astype(np.uint8))
    return np.asarray(grob.resize((b, h), Image.BICUBIC), dtype=np.float32) / 255


def linien(b, h, anzahl, laenge, streu, senkrecht):
    """Kurze, leicht wellige Striche (Risse, Falten) als Maske 0..1."""
    m = np.zeros((h, b), np.float32)
    for _ in range(anzahl):
        x, y = R.uniform(0, b), R.uniform(0, h)
        w = (np.pi / 2 if senkrecht else 0) + R.uniform(-streu, streu)
        for i in range(int(R.uniform(0.4, 1.0) * laenge)):
            w += R.uniform(-0.12, 0.12)
            x, y = x + np.cos(w), y + np.sin(w)
            for dx in (0, 1):
                m[int(y) % h, (int(x) + dx) % b] = 1
    return m


def normalen(hoehe, staerke):
    """OpenGL-Normalenbild aus einer Hoehe (Bildzeilen laufen nach unten)."""
    du = np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)
    dz = np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)
    n = np.stack((-du * staerke, dz * staerke, np.ones_like(hoehe)), -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).round().astype(np.uint8))


def leder():
    b, h = 512, 256
    korn = rauschen(b, h, 160)
    flecke = rauschen(b, h, 12) * 0.6 + rauschen(b, h, 40) * 0.4
    falten = linien(b, h, 90, 40, 0.5, False)
    hell = 0.78 + 0.34 * flecke + 0.12 * (korn - 0.5) - 0.20 * falten
    ton = np.ones((h, 1, 1), np.float32)            # drei Streifen: unten dunkel, Mitte wie gehabt, oben hell (je Schuerze eine Farbe)
    ton[h - h // 3:], ton[:h // 3] = 0.66, 1.42
    farbe = np.clip(np.array((104, 66, 40), np.float32) * hell[..., None] * ton, 0, 255)
    return Image.fromarray(farbe.astype(np.uint8)), normalen(korn * 0.5 - falten * 1.0 + flecke, 1.2)


def kohle(grund, hell, aschig):
    """Holzkohle: Holzfaser laengs, Querrisse, helle Ascheflecken. Der Haufen ist dunkler als die Brocken obenauf."""
    b = h = 128
    faser = rauschen(b, h, 48) * np.clip(rauschen(b, h, 5) * 1.4, 0, 1)
    faser = np.asarray(Image.fromarray((faser * 255).astype(np.uint8)).resize((b, h // 6), Image.BOX).resize((b, h), Image.BICUBIC), np.float32) / 255
    risse = linien(b, h, 30, 16, 0.35, False)
    asche = np.clip((rauschen(b, h, 9) - 0.6) * 3.5, 0, 1) * rauschen(b, h, 64)
    ton = grund + hell * faser + 8 * rauschen(b, h, 20) - 12 * risse + aschig * asche
    farbe = np.clip(np.stack((ton * 1.02, ton, ton * 0.99), -1), 0, 255)
    return Image.fromarray(farbe.astype(np.uint8)), normalen(faser * 1.6 - risse * 1.4, 1.6)


def luppe():
    """Rohes Renneisen: dunkler Zunder, weich verlaufender dunkler Rost, flache Schlackenloecher (nichts, das wie Glut leuchtet)."""
    b = h = 128
    rost = np.clip((rauschen(b, h, 10) - 0.3) * 1.3, 0, 1) * 0.75
    korn = rauschen(b, h, 64)
    loch = np.clip((rauschen(b, h, 22) - 0.7) * 3, 0, 1)
    farbe = np.array((47, 43, 41), np.float32) * (1 - rost[..., None]) + np.array((70, 48, 37), np.float32) * rost[..., None]
    farbe = farbe * (0.82 + 0.36 * korn[..., None]) * (1 - 0.45 * loch[..., None])
    return Image.fromarray(np.clip(farbe, 0, 255).astype(np.uint8)), normalen(korn * 0.7 - loch * 1.4 + rost * 0.2, 2.0)


def klinge():
    """Halbfertige Klinge, quer (waagrecht im Bild): dunkler Ruecken mit Schmiedezunder, rechts die blank geschliffene Schneide; Schleifspuren laengs."""
    b = h = 256
    zunder = np.clip((rauschen(b, h, 16) - 0.52) * 3, 0, 1)
    spur = np.asarray(Image.fromarray((rauschen(b, h, 128) * 255).astype(np.uint8)).resize((b, h // 16), Image.BOX).resize((b, h), Image.BICUBIC), np.float32) / 255
    korn = rauschen(b, h, 48)
    schneide = np.clip((np.linspace(0, 1, b) - 0.58) / 0.06, 0, 1)[None, :]
    ton = (80 + 40 * (spur - 0.5) - 36 * zunder + 12 * korn) * (1 - schneide) + (178 + 40 * (spur - 0.5) + 10 * korn) * schneide
    farbe = np.clip(np.stack((ton, ton * 0.985, ton * 0.96), -1), 0, 255)
    return Image.fromarray(farbe.astype(np.uint8)), normalen(zunder * 0.5 + spur * 0.3, 0.8)


def wasser():
    """Dunkles Wasser mit gemalten Spiegelungen (der Stoff des Sammelbilds hat kein Glanzlicht) und leichten Wellen."""
    farbe = np.array((17, 21, 25), np.float32) * (0.85 + 0.3 * rauschen(128, 128, 6))[..., None]
    eigen = np.random.default_rng(1400)  # eigener Zufall, damit die anderen Felder gleich bleiben
    weich = lambda zeilen, spalten: np.asarray(Image.fromarray((eigen.random((zeilen, spalten)) * 255).astype(np.uint8))
                                               .resize((128, 128), Image.BICUBIC), np.float32) / 255
    glanz = np.clip((weich(16, 5) - 0.55) * 3.5, 0, 1)[..., None] * 0.8
    farbe = farbe * (1 - glanz) + np.array((58, 72, 88), np.float32) * glanz
    return Image.fromarray(np.clip(farbe, 0, 255).astype(np.uint8)), normalen(weich(20, 10), 1.0)


def nagelkasten(bild):
    """Sortierbord (auf halber Kante): die grauen Platten unter den Naegeln dunkler (sie lagen heller da als das Holz), die orangen Schlieren
    im Holz auf den Holzton zurueck (dunkle Maserung statt Orange). Orange Flecken auf den Platten werden Platte."""
    p = np.asarray(bild, np.float32)
    r, g = p[..., 0], p[..., 1]
    hoch = p.max(-1)
    median = lambda a: np.asarray(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(15)), np.float32)
    grau = np.clip((0.36 - (hoch - p.min(-1)) / np.maximum(hoch, 1)) / 0.06, 0, 1)                  # wenig Saettigung: Platten
    orange = np.clip((r / np.maximum(g, 1) - 1.45) / 0.15, 0, 1) * (r > 60)
    holz = np.stack((g * 1.4, g, g * 0.73), -1)                                                     # Holzton wie im uebrigen Bild
    erg = (p * (1 - orange[..., None]) + holz * orange[..., None]) * (1 - 0.45 * grau[..., None])
    weit = lambda a, f: np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(f), np.float32) / 255
    fleck = (weit(orange > 0.05, ImageFilter.MaxFilter(5)) > 0.5) & (weit(grau, ImageFilter.BoxBlur(7)) > 0.65)    # samt Rand, mitten auf Platte
    erg[fleck] = median(erg)[fleck]
    return Image.fromarray(np.clip(erg, 0, 255).astype(np.uint8))


farbe, normal = Image.new('RGB', (1024, 1024)), Image.new('RGB', (1024, 1024), (128, 128, 255))
for name, ecke in (('kohlenschaufel', (0, 0)), ('sortierbord', (512, 0)), ('faltenbalg', (0, 512))):
    b = bilder(name)
    klein = b['farbe'].resize((512, 512), Image.LANCZOS)
    farbe.paste(nagelkasten(klein) if name == 'sortierbord' else klein, ecke)
    normal.paste(b['normal'].resize((512, 512), Image.LANCZOS), ecke)
for (f, n), ecke in ((leder(), (512, 512)), (kohle(14, 22, 26), (512, 768)), (kohle(27, 46, 70), (512, 896)), (luppe(), (640, 768)),
                     (wasser(), (640, 896)), (klinge(), (768, 768))):
    farbe.paste(f, ecke)
    normal.paste(n, ecke)
farbe.save(aus / 'sammel_farbe.png', optimize=True)
normal.resize((512, 512), Image.LANCZOS).save(aus / 'sammel_normal.png', optimize=True)  # halbe Kante: Bildspeicher, die Form traegt die Struktur
print('Sammelbild', aus)
