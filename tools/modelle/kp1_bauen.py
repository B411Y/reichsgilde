"""KP-1 auf #664. Erzeugt zwei Schnitte und zwei Arbeitsmodelle in einem neuen Ordner.
Blender -b --factory-startup -t 6 --python-exit-code 1 -P tools/modelle/kp1_bauen.py -- VORHER AUSGABE
VORHER enthält die beiden Menschen-GLB aus probe/ vor KP-1. Keine Kaufquellen erforderlich.
"""
import sys, math, struct, json
from pathlib import Path
import numpy as np
from mathutils import Vector, Quaternion
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).parent))
from kp1_kontakt import Glb, wege, daten, schicht, norm, glatt, baum, matrizen

def normal(x,f):
 n=np.zeros_like(x)
 e=norm(np.cross(x[f[:,1]]-x[f[:,0]],x[f[:,2]]-x[f[:,0]]))
 for i in range(3):np.add.at(n,f[:,i],e)
 return norm(n)
class Schnitt:
 def __init__(self,id,g):
  self.id=id
  self.names=g.names+['Gugel_0','Gugel_1']
  self.kopf=self.names.index('Head')
  self.hals=self.names.index('neck_01' if id<2 else 'Neck')
  self.brust=self.names.index('spine_03' if id<2 else 'UpperChest')
  self.x=[];self.f=[];self.uv=[];self.w=[];self.stuecke={}
  if not id%2:
   if id==0:
    a,f=daten(g,'Tripo_mensch_Koerper');x=schicht(a)
   else:
    a,f=daten(g,'Nah_cotte');x=a['POSITION']*1000
    f=f[a['TEXCOORD_0'][f[:,0],0]!=4]
   self.baum=baum(x,f);self.a=a;self.x0=x;self.f0=f
 def punkt(self,p,uv,w=None):
  i=len(self.x);self.x.append(p);self.uv.append(uv);self.w.append(w or {self.kopf:1.})
  return i
 def verbinden(self,oben,unten):
  for a,b,c,d in zip(oben,oben[1:],unten,unten[1:]):
   if a!=b:self.f.append((a,c,b))
   if c!=d:self.f.append((b,c,d))
 def schulter(self,p,t):
  # Nächster Punkt und Gewichte des Oberteils. Abstand in Millimetern.
  q,n,i,d=self.baum.find_nearest(p)
  tri=self.f0[i];a,b,c=self.x0[tri]
  u,v=np.linalg.lstsq(np.array([b-a,c-a]).T,np.array(q)-a,rcond=None)[0]
  w={}
  for k,r in zip(tri,[1-u-v,u,v]):
   for j,h in zip(self.a['JOINTS_0'][k],self.a['WEIGHTS_0'][k]):
    w[int(j)]=w.get(j,0)+float(r*h)
  wert=glatt(t*2)
  w={j:h*wert for j,h in w.items()}
  w[self.hals]=w.get(self.hals,0)+1-wert
  return w
 def bauen(self):
  id=self.id;frau=id%2;stadt=id<2
  # Höhe, halbe Breite, hintere und vordere Tangente, Öffnungswinkel
  tab=[
  [(1814,0,5,5,0),(1809,32,-32,45,0),(1794,60,-64,76,0),(1767,80,-89,100,0),(1739,89,-99,112,0),(1724,92,-103,116,.58),(1696,101,-102,119,.84),(1661,101,-92,120,.91),(1625,82,-79,122,.86),(1593,76,-77,123,.66),(1570,81,-86,121,.42),(1556,88,-92,116,0),(1544,101,-103,104,0)],
  [(1671.5,0,-38,-38,0),(1667,28,-71,-4,0),(1655,50,-95,21,0),(1634,68,-116,44,0),(1607,78,-128,58,0),(1591,80,-131,63,.7),(1570,87,-130,61,1.14),(1546,90,-121,53,1.38),(1527,84,-111,48,1.64),(1510,73,-106,45,1.95)],
  [(1757,0,52,52,0),(1751,36,9,97,0),(1734,65,-21,139,0),(1717,80,-39,154,0),(1698,89,-49,163,.63),(1665,97,-57,171,.89),(1635,102,-59,174,.96),(1604,101,-55,175,.94),(1574,87,-48,177,.79),(1547,86,-49,173,.61),(1525,90,-52,163,.56),(1495,101,-58,138,.46),(1472,112,-69,110,0)],
  [(1615,0,41,41,0),(1608,35,0,87,0),(1590,61,-27,126,0),(1571,75,-40,144,0),(1552,82,-46,149,.67),(1528,87,-47,149,1.06),(1505,89,-44,144,1.35),(1480,89,-39,133,1.48),(1458,87,-35,115,1.61),(1441,76,-35,95,1.85),(1430,69,-34,89,2.1)]
  ][id]
  m=32 if stadt else 24
  rows=[]
  for j,(y,x,h,v,o) in enumerate(tab):
   row=[]
   for k in range(m+1):
    if (k==m and o==0) or (j==0 and k):row.append(row[0]);continue
    u=k/m;a=o+(math.tau-2*o)*u;s=math.sin(a);c=math.cos(a)
    w=glatt((j-(len(tab)-5))/4) if not frau else 0
    tiefe=(v-h)/2
    falte=(1.9*math.sin(9*a+.42*j)*glatt((j-4)/4) if frau else (2.1*(-1)**j+1.4*math.cos(7*a))*glatt((j-7)/3))
    # Ohren sitzen seitlich vor der Schläfenlinie, Stirnbogen leicht gewölbt.
    yy=y+((5*c*c-4)*glatt((j-1)/2) if j<=4 else 0)
    if frau:yy+=max(0,c)*glatt((j-4)/4)*6
    if not frau:yy+=(10 if stadt else 62)*max(0,1-abs(c+.2)*1.15)*glatt((j-8)/4)
    if id==2 and j>=8:
     yy+=max(0,1-abs(c+.2))*[0,4,10,15,0][j-8]
     if j>=11:falte=0
    if id==0 and j>=10:yy+=9*math.exp(-((c+.5)/.32)**2)*(j-9)/3
    p=[(x+falte)*s,yy,h+tiefe+(tiefe+falte)*c]
    anteil={self.kopf:1-w,self.hals:w}
    if id==2:
     w=glatt((j-7)/4)
     b=glatt((j-9)/3)*(1-.8*max(0,c)**2)
     anteil={self.kopf:1-w,self.hals:w*(1-b),self.brust:w*b}
    if id==3:
     w=glatt((j-6)/4)
     anteil={self.kopf:1-w,self.hals:w*.55,self.brust:w*.45}
    row.append(self.punkt(p,[u,j/(len(tab)-1)],anteil))
   if rows:self.verbinden(rows[-1],row)
   rows.append(row)
  if not frau:
   # Der Kragen setzt ohne zweite, überlappende Fläche am letzten Halsring an.
   anzahl=7 if stadt else 3
   for j in range(1,anzahl+1):
    row=[];t=j/anzahl
    for k in range(m):
     u=k/m;a=u*math.tau;s=math.sin(a);c=math.cos(a)
     if stadt:
      x=(101+103*t)*s
      y=1544-t*(61+100*abs(c)**3+13*c)
      z=3-9*t+(101+75*t)*c
     else:
      x=(112+22*t)*s
      y=1472-t*(-6+99*abs(c)**3+8*c)
      z=20.5-2*t+(89.5+35*t)*c
     if stadt:
      z-=39*t*max(0,c)**3
      y+=16*(1-abs(c))*math.sin(t*math.pi)+5*math.exp(-((c+.55)/.27)**2)*(1-t)
     else:y+=max(0,1-abs(c+.2)*1.15)*(62-20*t)+13*t*abs(s)**3+6*max(0,c)*abs(s)*t
     p=np.array([x,y,z])
     # Projektion auf die bekleidete Schulter entlang der schrägen Schnittachse.
     richtung=Vector((.35*s,1-abs(c)**2*.81,c)).normalized()
     q,n,i,d=self.baum.ray_cast(Vector(p)+richtung*65,-richtung,150)
     if stadt and q is not None:
      p+=np.array(richtung)*max(-42*t,65-d+19)
     if stadt:
      # Beim seitlichen Blick dreht sich der Hals über dem Schlüsselbein.
      p[1]+=6.5*math.exp(-((abs(p[0])-103)/36)**2-((p[2]+46)/37)**2)
     row.append(self.punkt(p,[u,t],self.schulter(p,t) if stadt else {self.hals:.8*max(0,c)**2*(1-t),self.brust:1-.8*max(0,c)**2*(1-t)-.23*t*abs(s)**4,self.names.index('LeftShoulder' if s>0 else 'RightShoulder'):.23*t*abs(s)**4}))
    row.append(row[0]);self.verbinden(rows[-1],row);rows.append(row)
  self.stuecke['Haube' if frau else 'Gugel']=len(self.f)
  # Umgelegte offene Säume entlang des Randes, ohne doppelte Innenhaut.
  kanten={}
  for a,b,c in self.f:
   for i,j in [(a,b),(b,c),(c,a)]:
    if (j,i) in kanten:kanten.pop((j,i))
    else:kanten[i,j]=1
  N=normal(np.array(self.x),np.array(self.f))
  innen={}
  for i,j in kanten:
   for k in (i,j):
    if k not in innen:innen[k]=self.punkt(list(self.x[k]-N[k]*(1.5 if frau else 3.6)),self.uv[k],self.w[k])
   self.f.extend([(j,i,innen[i]),(j,innen[i],innen[j])])
  self.stuecke['Saum']=len(self.f)
  if frau:
   for seite in [-1,1]:
    for j in range(10):
     t=j/9;row=[]
     for k in range(3):
      p=[seite*(7+12*t+4*math.sin(t*5))+(k-1)*6,tab[-1][0]-t*((65 if stadt else 43)+5*seite),tab[-1][2]-3-26*math.sin(t*1.8)+.8*(k-1)**2]
      if j==0 and k==(2 if seite<0 else 0):
       row.append(rows[-1][m//2]);continue
      row.append(self.punkt(p,[k/2,t],None if stadt else {self.hals:.55*(1-t),self.brust:.45+.55*t}))
     if j:self.verbinden(vor,row)
     vor=row
    self.stuecke['Band'+str(seite)]=len(self.f)
  else:
   # Geschlossener Wollschlauch, in mm. Die Naht beginnt am vorhandenen
   # Hinterkopfpunkt. Die Ringebene folgt der Tangente der Falllinie.
   self.kette=[]
   naht=rows[3][m//2]
   ursprung=np.array(self.x[naht])
   laenge=261 if stadt else 244
   def mitte(t):
    return ursprung+np.array([0.,-laenge*t*(.24+.76*t),
     -(40 if stadt else 43)*(1-(1-t)**6)+13*math.sin(math.pi*t**2)**2-(29 if stadt else 20)*t**7])
   vor=[naht]*13
   for j in range(25):
    t=(j+1)/25
    p=mitte(t)
    if j==0:self.kette.append(ursprung.tolist())
    if j in (14,24):self.kette.append(p.tolist())
    dy,dz=(mitte(t+.0001)-mitte(t-.0001))[1:]
    quer=norm(np.array([0.,-dz,dy]))
    u=(t-.04)/.96
    breit=14-10.5*u**1.45
    dick=8-6*u**1.85
    if stadt:
     a=glatt((u-.04)/.36);b=glatt((u-.43)/.48)
     w={self.kopf:1-a,len(self.names)-2:a-b,len(self.names)-1:b}
    else:
     a=glatt((u-.48)/.52);b=glatt((u-.71)/.29)
     w={self.kopf:1-a,self.hals:a-.65*b,self.brust:.65*b}
    row=[]
    for k in range(12):
     phi=math.tau*k/12
     punkt=p+[breit*math.cos(phi),0,0]+quer*dick*math.sin(phi)
     row.append(self.punkt(punkt,[.5+.5*math.cos(phi),t],w))
    row.append(row[0]);self.verbinden(vor,row);vor=row
   ende=self.punkt(p+2*norm(mitte(1)-mitte(.999)),[.5,1],w)
   self.verbinden(vor,[ende]*13)
   self.stuecke['Zipfel']=len(self.f)
  self.x=np.array(self.x);self.f=np.array(self.f);self.n=normal(self.x,self.f)
  self.b=np.zeros((len(self.x),4),np.uint8);self.a=np.zeros_like(self.b,dtype=np.float32)
  for i,w in enumerate(self.w):
   for j,(k,r) in enumerate(sorted(w.items(),key=lambda z:-z[1])[:4]):
    if r>0:self.b[i,j]=k;self.a[i,j]=r
  self.a/=self.a.sum(1,keepdims=True)
  return self

def hand(g,clip,winkel):
 # Den rechten Unterarm kurz vor der Kinnpassage etwas weiter nach vorn führen.
 
 arm=g.names.index('RightLowerArm')
 eltern=g.names.index('RightUpperArm')
 c=next(c for c in clip['channels'] if c['target']==dict(node=g.skin['joints'][arm],path='rotation'))
 s=clip['samplers'][c['sampler']]
 zeit=g.arr(s['input']).ravel()
 alt=g.arr(s['output'])
 assert len(zeit)==(23 if clip['name']=='Haemmern' else 97)
 M=matrizen(g,clip,zeit)
 inv=g.arr(g.skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1).astype(float)
 rest=np.linalg.inv(inv)
 rest[:,:3,3]*=1000
 for i in range(len(zeit)):
  fenster={'Trinken':[(36,40),(62,66)],'Schreiben':[(51,55),(74,85)],'Zaehlen':[(20,35)],'Haemmern':[(8,15)]}
  faktor=max(glatt((i-a+6)/6)*glatt((b+6-i)/6) for a,b in fenster[clip['name']])
  if not faktor:continue
  # Tangente am Bogen des Handgelenks im Brustraum.
  v=(M[i,g.names.index('RightHand')]@rest[g.names.index('RightHand')]-M[i,arm]@rest[arm])[:3,3]
  vor=M[i,g.names.index('UpperChest'),:3,2]
  achse=norm(np.cross(v,vor))
  basis=(M[i,eltern]@rest[eltern])[:3,:3]
  q=Quaternion((alt[i,3],*alt[i,:3]))
  q=Quaternion(Vector(basis.T@achse),math.radians(winkel*faktor))@q
  alt[i]=[*q[1:],q[0]]
 ac=g.j['accessors'][s['output']]
 view=g.j['bufferViews'][ac['bufferView']]
 off=view.get('byteOffset',0)+ac.get('byteOffset',0)
 g.b[off:off+alt.nbytes]=alt.tobytes()

def rand(x,f):
 kanten={}
 for d in f:
  for i,j in zip(d,np.roll(d,-1)):
   a,b=(tuple(np.rint(x[h]*100).astype(int)) for h in (i,j))
   if a==b:continue
   if (b,a) in kanten:kanten.pop((b,a))
   else:kanten[a,b]=(i,j)
 return kanten

def nacken(g,a,wahl,f,zusatz,stoff):
 # Das frühere lange Leinen verdeckte den offenen Hinterkopf. Den freien
 # Rand am Hals mit einer anliegenden Haarfläche bis unter die Kappe schließen.
 x=a['POSITION'][wahl]*1000
 kanten=rand(x,f)
 start=max(kanten,key=lambda k:k[0][1])
 e=start;loop=[]
 while True:
  i,j=kanten.pop(e);loop.append(i)
  if e[1]==start[0]:break
  e=next(k for k in kanten if k[0]==e[1])
 assert min(x[loop,1])>1380 and len(loop)>12
 punkte=list(x[loop]);bind=list(a['JOINTS_0'][wahl[loop]]);anteil=list(a['WEIGHTS_0'][wahl[loop]])
 m=len(loop);dreiecke=[]
 for j in range(1,4):
  t=j/4
  for i in range(m):
   q=x[loop[i]];p=q*(1-t)+np.array([0,1512,-30])*t
   p[0]*=1+.26*math.sin(math.pi*t)
   p[2]-=max(0,q[2]+20)*.325*math.sin(math.pi*t)
   p[1]+=max(0,q[1]-1510)*.55*math.sin(math.pi*t)
   r=glatt((1495-p[1])/70)
   bind.append([g.names.index('Head'),g.names.index('Neck'),g.names.index('UpperChest'),0])
   anteil.append([1-r,.62*r,.38*r,0]);punkte.append(p)
   u=(j-1)*m+i;v=(j-1)*m+(i+1)%m
   dreiecke.extend([(v,u,u+m),(v,u+m,v+m)])
 punkte.append([0,1512,-30]);bind.append([g.names.index('Head'),0,0,0]);anteil.append([1,0,0,0])
 for i in range(m):dreiecke.append((3*m+(i+1)%m,3*m+i,4*m))
 p=np.array(punkte,dtype=float);d=np.array(dreiecke)
 erg=dict(POSITION=p/1000,NORMAL=normal(p,d),JOINTS_0=bind,WEIGHTS_0=anteil,
   TEXCOORD_0=np.tile([4,1],(len(p),1)),COLOR_0=np.full((len(p),4),65535))
 return {k:np.vstack([zusatz[k],erg[k]]) for k in zusatz},np.vstack([stoff,d+len(zusatz['POSITION'])])

def schreiben(g,d,name):
 j=g.j
 # Jeder geänderte Zugriff erhält einen eigenen Bereich. Unveränderte Spuren bleiben bytegleich.
 def neu(i,x):
  a=j['accessors'][i].copy()
  x=x.astype(g.arr(i).dtype)
  a.update(count=len(x),bufferView=len(j['bufferViews']),byteOffset=0)
  for k,fn in [('min',np.min),('max',np.max)]:
   if k in a:a[k]=fn(x,axis=0).tolist()
  g.b.extend(bytes(-len(g.b)%4))
  j['bufferViews'].append(dict(buffer=0,byteOffset=len(g.b),byteLength=x.nbytes))
  g.b.extend(x.tobytes());j['accessors'].append(a)
  return len(j['accessors'])-1
 for ziel,(quelle,wahl,zusatz,faces) in d.items():
  p=g.ms[ziel][0];q=g.ms[quelle][0]
  assert len(p.get('targets',[]))==len(q.get('targets',[]))
  for k,i in list(q['attributes'].items()):
   x=g.arr(i)[wahl]
   if k in zusatz:x=np.vstack([x,zusatz[k]])
   p['attributes'][k]=neu(i,x)
  for a,b in zip(p.get('targets',[]),q.get('targets',[])):
   for k,i in list(b.items()):
    x=g.arr(i)[wahl]
    a[k]=neu(i,np.vstack([x,np.zeros((len(zusatz.get('POSITION',[])),3))]))
  p['indices']=neu(q['indices'],faces.reshape(-1,1))
 j['buffers'][0]['byteLength']=len(g.b)
 g.b.extend(bytes(-len(g.b)%4))
 text=json.dumps(j,separators=(',',':')).encode()
 text+=b' '*(-len(text)%4)
 with name.open('xb') as f:
  f.write(struct.pack('<4sIIII',b'glTF',2,len(text)+len(g.b)+28,len(text),0x4e4f534a))
  f.write(text);f.write(struct.pack('<I4s',len(g.b),b'BIN\0'));f.write(g.b)

def arbeitskleid(id,g,s,out):
 teile={}
 for stufe in ['Nah_','Fern_']:
  for alt,ziel in ([('cotte','gugel'),('rock','kutte')] if id==2 else [('haube','haube'),('bettler','bettler')]):
   a,f=daten(g,stufe+alt)
   z=a['TEXCOORD_0'][:,0].round();y=a['POSITION'][:,1]
   weg=z==4 if id==2 else (z==5)|((z==0)&(y>1.37))
   wahl,f=np.unique(f[~weg[f].any(1)],return_inverse=True)
   f=f.reshape(-1,3)
   zusatz=dict(POSITION=s.x/1000,NORMAL=s.n,JOINTS_0=s.b,WEIGHTS_0=s.a,
    TEXCOORD_0=np.tile([5,-255],(len(s.x),1)),COLOR_0=np.full((len(s.x),4),65535))
   stoff=s.f
   if id==3:zusatz,stoff=nacken(g,a,wahl,f,zusatz,stoff)
   teile[stufe+ziel]=(stufe+alt,wahl,zusatz,np.vstack([f,stoff+len(wahl)]))
 # Hüte mit eigenem Sitz und Krempe. Maße je Schnitt in mm.
 for art in ['barett','eisenhut','stroh']:
  name='Zub_'+art
  a,f=daten(g,name)
  x=a['POSITION']*1000
  z0=(38.40849 if id==2 else 29.53382)
  profil=({'barett':[(1696,104,121),(1733,118,126),(1751,111,113),(1760,62,69)],
            'eisenhut':[(1665,200,195),(1675,110,125),(1720,109,123),(1752,82,99),(1762,43,56)],
            'stroh':[(1667,190,185),(1685,109,124),(1741,106,119),(1764,75,88)]} if id==2 else
           {'barett':[(1554,93,111),(1590,118,121),(1611,106,114),(1625,60,68)],
            'eisenhut':[(1512,200,195),(1534,99,118),(1576,98,115),(1610,81,96),(1627,42,50)],
            'stroh':[(1526,190,185),(1544,96,116),(1600,91,105),(1628,74,84)]})[art]
  for y,(h,rx,rz) in zip(np.unique(x[:,1]),profil,strict=True):
   mask=abs(a['POSITION'][:,1]*1000-y)<.01
   xx=x[mask,0];zz=x[mask,2]-z0
   x[mask,0]=xx*rx/abs(xx).max();x[mask,1]=h
   x[mask,2]=zz*rz/abs(zz).max()+(52 if id==2 else 43)
  # Getrennte Attribute erhalten die vorhandenen Farben und harten Krempenkanten.
  p=g.ms[name][0]
  g.b.extend(bytes(-len(g.b)%4))
  for key,wert in [('POSITION',x/1000),('NORMAL',normal(x,f))]:
   idx=p['attributes'][key];ac=g.j['accessors'][idx]
   view=g.j['bufferViews'][ac['bufferView']]
   off=view.get('byteOffset',0)+ac.get('byteOffset',0)
   g.b[off:off+wert.nbytes]=wert.astype('<f4').tobytes()
   if 'min' in ac:ac.update(min=wert.min(0).tolist(),max=wert.max(0).tolist())
 if id==2:
  for stufe in ('Nah_','Fern_'):
   for name in ('cotte','rock','bettler'):
    a,f=daten(g,stufe+name)
    att=g.ms[stufe+name][0]['attributes']
    x=a['POSITION']*1000
    mask=a['TEXCOORD_0'][:,0]==4
    h=x[mask]
    h[:,1]-=21*glatt((h[:,1]-1670)/102)
    h[:,2]+=9*glatt((h[:,1]-1620)/65)*glatt((10-h[:,2])/60)
    x[mask]=h
    ac=g.j['accessors'][att['POSITION']]
    view=g.j['bufferViews'][ac['bufferView']]
    off=view.get('byteOffset',0)+ac.get('byteOffset',0)
    g.b[off:off+x.nbytes]=(x/1000).astype('<f4').tobytes()
    ac.update(min=(x/1000).min(0).tolist(),max=(x/1000).max(0).tolist())
 for clip in g.j['animations']:
  winkel=({'Trinken':4.5,'Schreiben':5.5,'Zaehlen':3.5} if id==2 else {'Haemmern':11}).get(clip['name'])
  if winkel:hand(g,clip,winkel)
 schreiben(g,teile,out/(Path(wege[id]).name+'.glb'))

def bau(out):
 out.mkdir()
 for id,path in enumerate(wege):
  g=Glb(path if id<2 else str(vorher/Path(path).name))
  if id>=2 and len(g.arr(g.ms["Nah_"+("gugel" if id==2 else "haube")][0]["attributes"]["POSITION"])) != (2275 if id==2 else 2682):
   raise ValueError("Für den Neubau werden die unveränderten Arbeitsmodelle aus 4e0697257 benötigt")
  s=Schnitt(id,g).bauen()
  if id<2:
   obj=dict(Knochen=s.names,Punkte=s.x.round(3).tolist(),Normalen=s.n.round(6).tolist(),Muster=np.round(s.uv,5).tolist(),
    Bindung=s.b.tolist(),Gewicht=s.a.astype(float).round(7).tolist(),Dreiecke=s.f.tolist(),Kette=getattr(s,'kette',[]),Teile=s.stuecke)
   (out/('schnitt_'+Path(path).name+'.json')).write_text(json.dumps(obj,separators=(',',':')))
  else:arbeitskleid(id,g,s,out)
  print(id,len(s.x),len(s.f),s.stuecke)

if __name__=='__main__':
 vorher,out=map(Path,sys.argv[sys.argv.index('--')+1:])
 assert vorher.is_absolute() and out.is_absolute()
 bau(out)
