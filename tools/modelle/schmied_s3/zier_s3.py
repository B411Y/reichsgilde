"""Goldschmiede (Stufe 3): geschnitztes Holz (Entwurf B): Band unter den Fenstern, lange Kerben in Streben, Ortgang und Eckstaendern,
Stirnbretter der beiden Gauben. Wird in bau_s3.py nach dach_s3.zuletzt() aufgerufen und ersetzt Teile der Halle und des Dachs
(Gruppe „_weg“, dach_s3.streichen nimmt sie heraus). Neue Teile kommen zuletzt, damit die Maserung der uebrigen Teile bleibt.

Aufteilung: Gauben, Schwelle unter der Ladeluke, flache Fernfassungen und der Ausschnitt der Gegenstreben sind Sculta-Zeilen. Die
geschnitzten Nahflaechen (Band, Kerben) stehen hier nur als „formen“; zier_netz.py baut sie im Blender-Schritt. Grund: Sculta zerlegt
die Schnitte in 106 bis 165 Dreiecke je Motiv, nah waeren es 34.279 statt hoechstens 30.000.

Farben je Ecke an Sculta-Teilen (Sculta nimmt sRGB, gespeichert wird linear), ausgewertet in zier_farbe.py:
  Grauwert   Holz (Schmied_Honig) als Vielfaches des hellen Tons (1,0 = hell)
  Magenta    Holz im bisherigen Ton (1 / Faktor)
  Blau       Flaeche bleibt Eiche, ohne Farbe"""
from math import *
import re
import bauteile as b
from bauteile import f

MARKE_GRUND,MITTEL=(0,0,1),(1,0,1)
HELL,DUNKEL,FERN_HELL=1.0,.07,.8
regeln={}   # Sculta-Teil -> Regel fuer den Blender-Schritt
formen=[]   # Nahflaechen, die zier_netz.py baut

def _srgb(c):
 return c*12.92 if c<=.0031308 else 1.055*c**(1/2.4)-.055
def farbe(c,faces=None):
 r,g,bl=c if isinstance(c,tuple) else (c,c,c)
 s='('+','.join(f(round(_srgb(v),4)) for v in (r,g,bl))+')'
 return ' | vcolor(color='+s+(', faces='+faces if faces else '')+')'
def tup(*a):return '('+','.join(map(f,a))+')'
def pos(x,y,z):return ' | move'+tup(x,y,z)
def rot(x,y,z):return ' | rot'+tup(x,y,z)
def box(sx,sy,sz):return 'box'+tup(sx,sy,sz)
def ecken(p):return '['+','.join(tup(*v) for v in p)+']'
def prisma(p,w0,w1):
 """Vieleck in der Wandebene (u, z), Tiefe v von -w1 (aussen) bis -w0."""
 return 'extrude2d('+ecken(p)+','+f(w0)+','+f(w1)+')'+rot(90,0,0)
def raute(a,h):return [(-a,0),(0,-h),(a,0),(0,h)]

def anlegen(st,g,m,l,ausdruck,hilfen=(),regel=None):
 k='b%05d'%len(b.teile);b.teile[k]=[st,g,m,l]
 b.zeilen.append('\n'.join([*hilfen,k+' = '+ausdruck+' | flat() | unwrap(angle=45,margin=0.01)']))
 if regel:regeln[k]=regel
 return k

# ── Vorhandene Teile finden ───────────────────────────────────────────────
ZAHL=r'[-\d.]+'
def lesen():
 """Je einfacher Kasten: (Masse, Verschiebungen und Drehungen, Sculta-Zeile)."""
 d={}
 for z in b.zeilen:
  k,_,s=z.partition(' = ')
  m=re.match(r'box\(('+ZAHL+'),('+ZAHL+'),('+ZAHL+r')\)(.*?) \| flat\(\)',s)
  if not m:continue
  ops=[(o,tuple(map(float,v.split(',')))) for o,v in re.findall(r'\| (move|rot)\(([^)]*)\)',m[4])]
  d[k]=(tuple(map(float,m.groups()[:3])),ops,z)
 return d

def nahe(a,c,t=.0006):return all(abs(x-y)<t for x,y in zip(a,c))
def lage(ops):
 """Mitte und Drehungen (stab: Neigung, dann Richtung; feld: nur Wanddrehung)."""
 return [v for o,v in ops if o=='move'][-1],[v for o,v in ops if o=='rot']
