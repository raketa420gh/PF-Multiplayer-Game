"""Builds a set of clothes: one skinned FBX (a mesh per garment, the game's skeleton) and its maps.

blender --background --factory-startup --python Tools/ClothGen/build.py -- <Set|list> <scans folder> <out folder|-> [map size] [preview folder] [front,back,side,pose]

Scans (CC0, Poly Haven, 1K jpg): rough_linen, hessian_380, caban, poly_wool_herringbone, velour_velvet, brown_leather, curly_teddy_natural,
rust_coarse_01 as <name>_col|nor.jpg. An out folder of "-" makes the preview alone. The FBX goes into Unity like the Pauper set
(BattleCharacterBuilder.Pauper.cs)."""
import bpy, os, sys, time
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path += [HERE, os.path.join(os.path.dirname(HERE), "ClothesFit")]
START = time.time()
ARGS = sys.argv[sys.argv.index("--") + 1:]
import cloth
cloth.SCANS["folder"] = ARGS[1]
import numpy as np
import lib, sets, stage

NAME, OUT = ARGS[0], ARGS[2] if ARGS[2] == "-" else os.path.abspath(ARGS[2]).replace("\\", "/")
SIZE = int(ARGS[3]) if len(ARGS) > 3 else 2048
PREVIEW = ARGS[4] if len(ARGS) > 4 else None
VIEWS = ARGS[5].split(",") if len(ARGS) > 5 else ["front", "back", "pose"]

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
rig, body, _ = lib.load_body(lib.BODY)
garments = sets.SETS[NAME]()
ONLY = os.environ.get("ONLY")
if ONLY:
    garments = {k: v for k, v in garments.items() if k in ONLY.split(",")}
patches = [p for parts in garments.values() for p in parts]
for p in patches:
    p.measure()
cloth.pack(patches, SIZE)
images = cloth.bake(patches, SIZE)
print(f"TIME maps {time.time() - START:.0f} s")
folder = PREVIEW or OUT
os.makedirs(folder, exist_ok=True)
if OUT != "-":
    os.makedirs(OUT + "/Textures", exist_ok=True)
paths = [(f"{OUT}/Textures" if OUT != "-" else folder) + f"/{NAME}_{kind}" for kind in ("Color.jpg", "Normal.jpg", "MetallicOcclusionSmoothness.png")]
for image, path in zip(images, paths):
    image.save(path, quality=94)

mat = stage.material(NAME, paths)
# Triangles a garment may take, by the end of its name.
BUDGET = {"Head": 3000, "Chest": 11000, "Hands": 4600, "Legs": 5200, "Feet": 4600}
objects, total = [], 0
for name, parts in garments.items():
    v, f, uv, w = cloth.assemble(parts, SIZE)
    obj = stage.mesh(name, v, f, uv, mat)
    order = np.argsort(-w, 1)[:, :4]
    top = np.take_along_axis(w, order, 1)
    top[top < 0.01] = 0
    top /= top.sum(1, keepdims=True)
    groups = {}
    for i in range(len(v)):
        for b, k in zip(order[i], top[i]):
            if k > 0:
                g = groups.get(b) or groups.setdefault(b, obj.vertex_groups.new(name=cloth.BODY.bones[b]))
                g.add([i], float(k), "REPLACE")
    obj.modifiers.new("Armature", "ARMATURE").object = rig
    obj.parent = rig
    tris = sum(len(p) - 2 for p in f)
    budget = next((b for end, b in BUDGET.items() if name.endswith(end)), 5000)
    if tris > budget:
        mod = obj.modifiers.new("Decimate", "DECIMATE")
        mod.ratio = budget / tris
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        bpy.ops.object.modifier_apply(modifier=mod.name)
        tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    total += tris
    print(f"PIECE {name}: {len(v)} verts, {tris} tris, bounds {v.min(0).round(3)} {v.max(0).round(3)}, nan {int(np.isnan(v).sum())}")
    objects.append(obj)
print(f"SET {NAME}: {total} tris, {time.time() - START:.0f} s")

if OUT != "-":
    stage.export(f"{OUT}/{NAME}.fbx", [rig, *objects])

if PREVIEW:
    stage.setup()
    rig.hide_render = True
    # The game shows no skin under closed clothes: the preview hides none, so what pokes through is seen.

    def pose(on):
        turns = {"upperarm_l": ("Y", 62), "upperarm_r": ("Y", -62), "lowerarm_l": ("Z", -35), "lowerarm_r": ("Z", 35), "thigh_l": ("X", -38), "calf_l": ("X", 40), "thigh_r": ("X", 20),
                 "calf_r": ("X", 25), "spine_02": ("Z", 12)} if on else {}
        for b in rig.pose.bones:
            b.matrix_basis = Matrix()
        for b in rig.pose.bones:
            if b.name in turns:
                axis, angle = turns[b.name]
                bpy.context.view_layer.update()
                head = b.matrix.translation.copy()
                b.matrix = Matrix.Translation(head) @ Matrix.Rotation(np.radians(angle), 4, axis) @ Matrix.Translation(-head) @ b.matrix
        bpy.context.view_layer.update()
    for view in VIEWS:
        kind, _, at = view.partition(":")
        pose(kind in ("pose", "poseback"))
        d, target, wide, res = {"front": ((0.0, -1, 0.06), (0, 0, 0.92), 1.95, (900, 900)), "back": ((0.0, 1, 0.06), (0, 0, 0.92), 1.95, (900, 900)), "side": ((1, -0.35, 0.1), (0, 0, 0.92), 1.95, (900, 900)),
                                "pose": ((-0.6, -1, 0.12), (0, 0, 0.92), 1.95, (700, 900)), "poseback": ((0.7, 1, 0.12), (0, 0, 0.92), 1.95, (700, 900)), "head": ((-0.55, -1, 0.1), (0, 0, 1.6), 0.55, (800, 800)),
                                "chest": ((-0.35, -1, 0.15), (0, 0, 1.25), 0.75, (900, 900)), "legs": ((-0.5, -1, 0.25), (0, 0, 0.35), 0.85, (900, 900)), "hand": ((0.1, -0.8, 1), (0.72, 0, 1.5), 0.5, (800, 800))}[kind]
        stage.shoot(f"{PREVIEW}/{NAME}_{kind}.jpg", d, target, wide, res)
    print(f"TIME preview {time.time() - START:.0f} s")
