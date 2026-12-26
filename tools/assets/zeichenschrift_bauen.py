#!/usr/bin/env python3
"""Baut die Ausweichschrift für Zeichen, die den Spielschriften fehlen (game/assets/oberflaeche/schriften/ReichsgildeZeichen.ttf).

Alegreya und Germania One haben „⚠“, „✗“, „✔“ und ein paar weitere Zeichen nicht; ohne passende Systemschrift zeigt Godot dort leere
Kästchen. Alle Umrisse sind hier selbst gezeichnet (keine fremde Schrift), das Skript braucht nur Python 3.

    python3 tools/assets/zeichenschrift_bauen.py          # Schrift neu schreiben (gleiche Eingabe, gleiche Bytes)

Neues Zeichen: unten eine Zeichnung in ZEICHEN ergänzen, Skript laufen lassen. Ob eines fehlt, sagt der Test ZeichenschriftTests.
Eingehängt wird die Schrift in game/scripts/Schriften.cs.

Maße: 1000 Einheiten je Geviert, Grundlinie 0, Großbuchstaben der Textschrift 637 hoch. Ober- und Unterlänge der Schrift sind absichtlich
kleiner als bei beiden Spielschriften: Godot nimmt für die Zeilenhöhe das Größte aus Schrift und Ausweichschriften, so ändert sich nichts.
"""
import math
import struct
from pathlib import Path

ZIEL = Path(__file__).resolve().parents[2] / "game/assets/oberflaeche/schriften/ReichsgildeZeichen.ttf"
EINHEITEN, OBERLAENGE, UNTERLAENGE = 1000, 800, 200


# ---------- Zeichenwerkzeug: Jede Kontur ist eine Liste (x, y, auf_der_Kurve). Außen im Uhrzeigersinn, Löcher gegenläufig. ----------

def _richtung(kontur, loch):
    flaeche = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(kontur, kontur[1:] + kontur[:1]))
    return kontur[::-1] if (flaeche > 0) != loch else kontur


def flaeche(*punkte, loch=False):
    return _richtung([(x, y, True) for x, y in punkte], loch)


def ellipse(mx, my, rx, ry, drehung=0, loch=False):
    """Acht quadratische Bögen."""
    c, s = math.cos(math.radians(drehung)), math.sin(math.radians(drehung))
    punkte = []
    for i in range(16):
        w, f = i * math.pi / 8, 1.0 if i % 2 == 0 else 1.0 / math.cos(math.pi / 8)
        x, y = rx * f * math.cos(w), ry * f * math.sin(w)
        punkte.append((mx + x * c - y * s, my + x * s + y * c, i % 2 == 0))
    return _richtung(punkte, loch)


def kreis(mx, my, r, loch=False):
    return ellipse(mx, my, r, r, loch=loch)


def strich(a, b, breite_a, breite_b=None):
    """Gerader Federzug, an den Enden verschieden breit."""
    breite_b = breite_a if breite_b is None else breite_b
    dx, dy = b[0] - a[0], b[1] - a[1]
    laenge = math.hypot(dx, dy)
    nx, ny = -dy / laenge / 2, dx / laenge / 2
    return flaeche((a[0] + nx * breite_a, a[1] + ny * breite_a), (b[0] + nx * breite_b, b[1] + ny * breite_b),
                   (b[0] - nx * breite_b, b[1] - ny * breite_b), (a[0] - nx * breite_a, a[1] - ny * breite_a))


def zug(punkte, breite):
    """Linienzug mit runden Gelenken und Enden."""
    return [strich(a, b, breite) for a, b in zip(punkte, punkte[1:])] + [kreis(x, y, breite / 2) for x, y in punkte]


def spiegeln(konturen, mitte):
    return [_spiegel(k, mitte) for k in konturen]


def _spiegel(kontur, mitte):
    return [(2 * mitte - x, y, auf) for x, y, auf in kontur][::-1]


# ---------- Die Zeichen: (Vorschub, Konturen) ----------

