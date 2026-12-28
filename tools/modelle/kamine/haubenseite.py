# Die Seitenflaechen der Haube (Zwerge, Menschen ab Stufe 2) bekommen nur streifendes Licht. Dort machte das Relief aus der Normalenkarte harte
# helle Streifen auf fast schwarzem Grund, es sah aus wie Fell (28.12.2026). Nur an diesen Flaechen wird das Relief auf ein Viertel abgeflacht
# (etwa so glatt wie bei den Elben); Vorderseite und alles andere behalten es. Ein zweiter Lauf aendert nichts.  Braucht NumPy und Pillow.
#   python haubenseite.py <kamin_*.glb mit ausgelagerten Bildern>
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from stuben import Glb

pfad = sys.argv[1]
g = Glb(pfad)
material = g.j["materials"][0]
quelle = g.j["textures"][material["normalTexture"]["index"]]["source"]
bild = os.path.join(os.path.dirname(pfad), g.j["images"][quelle]["uri"])
karte = np.asarray(Image.open(bild).convert("RGB")).astype(float)
hoch = karte.shape[0]
seite, rest = Image.new("L", (hoch, hoch), 0), Image.new("L", (hoch, hoch), 0)
for name, knoten in g.knoten.items():
    if "mesh" not in knoten:
        continue
    for p in g.j["meshes"][knoten["mesh"]]["primitives"]:
        ort = g.werte(p["attributes"]["POSITION"]).astype(float) + g.lage(name)
        uv = g.werte(p["attributes"]["TEXCOORD_0"]).astype(float)
        for t in g.werte(p["indices"]).astype(np.int64).reshape(-1, 3):
            a, b, c = ort[t]
            n = np.cross(b - a, c - a)
            laenge = np.linalg.norm(n)
            # Seitenflaeche der Haube: blickt nach links oder rechts, ueber der Feueroeffnung
            ist = laenge > 1e-7 and abs(n[0]) / laenge > 0.7 and ort[t][:, 1].mean() >= 1.35
            ImageDraw.Draw(seite if ist else rest).polygon([tuple(x * hoch) for x in uv[t]], fill=255)
flaeche = np.asarray(seite) > 0
v = karte / 127.5 - 1
v /= np.linalg.norm(v, axis=2, keepdims=True)
neigung = np.degrees(np.arccos(np.clip(v[..., 2], -1, 1)))[flaeche].mean()
if neigung < 4:
    print("schon abgeflacht, mittlere Neigung", round(float(neigung), 1), "Grad")
    sys.exit()
# 4 Bildpunkte ueber den Rand hinaus, aber nie in eine andere Flaeche
maske = (np.asarray(seite.filter(ImageFilter.MaxFilter(9))) > 0) & ~((np.asarray(rest) > 0) & ~flaeche)
w = v[maske] * [0.25, 0.25, 1.0]
w /= np.linalg.norm(w, axis=1, keepdims=True)
karte[maske] = (w + 1) * 127.5
Image.fromarray(karte.round().clip(0, 255).astype(np.uint8)).save(bild, optimize=True)
print("abgeflacht", int(maske.sum()), "Bildpunkte, mittlere Neigung vorher", round(float(neigung), 1), "Grad")
