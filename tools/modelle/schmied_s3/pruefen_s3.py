"""Goldschmiede (Stufe 3): Messung von Rohbau und Vorschau-GLB, nur numpy.
Aufruf: python -I -B pruefen_s3.py <roh S3> <s3.glb> <s2.glb> <neue Ausgabedatei.json>
Züge: je 49 Strahlen senkrecht (GLB, nah und fern). Fenster: je 18 Strahlen quer durch die Rohöffnung (Rohteile, ohne die
eigene Füllung). Netze: offene Kanten und entartete Flächen je Körper. Neue und geänderte Körper zusätzlich gegen alle anderen:
gleichgerichtete deckungsgleiche Flächen und echte Durchdringungen (Kante durchstößt Dreieck, beide Enden über 1 mm von der Ebene, Durchstoßpunkt über 0,5 mm vom Dreiecksrand:
reine Berührung zählt nicht). Geschnitztes Holz (zier_netz.py, nicht in den Rohteilen): Fensterstrahlen und Durchdringungen
gegen die Sculta-Teile. Eckenfarbe: COLOR_0 nur an Schmied_Honig der Stufe 3."""
from pathlib import Path
from collections import Counter,defaultdict
import json,sys
import numpy as np
hier=Path(__file__).resolve().parent
sys.path[:0]=[str(hier),str(hier.parent/'schmied_s2')]
import pruefen_s2 as Q
import masse as M
import masse_s3 as S
roh,glb3,glb2,ziel=map(Path,sys.argv[1:5])
if ziel.exists():raise FileExistsError(ziel)
E=np.array([[1.,0,0],[0,0,-1.],[0,1.,0]])   # glTF (x,y,z) -> Sculta (x,-z,y)

def netze(pfad):
 """Weltdreiecke je Netzknoten in glTF-Koordinaten: (Name, Material, Dreiecke)."""
 d,acc=Q.lesen(pfad);eltern={c:i for i,n in enumerate(d['nodes']) for c in n.get('children',[])}
 def W(i):return (W(eltern[i]) if i in eltern else np.eye(4))@Q.matrix(d['nodes'][i])
 for i,n in enumerate(d['nodes']):
  if 'mesh' not in n:continue
  A=W(i)
  for p in d['meshes'][n['mesh']]['primitives']:
   P=acc(p['attributes']['POSITION']).astype(float)@A[:3,:3].T+A[:3,3]
   yield n['name'],d['materials'][p['material']]['name'] if 'material' in p else '',P[acc(p['indices']).reshape(-1,3).astype(int)]

def strahl(T,o,r):
 """Treffer entlang o + t r, 0 < t < 1, für alle Dreiecke T (n,3,3)."""
 a=T[:,0];u=T[:,1]-a;v=T[:,2]-a;h=np.cross(r,v);det=(u*h).sum(1);g=abs(det)>1e-12;f=np.where(g,det,1)
 s=((o-a)*h).sum(1)/f;q=np.cross(o-a,u);t=(q@r)/f;w=(v*q).sum(1)/f
 return g&(s>=0)&(t>=0)&(s+t<=1)&(w>0)&(w<1)

erg={}
# ── Züge ───────────────────────────────────────────────────────────────────
alle=[(n,m,T) for n,m,T in netze(glb3) if n not in ('Geruest','Leerstand')]
T3=np.vstack([T for _,_,T in alle])
for name,(x,z),y in (('Hauptzug',(-2.95,-1.29),1.36),('Schlot2',(5.95,-.60),1.36)):
 for weite,(b,t) in (('0,48 x 0,38 (wie S1)',(.48,.38)),('0,62 x 0,52 (lichte Weite)',(.62,.52))):
  frei=sum(not strahl(T3,np.array([X,y,Z]),np.array([0,20.,0])).any() for X in np.linspace(x-b/2,x+b/2,7) for Z in np.linspace(z-t/2,z+t/2,7))
  erg.setdefault('zuege',{})[f'{name} {weite}']=f'{frei}/49'
