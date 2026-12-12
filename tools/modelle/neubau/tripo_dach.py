"""Tripo-Strohdach auf unser Zeilenhaus (Haeuser-Plan 06.12.2026, PR 1 „Pilot“): Hautuebertrag.

Die Strohflaeche des Tripo-Hauses (Rohdatei `f_g6_stroh_A_roh.glb`, Task 01a245a7-920b-7860-a0be-0e858b9ad244, nur gelesen,
nie veraendert) wird je Dachseite auf eine Ebene gefittet. Jede Ecke bekommt (s entlang der Traufe, q hangaufwaerts, h Abstand
zur Ebene) und wird auf der Dachseite des Zielmoduls mit s*kL, q*kR und h neu gesetzt: gleiche Ecken, gleiche UV, gleiche Textur,
gleiche Dreieckszahl; die Neigung ist die unseres Hauses, die Traufe gerade, die Firsthoehe unsere. Es wird NICHT zerschnitten
(Versuch Bausatz: Fransen, Durchstoesse); nur die Auswahl der Dreiecke (Stroh gegen Wand, Firstbalken, Schornstein, Unterseite)
schneidet das Netz an den Dreiecksgrenzen.

    blender -b --python tools/modelle/neubau/tripo_dach.py -- --quelle=<glb> [--satz=mensch_s1] [--modul=k_g6] [--bilder=<ordner>]
"""
import math
import os
import sys

import numpy as np

# Auswahl der Strohdreiecke je Dachseite (Masse im Rohmassstab: Haus ca. 0,82 breit; Quelle liegt als 1-Einheiten-Haus vor)
Q_FIRST = -0.12        # hoeher hangaufwaerts: Firstbalken, Firstziegel, Schornstein (Tripo-Eigenbau, ersetzt durch unsere Firstkappe)
S_WINDBRETT = 0.39     # |s| darueber: graue Dreiecke sind das Windbrett des Ortgangs
SAT_GRAU = 0.25        # Texturfarbe unter dieser Saettigung = Holz oder Stein, kein Stroh
RAND_SENKE, RAND_TRAUFE, RAND_ORTGANG = 0.20, 0.45, 0.30   # Meter
H_MAX = 0.22           # hoechste Halme ueber der Deckungsebene (m); darueber spiesst es am First und an den Giebelspitzen
H_UNTEN = -0.045       # Dreiecke tiefer als das Strohfell gehoeren zu Wand und Unterseite
H_OBEN = 0.12          # hoeher: Firstbalken und Schornstein


def lade_roh(pfad):
    """Rohnetz der Tripo-Datei als Zahlenfelder: ecken (n,3), dreiecke (m,3), uv (m,3,2) je Dreiecksecke."""
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=pfad)
    o = [x for x in bpy.data.objects if x.type == "MESH"][0]
    m = o.data
    v = np.array([c.co[:] for c in m.vertices], dtype=float)
    f = np.array([p.vertices[:] for p in m.polygons], dtype=int)
    uv = np.zeros((len(m.loops), 2)); m.uv_layers[0].data.foreach_get("uv", uv.ravel())
    bild = None
    for mat in m.materials:
        for nk in mat.node_tree.nodes:
            if nk.type == "TEX_IMAGE": bild = nk.image
    bpy.data.objects.remove(o, do_unlink=True)     # nur gelesen, nicht in der Szene lassen
    return v, f, uv.reshape(-1, 3, 2), bild


def dreiecksdaten(v, f):
    p = v[f]
    n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
    a = np.linalg.norm(n, axis=1) / 2
    n = n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
    return p, p.mean(1), n, a


def ebene_fitten(c, n, seite):
    """Ebene der Dachseite (seite = +1 oder -1 in x): z = a + b*x + c*y, robust (Ausreisser fallen iterativ weg)."""
    sel = (seite * c[:, 0] > 0.04) & (c[:, 2] > -0.12) & (n[:, 2] > 0.3) & (seite * n[:, 0] > 0.2)
    x = c[sel]
    keep = np.ones(len(x), bool)
    for _ in range(10):
        m = np.c_[x[keep, 0], x[keep, 1], np.ones(keep.sum())]
        k = np.linalg.lstsq(m, x[keep, 2], rcond=None)[0]
        r = x[:, 2] - (k[0] * x[:, 0] + k[1] * x[:, 1] + k[2])
        keep = np.abs(r) < max(0.03, 2 * r[keep].std())
    return k      # z = k0*x + k1*y + k2


