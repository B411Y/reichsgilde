"""Hinkgang ansehen (CPU, Cycles) aus einem im Spiel gebauten Clip (Knochenlagen je Bild als CSV, 128 Bilder je Umlauf).
blender -b --factory-startup -t 6 -P sicht_gang.py -- <glb> <clip.csv> <aus-präfix> <blick: seite|vorn> <bilder> <bilder je s> [verband.glb leinen.png]
Das Pflaster hat Marken alle 0,5 m, die Kamera fährt mit dem Gehtempo mit; farbige Marken zeigen, wo der Ballen steht (rot links, blau rechts)."""
import sys, math
from pathlib import Path
import bpy, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; GLB, CSV, AUS, BLICK, N, FPS = a[0], a[1], a[2], a[3], int(a[4]), float(a[5])
exec(open(Path(__file__).parent / 'glbinfo.py', encoding='utf8').read().split('def main')[0])
bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
z = open(CSV, encoding='utf8').read().splitlines(); namen = z[0].split(';'); dauer, paar, _ = z[1].split(';'); dauer, paar = float(dauer), float(paar)
M = np.array([[[float(v) for v in k.split()] for k in r.split(';')] for r in z[2:]]).reshape(128, len(namen), 3, 4)
g = Glb(GLB); IB = g.inv_bind(); wo = [namen.index(n) for n in g.names]; probe = 'Hips' in namen
teile = []


def stoff(n, f, r=.9):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = next(k for k in m.node_tree.nodes if k.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*f, 1); b.inputs['Roughness'].default_value = r; return m


tuch, haut, leder = stoff('tuch', (.16, .19, .24)), stoff('haut', (.55, .36, .26)), stoff('leder', (.13, .08, .05))
for n, _, p in g.teile():
    if probe and not (n.startswith('Nah_cotte') or n.startswith('Fuss_halb')): continue
    if not probe and not (n.startswith('Tripo') or n.endswith('_Kopf')): continue
    at = p['attributes']; x = g.arr(at['POSITION']).astype(float); f = g.arr(p['indices']).reshape(-1, 3).astype(int); J = g.arr(at['JOINTS_0']).astype(int); W = g.arr(at['WEIGHTS_0']).astype(float); W /= W.sum(1, keepdims=True)
    me = bpy.data.meshes.new(n); me.from_pydata([(v[0], -v[2], v[1]) for v in x], [], f.tolist()); me.shade_smooth(); o = bpy.data.objects.new(n, me); sc.collection.objects.link(o)
    me.materials.append(haut if n.endswith('_Kopf') else leder if n.startswith('Fuss') else tuch); teile.append((me, x, J, W))

if len(a) > 6:                                  # Beinverband links dazu (hängt ganz am Unterschenkel)
    vb = Glb(a[6]); p = next(q for n, _, q in vb.teile() if n == 'leinen_l'); x = vb.arr(p['attributes']['POSITION']).astype(float); f = vb.arr(p['indices']).reshape(-1, 3).astype(int); uv = vb.arr(p['attributes']['TEXCOORD_0'])
    me = bpy.data.meshes.new('verband'); me.from_pydata([(v[0], -v[2], v[1]) for v in x], [], f.tolist()); ul = me.uv_layers.new(name='u'); ul.data.foreach_set('uv', np.c_[uv[f.ravel(), 0], 1 - uv[f.ravel(), 1]].ravel()); o = bpy.data.objects.new('verband', me); sc.collection.objects.link(o)
    m = stoff('leinen', (.6, .55, .45)); t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(a[7]); m.node_tree.links.new(t.outputs[0], next(k for k in m.node_tree.nodes if k.type == 'BSDF_PRINCIPLED').inputs['Base Color']); me.materials.append(m)
    k = g.names.index('LeftLowerLeg' if probe else 'calf_l'); teile.append((me, x, np.full((len(x), 4), k), np.tile([1., 0, 0, 0], (len(x), 1))))


def lage(ph):
    q = (ph % 1) * 128; i = int(q); t = q - i; return M[i % 128] * (1 - t) + M[(i + 1) % 128] * t


v = paar / dauer; bl = [namen.index(k) for k in (('LeftToes', 'RightToes') if probe else ('ball_l', 'ball_r'))]
boden = min(M[:, b, 1, 3].min() for b in bl) - (.03 if not probe else .035)
def flaeche(cx, cy, sx, sy, h, m):
    me = bpy.data.meshes.new('f'); me.from_pydata([(cx - sx, cy - sy, h), (cx + sx, cy - sy, h), (cx + sx, cy + sy, h), (cx - sx, cy + sy, h)], [], [(0, 1, 2, 3)]); me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new('f', me))
flaeche(0, 0, 40, 40, boden, stoff('boden', (.30, .28, .25))); strich = stoff('strich', (.55, .53, .48)); rot, blau = stoff('rot', (.7, .08, .05)), stoff('blau', (.05, .15, .7))
for i in range(-6, 40): flaeche(0, -i * .5, 1.2, .012 if i % 2 else .025, boden + .002, strich)
# Standmarken: Ballenlage in Weltkoordinaten, solange sie steht
ges = N / FPS
for s, b in enumerate(bl):
    letzte = None
    for t in np.arange(-.5, ges + 1, 1 / 200):
        w = lambda t: lage(t / dauer)[b, :, 3] + [0, 0, v * t]
        p, q = w(t), w(t + .02)
        if np.hypot(*(p - q)[[0, 2]]) < .0004 and p[1] < M[:, b, 1, 3].min() + .01 and (letzte is None or abs(p[2] - letzte) > .1): flaeche(p[0], -p[2], .05, .05, boden + .004, (rot, blau)[s]); letzte = p[2]
cam = bpy.data.objects.new('K', bpy.data.cameras.new('K')); sc.collection.objects.link(cam); cam.data.lens = 60; sc.camera = cam
li = bpy.data.objects.new('L', bpy.data.lights.new('L', 'SUN')); sc.collection.objects.link(li); li.rotation_euler = (math.radians(45), 0, math.radians(60 if BLICK == 'seite' else 20)); li.data.energy = 3.2
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.42, .44, .48, 1)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 12; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = 640, 720; sc.render.use_persistent_data = True
for i in range(N):
    t = i / FPS; L = lage(t / dauer); G = np.zeros((len(g.names), 4, 4)); G[:, :3] = L[wo]; G[:, 3, 3] = 1; H = G @ IB
    for me, x, J, W in teile:
        y = np.einsum('vk,vkij,vj->vi', W, H[J], np.c_[x, np.ones(len(x))])[:, :3]; y[:, 2] += v * t; me.vertices.foreach_set('co', np.stack([y[:, 0], -y[:, 2], y[:, 1]], 1).ravel()); me.update()
    ziel = Vector((0, -v * t, .92)); r = Vector((1, -.12, .12)) if BLICK == 'seite' else Vector((.12, -1, .1)); cam.location = ziel + r * 4.3; cam.rotation_euler = (ziel - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f'{AUS}_{i:03d}.png'; bpy.ops.render.render(write_still=True)
print('gerendert', N)
