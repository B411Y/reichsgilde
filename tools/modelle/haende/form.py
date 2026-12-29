"""Gestalt der neuen Grundhand (linke Hand, Mann, 190 x 90 mm): Maße, Gelenkpunkte und Körperform.

Achsen: x = zur Daumenseite, y = zu den Fingern, z = zum Handrücken; Millimeter; Nullpunkt Mitte der Handgelenkfalte.
Die Form ist eine Rechenform (Abstandsfeld): Jeder Finger ist ein Rohr mit einer Tabelle aus halber Breite, Rückenhöhe und
Innenhöhe, der Handteller eine weiche Vereinigung aus Mittelhandknochen, Ballen und Schwimmhäuten. netz.py setzt die Punkte des
Spielnetzes genau auf diese Oberfläche. Kein altes Handnetz und kein fremdes Modell steckt darin.

Maße und Quellen: Bauplan „eine Hand für alle Völker“ vom 28.12.2026, Abschnitte a.1, a.2, b.2 bis b.5, c.2, c.3.
"""

import numpy as np

X, Y, Z = np.eye(3)
FINGER = "ZMRK"  # Zeige, Mittel, Ring, Klein
NAMEN = dict(D="thumb", Z="index", M="middle", R="ring", K="pinky")

GG = dict(Z=(24, 90, 0), M=(0, 92, 0), R=(-22, 86, -2), K=(-42, 78, -6))  # Grundgelenke
GLIED = dict(Z=(41, 24, 18), M=(46, 29, 19), R=(43, 28, 19), K=(34, 20, 17))
DICKE = dict(Z=(22.0, 18.8), M=(22.6, 18.6), R=(21.3, 17.3), K=(18.8, 15.4), D=(22.9, 22.3))  # am Ansatz, am Endgelenk
KUPPE = 4.0
DAUMEN = (46, 31, 23)
DAUMEN_BASIS = np.array([22.0, 18.0, -8.0])
NAGEL = dict(D=(15.2, 14.7), Z=(12.3, 13.0), M=(12.6, 13.4), R=(11.7, 12.4), K=(9.8, 10.5))  # Breite, Länge

ROLLE = dict(Z=-4, M=0, R=4, K=9)  # Drehung der Beugeachse um die Fingerlängsachse
# Bauhaltung (leicht locker): Beugung GG, MG, EG und Spreizung (plus = zur Daumenseite)
BAU = dict(Z=(10, 15, 6, 2.0), M=(12, 17, 7, 0.0), R=(14, 19, 8, -2.0), K=(15, 20, 9, -4.0))
BAU_DAUMEN = (0, 0, 0, 10, 10)  # Beugen, Abspreizen, Mitdrehen, GG, EG
SEITLICH, HANDFLAECHE, NAGELDREHUNG = 28, 12, 68


def rot(a, w):
    a = np.asarray(a, float) / np.linalg.norm(a)
    k = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    w = np.radians(w)
    return np.eye(3) + np.sin(w) * k + (1 - np.cos(w)) * k @ k


def fingerkette(f, w):
    """Gelenkpunkte und Lagen (Spalten: quer, längs, Rücken) eines Fingers; w = GG, MG, EG, Spreizung, Mitdrehen in Grad.

    Mitdrehen: Das Grundgelenk dreht sich beim Beugen leicht um die Fingerlängsachse mit, dadurch legen sich die Finger in Faust
    und Griff aneinander (plus = Beugung schwenkt zur Daumenseite).
    """
    sp = w[3] if len(w) > 3 else 0
    r = rot(Z, -sp) @ rot(Y, -ROLLE[f] - (w[4] if len(w) > 4 else 0))
    p = np.array(GG[f], float)
    ps, rs = [p], []
    for l, b in zip(GLIED[f], w):
        r = r @ rot(X, -b)
        p = p + r @ np.array([0, l, 0])
        ps.append(p)
        rs.append(r)
    return ps, rs


def _daumenruhe():
    d = np.array([np.tan(np.radians(SEITLICH)), 1, -np.tan(np.radians(HANDFLAECHE))])
    d /= np.linalg.norm(d)
    n = Z - d * d[2]
    n = rot(d, NAGELDREHUNG) @ (n / np.linalg.norm(n))
    return np.column_stack([np.cross(d, n), d, n])


DAUMENRUHE = _daumenruhe()


def daumenkette(w):
    """w = Beugen, Abspreizen, Mitdrehen (plus = einwärts), GG, EG, wahlweise GG seitlich."""
    b, a, t, gg, eg = w[:5]
    seit = w[5] if len(w) > 5 else 0
    r0 = DAUMENRUHE
    r = rot(r0[:, 2], -a) @ rot(r0[:, 0], -b) @ r0  # Abspreizen: vom Handteller weg
    r = r @ rot(Y, t)
    p = DAUMEN_BASIS.copy()
    ps, rs = [p], []
    for l, w1, q in ((DAUMEN[0], 0, 0), (DAUMEN[1], gg, seit), (DAUMEN[2], eg, 0)):
        r = r @ rot(Z, q) @ rot(X, -w1)
        p = p + r @ np.array([0, l, 0])
        ps.append(p)
        rs.append(r)
    return ps, rs


