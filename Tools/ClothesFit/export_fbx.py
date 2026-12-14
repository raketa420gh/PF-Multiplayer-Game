"""Fitted clothes of a set -> one skinned FBX for Unity. The .blend is only read, never saved.

blender --background --factory-startup <set.blend> --python Tools/ClothesFit/export_fbx.py -- <out.fbx> [<shots folder>]

Only the items whose objects are in the file are exported. Each item is exported as one mesh (left and right halves joined), decimated to its ratio, weights limited to 4 bones.
Unity takes each mesh as it stands in the rest pose and binds it by bone names (BattleCharacterBuilder.Pauper.cs); the model
comes into Unity facing -Z whatever the axes below, the builder turns it round and refuses the file when a bone is not where the
character's is.
"""
import bpy, sys, os

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lib

# Item -> (objects joined into it, share of triangles kept).
ITEMS = {
    "PauperShirt": (("PauperShirt",), 0.66),
    "PauperBreeches": (("PauperBreeches",), 0.68),
    "RawhideBracers": (("RawhideBracer_L", "RawhideBracer_R"), 0.45),
    "BastShoes": (("BastShoe_L", "BastShoe_R"), 0.57),
    "PlayerBraies": (("PlayerBraies",), 0.7),
}

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]
SHOTS = args[1] if len(args) > 1 else None
scene = bpy.context.scene
view = bpy.context.view_layer
rig = bpy.data.objects["Rig"]
rig.hide_set(False)
rig.hide_viewport = False
rig.data.pose_position = "REST"
scene.frame_set(1)


# The file may be saved in Sculpt Mode: operators want Object Mode.
if view.objects.active and view.objects.active.mode != "OBJECT":
    with bpy.context.temp_override(active_object=view.objects.active, object=view.objects.active):
        bpy.ops.object.mode_set(mode="OBJECT")


def active(obj, others=()):
    for o in view.objects:
        o.select_set(False)
    for o in (obj, *others):
        o.select_set(True)
    view.objects.active = obj


made = []
for name, (sources, ratio) in list(ITEMS.items()):
    if sources[0] not in bpy.data.objects:
        del ITEMS[name]
        continue
    copies = []
    for source in sources:
        src = bpy.data.objects[source]
        if tuple(src.location) != (0, 0, 0) or tuple(src.scale) != (1, 1, 1) or tuple(src.rotation_euler) != (0, 0, 0):
            raise RuntimeError(source + " is moved in Object Mode: apply its transform first")
        copy = src.copy()
        copy.data = src.data.copy()
        scene.collection.objects.link(copy)
        src.hide_render = True
        src.hide_set(True)
        copies.append(copy)
    obj = copies[0]
    active(obj, copies[1:])
    if len(copies) > 1:
        bpy.ops.object.join()
    obj.name = obj.data.name = name + "_Export"
    before = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.ratio = ratio
    bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    for p in obj.data.polygons:
        p.use_smooth = True
    loose = sum(1 for v in obj.data.vertices if not v.groups)
    print("EXPORT %-15s tris %5d -> %5d, verts %5d, unweighted %d" % (name, before, sum(len(p.vertices) - 2 for p in obj.data.polygons), len(obj.data.vertices), loose))
    made.append((obj, name))

if SHOTS:
    rig.hide_render = True
    for tag, target, d, ortho in (("front", (0, 0, 0.92), (0, -1, 0), 1.95), ("back", (0, 0, 0.92), (0, 1, 0), 1.95), ("arm", (0.6, 0.05, 1.47), (0.25, -1, 0.5), 0.75),
                                  ("palm", (0.72, 0.05, 1.49), (0, -0.25, -1), 0.42), ("feet", (0, -0.02, 0.2), (0.4, -1, 0.5), 0.7), ("legs", (0, 0.03, 0.6), (0.5, -1, 0.15), 1.1)):
        lib.shot("%s/export_%s.jpg" % (SHOTS, tag), target, 3 if ortho < 1.5 else 5, d, ortho=ortho, res=(1000, 1000))
    cam = bpy.data.objects.get("ShotCam")
    if cam:
        bpy.data.objects.remove(cam)

# The FBX keeps the Unity names; the originals in the file stay as they are.
for obj, name in made:
    obj.name = obj.data.name = name + "_Fbx"
for obj, name in made:
    for source in ITEMS[name][0]:
        if source == name:
            bpy.data.objects[source].name = source + "_Source"
    obj.name = obj.data.name = name
active(rig, [obj for obj, _ in made])
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False,
                         mesh_smooth_type="OFF", axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", path_mode="STRIP", embed_textures=False)
print("EXPORT written", OUT, os.path.getsize(OUT))
