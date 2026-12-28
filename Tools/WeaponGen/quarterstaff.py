"""The quarterstaff: a grown hardwood pole 1.83 m long, a little crooked and knotty, two leather straps where it is held, no metal; both
ends are beaten, it strikes with either. Built as the pitchfork (pitchfork.py): swept surfaces, every map computed texel by texel from
Poly Haven scans blended by wear and dirt.
blender --background --factory-startup --python Tools/WeaponGen/quarterstaff.py -- <out folder> <scans folder> [texture px] [preview folder]
A scans folder of "-" leaves the maps of the out folder as they are and makes the mesh alone.
Scans (CC0, 2K): rough_wood, fine_grained_wood, brown_leather as <name>_col|nor|dsp.png. Metres, z along the pole from the butt."""
import bpy, sys, os, subprocess, time
from concurrent.futures import ThreadPoolExecutor
import numpy as np

sys.path.append(subprocess.check_output(["py", "-c", "import scipy,os;print(os.path.dirname(os.path.dirname(scipy.__file__)))"], text=True).strip())
from scipy.ndimage import map_coordinates, gaussian_filter
from PIL import Image

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT, SCANS = ARGS[0], ARGS[1]
SIZE = int(ARGS[2]) if len(ARGS) > 2 else 2048
PREVIEW = ARGS[3] if len(ARGS) > 3 else None
NAME = "Quarterstaff"
START = time.time()
DENSITY = 3380.0  # texels of a 2048 map to a metre
UNIT = 2048
PAD = 5
TAU = 2 * np.pi
RNG = np.random.default_rng(11)
LATTICE = RNG.standard_normal((48, 48, 48)).astype(np.float32)
MM = 0.001


def noise(p, freq, shift=0.0):
    q = (np.asarray(p, np.float32) * freq + shift + 100.0).reshape(-1, 3).T % 48
    return map_coordinates(LATTICE, q, order=1, mode="grid-wrap").reshape(np.shape(p)[:-1])


def fbm(p, freq, octaves=4, shift=0.0):
    return sum(noise(p, freq * 2.03 ** i, shift + 7.3 * i) * 0.5 ** i for i in range(octaves))


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def bump(x, middle, width):
    return np.exp(-((x - middle) / width) ** 2)


def mix(a, b, t):
    return a + (b - a) * (t[..., None] if {np.ndim(a), np.ndim(b)} & {1, 3} else t)


def rgb(*values):
    return np.array(values, np.float32) / 255


# ---------------------------------------------------------------- shape

LENGTH = 1.83
STRAPS = ((0.20, 0.40), (0.76, 0.96))
KNOTS = [(0.09, 2.0, 2.0), (0.53, 4.6, 2.4), (1.13, 1.0, 2.2), (1.37, 3.4, 2.6), (1.62, 5.6, 2.0)]


def pole_axis(z):
    """A grown stick is never dead true: a few millimetres of sway."""
    return 0.0030 * np.sin(z * 4.1 + 0.6), 0.0028 * np.sin(z * 5.3 + 2.0)


def pole_radius(z):
    return np.interp(z, [0, 0.35, 0.9, 1.4, LENGTH], [19.2 * MM, 18.0 * MM, 17.6 * MM, 18.2 * MM, 19.6 * MM])


