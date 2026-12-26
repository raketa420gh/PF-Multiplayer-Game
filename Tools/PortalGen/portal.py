"""Dressed stone of the doorways between modules: every element is a list of hewn stones and iron plates.
SDF volume -> high poly -> 3 LODs (slot 0 stone, slot 1 iron) with one UV set -> baked Normal and Mask (R AO, G curvature, B tone, A height).
blender --background --factory-startup --python Tools/PortalGen/portal.py -- <element> <out folder> [voxel m] [texture px, 0 = sculpt preview only] [.blend to keep]
Metres, x along the wall, -y out of the wall into the room (wall face at y = 0), z up. scipy comes from the system Python (same minor version as Blender's)."""
import bpy, bmesh, sys, os, subprocess, time, zlib
from concurrent.futures import ThreadPoolExecutor
import numpy as np

sys.path.append(subprocess.check_output(["py", "-c", "import scipy,os;print(os.path.dirname(os.path.dirname(scipy.__file__)))"], text=True).strip())
from scipy.ndimage import map_coordinates, gaussian_filter
from scipy.spatial import cKDTree
import openvdb

ARGS = sys.argv[sys.argv.index("--") + 1:]
NAME, OUT = ARGS[0], ARGS[1]
VOXEL = float(ARGS[2]) if len(ARGS) > 2 else 0.004
SIZE = int(ARGS[3]) if len(ARGS) > 3 else 2048
THREADS = 5
START = time.time()
RNG = np.random.default_rng(zlib.crc32(NAME.encode()))
LATTICE = np.random.default_rng(5).standard_normal((48, 48, 48)).astype(np.float32)
STONE, IRON = 0, 1
JOINT = 0.005
BACK = 0.06
FAR = 0.2


def noise(p, freq, shift=0.0):
    q = (np.asarray(p) * freq + shift + 100.0).T % 48
    return map_coordinates(LATTICE, q, order=1 if freq > 12 else 3, mode="grid-wrap", prefilter=False)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Piece:
    """Convex stone or plate: outward planes n.x = d about its own middle."""
    def __init__(self, center, planes, kind=STONE, soft=0.012, rough=1.0, waist=0.0, half=0.1, tone=None, turn=0.006, cracks=0.35, reach=0.0):
        self.reach = reach
        self.center, self.kind, self.soft, self.rough, self.waist, self.half = np.array(center, float), kind, soft, rough * 1.65, waist, half
        planes = np.array(planes, float)
        self.normals, self.depth = planes[:, :3], planes[:, 3]
        length = np.linalg.norm(self.normals, axis=1)
        self.normals, self.depth = self.normals / length[:, None], self.depth / length
        self.tone = RNG.uniform(-1, 1) if tone is None else tone
        self.shift = RNG.uniform(0, 40, 3)
        # No stone is laid dead true.
        if kind == STONE and turn:
            a, b, c = RNG.normal(0, turn, 3)
            self.normals = self.normals @ np.array([[1, -c, b], [c, 1, -a], [-b, a, 1]])
        self.cracks = cKDTree(RNG.uniform(-1, 1, (7, 3)) * (0.5, 0.3, 0.5)) if RNG.random() < cracks else None

    def bounds(self):
        if self.reach:
            return self.center - self.reach, self.center + self.reach
        points = []
        n, d = self.normals, self.depth
        for i in range(len(d)):
            for j in range(i):
                for k in range(j):
                    m = n[[i, j, k]]
                    if abs(np.linalg.det(m)) > 1e-3:
                        x = np.linalg.solve(m, d[[i, j, k]])
                        if (n @ x - d).max() < 1e-4:
                            points.append(x)
        return np.min(points, 0) + self.center, np.max(points, 0) + self.center

    def field(self, p):
        q = p - self.center
        flat = q @ self.normals.T - self.depth
        top = flat.max(1)
        if self.kind == IRON:
            near = np.exp(np.clip((flat - top[:, None]) / 0.0025, -40, 0)).sum(1)
            return top + 0.0025 * np.log(near) - 0.0012 * noise(p, 13.0) - 0.0012 * noise(p, 5.0), 0.5 + 0.35 * np.clip(noise(p, 3.0, 7.0), -1, 1)
        s = q + self.shift
        # Corners wear unevenly: the rounding itself wanders along an edge.
        soft = self.soft * np.clip(1.0 + 0.7 * noise(s, 4.0), 0.4, 2.4)
        corner = np.log(np.exp(np.clip((flat - top[:, None]) / soft[:, None], -40, 0)).sum(1))
        edge = np.log(np.exp(np.clip((flat - top[:, None]) / 0.03, -40, 0)).sum(1)) / 0.69
        d = top + soft * corner
        r = self.rough
        out = r * (0.0050 * noise(s, 3.1) + 0.0038 * noise(s, 8.0) + 0.0022 * noise(s, 19.0) + 0.0013 * noise(s, 43.0))
        # Pick marks: pits and flat scallops of dressing.
        out -= r * 0.006 * step(0.9, 1.7, noise(s, 14.0, 3.0))
        out -= r * 0.010 * step(0.55, 1.5, noise(s, 5.5, 9.0)) * step(-0.2, 0.6, noise(s, 21.0, 4.0))
        # Spalls bite the edges.
        out -= 0.034 * np.clip(edge, 0, 1.0) * step(0.60, 1.15, noise(s, 6.5, 17.0) + 0.25 * noise(s, 25.0, 2.0)) * step(0.25, 0.7, edge)
        if self.cracks is not None:
            w = q + 0.05 * np.stack([noise(s, 4.0, k) for k in (0.0, 11.0, 23.0)], -1) + 0.008 * noise(s, 24.0)[:, None]
            near, _ = self.cracks.query(w, k=2)
            out -= 0.016 * np.exp(-((near[:, 1] - near[:, 0]) / 0.007) ** 2) * step(-0.5, 0.4, noise(s, 2.5, 31.0))
        # Bounded and slow across the surface, else thin shells break off.
        out = 0.030 * np.tanh(out / 0.030)
        if self.waist:
            out -= self.waist * np.exp(-(q[:, 2] / (0.45 * self.half)) ** 4)
        return d - out, 0.5 + 0.5 * np.clip(0.75 * self.tone + 0.35 * noise(s, 2.5, 5.0), -1, 1)


