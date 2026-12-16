"""Füllhäuser aus dem Zeilenbaukasten. Blender -b -t 4 --python fuellhaeuser.py -- ZIEL --satz
Benötigt Pillow im Python-Pfad. Bei g3_ziegel allein bleiben die übrigen Felder des Projektatlas
erhalten. Andere einzelne Module dienen zur Vorschau mit eigenem Atlas.
Ausgabe relativ zu ZIEL mit Projektpfaden. Nur in ein neues Ziel schreiben.
Nutzt das abgenommene v3i-Netz und die Ankerdaten der Parzellen. Der Eingang entsteht an der Straßenfront.
"""
from pathlib import Path
import math
import sys
import json
import struct
import time

import bpy
import numpy as np
from mathutils import Vector

sys.dont_write_bytecode = True
HIER = Path(__file__).resolve().parent
PROJEKT = HIER.parents[2]
sys.path.insert(0, str(HIER))
import eck_l as E
Z = E.Z
MODELLE = Path('game/assets/modelle/gebaeude')
ANKER = json.loads((HIER / 'fuellhaus_anker.json').read_text(encoding='utf8'))
# Die gesonderte G6-Studie verwendet die Anker der vorhandenen G6-Parzelle.
for stufe in range(3):
    key = 'f_g6_stroh_lod'+str(stufe)
    ANKER[key.replace('stroh','ziegel')] = json.loads(json.dumps(ANKER[key]).replace('g6_stroh','g6_ziegel'))
# Breite, Höhe der Silhouette, Rücksprung an den beiden Seiten.
MASSE = {
    'g3_ziegel': (3., 5.34, .27),  # ausschließlich angeschnittene Kulissenzeilen
    'g4_stroh': (5., 6.2, .88), 'g4_ziegel': (6., 6.2, .61),
    'g6_stroh': (7.5, 7.4, .75), 'g8_ziegel': (8.5, 7.8, .70),
    't6_stroh': (10., 7.8, 1.10), 't6_ziegel': (8.5, 7.8, .67),
    't8_stroh': (10.5, 7.8, .94), 't8_ziegel': (12., 7.8, .66),
    'g6_ziegel': (7.5, 7.4, .75),  # gesonderte Studie, kein Eintrag in der Spielauswahl
    'eck_l_ziegel': (14., 7.794, .35),
    'eck_l_stroh': (14., 7.7, .35),
}

for stufe in range(3):
    name = 'g3_ziegel_lod' + str(stufe)
    ANKER['f_' + name] = [name, [
        dict(name='Anker_Schornstein', translation=[1.68, 6.04, -5.3]),
        dict(name='Anker_Dach1', translation=[1.5, 5.34, -4.]),
        dict(name='Anker_Fenster1', translation=[1.5, 4.12, -.38]),
        dict(name='Anker_Fenster2', translation=[1.5, 1.65, -7.62]),
        dict(name='Anker_Fenster3', translation=[1.5, 4.12, -7.62]),
    ]]


def tuer_paar(modul, x, tiefe, hoehe=0., links=False):
    # Die Außenseite ergibt sich aus dem Weg von der Schwelle zum Vorplatz.
    # Beim T8 Ziegel trägt der Zugang der breiten Fassade im NAS-Prüfer die Nummer 3.
    suffix = '_3' if modul == 't8_ziegel' else ''
    drehung = [0, math.sqrt(.5), 0, math.sqrt(.5)] if links else [0, 1, 0, 0]
    vorplatz = [x-.2, hoehe+.02, -tiefe] if links else [x, hoehe+.02, .2-tiefe]
    return (dict(name='Tuer_' + modul + suffix, translation=[x, hoehe, -tiefe], rotation=drehung),
            dict(name='Anker_Tuer' + suffix, translation=vorplatz, rotation=drehung))


def strassentuer(modul):
    """Schwellenmitte (X, Tiefe). Im 3-m-Giebel liegt die Tür mittig, im G4 neben dem Fenster."""
    if modul.startswith('eck_l'):
        return 10.12, .35
    x = {'g4_stroh': 1.89, 'g4_ziegel': 3.03243, 'g6_stroh': 3.87395}.get(modul, MASSE[modul][0] / 2)
    return x, .51 if modul.startswith('t') else .36 if modul in ('g4_ziegel', 'g6_stroh', 'g6_ziegel') else .38


