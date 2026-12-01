"""neubau.py: Trim-Ebenen der Neubauten (Wohnhaeuser, Innenraeume, Rathaus, Dome) im malerischen Realismus (Palette C).

Gleiche Dateinamen, Ebenen und Format wie vorher, damit Shader (building_trim.gdshader) und Modelle unveraendert laden:

    haeuser   neubau/haeuser_ebenen_{albedo,normal,orm}.png   12 Ebenen (2048 x 2048, senkrecht gestapelt)  Baender BAENDER_AUSSEN
    innen     neubau/innen_ebenen_{albedo,normal,orm}.png     12 Ebenen                                     "sanft" (ganzes Blatt)
    rathaus   neubau/rathaus_ebenen_*.png                     1 Ebene, Baender BAENDER_RATHAUS; neubau/rathaus_innen_trim_*.png (sanft)
    dom       neubau/dom_trim_*.png, dom_evangelisch_trim_*.png (Baender BAENDER_DOM); neubau/dom_innen_trim_*.png (sanft)

Rezept (wie malerisch.py / bibliothek.py): harte Stoffe V1 (nur Kuwahara), weiche V3 (Kuwahara + SLIC-Flecken + Pinselstrich), je Band
ein Stoff mit eigener Rampe der Palette C und eigenem Mittelwert; weiches Licht aus der Verdeckung (ORM, Kanal R), Normale auf 50 %,
Rauheit mindestens 0,8, Verdeckung weich und um ein Viertel schwaecher. Gruen und Tuerkis (Efeu, Kupfer) bleiben wie sie sind.
Farbfelder ("kleinteile") und Alpha bleiben unveraendert. "Sanft" (Innenblaetter mit Teppich, Karte, Buechern, Schachbrett): Kuwahara
plus wenig Fleck, Farben 12 % weniger gesaettigt, Licht aus der Verdeckung, keine Rampe.

Die Quelle ist der Git-Stand QUELLE_STAND (vor der Umstellung); der Lauf ist wiederholbar. Die Einzelblaetter neubau/*trim*.png
(ausser dom_*, rathaus_innen_*) werden zur Laufzeit nicht geladen (nur die Ebenen); sie bleiben als Quelle der Ebenen im alten Zustand.
Die AO-Atlanten werden nicht angefasst.

    python3 tools/modelle/malerisch/neubau.py haeuser|innen|rathaus|dom [--ebenen=0,3] [--vorschau=<Ordner>] [--nurvorschau=1]
                                                                       [--cache=<Ordner>] [--ziel=<Ordner>]
"""
import ast
import os
import sys
import tempfile
import time

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
from skimage.segmentation import slic

import malerisch as m
import bibliothek as b

Image.MAX_IMAGE_PIXELS = None
QUELLE_STAND = "411cdbcf"     # main vor dem Neubau-Zweig (Merge #577)
N = m.N
P = 64                        # Rand oben und unten eines Bandes (gespiegelt) fuer die Filter
NORMALE = 0.5
AO_STAERKE = 0.75
FARBE_SANFT = 0.88
CHROMA = 0.85                 # Saettigung der Rampen (Rezept: 15 bis 25 % weniger)
TREUE = 0.55                  # so weit bleibt die mittlere Helligkeit des Bandes beim Original (0 = ganz die Rampe der Palette)
NEU = os.path.join(m.REPO, "game", "assets", "texturen", "neubau")
NB = os.path.join(m.REPO, "tools", "modelle", "neubau")

HAEUSER_EBENEN = ["mensch_s1", "mensch_s2", "mensch_s3", "zwerg_s1", "zwerg_s2", "zwerg_s3", "elb_s1", "halbling_s1",
                  "elb_s2", "elb_s3", "halbling_s2", "halbling_s3"]
