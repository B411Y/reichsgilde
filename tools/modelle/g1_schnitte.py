"""G-1 Schritt 3a: Stadttracht auf den Körper schneiden (Form, ungebunden). Nur numpy, kein Blender.

Aufruf:  python g1_schnitte.py SCULTA MASSE.json ZIEL            (alle drei Pfade absolut, ZIEL neu)
  SCULTA     sculta.exe (0.4.7)
  MASSE.json masse.json des Körpers (Schritt 2), z. B. arbeit/h_w1/lauf_1/masse.json
  ZIEL       neuer Ordner; dorthin kommen <teil>.sculta, <teil>_<schale>.obj, teile.npz und teile.json

Die Hüllenstrahlen (48 je Ring) rechnet dieses Skript aus der Körperdatei, Sculta lofted die Ringe zu den Stoffbahnen
(wie kp1_bauen.py). Alle Maße (Bund, Bauch, Hüfte, Saum, Hals, Kopf) stammen aus masse.json, nichts ist für h_w1 fest
eingebaut; für e_w1, h_m1, e_m1 genügt deren masse.json und ein eigener Satz KLEIDER (unten).
Die vorläufigen Teile (Kragen und Haube, der Hals wird gerade gekürzt) sind in teile.json mit "vorlaeufig" gekennzeichnet.
Stoffzonen wie im Shader KleiderNetz: 1 Wolle Oberteil, 2 Rock, 3 Schuh, 4 Haube, 5 Hemdrock, 6 Hemdoberteil, 7 Strumpf, 8 Lederriemen.
"""
import json
import subprocess
import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
D = Path(__file__).parent
sys.path.insert(0, str(D))
from g1_masse import Koerper, X, Y, Z, ARM  # noqa: E402
from g1_glb import schnitt, huelle, strahlen  # noqa: E402

N = 48                    # Strahlen je Ring wie KleiderNetz.SaumUmfang
WINKEL = np.arange(N + 1) * 2 * np.pi / N   # Punkt N liegt auf Punkt 0 (UV-Naht)
SIN, COS = np.sin(WINKEL), np.cos(WINKEL)

# Zugaben in mm (Stoffdicke und Luft). Kleid liegt immer mindestens 2,5 mm außerhalb des Hemdes.
ZUG = dict(strumpf=2.2, hemd=3.2, hemd_rock=4.2, hemd_aermel=3.6, buendchen=2.0, kleid=6.0, kleid_aermel=6.5, schuh=4.0, haube=5.0)
# Rock: Aufweitung von der Hüfte bis zum Saum in mm (Stoff fällt von der Hüfte, kein Glockenrock) und Saum über Schuhoberkante
LOCH_RAND = 0.8           # Armloch im Rumpfring: Halbmesser der Armhaut plus so viel (mm); der Ärmel deckt den Rand
ROCK_WEITUNG, SAUM_UEBER_SCHUH = 14.0, 20.0
HEMD_KUERZER = 35.0       # Hemdsaum über dem Kleidsaum (Mensch: 85 bei 1,66 m)
AERMEL_KUERZER = 28.0     # Wollärmel endet so weit vor dem Bündchen
ARM_ANFANG = 124.0        # Ärmel beginnt bei |x| (Binderaum); der Rumpfring reicht über die Armwurzel bis hierher
RUMPF_X = 135.0           # Flächen mit |Mitte x| darunter zählen zum Rumpfring (Armwurzel eingeschlossen)
ARM_VOLL = 124.0          # ab hier ist der Armquerschnitt vollständig (Armflächen beginnen bei |x| = 109)
VORLAEUFIG = ("kragen", "haube")


def glatt(a):
    a = np.clip(a, 0, 1)
    return a * a * (3 - 2 * a)


# ---------------------------------------------------------------- Schnitte
def huelle_ebene(v, f, punkt, normale, u, w):
    """Konvexe Hülle (n, 2) der Schnittlinie in den Koordinaten (u, w) oder None."""
    s = schnitt(v, f, punkt, normale)
    if not len(s):
        return None
    p = s.reshape(-1, 3)
    return huelle(np.stack([p @ u, p @ w], 1))


