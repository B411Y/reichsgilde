"""Baustein Moselschiefer (Blender): eigene nahtlose Kachel 2,40 x 2,10 m mit zwölf Reihen, ohne Fremdvorlage, dazu die UV-Projektion.

Die Kachel wird hier aus einer Höhenzeichnung berechnet (Platten 20-28 cm breit, 17,5 cm sichtbar, Stöße versetzt, Unterkanten um
5 mm gebrochen, einzelne Ecken abgeschlagen). Farbe und Tangentennormale entstehen aus derselben Zeichnung, ohne gerichtetes Licht.
U läuft parallel zum First, V von der Traufe hangaufwärts und wächst je Dachreihe um 1/12."""
import random
import numpy as np

REIHEN,BREITE,HOEHE,PIX=12,2.40,2.10,512
# Grundton der Platten (Nutzer SM-4), gemessen an Fotos alter Schieferdächer (Mosel, Monschau) und am Domdach im Spiel,
# etwas blauer als der matte Dom. Das warme Spiellicht nimmt der Textur etwa die Hälfte der Sättigung.
GRUNDTON=(0x4B,0x5E,0x76)
RAUHEIT=.80

def kachel(saat=1402):
 """Farbe (sRGB 0..1) und Höhe in m, Zeile 0 unten (wie Blender-Bildpunkte)."""
 R=random.Random(saat);N=PIX
 grund=np.array(GRUNDTON,float)
 farbe=np.zeros((N,N,3));hoehe=np.zeros((N,N))
 mx=N/BREITE;my=N/HOEHE;reihe=N/REIHEN
 spalten=np.arange(N)
 kanten=[];unten=[]
 for r in range(REIHEN):
  # Plattenbreiten, bis die Kachel voll ist; der Rest wird verteilt, damit die Kachel nahtlos bleibt.
  w=[]
  while sum(w)<BREITE-.20:w.append(R.uniform(.20,.28))
  w=np.array(w)*BREITE/sum(w)
  start=(r*.41+R.uniform(-.04,.04))%1*float(w.mean())
  gr=np.cumsum(np.concatenate(([start],w)))*mx
  plattex=np.zeros(N,int);fuge=np.zeros(N,bool);kante=np.zeros(N);ab=0
  for i in range(len(w)):
   a,b=gr[i],gr[i+1]
   sel=((spalten-a)%N)<(b-a)
   plattex[sel]=i
   u=((spalten[sel]-a)%N)/(b-a)
   # Unterkante um +-5 mm gebrochen, gelegentlich eine Ecke schräg abgeschlagen.
   k=R.uniform(-.005,.005)+R.uniform(-.004,.004)*(u-.5)
   if R.random()<.28:
    ecke=R.uniform(.25,.45);tief=R.uniform(.014,.028)
    s=u if R.random()<.5 else 1-u
    k=k+np.clip(1-s/ecke,0,1)*tief
   kante[sel]=k*my
  for g in gr[:-1]:
   for d in (-1,0,1):fuge[int(g+d)%N]=d<1
  kanten.append((plattex,fuge,len(w)));unten.append(kante)
 # Einzelne Platten leicht heller, dunkler oder ins Violettgraue, höchstens drei gleiche nebeneinander.
 violett=grund*(1.10,.96,1.0)
 toene=[]
 for r in range(REIHEN):
  n=kanten[r][2];ton=[]
  while len(ton)<n:
   z=R.random()
   c=grund*.87 if z<.22 else grund*1.13 if z<.44 else violett if z<.57 else grund
   ton+=[c*R.uniform(.96,1.04)]*R.choice((1,1,2,3))
  toene.append(np.array(ton[:n]))
 yy=np.arange(N)[:,None]+.5
 # Wo sich zwei Reihen überlappen, liegt die obere Platte (kleinerer Abstand zu ihrer Unterkante) vorn.
 nah=np.full((N,N),9.)
 for r in range(REIHEN):
  plattex,fuge,_=kanten[r]
  y0=r*reihe+unten[r][None,:]
  # Die Platte reicht von ihrer Unterkante zwei Reihen hinauf; die Reihe darüber deckt sie ab.
  for versatz in (0,-N,N):
   h=(yy+versatz-y0)/reihe
   sel=(h>=0)&(h<1.25)
   sel&=h<nah
   if not sel.any():continue
   ys,xs=np.nonzero(sel)
   hh=h[ys,xs];nah[ys,xs]=hh
   c=toene[r][plattex[xs]]
   hoehe[ys,xs]=.008*(1.25-hh)
   f=fuge[xs]
   hoehe[ys[f],xs[f]]-=.003
   # Weich gemalt: Fugen nur etwas dunkler, die Spaltkante läuft über 9 Punkte aus, der Schatten oben blendet ein.
   c=c*np.where(f,.80,1.0)[:,None]
   kante=np.clip(1-hh*reihe/9,0,1)**1.5
   c=c*(1+.17*kante)[:,None]
   schatten=np.clip((hh-.62)/.38,0,1)**2
   c=c*(1-.24*schatten)[:,None]
   farbe[ys,xs]=c
 # feine Spaltlinien, sparsam
 for _ in range(90):
  x=R.randrange(N);y=R.randrange(N);l=R.randint(10,26);neig=R.uniform(-.25,.25)
  ton=R.choice((.93,1.07))
  for i in range(l):farbe[int(y+i*neig)%N,(x+i)%N]*=ton
 korn=np.random.default_rng(saat).random((64,64))
 korn=np.kron(korn,np.ones((8,8)))
 for _ in range(2):korn=(korn+np.roll(korn,4,0)+np.roll(korn,4,1)+np.roll(korn,(4,4),(0,1)))/4
 farbe*=(1+.10*(korn-korn.mean()))[:,:,None]
 return np.clip(farbe/255,0,1),hoehe