class Part:
    """profile: (arc length -> along, radius); the sweep goes along `curve` when it is given."""
    def __init__(self, name, points, sides, rings, curve=None, place=None, shape=None):
        self.name, self.sides, self.curve, self.place, self.shape = name, sides, curve, place, shape
        points = np.array(points, float)
        self.arc = np.append(0, np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=1)))
        self.points, self.length = points, self.arc[-1]
        self.rings = np.array(rings if rings is not None else self.arc)

    def profile(self, s):
        return np.interp(s, self.arc, self.points[:, 0]), np.interp(s, self.arc, self.points[:, 1])

    def at(self, along):
        """Arc length at a place along the axis (the last one)."""
        return float(np.interp(along, self.points[:, 0], self.arc))

    def surface(self, s, t):
        along, radius = self.profile(s)
        r = radius * (self.shape(along, t) if self.shape else 1.0)
        c, n = np.cos(t), np.sin(t)
        if self.curve is None:
            x, y = pole_axis(along) if self.place is None else (0.0, 0.0)
            p = np.stack([x + r * c, y + r * n, along + 0 * t], -1)
            return p if self.place is None else p @ self.place[0].T + self.place[1]
        center, forward = self.curve(along), self.curve(along + 5e-4) - self.curve(along - 5e-4)
        forward /= np.linalg.norm(forward, axis=-1, keepdims=True)
        first = np.array([0, 1.0, 0]) - forward * forward[..., 1:2]
        first /= np.linalg.norm(first, axis=-1, keepdims=True)
        return center + r[..., None] * (c[..., None] * first + n[..., None] * np.cross(forward, first))

    def normal(self, s, t):
        e = 0.6 * MM
        du = self.surface(s, t + 1e-3) - self.surface(s, t - 1e-3)
        dv = self.surface(np.clip(s + e, 0, self.length), t) - self.surface(np.clip(s - e, 0, self.length), t)
        n = np.cross(du, dv)
        size = np.linalg.norm(n, axis=-1, keepdims=True)
        return n / np.maximum(size, 1e-15), size[..., 0] > 1e-13


def knotted(z, t):
    r = 1 + 0.030 * np.cos(2 * t + z * 1.7) + 0.012 * np.cos(3 * t - z * 6.0)
    for at, angle, height in KNOTS:
        d2 = ((z - at) / 0.019) ** 2 + ((np.angle(np.exp(1j * (t - angle)))) / 0.62) ** 2
        r = r + height * MM / 0.0180 * np.exp(-d2)
    return r


def split(z0, z1, count):
    return np.linspace(z0, z1, count + 1)


def rounded(end, radius, edge, count=4):
    """Profile points of a flat end that rounds over into a side."""
    a = np.linspace(0, np.pi / 2, count + 1)
    return [(end, 0.0)] + [(end + edge * (1 - np.cos(x)), radius - edge + edge * np.sin(x)) for x in a]


def sleeve(z0, z1, inner, outer, edge):
    return [(z0, inner), (z0 + edge * 0.3, outer - edge * 0.45), (z0 + edge, outer), (z1 - edge, outer), (z1 - edge * 0.3, outer - edge * 0.45), (z1, inner)]


pole_side = np.linspace(0.02, LENGTH - 0.02, 200)
pole = Part("pole", rounded(0.0, pole_radius(0.0), 7 * MM) + [(z, pole_radius(z)) for z in pole_side] + [(LENGTH - z, r) for z, r in rounded(0.0, pole_radius(LENGTH), 7 * MM)[::-1]], 16, None, shape=knotted)
pole.rings = np.concatenate([pole.arc[:6], [pole.at(z) for z in sorted(set(np.round(np.concatenate([split(0.05, LENGTH - 0.05, 26), *[(k[0] - 0.02, k[0], k[0] + 0.02) for k in KNOTS]]), 4)))], pole.arc[-6:]])
leathers = []
for strap in STRAPS:
    leather = Part("leather", sleeve(*strap, 17.0 * MM, 20.0 * MM, 2.5 * MM), 16, None, shape=knotted)
    leather.rings = np.array(sorted(set(np.concatenate([leather.arc, [leather.at(z) for z in split(strap[0] + 0.015, strap[1] - 0.015, 6)]]))))
    leathers.append(leather)

# Pieces of the parts in the map: part, from, to (arc length), left, bottom, width in texels of a 2048 map; heights follow the density.
CUT = pole.length / 4
PIECES = [(pole, i * CUT, (i + 1) * CUT, 6 + i * 404, 6, 392) for i in range(4)] + [(leathers[i], 0, leathers[i].length, 1628, 6 + i * 720, 410) for i in range(2)]

