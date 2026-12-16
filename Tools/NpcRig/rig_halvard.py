"""Quartermaster Halvard: the static T-pose of the .blend -> one skinned FBX for Unity. The .blend is only read, never saved.

blender --background --factory-startup <QuartermasterHalvard.blend> --python Tools/NpcRig/rig_halvard.py -- <out.fbx>

The model is open shells (head, upper body, legs, buttons, keys), bone heat fails on it: the weights are solved on a watertight voxel copy
and carried over to the original. The left arm ends in a stump above the elbow: its forearm and hand are bones without a vertex,
there because a humanoid avatar has to have them.
"""
import bpy, bmesh, os, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]
HEIGHT = 1.86
# The file is 1 unit tall and stands off the centre: the middle of the body.
MIDDLE = Vector((0.115, 0.01, 0))
VOXEL = 0.0032

# Joints in units of the file, the character faces -Y, his right hand is at -X.
ARM = [(0.095, 0.045, 0.805), (0.015, 0.038, 0.798), (-0.145, 0.025, 0.778), (-0.268, -0.024, 0.775)]
STUMP = [(0.135, 0.045, 0.805), (0.215, 0.038, 0.798), (0.375, 0.048, 0.767), (0.498, 0.048, 0.767), (0.6, 0.048, 0.767)]
LEG = [(0.06, 0.005, 0.5), (0.02, 0.002, 0.275), (-0.003, 0.018, 0.058), (-0.022, -0.07, 0.015), (-0.028, -0.13, 0.015)]
SPINE = [("Hips", (0.115, 0.015, 0.52)), ("Spine", (0.115, 0.025, 0.575)), ("Chest", (0.115, 0.035, 0.65)), ("UpperChest", (0.115, 0.045, 0.73)),
         ("Neck", (0.115, 0.042, 0.835)), ("Head", (0.115, 0.022, 0.885)), (None, (0.115, 0.02, 1.0))]
# x, y of knuckle, two joints and tip; z is the middle of the finger there.
FINGERS = {
    "Thumb": [(-0.286, -0.077), (-0.298, -0.089), (-0.307, -0.099), (-0.317, -0.112)],
    "Index": [(-0.318, -0.072), (-0.343, -0.082), (-0.357, -0.091), (-0.371, -0.101)],
    "Middle": [(-0.322, -0.060), (-0.352, -0.072), (-0.3715, -0.080), (-0.386, -0.085)],
    "Ring": [(-0.324, -0.046), (-0.353, -0.052), (-0.373, -0.058), (-0.388, -0.063)],
    "Little": [(-0.328, -0.032), (-0.357, -0.0365), (-0.369, -0.0385), (-0.380, -0.041)],
}
JOINTS = ("Proximal", "Intermediate", "Distal")

scene = bpy.context.scene
view = bpy.context.view_layer


def active(obj, *others):
    view.update()
    for o in view.objects:
        o.select_set(False)
    for o in (obj, *others):
        o.select_set(True)
    view.objects.active = obj


def place(p):
    return (Vector(p) - MIDDLE) * HEIGHT


parts = []
for name in ("Halvard_Body", "Halvard_Head"):
    src = bpy.data.objects[name]
    copy = src.copy()
    copy.data = src.data.copy()
    copy.parent = None
    copy.matrix_world = src.matrix_world
    scene.collection.objects.link(copy)
    parts.append(copy)
for o in [o for o in bpy.data.objects if o not in parts]:
    bpy.data.objects.remove(o)
mesh = parts[0]
active(*parts)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.join()
mesh.name = mesh.data.name = "QuartermasterHalvard"
raw = [v.co.copy() for v in mesh.data.vertices]
for v in mesh.data.vertices:
    v.co = place(v.co)


def finger_middle(x, y):
    near = [p.z for p in raw if (p.x - x) ** 2 + (p.y - y) ** 2 < 0.004 ** 2 and p.z > 0.7]
    return (x, y, (min(near) + max(near)) / 2)


bones = []  # name, parent, head, tail, deforms
for i in range(len(SPINE) - 1):
    bones.append((SPINE[i][0], SPINE[i - 1][0] if i else None, SPINE[i][1], SPINE[i + 1][1], True))
for side, chain in (("Right", ARM), ("Left", STUMP)):
    tail = tuple(Vector(chain[3]) + Vector((-0.05, -0.02, 0))) if side == "Right" else chain[4]
    for i, name in enumerate(("Shoulder", "UpperArm", "LowerArm", "Hand")):
        bones.append((side + name, "UpperChest" if i == 0 else bones[-1][0], chain[i], (*chain, tail)[i + 1] if i < 3 else tail, side == "Right" or i < 2))
for name, points in FINGERS.items():
    points = [finger_middle(*p) for p in points]
    for i, joint in enumerate(JOINTS):
        bones.append(("Right" + name + joint, "Right" + name + JOINTS[i - 1] if i else "RightHand", points[i], points[i + 1], True))
