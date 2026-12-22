# Rendert den Halsübergang einer Körper-GLB (Kopf und Rumpf in einer Datei): vorn, Dreiviertel, Seite, hinten,
# dazu Hals nah aus vier Richtungen; in Ruhe und mit gedrehtem oder geneigtem Kopf.
# Aufruf: blender -b -P hals_render.py -- <zielordner> <kennung> <koerper.glb> [<pose> ...]
# HALS_BEZUG=<zmin>,<zmax> richtet die Kamera nach diesen Kopfhöhen statt nach dem Kopf der Datei (gleicher Ausschnitt für
# mehrere Stände desselben Körpers).
# HALS_AUFLOESUNG=<breite>x<hoehe> setzt die Bildgröße (Standard 560x720).
# HALS_GANZ=1 rendert zusätzlich die ganze Figur (ganz_vorn, ganz_drei, ganz_seite).
# Posen: ruhe (Standard), dreh<Grad> (um die Hochachse, Hals 40 %, Kopf 60 %), nick<Grad> (positiv = nach vorn).
# Bilder heißen <kennung>_<pose>_<ansicht>.png.
import bpy, sys, os, math, mathutils
a = sys.argv[sys.argv.index('--') + 1:]
ziel, kennung, datei = a[0], a[1], a[2]
posen = a[3:] or ['ruhe']
bpy.ops.wm.read_factory_settings(use_empty=True)
p = bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type = 'CUDA'; p.get_devices()
for d in p.devices: d.use = (d.type == 'CUDA')
bpy.ops.import_scene.gltf(filepath=datei)
sc = bpy.context.scene
# Zur Ursachensuche: HALS_OHNE_NORMAL=1 trennt alle Normalenbilder ab, HALS_NUR=<Ansicht,Ansicht> rendert nur diese Ansichten.
if os.environ.get('HALS_OHNE_NORMAL'):
    for m in bpy.data.materials:
        if m.use_nodes:
            for l in [l for l in m.node_tree.links if l.to_socket.name == 'Normal']: m.node_tree.links.remove(l)
NUR = [x for x in os.environ.get('HALS_NUR', '').split(',') if x]
# HALS_LAGEN=1 färbt die Flächen nach Material ein (ohne Licht): Kopfhaut rot, Grundhaut des Rumpfes grün, Saum blau,
# Wäsche weiß, alles andere grau. So sieht man, welche Fläche an einer Stelle oben liegt.
if os.environ.get('HALS_LAGEN'):
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        nt = m.node_tree
        aus = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if not aus: continue
        n = m.name
        farbe = (0.1, 0.8, 0.1, 1) if 'tripo' in n else (0.1, 0.2, 0.9, 1) if 'Haut_Saum' in n else (0.9, 0.1, 0.1, 1) if '_Haut' in n \
            else (1, 1, 1, 1) if ('Brusttuch' in n or 'Hose' in n) else (0.4, 0.4, 0.4, 1)
        e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = farbe
        nt.links.new(e.outputs[0], aus.inputs['Surface'])
# HALS_NUR_FARBE=1 zeigt nur das Farbbild ohne Licht (Strich im Bild oder in der Form?), HALS_NUR_FORM=1 nur die Form in Grau.
if os.environ.get('HALS_NUR_FARBE') or os.environ.get('HALS_NUR_FORM'):
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        nt = m.node_tree
        bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        aus = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if not bsdf or not aus: continue
        if os.environ.get('HALS_NUR_FORM'):
            for l in list(bsdf.inputs['Base Color'].links) + list(bsdf.inputs['Normal'].links): nt.links.remove(l)
            bsdf.inputs['Base Color'].default_value = (0.6, 0.6, 0.6, 1)
        else:
            e = nt.nodes.new('ShaderNodeEmission')
            if bsdf.inputs['Base Color'].links: nt.links.new(bsdf.inputs['Base Color'].links[0].from_socket, e.inputs[0])
            nt.links.new(e.outputs[0], aus.inputs['Surface'])
for o in list(bpy.data.objects):
    if o.name.startswith('Icosphere'): bpy.data.objects.remove(o)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
arm.animation_data_clear()
for pb in arm.pose.bones:
    pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
namen = {b.name.lower(): b for b in arm.pose.bones}
hals = [b for n, b in namen.items() if n.startswith('neck')]
kopfk = [b for n, b in namen.items() if n == 'head']
print('KNOCHEN Hals', [b.name for b in hals], 'Kopf', [b.name for b in kopfk], flush=True)