# je Ebene: Dach (Baender "stroh" und "stroh_franse"), Putzband, Bruchsteinband (siehe Bilder der Ebenen)
HAUS = {
    "mensch_s1":   ("stroh", "kalkputz", "bruchstein"),
    "mensch_s2":   ("dachziegel", "kalkputz", "bruchstein"),
    "mensch_s3":   ("schiefer", "quader", "bruchstein"),
    "zwerg_s1":    ("holzschindeln", "bruchstein", "bruchstein"),
    "zwerg_s2":    ("schiefer", "bruchstein", "bruchstein"),
    "zwerg_s3":    ("dachziegel", "bruchstein", "sandstein"),
    "elb_s1":      ("holzschindeln", "kalkputz", "sandstein"),
    "halbling_s1": ("stroh", "lehmputz", "sandstein"),
    "elb_s2":      ("schiefer", "kalkputz", "sandstein"),
    "elb_s3":      ("schiefer", "kalkputz", "sandstein"),
    "halbling_s2": ("schiefer", "lehmputz", "ziegelstein"),
    "halbling_s3": ("schiefer", "quader", "ziegelstein"),
}
BAND_STOFF = {   # feste Zuordnung Band -> Stoff (Haeuser, Rathaus, Dome)
    "balken_a": "fachwerkholz", "balken_b": "fachwerkholz", "balken_c": "fachwerkholz", "balken": "fachwerkholz",
    "planken": "planken", "farbholz": "farbholz", "eisen": "eisen",
    "schiefer": "schiefer", "schiefer_kante": "schiefer", "quader": "quader", "sockel": "bruchstein", "mauer": "bruchstein",
    "werkstein": "sandstein", "sandstein": "sandstein", "putz": "kalkputz", "bruchstein": "bruchstein",
}
LASSEN = {"kleinteile"}   # Farbfelder: unveraendert


def layout(datei, name):
    with open(os.path.join(NB, datei), encoding="utf-8") as f:
        for k in ast.parse(f.read()).body:
            if isinstance(k, ast.Assign) and any(getattr(z, "id", None) == name for z in k.targets):
                return ast.literal_eval(k.value)
    raise SystemExit(f"{name} nicht in {datei}")


def lesen(rel):
    return np.asarray(m.quelle_lesen(rel, QUELLE_STAND))


def ebene(a, i):
    return a[i * N:(i + 1) * N]


# ---------------------------------------------------------------- Bausteine
def spiegeln(a):
    return np.pad(a, ((P, P),) + ((0, 0),) * (a.ndim - 1), mode="reflect")


def pinsel(L, rng, laenge=14, schritt=2.0):
    g = m.gauss(L, 2.0)
    gx = np.roll(g, -1, 1) - np.roll(g, 1, 1)
    gy = np.roll(g, -1, 0) - np.roll(g, 1, 0)
    jxx, jyy, jxy = m.gauss(gx * gx, 8), m.gauss(gy * gy, 8), m.gauss(gx * gy, 8)
    th = 0.5 * np.arctan2(2 * jxy, jxx - jyy) + np.pi / 2
    dx, dy = np.cos(th) * schritt, np.sin(th) * schritt
    r = m.gauss(rng.standard_normal(L.shape).astype(np.float32), 0.8)
    yy, xx = np.mgrid[0:L.shape[0], 0:L.shape[1]].astype(np.float32)
    acc = np.zeros(L.shape, np.float32)
    for k in range(-laenge, laenge + 1):
        acc += map_coordinates(r, [yy + k * dy, xx + k * dx], order=1, mode="grid-wrap")
    acc /= np.sqrt(2 * laenge + 1)
    return ((acc - acc.mean()) / (acc.std() + 1e-9)).astype(np.float32)


def flecken(glatt_rgb):
    """SLIC-Flecken eines Streifens (waagerecht kachelbar durch Umschlag)."""
    lab = m.rgb_oklab(glatt_rgb).astype(np.float32)
    pl = np.pad(lab, ((0, 0), (m.PAD, m.PAD), (0, 0)), mode="wrap")
    seg = slic(pl, n_segments=max(8, int(m.SLIC_SEGMENTE * pl.shape[0] * pl.shape[1] / N ** 2)), compactness=0.08, sigma=1.0,
               start_label=0, channel_axis=-1, convert2lab=False)
    out = np.zeros_like(pl)
    n = np.bincount(seg.ravel())
    for c in range(3):
        out[..., c] = (np.bincount(seg.ravel(), pl[..., c].ravel()) / np.maximum(n, 1))[seg]
    return out[:, m.PAD:-m.PAD]


