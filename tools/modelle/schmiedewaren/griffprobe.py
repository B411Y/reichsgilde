"""Griffprobe: legt die Ware in die rechte Hand eines Spielkörpers und schließt die Finger, bis sie anliegen.

Aufruf: blender.sh -b -P griffprobe.py -- <körper.glb> <größe in m, 0 = wie Datei> <ware.glb> <knoten> <griffradius cm> <halber stangenabstand cm> <griffachse x|z> <bild.png>
        weitere Proben mit '+' anhängen
Ausgabe je Finger: Restabstand der Fingerkuppe zur Oberfläche und umschlossener Winkel. Nur die Haltung ist gestellt, am Modell wird nichts geändert.
"""
import bpy, math, sys
from mathutils import Matrix, Vector

for probe in ' '.join(sys.argv[sys.argv.index('--')+1:]).split(' + '):
    kp, H, ware, knoten, r, ab, achse, bild = probe.split(); H, r, ab = float(H), float(r)*.01, float(ab)*.01
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=kp)
    for o in list(bpy.data.objects):
        if 'Icosphere' in o.name: bpy.data.objects.remove(o)
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    if arm.animation_data: arm.animation_data_clear()
    for b in arm.pose.bones: b.matrix_basis.identity()
    if kp.split('/')[-1].startswith('m_'):      # Fingerknochen der Menschen liegen etwa 5,3 cm neben den Fingern: nur für die Probe versetzen
        bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
        v = arm.matrix_world.inverted().to_3x3() @ Vector((0, -.053, 0))
        for b in arm.data.edit_bones:
            if b.name.endswith('_r') and b.name.split('_')[0] in ('thumb', 'index', 'middle', 'ring', 'pinky'): b.use_connect = False
        for b in arm.data.edit_bones:
            if b.name.endswith('_r') and b.name.split('_')[0] in ('thumb', 'index', 'middle', 'ring', 'pinky'): b.head += v; b.tail += v
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.context.view_layer.update()
    ms = [o for o in bpy.data.objects if o.type == 'MESH']
    top = max((o.matrix_world @ v.co).z for o in ms for v in o.data.vertices); f = H/top if H else 1
    W = arm.matrix_world; wi = W.inverted()
    def kopf(n): return W @ arm.pose.bones[n].head
    s = '_r'
    w, m1, i1, p1 = kopf('hand'+s), kopf('middle_01'+s), kopf('index_01'+s), kopf('pinky_01'+s)
    laengs = (m1-w).normalized(); q = (i1-p1).normalized(); laengs = (laengs-q*laengs.dot(q)).normalized(); n = laengs.cross(q).normalized()
    # Handflächenseite: dorthin zeigen die Fingerspitzen und der Daumen
    sp = sum(((kopf(k+'_03'+s)-kopf(k+'_01'+s)).dot(n) for k in ('index', 'middle', 'ring', 'pinky')), 0)+(kopf('thumb_03'+s)-w).dot(n)
    if sp < 0: n = -n
    R, S = r/f, ab/f
    koerper = max(ms, key=lambda o: len(o.data.vertices) if 'oerper' in o.name else 0)
    gi = {g.index: g.name for g in koerper.vertex_groups}
    # Dadurch hängen die Finger dort auch am falschen Knochen: nur für die Probe neu zuordnen
    if kp.split('/')[-1].startswith('m_'):
        M = koerper.matrix_world; g = {q.name: q for q in koerper.vertex_groups}
        for k in ('index', 'middle', 'ring', 'pinky'):
            for j in '123':
                if f'{k}_0{j}{s}' not in g: g[f'{k}_0{j}{s}'] = koerper.vertex_groups.new(name=f'{k}_0{j}{s}')
        ketten = [[kopf(f'{k}_0{j}{s}') for j in '123']+[W @ arm.pose.bones[f'{k}_03{s}'].tail] for k in ('index', 'middle', 'ring', 'pinky')]
        daumen = {q.index for q in koerper.vertex_groups if q.name.startswith('thumb') and q.name.endswith(s)}
        for v in koerper.data.vertices:
            p = M @ v.co; l = (p-w).dot(laengs); kl = min((c[0]-w).dot(laengs) for c in ketten)
            if l < kl*.98 or (p-m1).length > .2 or sum(e.weight for e in v.groups if e.group in daumen) > .3: continue
            best = None
            for ki, c in enumerate(ketten):
                for j in range(3):
                    d = c[j+1]-c[j]; t = max(0, min(1, (p-c[j]).dot(d)/d.dot(d))); ab2 = (p-c[j]-d*t).length
                    if best is None or ab2 < best[0]: best = (ab2, ki, j, t)
            _, ki, j, t = best; k = ('index', 'middle', 'ring', 'pinky')[ki]
            for e in list(v.groups): koerper.vertex_groups[e.group].remove([v.index])
            vor = f'{k}_0{j}{s}' if j else 'hand'+s; a = min(1, .5+t/.5) if t < .25 else 1
            g[f'{k}_0{j+1}{s}'].add([v.index], a, 'REPLACE')
            if a < 1: koerper.vertex_groups[vor].add([v.index], 1-a, 'REPLACE')
        gi = {q.index: q.name for q in koerper.vertex_groups}
    def dicke(name):      # Abstand Haut - Knochen zur Innenseite
        pts = [koerper.matrix_world @ v.co for v in koerper.data.vertices if any(gi[g.group] == name and g.weight > .6 for g in v.groups)]
        k, t = kopf(name), W @ arm.pose.bones[name].tail; d = sorted((p-k).dot(n) for p in pts)
        return max(d[int(len(d)*.9)], .003) if d else .006
    ball = min(dicke('hand'+s)*.62, .016*H/1.8/f if H else .016)
    c = m1-laengs*(R*.55)+n*(ball+R)
    c = c-(c-(i1+p1)/2).dot(q)*q
    def frei(p):      # Abstand zur Griffoberfläche (Kapsel aus einer oder zwei Stangen)
        v = p-c; v = v-q*v.dot(q); a = v.dot(n); b = v.dot(laengs); a = max(0, a-2*S) if a > 0 else a
        return math.hypot(a, b)-R
    def drehe(name, win, ax):
        b = arm.pose.bones[name]; h = b.head.copy(); a = (wi.to_3x3() @ ax).normalized()
        b.matrix = Matrix.Translation(h) @ Matrix.Rotation(win, 4, a) @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
    ax = laengs.cross(n)      # dreht die Finger zur Handfläche hin
    aus = []
    for k in ('index', 'middle', 'ring', 'pinky'):
        kette = [f'{k}_01{s}', f'{k}_02{s}', f'{k}_03{s}']; d = min(dicke(kette[1])*.8, .0085/f)
        for j, name in enumerate(kette):
            ende = kette[j+1] if j < 2 else None; ges = 0
            while ges < (88, 105, 70)[j]:
                e = kopf(ende) if ende else W @ arm.pose.bones[name].tail
                a = kopf(name); nah = min(frei(a.lerp(e, t)) for t in (.5, .75, 1))
                if nah <= d: break
                drehe(name, math.radians(3), ax); ges += 3
        e = W @ arm.pose.bones[kette[2]].tail; v = e-c-n*S*1.0; wk = math.degrees(math.atan2(v.dot(n), v.dot(laengs)))
        aus.append('%s Rest %.1f cm, Winkel %.0f' % (k, (frei(e)-d)*f*100, wk % 360))
    # Daumen von der anderen Seite
    for name, g in (('thumb_01'+s, 40), ('thumb_02'+s, 45), ('thumb_03'+s, 45)):
        ges = 0; b = arm.pose.bones[name]
        while ges < g:
            e = W @ b.tail; a = kopf(name)
            if min(frei(a.lerp(e, t)) for t in (.5, 1)) <= .0065/f: break
            ziel = c+n*(2*S+R)+laengs*R*.2; ziel += q*((e-ziel).dot(q))*.6; dr = (e-a).cross(ziel-a)
            if dr.length < 1e-9: break
            drehe(name, math.radians(3), dr.normalized()); ges += 3
    alt = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=ware)
    for o in set(bpy.data.objects)-alt:
        if o.name.split('.')[0] != knoten: bpy.data.objects.remove(o); continue
        # Griffachse auf die Knöchelreihe, Vorderseite nach außen
        z = q; quer = (n if ab else laengs); y = z.cross(quer)
        M = Matrix((quer, y, z)).transposed().to_4x4()
        if achse == 'x': M = Matrix((q, (-laengs).cross(q), -laengs)).transposed().to_4x4() @ Matrix.Translation((.068/f, 0, 0))
        o.matrix_world = Matrix.Translation(c+n*S) @ M @ Matrix.Scale(1/f, 4)
    print('GRIFF', kp.split('/')[-1], knoten, 'Faktor %.2f' % f, '|', '; '.join(aus))
    sc = bpy.context.scene; mitte = c-laengs*.01
    for nr, blick in enumerate(((n*1.0+laengs*.55+q*.35), (laengs*.9-n*.15+q*.75))):
        cam = bpy.data.objects.new('k', bpy.data.cameras.new('k')); sc.collection.objects.link(cam); sc.camera = cam
        d = blick.normalized(); cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.location = mitte+d*2; cam.data.type = 'ORTHO'; cam.data.ortho_scale = .34/f; cam.data.clip_start = .01
        bpy.context.view_layer.update()
        li = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); li.data.energy = 2.5; li.data.angle = .3; li.rotation_euler = (cam.matrix_world.to_3x3() @ Vector((-.5, .7, .9))).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(li)
        sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; g = sc.world.node_tree.nodes['Background']; g.inputs[0].default_value = (.62, .58, .53, 1); g.inputs[1].default_value = .8
        sc.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices()
        for z in pr.devices: z.use = z.type == 'CUDA'
        sc.cycles.device = 'GPU'; sc.cycles.samples = 64; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
        sc.render.resolution_x = sc.render.resolution_y = 560; sc.render.filepath = bild.replace('.png', f'_{nr}.png'); bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(li)