def radien(h, mitte2, zug=0.0):
    """49 Halbmesser (Punkt 48 = Punkt 0) als umschreibendes Vieleck um die Hülle h mit der Zugabe zug senkrecht zur Hüllenkante
    (nicht nur entlang des Strahls: an schrägen Kanten bliebe sonst weniger Luft). Je Strahl gilt der größte Halbmesser im Bereich
    der beiden Nachbarstrahlen, damit keine Sehne zwischen zwei Strahlen eine Spitze der Hülle (Armwurzel, Zehen) abschneidet."""
    a = np.arange(12 * N) * 2 * np.pi / (12 * N)
    u = np.stack([np.sin(a), np.cos(a)], 1)
    p, q = h - mitte2, np.roll(h, -1, 0) - mitte2
    n = np.stack([(q - p)[:, 1], -(q - p)[:, 0]], 1)
    nn = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    w = (n * p).sum(1)
    with np.errstate(divide="ignore", invalid="ignore"):
        tt = w[None] / (u @ n.T)
    tt[~(tt > 0)] = np.inf
    kante = tt.argmin(1)
    fein = tt[np.arange(12 * N), kante]
    cosw = np.maximum((u * nn[kante]).sum(1), 0.55)
    fein = fein + zug / cosw
    r = np.array([fein[np.arange(12 * k - 12, 12 * k + 13) % (12 * N)].max() for k in range(N)])
    return np.append(r, r[0])


def zu3(q, punkt, u, w):
    """Ebene (u, w)-Koordinaten zurück in den Raum für die Ebene durch punkt."""
    return punkt + (q[..., 0] - punkt @ u)[..., None] * u + (q[..., 1] - punkt @ w)[..., None] * w


def ring_aus_huelle(h, mitte2, punkt, u, w, zug):
    """49 Punkte: Hüllenstrahlen um mitte2 plus Zugabe (Zugabe darf je Strahl wechseln)."""
    r = radien(h, mitte2, zug)
    q = np.stack([mitte2[0] + r * SIN, mitte2[1] + r * COS], 1)
    return zu3(q, punkt, u, w), r


class Schnittwerkzeug:
    def __init__(self, k):
        self.k = k
        self.cache = {}

    # Rumpf waagrecht: bis Armhöhe alle Flächen, darüber nur Flächen mit |x| < 104 (ohne Arme)
    def rumpf(self, y):
        key = round(y, 3)
        if key not in self.cache:
            k = self.k
            v, f = np.vstack([k.v, k.kv]), np.vstack([k.f, k.kf + len(k.v)])   # Hals liegt teils im Kopfnetz
            if y >= 700:
                f = f[np.abs(v[f][:, :, 0].mean(1)) < RUMPF_X]
            self.cache[key] = huelle_ebene(v, f, np.array([0., y, 0.]), Y, X, Z)
        return self.cache[key]


