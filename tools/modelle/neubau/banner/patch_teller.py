"""Tellerbord der Stuben Stufe 4 und 5: die drei Teller (Schmuck_Set, je 17 Ecken) lagen im Feld „eisen“ des Innenblatts (Albedo 0,01,
Metall 1,0) und standen im Bild schwarz auf dem Bord. Sie lesen jetzt das Feld „ton“ (Tonteller, Albedo 0,31 0,11 0,07, Metall 0).
Aendert nur TEXCOORD_0 (u um -0,125 = ein Feld nach links) dieser 51 Ecken; Positionen, Indizes, TEXCOORD_1 (UV2/AO) bleiben bitgleich.
Aufruf (vom Ordner banner/ aus): python patch_teller.py <glb_alt> <glb_neu>   (gleiche Datei zweimal = an Ort und Stelle)"""
import sys, struct
sys.path.insert(0, '.')
from glbio import *

FELD_BREITE = 0.125                  # acht Felder des Innenblatts (trimsheet.FELDER_INNEN): ton = 0, eisen = 1
EISEN_U = (0.125, 0.25)              # u-Bereich des Feldes „eisen“
KLEINTEILE_V = 0.94                  # glTF-v der Zeile „kleinteile“ (oben, 0,95 bis 1,0)

def bearbeite(alt, neu):
    j, b = lade(alt); b = bytearray(b)
    mi = [i for i, m in enumerate(j['meshes']) if m['name'] == 'Schmuck_Set'][0]
    pr = j['meshes'][mi]['primitives'][0]
    idx = pr['attributes']['TEXCOORD_0']
    U = [list(u) for u in acc_werte(j, b, idx)]
    sel = [k for k, u in enumerate(U) if EISEN_U[0] <= u[0] <= EISEN_U[1] and u[1] > KLEINTEILE_V]
    assert len(sel) == 51, len(sel)           # drei Teller zu je 17 Ecken
    for k in sel: U[k][0] -= FELD_BREITE
    a = j['accessors'][idx]; bv = j['bufferViews'][a['bufferView']]
    assert bv.get('byteStride') in (None, 8)
    o = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    flat = [x for w in U for x in w]
    b[o:o + 8 * len(U)] = struct.pack('<%df' % len(flat), *flat)
    if 'min' in a:
        a['min'] = [min(w[c] for w in U) for c in range(2)]; a['max'] = [max(w[c] for w in U) for c in range(2)]
    speichere(neu, j, bytes(b))
    print(' geschrieben', neu, len(sel), 'Ecken')

if __name__ == '__main__':
    bearbeite(*sys.argv[1:3])
