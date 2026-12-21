"""Blender (headless): renders every <dir>/<Weapon>.obj written by run.py standing up, seen across the flat (the blade's face),
orthographic, with a 10 cm scale bar, to <dir>/<Weapon>.png.
  blender --background --factory-startup --python render.py -- <dir>"""
import bpy, sys, os, glob, math
D = sys.argv[sys.argv.index("--") + 1]
COL = {"Steel": (0.75, 0.77, 0.8, 1), "Iron": (0.35, 0.36, 0.38, 1), "Wood": (0.55, 0.36, 0.2, 1), "DarkWood": (0.3, 0.2, 0.13, 1),
       "Leather": (0.38, 0.24, 0.14, 1), "DarkLeather": (0.18, 0.13, 0.1, 1), "Brass": (0.8, 0.6, 0.3, 1), "Horn": (0.85, 0.8, 0.68, 1), "Yew": (0.7, 0.5, 0.3, 1), "Hide": (0.5, 0.38, 0.26, 1), "Crystal": (0.35, 0.85, 0.72, 1)}
for path in glob.glob(os.path.join(D, "*.obj")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    bpy.ops.wm.obj_import(filepath=path)
    ob = bpy.context.selected_objects[0]
    for slot in ob.material_slots:
        m = slot.material; m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]; key = m.name.split(".")[0]
        b.inputs["Base Color"].default_value = COL.get(key, (1, 0, 1, 1)); b.inputs["Metallic"].default_value = 0.8 if key in ("Steel", "Iron", "Brass") else 0
        b.inputs["Roughness"].default_value = 0.35 if key == "Steel" else 0.6
    zs = [(ob.matrix_world @ v.co).z for v in ob.data.vertices]; lo, hi = min(zs), max(zs); mid = (lo + hi) / 2; L = hi - lo
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = L * 1.08
    cam.location = (3, 0, mid); cam.rotation_euler = (math.pi / 2, 0, math.pi / 2)
    for i, (rot, e) in enumerate((((0.9, 0.3, 1.2), 4), ((-0.6, 0.2, -2.2), 1.5))):
        l = bpy.data.objects.new(f"l{i}", bpy.data.lights.new(f"l{i}", "SUN")); l.data.energy = e; l.rotation_euler = rot; sc.collection.objects.link(l)
    sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.72, 0.66, 1)
    # 10 cm scale bar beside the butt
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -0.12, lo + 0.05)); bar = bpy.context.active_object; bar.scale = (0.01, 0.01, 0.1)
    bm = bpy.data.materials.new("bar"); bm.diffuse_color = (0.8, 0.1, 0.1, 1); bm.use_nodes = True
    bm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.8, 0.1, 0.1, 1); bar.data.materials.append(bm)
    sc.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
    sc.render.resolution_x = 360; sc.render.resolution_y = 1080; sc.render.film_transparent = False
    sc.render.filepath = path[:-4] + ".png"; bpy.ops.render.render(write_still=True)
    print("rendered", sc.render.filepath, f"length {L:.3f}")
