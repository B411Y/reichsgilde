"""Selbstschnitte: Welche Dreiecke des Handnetzes schneiden sich, obwohl sie keinen Eckpunkt teilen? (nur numpy)

Gezählt wird jedes Paar, bei dem eine Kante des einen Dreiecks durch die Fläche des anderen geht. Dazu die kleinste Dreiecksfläche.
"""

import numpy as np


class Schnitte:
    def __init__(self, f, info):
        self.f = np.array(f)
        self.info = info
        n = len(self.f)
        teilt = np.zeros((n, n), bool)
        punkte = np.zeros((n, self.f.max() + 1), bool)
        punkte[np.arange(n)[:, None], self.f] = True
        for i in range(3):
            teilt |= punkte[:, self.f[:, i]].T
        self.frei = np.triu(~teilt, 1)

    def paare(self, v):
        t = v[self.f]
        lo, hi = t.min(1), t.max(1)
        # der Länge nach sortiert: nur Dreiecke, deren Bereiche sich dort überlappen, werden weiter verglichen
        o = np.argsort(lo[:, 1])
        ende = np.searchsorted(lo[o, 1], hi[o, 1], side="right")
        k = np.arange(len(o))
        z = np.maximum(ende - k - 1, 0)
        i = np.repeat(k, z)
        j = i + 1 + np.arange(len(i)) - np.repeat(np.cumsum(z) - z, z)
        i, j = o[i], o[j]
        i, j = np.minimum(i, j), np.maximum(i, j)
        for a in (0, 2):
            m = (lo[i, a] <= hi[j, a]) & (lo[j, a] <= hi[i, a])
            i, j = i[m], j[m]
        m = self.frei[i, j]
        i, j = i[m], j[m]
        if not len(i):
            return []
        s = np.zeros(len(i), bool)
        for a, b in ((i, j), (j, i)):
            for k in range(3):
                s |= _strecke(t[a][:, k], t[a][:, (k + 1) % 3], t[b])
        return list(zip(i[s].tolist(), j[s].tolist()))

    def flaechen(self, v):
        t = v[self.f]
        return np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) / 2

    def name(self, d):
        """Kurzname eines Dreiecks: Finger und Ringe."""
        k = [self.info[x] for x in self.f[d]]
        return "/".join(sorted({str(x.get("f") or x.get("paar") or "H") for x in k})) + ":" + "+".join(
            sorted({str(x.get("ring") or x.get("teil") or x.get("haut")) + str(x.get("s", "")) for x in k}))

    def teil(self, d):
        """Finger, zu dem ein Dreieck ganz gehört, sonst H (Handteller, Rücken, Schwimmhaut, Falten)."""
        k = [self.info[x] for x in self.f[d]]
        f = {x.get("f") for x in k}
        return f.pop() if len(f) == 1 and all(x.get("ring") and x["ring"] not in ("netz", "gg-") for x in k) else "H"

    def sorten(self, v):
        """Eigene Haut (Falte schlägt durch sich selbst) getrennt von Berührung verschiedener Teile (die misst P9 in mm)."""
        eigen, fremd = [], []
        for a, b in self.paare(v):
            x, y = self.teil(a), self.teil(b)
            (eigen if x == y or "H" in (x, y) and self._nachbar(a, b, x, y) else fremd).append((a, b))
        return eigen, fremd

    def _nachbar(self, a, b, x, y):
        """Hand gegen Fingerglied: Am Ansatz ist es dieselbe Haut, weiter vorn eine Berührung."""
        d, f = (b, y) if x == "H" else (a, x)
        nah = ("netz", "mitte1") if f != "D" else ("gg-", "gg", "gg+", "mitte1")
        return any(self.info[p].get("ring") in nah for p in self.f[d])


def _strecke(p, q, t):
    """Geht die Strecke p-q durch das Dreieck t? (je Zeile)"""
    e1, e2, d = t[:, 1] - t[:, 0], t[:, 2] - t[:, 0], q - p
    h = np.cross(d, e2)
    a = np.einsum("ij,ij->i", e1, h)
    ok = np.abs(a) > 1e-12
    k = 1 / np.where(ok, a, 1)
    s = p - t[:, 0]
    u = k * np.einsum("ij,ij->i", s, h)
    c = np.cross(s, e1)
    w = k * np.einsum("ij,ij->i", d, c)
    l = k * np.einsum("ij,ij->i", e2, c)
    e = 1e-7
    return ok & (u > e) & (w > e) & (u + w < 1 - e) & (l > e) & (l < 1 - e)
