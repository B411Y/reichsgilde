"""Zweiten Haken vom Rauchfang des Tripo-Kamins entfernen (Nutzer 09.12.2026, „K6 Empfehlung“).

    PYTHONPATH=<numpy, scipy, Pillow> python3 tools/modelle/moebel/kamin_haken.py        (kein Blender)

Der Tripo-Kamin (quellen/kamin_mensch_s1_v2.glb) traegt vorn auf dem verputzten Rauchfang eine dunkle Hakenform; sie steckt nur in der
Farbtextur (keine Geometrie). Das Skript sucht in einem festen Fenster der Textur (die Putzflaeche der Haubenvorderseite, Lage aus den
Dreiecken mit |x| < 0,2 m, y < -0,30 m, z 1,35 bis 2,0 m ermittelt) die dunklen Pixel samt Rand und fuellt sie aus dem hellen Putz
ringsum (gewichteter Weichzeichner, dazu Korn). Ergebnis: quellen/kamin_mensch_s1_v2_ohnehaken.jpg. Feste Werte, Lauf wiederholbar.
Der Kessel am Haken im Herd (Geometrie) bleibt.
"""
import io
import json
import os
import struct

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

HIER = os.path.dirname(os.path.abspath(__file__))
Q = os.path.join(HIER, "quellen")
QUELLE = os.path.join(Q, "kamin_mensch_s1_v2.glb")
ZIEL = os.path.join(Q, "kamin_mensch_s1_v2_ohnehaken.jpg")
DUNKEL, RAND = 100.0, 12         # dunkler als 100 (von 255) gilt als Haken; 12 px Rand um die Form
FENSTER = (1520, 1730, 1625, 1890)   # Spalte von, Zeile von, Spalte bis, Zeile bis (Putzflaeche mit dem Haken; Rand der Textur und Holz liegen ausserhalb)


def lies_glb(pfad):
    d = open(pfad, "rb").read()
    n = struct.unpack("<I", d[12:16])[0]
    j = json.loads(d[20:20 + n])
    b = d[20 + n + 8:]
    return j, b


def main():
    j, b = lies_glb(QUELLE)
    bild = j["images"][0]; bv = j["bufferViews"][bild["bufferView"]]
    tex = Image.open(io.BytesIO(b[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]])).convert("RGB")
    w, h = tex.size
    a = np.asarray(tex).astype(np.float32)
    lum = a.mean(axis=2)
    x0, y0, x1, y1 = FENSTER
    fenster = np.zeros(lum.shape, bool); fenster[y0:y1, x0:x1] = True
    maske = ndimage.binary_dilation(fenster & (lum < DUNKEL), iterations=RAND) & fenster
    # Quelle zum Fuellen: heller, creme-farbener Putz im Umkreis (kein Holz, keine Steine, keine schwarzen Textur-Raender)
    umkreis = ndimage.binary_dilation(maske, iterations=45)
    putz = (lum >= 140) & (a[:, :, 0] - a[:, :, 2] > 5) & (a[:, :, 0] - a[:, :, 2] < 70)
    gut = (umkreis & putz & ~maske).astype(np.float32)
    fuell = np.zeros_like(a); gew = np.zeros(gut.shape, np.float32)
    for r in (6, 14, 30):
        gz = ndimage.gaussian_filter(gut, r)
        glatt = np.stack([ndimage.gaussian_filter(a[:, :, c] * gut, r) for c in range(3)], axis=2) / np.maximum(gz, 1e-4)[:, :, None]
        nutzen = (gz > 0.05) & (gew < 0.05)
        fuell[nutzen] = glatt[nutzen]; gew[nutzen] = gz[nutzen]
    maske = maske & (gew > 0.05)
    rng = np.random.default_rng(41)
    korn = np.asarray(Image.fromarray(rng.normal(128, 40, (h, w)).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.0))).astype(np.float32)
    korn = (korn - korn.mean()) * 0.9
    fuell = fuell + korn[:, :, None]
    weich = np.asarray(Image.fromarray((maske * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.0))).astype(np.float32) / 255
    aus = a * (1 - weich[:, :, None]) + np.clip(fuell, 0, 255) * weich[:, :, None]
    Image.fromarray(np.clip(aus, 0, 255).astype(np.uint8)).save(ZIEL, quality=92)
    print("geschrieben", ZIEL, "ersetzt Pixel", int(maske.sum()))


if __name__ == "__main__":
    main()
