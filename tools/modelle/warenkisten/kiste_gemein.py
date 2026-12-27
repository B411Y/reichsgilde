# kiste_gemein.py - gemeinsame Teile fuer kiste_c.py und kiste_a.py: Bildkarten, Netzbau, Packen, Ausgabe. Nur einlesen.
# Meter, X Ost, Y hoch, Z zur Strasse, Ursprung in der Kistenmitte. Karten BGR 0..1.
import cv2, numpy as np, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from uv import richten, streckung
cv2.setNumThreads(3)
LUM = np.float32([.0722, .7152, .2126])
FELD = (-.12, .12, -.136, -.006)                      # Zeichenfeld vorn und hinten: u0, u1, v0, v1 (u von aussen gesehen nach rechts)


def ent(V, q, w, h):
    M = cv2.getPerspectiveTransform(np.float32(q), np.float32([[0, 0], [w, 0], [w, h], [0, h]]))
    return np.clip(cv2.warpPerspective(V, M, (w, h), flags=cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REPLICATE), 0, 1)


def schnitt(c, stuecke, w=36):
    """Spalten herausnehmen: stuecke = [(von, bis), ...]; an der Naht w Punkte weich ueberblenden. Liefert Karte und Funktion alte Spalte -> neue Spalte"""
    k = c
    for a, b in sorted(stuecke, reverse=True):
        d = b - a; m = np.linspace(0, 1, w, dtype=np.float32)[None, :, None]
        naht = k[:, a - w // 2:a + w // 2] * (1 - m) + k[:, b - w // 2:b + w // 2] * m
        k = np.concatenate([k[:, :a - w // 2], naht, k[:, b + w // 2:]], 1)
    return k, lambda x: x - sum(min(max(x - a, 0), b - a) for a, b in stuecke)


def fuellen(c, maske, erlaubt=None, dymax=None, bh=(34, 84), saat=5, rand=10):
    """Stelle mit Holz aus demselben Brett fuellen: kleine Stuecke (Hoehe, Breite) suchen, die an den Rand passen, und weich aneinandersetzen.
    erlaubt = Quellflaeche (1 = darf benutzt werden), dymax = groesster Versatz quer zur Maserung"""
    c = c.copy(); H, W = c.shape[:2]; offen = cv2.dilate(maske.astype(np.uint8), np.ones((5, 5), np.uint8)); gut = ((offen == 0) & ((np.ones((H, W), np.uint8) if erlaubt is None else erlaubt) > 0)).astype(np.uint8)
    h, w = bh; frei = cv2.erode(cv2.copyMakeBorder(gut, 1, 1, 1, 1, cv2.BORDER_CONSTANT, value=0), np.ones((h, w), np.uint8), anchor=(0, 0), borderType=cv2.BORDER_CONSTANT, borderValue=0)[1:-1, 1:-1][:H - h + 1, :W - w + 1]
    assert frei.any(), "keine Quelle"; r = np.random.default_rng(saat); benutzt = np.zeros(frei.shape, np.float32); offen = offen.copy()
    rampe = np.minimum(np.minimum(np.arange(w), np.arange(w)[::-1])[None, :], np.minimum(np.arange(h), np.arange(h)[::-1])[:, None]).astype(np.float32); rampe = np.clip((rampe + 1) / rand, 0, 1)
    while offen.any():
        d = cv2.distanceTransform(offen, cv2.DIST_L2, 5); ys, xs = np.nonzero((offen > 0) & (d < 1.6)); i = np.argmin(xs + ys * .5); y, x = int(ys[i]), int(xs[i])
        y0, x0 = min(max(y - h // 3, 0), H - h), min(max(x - w // 4, 0), W - w); t = c[y0:y0 + h, x0:x0 + w]; k = (offen[y0:y0 + h, x0:x0 + w] == 0).astype(np.float32)
        f = cv2.matchTemplate(c, t, cv2.TM_SQDIFF, mask=np.repeat(k[..., None], 3, 2)) / max(k.sum(), 1); f = np.where((frei > 0) & np.isfinite(f), f, 9e9) + benutzt
        if dymax is not None: f[np.abs(np.arange(f.shape[0]) - y0) > dymax] = 9e9
        g = np.argsort(f, axis=None)[:3]; qy, qx = np.unravel_index(g[r.integers(3)], f.shape); q = c[qy:qy + h, qx:qx + w].copy()
        cv2.rectangle(benutzt, (int(qx) - 50, int(qy) - 14), (int(qx) + 50, int(qy) + 14), .02, -1)
        m = np.where(k > 0, rampe * 0 + np.clip(1 - (cv2.distanceTransform(k.astype(np.uint8), cv2.DIST_L2, 5)) / rand, 0, 1) * np.minimum(rampe * 1.5, 1), 1.)[..., None]
        c[y0:y0 + h, x0:x0 + w] = t * (1 - m) + q * m; offen[y0:y0 + h, x0:x0 + w] = 0
    return c


def ellipse(c, *es):
    m = np.zeros(c.shape[:2], np.uint8)
    for x, y, rx, ry in es: cv2.ellipse(m, (round(x), round(y)), (round(rx), round(ry)), 0, 0, 360, 1, -1)
    return m


def kasten(c, x0, y0, x1, y1):
    m = np.zeros(c.shape[:2], np.uint8); m[max(y0, 0):y1, max(x0, 0):x1] = 1; return m


def kerben(c, g):
    k = cv2.morphologyEx(c @ LUM, cv2.MORPH_BLACKHAT, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (g, g)))
    return np.clip((k - .08) / .20, 0, 1)


def ton(c, f=1., grau=0., farbe=(.86, .97, 1.08)):
    return np.clip((c * (1 - grau) + (c @ LUM)[..., None] * np.float32(farbe) * grau) * f, 0, 1)


def hell(c, ziel):
    return np.clip(c * ziel / (c @ LUM).mean(), 0, 1)


def fleck(c, cx, cy, rx, ry, st, rb):
    yy, xx = np.mgrid[:c.shape[0], :c.shape[1]].astype(np.float32)
    n = sum(cv2.GaussianBlur(rb.standard_normal(c.shape[:2]).astype(np.float32), (0, 0), q) * q * g for q, g in ((22, 1.), (7, .55), (2, .3)))
    m = np.clip(1.5 * (1 - np.hypot((xx - cx) / rx, (yy - cy) / ry)) + .5 * n, 0, 1)[..., None]
    return c * (1 - st * m) + (c @ LUM)[..., None] * .35 * st * m


def spiegeln(c, x0, x1, w=20):
    """Mittelstueck x0..x1 laengs spiegeln, weich eingesetzt"""
    n = c.copy(); n[:, x0:x1] = c[:, x0:x1][:, ::-1]; x = np.arange(c.shape[1])
    m = np.clip(np.minimum(x - x0, x1 - 1 - x) / w, 0, 1).astype(np.float32)[None, :, None]
    return c * (1 - m) + n * m


def ruhig(c, h, x0, x1, y0, y1):
    """Zeichenfeld beruhigen: Risse und Flecken daempfen, feine Maserung behalten"""
    yy, xx = np.mgrid[:c.shape[0], :c.shape[1]].astype(np.float32)
    d = np.maximum(np.maximum(x0 - xx, xx - x1), np.maximum(y0 - yy, yy - y1)); g = np.clip(1 - d / 45, 0, 1)
    glatt = cv2.GaussianBlur(c, (0, 0), 70); mittel = cv2.GaussianBlur(c, (0, 0), 10); fein = np.maximum(c - mittel, -.07)
    n = glatt + .45 * (mittel - glatt) + fein
    return np.clip(c * (1 - .8 * g[..., None]) + n * .8 * g[..., None], 0, 1), h * (1 - .6 * g)


def kranz(aussen, feld):
    """Dreiecke zwischen dem Umriss einer ebenen Flaeche und dem Rechteck feld darin (beide gegen den Uhrzeigersinn, Anfang links unten); keine neuen Punkte"""
    aussen, feld = [np.array(p, float) for p in aussen], [np.array(p, float) for p in feld]; mitte, halb = sum(feld) / 4, (feld[2] - feld[0]) / 2; no, ni = len(aussen), 4
    def w(p, rund):                                   # Winkel ab der Ecke links unten; das Feld ist dabei ein Quadrat
        a = (np.arctan2(*((p - mitte) / halb)[::-1]) + .75 * np.pi + np.pi / 4) % (2 * np.pi) - np.pi / 4; return a + (2 * np.pi if rund else 0)
    kreuz = lambda a, b, c: (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]); o = i = 0; aus = []
    while o < no or i < ni:
        P, Q = aussen[o % no], feld[i % ni]; A = (P, aussen[(o + 1) % no], Q); I = (P, feld[(i + 1) % ni], Q); gross = i < ni and kreuz(*I) > 1e-9; weiter = o < no and kreuz(*A) > 1e-9
        if weiter and (not gross or w(aussen[(o + 1) % no], o + 1 == no) <= w(feld[(i + 1) % ni], i + 1 == ni)): aus.append(A); o += 1
        else: assert gross, "Feld liegt nicht frei im Umriss"; aus.append(I); i += 1
    flaeche = lambda p: sum(p[k][0] * p[(k + 1) % len(p)][1] - p[(k + 1) % len(p)][0] * p[k][1] for k in range(len(p))) / 2
    assert abs(sum(kreuz(*d) / 2 for d in aus) - flaeche(aussen) + flaeche(feld)) < 1e-9, "Luecke oder Ueberlappung"; return aus


class Netz:
    def __init__(s, R): s.R = R; s.P, s.U, s.N, s.K, s.A, s.F = [], [], [], [], [], []; s.karten = {}; s.dichte = {}

    def karte(s, name, bild, breite, hoehe, tief=None, dichte=1.):
        """Bild auf breite x hoehe (m) bringen; tief = Hoehenkarte (m, negativ = vertieft) in Bildgroesse"""
        w, h = max(round(breite * s.R * dichte), 2), max(round(hoehe * s.R * dichte), 2)
        t = np.zeros(bild.shape[:2], np.float32) if tief is None else tief.astype(np.float32)
        s.karten[name] = np.dstack([np.clip(cv2.resize(bild, (w, h), interpolation=cv2.INTER_AREA), 0, 1), cv2.resize(t, (w, h), interpolation=cv2.INTER_AREA)]); s.dichte[name] = s.R * dichte

    def tri(s, p, uv, k, n=None, achsen=None, feld=None):
        """uv in Metern der Karte (x rechts, y unten)"""
        p = np.array(p, float); f = np.cross(p[1] - p[0], p[2] - p[0]); l = np.linalg.norm(f)
        if l < 1e-9: return
        f /= l; s.P.append(p); s.U.append(np.array(uv, float)); s.N.append(np.repeat(f[None], 3, 0) if n is None else np.array(n, float)); s.K.append(k); s.A.append(achsen); s.F.append(np.zeros((3, 2)) if feld is None else np.array(feld, float))

    def viereck(s, p, uv, k, n=None, achsen=None, feld=None):
        for i in ((0, 1, 2), (0, 2, 3)): s.tri([p[j] for j in i], [uv[j] for j in i], k, None if n is None else [n[j] for j in i], achsen, None if feld is None else [feld[j] for j in i])

    def platte(s, ort, us, vs, dicke, fase, karte, null, waende="ulor", kante="K", stirn="H", feld=False, einsatz=None, ju=None, jv=None, kv=0., oben=None):
        """Brett. ort(u, v, t) -> Punkt (t = 0 Vorderflaeche, negativ nach hinten), u x v zeigt nach aussen; null = (u, v) der linken oberen Kartenecke;
        ju(j, seite) / jv(i, seite): Versatz des Rands nach innen in m; feld: Zeichenfeld FELD, seine Raender stehen in us und vs;
        einsatz: Zeichenfeld (u0, u1, v0, v1) frei in der Vorderflaeche, Raster und Kanten bleiben unberuehrt; waende: welche Seitenwaende (u unten, l, o, r); kv = Zeile in der Kantenkarte"""
        m, n = len(us), len(vs); ju = ju or (lambda j, q: 0.); jv = jv or (lambda i, q: 0.)
        aus = np.zeros((m, n, 2)); inn = np.zeros((m, n, 2))
        for i in range(m):
            for j in range(n):
                u, v = us[i], vs[j]; aus[i, j] = u + (ju(j, 0) if i == 0 else -ju(j, 1) if i == m - 1 else 0), v + (jv(i, 0) if j == 0 else -jv(i, 1) if j == n - 1 else 0)
                inn[i, j] = aus[i, j] + [fase if i == 0 else -fase if i == m - 1 else 0, fase if j == 0 else -fase if j == n - 1 else 0]
        uvk = lambda q: (q[0] - null[0], null[1] - q[1])
        fd = einsatz or FELD; fu = lambda q: ((q[0] - fd[0]) / (fd[1] - fd[0]), (fd[3] - q[1]) / (fd[3] - fd[2]))
        for i in range(0 if einsatz else m - 1):
            for j in range(n - 1):
                q = [inn[i, j], inn[i + 1, j], inn[i + 1, j + 1], inn[i, j + 1]]; f = None
                if feld and all(-1e-6 <= w <= 1 + 1e-6 for x in q for w in fu(x)): f = [fu(x) for x in q]
                s.viereck([ort(*x, 0) for x in q], [uvk(x) for x in q], karte, feld=f)
        ring = [(i, 0, "u") for i in range(m - 1)] + [(m - 1, j, "r") for j in range(n - 1)] + [(i, n - 1, "o") for i in range(m - 1, 0, -1)] + [(0, j, "l") for j in range(n - 1, 0, -1)]
        if einsatz:
            q = [(fd[0], fd[2]), (fd[1], fd[2]), (fd[1], fd[3]), (fd[0], fd[3])]; s.viereck([ort(*x, 0) for x in q], [uvk(x) for x in q], karte, feld=[fu(x) for x in q])
            for d in kranz([inn[i, j] for i, j, _ in ring], q): s.tri([ort(*x, 0) for x in d], [uvk(x) for x in d], karte)
        for a, (i, j, w) in enumerate(ring):
            i2, j2, _ = ring[(a + 1) % len(ring)]; A, B, a_, b_ = aus[i, j], aus[i2, j2], inn[i, j], inn[i2, j2]
            s.viereck([ort(*A, -fase), ort(*B, -fase), ort(*b_, 0), ort(*a_, 0)], [uvk(A), uvk(B), uvk(b_), uvk(a_)], karte)
            if w not in waende: continue
            if w in "uo": x = lambda q, t: (q[0] - null[0], kv + t); k = oben if oben and w == "o" else kante
            else: x = (lambda q, t: (null[1] - q[1], t)) if dicke < .03 else (lambda q, t: (t, null[1] - q[1])); k = stirn
            s.viereck([ort(*A, -dicke), ort(*B, -dicke), ort(*B, -fase), ort(*A, -fase)], [x(A, dicke - fase), x(B, dicke - fase), x(B, 0), x(A, 0)], k)

    def strang(s, pfad, aussen, ra, rq, karte, periode, winkel=(-90, 90), teile=4, deckel=False, anfang=0.):
        """Seil: Mittelpunkte pfad (n, 3), aussen (n, 3) Richtung vom Holz weg, Halbmesser ra nach aussen, rq quer; Karte: x laengs, y ueber den Winkel"""
        pfad, aussen = np.array(pfad, float), np.array(aussen, float); d = np.gradient(pfad, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True)
        aussen = aussen - d * (aussen * d).sum(1, keepdims=True); aussen /= np.linalg.norm(aussen, axis=1, keepdims=True); quer = np.cross(aussen, d)
        w = np.radians(np.linspace(*winkel, teile + 1)); P = pfad[:, None] + aussen[:, None] * np.cos(w)[None, :, None] * ra + quer[:, None] * np.sin(w)[None, :, None] * rq
        N = aussen[:, None] * np.cos(w)[None, :, None] / ra + quer[:, None] * np.sin(w)[None, :, None] / rq; N /= np.linalg.norm(N, axis=-1, keepdims=True)
        L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pfad, axis=0), axis=1))] + anfang; r = (ra + rq) / 2; hoch = r * np.radians(winkel[1] - winkel[0]); kl = s.karten[karte].shape[1] / s.dichte[karte]
        for i in range(len(pfad) - 1):
            x0 = L[i] % periode; x1 = x0 + L[i + 1] - L[i]; assert x1 <= kl + 1e-6, (x1, kl)
            for k in range(teile):
                y0, y1 = k / teile, (k + 1) / teile
                y0, y1 = y0 * hoch, y1 * hoch
                s.viereck([P[i, k], P[i + 1, k], P[i + 1, k + 1], P[i, k + 1]], [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], karte, [N[i, k], N[i + 1, k], N[i + 1, k + 1], N[i, k + 1]])
        if deckel:
            for e, um in ((0, True), (-1, False)):
                q = list(P[e]); q = q if um else q[::-1]
                for k in range(1, len(q) - 1): s.tri([q[0], q[k], q[k + 1]], [(.002, .004), (.008, .004), (.005, .012)], karte)

    def nagel(s, ort, u, v, r, hoch, karte, null):
        """vier Dreiecke, Farbe aus der Karte darunter (der gemalte Nagel liegt genau dort)"""
        e = [(u - r, v - r * .1), (u + r * .1, v - r), (u + r, v + r * .1), (u - r * .1, v + r)]
        for i in range(4):
            q = [(*e[i], 0), (*e[(i + 1) % 4], 0), (u, v, hoch)]; s.tri([ort(*x) for x in q], [(x[0] - null[0], null[1] - x[1]) for x in q], karte)

    def fertig(s, ziel, teil, N=1024, PAD=4, metall=None):
        lage, regale = {}, []
        for n in sorted(s.karten, key=lambda n: (-s.karten[n].shape[0], -s.karten[n].shape[1])):
            h, w = s.karten[n].shape[0] + 2 * PAD, s.karten[n].shape[1] + 2 * PAD
            for r in regale:
                if r[1] >= h and r[2] + w <= N: break
            else: r = [sum(q[1] for q in regale), h, 0]; regale.append(r)
            lage[n] = (r[2] + PAD, r[0] + PAD); r[2] += w
        zeilen = sum(q[1] for q in regale); print("Blatt bis Zeile", zeilen); assert zeilen <= N and all(r[2] <= N for r in regale)
        blatt = np.zeros((N, N, 3), np.float32) + s.karten["F"][..., :3].mean((0, 1)); nb = np.zeros((N, N, 3), np.float32) + np.float32([0, 0, 1])
        for n, k in s.karten.items():
            x, y = lage[n]; q = cv2.copyMakeBorder(k, PAD, PAD, PAD, PAD, cv2.BORDER_REPLICATE); a, b = q.shape[:2]; blatt[y - PAD:y - PAD + a, x - PAD:x - PAD + b] = q[..., :3]
            nb[y - PAD:y - PAD + a, x - PAD:x - PAD + b] = np.dstack([-np.gradient(q[..., 3], axis=1) * s.dichte[n], np.gradient(q[..., 3], axis=0) * s.dichte[n], np.ones((a, b), np.float32)])
        nb /= np.linalg.norm(nb, axis=-1, keepdims=True)
        cv2.imwrite("%s/%s_farbe.png" % (ziel, teil), (np.clip(blatt, 0, 1) * 255 + .5).astype(np.uint8)); cv2.imwrite("%s/%s_normal.png" % (ziel, teil), ((nb[..., ::-1] * .5 + .5) * 255 + .5).astype(np.uint8))
        # Eisen der Naegel: dunkel und blaugrau; Metall 0,7, Rauheit 0,58, sonst Holz 0,9
        ma = np.zeros((N, N), np.float32)
        for k, punkte in (metall or {}).items():
            for x, y, r in punkte: cv2.circle(ma, (round(lage[k][0] + x * s.dichte[k]), round(lage[k][1] + y * s.dichte[k])), max(round(r * s.dichte[k]), 1), 1, -1)
        ma = cv2.resize(ma, (512, 512), interpolation=cv2.INTER_AREA); cv2.imwrite("%s/%s_orm.png" % (ziel, teil), (np.dstack([ma * .7, .9 - .32 * ma, np.ones_like(ma)]) * 255 + .5).astype(np.uint8))
        s.lage, s.N0 = lage, N; s.speichern(ziel, teil); json.dump({k: dict(lage=lage[k], groesse=s.karten[k].shape[1::-1]) for k in lage}, open("%s/%s_blatt.json" % (ziel, teil), "w"))

    def speichern(s, ziel, teil):
        P, NN, K = np.array(s.P), np.array(s.N), np.array(s.K); U = np.zeros((len(P), 3, 2)); aus = 0
        for i, k in enumerate(K):
            h, w = s.karten[k].shape[:2]; q = s.U[i] * s.dichte[k]; aus += int((q < -2).any() or (q > [w + 2, h + 2]).any()); U[i] = np.clip(q, .5, [w - .5, h - .5]) + s.lage[k]
        a, v = streckung(P, U); print(teil, "Dreiecke", len(P), "Kasten", P.reshape(-1, 3).min(0).round(4), P.reshape(-1, 3).max(0).round(4), "ohne UV", int((v > 900).sum()), "ueber Faktor 2: %.2f %%" % (100 * a[v > 2].sum() / a.sum()), "UV ausserhalb der Karte", aus)
        e, t = np.unique(P.reshape(-1, 3).round(6), axis=0, return_inverse=True)
        np.savez("%s/%s_fertig.npz" % (ziel, teil), ecken=e, dreiecke=t.reshape(-1, 3), normalen=NN, uv=U / s.N0, uv2=np.array(s.F))

    def kiste(s, x0, x1, y0, y1, z0, z1, karten, null, feld=False, seiten="FBLROU"):
        """einfacher Quader; karten je Seite, null je Seite = Weltpunkt der linken oberen Kartenecke. Vorderseite mit Zeichenfeld auf Wunsch"""
        S = {"F": (lambda u, v: (u, v, z1), x0, x1, y0, y1), "B": (lambda u, v: (-u, v, z0), -x1, -x0, y0, y1), "L": (lambda u, v: (x0, v, u), z0, z1, y0, y1), "R": (lambda u, v: (x1, v, -u), -z1, -z0, y0, y1), "O": (lambda u, v: (u, y1, -v), x0, x1, -z1, -z0), "U": (lambda u, v: (u, y0, v), x0, x1, z0, z1)}
        for n in seiten:
            f, a, b, c, d = S[n]; us, vs = ([a, FELD[0], FELD[1], b], [c, FELD[2], FELD[3], d]) if feld and n == "F" else ([a, b], [c, d]); m = null[n]
            for i in range(len(us) - 1):
                for j in range(len(vs) - 1):
                    q = [(us[i], vs[j]), (us[i + 1], vs[j]), (us[i + 1], vs[j + 1]), (us[i], vs[j + 1])]
                    s.viereck([f(*x) for x in q], [(x[0] - m[0], m[1] - x[1]) for x in q], karten[n], feld=[(0, 1), (1, 1), (1, 0), (0, 0)] if len(us) > 2 and i == j == 1 else None)


