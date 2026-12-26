"""Universal dungeon rock: one stone, six different sides (strata, blocks, worn, facets, slab, jagged).
SDF volume -> high poly -> 3 LODs + hull with one UV set -> baked Normal and Mask (R AO, G curvature: 0.5 flat / 1 edge / 0 crevice, B tone, A height).
blender --background --factory-startup --python Tools/RockGen/rock.py -- <out folder> [voxel m] [texture px, 0 = sculpt preview only] [.blend to keep]
scipy comes from the system Python (same minor version as Blender's)."""
import bpy, bmesh, sys, os, subprocess, time
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from mathutils import Euler

sys.path.append(subprocess.check_output(["py", "-c", "import scipy,os;print(os.path.dirname(os.path.dirname(scipy.__file__)))"], text=True).strip())
from scipy.ndimage import map_coordinates, gaussian_filter
from scipy.spatial import cKDTree, ConvexHull
import openvdb

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = ARGS[0]
VOXEL = float(ARGS[1]) if len(ARGS) > 1 else 0.004
SIZE = int(ARGS[2]) if len(ARGS) > 2 else 2048
NAME = "DungeonRock"
SEED = 11
EXTENT = np.array([1.12, 0.94, 0.90])
THREADS = max(1, os.cpu_count() - 2)
START = time.time()
LODS = (3000, 900, 260)
RNG = np.random.default_rng(SEED)
LATTICE = RNG.standard_normal((48, 48, 48)).astype(np.float32)


def noise(p, freq, shift=0.0):
    q = (p * freq + shift + 100.0).T
    return map_coordinates(LATTICE, q % 48, order=1, mode="grid-wrap") if freq > 12 else map_coordinates(LATTICE, q % 48, order=3, mode="grid-wrap", prefilter=False)


def fbm(p, freq, octaves, shift=0.0, ridged=False):
    total, amp = 0.0, 1.0
    for i in range(octaves):
        n = noise(p, freq * 2.03 ** i, shift + i * 7.3)
        total = total + amp * ((0.6 - np.abs(n)) if ridged else n)
        amp *= 0.5
    return total


class Cells:
    """Jittered points: nearest cell id, distance to the border, a random tilted plane per cell."""
    def __init__(self, step, metric, squash=(1, 1, 1)):
        self.squash, self.metric = np.array(squash, float), metric
        n = np.ceil((EXTENT + 0.3) * self.squash / step).astype(int)
        grid = np.stack(np.meshgrid(*[np.arange(-k, k + 1) for k in n], indexing="ij"), -1).reshape(-1, 3)
        self.points = (grid + RNG.uniform(-0.42, 0.42, grid.shape)) * step
        self.tree = cKDTree(self.points)
        self.value = RNG.uniform(-1, 1, len(grid))
        self.tilt = RNG.normal(0, 1, grid.shape)
        self.tilt /= np.linalg.norm(self.tilt, axis=1, keepdims=True)

    def __call__(self, p):
        q = p * self.squash
        dist, idx = self.tree.query(q, k=2, p=self.metric)
        i = idx[:, 0]
        return self.value[i], dist[:, 1] - dist[:, 0], np.einsum("ij,ij->i", self.tilt[i], q - self.points[i])


FACETS = Cells(0.42, 2)
CHIPS = Cells(0.15, 2)
BLOCKS = Cells(0.36, np.inf, (1, 0.75, 1.5))
CRACKS = Cells(0.75, 2)
# Blocks lie askew to the world axes, otherwise they read as masonry.
TURN = np.array(Euler((0.50, 0.15, 0.30)).to_matrix())
LAYERS = RNG.uniform(-1, 1, 64)

# Body: normal, distance. The first six are the sides, the rest cut the corners unevenly.
PLANES = np.array([
    (1, 0.10, 0.12, 0.80), (-1, 0.08, 0.10, 0.84), (0.06, 1, 0.12, 0.62), (0.10, -1, 0.08, 0.60), (0.05, -0.04, 1, 0.52), (0.08, 0.12, -1, 0.58),
    (0.8, 0.7, 0.35, 0.86), (0.75, -0.7, 0.1, 0.71), (-0.7, -0.6, 0.5, 0.86), (-0.7, 0.75, -0.2, 0.84), (0.3, 0.6, 0.75, 0.70), (-0.5, 0.2, -0.85, 0.64),
    (0.6, -0.3, -0.75, 0.76), (0.2, -0.7, 0.7, 0.70), (-0.2, -0.75, -0.6, 0.72), (0.5, 0.6, -0.6, 0.78)])
