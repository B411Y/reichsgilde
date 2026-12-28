"""Stände arzneiwagen.glb und duftwagen.glb: nur Punkte, die Netze liegen gemeinsam in requisiten/verkaufswagen/wagen.glb.

Aufruf: blender.sh -b --factory-startup --python-exit-code 1 -P punkte.py -- <modelle> <zielordner>   (<modelle> = game/assets/modelle)
Punkte: Teil_* (knoten = offen, knoten_leer = geschlossen: nachts und ausverkauft), Ware_*, Lager_*, Platz_*; Metadaten wie an den anderen Ständen.
"""
import math, os, sys
import bpy
from mathutils import Euler, Vector
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER, os.path.join(HIER, '..', 'marktstand')]
import bauteile as bt  # noqa: E402
import wagenform as w  # noqa: E402
MODELLE, ZIEL = sys.argv[sys.argv.index('--')+1:]; NETZE = 'requisiten/verkaufswagen/wagen'
IMMER = dict(immer_zeigen=True)      # nie ausblenden, von fern die Fernform
TEIL = dict(Wagen=IMMER, Dach=IMMER, Klappen=IMMER, Buendel=dict(sicht_m=45))
FIGUR_Y = -44                         # Verkäufer hinter dem Laden
BORD = w.BORD


def punkt(name, ort, dreh=0, maß=1, **mehr):
    e = bpy.data.objects.new(name, None); e.scale = (maß,)*3; e.location = Vector(ort)*.01; e.rotation_euler = Euler([math.radians(q) for q in (dreh if isinstance(dreh, tuple) else (0, 0, dreh))]); e.empty_display_size = .05
    for k, v in mehr.items(): e[k] = v
    bpy.context.collection.objects.link(e)


def ware(z, dx, dy, hoch):
    n, datei, kn, (x, y), r = z[:5]; auf = sum(q for q in z[5:] if not isinstance(q, dict)); punkt('Ware_'+n, (x+dx, y+dy, hoch+auf), r, modell=datei, knoten=','.join(kn), sicht_m=bt.SICHT[datei.split('/')[-1]])


# Laden: 285 cm breit, von -76 bis -134. gruppen: Mitte auf dem Tischstand, neue Mitte, Spreizung; so verteilt sich die Ware über die ganze Breite.
WAGEN = {
    'arzneiwagen': dict(art='Arznei', auslage=bt.AUSLAGE_ARZNEI, gruppen=dict(Farbe=(-100.5, -108, 1.2), Kraeuterschnaps=(-56.5, -52, 1.25), Rosenwasser=(-18, 5, 1.5), Theriak=(23, 84, 1.5), Heilsalbe=(-93, -92, 1.35), Gegengift=(-35, -14, 1.6), Zinnober=(15, 72, 1.8)), bord=[
        *bt.reihe('Farbe_Bord', 'farbe', 'Farbe', [(-112, 63, 15), (-84, 62, -40), (-56, 63, 100)]), *bt.reihe('Kraeuterschnaps_Bord', 'kraeuterschnaps', 'Kraeuterschnaps', [(-28, 63, 5), (0, 62, -20), (28, 63, 12)]),
        *bt.reihe('Theriak_Bord', 'theriak', 'Theriak', [(56, 63, -5), (84, 62, 8), (112, 63, 0)])]),
    'duftwagen': dict(art='Duft', auslage=bt.AUSLAGE_DUFT, gruppen=dict(Politur=(-93.5, -104, 1.2), Lappen=(-93.5, -104, 1.2), Fechterduft=(-86.5, -92, 1.3), Blume=(-47.5, -30, 1.5), Moschusduft=(-46, 6, 1.6), Heiligenduft=(3, 62, 1.6), Schattendolch=(18, 95, 1), Giftdolch=(18, 95, 1)), bord=bt.reihe('Moschusduft_Bord', 'moschusduft', 'Moschusduft', [(-84, 62, 10), (0, 62, -8), (84, 62, 4)], 'duftwaren')),
}
TRITT = (90, -152)                    # Mitte des Kundentritts
PLATZ = {
    'Verkaeufer': (42, FIGUR_Y, w.STAND, 0), 'Verkaeufer_Tritt': (42, FIGUR_Y, w.STAND+22.2, 0), 'Tritt': (42, FIGUR_Y, w.STAND+.1, 0),
    'Eingang_Innen': (-112, 0, w.BODEN, 0), 'Eingang_Aussen': (-218, 0, 0, 90),
    'Kunde_1': (-95, -160, 0, 180), 'Kunde_2': (-32, -162, 0, 180), 'Kunde_Zwerg': (TRITT[0]+26, TRITT[1], 22.1, 180), 'Kunde_Halbling': (TRITT[0]-27, TRITT[1], 44.1, 180),
}
os.makedirs(ZIEL, exist_ok=True)
for datei, d in WAGEN.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for n, offen, zu in (('Wagen', 'Wagen', 'Wagen'), ('Dach', 'Dach_'+d['art'], 'Dach_'+d['art']), ('Klappen', 'Offen', 'Zu'), ('Buendel', 'Buendel_'+d['art'], '')): punkt('Teil_'+n, (0, 0, 0), modell=NETZE, knoten=offen, knoten_leer=zu, **TEIL[n])
    punkt('Teil_Tritt', PLATZ['Tritt'][:3], modell=NETZE, knoten='Tritt', knoten_leer='', sicht_m=20, nur_tritt=True)      # nur bei Zwerg oder Halbling als Verkäufer
    # Was auf dem Boden steht, bekommt am Hang die eigene Bodenhöhe. Unterlage: nur am Hang, unter jedem Rad einmal
    punkt('Teil_Deichsel', (0, -40, 0), modell=NETZE, knoten='Deichsel', knoten_leer='Deichsel', sicht_m=45, am_boden=True)
    punkt('Teil_Kundentritt', (*TRITT, 0), modell=NETZE, knoten='Kundentritt', knoten_leer='', am_boden=True, **IMMER)
    for i, (x, y) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))): punkt(f'Teil_Unterlage_{i+1}', (x*w.AX, y*82, 0), modell=NETZE, knoten='Unterlage', knoten_leer='Unterlage', nur_hang=True, **IMMER)
    for z in d['auslage']: alt, neu, weit = d['gruppen'][z[0].split('_')[0]]; ware(z, neu-alt+(z[3][0]-alt)*(weit-1), -54, w.LADEN+.12)
    for z in d['bord']: ware(z, 0, 0, BORD+.12)
    punkt('Lager_Kiste', (-50, 49.4, w.KISTE+.05), 0, .71, modell=bt._l, knoten='Kiste', knoten_leer='Kiste', sicht_m=bt.SICHT_LAGER['Kiste'])
    for n, (x, y, z, r) in PLATZ.items():
        if n != 'Tritt': punkt('Platz_'+n, (x, y, z), r)
    bpy.ops.object.select_all(action='SELECT'); ziel = os.path.join(ZIEL, datei+'.glb')
    bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', use_selection=True, export_extras=True, export_yup=True, export_animations=False)
    print('PUNKTE', datei, len(bpy.data.objects), os.path.getsize(ziel), 'Bytes')
