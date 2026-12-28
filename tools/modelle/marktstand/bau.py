"""Marktstand: gemeinsames Farbbild, Zuordnung, Streifen und Verschattung als Eckfarbe, Standplätze, GLB (Blender -b).

Aufruf: blender.sh -b --factory-startup --python-exit-code 1 -P bau.py -- <formordner> <materialblatt.png> <modellordner des Spiels> <zielordner> [stand ...]
Vorher: python3 bauteile.py <sculta> <formordner>
"""
import bpy, bmesh, json, math, os, struct, sys, tempfile
import numpy as np
from mathutils import Euler, Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import bauteile as bt
from form import exportiert, fertig as form_fertig

FORM, BLATT, MODELLE, ZIEL, *NUR = sys.argv[sys.argv.index('--')+1:]
FORMEN = form_fertig(FORM, bt.szenen(NUR))      # vor dem ersten Import alles prüfen
os.makedirs(ZIEL, exist_ok=True); AUSGABE, DATEIEN = tempfile.mkdtemp(prefix='ausgabe_', dir=ZIEL), []      # Vorhandenes bleibt unberührt
lin = lambda c: np.where(np.array(c)/255 <= .04045, np.array(c)/255/12.92, ((np.array(c)/255+.055)/1.055)**2.4)

# Feld: Zeilen im Materialblatt (Bruchteil der Höhe), Höhe im Farbbild, mittlere Farbe aus der freigegebenen Standvorlage
FELD = {'leinen': (.4435, .787, 400, (218, 198, 168)), 'brett': (.176, .4335, 240, (166, 129, 98)), 'stange': (.004, .168, 160, (200, 157, 114)),
        'hirn': (.887, .996, 80, (188, 146, 106)), 'seil': (.7955, .8785, 72, (186, 152, 110))}
CM = {'leinen': 190, 'brett': 170, 'stange': 170, 'seil': 26, 'hirn': 60}      # Zentimeter je Bildbreite
# Streifenfarben, wie sie auf dem Leinen erscheinen (Farbplan LS-2, mit Pflanzen färbbar)
FARBE = {'weiss': (218, 198, 168), 'krapp': (152, 62, 48), 'plane': (178, 160, 134), 'wau_waid': (104, 114, 70), 'waid': (74, 98, 126), 'wau': (188, 141, 68),
         'waid_dunkel': (58, 80, 112), 'waid_nacht': (42, 52, 78), 'violett': (104, 73, 82), 'altrosa': (178, 122, 108), 'braun': (104, 66, 46), 'natur': (194, 168, 138), 'dunkel': (66, 62, 62)}
ton_von = lambda n: np.clip(lin(FARBE.get(n, n))/lin(FARBE['weiss']), 0, 1)


def farbbild(W=1024, H=1024, R=6):
    b = bpy.data.images.load(BLATT); w, h = b.size; a = np.empty(w*h*4, np.float32); b.pixels.foreach_get(a); a = a.reshape(h, w, 4)[::-1, :, :3].copy()
    F = np.zeros((H, W, 3), np.float32); lage = {}; y = 0
    for n, (o, u, hoch, mittel) in FELD.items():
        s = a[int(o*h)+2:int(u*h)-2]; k = w//7      # waagrecht nahtlos: Anfang und Ende überblenden
        f = np.linspace(0, 1, k)[None, :, None]; s = np.concatenate([s[:, w-k:]*(1-f)+s[:, :k]*f, s[:, k:w-k]], 1)
        yy = (np.arange(hoch)+.5)/hoch*s.shape[0]-.5; xx = (np.arange(W)+.5)/W*s.shape[1]-.5
        c = np.zeros((hoch, W, 3))
        for dy in (-.3, 0, .3):       # weich verkleinern
            for dx in (-.3, 0, .3):
                Y = np.clip(yy+dy*s.shape[0]/hoch, 0, s.shape[0]-1.001); X = (xx+dx*s.shape[1]/W) % s.shape[1]
                i, j = X.astype(int) % s.shape[1], Y.astype(int); fx, fy = (X-np.floor(X))[None, :, None], (Y-j)[:, None, None]; i2 = (i+1) % s.shape[1]
                c += (s[j][:, i]*(1-fx)+s[j][:, i2]*fx)*(1-fy)+(s[j+1][:, i]*(1-fx)+s[j+1][:, i2]*fx)*fy
        c /= 9; L = c.mean((0, 1)); c = L+(c-L)*{'leinen': .8, 'seil': .5}.get(n, .92); c = np.clip(c*(np.array(mittel)/255/L), 0, 1)
        F[y:y+hoch+2*R] = np.pad(c, ((R, R), (0, 0), (0, 0)), 'edge'); lage[n] = ((y+R)/H, hoch/H); y += hoch+2*R
    assert y <= H, y
    F[y:] = np.array(FELD['brett'][3])/255
    i = bpy.data.images.new('Marktstand_Farbe', W, H); i.colorspace_settings.name = 'sRGB'
    i.pixels.foreach_set(np.dstack([F, np.ones((H, W))])[::-1].astype(np.float32).ravel()); i.pack(); return i, lage