def warnung():
    return 840, [
        flaeche((420, 716), (812, 0), (28, 0)),
        flaeche((420, 572), (148, 76), (692, 76), loch=True),
        flaeche((368, 450), (420, 478), (472, 450), (444, 222), (396, 222)),
        kreis(420, 146, 50),
    ]


def haken():
    return 760, [flaeche((50, 322), (168, 394), (292, 232), (416, 436), (552, 596), (712, 700), (728, 668),
                         (590, 492), (470, 284), (338, 8), (268, 8), (172, 180))]


def balkenkreuz():
    return 680, [strich((118, 610), (566, 34), 150, 70), strich((584, 652), (92, 18), 52, 118)]


def auskunft():
    return 780, [
        kreis(390, 296, 332), kreis(390, 296, 268, loch=True),
        kreis(392, 462, 54),
        flaeche((308, 374), (444, 386), (444, 146), (482, 128), (482, 104), (310, 104), (310, 128), (348, 146), (348, 346), (308, 352)),
    ]


def waagrechte():
    return 500, [flaeche((-6, 340), (506, 340), (506, 288), (-6, 288))]


def note():
    return 560, [
        ellipse(178, 92, 140, 98, drehung=24),
        flaeche((258, 92), (318, 110), (318, 716), (258, 716)),
        flaeche((300, 716), (356, 700), (392, 606), (480, 528), (524, 428), (504, 320), (468, 252), (444, 262),
                (466, 352), (454, 430), (392, 494), (300, 530)),
    ]


def hammer_und_schlaegel():
    return 880, [
        # Stiel von links unten, Hammerkopf rechts oben
        strich((140, 30), (640, 530), 84, 72),
        flaeche((532, 700), (606, 774), (826, 554), (752, 480)),
        # Stiel von rechts unten, Spitzhaue links oben
        strich((740, 30), (240, 530), 84, 72),
        flaeche((50, 332), (84, 470), (164, 590), (282, 678), (420, 718), (440, 682), (338, 634), (254, 560), (178, 458), (90, 340)),
    ]


def schwerter():
    schwert = [
        flaeche((214, 172), (706, 664), (806, 734), (740, 630), (248, 138)),  # Klinge
        strich((132, 280), (356, 56), 62),                                    # Parierstange
        strich((228, 156), (120, 48), 66),                                    # Griff
        kreis(98, 30, 56),                                                    # Knauf
    ]
    return 880, schwert + spiegeln(schwert, 440)


def auslassung():
    return 700, [kreis(x, 58, 58) for x in (116, 350, 584)]


def pfeil_rechts():
    return 720, [flaeche((40, 352), (452, 352), (380, 506), (692, 322), (380, 138), (452, 292), (40, 292))]


def pfeil_links():
    breite, konturen = pfeil_rechts()
    return breite, spiegeln(konturen, breite / 2)


def minus():
    return 560, [flaeche((60, 356), (500, 356), (500, 288), (60, 288))]


def ungefaehr():
    def welle(y):
        return zug([(70, y - 26), (130, y + 24), (196, y + 30), (280, y), (364, y - 30), (430, y - 24), (490, y + 26)], 62)
    return 560, welle(424) + welle(214)


def kleiner_gleich():
    return 580, zug([(490, 604), (90, 418), (490, 232)], 68) + [flaeche((70, 100), (510, 100), (510, 34), (70, 34))]


def groesser_gleich():
    breite, konturen = kleiner_gleich()
    return breite, spiegeln(konturen, breite / 2)


def kreuzzeichen():
    return 480, [
        flaeche((198, 700), (282, 700), (266, 520), (268, 440), (248, -110), (232, -110), (212, 440), (214, 520)),
        flaeche((50, 522), (50, 438), (214, 462), (266, 462), (430, 438), (430, 522), (266, 498), (214, 498)),
    ]


def delta():
    return 680, [flaeche((340, 660), (650, 0), (30, 0)), flaeche((306, 500), (130, 60), (500, 60), loch=True)]


