"""Goldschmiede (Stufe 3): Dach der Stufe 2 mit zweiter Gaube, geöffnetem Flügeldach und zweitem Zug.
Die Funktionen aus schmied_s2/dach.py laufen unverändert; hier werden nur ihre Bauteile vor dem Anlegen
angepasst (zusätzliche Öffnung, ausgewechselter Sparren). Neue Teile kommen zuletzt, damit die Teilenummern
(Holzmaserung) der übrigen Teile wie in Stufe 2 bleiben.

Deckung Moselschiefer (Nutzer SM-1, 23.12.2026): Die Tonteile der Stufe 2 (Pfannen, Biber, Firstziegel) zählen nur ihre
Teilenummer weiter (Gruppe „_weg“, am Ende gestrichen); die Schieferdeckung entsteht ganz am Ende (schiefer())."""
import random,re
from bauteile import *
import bauteile as b
import masse as M
import masse_s3 as S
import dach as D

nachher=[]
G2=S.GAUBE2_X

def dach():
 teil0,stab0=D.teil,D.stab
 erste=quader(D.GX,(D.GY0+D.GY1)/2,7.5,D.GB,D.GY1-D.GY0,3)
 zweite=quader(G2,(D.GY0+D.GY1)/2,7.5,D.GB,D.GY1-D.GY0,3)
 zahl=[0,0,0]
 def teil(g,m,s,l=1):
  if g in ('Schalung','Dach','Pfannen') and erste in s:s=schnitt(s,zweite);zahl[0]+=1
  if g in ('Pfannen','Biber') or (g=='First' and m in ('Ton','Brand')):g='_weg'
  elif m=='Ton':m='Schiefer'
  teil0(g,m,s,l)
 def stab(g,m,p,r,B,t=None,l=1):
  if g=='Sparren' and p[0]==G2 and r[1]<0:
   # Der Sparren endet oben und unten am Wechsel (9,9 cm in der Waagerechten).
   zahl[1]+=1
   nachher.append((g,m,(G2,D.GY0-.112,9.651+D.GY0-.112),r,B,t,l))
   r=(G2,D.GY1+.112,9.651+D.GY1+.112)
  if g=='Sparren' and p[0]==D.GX:
   # Rechte Gaube: Stufe 2 teilt den Sparren schon, hier enden beide Stücke am Wechsel.
   if abs(r[1]-(D.GY1+.05))<1e-9:r=(D.GX,D.GY1+.112,9.651+D.GY1+.112);zahl[2]+=1
   elif abs(p[1]-(D.GY0-.05))<1e-9:p=(D.GX,D.GY0-.112,9.651+D.GY0-.112);zahl[2]+=1
  stab0(g,m,p,r,B,t,l)
 gaube0=D.gaube
 D.teil,D.stab,D.gaube=teil,stab,lambda:gaube(gaube0)
 try:D.dach()
 finally:D.teil,D.stab,D.gaube=teil0,stab0,gaube0
 # Schalung, einfache Dachhaut und 5 Pfannenreihen (nah).
 assert zahl[0]>=6 and zahl[1:]==[1,2],zahl

ORTGANG_TIEFER=.042
def fluegeldach():
 teil0=D.teil;ax,ay=S.SCHLOT2;zahl=[0]
 stab0=D.stab
 def stab(g,m,p,r,*a):
  # Ortgangbretter 4,2 cm tiefer: Oberkante 21,8 cm über der Schalungsunterkante, die Schieferdeckung läuft darüber.
  if g=='FOrtgang' and abs(p[0]-M.FIRST_X)<.01:p,r=[(v[0],v[1],v[2]-ORTGANG_TIEFER) for v in (p,r)]
  stab0(g,m,p,r,*a)
 def teil(g,m,s,l=1):
  if g in ('FSchalung','FDach','FPfannen'):
   bx,by=S.SCHALUNG2 if g=='FSchalung' else [v+.004 for v in S.EINFASSUNG2]
   xs=[float(v) for v in re.findall(r'\(([-\d.]+),[-\d.]+\)',s.split(']')[0])]
   if min(xs)<ax+bx/2 and max(xs)>ax-bx/2:s=schnitt(s,quader(ax,ay,4,bx,by,6));zahl[0]+=1
  if g in ('FPfannen','FFirst'):g='_weg'
  elif m=='Ton':m='Schiefer'
  teil0(g,m,s,l)
 D.teil=teil;D.stab=stab
 try:D.fluegeldach()
 finally:D.teil,D.stab=teil0,stab0
 assert zahl[0]>=6,zahl

