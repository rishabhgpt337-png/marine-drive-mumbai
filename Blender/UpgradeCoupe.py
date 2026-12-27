"""Refine Coupe.blend: seat headlights flush in fenders, add WiperL/WiperR and driver Gloves."""
from pathlib import Path
import shutil, math
import bpy, bmesh
from mathutils import Vector, Euler

base = Path(__file__).resolve().parent
blend = base / "Coupe.blend"
backup = base / "Coupe_pre_upgrade.blend"
if not backup.exists():
    shutil.copy2(blend, backup)

bpy.ops.wm.open_mainfile(filepath=str(backup))
bpy.context.preferences.filepaths.save_version = 0

# 1. Recess front headlight pods flush into the front fender slope
aero = bpy.data.objects["Aero"]
bm = bmesh.new()
bm.from_mesh(aero.data)
for v in bm.verts:
    co = v.co
    if abs(co.x) > 0.52 and -2.16 < co.y < -1.73 and co.z > 0.49:
        # Target fender top line: at y=-2.12 -> z=0.569, at y=-1.82 -> z=0.697
        fender_z = 0.697 + (co.y - (-1.82)) * (-0.128 / -0.30)
        outer_drop = max(0.0, (abs(co.x) - 0.69)) * 0.14
        target_top = fender_z - outer_drop + 0.022
        old_top = 0.785 + (co.y - (-1.82)) * (-0.145 / -0.30)
        dz = target_top - old_top
        co.z += dz
        co.x *= 0.985
        co.y += 0.010
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
bm.to_mesh(aero.data)
bm.free()

# 2. Keep front splitter smooth without clamping corners

# 3. Create WiperL and WiperR if not present
black_mat = next((m for m in bpy.data.materials if m.name.startswith("Black_")), bpy.data.materials[0])
for wname in ("WiperL", "WiperR"):
    if wname in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[wname], do_unlink=True)

def make_wiper(name, pivot_pos, arm_len, blade_len):
    bm = bmesh.new()
    # Pivot boss
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.016, radius2=0.014, depth=0.022)
    # Arm extending left-upward along windshield base (+X, +Y, +Z)
    bmesh.ops.create_cube(bm, size=1.0)
    # Rebuild cleanly with two boxes
    bm.clear()
    # Boss
    ret = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.014)
    # Arm
    arm_verts = []
    def add_box(c, s, rot_euler=(0, 0, 0)):
        m = Euler(rot_euler, "XYZ").to_matrix().to_4x4()
        m.translation = Vector(c)
        bmesh.ops.create_cube(bm, size=1.0, matrix=m @ Vector((1, 1, 1)).to_track_quat('Z','Y').to_matrix().to_4x4() if False else m)
    # Simple vertex box helper
    def box(center, sx, sy, sz, rx=0, ry=0, rz=0):
        rot = Euler((rx, ry, rz), "XYZ").to_matrix()
        pts = [Vector((dx * sx * 0.5, dy * sy * 0.5, dz * sz * 0.5)) for dx in (-1, 1) for dy in (-1, 1) for dz in (-1, 1)]
        vs = [bm.verts.new(Vector(center) + rot @ p) for p in pts]
        faces = [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
        for f in faces:
            bm.faces.new([vs[i] for i in f])
    box((0, 0, 0), 0.024, 0.024, 0.018)
    box((arm_len * 0.5, 0.03, 0.018), arm_len, 0.012, 0.008, ry=-0.06, rz=0.10)
    box((arm_len + blade_len * 0.25, 0.07, 0.028), blade_len, 0.014, 0.012, rx=0.25, rz=0.18)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    mesh = bpy.data.meshes.new(name)
    mesh.materials.append(black_mat)
    bm.to_mesh(mesh)
    bm.free()
    mesh.uv_layers.new(name="UVMap")
    ob = bpy.data.objects.new(name, mesh)
    ob.location = pivot_pos
    ob.rotation_euler = (-0.52, 0.0, 0.0)
    bpy.context.scene.collection.objects.link(ob)

make_wiper("WiperL", (-0.08, -0.78, 0.775), 0.24, 0.44)
make_wiper("WiperR", (-0.48, -0.76, 0.768), 0.22, 0.42)

# 4. Create driver racing Gloves parented to Steering so hands turn with the wheel
if "Gloves" in bpy.data.objects:
    bpy.data.objects.remove(bpy.data.objects["Gloves"], do_unlink=True)

steering = bpy.data.objects["Steering"]
leather_mat = next((m for m in bpy.data.materials if m.name.startswith("Leather_")), black_mat)
stitch_mat = next((m for m in bpy.data.materials if m.name.startswith("Stitch_")), leather_mat)

bm = bmesh.new()
def add_glove_side(sign):
    # In Steering local coords: x = +/-0.156, y = ~0.0, z = ~0.018
    cx = sign * 0.152
    cy = 0.005
    cz = 0.015
    # Palm / knuckle wrap around rim
    for seg, (lx, ly, lz, sx, sy, sz, rx, ry, rz) in enumerate([
        (cx, cy + 0.022, cz - 0.006, 0.040, 0.064, 0.044, 0.18, 0.0, -sign * 0.15),   # palm + cuff
        (cx - sign * 0.015, cy + 0.095, cz - 0.042, 0.048, 0.115, 0.046, 0.34, 0.0, -sign * 0.24),  # wrist/forearm
        (cx + sign * 0.010, cy - 0.016, cz + 0.012, 0.036, 0.036, 0.038, -0.22, 0.0, 0.0),  # fingers wrapped front
        (cx - sign * 0.020, cy - 0.006, cz + 0.024, 0.022, 0.034, 0.022, 0.15, sign * 0.3, 0.0),  # thumb
    ]):
        rot = Euler((rx, ry, rz), "XYZ").to_matrix()
        pts = [Vector((dx * sx * 0.5, dy * sy * 0.5, dz * sz * 0.5)) for dx in (-1, 1) for dy in (-1, 1) for dz in (-1, 1)]
        vs = [bm.verts.new(Vector((lx, ly, lz)) + rot @ p) for p in pts]
        faces = [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
        for f in faces:
            face = bm.faces.new([vs[i] for i in f])
            face.material_index = 0
            face.smooth = True
    # Cuff accent band
    rot = Euler((0.28, 0.0, -sign * 0.20), "XYZ").to_matrix()
    pts = [Vector((dx * 0.023, dy * 0.008, dz * 0.024)) for dx in (-1, 1) for dy in (-1, 1) for dz in (-1, 1)]
    vs = [bm.verts.new(Vector((cx - sign * 0.008, cy + 0.052, cz - 0.020)) + rot @ p) for p in pts]
    for f in [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]:
        face = bm.faces.new([vs[i] for i in f])
        face.material_index = 1
        face.smooth = True

add_glove_side(1)
add_glove_side(-1)
bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=1, use_grid_fill=True, smooth=0.65)
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))

gmesh = bpy.data.meshes.new("Gloves")
gmesh.materials.append(leather_mat)
gmesh.materials.append(stitch_mat)
bm.to_mesh(gmesh)
bm.free()
gmesh.uv_layers.new(name="UVMap")
gob = bpy.data.objects.new("Gloves", gmesh)
gob.parent = steering
bpy.context.scene.collection.objects.link(gob)

bpy.ops.wm.save_as_mainfile(filepath=str(blend))
print("Saved upgraded Coupe.blend")
