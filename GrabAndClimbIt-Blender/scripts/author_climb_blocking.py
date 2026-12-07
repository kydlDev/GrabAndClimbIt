"""Blocking pass of the grab + pull-up clip "GrabClimb" (T-004, D-004 / D-007).

Runs INSIDE the open GrabAndClimbIt.blend (interactive Blender) on the library-overridden reference rig
"PlayerReferenceRig" (D-011). It builds local authoring controls (collection "ClimbControls": ledge proxy,
hand / foot IK targets, poles), keys hips + spine and the targets on the pose table below, then bakes the
result with visual keying into the action "GrabClimb" and mutes the authoring constraints.

Reference ledge: top at LEDGE_TOP_M, front face at LEDGE_FACE_Y (Blender -Y = the character's forward).
Run from Blender's Python console:
  exec(open(r"<repo>/GrabAndClimbIt-Blender/scripts/author_climb_blocking.py").read())
"""
import math

import bpy
from mathutils import Matrix, Vector

RIG_NAME = "PlayerReferenceRig"
ACTION_NAME = "GrabClimb"
CONTROLS = "ClimbControls"
FPS = 30
LEDGE_TOP_M = 2.0
LEDGE_FACE_Y = -0.30
ANKLE_ABOVE_SOLE_M = 0.131