def normale(hoehe):
 """Tangentennormale aus der auf 256 Punkte gemittelten Höhe, wieder normiert, auf 512 vervielfacht (bild() mittelt 2 x 2)."""
 h=hoehe.reshape(256,2,256,2).mean((1,3))
 dx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*BREITE/256)
 dy=(np.roll(h,-1,0)-np.roll(h,1,0))/(2*HOEHE/256)
 n=np.stack((-dx,-dy,np.ones_like(dx)),-1)
 n/=np.linalg.norm(n,axis=-1,keepdims=True)
 return np.repeat(np.repeat(n,2,0),2,1)*.5+.5

def material(bpy,bild,name='Schiefer'):
 farbe,hoehe=kachel()
 ma=bpy.data.materials.new(name);ma.use_nodes=True
 nt=ma.node_tree;p=nt.nodes.get('Principled BSDF')
 p.inputs['Roughness'].default_value=RAUHEIT;p.inputs['Metallic'].default_value=0
 t=nt.nodes.new('ShaderNodeTexImage');t.image=bild('F_'+name,farbe)
 nt.links.new(t.outputs[0],p.inputs['Base Color'])
 t=nt.nodes.new('ShaderNodeTexImage');t.image=bild('N_'+name,normale(hoehe));u=nt.nodes.new('ShaderNodeNormalMap')
 nt.links.new(t.outputs[0],u.inputs[1]);nt.links.new(u.outputs[0],p.inputs['Normal'])
 return ma

def projektion(laengs,hang,reihe,versatz):
 """UV eines Dachteils. laengs: Meter parallel zum First; hang: waagerechter Abstand von der Traufe je Ecke;
 reihe: waagerechte Breite einer Dachreihe. Ein schmales Teil ist eine Reihe (eine Texturreihe), ein breites läuft durch."""
 r=hang/reihe
 if hang.max()-hang.min()<=1.4*reihe:
  i=np.floor((hang.max()+hang.min())/2/reihe+1e-6)
  r=i+np.clip(r-i,.0,.999)
 return np.stack((laengs/BREITE+versatz,r/REIHEN),1)

def sichtbar(P,F,g,M):
 """Verdeckte Flächen eines Schieferteils weglassen: Unterseiten (liegen auf der Schalung) und die firstseitige
 Stirn einer Reihe (steckt unter der Reihe darüber). Die Rohkörper bleiben geschlossen."""
 n=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]])
 n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-15)
 weg=n[:,2]<-.5
 if not (n[:,2]>.999).any() and g!='Kehle':   # nur geneigte Teile, nicht der senkrechte Wandanschluss
  if g.startswith('F'):achse,mitte=0,M.FIRST_X
  elif g=='Gaube':achse,mitte=0,M.GAUBE[0] if P[:,0].mean()>0 else -M.GAUBE[0]
  else:achse,mitte=1,0
  weg|=(abs(n[:,2])<.1)&(n[:,achse]*(P[F][:,:,achse].mean(1)-mitte)<0)&(abs(n[:,achse])>.9)
 return F[~weg]

def huelle(vorher,M):
 """Ersetzt die UV-Funktion nur für das Material „Schiefer“; Dach je Gruppe (Haus, Flügel, Gaube)."""
 def uv(P,N,m,g,s):
  if m!='Schiefer':return vorher(P,N,m,g,s)
  x,y,z=P.T
  if g.startswith('F'):
   seite=1 if x.mean()>M.FIRST_X else -1
   ende=(M.FX1+M.UEBER_O-M.FIRST_X) if seite>0 else (M.FIRST_X-M.FX0)
   n=19 if seite>0 else 17
   return projektion(y,ende-np.abs(x-M.FIRST_X),ende/n,.37 if seite>0 else .71)
  if g in ('Gaube','Kehle'):
   mitte=M.GAUBE[0] if x.mean()>0 else -M.GAUBE[0]
   dz=M.GAUBE[1]/2+.15
   if g=='Kehle':return np.stack((y/BREITE,np.full(len(y),.985/REIHEN)),1)
   return projektion(y,dz-np.abs(x-mitte),dz/8,.13 if x.mean()>mitte else .55)
  return projektion(x,4-np.abs(y),.125,.29 if y.mean()>0 else 0)
 return uv
