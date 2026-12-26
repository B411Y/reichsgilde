"""Goldschmiede (Stufe 3): zweite Esse mit Rauchfang und Feinbank (Paket 03), drei Kaufgruppen (Paket 04).
Aufbau der Esse nach einbau/bau_8.py:esse (Stufe 1), auf die kleinere Fläche hinten im Flügel übertragen.
Lose Requisiten (Bücher, Waage, Ware) gehören laut Plan nicht dazu."""
from bauteile import *
import bauteile as b
import masse_s3 as S
BODEN=.014                      # Oberkante Pflaster

def kasten(g,m,x0,x1,y0,y1,z0,z1,l=0):q(g,m,(x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,l)

def esse2():
 """Feld Spiel X 5,35..6,75 / Z -1,20..0,40. Die linke Wange aus Bruchstein schirmt die Feinbank ab."""
 b.st='Raum_Werk';x0,x1,y0,y1=7.90,9.30,1.05,2.65
 kasten('Esse','Stein',x0+.04,x1-.04,y0+.04,y1,BODEN,.71)
 kasten('Esse','Sand',x0,x1,y0,y1,.71,.829)
 gx,gy,gb,gt=S.GLUT2
 kasten('Esse','Russ',8.05,9.10,1.45,2.30,.829,.850)
 q('Glutbett','Glut',gx,gy,.863,gb,gt,.026,0)
 for i in range(6):
  for j in range(4):
   # Kohlen wie Stufe 1, lassen die Glut durchscheinen.
   teil('Esse','Russ',quader(0,0,0,R.uniform(.089,.146),R.uniform(.085,.14),.069)+rot(R.uniform(-15,15),R.uniform(-22,22),R.uniform(0,60))+pos(gx+(i-2.5)*.139+R.uniform(-.015,.015),gy+(j-1.5)*.14+R.uniform(-.015,.015),R.uniform(.869,.9)),0)
 kasten('Esse','Stein',x0,x0+.14,y0,y1,.829,1.83)
 kasten('Esse','Ziegel',x1-.14,x1,1.25,y1,.829,1.83)
 kasten('Esse','Ziegel',x0+.14,x1-.14,2.47,y1,.829,1.90)
 for x in (x0,x1-.14):kasten('Esse','Eisen',x,x+.14,1.25,y1,1.83,1.90)
 kasten('Esse','Eisen',x0+.14,x1-.14,1.25,1.35,1.83,1.90)
 # Rauchfang aus vier Wandungen, oben genau auf den Schaft (außen 1,02 x 0,92).
 zu=1.90;zo=S.SCHLOT2_Z[0];sx,sy=S.SCHLOT2;B1,T1=S.SCHLOT2_AUSSEN
 def ring(x,y,B,T):return '['+','.join(tup(x+u*B/2,y+v*T/2) for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)])+']'
 def seite(oben,i):
  x,y,B,T=(sx,sy,B1,T1) if oben else (8.60,1.95,1.40,1.40)
  if i<2:return ring(x,y+(1-2*i)*(T-.14)/2,B,.14)
  return ring(x+(5-2*i)*(B-.14)/2,y,.14,T-.28)
 for i in range(4):teil('Rauchfang','Kalk','loft([('+f(zu)+','+seite(False,i)+'),('+f(zo)+','+seite(True,i)+')])',0)