# frame -> hips position (x, y, z), spine forward bend (deg, split over Spine/Spine1/Spine2), head bend (deg)
BODY = {
    0: ((0.0, -0.02, 1.30), 5.0, 0.0),
    5: ((0.0, -0.05, 1.33), 0.0, -10.0),
    9: ((0.0, -0.06, 1.24), -5.0, -15.0),
    20: ((0.0, -0.10, 1.62), 10.0, -5.0),
    28: ((0.0, -0.02, 1.88), 30.0, -5.0),
    34: ((0.0, 0.05, 2.00), 32.0, -10.0),  # head up (TestLab climb2: +10 dropped the chin onto the chest); straight-arm push: shoulders over the hands, hips reach ledge height
    36: ((0.0, 0.05, 2.02), 36.0, -10.0),  # hips rise on straight arms before the right leg folds (views1: the fold crushed the hip at 2.0 m)
    38: ((0.0, 0.03, 2.04), 36.0, -10.0),  # right foot on the top now; hips still outside the face
    # stand-up after the knee is on: frames 38..52 stretched x1.5 (TestLab climb2: 0.6 m up in 0.27 s read as a pop)
    41: ((0.0, -0.11, 2.13), 33.0, -5.0),  # pose key for the left knee pole (turns out and up here, not at 44)
    44: ((0.0, -0.30, 2.30), 30.0, 0.0),
    50: ((0.0, -0.45, 2.62), 15.0, 0.0),
    59: ((0.0, -0.55, LEDGE_TOP_M + 0.958), 0.0, 0.0),
}
HAND_ON_LEDGE = (0.22, LEDGE_FACE_Y + 0.03, LEDGE_TOP_M + 0.04)
GRIP_FIRST, GRIP_LAST = 5, 38  # frames the palms hold the ledge
# frame -> left wrist (x, y, z) and "on ledge" flag (palm down, forward); right wrist mirrors x
HANDS = {
    0: ((0.24, -0.24, 1.96), False),
    5: (HAND_ON_LEDGE, True),
    9: (HAND_ON_LEDGE, True),
    20: (HAND_ON_LEDGE, True),
    28: (HAND_ON_LEDGE, True),
    34: (HAND_ON_LEDGE, True),
    38: (HAND_ON_LEDGE, True),
    47: ((0.36, -0.50, 2.80), False),
    59: ((0.30, -0.55, 2.91), False),
}
# frame -> (left ankle, right ankle)
FEET = {  # feet 0.34 m apart (TestLab views1 front shots: 0.22 m in Blender came out ankles-touching on the game rig)
    0: ((0.17, 0.12, 0.48), (-0.17, 0.12, 0.48)),
    9: ((0.17, 0.10, 0.40), (-0.17, 0.10, 0.40)),
    20: ((0.17, 0.12, 0.90), (-0.17, 0.10, 0.85)),
    28: ((0.17, 0.12, 1.20), (-0.17, 0.10, 1.25)),
    34: ((0.17, 0.15, 1.35), (-0.17, -0.05, 1.62)),  # right knee leads: the foot comes forward as it rises (views1: heel to buttock, knee 24 deg)
    36: ((0.17, 0.15, 1.40), (-0.17, -0.36, LEDGE_TOP_M + 0.14)),  # right foot over the edge, onto the top, no higher than needed (was +0.30: above the hips)
    38: ((0.17, 0.15, 1.45), (-0.17, -0.42, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),
    # trailing left leg: hangs under the knee, the knee comes up onto the edge with the foot dangling down the face, then the foot flicks over the corner
    # (TestLab climb4: the foot rose to hip height 0.25 m behind the hips = a backward kick; shin1: a horizontal shin still read as a half-kick)
    41: ((0.18, 0.02, 1.50), (-0.17, -0.45, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),
    44: ((0.20, -0.14, 1.80), (-0.17, -0.50, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),
    46: ((0.19, -0.22, 2.04), (-0.17, -0.51, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),
    48: ((0.17, -0.34, LEDGE_TOP_M + 0.20), (-0.17, -0.53, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),  # left foot clears the edge corner
    50: ((0.17, -0.50, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M), (-0.17, -0.55, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),
    59: ((0.17, -0.48, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M), (-0.17, -0.48, LEDGE_TOP_M + ANKLE_ABOVE_SOLE_M)),
}
LAST_FRAME = max(BODY)
FOOT_FLAT_FROM = (46, 35)  # first frame each foot (left, right) is held flat: when it comes up over the edge


def foot_at(frame, side):
    """The FEET table's ankle target of one foot (0 = left, 1 = right) at a frame, interpolated between its keys."""
    keys = sorted(FEET)
    if frame <= keys[0]:
        return FEET[keys[0]][side]
    for k0, k1 in zip(keys, keys[1:]):
        if k0 <= frame <= k1:
            a, b = FEET[k0][side], FEET[k1][side]
            u = (frame - k0) / (k1 - k0)
            return tuple(a[i] + (b[i] - a[i]) * u for i in range(3))
    return FEET[keys[-1]][side]
# frame -> finger curl per segment (deg); thumb uses THUMB_SHARE of it. Fingers wrap the ledge edge while gripping.
FINGER_CURL = {0: 10.0, 4: 15.0, 6: 35.0, 38: 35.0, 44: 15.0, 59: 12.0}
FINGERS = ("Index", "Middle", "Ring", "Pinky")
THUMB_SHARE = 0.4


def get_rig():
    rigs = [o for o in bpy.data.objects if o.name == RIG_NAME and o.override_library]
    if not rigs:
        raise RuntimeError("override of PlayerReferenceRig not found: run make_player_reference.py and link it first")
    return rigs[0]


def controls_collection():
    coll = bpy.data.collections.get(CONTROLS)
    if coll is None:
        coll = bpy.data.collections.new(CONTROLS)
        bpy.context.scene.collection.children.link(coll)
    return coll


def empty(coll, name, size=0.06, shape="SPHERE"):
    obj = bpy.data.objects.get(name)
    if obj is None:
        obj = bpy.data.objects.new(name, None)
        coll.objects.link(obj)
    obj.empty_display_type = shape
    obj.empty_display_size = size
    obj.animation_data_clear()
    return obj


def ledge_proxy(coll):
    name = "LedgeProxy"
    obj = bpy.data.objects.get(name)
    if obj is not None:
        bpy.data.objects.remove(obj, do_unlink=True)
    for me in [m for m in bpy.data.meshes if m.name.startswith(name) and m.users == 0]:
        bpy.data.meshes.remove(me)
    y0, y1, w = LEDGE_FACE_Y, LEDGE_FACE_Y - 1.2, 1.0
    verts = [(-w, y0, 0), (w, y0, 0), (w, y1, 0), (-w, y1, 0),
             (-w, y0, LEDGE_TOP_M), (w, y0, LEDGE_TOP_M), (w, y1, LEDGE_TOP_M), (-w, y1, LEDGE_TOP_M)]
    faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new(name, me)
    obj.display_type = "WIRE"
    obj.hide_render = True
    coll.objects.link(obj)


def frame_matrix(direction, normal):
    y = direction.normalized()
    z = normal - y * normal.dot(y)
    z.normalize()
    x = y.cross(z)
    return Matrix((x, y, z)).transposed()


def palm_down_rotation(rig, side):
    """World rotation for the hand bone: pointing forward + slightly down, palm facing the ledge top."""
    bone = rig.data.bones[f"{side}Hand"]
    rest = bone.matrix_local.to_3x3()
    rest_dir = (bone.tail_local - bone.head_local).normalized()
    sign = 1.0 if side == "Left" else -1.0
    rest_palm = Vector((-sign, 0.0, 0.0))  # A-pose: palms face the body
    new_dir = Vector((0.0, -1.0, -0.25))
    new_palm = Vector((0.0, 0.0, -1.0))
    q = frame_matrix(new_dir, new_palm) @ frame_matrix(rest_dir, rest_palm).transposed()
    return (q @ rest).to_4x4()


def add_ik(rig, bone_name, target, pole, probe_frames):
    """IK on a 2-bone chain. The pole angle depends on the bone roll, so it is measured, not guessed:
    the angle (15 deg steps over -180..165) whose middle joint points most toward the pole target at the probe frames."""
    pb = rig.pose.bones[bone_name]
    con = pb.constraints.get("ClimbIK") or pb.constraints.new("IK")
    con.name = "ClimbIK"
    con.target = target
    con.pole_target = pole
    con.chain_count = 2
    con.mute = False
    best_angle, best_score = 0, -9.0
    # -180..165: Blender clamps pole_angle to -180..180 deg, so 195..345 all became 180 and the negative half was never tried
    # (2026-12-07: the legs' best angle was in that half; the knees pointed inward and crossed)
    for step in range(-12, 12):
        con.pole_angle = math.radians(step * 15)
        score = 0.0
        for frame in probe_frames:
            bpy.context.scene.frame_set(frame)
            bpy.context.view_layer.update()
            root = rig.matrix_world @ pb.parent.head
            joint = rig.matrix_world @ pb.head
            tip = target.matrix_world.to_translation()
            mid = (root + tip) * 0.5
            # compare only the part across the root->tip axis: along the axis says nothing about where the knee / elbow points
            axis = (tip - root).normalized()
            to_joint = (joint - mid) - axis * (joint - mid).dot(axis)
            to_pole = (pole.matrix_world.to_translation() - mid) - axis * (pole.matrix_world.to_translation() - mid).dot(axis)
            if to_joint.length > 1e-4 and to_pole.length > 1e-4:
                score += to_joint.normalized().dot(to_pole.normalized())
        score /= len(probe_frames)
        if score > best_score:
            best_angle, best_score = step * 15, score
    con.pole_angle = math.radians(best_angle)
    print(f"GRABCLIMB pole {bone_name}: {best_angle} deg (alignment {best_score:.2f})")


def add_copy_rot(rig, bone_name, target):
    pb = rig.pose.bones[bone_name]
    con = pb.constraints.get("ClimbRot") or pb.constraints.new("COPY_ROTATION")
    con.name = "ClimbRot"
    con.target = target
    con.mute = False
    return con


def key_body(rig, frame, hips_pos, bend_deg, head_deg):
    pb = rig.pose.bones
    for b in pb:
        b.rotation_mode = "QUATERNION"
    hips = pb["Hips"]
    rest = rig.data.bones["Hips"].matrix_local
    hips.matrix = Matrix.Translation(Vector(hips_pos) - rest.to_translation()) @ rest
    bpy.context.view_layer.update()
    hips.keyframe_insert("location", frame=frame)
    hips.keyframe_insert("rotation_quaternion", frame=frame)
    for name, angle in (("Spine", bend_deg * 0.3), ("Spine1", bend_deg * 0.35), ("Spine2", bend_deg * 0.35), ("Head", head_deg)):
        b = pb[name]
        b.rotation_quaternion = (1, 0, 0, 0)
        bpy.context.view_layer.update()
        head = b.matrix.to_translation()
        rot = Matrix.Translation(head) @ Matrix.Rotation(math.radians(angle), 4, "X") @ Matrix.Translation(-head)
        b.matrix = rot @ b.matrix
        bpy.context.view_layer.update()
        b.keyframe_insert("rotation_quaternion", frame=frame)


def key_target(obj, frame, pos, rot=None):
    obj.location = pos
    obj.keyframe_insert("location", frame=frame)
    if rot is not None:
        obj.rotation_mode = "QUATERNION"
        obj.rotation_quaternion = rot.to_quaternion()
        obj.keyframe_insert("rotation_quaternion", frame=frame)


def finger_curl_quaternion(rig, bone_name, palm, angle_deg):
    """Local rotation curling a finger segment toward the palm: the same armature-space rotation per segment,
    so a 3-segment finger curls 3x at the tip. Axis = finger direction x palm normal, sign picked so the tip moves palm-ward."""
    bone = rig.data.bones[bone_name]
    rest = bone.matrix_local.to_3x3()
    direction = (bone.tail_local - bone.head_local).normalized()
    axis = direction.cross(palm).normalized()
    rot = Matrix.Rotation(math.radians(angle_deg), 3, axis)
    if (rot @ direction).dot(palm) < direction.dot(palm):
        rot = Matrix.Rotation(math.radians(-angle_deg), 3, axis)
    return (rest.inverted() @ rot @ rest).to_quaternion()


def key_fingers(rig):
    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        palm = Vector((-sign, 0.0, 0.0))  # A-pose rest: palms face the body
        for frame, curl in FINGER_CURL.items():
            for finger in FINGERS + ("Thumb",):
                share = THUMB_SHARE if finger == "Thumb" else 1.0
                for seg in (1, 2, 3):
                    name = f"{side}Hand{finger}{seg}"
                    pb = rig.pose.bones.get(name)
                    if pb is None:
                        continue
                    pb.rotation_mode = "QUATERNION"
                    pb.rotation_quaternion = finger_curl_quaternion(rig, name, palm, curl * share)
                    pb.keyframe_insert("rotation_quaternion", frame=frame)


def mirror(p):
    return (-p[0], p[1], p[2])


def main():
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start, scene.frame_end = 0, LAST_FRAME
    rig = get_rig()
    coll = controls_collection()
    ledge_proxy(coll)
    hand_l, hand_r = empty(coll, "IK_Hand_L"), empty(coll, "IK_Hand_R")
    foot_l, foot_r = empty(coll, "IK_Foot_L"), empty(coll, "IK_Foot_R")
    pole_el, pole_er = empty(coll, "Pole_Elbow_L", 0.04, "CUBE"), empty(coll, "Pole_Elbow_R", 0.04, "CUBE")
    pole_kl, pole_kr = empty(coll, "Pole_Knee_L", 0.04, "CUBE"), empty(coll, "Pole_Knee_R", 0.04, "CUBE")

    rig.animation_data_clear()
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.location, pb.rotation_quaternion, pb.scale = (0, 0, 0), (1, 0, 0, 0), (1, 1, 1)
        for con in list(pb.constraints):
            if con.name in ("ClimbIK", "ClimbRot"):
                pb.constraints.remove(con)
    for old_action in list(bpy.data.actions):
        orphan_control = old_action.name.startswith(("IK_", "Pole_")) and old_action.users == 0
        if old_action.name.startswith(ACTION_NAME + "_Blocking") or orphan_control:
            bpy.data.actions.remove(old_action)
    rig.animation_data_create()
    rig.animation_data.action = bpy.data.actions.new(ACTION_NAME + "_Blocking")

    for frame, (hips_pos, bend, head) in BODY.items():
        key_body(rig, frame, hips_pos, bend, head)
        hz = hips_pos[2]
        hy = hips_pos[1]
        key_target(pole_el, frame, (0.8, hy + 0.2, hz + 0.5))  # elbows out and a little back
        key_target(pole_er, frame, (-0.8, hy + 0.2, hz + 0.5))
        # knee aim from where THAT foot is (TestLab 2026-12-07: frame-number switches put the poles above the hips while the legs
        # straightened, and the knees swapped sides at f46-56): forward-down while the foot hangs below the hips, forward-up while the foot
        # is raised toward the hips, always out to its own side. The trailing left knee turns further out while it passes the edge.
        for pole, side in ((pole_kl, 0), (pole_kr, 1)):
            sign = 1.0 if side == 0 else -1.0
            foot_z = foot_at(frame, side)[2]
            raised = foot_z > hz - 0.55
            out = 0.9 if (side == 0 and 41 <= frame <= 47) else 0.6  # knees over the feet, not inward (views1: knock-kneed)
            ahead = 0.2 if (side == 0 and 41 <= frame <= 47) else 0.8
            key_target(pole, frame, (sign * out, hy - ahead, hz + 0.4 if raised else hz - 0.5))
    key_fingers(rig)
    rot_l, rot_r = palm_down_rotation(rig, "Left"), palm_down_rotation(rig, "Right")
    for frame, (pos, on_ledge) in HANDS.items():
        key_target(hand_l, frame, pos, rot_l)
        key_target(hand_r, frame, mirror(pos), rot_r)
    rot_cons = []
    for frame, (left, right) in FEET.items():
        key_target(foot_l, frame, left)
        key_target(foot_r, frame, right)

    # probe frames where the chain is clearly bent (a straight leg has no knee direction: f9-28 gave the legs alignment 0.47, knees crossed)
    arm_probes, leg_probes = (5, 9, 20), (30, 34, 44, 50)
    add_ik(rig, "LeftForeArm", hand_l, pole_el, arm_probes)
    add_ik(rig, "RightForeArm", hand_r, pole_er, arm_probes)
    add_ik(rig, "LeftLeg", foot_l, pole_kl, leg_probes)
    add_ik(rig, "RightLeg", foot_r, pole_kr, leg_probes)
    # feet stay flat, toes forward, once they leave the wall (views1 shots 009/022/048: with only a position target the foot followed the
    # shin and the sole faced the sky when the leg folded onto the ledge). Rest pose = standing, so the foot's rest rotation is "flat".
    for side, target, first in (("Left", foot_l, FOOT_FLAT_FROM[0]), ("Right", foot_r, FOOT_FLAT_FROM[1])):
        flat = (rig.matrix_world.to_3x3() @ rig.data.bones[f"{side}Foot"].matrix_local.to_3x3()).to_4x4()
        for frame in FEET:
            key_target(target, frame, foot_at(frame, 0 if side == "Left" else 1), flat)
        con = add_copy_rot(rig, f"{side}Foot", target)
        rot_cons.append(con)
        for frame, influence in ((0, 0.0), (first - 2, 0.0), (first, 1.0), (LAST_FRAME, 1.0)):
            con.influence = influence
            con.keyframe_insert("influence", frame=frame)
    for side, target in (("Left", hand_l), ("Right", hand_r)):
        con = add_copy_rot(rig, f"{side}Hand", target)
        rot_cons.append(con)
        # palms rotate onto the ledge only while gripping: influence keyed from the HANDS table
        for frame, (_, on_ledge) in HANDS.items():
            con.influence = 1.0 if on_ledge else 0.0
            con.keyframe_insert("influence", frame=frame)

    # bake to a clean FK action
    bpy.context.view_layer.objects.active = rig
    for o in bpy.context.selected_objects:
        o.select_set(False)
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.select_all(action="SELECT")
    bpy.ops.nla.bake(frame_start=0, frame_end=LAST_FRAME, only_selected=True, visual_keying=True,
                     clear_constraints=False, use_current_action=False, bake_types={"POSE"})
    bpy.ops.object.mode_set(mode="OBJECT")
    baked = rig.animation_data.action
    old = bpy.data.actions.get(ACTION_NAME)
    if old is not None and old is not baked:
        bpy.data.actions.remove(old)
    baked.name = ACTION_NAME
    baked.use_fake_user = True
    for pb in rig.pose.bones:
        for con in pb.constraints:
            if con.name in ("ClimbIK", "ClimbRot"):
                con.mute = True
    # wall check: no knee / foot / hand bone of the baked clip may sit inside the ledge proxy before the top is reached
    worst = []
    for frame in range(0, LAST_FRAME + 1):
        scene.frame_set(frame)
        for name in ("LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftForeArm", "RightForeArm"):
            p = rig.matrix_world @ rig.pose.bones[name].head
            depth = LEDGE_FACE_Y - p.y  # > 0 = in front of the face (inside the block)
            below_top = LEDGE_TOP_M - p.z
            if depth > 0.02 and below_top > 0.02:
                worst.append((round(min(depth, below_top), 3), frame, name))
    worst.sort(reverse=True)
    # grip check: while gripping, the baked wrist must stay on its ledge point (IK out of reach shows as slip)
    grip_frames = list(range(GRIP_FIRST, GRIP_LAST + 1))
    slip = 0.0
    for frame in grip_frames:
        scene.frame_set(frame)
        for side, sign in (("Left", 1.0), ("Right", -1.0)):
            wrist = rig.matrix_world @ rig.pose.bones[f"{side}Hand"].head
            goal = Vector((HAND_ON_LEDGE[0] * sign, HAND_ON_LEDGE[1], HAND_ON_LEDGE[2]))
            slip = max(slip, (wrist - goal).length)
    print(f"GRABCLIMB max hand slip while gripping (frames {GRIP_FIRST}-{GRIP_LAST}): {slip * 100:.1f} cm")
    print(f"GRABCLIMB wall penetrations (cm, frame, joint): {[(round(d * 100), f, n) for d, f, n in worst[:6]]} total={len(worst)}")
    scene.frame_set(0)
    print(f"GRABCLIMB baked action={baked.name} frames=0..{LAST_FRAME} fcurves={len(baked.fcurves) if hasattr(baked, 'fcurves') else 'layered'}")


main()
