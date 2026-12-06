"""Exports the GrabClimb action on the reference rig to GrabAndClimbIt-Unity/Assets/_Reference/GrabClimbSource.fbx.

The FBX carries the rip-derived skeleton (D-011), so it goes ONLY into the git-ignored Unity folder
Assets/_Reference/. Unity imports it as Humanoid and the editor script GrabClimbClipExtractor copies the
muscle curves into the committed Assets/GrabAndClimbIt/Animations/GrabClimb.anim (no skeleton data).
Armature + action only: no mesh is exported.

Run INSIDE the open GrabAndClimbIt.blend (the rig is a library override):
  exec(open(r"<repo>/GrabAndClimbIt-Blender/scripts/export_climb_clip.py").read())
Export contract: GrabAndClimbIt-Blender/exports/README.md.
"""
import os

import bpy

RIG_NAME = "PlayerReferenceRig"
ACTION_NAME = "GrabClimb"
BLEND_DIR = os.path.dirname(bpy.data.filepath)
REF_DIR = os.path.normpath(os.path.join(BLEND_DIR, "..", "GrabAndClimbIt-Unity", "Assets", "_Reference"))
OUT_PATH = os.path.join(REF_DIR, "GrabClimbSource.fbx")
# rest-pose body + rig, no animation: Unity preview of the shipped humanoid clip (also git-ignored, D-011)
PREVIEW_PATH = os.path.join(REF_DIR, "PlayerPreview.fbx")
BODY_NAME = "PlayerReferenceBody"


def export_preview(rig):
    body = next(o for o in bpy.data.objects if o.name == BODY_NAME and o.override_library)
    action = rig.animation_data.action
    rig.animation_data.action = None
    for pb in rig.pose.bones:
        pb.location, pb.rotation_quaternion, pb.scale = (0, 0, 0), (1, 0, 0, 0), (1, 1, 1)
    body.select_set(True)
    try:
        bpy.ops.export_scene.fbx(
            filepath=PREVIEW_PATH, use_selection=True, object_types={"ARMATURE", "MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            bake_space_transform=False, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
            armature_nodetype="NULL", bake_anim=False, mesh_smooth_type="FACE", embed_textures=False)
    finally:
        rig.animation_data.action = action
    print(f"GRABCLIMB_EXPORT preview {PREVIEW_PATH} bytes={os.path.getsize(PREVIEW_PATH)}")


def main():
    rig = next(o for o in bpy.data.objects if o.name == RIG_NAME and o.override_library)
    action = bpy.data.actions[ACTION_NAME]
    rig.animation_data.action = action
    for pb in rig.pose.bones:
        for con in pb.constraints:
            con.mute = True  # export the baked FK action only
    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    for o in bpy.context.selected_objects:
        o.select_set(False)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 0, int(action.frame_range[1])
    bpy.ops.export_scene.fbx(
        filepath=OUT_PATH,
        use_selection=True,
        object_types={"ARMATURE"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        embed_textures=False,
    )
    export_preview(rig)
    print(f"GRABCLIMB_EXPORT {OUT_PATH} bytes={os.path.getsize(OUT_PATH)} frames={scene.frame_start}..{scene.frame_end}")


main()
