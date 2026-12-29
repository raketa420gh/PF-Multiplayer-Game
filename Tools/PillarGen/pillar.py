"""Broken pieces of the ready StonePillar model: stumps and fallen shafts with a ragged break, 3 LODs each, on the pillar's own UVs and maps.
blender --background --factory-startup --python Tools/PillarGen/pillar.py -- <StonePillar.fbx> <out folder>
Pieces stand on z = 0 in metres, a fallen one is laid down along Y by the Unity builder."""
import bpy, bmesh, sys, os
import numpy as np
from mathutils import Vector, noise

SOURCE, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
HEIGHT = 6.0
ROUGH = 0.16
LODS = (1.0, 0.35, 0.1)
# name: (from, to, is the lower end broken, is the upper end broken)
PIECES = {
    "PillarStumpLow": (0.0, 1.4, False, True),
    "PillarStumpMid": (0.0, 2.2, False, True),
    "PillarStumpHigh": (0.0, 3.0, False, True),
    "PillarFallenTop": (2.6, 6.0, True, False),
    "PillarFallenLong": (1.1, 6.0, True, False),
    "PillarFallenShaft": (1.6, 4.8, True, True),
}


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def load():
    bpy.ops.import_scene.fbx(filepath=SOURCE)
    parts = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    if len(parts) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    co = np.array([v.co[:] for v in o.data.vertices])
    lo, hi = co.min(0), co.max(0)
    axis = int(np.argmax(hi - lo))
    if axis != 2:
        o.data.transform(__import__("mathutils").Matrix.Rotation(np.pi / 2, 4, "X" if axis == 1 else "Y"))
        co = np.array([v.co[:] for v in o.data.vertices])
        lo, hi = co.min(0), co.max(0)
    k = HEIGHT / (hi[2] - lo[2])
    for v in o.data.vertices:
        v.co = Vector(((v.co.x - (lo[0] + hi[0]) / 2) * k, (v.co.y - (lo[1] + hi[1]) / 2) * k, (v.co.z - lo[2]) * k))
    return o


def rough(x, y, seed):
    p = Vector((x * 1.7 + seed, y * 1.7 - seed, seed))
    return ROUGH * (noise.noise(p) * 1.4 + noise.noise(p * 3.1) * 0.6 + noise.noise(p * 8) * 0.22) + 0.16 * (x * np.cos(seed) + y * np.sin(seed))


