"""Schmiede (Stufe 2): Einrichtung und Bedienziele in Sculta. Werkraum (Halle und Flügel) und Lager.
Platz 3 ist der einfache Schleifbock vorn im Flügel (Rad Ø 0,76 m, Trog, Ablage); Gussformen liegen auf der Werkbank.
Gekaufte Einrichtung (Einrichtung_*) ist je eigener Knoten; das Spiel blendet sie nach Kauf ein. Gerüst und Leerstand als Netze."""
from bauteile import *
import bauteile as b
import masse as M

def kreis(r,n=16,cx=0,cy=0):
 return [(cx+r*cos(2*pi*i/n),cy+r*sin(2*pi*i/n)) for i in range(n)]

def zylinder(g,m,x,y,z0,z1,r,n=16,l=1):
 """Senkrechter Zylinder (Fass, Klotz)."""
 teil(g,m,poly(kreis(r,n),z0,z1)+pos(x,y,0),l)

def ring_z(g,m,x,y,z0,z1,r0,r1,n=16,l=0):
 teil(g,m,schnitt(poly(kreis(r1,n),z0,z1),poly(kreis(r0,n),z0-.01,z1+.01))+pos(x,y,0),l)

def schleifbock():
 """Rad mit Achse entlang y, Arbeiter westlich mit Blick +x, Ablage links neben ihm. Trog unter dem Rad."""
 g='Schleifbock';X,Y=M.RAD;r=M.RAD_D/2;zr=.72
 for sy in (-1,1):
  yy=Y+sy*.20
  for dx in (-.25,.25):stab(g,'Eiche',(X+dx,yy,0),(X+dx*.4,yy,zr-.10),.07,.07)
  stab(g,'Eiche',(X-.31,yy,.30),(X+.31,yy,.30),.06,.06)
  q(g,'Eiche',X,yy,zr-.105,.30,.07,.07)
 teil(g,'Sand',poly(kreis(r,20,X,zr),-.07,.07)+rot(90,0,0)+pos(0,Y,0))
 for y0,y1 in ((Y-.07,Y-.27),(Y+.07,Y+.24)):stab(g,'Eisen',(X,y0,zr),(X,y1,zr),.04)
 stab(g,'Eisen',(X,Y-.27,zr),(X,Y-.27,zr-.22),.03,l=0)
 stab(g,'Eiche',(X,Y-.30,zr-.22),(X-.38,Y-.15,.08),.03,l=0)
 q(g,'Eiche',X-.42,Y-.15,.05,.24,.20,.04)
 # Trog mit Wasser
 teil(g,'Eiche',schnitt(quader(X,Y,.14,.50,.26,.28),quader(X,Y,.25,.42,.18,.30)))
 q(g,'Russ',X,Y,.16,.42,.18,.12,0)
 # Ablage links vom Arbeiter (0,51 m), außerhalb des Radgestells; der Torweg vor dem Tretbrett bleibt frei.
 ax,ay=M.ABLAGE3
 q(g,'Eiche',ax,ay,.42,.30,.40,.04)
 for sx in (-1,1):q(g,'Eiche',ax+sx*.11,ay,.20,.05,.05,.40)

def amboss(x,y):
 g='Bedienung_Produktion_Amboss'
 zylinder(g,'Eiche',x,y,0,.50,.26,10)
 q(g,'Eisen',x,y,.55,.34,.22,.10)
 q(g,'Eisen',x,y,.65,.16,.12,.10)
 q(g,'Eisen',x+.02,y,.75,.50,.17,.10)
 teil(g,'Eisen',poly([(x+.27,.71),(x+.56,.775),(x+.27,.80)],-.06,.06)+rot(90,0,0)+pos(0,y,0))
 # Hammer und Zange auf dem Amboss
 q(g,'Eiche',x-.05,y+.02,.815,.32,.035,.03,0)
 q(g,'Eisen',x+.12,y+.02,.83,.06,.10,.06,0)