# ---------------------------------------------------------------- scans


def load(name, kind):
    image = np.asarray(Image.open(f"{SCANS}/{name}_{kind}.png"))
    image = image.astype(np.float32) / (65535 if image.dtype != np.uint8 else 255)
    return image[::-1] if image.ndim == 2 or kind in ("col", "nor") else image[::-1, :, 0]


class Scan:
    """A tiling scan laid round a sweep: the far side of its seam is faded into the near one."""
    def __init__(self, name, size, kinds, turned=False):
        self.size, self.turned = size, turned
        self.maps = {k: load(name, k) for k in kinds}

    def __call__(self, kind, across, along, circumference, t, shift=(0.0, 0.0)):
        source = self.maps[kind]
        layers = source[..., None] if source.ndim == 2 else source

        def read(a):
            u, v = (a + shift[0]) / self.size, (along + shift[1]) / self.size
            if self.turned:
                u, v = v, u
            at = np.stack([v % 1 * layers.shape[0], u % 1 * layers.shape[1]]).astype(np.float32)
            return np.stack([map_coordinates(layers[..., i], at, order=1, mode="grid-wrap") for i in range(min(layers.shape[2], 3))], -1)
        near = step(0.0, 0.22, t / TAU)[..., None]
        out = read(across) * near + read(across + circumference) * (1 - near)
        return out if source.ndim > 2 else out[..., 0]

    def slopes(self, *args):
        n = self("nor", *args) * 2 - 1
        x, y = n[..., 0] / np.maximum(n[..., 2], 0.2), n[..., 1] / np.maximum(n[..., 2], 0.2)
        return (y, x) if self.turned else (x, y)


SCAN = {} if SCANS == "-" else {"rough": Scan("rough_wood", 0.50, ("col", "nor", "dsp")), "fine": Scan("fine_grained_wood", 0.42, ("col", "nor")), "hide": Scan("brown_leather", 0.36, ("col", "nor"))}


def grey(c):
    return c @ np.array([0.3, 0.59, 0.11], np.float32)


# ---------------------------------------------------------------- materials: height (m), extra slopes, color, metal, smoothness, occlusion


