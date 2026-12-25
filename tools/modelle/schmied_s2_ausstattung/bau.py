"""Aus den Sculta-Formen und den Requisiten die Ausstattung bauen: UV, Stoffnamen, Laternenscheiben, Lichter, ein GLB.
Aufruf: blender -b --factory-startup -t 4 --python-exit-code 1 -P bau.py -- <formordner> <game/assets/modelle> <ziel.glb>
Netze: Ausstattung_Halle, Ausstattung_Fluegel, Ausstattung_Griff, Ausstattung_Riemen (alle unter Raum_Werk), Blasebalg_Klein, Blasebalg_Gross, Schuerzen
(ersetzen im Spiel die alten Netze). Der Riemen hat seinen Ursprung im Aufhaengepunkt am Hebel (drehpunkt), damit das Spiel ihn kippen kann.
Die Stoffe des Raums stehen hier nur als Platzhalter mit ihrem Namen; das Spiel setzt die Stoffe aus dem Raum ein."""
import json
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FORM, MODELLE, ZIEL = [Path(a) for a in sys.argv[sys.argv.index('--') + 1:][:3]]
INFO = json.loads((FORM / 'teile.json').read_text(encoding='utf-8'))
R = random.Random(2512)
BODEN = 0.314
bpy.ops.wm.read_factory_settings(use_empty=True)

# Bereiche im Sammelbild (u0, v0, breit, hoch), v = 0 ist unten
BILD = {'schaufel': (0, .5, .5, .5), 'sortierbord': (.5, .5, .5, .5), 'faltenbalg': (0, 0, .5, .5), 'Leder': (.5, .25, .5, .25),
        'Kohle': (.5, .125, .125, .125), 'Brocken': (.5, 0, .125, .125), 'Luppe': (.625, .125, .125, .125),
        'Wasser': (.625, 0, .125, .125), 'Klinge': (.75, 0, .25, .25)}
STOFF = {'Eiche': 'Schmied_Eiche', 'Dielen': 'Schmied_Dielen', 'Eisen': 'Eisen', 'Glut': 'Glut'}
SAMMEL = 'schmied_sammelbild'
NETZE = ('Halle', 'Fluegel', 'BalgKlein', 'BalgGross', 'Schuerzen', 'Griff', 'Riemen')
NAMEN = {'Halle': 'Ausstattung_Halle', 'Fluegel': 'Ausstattung_Fluegel', 'BalgKlein': 'Blasebalg_Klein', 'BalgGross': 'Blasebalg_Gross', 'Schuerzen': 'Schuerzen',
         'Griff': 'Ausstattung_Griff', 'Riemen': 'Ausstattung_Riemen'}

netz = {k: [] for k in NETZE}          # je Netz: (Ecken n x 3 x 3 in Spielkoordinaten, UV n x 3 x 2, Stoffname)


def spiel(v):
    return (v[0], v[2], -v[1])


def laden(datei):
    """Alle Netze einer GLB in Spielkoordinaten: (Name, Ecken V, Dreiecke F, UV je Ecke, Stoffname je Dreieck)."""
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(datei), merge_vertices=True)
    neu = [o for o in bpy.data.objects if o not in vorher]
    bpy.context.view_layer.update()
    erg = []
    for o in neu:
        if o.type != 'MESH':
            continue
        me, W = o.data, o.matrix_world
        me.calc_loop_triangles()
        V = np.array([spiel(W @ v.co) for v in me.vertices])
        F = np.array([t.vertices for t in me.loop_triangles])
        uv = me.uv_layers.active
        U = np.array([[uv.uv[i].vector for i in t.loops] for t in me.loop_triangles]) if uv else np.zeros((len(F), 3, 2))
        M = [me.materials[t.material_index].name.split('.')[0] if me.materials else '' for t in me.loop_triangles]
        erg.append((o.name.split('.')[0], V, F, U, M))
    for o in neu:
        bpy.data.objects.remove(o, do_unlink=True)
    return erg


