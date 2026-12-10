# Setzt das helle Bruchsteinband (trim_k2_*.png, Poly Haven rock_wall, CC0) in alle zwoelf Ebenen der Haeuser-Ebenen.
# Nur die Zeilen des Bands "bruchstein" (BAENDER_AUSSEN 0,85 bis 0,95 = Zeilen 1741 bis 1946) werden ersetzt, der Rest der Ebenen
# (malerische Palette) bleibt. Die Farbe des Albedo-Bands wird auf ZIEL (grau-beige, Mittel etwa 0,50) umgerechnet: die Zeichnung
# (Verhaeltnis jedes Bildpunkts zum Bandmittel je Kanal) bleibt, das Mittel wird ZIEL. Normale und ORM kommen unveraendert aus k2.
# Aufruf aus der Wurzel des Repos (Python mit Pillow und numpy; immer aus trim_k2_*.png, daher wiederholbar):
#   python3 tools/modelle/neubau/ebene_k2_band.py          (prueft nur)
#   python3 tools/modelle/neubau/ebene_k2_band.py --tausche
import sys
import numpy as np
from PIL import Image

ORDNER = "game/assets/texturen/neubau/"
N = 2048
Z0, Z1 = 1741, 1947
ZIEL = (0.523, 0.506, 0.471)     # Nutzer 09.12.2026: "n bisschen dunkler": Mittel 0,50 (vorher 0,58), Farbton unveraendert grau-beige

for art in ("albedo", "normal", "orm"):
    pfad = ORDNER + f"haeuser_ebenen_{art}.png"
    gross = Image.open(pfad)
    feld = np.array(gross)
    neu = np.array(Image.open(ORDNER + f"trim_k2_{art}.png"))[Z0:Z1].copy()
    if art == "albedo":
        f = neu[:, :, :3].astype(np.float32) / 255.0
        f = f / f.reshape(-1, 3).mean(axis=0) * np.array(ZIEL, dtype=np.float32)
        neu[:, :, :3] = (np.clip(f, 0, 1) * 255 + 0.5).astype(np.uint8)
        m = neu[:, :, :3].reshape(-1, 3).mean(axis=0) / 255
        print(f"Albedo-Band: Mittel RGB {m.round(3)}, Helligkeit {m.mean():.3f}, Anteil weiss (>0,97) {(neu[:, :, :3] > 247).mean() * 100:.2f} %")
    for e in range(feld.shape[0] // N):
        if "--tausche" in sys.argv:
            feld[e * N + Z0:e * N + Z1] = neu
    print(f"{art}: {feld.shape[0] // N} Ebenen")
    if "--tausche" in sys.argv:
        Image.fromarray(feld, gross.mode).save(pfad, optimize=True)
