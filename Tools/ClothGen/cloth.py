"""Core of the clothes generator: garments are swept surfaces laid over the player's body (Docs/ArtSource/Blender/body.json), their maps are
computed texel by texel from the place on the surface (CC0 scans of Poly Haven blended with seams, stitches, wear and dirt).
Runs inside Blender's Python (numpy); scipy and PIL come from the system Python. Metres, Blender axes: +X = the wearer's left, -Y = front, Z up."""
import json, os, subprocess, sys
import numpy as np

sys.path.append(subprocess.check_output(["py", "-c", "import scipy,os;print(os.path.dirname(os.path.dirname(scipy.__file__)))"], text=True).strip())
from scipy.ndimage import map_coordinates, gaussian_filter, gaussian_filter1d, zoom
from scipy.sparse import coo_matrix, diags
from scipy.spatial import ConvexHull, cKDTree
from PIL import Image

PROJECT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TAU = 2 * np.pi
MM = 0.001
RNG = np.random.default_rng(11)
LATTICE = RNG.standard_normal((48, 48, 48)).astype(np.float32)
SCANS = {}


# ------------------------------------------------------------------ maths
def noise(p, freq, shift=0.0):
    q = (np.asarray(p, np.float32) * freq + shift + 100.0).reshape(-1, 3).T % 48
    return map_coordinates(LATTICE, q, order=1, mode="grid-wrap").reshape(np.shape(p)[:-1])


def fbm(p, freq, octaves=4, shift=0.0):
    return sum(noise(p, freq * 2.03 ** i, shift + 7.3 * i) * 0.5 ** i for i in range(octaves))


def step(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def bump(x, middle, width):
    return np.exp(-((np.asarray(x) - middle) / width) ** 2)


def mix(a, b, t):
    t = np.asarray(t)
    return a + (b - a) * (t[..., None] if 3 in (np.shape(a)[-1:] + np.shape(b)[-1:]) and np.shape(t)[-1:] != (1,) else t)


def rgb(*values):
    """sRGB bytes; the maps are painted in sRGB too."""
    return np.array(values, np.float32) / 255


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


# ------------------------------------------------------------------ the body
class Body:
    def __init__(self):
        data = json.load(open(PROJECT + "/Docs/ArtSource/Blender/body.json"))
        self.bones = [t["name"] for t in data["transforms"]]
        self.regions, verts, weights = {}, [], []
        for m in data["meshes"]:
            v = np.array(m["v"], float).reshape(-1, 3)
            v = np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1)
            tris = np.concatenate([np.array(s["t"], int).reshape(-1, 3) for s in m["subs"] if s["t"]])[:, [0, 2, 1]]
            w = np.array(m["w"], float).reshape(-1, 4, 2)
            self.regions[m["name"][5:]] = (v, tris, np.array(m["uv"], float).reshape(-1, 2), w)
            if m["name"].startswith("Male_CC"):
                continue
            verts.append(v)
            full = np.zeros((len(v), len(self.bones)))
            np.add.at(full, (np.arange(len(v))[:, None], w[..., 0].astype(int)), w[..., 1])
            weights.append(full)
        self.verts, self.weights = np.concatenate(verts), np.concatenate(weights)
        self.tree = cKDTree(self.verts)

    def points(self, *names, count=60000):
        out = []
        for name in names:
            v, t = self.regions[name][:2]
            a, b, c = v[t[:, 0]], v[t[:, 1]], v[t[:, 2]]
            area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
            pick = RNG.choice(len(t), count, p=area / area.sum())
            r = np.sort(RNG.random((count, 2)), 1)
            out.append(a[pick] * r[:, :1] + b[pick] * (r[:, 1:] - r[:, :1]) + c[pick] * (1 - r[:, 1:]))
        return np.concatenate(out)

    def bone(self, name):
        return self.bones.index(name)


BODY = Body()


def hull_radius(points, center, dirs):
    """Distance from the centre to the convex hull of the points along each direction."""
    eq = ConvexHull(points).equations
    reach = -(eq[:, -1] + eq[:, :-1] @ center)
    slope = dirs @ eq[:, :-1].T
    return np.where(slope > 1e-6, reach / np.maximum(slope, 1e-6), 9.0).min(-1)


