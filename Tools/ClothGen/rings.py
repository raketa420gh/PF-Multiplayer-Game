"""Builds the rings: one static FBX (a mesh per ring) and its maps, painted like the clothes (tailor.py).

blender --background --factory-startup --python Tools/ClothGen/rings.py -- <scans folder> <out folder|-> <map size> <preview folder>

Modelled ten times life size, the hole up and the face of the ring to -Y, so the relief of the paints reads as wear."""
import bpy, math, os, sys
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path += [HERE, os.path.join(os.path.dirname(HERE), "ClothesFit")]
ARGS = sys.argv[sys.argv.index("--") + 1:]
import cloth
cloth.SCANS["folder"] = ARGS[0]
from tailor import *
import stage

OUT, SIZE, PREVIEW = ARGS[1] if ARGS[1] == "-" else os.path.abspath(ARGS[1]).replace("\\", "/"), int(ARGS[2]), os.path.abspath(ARGS[3]).replace("\\", "/")
R = 0.095
GOLD, SILVER, BRONZE, DARK = (1.10, 0.86, 0.46), (1.12, 1.12, 1.10), (0.92, 0.66, 0.42), (0.52, 0.52, 0.55)
power = lambda x, k: np.sign(x) * np.abs(x) ** k


def face(u):
    """Distance along the finger's girth from the middle of the face, in turns (-0.5..0.5)."""
    return (np.asarray(u) + 0.5) % 1 - 0.5


def band(width, thick, paint, square=0.7, tilt=0.0, radius=R, nu=84, nv=16, offset=None, **k):
    """A hoop. width and thick are numbers or functions of face(u); v runs round the section from the inside of the hoop."""
    value = lambda f, u: f(face(u)) if callable(f) else np.full(np.shape(u), float(f))

    def place(u, v):
        a, b = TAU * u, TAU * v
        r = radius + value(thick, u) * (0.5 - 0.5 * power(np.cos(b), square))
        z = -value(width, u) / 2 * power(np.sin(b), square)
        dr, dz = offset(u) if offset else (0.0, 0.0)
        p = np.stack([np.sin(a) * (r + dr), -np.cos(a) * (r + dr), z + dz], -1)
        c, s = np.cos(tilt), np.sin(tilt)
        return np.stack([p[..., 0] * c - p[..., 2] * s, p[..., 1], p[..., 0] * s + p[..., 2] * c], -1)
    part = Patch(place, nu, nv, paint, hem=(False, False), bone="hand_l", **k)
    part.is_hoop = True
    return part


def stone(size, y, paint, nu=28, nv=16, square=1.0, **k):
    """A cabochon on the face: size = across, out of the face, along the finger."""
    center = np.array([0, y, 0.0])

    def place(u, v):
        a, b = TAU * u, np.pi * (v - 0.5)
        ring = np.cos(b) ** 0.9
        return center + np.stack([power(np.cos(a), square) * ring * size[0] / 2, np.sin(b) * size[1] / 2, power(np.sin(a), square) * ring * size[2] / 2], -1)
    return Patch(place, nu, nv, paint, hem=(False, False), inward=center, bone="hand_l", **k)


def collar(across, along, y, bar, paint, claws=0, nv=10, nu=48, **k):
    """The rim a stone sits in, with claws bent over it."""
    def place(u, v):
        a, b = TAU * u, TAU * v
        up = np.maximum(np.cos(a * claws), 0) ** 6 * bar * 1.6 if claws else 0
        r = bar * np.cos(b)
        return np.stack([np.cos(a) * (across / 2 + r - up * 0.4), y - bar * 1.4 * np.sin(b) - up * (np.sin(b) > -0.2), np.sin(a) * (along / 2 + r - up * 0.4)], -1)
    return Patch(place, nu, nv, paint, hem=(False, False), bone="hand_l", **k)


def carve(draw, size, depth=1.4 * MM, color=(26, 22, 18)):
    """A drawing cut into the face of a hoop: draw(x, y) < 0 inside, in units of its half size."""
    def paint(c):
        outside = np.hypot(c.P[..., 0], c.P[..., 1]) > R + 0.004
        k = step(0.05, -0.05, draw(c.P[..., 0] / (size / 2), c.P[..., 2] / (size / 2))) * (c.P[..., 1] < 0) * outside
        c.h = c.h - depth * k
        c.color, c.smooth = mix(c.color, rgb(*color), k * 0.75), mix(c.smooth, 0.12, k * 0.7)
    return paint


