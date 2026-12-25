"""Goldschmiede (Stufe 3), Blender: Modell schmied_s3.glb mit den Stoffen, UVs, Knoten und Ankern aus schmied_s2/material_s2.py.
Aufruf: blender -b --factory-startup -t 6 --python-exit-code 1 -P material_s3.py -- <Rohordner aus bau_s3.py> <neuer Ausgabeordner>
Die S2-Datei bleibt unverändert: ihr Text wird gelesen und an den genannten Stellen ersetzt (jede muss vorkommen)."""""
from pathlib import Path
import sys
hier=Path(__file__).resolve().parent
s2=hier.parent/'schmied_s2'/'material_s2.py'
sys.path[:0]=[str(hier),str(s2.parent)]
import masse_s3 as S
import moselschiefer
import zier_farbe
zier_farbe.laden(sys.argv[-2])
X,Y,Z=S.ANKER_SCHORNSTEIN2
text=s2.read_text(encoding='utf8')
for alt,neu,n in [
 # Moselschiefer (Nutzer SM-1): eigener Stoff „Schiefer“ und eigene UV je Dachreihe.
 ("netz.mat={m:material(m,*a) for m,a in farben.items()}\n","netz.mat={m:material(m,*a) for m,a in farben.items()}\nfarben['Schiefer']=(-1,(.05,.10,.20));netz.mat['Schiefer']=moselschiefer.material(bpy,bild)\n",1),
 ("  # Das Spiel sucht flache","  if m=='Schiefer':F=moselschiefer.sichtbar(P,F,g,M)\n  # Das Spiel sucht flache",1),
 ("netz.uv=uv\n","netz.uv=moselschiefer.huelle(uv,M)\n",1),
 ("a=='Stufe2'","a=='Stufe3'",1),("else 'Stufe2'","else 'Stufe3'",1),("obs['Stufe2']","obs['Stufe3']",1),
 ("speichern('schmied_s2'","speichern('schmied_s3'",1),
 ("'Schlot','Haustuer'","'Schlot','Schlot2','Haustuer'",1),
 # Beide Gauben sitzen spiegelgleich bei x = +-3,00.
 ("abs(x-M.GAUBE[0])","abs(abs(x)-M.GAUBE[0])",1),
 ("('Anker_Schornstein',(-2.95,1.29,10.65))",f"('Anker_Schornstein',(-2.95,1.29,10.65)),('Anker_Schornstein2',({X},{-Z},{Y}))",1),
 # Paket 03: Platz 4, zweites Feuer und Blick 3, alle ab Stufe 3.
 ("k not in ('Arbeit_3_Schleifen','Werkstueck_3')","k not in ('Arbeit_3_Schleifen','Werkstueck_3','Arbeit_4_Feinarbeit','Werkstueck_4','Licht_2')",1),
 ("p={'Licht_1':","p={'Arbeit_4_Feinarbeit':(*S.ARBEITER4,.014),'Werkstueck_4':S.WERKSTUECK4,'Licht_2':S.LICHT2,'Licht_1':",1),
 ("  ob.parent=obs['Raum_Lager' if 'Lager' in k","  if k=='Arbeit_4_Feinarbeit':ob.rotation_quaternion=Quaternion((1,0,0,0))\n  if k in ('Arbeit_4_Feinarbeit','Werkstueck_4','Licht_2'):ob['stufe']=3\n  ob.parent=obs['Raum_Lager' if 'Lager' in k",1),
 (" speichern('schmied_s3'"," ob=anker('Blick_Werk_L3',off+S.BLICK3[0],{'blick':True});ob.rotation_mode='QUATERNION';ob.rotation_quaternion=(Vector(S.BLICK3[1])-Vector(S.BLICK3[0])).to_track_quat('Y','Z');ob.parent=obs['Raum_Werk']\n ob=anker('Blick_Lager_L2',off+S.BLICK_STUBE[0],{'blick':True});ob.rotation_mode='QUATERNION';ob.rotation_quaternion=(Vector(S.BLICK_STUBE[1])-Vector(S.BLICK_STUBE[0])).to_track_quat('Y','Z');ob.parent=obs['Raum_Lager']\n speichern('schmied_s3'",1),
 # Geschnitztes Holz (zier_farbe.py): Sculta-Marken, Nahflächen und Eckenfarbe an Schmied_Honig.
 ("  sam[a,g,l].append((P+off,F,netz.uv(P,N,m,g,muster(name)),m))\n","  zier_farbe.anhaengen(sam[a,g,l],name,p.with_suffix('.glb'),P+off,F,netz.uv(P,N,m,g,muster(name)),m)\n",1),
 ("assert zahl==len(teile)\n","assert zahl==len(teile)\nzier_farbe.formen_anhaengen(sam,netz.uv,off)\n",1),
 ("[(p-pivot,f,u,m) for p,f,u,m in arr]","[(p-pivot,*r) for p,*r in arr]",1),
 ("export_tangents=True,export_yup=True)","export_tangents=True,export_yup=True,export_vertex_color='ACTIVE',export_all_vertex_colors=False)",1),
 # Paket 04: die Lehrlingsstube gehört zum Lager.
 ("'Einrichtung_Regale') else 'Raum_Werk'","'Einrichtung_Regale','Einrichtung_Lehrlingsstube') else 'Raum_Werk'",1)]:
 assert text.count(alt)==n,(alt,text.count(alt))
 text=text.replace(alt,neu)
assert S.GAUBE2_X==-S.M.GAUBE[0]
welt={'__name__':'material_s3','__file__':str(s2),'S':S,'moselschiefer':moselschiefer,'zier_farbe':zier_farbe}
exec(compile(text,str(s2),'exec'),welt)
zier_farbe.aufraeumen(welt['aus']/'schmied_s3.glb')