tri = lambda q: np.abs((np.asarray(q)+1) % 2-1)


def entlang(P, zu, V):
    """Weg und Umfangswinkel (0..1) der Punkte V an einem Seilzug P."""
    P = np.array(P, float); Q = np.vstack([P, P[:1]]) if zu else P; A, B = Q[:-1], Q[1:]; D = B-A; l = np.linalg.norm(D, axis=1); s = np.r_[0, np.cumsum(l)]
    t = np.clip(((V[:, None]-A)*D).sum(2)/np.maximum(l**2, 1e-9), 0, 1); F = A+t[..., None]*D; e = np.linalg.norm(V[:, None]-F, axis=2); k = e.argmin(1); r = np.arange(len(V))
    m = P.mean(0); T = D[k]/l[k][:, None]; n = V-F[r, k]; a = F[r, k]-m; a -= (a*T).sum(1)[:, None]*T; a /= np.maximum(np.linalg.norm(a, axis=1), 1e-6)[:, None]; b = np.cross(T, a)
    return s[k]+t[r, k]*l[k], np.arctan2((n*b).sum(1), (n*a).sum(1))/(2*math.pi), s[-1]


def netz(o, z, dach, farben):
    """Bringt ein Teil ins Netz: UV im gemeinsamen Farbbild und Ton je Ecke."""
    m = o.data.copy(); m.transform(o.matrix_world); m.transform(Matrix.Scale(100, 4))
    b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4); bmesh.ops.dissolve_degenerate(b, edges=b.edges, dist=1e-5)
    if z[0] == 'brett' or z[0] == 'rund':      # Unterseiten auf dem Boden sieht niemand
        bmesh.ops.delete(b, geom=[f for f in b.faces if f.normal.z < -.99 and f.calc_center_median().z < .05], context='FACES')
    b.to_mesh(m); b.free()
    for q in list(m.uv_layers): m.uv_layers.remove(q)
    for q in ('custom_normal', 'sharp_edge', 'sharp_face'):
        if q in m.attributes: m.attributes.remove(m.attributes[q])
    nl = len(m.loops); vi = np.empty(nl, int); m.loops.foreach_get('vertex_index', vi); co = np.empty(len(m.vertices)*3); m.vertices.foreach_get('co', co); V = co.reshape(-1, 3)[vi]
    N = np.empty((nl, 3)); C = np.empty((nl, 3)); FI = np.empty(nl, int)
    for p in m.polygons: q = slice(p.loop_start, p.loop_start+p.loop_total); N[q] = p.normal; C[q] = p.center; FI[q] = p.index
    x, y, h = V.T; feld = np.array(['leinen']*nl, object); u = np.zeros(nl); v = np.zeros(nl); farbe = np.ones((nl, 3))
    art = z[0]
    if art == 'rund':
        _, f, (a, e), vs, ton = z[:5]; a, e = np.array(a, float), np.array(e, float); T = (e-a)/np.linalg.norm(e-a); q = np.array([0, 0, 1.]) if abs(T[2]) < .9 else np.array([0, -1., 0]); n1 = q-(q@T)*T; n1 /= np.linalg.norm(n1); n2 = np.cross(T, n1)
        W = V-a; s = W@T; P = a+s[:, None]*T; mitte = np.zeros((nl, 3))
        # Winkel um die wirkliche Mitte des (krummen) Holzes: Normale der Ecke
        m.calc_loop_triangles(); vn = np.empty(len(m.vertices)*3); m.vertices.foreach_get('normal', vn); vn = vn.reshape(-1, 3)[vi]
        w = np.arctan2(vn@n2, vn@n1)/math.pi; feld[:] = f; u = s/CM.get(f, 100)+vs; v = np.abs(w)
        if f == 'stange':
            stirn = np.abs(N@T) > .8; feld[stirn] = 'hirn'; u[stirn] = (vs+(W@n1)/45)[stirn]; v[stirn] = (.5+(W@n2)/9)[stirn]
        else: u = vs+(W@n1)/45; v = .5+(W@n2)/9
        if len(z) > 5: s, w, _ = entlang(z[5], False, V); feld[:] = 'stange'; u = s/CM['stange']+vs; v = np.abs(w)*2      # gebogenes Holz: am Verlauf entlang
        farbe *= ton
    elif art == 'brett':
        _, f, la, vs, ton = z; ab = np.abs(N); stirn = ab[:, la] > .7; quer = 1 if la == 0 else 0; breite = V[:, quer].max()-V[:, quer].min(); sk = max(26, breite*1.02)
        g = (V[:, quer]-V[:, quer].min())/sk; hoehe = (h-h.min())/sk; seit = ab[:, quer] > .7
        feld[:] = f; u = V[:, la]/CM[f]+vs*7; v = np.where(seit, .1+hoehe, g+vs*max(0, 1-breite/sk)*.95)
        feld[stirn] = 'hirn'; u[stirn] = (V[:, quer]/45+vs)[stirn]; v[stirn] = (.2+hoehe*1.6)[stirn]; farbe *= ton; farbe[stirn] *= .82
    elif art == 'seil':
        _, P, zu, vs, ton = z; s, w, ganz = entlang(P, zu, V); feld[:] = 'seil'; u = s/CM['seil']
        for p in m.polygons:       # Naht des Rings und des Umfangs je Fläche schließen
            q = slice(p.loop_start, p.loop_start+p.loop_total)
            if zu: r = s[q]; r = np.where(r < r.max()-ganz/2, r+ganz, r); u[q] = r/CM['seil']
            k = w[q]; w[q] = np.where(k < k.max()-.5, k+1, k)
        v = .2+.6*tri(w*2); u = u+vs; farbe *= ton
    elif art == 'tuch':
        _, n, x0, x1, ton = z; feld[:] = 'leinen'
        if n:
            br = (x1-x0)/n; i = np.clip(((C[:, 0]-x0)/br).astype(int), 0, n-1); zq = dach.v+bt.RQ; s = y+np.where(y < dach.y0, np.minimum(0, h-zq), 0)
            u = s/CM['leinen']+i*.377; v = (x-(x0+i*br))/br*.96+.02; v = np.where(i % 2, 1-v, v)
            farbe = np.where((i % 2)[:, None] == 0, ton_von(farben[0]), ton_von(farben[1]))
            f = (.5+.5*np.sin(x*.031+1)*np.sin(y*.043+2))*np.clip((y-dach.y0)/20, 0, 1)      # Sonne hat das Tuch ungleich gebleicht
            grau = farbe.mean(1)[:, None]; farbe = farbe+(grau*1.25+.03-farbe)*(.16*f)[:, None]
        else:
            ab = np.abs(N); oben = ab[:, 2] > .55; seit = ab[:, 0] > np.maximum(ab[:, 1], .7)
            u = np.where(seit & ~oben, y, x)/CM['leinen']+.21; v = tri(np.where(oben, y, h)/42)
            farbe *= ton_von(ton) if ton in ('plane', 'dunkel') or isinstance(ton, tuple) else ton_von(farben[0])*1.12 if ton == 'A' else ton_von(farben[1]) if ton == 'B' else ton
    o1 = np.array([LAGE[q] for q in feld]); v = np.clip(v, .015, .985)
    uv = m.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', np.c_[u, 1-(o1[:, 0]+v*o1[:, 1])].ravel())
    c = m.color_attributes.new('Schatten', 'BYTE_COLOR', 'CORNER'); c.data.foreach_set('color', np.c_[np.clip(farbe, 0, 1), np.ones(nl)].astype(np.float32).ravel())
    m.polygons.foreach_set('use_smooth', np.ones(len(m.polygons), bool)); m.set_sharp_from_angle(angle=math.radians(50 if art in ('rund', 'seil') else 35 if art == 'brett' else 70))
    return m


