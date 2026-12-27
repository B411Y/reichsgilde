"""Kartenblatt 1024 x 1024 fuer das Eisenbuendel: Farbe aus der Vorlage, Relief und Rauheit gerechnet.
Aufruf: py eisen_karten.py <vorlage.png> <holz.png> <zielordner> <a|b>"""
import cv2, sys, numpy as np
from scipy.ndimage import distance_transform_edt
cv2.setNumThreads(3); R = 1200; N = 1024
LUM = np.float32([.0722, .7152, .2126]); lum = lambda c: c @ LUM; clip = lambda x: np.clip(x, 0, 1)
FL, FA = 45, 11; UM = 4 * (FL + FA)                                                  # Mantelkarte einer Stange: vier Flaechen, vier gebrochene Kanten, in v rundum
ENT = .3; LANG = 936; EK = 60
LAGE = {}                                                                            # Name -> x, y, b, h
for i in range(3): LAGE["E%d" % i] = (4, 4 + i * (UM + FA + 4), LANG, UM + FA)              # unten FA Zeilen wiederholt
for i in range(8): LAGE["K%d" % i] = (948 + 4, 4 + i * (EK + 8), EK, EK)
for i in range(2): LAGE["HE%d" % i] = (952, 550 + i * 46, 56, 38)
LAGE["CU"] = (4, 721, 1000, 28); LAGE["SE"] = (4, 757, 1000, 50); LAGE["H0"] = (4, 813,  348, 180); LAGE["H1"] = (360, 813, 348, 180)
LAGE["KN"] = (716, 813, 84, 72); LAGE["SP"] = (4, 997, 600, 25); LAGE["ST"] = (808, 813, 60, 40)


def rausch(form, s, r, sy=None):
    a = cv2.GaussianBlur(r.standard_normal(form).astype("f"), (0, 0), sigmaX=s, sigmaY=sy or s, borderType=cv2.BORDER_WRAP if 0 else cv2.BORDER_REFLECT_101); return a / a.std()


def hammer(h, w, r, rad, n, tief):
    """ueberlappende flache Schlagdellen; jeder Punkt nimmt den tiefsten Schlag -> Grate zwischen den Dellen"""
    H = np.zeros((h, w), "f"); y, x = np.mgrid[:h, :w].astype("f")
    for _ in range(n):
        cy, cx, a, b = r.uniform(-6, h + 6), r.uniform(0, w), rad * r.uniform(.7, 1.4), rad * r.uniform(.6, 1.1); t = r.uniform(.5, 1) * tief
        H = np.minimum(H, -t * (1 - ((x - cx) / a) ** 2 - ((y - cy) / b) ** 2).clip(0))
    return H


def streifen(V):
    """drei Vorderflaechen der Vorlage gerade ziehen (Licht an den Oberkanten bleibt draussen), Bindung herausnehmen"""
    P = [([(50, 420), (250, 438), (400, 455), (650, 477), (1000, 505), (1290, 530)], [(50, 457), (250, 478), (400, 494), (650, 516), (1000, 543), (1290, 564)]),
         ([(50, 496), (250, 515), (400, 527), (650, 549), (1000, 577), (1290, 604)], [(50, 533), (250, 554), (400, 568), (650, 592), (1000, 619), (1290, 646)]),
         ([(50, 572), (250, 592), (400, 605), (650, 626), (1000, 657), (1290, 681)], [(50, 610), (250, 632), (400, 645), (650, 668), (1000, 702), (1290, 722)])]
    aus = []
    for o, u in P:
        x = np.linspace(45, 1292, LANG).astype("f"); yo, yu = [np.interp(x, *np.array(q, float).T) for q in (o, u)]; t = (np.arange(FL + FA) + .5)[:, None] / (FL + FA)
        c = cv2.remap(V, np.broadcast_to(x, (FL + FA, LANG)).copy(), np.float32(yo * (1 - t) + yu * t), cv2.INTER_CUBIC); weg = ((x > 250) & (x < 356)) | ((x > 990) & (x < 1106)); gut = ~weg
        i = np.nonzero(weg)[0]
        for g in np.split(i, np.nonzero(np.diff(i) > 1)[0] + 1):                      # Luecke mit einem Stueck Stange von weiter rechts bzw. links schliessen
            a, b = g[0], g[-1] + 1; d = 150 if a < 400 else -190; w = 14; s = c[:, a - w + d:b + w + d].copy(); m = np.ones(b - a + 2 * w, "f"); m[:w] = np.linspace(0, 1, w); m[-w:] = np.linspace(1, 0, w); c[:, a - w:b + w] = c[:, a - w:b + w] * (1 - m[None, :, None]) + s * m[None, :, None]
        c = c * (.200 / cv2.GaussianBlur(lum(c), (0, 0), 60))[..., None] ** .8 if 0 else c * (lum(c).mean() / cv2.GaussianBlur(lum(c), (0, 0), sigmaX=90, sigmaY=16))[..., None]; ro = clip((c[..., 2] - c[..., 0] - .02) / .10)[..., None]; g = lum(c)[..., None]; aus.append(clip(c * (1 - ENT * ro) + ENT * ro * g * np.float32([1.08, 1.0, .97])))     # Rost der Vorlage daempfen, er kommt gezielt in die Tiefen
    return aus