def behalten(lab):
    """Maske 0..1: kraeftiges Gruen und Tuerkis (Efeu, Kupferpatina) bleibt unveraendert."""
    c = np.hypot(lab[..., 1], lab[..., 2])
    h = np.degrees(np.arctan2(lab[..., 2], lab[..., 1])) % 360
    farbe = np.clip((c - 0.03) / 0.04, 0, 1)
    ton = np.clip((h - 90) / 15, 0, 1) * np.clip((235 - h) / 15, 0, 1)
    return m.gauss(farbe * ton, 0.8)


def band_malen(rgb, f1, ao, stoff, saat, rau1, rau2, tmp):
    """Ein Band (Zeilen y0..y1 schon ausgeschnitten): rgb, Kuwahara-Ergebnis f1, ao -> neues rgb. Stoff: Name aus bibliothek.STOFFE."""
    art, rampe, spanne, _ = b.STOFFE[stoff]
    p = m.STOFF["b_" + stoff]
    ton, rampen = m.palette_laden()
    if stoff.startswith("schiefer") and "schiefer" in rampen:
        rampe = rampen["schiefer"]   # eigene blaugraue Rampe (30.11.2026), sonst wird Schiefer braungrau
    stops = [ton[n] for n in rampe]
    rng = np.random.default_rng(saat)
    h = rgb.shape[0]
    rgb_p, f1_p, ao_p = spiegeln(rgb), spiegeln(f1), spiegeln(ao)
    lab = m.rgb_oklab(rgb_p).astype(np.float32)
    if art == "v3":
        glatt = flecken(f1_p)
        detail = 0.06
    else:
        glatt = m.rgb_oklab(f1_p).astype(np.float32)
        detail = 0.18
    glatt = m.gauss(glatt, 1.2)
    lab1 = glatt + detail * (lab - m.gauss(lab, 2.5)) * np.array([1, .3, .3], np.float32)
    L = lab1[..., 0] + spiegeln(rau1) * p["fleck"] + 0.5 * spiegeln(rau2) * p["fleck"] * 0.5
    if art == "v3":
        L = L + pinsel(L, rng) * m.PINSEL * p["spanne"]
    lk = m.hohlraum(ao_p)
    licht = np.where(lk < 0, lk * p["licht"], lk * p["licht"] * 0.35)
    c = slice(P, P + h)
    t = np.clip(0.5 + (L - np.median(L[c])) / (2 * p["spanne"]), 0, 1)
    t = np.clip(t * (1 + licht) + licht * 0.25, 0, 1)
    ziel = m.verlauf(t, stops)
    ziel[..., 0] += TREUE * (m.rgb_oklab(rgb)[..., 0].mean() - ziel[c][..., 0].mean())
    ab = lab1[..., 1:] - lab1[..., 1:][c].mean((0, 1))
    ziel[..., 1:] += p["rest"] * ab
    ziel[..., 1:] *= CHROMA
    neu = m.oklab_rgb(ziel.astype(np.float32)).astype(np.float32)
    k = behalten(lab)[..., None]
    neu = neu * (1 - k) + rgb_p * k
    return neu[c]


def sanft(rgb, f1, ao, rau1):
    """Ganzes Blatt (Innen): Kuwahara + wenig Fleck, Farben leicht gedaempft, Licht aus der Verdeckung."""
    lab = m.rgb_oklab(rgb).astype(np.float32)
    lab1 = m.rgb_oklab(f1).astype(np.float32)
    lab1 = lab1 + 0.15 * (lab - m.gauss(lab, 2.5)) * np.array([1, .3, .3], np.float32)
    lk = m.hohlraum(ao)
    lab1[..., 0] *= 1 + np.where(lk < 0, lk * 0.12, lk * 0.04)
    lab1[..., 0] += rau1 * 0.008
    lab1[..., 1:] *= FARBE_SANFT
    return m.oklab_rgb(lab1).astype(np.float32)


