"""Blender (headless): icon previews of the run.py OBJs framed as DungeonIconBuilder.Render (orthographic, transparent, the long
axis up, seen along the thin axis turned 15/-10 deg, 128 px a cell) -> <NewWeapons>/<Weapon>/icon_preview.png. The game icon itself
is rendered by Build Content from the prefab.
  D:/Soft/Blender/blender.exe --background --factory-startup --python icon.py -- <objDir> <NewWeaponsDir>"""
import bpy, sys, os, math
from mathutils import Vector, Matrix, Quaternion
args = sys.argv[sys.argv.index("--") + 1:]
D, OUT = args[0], args[1]
SIZES = {"Spear": (1, 5), "Halberd": (2, 5), "Falchion": (1, 3), "Quarterstaff": (1, 5)}
SIZES.update({"FellingAxe": (2, 4), "DoubleAxe": (2, 5), "CeremonialStaff": (1, 5), "Bardiche": (2, 5)})
SIZES.update({"Hatchet": (1, 3), "HorsemansAxe": (1, 3), "Warhammer": (1, 3), "KrisDagger": (1, 2), "CastillonDagger": (1, 2)})
SIZES.update({"Longsword": (1, 4), "Rapier": (1, 3), "ShortSword": (1, 3), "Cutlass": (1, 3), "CrystalSword": (1, 3)})
COL = {"Steel": (0.75, 0.77, 0.8, 1), "Iron": (0.35, 0.36, 0.38, 1), "Wood": (0.55, 0.36, 0.2, 1), "DarkWood": (0.3, 0.2, 0.13, 1),
       "Leather": (0.38, 0.24, 0.14, 1), "DarkLeather": (0.18, 0.13, 0.1, 1), "Brass": (0.8, 0.6, 0.3, 1), "Crystal": (0.35, 0.85, 0.72, 1)}
def U2B(v): return Vector((v[0], v[2], v[1]))  # Unity (x,y,z) -> Blender (x,z,y), handedness kept
for name, (w, h) in SIZES.items():
    if not os.path.exists(os.path.join(D, name + ".obj")): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    bpy.ops.wm.obj_import(filepath=os.path.join(D, name + ".obj"), forward_axis='Y', up_axis='Z')
    ob = bpy.context.selected_objects[0]
    ob.scale = (-1, 1, 1)  # file = (-x, z, y) -> (x, z, y)
    bpy.context.view_layer.update()
    for slot in ob.material_slots:
        m = slot.material; m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; key = m.name.split(".")[0]
        b.inputs["Base Color"].default_value = COL.get(key, (1, 0, 1, 1))
        b.inputs["Metallic"].default_value = (0.9 if key in ("Steel", "Brass") else 0.8 if key == "Iron" else 0) * 0.35
        b.inputs["Roughness"].default_value = 0.45
    pts = [ob.matrix_world @ v.co for v in ob.data.vertices]
    # back to Unity axes for the framing
    U = [Vector((p.x, p.z, p.y)) for p in pts]
    lo = Vector([min(p[i] for p in U) for i in range(3)]); hi = Vector([max(p[i] for p in U) for i in range(3)])
    ext = (hi - lo) / 2; cen = (hi + lo) / 2
    thin = 0 if ext.x <= ext.y and ext.x <= ext.z else 1 if ext.y <= ext.z else 2
    along, across = (thin + 1) % 3, (thin + 2) % 3
    if ext[along] < ext[across]: along, across = across, along
    up = along if h >= w else across; side = across if up == along else along
    ax = lambda i: Vector([1.0 if j == i else 0.0 for j in range(3)])
    # Unity's AngleAxis is left-handed: mirror the angle for the right-handed mathutils
    view = Quaternion(ax(up), -math.radians(15)) @ Quaternion(ax(side), math.radians(10)) @ ax(thin)
    upv = ax(up); right = view.cross(upv).normalized()  # camera right in Unity LH terms: cross(up, forward) with forward=-view
    right = upv.cross(-view).normalized()
    hw = hh = 0
    for i in range(8):
        c = Vector([ext[k] * (2 * ((i >> k) & 1) - 1) for k in range(3)])
        hw = max(hw, abs(c.dot(right))); hh = max(hh, abs(c.dot(upv)))
    aspect = w / h; size = max(hh, hw / aspect) * 1.04
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = 2 * size * max(1, aspect)
    pos = U2B(cen + view * 6); fwd = U2B(-view); upb = U2B(upv)
    rot = fwd.to_track_quat('-Z', 'Y'); cam.location = pos
    # align camera up with upb
    fwd = fwd.normalized(); rb = fwd.cross(upb).normalized(); ub = rb.cross(fwd).normalized(); m = Matrix((rb, ub, -fwd)).transposed(); cam.rotation_euler = m.to_euler()
    cam.data.clip_end = 50
    for i, (q, e, col) in enumerate(((Matrix.Rotation(math.radians(30), 3, 'X') @ Matrix.Rotation(math.radians(-35), 3, 'Y'), 3.2, (1, 0.95, 0.85)),
                                     (Matrix.Rotation(math.radians(-15), 3, 'X') @ Matrix.Rotation(math.radians(150), 3, 'Y'), 1.2, (0.6, 0.7, 1)))):
        l = bpy.data.objects.new(f"l{i}", bpy.data.lights.new(f"l{i}", "SUN")); l.data.energy = e; l.data.color = col
        l.rotation_euler = (m @ q).to_euler(); sc.collection.objects.link(l)
    sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.35, 0.4, 1)
    sc.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
    sc.render.resolution_x = 128 * w; sc.render.resolution_y = 128 * h; sc.render.film_transparent = True
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(OUT, name, "icon_preview.png"); bpy.ops.render.render(write_still=True)
    print("icon", name, w, h)