def wood(z, s, t, p, across, around):
    lay = (across, s, around, t)
    grain = SCAN["rough"]("dsp", *lay)
    grain = grain - gaussian_filter(grain, 60)
    rough_color, fine_color = SCAN["rough"]("col", *lay), SCAN["fine"]("col", *lay, (0.1, 0.2))
    long = p * (1, 1, 0.09)
    # Hands have polished it where it is held, years darkened the rest.
    held = np.clip(0.9 * bump(z, LENGTH / 2, 0.55) + 0.25 * fbm(p, 14, 3), 0, 1)
    aged = step(-0.55, 0.65, fbm(long, 22, 4, 3.0) + 1.6 * grain - 0.9 * held + 0.35)
    # Drawknife flats, long checks along the grain.
    flats = 0.16 * MM * np.cos(9 * t + 1.6 * noise(p * (1, 1, 0.25), 9)) * (1 - 0.6 * held)
    line = np.abs(noise(p * (1, 1, 0.022), 95, 11.0) + 0.12 * noise(p, 60))
    check = (1 - step(0.0, 0.10, line)) * step(0.25, 0.85, noise(p * (1, 1, 0.35), 11, 21.0) + 0.2 - 0.5 * held)
    h = flats + 0.55 * MM * grain * (0.35 + 0.65 * aged) - 0.9 * MM * check + 0.05 * MM * noise(long, 420)
    lines = noise(p * (1, 1, 0.012), 260, 5.0)
    tone = grey(fine_color)
    young = np.clip(1 + 1.5 * (tone / tone.mean() - 1), 0.35, 1.8)[..., None] * rgb(112, 80, 52) * (1 + 0.16 * lines[..., None])
    old = mix(rough_color, grey(rough_color)[..., None] * np.array([1.08, 0.98, 0.86]), np.full(z.shape, 0.55)) * 0.72
    color = mix(young, old, aged * 0.80)
    color = mix(color, color * np.array([0.74, 0.66, 0.57]), held * 0.75)
    smooth = 0.20 + 0.26 * held - 0.08 * aged
    occlusion = 1 - 0.65 * check
    for at, angle, height in KNOTS:
        d = np.sqrt(((z - at) / 0.016) ** 2 + (np.angle(np.exp(1j * (t - angle))) / 0.55) ** 2)
        eye, ring = 1 - step(0.25, 0.60, d), 0.5 + 0.5 * np.cos(d * 16 + 1.5 * noise(p, 90))
        near = 1 - step(0.7, 1.5, d)
        color = mix(color, color * np.array([0.62, 0.52, 0.44]), near * (0.35 + 0.35 * ring))
        color = mix(color, rgb(52, 34, 22), eye * 0.85)
        h = h - 0.5 * MM * eye * step(-0.4, 0.6, noise(p, 230)) + 0.12 * MM * ring * near
    # Both ends strike: end grain, bruised, splintered and black with old earth.
    out = np.minimum(z, LENGTH - z)
    end = 1 - step(0.0, 0.004, out)
    r = np.linalg.norm(p[..., :2], axis=-1)
    rings = 0.5 + 0.5 * np.sin((r + 1.2 * MM * noise(p, 120)) * 4200)
    color = mix(color, mix(rgb(120, 92, 62), rgb(74, 54, 36), rings), end * 0.8)
    h = h - 0.25 * MM * rings * end
    beaten = (1 - step(0.10, 0.42, out)) * step(0.35, 1.0, noise(p, 75, 33.0) + 0.4 * noise(p, 190, 2.0))
    h = h - 0.7 * MM * beaten
    color, smooth = mix(color, rgb(146, 112, 76), beaten * 0.45), mix(smooth, 0.12, beaten)
    earth = np.clip(0.9 * (1 - step(0.0, 0.05, out)) + step(0.35, 1.1, fbm(p, 30, 4, 40.0) + 0.7 * (1 - step(0.02, 0.4, out)) - 0.3 * held) * 0.55 + 0.5 * check, 0, 1) * step(-1.1, 0.4, fbm(p, 70, 3, 9.0) - 1.4 * grain)
    color, smooth = mix(color, rgb(48, 36, 26) * (1 + 0.18 * noise(p, 300))[..., None], earth * 0.8), mix(smooth, 0.07, earth)
    for a, b in STRAPS:
        occlusion = occlusion * (1 - 0.6 * np.exp(-np.maximum(np.maximum(a - z, z - b), 0) / 0.0035))
    sx, sy = SCAN["rough"].slopes(*lay)
    fx, fy = SCAN["fine"].slopes(*lay, (0.1, 0.2))
    k = 0.30 + 0.35 * aged
    return h, (sx * k + fx * 0.45, sy * k + fy * 0.45), color, 0 * z, smooth, occlusion