def grooves(*at, width=0.006, depth=1.2 * MM, wave=0.0, count=0):
    """Lines cut round the hoop at these heights along the finger."""
    def paint(c):
        a = np.arctan2(c.P[..., 0], -c.P[..., 1])
        for z in at:
            k = np.exp(-((c.P[..., 2] - z - wave * np.abs((a / TAU * count) % 1 - 0.5) * 2) / (width / 2)) ** 2) * (np.hypot(c.P[..., 0], c.P[..., 1]) > R + 0.003)
            c.h, c.color, c.smooth = c.h - depth * k, mix(c.color, rgb(28, 24, 20), 0.65 * k), mix(c.smooth, 0.15, 0.6 * k)
    return paint


def bone_like(base, dark, gloss=0.42):
    """Bone or horn: long grain, pores, dirt in them."""
    def paint(c):
        a = np.arctan2(c.P[..., 0], -c.P[..., 1])
        q = np.stack([a * 0.02, np.hypot(c.P[..., 0], c.P[..., 1]), c.P[..., 2]], -1)
        grain, cloud = fbm(q, 160, 4, 3.0), fbm(c.P, 22, 4, 9.0)
        pores = step(0.9, 1.6, noise(c.P, 260, 4.0) + 0.5 * noise(c.P, 90, 2.0))
        c.color = mix(rgb(*base), rgb(*dark), np.clip(0.28 + 0.30 * cloud + 0.16 * grain + 0.7 * pores, 0, 1))
        c.h = c.h + 0.10 * MM * grain - 0.35 * MM * pores
        c.metal, c.smooth = c.metal * 0, gloss + 0.08 * cloud - 0.2 * pores
    return paint


def gem(base, deep, gloss=0.9):
    def paint(c):
        cloud = fbm(c.P, 34, 4, 5.0)
        c.color = mix(rgb(*base), rgb(*deep), np.clip(0.45 + 0.5 * cloud, 0, 1))
        c.metal, c.smooth = c.metal * 0, c.smooth * 0 + gloss
    return paint


wear = lambda k=0.5: grime(0, k, (34, 29, 24))
gold, silver, bronze = [steel(0.85, -0.35, GOLD, 0.8)], [steel(0.85, -0.30, SILVER, 0.7)], [steel(0.7, -0.15, BRONZE, 0.9)]
signet = lambda low, high, sharp=0.085: lambda f: low + (high - low) * step(sharp * 1.6, sharp * 0.55, np.abs(f))
notch = lambda f: 0.058 - 0.016 * sum(np.clip(1 - np.abs(np.abs(f) - at) / 0.010, 0, 1) for at in (0.03, 0.075, 0.12))
strand = lambda turn, turns=11, out=0.0065: lambda u: (out * np.cos(TAU * (u * turns + turn)), out * np.sin(TAU * (u * turns + turn)))
plait = lambda turn: [steel(0.8, -0.25, SILVER, 0.4), wear()]

