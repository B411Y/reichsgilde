"""Gefaltete Hände der Menschenfrau in Räumen: Die rechte Hand liegt ruhig auf der linken, in „Stehen“ und „Sitzen“.

    python3 falten.py <bewegungen aus raumhaltung_frau.py, ohne Fingerspuren> <ziel.glb>        (numpy)

Die Finger beider Hände stehen im Spiel in den Haltungen „Gefaltet“ (links, unten) und „Gefaltet oben“ (rechts, beide in haende.json). Hier
bekommen die Arme je Bild die passende Lage: Die rechte Hand sitzt fest auf der linken (haltungen.json, „gefaltet“), Oberkörper, Schultern und
Beine bleiben, die Ellbogen behalten ihre Richtung. Im Stehen bleibt das kurze Nachgreifen (die obere Hand hebt sich ab), im Sitzen das
Lösen der Hände auf die Schenkel und zurück. Messen mit zweihand.py.
"""

import json
import os
import sys

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.dont_write_bytecode = True

import zweihand as Z

# Versatz der Hände gegen den alten Clip (Meter im Raum des Körpers, y hoch, z vorn): zum Kleid, zur Tischkante, auf den Schoß.
VERSATZ = dict(Stehen=(0, 0, -.013), Sitzen=(0, .015, -.009))
OFFEN = dict(l=(0, .005, 0), r=(0, .004, 0))  # dasselbe, solange die Hände im Sitzen getrennt auf den Schenkeln liegen
BOGEN = .03    # so hoch hebt sich die obere Hand beim Lösen und Auflegen von der unteren
ZURUECK = .013  # so weit bleibt sie dabei hinter der Tischkante
ANTEIL = .5    # so viel der Drehung zwischen altem und neuem Bezug übernimmt die linke Hand


def weich(x):
    x = np.clip(x, 0, 1)
    return x * x * x * (x * (6 * x - 15) + 10)


def drehvektor(m):
    q = Z.quat(m)
    s = np.linalg.norm(q[:3])
    return q[:3] * (2 * np.arctan2(s, q[3]) / s if s > 1e-9 else 2)


def aus_vektor(v):
    w = np.linalg.norm(v)
    return Z.matrix(np.r_[v / w * np.sin(w / 2), np.cos(w / 2)]) if w > 1e-9 else np.eye(3)


def zwischen(a, b, u):
    """Drehung zwischen a (u = 0) und b (u = 1), kürzester Weg."""
    return aus_vektor(drehvektor(b @ a.T) * u) @ a


def rahmen(d, pol):
    d = d / np.linalg.norm(d)
    p = pol - d * (pol @ d)
    p /= np.linalg.norm(p)
    return np.column_stack([d, p, np.cross(d, p)])


def arm(schulter, ellbogen, hand, ziel):
    """Neuer Ellbogen und die Drehungen von Ober- und Unterarm gegen ihre alte Lage; die Richtung des Ellbogens bleibt."""
    a, b = np.linalg.norm(ellbogen - schulter), np.linalg.norm(hand - ellbogen)
    d = ziel - schulter
    weit = min(np.linalg.norm(d), (a + b) * .999)
    pol = ellbogen - schulter
    n = d / np.linalg.norm(d)
    quer = pol - n * (pol @ n)
    quer /= np.linalg.norm(quer)
    x = (a * a - b * b + weit * weit) / (2 * weit)
    neu = schulter + n * x + quer * np.sqrt(max(a * a - x * x, 0))
    ende = schulter + n * weit
    return neu, rahmen(neu - schulter, -quer) @ rahmen(ellbogen - schulter, -quer).T, rahmen(ende - neu, quer) @ rahmen(hand - ellbogen, quer).T


def einheit(m):
    return m[:3, :3] / np.linalg.norm(m[:3, :3], axis=0)


