# Zwergenkamin und Kamin der Menschen ab Stufe 2: Die helle Platte hinter dem Kessel brannte unter Herdlicht und Grundlicht fast weiss aus
# (28.12.2026). Ihr Stueck im Farbblatt wird abgedunkelt, leicht warm; nur diese Flaeche, die uebrigen Stuben und das Licht bleiben. Ein zweiter
# Lauf aendert nichts.  Braucht NumPy und Pillow.
#   python rueckwand.py <kamin_zwerg.glb oder kamin_mensch_ab_stufe_2.glb mit ausgelagerten Bildern>
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from stuben import Glb

pfad = sys.argv[1]
g = Glb(pfad)
bild = os.path.join(os.path.dirname(pfad), g.j["images"][0]["uri"])   # das Farbblatt
farbe = np.asarray(Image.open(bild).convert("RGB")).astype(float)
hoch = farbe.shape[0]
platte, rest = Image.new("L", (hoch, hoch), 0), Image.new("L", (hoch, hoch), 0)
dreiecke, uvs, saat = [], [], []   # alle Dreiecke mit Lage im Bildblatt; Saat = sicher zur Rueckwand gehoerend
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
            m = ort[t].mean(0)
            # die Rueckwand der Feuerstelle: blickt nach vorn, hinten in der Oeffnung, ueber der Herdplatte
            saat.append(laenge > 0.004 and n[2] / laenge > 0.9 and -0.47 < m[2] < -0.2 and abs(m[0]) < 0.4 and 0.3 < m[1] < 1.3)
            dreiecke.append(uv[t])
            uvs.append([tuple(np.round(x * hoch).astype(int)) for x in uv[t]])
# das ganze zusammenhaengende Bildstueck (auch die schraegen Dreiecke des Reliefs), sonst blieben helle Zacken stehen
eltern = list(range(len(uvs)))


def wurzel(x):
    while eltern[x] != x:
        eltern[x] = eltern[eltern[x]]
        x = eltern[x]
    return x


erster = {}
for k, ecken in enumerate(uvs):
    for e in ecken:
        eltern[wurzel(k)] = wurzel(erster.setdefault(e, k))
stuecke = {wurzel(k) for k, s in enumerate(saat) if s}
for k, ecken in enumerate(dreiecke):
    ImageDraw.Draw(platte if wurzel(k) in stuecke else rest).polygon([tuple(x * hoch) for x in ecken], fill=255)
flaeche = np.asarray(platte) > 0
geteilt = (flaeche & (np.asarray(rest.filter(ImageFilter.MinFilter(5))) > 0)).sum() / max(flaeche.sum(), 1)
assert geteilt < 0.05, f"Die Platte teilt {geteilt:.0%} ihres Bildstuecks mit anderen Flaechen"
hell = (farbe[flaeche] @ [0.299, 0.587, 0.114]).mean()
if hell < 100:
    print("schon abgedunkelt, mittlere Helligkeit", round(hell))
    sys.exit()
# 4 Bildpunkte ueber den Rand hinaus, damit beim Verkleinern kein heller Saum entsteht
maske = (np.asarray(platte.filter(ImageFilter.MaxFilter(9))) > 0) & ~((np.asarray(rest) > 0) & ~flaeche)
farbe[maske] *= [0.72, 0.68, 0.62]
Image.fromarray(farbe.round().astype(np.uint8)).save(bild, optimize=True)
print("abgedunkelt", int(maske.sum()), "Bildpunkte, mittlere Helligkeit vorher", round(hell), "geteilt", f"{geteilt:.1%}")