ANGLES = 96


class Sweep:
    """Table of sections: at station s, angle t the skin's hull lies at center + R * dir."""
    def __init__(self, stations, centers, dirs, radii, smooth=(1.2, 1.5)):
        self.s = np.asarray(stations, float)
        self.c, self.d = np.asarray(centers), np.asarray(dirs)
        r = np.asarray(radii)
        r = gaussian_filter1d(r, smooth[1], axis=1, mode="wrap")
        self.r = np.maximum(gaussian_filter1d(r, smooth[0], axis=0, mode="nearest"), r - 2 * MM)

    def at(self, s, t):
        row = np.interp(s, self.s, np.arange(len(self.s)))
        col = (np.asarray(t) / TAU * ANGLES) % ANGLES
        row, col = np.broadcast_arrays(row, col)
        ext = lambda a: np.concatenate([a, a[:, :1]], 1)
        grab = lambda a: map_coordinates(ext(a), [row.ravel(), col.ravel()], order=1, mode="nearest").reshape(row.shape)
        c = np.stack([np.interp(row, np.arange(len(self.s)), self.c[:, i]) for i in range(3)], -1)
        d = unit(np.stack([grab(self.d[..., i]) for i in range(3)], -1))
        return c, d, grab(self.r)


THETA = np.arange(ANGLES) / ANGLES * TAU
CHEST = 1.33
CONE = 0.2


def make_trunk(reach):
    """Horizontal sections from the shins to the chest (both legs under one hull), then a cone of directions over the shoulders to the
    neck. t: 0 = back, a quarter = left side, half = front. s = height, over the chest CHEST + elevation * CONE."""
    legs, trunk = BODY.points("Thighs", "Calves", "Boxers", "Feet"), BODY.points("Torso", "Boxers", "UpperArms", count=120000)
    flat = np.stack([np.sin(THETA), np.cos(THETA)], 1)
    s, c, d, r = [], [], [], []
    for z in np.arange(0.12, CHEST - 0.005, 0.02):
        source = legs if z < 0.90 else trunk
        p = source[(np.abs(source[:, 2] - z) < 0.014) & (np.abs(source[:, 0]) < 0.19)]
        center = np.array([0, np.interp(z, [0.3, 0.9, 1.1, 1.33], [0.045, 0.03, 0.02, 0.035])])
        s.append(z), c.append((0, center[1], z)), d.append(np.c_[flat, 0 * THETA]), r.append(hull_radius(p[:, :2], center, flat))
    # Cloth hangs from the hips: under them the section never narrows.
    for i in range(len(s) - 2, -1, -1):
        if s[i] < 0.97:
            r[i] = np.maximum(r[i], r[i + 1])
    cone = trunk[(trunk[:, 2] > 1.2) & (np.abs(trunk[:, 0]) < reach) & (trunk[:, 2] < 1.545)]
    center = np.array([0, 0.035, CHEST])
    for e in np.linspace(0, 1.22, 20):
        dirs = np.c_[flat * np.cos(e), np.full(ANGLES, np.sin(e))]
        s.append(CHEST + e * CONE), c.append(center), d.append(dirs), r.append(hull_radius(cone, center, dirs))
    return Sweep(s, c, d, r)


def make_arm():
    """s = distance from the spine along the arm; t: 0 = below, a quarter = front, half = above."""
    points = BODY.points("UpperArms", "Forearms", count=80000)
    flat = np.stack([-np.sin(THETA), -np.cos(THETA)], 1)
    s, c, d, r = [], [], [], []
    for x in np.arange(0.12, 0.80, 0.02):
        at = np.clip(x, 0.205, 0.755)
        p = points[np.abs(points[:, 0] - at) < 0.013]
        s.append(x), c.append((x, 0.06, 1.5)), d.append(np.c_[0 * THETA, flat]), r.append(hull_radius(p[:, 1:], np.array([0.06, 1.5]), flat))
    return Sweep(s, c, d, r)