def rahmen(k, seite):
    """Orthonormaler Rahmen der Dachseite: n (Normale, nach oben), e (entlang der Traufe), u (hangaufwaerts), o (Punkt auf der Ebene)."""
    n = np.array([-k[0], -k[1], 1.0]); n /= np.linalg.norm(n)
    e = np.cross(np.array([0, 0, 1.0]), n)           # waagerecht entlang der Traufe
    e /= np.linalg.norm(e)
    u = np.cross(n, e)                               # in der Ebene, hangaufwaerts (z waechst)
    if u[2] < 0: u = -u
    # (e, u, n) ist rechtshaendig: Seite +x hat e = +y (wie das Ziel: entlang +y), Seite -x hat e = -y (Ziel: entlang -y)
    o = np.array([0.0, 0.0, k[2]])
    return n, e, u, o


def bild_farben(bild):
    import bpy
    w, h = bild.size
    px = np.empty(w * h * 4, dtype=np.float32); bild.pixels.foreach_get(px)
    return px.reshape(h, w, 4)[..., :3]


def strohdreiecke(v, f, uv, px, seite):
    """Indizes der Strohdreiecke einer Dachseite (seite = +1/-1 in x) und ihr Rahmen. Auswahl: alle drei Ecken im Fell der Ebene
    (H_UNTEN..H_OBEN), Oberseite (Normale nicht nach unten), unterhalb des Firstbalkens, ohne graue Dreiecke am Windbrett und am Schornstein."""
    p, c, n, a = dreiecksdaten(v, f)
    k = ebene_fitten(c, n, seite)
    nn, e, u, o = rahmen(k, seite)
    hv = (p - o) @ nn
    q = (c - o) @ u
    s = (c - o) @ e
    dn = n @ nn
    h_, w_ = px.shape[:2]
    uc = uv.mean(1)
    col = px[np.clip((uc[:, 1] * h_).astype(int), 0, h_ - 1), np.clip((uc[:, 0] * w_).astype(int), 0, w_ - 1)]
    sat = (col.max(1) - col.min(1)) / np.maximum(col.max(1), 1e-3)
    grau = sat < SAT_GRAU
    sel = ((seite * c[:, 0] > 0) & (hv.min(1) > H_UNTEN - 0.03) & (hv.max(1) < H_OBEN) & (dn > -0.2) & (q < Q_FIRST)
           & ~(grau & (np.abs(s) > S_WINDBRETT)) & ~(grau & (q > -0.2) & (np.abs(s) > 0.08)))
    return np.where(sel)[0], (k, nn, e, u, o)


