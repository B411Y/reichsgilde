#!/usr/bin/env python3
"""L-Eckhaus-GLB (f_eck_l_*_lod0/1.glb): die gebackene Boden-AO liegt auf TEXCOORD_2, TEXCOORD_1 ist unbrauchbar (Wand: alle Ecken auf (0,1)
-> AO schwarz, Wand im Spiel schwarz). Dieses Skript hängt TEXCOORD_1 auf die Zugriffe von TEXCOORD_2 um und entfernt TEXCOORD_2
(das Spiel liest die AO auf UV2 = TEXCOORD_1; Godot macht aus TEXCOORD_2 einen Custom-Kanal, der beim Neubau der Fensterflächen stört).
Nur das JSON-Stück der GLB wird geändert, die Binärdaten bleiben. Aufruf: python3 eck_l_uv2_umhaengen.py <datei.glb> ...  (mehrfach ausführbar)"""
import json, struct, sys

for pfad in sys.argv[1:]:
    d = open(pfad, 'rb').read()
    laenge = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + laenge])
    geaendert = 0
    for netz in j['meshes']:
        for p in netz['primitives']:
            a = p['attributes']
            if 'TEXCOORD_2' in a:
                a['TEXCOORD_1'] = a.pop('TEXCOORD_2')
                geaendert += 1
    if not geaendert:
        print(pfad, 'nichts zu tun'); continue
    text = json.dumps(j, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    rest = d[20 + laenge:]
    neu = d[:12] + struct.pack('<I', len(text)) + d[16:20] + text + rest
    neu = neu[:8] + struct.pack('<I', len(neu)) + neu[12:]
    open(pfad, 'wb').write(neu)
    print(pfad, geaendert, 'Flächen umgehängt')