def hide(z, s, t, p, across, around):
    """One strap wound up the pole, each turn over the edge of the one below; the ends are tied down with thread."""
    LEATHER = min(STRAPS, key=lambda strap: abs(np.mean(z) - np.mean(strap)))
    turns = 7.0
    k = (z - LEATHER[0]) / (LEATHER[1] - LEATHER[0]) * turns - t / TAU + 0.035 * noise(p, 32)
    place = k % 1
    edge = 1 - step(0.0, 0.05, place)
    under = step(0.93, 1.0, place)
    h = 0.85 * MM * (1 - 0.75 * place) * step(0.0, 0.045, place) + 0.28 * MM * bump(place, 0.09, 0.05)
    wrinkle = fbm(p * (1, 1, 2.4), 55, 4, 6.0)
    lay = (across, s, around, t)
    crease = 1 - step(0.0, 0.16, np.abs(noise(p * (1, 1, 1.6), 75, 17.0)))
    h = h + 0.14 * MM * wrinkle - 0.16 * MM * crease
    rubbed = np.clip(0.55 + 0.5 * fbm(p, 24, 3, 28.0) + 0.5 * bump(place, 0.12, 0.10), 0, 1)
    tone = grey(SCAN["hide"]("col", *lay))
    color = mix(rgb(50, 36, 26), rgb(104, 76, 52), rubbed) * np.clip(1 + 1.6 * (tone / tone.mean() - 1), 0.4, 1.7)[..., None] * (0.84 + 0.10 * np.sin(np.floor(k) * 2.4))[..., None]
    color = mix(color, rgb(30, 20, 14), np.clip(0.75 * (edge + under) + 0.5 * crease, 0, 1) * 0.8)
    dirt = step(0.3, 1.1, fbm(p, 60, 3, 44.0) + 0.4 * under)
    color = mix(color, rgb(66, 52, 39), dirt * 0.45)
    smooth = 0.24 + 0.20 * rubbed - 0.12 * dirt - 0.12 * (edge + under)
    occlusion = 1 - 0.55 * np.clip(edge + under, 0, 1)
    for a in (LEATHER[0] + 0.012, LEATHER[1] - 0.012):
        wide = 6.5 * MM
        inside = 1 - step(wide * 0.92, wide, np.abs(z - a))
        thread = (z - a) / (2.1 * MM) - t / TAU
        round_ = np.sqrt(np.clip(1 - (2 * (thread % 1) - 1) ** 2, 0, 1))
        lay_ = 0.5 + 0.5 * np.cos(TAU * (across / (1.5 * MM) + thread * 1.0))
        h = mix(h, 1.0 * MM + 0.9 * MM * round_ + 0.12 * MM * lay_, inside)
        color = mix(color, mix(rgb(50, 40, 29), rgb(142, 122, 90), np.clip(round_ * (0.6 + 0.4 * lay_), 0, 1)), inside)
        smooth, occlusion = mix(smooth, 0.10, inside), mix(occlusion, 0.35 + 0.65 * round_, inside)
    sx, sy = SCAN["hide"].slopes(*lay)
    return h, (sx * 0.8, sy * 0.8), color, 0 * z, smooth, occlusion


PAINT = {"pole": wood, "leather": hide}

# ---------------------------------------------------------------- maps
SCALE = SIZE / UNIT


def rect(piece):
    part, a, b, x, y, width = piece
    return x, y, width, (b - a) * DENSITY


def paint(piece):
    part, a, b, x, y, width = piece
    _, _, _, height = rect(piece)
    x0, x1 = int(np.floor((x - PAD) * SCALE)), int(np.ceil((x + width + PAD) * SCALE))
    y0, y1 = int(np.floor((y - PAD) * SCALE)), int(np.ceil((y + height + PAD) * SCALE))
    u, v = np.meshgrid((np.arange(x0, x1) + 0.5) / SCALE, (np.arange(y0, y1) + 0.5) / SCALE)
    turn = (u - x) / width * TAU
    s, t = np.clip(a + (v - y) / DENSITY, 0, part.length), turn % TAU
    along, radius = part.profile(s)
    p = part.surface(s, t).astype(np.float32)
    local = p if part.place is None else (p - part.place[1]) @ part.place[0]
    around = np.maximum(radius * TAU, 2 * MM)
    h, slopes, color, metal, smooth, occlusion = PAINT[part.name](along, s, t, p if part.place is None else np.float32(local + part.place[1]), t / TAU * around, around)
    du, dv = TAU / (width * SCALE) * np.maximum(radius, 0.6 * MM), 1 / (DENSITY * SCALE)
    # Near a pole of the sweep the texels are slivers: the relief fades out there.
    calm = step(0.3 * MM, 2.0 * MM, radius)
    gx, gy = np.gradient(h, axis=1) / du * calm, np.gradient(h, axis=0) / dv
    n = np.stack([slopes[0] * calm - gx, slopes[1] * calm - gy, np.ones_like(h)], -1)
    n[..., :2] *= np.minimum(1, 2.2 / np.maximum(np.linalg.norm(n[..., :2], axis=-1, keepdims=True), 1e-6))
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    hollow = sum(np.clip((gaussian_filter(h, k * SCALE) - h) / (d * MM), 0, 1) * w for k, d, w in ((4, 0.5, 0.35), (14, 1.0, 0.35)))
    occlusion = np.clip(occlusion * (1 - hollow), 0.08, 1)
    color = np.clip(color * (0.78 + 0.22 * occlusion[..., None]), 0.012, 0.92)
    return (slice(y0, y1), slice(x0, x1)), color, n, metal, occlusion, np.clip(smooth, 0.03, 0.85)


