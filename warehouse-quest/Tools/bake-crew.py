"""Bake the CC0 Standard glTF meshes without shipping the source textures or skeleton.
Blender 3.4.1 -b --factory-startup -P Tools/bake-crew.py -- path/to/extracted/kit
"""
import json, numpy as np
from pathlib import Path
def read(f):
 d=json.loads(f.read_text()); buf=f.with_suffix('.bin').read_bytes()
 def array(idx):
  a=d['accessors'][idx]; v=d['bufferViews'][a['bufferView']]
  return np.frombuffer(buf,{5123:'<u2',5121:'u1',5126:'f4',5125:'<u4'}[a['componentType']],count=a['count']*{'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']],offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(a['count'],-1)
 for n in d['nodes']:
  if 'mesh' not in n:continue
  m=d['meshes'][n['mesh']]['primitives'][0]
  p=array(m['attributes']['POSITION'])
  if 'matrix' in n:
   mat=np.array(n['matrix']).reshape(4,4).T;p=p@mat[:3,:3].T+mat[:3,3]
  yield p,array(m['attributes']['TEXCOORD_0']),array(m['indices']).reshape(-1,3)

import bpy,sys,struct
from mathutils.kdtree import KDTree

root=Path(sys.argv[-1])
dest=Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'Crew'
dest.mkdir(exist_ok=True)
def source(name):
 return next(root.rglob(name))

def sample(image,uv):
 img=bpy.data.images.load(str(source(image)),check_existing=True)
 img.colorspace_settings.name='Non-Color'
 w,h=img.size
 px=np.empty(w*h*4,dtype=np.float32)
 img.pixels.foreach_get(px)
 xy=(np.clip(uv,0,.99999)*[w,h]).astype(int)
 return px.reshape(h,w,4)[h-1-xy[:,1],xy[:,0],:3]*255

def simplify(p,t,c,budget):
 ids,t=np.unique(t.ravel(),return_inverse=True)
 p=p[ids];c=c[ids];t=t.reshape(-1,3)
 if len(t)<=budget:return p,t,c
 mesh=bpy.data.meshes.new('section')
 mesh.from_pydata(p.tolist(),[],t.tolist())
 ob=bpy.data.objects.new('section',mesh)
 bpy.context.collection.objects.link(ob)
 mod=ob.modifiers.new('Reduce','DECIMATE')
 mod.ratio=budget/len(t)
 mod.use_collapse_triangulate=True
 reduced=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
 tree=KDTree(len(p))
 for i,pt in enumerate(p):tree.insert(pt,i)
 tree.balance()
 pts=np.array([v.co[:] for v in reduced.vertices])
 faces=np.array([poly.vertices[:] for poly in reduced.polygons])
 rgb=c[[tree.find(pt)[1] for pt in pts]]
 return pts,faces,rgb

def save(name,parts):
 with (dest/(name+'.bytes')).open('wb') as f:
  for p,t,c in parts:
   print(name,len(p),len(t),np.round(p.min(0),3),np.round(p.max(0),3))
   f.write(struct.pack('<ii',len(p),t.size))
   for pt,rgb in zip(p,c):f.write(struct.pack('<fffBBB',*pt,*np.clip(rgb,0,255).astype('u1')))
   f.write(t.astype('<u2').tobytes())

def head(female,beard,name):
 model='Superhero_'+('Female' if female else 'Male')
 brows,eyes,skin=list(read(source(model+'_FullBody.gltf')))
 parts=[]
 def add(obj,budget,colour=None,texture=None,cut=0,hair=False):
  p,uv,t=obj
  p=p.copy()
  if hair and female:
   p=p[:,[0,2,1]]*[.01,-.01,.01]
  c=sample(texture,uv) if texture else np.tile(colour,(len(p),1))
  if obj is skin:
   c=c*([.81,.71,.66] if beard else [1.24,1.21,1.16] if not female else [1.22,1.21,1.23])
  p[:,1]-=1.656 if female else 1.699
  p[:,2]+=.006
  if cut:
   # Pull the back of the neck inside the collar as the head nods.
   t=t[(p[t,1].min(axis=1)>cut)&(abs(p[t,0]).max(axis=1)<.105)]
   blend=np.clip((-p[:,1]-.055)/.062,0,1)*np.clip((.061-p[:,2])/.054,0,1)
   p[:,2]+=blend*(.006-.72*p[:,2])
   p[:,0]*=1-blend*.52
  p*=.97
  parts.append(simplify(p,t,c,budget))
 add(skin,1750,texture='T_'+model+('_Dark_BaseColor.png' if female else '_Dark.png'),cut=-.132)
 add(eyes,540,texture='T_Eye_Brown.png')
 tint=[54,39,32] if not beard else [34,27,26]
 add(brows,160,tint)
 add(next(read(source('Hair_BuzzedFemale.gltf' if female else 'Hair_Buzzed.gltf'))),300,tint,hair=True)
 if beard:add(next(read(source('Hair_Beard.gltf'))),380,tint)
 points,faces,colors=[],[],[];count=0
 for p,t,c in parts:
  points.extend(p);faces.extend(t+count);colors.extend(c);count+=len(p)
 save(name,[(np.array(points),np.array(faces),np.array(colors))])