def zusammen(name, netze, stoff):
    obs = []
    for m in netze: m.materials.clear(); m.materials.append(stoff); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); obs.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = obs[0]; o.name = o.data.name = name; o.data.transform(Matrix.Scale(.01, 4)); return o


def verschatten(o, partner, weite=.4):
    """Weiche Verschattung rechnen und mit dem Ton der Ecke malnehmen."""
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 64; s.cycles.device = 'CPU'; s.render.threads_mode = 'FIXED'; s.render.threads = 4
    s.world = s.world or bpy.data.worlds.new('w'); s.world.light_settings.distance = weite
    f = o.data.color_attributes['Schatten']; o.data.color_attributes.active_color = f; n = len(f.data); ton = np.empty(n*4, np.float32); f.data.foreach_get('color', ton)
    weg = [q for q in s.objects if q is not o and q not in partner]
    for q in weg: q.hide_render = True
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    for q in weg: q.hide_render = False
    a = np.empty(n*4, np.float32); f.data.foreach_get('color', a); a = np.clip(.36+.70*a.reshape(-1, 4)[:, :1], 0, 1)
    f.data.foreach_set('color', np.c_[ton.reshape(-1, 4)[:, :3]*a*np.array([[1, .985, .965]]), np.ones(n)].astype(np.float32).ravel())