def achse(masse,ops):
 """Ein stab: Anfang und Ende (Sculta-Welt) aus Laenge, Neigung und Richtung, unteres Ende zuerst."""
 mitte,dreh=lage(ops);el=-radians(dreh[0][1]);az=radians(dreh[1][2])
 d=(cos(el)*cos(az),cos(el)*sin(az),sin(el))
 p=[tuple(mitte[i]+s*d[i]*masse[0]/2 for i in range(3)) for s in (-1,1)]
 return sorted(p,key=lambda v:v[2])

def suchen(teile,g,m,bedingung):
 r=[]
 for k,(masse,ops,z) in teile.items():
  v=b.teile.get(k)
  if v and v[1]==g and v[2]==m and bedingung(masse,ops,v):r.append(k)
 return r

# ── Band ──────────────────────────────────────────────────────────────────
# Lage und Aufteilung; die Form baut zier_netz.py. Vorn je fuenf Motive neben der Ladeluke, hinten zwoelf, seitlich je neun.
WAND={'vorn':(0,-3.6,0),'hinten':(0,3.6,180),'west':(-4.85,0,-90),'ost':(4.85,0,90)}
ABSCHNITTE=[('vorn',-5.114,-.929,5),('vorn',.929,5.114,5),('hinten',-5.114,5.114,12),('west',-3.739,3.739,9),('ost',-3.739,3.739,9)]

def band():
 for name,ua,ub,n in ABSCHNITTE:
  formen.append({'art':'band','wand':WAND[name],'ua':ua,'ub':ub,'n':n,'a':'Raum_Lager','g':'Fachwerk'})

# ── Kerben ────────────────────────────────────────────────────────────────
def schnitt_keil(s0,s1,breite,tief,t,v_vorn):
 """Spindelfoermiger V-Schnitt entlang z von s0 bis s1 (quer x, Tiefe y); dieselbe Form baut zier_netz.py in die Strebe."""
 d=.008;wa=breite/2*(1+d/tief)
 def q(z,weite,tiefe):
  return '('+f(z)+',['+tup(-weite,v_vorn-d)+','+tup(weite,v_vorn-d)+','+tup(0,v_vorn+tiefe)+'])'
 spitze=lambda z:'('+f(z)+',['+tup(-.012,v_vorn-d)+','+tup(.012,v_vorn-d)+','+tup(0,v_vorn-.003)+'])'
 return 'loft(['+','.join((spitze(s0),q(s0+t,wa,tief),q(s1-t,wa,tief),spitze(s1)))+'])'

def clip(poly,achse_i,wert,groesser):
 """Sutherland-Hodgman gegen eine achsparallele Halbebene."""
 r=[]
 for i,p in enumerate(poly):
  q=poly[(i+1)%len(poly)]
  in_p=(p[achse_i]>=wert) if groesser else (p[achse_i]<=wert)
  in_q=(q[achse_i]>=wert) if groesser else (q[achse_i]<=wert)
  if in_p:r.append(p)
  if in_p!=in_q:
   t=(wert-p[achse_i])/(q[achse_i]-p[achse_i]);r.append((p[0]+(q[0]-p[0])*t,p[1]+(q[1]-p[1])*t))
 sauber=[]
 for p in r:
  if not sauber or hypot(p[0]-sauber[-1][0],p[1]-sauber[-1][1])>.002:sauber.append(p)
 if len(sauber)>1 and hypot(sauber[0][0]-sauber[-1][0],sauber[0][1]-sauber[-1][1])<=.002:sauber.pop()
 return sauber

def gegen_uhr(poly):
 flaeche=sum(poly[i][0]*poly[(i+1)%len(poly)][1]-poly[(i+1)%len(poly)][0]*poly[i][1] for i in range(len(poly)))
 return poly if flaeche>0 else poly[::-1]

def streifen(p1,p2,breite,vor=0.0,nach=0.0):
 """Rechteck (u, z) um die Achse p1..p2, an den Enden um vor/nach verlaengert."""
 du,dz=p2[0]-p1[0],p2[1]-p1[1];L=hypot(du,dz);du,dz=du/L,dz/L;nu,nz=-dz,du;w=breite/2
 a=(p1[0]-du*vor,p1[1]-dz*vor);c=(p2[0]+du*nach,p2[1]+dz*nach)
 return gegen_uhr([(a[0]-nu*w,a[1]-nz*w),(c[0]-nu*w,c[1]-nz*w),(c[0]+nu*w,c[1]+nz*w),(a[0]+nu*w,a[1]+nz*w)])