def feinbank():
 """Platte Spiel Y 1,07, Hocker 0,47 hoch. Alles in der Nahgruppe (l=0)."""
 b.st='Raum_Werk';g='Feinbank';x0,x1,y0,y1,z=S.BANK
 kasten(g,'Dielen',x0,x1,y0+.015,y1,z-.06,z)
 kasten(g,'Messing',x0+.10,x1-.10,y0,y0+.015,z-.05,z-.005)       # Messingkante zum Arbeiter
 for x in (x0+.03,x1-.10):
  for y in (y0+.04,y1-.10):kasten(g,'Eiche',x,x+.07,y,y+.07,BODEN,z-.06)
  kasten(g,'Eiche',x+.01,x+.06,y0+.11,y1-.10,.20,.27)
 kasten(g,'Eiche',x0+.10,x1-.10,y1-.09,y1-.04,.20,.27)
 # Feilnagel vor dem Arbeiter, fest an der Platte.
 ax=S.ARBEITER4[0]
 teil(g,'Honig',poly([(y0-.09,z-.045),(y0,z-.045),(y0,z-.015),(y0-.09,z-.03)],-.04,.04)+rot(90,0,0)+rot(0,0,90)+pos(ax,0,0),0)
 kasten(g,'Eiche',x0+.10,x0+.14,y1-.16,y1-.02,z,z+.16)            # Fächer hinten auf der Platte
 kasten(g,'Eiche',x1-.14,x1-.10,y1-.16,y1-.02,z,z+.16)
 kasten(g,'Dielen',x0+.10,x1-.10,y1-.16,y1-.02,z+.16,z+.185)
 # Hocker
 ax,ay=S.ARBEITER4;h=.47
 teil(g,'Dielen',poly([(ax+.19*cos(k*pi/5),ay+.19*sin(k*pi/5)) for k in range(10)],h-.05+BODEN,h+BODEN),0)
 for k in range(3):
  w=2*pi*k/3+pi/2;x,y=ax+.11*cos(w),ay+.11*sin(w)
  kasten(g,'Eiche',x-.02,x+.02,y-.02,y+.02,BODEN,h-.05+BODEN)

def tretrad():
 """Kauf Schleifstein: Tretrad östlich am Schleifbock. Eine Kuppelstange treibt den Stein der Stufe 2 mit an."""
 b.st='Raum_Werk';g='Einrichtung_Schleifstein';x,y,z,r=S.TRETRAD;n=18
 def kreis(d,m=n,w0=pi/n):return [(d*cos(w0+2*pi*i/m),d*sin(w0+2*pi*i/m)) for i in range(m)]
 def liegend(m,s,yy):teil(g,m,s+rot(90,0,0)+pos(x,yy,z))
 ra=r                                                    # Eckmaß, der Kranz bleibt im Feld
 for e in (-1,1):
  liegend('Honig',schnitt(poly(kreis(ra),-.02,.02),poly(kreis(ra-.09),-.03,.03)),y+e*.10)
  # Sechs Speichen, stumpf an Nabe und Kranz.
  for k in range(6):
   w=k*pi/3;ri,ro=.07,(ra-.09)*cos(pi/n)
   teil(g,'Eiche',quader((ri+ro)/2,0,0,ro-ri,.05,.03)+rot(0,0,degrees(w))+rot(90,0,0)+pos(x,y+e*.10,z))
 for k in range(12):
  w=2*pi*k/12
  teil(g,'Dielen',quader(ra-.055,0,0,.03,.12,.16)+rot(0,0,degrees(w))+rot(90,0,0)+pos(x,y,z))
 liegend('Eiche',poly(kreis(.07/cos(pi/6),6,pi/6),-.125,.125),y)
 for e in (-1,1):liegend('Eisen',poly(kreis(.022,8),-.0575,.0575),y+e*.1825)
 # Böcke, Achse liegt auf.
 for e in (-1,1):
  yy=y+e*.20
  for d in (-1,1):
   teil(g,'Eiche',poly([(d*.25-.035,BODEN-z),(d*.25+.035,BODEN-z),(d*.09+.035,-.092),(d*.09-.035,-.092)],-.035,.035)+rot(90,0,0)+pos(x,yy,z))
  q(g,'Eiche',x,yy,z-.057,.30,.07,.07)
 # Je eine Kurbel auf dem hinteren Achsende von Stein und Tretrad, dahinter die Kuppelstange.
 sx=S.RAD_S3['Stein'][0]+2.55
 for u in (sx,x):kasten(g,'Eisen',u-.02,u+.02,y+.24,y+.27,z-.24,z+.02,1)
 kasten(g,'Eisen',sx-.02,x+.02,y+.27,y+.29,z-.24,z-.20,1)

