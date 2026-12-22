"""Misst die Halslänge der Stufe-20-Körper relativ zur Körperhöhe (ohne Blender).

Aufruf (Python mit numpy, Pillow):
    python3 hals_laenge_messen.py <koerper-ordner> [kennung ...] [--bild=<datei.png>] [--json=<datei.json>]

Messpunkte (alle aus der Ruhelage der Datei, Haut von Kopf und Rumpf ohne Wäsche):
  Scheitel      höchster Punkt des Kopfes = Körperhöhe (Sohle bei 0)
  Kinn          Unterkante des Kinns in der Mittelebene (Menton): dort springt die Vorderkontur am stärksten zurück
  Kinnwinkel    Ecke zwischen Kinnunterseite und Hals (Vorderkontur direkt unter dem Sprung)
  Drosselgrube  Höhe der Schlüsselbeingelenke des Skeletts (clavicle_l/r), auf die Vorderkontur gelegt
  Schulteransatz  Höhe, in der die Kontur von vorn das 1,5-Fache der schmalsten Halsbreite erreicht (nur im Bild und in der
                JSON-Ausgabe; schwankt stark mit der Schulterform und steht darum nicht in der Tabelle)
  Nackengrube   tiefster Punkt der Rückenkontur zwischen Hinterhaupt und oberem Rücken (Abstand von der Sehne)
  C7            Höhe des Gelenks neck_01 (Halsansatz hinten im Skelett), auf die Rückenkontur gelegt
Längen senkrecht, in mm, in Prozent der Körperhöhe und in Prozent der Kopfhöhe (Scheitel bis Kinn).
"""
import json
import sys

import numpy as np

from glb_bilder import Glb

ALLE = ['m_m1', 'm_w1', 'z_m1', 'z_w1', 'e_m1', 'e_w1', 'h_m1', 'h_w1']


def schnitt(pos, idx, achse, wert):
    """Schnittstrecken eines Dreiecksnetzes mit der Ebene pos[achse] = wert."""
    d = pos[:, achse] - wert
    s = d[idx]
    seg = []
    for a, b, c in idx[(s.min(1) < 0) & (s.max(1) >= 0)]:
        pts = []
        for u, v in ((a, b), (b, c), (c, a)):
            if (d[u] < 0) != (d[v] < 0):
                f = d[u] / (d[u] - d[v])
                pts.append(pos[u] + f * (pos[v] - pos[u]))
        if len(pts) == 2:
            seg.append(pts)
    return np.array(seg).reshape(-1, 2, 3)


def haut(g):
    """Hautflächen: Kopf (Material …_Haut) und Rumpf (Grundhaut und Saum). Gibt Liste (art, pos, idx) zurück."""
    j = g.j
    teile = []
    for n in j['nodes']:
        if 'mesh' not in n:
            continue
        m = j['meshes'][n['mesh']]
        kopf, rumpf = m['name'].endswith('_Kopf'), m['name'].endswith('_N7D')
        if not (kopf or rumpf):
            continue
        for p in m['primitives']:
            mat = j['materials'][p['material']]['name']
            if kopf and not ('_Haut' in mat and 'Saum' not in mat):
                continue
            if rumpf and not ('tripo' in mat or 'Haut_Saum' in mat):
                continue
            teile.append(('kopf' if kopf else 'rumpf', g.zugriff(p['attributes']['POSITION']).astype(np.float64),
                          g.zugriff(p['indices']).reshape(-1, 3).astype(np.int64)))
    return teile


