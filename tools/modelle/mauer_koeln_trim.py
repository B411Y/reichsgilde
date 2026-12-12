"""Trim-Sheet der Koelner Stadtmauer und Torburgen (Paket P3a): Albedo, Normal, ORM (2048 x 2048), ganz selbst gemalt.

    blender -b --python tools/modelle/mauer_koeln_trim.py -- [--ziel=<ordner>] [--ohne-kuwahara]

Keine Fremdtextur, keine Bild-KI: Steinverband, Fugen, Kanten, Licht und Verwitterung rechnet das Skript aus festen Startwerten
(numpy, Rauschen im Frequenzraum). Danach wie beim malerischen Realismus der Haeuser (tools/modelle/malerisch, Rezept V1 fuer
harte Stoffe) der anisotrope Kuwahara des Blender-Compositors auf der Farbe (tools/modelle/malerisch/kuwahara_blender.py, eigener
Blender-Lauf im Hintergrund). Farben aus der Palette C (tools/modelle/malerisch/paletten.json: stein_dunkel, stein, stein_hell,
schatten) bzw. aus kirchen_baukasten.py (Tuff, Trachyt, Basalt).

Schreibt game/assets/texturen/mauer/mauer_koeln_ebenen_{albedo,normal,orm}.png: im Spiel ein Texture2DArray mit einer Ebene fuer
building_trim.gdshader (wie die Klappbruecke), in Blender die Vorschau. Albedo sRGB, Normale OpenGL, ORM = R Verdeckung,
G Rauheit, B Metall.

Baender (Anteil der Bildhoehe, v = 0 oben; Meter = so viele Meter deckt UV.x 0..1; 8 m = 256 Bildpunkte je Meter). Jedes Band
kachelt waagerecht UND senkrecht in sich (oben und unten liegt eine halbe Fuge): Die Bauskripte schneiden hohe Flaechen in Streifen
der Bandhoehe (mauer_koeln_uv.py), ohne dass die Schnitte zu sehen sind.
    platten   Abdeckplatten, Wehrgang, Turmplattformen (oben liegende Flaechen; v < 0,25 erkennt der Shader als Dach: Schnee, Regen)
    tuff      Tuffquader der Mauerflaechen (rheinischer Tuff, hell gelblich grau), kleine Quader in Lagen von 0,24 bis 0,38 m
    basalt    Basalt der Sockel: Grau mit Braunstich, grob, etwas Moos in den Fugen; so hell wie die Fachwerk-Sockel der Haeuser (v2)
    trachyt   Drachenfels-Trachyt: Gesimse, Friese, Gewaende, Boegen; groessere, glattere graue Werksteine mit hellen Einsprengseln
    holz      Torfluegel: senkrechte Eichenbohlen (0,25 m) mit Maserung, verwittert
    felder    Farbfelder: loch (Scharten, Oeffnungen), stadtrot, stadtweiss (Wappen), eisen
"""
import os
import subprocess
import sys
import tempfile

import bpy
import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HIER, "neubau"))

from trimsheet import N, Blatt, lade, linear_zu_srgb, srgb_zu_linear    # noqa: E402

WURZEL = os.path.dirname(os.path.dirname(HIER))
ZIEL = os.path.join(WURZEL, "game", "assets", "texturen", "mauer")
BLATT = "mauer_koeln_ebenen"
PX_M = 256                     # Bildpunkte je Meter (Blattbreite 8 m)

# Name -> (v0, v1, Meter je UV.x 0..1). Hoehe des Bandes in Metern = (v1 - v0) * Meter.
# Reihenfolge nach Helligkeit (grobe Mip-Stufen mischen Nachbarn): grau, hell, dunkel, grau, braun, Felder.
MAUER_BAENDER = {
    "platten": (0.00000, 0.25000, 8.0),   # 2,00 m
    "tuff":    (0.25000, 0.62500, 8.0),   # 3,00 m
    "basalt":  (0.62500, 0.81250, 8.0),   # 1,50 m
    "trachyt": (0.81250, 0.90625, 8.0),   # 0,75 m
    "holz":    (0.90625, 0.96875, 8.0),   # 0,50 m
    "felder":  (0.96875, 1.00000, 8.0),   # 0,25 m, vier Felder nebeneinander
}
FELDER = ["loch", "stadtrot", "stadtweiss", "eisen"]
FELD_FARBE = {"loch": (0.075, 0.062, 0.050), "stadtrot": (0.60, 0.15, 0.12), "stadtweiss": (0.84, 0.80, 0.71), "eisen": (0.20, 0.19, 0.19)}