PIECES = []
RIVETS = []


def box(x0, x1, y0, y1, z0, z1, kind=STONE, gap=JOINT, **kw):
    """Joints open only where stones meet: the faces to the wall run on into it."""
    g = gap if kind == STONE else 0.0
    c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    w, d, h = (x1 - x0) / 2 - g, (y1 - y0) / 2, (z1 - z0) / 2 - g
    PIECES.append(Piece(c, [(1, 0, 0, w), (-1, 0, 0, w), (0, 1, 0, d), (0, -1, 0, d), (0, 0, 1, h), (0, 0, -1, h)], kind, half=h, **kw))


def taper(x0, x1, y, z0, z1, X0, X1, Y, **kw):
    """Course that spreads from (x0..x1, out to y) at the bottom to (X0..X1, out to Y) at the top; swaps to a splayed base when X is narrower."""
    z, h = (z0 + z1) / 2, (z1 - z0) / 2 - JOINT
    cx, wide, k = (x0 + x1 + X0 + X1) / 4, (x1 - x0 + X1 - X0) / 4 - JOINT, ((X1 - X0) - (x1 - x0)) / 2 / (z1 - z0)
    out, m = (y + Y) / 2, (Y - y) / (z1 - z0)
    PIECES.append(Piece((cx, 0, z), [(1, 0, -k, wide), (-1, 0, -k, wide), (0, 1, 0, BACK), (0, -1, -m, out), (0, 0, 1, h), (0, 0, -1, h)], half=h, **kw))


def core(x0, x1, y, z0, z1):
    """Mortar behind the joints."""
    box(x0, x1, -y, BACK, z0, z1, gap=0.0, rough=1.2, soft=0.006, tone=-0.7, turn=0, cracks=0)