PLANES[:, :3] /= np.linalg.norm(PLANES[:, :3], axis=1, keepdims=True)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def plate(layer, q):
    chunk = np.floor((q[:, 1] + 0.35 * q[:, 0]) / 0.42 + 1.7 * LAYERS[layer % 64]).astype(int)
    return 0.45 * LAYERS[layer % 64] + 0.55 * LAYERS[(layer * 7 + chunk * 13) % 64]


def field(p):
    """Signed distance (metres, negative inside) and tone 0..1."""
    warp = np.stack([noise(p, 1.7, s) for s in (0.0, 13.0, 29.0)], -1)
    q = p + warp * 0.045
    flat = q @ PLANES[:, :3].T - PLANES[:, 3]
    side = p / np.array([0.80, 0.62, 0.55])
    side = side / (np.linalg.norm(side, axis=1, keepdims=True) + 1e-6) + warp * 0.10
    weight = np.exp(9.0 * np.concatenate([side, -side], 1))
    weight /= weight.sum(1, keepdims=True)
    strata, worn, slab, blocks, facets, jagged = weight.T  # +X +Y +Z -X -Y -Z

    # The worn side has soft corners, the others crisp ones.
    soft = 0.018 + 0.10 * worn
    top = flat.max(1)
    share = np.exp(np.clip((flat - top[:, None]) / soft[:, None], -40, 0))
    d = top + soft * np.log(share.sum(1)) - soft * 0.5
    # Relief is read at the body's surface, so it is constant along the normal: no thin shells or floating flakes.
    lift = (share @ PLANES[:, :3]) / share.sum(1)[:, None] * d[:, None]
    p, q = p - lift, q - lift

    fv, fb, ft = FACETS(q)
    cv, cb, ct = CHIPS(q + warp * 0.03)
    bv, bb, bt = BLOCKS((q + warp * 0.07) @ TURN)
    _, kb, _ = CRACKS(p + warp * 0.09)

    # Beds of uneven thickness, each broken along its length into plates of their own depth.
    h = q @ np.array([0.16, 0.13, 0.98])
    s = h / 0.12 + 1.1 * np.sin(h * 9.0 + 0.8) + 0.4 * noise(p, 1.3, 50.0)
    layer = np.floor(s).astype(int)
    f = s - layer
    a, b = plate(layer, q), plate(layer + 1, q)
    shelf = a + (b - a) * step(0.88, 1.0, f)
    groove = np.exp(-((np.minimum(f, 1 - f)) / 0.07) ** 2)

    out = np.zeros(len(p))
    out += strata * (0.085 * shelf - 0.016 * groove + 0.05 * ft)
    out += blocks * (0.115 * bv - 0.022 * np.exp(-(bb / 0.018) ** 2) + 0.16 * bt)
    out += worn * (0.050 * noise(p, 2.6, 5.0) - 0.035 * step(0.5, 1.5, noise(p, 7.0, 9.0)))
    out += facets * (0.44 * ft + 0.05 * fv + 0.06 * ct)
    out += slab * (0.012 * noise(p, 3.0, 3.0) + 0.07 * ct * step(0.55, 0.95, np.linalg.norm(p[:, :2] / (0.8, 0.62), axis=1)) + 0.004 * cv + 0.05 * ft)
    out += jagged * (0.13 * fbm(q * (1, 1, 0.45), 3.2, 3, 21.0, True) + 0.16 * ft - 0.03)
    rough = 1.0 - 0.75 * worn - 0.45 * slab
    out += rough * 0.09 * ct * step(-0.4, 0.8, noise(p, 1.9, 81.0))
    out -= (0.020 + 0.035 * (slab + facets)) * np.exp(-(kb / 0.016) ** 2) * step(-0.7, 0.5, noise(p, 1.5, 71.0))
    out += (0.35 + 0.65 * rough) * 0.0075 * fbm(p, 14.0, 3, 33.0) + 0.0035 * rough * fbm(p, 9.0, 3, 44.0, True)
    out = 0.15 * np.tanh(out / 0.15)
    tone = 0.5 + 0.5 * np.clip(strata * a + blocks * bv + (facets + jagged) * fv + slab * 0.5 * cv + 0.35 * noise(p, 2.2, 61.0), -1, 1)

    return d - out, tone


