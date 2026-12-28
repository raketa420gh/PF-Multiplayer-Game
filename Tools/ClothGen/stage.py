"""Blender side shared by the builders: the material of a set of maps, meshes, the FBX and a Cycles picture."""
import bpy
import numpy as np
from mathutils import Vector


def material(name, paths):
    """paths: colour, normal, mask (R metal, G occlusion, A smoothness)."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    tex = []
    for i, path in enumerate(paths):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(path)
        if i:
            node.image.colorspace_settings.name = "Non-Color"
        tex.append(node)
    bump, split, rough = nodes.new("ShaderNodeNormalMap"), nodes.new("ShaderNodeSeparateColor"), nodes.new("ShaderNodeMath")
    rough.operation, rough.inputs[0].default_value = "SUBTRACT", 1.0
    links.new(tex[0].outputs["Color"], bsdf.inputs["Base Color"])
    links.new(tex[1].outputs["Color"], bump.inputs["Color"])
    links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    links.new(tex[2].outputs["Color"], split.inputs["Color"])
    links.new(split.outputs["Red"], bsdf.inputs["Metallic"])
    links.new(tex[2].outputs["Alpha"], rough.inputs[1])
    links.new(rough.outputs[0], bsdf.inputs["Roughness"])
    return mat


def mesh(name, v, f, uv, mat):
    me = bpy.data.meshes.new(name)
    me.from_pydata(v.tolist(), [], f)
    layer = me.uv_layers.new(name="UVMap")
    layer.data.foreach_set("uv", np.concatenate(uv).astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(f))
    me.materials.append(mat)
    me.update()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def export(path, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="OFF",
                             axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", path_mode="STRIP", embed_textures=False)


def setup(lights=1.0, look=(0, 0, 1)):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples, scene.cycles.use_denoising, scene.cycles.max_bounces = 20, True, 3
    scene.render.threads_mode, scene.render.threads = "FIXED", 4
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.file_format = "JPEG"
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    world.use_nodes = True
    next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (0.22, 0.23, 0.25, 1)
    for place, energy, size in (((-2.0, -2.6, 2.9), 170, 1.2), ((2.6, -1.4, 1.6), 45, 2.0), ((1.6, 2.6, 2.6), 150, 1.2), ((-2.0, 2.2, 1.6), 40, 2)):
        light = bpy.data.lights.new("L", "AREA")
        light.energy, light.size = energy * lights, size
        o = bpy.data.objects.new("L", light)
        o.location = place
        o.rotation_euler = (Vector(place) - Vector(look)).to_track_quat("Z", "Y").to_euler()
        scene.collection.objects.link(o)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = "ORTHO"
    scene.collection.objects.link(cam)
    scene.camera = cam


def shoot(path, direction, target, wide, size, lights=None):
    """lights: set the scene up first, with the lamps at this strength."""
    scene = bpy.context.scene
    if lights:
        setup(lights, target)
    d = Vector(direction).normalized()
    cam = scene.camera
    cam.data.ortho_scale = wide
    cam.location = Vector(target) + d * 4
    cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
