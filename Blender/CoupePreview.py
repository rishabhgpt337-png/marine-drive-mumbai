import bpy,math
from mathutils import Vector
from pathlib import Path
base=Path(__file__).parent
s=bpy.context.scene
s.render.engine='BLENDER_WORKBENCH'
s.render.resolution_x=920;s.render.resolution_y=530;s.render.resolution_percentage=100
s.display.shading.light='STUDIO';s.display.shading.color_type='MATERIAL'
s.display.shading.show_cavity=True;s.display.shading.cavity_type='BOTH'
s.display.shading.show_backface_culling=True
s.display.shading.show_shadows=False
s.display.shading.show_object_outline=False
s.world=bpy.data.worlds.new("Mist");s.world.color=(.31,.34,.38)
s.view_settings.view_transform='Standard'
s.display.render_aa='FXAA'
for o in bpy.data.objects:
 if o.type=='MESH':
  import bmesh
  m=bmesh.new();m.from_mesh(o.data)
  m.faces.ensure_lookup_table()
  bmesh.ops.delete(m,geom=[f for f in m.faces if o.data.materials[f.material_index].name.startswith('Glass')],context='FACES')
  m.to_mesh(o.data);m.free()
bpy.ops.object.camera_add();c=bpy.context.object;s.camera=c;c.data.clip_start=.02
for n,p,t,f in [('Front',(-3.63,-6.28,2.6),(0,0,.62),48),('Rear',(4.2,6.22,2.31),(0,0,.62),46),('Cockpit',(-.365,.345,1.066),(-.365,-.655,.944),19)]:
 c.location=p;c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler();c.data.lens=f
 s.render.filepath=str(base/('Coupe'+n+'.png'));bpy.ops.render.render(write_still=True)