# Take real cross-sections of the base limbs, tailored to the lengths of
# the existing control rig. Fill out thin sections to leave room for clothing.
def clothing(female,name):
 model='Superhero_'+('Female' if female else 'Male')
 p,_,t=list(read(source(model+'_FullBody.gltf')))[-1]
 def limb(arm,rings):
  axis=0 if arm else 1
  faces=p[t]
  faces=faces[faces[:,:,1].min(1)>1.20] if arm else faces[faces[:,:,0].mean(1)>.002]
  edges=np.vstack([faces[:,[i,(i+1)%3]] for i in range(3)])
  points=[];indices=[];steps=12
  for height,cut,width,depth in rings:
   a,b=edges[(edges[:,0,axis]<cut)!=(edges[:,1,axis]<cut)].transpose(1,0,2)
   q=a+(b-a)*((cut-a[:,axis])/(b[:,axis]-a[:,axis]))[:,None]
   outline=q[:,[1-axis,2]]
   centre=(outline.max(0)+outline.min(0))/2
   span=np.ptp(outline,axis=0)
   outline=(outline-centre)*2/span
   theta=np.arctan2(outline[:,1],outline[:,0])
   order=np.argsort(theta)
   angle=np.arange(steps)*2*np.pi/steps
   sampled=np.array([np.interp(angle,theta[order],dim[order],period=2*np.pi) for dim in outline.T]).T
   circle=np.stack([np.cos(angle),np.sin(angle)],axis=1)
   # Fade the shoulder cap and keep the reflectors flush on slimmer sleeves.
   shape=np.maximum(span*.38+[width*.62,depth*.62],[width*.90,depth*.90])
   if arm and height<0:shape=np.array([width,depth])
   fitted=(.56*sampled+.44*circle)*shape*.5
   base=len(points)
   for x,z in fitted:points.append([x,height,z])
   if base:
    for k in range(steps):
     i=base+k;j=base+(k+1)%steps
     indices.extend([(i-steps,i,j),(i-steps,j,j-steps)])
  for k in range(1,steps-1):
   indices.extend([(0,k,k+1),(base,base+k+1,base+k)])
  return np.array(points),np.array(indices),np.tile([38,59,76],(len(points),1))
 # (local axial position, source cut, garment width, garment depth)
 scale=.91 if female else 1
 def sleeve(rings):
  return limb(True,[(h,cut*scale,w,d) for h,cut,w,d in rings])
 save(name,[
  limb(False,[(-.05,.855,.17,.2),(.04,.825,.175,.205),(.14,.754,.181,.204),(.24,.655,.18,.19),(.37,.562,.162,.179),(.452,.514,.14,.15)]),
  limb(False,[(-.043,.55,.15,.155),(.036,.505,.16,.163),(.138,.404,.152,.161),(.211,.33,.145,.153),(.282,.246,.146,.153),(.386,.159,.149,.153),(.414,.12,.139,.141)]),
  sleeve([(-.062,.23,.018,.021),(-.037,.24,.105,.112),(.014,.25,.17,.17),(.09,.30,.168,.16),(.152,.35,.147,.151),(.227,.401,.145,.153),(.32,.461,.142,.136)]),
  sleeve([(-.045,.436,.125,.13),(.054,.493,.142,.145),(.119,.546,.135,.137),(.191,.59,.127,.123),(.278,.651,.119,.113)])])
head(False,False,'Receiving')
head(True,False,'Picker')
head(False,True,'Dispatch')
clothing(False,'Workwear')
clothing(True,'PickerWorkwear')