def rohr(g,m,x,y,z0,z1,B,T,l=1):
 """Schachtstück aus einem Körper, lichter Zug durchgehend."""
 u,v=S.SCHLOT2_LICHT
 teil(g,m,schnitt(quader(x,y,(z0+z1)/2,B,T,z1-z0),quader(x,y,(z0+z1)/2,u,v,z1-z0+.2)),l)

def schlot2():
 """Zweiter Zug: Schaft und dreiteiliger Kopf wie der Hauptschlot, Steinkragen auf der Schalung, Wechsel."""
 b.st='Raum_Werk';g='Schlot2';x,y=S.SCHLOT2;B,T=S.SCHLOT2_AUSSEN;z0,z1=S.SCHLOT2_Z
 for unten,h,dx,m in ((z0,z1-.50-z0,0,'Ziegel'),(z1-.50,.13,.16,'Sand'),(z1-.37,.24,.03,'Ziegel'),(z1-.13,.13,.22,'Sand')):
  rohr(g,m,x,y,unten,unten+h,B+dx,T+dx)
 # Kragen: liegt auf der Schalung, 3 bis 9 cm über den Pfannen, schließt 1 mm vor dem Schaft.
 k=M.DACH_K;zf=M.FIRST_Z;xf=M.FIRST_X;ex,ey=S.EINFASSUNG2
 def z(u,h):return zf-k*(u-xf)+h
 xa,xb=x-ex/2,x+ex/2
 P=poly([(xa,z(xa,.18)),(xb,z(xb,.18)),(xb,z(xb,.30)),(xa,z(xa,.30))],-y-ey/2,-y+ey/2)+rot(90,0,0)
 teil(g,'Sand',schnitt(P,quader(x,y,4,B+.002,T+.002,6)))
 # Wechsel im Flügeldach zwischen Sparren y=1,35 und Rückwand, außerhalb der Schalungsöffnung.
 b.st='Stufe3'
 ya,yb=1.41,M.FY1-M.WAND-.001
 for e in (-1,1):
  u=x+e*(S.SCHALUNG2[0]/2+.0875)
  teil('FSparren','Honig',quader(0,0,0,.12,yb-ya,.14)+rot(0,degrees(atan(k)),0)+pos(u,(ya+yb)/2,zf-k*(u-xf)-.09),0)

def gaube(bauen):
 """Gaube der Stufe 2. Nur die Sprosse ist getrennt: sie endet am Rahmen und ist um die Scheibe ausgeschnitten."""
 q0=D.q;n=[0]
 def q(g,m,x,y,z,B,T,H,l=1):
  if g=='Gaube' and m=='Honig' and B==.045:
   n[0]+=1
   return teil(g,m,schnitt(quader(x,y,z,B,T,H-.02),quader(x,y,z,.2,.02,H+.1)),l)
  q0(g,m,x,y,z,B,T,H,l)
 D.q=q
 try:bauen()
 finally:D.q=q0
 assert n[0]==1

def gaube_alt():
 """Die acht Pfannenreihen einer Gaube aus Stufe 2: nur die Teilenummern, sie werden am Ende gestrichen."""
 for _ in range(8):teil('_weg','Ton',quader(0,0,0,.1,.1,.1),0)

def gaube_schiefer(x0):
 """Je Seite acht Schieferreihen auf der Dachplatte, an der Hauptdachhaut geschnitten, und die dunkle Kehlrinne."""
 b.st='Raum_Lager';dz=D.GB/2+.15;oben=D.ZE+dz;n=8;w=dz/n
 haupt=quader(0,0,0,12,12,12)+rot(45,0,0)+pos(x0,-2+6/sqrt(2),10.045-2-6/sqrt(2))
 loch=quader(x0,(D.GY0+D.GY1)/2,7.5,D.GB,D.GY1-D.GY0,3)
 for s in (-1,1):
  for j in range(n):
   a,t=j*w,(j+1)*w
   kontur=[(x0+s*a,oben-a),(x0+s*t,oben-t),(x0+s*t,oben-t+.012),(x0+s*a,oben-a+.003)]
   if s<0:kontur=kontur[::-1]
   teil('Gaube','Schiefer',schnitt(poly(kontur,.2,-D.GY0+.204)+rot(90,0,0),schnitt(haupt,loch)),0)
  # Kehle: Schnittlinie von Gaubendach und Hauptdach, schmales dunkles Band knapp darüber.
  p,r=[(x0+s*u,oben-u+.016-10.045,oben-u+.016) for u in (.03,dz-.01)]
  stab('Kehle','Schiefer',p,r,.09,.012,0)

