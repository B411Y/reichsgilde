"""Goldschmiede (Stufe 3): Dach der Stufe 2 mit zweiter Gaube, geöffnetem Flügeldach und zweitem Zug.
Die Funktionen aus schmied_s2/dach.py laufen unverändert; hier werden nur ihre Bauteile vor dem Anlegen
angepasst (zusätzliche Öffnung, ausgewechselter Sparren). Neue Teile kommen zuletzt, damit die Teilenummern
(Holzmaserung) der übrigen Teile wie in Stufe 2 bleiben."""
import re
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

def fluegeldach():
 teil0=D.teil;ax,ay=S.SCHLOT2;zahl=[0]
 def teil(g,m,s,l=1):
  if g in ('FSchalung','FDach','FPfannen'):
   bx,by=S.SCHALUNG2 if g=='FSchalung' else [v+.004 for v in S.EINFASSUNG2]
   xs=[float(v) for v in re.findall(r'\(([-\d.]+),[-\d.]+\)',s.split(']')[0])]
   if min(xs)<ax+bx/2 and max(xs)>ax-bx/2:s=schnitt(s,quader(ax,ay,4,bx,by,6));zahl[0]+=1
  teil0(g,m,s,l)
 D.teil=teil
 try:D.fluegeldach()
 finally:D.teil=teil0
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

def gaube_pfannen():
 """Pfannenreihen der Gaube wie in Stufe 2, aber auf die Dachplatte gelegt statt 1 cm eingebunden und vorn 4 mm
 vor der Platte: keine Durchdringung, keine deckungsgleichen Flächen."""
 b.st='Raum_Lager';x0=D.GX;dz=D.GB/2+.15;oben=D.ZE+dz;n=4;w=dz/n
 haupt=quader(0,0,0,12,12,12)+rot(45,0,0)+pos(x0,-2+6/sqrt(2),10.075-2-6/sqrt(2))
 loch=quader(x0,(D.GY0+D.GY1)/2,7.5,D.GB,D.GY1-D.GY0,3)
 for s in (-1,1):
  for j in range(n):
   a,t=j*w,(j+1)*w
   kontur=[(x0+s*a,oben-a),(x0+s*t,oben-t),(x0+s*t,oben-t+.05)]
   if s<0:kontur=kontur[::-1]
   teil('Gaube','Ton',schnitt(poly(kontur,.2,-D.GY0+.204)+rot(90,0,0),schnitt(haupt,loch)),0)

def gauben2():
 """Zweite Gaube  bei x=-3,00, Rest des Sparrens und zwei Wechsel."""
 alt=D.GX;D.GX=G2
 try:
  b.st='Raum_Lager';gaube(D.gaube);gaube_pfannen()
 finally:D.GX=alt
 b.st='Raum_Lager'
 for g,m,p,r,B,t,l in nachher:stab(g,m,p,r,B,t,l)
 for y in (D.GY1+.061,D.GY0-.061):
  for x in (G2,D.GX):teil('Sparren','Honig',quader(0,0,0,1.858,.14,.186)+rot(45,0,0)+pos(x,y,9.651+y),0)

def zuletzt():
 """Nach den S2-Teilen: S2-Gaubenpfannen, dann alles Neue. Der Flügel heißt ab hier Stufe3."""
 gaube_pfannen()
 n=len(b.teile)
 for v in b.teile.values():
  if v[0]=='Stufe2':v[0]='Stufe3'
 gauben2();schlot2()
 import innen_s3
 innen_s3.innen()
 return n