class Strebe:
 """Eine schraege Strebe in Wandkoordinaten (u, v, z); aussen ist -v. Wand: (x, y, Drehung um z)."""
 def __init__(s,wd,p1,p2,v_mitte,tiefe):
  s.wd=wd;s.vv=v_mitte-tiefe/2;s.vh=v_mitte+tiefe/2
  du,dz=p2[0]-p1[0],p2[1]-p1[1];s.phi=atan2(dz,du)
  s.cu,s.cz=(p1[0]+p2[0])/2,(p1[1]+p2[1])/2
 def ort(s):
  x,y,d=s.wd;return rot(0,0,d)+pos(x,y,0)
 def s_von_z(s,z):return (z-s.cz)/sin(s.phi)
 def keil(s,s0,s1,breite,tief,t=.16):
  return schnitt_keil(s0,s1,breite,tief,t,s.vv)+rot(0,90-degrees(s.phi),0)+pos(s.cu,0,s.cz)
 def form(s,umriss,z0,z1,breite,tief,z_raute,halb,a,g,l):
  """Nah: Strebe mit Kerbe und Raute (zier_netz.py); Flaeche Eiche, Schnittwangen und Raute Holz."""
  formen.append({'art':'strebe','wand':s.wd,'umriss':umriss,'vv':s.vv,'vh':s.vh,'mitte':[s.cu,s.cz],'phi':s.phi,
                 's0':s.s_von_z(z0),'s1':s.s_von_z(z1),'breite':breite,'tief':tief,'sm':s.s_von_z(z_raute),'halb':halb,'t':.16,
                 'a':a,'g':g,'l':l})

def schlicht_hell(strebe,umriss,st,g):
 """Fern: dieselbe verbreiterte Strebe ohne Schnitt, die Sichtflaeche hell."""
 s=('extrude2d('+ecken(umriss)+','+f(-strebe.vh)+','+f(-strebe.vv)+')'+farbe(MARKE_GRUND)+farbe(FERN_HELL,'top')+rot(90,0,0))
 anlegen(st,g,'Eiche',2,s+strebe.ort(),regel={'regel':'marke'})

def raute_frei(st,laeden,halb,hq,z0=4.995):
 """Hoehe der Raute: moeglichst in der Mitte, aber nicht hinter einem Fensterladen."""
 for dz in [0]+[v*i*.05 for i in range(1,13) for v in (-1,1)]:
  s=st.s_von_z(z0+dz);c,n=cos(st.phi),sin(st.phi)
  punkte=[(st.cu+a*c-q*n,st.cz+a*n+q*c) for a,q in ((s-halb,0),(s+halb,0),(s,hq),(s,-hq),(s,0))]
  if not any(a<u<bb and unten<z<oben for u,z in punkte for a,bb,unten,oben in laeden):return z0+dz
 return z0

def streben(teile):
 """Sieben Hauptstreben der Traufwaende (vorn vier, hinten drei): verbreitert, lange Kerbe mit Raute. Die Gegenstrebe im Kreuz
 bekommt nur nah den Ausschnitt unter der Kerbe, sonst stuende sie 5 mm im Schnitt."""
 breit,w_kerbe,tief=.26,.19,.015
 laeden={'vorn':[],'hinten':[]}                   # Ladenbretter je Wand als (u0, u1, z0, z1)
 for k,(masse,ops,_) in teile.items():
  if b.teile[k][1]=='Laeden' and b.teile[k][2]=='Gruen' and nahe(masse[:2],(.48,.06)) and abs(lage(ops)[0][1])>3.7:
   x,y,z=lage(ops)[0];u=x if y<0 else -x
   laeden['vorn' if y<0 else 'hinten'].append((u-.24,u+.24,z-masse[2]/2,z+masse[2]/2))
 assert len(laeden['vorn'])==4 and len(laeden['hinten'])==4,laeden
 for seite,d,ys,yc in (('vorn',0,-3.798,-3.788),('hinten',180,3.798,3.788)):
  wd=WAND[seite]
  haupt=suchen(teile,'Fachwerk','Eiche',lambda m,o,v:nahe(m[1:],(.085,.13)) and abs(lage(o)[0][1]-ys)<.001)
  kreuz=suchen(teile,'Fachwerk','Eiche',lambda m,o,v:nahe(m[1:],(.085,.13)) and abs(lage(o)[0][1]-yc)<.001)
  assert len(haupt)==(4 if seite=='vorn' else 3),(seite,len(haupt))
  for k in haupt:
   masse,ops,_=teile[k]
   p=achse(masse,ops);c=cos(radians(d))
   pu=[(v[0]*c,v[2]) for v in p]          # u = x (vorn) bzw. -x (hinten)
   lo,hi=min(pu[0][0],pu[1][0]),max(pu[0][0],pu[1][0])
   st=Strebe(wd,pu[0],pu[1],-.198,.085)
   umriss=streifen(pu[0],pu[1],breit,.3,.3)
   for i,wert,groesser in ((0,lo-.01,True),(0,hi+.01,False),(1,3.825,True),(1,5.87,False)):umriss=clip(umriss,i,wert,groesser)
   st.form(umriss,4.27,5.72,w_kerbe,tief,raute_frei(st,laeden[seite],.12,.076),.12,'Raum_Lager','Fachwerk',0)
   schlicht_hell(st,umriss,'Raum_Lager','Fachwerk')
   b.teile[k][1]='_weg'
   # Gegenstrebe desselben Gefachs (kreuzt die Achse in der Mitte): nah mit tieferem Ausschnitt.
   gegen=[j for j in kreuz if b.teile[j][1]!='_weg' and abs(lage(teile[j][1])[0][0]-lage(ops)[0][0])<.05]
   if not gegen:continue
   assert len(gegen)==1,gegen
   alt=teile[gegen[0]][2].split(' = ',1)[1].split(' | flat()')[0]
   tiefschnitt=st.keil(st.s_von_z(4.27),st.s_von_z(5.72),w_kerbe,.030)+st.ort()
   anlegen('Raum_Lager','Fachwerk','Eiche',0,alt+' | cut('+tiefschnitt+')')
   anlegen('Raum_Lager','Fachwerk','Eiche',2,alt)
   b.teile[gegen[0]][1]='_weg'