def rivet(x, y, z, axis=1, r=0.025):
    r *= 1.2
    RIVETS.append(((x, y, z), axis, r))
    planes = []
    a = np.arange(8) * np.pi / 4 + 0.2
    u, v = [(1, 2), (0, 2), (0, 1)][axis]
    for tilt, depth in ((0.0, r), (0.9, r * 0.80), (1.5, r * 0.62)):
        for t in a:
            for sign in (1, -1):
                n = np.zeros(3)
                n[u], n[v], n[axis] = np.cos(t), np.sin(t), sign * tilt
                planes.append((*n, depth * np.hypot(1, tilt)))
    planes += [(*np.eye(3)[axis], r * 0.75), (*-np.eye(3)[axis], r * 0.75)]
    PIECES.append(Piece((x, y, z), planes, IRON, reach=r * 1.6))


def split(a, b, count, jitter=0.12):
    cuts = np.linspace(a, b, count + 1)
    cuts[1:-1] += RNG.uniform(-jitter, jitter, count - 1) * (b - a) / count
    return list(zip(cuts[:-1], cuts[1:]))


def band(x0, x1, y, z, h, columns):
    """Iron strap round three sides of a pier, riveted."""
    t = 0.013
    box(x0 - t, x1 + t, -y - t, BACK, z - h / 2, z + h / 2, IRON)
    for x in columns:
        rivet(x, -y - t, z)
    for x in (x0 - t, x1 + t):
        rivet(x, -y * 0.45, z, 0)


def portal_frame():
    """Surround of the corridor's mouth 1.8 x 2.8 m: inner jambs with cut corners, outer piers, a strapped lintel."""
    for s in (-1, 1):
        def bx(a, b, *rest, **kw):
            box(min(s * a, s * b), max(s * a, s * b), *rest, **kw)
        core(*sorted((s * 0.925, s * 1.42)), 0.09, 0.02, 3.0)
        for z0, z1 in [(0.0, 0.40)] + split(0.40, 2.40, 4):
            bx(0.905, 1.12, -0.13, BACK, z0, z1)
        bx(1.07, 1.53, -0.30, BACK, 0.0, 0.42, soft=0.016)
        core(*sorted((s * 1.13, s * 1.45)), 0.215, 0.38, 3.0)
        for z0, z1 in split(0.42, 2.97, 5):
            if RNG.random() < 0.45:
                bx(1.105, 1.475, -0.24, BACK, z0, z1)
            else:
                m = RNG.uniform(1.23, 1.35)
                bx(1.105, m, -0.24, BACK, z0, z1)
                bx(m, 1.475, -0.235, BACK, z0, z1)
        # The cut corner: one stone from the jamb to the head, its face at 45 degrees.
        cx, cz = s * 0.83, 2.69
        PIECES.append(Piece((cx, 0, cz), [(s, 0, 0, 0.285), (0, 0, 1, 0.29), (0, 0, -1, 0.29), (-s, 0, 0, 0.29), (-s, 0, -1, 0.155 * 2 ** 0.5 * 1.0), (0, -1, 0, 0.135), (0, 1, 0, BACK)], half=0.29, cracks=1.0))
        for z in (0.86, 1.92):
            band(*sorted((s * 1.105, s * 1.475)), 0.24, z, 0.085, (s * 1.16, s * 1.29, s * 1.42))
        # Straps over the lintel.
        x = s * 0.80
        box(x - 0.055, x + 0.055, -0.325, BACK, 2.90, 3.435, IRON)
        for z in (2.955, 3.17, 3.36):
            rivet(x, -0.325, z, r=0.028)
        # Iron lining of the mouth and its flange.
        lining = [(0.868, 0.900, 0.0, 2.44)]
        for a, b, z0, z1 in lining:
            bx(a, b, -0.075, 0.12, z0, z1, IRON)
            bx(a, b + 0.045, -0.147, -0.10, z0, z1, IRON)
        for z in np.arange(0.18, 2.4, 0.31):
            rivet(s * 0.905, -0.147, z, r=0.019)
        for y0, y1, wide in ((-0.075, 0.12, 0.022), (-0.150, -0.10, 0.045)):
            PIECES.append(Piece((s * 0.715, (y0 + y1) / 2, 2.625), [(s, 0, 1, wide * 1.414), (-s, 0, -1, 0.012 * 1.414), (s, 0, 0, 0.17), (-s, 0, 0, 0.19), (0, 0, 1, 0.185), (0, 0, -1, 0.19), (0, 1, 0, (y1 - y0) / 2), (0, -1, 0, (y1 - y0) / 2)], IRON))
        rivet(s * 0.66, -0.150, 2.70, r=0.019)
        rivet(s * 0.79, -0.150, 2.57, r=0.019)
    core(-1.0, 1.0, 0.10, 2.83, 3.02)
    for x0, x1 in split(-0.55, 0.55, 2):
        box(x0, x1, -0.135, BACK, 2.79, 2.985)
    box(-0.54, 0.54, -0.075, 0.12, 2.772, 2.80, IRON)
    box(-0.54, 0.54, -0.150, -0.10, 2.772, 2.845, IRON)
    for x in np.linspace(-0.42, 0.42, 4):
        rivet(x, -0.150, 2.81, r=0.019)
    core(-1.5, 1.5, 0.27, 3.0, 3.38)
    for x0, x1 in split(-1.57, 1.57, 4, 0.16):
        box(x0, x1, -0.31, BACK, 2.975, 3.42, soft=0.018, cracks=0.7)


