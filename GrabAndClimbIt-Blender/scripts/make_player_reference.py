"""Builds reference/PlayerReference.blend from reference/PlayerReference.json (D-011).

The JSON is dumped from the Valheim AssetRipper project (Player.prefab "Visual": bone world transforms,
the body mesh skinned into its prefab rest pose, UVs and bone weights). The FBX exporter is not used
because the player mesh is stored at 0.01 scale with the correction in its bind poses, which the
exporter skewed (128 m wide body). JSON + .blend are git-ignored and never shipped: local
animation-authoring reference only.

Axes: Unity (x, y, z) -> Blender (-x, -z, y). The character faces Unity +Z = Blender -Y.

Run (background):
  blender -b --factory-startup --python GrabAndClimbIt-Blender/scripts/make_player_reference.py
"""
import json
import os

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REF_DIR = os.path.normpath(os.path.join(HERE, "..", "reference"))
JSON_PATH = os.path.join(REF_DIR, "PlayerReference.json")
BLEND_PATH = os.path.join(REF_DIR, "PlayerReference.blend")
COLLECTION = "PlayerReference"
MIN_BONE_LENGTH_M = 0.03


def to_blender(v):
    return Vector((-v[0], -v[2], v[1]))


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for coll in list(bpy.data.collections):
        bpy.data.collections.remove(coll)


def is_end_node(name):
    return name.endswith("_end")


def tail_for(node, children, heads):
    real = [c for c in children.get(node["name"], []) if c in heads]
    head = heads[node["name"]]
    if len(real) == 1:
        tail = heads[real[0]]
    elif real:
        tail = sum((heads[c] for c in real), Vector()) / len(real)
    else:
        parent = heads.get(node["parent"])
        direction = (head - parent) if parent is not None else Vector((0, 0, 1))
        if direction.length < 1e-6:
            direction = Vector((0, 0, 1))
        tail = head + direction.normalized() * MIN_BONE_LENGTH_M * 2
    if (tail - head).length < MIN_BONE_LENGTH_M:
        tail = head + Vector((0, 0, MIN_BONE_LENGTH_M))
    return tail


def build_armature(data, coll):
    nodes = [n for n in data["nodes"] if n["name"] != "Armature"]
    heads = {n["name"]: to_blender(n["pos"]) for n in nodes}
    children = {}
    for n in nodes:
        children.setdefault(n["parent"], []).append(n["name"])
    arm_data = bpy.data.armatures.new("PlayerReferenceRig")
    arm = bpy.data.objects.new("PlayerReferenceRig", arm_data)
    coll.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for n in nodes:
        if is_end_node(n["name"]):
            continue
        bone = arm_data.edit_bones.new(n["name"])
        bone.head = heads[n["name"]]
        bone.tail = tail_for(n, children, heads)
    for n in nodes:
        if is_end_node(n["name"]) or n["parent"] in ("", "Armature"):
            continue
        bone = arm_data.edit_bones[n["name"]]
        parent = arm_data.edit_bones.get(n["parent"])
        if parent:
            bone.parent = parent
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def build_mesh(data, coll, arm):
    verts = [to_blender(v) for v in data["verts"]]
    tris = data["tris"]
    # the axis flip mirrors handedness: reverse winding so normals stay outward
    faces = [(tris[i], tris[i + 2], tris[i + 1]) for i in range(0, len(tris), 3)]
    me = bpy.data.meshes.new("PlayerReferenceBody")
    me.from_pydata(verts, [], faces)
    me.update()
    uv_layer = me.uv_layers.new(name="UVMap")
    for loop in me.loops:
        u, v = data["uv"][loop.vertex_index]
        uv_layer.data[loop.index].uv = (u, v)
    body = bpy.data.objects.new("PlayerReferenceBody", me)
    coll.objects.link(body)
    groups = [body.vertex_groups.new(name=b) for b in data["bones"]]
    for vi, w in enumerate(data["weights"]):
        for k in range(0, 8, 2):
            if w[k + 1] > 0:
                groups[w[k]].add([vi], w[k + 1], "REPLACE")
    body.parent = arm
    mod = body.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    return body


def main():
    if not os.path.isfile(JSON_PATH):
        raise SystemExit(f"missing {JSON_PATH}: dump it from the rip first")
    with open(JSON_PATH, encoding="utf-8") as fh:
        data = json.load(fh)
    clear_scene()
    coll = bpy.data.collections.new(COLLECTION)
    bpy.context.scene.collection.children.link(coll)
    arm = build_armature(data, coll)
    body = build_mesh(data, coll, arm)
    zs = [v.co.z for v in body.data.vertices]
    hand = arm.data.bones["LeftHand"].head_local
    report = {"bones": len(arm.data.bones), "verts": len(body.data.vertices), "height_m": round(max(zs) - min(zs), 3),
              "left_hand": [round(c, 3) for c in hand]}
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("PLAYER_REFERENCE " + json.dumps(report))


main()
