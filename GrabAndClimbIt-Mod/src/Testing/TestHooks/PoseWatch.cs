// kydl:test-only - checks the climber's skeleton every frame of a climb (after the palm IK) for crossing, backward knees and stretched bones
using System;
using GrabAndClimbIt.Core;
using GrabAndClimbIt.Features.LedgeClimb.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Testing.TestHooks
{
    /// <summary>
    /// "The legs / hands / body must not get distorted or intertwine" (user 2026-12-07). Pictures only show the moments a test holds; this
    /// watcher reads the humanoid bones on EVERY frame while a climb runs, after the climb's own LateUpdate (palm IK), and keeps the worst value of:
    /// <list type="bullet">
    /// <item>knee / foot / hand gap: left minus right along the body's left (negative = the limbs crossed to the other side);</item>
    /// <item>knee bending backward: how far the knee sits BEHIND the hip-ankle line (a human knee only bends forward);</item>
    /// <item>bone stretch: how much a thigh, shin, upper arm or forearm length changes from the first frame (IK must not stretch bones).</item>
    /// </list>
    /// The limits are in <see cref="Report"/>; poseReport answers "pose ok (...)" or "pose BAD: ... (...)" with every worst value and its clip time.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    internal sealed class PoseWatch : MonoBehaviour
    {
        const float MinGap = 0.03f;          // m: limbs closer than this along the body's left count as touching / crossing
        const float MaxKneeBack = 0.03f;     // m behind the hip-ankle line
        const float MaxStretch = 0.01f;      // m change of a bone's length
        static PoseWatch s_watch;

        Animator _animator;
        Player _player;
        int _frames;
        float _kneeGap = float.MaxValue, _footGap = float.MaxValue, _handGap = float.MaxValue, _kneeBack, _stretch;
        float _kneeGapT, _footGapT, _handGapT, _kneeBackT, _stretchT;
        string _stretchBone = "-";
        float[] _rest;
        static readonly (HumanBodyBones a, HumanBodyBones b, string name)[] Bones =
        {
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "left thigh"), (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "left shin"),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "right thigh"), (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "right shin"),
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "left upper arm"), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "left forearm"),
            (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "right upper arm"), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "right forearm"),
        };

        /// <summary>Starts a fresh watch on the local player. Expected outcome: "pose watch on"; "no player / animator".</summary>
        [TestHook("GrabAndClimbIt.poseWatch")]
        static string Watch()
        {
            Player p = Player.m_localPlayer;
            Animator anim = p != null ? p.GetComponentInChildren<Animator>() : null;
            if (anim == null || !anim.isHuman) return "no player / humanoid animator";
            if (s_watch != null) Destroy(s_watch);
            s_watch = p.gameObject.AddComponent<PoseWatch>();
            s_watch._animator = anim;
            s_watch._player = p;
            ModLog.Info("PoseWatch: on - limits gap >= " + MinGap + " m, knee back <= " + MaxKneeBack + " m, stretch <= " + MaxStretch + " m");
            return "pose watch on";
        }

        /// <summary>Expected outcome: "pose ok (frames N, ...)" when every limit held on every climb frame; "pose BAD: what (...)" otherwise; "no climb frames" when nothing ran.</summary>
        [TestHook("GrabAndClimbIt.poseReport")]
        static string Report()
        {
            if (s_watch == null || s_watch._frames == 0) { ModLog.Warn("PoseWatch: report - no climb frames watched"); return "no climb frames"; }
            PoseWatch w = s_watch;
            string bad = "";
            if (w._kneeGap < MinGap) bad += "knees cross/touch; ";
            if (w._footGap < MinGap) bad += "feet cross/touch; ";
            if (w._handGap < MinGap) bad += "hands cross/touch; ";
            if (w._kneeBack > MaxKneeBack) bad += "knee bends backward; ";
            if (w._stretch > MaxStretch) bad += "bone stretched; ";
            string values = "frames " + w._frames + ", knee gap min " + w._kneeGap.ToString("0.00") + " m at t=" + w._kneeGapT.ToString("0.00")
                + ", foot gap min " + w._footGap.ToString("0.00") + " m at t=" + w._footGapT.ToString("0.00")
                + ", hand gap min " + w._handGap.ToString("0.00") + " m at t=" + w._handGapT.ToString("0.00")
                + ", knee behind line max " + w._kneeBack.ToString("0.00") + " m at t=" + w._kneeBackT.ToString("0.00")
                + ", stretch max " + (w._stretch * 100f).ToString("0.0") + " cm (" + w._stretchBone + ") at t=" + w._stretchT.ToString("0.00");
            string r = bad.Length == 0 ? "pose ok (" + values + ")" : "pose BAD: " + bad + "(" + values + ")";
            ModLog.Info("PoseWatch: " + r);
            return r;
        }

        void LateUpdate()
        {
            if (_animator == null || _player == null || !ReferenceEquals(ClimbController.Active, _player)) return;
            float t = ClimbController.ActiveTime;
            Transform root = _player.transform;
            Vector3 left = -root.right, forward = root.forward;
            Vector3 P(HumanBodyBones b) { Transform x = _animator.GetBoneTransform(b); return x != null ? x.position : root.position; }
            Track(ref _kneeGap, ref _kneeGapT, Vector3.Dot(P(HumanBodyBones.LeftLowerLeg) - P(HumanBodyBones.RightLowerLeg), left), t);
            Track(ref _footGap, ref _footGapT, Vector3.Dot(P(HumanBodyBones.LeftFoot) - P(HumanBodyBones.RightFoot), left), t);
            Track(ref _handGap, ref _handGapT, Vector3.Dot(P(HumanBodyBones.LeftHand) - P(HumanBodyBones.RightHand), left), t);
            foreach (bool l in new[] { true, false })
            {
                Vector3 hip = P(l ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                Vector3 knee = P(l ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                Vector3 ankle = P(l ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                Vector3 axis = (ankle - hip).normalized;
                Vector3 off = (knee - hip) - axis * Vector3.Dot(knee - hip, axis);
                // the knee's side of the hip-ankle line, seen in the plane of forward and the leg: behind = against the facing
                Vector3 bendDir = Vector3.ProjectOnPlane(forward, axis).normalized;
                float back = -Vector3.Dot(off, bendDir);
                if (back > _kneeBack) { _kneeBack = back; _kneeBackT = t; }
            }
            if (_rest == null)
            {
                _rest = new float[Bones.Length];
                for (int i = 0; i < Bones.Length; i++) _rest[i] = Vector3.Distance(P(Bones[i].a), P(Bones[i].b));
            }
            for (int i = 0; i < Bones.Length; i++)
            {
                float d = Math.Abs(Vector3.Distance(P(Bones[i].a), P(Bones[i].b)) - _rest[i]);
                if (d > _stretch) { _stretch = d; _stretchT = t; _stretchBone = Bones[i].name; }
            }
            _frames++;
        }

        static void Track(ref float min, ref float at, float value, float t)
        {
            if (value < min) { min = value; at = t; }
        }
    }
}