# Gegenprobe: durch die Wandung des Schafts und durch die geschlossene Dachhaut daneben muss es Treffer geben.
erg['gegenprobe_treffer']={n:int(strahl(T3,np.array([x,1.36,z]),np.array([0,20.,0])).sum()) for n,x,z in (('Wandung Schlot2',5.53,-.60),('Kragen',5.31,-.60),('Dach daneben',5.95,1.0),('Wandung Hauptzug',-3.37,-1.29))}
P=np.vstack([T.reshape(-1,3) for n,_,T in alle if n=='Schlot2'])
erg['schlot2_grenzen_spiel']=[P.min(0).round(3).tolist(),P.max(0).round(3).tolist()]
# ── Rohteile ───────────────────────────────────────────────────────────────
teile=json.loads((roh/'teile.json').read_text());neu_ab=json.loads((roh/'neu_ab.json').read_text());K={}
offen=entartet=0
for i in range(0,len(teile),100):
 for name,_,T in netze(roh/('s%04d.glb'%i)):
  T=T@E.T;K[name]=T
  _,idx=np.unique((T.reshape(-1,3)*1e5).round().astype(int),axis=0,return_inverse=True);F=idx.reshape(-1,3)
  k=Counter(tuple(sorted((f[a],f[b]))) for f in F for a,b in ((0,1),(1,2),(2,0)))
  offen+=sum(v%2 for v in k.values())
  entartet+=int((np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)<1e-9).sum())
assert len(K)==len(teile)
erg['rohteile']={'koerper':len(K),'offene_kanten':offen,'entartete_flaechen':entartet,'neue_koerper':len(K)-neu_ab}
lo={k:T.reshape(-1,3).min(0) for k,T in K.items()};hi={k:T.reshape(-1,3).max(0) for k,T in K.items()}
echt=[k for k,v in teile.items() if v[0] not in ('Kulisse','Geruest','Leerstand')]
# ── Fenster ────────────────────────────────────────────────────────────────
fe=[('Wand/Gaube',*f) for f in json.loads((roh/'fenster.json').read_text())]+[('Hauptgiebel',e*4.85,0,7.27,90,1.04,1.26,.3) for e in (-1,1)]
liste=[]
for art,x,y,z,dreh,b,h,tiefe in fe:
 a=np.radians(dreh);u=np.array([np.cos(a),np.sin(a),0]);v=np.array([-np.sin(a),np.cos(a),0]);c=np.array([x,y,z]);frei=0;stoer=Counter()
 def fuellung(k):
  # Eigene Füllung: Rahmen, Scheibe, Sprossen, Gitter liegen ganz in der Öffnung.
  q=np.vstack((lo[k],hi[k]))-c
  return teile[k][1] in ('Fenster','Giebel','Gaube','Fachwerk') and teile[k][2] in ('Honig','Fenster','Eisen') and max(abs(q@u))<b/2+.02 and max(abs(q[:,2]))<h/2+.02
 kand=[k for k in echt if (hi[k]>c-1).all() and (lo[k]<c+1).all() and not fuellung(k)]
 for s in np.linspace(-b/2+.12,b/2-.12,6):
  for w in np.linspace(-h/2+.12,h/2-.12,3):
   o=c+s*u+[0,0,w]-v*.35;t=[k for k in kand if strahl(K[k],o,v*.70).any()]
   frei+=not t
   for k in t:stoer['/'.join(teile[k][:3])]+=1
 liste.append({'art':art,'spiel':[round(x-2.55,2),round(z+.3,2),round(1.45-y,2)],'frei':f'{frei}/18','treffer':dict(stoer)})
erg['fenster']=liste;erg['fenster_summe']=[len(liste),sum(f['frei']=='18/18' for f in liste)]
# ── Neue und geänderte Körper gegen alle ───────────────────────────────────
def norm(T):
 n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-15)
NN={k:norm(K[k]) for k in echt}
def tiefe_schnitt(A,B):
 """Tiefste Durchstoßung einer Kante von A durch ein Dreieck von B (kleinerer Endabstand zur Ebene)."""
 e0=A.reshape(-1,3);e1=A[:,[1,2,0]].reshape(-1,3);n=norm(B);best=0
 for a,m in zip(B,n):
  d0=(e0-a[0])@m;d1=(e1-a[0])@m;g=(d0*d1<0)&(np.minimum(abs(d0),abs(d1))>.001)
  if not g.any():continue
  p=e0[g]+(e1[g]-e0[g])*(d0[g]/(d0[g]-d1[g]))[:,None];ok=np.ones(len(p),bool)
  for i in range(3):ok&=np.cross(a[(i+1)%3]-a[i],p-a[i])@m>.0005*np.linalg.norm(a[(i+1)%3]-a[i])
  if ok.any():best=max(best,float(np.minimum(abs(d0[g]),abs(d1[g]))[ok].max()))
 return best
