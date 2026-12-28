# Teilt den Körper des Blasebalgs in feste Teile, Oberbrett und Falten und rechnet zu den Falten die geschlossene Form (28.12.2026).
# Die Punkte im Ruhestand bleiben, wie sie sind: Es werden nur Dreiecke verteilt und Bewegungen dazugerechnet. Maße in Metern im Raum der Schmiede.
import numpy as np

W13 = np.radians(13)
LAENGS = np.array([np.cos(W13), 0, np.sin(W13)])  # Balgachse, von der Düse zum breiten Ende
ACHSE = np.array([-np.sin(W13), 0, np.cos(W13)])  # Drehachse des Oberbretts, quer dazu
SCHARNIER = np.array([-1.714, 1.219, -0.70]) + 0.18 * LAENGS  # Unterseite des Oberbretts am schmalen Ende
HUB = np.radians(-10)  # Oberbrett von offen (Ruhestand) bis geschlossen
# Reihenfolge der Dreiecke im Körper je Stufe: Falten als Gitter (Umfang, Höhe), Naht unten, Naht oben, Unterbrett, Oberbrett mit Nägeln, Düse
AUFBAU = {"": ((54, 18), 216, 216, 352, 938, 284), "_40": ((26, 6), 52, 52, 176, 308, 182), "_15": ((12, 4), 0, 0, 44, 44, 120)}


def drehen(achse, winkel):
    x, y, z = np.asarray(achse) / np.linalg.norm(achse)
    k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + np.sin(winkel) * k + (1 - np.cos(winkel)) * k @ k


def oben(punkte, winkel):
    """Punkte des Oberbretts bei diesem Winkel (0 = Ruhestand, HUB = geschlossen)."""
    return SCHARNIER + (punkte - SCHARNIER) @ drehen(ACHSE, winkel).T


def koerper_teilen(d, endung):
    (n, m), unten, naht, unterbrett, brett, rest = AUFBAU[endung]
    grenzen = np.cumsum([2 * n * m, unten, naht, unterbrett, brett, rest])
    assert grenzen[-1] == len(d), (len(d), grenzen)
    falten, u, o, ub, ob, r = np.split(d, grenzen[:-1])
    if endung == "_15":
        ob = brett_ebnen(ob, falten[..., :3])
    return {"Blasebalg_Koerper": np.concatenate([u, ub, r]), "Blasebalg_Oberbrett": np.concatenate([o, ob]), "Blasebalg_Falten": np.concatenate([falten, geschlossen(falten, n, m)], 2)}


def brett_ebnen(d, falten):
    """In der gröbsten Fernstufe ist die Mitte des Oberbretts eingesunken: auf die Ebene heben, die der Rand (Oberkante der Falten) vorgibt."""
    p = falten.reshape(-1, 3).astype(float)
    weit = p[p[:, 1] > np.percentile(p[:, 1], 95)].mean(0)
    steigung = (weit[1] - SCHARNIER[1]) / ((weit - SCHARNIER) @ LAENGS)
    ueber = d[..., 1] - SCHARNIER[1] - steigung * ((d[..., :3] - SCHARNIER) @ LAENGS)  # Höhe über der Unterseite: 0 oder 2,4 cm
    tief = ueber < -0.01
    assert tief.any() and tief.sum(1).max() == 1
    d = d.copy()
    for i in np.flatnonzero(tief.any(1)):
        d[i, tief[i], 1] += ueber[i, ~tief[i]].mean() - ueber[i, tief[i]]
        n = np.cross(d[i, 1, :3] - d[i, 0, :3], d[i, 2, :3] - d[i, 0, :3])
        d[i, :, 3:6] = n / np.linalg.norm(n)
    print(f"  Oberbrett der Fernstufe 15 geebnet: {tief.sum()} Ecken, bis {-ueber.min() * 1000:.0f} mm")
    return d


def gitter(orte, n, m):
    """Punkte (n + 1, m + 1, 3) aus den Dreiecken; die Nummern des Gitters je Dreiecksecke dazu."""
    paare = np.array([[(0, 0), (1, 0), (1, 1)], [(0, 0), (1, 1), (0, 1)]])[:, ::-1]  # Reihenfolge des Baugitters
    ecken = np.array([[p + (i, j) for p in paare] for i in range(n) for j in range(m)]).reshape(-1, 3, 2)
    for schritt in range(3):  # der Export darf die Ecken im Dreieck weitergedreht haben
        nr = np.roll(ecken, schritt, 1)
        g = np.zeros((n + 1, m + 1, 3))
        g[nr[..., 0], nr[..., 1]] = orte
        if np.abs(g[nr[..., 0], nr[..., 1]] - orte).max() < 1e-5:
            return g, nr
    raise ValueError("Die Falten sind kein Gitter")


def normalen(orte, nr, form):
    """Geglättete Ecknormalen des Gitters."""
    kreuz = np.cross(orte[:, 1] - orte[:, 0], orte[:, 2] - orte[:, 0])
    g = np.zeros(form)
    for i in range(3):
        np.add.at(g, (nr[:, i, 0], nr[:, i, 1]), kreuz)
    g /= np.linalg.norm(g, axis=-1, keepdims=True)
    return g[nr[..., 0], nr[..., 1]]


def laenge(p):
    return np.linalg.norm(np.diff(p, axis=1), axis=2).sum(1)


def geschlossen(d, n, m):
    """Unterschied der geschlossenen Form je Ecke (Ort, Normale): unterer Rand fest, oberer am gedrehten Oberbrett, dazwischen legt sich das Leder tiefer in Falten."""
    orte = d[..., :3].astype(float)
    g, nr = gitter(orte, n, m)
    v = np.linspace(0, 1, m + 1)[None, :, None]
    if g[:, 0, 1].mean() > g[:, -1, 1].mean():
        v = 1 - v
    unten_, oben_ = (g[:, :1], g[:, -1:]) if v[0, 0, 0] == 0 else (g[:, -1:], g[:, :1])
    gerade = unten_ + (oben_ - unten_) * v
    falte = g - gerade
    basis = unten_ + (oben(oben_, HUB) - unten_) * v
    ziel = laenge(g)
    lo, hi = np.ones(n + 1), np.full(n + 1, 2.0)
    for _ in range(40):  # Faltentiefe je Umfangsstelle so, dass das Leder gleich lang bleibt
        k = (lo + hi) / 2
        zu_kurz = laenge(basis + falte * k[:, None, None]) < ziel
        lo, hi = np.where(zu_kurz, k, lo), np.where(zu_kurz, hi, k)
    k = (lo + hi) / 2
    zu = basis + falte * k[:, None, None]
    neu = zu[nr[..., 0], nr[..., 1]]
    nah = d[..., 3:6] + normalen(neu, nr, g.shape) - normalen(orte, nr, g.shape)
    nah /= np.linalg.norm(nah, axis=-1, keepdims=True)
    return np.concatenate([neu - orte, nah - d[..., 3:6]], 2).astype("<f4")
