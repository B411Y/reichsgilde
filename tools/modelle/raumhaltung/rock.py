"""Rock der sitzenden Frau: je Bahn eine Ziellinie (x, y, z über die Länge) um Schoß, Knie und Bankkante, daran die vier Knoten je Bahn angepasst."""
from haltung import *
SITZFALTEN = .35                                    # wie KleiderTraeger im Sitzen (Falten .35, Kniekeil 0)


def glatt(P, n=400, r=.035):
    """Linienzug weich gerundet und nach Bogenlänge gleichmäßig verteilt."""
    P = np.asarray(P, float); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; t = np.linspace(0, l[-1], n)
    Q = np.stack([np.interp(t, l, P[:, c]) for c in range(3)], 1); h = max(1, int(r / l[-1] * n))
    R = np.concatenate([2 * Q[0] - Q[h:0:-1], Q, 2 * Q[-1] - Q[-2:-h - 2:-1]]); k = np.hanning(2 * h + 3)[1:-1]; k /= k.sum()
    Q = np.stack([np.convolve(R[:, c], k, 'valid') for c in range(3)], 1); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]
    return np.stack([np.interp(np.linspace(0, l[-1], n), l, Q[:, c]) for c in range(3)], 1), l[-1]


def bahnlinie(b, ort, D, ts):
    """Mittellinie der Bahn b in Ruhe durch die vier Knoten gezogen (gleiche Mischung wie das Netz)."""
    aus = []
    for t in ts:
        g = min(2, int(t * 3)); h = t * 3 - g; v = RUHE[b, g] * (1 - h) + RUHE[b, g + 1] * h
        aus.append((1 - h) * (D[g] @ (v - RUHE[b, g]) + ort[g]) + h * (D[g + 1] @ (v - RUHE[b, g + 1]) + ort[g + 1]))
    return np.array(aus)


KANTE_WEIT = .225                                  # tiefster Sitz im Spiel (Vorderkante ab Hüfte), der Rock hängt immer davor
BANKLUFT = .012                                     # Mittellinie über der Sitzfläche, die Falten nehmen davon bis 7 mm
KANTENLUFT = .018                                   # Mittellinie vor der Bankkante


AUFRECHT = .07                                      # Zug des Saumknotens zur Senkrechten: der Stoff hängt unten gerade, sonst wird der Saum hinten zackig


def anpassen(b, ziel, ort0, n0, hz, rolle=True):
    """Knoten 1..3 (Ort, Kippung um x, Rollen um z) an die Ziellinie; Knoten 0 bleibt am Bund. Eintauchen in die Bank kostet zehnfach."""
    ts = np.linspace(0, 1, 37); Q = ziel[np.linspace(0, len(ziel) - 1, 37).astype(int)]
    def lage(x):
        k = np.r_[n0, x[9:12]]; r = np.r_[0, x[12:15]] if rolle else np.zeros(4)
        return np.vstack([ort0, x[:9].reshape(3, 3)]), [um(V, r[g]) @ um(X, k[g]) for g in range(4)], k, r
    def rest(x):
        o, D, k, r = lage(x); L = bahnlinie(b, o, D, ts); e = np.minimum(SITZ + BANKLUFT - L[:, 1], hz + KANTE_WEIT + KANTENLUFT - L[:, 2])
        return np.r_[(L - Q).ravel(), 10 * np.maximum(0, e), .012 * np.diff(k[:3]), AUFRECHT * k[3], AUFRECHT * r[3], .02 * np.diff(r)]
    x = np.r_[Q[[12, 24, 36]].ravel(), -1., -.7, 0, [0] * 3 * rolle]; la = 1e-4
    for _ in range(120):
        r = rest(x); J = np.stack([(rest(x + 1e-6 * e) - r) / 1e-6 for e in np.eye(len(x))], 1)
        y = x - np.linalg.solve(J.T @ J + la * np.eye(len(x)), J.T @ r)
        if (rest(y) ** 2).sum() < (r ** 2).sum(): x = y; la *= .5
        else: la *= 4
    o, D, k, r = lage(x); return o, np.array(D), np.degrees(k), np.degrees(r), np.linalg.norm(bahnlinie(b, o, D, ts) - Q, axis=1).max()


