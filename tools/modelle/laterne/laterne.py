# laterne.py - Raumlaterne aus dem Vorlagebild: Eichengestell, Eisendach, vier gleiche Hornscheiben, Kerze in der Schale, Buegel, Ring, Haken
# AUFRUF: python laterne.py <vorlage_stehend.png> <ziel>        (Bauweise und Masse: LIESMICH.md)
# Meter, X Ost, Y hoch, Z zur Tuer, Ursprung in der Mitte der Standflaeche; gebaut in der Stellung "haengt"
import sys, os, cv2, json, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "warenkisten"))
from kiste_gemein import Netz, ent, kerben, spiegeln, hell, LUM
V = cv2.imread(sys.argv[1]).astype(np.float32) / 255; Z = sys.argv[2]; os.makedirs(Z, exist_ok=True); rb = np.random.default_rng(7)
R = 3000.; cm = .01
FUSS, PF, DU, DO, DH, ZY, BO, RY, RR = .079, .070, .173, .230, .088, .180, .3085, .3155, .015        # Fuss, Pfosten aussen (halb), Traufe, Dachspitze, Traufe halb, Zapfen, Buegelscheitel, Ring im Buegel, Ring
# ---- Karten aus dem Bild (laengs = waagerecht)
quer = lambda c: cv2.rotate(c, cv2.ROTATE_90_COUNTERCLOCKWISE)
def fuge(a, b, w=24):
    m = np.linspace(0, 1, w, dtype=np.float32)[None, :, None]; return np.concatenate([a[:, :-w], a[:, -w:] * (1 - m) + b[:, :w] * m, b[:, w:]], 1)
