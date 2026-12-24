"""Goldschmiede (Schmied Stufe 3): Maßplan auf Grundlage von schmied_s2/masse.py. Spielkoordinaten (X, Y, Z), Straße bei +Z.
Aufruf: python -I -B masse_s3.py <neuer Planordner>  schreibt masse_s3.json, Grundriss_EG.png, Grundriss_Lager.png, Schnitt.png"""
from pathlib import Path
import json,sys,math
hier=Path(__file__).resolve().parent
sys.path.insert(0,str(hier.parent/'schmied_s2'))
import masse as M

# ── Dach und Zug (Paket 02), Sculta-Koordinaten ────────────────────────────
GAUBE2_X=-3.00                 # Spiel X -5,55, Spiegelbild der S2-Gaube
SCHLOT2=(8.50,2.05)            # Achse, Spiel X 5,95 / Z -0,60
SCHLOT2_AUSSEN=(1.02,.92)
SCHLOT2_LICHT=(.64,.54)
SCHLOT2_Z=(2.70,6.35)          # Unterkante (Anschluss Rauchfang aus Paket 03) und Mündung (Spiel Y 6,65)
SCHALUNG2=(1.30,1.20)          # Öffnung der Schalung: 0,14 m Abstand zwischen Holz und Schlot
EINFASSUNG2=(1.34,1.24)        # Steinkragen auf der Schalung, Ausschnitt der Dachhaut 2 mm größer je Seite
ANKER_SCHORNSTEIN2=(5.95,6.65,-.60)

# ── Platz 4, Feuer 2, Blick (Paket 03) in Sculta-Koordinaten ──────────────
GLUT2=(8.50,1.85,.90,.60)       # Mitte, Breite, Tiefe; Oberkante z=0,876 (Spiel Y 1,176)
BANK=(6.60,7.80,.95,1.57,.77)   # Feinbank, Oberkante Spiel Y 1,07
ARBEITER4=(7.20,.60)            # Spiel X 4,65 / Z 0,85, Blick nach hinten
WERKSTUECK4=(7.20,1.10,.81)     # 4 cm über der Platte
LICHT2=(8.50,1.85,1.06)
BLICK3=((8.05,-1.45,2.20),(7.85,1.55,.80))  # Blick_Werk_L3: über dem Schleifstein schräg auf Feinbank und Glut
BLICK_STUBE=((1.65,-1.75,5.70),(3.65,1.75,4.10))  # Blick_Lager_L2: von vorn durch den Zugang auf die Pritsche
TRETRAD=(8.95,-1.20,.72,.55)    # Mitte x, y, z, Halbmesser

# ── Belegung S3 (Pakete 03 und 04), Spiel X0,X1,Z0,Z1 ──────────────────────
FEST={
 'Esse 2':(5.35,6.75,-1.20,.40),'Feinbank':(4.05,5.25,-.12,.50),'Hocker':(4.45,4.85,.65,1.05),
 'Theke':(-2.55,-1.95,2.55,3.95),'Tretrad-Feld':(4.80,6.95,1.95,2.95),
 'Werkbank S2':(-1.30,-.20,4.08,4.68),'Amboss S2':(-3.21,-2.39,.64,1.16),'Pult S2':(-6.58,-6.02,3.99,4.41),
 'Esse 1':(-4.23,-1.67,-1.81,-.27),'Treppe':(-6.89,-5.67,-.45,3.40),
 'Löschfass':(.43,1.07,-1.72,-1.08),'Blasebalg':(-1.15,.07,-1.77,-1.27),
}
FREI={
 'Bedienzone Platz 4 (1,50 x 1,20)':(5.35,6.85,.60,1.80),'Weg zum Nebentor (1,30)':(2.60,3.90,-1.20,4.25),
 'Kunden (1,00 x 1,40)':(-3.55,-2.55,2.55,3.95),'Hinter der Theke (1,00)':(-1.95,-.95,2.55,3.95),
 'Torweg (1,20)':(-4.85,-3.65,1.35,4.65),'Querweg (1,00)':(-4.85,1.94,1.35,2.35),
}
TORFLUEGEL={'Haupttor links':(-5.21,4.70,1.0,1),'Haupttor rechts':(-2.99,4.70,1.0,-1),'Nebentor rechts (offen)':(5.91,4.40,.90,-1)}
STUBE_PLAN=(-.05,1.95,-1.35,.65)
STUBE=(.25,1.95,-1.35,.65)      # 0,30 m schmaler als im Plan, Gang 0,99 m (Teamleiter, 22.12.2026)
KISTE=(.78,.62)                # Stadtansicht.Innenmodell.cs:StapelBauen, 5 Kisten hoch (2,30 m)
STAPEL=[(-4.15+i,z) for z in (-.05,.90) for i in range(4)]
FEST_LAGER={'Treppenloch':(-6.90,-5.66,-.43,2.51),'Rückregal (Kauf)':(-2.15,.85,-1.93,-1.55),'Kisten S2':(-1.30,-.70,4.30,4.80),
            'Regal S2':(-7.14,-6.88,.66,2.24)}
