"""Anker der Augenklappe auf den gemalten Brustbildern: Augenmitten (aus den Augenmasken, Ausreißer verworfen) und wie weit der Riemen über Haut läuft,
bis Haar oder Kopfbedeckung ihn verdeckt. python portraet_anker.py <portraet-ordner> <volk> <ziel.json>
Ergebnis je Bild (Anteile der Bildbreite bzw. -höhe): [xl, yl, xr, yr, a, b, c, d]; l = Auge im Bild links. a/b: Riemen vom Auge im Bild links zur eigenen Schläfe
bzw. über die Stirn, c/d dasselbe für das Auge im Bild rechts, als Kurvenanteil 0…1 (Kurve: siehe kurve())."""
import sys, json
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter


def flecken(a):
    """Zusammenhängende Flecken (8er-Nachbarschaft, 3 Punkte Lücke erlaubt)."""
    pkt = set(zip(*np.nonzero(a))); aus = []
    while pkt:
        s = [pkt.pop()]; f = list(s)
        while s:
            y, x = s.pop()
            for dy in range(-3, 4):
                for dx in range(-3, 4):
                    q = (y + dy, x + dx)
                    if q in pkt: pkt.remove(q); s.append(q); f.append(q)
        aus.append(np.array(f))
    return aus


def augen(maske):
    a = np.asarray(maske.convert('RGB'))[:, :, 0] > 76; h, w = a.shape; F = []
    for f in flecken(a):
        y, x = f[:, 0], f[:, 1]
        if len(f) >= 12 and np.ptp(x) < .09 * w and np.ptp(y) < .09 * h: F.append((x.mean() / w, y.mean() / h, len(f)))
    best = None
    for i, p in enumerate(F):
        for q in F[i + 1:]:
            l, r = (p, q) if p[0] < q[0] else (q, p); dx, dy = r[0] - l[0], abs(r[1] - l[1])
            if .10 < dx < .30 and dy < .22 * dx:
                wert = min(l[2], r[2]) / max(l[2], r[2]) + min(1, min(l[2], r[2]) / 150) - 3 * dy - 2 * abs(dx - .19)
                if best is None or wert > best[0]: best = (wert, l, r)
    return best


def kurve(aussen, D, stirn, t):
    """Riemenlinie vom Augenmittelpunkt aus, in Einheiten der Bildbreite; aussen = -1/+1 (Schläfenseite im Bild)."""
    if stirn: return np.array([-aussen * D * (.28 + 1.55 * t), -D * (.10 + 1.02 * t - .10 * t * t)])
    return np.array([aussen * D * (.30 + .95 * t), -D * (.06 + .20 * t + .12 * t * t)])


def haut(bild):
    """Haut im Holzschnitt: hell, warm, nach Weichzeichnen über die Schraffur."""
    b = bild.convert('RGBA'); al = np.asarray(b)[:, :, 3]; c = Image.new('RGB', b.size, (255, 255, 255)); c.paste(b, mask=b.split()[3])
    a = np.asarray(c.filter(ImageFilter.GaussianBlur(b.width / 130))).astype(float); r, g, bl = a[:, :, 0], a[:, :, 1], a[:, :, 2]
    return (al > 128) & (r > 104) & (r - bl > 20) & (r - bl < 130) & (r > g) & (r - g < 85)


if __name__ == '__main__':
    ORD, VOLK, ZIEL = Path(sys.argv[1]), sys.argv[2], sys.argv[3]; aus = {}
    for p in sorted((ORD / VOLK).glob('*_augen.webp')):
        n = p.name[:-11]; e = augen(Image.open(p))
        if e is None: print('ohne sicheren Anker:', n); continue
        b = Image.open(ORD / VOLK / f'{n}.webp'); w, h = b.size; H = haut(b); A = np.asarray(b.convert('RGBA'))[:, :, 3]
        hp = ORD / VOLK / f'{n}_haar.webp'
        if hp.exists():
            m = Image.open(hp).convert('RGBA'); k = np.asarray(m.resize((w, h))).astype(float); H = H & ~((k[:, :, 0] > 110) & (k[:, :, 3] > 110))
        _, l, r = e; D = r[0] - l[0]; z = [round(float(v), 4) for v in (l[0], l[1], r[0], r[1])]
        for auge, au in ((l, -1), (r, 1)):
            for stirn in (False, True):
                ab = .40 if stirn else .12; ende = ab; fehl = 0          # über Braue bzw. Augenwinkel läuft er immer
                for t in np.linspace(ab, 1, 60):
                    q = kurve(au, D, stirn, t); x, y = int((auge[0] + q[0]) * w), int((auge[1] + q[1] * w / h) * h)
                    ok = 0 <= x < w and 0 <= y < h and H[y, x]
                    fehl = 0 if ok else fehl + 1
                    if fehl > (7 if stirn else 5) or not (0 <= x < w and 0 <= y < h) or A[y, x] < 128: break
                    if ok: ende = t
                if stirn: ende = max(ende, .60)      # kein Stummel mitten auf der Stirn
                elif au > 0: ende = max(ende, .40)   # die zugewandte Schläfe ist breit; ist sie dunkel schraffiert, erkennt haut() sie nicht
                # unter das Haar bzw. den Hut hinein (Schläfe 0,14, Stirn 0,13 Augenabstände weit), nie über den Umriss der Person hinaus
                ziel = ende + (.15 if not stirn else .07)
                while ende + .01 <= ziel:
                    q = kurve(au, D, stirn, ende + .03); x, y = int((auge[0] + q[0]) * w), int((auge[1] + q[1] * w / h) * h)
                    if not (0 <= x < w and 0 <= y < h) or A[y, x] < 128: break
                    ende += .01
                z.append(round(float(ende), 2))
        aus[n] = z
    Path(ZIEL).write_text('{\n' + ',\n'.join(f'  "{VOLK}/{k}": {json.dumps(v)}' for k, v in aus.items()) + '\n}\n', encoding='utf8'); print(len(aus), 'Anker')
