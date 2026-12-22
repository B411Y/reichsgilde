"""Schmiede (Stufe 2): Nasenschild (Ausleger A an der Straßenecke, Wappen mit Ringen) und Lastenaufzug über der Ladeluke,
Fahne am Westgiebel. Unverändert aus Stufe 1 (einbau/bau_8.py:hof), ohne die Remise."""
from bauteile import *
import bauteile as b
def fassade():
 b.st='Haus'
 # Die Angel liegt in der Achse der waagerechten Eisenstange.
 X,Y,Z=-4.62,-4.81,3.63
 g='Ausleger'
 q(g,'Eisen',X,-3.884,3.94,.152,.108,.97)
 for z in (3.53,3.88,4.32):
  q(g,'Messing',X,-3.953,z,.073,.043,.073)
 q(g,'Eisen',X,-4.647,Z,.068,1.646,.068)
 stab(g,'Eisen',(X,-3.93,4.245),(X,-5.24,Z),.048,.052)
 for y in (-4.03,-5.38):
  q(g,'Messing',X,y,Z,.092,.053,.092)
 def band(g,y,z,p,b,t,quer=False):
  # Aufgerolltes Flacheisen in der Seitenansicht oder ein quer stehendes Auge.
  l=[];r=[]
  for i,(u,v) in enumerate(p):
   a,c=p[max(i-1,0)];d,e=p[min(i+1,len(p)-1)]
   k=b*.5/hypot(e-c,d-a)
   l.append((u-(e-c)*k,v+(d-a)*k));r.append((u+(e-c)*k,v-(d-a)*k))
  teil(g,'Eisen',poly(l+r[::-1],-t/2,t/2)+rot(90,0,0)+rot(0,0,0 if quer else 90)+pos(X,y,z))
 def schnecke(y,z,r,anf,weg):
  p=[]
  for j in range(26):
   t=radians(anf+weg*j/25);v=r*(1-.79*j/25)
   p.append((v*cos(t),v*sin(t)))
  band(g,y,z,p,.034,.044)
 schnecke(-4.18,3.91,.256,-90,-415)
 schnecke(-4.62,3.79,.138,-90,403)
 schnecke(-5.375,3.79,.159,-90,-403)
 # Zwei geschlossene Ringe um die Angel. Untere Laschen sitzen auf dem Blech.
 for y in (Y-.32,Y+.32):
  for e in (-1,1):q(g,'Messing',X,y+e*.047,Z,.093,.027,.093)
  for e in (-1,1):
   p=[(e*.081*sin(j*pi/12),.112*cos(j*pi/12)) for j in range(13)]
   p[0]=(0,.112);p[-1]=(0,-.112)
   band('Wappen',y,Z-.05,p,.025,.038,True)
  q('Wappen','Eisen',X,y,Z-.178,.063,.078,.099)
 # Zwei separat ausgerichtete Vorderseiten. Beide erhalten dasselbe Kontowappen.
 def schild(m,r,tiefe,seite):
  rechts=[(r,r)]+[(r*(1-t*t),-r*(.1+1.265*t-.115*t*t)) for t in (i/12 for i in range(13))]
  punkte=rechts+[(-x,z) for x,z in reversed(rechts[:-1])]
  teil('Wappen',m,poly(punkte,.039 if seite else -.04,tiefe)+rot(90,0,0)+rot(0,0,90*(seite or 1))+pos(X,Y,2.956))
 schild('Messing',.482,.04,0)
 for e in (-1,1):schild('Schild',.447,.05,e)
 # Balken unter der Traufe, eingebunden über der Luke. Eisenlaschen mit Achse und Holzrolle.
 g='Aufzug'
 # Last und Rücklauf neben der Öffnung. Beide Stränge im Lot über dem rechten Pfosten.
 X=.85
 q(g,'Eiche',X,-4.02,5.678,.186,2.34,.174)
 for y in (-3.87,-4.82,-5.06):q(g,'Eisen',X,y,5.678,.203,.074,.193)
 for e in (-1,1):
  q(g,'Eisen',X+e*.095,-4.94,5.419,.038,.119,.496)
 def scheibe(m,r,B):
  teil(g,m,poly([(r*cos(i*pi/10),r*sin(i*pi/10)) for i in range(20)],-B/2,B/2)+rot(90,0,0)+rot(0,0,90)+pos(X,-4.94,5.219))
 scheibe('Honig',.211,.141)
 scheibe('Messing',.055,.265)
 # Hanfseil über der Rolle, Lastende mit Haken und Rücklauf am rechten Pfosten
 def leine(p,n):
  assert abs(p[0]-n[0])+abs(p[1]-n[1])<1e-6
  teil(g,'Hanf',poly([(.015*cos(i*pi/4),.015*sin(i*pi/4)) for i in range(8)],min(p[2],n[2]),max(p[2],n[2]))+pos(p[0],p[1],0))
 p=(X,-5.166,2.94)
 for a in range(11):
  t=pi*a/10
  n=(X,-4.94-.226*cos(t),5.219+.226*sin(t))
  if a==0:leine(p,n)
  else:stab(g,'Hanf',p,n,.030)
  p=n
 leine(p,(X,-4.714,4.06))
 q(g,'Eisen',X,-4.27,4.06,.056,.99,.053)
 q(g,'Hanf',X,-5.166,2.99,.054,.054,.125)
 p=(X,-5.166,2.94)
 for x,z in [(0,2.77),(-.082,2.69),(-.178,2.718),(-.205,2.814)]:
  n=(X+x,-5.166,z);stab(g,'Eisen',p,n,.054);p=n
 q('Fahne','Eisen',-4.94,0,10.46,.051,.051,1.62)
 teil('Fahne','Hausfarbe',poly([(0,0),(.84,.079),(.59,.242),(.84,.443),(0,.51)],-.023,.023)+rot(90,0,0)+pos(-4.94,0,10.70))
