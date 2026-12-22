"""Schmiede (Stufe 2): Halle nach Stufe 1 (nachtrag5_1/halle_n5.py) und eingeschossiger Ostflügel aus Bruchstein.
Gegenüber Stufe 1: Ostfenster der Halle wandert in den Flügel, die Hoföffnung wird zum offenen Durchgang
ohne Türblatt, Stufen und Sockel, das Hoftor sitzt als halb offenes Nebentor im Straßengiebel des Flügels."""
import bauteile as b
from portal import portal
from bauteile import *
import masse as M

def wand(x,y,d,L,oben,oe,sturz=None,H=None,rand=None,schwelle=True):
 a=radians(d);c=round(cos(a));s=round(sin(a))
 Z=3.65 if oben else 0
 H=H or (2.4 if oben else 3.49)
 def ort(u,v,z):return x+c*u-s*v,y+s*u+c*v,Z+z
 def feld(g,m,u,v,z,B,T,H,l=1):teil(g,m,quader(0,0,0,B,T,H)+rot(0,0,d)+pos(*ort(u,v,z)),l)
 def balk(u,v,z,B,T,H,l=1):feld('Fachwerk','Eiche',u,v,z,B,T,H,l)
 def strebe(u,z,U,h,v=-.198,B=.13,l=1):stab('Fachwerk','Eiche',ort(u,v,z),ort(U,v,h),.085,B,l)
 # Das Erdgeschoss endet vor den vier 34-cm-Eckpfeilern.
 if rand is None:rand=.34 if d in (0,180) else .04
 breite=L if oben else L-2*rand
 mauer=quader(0,0,H/2,breite,.30,H)
 if not oben:
  mauer=schnitt(mauer,quader(0,-.16,.10,L+.1,.22,.62))
 pf=[-L/2+.088,L/2-.088];tore=[]
 for u,art in oe:
  if art=='Luke':
   mauer=schnitt(mauer,quader(u,0,.945,1.52,.9,1.67))
   pf.extend([u-.85,u+.85])
   for e in (-1,1):
    U=u+e*.38
    feld('Ladeluke','Torholz',U,0,.945,.749,.135,1.658)
    for k in (-1,0,1):feld('Ladeluke','Eiche',U+k*.184,-.068,.945,.014,.017,1.644,0)
    for z in (.36,1.54):
     feld('Ladeluke','Honig',U,-.10,z,.74,.071,.122)
     feld('Ladeluke','Eisen',U+.135*e,-.16,z,.56,.052,.082)
    stab('Ladeluke','Honig',ort(U+e*.29,-.10,.42),ort(U-e*.29,-.10,1.48),.056,.10)
   feld('Ladeluke','Eisen',u,-.16,.94,.46,.066,.094)
   feld('Ladeluke','Eiche',u,-.045,1.858,1.73,.385,.157)
   feld('Ladeluke','Honig',u,-.108,.125,1.52,.184,.12)
   continue
  tor=art in ('Tor','Tuer','Hof','Neben','Durchgang')
  B,h,A={'Tor':(2.22,2.7,0),'Tuer':(1.16,2.24,0),'Hof':(1.84,2.48,0),'Durchgang':(M.UEBERGANG[1],M.UEBERGANG[2],0),
         'Neben':(M.NEBENTOR[1],M.NEBENTOR[2],0),'Glas':(1.02,1.22,1.18),'Laden':(1.04,1.16,.65)}[art]
  if not tor:fenster.append([*ort(u,0,A+h/2),d,B,h,.3])
  else:tore.append((u-B/2,u+B/2))
  if art=='Tor':
   # Öffnung einschließlich der durchbindenden Gewändesteine.
   tore[-1]=(u-1.36,u+1.36)
   mauer=portal(mauer,x,y,u,feld,sturz)
   continue
  if not oben and not tor:
   # Durchgehende Öffnung mit eingesetzten Laibungen. Die Stirn liegt genau bei v = -0,15.
   mauer=schnitt(mauer,quader(u,0,A+h/2,B+.18,.9,h+.18))
  else:
   mauer=schnitt(mauer,quader(u,0,A+h/2-.025*tor,B,.9,h+.05*tor))
  pf.extend([u-B/2-.085,u+B/2+.085])
  g='Bedienung_Karren_Hoftor' if art in ('Hof','Neben') else 'Holztuer' if art=='Tuer' else 'Durchgang' if art=='Durchgang' else 'Haustuer' if tor else 'Fenster'
  for e in (-1,1):
   if tor:
    feld(g,'Honig',u+e*(B/2-.045),0,A+h/2,.09,.296,h)
    feld(g,'Honig',u,e*.105,A+h-.042,B,.082,.084)
   else:
    feld(g,'Honig',u+e*(B/2-.035),0,A+h/2,.07,.221,h)
    feld(g,'Honig',u,0,A+h/2+e*(h/2-.036),B-.14,.22,.072)
    if not oben:
     feld('Gewand','Sand',u,0,A+h/2+e*(h/2+.045),B+.18,.30,.09)
     feld('Gewand','Sand',u+e*(B/2+.045),.04,A+h/2,.09,.22,h)
     for j in range(3):
      feld('Gewand','Sand',u+e*(B/2+.045),-.11,A+(j+.5)*h/3,.09,.08,h/3-.005)
  if tor:feld(g,'Honig',u,0,A+h-.044,B-.18,.20,.088)
  if art=='Durchgang':continue
  if tor:
   n=2 if B>1.5 else 1
   for j in range(n):
    w=(B-.188)/n;U=u+(j-(n-1)/2)*w;E=1 if j==0 else -1
    offen=art=='Neben' and j==1
    uh=u+B/2-.094
    def blatt(g,m,uu,vv,zz,BB,TT,HH,l=1):
     # Offener Flügel: um das rechte Band nach innen gedreht, liegt hinter der Wand.
     if not offen:return feld(g,m,uu,vv,zz,BB,TT,HH,l)
     teil(g,m,quader(0,0,0,BB,TT,HH)+rot(0,0,d-90)+pos(*ort(uh-.11+vv,.16-(uu-uh),zz)),l)
    blatt(g,'Torholz',U,0,(h-.09)/2,w-.006,.102,h-.09)
    for e in [-1,1]:
     for k in range(1,6):blatt(g,'Eisen',U+w*(k/6-.5),e*.052,(h-.09)/2,.009,.006,h-.1,0)
     for z in (.35,h-.49):
      blatt(g,'Eisen',U-.082*E,e*.068,z,w*.84,.034,.086)
      for k in (-.43,-.21,.06,.29):blatt(g,'Messing',U+E*w*k,e*.09,z,.036,.022,.036,0)
     blatt(g,'Eisen',U+E*w*.33,e*.069,1.12,.15,.04,.235,0)
     blatt(g,'Messing',U+E*w*.33,e*.116,1.12,.055,.079,.13,0)
   # Nebentor: alle drei Stufen gleich lang, die Enden liegen in einer Ebene (sonst dunkler Keil aus
   # versetzten Stufenenden und Schlagschatten am rechten Ende).
   for j in range(3):feld('Sockel','Sand',u,-.28-j*.275,-.056-.10*j,B+.66 if art=='Neben' else B+.42+.12*j,.34,.112)
   continue
  feld(g,'Fenster',u,0,A+h/2,B-.14,.024,h-.14)
  feld(g,'Honig',u,0,A+h/2,.061,.14,h-.1)
  feld(g,'Honig',u,0,A+h*.6,B-.18,.127,.065)
  if oben:
   for e in (-1,1):
    U=u+e*.812
    feld('Laeden','Gruen',U,-.273,A+h*.5,.48,.06,h-.035)
    for z in (.2,h-.2):
     feld('Laeden','Gruenhell',U,-.312,A+z,.48,.04,.088,0)
     feld('Laeden','Eisen',U-e*.09,-.34,A+z,.27,.021,.036,0)
    stab('Laeden','Gruenhell',ort(U-e*.17,-.309,A+.24),ort(U+e*.17,-.309,A+h-.24),.036,.068,0)
   for v in [-1,1]:
    for k in range(-3,4):
     z=.56+.325*k;i=max(-.424,(.07-z)/1.31);j=min(.424,(h-.1-z)/1.31)
     if j>i+.03:stab(g,'Eisen',ort(u+v*i,0,A+z+i*1.31),ort(u+v*j,0,A+z+j*1.31),.039,.014,0)
  else:
   for k in [-2,-1,0,1,2]:feld(g,'Eisen',u+k*.166,-.121,A+h/2,.025,.025,h-.05,0)
   feld(g,'Eisen',u,-.135,A+h*.43,B-.15,.024,.032,0)
 teil('Gefache','Kalk' if oben else 'Stein',mauer+rot(0,0,d)+pos(x,y,Z))
 if schwelle:
  balk(0,-.17,H-.105,L,.13,.21)
  balk(0,.162,H-.108,L,.11,.21,0)
 if oben:
  balk(0,-.181,.097,L,.134,.194)
  balk(0,.162,.09,L,.096,.18,0)
  for z,T,staerke in [(.586,.098,.116),(1.915,.1,.132)]:
   if (0,'Luke') in oe:
    for e in [-1,1]:balk(e*(L/2+.83)/2,-.172,z,L/2-.83,T,staerke)
   else:balk(0,-.172,z,L,T,staerke)
  pf.sort()
  for u in pf:
   balk(u,-.176,H/2,.155,.109,H-.30)
   balk(u,.165,H/2,.12,.082,H-.22,0)
   # Balkenkopf und schräge Knagge vom Mauerhaupt zur Schwelle.
   feld('Konsolen','Eiche',u,.021,-.11,.164,.63,.184)
   if abs(u)<L/2-.34:
    stab('Konsolen','Honig',ort(u,.039,-.563),ort(u,-.212,-.18),.121,.126)
  for i,j in zip(pf,pf[1:]):
   if any(i<u<j and art=='Luke' for u,art in oe):continue
   if any(i<u<j for u,_ in oe):
    for e in [-1,1]:strebe((i+j)/2,.17,(i+j)/2+e*.38,.54,-.185,.087,0)
   elif j-i>.67:
    strebe(i+.07,.175,j-.07,2.2)
    if j-i>1.20:strebe(j-.07,.175,i+.07,2.2,-.188)
 else:
  gr=[-breite/2]+[k for t in sorted(tore) for k in t]+[breite/2]
  for i,j in zip(gr[::2],gr[1::2]):
   for z,hoehe,tiefe in [(.021,.64,.1),(.376,.064,.1)]:
    n=6 if sturz and j==breite/2 else max(1,round((j-i)/.85))
    for k in range(n):feld('Sockel','Sand',i+(k+.5)*(j-i)/n,-.10,z,(j-i)/n-.006,tiefe,hoehe)