def cutter(z, up, seed):
    """Box beyond the break; its face towards the piece is the ragged surface."""
    n, half = 40, 1.2
    bm = bmesh.new()
    grid = [[bm.verts.new((-half + 2 * half * i / n, -half + 2 * half * j / n, 0)) for j in range(n + 1)] for i in range(n + 1)]
    for row in grid:
        for v in row:
            v.co.z = z + rough(v.co.x, v.co.y, seed)
    far = z + (8 if up else -8)
    flat = [[bm.verts.new((v.co.x, v.co.y, far)) for v in row] for row in grid]
    for i in range(n):
        for j in range(n):
            bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
            bm.faces.new((flat[i][j], flat[i][j + 1], flat[i + 1][j + 1], flat[i + 1][j]))
    for a in range(n):
        for p, q in (((a, 0), (a + 1, 0)), ((a + 1, n), (a, n)), ((0, a + 1), (0, a)), ((n, a), (n, a + 1))):
            bm.faces.new((grid[p[0]][p[1]], flat[p[0]][p[1]], flat[q[0]][q[1]], grid[q[0]][q[1]]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("cutter")
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("cutter", mesh)
    bpy.context.collection.objects.link(o)
    return o


def patch_uv(mesh, loops_uv):
    """The break has no texture of its own: it takes a plain stretch of a course's face, mapped flat at the pillar's own density."""
    uv = mesh.uv_layers.active.data
    centre, density = loops_uv
    for poly in mesh.polygons:
        if poly.material_index != 1:
            continue
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            uv[li].uv = (centre[0] + co.x * density, centre[1] + co.y * density)
        poly.material_index = 0


def plain_patch(mesh):
    """UV middle of the largest flat stretch of the shaft and its UV-per-metre."""
    uv = mesh.uv_layers.active.data
    best, bins = None, {}
    for poly in mesh.polygons:
        c = poly.center
        if not 1.2 < c.z < 4.6 or abs(poly.normal.x) < 0.95:
            continue
        pts = [uv[li].uv for li in poly.loop_indices]
        cos = [mesh.vertices[mesh.loops[li].vertex_index].co for li in poly.loop_indices]
        area = abs((pts[1] - pts[0]).cross(pts[2] - pts[0])) / 2
        real = ((cos[1] - cos[0]).cross(cos[2] - cos[0])).length / 2
        if real < 1e-6:
            continue
        key = (c.x > 0, round(c.z * 2))
        s = bins.setdefault(key, [0, 0, []])
        s[0] += area
        s[1] += real
        s[2].append((sum((p.x for p in pts)) / len(pts), sum((p.y for p in pts)) / len(pts)))
    s = max(bins.values(), key=lambda b: b[1])
    mid = np.median(np.array(s[2]), axis=0)
    # Half density: the patch must stay inside the shaft's island.
    return (float(mid[0]), float(mid[1])), 0.5 * float(np.sqrt(s[0] / s[1]))


def make(name, spec, index):
    clear()
    o = load()
    low, high, is_low_broken, is_high_broken = spec
    stone = bpy.data.materials.new("Stone")
    o.data.materials.clear()
    o.data.materials.append(stone)
    patch = plain_patch(o.data)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bm.to_mesh(o.data)
    bm.free()
    fracture = bpy.data.materials.new("Break")
    o.data.materials.append(fracture)
    for is_broken, z, up, seed in ((is_low_broken, low, False, index * 3.7 + 1.3), (is_high_broken, high, True, index * 2.9 + 5.1)):
        if not is_broken:
            continue
        # The tips of the break end at the piece's nominal length.
        tool = cutter(z - 0.2 if up else z + 0.2, up, seed)
        tool.data.materials.append(fracture)
        mod = o.modifiers.new("cut", "BOOLEAN")
        mod.operation, mod.solver, mod.object, mod.material_mode = "DIFFERENCE", "EXACT", tool, "TRANSFER"
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier="cut")
        bpy.data.objects.remove(tool)
    slot = {i: m.name.split(".")[0] for i, m in enumerate(o.data.materials) if m}
    for poly in o.data.polygons:
        poly.material_index = 1 if slot.get(poly.material_index) == "Break" else 0
    patch_uv(o.data, patch)
    while len(o.data.materials) > 1:
        o.data.materials.pop(index=len(o.data.materials) - 1)
    zs = [v.co.z for v in o.data.vertices]
    base = min(zs)
    for v in o.data.vertices:
        v.co.z -= base
    for poly in o.data.polygons:
        poly.use_smooth = True
    o.data.set_sharp_from_angle(angle=np.radians(42))
    made = []
    for i, ratio in enumerate(LODS):
        copy = o.copy()
        copy.data = o.data.copy()
        copy.name = copy.data.name = f"{name}_LOD{i}"
        bpy.context.collection.objects.link(copy)
        if ratio < 1:
            mod = copy.modifiers.new("lod", "DECIMATE")
            mod.ratio = ratio
            bpy.context.view_layer.objects.active = copy
            bpy.ops.object.modifier_apply(modifier="lod")
        copy.data.calc_loop_triangles()
        made.append(copy)
    bpy.data.objects.remove(o)
    folder = os.path.join(OUT, name)
    os.makedirs(folder, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, f"{name}.fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False)
    print(name, "height", round(max(zs) - base, 3), "tris", [len(c.data.loop_triangles) for c in made], "patch", patch)


for index, (name, spec) in enumerate({"PillarWhole": (0.0, 6.0, False, False), **PIECES}.items()):
    make(name, spec, index)
