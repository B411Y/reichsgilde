"""Goldschmiede (Stufe 3): Rohbau in Sculta. Aufruf: python -I -B bau_s3.py <neuer Rohordner>
Nutzt den Ablauf von schmied_s2/bau_s2.py unverändert, tauscht nur die drei Dachaufrufe (dach_s3.py) und setzt danach die
geschnitzte Zier (zier_s3.py)."""
from pathlib import Path
import sys,json
hier=Path(__file__).resolve().parent
sys.path[:0]=[str(hier),str(hier.parent/'schmied_s2')]
import bau_s2 as B
import dach_s3
import zier_s3
neu=[]
B.dach=dach_s3.dach
B.fluegeldach=dach_s3.fluegeldach
def zuletzt():
 neu.append(dach_s3.zuletzt());zier_s3.zier()   # Zier zuletzt: die Maserung der uebrigen Teile bleibt
B.gaube_pfannen=zuletzt
q0=B.q
def q(g,*a,**k):
 q0(g,*a,**k)
 if g=='Gasse':dach_s3.streichen()   # erst nach der letzten Teilenummer, sonst würden Nummern doppelt vergeben
B.q=q
if __name__=='__main__':
 B.bauen(sys.argv[1])
 (Path(sys.argv[1])/'neu_ab.json').write_text(json.dumps(neu[0]))
 (Path(sys.argv[1])/'zier.json').write_text(json.dumps({'regeln':zier_s3.regeln,'formen':zier_s3.formen},indent=1))
 print('neue Teile ab',neu[0])