def ueberdeckung(A,B):
 """Fläche des Durchschnitts zweier Dreiecke (2D)."""
 p=[tuple(v) for v in A]
 def z(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
 if z(*B)<0:B=B[::-1]
 for i in range(3):
  a,b=B[i],B[(i+1)%3];q=[]
  for j,c in enumerate(p):
   d=p[(j+1)%len(p)];s,t=z(a,b,c),z(a,b,d)
   if s>=0:q.append(c)
   if s*t<0:q.append((c[0]+(d[0]-c[0])*s/(s-t),c[1]+(d[1]-c[1])*s/(s-t)))
  p=q
  if not p:return 0
 return abs(sum(p[i][0]*p[(i+1)%len(p)][1]-p[(i+1)%len(p)][0]*p[i][1] for i in range(len(p))))/2
def doppelt(a,b):
 f=0
 for T,n in zip(K[a],NN[a]):
  g=(NN[b]@n>.9999)&(abs((K[b][:,0]-T[0])@n)<.0008)
  ax=[i for i in range(3) if i!=abs(n).argmax()]
  for U in K[b][g]:f+=ueberdeckung(T[:,ax],U[:,ax])/abs(n).max()
 return f
def paare(auswahl):
 dop=defaultdict(float);durch=defaultdict(lambda:[0,0.])
 for a in auswahl:
  for c in echt:
   if c==a or (c in auswahl and c<a) or (lo[c]>hi[a]).any() or (hi[c]<lo[a]).any():continue
   # Nah- und Ferndach sind nie zugleich sichtbar.
   if {teile[a][3],teile[c][3]}=={0,2} or (2 in (teile[a][3],teile[c][3]) and 'Schalung' in teile[a][1]+teile[c][1]):continue
   n=' x '.join(sorted(['/'.join(teile[a][1:3]),'/'.join(teile[c][1:3])]))
   f=doppelt(a,c)
   if f>1e-4:dop[n]+=f
   t=max(tiefe_schnitt(K[a],K[c]),tiefe_schnitt(K[c],K[a]))
   if t:durch[n][0]+=1;durch[n][1]=max(durch[n][1],t)
 return {'doppelflaechen_m2':{k:round(v,4) for k,v in sorted(dop.items())},'durchdringungen_anzahl_tiefe_m':{k:[v[0],round(v[1],3)] for k,v in sorted(durch.items())}}
neu=[k for k in echt if int(k[1:])>=neu_ab]
for n,gr in (('neu_esse2',('Esse','Glutbett','Rauchfang')),('neu_feinbank',('Feinbank',)),('neu_tretrad',('Einrichtung_Schleifstein',)),('neu_theke',('Einrichtung_Ladentheke',)),('neu_stube',('Einrichtung_Lehrlingsstube',))):
 erg[n]=paare({k for k in neu if teile[k][1] in gr})
erg['scheiben']=sum(v[2]=='Fenster' for v in teile.values())
erg['neu_schlot2']=paare({k for k in neu if teile[k][1] in ('Schlot2','FSparren')})
erg['gauben_und_wechsel']=paare({k for k in echt if teile[k][1]=='Gaube'}|{k for k in neu if teile[k][1]=='Sparren'})
# ── Schieferdeckung, First und Traufe gegen Holz ───────────────────────────
dach=[k for k in echt if teile[k][2]=='Schiefer' and teile[k][1] in ('Pfannen','Biber','First','FPfannen','FFirst','Gaube')]
holz=[k for k in echt if teile[k][2] in ('Eiche','Honig','Dielen') and not teile[k][1].endswith('Schalung')]
# Gewollt sind genau vier Treffer: Der hochgezogene Schieferanschluss an der Hallenwand (2,4 cm dick, neu mit dem
# Schieferdach) steckt in den vier Streben (Konsolen/Honig) bei diesen Wandstellen (y), hoechstens 2,5 x 13 x 7,5 cm.
STREBEN=[-2.085,-.875,.875,2.085];erlaubt=[]
def anschluss_strebe(a,c):
 u=np.minimum(hi[a],hi[c])-np.maximum(lo[a],lo[c]);y=(lo[c][1]+hi[c][1])/2
 frei=[s for s in STREBEN if abs(y-s)<.01 and s not in erlaubt]
 if not (frei and teile[a][1]=='FPfannen' and hi[a][0]-lo[a][0]<.03 and teile[c][1:3]==['Konsolen','Honig'] and (u<=(.025,.13,.075)).all()):return False
 erlaubt.append(frei[0]);return True
dop=defaultdict(float);durch=defaultdict(lambda:[0,0.])
for a in dach:
 for c in holz:
  if (lo[c]>hi[a]).any() or (hi[c]<lo[a]).any():continue
  n=' x '.join(['/'.join(teile[a][1:3]),'/'.join(teile[c][1:3])])
  f=doppelt(a,c)
  if f>1e-4:dop[n]+=f
  t=max(tiefe_schnitt(K[a],K[c]),tiefe_schnitt(K[c],K[a]))
  if t>.002 and not anschluss_strebe(a,c):durch[n][0]+=1;durch[n][1]=max(durch[n][1],t)
erg['dach_gegen_holz']={'geprueft':[len(dach),len(holz)],'erlaubt_anschluss_an_streben':len(erlaubt),'doppelflaechen_m2':{k:round(v,4) for k,v in sorted(dop.items())},'durchdringungen_anzahl_tiefe_m':{k:[v[0],round(v[1],3)] for k,v in sorted(durch.items())}}
# ── Dreiecke ───────────────────────────────────────────────────────────────
soll={'nah_25':(30000,20,90),'fern_50':(15000,16,58),'innen_alles_gekauft':(33000,19,125)}
w3,w2=Q.auswerten(glb3),Q.auswerten(glb2);erg['modell']={}
for k,z in soll.items():
 r=lambda w:[w[k]['dreiecke'],w[k]['materialien'],w[k]['aufrufe']]
 erg['modell'][k]={'S2':r(w2),'S3':r(w3),'soll':list(z),'ok':all(a<=b for a,b in zip(r(w3),z))}
erg['grenzen_spiel']=w3['grenzen_spiel'];erg['materialien_gesamt']=w3['materialien_gesamt'];erg['bilder']=w3['bilder']
erg['anker']={k:v for k,v in w3['anker'].items() if k.startswith('Anker_')}
erg['uebrige_anker_wie_S2']=all(w3['anker'][k]==v for k,v in w2['anker'].items())
erg['teile_unterschied']={k:[w2['teile'].get(k,0),v] for k,v in w3['teile'].items() if w2['teile'].get(k)!=v}
# ── Belegung S3 gegen das Modell (ohne Kaufteile und die Teile, die in S3 ersetzt werden) ──
box={}
for n,r in {**S.FREI}.items():box[n]=(r,.33,2.2)
box['Zugang Stube']=((S.STUBE[0]+.051,S.STUBE[0]+.949,S.STUBE[3]-.9,S.STUBE[3]+.9),3.98,5.9)
box['Gang im Lager']=((S.STAPEL[3][0]+.42,S.STUBE[0],-1.4,1.5),3.98,5.9)
for i,(x,z) in enumerate(S.STAPEL):box[f'Stapel {i+1}']=((x-.41,x+.41,z-.31,z+.31),3.98,6.25)
erg['modell_in_flaechen']={}
for n,((x0,x1,z0,z1),y0,y1) in box.items():
 t={}
 u=np.array([x0+.002,y0,z0+.002]);o=np.array([x1-.002,y1,z1-.002])
 for k,m,T in alle:
  if k=='FernDach':continue
  for tri in T[((T.max(1)>u)&(T.min(1)<o)).all(1)]:
   # Dreieck am Quader abschneiden, Rest = Treffer.
   p=list(tri)
   for i in range(3):
    for w,e in ((u[i],1),(o[i],-1)):
     r=[]
     for j,c in enumerate(p):
      q=p[(j+1)%len(p)];s,v=e*(c[i]-w),e*(q[i]-w)
      if s>0:r.append(c)
      if s*v<0:r.append(c+(q-c)*s/(s-v))
     p=r
   if len(p)>2:t[k]=t.get(k,0)+1
 erg['modell_in_flaechen'][n]=t or 'frei'
# ── Plätze: Reichweite, Sitz, Kopffreiheit ─────────────────────────────────
A=w3['anker'];rohre=[T for k,m,T in alle if k!='FernDach'];TT=np.vstack(rohre);erg['plaetze']={}
for i,n in enumerate(('Arbeit_1_Haemmern','Arbeit_2_Blasebalg','Arbeit_3_Schleifen','Arbeit_4_Feinarbeit'),1):
 a,c=np.array(A[n]),np.array(A[f'Werkstueck_{i}'])
 def erste(p,r):
  # Nächster Treffer entlang r (Bisektion über die Strahllänge).
  if not strahl(TT,p,r).any():return None
  u,o=0.,1.
  for _ in range(14):
   m=(u+o)/2
   if strahl(TT,p,r*m).any():o=m
   else:u=m
  return round(o*float(np.linalg.norm(r)),3)
 kopf=[erste(a+[dx,.60,dz],np.array([0,6.,0])) for dx in (-.15,0,.15) for dz in (-.15,0,.15)]
 auflage=erste(c+[0,.02,0],np.array([0,-1.,0]))
 erg['plaetze'][n]={'reichweite_waagerecht':round(float(np.hypot(*(a-c)[[0,2]])),3),'auflage_unter_mitte':round((auflage or 0)-.02,3),'kopffreiheit_ab_fuss':round(min(v for v in kopf if v)+.60,2)}
hk=[T for k,T in K.items() if teile[k][1]=='Feinbank'];a=np.array([A['Arbeit_4_Feinarbeit'][0],0,A['Arbeit_4_Feinarbeit'][2]])
sitz=[T for T in hk if abs(T.reshape(-1,3).mean(0)[1]-S.ARBEITER4[1])<.05 and T[:,:,2].max()<.6]
erg['plaetze']['sitzhoehe_ueber_boden']=round(max(float(T[:,:,2].max()) for T in sitz)-.014,3)
# ── Kameras mit allen Käufen und vollen Stapeln ────────────────────────────
def kiste(x,z):
 u=[[x+sx*.41,3.95+h,z+sz*.33] for h in (0,2.3) for sz in (-1,1) for sx in (-1,1)]
 return [[u[i] for i in t] for t in ((0,1,3),(0,3,2),(4,5,7),(4,7,6),(0,1,5),(0,5,4),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,3,7),(1,7,5))]