RAD_S3={'Stein':(5.45,2.65,.38),'Tretrad':(6.40,2.65,.55)}

def schnittflaeche(a,b):
 u=min(a[1],b[1])-max(a[0],b[0]);v=min(a[3],b[3])-max(a[2],b[2])
 return (round(u,3),round(v,3)) if u>.001 and v>.001 else None

def daten():
 d={'widerspruch':[],'ok':[]}
 alle=dict(FEST)
 k=list(alle)
 for i,a in enumerate(k):
  for b in k[i+1:]:
   s=schnittflaeche(alle[a],alle[b])
   if s:d['widerspruch'].append(f'{a} / {b}: Überdeckung {s}')
 for f,r in FREI.items():
  t=[(n,schnittflaeche(r,q)) for n,q in alle.items() if schnittflaeche(r,q)]
  (d['widerspruch'] if t else d['ok']).append(f'{f}: '+(', '.join(f'{n} {s}' for n,s in t) or 'frei'))
 st=[(x-KISTE[0]/2-.02,x+KISTE[0]/2+.02,z-KISTE[1]/2,z+KISTE[1]/2) for x,z in STAPEL]
 rand=max(s[1] for s in st)
 d['gang_lager']=round(STUBE[0]-rand,3)
 for n,q in FEST_LAGER.items():
  for i,s in enumerate(st):
   if schnittflaeche(q,s):d['widerspruch'].append(f'{n} / Stapel {i+1}')
  if schnittflaeche(q,STUBE):d['widerspruch'].append(f'{n} / Stube')
 d['regal_abstand_stube']=round(STUBE[2]-FEST_LAGER['Rückregal (Kauf)'][3],3)
 s=RAD_S3['Stein']
 for n in ('Tretrad',):
  r=RAD_S3[n];d['spalt_stein_'+n]=round(r[0]-r[2]-s[0]-s[2],3);d['rand_feld_'+n]=round(6.95-r[0]-r[2],3)
 d['tretrad_bis_torinnenseite']=round(4.30-FEST['Tretrad-Feld'][3],3)
 d['reichweite_platz4']=round(.85-.35,3)
 d['schlot2_ueber_first']=round(ANKER_SCHORNSTEIN2[1]-4.83,3)
 d['muendungen_abstand_x']=round(ANKER_SCHORNSTEIN2[0]+2.95,3)
 ys=M.sparren_fluegel();y0,y1=SCHLOT2[1]-SCHALUNG2[1]/2,SCHLOT2[1]+SCHALUNG2[1]/2
 d['schalungsoeffnung_sparrenabstand']=round(min(min(abs(y-y0),abs(y-y1))-.06 for y in ys if not y0<y<y1),3)
 d['sparren_in_oeffnung']=[y for y in ys if y0-.06<y<y1+.06]
 d['firstpfette_abstand']=round(SCHLOT2[0]-SCHALUNG2[0]/2-(M.FIRST_X+.08),3)
 d['fusspfette_abstand']=round(M.FX1-.28-(SCHLOT2[0]+SCHALUNG2[0]/2),3)
 return d