def dreieck(a, b, c):
    return lambda: (700, [flaeche(a, b, c)])


ZEICHEN = {
    "⚠": warnung,
    "✔": haken,
    "✗": balkenkreuz,
    "ⓘ": auskunft,
    "─": waagrechte,
    "♪": note,
    "⚒": hammer_und_schlaegel,
    "⚔": schwerter,
    # Die folgenden hat die Textschrift selbst, die Überschriftschrift (Germania One) aber nicht.
    "…": auslassung,
    "→": pfeil_rechts,
    "←": pfeil_links,
    "−": minus,
    "≈": ungefaehr,
    "≤": kleiner_gleich,
    "≥": groesser_gleich,
    "†": kreuzzeichen,
    "Δ": delta,
    "▲": dreieck((350, 610), (660, 60), (40, 60)),
    "▼": dreieck((40, 576), (660, 576), (350, 26)),
    "▶": dreieck((90, 620), (640, 320), (90, 20)),
    "◀": dreieck((610, 620), (610, 20), (60, 320)),
}


# ---------- TrueType schreiben ----------

def _glyph(konturen):
    if not konturen:
        return b"", (0, 0, 0, 0)
    punkte = [(round(x), round(y), auf) for k in konturen for x, y, auf in k]
    xs, ys = [p[0] for p in punkte], [p[1] for p in punkte]
    kasten = (min(xs), min(ys), max(xs), max(ys))
    enden, n = [], 0
    for k in konturen:
        n += len(k)
        enden.append(n - 1)
    daten = struct.pack(">h4h", len(konturen), *kasten) + struct.pack(f">{len(enden)}H", *enden) + struct.pack(">H", 0)
    daten += bytes(1 if auf else 0 for _, _, auf in punkte)
    for werte in (xs, ys):  # als 16-Bit-Schritte, ohne Kurzformen
        vorher = 0
        for w in werte:
            daten += struct.pack(">h", w - vorher)
            vorher = w
    return daten + b"\0" * (-len(daten) % 4), kasten


