"""Rough fit of the Pauper set (Tripo models in Assets/Game/Models/Armor/Pauper/Source) on the game body, saved as a .blend for the hand pass.

  blender --background --factory-startup --python Tools/ClothesFit/fit_pauper.py -- <out.blend> [<folder for check renders>]

The body comes from Docs/ArtSource/Blender/body.json (Unity: Tools/Game/Art/Export Body For Blender). The script REBUILDS the
file from the Tripo sources: it refuses to write over an existing .blend, because that file holds the hand sculpting.
"""
import bpy, sys, os, random, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from mathutils import Quaternion
from mathutils.kdtree import KDTree

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = ARGS[0]
SHOTS = ARGS[1] if len(ARGS) > 1 else None
SOURCES = PROJECT + "/Assets/Game/Models/Armor/Pauper"
if os.path.exists(OUT):
    sys.exit("Refusing to overwrite %s: it may hold hand edits. Give another name." % OUT)
if SHOTS:
    os.makedirs(SHOTS, exist_ok=True)


# ---------- helpers ----------
def samples(obj, n=90000, flip=None):
    me = obj.data
    me.calc_loop_triangles()
    vs = [v.co.copy() for v in me.vertices]
    tris = [(vs[t.vertices[0]], vs[t.vertices[1]], vs[t.vertices[2]], t.area) for t in me.loop_triangles]
    total = sum(t[3] for t in tris)
    rnd = random.Random(1)
    out = []
    for a, b, c, area in tris:
        k = area / total * n
        for _ in range(int(k) + (1 if rnd.random() < k - int(k) else 0)):
            u, v = rnd.random(), rnd.random()
            if u + v > 1:
                u, v = 1 - u, 1 - v
            out.append(a + (b - a) * u + (c - a) * v)

    return out


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))

    return t * t * (3 - 2 * t)


def clamp(x, a, b):
    return min(b, max(a, x))


def pmap(x, pairs):
    i = 0
    while i < len(pairs) - 2 and x > pairs[i + 1][0]:
        i += 1
    (a, b), (c, d) = pairs[i], pairs[i + 1]

    return b + (x - a) * (d - b) / (c - a)


class Profile:
    """Cross-section extents of a point cloud along an axis: at(t) -> (lo_a, hi_a, lo_b, hi_b) for the two other axes."""

    def __init__(self, pts, axis, lo, hi, n, mask=None, pct=0.0, smooth=1):
        self.lo, self.hi, self.n = lo, hi, n
        cross = [i for i in range(3) if i != axis]
        bins = [[] for _ in range(n)]
        for p in pts:
            if lo <= p[axis] < hi and (mask is None or mask(p)):
                bins[int((p[axis] - lo) / (hi - lo) * n)].append(p)
        rows = []
        for b in bins:
            if len(b) < 12:
                rows.append(None)
                continue
            row = []
            for a in cross:
                vals = sorted(p[a] for p in b)
                row += [vals[int(pct * (len(vals) - 1))], vals[int((1 - pct) * (len(vals) - 1))]]
            rows.append(row)
        valid = [i for i, r in enumerate(rows) if r]
        rows = [r or rows[min(valid, key=lambda j: abs(j - i))] for i, r in enumerate(rows)]
        for _ in range(smooth):
            rows = [[(rows[max(i - 1, 0)][k] + 2 * rows[i][k] + rows[min(i + 1, n - 1)][k]) / 4 for k in range(4)] for i in range(n)]
        self.rows = rows

    def at(self, t):
        f = clamp((t - self.lo) / (self.hi - self.lo) * self.n - 0.5, 0, self.n - 1)
        i = min(int(f), self.n - 2) if self.n > 1 else 0
        a, b = self.rows[i], self.rows[min(i + 1, self.n - 1)]

        return [a[k] + (b[k] - a[k]) * (f - i) for k in range(4)]


def lerp(a, b, w):
    return Vector(a) * (1 - w) + Vector(b) * w