def werkbank():
 """Hauptwerkbank zwischen den rechten Frontfenstern, darauf Gussformen und Tiegel. Werkzeugwand darüber."""
 g='Bedienung_Produktion_Werkbank'
 x0,x1,y0,y1=1.25,2.35,-3.23,-2.63
 q(g,'Dielen',(x0+x1)/2,(y0+y1)/2,.82,x1-x0,y1-y0,.06)
 for x in (x0+.05,x1-.05):
  for y in (y0+.05,y1-.05):q(g,'Eiche',x,y,.395,.07,.07,.79)
 q(g,'Eiche',(x0+x1)/2,y1-.05,.20,x1-x0-.17,.05,.08)
 # Gussformen: zwei offene Kastenformen mit Aussparung, eine geschlossene zweiteilige Form, Tiegel.
 for i,(fx,fl) in enumerate(((1.45,.30),(1.80,.26))):
  teil(g,'Ziegel',schnitt(quader(fx,-2.92,.89,fl,.20,.08),quader(fx,-2.92,.93,fl-.08,.08,.06)),0 if i else 1)
 q(g,'Ziegel',2.12,-2.95,.885,.24,.18,.07)
 q(g,'Brand',2.12,-2.95,.955,.24,.18,.07)
 zylinder(g,'Russ',1.95,-2.72,.85,.97,.06,8,0)
 g='Bedienung_Einrichten_Werkzeugwand'
 q(g,'Dielen',1.80,-3.235,1.50,1.00,.03,.90)
 for i in range(2):
  zz=1.30+.25*i
  stab(g,'Eisen',(1.45+.12*i,-3.21,zz+.30),(1.45+.12*i,-3.21,zz),.025,.02)
 q(g,'Eiche',1.80,-3.205,1.88,.90,.03,.04,0)

def werkzeug():
 g='Einrichtung_Werkzeug1'
 for i in range(3):
  x=1.80+.13*i
  q(g,'Eiche',x,-3.205,1.42,.03,.03,.32)
  q(g,'Eisen',x,-3.20,1.60,.10,.04,.05)
 for i in range(2):stab(g,'Eisen',(2.20+.06*i,-3.205,1.80),(2.16+.08*i,-3.205,1.25),.02,.02)
 g='Einrichtung_Werkzeug2'
 # Meisterwerkzeug: Feilen und Meißel in einem Ständer am rechten Bankende, Messingkasten.
 q(g,'Eiche',2.22,-2.78,.885,.20,.14,.07)
 for i in range(4):stab(g,'Eisen',(2.16+.04*i,-2.78,.92),(2.16+.04*i,-2.80,1.12),.012,.012,0)
 q(g,'Messing',1.45,-2.72,.885,.18,.10,.07)

def blasebalg_klein():
 """Grundausstattung: Handblasebalg auf einem Bock rechts der Esse, Düse an der Essplatte."""
 g='Grundausstattung'
 q(g,'Eiche',1.40,1.95,.575,.70,.30,.05)
 for x in (1.12,1.68):q(g,'Eiche',x,1.95,.275,.06,.24,.55)
 teil(g,'Hanf',poly([(1.12,.60),(1.70,.60),(1.70,.86),(1.12,.68)],-2.07,-1.83)+rot(90,0,0))
 stab(g,'Eisen',(1.12,1.95,.64),(.885,1.95,.74),.035)

def einrichtung():
 # Großer Blasebalg an der Rückwand, Rohr zur Esse.
 g='Einrichtung_Blasebalg'
 teil(g,'Hanf',poly([(1.40,.40),(2.30,.40),(2.30,1.10),(1.40,.62)],-3.20,-2.74)+rot(90,0,0))
 q(g,'Eiche',1.85,2.97,.37,.96,.50,.06)
 for x in (1.42,2.28):q(g,'Eiche',x,2.97,.17,.08,.40,.34)
 stab(g,'Eiche',(2.30,2.97,1.12),(2.62,2.97,1.62),.05)
 stab(g,'Eisen',(1.40,2.97,.52),(.85,2.97,.62),.06)
 # Löschfass
 g='Einrichtung_Loeschfass'
 teil(g,'Torholz',schnitt(poly(kreis(.30,14),0,.80),poly(kreis(.26,14),.70,.90))+pos(3.30,2.85,0))
 zylinder(g,'Russ',3.30,2.85,.70,.72,.26,14,0)
 for z in (.10,.66):ring_z(g,'Eisen',3.30,2.85,z,z+.04,.30,.315,14)
 # Schürzen an der Ostwand (zwischen Durchgang und Rückwand)
 g='Einrichtung_Schuerzen'
 q(g,'Eisen',4.475,2.25,1.88,.05,1.30,.03)
 for i in range(3):q(g,'Hanf',4.485,1.80+.45*i,1.45,.02,.40,.80)
 # Eisentür an der Stelle der Holztür (Rückwand, x=-2,51), eigene Zarge.
 g='Einrichtung_Eisentuer';u=-2.51;B,h=1.16,2.24
 for e in (-1,1):
  q(g,'Honig',u+e*(B/2-.045),3.4,h/2,.09,.296,h)
  q(g,'Honig',u,3.4+e*.105,h-.042,B,.082,.084)
 q(g,'Honig',u,3.4,h-.044,B-.18,.20,.088)
 q(g,'Eisen',u,3.4,(h-.09)/2,B-.194,.102,h-.09)
 for e in (-1,1):
  for z in (.35,1.10,1.75):q(g,'Eisen',u,3.4+e*.068,z,B-.30,.034,.086,0)
 # Lager: zusätzliche niedrige Regale an der Rückwand unter den Fenstern.
 g='Einrichtung_Regale'
 regal(g,.40,3.40,3.00,3.38,3.65,4.25,2)