def door_frame():
    """Frame of the leaf halfway along the corridor: opening 1.1 x 2.4 m, both faces alike, the wall face is its middle."""
    global BACK
    BACK = 0.215
    for s in (-1, 1):
        core(*sorted((s * 0.575, s * 0.93)), 0.195, 0.0, 2.80)
        for z0, z1 in split(0.0, 2.40, 5):
            box(*sorted((s * 0.553, s * 0.94)), -0.215, 0.215, z0, z1, rough=0.6, soft=0.008)
        for f in (-1, 1):
            box(*sorted((s * 0.556, s * 0.635)), *sorted((f * 0.19, f * 0.228)), 0.0, 2.485, IRON)
            for z in np.arange(0.15, 2.4, 0.36):
                rivet(s * 0.597, f * 0.228, z, r=0.019)
            for z in (0.55, 1.75):
                box(*sorted((s * 0.60, s * 0.92)), *sorted((f * 0.19, f * 0.226)), z - 0.035, z + 0.035, IRON)
                for x in (0.70, 0.84):
                    rivet(s * x, f * 0.226, z, r=0.020)
    core(-0.93, 0.93, 0.195, 2.42, 2.80)
    for x0, x1 in [(-0.94, -0.33), (-0.33, 0.33), (0.33, 0.94)]:
        box(x0, x1, -0.215, 0.215, 2.405, 2.83, rough=0.7, soft=0.010, cracks=0.6)
    for f in (-1, 1):
        box(-0.635, 0.635, *sorted((f * 0.19, f * 0.228)), 2.41, 2.485, IRON)
        for x in np.linspace(-0.45, 0.45, 4):
            rivet(x, f * 0.228, 2.447, r=0.019)


def pilaster(top, courses, bands):
    """Pier 0.6 m wide of big blocks on a stepped plinth, strapped with iron, under a spreading cap. Its cornice lies on it."""
    def pair(x0, x1, y, z0, z1, **kw):
        if RNG.random() < 0.6:
            m = RNG.uniform(-0.07, 0.07)
            box(x0, m, -y, BACK, z0, z1, **kw)
            box(m, x1, -y + RNG.uniform(0, 0.006), BACK, z0, z1, **kw)
        else:
            box(x0, x1, -y, BACK, z0, z1, **kw)
    core(-0.34, 0.34, 0.36, 0.0, 0.42)
    pair(-0.375, 0.375, 0.39, 0.0, 0.44, soft=0.020)
    pair(-0.345, 0.345, 0.36, 0.44, 0.60, soft=0.018)
    taper(-0.345, 0.345, 0.355, 0.60, 0.74, -0.285, 0.285, 0.29, soft=0.014)
    core(-0.255, 0.255, 0.255, 0.5, top - 0.3)
    neck = top - 0.66
    for z0, z1 in split(0.74, neck, courses):
        pair(-0.28, 0.28, 0.285, z0, z1, soft=0.015)
    box(-0.315, 0.315, -0.32, BACK, neck, neck + 0.10, soft=0.022)
    taper(-0.285, 0.0, 0.29, neck + 0.10, neck + 0.38, -0.385, 0.0, 0.39, soft=0.014)
    PIECES[-1].normals[0], PIECES[-1].depth[0] = np.array([1.0, 0, 0]), 0.0 - PIECES[-1].center[0] - JOINT
    PIECES[-1].normals[1] = np.array([-0.942, 0, -0.336])
    PIECES[-1].depth[1] = 0.335 * 0.942 + PIECES[-1].center[0] * 0.942
    right = Piece((-PIECES[-1].center[0], 0, PIECES[-1].center[2]), np.column_stack([PIECES[-1].normals * (-1, 1, 1), PIECES[-1].depth]), half=0.14, soft=0.014, turn=0)
    PIECES.append(right)
    core(-0.30, 0.30, 0.30, neck + 0.05, top)
    pair(-0.40, 0.40, 0.41, neck + 0.38, top + 0.01, soft=0.016)
    for z in bands:
        band(-0.28, 0.28, 0.287, z, 0.105, (-0.20, 0.0, 0.20))