def kuwahara(rgb, groesse, tmp, name):
    m.KUWAHARA = f"{groesse} 4 0.5 1"
    return m.kuwahara_blender(rgb, tmp, name)


def albedo_blatt(roh, ao, baender, wahl, saat, tmp):
    """roh: (N,N,4) uint8; ao: (N,N) float; baender: Dict oder None (sanft); wahl: Band -> Stoff (oder None = unveraendert)."""
    rgb = roh[..., :3].astype(np.float32) / 255
    rng = np.random.default_rng(saat)
    rau1 = m.bandrauschen(rng, N / 8, N / 3)
    rau2 = m.bandrauschen(rng, 40, 120)
    f10 = kuwahara(rgb, 10, tmp, "k10")
    if baender is None:
        neu = sanft(rgb, f10, ao, rau1)
    else:
        f6 = None
        neu = rgb.copy()
        for j, (name, (v0, v1, _)) in enumerate(baender.items()):
            stoff = wahl(name)
            if stoff is None:
                continue
            y0, y1 = round(v0 * N), round(v1 * N)
            f1 = f10
            if b.STOFFE[stoff][3] != 10:
                f6 = f6 if f6 is not None else kuwahara(rgb, 6, tmp, "k6")
                f1 = f6
            sl = slice(y0, y1)
            neu[sl] = band_malen(rgb[sl], f1[sl], ao[sl], stoff, saat * 20 + j, rau1[sl], rau2[sl], tmp)
    out = roh.copy()
    out[..., :3] = (np.clip(neu, 0, 1) * 255 + .5).astype(np.uint8)
    return out


def normale_blatt(nm):
    xy = nm[..., :2].astype(np.float32) / 127.5 - 1
    xy = m.gauss(xy, 1.0) * NORMALE
    z = np.sqrt(np.clip(1 - (xy ** 2).sum(-1), 0, 1))
    out = nm.copy()
    out[..., :3] = (np.dstack([xy * 0.5 + 0.5, z * 0.5 + 0.5]) * 255 + .5).astype(np.uint8)
    return out


def orm_blatt(orm):
    ao = m.gauss(orm[..., 0].astype(np.float32) / 255, 1.5)
    ao = 1 - (1 - ao) * AO_STAERKE
    out = orm.copy()
    out[..., 0] = (np.clip(ao, 0, 1) * 255 + .5).astype(np.uint8)
    out[..., 1] = np.maximum(orm[..., 1], int(m.RAUHEIT_MIN * 255))
    return out


# ---------------------------------------------------------------- Blaetter
def wahl_haus(eb):
    dach, putz, stein = HAUS[eb]

    def w(name):
        if name in LASSEN:
            return None
        if name in ("stroh", "stroh_franse"):
            return dach
        if name == "putz":
            return putz
        if name == "bruchstein":
            return stein
        return BAND_STOFF[name]
    return w


def wahl_fest(ausnahmen=None):
    def w(name):
        if name in LASSEN:
            return None
        return (ausnahmen or {}).get(name, BAND_STOFF.get(name))
    return w


def blatt_bearbeiten(art, i, roh, nm, orm, baender, wahl, cache, tmp, vorschau):
    pfad = os.path.join(cache, f"{art}_{i}.npz")
    if os.path.exists(pfad):
        d = np.load(pfad)
        return d["a"], d["n"], d["o"]
    t = time.time()
    ao = orm[..., 0].astype(np.float32) / 255
    a = albedo_blatt(roh, ao, baender, wahl, 200 + 7 * i + (0 if art != "innen" else 3), tmp)
    n, o = normale_blatt(nm), orm_blatt(orm)
    np.savez(pfad, a=a, n=n, o=o)
    print(f"{art}/{i}: {time.time() - t:.0f}s, Naht {m.naht(a[..., :3]):.2f}", flush=True)
    if vorschau:
        Image.fromarray(np.vstack([np.hstack([roh[..., :3], a[..., :3]])])).resize((1536, 768), Image.LANCZOS).save(
            os.path.join(vorschau, f"{art}_{i:02d}.jpg"), quality=90)
    return a, n, o