def regal(g,x0,x1,y0,y1,z0,z1,boeden):
 for x in (x0+.03,x1-.03):
  for y in (y0+.03,y1-.03):q(g,'Eiche',x,y,(z0+z1)/2,.05,.05,z1-z0)
 for k in range(boeden+1):
  zz=z0+.10+k*(z1-z0-.14)/boeden
  q(g,'Dielen',(x0+x1)/2,(y0+y1)/2,zz,x1-x0-.10,y1-y0-.02,.03)

def lager():
 g='Bedienung_Lager_Regal'
 for x in (-4.57,-4.35):
  for y in (-.82,.82):q(g,'Eiche',x,y,4.475,.05,.05,1.65)
 for k in range(4):q(g,'Dielen',-4.46,0,3.75+k*.48,.26,1.58,.03)
 g='Bedienung_Lager_Kisten'
 q(g,'Torholz',1.55,-3.10,3.89,.60,.50,.48)
 q(g,'Torholz',1.65,-3.12,4.315,.46,.40,.37)

def pult():
 g='Bedienung_Personal_Buch'
 x,y=-3.75,-2.75
 q(g,'Eiche',x,y,.50,.10,.10,1.00)
 q(g,'Eiche',x,y,.03,.50,.40,.06)
 teil(g,'Eiche',quader(0,0,0,.56,.42,.04)+rot(-18,0,0)+pos(x,y,1.05))
 teil(g,'Torholz',quader(0,0,0,.34,.24,.04)+rot(-18,0,0)+pos(x,y-.005,1.095))

def geruest():
 b.st='Geruest'
 g='Geruest';y0,y1=-4.90,-4.40
 for x in (5.00,6.75,8.50,10.25):
  for y in (y0,y1):q(g,'Eiche',x,y,1.55,.08,.08,3.70)
 for z in (1.20,2.40):
  q(g,'Honig',7.625,y0,z-.06,5.33,.06,.08)
  q(g,'Honig',7.625,y1,z-.06,5.33,.06,.08)
  q(g,'Dielen',7.625,(y0+y1)/2,z+.005,5.40,.42,.03)
 for x0,x1 in ((5.00,6.75),(6.75,8.50),(8.50,10.25)):stab(g,'Honig',(x0+.05,y0-.07,.30),(x1-.05,y0-.07,2.30),.05,.08)

def leerstand():
 b.st='Leerstand'
 g='Leerstand'
 def kreuz(x,y,z,w,h,d=0):
  for e in (-1,1):
   if d==0:stab(g,'Torholz',(x-w/2,y,z-e*h/2),(x+w/2,y,z+e*h/2),.03,.16)
   else:stab(g,'Torholz',(x,y-w/2,z-e*h/2),(x,y+w/2,z+e*h/2),.03,.16)
 for x in (-3.64,.62,2.98):kreuz(x,-3.585,1.79,1.10,1.10)
 kreuz(-1.55,-3.63,1.45,2.0,1.4)
 kreuz(M.NEBENTOR[0],M.FY0-.04,1.20,1.80,1.40)
 kreuz(M.FX1+.04,M.OSTFENSTER_Y,1.79,1.10,1.10,1)

def innen():
 b.st='Raum_Werk'
 schleifbock()
 amboss(-.40,.55)
 werkbank()
 werkzeug()
 blasebalg_klein()
 pult()
 einrichtung()
 b.st='Raum_Lager'
 lager()
 # Einrichtung_Regale steht im Lager
 geruest()
 leerstand()