ANKLE, PIVOT, TURN = 0.13, 0.015, 0.08
TOE = 0.87 + TURN * np.pi / 2 + PIVOT + 0.112


def make_leg():
    """s = 1 - height down to the ankle, then the plane turns about the instep, then runs forward to the toes; t: 0 = inner side,
    a quarter = front of the shin (top of the foot), half = outer side."""
    points = BODY.points("Thighs", "Calves", "Feet", "Boxers", count=80000)
    points = points[points[:, 0] > 0.004]
    x_, up_ = -np.cos(THETA), -np.sin(THETA)
    s, c, d, r = [], [], [], []

    def add(at, p, center, second, origin):
        frame = np.stack([p[:, 0], (p - origin) @ second], 1)
        mid = np.array([center, (frame[:, 1].min() + frame[:, 1].max()) / 2])
        flat = np.stack([x_, up_], 1)
        s.append(at), c.append(np.array([mid[0], 0, 0]) + origin * (0, 1, 1) + second * mid[1])
        d.append(np.outer(x_, (1, 0, 0)) + np.outer(up_, second)), r.append(hull_radius(frame, mid, flat))
    for z in np.arange(1.0, ANKLE - 0.001, -0.02):
        p = points[np.abs(points[:, 2] - z) < 0.013]
        add(1 - z, p, (p[:, 0].min() + p[:, 0].max()) / 2, np.array([0, 1.0, 0]), np.array([0, 0, z]))
    foot = points[points[:, 2] < 0.2]
    pivot = np.array([0, PIVOT, ANKLE])
    turn = np.arctan2(-(foot[:, 2] - ANKLE), foot[:, 1] - PIVOT)
    for a in np.linspace(0.12, np.pi / 2, 9):
        p = foot[np.abs(turn - a) < 0.09]
        add(0.87 + TURN * a, p, (p[:, 0].min() + p[:, 0].max()) / 2, np.array([0, np.cos(a), -np.sin(a)]), pivot)
    for y in np.arange(0.016, PIVOT + 0.113, 0.016):
        p = foot[np.abs(foot[:, 1] - (PIVOT - y)) < 0.010]
        add(0.87 + TURN * np.pi / 2 + y, p, (p[:, 0].min() + p[:, 0].max()) / 2, np.array([0, 0, -1.0]), pivot - (0, y, 0))
    return Sweep(s, c, d, r, (1.4, 2.0))


SKULL = np.array([0, 0.035, 1.705])


def make_head():
    head = BODY.points("Head", count=2500)
    neck = head[head[:, 2] > 1.50]
    skull = head[head[:, 2] > 1.575]
    return ConvexHull(skull), ConvexHull(neck)


def ray(hull, center, dirs):
    eq = hull.equations
    reach = -(eq[:, -1] + eq[:, :-1] @ center)
    shape = dirs.shape[:-1]
    slope = dirs.reshape(-1, 3) @ eq[:, :-1].T
    return np.where(slope > 1e-6, reach / np.maximum(slope, 1e-6), 9.0).min(-1).reshape(shape)


TRUNK, SHOULDERS, ARM, LEG = make_trunk(0.185), make_trunk(0.262), make_arm(), make_leg()
SKULL_HULL, NECK_HULL = make_head()