p1 = quer(ent(V, [(876, 312), (940, 312), (941, 552), (876, 552)], 62, 240)); p2 = quer(ent(V, [(876, 622), (941, 622), (943, 908), (876, 900)], 62, 286)); P = hell(fuge(p2, p1), .30)
R1 = ent(V, [(526, 297), (838, 304), (838, 350), (526, 341)], 340, 48); R2 = ent(V, [(526, 828), (838, 851), (838, 899), (526, 875)], 340, 48)
F = ent(V, [(420, 890), (936, 941), (936, 988), (420, 946)], 520, 64)
sp, l, r = (780, 30), (410, 281), (934, 291); f = lambda s, t: tuple(np.array(sp) + t * (np.array(l) - sp) * (1 - s) + t * (np.array(r) - sp) * s)
HS = float(np.hypot(DH, DO - DU)); dw, dh = 560, round(560 * HS / (2 * DH)); D = cv2.warpAffine(V, cv2.getAffineTransform(np.float32([sp, l, r]), np.float32([(dw / 2, 0), (0, dh), (dw, dh)])), (dw, dh), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
yy, xx = np.mgrid[:dh, :dw].astype(np.float32); innen = np.minimum((xx - dw / 2) + yy * dw / 2 / dh, dw / 2 + yy * dw / 2 / dh - xx)       # Abstand zum Grat: ausserhalb mit gespiegeltem Eisen fuellen
E0 = V[118:204, 672:822]; E = np.concatenate([E0, E0[:, ::-1], E0[::-1], E0[::-1, ::-1], E0, E0[:, ::-1]], 1); m = np.clip(innen / 14, 0, 1)[..., None]; voll = np.tile(E, (5, 1, 1))[:dh, :dw]; D = D * m + voll * m[..., :1] * 0 + voll * (1 - m)
D, E = D * .92, E * .92
loch = np.zeros((dh, dw), np.float32); g = cv2.GaussianBlur(D @ LUM, (0, 0), 1.5); zeile = slice(int(dh * .68), int(dh * .90)); g2 = np.full_like(g, 1); g2[zeile] = g[zeile]
n, lab, st, mi = cv2.connectedComponentsWithStats((g2 < .105).astype(np.uint8)); L = sorted((mi[i][0], mi[i][1], st[i][4]) for i in range(1, n) if st[i][4] > 60); print("Loecher", [tuple(np.round(q, 0)) for q in L])
for x, y, _ in L: cv2.circle(loch, (round(x), round(y)), 9, 1, -1)
loch = cv2.GaussianBlur(loch, (0, 0), 1.5); D = D * (1 - .85 * loch[..., None])
hz = lambda c, a, k=9: -a * kerben(c, k); ham = lambda c: .0005 * np.clip(cv2.GaussianBlur(c @ LUM, (0, 0), 2) - cv2.GaussianBlur(c @ LUM, (0, 0), 12), -.1, .1) / .1
# Kerze: Mantel aus dem Bild (vorn 160 Grad, abgewickelt), hinten gespiegelt
K = ent(V, [(670, 566), (786, 566), (784, 732), (672, 732)], 116, 170); w = (np.sin(np.radians(np.linspace(-78, 78, 150))) * .5 + .5) * 115; K = cv2.remap(K, np.tile(w.astype(np.float32), (170, 1)), np.tile(np.arange(170, dtype=np.float32)[:, None], (1, 150)), cv2.INTER_CUBIC)
sch = cv2.GaussianBlur((K @ LUM).mean(0, keepdims=True), (0, 0), 14); K = np.clip(K * ((K @ LUM).mean() / sch)[..., None], 0, 1); K = np.concatenate([K, K[:, ::-1]], 1); wachs = lambda c: np.clip((c * .72 + (c @ LUM)[..., None] * np.float32([.78, .98, 1.08]) * .28) * 1.18, 0, 1); K = wachs(K); W = wachs(V[552:566, 700:722]); W = cv2.resize(W, (60, 60), interpolation=cv2.INTER_CUBIC)
# Horn: rechte Scheibe des Bildes (ohne Kerze) auf volle Breite, Licht von oben nach unten ausgeglichen; Deckung aus den Schlieren
S1 = ent(V, [(951, 332), (1046, 302), (1049, 790), (951, 850)], 100, 414); S2 = ent(V, [(541, 352), (608, 353), (612, 812), (541, 806)], 74, 414)
naht = lambda c: np.clip(c / cv2.GaussianBlur(c, (0, 0), 45) * np.float32([.36, .58, .70]), 0, 1); S1, S2 = naht(S1), naht(S2); H = fuge(fuge(fuge(S2, S1, 20), S2[::-1], 20), S1[::-1, ::-1], 20); H = H[:, :327]
hl = H @ LUM; al = np.clip(.27 + 1.1 * (hl - cv2.GaussianBlur(hl, (0, 0), 25)) + .05 * cv2.GaussianBlur(rb.standard_normal(hl.shape).astype(np.float32), (0, 0), 30) * 60, .18, .48)
cv2.imwrite(Z + "/horn_farbe.png", np.dstack([H, al]) * 255)
N = Netz(R); k = N.karte
k("F", F, .160, .0235, hz(F, .0008)); k("U", np.concatenate([(F[:, ::-1], F, F[::-1, ::-1], F[::-1])[i % 4][6:-6] * .75 for i in range(8)], 0), .160, .160, None, .5); k("P", P, .154, .0165, hz(P, .0007)); k("A", R1, .110, .0145, hz(R1, .0007)); k("B", R2, .110, .0145, hz(R2, .0007))
k("D", D, 2 * DH, HS, ham(D) - .002 * loch); k("T", ent(V, [(470, 289), (890, 297), (890, 301), (470, 293)], 560, 10), 2 * DH, .0032); k("E", E, .335, .035, ham(E)); k("K", K, .110, .058, .0010 * (cv2.GaussianBlur(K @ LUM, (0, 0), 3) - (K @ LUM).mean()) / .1); k("W", W, .03, .03); k("S", np.tile(E, (4, 1, 1))[:344, :400] * .30, .18, .155, None, .25)
TEIL = []
def teil(n): TEIL.append((n, len(N.P)))
def rohr(ringe, karte, breite=None, v0=0., glatt=True, um=0., zu=False):
    """Ringe gleicher Punktzahl verbinden (geschlossen); u ueber den Umfang (breite der Karte), v entlang; zu = Enden schliessen"""
    A = [np.array(q, float) for q in ringe]; n = len(A[0]); L = np.r_[0, np.cumsum([np.linalg.norm(b - a, axis=1).mean() for a, b in zip(A, A[1:])])]; br = breite or max(np.linalg.norm(np.roll(a, -1, 0) - a, axis=1).sum() for a in A)
    um_ = np.linalg.norm(np.roll(A[len(A) // 2], -1, 0) - A[len(A) // 2], axis=1); W_ = np.r_[0, np.cumsum(um_)]; W_ = W_ / W_[-1] * br; NN = []
    for i, a in enumerate(A):
        tu = np.roll(a, -1, 0) - np.roll(a, 1, 0); b, c = A[max(i - 1, 0)], A[min(i + 1, len(A) - 1)]; q = np.cross(tu, c - b); NN.append(q / np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9))
    for i in range(len(A) - 1):
        for j in range(n):
            j2 = (j + 1) % n; x0, x1 = um + W_[j], um + W_[j + 1]; v1, v2 = v0 + L[i], v0 + L[i + 1]
            N.viereck([A[i][j], A[i][j2], A[i + 1][j2], A[i + 1][j]], UV(karte, [(x0, v1), (x1, v1), (x1, v2), (x0, v2)], br < .0345), karte, [NN[i][j], NN[i][j2], NN[i + 1][j2], NN[i + 1][j]] if glatt else None)
    if zu:
        for a, um_ in ((A[0], 1), (A[-1], 0)): deckel(a[::-1] if um_ else a, karte)
def UV(karte, q, drehen):
    """E ist lang: laengs auf u legen und passend verschieben"""
    if karte != "E": return q
    q = np.array(q)
    if drehen: q = q[:, ::-1]
    q[:, 0] -= np.floor(q[:, 0].min() / .29) * .29; return [tuple(x) for x in q]
def deckel(a, karte, o=(.004, .004)):
    a = np.array(a); n = np.cross(a[1] - a[0], a[2] - a[0]); n /= np.linalg.norm(n); e = a[1] - a[0]; e /= np.linalg.norm(e); f = np.cross(e, n); q = np.stack([(a - a[0]) @ e, (a - a[0]) @ f], 1); q -= q.min(0) - o
    if np.ptp(q[:, 1]) > np.ptp(q[:, 0]): q = np.stack([q[:, 1], q[:, 0]], 1)
    for i in range(1, len(a) - 1): N.tri(a[[0, i, i + 1]], q[[0, i, i + 1]], karte)
def kreis(n, r, y=0., d=0.): t = np.radians(np.arange(n) * 360 / n + d); return np.stack([r * np.sin(t), np.full(n, y), r * np.cos(t)], 1)
def leiste(a, b, L, Q, hl, hq, karte, fase=.002, enden=False, v0=0., ohne=()):
    """Holzleiste von a nach b, quer L x Q (Einheitsvektoren), halbe Staerken; je Seite dieselbe Karte, Kanten gebrochen"""
    a, b, L, Q = (np.array(x, float) for x in (a, b, L, Q)); d = b - a; l = np.linalg.norm(d); d /= l; rechts = np.dot(np.cross(L, Q), d) > 0
    e = [(-hl + fase, -hq), (hl - fase, -hq), (hl, -hq + fase), (hl, hq - fase), (hl - fase, hq), (-hl + fase, hq), (-hl, hq - fase), (-hl, -hq + fase)]
    if not rechts: e = e[::-1]
    p = [L * x + Q * y for x, y in e]; h = N.karten[karte].shape[0] / R
    for i in range(8):
        i2 = (i + 1) % 8; br = np.linalg.norm(p[i2] - p[i]); fas = br < fase * 1.5
        if i in ohne: continue
        v = (.0005 if i % 4 < 2 else h - .0008 - br) if not fas else .001; o = v0 if i % 4 < 2 else max(N.karten[karte].shape[1] / R - l - .0005, 0)
        N.viereck([a + p[i], a + p[i2], b + p[i2], b + p[i]], [(o, v), (o, v + br), (o + l, v + br), (o + l, v)], karte)
    if enden: deckel([b + q for q in p], karte, (.002, .0005)); deckel([a + q for q in p[::-1]], karte, (.02, .0005))
X, Y, T = np.eye(3)
# ---- Gestell
teil("Koerper")
def fussplatte():
    c = .0028
    for y0, a0, y1, a1 in ((0, FUSS - c, c, FUSS), (c, FUSS, .022 - c, FUSS), (.022 - c, FUSS, .022, FUSS - c)):
        for s in range(4):
            M = np.array([[np.cos(s * np.pi / 2), 0, np.sin(s * np.pi / 2)], [0, 1, 0], [-np.sin(s * np.pi / 2), 0, np.cos(s * np.pi / 2)]]); e0, e1 = a0 - c, a1 - c        # senkrechte Kanten gebrochen
            q = lambda x, y, z: M @ np.array([x, y, z]); s0, s1 = (lambda x: x + FUSS) if s % 2 == 0 else (lambda x: FUSS - x), None
            N.viereck([q(-e0, y0, a0), q(e0, y0, a0), q(e1, y1, a1), q(-e1, y1, a1)], [(s0(-e0), .0225 - y0), (s0(e0), .0225 - y0), (s0(e1), .0225 - y1), (s0(-e1), .0225 - y1)], "F")
            N.viereck([q(e0, y0, a0), q(a0, y0, e0), q(a1, y1, e1), q(e1, y1, a1)], [(.150, .0225 - y0), (.154, .0225 - y0), (.154, .0225 - y1), (.150, .0225 - y1)], "F")
    a = FUSS - c; b = a - c; zz = [a] + [b - i * b * 2 / 7 for i in range(8)] + [-a]                # oben Bretter im Bild der Vorderkante, unten dunkel
    for i in range(9):
        x0, x1 = (b if i == 0 else a), (b if i == 8 else a); h = zz[i] - zz[i + 1]; g_ = (lambda x: x + FUSS) if i % 2 else (lambda x: FUSS - x); N.viereck([(-x0, .022, zz[i]), (x0, .022, zz[i]), (x1, .022, zz[i + 1]), (-x1, .022, zz[i + 1])], [(g_(-x0), .0015 + h), (g_(x0), .0015 + h), (g_(x1), .0015), (g_(-x1), .0015)], "F")
    deckel([(b, 0, a), (-b, 0, a), (-a, 0, b), (-a, 0, -b), (-b, 0, -a), (b, 0, -a), (a, 0, -b), (a, 0, b)], "U", (.002, .002))
fussplatte()
for sx in (-1, 1):
    for sz in (-1, 1): leiste((sx * .062, .021, sz * .062), (sx * .062, DU + .001, sz * .062), X, T, .008, .008, "P", .0018)
for M in ((T, X), (-T, X), (X, T), (-X, T)):                                                    # Riegel zwischen den Pfosten; vorn die Tuer
    n, s = M; tuer = n is T; q = .054
    if not tuer:
        for y, kk in ((.0285, "B"), (.1655, "A")): leiste(n * .0660 - s * q + Y * y, n * .0660 + s * q + Y * y, Y, n, .0070, .0030, kk, .0012)
    else:
        for y, kk in ((.0310, "B"), (.1630, "A")): leiste(n * .0675 - s * .0425 + Y * y, n * .0675 + s * .0425 + Y * y, Y, n, .0070, .0035, kk, .0012, v0=.01)
        for x in (-1, 1): leiste(n * .0675 + s * x * .0478 + Y * .0238, n * .0675 + s * x * .0478 + Y * .1702, s, n, .0054, .0035, "P", .0012, True, v0=.004)
    N.viereck([n * .0632 - s * .054 + Y * .022, n * .0632 + s * .054 + Y * .022, n * .0632 + s * .054 + Y * .024, n * .0632 - s * .054 + Y * .024][::1 if np.dot(np.cross(s, Y), n) > 0 else -1], [(0, .002), (.108, .002), (.108, 0), (0, 0)], "S")
# ---- Dach: vier Bleche mit leicht welliger Traufe, Rand, Unterseite
wb = rb.uniform(-1, 1, (4, 6, 2)) * [.0007, .0010]; wb[:, 0] = wb[:, -1] = 0; us = np.linspace(-DH, DH, 6); d = .0022; spitze = np.array([0, DO, 0])
for s in range(4):
    M = np.array([[np.cos(s * np.pi / 2), 0, np.sin(s * np.pi / 2)], [0, 1, 0], [-np.sin(s * np.pi / 2), 0, np.cos(s * np.pi / 2)]]); sg = 1 if s % 2 == 0 else -1
    o = [M @ np.array([u, DU + d + wb[s, i, 0], DH + wb[s, i, 1]]) for i, u in enumerate(us)]; un = [M @ np.array([u, DU + wb[s, i, 0], DH + wb[s, i, 1]]) for i, u in enumerate(us)]; uv = [(DH + sg * u, HS - .0008) for u in us]
    for i in range(5):
        N.tri([o[i], o[i + 1], spitze], [uv[i], uv[i + 1], (DH, .0008)], "D"); N.viereck([un[i], un[i + 1], o[i + 1], o[i]], [(us[i] + DH, .0027), (us[i + 1] + DH, .0027), (us[i + 1] + DH, .0004), (us[i] + DH, .0004)], "T")
        N.tri([un[i + 1], un[i], np.array([0, DU + .012, 0])], [(us[i + 1] + DH, DH), (us[i] + DH, DH), (DH, 0)], "S")
# ---- Schale, Kerze, Docht
A = [kreis(12, r, y) for r, y in ((.0285, .0221), (.0308, .050), (.0308, .0508), (.0288, .0508), (.0275, .027))]; rohr(A[:2], "E"); rohr(A[1:4], "E", glatt=False); rohr(A[3:], "E"); deckel(A[4], "S", (.0, .0))
ry = [(.0172, .027), (.0174, .044), (.0166, .060), (.0176, .078), (.0170, .0895), (.0148, .0912)]; jit = rb.uniform(-.0008, .0008, (6, 10)); K_ = []
for i, (r, y) in enumerate(ry): K_.append(kreis(10, 1, 0) * (r + (jit[i] if i < 5 else 0))[..., None] + [0, y, 0] if i < 5 else kreis(10, r, y))
def mantel(a, b, y0, y1, na, nb):
    for j in range(10):
        q = (j + 1) % 10; j_ = (j + 2) % 10; u0, u1 = .11 * j_ / 10, .11 * (j_ + 1) / 10; N.viereck([a[j], a[q], b[q], b[j]], [(u0, .092 - y0), (u1, .092 - y0), (u1, .092 - y1), (u0, .092 - y1)], "K", [na[j], na[q], nb[q], nb[j]])
nn = kreis(10, 1); auf = (nn + [0, 1.2, 0]) / np.hypot(1, 1.2)
for i in range(1, 5): mantel(K_[i], K_[i + 1], max(ry[i][1], .0345), max(ry[i + 1][1], .0345) + (.0012 if i == 4 else 0), nn if i < 4 else auf, nn if i < 3 else auf)
mulde = kreis(10, .0095, .0885)
for j in range(10): q = (j + 1) % 10; f = lambda p: (.015 + p[0] * .8, .015 + p[2] * .8); N.viereck([K_[5][j], K_[5][q], mulde[q], mulde[j]], [f(K_[5][j]), f(K_[5][q]), f(mulde[q]), f(mulde[j])], "W")
deckel(mulde, "W", (.003, .003))
do = [(0, .087, 0), (.0002, .093, 0), (.0012, .0975, .0003), (.0036, .1000, .0006)]; rohr([np.array(p) + kreis(4, .0009 - .0001 * i)[:, [0, 1, 2]] for i, p in enumerate(do)], "S", zu=True)
# ---- Baender mit Oese auf Kloben (statt Scharniere) auf den Tuerriegeln, Drehriegel rechts
def flach(um, tiefe, z, karte="E", o=(.02, .004)):
    """flacher Umriss (x, y gegen den Uhrzeiger) auf Tiefe z, Dicke tiefe, vordere Kante gebrochen"""
    um = np.array(um); m = um.mean(0); inn = m + (um - m) * (1 - .0006 / np.maximum(np.linalg.norm(um - m, axis=1, keepdims=True), .003)); u0 = um.min(0); f = lambda q: (o[0] + q[0] - u0[0], o[1] + um[:, 1].max() - q[1])
    for i in range(1, len(um) - 1): N.tri([(*inn[j], z + tiefe) for j in (0, i, i + 1)], [f(inn[j]) for j in (0, i, i + 1)], karte)
    for i in range(len(um)):
        j = (i + 1) % len(um); N.viereck([(*um[i], z), (*um[j], z), (*inn[j], z + tiefe), (*inn[i], z + tiefe)], [f(um[i]), f(um[j]), np.add(f(inn[j]), (0, -tiefe * .5)), np.add(f(inn[i]), (0, -tiefe * .5))], karte)
def niet(x, y, z, r, h, n=6, o=(.05, .008)):
    t = np.radians(np.arange(n) * 360 / n); p = [(x + r * np.cos(q), y + r * np.sin(q), z) for q in t]
    for i in range(n): N.tri([p[i], p[(i + 1) % n], (x, y, z + h)], [(o[0] + a[0] - x, o[1] + a[1] - y) for a in (p[i], p[(i + 1) % n], (x, y, 0))], "E", [np.array([a[0] - x, a[1] - y, r]) / np.hypot(np.hypot(a[0] - x, a[1] - y), r) for a in (p[i], p[(i + 1) % n])] + [(0, 0, 1)])
for nr, y in enumerate((.0310, .1630)):
    flach([(-.0545, y - .0044), (-.022, y - .0032), (-.0145, y - .0042), (-.0075, y), (-.0145, y + .0042), (-.022, y + .0032), (-.0545, y + .0044)], .0016, .0709, o=(.03 + .07 * nr, .004))
    for x in (-.046, -.030, -.014): niet(x, y, .0724, .0019, .0011)
    rohr([kreis(8, .0032, y + s * .0052) + [-.0548, 0, .0725] for s in (-1, 1)], "E", zu=True); flach([(-.0685, y - .0036), (-.0575, y - .0030), (-.0575, y + .0030), (-.0685, y + .0036)], .0013, .0699, o=(.12, .01)); niet(-.0637, y, .0711, .0019, .0011)
ry_ = .096; flach([(.034, ry_ - .0030), (.040, ry_ - .0026), (.060, ry_ - .0036), (.060, ry_ + .0034), (.040, ry_ + .0014), (.034, ry_ + .0014), (.0318, ry_ - .0010)], .0022, .0715, o=(.15, .012)); a = np.radians(np.arange(10) * 36)
flach(np.stack([.0618 + .0066 * np.cos(a), ry_ + .0066 * np.sin(a)], 1), .0042, .0699, o=(.08, .006)); niet(.0618, ry_, .0740, .0032, .0018, 8)
# ---- Zapfen am Dach
for s in (-1, 1):
    um = lambda x, r, n=6: np.stack([np.full(n, x), ZY + r * np.cos(np.radians(np.arange(n) * 360 / n) * -s), r * np.sin(np.radians(np.arange(n) * 360 / n) * -s)], 1)
    rohr([um(s * .0795, .0038), um(s * .0935, .0038)], "E")
# ---- Hornscheiben: innen und aussen eigene Flaechen (feste Reihenfolge gegen die Flamme)
HB = json.loads("{}"); hp, hu, hs = [], [], []
for s in range(4):
    M = np.array([[np.cos(s * np.pi / 2), 0, np.sin(s * np.pi / 2)], [0, 1, 0], [-np.sin(s * np.pi / 2), 0, np.cos(s * np.pi / 2)]]); q = [M @ np.array(p) for p in ((-.0545, .029, .0628), (.0545, .029, .0628), (.0545, .167, .0628), (-.0545, .167, .0628))]; u = [(0, 1), (1, 1), (1, 0), (0, 0)]
    for t in ((0, 1, 2), (0, 2, 3)): hp += [[q[i] for i in t], [q[i] - M @ np.array([0, 0, .0008]) for i in t[::-1]]]; hu += [[u[i] for i in t], [u[i] for i in t[::-1]]]; hs += [1, 0]
np.savez(Z + "/horn.npz", P=np.array(hp), U=np.array(hu), aussen=np.array(hs))
# ---- Buegel (Drehpunkt Zapfenachse), Ring (Drehpunkt Schelle), Haken
teil("Buegel"); bw = .0935 + .0036; w = np.radians(np.linspace(-90, 90, 17)); mitte = np.stack([bw * np.sign(np.sin(w)) * np.abs(np.sin(w)) ** .92, ZY + (BO - ZY) * np.cos(w) ** .92, w * 0], 1); tg = np.gradient(mitte, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); aus = np.cross(T, tg); aus = np.where((aus * (mitte - [0, ZY, 0])).sum(1, keepdims=True) < 0, -aus, aus)
ringe = [[p - o_ * .0017 - T * b_, p - o_ * .0017 + T * b_, p + o_ * .0017 + T * b_, p + o_ * .0017 - T * b_] for p, o_, b_ in zip(mitte, aus, .0065 - .0012 * np.abs(np.sin(w)))]; rohr([q[::-1] for q in ringe], "E", glatt=False)
for s in (-1, 1):
    n = 10; um = lambda x, r: np.stack([np.full(n, s * x), ZY + r * np.cos(np.arange(n) * 2 * np.pi / n * -s), r * np.sin(np.arange(n) * 2 * np.pi / n * -s)], 1)
    rohr([um(.0918, .0092), um(.0975, .0092), um(.0990, .0080)], "E", glatt=False); deckel(um(.0990, .0080), "E", (.03, .003)); deckel(um(.0918, .0092)[::-1], "E", (.06, .003)); rohr([um(.0988, .0042), um(.1010, .0038), um(.1018, .0018)], "E"); deckel(um(.1018, .0018), "E")
sr = lambda x, g=0.: np.array([(x, BO - .0032 - g, .0068 + g), (x, BO + .0095, .0060 + g), (x, BO + .0112 + g, .0030), (x, BO + .0112 + g, -.0030), (x, BO + .0095, -.0060 - g), (x, BO - .0032 - g, -.0068 - g)]); rohr([sr(-.0058, -.0008), sr(-.0046), sr(.0046), sr(.0058, -.0008)], "E", glatt=False, zu=True)
teil("Ring"); t = np.radians(np.arange(12) * 30); mr = np.stack([RR * np.sin(t), RY + RR - RR * np.cos(t), t * 0], 1); ra = [[m_ + (np.array([np.sin(q), -np.cos(q), 0]) * np.cos(b_) + T * np.sin(b_)) * .0027 for b_ in np.radians(np.arange(5) * 72)] for m_, q in zip(mr, t)]; rohr([q for q in ra + ra[:1]], "E")
ro = RY + 2 * RR; teil("Haken"); hr = .0027 + .0032; b_ = np.radians(np.array([250, 215, 180, 145, 110, 90])); hm = [(0, ro + np.sin(q) * -hr * 0 + hr * np.cos(np.radians(g_)), hr * np.sin(np.radians(g_))) for g_, q in zip((60, 95, 135, 180, 225, 270), b_)] + [(0, ro + .008, -hr * .85), (0, ro + .016, -hr * .35), (0, ro + .025, 0), (0, ro + .040, 0)]
hm = np.array(hm); tg = np.gradient(hm, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); rohr([[p + (X * np.cos(q) + np.cross(d_, X) * np.sin(q)) * r_ for q in np.radians(np.arange(5) * 72)] for p, d_, r_ in zip(hm, tg, [.0018] + [.0032] * 9)], "E", zu=True)
teil("Ende"); N.fertig(Z, "laterne")
orm = np.zeros((1024, 1024, 3), np.float32) + np.float32([0, .9, 1])
for n in N.karten:
    x, y = N.lage[n]; h, b = N.karten[n].shape[:2]
    if n in "EDST": orm[y - 4:y + h + 4, x - 4:x + b + 4] = [.7, .58, 1]
    if n in "KW": orm[y - 4:y + h + 4, x - 4:x + b + 4] = [0, .55, 1]
cv2.imwrite(Z + "/laterne_orm.png", (cv2.resize(orm, (512, 512), interpolation=cv2.INTER_AREA) * 255 + .5).astype(np.uint8))
json.dump(dict(teile=[(a, x, b) for (a, x), (_, b) in zip(TEIL, TEIL[1:])], buegel=[0, ZY, 0], ring=[0, RY, 0], griff=[0, BO - .0017, 0], haken=[0, ro + .025, 0], flamme=[.0010, .0965, .0004], licht=[0, .118, 0]), open(Z + "/laterne.json", "w")); print({a: b - x for (a, x), (_, b) in zip(TEIL, TEIL[1:])}, "Ring oben %.4f, Haken setzt an %.4f" % (ro + .0027, ro + .025))
