"""Export the editable Kestrel coupe from Blender 5.3.
blender -b -t 2 -P Coupe.py -- output.fbx
The existing Coupe.blend is the authoring source. No external dependencies.
"""
from pathlib import Path
import bpy,math,sys
from mathutils import Vector
base=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(base/'Coupe.blend'))
bpy.context.preferences.filepaths.save_version=0
out=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else base.parent/'UnityProject'/'Assets'/'Resources'/'Coupe.fbx'
def patch():
 for n in ('MirrorL','MirrorR','MirrorCenter'):
  m=bpy.data.objects[n].data
  uv=m.uv_layers.active
  w=max(abs(v.co.x) for v in m.vertices);h=max(abs(v.co.z) for v in m.vertices)
  for l in m.loops:
   p=m.vertices[l.vertex_index].co
   uv.data[l.index].uv=(.5-.5*p.x/w,.5+.5*p.z/h)
 if 'ApertureLinings' in bpy.data.objects:return
 verts=[];faces=[];mats=[];tex=[];slots=[]
 def patch_surface(mat,rows,closed=False):
  i0=len(verts);n=len(rows[0])
  if mat not in mats:mats.append(mat)
  for j,row in enumerate(rows):
   for i,(x,y,z) in enumerate(row):
    verts.append((-x,-z,y));tex.append((i/(n-1),j/(len(rows)-1)))
    if j and i:
     k=i0+j*n+i;f=(k-n-1,k-n,k,k-1)
     faces.append(f);slots.append(mats.index(mat))
     if not closed:faces.append(tuple(reversed(f)));slots.append(mats.index(mat))
 for sign in (-1,1):
  for axle in (-1.345,1.325):
   rows=[]
   for i in range(31):
    a=i*math.pi/30;z=axle+.354*math.cos(a);y=.34+.354*math.sin(a)
    rows.append([(sign*t,y,z) for t in (.61,.766,.906)])
   patch_surface('Black',rows)
   for end in (-1,1):
    patch_surface('Carbon',[[(sign*x,.135,axle+end*.363),(sign*x,.36,axle+end*.363)] for x in (.619,.901)])
  # Carbon lower front valance and flared inside of the brake cooling intakes.
  profile=[(0,2.312),(.347,2.299),(.57,2.264),(.731,2.205),(.804,2.116),(.862,1.943),(.891,1.744)]
  patch_surface('Carbon',[[(sign*x,.119,z+.018),(sign*x,.141,z+.019),(sign*x,.202,z-.012),(sign*x,.225,z-.104)] for x,z in profile])
  patch_surface('Paint',[[(sign*x,h,z) for x,z in [(.6,2.279),(.694,2.25),(.772,2.189),(.807,2.092)]] for h in [.183,.302,.386]])
  patch_surface('Leather',[[(sign*x,.745,z),(sign*x,.68,z),(sign*x,.54,z)] for x,z in [(.69,.769),(.735,.543),(.751,.282),(.754,-.621),(.696,-.956)]])
 # The front wing and rear apron fill the underside between side panels.
 for sign in (-1,1):
  patch_surface('Carbon',[[(x*.74,.138,sign*2.28),(x*.749,.308,sign*2.27)] for x in (-1,-.8,-.2,.2,.8,1)])
 # Underside of the windscreen surround.
 patch_surface('Leather',[[(x,.791-.058*x*x,.592),(x,.779-.064*x*x,.785)] for x in [-.81,-.62,0,.62,.81]])
 mesh=bpy.data.meshes.new('ApertureLinings');mesh.from_pydata(verts,[],faces)
 for key in mats:mesh.materials.append(next(m for m in bpy.data.materials if m.name.startswith(key+'_')))
 for face,slot in zip(mesh.polygons,slots):face.material_index=slot
 uv=mesh.uv_layers.new(name='Surface');uv.data.foreach_set('uv',[q for l in mesh.loops for q in tex[l.vertex_index]])
 mesh.update();ob=bpy.data.objects.new(mesh.name,mesh);bpy.context.scene.collection.objects.link(ob)
 bpy.ops.wm.save_as_mainfile(filepath=str(base/'Coupe.blend'))
patch()
bpy.ops.export_scene.fbx(filepath=str(out),apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='OFF')