def uebertragen(v, f, uv, idx, rahmen_, ziel, dick):
    """Hautuebertrag einer Dachseite: Ecken der Dreiecke `idx` -> Ecken im Modulrahmen. ziel = (fuss, entlang, hang, laenge, breite_hang).
    Rueckgabe: ecken_neu (m,3), dreiecke (t,3) neu nummeriert, uv (t,3,2), Kennzahlen."""
    from mathutils import Vector
    k, nn, e, u, o = rahmen_
    fuss, entlang, hang, laenge, breite = [np.array(x[:], float) if hasattr(x, "__getitem__") and not isinstance(x, (int, float)) else x for x in ziel]
    entlang = entlang / np.linalg.norm(entlang); hang = hang / np.linalg.norm(hang)
    normale = np.cross(entlang, hang); normale /= np.linalg.norm(normale)
    if normale[2] < 0: normale = -normale
    benutzt, neu_f = np.unique(f[idx].ravel(), return_inverse=True)
    neu_f = neu_f.reshape(-1, 3)
    d = v[benutzt] - o
    s, q, h = d @ e, d @ u, d @ nn
    s0, s1, q0, q1 = s.min(), s.max(), q.min(), q.max()
    kl_m, kr_m = laenge / (s1 - s0), breite / (q1 - q0)       # Meter je Quelleinheit entlang und hangaufwaerts
    mass = math.sqrt(kl_m * kr_m)                              # Massstab der Dicke (h): geometrisches Mittel
    sn, qn, hn = (s - s0) * kl_m, (q - q0) * kr_m, h * mass
    # Traufe und Ortgang: das Stroh haengt am Rand ueber die Bohlenkante (sonst sieht man dort die Bohlen, Pruefer 06.12.2026): die Ecken
    # nahe dem Rand sinken bis zu RAND_SENKE ab, quadratisch zum Rand hin; Dreiecke und UV bleiben
    d_tr = np.clip(1 - qn / RAND_TRAUFE, 0, 1) ** 2
    d_og = np.maximum(np.clip(1 - sn / RAND_ORTGANG, 0, 1), np.clip(1 - (laenge - sn) / RAND_ORTGANG, 0, 1)) ** 2
    hn = hn - RAND_SENKE * np.maximum(d_tr, d_og)
    h_min = -dick + 0.05
    geklemmt = int((hn < h_min).sum())
    hn = np.maximum(hn, h_min)
    hn = np.minimum(hn, H_MAX)
    pos = fuss + np.outer(sn, entlang) + np.outer(qn, hang) + np.outer(hn, normale)
    kenn = dict(kL=kl_m / mass, kR=kr_m / mass, mass=mass, geklemmt_unten=geklemmt, dreiecke=len(idx), ecken=len(benutzt),
                s_ausdehnung=s1 - s0, q_ausdehnung=q1 - q0)
    return pos, neu_f, uv[idx], kenn


def netz_bauen(name, pos, tri, uv, ao=None):
    import bpy
    me = bpy.data.meshes.new(name)
    me.from_pydata(pos.tolist(), [], tri.tolist())
    me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.reshape(-1).astype(np.float32))
    me.update()
    if ao is not None:
        ca = me.color_attributes.new("AO", "FLOAT_COLOR", "CORNER")
        cols = np.repeat(ao[tri.ravel()][:, None], 4, axis=1); cols[:, 3] = 1.0
        ca.data.foreach_set("color", cols.reshape(-1).astype(np.float32))
    for pl in me.polygons: pl.use_smooth = True
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


HIER = os.path.dirname(os.path.abspath(__file__))
WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(HIER)))
ZIEL_GLB = os.path.join(WURZEL, "game", "assets", "modelle", "gebaeude", "zeilen")
ZIEL_TEX = os.path.join(WURZEL, "game", "assets", "texturen", "neubau")
KAPPE_FENSTER = None     # (u0, u1, v0, v1) im Strohbereich der Tripo-Textur; main() sucht das strohigste Fenster
QUELLE = "/home/claude/archiv/strohdach_quellen_0612/c_f_g6_stroh_A_roh.glb"
BAUM = {"k_g6": 6}          # Pilot: Modul -> Breite (nur k_g6 im Satz mensch_s1)


def dach_bauen(satz, modul, quelle, ausgabe=True):
    """Baut das Tripo-Dach fuer ein Giebelmodul im Rahmen des Moduls. Rueckgabe: Objekt, Kennzahlen je Seite."""
    import bpy
    sys.path.insert(0, HIER)
    import zeile_module as Z
    v, f, uv, bild = lade_roh(quelle)
    px = bild_farben(bild)
    Z.stil(satz)
    w = BAUM[modul]
    seiten = {sd: (fuss, entlang, hang, laenge, breite) for sd, fuss, entlang, hang, laenge, breite in Z.giebel_dach_seiten(w)}
    dick = Z.S["dick"]
    alle_pos, alle_tri, alle_uv, kenn = [], [], [], {}
    versatz = 0
    geklemmt_x = 0
    for sd in (-1, 1):
        idx, fr = strohdreiecke(v, f, uv, px, sd)
        pos, tri, u2, kn = uebertragen(v, f, uv, idx, fr, seiten[sd], dick)
        # Traufe liegt an der Parzellengrenze: nichts ueber x = 0.03 .. w - 0.03 hinaus (Nachbarhaus, Traufgasse)
        zu_weit = (pos[:, 0] < 0.03) | (pos[:, 0] > w - 0.03)
        geklemmt_x += int(zu_weit.sum())
        pos[:, 0] = np.clip(pos[:, 0], 0.03, w - 0.03)
        kn["geklemmt_x"] = int(zu_weit.sum())
        kenn[sd] = kn
        alle_pos.append(pos); alle_tri.append(tri + versatz); alle_uv.append(u2)
        versatz += len(pos)
    pos = np.vstack(alle_pos); tri = np.vstack(alle_tri); uvs = np.vstack(alle_uv)
    return pos, tri, uvs, kenn, bild