def _cmap(codes):
    """Format 4, je Zeichen ein Abschnitt; Glyphe 0 ist das Ersatzzeichen, die Zeichen folgen in der Reihenfolge ihrer Nummern."""
    abschnitte = [(c, c, (i + 1 - c) & 0xFFFF) for i, c in enumerate(codes)] + [(0xFFFF, 0xFFFF, 1)]
    n = len(abschnitte)
    suche = 2 * 2 ** int(math.log2(n))
    t = struct.pack(">7H", 4, 16 + 8 * n, 0, 2 * n, suche, int(math.log2(suche // 2)), 2 * n - suche)
    t += b"".join(struct.pack(">H", a[1]) for a in abschnitte) + b"\0\0"
    t += b"".join(struct.pack(">H", a[0]) for a in abschnitte)
    t += b"".join(struct.pack(">H", a[2]) for a in abschnitte)
    t += b"\0\0" * n
    return struct.pack(">HHHHI", 0, 1, 3, 1, 12) + t


def _namen():
    eintraege = [(0, "Reichsgilde, alle Rechte vorbehalten"), (1, "Reichsgilde Zeichen"), (2, "Regular"),
                 (3, "Reichsgilde Zeichen Regular"), (4, "Reichsgilde Zeichen"), (5, "Version 1.0"), (6, "ReichsgildeZeichen-Regular")]
    kopf, texte = b"", b""
    for nummer, text in eintraege:
        roh = text.encode("utf-16-be")
        kopf += struct.pack(">6H", 3, 1, 0x409, nummer, len(roh), len(texte))
        texte += roh
    return struct.pack(">3H", 0, len(eintraege), 6 + len(kopf)) + kopf + texte


def _pruefsumme(daten):
    daten += b"\0" * (-len(daten) % 4)
    return sum(struct.unpack(f">{len(daten) // 4}I", daten)) & 0xFFFFFFFF


def bauen():
    codes = sorted(ord(z) for z in ZEICHEN)
    ersatz = (500, [flaeche((60, 0), (440, 0), (440, 640), (60, 640)), flaeche((100, 40), (100, 600), (400, 600), (400, 40), loch=True)])
    glyphen = [ersatz] + [ZEICHEN[chr(c)]() for c in codes]
    gebaut = [_glyph(k) for _, k in glyphen]
    glyf = b"".join(d for d, _ in gebaut)
    orte = [0]
    for d, _ in gebaut:
        orte.append(orte[-1] + len(d))
    kaesten = [k for _, k in gebaut]
    xmin, ymin = min(k[0] for k in kaesten), min(k[1] for k in kaesten)
    xmax, ymax = max(k[2] for k in kaesten), max(k[3] for k in kaesten)
    assert ymax <= OBERLAENGE and ymin >= -UNTERLAENGE, "Ein Zeichen ragt über die Ober- oder Unterlänge"
    n, breiteste = len(glyphen), max(b for b, _ in glyphen)
    punkte = max(sum(len(k) for k in ks) for _, ks in glyphen)
    konturen = max(len(ks) for _, ks in glyphen)

    tabellen = {
        "OS/2": struct.pack(">HhHHH11h10s4I4sHHHhhhHH2I2h3H", 4, 600, 500, 5, 0,
                            650, 600, 0, 75, 650, 600, 0, 350, 50, 300, 0, b"\0" * 10, 0, 0, 0, 0, b"RGLD", 0x40,
                            codes[0], codes[-1], OBERLAENGE, -UNTERLAENGE, 0, OBERLAENGE, UNTERLAENGE, 0, 0, 452, 637, 0, 32, 1),
        "cmap": _cmap(codes),
        "glyf": glyf,
        # Zeitstempel fest (0), damit derselbe Stand dieselben Bytes ergibt.
        "head": struct.pack(">IIIIHHqq4hHHhhh", 0x10000, 0x10000, 0, 0x5F0F3CF5, 3, EINHEITEN, 0, 0, xmin, ymin, xmax, ymax, 0, 8, 2, 1, 0),
        "hhea": struct.pack(">I3hH11hH", 0x10000, OBERLAENGE, -UNTERLAENGE, 0, breiteste,
                            xmin, 0, xmax, 1, 0, 0, 0, 0, 0, 0, 0, n),
        "hmtx": b"".join(struct.pack(">Hh", b, k[0]) for (b, _), k in zip(glyphen, kaesten)),
        "loca": struct.pack(f">{len(orte)}I", *orte),
        "maxp": struct.pack(">I14H", 0x10000, n, punkte, konturen, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
        "name": _namen(),
        "post": struct.pack(">IIhhIIIII", 0x30000, 0, -100, 50, 0, 0, 0, 0, 0),
    }

    namen = sorted(tabellen)
    stufe = 2 ** int(math.log2(len(namen)))
    datei = struct.pack(">IHHHH", 0x10000, len(namen), stufe * 16, int(math.log2(stufe)), len(namen) * 16 - stufe * 16)
    ort, rumpf = 12 + 16 * len(namen), b""
    for name in namen:
        d = tabellen[name]
        datei += struct.pack(">4sIII", name.encode(), _pruefsumme(d), ort + len(rumpf), len(d))
        rumpf += d + b"\0" * (-len(d) % 4)
    datei = bytearray(datei + rumpf)
    kopf = ort + sum((len(tabellen[t]) + 3) // 4 * 4 for t in namen if t < "head")
    datei[kopf + 8:kopf + 12] = struct.pack(">I", (0xB1B0AFBA - _pruefsumme(bytes(datei))) & 0xFFFFFFFF)
    return bytes(datei)


if __name__ == "__main__":
    ZIEL.write_bytes(bauen())
    print(f"{ZIEL.name}: {len(ZEICHEN)} Zeichen, {ZIEL.stat().st_size} Bytes")
