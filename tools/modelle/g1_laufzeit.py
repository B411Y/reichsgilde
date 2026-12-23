"""G-1 Schritt 3b: Ausgabe von game/scripts/Kleiderprobe.cs lesen und eine Pose auf die Netze anwenden (nur numpy).

Die Netze, Bindungen und Knochenposen stammen unverändert aus dem C#-Code. Hier steht nur das Standard-Skinning, keine Schnittformel.
Aufruf als Programm:  python g1_laufzeit.py VORHER NACHHER   vergleicht zwei Ausgaben Feld für Feld (Prüfung „Menschen unverändert“).
"""
import json
import sys
from pathlib import Path
import numpy as np


class Probe:
    def __init__(self, stamm):
        stamm = str(stamm)
        self.kopf = json.loads(Path(stamm + ".json").read_text(encoding="utf8"))
        roh = Path(stamm + ".bin").read_bytes()
        self.feld = {}
        for e in self.kopf["felder"]:
            a = np.frombuffer(roh, e["art"], e["bytes"] // np.dtype(e["art"]).itemsize, e["ab"])
            self.feld[e["name"]] = a.reshape(-1, e["breite"]) if e["breite"] > 1 else a
        self.id = self.kopf["id"]
        self.phasen = self.kopf["phasen"]
        self.netze = sorted({n.rsplit("/", 2)[0] for n in self.feld if n.endswith("/v")})

    def flaechen(self, netz):
        i = 0
        while f"{netz}/{i}/v" in self.feld:
            yield i
            i += 1

    @staticmethod
    def _m(t):
        m = np.zeros((len(t), 4, 4))
        m[:, :3, :3] = t[:, :9].reshape(-1, 3, 3)
        m[:, :3, 3] = t[:, 9:]
        m[:, 3, 3] = 1
        return m

    def stellen(self, netz, i, pose):
        """Punkte (mm) und Normalen der Fläche i in der Pose, z. B. ruhelage, gang3, feder7."""
        F, p = self.feld, f"{netz}/{i}/"
        v, n = F[p + "v"].astype(float), F[p + "n"].astype(float)
        v0, n0 = v.copy(), n.copy()
        j = 0
        werte = F.get(pose + "/form")
        while p + f"form{j}" in F:
            if werte is not None and werte[j]:
                rel = F[p + "relativ"][0]
                v = v + werte[j] * (F[p + f"form{j}"] - (0 if rel else v0))
                if len(F[p + f"formn{j}"]):
                    n = n + werte[j] * (F[p + f"formn{j}"] - (0 if rel else n0))
            j += 1
        m = self._m(F[pose + "/pose"])[F[netz + "/skinb"]] @ self._m(F[netz + "/skint"])
        k = len(F[p + "b"]) // len(v)
        b, w = F[p + "b"].reshape(-1, k), F[p + "w"].reshape(-1, k).astype(float)
        mm = (m[b] * w[..., None, None]).sum(1)
        return ((mm[:, :3, :3] @ v[..., None])[..., 0] + mm[:, :3, 3]) * 1000, unit((mm[:, :3, :3] @ n[..., None])[..., 0])

    def index(self, netz, i):
        """Dreiecke mit Drehsinn gegen den Uhrzeiger (Normale nach außen); Godot speichert sie im Uhrzeigersinn."""
        return self.feld[f"{netz}/{i}/f"].reshape(-1, 3)[:, ::-1]


def unit(n):
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def vergleichen(a, b):
    a, b = Probe(a), Probe(b)
    assert a.feld.keys() == b.feld.keys(), sorted(a.feld.keys() ^ b.feld.keys())
    anders, zahlen = [], 0
    for n, x in a.feld.items():
        y = b.feld[n]
        zahlen += x.size
        if x.shape != y.shape or not np.array_equal(x, y):
            anders.append((n, x.shape, y.shape, float(np.abs(x.astype(float) - y).max()) if x.shape == y.shape else None))
    print(f"{a.id} Gang {a.kopf['gang']}: {len(a.feld)} Felder, {zahlen} Zahlen, abweichende Felder: {len(anders)}")
    for x in anders[:20]:
        print("  ", *x)
    return not anders


if __name__ == "__main__":
    sys.exit(0 if vergleichen(sys.argv[1], sys.argv[2]) else 1)