# Grundton (sRGB) und Moertel je Steinband, Moos-Anteil. Abgestimmt auf die Neubau-Haeuser (Klicktest NAS 12.12.2026: die Mauer war neben den
# warmen, hellen Haeusern zu dunkel und grau-gruen): Tuff, Trachyt und Platten auf die mittlere Helligkeit der Steinwaende der Haeuser
# (haeuser_ebenen_albedo.png, Werkstein Mensch und Halbling Stufe 3: Y 0,299), Basalt auf die der Fachwerk-Sockel (Band "bruchstein":
# Y 0,230), Farbton wie die Haussteine (a* +1 bis +3 statt 0, Moos sparsamer). Messung: tools/modelle/mauer_koeln_farbvergleich.py.
# Stand v1 (Tuff 0,67/0,63/0,54, Platten 0,53/0,50/0,44, Basalt 0,36/0,34/0,31, Trachyt 0,55/0,54/0,50, Moos 0,35/0,30).
FARBE = {"platten": (0.635, 0.58, 0.505), "tuff": (0.685, 0.622, 0.542), "basalt": (0.565, 0.525, 0.47), "trachyt": (0.64, 0.60, 0.54)}
MOERTEL = {"platten": (0.42, 0.39, 0.33), "tuff": (0.43, 0.39, 0.33), "basalt": (0.38, 0.35, 0.31), "trachyt": (0.42, 0.40, 0.36)}
MOOS = {"platten": 0.15, "basalt": 0.12}

# Steinbaender, die der Shader im Pixel-Look rein liest (stein_baender, Stadtansicht.Mauer.cs): Tuff und Basalt
STEIN_BAENDER = ("tuff", "basalt")

KUWAHARA = ("6", "4", "0.5", "1")     # Size, Uniformity, Sharpness, Eccentricity: kleiner als beim Boden (10), damit die Fugen bleiben
RAND = 96                             # Umschlag je Band fuer den Kuwahara (kachelbar)


def arg(name, vorgabe=None):
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for a in argv:
        if a == f"--{name}":
            return True
        if a.startswith(f"--{name}="):
            return a.split("=", 1)[1]
    return vorgabe


# ── Bausteine (alle periodisch in beiden Richtungen eines Bandes) ─────────────────────────────────────────────────────────

def gauss(a, sy, sx=None):
    """Gauss-Weichzeichner ueber FFT, periodisch; sy, sx in Bildpunkten (sx = sy, wenn nicht gegeben)."""
    sx = sy if sx is None else sx
    if a.ndim == 3:
        return np.stack([gauss(a[..., c], sy, sx) for c in range(a.shape[2])], -1)
    fy = np.fft.fftfreq(a.shape[0])[:, None]
    fx = np.fft.rfftfreq(a.shape[1])[None, :]
    k = np.exp(-2 * np.pi ** 2 * ((sy * fy) ** 2 + (sx * fx) ** 2))
    return np.fft.irfft2(np.fft.rfft2(a) * k, s=a.shape).astype(np.float32)


def rauschen(rng, h, lam, lam_x=None):
    """Periodisches Rauschen (Mittel 0, Std 1) mit Wellenlaenge um lam Bildpunkte (lam_x: waagerecht eigene Laenge)."""
    r = rng.standard_normal((h, N)).astype(np.float32)
    g = gauss(r, lam / 4.0, (lam if lam_x is None else lam_x) / 4.0)
    return (g - g.mean()) / (g.std() + 1e-9)


