"""Blender 4.5 -b --factory-startup -P Tools/blender/mio_human.py -- Mio-motion.glb"""
import bpy
from mathutils import Matrix, Vector
from pathlib import Path
import struct
import sys

dest = Path(__file__).resolve().parents[2] / "Assets/Game/Resources/Mio"
dest.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.gltf(filepath=sys.argv[sys.argv.index("--") + 1])
scene = bpy.context.scene
rig, = (o for o in scene.objects if o.type == "ARMATURE")
obj, = (o for o in scene.objects if o.type == "MESH" and o.find_armature() == rig)
mesh = obj.data
bones = list(rig.data.bones)
names = [b.name for b in bones]
assert len(names) == 16 and len(mesh.materials) == 1
# Blender -Y forward, +X anatomical left. Unity +Z forward, -X left.
basis = Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
scale = 1.70
world = basis @ obj.matrix_world
normal = world.to_3x3().inverted().transposed()
mesh.calc_loop_triangles()
uv = mesh.uv_layers.active.data
# Split UV seams and hard normals before writing the Unity vertex streams.
points, indices = {}, []
for tri in mesh.loop_triangles:
    for i in reversed(tri.loops):
        key = (mesh.loops[i].vertex_index, mesh.corner_normals[i].vector[:], uv[i].uv[:])
        indices.append(points.setdefault(key, len(points)))
groups = [names.index(g.name) for g in obj.vertex_groups]
weights = []
for i, _, _ in points:
    w = sorted([(g.weight, groups[g.group]) for g in mesh.vertices[i].groups], reverse=True)
    assert 0 < len(w) <= 4 and abs(sum(a for a,b in w)-1) < .005
    weights.append(w + [(0,0)]*(4-len(w)))

def put(fmt, *values):
    f.write(struct.pack("<"+fmt, *values))

def string(s):
    data = s.encode()
    put("i", len(data))
    f.write(data)

with (dest/"mio.smsh").open("wb") as f:
    put("4i",len(points),1,1,len(names))
    for i,n,t in points: put("3f", *((world @ mesh.vertices[i].co)*scale))
    for i,n,t in points:
        put("3f", *(normal @ Vector(n)).normalized())
    f.write(bytes([255])*4*len(points))
    for i,n,t in points: put("2f", *t)
    for w in weights: put("4i", *(b for a,b in w))
    for w in weights: put("4f", *(a for a,b in w))
    for b in bones:
        string(b.name)
        put("i", names.index(b.parent.name) if b.parent else -1)
        put("3f", *((basis @ rig.matrix_world @ b.head_local)*scale))
    string("mio")
    put("i", len(indices))
    put(str(len(indices))+"i", *indices)

# World-space joint centres and bind-relative rotations in actor space, 30 fps.
for track in rig.animation_data.nla_tracks: track.mute = True
for clip in ("Idle","Walk","Run"):
    action, = (a for a in bpy.data.actions if a.name.startswith(clip))
    rig.animation_data.action = action
    if action.slots: rig.animation_data.action_slot = action.slots[0]
    frames = round(action.frame_range[1])
    print(clip,frames)
    with (dest/(clip.lower()+".bytes")).open("wb") as f:
        put("2i",frames,len(bones))
        for frame in range(frames):
            scene.frame_set(frame)
            for b in bones:
                pose = basis @ rig.matrix_world @ rig.pose.bones[b.name].matrix
                rest = basis @ rig.matrix_world @ b.matrix_local
                q = (pose @ rest.inverted()).to_quaternion()
                put("7f", *(pose.translation*scale), q.x,q.y,q.z,q.w)

shader = next(n for n in mesh.materials[0].node_tree.nodes if n.type=="BSDF_PRINCIPLED")
im = shader.inputs["Base Color"].links[0].from_node.image
im.file_format = "PNG"
im.save(filepath=str(dest/"albedo.png"))
print("Mio", names, len(points), len(indices)//3, im.size[:])