for side in ("Right", "Left"):
    chain = LEG if side == "Right" else [(2 * MIDDLE.x - x, y, z) for x, y, z in LEG]
    for i, name in enumerate(("UpperLeg", "LowerLeg", "Foot", "Toes")):
        bones.append((side + name, "Hips" if i == 0 else bones[-1][0], chain[i], chain[i + 1], True))

rig = bpy.data.objects.new("Rig", bpy.data.armatures.new("Rig"))
scene.collection.objects.link(rig)
active(rig)
bpy.ops.object.mode_set(mode="EDIT")
for name, parent, head, tail, deforms in bones:
    bone = rig.data.edit_bones.new(name)
    bone.head, bone.tail = place(head), place(tail)
    bone.use_deform = deforms
    if parent:
        bone.parent = rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode="OBJECT")

proxy = mesh.copy()
proxy.data = mesh.data.copy()
scene.collection.objects.link(proxy)
# Open edges would make the remesh drop whole limbs: every hole is capped first.
bm = bmesh.new()
bm.from_mesh(proxy.data)
bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
print("PROXY open edges left", sum(1 for e in bm.edges if e.is_boundary))
bm.to_mesh(proxy.data)
bm.free()
active(proxy)
remesh = proxy.modifiers.new("Remesh", "REMESH")
remesh.mode = "VOXEL"
remesh.voxel_size = VOXEL * HEIGHT
bpy.ops.object.modifier_apply(modifier=remesh.name)
# The insides of the shells have no bone in sight: only the outer skin is solved.
bm = bmesh.new()
bm.from_mesh(proxy.data)
seen, shells = set(), []
for v in bm.verts:
    if v in seen:
        continue
    shell, stack = [], [v]
    seen.add(v)
    while stack:
        a = stack.pop()
        shell.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in seen:
                seen.add(b)
                stack.append(b)
    shells.append(shell)
shells.sort(key=len, reverse=True)
print("PROXY shells", [(len(s), *(tuple(round(f(v.co[k] for v in s), 2) for f in (min, max)) for k in range(3))) for s in shells[:6]])
bmesh.ops.delete(bm, geom=[v for s in shells[1:] for v in s], context="VERTS")
bm.to_mesh(proxy.data)
bm.free()
active(proxy, rig)
view.objects.active = rig
bpy.ops.object.parent_set(type="ARMATURE_AUTO")
print("PROXY verts", len(proxy.data.vertices), "unweighted", sum(1 for v in proxy.data.vertices if not v.groups))

for name, _, _, _, deforms in bones:
    if deforms:
        mesh.vertex_groups.new(name=name)
active(mesh)
transfer = mesh.modifiers.new("Transfer", "DATA_TRANSFER")
transfer.object = proxy
transfer.use_vert_data = True
transfer.data_types_verts = {"VGROUP_WEIGHTS"}
transfer.vert_mapping = "POLYINTERP_NEAREST"
transfer.layers_vgroup_select_src = "ALL"
transfer.layers_vgroup_select_dst = "NAME"
bpy.ops.object.modifier_apply(modifier=transfer.name)
bpy.data.objects.remove(proxy)

# Buttons, buckles, keys and the pouch are stiff: one weight for the whole piece, what hangs on the belt follows the hips.
neighbours = [[] for _ in mesh.data.vertices]
for e in mesh.data.edges:
    a, b = e.vertices
    neighbours[a].append(b)
    neighbours[b].append(a)
done = [False] * len(neighbours)
stiff = belt = 0
for start in range(len(neighbours)):
    if done[start]:
        continue
    piece, stack = [], [start]
    done[start] = True
    while stack:
        a = stack.pop()
        piece.append(a)
        for b in neighbours[a]:
            if not done[b]:
                done[b] = True
                stack.append(b)
    if len(piece) > 1000:
        continue
    low, high = (Vector([f(raw[i][k] for i in piece) for k in range(3)]) for f in (min, max))
    weights = {}
    if high.z < 0.62 and low.z > 0.43:
        weights[mesh.vertex_groups["Hips"].index] = 1.0
        belt += 1
    else:
        for i in piece:
            for g in mesh.data.vertices[i].groups:
                weights[g.group] = weights.get(g.group, 0) + g.weight / len(piece)
        stiff += 1
    for group in mesh.vertex_groups:
        group.remove(piece)
        if weights.get(group.index, 0) > 0.01:
            group.add(piece, weights[group.index], "REPLACE")

active(mesh)
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
print("RIG stiff", stiff, "belt", belt, "verts", len(mesh.data.vertices), "unweighted", sum(1 for v in mesh.data.vertices if not v.groups))
mesh.parent = rig
if not any(m.type == "ARMATURE" for m in mesh.modifiers):
    mesh.modifiers.new("Armature", "ARMATURE").object = rig

active(rig, mesh)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False,
                         mesh_smooth_type="OFF", axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", path_mode="STRIP", embed_textures=False)
print("EXPORT", OUT, os.path.getsize(OUT))