def glatt(x, a, b):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def verband(h, rng, lage, laenge, versatz_je_lage=True):
    """Quaderverband eines Bandes (h Bildpunkte hoch, Blattbreite N), waagerecht und senkrecht kachelbar.
    lage, laenge: (min, max) in Bildpunkten. Gibt je Bildpunkt Stein-Nummer und Abstand zu oben/unten/links/rechts zurueck,
    dazu die Anzahl der Steine."""
    hoehen = []
    rest = h
    while rest > 0:
        x = int(rng.uniform(*lage))
        if rest - x < lage[0]:
            x = rest
        hoehen.append(x)
        rest -= x
    nr = np.zeros((h, N), np.int32)
    oben = np.zeros((h, N), np.float32); unten = np.zeros_like(oben); links = np.zeros_like(oben); rechts = np.zeros_like(oben)
    sid = 0
    y = 0
    for hh in hoehen:
        start = int(rng.integers(0, N)) if versatz_je_lage else 0
        grenzen = [0]
        x = 0
        while x < N:
            L = int(rng.uniform(*laenge))
            if N - (x + L) < laenge[0]:
                L = N - x
            x += L
            grenzen.append(x)
        yy = np.arange(hh, dtype=np.float32) + 0.5
        for i in range(len(grenzen) - 1):
            x0, x1 = grenzen[i], grenzen[i + 1]
            xx = np.arange(x1 - x0, dtype=np.float32) + 0.5
            spalten = (np.arange(x0, x1) + start) % N
            nr[y:y + hh, spalten] = sid
            oben[y:y + hh, spalten] = yy[:, None]
            unten[y:y + hh, spalten] = (hh - yy)[:, None]
            links[y:y + hh, spalten] = xx[None, :]
            rechts[y:y + hh, spalten] = (x1 - x0 - xx)[None, :]
            sid += 1
        y += hh
    return nr, oben, unten, links, rechts, sid