VOLL=np.vstack([TT]+[np.array(kiste(x,z)) for x,z in S.STAPEL])
def abstand(p):
 R=[np.array(v,float) for v in np.ndindex(3,3,3)];R=[(v-1)/np.linalg.norm(v-1) for v in R if (v!=1).any()]
 for d in (.10,.15,.20,.25,.30,.40,.50):
  if any(strahl(VOLL,p,r*d).any() for r in R):return f'< {d}'
 return '>= 0.5'
erg['kameras']={n:abstand(np.array(v)) for n,v in A.items() if n.startswith('Blick_')}
def sicht(n,ziel,netz=VOLL):
 p=np.array(A[n]);z=np.array(ziel,float);return not strahl(netz,p,(z-p)*.985).any()
gx,gy=S.GLUT2[:2]
punkte=[(gx-2.55+dx*.4,1.22,1.45-gy+dz*.25) for dx in (-1,0,1) for dz in (-1,0,1)]
erg['sicht']={'L3_Glut_von_9':sum(sicht('Blick_Werk_L3',p) for p in punkte),'L3_Werkstueck4':sicht('Blick_Werk_L3',A['Werkstueck_4']),
 'L2_Rad':sicht('Blick_Werk_L2',(5.45,1.42,2.65)),'L2_Tretrad':sicht('Blick_Werk_L2',(6.40,1.50,2.65)),
 'Lager_ohne_Stapel_Pritsche_Wand':{n:[sicht(n,(1.55,4.60,-.35),TT),sicht(n,(.23,4.9,.2),TT)] for n in A if n.startswith('Blick_Lager')},
 'Lager_Pritsche':{n:sicht(n,(1.55,4.60,-.35)) for n in A if n.startswith('Blick_Lager')},
 'Lager_Bretterwand':{n:sicht(n,(.23,4.9,.2)) for n in A if n.startswith('Blick_Lager')}}
