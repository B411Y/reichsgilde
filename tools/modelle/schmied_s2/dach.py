"""Schmiede (Stufe 2): Hauptdach nach Stufe 1 (einbau/bau_8.py:dach) mit Gaube über dem rechten Fassadenfeld
(Wahl A) und Satteldach des Ostflügels mit Giebel zur Straße. Nah: Pfannenreihen und Firstziegel, fern: einfache Dachhaut."""
from bauteile import *
import bauteile as b
import masse as M

GX,GB=M.GAUBE
GY0,GY1=M.GAUBE_Y
ZE=M.GAUBE_TRAUFE

def dach():
 b.st='Raum_Lager'
 for e in [-1,1]:
  P=poly([(-3.75,0),(3.75,0),(0,3.75)],-.15,.15)+rot(90,0,0)+rot(0,0,90)+pos(e*4.85,0,6.05)
  teil('Giebel','Kalk',schnitt(P,quader(e*4.85,0,7.27,.8,1.04,1.26)))
  q('Giebel','Fenster',e*4.85,0,7.27,.022,1.04,1.26)
  q('Giebel','Honig',e*4.85,0,7.27,.18,.068,1.26)
  q('Giebel','Honig',e*4.85,0,7.36,.174,1.04,.074)
  for z,wid in [(6.12,7.48),(6.58,5.95),(7.98,3.27)]:q('Giebel','Eiche',e*5.028,0,z,.128,wid,.149)
  for v in [-1,1]:
   q('Giebel','Eiche',e*5.02,v*.59,7.51,.125,.15,2.88)
   stab('Giebel','Eiche',(e*5.02,v*2.39,6.18),(e*5.02,v*.67,7.89),.11,.146)
   stab('Ortgang','Eiche',(e*5.13,0,9.78),(e*5.13,v*4,5.78),.16,.22)
  def dachteil(a,t,h,H,g,m,l=1):
   kontur=[(a,9.8-a+h),(t,9.8-t+H),(t,9.8-t+.18),(a,9.8-a+.18)]
   if g=='Schalung':kontur=[(a,9.8-a),(t,9.8-t),(t,9.8-t+.18),(a,9.8-a+.18)]
   P=poly(kontur,-5.17,5.17)+rot(90,0,0)+rot(0,0,90*e)
   if e>0 and t>2.27 and a<3.21:P=schnitt(P,quader(-.4,2.74,7,1.02,.92,3))
   # Öffnung der Gaube in Schalung, Dachhaut und Pfannen der vorderen Fläche.
   if e<0 and t>-GY1 and a<-GY0:P=schnitt(P,quader(GX,(GY0+GY1)/2,7.5,GB,GY1-GY0,3))
   teil(g,m,P,l)
  dachteil(0,4,0,0,'Schalung','Dielen')
  dachteil(0,4,.238,.238,'Dach','Ton',2)
  for k in range(16):dachteil(k/4,(k+1)/4,.214,.274,'Pfannen','Ton',0)
  q('Dach','Eiche',0,3.95*e,5.845,10.36,.13,.224)
  # Profil aus neubau/fuellhaeuser.py, traufziegel, auf Sculta-Extrusion übertragen.
  n=round(10.34/.215)
  for j in range(n):
   tiefe=R.uniform(.048,.059);dicke=R.uniform(.023,.030)
   ring=[((u-.5)*10.34/n,-v*tiefe*1.32) for u,v in [(.008,0),(.992,0),(.978,.64),(.84,1),(.16,1),(.022,.64)]]
   teil('Biber','Brand' if j%4 else 'Ton',poly(ring,-dicke,.0)+rot(42,0,0)+pos(-5.17+(j+.5)*10.34/n,-3.992,6.071)+rot(0,0,180 if e==1 else 0),0)
  for i in range(-4,5):
   t=2.25 if i==0 and e==1 else 3.53
   if e<0 and GX-GB/2<i<GX+GB/2:
    # Sparren unter der Gaube ausgewechselt: oberes und unteres Stück.
    stab('Sparren','Honig',(i,0,9.651),(i,GY1+.05,9.651+GY1+.05),.14,.186,0)
    stab('Sparren','Honig',(i,GY0-.05,9.651+GY0-.05),(i,-t,9.651-t),.14,.186,0)
    continue
   stab('Sparren','Honig',(i,0,9.651),(i,t*e,9.651-t),.14,.186,0)
 for i in [-4,-2,0,2,4]:q('Decke_Lager','Honig',i,0,7.80,.178,3.43,.20,0)
 q('First','Eiche',0,0,9.57,10.29,.21,.23)
 for n in (1,24):
  for j in range(n):
   p=[(.215*cos(k*pi/6),.215*sin(k*pi/6)) for k in range(7)]
   teil('First','Brand' if j%3 else 'Ton',poly(p,0,10.39/n-.004)+rot(90,0,0)+rot(0,0,90)+pos(-5.195+j*10.39/n,0,9.905),2 if n==1 else 0)
 gaube()

