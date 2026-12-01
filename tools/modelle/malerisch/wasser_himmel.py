#!/usr/bin/env python3
"""malerisch: Wasser-Bilder (Normalen, Schaum, Kaustik) weicher und flächiger, Schritt 4 der Umstellung (30.11.2026).

Himmel und Wolken haben keine Bilddateien (reine Shader mit Prozedur-Rauschen, Bereich darstellung), hier gibt es daher nichts umzustellen.
Die Strömungskarte (Verzerrung) bleibt unverändert, sie ist keine Farbe und kein Relief.

Quelle ist der Git-Stand QUELLE (vor der Umstellung), damit ein erneuter Lauf dasselbe ergibt. Gleiche Dateinamen und Formate (8-Bit-RGB-PNG),
alles kachelbar (Weichzeichnen im Frequenzraum, Umschlag).

Aufruf (Blender bringt numpy mit):
    ~/werkzeuge/blender/blender.sh -b --python tools/modelle/malerisch/wasser_himmel.py -- [Zielordner]
Ohne Zielordner: game/assets/texturen/realistisches_wasser/.
"""
import os
import struct
import subprocess
import sys
import zlib

import numpy as np

QUELLE = "411cdbcf"  # Stand vor der Umstellung (wie in neubau.py)
ORDNER = "game/assets/texturen/realistisches_wasser/"

# Normalen: Weichzeichner (Pixel) und Faktor auf XY. Dünung bleibt fast gleich, das feine Gekräusel wird flächiger.
NORMAL_A = dict(sigma=1.6, faktor=0.85)
NORMAL_B = dict(sigma=3.0, faktor=0.70)
SCHAUM = dict(sigma=2.2, hart=0.8)       # hart < 1: Kontrast der Flocken zu weichen Pinselflächen
KAUSTIK = dict(sigma=1.4, hart=0.9)      # je Bild des 4x4-Atlas, kachelnd in Raum


def png_lesen(daten):
    assert daten[:8] == b"\x89PNG\r\n\x1a\n"
    p, idat, w, h = 8, b"", 0, 0
    while p < len(daten):
        n, art = struct.unpack(">I4s", daten[p:p + 8])
        inh = daten[p + 8:p + 8 + n]
        if art == b"IHDR":
            w, h, tiefe, typ = struct.unpack(">IIBB", inh[:10])
            assert tiefe == 8 and typ == 2
        elif art == b"IDAT":
            idat += inh
        p += 12 + n
    roh = np.frombuffer(zlib.decompress(idat), np.uint8).reshape(h, 1 + w * 3)
    z = roh[:, 1:].reshape(h, w, 3).astype(np.int32)
    f = roh[:, 0]
    # Filter zurückrechnen (0 keiner, 1 Sub, 2 Up, 3 Average, 4 Paeth)
    out = np.zeros_like(z)
    for y in range(h):
        zeile, vor = z[y], out[y - 1] if y else np.zeros((w, 3), np.int32)
        if f[y] == 0:
            r = zeile
        elif f[y] == 2:
            r = (zeile + vor) & 255
        else:
            r = np.zeros((w, 3), np.int32)
            for x in range(w):
                a = r[x - 1] if x else 0
                b = vor[x]
                c = vor[x - 1] if x else 0
                if f[y] == 1:
                    pr = a
                elif f[y] == 3:
                    pr = (a + b) // 2
                else:
                    pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                    pr = np.where((pa <= pb) & (pa <= pc), a, np.where(pb <= pc, b, c))
                r[x] = (zeile[x] + pr) & 255
        out[y] = r
    return out.astype(np.float64) / 255.0


def png_schreiben(pfad, rgb):
    b = (np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)
    h, w, _ = b.shape
    roh = b"".join(b"\x00" + b[y].tobytes() for y in range(h))

    def chunk(art, d):
        c = struct.pack(">I", len(d)) + art + d
        return c + struct.pack(">I", zlib.crc32(art + d) & 0xFFFFFFFF)

    with open(pfad, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(roh, 9)) + chunk(b"IEND", b""))


def gauss(a, sigma):
    """Weichzeichnen im Frequenzraum, dadurch kachelbar (Umschlag)."""
    n, m = a.shape
    fy = np.fft.fftfreq(n)[:, None]
    fx = np.fft.fftfreq(m)[None, :]
    g = np.exp(-2 * (np.pi * sigma) ** 2 * (fx * fx + fy * fy))
    return np.fft.ifft2(np.fft.fft2(a) * g).real


def normale(rgb, sigma, faktor):
    xy = rgb[..., :2] * 2 - 1
    xy = np.stack([gauss(xy[..., 0], sigma), gauss(xy[..., 1], sigma)], -1) * faktor
    z = np.sqrt(np.clip(1 - (xy ** 2).sum(-1), 0, 1))
    out = np.concatenate([xy, z[..., None]], -1)
    return out * 0.5 + 0.5


def grau(rgb, sigma, hart):
    """Graubild (Shader liest R): weicher, Kontrast um den Mittelwert gesenkt; Mittelwert bleibt."""
    g = gauss(rgb[..., 0], sigma)
    m = g.mean()
    g = np.clip(m + (g - m) * hart, 0, 1)
    return np.repeat(g[..., None], 3, -1)


def quelle(name):
    return png_lesen(subprocess.check_output(["git", "show", f"{QUELLE}:{ORDNER}{name}"]))


def main():
    ziel = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv and sys.argv.index("--") + 1 < len(sys.argv) else ORDNER
    os.makedirs(ziel, exist_ok=True)
    png_schreiben(ziel + "wasser_normal_a.png", normale(quelle("wasser_normal_a.png"), **NORMAL_A))
    png_schreiben(ziel + "wasser_normal_b.png", normale(quelle("wasser_normal_b.png"), **NORMAL_B))
    png_schreiben(ziel + "wasser_schaum.png", grau(quelle("wasser_schaum.png"), **SCHAUM))
    k = quelle("wasser_kaustik.png")
    for i in range(16):
        y, x = i // 4 * 256, i % 4 * 256
        k[y:y + 256, x:x + 256] = grau(k[y:y + 256, x:x + 256], **KAUSTIK)
    png_schreiben(ziel + "wasser_kaustik.png", k)
    print("fertig:", ziel)


if __name__ == "__main__":
    main()