def reduzieren(datei, dreiecke):
    """Requisit laden und auf etwa so viele Dreiecke verringern (Nahtkanten bleiben, UV werden mitgefuehrt)."""
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(datei), merge_vertices=True)
    neu = [o for o in bpy.data.objects if o not in vorher]
    bpy.context.view_layer.update()
    o = next(o for o in neu if o.type == 'MESH')
    o.data.calc_loop_triangles()
    jetzt = len(o.data.loop_triangles)
    mod = o.modifiers.new('weniger', 'DECIMATE')
    mod.ratio = min(1.0, dreiecke / jetzt)
    mod.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
    me.calc_loop_triangles()
    W = o.matrix_world
    V = np.array([spiel(W @ v.co) for v in me.vertices])
    F = np.array([t.vertices for t in me.loop_triangles])
    uv = me.uv_layers.active
    U = np.array([[uv.uv[i].vector for i in t.loops] for t in me.loop_triangles])
    for x in neu:
        bpy.data.objects.remove(x, do_unlink=True)
    print('REQUISIT', datei.name, jetzt, '->', len(F))
    return V, F, U


def normalen(V, F):
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def achsen(V):
    """Hauptachsen eines Koerpers, laengste zuerst."""
    Q = V - V.mean(0)
    _, e = np.linalg.eigh(Q.T @ Q)
    return e[:, 2], e[:, 1], e[:, 0]


def in_bereich(uv, name, rand=0.004):
    u0, v0, b, h = BILD[name]
    return np.stack((u0 + rand + np.clip(uv[..., 0], 0, 1) * (b - 2 * rand), v0 + rand + np.clip(uv[..., 1], 0, 1) * (h - 2 * rand)), -1)


def uv_holz(V, F, k, s):
    """Maserung laengs der laengsten Achse (wie im Raum: Eiche k=1,13, Dielen k=1,87)."""
    a, e1, e2 = achsen(V)
    N = normalen(V, F)
    P = V[F]
    U = np.empty((len(F), 3, 2))
    for i, n in enumerate(N):
        if abs(n @ a) > 0.9:
            u, v = P[i] @ e1, P[i] @ e2
        else:
            quer = np.cross(n, a)
            quer /= np.linalg.norm(quer)
            u, v = P[i] @ quer, P[i] @ a
        U[i] = np.stack((u / k + s * 0.131, v / (k * 1.72) + s * 0.096), -1)
    return U


def uv_stueck(V, F, bereich):
    """Kohle, Luppe: Faser laengs des Stuecks, jede Flaeche von ihrer Hauptrichtung aus."""
    a, e1, e2 = achsen(V)
    C = (V - V.mean(0)) @ np.stack((e1, a, e2), 1)
    weite = max(0.45, np.ptp(C, axis=0).max())
    frei = 1 - np.ptp(C, axis=0).max() / weite
    off = np.array((R.random(), R.random())) * frei
    N = normalen(V, F) @ np.stack((e1, a, e2), 1)
    U = np.empty((len(F), 3, 2))
    mins = C.min(0)
    for i, n in enumerate(N):
        haupt = int(np.abs(n).argmax())
        i1, i2 = [(1, 2), (0, 2), (0, 1)][haupt]
        if i1 == 1:
            i1, i2 = i2, i1
        U[i] = np.stack(((C[F[i], i1] - mins[i1]) / weite + off[0], (C[F[i], i2] - mins[i2]) / weite + off[1]), -1)
    return in_bereich(U, bereich)


def uv_schotter(V, F, bereich, weite=0.4):
    """Haufen: jede Flaeche ein eigener Ausschnitt in feinerem Massstab (weite in Metern je Bildkante), damit er koernig statt glatt wirkt."""
    zufall = np.random.default_rng(7)
    P, N = V[F], normalen(V, F)
    U = np.empty((len(F), 3, 2))
    for i, n in enumerate(N):
        haupt = int(np.abs(n).argmax())
        i1, i2 = [(1, 2), (0, 2), (0, 1)][haupt]
        q = P[i][:, [i1, i2]]
        q = (q - q.min(0)) / weite
        U[i] = q + zufall.random(2) * np.maximum(1 - q.max(0), 0)
    return in_bereich(U, bereich)


def dazu(knoten, V, F, U, stoff):
    netz[knoten].append((V[F], U, stoff))


# ------------------------------------------------------------------ Sculta-Formen
rad_mitte, rad_neigung = np.array(INFO['rad'][0]), math.radians(INFO['rad'][1])
# Drehung des Rads in Spielachsen: oben zur Ostwand (+X)
RAD = np.array([[math.cos(rad_neigung), math.sin(rad_neigung), 0], [-math.sin(rad_neigung), math.cos(rad_neigung), 0], [0, 0, 1]])