def theke():
 """Kauf Ladentheke: Kunden westlich (-x), Fächer nach hinten offen."""
 b.st='Raum_Werk';g='Einrichtung_Ladentheke';x0,x1,y0,y1=.0,.60,-2.50,-1.10;h=.95
 kasten(g,'Dielen',x0,x1,y0,y1,h-.05,h)
 xa=x0+.06;xb=x1-.04;ya,yb=y0+.04,y1-.04
 kasten(g,'Torholz',xa,xa+.03,ya+.03,yb-.03,.10,h-.05)
 for u,v in ((ya,ya+.03),(yb-.03,yb)):kasten(g,'Torholz',xa,xb,u,v,.10,h-.05)
 kasten(g,'Eiche',xa,xb,ya,yb,BODEN,.10)
 kasten(g,'Dielen',xa+.03,xb-.02,ya+.03,yb-.03,.50,.53)
 # Rahmen auf der Kundenseite, drei Felder.
 for z0,z1 in ((.10,.18),(h-.13,h-.05)):kasten(g,'Eiche',xa-.03,xa,ya,yb,z0,z1)
 s=(yb-ya-.08)/3
 for k in range(4):kasten(g,'Eiche',xa-.03,xa,ya+k*s,ya+k*s+.08,.18,h-.13)

def stube():
 """Kauf Lehrlingsstube im Lager: niedrige Bretterwand (1,40 m), Pritsche 0,75 x 1,90, Truhe. Zugang vorn 0,90 m."""
 b.st='Raum_Lager';g='Einrichtung_Lehrlingsstube';z=3.65;h=1.40
 x0,x1,y0,y1=S.STUBE[0]+2.55,S.STUBE[1]+2.55,1.45-S.STUBE[3],1.45-S.STUBE[2]
 p=.05;xz=x0+p+.90                                        # rechter Pfosten des Zugangs
 for x,y in ((x0,y0),(x0,y1-p),(xz,y0),(x1-p,y0),(x1-p,y1-p)):kasten(g,'Eiche',x,x+p,y,y+p,z,z+h+.04)
 def wand(xa,xb,ya,yb):
  laengs=xb-xa>yb-ya;L=(xb-xa) if laengs else (yb-ya);n=round(L/.24)
  for k in range(n):
   u,v=k*L/n+.003,(k+1)*L/n-.003
   if laengs:kasten(g,'Dielen',xa+u,xa+v,ya,yb,z,z+h-.05)
   else:kasten(g,'Dielen',xa,xb,ya+u,ya+v,z,z+h-.05)
  if laengs:kasten(g,'Honig',xa,xb,ya-.005,yb+.005,z+h-.05,z+h)
  else:kasten(g,'Honig',xa-.005,xb+.005,ya,yb,z+h-.05,z+h)
 wand(x0+.015,x0+.045,y0+p,y1-p)
 wand(xz+p,x1-p,y0+.015,y0+.045)
 wand(x0+p,x1-p,y1-.045,y1-.015)
 # Pritsche an der Ostwand
 a0,a1,b0,b1=x1-.75,x1,y0+p,y1-p;zp=z+.36
 for x in (a0,a1-.06):
  kasten(g,'Eiche',x,x+.06,b0,b1,zp-.12,zp)
  for y in (b0,b1-.06):kasten(g,'Eiche',x,x+.06,y,y+.06,z,zp-.12)
 kasten(g,'Dielen',a0,a1,b0,b1,zp,zp+.025)
 kasten(g,'Hanf',a0+.03,a1-.03,b0+.03,b1-.03,zp+.025,zp+.14)
 kasten(g,'Kalk',a0+.10,a1-.10,b1-.45,b1-.15,zp+.14,zp+.21)
 # Truhe hinten links
 kasten(g,'Torholz',x0+.12,x0+.72,y1-.50,y1-.08,z,z+.36)
 kasten(g,'Eiche',x0+.10,x0+.74,y1-.52,y1-.06,z+.36,z+.41)
 for x in (x0+.22,x0+.57):kasten(g,'Eisen',x,x+.05,y1-.51,y1-.50,z+.02,z+.36)

def innen():
 esse2();feinbank();tretrad();theke();stube()