def aufraeumen():
    import bpy
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)


def ao_aus_pos(pos, tri):
    """Weiche Verdeckung je Ecke aus der Hoehe ueber der tiefsten Nachbarschaft: Hoehlungen im Stroh dunkler (0,72..1)."""
    z = pos[:, 2]
    # lokale Hoehe gegen Mittelwert ueber ein grobes Raster (x,y)
    key = (np.floor(pos[:, 0] / 0.6).astype(int) * 1000 + np.floor(pos[:, 1] / 0.6).astype(int))
    mit = {}
    for kk in np.unique(key): mit[kk] = np.percentile(z[key == kk], 20)
    rel = z - np.array([mit[kk] for kk in key])
    return np.clip(0.72 + 0.28 * np.clip(rel / 0.35, 0, 1), 0.72, 1.0)


def exportieren(objekte, datei):
    import bpy
    bpy.ops.object.select_all(action="DESELECT")
    for o in objekte: o.select_set(True)
    os.makedirs(os.path.dirname(datei), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=datei, export_format="GLB", use_selection=True, export_yup=True, export_apply=True,
                              export_texcoords=True, export_normals=True, export_vertex_color="ACTIVE", export_all_vertex_colors=False,
                              export_image_format="NONE", export_materials="EXPORT", export_extras=False, export_cameras=False, export_lights=False)
    print("geschrieben", datei, os.path.getsize(datei), "Bytes")


def strohfenster(px, breite=0.3, hoehe=0.045, raster=0.01):
    """Fenster (u0, u1, v0, v1) der Tripo-Textur mit dem wenigsten Grau (Stein, Holz) und der groessten Saettigung: fuer die Firstkappe."""
    h, w = px.shape[:2]
    sat = (px.max(2) - px.min(2)) / np.maximum(px.max(2), 1e-3)
    grau = ((sat < 0.45) | (px.max(2) < 0.38)).astype(float)      # Grau, Stein, Holz und dunkle Zellen
    best = None
    for v0 in np.arange(0.0, 1.0 - hoehe, raster):
        for u0 in np.arange(0.0, 1.0 - breite, raster):
            a = grau[int(v0 * h):int((v0 + hoehe) * h), int(u0 * w):int((u0 + breite) * w)].mean()
            if best is None or a < best[0]: best = (a, u0, v0)
    a, u0, v0 = best
    print("Strohfenster Grauanteil", round(float(a), 4))
    return (u0, u0 + breite, v0, v0 + hoehe)


