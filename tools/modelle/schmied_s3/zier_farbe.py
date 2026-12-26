"""Goldschmiede (Stufe 3), Blender-Schritt zur Zier (von material_s3.py eingebunden): Farbmarken der Sculta-Teile auswerten,
die Nahflaechen aus zier_netz.py anhaengen und die Eckenfarbe COLOR_0 an jede Flaeche von Schmied_Honig schreiben und
sonst nirgends. Bisheriges Holz = 1/f, die Zier heller; das Spiel rechnet den Stoff dieser Stufe mit f hoch
(Stadtansicht.Modelle.cs, SchmiedHolzHell; Schmiedmodell.HolzFaktor muss zum Faktor hier passen).
Eintraege der Sammelliste von material_s2.py: (P, F, U, Material[, Farbe je Dreieck oder None])."""
from pathlib import Path
import json,os,sys
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'schmied_s1'/'einbau'))
import netz_5
import zier_netz

FAKTOR=float(os.environ.get('ZIER_F','3.5'))
regeln={};formen=[];_farben={}


def laden(roh):
 d=json.loads((Path(roh)/'zier.json').read_text())
 regeln.update(d['regeln']);formen.extend(d['formen'])


def farben(glb):
 """COLOR_0 (linear) je Knoten eines Sculta-Stapels."""
 if glb not in _farben:
  b=glb.read_bytes();ende=20+int.from_bytes(b[12:16],'little');d=json.loads(b[20:ende]);r={}
  for o in d['nodes']:
   att=d['meshes'][o['mesh']]['primitives'][0]['attributes']
   if 'COLOR_0' not in att:continue
   a=d['accessors'][att['COLOR_0']];v=d['bufferViews'][a['bufferView']]
   k={'VEC3':3,'VEC4':4}[a['type']];typ=np.dtype({5126:'<f4',5123:'<u2',5121:'u1'}[a['componentType']])
   assert v.get('byteStride',k*typ.itemsize)==k*typ.itemsize
   w=np.frombuffer(b,typ,a['count']*k,ende+8+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,k).astype(float)
   r[o['name']]=w[:,:3]/(np.iinfo(typ).max if typ.kind=='u' else 1)
  _farben[glb]=r
 return _farben[glb]


def anhaengen(liste,name,glb,P,F,U,m):
 """Ein Sculta-Teil nach seiner Regel in die Sammelliste."""
 r=regeln.get(name)
 if r is None:
  liste.append((P,F,U,m,np.full(len(F),1/FAKTOR) if m=='Honig' else None));return
 c=farben(glb)[name][F[:,0]]
 if 'vorn' in r:
  n=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]);n/=np.linalg.norm(n,axis=1,keepdims=True)
  vorn=n@np.array(r['vorn'],float)>.9
  F,c=F[vorn],c[vorn]
 blau=(c[:,0]<.02)&(c[:,1]<.02)&(c[:,2]>.98)
 magenta=(c[:,0]>.98)&(c[:,1]<.02)&(c[:,2]>.98)
 grau=(abs(c[:,0]-c[:,1])<.01)&(abs(c[:,1]-c[:,2])<.01)
 assert (blau|magenta|grau).all(),(name,c[~(blau|magenta|grau)][:5])
 wert=np.where(magenta,1/FAKTOR,c[:,0])
 if r['regel']=='farbe':
  assert not blau.any(),name
  _teil(liste,P,F,U,'Honig',wert)
 else:
  assert r['regel']=='marke' and m=='Eiche',(name,r,m)
  _teil(liste,P,F[blau],U,m,None)
  _teil(liste,P,F[~blau],U,'Honig',wert[~blau])


def _teil(liste,P,F,U,m,farbe):
 if not len(F):return
 genutzt,F=np.unique(F,return_inverse=True)
 liste.append((P[genutzt],F.reshape(-1,3),U[genutzt],m,farbe))