def cornice():
    """Crown over the doorway from cap to cap, 4.9 m: bead, brackets with a waist, slab. The top is at z = 0."""
    core(-2.42, 2.42, 0.10, -0.62, -0.02)
    for x0, x1 in split(-2.43, 2.43, 5):
        box(x0, x1, -0.21, BACK, -0.64, -0.535, soft=0.022)
    for x0, x1 in split(-2.42, 2.42, 7):
        box(x0, x1, -0.125, BACK, -0.535, -0.17)
    for i in range(8):
        x = (i - 3.5) * 0.385
        box(x - 0.095, x + 0.095, -0.335, BACK, -0.545, -0.17, waist=0.028, soft=0.018, cracks=0.2)
    for x0, x1 in split(-2.45, 2.45, 5):
        box(x0, x1, -0.43, BACK, -0.17, 0.0, soft=0.018, cracks=0.6)


def floor_cornice(ruin):
    """Skirting 3.55 m long: a plinth course under a splayed moulding, the ends square to the next piece."""
    half = 3.55 / 2
    core(-half, half, 0.085, 0.0, 0.31)
    for x0, x1 in split(-half, half, 5, 0.18):
        box(x0, x1, -0.155, BACK, -0.03, 0.215, soft=0.016, gap=0.0035)
    for x0, x1 in split(-half, half, 4, 0.2):
        if ruin and x0 < 0.3 < x1:
            box(x0, x0 + (x1 - x0) * 0.55, -0.10, BACK, 0.215, 0.315, rough=2.2, soft=0.03, cracks=1.0)
            continue
        taper(x0, x1, 0.135, 0.215, 0.345, x0, x1, 0.055, soft=0.012, turn=0.004)


ELEMENTS = {
    "PortalFrame": (portal_frame, (7000, 2200, 550)),
    "PortalDoorFrame": (door_frame, (3200, 1000, 300)),
    "PortalPilasterTall": (lambda: pilaster(5.82, 8, (1.25, 2.35, 3.55, 4.70)), (3600, 1100, 280)),
    "PortalPilasterLow": (lambda: pilaster(4.22, 5, (1.20, 2.15, 3.10)), (3000, 950, 260)),
    "PortalCornice": (cornice, (3600, 1200, 320)),
    "FloorCorniceA": (lambda: floor_cornice(False), (1200, 400, 90)),
    "FloorCorniceB": (lambda: floor_cornice(True), (1200, 400, 90)),
}