def steinband(h, saat, farbe, streuung, lage, laenge, fuge=5.0, fase=9.0, moertel=(0.40, 0.37, 0.32),
              poren=0.0, flecken=0.07, laeufer=0.10, moos=0.0, sprenkel=0.0, licht=0.10, kante=0.16, rau=0.88):
    """Ein Steinband: Farbe (sRGB), Hoehe (0..1), Verdeckung (0..1), Rauheit. Gemalt: Licht von oben auf jedem Stein, helle obere
    und linke Kante, dunkle untere und rechte, dunkle Fugen, Flecken und Regenlaeufer, Poren (Tuff), Sprenkel (Trachyt), Moos."""
    rng = np.random.default_rng(saat)
    nr, oben, unten, links, rechts, anzahl = verband(h, rng, lage, laenge)
    # unruhige Steinkanten (behauen, nicht gesaegt)
    unruh = rauschen(rng, h, 12) * 0.7 + rauschen(rng, h, 60) * 1.0
    d = np.minimum(np.minimum(oben, unten), np.minimum(links, rechts)) + unruh
    stein = glatt(d, fuge - 1.0, fuge + 1.5)                         # 1 im Stein, 0 in der Fuge
    def rand(x):                                                      # 1 an der Kante, 0 innen
        return 1.0 - glatt(x + unruh, fuge, fuge + fase)
    hell = np.maximum(rand(oben), 0.6 * rand(links)) * stein
    dunkel = np.maximum(rand(unten), 0.5 * rand(rechts)) * stein
    hoehe_rel = oben / np.maximum(oben + unten, 1.0)                 # 0 oben im Stein, 1 unten

    # Farbe je Stein: Helligkeit und Ton streuen (einige Steine waermer, einige grauer)
    je_l = rng.normal(0.0, streuung, anzahl).astype(np.float32)
    je_t = rng.uniform(-1.0, 1.0, anzahl).astype(np.float32)
    basis = np.array(farbe, np.float32)
    warm = basis * np.array([1.03, 1.00, 0.93], np.float32)
    kalt = basis * np.array([0.97, 0.99, 1.02], np.float32)
    t = (np.sign(je_t) * je_t ** 2)[nr][..., None]                    # meist nah am Grundton
    f = np.where(t > 0, basis + (warm - basis) * t, basis + (kalt - basis) * (-t))
    f = f * (1.0 + je_l[nr])[..., None]
    # gemaltes Licht: oben im Stein heller, unten dunkler; helle Kante oben/links, dunkle unten/rechts
    lichtfaktor = 1.0 + licht * (0.5 - hoehe_rel) + kante * hell - 0.85 * kante * dunkel
    f = f * lichtfaktor[..., None]
    # Verwitterung: grosse Flecken, Regenlaeufer (senkrecht gestreckt), feine Koernung
    fleck = rauschen(rng, h, 260) * 0.7 + rauschen(rng, h, 90) * 0.3
    f = f * (1.0 + flecken * fleck)[..., None]
    lauf = glatt(rauschen(rng, h, 420, 22) + 0.6 * rauschen(rng, h, 900), 1.2, 2.6)   # wenige, weiche Laeufer
    f = f * (1.0 - laeufer * lauf)[..., None]
    korn = rauschen(rng, h, 3)
    f = f * (1.0 + 0.035 * korn)[..., None]
    if poren > 0:
        p = rauschen(rng, h, 4)
        f = f * (1.0 - poren * glatt(p, 1.6, 2.4))[..., None]
    if sprenkel > 0:
        s = rauschen(rng, h, 3)
        f = f + sprenkel * glatt(s, 1.8, 2.6)[..., None] * (np.array([0.80, 0.78, 0.72], np.float32) - f)
    # Fugen: dunkler Moertel, zur Mitte der Fuge noch dunkler (Hohlkehle), mit Koernung
    m = np.array(moertel, np.float32) * (1.0 + 0.06 * rauschen(rng, h, 6))[..., None]
    tiefe = 1.0 - glatt(d, 0.0, fuge)
    m = m * (1.0 - 0.25 * tiefe)[..., None]
    f = f * stein[..., None] + m * (1.0 - stein[..., None])
    if moos > 0:
        gruen = np.array([0.30, 0.34, 0.20], np.float32)
        feld = glatt(rauschen(rng, h, 180) + 0.8 * (1.0 - stein) + 0.3 * rauschen(rng, h, 12), 0.6, 1.6) * moos
        f = f + feld[..., None] * (gruen - f)
    # Hoehe: Stein erhaben mit gerundeter Fase, Fuge tief, etwas Koernung
    hoehe = stein * (0.55 + 0.45 * glatt(d, fuge, fuge + fase * 1.4)) + 0.04 * korn * stein
    # Verdeckung: Fugen und der Fuss jedes Steins
    ao = 1.0 - 0.55 * (1.0 - stein) - 0.12 * dunkel
    ao = np.clip(gauss(ao.astype(np.float32), 1.5), 0.0, 1.0)
    rauh = np.clip(rau + 0.05 * rauschen(rng, h, 30) + 0.06 * (1.0 - stein), 0.80, 1.0)
    return np.clip(f, 0.0, 1.0), hoehe.astype(np.float32), ao, rauh.astype(np.float32)