# ------------------------------------------------------------------ surfaces
class Patch:
    """A surface place(u, v) -> points; u runs round it (closed) or across, v along. paint: layers called with the texel context."""
    def __init__(self, place, nu, nv, paint, closed=True, mirror=False, hem=(True, True), lining=False, bone=None, follow=None, skirt=0.0, density=1.0,
                 rows=None, smooth=6, weights=None, thick=3.5 * MM, inward=None):
        self.place, self.nu, self.nv, self.paint, self.closed, self.mirror = place, nu, nv, paint, closed, mirror
        self.hem, self.lining, self.bone, self.follow, self.skirt, self.density, self.smooth = hem, lining, bone, follow, skirt, density, smooth
        self.rows = np.linspace(0, 1, nv + 1) if rows is None else np.asarray(rows)
        self.weights, self.thick, self.inward = weights, thick, inward
        self.rect = None

    def grid(self, us, vs):
        u, v = np.meshgrid(us, vs)
        return np.asarray(self.place(u, v), float)

    def measure(self):
        p = self.grid(np.linspace(0, 1, 65), np.linspace(0, 1, 49))
        self.width = float(np.percentile(np.linalg.norm(np.diff(p, axis=1), axis=-1).sum(1), 85))
        self.length = float(np.percentile(np.linalg.norm(np.diff(p, axis=0), axis=-1).sum(0), 80))
        n = np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0))
        if self.inward is None:
            near = BODY.verts[BODY.tree.query(p.reshape(-1, 3))[1]].reshape(p.shape)
            side = ((p - near) * n).sum()
        else:
            side = ((p - np.asarray(self.inward)) * n).sum()
        self.sign = 1.0 if side > 0 else -1.0

    def mesh(self):
        """Vertices, quads, corner uvs (0..1 of the patch)."""
        us = np.linspace(0, 1, self.nu + 1)
        p = self.grid(us, self.rows)
        n = unit(np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0))) * self.sign
        if self.closed:
            n[:, 0] = n[:, -1] = unit(n[:, 0] + n[:, -1])
        rows, vs = [p[i] for i in range(len(p))], list(self.rows)
        inner = p - n * self.thick
        if self.lining:
            rows = rows + [inner[i] for i in range(len(p) - 1, -1, -1)] + [p[0]]
            vs = vs + list(self.rows[::-1]) + [0.0]
        else:
            tuck = lambda i, j: [inner[i], inner[j] - n[j] * self.thick * 0.5]
            if self.hem[1]:
                rows, vs = rows + tuck(-1, -2), vs + [1 - 0.004, float(self.rows[-2])]
            if self.hem[0]:
                rows, vs = tuck(0, 1)[::-1] + rows, [float(self.rows[1]), 0.004] + vs
        g = np.stack(rows)
        count = self.nu if self.closed else self.nu + 1
        verts = g[:, :count].reshape(-1, 3)
        i, j = np.meshgrid(np.arange(len(rows) - 1), np.arange(self.nu), indexing="ij")
        i, j = i.ravel(), j.ravel()
        k = (j + 1) % count if self.closed else j + 1
        quads = np.stack([i * count + j, i * count + k, (i + 1) * count + k, (i + 1) * count + j], 1)
        vs = np.array(vs)
        uv = np.stack([np.stack([us[j], vs[i]], -1), np.stack([us[j + 1], vs[i]], -1), np.stack([us[j + 1], vs[i + 1]], -1), np.stack([us[j], vs[i + 1]], -1)], 1)
        if self.sign < 0:
            quads, uv = quads[:, ::-1], uv[:, ::-1]
        return verts, quads, uv

    def texels(self, w, h):
        """Context of the w x h texels: place, distances across and along (m), size of a texel."""
        cu, cv = min(w, 260), min(h, 260)
        p = self.grid(np.linspace(0, 1, cu), np.linspace(0, 1, cv))
        y, x = np.meshgrid(np.linspace(0, cv - 1, h), np.linspace(0, cu - 1, w), indexing="ij")
        P = np.stack([map_coordinates(p[..., i], [y, x], order=1) for i in range(3)], -1)
        c = Texels()
        c.u, c.v = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h))
        c.P, c.W, c.L = P, self.width, self.length
        c.du = np.maximum(gaussian_filter(np.linalg.norm(np.gradient(P, axis=1), axis=-1), 3), self.width / w * 0.15)
        c.dv = np.maximum(gaussian_filter(np.linalg.norm(np.gradient(P, axis=0), axis=-1), 3), self.length / h * 0.15)
        c.a, c.s = c.u * self.width, c.v * self.length
        c.closed = self.closed
        return c