def ecke(x,y,e,v,H,n,innen=None):
 """Eckpfeiler (Kern) mit verzahnten langen und kurzen Quadern, 12 mm Vorsprung und 7 mm Fugen wie Stufe 1.
 x,y: Kernmitte, die Quaderstirn liegt 0,187 m davon entfernt. innen=(x,y) der Innenflucht beider Wände:
 die Quader werden dort abgeschnitten (sonst stehen sie im Flügel zahnförmig 4 cm in den Raum)."""
 def k_(g,m,x_,y_,z_,b_,t_,h_):
  s=quader(x_,y_,z_,b_,t_,h_)
  if innen:
   # innen=(xw,yw): Innenflucht der Wände. Kern bleibt; die Quaderzähne vor den Wänden werden 3 mm vor der
   # Wand- bzw. Kernfläche abgeschnitten (genau in der Ebene gäbe deckungsgleiche Flächen, schwarz).
   xw,yw=innen;xk,yk=x-e*.1645,y-v*.1645
   for bx,by in ((xw-e*.003,yk-v*.003),(xk-e*.003,yw-v*.003)):
    s=schnitt(s,quader(bx-e*5,by-v*5,H/2,10,10,H+2))
  teil(g,m,s)
 k_('Ecke','Sand',x,y,(H-.16)/2,.329,.329,H+.16)
 schritt=(H+.1355)/(n-.5)
 for k in range(n):
  B,T=(.54,.352) if k%2==0 else (.352,.64)
  k_('Ecke','Sand',x+e*(.187-B/2),y+v*(.187-T/2),-.132+k*schritt,B,T,schritt-.007)