VORN = lambda z: (lambda u, v, t: (u, v, z + t))
HINT = lambda z: (lambda u, v, t: (-u, v, z - t))
LINK = lambda x: (lambda u, v, t: (x - t, v, u))
RECH = lambda x: (lambda u, v, t: (x + t, v, -u))
OBEN = lambda y: (lambda u, v, t: (u, y + t, -v))


def welle(saat, st):
    r = np.random.default_rng(saat); w = r.random((40, 2)) ** 1.5 * st
    return lambda i, q: float(w[i, q])


def seilkarte(V, q, laenge_px):
    """gerades Seilstueck aus dem Bild (vier Ecken: Anfang links oben, laengs), Querlage nach Winkel statt nach Sicht"""
    c = ent(V, q, laenge_px, 60); y = (np.sin(np.radians(np.linspace(-84, 84, 60))) * .5 + .5) * 59
    c = cv2.remap(c, np.tile(np.arange(laenge_px, dtype=np.float32), (60, 1)), np.tile(y.astype(np.float32)[:, None], (1, laenge_px)), cv2.INTER_CUBIC)
    l = c @ LUM; quer = cv2.GaussianBlur(l.mean(1, keepdims=True), (0, 0), 6); return np.clip(c * (.25 + .75 * l.mean() / np.maximum(quer, .05))[..., None], 0, 1)
