// PoseWatch.cs - a TestLab watch that checks the climber's skeleton every frame of a climb.
// kydl:test-only - checks the climber's skeleton every frame of a climb (after the palm IK) for crossing, backward
// knees and stretched bones

using System;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks;

/// <summary>
///     "The legs / hands / body must not get distorted or intertwine" (user 2026-12-07). Pictures only show the moments
///     a test holds; this watcher reads the humanoid bones on EVERY frame while a climb runs, after the climb's own
///     LateUpdate (palm IK), and keeps the worst value of:
///     <list type="bullet">
///         <item>
///             knee / foot / hand gap: left minus right along the body's left (below 0 = the limbs crossed to the other
///             side; closer than
///             3 cm is reported as touching, not failed: in the game's own run pose the feet pass close);
///         </item>
///         <item>
///             knee hinge: the angle of the shin against the thigh around the body's side axis, negative = the knee
///             bent backward (a human knee only bends one way; views1: a hip-ankle-line test was undefined when the leg
///             pointed straight ahead with
///             the foot on the ledge);
///         </item>
///         <item>
///             bone stretch: how much a thigh, shin, upper arm or forearm length changes from the first frame (more
///             than 2 cm fails).
///         </item>
///     </list>
///     Only frames where the climb clip has full control (weight 1) are judged: during the fade in / out the game's own
///     jump or run pose is mixed in (g16b-1: the vanilla jump pose crossed the feet by 2 cm at t=0.05 of a double
///     jump); those frames are measured and reported as a note ("blend: ..."), not failed. The limits are in
///     <see cref="Report" />; poseReport answers "pose ok (...)" or "pose BAD: ... (...)" with every worst value and
///     its clip time.
/// </summary>
[DefaultExecutionOrder(10000)]
internal sealed class PoseWatch : MonoBehaviour
{
    private const float Touch = 0.03f; // m: limbs closer than this along the body's left are reported as touching
    private const float Crossed = 0f; // m: below this they crossed to the other side (fails)
    private const float MaxKneeBack = 5f; // degrees the shin may turn forward past the straight leg
    private const float MaxStretch = 0.02f; // m change of a bone's length
    private const float FullClipWeight = 0.999f; // frames below it mix the game's own pose in (fade)
    private static PoseWatch s_watch;

    private static readonly (HumanBodyBones a, HumanBodyBones b, string name)[] Bones =
    {
        (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "left thigh"),
        (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "left shin"),
        (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "right thigh"),
        (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "right shin"),
        (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "left upper arm"),
        (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "left forearm"),
        (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "right upper arm"),
        (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "right forearm")
    };

    private Animator _animator;
    private float _blendFootGap = float.MaxValue, _blendKneeGap = float.MaxValue;
    private int _frames, _blendFrames;
    private float _kneeGap = float.MaxValue, _footGap = float.MaxValue, _handGap = float.MaxValue, _kneeBack, _stretch;
    private float _kneeGapT, _footGapT, _handGapT, _kneeBackT, _stretchT;
    private Player _player;
    private float[] _rest;
    private string _stretchBone = "-";