# ---------------------------------------------------------------- Sculta
class Sculta:
    def __init__(self, exe, ziel):
        self.exe, self.ziel = Path(exe), Path(ziel)
        self.vorlage = (D / "g1_schnitte.sculta").read_text(encoding="utf8")

    def lofte(self, name, ringe):
        """ringe (J, 49, 3) in mm. Rückgabe Mittelflächenpunkte (J, 49, 3) und Vierecke (m, 4) als Indizes in (J*49)."""
        J = len(ringe)
        text = self.vorlage + "\nform=bahn([" + ",".join(
            "[" + ",".join("(" + ",".join(f"{c:.4f}" for c in p) + ")" for p in ring) + "]" for ring in ringe) + "])\n"
        datei = self.ziel / (name + ".sculta")
        obj = datei.with_suffix(".obj")
        datei.write_text(text, encoding="utf8")
        e = subprocess.run([str(self.exe), "eval", "--no-strict", "-o", str(obj), str(datei)], check=False, timeout=60,
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT, creationflags=0x08000040 if sys.platform == "win32" else 0)
        if e.returncode:
            raise ValueError(e.stdout.decode()[:600])
        v, q = [], []
        for z in obj.read_text().splitlines():
            if z.startswith("v "):
                v.append(list(map(float, z.split()[1:])))
            elif z.startswith("f "):
                a = np.array(z.split()[1:], int) - 1
                if (a % 2 == 0).all():
                    q.append(a // 2)
        p = np.array(v).reshape(-1, 2, 3).mean(1)
        assert len(p) == J * (N + 1), (name, len(p), J)
        return p.reshape(J, N + 1, 3), np.array(q)


class Teil:
    """Eine Stoffbahn mit Zone je Ringreihe; sammelt Punkte, Dreiecke, UV."""

    def __init__(self, name):
        self.name = name
        self.v, self.f, self.uv, self.zone, self.vorl = [], [], [], [], []
        self.n = 0

    def anfuegen(self, sc, name, ringe, zone, vorlaeufig=None, weg=None, uvbreite=1.0, loch=None):
        """ringe (J, 49, 3); zone: Zahl oder Liste je Ringabstand (J-1); weg (J, 49) bool: Ecken, deren Vierecke entfallen."""
        ringe = np.asarray(ringe, float)
        p, q = sc.lofte(f"{self.name}_{name}", ringe)
        J = len(ringe)
        zone = np.broadcast_to(np.asarray(zone), (J - 1,)).copy()
        vorl = np.zeros(J - 1, bool) if vorlaeufig is None else np.broadcast_to(np.asarray(vorlaeufig), (J - 1,)).copy()
        # Vierecke je Reihe j, Spalte k: Ecken (j,k) (j,k+1) (j+1,k+1) (j+1,k) in Sculta-Reihenfolge prüfen, nicht annehmen.
        reihe = q.min(1) // (N + 1)
        spalte = q.min(1) % (N + 1)
        if weg is not None:
            behalten = ~weg.reshape(-1)[q].all(1)
            q, reihe, spalte = q[behalten], reihe[behalten], spalte[behalten]
        if loch is not None:   # Armloch: Vierecke, von denen eine Ecke im Loch liegt, entfallen
            behalten = ~loch.reshape(-1)[q].any(1)
            q, reihe, spalte = q[behalten], reihe[behalten], spalte[behalten]
        # Dreiecke aus den Vierecken (Diagonale wie kp1_bauen), Umlaufsinn nach außen
        tri = np.vstack([q[:, [0, 3, 1]], q[:, [1, 3, 2]]])
        tz, tv = np.concatenate([zone[reihe]] * 2), np.concatenate([vorl[reihe]] * 2)
        x = p.reshape(-1, 3)
        mitte = p.mean(1)                                   # (J, 3) Ringmitte
        aussen = (p - mitte[:, None]).reshape(-1, 3)
        nrm = np.cross(x[tri[:, 1]] - x[tri[:, 0]], x[tri[:, 2]] - x[tri[:, 0]])
        ref = aussen[tri].mean(1)
        # Zeilen, in denen der Ring entartet ist (Polspitze), fallen aus dem Vorzeichen heraus
        s = np.sign((nrm * ref).sum(1))
        if (s * np.linalg.norm(ref, axis=1)).sum() < 0:
            tri = tri[:, ::-1]
        # entartete Dreiecke (gleiche Punkte an den Polen) entfernen
        a, b, c = x[tri[:, 0]], x[tri[:, 1]], x[tri[:, 2]]
        gut = np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-6
        tri, tz, tv = tri[gut], tz[gut], tv[gut]
        # UV: u um den Umfang, v Bogenlänge entlang der Bahn in Metern (wie die Schuh- und Rockbahn im Spiel)
        bogen = np.vstack([np.zeros((1, N + 1)), np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=2), axis=0)]) / 1000.
        uv = np.stack([np.tile(np.arange(N + 1) / N * uvbreite, (J, 1)), bogen], 2).reshape(-1, 2)
        self.v.append(x)
        self.uv.append(uv)
        self.f.append(tri + self.n)
        self.zone.append(tz)
        self.vorl.append(tv)
        self.n += len(x)
        return p

    def fertig(self):
        return (np.vstack(self.v), np.vstack(self.f), np.vstack(self.uv), np.concatenate(self.zone), np.concatenate(self.vorl))