def volume():
    n = np.ceil(2 * EXTENT / VOXEL).astype(int)
    axes = [(np.arange(k) + 0.5) * VOXEL - e for k, e in zip(n, EXTENT)]
    d = np.full(n, 0.3, np.float32)
    tone = np.full(n, 0.5, np.float32)

    def fill(i0):
        x = axes[0][i0:i0 + 12]
        p = np.stack(np.meshgrid(x, axes[1], axes[2], indexing="ij"), -1).reshape(-1, 3)
        rough = (p @ PLANES[:, :3].T - PLANES[:, 3]).max(1)
        near = np.abs(rough) < 0.36
        slab = np.where(rough > 0, 0.3, -0.3).astype(np.float32)
        t = np.full(len(p), 0.5, np.float32)
        if near.any():
            slab[near], t[near] = field(p[near])
        d[i0:i0 + 12] = slab.reshape(len(x), n[1], n[2])
        tone[i0:i0 + 12] = t.reshape(len(x), n[1], n[2])

    with ThreadPoolExecutor(THREADS) as pool:
        list(pool.map(fill, range(0, n[0], 12)))
    # Cliffs of the relief are jumps of the field: a blur of about a voxel turns their staircase into a clean wall.
    return gaussian_filter(np.clip(d, -4 * VOXEL, 4 * VOXEL), 1.1), tone


def blurred(vol, *radii):
    with ThreadPoolExecutor(THREADS) as pool:
        return list(pool.map(lambda r: gaussian_filter(vol, r / VOXEL, truncate=3), radii))


def sample(vol, verts):
    return map_coordinates(vol, ((verts + EXTENT) / VOXEL - 0.5).T, order=1, mode="nearest")