def sitzrock(p, L, bundtief=.018, rolle=True):
    """L: je Bahn 0..4 Stützpunkte (x, y, z), z ab der Hüfte, ab dem Bund. Ergebnis: Orte 8x4x3 und Drehungen 8x4x3x3."""
    d = p.G['spine_01'] @ ZR['spine_01'].T; n0 = np.arctan2(d[2, 1], d[1, 1])
    hz = p.O['thigh_l'][2]; ort = np.zeros((8, 4, 3)); dr = np.zeros((8, 4, 3, 3)); info = []; S_ = np.diag([-1., 1, 1])
    for b in range(5):
        o0 = p.O['spine_01'] + um(X, n0) @ (RUHE[b, 0] - ZO['spine_01'] - [0, bundtief, 0]); o0[0] = 0 if b in (0, 4) else o0[0]
        Q, l = glatt(np.vstack([o0, np.asarray(L[b], float) + [0, 0, hz]])); o, D, k, r, f = anpassen(b, Q, o0, n0, hz, rolle and b in (1, 2, 3))
        ort[b], dr[b] = o, D; info.append(f'Bahn {b}: Laenge {l:.2f}, Rest {f * 1000:.0f} mm, Kippung {k.round()}, Rolle {r.round()}')
        if b in (1, 2, 3): ort[8 - b], dr[8 - b] = o * [-1, 1, 1], S_ @ D @ S_
    return ort, dr, info


LINIEN = {0: [(0, .690, .150), (0, .655, .235), (0, .628, .335), (0, .585, .425), (0, .50, .470), (0, .30, .490), (0, .105, .515)],
          1: [(.115, .700, .125), (.120, .685, .200), (.118, .645, .310), (.115, .598, .405), (.115, .51, .458), (.130, .30, .470), (.150, .105, .490)],
          2: [(.166, .69, -.028), (.2, .6, 0.), (.214, .525, .06), (.215, .492, .18), (.205, .47, .3), (.2, .39, .352), (.215, .25, .36), (.235, .11, .365)],
          # 3 und 4: hinten rund mit breitem Fuß, damit der Rock auf der Bank liegt und nicht wie ein Apfel auf einem Punkt steht
          3: [(.118, .61, -.127), (.136, .555, -.137), (.145, .51, -.128), (.167, .472, -.094), (.167, .455, -.02), (.177, .456, .11), (.169, .465, .208), (.171, .44, .262), (.165, .3, .276), (.165, .13, .289)],
          4: [(0, .61, -.16), (0, .555, -.18), (0, .505, -.172), (0, .466, -.128), (0, .452, -.04), (0, .455, .11), (0, .464, .208), (0, .44, .262), (0, .3, .276), (0, .13, .289)]}


def abstand(P, v, f):
    """Vorzeichenbehafteter Abstand der Punkte zur Fläche (+ außen), nächstes Dreieck über dessen Mitte und Ecken genähert, dann genau."""
    a, b, c = (v[f[:, i]] for i in range(3)); n = np.cross(b - a, c - a); fl = np.linalg.norm(n, axis=1); g = fl > 1e-10; a, b, c, n = a[g], b[g], c[g], n[g] / fl[g, None]
    aus = np.zeros(len(P))
    for i, q in enumerate(P):
        d = ((q - (a + b + c) / 3) ** 2).sum(1); k = np.argpartition(d, min(40, len(d) - 1))[:40]; best = (9e9, 0)
        A, B, C, N = a[k], b[k], c[k], n[k]; ab, ac, aq = B - A, C - A, q - A
        d00, d01, d11 = (ab * ab).sum(1), (ab * ac).sum(1), (ac * ac).sum(1); d20, d21 = (aq * ab).sum(1), (aq * ac).sum(1); de = d00 * d11 - d01 ** 2
        s, t = (d11 * d20 - d01 * d21) / de, (d00 * d21 - d01 * d20) / de; inn = (s >= 0) & (t >= 0) & (s + t <= 1)
        cand = [np.where(inn[:, None], A + s[:, None] * ab + t[:, None] * ac, 1e3)]
        for u, w in ((A, B), (B, C), (C, A)): e = w - u; h = np.clip(((q - u) * e).sum(1) / (e * e).sum(1), 0, 1); cand.append(u + h[:, None] * e)
        cand = np.concatenate(cand); NN = np.tile(N, (4, 1)); dd = np.linalg.norm(q - cand, axis=1); m = dd.min(); w = dd < m + 1e-6
        aus[i] = m * np.sign(((q - cand[w]) * NN[w]).sum())
    return aus