def punkt(name, ort, dreh, maß=1, **mehr):
    e = bpy.data.objects.new(name, None); e.scale = (maß,)*3; e.location = Vector(ort)*.01; e.rotation_euler = Euler([math.radians(q) for q in dreh]); e.empty_display_size = .05
    if mehr.get('modell') in bt.FERN: mehr.update(modell_fern=bt._l, knoten_fern=bt.FERN[mehr['modell']])
    for k, w in mehr.items(): e[k] = w
    bpy.context.collection.objects.link(e); return e


def unterkante(datei, knoten, dreh, maß=1):
    """Tiefster Punkt der gedrehten Ware in cm."""
    vor = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(MODELLE, datei+'.glb')); bpy.context.view_layer.update(); neu = [o for o in bpy.data.objects if o not in vor]
    R = Euler([math.radians(q) for q in dreh]).to_matrix().to_4x4(); t = min((R @ o.matrix_world @ v.co).z for o in neu if o.name.split('.')[0] in knoten for v in o.data.vertices)*100*maß
    for o in neu: bpy.data.objects.remove(o)
    return t


BILD = '../../../texturen/marktstand/marktstand_farbe.png'      # Weg von modelle/requisiten/marktstand/ zum gemeinsamen Farbbild


def auslagern(glb, png):
    """Eingebettetes Farbbild durch einen Verweis ersetzen: alle Stände teilen eine Bilddatei, Godot lädt sie nur einmal."""
    b = open(glb, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n]); daten = b[28+n:]
    if len(j['images']) != 1: raise SystemExit(f'Genau ein Farbbild erwartet: {glb}')
    bild = j['images'][0]; weg = bild.pop('bufferView'); bild.pop('mimeType', None); bild['uri'] = BILD
    S = j['bufferViews']; s = S.pop(weg); inhalt = daten[s.get('byteOffset', 0):][:s['byteLength']]; neu = bytearray()
    if os.path.exists(png) and open(png, 'rb').read() != inhalt: raise SystemExit(f'Farbbild weicht ab: {glb}')
    open(png, 'wb').write(inhalt)
    for s in S:
        neu += b'\0'*(-len(neu) % 4); o = s.get('byteOffset', 0); s['byteOffset'] = len(neu); neu += daten[o:o+s['byteLength']]
    neu += b'\0'*(-len(neu) % 4); j['buffers'][0]['byteLength'] = len(neu)
    for a in j['accessors']:
        if a.get('bufferView', -1) > weg: a['bufferView'] -= 1
    k = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode(); k += b' '*(-len(k) % 4)
    open(glb, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28+len(k)+len(neu))+struct.pack('<I4s', len(k), b'JSON')+k+struct.pack('<I4s', len(neu), b'BIN\0')+neu)


