// PalmIk.cs - puts both palms on the probed ledge edge while the clip grips it.

using GrabAndClimbIt.Core;
using KydlCore.Common;
using UnityEngine;

namespace GrabAndClimbIt.Features.LedgeClimb.Infrastructure;

/// <summary>
///     Puts both palms on the probed ledge edge while the clip grips it (D-014). Runs in LateUpdate, after the Animator
///     and Valheim's foot IK. Each wrist keeps its animated position along the wall (the clip's hand spacing) and is
///     moved to where the clip's gripping wrist sits on its own ledge: <see cref="WristAboveTop" /> above the top and
///     <see cref="WristOutFromFace" /> out from the face (Blender HAND_ON_LEDGE). The clip's palm-down hand rotation is
///     restored after the arm solve. Allocation-free.
/// </summary>
internal sealed class PalmIk
{
    /// <summary>
    ///     Wrist above the ledge top on a gripping hand (m); same value as the Unity extractor's ledge measurement.
    /// </summary>
    internal const float WristAboveTop = 0.04f;

    /// <summary>
    ///     Wrist out from the wall face on a gripping hand (m); same value as the Unity extractor's wall measurement.
    /// </summary>
    internal const float WristOutFromFace = 0.03f;

    private readonly float _edgeHeight;

    private readonly Arm _left;
    private readonly Arm _right;
    private readonly Vector3 _wallNormal;
    private readonly Vector3 _wallPoint;

    private PalmIk(Arm left, Arm right, in LedgeGeometry ledge)
    {
        _left = left;
        _right = right;
        _wallPoint = ledge.WallPoint;
        _wallNormal = ledge.WallNormal;
        _edgeHeight = ledge.TopPoint.y;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"PalmIk: built - edge height={_edgeHeight:0.00}m, wall point={_wallPoint:F2}, " +
                $"normal={_wallNormal:F2}");
        }
    }

    /// <summary>Expected outcome: a solver for both arms, or null when the avatar lacks an arm bone (logged).</summary>
    internal static PalmIk Create(Animator animator, in LedgeGeometry ledge)
    {
        var left = Arm.Find(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand);
        var right = Arm.Find(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand);
        PalmIk ik = left != null && right != null ? new PalmIk(left, right, ledge) : null;
        if (ik == null)
        {
            ModLog.Warn(
                $"LedgeClimb: palm IK off - arm bones missing (left={(left != null ? "found" : "<none>")}, " +
                $"right={(right != null ? "found" : "<none>")})");
        }

        return ik;
    }

    /// <summary>
    ///     Blends both wrists toward the edge by <paramref name="weight" /> (0..1). Expected outcome: the larger
    ///     remaining wrist-to-target distance (m).
    /// </summary>
    internal float Apply(float weight)
    {
        if (weight <= 0f)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("PalmIk.Apply:off", RuleLog.StatusSeconds,
                    $"PalmIk.Apply: weight={weight:0.00}, nothing to do");
            }

            return 0f;
        }

        float residual = Mathf.Max(Solve(_left, weight), Solve(_right, weight));
        if (RuleLog.IsOn())
        {
            ModLog.Every("PalmIk.Apply", RuleLog.FrameSeconds,
                $"PalmIk.Apply: weight={weight:0.00}, residual={residual * RuleLog.CentimetresPerMetre:0.0}cm");
        }

        return residual;
    }

    private float Solve(Arm arm, float weight)
    {
        Vector3 wrist = arm.Hand.position;
        Quaternion palm = arm.Hand.rotation;
        float outFromFace = Vector3.Dot(wrist - _wallPoint, _wallNormal);
        Vector3 goal = wrist + _wallNormal * (WristOutFromFace - outFromFace);
        goal.y = _edgeHeight + WristAboveTop;
        var target = Vector3.Lerp(wrist, goal, weight);
        float residual = TwoBoneIk.Solve(arm.Upper, arm.Lower, arm.Hand, target);
        arm.Hand.rotation = palm;
        if (RuleLog.IsOn())
        {
            ModLog.Every($"PalmIk.Solve.{arm.Hand.name}", RuleLog.FrameSeconds,
                $"PalmIk.Solve: {arm.Hand.name} " +
                $"moved {Vector3.Distance(wrist, target) * RuleLog.CentimetresPerMetre:0.0}cm, " +
                $"residual={residual * RuleLog.CentimetresPerMetre:0.0}cm");
        }

        return residual;
    }

    /// <summary>The three bones of one arm.</summary>
    private sealed class Arm
    {
        private Arm(Transform upper, Transform lower, Transform hand)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Arm.Arm", RuleLog.StatusSeconds, $"Arm.Arm(upper={upper}, lower={lower}, hand={hand})");
            }

            Upper = upper;
            Lower = lower;
            Hand = hand;
        }

        internal Transform Upper { get; }

        internal Transform Lower { get; }

        internal Transform Hand { get; }

        internal static Arm Find(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand)
        {
            Transform u = animator.GetBoneTransform(upper);
            Transform l = animator.GetBoneTransform(lower);
            Transform h = animator.GetBoneTransform(hand);
            Arm arm = u != null && l != null && h != null ? new Arm(u, l, h) : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"PalmIk.Arm.Find: returns {(arm != null ? h.name : "<none>")} - " +
                    $"upper={(u != null ? u.name : "<none>")}, lower={(l != null ? l.name : "<none>")}, " +
                    $"hand={(h != null ? h.name : "<none>")}");
            }

            return arm;
        }
    }
}