def maps():
    color, normal, mask = np.full((SIZE, SIZE, 3), 0.25), np.zeros((SIZE, SIZE, 3)) + (0.5, 0.5, 1), np.zeros((SIZE, SIZE, 4)) + (0, 1, 0, 0.2)
    with ThreadPoolExecutor(4) as pool:
        for where, c, n, metal, occlusion, smooth in pool.map(paint, PIECES):
            color[where], normal[where] = c, n * 0.5 + 0.5
            mask[where] = np.stack([metal, occlusion, 0 * metal, smooth], -1)
    os.makedirs(f"{OUT}/Textures", exist_ok=True)
    for name, data in (("Color", color), ("Normal", normal), ("MetallicOcclusionSmoothness", mask)):
        Image.fromarray((np.clip(data[::-1], 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{OUT}/Textures/{NAME}_{name}.png")


# ---------------------------------------------------------------- mesh


def mesh():
    points, normals, uvs, faces = [], [], [], []
    for piece in PIECES:
        part, a, b, x, y, width = piece
        rings = np.unique(np.round(np.concatenate([[a], part.rings[(part.rings > a + 1e-5) & (part.rings < b - 1e-5)], [b]]), 7))
        s, t = np.meshgrid(rings, np.arange(part.sides + 1) / part.sides * TAU, indexing="ij")
        p, (n, sound) = part.surface(s, t), part.normal(s, t)
        # A pole of the sweep: every corner of its fan looks along the axis.
        for i in (0, -1):
            if part.profile(rings[i])[1] < 1e-6:
                axis = p[i, 0] - p[i + 1 if i == 0 else i - 1].mean(0)
                n[i] = axis / np.linalg.norm(axis)
        base = sum(map(len, points))
        points.append(p.reshape(-1, 3)); normals.append(n.reshape(-1, 3))
        uvs.append(np.stack([x + t / TAU * width, y + (s - a) * DENSITY], -1).reshape(-1, 2) / UNIT)
        row = part.sides + 1
        for i in range(len(rings) - 1):
            for j in range(part.sides):
                q = [base + i * row + j, base + i * row + j + 1, base + (i + 1) * row + j + 1, base + (i + 1) * row + j]
                if part.profile(rings[i])[1] < 1e-6:
                    faces.append([q[0], q[2], q[3]])
                elif part.profile(rings[i + 1])[1] < 1e-6:
                    faces.append(q[:3])
                else:
                    faces += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
    points = np.concatenate(points)
    faces = [f for f in faces if np.linalg.norm(np.cross(points[f[1]] - points[f[0]], points[f[2]] - points[f[0]])) > 1e-10 and np.ptp(points[f][:, 2]) + np.ptp(points[f][:, 0]) > 0]
    normals, uvs = np.concatenate(normals), np.concatenate(uvs)
    data = bpy.data.meshes.new(NAME)
    data.from_pydata(points.tolist(), [], faces)
    layer = data.uv_layers.new(name="UVMap")
    corners = np.array([l.vertex_index for l in data.loops])
    layer.data.foreach_set("uv", uvs[corners].astype(np.float32).ravel())
    data.polygons.foreach_set("use_smooth", [True] * len(data.polygons))
    data.normals_split_custom_set(normals[corners].tolist())
    data.update()
    obj = bpy.data.objects.new(NAME, data)
    bpy.context.scene.collection.objects.link(obj)
    low, high = points.min(0), points.max(0)
    print("tris", len(faces), "vertices", len(points), "bounds", low.round(4), high.round(4), "map top", {p[0].name: round(rect(p)[1] + rect(p)[3]) for p in PIECES})
    return obj


def material(obj):
    m = bpy.data.materials.new(NAME)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = nodes["Principled BSDF"]

    def image(name, data=True):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(f"{os.path.abspath(OUT)}/Textures/{NAME}_{name}.png")
        node.image.colorspace_settings.name = "Non-Color" if data else "sRGB"
        node.image.alpha_mode = "CHANNEL_PACKED"
        return node
    links.new(image("Color", False).outputs["Color"], shader.inputs["Base Color"])
    mask, parts, rough, bend = image("MetallicOcclusionSmoothness"), nodes.new("ShaderNodeSeparateColor"), nodes.new("ShaderNodeInvert"), nodes.new("ShaderNodeNormalMap")
    links.new(mask.outputs["Color"], parts.inputs[0])
    links.new(parts.outputs[0], shader.inputs["Metallic"])
    links.new(mask.outputs["Alpha"], rough.inputs["Color"])
    links.new(rough.outputs[0], shader.inputs["Roughness"])
    links.new(image("Normal").outputs["Color"], bend.inputs["Color"])
    links.new(bend.outputs[0], shader.inputs["Normal"])
    obj.data.materials.append(m)


def preview(obj):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.world = bpy.data.worlds.new("w")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.32, 0.34, 0.38, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
    for turn, energy, size in (((0.9, 0.2, 0.7), 4.0, 0.05), ((1.2, 0, -2.2), 2.2, 0.3), ((1.6, 0, 2.6), 1.6, 0.2)):
        lamp = bpy.data.objects.new("l", bpy.data.lights.new("l", "SUN"))
        lamp.data.energy, lamp.data.angle, lamp.rotation_euler = energy, size, turn
        scene.collection.objects.link(lamp)
    camera = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    camera.data.type = "ORTHO"
    scene.collection.objects.link(camera)
    scene.camera = camera
    from mathutils import Vector
    os.makedirs(PREVIEW, exist_ok=True)
    for name, look, way, wide, w, h in (("whole", (0, 0, 0.915), (0.25, -1, 0.1), 1.9, 420, 1700), ("end", (0, 0, 1.70), (0.35, -1, 0.25), 0.36, 640, 1200), ("grip", (0, 0, 0.36), (0.6, -1, -0.2), 0.52, 640, 1200)):
        camera.location = Vector(look) + Vector(way).normalized() * 3
        camera.rotation_euler = (Vector(look) - camera.location).to_track_quat("-Z", "Y").to_euler()
        camera.data.ortho_scale = wide
        scene.render.resolution_x, scene.render.resolution_y = w, h
        scene.render.filepath = f"{PREVIEW}/{name}.png"
        bpy.ops.render.render(write_still=True)


bpy.ops.wm.read_factory_settings(use_empty=True)
os.makedirs(OUT, exist_ok=True)
if SCANS != "-":
    maps()
print("maps", round(time.time() - START), "s", flush=True)
result = mesh()
material(result)
bpy.ops.object.select_all(action="DESELECT")
result.select_set(True)
bpy.context.view_layer.objects.active = result
bpy.ops.export_scene.fbx(filepath=f"{OUT}/{NAME}.fbx", use_selection=True, mesh_smooth_type="OFF", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL",
                         add_leaf_bones=False, bake_anim=False, object_types={"MESH"}, path_mode="STRIP")
if PREVIEW:
    preview(result)
print("total", round(time.time() - START), "s")