for stand, bau in bt.STAENDE.items():
    if NUR and stand not in NUR: continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    plan = bau(); farbe, LAGE = farbbild()
    st = bpy.data.materials.new('Marktstand'); st.use_nodes = True; k, l = st.node_tree.nodes, st.node_tree.links; t = k.new('ShaderNodeTexImage'); t.image = farbe
    l.new(t.outputs['Color'], k['Principled BSDF'].inputs['Base Color']); k['Principled BSDF'].inputs['Roughness'].default_value = .9; k['Principled BSDF'].inputs['Metallic'].default_value = 0; st.use_backface_culling = True
    bpy.ops.import_scene.gltf(filepath=FORMEN[stand]); roh = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}; fertig = {}
    teile = dict(plan['knoten']); namen = {n: [(n, i) for i in range(len(T))] for n, T in teile.items()}
    namen['Stand_Fern'] = namen.pop('Gestell_Fern')+namen.pop('Tisch_Fern')      # fern ein Zeichenaufruf
    auf = {}
    for n, L in namen.items():
        for ziel, M in ((fertig, [q for q in L if len(teile[q[0]][q[1]]) == 2]), (auf, [q for q in L if len(teile[q[0]][q[1]]) > 2])):
            if M: ziel[n] = zusammen(n+('' if ziel is fertig else '_auf'), [netz(roh[f'{a}_t{i}'], teile[a][i][1], plan['dach'], bt.FARBEN[stand]) for a, i in M], st)
    for o in roh.values(): bpy.data.objects.remove(o)
    boden = bpy.data.meshes.new('Boden'); boden.from_pydata([(-5, -5, 0), (5, -5, 0), (5, 5, 0), (-5, 5, 0)], [], [(0, 1, 2, 3)]); boden = bpy.data.objects.new('Boden', boden); bpy.context.collection.objects.link(boden)
    for n, o in fertig.items(): verschatten(o, [boden]+[fertig[q] for q in {'Gestell': ('Tisch',), 'Tisch': ('Gestell',), 'Tritt': ('Tisch',), 'Plane': ('Gestell',)}.get(n, ())])
    for n, o in auf.items():
        verschatten(o, [boden]+[q for m, q in fertig.items() if m in {'Plane': ('Plane',)}.get(n, ('Gestell', 'Tisch'))])
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); fertig[n].select_set(True); bpy.context.view_layer.objects.active = fertig[n]; bpy.ops.object.join()
    bpy.data.objects.remove(boden)
    for n, (x, y, z, r) in plan['punkte'].items(): punkt('Platz_'+n, (x, y, z), (0, 0, r))
    for n, datei, kn, (x, y), r, *mehr in plan['auslage']:
        k = sum((list(q.values()) for q in mehr if isinstance(q, dict)), [1])[-1]; mehr = [q for q in mehr if not isinstance(q, dict)]
        punkt('Ware_'+n, (x, y, 85.05+sum(mehr)-unterkante(datei, kn, r, k)), r, k, modell=datei, knoten=','.join(kn), sicht_m=bt.SICHT[datei.split('/')[-1]])
    for n, datei, kn, x, z, auf in plan['gehaengt']: punkt('Ware_'+n, (x, bt.WX, z-auf), (0, 0, 0), modell=datei, knoten=','.join(kn), sicht_m=bt.SICHT[datei.split('/')[-1]])
    for n, datei, kn, leer, ort, r, z in plan.get('lager', ()): punkt('Lager_'+n, ort, (0, 0, r), modell=datei, knoten=kn, knoten_leer=leer, sicht_m=bt.SICHT_LAGER[kn], **z)
    bpy.ops.object.select_all(action='SELECT')
    for n, o in fertig.items(): o.data.calc_loop_triangles(); print('NETZ', stand, n, len(o.data.loop_triangles), 'Dreiecke, m %.2f x %.2f x %.2f' % tuple(o.dimensions))
    ziel = os.path.join(AUSGABE, stand+'.glb')
    e = bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', use_selection=True, export_image_format='WEBP' if False else 'AUTO', export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_extras=True, export_yup=True, export_animations=False, export_skins=False, export_morph=False)
    DATEIEN.append(exportiert(e, ziel)); auslagern(ziel, os.path.join(AUSGABE, 'marktstand_farbe.png'))

if DATEIEN: DATEIEN.append(os.path.join(AUSGABE, 'marktstand_farbe.png'))
for d in DATEIEN: print('DATEI', d, os.path.getsize(d)//1024, 'KB')
print('AUSGABEORDNER', AUSGABE)