for nr, (name, V, F, U, M) in enumerate(sorted(laden(FORM / 'ausstattung_roh.glb'))):
    t = INFO['teile'][name]
    knoten, stoff = t['knoten'], t['stoff']
    if t.get('reif'):
        # Innenflaechen der Radschienen liegen auf der Holzfelge, niemand sieht sie
        lokal = (V - rad_mitte) @ RAD
        N = normalen(lokal, F)
        mitte = lokal[F].mean(1)
        radial = mitte * [0, 1, 1]
        radial /= np.maximum(np.linalg.norm(radial, axis=1, keepdims=True), 1e-9)
        F = F[(N * radial).sum(1) > -0.7]
    if stoff == 'Leder' and len(F) > 20:
        # Schuerzenblatt: nur die Seite zum Raum (Wand im Osten), ohne Rueckseite und Rand
        F = F[normalen(V, F)[:, 0] < -0.35]
    if stoff == 'Eiche':
        dazu(knoten, V, F, uv_holz(V, F, 1.13, nr % 17), STOFF[stoff])
    elif stoff == 'Dielen':
        dazu(knoten, V, F, uv_holz(V, F, 1.87, nr % 13), STOFF[stoff])
    elif stoff == 'Kohle' and t.get('schotter'):
        dazu(knoten, V, F, uv_schotter(V, F, stoff), SAMMEL)
    elif stoff in ('Kohle', 'Brocken', 'Luppe'):
        dazu(knoten, V, F, uv_stueck(V, F, stoff), SAMMEL)
    elif stoff == 'Klinge':
        # quer (Z) vom dunklen Ruecken zur blanken Schneide, laengs ab dem Fuss; die schmale Angel unten bleibt dunkel
        P = V[F]
        a = achsen(V)[0]
        a = a if a[1] > 0 else -a
        laengs = P @ a - (V @ a).min()
        z0, z1 = V[:, 2].min(), V[:, 2].max()
        quer = (z1 - P[..., 2]) / (z1 - z0) if t.get('schneide', 1) > 0 else (P[..., 2] - z0) / (z1 - z0)
        quer = np.where(laengs < 0.088, 0.1, quer)
        dazu(knoten, V, F, in_bereich(np.stack((quer, laengs / 0.5), -1), 'Klinge'), SAMMEL)
    elif stoff == 'Nagel':
        P = V[F]                                                        # blank: aus dem hellen Rand des Klingenfelds
        dazu(knoten, V, F, in_bereich(np.stack((0.9 + (P[..., 0] + P[..., 2]) % 0.01 * 5, (P[..., 0] - P[..., 2]) % 0.05 * 10), -1), 'Klinge'), SAMMEL)
    elif stoff == 'Wasser':
        P = V[F]
        dazu(knoten, V, F, in_bereich(np.stack(((P[..., 0] - V[:, 0].min()) / 1.1, (P[..., 2] - V[:, 2].min()) / 1.1), -1), 'Wasser'), SAMMEL)
    elif stoff == 'Leder':
        P = V[F]
        u = (P[..., 1] - 1.2) / 1.1 + R.random() * 0.05
        v = (P[..., 2] - P[..., 2].min()) / 0.55 + R.random() * 0.1
        v = (t.get('ton', 1) + 0.04 + np.clip(v, 0, 1) * 0.92) / 3       # drei Lederfarben als Streifen im Sammelbild
        dazu(knoten, V, F, in_bereich(np.stack((u, v), -1), 'Leder'), SAMMEL)
    else:
        P = V[F]
        dazu(knoten, V, F, np.stack((P[..., 0] + P[..., 1], P[..., 2] + P[..., 1]), -1), STOFF[stoff])

# ------------------------------------------------------------------ Karrenrad (I): Holz und Nabenringe aus karren_hand, der glatte Reif faellt weg
for name, V, F, U, M in laden(MODELLE / 'karren' / 'karren_hand.glb'):
    if name != 'Rad_L':
        continue
    lokal = V - (V.max(0) + V.min(0)) / 2                        # Nabenmitte
    radien = np.hypot(lokal[:, 1], lokal[:, 2])
    for stoffname, ziel in (('Farben', 'Schmied_Eiche'), ('Eisen', 'Eisen')):
        teil_f = F[np.array(M) == stoffname]
        if stoffname == 'Eisen':
            teil_f = teil_f[radien[teil_f].max(1) < 0.3]          # ohne den Reif (Radius 0,45)
        # je zusammenhaengendem Stueck (Felge, Speichen, Nabe) die Maserung laengs
        eltern = list(range(len(lokal)))

        def wurzel(a):
            while eltern[a] != a:
                eltern[a] = eltern[eltern[a]]
                a = eltern[a]
            return a
        for t in teil_f:
            eltern[wurzel(t[1])] = wurzel(t[0])
            eltern[wurzel(t[2])] = wurzel(t[0])
        stuecke = {}
        for t in teil_f:
            stuecke.setdefault(wurzel(t[0]), []).append(t)
        for i, ts in enumerate(stuecke.values()):
            ts = np.array(ts)
            welt = lokal @ RAD.T + rad_mitte
            dazu('Fluegel', welt, ts, uv_holz(welt, ts, 1.13, i), ziel)

