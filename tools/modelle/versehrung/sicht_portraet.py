"""Holzschnitt-Ebene ohne Godot nachzeichnen (dieselben Formeln wie PortraetAnzeige.Versehrung.cs), auf den gemalten Brustbildern.
python sicht_portraet.py <portraet-ordner> <aus.png> <name,name,…> <anker.json> [tafel]"""
import sys, math, json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
ORD, AUS, NAMEN = Path(sys.argv[1]), sys.argv[2], sys.argv[3].split(',')
SCHWARZ, LEDER, LEINEN = (20, 18, 15), (77, 48, 28), (204, 189, 158)
U = 4  # Überabtastung

exec(open(Path(__file__).parent / 'portraet_anker.py', encoding='utf8').read().split('def kurve')[1].split('def haut')[0].join(['def kurve', '']))


def ebene(bild, zone, verband, g):
    im = bild.convert('RGB').resize((g * U, g * U * bild.height // bild.width), Image.LANCZOS); d = ImageDraw.Draw(im); G = np.array([im.width, im.height], float); s = max(1, g / 110) * U
    linie = lambda p, q, f, b: d.line([tuple(p), tuple(q)], fill=f, width=max(1, round(b)))
    def riemen(pkt, s):
        pkt = np.array(pkt); t = np.gradient(pkt, axis=0); n = np.stack([-t[:, 1], t[:, 0]], 1); n /= np.linalg.norm(n, axis=1, keepdims=True); o, u = pkt + n * s * 1.6, pkt - n * s * 1.6
        z = t[-1] / np.linalg.norm(t[-1]) * s * 1.6; e = np.array([pkt[-1] + n[-1] * s * 1.6 * q + z * w for q, w in ((.35, -1.1), (-.3, .5))])   # Strähnen über dem Ende
        d.polygon([tuple(p) for p in np.r_[o, e, u[::-1]] + [s * .7, s * .5]], fill=tuple(int(c * .8) for c in LEDER))
        for r in (o, u): d.line([tuple(p) for p in r], fill=SCHWARZ, width=max(1, round(s * .9)), joint='curve')
    if zone:
        m, D, au, sch, sti = np.array(zone[:2]) * G, zone[2] * G[0], zone[3], zone[4], zone[5]; rx, ry = .37 * D, .30 * D; s = max(s, D / 26)
        for stirn, ende in ((False, sch), (True, sti)):
            riemen([m + kurve(au, D, stirn, t) for t in np.linspace(0, max(ende, .05), 9)], s)
        a = 2 * np.pi * np.arange(24) / 24; r = 1 + .03 * np.sin(3 * a + .7); P = m + np.stack([np.cos(a) * rx * r, (np.sin(a) * ry * r) * (1 + .12 * np.sin(a))], 1)
        d.polygon([tuple(p) for p in P + [s * .7, s * .5]], fill=LEDER)
        for i in range(7):
            t = (i + .5) / 7; p = m + [au * rx * (t * 1.25 - .42), ry * (.98 - t * .62)]; linie(p, p + [au * rx * .26, -ry * .30], SCHWARZ, s * .7)
        d.line([tuple(p) for p in np.r_[P, P[:1]]], fill=SCHWARZ, width=round(s * 1.4), joint='curve')
        for i in range(0, 24, 2): p, q = m + (P[i] - m) * .8, m + (P[i + 1] - m) * .8; linie(p, p + (q - p) * .5, SCHWARZ, s * .6)
    if verband:
        # kleines verbundenes Bein: Unterschenkel mit Fuß zur Bildmitte, Leinen in schrägen Bahnen
        h = G[0] * .20; vz = -1 if verband == 'links' else 1; o = np.array([G[0] * (.92 if vz < 0 else .08), G[1] * .965 - h]); s = max(1, g / 110) * U; P = lambda x, y: tuple(o + [vz * x * h, y * h])
        bein = [(-.17, 0), (.20, 0), (.21, .25), (.12, .72), (.30, .84), (.50, .93), (.50, 1), (-.13, 1), (-.13, .86), (-.09, .72), (-.20, .28)]
        d.polygon([P(x + .02, y + .015) for x, y in bein], fill=(116, 84, 60)); d.line([P(*q) for q in bein + bein[:1]], fill=SCHWARZ, width=round(s * 1.2), joint='curve')
        binde = [(-.21, .10), (.23, .06), (.24, .28), (.16, .62), (-.12, .66), (-.23, .30)]
        d.polygon([P(x + .015, y + .01) for x, y in binde], fill=LEINEN); d.line([P(*q) for q in binde + binde[:1]], fill=SCHWARZ, width=round(s * 1.2), joint='curve')
        for y, l, r in ((.17, -.22, .24), (.31, -.22, .22), (.45, -.17, .18)): d.line([P(l, y + .07), P(r, y - .04)], fill=SCHWARZ, width=max(1, round(s * .9)))
        for y in (.30, .38, .52): d.line([P(-.13, y), P(-.04, y - .025)], fill=SCHWARZ, width=max(1, round(s * .6)))
    return im.resize((g, im.height // U), Image.LANCZOS)


ANKER = json.loads(Path(sys.argv[4]).read_text(encoding='utf8'))
def auge(n, rechts):
    z = ANKER.get('mensch/' + n)
    return z and ((z[2], z[3], z[2] - z[0], 1, z[6], z[7]) if rechts else (z[0], z[1], z[2] - z[0], -1, z[4], z[5]))
def bild(n):
    b = Image.open(ORD / f'{n}.webp').convert('RGBA'); hg = Image.new('RGB', b.size, (150, 135, 110)); hg.paste(b, mask=b.split()[3]); return hg
if len(sys.argv) > 5:                      # Tafel aller Bilder: je Bild beide Augen
    S = 150; T = Image.new('RGB', (12 * S, math.ceil(len(NAMEN) / 6) * S))
    for i, n in enumerate(NAMEN):
        for k in (0, 1): e = ebene(bild(n), auge(n, k == 1), None, S); T.paste(e.crop((0, 0, S, S)), ((i % 6 * 2 + k) * S, i // 6 * S))
    T.save(AUS); sys.exit()
zeilen = []
for n in NAMEN:
    hg = bild(n); re, li = auge(n, True), auge(n, False)
    zeilen.append([ebene(hg, None, None, 300), ebene(hg, re, None, 300), ebene(hg, li, None, 300), ebene(hg, None, 'links', 300), ebene(hg, re, 'links', 128), ebene(hg, re, 'links', 64)])
H = zeilen[0][0].height; T = Image.new('RGB', (4 * 300 + 128 + 64, H * len(zeilen)), (90, 80, 70))
for z, r in enumerate(zeilen):
    x = 0
    for i in r: T.paste(i, (x, z * H)); x += i.width
T.save(AUS)
