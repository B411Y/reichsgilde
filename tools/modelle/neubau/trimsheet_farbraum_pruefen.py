"""Prueft, dass trimsheet.Blatt.speichere und trimsheet.lade die Werte unveraendert schreiben und lesen (Albedo = sRGB-Werte).

    blender -b --factory-startup --python tools/modelle/neubau/trimsheet_farbraum_pruefen.py [-- --ziel=<ordner>]

Schreibt ein Probeblatt mit bekannten Grauwerten (Albedo mit Alpha, Normale, ORM) in einen Zeitordner (oder <ordner>), liest die PNG-Bytes
mit einem eigenen kleinen PNG-Leser (zlib, ohne Blender und ohne Pillow) zurueck und vergleicht: Byte = round(Wert * 255), hoechstens
1 daneben. Danach dasselbe ueber trimsheet.lade. Zum Vergleich der alte Weg bis 12.12.2026 (srgb_zu_linear, save_render mit Ansicht
"Standard"): Er schrieb die Albedo linear (sRGB 0,5 -> Byte 55 statt 128). Ausgabe "FARBRAUM OK" bzw. "FARBRAUM FEHLER", Rueckgabewert 0/1.
"""
import os
import struct
import sys
import tempfile
import zlib

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import trimsheet as ts  # noqa: E402

WERTE = [0.10, 0.25, 0.50, 0.627, 0.80, 1.00]
BREITE = ts.N // len(WERTE)


def png_lesen(pfad, zeilen=101):
    """8-Bit-PNG (Graustufe, RGB, RGBA; ohne Zeilensprung) als uint8-Feld [Zeile, Spalte, Kanal], nur die ersten `zeilen` Zeilen
    (die Probe liegt in Zeile 100; Python-Schleife, darum nicht das ganze Bild)."""
    daten = open(pfad, "rb").read()
    assert daten[:8] == b"\x89PNG\r\n\x1a\n"
    pos, idat = 8, b""
    while pos < len(daten):
        laenge, art = struct.unpack(">I4s", daten[pos:pos + 8])
        inhalt = daten[pos + 8:pos + 8 + laenge]
        if art == b"IHDR":
            b, h, tiefe, farbtyp, _, _, sprung = struct.unpack(">IIBBBBB", inhalt)
            assert tiefe == 8 and sprung == 0, (tiefe, sprung)
            kan = {0: 1, 2: 3, 6: 4, 4: 2}[farbtyp]
        elif art == b"IDAT":
            idat += inhalt
        pos += 12 + laenge
    roh = zlib.decompress(idat)
    zeile = b * kan
    h = min(h, zeilen)
    bild = np.zeros((h, zeile), dtype=np.int32)
    vor = np.zeros(zeile, dtype=np.int32)
    for y in range(h):
        f = roh[y * (zeile + 1)]
        z = np.frombuffer(roh, dtype=np.uint8, count=zeile, offset=y * (zeile + 1) + 1).astype(np.int32)
        if f == 0:
            r = z
        elif f == 2:
            r = (z + vor) & 255
        else:                                          # 1 Sub, 3 Mittel, 4 Paeth: Bildpunkt fuer Bildpunkt
            r = np.zeros(zeile, dtype=np.int32)
            for i in range(zeile):
                a = r[i - kan] if i >= kan else 0
                c = vor[i - kan] if i >= kan else 0
                if f == 1:
                    p = a
                elif f == 3:
                    p = (a + vor[i]) // 2
                else:
                    q = a + vor[i] - c
                    pa, pb, pc = abs(q - a), abs(q - vor[i]), abs(q - c)
                    p = a if pa <= pb and pa <= pc else (vor[i] if pb <= pc else c)
                r[i] = (z[i] + p) & 255
        bild[y] = r
        vor = r
    return bild.reshape(h, b, kan).astype(np.uint8)


def probeblatt():
    blatt = ts.Blatt()
    for i, w in enumerate(WERTE):
        sp = slice(i * BREITE, (i + 1) * BREITE)
        blatt.albedo[:, sp, :3] = w
        blatt.albedo[:, sp, 3] = 1.0 - 0.5 * (i % 2)
        blatt.normal[:, sp] = w
        blatt.orm[:, sp] = w
    return blatt


def bytes_der_probe(feld):
    return [[int(feld[100, i * BREITE + BREITE // 2, k]) for k in range(feld.shape[2])] for i in range(len(WERTE))]


def alter_weg(blatt, ziel):
    """Albedo wie bis 12.12.2026: srgb_zu_linear, Bild "sRGB", save_render mit Ansicht "Standard"."""
    bild = bpy.data.images.new("alt_albedo", ts.N, ts.N, alpha=True)
    bild.colorspace_settings.name = "sRGB"
    voll = np.ones((ts.N, ts.N, 4), dtype=np.float32)
    voll[..., :3] = ts.srgb_zu_linear(blatt.albedo[..., :3])
    bild.pixels.foreach_set(voll[::-1].ravel())
    pfad = os.path.join(ziel, "alt_albedo.png")
    szene = bpy.context.scene
    szene.render.image_settings.file_format = "PNG"
    szene.render.image_settings.color_mode = "RGBA"
    szene.render.image_settings.color_depth = "8"
    szene.view_settings.view_transform = "Standard"
    bild.save_render(pfad, scene=szene)
    bpy.data.images.remove(bild)
    return png_lesen(pfad)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ziel = next((a.split("=", 1)[1] for a in argv if a.startswith("--ziel=")), None) or tempfile.mkdtemp(prefix="trim_farbraum_")
    os.makedirs(ziel, exist_ok=True)
    print("Blender", bpy.app.version_string, "Ordner", ziel)
    blatt = probeblatt()
    blatt.speichere("probe", ziel)
    soll = [round(w * 255) for w in WERTE]
    fehler = 0
    for art in ("albedo", "normal", "orm"):
        feld = png_lesen(os.path.join(ziel, f"probe_{art}.png"))
        ist = bytes_der_probe(feld)
        for i, w in enumerate(WERTE):
            if any(abs(ist[i][k] - soll[i]) > 1 for k in range(3)):
                fehler += 1
            if art == "albedo" and (feld.shape[2] != 4 or abs(ist[i][3] - round((1.0 - 0.5 * (i % 2)) * 255)) > 1):
                fehler += 1
        print(f"speichere {art:6s} Wert {WERTE} -> Byte {[p[0] for p in ist]} (soll {soll})")
    gelesen = ts.lade(os.path.join(ziel, "probe_albedo.png"))
    lade_ist = [round(float(gelesen[100, i * BREITE + BREITE // 2, 0]) * 255) for i in range(len(WERTE))]
    if any(abs(a - b) > 1 for a, b in zip(lade_ist, soll)):
        fehler += 1
    print(f"lade   albedo Byte {soll} -> Wert*255 {lade_ist}")
    alt = bytes_der_probe(alter_weg(blatt, ziel))
    print(f"alter Weg (bis 12.12.2026) albedo Wert {WERTE} -> Byte {[p[0] for p in alt]} (linear: "
          f"{[round(float(ts.srgb_zu_linear(np.float32(w))) * 255) for w in WERTE]})")
    print("FARBRAUM OK" if fehler == 0 else f"FARBRAUM FEHLER ({fehler})")
    sys.exit(0 if fehler == 0 else 1)


if __name__ == "__main__":
    main()