# ------------------------------------------------------------------ Faltenbalg (M), Schaufel (A), Nagelkasten (G)
V, F, U = reduzieren(MODELLE / 'innen' / 'props' / 'faltenbalg.glb', 900)
for knoten, schluessel in (('BalgKlein', 'Blasebalg_Klein'), ('BalgGross', 'Blasebalg_Gross')):
    s, ursprung = INFO['balg'][schluessel]
    dazu(knoten, V * s + np.array(ursprung), F, in_bereich(U, 'faltenbalg', 0.0), SAMMEL)

V, F, U = reduzieren(MODELLE / 'innen' / 'props' / 'sortierbord.glb', 450)
W = V * [-1, 1, -1]                                              # 180 Grad um die Hochachse
W = W - [(W[:, 0].min() + W[:, 0].max()) / 2, W[:, 1].min(), (W[:, 2].min() + W[:, 2].max()) / 2] + [0.43, 1.03, 4.537]
dazu('Halle', W, F, in_bereich(U, 'sortierbord', 0.0), SAMMEL)

V, F, U = reduzieren(MODELLE / 'innen' / 'props' / 'kohlenschaufel.glb', 360)
V = V - [(V[:, 0].min() + V[:, 0].max()) / 2, V[:, 1].min(), (V[:, 2].min() + V[:, 2].max()) / 2]
gier, kipp = math.radians(25), math.radians(-17)
Ry = np.array([[math.cos(gier), 0, math.sin(gier)], [0, 1, 0], [-math.sin(gier), 0, math.cos(gier)]])
Rz = np.array([[math.cos(kipp), -math.sin(kipp), 0], [math.sin(kipp), math.cos(kipp), 0], [0, 0, 1]])
W = V @ (Rz @ Ry).T + [-6.30, 1.5, 1.22]
# auf den Haufen legen: so tief, dass der erste Punkt die Kohle beruehrt
ecken, flaechen = [], []
for tri, _, stoff in netz['Halle']:
    b = len(ecken)
    ecken += [Vector(p) for p in tri.reshape(-1, 3)]
    flaechen += [(b + 3 * i, b + 3 * i + 1, b + 3 * i + 2) for i in range(len(tri))]
baum = BVHTree.FromPolygons(ecken, flaechen)
proben = [W[t].T @ np.array(g) for t in F for g in ((1, 0, 0), (0, 1, 0), (0, 0, 1), (.5, .5, 0), (0, .5, .5), (.5, 0, .5), (1 / 3, 1 / 3, 1 / 3))]
tiefe = []
for p in proben:
    ort, _, _, d = baum.ray_cast(Vector(p), Vector((0, -1, 0)), 3)
    if ort is not None:
        tiefe.append(d)
senken = min(tiefe) - 0.002
W = W - [0, senken, 0]
print('SCHAUFEL Unterkante', round(float(W[:, 1].min()), 3), 'Oberkante', round(float(W[:, 1].max()), 3))
dazu('Halle', W, F, in_bereich(U, 'schaufel', 0.0), SAMMEL)


# ------------------------------------------------------------------ Laternenscheiben (Glut: daraus macht das Spiel Horn und Flamme)
def scheiben(knoten, ort):
    x, y, zz = ort
    y0, y1, b, halb = y + 0.021, y + 0.241, 0.078, 0.071
    for n, achse in (((1, 0, 0), 'z'), ((-1, 0, 0), 'z'), ((0, 0, 1), 'x'), ((0, 0, -1), 'x')):
        mitte = np.array((x + n[0] * b, 0, zz + n[2] * b))
        quer = np.array((0, 0, 1)) if achse == 'z' else np.array((1, 0, 0))
        P = np.array([mitte - quer * halb + [0, y0, 0], mitte + quer * halb + [0, y0, 0], mitte + quer * halb + [0, y1, 0], mitte - quer * halb + [0, y1, 0]])
        F = np.array([(0, 1, 2), (0, 2, 3)])
        if normalen(P, F)[0] @ np.array(n) < 0:
            F = F[:, ::-1]
        dazu(knoten, P, F, np.array([[(0, 0), (1, 0), (1, 1)], [(0, 0), (1, 1), (0, 1)]], float), 'Glut')