def volumes(kind):
    """Union of the pieces of a kind; tone goes with the nearest piece."""
    d, tone = np.full(DIMS, FAR, np.float32), np.full(DIMS, 0.5, np.float32)

    def fill(piece):
        lo, hi = piece.bounds()
        a = np.maximum(((lo - LOW - 0.03) / VOXEL).astype(int), 0)
        b = np.minimum(((hi - LOW + 0.03) / VOXEL).astype(int) + 1, DIMS)
        axes = [LOW[i] + (np.arange(a[i], b[i]) + 0.5) * VOXEL for i in range(3)]
        p = np.stack(np.meshgrid(*axes, indexing="ij"), -1).reshape(-1, 3)
        value, shade = np.empty(len(p), np.float32), np.empty(len(p), np.float32)
        for i in range(0, len(p), 400000):
            part = p[i:i + 400000]
            rough = ((part - piece.center) @ piece.normals.T - piece.depth).max(1)
            near = rough > -0.10
            v, t = np.where(near, FAR, -FAR).astype(np.float32), np.full(len(part), 0.5, np.float32)
            v[near], t[near] = piece.field(part[near])
            value[i:i + 400000], shade[i:i + 400000] = v, t
        return a, b, value.reshape(b - a), shade.reshape(b - a)

    with ThreadPoolExecutor(THREADS) as pool:
        for a, b, value, shade in pool.map(fill, [p for p in PIECES if p.kind == kind]):
            window = tuple(slice(i, j) for i, j in zip(a, b))
            closer = value < d[window]
            d[window] = np.where(closer, value, d[window])
            tone[window] = np.where(closer, shade, tone[window])
    return gaussian_filter(np.clip(d, -4 * VOXEL, 4 * VOXEL), 0.8 if kind == STONE else 0.5), tone


def sample(vol, verts):
    return map_coordinates(vol, ((verts - LOW) / VOXEL - 0.5).T, order=1, mode="nearest")


def select(*objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[-1]


def surface(vol, name, hidden_by):
    """High poly of a volume without what nobody sees: inside the wall and, for iron, inside the stone."""
    grid = openvdb.FloatGrid(4 * VOXEL)
    grid.copyFromArray(vol)
    points, quads = grid.convertToQuads(isovalue=0.0)
    verts = (points + 0.5) * VOXEL + LOW
    # The mouth's lining runs on into the corridor: only what is behind the wall's face and in the stone's own back goes.
    lost = verts[:, 1] > BACK - 0.004 if NAME != "PortalDoorFrame" else np.abs(verts[:, 0]) > 0.905
    lost |= verts[:, 2] < LOW[2] + 0.045
    if hidden_by is not None:
        lost |= sample(hidden_by, verts) < -2.5 * VOXEL
        if NAME == "PortalFrame":
            lost &= ~((verts[:, 1] > BACK - 0.004) & (verts[:, 1] < 0.115))
    quads = quads[~lost[quads].all(1)]
    used = np.unique(quads)
    remap = np.full(len(verts), -1)
    remap[used] = np.arange(len(used))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts[used], [], remap[quads])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    # The grid's faces look inwards.
    centre = np.array([v.co for v in mesh.vertices[:2000]])
    normal = np.array([v.normal for v in mesh.vertices[:2000]])
    if (sample(vol, centre + normal * 2 * VOXEL) - sample(vol, centre - normal * 2 * VOXEL)).mean() < 0:
        mesh.flip_normals()
    return obj


def paint(obj, vol, tone, solids):
    mesh = obj.data
    verts, normals = np.empty(len(mesh.vertices) * 3, np.float32), np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", verts)
    mesh.vertices.foreach_get("normal", normals)
    verts, normals = verts.reshape(-1, 3), normals.reshape(-1, 3)
    solid = np.clip(vol / 0.010, -1, 1)
    fine, edge = gaussian_filter(solid, 0.008 / VOXEL, truncate=3), gaussian_filter(solid, 0.022 / VOXEL, truncate=3)

    def spread(value):
        return 0.5 + 0.5 * np.clip(value / np.percentile(np.abs(value), 95), -1, 1)
    crevice, wide = solids
    near, far = sample(crevice, verts + normals * 0.022), sample(wide, verts + normals * 0.055)
    occlusion = np.clip(1 - 1.4 * np.clip(0.55 - near, 0, 1), 0, 1) * np.clip(1 - 1.0 * np.clip(0.55 - far, 0, 1), 0, 1)
    curve = spread(0.5 * sample(fine, verts) + 0.6 * sample(edge, verts))
    relief = spread(sample(edge, verts))
    for name, channels in (("Data", (curve, sample(tone, verts), relief)), ("Occlusion", (occlusion,) * 3)):
        attr = mesh.color_attributes.new(name, "FLOAT_COLOR", "POINT")
        attr.data.foreach_set("color", np.stack([*channels, np.ones(len(verts))], -1).astype(np.float32).ravel())