def kappe_bauen(w, modul_stil, u0=0.20, u1=0.70, v0=0.935, v1=0.99, segment=0.6):
    u0, u1, v0, v1 = KAPPE_FENSTER or (u0, u1, v0, v1)
    """Firstkappe aus Stroh (Ersatz fuer Firstbalken und Schornstein des Tripo-Hauses): ein Wulstprofil ueber dem First, an der Naht
    beider Dachseiten, mit einem Ausschnitt aus der Tripo-Textur (Strohrand). Rueckgabe: pos, tri, uv je Ecke (t,3,2)."""
    Z = modul_stil
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    tg = Z.S["tg"]
    zf = Z.S["z_traufe"] + (w / 2 - Z.EIN) * tg + Z.S["dick"] / math.cos(math.radians(Z.S["neig_g"]))
    prof = [(-0.46, -0.46 * tg - 0.04), (-0.26, -0.26 * tg + 0.07), (0.0, 0.20), (0.26, -0.26 * tg + 0.07), (0.46, -0.46 * tg - 0.04)]
    n = max(1, int(round((y1 - y0) / segment)))
    ys = [y0 + (y1 - y0) * k / n for k in range(n + 1)]
    pos, uv = [], []
    for ky, y in enumerate(ys):
        for kp, (dx, dz) in enumerate(prof):
            jit = 0.03 * math.sin(ky * 2.1 + kp * 1.3) if 0 < kp < 4 else 0.0
            pos.append((w / 2 + dx, y, zf + dz + jit))
            uv.append((u0 + (u1 - u0) * ky / n, v0 + (v1 - v0) * kp / (len(prof) - 1)))
    tri, tuv = [], []
    m = len(prof)
    for ky in range(n):
        for kp in range(m - 1):
            a, b, c, d = ky * m + kp, ky * m + kp + 1, (ky + 1) * m + kp + 1, (ky + 1) * m + kp
            # Normale nach oben (Profil quer = +x, laengs = +y): (b-a) x (c-a) zeigt nach +z; falsch herum gaben Licht und Schnee ein dunkles Band am First
            tri += [(a, c, d), (a, b, c)]
    # Stirnflaechen als Faecher zum Mittelpunkt (unter dem First)
    for ky, richtung in ((0, -1), (n, 1)):
        mitte = len(pos); pos.append((w / 2, ys[ky], zf - 0.15)); uv.append((u0, (v0 + v1) / 2))
        for kp in range(m - 1):
            a, b = ky * m + kp, ky * m + kp + 1
            tri.append((a, mitte, b) if richtung < 0 else (a, b, mitte))
    pos = np.array(pos); tri = np.array(tri); uv = np.array(uv)
    return pos, tri, uv[tri]


def ecken_lesen(obj):
    """Ecken, Dreiecke und UV je Dreiecksecke eines Netzes (nach Decimate)."""
    me = obj.data
    me.calc_loop_triangles()
    pos = np.array([c.co[:] for c in me.vertices])
    tri = np.array([t.vertices[:] for t in me.loop_triangles])
    uv = np.zeros((len(me.loops), 2)); me.uv_layers[0].data.foreach_get("uv", uv.ravel())
    luv = np.array([[uv[l] for l in t.loops] for t in me.loop_triangles])
    return pos, tri, luv


def zusammen(*teile):
    pos, tri, uv, v0 = [], [], [], 0
    for p, t, u in teile:
        pos.append(p); tri.append(t + v0); uv.append(u); v0 += len(p)
    return np.vstack(pos), np.vstack(tri), np.vstack(uv)


def main():
    import bpy
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    quelle = opt.get("quelle", QUELLE)
    pos, tri, uvs, kenn, bild = dach_bauen(satz, modul, quelle)
    aufraeumen()
    for sd, kn in kenn.items(): print("SEITE", sd, {k: (round(float(x), 3) if isinstance(x, float) else x) for k, x in kn.items()})
    print("DREIECKE Ziel", len(tri))
    import zeile_module as Z
    Z.stil(satz)
    global KAPPE_FENSTER
    px = bild_farben(bild)
    KAPPE_FENSTER = strohfenster(px)
    print("KAPPE_FENSTER", KAPPE_FENSTER)
    kappe = kappe_bauen(BAUM[modul], Z)
    # Fernstufe (Zoom > 60): halbe Dreieckszahl durch Zusammenfallen der Kanten (UV bleiben)
    tmp = netz_bauen("tmp", pos, tri, uvs)
    md = tmp.modifiers.new("Halbieren", "DECIMATE"); md.ratio = 0.5
    bpy.context.view_layer.objects.active = tmp
    bpy.ops.object.modifier_apply(modifier="Halbieren")
    fp, ft, fu = ecken_lesen(tmp)
    print("DREIECKE fern", len(ft), "Kappe", len(kappe[1]))
    bpy.data.objects.remove(tmp, do_unlink=True)
    mat = bpy.data.materials.new("Strohdach")
    ob = []
    for name, teile in ((f"{modul}_dach", (( pos, tri, uvs), kappe)), (f"{modul}_dach_fern", ((fp, ft, fu), kappe))):
        p, t, u = zusammen(*teile)
        o = netz_bauen(name, p, t, u, ao_aus_pos(p, t))
        o.data.materials.append(mat)
        ob.append(o)
    if opt.get("ohne-export") is None:
        exportieren(ob, os.path.join(ZIEL_GLB, f"strohdach_{satz}.glb"))
    return ob, bild


if __name__ == "__main__":
    main()