for knoten, ort, _ in INFO['laternen']:
    scheiben(knoten, ort)

# ------------------------------------------------------------------ Stoffe, Netze, Lichter, Export
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
PLATZHALTER = {'Schmied_Eiche': ((0.09, 0.055, 0.03), 0, 0.85), 'Schmied_Dielen': ((0.22, 0.15, 0.08), 0, 0.85),
               'Eisen': ((0.044, 0.041, 0.039), 0.57, 0.55), 'Glut': ((0.62, 0.09, 0.008), 0, 0.6), SAMMEL: ((1, 1, 1), 0, 0.9)}


def stoff(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    farbe, metall, rau = PLATZHALTER[name]
    p.inputs['Base Color'].default_value = (*farbe, 1)
    p.inputs['Metallic'].default_value = metall
    p.inputs['Roughness'].default_value = rau
    if name == SAMMEL:
        p.inputs['Specular IOR Level'].default_value = 0
        bt = m.node_tree.nodes.new('ShaderNodeTexImage')
        bt.image = bpy.data.images.load(str(FORM / 'sammel_farbe.png'))
        bt.image.name = 'schmied_sammelbild_farbe'
        m.node_tree.links.new(bt.outputs['Color'], p.inputs['Base Color'])
        bn = m.node_tree.nodes.new('ShaderNodeTexImage')
        bn.image = bpy.data.images.load(str(FORM / 'sammel_normal.png'))
        bn.image.name = 'schmied_sammelbild_normal_gl'
        bn.image.colorspace_settings.name = 'Non-Color'
        karte = m.node_tree.nodes.new('ShaderNodeNormalMap')
        m.node_tree.links.new(bn.outputs['Color'], karte.inputs['Color'])
        m.node_tree.links.new(karte.outputs['Normal'], p.inputs['Normal'])
    if name == 'Glut':
        p.inputs['Emission Color'].default_value = (*farbe, 1)
        p.inputs['Emission Strength'].default_value = 2.2
    return m


stoffe = {n: stoff(n) for n in PLATZHALTER}
for knoten in NETZE:
    namen = [n for n in PLATZHALTER if any(s == n for _, _, s in netz[knoten])]
    ursprung = np.array(INFO['drehpunkt'].get(knoten, (0, 0, 0)))    # der Riemen dreht um seinen Aufhaengepunkt
    ecken, flaechen, uvs, index = [], [], [], []
    for tri, uv, s in netz[knoten]:
        b = len(ecken)
        P = tri.reshape(-1, 3) - ursprung
        einmal, wo = np.unique(np.round(P, 5), axis=0, return_inverse=True)
        ecken += [(p[0], -p[2], p[1]) for p in einmal]
        for i in range(len(tri)):
            f = [b + int(wo[3 * i + j]) for j in range(3)]
            if len(set(f)) < 3:
                continue
            flaechen.append(f)
            uvs.append(uv[i])
            index.append(namen.index(s))
    me = bpy.data.meshes.new(NAMEN[knoten])
    me.from_pydata(ecken, [], flaechen)
    for n in namen:
        me.materials.append(stoffe[n])
    me.polygons.foreach_set('material_index', np.array(index, dtype=np.int32))
    me.polygons.foreach_set('use_smooth', np.zeros(len(flaechen), dtype=bool))
    me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(uvs, dtype=np.float32).ravel())
    me.update()
    o = bpy.data.objects.new(NAMEN[knoten], me)
    o.location = (ursprung[0], -ursprung[2], ursprung[1])
    bpy.context.scene.collection.objects.link(o)
    print('NETZ %-20s %5d Dreiecke, Stoffe %s' % (NAMEN[knoten], len(me.polygons), namen))

for knoten, ort, licht in INFO['laternen']:
    e = bpy.data.objects.new(licht, None)
    e.location = (ort[0], -ort[2], ort[1] + 0.13)
    e['art'] = 'Lampe'
    bpy.context.scene.collection.objects.link(e)

bpy.ops.export_scene.gltf(filepath=str(ZIEL), export_format='GLB', export_yup=True, export_apply=True, export_extras=True,
                          export_materials='EXPORT', export_image_format='AUTO', export_animations=False, export_cameras=False, export_lights=False)
print('GESCHRIEBEN', ZIEL, ZIEL.stat().st_size)
