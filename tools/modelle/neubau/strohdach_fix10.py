"""Ergänzungen zum G6-Pilot. Blender -b --python tools/modelle/neubau/strohdach_fix10.py

Die abgenommene G6-GLB liefert das Relief statt der lokalen Rohdatei. Bündel,
First, Saumprofil und Masken entstehen weiterhin in tripo_dach_v3.huelle_v3i.
Koordinaten vor der Drehung: X quer zum First, Y vom vorderen zum hinteren Giebel.
"""
import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, str(Path(__file__).parent))
import glbmesh
import tripo_dach
from tripo_dach_v3 import Dachraster, huelle_v3i
import zeile_module as zeile
import wohnhaus_mensch_s1_g1 as g1
import wohnhaus_mensch_s1 as mensch
import wohnhaus_halbling_s1 as halbling
import halbling_teile

ORDNER = Path(zeile.ZIEL_MODELL)
ZIEL = ORDNER / 'strohdach_fix10.glb'


def vorlage():
    j, b = glbmesh.lesen(ORDNER / 'strohdach_mensch_s1_v3i.glb')
    knoten = next(n for n in j['nodes'] if n['name'] == 'k_g6_dach')
    p, = j['meshes'][knoten['mesh']]['primitives']
    v = glbmesh.accessor(j, b, p['attributes']['POSITION'])[:, [0, 2, 1]].astype(float)
    v[:, 1] *= -1
    # Höhenrest des bereits eingedeckten Piloten. Die zweite Abtastung darf
    # die Zuschläge für Bündel und Wulst nicht noch einmal aufaddieren.
    v[:, 0] -= 3
    v[:, 2] -= 5.6 + (2.75 - abs(v[:, 0])) * math.tan(math.radians(50))
    f = glbmesh.accessor(j, b, p['indices']).reshape(-1, 3)
    return v, f


def raster(breite, laenge, nahhaus, fern, saum, schnitt):
    # Die Lagen laufen quer zum Gefälle. Entlang der Fasern dichter
    # abtasten, damit die Schatten der überlappenden Reihen stehen bleiben.
    if nahhaus:
        ecke, rand, feld, quer = (2, .48, .26, .50) if fern else (4, .21, .14, .23)
    elif schnitt:
        ecke, rand, feld, quer = (1, .95, .47, .83) if fern else (2, .49, .24, .45)
    else:
        ecke, rand, feld, quer = (1, 2.45, .74, 2.35) if fern else (1, 1.65, .49, 1.50)
    laengs = max(3, round(laenge / rand))
    quer_n = 2 * max(2, round(breite / (1.3 * rand)))
    first = max(3, round(laenge / quer) + 1)
    return Dachraster(ecke, laengs, quer_n, feld, quer, first, fern, saum,
                      9 if schnitt else 0)