def gaube():
 """Satteldachgaube, 1,60 m breit, Front bei y=-2,55. Die Dachfläche liegt bei z = 9,8 + y (vorn)."""
 g='Gaube'
 xa,xb=GX-GB/2,GX+GB/2
 front=GY0+.12
 # Wangen aus Kalk, Unterkante auf der Schalungsebene, Oberkante waagerecht unter dem Gaubendach.
 eben=10.075  # Oberkante der Pfannen: z = eben + y
 wange=[(front,9.8+front),(GY1,9.8+GY1),(front,ZE)]
 for x0 in (xa,xb-.12):
  teil(g,'Kalk',poly(wange,x0,x0+.12)+rot(90,0,0)+rot(0,0,90))
 # Front mit Fenster: Eckständer, Brüstung und Sturz aus Eiche, Kalkfeld.
 fb,fh,fz=.70,.50,7.88
 for x in (xa+.06,xb-.06):q(g,'Eiche',x,(GY0+front)/2,(9.8+GY0+ZE)/2,.12,.12,ZE-(9.8+GY0))
 feld=quader(GX,(GY0+front)/2,(9.8+GY0+ZE)/2,GB-.24,.12,ZE-(9.8+GY0))
 teil(g,'Kalk',schnitt(feld,quader(GX,(GY0+front)/2,fz,fb,.9,fh)))
 fenster.append([GX,(GY0+front)/2,fz,0,fb,fh,.12])
 y=(GY0+front)/2
 for e in (-1,1):
  q(g,'Honig',GX+e*(fb/2-.03),y,fz,.06,.13,fh)
  q(g,'Honig',GX,y,fz+e*(fh/2-.03),fb-.12,.13,.06)
 q(g,'Fenster',GX,y,fz,fb-.12,.02,fh-.12)
 q(g,'Honig',GX,y,fz,.045,.07,fh-.1)
 q(g,'Eiche',GX,GY0-.025,ZE-.05,GB+.04,.05,.10,0)
 # Dach der Gaube: Prisma mit 45°. Über der Öffnung reicht es bis auf die Wangen, daneben nur bis auf die Hauptdachhaut.
 dz=(GB/2+.15)
 # Zwei Dachplatten (0,14 m lotrecht) mit 20 cm Überstand vorn, darunter ein Kalkgiebel auf der Front.
 platten=[poly([(xa-.01,ZE),(GX,ZE+dz-.14),(GX,ZE+dz),(xa-.15,ZE)],.2,-GY0+.20)+rot(90,0,0),
          poly([(xb+.01,ZE),(GX,ZE+dz-.14),(GX,ZE+dz),(xb+.15,ZE)],.2,-GY0+.20)+rot(90,0,0)]
 teil(g,'Kalk',poly([(xa-.01,ZE),(xb+.01,ZE),(GX,ZE+dz-.14)],-GY0-.12,-GY0)+rot(90,0,0))
 haupt=quader(0,0,0,12,12,12)+rot(45,0,0)+pos(GX,-2+6/sqrt(2),eben-2-6/sqrt(2))
 loch=quader(GX,(GY0+GY1)/2,7.5,GB,GY1-GY0,3)
 for P in platten:teil(g,'Ton',schnitt(P,schnitt(haupt,loch)))

