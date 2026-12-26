# Macht aus den unveraenderten Codex-Bildern in roh/ die Bauteile in img/ (zuschneiden, verkleinern, Mitte durchsichtig, toenen).
# Aufruf: <python mit PIL und numpy> -I bildbau.py
import os
import numpy as np
from PIL import Image
HIER = os.path.dirname(os.path.abspath(__file__))
ROH, IMG = HIER + '/../roh/', HIER + '/../img/'
def lade(n): return Image.open(ROH + n + '.png').convert('RGB')
def sichere(bild, n, q=90): bild.save(IMG + n + '.webp', quality=q, method=6); print(n, bild.size, bild.mode)

# --- Stahlrahmen: Mitte durchsichtig, vier Toenungen, dazu schmale Fassung fuer kleine Bilder ---
r = lade('stahlrahmen'); a = np.asarray(r).astype(np.float32) / 255
n = a.shape[0]; dunkel = a.max(axis=2) < 0.06
mitte = dunkel[n // 2]; x0 = int(np.argmax(mitte)); x1 = int(n - np.argmax(mitte[::-1]))
spalte = dunkel[:, n // 2]; y0 = int(np.argmax(spalte)); y1 = int(n - np.argmax(spalte[::-1]))
print('Rahmen: Innenkante', x0, x1, y0, y1, 'von', n)
alpha = np.ones((n, n), np.float32); alpha[y0 + 2:y1 - 2, x0 + 2:x1 - 2] = 0
grau = (a * [0.2126, 0.7152, 0.0722]).sum(axis=2, keepdims=True)
TON = dict(schlicht=(0xB9, 0xB4, 0xA8), gut=(0x7D, 0xB3, 0x5A), edel=(0x6B, 0x9F, 0xE6), kostbar=(0xF0, 0xC0, 0x48))
def toene(farbe, staerke, hell):
    f = np.array(farbe, np.float32) / 255
    f = f / (f * [0.2126, 0.7152, 0.0722]).sum()          # gleiche Helligkeit fuer alle vier Toene
    getoent = np.clip(grau * f * hell, 0, 1)
    rgb = a * (1 - staerke) + getoent * staerke            # der gemalte Stahl bleibt darunter sichtbar
    return Image.fromarray((np.dstack([np.clip(rgb, 0, 1), alpha]) * 255).astype(np.uint8), 'RGBA')
def schmal(bild, g=128, band=16):
    # Neun Felder neu zusammensetzen: Band 16 von 128 statt 10 %, Ecken mit Nieten bleiben erhalten
    b = x0; aus = Image.new('RGBA', (g, g), (0, 0, 0, 0)); L = Image.LANCZOS
    xs, zs = (0, b, n - b, n), (0, band, g - band, g)
    for i in range(3):
        for j in range(3):
            if i == 1 and j == 1: continue
            teil = bild.crop((xs[i], xs[j], xs[i + 1], xs[j + 1])).resize((zs[i + 1] - zs[i], zs[j + 1] - zs[j]), L)
            aus.paste(teil, (zs[i], zs[j]))
    return aus
for name, farbe in TON.items():
    gold = 1.3 if name == 'kostbar' else 1.0   # Gold ist von Natur heller als die anderen Toene
    sichere(toene(farbe, 0.5 if name != 'schlicht' else 0.6, 1.25 * gold).resize((512, 512), Image.LANCZOS), 'stahl_' + name)
    sichere(schmal(toene(farbe, 0.72 if name != 'schlicht' else 0.6, 1.45 * gold)), 'stahl_' + name + '_klein', 92)

# --- Ware ---
sichere(lade('silberkette').resize((640, 640), Image.LANCZOS), 'ware_silberkette', 82)

# --- Neun-Felder-Bilder ---
k = lade('holzknopf'); sichere(k.resize((256, 256), Image.LANCZOS), 'holzknopf')
ka = np.asarray(k).astype(np.float32) * [1.3, 1.18, 0.9] + [16, 11, 4]
sichere(Image.fromarray(np.clip(ka, 0, 255).astype(np.uint8)).resize((256, 256), Image.LANCZOS), 'holzknopf_haupt')
sichere(lade('vertiefung').resize((320, 320), Image.LANCZOS), 'vertiefung')
sichere(lade('steinplakette').resize((256, 256), Image.LANCZOS), 'steinplakette')

# --- Runde Teile: Schwarz ausserhalb wird durchsichtig ---
def rund(n_, g, schwelle=0.10, weich=0.06):
    b = lade(n_); x = np.asarray(b).astype(np.float32) / 255
    al = np.clip((x.max(axis=2) - schwelle) / weich, 0, 1)
    # nur von aussen her freistellen: dunkle Stellen im Inneren bleiben deckend
    h = x.shape[0]; yy, xx = np.mgrid[0:h, 0:h]; rad = np.hypot(xx - h / 2, yy - h / 2) / (h / 2)
    deck = al > 0.5; innen = rad[deck].max() if deck.any() else 1
    al = np.where(rad < innen * 0.9, 1, al)
    zeilen = np.where(deck.any(axis=1))[0]; spalten = np.where(deck.any(axis=0))[0]
    bild = Image.fromarray((np.dstack([x, al]) * 255).astype(np.uint8), 'RGBA').crop((spalten[0], zeilen[0], spalten[-1] + 1, zeilen[-1] + 1))
    sichere(bild.resize((g, g), Image.LANCZOS), n_, 92)
rund('steinknopf', 160)
rund('wachssiegel', 160)
