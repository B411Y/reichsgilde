# Rendert Köpfe für Vorher/Nachher-Kontaktbögen: vorn, Dreiviertel, Seite, nah (warmes Licht) und zweimal
# schräg von hinten ohne Lampen (zeigt nur die Textur). Kameras und Licht wie im Befund vom 21.12.2026.
# Aufruf: blender -b -P koepfe_kontakt_render.py -- <zielordner> <kopf.glb> [<kopf.glb> ...]
import bpy, sys, os, math, mathutils
a = sys.argv[sys.argv.index('--') + 1:]
ziel, dateien = a[0], a[1:]


def gpu():
    p = bpy.context.preferences.addons['cycles'].preferences
    p.compute_device_type = 'CUDA'; p.get_devices()
    for d in p.devices: d.use = (d.type == 'CUDA')


for f in dateien:
    kid = os.path.basename(f).split('_kopf')[0]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    gpu()
    bpy.ops.import_scene.gltf(filepath=f)
    for o in list(bpy.data.objects):
        if o.name.startswith('Icosphere'): bpy.data.objects.remove(o)
    kopf = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('_Kopf')][0]
    bb = [kopf.matrix_world @ mathutils.Vector(c) for c in kopf.bound_box]
    mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
    mitte = mathutils.Vector(((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, (mn[2] + mx[2]) / 2))
    hoehe = mx[2] - mn[2]
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = 192; sc.render.use_persistent_data = True
    sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.use_denoising = False
    sc.render.resolution_x = 560; sc.render.resolution_y = 720
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
    sc.render.film_transparent = False
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (0.32, 0.31, 0.30, 1)
    cam = bpy.data.cameras.new('K'); cam.lens = 85; co = bpy.data.objects.new('K', cam); sc.collection.objects.link(co); sc.camera = co

    def schuss(name, winkel, ziel_p, abstand):
        r = math.radians(winkel)
        co.location = ziel_p + mathutils.Vector((math.sin(r) * abstand, -math.cos(r) * abstand, 0.0))
        co.rotation_euler = (ziel_p - co.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(ziel, f'{kid}_{name}.png'); bpy.ops.render.render(write_still=True)

    d = hoehe * 2.9
    # erst ohne Lampen von hinten
    bg.inputs[1].default_value = 1.6
    schuss('hintenflach', 215, mitte, d); schuss('hintenflach2', 145, mitte, d)
    # dann mit Lampen
    bg.inputs[1].default_value = 0.55

    def licht(name, pos, energie, farbe, gr):
        l = bpy.data.lights.new(name, 'AREA'); l.energy = energie; l.color = farbe; l.size = gr
        o = bpy.data.objects.new(name, l); sc.collection.objects.link(o); o.location = mitte + mathutils.Vector(pos)
        o.rotation_euler = (mitte - o.location).to_track_quat('-Z', 'Y').to_euler()
    licht('Haupt', (2.5, -4.5, 2.5), 420, (1.0, 0.92, 0.82), 3.5)
    licht('Fuell', (-4, -3, 0.5), 130, (0.85, 0.90, 1.0), 5)
    licht('Kante', (-1.5, 4, 3), 200, (1.0, 0.93, 0.85), 3)
    schuss('vorn', 0, mitte, d); schuss('drei', 38, mitte, d); schuss('seite', 90, mitte, d)
    gesicht = mathutils.Vector((0, mn[1], mitte.z + hoehe * 0.08))
    schuss('nah', 12, gesicht, hoehe * 1.75)
    print('FERTIG', kid, flush=True)