c=np.array([-1.4,-3.4,1.6]);erg['gegenprobe_treffer']['Hallenwand neben Fenster']=sum(bool(strahl(K[k],c-[0,.35,0],np.array([0,.7,0])).any()) for k in echt)
# ── Geschnitztes Holz aus zier_netz.py (nicht in den Rohteilen) ────────────
if (roh/'zier.json').exists():
 import zier_netz
 formen=json.loads((roh/'zier.json').read_text())['formen'];stuecke=[];entartet_z=0;dreiecke_z=defaultdict(int)
 for (a,g,l),netze_ in zier_netz.bauen(formen):
  for m,P,N,F,C in zier_netz.felder(netze_):
   T=P[F];fl=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1);entartet_z+=int((fl<1e-9).sum())
   stuecke.append((g,l,T));dreiecke_z[f'{g}/{m}/l{l}']+=len(F)
 nah=[(g,T) for g,l,T in stuecke if l!=2]
 TZ=np.vstack([T for g,l,T in stuecke])
 # Fenster: keine Flaeche der Zier in einer Rohoeffnung.
 treffer=[]
 for art,x,y,z,dreh,b,h,tiefe in fe:
  a=np.radians(dreh);u=np.array([np.cos(a),np.sin(a),0]);v=np.array([-np.sin(a),np.cos(a),0]);c=np.array([x,y,z])
  n_=sum(bool(strahl(TZ,c+s*u+[0,0,w]-v*.35,v*.70).any()) for s in np.linspace(-b/2+.12,b/2-.12,6) for w in np.linspace(-h/2+.12,h/2-.12,3))
  if n_:treffer.append([art,round(x-2.55,2),round(z+.3,2),round(1.45-y,2),n_])
 # Durchdringungen nah: je Stueck gegen alle sichtbaren Sculta-Teile.
 durch=defaultdict(lambda:[0,0.])
 for g,T in nah:
  u=T.reshape(-1,3).min(0);o=T.reshape(-1,3).max(0)
  for k in echt:
   if teile[k][3]==2 or (lo[k]>o).any() or (hi[k]<u).any():continue
   t=max(tiefe_schnitt(K[k],T),tiefe_schnitt(T,K[k]))
   if t>.002:
    n_=f'{g} x {"/".join(teile[k][1:3])}';durch[n_][0]+=1;durch[n_][1]=max(durch[n_][1],t)
 erg['zier']={'dreiecke':dict(sorted(dreiecke_z.items())),'entartete_flaechen':entartet_z,'fenster_mit_treffern':treffer,
  'durchdringungen_anzahl_tiefe_m':{k:[v[0],round(v[1],3)] for k,v in sorted(durch.items())}}
# ── Eckenfarbe (Stadtansicht.Modelle.cs, SchmiedHolzHell) ──────────────────────────────
def eckenfarbe(pfad):
 """[Holzflaechen mit COLOR_0, Holzflaechen ohne, andere Flaechen mit COLOR_0]"""
 d,_=Q.lesen(pfad);p=[(d['materials'][q['material']]['name'],'COLOR_0' in q['attributes']) for m_ in d['meshes'] for q in m_['primitives']]
 return [sum(n=='Schmied_Honig' and c for n,c in p),sum(n=='Schmied_Honig' and not c for n,c in p),sum(n!='Schmied_Honig' and c for n,c in p)]
erg['eckenfarbe']={'S3':eckenfarbe(glb3),'S2':eckenfarbe(glb2),'S1':eckenfarbe(glb2.with_name('schmied_s1_flach.glb'))}
ziel.write_text(json.dumps(erg,indent=1,ensure_ascii=False),encoding='utf8')
print('ok')