def giebel(teile):
 """Vier Giebelstreben und vier Ortgangbretter: verbreitert, Kerbe mit Raute."""
 gs=suchen(teile,'Giebel','Eiche',lambda m,o,v:nahe(m[1:],(.11,.146)))
 og=suchen(teile,'Ortgang','Eiche',lambda m,o,v:nahe(m[1:],(.16,.22)))
 assert len(gs)==4 and len(og)==4,(len(gs),len(og))
 for k in gs+og:
  masse,ops,_=teile[k];p=achse(masse,ops);e=1 if p[0][0]>0 else -1
  wd=(4.85*e,0,90*e)
  unten,oben=[(e*v[1],v[2]) for v in p]
  st_,g=b.teile[k][0],b.teile[k][1]
  if g=='Giebel':
   st=Strebe(wd,unten,oben,4.85-e*p[0][0],.11)
   umriss=streifen(unten,oben,.26)
   st.form(umriss,6.71,7.78,.19,.015,7.245,.11,st_,g,0)
  else:
   # Oberkante bleibt, verbreitert wird nach innen; am First stossen beide Bretter auf Gehrung.
   s=1 if unten[0]>0 else -1
   n=(s/sqrt(2),1/sqrt(2))                       # quer nach aussen oben
   v=.04
   u0,o0=(unten[0]-n[0]*v,unten[1]-n[1]*v),(oben[0]-n[0]*v,oben[1]-n[1]*v)
   st=Strebe(wd,u0,o0,4.85-e*p[0][0],.16)
   umriss=gegen_uhr(clip(streifen(u0,o0,.30,0,.3),0,0.0,s>0))
   st.form(umriss,6.20,9.30,.21,.015,7.75,.14,st_,g,0)
  schlicht_hell(st,umriss,st_,g)
  b.teile[k][1]='_weg'

def eckstaender(teile):
 """Acht Eckflaechen mit senkrechter Kerbe und Raute, nah und fern dieselbe Form. Vorn und hinten steht der Wandstaender am Ende
 (15,5 cm) 6 cm vor dem Eckstaender und verdeckt dessen Flaeche, deshalb sitzt die Kerbe dort auf dem Wandstaender."""
 ks=suchen(teile,'Fachwerk','Eiche',lambda m,o,v:nahe(m,(.236,.34,2.4)))
 ws=suchen(teile,'Fachwerk','Eiche',lambda m,o,v:nahe(m,(.155,.109,2.1)) and abs(abs(lage(o)[0][0])-4.912)<.001)
 assert len(ks)==4 and len(ws)==4,(len(ks),len(ws))
 for k in ks+ws:
  (bx,by,bz),(x,y,z)=teile[k][0],lage(teile[k][1])[0]
  formen.append({'art':'pfosten','x':x,'y':y,'z0':z-bz/2,'z1':z+bz/2,'breite_x':bx,'breite_y':by,'seite':'x' if k in ks else 'y',
                 'weite':.22 if k in ks else .105,'raute_quer':.10 if k in ks else .048,'kerbe':[4.34,5.46],'raute':4.90,
                 'a':b.teile[k][0],'g':'Fachwerk','l':1})
  b.teile[k][1]='_weg'

