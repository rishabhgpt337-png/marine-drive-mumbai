"""Run with blender --background --factory-startup --python build_source.py"""
import bpy, bmesh, json, math
from mathutils import Matrix
from pathlib import Path
root = Path(__file__).resolve().parent
groups = json.loads((root/'templates.json').read_text(encoding='utf8'))
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system='METRIC'
def material(code):
    if code in bpy.data.materials: return bpy.data.materials[code]
    m=bpy.data.materials.new(code)
    m.diffuse_color=(*((x/255)**2.2 for x in bytes.fromhex(code)),1)
    m.roughness=.6
    return m
for name,pos,parts in groups:
    mesh=bpy.data.meshes.new(name)
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    obj.location=pos
    bm=bmesh.new()
    slots={}
    for o in parts:
        m=o['color']
        if m not in slots:
            slots[m]=len(mesh.materials)
            mesh.materials.append(material(m))
        matrix=Matrix.Translation(o['pos']) @ Matrix.Rotation(math.radians(o.get('roll',0)),4,'Y') @ Matrix.Diagonal((*o['size'],1))
        if o['kind']=='box':
            verts=bmesh.ops.create_cube(bm,size=1,matrix=matrix)['verts']
        else:
            verts=bmesh.ops.create_cone(bm,cap_ends=True,segments=16,radius1=.5,radius2=.5,depth=1,matrix=matrix)['verts']
        for v in verts:
            for f in v.link_faces: f.material_index=slots[m]
    bm.normal_update()
    bm.to_mesh(mesh);bm.free()
    mesh.update()
    print(name, len(mesh.vertices),'vertices')
for screen in bpy.data.screens:
    for a in screen.areas:
        if a.type=='VIEW_3D':
            space=a.spaces.active
            space.shading.color_type='MATERIAL'
            space.region_3d.view_distance=46
            space.region_3d.view_location=(7,8,7)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'MarineLines.blend'),compress=True)