def schreiben(pfad, arr):
    Image.fromarray(arr).save(pfad, optimize=False, compress_level=6)
    print(f"{pfad}: {os.path.getsize(pfad) / 1e6:.1f} MB", flush=True)


def stapel(art, namen, baender, wahlen, opt, tmp):
    """Ebenen-Array (senkrecht gestapelt): art 'haeuser' | 'innen'."""
    cache, vorschau = opt["cache"], opt.get("vorschau")
    alb, nor, orm = (lesen(f"neubau/{art}_ebenen_{k}.png") for k in ("albedo", "normal", "orm"))
    nur = [int(x) for x in opt["ebenen"].split(",")] if "ebenen" in opt else range(len(namen))
    a2, n2, o2 = alb.copy(), nor.copy(), orm.copy()
    for i in nur:
        a, n, o = blatt_bearbeiten(art, i, ebene(alb, i), ebene(nor, i), ebene(orm, i), baender, wahlen(namen[i]), cache, tmp, vorschau)
        a2[i * N:(i + 1) * N], n2[i * N:(i + 1) * N], o2[i * N:(i + 1) * N] = a, n, o
    if not opt.get("nurvorschau"):
        for k, arr in (("albedo", a2), ("normal", n2), ("orm", o2)):
            schreiben(os.path.join(opt["ziel"], f"{art}_ebenen_{k}.png"), arr)


def einzel(art, datei, rel_basis, baender, wahl, opt, tmp):
    cache, vorschau = opt["cache"], opt.get("vorschau")
    alb, nor, orm = (lesen(f"neubau/{rel_basis}_{k}.png") for k in ("albedo", "normal", "orm"))
    a, n, o = blatt_bearbeiten(art, 0, alb, nor, orm, baender, wahl, cache, tmp, vorschau)
    if not opt.get("nurvorschau"):
        for k, arr in (("albedo", a), ("normal", n), ("orm", o)):
            schreiben(os.path.join(opt["ziel"], f"{datei}_{k}.png"), arr)


def haeuser(opt, tmp):
    stapel("haeuser", HAEUSER_EBENEN, layout("trimsheet.py", "BAENDER_AUSSEN"), wahl_haus, opt, tmp)


def innen(opt, tmp):
    stapel("innen", [None] * 12, None, lambda n: None, opt, tmp)


def rathaus(opt, tmp):
    einzel("rathaus", "rathaus_ebenen", "rathaus_ebenen", layout("rathaus_trimsheet.py", "BAENDER_RATHAUS"), wahl_fest(), opt, tmp)
    einzel("rathaus_innen", "rathaus_innen_trim", "rathaus_innen_trim", None, None, opt, tmp)


def dom(opt, tmp):
    bd = layout("dom_trimsheet.py", "BAENDER_DOM")
    einzel("dom", "dom_trim", "dom_trim", bd, wahl_fest(), opt, tmp)
    einzel("dom_evang", "dom_evangelisch_trim", "dom_evangelisch_trim", bd, wahl_fest({"mauer": "ziegelstein", "sockel": "ziegelstein"}), opt, tmp)
    einzel("dom_innen", "dom_innen_trim", "dom_innen_trim", None, None, opt, tmp)


if __name__ == "__main__":
    opt = dict(a[2:].split("=", 1) if "=" in a else (a[2:], "1") for a in sys.argv[1:] if a.startswith("--"))
    opt.setdefault("ziel", NEU)
    opt.setdefault("cache", os.path.expanduser("~/.cache/reichsgilde/neubau"))
    os.makedirs(opt["cache"], exist_ok=True)
    if opt.get("vorschau"):
        os.makedirs(opt["vorschau"], exist_ok=True)
    tmp = tempfile.mkdtemp(prefix="neubau_")
    {"haeuser": haeuser, "innen": innen, "rathaus": rathaus, "dom": dom}[sys.argv[1]](opt, tmp)