# ---------------------------------------------------------------- Gliedmaßen mit gespiegelter Körperhälfte
def gespiegelt(k, seite):
    """Linke Hälfte: Körper wie er ist; rechte: an der Mittelebene gespiegelt (Flächen umgedreht)."""
    if seite > 0:
        return k.v, k.f, k.w
    return k.v * [-1, 1, 1], k.f[:, ::-1], k.w


def spiegeln(p, seite):
    return p if seite > 0 else p * [-1, 1, 1]


def arm_ringe(k, seite, stationen_x, zug, tw):
    """Ringe senkrecht zur Armachse an den x-Stationen (linke Seite). zug: Zahl oder Liste je Station."""
    v, f, w = gespiegelt(k, seite)
    fa = f[v[f][:, :, 0].mean(1) > 100]      # alles außerhalb der Rumpffilterung (|x| < 104): Arm, ab 331 mm Hand
    sp = np.array([k.ort[n + ("_l" if seite > 0 else "_r")] for n in ("upperarm", "lowerarm", "hand")])
    sp[:, 0] = np.abs(sp[:, 0])
    out, zugl = [], np.broadcast_to(np.asarray(zug, float), (len(stationen_x),))
    for xs0, z in zip(stationen_x, zugl):
        # Nahe der Schulter sind die Armflächen nur teilweise da: Ring bei ARM_VOLL messen, dann nach innen schieben
        xs = max(xs0, ARM_VOLL)
        i = 0 if xs < sp[1, 0] else 1
        t = sp[i + 1] - sp[i]
        pos = sp[i] + t * ((xs - sp[i, 0]) / t[0])
        # Tangente am Gelenk mitteln
        if abs(xs - sp[1, 0]) < 20:
            t = sp[2] - sp[0]
        t = t / np.linalg.norm(t)
        wv = Z - (Z @ t) * t
        wv /= np.linalg.norm(wv)
        uv_ = np.cross(wv, t)
        h = huelle_ebene(v, fa, pos, t, uv_, wv)
        m2 = (h.min(0) + h.max(0)) / 2
        ring, _ = ring_aus_huelle(h, m2, pos, uv_, wv, z)
        out.append(spiegeln(ring + np.array([xs0 - xs, 0, 0]), seite))
    return np.array(out)


ARM_FLANSCH = (-12.0, -6.0)   # zwei Ringe vor dem Ärmelanfang, nach innen geschoben: sie decken den Rand des Armlochs


def armstationen(bis, flansch=True):
    """x-Stationen der Ärmelringe: am Oberarm (Schulter, Bizeps) alle 18 mm, danach alle 30 mm."""
    return ([ARM_ANFANG + d for d in ARM_FLANSCH if flansch] + [float(x) for x in np.arange(ARM_ANFANG, bis, 18.0) if x < 250]
            + [float(x) for x in np.arange(250 + 6, bis, 30.0)])


def armloch(ringe, k, zug, rand=2.5):
    """Maske (J, 49): Ecken eines Rumpfrings, die in der Armwurzel liegen (Abstand zur Armachse kleiner als Anfangsring plus rand)."""
    maske = np.zeros(ringe.shape[:2], bool)
    for s in (1, -1):
        ar = arm_ringe(k, s, [ARM_ANFANG + 18 * i for i in range(5)], zug, None)   # Armwurzel über 72 mm: der Rumpfring reicht bis x = RUMPF_X
        c = ar[0].mean(0)
        r = max(np.linalg.norm(a_[:, 1:] - c[1:], axis=1).max() for a_ in ar) + rand
        d = np.linalg.norm(ringe[:, :, 1:] - c[1:], axis=2)
        maske |= (d < r) & (ringe[:, :, 0] * s > 90)
    return maske