def halle(sturz):
 # Schmaler Kern hinter den Fugen. Beide Außenseiten sind bündig.
 for e in (-1,1):
  for v in (-1,1):
   q('Ecke','Sand',e*4.625,v*3.375,1.5,.329,.329,3.60)
   # 12 mm Vorsprung. Lange Seite wechselt von der Trauf- zur Giebelwand.
   for k in range(11):
    B,T=(.54,.352) if k%2==0 else (.352,.64)
    q('Ecke','Sand',e*(4.812-B/2),v*(3.562-T/2),-.132+k*.335,B,T,.328)
 q('Grund','Sand',0,0,-.165,9.38,6.88,.33)
 q('Belag','Pflaster',0,0,.007,9.01,6.51,.014,0)
 for oben in (False,True):
  b.st='Raum_Lager' if oben else 'Raum_Werk'
  delta=.20 if oben else 0
  wand(0,-3.4-delta,0,9.6+2*delta,oben,[(-3.15,'Laden'),(0,'Luke'),(3.15,'Laden')] if oben else [(-3.64,'Glas'),(-1.55,'Tor'),(.62,'Glas'),(2.98,'Glas')],sturz)
  wand(0,3.4+delta,180,9.6+2*delta,oben,[(-2.87,'Laden'),(2.83,'Laden')] if oben else [(-2.58,'Glas'),(2.51,'Tuer')])
  for e in (-1,1):
   # Stufe 2: Ostwand im EG nur noch mit dem offenen Durchgang in den Flügel.
   wand(e*(4.65+delta),0,90*e,6.5+2*delta,oben,[(-1.48,'Laden'),(1.48,'Laden')] if oben else ([(-1.55,'Glas'),(1.55,'Glas')] if e<0 else [(M.UEBERGANG[0],'Durchgang')]))
   if oben:q('Fachwerk','Eiche',e*4.85,0,3.556,.40,7.56,.198)
   if oben:
    for j in (-1,1):q('Fachwerk','Eiche',e*4.94,j*3.6,4.85,.236,.34,2.4)
 for e in (-1,1):q('Fachwerk','Eiche',0,3.70*e,3.566,10.13,.34,.174)
 # Die Dachkammer und die Werkstatt teilen sich eine einzige Decke.
 b.st='Raum_Werk'
 platte=schnitt(quader(0,0,3.57,10.0,7.5,.16),quader(-.4,2.74,3.6,1.02,.92,1))
 teil('Decke_Werk','Dielen',schnitt(platte,quader(-3.73,-.593,3.6,1.24,2.94,.8)),0)
 for i in range(-4,5):
  x=i*1.02
  if i in (-4,-3):
   q('Balken','Honig',x,2.08,3.398,.157,2.40,.197,0)
   continue
  end=2.17 if i==0 else 3.28
  q('Balken','Honig',x,(end-3.28)/2,3.398,.157,end+3.28,.197,0)
 for y in (.95,-2.143):q('Balken','Eiche',-3.73,y,3.38,1.42,.15,.231,0)
 for k in range(17):
  z=(k+1)*3.65/17;y=1.87-k*.239
  q('Tuer_Werk_Lager' if k<10 else 'Tuer_Lager_Werk','Dielen',-3.73,y,z-.045,1.1,.27,.09,0)
  if k%2==0:
   for x in (-4.23,-3.23):q('Treppe','Honig',x,y,z+.402,.066,.066,.885,0)
 for x in (-4.23,-3.23):
  for z in (-.08,.88):stab('Treppe','Eiche',(x,1.955,.137+z),(x,-1.965,3.666+z),.11,.12,0)
  for y in (.927,-2.08):q('Treppe','Eiche',x,y,4.088,.11,.11,.89,0)
  stab('Treppe','Eiche',(x,.927,4.53),(x,-2.08,4.53),.09,.1,0)
  for k in range(1,10):q('Treppe','Honig',x,.927-.325*k,4.08,.056,.056,.88,0)
 q('Treppe','Eiche',-3.73,.927,4.53,1.09,.09,.105,0)
 for x in [-4.04,-3.84,-3.64,-3.44]:q('Treppe','Honig',x,.927,4.08,.055,.055,.88,0)

