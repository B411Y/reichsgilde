"""Holztextur der Tripo-Moebel auf einen gemeinsamen Eichenton bringen (Nutzer 08.12.2026: „dunklere Eiche“, dann „heller, Maserung
deutlicher“, gleichmaessig ueber Tisch, Bank und Truhe).

    python3 -I tools/modelle/moebel/moebel_texturen.py        (Python mit numpy und Pillow, kein Blender)

Liest die eingebettete Farbtextur (2048 px, JPEG) aus quellen/<name>.glb und schreibt quellen/<name>_eiche.jpg:
- die grobe Farb- und Helligkeitsfleckung (Weichzeichner 40 px) wird zu 90 % herausgerechnet,
- die Maserung (Verhaeltnis Bild zu Fleckung) bleibt und wird 1,45-fach verstaerkt,
- alles auf ZIEL (mittlere dunkle Eiche, RGB 0,37 / 0,27 / 0,18).
Die Truhe: nur die Holzflaechen (dunkelste 80 % nach Helligkeit, weicher Rand); Eisenbaender und Schloesser bleiben.
Der Kessel (Dreibein, Eisen, Steine, Feuer) bleibt unveraendert. Feste Werte, Lauf wiederholbar.
"""
import io
import json
import os
import struct

import numpy as np
from PIL import Image, ImageFilter

HIER = os.path.dirname(os.path.abspath(__file__))
Q = os.path.join(HIER, "quellen")
L = np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
ZIEL = np.array([0.37, 0.27, 0.18], dtype=np.float32)
KORN, FLECK = 1.45, 0.10


def textur_aus_glb(name):
    d = open(os.path.join(Q, name + ".glb"), "rb").read()
    n = struct.unpack("<I", d[12:16])[0]
    j = json.loads(d[20:20 + n])
    bin_ = d[20 + n + 8:]
    bv = j["bufferViews"][j["images"][0]["bufferView"]]
    return Image.open(io.BytesIO(bin_[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]])).convert("RGB")


def weich(a, r):
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255


def holz(a, maske=None):
    tief = weich(a, 40)
    korn = 1 + (a / np.maximum(tief, 0.02) - 1) * KORN
    fl = (tief @ L) / max((tief @ L).mean(), 1e-3)
    fl = (1 + (fl - 1) * FLECK)[..., None]
    neu = np.clip(ZIEL[None, None, :] * korn * fl, 0, 1)
    return neu if maske is None else neu * maske[..., None] + a * (1 - maske[..., None])


def main():
    for name in ("tisch_v1", "bank_v1"):
        a = np.asarray(textur_aus_glb(name)).astype(np.float32) / 255
        Image.fromarray((holz(a) * 255).astype(np.uint8)).save(os.path.join(Q, name + "_eiche.jpg"), quality=92)
    t = np.asarray(textur_aus_glb("truhe_v2")).astype(np.float32) / 255
    lum = t @ L
    schwelle = np.percentile(lum, 80)
    maske = np.clip((schwelle - lum) / 0.05 + 0.5, 0, 1)
    maske = np.asarray(Image.fromarray((maske * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5))).astype(np.float32) / 255
    Image.fromarray((holz(t, maske) * 255).astype(np.uint8)).save(os.path.join(Q, "truhe_v2_eiche.jpg"), quality=92)
    print("geschrieben:", [f for f in sorted(os.listdir(Q)) if f.endswith("_eiche.jpg")])


if __name__ == "__main__":
    main()