def bein_ringe(k, seite, ys, zug):
    v, f, w = gespiegelt(k, seite)
    fl = f[(v[f][:, :, 0].mean(1) > 0) & (v[f][:, :, 1].mean(1) < 420)]
    out = []
    for y, z in zip(ys, np.broadcast_to(np.asarray(zug, float), (len(ys),))):
        p = np.array([0., y, 0.])
        h = huelle_ebene(v, fl, p, Y, X, Z)
        m2 = (h.min(0) + h.max(0)) / 2
        ring, _ = ring_aus_huelle(h, m2, p, X, Z, z)
        out.append(spiegeln(ring, seite))
    return np.array(out)


def clip_oben(h, grenze):
    """Konvexes Vieleck (n, 2) auf Koordinate [1] <= grenze beschneiden."""
    aus = []
    for i in range(len(h)):
        a, b = h[i], h[(i + 1) % len(h)]
        ina, inb = a[1] <= grenze, b[1] <= grenze
        if ina:
            aus.append(a)
        if ina != inb:
            t = (grenze - a[1]) / (b[1] - a[1])
            aus.append(a + (b - a) * t)
    return np.array(aus)


def schuh_ringe(k, seite, m, schuh_oben, zug, stationen):
    """Schuh in Fußachse: Ringe senkrecht zur Linie Ferse-Zehe. Rückgabe Ringe (J, 49, 3) und weg (J, 49) (offene Oberkante)."""
    v, f, w = gespiegelt(k, seite)
    pu = m["punkte"]
    ferse = np.array(pu["ferse"]["l"] if seite > 0 else pu["ferse"]["r"], float)
    zehen = np.array(pu["zehen"]["l"] if seite > 0 else pu["zehen"]["r"], float)
    if seite < 0:
        ferse, zehen = ferse * [-1, 1, 1], zehen * [-1, 1, 1]
    r = zehen - ferse
    r[0] = 0
    r /= np.linalg.norm(r)
    hoch = np.array([0, r[2], -r[1]])
    fl = f[(v[f][:, :, 0].mean(1) > 0) & (v[f][:, :, 1].mean(1) < 125)]
    fu = v[np.unique(fl)]
    sohle = (fu[fu[:, 1] < 60] @ hoch).min()
    laenge = float(np.linalg.norm(zehen - ferse))
    # Oberkante: Ebene parallel zur Sohle, in Höhe schuh_oben über dem Knöchel (weltweit y = schuh_oben bei z des Knöchels)
    hc = np.array([0., schuh_oben, ferse[2] + 40]) @ hoch
    ring, weg = [], []
    for st in stationen:
        p = ferse + r * st
        h = huelle_ebene(v, fl, p, r, X, hoch)
        h = clip_oben(h, hc - 0.9 * zug)     # Kappe um die Zugabe tiefer, damit der Saum nach dem Versatz auf hc liegt
        m2 = (h.min(0) + h.max(0)) / 2
        rr, _ = ring_aus_huelle(h, m2, p, X, hoch, zug)
        # Strahlen, die auf der Kappe enden, entfallen später als Deckel; alle Punkte werden auf die Kappe geklemmt
        pts0 = np.stack([m2[0] + strahlen(h, m2, N) * SIN[:N], m2[1] + strahlen(h, m2, N) * COS[:N]], 1)
        auf = pts0[:, 1] > hc - 0.9 * zug - 1e-6
        auf = auf & np.roll(auf, 1) & np.roll(auf, -1)       # nur innere Deckelpunkte, die Randpunkte bleiben als Saum
        auf = np.append(auf, auf[0])
        rh = rr @ hoch
        rr = rr + np.where(rh > hc, (hc - rh), 0)[:, None] * hoch
        ring.append(rr)
        weg.append(auf)
    ring, weg = list(ring), list(weg)
    # Endkappen: Ring entartet auf die Ringmitte, einen Zug hinter bzw. vor dem Fuß
    ring.insert(0, np.tile(ring[0].mean(0) - r * zug, (N + 1, 1)))
    ring.append(np.tile(ring[-1].mean(0) + r * (zug + 1.0), (N + 1, 1)))
    weg = [np.zeros(N + 1, bool)] + weg + [np.zeros(N + 1, bool)]
    ring = np.array(ring)
    weg = np.array(weg)
    return np.array([spiegeln(x, seite) for x in ring]), weg, dict(sohle=float(sohle), kappe=float(hc), laenge=laenge)