def pose_setzen(dreh, nick):
    for b in hals + kopfk:
        b.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    for b, anteil in [(b, 0.4 / max(len(hals), 1)) for b in hals] + [(b, 0.6) for b in kopfk[:1]]:
        # Drehung um die Weltachsen, in den Knochenraum umgerechnet
        welt = mathutils.Euler((math.radians(nick * anteil), 0, math.radians(dreh * anteil)), 'XYZ').to_matrix()
        m = (arm.matrix_world @ b.matrix).to_3x3()
        b.rotation_quaternion = (m.inverted() @ welt @ m).to_quaternion() @ b.rotation_quaternion
        bpy.context.view_layer.update()


kopf = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('_Kopf')][0]
bb = [kopf.matrix_world @ mathutils.Vector(c) for c in kopf.bound_box]
zmin = min(v.z for v in bb); zmax = max(v.z for v in bb); kh = zmax - zmin
if os.environ.get('HALS_BEZUG'):                          # fester Bildausschnitt: Unter- und Oberkante des Kopfes eines Bezugsstands
    zmin, zmax = [float(x) for x in os.environ['HALS_BEZUG'].split(',')]; kh = zmax - zmin
mitte = mathutils.Vector((0, 0, zmin + kh * 0.25))
halsp = mathutils.Vector((0, 0, zmin + kh * 0.08))
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = 128; sc.cycles.use_denoising = False
sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
sc.render.resolution_x = 560; sc.render.resolution_y = 720
if os.environ.get('HALS_AUFLOESUNG'):                     # z. B. 1120x1440 für große Nahbilder
    sc.render.resolution_x, sc.render.resolution_y = [int(x) for x in os.environ['HALS_AUFLOESUNG'].split('x')]
sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (0.32, 0.31, 0.30, 1); bg.inputs[1].default_value = 0.55


def licht(name, pos, energie, farbe, gr):
    l = bpy.data.lights.new(name, 'AREA'); l.energy = energie * kh * kh / 9.0; l.color = farbe; l.size = gr * kh / 3.0
    o = bpy.data.objects.new(name, l); sc.collection.objects.link(o); o.location = mitte + mathutils.Vector(pos) * (kh / 3.0)
    o.rotation_euler = (mitte - o.location).to_track_quat('-Z', 'Y').to_euler()


licht('Haupt', (2.5, -4.5, 2.5), 420, (1.0, 0.92, 0.82), 3.5)
licht('Fuell', (-4, -3, 0.5), 130, (0.85, 0.90, 1.0), 5)
licht('Kante', (-1.5, 4, 3), 200, (1.0, 0.93, 0.85), 3)
cam = bpy.data.cameras.new('K'); cam.lens = 85; cam.clip_start = 0.01
co = bpy.data.objects.new('K', cam); sc.collection.objects.link(co); sc.camera = co


def schuss(name, winkel, ziel_p, abstand, hoch=0.0):
    r = math.radians(winkel)
    co.location = ziel_p + mathutils.Vector((math.sin(r) * abstand, -math.cos(r) * abstand, hoch))
    co.rotation_euler = (ziel_p - co.location).to_track_quat('-Z', 'Y').to_euler()
    if NUR and name not in NUR: return
    sc.render.filepath = os.path.join(ziel, f'{kennung}_{name}.png'); bpy.ops.render.render(write_still=True)


d = kh * 5.2
for pose in posen:
    dreh = float(pose[4:]) if pose.startswith('dreh') else 0.0
    nick = float(pose[4:]) if pose.startswith('nick') else 0.0
    pose_setzen(dreh, nick)
    pk = kennung
    kennung_alt = kennung
    kennung = f'{kennung_alt}_{pose}'
    schuss('vorn', 0, mitte, d); schuss('drei', 38, mitte, d); schuss('seite', 90, mitte, d); schuss('hinten', 180, mitte, d)
    schuss('nah_vorn', 15, halsp, kh * 2.6, kh * 0.3); schuss('nah_hinten', 150, halsp, kh * 2.6, kh * 0.3)
    schuss('nah_seite', 80, halsp, kh * 2.6, kh * 0.2); schuss('nah_hinten2', 215, halsp, kh * 2.6, kh * 0.3)
    if os.environ.get('HALS_GANZ'):                      # ganze Figur (Proportion von Hals und Kopf zum Körper)
        gm = mathutils.Vector((0, 0, zmax * 0.5))
        schuss('ganz_vorn', 0, gm, zmax * 2.6); schuss('ganz_drei', 38, gm, zmax * 2.6); schuss('ganz_seite', 90, gm, zmax * 2.6)
    kennung = kennung_alt
print('FERTIG', kennung, flush=True)