class Shell:
    """A layer over a region of the body mesh itself (gloves): the skin pushed out, with the body's own unwrap."""
    def __init__(self, region, offset, paint, keep=None, relax=5, density=1.6):
        self.region, self.offset, self.paint, self.keep, self.relax, self.density = region, offset, paint, keep, relax, density
        self.mirror, self.bone, self.follow, self.skirt, self.weights, self.smooth = True, None, None, 0, None, 1
        self.rect, self.closed = None, False

    def measure(self):
        v, t, uv, w = BODY.regions[self.region]
        side = np.all(v[t][..., 0] > 0, 1)
        if self.keep:
            full = np.zeros((len(v), len(BODY.bones)))
            np.add.at(full, (np.arange(len(v))[:, None], w[..., 0].astype(int)), w[..., 1])
            side &= self.keep(v, full)[t].all(1)
        t = t[side]
        used, inverse = np.unique(t, return_inverse=True)
        v, uv, t = v[used], uv[used], inverse.reshape(-1, 3)
        # Copies of a vertex along the seams of the unwrap move as one.
        _, first, same = np.unique(np.round(v, 5), axis=0, return_index=True, return_inverse=True)
        same = same.ravel()
        m, q = v[first].copy(), same[t]
        e = np.concatenate([q[:, [0, 1]], q[:, [1, 2]], q[:, [2, 0]]])
        A = coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (len(m), len(m))).tocsr()
        A.data[:] = 1
        A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A

        def normals(m):
            n = np.zeros_like(m)
            f = np.cross(m[q[:, 1]] - m[q[:, 0]], m[q[:, 2]] - m[q[:, 0]])
            for i in range(3):
                np.add.at(n, q[:, i], f)
            return unit(n)
        n0, base = normals(m), m.copy()
        side = np.sign(((m - m.mean(0)) * n0).sum()) or 1.0
        for _ in range(self.relax):
            m = 0.5 * m + 0.5 * (A @ m)
        n = unit(A @ normals(base)) * side
        # Relaxing shrinks fingers: whatever it took is given back along the normal.
        m = m + n * (np.maximum(((base - m) * n).sum(1), 0) + self.offset)[:, None]
        self.verts, self.tris, self.tuv, self.sign = m[same], t, uv, side
        lo, hi = uv.min(0), uv.max(0)
        self.uv = (uv - lo) / (hi - lo)
        p, o = self.verts[t], self.uv[t]
        area = lambda a, b: np.linalg.norm(np.cross(a, b), axis=-1).sum() if a.shape[-1] == 3 else np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]).sum()
        scale = np.sqrt(area(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]) / area(o[:, 1] - o[:, 0], o[:, 2] - o[:, 0]))
        aspect = (hi - lo)[0] / (hi - lo)[1]
        self.width, self.length = float(scale * np.sqrt(aspect)), float(scale / np.sqrt(aspect))

    def mesh(self):
        t = self.tris if self.sign > 0 else self.tris[:, ::-1]
        return self.verts, t, self.uv[t]

    def texels(self, w, h):
        P, hit = np.zeros((h, w, 3)), np.zeros((h, w), bool)
        for tri in self.tris:
            a = self.uv[tri] * (w - 1, h - 1)
            lo, hi = np.maximum(np.floor(a.min(0)).astype(int) - 1, 0), np.minimum(np.ceil(a.max(0)).astype(int) + 2, (w, h))
            x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1]))
            e1, e2 = a[1] - a[0], a[2] - a[0]
            det = e1[0] * e2[1] - e1[1] * e2[0]
            if abs(det) < 1e-9:
                continue
            q = np.stack([x, y], -1) - a[0]
            b, c = (q[..., 0] * e2[1] - q[..., 1] * e2[0]) / det, (e1[0] * q[..., 1] - e1[1] * q[..., 0]) / det
            inside = (b > -0.12) & (c > -0.12) & (b + c < 1.12)
            p = self.verts[tri[0]] + b[..., None] * (self.verts[tri[1]] - self.verts[tri[0]]) + c[..., None] * (self.verts[tri[2]] - self.verts[tri[0]])
            area = np.s_[lo[1]:hi[1], lo[0]:hi[0]]
            P[area][inside], hit[area] = p[inside], hit[area] | inside
        if not hit.all():
            from scipy.ndimage import distance_transform_edt
            near = distance_transform_edt(~hit, return_distances=False, return_indices=True)
            P = P[near[0], near[1]]
        c = Texels()
        c.u, c.v = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h))
        c.P, c.W, c.L = P, self.width, self.length
        c.du, c.dv = np.full((h, w), self.width / w), np.full((h, w), self.length / h)
        c.a, c.s, c.closed = c.u * self.width, c.v * self.length, False
        return c