# ---------------------------------------------------------------- Kleidungssatz
def bauen(exe, masse_pfad, ziel):
    m = json.loads(Path(masse_pfad).read_text(encoding="utf8"))
    kid = m["id"]
    k = Koerper(kid)
    ziel = Path(ziel)
    ziel.mkdir()
    sc = Sculta(exe, ziel)
    st = Schnittwerkzeug(k)
    pu = m["punkte"]
    C = np.array([0., -20.])             # gemeinsame Rockachse (x, z)
    bund_y, bauch_y, huefte_y, schritt_y = (pu[n]["y"] for n in ("taille", "bauch", "huefte", "schritt"))
    hals_y = pu["hals"]["y"]
    schuh_oben = m["startwerte_aus_menschenhoehen"]["schuh_oben"]
    saum = schuh_oben + SAUM_UEBER_SCHUH
    hemdsaum = saum + HEMD_KUERZER
    ausschnitt_y = hals_y - 20           # oberer Rand des Wollmieders (Halsausschnitt)
    kragen_y = hals_y + 6                # oberer Rand des Hemdes
    teile = {}
    daten = {"id": kid, "einheit": "mm", "masse": dict(bund_y=bund_y, bauch_y=bauch_y, huefte_y=huefte_y, schritt_y=schritt_y, hals_y=hals_y,
             schuh_oben=schuh_oben, saum=saum, hemdsaum=hemdsaum, ausschnitt_y=ausschnitt_y, kragen_y=kragen_y), "zugaben": ZUG, "teile": {}}

    def rumpfring(y, zug):
        h = st.rumpf(y)
        ring, r = ring_aus_huelle(h, C, np.array([0., y, 0.]), X, Z, zug)
        return ring, r

    def rock_ringe(ys, zug, weitung, oben_y):
        """Rock hängt von der Hüfte: Halbmesser nie kleiner als darüber (Hülle plus Zugabe), unter der Hüfte langsame Aufweitung."""
        rs, hoehe = [], None
        for y in ys:
            h = st.rumpf(y)
            r = radien(h, C, zug)
            rs.append(r)
        rs = np.array(rs)
        rs = np.maximum.accumulate(rs, axis=0)           # Stoff fällt: nie enger als darüber
        t = glatt((huefte_y - np.array(ys)) / (huefte_y - ys[-1]))
        rs = rs + weitung * t[:, None]
        ringe = []
        for y, r in zip(ys, rs):
            q = np.stack([C[0] + r * SIN, C[1] + r * COS], 1)
            ringe.append(zu3(q, np.array([0., y, 0.]), X, Z))
        return np.array(ringe)

    # ---------------------------------------------------- Schuhe
    sch = Teil("schuhe")
    stationen = [1.5, 8, 20, 36, 56, 78, 100, 120, 136, 146, 152]
    seiten = {}
    for s, nm in ((1, "l"), (-1, "r")):
        rr, weg, info = schuh_ringe(k, s, m, schuh_oben, ZUG["schuh"], stationen)
        sch.anfuegen(sc, nm, rr, 3, loch=weg)
        seiten[nm] = info
    daten["schuh_info"] = seiten
    teile["schuhe"] = sch

    # ---------------------------------------------------- Strümpfe
    sm = Teil("struempfe")
    ys = list(np.arange(57, 206, 20.0))
    for s, nm in ((1, "l"), (-1, "r")):
        sm.anfuegen(sc, nm, bein_ringe(k, s, ys, ZUG["strumpf"]), 7)
    teile["struempfe"] = sm

    # Ringhöhen des Rocks; Hemdrock und Kleidrock teilen sie
    rock_y = [bund_y, bund_y - 20] + [y for y in [bund_y - 50, bauch_y, bauch_y - 18, bauch_y - 36, bauch_y - 56, huefte_y + 12, huefte_y - 15, huefte_y - 50, schritt_y - 12,
                                                  300, 250, 200, 150, 110] if y > saum + 8] + [saum]
    rock_y = sorted(set(round(y, 3) for y in rock_y), reverse=True)
    # ---------------------------------------------------- Hemd (Langhemd mit Ärmeln und Bündchen, Kragen vorläufig)
    hm = Teil("hemd")
    mieder_y = list(np.arange(ausschnitt_y, 705., -7.6)) + list(np.linspace(705., bund_y, 4))   # dicht an der Armwurzel, gleiche Höhen wie das Mieder des Kleides
    kragen_ys = [kragen_y, kragen_y - 8.7, kragen_y - 17.4]            # Kragen (vorläufig, über hals_y gesteuert)
    ys = kragen_ys + mieder_y[:4]                                       # Kragen und Schulter; darunter verdeckt das Mieder
    kr = glatt((np.array(ys) - (hals_y - 12)) / 18)                     # Kragen steht um bis zu 3 mm ab
    zug = ZUG["hemd"] + 3.0 * kr
    rs = np.array([radien(st.rumpf(y), C, z) for y, z in zip(ys, zug)])
    ringe = np.array([zu3(np.stack([C[0] + r * SIN, C[1] + r * COS], 1), np.array([0., y, 0.]), X, Z) for y, r in zip(ys, rs)])
    hm.anfuegen(sc, "kragen", ringe, 6, vorlaeufig=np.array(ys[1:]) > hals_y - 14, loch=armloch(ringe, k, 0.0, rand=LOCH_RAND))
    # Hemdrock: hängt vom Bund, Halbmesser nie kleiner als darüber, unter der Hüfte halb so weit aufgeweitet wie das Kleid
    ys = [bund_y] + [y for y in rock_y[1:] if y > hemdsaum] + [hemdsaum]
    rs = np.array([radien(st.rumpf(y), C, ZUG["hemd_rock"]) for y in ys])
    rs = np.maximum.accumulate(rs, axis=0)
    t = glatt((huefte_y - np.array(ys)) / (huefte_y - ys[-1]))
    rs = rs + 0.5 * ROCK_WEITUNG * t[:, None]
    ringe = np.array([zu3(np.stack([C[0] + r * SIN, C[1] + r * COS], 1), np.array([0., y, 0.]), X, Z) for y, r in zip(ys, rs)])
    hm.anfuegen(sc, "rock", ringe, 5)
    # Ärmel: Hemdärmel bis zum Handgelenk, letzte 14 mm Bündchen
    hand_x = k.ort["hand_l"][0] + 4
    xs = armstationen(hand_x - 24, flansch=False) + [hand_x - 14, hand_x]
    zg = [ZUG["hemd_aermel"]] * (len(xs) - 2) + [ZUG["buendchen"] + 0.6, ZUG["buendchen"]]
    for s, nm in ((1, "l"), (-1, "r")):
        ar = arm_ringe(k, s, xs, zg, None)
        zo = np.full(len(xs) - 1, 6)
        hm.anfuegen(sc, "arm_" + nm, ar, zo)
    teile["hemd"] = hm

    # ---------------------------------------------------- Kleid: Mieder mit Wollärmeln und Rock
    kl = Teil("kleid")
    ringe = np.array([rumpfring(y, ZUG["kleid"])[0] for y in mieder_y])
    kl.anfuegen(sc, "mieder", ringe, 1, loch=armloch(ringe, k, 0.0, rand=LOCH_RAND))
    # Rock: Lederriemen 20 mm unter dem Bund, dann Bauch, Hüfte, Saum
    ringe = rock_ringe(rock_y, ZUG["kleid"], ROCK_WEITUNG, bund_y)
    zone = np.full(len(rock_y) - 1, 2)
    zone[0] = 8
    kl.anfuegen(sc, "rock", ringe, zone)
    kleid_rock = ringe
    # Ärmel aus Wolle bis AERMEL_KUERZER vor dem Bündchen
    ende_x = hand_x - 14 - AERMEL_KUERZER
    xs = armstationen(ende_x - 8) + [ende_x]
    zg = [ZUG["kleid_aermel"]] * (len(xs) - 1) + [ZUG["kleid_aermel"] - 1.0]
    zg[0] += 3.0
    zg[1] += 1.5
    for s, nm in ((1, "l"), (-1, "r")):
        kl.anfuegen(sc, "arm_" + nm, arm_ringe(k, s, xs, zg, None), 1)
    teile["kleid"] = kl

    # ---------------------------------------------------- Haube (vorläufig, über Maße gesteuert)
    hb = Teil("haube")
    ges, ohr = pu["gesicht"], pu["ohr"]
    hem_vorn = ges["stirn"][1] + 12.0
    hem_seite = ohr["l"]["unten"][1] - 8.0
    hem_hinten = pu["kinn"]["unten"][1] + 4.0
    scheitel = pu["scheitel"]["ort"][1]
    hm2 = np.array([pu["kopfumfang_groesster_ueber_den_augen"]["mitte"][0], pu["kopfumfang_groesster_ueber_den_augen"]["mitte"][2]])
    grid = np.arange(hem_hinten - 6, scheitel + 0.1, 3.0)
    gr = []
    for y in grid:
        h = huelle_ebene(k.kv, k.kf, np.array([0., y, 0.]), Y, X, Z)
        gr.append(radien(h, hm2) if h is not None else np.zeros(N + 1))
    gr = np.array(gr)
    gr[:, N] = gr[:, 0]
    gr[~np.isfinite(gr)] = 0
    c = COS
    hem = np.where(c >= 0, hem_seite + (hem_vorn - hem_seite) * c ** 2, hem_seite + (hem_hinten - hem_seite) * np.abs(c) ** 0.8)
    top = scheitel + ZUG["haube"]
    fs = list(np.linspace(0, .96, 12)) + [1.0]
    df = fs[1] - fs[0]
    ringe = []
    for fi in fs:
        y = hem + (top - hem) * fi
        fenster = (top - hem) * df + 3.0                  # senkrechte Hüllung: größter Halbmesser im Bereich der Nachbarringe
        rad = np.array([gr[np.abs(grid - yy) <= fenster[i], i].max() if (np.abs(grid - yy) <= fenster[i]).any() else 0. for i, yy in enumerate(y)])
        rad = rad + ZUG["haube"]
        if fi >= 1.0:
            rad = np.full(N + 1, 0.0002)
        q = np.stack([hm2[0] + rad * SIN, y, hm2[1] + rad * COS], 1)
        ringe.append(q)
    hb.anfuegen(sc, "kappe", np.array(ringe), 4, vorlaeufig=True)
    daten["haube"] = dict(hem_vorn=hem_vorn, hem_seite=hem_seite, hem_hinten=hem_hinten, scheitel=scheitel)
    teile["haube"] = hb

    arr = {}
    for nm, t in teile.items():
        v, f, uv, zone, vorl = t.fertig()
        arr.update({f"{nm}_v": v, f"{nm}_f": f, f"{nm}_uv": uv, f"{nm}_zone": zone, f"{nm}_vorl": vorl})
        daten["teile"][nm] = dict(punkte=len(v), dreiecke=len(f), zonen=sorted(set(map(int, zone))), vorlaeufig_dreiecke=int(vorl.sum()))
    np.savez_compressed(ziel / "teile.npz", **arr)
    (ziel / "teile.json").write_text(json.dumps(daten, indent=1, default=float), encoding="utf8")
    return daten


if __name__ == "__main__":
    exe, masse, ziel = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:4]
    assert all(Path(p).is_absolute() for p in (exe, masse, ziel))
    d = bauen(exe, masse, ziel)
    for n, t in d["teile"].items():
        print(n, t["punkte"], "Punkte", t["dreiecke"], "Dreiecke")