def neighbours(me):
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        nb[e.vertices[0]].append(e.vertices[1])
        nb[e.vertices[1]].append(e.vertices[0])

    return nb


def tuck(obj, body_bvh, over, gap=0.004, skin=0.003):
    """Presses a garment under the one worn over it: no vertex stays above the inner side of the upper garment."""
    me = obj.data
    nb = neighbours(me)
    limit = {}
    for v in me.vertices:
        p, n, _, _ = body_bvh.find_nearest(v.co)
        sd = (v.co - p).dot(n)
        if ((v.co - p) - n * sd).length > 0.03:
            continue
        hit = over.ray_cast(p + n * 0.0005, n, 0.12)
        if hit[0] is not None:
            limit[v.index] = (p, n, sd, max(skin, hit[3] - gap))
    disp = [Vector() for _ in me.vertices]
    for i, (p, n, sd, top) in limit.items():
        if sd > top:
            disp[i] = n * (top - sd)
    for _ in range(4):
        disp = [(d + sum((disp[j] for j in nb[i]), Vector())) / (1 + len(nb[i])) for i, d in enumerate(disp)]
    moved = 0
    for v in me.vertices:
        v.co += disp[v.index]
        if v.index in limit:
            p, n, _, top = limit[v.index]
            sd = (v.co - p).dot(n)
            if sd > top:
                v.co += n * (top - sd)
                moved += 1
    print("tuck %s: %d of %d verts under the upper garment pressed in" % (obj.name, moved, len(limit)))
    me.update()


def push_out(obj, body_bvh, offset, layers=(), iters=4, spread=2, floor=None, radius=0.035, plateau=0.012, mask=None):
    """Moves vertices out of the body (and above the garments underneath) and spreads the move over the neighbours."""
    me = obj.data
    nb = neighbours(me)
    worst = 0.0
    # A Tripo shell has an inner side (lining, sleeve cores). Pushed on its own it comes out through the outer side as a
    # spike, so only vertices with nothing of the garment above them are tested; the inner ones follow their neighbours.
    own = tree(obj)
    outer = []
    for v in me.vertices:
        n = body_bvh.find_nearest(v.co)[1]
        outer.append(own.ray_cast(v.co + n * 0.002, n, 0.2)[0] is None)
    print("  %s: outer side %d of %d verts" % (obj.name, sum(outer), len(outer)))
    for it in range(iters):
        disp = [Vector() for _ in me.vertices]
        def need(co):
            # Height over the skin the point has to keep: the offset, or the top of every garment underneath on the same
            # ray from the skin (a baggy lower garment is far from the skin, so "nearest point" tests miss it).
            p, n, _, _ = body_bvh.find_nearest(co)
            sd = (co - p).dot(n)
            req = offset
            # Only for a point that stands over its skin point: further along the surface the ray says nothing about it.
            if ((co - p) - n * sd).length < 0.025:
                for bvh, off in layers:
                    origin, t = p + n * 0.0005, 0.0005
                    for _ in range(8):
                        hit = bvh.ray_cast(origin, n, 0.07 - t)
                        if hit[0] is None:
                            break
                        t += hit[3] + 0.0005
                        origin = hit[0] + n * 0.0005
                        req = max(req, t + off)

            return n * min(req - sd, 0.06) if sd < req else Vector()

        for v in me.vertices:
            if outer[v.index]:
                disp[v.index] = need(v.co)
        if it == 0:
            worst = max(d.length for d in disp)
        # Faces too: a toe or a fold can poke through a big triangle whose corners are all outside.
        for poly in me.polygons:
            if not all(outer[i] for i in poly.vertices):
                continue
            d = need(poly.center)
            for i in poly.vertices:
                if d.length > disp[i].length:
                    disp[i] = d
        # The inner and the outer side of the cloth are far apart in the mesh but close in space: they have to move together.
        kd = KDTree(len(me.vertices))
        for v in me.vertices:
            kd.insert(v.co, v.index)
        kd.balance()
        near = []
        for v in me.vertices:
            best = disp[v.index]
            for _, j, dist in kd.find_range(v.co, radius):
                cand = disp[j] * (1 - smoothstep(plateau, radius, dist))
                if cand.length > best.length:
                    best = cand
            near.append(best)
        disp = near
        for _ in range(spread):
            new = []
            for i, d in enumerate(disp):
                avg = sum((disp[j] for j in nb[i]), Vector()) / max(1, len(nb[i]))
                new.append(d if d.length >= avg.length else avg)
            disp = new
        for v in me.vertices:
            v.co += disp[v.index] * (mask[v.index] if mask else 1)
            if floor is not None and v.co.z < floor:
                v.co.z = floor
    left = sum(1 for v in me.vertices if outer[v.index] and (v.co - body_bvh.find_nearest(v.co)[0]).dot(body_bvh.find_nearest(v.co)[1]) < 0)
    print("push_out %s: deepest %.1f mm, verts still inside %d" % (obj.name, worst * 1000, left))
    me.update()