RINGS = {
    "FistRing": [band(signet(0.062, 0.098, 0.13), signet(0.016, 0.030, 0.13), [steel(0.42, 0.12, (0.86, 0.85, 0.84), 2.6), grooves(-0.026, 0.026, width=0.005), wear(0.6)], square=0.42)],
    "BoneSignet": [band(signet(0.036, 0.092, 0.10), signet(0.018, 0.036, 0.10), [bone_like((206, 190, 156), (112, 88, 58)), carve(ring_eye, 0.105, 2.0 * MM), wear(0.6)], square=0.62)],
    "WidowsBand": [*[band(0.013, 0.013, plait(t), square=1.0, radius=R + 0.004, nu=132, nv=8, offset=strand(t)) for t in (0.0, 1 / 3, 2 / 3)],
                   stone((0.040, 0.034, 0.040), -R - 0.020, [gem((30, 28, 34), (8, 7, 10), 0.86)]), collar(0.036, 0.036, -R - 0.016, 0.006, [*silver, wear()], claws=4)],
    "HeadsmansRing": [band(notch, 0.021, [steel(0.55, 0.02, DARK, 1.3), grooves(0.0, width=0.007, depth=1.6 * MM), wear(0.6)], square=0.38, nu=160)],
    "CandleRing": [band(signet(0.024, 0.050, 0.07), signet(0.015, 0.020, 0.07), [*gold, grooves(-0.008, 0.008, width=0.003), wear()], square=0.8),
                   stone((0.054, 0.052, 0.074), -R - 0.024, [gem((226, 132, 30), (120, 44, 6))]), collar(0.054, 0.074, -R - 0.022, 0.0065, [*gold, wear()], claws=6)],
    "RunnersLoop": [band(0.050, 0.013, [*bronze, grooves(-0.017, 0.017, width=0.004), grooves(-0.006, 0.002, width=0.0045, wave=0.012, count=16), wear(0.65)], square=0.55)],
    "TricksterRing": [band(0.024, 0.015, [*gold, wear()], tilt=0.20, square=0.85), band(0.024, 0.015, [*silver, wear()], tilt=-0.20, square=0.85, radius=R + 0.001)],
    "MercyRing": [band(signet(0.030, 0.078, 0.09), signet(0.014, 0.024, 0.09), [*silver, carve(lambda x, y: np.minimum(np.maximum(np.abs(x) - 0.16, np.abs(y) - 0.72), np.maximum(np.abs(y - 0.18) - 0.16, np.abs(x) - 0.5)), 0.082, 1.8 * MM), wear()], square=0.7)],
    "FletchersRing": [band(lambda f: 0.050 + 0.085 * np.exp(-(f / 0.13) ** 2), lambda f: 0.016 + 0.012 * np.exp(-(f / 0.13) ** 2), [bone_like((92, 66, 40), (26, 18, 12), 0.6), grooves(-0.017, width=0.004), wear(0.4)], square=0.8)],
}

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
patches = [p for parts in RINGS.values() for p in parts]
for p in patches:
    p.measure()
    if p.inward is None:
        # A tube has no middle to look from: a hoop's outside (v = 0.5) looks away from the finger, a collar's (v = 0) away from its stone.
        hoop = getattr(p, "is_hoop", False)
        g = p.grid(np.linspace(0, 1, 49), np.array([0.49, 0.5, 0.51]) if hoop else np.array([-0.01, 0.0, 0.01]))
        n = np.cross(np.gradient(g, axis=1), np.gradient(g, axis=0))[1]
        p.sign = 1.0 if (n * (g[1] - g[1].mean(0)) * ((1, 1, 0) if hoop else (1, 0, 1))).sum() > 0 else -1.0
cloth.pack(patches, SIZE)
folder = OUT + "/Textures" if OUT != "-" else PREVIEW
os.makedirs(folder, exist_ok=True)
os.makedirs(PREVIEW, exist_ok=True)
paths = [f"{folder}/Rings_{kind}" for kind in ("Color.jpg", "Normal.jpg", "MetallicOcclusionSmoothness.png")]
for image, path in zip(cloth.bake(patches, SIZE), paths):
    image.save(path, quality=94)
mat, objects = stage.material("Rings", paths), []
for name, parts in RINGS.items():
    v, f, uv, _ = cloth.assemble(parts, SIZE)
    obj = stage.mesh(name, v, f, uv, mat)
    objects.append(obj)
    print(f"PIECE {name}: {len(v)} verts, {sum(len(p) - 2 for p in f)} tris, size {np.ptp(v, 0).round(3)}, nan {int(np.isnan(v).sum())}")
if OUT != "-":
    stage.export(f"{OUT}/Rings.fbx", objects)
for i, obj in enumerate(objects):
    obj.location = ((i % 5) * 0.30 - 0.6, 0, -(i // 5) * 0.30)
    obj.rotation_euler = (math.radians(-90 + 28), 0, math.radians(28))
stage.shoot(f"{PREVIEW}/Rings.jpg", Vector((0, -1, 0.0)), Vector((0, 0, -0.15)), 1.55, (1200, 480), lights=0.12)
