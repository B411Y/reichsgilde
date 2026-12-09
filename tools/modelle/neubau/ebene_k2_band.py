# Setzt das hellere Bruchsteinband k2 (trim_k2_*.png, Poly Haven rock_wall, CC0) in Ebene 0 (mensch_s1) der Haeuser-Ebenen.
# Nur die Zeilen des Bands "bruchstein" (BAENDER_AUSSEN 0,85 bis 0,95 = Zeilen 1741 bis 1946) werden ersetzt, der Rest der Ebene
# (malerische Palette) bleibt. Aufruf aus der Wurzel des Repos (Python mit Pillow und numpy):
#   python3 tools/modelle/neubau/ebene_k2_band.py          (prueft nur)
#   python3 tools/modelle/neubau/ebene_k2_band.py --tausche
import sys
import numpy as np
from PIL import Image

ORDNER = "game/assets/texturen/neubau/"
N = 2048
Z0, Z1 = 1741, 1947

for art in ("albedo", "normal", "orm"):
    pfad = ORDNER + f"haeuser_ebenen_{art}.png"
    gross = Image.open(pfad)
    feld = np.array(gross)
    neu = np.array(Image.open(ORDNER + f"trim_k2_{art}.png"))
    print(f"{art}: Band Mittel {feld[Z0:Z1, :, :3].mean() / 255:.3f} -> {neu[Z0:Z1, :, :3].mean() / 255:.3f}")
    if "--tausche" in sys.argv:
        feld[Z0:Z1] = neu[Z0:Z1]
        Image.fromarray(feld, gross.mode).save(pfad, optimize=True)