def decimate(source, name, tris):
    obj = source.copy()
    obj.data = source.data.copy()
    obj.name = obj.data.name = name
    bpy.context.collection.objects.link(obj)
    select(obj)
    mod = obj.modifiers.new("d", "DECIMATE")
    mod.ratio = min(1.0, tris / sum(len(f.vertices) - 2 for f in obj.data.polygons))
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="d")
    obj.data.polygons.foreach_set("use_smooth", [True] * len(obj.data.polygons))
    return obj


def crumbs(bm):
    """Drops loose bits of a few faces left by the decimation."""
    left = set(bm.faces)
    while left:
        stack = [left.pop()]
        part = list(stack)
        while stack:
            for e in stack.pop().edges:
                for f in e.link_faces:
                    if f in left:
                        left.remove(f)
                        stack.append(f)
                        part.append(f)
        if len(part) < 8:
            bmesh.ops.delete(bm, geom=part, context="FACES")


def domes():
    """Low poly of the rivets, too small to live through the decimation: six-sided caps on the side they are seen from."""
    verts, faces = [], []
    for center, axis, r in RIVETS:
        u, v = [(1, 2), (0, 2), (0, 1)][axis]
        sides = (np.sign(center[axis]) * (-1 if NAME == "PortalFrame" and abs(center[0]) < 1.29 else 1),) if axis == 0 or NAME == "PortalDoorFrame" else (-1,)
        for sign in sides:
            first = len(verts)
            for ring, lift in ((1.02, 0.0), (0.62, 0.74)):
                for k in range(6):
                    p = np.array(center, float)
                    p[u] += ring * r * np.cos(k * np.pi / 3)
                    p[v] += ring * r * np.sin(k * np.pi / 3)
                    p[axis] += sign * lift * r
                    verts.append(p)
            ring = [[first + k, first + (k + 1) % 6, first + 6 + (k + 1) % 6, first + 6 + k] for k in range(6)] + [[first + 6 + k for k in range(6)]]
            probe = np.cross(np.array(verts[first + 7]) - verts[first + 6], np.array(verts[first + 8]) - verts[first + 7])[axis] * sign
            faces += ring if probe > 0 else [f[::-1] for f in ring]
    mesh = bpy.data.meshes.new("Domes")
    mesh.from_pydata(verts, [], faces)
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    obj = bpy.data.objects.new("Domes", mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def shrink_failed(mesh):
    """Slivers the unwrap gave up on keep a default UV as large as the whole square."""
    uv = np.empty(len(mesh.loops) * 2, np.float32)
    mesh.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 3, 2)
    a, b = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    ratio = np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) / np.array([max(f.area, 1e-7) for f in mesh.polygons])
    bad = ratio > 6 * np.median(ratio)
    uv[bad] = uv[bad].mean(1, keepdims=True) + (uv[bad] - uv[bad].mean(1, keepdims=True)) * 1e-3
    mesh.uv_layers.active.data.foreach_set("uv", uv.ravel())
    print("failed charts", int(bad.sum()))