def make_object(name, verts, faces):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def select(*objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[-1]


def largest_part(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    left, parts = set(bm.verts), []
    while left:
        stack = [left.pop()]
        part = list(stack)
        while stack:
            for e in stack.pop().link_edges:
                for v in e.verts:
                    if v in left:
                        left.remove(v)
                        stack.append(v)
                        part.append(v)
        parts.append(part)
    parts.sort(key=len)
    bmesh.ops.delete(bm, geom=[v for part in parts[:-1] for v in part], context="VERTS")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(obj.data)
    bm.free()


def decimate(source, name, tris):
    obj = source.copy()
    obj.data = source.data.copy()
    obj.name = obj.data.name = name
    bpy.context.collection.objects.link(obj)
    select(obj)
    mod = obj.modifiers.new("d", "DECIMATE")
    mod.ratio = tris / sum(len(f.vertices) - 2 for f in obj.data.polygons)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="d")
    obj.data.polygons.foreach_set("use_smooth", [True] * len(obj.data.polygons))
    return obj


def unwrap(obj):
    """Six charts by the box side a face looks at (majority-smoothed so chart borders stay short)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    box = np.array([0.80, 0.62, 0.55])
    vote = {}
    for f in bm.faces:
        v = np.array(f.normal) * 0.6 + np.array(f.calc_center_median()) / box * 0.7
        vote[f] = np.concatenate([v, -v])
    for _ in range(14):
        vote = {f: vote[f] + sum(vote[g] for e in f.edges for g in e.link_faces if g is not f) for f in bm.faces}
        vote = {f: v / np.linalg.norm(v) for f, v in vote.items()}
    chart = {f: int(np.argmax(v)) for f, v in vote.items()}
    for e in bm.edges:
        e.seam = len({chart[f] for f in e.link_faces}) > 1
    bm.to_mesh(obj.data)
    bm.free()
    select(obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method="MINIMUM_STRETCH", margin=0.004)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.008, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(high, low, kind, name):
    image = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=True, is_data=True)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = image
    mat.node_tree.nodes.active = node
    low.data.materials.clear()
    low.data.materials.append(mat)
    select(high, low)
    bpy.context.scene.cycles.samples = 4
    bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=0.06, max_ray_distance=0.14, margin=16, normal_space="TANGENT")
    pixels = np.empty(SIZE * SIZE * 4, np.float32)
    image.pixels.foreach_get(pixels)
    return pixels.reshape(SIZE, SIZE, 4)


def save(pixels, path):
    image = bpy.data.images.new("out", SIZE, SIZE, alpha=True, is_data=True)
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(np.clip(pixels, 0, 1).astype(np.float32).ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()


bpy.ops.wm.read_factory_settings(use_empty=True)
os.makedirs(OUT + "/Textures", exist_ok=True)
dist, tone = volume()
grid = openvdb.FloatGrid(4 * VOXEL)
grid.copyFromArray(dist)
points, quads = grid.convertToQuads(isovalue=0.0)
verts = (points + 0.5) * VOXEL - EXTENT
print("volume", round(time.time() - START), "s")
high = make_object("High", verts, quads)
largest_part(high)
print("HIGH faces", len(high.data.polygons), "size", tuple(round(v, 3) for v in high.dimensions))

verts = np.empty(len(high.data.vertices) * 3, np.float32)
high.data.vertices.foreach_get("co", verts)
verts = verts.reshape(-1, 3)
solid = np.clip(dist / 0.012, -1, 1)
normals = np.empty(len(verts) * 3, np.float32)
high.data.vertices.foreach_get("normal", normals)
normals = normals.reshape(-1, 3)
fine, edge, crevice, wide = blurred(solid, 0.010, 0.032, 0.05, 0.11)


def spread(value, percent):
    return 0.5 + 0.5 * np.clip(value / np.percentile(np.abs(value), percent), -1, 1)


curve = spread(0.55 * sample(fine, verts) + 0.6 * sample(edge, verts), 96)
relief = spread(sample(wide, verts), 98)
# Occlusion: how much rock stands around a point lifted off the surface, against what a flat wall gives.
near = sample(crevice, verts + normals * 0.035)
far = sample(wide, verts + normals * 0.08)
occlusion = np.clip(1 - 1.5 * np.clip(0.55 - near, 0, 1), 0, 1) * np.clip(1 - 1.1 * np.clip(0.55 - far, 0, 1), 0, 1)
print("AO percentiles", np.percentile(occlusion, (2, 25, 50, 75, 98)).round(2))
data = np.stack([curve, sample(tone, verts), relief, np.ones(len(verts))], -1).astype(np.float32)
attr = high.data.color_attributes.new("Data", "FLOAT_COLOR", "POINT")
attr.data.foreach_set("color", data.ravel())
extra = high.data.color_attributes.new("Occlusion", "FLOAT_COLOR", "POINT")
extra.data.foreach_set("color", np.repeat(occlusion[:, None], 4, 1).astype(np.float32).ravel())
high.data.polygons.foreach_set("use_smooth", [True] * len(high.data.polygons))
mat = bpy.data.materials.new("HighData")
mat.use_nodes = True
nodes, links = mat.node_tree.nodes, mat.node_tree.links
emit, source = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeVertexColor")
source.layer_name = "Data"
links.new(source.outputs["Color"], emit.inputs["Color"])
links.new(emit.outputs[0], next(n for n in nodes if n.type == "OUTPUT_MATERIAL").inputs["Surface"])
high.data.materials.append(mat)

if SIZE == 0:
    bpy.ops.wm.save_as_mainfile(filepath=ARGS[3])
    sys.exit()

lods = [decimate(high, f"{NAME}_LOD0", LODS[0])]
while lods[0].data.color_attributes:
    lods[0].data.color_attributes.remove(lods[0].data.color_attributes[0])
unwrap(lods[0])
for i, tris in enumerate(LODS[1:], 1):
    lods.append(decimate(lods[0], f"{NAME}_LOD{i}", tris))

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.world = bpy.data.worlds.new("w")
scene.view_settings.view_transform = "Standard"
print("meshes", round(time.time() - START), "s")
normal = bake(high, lods[0], "NORMAL", "n")
info = bake(high, lods[0], "EMIT", "d")
source.layer_name = "Occlusion"
ao = bake(high, lods[0], "EMIT", "a")
save(normal, f"{OUT}/Textures/{NAME}_Normal.png")
save(np.dstack([ao[..., 0], info[..., 0], info[..., 1], info[..., 2]]), f"{OUT}/Textures/{NAME}_Mask.png")

co = np.array([v.co for v in lods[1].data.vertices])
hull = ConvexHull(co)
used = np.unique(hull.simplices)
remap = {v: i for i, v in enumerate(used)}
collider = make_object("tmp", co[used], [[remap[v] for v in t] for t in hull.simplices])
largest_part(collider)
if len(collider.data.polygons) > 120:
    collider_low = decimate(collider, f"{NAME}_Collider", 120)
    bpy.data.objects.remove(collider)
    collider = collider_low
collider.name = collider.data.name = f"{NAME}_Collider"
for obj in lods:
    obj.data.materials.clear()
high.hide_set(True)
select(collider, *lods[::-1])
bpy.ops.export_scene.fbx(filepath=f"{OUT}/{NAME}.fbx", use_selection=True, mesh_smooth_type="OFF", use_mesh_modifiers=False, bake_space_transform=True,
                         apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=False, object_types={"MESH"})
print("LOD tris", [len(o.data.polygons) for o in lods], "collider", len(collider.data.polygons))
if len(ARGS) > 3:
    bpy.ops.wm.save_as_mainfile(filepath=ARGS[3])
print("total", round(time.time() - START), "s")