def gaube_pfannen():
 """Pfannenreihen auf dem Gaubendach (nur nah), wie die Reihen des Hauptdachs: je Seite 4 Reihen, die untere
 Kante jeder Reihe 5 cm über der Platte. Gleicher Schnitt wie die Platten (Hauptdachhaut, Öffnung).
 Wird nach der Einrichtung gebaut, damit die Teilenummern (Holzmaserung) der übrigen Teile gleich bleiben."""
 b.st='Raum_Lager';g='Gaube'
 dz=GB/2+.15;oben=ZE+dz;n=4;w=dz/n
 haupt=quader(0,0,0,12,12,12)+rot(45,0,0)+pos(GX,-2+6/sqrt(2),10.075-2-6/sqrt(2))
 loch=quader(GX,(GY0+GY1)/2,7.5,GB,GY1-GY0,3)
 for s in (-1,1):
  for j in range(n):
   a,t=j*w,(j+1)*w
   # Oberseite der Platte bei z = oben - a; Reihe 1 cm eingebunden, Unterkante 0 bis 5 cm darüber.
   kontur=[(GX+s*a,oben-a-.01),(GX+s*t,oben-t-.01),(GX+s*t,oben-t+.05),(GX+s*a,oben-a+.0)]
   if s<0:kontur=kontur[::-1]
   teil(g,'Ton',schnitt(poly(kontur,.2,-GY0+.20)+rot(90,0,0),schnitt(haupt,loch)),0)

def fluegeldach():
 """Satteldach des Ostflügels, First entlang y bei x=7,35."""
 b.st='Stufe2'
 k=M.DACH_K;zf=M.FIRST_Z;xf=M.FIRST_X
 ya,yb=M.FY0-M.UEBER_G,M.FY1+M.UEBER_G
 L=yb-ya
 for s,ende in ((-1,xf-M.FX0),(1,M.FX1+M.UEBER_O-xf)):
  def schicht(a,t,h,H,g,m,l=1,unten=0):
   kontur=[(xf+s*a,zf-k*a+unten),(xf+s*t,zf-k*t+unten),(xf+s*t,zf-k*t+H),(xf+s*a,zf-k*a+h)]
   if s<0:kontur=kontur[::-1]
   teil(g,m,poly(kontur,-yb,-ya)+rot(90,0,0),l)
  schicht(0,ende,.18,.18,'FSchalung','Dielen')
  schicht(0,ende,.238,.238,'FDach','Ton',2,.18)
  n=max(1,round(ende/.25))
  for j in range(n):schicht(j*ende/n,(j+1)*ende/n,.214,.274,'FPfannen','Ton',0,.18)
  # Ortgangbretter außen vor der Dachkante.
  for yy in (ya-.08,yb+.08):
   o=ende-(.10 if s<0 else 0)
   stab('FOrtgang','Eiche',(xf,yy,zf+.12),(xf+s*o,yy,zf-k*o+.12),.16,.24)
  # Sparren auf Pfetten, Stummel unter dem Traufüberstand.
  for yy in M.sparren_fluegel():
   z=lambda a:zf-k*a-.09
   if s<0:stab('FSparren','Honig',(xf-.10,yy,z(.10)),(M.FX0+.17,yy,z(xf-M.FX0-.17)),.12,.14,0)
   else:
    stab('FSparren','Honig',(xf+.10,yy,z(.10)),(M.FX1-.29,yy,z(M.FX1-.29-xf)),.12,.14,0)
    if M.FY0<yy<M.FY1:stab('FSparren','Honig',(M.FX1+.02,yy,z(M.FX1+.02-xf)),(M.FX1+M.UEBER_O-.02,yy,z(ende-.02)),.12,.14,0)
 # Traufbrett Ost und Firstziegel (fern ein Stück, nah 16 Stücke).
 xe=M.FX1+M.UEBER_O
 stab('FOrtgang','Eiche',(xe+.03,ya-.16,zf-k*(xe-xf)+.10),(xe+.03,yb+.16,zf-k*(xe-xf)+.10),.06,.20)
 for n in (1,16):
  for j in range(n):
   p=[(.19*cos(i*pi/6),.19*sin(i*pi/6)) for i in range(7)]
   teil('FFirst','Brand' if j%3 else 'Ton',poly(p,0,(L+.04)/n-.004)+rot(90,0,0)+pos(xf,yb+.02-j*(L+.04)/n,zf+.27-.13),2 if n==1 else 0)