def unwrap(obj):
    """Charts by the axis a face looks along, smoothed over neighbours so that their borders stay short."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=0.0008)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    crumbs(bm)
    vote = {f: np.concatenate([np.array(f.normal), -np.array(f.normal)]) for f in bm.faces}
    vote = {f: np.clip(v, 0, 1) ** 2 * (f.calc_area() + 1e-6) for f, v in vote.items()}
    for _ in range(7):
        vote = {f: vote[f] + 0.35 * sum((vote[g] for e in f.edges for g in e.link_faces if g is not f), np.zeros(6)) for f in bm.faces}
    # Long charts are cut across, otherwise they leave half of the square empty.
    size = np.ptp(np.array([v.co for v in bm.verts]), axis=0)
    axis = int(np.argmax(size))
    chart = {f: int(np.argmax(v)) + 10 * int((f.calc_center_median()[axis] + 50) / 1.18) for f, v in vote.items()}
    for e in bm.edges:
        e.seam = len({chart[f] for f in e.link_faces}) > 1
    bm.to_mesh(obj.data)
    bm.free()
    select(obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=0.002)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    shrink_failed(obj.data)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.pack_islands(margin=0.003, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(high, low, kind, name):
    image = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=True, is_data=True)
    for slot in low.data.materials:
        slot.use_nodes = True
        node = slot.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = image
        slot.node_tree.nodes.active = node
    select(high, low)
    bpy.context.scene.cycles.samples = 4
    bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=0.03, max_ray_distance=0.07, margin=12, normal_space="TANGENT")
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
build, LODS = ELEMENTS[NAME]
build()
corners = np.array([p.bounds() for p in PIECES])
LOW, HIGH = corners[:, 0].min(0) - 0.05, corners[:, 1].max(0) + 0.05
DIMS = np.ceil((HIGH - LOW) / VOXEL).astype(int)
stone, stone_tone = volumes(STONE)
has_iron = any(p.kind == IRON for p in PIECES)
iron, iron_tone = volumes(IRON) if has_iron else (None, None)
print("volume", DIMS, round(time.time() - START), "s", flush=True)
both = np.clip((np.minimum(stone, iron) if has_iron else stone) / 0.010, -1, 1)
solids = gaussian_filter(both, 0.030 / VOXEL, truncate=3), gaussian_filter(both, 0.070 / VOXEL, truncate=3)
parts = [surface(stone, "HighStone", None)]
paint(parts[0], stone, stone_tone, solids)
if has_iron:
    parts.append(surface(iron, "HighIron", stone))
    paint(parts[1], iron, iron_tone, solids)
print("high", [len(o.data.polygons) for o in parts], round(time.time() - START), "s", flush=True)

data = bpy.data.materials.new("HighData")
data.use_nodes = True
nodes, links = data.node_tree.nodes, data.node_tree.links
emit, source = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeVertexColor")
source.layer_name = "Data"
links.new(source.outputs["Color"], emit.inputs["Color"])
links.new(emit.outputs[0], next(n for n in nodes if n.type == "OUTPUT_MATERIAL").inputs["Surface"])
for part in parts:
    part.data.materials.append(data)
if SIZE == 0:
    bpy.ops.wm.save_as_mainfile(filepath=ARGS[4])
    sys.exit()

lows = []
for part, name, share in zip(parts, ("Stone", "Iron"), (0.76, 0.24) if has_iron else (1.0,)):
    low = decimate(part, name, LODS[0] * share)
    while low.data.color_attributes:
        low.data.color_attributes.remove(low.data.color_attributes[0])
    low.data.materials.clear()
    low.data.materials.append(bpy.data.materials.new(name))
    lows.append(low)
if has_iron:
    caps = domes()
    caps.data.materials.append(lows[1].data.materials[0])
    lows[0].data.materials.append(lows[1].data.materials[0])
    select(caps, lows[1], lows[0])
    bpy.ops.object.join()
    select(parts[1], parts[0])
    bpy.ops.object.join()
high, low = parts[0], lows[0]
low.name = low.data.name = f"{NAME}_LOD0"
unwrap(low)
lods = [low] + [decimate(low, f"{NAME}_LOD{i}", tris) for i, tris in enumerate(LODS[1:], 1)]

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.world = bpy.data.worlds.new("w")
scene.view_settings.view_transform = "Standard"
normal = bake(high, low, "NORMAL", "n")
info = bake(high, low, "EMIT", "d")
source.layer_name = "Occlusion"
ao = bake(high, low, "EMIT", "a")
save(normal, f"{OUT}/Textures/{NAME}_Normal.png")
save(np.dstack([ao[..., 0], info[..., 0], info[..., 1], info[..., 2]]), f"{OUT}/Textures/{NAME}_Mask.png")
high.hide_set(True)
select(*lods[::-1])
bpy.ops.export_scene.fbx(filepath=f"{OUT}/{NAME}.fbx", use_selection=True, mesh_smooth_type="OFF", use_mesh_modifiers=False, bake_space_transform=True,
                         apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=False, object_types={"MESH"})
print("LOD tris", [len(o.data.polygons) for o in lods], "size", tuple(round(v, 3) for v in low.dimensions))
if len(ARGS) > 4:
    bpy.ops.wm.save_as_mainfile(filepath=ARGS[4])
print("total", round(time.time() - START), "s")