def kette(f, w):
    return daumenkette(w) if f == "D" else fingerkette(f, w)


# ---------------------------------------------------------------------------------------------------------------- Rohr
def _kurve(xs, ys, x):
    """Weiche Kurve durch Stützstellen (monoton je Abschnitt, kein Überschwingen)."""
    xs, ys = np.asarray(xs, float), np.asarray(ys, float)
    h = np.diff(xs)
    s = np.diff(ys, axis=0) / h[:, None]
    m = np.zeros_like(ys)
    m[0], m[-1] = s[0], s[-1]
    p = s[:-1] * s[1:]
    m[1:-1] = np.where(p > 0, 2 * p / np.where(np.abs(s[:-1] + s[1:]) > 1e-9, s[:-1] + s[1:], 1), 0)
    x = np.clip(np.asarray(x, float), xs[0], xs[-1])
    i = np.clip(np.searchsorted(xs, x, side="right") - 1, 0, len(xs) - 2)
    t = ((x - xs[i]) / h[i])[..., None]
    hh = h[i][..., None]
    return ((1 + 2 * t) * (1 - t) ** 2 * ys[i] + t * (1 - t) ** 2 * hh * m[i]
            + t * t * (3 - 2 * t) * ys[i + 1] + t * t * (t - 1) * hh * m[i + 1])


class Rohr:
    """Finger oder Daumen als Rohr. Tabelle: Ort u ab dem ersten Gelenk, volle Breite, Höhe zum Rücken, Höhe zur Innenseite."""

    def __init__(self, f):
        self.f = f
        a, b = DICKE[f]
        if f == "D":
            m, p, e = DAUMEN
            self.glieder = DAUMEN
            q = m + p
            zeilen = [(-20, 10, 4, 5), (-6, 20, 8, 10), (0, 23, 10, 13), (.35 * m, 23, 11, 14), (.7 * m, 21.5, 10.5, 13),
                      (m, 22.3, 11.2, 11.6), (m + .5 * p, 18.4, 8.2, 10.6), (q - 2, 22.2, 9.4, 9.6), (q + 1, 22.3, 9.0, 9.4),
                      (q + 7, 21.2, 7.4, 10.0), (q + 13, 22.0, 6.8, 11.0), (q + 18, 20.6, 6.0, 9.9)]
            self.tief = -2.6
        else:
            a *= 1.025 if f == "Z" else 1  # das Achteck des Netzes ist etwas dünner als das Rohr
            p, g, e = GLIED[f]
            self.glieder = GLIED[f]
            q = p + g
            zeilen = [(-30, .3 * a, .10 * a, .16 * a), (-9, .82 * a, .42 * a, .52 * a), (0, .93 * a, .51 * a, .60 * a), (12, .965 * a, .485 * a, .56 * a),
                      (.60 * p, .855 * a, .395 * a, .525 * a), (p - 1, .945 * a, .480 * a, .455 * a),
                      (p + 2, .94 * a, .472 * a, .455 * a),
                      (p + .52 * g, .925 * b, .400 * b, .565 * b), (q - 1, .995 * b, .425 * b, .43 * b),
                      (q + 1, .985 * b, .415 * b, .43 * b), (q + 6.5, .945 * b, .36 * b, .475 * b),
                      (q + 11, .965 * b, .33 * b, .515 * b), (q + 15, .92 * b, .29 * b, .455 * b)]
            self.tief = -.1 * b
        self.laenge = sum(self.glieder) + KUPPE
        zeilen = [z for z in zeilen if z[0] < self.laenge - 8]
        self.u = [z[0] for z in zeilen]
        self.t = [(z[1] / 2, z[2], z[3]) for z in zeilen]
        self.uk = self.u[-1]
        self.fuge = np.cumsum(self.glieder)

    def profil(self, u):
        u = np.asarray(u, float)
        w = _kurve(self.u, self.t, u)
        s = np.clip((u - self.uk) / (self.laenge - self.uk), 0, 1)
        k = np.maximum((1 - s ** 2) ** .5, 1e-3)
        return w * k[..., None], self.tief * (1 - k)

    def setze(self, w):
        self.ps, self.rs = kette(self.f, w)
        return self

    def achse(self, u):
        """Punkt und Lage auf der Knochenachse; an den Gelenken weich über 4 mm gemittelt."""
        i = int(np.searchsorted(self.fuge[:2], u, side="right"))
        start = 0 if i == 0 else self.fuge[i - 1]
        p = self.ps[i] + self.rs[i] @ np.array([0, u - start, 0])
        r = self.rs[i].copy()
        for j in (0, 1):
            d = u - self.fuge[j]
            if abs(d) < 4:
                t = .5 + d / 8
                r = self.rs[j] * (1 - t) + self.rs[j + 1] * t
                y = r[:, 1] / np.linalg.norm(r[:, 1])
                x = r[:, 0] - y * (y @ r[:, 0])
                x /= np.linalg.norm(x)
                r = np.column_stack([x, y, np.cross(x, y)])
        return p, r

    @staticmethod
    def _rho(x, z, prof):
        w, d, p = prof[..., 0], prof[..., 1], prof[..., 2]
        h = np.where(z > 0, d, p)
        n = np.where(z > 0, 2.35, 2.1)
        return (np.abs(x / w) ** n + np.abs(z / h) ** n) ** (1 / n)

    def punkt(self, u, phi, u_innen=None):
        """Hautpunkt bei Winkel phi (0 = Rücken, 90 = zur Daumenseite, 180 = innen)."""
        prof, c = self.profil(u)
        s, k = np.sin(np.radians(phi)), np.cos(np.radians(phi))
        r = 1 / self._rho(s, np.array(k), prof)
        p, m = self.achse(u)
        return p + m @ np.array([s * r, 0, k * r + c])

    def feld(self, q):
        """Ungefährer Abstand zur Haut (negativ = innen)."""
        best = np.full(len(q), 1e9)
        for i in range(3):
            l = (q - self.ps[i]) @ self.rs[i]
            start = 0 if i == 0 else self.fuge[i - 1]
            lang = self.glieder[i] + (KUPPE if i == 2 else 0)
            unten = -30 if i == 0 else -2  # 2 mm Überstand schließt den Keil am gebeugten Gelenk
            v = np.clip(l[:, 1], unten, lang + (2 if i < 2 else 0))
            prof, c = self.profil(start + v)
            z = l[:, 2] - c
            rho = np.maximum(self._rho(l[:, 0], z, prof), 1e-6)
            r = np.hypot(l[:, 0], z)
            quer = np.where(r > 1e-6, r * (1 - 1 / rho), -prof[:, 0])
            ueber = l[:, 1] - v
            d = np.where(np.abs(ueber) > 1e-9, np.hypot(np.maximum(quer, 0), ueber), quer)
            best = np.minimum(best, d)
        return best


