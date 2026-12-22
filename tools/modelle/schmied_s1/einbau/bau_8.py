"""Aufruf mit neuem Zielordner. Sculta 0.4.7 erzeugt sämtliche Modellflächen."""
from bauteile import *
import bauteile as b
from halle_12 import halle
def ring(x,y,B,T):
 return '['+','.join(tup(x+u*B/2,y+v*T/2) for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)])+']'
def esse():
 x=-.4;y=2.74
 q('Esse','Stein',x,2.50,.373,2.47,1.50,.74,0)
 q('Esse','Sand',x,2.49,.769,2.56,1.54,.12,0)
 q('Esse','Russ',x,2.41,.84,1.84,1.15,.027,0)
 q('Glutbett','Glut',x,2.39,.863,1.39,.84,.026,0)
 # Unregelmäßige Brennstoffschicht lässt die Glut durchscheinen.
 for i in range(10):
  for j in range(6):
   dx=R.uniform(-.015,.015);dy=R.uniform(-.015,.015)
   teil('Esse','Russ',quader(0,0,0,R.uniform(.089,.146),R.uniform(.085,.14),.069)+rot(R.uniform(-15,15),R.uniform(-22,22),R.uniform(0,60))+pos(x+(i-4.5)*.139+dx,2.39+(j-2.5)*.14+dy,R.uniform(.869,.9)),0)
 q('Esse','Ziegel',x,3.126,1.43,2.45,.239,1.24,0)
 for e in (-1,1):
  q('Esse','Ziegel',x+e*1.07,2.64,1.43,.30,1.16,1.22,0)
  for k in range(5):q('Esse','Sand',x+e*1.07,2.057,.954+k*.242,.335,.16,.228,0)
  q('Esse','Eisen',x+e*1.07,2.39,2.107,.351,1.44,.15,0)
 q('Esse','Eisen',x,1.765,2.108,2.59,.197,.167,0)
 # Vier eigene Wandungen des Rauchfangs, offener Zug bis über First.
 def haube(z):
  a=(z-2.18)/1.15
  return 2.45+a*.29,2.61-a*1.59,1.60-a*.68
 def seite(z,i):
  yy,B,T=haube(z)
  if i<2:return ring(x,yy+(1-2*i)*(T-.15)/2,B,.15)
  return ring(x+(5-2*i)*(B-.15)/2,yy,.15,T-.30)
 for i in range(4):teil('Rauchfang','Kalk','loft([(2.18,'+seite(2.18,i)+'),(3.33,'+seite(3.33,i)+')])',0)
 for z,h,B,T,m in [(3.33,6.52,1.02,.92,'Ziegel'),(9.85,.13,1.18,1.08,'Sand'),(9.98,.24,1.05,.95,'Ziegel'),(10.22,.13,1.24,1.14,'Sand')]:
  for e in (-1,1):
   q('Schlot','Ziegel' if m=='Ziegel' else m,x,y+e*(T+.54)/4,z+h/2,B,(T-.54)/2,h)
   q('Schlot',m,x+e*(B+.64)/4,y,z+h/2,(B-.64)/2,.54,h)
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
   stab('Sparren','Honig',(i,0,9.651),(i,t*e,9.651-t),.14,.186,0)
 for i in [-4,-2,0,2,4]:q('Decke_Lager','Honig',i,0,7.80,.178,3.43,.20,0)
 q('First','Eiche',0,0,9.57,10.29,.21,.23)
 for n in (1,24):
  for j in range(n):
   p=[(.215*cos(k*pi/6),.215*sin(k*pi/6)) for k in range(7)]
   teil('First','Brand' if j%3 else 'Ton',poly(p,0,10.39/n-.004)+rot(90,0,0)+rot(0,0,90)+pos(-5.195+j*10.39/n,0,9.905),2 if n==1 else 0)
def hof():
 b.st='Haus'
 # Freie Durchfahrt im Osten und niedrige, nach vorn offene Remise.
 for y in [-3.02,0,3.02]:
  for x,h in [(5.14,3.12),(9.46,2.19)]:
   if x<6 and y==0:continue
   q('Remise','Stein',x,y,-.09,.34,.34,.42)
   q('Remise','Eiche',x,y,h/2,.196,.196,h)
   for e in (-1,1):
    if abs(y+e*.72)<3.1:stab('Remise','Honig',(x,y,h-.74),(x,y+e*.72,h-.08),.13,.14)
  stab('Remise','Eiche',(5,y,3.11),(9.81,y,2.074),.178,.16)
 for x,h in [(5.14,3.018),(9.46,2.082)]:q('Remise','Eiche',x,0,h,.20,6.62,.21)
 for i in range(18):
  y=(i-8.5)*.381
  stab('Remise','Dielen',(4.84,y,3.286),(9.96,y,2.186),.38,.111)
 for j in range(14):
  x=4.83+j*.367;z=3.414-.215*(x-4.84)
  teil('Remise','Ton',quader(0,0,0,.387,6.94,.075)+rot(0,10,0)+pos(x+.184,0,z-.04))
 for y in [-3.43,3.43]:stab('Remise','Honig',(4.84,y,3.297),(9.96,y,2.197),.11,.193)
 for p,r,n in [((-5.1,8.17),(10.23,8.17),9),((10.23,8.17),(10.23,-3.5),7),((-5.1,8.17),(-5.1,3.76),3)]:
  for i in range(n+1):
   if i==0 and p[1]==8.17 and (p[0]==10.23 or n==3):continue
   x,y=[u+(v-u)*i/n for u,v in zip(p,r)]
   q('Zaun','Eiche',x,y,.33,.138,.138,1.26)
  for z in [.023,.49,.79]:stab('Zaun','Honig',(*p,z),(*r,z),.079,.145)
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
def bauen():
 aus=Path(sys.argv[1]).resolve();aus.mkdir()
 halle();esse();dach();hof()
 b.st='Kulisse'
 q('Grund','Stein',0,0,-.395,220,220,.18)
 q('Gasse','Pflaster',0,-8.25,-.339,200,5.70,.082)
 for p,v in [('teile.json',teile),('fenster.json',fenster)]: (aus/p).write_text(json.dumps(v,indent=1))
 (aus/'schmied.sculta').write_text('\n'.join(zeilen)+'\n')
 exe=Path(__file__).resolve().parents[6]/'Werkzeuge/sculta/v0.4.7/bin/sculta.exe'
 for i in range(0,len(zeilen),100):
  p=aus/('s%04d'%i)
  p.with_suffix('.sculta').write_text('\n'.join(zeilen[i:i+100])+'\n')
  r=subprocess.run([exe,'eval','--scene','--json','--out',p.with_suffix('.glb'),p.with_suffix('.sculta')],capture_output=True,timeout=40,creationflags=0x08000040)
  p.with_suffix('.json').write_bytes(r.stdout)
  if r.returncode:raise ValueError((i,r.stderr[:700],r.stdout[:700]))
  d=json.loads(r.stdout);assert d['ok'] and not d['boolean_approximate'];messung.append(d['elapsed_ms'])
 print(len(teile),'Teile',len(fenster),'Fenster',sum(messung),'ms')
if __name__=='__main__':bauen()