def falten(sk, h, clip, bezug, versatz, offen, bogen=BOGEN):
    """Neue örtliche Drehungen {(Knochen, "rotation"): (Bilder, 4)} für beide Arme."""
    zeit, spur = sk.spuren(clip)
    n = len(zeit)
    zu = {s: np.linalg.inv(sk.ruhe["hand_" + s]) @ h.lage(sk, s) for s in "lr"}
    alt = []
    for b in range(n):
        merk = {}
        alt.append({k: sk.welt(f"{k}", spur, b, merk) for s in "lr" for k in (f"clavicle_{s}", f"upperarm_{s}", f"lowerarm_{s}", f"hand_{s}")})
    lage = {s: np.array([a["hand_" + s] @ zu[s] for a in alt]) for s in "lr"}
    ms = h.wert["massstab"]
    eben = lambda m: np.vstack([np.column_stack([einheit(m), m[:3, 3]]), [0, 0, 0, 1]])
    rel = np.array([np.linalg.inv(eben(l)) @ eben(r) for l, r in zip(lage["l"], lage["r"])])
    zusammen = rel[0]
    weg = np.linalg.norm(rel[:, :3, 3] - zusammen[:3, 3], axis=1)
    if clip == "Sitzen":  # 0 = gefaltet, 1 = getrennt
        los = np.clip(weg / weg.max(), 0, 1)
        los[los < .012] = 0
        hub = np.zeros(n)
    else:
        los = np.zeros(n)
        hub = np.maximum(rel[:, 2, 3] - np.median(rel[:, 2, 3]) - .0025, 0)  # Nachgreifen
    aus = {(f"{k}_{s}", "rotation"): np.empty((n, 4)) for s in "lr" for k in ("upperarm", "lowerarm", "hand")}
    for b in range(n):
        g = {s: eben(lage[s][b]) for s in "lr"}
        u = weich(los[b])
        # Die Hälfte des Unterschieds trägt die linke Hand, damit kein Handgelenk zu weit knickt und die Mitte bleibt.
        soll = g["l"] @ bezug
        dreh = drehvektor(einheit(g["r"]) @ einheit(soll).T) * ANTEIL * (1 - u)
        mitte = lambda m, r: (m + r) / 2
        l = np.eye(4)
        l[:3, :3] = aus_vektor(dreh) @ einheit(g["l"])
        r = l @ bezug
        k = np.array([0, .085 * ms, 0, 1])  # Knöchel, nicht Handgelenke, bleiben in der Mitte
        verschieb = (mitte((g["l"] @ k)[:3], (g["r"] @ k)[:3]) - mitte((l @ k)[:3], (r @ k)[:3]))
        l[:3, 3] = verschieb * 1 + 0
        r = l @ bezug
        r[:3, 3] += l[:3, 2] * hub[b]
        ziel = {}
        for s, m in (("l", l), ("r", r)):
            m = m.copy()
            m[:3, :3] = zwischen(m[:3, :3], einheit(g[s]), u)
            m[:3, 3] = (m[:3, 3] + versatz) * (1 - u) + (g[s][:3, 3] + offen[s]) * u
            if s == "r":
                m[:3, 3] += l[:3, 2] * bogen * np.sin(np.pi * los[b]) ** 2
                m[2, 3] -= ZURUECK * np.sin(np.pi * np.clip((los[b] - .4) / .6, 0, 1)) ** 2  # erst, wenn die Hände frei sind
            m[:3, :3] *= ms
            ziel[s] = m @ np.linalg.inv(zu[s])
        for s in "lr":
            o, e, w = (alt[b][f"{k}_{s}"] for k in ("upperarm", "lowerarm", "hand"))
            _, do, du = arm(o[:3, 3], e[:3, 3], w[:3, 3], ziel[s][:3, 3])
            neu = {"clavicle": einheit(alt[b][f"clavicle_{s}"]), "upperarm": do @ einheit(o), "lowerarm": du @ einheit(e), "hand": einheit(ziel[s])}
            for v, k in (("clavicle", "upperarm"), ("upperarm", "lowerarm"), ("lowerarm", "hand")):
                aus[f"{k}_{s}", "rotation"][b] = Z.quat(neu[v].T @ neu[k])
    for q in aus.values():
        for b in range(1, n):
            q[b] *= 1 if q[b] @ q[b - 1] >= 0 else -1
    return aus


def schreibe(quelle, ziel, neu):
    """Tauscht nur die Zahlen der sechs Armspuren je Clip, Aufbau und Zeiten bleiben."""
    import struct
    roh = bytearray(open(quelle, "rb").read())
    n = struct.unpack_from("<I", roh, 12)[0]
    j = json.loads(roh[20:20 + n])
    for an in j["animations"]:
        for c in an["channels"]:
            k = j["nodes"][c["target"]["node"]]["name"], c["target"]["path"]
            if k in neu[an["name"]]:
                a = j["accessors"][an["samplers"][c["sampler"]]["output"]]
                v = j["bufferViews"][a["bufferView"]]
                ab = 28 + n + v.get("byteOffset", 0) + a.get("byteOffset", 0)
                b = neu[an["name"]][k].astype("<f4").tobytes()
                assert len(b) == a["count"] * 16 and "byteStride" not in v
                roh[ab:ab + len(b)] = b
    open(ziel, "wb").write(roh)


def bezug(h):
    """Rechte Hand im Raum der linken; in der Datei im Maß von hand.glb."""
    d = json.load(open(os.path.join(HIER, "haltungen.json"), encoding="utf-8"))["gefaltet"]
    m = np.eye(4)
    m[:3, :3], m[:3, 3] = Z.matrix(np.array(d["drehung"])), np.array(d["ort"]) * h.wert["massstab"]
    return m


if __name__ == "__main__":
    sk, h = Z.Skelett("m_w1", sys.argv[1]), Z.Haende("m_w1")
    schreibe(sys.argv[1], sys.argv[2], {c: falten(sk, h, c, bezug(h), np.array(VERSATZ[c]), {s: np.array(x) for s, x in OFFEN.items()}) for c in VERSATZ})