# ----------------------------------------------------------------------------------------------------------- Handteller
def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25


def smax(a, b, k):
    return -smin(-a, -b, k)


def kapsel(q, a, b, ra, rb, flach=1.0):
    """Kegelige Kapsel; flach < 1 drückt sie in z zusammen."""
    a, b = np.array(a, float), np.array(b, float)
    s = np.array([1, 1, 1 / flach])
    q, a, b = q * s, a * s, b * s
    ab = b - a
    t = np.clip((q - a) @ ab / (ab @ ab), 0, 1)
    d = np.linalg.norm(q - a - t[:, None] * ab, axis=1) - (ra + t * (rb - ra))
    return d * (flach if flach < 1 else 1)


def ei(q, m, r, laengs=(0, 1, 0), oben=(0, 0, 1)):
    y = np.array(laengs, float)
    y /= np.linalg.norm(y)
    x = np.cross(y, oben)
    x /= np.linalg.norm(x)
    l = (q - np.array(m, float)) @ np.column_stack([x, y, np.cross(x, y)])
    r = np.array(r, float)
    k = np.linalg.norm(l / r, axis=1)
    g = np.linalg.norm(l / r ** 2, axis=1)
    return k * (k - 1) / np.maximum(g, 1e-6)


def handteller(q):
    x, y, z = q.T
    # Mittelhand: vier flache Strahlen, im Knöchelbogen
    d = kapsel(q, (8, 14, 0), (24, 86, -2.5), 13, 11.5)
    for a, b, ra, rb in (((3, 14, 1), (0, 88, -2.5), 14, 12), ((-6, 14, 0), (-22, 82, -4.5), 13.5, 11.2),
                         ((-13, 14, -4), (-41, 74, -8), 13, 10.2)):
        d = smin(d, kapsel(q, a, b, ra, rb), 9)
    # Polster unter den Knöcheln
    for a, b, r in (((25, 80, -7), (6, 82, -8), 9), ((6, 82, -8), (-24, 77, -9), 9), ((-24, 77, -9), (-41, 69, -11.5), 8)):
        d = smin(d, kapsel(q, a, b, r, r), 12)
    # Handwurzel und Handgelenk
    eng = 1 - .9 * np.clip((y - 2) / 34, 0, 1) ** 2  # läuft unter dem Handrücken aus
    arm = 1 + .13 * np.clip((1 - y) / 40, 0, 1.2) ** 1.3  # der Unterarm wird zum Ellbogen hin wieder breiter
    gelenk = np.maximum((np.hypot(x / (28.8 * eng * arm), (z + 4) / (18.8 * eng * arm)) - 1) * 20 * eng, y - 34)
    d = smin(d, gelenk, 11)
    # Kleinfingerballen, Daumenballen
    d = smin(d, ei(q, (-28, 36, -17), (17.5, 31, 16.5), (-.20, 1, 0)), 14)
    d = smin(d, ei(q, (26, 38.5, -18.5), (19.5, 31.5, 16.5), (.42, 1, -.06)), 15)
    # Ansatz beider Ballen: Die Hand wird gleich über dem Handgelenk wieder breit (S-Bogen im Umriss)
    d = smin(d, kapsel(q, (20.5, 21, -11), (29, 38, -14), 13.5, 14), 9)
    d = smin(d, kapsel(q, (-20.5, 21, -10), (-28, 38, -12), 12.5, 13), 9)
    # Haut zwischen Daumen und Zeigefinger (Muskel über dem ersten Zwischenraum)
    d = smin(d, kapsel(q, (22, 34, -4), (32, 62, -8), 8, 7), 12)
    d = smin(d, kapsel(q, (27, 66, -8), (41, 56, -14), 6, 6.5), 13)
    # Mulde: Fleisch zwischen den Ballen, damit sie breit und flach bleibt und vor dem Handgelenk ausläuft
    d = smin(d, kapsel(q, (-2, 8, -11), (-3, 48, -10.5), 14, 11, .9), 16)
    # Fleisch unter Mittel- und Ringfinger: In der Faust liegt hier die Mittelfingerkuppe an
    d = smin(d, kapsel(q, (4, 50, -8.5), (3, 66, -9.5), 8.5, 9), 8)
    return d


