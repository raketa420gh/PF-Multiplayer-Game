# Closes holes in a Tripo FBX mesh, keeping its node transform, units and names (Unity reimports it in place).
# blender --background --factory-startup --python Tools/MeshFix/fill_holes.py -- <src.fbx> <dst.fbx>
# Welds near boundary verts, fills simple holes (UV from the neighbouring chart), fans the rest from their centre (UV from the edge it closes).
import bpy, bmesh, sys
from mathutils import Vector
src,dst=sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
o=[x for x in bpy.context.scene.objects if x.type=='MESH'][0]
me=o.data; bm=bmesh.new(); bm.from_mesh(me); uv=bm.loops.layers.uv.active
old=set(bm.faces)
for th in (0.0001,0.0002,0.0004):
    bv=list({v for e in bm.edges if e.is_boundary for v in e.verts})
    bmesh.ops.remove_doubles(bm, verts=bv, dist=th)
    print("merge",th,"boundary",sum(e.is_boundary for e in bm.edges))
bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.00002)
for e in [e for e in bm.edges if not e.link_faces]: bm.edges.remove(e)
for v in [v for v in bm.verts if not v.link_edges]: bm.verts.remove(v)
old=set(bm.faces)
print("boundary pre-fill",sum(e.is_boundary for e in bm.edges),"nonman",sum(len(e.link_faces)>2 for e in bm.edges))
bnd=[e for e in bm.edges if e.is_boundary]
res=bmesh.ops.holes_fill(bm, edges=bnd, sides=0)
new=res['faces']
tri=bmesh.ops.triangulate(bm, faces=new, quad_method='BEAUTY', ngon_method='BEAUTY')['faces']
print("filled",len(new),"tris",len(tri))
tri=list(tri)
fan={}
seen=set()
for e0 in [e for e in bm.edges if e.is_boundary]:
    if e0 in seen: continue
    comp=[]; st=[e0]
    while st:
        x=st.pop()
        if x in seen: continue
        seen.add(x); comp.append(x)
        st+=[y for v in x.verts for y in v.link_edges if y.is_boundary and y not in seen]
    vs={v for e in comp for v in e.verts}
    c=bm.verts.new(sum((v.co for v in vs),Vector())/len(vs))
    for e in comp:
        l=e.link_loops[0]; x,y=l.vert,l.link_loop_next.vert
        f=bm.faces.new((y,x,c)); fan[f]=(l.link_loop_next[uv].uv.copy(), l[uv].uv.copy())
print("fans",len(fan))
def nearuv(v, ref):
    # UV of vertex v taken from the old face whose UVs sit closest to ref (same atlas chart)
    c=[l[uv].uv.copy() for l in v.link_loops if l.face in old]
    return min(c,key=lambda u:(u-ref).length) if c else None
for f in tri:
    if f in fan: continue
    # anchor = UV of the first vertex seen via the old face sharing an edge with f
    anchor=None
    for e in f.edges:
        for g in e.link_faces:
            if g in old:
                anchor=[l[uv].uv.copy() for l in g.loops if l.vert in e.verts][0]; break
        if anchor: break
    if anchor is None:
        anchor=next(l[uv].uv.copy() for v in f.verts for l in v.link_loops if l.face in old)
    for l in f.loops:
        u=nearuv(l.vert, anchor) if anchor else None
        l[uv].uv = u if u is not None and (u-anchor).length<0.03 else anchor
for f,(uy,ux) in fan.items():
    ls=list(f.loops); ls[0][uv].uv=uy; ls[1][uv].uv=ux; ls[2][uv].uv=(uy+ux)/2
bm.normal_update(); bm.to_mesh(me); bm.free()
b2=bmesh.new(); b2.from_mesh(me); print("boundary after",sum(e.is_boundary for e in b2.edges)); b2.free()
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'MESH'}, mesh_smooth_type='OFF', bake_anim=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', path_mode='STRIP', embed_textures=False)