def tree(obj):
    me = obj.data

    return BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])


def garment(name, col):
    obj = next(o for o in import_fbx(SOURCES + "/Source/%s.fbx" % name) if o.type == "MESH")
    for o in bpy.data.objects:
        o.select_set(o is obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    old = list(obj.data.materials)
    obj.data.materials.clear()
    obj.data.materials.append(material(name, SOURCES + "/Textures/%s_Color.jpg" % name, normal=SOURCES + "/Textures/%s_Normal.jpg" % name, rough=0.85))
    for m in old:
        if m and m.users == 0:
            bpy.data.materials.remove(m)
    obj.name = obj.data.name = name
    move_to(obj, col)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    seen, junk = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        isl, stack = [v], [v]
        seen.add(v.index)
        while stack:
            for e in stack.pop().link_edges:
                for w in e.verts:
                    if w.index not in seen:
                        seen.add(w.index)
                        isl.append(w)
                        stack.append(w)
        if len(isl) < 40:
            junk += isl
    if junk:
        print(name, "loose scraps removed:", len(junk), "verts")
        bmesh.ops.delete(bm, geom=junk, context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()

    return obj


def duplicate(obj, name, col):
    new = obj.copy()
    new.data = obj.data.copy()
    new.name = new.data.name = name
    col.objects.link(new)

    return new


def keep_side(obj, positive):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    seen = set()
    drop = []
    for v in bm.verts:
        if v.index in seen:
            continue
        isl, stack = [v], [v]
        seen.add(v.index)
        while stack:
            for e in stack.pop().link_edges:
                for w in e.verts:
                    if w.index not in seen:
                        seen.add(w.index)
                        isl.append(w)
                        stack.append(w)
        if (sum(w.co.x for w in isl) / len(isl) > 0) != positive:
            drop += isl
    bmesh.ops.delete(bm, geom=drop, context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


def finish(obj, flipped=False):
    me = obj.data
    if flipped:
        me.flip_normals()
    for p in me.polygons:
        p.use_smooth = True
    me.update()


# ---------- fits ----------
def fit_shoe(obj, sg, body_pts):
    pts = samples(obj)
    src = Profile(pts, 2, 0.0, 0.98, 20, pct=0.02, smooth=2)
    dst = Profile(body_pts, 2, 0.0, 0.5, 25, mask=lambda p: p.x * sg > 0 and abs(p.x) < 0.26, smooth=1)
    foot_s = bounds([p for p in pts if p.z < 0.2])
    foot_b = bounds([p for p in body_pts if p.z < 0.1 and p.x * sg > 0 and abs(p.x) < 0.26])
    fc_s, fc_b = (foot_s[0] + foot_s[1]) / 2, (foot_b[0] + foot_b[1]) / 2
    fkx = ((foot_b[1].x - foot_b[0].x) / 2 + 0.013) / ((foot_s[1].x - foot_s[0].x) / 2)
    fky = ((foot_b[1].y - foot_b[0].y) / 2 + 0.012) / ((foot_s[1].y - foot_s[0].y) / 2)
    zmap = [(0.0, 0.0), (0.20, 0.098), (0.98, 0.395)]
    print("shoe", sg, "foot scale %.3f %.3f" % (fkx, fky))
    for v in obj.data.vertices:
        x, y, z = v.co
        z2 = pmap(z, zmap)
        foot = (fc_b.x + (x - fc_s.x) * fkx, fc_b.y + (y - fc_s.y) * fky, z2)
        sxl, sxh, syl, syh = src.at(z)
        bxl, bxh, byl, byh = dst.at(z2)
        kx = clamp(((bxh - bxl) / 2 + 0.011) / ((sxh - sxl) / 2), 0.36, 0.66)
        ky = clamp(((byh - byl) / 2 + 0.011) / ((syh - syl) / 2), 0.36, 0.66)
        shaft = ((bxl + bxh) / 2 + (x - (sxl + sxh) / 2) * kx, (byl + byh) / 2 + (y - (syl + syh) / 2) * ky, z2)
        v.co = lerp(foot, shaft, smoothstep(0.2, 0.36, z))


def fit_bracer(obj, sg, body_pts, joints):
    pts = samples(obj)
    src = Profile(pts, 2, 0.2, 0.98, 16, pct=0.02, smooth=2)
    arm = Profile(body_pts, 0, 0.44, 0.80, 18, mask=lambda p: p.z > 1.3 and p.x > 0, smooth=1)
    umap = [(0.0, 0.826), (0.2, 0.758), (0.98, 0.505)]
    rest = [v.co.copy() for v in obj.data.vertices]
    rest = [type("P", (), {"co": c}) for c in rest]
    for v in obj.data.vertices:
        x, y, z = v.co
        zc = max(z, 0.22)
        u = pmap(z, umap)
        sxl, sxh, syl, syh = src.at(zc)
        ayl, ayh, azl, azh = arm.at(pmap(zc, umap))
        kz = clamp(((azh - azl) / 2 + 0.007) / ((sxh - sxl) / 2), 0.2, 0.42)
        ky = clamp(((ayh - ayl) / 2 + 0.007) / ((syh - syl) / 2), 0.2, 0.42)
        # The loop: from the top of the wrist over the back of the hand, down through the web between the thumb and the index
        # finger and back under the palm. So it runs longer than modelled, drifts to the thumb side and opens up to the hand's
        # thickness there. It is left out of the push-out (its two halves would be torn apart) and is finished by hand.
        far = smoothstep(0.2, 0.03, z)
        u += 0.028 * far
        v.co = (sg * u, (ayl + ayh) / 2 + (y - (syl + syh) / 2) * ky - 0.043 * far, (azl + azh) / 2 - 0.006 * far + (x - (sxl + sxh) / 2) * kz * (1 + 0.45 * far))

    return [smoothstep(0.17, 0.23, v.co.z) for v in rest]


def fit_breeches(obj, body_pts):
    pts = samples(obj)
    legs = {sg: Profile([Vector((abs(p.x), p.y, p.z)) for p in pts if p.x * sg > 0], 2, 0.0, 0.62, 15, pct=0.02, smooth=2) for sg in (1, -1)}
    bleg = Profile(body_pts, 2, 0.25, 0.92, 22, mask=lambda p: 0 < p.x < 0.26, smooth=1)
    hips_s = Profile(pts, 2, 0.48, 0.98, 10, pct=0.02, smooth=2)
    hips_b = Profile(body_pts, 2, 0.72, 1.1, 16, mask=lambda p: abs(p.x) < 0.26, smooth=1)
    zmap = [(0.0, 0.30), (0.10, 0.378), (0.335, 0.55), (0.53, 0.785), (0.974, 1.078)]
    for v in obj.data.vertices:
        x, y, z = v.co
        sg = 1 if x >= 0 else -1
        z2 = pmap(z, zmap)
        sxl, sxh, syl, syh = legs[sg].at(z)
        bxl, bxh, byl, byh = bleg.at(z2)
        sh = (sxh - sxl) / 2
        kx = max(0.78, ((bxh - bxl) / 2 + 0.012) / sh)
        ky = max(0.82, ((byh - byl) / 2 + 0.012) / ((syh - syl) / 2))
        cx = (bxl + bxh) / 2
        cx += max(0.0, 0.007 - (cx - sh * kx))
        leg = (sg * (cx + (abs(x) - (sxl + sxh) / 2) * kx), (byl + byh) / 2 + (y - (syl + syh) / 2) * ky, z2)
        sxl, sxh, syl, syh = hips_s.at(z)
        bxl, bxh, byl, byh = hips_b.at(z2)
        # Under the shirt the top hugs the body, so the skirt of the shirt lies over it.
        snug = smoothstep(0.56, 0.78, z)
        kx = max(0.78 - 0.26 * snug, ((bxh - bxl) / 2 + 0.012) / ((sxh - sxl) / 2))
        ky = max(0.82 - 0.30 * snug, ((byh - byl) / 2 + 0.010) / ((syh - syl) / 2))
        hip = ((bxl + bxh) / 2 + (x - (sxl + sxh) / 2) * kx, (byl + byh) / 2 + (y - (syl + syh) / 2) * ky, z2)
        v.co = lerp(leg, hip, smoothstep(0.50, 0.62, z))


def fit_shirt(obj, body_pts):
    pts = samples(obj)
    K = 1.12
    z0 = 1.562 - 0.677 * K
    src_t = Profile(pts, 2, 0.0, 0.72, 18, mask=lambda p: abs(p.x) < 0.14, pct=0.02, smooth=2)
    dst_t = Profile(body_pts, 2, 0.75, 1.62, 29, mask=lambda p: abs(p.x) < 0.15, smooth=1)
    arm = Profile(body_pts, 0, 0.18, 0.78, 20, mask=lambda p: p.z > 1.3 and p.x > 0, smooth=1)
    sleeves = {sg: Profile([Vector((abs(p.x), p.y, p.z)) for p in pts if p.x * sg > 0 and p.z > 0.42], 0, 0.2, 0.49, 12, pct=0.02, smooth=2) for sg in (1, -1)}
    xmap = [(0.17, 0.19), (0.49, 0.535)]
    print("shirt offset z %.3f" % z0)
    for v in obj.data.vertices:
        x, y, z = v.co
        sg = 1 if x >= 0 else -1
        ax = abs(x)
        z2 = z0 + z * K
        _, _, syl, syh = src_t.at(z)
        _, _, byl, byh = dst_t.at(z2)
        ky = clamp(((byh - byl) / 2 + 0.012) / ((syh - syl) / 2), K, 1.5)
        co = Vector((x * K, (byl + byh) / 2 + (y - (syl + syh) / 2) * ky, z2))
        w = smoothstep(0.15, 0.23, ax) * smoothstep(0.40, 0.46, z)
        if w > 0:
            u = pmap(ax, xmap)
            syl, syh, szl, szh = sleeves[sg].at(ax)
            ayl, ayh, azl, azh = arm.at(u)
            # The sleeve lies on top of the arm and is at least as wide as the shoulder it starts from.
            ksy = clamp(((ayh - ayl) / 2 + 0.010) / ((syh - syl) / 2), K, 1.7)
            ksz = clamp(((azh - azl) / 2 + 0.008) / ((szh - szl) / 2), K, 1.5)
            co = lerp(co, (sg * u, (ayl + ayh) / 2 + (y - (syl + syh) / 2) * ksy, azh + 0.007 - (szh - z) * ksz), w)
        v.co = co


# ---------- skin ----------
def skin(obj, body, rig, smooth=3):
    bme = body.data
    bvh = tree(body)
    names = [g.name for g in body.vertex_groups]
    bw = [{g.group: g.weight for g in v.groups} for v in bme.vertices]
    weights = []
    for v in obj.data.vertices:
        p, n, fi, _ = bvh.find_nearest(v.co)
        ids = bme.polygons[fi].vertices
        a, b, c = (bme.vertices[i].co for i in ids)
        v0, v1, v2 = b - a, c - a, p - a
        d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
        den = d00 * d11 - d01 * d01 or 1e-12
        bv = (d11 * d20 - d01 * d21) / den
        bw_ = (d00 * d21 - d01 * d20) / den
        acc = {}
        for i, k in zip(ids, (1 - bv - bw_, bv, bw_)):
            for g, w in bw[i].items():
                acc[g] = acc.get(g, 0) + w * max(k, 0)
        weights.append(acc)
    nb = neighbours(obj.data)
    for _ in range(smooth):
        new = []
        for i, acc in enumerate(weights):
            out = dict(acc)
            for j in nb[i]:
                for g, w in weights[j].items():
                    out[g] = out.get(g, 0) + w
            k = 1 + len(nb[i])
            new.append({g: w / k for g, w in out.items()})
        weights = new
    groups = {}
    for i, acc in enumerate(weights):
        top = sorted(acc.items(), key=lambda t: -t[1])[:4]
        total = sum(w for _, w in top) or 1
        for g, w in top:
            if w / total > 0.005:
                vg = groups.get(g) or groups.setdefault(g, obj.vertex_groups.new(name=names[g]))
                vg.add([i], w / total, "REPLACE")
    obj.modifiers.new("Armature", "ARMATURE").object = rig
    obj.parent = rig


def rom(rig):
    """Range-of-motion test clip: scrub the timeline to see how the clothes bend."""
    X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
    poses = {
        1: {},
        15: {"upperarm_l": (Y, 75), "upperarm_r": (Y, -75)},
        30: {},
        45: {"upperarm_l": (Z, -80), "upperarm_r": (Z, 80), "lowerarm_l": (Z, -90), "lowerarm_r": (Z, 90)},
        60: {},
        75: {"thigh_l": (X, -80), "calf_l": (X, 90), "thigh_r": (X, 20)},
        90: {},
        105: {"thigh_l": (X, -95), "thigh_r": (X, -95), "calf_l": (X, 110), "calf_r": (X, 110), "spine_01": (X, -15), "spine_02": (X, -15),
              "upperarm_l": (Y, 60), "upperarm_r": (Y, -60)},
        120: {},
    }
    used = sorted({b for p in poses.values() for b in p})
    for frame, pose in poses.items():
        for name in used:
            pb = rig.pose.bones[name]
            pb.rotation_mode = "QUATERNION"
            q = Quaternion()
            if name in pose:
                axis, deg = pose[name]
                r = pb.bone.matrix_local.to_3x3()
                q = (r.inverted() @ Matrix.Rotation(math.radians(deg), 3, axis) @ r).to_quaternion()
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=frame)
    rig.animation_data.action.name = "FitTest_ROM"
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, 120
    scene.frame_set(1)


# ---------- build ----------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
player = collection("Player")
pauper = collection("Pauper")
rig, body, joints = load_body(BODY, col=player)
body_pts = samples(body, 200000)
body_bvh = tree(body)
p, n, _, _ = body_bvh.find_nearest(Vector((0, -0.5, 1.3)))
print("chest normal", tuple(round(c, 2) for c in n), "(expect -y)")

shoes = garment("BastShoes", pauper)
shoe_l = shoes
shoe_r = duplicate(shoes, "BastShoe_R", pauper)
shoe_l.name = shoe_l.data.name = "BastShoe_L"
keep_side(shoe_l, True)
keep_side(shoe_r, False)
for obj, sg in ((shoe_l, 1), (shoe_r, -1)):
    fit_shoe(obj, sg, body_pts)
    push_out(obj, body_bvh, 0.007, floor=0.0)
    finish(obj)

bracer_l = garment("RawhideBracers", pauper)
bracer_l.name = bracer_l.data.name = "RawhideBracer_L"
bracer_r = duplicate(bracer_l, "RawhideBracer_R", pauper)
for obj, sg in ((bracer_l, 1), (bracer_r, -1)):
    wrap = fit_bracer(obj, sg, body_pts, joints)
    finish(obj, flipped=sg < 0)
    push_out(obj, body_bvh, 0.003, mask=wrap)

breeches = garment("PauperBreeches", pauper)
fit_breeches(breeches, body_pts)
push_out(breeches, body_bvh, 0.005, layers=[(tree(shoe_l), 0.004), (tree(shoe_r), 0.004)])
finish(breeches)

shirt = garment("PauperShirt", pauper)
fit_shirt(shirt, body_pts)
finish(shirt)
push_out(shirt, body_bvh, 0.008, layers=[(tree(bracer_l), 0.004), (tree(bracer_r), 0.004)])
finish(shirt)
tuck(breeches, body_bvh, tree(shirt))

clothes = [shirt, breeches, bracer_l, bracer_r, shoe_l, shoe_r]
for obj in clothes:
    lo, hi = bounds([v.co for v in obj.data.vertices])
    print("%-16s v=%5d (%.3f %.3f %.3f)..(%.3f %.3f %.3f)" % (obj.name, len(obj.data.vertices), *lo, *hi))
    skin(obj, body, rig)
rom(rig)

rig.hide_render = True
for tag, target, dist, d, ortho in (("front", (0, 0, 0.92), 5, (0, -1, 0), 1.95), ("back", (0, 0, 0.92), 5, (0, 1, 0), 1.95), ("side", (0, 0, 0.92), 5, (1, 0, 0), 1.95),
                                    ("q", (0, 0, 0.95), 5, (0.7, -1, 0.25), 2.0), ("arm", (0.6, 0.05, 1.47), 3, (0.25, -1, 0.5), 0.75),
                                    ("legs", (0, 0.03, 0.42), 3, (0.5, -1, 0.15), 1.0), ("torso", (0, 0.03, 1.2), 3, (-0.5, -1, 0.2), 1.0),
                                    ("hand", (0.8, 0.04, 1.48), 3, (0.3, -1, -0.5), 0.3), ("feet", (0, -0.02, 0.1), 3, (0.3, -1, 0.7), 0.5),
                                    ("hips", (0, 0.03, 0.95), 3, (0, -1, 0.1), 0.6), ("sideup", (0, 0.03, 1.25), 3, (1, -0.15, 0.1), 0.9)):
    if SHOTS:
        shot(SHOTS + "/fit_%s.jpg" % tag, target, dist, d, ortho=ortho, res=(1100, 1100))
for frame in (15, 45, 75, 105) if SHOTS else ():
    scene.frame_set(frame)
    shot(SHOTS + "/pose_%d.jpg" % frame, (0, 0, 0.9), 5, (0.6, -1, 0.2), ortho=2.0, res=(900, 900))
scene.frame_set(1)
cam = bpy.data.objects.get("ShotCam")
if cam:
    bpy.data.objects.remove(cam)

scene.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in type(scene.render).bl_rna.properties["engine"].enum_items] else scene.render.engine
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            for space in area.spaces:
                if space.type == "VIEW_3D":
                    space.shading.type = "SOLID"
                    space.shading.color_type = "TEXTURE"
# The body is only a dummy to fit on: not selectable, and red in Shading > Color > Object so that poke-through shows.
body.hide_select = True
body.color = (0.9, 0.1, 0.05, 1)
rig.hide_set(True)
for o in bpy.data.objects:
    o.select_set(False)
bpy.context.view_layer.objects.active = shirt
for block in (bpy.data.materials, bpy.data.images, bpy.data.meshes, bpy.data.cameras):
    for item in list(block):
        if item.users == 0:
            block.remove(item)
print("images", [i.filepath for i in bpy.data.images])
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT, relative_remap=True)
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_mainfile()
print("SAVED", OUT, os.path.getsize(OUT) // 1024, "KB")