def fluegel():
 """Eingeschossiger Ostflügel aus Bruchstein, Satteldach mit Giebel zur Straße. Gruppe Stufe2."""
 b.st='Stufe2'
 x0,x1,y0,y1,W,H=M.FX0,M.FX1,M.FY0,M.FY1,M.WAND,M.FH
 # Fundament ohne Überlappung mit dem Hallengrund (dieser endet bei x=4,69).
 # 4 cm über die Wandflucht, vorn genau bis an die Rückseite der obersten Stufe (keine deckungsgleichen Flächen).
 q('Grund','Sand',(4.69+x1+.04)/2,(y0+.04+y1+.04)/2,-.165,x1+.04-4.69,y1-y0,.33)
 q('Belag','Pflaster',(x0+x1-W)/2,(y0+y1)/2,.007,x1-W-x0,y1-y0-2*W,.014,0)
 # Zwei Eckpfeiler an der freien Ostseite.
 # Innen bleibt der Kern als glatte Lisene wie bisher stehen, die Quader stehen nicht mehr zahnförmig vor.
 ecke(x1-.175,y0+.175,1,-1,H,9,(x1-W,y0+W))
 ecke(x1-.175,y1-.175,1,1,H,9,(x1-W,y1-W))
 xa,xb=x0,x1-.34
 xc=(xa+xb)/2
 wand(xc,y0+W/2,0,xb-xa,False,[(M.NEBENTOR[0]-xc,'Neben')],H=H,rand=0,schwelle=False)
 wand(xc,y1-W/2,180,xb-xa,False,[],H=H,rand=0,schwelle=False)
 ya,yb=y0+.34,y1-.34
 yc=(ya+yb)/2
 wand(x1-W/2,yc,90,yb-ya,False,[(M.OSTFENSTER_Y-yc,'Glas')],H=H,rand=0,schwelle=False)
 # Giebeldreiecke auf beiden Stirnwänden, Oberkante unter der Schalung.
 k=M.DACH_K;zf=M.FIRST_Z
 def zb(x):return zf-k*abs(x-M.FIRST_X)
 umriss=[(x0,H),(x1,H),(x1,zb(x1)),(M.FIRST_X,zf),(x0,zb(x0))]
 gx,gb,gh,gz=M.GIEBELFENSTER
 for yy,vorn in ((y0+W/2,True),(y1-W/2,False)):
  P=poly(umriss,-W/2,W/2)+rot(90,0,0)+pos(0,yy,0)
  # Aussparungen für Fuß- und Firstpfette, die bis in die Stirn durchlaufen. Die Wandpfette an der Halle
  # endet in der Giebelmauer (sonst steht ihr Kopf als abgerissener Klotz unter dem Ortgang).
  for i,(px,pz,pb,ph) in enumerate(M.PFETTEN):
   if i!=1:P=schnitt(P,quader(px,yy,pz,pb,.9,ph))
  if vorn:
   # Öffnung einschließlich Gewände wie in wand(); die Gewändesteine füllen den Rahmen,
   # keine deckungsgleichen Flächen mit der Giebelmauer (gaben schwarze Leisten).
   P=schnitt(P,quader(gx,yy,gz,gb+.18,.9,gh+.18))
  teil('Giebel','Stein',P)
  if vorn:
   fenster.append([gx,yy,gz,0,gb,gh,.3])
   for e in (-1,1):
    q('Fenster','Honig',gx+e*(gb/2-.035),yy,gz,.07,.221,gh)
    q('Fenster','Honig',gx,yy,gz+e*(gh/2-.036),gb-.14,.22,.072)
    q('Gewand','Sand',gx,yy,gz+e*(gh/2+.045),gb+.18,W,.09)
    q('Gewand','Sand',gx+e*(gb/2+.045),yy,gz,.09,W,gh)
   q('Fenster','Fenster',gx,yy,gz,gb-.14,.024,gh-.14)
   for k2 in (-1,0,1):q('Fenster','Eisen',gx+k2*.12,yy-.121,gz,.025,.025,gh-.05,0)
 # Pfetten: Fußpfette auf der Ostmauer, Wandpfette an der Halle, Firstpfette.
 for i,(px,pz,pb,ph) in enumerate(M.PFETTEN):
  # Wandpfette (i=1) 2 cm in beide Giebelmauern eingebunden, nicht bis zur Außenflucht.
  q('Dachwerk','Eiche',px,(y0+y1)/2,pz,pb,y1-y0+(2*M.UEBER_G-.02 if i==2 else -2*W+.04 if i==1 else 0),ph)