def formen_anhaengen(sam,uv,off):
 """Die Nahflaechen und das Fernband aus zier_netz.py."""
 for i,((a,g,l),netze) in enumerate(zier_netz.bauen(formen)):
  for m,P,N,F,C in zier_netz.felder(netze):
   farbe=None if C is None else np.where(C<0,1/FAKTOR,C)
   sam[a,g,l].append((P+off,F,uv(P,N,m,g,500+i),m,farbe))


_netz=netz_5.netz
def netz_farbig(name,arr):
 ob=_netz(name,[e[:4] for e in arr])
 if any(e[3]=='Honig' for e in arr):
  w=[]
  for e in arr:
   c=e[4] if len(e)>4 else None
   if c is None:c=np.full(len(e[1]),1/FAKTOR if e[3]=='Honig' else 1.0)
   w.append(c)
  w=np.repeat(np.concatenate(w),3)
  assert len(w)==len(ob.data.loops),name
  rgba=np.ones((len(w),4),'f');rgba[:,:3]=w[:,None]
  ebene=ob.data.color_attributes.new('Zierfarbe','FLOAT_COLOR','CORNER')
  ebene.data.foreach_set('color',rgba.ravel())
  ob.data.color_attributes.active_color_index=ob.data.color_attributes.find('Zierfarbe')
  ob.data.color_attributes.render_color_index=ob.data.color_attributes.find('Zierfarbe')
 return ob
netz_5.netz=netz_farbig


def aufraeumen(datei):
 """COLOR_0 bleibt nur an Schmied_Honig; unbenutzte Speicherbereiche entfallen."""
 b=datei.read_bytes();n=int.from_bytes(b[12:16],'little');d=json.loads(b[20:20+n]);binaer=b[20+n+8:]
 assert len(d['buffers'])==1 and not d.get('skins') and not d.get('animations')
 honig=0
 for mesh in d['meshes']:
  for p in mesh['primitives']:
   assert not p.get('targets')
   if d['materials'][p['material']]['name']=='Schmied_Honig':
    assert 'COLOR_0' in p['attributes'],mesh['name'];honig+=1
   else:p['attributes'].pop('COLOR_0',None)
 alle=[p for mesh in d['meshes'] for p in mesh['primitives']]
 genutzt=sorted({i for p in alle for i in (p['indices'],*p['attributes'].values())})
 neu={a:i for i,a in enumerate(genutzt)}
 for p in alle:
  p['indices']=neu[p['indices']];p['attributes']={k:neu[v] for k,v in p['attributes'].items()}
 d['accessors']=[d['accessors'][i] for i in genutzt]
 bilder=[i for i in d.get('images',[]) if 'bufferView' in i]
 sichten=sorted({a['bufferView'] for a in d['accessors']}|{i['bufferView'] for i in bilder})
 nr={s:i for i,s in enumerate(sichten)};daten=bytearray();views=[]
 for s in sichten:
  v=dict(d['bufferViews'][s]);anfang=v.get('byteOffset',0)
  daten+=b'\0'*(-len(daten)%4);v['byteOffset']=len(daten);daten+=binaer[anfang:anfang+v['byteLength']];views.append(v)
 for x in [*d['accessors'],*bilder]:x['bufferView']=nr[x['bufferView']]
 d['bufferViews']=views;d['buffers'][0]['byteLength']=len(daten);daten+=b'\0'*(-len(daten)%4)
 js=json.dumps(d,separators=(',',':')).encode();js+=b' '*(-len(js)%4)
 datei.write_bytes(b'glTF'+(2).to_bytes(4,'little')+(12+8+len(js)+8+len(daten)).to_bytes(4,'little')
  +len(js).to_bytes(4,'little')+b'JSON'+js+len(daten).to_bytes(4,'little')+b'BIN\0'+bytes(daten))
 print('Eckenfarbe an',honig,'Holzflaechen, Faktor',FAKTOR)