def sattel(quelle, name, fern, halb, vorn, hinten, first, tg, *, nahhaus=False,
           dicke=.72, walm=None, pult=False, buendig=False, kehle=None, bohlen=False, links=None, auflage=None):
    """Halbe Breite bis zur Bohlenkante, Längsgrenzen einschließlich Wulst.
    Bündige Ortgänge stehen unmittelbar an Kappe oder Brandwand.
    Walm = (Unterkante vorne, Unterkante hinten, Tangens), None für freie Enden.
    """
    breite = 2 * (halb + .0795)   # 25 cm Einzug abzüglich 17,05 cm Saumansatz
    mitte = breite / 2
    einzug = min(.19, (hinten - vorn) * .16)
    y0, y1 = vorn + einzug, hinten - einzug
    v, f = quelle
    x = v[:, 0] * halb / 2.92
    y = y0 + (v[:, 1] + .7) * (y1 - y0) / 9
    z = first - abs(x) * tg + .52 + .42 * (v[:, 2] - .66)
    roh = bpy.data.meshes.new(name + '_vorlage')
    roh.from_pydata(np.column_stack([x + mitte, y, z]).tolist(), [], f.tolist())
    roh.uv_layers.new(name='Reet')
    roh.materials.append(bpy.data.materials['Stroh'])

    def zuschnitt(p, flaechen, textur, oben, unten):
        p[:, 0] -= mitte
        x, y, z = p.T
        grund = first - abs(x) * tg
        # Untersicht auf den alten Sparren. Randhöhe am Saumansatz messen,
        # damit die herabhängenden Fasern beim Einziehen nicht aufstehen.
        fuss = first - np.minimum(abs(x), halb) * tg
        versatz = (z - fuss - .01) * dicke
        rand = slice(oben + unten, None)
        x[rand] = np.sign(x[rand]) * (np.minimum(abs(x[rand]), halb)
                                      + .23 * np.maximum(abs(x[rand]) - halb, 0))
        # Stirnseiten samt Alpha-Spitzen innerhalb der vorgegebenen Grenzen.
        for grenze, richtung in [(vorn, -1), (hinten, 1)]:
            ab = (y - grenze) * richtung + einzug
            aussen = ab > 0
            platz = einzug - .004
            if buendig:
                # Fast senkrechter Abschluss. Die Deckung stößt bis auf
                # wenige Millimeter an die Brandwand, auch unter dem Saum.
                neu = platz * np.minimum(ab / .17, 1) * .97 + .03 * platz * ab / .83
            else:
                neu = platz * np.where(ab < .17, ab * 4, .68 + .32 * (ab - .17) / .66)
            y[aussen] = grenze + richtung * (np.minimum(neu[aussen], platz) - einzug)
        if links is not None:
            # Beim Zelt nur die linke Traufe einziehen, die rechte ist frei.
            grenze = links + .3
            x[:] = np.where(x < grenze, grenze + (x - grenze) * .39, x)
            grund = first - abs(x) * tg
            fuss = first - np.minimum(abs(x), halb) * tg
        z[:] = fuss + versatz
        if auflage is not None:
            # Am Tor sitzt die Untersicht auf dem Sturz. Die Stirn bis
            # zum Auflager schließen, die äußere Dachneigung bleibt gleich.
            z -= np.maximum(fuss - auflage, 0) * np.clip(1 - versatz / dicke / .55, 0, 1)
        if pult:
            z[:] = first - x * tg + versatz
        if walm:
            # Gleiche Grate auf Ober- und Unterseite. Auf dem Walm laufen
            # die Halme vom First zur Stirn, quer zur Faserrichtung am Sattel.
            for kante, ursprung, s in [(walm[0], vorn, 1), (walm[1], hinten, -1)]:
                if kante is None:
                    continue
                ebene = kante + s * (y - ursprung) * walm[2]
                z += np.minimum(0, ebene - grund)
                for i, (idx, uv) in enumerate(zip(flaechen, textur)):
                    auf_walm = (ebene - grund)[idx].mean(axis=1) < 0
                    punkte = idx[auf_walm]
                    uv[auf_walm, :, 0] = x[punkte]
                    if i < 2:
                        uv[auf_walm, :, 1] = y[punkte] * math.hypot(1, walm[2])
                    else:
                        # Über die Stirn in die Vertikale abwickeln.
                        uv[auf_walm, :, 1] = ursprung * math.hypot(1, walm[2]) + s * (z[punkte] - kante - dicke)
        if bohlen and not pult:
            z += .01  # kein Z-Fighting mit der bleibenden Untersicht
        if kehle:
            # Hinteres Ende des Zwerchdachs in der Deckung versenken.
            y[:] = vorn + (y - vorn) / (hinten - vorn) * (kehle(fuss) - vorn)

    saum = ('ecke' if links is not None else 'querbau' if kehle else 'giebel' if bohlen and not buendig
            else 'traufe' if buendig else 'rundum')
    if '_k_g8_knick_' in name:
        saum = 'strasse'
    g = raster(breite, y1 - y0, nahhaus, fern, saum, walm or kehle)
    return huelle_v3i(roh, name, breite, y0, y1, first, tg, fern or not nahhaus,
                      rasterung=g, zuschnitt=zuschnitt)


def drehen(mesh, winkel, x=0., y=0.):
    mesh.transform(Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(winkel), 4, 'Z'))
    return mesh


def zeilendach(quelle, name, modul, fern):
    s = zeile.S
    h, k, tg = s['z_traufe'], s['krag'], s['tg']
    def bau(*a, **kw):
        return sattel(quelle, name, fern, *a, bohlen=True, **kw)

    if modul.startswith('k_g'):
        b = int(modul[-1])
        v, r, rand = zeile.giebel_dach_masse(b)[:3]
        dach = bau(b / 2 - rand, v - .49, r + .49, h + (b / 2 - zeile.EIN) * tg, tg, dicke=.93)
        return drehen(dach, 0, b / 2)
    if modul.startswith('k_t') or modul == 'kappe_offen':
        mitte, first = zeile.trauf_profil(h, k)
        a, b = (-.30, 0) if modul == 'kappe_offen' else (0, int(modul[-1]))
        dach = bau(zeile.TIEFE - mitte + zeile.UEBER, a, b, first, s['tt'], buendig=True, dicke=.68)
        return drehen(dach, -90, 0, mitte)
    if modul == 'eck':
        q = zeile.TIEFE + k
        u = zeile.UEBER
        # Zwei Schauseiten mit Überstand, links und hinten am Nachbarn.
        dach = bau(q / 2 + u, -k - u, zeile.TIEFE, h + q / 2 * tg, tg,
                   walm=(h - u * tg, h, tg), dicke=.74, links=-q / 2)
        return drehen(dach, 0, q / 2)
    if modul == 'hinterhaus':
        return drehen(bau(2.35, -4, 0, 2.58, .2, pult=True, buendig=True, dicke=.36), 90, 0, 1.95)
    assert modul == 'tor'
    return drehen(bau(.55, -3, 0, 2.95, .4 / .55, buendig=True, dicke=.24, auflage=2.57), 90, 0, .225)


