"""Netz des Eisenbuendels: 15 Stangen, zwei Kupferstreifen, zwei Dreifachschnuere mit Knoten, zwei Unterleghoelzer. Aufruf: py eisen_netz.py <zielordner>
Mass in Metern, X laengs, Y hoch (0 = Unterkante Hoelzer, LAGE = Auflage der naechsten Lage), Z quer; Knoten bei +Z. Je Lage zwei Stueck, das zweite um 180 Grad gedreht"""
import sys, numpy as np
from eisen_karten import LAGE as BL, R, FL, FA, UM, LANG, EK, N as BLATT
LAGE, HOLZ = .170, .030; ZA = .135; HX = (.300, .345); BX = (.1985, .2205, .2505)       # Auflagehoehe, Holzhoehe, halbe Breite der Stangen; Holz von/bis; Kupfer von/bis, Schnur bis
r = np.random.default_rng(5); T, NO, UV = [], [], []
def tri(p, n, u, k):
    p, n, u = np.array(p, float), np.array(n, float), np.array(u, float); f = np.cross(p[1] - p[0], p[2] - p[0]); assert np.linalg.norm(f) > 1e-9, (k, p)
    if f @ n.sum(0) < 0: p, n, u = p[::-1], n[::-1], u[::-1]
    x, y, b, h = BL[k]; assert (u > -.6).all() and (u[:, 0] < b + .6).all() and (u[:, 1] < h + .6).all(), (k, u); T.append(p); NO.append(n / np.linalg.norm(n, axis=1, keepdims=True)); UV.append((np.clip(u, .5, [b - .5, h - .5]) + [x, y]) / BLATT)
def viereck(p, n, u, k):
    """p, n, u: vier Ecken im Umlauf"""
    for i in ((0, 1, 2), (0, 2, 3)): tri([p[j] for j in i], [n[j] for j in i], [u[j] for j in i], k)

