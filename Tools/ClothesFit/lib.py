import bpy, json, os, bmesh, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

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
