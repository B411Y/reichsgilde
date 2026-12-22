"""Schmiede (Stufe 2): Rohbau in Sculta. Aufruf: python -I -B bau_s2.py <neuer Rohordner>
Bündelt Halle mit Ostflügel (halle.py), Esse (feuer.py), Dächer mit Gaube (dach.py), Hof (hof.py), Fassade (fassade.py)
und Einrichtung (innen.py). Schreibt schmied.sculta, teile.json, fenster.json und je 100 Körper sNNNN.sculta/.json/.glb.
Das Straßentor kommt unverändert aus schmied_s1/nachtrag5_1/portal.py (flacher Segmentbogen)."""
from pathlib import Path
import sys,json,subprocess
hier=Path(__file__).resolve().parent
s1=hier.parent/'schmied_s1'
sys.path[:0]=[str(hier),str(s1/'nachtrag5_1'),str(s1/'einbau')]
import bauteile as b
from bauteile import q
from halle import halle,fluegel
from feuer import esse
from dach import dach,fluegeldach,gaube_pfannen
from hof import hof
from fassade import fassade
from innen import innen

SCULTA=hier.parents[4]/'Werkzeuge/sculta/v0.4.7/bin/sculta.exe'

def bauen(aus):
 aus=Path(aus).resolve();aus.mkdir()
 halle('flach');esse();fluegel();dach();fluegeldach();hof();fassade();innen();gaube_pfannen()
 b.st='Kulisse'
 q('Grund','Stein',0,0,-.395,220,220,.18)
 q('Gasse','Pflaster',0,-8.25,-.339,200,5.70,.082)
 (aus/'teile.json').write_text(json.dumps(b.teile,indent=1))
 (aus/'fenster.json').write_text(json.dumps(b.fenster,indent=1))
 (aus/'schmied.sculta').write_text('\n'.join(b.zeilen)+'\n')
 for i in range(0,len(b.zeilen),100):
  p=aus/('s%04d'%i)
  p.with_suffix('.sculta').write_text('\n'.join(b.zeilen[i:i+100])+'\n')
  r=subprocess.run([str(SCULTA),'eval','--scene','--json','--out',str(p.with_suffix('.glb')),str(p.with_suffix('.sculta'))],capture_output=True,timeout=60,creationflags=0x08000040)
  p.with_suffix('.json').write_bytes(r.stdout)
  if r.returncode:raise ValueError((i,r.stderr[:900],r.stdout[:900]))
  d=json.loads(r.stdout);assert d['ok'] and not d['boolean_approximate'],i
  for k,v in d['parts'].items():
   assert v['watertight'] and v['consistent_winding'] and not v['degenerate_faces'],(k,b.teile[k])
  b.messung.append(d['elapsed_ms'])
 print(len(b.teile),'Teile',len(b.fenster),'Fenster',sum(b.messung),'ms')

if __name__=='__main__':bauen(sys.argv[1])