class Texels:
    """What a layer of paint reads (P, a, s, u, v, W, L) and writes: h height (m), sx/sy slopes, color, metal, smooth, occ."""


# ------------------------------------------------------------------ scans
def scan(name, kind):
    key = (name, kind)
    if key not in SCANS:
        image = np.asarray(Image.open(f"{SCANS['folder']}/{name}_{kind}.jpg").convert("RGB" if kind in ("col", "nor") else "L"), np.float32) / 255
        SCANS[key] = image[::-1]
    return SCANS[key]


def lay(c, name, kind, size, turn=0.0, shift=(0.0, 0.0)):
    image = scan(name, kind)
    layers = image if image.ndim == 3 else image[..., None]
    # A closed surface takes a whole number of tiles, so its seam does not show.
    wide = c.W / max(1, round(c.W / size)) if c.closed and turn == 0 else size
    a, s = c.a + shift[0], c.s + shift[1]
    if turn:
        a, s = a * np.cos(turn) - s * np.sin(turn), a * np.sin(turn) + s * np.cos(turn)
    at = [(s / size % 1) * layers.shape[0], (a / wide % 1) * layers.shape[1]]
    out = np.stack([map_coordinates(layers[..., i], at, order=1, mode="grid-wrap") for i in range(layers.shape[2])], -1)
    return out if image.ndim == 3 else out[..., 0]


def grey(c):
    return c @ np.array([0.3, 0.59, 0.11], np.float32)


# ------------------------------------------------------------------ the common bake
def pack(patches, size, pad=4):
    """Shelves of rectangles at the greatest common density that fits the map."""
    def attempt(density):
        rects = sorted(((max(8, int(p.width * density * p.density)), max(8, int(p.length * density * p.density)), i) for i, p in enumerate(patches)), key=lambda r: -r[1])
        out, shelves, top = {}, [], 0
        for w, h, i in rects:
            if w + 2 * pad > size:
                return None
            shelf = next((s for s in shelves if s[1] + w + 2 * pad <= size and h <= s[2]), None)
            if shelf is None:
                if top + h + 2 * pad > size:
                    return None
                shelf = [top, 0, h]
                shelves.append(shelf)
                top += h + 2 * pad
            out[i] = (shelf[1] + pad, shelf[0] + pad, w, h)
            shelf[1] += w + 2 * pad
        return out
    lo, hi = 50.0, 9000.0
    for _ in range(26):
        mid = (lo + hi) / 2
        lo, hi = (mid, hi) if attempt(mid) else (lo, mid)
    rects = attempt(lo)
    for i, p in enumerate(patches):
        p.rect = rects[i]
    used = sum(r[2] * r[3] for r in rects.values()) / size ** 2
    print(f"ATLAS {len(patches)} pieces, {lo:.0f} texels/m, {used:.0%} used")


def bake(patches, size, pad=4):
    color, normal, mask = np.zeros((size, size, 3), np.float32) + 0.2, np.zeros((size, size, 3), np.float32) + (0.5, 0.5, 1), np.zeros((size, size, 4), np.float32) + (0, 1, 0, 0.1)
    for p in patches:
        x, y, w, h = p.rect
        c = p.texels(w, h)
        zero = np.zeros((h, w))
        c.h, c.sx, c.sy, c.color, c.metal, c.smooth, c.occ = zero, zero, zero, np.full((h, w, 3), 0.5), zero, zero + 0.1, zero + 1
        for layer in p.paint:
            layer(c)
        dx, dy = np.gradient(c.h, axis=1) / c.du, np.gradient(c.h, axis=0) / c.dv
        # Hollows of the relief are dark: a cheap occlusion of the height itself.
        hollow = np.clip((gaussian_filter(c.h, 5) - c.h) / (1.2 * MM), 0, 1)
        n = unit(np.stack([-np.clip(dx, -2.5, 2.5) + c.sx, -np.clip(dy, -2.5, 2.5) + c.sy, np.ones((h, w))], -1))
        occ = np.clip(c.occ * (1 - 0.5 * hollow), 0, 1)
        data = (np.clip(c.color * (0.55 + 0.45 * occ)[..., None], 0, 1), n * 0.5 + 0.5, np.stack([np.clip(c.metal, 0, 1), occ, zero, np.clip(c.smooth, 0.02, 0.95)], -1))
        area = np.s_[y - pad:y + h + pad, x - pad:x + w + pad]
        for target, image in zip((color, normal, mask), data):
            target[area] = np.pad(image, ((pad, pad), (pad, pad), (0, 0)), mode="edge")
    save = lambda a: Image.fromarray((np.clip(a, 0, 1)[::-1] * 255 + 0.5).astype(np.uint8))
    return save(color), save(normal), save(mask)