def wohnhaus(quelle, name, n, klein, fern):
    if not klein and n in (1, 3):
        form, masse = g1, g1
    else:
        mensch.form_setzen(n)
        form, masse = mensch.F, mensch
    walm = (form.Z_WALM, None, form.WALM) if n == 4 else None
    rand = .16 if klein else .04
    dach = sattel(quelle, name, fern, form.OX + masse.UEBER, form.DACH_VORN - rand,
                  form.DACH_HINTEN + rand, form.Z_FIRST, masse.NEIGUNG,
                  nahhaus=True, dicke=.57 if klein else .48, walm=walm)
    teile = [dach]
    if klein:
        z = halbling_teile.zwerch_masse(mensch, *form.ZWERCH)
        s = z['seite']
        vorn = -abs(z['xf']) - halbling_teile.ZWERCH_UEBER - .06
        quer = sattel(quelle, name + '_quer', fern, z['w'] + .04, vorn, -abs(z['x_schnitt'](z['zr'])),
                      z['zr'], halbling_teile.ZWERCH_NEIGUNG, dicke=.43,
                      kehle=lambda hoehe: -s * z['x_schnitt'](hoehe))
        teile.append(drehen(quer, s * 90, 0, z['yc']))
    for teil in teile:
        if n == 2:
            drehen(teil, 90, 0, -.2)
        elif n == 3:
            teil.transform(Matrix.Translation((1.05, 0, 0)) @ Matrix.Diagonal((-1, 1, 1, 1)))
            teil.flip_normals()
    return teile


def bauen():
    quelle = vorlage()
    bpy.data.materials.new('Stroh')
    for satz in ('mensch_s1', 'halbling_s1'):
        zeile.stil(satz)
        for modul in ('k_g4', 'k_g6', 'k_g8', 'k_t6', 'k_t8', 'kappe_offen', 'eck', 'hinterhaus', 'tor'):
            for fern in (False, True):
                if satz == 'mensch_s1' and modul == 'k_g6':
                    continue  # die freigegebene Nahform bleibt erhalten
                for variante in (('', '_knick') if modul == 'k_g8' else ('',)):
                    name = satz + '_' + modul + variante + '_dach' + ('_fern' if fern else '')
                    yield name, [zeilendach(quelle, name, modul, fern)]
    for volk in ('mensch', 'halbling'):
        if volk == 'halbling':
            halbling.masse_anlegen()
        for n in range(1, 5):
            for fern in (False, True):
                name = f'wohnhaus_{volk}_s1_g{n}_dach' + ('_fern' if fern else '')
                yield name, wohnhaus(quelle, name, n, volk == 'halbling', fern)
    tg = math.tan(math.radians(48))
    for fern in (False, True):
        ende = '_dach' + ('_fern' if fern else '')
        name = 'fachwerkhaus' + ende
        dach = sattel(quelle, name, fern, 3.30, -3.35, 3.35, 2.8 + 2.8 * tg, tg,
                      dicke=.87, walm=(4.25, 4.25, math.tan(math.radians(58))))
        yield name, [drehen(dach, 90, 0, -.2)]
        name = 'kraeutergarten' + ende
        dach = sattel(quelle, name, fern, 2.45, -2.43, 2.43, 2.65 + 2.1 * tg, tg, dicke=.64)
        yield name, [drehen(dach, 90, -7.3, -3.5)]


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objekte = []
    for name, teile in bauen():
        bpy.ops.object.select_all(action='DESELECT')
        for mesh in teile:
            mesh.update()
            obj = bpy.data.objects.new(mesh.name, mesh)
            bpy.context.scene.collection.objects.link(obj)
            obj.select_set(True)
            if mesh == teile[0]:
                bpy.context.view_layer.objects.active = obj
        if len(teile) > 1:
            bpy.ops.object.join()
        obj = bpy.context.view_layer.objects.active
        obj.name = name
        objekte.append(obj)
    tripo_dach.exportieren(objekte, str(ZIEL))


if __name__ == '__main__':
    main()