def zeichnen(aus):
 from PIL import Image,ImageDraw,ImageFont
 F=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',19);G=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',26)
 s=95;W,H=int(16.6*s),int(9.3*s)
 def blatt(titel,x0,y0,h=H):
  im=Image.new('RGB',(W,h),'white');dr=ImageDraw.Draw(im,'RGBA')
  dr.text((14,8),titel,font=G,fill='black');return im,dr,(lambda x,y:((x-x0)*s,(y-y0)*s+50))
 def kasten(dr,P,r,f,st='#222',t='',w=2):
  a=P(r[0],r[2]);b=P(r[1],r[3]);dr.rectangle([*a,*b],fill=f,outline=st,width=w)
  if t:dr.text((a[0]+4,a[1]+2),t,font=F,fill='black')
 # EG
 im,dr,P=blatt('Goldschmiede S3 · Erdgeschoss (Spiel X/Z in m, Straße unten)',-8.3,-2.6)
 kasten(dr,P,(-7.35,2.25,-2.10,5.0),'#b9b2a4');kasten(dr,P,(-7.05,1.95,-1.80,4.70),'#f6f2e8')
 kasten(dr,P,(2.263,7.35,-1.60,4.60),'#b9b2a4');kasten(dr,P,(2.263,7.05,-1.30,4.30),'#f6f2e8')
 kasten(dr,P,(1.90,2.30,.39,2.23),'#f6f2e8','#f6f2e8');kasten(dr,P,(-5.21,-2.99,4.70,5.0),'#ffffff');kasten(dr,P,(4.0,6.0,4.30,4.60),'#ffffff')
 for n,r in FREI.items():kasten(dr,P,r,(120,190,120,70),'#3a7a3a')
 for n,r in FEST.items():kasten(dr,P,r,(225,170,110,150) if 'S2' not in n and n not in ('Esse 1','Treppe','Löschfass','Blasebalg') else (190,190,190,170),t=n)
 for (n,r),(x,z) in zip(FREI.items(),((5.40,1.45),(2.62,2.9),(-3.55,3.3),(-1.93,3.3),(-4.83,2.9),(-1.9,1.7))):dr.multiline_text(P(x,z),n.replace(' (','\n('),font=F,fill='#205020')
 for n,(x,z,r) in RAD_S3.items():
  a=P(x-r,z-.07 if n=='Stein' else z-.12);b=P(x+r,z+.07 if n=='Stein' else z+.12)
  dr.rectangle([*a,*b],outline='#1040c0' if n=='Tretrad' else 'black',width=3)
 for n,(x,z,r,e) in TORFLUEGEL.items():
  a=P(x,z);R=r*s
  dr.arc([a[0]-R,a[1]-R,a[0]+R,a[1]+R],180 if e<0 else 270,270 if e<0 else 360,fill='#8a4a10',width=3);dr.line([a,(a[0],a[1]-R)],fill='#8a4a10',width=5)
 dr.ellipse([P(4.65-.18,.85)[0],P(0,.67)[1],P(4.65+.18,.85)[0],P(0,1.03)[1]],fill='#5a8')
 dr.ellipse([P(4.85-.18,0)[0],P(0,2.47)[1],P(4.85+.18,0)[0],P(0,2.83)[1]],fill='#5a8')
 a=SCHLOT2_AUSSEN;kasten(dr,P,(5.95-a[0]/2,5.95+a[0]/2,-.6-a[1]/2,-.6+a[1]/2),None,'#a01010','Schlot2',3)
 dr.text(P(-8.2,5.4),'orange = neu (Paket 03/04), grau = S2, grün = frei halten, braun = Torflügel. Tretrad blau, X 6,40',font=F,fill='black')
 im.save(aus/'Grundriss_EG.png')
 # Lager
 im,dr,P=blatt('Goldschmiede S3 · Lager im Obergeschoss, acht Stapel (Kisten 0,78 x 0,62)',-8.3,-2.6)
 kasten(dr,P,(-7.55,2.45,-2.30,5.20),'#b9b2a4');kasten(dr,P,(-7.25,2.15,-2.0,4.90),'#f6f2e8')
 kasten(dr,P,(-3.31,-1.79,4.90,5.20),'#ffffff',t='Luke')
 for n,r in FEST_LAGER.items():kasten(dr,P,r,(190,190,190,170),t=n)
 for i,(x,z) in enumerate(STAPEL):kasten(dr,P,(x-.39,x+.39,z-.31,z+.31),(150,110,70,170),t=str(i+1))
 kasten(dr,P,STUBE,(225,170,110,150),'#1040c0','Stube',4)
 kasten(dr,P,(1.20,1.95,-1.31,.59),(240,230,200,255),t='Pritsche');kasten(dr,P,(.29,1.19,.65,1.55),(120,190,120,70),'#3a7a3a','Zugang')
 d=daten();y=P(0,.35)[1]
 for a,b,f,o in ((-.74,.25,'#1040c0',0),):dr.line([P(a,0)[0],y+o,P(b,0)[0],y+o],fill=f,width=4)
 dr.text(P(-2.6,2.0),f"Gang {d['gang_lager']:.2f} m",font=F,fill='black')
 im.save(aus/'Grundriss_Lager.png')
 # Schnitt X/Y, Blick nach hinten (-Z)
 h=int(12.3*s)
 im,dr,Q=blatt('Goldschmiede S3 · Schnitt, Blick von der Straße (Spiel X/Y in m)',-8.3,-11.3,h)
 P=lambda x,y:Q(x,-y)
 def pol(p,f,st='#222'):dr.polygon([P(*v) for v in p],fill=f,outline=st,width=2)
 def r(x0,x1,y0,y1,f,t='',st='#222'):
  pol([(x0,y0),(x1,y0),(x1,y1),(x0,y1)],f,st)
  if t:dr.text((P(x0,y1)[0]+4,P(x0,y1)[1]+2),t,font=F,fill='black')
 r(-7.35,2.25,.0,3.79,'#d5cfc2');r(-7.05,1.95,.30,3.79,'#f6f2e8');r(-7.55,2.45,3.79,6.35,'#d5cfc2');r(-7.25,2.15,3.95,6.35,'#f6f2e8')
 r(-7.72,2.62,6.05,10.35,(178,90,60,120),'Hauptdach 45°')
 k=M.DACH_K;fz=M.FIRST_Z+.30
 pol([(2.263,0),(7.35,0),(7.35,2.88),(4.80,fz),(2.263,fz-k*2.537)],'#d5cfc2');pol([(2.263,.30),(7.05,.30),(7.05,2.88),(4.80,fz-.1),(2.263,fz-.1-k*2.537)],'#f6f2e8')
 pol([(2.263,fz-k*2.537),(4.80,fz),(7.70,fz-k*2.9),(7.70,fz-k*2.9+.27),(4.80,fz+.27),(2.263,fz-k*2.537+.27)],(178,90,60,200))
 for x in (-5.55,.45):
  r(x-.8,x+.8,7.55,8.55,'#efe6cf');pol([(x-.95,8.55),(x,9.5),(x+.95,8.55)],(178,90,60,255));r(x-.35,x+.35,7.93,8.43,'#7fa8b8')
 r(-3.46,-2.44,3.63,10.65,(170,70,40,200),'Schlot');r(5.44,6.46,SCHLOT2_Z[0]+.3,6.65,(170,70,40,230),'Schlot2')
 r(5.63,6.27,SCHLOT2_Z[0]+.3,6.65,'#3a2a22')
 r(5.35,6.75,.30,1.17,(225,170,110,200),'Esse 2');r(4.05,5.25,.30,1.07,(225,170,110,200),'Feinbank');r(-2.55,-1.95,.30,1.25,(225,170,110,200),'Theke')
 r(.25,1.95,3.95,5.45,(225,170,110,200),'Stube')
 for i in range(4):r(-4.54+i,-3.76+i,3.95,6.25,(150,110,70,150),f'{i+1}/{i+5}')
 dr.line([P(4.2,6.65),P(7.6,6.65)],fill='#1040c0',width=2);dr.line([P(4.2,4.83),P(7.6,4.83)],fill='#1040c0',width=2)
 dr.text((P(6.6,5.9)),'1,82 m',font=F,fill='#1040c0');dr.text(P(6.6,7.0),'Y 6,65',font=F,fill='#1040c0')
 im.save(aus/'Schnitt.png')

if __name__=='__main__':
 aus=Path(sys.argv[1]);aus.mkdir()
 d=daten();(aus/'masse_s3.json').write_text(json.dumps(d,indent=1,ensure_ascii=False),encoding='utf8')
 zeichnen(aus);print(json.dumps(d,indent=1,ensure_ascii=False))