def holzband(h, saat):
    """Senkrechte Eichenbohlen (0,25 m) mit Maserung entlang v, dunkle Fugen zwischen den Bohlen, verwittert."""
    rng = np.random.default_rng(saat)
    breite = PX_M // 4                                                 # 64 Bildpunkte
    x = np.arange(N)
    in_bohle = (x % breite).astype(np.float32)
    bohle = x // breite
    rand_ = np.minimum(in_bohle, breite - 1 - in_bohle)
    fuge = glatt(rand_, 1.0, 3.5)[None, :] * np.ones((h, 1), np.float32)
    maser = rauschen(rng, h, 120, 3) * 0.6 + rauschen(rng, h, 40, 2) * 0.4
    je = rng.normal(0, 0.07, N // breite + 1).astype(np.float32)[bohle][None, :]
    basis = np.array([0.40, 0.31, 0.21], np.float32)
    f = basis * (1.0 + je + 0.10 * maser)[..., None]
    grau = np.array([0.45, 0.42, 0.37], np.float32)                  # verwittert: grau ausgeblichen
    blass = glatt(rauschen(rng, h, 200), -0.2, 1.4) * 0.45
    f = f + blass[..., None] * (grau - f)
    f = f * (0.55 + 0.45 * fuge)[..., None]
    f = f * (1.0 + 0.08 * glatt(rand_, 0, 6)[None, :, None] - 0.08)    # gewoelbte Bohle: Mitte heller
    hoehe = fuge * (0.7 + 0.05 * maser)
    ao = np.clip(gauss((1.0 - 0.5 * (1.0 - fuge)).astype(np.float32), 1.0), 0, 1)
    rauh = np.clip(0.86 + 0.06 * maser, 0.8, 1.0)
    return np.clip(f, 0, 1), hoehe.astype(np.float32), ao, rauh.astype(np.float32)


def normale_aus_hoehe(hoehe, staerke):
    """Normale (OpenGL, 0..1) aus einem periodischen Hoehenfeld; staerke = Steigung je Hoeheneinheit und Bildpunkt."""
    gx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * 0.5
    gy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * 0.5          # Zeile nach unten
    n = np.stack([-gx * staerke, gy * staerke, np.ones_like(hoehe)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return (n * 0.5 + 0.5).astype(np.float32)


def kuwahara(baender):
    """Anisotroper Kuwahara (Blender-Compositor, CPU, eigener Lauf im Hintergrund) auf allen Baendern zugleich: jedes Band mit
    Umschlag RAND (periodisch) uebereinander, danach wieder ausgeschnitten."""
    stapel = [np.pad(b, ((RAND, RAND), (RAND, RAND), (0, 0)), mode="wrap") for b in baender]
    bild = np.concatenate(stapel, 0)
    tmp = tempfile.mkdtemp(prefix="mauer_kuw_")
    ein, aus = os.path.join(tmp, "ein.png"), os.path.join(tmp, "aus.png")
    hb, bb = bild.shape[:2]
    img = bpy.data.images.new("kuw_ein", bb, hb, alpha=False, float_buffer=True)
    img.colorspace_settings.name = "Non-Color"
    voll = np.ones((hb, bb, 4), np.float32); voll[..., :3] = bild
    img.pixels.foreach_set(voll[::-1].ravel())
    img.filepath_raw = ein; img.file_format = "PNG"
    szene = bpy.context.scene
    szene.render.image_settings.color_depth = "16"
    img.save()
    bpy.data.images.remove(img)
    befehl = [bpy.app.binary_path, "-b", "--factory-startup", "-P", os.path.join(HIER, "malerisch", "kuwahara_blender.py"), "--", ein, aus, *KUWAHARA]
    flags = 0
    if os.name == "nt":                                                # unsichtbar und mit niedriger Prioritaet
        flags = subprocess.CREATE_NO_WINDOW | subprocess.BELOW_NORMAL_PRIORITY_CLASS
    erg = subprocess.run(befehl, capture_output=True, text=True, creationflags=flags)
    if "FERTIG" not in erg.stdout:
        print(erg.stdout[-2000:], erg.stderr[-2000:])
        raise SystemExit("Kuwahara fehlgeschlagen")
    k = lade(aus, daten=True)
    raus, y = [], 0
    for b in baender:
        h = b.shape[0]
        raus.append(k[y + RAND:y + RAND + h, RAND:RAND + N])
        y += h + 2 * RAND
    return raus


# ── Blatt ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

def bauen(ohne_kuwahara=False):
    blatt = Blatt()
    zeilen = {n: blatt.zeilen(b) for n, b in MAUER_BAENDER.items()}
    hoehe = lambda n: zeilen[n][1] - zeilen[n][0]
    m = PX_M
    teile = {
        # Abdeckplatten: grosse Platten 0,5-1,0 m, grau, Moos in den Fugen
        "platten": steinband(hoehe("platten"), 11, FARBE["platten"], 0.06, (0.45 * m, 0.70 * m), (0.55 * m, 1.05 * m),
                             fuge=4.0, fase=7.0, moertel=MOERTEL["platten"], flecken=0.10, laeufer=0.0, moos=MOOS["platten"], licht=0.04, kante=0.10, rau=0.90),
        # Tuff: kleine Quader (Lage 0,24-0,38 m, Laenge 0,30-0,75 m), hell gelblich grau, poroes, Regenlaeufer
        "tuff":    steinband(hoehe("tuff"), 12, FARBE["tuff"], 0.055, (0.24 * m, 0.38 * m), (0.30 * m, 0.75 * m),
                             fuge=4.5, fase=9.0, moertel=MOERTEL["tuff"], poren=0.10, flecken=0.08, laeufer=0.12, licht=0.12, kante=0.17),
        # Basalt: dunkel, grob, Moos; groessere, unregelmaessige Bloecke
        "basalt":  steinband(hoehe("basalt"), 13, FARBE["basalt"], 0.07, (0.28 * m, 0.50 * m), (0.35 * m, 0.90 * m),
                             fuge=5.0, fase=10.0, moertel=MOERTEL["basalt"], flecken=0.10, laeufer=0.08, moos=MOOS["basalt"], licht=0.14, kante=0.22, rau=0.92),
        # Trachyt: Werkstein, Lage 0,375 m (zwei Lagen je Band), Laenge 0,6-1,2 m, grau mit hellen Einsprengseln
        "trachyt": steinband(hoehe("trachyt"), 14, FARBE["trachyt"], 0.045, (0.375 * m, 0.376 * m), (0.60 * m, 1.20 * m),
                             fuge=4.0, fase=8.0, moertel=MOERTEL["trachyt"], sprenkel=0.35, flecken=0.06, laeufer=0.10, licht=0.10, kante=0.15),
        "holz":    holzband(hoehe("holz"), 15),
    }
    namen = list(teile)
    farben = [teile[n][0] for n in namen]
    if not ohne_kuwahara:
        farben = kuwahara(farben)
    for n, f in zip(namen, farben):
        _, h, ao, rauh = teile[n]
        a, e = zeilen[n]
        blatt.albedo[a:e, :, :3] = np.clip(f, 0, 1)
        nor = normale_aus_hoehe(h, 6.0)
        nor[..., :2] = 0.5 + (nor[..., :2] - 0.5) * 0.5                # Normale auf 50 % (malerisch)
        blatt.normal[a:e] = nor
        blatt.orm[a:e, :, 0] = 1.0 - (1.0 - ao) * 0.75                  # Verdeckung weich, ein Viertel schwaecher
        blatt.orm[a:e, :, 1] = np.maximum(rauh, 0.8)
        blatt.orm[a:e, :, 2] = 0.0
    a, e = zeilen["felder"]
    breite = N // len(FELDER)
    rng = np.random.default_rng(16)
    for i, name in enumerate(FELDER):
        korn = gauss(rng.standard_normal((e - a, breite)).astype(np.float32), 2.0)
        korn = korn / (korn.std() + 1e-9)
        blatt.albedo[a:e, i * breite:(i + 1) * breite, :3] = np.clip(np.array(FELD_FARBE[name], np.float32) * (1 + 0.04 * korn)[..., None], 0, 1)
        blatt.orm[a:e, i * breite:(i + 1) * breite] = (1.0, 0.75 if name == "eisen" else 0.92, 0.0)
    return blatt


def speichern(blatt, ziel):
    """Schreibt die drei Bilder (8-Bit-PNG) mit genau den Werten des Feldes ueber trimsheet.Blatt.speichere (seit 12.12.2026 ohne
    Farbumrechnung; v1 schrieb hier selbst, weil speichere die Albedo linear ablegte)."""
    blatt.speichere(BLATT, ziel)


def main():
    ziel = arg("ziel", ZIEL)
    blatt = bauen(ohne_kuwahara=bool(arg("ohne-kuwahara", False)))
    speichern(blatt, ziel)
    for n, (v0, v1, meter) in MAUER_BAENDER.items():
        a, e = blatt.zeilen((v0, v1))
        lin = srgb_zu_linear(blatt.albedo[a:e, :, :3]).reshape(-1, 3).mean(0)
        print(f"BAND {n}: v {v0:.5f}-{v1:.5f}, {(v1 - v0) * meter:.2f} m, Mittel sRGB {np.round(linear_zu_srgb(lin), 3)}")


if __name__ == "__main__":
    main()