    private void LateUpdate()
    {
        if (_animator == null || _player == null || !ReferenceEquals(ClimbController.Active, _player))
        {
            return;
        }

        float t = ClimbController.ActiveTime;
        Transform root = _player.transform;
        if (ClimbController.ActiveWeight < FullClipWeight)
        {
            Animator a = _animator;

            Vector3 B(HumanBodyBones b)
            {
                Transform x = a.GetBoneTransform(b);
                return x != null ? x.position : root.position;
            }

            _blendKneeGap = Mathf.Min(_blendKneeGap,
                Vector3.Dot(B(HumanBodyBones.LeftLowerLeg) - B(HumanBodyBones.RightLowerLeg), -root.right));
            _blendFootGap = Mathf.Min(_blendFootGap,
                Vector3.Dot(B(HumanBodyBones.LeftFoot) - B(HumanBodyBones.RightFoot), -root.right));
            _blendFrames++;
            return;
        }

        Vector3 left = -root.right;

        Vector3 P(HumanBodyBones b)
        {
            Transform x = _animator.GetBoneTransform(b);
            return x != null ? x.position : root.position;
        }

        Track(ref _kneeGap, ref _kneeGapT,
            Vector3.Dot(P(HumanBodyBones.LeftLowerLeg) - P(HumanBodyBones.RightLowerLeg), left), t);
        Track(ref _footGap, ref _footGapT, Vector3.Dot(P(HumanBodyBones.LeftFoot) - P(HumanBodyBones.RightFoot), left),
            t);
        Track(ref _handGap, ref _handGapT, Vector3.Dot(P(HumanBodyBones.LeftHand) - P(HumanBodyBones.RightHand), left),
            t);
        foreach (bool l in new[] { true, false })
        {
            Vector3 hip = P(l ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            Vector3 knee = P(l ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            Vector3 ankle = P(l ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            // hinge: thigh x shin along the body's right is positive for a normally bent knee (shin turned back),
            // negative when bent backward
            Vector3 thigh = (knee - hip).normalized, shin = (ankle - knee).normalized;
            float back = -Mathf.Asin(Mathf.Clamp(Vector3.Dot(Vector3.Cross(thigh, shin), root.right), -1f, 1f)) *
                         Mathf.Rad2Deg;
            if (back > _kneeBack)
            {
                _kneeBack = back;
                _kneeBackT = t;
            }
        }

        if (_rest == null)
        {
            _rest = new float[Bones.Length];
            for (int i = 0; i < Bones.Length; i++)
            {
                _rest[i] = Vector3.Distance(P(Bones[i].a), P(Bones[i].b));
            }
        }

        for (int i = 0; i < Bones.Length; i++)
        {
            float d = Math.Abs(Vector3.Distance(P(Bones[i].a), P(Bones[i].b)) - _rest[i]);
            if (d > _stretch)
            {
                _stretch = d;
                _stretchT = t;
                _stretchBone = Bones[i].name;
            }
        }

        _frames++;
    }

    /// <summary>
    ///     Starts a fresh watch on the local player. Expected outcome: "pose watch on"; "no player / animator".
    /// </summary>
    [TestHook("GrabAndClimbIt.poseWatch")]
    private static string Watch()
    {
        Player p = Player.m_localPlayer;
        Animator anim = p != null ? p.GetComponentInChildren<Animator>() : null;
        if (anim == null || !anim.isHuman)
        {
            return "no player / humanoid animator";
        }

        if (s_watch != null)
        {
            Destroy(s_watch);
        }

        s_watch = p.gameObject.AddComponent<PoseWatch>();
        s_watch._animator = anim;
        s_watch._player = p;
        ModLog.Info("PoseWatch: on - limits: limbs not crossed (gap >= " + Crossed + " m, < " + Touch +
                    " m reported as touching), knee bent backward <= " + MaxKneeBack + " deg, stretch <= " +
                    MaxStretch + " m");
        return "pose watch on";
    }

    /// <summary>
    ///     Expected outcome: "pose ok (frames N, ...)" when every limit held on every climb frame; "pose BAD: what
    ///     (...)" otherwise; "no climb frames" when nothing ran.
    /// </summary>
    [TestHook("GrabAndClimbIt.poseReport")]
    private static string Report()
    {
        if (s_watch == null || s_watch._frames == 0)
        {
            ModLog.Warn("PoseWatch: report - no climb frames watched");
#pragma warning disable S4055 // D-030: a TestLab hook result, not player text
            return "no climb frames";
#pragma warning restore S4055
        }

        PoseWatch w = s_watch;
        string bad = "";
        if (w._kneeGap < Crossed)
        {
            bad += "knees crossed; ";
        }

        if (w._footGap < Crossed)
        {
            bad += "feet crossed; ";
        }

        if (w._handGap < Crossed)
        {
            bad += "hands crossed; ";
        }

        string touch = (w._kneeGap < Touch ? " knees touched;" : "") + (w._footGap < Touch ? " feet touched;" : "") +
                       (w._handGap < Touch ? " hands touched;" : "");
        if (w._kneeBack > MaxKneeBack)
        {
            bad += "knee bends backward; ";
        }

        if (w._stretch > MaxStretch)
        {
            bad += "bone stretched; ";
        }

        string values = "frames " + w._frames + ", knee gap min " + w._kneeGap.ToString("0.00") + " m at t=" +
                        w._kneeGapT.ToString("0.00")
                        + ", foot gap min " + w._footGap.ToString("0.00") + " m at t=" + w._footGapT.ToString("0.00")
                        + ", hand gap min " + w._handGap.ToString("0.00") + " m at t=" + w._handGapT.ToString("0.00")
                        + ", knee bent backward max " + w._kneeBack.ToString("0") + " deg at t=" +
                        w._kneeBackT.ToString("0.00")
                        + ", stretch max " + (w._stretch * 100f).ToString("0.0") + " cm (" + w._stretchBone +
                        ") at t=" + w._stretchT.ToString("0.00");
        values += touch.Length > 0 ? ", note:" + touch : "";
        if (w._blendFrames > 0)
        {
            values += ", blend (fade frames, not judged): " + w._blendFrames + " frames, knee gap min " +
                      w._blendKneeGap.ToString("0.00") + " m, foot gap min " + w._blendFootGap.ToString("0.00") + " m";
        }

        string r = bad.Length == 0 ? "pose ok (" + values + ")" : "pose BAD: " + bad + "(" + values + ")";
        ModLog.Info("PoseWatch: " + r);
        return r;
    }

    private static void Track(ref float min, ref float at, float value, float t)
    {
        if (value < min)
        {
            min = value;
            at = t;
        }
    }
}