def eisen(S, nr, r, rost):
    """Mantel einer Stange: vier Flaechen aus den Vorlagestreifen, Zunder, Dellen, Rost in den Tiefen, sparsam blanke Kanten"""
    c = np.zeros((UM, LANG, 3), "f"); g = np.zeros((UM, 1), "f"); B = FL + FA
    for f in range(4):
        q = S[(f + nr) % 3]; q = np.roll(q, int(r.integers(0, LANG)), 1) if (f + nr) % 2 else q[:, ::-1]; q = q[::-1] if f % 3 == 1 else q
        for k in range(-5, B + 5):                                                   # weicher Uebergang mitten in der Fase
            m = clip(min((k + 5.5) / 10, (B + 4.5 - k) / 10)); y = (f * B + k - FA // 2) % UM; c[y] += m * q[min(max(k, 0), B - 1)]; g[y] += m
    c /= g[..., None]; h = hammer(UM, LANG, r, 27, 170, .0015); h += .00007 * rausch((UM, LANG), 1.2, r) + .00016 * rausch((UM, LANG), 6, r, 3)
    fein = lum(c) - cv2.GaussianBlur(lum(c), (0, 0), 6); h += .0035 * fein
    tief = clip((cv2.GaussianBlur(h, (0, 0), 9) - h) / .0006); hoch = clip((h - cv2.GaussianBlur(h, (0, 0), 9)) / .0005)
    gr = lum(c); c = (gr[..., None] + (c - gr[..., None]) * 1.05) * 1.22; c *= (1 - .15 * tief + .13 * hoch)[..., None]
    v = np.arange(UM); ab = np.min([np.abs(v - (f * B + B - FA / 2)) for f in range(-1, 5)], 0)[:, None].astype("f")   # Abstand zur Mitte der Fase
    ab = ab + 1.8 * rausch((UM, LANG), 5, r, 2); kante = clip((7.5 - ab) / 4); bruch = clip(.34 * rausch((UM, LANG), 11, r, 5) + .30 * rausch((UM, LANG), 2.0, r) + .34)
    blank = kante * bruch; fl = clip(rausch((UM, LANG), 24, r, 12) * .55 - .62 + rost) * clip(.55 + .7 * tief + .35 * rausch((UM, LANG), 2.2, r))
    fl = clip(fl) * (1 - blank); c = c * (1 - .75 * fl[..., None]) + .75 * fl[..., None] * np.float32([.085, .165, .33]) * (.75 + 1.1 * gr / gr.mean() * .3)[..., None]
    bl_ = blank * clip(.80 + .22 * rausch((UM, LANG), 1.3, r) + 5 * fein); c = c * (1 - bl_[..., None]) + bl_[..., None] * np.float32([.62, .61, .59]); h = h - .0007 * kante * clip(rausch((UM, LANG), 6, r, 3)) + .00018 * fl
    return clip(c), h, clip(.64 + .24 * fl - .12 * blank + .10 * tief), clip(.30 - .3 * fl + .12 * blank)


def ende(V, q, r, rost):
    c = cv2.warpPerspective(V, cv2.getPerspectiveTransform(np.float32(q), np.float32([[0, 0], [EK, 0], [EK, EK], [0, EK]])), (EK, EK), flags=cv2.INTER_CUBIC); c = c * .275 / lum(c).mean(); c = clip(.6 * c + .4 * lum(c)[..., None] * np.float32([1.10, 1.0, .97]))
    y, x = np.mgrid[:EK, :EK].astype("f"); w = r.uniform(-.5, .5); schrot = np.abs(((x * np.cos(w) + y * np.sin(w)) / 11 + .12 * rausch((EK, EK), 5, r)) % 1 - .5)         # Abschrotspuren: grobe Riefen
    h = hammer(EK, EK, r, 13, 16, .0011) + .0006 * schrot + .00016 * rausch((EK, EK), 1.1, r) + .003 * (lum(c) - cv2.GaussianBlur(lum(c), (0, 0), 6)); t = clip((cv2.GaussianBlur(h, (0, 0), 7) - h) / .0006)
    ra = np.minimum(np.minimum(x, EK - x), np.minimum(y, EK - y)) + 1.2 * rausch((EK, EK), 3, r); k = clip((6.5 - ra) / 3) * clip(.45 + .5 * rausch((EK, EK), 6, r)); fl = clip(rausch((EK, EK), 9, r) * .5 - .55 + rost) * (1 - k)
    c = c * (1 - .30 * t + .3 * (schrot - .25))[..., None]; c = c * (1 - .7 * fl[..., None]) + .7 * fl[..., None] * np.float32([.08, .17, .35]); c = c * (1 - .75 * k[..., None]) + .75 * k[..., None] * np.float32([.60, .58, .55]); return clip(c), h, clip(.66 + .2 * fl - .10 * k), clip(.3 - .3 * fl + .12 * k)


def kupfer(V, r):
    b, l, _ = (0, 0, 0); w, hh = LAGE["CU"][2:]; T = []
    for q in ([(262, 440), (288, 442), (290, 640), (266, 640)], [(1003, 510), (1028, 512), (1027, 698), (1002, 694)]):
        T.append(cv2.warpPerspective(V, cv2.getPerspectiveTransform(np.float32(q), np.float32([[0, hh], [0, 0], [200, 0], [200, hh]])), (200, hh), flags=cv2.INTER_CUBIC))
    c = np.concatenate([T[0], T[0][:, ::-1], T[1][::-1], T[1][::-1, ::-1], T[0][::-1], T[0][::-1, ::-1]], 1)[:, :w]; c = c * (.40 / cv2.GaussianBlur(lum(c), (0, 0), 25))[..., None]
    h = hammer(hh, w, r, 10, 260, .0010) + .0001 * rausch((hh, w), 1.2, r); t = clip((cv2.GaussianBlur(h, (0, 0), 6) - h) / .0005); g = clip((h - cv2.GaussianBlur(h, (0, 0), 6)) / .0004)
    y = np.arange(hh)[:, None]; k = clip((3 - np.minimum(y, hh - 1 - y)) / 2.) * clip(.5 + .4 * rausch((hh, w), 8, r)); c = c * (1 - .20 * t + .24 * g + .45 * k)[..., None]
    return clip(c), h, clip(.46 + .22 * t - .10 * g), np.full((hh, w), .55, "f")


def seil(V, r, h, w, n, farbe):
    """n gedrehte Straenge nebeneinander, Drehung schraeg wie in der Vorlage, feine Fasern"""
    y, x = np.mgrid[:h, :w].astype("f"); s = h / n; q = (y / s) % 1; nr = np.floor(y / s); u = (2 * q - 1); d = np.arcsin(np.clip(u, -1, 1)) / np.pi
    f = (x / (s * 1.45) + nr * .37 + d * 1.9 + .05 * rausch((h, w), 7, r)) % 1; litze = np.sqrt(np.clip(1 - (2 * f - 1) ** 2, 0, 1)); H = .0011 * litze + .00012 * rausch((h, w), .8, r)
    fa = rausch((h, w), 1.6, r, .7); l = (.42 + .58 * litze ** .8) * (1 - .55 * np.abs(u) ** 4) * (1 + .085 * fa + .05 * rausch((h, w), 14, r)); c = np.float32(farbe)[None, None] * l[..., None] * 1.12; c[..., 0] *= 1 - .08 * (1 - litze); return clip(c), H, np.full((h, w), .93, "f"), np.zeros((h, w), "f")


def karten(vorlage, holz, art):
    V = cv2.imread(vorlage).astype("f") / 255; r = np.random.default_rng(11 if art == "a" else 29); rost = .05 if art == "a" else .30; K = {}; S = streifen(V)
    if art == "b": S = [np.roll(s, 311, 1)[:, ::-1] * np.float32([.93, .99, 1.05]) for s in S]
    if art == "a": S = [s * np.float32([1.03, 1.0, .985]) for s in S]
    for i in range(3): K["E%d" % i] = tuple(np.concatenate([q, q[:FA]]) for q in eisen(S, i, r, rost))
    Q = [[(1372, 446), (1402, 424), (1403, 490), (1378, 510)], [(1418, 412), (1442, 394), (1443, 455), (1421, 472)], [(1341, 480), (1361, 462), (1362, 520), (1341, 535)], [(1412, 510), (1436, 492), (1437, 545), (1413, 562)],
         [(1376, 612), (1402, 598), (1402, 650), (1374, 678)], [(1420, 578), (1447, 560), (1447, 610), (1420, 636)], [(1310, 510), (1329, 492), (1331, 545), (1312, 562)], [(1454, 470), (1475, 452), (1476, 500), (1456, 518)]]
    for i, q in enumerate(Q): K["K%d" % i] = ende(V, q, r, rost)
    K["CU"] = kupfer(V, r); K["SE"] = seil(V, r, 50, 1000, 3, (.47, .63, .72)); K["ST"] = seil(V, r, 40, 60, 2, (.50, .66, .75))
    kn = cv2.warpPerspective(V, cv2.getPerspectiveTransform(np.float32([(292, 599), (339, 599), (339, 640), (292, 640)]), np.float32([[0, 0], [84, 0], [84, 72], [0, 72]])), (84, 72), flags=cv2.INTER_CUBIC); K["KN"] = (kn, .006 * (cv2.GaussianBlur(lum(kn), (0, 0), 1.2) - .5), np.full((72, 84), .93, "f"), np.zeros((72, 84), "f"))
    B = cv2.imread(holz).astype("f") / 255
    for i, (y, x) in enumerate(((330, 235), (60, 215))):
        c = cv2.rotate(B[y:y + 348, x:x + 180], cv2.ROTATE_90_CLOCKWISE); c = clip(c * np.float32([.95, .97, .95]) * (.47 / lum(c).mean())); l = lum(c); H = .006 * (l - cv2.GaussianBlur(l, (0, 0), 5)); v = np.arange(180)[:, None]; K["H%d" % i] = (c, H, np.full(l.shape, .88, "f"), np.zeros(l.shape, "f"))
    for i, q in enumerate(([(82, 637), (166, 652), (167, 689), (82, 681)], [(1146, 742), (1242, 755), (1241, 790), (1146, 781)])):
        c = cv2.warpPerspective(V, cv2.getPerspectiveTransform(np.float32(q), np.float32([[0, 0], [56, 0], [56, 38], [0, 38]])), (56, 38), flags=cv2.INTER_CUBIC); l = lum(c); K["HE%d" % i] = (clip(c * .47 / l.mean()), .005 * (l - cv2.GaussianBlur(l, (0, 0), 4)), np.full(l.shape, .92, "f"), np.zeros(l.shape, "f"))
    c = cv2.resize(K["E0"][0][60:100], (600, 25), interpolation=cv2.INTER_AREA); u = np.abs(np.linspace(-1, 1, 600)); hell = .10 + .55 * clip((u - .955) / .045); K["SP"] = (c * hell[None, :, None].astype("f"), np.zeros((25, 600), "f"), np.full((25, 600), .95, "f"), np.zeros((25, 600), "f"))
    return K


def blatt(K, ziel, name):
    F = np.zeros((N, N, 3), "f"); M = np.full((N, N), -1, int); HO = np.zeros((N, N), "f"); O = np.zeros((N, N, 3), "f"); NB = np.zeros((N, N, 3), "f")
    for i, (n, (c, h, ra, me)) in enumerate(K.items()):
        x, y, b, hh = LAGE[n]; assert c.shape[:2] == (hh, b), (n, c.shape); s = np.s_[y:y + hh, x:x + b]; assert (M[s] < 0).all(), n; M[s] = i; F[s] = c
        dx, dy = np.gradient(h, axis=1) * R, np.gradient(h, axis=0) * R; q = np.dstack([-dx, dy, np.ones_like(dx)]); NB[s] = q / np.linalg.norm(q, axis=-1, keepdims=True); O[s] = np.dstack([np.ones_like(h), ra, me])
    _, ix = distance_transform_edt(M < 0, return_indices=True); F, NB, O = F[tuple(ix)], NB[tuple(ix)], O[tuple(ix)]
    sp = lambda n, b: cv2.imwrite("%s/%s_%s.png" % (ziel, name, n), (clip(b) * 255 + .5).astype("uint8"), [cv2.IMWRITE_PNG_COMPRESSION, 9]); sp("farbe", F); sp("normal", NB[..., ::-1] * .5 + .5); sp("orm", cv2.resize(O, (N // 2, N // 2), interpolation=cv2.INTER_AREA)[..., ::-1])


if __name__ == "__main__":
    vor, holz, ziel, art = sys.argv[1:5]; blatt(karten(vor, holz, art), ziel, "eisenbuendel_" + art)
