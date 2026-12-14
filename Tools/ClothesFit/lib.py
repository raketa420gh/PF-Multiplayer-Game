import bpy, json, os, bmesh, math, random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

PROJECT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))).replace("\\", "/")
BODY = PROJECT + "/Docs/ArtSource/Blender/body.json"
BODY_PARTS = ("Male_Head", "Male_Torso", "Male_UpperArms", "Male_Forearms", "Male_Hands", "Male_Thighs", "Male_Calves", "Male_Feet", "Male_Boxers",
              "Male_CC_Base_Eye", "Male_CC_Base_Teeth", "Male_CC_Base_Tongue")


def conv(x, y, z):
    # Unity (left-handed, Y up, facing +Z) -> Blender (Z up, facing -Y)
    return Vector((-x, -z, y))


def collection(name, parent=None):
    col = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if col.name not in (parent or bpy.context.scene.collection).children:
        (parent or bpy.context.scene.collection).children.link(col)

    return col


def move_to(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def material(name, texture=None, color=(0.8, 0.8, 0.8), normal=None, rough=0.8):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = rough
    mat.diffuse_color = (*color, 1)
    if texture and os.path.exists(texture):
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(texture, check_existing=True)
        tex.location = (-400, 300)
        links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if normal and os.path.exists(normal):
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(normal, check_existing=True)
        tex.image.colorspace_settings.name = "Non-Color"
        tex.location = (-700, -200)
        nm = nodes.new("ShaderNodeNormalMap")
        nm.location = (-300, -200)
        links.new(tex.outputs["Color"], nm.inputs["Color"])
        links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])

    return mat


def load_body(path, parts=BODY_PARTS, col=None):
    """Builds the armature and the joined, skinned body. Returns (rig, body, joints) — joints: name -> world position."""
    data = json.load(open(path))
    transforms = data["transforms"]
    meshes = [m for m in data["meshes"] if m["name"] in parts]
    pos = [conv(*t["p"]) for t in transforms]
    used = set()
    for m in meshes:
        w = m["w"]
        for i in range(0, len(w), 2):
            if w[i + 1] > 0:
                used.add(w[i])
    for i in list(used):
        p = transforms[i]["parent"]
        while p >= 0 and p not in used:
            used.add(p)
            p = transforms[p]["parent"]
    children = {i: [] for i in used}
    for i in used:
        p = transforms[i]["parent"]
        if p in children:
            children[p].append(i)

    arm = bpy.data.armatures.new("Rig")
    rig = bpy.data.objects.new("Rig", arm)
    (col or bpy.context.scene.collection).objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    names = {}
    ebones = {}
    for i in sorted(used):
        b = arm.edit_bones.new(transforms[i]["name"])
        names[i] = b.name
        ebones[i] = b
        b.head = pos[i]
        kids = [k for k in children[i] if (pos[k] - pos[i]).length > 0.01]
        p = transforms[i]["parent"]
        if len(kids) == 1:
            tail = pos[kids[0]]
        elif p in used and (pos[i] - pos[p]).length > 0.01:
            d = (pos[i] - pos[p]).normalized()
            tail = pos[i] + d * (0.04 if not kids else max(0.04, min((pos[k] - pos[i]).dot(d) for k in kids)))
        else:
            tail = pos[i] + Vector((0, 0, 0.08))
        if (tail - pos[i]).length < 0.01:
            tail = pos[i] + Vector((0, 0, 0.03))
        b.tail = tail
    for i in used:
        p = transforms[i]["parent"]
        if p in used:
            ebones[i].parent = ebones[p]
    bpy.ops.object.mode_set(mode="OBJECT")
    arm.display_type = "STICK"
    rig.show_in_front = True

    objs = []
    for m in meshes:
        v = m["v"]
        verts = [conv(v[i], v[i + 1], v[i + 2]) for i in range(0, len(v), 3)]
        tris, mat_idx, mats = [], [], []
        for s in m["subs"]:
            t = s["t"]
            if not t:
                continue
            mats.append(material(s["material"] or m["name"], PROJECT + "/" + s["texture"] if s["texture"] else None, tuple(s["color"])))
            for i in range(0, len(t), 3):
                tris.append((t[i], t[i + 2], t[i + 1]))
                mat_idx.append(len(mats) - 1)
        me = bpy.data.meshes.new(m["name"])
        me.from_pydata(verts, [], tris)
        for mat in mats:
            me.materials.append(mat)
        me.polygons.foreach_set("material_index", mat_idx)
        me.polygons.foreach_set("use_smooth", [True] * len(tris))
        uv = m["uv"]
        if uv:
            layer = me.uv_layers.new(name="UVMap")
            for loop in me.loops:
                layer.data[loop.index].uv = (uv[loop.vertex_index * 2], uv[loop.vertex_index * 2 + 1])
        me.update()
        obj = bpy.data.objects.new(m["name"], me)
        (col or bpy.context.scene.collection).objects.link(obj)
        groups = {}
        w = m["w"]
        for vi in range(len(verts)):
            for k in range(4):
                bone, weight = w[vi * 8 + k * 2], w[vi * 8 + k * 2 + 1]
                if weight > 0:
                    g = groups.get(bone)
                    if g is None:
                        g = groups[bone] = obj.vertex_groups.new(name=names[bone])
                    g.add([vi], weight, "ADD")
        objs.append(obj)

    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active
    body.name = body.data.name = "Body"
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.00002)
    bpy.ops.object.mode_set(mode="OBJECT")
    mod = body.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    body.parent = rig
    joints = {}
    for i in used:
        joints.setdefault(transforms[i]["name"], pos[i])

    return rig, body, joints


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=path)

    return [o for o in bpy.data.objects if o not in before]


def world_verts(obj):
    return [obj.matrix_world @ v.co for v in obj.data.vertices]


def bounds(points):
    lo = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
    hi = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))

    return lo, hi


def bvh(obj):
    deps = bpy.context.evaluated_depsgraph_get()

    return BVHTree.FromObject(obj, deps)


def shot(path, target, distance, direction, res=(900, 1100), ortho=None, hide=()):
    """Workbench render: camera at target + direction * distance, looking at target."""
    scene = bpy.context.scene
    cam = bpy.data.objects.get("ShotCam")
    if cam is None:
        cam = bpy.data.objects.new("ShotCam", bpy.data.cameras.new("ShotCam"))
        scene.collection.objects.link(cam)
    scene.camera = cam
    direction = Vector(direction).normalized()
    cam.location = Vector(target) + direction * distance
    cam.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    cam.data.type = "ORTHO" if ortho else "PERSP"
    if ortho:
        cam.data.ortho_scale = ortho
    cam.data.lens = 50
    cam.data.clip_start = 0.01
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_cavity = True
    scene.display.shading.show_backface_culling = False
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "JPEG"
    scene.render.image_settings.quality = 88
    scene.render.filepath = path
    hidden = [o for o in hide if not o.hide_render]
    for o in hidden:
        o.hide_render = True
    bpy.ops.render.render(write_still=True)
    for o in hidden:
        o.hide_render = False


def neighbours(me):
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        nb[e.vertices[0]].append(e.vertices[1])
        nb[e.vertices[1]].append(e.vertices[0])

    return nb


def tree(obj):
    me = obj.data

    return BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])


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