def gelenke(g):
    sk = g.j['skins'][0]
    ibm = g.zugriff(sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(np.float64)
    return {g.j['nodes'][n]['name']: np.linalg.inv(ibm[i])[:3, 3] for i, n in enumerate(sk['joints'])}


def kontur(seg, ys, quer, groesste=True):
    """Äußerste Lage (Achse quer) der Schnittstrecken je Höhe; NaN, wo nichts liegt."""
    aus = np.full(len(ys), np.nan)
    if not len(seg):
        return aus
    schritt = ys[1] - ys[0]
    for a, b in seg:
        n = max(2, int(np.ceil(np.linalg.norm(b - a) / (schritt * 0.5))))
        p = a + np.linspace(0, 1, n)[:, None] * (b - a)
        i = np.round((p[:, 1] - ys[0]) / schritt).astype(int)
        ok = (i >= 0) & (i < len(ys))
        if groesste:
            np.fmax.at(aus, i[ok], p[ok, quer])
        else:
            np.fmin.at(aus, i[ok], p[ok, quer])
    return aus


def messen(pfad):
    g = Glb(pfad)
    teile = haut(g)
    gel = gelenke(g)
    kopfpos = np.vstack([p for a, p, _ in teile if a == 'kopf'])
    H = float(kopfpos[:, 1].max())
    ys = np.arange(0.5 * H, H, 0.001)
    mitte = np.vstack([schnitt(p, i, 0, 0.0) for _, p, i in teile])
    vorn = kontur(mitte, ys, 2, True)
    hinten = kontur(mitte, ys, 2, False)
    yi = lambda y: int(round((y - ys[0]) / 0.001))
    # Kinn: von der Nasenspitze abwärts der stärkste Rücksprung der Vorderkontur (über 4 mm Höhe)
    oben = yi(float(kopfpos[:, 1].min()) + 0.25 * (H - float(kopfpos[:, 1].min())))
    nase = oben + int(np.nanargmax(vorn[oben:]))
    unten = max(yi(gel['neck_01'][1]), 4)
    sprung = [(vorn[i] - vorn[i - 4], i) for i in range(unten, nase) if np.isfinite(vorn[i]) and np.isfinite(vorn[i - 4])]
    _, ik = max(sprung)
    kinn = np.array([0, ys[ik], vorn[ik]])
    kw = ik - 4
    while kw > unten and vorn[kw - 1] < vorn[kw]:            # bis zur tiefsten Stelle der Kehle unter dem Kinn
        kw -= 1
    kinnwinkel = np.array([0, ys[kw], vorn[kw]])
    yd = 0.5 * (gel['clavicle_l'][1] + gel['clavicle_r'][1])
    drossel = np.array([0, yd, vorn[yi(yd)]])
    # Rückenkontur: Hinterhaupt (hinterster Punkt des Kopfes), oberer Rücken (hinterster Punkt zwischen spine_03 und neck_01)
    ih = yi(kinn[1]) + int(np.nanargmin(hinten[yi(kinn[1]):]))
    a0, a1 = yi(gel['spine_03'][1]), yi(gel['neck_01'][1])
    ir = a0 + int(np.nanargmin(hinten[a0:a1 + 1]))
    A, B = np.array([hinten[ir], ys[ir]]), np.array([hinten[ih], ys[ih]])
    r = (B - A) / np.linalg.norm(B - A)
    q = np.stack([hinten[ir:ih + 1], ys[ir:ih + 1]], 1) - A
    ab = q[:, 0] * r[1] - q[:, 1] * r[0]                     # Abstand von der Sehne, nach vorn positiv
    ing = ir + int(np.nanargmax(ab))
    nacken = np.array([0, ys[ing], hinten[ing]])
    yc = gel['neck_01'][1]
    c7 = np.array([0, yc, hinten[yi(yc)]])
    # Schulteransatz von vorn: halbe Breite der Haut je Höhe im Halsbereich (ohne Arme: nur |z - Halsachse| < Halbtiefe + 3 cm)
    alle = np.vstack([p for _, p, _ in teile])
    breite = np.full(len(ys), np.nan)
    for i in range(yi(gel['spine_03'][1]), ik + 1):
        s = np.vstack([schnitt(p, t, 1, ys[i]) for _, p, t in teile]).reshape(-1, 3)
        if len(s):
            breite[i] = np.abs(s[:, 0]).max()
    im = yi(yd) + int(np.nanargmin(breite[yi(yd):ik + 1]))
    eng = breite[im]
    isch = im
    while isch > yi(gel['spine_03'][1]) and not breite[isch] >= 1.5 * eng:
        isch -= 1
    schulter = np.array([breite[isch], ys[isch], 0])
    kopfh = H - kinn[1]
    erg = {
        'hoehe': H, 'kopfhoehe': kopfh,
        'kinn_drossel': kinn[1] - drossel[1], 'kinnwinkel_drossel': kinnwinkel[1] - drossel[1],
        'kinn_schulter': kinn[1] - schulter[1], 'nacken_c7': nacken[1] - c7[1],
        'knochen_hals': float(np.linalg.norm(gel['Head'] - gel['neck_01'])), 'halsbreite': 2 * eng,
        'punkte': {'kinn': kinn, 'kinnwinkel': kinnwinkel, 'drossel': drossel, 'nacken': nacken, 'c7': c7,
                   'schulter': schulter, 'hinterhaupt': np.array([0, ys[ih], hinten[ih]])},
        'mitte': mitte, 'gelenke': gel,
    }
    return erg


def tabelle(erg):
    z = ['| Körper | Höhe mm | Kopf mm | Kinn–Drosselgrube mm | % Höhe | % Kopf | Nackengrube–C7 mm | % Höhe | Knochen Hals mm | % Höhe |',
         '|---|---|---|---|---|---|---|---|---|---|']
    for k, e in erg.items():
        H = e['hoehe']
        z.append('| `%s` | %.0f | %.0f | %.1f | %.2f | %.1f | %.1f | %.2f | %.1f | %.2f |' % (
            k, H * 1000, e['kopfhoehe'] * 1000, e['kinn_drossel'] * 1000, e['kinn_drossel'] / H * 100,
            e['kinn_drossel'] / e['kopfhoehe'] * 100,
            e['nacken_c7'] * 1000, e['nacken_c7'] / H * 100, e['knochen_hals'] * 1000, e['knochen_hals'] / H * 100))
    return '\n'.join(z)


def bild(erg, datei):
    from PIL import Image, ImageDraw
    b = 520
    B = Image.new('RGB', (b * len(erg), 900), 'white')
    D = ImageDraw.Draw(B)
    for ki, (k, e) in enumerate(erg.items()):
        H = e['hoehe']
        ma = 860 / (0.36 * H)
        P = lambda p: (ki * b + b * 0.5 + p[2] * ma, 880 - (p[1] - 0.64 * H) * ma)
        for a, c in e['mitte']:
            D.line([P(a), P(c)], fill=(120, 120, 120), width=2)
        for n, p in e['punkte'].items():
            if n == 'schulter':
                q = P(np.array([0, p[1], 0]))
                D.line([(ki * b + 20, q[1]), (ki * b + b - 20, q[1])], fill=(0, 140, 0))
                D.text((ki * b + 22, q[1] - 12), 'Schulteransatz', fill=(0, 140, 0))
                continue
            q = P(p)
            D.ellipse([q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5], fill=(220, 0, 0))
            D.text((q[0] + 8, q[1] - 6), n, fill=(160, 0, 0))
        for n in ('Head', 'neck_01'):
            q = P(e['gelenke'][n])
            D.ellipse([q[0] - 4, q[1] - 4, q[0] + 4, q[1] + 4], outline=(0, 0, 200), width=2)
            D.text((q[0] + 6, q[1] - 6), n, fill=(0, 0, 200))
        D.text((ki * b + 8, 6), '%s  Hoehe %.0f mm, Kinn-Drosselgrube %.2f %%, Nacken-C7 %.2f %%' % (
            k, H * 1000, e['kinn_drossel'] / H * 100, e['nacken_c7'] / H * 100), fill='black')
    B.save(datei)


def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    o = dict(x[2:].split('=', 1) for x in sys.argv[1:] if x.startswith('--'))
    erg = {k: messen('%s/%s.glb' % (a[0], k)) for k in (a[1:] or ALLE)}
    print(tabelle(erg))
    if 'bild' in o:
        bild(erg, o['bild'])
    if 'json' in o:
        json.dump({k: {n: (float(v) if not isinstance(v, dict) else {m: [float(x) for x in p] for m, p in v.items()})
                       for n, v in e.items() if n != 'mitte'} for k, e in erg.items()}, open(o['json'], 'w'), indent=1)


if __name__ == '__main__':
    main()
