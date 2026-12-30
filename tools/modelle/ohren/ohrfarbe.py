"""Türkise Flecken an den Ohren der Elben-Stadtkörper durch die Hautfarbe aus figuren/koepfe ersetzen (Python, NumPy, Pillow).

    python3 ohrfarbe.py

Beim Angleichen der Hautfarbe war das Rot heller Stellen übergelaufen. Dieselben Ohrbilder in figuren/koepfe sind sauber und sonst gleich.
Getauscht werden nur die 8x8-Blöcke des JPEG rund um den Fleck. Alles andere in der GLB bleibt Byte für Byte, die Datei bleibt gleich lang.
"""

import io
import json
import os
import struct

import numpy as np
from PIL import Image, ImageFilter

import jpeg_bloecke

FIG = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "game", "assets", "modelle", "figuren")


def lies(pfad):
    b = open(pfad, "rb").read()
    n = struct.unpack_from("<I", b, 12)[0]
    return b, json.loads(b[20:20 + n]), 28 + n


def bild(b, j, ab, name):
    v = j["bufferViews"][next(x["bufferView"] for x in j["images"] if x["name"] == name)]
    return v, ab + v["byteOffset"], b[ab + v["byteOffset"]:][:v["byteLength"]]


def farben(d):
    return np.asarray(Image.open(io.BytesIO(d)).convert("RGB")).astype(float)


def sauber(koerper, kopf):
    """Neues JPEG und die getauschten Blöcke."""
    a, h = farben(koerper), farben(kopf)
    gruen = (a[..., 1] - a[..., 0]) - (h[..., 1] - h[..., 0])  # so viel grüner als am Kopf
    glatt = np.asarray(Image.fromarray(np.clip(gruen * 4 + 128, 0, 255).astype("u1")).filter(ImageFilter.GaussianBlur(1))) / 4.0 - 32
    fleck = Image.fromarray(((glatt > 3.5) * 255).astype("u1")).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(2))
    w = np.asarray(fleck)[..., None] / 255.0
    aus = io.BytesIO()
    Image.fromarray(np.round(a * (1 - w) + h * w).astype("u1")).save(aus, "JPEG", qtables=Image.open(io.BytesIO(koerper)).quantization, subsampling=0)
    bloecke = (w[..., 0] > 0).reshape(64, 8, 64, 8).any((1, 3)).ravel()
    return jpeg_bloecke.tausche(koerper, aus.getvalue(), bloecke), bloecke


if __name__ == "__main__":
    for k in ("e_w1", "e_m1"):
        pfad = os.path.join(FIG, "koerper", k + ".glb")
        b, j, ab = lies(pfad)
        kopf = lies(os.path.join(FIG, "koepfe", k, k + "_kopf_v6o.glb"))
        neu = bytearray(b)
        for s in "RL":
            name = f"{k}_ohr_{s}_farbe_b_512"
            v, ort, d = bild(b, j, ab, name)
            f, bloecke = sauber(d, bild(*kopf, name)[2])
            alt, jetzt = (json.dumps(x, separators=(",", ":")).encode() for x in (v, v | dict(byteLength=len(f))))
            assert len(f) <= len(d) and len(alt) == len(jetzt) and b[:ab].count(alt) == 1
            neu[ort:ort + len(d)] = f + b"\0" * (len(d) - len(f))
            p = b.index(alt)
            neu[p:p + len(alt)] = jetzt
            print(name, int(bloecke.sum()), "von", len(bloecke), "Blöcken getauscht")
        open(pfad, "wb").write(neu)