def bruestung(teile):
 """Die vier alten Bruestungsschwellen und die kleinen Streben unter den Fenstern weichen dem Band. Unter der Ladeluke bleibt eine
 schlichte Schwelle."""
 sw=suchen(teile,'Fachwerk','Eiche',lambda m,o,v:abs(m[1]-.134)<.001 and abs(m[2]-.194)<.001 and abs(lage(o)[0][2]-3.747)<.001)
 kl=suchen(teile,'Fachwerk','Eiche',lambda m,o,v:nahe(m[1:],(.085,.087)))
 assert len(sw)==4 and len(kl)==16,(len(sw),len(kl))
 for k in sw+kl:b.teile[k][1]='_weg'
 anlegen('Raum_Lager','Fachwerk','Eiche',1,box(1.857,.134,.194)+pos(0,-3.6-.181,3.747))

# ── Gauben ────────────────────────────────────────────────────────────────
def balken_hell(teile):
 """Die Schwelle unter dem Gaubengiebel wird zum hellen Stirnbrett (nur nah)."""
 ks=suchen(teile,'Gaube','Eiche',lambda m,o,v:nahe(m,(1.64,.05,.1)))
 assert len(ks)==2,len(ks)
 for k in ks:
  alt=teile[k][2].split(' = ',1)[1]
  i=b.zeilen.index(teile[k][2])
  b.zeilen[i]=k+' = '+alt.replace(' | flat()',farbe(HELL)+' | flat()')
  b.teile[k][2]='Honig';regeln[k]={'regel':'farbe'}

def gauben():
 for x0 in (3.0,-3.0):
  # Stirnbretter: 23 cm breit, Unterkante senkrecht zur Dachlinie abgeschnitten, 5 cm vor der Schieferkante.
  brett=[(x0-1.02,8.205),(x0-.857,8.042),(x0,8.90),(x0+.857,8.042),(x0+1.02,8.205),(x0,9.225)]
  k=f'ga{int(x0>0)}'
  # Farben vor der Drehung: „top“ ist, was beim Faerben nach oben zeigt, nach der Drehung die Stirn.
  knopf=('loft([(2.812,'+ecken(raute(.18,.23))+'),(2.85,'+ecken(raute(.135,.175))+')])'+farbe(DUNKEL)+farbe(HELL,'top')
         +rot(90,0,0)+pos(x0,0,9.37))
  haenger=box(.15,.059,.56)+pos(x0,-2.7855,9.08)+farbe(MITTEL)
  anlegen('Raum_Lager','Gaube','Honig',0,prisma(brett,2.755,2.80)+farbe(HELL)+' | add('+haenger+') | add('+knopf+')',regel={'regel':'farbe'})
  # Pfosten am Giebel mit dunkler Raute.
  pfosten=box(.15,.07,.679)+pos(x0,-2.586,8.5905)+farbe(MITTEL)
  dunkel=prisma(raute(.155,.185),2.619,2.636)+pos(x0,0,8.47)+farbe(DUNKEL)
  anlegen('Raum_Lager','Gaube','Honig',0,pfosten+' | add('+dunkel+')',regel={'regel':'farbe'})
  # Fern: dieselben Flaechen flach (nur die Vorderseiten bleiben).
  teile_=[f'_{k}a = '+prisma(brett,2.795,2.80)+farbe(HELL),
          f'_{k}b = '+prisma(raute(.16,.20),2.845,2.85)+pos(x0,0,9.37)+farbe(HELL),
          f'_{k}c = '+box(1.64,.006,.10)+pos(x0,-2.603,8.20)+farbe(HELL),
          f'_{k}d = '+box(.15,.006,.679)+pos(x0,-2.622,8.5905)+farbe(MITTEL),
          f'_{k}e = '+prisma(raute(.155,.185),2.63,2.636)+pos(x0,0,8.47)+farbe(DUNKEL)]
  anlegen('Raum_Lager','Gaube','Honig',2,f'union([_{k}a,_{k}b,_{k}c,_{k}d,_{k}e])',teile_,{'regel':'farbe','vorn':[0,-1,0]})

def zier():
 regeln.clear();formen.clear()
 teile=lesen()
 bruestung(teile)
 streben(teile)
 giebel(teile)
 eckstaender(teile)
 balken_hell(teile)
 band()
 gauben()
