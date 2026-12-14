"""Rough fit of the player's braies (Tripo model in Assets/Game/Models/Armor/PlayerBraies/Source) on the body without the boxers,
saved as a .blend for the hand pass.

  blender --background --factory-startup --python Tools/ClothesFit/fit_braies.py -- <out.blend> [<folder for check renders>]

Refuses to write over an existing .blend: that file holds the hand sculpting.
"""
import bpy, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = ARGS[0]
SHOTS = ARGS[1] if len(ARGS) > 1 else None
SOURCES = PROJECT + "/Assets/Game/Models/Armor/PlayerBraies"
if os.path.exists(OUT):
    sys.exit("Refusing to overwrite %s: it may hold hand edits. Give another name." % OUT)

bpy.ops.wm.read_factory_settings(use_empty=True)
rig, body, joints = load_body(BODY, parts=[p for p in BODY_PARTS if p != "Male_Boxers"], col=collection("Player"))
body_pts = samples(body, 200000)
body_bvh = tree(body)

obj = next(o for o in import_fbx(SOURCES + "/Source/PlayerBraies.fbx") if o.type == "MESH")
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
obj.data.materials.clear()
obj.data.materials.append(material("PlayerBraies", SOURCES + "/Textures/PlayerBraies_Color.jpg", rough=0.85))
obj.name = obj.data.name = "PlayerBraies"
move_to(obj, collection("Braies"))

# Source: hem z=0, crotch ~0.28, top of the waistband 0.94. Body: the crotch is the lowest point between the legs.
crotch = min(p.z for p in body_pts if abs(p.x) < 0.006 and 0.7 < p.z < 1.0)
waist = joints["pelvis"].z + 0.05
zmap = [(0.0, crotch - 0.17), (0.28, crotch - 0.01), (0.94, waist)]
print("crotch %.3f waist %.3f" % (crotch, waist))
pts = samples(obj)
legs = {sg: Profile([Vector((abs(p.x), p.y, p.z)) for p in pts if p.x * sg > 0], 2, 0.0, 0.30, 8, pct=0.02, smooth=1) for sg in (1, -1)}
bleg = Profile(body_pts, 2, crotch - 0.25, crotch + 0.02, 14, mask=lambda p: 0 < p.x < 0.26, smooth=1)
hips_s = Profile(pts, 2, 0.20, 0.95, 12, pct=0.02, smooth=1)
hips_b = Profile(body_pts, 2, crotch - 0.05, waist + 0.03, 12, mask=lambda p: abs(p.x) < 0.26, smooth=1)
for v in obj.data.vertices:
    x, y, z = v.co
    sg = 1 if x >= 0 else -1
    z2 = pmap(z, zmap)
    ease = 0.014 - 0.008 * smoothstep(0.6, 0.94, z)
    sxl, sxh, syl, syh = legs[sg].at(z)
    bxl, bxh, byl, byh = bleg.at(z2)
    kx = ((bxh - bxl) / 2 + ease) / ((sxh - sxl) / 2)
    ky = ((byh - byl) / 2 + ease) / ((syh - syl) / 2)
    leg = (sg * ((bxl + bxh) / 2 + (abs(x) - (sxl + sxh) / 2) * kx), (byl + byh) / 2 + (y - (syl + syh) / 2) * ky, z2)
    sxl, sxh, syl, syh = hips_s.at(z)
    bxl, bxh, byl, byh = hips_b.at(z2)
    kx = ((bxh - bxl) / 2 + ease) / ((sxh - sxl) / 2)
    ky = ((byh - byl) / 2 + ease) / ((syh - syl) / 2)
    hip = ((bxl + bxh) / 2 + (x - (sxl + sxh) / 2) * kx, (byl + byh) / 2 + (y - (syl + syh) / 2) * ky, z2)
    v.co = lerp(leg, hip, smoothstep(0.22, 0.36, z))
for p in obj.data.polygons:
    p.use_smooth = True
obj.data.update()
push_out(obj, body_bvh, 0.004)
lo, hi = bounds([v.co for v in obj.data.vertices])
print("PlayerBraies v=%d (%.3f %.3f %.3f)..(%.3f %.3f %.3f)" % (len(obj.data.vertices), *lo, *hi))
skin(obj, body, rig)

if SHOTS:
    os.makedirs(SHOTS, exist_ok=True)
    rig.hide_render = True
    for tag, d in (("front", (0, -1, 0.1)), ("back", (0, 1, 0.1)), ("side", (1, -0.2, 0.1)), ("q", (0.7, -1, 0.3))):
        shot("%s/braies_%s.jpg" % (SHOTS, tag), (0, 0.03, 0.9), 3, d, ortho=0.75, res=(800, 800))
    bpy.data.objects.remove(bpy.data.objects["ShotCam"])

# The body is only a dummy to fit on: not selectable, and red in Shading > Color > Object so that poke-through shows.
body.hide_select = True
body.color = (0.9, 0.1, 0.05, 1)
rig.hide_set(True)
for o in bpy.data.objects:
    o.select_set(False)
bpy.context.view_layer.objects.active = obj
for block in (bpy.data.materials, bpy.data.images, bpy.data.meshes, bpy.data.cameras):
    for item in list(block):
        if item.users == 0:
            block.remove(item)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT, relative_remap=True)
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_mainfile()
print("SAVED", OUT, os.path.getsize(OUT) // 1024, "KB")