def stange(nr, x0, x1, y0, y1, z0, z1, frei, eben):
    """acht Kanten; frei = sichtbare Seiten (0 oben, 1 vorn +Z, 2 unten, 3 hinten), eben = Seiten, die genau auf Mass bleiben (Auflage)"""
    FN = np.array([(0, 1, 0), (0, 0, 1), (0, -1, 0), (0, 0, -1)], float); sicht = bool(set(frei) - {2}); xs = [x0 + .005, r.uniform(-.11, .11), x1 - .005] if sicht else [x0 + .005, x1 - .005]; ringe = []
    for x in xs:
        d = [0 if f in eben else r.uniform(0, .0012) for f in range(4)]; o, v, u, h = y1 - d[0], z1 - d[1], y0 + d[2], z0 + d[3]; c = r.uniform(.0062, .0088, 8)
        ringe.append(np.array([(x, o, h + c[0]), (x, o, v - c[1]), (x, o - c[2], v), (x, u + c[3], v), (x, u, v - c[4]), (x, u, h + c[5]), (x, u + c[6], h), (x, o - c[7], h)]))   # 0-1 oben, 2-3 vorn, 4-5 unten, 6-7 hinten
    karte = "E%d" % (nr % 3); dreh = (nr * 3 + nr // 4) % 4; sp = 1 if nr % 2 else -1; ux = lambda x: ((x + .39) * sp + (0 if sp > 0 else .78)) * R
    for a, b in zip(ringe[:-1], ringe[1:]):
        for s in range(8):
            f = s // 2; i, j = s, (s + 1) % 8; n = [FN[i // 2], FN[j // 2], FN[j // 2], FN[i // 2]]; p = [a[i], a[j], b[j], b[i]]; X = [p[k][0] for k in range(4)]
            if s % 2 == 0 and f not in frei: viereck(p, n, [((q + .39) / .78 * 600, 25 * k) for q, k in zip(X, (0, 1, 1, 0))], "SP"); continue
            v0 = ((f + dreh) % 4) * (FL + FA) + (FA / 2 if s % 2 == 0 else FA / 2 + FL); va, vb = v0, v0 + (FL if s % 2 == 0 else FA)
            viereck(p, n, [(ux(q), w) for q, w in zip(X, (va, vb, vb, va))], karte)
    for g, xe, s in ((ringe[0], x0, -1), (ringe[-1], x1, 1)):                                         # Enden: gebrochene Kante und Stirn
        m = g[:, 1:].mean(0); k = "K%d" % ((nr * 5 + (s > 0) * 3) % 8); w = (nr + (s > 0)) % 4; inn = np.array([(xe - s * r.uniform(0, .0014), *(m + (g[i, 1:] / 2 + g[(i + 1) % 8, 1:] / 2 - m) * r.uniform(.86, .93))) for i in (7, 1, 3, 5)])
        def u(p):
            a = (p[1:] - m) / np.array([y1 - y0, z1 - z0]); a = (a[1], -a[0]); a = {0: a, 1: (-a[1], a[0]), 2: (-a[0], -a[1]), 3: (a[1], -a[0])}[w]; return (np.array(a) * .98 + .5) * EK
        nx = np.array([s, 0, 0.]); vn = [FN[i // 2] * .75 + nx * .65 for i in range(8)]
        for f in range(4): a, b = 2 * f, 2 * f + 1; viereck([g[a], g[b], inn[(f + 1) % 4], inn[f]], [vn[a], vn[b], nx, nx], [u(q) for q in (g[a], g[b], inn[(f + 1) % 4], inn[f])], k)
        for f in range(4): a, b = (2 * f + 1) % 8, (2 * f + 2) % 8; q = inn[(f + 1) % 4]; tri([g[a], g[b], q], [vn[a], vn[b], nx], [u(g[a]), u(g[b]), u(q)], k)
        viereck(list(inn), [nx] * 4, [u(q) for q in inn], k)

nr = 0; H = (LAGE - HOLZ) / 3; ENDEN = r.uniform(0, .012, (3, 5, 2)); ENDEN[2, 1, 0] = ENDEN[1, 4, 1] = 0; ENDEN[0, 0, 1] = 0; ENDEN[1, 0, 0] = 0
for re in range(3):
    for sp in range(5):
        oben = LAGE if re == 2 and sp % 2 == 0 else HOLZ + (re + 1) * H - (.0014 if re == 2 else .0007); z = (sp - 2) * .0540; b = .0257 + (0 if sp in (0, 4) else r.uniform(-.0008, .0003)); z0, z1 = z - b, z + b
        if sp == 0: z0 = -ZA
        if sp == 4: z1 = ZA
        frei = ([0] if re == 2 else []) + ([1] if sp == 4 else []) + ([3] if sp == 0 else []) + ([2] if re == 0 else [])
        stange(nr, -.390 + ENDEN[re, sp, 0], .390 - ENDEN[re, sp, 1], HOLZ + re * H + (.0004 if re == 0 and sp % 2 else 0), oben, z0, z1, frei, {0, 2}); nr += 1

def weg(e):
    """Umlauf der Bindung im Abstand e um das Buendel: (z, y); beginnt vorn unten"""
    k = .0062; u, o = HOLZ - e, LAGE + e; a = ZA + e; return np.array([(ZA - k, u), (a, HOLZ + k), (a, LAGE - k), (ZA - k, o), (-ZA + k, o), (-a, LAGE - k), (-a, HOLZ + k), (-ZA + k, u)])
AN = np.array([(.35, -1), (1, -.35), (1, .35), (.35, 1), (-.35, 1), (-1, .35), (-1, -.35), (-.35, -1)], float)          # Richtung nach aussen je Wegpunkt (z, y)
LN = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.vstack([weg(.004), weg(.004)[:1]]), axis=0), axis=1))]
def P(x, zy): return (x, zy[1], zy[0])
def band(prof, k, vs, phase, seg):
    """prof: Liste (x, e, Normale x, Normale aussen); vs: v je Profilpunkt"""
    W = [weg(e) for _, e, _, _ in prof]
    for i in seg:
        j = (i + 1) % 8
        for a in range(len(prof) - 1):
            p, n, u = [], [], []
            for q, m in ((a, i), (a + 1, i), (a + 1, j), (a, j)): p.append(P(prof[q][0], W[q][m])); d = AN[m] / np.linalg.norm(AN[m]) * prof[q][3]; n.append((prof[q][2], d[1], d[0])); u.append((phase + LN[i if m == i else i + 1] * R, vs[q]))
            if np.linalg.norm(np.cross(np.subtract(p[1], p[0]), np.subtract(p[2], p[0]))) > 1e-9: viereck(p, n, u, k)
def kasten_kante(x, s, e, k):
    W, I = weg(e), weg(-.0005)
    for i in range(8): j = (i + 1) % 8; viereck([P(x, W[i]), P(x, W[j]), P(x, I[j]), P(x, I[i])], [(s, 0, 0)] * 4, [(LN[i] * R, 1), (LN[i + 1] * R, 1), (LN[i + 1] * R, 3.5), (LN[i] * R, 3.5)], k)