def skin(patch, verts, quads, done):
    """Bone weights (len(verts) x bones) of the left half of a patch."""
    if patch.bone:
        w = np.zeros((len(verts), len(BODY.bones)))
        w[:, BODY.bone(patch.bone)] = 1
        return w
    if patch.weights:
        return patch.weights(verts)
    if patch.follow:
        base, bw = done[patch.follow]
        dist, near = cKDTree(base).query(verts, k=3)
        k = 1 / np.maximum(dist, 1e-4)
        return (bw[near] * (k / k.sum(1, keepdims=True))[..., None]).sum(1)
    dist, near = BODY.tree.query(verts, k=6)
    k = 1 / np.maximum(dist, 1e-4) ** 2
    w = (BODY.weights[near] * (k / k.sum(1, keepdims=True))[..., None]).sum(1)
    if patch.skirt:
        # A skirt follows both thighs, each side more its own; the middle hangs between them.
        fall = step(0.99, 0.80, verts[:, 2]) * (1.0 - 0.25 * step(0.6, 0.3, verts[:, 2]))
        side = 0.5 + 0.5 * np.clip(verts[:, 0] / 0.10, -1, 1)
        hang = np.zeros_like(w)
        hang[:, BODY.bone("pelvis")] = 1 - fall
        hang[:, BODY.bone("thigh_l")], hang[:, BODY.bone("thigh_r")] = fall * side, fall * (1 - side)
        t = step(1.04, 0.95, verts[:, 2])[:, None]
        w = w * (1 - t) + hang * t
    n = len(verts)
    e = np.concatenate([quads[:, [i, (i + 1) % quads.shape[1]]] for i in range(quads.shape[1])])
    A = coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr()
    A.data[:] = 1
    A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
    for _ in range(patch.smooth):
        w = 0.4 * w + 0.6 * (A @ w)
    return w


def assemble(patches, size):
    """One garment: verts, faces (quads and triangles), corner uvs, weights; mirrored patches add their right half."""
    V, F, T, W, base, done = [], [], [], [], 0, {}
    swap = np.array([BODY.bones.index(b[:-2] + "_r") if b.endswith("_l") and b[:-2] + "_r" in BODY.bones else BODY.bones.index(b[:-2] + "_l") if b.endswith("_r") and b[:-2] + "_l" in BODY.bones else i for i, b in enumerate(BODY.bones)])
    for p in patches:
        v, q, uv = p.mesh()
        w = skin(p, v, q, done)
        done[p] = (v, w)
        x, y, rw, rh = p.rect
        uv = (uv * (rw - 1) + (x + 0.5, 0)) * (1, 0) / size + (uv * (rh - 1) + (0, y + 0.5)) * (0, 1) / size
        for flip in ((False, True) if p.mirror else (False,)):
            V.append(v * (-1, 1, 1) if flip else v)
            F += [tuple(int(i) + base for i in f) for f in (q[:, ::-1] if flip else q)]
            T += [uv[i][::-1] if flip else uv[i] for i in range(len(uv))]
            W.append(w[:, swap] if flip else w)
            base += len(v)
    return np.concatenate(V), F, T, np.concatenate(W)