def gauben2():
 """Zweite Gaube bei x=-3,00, Rest des Sparrens und zwei Wechsel."""
 alt=D.GX;D.GX=G2;teil0=D.teil
 D.teil=lambda g,m,s,l=1:teil0(g,'Schiefer' if g=='Gaube' and m=='Ton' else m,s,l)
 try:
  b.st='Raum_Lager';gaube(D.gaube);gaube_alt()
 finally:D.GX,D.teil=alt,teil0
 b.st='Raum_Lager'
 for g,m,p,r,B,t,l in nachher:stab(g,m,p,r,B,t,l)
 for y in (D.GY1+.061,D.GY0-.061):
  for x in (G2,D.GX):teil('Sparren','Honig',quader(0,0,0,1.858,.14,.186)+rot(45,0,0)+pos(x,y,9.651+y),0)

def hausdach(e,a,t,h,H,x0=-5.23,x1=5.23):
 """Schicht auf dem Hauptdach (45°): a..t waagerecht ab First, h/H Oberkante über der Schalungsebene."""
 kontur=[(a,9.8-a+h),(t,9.8-t+H),(t,9.8-t+.18),(a,9.8-a+.18)]
 return poly(kontur,x0,x1)+rot(90,0,0)+rot(0,0,90*e)

def schiefer():
 """Schieferdeckung von Haus und Flügel: flache Reihen mit 9 mm Absatz, Traufplatten, Firstbänder, Anschlüsse."""
 R2=random.Random(1403)
 b.st='Raum_Lager'
 for e in (-1,1):
  for k in range(32):
   a,t=k/8,(k+1)/8
   P=hausdach(e,a,t,.236,.245)
   if e>0 and t>2.27 and a<3.21:P=schnitt(P,quader(-.4,2.74,7,1.02,.92,3))
   if e<0 and t>-D.GY1 and a<-D.GY0:
    for x in (D.GX,G2):P=schnitt(P,quader(x,(D.GY0+D.GY1)/2,7.5,D.GB,D.GY1-D.GY0,3))
   teil('Pfannen','Schiefer',P,0)
  # Traufe: einzelne Plattenenden, Unterkante um 5 mm gebrochen, manche Ecke schräg.
  n=40;w=10.46/n
  for j in range(n):
   d=R2.uniform(-.005,.005)
   u0,u1=-w/2+.006,w/2-.006
   ring=[(u0,d-.055),(u1,d-.055+R2.uniform(-.006,.006)),(u1,.09),(u0,.09)]
   if j%4==1:ring[1:2]=[(u1-.07,ring[1][1]),(u1,d-.015)]
   teil('Biber','Schiefer',poly(ring,0,.012)+rot(45,0,0)+pos(-5.23+(j+.5)*w,-3.985,9.8-3.985+.247)+rot(0,0,180 if e>0 else 0),0)
  # First: zwei Schieferbänder, das vordere greift 3 cm über das hintere. Nah und fern gleich.
  for l in (0,2):
   if e<0:
    teil('First','Schiefer',poly([(0,10.076),(.17,9.906),(.17,9.876),(0,10.046)],-5.25,5.25)+rot(90,0,0)+rot(0,0,90*e),l)
   else:
    teil('First','Schiefer',poly([(0,10.046),(.17,9.876),(.17,9.906),(0,10.088),(-.03,10.058),(-.03,10.046),(0,10.076)],-5.25,5.25)+rot(90,0,0)+rot(0,0,90*e),l)
 # Obere Platte über dem Anschluss des Hauptschlots (Hausrückseite).
 P=poly([(a,9.8-a+h) for a,h in ((.70,.247),(1.87,.247),(1.87,.262),(.70,.262))],-.66,.66)+rot(90,0,0)+rot(0,0,90)+pos(-2.95,0,0)
 teil('Pfannen','Schiefer',schnitt(P,quader(-2.95,1.29,8.5,1.024,.924,4)),0)
 # Flügel.
 b.st='Stufe3'
 k=M.DACH_K;zf=M.FIRST_Z;xf=M.FIRST_X
 ya,yb=M.FY0-M.UEBER_G-.18,M.FY1+M.UEBER_G+.18
 ax,ay=S.SCHLOT2;bx,by=[v+.004 for v in S.EINFASSUNG2]
 def flach(s,punkte,y0,y1):
  """punkte: (waagerechter Abstand vom First, Höhe über der Schalungsunterkante)."""
  kontur=[(xf+s*a,zf-k*a+h) for a,h in punkte]
  if s<0:kontur=kontur[::-1]
  return poly(kontur,-y1,-y0)+rot(90,0,0)
 for s,ende,n in ((-1,xf-M.FX0,17),(1,M.FX1+M.UEBER_O-xf,19)):
  for j in range(n):
   a,t=j*ende/n,(j+1)*ende/n
   P=flach(s,((a,.236),(t,.245),(t,.18),(a,.18)),ya,yb)
   if s>0 and xf+a<ax+bx/2 and xf+t>ax-bx/2:P=schnitt(P,quader(ax,ay,4,bx,by,6))
   # Über den Ortgangbrettern bleibt nur eine dünne Schicht (ab 22,15 cm), 2 cm Überstand nach außen.
   for y0,y1 in ((ya-.10,ya+.18),(yb-.18,yb+.10)):
    P=schnitt(P,flach(s,((a-.02,-.2),(t+.02,-.2),(t+.02,.2215),(a-.02,.2215)),y0,y1))
   teil('FPfannen','Schiefer',P,0)
  for l in (0,2):
   if s<0:teil('FFirst','Schiefer',flach(s,((0,.276),(.16,.276),(.16,.246),(0,.246)),ya-.02,yb+.02),l)
   else:teil('FFirst','Schiefer',flach(s,((0,.246),(.16,.246),(.16,.276),(0,.288),(-.03,.258),(-.03,.246),(0,.276)),ya-.02,yb+.02),l)
 # Traufplatten Ost.
 ende=M.FX1+M.UEBER_O-xf;n=26;w=(yb-ya)/n
 winkel=degrees(atan(k))
 for j in range(n):
  d=R2.uniform(-.005,.005);u0,u1=-w/2+.006,w/2-.006
  ring=[(u0,d-.05),(u1,d-.05+R2.uniform(-.006,.006)),(u1,.09),(u0,.09)]
  if j%4==2:ring[1:2]=[(u1-.07,ring[1][1]),(u1,d-.012)]
  a=ende-.015
  teil('FPfannen','Schiefer',poly(ring,0,.012)+rot(winkel,0,0)+rot(0,0,90)+pos(xf+a,ya+(j+.5)*w,zf-k*a+.247),0)
 # Hochgezogener Anschluss an der Hauswand.
 z=zf-k*(xf-M.FX0)+.245
 teil('FPfannen','Schiefer',quader(M.FX0+.012,(ya+yb)/2,z+.04,.024,yb-ya-.04,.20),0)
 # Obere Platte über dem Steinkragen von Schlot2.
 a0=S.SCHLOT2[0]-S.EINFASSUNG2[0]/2-xf
 teil('FPfannen','Schiefer',flach(1,((a0-.11,.247),(a0-.002,.303),(a0+.07,.303),(a0+.07,.315),(a0-.002,.315),(a0-.11,.259)),ay-S.EINFASSUNG2[1]/2,ay+S.EINFASSUNG2[1]/2),0)

def streichen():
 """Die Teile der Gruppe „_weg“ aus Teileliste und Sculta-Zeilen nehmen."""
 weg={k for k,v in b.teile.items() if v[1]=='_weg'}
 b.zeilen[:]=[z for z in b.zeilen if z.split(' = ',1)[0] not in weg]
 for k in weg:del b.teile[k]

def zuletzt():
 """Nach den S2-Teilen: die Nummern der S2-Gaubenpfannen, dann alles Neue, am Ende der Schiefer. Der Flügel heißt ab hier Stufe3."""
 gaube_alt()
 n=len(b.teile)
 for v in b.teile.values():
  if v[0]=='Stufe2':v[0]='Stufe3'
 gauben2();schlot2()
 import innen_s3
 innen_s3.innen()
 gaube_schiefer(D.GX);gaube_schiefer(G2);schiefer()
 return n