def knoten(cx):
    """rundlicher Knoten vorn unten, darunter das ausgefranste Ende"""
    c = np.array([cx - .002, .054, .1455]); ra = np.array([.0175, .0145, .0135]); m = 6; Rn = []
    for t in (.62, .0, -.62): Rn.append([np.array([np.cos(w) * np.sqrt(1 - t * t), t, np.sin(w) * np.sqrt(1 - t * t)]) for w in np.linspace(0, 2 * np.pi, m + 1)[:-1] + .3 * (t == 0)])
    pol = [np.array([0, .98, 0.]), np.array([0, -.98, 0.])]; u = lambda q: (42 + q[0] * 37, 36 - q[1] * 32); s = lambda q: c + q * ra; f = []
    for i in range(m): j = (i + 1) % m; f += [(pol[0], Rn[0][i], Rn[0][j]), (pol[1], Rn[2][i], Rn[2][j])]; [f.extend([(Rn[a][i], Rn[a][j], Rn[a + 1][j]), (Rn[a][i], Rn[a + 1][j], Rn[a + 1][i])]) for a in (0, 1)]
    for t in f:
        if np.mean([q[2] for q in t]) > -.62: tri([s(q) for q in t], [q / ra for q in t], [u(q) for q in t], "KN")
    ri = [np.array([(cx - .004 + dx + a * b, y, .1485 + dz + g * .0042) for a, g in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for y, b, dx, dz in ((.045, .0050, 0, 0), (.030, .0055, -.003, .002), (.0165, .0080, -.006, .003))]
    for g in range(2):
        for i in range(1, 4): j = (i + 1) % 4; a, b = ri[g], ri[g + 1]; q = [a[i], a[j], b[j], b[i]]; w = (a.mean(0) + b.mean(0)) / 2; n = [np.array(p) - w for p in q]; n = [np.array([v[0], 0, v[2]]) for v in n]; viereck(q, n, [(1 + g * 28, 1 + 12 * i), (1 + g * 28, 1 + 12 * (i - 1)), (29 + g * 28, 1 + 12 * (i - 1)), (29 + g * 28, 1 + 12 * i)], "ST")
    viereck(list(ri[2]), [(0, -1, 0)] * 4, [(50, 2), (50, 20), (58, 20), (58, 2)], "ST")
def schnur(xa, ph):
    b = (BX[2] - BX[1]) / 3
    for i in range(3): x = xa + i * b; band([(x + .0003, .0010, -1, .45), (x + b / 2, .0090, 0, 1), (x + b - .0003, .0010, 1, .45)], "SE", (50 / 3 * i + .8, 50 / 3 * i + 8.33, 50 / 3 * i + 15.9), ph, (0, 1, 2, 3, 4) if 0 else (0, 1, 2, 3, 4))
    band([(xa, .0088, 0, 1), (xa + 3 * b, .0088, 0, 1)], "SE", (1, 49), ph, (5, 6, 7))
def holz(x0, x1, k):
    z = .1395; f = .004; pr = [(x0, HOLZ - f), (x0 + f, HOLZ), (x1 - f, HOLZ), (x1, HOLZ - f), (x1, f), (x1 - f, 0), (x0 + f, 0), (x0, f)]; NN = [(-1, 0), (0, 1), (0, 1), (1, 0), (1, 0), (0, -1), (0, -1), (-1, 0)]; L = np.r_[0, np.cumsum([np.hypot(*np.subtract(pr[i], pr[(i + 1) % 8])) for i in range(8)])]
    for i in range(8): j = (i + 1) % 8; a, b = pr[i], pr[j]; viereck([(*a, -z), (*b, -z), (*b, z), (*a, z)], [(*NN[i], 0), (*NN[j], 0), (*NN[j], 0), (*NN[i], 0)], [(4, 4 + L[i] * R), (4, 4 + L[i + 1] * R), (4 + 2 * z * R, 4 + L[i + 1] * R), (4 + 2 * z * R, 4 + L[i] * R)], "H%d" % k)
    for s in (-1, 1):
        u = lambda q: (1 + (q[0] - x0 if s > 0 else x1 - q[0]) * R, 1 + (HOLZ - q[1]) * R)
        for i in range(1, 7): tri([(*pr[0], s * z), (*pr[i], s * z), (*pr[i + 1], s * z)], [(0, 0, s)] * 3, [u(pr[0]), u(pr[i]), u(pr[i + 1])], "HE%d" % ((k + (s > 0)) % 2))
if __name__ == "__main__":
    zahl = {}
    def z(n, a=[0]): zahl[n] = len(T) - a[0]; a[0] = len(T)
    z("Stangen"); b = BX[1] - BX[0]
    for xa in (-(BX[2]), BX[0]):                                                     # Kupfer links, Schnur rechts daneben, wie in der Vorlage
        band([(xa, .0022, -.25, 1), (xa + b, .0022, .25, 1)], "CU", (1, 27), 0, range(8)); kasten_kante(xa, -1, .0022, "CU"); kasten_kante(xa + b, 1, .0022, "CU"); z("Kupfer")
        schnur(xa + b, 0); z("Schnur"); knoten(xa + b + (BX[2] - BX[1]) / 2 - .002); z("Knoten")
    holz(-HX[1], -HX[0], 0); holz(HX[0], HX[1], 1); z("Hoelzer"); E = np.array(T).reshape(-1, 3); print("Dreiecke", len(T), zahl, "Kasten", E.min(0).round(4), E.max(0).round(4))
    for a in "ab": np.savez("%s/eisenbuendel_%s_fertig.npz" % (sys.argv[1], a), ecken=E, dreiecke=np.arange(len(E)).reshape(-1, 3), normalen=np.array(NO), uv=np.array(UV))
