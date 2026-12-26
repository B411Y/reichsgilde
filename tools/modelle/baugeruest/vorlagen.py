# Baugerüst, Schritt 2: Vorlagen für das Spiel (Station 4). Innenseiten der Stricke weg, Texturkoordinaten in Metern, Kennung in der Scheitelfarbe
# (r: 0 Holz, 0,5 Eisen, 1 Hanf; g: 1, Stirnholz dunkler), kein Material. Aufruf: blender -b -P vorlagen.py -- <ordner> <ziel.glb>
# Reihenfolge und Dreieckszahlen stehen auch in game/scripts/BauGeruestPlan.cs (Dreiecke), der Umriss des Stamms dort in Stamm.
import bpy,bmesh,sys,math,json
from pathlib import Path
from mathutils import Vector as V
W,ZIEL=(Path(p) for p in sys.argv[sys.argv.index("--")+1:][:2])
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(W/"teile.glb")); BAND=json.loads((W/"baender.json").read_text())
teile={}
for o in list(bpy.data.objects):
    if o.type!="MESH": continue
    bm=bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-6); n=o.name; L=None
    if n in BAND:
        L=[(V(p),V(q).normalized()) for p,q in BAND[n]]; L2=[((a[0]+b[0])/2,(a[1]+b[1]).normalized()) for a,b in zip(L,L[1:]+L[:1])]
        weg=[q for q in bm.faces if q.normal.dot(min(L2,key=lambda x:(x[0]-q.calc_center_median()).length)[1])<.6]; bmesh.ops.delete(bm,geom=weg,context="FACES")
        if sum(len(q.verts)-2 for q in bm.faces)!=2*len(L): print("PRUEF Band",n,"falsche Flaechenzahl")
    bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.ensure_lookup_table(); bm.verts.index_update()
    P=[v.co.copy() for v in bm.verts]; F=[tuple(v.index for v in f.verts) for f in bm.faces]; NF=[f.normal.copy() for f in bm.faces]; bm.free(); bpy.data.objects.remove(o)
    ecken=[]    # je Dreieck drei (uv, farbe)
    if L:       # Band: u laengs, v quer; Kennung 1, Raender dunkler
        s=[0]; 
        for a,b in zip(L,L[1:]+L[:1]): s.append(s[-1]+(b[0]-a[0]).length)
        def lage(c):
            i=min(range(len(L)),key=lambda k:(L[k][0]-c).length); t=(L[(i+1)%len(L)][0]-L[i-1][0]).normalized(); return i,(c-L[i][0]).dot(t.cross(L[i][1]).normalized())
        G=[lage(c) for c in P]
        for f in F:
            i=[G[k][0] for k in f]; sp=max(i)-min(i)>2
            ecken.append([((s[-1] if sp and G[k][0]==0 else s[G[k][0]],G[k][1]),(1,1,0,1)) for k in f])
    elif n=="ring_eisen": ecken=[[((P[k].x,P[k].z),(.5,1,0,1)) for k in f] for f in F]
    else:       # Holz: u laengs, v Umfang; Stirnflaechen dunkler
        ax=2 if n=="baum" else 0; q1,q2=(0,1) if ax==2 else (1,2); m=[sum(p[k] for p in P)/len(P) for k in range(3)]
        for f,nn in zip(F,NF):
            if abs(nn[ax])>.9: ecken.append([((P[k][q1],P[k][q2]),(0,.55,0,1)) for k in f]); continue
            w=[math.atan2(P[k][q2]-m[q2],P[k][q1]-m[q1]) for k in f]; w=[x+math.tau if max(w)-min(w)>math.pi and x<0 else x for x in w]
            ecken.append([((P[k][ax],x*.055),(0,1,0,1)) for k,x in zip(f,w)])
    teile[n]=(P,F,ecken)
def dazu(name,quellen,winkel=60):
    p=[];f=[];e=[]
    for n,mat in quellen:
        a,b,c=teile[n]; k=len(p); p+=[mat(x) for x in a]; f+=[tuple(k+i for i in t) for t in b]; e+=c
    me=bpy.data.meshes.new(name); me.from_pydata(p,[],f); uv=me.uv_layers.new(name="UVMap"); co=me.color_attributes.new("Kennung","FLOAT_COLOR","CORNER")
    for t,x in zip(me.polygons,e):
        for l,(u,c) in zip(t.loop_indices,x): uv.data[l].uv=u; co.data[l].color=c
    me.color_attributes.active_color=co; me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(winkel)); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    lo=[min(q[k] for q in p) for k in range(3)]; hi=[max(q[k] for q in p) for k in range(3)]; print("PRUEF",name,len(f),"Dreiecke",[round(x,3) for x in lo],[round(x,3) for x in hi])
I=lambda c:c
for n in("baum","laengs","quer","bohle","stab","stab_fern","bohle_fern"): dazu(n,[(n,I)],30 if n.startswith("bohle") or n=="stab_fern" else 50)
for n in("bund_kreuz","bund_schraeg","bund_leiter"): dazu(n,[(n+"_1",I),(n+"_2",I)])
dazu("bund_quer",[("bund_quer",I)])
dazu("wandhalt",[("bund_wand",I),("ring_eisen",lambda c:V((-c.y,-c.x-.004,c.z+.117)))])
bpy.ops.export_scene.gltf(filepath=str(ZIEL),export_format="GLB",export_yup=True,export_normals=True,export_texcoords=True,export_vertex_color="ACTIVE",export_materials="NONE",export_apply=True)