def fix10(lod):
    data = (PROJEKT / MODELLE / 'zeilen/strohdach_mensch_s1_v3i.glb').read_bytes()
    n = struct.unpack_from('<I', data, 12)[0]
    doc = json.loads(data[20:20+n])
    def lese(i):
        a = doc['accessors'][i]
        b = doc['bufferViews'][a['bufferView']]
        k = {'VEC3': 3, 'VEC4': 4, 'VEC2': 2, 'SCALAR': 1}[a['type']]
        typ = {5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']]
        start = 28+n+b.get('byteOffset', 0)+a.get('byteOffset', 0)
        return np.frombuffer(data, typ, count=a['count']*k, offset=start).reshape(-1, k)
    m = doc['meshes'][lod]['primitives'][0]
    a = {k: lese(v) for k, v in m['attributes'].items()}
    p = a['POSITION'][:, [0, 2, 1]] * [1., -1., 1.]
    uv = a['TEXCOORD_0'].astype(float)
    band = a['TEXCOORD_1']
    # Ein ganzzahliger U-Versatz markiert nur die Alpha-Falte. UV2 bleibt komplett für AO.
    rand = band[:, 1] > .5
    uv[rand] = band[rand] + [24, 0]
    rgb = a['COLOR_0'][:, :3]
    farbe = rgb / np.iinfo(rgb.dtype).max
    return np.c_[p, uv, farbe], lese(m['indices']).reshape(-1, 3)



def reet_leicht(p, ind, eck, fern):
    """Stützpunkte aus Fix 10 neu verbinden. Alle acht Profilzüge teilen die gleiche Auswahl."""
    from mathutils.geometry import delaunay_2d_cdt
    n = 368
    assert len(ind) == 16546
    rand = ind[-16*n:].reshape(8, n, 2, 3)
    assert np.all(p[rand[3:5], 3] > 15)
    # Ecken und First der beiden Giebel behalten. Im Eckhaus teilen zwei
    # gekürzte Häute das Budget. Die Fernstufe braucht weniger Längsreihen.
    schritt = (7 if fern else 5) if eck else (5 if fern else 2)
    raster = (.31 if fern else .246) if eck else (.246 if fern else .157)
    auswahl = []
    i = 0
    for breite in (94, 70, 94, 70):
        auswahl.extend(range(i, i+10, min(5, schritt)))
        i += 10
        auswahl.extend(range(i, i+breite, schritt))
        if breite == 70:
            auswahl.append(i+breite//2)
        i += breite
    # Die vier Spitzen bestimmen die unveränderte Hüllbox.
    spitzen = p[rand[3,:,0,1],:2]
    auswahl.extend(spitzen.argmin(0))
    auswahl.extend(spitzen.argmax(0))
    auswahl = sorted(set(auswahl))
    neu = []
    for j, ring in enumerate(rand):
        for a,b in zip(auswahl, auswahl[1:]+[n]):
            # Bei der letzten Kante den UV-Endwert des letzten Segments benutzen.
            if j == 4:
                quad = [ring[a,0,0],ring[a,0,1],ring[b-1,1,1],ring[b-1,1,2]]
                schnitt = [[0,1,3],[1,2,3]]
            else:
                quad = [ring[a,0,0],ring[a,0,1],ring[b-1,0,2],ring[b-1,1,2]]
                schnitt = [[0,1,2],[0,2,3]]
            neu.extend(np.array(quad)[schnitt])
    # Die Oberseite enthält die Originalhöhen, Farbwerte und UVs. Pro
    # Rasterfeld den Punkt mit dem kleinsten Abstand zur Mitte behalten.
    grenze = len(ind) - 16*n
    boden = n + 2*80 - 2
    for unten, stueck in [(False, ind[:grenze-boden]), (True, ind[grenze-boden:grenze])]:
        aussen = rand[7 if unten else 0, :, 0, 1 if unten else 0]
        kante = set(map(tuple,p[aussen,:2]))
        innen = {}
        for k in np.unique(stueck):
            x, y = p[k,:2]
            if (x,y) in kante or not (.16 < x < 5.84 and -.80 < y < 8.40):
                continue
            u, v = round((x-3)/raster), round(y/raster)
            dist = ((x-3)-u*raster)**2 + (y-v*raster)**2
            key = (x,y) if unten else (u,v)
            if key not in innen or dist < innen[key][0]:
                innen[key] = dist, k
        ids = np.r_[aussen[auswahl], [t[1] for t in innen.values()]].astype(int)
        xy = p[ids,:2]
        vs, _, fs, *_ = delaunay_2d_cdt([Vector(v) for v in xy], [], [list(range(len(auswahl)))], 1, .00001)
        assert np.allclose(vs, xy, atol=1e-5)
        tri = ids[np.array(fs)]
        neu.extend(tri[:,::-1] if unten else tri)
    return np.array(neu)


def stroh(d, lod, quer, eck, breite, first, rueck, leicht):
    reduzieren = (leicht and lod == 0) or lod == 1
    p, ind = fix10(0 if reduzieren else lod)
    if reduzieren:
        ind = reet_leicht(p, ind, eck, lod == 1)
    x, y, z = p[:, :3].T
    # Der First, die untere Dachfläche und der Grundriss teilen dieselbe Abbildung.
    span = 7.76 if eck else 8.8 if quer else breite
    laenge = 14.45 if eck else breite if quer else 8.8
    faktor = span / (x.max()-x.min())
    tg = (first - .76 - 3.08) / (span / 2 - rueck)
    vorgabe = math.tan(math.radians(50))
    z[:] = first - .76 + (z - (5.6 + 2.75 * vorgabe + .01)) * (tg*faktor / vorgabe)
    x[:] = (x - x.min()) * faktor
    y[:] = (y - y.min()) * laenge / (y.max()-y.min())
    if quer:
        p[:, :2] = np.c_[breite - y, x - .4]
    else:
        x += 6.24 if eck else 0.
        y -= .45 if eck else .4

    def flaeche(q):
        d.flaechen.append(([tuple(k[:3]) for k in q], [tuple(k[3:5]) for k in q],
                           'Stroh', [tuple(k[5:8]) for k in q], True))

    if not eck:
        for tri in ind:
            flaeche(p[tri])
        return
    # Gemeinsamer Gehrungsschnitt durch beide Dachhäute. Den zweiten Flügel
    # aus derselben Schnittlinie spiegeln, inklusive UVs und Bündeltönung.
    def delta(k):
        return (k[0]-6.24) / 7.76 - (k[1]-6.30) / 7.70
    for tri in ind:
        poly = p[tri]
        q = []
        for i, b in enumerate(poly):
            a = poly[i-1]
            u, v = delta(a), delta(b)
            if (u < 0) != (v < 0):
                q.append(a + (b-a) * (u / (u-v)))
            if v >= 0:
                q.append(b)
        for i in range(1, len(q)-1):
            t = np.array([q[0], q[i], q[i+1]])
            flaeche(t)
            t[:, :2] = np.c_[6.24+(t[:, 1]-6.30)*7.76/7.70, 6.30+(t[:, 0]-6.24)*7.70/7.76]
            flaeche(t[::-1])



def gaube(haus, dach, modul, lod, w, first, tg):
    """Giebelgaube wie wohnhaus_mensch_s23, in Ortskoordinaten der Zeilenwand."""
    quer = modul.startswith('t')
    seite = {'g4_ziegel':3.05,'g6_ziegel':2.5,'g8_ziegel':4.8,
             't6_ziegel':5.2,'t8_ziegel':4.55}[modul]
    halb = .78
    span = 8.8 if quer else w
    fuss = span*.16
    mitte = Vector((seite, fuss-.4, 0) if quer else (w-fuss, seite, 0))
    u = Vector((1,0,0) if quer else (0,1,0))
    innen = Vector((-u.y,u.x,0))
    def p(x,y,z):
        return mitte + u*x + innen*y + Vector((0,0,z))
    z0 = first - (span/2-fuss)*tg
    traufe = z0+1.12
    spitze = traufe+.78
    kern = p(0,.35,z0+.65)
    vorn = Z.Ebene(p(0,0,0),u,(0,0,1),kern)
    loch = (-.36,.36,z0+.32,z0+.92)
    Z.S['holzlage'] = None
    poly = [(-halb,z0-.09),(halb,z0-.09),(halb,traufe),(0,spitze),(-halb,traufe)]
    Z.gefachflaeche(haus,vorn,poly,1.3,[loch],.29)
    Z.fenster(haus,vorn,loch,laeden=False)
    for x in (-.71,.71):
        haus.brett('Fachwerk',p(x,0,z0),p(x,0,traufe),.12,-innen,'balken_b',tiefe=.045)
    for z in (z0+.12,traufe-.04):
        haus.brett('Fachwerk',p(-.65,0,z),p(.65,0,z),.11,-innen,'balken_a',tiefe=.04)
    for s in (-1,1):
        eb = Z.Ebene(p(s*halb,0,0),innen,(0,0,1),kern)
        Z.gefachflaeche(haus,eb,[(0,z0-.09),(1.21/tg,traufe),(0,traufe)],1.3,[],.35)
        # Dachflächen bis knapp in die Hauptdeckung ziehen, damit die Kehle schließt.
        h = .95*math.sqrt(2)
        Z.dachflaeche(dach,[(0,0), (1.38/tg+.12,0), (2.33/tg+.12,h), (0,h)],
                      p(s*.95,-.12,traufe+.01), innen, -s*u+Vector((0,0,1)),
                      kern, kanten=(0,3), karten=False, stirn=False)
    Z.first(dach,p(0,-.12,spitze+.18),p(0,2.18/tg,spitze+.18),
            u*.16-Vector((0,0,.11)), -u*.16-Vector((0,0,.11)),kern)
    return mitte, innen, u, tg


def patina(dach, modul, lod, gaubenlage):
    """Vorhandene Ziegelreihen unterteilen. Kein zusätzliches Material oder Bild."""
    import random
    rnd = random.Random(730+sum(map(ord,modul)))
    neu = []
    farben = []
    eck = modul.startswith('eck')
    grund = 3.2 if eck else min(q.z for t in dach.flaechen for q in t[0])+.18
    def alter(q, ton):
        x,y,z = q
        nass = max(0.,1-max(0.,z-grund)/1.02)
        if eck and x >= 6.1 and y >= 6.16 and x < E.XA and y < E.YB:
            nass += .92*math.exp(-((x-6.24-(y-6.3)*7.76/7.7)/.36)**2)
        elif gaubenlage:
            o,v,u,tg = gaubenlage
            ab = (q-o).dot(v)
            dist = abs((q-o).dot(u))
            if -.08 < ab < 2.2/tg:
                nass += .85*math.exp(-((dist-max(0.,2.08-ab*tg))/.36)**2)
        staerke = min(1.,nass)*(.64+.23*math.sin(3*x+4*y)+.13*math.cos(7*y-5*x))
        return np.clip([ton-.64*staerke, ton+.065+.15*staerke, ton+.034-.23*staerke],.28,1.)
    def ablegen(pts,uv,ton):
        neu.append((pts,uv,'Stroh',None,False))
        farben.extend(alter(q,ton) for q in pts)
    for t in dach.flaechen:
        pts,uv,stoff,_,_ = t
        norm = (pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized()
        if len(pts)!=4 or norm.z < .25 or stoff!='Stroh':
            neu.append(t)
            farben.extend([(.88,.9,.88)]*len(pts))
            continue
        j = max(range(4),key=lambda i:(pts[(i+1)%4]-pts[i]).length)
        a,b,c,d = [pts[(i+j)%4] for i in range(4)]
        u,v,w,x = [Vector(uv[(i+j)%4]) for i in range(4)]
        n = max(1,round((b-a).length/(.48 if lod==0 else 1.7)))
        for k in range(n):
            l,r = k/n,(k+1)/n
            p0,p1,p2,p3 = a.lerp(b,l),a.lerp(b,r),d.lerp(c,r),d.lerp(c,l)
            coords = [u.lerp(v,l),u.lerp(v,r),x.lerp(w,r),x.lerp(w,l)]
            ton = rnd.uniform(.72,.99)
            ablegen([p0,p1,p2,p3],coords,ton)
            if not lod and n>=6 and rnd.random()<.056:
                # Wenige angeschobene Pfannen vor der durchlaufenden Lage, 8 bis 26 mm.
                links = rnd.uniform(.07,.38)
                def schmal(a,b):
                    return [a.lerp(b,links), a.lerp(b,links+.44)]
                basis = schmal(p0,p1)+schmal(p3,p2)[::-1]
                tex = schmal(coords[0],coords[1])+schmal(coords[3],coords[2])[::-1]
                # Wie beim Reet kennzeichnet der U-Versatz um ganze Kacheln nur den Zusatz.
                # Im Winter sinken diese Pfannen in die lückenlose Grundfläche.
                tex = [q + Vector((24.,0.)) for q in tex]
                unten = min(q.z for q in basis)
                kante = [q+norm*(.026 if q.z<unten+.035 else .008) for q in basis]
                ablegen(kante,tex,rnd.uniform(.78,.97))
                for i in range(4):
                    ablegen([basis[i-1],basis[i],kante[i],kante[i-1]],
                            [tex[i-1],tex[i],tex[i]+Vector((0,.001)),tex[i-1]+Vector((0,.001))],.62)
    dach.flaechen = neu
    return farben

# Geschlossene Grundhaut für AO und Schnee. Das Ziegelprofil entsteht nach dem Backen.
def ziegel(d, lod, quer, w, first, tg):
    span, laenge = (8.8, w) if quer else (w, 8.8)
    def punkt(x, y, z):
        return Vector((w-y, x-.4, z) if quer else (x, y-.4, z))
    innen = punkt(span/2, laenge/2, 2)
    for seite in (-1, 1):
        a = punkt(0, laenge, first-span*tg/2) if seite < 0 else punkt(span, 0, first-span*tg/2)
        b = punkt(0, 0, a.z) if seite < 0 else punkt(span, laenge, a.z)
        c = punkt(span/2, 0 if seite < 0 else laenge, first)
        h = (c-b).length
        Z.dachflaeche(d, [(0, 0), (laenge, 0), (laenge, h), (0, h)], a, b-a, c-b, innen,
                      kanten=(0, 1, 3), karten=False, stirn=False)
    a, b = punkt(span/2, 0, first), punkt(span/2, laenge, first)
    r = punkt(span/2+.35, 0, first-.35*tg+.1) - a
    l = punkt(span/2-.35, 0, first-.35*tg+.1) - a
    Z.first(d, a, b, l, r, innen)


def bau(modul, lod, leicht):
    w, first, ein = MASSE[modul]
    quer, eck = modul[0] == 't', modul[0] == 'e'
    reet = modul.endswith('stroh')
    E.MODUL = modul
    E.stil_setzen(lod)
    Z.FELDSTEIN = lod < 2
    if modul == 'eck_l_ziegel':
        return E.haus_lod2() if lod == 2 else E.haus_bauen(lod)[:2]
    haus, dach = (Z.Teil(name, Z.BA, saat=i) for i, name in enumerate(('haus', 'dach'), 77))
    if lod == 2 and eck:
        return E.haus_lod2()
    marker = ANKER['f_'+modul+'_lod0'][1]
    tx, ty = strassentuer(modul)
    fenster = [Vector((x, -z, 0)) for a in marker if a['name'].startswith('Anker_Fenster')
               for x, y, z in [a['translation']] if y < 3.]
    x0, x1 = ein, w-ein
    y0, y1 = (.51, 7.49) if quer else (.38, 7.62)
    if not eck:
        y0 = ty
        for a in marker:
            if a['name'].startswith('Tuer_') and a['translation'][2] < -7:
                y1 = min(7.64, -a['translation'][2])
    span = 7.76 if eck else 8.8 if quer else w
    rand = .50 if eck else y0+.4 if quer else ein
    hoehe = 3.08 if reet else 3.36
    tg = (first - (.76 if reet else .20) - hoehe) / (span/2 - rand)
    innen_first = first - (.76 if reet else Z.S['dick'] * math.hypot(1, tg))
    hoehe = innen_first - tg * (span/2-rand)
    if eck:
        # Hof wie beim Ziegel-Eckhaus, Eingang am vorderen Giebel.
        a, b = 6.24+rand, w-rand
        c, d = 6.30+rand*7.7/7.76, w-rand*7.7/7.76
        umriss = [(a,.35), (b,.35), (b,d), (.35,d), (.35,c), (a,c)]
        giebel = (0, 3)
        for x0,x1,y0,y1 in [(a,b,.35,d),(.35,a,c,d)]:
            haus.vieleck('Bruchstein', [Vector((x,y,0)) for x,y in [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]],
                         [(0.,.5)]*4, weg_von=(x0,y0,1))
    else:
        umriss = [(x0,y0), (x1,y0), (x1,y1), (x0,y1)]
        giebel = (1, 3) if quer else (0, 2)
        haus.vieleck('Bruchstein', [Vector((x,y,0)) for x,y in umriss], [(0.,.5)]*4, weg_von=(w/2,4,1))
    for j, (xx, yy) in enumerate(umriss):
        o = Vector((xx, yy, 0))
        v = Vector((*umriss[(j+1) % len(umriss)],0))-o
        b, u = v.length, v.normalized()
        innen = o + Vector((-u.y, u.x, 1))
        eb = Z.Ebene(o, u, (0,0,1), innen)
        if lod == 2:
            ob = first - (span/2-rand)*tg
            poly = [(0,0), (b,0), (b,ob)] + ([(b/2,first)] if j in giebel else []) + [(0,ob)]
            haus.vieleck('Lehmputz', [eb.p(s,z) for s,z in poly], [(0.,.5)]*len(poly), weg_von=innen)
            continue
        def achsen(punkte):
            return sorted((p-o).dot(u) for p in punkte if abs((p-o).dot(eb.n())) < .65 and .66 < (p-o).dot(u) < b-.66)
        tore = [tx - xx] if j == 0 else []
        oeff = [(s-.48,s+.48,0,2.15,'tuer') for s in tore]
        fa, fz = Z.fenster_hoehen(0., hoehe, True)
        felder = achsen(fenster)
        if modul == 'g3_ziegel' and j != 2:
            # Nur die Tür vorn und geschlossene Fachwerk-Brandwände an beiden Seiten.
            felder = []
        elif not felder:
            felder = [b*.25,b*.75] if b >= 4.5 else [b/2]
        for s in felder:
            if all(s+.40 < l-.26 or s-.40 > r+.26 for l,r,*_ in oeff):
                oeff.append((s-.40,s+.40,fa,fz,'fenster'))
        Z.geschoss(haus, eb, b, 0., hoehe, sorted(oeff), 'fachwerk', [], modul,
                    sockel=True, hoch=0. if j in giebel else .10)
        if j in giebel:
            # Giebel und Kehlbalken erhalten dieselbe Neigung wie die Dachunterseite.
            poly = [(0,hoehe),(b,hoehe),(b,hoehe+.10),(b/2,innen_first+.10),(0,hoehe+.10)]
            loch = (b/2-.30,b/2+.30,hoehe+.46,hoehe+1.23)
            Z.gefachflaeche(haus, eb, poly, innen_first-hoehe, [loch], haus.zufall.random())
            Z.giebel_holzlage(haus, eb, b, hoehe, innen_first, b/2, loch)
    if lod == 2:
        for side in (-1,1):
            def punkt(i,k):
                s = span/2 + side*(1-k)*span/2
                x, y = (w*i,s-.4) if quer else (s,8.8*i-.4)
                return Vector((x,y,first-(1-k)*span/2*tg))
            dach.vieleck('Stroh', [punkt(i,k) for i,k in [(0,0),(1,0),(1,1),(0,1)]], [(0.,.5)]*4, weg_von=(w/2,4,1))
    else:
        x, z, y = next(a['translation'] for a in marker if a['name']=='Anker_Schornstein')
        Z.schornstein(haus, x, -y, first-2.2, z-(.15 if reet else .28))
        if not reet:
            # Offener Kranz unter dem unveränderten Rauchanker.
            for s in (-1,1):
                u, v = x+s*.21, -y+s*.21
                haus.kasten('Bruchstein',(u-.065,-y-.275,z-.181),(u+.065,-y+.275,z-.05),'bruchstein')
                haus.kasten('Bruchstein',(x-.145,v-.065,z-.181),(x+.145,v+.065,z-.05),'bruchstein')
        if reet:
            stroh(dach, lod, quer, eck, w, first, rand, leicht)
        else:
            ziegel(dach, lod, quer, w, first, tg)
    return haus, dach

def sockel_fern(haus):
    """Gleicher Umriss und dieselben Fugen. Pro Stein nur noch ein Fächer."""
    teile = []
    for i, t in enumerate(haus.flaechen):
        if t[2] == 'Bruchstein' and t[4]:
            # feldstein._stein liefert nacheinander Mitte und zwei Flankendreiecke.
            if not teile or teile[-1][2] != 'Bruchstein' or not teile[-1][4]:
                beginn = i
            if (i-beginn) % 3:
                continue
            if (i-beginn) % 21 == 0:
                stein = haus.flaechen[i:i+21]
                mitte, textur = next((p, uv) for p, uv in zip(t[0], t[1])
                                    if p in stein[3][0] and p in stein[6][0])
                richtung = sum(((f[0][1]-f[0][0]).cross(f[0][2]-f[0][0]) for f in stein), Vector())
            flanke = haus.flaechen[i+1]
            paar = [(q,uv) for q,uv in zip(flanke[0],flanke[1]) if q not in t[0]]
            assert len(paar) == 2
            punkte = [mitte, paar[0][0], paar[1][0]]
            uv = [textur, paar[0][1], paar[1][1]]
            if (punkte[1]-punkte[0]).cross(punkte[2]-punkte[0]).dot(richtung) < 0:
                punkte.reverse()
                uv.reverse()
            teile.append((punkte, uv, *t[2:]))
        else:
            teile.append(t)
    haus.flaechen = teile


def objekt(modul, lod, name, leicht):
    haus, dach = bau(modul,lod,leicht)
    if lod == 1:
        sockel_fern(haus)
    wand = 'Fuellhaus_'+modul
    reet = modul.endswith('stroh')
    decke = 'Stroh' if reet else 'Dachziegel'
    mats = {m: bpy.data.materials.new(m) for m in [wand, decke, 'Fenster']}
    for m in mats.values():
        m.use_nodes = True
    abb = {s: ('Fenster' if s == 'Fenster' else wand) for s in E.ABB_HAUS}
    if not reet and lod < 2:
        lage = None
        if modul not in ('eck_l_ziegel', 'g3_ziegel'):
            w, first, ein = MASSE[modul]
            quer = modul.startswith('t')
            tg = (first-.20-3.36)/(3.49 if quer else w/2-ein)
            lage = gaube(haus,dach,modul,lod,w,first,tg)
        farbwerte = patina(dach,modul,lod,lage)
    obj = E.netz_bauen(name, [(haus,abb), (dach,{s:decke for s in E.ABB_DACH})], mats)
    if lod < 2:
        mesh = obj.data
        farbe = mesh.color_attributes.new(name='Col', type='FLOAT_COLOR', domain='CORNER')
        werte = np.ones((len(mesh.loops),4),dtype='f')
        werte[:,:3] = .5
        if reet:
            werte[-len(dach.flaechen)*3:,:3] = np.asarray([t[3] for t in dach.flaechen]).reshape(-1,3)
        else:
            werte[-len(farbwerte):,:3] = farbwerte
        farbe.data.foreach_set('color',werte.ravel())
        for p in mesh.polygons:
            p.use_smooth = reet and mesh.materials[p.material_index].name == decke
    # Die Steine teilen geglättete Flanken. Holz und Ausfachung bleiben scharf.
    for i, t in enumerate(haus.flaechen):
        if t[2] == 'Bruchstein' and t[4]:
            obj.data.polygons[i].use_smooth = True
    return obj

def profilflaeche(extra, ecken, richtung, ton=1.):
    a = np.array(ecken)
    norm = np.cross(a[1,:3]-a[0,:3], a[2,:3]-a[0,:3])
    norm /= max(np.linalg.norm(norm), 1e-10)
    if np.dot(norm, richtung) < 0:
        a = a[::-1]
        norm = -norm
    a[:,3:6] = norm
    a[:,10:13] *= ton
    extra.append(a[[0,1,2]])
    if len(a) == 4:
        extra.append(a[[0,2,3]])

def traufziegel(a, b, aus, zufall, flaeche):
    """Gemeinsame Pfannen an der Traufe von Füll- und Wohnhäusern (Spielkoordinaten)."""
    hoch = np.array([0., 1., 0.])
    # Schmale, versetzt gebrannte Biber mit gefasten Ecken. Unterseite und
    # Schnitt schließen am zurückgesetzten Brett. Keine zusätzliche Textur.
    breite = np.linalg.norm(b[:3]-a[:3])
    anzahl = max(1, round(breite/.215))
    # Je Spitze eine einzelne Tonpfanne aus dem S2-Band zwischen zwei Fugen.
    fugen = (88,136,181,231,275,316,356,402,451,492,535)
    for k in range(anzahl):
        tiefe = zufall.uniform(.048,.059)
        farbe = zufall.uniform(.85,1.0)
        dicke = zufall.uniform(.023,.030)
        j = zufall.randrange(len(fugen)-1)
        def punkt(t,weg):
            q = a+(b-a)*((k+t)/anzahl)
            q[:3] += aus*weg - hoch*weg*.83
            q[6] = (fugen[j]+3+t*(fugen[j+1]-fugen[j]-6))/2048.
            q[7] = .224+weg*.34
            q[10:13] = [.92,.92,.89]
            return q
        ring = [punkt(.008,0),punkt(.992,0),punkt(.978,tiefe*.64),
                punkt(.84,tiefe),punkt(.16,tiefe),punkt(.022,tiefe*.64)]
        basis = np.array(ring)
        basis[:,:3] -= hoch*dicke
        basis[:,7] -= .007
        # Mittleres Stück und die beiden abgeschrägten Ecken.
        for kontur,richtung,ton in ((ring,hoch,farbe),(basis,-hoch,.53)):
            flaeche([kontur[i] for i in (0,1,2,5)],richtung,ton)
            flaeche([kontur[i] for i in (5,2,3,4)],richtung,ton)
        for i in range(1,6):
            j = (i+1)%6
            r = (ring[i][:3]+ring[j][:3]-ring[0][:3]-ring[1][:3])*.5
            flaeche([ring[i],ring[j],basis[j],basis[i]],r,farbe*.79)

def ziegelprofil(attrs, loops, lod, anzahl_traufen=4):
    """Überdeckung nach dem AO-Backen. UV2 bleibt auf der geschlossenen Dachhaut.
    Im Sommer zeichnet die Stirn den Schatten. Im Schnee schließt COLOR.a die Stufen.
    Die äußere Traufkante bleibt innerhalb der Parzelle.
    """
    import random
    zufall = random.Random(2615)
    roh = np.column_stack(list(attrs.values()))[loops].astype(float).reshape(-1, 3, 14)
    # Position, Normale, UV, UV2, RGBA. Spielkoordinaten, Y zeigt nach oben.
    p, n, uv = roh[:, :, :3], roh[:, :, 3:6], roh[:, :, 6:8]
    hoch = np.array([0., 1., 0.])
    extra = []
    def einheit(v):
        return v / max(np.linalg.norm(v), 1e-10)
    def flaeche(ecken, richtung, ton=1.):
        profilflaeche(extra, ecken, richtung, ton)

    # Die alten Ziegelstirnen deckten auch die hölzerne Unterkonstruktion ab.
    # An Traufe und Ortgang liegt darunter jetzt das Brett aus dem S2-Atlas.
    v = uv[:,:,1]
    stirn = ((np.abs(n[:,0,1]) < .001) & (np.abs(v.min(1)-.23) < .0001)
             & (np.abs(v.max(1)-.245) < .0001))
    traufen = []
    for i in np.flatnonzero(stirn):
        oben = p[i,v[i] > .24]
        if len(oben) == 2 and abs(oben[0,1]-oben[1,1]) < .0001:
            traufen.append((oben[0].copy(), oben[1].copy(), n[i,0].copy()))
        v[i] = np.where(v[i] > .24, .343, .405)
    assert len(traufen) == anzahl_traufen, len(traufen)
    # Den Brettabschluss hinter die Ziegel rücken. Alle gemeinsamen Eckpunkte
    # einschließlich der Untersicht und der Kehle erfahren dieselbe Verschiebung.
    original = p.copy()
    for a,b,aus in traufen:
        axis = einheit(b-a)
        s = (original-a) @ axis
        dist = (original-a) @ aus
        h = original[:,:,1]-a[1]
        rand = ((s >= -.0001) & (s <= np.linalg.norm(b-a)+.0001) &
                (np.abs(dist) < .0001) & (h >= -.30) & (h <= .0001))
        p[rand] -= .059*aus

    # Die Oberseite jeder Lage bleibt am Kopf auf der Grundfläche. An ihrer
    # Unterkante entsteht eine echte Nase. Innenkanten der Teilstücke entfallen.
    reihen = {}
    profil = ((n[:,0,1] > .25) & (v.min(1) >= .1874) & (v.max(1) <= .2501)
              & (uv[:,:,0].min(1) < 15) & (np.abs(v.max(1)-.25) < .0001))
    for i in np.flatnonzero(profil):
        unten = v[i] > .2499
        aus = einheit(n[i,0]*[1.,0.,1.])
        ort = original[i,unten][0]
        key = tuple(np.round([*aus, ort[1], ort@aus], 3))
        if key not in reihen:
            traufe = any(abs(ort[1]-a[1]) < .0002 and abs((ort-a)@richtung)<.0002
                         and aus@richtung>.99 for a,b,richtung in traufen)
            reihen[key] = (traufe, aus, [], [])
        traufe, _, fuss, kopf = reihen[key]
        hebung = .043 if traufe else .032
        p[i,unten,1] += hebung
        if not traufe:
            roh[i,unten,13] = 0.
        fuss.extend(roh[i,unten])
        kopf.extend(roh[i,~unten])

    # Schon vorhandene einzeln angehobene Pfannen folgen dem Neigungswechsel.
    einzeln = uv[:,:,0].min(1) > 15.
    f = np.clip((v[einzeln]-.1875)/.0625,0,1)
    p[einzeln,:,1] += .032*f
    roh[einzeln,:,13] = 1.-f

    for traufe, aus, fuss, kopf in reihen.values():
        axis = np.cross(aus,hoch)
        def sortierung(q):return q[:3]@axis
        a,b = min(fuss,key=sortierung).copy(),max(fuss,key=sortierung).copy()
        if np.linalg.norm(a[:3]-b[:3]) < .0001:continue
        # Deckung geradlinig schließen, auch an den schrägen Ortgängen der L-Ecke.
        # Die AO-Koordinaten verschiedener Inseln dürfen nicht interpoliert werden.
        b[8:10] = a[8:10]
        def unten(q):
            x = q.copy()
            x[1] -= .043 if traufe else .032
            x[7] -= .008
            x[13] = 1.
            return x
        flaeche([a,b,unten(b),unten(a)],aus,.62)
        if kopf:
            for e,h,richtung in ((a,min(kopf,key=sortierung),-axis),(b,max(kopf,key=sortierung),axis)):
                h = h.copy()
                h[8:10] = e[8:10]
                if np.linalg.norm(np.cross(h[:3]-e[:3],hoch)) > .0001:
                    flaeche([e,unten(e),h],richtung,.83)
        if traufe:
            if not lod:
                traufziegel(a, b, aus, zufall, flaeche)
            else:
                # Dieselbe Schattenkante im Mittelabstand als durchgehende Leiste.
                c,d = a.copy(),b.copy()
                for q in (c,d):
                    q[:3] += .055*aus-.046*hoch
                    q[7] -= .012
                flaeche([a,b,d,c],hoch)
                flaeche([c,d,unten(d),unten(c)],aus,.72)
                flaeche([unten(a),unten(b),unten(d),unten(c)],-hoch,.56)
                flaeche([a,c,unten(c),unten(a)],-axis)
                flaeche([b,d,unten(d),unten(b)],axis)
    x = np.concatenate((roh,np.array(extra))).reshape(-1,14)
    assert sum(1 for r in reihen.values() if r[0]) == anzahl_traufen
    return dict(POSITION=x[:,:3],NORMAL=x[:,3:6],TEXCOORD_0=x[:,6:8],
                TEXCOORD_1=x[:,8:10],COLOR_0=x[:,10:14]), np.arange(len(x))


def anschluesse(modul, lod, stoff, attrs, loops, atlas):
    """Nach dem Backen: doppelte Stirnflächen vermeiden und die verdeckten
    Kontaktstellen der nun sichtbaren Hölzer und Pfannen nachführen."""
    from PIL import ImageDraw, ImageChops

    ind = loops.reshape(-1, 3)
    p = attrs['POSITION'][ind]
    n = attrs['NORMAL'][ind[:, 0]]
    x, y, z = p.transpose(2, 0, 1)

    def kontakt(auswahl, minimum):
        # Nur die UV2-Dreiecke des Anschlusses samt linearem Filterrand.
        # Die vor dem Profilieren gebackene AO ist hier teils völlig schwarz.
        uv = attrs['TEXCOORD_1'][ind[auswahl]] * atlas.size
        assert len(uv)
        a, b = np.floor(uv.min((0, 1))).astype(int) - 1
        c, d = np.ceil(uv.max((0, 1))).astype(int) + 2
        feld = atlas.crop((a, b, c, d))
        maske = feld.copy()
        zeichner = ImageDraw.Draw(maske)
        for dreieck in uv - [a, b]:
            punkte = [tuple(q) for q in dreieck.astype(int).tolist()]
            zeichner.polygon(punkte, fill=minimum)
            zeichner.line(punkte + punkte[:1], fill=minimum, width=3)
        atlas.paste(ImageChops.lighter(feld, maske), (a, b))

    if modul == 'g3_ziegel' and stoff == 'Dachziegel':
        # Nach dem Anheben der Reihen ragen die oberen Nasen aus der Firstkappe.
        kontakt((y.max(1) > 4.81) & (n[:, 1] >= 0) & (attrs['TEXCOORD_0'][ind, 1].max(1) <= .251), 128)
    if stoff != 'Fuellhaus_' + modul:
        return loops
    if modul in ('t6_ziegel', 'g4_stroh'):
        # Die Schwelle teilt sich bisher die Ebene mit der Bodenplatte.
        # Vorn bündig lassen, zum Türblatt hin um zwei Zentimeter ansteigen.
        schwelle = (y.max(1) < .001) & (n[:, 1] > .99) & (np.ptp(x, axis=1) > .8)
        assert schwelle.sum() == 2
        ids = np.unique(ind[schwelle])
        pos = attrs['POSITION'][ids]
        tiefe = np.ptp(pos[:, 2])
        assert abs(tiefe - .14) < .001
        steigung = .02 / tiefe
        attrs['POSITION'][ids, 1] = (pos[:, 2].max() - pos[:, 2]) * steigung
        attrs['NORMAL'][ids] = np.array([0., 1., steigung]) / math.hypot(1., steigung)
        kontakt(schwelle, 130)
    if lod == 0 and modul in ('g4_stroh', 'g8_ziegel', 't6_ziegel'):
        # Die 5 cm tiefen Stirnen liegen auf Eckständer, Rähm und
        # Fußholz der Nachbarwand. Nur diese Flächen auslassen.
        hoch = np.ptp(y, axis=1) > 2
        vorn = (n[:, 2] > .99) & hoch
        stirn = np.zeros(len(ind), dtype=bool)
        for seite in ((1, -1) if modul == 'g4_stroh' else (1,)):
            flanke = (seite * n[:, 0] > .99) & hoch
            quer = seite * x
            ecke = (quer.max(1) > quer[vorn].max() - .001) & (z.max(1) > z[vorn].max() - .001)
            doppelt = ecke & ((vorn & (np.ptp(x, axis=1) < .051)) | (flanke & (np.ptp(z, axis=1) < .051)))
            assert doppelt.sum() == 4
            kontakt(ecke & (vorn | flanke) & ~doppelt, 100)
            stirn |= doppelt
            if modul in ('g4_stroh', 't6_ziegel'):
                fuss = ecke & np.isclose(y.min(1), .45) & np.isclose(y.max(1), .63)
                front = fuss & (n[:, 2] > .99)
                seitenwand = fuss & (seite * n[:, 0] > .99)
                ende = (front & (np.ptp(x, axis=1) < .051)) | (seitenwand & (np.ptp(z, axis=1) < .051))
                assert ende.sum() == 4
                kontakt((front | seitenwand) & ~ende, 80)
                stirn |= ende
        if modul == 'g4_stroh':
            # Obere Schmalseite der ersten Strebe unter dem Halmsaum.
            strebe = (x.min(1) > x[vorn].max() - .06) & (z.min(1) > -1.05) & (y.min(1) > 2.5)
            kontakt(strebe & (n[:, 1] > .7) & (n[:, 2] > .5), 100)
        return ind[~stirn].ravel()
    return loops


def export(obj, datei, lod, feld, atlas):
    """Schwelle, Vorplatz und Geometrie aller Stufen folgen derselben Tür."""
    name, anker = ANKER[datei.stem]
    modul = datei.stem[2:-5]
    tx, ty = strassentuer(modul)
    def behalten(a):
        if a['name'].startswith(('Anker_Tuer', 'Tuer_')):
            return False
        x, y, z = a['translation']
        return not (a['name'].startswith('Anker_Fenster') and y < 3 and z > -1 and abs(x - tx) < 1.14)
    nodes = [dict(name=name, mesh=0)] + [a for a in anker if behalten(a)]
    prim = []
    doc = dict(asset=dict(version='2.0', generator='Reichsgilde · Zeilenbaukasten'),
               scene=0, scenes=[dict(nodes=list(range(len(nodes))))], nodes=nodes,
               meshes=[dict(name=name, primitives=prim)], materials=[], accessors=[], bufferViews=[])
    buf = bytearray()

    def block(b):
        doc['bufferViews'].append(dict(buffer=0, byteLength=len(b), byteOffset=len(buf)))
        buf.extend(b)
        buf.extend(bytes(-len(buf) % 4))
        return len(doc['bufferViews'])-1

    def daten(a, typ=5126):
        a = np.ascontiguousarray(a, dtype={5126:'<f4',5123:'<u2',5121:'u1'}[typ])
        acc = dict(bufferView=block(a.tobytes()), count=len(a), componentType=typ,
                   type='SCALAR' if a.ndim == 1 else 'VEC'+str(a.shape[1]))
        assert np.isfinite(a).all()
        if typ != 5126 and a.ndim == 2:
            acc['normalized'] = True
        elif a.ndim == 2:
            acc.update(min=a.min(0).tolist(), max=a.max(0).tolist())
        doc['accessors'].append(acc)
        return len(doc['accessors'])-1

    mesh = obj.data
    mesh.calc_loop_triangles()
    def werte(seq, key, k):
        a = np.empty(len(seq)*k, dtype='f')
        seq.foreach_get(key, a)
        return a.reshape(-1,k)
    def spiel(a):
        return a[:,[0,2,1]] * [1,1,-1]
    punkte = spiel(werte(mesh.vertices,'co',3))
    # Die vorstehenden Einzelpfannen liegen ebenfalls in der Hüllbox.
    if 'ziegel' in datei.name and lod == 0 and 'eck_l' not in datei.name:
        achse = 2 if datei.name.startswith('f_t') else 0
        v = punkte[:,achse]
        breit = 8.8 if achse == 2 else MASSE[datei.stem[2:-5]][0]
        def skalieren(x):
            return (x-v.min()) * breit / (v.max()-v.min()) - (8.4 if achse == 2 else 0.)
        if achse == 2:
            ty = float(-skalieren(-ty))
        else:
            tx = float(skalieren(tx))
        v[:] = skalieren(v)
    if lod == 2 and 'eck_l_stroh' in datei.name:
        punkte[:,1] *= MASSE['eck_l_stroh'][1] / punkte[:,1].max()
    nodes.extend(tuer_paar(modul, tx, ty))
    doc['scenes'][0]['nodes'] = list(range(len(nodes)))
    position = punkte[[l.vertex_index for l in mesh.loops]]
    normal = spiel(werte(mesh.corner_normals,'vector',3))
    uv = [werte(a.data,'uv',2) * [1,-1] + [0,1] for a in mesh.uv_layers]
    for i, mat in enumerate(mesh.materials):
        nm = mat.name
        pbr = dict(metallicFactor=0, roughnessFactor=.2 if nm=='Fenster' else .92)
        if nm == 'Fenster':
            pbr['baseColorFactor'] = [.09,.11,.14,1.]
        elif lod == 2:
            pbr['baseColorFactor'] = {'Stroh':[.28,.197,.056,1.], 'Dachziegel':[.245,.071,.036,1.]}.get(nm,[.305,.24,.167,1.])
        doc['materials'].append(dict(name=nm,pbrMetallicRoughness=pbr,doubleSided=True))
        loops = np.array([t.loops[:] for t in mesh.loop_triangles if t.material_index==i]).ravel()
        attrs = {'POSITION':position,'NORMAL':normal}
        if lod < 2:
            versatz, skala = feld
            attrs.update(TEXCOORD_0=uv[0], TEXCOORD_1=versatz + uv[1]*skala)
            if nm in ('Stroh','Dachziegel'):
                attrs['COLOR_0'] = werte(mesh.color_attributes['Col'].data,'color',4)
        if lod == 2 and nm.startswith('Fuellhaus_'):
            # Zwei Dreiecke im Wandmaterial, 2 cm vor dem groben Fernkörper.
            p = [[tx + dx, y, .02-ty] for dx, y in ((-.48,0),(.48,0),(.48,2.15),(-.48,2.15))]
            start = len(position)
            attrs = dict(POSITION=np.vstack([position, p]),
                         NORMAL=np.vstack([normal, [[0,0,1]] * 4]),
                         COLOR_0=np.vstack([np.ones((start,4)), [[.31,.24,.18,1.]] * 4]))
            loops = np.r_[loops, start + np.array([0,1,2,0,2,3])]
        if nm == 'Dachziegel' and lod < 2:
            # Das schmale Satteldach hat keine Gaube und damit nur zwei Traufen.
            attrs, loops = ziegelprofil(attrs, loops, lod, 2 if modul == 'g3_ziegel' else 4)
        if lod < 2 and modul in ('g3_ziegel', 'g4_stroh', 'g8_ziegel', 't6_ziegel'):
            loops = anschluesse(modul, lod, nm, attrs, loops, atlas)
        _, erste, index = np.unique(np.column_stack(list(attrs.values()))[loops].astype('f'), axis=0,
                                    return_index=True, return_inverse=True)
        a = {}
        for k, v in attrs.items():
            x = v[loops[erste]]
            if k == 'TEXCOORD_1':
                assert x.min() >= 0 and x.max() <= 1
                a[k] = daten(np.rint(x*65535), 5123)
            elif k == 'COLOR_0' and x.min() >= 0 and x.max() <= 1:
                a[k] = daten(np.rint(x*255), 5121)
            else:
                a[k] = daten(x)
        assert index.max() < 65535
        prim.append(dict(attributes=a, indices=daten(index.ravel(),5123), material=i))
    doc['buffers'] = [dict(byteLength=len(buf))]
    text = json.dumps(doc, separators=(',',':')).encode()
    text += b' ' * (-len(text) % 4)
    with datei.open('xb') as f:
        f.write(struct.pack('<4sIII4s',b'glTF',2,28+len(buf)+len(text),len(text),b'JSON'))
        f.write(text)
        f.write(struct.pack('<I4s',len(buf),b'BIN\x00'))
        f.write(buf)
    print('EXPORT', datei.name, sum(doc['accessors'][q['indices']]['count']//3 for q in prim), flush=True)


def bauen(ziel, module, leicht=True):
    from PIL import Image
    # Die letzten zwei freien 512er-Felder 54/55 gehören dem Schmalhaus.
    # Beim Einzelbau bleiben alle bestehenden Belegungen pixelgenau erhalten.
    # Zwei Pixel Schutzrand pro Seite für lineares Filtern ohne Mipmaps.
    if module == ['g3_ziegel']:
        with Image.open(PROJEKT / MODELLE / 'fuellhaus/feld_ao.png') as alt:
            atlas = alt.copy()
    else:
        atlas = Image.new('L', (4096, 3584), 255)
    groesse = np.asarray(atlas.size)
    zwischen = ziel / 'backen'
    zwischen.mkdir(parents=True, exist_ok=False)
    ordner = ziel / MODELLE / 'fuellhaus'
    ordner.mkdir(parents=True,exist_ok=True)
    for nummer, modul in enumerate(module):
        for lod in range(3):
            beginn = time.monotonic()
            name = 'f_'+modul+'_lod'+str(lod)
            datei, ao = ordner/(name+'.glb'), zwischen/(name+'_ao.png')
            feld = None
            assert not datei.exists() and not ao.exists()
            bpy.ops.wm.read_factory_settings(use_empty=True)
            bpy.context.preferences.filepaths.save_version = 0
            obj = objekt(modul,lod,name,leicht)
            if lod < 2:
                bpy.ops.mesh.primitive_plane_add(size=70, location=(0,0,-.002))
                boden = bpy.context.object
                boden.data.materials.append(bpy.data.materials.new('Boden'))
                E.cycles_geraet = lambda: 'CPU'
                E.UEBERABTASTUNG = 1
                E.uv2_und_ao(obj,boden,str(ao),1024,samples=12)
                i, spalten = (nummer,4) if lod == 0 else (44+nummer,8)
                if modul == 'g3_ziegel':
                    i, spalten = 54 + lod, 8
                seite = 4096//spalten
                x, y = (i%spalten)*seite, (i//spalten)*seite
                with Image.open(ao) as src:
                    grau = src.getchannel(0).resize((seite-4,)*2, Image.Resampling.BICUBIC)
                atlas.paste(Image.fromarray(np.pad(np.asarray(grau),2,mode='edge')), (x,y))
                feld = (np.array([x+2,y+2])/groesse, (seite-4)/groesse)
            export(obj,datei,lod,feld,atlas)
            print('DAUER', name, round(time.monotonic()-beginn,2),flush=True)


    with (ordner / 'feld_ao.png').open('xb') as f:
        atlas.save(f, format='PNG', compress_level=9)


if __name__ == '__main__':
    ziel, *module = sys.argv[sys.argv.index('--')+1:]
    if module == ['--satz']:
        module = sorted(m for m in MASSE if m not in ('g6_ziegel', 'g3_ziegel')) + ['g3_ziegel']
    else:
        module = [m for m in module if m != '--leicht']
    if (not module or len(set(module)) != len(module) or len(module) > 10 + ('g3_ziegel' in module)
            or ('g3_ziegel' in module and module[-1] != 'g3_ziegel')):
        raise SystemExit('Bitte --satz oder bis zu zehn verschiedene Module und optional zuletzt g3_ziegel angeben.')
    bauen(Path(ziel), module)