# Schwimmhäute: weicher Sattel, schräg von hinten oben nach vorn unten
def schwimmhaut(q, f, g):
    a, b = np.array(GG[f], float), np.array(GG[g], float)
    return kapsel(q, a + (-4, 12.5, -4.5), b + (4, 10.5 if g == "K" else 12.5, -4.5), 6.2, 6.2)


KNOECHEL = dict(Z=(24, 88, 6.9, 8.2), M=(0, 90, 7.8, 8.6), R=(-22, 84, 4.9, 8.0), K=(-42, 76, .2, 7.3))


class Hand:
    def __init__(self, bau=BAU, daumen=BAU_DAUMEN):
        self.rohr = {f: Rohr(f).setze(bau[f]) for f in FINGER}
        self.rohr["D"] = Rohr("D").setze(daumen)

    def teller(self, q):
        d = handteller(q)
        for f in FINGER:
            x, y, z, r = KNOECHEL[f]
            d = smin(d, np.linalg.norm(q - np.array([x, y, z]), axis=1) - r, 6)
        for f, g in ("ZM", "MR", "RK"):
            d = smin(d, schwimmhaut(q, f, g), 7)
        return d

    def feld(self, q, nur=None):
        """Ganze Hand; mit nur=<Finger> bleibt der Nachbar weg (für die Seiten zwischen den Fingern)."""
        q = np.atleast_2d(np.asarray(q, float))
        t = self.teller(q)
        d = t
        for f, r in self.rohr.items():
            if nur is None or f in nur:
                d = np.minimum(d, smin(t, r.feld(q), 12 if f == "D" else 6))
        return d

    def strahl(self, von, richtung, nur=None, weit=60, schritt=1.0):
        """Erster Austritt aus der Haut entlang eines Strahls."""
        von = np.asarray(von, float)
        r = np.asarray(richtung, float) / np.linalg.norm(richtung)
        t = np.arange(0, weit, schritt)
        d = self.feld(von + t[:, None] * r, nur)
        if d[0] > 0:
            raise ValueError(f"Strahl beginnt außen: {von} {r} {d[0]:.1f}")
        i = int(np.argmax(d > 0))
        if d[i] <= 0:
            raise ValueError(f"kein Austritt: {von} {r}")
        fein = np.linspace(t[i - 1], t[i], 12)
        d = self.feld(von + fein[:, None] * r, nur)
        i = max(int(np.argmax(d > 0)), 1)
        a = fein[i - 1] + (fein[i] - fein[i - 1]) * -d[i - 1] / max(d[i] - d[i - 1], 1e-9)
        return von + a * r

    def normale(self, q, nur=None):
        q = np.atleast_2d(q)
        h = .6
        g = np.column_stack([self.feld(q + h * e, nur) - self.feld(q - h * e, nur) for e in np.eye(3)])
        return g / np.maximum(np.linalg.norm(g, axis=1), 1e-9)[:, None]
