"""G-1 Schritt 3e: neue Leinenhaube der Halblingin aus vier Netzdateien (OBJ) in das Datenformat game/daten/schnitt_h_w1.json bringen.

python3 g1_haube_umwandeln.py OBJ-ORDNER ALTSCHNITT.json AUSGABE.json      (AUSGABE muss neu sein, es wird nichts überschrieben)
OBJ-ORDNER enthält haube.obj (11 Zeilen zu je 32 Punkten: Pol und 10 Ringe, Zeile 0 ist der Pol), saum.obj (2 Ringe zu 32 Punkten: Saumkante außen und innen),
band1.obj und band2.obj (je 10 Zeilen zu 3 Punkten). Jede Fläche liegt als dünne Doppelschicht vor (je zwei Ecken je Punkt); der Punkt ist ihr Mittel.
Hier steht nur numpy und der Umbau in unser Format, kein Modellierwerkzeug. Aufbau wie bei der Menschenfrau: Muster u = j/32 (Naht doppelt), v = k/10,
je Keil ein eigener Polpunkt, Saumstreifen, zwei Bänder (3 Spalten, 10 Zeilen). Alles am Kopfknochen (Bindung wie im Altschnitt, Gewicht 1).
"""
import json, sys
from pathlib import Path
import numpy as np
KOPFMITTE = np.array((-2.4, 950., -5.))      # nur für die Prüfung der Drehrichtung (Normale nach außen)
ordner, altf, aus = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3])
assert not aus.exists(), aus


def lies(name, zeilen, breite):
    v = np.array([list(map(float, l.split()[1:])) for l in (ordner / name).read_text().splitlines() if l.startswith("v ")])
    return v.reshape(-1, 2, 3).mean(1).reshape(zeilen, breite, 3)


alt = json.loads(altf.read_text(encoding="utf8"))
N = 32
nv = sum(1 for l in (ordner / "haube.obj").read_text().splitlines() if l.startswith("v "))
K = nv // 2 // N - 1
C0 = KOPFMITTE
H, S = lies("haube.obj", K + 1, N), lies("saum.obj", 2, N)
d = {"band1": lies("band1.obj", 10, 3), "band2": lies("band2.obj", 10, 3)}
P, M, F = [], [], []


def add(p, m):
    P.append(p); M.append(m)
    return len(P) - 1


pole = [add(H[0].mean(0), ((j + .5) / N, 0.)) for j in range(N)]   # je Keil ein Polpunkt: die Mustereinheit u läuft nicht quer über den Keil
ring = np.zeros((K + 1, N + 1), int)
for k in range(1, K + 1):
    for j in range(N + 1):
        ring[k, j] = add(H[k, j % N], (j / N, k / K))
tri = []
for j in range(N):
    tri.append([pole[j], ring[1, j], ring[1, j + 1]])
for k in range(1, K):
    for j in range(N):
        a, b, c, e = ring[k, j], ring[k, j + 1], ring[k + 1, j + 1], ring[k + 1, j]
        tri += [[a, e, c], [a, c, b]]
nH = len(tri)
# Saumstreifen: Außenring = Ring K, Innenring um den Umschlag nach innen (Zeile 1 der Saumfläche)
innen = np.zeros(N + 1, int)
for j in range(N + 1):
    innen[j] = add(S[1, j % N], (j / N, 1.0))
auf = np.array([P[ring[K, j]] - P[ring[K - 1, j]] for j in range(N)])
for j in range(N):
    a, b, c, e = ring[K, j], ring[K, j + 1], innen[j + 1], innen[j]
    t1, t2 = [a, e, c], [a, c, b]
    n = np.cross(P[t1[1]] - P[t1[0]], P[t1[2]] - P[t1[0]])
    if n @ auf[j] < 0:
        t1, t2 = [a, c, e], [a, b, c]
    tri += [t1, t2]
nS = len(tri)
teile = {"Haube": nH, "Saum": nS}
for name, key in (("Band-1", "band1"), ("Band1", "band2")):
    B = d[key]
    ids = np.zeros((10, 3), int)
    for i in range(10):
        for c in range(3):
            ids[i, c] = add(B[i, c], (c / 2, i / 9))
    for i in range(9):
        for c in range(2):
            a, b, cc, e = ids[i, c], ids[i, c + 1], ids[i + 1, c + 1], ids[i + 1, c]
            t1, t2 = [a, b, cc], [a, cc, e]
            if np.cross(P[b] - P[a], P[cc] - P[a])[2] > 0:       # Vorderseite nach hinten (-z), weg vom Kopf
                t1, t2 = [a, cc, b], [a, e, cc]
            tri += [t1, t2]
    teile[name] = len(tri)
P, M, tri = np.array(P), np.array(M), np.array(tri)
# Drehsinn der Haube: Normale nach außen (vom Kopfmittelpunkt weg)
fn = np.cross(P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]])
mitte = P[tri].mean(1)
ausw = ((mitte - C0) * fn).sum(1)
assert (ausw[:nH] > 0).all(), int((ausw[:nH] <= 0).sum())
# Glatte Normalen; die Naht (u=0 und u=1) und gleiche Orte teilen sich ihre Normale
_, grp = np.unique(P.round(2), axis=0, return_inverse=True)
grp = grp.ravel()
acc = np.zeros((grp.max() + 1, 3))
for k in range(3):
    np.add.at(acc, grp[tri[:, k]], fn)
nr = acc / np.maximum(np.linalg.norm(acc, axis=1, keepdims=True), 1e-9)
nr = nr[grp]
neu = dict(alt)
neu["Punkte"] = P.round(3).tolist()
neu["Normalen"] = nr.round(6).tolist()
neu["Muster"] = np.round(M, 5).tolist()
neu["Bindung"] = [[alt["Bindung"][0][0], 0, 0, 0]] * len(P)
neu["Gewicht"] = [[1.0, 0.0, 0.0, 0.0]] * len(P)
neu["Dreiecke"] = tri.tolist()
neu["Kette"] = []
neu["Teile"] = teile
aus.open("x", encoding="utf8", newline="\n").write(json.dumps(neu, separators=(",", ":")))
print("Schnitt", aus.name, len(P), "Punkte", len(tri), "Dreiecke", teile, "alt 700 -> Grenze 770")
